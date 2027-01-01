using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;
using MDRegUI.Config;
using MDRegUI.Infrastructure;
using MDRegUI.Localization;

namespace MDRegUI.ViewModel.Tasks
{
    // ====================================================================
    //  注册表与系统（修改类，执行前自动备份）——逻辑逐行移植自上游
    // ====================================================================

    public sealed class Ra2RegTask : TaskBase
    {
        public override string TaskId { get { return "Ra2Reg"; } }
        public override string DescriptionKey { get { return "Task_Ra2Reg"; } }

        public override void DoWork(TaskContext ctx)
        {
            string gameDir = ctx.GameDir;

            // 与上游一致：22 位数字序列号
            var rng = new Random();
            char[] randomedChars = "0123456789".ToCharArray();
            int snLength = 22;
            var sb = new StringBuilder();
            for (int i = 0; i < snLength; i++) { sb.Append(randomedChars[rng.Next(randomedChars.Length)]); }
            string sn = sb.ToString();

            // ---- 备份：写入前快照全部将写的注册表值 ----
            SnapshotKey(ctx, @"SOFTWARE\Westwood\Red Alert 2", new[] { "Serial", "Name", "InstallPath", "SKU", "Version" });
            SnapshotKey(ctx, @"SOFTWARE\Westwood\Yuri's Revenge", new[] { "Serial", "Name", "InstallPath", "SKU", "Version" });

            using (var HKLM_32 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
            using (var ra2Key = HKLM_32.CreateSubKey(@"SOFTWARE\Westwood\Red Alert 2"))
            {
                ra2Key.SetValue("Serial", sn);
                ra2Key.SetValue("Name", "Red Alert 2");
                ra2Key.SetValue("InstallPath", Path.Combine(gameDir, AppConfig.Current.Ra2InstallPathExe));
                ra2Key.SetValue("SKU", 8448);
                ra2Key.SetValue("Version", 65542);
            }

            using (var HKLM_32 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
            using (var yrKey = HKLM_32.CreateSubKey(@"SOFTWARE\Westwood\Yuri's Revenge"))
            {
                yrKey.SetValue("Serial", sn);
                yrKey.SetValue("Name", "Yuri's Revenge");
                yrKey.SetValue("InstallPath", Path.Combine(gameDir, AppConfig.Current.YrInstallPathExe));
                yrKey.SetValue("SKU", 10496);
                yrKey.SetValue("Version", 65537);
            }

            TaskReporter.Info(this, Strings.T("Ra2RegTask_RegistryWriteSuccess"));

            if (AppConfig.Current.RequireBlowfishRegistration)
            {
                string blowfishPath = Path.Combine(gameDir, "Blowfish.dll");
                if (!File.Exists(blowfishPath))
                {
                    throw new LocalizedException(Strings.T("Ra2RegTask_BlowfishNotFound"));
                }

                int exitCode; string stdOut, stdErr;
                ConsoleCommandManager.RunConsoleCommand("regsvr32.exe", "/s \"" + blowfishPath + "\"", out exitCode, out stdOut, out stdErr);

                if (!string.IsNullOrWhiteSpace(stdOut)) { TaskReporter.Info(this, stdOut.Trim()); }
                if (!string.IsNullOrWhiteSpace(stdErr)) { TaskReporter.Warn(this, stdErr.Trim()); }
                if (exitCode != 0)
                {
                    TaskReporter.Error(this, Strings.F("Task_ProcessExitCodeFailure", exitCode));
                }
                else
                {
                    TaskReporter.Info(this, Strings.T("Ra2RegTask_BlowfishRegistered"));
                }
            }
            else
            {
                TaskReporter.Info(this, Strings.T("Ra2RegTask_BlowfishNotRequired"));
            }
        }

        private void SnapshotKey(TaskContext ctx, string keyPath, string[] valueNames)
        {
            foreach (string name in valueNames)
            {
                ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKLM32", keyPath, name, Strings.T(DescribeValue(name)));
            }
        }

        /// <summary>还原界面按值名显示对应人话描述，避免 5 个值都写成"游戏序列号"。</summary>
        private static string DescribeValue(string valueName)
        {
            switch (valueName)
            {
                case "Serial": return "Backup_Desc_Serial";
                case "Name": return "Backup_Desc_Name";
                case "InstallPath": return "Backup_Desc_InstallPath";
                case "SKU": return "Backup_Desc_Sku";
                case "Version": return "Backup_Desc_Version";
                default: return "Backup_Desc_Serial";
            }
        }
    }

    public sealed class CompatibilitySettingTask : TaskBase
    {
        public override string TaskId { get { return "CompatibilitySetting"; } }
        public override string DescriptionKey { get { return "Task_CompatibilitySetting"; } }

        // 与上游一致：RUNASADMIN 开关由编译期常量固定为 true（本工具需管理员权限写入）；
        // 启动器同样设为 HIGHDPIAWARE（LauncherExeDpiUnaware = false）。
        private const bool ExeRunAsAdmin = true;

        public override void DoWork(TaskContext ctx)
        {
            string gameDir = ctx.GameDir;
            var dpiAwareExePath = new System.Collections.Generic.List<string>
            {
                Path.Combine(gameDir, AppConfig.Current.GameExeName),
                Path.Combine(gameDir, AppConfig.Current.SecondaryGameExeName),
                Path.Combine(gameDir, AppConfig.Current.LauncherExeName),
            };
            var dpiUnawareExePath = new System.Collections.Generic.List<string>();

            // 备份：快照各 exe 的兼容性标记
            foreach (string exePath in dpiAwareExePath)
            {
                ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKCU", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", exePath, Strings.T("Backup_Desc_Compat"));
            }
            foreach (string exePath in dpiUnawareExePath)
            {
                ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKCU", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", exePath, Strings.T("Backup_Desc_Compat"));
            }

            using (var registryKey = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers"))
            {
                foreach (string exePath in dpiAwareExePath)
                {
                    registryKey.SetValue(exePath, ExeRunAsAdmin ? "~ RUNASADMIN HIGHDPIAWARE" : "~ HIGHDPIAWARE");
                }
                foreach (string exePath in dpiUnawareExePath)
                {
                    registryKey.SetValue(exePath, ExeRunAsAdmin ? "~ RUNASADMIN DPIUNAWARE" : "~ DPIUNAWARE");
                }
            }
        }
    }

