using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Controls;
using System.Threading.Tasks;
using Microsoft.Win32;
using static Study.UI;
using static Study.Engine;
namespace Study
{
    internal static class PythonLab
    {
        public static string[] labels = { "文本重复", "整数乘法", "及格线", "累加", "切片", "函数" };
        public static string[] code = { "s = input()\nprint(s * 2)", "n = int(input())\nprint(n * 2)", "score = int(input())\nprint('pass' if score >= 60 else 'retry')", "n = int(input())\nif not 0 <= n <= 10000: raise ValueError('0 to 10000')\nprint(sum(range(n)))", "s = input()\nprint(s[1:4])", "def double(x):\n    return 2 * x\nprint(double(int(input())) + 1)" };
        public static string Exe()
        {
            foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                try
                {
                    var p = Path.Combine(folder.Trim().Trim('"'), "python.exe");
                    if (Path.IsPathRooted(p) && File.Exists(p) && !p.ToLowerInvariant().Contains("\\windowsapps\\"))
                        return p;
                }
                catch { }
            }
            throw new Exception("没找到 Python 3，请安装并加入 PATH，重新启动知径。");
        }
        public static async Task<string> Run(int i, string value)
        {
            if (i < 0 || i >= code.Length || value.Length > 128 || value.Contains("\n") || value.Contains("\r"))
                throw new Exception("只接受一行，最多 128 个字符。");
            var si = new ProcessStartInfo(Exe(), "-I -S -X utf8 -c \"" + code[i] + "\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            using (var p = Process.Start(si))
            {
                var a = p.StandardOutput.ReadToEndAsync();
                var b = p.StandardError.ReadToEndAsync();
                var bytes = Encoding.UTF8.GetBytes(value + "\n");
                p.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
                p.StandardInput.BaseStream.Close();
                if (!await Task.Run(() => p.WaitForExit(7000)))
                {
                    try
                    {
                        p.Kill();
                    }
                    catch { }
                    throw new Exception("Python 启动超时。");
                }
                return ((await a) + (await b)).TrimEnd();
            }
        }
    }
    internal partial class Main
    {
        bool labRunning;
        Window lab; IntPtr labHandle; Action setupTour; int courseIndex = -1; bool dueOnly;
        void Lab()
        {
            if (lab != null)
            {
                lab.Activate();
                return;
            }
            var l = lab = new Window { Width = 640, Height = 638, MinWidth = 430, MinHeight = 460, Title = "Python 实验室  ·  知径", FontFamily = FontFamily, Background = C(paper), WindowStartupLocation = WindowStartupLocation.CenterScreen };
            l.Closed += (o, e) => { labRunning = false; labHandle = IntPtr.Zero; lab = null; setupTour = null; stage = -1; markLab = null; };
            var lessonText = T("", 15, ink, true);
            var quit = B("退出跟练", StopTour);
            var guidebar = Gap(Panel(Split(lessonText, quit, 0, -1), "#FFF1DD", 11, 9, false), 0, 0, 0, 8);
            guidebar.Visibility = Visibility.Collapsed;
            var prog = T("", 15, "#BBFCDE");
            prog.FontFamily = new FontFamily("Consolas");
            var val = Input("21");
            val.MaxLength = 128;
            var output = Input("", 79, true);
            output.IsReadOnly = true;
            output.FontFamily = new FontFamily("Consolas");
            bool hasResult = false;
            TextBlock feedback = null;
            val.TextChanged += (o, e) => { output.Clear(); hasResult = false; if (feedback != null) feedback.Text = "输入已更新，请运行示例。"; };
            void Change(int n)
            {
                hasResult = false;
                if (feedback != null)
                    feedback.Text = "先试着预测输出，再运行。";
                prog.Text = PythonLab.code[n];
                val.Text = new[] { "21", "21", "60", "5", "ABCDE", "8" }[n];
                output.Clear();
            }
            var pick = Combo(PythonLab.labels, 0, Change);
            Change(0);
            System.Windows.Automation.AutomationProperties.SetName(pick, "选择实验");
            feedback = T("先试着预测输出，再运行。", 13, muted);
            Button run = null;
            run = B("运行示例", async () =>
            {
                labRunning = true;
                hasResult = false;
                pick.IsEnabled = run.IsEnabled = false;
                string v = val.Text;
                val.IsEnabled = false;
                try
                {
                    var a = await PythonLab.Run(pick.SelectedIndex, v);
                    if (lab != l || closing)
                        return;
                    hasResult = true;
                    output.Text = a;
                    feedback.Text = (v == "21" && a == "2121") ? "实验结果 2121" : (v == "21" && a == "42") ? "实验结果 42" : a.Contains("Traceback") ? "遇到异常。先查看最后一行，再回到对应的代码。" : "运行完毕。换一个边界输入，看看结果。";
                }
                catch (Exception ex) { if (lab != l || closing) return; feedback.Text = "实验没有完成。请检查 Python 是否正常。"; output.Text = ex.Message; }
                finally { if (lab == l && !closing) { labRunning = false; run.IsEnabled = val.IsEnabled = true; pick.IsEnabled = stage < 0 || stage >= 3; if (stage < 0) markLab?.Invoke(-1); } }
                if (lab == l && !closing)
                    LabCheck(feedback.Text);
            }, true, "\uE768");
            var reset = B("重置", () => { if (!run.IsEnabled) return; Change(pick.SelectedIndex); feedback.Text = "先试着预测输出，再运行。"; });
            var teach = B("带着结果提问", () =>
            {
                if (Busy || asking || labRunning || !run.IsEnabled)
                    return;
                if (!hasResult)
                {
                    feedback.Text = "输入或实验已改变，请先运行示例。";
                    return;
                }
                if ((draft != "" || doc != "" || shot != null || topic.messages.Count > 0) && !Confirm("将实验带到新话题？当前工作台的草稿和附件会清空。"))
                    return;
                Fresh();
                mode = 3;
                draft = "我在本机练习以下 Python 代码\n" + prog.Text + "\n输入 " + val.Text + "\n结果 " + output.Text + "\n请引导我理解原因，并出一道相似题。";
                Go(0);
                Front();
            });
            var compare = B("换成整数", () => { if (labRunning || !run.IsEnabled && stage != 1) return; pick.SelectedIndex = 1; Change(1); feedback.Text = "已切换到整数乘法"; LabCheck(feedback.Text); });
            setupTour = () => { pick.SelectedIndex = 0; Change(0); feedback.Text = "先试着预测输出，再运行。"; };
            markLab = n =>
            {
                bool active = n >= 0 && n < 3;
                guidebar.Visibility = n < 0 ? Visibility.Collapsed : Visibility.Visible;
                lessonText.Text = active ? (n + 1) + " / 3    " + Walk()[n].step : n == 3 ? "完成！21 作为文本重复为 2121，作为整数乘二得到 42。" : "";
                quit.Content = n == 3 ? "关闭提示" : "退出跟练";
                run.IsEnabled = !active || n != 1;
                compare.IsEnabled = !active || n == 1;
                val.IsReadOnly = active;
                pick.IsEnabled = reset.IsEnabled = teach.IsEnabled = !active;
                foreach (var btn in new[] { run, compare })
                {
                    bool on = active && btn.IsEnabled;
                    btn.BorderBrush = C(on ? "#EF6917" : btn == run ? accent : stroke);
                    btn.BorderThickness = new Thickness(on ? 3 : 1);
                }
                if (labRunning)
                    run.IsEnabled = compare.IsEnabled = pick.IsEnabled = reset.IsEnabled = teach.IsEnabled = false;
                if (n == 0)
                    l.Height = Math.Min(SystemParameters.WorkArea.Height, 752);
                if (active && data.read)
                    Speak(Walk()[n].step);
            };
            var heading = Stack(T("Python 实验室", 23, ink, true), T("运行内置代码，输入内容仅用作数据。", 13, muted));
            heading.VerticalAlignment = VerticalAlignment.Center;
            l.Content = Scroll(Gap(Stack(Gap(Panel(Split(Art(2, 54), heading, 54, 0, 15), white, 12, 14, false), 0, 0, 0, 12), guidebar, pick, Gap(Panel(prog, dark, 17, 12, false), 0, 14, 0, 14), T("输入一行数据", 14, ink, true, 5), val, Gap(Row(run, compare, reset, teach), 0, 13), Gap(feedback, 0, 6, 0, 9), output,
             Gap(B("体验屏幕定位   ·   找到「运行示例」", async () => { await Task.Delay(150); if (lab == l) ReadScreen(labHandle); }), 0, 14)), 23, 21, 23, 15));
            ((ScrollViewer)l.Content).Background = C(paper);
            l.Show();
            labHandle = new WindowInteropHelper(l).Handle;
        }
        FrameworkElement Library()
        {
            int done = lessons.Count(l => data.learned.Contains(l.title));
            var panel = Stack(Heading("实操课程", "离线可学   ·   " + done + " / " + lessons.Count + " 已答对随堂题", Row(B("跟练第一课", StartLesson, true, "\uE943"), B("Python 实验室", Lab))));
            var groups = lessons.Select(l => l.group).Distinct().ToList();
            var tabs = Row();
            foreach (var g in groups)
            {
                if (courseFilter == "")
                    courseFilter = g;
                tabs.Children.Add(B(g, () => { courseFilter = g; courseIndex = -1; Go(2); }, courseFilter == g));
            }
            panel.Children.Add(Gap(tabs, 0, 0, 0, 11));
            var list = Stack();
            var pack = lessons.Where(l => l.group == courseFilter).ToList();
            if (courseIndex < 0)
                courseIndex = lessons.IndexOf(pack.FirstOrDefault(l => !data.learned.Contains(l.title)) ?? pack.First());
            foreach (var item in pack)
            {
                int idx = lessons.IndexOf(item);
                var b = B((data.learned.Contains(item.title) ? "✓  " : (idx + 1).ToString("00") + "  ") + item.title, () => { courseIndex = idx; Go(2); }, false, null, courseIndex == idx ? pale : white, courseIndex == idx ? accent : muted);
                b.HorizontalContentAlignment = HorizontalAlignment.Left;
                list.Children.Add(Gap(b, 0, 0, 0, 8));
            }
            var it = lessons[courseIndex];
            var note = Stack(T("本章进度", 13, muted), T("", 15, accent, true));
            void Progress()
            {
                ((TextBlock)note.Children[1]).Text = pack.Count(l => data.learned.Contains(l.title)) + " / " + pack.Count + " 课已完成";
            }
            Progress();
            list.Children.Add(Gap(Split(Art(it.group == "Python" ? 2 : it.group == "项目上手" ? 1 : 0, 61), note, 61, 0, 12), 10, 24, 0, 6));
            var stage = Stack(Badge(it.group + "    /    " + (courseIndex + 1).ToString("00")), Gap(T(it.title, 21, ink, true), 0, 9, 0, 8), T(it.concept, 15, muted, false, 15), Panel(Stack(T("动手试试", 14, accent, true, 6), T(it.task, 14, ink)), paper, 16, 11, false),
              Gap(T("换个例子，你会怎么选？", 14, accent, true), 0, 18, 0, 6), T(it.quiz, 15, ink, true, 10));
            var reason = T("", 14);
            var next = B("下一课   ›", () => { courseIndex = (courseIndex + 1) % lessons.Count; courseFilter = lessons[courseIndex].group; Go(2); }, true);
            next.Visibility = data.learned.Contains(it.title) ? Visibility.Visible : Visibility.Collapsed;
            var random = new Random();
            foreach (var ans in new[] { it.correct, it.b, it.c }.OrderBy(a => random.Next()))
            {
                Button b = null;
                b = B(ans, () =>
                {
                    bool ok = ans == it.correct;
                    reason.Foreground = C(ok ? accent : orange);
                    reason.Text = (ok ? "答对了。" : "再想想。") + it.reason;
                    if (ok)
                    {
                        b.Background = C(pale);
                        if (!data.learned.Contains(it.title))
                            data.learned.Add(it.title);
                        next.Visibility = Visibility.Visible;
                        Progress();
                        if (Save())
                            Say("答题已记录。切换章节或重启后仍可查看。");
                    }
                    else
                        b.Background = C("#FFF2E5");
                });
                b.Content = T(ans, 14);
                b.HorizontalContentAlignment = HorizontalAlignment.Left;
                stage.Children.Add(b);
            }
            stage.Children.Add(Gap(reason, 0, 4, 0, 12));
            stage.Children.Add(Row(next, B("收藏自测题", () => Memorize(it.quiz, it.correct + "\n\n" + it.reason)), B("请 AI 详解", () => { Fresh(); mode = 2; draft = "围绕「" + it.title + "」教我做一个实验。" + it.task; Go(0); })));
            panel.Children.Add(Split(Panel(list, white, 12), Panel(stage), 237, 0));
            return panel;
        }
        void Export(string title, string text)
        {
            var d = new SaveFileDialog { Title = "导出为 Markdown 明文", Filter = "Markdown 文本|*.md", FileName = "LearnDesk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".md" };
            if (d.ShowDialog(this) == true)
            {
                File.WriteAllText(d.FileName, "# " + title + "\n\n" + text, new UTF8Encoding(true));
                Say("已导出 Markdown 文件。");
            }
        }
        FrameworkElement HistoryPage()
        {
            var p = Stack(Heading("学习记录", data.remember ? "按时间排列，点击继续可恢复步骤。不会恢复原窗口和截图。" : "历史记录已暂停。", B("新话题", Fresh, true)));
            var query = Input();
            var result = Stack();
            p.Children.Add(T("搜索标题、问题或回答", 13, muted, false, 6));
            p.Children.Add(Gap(query, 0, 0, 0, 14));
            p.Children.Add(result);
            void Update()
            {
                result.Children.Clear();
                foreach (var x in data.topics)
                {
                    var text = String.Join("\n\n", x.messages.Select(m => "## " + m.question + "\n\n" + String.Join("\n\n", m.steps.Select((s, i) => (i + 1) + ". " + s.Render()))));
                    if (text.IndexOf(query.Text, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    result.Children.Add(Gap(Panel(Stack(T(x.title, 16, ink, true, 5), T(x.at + "   ·   " + x.messages.Count + " 轮   ·   " + Cut(x.messages.LastOrDefault()?.steps.LastOrDefault()?.step, 62), 13, muted, false, 10),
                     Row(B("继续学习", () => { Fresh(); topic = data.remember ? x : new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Topic>(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(x)); Go(0); }, true), B("导出明文", () => Export(x.title, text)), B("删除", () => { if (Confirm("删除这个话题的本地记录？")) { data.topics.Remove(x); if (topic == x) topic = new Topic(); Save(); Update(); } })))), 0, 0, 0, 10));
                }
                if (result.Children.Count == 0)
                    result.Children.Add(Empty(1, data.topics.Count == 0 ? "还没有学习记录" : "没有匹配的话题", data.topics.Count == 0 ? "保存的话题会出现在这里。你可以继续练习，或导出成笔记。" : "换一个关键词，或回到工作台继续提问。", B("去工作台", () => Go(0), true)));
            }
            query.TextChanged += (o, e) => Update();
            Update();
            return p;
        }
        FrameworkElement Reviews()
        {
            int n = data.cards.Count(c => c.due <= DateTime.Today);
            var p = Stack(Heading("复习卡片", n + " 张待复习   ·   共 " + data.cards.Count + " 张。按 1、3、7、15、30 天安排复习。", B("写一张卡片", () =>
            {
                var title = Input();
                var body = Input("", 155, true);
                if (Dialogue("新卡片", Stack(T("问题"), title, T("参考答案"), body), "保存", () => title.Text.Trim() != "" && body.Text.Trim() != ""))
                {
                    Memorize(title.Text, body.Text);
                    Go(4);
                }
            }, true, "\uE710")));
            var due = Check("只看今天到期", dueOnly, v => { dueOnly = v; Go(4); });
            p.Children.Add(Gap(Row(due, B("导出卡片", () => Export("我的复习卡片", string.Join("\n\n", data.cards.Select(c => "## " + c.title + "\n\n" + c.body))))), 0, 0, 0, 12));
            if (!data.cards.Any() || dueOnly && n == 0)
                p.Children.Add(Empty(2, data.cards.Any() ? "今天的复习已完成" : "从第一张卡片开始", "在工作台收藏一个步骤，或将课程里的自测题加入复习。", B("去看课程", () => Go(2), true)));
            foreach (var card in data.cards.OrderBy(c => c.due))
            {
                var a = Stack(T(card.body, 15, muted, false, 10), Row(B("记得", () => { card.Grade(true); Save(); Go(4); }, true), B("还要练", () => { card.Grade(false); Save(); Go(4); })));
                a.Visibility = Visibility.Collapsed;
                var b = Stack(Split(T(card.title, 16, ink, true), Badge(card.due <= DateTime.Today ? "待复习" : card.due.ToString("MM/dd") + " 复习"), 0, -1),
                  Gap(Row(B("查看答案", () => a.Visibility = a.IsVisible ? Visibility.Collapsed : Visibility.Visible), B("问陪练", () => { Fresh(); draft = card.title; Go(0); }), B("删除", () => { if (Confirm("删除这张卡片？")) { data.cards.Remove(card); Save(); Go(4); } })), 0, 11), a);
                p.Children.Add(Gap(Panel(b), 0, 0, 0, 12));
            }
            return p;
        }
    }
}
