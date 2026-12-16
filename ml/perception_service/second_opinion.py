"""Independent Bailian VLM comparison of the two photographed OSDP terminal rows (A4020E vs A1610.READER1/2).

Opt-in via IA_BAILIAN_KEY_CSV (calls qwen3.8-flash over Bailian's OpenAI-compatible API).
Returns second_opinion_not_configured when unconfigured (rules-only fallback), or "unknown" per pin on failure.
"""

from base64 import b64encode
import csv
from dataclasses import replace
import io
import json
import os
import re
from urllib.request import HTTPRedirectHandler, Request, build_opener

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps

from . import images
from .locate import locate
from .patches import DIRECTIONS, geometry
from .schemas import CompareResponse


MODEL = "qwen3.8-flash"
TIMEOUT_SECONDS = 8
NOT_CONFIGURED = "second_opinion_not_configured"
PALETTE = ("red", "yellow", "green", "black", "empty", "unknown")
OPINIONS = ("match", "mismatch", "unknown")
READER_KEYS = ("-", "+", "A", "B")
PIN_KEYS = tuple(str(pin) for pin in range(1, 9))

WIRE_PROMPT = (
    "Read the visible wires by position and use the numbered close-ups. Image 1 shows Reader terminals -, +, A, B. "
    "Image 2 shows Controller pins 1 through 8. Inspect every tile on its own. Start at the dark wire-entry "
    "mouth below the printed mark. Follow the insulated strand that actually enters that mouth and read the "
    "colour of its jacket just outside the mouth. Use an obvious insulated wire even in shadow. "
    "A wire that only crosses the tile, metal reflections, printed markings, and the green or blue connector "
    "plastic do not provide a wire colour. Use empty when the opening is visible with no strand entering it. "
    "Use unknown for an out-of-frame opening or when you cannot tell which strand enters or what colour it is. "
    "Report both images from their own pixels. Never copy a colour from the other image. "
    "For occupied pins, return the actual observed colour. Use the text in the tile only to identify the pin."
)
PALETTE_PROMPT = (
    " The wires used in this A1610/A4020-E demo are red, yellow, green or black. There is no brown wire. "
    "Shadows, reflections and warm lighting can tint a black jacket. Inspect the visible jacket entering the port. "
    "Report black if the jacket can be identified as black. Use unknown if its colour is still ambiguous. "
    "Reserve empty for a visible unoccupied port. Include the opinions object with one verdict for each Controller "
    "pin 1 through 8."
)


def configured_workspace():
    path = os.environ.get("IA_BAILIAN_KEY_CSV")
    if not path:
        return None
    try:
        with open(path, encoding="utf-8-sig", newline="") as stream:
            config = {label.strip(): value.strip() for label, value in csv.reader(stream)}
    except (OSError, ValueError, csv.Error):
        return None
    key = config.get("apiKey", "")
    host = config.get("apiHost", "")
    base = config.get("openAiCompatible", "")
    if (not key.startswith("sk-") or not key.isascii() or not key.isprintable() or any(char.isspace() for char in key)
            or not re.fullmatch(r"[a-z0-9-]+\.[a-z0-9-]+\.maas\.aliyuncs\.com", host)
            or host.split(".", 1)[0] != config.get("workspaceId")
            or base != f"https://{host}/compatible-mode/v1"):
        return None
    return key, base + "/chat/completions"


