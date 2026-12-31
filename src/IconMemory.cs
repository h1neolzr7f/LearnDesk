using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static Study.UI;
using Bitmap = System.Drawing.Bitmap;
using R = System.Drawing.Rectangle;

namespace Study
{
    // Only user-selected templates are retained. A match is a suggestion, never an action.
    public sealed class IconTemplate
    {
        public string app = "", name = "", sample = "";
        internal bool Valid()
        {
            if (string.IsNullOrWhiteSpace(app) || string.IsNullOrWhiteSpace(name) || name.Length > 32 ||
                string.IsNullOrEmpty(sample) || sample.Length > 400) return false;
            try { return Convert.FromBase64String(sample).Length == 256; } catch (FormatException) { return false; }
        }

        static byte[] Luminance(Bitmap image)
        {
            var box = new R(0, 0, image.Width, image.Height);
            using (var rgb = image.Clone(box, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                var bits = rgb.LockBits(box, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try
                {
                    var row = new byte[image.Width * 4];
                    var gray = new byte[checked(image.Width * image.Height)];
                    for (int y = 0; y < image.Height; y++)
                    {
                        Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), row, 0, row.Length);
                        for (int x = 0; x < image.Width; x++)
                        {
                            int j = x * 4;
                            gray[y * image.Width + x] = (byte)((29 * row[j] + 150 * row[j + 1] + 77 * row[j + 2]) >> 8);
                        }
                    }
                    return gray;
                }
                finally { rgb.UnlockBits(bits); }
            }
        }

        internal static IconTemplate Learn(Bitmap image, string app, string name)
        {
            if (image.Width != 32 || image.Height != 32) return null;
            var gray = Luminance(image);
            var pixels = new byte[256];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = gray[i / 16 * 64 + i % 16 * 2];
            int mid = (int)pixels.Average(v => (int)v);
            if (pixels.Count(v => Math.Abs(v - mid) >= 16) < 10) return null;
            return new IconTemplate { app = app, name = name, sample = Convert.ToBase64String(pixels) };
        }

        internal R Find(Bitmap image, CancellationToken cancel)
        {
            if (!Valid()) return R.Empty;
            int w = image.Width, h = image.Height;
            var gray = Luminance(image);
            var target = Convert.FromBase64String(sample);
            int mean = (int)target.Average(b => (int)b);
            var order = Enumerable.Range(0, 256).OrderByDescending(i => Math.Abs(target[i] - mean)).ToArray();
            var offsets = order.Select(i => i / 16 * 2 * w + i % 16 * 2).ToArray();
            var values = order.Select(i => target[i]).ToArray();
            var best = R.Empty;
            int lowest = 1025;
            for (int y = 0; y <= h - 32; y++)
            {
                cancel.ThrowIfCancellationRequested();
                for (int x = 0; x <= w - 32; x++)
                {
                    int pos = y * w + x, diff = 0;
                    if (Math.Abs(gray[pos + offsets[0]] - values[0]) > 35) continue;
                    for (int i = 0; i < 256; i++)
                    {
                        diff += Math.Abs(gray[pos + offsets[i]] - values[i]);
                        if (diff > 1024 || (i == 15 && diff > 240)) { diff = int.MaxValue; break; }
                    }
                    if (diff > 1024) continue;
                    if (!best.IsEmpty && (Math.Abs(x - best.X) > 7 || Math.Abs(y - best.Y) > 7))
                        return R.Empty;
                    if (diff < lowest) { best = new R(x, y, 32, 32); lowest = diff; }
                }
            }
            return best;
        }
    }

    internal partial class Main
    {
        internal static R IconBox(int w, int h, double x, double y, double shownWidth, double shownHeight)
        {
            if (w < 32 || h < 32 || !(x >= 0 && y >= 0 && x < shownWidth && y < shownHeight)) return R.Empty;
            int l = (int)(x * w / shownWidth) - 16, t = (int)(y * h / shownHeight) - 16;
            return new R(Math.Min(w - 32, Math.Max(0, l)), Math.Min(h - 32, Math.Max(0, t)), 32, 32);
        }

