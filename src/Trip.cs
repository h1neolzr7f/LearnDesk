using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Study
{
    internal class Trip
    {
        public readonly LessonFiles file;
        public readonly Turn turn;
        public readonly Shot screen;
        public readonly Item first;
        public bool IsAi => turn != null;
        public bool Local => turn != null && turn.local;
        public Item pin; internal Item originalTab, newTab;
        public int Index => IsAi ? turn.index : file.mark.position;
        public bool Done => IsAi ? turn.done : file.mark.done;
        public int Count => IsAi ? turn.steps.Count : file.course.steps.Length;
        public Unit Current
        {
            get
            {
                if (!IsAi)
                {
                    var u = file.course.steps[Index];
                    if (u.key == "run")
                    {
                        try
                        {
                            var v = Verdict.Inspect(file.course, file.Read());
                            if (v.Ready && !v.bug)
                                return new Unit(u.key, u.title, u.action, u.code, "按当前保存的代码，输出应为 " + v.expected + "。", u.why, u.help);
                        }
                        catch { }
                    }
                    var ex = Example.Get(file.course.id);
                    if (ex != null && (u.key == "change" || u.key == "again"))
                        return ex.Change(file.mark.prior, u.key == "again");
                    if (file.course.id == "price" && (u.key == "change" || u.key == "again"))
                    {
                        var pair = (file.mark.prior ?? "").Trim().Split(' ');
                        if (pair.Length == 2 && int.TryParse(pair[0], out var price) && int.TryParse(pair[1], out var qty) && qty < 9999 && price <= 9999)
                        {
                            var expected = (price * (qty + 1)).ToString();
                            return new Unit(u.key, u.title, u.action, u.key == "change" ? "count = " + (qty + 1) : "", "数量变为 " + (qty + 1) + "，总价应为 " + expected + "。", u.why, u.help);
                        }
                    }
                    if (file.course.id == "hello" && u.key == "change" && file.mark.prior == "小林")
                        return new Unit(u.key, u.title, u.action, "name = \"小雨\"", u.check, u.why, u.help);
                    return u;
                }
                var h = turn.steps[Index];
                return new Unit("ai", "第 " + (Index + 1) + " 步", h.step, h.input ?? "", String.IsNullOrEmpty(h.check) ? "按说明核对操作结果。" : h.check, h.why, !string.IsNullOrWhiteSpace(h.help) ? h.help : Local ? "试试步骤里的快捷键，或用「校准位置」在当前窗口手动选择。核对完成标志后再继续。" : "找不到按钮时可按 Ctrl + Alt + F8 重新选取。不同版本的菜单位置可能不一样。");
            }
        }
        public string Feedback = "", Output = "", LastNote = "";
        public int epoch;
        public Action Commit;
        public List<Item> baseline;
        public bool CanCheck;
        public Trip(LessonFiles f, Turn t, Shot s, Item item, Action save)
        {
            file = f;
            turn = t;
            screen = s;
            first = item;
            Commit = save;
        }
        void Reset()
        {
            epoch++;
            baseline = null;
            CanCheck = false;
            Feedback = "";
        }
        public void Suspend()
        {
            Reset();
        }
        public void Next(string note)
        {
            if (Done)
                return;
            LastNote = note;
            pin = null;
            Reset();
            if (IsAi)
            {
                if (Index == Count - 1)
                    turn.done = true;
                else
                    turn.index++;
            }
            else
            {
                if (Index == Count - 1)
                    file.mark.done = true;
                else
                    file.mark.position++;
            }
            Commit();
        }
        public void Back()
        {
            if (Index == 0 && !Done)
                return;
            pin = null;
            Reset();
            Output = LastNote = "";
            if (IsAi)
            {
                if (!turn.done)
                    turn.index--;
                turn.done = false;
            }
            else
            {
                if (!file.mark.done)
                    file.mark.position--;
                file.mark.done = false;
            }
            Commit();
        }
        public bool CheckPage(string title)
        {
            if (IsAi || Done || Current.key != "web")
                return false;
            int n = file.PageIndex(title);
            if (n >= 0 && n < Index && file.course.Web)
            {
                Reset();
                file.mark.position = n;
                Commit();
                return true;
            }
            if (n > Index)
            {
                while (!Done && Index < n)
                    Next("已检测到网页变化");
                return true;
            }
            return false;
        }
        public bool CheckSource(string text)
        {
            if (Done || IsAi || Current.key == "web")
                return false;
            var v = Verdict.Inspect(file.course, text);
            Feedback = v.problem;
            if (v.problem != "")
                return false;
            if (Current.key == "edit")
            {
                int required = file.course.id == "repair" ? 2 : file.course.steps.Take(Index + 1).Count(x => x.key == "edit");
                if (v.lines >= required && !v.bug)
                {
                    Next("已核对第 " + required + " 行");
                    return true;
                }
                if (v.bug)
                    Feedback = "第 2 行 · nmae 拼错了，改成 name 再保存。";
            }
            else if (Current.key == "change")
            {
                if (v.Changed(file.course, file.mark.prior))
                {
                    Next("已检测到修改");
                    return true;
                }
                if (v.Ready)
                    Feedback = Example.Get(file.course.id) != null ? "按照提示只改第一行的数字，保留其他代码并保存。" : file.course.id == "price" ? "保持单价不变，把数量加一再保存。" : "换一个与上次不同的名字，再按 Ctrl + S。";
            }
            return false;
        }
        public async Task<bool> Execute()
        {
            if (IsAi || Done || !new[] { "run", "again", "bug" }.Contains(Current.key))
                return false;
            int stamp = epoch;
            var course = file.course;
            var text = file.Read();
            var v = Verdict.Inspect(course, text);
            Output = "";
            if (!v.Ready)
            {
                Feedback = v.problem != "" ? v.problem : "代码还不完整。回到编辑器，按 Ctrl + S 保存所有行。";
                return false;
            }
            if (v.bug && Current.key != "bug")
            {
                Feedback = "第二行又出现 nmae，请检查拼写。";
                return false;
            }
            if (Current.key == "again" && !v.Changed(course, file.mark.prior))
            {
                Feedback = "上次的修改没有保存，请再检查。";
                return false;
            }
            if (Current.key == "run" && course.id == "price" && v.value.Trim().EndsWith(" 9999"))
            {
                Feedback = "后面还要加一件，这次先把数量设为 3。";
                return false;
            }
            string output = await v.Run();
            if (epoch != stamp)
                return false;
            if (file.Read() != text)
            {
                Feedback = "运行时文件又改了，请重新运行。";
                return false;
            }
            Output = output;
            if (Current.key == "run")
                file.mark.prior = v.value;
            Next(v.bug ? "已复现预期的拼写错误" : "已运行并核对输出");
            return true;
        }
        public string Target => IsAi ? turn.steps[Index].find : file.course.id == Orientation.Id ? Orientation.Targets[Index] : file.course.Web ? new[] { "复现报错", "验证路径", "运行全部测试" }[Index] : "查看第一行";
        public Item Candidate(List<Item> items)
        {
            if (Done || items == null || items is ScanItems partial && partial.incomplete)
                return null;
            if (IsAi && pin != null)
                return Adapt.Pinned(items, pin);
            if (Local)
            {
                string test = turn.steps[Index].verify;
                if (test == "priorTab" || test == "returnTab")
                    return Adapt.Pinned(items, test == "priorTab" ? originalTab : newTab);
                return Adapt.Unique(Orientation.ViewTabs(this, items), Target, test == "addedTab");
            }
            string name = Target;
            if (string.IsNullOrWhiteSpace(name))
                return null;
            if (IsAi)
            {
                var h = turn.steps[Index];
                if (Index == 0 && (first == null || h.target != 0 && first.id != h.target || !string.Equals(first.name, h.find, StringComparison.OrdinalIgnoreCase)))
                    return null;
                if (Index > 0 && h.target != 0)
                    return null;
            }
            var matches = items.Where(i => String.Equals(i.name, name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count != 1 || !matches[0].enabled)
                return null;
            if (IsAi && Index == 0 && !first.SameControl(matches[0]))
                return null;
            return matches[0];
        }
        public bool Observe(List<Item> now, bool pointed, bool automatic)
        {
            if (!IsAi || Done || !automatic || pin != null)
            {
                CanCheck = false;
                baseline = null;
                return false;
            }
            if (now == null || now is ScanItems partial && partial.incomplete)
            {
                baseline = null;
                CanCheck = false;
                return false;
            }
            var hint = turn.steps[Index];
            if (Local && (hint.verify == "addedTab" || hint.verify == "priorTab" || hint.verify == "returnTab"))
            {
                var active = SelectedTab(now);
                if (baseline == null)
                {
                    if (active == null || (!pointed && hint.verify != "addedTab"))
                        return false;
                    if (hint.verify == "addedTab")
                    {
                        originalTab = active;
                        newTab = null;
                    }
                    if (hint.verify == "priorTab" && (newTab == null || !newTab.SameControl(active)))
                        return false;
                    if (hint.verify == "returnTab" && (originalTab == null || !originalTab.SameControl(active)))
                        return false;
                    baseline = now;
                    CanCheck = true;
                    return false;
                }
                if (active == null || Adapt.Pinned(now, originalTab) == null)
                    return false;
                if (hint.verify == "addedTab")
                {
                    if (baseline.Any(x => x.tab && active.SameControl(x)) || !Adapt.Named(now, hint.evidence).Contains(active))
                        return false;
                    newTab = active;
                }
                else
                {
                    var goal = hint.verify == "priorTab" ? originalTab : newTab;
                    if (goal == null || !goal.SameControl(active) || Adapt.Pinned(now, newTab) == null)
                        return false;
                }
                Next("已确认标签页切换");
                return true;
            }
            if (baseline != null && CanCheck && (Local ? Adapt.Changed(hint, Orientation.ViewTabs(this, baseline), Orientation.ViewTabs(this, now)) : hint.Done(baseline, now)))
            {
                Next("已观察到「" + CutName(hint.evidence.Split('|')[0]) + "」变化");
                return true;
            }
            if (baseline == null && pointed && Candidate(now) != null)
            {
                baseline = now;
                CanCheck = !String.IsNullOrWhiteSpace(hint.evidence) && new[] { "visible", "on", "off", "expanded", "enabled", "selected" }.Contains(hint.verify);
            }
            return false;
        }
        static Item SelectedTab(List<Item> items)
        {
            var tabs = items.Where(x => x.Native && x.enabled && x.tab && x.state == "选中" && !string.IsNullOrEmpty(x.liveId)).ToList();
            return tabs.Count == 1 ? tabs[0] : null;
        }
        string CutName(string s) => UI.Cut(s, 16);
    }
}
