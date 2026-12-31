![LearnDesk — a Windows desktop coach](docs/images/banner.png)

[中文](README.md) · [Windows downloads](https://github.com/h1neolzr7f/LearnDesk/releases/latest) · [Try the offline lesson](https://github.com/h1neolzr7f/LearnDesk/releases/latest/download/LearnDesk-First-Lesson.html)

# Find your way around unfamiliar software

LearnDesk is a Chinese-language Windows coach for beginner developers. It marks a control in your chosen window and explains what should change after you click. Turn on **自由探索** (Explore) and hover over a different icon to learn what it does. No account or model is required for these features.

![A six-step interactive map of a code editor](docs/images/practice.gif)

![Three ways to learn](docs/images/home.png)

**认识软件** maps the selected window. Numbered areas come from accessibility roles or inferred groups of controls. Use **原窗口看分区** to display the map over the real application for eight seconds. **自由探索** explains icons on hover. **带我操作** opens local walkthroughs and optional AI guidance.

For custom-drawn icons, opt in to a local screenshot and select **图标记忆** to save a 16 × 16 grayscale sample with a label. Matching is manual, app-specific and sensitive to theme and scale. Ambiguous matches are rejected. With a compatible vision provider, you can also send a single previewed crop instead of an entire window.

Start with the offline map. Find Explorer, Search and Run and Debug, place a breakpoint, locate its entry and open the Debug Console. The map is a simulation. For the real application, choose **带我操作 → 真实窗口跟练** and select a VS Code window. The coach displays a reference diagram and uses Windows UI Automation to identify accessible controls. Custom-drawn icons, duplicate names and hidden panels may need manual calibration.

- Press **Ctrl + Alt + F8** in an application to search its controls by name. English and Chinese aliases are supported.
- While following a real window, point at a control and press **F2** for a single explanation. Pause or exit coaching to restore the normal key behavior.
- **自由探索** continuously reads control names and help text locally. It does not capture screenshots, send hover data to a model or block clicks. Select **退出探索** to return.
- Optional AI questions use your own DeepSeek Harness setup or a Chat Completions endpoint. Check the outgoing context before sending. Provider charges may apply.

Windows 10 or 11 x64 and .NET Framework 4.8 are required. The portable EXE and per-user MSI are unsigned. Check the SHA-256 values included in the release. Practice files remain on disk after uninstall.

[Build and test](CONTRIBUTING.md) · [MIT license](LICENSE)
