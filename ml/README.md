# `ml/` — Perception Service & Evaluation (Package A)

> **Target hardware:** AXIS A1610 Network Door Controller (`A1610.READER1` / `A1610.READER2`) + AXIS A4020-E Reader (`A4020E`). Earlier A1601 captures and the `A1610_A1601.jpg` template variant retain their original provenance as a separate hardware variant.

## Contents

| Path | Description |
| --- | --- |
| [`perception_service/`](perception_service/README.md) | FastAPI HTTP service called in Live mode: `GET /health`, `POST /read` (terminal localisation, wire presence & colour, zone survey, bundle tracing), and `POST /compare` (opt-in VLM second opinion) |
| `models/` | Trained models: `pins.joblib` and `reader_presence.joblib` (tracked in Git); `disk_lightglue_pipeline.onnx` (downloaded via `ml/tools/get_models.py`, gitignored) |
| `eval/` | Patch extraction, model training (`train_pins.py`, `train_reader_presence.py`), localisation & colour evaluation (`evaluate.py`, `eval_locate.py`), and IEEE report figure generation (`report_figures.py`) |
| `tools/` | Bench utilities: `get_models.py`, `random_wirings.py`, `rename_photos.py`, `annotate.py`, `calibrate_reader_block.py`, `send_frame.py`, `review_frames.py`, `ar_records.py`, `live_patches.py` |
| `tests/` | Unit & contract tests (`python -m pytest ml/tests`) |
| [`LOG.md`](LOG.md) | Chronological perception & latency engineering log |
| [`reader-optimization-log.md`](reader-optimization-log.md) | Offline diagnostic log for A4020-E empty-slot detection |

## Quick Start

From the repository root:

```powershell
python -m pip install -r ml/requirements.txt
python ml/tools/get_models.py
python -m pytest ml/tests
python -m uvicorn ml.perception_service.app:app --host 0.0.0.0 --port 5055
```

*(Use `--port 5055` for `App.unity`, or `--port 8000` for `Perception_Test.unity` / code defaults.)*

## Environment Variables

| Variable | Default | Purpose |
| --- | --- | --- |
| `IA_READER` | `classical` | Backend reader: `classical` (`classical-3`, default), `dummy` / `dummy-correct`, `dummy-unknown`, `dummy-elsewhere`, `dummy-tangled` |
| `IA_BAILIAN_KEY_CSV` | *(unset)* | Path to a local Bailian credentials CSV enabling `/compare` second opinion (`qwen3.8-flash`); unset returns `second_opinion_not_configured` (rules-only fallback) |
| `IA_SAVE_FRAMES` | *(unset)* | Directory to log every `/read` request, response JSON, raw image, and `index.csv` (kept under gitignored `data/`) |
| `IA_SURVEY_SURE` | `0.8` | Minimum wire confidence on `other_modules` to count in the controller zone survey |
| `IA_SHARP_SCALE` | `1` | Multiplier on per-template Laplacian sharpness thresholds (`A1610`: 450, `A4020E`: 150; `0` disables blur rejection) |
| `IA_TRUST_MIN` | `0.25` | Minimum CIELAB block-agreement ZNCC required before reading pins |
| `IA_ORT_THREADS` | `0` | Intra-op thread count for ONNX Runtime LightGlue (`0` = runtime default) |

Never commit photos, datasets, training runs, large model weights (`*.onnx`, `*.pt`), or API keys (`.gitignore` excludes `data/`, `ml/runs/`, `secrets*.json`, `.env`).
