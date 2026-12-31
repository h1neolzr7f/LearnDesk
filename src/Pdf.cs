using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
using System.Text;
namespace Study
{
    internal static class Pdf
    {
        static string Find(string tool)
        {
            foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                if (String.IsNullOrWhiteSpace(dir) || !Path.IsPathRooted(dir.Trim('"')))
                    continue;
                var file = Path.Combine(dir.Trim('"'), tool + ".exe");
                if (File.Exists(file))
                    return file;
            }
            return null;
        }
        static async Task<string> Call(string tool, string args, CancellationToken ct)
        {
            var si = new ProcessStartInfo(tool, args) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = Path.GetTempPath() };
            using (var p = Process.Start(si))
            using (ct.Register(() => { try { p.Kill(); } catch { } }))
            {
                var output = p.StandardOutput.ReadToEndAsync();
                var err = p.StandardError.ReadToEndAsync();
                if (!await Task.Run(() => p.WaitForExit(30000)))
                {
                    try
                    {
                        p.Kill();
                    }
                    catch { }
                    throw new Exception("处理 PDF 超时。请缩短材料。");
                }
                ct.ThrowIfCancellationRequested();
                await err;
                if (p.ExitCode != 0)
                    throw new Exception("PDF 读取失败，请确认文件可打开且没有加密。");
                return await output;
            }
        }
        internal static async Task<string> Read(string path, CancellationToken ct)
        {
            var extract = Find("pdftotext");
            string text = null;
            if (extract != null)
                text = await Call(extract, "-f 1 -l 24 -enc UTF-8 \"" + Path.GetFullPath(path) + "\" -", ct);
            if (!string.IsNullOrWhiteSpace(text))
                return "PDF 文字层 · 最多前 24 页\n" + text.Replace('\f', '\n');
            return await Images(path, ct);
        }
        internal static async Task<string> Images(string path, CancellationToken ct)
        {
            var ppm = Find("pdftoppm");
            if (ppm == null)
                throw new Exception("未获得 PDF 文字。系统 PATH 需要 pdftotext，扫描件还需 pdftoppm。也可以导入文本。");
            string dir = Path.Combine(Path.GetTempPath(), "LearnDeskDoc-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var pref = Path.Combine(dir, "page");
                await Call(ppm, "-f 1 -l 24 -scale-to 1900 -png \"" + Path.GetFullPath(path) + "\" \"" + pref + "\"", ct);
                var sb = new StringBuilder();
                foreach (var f in Directory.GetFiles(dir, "page-*.png").OrderBy(x => x))
                {
                    ct.ThrowIfCancellationRequested();
                    using (var bmp = new Bitmap(f))
                    {
                        var lines = await Shot.Text(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                        foreach (var l in lines.Where(x => !lines.Any(y => y != x && y.box.Contains(x.box) && y.box.Width > x.box.Width)))
                            sb.AppendLine(l.name);
                    }
                }
                if (sb.Length == 0)
                    throw new Exception("没有识别到文字。请检查 OCR 语言包和文档质量。");
                return "PDF 扫描识别 · 最多前 24 页 · 请复核代码与数字\n" + sb;
            }
            finally { foreach (var f in Directory.GetFiles(dir, "page-*.png")) try { File.Delete(f); } catch { } try { Directory.Delete(dir, false); } catch { } }
        }
    }
}
