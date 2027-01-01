using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text;
using MDRegUI.Config;
using MDRegUI.Infrastructure;
using MDRegUI.Localization;

namespace MDRegUI.ViewModel.Tasks
{
    // ====================================================================
    //  游戏文件与配置（修改类，执行前自动备份）——逻辑逐行移植自上游
    // ====================================================================

    public sealed class UserNameTask : TaskBase
    {
        public override string TaskId { get { return "UserName"; } }
        public override string DescriptionKey { get { return "Task_UserName"; } }

        public override void DoWork(TaskContext ctx)
        {
            string iniPath = Path.Combine(ctx.GameDir, AppConfig.Current.GameConfigIniName);

            // 快照与读改写必须在同一临界区内：否则并行任务可能在别人写回后才拍快照，
            // 导致还原时丢失"修改前"的原始文件内容。
            lock (Locks.GameConfigIni)
            {
                ctx.Backup.SnapshotFile(this.TaskId, iniPath, Strings.T("Backup_Desc_ClientIni"));
                IniHelper.EditIniFile(iniPath, ini =>
                {
                    string username = ini["MultiPlayer", "Handle"];
                    if (string.IsNullOrWhiteSpace(username))
                    {
                        username = this.GetWindowsUserName();
                    }
                    if (AppConfig.Current.CheckNonAsciiUsername && !this.IsAsciiString(username))
                    {
                        TaskReporter.Warn(this, Strings.F("UserNameTask_NonAsciiUsername", username));
                    }

                    username = this.GetAsciiString(username);

                    // 与上游一致：有效 ASCII 32..127，其余剔除
                    username = new string(username.ToList().Where(c => c >= (char)32 && c <= (char)127).ToArray());

                    if (string.IsNullOrWhiteSpace(username))
                    {
                        // cfg 可配兜底昵称（分发作者统一默认名）；留空沿用上游 "NewPlayer"。
                        // 与上游同一 ASCII 政策：过滤到可打印 ASCII，过滤后为空再退 NewPlayer。
                        string configured = AppConfig.Current.DefaultUserName;
                        username = string.IsNullOrWhiteSpace(configured) ? "NewPlayer" : configured.Trim();
                        username = new string(username.Where(c => c >= (char)32 && c <= (char)126).ToArray()).Trim();
                        if (string.IsNullOrWhiteSpace(username))
                        {
                            username = "NewPlayer";
                        }
                    }

                    ini.SetValue("MultiPlayer", "Handle", username);
                    TaskReporter.Info(this, Strings.F("UserNameTask_SetUsername", username));
                });
            }
        }

        private string GetWindowsUserName()
        {
            string full = WindowsIdentity.GetCurrent().Name;
            int idx = full.IndexOf('\\');
            return idx >= 0 ? full.Substring(idx + 1) : full;
        }

        private bool IsAsciiString(string str)
        {
            string asciiStr = this.GetAsciiString(str);
            return string.Compare(str, asciiStr, StringComparison.Ordinal) == 0;
        }

        private string GetAsciiString(string str)
        {
            byte[] asciiBytes = Encoding.ASCII.GetBytes(str);
            return Encoding.ASCII.GetString(asciiBytes);
        }
    }

    /// <summary>
    /// 分辨率任务：判定方式沿用上游 ResolutionTask——
    /// 桌面分辨率 = GetSystemMetrics(SM_CXSCREEN/SM_CYSCREEN)；
    /// 若桌面分辨率被上限（默认 1920x1200）容纳则用桌面值，否则回退 1920x1080；
    /// 写入 [Video] ScreenWidth / ScreenHeight。
    /// </summary>
    public sealed class ResolutionTask : TaskBase
    {
        public override string TaskId { get { return "Resolution"; } }
        public override string DescriptionKey { get { return "Task_Resolution"; } }

