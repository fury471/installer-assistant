"""Reads one pin window: no wire, or which colour, with a calibrated confidence (M3). One reader for every device.

Every window is cut in the same canonical shape (patches.py: wire leaving to the right, one pin spacing = 24 px),
and next to it the same window from the device's reference photo, where every pin is empty. Two small models
(extremely randomised trees, Geurts et al., 2006; ml/eval/train_pins.py):

  1. Wire or not, from how the live window DIFFERS from the empty reference (change detection: Radke et al., 2005):
     the colour difference after matching the frame's brightness and colour cast to the reference, the difference
     in edges, both tolerant to a few pixels of misalignment, and the shape of what changed (a wire is long and
     leaves the window). It never looks at the device itself, so a new background (another housing colour, other
     printed text, another device) does not look like a wire. Trained with shifted and turned copies of each
     window (augmentation), so a wire that runs a little lower or at a slant still counts.
  2. Which colour, for windows with a wire: the window shrunk to 20 x 7 in CIELAB with brightness features, and the
     colour of the changed pixels along the wire's path after the light is matched to the reference (von Kries
     gains on the unchanged pixels).

The answer's confidence is temperature-scaled (Guo et al., 2017), fitted on predictions for wiring rows the model
was not trained on, so that 0.8 means about 80 % right. The shared model is ml/models/pins.joblib (tracked in Git),
with an optional A4020-E presence override in ml/models/reader_presence.joblib (ReaderPresence).
A new device needs data, not training: its template JSON with a reference photo of the empty device.
"""
from pathlib import Path
from typing import List, Optional, Tuple

import cv2
import numpy as np

from .colour import srgb_to_lab

MODELS = Path(__file__).resolve().parents[1] / "models"
MODEL = MODELS / "pins.joblib"
READER_PRESENCE_MODEL = MODELS / "reader_presence.joblib"
NO_WIRE = -1
GRID = (20, 7)                                         # (width, height) the canonical window is shrunk to
FEATURE_SIZE = {"A1610": GRID, "A4020E": GRID}         # same shape for every device (kept for older tools)
SLACK = 3          # canonical px of misalignment tolerated when comparing with the reference (reference margin)
CHANGED = 20.0     # colour difference (CIELAB units) above which a pixel counts as changed


