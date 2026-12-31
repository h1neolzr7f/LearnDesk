using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
using System.Threading.Tasks;
using static Study.UI;
using static Study.Engine;
namespace Study
{
    internal partial class Main
    {
        string chosen = Orientation.Id;
        Companion companion; bool shuttingCoach;
        internal Bookmark Mark(Course c) => data.routes.LastOrDefault(x => x != null && x.id == c.id && Guid.TryParseExact(x.dir, "N", out _) && x.position >= 0 && x.position < c.steps.Length);
        void SelectCourse(string id)
        {
            chosen = id;
            section = 0;
            Go(6);
        }
        FrameworkElement Dashboard()
        {
            var intro = Course.Get(Orientation.Id);
            var hero = Stack(T("第一课    /    VS Code    ·    3 分钟", 13, accent, true, 8),
                T("跟着橙框，认识新软件", 25, dark, true, 5),
                T("从文件树到调试控制台，六步找到常用入口。", 14, "#315B50", false, 15),
                Row(Gap(B(Mark(intro)?.done == true ? "重温第一课" : "开始图标练习", () => StartMission(intro, true), true, "\uE768"), 0)));
            hero.HorizontalAlignment = HorizontalAlignment.Left;
            var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(-6, 0, -6, 0) };
            string[] title = { "认识软件", "自由探索", "带我操作" };
            string[] sub = { "看懂窗口分区和常用工具。", "悬停在图标上，了解用途。", "选个目标，跟着步骤操作。" };
            int[] art = { 1, 0, 2 };
            for (int j = 0; j < 3; j++)
            {
                int i = j;
                var card = Gap(B(title[i], () =>
                {
                    if (i == 0) ChooseTarget(true);
                    else if (i == 1) { if (StopGuide()) FloatingExplorer.Start(this); }
                    else { showCoach = true; Go(0); composer?.Focus(); }
                }), 6, 0, 6);
                card.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                card.VerticalAlignment = VerticalAlignment.Stretch;
                card.Padding = new Thickness(16, 16, 16, 18);
                var drawing = Art(art[i], 76);
                drawing.HorizontalAlignment = HorizontalAlignment.Left;
                card.Content = Stack(Split(drawing, Icon("\uE72A", 16), 0, -1), Gap(T(title[i], 19, ink, true, 5), 0, 11), T(sub[i], 14, muted));
                grid.Children.Add(card);
            }
            var recent = data.routes.LastOrDefault(r => r != null && !r.done && Course.Get(r.id) != null);
            var links = Row();
            if (recent != null)
                links.Children.Add(B("继续 · " + Cut(Course.Get(recent.id).name, 12), () => SelectCourse(recent.id)));
            if (shot != null || draft != "" || doc != "" || topic.messages.Count > 0)
                links.Children.Add(B("返回提问", () => { showCoach = true; Go(0); }));
            return Stack(Banner(hero, 212), Gap(T("今天想怎么学？", 19, ink, true), 0, 21, 0, 12), grid,
                Gap(links, 0, 19), Gap(T("分区与悬停讲解默认在本机完成。需要模型时，由你确认要发送的内容。", 12, muted), 0, 7));
        }
        internal static FrameworkElement Road(IEnumerable<Hint> all, int index, bool done)
        {
            var box = Stack();
            int n = 0;
            foreach (var h in all)
            {
                bool now = n == index && !done, ok = n < index || done;
                var num = Panel(T(ok ? "✓" : (n + 1).ToString("00"), 12, now ? white : ok ? accent : muted, true), now ? accent : ok ? pale : paper, 0, 14, false);
                num.Width = num.Height = 30;
                num.HorizontalAlignment = HorizontalAlignment.Left;
                num.VerticalAlignment = VerticalAlignment.Top;
                ((TextBlock)num.Child).TextAlignment = TextAlignment.Center;
                var head = T(h.step, 15, now ? accent : ink, true, 4);
                var desc = Stack(head);
                if (!string.IsNullOrWhiteSpace(h.why))
                    desc.Children.Add(T(h.why, 13, muted, false, 4));
                if (!string.IsNullOrWhiteSpace(h.check))
                    desc.Children.Add(T("完成标志    " + h.check, 13, accent));
                box.Children.Add(Gap(Panel(Split(num, desc, 30, 0, 12), now ? "#EBF7EF" : white, 12, 12, false), 0, 0, 0, 3));
                n++;
            }
            return box;
        }
        FrameworkElement BasicRoutes()
        {
            var c = Course.Get(chosen) ?? Course.All[0];
            var saved = Mark(c);
            var pick = Stack(T("选择任务", 15, ink, true, 12));
            foreach (var x in Course.All)
            {
                var m = Mark(x);
                var b = B(x.name, () => SelectCourse(x.id), false, null, x == c ? pale : white);
                b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                b.Padding = new Thickness(11);
                if (x == c)
                    b.Loaded += (o, e) => b.BringIntoView();
                b.Content = Stack(T(x.name, 14, x == c ? accent : ink, true, 4), T(m == null ? x.steps.Length + " 步   ·   " + x.duration : m.done ? "已完成" : "上次练到第 " + (m.position + 1) + " 步", 12, muted));
                pick.Children.Add(Gap(b, 0, 0, 0, 6));
            }
            pick.Children.Add(Gap(T("更多练习", 14, muted, true), 9, 19, 0, 10));
            pick.Children.Add(B("18 节基础课", () => Go(2)));
            pick.Children.Add(B("Python 实验室", Lab));
            var right = Stack(Split(Stack(T(c.name, 21, ink, true, 4), T(c.summary, 14, muted)), Art(c.art, 61), 0, 61));
            var start = B(saved == null ? "开始跟练" : saved.done ? "新建练习" : "继续第 " + (saved.position + 1) + " 步", () => StartMission(c, saved == null || saved.done), true, "\uE768");
            right.Children.Add(Gap(Row(start, saved != null && !saved.done ? B("从头新建", () => StartMission(c, true)) : null), 0, 13));
            string info = c.Web ? "用默认浏览器打开本地练习。数据为内置样例，无需联网或安装开发环境。刷新后从头开始。" : "会新建一个练习文件。仅检查这份文件，保存后自动提示。运行时需要 Python 3。";
            if (c.id == "hello")
                info = "先在浏览器体验，再去 VS Code 或内置编辑器。" + info;
            info += " 新建不会覆盖旧文件。";
            right.Children.Add(Gap(T(info, 12, muted), 0, 3, 0, 15));
            right.Children.Add(Road(c.steps.Select(u => new Hint { step = u.title, why = u.action + (u.code == "" ? "" : "\n" + u.code), check = u.check }), saved?.position ?? 0, saved?.done ?? false));
            var scroll = Scroll(pick);
            scroll.MaxHeight = Math.Max(260, ActualHeight - 317);
            var left = Panel(scroll, white, 14);
            left.VerticalAlignment = VerticalAlignment.Top;
            return Split(left, Panel(right), 218, 0, 17);
        }
        void StartMission(Course c, bool fresh)
        {
            if (Busy || asking || !StopGuide())
                return;
            try
            {
                LessonFiles f;
                if (fresh)
                {
                    f = LessonFiles.Create(c);
                    data.routes.RemoveAll(m => m == null || m.id == c.id);
                    data.routes.Add(f.mark);
                    Save();
                }
                else
                {
                    f = new LessonFiles(c, Mark(c));
                    data.routes.Remove(f.mark);
                    data.routes.Add(f.mark);
                    Save();
                }
                companion = new Companion(f, null, null, null, data.read, OnLesson, Speak, () => { });
                ShowCoach();
            }
            catch (Exception e) { Say("无法准备练习。" + Cut(e.Message, 100)); }
        }
        void OnLesson()
        {
            if (closing)
                return;
            Save();
        }
        void ShowCoach()
        {
            var box = companion;
            box.Provider = data.api ? data.model + " · " + data.address : DshDestination;
            box.Answer = (q, ct) => data.api ? Api(data.address, data.model, keyCache, q, ct) : Task.Run(() => Dsh(q, ct, !data.isolate));
            box.Closed += (o, e) => { if (companion != box) return; companion = null; if (!closing && !shuttingCoach) { Front(); Go(page); } };
            WindowState = WindowState.Minimized;
            box.Show();
            box.Begin();
        }
        internal static string FollowUp(string before, string prompt)
        {
            if (String.IsNullOrWhiteSpace(before))
                return prompt;
            if (before.EndsWith(prompt, StringComparison.Ordinal) || before.Length + prompt.Length + 2 > 18000)
                return before;
            return before + "\r\n" + prompt;
        }
        void ContinueInPlace(Turn t)
        {
            if (Busy || asking || t.done)
                return;
            if (shot == null || !shot.Current)
            {
                ChooseTarget();
                return;
            }
            var selected = shot;
            if (t != lastBound || selected != boundShot || requestHandle != selected.H || requestPid != selected.ProcessId)
            {
                Say("原任务与当前窗口没有绑定。请带着所选按钮重新提问，或手动跟着文字操作。");
                return;
            }
            var first = t.steps[0].Resolve(sentItems, selected, sentImage);
            if (t.index == 0 && first != null && first.element == null)
            {
                Say("图像位置只能短暂提示，请自行核对并确认。");
                PointAt(first, t);
                return;
            }
            if (t.index == 0 && t.steps[0].target != 0 && first == null)
            {
                filter = t.steps[0].find ?? "";
                Go(1);
                Say("编号与当前窗口无法核对，请手动看清按钮，或重新带着选项提问。");
                return;
            }
            if (!StopGuide())
                return;
            companion = new Companion(null, t, selected, first, data.read, StoreTopic, Speak, () =>
            {
                if (closing)
                    return;
                draft = FollowUp(draft, "我在第 " + (t.index + 1) + " 步卡住了。" + Cut(t.steps[t.index].step, 140) + "。我看到的是：");
                Go(0);
                composer.Focus();
                composer.CaretIndex = draft.Length;
            }, data.auto);
            ShowCoach();
        }
    }
}
