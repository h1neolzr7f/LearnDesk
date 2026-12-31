using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Forms;
using Rect = System.Drawing.Rectangle;
using static Study.Engine;
namespace Study
{
    internal sealed class Shot : IDisposable
    {
        public IntPtr H; public int ProcessId; public string Program; public Rect Area, Original;
        public Bitmap Image; public List<Item> Items = new List<Item>(); public string Warning = "";
        public readonly List<Rect> Masked = new List<Rect>();
        public bool Limited => Warning != "" || Items is ScanItems items && items.incomplete;
        public bool Current => IsWindow(H) && Pid(H) == ProcessId && !IsIconic(H);
        public static Bitmap Grab(Rect r)
        {
            if (r.Width < 4 || r.Height < 4 || r.Width * (long)r.Height > 48000000)
                throw new Exception("窗口尺寸超出范围，请缩小后重试。");
            var b = new Bitmap(r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            try
            {
                using (var g = Graphics.FromImage(b))
                {
                    g.CopyFromScreen(r.Location, Point.Empty, r.Size, CopyPixelOperation.SourceCopy);
                }
                return b;
            }
            catch { b.Dispose(); throw; }
        }
        public static byte[] Encode(Bitmap src, int max = 1800, bool jpeg = false)
        {
            double scale = Math.Min(1, max * 1.0 / Math.Max(src.Width, src.Height));
            using (var b = new Bitmap(src, Math.Max(1, (int)(src.Width * scale)), Math.Max(1, (int)(src.Height * scale))))
            using (var mem = new MemoryStream())
            {
                b.Save(mem, jpeg ? ImageFormat.Jpeg : ImageFormat.Png);
                return mem.ToArray();
            }
        }
        public static async Task<List<Item>> Text(Bitmap image, Rect area)
        {
            var result = new List<Item>();
            var eng = OcrEngine.TryCreateFromUserProfileLanguages();
            if (eng == null)
                throw new Exception("请在系统语言选项里安装 OCR 语言包。");
            using (var ms = new InMemoryRandomAccessStream())
            {
                var buf = Encode(image, Math.Min(3000, (int)OcrEngine.MaxImageDimension));
                await ms.WriteAsync(buf.AsBuffer());
                ms.Seek(0);
                var dec = await BitmapDecoder.CreateAsync(ms);
                using (var sw = await dec.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore))
                {
                    var rec = await eng.RecognizeAsync(sw);
                    double sx = area.Width * 1.0 / sw.PixelWidth, sy = area.Height * 1.0 / sw.PixelHeight;
                    foreach (var line in rec.Lines)
                    {
                        var linebox = Rect.Empty;
                        foreach (var word in line.Words)
                        {
                            var r = word.BoundingRect;
                            var b = new Rect(area.X + (int)(r.X * sx), area.Y + (int)(r.Y * sy), Math.Max(2, (int)(r.Width * sx)), Math.Max(2, (int)(r.Height * sy)));
                            linebox = linebox.IsEmpty ? b : Rect.Union(linebox, b);
                            if (word.Text.Length >= 2 && line.Words.Count > 1 && word.Text.Length <= 90)
                                result.Add(new Item { name = word.Text, role = "OCR", box = b, enabled = true });
                        }
                        if (!linebox.IsEmpty && line.Text.Length < 140)
                            result.Add(new Item { name = line.Text, role = "OCR", box = linebox, enabled = true });
                    }
                }
            }
            return result;
        }
        public bool Similar(Rect r, bool live = false)
        {
            var check = Rect.Intersect(Area, live ? r : Rect.Inflate(r, 4, 4));
            if (check.Width < 2 || check.Height < 2 || Image == null)
                return false;
            using (var b = Grab(check))
            {
                int diff = 0, count = 0;
                for (int y = 0; y < b.Height; y += Math.Max(1, b.Height / 36))
                for (int x = 0; x < b.Width; x += Math.Max(1, b.Width / 48))
                {
                    var a = Image.GetPixel(check.X - Area.X + x, check.Y - Area.Y + y);
                    var c = b.GetPixel(x, y);
                    if (Math.Abs(a.R - c.R) + Math.Abs(a.G - c.G) + Math.Abs(a.B - c.B) > 105)
                        diff++;
                    count++;
                }
                return diff < count * (live ? .05 : .13);
            }
        }
        public static async Task<Shot> Read(IntPtr h, bool pixels, CancellationToken ct)
        {
            if (h == IntPtr.Zero || IsIconic(h))
                throw new Exception("请先切到目标窗口。");
            var s = new Shot { H = h, Program = App(h), ProcessId = Pid(h), Original = Box(h) };
            s.Area = Rect.Intersect(s.Original, SystemInformation.VirtualScreen);
            if (s.Area.Width < 15 || s.Area.Height < 15)
                throw new Exception("窗口暂时不可见。");
            if (pixels)
            {
                if (GetForegroundWindow() != h)
                    throw new Exception("前台窗口已改变，请重试。");
                s.Image = Grab(s.Area);
            }
            try
            {
                var ui = Task.Run(() => Scan(h), ct);
                var copy = s.Image == null ? null : (Bitmap)s.Image.Clone();
                var ocr = copy == null ? null : Task.Run(async () => { using (copy) return await Text(copy, s.Area); });
                if (await Task.WhenAny(ui, Task.Delay(5800, ct)) == ui && ui.Status == TaskStatus.RanToCompletion)
                    s.Items = ui.Result;
                else
                    s.Warning = "控件树读取超时或不可用。";
                if (s.Items is ScanItems tree && tree.incomplete)
                    s.Warning += "只读取了部分控件，请手动核对。";
                if (ocr != null)
                {
                    if (await Task.WhenAny(ocr, Task.Delay(4400, ct)) == ocr && ocr.Status == TaskStatus.RanToCompletion)
                    {
                        foreach (var a in ocr.Result)
                        {
                            if (s.Items.Count >= 760)
                            {
                                s.Warning += "候选已截断。";
                                break;
                            }
                            if (!s.Items.Any(t => t.name == a.name && t.box.IntersectsWith(a.box)))
                            {
                                a.id = s.Items.Count + 1;
                                s.Items.Add(a);
                            }
                        }
                    }
                    else
                        s.Warning += "本地 OCR 不可用。";
                }
                ct.ThrowIfCancellationRequested();
                return s;
            }
            catch { s.Dispose(); throw; }
        }
        public void Dispose()
        {
            Image?.Dispose();
            Image = null;
        }
    }
}
