using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Threading;
using System.Threading.Tasks;
using static Study.UI;
using static Study.Engine;
namespace Study
{
    internal partial class Main
    {
        internal static Hint[] Walk() => new[]{
   new Hint{step="输入是 21。先猜结果，再点「运行示例」。",find="运行示例",evidence="实验结果 2121",verify="visible",why="input() 读入字符串，乘 2 会把字符串重复两次。",check="看到 2121。"},
   new Hint{step="现在点「换成整数」，观察第一行多了什么。",find="换成整数",evidence="已切换到整数乘法",verify="visible",why="int() 把符合格式的数字文字转成整数。",check="代码中出现 int(input())。"},
   new Hint{step="再点「运行示例」。同样的输入，这次结果是多少？",find="运行示例",evidence="实验结果 42",verify="visible",why="整数相乘是算术运算。",check="输出变成 42。"}};
        void Help()
        {
            Dialogue("怎样用知径学习", Stack(
             T("01    从一次离线跟练开始", 16, ink, true, 4), T("点「开始图标练习」，在界面示意中按橙框找文件、搜索、运行和调试、断点与调试控制台。点错可了解对应工具用途。接着点「带我操作」→「真实窗口跟练」，在自己的 VS Code 中对照浮窗小图操作。", 14, muted, false, 14),
             T("02    直接在软件里练", 16, ink, true, 4), T("点「认识软件」选择窗口，按编号看区域，点「原窗口看分区」显示位置。练习具体任务时，点「任务路线」→「软件带练」。选中任务，先打开对应的软件，再选择练习窗口。识别不准时点「校准位置」。办公软件用专属文件可以在保存后核对。把 AI 的回答存为任务，也能自己添加步骤。", 14, muted, false, 14),
             T("03    在其他软件里找按钮", 16, ink, true, 4), T("在工作台点「自由探索」，鼠标停在图标上就能查看讲解。遇到没有名称的图标可点「开启自绘识别」，确认后切回目标窗口，指向图标中央约 1 秒。本次探索结束后会自动关闭。要找具体功能时，切到目标窗口按 Ctrl + Alt + F8，输入名字搜索并标出。只知道目标时，在右侧描述，选取候选后到工作台发送。界面变化后请重新读取。按 Ctrl + Alt + F7 停止标注。", 14, muted, false, 14),
             T("04    带着教材提问", 16, ink, true, 4), T("工作台支持导入 Markdown、文本、DOCX、PDF、字幕和部分源码。核对材料，删除密钥等敏感内容。分步骤学习后，选「出题考我」检验理解。", 14, muted, false, 14),
             T("05    确认模型和数据范围", 16, ink, true, 4), T("默认调用 DSH，或配置兼容 Chat Completions 的接口。请核对发送清单。图片需在模型设置和取景页分别勾选。开启图片识别时，先遮挡隐私再发送。服务可能产生费用。", 14, muted, false, 14),
             T("06    进度与验证", 16, ink, true, 4), T("已知目标控件的勾选、选中或出现等状态变化可用于验证。其他步骤由你确认。在侧栏点「学习记录」可接续，课程进度按答题结果计算。", 14, muted)), "知道了");
        }
        void StartLesson()
        {
            if (labRunning)
            {
                Lab();
                Say("请等这次实验运行完再开始跟练。");
                return;
            }
            try
            {
                PythonLab.Exe();
            }
            catch (Exception ex) { Go(2); Say(ex.Message + " 也可以先做下方的离线练习。"); return; }
            Lab();
            if (lab.WindowState == WindowState.Minimized)
                lab.WindowState = WindowState.Normal;
            setupTour?.Invoke();
            TourStep(0);
        }
        int stage = -1;
        Action<int> markLab;
        void TourStep(int index)
        {
            StopGuide();
            if (lab == null || closing)
                return;
            stage = index;
            markLab?.Invoke(index);
            if (index >= 3)
            {
                var key = "Python 跟练 · 文本与整数";
                if (!data.learned.Contains(key))
                    data.learned.Add(key);
                var t = new Topic { title = key };
                t.messages.Add(new Turn { question = key, steps = Walk().ToList(), index = 2, done = true });
                SaveRecord(t);
                if (!data.cards.Any(c => c.title == "输入 21，为什么先输出 2121，后输出 42？"))
                    data.cards.Insert(0, new Card { title = "输入 21，为什么先输出 2121，后输出 42？", body = "input() 返回字符串，乘二会重复拼接。int() 将数字文本转成整数，相乘才是数值计算。" });
                if (Save() && !Busy)
                    Say("三步已验证。复习卡片已保存，工作台内容保持原样。");
                return;
            }
        }
        void StopTour()
        {
            if (stage < 0)
                return;
            stage = -1;
            markLab?.Invoke(-1);
        }
        void LabCheck(string value)
        {
            if (stage >= 0 && stage < 3 && Walk()[stage].evidence == value)
                TourStep(stage + 1);
        }
    }
}
