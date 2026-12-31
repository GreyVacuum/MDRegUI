using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;
using MDRegUI.Config;
using MDRegUI.Infrastructure;
using MDRegUI.Localization;

namespace MDRegUI.Backup
{
    public enum BackupKind { RegistryValue, File, FirewallRule, DefenderExclusion }

    /// <summary>一次运行对应一个备份批次（Backup\yyyyMMdd-HHmmss）。</summary>
    public sealed class BackupStore
    {
        public string BatchDir { get; private set; }
        public string BatchName { get; private set; }
        public int Count { get; private set; }
        /// <summary>false=玩家关闭了自动备份：所有快照 no-op、不建批次目录、不落盘清单。
        /// 撤销快照（Restore）始终以 enabled=true 创建，不受玩家开关影响。</summary>
        public bool Enabled { get; private set; }

        private readonly List<string> manifestLines = new List<string>();
        private int fileIndex;
        // 并行任务会同时快照，清单行/计数/文件索引必须互斥，避免丢行与索引冲突
        private readonly object syncRoot = new object();

        public static BackupStore StartNew(string basePath, bool enabled = true)
        {
            // 同一秒内可能连续启动两次批次（执行完成→立刻还原/再执行），
            // 若固定用秒级时间戳会覆盖既有备份目录；冲突时追加序号。
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string name = stamp;
            string root = AppConfig.Current.ResolveBackupRoot(basePath);
            string dir = Path.Combine(root, name);
            int suffix = 2;
            while (Directory.Exists(dir))
            {
                name = stamp + "-" + suffix.ToString(CultureInfo.InvariantCulture);
                dir = Path.Combine(root, name);
                suffix++;
            }
            var store = new BackupStore();
            store.Enabled = enabled;
            store.BatchName = name;
            store.BatchDir = dir;
            // 关闭自动备份时不创建目录、不写清单头，避免留下空批次被还原/清理枚举到。
            if (!enabled) { return store; }
            Directory.CreateDirectory(store.BatchDir);
            store.manifestLines.Add("# MDRegUI backup batch " + name);
            store.manifestLines.Add("# Format: Type|TaskId|Target|ValueName|Kind|Original|FileRef|Description");
            return store;
        }

