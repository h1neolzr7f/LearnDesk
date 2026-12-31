using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using Forms = System.Windows.Forms;
using static Study.Engine;

namespace Study
{
    // One stationary hover. State and pixel buffers live only for this request.
    internal sealed class DrawnIcon
    {
        readonly IntPtr window;
        readonly int pid;
        readonly Point cursor;
        readonly string app;
        readonly CancellationToken cancel;
        readonly Rectangle bounds;
        readonly Rectangle area;

        internal DrawnIcon(IntPtr window, int pid, Point cursor, CancellationToken cancel)
        {
            this.window = window;
            this.pid = pid;
            this.cursor = cursor;
            this.cancel = cancel;
            app = App(window);
            bounds = Box(window);
            var inner = Rectangle.Inflate(bounds, -8, -8);
            var visible = Rectangle.Intersect(inner.Contains(cursor) ? inner : bounds, Forms.Screen.FromPoint(cursor).Bounds);
            area = Rectangle.Intersect(visible, new Rectangle(cursor.X - 208, cursor.Y - 112, 512, 224));
        }

        bool Current()
        {
            return !cancel.IsCancellationRequested && Forms.Cursor.Position == cursor &&
                GetAncestor(WindowFromPoint(cursor), 2) == window && Pid(window) == pid && Box(window) == bounds;
        }

        bool Visible()
        {
            if (!Current() || GetForegroundWindow() != window || area.Width < 16 || area.Height < 16 ||
                Forms.Control.MouseButtons != Forms.MouseButtons.None)
                return false;
            // Decline an occluded region. This is a best effort, not a privacy mask.
            for (int y = 0; y <= 4; y++)
                for (int x = 0; x <= 6; x++)
                {
                    var pt = new Point(area.Left + x * (area.Width - 1) / 6, area.Top + y * (area.Height - 1) / 4);
                    if (GetAncestor(WindowFromPoint(pt), 2) != window)
                        return false;
                }
            return true;
        }

        internal static bool Near(Rectangle box, Point p)
        {
            if (box.Width < 14 || box.Height < 10 || box.Width > 640 || box.Height > 190 || box.Contains(p))
                return false;
            return Rectangle.Inflate(box, 54, 68).Contains(p);
        }

