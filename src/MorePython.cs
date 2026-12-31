using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace Study
{
    internal class Example
    {
        internal string id, title, why, focus, tip, pattern, keyword, first, next;
        internal string[] lines, notes;
        internal Func<int, string> answer;
        internal int min, max;
        internal Example(string id, string title, string keyword, string why, string focus, string tip, int min, int max, int a, int b, string code, string notes, Func<int, string> answer)
        {
            this.id = id;
            this.title = title;
            this.keyword = keyword;
            this.why = why;
            this.focus = focus;
            this.tip = tip;
            this.min = min;
            this.max = max;
            first = a.ToString();
            next = b.ToString();
            this.answer = answer;
            lines = code.Split('|');
            this.notes = notes.Split('|');
            pattern = @"\A" + Regex.Escape(lines[0]).Replace(@"\#", "([0-9]{1,3})").Replace(@"\ ", @"[ \t]*") + @"\z";
        }
        public string Code(string n) => string.Join("\n", lines).Replace("#", n);
        public Unit Change(string before, bool run)
        {
            string to = before == next ? first : next;
            string outp = answer(int.Parse(to));
            return run ? new Unit("again", "检查修改后的结果", "点「运行并检查」，对比两次输出。", "", "结果应为 " + outp + "。", why, tip) :
            new Unit("change", "换一个值试试", "把第一行改为下方代码。保留其余行，按 Ctrl+S。", lines[0].Replace("#", to), "第一行里的数变为 " + to + "。", focus, tip);
        }
        internal Course Build()
        {
            var list = new List<Unit>();
            for (int i = 0; i < lines.Length; i++)
            {
                string target = lines[i].Replace("#", first);
                list.Add(new Unit("edit", notes[i], (i == 0 ? "点「打开 VS Code」或「内置编辑器」。" : "上一行末尾按 Enter 换行。") +
                 (target.StartsWith("    ") ? "行首保留 4 个空格，注意编辑器可能已自动缩进。" : i > 0 && lines[i - 1].StartsWith("    ") ? "退到行首，不要缩进。" : "") + "输入下方代码，按 Ctrl+S。", target, "第 " + (i + 1) + " 行已保存，教练进入下一步。", i == 0 ? focus : why, tip));
            }
            list.Add(new Unit("run", "预测并运行", "先猜结果，再点「运行并检查」。", "", "示例输出为 " + answer(int.Parse(first)) + "。", why, tip));
            list.Add(Change(first, false));
            list.Add(Change(first, true));
            return new Course(id, title, why, "5 分钟", 2, "", list.ToArray());
        }
        public Verdict Inspect(string text)
        {
            var v = new Verdict();
            var a = (text ?? "").Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            if (a.Length == 1 && a[0].Trim() == "")
                return v;
            if (a.Length > lines.Length)
            {
                v.problem = "本课只需要 " + lines.Length + " 行。不要把示例重复粘贴。";
                return v;
            }
            for (int i = 0; i < a.Length; i++)
            {
                var s = a[i].TrimEnd(' ', '\t');
                if (i == 0)
                {
                    var m = Regex.Match(s, pattern);
                    if (s.Length > 120 || !m.Success || !int.TryParse(m.Groups[1].Value, out int n) || n < min || n > max || n.ToString() != m.Groups[1].Value)
                    {
                        v.problem = "第 1 行请照着 " + lines[0].Replace("#", first) + " 写，数字范围 " + min + " 到 " + max + "。";
                        return v;
                    }
                    v.value = n.ToString();
                    v.expected = answer(n);
                }
                else if (s != lines[i])
                {
                    v.problem = "第 " + (i + 1) + " 行 · " + (lines[i].TrimStart() == s.TrimStart() ? (lines[i].StartsWith(" ") ? "行首只留 4 个半角空格。" : "请退回行首。") : tip + " 本练习按示例核对空格和符号。");
                    return v;
                }
                v.lines++;
            }
            if (a.Length == lines.Length)
                v.program = Code(v.value) + "\n";
            return v;
        }
        internal static Example[] All ={
   new Example("hours","把天数换算成小时","天数|小时|单位换算","用乘法把天数换算成小时。","days 保存天数。一天有 24 小时。","乘号用英文星号 *。",1,99,2,7,"days = #|print(days * 24)","记下天数|乘以一天的小时数",n=>(n*24).ToString()),
   new Example("share","分糖果，算出余数","余数|取模|糖果","用 % 计算平均分完后剩下的数量。","把糖果分给 3 个人，每人得到相同数量。","用半角 %，它在这里表示取余。",1,99,10,12,"candies = #|print(candies % 3)","数一数有几颗糖|找出剩下的糖",n=>(n%3).ToString()),
   new Example("grade","判断是否及格","条件判断|及格|分数判断|if语句","用条件表达式判断分数是否达到 60。","score 代表一个分数。","先写大于号再写等号，中间不要有空格。",0,100,59,60,"score = #|print('及格' if score >= 60 else '再练练')","记录一个分数|写出两种可能",n=>n>=60?"及格":"再练练"),
   new Example("repeat","用循环打印序号","循环|range|for语句","用 for 重复做一件事，观察 range 的终点。","times 是重复次数。","for 行最后是英文冒号，下一行缩进 4 个空格。",1,8,3,5,"times = #|for i in range(times):|    print(i)","决定打印几次|从零开始计数|打印每一个序号",n=>string.Join("\n",Enumerable.Range(0,n))),
   new Example("fruit","从列表挑水果","列表|索引|水果","按位置取出一个元素，列表从 0 开始编号。","第一个编号为 0，第三个是 2。","方括号用英文，水果名要放在引号里。",0,2,0,2,"index = #|items = ['梨', '橙', '桃']|print(items[index])","指定一个位置|建立水果列表|查看对应的水果",n=>new[]{"梨","橙","桃"}[n]),
   new Example("slice","截取单词的前几位","切片|截取|字符串","用 [:n] 取出前 n 个字符。","n 是想保留的字符数。","注意 Python 的首字母大写，冒号放在 n 前面。",1,6,2,4,"n = #|word = 'Python'|print(word[:n])","决定保留几位|存下一个单词|截取单词开头",n=>"Python".Substring(0,n)),
   new Example("stock","查字典里的库存","字典|库存|键值","按名称从字典取出数量。","一个键对应一个值，苹果的数量由 qty 决定。","先用大括号建字典，再用方括号查找。",0,99,5,8,"qty = #|stock = {'苹果': qty, '梨': 3}|print(stock['苹果'])","记录苹果数量|把水果名和数量配对|按名称查库存",n=>n.ToString()),
   new Example("square","写一个求平方的函数","定义函数|平方|def |函数入门","用 def 定义函数，再把数传进去。","函数把一段计算封装起来，调用时才会执行。","return 行缩进 4 个空格，最后一行不要缩进。",1,99,4,9,"side = #|def square(x):|    return x * x|print(square(side))","给定边长|给函数起名|返回面积|调用函数并打印",n=>(n*n).ToString())
  };
        public static Example Get(string id) => All.FirstOrDefault(x => x.id == id);
    }
}
