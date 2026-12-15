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

        public static BackupStore StartNew(string basePath)
        {
            string name = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var store = new BackupStore();
            store.BatchName = name;
            store.BatchDir = Path.Combine(basePath, "Backup", name);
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
            manifestLines.Add(string.Join("|",
                "Registry", Escape(taskId), Escape(hive + "::" + keyPath), Escape(valueName),
                kind.ToString(), Escape(originalText), "-", Escape(description)));
            Count++;
        }

        /// <summary>文件快照：复制原文件到批次目录；原文件不存在记录 NOT_PRESENT。必须在修改前调用。</summary>
        public void SnapshotFile(string taskId, string filePath, string description)
        {
            string refName = "-";
            bool exists = File.Exists(filePath);
            if (exists)
            {
                fileIndex++;
                refName = "files\\" + fileIndex.ToString("D4", CultureInfo.InvariantCulture) + "__" + Path.GetFileName(filePath) + ".bak";
                string dest = Path.Combine(BatchDir, refName.Replace('\\', '/'));
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(filePath, dest, true);
            }
            manifestLines.Add(string.Join("|",
                "File", Escape(taskId), Escape(filePath), "-", "-", exists ? "PRESENT" : "NOT_PRESENT", refName, Escape(description)));
            Count++;
        }

        /// <summary>防火墙规则快照：记录规则执行前是否存在（原本存在→还原时跳过；原本不存在→还原时删除）。</summary>
        public void SnapshotFirewallRule(string taskId, string ruleName, bool existedBefore, string description)
        {
            manifestLines.Add(string.Join("|",
                "Firewall", Escape(taskId), Escape(ruleName), "-", "-",
                existedBefore ? "EXISTS" : "NOT_PRESENT", "-", Escape(description)));
            Count++;
        }

        public void SaveManifest()
        {
            File.WriteAllLines(Path.Combine(BatchDir, "manifest.txt"), manifestLines, new UTF8Encoding(false));
        }

        // ------------------------------------------------------------------
        private static RegistryKey OpenKey(string hive, string keyPath, bool writable)
        {
            if (hive == "HKLM32")
            {
                return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32)
                    .OpenSubKey(keyPath, writable);
            }
            if (hive == "HKLM")
            {
                return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default)
                    .OpenSubKey(keyPath, writable);
            }
            return Registry.CurrentUser.OpenSubKey(keyPath, writable);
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
            return s == null ? "" : s.Replace("|", "\\|").Replace("\r", "").Replace("\n", "\\n");
        }
    }
}
