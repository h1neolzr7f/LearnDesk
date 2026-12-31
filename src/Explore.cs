using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using static Study.Engine;
using static Study.UI;


namespace Study
{
    // Read only the control requested by the learner. No screenshot, API request or history.
    internal static class Explore
    {
        static readonly Dictionary<string, string> Meanings = new Dictionary<string, string>();

        static Explore()
        {
            void Add(string names, string text)
            {
                foreach (var name in names.Split('|'))
                    Meanings[Adapt.Label(name)] = text;
            }
            Add("资源管理器|Explorer|文件资源管理器", "查看文件夹和文件的层级，在项目里找到要打开的文件。");
            Add("搜索|Search|查找|Find", "输入关键词查找内容。编辑器侧栏的搜索通常可以跨文件查找。");
            Add("源代码管理|源代码控制|Source Control|Source Control Management", "查看哪些文件改过、对比差异，并整理准备提交的更改。");
            Add("运行和调试|Run and Debug", "侧栏图标打开调试视图，可以看变量、调用堆栈和断点。面板内的同名按钮可能会启动程序。");
            Add("断点|Breakpoints", "查看程序会在哪些位置暂停，核对文件和行号。");
            Add("调试控制台|Debug Console", "查看调试消息，在支持的调试会话中还能检查表达式。");
            Add("终端|Terminal", "在当前工作目录输入命令，例如查看路径或运行项目。");
            Add("问题|Problems", "查看编辑器报告的错误和警告，选择一项通常可跳到对应位置。");
            Add("输出|Output", "查看工具、构建任务或扩展的日志，排查运行过程中的问题。");
            Add("扩展|Extensions|插件|Plugins", "查找和管理附加功能，例如语言支持、主题和调试工具。");
            Add("管理|Manage|设置|Settings|偏好设置|Preferences", "调整软件的外观、快捷键和行为。项目设置可能覆盖全局设置。");
            Add("账户|帐户|Accounts|账号", "查看登录身份或切换账户。");
            Add("测试|Testing|Tests", "查看测试用例和运行结果，定位哪些检查没有通过。");
            Add("运行|Run|启动调试|Start Debugging", "启动程序或调试会话，执行前请确认项目和运行配置。");
            Add("停止|Stop", "终止当前运行的任务或调试会话。");
            Add("单步跳过|Step Over", "执行当前语句。遇到函数调用时，通常停在调用之后。");
            Add("单步调试|单步进入|Step Into", "进入当前调用的函数，逐行观察内部执行过程。");
            Add("调用堆栈|Call Stack", "查看程序如何一层层调用到当前暂停的位置。");
            Add("变量|Variables", "查看当前作用域内变量的值。");
            Add("监视|Watch", "跟踪指定表达式，查看每次暂停时的值。");
            Add("保存|Save", "把当前修改写入文件。保存本身不会提交版本。");
            Add("撤销|Undo", "撤回最近的一次可逆操作。");
            Add("重做|Redo", "恢复刚刚撤销的操作。");
            Add("刷新|重新加载|Refresh|Reload", "重新获取当前内容，未保存的输入可能会丢失。");
            Add("更多|更多操作|More|More Actions", "展开当前区域中没有直接显示的命令。");
            Add("新建文件|New File", "创建一个新文件。");
            Add("打开文件夹|Open Folder", "选择工作目录，在一个窗口中浏览整个项目。");
            Add("命令面板|Command Palette", "按功能名称搜索命令，适合还记不住图标位置时使用。");
            Add("加粗|Bold", "让选中的文字变粗，再按一次可取消。");
            Add("自动求和|AutoSum", "为相邻的数字区域插入求和公式，确认前核对范围。");
            Add("新建标签页|New Tab", "打开一个新标签页，保留当前页面。");
            Add("添加|Add", "通常用来新建项目或添加一项，也可能表示放大。先看旁边的工具。");
            Add("关闭|Close", "可能关闭面板、标签或窗口。先确认要关闭的范围和未保存的修改。");
            Add("菜单|Menu", "展开导航或命令列表，常用于找藏起来的工具。");
            Add("确认|Confirm|Apply", "确认选择或应用当前修改。先核对选项。");
            Add("播放或运行|Play", "通常会播放内容、开始预览或执行任务。请先看当前对象和运行配置。");
            Add("暂停|Pause", "临时暂停播放或运行，通常可以继续。");
            Add("筛选|Filter", "按条件只显示一部分内容。找不到项目时可检查筛选条件。");
            Add("打印|Print", "查看打印选项或发送打印任务，先确认设备和页数。");
            Add("编辑|Edit", "进入修改模式，用于更改当前项目的内容或属性。");
            Add("删除|Delete|Remove", "可能移除当前选中内容。请先确认能否恢复。");
            Add("主页|Home", "回到起始页或默认视图。");
            Add("复制|Copy", "把选中内容复制到剪贴板。");
            Add("粘贴|Paste", "把剪贴板内容插入当前位置，留意其中的私人信息。");
            Add("剪切|Cut", "把选中内容移入剪贴板，原处的内容会被移除。");
            Add("下载|Download", "把内容保存到本机，也可能打开下载记录。");
            Add("上传|Upload", "可能把文件发送到服务器，请先核对目标和共享范围。");
            Add("放大|Zoom In", "让当前视图显示更多细节。");
            Add("缩小|Zoom Out", "缩小视图，查看更大范围的内容。");
            Add("后退|Back", "返回上一个位置，也可能表示上一步。");
            Add("前进|Forward", "转到下一个位置，也可能表示下一步。");
            Add("帮助|Help", "查看当前工具的说明、帮助文档或支持入口。");
            Add("链接|Link", "通常用于添加、复制或打开链接，也可能关联两个对象。");
            Add("收藏|Favorite|Bookmark", "将当前内容加入收藏，或查看之前标记的内容。");
        }

