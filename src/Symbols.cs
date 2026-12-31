using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Study
{
    // Normalize foreground ink against the local background, independent of light/dark theme.
    // Compare silhouettes only. This does not establish what a click will do.
    internal static class Symbols
    {
        const int N = 24;
        sealed class Pattern
        {
            public string Name;
            public float[] Ink;
        }

        static readonly Lazy<List<Pattern>> stock = new Lazy<List<Pattern>>(Build);

        static int Delta(int a, int b)
        {
            int r = Math.Abs(((a >> 16) & 255) - ((b >> 16) & 255));
            int g = Math.Abs(((a >> 8) & 255) - ((b >> 8) & 255));
            return Math.Max(r, Math.Max(g, Math.Abs((a & 255) - (b & 255))));
        }

        internal static int[] Pixels(Bitmap b)
        {
            var rgb = new int[b.Width * b.Height];
            var bits = b.LockBits(new Rectangle(0, 0, b.Width, b.Height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            try
            {
                for (int y = 0; y < b.Height; y++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), rgb, y * b.Width, b.Width);
            }
            finally { b.UnlockBits(bits); }
            return rgb;
        }

        // Look for a flat gutter separating the pointed icon from its neighbors.
        static float[] Extract(int[] rgb, int w, int x, int y, int radius)
        {
            int l = x - radius, t = y - radius, right = x + radius - 1, bottom = y + radius - 1;
            if (l < 0 || t < 0 || right >= w || bottom >= rgb.Length / w)
                return null;
            int bg = rgb[t * w + l];
            for (int k = 0; k < 2 * radius; k++)
                if (Delta(bg, rgb[t * w + l + k]) > 21 || Delta(bg, rgb[bottom * w + l + k]) > 21 ||
                    Delta(bg, rgb[(t + k) * w + l]) > 21 || Delta(bg, rgb[(t + k) * w + right]) > 21)
                    return null;
            int peak = 0;
            for (int j = t; j <= bottom; j++)
                for (int i = l; i <= right; i++)
                    peak = Math.Max(peak, Delta(bg, rgb[j * w + i]));
            if (peak < 38)
                return null;
            int left = right, top = bottom, r = l, b = t, count = 0;
            int threshold = Math.Max(23, peak * 3 / 10);
            for (int j = t; j <= bottom; j++)
                for (int i = l; i <= right; i++)
                    if (Delta(bg, rgb[j * w + i]) >= threshold)
                    {
                        left = Math.Min(left, i);
                        r = Math.Max(r, i);
                        top = Math.Min(top, j);
                        b = Math.Max(b, j);
                        count++;
                    }
            int dx = r - left + 1, dy = b - top + 1, side = Math.Max(dx, dy);
            if (count < 9 || side < 6 || Math.Min(dx, dy) < 2 ||
                Math.Max(Math.Abs(left + r + 1 - 2 * x), Math.Abs(top + b + 1 - 2 * y)) > side + 3)
                return null;
            var pixels = new float[N * N];
            double scale = 20.0 / side;
            for (int j = top; j <= b; j++)
                for (int i = left; i <= r; i++)
                {
                    double strength = Delta(bg, rgb[j * w + i]) / (double)peak;
                    if (strength < .18)
                        continue;
                    // Spread each sample over its normalized footprint, including small 16 px memories.
                    double u = N * .5 + (i - left - dx * .5) * scale, v = N * .5 + (j - top - dy * .5) * scale;
                    for (int py = (int)v; py < v + scale; py++)
                        for (int px = (int)u; px < u + scale; px++)
                            pixels[py * N + px] += (float)(strength * (Math.Min(py + 1, v + scale) - Math.Max(py, v)) *
                                (Math.Min(px + 1, u + scale) - Math.Max(px, u)));
                }
            var ink = new float[N * N];
            double sum = 0;
            for (int j = 1; j < N - 1; j++)
                for (int i = 1; i < N - 1; i++)
                {
                    int k = j * N + i;
                    float a = 4 * pixels[k] + 2 * (pixels[k - 1] + pixels[k + 1] + pixels[k - N] + pixels[k + N])
                        + pixels[k - N - 1] + pixels[k - N + 1] + pixels[k + N - 1] + pixels[k + N + 1];
                    ink[k] = a;
                    sum += a * a;
                }
            if (sum <= 0)
                return null;
            float norm = (float)Math.Sqrt(sum);
            for (int i = 0; i < ink.Length; i++)
                ink[i] /= norm;
            return ink;
        }

        static List<Pattern> Build()
        {
            var patterns = new List<Pattern>();
            using (var image = new Bitmap(64, 64))
            using (var g = Graphics.FromImage(image))
            using (var pen = new Pen(Color.White, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                void Add(string name, Action render)
                {
                    g.Clear(Color.Black);
                    render();
                    var ink = Extract(Pixels(image), 64, 32, 32, 32);
                    if (ink != null)
                        patterns.Add(new Pattern { Name = name, Ink = ink });
                }
                var white = Brushes.White;
                foreach (int thickness in new[] { 4, 7 })
                {
                    pen.Width = thickness;
                    Add("搜索", () => { g.DrawEllipse(pen, 9, 9, 32, 32); g.DrawLine(pen, 37, 37, 54, 54); });
                    Add("搜索", () => { g.DrawEllipse(pen, 9, 9, 37, 37); g.DrawLine(pen, 41, 41, 54, 54); });
                    Add("关闭", () => { g.DrawLine(pen, 12, 12, 52, 52); g.DrawLine(pen, 12, 52, 52, 12); });
                    Add("添加", () => { g.DrawLine(pen, 11, 32, 53, 32); g.DrawLine(pen, 32, 11, 32, 53); });
                    Add("菜单", () => { foreach (int y in new[] { 16, 32, 48 }) g.DrawLine(pen, 10, y, 54, y); });
                    Add("确认", () => g.DrawLines(pen, new[] { new Point(10, 32), new Point(25, 47), new Point(54, 16) }));
                    Add("播放或运行", () => g.DrawPolygon(pen, new[] { new Point(14, 10), new Point(52, 32), new Point(14, 54) }));
                    Add("筛选", () => g.DrawPolygon(pen, new[] { new Point(9, 11), new Point(55, 11), new Point(36, 34), new Point(36, 49), new Point(28, 54), new Point(28, 34) }));
                }
                Add("播放或运行", () => g.FillPolygon(white, new[] { new Point(12, 9), new Point(53, 32), new Point(12, 55) }));
                Add("暂停", () => { g.FillRectangle(white, 15, 10, 12, 44); g.FillRectangle(white, 37, 10, 12, 44); });
                Add("更多", () => { foreach (int x in new[] { 12, 32, 52 }) g.FillEllipse(white, x - 5, 27, 10, 10); });
                Add("更多", () => { foreach (int y in new[] { 12, 32, 52 }) g.FillEllipse(white, 27, y - 5, 10, 10); });

                // Use the host's own Windows symbol font. No font files are shipped.
                foreach (int size in new[] { 18, 28, 42 })
                    using (var font = new Font("Segoe MDL2 Assets", size, GraphicsUnit.Pixel))
                    using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        if (font.Name != "Segoe MDL2 Assets")
                            return patterns;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        void Glyph(string name, int code) => Add(name, () => g.DrawString(((char)code).ToString(), font, white, 32, 32, fmt));
                        Glyph("搜索", 0xE721);
                        Glyph("设置", 0xE713);
                        Glyph("添加", 0xE710);
                        Glyph("关闭", 0xE711);
                        Glyph("更多", 0xE712);
                        Glyph("菜单", 0xE700);
                        Glyph("确认", 0xE73E);
                        Glyph("筛选", 0xE71C);
                        Glyph("保存", 0xE74E);
                        Glyph("打印", 0xE749);
                        Glyph("编辑", 0xE70F);
                        Glyph("删除", 0xE74D);
                        Glyph("刷新", 0xE72C);
                        Glyph("主页", 0xE80F);
                        Glyph("撤销", 0xE7A7);
                        Glyph("重做", 0xE7A6);
                        Glyph("复制", 0xE8C8);
                        Glyph("粘贴", 0xE77F);
                        Glyph("剪切", 0xE8C6);
                        Glyph("下载", 0xE896);
                        Glyph("上传", 0xE898);
                        Glyph("打开文件夹", 0xE8B7);
                        Glyph("放大", 0xE8A3);
                        Glyph("缩小", 0xE71F);
                        Glyph("后退", 0xE72B);
                        Glyph("前进", 0xE72A);
                        Glyph("播放或运行", 0xE768);
                        Glyph("暂停", 0xE769);
                        Glyph("账户", 0xE77B);
                        Glyph("帮助", 0xE897);
                        Glyph("链接", 0xE71B);
                        Glyph("收藏", 0xE734);
                    }
            }
            return patterns;
        }

        internal static string Match(Bitmap image, Point p, string app, IconTemplate[] memory, out bool learned)
        {
            learned = false;
            var rgb = Pixels(image);
            float[] ink = null;
            for (int radius = 8; radius <= 36 && ink == null; radius++)
                ink = Extract(rgb, image.Width, p.X, p.Y, radius);
            if (ink == null)
                return null;
            string Pick(IEnumerable<Pattern> patterns, double floor, bool builtIn = false)
            {
                var scores = new Dictionary<string, double>();
                foreach (var item in patterns)
                {
                    double s = 0;
                    for (int k = 0; k < ink.Length; k++)
                        s += ink[k] * item.Ink[k];
                    if (!scores.TryGetValue(item.Name, out double old) || s > old)
                        scores[item.Name] = s;
                }
                var top = scores.OrderByDescending(pair => pair.Value).Take(2).ToArray();
                if (top.Length == 0 || top[0].Value < floor)
                    return null;
                // Zoom and search share most of the outline. Resolve a close pair only
                // on a near-exact stock glyph. Keep the stricter margin for personal labels.
                double margin = builtIn && top[0].Value >= .98 ? .015 : .048;
                return top.Length > 1 && top[0].Value - top[1].Value < margin ? "" : top[0].Key;
            }
            var personal = new List<Pattern>();
            foreach (var item in memory)
            {
                if (!item.Valid() || !string.Equals(item.app, app, StringComparison.OrdinalIgnoreCase))
                    continue;
                var sample = Convert.FromBase64String(item.sample).Select(v => v * 0x10101).ToArray();
                var feature = Extract(sample, 16, 8, 8, 8);
                if (feature != null)
                    personal.Add(new Pattern { Name = item.name, Ink = feature });
            }
            var hit = Pick(personal, .91);
            if (hit != null)
            {
                learned = hit.Length > 0;
                return learned ? hit : null;
            }
            var guess = Pick(stock.Value, .915, true);
            return string.IsNullOrEmpty(guess) ? null : guess;
        }
    }
}
