# Documentation

Project documentation lives in the repository and is updated through pull requests alongside code.

## Core Docs

| File | Description |
| --- | --- |
| [`setup-guide.md`](setup-guide.md) | First-time setup: tools, cloning, daily Git/Unity workflow, Android build, troubleshooting |
| [`architecture.md`](architecture.md) | System architecture: single app with two modes (Live / Wizard of Oz), contracts, anchors, assumptions |
| [`blueprint-demo.md`](blueprint-demo.md) | Wizard-of-Oz mode: operator keys, bench photos, calibration, UI design system |
| [`work-split-plan.md`](work-split-plan.md) | Package ownership, frozen contracts, collaboration rules, milestones, risks |
| [`design-rationale.md`](design-rationale.md) | Design decisions, verification logic, cognitive-load & UX rationale, study instrumentation |

## Package Guides & Engineering Logs

| File | Description |
| --- | --- |
| [`packages/A-perception.md`](packages/A-perception.md) | Package A (Perception & AI): setup, service pipeline, models, evaluation |
| [`packages/A-M0-guide.md`](packages/A-M0-guide.md) | Package A data collection & template creation guide (M0) |
| [`packages/A-report-notes.md`](packages/A-report-notes.md) | Package A methods, ablation numbers, and report summary |
| [`packages/B-ar-runtime.md`](packages/B-ar-runtime.md) | Package B (AR Runtime & Device): Android ARCore setup, alignment, phone & webcam testing |
| [`packages/C-app.md`](packages/C-app.md) | Package C (App, Records & Study): UI kit, persistence, label printing, study protocol |
| [`ar-overlay-optimization.md`](ar-overlay-optimization.md) | AR terminal overlay stability & multi-view tracking optimization log (v8–v13) |
| [`qr-selection-optimization.md`](qr-selection-optimization.md) | Multi-QR picker & Home scan-entry optimization log (v14–v16) |
| [`../ml/LOG.md`](../ml/LOG.md) | Chronological perception & latency engineering log |
| [`../ml/reader-optimization-log.md`](../ml/reader-optimization-log.md) | Offline diagnostic log for A4020-E empty-slot detection |
| [`../ml/perception_service/README.md`](../ml/perception_service/README.md) | Perception HTTP/JSON contract, models, and frame logging |

## Report Assets & References

| File | Description |
| --- | --- |
| [`figures/report/README.md`](figures/report/README.md) | Generated report figures (PDF/PNG) and draft captions |
| [`references.md`](references.md) | Verified references and what each citation supports |
| [`references-ieee.md`](references-ieee.md) | IEEE-formatted reference list for the course report |
| [`references.bib`](references.bib) | BibTeX entries for LaTeX (`IEEEtran`) |
| [`CODEOWNERS.example`](CODEOWNERS.example) | Template for `.github/CODEOWNERS` package review rules |

Photos, raw captures, and `.apk` builds stay outside Git on the shared drive (see [`../data/README.md`](../data/README.md)).