def features(patch_rgb: np.ndarray, size: Tuple[int, int] = GRID, brightness: bool = True) -> np.ndarray:
    """The window shrunk to 'size' in CIELAB, plus the 5th, 50th and 95th percentile of L, a, b over the window;
    with 'brightness' also: L relative to the window's median L (shrunk to 'size'), the strength of horizontal edges
    (a wire's borders; shrunk to half the width) and the share of clearly darker pixels in each third."""
    small = cv2.resize(patch_rgb, size, interpolation=cv2.INTER_AREA).astype(np.float64)
    lab = srgb_to_lab(small)
    parts = [lab.ravel(), np.percentile(lab.reshape(-1, 3), [5, 50, 95], axis=0).ravel()]
    if brightness:
        L = srgb_to_lab(patch_rgb.astype(np.float64))[..., 0].astype(np.float32)
        rel = L - np.median(L)
        edges = np.abs(cv2.Sobel(L, cv2.CV_32F, 0, 1, ksize=3))
        w = L.shape[1]
        parts += [cv2.resize(rel, size, interpolation=cv2.INTER_AREA).ravel(),
                  cv2.resize(edges, (size[0] // 2, size[1]), interpolation=cv2.INTER_AREA).ravel(),
                  np.array([(rel[:, i * w // 3:(i + 1) * w // 3] < -20).mean() for i in range(3)])]
    return np.concatenate(parts)


def augmented(big: np.ndarray, margin: int, pin_xy: Tuple[float, float]) -> List[np.ndarray]:
    """Training copies of one window cut with 'margin' extra pixels: shifted 2 px left/right/up/down and turned
    6 degrees either way about the pin, each cut back to the window size."""
    h, w = big.shape[:2]
    out = []
    for dx, dy, deg in [(2, 0, 0), (-2, 0, 0), (0, 2, 0), (0, -2, 0), (0, 0, 6), (0, 0, -6)]:
        b = big
        if deg:
            M = cv2.getRotationMatrix2D(pin_xy, deg, 1.0)
            b = cv2.warpAffine(big, M, (w, h), borderMode=cv2.BORDER_REFLECT)
        out.append(b[margin + dy:h - margin + dy, margin + dx:w - margin + dx])
    return out


def _linear(rgb):
    c = rgb.astype(np.float64) / 255.0
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def _srgb(lin):
    lin = np.clip(lin, 0, 1)
    return np.where(lin <= 0.0031308, 12.92 * lin, 1.055 * lin ** (1 / 2.4) - 0.055) * 255.0


def _gradient(L):
    return np.hypot(cv2.Sobel(L, cv2.CV_32F, 1, 0, ksize=3), cv2.Sobel(L, cv2.CV_32F, 0, 1, ksize=3))


def compare(win_rgb: np.ndarray, ref_rgb: np.ndarray, slack: int = SLACK, aligned: bool = False):
    """How the live window differs from the reference window (cut with 'slack' extra px on every side).
    Returns D (colour difference per pixel, CIELAB units, after removing the overall brightness and colour cast),
    E (edge difference), and the light-matched CIELAB colours. Legacy mode minimizes each pixel over nearby shifts.
    aligned=True instead selects one shared translation using unchanged background, so a thin black wire cannot
    disappear by borrowing different dark background pixels. This mode must match the model's training metadata."""
    h, w = win_rgb.shape[:2]
    W = srgb_to_lab(win_rgb.astype(np.float64)).astype(np.float32)
    Rf = srgb_to_lab(ref_rgb.astype(np.float64)).astype(np.float32)
    R0 = Rf[slack:slack + h, slack:slack + w]
    Wc = W - np.median((W - R0).reshape(-1, 3), axis=0)
    GW, GR = _gradient(Wc[..., 0]), _gradient(Rf[..., 0])
    # every shift of the reference at once: (shifts, h, w, ...) views, then the smallest difference per pixel
    shifted = np.lib.stride_tricks.sliding_window_view(Rf, (h, w), axis=(0, 1))     # (2s+1, 2s+1, 3, h, w)
    diff = shifted - Wc.transpose(2, 0, 1)[None, None]
    distances = np.sqrt(np.einsum("abcij,abcij->abij", diff, diff))
    reference_rgb = ref_rgb[slack:slack + h, slack:slack + w]
    if aligned:
        # One physical translation for the whole reference, selected on the least changed 70% (background).
        # Independent per-pixel minima can erase a thin black wire by matching it to different nearby dark pixels.
        flat = distances.reshape(-1, h * w)
        keep = max(1, int(h * w * .7))
        cost = np.partition(flat, keep - 1, axis=1)[:, :keep].mean(axis=1)
        sy, sx = np.unravel_index(int(cost.argmin()), distances.shape[:2])
        D = distances[sy, sx]
        E = np.abs(GR[sy:sy + h, sx:sx + w] - GW)
        reference_rgb = ref_rgb[sy:sy + h, sx:sx + w]
    else:
        D = distances.min(axis=(0, 1))
        E = np.abs(np.lib.stride_tricks.sliding_window_view(GR, (h, w)) - GW).min(axis=(0, 1))
    same = D <= np.percentile(D, 40)            # never empty, even when nothing changed
    Wl, Rl = _linear(win_rgb), _linear(reference_rgb)
    gain = (np.median(Rl[same], 0) + 1e-3) / (np.median(Wl[same], 0) + 1e-3)
    matched = srgb_to_lab(_srgb(Wl * gain)).astype(np.float32)
    return D, E, matched


def presence_features(D: np.ndarray, E: np.ndarray, anchored: bool = False) -> np.ndarray:
    """Wire or not, from the differences only: where and how much the window changed, and the shape of the change."""
    if anchored:
        # Reader wires can bend out of the crop sideways. Inspect the entry and the first half pin pitch
        # after it (canonical pin x=10, pitch=24), rather than requiring a wire to reach the far crop edge.
        D, E = D[:, :22], E[:, :22]
    h, w = D.shape
    parts = [cv2.resize(D, GRID, interpolation=cv2.INTER_AREA).ravel(),
             cv2.resize(E, GRID, interpolation=cv2.INTER_AREA).ravel(),
             np.percentile(D, [50, 75, 90, 95, 99]), np.percentile(E, [50, 75, 90, 95, 99]),
             [(D > t).mean() for t in (10, 20, 30)], [(E > t).mean() for t in (20, 40, 80)]]
    M = (D > CHANGED).astype(np.uint8)
    parts.append([M[:, i * w // 6:(i + 1) * w // 6].mean() for i in range(6)])
    n, _, st, _ = cv2.connectedComponentsWithStats(M, 8)
    if n > 1:                                      # the biggest changed region: long, and does it leave the window?
        k = 1 + int(np.argmax(st[1:, cv2.CC_STAT_AREA]))
        x, y, ww, hh, a = st[k]
        parts.append([ww / w, hh / h, a / (w * h), float(x + ww >= w - 3), float(x <= 14)])
    else:
        parts.append([0, 0, 0, 0, 0])
    return np.concatenate([np.ravel(np.asarray(p, np.float32)) for p in parts])


def wire_colour_features(D: np.ndarray, matched: np.ndarray) -> np.ndarray:
    """The colour of the most changed pixels along the wire's path (three bands from the pin to the right)."""
    out = []
    for r0, r1, c0, c1 in [(7, 13, 12, 34), (6, 14, 12, 50), (4, 16, 8, 30)]:
        d, c = D[r0:r1, c0:c1].ravel(), matched[r0:r1, c0:c1].reshape(-1, 3)
        px = c[np.argsort(d)[-max(8, len(d) // 3):]]
        chroma = np.hypot(px[:, 1], px[:, 2])
        out.append(np.concatenate([np.median(px, 0), np.percentile(px, [20, 80], axis=0).ravel(),
                                   [np.median(chroma), np.median(np.arctan2(px[:, 2], px[:, 1])), np.mean(chroma < 12)]]))
    return np.concatenate(out).astype(np.float32)


def anchor_wire_mask(rgb: np.ndarray, D: np.ndarray) -> np.ndarray:
    """Changed coloured foreground entering this slot, before nearby wires cross the window. No terminal identity
    or expected wire colour is used. Neutral/dark wires fall back to changed pixels close to the entry."""
    lab = srgb_to_lab(rgb.astype(np.float64))
    saturation = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV)[..., 1]
    chroma = np.hypot(lab[..., 1], lab[..., 2])
    vivid = ((saturation > 165) & (chroma > 20) & (lab[..., 0] > 12) & (D > 12)).astype(np.uint8)[:, 10:36]
    count, labels, stats, centres = cv2.connectedComponentsWithStats(vivid, 8)
    candidates = [k for k in range(1, count) if stats[k, cv2.CC_STAT_AREA] >= 4 and stats[k, cv2.CC_STAT_LEFT] <= 7]
    mask = np.zeros(D.shape, bool)
    if candidates:
        k = min(candidates, key=lambda k: (stats[k, cv2.CC_STAT_LEFT], abs(centres[k, 1] - 10),
                                           -stats[k, cv2.CC_STAT_AREA]))
        mask[:, 10:36] = labels == k
    else:
        yy, xx = np.indices(D.shape)
        score = D / (1 + ((yy - 10) / 6) ** 2 + ((xx - 10) / 8) ** 2)
        score[:, :10] = score[:, 22:] = -1
        mask.ravel()[np.argsort(score.ravel())[-24:]] = True
    return mask


def anchored_colour_features(rgb: np.ndarray, D: np.ndarray) -> np.ndarray:
    mask = anchor_wire_mask(rgb, D)
    lab = srgb_to_lab(rgb.astype(np.float64))
    out = []
    for end in (20, 28, 36):
        px = lab[:, 10:end][mask[:, 10:end]]
        if len(px) < 4:
            px = lab[mask]
        chroma = np.hypot(px[:, 1], px[:, 2])
        out.append(np.concatenate([np.median(px, 0), np.percentile(px, [20, 80], axis=0).ravel(),
                                   [np.median(chroma), np.median(np.arctan2(px[:, 2], px[:, 1])), np.mean(chroma < 12)]]))
    return np.concatenate(out).astype(np.float32)


def window_features(win_rgb: np.ndarray, ref_rgb: np.ndarray, aligned: bool = False,
                    anchored: bool = False) -> Tuple[np.ndarray, np.ndarray]:
    """(features for wire-or-not, features for the colour) of one canonical window and its reference."""
    D, E, matched = compare(win_rgb, ref_rgb, aligned=aligned)
    colours = anchored_colour_features(win_rgb, D) if anchored else wire_colour_features(D, matched)
    return presence_features(D, E, anchored=anchored), np.concatenate([features(win_rgb), colours])


def calibrated(proba: np.ndarray, temperature: float) -> np.ndarray:
    """Temperature scaling of class probabilities: softmax(log p / T)."""
    logp = np.log(np.clip(proba, 1e-6, 1.0)) / temperature
    logp -= logp.max(axis=-1, keepdims=True)
    p = np.exp(logp)
    return p / p.sum(axis=-1, keepdims=True)


def combine(p_wire: np.ndarray, p_colour: np.ndarray) -> np.ndarray:
    """One probability per answer [no wire, colour 1, colour 2, ...] from the two models."""
    return np.hstack([(1 - p_wire)[:, None], p_wire[:, None] * p_colour])


def decide(proba: np.ndarray) -> np.ndarray:
    """Index of the answer from the models' raw probabilities (before temperature scaling, which would let a wire of
    uncertain colour lose to 'no wire'): no wire when that is more likely than a wire, else the most likely colour."""
    return np.where(proba[:, 0] >= proba[:, 1:].sum(axis=1), 0, 1 + proba[:, 1:].argmax(axis=1))


class PinReader:
    """The general wire reader; read() gives (colour, confidence) per window."""

    def __init__(self, path: Optional[Path] = None):
        import joblib                                   # comes with scikit-learn
        self.path = path or MODEL
        bundle = joblib.load(self.path)
        self.presence, self.colour = bundle["presence"], bundle["colour"]
        # The forests were trained with n_jobs=-1, and predict then spreads 400 trees over a thread pool on every
        # call. For the handful of windows of one read that dispatch costs more than the trees themselves
        # (measured: 140 ms -> 38 ms for both forests on 8 windows, identical probabilities), so predict in one thread.
        for forest in (self.presence, self.colour):
            if hasattr(forest, "n_jobs"):
                forest.n_jobs = 1
        self.temperature = float(bundle["temperature"])
        self.answers = [NO_WIRE] + [int(c) for c in self.colour.classes_]
        self.info = bundle.get("info", {})
        import sklearn
        trained = self.info.get("sklearn")
        if trained and trained.split(".")[:2] != sklearn.__version__.split(".")[:2]:
            print(f"Warning: {self.path.name} was trained with scikit-learn {trained}, this is {sklearn.__version__}. "
                  "Install the version in ml/requirements.txt, or retrain: python -m ml.eval.train_pins")

    @staticmethod
    def available(path: Optional[Path] = None) -> bool:
        return (path or MODEL).exists()

    def read(self, windows: List[np.ndarray], references: List[np.ndarray], aligned: bool = False,
             anchored: bool = False, presence: Optional[np.ndarray] = None) -> List[Tuple[int, float]]:
        """Classify canonical pin windows against SLACK-padded empty references.
        aligned/anchored enable A4020-E housing-aligned/anchored features; presence optionally overrides wire probability."""
        if not windows:
            return []
        F = [window_features(w, r, aligned=aligned, anchored=anchored) for w, r in zip(windows, references)]
        p_wire = self.presence.predict_proba(np.array([f[0] for f in F]))[:, 1] if presence is None else presence
        raw = combine(p_wire, self.colour.predict_proba(np.array([f[1] for f in F])))
        best = decide(raw)
        p = calibrated(raw, self.temperature)
        return [(self.answers[k], float(p[i, k])) for i, k in enumerate(best)]


class ReaderPresence:
    """Reader-only presence model. Appearance references never participate in terminal localization."""

    def __init__(self, path: Path = READER_PRESENCE_MODEL):
        import joblib
        bundle = joblib.load(path)
        self.model, self.references, self.box = bundle["model"], bundle["references"], bundle["box"]
        self.model.n_jobs = 1

    @staticmethod
    def select(housing, references):
        appearance = srgb_to_lab(cv2.resize(housing, (32, 20)))
        return min(references, key=lambda r: float(np.median(np.linalg.norm(appearance - r["appearance"], axis=2))))

    @staticmethod
    def features(w, ref):
        # The reader's own line/edge appearance distinguishes wires from changed plastic and PCB backgrounds.
        return np.concatenate([presence_features(*compare(w, ref, aligned=True)[:2], anchored=True), features(w)])

    def predict(self, view, shift, windows):
        x0, y0, x1, y1 = self.box
        dx, dy = shift
        ref = self.select(view[y0 + dy:y1 + dy, x0 + dx:x1 + dx], self.references)
        P = [self.features(w, r) for w, r in zip(windows, ref["windows"])]
        return self.model.predict_proba(np.array(P))[:, 1]
