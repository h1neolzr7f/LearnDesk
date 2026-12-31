using System;
using System.Drawing;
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
                AutoSize = true, MaximumSize = new Size(315, 0), Location = new Point(15, 12),
                Font = new Font("Microsoft YaHei UI", 10), ForeColor = Color.White, UseMnemonic = false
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
            if (!Visible) Show();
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
        DateTime lastMove;
        DateTime lastRead;
        static readonly int OwnPid = System.Diagnostics.Process.GetCurrentProcess().Id;

        internal static void Start(W.Window source, Action resume = null)
        {
            if (current != null) return;
            var panel = current = new FloatingExplorer();
            var prior = source.WindowState;
            source.Closed += ClosedParent;
            void ClosedParent(object s, EventArgs e) { panel.Close(); }
            panel.Closed += (s, e) =>
            {
                current = null;
                source.Closed -= ClosedParent;
                if (source.IsLoaded)
                {
                    source.WindowState = prior;
                    if (!source.IsVisible) source.Show();
                    resume?.Invoke();
                }
            };
            panel.Show();
            if (source is Companion) source.Hide();
            else source.WindowState = W.WindowState.Minimized;
        }

        internal static bool Stop()
        {
            if (current == null) return false;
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
            Left = W.SystemParameters.WorkArea.Right - 300;
            Top = W.SystemParameters.WorkArea.Top + 18;
            var handle = Gap(Stack(T("自由探索", 15, white, true), T("悬停看讲解 · 拖动移位", 12, "#C3E8D8")), 5, 2, 14, 2);
            handle.Cursor = System.Windows.Input.Cursors.SizeAll;
            handle.MouseLeftButtonDown += (s, e) => { if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove(); };
            Content = Panel(Row(handle, B("退出探索", Close)), dark, 10, 0, false);
            Closed += (s, e) => { done = true; clock.Stop(); tip.Dispose(); };
            clock.Tick += async (s, e) => await Follow();
            clock.Start();
        }

        async Task Follow()
        {
            if (done) return;
            try
            {
                var point = Forms.Cursor.Position;
                var window = GetAncestor(WindowFromPoint(point), 2);
                var now = DateTime.UtcNow;
                if (previousWindow != window || Math.Abs(point.X - previous.X) + Math.Abs(point.Y - previous.Y) > 3)
                {
                    previous = point;
                    previousWindow = window;
                    lastMove = now;
                    ready = false;
                    tip.Hide();
                    return;
                }
                if (pending || window == IntPtr.Zero || (now - lastMove).TotalMilliseconds < 175 ||
                    (ready && (now - lastRead).TotalSeconds < 2)) return;
                int pid = Pid(window);
                if (pid == OwnPid || pid == 0) return;
                pending = true;
                try
                {
                    var description = await Task.Run(() => Explore.Read(new W.Point(point.X, point.Y), pid));
                    if (done || previousWindow != window || window != GetAncestor(WindowFromPoint(point), 2) || Forms.Cursor.Position != point) return;
                    lastRead = DateTime.UtcNow;
                    ready = true;
                    tip.Present(point, description);
                }
                finally { pending = false; }
            }
            catch { if (!done) tip.Hide(); }
        }
    }
}