        delegate bool Visit(IntPtr h, IntPtr arg);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit, IntPtr arg);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder name, int count);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder name, int count);

        // Only read a nearby tooltip in the same process, never a neighboring window's title.
        string Popup()
        {
            IntPtr popup = IntPtr.Zero;
            EnumWindows((h, unused) =>
            {
                if (h == window || !IsWindowVisible(h) || Pid(h) != pid || !Near(Box(h), cursor))
                    return true;
                var cls = new StringBuilder(160);
                GetClassName(h, cls, cls.Capacity);
                if (cls.ToString().IndexOf("tooltip", StringComparison.OrdinalIgnoreCase) < 0 &&
                    !cls.ToString().StartsWith("HwndWrapper[", StringComparison.Ordinal))
                    return true;
                popup = h;
                return false;
            }, IntPtr.Zero);
            if (popup == IntPtr.Zero || !Current() || Pid(popup) != pid)
                return "";
            try
            {
                var element = AutomationElement.FromHandle(popup);
                var info = element.Current;
                if (info.IsPassword || info.IsOffscreen)
                    return "";
                var cls = new StringBuilder(160);
                GetClassName(popup, cls, cls.Capacity);
                if (info.ControlType != ControlType.ToolTip && cls.ToString().IndexOf("tooltip", StringComparison.OrdinalIgnoreCase) < 0)
                    return "";
                string text = info.Name;
                if (string.IsNullOrWhiteSpace(text))
                {
                    var title = new StringBuilder(256);
                    GetWindowText(popup, title, title.Capacity);
                    text = title.ToString();
                }
                if (string.IsNullOrWhiteSpace(text))
                {
                    var child = TreeWalker.ControlViewWalker.GetFirstChild(element);
                    if (child != null && child.Current.ControlType == ControlType.Text && !child.Current.IsPassword)
                        text = child.Current.Name;
                }
                if (Pid(popup) == pid && IsWindowVisible(popup) && Near(Box(popup), cursor))
                    return text;
            }
            catch (Exception) { }
            return "";
        }

        internal static IconGuide Hint(string program, string text, string source, bool estimate)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            var lines = text.Trim().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var title = lines[0].Trim();
            if (title.Length > 90 || !title.Any(char.IsLetter) || (estimate && title.Length < 2 && title[0] < 128))
                return null;
            var guide = IconGuide.Describe(program, title, "", string.Join(" ", lines.Skip(1)), false);
            if (!guide.Usable)
                return null;
            if (guide.Source == "仅确认名称")
                guide.Explanation = "可在软件帮助中查找这个名称，或点「带我操作」准备问题。";
            guide.Source = source;
            guide.Estimated = estimate;
            if (estimate)
                guide.Detail = "名称是推测。先对照原软件提示核实，再决定是否操作。";
            return guide;
        }

        // Require a newly appeared, mostly solid rectangle next to the pointer.
        // Do not pass stationary editor text or a changing whole canvas to OCR.
        internal static Rectangle ChangedBox(int[] first, int[] next, int width, Point p)
        {
            int height = first.Length / width;
            var rows = new int[height];
            var cols = new int[width];
            int changed = 0;
            for (int i = 0; i < first.Length; i++)
            {
                int a = first[i], b = next[i];
                if (Math.Abs((a & 255) - (b & 255)) + Math.Abs(((a >> 8) & 255) - ((b >> 8) & 255)) +
                    Math.Abs(((a >> 16) & 255) - ((b >> 16) & 255)) < 78)
                    continue;
                rows[i / width]++;
                cols[i % width]++;
                changed++;
            }
            int left = Array.FindIndex(cols, n => n >= 8), top = Array.FindIndex(rows, n => n >= 18);
            if (left < 0 || top < 0)
                return Rectangle.Empty;
            var r = Rectangle.FromLTRB(left, top, 1 + Array.FindLastIndex(cols, n => n >= 8), 1 + Array.FindLastIndex(rows, n => n >= 18));
            int size = r.Width * r.Height;
            if (r.Width < 30 || r.Height < 15 || r.Height > 110 || r.Width < r.Height || r.Width > 460 ||
                changed < size * .62 || changed > size * 1.12 || !Near(r, p) ||
                r.X == 0 || r.Y == 0 || r.Right >= width || r.Bottom >= height)
                return Rectangle.Empty;
            return r;
        }

        static async Task<string> ReadLabel(Bitmap image, Rectangle box)
        {
            // Antialiased popup edges can be a pixel wider than the underlying background.
            // Give the OCR engine a clean margin rather than including the canvas border.
            box.Inflate(-2, -2);
            using (var crop = image.Clone(box, image.PixelFormat))
            using (var large = new Bitmap(box.Width * 2 + 20, box.Height * 2 + 20))
            {
                using (var g = Graphics.FromImage(large))
                {
                    g.Clear(crop.GetPixel(1, 1));
                    g.DrawImage(crop, 10, 10, box.Width * 2, box.Height * 2);
                }
                var lines = await Shot.Text(large, new Rectangle(0, 0, large.Width, large.Height));
                // Shot.Text also emits individual words. Use the enclosing top line.
                var first = lines.OrderBy(a => a.box.Y).FirstOrDefault();
                if (first == null)
                    return "";
                return lines.Where(a => a.box.IntersectsWith(first.box)).OrderByDescending(a => a.box.Width).First().name;
            }
        }

        IconGuide Bind(IconGuide card)
        {
            if (card != null)
            {
                card.Window = window;
                card.Process = pid;
                card.CanInspect = true;
            }
            return card;
        }

        internal Task<IconGuide> Read(bool pixels, IconTemplate[] memory) => Inspect(pixels, memory, false);

        internal async Task<IconGuide> Inspect(bool pixels, IconTemplate[] memory, bool offerVision)
        {
            var pt = new System.Windows.Point(cursor.X, cursor.Y);
            var card = IconGuide.Probe(pt, pid);
            if (!card.CanInspect || !Current())
                return card;
            var local = new Point(cursor.X - area.X, cursor.Y - area.Y);
            int[] first = null;
            IconGuide shape = null;
            bool front = GetForegroundWindow() == window;
            if (pixels && Visible())
            {
                try
                {
                    using (var scene = Shot.Grab(area))
                    {
                        first = Symbols.Pixels(scene);
                        var name = Symbols.Match(scene, local, app, memory, out bool learned);
                        shape = Hint(app, name, learned ? "图标记忆 · 推测" : "图形推测", true);
                    }
                }
                catch (Exception) { first = null; }
            }
            // Wait for the application's own tooltip. Do not cover it with our floating tip.
            for (int pass = 0; pass < 2; pass++)
            {
                await Task.Delay(pass == 0 ? 480 : 530, cancel);
                if (!Current())
                    return card;
                var fresh = IconGuide.Probe(pt, pid);
                if (!fresh.CanInspect)
                    return fresh;
                var native = Hint(app, Popup(), "软件悬停提示", false);
                if (native != null && Current())
                    return Bind(native);
                if (first == null || !Visible())
                    continue;
                try
                {
                    using (var scene = Shot.Grab(area))
                    {
                        var box = ChangedBox(first, Symbols.Pixels(scene), area.Width, local);
                        if (box.IsEmpty)
                            continue;
                        var label = Hint(app, await ReadLabel(scene, box), "提示框文字 · OCR 推测", true);
                        if (label != null && Visible())
                            return Bind(label);
                    }
                }
                catch (Exception) { /* OCR may not be installed. Keep the local shape candidate. */ }
            }
            if (first != null && Visible())
            {
                try
                {
                    using (var check = Shot.Grab(area))
                    {
                        var still = Symbols.Match(check, local, app, memory, out bool learned);
                        if (!Visible() || still != shape?.Name)
                            return card;
                        var result = shape ?? card;
                        if (offerVision && shape == null)
                        {
                            int radius = Math.Min(32, Math.Min(Math.Min(local.X, check.Width - local.X), Math.Min(local.Y, check.Height - local.Y)));
                            if (radius >= 16)
                                using (var patch = check.Clone(new Rectangle(local.X - radius, local.Y - radius, radius * 2, radius * 2), check.PixelFormat))
                                    result.LocalCrop = Shot.Encode(patch);
                        }
                        var crop = new Rectangle(local.X - 16, local.Y - 16, 32, 32);
                        if (app != "应用" && new Rectangle(Point.Empty, check.Size).Contains(crop))
                        {
                            using (var sample = check.Clone(crop, check.PixelFormat))
                            {
                                var preview = IconTemplate.Learn(sample, app, "预览");
                                // Only offer to teach a sample that can be recognized again.
                                if (preview != null && Symbols.Match(check, local, app, new[] { preview }, out bool own) != null && own)
                                    result.Preview = preview;
                            }
                        }
                        if (shape != null)
                            return Bind(result);
                    }
                }
                catch (Exception) { first = null; }
            }
            card.Explanation = !pixels ? "可在绿色浮条开启「自绘识别」，再把鼠标停在图标中央。" :
                !front ? "请先切回要学习的软件，再将鼠标放到图标中央。" :
                first == null ? "局部画面不可用。请移开遮挡窗口，再试一次。" :
                card.Preview != null ? "没有可靠匹配。知道它的名字？点绿色浮条上的「标注图标」。" :
                "没有可靠匹配。请对准图标中央，或在「认识软件」中选「看不清图标？」。";
            return card;
        }
    }
}
