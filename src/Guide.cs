using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Linq;
using static Study.Engine;
namespace Study
{
    internal class Marker : Form
    {
        public Marker()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Fuchsia;
            TransparencyKey = BackColor;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
        }
        public void MoveTo(Rectangle area)
        {
            area.Inflate(7, 7);
            if (area != Bounds)
            {
                Bounds = area;
                Invalidate();
            }
        }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80;
                return p;
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            using (var white = new Pen(Color.White, 6))
            using (var orange = new Pen(Color.FromArgb(250, 81, 15), 4))
            {
                var r = new Rectangle(4, 4, ClientSize.Width - 8, ClientSize.Height - 8);
                e.Graphics.DrawRectangle(white, r);
                e.Graphics.DrawRectangle(orange, r);
            }
        }
    }
    internal class Guide : Form
    {
        readonly Marker frame = new Marker(); readonly System.Windows.Threading.DispatcherTimer timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) };
        readonly IntPtr owner; readonly Item item; readonly Shot shot; readonly Hint hint; readonly Action<bool, string> finish;
        readonly Label status, text; Rectangle rect; int tick; bool running, ending; readonly bool verify; readonly System.Collections.Generic.List<Item> baseline;
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= 0x08000000 | 0x80;
                return p;
            }
        }
        internal bool HasOwnFocus => GetForegroundWindow() == Handle || GetForegroundWindow() == frame.Handle;
        public Guide(Shot shot, Item item, Rectangle rect, Hint hint, Action<bool, string> finish, bool check, bool exercise = false, System.Collections.Generic.List<Item> baseline = null)
        {
            this.shot = shot;
            this.item = item;
            this.hint = hint;
            this.finish = finish;
            owner = shot.H;
            this.rect = rect;
            this.baseline = baseline;
            verify = baseline != null && check && item.element != null && hint != null && !string.IsNullOrWhiteSpace(hint.evidence) && !string.IsNullOrWhiteSpace(hint.verify) && hint.verify != "manual";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(16, 61, 52);
            ForeColor = Color.White;
            AutoScaleMode = AutoScaleMode.None;
            float s = Math.Max(1, Screen.FromRectangle(rect).Bounds.Width / 2300f);
            int D(int n) => (int)(n * s);
            ClientSize = new Size(D(385), D(145));
            Label Lab(string msg, int x, int y, int w, int h, int size, Color c)
            {
                var t = new Label { Text = msg, ForeColor = c, Font = new Font("Microsoft YaHei UI", D(size), FontStyle.Regular, GraphicsUnit.Pixel), AutoEllipsis = true, UseMnemonic = false, Bounds = new Rectangle(D(x), D(y), D(w), D(h)) };
                Controls.Add(t);
                return t;
            }
            void Act(string title, int x, int w, Action action, bool main)
            {
                var b = new Button { Text = title, Cursor = Cursors.Hand, TabStop = false, Font = new Font("Microsoft YaHei UI", D(13), FontStyle.Regular, GraphicsUnit.Pixel), Bounds = new Rectangle(D(x), D(100), D(w), D(32)), FlatStyle = FlatStyle.Flat, ForeColor = main ? BackColor : Color.White, BackColor = main ? Color.FromArgb(117, 228, 196) : Color.FromArgb(50, 93, 81) };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (o, e) => action();
                Controls.Add(b);
            }
            status = Lab(verify ? "知径    /    等待验证 · " + hint.evidence : "知径    /    " + (item.role == "OCR" || item.element == null ? "图像参考位置，请核对" : "已定位 · 请自己操作"), 15, 10, 356, 24, 13, Color.FromArgb(129, 231, 203));
            text = Lab(hint?.step ?? item.name, 15, 36, 356, 61, 15, Color.White);
            Act("返回陪练", 15, 94, () => End(false, "已返回，保留当前进度。"), false);
            Act("重新指示", 117, 94, () => { if (frame.Visible) frame.Hide(); tick = 0; SetForegroundWindow(owner); }, false);
            Act(exercise ? "退出练习" : hint == null ? "知道了" : "我已完成", 219, 148, () => End(!exercise, exercise ? "练习已暂停。" : "由你确认完成。"), true);
            DockNear();
            timer.Tick += async (o, e) => await Poll();
            Shown += (o, e) => { frame.MoveTo(rect); frame.Show(); if (HasOwnFocus) SetForegroundWindow(owner); timer.Start(); };
            FormClosed += (o, e) => { ending = true; timer.Stop(); frame.Close(); };
        }
        void DockNear()
        {
            var w = Screen.FromRectangle(rect).WorkingArea;
            int x = Math.Min(w.Right - Width - 14, Math.Max(w.Left + 12, rect.Left));
            int y = rect.Bottom + 22;
            if (y + Height > w.Bottom - 10)
                y = rect.Top - Height - 22;
            if (y < w.Top)
                y = w.Bottom - Height - 12;
            Location = new Point(x, y);
        }
        void End(bool passed, string message)
        {
            if (ending)
                return;
            ending = true;
            Close();
            finish(passed, message);
        }
        async Task Poll()
        {
            if (running || ending)
                return;
            running = true;
            try
            {
                tick++;
                if (HasOwnFocus)
                    SetForegroundWindow(owner);
                if (!shot.Current)
                {
                    End(false, "目标窗口已关闭或最小化。");
                    return;
                }
                if (GetForegroundWindow() != owner)
                {
                    frame.Hide();
                    End(false, "已切换窗口，请对新窗口重新取景。");
                    return;
                }
                if (verify && tick % 3 == 0)
                {
                    var task = Task.Run(() => Scan(owner, 1300));
                    if (await Task.WhenAny(task, Task.Delay(2100)) == task && task.Status == TaskStatus.RanToCompletion && !ending && shot.Current && GetForegroundWindow() == owner && hint.Done(baseline, task.Result))
                    {
                        End(true, "已验证 · " + hint.evidence);
                        return;
                    }
                }
                if (ending)
                    return;
                Rectangle r;
                if (item.element == null)
                {
                    if (tick > 20 || Box(owner) != shot.Original || !shot.Similar(rect, true))
                    {
                        frame.Hide();
                        End(false, "图像参考已过期，请重新取景。");
                        return;
                    }
                    r = rect;
                }
                else
                {
                    var task = Task.Run(() => item.Bounds());
                    if (await Task.WhenAny(task, Task.Delay(1100)) != task)
                    {
                        End(false, "读取控件超时，请重新取景。");
                        return;
                    }
                    r = await task;
                }
                if (ending)
                    return;
                if (GetForegroundWindow() != owner)
                {
                    End(false, "已切换窗口，请重新取景。");
                    return;
                }
                if (r.IsEmpty || !OnTop(owner, r))
                {
                    frame.Hide();
                    status.Text = "位置已改变  ·  请核对结果或返回";
                }
                else if (tick < 65)
                {
                    if (rect != r)
                    {
                        rect = r;
                        DockNear();
                    }
                    frame.MoveTo(rect);
                    if (!frame.Visible)
                        frame.Show();
                }
                else
                    frame.Hide();
                if (tick >= 150)
                    End(false, "指引已暂停，未自动判定完成。");
            }
            catch { if (!ending) End(false, "界面发生变化，已停下指引。"); }
            finally { running = false; }
        }
    }
}