        async void AskIcon(Shot s)
        {
            if (s != shot || s.Image == null || !data.api || !data.vision) return;
            var canvas = new Canvas { Width = 630, Height = 630d * s.Image.Height / s.Image.Width, Cursor = Cursors.Cross,
                Background = new ImageBrush(Picture(Shot.Encode(s.Image, 1900))) { Stretch = Stretch.Fill } };
            var preview = new Image { Width = 168, Height = 130, Stretch = Stretch.Uniform };
            var hint = T("点选一个图标。右侧预览是实际会发送的局部图片。", 14, muted);
            string photo = null;
            canvas.MouseLeftButtonUp += (o, e) =>
            {
                var pt = e.GetPosition(canvas);
                int x = (int)(pt.X * s.Image.Width / canvas.ActualWidth);
                int y = (int)(pt.Y * s.Image.Height / canvas.ActualHeight);
                var r = R.Intersect(new R(0, 0, s.Image.Width, s.Image.Height), new R(x - 72, y - 50, 144, 100));
                if (r.Width < 5 || r.Height < 5) return;
                using (var small = s.Image.Clone(r, s.Image.PixelFormat))
                {
                    var bytes = Shot.Encode(small);
                    photo = "data:image/png;base64," + Convert.ToBase64String(bytes);
                    preview.Source = Picture(bytes);
                }
                hint.Text = "请检查右侧图片是否含敏感内容。将仅发送这张局部图和下方问题，模型服务可能收费。";
            };
            var content = Stack(T(data.model + "   ·   " + data.address, 13, accent, true, 8),
                new ScrollViewer { Content = canvas, MaxHeight = 312, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto },
                Split(hint, preview, 0, 170), T(IconQuestion, 13, ink));
            if (!Dialogue("只问图标 · 点选并检查局部图片", content, "确认发送局部图", () =>
            {
                if (photo != null) return true;
                hint.Text = "请先点选图标，再核对右侧局部图。";
                return false;
            })) return;
            await SendIcon(photo);
        }

        const string IconQuestion = "请用简体中文解释图片中央图标的名称、用途和点击后的变化。仅凭视觉推测，不确定时请明确说明。不要执行任何操作。";
        internal bool OfferIconQuestion => !closing && !Busy && data.api && data.vision;

        internal async void PreviewIconQuestion(byte[] bytes)
        {
            if (!OfferIconQuestion || bytes == null || !StopGuide()) return;
            Front();
            var content = Stack(T(data.model + "   ·   " + data.address, 13, accent, true, 8),
                new Image { Source = Picture(bytes), Width = 180, Height = 180, Stretch = Stretch.Uniform },
                T("确认图标居中且没有敏感信息。只发送上方局部图和下方问题。模型服务可能收费。", 14, ink, true, 9),
                T(IconQuestion, 13, ink));
            if (!Dialogue("只问图标 · 核对悬停时的局部图", content, "确认发送局部图")) return;
            await SendIcon("data:image/png;base64," + Convert.ToBase64String(bytes));
        }

        async Task SendIcon(string photo)
        {
            string answer = null;
            await Work("正在请求局部图标说明…", async ct => { answer = await Engine.Api(data.address, data.model, keyCache, IconQuestion, ct, photo); });
            if (!closing && !string.IsNullOrWhiteSpace(answer))
                Dialogue("视觉推测 · 请在软件中核对", T(Cut(answer, 1500), 15, ink), "关闭");
        }

