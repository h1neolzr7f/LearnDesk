using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Study
{
    public sealed class Bookmark
    {
        public string id = "", dir = "", prior = "";
        public int position;
        public bool done;
    }
    internal sealed class Unit
    {
        public string title, action, why, check, help, code, key;
        public Unit(string kind, string head, string how, string example, string goal, string reason, string tip)
        {
            key = kind;
            title = head;
            action = how;
            code = example;
            check = goal;
            why = reason;
            help = tip;
        }
    }
    internal sealed class Course
    {
        public string id, name, summary, duration, seed = "", stem;
        public int art;
        public Unit[] steps;
        public bool Web => id == "profile" || id == Orientation.Id;
        public Course(string id, string title, string desc, string time, int icon, string initial, params Unit[] route)
        {
            this.id = id;
            stem = id;
            name = title;
            summary = desc;
            duration = time;
            art = icon;
            seed = initial;
            steps = route;
        }
        internal static Course[] All = new Course[]{
   Orientation.Simulation(),
   new Course("profile","修复接口里的用户名","从 TypeError 找到取值错误，用 4 个样例验证修复。","5 分钟",2,"",
    new Unit("web","复现 TypeError","点「复现报错」。对照返回的 JSON，找出代码读错了哪一层。","","看到 res.user 是 undefined。","HTTP 200 表示请求成功，前端读取的字段仍可能不对。","看最外层的大括号。里面第一个字段是什么？"),
    new Unit("web","对照 JSON 修正路径","从 res 开始，按层写到 name。点「验证路径」。","","两位已登录用户都显示了各自的昵称。","用不同用户验证，可以发现写死的昵称。","res.data 才是包含 user 的对象。"),
    new Unit("web","补上访客逻辑","user 可能为 null。用 ?. 读取昵称，用 ?? 设置默认值，再点「运行全部测试」。","","四个样例都通过。","?. 在空值处停止读取，?? 只在值为 null 或 undefined 时提供默认值。","在网页展开「我卡住了」，对照表达式再试。")),
   new Course("repair","修复 Python 拼写错误","找到变量名里的一个错字，读懂 NameError。","3 分钟",0,"name = \"小米\"\nprint(nmae)\n",
    new Unit("bug","复现报错","打开练习文件，点「运行并检查」，从输出最后一行开始读。","","显示 NameError，指出 nmae 没有定义。","出错的行会告诉你 Python 读不懂哪个名字。","先保持文件原样。若已提前改对，点运行可直接核对。"),
    new Unit("edit","修正拼写","对比两行。把第二行的 nmae 改为 name，按 Ctrl+S。","print(name)","两行里的变量名完全一致。","计算机逐个字母比较，不会自动纠正拼写。","先检查 m 和 a 的顺序，不要给 name 加引号。"),
    new Unit("run","再跑一次","点「运行并检查」，确认报错消失。","","只输出 小米。","修改只完成了一半，必须复跑确认结果。","第一行保持 name = \"小米\"。")),
   new Course("hello","写出第一段 Python","亲手写两行代码，让电脑叫出你的名字。","6 分钟",2,"",
    new Unit("web","领取任务","在浏览器里点「查看第一行」。","","页面出现一行示例，右边的小教练进入下一步。","先看看我们要做出的效果，再去编辑器动手。","找不到网页？点「打开练习页」。也可以直接去写代码。"),
    new Unit("edit","把名字存起来","打开 VS Code，在空白文件第一行输入下方代码。按 Ctrl+S 保存。","name = \"小明\"","保存后，教练会认出 name。","name 是一个变量。等号把右边的文字存进左边的名字里。","在英文输入法下敲双引号，中间可以写中文。文件标签上的小圆点消失才算保存。"),
    new Unit("edit","让电脑打招呼","在第一行末尾按 Enter 换行。输入下方代码，按 Ctrl+S 保存。括号用英文，逗号用中文。","print(\"你好，\" + name)","文件里有两行，第一行保留。","print 会把括号里的内容显示出来。加号把两段文字拼在一起。","是小写 print。两边的括号要配对，name 两旁不要加引号。"),
    new Unit("run","第一次运行","先猜屏幕会显示什么，再点下面的「运行并检查」。","","看到「你好，小明」或你填的名字。","保存只会把文字写到文件。运行才会让 Python 按顺序读它。","找不到 Python 时，请确认已安装 Python 3，并重新打开知径。"),
    new Unit("change","换个名字试试","回到第一行，把引号里的名字换成另一个昵称，按 Ctrl+S。","name = \"小林\"","第二行不用动。保存后再运行。","第二行用的是变量，数据一变，输出就会跟着变。","换一个和刚才不同的名字。请用昵称，别填个人资料。"),
    new Unit("again","验证你的修改","再运行一次，检查问候语是否跟着变了。","","屏幕显示新的昵称。","这就是修改、运行、检查的完整过程。","如果还是上一次的名字，回到正确的文件再按一次 Ctrl+S。")),
   new Course("price","做一个小小收银台","从单价和数量算出总价，再试着改变数量。","5 分钟",1,"",
    new Unit("edit","记下单价","点「打开 VS Code」或「内置编辑器」，在第一行输入下方代码，按 Ctrl+S 保存。","price = 8","一件商品 8 元。","数字不用加引号，才能直接参与计算。","请用半角等号，数字前后不要加人民币符号。"),
    new Unit("edit","加上数量","回车后在第二行输入并保存。","count = 3","数量为 3。","单价和数量分开保存，修改哪一个都方便。","count 是数量，和 price 分两行写。"),
    new Unit("edit","算出总价","在第三行写下乘法，再保存。","print(price * count)","保留前两行，第三行出现星号。","Python 里星号表示乘法。","用 Shift + 8 输入 *，不要写成 x 或 ×。"),
    new Unit("run","核对总价","点「运行并检查」，看看 8 乘 3 等于多少。","","标准示例输出 24。","输出是算出来的，不能直接写死为 24。","检查变量的拼写，price 和 count 要与上面一致。"),
    new Unit("change","增加一件","把第二行的数量改成原来数量加一，按 Ctrl+S。","count = 4","单价保持不变，数量增加一件。","只改一个值，更容易判断它的影响。","直接修改原来的第二行，不要再加一行。"),
    new Unit("again","检查差价","运行程序，观察总价增加了多少。","","标准示例输出 32，多了 8 元。","每多一件，总价就多一份单价。","核对第二行数量，按 Ctrl+S 保存。")),

  }.Concat(Example.All.Select(x => x.Build())).ToArray();
        public static Course Get(string id) => All.FirstOrDefault(c => c.id == id);
        public static Course Match(string text)
        {
            text = (text ?? "").Trim().ToLowerInvariant();
            if (Regex.IsMatch(text, "第一课|界面示意|图标练习|快速上手软件"))
                return Get(Orientation.Id);
            foreach (var ex in Example.All)
            if (Regex.IsMatch(text, ex.keyword))
                return Get(ex.id);
            if (text.Length < 2)
                return null;
            if (Regex.IsMatch(text, "收银|总价|单价|算钱"))
                return Get("price");
            if (Regex.IsMatch(text, "nameerror|变量名|拼写"))
                return Get("repair");
            if (Regex.IsMatch(text, "接口.*(调试|用户名|昵称|字段)|前端调试|json.*(字段|取值)|javascript.*报错|可选链|网页调试"))
                return Get("profile");
            if (Regex.IsMatch(text, "第一[个段次].*(python|程序|代码)|python.*(入门|新手|第一|小白|打招呼)|零基础.*python|hello world"))
                return Get("hello");
            return null;
        }
    }
    internal sealed class Verdict
    {
        public int lines;
        public string problem = "", value = "", expected = "", program = "";
        public bool bug;
        public bool Ready => program != "" && problem == "";
        public static Verdict Inspect(Course c, string raw)
        {
            var ex = Example.Get(c.id);
            if (ex != null)
                return ex.Inspect(raw);
            var v = new Verdict();
            string[] a = (raw ?? "").Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            if (a.Length == 1 && a[0].Trim() == "")
                return v;
            int max = c.id == "price" ? 3 : 2;
            if (a.Length > max)
            {
                v.problem = "只需要 " + max + " 行。检查是否把示例重复粘贴了。";
                return v;
            }
            for (int i = 0; i < a.Length; i++)
            {
                string s = a[i].TrimEnd();
                string at = "第 " + (i + 1) + " 行 · ";
                if (Regex.IsMatch(s, @"[“”‘’（）＝＋＊]"))
                {
                    v.problem = at + "把弯引号、括号或运算符换成英文输入法下的半角符号。";
                    return v;
                }
                if (s.Length > 140 || s.Length == 0 || char.IsWhiteSpace(s[0]))
                {
                    v.problem = at + "从行首开始写，不要空行、缩进或粘贴整段教程。";
                    return v;
                }
                if (c.id == "price")
                {
                    if (i < 2)
                    {
                        string key = i == 0 ? "price" : "count";
                        var n = Regex.Match(s, @"\A" + key + @"[ \t]*=[ \t]*([1-9][0-9]{0,3})\z");
                        if (!n.Success)
                        {
                            v.problem = at + "用 " + key + " = 正整数（1 到 9999），数字不用引号。";
                            return v;
                        }
                        v.value += n.Groups[1].Value + " ";
                    }
                    else
                    {
                        if (!Regex.IsMatch(s, @"\Aprint[ \t]*\([ \t]*price[ \t]*\*[ \t]*count[ \t]*\)\z"))
                        {
                            v.problem = at + "用 print 打印 price * count，乘号是 *。";
                            return v;
                        }
                        var ns = v.value.Trim().Split(' ');
                        v.expected = (int.Parse(ns[0]) * int.Parse(ns[1])).ToString();
                    }
                }
                else if (i == 0)
                {
                    var m = Regex.Match(s, @"\Aname[ \t]*=[ \t]*(['""])([a-zA-Z0-9\u4e00-\u9fff]{1,16})\1\z");
                    if (!m.Success)
                    {
                        v.problem = at + "用 name = \"小明\" 这样的写法。昵称限 1 到 16 个汉字、字母或数字，两边引号要成对。";
                        return v;
                    }
                    v.value = m.Groups[2].Value;
                }
                else if (c.id == "repair")
                {
                    if (s == "print(nmae)" && v.value == "小米")
                        v.bug = true;
                    else if (!Regex.IsMatch(s, @"\Aprint[ \t]*\([ \t]*name[ \t]*\)\z") || v.value != "小米")
                    {
                        v.problem = at + "第一行保留小米，第二行只打印变量 name。";
                        return v;
                    }
                    v.expected = v.value;
                }
                else
                {
                    if (!Regex.IsMatch(s, @"\Aprint[ \t]*\([ \t]*(['""])你好，\1[ \t]*\+[ \t]*name[ \t]*\)\z"))
                    {
                        v.problem = at + (s.Contains("'name'") || s.Contains("\"name\"") ? "name 不要加引号，否则打印的是四个字母。" : s.StartsWith("prit") || s.StartsWith("pir") ? "检查 print 的拼写。" : !s.EndsWith(")") ? "末尾少了英文右括号 )。" : "按示例拼接「你好，」和 name，注意引号里面是中文逗号。");
                        return v;
                    }
                    v.expected = "你好，" + v.value;
                }
                v.lines++;
            }
            if (a.Length == max)
                v.program = string.Join("\n", a) + "\n";
            return v;
        }
        public bool Changed(Course c, string before)
        {
            if (!Ready || before == "")
                return false;
            var ex = Example.Get(c.id);
            if (ex != null)
                return value == (before == ex.next ? ex.first : ex.next);
            if (c.id == "hello")
                return before != value;
            var n = before.Trim().Split(' ');
            var m = value.Trim().Split(' ');
            return n.Length == 2 && m.Length == 2 && n[0] == m[0] && int.TryParse(n[1], out var k) && m[1] == (k + 1).ToString();
        }
        public async Task<string> Run()
        {
            if (!Ready)
                throw new Exception("保存的内容还不符合本课，请按提示修改。");
            var si = new ProcessStartInfo(PythonLab.Exe(), "-I -S -X utf8 -") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            using (var p = Process.Start(si))
            {
                var output = p.StandardOutput.ReadToEndAsync();
                var errors = p.StandardError.ReadToEndAsync();
                var bytes = new UTF8Encoding(false).GetBytes(program);
                p.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
                p.StandardInput.BaseStream.Close();
                if (!await Task.Run(() => p.WaitForExit(6500)))
                {
                    try
                    {
                        p.Kill();
                    }
                    catch { }
                    throw new Exception("Python 启动超时。请稍后重新运行。");
                }
                string answer = (await output).Replace("\r\n", "\n").TrimEnd(), err = await errors;
                if (bug && p.ExitCode != 0 && err.Contains("NameError") && err.Contains("nmae"))
                    return "NameError: name 'nmae' is not defined";
                if (p.ExitCode != 0 || answer != expected || bug)
                    throw new Exception("运行结果不符合预期。请检查 Python 3 和当前代码。");
                return answer;
            }
        }
    }
}
