using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Study.Engine;

namespace Study
{
    // Temporary labels only. All mouse input stays with the original application.
    internal sealed class RegionOverlay : Form
    {
        readonly Shot target;
        readonly List<Zone> zones;
        readonly int selected;
        readonly Timer timer = new Timer { Interval = 130 };
        readonly DateTime until = DateTime.UtcNow.AddSeconds(8);
        readonly string title;

        internal RegionOverlay(Shot shot, List<Zone> regions, int active)
        {
            target = shot;
            title = WindowTitle(shot.H);
            zones = regions;
            selected = active;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = shot.Area;
            BackColor = TransparencyKey = Color.Fuchsia;
            ShowInTaskbar = false;
            TopMost = true;
            timer.Tick += (sender, args) =>
            {
                if (!target.Current || GetForegroundWindow() != target.H || Box(target.H) != target.Original ||
                    WindowTitle(target.H) != title || DateTime.UtcNow >= until) Close();
            };
            FormClosed += (sender, args) => timer.Dispose();
            Shown += (sender, args) => timer.Start();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var taken = new List<Rectangle>();
            using (var face = new Font("Microsoft YaHei UI", 10, FontStyle.Bold))
            using (var darkBrush = new SolidBrush(Color.FromArgb(14, 55, 49)))
            {
                foreach (int i in Enumerable.Range(0, zones.Count).OrderBy(i => i == selected ? 1 : 0))
                {
                    var z = zones[i];
                    var box = z.Box;
                    box.Offset(-target.Area.Left, -target.Area.Top);
                    box.Inflate(-1, -1);
                    if (box.Width < 2 || box.Height < 2) continue;
                    string text = (i + 1) + "  " + z.Name + (z.Inferred ? " · 推测" : "");
                    int width = TextRenderer.MeasureText(text, face).Width + 16;
                    var label = new Rectangle(Math.Max(0, Math.Min(box.Left, Width - width)), Math.Max(0, Math.Min(box.Top, Height - 29)), width, 29);
                    for (int tries = 0; tries < 8 && taken.Any(r => r.IntersectsWith(label)); tries++)
                        label.Offset(0, label.Bottom + 31 > Height ? -Math.Min(62, label.Y) : 31);
                    taken.Add(label);
                    var tint = i == selected ? Color.FromArgb(255, 163, 70) : Color.FromArgb(99, 224, 191);
                    using (var pen = new Pen(tint, i == selected ? 4 : 2))
                    {
                        e.Graphics.DrawRectangle(pen, box);
                        e.Graphics.FillRectangle(darkBrush, label);
                        e.Graphics.DrawRectangle(pen, label);
                    }
                    TextRenderer.DrawText(e.Graphics, text, face, label, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }

    internal partial class Main
    {
        RegionOverlay overlay;

        async void ShowZones(Shot s, List<Zone> zones)
        {
            if (Busy || asking || closing || shot != s || !s.Current) { Say("原窗口已变化，请重新选择。"); return; }
            StopGuide();
            bool ok = false;
            await Work("正在核对原窗口，分区框将在 8 秒后消失。", async ct =>
            {
                FocusTarget(s.H);
                await Task.Delay(350, ct);
                if (!s.Current || GetForegroundWindow() != s.H || Box(s.H) != s.Original) return;
                var visible = zones.SelectMany(z => z.Tools).Where(t => t.enabled && t.element != null).Take(12).ToList();
                if (visible.Count > 0)
                {
                    var check = Task.Run(() => visible.All(t => t.Bounds() == t.box));
                    if (await Task.WhenAny(check, Task.Delay(1700, ct)) != check || !await check) return;
                }
                ok = s.Current && GetForegroundWindow() == s.H && Box(s.H) == s.Original;
            });
            if (closing) return;
            if (!ok || s != shot)
            {
                Front();
                Say("窗口内容或布局已经变化，重新选择窗口后再看分区。");
                return;
            }
            overlay = new RegionOverlay(s, zones, activeZone);
            overlay.FormClosed += (o, e) => { if (o == overlay) overlay = null; };
            overlay.Show();
        }
    }
}
