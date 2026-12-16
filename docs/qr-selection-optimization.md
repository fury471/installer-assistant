# Multi-QR Selection and Home Scan-Entry Optimization Log

Notes on the multi-QR disambiguation picker and Home scan-entry flow introduced in v14–v16 (`QrLabelScanner.cs`, `InstallerApp.Check.cs`, `InstallerApp.Pages.cs`, and `ReaderFlowChecks.cs`).

> **Note on external artifacts:** Rendered UI fixture PNGs, raw logs, and release APKs referenced below live outside Git.

---

## 2026-11-29 · Frozen-Frame Picker for Multiple Project QR Labels (v14)

### Method & Design
- Reuses the bundled ZXing.Net `0.16.11` [`BarcodeReaderGeneric.DecodeMultiple`](https://github.com/micjahn/ZXing.Net/blob/master/Source/lib/BarcodeReaderGeneric.cs) with QR-only decoding.
- Applies only when a single Live frame decodes **two or more distinct valid project labels** (`CableLabel.TryParse`). Non-project QR codes are ignored; duplicate stickers with identical payloads proceed automatically without prompting.

### Changes
- Single valid project label continues directly into the normal verification flow.
- Multiple valid project labels freeze the captured camera frame in a full-FOV preview (matching frame orientation/mirroring via a shared fitted container), draw numbered interactive pins directly over each QR code, and list each decoded label with its original `FrameId` and image coordinates.
- Cancelling returns to live scanning and skips the cached frame that triggered the picker so it does not immediately re-open.

### Verification & Results
- **ZXing & UI flow checks (`ReaderFlowCheckBatch.Run`):** `ALL PASSED: 79` (+14 checks over v13).
  - An `800 × 460` RGBA fixture containing two project labels (one rotated 90°) plus one unrelated QR code returned exactly 2 selectable choices preserving original frame IDs and positions (~30 ms per Editor decode coroutine).
  - Verified single-label auto-advance, project + unrelated QR auto-advance, duplicate-payload auto-advance, frozen-frame hold, pin alignment on 540 × 1200 D3D11 renders, cancel + stale-frame skip, and pairing-rule enforcement when picking an already-saved end.
- **Other suites:** `ArGeometryChecks.Run` `ALL PASSED: 115`; `tools/domain-tests` `ALL PASSED` (101 assertions); `pytest ml/tests` `63 passed`.
- **Android build:** v2-signed APK built (`82,076,340` bytes) and installed via `adb install -r`.

---

## 2026-11-30 · Collapsible Label List and Home Cable Switching (v15)

### Changes
- **Multi-QR picker:** Collapsed the label-list drawer by default so the frozen photo stays unobstructed; expanding shows at most 3 rows in a fixed-height scrollable container while numbered pins on the photo remain tappable in both states.
- **Home scan dock:** Added a red cross (`×`) button on the **Finish** card when at least one pending cable exists. Tapping it switches the dock to the neutral **Scan a cable** prompt without deleting pending Activity rows or saved first-end readings. Saving a new first end restores the normal **Finish** card.

### Verification & Results
- **`ReaderFlowCheckBatch.Run`:** `ALL PASSED: 97` (+18 checks covering 2-QR and 4-QR expand/collapse/scroll, texture reuse, Home dock cross toggle, and preserving pending readings/Activity entries).
- **Visual check:** Verified 4 rendered `540 × 1200` D3D11 screenshots (collapsed picker, expanded picker, Finish dock, Scan-a-cable dock).
- **Other suites:** `ArGeometryChecks.Run` `ALL PASSED: 115`; `tools/domain-tests` `ALL PASSED` (101 assertions); `pytest ml/tests` `63 passed`.
- **Android build:** v2-signed APK built (`82,076,895` bytes) and installed via `adb install -r`.

---

## 2026-11-30 · Explicit New-Check vs. Resume Intent on Home (v16)

### Motivation & Changes
- On-device testing of v15 showed that tapping the red cross on the Finish card changed the Home prompt, but scanning the same cable's label still resumed its previously saved first end inside `SelectCableForCheck`.
- **Behaviour:**
  - The neutral **Scan a cable** button after dismissing the Finish card passes an explicit **new-check intent**, isolating the scan at end 1 even if that cable has an unfinished reading.
  - Existing records remain intact until the installer confirms and saves the new first end, at which point only that cable's unfinished reading is replaced (other cables and completed reports are untouched).
  - Tapping a specific **Activity** row or the **Finish** card passes an explicit **resume intent** bound to that cable key, so existing pairing checks reject labels from other cables or the same end.

### Verification & Results
- Red-test check on v15 failed the new assertion (*"Scan a cable after the cross starts at end one even for the same cable"*); candidate passed cleanly.
- **`ReaderFlowCheckBatch.Run`:** `ALL PASSED: 105` (+8 checks covering two pending cables, cross → new check → cancel preserving old entry, Activity resume rejecting wrong cable, and saving a fresh first end replacing only that cable).
- **Other suites:** `ArGeometryChecks.Run` `ALL PASSED: 115`; `tools/domain-tests` `ALL PASSED` (101 assertions); `pytest ml/tests` `63 passed`.
- **Android build:** v2-signed APK built (`82,082,831` bytes) and installed via `adb install -r`.
