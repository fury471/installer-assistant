# Package B · AR runtime and device

> **Target hardware:** AXIS A1610 controller + AXIS A4020-E reader (`A1610.READER1` / `A1610.READER2` / `A4020E`). Earlier A1601 bench measurements and the `A1610_A1601.jpg` template variant retain their original provenance as a separate hardware variant.

**Goal:** The live camera view: real AR frames for the readers, and markers that stay locked to the terminals while the phone moves. The app runs on Android from `Scenes/App.unity` and falls back to a webcam + optical-flow tracker in the Unity Editor.

## You own

- `Scripts/AR/` (`ArCameraView`, `ArRig`, `AnchorFusion`, `ArPinImageMatcher`, `CameraImageGeometry`, `PlaneTracker`, `ArRecords`, `Editor/ArGeometryChecks`, `Editor/PlaneTrackerChecks`; the contract `ICameraView.cs` is shared)
- `Scenes/App.unity`: AR session, camera setup, and build list
- Player settings, XR Plug-in Management, Android builds

## Get it running (30 minutes)

1. Start the perception service on port `5055` (see `A-perception.md`), open `Scenes/App.unity` (already in **Mode = Live** with `perceptionUrl = http://localhost:5055`), and press Play. In the Editor, `ArCameraView` uses the webcam + `PlaneTracker` optical-flow fallback.
2. On Android over USB: run `adb reverse tcp:5055 tcp:5055` so the phone reaches the laptop service at `http://localhost:5055`. Over Wi-Fi: set `perceptionUrl` to the laptop's LAN IP and keep **Player → Other Settings → Allow downloads over HTTP** enabled.

## Implemented AR pipeline

1. **Runtime AR rig (`ArRig.Create`):** Creates `ARSession`, `XROrigin`, `ARCameraManager`, `ARCameraBackground`, `TrackedPoseDriver`, `ARRaycastManager`, `ARPlaneManager`, `ARPointCloudManager`, and `ARAnchorManager` around `Camera.main` on Android (`SeeThrough = true`).
2. **Async CPU frames:** `ARCameraManager.TryAcquireLatestCpuImage` → async RGBA32 conversion (`MirrorX`) → `CameraFrame` stamped with acquisition-time intrinsics and camera pose.
3. **Anchors & fusion (`CameraImageGeometry`, `AnchorFusion`, `ArRig`):** Casts rays from CPU-image intrinsics + display quarter-turn, estimates initial depth from physical pin spacing (5.0 mm controller, 5.8 mm reader), triangulates pins across periodic background re-reads (`KeepMarksAligned`), and holds each end under one `ARAnchor`.
4. **Local visual tracking & recovery (`ArPinImageMatcher`):** Refines and recovers pin rows between re-reads using sparse grayscale ZNCC template matching, two-frame consistency gating, multi-view oblique references (reader), and coarse-to-fine expanded recovery (controller). See `docs/ar-overlay-optimization.md`.
5. **Torch, snapshots & logs:** Android flashlight toggle, frame-to-`Texture2D` snapshots for linked end references, and optional JSONL geometry logs + three-finger screenshot capture (`ArRecords.cs`).
6. **Editor webcam fallback (`PlaneTracker.cs`):** Shi-Tomasi corners + pyramidal Lucas-Kanade optical flow + RANSAC affine tracking between webcam frames.

## State on 14 Nov 2026 (Yu, covering B)

- Marks: each pin is triangulated from every read of its end (`AR/AnchorFusion.cs`), rays from the CPU image's
  intrinsics, marks held by an ARCore anchor; the app re-reads in the background every 3 s while marks are shown.
  Why and the simulation: `tools/ar-checks/README.md`, `ml/LOG.md` (14 Nov).
- Records: `AR/ArRecords.cs` writes `ar-records/*.jsonl` on the phone; `ml/tools/ar_records.py` measures them.
- Switches on `ArCameraView` (Inspector, `App.unity` → Installer Assistant): `arIntrinsicsRays`, `arFuseReads`,
  `arHoldWithArAnchor`, `arRecords`; on `InstallerApp`: `keepMarksAligned`, `alignEverySeconds`. All default on;
  turning `arFuseReads` and `keepMarksAligned` off gives the 2 Nov behaviour, for an A/B test.

### Phone test that leaves records (about 20 minutes)

1. Laptop: start the service with the frame log on (PowerShell, repo root):
   `$env:IA_SAVE_FRAMES = "data/live/2026-11-14-ar"`, then
   `python -m uvicorn ml.perception_service.app:app --host 0.0.0.0 --port 5055`, and
   `adb reverse tcp:5055 tcp:5055` with the phone on USB.
2. Phone: install the new build. Controller end first: read, then **move the phone slowly 5–10 cm sideways and
   up/down** for ~10 s while the marks are shown (the app reads again every 3 s), then hold still. Look at whether
   the marks stay on the holes. Three-finger tap to save a screenshot whenever they look wrong.
3. Tilt test: the same with the phone at ~30–40° to the block (look at it from the side).
4. Device end: the same.
5. Laptop: `adb pull /sdcard/Android/data/com.unity.template.ar_mobile/files/ar-records data/ar-records`, then
   `python ml/tools/ar_records.py data/ar-records --frames data/live/2026-11-14-ar --csv data/ar-records/reads.csv`.
   Look at `data/ar-records/review/*.jpg` (green ring: where the reader finds the pin now; red dot: where the mark was).

### Laptop test with a phone as the camera (added 14 Nov, evening)

In the Editor there is no AR pose; the webcam view keeps the marks on the pins by following the picture
(`AR/PlaneTracker.cs`) and by the quiet re-reads. Steps:

1. Phone as webcam (iVCam), preview window on the laptop closed.
2. Service (PowerShell, repo root, `conda activate installer-ml`):
   `$env:IA_SAVE_FRAMES = "data/live/<date>-editor"`, optionally `$env:IA_SHARP_SCALE = "0.6"` (iVCam's video is
   softer than the phone's own camera image the blur threshold was set on), then
   `python -m uvicorn ml.perception_service.app:app --host 127.0.0.1 --port 5055`.
3. Unity: `App.unity`, Installer Assistant: Mode = Live, Perception Url = `http://127.0.0.1:5055`; Play, Game view
   in a portrait size.
4. Hold the phone 20-40 cm from the block. After the read, move it slowly: the marks should stay on the holes;
   when tracking is lost the marks are hidden; the next successful position-only read can restore them.
   Recovery depends on the service locating the terminals and is not guaranteed within a fixed time.
   Switches: `ArCameraView.webcamTracking`, `InstallerApp.keepMarksAligned`, `burstFrames`.

For iVCam, enable full-resolution access, select Full HD and 30 fps, and check the PC client's output size.
Unity requests 1920 × 1080 by default; true portrait output is 1080 × 1920 and should use matching request values.
The console logs requested versus received dimensions. Verify that the source fills the output frame without
black sidebars: a portrait image padded into landscape was rejected by the current reader in saved-frame replay.
Unity's portrait Game view alone does not establish the camera frame's actual size or orientation.

## Rules for you

- `App.unity` is yours: others never save it. Others test in their own Sandbox scenes.
- Keep `Blueprint_Demo.unity` out of the AR setup: it is the Wizard-of-Oz fixture.
- A change to `ICameraView` or `CameraFrame` needs all three to approve.
