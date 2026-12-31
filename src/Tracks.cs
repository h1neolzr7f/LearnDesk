using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace Study
{
    public class Track
    {
        public string id = "", name = "", app = "", process = "", prep = "", keywords = "";
        public List<Hint> steps = new List<Hint>();
        public Track()
        {
        }
        internal Track(string key, string software, string apps, string title, string terms, string before, params Hint[] route)
        {
            id = key;
            app = software;
            process = apps;
            name = title;
            keywords = terms;
            prep = before;
            steps = route.ToList();
        }
        internal bool Accept(string exe) => !string.IsNullOrWhiteSpace(exe) && (process == "" || process.Split('|').Contains(exe, StringComparer.OrdinalIgnoreCase));
        internal bool Valid() => !string.IsNullOrWhiteSpace(name) && id != "" && steps != null && steps.Count >= 1 && steps.Count <= 15 && steps.All(x => x != null && !string.IsNullOrWhiteSpace(x.step) && !string.IsNullOrWhiteSpace(x.check));
        internal static Track Match(string q)
        {
            q = Lookup.Normalize(q);
            if (q.Length < 2)
                return null;
            var scores = Built.SelectMany(t => t.keywords.Split('|').Select(k => new { t, k = Lookup.Normalize(k) })).Where(v => q.Contains(v.k)).OrderByDescending(v => v.k.Length);
            return scores.FirstOrDefault()?.t;
        }
        static Hint H(string action, string outcome, string labels = "", string test = "", string copy = "")
        {
            var p = test.Split(':');
            return new Hint { step = action, check = outcome, find = labels, verify = p.Length == 2 ? p[0] : "manual", evidence = p.Length == 2 ? p[1] : "", input = copy };
        }
        const string VS = "VS Code", Code = "Code|Code - Insiders", Browser = "Chrome / Edge", Web = "chrome|msedge", Files = "文件资源管理器", Note = "记事本", Text = "Word / WPS 文字", Sheet = "Excel / WPS 表格", Slides = "PowerPoint / WPS 演示";
        const string blank = "先新建空白练习文档，避免修改工作文件。", book = "先新建空白工作簿，使用第一张空白表。";
        internal static Track[] Built ={
   Orientation.Live(),
   new Track("search",VS,Code,"在项目里找一行代码","项目搜索|全局搜索|跨文件查找","请先打开含 Python 文件的练习文件夹。",
    H("点左侧放大镜「搜索」，也可按 Ctrl+Shift+F。","侧边栏出现跨文件搜索框。","搜索|Search","selected:搜索|Search"),
    H("在搜索框输入 print，再按 Enter。","下方列出含 print 的文件和行号。没有结果时确认项目里有 print。","","","print"),
    H("展开一个文件，点击其中一条匹配的代码。","编辑器跳到该行，匹配文字高亮。"),
    H("点左侧「资源管理器」，也可按 Ctrl+Shift+E。","侧边栏重新显示项目文件树。","资源管理器|Explorer","selected:资源管理器|Explorer")),
   new Track("debug",VS,Code,"给程序打一个断点","断点|打断点|调试程序","先打开有 print 语句的 .py 文件。练习设置标记，无需启动程序。",
    H("按 Ctrl+F，输入 print，按 Enter 后按 Esc。","光标停在一个有 print 的可执行行。","","","print"),
    H("点行号左边的空白边栏，或在该行按 F9。","该行旁边出现红点或空心断点标志。"),
    H("点左侧「运行和调试」，也可按 Ctrl+Shift+D。","侧栏出现调试视图。","运行和调试|Run and Debug","selected:运行和调试|Run and Debug"),
    H("展开「断点」，核对文件名和行号。","列表中的位置对应刚才标记的行。要恢复可在原行再按 F9。","断点|Breakpoints","expanded:断点|Breakpoints")),
   new Track("plugins",VS,Code,"找到 Python 扩展","python扩展|python插件|安装扩展|扩展商店","先打开 VS Code。只查看扩展信息，安装由你决定。",
    H("点左侧「扩展」图标，或按 Ctrl+Shift+X。","侧边栏出现扩展搜索框。","扩展|Extensions","selected:扩展|Extensions"),
    H("在扩展搜索框粘贴下方标识。","出现 Python 扩展。市场搜索需要联网。","","","@id:ms-python.python"),
    H("点开 Python 详情，核对发布者和状态。","发布者应是 Microsoft。看到「安装」表示尚未安装，看到「禁用」表示已启用。","Python")),
   new Track("terminal",VS,Code,"看看当前工作目录","集成终端|打开终端|工作目录","在可信练习文件夹中打开 VS Code，使用 PowerShell 终端。",
    H("从顶栏「终端」选择「新建终端」。菜单折叠时按 Ctrl+Shift+反引号键，通常在 Esc 下方。","下方面板出现终端提示符。","终端|Terminal"),
    H("确认终端类型为 PowerShell。输入下方命令，按 Enter。","输出 Path 和当前目录。其他终端请先切到 PowerShell。","","","Get-Location"),
    H("对照左侧项目根目录和终端路径。","能指出下一条相对路径命令会在哪个目录执行。","资源管理器|Explorer")),
   new Track("settings",VS,Code,"查找自动换行设置","自动换行|编辑器设置|vscode设置","打开任意练习文本，不需要改变全局设置。",
    H("按 Ctrl 和逗号键，打开「设置」。","编辑区出现设置页面。"),
    H("在上方设置搜索框输入下方文字。","可以看到 Editor: Word Wrap。","","","editor.wordWrap"),
    H("读出当前选项，回到练习文件按 Alt+Z。","较长的行会改变换行方式，再按一次可复原。")),
   new Track("tab",Browser,Web,"新建与切换标签页","切换标签|新建标签|标签页","先打开一个普通网页，请保留原标签页。",
    H("点标签栏的加号或按 Ctrl+T。","多出一个新标签页。","新建标签页|新建标签|New tab","addedTab:新标签页|新建标签页|New tab"),
    H("看标签标题，点回原来的网页标签。","看见刚才浏览的网页。","","priorTab:原标签页"),
    H("点回刚才新建的空标签页。","新标签页再次被选中，原网页仍然保留。","","returnTab:新标签页")),
   new Track("find",Browser,Web,"在长网页中找文字","网页搜索|页内查找|网页查找|查找文字","选一个有文字的网页，记下页面里出现的两个字。",
    H("按 Ctrl+F 打开网页查找栏。","页面上方出现小输入框。"),
    H("键入刚才记下的两个字。","匹配处变色，查找栏显示匹配数量。"),
    H("点「下一个」或按 Enter 跳到下一处。","有多个结果时高亮位置会改变。","下一个|下一个匹配项|Next|Next match"),
    H("按 Esc 关闭查找栏。","查找栏收起，当前网页仍然打开。")),
   new Track("zoom",Browser,Web,"放大网页并复原","放大网页|网页缩放|浏览器缩放","选一个普通网页。最后一步会恢复默认缩放。",
    H("在网页内按 Ctrl 和加号键。","文字变大，浏览器短暂显示缩放比例。"),
    H("按 Ctrl 和减号键。","比例下降一级。"),
    H("按 Ctrl+0，使用数字零。","网页恢复默认缩放比例。")),
   new Track("folder",Files,"explorer","新建并重命名文件夹","新建文件夹|重命名文件夹|建文件夹","先在资源管理器打开可写的专用练习目录。",
    H("在文件列表空白处点一下，再按 Ctrl+Shift+N。","出现一个名称可输入的新文件夹。","新建文件夹|New folder"),
    H("输入下方名称后按 Enter。若有同名项，请加一个数字。","列表中能看见新建的文件夹。","","","我的练习"),
    H("仅选中刚创建的文件夹，按 F2，把名字改为下方示例，再按 Enter。","原练习文件夹显示为新名称。若提示合并，点取消并另选名称。","","","我的练习-第一课")),
   new Track("path",Files,"explorer","读懂文件夹路径","文件夹路径|路径导航|上级目录","选一个有子文件夹的本地练习目录。",
    H("双击一个子文件夹。","地址栏最后一段变为子文件夹名称。"),
    H("按 Alt+D 查看完整路径。","地址栏出现盘符和各级目录名称。请勿把私人路径发给别人。"),
    H("按 Esc，再点工具栏「向上」或按 Alt+↑。","回到上一级目录。","向上|Up|Up one level")),
   new Track("undo",Note,"notepad","撤销与重做输入","撤销|重做|记事本","先在记事本新建一页空白练习。",
    H("输入下方文字。","空白页中出现这行字。","","","今天学会撤销"),
    H("按 Ctrl+Z 撤销最后一次输入。","刚才输入的部分或全部文字消失。","撤销|Undo"),
    H("按 Ctrl+Y 或在「编辑」菜单中点「重做」。","刚才撤销的文字恢复。","重做|Redo")),
   new Track("bold",Text,"winword|wps","排一个居中标题","居中标题|文字加粗|word标题",blank,
    H("在第一行输入下方标题。","第一行出现练习标题。","","","我的学习计划"),
    H("选中标题，点「开始」里的「加粗」，也可按 Ctrl+B。","字形变粗，加粗按钮处于按下状态。","加粗|Bold","on:加粗|Bold"),
    H("保持标题被选中，点「居中」或按 Ctrl+E。","标题移动到行中央。","居中|Center|Center Align","on:居中|Center|Center Align")),
   new Track("total",Sheet,"excel|et","用公式计算总价","excel公式|表格公式|表格总价|表格乘法",book,
    H("点 A1，输入 8，按 Tab。","A1 显示 8，选中位置移到 B1。"),
    H("在 B1 输入 3，按 Tab。","选中位置移到 C1。"),
    H("在 C1 输入下方公式，按 Enter。","C1 显示 24。若显示公式原文，请检查单元格格式。","","","=A1*B1"),
    H("点 B1，将 3 改为 4，按 Enter。","C1 自动更新为 32。")),
   new Track("sum",Sheet,"excel|et","给一列数字求和","求和|sum函数|自动求和",book,
    H("在 A1 到 A3 依次输入 5、8、12，每输完一个数字就按 Enter。","A4 是当前选中的空单元格。"),
    H("在 A4 输入下方公式，按 Enter。","A4 的结果是 25。冒号表示从 A1 一直到 A3。","","","=SUM(A1:A3)"),
    H("把 A2 改为 10，按 Enter。","A4 跟着变为 27。")),
   new Track("slides",Slides,"powerpnt|wpp","做两页演示文稿","新建幻灯片|做ppt|演示文稿","先新建一份带标题页的空白演示文稿。",
    H("点击首页标题占位框并输入下方文字。","页面正中显示标题。","","","今天学了什么"),
    H("按 Esc，再点「开始」里的「新建幻灯片」或按 Ctrl+M。","左侧缩略图数量变为 2。","新建幻灯片|New Slide"),
    H("在第二页标题框输入下方文字。","两页缩略图显示不同的标题。","","","我的第一个练习"))
  };
    }
}
