using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Study
{
    public class Item
    {
        public AutomationElement element;
        internal string liveId; internal bool textOnly, tab;
        internal bool Native => element != null || !string.IsNullOrEmpty(liveId);
        internal bool SameControl(Item other)
        {
            if (!string.IsNullOrEmpty(liveId) && !string.IsNullOrEmpty(other.liveId))
                return liveId == other.liveId;
            try
            {
                return element != null && other.element != null && Automation.Compare(element, other.element);
            }
            catch { return false; }
        }
        public int id;
        public string name, role;
        public bool enabled;
        public bool include;
        public Rectangle box;
        public string state = "";
        public string Label => name + "   · " + role + (enabled ? "" : "  已禁用") + (state == "" ? "" : "  " + state);
        public override string ToString()
        {
            return "#" + id + "  " + name + "   · " + role + (enabled ? "" : "  [不可用]");
        }
        public Rectangle Bounds()
        {
            if (!enabled)
                return Rectangle.Empty;
            if (element == null)
                return box;
            try
            {
                var x = element.Current;
                var r = x.BoundingRectangle;
                if (x.IsOffscreen || !x.IsEnabled || r.IsEmpty || x.Name.Trim() != name || r.Width < 3 || r.Height < 3)
                    return Rectangle.Empty;
                return new Rectangle((int)r.Left, (int)r.Top, (int)r.Width, (int)r.Height);
            }
            catch { return Rectangle.Empty; }
        }
    }
    public sealed class ScanItems : List<Item>
    {
        public bool incomplete;
        internal readonly List<Zone> regions = new List<Zone>();
    }
    public static partial class Engine
    {
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flag);
        public static List<Item> Scan(IntPtr h, int ms = 4200)
        {
            var result = new ScanItems();
            var root = AutomationElement.FromHandle(h);
            var walk = TreeWalker.ControlViewWalker;
            var watch = Stopwatch.StartNew();
            var stack = new Stack<Tuple<AutomationElement, int>>();
            stack.Push(Tuple.Create(root, 0));
            int n = 0;
            while (stack.Count > 0 && result.Count < 360 && ++n < 1800 && watch.ElapsedMilliseconds < ms)
            {
                var node = stack.Pop();
                var a = node.Item1;
                int level = node.Item2;
                try
                {
                    if (level > 0)
                    {
                        var next = walk.GetNextSibling(a);
                        if (next != null)
                            stack.Push(Tuple.Create(next, level));
                    }
                    var cur = a.Current;
                    var type = cur.ControlType;
                    if (cur.IsPassword || type == ControlType.Edit || type == ControlType.DataItem)
                        continue;
                    if (result.regions.Count < 90 && (type == ControlType.MenuBar || type == ControlType.ToolBar ||
                        type == ControlType.StatusBar || type == ControlType.Tree || type == ControlType.Document ||
                        type == ControlType.Tab || type == ControlType.DataGrid) && !cur.IsOffscreen && !cur.BoundingRectangle.IsEmpty)
                    {
                        var z = Zone.Structure(type, R(cur.BoundingRectangle));
                        if (z != null) result.regions.Add(z);
                    }
                    if (type == ControlType.Button || type == ControlType.MenuItem || type == ControlType.TabItem || type == ControlType.RadioButton || type == ControlType.CheckBox || type == ControlType.ComboBox || type == ControlType.Hyperlink || type == ControlType.SplitButton || type == ControlType.TreeItem || type == ControlType.ListItem || type == ControlType.Text)
                    {
                        var name = (cur.Name ?? "").Trim();
                        if (!cur.IsOffscreen && name.Length > 0 && name.Length <= 90 && !cur.BoundingRectangle.IsEmpty && cur.BoundingRectangle.Width > 2)
                        {
                            string key = null;
                            try
                            {
                                var id = a.GetRuntimeId();
                                if (id != null && id.Length > 0)
                                    key = string.Join(".", id);
                            }
                            catch { }
                            result.Add(new Item { element = a, tab = type == ControlType.TabItem, textOnly = type == ControlType.Text, liveId = key, id = result.Count + 1, name = name, role = cur.LocalizedControlType, enabled = cur.IsEnabled, box = R(cur.BoundingRectangle), state = State(a) });
                        }
                    }
                    if (level >= 32)
                        result.incomplete = true;
                    if (level < 32 && type != ControlType.Button && type != ControlType.CheckBox && type != ControlType.RadioButton && type != ControlType.Hyperlink)
                    {
                        var child = walk.GetFirstChild(a);
                        if (child != null)
                            stack.Push(Tuple.Create(child, level + 1));
                    }
                }
                catch (Exception) { result.incomplete = true; }
            }
            result.incomplete |= stack.Count != 0 || watch.ElapsedMilliseconds >= ms;
            return result;
        }

        public static Rectangle R(System.Windows.Rect r) => r.IsEmpty ? Rectangle.Empty : new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int l, t, r, b;
        }
        public static Rectangle Box(IntPtr h)
        {
            RECT r;
            return GetWindowRect(h, out r) ? Rectangle.FromLTRB(r.l, r.t, r.r, r.b) : Rectangle.Empty;
        }
        public static int Pid(IntPtr h)
        {
            int id;
            GetWindowThreadProcessId(h, out id);
            return id;
        }
        public static string App(IntPtr h)
        {
            try
            {
                using (var p = Process.GetProcessById(Pid(h)))
                    return p.ProcessName;
            }
            catch { return "应用"; }
        }
        public static bool OnTop(IntPtr h, Rectangle b)
        {
            return b.Width > 2 && b.Height > 2 && GetAncestor(WindowFromPoint(new Point(b.Left + b.Width / 2, b.Top + b.Height / 2)), 2) == h;
        }
        public static string State(AutomationElement a)
        {
            object p;
            try
            {
                if (a.TryGetCurrentPattern(TogglePattern.Pattern, out p))
                    return ((TogglePattern)p).Current.ToggleState == ToggleState.On ? "已勾选" : "未勾选";
                if (a.TryGetCurrentPattern(SelectionItemPattern.Pattern, out p))
                    return ((SelectionItemPattern)p).Current.IsSelected ? "选中" : "未选中";
                if (a.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out p))
                    return ((ExpandCollapsePattern)p).Current.ExpandCollapseState == ExpandCollapseState.Expanded ? "展开" : "收起";
            }
            catch { }
            return "";
        }
    }
}
