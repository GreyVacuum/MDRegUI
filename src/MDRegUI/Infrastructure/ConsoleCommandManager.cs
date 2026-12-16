using System;
using System.Diagnostics;
using System.Text;

namespace MDRegUI.Infrastructure
{
    public static class ConsoleCommandManager
    {
        // 单条外部命令的最长等待时间。防止 netsh / powershell 因策略拦截、杀软扫描或
        // 交互式提示而永久挂起，令整个界面停在"执行中"且无法结束。超时后终止子进程，
        // 并把超时写成 stderr 让上层任务以警告形式呈现，而不是无声卡死。
        private const int CommandTimeoutMs = 30000;

        public static void RunConsoleCommand(string command, string argument, out int exitCode, out string stdOut, out string stdErr)
        {
            RunCore(command, argument, CommandTimeoutMs, out exitCode, out stdOut, out stdErr);
        }

        private static void RunCore(string command, string argument, int timeoutMs, out int exitCode, out string stdOut, out string stdErr)
        {
            using (var process = new Process())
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
                var outBuilder = new StringBuilder();
                var errBuilder = new StringBuilder();
                process.OutputDataReceived += (s, e) => { if (e.Data != null) { outBuilder.AppendLine(e.Data); } };
                process.ErrorDataReceived += (s, e) => { if (e.Data != null) { errBuilder.AppendLine(e.Data); } };

                bool exited = false;
                try
                {
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    exited = process.WaitForExit(timeoutMs);
                    if (!exited)
                    {
                        // 超时：终止子进程，避免 netsh 残留占用。
                        try { process.Kill(); } catch (Exception) { }
                        process.WaitForExit(5000);
                    }
                    // 无参 WaitForExit() 只保证进程退出，不保证异步回调已全部排空。
                    // 再调一次带超时的重载等待异步事件处理完成，避免末尾 stdout 丢失。
                    process.WaitForExit(5000);
                }
                catch (Exception ex)
                {
                    errBuilder.AppendLine(ex.Message);
                }

                if (!exited && string.IsNullOrWhiteSpace(errBuilder.ToString()))
                {
                    errBuilder.AppendLine("Command timed out after " + (timeoutMs / 1000) + " seconds: " + command);
                }

                stdOut = outBuilder.ToString();
                stdErr = errBuilder.ToString();
                try { exitCode = process.ExitCode; }
                catch (Exception) { exitCode = -1; }
            }
        }
    }
}