        /// <summary>
        /// 注册表值快照：记录改动前的原值与类型；原本不存在记录 NOT_PRESENT。
        /// hive: HKLM32 | HKCU。必须在写入前调用。
        /// </summary>
        public void SnapshotRegistryValue(string taskId, string hive, string keyPath, string valueName, string description)
        {
            if (!this.Enabled) { return; }
            object original = null;
            bool exists = false;
            bool readError = false;
            RegistryValueKind kind = RegistryValueKind.String;
            try
            {
                using (RegistryKey key = OpenKey(hive, keyPath, writable: false))
                {
                    if (key != null)
                    {
                        // REG_EXPAND_SZ 必须保留未展开的字面量（如 %SystemRoot%\...），
                        // 否则快照时已被展开为绝对路径，还原时的 ExpandString 类型就失去意义。
                        original = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        if (original != null)
                        {
                            exists = true;
                            kind = key.GetValueKind(valueName);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 关键：读取失败（权限不足 / 类型异常 / 键被锁）绝不能当成"原本不存在"。
                // 否则还原时会 DeleteValue 误删玩家原有值，且撤销快照同样读不到，无法回滚。
                // 记为 READ_ERROR，还原侧跳过删除并给出告警。
                readError = true;
            }

            // 仅"成功读取且值确实为空"才可判定 NOT_PRESENT。
            string originalText = readError ? "READ_ERROR" : (exists ? EncodeRegistryValue(original, kind) : "NOT_PRESENT");
            lock (this.syncRoot)
            {
                manifestLines.Add(string.Join("|",
                    "Registry", Escape(taskId), Escape(hive + "::" + keyPath), Escape(valueName),
                    kind.ToString(), Escape(originalText), "-", Escape(description)));
                Count++;
            }
        }

        /// <summary>文件快照：复制原文件到批次目录；原文件不存在记录 NOT_PRESENT。必须在修改前调用。</summary>
        public void SnapshotFile(string taskId, string filePath, string description)
        {
            if (!this.Enabled) { return; }
            string refName = "-";
            bool exists = false;
            // 与写入方共用同一把文件锁：多个并行任务会修改同一个 RA2MD.ini / cnc-ddraw.ini，
            // 若快照在锁外 File.Copy，可能正好复制到另一任务 WriteAllText 截断后的空/半截内容，
            // 使备份本身损坏、还原不干净。先按文件名取共享锁，锁内再做存在性判断与复制。
            object fileLock = Locks.GetSharedFileLock(filePath);
            if (fileLock != null)
            {
                lock (fileLock) { exists = CopyIntoBatch(filePath, out refName); }
            }
            else
            {
                exists = CopyIntoBatch(filePath, out refName);
            }
            lock (this.syncRoot)
            {
                manifestLines.Add(string.Join("|",
                    "File", Escape(taskId), Escape(filePath), "-", "-", exists ? "PRESENT" : "NOT_PRESENT", refName, Escape(description)));
                Count++;
            }
        }

        /// <summary>在调用方已持有文件共享锁的前提下，把原文件复制进批次目录。返回原文件是否存在。</summary>
        private bool CopyIntoBatch(string filePath, out string refName)
        {
            refName = "-";
            if (!File.Exists(filePath)) { return false; }
            // 文件复制与索引分配整体互斥，避免两个任务拿到同一 fileIndex 相互覆盖 .bak
            lock (this.syncRoot)
            {
                fileIndex++;
                refName = "files\\" + fileIndex.ToString("D4", CultureInfo.InvariantCulture) + "__" + Path.GetFileName(filePath) + ".bak";
                string dest = Path.Combine(BatchDir, refName.Replace('\\', '/'));
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(filePath, dest, true);
            }
            return true;
        }

        /// <summary>防火墙规则快照：记录规则执行前是否存在（原本存在→还原时跳过；原本不存在→还原时删除）。</summary>
        public void SnapshotFirewallRule(string taskId, string ruleName, bool existedBefore, string description)
        {
            if (!this.Enabled) { return; }
            lock (this.syncRoot)
            {
                manifestLines.Add(string.Join("|",
                    "Firewall", Escape(taskId), Escape(ruleName), "-", "-",
                    existedBefore ? "EXISTS" : "NOT_PRESENT", "-", Escape(description)));
                Count++;
            }
        }

        /// <summary>
        /// Defender 排除项快照：记录添加前该目录是否已在排除列表（原本存在→还原时跳过；原本不存在→还原时移除）。
        /// 与防火墙规则同构：清单只记录目标路径与存在性；移除用 Remove-MpPreference，不写死注册表，
        /// 以兼容 Defender 篡改防护与未来的存储变化。
        /// </summary>
        public void SnapshotDefenderExclusion(string taskId, string path, bool existedBefore, string description)
        {
            if (!this.Enabled) { return; }
            lock (this.syncRoot)
            {
                manifestLines.Add(string.Join("|",
                    "DefenderExclusion", Escape(taskId), Escape(path), "-", "-",
                    existedBefore ? "EXISTS" : "NOT_PRESENT", "-", Escape(description)));
                Count++;
            }
        }

        public void SaveManifest()
        {
            if (!this.Enabled) { return; }
            string[] snapshot;
            lock (this.syncRoot) { snapshot = manifestLines.ToArray(); }
            File.WriteAllLines(Path.Combine(BatchDir, "manifest.txt"), snapshot, new UTF8Encoding(false));
        }

        // ------------------------------------------------------------------
        private static RegistryKey OpenKey(string hive, string keyPath, bool writable)
        {
            if (hive == "HKCU")
            {
                return Registry.CurrentUser.OpenSubKey(keyPath, writable);
            }

            // HKLM/HKLM32：baseKey 必须释放（子键持独立句柄，不受影响），
            // 否则并行任务每快照一个 HKLM 值就泄漏一个根键句柄。
            // （Registry.CurrentUser 是静态单例，不可释放；子键是独立句柄，父键释放后仍有效。）
            RegistryView view = hive == "HKLM32" ? RegistryView.Registry32 : RegistryView.Default;
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            {
                return baseKey.OpenSubKey(keyPath, writable);
            }
        }

        private static string EncodeRegistryValue(object value, RegistryValueKind kind)
        {
            switch (kind)
            {
                case RegistryValueKind.DWord:
                case RegistryValueKind.QWord:
                    return Convert.ToString(Convert.ToInt64(value), CultureInfo.InvariantCulture);
                case RegistryValueKind.MultiString:
                    return string.Join("\n", (string[])value);
                case RegistryValueKind.Binary:
                    return Convert.ToBase64String((byte[])value);
                default:
                    return value == null ? "" : value.ToString();
            }
        }

        private static string Escape(string s)
        {
            if (s == null) { return ""; }
            // 必须先转义反斜杠本身，再转义分隔符与换行，否则：
            //  - 路径中的 \n（如 C:\Games\name）会被 ParseLine 误判为换行；
            //  - UNC 路径 \\server 会被折叠成 \server。
            // 与 RestoreService.ParseLine 的 \\→\ / \|→| / \n→换行 规则严格配对。
            return s.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\r", "").Replace("\n", "\\n");
        }
    }
}
