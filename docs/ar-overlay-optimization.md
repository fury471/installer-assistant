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
