using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Study.UI;

namespace Study
{
    internal static class Orientation
    {
        internal const string Id = "orientation";
        internal const string Name = "找到功能图标和调试入口";
        internal static readonly string[] Targets = { "资源管理器", "搜索", "运行和调试", "第 3 行断点栏", "断点", "调试控制台" };

        internal static Course Simulation() => new Course(Id, Name, "从项目文件到调试控制台，跟着橙框点一遍。", "3 分钟", 0, "",
            new Unit("web", "文件树", "点左上方的双文件图标。", "", "左栏出现项目文件。", "资源管理器列出项目结构。", "找两张重叠的纸。"),
            new Unit("web", "项目搜索", "点左侧放大镜。", "", "侧栏出现搜索框。", "一次搜索整个项目。", "在文件图标下面。"),
            new Unit("web", "运行和调试", "点左侧带小虫的播放图标。", "", "侧栏出现变量和断点。", "调试视图把相关工具集中到一起。", "在分支图标下面。"),
            new Unit("web", "设置断点", "点第 3 行行号左边的空白处。", "", "行号旁出现红点。", "调试时可在这里暂停。", "看橙框，不要点代码文字。"),
            new Unit("web", "断点列表", "点侧栏下方的「断点」。", "", "列表出现 main.py 第 3 行。", "可以在这里核对断点位置。", "在调用堆栈下方。"),
            new Unit("web", "调试控制台", "点下方的「调试控制台」。", "", "显示调试会话状态。", "控制台与命令终端用途不同。", "在输出与终端之间。"));

        internal static Track Live()
        {
            var track = new Track("orient-live", "VS Code", "Code|Code - Insiders", "真实窗口跟练",
                "熟悉界面|找图标|运行和调试|调试入口|调试控制台|熟悉软件|功能位置",
                "先在 VS Code 打开一份有可执行语句的练习文件。只练习找位置，无需启动程序。小图按默认布局绘制。");
            void Add(string action, string check, string labels, string state, string help)
            {
                track.steps.Add(new Hint { step = action, check = check, find = labels, evidence = labels, verify = state, help = help });
            }
            Add("点活动栏的双文件图标「资源管理器」。已打开就直接核对。", "侧栏显示文件树或打开文件夹的入口。", "资源管理器|Explorer", "selected", "按 Ctrl+Shift+E。侧栏可能被移到右边。");
            Add("点活动栏放大镜「搜索」。", "侧栏出现跨文件搜索框。", "搜索|Search", "selected", "按 Ctrl+Shift+F。Ctrl+F 只查当前文件。");
            Add("点带小虫的播放图标「运行和调试」。", "侧栏切换到调试视图。无需启动调试。", "运行和调试|Run and Debug", "selected", "按 Ctrl+Shift+D。图标被收起时先看活动栏的更多菜单。");
            Add("挑一行可执行代码，点行号左边的空白处。小图以第 3 行为例。", "出现红点或空心断点标记。", "", "manual", "也可以将光标放在这一行按 F9。行号边栏可能不提供控件名称，可用「校准位置」框定。");
            Add("在调试侧栏下方找到「断点」。如果已折叠，点标题展开。", "能看到刚才的文件名和行号。练习后再点红点即可移除。", "断点|Breakpoints", "expanded", "可在调试侧栏的更多菜单里找「断点」。已展开时直接手动确认。");
            Add("在底部面板点击「调试控制台」。", "选中调试控制台标签。没有调试会话时内容可能为空。", "调试控制台|Debug Console", "selected", "面板隐藏时按 Ctrl+Shift+Y，或从「查看」菜单找「调试控制台」。");
            return track;
        }

        internal static bool IsLive(Trip trip) => trip.Local && trip.turn.steps == Track.Built[0].steps;

        // VS Code exposes a second, identically named button that starts a debug session.
        // Only guide users to the view tab, even if the tab is currently hidden.
        internal static List<Item> ViewTabs(Trip trip, List<Item> items)
        {
            if (!IsLive(trip) || trip.turn.steps[trip.Index].verify != "selected")
                return items;
            return items.FindAll(item => item.tab);
        }

        // A fixed schematic stays inside the coach. Never use its coordinates on the desktop.
        internal static FrameworkElement Map(int index)
        {
            var map = new Canvas { Width = 326, Height = 140, Background = C("#182E34") };
            void Put(UIElement item, double x, double y)
            {
                Canvas.SetLeft(item, x);
                Canvas.SetTop(item, y);
                map.Children.Add(item);
            }
            void Area(double x, double y, double w, double h, string color)
            {
                Put(new Border { Width = w, Height = h, Background = C(color) }, x, y);
            }
            void Text(string label, double x, double y, string color = "#D4E7E4") => Put(T(label, 12, color), x, y);
            Area(0, 0, 32, 140, "#314B50");
            Area(32, 0, 98, 140, "#233D42");
            Area(130, 99, 196, 41, "#213B40");
            string[] icons = { "\uE8C8", "\uE721", "\uE8AD", "\uE768", "\uE74C" };
            for (int i = 0; i < icons.Length; i++)
                Put(new TextBlock { Text = icons[i], FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16, Foreground = C(white) }, 8, 7 + 26 * i);
            Put(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 18,92 L 23,92 23,98 18,98 Z M 16,91 L 18,93 M 23,93 L 25,91 M 16,98 L 18,96 M 23,96 L 25,98"),
                Stroke = C(white), Fill = C("#314B50"), StrokeThickness = 1.1 }, 0, 0);
            Text(index < 2 ? Targets[index] : "运行和调试", 42, 9);
            Text(index == 0 ? "⌄ demo" : index == 1 ? "搜索文件" : "›  变量", 42, 37);
            if (index >= 2)
                Text("›  断点", 42, 107);
            Text("main.py", 169, 9, "#89DFC6");
            Text("2      …", 160, 37);
            Text("3      print(msg)", 160, 62);
            if (index > 3)
                Text("●", 139, 62, "#FF7766");
            Text("调试控制台", 151, 110);
            Text("终端", 247, 110);
            var boxes = new[] { new Rect(3, 2, 26, 24), new Rect(3, 28, 26, 24), new Rect(3, 80, 26, 24), new Rect(134, 59, 22, 24), new Rect(36, 104, 84, 25), new Rect(143, 106, 80, 25) };
            var r = boxes[index];
            Put(new Border { Width = r.Width, Height = r.Height, BorderThickness = new Thickness(2.5), BorderBrush = C("#FFA346"), CornerRadius = new CornerRadius(4) }, r.X, r.Y);
            return Gap(Stack(T("默认布局示意   /   " + Targets[index], 12, accent, true, 5), new Viewbox { Child = map, Stretch = Stretch.Uniform, MaxHeight = 140 }), 0, 0, 0, 10);
        }
    }
}