        internal static bool Known(string name) => Meanings.ContainsKey(Adapt.Label(name));

        internal static string Explain(string name, string help)
        {
            if (Meanings.TryGetValue(Adapt.Label(name), out var description))
                return description;
            if (!string.IsNullOrWhiteSpace(help) && help != name)
                return Cut(help, 125);
            return "这个控件没有提供更多说明。可以在软件的帮助或命令面板里搜索它的名字。";
        }

    }

    internal sealed partial class Companion
    {
        const int ExplainKey = 405;
        bool registered, exploring;
        IntPtr coachHandle;
        string explanation;
        DateTime explainUntil;
        Task<string> reading;

        void EnableExplore()
        {
            if (!trip.IsAi) return;
            coachHandle = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(coachHandle).AddHook(OnExploreKey);
            Closing += (sender, args) => BindKey(false);
            RefreshKey();
        }

        void BindKey(bool active)
        {
            if (active == registered) return;
            if (active)
                registered = RegisterHotKey(coachHandle, ExplainKey, 0x4000, 0x71);
            else
            {
                UnregisterHotKey(coachHandle, ExplainKey);
                registered = false;
            }
        }

        void RefreshKey()
        {
            if (coachHandle == IntPtr.Zero) return;
            BindKey(!ended && !paused && !trip.Done && trip.screen.Current && GetForegroundWindow() == trip.screen.H);
        }

        IntPtr OnExploreKey(IntPtr window, int message, IntPtr id, IntPtr data, ref bool handled)
        {
            if (message == 0x312 && id.ToInt32() == ExplainKey)
            {
                handled = true;
                if (registered && trip.screen.Current && GetForegroundWindow() == trip.screen.H)
                    Dispatcher.InvokeAsync(() => InspectIcon());
            }
            return IntPtr.Zero;
        }

        void ExplainFor(string text, int seconds)
        {
            explanation = text;
            explainUntil = DateTime.UtcNow.AddSeconds(seconds);
            Status(text);
        }

        async void InspectIcon()
        {
            if (exploring || ended || !trip.IsAi || trip.Done) return;
            exploring = true;
            try
            {
                if (ended || trip.Done) return;
                var pos = System.Windows.Forms.Cursor.Position;
                var target = trip.screen;
                if (!target.Current || GetForegroundWindow() != target.H || GetAncestor(WindowFromPoint(pos), 2) != target.H)
                {
                    ExplainFor("请把鼠标停在跟练窗口内的图标上。", 4);
                    return;
                }
                if (reading != null && !reading.IsCompleted)
                {
                    ExplainFor("仍在等待软件响应，请稍后再试。", 3);
                    return;
                }
                var reader = new DrawnIcon(target.H, target.ProcessId, pos, System.Threading.CancellationToken.None);
                reading = Task.Run(async () => (await reader.Read(false, new IconTemplate[0])).Long);
                var result = await Task.WhenAny(reading, Task.Delay(1600));
                if (!ended && target.Current && GetForegroundWindow() == target.H && System.Windows.Forms.Cursor.Position == pos)
                    ExplainFor(result == reading ? await reading : "读取超时，请稍后再试。", 9);
            }
            catch (Exception) { if (!ended) ExplainFor("暂时无法读取图标，请重新定位。", 4); }
            finally { exploring = false; }
        }
    }
}
