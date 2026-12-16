# Package C · App, records and study

**Goal:** the app around the check is complete and robust, records survive closing the app, and the user study can be run and logged.

## You own

- `Scripts/App` (`InstallerApp`, `Composition`), `Scripts/Records`, `Scripts/UI`, `Scripts/WizardOfOz`
- `Scenes/Blueprint_Demo.unity` – the Wizard-of-Oz fixture
- `docs/`

## Get it running (15 minutes)

1. `Scenes/Blueprint_Demo.unity` (or `App.unity` in Wizard-of-Oz mode), Game view 1080 × 2340, Play. Operator keys: `docs/blueprint-demo.md`.
2. `dotnet run --project tools/domain-tests` – the domain tests.

## Current scope & open work

1. **Persistent records (`JsonRecordStore`):** Saves both ends per cable key atomically to `installer-assistant-records.json` with per-cable reset (`Forget`). Future work: one file per site, JPEG snapshots persisted across restarts, and restoring Home's cable list directly from disk.
2. **Report export:** `InstallerApp.Pages.cs` exports the time-stamped CSV session log (`SessionLog.ToCsv` → `persistentDataPath/InstallerAssistant/session_<id>.csv`). Future work: PDF/share-sheet export.
3. **Check flow (`InstallerApp.Check.cs`, `.Pages.cs`):** Handles either-end-first scanning, multi-QR frozen-frame picker (`docs/qr-selection-optimization.md`), Home scan-dock switching (red-cross new-check vs. Activity resume), `ZoneCheck`, `BundleCheck`, rule checks, amber confirmations, and background alignment re-reads.
4. **Label printing (`tools/labels/make_flags_v2.py`):** Labels carry the cable's plan, `IA|<cable id>|<door>|<controller module>|<device module>|<CTRL or DEV>` (e.g. `IA|C02|D2|A1610.READER2|A4020E|CTRL`), printed in pairs that differ only in the last field, with matching human-readable text under the QR code. Attach the label where the wires fan out so camera frames see both the label and terminals.
5. **User study:** Wizard-of-Oz operator (`WizardOfOzRig`), task script, CSV event instrumentation, and SUS / NASA-TLX forms.
6. **Accessibility:** WCAG 2.2 AA contrast (all tokens verified), ≥ 48 dp touch targets, non-colour status cues (icon + word + colour).

## Rules for you

- New screens use `UI/UiKit.cs` (colours, type, components); don't add new colours or fonts.
- `Blueprint_Demo.unity` must keep working after every merge.
- The app talks only to the contracts in `App/Services.cs`; never call a Wizard-of-Oz or a live class from the app directly (that belongs in `Composition.cs`).
