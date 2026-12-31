using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Linq;
using static Study.Engine;
using System.Xml;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Study
{
    internal sealed class OfficeLesson
    {
        public readonly string id, token, path;
        public static string Ext(string id) => id == "total" || id == "sum" ? "xlsx" : id == "bold" ? "docx" : id == "slides" ? "pptx" : "";
        public OfficeLesson(string key, string guid)
        {
            if (Ext(key) == "" || !Guid.TryParseExact(guid, "N", out _))
                throw new IOException();
            id = key;
            token = guid;
            path = Path.Combine(Data.Folder, "Practice", guid, "LearnDesk_" + key + "_" + guid.Substring(0, 10) + "." + Ext(key));
        }
        public bool Matches(string title)
        {
            var name = System.Text.RegularExpressions.Regex.Escape(Path.GetFileNameWithoutExtension(path));
            return System.Text.RegularExpressions.Regex.IsMatch(title ?? "", @"^\s*[*]?\s*" + name + @"(?:\." + Ext(id) + @")?(?:\s+[-–—]\s+(?:Microsoft )?(?:Excel|PowerPoint|Word|WPS(?: Office| 表格| 文字| 演示)?))?\s*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        internal void Validate()
        {
            var dir = Path.GetDirectoryName(path);
            foreach (var f in new[] { Path.GetDirectoryName(dir), dir, path })
            if ((File.Exists(f) || Directory.Exists(f)) && (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0)
                throw new IOException();
        }
        public static OfficeLesson Create(string id)
        {
            var f = new OfficeLesson(id, Guid.NewGuid().ToString("N"));
            f.Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(f.path));
            f.Validate();
            using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("blank." + Ext(id)))
            using (var output = File.Open(f.path, FileMode.CreateNew, FileAccess.Write))
                input.CopyTo(output);
            return f;
        }
        static XElement Read(ZipArchive z, string part)
        {
            var e = z.GetEntry(part);
            if (e == null || e.Length > 1500000)
                throw new InvalidDataException();
            using (var s = e.Open())
            using (var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1500000 }))
            {
                return XElement.Load(r);
            }
        }
        static readonly XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main", x = "http://schemas.openxmlformats.org/spreadsheetml/2006/main",
          p = "http://schemas.openxmlformats.org/presentationml/2006/main", a = "http://schemas.openxmlformats.org/drawingml/2006/main";
        public int Level()
        {
            Validate();
            using (var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (file.Length > 5000000)
                    throw new InvalidDataException();
                using (var z = new ZipArchive(file, ZipArchiveMode.Read))
                {
                    if (z.Entries.Count > 400)
                        throw new InvalidDataException();
                    if (id == "bold")
                    {
                        var para = Read(z, "word/document.xml").Element(w + "body")?.Elements(w + "p").FirstOrDefault();
                        if (para == null || string.Concat(para.Descendants(w + "t").Select(s => s.Value)).Trim() != "我的学习计划")
                            return 0;
                        var runs = para.Descendants(w + "r").Where(r => r.Elements(w + "t").Any(t => !string.IsNullOrWhiteSpace(t.Value))).ToList();
                        bool bold = runs.Count > 0 && runs.All(r =>
                        {
                            var b = r.Element(w + "rPr")?.Element(w + "b");
                            return b != null && new[] { "", "true", "1", "on" }.Contains(((string)b.Attribute(w + "val") ?? "").ToLowerInvariant());
                        });
                        if (!bold)
                            return 1;
                        return (string)para.Element(w + "pPr")?.Element(w + "jc")?.Attribute(w + "val") == "center" ? 3 : 2;
                    }
                    if (id == "slides")
                    {
                        var order = Read(z, "ppt/presentation.xml").Descendants(p + "sldId").ToList();
                        var rel = Read(z, "ppt/_rels/presentation.xml.rels");
                        string Title(int i)
                        {
                            var rid = (string)order[i].Attribute(XName.Get("id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships"));
                            if (string.IsNullOrEmpty(rid))
                                return "";
                            var path = (string)rel.Elements().Single(v => (string)v.Attribute("Id") == rid).Attribute("Target");
                            if (!System.Text.RegularExpressions.Regex.IsMatch(path ?? "", @"^slides/slide[0-9]+\.xml$"))
                                return "";
                            var el = Read(z, "ppt/" + path).Descendants(p + "sp").FirstOrDefault(s => s.Descendants(p + "ph").Any(h => new[] { "title", "ctrTitle" }.Contains((string)h.Attribute("type"))));
                            return el == null ? "" : string.Concat(el.Descendants(a + "t").Select(t => t.Value)).Trim();
                        }
                        if (order.Count == 0 || Title(0) != "今天学了什么")
                            return 0;
                        if (order.Count < 2)
                            return 1;
                        return order.Count == 2 && Title(1) == "我的第一个练习" ? 3 : 2;
                    }
                    var cells = Read(z, "xl/worksheets/sheet1.xml").Descendants(x + "c").Where(c => c.Attribute("r") != null).ToDictionary(c => (string)c.Attribute("r"));
                    string Number(string k)
                    {
                        if (!cells.TryGetValue(k, out var c) || c.Element(x + "f") != null || ((string)c.Attribute("t") ?? "n") != "n")
                            return "";
                        return (string)c.Element(x + "v");
                    }
                    string Formula(string k) => cells.TryGetValue(k, out var c) ? ((string)c.Element(x + "f") ?? "").ToUpperInvariant().Trim() : "";
                    if (id == "total")
                    {
                        if (Number("A1") != "8")
                            return 0;
                        if (Number("B1") != "3" && Number("B1") != "4")
                            return 1;
                        if (!System.Text.RegularExpressions.Regex.IsMatch(Formula("C1"), @"\A(?:\$?A\$?1 *\* *\$?B\$?1|\$?B\$?1 *\* *\$?A\$?1)\z"))
                            return Number("B1") == "3" ? 2 : 1;
                        return Number("B1") == "4" ? 4 : 3;
                    }
                    if (Number("A1") != "5" || Number("A3") != "12" || !new[] { "8", "10" }.Contains(Number("A2")))
                        return 0;
                    if (!System.Text.RegularExpressions.Regex.IsMatch(Formula("A4"), @"\ASUM\( *\$?A\$?1 *: *\$?A\$?3 *\)\z"))
                        return Number("A2") == "8" ? 1 : 0;
                    return Number("A2") == "10" ? 3 : 2;
                }
            }
        }
        public string Feedback(int n)
        {
            string[] hints = id == "bold" ? new[] { "输入「我的学习计划」，然后保存。", "选中整行，按 Ctrl+B 加粗并保存。", "选中标题，按 Ctrl+E 居中并保存。" } :
             id == "slides" ? new[] { "在首页标题框里写「今天学了什么」。", "请新增第二张幻灯片并保存。", "确认只有两页，第二页标题为「我的第一个练习」。" } :
             id == "total" ? new[] { "在第一张表 A1 输入 8。", "在 B1 输入数字 3。", "在 C1 输入 =A1*B1，不要直接写 24。", "把 B1 改为 4，保留公式。" } :
             new[] { "第一张表的 A1、A2、A3 应为 5、8、12。", "在 A4 输入 =SUM(A1:A3)。", "把 A2 改为 10，再保存。" };
            return n < hints.Length ? hints[n] : "已核对练习。";
        }
    }
    internal partial class Companion
    {
        internal OfficeLesson office; DateTime lastOffice; int level = -1;
        async Task<bool> InspectOffice(IntPtr fg, int stamp)
        {
            if (!office.Matches(WindowTitle(fg)))
            {
                HideFrame();
                Status("请切回专属练习文件。");
                return true;
            }
            if (level < 0 || (DateTime.UtcNow - lastOffice).TotalMilliseconds > 850)
            {
                lastOffice = DateTime.UtcNow;
                try
                {
                    int current = await Task.Run(() => office.Level());
                    if (paused || ended || stamp != trip.epoch || GetForegroundWindow() != fg || !trip.screen.Current || !office.Matches(WindowTitle(fg)))
                        return true;
                    level = current;
                    if (current < trip.Index)
                    {
                        while (trip.Index > current)
                            trip.Back();
                        UpdateStep();
                        Status("上一步的内容有变化，请重新核对。", true);
                        return true;
                    }
                    if ((office.id == "sum" || office.id == "total") && current == trip.Count && trip.Index < trip.Count - 1)
                    {
                        level = -1;
                        Status(office.id == "sum" ? "先将 A2 设为 8 并保存，核对 25 后再改成 10。" : "先将 B1 设为 3 并保存，核对 24 后再改成 4。", true);
                        return true;
                    }
                    if (current > trip.Index)
                    {
                        trip.Next("已核对保存的练习内容");
                        UpdateStep();
                        return true;
                    }
                }
                catch { HideFrame(); Status("暂时读不到练习文件，请保持原格式和文件名，保存后重试。", true); return true; }
            }
            return false;
        }
    }
}
