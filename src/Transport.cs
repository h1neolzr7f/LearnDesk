using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
namespace Study
{
    public static partial class Engine
    {
        internal static async Task<string> Bounded(StreamReader reader, int max)
        {
            var sb = new StringBuilder();
            var chars = new char[4096];
            bool tooLong = false;
            for (; ; )
            {
                var n = await reader.ReadAsync(chars, 0, chars.Length).ConfigureAwait(false);
                if (n == 0)
                    break;
                if (sb.Length + n > max)
                    tooLong = true;
                if (!tooLong)
                    sb.Append(chars, 0, n);
            }
            if (tooLong)
                throw new InvalidDataException("外部程序返回内容过长，请缩小范围后重试。");
            return sb.ToString();
        }
        static void Cleanup(string path)
        {
            try
            {
                var root = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\') + "\\";
                var dir = new DirectoryInfo(path);
                if (dir.Parent == null || !string.Equals(dir.Parent.FullName.TrimEnd('\\') + "\\", root, StringComparison.OrdinalIgnoreCase) ||
                  !dir.Name.StartsWith("LearnDeskRun-") || !Guid.TryParseExact(dir.Name.Substring(13), "N", out _) ||
                  (dir.Attributes & FileAttributes.ReparsePoint) != 0)
                    return;
                dir.Delete(true);
            }
            catch { }
        }
        internal static async Task<string> RouteLabel(CancellationToken ct)
        {
            var si = DshStart();
            int pos = si.Arguments.LastIndexOf("headless --permission-mode", StringComparison.Ordinal);
            if (pos < 0)
                return "";
            si.Arguments = si.Arguments.Substring(0, pos) + "--profile headless --dump-config";
            si.WorkingDirectory = Path.GetTempPath();
            using (var p = Process.Start(si))
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeout.CancelAfter(6500);
                using (timeout.Token.Register(() => { try { if (!p.HasExited) p.Kill(); } catch { } }))
                {
                    var errors = Bounded(p.StandardError, 96000);
                    bool section = false;
                    string provider = "", model = "";
                    while (true)
                    {
                        string line = await p.StandardOutput.ReadLineAsync().ConfigureAwait(false);
                        if (line == null)
                            break;
                        if (line.StartsWith("- id:"))
                            section = line.Trim() == "- id: agent-default-model";
                        if (!section)
                            continue;
                        var m = System.Text.RegularExpressions.Regex.Match(line, @"^    (provider|model): ['""]?([\w\d./-]{1,95})['""]?\s*$");
                        if (m.Success)
                        {
                            if (m.Groups[1].Value == "provider")
                                provider = m.Groups[2].Value;
                            else
                                model = m.Groups[2].Value;
                        }
                    }
                    await errors.ConfigureAwait(false);
                    await Task.Run(() => p.WaitForExit()).ConfigureAwait(false);
                    ct.ThrowIfCancellationRequested();
                    if (timeout.IsCancellationRequested)
                        throw new TimeoutException("读取 DSH 配置超时。");
                    return p.ExitCode == 0 && model != "" ? provider + "   /   " + model : "";
                }
            }
        }
        internal static string DshReason(string err)
        {
            return err.Contains("401") || err.Contains("403") ? "服务未授权。" : err.Contains("429") ? "服务限流，请稍后重试。" : err.Contains("402") || err.Contains("QUOTA") || err.Contains("Insufficient Balance") ? "服务余额或可用额度不足。" : err.Contains("TRANSPORT") ? "DSH 连接不到模型服务，请检查网络或代理。" : "请检查网络、模型和 DSH 版本。";
        }
        public static async Task<string> Dsh(string task, CancellationToken ct, bool useProfile = true)
        {
            ct.ThrowIfCancellationRequested();
            var si = DshStart();
            string cwd = Path.Combine(Path.GetTempPath(), "LearnDeskRun-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cwd);
            try
            {
                si.WorkingDirectory = cwd;
                if (!useProfile)
                    si.EnvironmentVariables["DSH_HOME"] = Path.Combine(cwd, "profile");
                using (var f = Assembly.GetExecutingAssembly().GetManifestResourceStream("policy"))
                using (var outFile = new FileStream(Path.Combine(cwd, "tutor.yml"), FileMode.CreateNew, FileAccess.Write))
                    f.CopyTo(outFile);
                si.Arguments = si.Arguments.Replace("headless --permission-mode", "--profile headless --patch ./tutor.yml --permission-mode");
                using (var p = Process.Start(si))
                using (ct.Register(delegate
                {
                    try
                    {
                        if (!p.HasExited)
                            p.Kill();
                    }
                    catch { }
                }))
                {
                    var stdout = Bounded(p.StandardOutput, 80000);
                    var stderr = Bounded(p.StandardError, 200000);
                    byte[] bytes = new UTF8Encoding(false).GetBytes(task + "\n");
                    try
                    {
                        await p.StandardInput.BaseStream.WriteAsync(bytes, 0, bytes.Length, ct).ConfigureAwait(false);
                    }
                    catch (IOException) { ct.ThrowIfCancellationRequested(); throw new Exception("DSH 未接收问题。请检查入口、版本和配置。"); }
                    finally { p.StandardInput.BaseStream.Close(); }
                    var done = Task.WhenAll(Task.Run(() => p.WaitForExit()), stdout, stderr);
                    if (await Task.WhenAny(done, Task.Delay(185000, ct)).ConfigureAwait(false) != done)
                    {
                        try
                        {
                            if (!p.HasExited)
                                p.Kill();
                        }
                        catch { }
                        ct.ThrowIfCancellationRequested();
                        throw new TimeoutException("DSH 未及时结束，请重试。");
                    }
                    ct.ThrowIfCancellationRequested();
                    await done.ConfigureAwait(false);
                    string err = await stderr.ConfigureAwait(false);
                    if (p.ExitCode != 0)
                    {

                        string reason = DshReason(err);
                        throw new Exception("DSH 退出码 " + p.ExitCode + "。" + reason + (useProfile ? "" : "隔离模式使用 DEEPSEEK_API_KEY。使用已有登录时请在设置中启用本机配置。"));
                    }
                    return await stdout.ConfigureAwait(false);
                }
            }
            finally { Cleanup(cwd); }
        }
    }
}
