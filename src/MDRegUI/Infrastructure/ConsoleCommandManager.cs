using System.Diagnostics;
using System.Text;

namespace MDRegUI.Infrastructure
{
    public static class ConsoleCommandManager
    {
        public static void RunConsoleCommand(string command, string argument, out int exitCode, out string stdOut, out string stdErr)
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

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                // 无参 WaitForExit() 只保证进程退出，不保证异步 OutputDataReceived 回调已全部排空。
                // 再调一次带超时的重载，等待异步事件处理完成，避免最后几行 stdout 丢失导致
                // Defender token（1/0/OK）判定误判。MSDN 推荐的组合等待方式。
                process.WaitForExit(5000);

                stdOut = outBuilder.ToString();
                stdErr = errBuilder.ToString();
                exitCode = process.ExitCode;
            }
        }
    }
}
