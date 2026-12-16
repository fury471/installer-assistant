# Package A · Perception and AI

> **Target hardware:** AXIS A1610 controller + AXIS A4020-E reader (`A1610.READER1` / `A1610.READER2` / `A4020E`). Earlier A1601 bench measurements and the `A1610_A1601.jpg` template variant retain their original provenance as a separate hardware variant.

**Goal:** The live readers return the same domain contract as the Wizard of Oz, from real camera frames, for **any** wiring the installer makes, with calibrated confidence and measured accuracy.

## You own

- `Scripts/Labels/QrLabelScanner.cs` – QR decoding (ZXing.Net)
- `Scripts/Detection/PerceptionClient.cs`, `PerceptionWireReader.cs`, `PerceptionTestBench.cs`
- `Scripts/AI/PerceptionSecondOpinion.cs`
- `ml/` – the perception service, evaluation, later training
- `Scenes/Sandbox/Perception_Test.unity`

## Get it running (30 minutes)

1. Start the service from the repository root (`App.unity` uses port `5055`; `Perception_Test.unity` and code defaults use `8000`):
   ```powershell
   python -m pip install -r ml/requirements.txt
   python ml/tools/get_models.py
   python -m pytest ml/tests
   python -m uvicorn ml.perception_service.app:app --host 0.0.0.0 --port 5055
   ```
   It starts with the real reader (`classical-3`). To test the plumbing with fixed answers, start it with `IA_READER=dummy` (PowerShell: `$env:IA_READER = "dummy"`): a correctly wired bench, whatever the photo. Never use it for a demo.
2. Unity: open `Scenes/Sandbox/Perception_Test.unity`, assign a bench photo to `PerceptionTestBench.image` (import settings: Read/Write on), Play. You see the dots the service returned.
3. The whole app on live services: `Scenes/App.unity` starts in **Mode = Live** (`http://localhost:5055`). To test without a printed QR label, temporarily set **Test Label** on `Installer Assistant` to `IA|C01|D1|A1610.READER1|A4020E` (do not save `App.unity`). With `IA_READER=dummy-elsewhere` the cable appears on Reader 2 to exercise the zone check; with `IA_READER=dummy-tangled` the wire on 12V traces to another cable to exercise the bundle check. Append `|CTRL` to jump straight to the controller end.

## Current pipeline & components

1. **QR labels (`QrLabelScanner.cs`):** ZXing.Net `0.16.11` (`Assets/_Project/ThirdParty/ZXing/zxing.dll`, `ZXING_NET` enabled) decodes single or multiple QR codes on a worker thread. Format: `IA|C01|D1|A1610.READER1|A4020E|DEV` / `|CTRL` (see `Labels/CableLabel.cs`). When multiple distinct valid project labels appear in one frame, the app opens a frozen-frame picker.
2. **Terminal localisation (`locate.py`):** Coarse-to-fine matching per template JSON: ORB + MAGSAC++ homography + colour/block-plane refinement for the A1610 board (plus A1601 variant), and DISK + LightGlue ONNX (`ml/models/disk_lightglue_pipeline.onnx`) + 4-view housing refinement for the A4020-E reader.
3. **Wire reading (`pin_reader.py`):** Two-stage ExtraTrees `PinReader` (`ml/models/pins.joblib`, tracked in Git) predicting wire presence (change detection against empty reference) and colour with temperature-scaled confidence, plus optional A4020-E presence model (`ml/models/reader_presence.joblib`, tracked in Git). Falls back to `colour.py` (grey-world + CIE76) only if `pins.joblib` is absent.
4. **Zone survey (`readers/classical.py`):** Surveys `other_modules` on the A1610 board using the same homography; wires count above `IA_SURVEY_SURE` (default `0.8`) so `ZoneCheck` can catch cables plugged into the wrong block.
5. **Wire tracing (`tracing.py`):** Decodes all visible QR labels and grows colour-matched regions from each terminal (`this_cable`, `other_cable`, or `unknown`) for `BundleCheck`. `"unknown"` is always safe and never flags a fault.
6. **Second opinion (`second_opinion.py`):** Opt-in independent VLM comparison on `/compare` via Bailian (`qwen3.8-flash`) when `IA_BAILIAN_KEY_CSV` points to a local credentials CSV; returns `second_opinion_not_configured` so the app falls back to rules-only when unset.
7. **Evaluation (`ml/eval/`):** `evaluate.py`, `eval_locate.py`, `build_patches.py`, `train_pins.py`, `train_reader_presence.py`, and `report_figures.py`. Engineering logs live in `ml/LOG.md`, `ml/reader-optimization-log.md`, and `docs/packages/A-report-notes.md`.

## Rules for you

- Change the JSON contract in `schemas.py` and `PerceptionClient.cs` together, in one pull request.
- Nothing hard-coded in live mode: no fault, colour order or pin position in code. Layouts are templates, colours and temperature are fitted data files.
- Never commit photos, datasets, model weights or API keys (`.gitignore` covers `data/`, `ml/runs/`, `*.pt`, `secrets*.json`).
- `python -m pytest ml/tests` must pass before you merge.
