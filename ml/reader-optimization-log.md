# Reader Empty-Slot Optimization Log (A4020-E)

Chronological record of the offline diagnostics and controlled experiments investigating empty-slot false positives on the AXIS A4020-E reader (Nov 21–22, 2026), starting from the **v3 baseline** (`pins.joblib` + `reader_presence.joblib`, commit `30f25fa`).

> **Scope & provenance:** All 36 steps below were run as offline diagnostics or paired-capture replays on archived frames. **Production models (`ml/models/pins.joblib`, `ml/models/reader_presence.joblib`) remain at the v3 baseline** because none of the experimental overrides cleared all zero-regression gates across independent batches. Raw captures, intermediate scripts, and release backups live outside Git in the gitignored `data/` folder and external archive directories.

---

## Methods & External References

| Source | Idea Borrowed | Scope / Boundary Here |
| --- | --- | --- |
| MVTec HALCON 21.05, [`create_variation_model`](https://www.mvtec.com/doc/halcon/2105/en/create_variation_model.html) | Align a test image to a known-good reference before pixelwise comparison | Used as conceptual framing for empty-opening Lab comparisons (`f25`, `f18`); no HALCON runtime or multi-reference variance model is implemented |
| MVTec HALCON 21.05, [`measure_pos`](https://www.mvtec.com/doc/halcon/2105/en/measure_pos.html) | 1D polarity-constrained edge profiling inside a narrow band | Used in Steps 7–11 & 17 to inspect physical connector lip transitions |
| Evangelidis & Psarakis (2008), *ECC Maximization*, IEEE TPAMI 30(10), 1858–1865 ([doi:10.1109/TPAMI.2008.113](https://doi.org/10.1109/TPAMI.2008.113)); OpenCV `findTransformECCWithMask` | Masked parametric alignment on static housing regions | Evaluated as a local translation control (Steps 1–3, 6) |
| Umeyama (1991), *Least-Squares Estimation of Transformation Parameters*, IEEE TPAMI 13(4), 376–380 ([doi:10.1109/34.88573](https://doi.org/10.1109/34.88573)) | Point-pattern translation vs. 2D rigid alignment | Used on screw-recess landmarks (Steps 4, 30–31) |
| Fischler & Bolles (1981), *RANSAC*, CACM 24(6), 381–395 ([doi:10.1145/358669.358692](https://doi.org/10.1145/358669.358692)) | Consensus line fitting across multiple bands | Used for 4-band shared-lip consensus (Steps 8–11) |
| Geifman & El-Yaniv (2017), *Selective Classification*, NeurIPS 30 | Separate risk vs. coverage reporting | Applied to visible vs. occluded lip bands (Step 9) |
| Wang et al. (2014), *CDnet 2014*, IEEE CVPRW, pp. 393–400 ([doi:10.1109/CVPRW.2014.126](https://doi.org/10.1109/CVPRW.2014.126)) | Pixelwise target / distractor / uncertain evaluation masks | Used to attribute v3 Lab difference grids (Step 24) |
| Zabih & Woodfill (1994), *Census Transform*, ECCV; Hirschmüller & Scharstein (2009), IEEE TPAMI 31(9) | Illumination-invariant local rank ordering | Screened as a 3 × 3 opening descriptor (Step 25) |

---

## Step 0 · Baseline Lock & Pre-Restart Diagnostic Summary (2026-11-21)

- **Locked baseline:** v3 source and models verified by SHA-256 (`1091/1091` source files, `7/7` model artifacts matching `pins.joblib` and `reader_presence.joblib`).
- **Datasets:**
  - `session3` (24 photos, 2 Nov 2026): historical regression set.
  - `reader_tabletop_20261120` (24 annotated photos, 4 groups × 6; 96 slots: 68 empty, 20 black, 4 green, 4 yellow; `T01–T03` fitting, `T04` held out).
  - Live Android App frames across Nov 2, Nov 15 (`data/reader-v3/manifest.json`), Nov 16, Nov 20 (`data/app-reader-paired-20261120/`), and Nov 21–22 captures.
- **Early offline controls (prior to Step 1):**
  - Retraining `ReaderPresence` on tabletop `T01–T03` cut `T04` empty false positives `7/17 → 0/17` (7/7 wires kept), but still misread `12/12` slots on 3 all-empty App frames — confirming tabletop splits do not predict App generalisation.
  - Fixed empty reference (`f25`) with local opening Lab comparison reduced empty false positives on 13 App frames from `26/27 → 21/27` with `0/25` new missed wires, while 2 all-empty frames (`f32`, `f91`) still failed completely.
  - Narrow-strip masked ECC translation converged on only 8/13 frames and lowered confirmed empty slots (`5/27 → 3/27`).

---

## Phase 1 · Connector Registration & View Geometry (Steps 1–6, 2026-11-21)

Goal: test whether better local alignment to an empty reference explains the empty-slot discrepancies.

| Step | Experiment | Key Result | Outcome |
| --- | --- | --- | --- |
| **1** | Full-row static-housing masked ECC translation (ref `f25`, 15 App frames, independent front-lip edge check within 7 template px) | `10/15` within shift budget, `9/15` passed full gate (`3/5` key frames). `f50` exceeded shift budget `(-9.70, +11.74 px)` and fell back; `f91` lip residual worsened `9 → 14 px`. | **Rejected** — single-translation ECC insufficient. |
| **2** | View-angle-matched empty reference for `f91` (pool of 26 all-empty frames, target ≤15°) | `0/26` references fell within 15° (closest `f414` at `26.74°` vs `f25` at `41.12°`). All top-3 ECC shifts exceeded 7 px (`-15.5` to `-16.7 px`). | **Inconclusive** — angle coverage gap. |
| **3** | Mask region ablation on `f50` vs `f40` (7 mask subsets: top / left / right) | `f40` passed `7/7`; `f50` exceeded 7 px on `7/7`. Left-only vs right-only estimated opposite vertical shifts (`-32.09` vs `+25.53 px`), indicating tilt/perspective. | **Diagnostic** — not a single bad mask region. |
| **4** | Screw-recess landmark fit on `f50` (translation vs 2D rigid, Umeyama 1991) | Translation cut front-lip RMS `17.99 → 5.44 px`; adding `2.99°` rotation improved fit points (`3.70 → 1.65 px`) but worsened held-out lip corners (`5.44 → 6.99 px`, `1/2` passed). | **Rejected** — 2D rigid did not improve opening alignment. |
| **5** | Paired handheld capture targeting `f91` view (27 App frames collected) | `17/27` located 4 slots; `0/17` met the ≤15° gate to `f91`. Handheld pair `f160`/`f164` looked visually close and passed `4/4` lip residuals yet reported `32.60°` homography angle difference. | **Stopped** — audited pose estimator first. |
| **6** | Housing-bezel IPPE pose & physical-lip audit on `f160/f164` and `f127/f129` | Manual physical-lip error was `2/2` within 7 px (`2.94`, `5.33 px`) on `f160/f164`. However, automatic lip detection on `f127/f129` had locked onto an upper groove (`24–27 px` off), and bezel IPPE failed reprojection (`5.88`, `7.71 px`). | **Diagnostic** — automatic lip detector needed fixing before trusting alignment metrics. |

---

## Phase 2 · Physical Front-Lip Detection & Consensus (Steps 7–11, 2026-11-21–22)

Goal: make the diagnostic front-lip detector reliably track the true plastic lip rather than upper grooves or specular reflections.

| Step | Experiment | Key Result | Outcome |
| --- | --- | --- | --- |
| **7** | Narrow search band `[150, 183)` (11 crops, 44 bands) | Hits improved `35/44 → 41/44` (fixed 4/4 groove errors), but 3 bands on `f160`/`f164` jumped down to cavity shadows (`8.3–10.5 px` off). | **Rejected** — 3 regressions. |
| **8** | Exhaustive 4-band shared-line consensus (slope ≤0.08, ≥3 bands within 3 px) | Hits `35/44 → 41/44 → 44/44`, max error `4.98 px`, `0` regressions; insensitive to 2–4 px tolerance. | **Passed** offline dev check. |
| **9** | Held-out wired frames (32 App frames, 128 bands) + synthetic occlusion stress test | Visible hits: original `41/128`, narrow band `81/128`, consensus `116/128`, with `10` regressions (`f116`/`f118` jumped to bright cavity specular edges). `0` natural occlusions found; synthetic blocks fooled `6/6` bands. | **Rejected** — regressions & synthetic occlusion failure. |
| **10** | Local green-plastic colour filter (`(G - max(R,B))/G ≥ 0.08`) before consensus | Fixed `f116`/`f118` (`0/8 → 8/8`), but caused `6` regressions on dimmer wired frames (`116/128 → 118/128` net). | **Rejected** — colour score overlapped specular reflections. |
| **11** | Inter-opening plastic support (3 midpoint bands, ≥2/3 support) | Fixed `f118` (`0/4 → 4/4`) with `0` regressions on 164 control bands (`160/172 → 164/172`), but `f116` still failed (`0/4`) because its specular line met `2/3` midpoints. | **Rejected** — pivoted directly to empty/wire accuracy metrics. |

---

## Phase 3 · Fixed Empty-Reference Replay, Wire Protection & Cavity Checks (Steps 12–18, 2026-11-22)

Goal: test direct empty-slot overrides against ground-truth App and tabletop batches without losing real wires.

| Step | Experiment | Key Result | Outcome |
| --- | --- | --- | --- |
| **12** | Full replay of fixed `f25` reference (`score ≤ 13.0467`) across 74 App frames (296 slots) | Empty false positives: Nov 15 `1/48 → 1/48`, Nov 20 `26/27 → 21/27`, Nov 21 `67/108 → 49/108` (`67/68 → 49/68` located; `40/108` unread). Missed wires: `0/113` added. | **Passed** as direct-comparison baseline. |
| **13** | Monotonic threshold sweep over the 74-frame scores | First missed wire is yellow `f167/B` at `14.4576`. Zero-miss ceiling (`14.4575`) fixes only `8/49` remaining Nov 21 false positives (`41/49` still wrong); cross-batch ceilings differed (`14.6877` vs `14.4575`). | **Diagnostic** — threshold alone has narrow margin. |
| **14** | Side-by-side audit of top-8 high-score empty slots vs bottom-8 low-score wires | High-score empties (`21.2–37.2`, 7/8 on `−`) were dominated by brightness residuals (`30.7–37.0 L*`) from bright rim vs dark reference cavity. Low-score wires exited off-axis below/above the fixed box. | **Diagnostic** — motivated flexible wire-body tracking. |
| **15** | Relaxed ceiling (`18.2305`) + bendable 13-col wire-body protector (74 App frames) | Nov 21 empty false positives `49/68 → 29/68` (+20 fixed across 12 frames) with `0/113` missed wires (vs 9 missed without protection, 3 with straight-line protection). However, bright housing edges triggered false protection on 5 empty `B` slots. | **Passed** dev gate; frozen for holdout test. |
| **16** | Independent holdout replay of Step 15 (63 App frames from Nov 2 & Nov 16 + 6 tabletop `T04`) | App empty false positives: v3 `74`, fixed ref `46`, candidate `23` (of 116 located). **Regressions:** fixed ref missed low-contrast green wire `f42/A` (`12.7021`), and relaxed candidate missed tabletop black wire `T04-06/−` (`16.5852`); `B`-slot housing false triggers recurred. | **Rejected** — failed zero-regression holdout gate. |
| **17** | Local dark-cavity vs bright-rim contrast detector (143 frames) | Zero-miss dev threshold was forced up to `47.94 L*` by shadows beside real wires (`f152/−`, `f374/A`, `f374/B`), yielding `0` empty overrides across all batches. | **Rejected** — wired-slot shadows mimic cavities. |
| **18** | Manual visibility audit of cavities, wires, and bright housing edges (8 frames, 10 slots) | Only `2/4` empty slots showed two clear cavity walls; `2` wired slots (`f374/A`, `f374/B`) still exposed genuine cavity openings beside the wire. | **Diagnostic** — cavity contour alone cannot separate empty vs wired. |

---

## Phase 4 · Unread-Frame Diagnosis & v3 Signal Attribution (Steps 19–25, 2026-11-22)

Goal: explain why 10 Nov 21 frames went unread and which internal v3 features drive empty-slot false positives.

| Step | Experiment | Key Result | Outcome |
| --- | --- | --- | --- |
| **19** | First-rejection trace on unread frames (10 Nov 21 empty + 5 Nov 2 wired) | Traced rejection stages across LightGlue inliers, local housing refinement, and sharpness threshold (`sharp_min = 150`). | **Diagnostic** baseline for unread frames. |
| **20–21** | v3 ExtraTrees feature-path attribution and Lab difference-map audit (74 App frames, 256 read slots) | Empty false positives and real wires overlapped heavily in near-entry `D > 20` pixel fractions (`0/26` and `0/67` false positives fell strictly below all real wires). | **Diagnostic** — difference maps overlapped. |
| **22** | Split attribution of v3's 159-dim `ref_lab_shape` features (intensity vs spatial grid vs largest blob) | Spatial grid drove `57/67` false positives (median contribution `+0.2036`) *and* `100/113` real wires. Replacing spatial grid alone fixed `71/94` false positives but dropped `46/113` real wires; largest-blob replacement fixed `0/67`. | **Diagnostic** — empty errors and wires share spatial difference cells. |
| **23** | Manual physical-lip residual vs `D > 20` hotspot overlap (9 slots) | Visible horizontal lip residuals (`3–7 px`) existed, yet only `1/5` false positives (`f129/−`) met the strong-overlap criterion (`0–1/9` under ±1 px perturbation), while low-difference wire `f144/A` also triggered `4/9`. | **Diagnostic** — single-lip shift does not explain most hotspots. |
| **24** | CDnet-style pixel mask mapping of wires & bright housing edges onto v3's `7 × 20` grid (8 frames, 10 slots) | Annotated bright housing edges accounted for at most `10.9%` of `D > 20` pixels (`f173/B`); `901/1060` empty hotspots lay outside annotated edges. All 28 housing-edge grid cells overlapped wire-body cells across samples. Zeroing housing strips fixed `0/4` false positives. | **Rejected** — fixed housing masking cannot fix empty errors. |
| **Pre-release review** | Combined retrospective sweep of fixed `f25` across Steps 12 + 16 (zero overlap, 177 detected wires) | Threshold `13.0467`: `51` fixed, `1` missed (`f42/A` at `12.7021`). Retrospective zero-miss ceiling `12.7020`: `47` fixed, `0` missed. Conservative candidate **`12.0`**: `45` fixed (`37` previously green), `0` missed. | **Selected `12.0`** for new-batch validation. |
| **25** | 3 × 3 Census transform (Lab `L*` rank order, 720 bits) vs Lab median on 256 slots | Under strict zero-miss thresholds, Census fixed `0/67` on Nov 21 (same as Lab) and missed `8/88` on cross-day Nov 20 → Nov 15 replay. | **Rejected** — negative result. |

---

## Phase 5 · Frozen `12.0` Validation, On-Device Captures & Landmark Shift (Steps 26–36, 2026-11-22)

Goal: validate the frozen `12.0` rule on unseen App windows and fresh on-device captures, then diagnose remaining per-slot failures.

| Step | Experiment | Key Result | Outcome |
| --- | --- | --- | --- |
| **26** | Unseen archived App windows (26 App + 18 tabletop `T01–T03`) at frozen `12.0` | Fixed `8` empty false positives across two eligible App windows (`21:17`: `16→11/16`, `21:22`: `15→12/15`) and `1` on tabletop with `0` missed wires (`33/33` preserved). No green/yellow wires present in the new App windows. | **Incomplete** — lacked green/yellow wire coverage. |
| **27** | Fresh on-device mixed-wiring capture (`+`,`−` empty; `A` green, `B` yellow; 2 rounds, 18 frames) | **Round 1** (6/8 read): empty false positives `12/12 → 4/12`, wires `12/12` preserved. **Round 2** (4/10 read, slightly oblique): empty false positives `7/8 → 7/8` (scores `25.5–33.9`), wires `8/8` preserved. | **Failed** two-round gate — Round 2 saw zero benefit from `f25`. |
| **28** | Same-view all-empty reference (`f18`, 95.5% pitch match) on Round 2's 4 read frames | Median empty score dropped `28.47 → 23.58` (min `20.65`), still above `12.0` (`7/8 → 7/8`). Lowest green wire (`f77/A`) scored `21.82`, preventing a single-threshold fix. | **Rejected** — similar pitch did not align openings. |
| **29** | Manual opening-mouth outline audit (`f18` vs Round 2's 4 frames, `+`/`−` slots) | The `±3 px` housing-strip shift hit its `-3 px` boundary on all 4 frames and *worsened* opening centre error (`5.8–8.5 → 7.5–10.9 px`, IoU `0–3%`). | **Diagnostic** — housing-strip alignment was misaligned. |
| **30** | Landmark-fitted shared 2D shift (outer 2 screw recesses fit, inner 2 held out) on Round 2 | Geometry passed `3/4` frames; empty false positives dropped `7/8 → 2/8` (`5` fixed across 3 frames) with `8/8` wires preserved (`f93/A` margin tight at `12.4443`, `12.0131` under ±1 px shift). | **Passed** dev check; frozen for Round 1 holdout. |
| **31** | Holdout test of Step 30 landmark shift on Round 1 (6 read + 2 unread frames) | Geometry `6/6` (max residual `1.86 px`). Empty false positives: v3 `12/12`, `f25` `4/12`, `f18` housing `4/12`, `f18` landmark **`2/12`**, `12/12` wires kept (min perturbed `16.82`). **However**, `f26/−` regressed (`6.09 → 13.00`) and `f24/−` regressed vs `f25` (`11.62 → 12.34`). | **Rejected** — per-slot regressions on `−` slots. |
| **32** | Two-factor crossover audit on `f24/−` and `f26/−` regressions | All `74/74` newly exceeding pixels were lightness-dominated (`ΔL*² > 50%`). On `f26/−`, neither the shifted opening window (`5.42`) nor the new housing colour offset (`11.89`) crossed `12.0` alone; the combined L* offset drop (`23.22 → 8.73`) pushed it to `13.00`. | **Diagnostic** — lightness compensation drove the regression. |
| **33** | Fixed upper-housing patch (`95 × 24 px`) for `L*` offset estimation (10 read frames) | Kept `20/20` wires (improving `f93/A` to `19.98`), but worsened empty false positives `4/20 → 9/20` because upper housing lightness did not match opening-rim lightness. | **Rejected** — 5 new empty false positives. |
| **34** | Checkpoint backup (v4) + pilot replay on archived all-empty sequence (`22:31`, 7 frames) | `5/5` markable frames passed geometry; empty false positives: v3 `19/24`, `f25` `19/24`, `f18` housing `6/24`, `f18` landmark `7/24` (fixed `f206/−` but regressed `f217/B`, `f219/B`). | **Diagnostic** — backed up v4 cleanly. |
| **35** | Fresh `23:00` on-device mixed-wiring batch (7 frames; 6 read, 1 blurred) | v3 misread `12/12` empty slots as green (`12/12` wires right). Offline empty false positives: `f25` `8/12`, `f18` housing `5/12`, `f18` landmark `6/12` (`12/12` wires preserved, min wire `23.13`), with 5 slot regressions vs `f18` housing (4 on `+`). | **Rejected** — `+` slot regressions vs `f18` housing shift. |
| **36** | Crossover audit of the 4 regressed `+` slots (`f54`, `f57`, `f63`, `f65`) | `236/238` newly exceeding pixels were lightness-dominated. Shifting the compensation strip lowered reference strip median `L*` (`69 → 52`), inflating global `L*` compensation (`4–6 → 14–23`). Swapping only the `L*` compensation caused `4/4` failures; swapping only the opening window caused `0/4` failures; combining landmark opening sampling with old `L*` brought `4/4` back below `12.0`. | **Conclusion** — compensation-strip `L*` sensitivity (not cavity-edge mismatch) caused the `+` regressions. |

---

## Summary & Takeaways for Future Work

1. **Production status:** The live perception service remains on **v3** (`pins.joblib` + `reader_presence.joblib`). None of the offline empty-slot overrides met strict zero-regression requirements across unseen lighting/viewing batches.
2. **Root causes identified:**
   - Single fixed empty references (`f25` / `f18`) break under oblique angles and exposure shifts; local brightness (`L*`) residuals dominate false positives.
   - Estimating global `L*` compensation from a shifted housing strip is fragile when the strip crosses plastic shading boundaries (Steps 32, 33, 36).
   - Low-contrast green wires (`f42/A`, `f93/A`) sit close to the empty-slot Lab boundary, leaving little margin for hard single-feature thresholds.
3. **Most promising next directions:** Decouple `L*` illumination compensation from shifted strip boundaries (e.g., per-surface illumination normalisation tested jointly on wired and empty holdout batches) or train an expanded multi-session `ReaderPresence` model once more diverse live Android empty/wired batches are collected.