    public sealed class ForegroundLockTimeoutTask : TaskBase
    {
        public override string TaskId { get { return "ForegroundLockTimeout"; } }
        public override string DescriptionKey { get { return "Task_ForegroundLockTimeout"; } }

        public override void DoWork(TaskContext ctx)
        {
            using (var hkcu = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default))
            using (var key = hkcu.CreateSubKey(@"Control Panel\Desktop"))
            {
                // 与本方法内读取处的判空保持一致：键打不开时不能走到 key.SetValue 触发 NRE。
                // 以 Warn 告知而非让 BackgroundWorker 报一句难懂的 NullReferenceException。
                if (key == null)
                {
                    TaskReporter.Warn(this, Strings.T("RegistryKeyUnavailable"));
                    return;
                }
                object val = key.GetValue("ForegroundLockTimeout");
                int valDword = val == null ? 0 : Convert.ToInt32(val, CultureInfo.InvariantCulture);
                int valDefault = AppConfig.Current.ForegroundLockTimeoutMs; // 默认 0x30D40，与上游一致
                if (valDword >= valDefault)
                {
                    TaskReporter.Info(this, Strings.F("ForegroundLockTimeoutTask_SufficientTimeout", valDefault));
                }
                else
                {
                    TaskReporter.Warn(this, Strings.F("ForegroundLockTimeoutTask_InsufficientTimeout", valDefault));

                    // 修改前备份
                    ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKCU", @"Control Panel\Desktop", "ForegroundLockTimeout", Strings.T("Backup_Desc_FgLock"));

                    key.SetValue("ForegroundLockTimeout", valDefault, RegistryValueKind.DWord);
                    TaskReporter.Info(this, Strings.F("ForegroundLockTimeoutTask_FixedTimeout", valDefault));
                }
            }
        }
    }

    public sealed class DDrawDLLTask : TaskBase
    {
        public override string TaskId { get { return "DDrawDLL"; } }
        public override string DescriptionKey { get { return "Task_DDrawDLL"; } }

