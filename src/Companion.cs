using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using static Study.UI;
using static Study.Engine;
using RectD = System.Drawing.Rectangle;
using AR = System.Windows.Automation;
namespace Study
{
    internal sealed partial class Companion : Window
    {
        readonly Trip trip;
        readonly Action<string> voice;
        readonly Action ask;
        readonly bool narrate;
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(530) };
        Marker frame;
        TextBlock state;
        bool ended, paused, busy, checking, mini, left; readonly bool auto;
        Window editor;
        Task<List<Item>> scanning;
        IntPtr scanningWindow;
        int scanningStamp;
        DateTime lastScan;
        public Companion(LessonFiles f, Turn t, Shot s, Item first, bool speak, Action save, Action<string> read, Action help, bool automatic = true)
        {
            auto = automatic;
            trip = new Trip(f, t, s, first, save);
            voice = read;
            ask = help;
            narrate = speak;
            Title = "知径 · 随行教练";
            Topmost = true;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.None;
            WindowStartupLocation = WindowStartupLocation.Manual;
            SizeToContent = SizeToContent.Height;
            Background = C(white);
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontSize = 14;
            UseLayoutRounding = true;
            timer.Tick += async (o, e) => await Tick();
            Closing += (o, e) => { if (editor != null) { editor.Close(); if (editor != null) e.Cancel = true; } };
            Closed += (o, e) => { ended = true; DropPreview(); question?.Cancel(); question = null; timer.Stop(); trip.Suspend(); frame?.Close(); editor?.Close(); if (narrate) voice(""); };
            PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) Close(); };
            Place();
            Render();
        }
        internal void UseOffice(OfficeLesson f)
        {
            office = f;
            Render();
        }
        public void Begin()
        {
            if (!trip.IsAi && trip.Current.key == "web")
            {
                OpenWeb();
            }
            else if (trip.IsAi && IsWindow(trip.screen.H) && Pid(trip.screen.H) == trip.screen.ProcessId)
            {
                FocusTarget(trip.screen.H);
                DockScreen(trip.screen.H);
            }
            EnableExplore();
            timer.Start();
            if (narrate)
                voice(trip.Current.action);
        }
        void Place()
        {
            var a = SystemParameters.WorkArea;
            Width = Math.Min(372, a.Width - 14);
            MaxHeight = a.Height - 30;
            Left = left ? a.Left + 14 : a.Right - Width - 14;
            Top = a.Top + 16;
        }
        void HideFrame()
        {
            if (frame != null && frame.Visible)
                frame.Hide();
        }
        void Mark(RectD r)
        {
            if (r.Width < 4 || r.Height < 4)
            {
                HideFrame();
                return;
            }
            var here = Box(new WindowInteropHelper(this).Handle);
            if (here.IntersectsWith(r))
            {
                HideFrame();
                return;
            }
            if (frame == null)
                frame = new Marker();
            frame.MoveTo(r);
            if (!frame.Visible)
                frame.Show();
        }
        void Status(string msg, bool warn = false)
        {
            if (ended || state == null)
                return;
            if (DateTime.UtcNow < explainUntil) { msg = explanation; warn = false; }
            state.Text = msg;
            state.Foreground = C(warn ? orange : accent);
        }
        void Render()
        {
            var t = trip;
            var content = Card(t, paused, mini, (name) => Act(name), out state, office != null);
            var drag = (Border)content.Tag;
            drag.MouseLeftButtonDown += (o, e) => { if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed) try { DragMove(); } catch { } };
            var scroll = Scroll(content);
            scroll.MaxHeight = MaxHeight - 4;
            Content = Panel(scroll, white, 0, 0);
            if (t.Feedback != "")
                Status(t.Feedback, true);
        }
        internal static FrameworkElement Card(Trip trip, bool paused, bool mini, Action<string> act, out TextBlock status, bool savedFile = false)
        {
            var t = trip;
            var u = t.Current;
            Button ActionButton(string label, string cmd, bool main = false) => B(label, () => act(cmd), main);
            Button Tool(string title, string cmd) => Gap(B(title, () => act(cmd), false, null, dark, "#CEEFE0"), 1);
            var move = Panel(Row(Gap(Icon("\uE700", 14, "#80D4B3"), 0, 0, 8), T("知径陪练", 14, white, true)), dark, 5, 0, false);
            move.Cursor = Cursors.SizeAll;
            var header = Panel(Split(move, Row(Tool(mini ? "展开" : "收起", "size"), Tool("换边", "side"), Tool("关闭", "exit")), 0, -1, 2), dark, 8, 0, false);
            var progress = new Grid { Height = 4, Background = C("#DAEAE2") };
            double pct = t.Done ? 1 : (double)t.Index / t.Count;
            progress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(pct, GridUnitType.Star) });
            progress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - pct, GridUnitType.Star) });
            progress.Children.Add(new Border { Background = C("#24AE7D") });
            var box = Stack(header, progress);
            box.Background = C(white);
            box.Tag = move;
            string title = t.IsAi ? Cut(t.turn.question, 20) : t.file.course.name;
            var step = Badge((t.Done ? "完成" : (t.Index + 1) + " / " + t.Count), pale, accent);
            var body = Stack(Split(T(title, 13, muted, true), step, 0, -1));
            box.Children.Add(Gap(body, 17, 14, 17, 14));
            status = T(paused ? "已暂停检查" : t.IsAi ? "就绪，等待原窗口" : u.key == "web" ? "等待你操作练习页" : u.key == "edit" || u.key == "change" ? "等你保存文件…" : "点击运行，检查结果。", 13, accent, true);
            if (mini)
            {
                body.Children.Add(Gap(T(Cut(u.action, 62), 14, ink, true), 0, 9));
                body.Children.Add(status);
                return box;
            }
            if (t.Done)
            {
                body.Children.Add(Gap(Split(Art(t.IsAi ? 2 : t.file.course.art, 65), Stack(T("任务完成", 22, ink, true), T(t.LastNote, 13, muted)), 65, 0), 0, 19, 0, 12));
                if (t.Output != "")
                    body.Children.Add(Panel(Stack(T("运行结果", 12, "#9DDFC9"), T(t.Output, 20, white, true)), dark, 15, 12, false));
                body.Children.Add(Gap(T(t.IsAi ? "不看提示，试着再做一次。" : t.file.course.id == Orientation.Id ? "回到工作台，点「带我操作」→「真实窗口跟练」。换到别的软件时，按 Ctrl + Alt + F8 搜索功能名。" : t.file.course.Web ? "你刚刚修复了读取路径，并用四个样例验证了结果。想一想，如果 data 也可能为空，该在哪里加 ?. ？" : "你已经亲手写下、保存并运行了 Python。试试合上提示，再独立完成一次。", 14, muted), 0, 14, 0, 16));
                var last = new Expander { Header = T("回看最后一步", 14, accent, true), Content = Gap(Stack(T(u.action, 14, ink, true, 6), T(u.check, 14, muted)), 5, 9, 0, 8) };
                body.Children.Add(Gap(last, 0, 0, 0, 14));
                body.Children.Add(Row(ActionButton("返回知径", "exit", true)));
                return box;
            }
            if (!t.IsAi)
                body.Children.Add(Gap(T(u.title, 21, ink, true), 0, 12, 0, 4));
            body.Children.Add(Gap(TutorText.Rich(u.action, 15, t.IsAi), 0, 6, 0, 10));
            if (savedFile)
                body.Children.Add(Gap(T("做完请按 Ctrl+S，自动核对专属文件。", 13, accent, true), 0, 0, 0, 9));
            if (u.code != "")
            {
                var val = T(u.code, 15, "#E1FBEF", true);
                val.FontFamily = new FontFamily("Consolas, Microsoft YaHei UI");
                var copy = Gap(B("复制", () => Copy(u.code), false, null, "#27594C", white), 0);
                body.Children.Add(Gap(Panel(Split(val, copy, 0, -1, 5), dark, 10, 12, false), 0, 0, 0, 12));
            }
            if (Orientation.IsLive(t))
                body.Children.Add(Orientation.Map(t.Index));
            body.Children.Add(Panel(Stack(T("做对后你会看到", 12, accent, true, 4), T(u.check, 14, ink)), paper, 12, 10, false));
            if (t.Output != "")
                body.Children.Add(Gap(Panel(T("上次输出   " + t.Output, 14, ink, true), "#FFF4E2", 11, 10, false), 0, 9));
            var why = new Expander { Header = T("为什么这样做？", 13, accent, true), Content = Gap(TutorText.Rich(u.why, 14), 6, 8, 6, 4) };
            var stuck = new Expander
            {
                Header = T("我卡住了", 13, accent, true),
                Content = Gap(Stack(T(u.help, 14, ink, false, 6),
             t.IsAi ? (t.Local ? null : ActionButton("带着这一步追问", "ask")) : u.key == "web" && !t.file.course.Web ? ActionButton("直接进入代码练习", "skip") : null), 6, 8, 6, 5)
            };
            if (!String.IsNullOrWhiteSpace(u.why))
                body.Children.Add(Gap(why, 0, 12));
            body.Children.Add(Gap(stuck, 0, 10));
            var route = new Expander { Header = T("查看全部 " + t.Count + " 步", 13, accent, true) };
            route.Expanded += (o, e) =>
            {
                if (route.Content == null)
                {
                    var lines = Stack();
                    for (int j = 0; j < t.Count; j++)
                    {
                        bool current = j == t.Index;
                        string task = t.IsAi ? t.turn.steps[j].step : t.file.course.steps[j].title;
                        lines.Children.Add(Gap(T((j < t.Index ? "✓ " : current ? "▶ " : (j + 1) + "   ") + task, 13, current ? accent : ink, current), 6, 6, 0, 2));
                    }
                    route.Content = lines;
                }
            };
            body.Children.Add(Gap(route, 0, 10));
            body.Children.Add(Gap(status, 0, 13, 0, 13));
            if (!paused)
            {
                var actions = Row();
                if (t.IsAi)
                {
                    if (!savedFile)
                        actions.Children.Add(ActionButton("我已完成这一步", "next", true));
                    else
                        actions.Children.Add(ActionButton("立即检查", "verify", true));
                    actions.Children.Add(ActionButton("校准位置", "pin"));
                }
                else if (u.key == "web")
                    actions.Children.Add(ActionButton("打开练习页", "web", true));
                else
                {
                    bool run = u.key == "run" || u.key == "again" || u.key == "bug";
                    if (run)
                        actions.Children.Add(ActionButton("运行并检查", "run", true));
                    actions.Children.Add(ActionButton("打开 VS Code", "code", !run));
                    actions.Children.Add(ActionButton("内置编辑器", "edit"));
                }
                if (t.IsAi)
                    actions.Children.Add(ActionButton("自由探索", "explore"));
                body.Children.Add(actions);
            }
            if (t.IsAi && !paused)
                body.Children.Add(T("指向图标按 F2 看讲解，或点自由探索连续查看。", 12, muted, false, 5));
            var tools = Row(ActionButton(paused ? "继续" : "暂停", "pause", paused), ActionButton("问 AI", "question"), ActionButton("朗读", "voice"));
            if (t.Index > 0)
                tools.Children.Add(ActionButton("上一步", "back"));
            body.Children.Add(tools);
            if (!t.IsAi && u.key != "web")
                body.Children.Add(Gap(T("只检查练习文件  ·  " + Path.GetFileName(t.file.Script), 11, muted), 0, 4));
            else
                body.Children.Add(T("切到其他窗口会停止标注  ·  Ctrl + Alt + F7 退出", 11, muted));
            return box;
        }
        void UpdateStep()
        {
            HideFrame();
            DropPreview();
            scanning = null;
            spot = null;
            samples = null;
            Render();
            if (!trip.Done && narrate)
                voice(trip.Current.action);
        }
        async void Act(string cmd)
        {
            if (ended)
                return;
            if (cmd == "exit")
            {
                Close();
                return;
            }
            if (cmd == "size")
            {
                mini = !mini;
                Render();
                return;
            }
            if (cmd == "side")
            {
                left = !left;
                if (trip.IsAi)
                    DockScreen(trip.screen.H);
                else
                    Place();
                return;
            }
            if (busy)
            {
                Status("正在检查，请稍候。");
                return;
            }
            try
            {
                switch (cmd)
                {
                    case "explore":
                        paused = true;
                        BindKey(false);
                        trip.Suspend();
                        HideFrame();
                        explainUntil = DateTime.MinValue;
                        FloatingExplorer.Start(this, () =>
                        {
                            if (ended) return;
                            paused = false;
                            UpdateStep();
                            if (trip.screen.Current) FocusTarget(trip.screen.H);
                        });
                        break;
                    case "verify":
                        lastOffice = DateTime.MinValue;
                        if (trip.screen.Current)
                            FocusTarget(trip.screen.H);
                        break;
                    case "pin":
                        ChoosePin();
                        break;
                    case "question":
                        AskInline();
                        break;
                    case "voice":
                        voice(trip.Current.action + "。" + trip.Current.check);
                        break;
                    case "pause":
                        paused = !paused;
                        trip.Suspend();
                        UpdateStep();
                        if (!paused && trip.IsAi && trip.screen.Current)
                            FocusTarget(trip.screen.H);
                        break;
                    case "back":
                        paused = true;
                        trip.Back();
                        UpdateStep();
                        Status("正在回看。点「继续」恢复自动检查。");
                        break;
                    case "ask":
                        Close();
                        ask();
                        break;
                    case "web":
                        OpenWeb();
                        break;
                    case "skip":
                    case "next":
                        trip.Next("由你确认");
                        UpdateStep();
                        if (trip.IsAi && !trip.Done && trip.screen.Current)
                            FocusTarget(trip.screen.H);
                        break;
                    case "code":
                        var open = OpenWindows().Where(x => String.Equals(x.Item3, "Code", StringComparison.OrdinalIgnoreCase) && LessonEditor.PracticeTitle(x.Item4, Path.GetFileName(trip.file.Script))).ToList();
                        if (open.Count == 1)
                            FocusTarget(open[0].Item1);
                        else
                            trip.file.OpenCode();
                        Status("请在练习文件中输入代码，再按 Ctrl+S。");
                        break;
                    case "edit":
                        Edit();
                        break;
                    case "run":
                        busy = true;
                        Status("正在核对代码并运行 Python…");
                        if (await trip.Execute())
                        {
                            if (!ended)
                                UpdateStep();
                        }
                        else
                            Status(trip.Feedback, true);
                        break;
                }
            }
            catch (Exception e) { Status(Cut(e.Message, 150), true); }
            finally { busy = false; }
        }
        void OpenWeb()
        {
            try
            {
                trip.file.OpenPage();
                Status("请切到刚打开的练习页。");
            }
            catch { Status("练习页打不开，请检查默认浏览器。", true); }
        }
        void Edit()
        {
            if (editor != null)
            {
                editor.Activate();
                return;
            }
            var f = trip.file;
            var original = f.Read();
            var edit = Input(original, 200, true);
            edit.FontSize = 17;
            edit.FontFamily = new FontFamily("Consolas, Microsoft YaHei UI");
            edit.MaxLength = 1600;
            var feedback = T("按 Ctrl + S 保存。只运行本课范围内的代码。", 13, muted);
            var win = editor = new Window { Title = "知径编辑器 · " + Path.GetFileName(f.Script), Height = 400, Width = Math.Min(520, SystemParameters.WorkArea.Width * .55), Background = C(paper), FontFamily = FontFamily, WindowStartupLocation = WindowStartupLocation.CenterScreen };
            void Save()
            {
                try
                {
                    f.Update(original, edit.Text);
                    original = edit.Text;
                    feedback.Text = "保存成功。回到小教练查看下一步。";
                }
                catch (Exception ex) { feedback.Text = Cut(ex.Message, 120); }
            }
            win.Content = Scroll(Gap(Stack(T("我的练习文件", 19, ink, true, 10), edit, Gap(feedback, 0, 9, 0, 9), Row(B("保存   Ctrl + S", Save, true), B("关闭", win.Close))), 20, 20, 20, 16));
            win.PreviewKeyDown += (o, e) => { if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control) { Save(); e.Handled = true; } };
            win.Closing += (o, e) => { if (edit.Text != original && MessageBox.Show(win, "还有未保存的修改，放弃并关闭吗？", "知径编辑器", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK) e.Cancel = true; };
            win.Closed += (o, e) => editor = null;
            win.Show();
            edit.Focus();
            edit.CaretIndex = edit.Text.Length;
        }
        async Task Tick()
        {
            RefreshKey();
            if (checking || ended || paused || busy || trip.Done)
                return;
            checking = true;
            try
            {
                var k = trip.Current.key;
                var fg = GetForegroundWindow();
                if (k == "edit" || k == "change")
                {
                    if (trip.CheckSource(trip.file.Read()))
                    {
                        UpdateStep();
                        return;
                    }
                    ShowFileTarget(fg);
                    string msg = trip.Feedback;
                    Status(msg == "" ? "等待 Ctrl + S 保存，保存后自动检查。" : msg, msg != "");
                    return;
                }
                if (k != "web" && k != "ai")
                    return;
                int stamp = trip.epoch;
                if (DrawPreview(fg))
                    return;
                if (fg == IntPtr.Zero || fg == new WindowInteropHelper(this).Handle)
                {
                    HideFrame();
                    if (trip.IsAi && (trip.baseline != null || scanning != null))
                    {
                        trip.Suspend();
                        scanning = null;
                    }
                    return;
                }
                if (trip.IsAi)
                {
                    if (!trip.screen.Current || fg != trip.screen.H)
                    {
                        samples = null;
                        HideFrame();
                        if (trip.baseline != null || scanning != null)
                        {
                            trip.Suspend();
                            scanning = null;
                        }
                        Status("已暂停标注，请回到 " + trip.screen.Program + " 的原窗口。");
                        return;
                    }
                }
                else
                {
                    string title = WindowTitle(fg);
                    int n = trip.file.PageIndex(title);
                    if (n < 0)
                    {
                        HideFrame();
                        Status("等待练习网页，请点「打开练习页」。");
                        return;
                    }
                    if (trip.CheckPage(title))
                    {
                        UpdateStep();
                        return;
                    }
                    if (n != trip.Index)
                    {
                        HideFrame();
                        Status(n < trip.Index ? "请先按照网页提示做到当前步骤。" : "页面步骤不一致。请重新打开练习页，按顺序操作。", true);
                        return;
                    }
                }
                if (office != null && await InspectOffice(fg, stamp))
                    return;
                if (scanning != null && !scanning.IsCompleted)
                {
                    if ((DateTime.UtcNow - lastScan).TotalSeconds > 3)
                    {
                        HideFrame();
                        scanning = null;
                        trip.Suspend();
                        paused = true;
                        Render();
                        Status("读取超时，已暂停。请检查原软件，点「继续」重试。", true);
                    }
                    return;
                }
                if (scanning == null || scanningWindow != fg || scanningStamp != stamp || scanning.IsFaulted)
                {
                    lastScan = DateTime.UtcNow;
                    scanningWindow = fg;
                    scanningStamp = stamp;
                    scanning = Task.Run(() => Scan(fg, 1600));
                }
                var scan = scanning;
                if (await Task.WhenAny(scan, Task.Delay(360)) != scan)
                    return;
                var items = await scan;
                scanning = null;
                if (ended || paused || stamp != trip.epoch || GetForegroundWindow() != fg)
                {
                    HideFrame();
                    if (!ended && GetForegroundWindow() != fg)
                        trip.Suspend();
                    return;
                }
                if (trip.IsAi)
                {
                    if (!trip.screen.Current)
                    {
                        HideFrame();
                        trip.Suspend();
                        return;
                    }
                    samples = items;
                }
                var item = trip.Candidate(items);
                if (item != null)
                {
                    var here = Box(new WindowInteropHelper(this).Handle);
                    if (here.IntersectsWith(item.box) && item.box.Width < here.Width * 1.3)
                    {
                        HideFrame();
                        left = !left;
                        if (trip.IsAi)
                            DockScreen(trip.screen.H);
                        else
                            Place();
                    }
                }
                bool pointed = item != null && OnTop(fg, item.box);
                if (office != null)
                {
                    if (pointed)
                        Mark(item.box);
                    else
                        HideFrame();
                    Status(level < 0 ? "请按 Ctrl+S 保存。" : office.Feedback(level));
                    return;
                }
                if (trip.IsAi && trip.screen.Current && trip.Observe(items, pointed, auto))
                {
                    UpdateStep();
                    return;
                }
                if (!pointed)
                {
                    HideFrame();
                    Status(trip.CanCheck ? "正在等待目标状态改变，也可手动确认。" : trip.IsAi ? string.IsNullOrEmpty(trip.Target) ? "按上面的提示操作，核对结果后请手动确认。" : "无法唯一定位，请校准位置或手动确认。" : "请按网页上的文字操作，完成后会自动检查。");
                }
                else
                {
                    Mark(item.box);
                    Status((trip.CanCheck || !trip.IsAi ? "检测到变化后自动继续" : "做完请手动确认") + "  ·  " + Cut(item.name, 22));
                }
            }
            catch (Exception e) { HideFrame(); Status(e is FileNotFoundException ? "文件被移动了，请回到任务路线重新开始。" : "暂时无法核对。请检查文件是否已保存，或暂停再继续。", true); }
            finally { checking = false; }
        }
    }
}
