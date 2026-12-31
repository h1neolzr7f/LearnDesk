using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using static Study.UI;
using R = System.Drawing.Rectangle;

namespace Study
{
    internal sealed class Zone
    {
        internal string Name, About;
        internal R Box;
        internal bool Inferred;
        internal readonly List<Item> Tools = new List<Item>();

        internal static Zone Structure(ControlType type, R bounds)
        {
            string title, text;
            if (type == ControlType.MenuBar) { title = "菜单栏"; text = "按类别浏览命令。要找文件操作、视图或设置时，先从这里开始。"; }
            else if (type == ControlType.ToolBar) { title = "工具栏"; text = "常用命令集中在这里。把鼠标停在不熟悉的图标上，看看它的用途。"; }
            else if (type == ControlType.StatusBar) { title = "状态栏"; text = "留意当前位置、模式和状态。操作之后可以回来查看变化。"; }
            else if (type == ControlType.Tree) { title = "树形导航"; text = "小三角用来展开层级。选中具体项目后，观察主区域的变化。"; }
            else if (type == ControlType.Document) { title = "文档区域"; text = "这里显示主要内容。网页或编辑器可能在内部绘制自己的工具。"; }
            else if (type == ControlType.Tab) { title = "标签组"; text = "点击不同标签可以切换页面或工具视图。高亮的标签通常是当前页。"; }
            else if (type == ControlType.DataGrid) { title = "表格区域"; text = "按行列查看数据。列标题常用于筛选或排序。"; }
            else return null;
            return new Zone { Name = title, About = text, Box = bounds };
        }

        static int Band(R area, R box)
        {
            double x = (box.Left + box.Width / 2d - area.X) / area.Width;
            double y = (box.Top + box.Height / 2d - area.Y) / area.Height;
            if (y < .15 && (x > .08 || y < .07)) return 0;
            if (y > .88) return 5;
            if (x < .095) return 1;
            if (x < .32) return 2;
            return x > .78 ? 4 : 3;
        }

        static double Size(R b) => (double)b.Width * b.Height;

        // Structural roles are supplied by UI Automation. Coordinate clusters are estimates.
        internal static List<Zone> Build(Shot shot)
        {
            var area = shot.Area;
            var result = new List<Zone>();
            if (area.Width <= 0 || area.Height <= 0) return result;
            var candidates = (shot.Items as ScanItems)?.regions ?? new List<Zone>();
            foreach (var zone in candidates.OrderBy(z => z.Name == "文档区域" ? 1 : 0).ThenByDescending(z => Size(z.Box)))
            {
                var box = R.Intersect(area, zone.Box);
                if (box.Width < 22 || box.Height < 15 || Size(box) > .92 * Size(area)) continue;
                if (result.Any(z => Size(R.Intersect(z.Box, box)) > .72 * Math.Min(Size(box), Size(z.Box)))) continue;
                result.Add(new Zone { Box = box, Name = zone.Name, About = zone.About });
                if (result.Count == 7) break;
            }
            var rest = new List<Item>();
            foreach (var item in shot.Items.Where(a => !a.textOnly && a.box.Width > 1 && a.box.Height > 1))
            {
                var box = R.Intersect(area, item.box);
                if (box.IsEmpty || Size(box) < 1 || Size(box) > .4 * Size(area)) continue;
                var owner = result.FirstOrDefault(z => z.Box.Contains(box.Left + box.Width / 2, box.Top + box.Height / 2));
                if (owner != null) owner.Tools.Add(item);
                else rest.Add(item);
            }
            string[] names = { "顶部命令区", "左侧图标栏", "左侧面板", "中间工作区", "右侧面板", "底部区域" };
            string[] tips = { "先看这里有没有菜单、标签页和常用命令。", "竖排图标通常用来切换工具和视图。",
                "这里可能有文件列表、导航树或当前工具的选项。", "先看看当前选中对象和可用操作。", "这里常见属性、详情或辅助工具。", "检查状态、输出和面板切换入口。" };
            foreach (var group in rest.GroupBy(i => Band(area, i.box)).OrderByDescending(g => g.Count()))
            {
                if (result.Count >= 8) break;
                var box = R.Intersect(area, group.Select(t => t.box).Aggregate(R.Union));
                if (box.Width < 3 || box.Height < 3) continue;
                var z = new Zone { Name = names[group.Key], Box = box, Inferred = true, About = tips[group.Key] };
                z.Tools.AddRange(group);
                result.Add(z);
            }
            foreach (var zone in result)
            {
                var labels = zone.Tools.Where(t => t.tab).Select(t => Adapt.Label(t.name)).ToList();
                if (labels.Any(k => k == "run and debug" || k == "运行和调试") && labels.Any(k => k == "search" || k == "搜索"))
                {
                    zone.Name = "活动栏";
                    zone.About = "切换资源管理器、搜索和调试视图。先认放大镜，再找带小虫的播放图标。";
                }
                else if (labels.Any(k => k == "debug console" || k == "调试控制台"))
                {
                    zone.Name = "调试与输出";
                    zone.About = "这里可以切换调试控制台、输出和终端。它们显示的信息来源不同。";
                }
            }
            foreach (var repeated in result.GroupBy(z => z.Name).Where(g => g.Count() > 1).ToList())
                foreach (var z in repeated)
                {
                    var locations = new[] { "顶部", "左侧", "左侧", "中间", "右侧", "底部" };
                    z.Name = locations[Band(area, z.Box)] + repeated.Key;
                }
            return result.OrderBy(z => (z.Box.Top - area.Top) / 34).ThenBy(z => z.Box.Left).ToList();
        }
    }