        public override void DoWork(TaskContext ctx)
        {
            const string dllName = "ddraw.dll";
            using (var registryKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\KnownDLLs", false))
            {
                object dllItem = registryKey == null ? null : registryKey.GetValue(dllName);
                if (dllItem != null)
                {
                    TaskReporter.Warn(this, Strings.F("DDrawDLLTask_RegistryEntryAbnormal", dllName));
                }
                else
                {
                    TaskReporter.Info(this, Strings.F("DDrawDLLTask_RegistryEntryNormal", dllName));
                }
            }

            using (var registryKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager", true))
            {
                // 与上面只读打开处一致：键不可写/不存在时不能解引用 null。
                if (registryKey == null)
                {
                    TaskReporter.Warn(this, Strings.T("RegistryKeyUnavailable"));
                    return;
                }
                const string keyName = "ExcludeFromKnownDlls";
                object exclusiveDlls = registryKey.GetValue(keyName);
                if (exclusiveDlls == null)
                {
                    // 修改前备份
                    ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKLM", @"SYSTEM\CurrentControlSet\Control\Session Manager", keyName, Strings.T("Backup_Desc_ExcludeKnownDlls"));
                    registryKey.SetValue(keyName, new string[] { dllName }, RegistryValueKind.MultiString);
                    return;
                }

                var exclusiveDllsKind = registryKey.GetValueKind("ExcludeFromKnownDlls");
                if (exclusiveDllsKind != RegistryValueKind.MultiString)
                {
                    throw new LocalizedException(Strings.F("DDrawDLLTask_ExcludeFromKnownDllsWrongType",
                        RegistryValueKind.MultiString.ToString(), exclusiveDllsKind.ToString()));
                }

                // 修改前备份
                ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKLM", @"SYSTEM\CurrentControlSet\Control\Session Manager", keyName, Strings.T("Backup_Desc_ExcludeKnownDlls"));

                var exclusiveDllsArray = (exclusiveDlls as string[]).ToList();
                if (!exclusiveDllsArray.Contains(dllName))
                {
                    exclusiveDllsArray.Add(dllName);
                }

                registryKey.SetValue(keyName, exclusiveDllsArray.ToArray(), RegistryValueKind.MultiString);
                TaskReporter.Info(this, Strings.F("DDrawDLLTask_AddedToExcludeFromKnownDlls", dllName));
            }
        }
    }

    public sealed class ProcessMitigationTask : TaskBase
    {
        public override string TaskId { get { return "ProcessMitigation"; } }
        public override string DescriptionKey { get { return "Task_ProcessMitigation"; } }

        public override void DoWork(TaskContext ctx)
        {
            if (!(Environment.OSVersion.Version.Major >= 10 && Environment.OSVersion.Version.Build >= 16299))
            {
                TaskReporter.Info(this, Strings.T("Task_OsVersionTooLow_NoFeature"));
                return;
            }

            bool hasASLRTurnedOffForGamemd;
            {
                // 修改前备份：Set-ProcessMitigation 实质改写 IFEO\<exe>\MitigationOptions，
                // 属修改类任务，必须先快照原值才能在「还原备份」中撤销（BackupStore 支持 Binary/QWord）。
                string ifeoKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\" + AppConfig.Current.GameExeName;
                ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKLM", ifeoKeyPath, "MitigationOptions",
                    Strings.T("Backup_Desc_ProcessMitigation"));

                int exitCode; string stdOut, stdErr;
                // 与 DefenderExclusions 一致：显式绕过默认执行策略，否则 Restricted/AllSigned
                // 策略下 Set-ProcessMitigation 被拦截，命令静默失败却显示"修改完成"。
                ConsoleCommandManager.RunConsoleCommand("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"Set-ProcessMitigation -Name "
                        + AppConfig.Current.GameExeName + " -Disable ForceRelocateImages\"",
                    out exitCode, out stdOut, out stdErr);

                if (!string.IsNullOrWhiteSpace(stdOut)) { TaskReporter.Info(this, stdOut.Trim()); }
                if (!string.IsNullOrWhiteSpace(stdErr)) { TaskReporter.Warn(this, stdErr.Trim()); }
                hasASLRTurnedOffForGamemd = exitCode == 0;
            }

            {
                int exitCode; string stdOut, stdErr;
                ConsoleCommandManager.RunConsoleCommand("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"((Get-ProcessMitigation -System).ASLR.ForceRelocateImages -eq [Microsoft.Samples.PowerShell.Commands.OPTIONVALUE]::ON) -as [int]\"",
                    out exitCode, out stdOut, out stdErr);

                if (!string.IsNullOrWhiteSpace(stdErr)) { TaskReporter.Warn(this, stdErr.Trim()); }
                if (exitCode != 0)
                {
                    TaskReporter.Error(this, Strings.F("Task_ProcessExitCodeFailure", exitCode));
                }

                bool stdOutIsNumeric = int.TryParse(stdOut.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out int stdOutInt);
                if (stdOutIsNumeric && stdOutInt == 1)
                {
                    if (hasASLRTurnedOffForGamemd)
                    {
                        TaskReporter.Info(this, Strings.F("ProcessMitigationTask_AslrDefaultOnSuccessfullyDisabled", AppConfig.Current.GameExeName));
                    }
                    else
                    {
                        TaskReporter.Warn(this, Strings.F("ProcessMitigationTask_AslrDefaultOnFailedToDisable", AppConfig.Current.GameExeName));
                    }
                }
                else if (stdOutIsNumeric && stdOutInt == 0)
                {
                    TaskReporter.Info(this, Strings.T("ProcessMitigationTask_AslrDefaultOff"));
                }
                else
                {
                    TaskReporter.Warn(this, Strings.F("ProcessMitigationTask_UnrecognizedBoolean",
                        string.IsNullOrWhiteSpace(stdOut) ? "(empty)" : stdOut.Trim()));
                }
            }
        }
    }

