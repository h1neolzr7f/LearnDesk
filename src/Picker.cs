using System;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using static Study.Engine;
using static Study.UI;
namespace Study
{
    public static partial class Engine
    {
        delegate bool Each(IntPtr h, IntPtr arg);
        [DllImport("user32.dll")] static extern bool EnumWindows(Each cb, IntPtr arg);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder title, int size);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int how);
        internal static string WindowTitle(IntPtr h)
        {
            var title = new StringBuilder(420);
            GetWindowText(h, title, title.Capacity);
            return title.ToString();
        }
        internal static List<Tuple<IntPtr, int, string, string>> OpenWindows()
        {
            int me = Process.GetCurrentProcess().Id;
            var rows = new List<Tuple<IntPtr, int, string, string>>();
            EnumWindows((h, a) =>
            {
                try
                {
                    if (!IsWindowVisible(h) || Pid(h) == me)
                        return true;
                    var title = WindowTitle(h);
                    if (title.Trim().Length == 0 || title == "Program Manager")
                        return true;
                    if (!IsIconic(h) && Box(h).Width < 160)
                        return true;
                    rows.Add(Tuple.Create(h, Pid(h), App(h), title));
                }
                catch { }
                return true;
            }, IntPtr.Zero);
            return rows;
        }
        internal static void FocusTarget(IntPtr h)
        {
            if (IsIconic(h))
                ShowWindowAsync(h, 9);
            SetForegroundWindow(h);
        }
    }
    internal partial class Main
    {
        void ChooseTarget() => ChooseTarget(false);
        async void ChooseTarget(bool overview)
        {
            if (Busy || asking)
                return;
            var query = Input();
            var result = Stack();
            var list = Scroll(result);
            list.MaxHeight = Math.Max(180, ActualHeight * .38);
            var rows = OpenWindows();
            Tuple<IntPtr, int, string, string> picked = null;
            void Draw()
            {
                result.Children.Clear();
                foreach (var r in rows.Where(r => (r.Item3 + " " + r.Item4).IndexOf(query.Text.Trim(), StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    var b = B(Cut(r.Item4, 64), () => { picked = r; Window.GetWindow(result).DialogResult = true; });
                    b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                    b.Content = Split(Badge(Cut(r.Item3, 14)), T(Cut(r.Item4, 58), 14), 112, 0, 14);
                    result.Children.Add(b);
                }
                if (result.Children.Count == 0)
                    result.Children.Add(T("没有找到窗口。请先打开软件，再按 Ctrl + Alt + F8。", 14, muted));
            }
            query.TextChanged += (o, e) => Draw();
            query.Loaded += (o, e) => query.Focus();
            Draw();
            if (!Dialogue(overview ? "想认识哪个软件？" : "想在哪个窗口找按钮？", Stack(T("按软件名或窗口标题筛选。点击下方一项即可读取，窗口标题列表只在本机显示。", 13, muted, false, 10), query, Gap(list, 0, 12),
              T(data.pixels ? "当前已开启截图识别，会读取选中窗口所在区域。" : "只在本机读取按钮和菜单名称，不截屏。", 13, accent)), "改用 3 秒倒计时"))
                return;
            if (picked == null)
            {
                Countdown(overview);
                return;
            }
            IntPtr h = picked.Item1;
            int id = picked.Item2;
            if (!IsWindow(h) || Pid(h) != id || WindowTitle(h) != picked.Item4)
            {
                Say("窗口已经变化，请重新选择。");
                return;
            }
            bool ready = false;
            await Work("正在切换到所选窗口…", async ct =>
            {
                FocusTarget(h);
                await Task.Delay(470, ct);
                if (GetForegroundWindow() != h || Pid(h) != id || WindowTitle(h) != picked.Item4)
                    throw new Exception("未能确认原窗口，请手动切过去按 Ctrl + Alt + F8。");
                ready = true;
            });
            if (ready && !closing)
                ReadScreen(h, overview);
        }
    }
}
