# AR 端子标注优化记录

包 B 的操作与离线回放入口见[AR 运行说明](packages/B-ar-runtime.md)和[AR 几何检查](../tools/ar-checks/README.md)。感知识别和空孔评分的证据继续见 [Reader 空孔识别优化记录](../ml/reader-optimization-log.md)。历次交付见 [v4–v7 版本索引](../../../versions/README.md)。

## 2026-11-23 · 首扫上移与短时漏配跳动

### 方法出处

- 用现有 v7 纹理匹配，零均值归一化相关与 OpenCV 的 `TM_CCOEFF_NORMED` 同类。OpenCV 实现匹配规则矩形，Unity 这里已有按 AR 位姿投影的稀疏采样点，保留现成 C# 实现和 Android 依赖。参见 Lewis, *Fast Template Matching*, Vision Interface 1995, pp. 120–123 [作者存档](https://scribblethink.org/Work/nvisionInterface/vi95_lewis.pdf)，[OpenCV 实现公式](https://docs.opencv.org/4.5.5/df/dfb/group__imgproc__object.html)。
- Bolme, Beveridge, Draper & Lui, *Visual Object Tracking Using Adaptive Correlation Filters*, CVPR 2010, pp. 2544–2550，[DOI 10.1109/CVPR.2010.5539960](https://doi.org/10.1109/CVPR.2010.5539960) 使用相关峰质量识别遮挡，允许暂停并恢复跟踪。本步借鉴低置信时保留已验证状态的思路，复用 v7 已有的相关峰和次峰判断。实现沿用本项目的半孔距一致性、锚点局部坐标和固定区间采样。[作者论文](https://www.cs.colostate.edu/~draper/papers/bolme_cvpr10.pdf)
- Google ARCore 说明地图更新时，相机和锚点的世界坐标能显著改变，跨帧位置应放在锚点局部坐标中。用锚点相对相机位姿判断保留范围。首扫近视角门限、两帧平均和位姿区间是项目试验规则。[ARCore 姿态约定](https://developers.google.com/ar/reference/c/group/concepts)

### 适用条件

Android Live，AXIS A4020-E，单次已读端子，实物固定。截屏缺少能逐帧同步的原相机图。用户提供的三个截图、v7 手机几何日志及旧 Reader 纹理对照用于分开判断读数种子、AR 投影和显示校正。近视角保护依赖本次定位几何可用和 AR 尚未失去位置确认。保留范围按镜头相对同一端子的位姿计算。设备被移动到其他地方，或镜头明显改变视角而没有可靠匹配时，继续走原锚点和后台复核。

### 这一步改什么

以 v7 为基线。先备份完整 Unity 工程。复用现有纹理匹配和后台重定位，只控制 Reader 纹理校正什么时候采纳和保留。初读附近在根锚点坐标 35 mm、12° 范围且尚未触发重定位时，拒绝大于半物理孔距的纹理偏移。用相隔不超过三个采样间隔的两张一致图确认整排，取二者平均。纹理短暂失配且镜头相对末次确认位置仍在四个孔距、6° 范围内时，继续投影已经确认的端子。大幅移动仍由原锚点和新匹配接管。补充几何日志以区分新匹配与仍在使用的校正。

### 怎样算通过

- 用 v7 手机日志帧 18 后前三个近视角采样复算。若纹理位移超过半孔距，新逻辑保持扫码几何。近视角小量修正需有两张一致图。
- 用 11:58:11.716→12.732 和 11:58:29.199→30.201 的实拍位姿，构造已确认校正，然后重放失配。分别从同一先验和相机位姿计算显示坐标。新版本不得回到旧投影。超出范围时继续投影已有标注，单帧、冲突帧、过期和缺孔不得覆盖上一份有效校正。
- v7 的真实离屏、空白、重复纹理与有准确位移真值的三个画面夹具仍通过。原 Reader/Controller 流程、人工更正、保存和手电筒回归通过。分别记录桌面匹配耗时、手机待测指标和交付 APK。

### 实际结果

- v7 最后一次 Android 取景日志包含 84 条记录、69 次端子取景采样，21 次报告使用过近期纹理校正。通过同一已读锚点和相机矩阵重建纯 AR 投影，帧 18 后的首三个近视角样本中，实际显示相对旧投影额外上移约 30.0、29.9、29.9 屏幕像素。没有这些采样逐帧对应的原始相机图，数值表示显示路径差，不能单独当作真实孔位误差。见[原始日志](../data/ar-reader-frontal-20261123/phone-v7.jsonl)、[用户截图与指纹](../data/ar-reader-frontal-20261123/screenshot-sources.json)和[投影复算](../data/ar-reader-frontal-20261123/inspect-phone.txt)。
- 在第二次读数中，11:58:11.716→12.732 和 11:58:29.199→30.201 从有校正切到纯投影。镜头相对锚点分别移动 9.9、5.16 mm，转动 0.53°、1.28°。世界坐标曾随地图调整发生约 2 m 的根平移，所以用相对位姿量化。实际日志只存 1 Hz 抽样，无法确认被采样第一张之前有几张纹理匹配成功。
- v8 回放拦下 3/3 个首扫大偏移，两处漏配夹具都保住已确认整排。按后一帧实拍位姿重投影，避免退回比已确认位置高 77.5、101.4 屏幕像素的旧投影。两张一致候选的其中一张由独立时间戳夹具构造。重复时间戳、超过三个采样间隔、位置冲突、缺孔各项均未覆盖上一份确认结果。
- `InstallerAssistant.AR.Editor.ArGeometryChecks.Run` 输出 `ALL PASSED: 395`。新增 22 个检查，原 v7 纹理夹具与两端出入画回归通过。桌面匹配循环 60 次平均 1.856 ms，上一版为同机 1.774 ms。两者都只计纹理匹配，无手机帧时间结论。见[逐项输出](../data/ar-reader-frontal-20261123/geometry-checks.txt)和[回放夹具](../data/ar-reader-frontal-20261123/stability-fixture.cs.txt)。
- `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.Run` 输出 `ALL PASSED: 93`，领域验证 `DOTNET_ROLL_FORWARD=Major dotnet run --no-restore --project tools/domain-tests` 输出 `ALL PASSED`，101 项。改前 Unity 备份 976/976 个文件匹配 v7。生产逻辑只改 `Scripts/AR/ArRig.cs`；本次记录新增到本页。构建与其他运行输出见[验证目录](../../../output/ar-reader-frontal-20261123/)。
- 流程跑批中 Unity Search 索引初始化仍记录与 v7 同类的 `ArgumentOutOfRangeException`，流程夹具 93 项通过，批次退出码 0。
- Android 跑批完成，APK 为 63294064 字节，SHA-256 为 4caf215ca714fd899378b3c220482391a689a741baa650a14f729e4efbfcef3f。Android v2 签名校验通过，签名证书与 v7 相同。见[版本清单](../../../versions/v8/manifest.json)和[Android 构建日志](../../../output/ar-reader-frontal-20261123/android-v8.log)。

### 结论

本步通过预设回放与流程门槛。保留既有纹理匹配，只给 Reader 的大偏移采纳、独立观测一致性和漏配保留范围加约束。尚未覆盖安装 v8。下一步可用相同 Reader 分别测静止首扫、短时漏配、连续换角度及完全出画再回来，记录首扫和回画后的半孔距通过率。现场孔位精度、恢复延迟和帧时间未验证。

## 2026-11-23 · Reader 侧视时选择相邻视角

### 方法出处

- Klein 与 Murray, *Parallel Tracking and Mapping for Small AR Workspaces*, ISMAR 2007, pp. 225–234，[DOI 10.1109/ISMAR.2007.4538852](https://doi.org/10.1109/ISMAR.2007.4538852) 用多个关键帧维持小范围 AR 的跨视图定位。本步借鉴保留多个已验证视角的思想，使用项目已有的稀疏归一化相关匹配和 ARCore 位姿，不移植 PTAM 的建图和特征算法。[作者论文](https://www.robots.ox.ac.uk/~dwm/Publications/Papers/klein_murray_ismar2007/klein_murray_ismar2007.pdf)
- 保留初始参考，同时限制新参考扩展，具体阈值是项目假设。先检查了可否直接复用 [AnchorFusion](../unity/InstallerAssistant/Assets/_Project/Scripts/AR/AnchorFusion.cs) 做视差深度修正。帧 23 的几何日志中，两次相对首扫各移动 53.3 和 57.2 mm 的匹配，分别要求把同一深度乘 0.799 与 1.310，当前观测不支持同一个深度调整。三角化取决于同一物理点的独立对应和相机位姿。参见 Hartley 与 Sturm, *Triangulation*, CVIU 68(2), 146–157, 1997，[DOI 10.1006/cviu.1997.0547](https://doi.org/10.1006/cviu.1997.0547)。

### 适用条件

A4020-E 实物固定，已完成一次有效初读。手机转向时有清楚的中间帧，完整四孔经 v8 两图一致条件确认后才可成为新参考。正视首扫和原角度移出再回来已由 Chen 在 v8 手机上确认。急转到完全看不到共同纹理、遮挡、AR 跟踪不可靠时仍用既有投影和后台复核。实拍截图与日志无逐帧同步，截图用于确认现象，逐项数值使用实拍图的独立孔位或带真值的夹具。

### 这一步改什么

以 v8 为基线，先备份完整 Unity。首扫参考保留，原角度附近继续优先使用它。额外保存最多两张通过既有两帧确认的完整 Reader 视角。候选与已有参考至少相隔 9°，且与提供匹配的视角相隔不超过 22°；以角距离选择最近参考。每次取样只跑一次原相关搜索，色彩、后台识别、Controller 和场景沿用现状。补充日志中的参考数。

### 怎样算通过

- 用已有 session3 Reader 实拍同一设备的正视与侧视成对图评价，使用已标四孔作为位置真值和统一的模拟 AR 初值。对照单一较远参考与最近中间参考，按半个相邻孔距统计。还需要验证首扫优先、参考数量上限、角度与两帧门槛以及参考清除。
- 先前 395 项几何回归和 93 项完整流程继续通过。记录具体覆盖的实拍和夹具、相同搜索次数、体验待测项，以及可覆盖安装的 APK。

### 选择规则的对照

先测按角度直接替换首扫参考。固定 R01 作参考、其余作留出，对 10 张侧视图，首扫参考 5/10，强制用同一组侧视参考仅 2/10。否决只按最接近角度永久切换。保留首扫作为下一次采样的后备，每次仍只搜索一次。补充验收标准为两种参考轮换的配对回放要比只用首扫多恢复，并核对所有通过置信线的结果均在半孔距内。

### 实际结果

- v8 手机文件包含 104 条记录。首次 Reader 已读帧 23 到下一次手动重读，共 58 个取景采样，其中 9 个使用纹理校正。偏离起始相机姿态至少 20° 的 24 个采样中为 0/24，最大角度 65.0°。期间无成功的后台几何更新。截图可见接线口与标注成组拉开。见 [手机原始记录](../data/ar-reader-oblique-20261123/phone-v8.jsonl)、[截图证据索引](../data/ar-reader-oblique-20261123/screenshot-sources.json)。
- 用项目已有 session3 标注文件，按光照层分别配对六组 Reader 的斜视原图，参考与目标不使用同一配置。共 60 个参考—目标配对，对应 12 张不同侧视目标图。每一对用四孔标注拟合统一的行相似变换，再人为加入 `(12, -9)` 个 320 像素采样网格的投影偏差。在这种受控条件下，首扫参考 17/60，侧视参考 22/60，允许首扫回退时任一参考合格 26/60，超过半孔距的已接受结果为 0。室内灯 16/30→25/30，闪光灯 1/30→1/30。不能把这组结果当作自动获得中间帧的现场通过率，因为标注用于产生受控初值，且供比较的中间参考是既有图。见[实验脚本](../data/ar-reader-oblique-20261123/compare-reference-views.py)、[结果](../data/ar-reader-oblique-20261123/reference-view-results.txt)与 [Unity 回归夹具](../data/ar-reader-oblique-20261123/oblique-fixture.cs.txt)。

- `ArGeometryChecks.Run` 输出 `ALL PASSED: 407`。C# 生产匹配器重放原样本得到同样的 17/60、22/60、26/60、0 个错误采纳。新增 12 项覆盖画像选择、首扫优先、漏配首扫回退、参考数量和清除，沿用 v8 首扫及短时失配保留夹具。桌面原匹配循环均值 1.878 ms，与前录 v8 的 1.856 ms 接近，采集及手机帧时间未测。见[验证输出](../data/ar-reader-oblique-20261123/geometry-checks.txt)。
- `ReaderFlowCheckBatch.Run` 输出 `ALL PASSED: 93`，领域验证 `DOTNET_ROLL_FORWARD=Major dotnet run --no-restore --project tools/domain-tests` 输出 `ALL PASSED`，101 项。实际生产逻辑文件为 `Scripts/AR/ArRig.cs`。备份 976/976 个 Unity 文件匹配 v8。见[运行目录](../../../output/ar-reader-oblique-20261123/)。
- Android 跑批完成，APK 为 82085772 字节，SHA-256 为 de8df609bd129817deaccc6912a9a73c3d9a610392dc447649f0d4d5e450694c。Android v2 签名校验通过，签名证书与 v8 相同。见[版本清单](../../../versions/v9/manifest.json)和[Android 构建日志](../../../output/ar-reader-oblique-20261123/android-v9.log)。

### 结论

保留首扫参考与短时持有，增加受约束的中间视角。相邻参考扩大了受控室内灯回放的覆盖范围，闪光灯层没有增加。尚未覆盖手机 v9。下一步现场比较保持实物不动时的缓慢转角、快速转角与回到首扫原角度，检查是否出现半孔距外偏移。现场贴合率、转角跟踪范围与手机帧时仍待验证。

## 2026-11-29 · Controller 出画后端口标注漂移

### 方法出处

- 沿用 v5/v6 的世界锚点、半孔距复核和两张一致画面重定位。v6 恢复了两端旧锚点直接出图，v7–v9 的纹理修正针对 Reader。见 [v6 优化记录](../../../output/ar-overlay-continuity-20261123/optimization-log.md)及本页 v8/v9。
- ARCore [Working with Anchors](https://developers.google.com/ar/develop/anchors)（2024-10-31）建议给相邻物体共用局部锚点。工程已有整排共用的 ARCore 锚点。本步试验假设是用当前图像复核失视后的 Controller 锚点，再恢复显示。

### 适用条件

Android Live，AXIS A1610 固定，已成功读出，移开超过 3 秒再回画。用户截图表明旧标注在回画时仍显示、整排偏离接线口。截图用于确认现象，没有连续 ARCore 位姿和识别请求日志。离线夹具使用独立端口真值和人为施加的 AR 位姿偏差。

### 这一步改什么

以 main 的合并提交 4113ac4 为基线，在 chen/optimization 上让 Controller 端口标注在出画或跟踪丢失后等既有后台定位复核。旧锚点在半孔距内可一次确认，较大偏差由两张一致新画面重锚。跨可见性变化的 Controller 检测结果或待确认候选不得参与恢复。沿用触发条件和后台节奏，3 秒作为现场复现条件。Reader 仍用既有显示路径。代码范围为 ArRig、KeepMarksAligned 与对应几何回归。

### 怎样算通过

- 以 Controller 端口排作为对照。候选应保留首扫显示，出画或丢失跟踪后旧投影返回时应隐藏端口标注。半孔距内的一次复核即可恢复，超过半孔距时单帧与重复帧均不能恢复，第二个独立且一致的画面恢复，最大误差低于半孔距。
- Reader 同角度回画时仍立即显示。已有几何、流程、领域和感知测试通过，构建 App 场景并验证 Android 包签名。真实贴合和等待时长由手机现场验证。

### 实际结果

- 同一测试夹具在 4113ac4 上退出 1，失败项是模拟出画 4 秒后旧 Controller 投影仍可见。候选的 Unity `InstallerAssistant.AR.Editor.ArGeometryChecks.Run` 输出 `ALL PASSED: 86`，新增 11 项。模拟锚点偏移 3 个孔距，单帧、重复帧和跨跟踪区间的旧候选均未恢复显示。两张一致新画面后 8/8 个端口恢复，最大偏差按三位小数报告为 0.000 孔距。Reader 回到原角度立即显示。见[改前失败](../../../output/ar-controller-return-20261129/geometry-baseline-red.log)和[逐项结果](../../../output/ar-controller-return-20261129/geometry-checks.txt)。
- `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.Run` 输出 `ALL PASSED: 65`。设置 `DOTNET_ROLL_FORWARD=Major` 后运行 `dotnet run --project tools/domain-tests -p:NuGetAudit=false -p:RestoreIgnoreFailedSources=true`，101 项通过。`E:/ia-env/venv/Scripts/python.exe -m pytest ml/tests --basetemp=E:/vrar/axis1/tmp/controller-return-20261129/pytest-local` 输出 `63 passed, 1 warning`。[流程](../../../output/ar-controller-return-20261129/flow-checks.txt) · [领域](../../../output/ar-controller-return-20261129/domain.log) · [感知](../../../output/ar-controller-return-20261129/pytest-local.log)
- 沙盒首轮 Unity 许可证 IPC 超时，感知测试停在本地 TestClient，后续用本机进程运行。首轮本机几何夹具漏引入 CableEnd 命名空间，已补齐。最终编辑器几何跑批在调用运行时销毁接口时有 edit-mode 日志，流程跑批有 Search 索引初始化异常。两项最终均退出 0。见[运行命令](../../../output/ar-controller-return-20261129/run-unity.ps1)及同目录的日志。
- Android 跑批 `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.BuildAndroid` 退出 0，输出 `Build Finished, Result: Success.`。APK 为 59827619 字节，SHA-256 为 `f54232b03980b2313c18b6319fa2c0948f4ebbf003ac9485eaea3570bf25c5c3`。apksigner 验证 v2 签名通过，证书与 v11 一致，最终包与 Unity 构建产物 444/444 个有效载荷条目一致。[构建日志](../../../output/ar-controller-return-20261129/android.log) · [验签日志](../../../output/ar-controller-return-20261129/apk-signature.txt)
- `adb install -r` 输出 `Success`，手机上的包与交付 APK 的 SHA-256 一致。本机 5055 `/health` 返回 HTTP 200（classical-3），USB 转发 1 条。手机对实体接线口的贴合精度、回画等待和不同角度的稳定性未验证。[安装日志](../../../output/ar-controller-return-20261129/adb-install.txt) · [服务与转发](../../../output/ar-controller-return-20261129/phone-service.txt)

### 结论

通过离线几何和流程门槛，作为 v12 手机候选保留。生产修改是 [ArRig.cs](../unity/InstallerAssistant/Assets/_Project/Scripts/AR/ArRig.cs) 和 [InstallerApp.Check.cs](../unity/InstallerAssistant/Assets/_Project/Scripts/App/InstallerApp.Check.cs)，回归新增于 [ArGeometryChecks.cs](../unity/InstallerAssistant/Assets/_Project/Scripts/AR/Editor/ArGeometryChecks.cs)。源码快照收录 Git 跟踪文件和本步的工作树修改，感知回归另外使用本机已有未跟踪测试夹具。见 [v12 交付](../../../versions/v12/README.md)。现场用 Controller 首扫后完整移开 4–5 秒，回到原角度并重复一次斜视回画，观察 4 个已接线端子是否贴合及标注恢复等待。

## 2026-11-29 · Controller 本地纹理回画

### 方法出处

复用 v7–v9 Reader 的 ArPinImageMatcher、两帧一致确认和锚点局部坐标重投影。沿用 v6 由世界投影决定可见性的行为。Controller 回画试验增加局部匹配失败后的搜索范围，以覆盖较大的 AR 位姿偏移。

### 适用条件

Android Live，固定 AXIS A1610，首扫成功。现场 v12 的取景记录用于验证旧锚点已回画但显示被挡住。日志没有同步的回画相机帧。用既有 A1610 感知原图和真值平移生成回放输入，评估匹配和最终端口坐标。

### 这一步改什么

以 v12 源码和工作树为基线。去掉 Controller 的 v12 显示等待，复用 Reader 纹理参考生成与显示纠偏，用 Controller 自己的孔距。原有匹配范围先运行，Controller 需要复核且窄搜索失败时允许扩大搜索；沿用 0.12 秒采样间隔，扩大搜索失败后加一个间隔。Reader 的范围和阈值保持原样。保留既有后台位置复核。

### 怎样算通过

Controller 原角度重新入画时可立即绘制旧投影，首扫和 Reader 返回通过原有回归。带已知远距离平移的 A1610 图像在两张一致新输入后恢复全部端口，误差小于半孔距。不同图像和重复纹理继续拒绝。记录编辑器实测匹配耗时，构建验签并核查手机覆盖安装。实物贴合和移动时手机帧率待现场验证。

首轮使用 ±96 像素全量搜索，两次匹配合计 53.1 ms。为减小回画时的开销，最终候选先按每 5 个纹理采样点取 1 个筛选搜索位置，相关性低于 0.55 的位置不做全量评分。通过筛选后仍用原相关阈值 0.82、次峰差 0.07 和双帧位置一致门槛。Controller 扩大搜索的最短采样间隔改为 0.24 秒。拿同一原图和同样的平移复测，并增加完全重复和合成纹理输入。

### 实际结果

- v12 手机日志有 61 次 Controller 取景采样，其中 37 次旧锚点已投回画面且仍待确认。37/37 次没有绘制任何端口。该记录没有恢复确认事件。[摘要](../../../output/ar-controller-texture-20261129/phone-summary.txt) · [原始 AR 日志](../../../output/ar-controller-texture-20261129/20261129-230726.jsonl)
- 同一 Unity 几何回归在 v12 源码上失败于「Controller 回画后在后台响应前恢复显示」。首轮候选几何 100 项通过。取 A1610 原图 f165，320×180 纹理平移 (60, −12) 像素，比原 ±28 搜索更远。两张一致纹理输入后 8/8 次端口投影恢复，最大偏差按三位小数报告 0.000 孔距。该平移回放没有重现照明或视角的变化。[v12 对照](../../../output/ar-controller-texture-20261129/geometry-baseline-red.log) · [首轮结果](../../../output/ar-controller-texture-20261129/geometry-initial-checks.txt)
- `DOTNET_ROLL_FORWARD=Major dotnet run --no-restore --project tools/domain-tests` 输出 `ALL PASSED`，101 项。感知首轮受 C 盘空间耗尽影响，日志为 5 failed、58 passed。把测试临时文件和输出句柄都放到 E 盘后重跑 `pytest ml/tests`，输出 `63 passed, 1 warning in 35.08s`。[领域](../../../output/ar-controller-texture-20261129/domain.log) · [感知重跑](../../../output/ar-controller-texture-20261129/pytest-local.log)
- 最终 `InstallerAssistant.AR.Editor.ArGeometryChecks.Run` 输出 `ALL PASSED: 115`。同一 A1610 原图和另一个合成纹理夹具都恢复 8/8 个端口，最大偏差按三位小数报告 0.000 孔距。两组的空白影像和复制出的重复纹理均被拒绝。原图两次匹配累计 11.1 ms，首轮全量扩展搜索为 53.1 ms，合成纹理为 12.0 ms。耗时仅是 Unity 编辑器的匹配和端口校正，未测 Android 帧时间。[逐项结果](../../../output/ar-controller-texture-20261129/geometry-checks.txt) · [运行命令](../../../output/ar-controller-texture-20261129/run-final.ps1)
- `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.Run` 输出 `ALL PASSED: 65`。Unity 编辑器仍记录既有 Search 索引异常，测试退出 0。Android `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.BuildAndroid` 退出 0，输出 `Build Finished, Result: Success.`。APK 为 63288431 字节，SHA-256 为 `b603aa2eae63fc18cb9337ef856d230446635cf6a75c8a9b7abd8e1238ae56c7`。apksigner 验证 v2 通过，证书与 v12 一致，APK 有效载荷 444/444 项匹配 Unity 构建产物。[流程](../../../output/ar-controller-texture-20261129/flow-checks.txt) · [构建](../../../output/ar-controller-texture-20261129/android-final.log) · [验签](../../../output/ar-controller-texture-20261129/apk-signature.txt)
- `adb install -r` 输出 `Success`，手机 APK 与交付包 SHA-256 一致。本机 5055 `/health` 返回 HTTP 200（classical-3），USB 转发 1 条。手机实物贴合精度、回画纠偏等待和不同角度下的恢复范围未验证。[安装](../../../output/ar-controller-texture-20261129/adb-install.txt) · [服务](../../../output/ar-controller-texture-20261129/phone-service.txt)

### 结论

通过离线和构建门槛，交付 [v13](../../../versions/v13/README.md) 作手机候选。生产修改集中于 [ArRig.cs](../unity/InstallerAssistant/Assets/_Project/Scripts/AR/ArRig.cs) 和 [ArPinImageMatcher.cs](../unity/InstallerAssistant/Assets/_Project/Scripts/AR/ArPinImageMatcher.cs)，回归见 [ArGeometryChecks.cs](../unity/InstallerAssistant/Assets/_Project/Scripts/AR/Editor/ArGeometryChecks.cs)。世界投影仍提供即时绘制，平移超出匹配范围或新画面的纹理证据不足时可能暂时保留偏移。现场先复测同角度移开 4–5 秒后回画，再测斜视回画。