    public sealed class FirewallSettingTask : TaskBase
    {
        public override string TaskId { get { return "FirewallSetting"; } }
        public override string DescriptionKey { get { return "Task_FirewallSetting"; } }

        public override void DoWork(TaskContext ctx)
        {
            if (!(Environment.OSVersion.Version.Major >= 6))
            {
                TaskReporter.Error(this, Strings.T("FirewallSettingTask_OsVersionTooLow"));
                return;
            }

            string prefix = AppConfig.Current.FirewallRulePrefix;
            var exePaths = new System.Collections.Generic.List<string>
            {
                Path.Combine(ctx.GameDir, AppConfig.Current.GameExeName),
                Path.Combine(ctx.GameDir, "Resources", "clientdx.exe"),
                Path.Combine(ctx.GameDir, "Resources", "clientogl.exe"),
                Path.Combine(ctx.GameDir, "Resources", "clientxna.exe"),
            };
            // 启动器 exe 也在列（上游用 LauncherExeName 参与？——上游列表不含 Launcher；保持上游行为）
            // cfg [TaskParams] FirewallExtraExes 追加自定义客户端/启动器（相对游戏目录，已过滤引号等危险字符）。
            // 追加而非替换：固定四项始终保留；与既有项重复（忽略大小写）的条目跳过，避免重复规则。
            var allExePaths = new System.Collections.Generic.List<string>(exePaths);
            foreach (string rel in AppConfig.Current.FirewallExtraExes)
            {
                string extra = Path.Combine(ctx.GameDir, rel.Replace('/', Path.DirectorySeparatorChar));
                if (!allExePaths.Any(p => string.Equals(p, extra, StringComparison.OrdinalIgnoreCase)))
                {
                    allExePaths.Add(extra);
                }
            }
            foreach (string exePath in allExePaths)
            {
                foreach (string direction in new string[] { "in", "out" })
                {
                    string exePathHash32 = GetExePathHashHex32(exePath);
                    string ruleName = prefix + "-" + direction + "-" + exePathHash32;

                    // 修改前备份：记录规则执行前是否存在
                    ctx.Backup.SnapshotFirewallRule(this.TaskId, ruleName, RuleExists(ruleName), Strings.T("Backup_Desc_FwRule"));

                    // 与上游一致：先删旧规则（忽略错误），再加新规则
                    int exitCode; string stdOut, stdErr;
                    ConsoleCommandManager.RunConsoleCommand("cmd.exe",
                        "/c \"chcp 65001 > NUL && netsh advfirewall firewall delete rule name=\\\"" + ruleName + "\\\" dir=" + direction + "\"",
                        out exitCode, out stdOut, out stdErr);

                    ConsoleCommandManager.RunConsoleCommand("cmd.exe",
                        "/c \"chcp 65001 > NUL && netsh advfirewall firewall add rule name=\\\"" + ruleName + "\\\" dir=" + direction + " action=allow program=\\\"" + exePath + "\\\"\"",
                        out exitCode, out stdOut, out stdErr);

                    if (!string.IsNullOrWhiteSpace(stdOut)) { TaskReporter.Info(this, stdOut.Trim()); }
                    if (!string.IsNullOrWhiteSpace(stdErr)) { TaskReporter.Warn(this, stdErr.Trim()); }
                    if (exitCode != 0)
                    {
                        TaskReporter.Error(this, Strings.F("Task_ProcessExitCodeFailure", exitCode));
                    }
                }
            }
        }

