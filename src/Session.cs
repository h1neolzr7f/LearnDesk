using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Win32;
using static Study.UI;
using static Study.Engine;
using RectD = System.Drawing.Rectangle;
namespace Study
{
    internal partial class Main
    {
        bool showCoach, landing;
        TextBox composer; bool includeHistory = true;
        FrameworkElement Home()
        {
            var content = Stack();
            var latest = topic.messages.LastOrDefault();
            var start = latest == null;
            if (!showCoach && (landing || start && shot == null && doc == "" && draft == ""))
            {
                landing = false;
                return Dashboard();
            }
            landing = false;
            if (start && shot == null && doc == "" && draft == "")
            {
                content.Children.Add(Heading("带我操作", "先选本机路线，也可以在下方输入想完成的任务。"));
                content.Children.Add(Gap(Row(B("真实窗口跟练", () => ShowTrack(Track.Built[0]), true), B("选择其他任务", () => Go(6)), B("找一个按钮", ChooseTarget)), 0, 0, 0, 12));
            }
            else if (!start)
            {
                content.Children.Add(Heading(Cut(topic.title, 36), topic.messages.Count + " 轮对话", B("新话题", Fresh, false, "\uE710")));
                content.Children.Add(Current(latest));
            }
            else
                content.Children.Add(Heading("准备提问", "发送前可以修改问题、检查材料，或换一个学习模式。", B("清空", Fresh)));
            var block = Stack();
            var modePick = Combo(modes, mode, i => mode = i);
            System.Windows.Automation.AutomationProperties.SetName(modePick, "学习模式");
            var inputTitle = Split(Row(Gap(Icon("\uE8BD", 18), 0, 0, 10), T(start ? "问问 AI 陪练" : "继续追问", 17, ink, true)), modePick, 0, -1);
            block.Children.Add(inputTitle);
            composer = Gap(Input(draft, start ? 78 : 68, true), 0, 4, 0, 7);
            composer.FontSize = 15;
            composer.MaxLength = 18000;
            composer.Background = C(white);
            composer.BorderThickness = new Thickness(0);
            composer.Padding = new Thickness(0, 7, 3, 0);
            System.Windows.Automation.AutomationProperties.SetName(composer, "学习问题");
            var hint = Gap(T(start ? "比如，VS Code 的调试入口在哪？输入你要找的功能…" : "告诉我你看到了什么，或遇到了什么问题…", 15, "#647C73"), 1, 11, 23);
            hint.VerticalAlignment = VerticalAlignment.Top;
            hint.IsHitTestVisible = false;
            hint.Visibility = draft == "" ? Visibility.Visible : Visibility.Hidden;
            composer.TextChanged += (o, e) => { draft = composer.Text; hint.Visibility = draft == "" ? Visibility.Visible : Visibility.Hidden; };
            composer.PreviewKeyDown += (o, e) => { if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; Ask(); } };
            var quick = B("", () => { var match = Course.Match(draft); var track = Track.Match(draft); if (track != null) ShowTrack(track); else if (match != null) SelectCourse(match.id); }, false, null, pale, accent);
            void Suggest()
            {
                var match = Course.Match(draft);
                var t = Track.Match(draft);
                quick.Visibility = start && (match != null || t != null) ? Visibility.Visible : Visibility.Collapsed;
                if (t != null || match != null)
                    quick.Content = "查看本机任务    " + (t?.name ?? match.name) + "    →";
            }
            composer.TextChanged += (o, e) => Suggest();
            Suggest();
            var area = new Grid();
            area.Children.Add(composer);
            area.Children.Add(hint);
            block.Children.Add(area);
            block.Children.Add(quick);
            if (shot != null)
                block.Children.Add(Gap(Split(T(shot.Program + "   ·   已选 " + shot.Items.Count(i => i.include) + " 个控件" + (attach ? "   ·   包含预览图" : ""), 13, accent, true), B("移除", () => { ForgetShot(); Go(0); }), 0, -1), 0, 0, 0, 5));
            if (!string.IsNullOrEmpty(doc))
                block.Children.Add(Split(T("参考  ·  " + Cut(docName, 35) + "   " + doc.Length + " 字", 13, accent), Row(B("编辑", () => EditDoc(doc, docName)), B("移除", () => { doc = docName = ""; Go(0); })), 0, -1));
            block.Children.Add(Gap(new Border { Height = 1, Background = C(stroke) }, 0, 0, 0, 13));
            block.Children.Add(Split(Row(Gap(B(shot == null ? "选择窗口" : "调整取景", () => { if (shot == null) ChooseTarget(); else Go(1); }, false, "\uE722", paper, ink), 0, 0, 8), Gap(B("导入教程", Import, false, "\uE8E5", paper, ink), 0)), Gap(B("发送    Ctrl + ↵", Ask, true, "\uE724"), 0), 0, -1, 6));
            if (!start)
                block.Children.Add(Gap(Check("附上近期问答，发送前核对", includeHistory, v => includeHistory = v), 0, 10));
            content.Children.Add(Panel(block, white, 20, 17));
            if (!start)
            {
                foreach (var msg in topic.messages.AsEnumerable().Reverse().Skip(1))
                {
                    var x = new Expander { Header = T(Cut(msg.question, 68), 14, ink, true), Content = Gap(T(string.Join("\n\n", msg.steps.Select(r => r.Render()))), 8, 12) };
                    content.Children.Add(Gap(Panel(x, white, 14), 0, 10));
                }
            }
            return content;
        }
        Border Current(Turn turn)
        {
            var step = turn.steps[turn.index];
            var line = Stack(Split(Badge(turn.done ? "本轮已完成" : "步骤   " + (turn.index + 1) + " / " + turn.steps.Count), T(Cut(turn.question, 52), 13, muted), -1, 0),
              Gap(TutorText.Rich(step.step, 17, true), 0, 13, 0, 10));
            if (!string.IsNullOrWhiteSpace(step.input))
                line.Children.Add(Gap(Panel(Split(T(step.input, 14, ink, true), B("复制", () => Copy(step.input)), 0, -1), paper, 12), 0, 0, 0, 10));
            if (!string.IsNullOrWhiteSpace(step.why))
                line.Children.Add(Gap(Split(Badge("原理", paper, muted), TutorText.Rich(step.why, 14), -1, 0), 0, 0, 0, 9));
            if (!string.IsNullOrWhiteSpace(step.check))
                line.Children.Add(Gap(Split(Badge("验证"), TutorText.Rich(step.check, 14), -1, 0), 0, 0, 0, 13));
            if (!string.IsNullOrWhiteSpace(step.help))
                line.Children.Add(Gap(new Expander { Header = "找不到入口？", Content = T(step.help, 14, muted) }, 0, 0, 0, 10));
            if (turn.steps.Count > 1)
                line.Children.Add(Gap(new Expander { Header = T("查看全部 " + turn.steps.Count + " 步和完成标志", 14, accent, true), Content = Road(turn.steps, turn.index, turn.done) }, 0, 0, 0, 12));
            var actions = Row();
            if (turn.index > 0 || turn.done)
                actions.Children.Add(B(turn.done ? "重新练习" : "上一步", () => { if (turn.done) turn.index = 0; else turn.index--; turn.done = false; StoreTopic(); Go(0); }));
            if (!turn.done)
            {
                if (shot != null && turn.steps.Count > 1)
                    actions.Children.Add(B("在原窗口跟练", () => ContinueInPlace(turn), true, "\uE768"));
                actions.Children.Add(B(shot != null ? "指给我看" : "选择窗口", () => { if (shot == null) ChooseTarget(); else PointStep(turn); }, false, "\uE81E"));
                actions.Children.Add(B(turn.index == turn.steps.Count - 1 ? "我已完成" : "确认，下一步", () => Advance(turn, "由你确认这一步已完成。"), true));
            }
            actions.Children.Add(B("我卡住了", () => { draft = FollowUp(draft, "第 " + (turn.index + 1) + " 步与实际情况不同，请根据我的反馈重新定位。我看到的是："); Go(0); composer.Focus(); composer.CaretIndex = draft.Length; }));
            actions.Children.Add(B("存为任务", () => EditTrack(null, turn)));
            actions.Children.Add(B("收藏", () => Memorize(Cut(turn.question, 80), step.Render()), false, "\uE734"));
            actions.Children.Add(B("朗读", () => Speak(step.Render())));
            actions.Children.Add(B("静音", () => Speak("")));
            actions.Children.Add(B("复制", () => Copy(step.Render())));
            line.Children.Add(actions);
            return Gap(Panel(line), 0, 0, 0, 14);
        }
        void Advance(Turn turn, string msg)
        {
            if (turn.index + 1 >= turn.steps.Count)
                turn.done = true;
            else
                turn.index++;
            StoreTopic();
            Go(0);
            Say(msg + (turn.done ? " 可以试着独立复做一次。" : " 已进入下一步，界面变化后请重新取景。"));
            if (data.read && !turn.done)
                Speak(turn.steps[turn.index].step);
        }
        IntPtr requestHandle; int requestPid; Turn lastBound; Shot boundShot; bool attach = false;
        async void Ask()
        {
            if (Busy || asking)
                return;
            var text = draft.Trim();
            if (text.Length == 0)
            {
                Say("先写下你想完成的事，或选择一个练习主题。");
                composer.Focus();
                return;
            }
            var list = shot?.Items.Where(i => i.include).ToList() ?? new List<Item>();
            bool image = shot?.Image != null && attach && data.api && data.vision;
            if (list.Count > 160)
            {
                Say("选择超过 160 项，请筛选后减少发送内容。");
                return;
            }
            var history = includeHistory ? topic.History() : "";
            try
            {
                if (TutorText.Sensitive(text) || TutorText.Sensitive(doc) || TutorText.Sensitive(history) || list.Any(x => TutorText.Sensitive(x.Label)))
                {
                    Say("本轮可能含密钥或密码。请删除敏感值、去掉勾选的控件或关闭附带近期问答，再发送。");
                    return;
                }
            }
            catch (System.Text.RegularExpressions.RegexMatchTimeoutException) { Say("检查超时，请缩短材料再发送。"); return; }
            if (image || doc.Length > 0 || list.Count > 0 || history.Length > 0)
            {
                var summary = Stack(T("模型来源    " + (data.api ? data.address + "  ·  " + data.model : DshDestination), 14, accent, true, 6), T("请检查下方内容，去掉隐私信息。模型服务可能计费。", 14, muted, false, 7));
                void Preview(string label, string content)
                {
                    var box = Input(content, 82, true);
                    box.IsReadOnly = true;
                    summary.Children.Add(T(label, 14, ink, true));
                    summary.Children.Add(box);
                }
                Preview("本轮问题  ·  " + modes[mode], text);
                if (history.Length > 0)
                    Preview("附带近期问答  ·  取消后可去掉勾选", history);
                if (shot != null && (list.Count > 0 || image))
                    summary.Children.Add(T("窗口程序  ·  " + shot.Program));
                if (list.Count > 0)
                {
                    var names = Input(string.Join("\r\n", list.Select(x => "#" + x.id + "  " + x.Label)), 124, true);
                    names.IsReadOnly = true;
                    summary.Children.Add(T("控件  ·  " + list.Count, 14, ink, true));
                    summary.Children.Add(names);
                }
                if (doc.Length > 0)
                {
                    var sample = Input(doc, 95, true);
                    sample.IsReadOnly = true;
                    summary.Children.Add(T("资料  ·  " + docName, 14, ink, true));
                    summary.Children.Add(sample);
                }
                if (image)
                    summary.Children.Add(new Image { Source = Picture(Shot.Encode(shot.Image)), MaxHeight = 200 });
                else
                    summary.Children.Add(Gap(Badge("不发送截图"), 0, 9));
                if (!Dialogue("确认本轮发送内容", summary, "确认发送"))
                    return;
            }
            var prompt = Hint.Prompt(modes[mode], text, list, history, doc, image, shot != null && (list.Count > 0 || image) ? shot.Program : "");
            if (prompt.Length > 43000)
            {
                Say("内容过长，请减少选中项或缩短教程。");
                return;
            }
            var originalTopic = topic;
            List<Hint> reply = null;
            await Work("正在请求 " + (data.api ? data.model : "本机 DSH") + "   ·   正在分析问题，可随时停止。", async ct =>
            {
                string photo = image ? "data:image/jpeg;base64," + Convert.ToBase64String(Shot.Encode(shot.Image, 1800, true)) : null;
                var raw = data.api ? await Api(data.address, data.model, keyCache, prompt, ct, photo) : await Task.Run(() => Dsh(prompt, ct, !data.isolate));
                ct.ThrowIfCancellationRequested();
                reply = Hint.Parse(raw);
            });
            if (reply == null || closing)
                return;
            if (originalTopic != topic)
            {
                Say("话题已改变，本次回复未写入新话题。");
                return;
            }
            requestHandle = shot?.H ?? IntPtr.Zero;
            requestPid = shot?.ProcessId ?? 0;
            if (topic.messages.Count == 0)
                topic.title = Cut(text, 48);
            var turn = new Turn { question = text, steps = reply };
            topic.messages.Add(turn);
            lastBound = turn;
            boundShot = shot;
            sentItems = list;
            sentImage = image;
            draft = "";
            attach = false;
            if (mode == 5)
            foreach (var s in reply)
            {
                s.target = 0;
                s.bbox = null;
                s.find = "";
            }
            Go(0);
            Say("已收到 " + reply.Count + " 步指引。核对后再操作。");
            StoreTopic();
            if (data.read)
                Speak(reply[0].step);
            if ((GetForegroundWindow() == handle || GetForegroundWindow() == shot?.H) && data.auto && mode != 5 && shot != null && reply[0].Resolve(list, shot, image) != null)
            {
                if (reply.Count > 1 && mode == 0)
                    ContinueInPlace(turn);
                else
                    PointStep(turn);
            }
        }
        List<Item> sentItems = new List<Item>(); bool sentImage;
        void PointStep(Turn turn)
        {
            if (shot == null || turn.done)
                return;
            var h = turn.steps[turn.index];
            bool bound = turn.index == 0 && turn == lastBound && shot == boundShot;
            bool same = lastBound == turn && requestHandle == shot.H && requestPid == shot.ProcessId;
            var a = bound ? h.Resolve(sentItems, shot, sentImage) : same && turn.index > 0 && h.target == 0 ? new Hint { find = h.find }.Resolve(shot.Items, shot, false) : null;
            if (a == null)
            {
                filter = h.find ?? "";
                Go(1);
                Say("窗口或目标未能唯一确认。请手动选择清单里的「标出」，或带着新取景重新提问。");
                return;
            }
            PointAt(a, turn);
        }
        async void PointAt(Item a, Turn turn = null)
        {
            if (Busy || shot == null || asking)
                return;
            var s = shot;
            if (!a.enabled || !s.Current)
            {
                Say("该控件被禁用或窗口已失效，请确认前提并重新读取。");
                return;
            }
            StopGuide();
            List<Item> baseline = null;
            RectD r = RectD.Empty;
            bool ok = false;
            await Work("正在核对目标窗口和按钮位置…", async ct =>
            {
                SetForegroundWindow(s.H);
                await Task.Delay(310, ct);
                if (turn != null && a.element != null)
                {
                    var scan = Task.Run(() => Scan(s.H, 2100));
                    if (await Task.WhenAny(scan, Task.Delay(2500, ct)) != scan)
                        throw new Exception("无法核对目标，请手动选择。");
                    baseline = await scan;
                    if (baseline is ScanItems partial && partial.incomplete || baseline.Count(x => string.Equals(x.name, a.name, StringComparison.OrdinalIgnoreCase)) != 1)
                        throw new Exception("目标不唯一或未读完整，请在定位页手动选择。");
                }
                var pos = Task.Run(() => a.Bounds());
                if (await Task.WhenAny(pos, Task.Delay(2200, ct)) != pos)
                    throw new Exception("控件无响应。");
                r = await pos;
                ct.ThrowIfCancellationRequested();
                if (!s.Current || GetForegroundWindow() != s.H || r.IsEmpty || !OnTop(s.H, r) || !s.Original.IntersectsWith(s.Area) || a.element == null && (s.Original != Box(s.H) || !s.Similar(r)))
                    throw new Exception("界面变化、遮挡或控件已失效，请重新取景。");
                ok = true;
            });
            if (!ok)
            {
                if (!closing)
                    Front();
                return;
            }
            if (closing)
                return;
            guide = new Guide(s, a, r, turn?.steps[turn.index], (passed, msg) =>
            {
                guide = null;
                if (closing)
                    return;
                if (!msg.StartsWith("已切换窗口"))
                    Front();
                if (passed && turn != null)
                    Advance(turn, msg);
                else
                    Say(msg);
            }, data.auto, baseline: baseline);
            guide.Show();
            Say("标注已显示。Ctrl + Alt + F7 可随时结束。");
        }
        async void Import()
        {
            if (Busy)
                return;
            var pick = new OpenFileDialog { Title = "导入本地学习材料", Filter = "教程、文档或字幕|*.md;*.txt;*.pdf;*.docx;*.srt;*.vtt;*.rst;*.py;*.cs;*.js;*.java;*.cpp;README" };
            if (pick.ShowDialog(this) != true)
                return;
            string loaded = null;
            await Work("正在本机提取文字，PDF 使用系统 OCR…", async ct => { loaded = await Task.Run(() => Docs.Load(pick.FileName, ct)); });
            if (loaded != null)
                EditDoc(loaded, Path.GetFileName(pick.FileName));
        }
        bool Dialogue(string title, FrameworkElement inner, string ok, Func<bool> validate = null)
        {
            asking = true;
            try
            {
                var d = new Window { Owner = this, Title = title, Width = Math.Min(750, ActualWidth * .94), MaxHeight = Math.Min(790, ActualHeight * .96), SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, FontFamily = FontFamily, Background = C(white) };
                d.Content = Scroll(Gap(Stack(T(title, 21, ink, true, 12), inner, Gap(Row(B(ok, () => { if (validate == null || validate()) d.DialogResult = true; }, true), B("取消", () => d.DialogResult = false)), 0, 14)), 23, 20, 23, 16));
                return d.ShowDialog() == true;
            }
            finally { asking = false; }
        }
        void EditDoc(string val, string filename)
        {
            var t = Input(val, 340, true);
            var count = T("", 13, muted);
            void Refresh() => count.Text = "已选材料  " + t.Text.Length + " 字，限 18,000 字。可删掉敏感内容或只保留本节。";
            t.TextChanged += (o, e) => Refresh();
            Refresh();
            if (Dialogue("核对材料  ·  " + Cut(filename, 36), Stack(t, Gap(count, 0, 8), B("只留选中的段落", () => { if (t.SelectionLength > 0) t.Text = t.SelectedText; })), "附到本话题", () => { if (t.Text.Length > 18000 || t.Text.Trim() == "") { MessageBox.Show("请保留 1 至 18,000 字。"); return false; } return true; }))
            {
                doc = t.Text;
                docName = filename;
                if (draft == "")
                    draft = "根据这份材料，带我从第一步开始实操。先确认必要前提和成功标志。";
                Go(0);
            }
        }
    }
}