        public override void DoWork(TaskContext ctx)
        {
            string iniPath = Path.Combine(ctx.GameDir, AppConfig.Current.GameConfigIniName);

            var hostResolution = ScreenResolution.GetDesktopScreenResolution();
            TaskReporter.Info(this, Strings.F("ResolutionTask_DesktopResolution", hostResolution.Width, hostResolution.Height));

            // 与上游一致：上限/回退值由 cfg 提供，默认即上游常量
            var maxResolution = new ScreenResolution(AppConfig.Current.MaxGameResolution);
            var fallbackResolutionIfTooLarge = new ScreenResolution(AppConfig.Current.FallbackGameResolution);

            // 与上游一致：maxResolution.Fits(hostResolution) = 上限能否容纳桌面。
            // 能容纳（桌面 ≤ 1920x1200）→ 用桌面原生分辨率；否则回退 1920x1080。
            // 注意方向不可写反：host.Fits(max) 含义相反，会把超大分辨率写进游戏或误回退。
            ScreenResolution finalResolution = maxResolution.Fits(hostResolution) ? hostResolution : fallbackResolutionIfTooLarge;

            // 快照与读改写必须在同一临界区内，保证备份反映"本次改动前"的真实内容。
            lock (Locks.GameConfigIni)
            {
                ctx.Backup.SnapshotFile(this.TaskId, iniPath, Strings.T("Backup_Desc_ClientIni"));
                IniHelper.EditIniFile(iniPath, ini =>
                {
                    ini.SetValue("Video", "ScreenWidth", finalResolution.Width.ToString(CultureInfo.InvariantCulture));
                    ini.SetValue("Video", "ScreenHeight", finalResolution.Height.ToString(CultureInfo.InvariantCulture));
                });
            }
            TaskReporter.Info(this, Strings.F("ResolutionTask_SetGameResolution", finalResolution.Width, finalResolution.Height));
        }
    }

    public sealed class RendererTask : TaskBase
    {
        public override string TaskId { get { return "Renderer"; } }
        public override string DescriptionKey { get { return "Task_Renderer"; } }

        public override void DoWork(TaskContext ctx)
        {
            string gameDir = ctx.GameDir;

            if (Environment.OSVersion.Version.Major >= 7 || (Environment.OSVersion.Version.Major == 6 && Environment.OSVersion.Version.Minor >= 2))
            {
                TaskReporter.Info(this, Strings.T("RendererTask_SetToCnCDDraw"));

                string cncIniPath = Path.Combine(gameDir, "Resources", AppConfig.Current.CnCDDrawIniName);
                string gameIniPath = Path.Combine(gameDir, AppConfig.Current.GameConfigIniName);

                // 与上游一致：singlecpu=false 支持多核；部署 ddraw.dll / ddraw.ini 到游戏目录。
                // 快照 + 编辑 + 部署全在 CnCDDrawDeployment 临界区内，与 RemoveZoneIdentifierTask
                // 对同一批文件的处理严格互斥，避免快照时机错位或 ADS/部署互相覆盖。
                bool success = true;
                lock (Locks.CnCDDrawDeployment)
                {
                    ctx.Backup.SnapshotFile(this.TaskId, cncIniPath, Strings.T("Backup_Desc_ClientIni"));
                    ctx.Backup.SnapshotFile(this.TaskId, Path.Combine(gameDir, "ddraw.dll"), Strings.T("Backup_Desc_GameFile"));
                    ctx.Backup.SnapshotFile(this.TaskId, Path.Combine(gameDir, "ddraw.ini"), Strings.T("Backup_Desc_GameFile"));

                    bool singleCpuNeedsFix = true;
                    IniHelper.ReadIniFile(cncIniPath, ini =>
                    {
                        string v = ini["ddraw", "singlecpu"];
                        singleCpuNeedsFix = string.Compare(v, "false", StringComparison.OrdinalIgnoreCase) != 0;
                    });

                    if (singleCpuNeedsFix)
                    {
                        IniHelper.EditIniFile(cncIniPath, ini =>
                        {
                            ini.SetValue("ddraw", "singlecpu", "false");
                        });
                    }

                    try
                    {
                        string destDDrawDllPath = Path.Combine(gameDir, "ddraw.dll");
                        string destDDrawIniPath = Path.Combine(gameDir, "ddraw.ini");

                        var destDDrawDllFile = new FileInfo(destDDrawDllPath);
                        var destDDrawIniFile = new FileInfo(destDDrawIniPath);

                        if (destDDrawDllFile.Exists && destDDrawDllFile.IsReadOnly) { destDDrawDllFile.IsReadOnly = false; }
                        if (destDDrawIniFile.Exists && destDDrawIniFile.IsReadOnly) { destDDrawIniFile.IsReadOnly = false; }

                        File.Copy(Path.Combine(gameDir, "Resources", AppConfig.Current.CnCDDrawDllName), destDDrawDllPath, true);
                        File.Copy(Path.Combine(gameDir, "Resources", AppConfig.Current.CnCDDrawIniName), destDDrawIniPath, true);
                    }
                    catch (Exception ex)
                    {
                        TaskReporter.Warn(this, Strings.F("RendererTask_DeploymentError", ex.Message));
                        success = false;
                    }
                }

                if (success)
                {
                    lock (Locks.GameConfigIni)
                    {
                        ctx.Backup.SnapshotFile(this.TaskId, gameIniPath, Strings.T("Backup_Desc_ClientIni"));
                        IniHelper.EditIniFile(gameIniPath, ini =>
                        {
                            ini.SetValue("Compatibility", "Renderer", "CnC_DDraw");
                        });
                    }
                }
            }
            else
            {
                TaskReporter.Info(this, Strings.T("RendererTask_NoRenderer"));
            }

            TaskReporter.Info(this, Strings.F("RendererTask_Hint", AppConfig.Current.GameName));
        }
    }

