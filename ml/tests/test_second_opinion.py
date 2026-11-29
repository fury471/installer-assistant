"""The /compare boundary keeps disabled distinct from an unavailable opinion."""

import json

from fastapi.testclient import TestClient
import pytest

from ml.perception_service import app as service, second_opinion as ai


client = TestClient(service.app)
UNKNOWN = ["unknown"] * 8


@pytest.fixture
def body():
    return {"controller_module": "A1610.READER1", "device_module": "A4020E", "pin_count": 8,
            "pairs": [{"terminal": term, "pin": i} for i, term in enumerate(("−", "+", "A", "B"), 1)],
            "device_image": {"data_b64": "fixture"}, "controller_image": {"data_b64": "fixture"}}


@pytest.fixture
def workspace(monkeypatch, tmp_path):
    path = tmp_path / "workspace.csv"
    host = "fixture.cn-beijing.maas.aliyuncs.com"
    path.write_text(f"workspaceId,fixture\napiHost,{host}\nopenAiCompatible,https://{host}/compatible-mode/v1\n"
                    "apiKey,sk-fixture.token\n", encoding="utf-8")
    monkeypatch.setenv("IA_BAILIAN_KEY_CSV", str(path))
    return path


def forbid_remote(monkeypatch):
    monkeypatch.setattr(ai, "call_model", lambda *_: pytest.fail("unexpected provider request"))


def test_no_config_reports_rules_only_without_decoding_or_calling(monkeypatch, body):
    monkeypatch.delenv("IA_BAILIAN_KEY_CSV", raising=False)
    forbid_remote(monkeypatch)
    response = client.post("/compare", json=body)
    assert response.status_code == 200
    assert response.json()["error"] == "second_opinion_not_configured"
    assert response.json()["opinions"] == UNKNOWN


def test_blank_key_reports_rules_only(monkeypatch, workspace, body):
    workspace.write_text(workspace.read_text().replace("sk-fixture.token", ""))
    forbid_remote(monkeypatch)
    assert client.post("/compare", json=body).json()["error"] == "second_opinion_not_configured"


@pytest.mark.parametrize("image", [None, {"data_b64": "bad jpeg"}])
def test_missing_or_bad_frame_does_not_call_model(monkeypatch, workspace, body, image):
    forbid_remote(monkeypatch)
    if image is None:
        del body["controller_image"]
    else:
        body["device_image"] = image
    result = client.post("/compare", json=body).json()
    assert result["error"] == "" and result["opinions"] == UNKNOWN


@pytest.fixture
def located_frames(monkeypatch):
    monkeypatch.setattr(ai.images, "decode", lambda _: object())
    monkeypatch.setattr(ai, "pin_tiles", lambda _, template, module, keys, minimum:
                        (f"data:image/jpeg;base64,{module}", set(keys) - {"8"}))


def test_model_verdicts_keep_pin_order_and_mask_missing_evidence(monkeypatch, workspace, body, located_frames):
    def model(workspace, device, ctrl, mapping):
        assert device.endswith("A4020E") and ctrl.endswith("A1610.READER1")
        assert mapping == {"-": "1", "+": "2", "A": "3", "B": "4"}
        return {"reader": dict(zip(ai.READER_KEYS, ("black", "red", "green", "yellow"))),
                "controller": dict(zip(ai.PIN_KEYS, ("black", "red", "green", "empty", "yellow", "empty", "empty", "empty"))),
                "opinions": dict(zip(ai.PIN_KEYS, ("match", "match", "match", "mismatch", "mismatch", "match", "match", "match")))}

    monkeypatch.setattr(ai, "call_model", model)
    result = client.post("/compare", json=body).json()
    assert result["opinions"] == ["match", "match", "match", "mismatch", "mismatch", "match", "match", "unknown"]


@pytest.mark.parametrize("failure", [TimeoutError(), json.JSONDecodeError("invalid", "", 0), None])
def test_provider_failure_returns_unknown(monkeypatch, workspace, body, located_frames, failure):
    def model(*_):
        if failure is not None:
            raise failure
        return {"opinions": {"1": "yes"}}

    monkeypatch.setattr(ai, "call_model", model)
    result = client.post("/compare", json=body).json()
    assert result["error"] == "" and result["opinions"] == UNKNOWN
