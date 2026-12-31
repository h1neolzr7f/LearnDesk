# 开发与验证

在 Windows x64 安装 .NET SDK、.NET Framework 4.8 Developer Pack 和带有 Windows.winmd 的 Windows SDK。构建脚本从本机 SDK 选取 Roslyn，引用系统框架程序集，不需要 NuGet 还原。

```powershell
.\build.ps1
.\build.ps1 -Offline
.\Offline.exe
.\Offline.exe --contract
```

第一条生成 LearnDesk.exe。测试需要 PATH 中的 python.exe。每次运行在独立的 Offline-随机编号 目录创建样例、测试学习库和离屏预览。接口测试使用临时 DSH 替身和本机回环地址，无需真实密钥。离屏断言覆盖合成控件和状态变化，无法替代真实窗口测试。

## 自绘图标测试

构建后运行 `powershell.exe -NoProfile -File QA/check-icons.ps1`。脚本在内存中绘制本机 Segoe MDL2 Assets 图形，并以字母和数字作为负样本。它只验证同一字体在不同尺寸下的表现，不代表第三方软件实测准确率。另见 `QA/Offline.cs` 的手绘放大镜、换色缩放、重名冲突和局部变化检查。

## 浏览器测试

安装 Chrome 与 Node.js。在一次离屏测试之后，从仓库根目录执行以下命令。

```powershell
npm install --no-save --package-lock=false playwright
$test = Get-ChildItem Offline-*/home.png | Sort-Object LastWriteTime -Descending | Select-Object -First 1
node QA/test-web.cjs $test.Directory.FullName
```

脚本在独立的无头 Chrome 中打开生成的练习文件。验证六步高亮、错误点击、F2、自由探索的进度保留、窄屏布局和编程选修。也可以直接打开 src/orientation.html 调整示意页。

## 从哪里开始修改

| 范围 | 文件 |
| --- | --- |
| 第一课和真实窗口位置图 | [Orientation.cs](src/Orientation.cs)、[orientation.html](src/orientation.html) |
| 图标词条、悬停解释、窗口管理 | [IconGuide.cs](src/IconGuide.cs)、 [Explore.cs](src/Explore.cs)、[FloatingExplorer.cs](src/FloatingExplorer.cs) |
| 分区与局部识别 | [WorkspaceMap.cs](src/WorkspaceMap.cs)、[RegionOverlay.cs](src/RegionOverlay.cs)、[IconMemory.cs](src/IconMemory.cs) |
| 控件读取、名称匹配和标注 | [Engine.cs](src/Engine.cs)、[Adapt.cs](src/Adapt.cs)、[Guide.cs](src/Guide.cs) |
| 路线、跟练浮窗和步骤核对 | [Tracks.cs](src/Tracks.cs)、[Companion.cs](src/Companion.cs)、[Trip.cs](src/Trip.cs) |
| 模型连接、数据保存 | [Transport.cs](src/Transport.cs)、[Store.cs](src/Store.cs) |
| 回归检查 | [Offline.cs](QA/Offline.cs)、[test-web.cjs](QA/test-web.cjs) |

新增图标解释时请写出它解决的问题、点击后会发生什么，并补齐中英文名称。避免通过固定屏幕坐标猜测真实窗口位置。请验证同名、禁用、焦点切换与手动恢复等场景。

## 打包

使用 Windows x64 CPython 3.11 执行 `python package.py`。脚本依赖 msilib。先构建独立程序，再生成 MSI。升级版本时同步维护程序集版本、清单、安装包版本与 ProductCode，保留 UpgradeCode。发行版使用未签名的当前用户安装程序。

Templates 和 QA/Examples 中的空白模板及样例由 QA/office.py 生成。只在需要重建它们时安装 openpyxl、python-docx 和 python-pptx。项目的两幅插画位于 Art 目录。

### 商店打包准备

运行 build.ps1 后，在 Windows PowerShell 5.1 中执行下列命令进行测试。生成物位于 obj 中，仅供结构验证，不要将测试身份的包发布给用户。

```powershell
.\packaging\build-msix.ps1 -Identity LearnDesk.LocalBuild -Publisher 'CN=LearnDesk Local Test' -PublisherDisplayName 'LearnDesk Local Test'
```

正式提交前需改用 Partner Center 为应用分配的标识、发布者和显示名，完成审核及打包应用的实际安装和数据迁移验证。打包脚本不会签名、上传或更改证书信任设置。

## 反馈

请注明 Windows 与目标软件版本、界面语言、缩放比例和期望定位的图标。截图前遮挡账号、路径和项目内容。请勿上传学习库、私有代码、访问令牌或真实对话。
