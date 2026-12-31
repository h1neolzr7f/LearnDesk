using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Speech.Synthesis;
using System.Threading;
using System.Runtime.InteropServices;
using static Study.Engine;
using static Study.UI;
using US = System.Windows;
using Brush = System.Windows.Media.Brush;
using File = System.IO.File;
namespace Study
{
    internal static partial class UI
    {
        public const string ink = "#173C34", muted = "#546E65", accent = "#116952", pale = "#E1F4E9", stroke = "#DDE7E0", paper = "#F5F8F5", white = "#FFFFFF", dark = "#103D34", orange = "#AE471B";
        public static Brush C(string hex)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }
        public static TextBlock T(string s, double size = 14, string color = ink, bool bold = false, double bottom = 0)
        {
            return new TextBlock
            {
                Text = s ?? "",
                TextWrapping = TextWrapping.Wrap,
                FontSize = size,
                Foreground = C(color),
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                LineHeight = Math.Ceiling(size * 1.62),
                Margin = new Thickness(0, 0, 0, bottom),
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        public static TextBlock Icon(string s, double size = 16, string color = accent)
        {
            var t = T(s, size, color);
            t.FontFamily = new FontFamily("Segoe MDL2 Assets");
            t.LineHeight = double.NaN;
            t.TextWrapping = TextWrapping.NoWrap;
            return t;
        }
        public static StackPanel Stack(params UIElement[] children)
        {
            var s = new StackPanel();
            foreach (var c in children)
            if (c != null)
                s.Children.Add(c);
            return s;
        }
        public static WrapPanel Row(params UIElement[] els)
        {
            var r = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            foreach (var a in els)
            if (a != null)
                r.Children.Add(a);
            return r;
        }
        public static Grid Split(UIElement left, UIElement right, double x = 0, double y = 0, double gap = 16)
        {
            var g = new Grid();
            foreach (double i in new[] { x, gap == 0 ? .01 : gap, y })
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 0 ? new GridLength(1, GridUnitType.Star) : i < 0 ? GridLength.Auto : new GridLength(i) });
            Grid.SetColumn(right, 2);
            g.Children.Add(left);
            g.Children.Add(right);
            return g;
        }
        public static Border Panel(UIElement inner, string bg = white, double padding = 20, double radius = 14, bool edge = true)
        {
            return new Border { Background = C(bg), BorderBrush = C(edge ? stroke : bg), BorderThickness = new Thickness(edge ? 1 : 0), Padding = new Thickness(padding), CornerRadius = new CornerRadius(radius), Child = inner };
        }
        public static Border Badge(string msg, string bg = pale, string color = accent)
        {
            var b = Panel(T(msg, 12, color, true), bg, 0, 8, false);
            b.HorizontalAlignment = HorizontalAlignment.Left;
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Padding = new Thickness(10, 4, 10, 4);
            return b;
        }
        public static A Gap<A>(A e, double l = 0, double t = 0, double r = 0, double b = 0) where A : FrameworkElement
        {
            e.Margin = new Thickness(l, t, r, b);
            return e;
        }
        public static ScrollViewer Scroll(UIElement element) => new ScrollViewer { Content = element, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.VerticalOnly };
        static ControlTemplate button = (ControlTemplate)XamlReader.Parse(@"<ControlTemplate TargetType='Button' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><Border x:Name='b' CornerRadius='11' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#36AD99'/><Setter TargetName='b' Property='Opacity' Value='0.87'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#22BEAE'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.62'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.46'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
        public static Button B(string label, Action act, bool main = false, string icon = null, string bg = null, string fg = null)
        {
            var color = fg ?? (main ? white : ink);
            var b = new Button
            {
                Background = C(bg ?? (main ? accent : white)),
                Foreground = C(color),
                BorderBrush = C(bg ?? (main ? accent : stroke)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 8, 13, 8),
                Template = button,
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 6),
                FontSize = 14,
                Content = icon == null ? (object)label : Row(Gap(Icon(icon, 15, color), 0, 0, 9), T(label, 14, color, true))
            };
            System.Windows.Automation.AutomationProperties.SetName(b, label);
            b.Click += (o, e) => act();
            return b;
        }
        public static TextBox Input(string val = "", double h = 39, bool multi = false)
        {
            var t = new TextBox
            {
                Text = val ?? "",
                Height = h,
                AcceptsReturn = multi,
                TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap,
                VerticalContentAlignment = multi ? VerticalAlignment.Top : VerticalAlignment.Center,
                VerticalScrollBarVisibility = multi ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden,
                FontSize = 14,
                Padding = new Thickness(10, 7, 10, 7),
                BorderBrush = C(stroke),
                Background = C("#F8FBF9"),
                Foreground = C(ink)
            };
            t.Resources[typeof(Border)] = new Style(typeof(Border)) { Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(8)) } };
            return t;
        }
        public static CheckBox Check(string title, bool initial, Action<bool> change = null)
        {
            var c = new CheckBox { Template = checkboxTemplate, Content = T(title, 14), IsChecked = initial, VerticalContentAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, Margin = new Thickness(0, 5, 12, 5) };
            System.Windows.Automation.AutomationProperties.SetName(c, title);
            c.Click += (o, e) => change?.Invoke(c.IsChecked == true);
            return c;
        }
        public static ComboBox Combo(string[] choices, int i, Action<int> change = null)
        {
            var c = new ComboBox { Template = comboTemplate, Cursor = Cursors.Hand, Foreground = C(ink), ItemContainerStyle = new Style(typeof(ComboBoxItem)) { Setters = { new Setter(Control.PaddingProperty, new Thickness(9, 6, 9, 6)) } }, ItemsSource = choices, SelectedIndex = i, Height = 36, MinWidth = 138, VerticalContentAlignment = VerticalAlignment.Center, FontSize = 14, Padding = new Thickness(10, 4, 5, 4) };
            c.SelectionChanged += (o, e) => change?.Invoke(c.SelectedIndex);
            return c;
        }
        public static BitmapImage Picture(byte[] b)
        {
            var im = new BitmapImage();
            using (var ms = new MemoryStream(b))
            {
                im.BeginInit();
                im.CacheOption = BitmapCacheOption.OnLoad;
                im.StreamSource = ms;
                im.EndInit();
                im.Freeze();
            }
            return im;
        }
        public static void Copy(string s)
        {
            try
            {
                Clipboard.SetText(s ?? "");
            }
            catch { MessageBox.Show("剪贴板暂时被占用，请重试。"); }
        }
        public static string Cut(string s, int n)
        {
            s = (s ?? "").Trim().Replace("\r", " ").Replace("\n", " ");
            return s.Length <= n ? s : s.Substring(0, n) + "…";
        }
        public static bool Confirm(string msg) => MessageBox.Show(msg, "知径  ·  LearnDesk", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;
    }
    internal partial class Main : Window
    {
        Data data; Topic topic; Shot shot; Guide guide; CancellationTokenSource pending; SpeechSynthesizer voice;
        readonly List<Lesson> lessons = Lesson.Read();
        readonly DockPanel root = new DockPanel(); readonly StackPanel nav = Stack(); readonly ContentControl body = new ContentControl();
        TextBlock status, provider, location; Button cancel; IntPtr handle; int page = 0, mode = 0; bool asking, closing;
        string draft = "", doc = "", docName = "", filter = "", courseFilter = "", notice = "", keyCache = "";
        string[] modes = { "分步带练", "只找位置", "讲透原理", "分析报错", "带读项目", "出题考我" };
        string[] labels = { "学习工作台", "屏幕定位", "实操课程", "学习记录", "复习卡片", "模型与偏好", "任务路线" };
        string[] symbols = { "\uE80F", "\uE81E", "\uE82D", "\uE81C", "\uE734", "\uE713", "\uE8FD" };
        bool Busy => pending != null;
        public Main()
        {
            data = Data.Load();
            keyCache = data.key;
            topic = new Topic();
            Title = "知径   ·   LearnDesk";
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontSize = 14;
            Foreground = C(ink);
            Width = Math.Min(1190, SystemParameters.WorkArea.Width * .96);
            Height = Math.Min(845, SystemParameters.WorkArea.Height * .94);
            MinWidth = Math.Min(870, SystemParameters.WorkArea.Width);
            MinHeight = Math.Min(570, SystemParameters.WorkArea.Height);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = C(paper);
            root.Background = C(paper);
            Content = root;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            var side = new DockPanel { Width = 187, Background = C(white) };
            DockPanel.SetDock(side, Dock.Left);
            root.Children.Add(side);
            var brand = Gap(Row(Emblem(), Gap(Stack(T("知径", 21, ink, true), T("LearnDesk", 12, muted, true)), 11)), 23, 21, 0, 26);
            DockPanel.SetDock(brand, Dock.Top);
            side.Children.Add(brand);
            FrameworkElement Shortcut(string title, int n)
            {
                var keys = Panel(T("Ctrl Alt F" + n, 11, muted, true), paper, 4, 5, false);
                return Gap(Split(T(title, 12, muted), keys, 0, -1, 3), 0, 0, 0, 6);
            }
            var keysPanel = Stack(T("快捷键", 12, muted, true, 10), Shortcut("读取窗口", 8), Shortcut("唤起陪练", 9), Shortcut("结束标注", 7));
            var foot = Gap(Stack(keysPanel,
              Gap(B("使用指南", Help, false, "\uE897", paper, accent), 0, 14)), 18, 10, 18, 19);
            side.SizeChanged += (o, e) =>
            {
                keysPanel.Visibility = side.ActualHeight < 735 ? Visibility.Collapsed : Visibility.Visible;
                brand.Margin = side.ActualHeight < 625 ? new Thickness(23, 10, 0, 10) : new Thickness(23, 21, 0, 26);
                foot.Margin = side.ActualHeight < 625 ? new Thickness(18, 0, 18, 6) : new Thickness(18, 10, 18, 19);
            };
            DockPanel.SetDock(foot, Dock.Bottom);
            side.Children.Add(foot);
            side.Children.Add(Scroll(Gap(nav, 13, 0, 13)));
            var top = new DockPanel();
            DockPanel.SetDock(top, Dock.Top);
            root.Children.Add(top);
            provider = T("", 13, accent, true);
            location = T("", 17, ink, true);
            var switcher = Gap(B("切换模型", () => Go(5)), 0);
            switcher.Content = Row(Gap(Icon("\uE950", 15), 0, 0, 9), provider, Gap(Icon("\uE70D", 11), 13));
            var head = Gap(Split(location, switcher, 0, -1), 30, 15, 30, 13);
            top.Children.Add(head);
            var bar = new DockPanel { Background = C(white) };
            DockPanel.SetDock(bar, Dock.Bottom);
            root.Children.Add(bar);
            cancel = Gap(B("停止", () => pending?.Cancel()), 0, 4, 22, 4);
            cancel.Visibility = Visibility.Collapsed;
            DockPanel.SetDock(cancel, Dock.Right);
            bar.Children.Add(cancel);
            status = Gap(T("", 13, muted), 23, 9, 14, 9);
            bar.Children.Add(status);
            root.Children.Add(body);
            SourceInitialized += (o, e) =>
            {
                handle = new WindowInteropHelper(this).Handle;
                var src = HwndSource.FromHwnd(handle);
                src.AddHook(Messages);
                var lost = new List<string>();
                for (int k = 7; k <= 9; k++)
                if (!RegisterHotKey(handle, 1010 + k, 0x4003, (uint)(0x6F + k)))
                    lost.Add("F" + k);
                Say(Data.error != "" ? Data.error : lost.Count > 0 ? "快捷键被占用 · " + string.Join("、", lost) + "，可使用界面按钮。" : "本机定位已就绪    ·    提问会调用所选模型，可能产生费用。");
            };
            Closing += (o, e) => { if (!StopGuide()) e.Cancel = true; };
            Closed += (o, e) => { closing = true; FloatingExplorer.Stop(); for (int k = 7; k <= 9; k++) UnregisterHotKey(handle, 1010 + k); pending?.Cancel(); StopGuide(); shot?.Dispose(); voice?.Dispose(); };
            Go(0);
        }
        IntPtr Messages(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x312)
            {
                handled = true;
                var id = w.ToInt32() - 1010;
                var fg = GetForegroundWindow();
                Dispatcher.InvokeAsync(() => { if (asking || closing) return; if (FloatingExplorer.Stop()) return; if (id == 7) { if (companion != null) { companion.Close(); return; } StopGuide(); Say("标注已结束。"); } else if (id == 8) { if (!StopGuide()) return; ReadScreen(fg); } else { if (!StopGuide()) return; Front(); showCoach = true; Go(0); composer?.Focus(); } });
            }
            return IntPtr.Zero;
        }
        void Say(string s)
        {
            notice = s;
            status.Text = s;
        }
        bool Save()
        {
            try
            {
                data.Save();
                return true;
            }
            catch (Exception) { Say("本机保存失败，当前更改仅在内存中。请检查数据目录权限及可用空间。"); return false; }
        }
        void Front()
        {
            if (!IsVisible)
                Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
            SetForegroundWindow(handle);
        }
        bool StopGuide()
        {
            overlay?.Close();
            overlay = null;
            guide?.Close();
            guide = null;
            if (companion == null)
                return true;
            shuttingCoach = true;
            try
            {
                companion.Close();
            }
            finally { shuttingCoach = false; }
            return companion == null;
        }
        void Go(int i)
        {
            if ((Busy || asking) && !closing)
            {
                Say("正在处理，请稍候或点击停止。");
                return;
            }
            if (!StopGuide())
                return;
            page = i;
            if (i != 0) landing = false;
            nav.Children.Clear();
            foreach (int j in new[] { 0, 6, 1, 2, 3, 4, 5 })
            {
                int k = j;
                if (k == 0 || k == 3 || k == 5)
                    nav.Children.Add(Gap(T(k == 0 ? "学习" : k == 3 ? "我的资料" : "设置", 12, muted, true), 15, k == 0 ? 0 : 20, 0, 8));
                var btn = B(labels[j], () => { if (k == 0) { showCoach = false; landing = true; } Go(k); }, false, symbols[j], i == k ? accent : white, i == k ? white : "#446459");
                btn.HorizontalContentAlignment = HorizontalAlignment.Left;
                btn.Padding = new Thickness(15, 10, 9, 10);
                nav.Children.Add(Gap(btn, 0, 0, 0, 4));
            }
            location.Text = i == 7 ? "分区导览" : i == 0 ? labels[i] : i == 6 ? "动手学" : i <= 2 ? "学习" : i <= 4 ? "我的资料" : "设置";
            provider.Text = data.api ? "API    ·    " + Cut(data.model, 22) : data.isolate ? "DSH · 隔离模式" : dshLabel == "" ? "DeepSeek Harness" : "上次查看 · " + Cut(dshLabel.Split('/').Last(), 24);
            FrameworkElement c = i == 7 ? Overview() : i == 0 ? Home() : i == 1 ? LocatePage() : i == 2 ? Library() : i == 3 ? HistoryPage() : i == 4 ? Reviews() : i == 6 ? Courses() : Preferences();
            c.MaxWidth = 1060;
            body.Content = Scroll(Gap(c, 30, 2, 30, 24));
        }
        public void Navigate(int i) => Go(i);
        async Task Work(string msg, Func<CancellationToken, Task> proc)
        {
            if (Busy)
                return;
            var token = pending = new CancellationTokenSource(TimeSpan.FromSeconds(195));
            cancel.Visibility = Visibility.Visible;
            body.IsEnabled = nav.IsEnabled = false;
            Say(msg);
            try
            {
                await proc(token.Token);
            }
            catch (OperationCanceledException) { Say("操作已停止或超时。服务商可能已处理发出的请求。"); }
            catch (Exception ex) { string m = ex.GetBaseException().Message; if (!string.IsNullOrWhiteSpace(keyCache)) m = m.Replace(keyCache, "***"); Say("暂时无法完成   ·   " + Cut(m, 160)); }
            finally { token.Dispose(); pending = null; cancel.Visibility = Visibility.Collapsed; body.IsEnabled = nav.IsEnabled = true; }
        }
        void Speak(string s)
        {
            try
            {
                if (voice == null)
                    voice = new SpeechSynthesizer();
                voice.SpeakAsyncCancelAll();
                if (!string.IsNullOrEmpty(s))
                    voice.SpeakAsync(s);
            }
            catch { Say("系统缺少可用的语音，请安装 Windows 语音包。"); }
        }
        void StoreTopic()
        {
            SaveRecord(topic);
        }
        void SaveRecord(Topic record)
        {
            if (!data.remember)
                return;
            data.topics.Remove(record);
            record.at = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            data.topics.Insert(0, record);
            if (data.topics.Count > 100)
                data.topics.RemoveAt(100);
            Save();
        }
        void Fresh()
        {
            if (Busy)
                return;
            topic = new Topic();
            showCoach = false;
            includeHistory = true;
            mode = 0;
            draft = "";
            doc = docName = "";
            ForgetShot();
            Go(0);
        }
        void ForgetShot()
        {
            StopGuide();
            shot?.Dispose();
            shot = null;
            boundShot = null;
            sentItems.Clear();
            attach = false;
            filter = "";
        }
        void Memorize(string title, string text)
        {
            if (data.cards.Any(c => c.title == title && c.body == text))
            {
                Say("这条内容已在复习卡片中。");
                return;
            }
            data.cards.Insert(0, new Card { title = title, body = text });
            Say("已收藏到复习卡片。");
            Save();
        }
        FrameworkElement Heading(string title, string desc, FrameworkElement act = null)
        {
            var s = Stack(T(title, 25, ink, true, 3), T(desc, 13, muted));
            return Gap(act == null ? (FrameworkElement)s : Split(s, act, 0, -1), 0, 2, 0, 18);
        }
    }
    public static class AppEntry
    {
        [STAThread]
        public static void Main()
        {
            bool first;
            using (var single = new Mutex(true, @"Local\LearnDesk.User.10", out first))
            {
                if (!first)
                {
                    var p = System.Diagnostics.Process.GetCurrentProcess();
                    foreach (var q in System.Diagnostics.Process.GetProcessesByName(p.ProcessName))
                    if (q.Id != p.Id && q.MainWindowHandle != IntPtr.Zero)
                    {
                        ShowWindow(q.MainWindowHandle, 9);
                        SetForegroundWindow(q.MainWindowHandle);
                        break;
                    }
                    return;
                }
                try
                {
                    var app = new Application();
                    app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                    app.DispatcherUnhandledException += (o, e) => { e.Handled = true; MessageBox.Show("这一步遇到问题。请重新选择窗口或检查本地配置。", "知径"); };
                    app.Run(new Main());
                }
                catch (Exception) { MessageBox.Show("请确认安装文件完整且数据目录可读写。", "知径启动失败"); }
            }
        }
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int mode);
    }
}
