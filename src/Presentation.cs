using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Study.UI;
namespace Study
{
    internal static class TutorText
    {
        static readonly Regex code = new Regex(@"(?s)```([A-Za-z0-9+#._-]{0,25})[ \t]*\r?\n(.*?)\r?\n[ \t]*```");
        internal static string Repair(string input)
        {
            input = input ?? "";
            string fence = new string((char)96, 3);
            if (!input.Contains(fence) || !input.Contains("\\n" + fence))
                return input;
            var output = new StringBuilder();
            int cursor = 0;
            while (cursor < input.Length)
            {
                int start = input.IndexOf(fence, cursor, StringComparison.Ordinal);
                if (start < 0)
                    break;
                int end = input.IndexOf(fence, start + 3, StringComparison.Ordinal);
                if (end < 0)
                    break;
                string block = input.Substring(start + 3, end - start - 3);
                if (!block.EndsWith("\\n") || block.Contains("\n") || block.IndexOf("\\n", StringComparison.Ordinal) > 25)
                {
                    output.Append(input, cursor, end + 3 - cursor);
                    cursor = end + 3;
                    continue;
                }
                output.Append(input, cursor, start - cursor);
                if (start - cursor >= 2 && input.Substring(start - 2, 2) == "\\n" && (start == 2 || "：:。！； ".Contains(input[start - 3])))
                {
                    output.Length -= 2;
                    output.Append('\n');
                }
                output.Append(fence);
                char quote = '\0';
                for (int i = 0; i < block.Length; i++)
                {
                    char c = block[i];
                    if (c == '\\' && i + 1 < block.Length)
                    {
                        if (block[i + 1] == 'n' && quote == '\0')
                        {
                            output.Append('\n');
                            i++;
                            continue;
                        }
                        output.Append(c);
                        output.Append(block[++i]);
                        continue;
                    }
                    if (c == '\'' || c == '"')
                        quote = quote == '\0' ? c : quote == c ? '\0' : quote;
                    output.Append(c);
                }
                output.Append(fence);
                cursor = end + 3;
                if (cursor + 1 < input.Length && input.Substring(cursor, 2) == "\\n")
                {
                    output.Append('\n');
                    cursor += 2;
                }
            }
            output.Append(input, cursor, input.Length - cursor);
            return output.ToString();
        }
        internal static IEnumerable<Tuple<string, string>> Parts(string text)
        {
            int p = 0;
            foreach (Match m in code.Matches(text))
            {
                if (m.Index > p)
                    yield return Tuple.Create((string)null, text.Substring(p, m.Index - p).Trim());
                yield return Tuple.Create(m.Groups[1].Value, m.Groups[2].Value);
                p = m.Index + m.Length;
            }
            if (p < text.Length)
                yield return Tuple.Create((string)null, text.Substring(p).Trim());
        }
        internal static FrameworkElement Rich(string text, double size, bool bold = false)
        {
            var stack = Stack();
            foreach (var part in Parts(text))
            {
                if (part.Item1 == null)
                {
                    if (part.Item2.Length > 0)
                        stack.Children.Add(T(part.Item2, size, ink, bold));
                    continue;
                }
                var snippet = part.Item2;
                var content = Input(snippet, Double.NaN, true);
                content.IsReadOnly = true;
                content.MaxHeight = 270;
                content.MinHeight = 38;
                content.FontFamily = new FontFamily("Consolas, Microsoft YaHei UI");
                content.BorderThickness = new Thickness(0);
                content.Background = C(dark);
                content.Foreground = C("#DEFFE9");
                content.TextWrapping = TextWrapping.NoWrap;
                content.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
                content.Padding = new Thickness(0, 6, 0, 4);
                var bar = Split(T(part.Item1 == "" ? "代码" : part.Item1, 13, "#A6E9CD", true), Gap(B("复制代码", () => Copy(snippet), false, null, "#26584A", white), 0), 0, -1);
                stack.Children.Add(Gap(Panel(Stack(bar, content), dark, 15, 12, false), 0, 9, 0, 9));
            }
            return stack;
        }
        // Conservative local check on user-selected outgoing text only. Never examine other windows or saved credentials.
        internal static bool Sensitive(string text)
        {
            return Regex.IsMatch(text ?? "", @"(?i)(?:\b(?:[\w-]*api[_-]?key|access[_-]?token|password|passwd|client[_-]?secret)\b|口令|密码)[""']?\s*[:=：]\s*[""']?[^\s""',;]{6,}|\bBearer\s+[a-z0-9_.~+/=-]{12,}|\bsk-[A-Za-z0-9_-]{18,}|-----BEGIN [A-Z ]*PRIVATE KEY-----", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(350));
        }
    }
}