    public sealed class ClientVolumeTask : TaskBase
    {
        public override string TaskId { get { return "ClientVolume"; } }
        public override string DescriptionKey { get { return "Task_ClientVolume"; } }

        public override void DoWork(TaskContext ctx)
        {
            string iniPath = Path.Combine(ctx.GameDir, AppConfig.Current.GameConfigIniName);

            lock (Locks.GameConfigIni)
            {
                ctx.Backup.SnapshotFile(this.TaskId, iniPath, Strings.T("Backup_Desc_ClientIni"));
                IniHelper.EditIniFile(iniPath, ini =>
                {
                    string raw = ini["Audio", "ClientVolume"];
                    if (raw != null)
                    {
                        double value;
                        bool valueIsNumber = double.TryParse(raw, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out value);
                        if (!valueIsNumber || value > 1 || value < 0)
                        {
                            // 与上游一致：回写 0.8（cfg 可配）
                            ini.SetValue("Audio", "ClientVolume",
                                AppConfig.Current.ClientVolumeDefault.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        }
                    }
                });
            }
        }
    }

    public sealed class RemoveObsoleteFilesTask : TaskBase
    {
        public override string TaskId { get { return "RemoveObsoleteFiles"; } }
        public override string DescriptionKey { get { return "Task_RemoveObsoleteFiles"; } }

        public override void DoWork(TaskContext ctx)
        {
            string gameDirFull = Path.GetFullPath(ctx.GameDir);
            string gameDirPrefix = gameDirFull.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            // 清单来自 cfg [TaskParams] ObsoleteFiles（默认 wsock32.dll）；显式留空=不删任何文件。
            foreach (string rel in AppConfig.Current.ObsoleteFiles)
            {
                // 配置解析已拒绝绝对路径 / '..'，此处再按解析后的真实路径做一次目录包含校验（纵深防御）。
                string exePath;
                try
                {
                    exePath = Path.GetFullPath(Path.Combine(gameDirFull, rel.Replace('/', Path.DirectorySeparatorChar)));
                }
                catch (Exception)
                {
                    continue;
                }
                if (!exePath.StartsWith(gameDirPrefix, StringComparison.OrdinalIgnoreCase)) { continue; }
                if (File.Exists(exePath))
                {
                    // 删除前备份（还原可恢复文件）
                    ctx.Backup.SnapshotFile(this.TaskId, exePath, Strings.T("Backup_Desc_GameFile"));
                    try
                    {
                        File.Delete(exePath);
                    }
                    catch (Exception ex)
                    {
                        TaskReporter.Error(this, ex.Message);
                    }
                }
            }
        }
    }

    public sealed class RemoveZoneIdentifierTask : TaskBase
    {
        public override string TaskId { get { return "RemoveZoneIdentifier"; } }
        public override string DescriptionKey { get { return "Task_RemoveZoneIdentifier"; } }

