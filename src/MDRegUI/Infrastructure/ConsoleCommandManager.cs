using System.Diagnostics;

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
            process.Start();
            process.WaitForExit();

            stdOut = process.StandardOutput.ReadToEnd();
            stdErr = process.StandardError.ReadToEnd();
            exitCode = process.ExitCode;
        }
    }
}
