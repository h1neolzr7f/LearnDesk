using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using static Study.Engine;
using static Study.UI;

namespace Study
{
    internal sealed class IconGuide
    {
        internal string Name = "", Explanation = "", Source = "无法识别", Detail = "", AppName = "";
        internal IntPtr Window;
        internal int Process;
        internal bool CanInspect, Estimated;
        internal IconTemplate Preview;
        internal byte[] LocalCrop;
        internal bool Usable => Name.Length > 0;
        internal bool Current => Window != IntPtr.Zero && IsWindow(Window) && Pid(Window) == Process;
        internal string Short => (Usable ? Name + "  ·  " : "") + Source + "\n" + Explanation;
        internal string Long => Short + (Detail.Length == 0 ? "" : "\n\n" + Detail);
        static readonly Dictionary<string, string> entries = new Dictionary<string, string>();
        static readonly Dictionary<string, string> appNames = new Dictionary<string, string>();

        static IconGuide()
        {
            void Group(string apps, string title, params string[] lines)
            {
                foreach (var app in apps.Split('|'))
                {
                    appNames[app] = title;
                    foreach (var line in lines)
                    {
                        var pair = line.Split('=');
                        foreach (var key in pair[0].Split('|'))
                            entries[app + "/" + Adapt.Label(key)] = pair[1];
                    }
                }
            }
            Group("code|code - insiders", "VS Code",
                "搜索|Search=在整个工作区查找代码。侧栏会按文件显示结果，点一行可以跳到源码。",
                "资源管理器|Explorer=查看项目目录和打开的文件。展开文件夹可以找到入口和配置文件。",
                "源代码管理|Source Control=查看修改、暂存和提交。先点文件名比较改动，再决定是否提交。",
                "扩展|Extensions=为编辑器添加语言和调试支持。安装前先核对发布者和权限。",
                "运行和调试|Run and Debug=进入调试视图，检查断点、变量和调用堆栈。",
                "命令面板|Command Palette=按命令名搜索功能。忘记某个工具在哪里时，可以直接搜它的名字。",
                "管理|Manage=在这里找设置、键盘快捷方式和主题。",
                "终端|Terminal=在项目中输入命令。先核对工作目录，特别是同时打开多个项目时。",
                "输出|Output=切换日志来源，查看构建工具或扩展的输出。");
            Group("chrome|msedge|firefox", "浏览器",
                "后退|返回|Back=回到当前标签页的上一个页面。未保存的表单内容可能丢失。",
                "前进|Forward=重新打开刚才后退前的页面。",
                "重新加载|Reload|刷新|Refresh=重新请求本页。如果正在填写表单，先保留未提交的内容。",
                "历史记录|History=找回浏览过的页面，也可以按时间查找最近关闭的标签。",
                "书签|收藏夹|Favorites|Bookmarks=把常用页面保存到浏览器，方便下次打开。",
                "下载|Downloads=查看下载任务和文件所在位置。",
                "扩展|扩展程序|Extensions=查看浏览器附加工具，管理它们可以访问的网站。",
                "标签页搜索|Search tabs=按页面标题查找已打开的标签页。",
                "开发者工具|Developer Tools=查看页面结构、脚本错误和网络请求。");
            Group("excel|et|wps|winword|powerpnt|wpp", "办公软件",
                "开始|Home=这里集中放着字体、段落和常用编辑工具。",
                "插入|Insert=向当前文档加入表格、图片或图表。",
                "筛选|Filter=只显示符合条件的行。取消筛选可以重新看到其他数据。",
                "冻结窗格|Freeze Panes=滚动时保留标题行或关键列，方便对照长表格。",
                "格式刷|Format Painter=把选中内容的格式应用到另一处，保留原文字。",
                "合并后居中|Merge & Center=把多个单元格合为一个。操作前先确认其他单元格没有要保留的值。",
                "审阅|Review=查看批注、修订或校对功能。",
                "幻灯片放映|Slide Show=从当前页或第一页预览演示效果。");
            Group("blender", "Blender",
                "移动|Move=沿指定轴调整对象或选中元素的位置。",
                "缩放|Scale=调整选中对象的大小。留意当前轴向和中心点。",
                "旋转|Rotate=围绕当前中心旋转选中对象。",
                "编辑模式|Edit Mode=编辑对象内部的顶点、边或面。与移动整个对象的物体模式不同。",
                "倒角|Bevel=把尖锐的边缘改成斜面或圆角。先核对当前模式和选择的边。",
                "修改器|Modifiers=在保留原始几何体的同时预览变形、细分等处理。");
            Group("unity", "Unity",
                "层级|Hierarchy=按父子层级查看场景中的对象。",
                "检查器|Inspector=查看选中对象的组件和属性。",
                "场景|Scene=编辑关卡布局和物体位置。",
                "游戏|Game=预览摄像机输出的游戏画面。",
                "控制台|Console=按错误、警告和普通日志查看运行消息。");
            Group("photoshop", "Photoshop",
                "移动工具|Move Tool=移动选中的图层或选区，先核对图层面板。",
                "图层|Layers=调整图像元素的叠放顺序、可见性和透明度。",
                "画笔工具|Brush Tool=用前景色绘制。先确认选中的是图层还是蒙版。",
                "裁剪工具|Crop Tool=调整画布的保留范围，确认前可以拖动边框。");
        }

