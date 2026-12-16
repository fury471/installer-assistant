# AR Terminal Overlay Optimization Log

For Package B setup and offline replay commands, see [Package B · AR runtime](packages/B-ar-runtime.md) and [AR geometry checks](../tools/ar-checks/README.md). For perception and empty-slot scoring notes, see [Reader empty-slot optimization log](../ml/reader-optimization-log.md).

> **Note on external artifacts:** Raw phone captures, intermediate logs, and signed release APKs referenced below live outside Git (in the gitignored `data/` folder or external build archives).

---

## 2026-11-23 · Initial-Scan Drift and Brief-Mismatch Jump (v8)

### Method & References
- **Zero-mean normalised cross-correlation (ZNCC):** Reuses the existing C# sparse template matcher (`ArPinImageMatcher.cs`, conceptually equivalent to OpenCV `TM_CCOEFF_NORMED`; Lewis, *Fast Template Matching*, Vision Interface 1995, pp. 120–123).
- **Confidence-gated hold:** Keeps verified pin positions during brief tracking/matching dropouts instead of snapping back to stale projections (inspired by correlation-peak quality gating in Bolme et al., CVPR 2010, [doi:10.1109/CVPR.2010.5539960](https://doi.org/10.1109/CVPR.2010.5539960)).
- **Anchor-local coordinates:** Follows [ARCore pose conventions](https://developers.google.com/ar/reference/c/group/concepts) by evaluating relative camera motion in anchor-local coordinates so ARCore map updates do not distort motion thresholds.

### Scope & Changes
- **Target:** Android Live mode on a stationary AXIS A4020-E reader after a valid initial read.
- **File changed:** `unity/InstallerAssistant/Assets/_Project/Scripts/AR/ArRig.cs`.
- **Behaviour:**
  - Near the initial-read pose (within `35 mm` and `12°` of the root anchor before re-anchoring), reject texture corrections larger than half a physical pin pitch.
  - Require two mutually consistent observations separated by at most three sampling intervals before adopting a row correction, and average them.
  - During a brief texture mismatch, continue projecting the confirmed row while the camera stays within four pin pitches and `6°` of the last confirmed pose; larger motion hands control back to AR anchors and background re-reads.

### Verification & Results
- **Replay on v7 Android log** (84 records, 69 terminal samples): v7 had shown ~30 px upward jumps relative to pure AR projection on the first three near-pose samples after frame 18, and reverted by `77.5 px` and `101.4 px` during two brief mismatch windows (camera moved only `9.9 mm / 0.53°` and `5.16 mm / 1.28°`, while world coordinates shifted ~2 m from an ARCore map update).
- **v8 replay:** Blocked 3/3 large initial-scan shifts and preserved confirmed rows across both mismatch windows. Duplicate timestamps, expired candidates, conflicting positions, and incomplete rows did not overwrite valid state.
- **Automated suites:**
  - `ArGeometryChecks.Run`: `ALL PASSED: 395` (+22 new checks; desktop matcher loop mean `1.856 ms` vs `1.774 ms` in v7).
  - `ReaderFlowCheckBatch.Run`: `ALL PASSED: 93`.
  - `tools/domain-tests`: `ALL PASSED` (101 assertions).
- **Android build:** v2-signed APK built (`63,294,064` bytes). On-device physical alignment accuracy and frame time remained to be verified on hardware.

---

## 2026-11-23 · Multi-View Reference Selection for Oblique Reader Angles (v9)

### Method & References
- **Multiple verified keyframes:** Keeps the initial-read reference and stores up to two additional verified reader views for oblique viewing angles (inspired by multi-keyframe tracking in Klein & Murray, ISMAR 2007, [doi:10.1109/ISMAR.2007.4538852](https://doi.org/10.1109/ISMAR.2007.4538852)).
- **Why not parallax depth refinement alone:** Checking `AnchorFusion.cs` against frame 23's log (`53.3 mm` and `57.2 mm` camera moves) showed conflicting depth multipliers (`0.799×` vs `1.310×`), so single-depth adjustment could not explain oblique drift (cf. Hartley & Sturm, *Triangulation*, CVIU 1997, [doi:10.1006/cviu.1997.0547](https://doi.org/10.1006/cviu.1997.0547)).

### Scope & Changes
- **File changed:** `unity/InstallerAssistant/Assets/_Project/Scripts/AR/ArRig.cs`.
- **Behaviour:**
  - Always retain the initial-read reference and prefer it near the starting angle.
  - Cache up to 2 extra full-row views confirmed by the v8 two-frame consistency rule when separated by at least `9°` from existing references and within `22°` of the view that matched them.
  - Select the nearest reference by angular distance while still running only one correlation search per sample; fall back to the initial reference on mismatch instead of permanently replacing it (permanent replacement dropped oblique recall from 5/10 to 2/10 in an ablation).

### Verification & Results
- **Baseline issue (v8 phone log):** 0/24 texture corrections succeeded once the phone rotated ≥20° from the initial pose (up to `65.0°`).
- **Controlled session-3 replay** (60 oblique reference–target pairs across 12 target photos with injected `(12, -9)` px shift on the 320 px grid):
  - Initial reference only: `17/60` recovered.
  - Oblique reference only: `22/60` recovered.
  - Nearest reference with initial-reference fallback: `26/60` recovered (room light `16/30 → 25/30`, flash `1/30 → 1/30`), with `0` false acceptances beyond half a pin pitch.
- **Automated suites:**
  - `ArGeometryChecks.Run`: `ALL PASSED: 407` (+12 checks; desktop matcher mean `1.878 ms`).
  - `ReaderFlowCheckBatch.Run`: `ALL PASSED: 93`; `tools/domain-tests`: `ALL PASSED` (101 assertions).
- **Android build:** v2-signed APK built (`82,085,772` bytes).

---

## 2026-11-29 · Controller Overlay Drift After Leaving View (v12)

### Method & References
- **Shared local anchor:** Follows [ARCore *Working with Anchors*](https://developers.google.com/ar/develop/anchors) by keeping all 8 controller pins under one shared local anchor, then gating visibility after tracking loss or out-of-view return until background perception re-verifies the row.

### Scope & Changes
- **Target:** Android Live mode on a stationary AXIS A1610 controller after looking away (>3 s) and returning.
- **Files changed:** `ArRig.cs`, `InstallerApp.Check.cs`, `ArGeometryChecks.cs`.
- **Behaviour:** Hide stale controller pin markers after out-of-view or tracking loss until a background check confirms the anchor within half a pin pitch (single frame) or re-anchors from two consistent new observations. Prevent stale candidates from crossing visibility gaps.

### Verification & Results
- Baseline (`4113ac4`) kept stale controller projections visible after a simulated 4 s out-of-view gap.
- Candidate hid stale projections, rejected single/duplicate/stale frames under a 3-pitch offset, and restored 8/8 pins (`0.000` pitch max error) after two consistent observations while keeping immediate reader return.
- **Automated suites:** `ArGeometryChecks.Run` `ALL PASSED: 86` (+11 checks), `ReaderFlowCheckBatch.Run` `ALL PASSED: 65`, `tools/domain-tests` `ALL PASSED` (101 assertions), `pytest ml/tests` `63 passed`.
- **Android build:** Deployed to phone (`59,827,619` bytes, v2 signed).

---

## 2026-11-29 · Local Texture Recovery for Controller Return (v13)

### Motivation & Changes
- On-device v12 logs showed 37/37 controller re-entry samples where the old anchor had returned to view but remained hidden waiting for a slow background HTTP re-read.
- **Files changed:** `ArRig.cs`, `ArPinImageMatcher.cs`, `ArGeometryChecks.cs`.
- **Behaviour:**
  - Removed the v12 controller hide-and-wait gate so world projection renders immediately on return.
  - Extended `ArPinImageMatcher` to the A1610 controller (using its own pin spacing) with an expanded `±96 px` fallback search when narrow matching fails during recovery.
  - Added coarse-to-fine pre-screening (1 in 5 samples, ZNCC threshold `0.55`) before full scoring (`0.82` correlation, `0.07` peak margin, two-frame consistency) and set the expanded-search interval to `0.24 s`, reducing dual-match desktop cost from `53.1 ms` to `11.1 ms` (real A1610 frame) and `12.0 ms` (synthetic fixture).

### Verification & Results
- On a real A1610 frame (`f165`) shifted by `(60, -12)` px on the `320 × 180` grid (beyond the narrow `±28 px` window), two consistent observations restored 8/8 pins with `0.000` pitch max error; blank and repetitive textures were rejected.
- **Automated suites:**
  - `ArGeometryChecks.Run`: `ALL PASSED: 115`.
  - `ReaderFlowCheckBatch.Run`: `ALL PASSED: 65`.
  - `tools/domain-tests`: `ALL PASSED` (101 assertions).
  - `pytest ml/tests`: `63 passed`.
- **Android build:** v2-signed APK built (`63,288,431` bytes) and installed via `adb install -r`.