        void IconTools(Shot s)
        {
            if (s != shot || s.Image == null) return;
            var canvas = new Canvas { Width = 642, Height = 642d * s.Image.Height / s.Image.Width, Cursor = Cursors.Cross,
                Background = new ImageBrush(Picture(Shot.Encode(s.Image, 2400))) { Stretch = Stretch.Fill } };
            var viewer = new ScrollViewer { Content = canvas, MaxHeight = 298, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
            var selected = new System.Windows.Shapes.Rectangle { Stroke = C("#FFA243"), StrokeThickness = 2, Visibility = Visibility.Hidden };
            canvas.Children.Add(selected);
            var name = Input();
            name.MaxLength = 32;
            var note = T("点图标中心，给它起一个下次能认出的名字。", 13, muted);
            var preview = new Image { Width = 58, Height = 58 };
            R box = R.Empty;
            void Resize(double size)
            {
                canvas.Width = Math.Min(3000, Math.Max(480, size));
                canvas.Height = canvas.Width * s.Image.Height / s.Image.Width;
                if (box.IsEmpty) return;
                double scale = canvas.Width / s.Image.Width;
                Canvas.SetLeft(selected, box.Left * scale);
                Canvas.SetTop(selected, box.Top * scale);
                selected.Width = selected.Height = 32 * scale;
                selected.Visibility = Visibility.Visible;
            }
            canvas.MouseLeftButtonUp += (o, e) =>
            {
                var p = e.GetPosition(canvas);
                box = IconBox(s.Image.Width, s.Image.Height, p.X, p.Y, canvas.ActualWidth, canvas.ActualHeight);
                var screen = box; screen.Offset(s.Area.Location);
                if (box.IsEmpty || s.Masked.Any(m => m.IntersectsWith(screen)))
                {
                    selected.Visibility = Visibility.Hidden;
                    box = R.Empty;
                    preview.Source = null;
                    note.Text = "不能选择遮挡区域。";
                    return;
                }
                Resize(canvas.Width);
                using (var thumb = s.Image.Clone(box, s.Image.PixelFormat)) preview.Source = Picture(Shot.Encode(thumb));
                note.Text = "请核对左侧图标预览，避免包含私人内容。";
            };
            var saved = Stack();
            IconTemplate chosen = null;
            void List()
            {
                saved.Children.Clear();
                foreach (var entry in data.icons.Where(x => x.app == s.Program).ToList())
                {
                    saved.Children.Add(Row(B("查找  " + entry.name, () =>
                    {
                        chosen = entry;
                        Window.GetWindow(saved).DialogResult = true;
                    }), B("删除", () => { data.icons.Remove(entry); Save(); List(); })));
                }
            }
            List();
            IconTemplate learned = null;
            var panel = Stack(T("本机图标记忆   /   " + s.Program, 15, accent, true, 5),
                T("程序名、名称和 16 × 16 灰度图随学习库在本机加密。可手动查找，也可在自由探索开启自绘识别后自动比对。", 13, muted, false, 8),
                saved, Row(B("放大", () => Resize(canvas.Width * 1.5)), B("缩小", () => Resize(canvas.Width / 1.5))), viewer,
                Gap(Split(preview, Stack(note, name), 60, 0), 0, 10));
            bool Validate()
            {
                if (box.IsEmpty || string.IsNullOrWhiteSpace(name.Text)) { note.Text = "请先选中一个图标并填写名称。"; return false; }
                if (data.icons.Count >= 64) { note.Text = "已保存 64 个图标，请先删除不再使用的记录。"; return false; }
                using (var thumb = s.Image.Clone(box, s.Image.PixelFormat))
                    learned = IconTemplate.Learn(thumb, s.Program, name.Text.Trim());
                if (learned == null) { note.Text = "图案不够清晰，请重新选择。"; return false; }
                return true;
            }
            if (!Dialogue("教知径认图标", panel, "记住这个图标", Validate)) return;
            if (chosen != null) { LocateTemplate(s, chosen); return; }
            if (learned == null) return;
            data.icons.RemoveAll(x => x.app == learned.app && x.name == learned.name);
            data.icons.Add(learned);
            if (Save()) Say("已记住「" + learned.name + "」。下次取景后打开图标记忆，点名称即可查找。");
        }

        async void LocateTemplate(Shot s, IconTemplate chosen)
        {
            if (s != shot || chosen.app != s.Program || !s.Current || s.Image == null) { Say("窗口已变化，请重新取景。"); return; }
            R pos = R.Empty;
            await Work("正在本机匹配图标…", async ct =>
            {
                using (var copy = new Bitmap(s.Image))
                    pos = await Task.Run(() => chosen.Find(copy, ct), ct);
            });
            if (s != shot || closing) return;
            pos.Offset(s.Area.Location);
            if (pos.Width == 0 || s.Masked.Any(m => m.IntersectsWith(pos)))
            {
                Say("未找到唯一匹配。请核对主题、缩放和图标是否重复。");
                return;
            }
            if (Confirm("找到一个与「" + chosen.name + "」相似的位置。这是视觉推测，需自行核对。要在原窗口标出吗？"))
                PointAt(new Item { box = pos, role = "图标记忆 · 推测", name = chosen.name, enabled = true });
        }
    }
}