        private static bool RuleExists(string ruleName)
        {
            int exitCode; string stdOut, stdErr;
            ConsoleCommandManager.RunConsoleCommand("cmd.exe",
                "/c \"chcp 65001 > NUL && netsh advfirewall firewall show rule name=\\\"" + ruleName + "\\\"\"",
                out exitCode, out stdOut, out stdErr);
            // 与系统区域设置无关的判定：规则匹配时 netsh 输出含表格虚线分隔行；
            // 无匹配时只输出本地化提示（英文 "No rules match..."、中文
            // "没有与指定标准相匹配的规则"——依赖英文字符串在中文系统上必然误判）。
            // 弃用「回显规则名」判定：玩家自建规则名可能含非 ASCII 字符，
            // chcp 65001 下回显可能转码损坏导致误判。与 RestoreService.FirewallRuleExists 一致。
            return exitCode == 0 && stdOut != null && stdOut.IndexOf("---", StringComparison.Ordinal) >= 0;
        }

        private static string GetExePathHashHex32(string path)
        {
            byte[] digest;
            using (var hash = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(path);
                digest = hash.ComputeHash(bytes);
            }
            string exePathHash32 = ByteArrayToHex(digest);
            if (exePathHash32.Length > 16)
            {
                exePathHash32 = exePathHash32.Substring(0, 16);
            }
            return exePathHash32;
        }

        private static string ByteArrayToHex(byte[] arr)
        {
            var ret = new StringBuilder();
            for (int i = 0; i < arr.Length; i++)
            {
                ret.Append(arr[i].ToString("X2", CultureInfo.InvariantCulture));
            }
            return ret.ToString();
        }
    }

    public sealed class XboxGameBarTask : TaskBase
    {
        public override string TaskId { get { return "XboxGameBar"; } }
        public override string DescriptionKey { get { return "Task_XboxGameBar"; } }

        public override void DoWork(TaskContext ctx)
        {
            if (!(Environment.OSVersion.Version.Major >= 10))
            {
                TaskReporter.Info(this, Strings.T("Task_OsVersionTooLow_NoFeature"));
                return;
            }

            bool gameBarEnabled = IsGameBarEnabled();
            if (gameBarEnabled)
            {
                TaskReporter.Warn(this, Strings.T("XboxGameBarTask_GameBarEnabled"));
            }
        }

        private static bool IsGameBarEnabled()
        {
            // 与上游一致：先查 GameConfigStore\GameDVR_Enabled，再查 GameDVR\AppCaptureEnabled
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore", false))
                {
                    object name = key == null ? null : key.GetValue("GameDVR_Enabled");
                    return name != null && Convert.ToInt32(name, CultureInfo.InvariantCulture) == 1;
                }
            }
            catch (Exception) { }
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", false))
                {
                    object name = key == null ? null : key.GetValue("AppCaptureEnabled");
                    return name != null && Convert.ToInt32(name, CultureInfo.InvariantCulture) == 1;
                }
            }
            catch (Exception) { }
            return false;
        }
    }

    /// <summary>
    /// 将游戏目录加入 Windows Defender 排除项（可还原）。
    /// 老版 gamemd.exe / *.dll 常被 Defender 误报并隔离，导致游戏文件缺失；
    /// 排除整个游戏目录是最直接有效的修复。走官方 cmdlet，兼容篡改防护。
    /// </summary>
    public sealed class DefenderExclusionTask : TaskBase
    {
        public override string TaskId { get { return "DefenderExclusion"; } }
        public override string DescriptionKey { get { return "Task_DefenderExclusion"; } }

        public override void DoWork(TaskContext ctx)
        {
            string gameDir = ctx.GameDir;

            // 修改前备份：记录该目录当前是否已排除（原本存在→还原时跳过，不动玩家自己的设置）
            bool existedBefore = DefenderExclusions.IsExcluded(gameDir);
            ctx.Backup.SnapshotDefenderExclusion(this.TaskId, gameDir, existedBefore,
                Strings.T("Backup_Desc_DefenderExclusion"));

            if (existedBefore)
            {
                TaskReporter.Info(this, Strings.T("DefenderExclusionTask_AlreadyExcluded"));
                return;
            }

            string error;
            if (DefenderExclusions.Add(gameDir, out error))
            {
                TaskReporter.Info(this, Strings.T("DefenderExclusionTask_Added"));
            }
            else
            {
                // cmdlet 不可用 / 被策略拦截：告警而非崩溃，游戏仍可运行（只是未加排除）
                TaskReporter.Warn(this, Strings.F("DefenderExclusionTask_Failed",
                    string.IsNullOrWhiteSpace(error) ? "(empty)" : error.Trim()));
            }
        }
    }
}
