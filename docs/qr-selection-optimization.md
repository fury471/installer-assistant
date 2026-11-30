# 2026-11-29 · 多个项目二维码的冻结帧点选

## 方法出处

复用工程已经集成的 ZXing.Net 0.16.11 及 [BarcodeReaderGeneric.DecodeMultiple](https://github.com/micjahn/ZXing.Net/blob/master/Source/lib/BarcodeReaderGeneric.cs)。只开 QR 格式时，上游走专用 QR 多码检测。点选交互参考 Chen 提供的截图，使用安装助手的 UI 样式和已有标签、校验流程。

## 适用条件

Live 扫描帧能解码至少两个不同的项目标签。来自其他用途的 QR 无线缆语义，同一内容的重复贴纸无须消歧。实验使用生成的完整二维码与已知位置，用真实解码和 Unity 交互验证。模糊、遮挡导致无法解码的码和实机的采集时间由现场测试评估。

## 这一步改什么

以 v13 为基线。单码进入现有鉴别、回读与保存流程。多个合法项目标签使用同一帧创建冻结预览，给二维码本身和带标签名的选项绑定各自原始结果。取消时返回实时扫码。保持既有扫码接口、旧单码回退和端口 AR 投影。预览从拍摄帧获取方向并保留完整视野。

## 怎样算通过

- 真实 ZXing 解码至少两码的合成图，区分 CTRL、DEV 和不同线缆。单码及与无关码同屏仍可自动扫描，重复内容不弹选。原始帧 ID 和点位随选择提交。
- 预览上的位置与二维码对齐，点选可进入核验，取消后可以再次扫描，选错端时仍触发已有校验。运行几何、Unity 流程、领域和感知回归，构建验签并核对覆盖安装。手机扫纸标的点选体验单独验证。

## 实际结果

- Android 目标下的 Unity `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.Run` 输出 `ALL PASSED: 78`。相对 v13 新增 13 项。800×460 RGBA 夹具包含两个项目标签，其中一码旋转 90°，并同时放入一个无关码。识别得到 2 个可选项，保留原图帧 ID 和各自坐标。单码、项目码与无关码同屏、重复项目码 3/3 直进，无关码单独出现仍走不可读状态。多码夹具单次编辑器扫描协程 29 ms，包含协程等帧时间。[流程逐项结果](../../../output/qr-selection-20261129/flow-checks.txt)
- 生产 UI 流程测试覆盖预览中的 2/2 个点选标记贴合预设位置、冻结期间不读取新帧、取消后回到单码扫描、右侧二维码提交对应线缆、帧和坐标，以及选中已保存端仍被原规则拦下。真实纸标的距离、反光、部分遮挡和点选体验未验证。
- Unity `InstallerAssistant.AR.Editor.ArGeometryChecks.Run` 输出 `ALL PASSED: 115`。设置 `DOTNET_ROLL_FORWARD=Major` 后运行 `dotnet run --no-restore --project tools/domain-tests`，101 项通过。Python `pytest ml/tests --basetemp=E:/vrar/axis1/tmp/controller-return-20261129/pytest-v14` 输出 `63 passed, 1 warning in 35.30s`。流程跑批保留已知的 Unity Search 索引日志，最终退出 0。[批量命令](../../../output/qr-selection-20261129/run-unity.ps1) · [几何](../../../output/qr-selection-20261129/geometry-checks.txt) · [领域](../../../output/qr-selection-20261129/domain.log) · [感知](../../../output/qr-selection-20261129/pytest-local.log)
- 首轮本机 D3D11 渲染时，切换预览输出尺寸后照片仍用创建时的固定尺寸，与点选控件错开。实际改动改用同一适配容器的拉伸坐标处理旋转和镜像。同时，取消后跳过仍在缓存中的同一图像，避免立刻再次弹选。最终重复相同用例，流程 `ALL PASSED: 79`、几何 `ALL PASSED: 115`，多码夹具一次解码协程耗时 30 ms。新增用例覆盖取消后旧帧不重弹。[首轮截图](../../../output/qr-selection-20261129/initial-qr-selection-fixture.png) · [最终流程](../../../output/qr-selection-20261129/flow-checks.txt)
- 最终本机 D3D11 渲染 540×1200 预览。截图上两个项目二维码与其蓝色点选标记重合，底部两项可以按标签身份选择，第三个无关码没有点选标记。[最终截图](../../../output/qr-selection-20261129/qr-selection-fixture.png) · [渲染命令](../../../output/qr-selection-20261129/run-ui-preview.ps1)
- `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.BuildAndroid` 退出 0，输出 `Build Finished, Result: Success.`。APK 为 82076340 字节，SHA-256 为 `19a95205341e4c01a60474c1a9519ca4d98ceb23e604c134912f1f8f4927eef6`。v2 签名和 v13 证书一致，最终包与 Unity 产物 444/444 个有效载荷一致。[构建](../../../output/qr-selection-20261129/android-final.log) · [验签](../../../output/qr-selection-20261129/apk-signature.txt)
- `adb install -r` 输出 `Success`，手机上的 APK 哈希与最终包一致。5055 服务 HTTP 200（classical-3），USB 转发 1 条。[安装](../../../output/qr-selection-20261129/adb-install.txt) · [转发](../../../output/qr-selection-20261129/phone-service.txt)

## 结论

通过离线解码、交互、渲染及 Android 构建标准，作为 [v14 手机候选](../../../versions/v14/README.md)。点选仅用于同帧中解出的多个不同项目标签。下一步现场可依次测试单码自动进入、两张项目标签同框后分别点选、取消后移向单码。手机实物扫码表现未验证。

## 2026-11-30 · 可折叠标签列表与首页切换线缆

### 方法出处

复用 v14 的冻结帧与编号点选、UiKit 的按钮和滚动容器，以及首页已有的 Scan Dock、Activity 与会话记录。交互依据 Chen 的真机截图与本步要求。

### 适用条件

Live 多个不同项目二维码成功解码，或首页存在至少一条已保存一端的线缆。回归采用两码及四码夹具和两个待完成项。安装后的真机触控与扫码由 Chen 复测。

### 这一步改什么

以 v14 为基线。详情默认折叠，展开后最多三行可见、更多项目可滚动，照片上的编号始终可点。Finish 卡片上的红叉只切换首页提示，Activity 和已存读数保留。下一次保存首端时重新出现 Finish 卡片。默认 Scan a cable 卡片无红叉。

### 怎样算通过

两码和四码同屏可切换展开折叠，冻结图保留原帧，点击第四项或图上编号可得到正确选择。首页有待完成项时有红叉，点叉后新扫码入口处于初始状态，旧读数和多个 Activity 项可继续使用，新的首端保存后恢复常规 Finish 提示。几何、流程、领域、感知回归通过，渲染核对界面并构建验签覆盖安装。

### 实际结果

- `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.Run` 输出 `ALL PASSED: 97`。真实 ZXing 夹具成功辨识四码，默认四枚图钉都可点。展开只占固定区域，滚到底选第 4 项返回同一帧的第 4 个标签。再次收起后复用同一纹理。两个待完成项的首页夹具点红叉后显示无红叉的初始 CTA，进入中性扫码。两项留在 Activity，已存 Controller 读数对象保持可用。下一次首端保存恢复 Finish。见[流程逐项结果](../../../output/scan-dock-20261130/flow-checks.txt)。
- D3D11 渲染 4 张 540×1200 截图，逐一检查图上标记、详情展开/折叠和首页卡片的叉号位置。首轮截图测试的工具函数误要求首页有扫码底栏，已修正后通过。见[折叠](../../../output/scan-dock-20261130/qr-list-collapsed.png)、[展开](../../../output/scan-dock-20261130/qr-list-expanded.png)、[Finish](../../../output/scan-dock-20261130/scan-finish.png)和[Scan a cable](../../../output/scan-dock-20261130/scan-new.png)。
- `InstallerAssistant.AR.Editor.ArGeometryChecks.Run` 输出 `ALL PASSED: 115`。`DOTNET_ROLL_FORWARD=Major dotnet run --no-restore --project tools/domain-tests` 输出 `ALL PASSED`，101 项。`pytest ml/tests --basetemp=E:/vrar/axis1/tmp/controller-return-20261129/pytest-v15` 输出 `63 passed, 1 warning in 35.39s`。[批量命令](../../../output/scan-dock-20261130/run-unity.ps1) · [几何](../../../output/scan-dock-20261130/geometry-checks.txt) · [领域](../../../output/scan-dock-20261130/domain.log) · [感知](../../../output/scan-dock-20261130/pytest-local.log)
- Android `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.BuildAndroid` 退出 0，输出 `Build Finished, Result: Success.`。APK 为 82078695 字节，SHA-256 `8a51ba078a954824d6c28874e63a865e356e6c277602f1f5883f353f630cf488`。v2 签名与 v14 证书一致，444/444 个有效载荷与 Unity 产物相同。[构建](../../../output/scan-dock-20261130/android-final.log) · [验签](../../../output/scan-dock-20261130/apk-signature.txt)
- `adb install -r` 输出 `Success`。手机 APK 摘要与交付包一致，感知服务 HTTP 200，USB 转发 1 条。[安装](../../../output/scan-dock-20261130/adb-install.txt) · [服务](../../../output/scan-dock-20261130/phone-service.txt)

### 结论

通过流程、渲染与 Android 验证，交付 [v15](../../../versions/v15/README.md)。改动集中于 App 扫码交互和首页续接提示。切换提示为本次会话状态，Activity 仍可续接已有记录。现场可先用四码展开/滚动，再保存一个端并回首页试红叉。真机触控、纸标和新线缆切换未验证。

## 2026-11-30 · 首页显式新建与续接

### 方法出处

沿用现有 StartCheck、ScanLabel 的配对校验和按标签保存首端的记录。Chen 的 v15 真机试验发现红叉仅改变首页入口，SelectCableForCheck 仍按扫描标签查询旧首端。

### 适用条件

首页至少一条未完成检查，操作员点红叉后从通用按钮开始，或直接点 Activity／Finish 指定记录。对照样本包含同一线缆的旧 Controller 记录、新扫描的 Reader 标签，以及另一条较早的未完成线缆。

### 这一步改什么

以 v15 为基线。红叉后的主按钮传入新检查意图，首扫与旧端点隔离。Activity 和 Finish 传入具体未完成项，用既有的线缆/端别校验只接受它的另一端。新检查未保存前保留旧记录，确认保存同一线缆的新首端后替换该线缆的未完成读数。其他线缆与已产出的报告保留。沿用重启后原有记录的兼容入口。

### 怎样算通过

同一标签在 v15 重现自动进入第二端，在新版本从首端开始。未保存退出后仍可点击旧项续接。两条待办时点较旧项选中它，即使扫到别的线缆也按配对规则拦下。扫到正确另一端进入第二端，重新保存新首端后旧对端不再参与。常规回归、Android 构建验签和安装通过。

### 实际结果

- 改前在 v15 源码上运行新增 UI 用例，`InstallerAssistant.App.Editor.ReaderFlowCheckBatch.Run` 退出 1，失败项「Scan a cable after the cross starts at end one even for the same cable」。旧读数仍被自动匹配。候选相同入口、相同标签跑通，流程 `ALL PASSED: 105`。[v15 对照](../../../output/scan-entry-20261130/flow-v15-control.log) · [候选逐项结果](../../../output/scan-entry-20261130/flow-checks.txt)
- 两条待完成记录的夹具中，点红叉后扫同一条线缆进入第一端，未保存退出后可选旧项。点较早的 Activity 项从其正确端点恢复，扫到另一条线缆被原配对校验拦下。重新保存同一线缆的新首端，仅替换该线缆的未完成读数，另一条仍保留。
- `InstallerAssistant.AR.Editor.ArGeometryChecks.Run` 输出 `ALL PASSED: 115`。`DOTNET_ROLL_FORWARD=Major dotnet run --no-restore --project tools/domain-tests` 输出 `ALL PASSED`（101 项）。`pytest ml/tests --basetemp=E:/vrar/axis1/tmp/controller-return-20261129/pytest-v16` 输出 `63 passed, 1 warning in 35.35s`。[命令](../../../output/scan-entry-20261130/run-unity.ps1) · [几何](../../../output/scan-entry-20261130/geometry-checks.txt) · [领域](../../../output/scan-entry-20261130/domain.log) · [感知](../../../output/scan-entry-20261130/pytest-local.log)
- Android `InstallerAssistant.App.Editor.ReaderFlowCheckBatch.BuildAndroid` 退出 0，APK 为 82082831 字节，SHA-256 `ef373371cae2f8db5d95f17e32938da636f748985e9a9ce38be5beb77d9c6011`。v2 验签、与 v15 证书一致、444/444 个有效载荷条目匹配。ADB 覆盖安装返回 `Success`，手机包摘要一致，5055 健康检查 HTTP 200，USB 转发 1 条。[构建](../../../output/scan-entry-20261130/android-final.log) · [验签](../../../output/scan-entry-20261130/apk-signature.txt) · [安装](../../../output/scan-entry-20261130/adb-install.txt) · [服务](../../../output/scan-entry-20261130/phone-service.txt)

### 结论

交付 [v16](../../../versions/v16/README.md)。离线用例直接经过首页按钮与 Activity，验证了入口意图直到扫描和保存的结果。本步新建意图针对红叉之后的入口，旧版重启后无法在会话 Activity 中显示的存档仍沿用既有读取方式。下一步在手机复测同一标签新建、退出保留旧项、选旧项续接。真机交互未验证。