        internal static IconGuide Describe(string app, string name, string role, string help, bool tab)
        {
            var card = new IconGuide { Name = Cut(name, 90), AppName = app ?? "" };
            string program = card.AppName.ToLowerInvariant();
            string key = Adapt.Label(card.Name);
            string more = "";
            if (key.Length == 0)
            {
                card.Name = "";
                card.Explanation = "没有读到图标名称。可在「自由探索」开启自绘识别。";
                return card;
            }
            if (entries.TryGetValue(program + "/" + key, out var local))
            {
                card.Source = "已确认名称 · " + appNames[program];
                card.Explanation = local;
                if (program.StartsWith("code") && (key == "run and debug" || key == "运行和调试"))
                    card.Explanation = tab ? "打开调试侧栏，查看变量、调用堆栈和断点。打开视图不会启动程序。" : "这个入口可能会启动调试。只想查看面板时，请找活动栏上带小虫的播放图标。";
            }
            else if (Explore.Known(name))
            {
                card.Source = "已确认名称 · 常见用途";
                card.Explanation = Explore.Explain(name, "");
            }
            else if (!string.IsNullOrWhiteSpace(help) && help.Trim() != card.Name)
            {
                card.Source = "软件自带说明";
                card.Explanation = Cut(help, 140);
            }
            else
            {
                card.Source = "仅确认名称";
                card.Explanation = string.IsNullOrEmpty(role) ? "没有更多说明。建议先查软件帮助。" :
                    "这是一个" + Cut(role, 20) + "。具体功能还不确定，请先查看说明。";
            }
            if (!string.IsNullOrWhiteSpace(help) && !card.Explanation.Contains(help.Trim()) && help.Trim() != card.Name)
                more = "软件提示　" + Cut(help, 90) + "\n";
            card.Detail = more + (tab ? "选项卡用于切换视图，注意旁边面板的变化。" :
                "想知道下一步？在绿色控制条上点「带我操作」。");
            return card;
        }

