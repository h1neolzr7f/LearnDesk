using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Xml.Linq;
using System.Xml;
using System.IO.Compression;
using Windows.Storage;
using Windows.Storage.Streams;
using System.Threading.Tasks;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Drawing;
using System.Threading;

[assembly: AssemblyTitle("知径 · LearnDesk")]
[assembly: AssemblyDescription("屏幕引导与计算机练习")]
[assembly: AssemblyProduct("LearnDesk")]
[assembly: AssemblyVersion("1.6.0.0")]
namespace Study
{
    public class Card
    {
        public string title, body;
        public int level = 0;
        public DateTime due = DateTime.Today;
        public void Grade(bool ok)
        {
            level = ok ? Math.Min(level + 1, 5) : 0;
            due = DateTime.Today.AddDays(new[] { 0, 1, 3, 7, 15, 30 }[level]);
        }
    }
    public class Topic
    {
        public string title = "新对话", at = "";
        public List<Turn> messages = new List<Turn>();
        public string History()
        {
            var t = String.Join("\n", messages.TakeLastN(5).Select(x => "问 " + x.question + "\n答 " + String.Join(" ", x.steps.Select(s => s.step))));
            return t.Substring(Math.Max(0, t.Length - 4600));
        }
    }
    public static class ArrayTools
    {
        public static IEnumerable<T> TakeLastN<T>(this List<T> ls, int n) => ls.Skip(Math.Max(0, ls.Count - n));
    }
    public class Turn
    {
        internal bool local; public string question; public List<Hint> steps; public int index; public bool done;
    }
    public class Data
    {
        public List<IconTemplate> icons = new List<IconTemplate>();
        public Dictionary<string, string> exercises = new Dictionary<string, string>();
        public List<Track> tracks = new List<Track>(); public Dictionary<string, int> progress = new Dictionary<string, int>();
        public List<Bookmark> routes = new List<Bookmark>();
        public bool isolate = false, api = false, vision = false, pixels = false, remember = true, read = false, auto = true;
        public string address = "", model = "", key = "", voice = "";
        public List<Topic> topics = new List<Topic>(); public List<Card> cards = new List<Card>(); public List<string> learned = new List<string>();
        static JavaScriptSerializer Json() => new JavaScriptSerializer { MaxJsonLength = 40000000 };
        internal static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LearnDesk", "User");
        internal static string PathName => Path.Combine(Folder, "desk.dat"); public static string error = "";
        public Data SettingsCopy() => (Data)MemberwiseClone();
        public void Save()
        {
            Directory.CreateDirectory(Folder);
            var plain = Encoding.UTF8.GetBytes(Json().Serialize(this));
            var bytes = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            var path = PathName;
            File.WriteAllBytes(path + ".new", bytes);
            if (File.Exists(path))
                File.Replace(path + ".new", path, null);
            else
                File.Move(path + ".new", path);
        }
        internal Data Normalize()
        {
            icons = (icons ?? new List<IconTemplate>()).Where(i => i != null && i.Valid()).Take(64).ToList();
            if (exercises == null)
                exercises = new Dictionary<string, string>();
            if (tracks == null)
                tracks = new List<Track>();
            tracks.RemoveAll(t => t == null || t.id == null || !t.id.StartsWith("my-") || !t.Valid());
            if (progress == null)
                progress = new Dictionary<string, int>();
            if (routes == null)
                routes = new List<Bookmark>();
            if (topics == null)
                topics = new List<Topic>();
            if (cards == null)
                cards = new List<Card>();
            if (learned == null)
                learned = new List<string>();
            cards.RemoveAll(c => c == null || String.IsNullOrWhiteSpace(c.title) || String.IsNullOrWhiteSpace(c.body));
            foreach (var card in cards)
                card.level = Math.Max(0, Math.Min(5, card.level));
            topics.RemoveAll(t => t == null || t.messages == null);
            foreach (var t in topics)
            {
                t.messages.RemoveAll(turn => turn == null || turn.steps == null || turn.steps.Count == 0 || turn.steps.Any(h => h == null || String.IsNullOrWhiteSpace(h.step)));
                foreach (var turn in t.messages)
                    turn.index = Math.Max(0, Math.Min(turn.index, turn.steps.Count - 1));
            }
            topics.RemoveAll(t => t.messages.Count == 0);
            return this;
        }
        public static Data Load()
        {
            var path = PathName;
            if (File.Exists(path))
                try
                {
                    return (Json().Deserialize<Data>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser))) ?? new Data()).Normalize();
                }
                catch { error = "无法读取本地数据，已保留原文件。"; try { File.Move(path, path + ".unreadable-" + DateTime.UtcNow.Ticks); } catch { throw new Exception("数据目录不可写。"); } }
            return new Data();
        }
    }
    public class Lesson
    {
        public string group, title, concept, task, quiz, correct, b, c, reason;
        public static List<Lesson> Read()
        {
            using (var f = Assembly.GetExecutingAssembly().GetManifestResourceStream("Lessons"))
            using (var r = new StreamReader(f, Encoding.UTF8, true))
            {
                return r.ReadToEnd().Split('\n').Where(x => !string.IsNullOrWhiteSpace(x)).Select(x =>
                {
                    var a = x.Trim().Split('|');
                    if (a.Length != 9)
                        throw new Exception("课程格式异常 " + a[1]);
                    return new Lesson { group = a[0], title = a[1], concept = a[2], task = a[3].Replace("\\n", "\n"), quiz = a[4], correct = a[5], b = a[6], c = a[7], reason = a[8] };
                }).ToList();
            }
        }
    }
    internal static class Docs
    {
        public static async Task<string> Load(string file, CancellationToken ct)
        {
            if (new FileInfo(file).Length > 30000000)
                throw new Exception("文档超过 30 MB，请拆分后导入。");
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext == ".pdf")
            {
                return await Pdf.Read(file, ct);
            }
            if (ext == ".docx")
            {
                using (var z = ZipFile.OpenRead(file))
                {
                    var e = z.GetEntry("word/document.xml");
                    if (e == null || e.Length > 10000000)
                        throw new Exception("文档无正文或正文过大。");
                    using (var s = e.Open())
                    {
                        XNamespace ns = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                        using (var reader = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10000000 }))
                        {
                            var d = XDocument.Load(reader);
                            return string.Join("\n", d.Descendants(ns + "p").Select(x => string.Concat(x.Descendants(ns + "t").Select(y => y.Value))));
                        }
                    }
                }
            }
            if (new FileInfo(file).Length > 2000000)
                throw new Exception("文本超过 2 MB，请按章节拆分。");
            return File.ReadAllText(file, new UTF8Encoding(false, true));
        }
    }
}
