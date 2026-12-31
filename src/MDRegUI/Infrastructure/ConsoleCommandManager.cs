using System;
using System.Diagnostics;
using System.Text;

namespace MDRegUI.Infrastructure
{
    /// <summary>
    /// 外部命令执行：异步读取 stdout/stderr 防管道死锁；带超时与进程树清理，
    /// 防止 netsh/powershell 等子进程挂起导致 BackgroundWorker 永久阻塞、界面假死。
    /// </summary>
    public static class ConsoleCommandManager
    {
        private const int DefaultTimeoutMs = 60000;

        public static void RunConsoleCommand(string command, string argument, out int exitCode, out string stdOut, out string stdErr)
        {
            RunConsoleCommand(command, argument, DefaultTimeoutMs, out exitCode, out stdOut, out stdErr);
        }

        public static void RunConsoleCommand(string command, string argument, int timeoutMs, out int exitCode, out string stdOut, out string stdErr)
        {
            var outBuilder = new StringBuilder();
            var errBuilder = new StringBuilder();
            var builderLock = new object();
            var process = new Process();
            try
            {
                process.StartInfo = new ProcessStartInfo()
                {
                    FileName = command,
                    Arguments = argument,
                    RedirectStandardInput = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };

                // 先挂异步读取再等待退出：若先 WaitForExit 再 ReadToEnd，
                // 输出超过管道缓冲区时子进程写阻塞、父进程等退出，双方死锁。
                process.OutputDataReceived += (s, e) =>
                {
                    if (e.Data != null) { lock (builderLock) { outBuilder.AppendLine(e.Data); } }
                };
                process.ErrorDataReceived += (s, e) =>
                {
                    if (e.Data != null) { lock (builderLock) { errBuilder.AppendLine(e.Data); } }
                };

                if (!process.Start())
                {
                    throw new InvalidOperationException("Failed to start process: " + command);
                }
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                if (!process.WaitForExit(timeoutMs))
                {
                    KillProcessTree(process);
                    process.WaitForExit(3000);
                    throw new TimeoutException(string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "Command '{0}' timed out after {1} ms.", command, timeoutMs));
                }
                // WaitForExit(int) 不等待异步输出事件全部完成，须再调用无参重载确保 flush。
                process.WaitForExit();

                lock (builderLock)
                {
                    stdOut = outBuilder.ToString();
                    stdErr = errBuilder.ToString();
                }
                exitCode = process.ExitCode;
            }
            finally
            {
                process.Dispose();
            }
        }

        private static void KillProcessTree(Process process)
        {
            try
            {
                var killer = new ProcessStartInfo("taskkill.exe", "/T /F /PID " + process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using (var p = Process.Start(killer))
                {
                    if (p != null) { p.WaitForExit(3000); }
                }
            }
            catch (Exception) { }
            try { if (!process.HasExited) { process.Kill(); } }
            catch (Exception) { }
        }
    }
}