        internal static IconGuide Probe(Point point, int pid)
        {
            var p = new System.Drawing.Point((int)point.X, (int)point.Y);
            var window = GetAncestor(WindowFromPoint(p), 2);
            var empty = Describe("", "", "", "", false);
            if (window == IntPtr.Zero || Pid(window) != pid)
                return empty;
            try
            {
                var control = AutomationElement.FromPoint(point);
                bool surface = false;
                for (int level = 0; level < 5 && control != null; level++)
                {
                    var info = control.Current;
                    var type = info.ControlType;
                    if (info.IsPassword || type == ControlType.Edit || type == ControlType.Document || type == ControlType.DataItem)
                    {
                        empty.Source = "已跳过";
                        empty.Explanation = "输入区、文档和数据项不做图标识别。";
                        return empty;
                    }
                    if (level == 0)
                        surface = type == ControlType.Pane || type == ControlType.Custom || type == ControlType.Image ||
                            type == ControlType.Button || type == ControlType.Window || type == ControlType.ToolBar ||
                            type == ControlType.MenuItem || type == ControlType.Group || type == ControlType.TabItem;
                    if (type == ControlType.Window)
                        break;
                    var label = (info.Name ?? "").Trim();
                    var box = info.BoundingRectangle;
                    bool compact = !box.IsEmpty && box.Width <= 230 && box.Height <= 110 && box.Contains(point);
                    bool custom = compact && (type == ControlType.Custom || type == ControlType.Image || type == ControlType.Pane);
                    if (label.Length == 0 && (custom || type == ControlType.Button || type == ControlType.TabItem || type == ControlType.MenuItem) &&
                        !string.IsNullOrWhiteSpace(info.HelpText) && info.HelpText.Length < 150)
                    {
                        if (window != GetAncestor(WindowFromPoint(p), 2) || Pid(window) != pid)
                            return empty;
                        return new IconGuide { Source = "软件自带说明", Explanation = Cut(info.HelpText, 145), Window = window, Process = pid };
                    }
                    if (label.Length > 0 && label.Length <= 90 && (custom ||
                        (type != ControlType.Pane && type != ControlType.Group && type != ControlType.Text &&
                         type != ControlType.Custom && type != ControlType.ToolBar && (type != ControlType.Image || compact))))
                    {
                        if (window != GetAncestor(WindowFromPoint(p), 2) || Pid(window) != pid)
                            return empty;
                        string help = info.HelpText ?? "";
                        if (string.IsNullOrWhiteSpace(help))
                            help = info.AcceleratorKey ?? "";
                        var card = Describe(App(window), label, info.LocalizedControlType, help, type == ControlType.TabItem);
                        card.Window = window;
                        card.Process = pid;
                        return card;
                    }
                    control = TreeWalker.ControlViewWalker.GetParent(control);
                }
                empty.CanInspect = surface;
            }
            catch { }
            return empty;
        }
    }

    internal partial class Main
    {
        internal void Teach(IconGuide icon)
        {
            if (icon == null || !icon.Usable || closing)
                return;
            string key = Adapt.Label(icon.Name);
            string id = null;
            if (icon.AppName.Equals("Code", StringComparison.OrdinalIgnoreCase) ||
                icon.AppName.Equals("Code - Insiders", StringComparison.OrdinalIgnoreCase))
            {
                if (new[] { "explorer", "资源管理器", "run and debug", "运行和调试", "debug console", "调试控制台" }.Contains(key))
                    id = "orient-live";
                if (key == "search" || key == "搜索")
                    id = "search";
                if (key == "extensions" || key == "扩展")
                    id = "plugins";
                if (key == "terminal" || key == "终端")
                    id = "terminal";
                if (key == "breakpoints" || key == "断点")
                    id = "debug";
            }
            var route = icon.Estimated ? null : Track.Built.FirstOrDefault(t => t.id == id) ?? Track.Match(key);
            if (route != null && route.Accept(icon.AppName))
            {
                ShowTrack(route);
                return;
            }
            if (draft.Length > 0 || doc.Length > 0 || topic.messages.Count > 0)
            {
                if (!Confirm("开始新提问会清空当前草稿和附带材料。继续吗？"))
                    return;
            }
            Fresh();
            draft = "在 " + icon.AppName + " 里看到「" + icon.Name + "」。先解释它的用途，再带我一步一步找到它。说明每一步点哪里、会看到什么。";
            if (icon.Estimated)
                draft = "图标名称来自本机推测，请先帮我核对，无法确定时请说明。\n" + draft;
            showCoach = true;
            Go(0);
            Say("已准备好问题。可以选择窗口补充信息，确认后再发送。");
        }
    }
}
