using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;
using MDRegUI.Localization;

namespace MDRegUI.Backup
{
    public enum BackupKind { RegistryValue, File, FirewallRule }

    /// <summary>一次运行对应一个备份批次（Backup\yyyyMMdd-HHmmss）。</summary>
    public sealed class BackupStore
    {
        public string BatchDir { get; private set; }
        public string BatchName { get; private set; }
        public int Count { get; private set; }

        private readonly List<string> manifestLines = new List<string>();
        private int fileIndex;
        // 并行任务会同时快照，清单行/计数/文件索引必须互斥，避免丢行与索引冲突
        private readonly object syncRoot = new object();

        public static BackupStore StartNew(string basePath)
        {
            // 同一秒内可能连续启动两次批次（执行完成→立刻还原/再执行），
            // 若固定用秒级时间戳会覆盖既有备份目录；冲突时追加序号。
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string name = stamp;
            string dir = Path.Combine(basePath, "Backup", name);
            int suffix = 2;
            while (Directory.Exists(dir))
            {
                name = stamp + "-" + suffix.ToString(CultureInfo.InvariantCulture);
                dir = Path.Combine(basePath, "Backup", name);
                suffix++;
            }
            var store = new BackupStore();
            store.BatchName = name;
            store.BatchDir = dir;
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
            object original = null;
            bool exists = false;
            RegistryValueKind kind = RegistryValueKind.String;
            try
            {
                using (RegistryKey key = OpenKey(hive, keyPath, writable: false))
                {
                    if (key != null)
                    {
                        original = key.GetValue(valueName, null);
                        if (original != null)
                        {
                            exists = true;
                            kind = key.GetValueKind(valueName);
                        }
                    }
                }
            }
            catch (Exception) { }

            string originalText = exists ? EncodeRegistryValue(original, kind) : "NOT_PRESENT";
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
            string refName = "-";
            bool exists = File.Exists(filePath);
            if (exists)
            {
                // 文件复制与索引分配整体互斥，避免两个任务拿到同一 fileIndex 相互覆盖 .bak
                lock (this.syncRoot)
                {
                    fileIndex++;
                    refName = "files\\" + fileIndex.ToString("D4", CultureInfo.InvariantCulture) + "__" + Path.GetFileName(filePath) + ".bak";
                    string dest = Path.Combine(BatchDir, refName.Replace('\\', '/'));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    File.Copy(filePath, dest, true);
                }
            }
            lock (this.syncRoot)
            {
                manifestLines.Add(string.Join("|",
                    "File", Escape(taskId), Escape(filePath), "-", "-", exists ? "PRESENT" : "NOT_PRESENT", refName, Escape(description)));
                Count++;
            }
        }

        /// <summary>防火墙规则快照：记录规则执行前是否存在（原本存在→还原时跳过；原本不存在→还原时删除）。</summary>
        public void SnapshotFirewallRule(string taskId, string ruleName, bool existedBefore, string description)
        {
            lock (this.syncRoot)
            {
                manifestLines.Add(string.Join("|",
                    "Firewall", Escape(taskId), Escape(ruleName), "-", "-",
                    existedBefore ? "EXISTS" : "NOT_PRESENT", "-", Escape(description)));
                Count++;
            }
        }

        public void SaveManifest()
        {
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
