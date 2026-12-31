using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using W = System.Windows;
using static Study.UI;
using static Study.Engine;

namespace Study
{
    // A non-activating window offset from the pointer. It never forwards clicks or keystrokes.
    internal sealed class HoverTip : Forms.Form
    {
        readonly Forms.Label label;

        public HoverTip()
        {
            ShowInTaskbar = false;
            TopMost = true;
            Opacity = .98;
            FormBorderStyle = Forms.FormBorderStyle.None;
            StartPosition = Forms.FormStartPosition.Manual;
            BackColor = Color.FromArgb(16, 61, 52);
            label = new Forms.Label
            {
                AutoSize = true,
                MaximumSize = new Size(315, 0),
                Location = new Point(15, 12),
                Font = new Font("Microsoft YaHei UI", 10),
                ForeColor = Color.White,
                UseMnemonic = false
            };
            Controls.Add(label);
        }

        protected override bool ShowWithoutActivation => true;
        protected override Forms.CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80;
                return cp;
            }
        }

        internal void Present(Point p, string text)
        {
            label.Text = text;
            var size = label.GetPreferredSize(new Size(315, 0));
            var area = Forms.Screen.FromPoint(p).WorkingArea;
            int w = size.Width + 30, h = size.Height + 24;
            int x = p.X + 21 + w > area.Right ? p.X - 21 - w : p.X + 21;
            int y = p.Y + 24 + h > area.Bottom ? p.Y - 18 - h : p.Y + 24;
            Bounds = new Rectangle(Math.Max(area.Left, x), Math.Max(area.Top, y), w, h);
            if (!Visible)
                Show();
        }
    }

    internal sealed class FloatingExplorer : W.Window
    {
        static FloatingExplorer current;
        readonly HoverTip tip = new HoverTip();
        readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        Point previous;
        bool ready, pending, done;
        IntPtr previousWindow;
        IntPtr previousForeground;
        DateTime lastMove;
        DateTime lastRead;
        IconGuide last;
        bool expanded;
        readonly System.Windows.Controls.TextBlock description = T("将鼠标停在想认识的图标上。", 13, "#D4EEE4");
        readonly System.Windows.Controls.Button teach, details;
        Action<IconGuide> route;
        int requestId;
        bool pixels;
        IconTemplate[] memory = new IconTemplate[0];
        Main owner;
        CancellationTokenSource hover;

        void ResetHover()
        {
            requestId++;
            ready = false;
            lastMove = DateTime.UtcNow;
            hover?.Cancel();
            tip.Hide();
        }

        void ToggleVision()
        {
            ResetHover();
            clock.Stop();
            try
            {
                pixels = !pixels && W.MessageBox.Show(this,
                    "仅本次探索有效。遇到无名称的图标，知径会临时读取前台窗口鼠标附近最多 512 × 224 像素，比对图形、图标记忆和新弹出的提示文字。\n\n局部画面可能含私人内容或遮挡窗口。仅在本机处理，不上传。只有手动标注并确认后才保存缩略图。请避开敏感内容。是否开启？",
                    "本机自绘识别", W.MessageBoxButton.OKCancel, W.MessageBoxImage.Question) == W.MessageBoxResult.OK;
                vision.Content = pixels ? "自绘识别已开  ·  点击关闭" : "开启自绘识别  ·  仅本机";
                description.Text = pixels ? "切回目标软件，在图标中央停留约 1 秒。" : "将鼠标停在想认识的图标上。";
                last = null;
                teach.Content = "带我操作";
                details.Content = "深入了解";
                details.IsEnabled = teach.IsEnabled = false;
            }
            finally { if (!done) clock.Start(); }
        }
        readonly System.Windows.Controls.Button vision;
        bool LabelAvailable => pixels && last?.Preview != null && owner != null;

        void Remember()
        {
            var sample = last.Preview;
            clock.Stop();
            ResetHover();
            try
            {
                var image = new W.Controls.Image
                {
                    Width = 88,
                    Height = 88,
                    Source = W.Media.Imaging.BitmapSource.Create(16, 16, 96, 96, W.Media.PixelFormats.Gray8,
                        null, Convert.FromBase64String(sample.sample), 16)
                };
                W.Media.RenderOptions.SetBitmapScalingMode(image, W.Media.BitmapScalingMode.NearestNeighbor);
                var input = Input();
                input.MaxLength = 32;
                var note = T("核对上方预览，输入这个图标的名称。", 14, muted);
                var dialog = new W.Window
                {
                    Title = "标注图标",
                    Owner = this,
                    Width = 390,
                    WindowStartupLocation = W.WindowStartupLocation.CenterScreen,
                    Topmost = true,
                    SizeToContent = W.SizeToContent.Height,
                    ResizeMode = W.ResizeMode.NoResize
                };
                void Commit()
                {
                    var entry = new IconTemplate { app = sample.app, sample = sample.sample, name = input.Text.Trim() };
                    if (!entry.Valid() || DrawnIcon.Hint(entry.app, entry.name, "", true) == null)
                    {
                        note.Text = "请用简短的名称描述用途，例如「对齐到网格」。";
                        return;
                    }
                    string problem = owner.SaveExplorerIcon(entry);
                    if (problem != null)
                    {
                        note.Text = problem;
                        return;
                    }
                    memory = owner.ExplorerIcons();
                    description.Text = "已记住「" + entry.name + "」。切回 " + entry.app + " 再悬停试试。";
                    dialog.DialogResult = true;
                }
                dialog.Content = Gap(Stack(T("记住 " + sample.app + " 中的图标", 18, ink, true),
                    Gap(image, 0, 12, 0, 12), note, Gap(input, 0, 8, 0, 8),
                    T("仅加密保存此 16 × 16 灰度图、程序名和名称。确认图中没有私人信息。", 13, muted),
                    Gap(Row(B("确认保存", Commit, true), B("取消", dialog.Close)), 0, 13)), 22, 20, 22, 20);
                dialog.ShowDialog();
            }
            finally { if (!done) clock.Start(); }
        }

        void Detail()
        {
            if (last == null)
                return;
            if (LabelAvailable)
            {
                Remember();
                return;
            }
            expanded = !expanded;
            details.Content = expanded ? "收起讲解" : "深入了解";
            description.Text = expanded ? last.Long : last.Short;
        }

        void StartTask()
        {
            if (pixels && last?.LocalCrop != null && owner != null && owner.OfferIconQuestion)
            {
                var crop = last.LocalCrop;
                Close();
                owner.PreviewIconQuestion(crop);
                return;
            }
            if (last == null || !last.Usable || route == null)
                return;
            var icon = last;
            Close();
            route(icon);
        }
        static readonly int OwnPid = System.Diagnostics.Process.GetCurrentProcess().Id;

        internal static void Start(W.Window source, Action resume = null)
        {
            if (current != null)
                return;
            var panel = current = new FloatingExplorer();
            bool parentClosed = false;
            var prior = source.WindowState;
            source.Closed += ClosedParent;
            void ClosedParent(object s, EventArgs e)
            {
                parentClosed = true;
                panel.Close();
            }
            panel.Closed += (s, e) =>
            {
                current = null;
                source.Closed -= ClosedParent;
                if (!parentClosed && (source.IsLoaded || source is Companion))
                {
                    source.WindowState = prior;
                    if (!source.IsVisible)
                        source.Show();
                    resume?.Invoke();
                }
            };
            var main = source as Main ?? W.Application.Current?.MainWindow as Main;
            panel.owner = main;
            if (main != null)
                panel.memory = main.ExplorerIcons();
            if (main != null)
                panel.route = info =>
            {
                if (source is Companion coach)
                    coach.Close();
                main.Teach(info);
            };
            panel.Show();
            if (source is Companion)
                source.Hide();
            else
                source.WindowState = W.WindowState.Minimized;
        }

        internal static bool Stop()
        {
            if (current == null)
                return false;
            current.Close();
            return true;
        }

        FloatingExplorer()
        {
            WindowStyle = W.WindowStyle.None;
            ResizeMode = W.ResizeMode.NoResize;
            SizeToContent = W.SizeToContent.WidthAndHeight;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            Title = "知径 · 自由探索";
            Left = W.SystemParameters.WorkArea.Right - 338;
            Top = W.SystemParameters.WorkArea.Top + 18;
            var handle = Gap(Stack(T("自由探索", 15, white, true), T("悬停看讲解 · 拖动移位", 12, "#C3E8D8")), 5, 2, 14, 2);
            handle.Cursor = System.Windows.Input.Cursors.SizeAll;
            handle.MouseLeftButtonDown += (s, e) => { if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove(); };
            teach = B("带我操作", StartTask, true);
            vision = B("开启自绘识别  ·  仅本机", ToggleVision, false, null, "#234E43", white);
            details = B("深入了解", Detail, false, null, "#234E43", white);
            teach.IsEnabled = details.IsEnabled = false;
            var column = Stack(Split(handle, B("退出探索", Close, false, null, "#234E43", white), 0, -1, 4),
                Gap(description, 6, 10, 4, 13), Row(details, teach), Gap(vision, 0, 7));
            column.Width = 292;
            Content = Panel(column, dark, 13, 0, false);
            Closed += (s, e) => { done = true; clock.Stop(); hover?.Cancel(); tip.Dispose(); };
            clock.Tick += async (s, e) => await Follow();
            clock.Start();
        }

        async Task Follow()
        {
            if (done)
                return;
            try
            {
                var point = Forms.Cursor.Position;
                var window = GetAncestor(WindowFromPoint(point), 2);
                var foreground = GetForegroundWindow();
                var now = DateTime.UtcNow;
                if (previousWindow != window || previousForeground != foreground ||
                    Math.Abs(point.X - previous.X) + Math.Abs(point.Y - previous.Y) > 3)
                {
                    previous = point;
                    previousWindow = window;
                    previousForeground = foreground;
                    ResetHover();
                    return;
                }
                if (ready && last != null && !expanded && (now - lastMove).TotalMilliseconds >= 1250 && last.Usable)
                {
                    expanded = true;
                    details.Content = LabelAvailable ? "标注图标" : "收起讲解";
                    description.Text = last.Long;
                    tip.Present(point, last.Long);
                }
                if (pending || window == IntPtr.Zero || (now - lastMove).TotalMilliseconds < 175 ||
                    (ready && (last.CanInspect || (now - lastRead).TotalSeconds < 2)))
                    return;
                int pid = Pid(window);
                if (pid == OwnPid || pid == 0)
                    return;
                pending = true;
                try
                {
                    var id = requestId;
                    hover = new CancellationTokenSource();
                    var reader = new DrawnIcon(window, pid, point, hover.Token);
                    bool enabled = pixels;
                    bool offer = enabled && owner != null && owner.OfferIconQuestion;
                    var card = await Task.Run(() => reader.Inspect(enabled, memory, offer));
                    if (done || id != requestId || previousWindow != window || window != GetAncestor(WindowFromPoint(point), 2) ||
                        foreground != GetForegroundWindow() || Forms.Cursor.Position != point || Pid(window) != pid)
                        return;
                    lastRead = DateTime.UtcNow;
                    if (!ready || last?.Short != card.Short || !tip.Visible)
                    {
                        last = card;
                        expanded = false;
                        details.Content = LabelAvailable ? "标注图标" : "深入了解";
                        description.Text = card.Short;
                        details.IsEnabled = card.Usable || LabelAvailable;
                        teach.Content = card.LocalCrop == null ? "带我操作" : "只问图标";
                        teach.IsEnabled = card.LocalCrop != null || (route != null && card.Usable);
                        tip.Present(point, card.Short);
                    }
                    ready = true;
                }
                finally { hover?.Dispose(); hover = null; pending = false; }
            }
            catch { if (!done) tip.Hide(); }
        }
    }

    internal partial class Main
    {
        internal IconTemplate[] ExplorerIcons() => data.icons.ToArray();
        internal string SaveExplorerIcon(IconTemplate entry)
        {
            if (data.icons.Exists(x => string.Equals(x.app, entry.app, StringComparison.OrdinalIgnoreCase) &&
                (x.name == entry.name || x.sample == entry.sample)))
                return "已有同名或相同图标，请先在「图标记忆」核对或删除旧记录。";
            if (data.icons.Count >= 64)
                return "已保存 64 项。请先在「图标记忆」中清理旧记录。";
            data.icons.Add(entry);
            if (Save())
                return null;
            data.icons.Remove(entry);
            return "保存失败，请检查本机存储空间。";
        }
    }
}
