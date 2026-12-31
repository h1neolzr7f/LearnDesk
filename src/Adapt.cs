using System;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Drawing;
using Point = System.Drawing.Point;
using static Study.UI;
using static Study.Engine;
namespace Study
{
    internal static class Adapt
    {
        static readonly Regex keys = new Regex(@"(?:\s+|[（(])(?:(?:Ctrl|Shift|Alt|Win)\s*\+\s*)+(?:[a-z0-9]|F[1-9][0-2]?|Tab|Enter|Space)[)）]?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(120));
        internal static string Label(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > 160)
                return "";
            var v = keys.Replace(text.Trim(), "");
            v = Regex.Replace(v, @"[（(]&[a-zA-Z][)）]$", "").Replace("&&", "\u0001");
            v = Regex.Replace(v, @"(?<!\w)&(?=\w)", "").Replace("\u0001", "&");
            return Regex.Replace(v.TrimEnd('.', '…', ' '), @"\s+", " ").Trim().ToLowerInvariant();
        }
        internal static List<Item> Named(List<Item> list, string names)
        {
            var terms = (names ?? "").Split('|').Select(Label).Where(s => s.Length > 0).ToList();
            return list.Where(x => x.Native && terms.Contains(Label(x.name))).ToList();
        }
        internal static Item Unique(List<Item> list, string names, bool skipTabs = false)
        {
            if (list == null || list is ScanItems si && si.incomplete)
                return null;
            var a = Named(list, names).Where(x => !x.textOnly && (!skipTabs || !x.tab)).ToList();
            return a.Count == 1 && a[0].enabled ? a[0] : null;
        }
        internal static Item Pinned(List<Item> list, Item pin)
        {
            if (list == null || pin == null || list is ScanItems si && si.incomplete)
                return null;
            var a = list.Where(x => x.Native && x.name == pin.name && x.role == pin.role && pin.SameControl(x)).ToList();
            return a.Count == 1 && a[0].enabled ? a[0] : null;
        }
        internal static bool Changed(Hint h, List<Item> before, List<Item> after)
        {
            if (before == null || after == null || before is ScanItems b && b.incomplete || after is ScanItems a && a.incomplete)
                return false;
            var was = Named(before, h.evidence);
            var now = Named(after, h.evidence);
            if (now.Count != 1)
                return false;
            if (h.verify == "visible")
                return was.Count == 0;
            if (was.Count != 1 || was[0].name != now[0].name)
                return false;
            return new Hint { evidence = now[0].name, verify = h.verify }.Done(was, now);
        }
        internal static List<Hint> Numbered(string raw)
        {
            if (raw.Contains("~~~") || raw.Contains("\x60\x60\x60") || raw.StartsWith("{") || raw.StartsWith("["))
                return null;
            var list = new List<Hint>();
            foreach (string line in raw.Replace("\r", "").Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                var m = Regex.Match(line, @"^\s*(?:第\s*)?([1-9]|10)(?:\s*步[：:]?|[.、)）])\s*(.+)$");
                if (m.Success && int.Parse(m.Groups[1].Value) == list.Count + 1 && m.Groups[2].Length < 1200)
                    list.Add(new Hint { step = m.Groups[2].Value.Trim(), verify = "manual", check = "请按说明核对，再手动确认。" });
                else if (list.Count > 0 && Regex.IsMatch(line, @"^\s*(完成标志|验证|预期)[：:]"))
                    list.Last().check = Regex.Replace(line, @"^\s*(完成标志|验证|预期)[：:]\s*", "");
                else
                    return null;
            }
            return list.Count >= 2 ? list : null;
        }
        internal static Point Anchor(Rectangle bounds, int w, int h, bool left)
        {
            int x = left ? bounds.Left + 12 : bounds.Right - w - 12;
            return new Point(Math.Max(bounds.Left, Math.Min(x, bounds.Right - w)), bounds.Top + Math.Min(16, Math.Max(0, bounds.Height - h)));
        }
    }
    internal partial class Companion
    {
        List<Item> samples;
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr order, int x, int y, int w, int height, uint flags);
        void DockScreen(IntPtr target)
        {
            if (ended || !IsWindow(target) || !trip.screen.Current)
            {
                Place();
                return;
            }
            var h = new WindowInteropHelper(this).Handle;
            if (h == IntPtr.Zero)
                return;
            var work = System.Windows.Forms.Screen.FromHandle(target).WorkingArea;
            void Reposition()
            {
                if (ended || !IsWindow(h))
                    return;
                var box = Box(h);
                var p = Adapt.Anchor(work, box.Width, box.Height, left);
                SetWindowPos(h, IntPtr.Zero, p.X, p.Y, 0, 0, 0x15);
            }
            Reposition();
            Dispatcher.InvokeAsync(() =>
            {
                if (ended)
                    return;
                var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this);
                Width = Math.Max(190, Math.Min(372, work.Width / dpi.DpiScaleX - 20));
                MaxHeight = Math.Max(160, work.Height / dpi.DpiScaleY - 30);
                if (Content is Border b && b.Child is ScrollViewer s)
                    s.MaxHeight = MaxHeight - 4;
                UpdateLayout();
                Reposition();
            });
        }
        void ChoosePin()
        {
            if (!trip.IsAi || trip.Done || paused)
                return;
            var snapshot = samples;
            if (!trip.screen.Current)
            {
                Status("还没有完整的控件清单，请回到原窗口稍候。也可以根据文字提示确认。", true);
                return;
            }
            if (snapshot == null || snapshot is ScanItems si && si.incomplete)
                snapshot = new List<Item>();
            paused = true;
            trip.Suspend();
            HideFrame();
            scanning = null;
            DropPreview();
            var search = Input();
            var list = Stack();
            var viewer = Scroll(list);
            viewer.MaxHeight = Math.Max(100, MaxHeight - 330);
            void Resume(Item pin)
            {
                trip.pin = pin;
                paused = false;
                trip.Suspend();
                UpdateStep();
                if (trip.screen.Current)
                    FocusTarget(trip.screen.H);
            }
            void Draw()
            {
                list.Children.Clear();
                foreach (var x in Lookup.Order(snapshot, search.Text).Where(x => x.Native && x.enabled && !x.textOnly).Take(50))
                {
                    var b = B(Cut(x.name, 20), () => Resume(x));
                    b.Content = Stack(T(Cut(x.name, 30), 14, ink, true), T(x.role + "  ·  " + x.box.X + ", " + x.box.Y, 12, muted));
                    b.HorizontalContentAlignment = HorizontalAlignment.Left;
                    list.Children.Add(b);
                }
                if (list.Children.Count == 0)
                    list.Children.Add(T("没有匹配，试试更短的名字。", 13, muted));
            }
            search.TextChanged += (o, e) => Draw();
            Draw();
            Content = Scroll(Panel(Stack(T("这一步指哪里？", 18, ink, true, 6), T(office != null ? "从刚才窗口选择。完成后按 Ctrl+S。" : "从刚才的窗口中选。只在本步有效，返回后重新核对位置，完成需手动确认。", 13, muted, false, 10),
            Row(B("本机截图找位置", PickPicture)), search, Gap(viewer, 0, 10, 0, 12), Row(B("返回", () => Resume(trip.pin)), B("清除校准", () => Resume(null)))), white, 15, 0));
            search.Focus();
        }
    }
}
