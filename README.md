<p align="center">
  <img src="docs/images/banner.png" width="100%" alt="知径 LearnDesk · 在原窗口找按钮，跟着橙框学操作">
</p>

<p align="center">
  <a href="https://github.com/h1neolzr7f/LearnDesk/releases/latest"><img alt="Windows x64" src="https://img.shields.io/badge/Windows_10_%2F_11-x64-116952?style=flat-square"></a>
  <a href="https://github.com/h1neolzr7f/LearnDesk/actions/workflows/windows.yml"><img alt="Windows 构建与测试" src="https://github.com/h1neolzr7f/LearnDesk/actions/workflows/windows.yml/badge.svg"></a>
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-b96a22?style=flat-square"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/h1neolzr7f/LearnDesk/releases/latest/download/LearnDesk.exe">下载免安装版</a></strong>　·　
  <a href="https://github.com/h1neolzr7f/LearnDesk/releases/latest">安装包与校验值</a>　·　
  <a href="https://github.com/h1neolzr7f/LearnDesk/releases/latest/download/LearnDesk-First-Lesson.html">下载第一课</a>　·　
  <a href="docs/guide.md">使用指南</a>　·　
  <a href="README.en.md">English</a>
</p>

**知径是给新手开发者用的 Windows 软件学习助手。** 教程说“打开调试控制台”，你却连调试入口都找不到？知径把下一步要点的位置标出来，告诉你点完应该看到什么。碰到没见过的图标，打开「自由探索」，把鼠标停在上面就能看讲解。

## 从这三个入口开始

| 入口 | 怎么用 |
| --- | --- |
| **认识软件** | 选一个打开的窗口，按编号浏览功能分区。点「原窗口看分区」，对照实物看 8 秒。 |
| **自由探索** | 把鼠标放到图标上。先看用途，稍等片刻展开说明。想继续就点浮条上的「带我操作」。 |
| **带我操作** | 选一条本机路线，或者输入目标。知径给出每一步要点的位置和做完后的变化。 |

![知径工作台，三个入口分别是认识软件、自由探索、带我操作](docs/images/home.png)

## 第一课 · 在 VS Code 里找到调试入口

从工作台点 **开始图标练习**。可以先点「认识分区」，看懂标题栏、活动栏、侧栏、编辑区和底部面板。先找双文件图标和放大镜，再找带小虫的播放图标。点到行号左边，看看红点出现在哪里，最后到断点列表和调试控制台核对。

![六步交互示意，橙框随步骤依次移到资源管理器、搜索、运行和调试、断点栏、断点列表与调试控制台](docs/images/practice.gif)

图中是内置的交互示意。可以直接[下载这一课](https://github.com/h1neolzr7f/LearnDesk/releases/latest/download/LearnDesk-First-Lesson.html)，下载后双击，用浏览器打开，无需安装 VS Code、Python 或配置模型。

## 回到自己的软件

| 你想做什么 | 从这里开始 |
| --- | --- |
| 认识旁边的图标 | 点 **自由探索**，鼠标稍停就能看用途。退出后回到刚才的步骤。 |
| 知道功能名，找不到位置 | 在目标窗口按 **Ctrl + Alt + F8**，搜“调试入口”或 “Run and Debug”，核对名称后点「标出」。 |
| 一边看一边做 | 点 **带我操作 → 真实窗口跟练**，选择 VS Code。浮窗每步给出位置示意和完成标志。 |
| 只想临时看一个图标 | 真实窗口跟练时指向它按 **F2**。无需点击，进度不变。 |

<p align="center">
  <img src="docs/images/location2.png" width="39%" alt="第 3 步，运行和调试图标的位置示意">
  　　
  <img src="docs/images/location3.png" width="39%" alt="第 4 步，断点设在行号左边">
</p>

橙框依赖软件公开的控件信息。调试面板里的运行按钮可能与侧栏图标同名，知径会核对控件类型。行号边栏、自绘图标或重名控件无法精确定位时，请看浮窗小图，或点「校准位置」。**实际点击由你完成。** 自由探索不会拦截点击。

## 窗口分区与扩展练习

![分区导览示例，位置数据来自测试窗口样例](docs/images/overview.png)

图中是使用模拟控件生成的分区图。窗口公开了区域类型时会标出「已确认区域类型」。仅根据按钮分布推测的区域会单独标记。桌面端的自由探索包含 VS Code、主流浏览器、办公软件、Blender、Unity 和 Photoshop 的部分中英文术语。

**自绘图标也可以教给知径。** 在分区导览点「看不清图标？」确认一次本机取景，再打开「图标记忆」。选中图标并命名，下次可在相同软件的截图里匹配。重复图案、缩放或换主题可能影响识别。需要 AI 帮忙时，可在开启视觉的自定义接口中选择「只问图标」，确认后只发送预览中的局部图和问题。

内置 **29 条路线、125 个步骤**，另有 18 节基础课。熟悉界面后，可以在 VS Code 搜索项目、练习断点，或在浏览器和办公软件里练习。编程选修包含 Python 报错复现、文件保存检查，以及用四个样例验证 JavaScript 取值逻辑。

<details>
<summary>查看办公练习与 Python 陪练</summary>

![用专属文件练习表格公式](docs/images/sheet.png)

<img width="350" src="docs/images/coach.png" alt="Python 陪练浮窗">

</details>

## 安装与隐私

- Windows 10 / 11 x64，需 .NET Framework 4.8。独立版与当前用户 MSI **均未签名**。可用 `Get-FileHash .\LearnDesk.exe -Algorithm SHA256` 对照发行页的 `SHA256SUMS.txt`。
- 本地找控件、第一课和自由探索均可离线使用。自由探索读取鼠标下的控件名称和帮助文本，结合本地词条给出说明。没有可读信息时会提示无法识别。
- AI 答疑可选 DeepSeek Harness 或兼容 Chat Completions 的接口。发给服务商的内容可能包含你选中的控件、材料和提问。附图需要另行开启并确认，服务可能收费。
- 手动保存的图标缩略图随学习库在本机加密。练习文件以明文保存在本机。卸载保留学习资料。详见[数据范围和清理方法](docs/guide.md#数据和边界)。

## 开发与贡献

```powershell
.\build.ps1
.\build.ps1 -Offline
.\Offline.exe
.\Offline.exe --contract
```

[构建环境与代码结构](CONTRIBUTING.md) · [提交适配需求](https://github.com/h1neolzr7f/LearnDesk/issues/new/choose) · [版本记录](CHANGELOG.md) · [MIT 许可证](LICENSE)

项目中的山谷与狐狸插画由生成式 AI 为知径创作，界面示意为项目绘制。文中软件名及商标归各自权利人所有。