    internal partial class Main
    {
        int activeZone;
        FrameworkElement Overview()
        {
            var s = shot;
            if (s == null) return Dashboard();
            var zones = Zone.Build(s);
            var head = Heading("认识软件　/　" + Cut(s.Program, 24), "按原窗口的相对位置绘制。选编号看用途，再点具体控件旁的「标出」。", B("换个窗口", () => ChooseTarget(true)));
            var actions = Row(zones.Count > 0 ? B("原窗口看分区", () => ShowZones(s, zones), true) : null,
                B("自由探索", () => FloatingExplorer.Start(this)),
                B("搜全部控件", () => { filter = ""; Go(1); }),
                B(s.Image == null ? "看不清图标？" : "图标记忆", () => VisualHelp(s)), B("结束导览", () => { ForgetShot(); Go(0); }));
            if (zones.Count == 0)
                return Stack(head, Panel(Stack(T("没有读到可定位的区域", 20, ink, true, 8),
                    T("这个窗口可能使用自绘画布。选择「看不清图标？」在本机取景，或先用自由探索读悬停提示。", 14, muted, false, 16), actions)));
            activeZone = Math.Min(activeZone, zones.Count - 1);
            void Select(int index) { activeZone = index; Go(7); }
            var current = zones[activeZone];
            var map = new Canvas { Width = 600, Height = 364, Background = C("#132F32"), ClipToBounds = true };
            double scale = Math.Min(568d / s.Area.Width, 332d / s.Area.Height);
            double dx = (600 - s.Area.Width * scale) / 2, dy = (364 - s.Area.Height * scale) / 2;
            void Place(FrameworkElement element, double x, double y)
            {
                Canvas.SetLeft(element, x); Canvas.SetTop(element, y); map.Children.Add(element);
            }
            var outline = Panel(null, "#1B3D40", 0, 5, false);
            outline.Width = s.Area.Width * scale; outline.Height = s.Area.Height * scale;
            Place(outline, dx, dy);
            if (s.Image != null)
                Place(new Image { Source = Picture(Shot.Encode(s.Image, 1000)), Width = outline.Width, Height = outline.Height, Opacity = .66 }, dx, dy);
            foreach (var item in s.Items.Take(360))
            {
                var r = R.Intersect(s.Area, item.box);
                if (r.Width < 4 || r.Height < 2 || r.Width > s.Area.Width * .65) continue;
                Place(new Border { Background = C("#426367"), Width = r.Width * scale, Height = r.Height * scale, CornerRadius = new CornerRadius(3), Opacity = .62 },
                    dx + (r.Left - s.Area.X) * scale, dy + (r.Top - s.Area.Y) * scale);
            }
            var seen = new List<Point>();
            var tabs = Row();
            for (int j = 0; j < zones.Count; j++)
            {
                int n = j;
                var z = zones[n];
                bool on = n == activeZone;
                double x = dx + (z.Box.Left - s.Area.X) * scale, y = dy + (z.Box.Top - s.Area.Y) * scale;
                var color = on ? "#FFB368" : "#8ADBC4";
                var frame = new Border { Width = Math.Max(6, z.Box.Width * scale), Height = Math.Max(6, z.Box.Height * scale),
                    BorderBrush = C(color), BorderThickness = new Thickness(on ? 3 : 1), CornerRadius = new CornerRadius(5), IsHitTestVisible = false };
                Place(frame, x, y);
                var badge = Gap(B((n + 1).ToString(), () => Select(n), false, null, color, dark), 0);
                badge.ToolTip = z.Name;
                badge.Width = badge.Height = 29; badge.Padding = new Thickness(0); badge.FontWeight = FontWeights.Bold;
                double px = Math.Min(570, Math.Max(1, x - 7)), py = Math.Min(334, Math.Max(1, y - 8));
                while (seen.Any(p => Math.Abs(p.X - px) < 30 && Math.Abs(p.Y - py) < 30))
                {
                    px += 31;
                    if (px > 570) { px = 1; py = (py + 32) % 334; }
                }
                seen.Add(new Point(px, py));
                Place(badge, px, py);
                tabs.Children.Add(B((n + 1) + "  " + z.Name, () => Select(n), on));
            }
            var left = Stack(Panel(new Viewbox { Child = map, Stretch = Stretch.Uniform }, "#132F32", 2, 14, false),
                Gap(tabs, 0, 14), T(s.Image == null ? "本机结构示意 · 未截屏" : "本机截图预览 · 未发送", 12, muted));
            var list = Stack();
            foreach (var item in current.Tools.OrderByDescending(t => Explore.Known(t.name)).Take(12))
            {
                var point = Gap(B("标出", () => PointAt(item)), 0);
                point.IsEnabled = item.enabled;
                string description = item.role == "OCR" ? "本机识别的文字，位置需核对" :
                    IconGuide.Describe(s.Program, item.name, item.role, "", item.tab).Explanation;
                list.Children.Add(Gap(Split(Stack(T(Cut(item.name, 26), 14, ink, true), T(Cut(description, 55), 12, muted)), point, 0, -1, 6), 0, 0, 0, 12));
            }
            var details = Scroll(list);
            details.MaxHeight = 244;
            var earlier = B("上一区", () => Select(activeZone - 1)); earlier.IsEnabled = activeZone > 0;
            var next = B(activeZone == zones.Count - 1 ? "回到第一区" : "下一区", () => Select((activeZone + 1) % zones.Count), true);
            var right = Panel(Stack(Badge((activeZone + 1) + " / " + zones.Count + "    " + (current.Inferred ? "推测位置" : "已确认区域类型")),
                Gap(T(current.Name, 21, ink, true, 6), 0, 10), T(current.About, 14, muted, false, 12),
                Row(earlier, next), Gap(T(current.Tools.Count == 0 ? "该区域未提供独立按钮，可用自由探索。" : "区域内的控件", 14, accent, true, 12), 0, 12), details), white, 16);
            right.VerticalAlignment = VerticalAlignment.Top;
            return Stack(head, Split(left, right, 0, 300, 18), Gap(actions, 0, 14));
        }

        async void VisualHelp(Shot s)
        {
            if (s != shot || !s.Current) { Say("原窗口已经失效，请重选。"); return; }
            if (s.Image != null) { IconTools(s); return; }
            if (!Dialogue("本次使用本机截图与 OCR", T("将截取选中窗口所在的可见区域，可能包含遮挡它的内容。请先隐藏隐私信息。图像只在本机处理，选择发送并确认前不会交给模型。"), "本次取景")) return;
            bool ready = false;
            await Work("正在切换到原窗口…", async ct =>
            {
                Engine.FocusTarget(s.H);
                await System.Threading.Tasks.Task.Delay(450, ct);
                ready = s.Current && Engine.GetForegroundWindow() == s.H;
            });
            if (ready && !closing && shot == s) ReadScreen(s.H, true, true);
            else Say("未能切回原窗口，请重新选择。");
        }
    }
}
