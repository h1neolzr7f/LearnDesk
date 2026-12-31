using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
namespace Study
{
    internal sealed class LessonFiles
    {
        public readonly Bookmark mark;
        public readonly Course course;
        public string Folder => Path.Combine(Data.Folder, "Practice", mark.dir);
        public string Script => Path.Combine(Folder, course.stem + "_" + mark.dir.Substring(0, 6) + ".py");
        public string Page => Path.Combine(Folder, "start.html");
        public string Tag => "知径练习 " + mark.dir.Substring(0, 10);
        public LessonFiles(Course course, Bookmark b)
        {
            this.course = course;
            mark = b;
            if (course == null || b.id != course.id || !Guid.TryParseExact(b.dir, "N", out _))
                throw new IOException("练习编号无效，请重新开始。");
        }
        public static LessonFiles Create(Course c)
        {
            var f = new LessonFiles(c, new Bookmark { id = c.id, dir = Guid.NewGuid().ToString("N") });
            Directory.CreateDirectory(f.Folder);
            f.CheckPath();
            if (!c.Web)
            using (var stream = new FileStream(f.Script, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                writer.Write(c.seed);
            if (c.Web || c.id == "hello")
                File.WriteAllText(f.Page, f.Html(), new UTF8Encoding(false));
            return f;
        }
        void CheckPath()
        {
            foreach (string f in new[] { Path.GetDirectoryName(Folder), Folder, Script, Page })
                if ((File.Exists(f) || Directory.Exists(f)) && (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("练习位置发生变化，请新建练习。");
        }
        public string Read()
        {
            CheckPath();
            using (var file = File.Open(Script, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (file.Length > 4096)
                    throw new IOException("本节只需几行代码。请确认保存的是练习文件。");
                byte[] a = new byte[file.Length];
                int length = file.Read(a, 0, a.Length);
                if (length != a.Length || file.ReadByte() != -1)
                    throw new IOException("文件正在保存，请稍候。");
                return new UTF8Encoding(false, true).GetString(a).TrimStart('\uFEFF');
            }
        }
        public void Update(string prior, string content)
        {
            if (Read() != prior)
                throw new IOException("文件已在其他编辑器中改变。请重新打开，避免覆盖新内容。");
            if (Encoding.UTF8.GetByteCount(content) > 4096)
                throw new IOException("这节练习只需几行代码。");
            File.WriteAllText(Script, content, new UTF8Encoding(false));
        }
        public static string CodeExe()
        {
            var candidates = new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Microsoft VS Code","Code.exe"),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Microsoft VS Code","Code.exe")};
            return candidates.FirstOrDefault(File.Exists);
        }
        public void OpenCode()
        {
            CheckPath();
            if (!File.Exists(Script))
                throw new IOException("找不到原练习文件，请新建练习。");
            var exe = CodeExe();
            if (exe == null)
                throw new Exception("未找到 VS Code，可点「内置编辑器」继续。");
            Process.Start(new ProcessStartInfo(exe, "--new-window \"" + Script + "\"") { UseShellExecute = false });
        }
        public void OpenPage()
        {
            CheckPath();
            if (!File.Exists(Page))
                throw new IOException("练习网页被移走了，请新建练习。");
            Process.Start(new ProcessStartInfo(Page) { UseShellExecute = true });
        }
        public int PageIndex(string title)
        {
            if (title == null || !title.StartsWith(Tag + " · ", StringComparison.Ordinal))
                return -1;
            var v = title.Substring(Tag.Length + 3).Split(' ')[0];
            return int.TryParse(v, out var i) && i >= 0 && i <= (course.Web ? course.steps.Length : 1) ? i : -1;
        }
        public string Html()
        {
            if (course.Web)
            {
                using (var stream = typeof(LessonFiles).Assembly.GetManifestResourceStream(course.id))
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    return reader.ReadToEnd().Replace("知径练习", Tag);
            }
            string steps = @"<h1>让电脑叫出你的名字</h1><p>两行 Python 就能实现。第一行存下名字，第二行说你好。</p>
<button onclick=""setStage(1);this.hidden=true;document.getElementById('sample').hidden=false"">查看第一行</button>
<div id='sample' hidden><pre>name = &quot;小明&quot;</pre><p>接下来，在知径浮窗中打开 VS Code，亲手写下这一行。</p></div>
<section>目标输出 <strong>你好，小明</strong></section>";
            return @"<!doctype html><html lang='zh-CN'><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1'><title>" + Tag + @" · 0</title>
<style>*{box-sizing:border-box}body{margin:0;font:17px/1.75 'Microsoft YaHei UI',sans-serif;color:#163c35;background:#f1f7ef}
main{margin:9vh 6vw;background:white;border:1px solid #dbe8db;max-width:640px;padding:clamp(24px,4vw,54px);border-radius:26px;box-shadow:0 16px 55px #234f3610}
small{font-weight:bold;color:#127052}h1{font-size:clamp(26px,3vw,38px);line-height:1.2}p{color:#4c665b}button,label{padding:11px 20px;border:0;border-radius:12px;background:#106852;color:white;cursor:pointer;font:inherit}button:disabled{opacity:.52}label{padding-left:0;color:#143c34;background:white}input{width:20px;height:20px;accent-color:#106852;vertical-align:middle;margin-right:10px}main>button:enabled:not([hidden]),#box:has(#finish:disabled):has(input:enabled) label,#finish:enabled{outline:3px solid #f49339;outline-offset:5px}#box:not([hidden]){display:flex;align-items:center;flex-wrap:wrap;gap:22px}label{padding:6px 12px}button:focus-visible,label:focus-within{box-shadow:0 0 0 3px #9bd8d0}div,section{margin-top:26px}section{padding:19px;border-radius:13px;background:#e9f7ee;font-size:15px}strong{margin-left:18px;font-size:22px}pre{background:#123e33;color:#e0ffef;padding:18px;border-radius:14px}footer{margin-top:20px;color:#5b7269;font-size:13px}</style>
<main><small>知径　 /　 浏览器实操</small>" + steps + @"<footer>本地练习页　·　无需登录　·　不连接网络</footer></main>
<script>function setStage(i){document.title='" + Tag + @" · '+i;}</script></html>";
        }
    }
}
