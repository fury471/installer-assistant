# References and what we use them for

Every reference cited in `docs/design-rationale.md`, `docs/work-split-plan.md`, `docs/packages/A-perception.md` and the code, with the claim we make with it and how it was checked.

**Check column:**
- **online** means the citation details and the claim were checked against the source or a publisher/library page on 20 Oct 2026.
- **standard** means a classic whose citation details match the standard published record; the claim is the paper's well-known central finding. It was not re-opened online on 20 Oct.

## Citation audit log (resolved)

All eight citation accuracy issues originally flagged during the 20 Oct 2026 audit have been applied to `docs/design-rationale.md` and `docs/work-split-plan.md`:

1. **Henderson & Feiner (2011):** Wording updated to report faster task localisation and reduced head movement vs. an LCD manual (not fewer errors vs. paper; Tang et al., 2003 supports the 82 % error reduction).
2. **Tong et al. (2024):** Wording narrowed to systematic visual shortcomings of multimodal LLMs (including colour and appearance).
3. **ISO/IEC 18004:** Updated to the current **ISO/IEC 18004:2024** edition.
4. **Allegion knowledge base:** Removed "black" from the cited Wiegand pigtail colours (text lists red, green, white, and pink/tan RS-485).
5. **Brooke (1996):** Added to `docs/design-rationale.md` for SUS.
6. **Chandler & Sweller (1991):** Kept *split attention* and removed *spatial contiguity*.
7. **Hoober (2013):** Cited for observed mobile grip distributions (49 % one-handed, 36 % cradled, 15 % two-handed) rather than thumb-reach diagrams.
8. **Publication details:** Added pages and DOIs for Tang et al. (2003) and Henderson & Feiner (2011); kept DOI-only for mBEST (Choi et al., 2023).

## Axis documents, standards and industry sources