def pin_tiles(image, template, module, keys, min_agreement):
    layout = locate(template, image)
    agreement = layout.block_agreement.get(module, -1)
    if not layout.found or module in layout.doubtful or 0 <= agreement < min_agreement:
        return None, set()
    spacing, direction = geometry(template.name)
    along, across = np.asarray(DIRECTIONS[direction], dtype=np.float32)
    shift = layout.shifts.get(module, (0, 0))
    width, height = 140, 184
    canvas = Image.new("RGB", (4 * width, len(keys) // 4 * height), "#1d252c")
    draw = ImageDraw.Draw(canvas)
    title = ImageFont.load_default(size=21)
    small = ImageFont.load_default(size=14)
    visible = set()
    for index, (key, pin) in enumerate(zip(keys, template.modules[module], strict=True)):
        x, y = index % 4 * width, index // 4 * height
        draw.rectangle((x + 2, y + 2, x + width - 3, y + height - 3), outline="#6b747a")
        draw.text((x + 12, y + 7), ("Reader " if len(keys) == 4 else "Pin ") + key, font=title, fill="white")
        origin = np.asarray([pin["x"] + shift[0], pin["y"] + shift[1]], dtype=np.float32)
        corners = np.asarray([origin + spacing * (a * along + c * across)
                              for a, c in ((-.7, .48), (-.7, -.48), (2, -.48), (2, .48))], dtype=np.float32)
        source = cv2.perspectiveTransform(corners[None], layout.homography)[0]
        if (not np.isfinite(source).all() or (source < 0).any()
                or (source >= [image.shape[1], image.shape[0]]).any()):
            draw.text((x + 12, y + 82), "OUT OF FRAME", font=small, fill="white")
            continue
        dest = np.float32([[0, 0], [95, 0], [95, 269], [0, 269]])
        crop = cv2.warpPerspective(image, cv2.getPerspectiveTransform(source, dest), (96, 270))
        tile = ImageOps.contain(Image.fromarray(crop), (width - 10, height - 39))
        canvas.paste(tile, (x + (width - tile.width) // 2, y + 34))
        visible.add(key)
    if not visible:
        return None, visible
    output = io.BytesIO()
    canvas.save(output, format="JPEG", quality=95, subsampling=0)
    return "data:image/jpeg;base64," + b64encode(output.getvalue()).decode("ascii"), visible


def object_schema(fields):
    return {"type": "object", "properties": fields, "required": list(fields), "additionalProperties": False}


def field_schema(keys, choices):
    return object_schema({key: {"type": "string", "enum": choices} for key in keys})


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def call_model(workspace, device, controller, mapping):
    key, endpoint = workspace
    schema = object_schema({"reader": field_schema(READER_KEYS, PALETTE),
                            "controller": field_schema(PIN_KEYS, PALETTE),
                            "opinions": field_schema(PIN_KEYS, OPINIONS)})
    direct = (f" After recording observations, compare Reader - to Controller {mapping['-']}, "
              f"+ to {mapping['+']}, A to {mapping['A']} and B to {mapping['B']}. "
              "Match means the observations agree. Mismatch means a visible different colour or different occupation. "
              "Controller pins 5 to 8 have no Reader counterpart. Judge each from its own Controller tile alone. "
              "An unpaired pin with a visible wire entering it is mismatch, and a visibly empty opening is match. "
              "Use unknown if an observation needed for that pin is unknown.")
    content = [{"type": "image_url", "image_url": {"url": image}} for image in (device, controller)]
    shape = 'Return one JSON object with exactly the keys "reader", "controller", and "opinions". Never return an array. '
    content.append({"type": "text", "text": shape + WIRE_PROMPT + direct + PALETTE_PROMPT
                    + "\nJSON schema: " + json.dumps(schema, separators=(",", ":"))})
    body = {"model": MODEL, "messages": [{"role": "user", "content": content}], "stream": False,
            "enable_thinking": False, "temperature": 0, "max_tokens": 768, "response_format": {"type": "json_object"}}
    request = Request(endpoint, data=json.dumps(body).encode("utf-8"), method="POST",
                      headers={"Content-Type": "application/json", "Authorization": f"Bearer {key}"})
    with build_opener(NoRedirect()).open(request, timeout=TIMEOUT_SECONDS) as response:
        choice = json.load(response)["choices"][0]
    if choice["finish_reason"] != "stop":
        raise ValueError("Incomplete model response")
    return json.loads(choice["message"]["content"], object_pairs_hook=unique_fields)


def unique_fields(pairs):
    fields = dict(pairs)
    if len(fields) != len(pairs):
        raise ValueError("Duplicate model fields")
    return fields


def compare(req, templates, min_agreement):
    fallback = CompareResponse(opinions=["unknown"] * req.pin_count, model=MODEL)
    workspace = configured_workspace()
    if workspace is None:
        fallback.error = NOT_CONFIGURED
        return fallback
    if (req.device_module != "A4020E" or req.controller_module not in ("A1610.READER1", "A1610.READER2")
            or req.pin_count != len(PIN_KEYS) or not req.device_image.present or not req.controller_image.present):
        return fallback
    # Unity prints ground with a Unicode minus. The tile labels use ASCII.
    mapping = {pair.terminal.replace("−", "-"): str(pair.pin) for pair in req.pairs}
    if len(req.pairs) != len(READER_KEYS) or set(mapping) != set(READER_KEYS) or set(mapping.values()) != set(PIN_KEYS[:4]):
        return fallback
    try:
        dev, dev_visible = pin_tiles(images.decode(req.device_image), templates["A4020E"], req.device_module,
                                     ("+", "-", "A", "B"), min_agreement)
        if dev is None:
            return fallback
        # This demo uses A1610; the A1601 variant can shift its numbered row by one terminal.
        controller_template = replace(templates["A1610"], variants=[])
        ctrl, ctrl_visible = pin_tiles(images.decode(req.controller_image), controller_template, req.controller_module,
                                       PIN_KEYS, min_agreement)
        if ctrl is None:
            return fallback
        result = call_model(workspace, dev, ctrl, mapping)
        if not isinstance(result, dict) or result.keys() != {"reader", "controller", "opinions"}:
            raise ValueError("Invalid model response")
        for section, keys, allowed in (("reader", READER_KEYS, PALETTE), ("controller", PIN_KEYS, PALETTE),
                                       ("opinions", PIN_KEYS, OPINIONS)):
            values = result[section]
            if not isinstance(values, dict) or values.keys() != set(keys) or any(v not in allowed for v in values.values()):
                raise ValueError("Invalid model fields")
        inverse = {pin: terminal for terminal, pin in mapping.items()}
        opinions = []
        for pin in PIN_KEYS:
            term = inverse.get(pin)
            known = pin in ctrl_visible and result["controller"][pin] != "unknown"
            if term is not None:
                known = known and term in dev_visible and result["reader"][term] != "unknown"
            opinions.append(result["opinions"][pin] if known else "unknown")
        return CompareResponse(opinions=opinions, model=MODEL)
    except (OSError, ValueError, KeyError, IndexError, TypeError, cv2.error) as error:
        # Keep provider response bodies, URLs and credentials out of the client and service logs.
        print(f"second opinion failed: {type(error).__name__}")
        return fallback
