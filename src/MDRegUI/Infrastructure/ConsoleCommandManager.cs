using System.Diagnostics;
using System.Text;

namespace MDRegUI.Infrastructure
{
    public static class ConsoleCommandManager
    {
        public static void RunConsoleCommand(string command, string argument, out int exitCode, out string stdOut, out string stdErr)
        {
            var process = new Process();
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

            stdOut = outBuilder.ToString();
            stdErr = errBuilder.ToString();
            exitCode = process.ExitCode;
        }
    }
}
