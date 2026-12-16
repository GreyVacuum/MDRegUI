using System;

namespace MDRegUI.Infrastructure
{
    /// <summary>
    /// Windows Defender 排除目录的查询 / 添加 / 移除封装。
    ///
    /// 设计要点：
    /// - 不直接写注册表 HKLM\...\Exclusions\Paths：Defender 篡改防护(Tamper Protection)
    ///   会拦截甚至回滚直接注册表写入，必须走官方 PowerShell cmdlet。
    /// - 语言无关：查询不解析本地化文本，而是让 PowerShell 输出机器可读的 "1"/"0"，
    ///   C# 侧只认这两个 token；cmdlet 缺失或报错时返回 false + 原因，绝不误判为"已排除"。
    /// - 工具以 requireAdministrator 运行，具备修改 Defender 排除项所需权限。
    /// </summary>
    public static class DefenderExclusions
    {
        /// <summary>
        /// 查询 path 是否已在 Defender 排除列表。
        /// 返回 true 表示查询成功（excluded 有效）；false 表示查询失败/环境不可用（error 说明原因）。
        /// </summary>
        public static bool QueryExcluded(string path, out bool excluded, out string error)
        {
            excluded = false;
            string script =
                "$ErrorActionPreference='Stop'; " +
                "$p=(Get-MpPreference).ExclusionPath; " +
                "if($p -and ($p -contains '" + EscapePs(path) + "')){ '1' } else { '0' }";
            int exitCode; string stdout, stderr;
            try
            {
                ConsoleCommandManager.RunConsoleCommand("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script + "\"",
                    out exitCode, out stdout, out stderr);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            if (exitCode == 0 && HasToken(stdout, "1")) { excluded = true; error = null; return true; }
            if (exitCode == 0 && HasToken(stdout, "0")) { excluded = false; error = null; return true; }
            error = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr.Trim();
            return false;
        }

        /// <summary>
        /// 查询是否已排除；查询失败时按"未排除"处理（用于任务侧：失败则尝试添加）。
        /// </summary>
        public static bool IsExcluded(string path)
        {
            bool excluded; string error;
            return QueryExcluded(path, out excluded, out error) && excluded;
        }

        /// <summary>把 path 加入 Defender 排除列表。返回是否成功；失败原因写入 error。</summary>
        public static bool Add(string path, out string error)
        {
            return RunMutating("Add-MpPreference -ExclusionPath '" + EscapePs(path) + "'", out error);
        }

        /// <summary>从 Defender 排除列表移除 path。返回是否成功；失败原因写入 error。</summary>
        public static bool Remove(string path, out string error)
        {
            return RunMutating("Remove-MpPreference -ExclusionPath '" + EscapePs(path) + "'", out error);
        }

        private static bool RunMutating(string cmd, out string error)
        {
            string script = "$ErrorActionPreference='Stop'; " + cmd + "; 'OK'";
            int exitCode; string stdout, stderr;
            try
            {
                ConsoleCommandManager.RunConsoleCommand("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script + "\"",
                    out exitCode, out stdout, out stderr);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            if (exitCode == 0 && HasToken(stdout, "OK")) { error = null; return true; }
            error = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr.Trim();
            return false;
        }

        /// <summary>PowerShell 单引号字符串转义：' → ''，避免路径含单引号时破坏脚本。</summary>
        private static string EscapePs(string value)
        {
            return (value ?? "").Replace("'", "''");
        }

        /// <summary>判断标准输出中是否存在独占一行的 token（trim 后精确相等）。</summary>
        private static bool HasToken(string stdout, string token)
        {
            if (string.IsNullOrEmpty(stdout)) { return false; }
            string[] lines = stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (string.Equals(line.Trim(), token, StringComparison.Ordinal)) { return true; }
            }
            return false;
        }
    }
}
