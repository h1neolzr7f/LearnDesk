using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
namespace Study
{
    internal partial class Main
    {
        internal void Offscreen()
        {
            Offline.Snap(root, "home", 1120, 802);
            Offline.Snap(root, "home-small", 862, 578);
            var controls = new ScanItems();
            controls.regions.Add(Zone.Structure(System.Windows.Automation.ControlType.MenuBar, new System.Drawing.Rectangle(0, 0, 1000, 45)));
            controls.regions.Add(Zone.Structure(System.Windows.Automation.ControlType.Tree, new System.Drawing.Rectangle(70, 46, 243, 595)));
            controls.regions.Add(Zone.Structure(System.Windows.Automation.ControlType.StatusBar, new System.Drawing.Rectangle(0, 645, 1000, 35)));
            for (int j = 0; j < 5; j++)
                controls.Add(new Item { name = new[] { "Explorer", "Search", "Source Control", "Run and Debug", "Extensions" }[j], enabled = true, box = new System.Drawing.Rectangle(10, 65 + j * 55, 38, 39) });
            controls.Add(new Item { name = "Terminal", enabled = true, box = new System.Drawing.Rectangle(342, 530, 90, 33) });
            controls.Add(new Item { name = "Output", enabled = true, box = new System.Drawing.Rectangle(440, 530, 90, 33) });
            shot = new Shot { Program = "Code", Area = new System.Drawing.Rectangle(0, 0, 1000, 680), Items = controls };
            var groups = Zone.Build(shot);
            Offline.Check(groups.Count == 5 && groups.Count(z => !z.Inferred) == 3, "areas from UIA and estimates");
            activeZone = groups.FindIndex(z => z.Tools.Count == 5);
            Offline.Check(activeZone >= 0, "activity bar grouped");
            Go(7);
            Offline.Snap(root, "overview", 1120, 802);
            Go(1);
            Offline.Snap(root, "locate", 1120, 802);
            ForgetShot();
            showCoach = true;
            Go(0);
            Offline.Snap(root, "goals", 1120, 802);
            showCoach = false;
            Go(6);
            Offline.Snap(root, "route", 1120, 802);
            Offline.Snap(root, "narrow", 862, 578);
            ShowTrack(Track.Built.Single(t => t.id == "total"));
            Offline.Snap(root, "sheet", 1120, 802);
            ShowTrack(Track.Built[0]);
            Offline.Snap(root, "desktop", 1120, 802);
            SelectCourse("repeat");
            Offline.Snap(root, "python", 1120, 802);
            for (int n = 1; n <= 5; n++)
            {
                Go(n);
                Offline.Snap(root, "page" + n, 1120, 802);
            }
            Offline.Check(new WindowInteropHelper(this).Handle == IntPtr.Zero, "no native window created");
        }
    }
    internal static class Offline
    {
        static int n;
        internal static void Check(bool b, string label)
        {
            if (!b)
                throw new Exception(label);
            n++;
            Console.WriteLine("OK " + label);
        }
        internal static void Snap(FrameworkElement v, string file, int w, int h)
        {
            v.Measure(new Size(w, h > 0 ? h : Double.PositiveInfinity));
            if (h == 0)
                h = (int)Math.Ceiling(v.DesiredSize.Height);
            v.Arrange(new Rect(0, 0, w, h));
            v.UpdateLayout();
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(v);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            using (var s = File.Create(file + ".png"))
                encoder.Save(s);
        }
        static void Coach(Trip t, string label)
        {
            var obj = Companion.Card(t, false, false, a => { }, out var status);
            Snap(obj, label, 372, 0);
            Check(obj.ActualHeight > 120 && obj.ActualHeight < 860, "coach render " + label);
        }
        static void DrawnIcons()
        {
            var p = new System.Drawing.Point(40,40);
            var none = new IconTemplate[0];
            using (var tile = new System.Drawing.Bitmap(80,80))
            using (var g = System.Drawing.Graphics.FromImage(tile))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Black);
                Check(Symbols.Match(tile,p,"app",none,out _)==null,"reject empty canvas");
                g.DrawEllipse(System.Drawing.Pens.White,32,32,17,17);
                Check(Symbols.Match(tile,p,"app",none,out _)==null,"reject ambiguous circle");
                foreach (int size in new[]{16,20,24,32,40})
                foreach (bool dark in new[]{true,false})
                {
                    g.Clear(dark ? System.Drawing.Color.FromArgb(37,41,43) : System.Drawing.Color.White);
                    using (var pen=new System.Drawing.Pen(dark ? System.Drawing.Color.Orange : System.Drawing.Color.DarkBlue, size*.1f))
                    {
                        g.DrawEllipse(pen,40-size*.45f,40-size*.45f,size*.64f,size*.64f);
                        g.DrawLine(pen,40+size*.1f,40+size*.1f,40+size*.45f,40+size*.45f);
                    }
                    var name=Symbols.Match(tile,new System.Drawing.Point(42,39),"app",none,out bool personal);
                    Check(name=="搜索" && !personal,"hand-drawn search at "+size+" dark="+dark+" actual="+name);
                }
                g.Clear(System.Drawing.Color.White);
                g.FillRectangle(System.Drawing.Brushes.Black,32,30,6,20);
                g.FillRectangle(System.Drawing.Brushes.Black,42,30,6,20);
                Check(Symbols.Match(tile,p,"app",none,out _)=="暂停","separate strokes in pause");
                g.Clear(System.Drawing.Color.White);
                g.FillRectangle(System.Drawing.Brushes.Black,30,30,8,20);
                g.FillRectangle(System.Drawing.Brushes.Black,38,42,12,8);
                IconTemplate saved;
                using (var crop=tile.Clone(new System.Drawing.Rectangle(24,24,32,32),tile.PixelFormat))
                    saved=IconTemplate.Learn(crop,"Editor","定位原点");
                var alias=new IconTemplate { app=saved.app, sample=saved.sample, name="其他" };
                g.Clear(System.Drawing.Color.Black);
                g.FillRectangle(System.Drawing.Brushes.Gold,25,25,12,30);
                g.FillRectangle(System.Drawing.Brushes.Gold,37,43,18,12);
                Check(Symbols.Match(tile,p,"editor",new[]{saved},out bool learned)=="定位原点" && learned,"scaled recolored app-specific icon");
                Check(Symbols.Match(tile,p,"other",new[]{saved},out _)==null,"no cross-application label");
                Check(Symbols.Match(tile,p,"Editor",new[]{saved,alias},out _)==null,"reject tied labels");
            }
            var original=new int[240*128];
            var scene=new int[original.Length];
            for(int y=62;y<86;y++) for(int x=45;x<150;x++) scene[y*240+x]=0xEEEEEE;
            Check(DrawnIcon.ChangedBox(original,scene,240,p)==new System.Drawing.Rectangle(45,62,105,24),"isolate new painted tooltip");
            Check(DrawnIcon.ChangedBox(scene,scene,240,p).IsEmpty,"no OCR of unchanged text");
            Check(DrawnIcon.ChangedBox(original,scene,240,new System.Drawing.Point(50,66)).IsEmpty,"reject changes under cursor");
            Check(DrawnIcon.ChangedBox(original,scene,240,new System.Drawing.Point(232,111)).IsEmpty,"reject unrelated change");
            Check(DrawnIcon.Hint("unknown","Undo (Ctrl+Z)","tooltip",false).Explanation.Contains("撤回"),"native tooltip shortcut");
            Check(DrawnIcon.Hint("unknown","Save","OCR",true).Estimated,"visual guesses marked");
            Check(DrawnIcon.Hint("unknown"," 1234 ","OCR",true)==null,"ignore numeric popup");
        }
        static void Test()
        {
            DrawnIcons();
            var main = new Main();
            main.Offscreen();
            Check(Course.All.Length >= 4 && Course.All.All(x => x.steps.All(u => new[] { u.title, u.action, u.why, u.check, u.help }.All(a => !string.IsNullOrWhiteSpace(a)))), "complete steps and feedback");
            Check(Course.Match("我想写第一个Python程序").id == "hello" && Course.Match("nameerror 报错").id == "repair" && Course.Match("算总价").id == "price", "local goal matching");
            var db = new Data();
            Trip New(string id)
            {
                var f = LessonFiles.Create(Course.Get(id));
                db.routes.Add(f.mark);
                db.Save();
                return new Trip(f, null, null, null, db.Save);
            }
            bool Run(Trip t) => Task.Run(t.Execute).GetAwaiter().GetResult();
            bool Write(Trip t, string code)
            {
                t.file.Update(t.file.Read(), code);
                return t.CheckSource(t.file.Read());
            }
            var hello = New("hello");
            var file = hello.file;
            var tag = file.Tag;
            Check(!hello.CheckPage("Other") && !hello.CheckPage(tag + " · 0 - Chrome"), "unrelated and initial tabs ignored");
            Check(hello.CheckPage(tag + " · 1 - Chrome") && hello.Index == 1, "browser milestone");
            Check(!Write(hello, "name = “小明”") && hello.Feedback.Contains("半角"), "curved quote diagnosis");
            Check(Write(hello, "name = \"小明\"") && hello.Index == 2, "first save");
            Coach(hello, "coach");
            var saved = Data.Load().routes[0];
            Check(saved.position == 2 && new LessonFiles(Course.Get("hello"), saved).Read() == file.Read(), "resume after save");
            Check(!Write(hello, "name = '小明'\nprint('你好，' + 'name')") && hello.Feedback.Contains("引号"), "literal instead of variable");
            string right = "name = '小明'\nprint('你好，' + name)";
            Check(Write(hello, right) && hello.Index == 3, "second save");
            Check(Run(hello) && hello.Output == "你好，小明" && hello.Index == 4, "real Python greeting");
            Check(!hello.CheckSource(right), "identical edit not accepted");
            Check(Write(hello, right.Replace("小明", "小林")) && hello.Index == 5, "transfer task");
            file.Update(file.Read(), right);
            Check(!Run(hello) && !hello.Done, "changed-back value rejected");
            file.Update(file.Read(), right.Replace("小明", "小林"));
            Check(Run(hello) && hello.Done && hello.Output == "你好，小林", "final program executed");
            Coach(hello, "finished");
            var card = (StackPanel)Companion.Card(hello, false, false, x => { throw new Exception("review changed course"); }, out var note);
            var more = ((StackPanel)card.Children[2]).Children.OfType<Expander>().Single();
            more.IsExpanded = true;
            Snap(card, "review", 372, 0);
            Check(hello.Done && Data.Load().routes.First().done, "review keeps completion recorded");
            Check(Study.Main.FollowUp("草稿", "追问") == "草稿\r\n追问" && Study.Main.FollowUp("草稿\r\n追问", "追问") == "草稿\r\n追问", "keep draft and deduplicate prompt");
            Check(Study.Main.FollowUp(new string('a', 18000), "question").Length == 18000, "keep full draft at limit");
            Check(Data.Load().routes.First().done, "completion persisted");
            var another = New("hello");
            Check(another.file.Script != file.Script && file.Read().Contains("小林"), "new course retains old file");
            bool conflict = false;
            try
            {
                file.Update("old", "new");
            }
            catch (IOException) { conflict = true; }
            Check(conflict && file.Read().Contains("小林"), "prevent stale editor save");
            var price = New("price");
            string p = "price = 8\ncount = 3\nprint(price * count)";
            Check(Write(price, "price = 8") && Write(price, "price = 8\ncount = 3") && Write(price, p), "price three saves");
            Check(Run(price) && price.Output == "24", "Python multiply");
            Check(!Write(price, p.Replace("8", "9")), "wrong field changed");
            Check(Write(price, p.Replace("3", "4")) && Run(price) && price.Output == "32" && price.Done, "changed price total");
            var repair = New("repair");
            Check(Run(repair) && repair.Output.Contains("NameError"), "reproduce Python NameError");
            Coach(repair, "error");
            Check(Write(repair, repair.file.Read().Replace("nmae", "name")) && Run(repair) && repair.Done && repair.Output == "小米", "repair then run");
            Check(Course.All.First().Web && Course.Match("接口用户名调试").Web && Course.Get("web") == null, "new first lesson and separate progress key");
            Check(Course.All.Length + Track.Built.Length == 29 && Course.All.Sum(c => c.steps.Length) + Track.Built.Sum(t => t.steps.Count) == 125, "course and step totals");
            Check(Explore.Explain("Run and Debug (Ctrl+Shift+D)", "").Contains("调试视图"), "explain localized tool with shortcut");
            Check(Explore.Explain("源代码管理", "").Contains("提交") && Explore.Explain("Terminal", "").Contains("命令"), "off-route explanations");
            Check(Explore.Explain("Unknown", "Built-in hint") == "Built-in hint" && Explore.Explain("Unknown", "").Contains("没有提供"), "no invented meaning");
            Check(IconGuide.Describe("Code", "Run and Debug (Ctrl+Shift+D)", "", "", true).Explanation.Contains("侧栏"), "debug view tab guidance");
            Check(IconGuide.Describe("Code", "Run and Debug", "", "", false).Explanation.Contains("启动调试"), "distinguish run button");
            Check(IconGuide.Describe("blender", "Bevel", "", "", false).Explanation.Contains("圆角"), "Blender bilingual knowledge");
            Check(IconGuide.Describe("app", "Unknown", "按钮", "hello", false).Source == "软件自带说明", "app help");
            Check(!IconGuide.Describe("app", "", "", "", false).Usable, "no invented unlabeled icon");
            Check(Study.Main.IconBox(1280, 960, 320, 240, 640, 480).X == 624 && Study.Main.IconBox(20, 20, 0, 0, 40, 40).IsEmpty, "icon selection scales to source");
            using (var tile = new System.Drawing.Bitmap(32, 32))
            using (var scene = new System.Drawing.Bitmap(270, 140))
            {
                Check(IconTemplate.Learn(tile, "Editor", "Tool") == null, "uniform samples rejected");
                using (var g = System.Drawing.Graphics.FromImage(tile))
                {
                    g.FillEllipse(System.Drawing.Brushes.White, 4, 4, 21, 21);
                    g.FillRectangle(System.Drawing.Brushes.Gray, 17, 17, 10, 10);
                }
                var icon = IconTemplate.Learn(tile, "Editor", "Tool");
                Check(icon.Valid() && !new IconTemplate{app="a",name="n",sample="?"}.Valid(), "icon template validated");
                var memory = Data.Load();
                memory.icons.Add(icon);
                memory.Save();
                Check(Data.Load().icons.Single().sample == icon.sample, "protected icon persistence");
                using (var g = System.Drawing.Graphics.FromImage(scene))
                    g.DrawImageUnscaled(tile, 101, 28);
                var found = icon.Find(scene, System.Threading.CancellationToken.None);
                Check(found.X == 101 && found.Y == 28, "relocated icon found");
                using (var g = System.Drawing.Graphics.FromImage(scene))
                    g.DrawImageUnscaled(tile, 182, 45);
                Check(icon.Find(scene, System.Threading.CancellationToken.None).IsEmpty, "ambiguous icons never auto-marked");
            }
            var intro = New(Orientation.Id);
            Check(Course.All.First().id == Orientation.Id && Track.Match("调试入口在哪").id == "orient-live", "orientation is the default");
            Check(intro.file.Html().Contains(intro.file.Tag + " · 0") && !intro.file.Html().Contains("https://"), "offline map");
            for (int i = 0; i < 6; i++)
                Check(intro.Target == Orientation.Targets[i] && intro.CheckPage(intro.file.Tag + " · " + (i + 1)), "map step " + (i + 1));
            Check(intro.Done && intro.file.PageIndex(intro.file.Tag + " · 7") == -1, "six distinct targets");
            Check(Lookup.Order(new List<Item>{new Item{name="Run and Debug (Ctrl+Shift+D)"}}, "调试入口").Count == 1, "cross-language location");
            var web = New("profile");
            Check(web.Target == "复现报错" && web.file.Html().Contains(web.file.Tag + " · 0"), "first target and unique lesson title");
            string w = web.file.Tag;
            Check(web.file.Html().Contains("复现报错") && web.file.Html().Contains(w) && !web.file.Html().Contains("https://"), "standalone lesson");
            var retry = New("profile");
            var rt = retry.file.Tag + " · ";
            Check(retry.CheckPage(rt + "2") && retry.CheckPage(rt + "1") && retry.Index == 1 && retry.Target == "验证路径", "bad edit returns to path validation");
            Check(retry.CheckPage(rt + "0") && retry.Index == 0 && !retry.CheckPage(rt + "4"), "reload restarts browser instructions");
            Check(LessonEditor.PracticeTitle("● hello_123.py - Visual Studio Code", "hello_123.py") && !LessonEditor.PracticeTitle("hello_123.py.bak - Visual Studio Code", "hello_123.py"), "exact practice title and unsaved flag");
            Check(Companion.QuestionPrompt("action", "goal", "why").Contains("\n{") && !Companion.QuestionPrompt("action", "goal", "why").Contains(file.Script), "inline question scope");
            var fast = New("profile");
            Check(fast.CheckPage(fast.file.Tag + " · 3") && fast.Done, "fast page transitions recovered");
            Check(!web.CheckPage("not-the-task · 3") && web.CheckPage(w + " · 1") && !web.CheckPage(w + " · 1") && web.CheckPage(w + " · 2") && web.CheckPage(w + " · 3") && web.Done, "browser order");
            foreach (var x in new[] { right + "\nprint('extra')", right + ";", right.Replace("name)", "other)"), "print(42)", "", right.Replace("小明", "") })
                Check(!Verdict.Inspect(file.course, x).Ready, "reject outside exercise");
            var target = new Item { liveId = "task-8", id = 8, name = "主题", enabled = true };
            var turn = new Turn { question = "我想更换主题", steps = new List<Hint> { new Hint { step = "点「主题」", target = 8, find = "主题", check = "出现浅色选项", why = "展开主题清单。", verify = "visible", evidence = "浅色" }, new Hint { step = "选浅色", find = "浅色", check = "背景变亮", verify = "manual" } } };
            var ai = new Trip(null, turn, new Shot(), target, () => { });
            Check(ai.Candidate(new List<Item> { target }) == target, "unique first target");
            Check(ai.Candidate(new List<Item> { target, target }) == null, "same-name refusal");
            Check(ai.Candidate(new ScanItems { incomplete = true }) == null, "partial refusal");
            Check(!ai.Observe(new List<Item> { target }, true, true) && ai.CanCheck, "baseline does not complete");
            ai.Suspend();
            Check(!ai.CanCheck && ai.baseline == null, "suspend removes evidence");
            var shown = new Item { liveId = "task-9", name = "浅色", enabled = true };
            Check(!ai.Observe(new List<Item> { target }, true, false) && !ai.CanCheck, "automatic verification switch respected");
            Check(!ai.Observe(new List<Item> { target, shown }, true, true) && !ai.Observe(new List<Item> { target, shown }, true, true), "already visible cannot advance");
            ai.Suspend();
            Check(!ai.Observe(new List<Item> { target }, true, true) && ai.Observe(new List<Item> { shown }, false, true) && turn.index == 1, "observation advances in place");
            Coach(ai, "ai");
            Check(ai.Candidate(new List<Item> { target }) == null && ai.Candidate(new List<Item> { new Item { name = "浅色", enabled = true } }) != null, "only new name resolves");
            ai.Next("由你确认");
            Check(ai.Done, "manual completion");
            var unbound = new Trip(null, new Turn { steps = turn.steps }, new Shot(), null, () => { });
            Check(unbound.Candidate(new List<Item> { target }) == null, "unbound first target blocked");
            var other = new Item { liveId = "different", name = target.name, enabled = true };
            unbound = new Trip(null, new Turn { steps = turn.steps }, new Shot(), target, () => { });
            Check(unbound.Candidate(new List<Item> { other }) == null, "different control with old name rejected");
            var b = new Hint { verify = "on", evidence = "模式" };
            var off = new List<Item> { new Item { liveId = "abc", name = "模式", state = "未勾选" } };
            var on = new List<Item> { new Item { liveId = "abc", name = "模式", state = "已勾选" } };
            Check(b.Done(off, on) && !b.Done(on, on), "verified change required");
            on[0].liveId = "other";
            Check(!b.Done(off, on), "identity mismatch does not pass");
            var custom = New("price");
            custom.file.mark.position = 4;
            custom.file.mark.prior = "6 5 ";
            Check(custom.Current.code == "count = 6" && custom.Current.check.Contains("36"), "dynamic price hint");
            Check(Hint.Parse("plain")[0].verify == "manual" && TutorText.Sensitive("password=DEMO_ONLY"), "privacy and plain answer guard");
            foreach (var ex in Example.All)
            {
                var z = New(ex.id);
                string code = ex.Code(ex.first);
                foreach (string line in code.Split('\n'))
                {
                    Check(z.Current.code == line && Write(z, z.file.Read() + (z.file.Read() == "" ? "" : "\n") + line), ex.id + " saved line " + z.Index);
                }
                Check(z.Current.key == "run" && Run(z) && z.Output == ex.answer(int.Parse(ex.first)), ex.id + " first output " + z.Output.Replace("\n", "/"));
                Check(!Write(z, code) && z.Current.code == ex.Code(ex.next).Split('\n')[0], ex.id + " unchanged refused");
                Check(Write(z, ex.Code(ex.next)) && Run(z) && z.Done && z.Output == ex.answer(int.Parse(ex.next)), ex.id + " final output " + z.Output.Replace("\n", "/"));
                Check(!ex.Inspect(code + "\nprint(10)").Ready && !ex.Inspect(ex.Code((ex.max + 1).ToString())).Ready && !ex.Inspect(code + ";").Ready, ex.id + " outside lesson");
            }
            Console.WriteLine("TOTAL basic " + Course.All.Length + " steps " + Course.All.Sum(c => c.steps.Length) + " desktop " + Track.Built.Length + " actions " + Track.Built.Sum(t => t.steps.Count) + " configured " + Track.Built.Sum(t => t.steps.Count(k => k.verify != "manual")));
            Check(Track.Built.Length >= 15 && Track.Built.Select(t => t.id).Distinct().Count() == Track.Built.Length && Track.Built.All(t => t.Valid() && t.steps.Count >= 3), "all desktop tracks actionable");
            Check(Track.Match("VS Code里怎么打断点").id == "debug" && Track.Match("表格求和").id == "sum" && Course.Match("学循环").id == "repeat", "intent matching");
            Check(Track.Built[1].Accept("CODE") && !Track.Built[1].Accept("notepad") && !Track.Built[1].Accept("Codex"), "process binding");
            foreach (var t in Track.Built)
            {
                var local = new Trip(null, new Turn { local = true, question = t.name, steps = t.steps }, new Shot(), null, () => { });
                if (t.id == "orient-live")
                {
                    for (int i = 0; i < t.steps.Count; i++)
                    {
                        local.turn.index = i;
                        Coach(local, "location" + i);
                    }
                    local.turn.index = 0;
                }
                if (t.id == "search")
                    Coach(local, "local");
                foreach (var step in t.steps)
                {
                    if (t.id == "tab")
                        break;
                    if (step.verify == "manual")
                    {
                        local.Next("manual");
                        continue;
                    }
                    string key = step.find.Split('|').Last();
                    var origin = new Item { liveId = "p", name = key + " (Ctrl+Shift+F)", enabled = true, state = step.verify == "on" ? "未勾选" : step.verify == "expanded" ? "收起" : "未选中" };
                    var initial = new List<Item> { origin };
                    var changed = new Item { liveId = "p", name = origin.name, enabled = true, state = step.verify == "on" ? "已勾选" : step.verify == "expanded" ? "展开" : "选中" };
                    var final = new List<Item> { changed };
                    if (t.id == "orient-live" && step.verify == "selected")
                    {
                        origin.tab = changed.tab = true;
                        var button = new Item { liveId = "start", name = key, enabled = true };
                        Check(local.Candidate(new List<Item> { button }) == null, "ignore same-name action button " + key);
                        initial.Add(button);
                        final.Add(button);
                    }
                    if (step.verify == "visible")
                        final.Add(new Item { liveId = "r", name = step.evidence.Split('|').Last(), enabled = true });
                    Check(local.Candidate(initial) == origin && !local.Observe(initial, true, true) && local.CanCheck && local.Observe(final, false, true), t.id + " " + key + " check");
                }
                if (t.id == "tab")
                {
                    Item Tab(string k, string label, bool active) => new Item { liveId = k, name = label, enabled = true, tab = true, state = active ? "选中" : "未选中" };
                    var create = new Item { liveId = "button", name = "New tab", enabled = true };
                    var oldOnly = new List<Item> { create, Tab("original", "文档", true) };
                    var openNew = new List<Item> { create, Tab("original", "文档", false), Tab("fresh", "New tab", true) };
                    var prior = new List<Item> { create, Tab("original", "文档", true), Tab("fresh", "New tab", false) };
                    Check(local.Candidate(openNew) == create && !local.Observe(oldOnly, true, true) && !local.Observe(oldOnly, true, true), "new tab button is not the tab");
                    Check(local.Observe(openNew, true, true) && local.Candidate(openNew).liveId == "original", "detect newly selected tab");
                    Check(!local.Observe(openNew, true, true) && local.Observe(prior, true, true), "return to exact original tab");
                    Check(!local.Observe(prior, true, true) && local.Observe(openNew, true, true), "return to exact new tab");
                }
                Check(local.Done, t.id + " route finish");
            }
            var one = new Item { liveId = "1", enabled = true, name = "查找(&F)", role = "按钮" };
            var two = new Item { liveId = "2", enabled = true, name = "Find", role = "按钮" };
            var both = new List<Item> { one, two };
            Check(Adapt.Unique(both, "查找|Find") == null && Adapt.Unique(new List<Item> { one }, "查找|Find") == one, "localized shortcut and duplicates");
            Check(Adapt.Unique(both, "查") == null && Adapt.Unique(both, "in") == null, "no substring targeting");
            Check(Adapt.Pinned(both, one) == one && Adapt.Pinned(new List<Item> { two }, one) == null, "manual pin identity");
            Check(Adapt.Unique(new ScanItems { incomplete = true }, "查找") == null, "partial desktop results rejected");
            var location = Adapt.Anchor(new System.Drawing.Rectangle(-1920, -90, 1920, 1000), 520, 803, false);
            Check(location.X == -532 && location.Y == -74, "negative origin monitor");
            var officeTurn = Track.Built.Single(t => t.id == "total");
            var practiceTrip = new Trip(null, new Turn { local = true, question = officeTurn.name, index = 2, steps = officeTurn.steps }, new Shot(), null, () => { });
            Snap(Companion.Card(practiceTrip, false, false, b1 => { }, out var label, true), "office", 372, 0);
            var copy = new Track { id = "my-1", name = "自定义测试", steps = new List<Hint> { new Hint { step = "选择项目", find = "项目", check = "变为选中", verify = "selected", evidence = "项目" } } };
            db.tracks.Add(copy);
            db.progress[copy.id] = 1;
            db.Save();
            var restored = Data.Load();
            Check(restored.tracks.Single().Valid() && restored.progress[copy.id] == 1, "personal routes and progress persistence");
            Check(Hint.Parse("1. 点击开始\n验证：看到菜单\n2. 找到设置").Count == 2 && Hint.Parse("1. 操作\n3. 跳步").Count == 1, "numbered AI fallback no guessing missing steps");
            Check(Hint.Parse("[{\"step\":\"输入数字\",\"input\":\"123\",\"help\":\"看右侧\"}]")[0].input == "123", "array response retained");
            foreach (string key in new[] { "total", "sum", "slides", "bold" })
            {
                var file14 = OfficeLesson.Create(key);
                Check(file14.Level() == 0 && file14.Matches(Path.GetFileName(file14.path) + " - WPS Office") && !file14.Matches("another.docx") && !file14.Matches(Path.GetFileNameWithoutExtension(file14.path) + " - 副本.docx"), key + " blank template and exact file token");
                int count = Track.Built.Single(t => t.id == key).steps.Count;
                for (int i = 1; i <= count + (key == "sum" || key == "total" ? 1 : 0); i++)
                {
                    var sample = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QA", "Examples", key + i + "." + OfficeLesson.Ext(key));
                    File.Copy(sample, file14.path, true);
                    Check(file14.Level() == (i <= count ? i : key == "sum" ? 1 : 2), key + " saved document stage " + i);
                }
            }
            Check(Companion.Pixel(new System.Drawing.Rectangle(-1500, 50, 1200, 800), 300, 200, 600, 400).Left == -920, "zoomed preview negative coordinate");
            Check(Companion.Pixel(new System.Drawing.Rectangle(-1500, 50, 1200, 800), 801, 200, 600, 400).IsEmpty, "invalid preview point ignored");
            var alternate = New("hours");
            var entered = "days = 7\nprint(days * 24)";
            Check(Write(alternate, entered) && alternate.CheckSource(entered) && alternate.Current.check.Contains("168"), "customized example predicts current result");
            Check(new Hint { step = "test", help = "instruction", input = "print(12)" }.Render().Contains("print(12)"), "preserve model input in history");
            Check(Lesson.Read().Count == 18, "legacy lessons retained");
        }
        static int Stub(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            if (!File.Exists("tutor.yml") || !args.Contains("read-only") || !args.Contains("never") || args.Last() != "-")
                return 4;
            if (!Console.In.ReadToEnd().Contains("练习测试"))
                return 5;
            Console.Write("{\"steps\":[{\"step\":\"点击设置\",\"input\":\"示例\"},{\"step\":\"查看结果\"}]}");
            return 0;
        }
        static async Task Contract()
        {
            var ct = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(12));
            var folder = Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, "fixture")).FullName;
            var stub = Path.Combine(folder, "dsh.exe");
            File.Copy(System.Reflection.Assembly.GetExecutingAssembly().Location, stub);
            var original = Environment.GetEnvironmentVariable("PATH");
            try
            {
                Environment.SetEnvironmentVariable("PATH", folder);
                Check(Engine.DshStart().FileName == stub, "isolated DSH test double selected");
                var response = Hint.Parse(await Engine.Dsh("练习测试", ct.Token, false));
                Check(response.Count == 2 && response[0].input == "示例", "mock DSH policy and UTF-8 response");
            }
            finally { Environment.SetEnvironmentVariable("PATH", original); }
            var server = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            server.Start();
            try
            {
                var url = "http://127.0.0.1:" + ((System.Net.IPEndPoint)server.LocalEndpoint).Port + "/v1";
                string sample;
                using (var sampleImage = new System.Drawing.Bitmap(144, 100))
                    sample = "data:image/png;base64," + Convert.ToBase64String(Shot.Encode(sampleImage));
                var job = Task.Run(async () =>
                {
                    for (int round = 0; round < 2; round++)
                    using (var client = await server.AcceptTcpClientAsync())
                    {
                        using (var net = client.GetStream())
                        {
                            net.ReadTimeout = 4500;
                            var header = new StringBuilder();
                            while (header.Length < 16000)
                            {
                                int b = net.ReadByte();
                                if (b < 0)
                                    throw new IOException();
                                header.Append((char)b);
                                if (header.ToString().EndsWith("\r\n\r\n"))
                                    break;
                            }
                            string h = header.ToString();
                            if (h.ToLowerInvariant().Contains("100-continue"))
                            {
                                var cont = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                                net.Write(cont, 0, cont.Length);
                            }
                            int len = int.Parse(System.Text.RegularExpressions.Regex.Match(h, @"(?i)Content-Length: (\d+)").Groups[1].Value);
                            if (len > 20000)
                                throw new IOException();
                            var bytes = new BinaryReader(net).ReadBytes(len);
                            if (!h.StartsWith("POST /v1/chat/completions ") || !h.Contains("Bearer fake-only") || !Encoding.UTF8.GetString(bytes).Contains("demo-141"))
                                throw new Exception("request mismatch");
                            var body = Encoding.UTF8.GetString(bytes);
                            if (round == 1)
                                Check(body.Contains(sample) && body.Contains("image_url") && !body.Contains("only local test"), "only selected icon crop in vision request");
                            var reply = Encoding.UTF8.GetBytes("{\"choices\":[{\"message\":{\"content\":\"1. 选择主题\\n2. 选择浅色\"}}]}");
                            var top = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nConnection: close\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: " + reply.Length + "\r\n\r\n");
                            net.Write(top, 0, top.Length);
                            net.Write(reply, 0, reply.Length);
                            net.Flush();
                        }
                    }
                });
                var result = await Engine.Api(url, "demo-141", "fake-only", "only local test", ct.Token);
                await Engine.Api(url, "demo-141", "fake-only", "icon only", ct.Token, sample);
                await job;
                Check(Hint.Parse(result).Count == 2, "loopback Chat Completions request and numbered response");
            }
            finally { server.Stop(); ct.Dispose(); }
        }
        [STAThread]
        public static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Contains("--profile"))
                return Stub(args);
            var path = Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, "Offline-" + Guid.NewGuid().ToString("N"))).FullName;
            Environment.CurrentDirectory = path;
            Data.Folder = Path.Combine(path, "User");
            try
            {
                if (args.Contains("--contract"))
                    Contract().GetAwaiter().GetResult();
                else
                    Test();
                Console.WriteLine("Passed " + n);
                return 0;
            }
            catch (Exception e) { Console.WriteLine(e); return 1; }
        }
    }
}
