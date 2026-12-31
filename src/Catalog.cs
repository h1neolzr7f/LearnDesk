using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using static Study.Engine;
using static Study.UI;
namespace Study
{
    internal partial class Main
    {
        int section;
        string trackId = "orient-live";
        void ShowTrack(Track x)
        {
            section = x.id.StartsWith("my-") ? 2 : 1;
            trackId = x.id;
            Go(6);
        }
        FrameworkElement Courses()
        {
            var head = Heading("任务路线", "先看完整路线，再到原窗口跟练。每一步都写明做什么、怎样确认。");
            var tabs = Row();
            string[] labels = { "入门实操   " + Course.All.Length, "软件带练   " + Track.Built.Length, "我的任务   " + data.tracks.Count };
            for (int i = 0; i < 3; i++)
            {
                int j = i;
                tabs.Children.Add(B(labels[i], () => { section = j; Go(6); }, section == i));
            }
            tabs.Children.Add(B("＋  自建任务", () => EditTrack()));
            return Stack(head, Gap(tabs, 0, 0, 0, 9), section == 0 ? BasicRoutes() : TracksView());
        }
        FrameworkElement TracksView()
        {
            var seq = section == 1 ? Track.Built : data.tracks.ToArray();
            if (seq.Length == 0)
                return Panel(Stack(Art(1, 90), T("把一套操作保存下来", 18, ink, true, 10), T("把操作和完成标志逐步写下，或从 AI 回复中点「存为任务」。以后选择窗口就能再次跟练。", 14, muted, false, 16), Row(B("写下第一条任务", () => EditTrack(), true))));
            var t = seq.FirstOrDefault(x => x.id == trackId) ?? seq[0];
            var left = Stack();
            var filter = Input();
            filter.ToolTip = "输入软件名、操作或关键词";
            void List()
            {
                left.Children.Clear();
                foreach (var x in seq.Where(x => Lookup.Normalize(x.name + x.app + x.keywords + x.process).Contains(Lookup.Normalize(filter.Text))))
                {
                    var b = B(x.name, () => ShowTrack(x), false, null, x == t ? pale : white);
                    b.Padding = new Thickness(10);
                    b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                    b.Content = Stack(T(x.name, 14, x == t ? accent : ink, true), T(x.app + "  ·  " + x.steps.Count + " 步" + (data.progress.ContainsKey(x.id) && data.progress[x.id] == x.steps.Count ? "  ✓" : ""), 12, muted));
                    left.Children.Add(Gap(b, 0, 0, 0, 4));
                    if (x == t)
                        b.Loaded += (o, e) => b.BringIntoView();
                }
                if (left.Children.Count == 0)
                    left.Children.Add(T("没有找到。换个词或自建任务。", 13, muted));
            }
            filter.TextChanged += (o, e) => List();
            List();
            var ls = Scroll(left);
            ls.MaxHeight = Math.Max(240, ActualHeight - 395);
            var col = Panel(Stack(T("搜索软件或任务", 14, ink, true, 6), Gap(filter, 0, 0, 0, 9), ls), white, 12);
            col.VerticalAlignment = VerticalAlignment.Top;
            int pos = data.progress.TryGetValue(t.id, out int v) ? Math.Max(0, Math.Min(v, t.steps.Count)) : 0;
            bool done = pos == t.steps.Count;
            var actions = Row(B(OfficeLesson.Ext(t.id) != "" ? "普通窗口提示" : done ? "再练一次" : pos > 0 ? "继续第 " + (pos + 1) + " 步" : "选择窗口开始", () => Launch(t, done ? 0 : pos), OfficeLesson.Ext(t.id) == ""));
            if (pos > 0 && !done)
                actions.Children.Add(B("重新开始", () => Launch(t, 0)));
            if (section == 2)
            {
                actions.Children.Add(B("编辑", () => EditTrack(t)));
                actions.Children.Add(B("删除", () => { if (Confirm("删除这个任务和进度？")) { data.tracks.Remove(t); data.progress.Remove(t.id); Save(); Go(6); } }));
            }
            FrameworkElement practice = null;
            int displayPos = pos;
            if (OfficeLesson.Ext(t.id) != "")
            {
                var file = Exercise(t);
                int progress = data.progress.TryGetValue("file-" + t.id, out var saved) ? saved : 0;
                if (file != null)
                    displayPos = progress;
                practice = Gap(Panel(Stack(T("保存后自动检查", 14, accent, true, 3),
                 T("先点「新建专属练习」，再回来点「跟练专属文件」选择窗口。每步按 Ctrl+S。不读取其他文档。", 13, ink, false, 6),
                 file == null ? null : T(System.IO.Path.GetFileName(file.path) + (progress == t.steps.Count ? "  ·  已完成" : "  ·  第 " + (progress + 1) + " 步"), 12, muted, false, 6),
                 Row(file != null && progress < t.steps.Count ? B("跟练专属文件", () => Launch(t, progress, true), true) : null, B("新建专属练习", () => CreateOffice(t), file == null || progress == t.steps.Count), file == null ? null : B("复制文件路径", () => Copy(file.path)))), pale, 12), 0, 0, 0, 9);
            }
            var detail = Stack(Split(Stack(T(t.name, 21, ink, true, 5), T(t.app + "   /   " + t.steps.Count + " 步", 13, accent, true)), Art(0, 52), 0, 52),
             Gap(T(practice == null ? t.prep : "自动检查请使用下方专属文件。手动核对可用自己的空白文档。", 14, ink), 0, 12, 0, 12), practice, actions, Gap(T(Exercise(t) != null ? "下方进度为专属文件进度。普通窗口提示单独记录。" : "默认只读取窗口控件。可核对的变化会自动推进。", 12, muted), 0, 5, 0, 10),
             Road(t.steps.Select(x => new Hint { step = x.step, why = string.Join("\n", new[] { x.input, x.why }.Where(s => !string.IsNullOrWhiteSpace(s))), check = x.check + "    ·    " + (practice != null ? "专属文件可核对" : x.verify == "manual" ? "自己核对" : "可检测控件变化") }), displayPos, displayPos == t.steps.Count));
            return Split(col, Panel(detail), 224, 0, 16);
        }
        OfficeLesson Exercise(Track t)
        {
            if (OfficeLesson.Ext(t.id) == "" || !data.exercises.TryGetValue(t.id, out string key) || !Guid.TryParseExact(key, "N", out _))
                return null;
            var f = new OfficeLesson(t.id, key);
            return System.IO.File.Exists(f.path) ? f : null;
        }
        void CreateOffice(Track t)
        {
            try
            {
                var f = OfficeLesson.Create(t.id);
                data.exercises[t.id] = f.token;
                data.progress.Remove("file-" + t.id);
                Save();
                Go(6);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(f.path) { UseShellExecute = true });
                Say("专属文件已创建。打开后，请回来点「跟练专属文件」。");
            }
            catch { Say("请检查本机办公软件与目录权限。文件已生成时，可复制路径后手动打开。"); }
        }
        void Launch(Track t, int position, bool verifyFile = false)
        {
            if (Busy || asking || !StopGuide())
                return;
            Tuple<IntPtr, int, string, string> selected = null;
            var practice = verifyFile ? Exercise(t) : null;
            if (verifyFile && practice == null)
            {
                Say("未找到练习文件，请新建专属练习。");
                return;
            }
            var list = Stack();
            var rows = OpenWindows().Where(x => t.Accept(x.Item3) && (practice == null || practice.Matches(x.Item4))).ToList();
            foreach (var r in rows)
            {
                var b = B((practice != null && practice.Matches(r.Item4) ? "保存检查   ·   " : "窗口提示   ·   ") + r.Item3 + "   ·   " + Cut(r.Item4, 36), () => { selected = r; Window.GetWindow(list).DialogResult = true; });
                b.HorizontalContentAlignment = HorizontalAlignment.Left;
                list.Children.Add(b);
            }
            if (rows.Count == 0)
            {
                Say(verifyFile ? "请打开专属文件后重试。窗口标题不匹配时可用普通窗口提示。" : "没有找到 " + t.app + " 窗口。请先打开对应软件，再点击开始。");
                return;
            }
            if (!Dialogue("选择练习窗口", Stack(T(verifyFile ? "每步完成后按 Ctrl+S 保存。" : t.prep, 14, ink, true, 9), T(verifyFile ? "核对当前专属文件。请勿另存为副本。" : "只查控件。请自己操作，切换窗口时暂停标注。", 13, muted, false, 13), list), "返回") || selected == null)
                return;
            var h = selected.Item1;
            if (!IsWindow(h) || Pid(h) != selected.Item2 || WindowTitle(h) != selected.Item4 || !t.Accept(App(h)))
            {
                Say("窗口发生变化，请重新选择。");
                return;
            }
            if (t.id == "tab" && position > 0 && !Confirm("重新打开后无法确认上次的标签身份，剩余步骤需手动确认。点取消可返回选择重新开始。"))
                return;
            var screen = new Shot { H = h, ProcessId = selected.Item2, Program = selected.Item3 };
            var turn = new Turn { local = true, question = t.name, index = position, steps = t.steps };
            Action record = () => { data.progress[(verifyFile ? "file-" : "") + t.id] = turn.done ? t.steps.Count : turn.index; Save(); };
            companion = new Companion(null, turn, screen, null, data.read, record, Speak, () => { }, data.auto);
            if (practice != null && practice.Matches(selected.Item4))
                companion.UseOffice(practice);
            record();
            ShowCoach();
        }
        void EditTrack(Track old = null, Turn from = null)
        {
            var name = Input(old?.name ?? Cut(from?.question, 55));
            name.MaxLength = 64;
            var form = Stack();
            var note = T("", 13, orange);
            var lines = new List<Func<Hint>>();
            void Add(Hint src = null)
            {
                if (lines.Count == 15)
                {
                    note.Text = "每个任务最多 15 步。";
                    return;
                }
                var action = Input(src?.step, 60, true);
                var code = Input(src?.input, 54, true);
                var why = Input(src?.why, 54, true);
                var help = Input(src?.help, 54, true);
                var result = Input(src?.check, 54, true);
                var label = Input(src?.find);
                var evidence = Input(src?.evidence);
                code.MaxLength = 600;
                why.MaxLength = 1500;
                help.MaxLength = 300;
                action.MaxLength = 1000;
                result.MaxLength = 500;
                label.MaxLength = evidence.MaxLength = 90;
                var modes = new[] { "manual", "visible", "selected", "on", "off", "enabled", "expanded" };
                int mode = Math.Max(0, Array.IndexOf(modes, src?.verify));
                var pick = Combo(new[] { "手动确认", "新出现", "被选中", "已勾选", "取消勾选", "变为可用", "已展开" }, mode, i => mode = i);
                var row = Panel(Stack(T("操作，例如「点左侧的搜索」", 13, ink, true, 3), action, T("完成标志，例如「看到搜索面板」", 13, ink, true, 3), result,
                 Gap(T("按钮原名（可选，留空时只给文字提示）", 12, muted), 0, 7), label,
                 Gap(T("验证方式和要观察的控件原名", 12, muted), 0, 8), Split(pick, evidence, 155, 0), new Expander { Header = "输入示例、原理和提示（可选）", Content = Stack(T("示例"), code, T("原理"), why, T("卡住时"), help) }), paper, 12);
                Func<Hint> get = () => new Hint { step = action.Text.Trim(), check = result.Text.Trim(), find = label.Text.Trim(), evidence = evidence.Text.Trim(), verify = modes[mode], input = code.Text.TrimEnd(), why = why.Text.Trim(), help = help.Text.Trim() };
                lines.Add(get);
                var block = Stack(row);
                block.Children.Add(Gap(B("移除这一步", () => { form.Children.Remove(block); lines.Remove(get); }), 0, 4, 0, 10));
                form.Children.Add(block);
            }
            if (old != null || from != null)
            {
                foreach (var x in old?.steps ?? from.steps)
                    Add(x);
            }
            else
                Add();
            var route = new Track { name = "", id = old?.id ?? "my-" + Guid.NewGuid().ToString("N"), app = "自选窗口", prep = "选择合适的练习窗口，逐步核对结果。" };
            if (!Dialogue("我的任务", Stack(T("任务名", 14, ink, true, 5), name, Gap(T("按顺序填写。只保存在本机，不要写入密码或个人资料。", 13, muted), 0, 7, 0, 10), form, B("＋  添加下一步", () => Add()), note), "保存任务", () =>
            {
                route.name = name.Text.Trim();
                route.steps = lines.Select(f => f()).ToList();
                if (!route.Valid() || route.steps.Any(x => x.verify != "manual" && (x.find == "" || x.evidence == "")))
                {
                    note.Text = "请填任务名和每一步的操作、完成标志。自动验证还需填两处控件名称。";
                    return false;
                }
                return true;
            }))
                return;
            if (old != null)
                data.tracks.Remove(old);
            data.tracks.Insert(0, route);
            data.progress.Remove(route.id);
            Save();
            ShowTrack(route);
        }
    }
}