        public override void DoWork(TaskContext ctx)
        {
            // 与上游一致：删除 Zone.Identifier ADS；移除的只是"网络下载标记"，
            // 文件内容不变，无需快照（不进入还原清单）。
            var failedFiles = new List<string>();
            var failedDirectories = new List<string>();
            int unblockedCount = 0;

            var deploymentFiles = new List<string>(GetDeploymentFiles(ctx.GameDir));
            var deploymentFileSet = new HashSet<string>(deploymentFiles, StringComparer.OrdinalIgnoreCase);
            lock (Locks.CnCDDrawDeployment)
            {
                foreach (string file in deploymentFiles)
                {
                    if (ProcessFile(file, failedFiles)) { unblockedCount++; }
                }
            }

            unblockedCount += ScanDirectories(ctx.GameDir, deploymentFileSet, failedFiles, failedDirectories);

            if (failedFiles.Count > 0)
            {
                TaskReporter.Warn(this, Strings.F("RemoveZoneIdentifierTask_FailedFiles", string.Join("\n", failedFiles)));
            }
            if (failedDirectories.Count > 0)
            {
                TaskReporter.Warn(this, Strings.F("RemoveZoneIdentifierTask_FailedDirectories", string.Join("\n", failedDirectories)));
            }
            if (unblockedCount > 0)
            {
                TaskReporter.Info(this, Strings.F("RemoveZoneIdentifierTask_Unblocked", unblockedCount));
            }
            else if (failedFiles.Count == 0 && failedDirectories.Count == 0)
            {
                TaskReporter.Info(this, Strings.T("RemoveZoneIdentifierTask_NoBlockedFiles"));
            }
        }

        private static IEnumerable<string> GetDeploymentFiles(string gameDir)
        {
            yield return Path.Combine(gameDir, "Resources", AppConfig.Current.CnCDDrawDllName);
            yield return Path.Combine(gameDir, "Resources", AppConfig.Current.CnCDDrawIniName);
            yield return Path.Combine(gameDir, "ddraw.dll");
            yield return Path.Combine(gameDir, "ddraw.ini");
        }

        private static int ScanDirectories(string gameDir, HashSet<string> skippedFiles, List<string> failedFiles, List<string> failedDirectories)
        {
            int unblockedCount = 0;
            var pendingDirectories = new Queue<string>();
            pendingDirectories.Enqueue(gameDir);
            while (pendingDirectories.Count > 0)
            {
                string directory = pendingDirectories.Dequeue();

                string[] files;
                try { files = Directory.GetFiles(directory); }
                catch (Exception ex) { failedDirectories.Add(directory + ": " + ex.Message); continue; }

                foreach (string file in files)
                {
                    if (skippedFiles.Contains(file)) { continue; }
                    object fileLock = Locks.GetSharedFileLock(file);
                    if (fileLock == null)
                    {
                        if (ProcessFile(file, failedFiles)) { unblockedCount++; }
                    }
                    else
                    {
                        lock (fileLock)
                        {
                            if (ProcessFile(file, failedFiles)) { unblockedCount++; }
                        }
                    }
                }

                string[] subDirectories;
                try { subDirectories = Directory.GetDirectories(directory); }
                catch (Exception ex) { failedDirectories.Add(directory + ": " + ex.Message); continue; }

                foreach (string subDirectory in subDirectories)
                {
                    // 跳过 junction / symlink 等重解析点目录：否则目录自引用会导致
                    // 无限入队、工作线程永不结束且内存持续增长。
                    try
                    {
                        if ((File.GetAttributes(subDirectory) & FileAttributes.ReparsePoint) != 0) { continue; }
                    }
                    catch (Exception ex)
                    {
                        failedDirectories.Add(subDirectory + ": " + ex.Message);
                        continue;
                    }
                    pendingDirectories.Enqueue(subDirectory);
                }
            }
            return unblockedCount;
        }

        private static bool ProcessFile(string file, List<string> failedFiles)
        {
            try
            {
                int ret = RemoveZoneIdentifier(file);
                if (ret == 0) { return true; }
                if (ret == NativeConstants.ERROR_FILE_NOT_FOUND) { return false; }
                if (ret == NativeConstants.ERROR_INVALID_NAME) { return false; }

                if (ret == NativeConstants.ERROR_ACCESS_DENIED)
                {
                    var info = new FileInfo(file);
                    if (info.Exists && info.IsReadOnly)
                    {
                        info.IsReadOnly = false;
                        try { ret = RemoveZoneIdentifier(file); }
                        finally { info.IsReadOnly = true; }
                        if (ret == 0) { return true; }
                    }
                }

                failedFiles.Add(file + ": " + new System.ComponentModel.Win32Exception(ret).Message + " (" + ret + ")");
            }
            catch (Exception ex)
            {
                failedFiles.Add(file + ": " + ex.Message);
            }
            return false;
        }

        private static int RemoveZoneIdentifier(string filePath)
        {
            string zoneIdentifier = filePath + ":Zone.Identifier";
            bool success = NativeMethods.DeleteFile(zoneIdentifier);
            return success ? 0 : System.Runtime.InteropServices.Marshal.GetLastWin32Error();
        }
    }
}
