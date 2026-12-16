# Installer Assistant

An Android AR app that helps technicians verify finished cable wiring before leaving a site. Scan a cable's QR label at either end, inspect wire colours in place with AR markers locked to the physical terminals, catch miswired pins or wrong modules before power-up, and follow on-device fix arrows right where you stand.

Built in Unity for Android with a companion Python perception service as part of **MAMN60 (Augmented Reality Interaction)** at LTH, Lund University, in collaboration with **Axis Communications** for the **AXIS A1610 Network Door Controller** and **AXIS A4020-E Reader**.

## Key Features

- **Either-end-first QR workflow:** Each cable carries paired QR labels encoding its plan (`IA|<cable>|<door>|<controller module>|<device module>|CTRL/DEV`). Start at either the reader or controller, resume unfinished cables later, and disambiguate multiple visible labels in a frozen-frame picker.
- **Multi-stage verification:** Combines a **zone check** (is the cable plugged into the planned controller block?), a **bundle check** (do the wires trace back to this cable's label?), and a deterministic **rule check** grounded in the Axis manuals — generating minimal swap, move, connect, or remove instructions and fixing swaps at whichever end the installer is holding.
- **Live AR overlays & perception:** Anchors markers to physical pins on Android using ARCore CPU-image intrinsics rays, multi-view triangulation (`AnchorFusion`), shared `ARAnchor`s, and local grayscale template tracking (`ArPinImageMatcher`). Wire localisation and colour reading run in a local Python service (`ORB` / `DISK + LightGlue` + calibrated ExtraTrees models).
- **Human-in-the-loop confidence & opt-in AI second opinion:** Low-confidence readings (< 80 %) or disagreements with an optional independent VLM comparison (`/compare`) turn **amber** so the installer always has the final word; when unconfigured, the app falls back cleanly to rules-only verdicts.
- **Wizard-of-Oz mode & study logging:** Runs the exact same app, UI, rules, and verdicts on bench photos with keyboard operator controls for offline demos and user studies, exporting time-stamped CSV session logs.

---

## Quick Start

### For Users (Android)

> **Requirements:** ARCore-supported Android phone with **Google Play Services for AR** installed. Portrait orientation only.

1. **Start the perception service on a laptop** (see [Run Live Mode](#run-live-mode-perception-service--webcam-or-android) below) and connect via USB (`adb reverse tcp:5055 tcp:5055`) or the same Wi-Fi network.
2. **Scan a cable:** Tap **Scan a cable** on Home and hold the phone 20–30 cm from either end's QR label. If multiple labels are in frame, tap the numbered pin or pick the label from the list.
3. **Confirm the first end & walk:** Confirm the detected wire colours (edit any amber wire with a tap) and save. Follow the prompt to the opposite end (or tap **Finish later** to keep it waiting on Home).
4. **Verify & fix:** Scan the second end to run the check. Follow any red AR fix arrows (or confirm amber wires against the linked snapshot of the first end), recheck until all wires are green, and save the report. *(Three-finger tap captures a diagnostic screenshot when AR recording is enabled.)*

### For Developers

#### Prerequisites

- **Unity `6000.3.24f1`** *(exact version required)* with **Android Build Support**, **OpenJDK**, and **Android SDK & NDK Tools**
- **.NET 8+ SDK** for the pure-C# domain tests (`tools/domain-tests`)
- **Python 3.10+** for the perception service (`ml/perception_service`) and its test suite

#### Run in the Unity Editor (Wizard of Oz)

1. Clone the repository and open `unity/InstallerAssistant/` in Unity Hub.
2. Open `Assets/_Project/Scenes/Blueprint_Demo.unity` *(the frozen Wizard-of-Oz fixture)* — or open `App.unity` and temporarily set **Mode = Wizard of Oz** on `Installer Assistant` without saving.
3. Set the Game view to portrait **`1080 × 2340`**, press **Play**, and click the Game view once to enable operator keys:

| Key | Action |
| --- | --- |
| `R` | Restart at Home with a fresh site visit |
| `1` / `2` | Start a fresh check at the reader end / controller end |
| `S` | Skip to the second end (auto-fills the first end) |
| `3` / `4` | Select planted fault 1 (A/B swapped + missing controller label) / fault 2 (B wire on O2 pin 6) |
| `K` | Toggle click-to-calibrate terminal positions on the current photo (`Esc` to stop) |
| `H` | Hide or show the operator hint line |

#### Run Live Mode (Perception Service + Webcam or Android)

1. From the repository root, install Python dependencies, download the LightGlue ONNX model (~50 MB, SHA-256 verified), and start the service on port `5055` (matching `App.unity`):
   ```powershell
   python -m pip install -r ml/requirements.txt
   python ml/tools/get_models.py
   python -m uvicorn ml.perception_service.app:app --host 0.0.0.0 --port 5055
   ```
   *(Optional environment variables: `IA_READER=dummy|dummy-elsewhere|dummy-tangled` for plumbing tests, `IA_BAILIAN_KEY_CSV=<path>` to enable the opt-in `/compare` VLM second opinion, and `IA_SAVE_FRAMES=data/live/<date>` to log incoming frames. See [`ml/README.md`](ml/README.md) for all options.)*
2. **In the Unity Editor:** Open `Assets/_Project/Scenes/App.unity` (configured for **Mode = Live** at `http://localhost:5055`) and press **Play**. The Editor automatically falls back to your webcam with `PlaneTracker` optical flow. To skip physical QR scanning during development, temporarily set **Test Label** on `Installer Assistant` to `IA|C01|D1|A1610.READER1|A4020E`.
3. **On Android:** Connect the phone over USB, forward port `5055`, and build `App.unity` via **File → Build Profiles → Android → Build And Run**:
   ```powershell
   adb reverse tcp:5055 tcp:5055
   ```
   For Wi-Fi instead of USB, point `perceptionUrl` on `Installer Assistant` to your laptop's LAN IP (e.g. `http://192.168.1.20:5055`) with **Allow downloads over HTTP** enabled in Android Player Settings.

#### Run Automated Tests

```powershell
# Pure-C# domain & verification rules (101 assertions)
dotnet run --project tools/domain-tests

# Python perception service, geometry, tracing & contract tests
python -m pytest ml/tests
```

Unity Editor batch suites for AR geometry (`ArGeometryChecks.Run`) and UI/QR flow recovery (`ReaderFlowCheckBatch.Run`) are documented in [`tools/ar-checks/README.md`](tools/ar-checks/README.md) and [`tools/reader-flow-checks/README.md`](tools/reader-flow-checks/README.md).

---

## Architecture

There is **one app** (`Scripts/App`) that never talks to the camera, perception models, or disk directly. All external capabilities sit behind five frozen contracts wired at startup by a single **Composition Root** (`App/Composition.cs`), over a pure-C# domain (`Scripts/Verification` + `Labels/CableLabel`) with zero Unity references.

### 1. Layer & Contract Boundaries

```text
  ┌──────────────────────────────────────────────────────────────────┐
  │                 App & UI (Scripts/App · Scripts/UI)              │
  │  InstallerApp (.cs / .Pages / .Check) · Composition · FrameQuality│
  │  UiKit (WCAG AA design system) · ArOverlay (adaptive TagLayout)  │
  └───────────────┬──────────────────────────────────┬───────────────┘
                  │                                  │
                  ▼                                  ▼
  ┌─────────────────────────────────┐  ┌─────────────────────────────┐
  │       Contracts & Adapters      │  │   Shared Domain (Pure C#)   │
  │  ICameraView · ILabelScanner    │  │  Scripts/Verification/      │
  │  IWireReader · ISecondOpinion   │  │  AxisCatalog · RuleChecker  │
  │  IRecordStore                   │  │  VerdictCombiner · ZoneCheck│
  │  Live adapters ◄──► WizardOfOz  │  │  BundleCheck · CableLabel   │
  └───────────────┬─────────────────┘  └─────────────────────────────┘
                  │ HTTP / JSON (/health, /read, /compare)
                  ▼
  ┌──────────────────────────────────────────────────────────────────┐
  │              ml/perception_service (Python · FastAPI)            │
  │  locate (ORB / DISK+LightGlue) · pin_reader (ExtraTrees)         │
  │  tracing (bundle check) · second_opinion (opt-in Bailian VLM)    │
  └──────────────────────────────────────────────────────────────────┘
```

- **Pure-C# domain:** `Scripts/Verification/` and `Scripts/Labels/CableLabel.cs` have no `UnityEngine` dependency and compile directly in `tools/domain-tests`.
- **Isolated Wizard of Oz:** `Scripts/App/` never references `Scripts/WizardOfOz/`; `WizardOfOzRig` plugs in through `IServiceSource`.

### 2. Contracts & Modes

| Contract | Owner | Live Mode (`App.unity`) | Wizard of Oz (`Blueprint_Demo.unity`) |
| --- | --- | --- | --- |
| `ICameraView` | B | `ArCameraView` (`ArRig` ARCore on Android; webcam + `PlaneTracker` in Editor) | `PhotoCameraView` (bench photos + click calibration) |
| `ILabelScanner` | A | `QrLabelScanner` (ZXing.Net worker-thread single & multi-QR) | `WozLabelScanner` |
| `IWireReader` | A | `PerceptionWireReader` → `POST /read` (`classical-3`) | `WozWireReader` (scripted layout readings) |
| `ISecondOpinion` | A | `PerceptionSecondOpinion` → `POST /compare` (opt-in VLM; rules-only fallback) | `WozSecondOpinion` (planted disagreement) |
| `IRecordStore` | C | `JsonRecordStore` (`persistentDataPath/installer-assistant-records.json`) | `InMemoryRecordStore` |

### 3. Verification Flow

```text
Scan QR label ──► First end read & confirm ──► Save & walk (or Finish later)
                                                        │
                                                        ▼
Scan 2nd label ──► Zone check (controller) ──► Bundle check (wire traces)
                                                        │
                                                        ▼
                   Rule check + opt-in 2nd opinion ──► Verdict per pin
                           │                                   │
                    (red / amber)                         (all green)
                           ▼                                   ▼
                   Fix where you stand ──► Recheck          Verified
                   (or walk to controller)             (Report + CSV log)
```

- **Fix where you stand:** Because Axis OSDP wiring carries no fixed wire-colour code, faults that only permute the cable's own wires (e.g., A/B swapped) are fixed at whichever end the installer is holding. Only controller-specific faults (extra, loose, or wrong-pin wires like pin 6 `O2`) send the installer back to the controller.

### 4. Where to Make Common Changes

| If you want to… | Start here | Tests |
| --- | --- | --- |
| Add a device, module, or wiring rule | `Scripts/Verification/AxisCatalog.cs`, `RuleChecker.cs`, `Labels/CableLabel.cs` | `dotnet run --project tools/domain-tests` |
| Change verdict thresholds, zone, or bundle checks | `Scripts/Verification/ControllerCheck.cs`, `ZoneCheck.cs`, `BundleCheck.cs` | `dotnet run --project tools/domain-tests` |
| Edit app screens, check flow, or multi-QR picker | `Scripts/App/InstallerApp.*.cs`, `Scripts/UI/UiKit.cs`, `ArOverlay.cs` | `ReaderFlowCheckBatch.Run` |
| Work on AR anchoring, fusion, or webcam tracking | `Scripts/AR/ArRig.cs`, `AnchorFusion.cs`, `ArPinImageMatcher.cs`, `PlaneTracker.cs` | `ArGeometryChecks.Run` |
| Change terminal localisation, wire reading, or tracing | `ml/perception_service/locate.py`, `pin_reader.py`, `tracing.py`, `readers/classical.py` | `python -m pytest ml/tests` |
| Change the perception HTTP/JSON schema | `ml/perception_service/schemas.py`, `Scripts/Detection/PerceptionClient.cs`, `ml/perception_service/README.md` | `python -m pytest ml/tests` |
| Print new QR cable flag labels | `tools/labels/make_flags_v2.py` | Manual print & scan check |
| Retrain pin models or regenerate report figures | `ml/eval/build_patches.py`, `train_pins.py`, `report_figures.py` | `python -m pytest ml/tests` |

### 5. Repository Layout

```text
.
├── unity/InstallerAssistant/         # Unity project (Unity 6000.3.24f1)
│   └── Assets/_Project/
│       ├── Scenes/                   # App.unity (Live), Blueprint_Demo.unity (WoZ), Sandbox/
│       ├── Scripts/
│       │   ├── App/                  # InstallerApp, Composition, FrameQuality, ReaderFlowChecks
│       │   ├── AR/                   # ICameraView, ArCameraView, ArRig, AnchorFusion, PlaneTracker
│       │   ├── Labels/               # CableLabel, ILabelScanner, QrLabelScanner
│       │   ├── Detection/            # CameraFrame, IWireReader, PerceptionClient/WireReader
│       │   ├── AI/                   # ISecondOpinion, PerceptionSecondOpinion
│       │   ├── Records/              # IRecordStore, JsonRecordStore, SessionLog
│       │   ├── Verification/         # Pure-C# AxisCatalog, RuleChecker, ZoneCheck, BundleCheck
│       │   ├── UI/                   # UiKit design system, ArOverlay & TagLayout
│       │   └── WizardOfOz/           # WizardOfOzRig, PhotoCameraView, WozServices, DemoLayout
│       ├── Config/                   # DemoLayout / DemoLayout2 ScriptableObjects
│       ├── Fonts/                    # Inter Regular & SemiBold (SIL OFL)
│       ├── Textures/                 # Bench photos for Wizard-of-Oz mode
│       └── ThirdParty/ZXing/         # Bundled ZXing.Net 0.16.11 (Apache-2.0)
├── ml/
│   ├── perception_service/           # FastAPI service, templates, readers, tracing, second opinion
│   ├── models/                       # pins.joblib & reader_presence.joblib (Git); LightGlue ONNX (downloaded)
│   ├── eval/                         # Dataset patch builder, trainers, evaluation, report figures
│   ├── tools/                        # Model downloader, annotation, frame review, AR record analysis
│   └── tests/                        # Pytest contract, geometry, model, and tracing tests
├── tools/
│   ├── domain-tests/                 # .NET console test suite for pure-C# verification domain
│   ├── ar-checks/                    # Guide for Unity batch AR geometry & tracker checks
│   ├── reader-flow-checks/           # Guide for Unity batch UI & QR flow checks
│   └── labels/                       # Printable v2 QR flag-label generator
├── docs/                             # Setup, architecture, design rationale, package & optimization docs
└── data/                             # Gitignored local captures & datasets (shared-drive link in data/README.md)
```

### Team Ownership & Contributing Guidelines

| Package | Owner | Owns (Code) | Owns (Scenes) |
| --- | --- | --- | --- |
| **A · Perception & AI** | Yu | `Scripts/Detection/`, `Scripts/AI/`, `Labels/QrLabelScanner.cs`, `ml/` | `Scenes/Sandbox/Perception_Test.unity` |
| **B · AR Runtime & Device** | Xiaoxin | `Scripts/AR/` (except `ICameraView.cs`), Player & XR settings, Android builds | `Scenes/App.unity` |
| **C · App, Records & Study** | Yaoju | `Scripts/App/`, `Scripts/Records/`, `Scripts/UI/`, `Scripts/WizardOfOz/`, `docs/` | `Scenes/Blueprint_Demo.unity` |
| **Shared (all three approve)** | All | `Scripts/Verification/`, `Labels/CableLabel.cs`, contract files (`ICameraView`, `CameraFrame`, `ILabelScanner`, `IWireReader`, `ISecondOpinion`, `IRecordStore`, `App/Services.cs`), `schemas.py` ⇄ `PerceptionClient.cs` | — |

- Use exact Unity **`6000.3.24f1`**; never commit `Library/`, `Temp/`, `Logs/`, `.apk` builds, raw photos (`data/`), large ONNX weights, or API keys (`secrets*.json`, `.env`).
- Always commit Unity `.meta` files alongside assets and never save a scene owned by another package.
- Work on `name/topic` branches and merge into `main` via pull request (1 reviewer normally; all 3 for shared contracts).
- Keep `main` green: 0 Unity errors, `dotnet run --project tools/domain-tests` passes, `python -m pytest ml/tests` passes, and `Blueprint_Demo.unity` runs cleanly.

---

## Documentation

Browse [`docs/README.md`](docs/README.md) for the full index:

- **Getting Started & Architecture:** [`docs/setup-guide.md`](docs/setup-guide.md), [`docs/architecture.md`](docs/architecture.md), [`docs/blueprint-demo.md`](docs/blueprint-demo.md), [`docs/work-split-plan.md`](docs/work-split-plan.md)
- **Design Rationale & References:** [`docs/design-rationale.md`](docs/design-rationale.md), [`docs/references.md`](docs/references.md), [`docs/references-ieee.md`](docs/references-ieee.md), [`docs/references.bib`](docs/references.bib)
- **Package Guides:** [`docs/packages/A-perception.md`](docs/packages/A-perception.md), [`B-ar-runtime.md`](docs/packages/B-ar-runtime.md), [`C-app.md`](docs/packages/C-app.md), [`A-report-notes.md`](docs/packages/A-report-notes.md)
- **Engineering & Optimization Logs:** [`docs/ar-overlay-optimization.md`](docs/ar-overlay-optimization.md), [`docs/qr-selection-optimization.md`](docs/qr-selection-optimization.md), [`ml/LOG.md`](ml/LOG.md), [`ml/reader-optimization-log.md`](ml/reader-optimization-log.md)
- **Perception Contract:** [`ml/perception_service/README.md`](ml/perception_service/README.md)
