using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using static Study.UI;
using static Study.Engine;
using RectD = System.Drawing.Rectangle;
namespace Study
{
    internal partial class Main
    {
        void Countdown() => Countdown(false);
        async void Countdown(bool overview)
        {
            bool fire = false;
            await Work("请切到想学习的软件…", async ct =>
            {
                for (int i = 3; i > 0; i--)
                {
                    Say(i + " 秒后读取，请切换到目标窗口。");
                    await Task.Delay(1000, ct);
                }
                fire = true;
            });
            if (fire)
                ReadScreen(GetForegroundWindow(), overview);
        }
        async void ReadScreen(IntPtr h, bool overview = false, bool once = false)
        {
            if (Busy || asking || closing)
                return;
            if (h == handle || h == IntPtr.Zero || Pid(h) == Process.GetCurrentProcess().Id && h != labHandle)
            {
                Say("请先切到要学习的窗口，再按 Ctrl + Alt + F8。");
                return;
            }
            StopGuide();
            Shot s = null;
            await Work("正在本机识别窗口…", async ct => { s = await Shot.Read(h, once || data.pixels, ct); });
            if (s == null || closing)
            {
                s?.Dispose();
                return;
            }
            ForgetShot();
            shot = s;
            filter = h == labHandle ? "运行示例" : "";
            attach = false;
            sentItems.Clear();
            boundShot = null;
            Front();
            activeZone = 0;
            Go(overview ? 7 : 1);
            Say(s.Warning + "本地识别到 " + s.Items.Count + " 项。勾选的内容只有点发送后才会发给模型。");
        }
        FrameworkElement LocatePage()
        {
            var view = Stack(Heading("屏幕定位", "按 Ctrl + Alt + F8 读取前台窗口。界面有变化时，再按一次刷新。", B("选择窗口", ChooseTarget, true, "\uE722")));
            var setting = Check("本机截图与 OCR", data.pixels, v => { data.pixels = v; if (!v && shot?.Image != null) { ForgetShot(); Go(1); } Say(v ? "下次将截取前台窗口所在区域，包括遮挡内容。默认不发送图片。" : "仅读取控件树。"); Save(); });
            view.Children.Add(Gap(Row(setting, T("启用后可能包含叠在窗口上的其他内容。", 12, muted)), 0, 0, 0, 12));
            if (shot == null)
            {
                var how = Stack(Badge("离线可用"), Gap(T("在原窗口标出按钮", 21, ink, true), 0, 14, 0, 8),
                 T("先切到目标软件，按 Ctrl + Alt + F8 读取窗口。", 14, muted, false, 8),
                 T("输入控件名称，点「标出」即可查看位置。", 14, muted, false, 8),
                 T("不确定名称？用自己的话描述目标，再勾选相关项给 AI。", 14, muted, false, 16),
                 Row(B("打开练习窗口", Lab, true, "\uE943"), B("返回工作台", () => Go(0))));
                view.Children.Add(Panel(Split(how, Art(0, 154), 0, 170, 18), white, 30, 18));
                return view;
            }
            var s = shot;
            var actions = Row(B("分区导览", () => Go(7)), B("带到工作台", () => Go(0), true, "\uE72A"), B("清空", () => { ForgetShot(); Go(1); }));
            view.Children.Add(Gap(Split(T(s.Program + "    /    " + s.Items.Count + " 项", 17, ink, true), actions, 0, -1), 0, 0, 0, 12));
            var results = Stack();
            var summary = T("", 13, accent, true);
            var amount = T("", 12, muted);
            var query = Input(filter);
            var preview = new Image { MaxHeight = 300, Stretch = Stretch.Uniform, StretchDirection = System.Windows.Controls.StretchDirection.DownOnly };
            if (s.Image != null)
                preview.Source = Picture(Shot.Encode(s.Image));
            void Draw(Item item)
            {
                if (s.Image == null)
                    return;
                using (var bm = (System.Drawing.Bitmap)s.Image.Clone())
                {
                    if (item != null)
                    using (var g = System.Drawing.Graphics.FromImage(bm))
                    using (var pen = new System.Drawing.Pen(System.Drawing.Color.OrangeRed, 5))
                    {
                        var r = item.box;
                        r.Offset(-s.Area.Left, -s.Area.Top);
                        r.Inflate(4, 4);
                        g.DrawRectangle(pen, r);
                    }
                    preview.Source = Picture(Shot.Encode(bm, 1300));
                }
            }
            List<Item> items = new List<Item>();
            int limit = 32;
            void Count()
            {
                summary.Text = "已勾选 " + s.Items.Count(i => i.include) + " 项   /   上限 160";
                amount.Text = "匹配 " + items.Count + " 项";
            }
            void Reload()
            {
                results.Children.Clear();
                filter = query.Text;
                items = Lookup.Order(s.Items, filter);
                foreach (var item in items.Take(limit))
                {
                    var tick = Check("", item.include, v => { item.include = v; Count(); });
                    tick.Margin = new Thickness(0, 0, 8, 0);
                    tick.ToolTip = "附带此项";
                    System.Windows.Automation.AutomationProperties.SetName(tick, "附带 " + item.name);
                    var name = T(Cut(item.name, 37), 14, item.enabled ? ink : muted, true);
                    var text = Stack(name, T(item.role + "  " + (item.enabled ? item.state : "已禁用"), 12, muted));
                    text.ToolTip = item.Label + "\n" + IconGuide.Describe(s.Program, item.name, item.role, "", item.tab).Explanation;
                    text.Cursor = Cursors.Hand;
                    text.MouseLeftButtonUp += (o, e) => Draw(item);
                    var point = B("标出", () => PointAt(item));
                    point.IsEnabled = item.enabled;
                    var cell = Split(Split(tick, text, -1, 0, 0), Gap(point, 0), 0, -1, 5);
                    results.Children.Add(Gap(Panel(cell, white, 8, 9), 0, 0, 0, 5));
                }
                if (!items.Any())
                    results.Children.Add(T("没有匹配项。试试缩短关键词、展开菜单，或开启 OCR 后重新读取。", 14, muted));
                if (items.Count > limit)
                    results.Children.Add(B("再显示 32 项", () => { limit += 32; Reload(); }));
                Count();
            }
            query.TextChanged += (o, e) => { limit = 32; Reload(); };
            query.KeyDown += (o, e) => { if (e.Key == Key.Enter && !s.Limited && items.Count == 1) { e.Handled = true; PointAt(items[0]); } };
            query.Loaded += (o, e) => { query.Focus(); query.SelectAll(); };
            var bar = Stack(Split(T(s.Limited ? "清单可能不全，请手动标出" : "在下方输入按钮名称，如“运行”", 14, ink, true), amount, 0, -1), Gap(query, 0, 8, 0, 10), Row(B("勾选前 80 项匹配", () => { foreach (var a in items.Take(80)) a.include = true; Reload(); }), B("全不选", () => { foreach (var a in s.Items) a.include = false; Reload(); })), Gap(summary, 0, 0, 0, 8));
            var sc = Scroll(results);
            sc.Height = Math.Max(310, ActualHeight - 525);
            var intent = Input(draft, 70, true);
            var right = Stack(T("想做什么？", 16, ink, true, 6), intent, Gap(B("带到工作台核对", () =>
            {
                if (intent.Text.Trim() == "")
                {
                    Say("例如：在哪里切换主题？");
                    intent.Focus();
                    return;
                }
                if (!s.Items.Any(i => i.include))
                {
                    if (items.Count == 0)
                    {
                        Say("当前没有匹配项，请调整筛选。");
                        return;
                    }
                    foreach (var a in items.Take(80))
                        a.include = true;
                    Reload();
                }
                draft = intent.Text.Trim();
                mode = 0;
                Go(0);
                Say("已附上 " + s.Items.Count(x => x.include) + " 项。已有勾选优先，未勾选时只取当前筛选前 80 项。发送前请核对。");
            }, true, "\uE721"), 0, 8, 0, 6), T("若未勾选，将选取当前匹配的前 80 项。", 12, muted, false, 14), T(s.Image == null ? "只读取控件" : "本机预览", 16, ink, true, 9));
            if (s.Image != null)
            {
                right.Children.Add(preview);
                right.Children.Add(Gap(T("点左侧名称可预览位置。OCR 与视觉位置需要自行核对。", 13, muted), 0, 9, 0, 7));
                right.Children.Add(Row(B("图标记忆", () => IconTools(s)), B("遮挡隐私", Mask), B("查看大图", () => Dialogue("截图预览", new Image { Source = preview.Source, MaxHeight = 480 }, "关闭"))));
                if (data.api && data.vision)
                {
                    right.Children.Add(B("只问图标 · 选小图", () => AskIcon(s)));
                    right.Children.Add(Check("下一次提问附上这张图片", attach, v => attach = v));
                }
                else
                    right.Children.Add(T("当前只向模型发送所选文字。发送图片需在自定义 API 中开启视觉。", 13, muted));
            }
            else
                right.Children.Add(T("未截取屏幕像素。勾选相关控件即可提问，或只点「标出」在原窗口本机定位。", 14, muted, false, 16));
            if (topic.messages.LastOrDefault() is Turn turn && !turn.done)
            {
                right.Children.Add(Gap(T("正在练习", 15, ink, true), 0, 16, 0, 5));
                right.Children.Add(T(turn.steps[turn.index].step, 14, muted, false, 10));
                right.Children.Add(B("在原窗口继续跟练", () => ContinueInPlace(turn)));
            }
            view.Children.Add(Split(Panel(Stack(bar, sc), white, 14), Panel(right, white, 18)));
            Reload();
            return view;
        }
        void Mask()
        {
            var s = shot;
            if (s == null || s.Image == null)
                return;
            int w = s.Image.Width, h = s.Image.Height;
            double scale = Math.Min(1, Math.Min(625d / w, Math.Min(420, ActualHeight * .53) / h));
            var canvas = new Canvas { Width = w * scale, Height = h * scale, Background = new ImageBrush(Picture(Shot.Encode(s.Image))), Cursor = Cursors.Cross, ClipToBounds = true };
            Point start = new Point();
            System.Windows.Shapes.Rectangle rect = null;
            var masks = new List<RectD>();
            canvas.MouseLeftButtonDown += (o, e) => { start = e.GetPosition(canvas); rect = new System.Windows.Shapes.Rectangle { Fill = Brushes.Black }; canvas.Children.Add(rect); canvas.CaptureMouse(); };
            canvas.MouseMove += (o, e) => { if (rect == null) return; var p = e.GetPosition(canvas); Canvas.SetLeft(rect, Math.Min(p.X, start.X)); Canvas.SetTop(rect, Math.Min(p.Y, start.Y)); rect.Width = Math.Abs(p.X - start.X); rect.Height = Math.Abs(p.Y - start.Y); };
            canvas.MouseLeftButtonUp += (o, e) => { if (rect == null) return; canvas.ReleaseMouseCapture(); if (rect.Width > 1 && rect.Height > 1) masks.Add(new RectD((int)(Canvas.GetLeft(rect) / scale), (int)(Canvas.GetTop(rect) / scale), (int)(rect.Width / scale) + 2, (int)(rect.Height / scale) + 2)); else canvas.Children.Remove(rect); rect = null; };
            if (!Dialogue("拖动框选要遮住的区域", Stack(canvas, Gap(T("可以连续框选多处，同时移除相交的控件与识别文字。", 13, muted), 0, 12)), "应用遮挡"))
                return;
            ApplyMasks(s, masks);
            Go(1);
        }
        void ApplyMasks(Shot s, List<RectD> masks)
        {
            using (var g = System.Drawing.Graphics.FromImage(s.Image))
            foreach (var box in masks)
            {
                g.FillRectangle(System.Drawing.Brushes.Black, box);
                var b = box;
                b.Offset(s.Area.Location);
                s.Masked.Add(b);
                s.Items.RemoveAll(i => i.box.IntersectsWith(b));
            }
            boundShot = null;
            sentItems.Clear();
            attach = false;
        }
        string dshLabel = "";
        string DshDestination => data.isolate ? "DSH 隔离配置 · 环境变量指定的服务" : dshLabel == "" ? "DSH 本机配置 · 可在设置中查看模型" : "DSH 本机配置 · 上次查看为 " + dshLabel;
        static bool NeedsReset(Data before, Data after, bool changed) => changed || before.remember != after.remember;
        void CommitSettings(Data next, string key, bool reset)
        {
            next.Save();
            data = next;
            keyCache = key;
            if (reset)
            {
                dshLabel = "";
                topic = new Topic();
                doc = docName = draft = "";
                includeHistory = true;
                ForgetShot();
            }
        }
        FrameworkElement Preferences()
        {
            var url = Input(data.address);
            var model = Input(data.model);
            var key = new PasswordBox { Password = keyCache, Height = 37, Padding = new Thickness(9, 7, 8, 6), BorderBrush = C(stroke) };
            var keep = Check("在此 Windows 用户下加密保存密钥", !string.IsNullOrEmpty(data.key));
            var vision = Check("模型能接收图片，允许逐次选择截图", data.vision);
            url.TextChanged += (o, e) => { key.Clear(); keep.IsChecked = false; };
            var custom = Stack(T("接口地址   ·   Base URL，或完整的 /chat/completions", 13, muted, false, 5), url, Gap(Split(Stack(T("模型 ID", 13, muted), model), Stack(T("API Key   ·   本机可留空", 13, muted), key)), 0, 10, 0, 6), keep, vision, T("使用非流式 Chat Completions。远程地址需 HTTPS。本机例子 http://127.0.0.1:8000/v1。更改地址会清空密钥。", 13, muted));
            string dsh;
            try
            {
                DshStart();
                dsh = "已找到 DSH 入口";
            }
            catch { dsh = "未检测到本机 DSH，请安装或选择自定义 API。"; }
            var label = T(dshLabel == "" ? "尚未读取模型配置" : "上次查看 · " + dshLabel, 13, muted);
            var iso = Check("隔离 DSH 配置，改用进程环境变量中的接口与密钥", data.isolate, v => { label.Text = v ? "隔离配置 · 保存后生效" : dshLabel == "" ? "尚未读取模型配置" : "上次查看 · " + dshLabel; });
            if (data.isolate)
                label.Text = "隔离配置";
            async void Identify()
            {
                if (iso.IsChecked == true)
                {
                    Say("隔离模式不使用本机配置。取消勾选后可查看本机模型。");
                    return;
                }
                dshLabel = "";
                label.Text = "未读取到模型名";
                if (!data.api && !data.isolate)
                    provider.Text = "DeepSeek Harness";
                await Work("正在读取配置里的模型名称…", async ct =>
                {
                    dshLabel = await Task.Run(() => RouteLabel(ct));
                    label.Text = dshLabel == "" ? "未能识别模型名，请在 DSH 中确认。" : "上次查看 · " + dshLabel;
                    if (!data.api && !data.isolate && dshLabel != "")
                        provider.Text = "上次查看 · " + Cut(dshLabel.Split('/').Last(), 24);
                    Say("仅读取了本地配置，未测试联网。");
                });
            }
            var ds = Stack(Split(Badge(dsh), B("查看本机模型", Identify), 0, -1), label, Gap(iso, 0, 8),
              Gap(T("默认沿用本机 DSH 的网关和模型。只读模式会禁用常见工具，第三方插件与日志仍由本机配置管理。隔离模式会使用临时配置，可能切换服务和计费账户。", 13, muted), 0, 5));
            void Choose(int i)
            {
                custom.Visibility = i == 1 ? Visibility.Visible : Visibility.Collapsed;
                ds.Visibility = i == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            var pick = Combo(new[] { "DeepSeek Harness（DSH）", "自定义 API" }, data.api ? 1 : 0, Choose);
            Choose(pick.SelectedIndex);
            var remember = Check("保留最近 100 个话题，关闭后不再记新对话", data.remember);
            var read = Check("使用 Windows 语音朗读新步骤", data.read);
            var verify = Check("自动指向匹配项，并在检测到指定状态变化后推进", data.auto);
            var pixels = Check("读取窗口时同时在本机截图与 OCR", data.pixels);
            bool Apply()
            {
                try
                {
                    bool api = pick.SelectedIndex == 1;
                    if (api)
                        Endpoint(url.Text);
                    if (api)
                    {
                        if (string.IsNullOrWhiteSpace(model.Text) || model.Text.Length > 180)
                            throw new Exception("请填写模型 ID。");
                    }
                    var next = data.SettingsCopy();
                    next.api = api;
                    if (api)
                    {
                        next.key = keep.IsChecked == true ? key.Password : "";
                        next.model = model.Text.Trim();
                        next.address = url.Text.Trim();
                        next.vision = vision.IsChecked == true;
                    }
                    else
                        next.isolate = iso.IsChecked == true;
                    next.remember = remember.IsChecked == true;
                    next.read = read.IsChecked == true;
                    next.auto = verify.IsChecked == true;
                    next.pixels = pixels.IsChecked == true;
                    bool changed = data.isolate != next.isolate || data.api != api || data.address != next.address || data.model != next.model || api && keyCache != key.Password;
                    bool reset = NeedsReset(data, next, changed);
                    if (reset && (draft != "" || doc != "" || shot != null || topic.messages.Count > 0) && !Confirm("切换模型、密钥或更改记录开关将开始新话题，当前草稿和附件会清空。是否保存？"))
                        return false;
                    CommitSettings(next, api ? key.Password : keyCache, reset);
                    if (!data.pixels && shot?.Image != null)
                        ForgetShot();
                    attach = false;
                    Go(5);
                    Say("设置已保存。切换模型后会开始新话题。");
                    return true;
                }
                catch (Exception ex) { Say("未完成保存  ·  " + Cut(ex.Message, 125)); return false; }
            }
            async void Probe()
            {
                if (!Apply() || !Confirm("即将测试 " + (data.api ? data.model + " · " + data.address : DshDestination) + "。请求可能产生用量。是否继续？"))
                    return;
                await Work("正在验证真实模型连接…", async ct =>
                {
                    var prompt = "不要调用任何工具。请仅回复：已连接";
                    var rr = data.api ? await Api(data.address, data.model, keyCache, prompt, ct) : await Task.Run(() => Dsh(prompt, ct, !data.isolate));
                    if (String.IsNullOrWhiteSpace(rr))
                        throw new Exception("服务没有返回内容。");
                    Say(rr.Trim().TrimEnd('。') == "已连接" ? "验证成功，模型已按要求回复。" : "服务有回复，但未按测试要求作答。");
                });
            }
            return Stack(Heading("模型与偏好", "本地定位和课程无需联网。模型服务可能按用量收费。"),
             Panel(Stack(T("选择模型来源", 16, ink, true, 8), pick, Gap(ds, 0, 15), Gap(custom, 0, 15))),
             Gap(Panel(Stack(T("学习与数据", 16, ink, true, 7), verify, read, pixels, remember,
              Gap(T("设置、历史和卡片使用 Windows 当前账户加密保存在本机。取景图与导入原文不写入学习库，问答可能复述其中内容。已经发送的数据由服务商处理。", 13, muted), 0, 9))), 0, 14, 0, 15),
             Row(B("保存设置", () => Apply(), true, "\uE74E"), B("保存并测试连接", Probe), B("清除本地问答", () => { if (Confirm("清除所有已存对话？复习卡片和课程进度将保留。")) { data.topics.Clear(); Save(); Fresh(); } }), B("打开数据目录", () => { Directory.CreateDirectory(Data.Folder); Process.Start("explorer.exe", "\"" + Data.Folder + "\""); })));
        }
    }
}