| Reference | What we use it for | Check |
| --- | --- | --- |
| Axis Communications. AXIS A1610 Network Door Controller user manual. [help.axis.com](https://help.axis.com/en-us/axis-a1610) | Reader connector pins: 1 DC ground, 2 +12 V (max 500 mA combined for all readers), 3–4 RS-485 RX/TX (half duplex), 5–6 TX full duplex only (Wiegand: open-drain outputs), 7–8 configurable I/O. No wire colours anywhere. | online |
| Axis Communications. AXIS A1610 Network Door Controller datasheet. [axis.com](https://www.axis.com/dam/public/81/33/47/datasheet-axis-a1610-network-door-controller-en-US-386201.pdf) | Up to 4 OSDP or 2 Wiegand readers; reader data "OSDP/RS485 half duplex, Wiegand"; reader power 12 V DC, max 6 W. | online |
| Axis Communications. AXIS A4020-E Reader user manual. [help.axis.com](https://help.axis.com/en-us/axis-a4020-e) | Wiring table: reader + → 12 V, − → −, A → A, B → B for Axis controllers other than the A1001 (A and B cross there); LED "flashing red = waiting for controller connection"; DIP 1–2 = OSDP address, DIP 3 = RS-485 termination. No wire colours. | online |
| ANSI/TIA-606-C (2017). *Administration Standard for Telecommunications Infrastructure*. TIA. Summary: McLaughlin, P. (2019, June 1). TIA-606-C standard requirements for cable-plant administration. *Cabling Installation & Maintenance*. [cablinginstall.com](https://www.cablinginstall.com/cable/article/14035166/tia606c-standard-requirements-for-cableplant-administration) | Label every cable at both ends with one identifier. (The standard itself is paid; the claim rests on the trade-press summary.) | online (summary) |
| ISO/IEC 18004:2024. *Information technology – Automatic identification and data capture techniques – QR code bar code symbology specification*. | The QR code format of our labels (quiet zone, error-correction levels). ⚠ replaces the 2015 edition we cite. | online |
| Security Industry Association. SIA AC-01-1996.10, *Access Control Standard Protocol for the 26-Bit Wiegand™ Reader Interface*. [securityindustry.org](https://www.securityindustry.org/industry-standards/sia-ac-01-1996-10) | Its public description covers data transfer, power and reader-mounted devices and does not mention wire colours (assumption 7). | online |
| Allegion. Is there a listing showing the functions of the wires to the wall mounted readers? (knowledge base). [kc.allegion.com](https://kc.allegion.com/kb/article/is-there-a-listing-showing-the-functions-of-the-wires-to-the-wall-mounted-readers) | One manufacturer's pigtail colours: red power, green D0, white D1, pink/tan RS-485. Shows colours are vendor conventions, not a standard (assumption 7). ⚠ see issue 4. | online |

## AR, interaction and cognition

| Reference | What we use it for | Check |
| --- | --- | --- |
| Tang, A., Owen, C., Biocca, F., & Mou, W. (2003). Comparative effectiveness of augmented reality in object assembly. *Proc. CHI 2003*, 73–80. [doi:10.1145/642611.642626](https://doi.org/10.1145/642611.642626) | "Overlaying 3D instructions on the actual work pieces reduced the error rate for an assembly task by 82 %" (abstract), and measured mental effort was lower; the other conditions were a printed manual and instructions on a monitor and on a head-mounted display. | online |
| Henderson, S., & Feiner, S. (2011). Exploring the benefits of augmented reality documentation for maintenance and repair. *IEEE Transactions on Visualization and Computer Graphics*, 17(10), 1355–1368. | AR let mechanics locate tasks faster and with less head movement than an LCD manual. ⚠ not fewer errors, not versus paper (issue 1). | online |
| Bell, B., Feiner, S., & Höllerer, T. (2001). View management for virtual and augmented reality. *Proc. UIST 2001*. [doi:10.1145/502348.502363](https://doi.org/10.1145/502348.502363) | Tags laid out so they never overlap or cover what they label (`TagLayout`). | standard |
| Gabbard, J. L., Swan, J. E., II, & Hix, D. (2006). The effects of text drawing styles, background textures, and natural lighting on text legibility in outdoor augmented reality. *Presence*, 15(1), 16–32. | Text over the camera image sits on opaque panels, because drawing style and background affect AR text legibility. | online |
| Chandler, P., & Sweller, J. (1991). Cognitive load theory and the format of instruction. *Cognition and Instruction*, 8(4), 293–332. [doi:10.1207/s1532690xci0804_2](https://doi.org/10.1207/s1532690xci0804_2) | Split attention: result drawn on the terminals in hand; the other end as a linked snapshot. ⚠ issue 6. | standard |
| Sweller, J. (1988). Cognitive load during problem solving: Effects on learning. *Cognitive Science*, 12(2), 257–285. [doi:10.1207/s15516709cog1202_4](https://doi.org/10.1207/s15516709cog1202_4) | Origin of cognitive load theory. | standard |
| Sweller, J., van Merriënboer, J. J. G., & Paas, F. (2019). Cognitive architecture and instructional design: 20 years later. *Educational Psychology Review*, 31, 261–292. [doi:10.1007/s10648-019-09465-5](https://doi.org/10.1007/s10648-019-09465-5) | Intrinsic vs. extraneous load; the app removes extraneous load ("scan first", the label carries the knowledge). | standard |
| Cowan, N. (2001). The magical number 4 in short-term memory. *Behavioral and Brain Sciences*, 24(1), 87–114. [doi:10.1017/S0140525X01003922](https://doi.org/10.1017/S0140525X01003922) | Working memory holds about four chunks: one question at a time; the app names the other end. | standard |
| Hick, W. E. (1952). On the rate of gain of information. *Quarterly Journal of Experimental Psychology*, 4(1), 11–26. [doi:10.1080/17470215208416600](https://doi.org/10.1080/17470215208416600) | Fewer choices, faster decisions: Home has one action. | standard |
| Fitts, P. M., & Seeger, C. M. (1953). S-R compatibility: Spatial characteristics of stimulus and response codes. *Journal of Experimental Psychology*, 46(3), 199–210. | Result rows follow the terminals' order on screen. | standard |
| Altmann, E. M., & Trafton, J. G. (2002). Memory for goals: An activation-based model. *Cognitive Science*, 26(1), 39–83. [doi:10.1207/s15516709cog2601_2](https://doi.org/10.1207/s15516709cog2601_2) | Resuming a suspended goal needs a cue: "Finish later" keeps the cable on Home. | standard |
| Norman, D. A. (1981). Categorization of action slips. *Psychological Review*, 88(1), 1–15. [doi:10.1037/0033-295X.88.1.1](https://doi.org/10.1037/0033-295X.88.1.1) | Description errors: the right action on a similar-looking object (Reader 1 vs. Reader 2), motivating the zone check. | standard |
| Norman, D. A. (2013). *The Design of Everyday Things* (revised ed.). Basic Books. | Knowledge in the world (the label is the plan), gulf of execution, mode errors, feedforward, description-similarity slips. | standard |
| Nielsen, J. (1994). Enhancing the explanatory power of usability heuristics. *Proc. CHI 1994*, 152–158. | Heuristics: visibility of system status, match with the real world, consistency, error prevention, recognition rather than recall, help users recognise, diagnose and recover from errors. | standard |
| Hoober, S. (2013, February 18). How do users really hold mobile devices? *UXmatters*. [uxmatters.com](https://www.uxmatters.com/mt/archives/2013/02/how-do-users-really-hold-mobile-devices.php) | 780 observed users: 49 % one-handed, 36 % cradled, 15 % two-handed; actions in a bottom sheet. ⚠ issue 7. | online |
| Google. Touch target size (Android Accessibility Help). [support.google.com](https://support.google.com/accessibility/android/answer/7101858) | Minimum 48 × 48 dp targets (about 9 mm), at least 8 dp apart. | online |
| W3C (2023). WCAG 2.2, Success Criterion 1.4.1 Use of Color. [w3.org](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color) | Status never by colour alone (icon + word + colour); text contrast at AA. | standard |
| Okabe, M., & Ito, K. (2008). Color Universal Design (CUD): How to make figures and presentations that are friendly to colorblind people. [jfly.uni-koeln.de](https://jfly.uni-koeln.de/color) (first published 2002, revised 2008) | Status colours chosen to stay distinguishable for colour-blind users. | online |

## Human–automation interaction and AI

| Reference | What we use it for | Check |
| --- | --- | --- |
| Parasuraman, R., Sheridan, T. B., & Wickens, C. D. (2000). A model for types and levels of human interaction with automation. *IEEE Transactions on Systems, Man, and Cybernetics – Part A*, 30(3), 286–297. [doi:10.1109/3468.844354](https://doi.org/10.1109/3468.844354) | Automation high for information acquisition and analysis, deliberately limited for decision selection: AI perceives, rules decide, the installer has the last word. | standard |
| Parasuraman, R., & Riley, V. (1997). Humans and automation: Use, misuse, disuse, abuse. *Human Factors*, 39(2), 230–253. | Over- and under-reliance on automation; amber means "you decide". | standard |
| Lee, J. D., & See, K. A. (2004). Trust in automation: Designing for appropriate reliance. *Human Factors*, 46(1), 50–80. | Appropriate reliance needs visible reliability and reasons; problems first, correct pins collapsed. | standard |
| Shneiderman, B. (2020). Human-centered artificial intelligence: Reliable, safe & trustworthy. *International Journal of Human–Computer Interaction*, 36(6). [doi:10.1080/10447318.2020.1741118](https://doi.org/10.1080/10447318.2020.1741118) | High automation together with high human control: the installer can overrule every AI verdict. | standard |
| Amershi, S., Weld, D., Vorvoreanu, M., Fourney, A., Nushi, B., Collisson, P., Suh, J., Iqbal, S., Bennett, P. N., Inkpen, K., Teevan, J., Kikin-Gil, R., & Horvitz, E. (2019). Guidelines for human-AI interaction. *Proc. CHI 2019*. [summary](https://www.microsoft.com/en-us/research/blog/guidelines-for-human-ai-interaction-design/) | G2 "Make clear how well the system can do what it can do", G9 "Support efficient correction", G11 "Make clear why the system did what it did". | online |
| Tong, S., Liu, Z., Zhai, Y., Ma, Y., LeCun, Y., & Xie, S. (2024). Eyes wide shut? Exploring the visual shortcomings of multimodal LLMs. *Proc. CVPR 2024*, 9568–9578. | Multimodal LLMs have systematic visual shortcomings (nine patterns, including colour and appearance), so the VLM is a second opinion, never the judge. ⚠ issue 2. | online |
| Dahlbäck, N., Jönsson, A., & Ahrenberg, L. (1993). Wizard of Oz studies: Why and how. *Proc. IUI 1993*. [doi:10.1145/169891.169968](https://doi.org/10.1145/169891.169968) | The Wizard-of-Oz mode: study the interaction before the perception works. | standard |

## Computer vision (package A)

| Reference | What we use it for | Check |
| --- | --- | --- |
| Rublee, E., Rabaud, V., Konolige, K., & Bradski, G. (2011). ORB: An efficient alternative to SIFT or SURF. *Proc. ICCV 2011*, 2564–2571. | Feature points matched between the template photo and the frame (`locate`). | standard |
| Fischler, M. A., & Bolles, R. C. (1981). Random sample consensus. *Communications of the ACM*, 24(6), 381–395. [doi:10.1145/358669.358692](https://doi.org/10.1145/358669.358692) | RANSAC: the homography that most matches agree on, ignoring wrong matches. | standard |
| Hartley, R., & Zisserman, A. (2004). *Multiple View Geometry in Computer Vision* (2nd ed.). Cambridge University Press. | Homography estimation; projecting the template's pins into the frame. | standard |
| Lowe, D. G. (2004). Distinctive image features from scale-invariant keypoints. *International Journal of Computer Vision*, 60(2), 91–110. [doi:10.1023/B:VISI.0000029664.99615.94](https://doi.org/10.1023/B:VISI.0000029664.99615.94) | Ratio test: keep a feature pair only when its best match is clearly better than the second best (`locate`, ORB matcher). | standard |
| Barath, D., Noskova, J., Ivashechkin, M., & Matas, J. (2020). MAGSAC++, a fast, reliable and accurate robust estimator. *Proc. IEEE/CVF CVPR 2020*. [doi:10.1109/CVPR42600.2020.00138](https://doi.org/10.1109/CVPR42600.2020.00138) | Robust homography fit in `locate` (replaced plain RANSAC: fewer pins off on hard photos). (Page range not confirmed.) | online |
| Lewis, J. P. (1995). Fast template matching. *Vision Interface 95*, 120–123. | Normalised cross-correlation: finding the terminal blocks again in stage 2 of `locate`. (Often cited by its extended version, "Fast normalized cross-correlation".) | online |
| Tyszkiewicz, M., Fua, P., & Trulls, E. (2020). DISK: Learning local features with policy gradient. *Advances in Neural Information Processing Systems 33 (NeurIPS 2020)*. | Learned features for the reader end, where ORB fails. (Page range not confirmed.) | online |
| Lindenberger, P., Sarlin, P.-E., & Pollefeys, M. (2023). LightGlue: Local feature matching at light speed. *Proc. IEEE/CVF ICCV 2023*, 17627–17638. [doi:10.1109/ICCV51070.2023.01616](https://doi.org/10.1109/ICCV51070.2023.01616) | Learned matcher pairing the DISK features at the reader end (found 23/24 reader photos vs. 5/24 with ORB). | online |
| Geurts, P., Ernst, D., & Wehenkel, L. (2006). Extremely randomized trees. *Machine Learning*, 63(1), 3–42. [doi:10.1007/s10994-006-6226-1](https://doi.org/10.1007/s10994-006-6226-1) | The pin reader: no wire or which colour from each pin patch (`pin_reader.py`). | standard |
| Cawley, G. C., & Talbot, N. L. C. (2010). On over-fitting in model selection and subsequent selection bias in performance evaluation. *Journal of Machine Learning Research*, 11, 2079–2107. | Why tuning on session 1 stops and session 2 stays sealed: choosing methods on the test data flatters the result. | standard |
| Torralba, A., & Efros, A. A. (2011). Unbiased look at dataset bias. *Proc. IEEE CVPR 2011*, 1521–1528. [doi:10.1109/CVPR.2011.5995347](https://doi.org/10.1109/CVPR.2011.5995347) | Why the pin reader is also checked on live app frames: a model fits the look of its photo set. | standard |
| Shorten, C., & Khoshgoftaar, T. M. (2019). A survey on image data augmentation for deep learning. *Journal of Big Data*, 6, 60. [doi:10.1186/s40537-019-0197-0](https://doi.org/10.1186/s40537-019-0197-0) | Shifted and turned training copies of each pin patch (augmentation, training side only). | standard |
| Radke, R. J., Andra, S., Al-Kofahi, O., & Roysam, B. (2005). Image change detection algorithms: a systematic survey. *IEEE Transactions on Image Processing*, 14(3), 294–307. [doi:10.1109/TIP.2004.838698](https://doi.org/10.1109/TIP.2004.838698) | The general wire reader: a wire is what changed against the device's empty reference photo (`pin_reader.py`). | standard |
| Gulrajani, I., & Lopez-Paz, D. (2021). In search of lost domain generalization. *ICLR 2021*. | Measuring generalisation by holding a domain out: unseen background (blue -> green blocks), unseen device (board -> reader). | standard |
| Pertuz, S., Puig, D., & Garcia, M. A. (2013). Analysis of focus measure operators for shape-from-focus. *Pattern Recognition*, 46(5), 1415–1432. [doi:10.1016/j.patcog.2012.11.011](https://doi.org/10.1016/j.patcog.2012.11.011) | The blur check before a read: variance of the Laplacian as the focus measure (`readers/classical.py`, `sharp_min`). | standard |
| Hartley, R. I., & Sturm, P. (1997). Triangulation. *Computer Vision and Image Understanding*, 68(2), 146–157. [doi:10.1006/cviu.1997.0547](https://doi.org/10.1006/cviu.1997.0547) | Placing each AR mark by triangulating its pin from several reads (least squares over the rays; `AR/AnchorFusion.cs`). | standard |
| Google. *Working with anchors* (ARCore developer documentation). https://developers.google.com/ar/develop/anchors | The marks of an end are held by one ARCore anchor, so ARCore's map corrections move them with the board (`AR/ArRig.cs`). | online (14 Nov 2026) |
| Lucas, B. D., & Kanade, T. (1981). An iterative image registration technique with an application to stereo vision. *Proc. IJCAI*, 674–679. | Following corners from one camera image to the next, so the marks stay on the pins in the webcam view (`AR/PlaneTracker.cs`). | standard |
| Shi, J., & Tomasi, C. (1994). Good features to track. *Proc. IEEE CVPR*, 593–600. [doi:10.1109/CVPR.1994.323794](https://doi.org/10.1109/CVPR.1994.323794) | Which points to follow (smaller eigenvalue of the gradient matrix) and the affine motion model (`AR/PlaneTracker.cs`). | standard |
| Bouguet, J.-Y. (2001). Pyramidal implementation of the Lucas Kanade feature tracker. Intel Corporation, technical report. | The coarse-to-fine form of the tracker, for motions larger than its window. | standard |
| Padfield, D. (2012). Masked object registration in the Fourier domain. *IEEE Transactions on Image Processing*, 21(5), 2706–2718. [doi:10.1109/TIP.2011.2181402](https://doi.org/10.1109/TIP.2011.2181402) | Matching the column of terminal blocks with only the pixels the frame shows (masked normalised cross-correlation; `locate.py`, stage 2a). | standard |
| Wagner, D., Reitmayr, G., Mulloni, A., Drummond, T., & Schmalstieg, D. (2010). Real-time detection and tracking for augmented reality on mobile phones. *IEEE TVCG*, 16(3), 355–368. [doi:10.1109/TVCG.2009.99](https://doi.org/10.1109/TVCG.2009.99) | Expensive detection only to start and to recover, cheap tracking in between: how the quiet re-reads are spaced (`InstallerApp.KeepMarksAligned`). | standard |
| Klein, G., & Murray, D. (2007). Parallel tracking and mapping for small AR workspaces. *Proc. ISMAR*, 225–234. [doi:10.1109/ISMAR.2007.4538852](https://doi.org/10.1109/ISMAR.2007.4538852) | Keeping the per-frame tracking light and separate from the slow work. | standard |
| Swain, M. J., & Ballard, D. H. (1991). Color indexing. *International Journal of Computer Vision*, 7(1), 11–32. | Colour as a cue to find an object: tried for the reader's green terminal block; rejected (fails under flash). | standard |
| Sim, F. (2024). LightGlue-ONNX, release v2.0 (software, Apache-2.0). https://github.com/fabio-sim/LightGlue-ONNX | The ONNX export of DISK + LightGlue the service runs. | online |
| Jahn, M. ZXing.Net 0.16.11 (software, Apache-2.0). https://github.com/micjahn/ZXing.Net | QR decoding of the cable label in the app. | online |
| Buchsbaum, G. (1980). A spatial processor model for object colour perception. *Journal of the Franklin Institute*, 310(1), 1–26. | Grey-world white balance (`colour.py`). | standard |
| Sharma, G., Wu, W., & Dalal, E. N. (2005). The CIEDE2000 color-difference formula: Implementation notes, supplementary test data, and mathematical observations. *Color Research & Application*, 30(1), 21–30. | Cited in `colour.py` as the better colour distance to try; the code uses CIE76 today. Not yet in any reference list. | standard |
| Guo, C., Pleiss, G., Sun, Y., & Weinberger, K. Q. (2017). On calibration of modern neural networks. *Proc. ICML 2017*. | Temperature scaling, so that a confidence of 0.80 means about 80 % correct; expected calibration error (`metrics.py`). | standard |
| Adams, R., & Bischof, L. (1994). Seeded region growing. *IEEE TPAMI*, 16(6), 641–647. [doi:10.1109/34.295913](https://doi.org/10.1109/34.295913) | Baseline tracer: grow a region from each terminal over the wire's colour (`tracing.py`). | standard |
| Zhang, T. Y., & Suen, C. Y. (1984). A fast parallel algorithm for thinning digital patterns. *Communications of the ACM*, 27(3), 236–239. [doi:10.1145/357994.358023](https://doi.org/10.1145/357994.358023) | Next tracing step: thin the wire mask to centre lines. | standard |
| Choi, A., Tong, D., Park, B., Terzopoulos, D., Joo, J., & Jawed, M. K. (2023). mBEST: Realtime deformable linear object detection through minimal bending energy skeleton pixel traversals. *IEEE Robotics and Automation Letters*. [doi:10.1109/LRA.2023.3290419](https://doi.org/10.1109/LRA.2023.3290419) | Following wires through crossings by least bending. (Authors and DOI checked; volume and pages not confirmed.) | online |
| Caporali, A., Zanella, R., De Gregorio, D., & Palli, G. (2022). Ariadne+: Deep learning-based augmented framework for the instance segmentation of wires. *IEEE Transactions on Industrial Informatics*, 18(12), 8607–8617. [doi:10.1109/TII.2022.3154477](https://doi.org/10.1109/TII.2022.3154477) | Learned wire instance segmentation, if the classical tracer is not enough. | online |
| Caporali, A., Galassi, K., Zanella, R., & Palli, G. (2022). FASTDLO: Fast deformable linear objects instance segmentation. *IEEE Robotics and Automation Letters*, 7(4), 9075–9082. [doi:10.1109/LRA.2022.3189791](https://doi.org/10.1109/LRA.2022.3189791) | Same, faster. | online |

## Study instruments

| Reference | What we use it for | Check |
| --- | --- | --- |
| Hart, S. G., & Staveland, L. E. (1988). Development of NASA-TLX (Task Load Index): Results of empirical and theoretical research. *Advances in Psychology*, 52, 139–183. [doi:10.1016/S0166-4115(08)62386-9](https://doi.org/10.1016/S0166-4115(08)62386-9) | Workload after each task. | standard |
| Brooke, J. (1996). SUS: A "quick and dirty" usability scale. In *Usability Evaluation in Industry* (pp. 189–194). Taylor & Francis. | Usability score. ⚠ issue 5. | standard |

## Software design

| Reference | What we use it for | Check |
| --- | --- | --- |
| Martin, R. C. (2017). *Clean Architecture*. Prentice Hall. | The dependency rule: the domain knows nothing about Unity, AR or AI. | standard |
| Gamma, E., Helm, R., Johnson, R., & Vlissides, J. (1994). *Design Patterns*. Addison-Wesley. | Strategy pattern: Wizard-of-Oz or live implementation behind each contract. | standard |
| Ries, E. (2011). *The Lean Startup*. Crown Business. | Minimum viable product. | standard |

## Overleaf report references

These entries were added from the 2026-11-21 Overleaf export. Publication details and the uses below were checked on 2026-11-21.

| Reference | What we use it for | Check |
| --- | --- | --- |
| Polvi, J., Taketomi, T., Moteki, A., Yoshitake, T., Fukuoka, T., Yamamoto, G., Sandor, C., & Kato, H. (2018). Handheld guides in inspection tasks: Augmented reality versus picture. *IEEE Transactions on Visualization and Computer Graphics*, 24(7), 2118–2128. [DOI](https://doi.org/10.1109/TVCG.2017.2709746) | The comparison of registered AR annotations with static pictures motivates putting inspection feedback next to the physical target. | [Paper](https://xr-lab.org/publication/polvi-vcg-17/polvi-vcg-17.pdf) |
| Zhao, A. Y., Gunturu, A., Do, E. Y.-L., & Suzuki, R. (2025). Guided Reality: Generating visually-enriched AR task guidance with LLMs and vision models. *Proc. UIST 2025*, Art. 146, 15 pages. [DOI](https://doi.org/10.1145/3746059.3747784) | Informs the separation of scene interpretation from how feedback is shown. | [Authors' project page](https://ryosuzuki.org/guided-reality/) |
| Chen, J., Zhu, M., & Li, B. (2025). EVER: Edge-assisted auto-verification for mobile MR-aided operation. *Proc. IEEE ISMAR 2025*, 1440–1449. [DOI](https://doi.org/10.1109/ISMAR67309.2025.00148) | Comparing an expected state with observations motivates the two-end verification design. The report cites the [arXiv version](https://arxiv.org/abs/2510.18224). | [Preprint and publication record](https://arxiv.org/abs/2510.18224) |
| Chen, T. Y.-H., Ravindranath, L., Deng, S., Bahl, P., & Balakrishnan, H. (2015). Glimpse: Continuous, real-time object recognition on mobile devices. *Proc. ACM SenSys 2015*, 155–168. [DOI](https://doi.org/10.1145/2809695.2809711) | Delayed server recognition and local tracking motivate associating each result with its capture frame. | [Microsoft Research](https://www.microsoft.com/en-us/research/publication/glimpse-continuous-real-time-object-recognition-mobile-devices/) |
| Liu, L., Li, H., & Gruteser, M. (2019). Edge assisted real-time object detection for mobile augmented reality. *Proc. ACM MobiCom 2019*, Art. 25, 16 pages. [DOI](https://doi.org/10.1145/3300061.3300116) | The separation of offloaded detection from rendering and the use of local tracking inform the mobile AR architecture. | [Authors' paper](https://www.winlab.rutgers.edu/~gruteser/papers/mobicom19_augmented_reality.pdf) |
| Google. Use ARCore as input for machine learning models. [ARCore developer documentation](https://developers.google.com/ar/develop/java/machine-learning). | Documents the default 640 × 480 CPU image and the optional higher-resolution CPU stream used for image analysis. | Google for Developers |
