using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MDRegUI.Config;

namespace MDRegUI.Backup
{
    /// <summary>
    /// 清理服务：枚举并删除本工具生成的备份批次与日志文件。
    /// 安全红线：只处理配置目录【直系子级】中、且【命名符合本工具规则】的项；
    /// 绝不去重目录下任何名字不符的文件（避免误删玩家放进来的其它数据）。
    /// </summary>
    public static class CleanupService
    {
        public enum CleanupKind { Backup, Log }

        public sealed class CleanupItem
        {
            public string Name;          // 显示名（目录名 / 文件名）
            public string FullPath;
            public CleanupKind Kind;
            public long SizeBytes;
            public DateTime LastWrite;
            public bool IsDirectory;

            public string SizeText
            {
                get
                {
                    if (this.IsDirectory) { return "--"; }
                    if (this.SizeBytes < 1024) { return this.SizeBytes + " B"; }
                    if (this.SizeBytes < 1024 * 1024) { return (this.SizeBytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB"; }
                    return (this.SizeBytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
                }
            }
            public string DateText { get { return this.LastWrite.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); } }
        }

        // 备份批次目录名：yyyyMMdd-HHmmss
        private static readonly Regex BatchNameRe = new Regex(@"^\d{8}-\d{6}$", RegexOptions.Compiled);
        // 日志中间段：程序实际生成的几类后缀（空=自动/手动日志、Diag、crash、RestoreFailed）。
        // 注意 crash / RestoreFailed 是异常兜底路径，硬编码 MDRegUI 前缀，不随品牌。
        private static readonly string[] LogKinds = { "", "Diag", "crash", "RestoreFailed" };

        /// <summary>
        /// 日志是否符合本工具命名：前缀须为内置 MDRegUI 或当前品牌短名，
        /// 且中间段是已知类型之一，尾部为 14 位时间戳。逐个精确构造模式，既覆盖全部
        /// 自生成日志、又避免"品牌名含 -Diag"之类的拆分歧义、也绝不误删玩家自放文件。
        /// </summary>
        private static bool IsLogName(string name)
        {
            if (string.IsNullOrEmpty(name)) { return false; }
            string brand = BrandFilePrefix();
            foreach (string prefix in new[] { "MDRegUI", brand }.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                foreach (string kind in LogKinds)
                {
                    string pattern = "^" + Regex.Escape(prefix)
                        + (kind.Length == 0 ? "" : "-" + Regex.Escape(kind))
                        + @"-\d{8}-\d{6}\.md$";
                    if (Regex.IsMatch(name, pattern, RegexOptions.IgnoreCase)) { return true; }
                }
            }
            return false;
        }

        /// <summary>品牌前缀：共用 AppConfig.GetFilePrefix() 单一事实源，与文件名生成端保持一致。</summary>
        private static string BrandFilePrefix()
        {
            return AppConfig.Current.GetFilePrefix();
        }

        /// <summary>枚举可清理的备份批次与日志文件。仅直系子级 + 命名匹配者。</summary>
        public static List<CleanupItem> GetItems(string basePath)
        {
            var result = new List<CleanupItem>();
            AppConfig cfg = AppConfig.Current;

            // 备份批次目录
            try
            {
                string backupRoot = cfg.ResolveBackupRoot(basePath);
                if (Directory.Exists(backupRoot))
                {
                    foreach (string dir in Directory.GetDirectories(backupRoot))
                    {
                        string name = Path.GetFileName(dir);
                        if (!BatchNameRe.IsMatch(name)) { continue; } // 名字不符→不碰
                        try
                        {
                            long size = DirSize(dir);
                            result.Add(new CleanupItem
                            {
                                Name = name, FullPath = dir, Kind = CleanupKind.Backup,
                                SizeBytes = size, LastWrite = Directory.GetLastWriteTime(dir), IsDirectory = true,
                            });
                        }
                        catch (Exception) { } // 单个批次读不到→跳过
                    }
                }
            }
            catch (Exception) { }

            // 日志文件
            try
            {
                string logRoot = cfg.ResolveLogDir(basePath);
                if (Directory.Exists(logRoot))
                {
                    foreach (string file in Directory.GetFiles(logRoot))
                    {
                        string name = Path.GetFileName(file);
                        if (!IsLogName(name)) { continue; } // 名字不符→不碰
                        try
                        {
                            var fi = new FileInfo(file);
                            result.Add(new CleanupItem
                            {
                                Name = name, FullPath = file, Kind = CleanupKind.Log,
                                SizeBytes = fi.Length, LastWrite = fi.LastWriteTime, IsDirectory = false,
                            });
                        }
                        catch (Exception) { }
                    }
                }
            }
            catch (Exception) { }

            // 时间新的在前
            result.Sort((a, b) => b.LastWrite.CompareTo(a.LastWrite));
            return result;
        }

        /// <summary>
        /// 日志自动保留策略（对应 cfg [Backup] LogRetentionRuns）：仅保留最近 retention 份日志，
        /// 其余按从旧到新删除。0=不清理（默认，保持现状）。复用 GetItems 的命名白名单与
        /// Delete 的二次安全校验——只碰直系子级且符合本工具日志命名的文件，绝不误删玩家自放文件。
        /// 返回删除份数；任何异常向上传播由调用方兜底（清理失败不影响主流程）。
        /// </summary>
        public static int ApplyLogRetention(string basePath, int retention)
        {
            if (retention <= 0) { return 0; }
            var logs = GetItems(basePath).Where(x => x.Kind == CleanupKind.Log).ToList(); // 新→旧
            if (logs.Count <= retention) { return 0; }
            List<string> failed;
            return Delete(logs.Skip(retention).ToList(), basePath, out failed);
        }

        /// <summary>删除选中项。返回成功数；失败项名称写入 failed。逐项 try/catch，一项失败不影响其它。</summary>
        public static int Delete(List<CleanupItem> selected, string basePath, out List<string> failed)
        {
            int ok = 0;
            failed = new List<string>();
            foreach (var item in selected)
            {
                try
                {
                    // 删除前再次校验路径仍在允许的目录内且命名合规，防止构造出来的项越权。
                    if (!IsSafeTarget(item, basePath)) { failed.Add(item.Name); continue; }
                    if (item.IsDirectory)
                    {
                        if (Directory.Exists(item.FullPath)) { Directory.Delete(item.FullPath, true); ok++; }
                    }
                    else
                    {
                        if (File.Exists(item.FullPath))
                        {
                            var fi = new FileInfo(item.FullPath);
                            if (fi.IsReadOnly) { fi.IsReadOnly = false; }
                            fi.Delete(); ok++;
                        }
                    }
                }
                catch (Exception) { failed.Add(item.Name); }
            }
            return ok;
        }

        /// <summary>二次安全校验：目标必须是配置目录直系子级，且命名符合规则。</summary>
        private static bool IsSafeTarget(CleanupItem item, string basePath)
        {
            try
            {
                string expectedParent = item.Kind == CleanupKind.Backup
                    ? AppConfig.Current.ResolveBackupRoot(basePath)
                    : AppConfig.Current.ResolveLogDir(basePath);

                string parent = Path.GetDirectoryName(Path.GetFullPath(item.FullPath));
                string expectedName = Path.GetFileName(item.FullPath);
                bool nameOk = item.IsDirectory ? BatchNameRe.IsMatch(expectedName) : IsLogName(expectedName);
                // 父目录必须与目标项所在根一致（比较规范化全路径）
                bool parentOk = string.Equals(parent, Path.GetFullPath(expectedParent), StringComparison.OrdinalIgnoreCase);
                return nameOk && parentOk;
            }
            catch (Exception) { return false; }
        }

        private static long DirSize(string dir)
        {
            long total = 0;
            foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                try { total += new FileInfo(f).Length; } catch (Exception) { }
            }
            return total;
        }
    }
}
