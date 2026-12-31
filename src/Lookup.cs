using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace Study
{
    internal static class Lookup
    {
        static readonly string[][] Names = (
        "新建/new;打开/open;保存/save;另存为/save as;文件/file;编辑/edit;帮助/help;视图/查看/view;选择/select;工具/tools;窗口/window;格式/format;插入/insert;表格/table;项目/project;工具栏/toolbar;侧边栏/侧栏/sidebar;工作区/workspace;属性/properties;偏好设置/首选项/偏好/preferences;设置/选项/settings/options;主题/theme;语言/language;扩展/插件/extensions/plugins/add-ons;账户/账号/account;个人资料/profile;退出/quit/exit;关闭/close;查找/寻找/find;搜索/search;替换/replace;复制/copy;剪切/cut;粘贴/paste;撤销/undo;重做/redo;刷新/refresh/reload;打印/print;导入/import;导出/export;预览/preview;开发人员工具/开发者工具/developer tools/devtools;终端/terminal;运行和调试/调试入口/调试图标/run and debug;放大镜/项目搜索/跨文件搜索/search;文件树/项目文件/explorer;管理/manage;调试/debug;启动调试/start debugging;运行/run;运行示例/run example;配置/configuration/configure;任务/task;调试控制台/debug console;命令面板/command palette;文件资源管理器/资源管理器/explorer;源代码管理/源代码控制/source control;提交/commit;分支/branch;克隆/clone;同步/sync;断点/breakpoints;构建/生成/build;测试/test;解释器/interpreter;控制台/console;输出/output;问题/problems;日志/logs;包管理器/package manager;网络/network;请求/request;响应/response;图层/layers;蒙版/mask;修改器/modifiers;编辑模式/edit mode;物体模式/object mode;倒角/bevel;渲染/render;时间线/timeline;表格/table;数据透视表/pivottable;筛选/filter;数据/data;函数/function;自动换行/word wrap;下一个/下一步/next;返回/back;确认/确定/ok;取消/cancel;应用/apply;重置/reset;更新/update;安装/install;下载/download;上传/upload;更多/more"
        ).Split(';').Select(x => x.Split('/').Select(Normalize).ToArray()).ToArray();
        public static string Normalize(string s) => Regex.Replace((s ?? "").ToLowerInvariant(), @"[\s&…·]", "").TrimEnd('.');
        public static List<Item> Order(List<Item> all, string term)
        {
            string q = Normalize(term);
            if (q == "")
                return all.OrderBy(x => x.element == null ? 2 : 0).ToList();
            var words = Names.Where(g => g.Contains(q)).SelectMany(g => g).Distinct().Where(w => w != q).ToArray();
            int Score(Item item)
            {
                string n = Normalize(item.name);
                if (n == q)
                    return 0;
                if (n.Contains(q))
                    return 1;
                if (words.Contains(n))
                    return 2;
                if (words.Any(w => n.Contains(w)))
                    return 3;
                return Normalize(item.role).Contains(q) ? 4 : 99;
            }
            return all.Select(i => new { v = i, score = Score(i) }).Where(x => x.score < 99).OrderBy(x => x.score).ThenBy(x => x.v.element == null ? 1 : 0).Select(x => x.v).ToList();
        }
    }
}
