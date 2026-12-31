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
        // 单条外部命令的最长等待时间。防止 netsh / powershell 因策略拦截、杀软扫描或
        // 交互式提示而永久挂起，令整个界面停在"执行中"且无法结束。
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
            bool exited = false;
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

                exited = process.WaitForExit(timeoutMs);
                if (!exited)
                {
                    // 超时：终止整棵进程树（cmd → netsh 等子进程一并清理），避免残留占用。
                    KillProcessTree(process);
                    process.WaitForExit(3000);
                }
                // 无参 WaitForExit() 等待异步回调全部排空，避免末尾 stdout 丢失。
                process.WaitForExit();

                try { exitCode = process.ExitCode; }
                catch (Exception) { exitCode = -1; }
            }
            catch (Exception ex)
            {
                // 启动失败等异常：写入 stderr 让上层任务以警告呈现，不向上抛——
                // 单条命令失败不应中断整个任务批次。
                lock (builderLock) { errBuilder.AppendLine(ex.Message); }
                exitCode = -1;
            }
            finally
            {
                process.Dispose();
            }

            if (!exited && string.IsNullOrWhiteSpace(errBuilder.ToString()))
            {
                lock (builderLock)
                {
                    errBuilder.AppendLine("Command timed out after " + (timeoutMs / 1000).ToString(System.Globalization.CultureInfo.InvariantCulture) + " seconds: " + command);
                }
            }

            lock (builderLock)
            {
                stdOut = outBuilder.ToString();
                stdErr = errBuilder.ToString();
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
