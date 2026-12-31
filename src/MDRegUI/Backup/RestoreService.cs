using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using MDRegUI.Config;
using MDRegUI.Infrastructure;

namespace MDRegUI.Backup
{
    public sealed class RestoreItem
    {
        public string BatchName;      // 所属批次
        public string BatchDir;
        public BackupKind Kind;       // 类型
        public string TaskId;         // 来源任务
        public string Target;         // 注册表路径 / 文件路径 / 规则名
        public string ValueName;      // 注册表值名
        public string KindText;       // 注册表值类型
        public string Original;       // 原值（NOT_PRESENT 表示原本不存在）
        public string FileRef;        // 文件备份引用
        public string Description;    // 人话描述
        public bool IsIdentical;      // 当前状态与备份一致（无需还原）
        public string CurrentSummary; // 当前值摘要（悬停/第二行展示）
        // 预检结果：File 项的 .bak 备份副本丢失/被清理。此类项事后无法还原，UI 上禁止勾选。
        // 仅对 Original!=NOT_PRESENT 的 File 项有意义；其它类型恒为 false。
        public bool BackupMissing;
    }

    /// <summary>
    /// 可选择还原服务：读取全部批次 → 构建逐项列表 → 勾选还原。
    /// 还原前对注册表值/文件项再次快照到 Backup\&lt;批次&gt;\undo-&lt;时间&gt;\，使其可撤销。
    /// 防火墙规则项不纳入撤销快照：清单只记录规则名与存在性，规则名中的 hash 无法反推
    /// program/direction，故删除后无法从清单重建；如需恢复该规则，重新运行防火墙设置任务即可。
    /// </summary>
    public static class RestoreService
    {
        public static List<string> ListBatches(string basePath)
        {
            string dir = AppConfig.Current.ResolveBackupRoot(basePath);
            if (!Directory.Exists(dir)) { return new List<string>(); }
            // 支持 yyyyMMdd-HHmmss 及同秒冲突时追加的 -N 后缀
            return Directory.GetDirectories(dir)
                .Where(d => System.Text.RegularExpressions.Regex.IsMatch(
                    Path.GetFileName(d), @"^\d{8}-\d{6}(-\d+)?$"))
                .OrderBy(d => d, StringComparer.Ordinal).ToList();
        }

        public static void ApplyRetention(string basePath, int retentionRuns)
        {
            if (retentionRuns <= 0) { return; }
            var batches = ListBatches(basePath);
            int removeCount = batches.Count - retentionRuns;
            for (int i = 0; i < removeCount; i++)
            {
                try { Directory.Delete(batches[i], true); } catch (Exception) { }
            }
        }

        public static List<RestoreItem> LoadItems(string basePath)
        {
            var items = new List<RestoreItem>();
            foreach (string batch in ListBatches(basePath))
            {
                string manifest = Path.Combine(batch, "manifest.txt");
                if (!File.Exists(manifest)) { continue; }
                // 单个批次/单行的损坏或读取失败不得让整个还原对话框打不开——
                // 玩家往往正是系统出问题后才来还原，此时更要尽量显示可用项。
                string[] lines;
                try { lines = File.ReadAllLines(manifest); }
                catch (Exception) { continue; } // 该批次清单读不了，跳过，继续其它批次
                foreach (string line in lines)
                {
                    if (line.Length == 0 || line.StartsWith("#")) { continue; }
                    try
                    {
                        var item = ParseLine(line, Path.GetFileName(batch), batch);
                        if (item == null) { continue; }
                        // 预检：File 项若原值存在但 .bak 副本已丢失，标记出来（UI 禁止还原，避免事后失败）。
                        item.BackupMissing = IsBackupCopyMissing(item);
                        try { item.IsIdentical = CheckIdentical(item); }
                        catch (Exception) { item.IsIdentical = false; } // 状态判定失败→按"可还原"显示，交由用户判断
                        items.Add(item);
                    }
                    catch (Exception) { } // 畸形清单行：跳过，不影响其它项
                }
            }
            return items;
        }

        private static RestoreItem ParseLine(string line, string batchName, string batchDir)
        {
            // 注意：Target 中可能含被转义的 |（\|），先按未转义分隔
            var parts = new List<string>();
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '\\' && i + 1 < line.Length && (line[i + 1] == '|' || line[i + 1] == '\\'))
                {
                    sb.Append(line[i + 1]); i++;
                }
                else if (line[i] == '|')
                {
                    parts.Add(sb.ToString()); sb.Clear();
                }
                else if (line[i] == '\\' && i + 1 < line.Length && line[i + 1] == 'n')
                {
                    sb.Append('\n'); i++;
                }
                else { sb.Append(line[i]); }
            }
            parts.Add(sb.ToString());
            if (parts.Count < 8) { return null; }

            var item = new RestoreItem
            {
                BatchName = batchName,
                BatchDir = batchDir,
                Kind = parts[0] == "Registry" ? BackupKind.RegistryValue
                     : parts[0] == "File" ? BackupKind.File
                     : parts[0] == "DefenderExclusion" ? BackupKind.DefenderExclusion
                     : BackupKind.FirewallRule,
                TaskId = parts[1],
                Target = parts[2],
                ValueName = parts[3],
                KindText = parts[4],
                Original = parts[5],
                FileRef = parts[6],
                Description = parts[7],
            };
            return item;
        }

        /// <summary>
        /// 文件备份副本的唯一路径来源：BatchDir + FileRef（FileRef 用反斜杠分隔，兼容 cfg 里的正斜杠）。
        /// CheckIdentical / Restore / 预检三处共用，避免拼接规则分叉（教训#14）。
        /// </summary>
        private static string GetFileBackupPath(RestoreItem item)
        {
            return Path.Combine(item.BatchDir, item.FileRef.Replace('/', '\\'));
        }

        /// <summary>
        /// 预检：File 项原值存在(PRESENT)但备份副本 .bak 已不存在 → 事后无法还原，需提前标记。
        /// 注册表/防火墙/Defender 项的原值存在清单里（或只记存在性），不依赖独立副本，恒 false。
        /// </summary>
        private static bool IsBackupCopyMissing(RestoreItem item)
        {
            if (item.Kind != BackupKind.File) { return false; }
            if (item.Original == "NOT_PRESENT") { return false; } // 原本不存在→还原=删除文件，不需要 .bak
            try { return !File.Exists(GetFileBackupPath(item)); }
            catch (Exception) { return true; } // 路径异常→按缺失处理，禁止还原
        }

        /// <summary>判定当前状态是否与备份一致（一致的项置灰"无需还原"）。</summary>
        private static bool CheckIdentical(RestoreItem item)
        {
            try
            {
                if (item.Kind == BackupKind.RegistryValue)
                {
                    // 快照时读取失败的值没有可信原值可还原。视为"无需还原"置灰，
                    // 让用户在界面上既看不到误删风险、也无法勾选它执行危险操作。
                    if (item.Original == "READ_ERROR") { return true; }
                    string target = item.Target ?? "";
                    int sep = target.IndexOf("::", StringComparison.Ordinal);
                    if (sep <= 0) { return false; }
                    string hive = target.Substring(0, sep);
                    string keyPath = target.Substring(sep + 2);
                    using (RegistryKey key = OpenReadOnly(hive, keyPath))
                    {
                        // 与备份侧一致：ExpandString 不展开，避免把 %SystemRoot% 的展开值误判为不一致
                        object current = key == null ? null : key.GetValue(item.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        if (item.Original == "NOT_PRESENT") { return current == null; }
                        if (current == null) { return false; }
                        return Encode(current) == DecodeMultiline(item.Original);
                    }
                }
                if (item.Kind == BackupKind.File)
                {
                    bool exists = File.Exists(item.Target);
                    if (item.Original == "NOT_PRESENT") { return !exists; }
                    if (!exists) { return false; }
                    string bakPath = ResolveBackupFile(item);
                    return bakPath != null && FilesEqual(item.Target, bakPath);
                }
                if (item.Kind == BackupKind.FirewallRule)
                {
                    // 与备份时状态一致 = 当前存在性与 Original 记录一致
                    bool existsNow = FirewallRuleExists(item.Target);
                    return item.Original == "EXISTS" ? existsNow : !existsNow;
                }
                if (item.Kind == BackupKind.DefenderExclusion)
                {
                    // 与备份时状态一致 = 当前排除状态与 Original 记录一致。
                    // 查询失败（Defender 禁用 / cmdlet 缺失）时不能判为"一致"，否则该项被取消勾选，
                    // 真正该移除的排除项会残留。返回 false 使其保持可勾选，由用户决定。
                    bool excludedNow; string queryError;
                    if (!DefenderExclusions.QueryExcluded(item.Target, out excludedNow, out queryError)) { return false; }
                    return item.Original == "EXISTS" ? excludedNow : !excludedNow;
                }
            }
            catch (Exception) { }
            return false;
        }

        /// <summary>执行还原：先快照当前状态（可撤销），再逐项回写。failedItems 返回未能还原的项描述。
        /// 按清单逆序执行（撤销栈语义）：同一文件被并行任务依次快照时，只有逆序才能精确回退到最初状态。</summary>
        public static int Restore(List<RestoreItem> selected, string basePath, out List<string> failedItems)
        {
            // 还原前的撤销快照
            var undoStore = BackupStore.StartNew(basePath);
            int restored = 0;
            failedItems = new List<string>();

            for (int index = selected.Count - 1; index >= 0; index--)
            {
                var item = selected[index];
                bool succeeded = false;
                try
                {
                    if (item.Kind == BackupKind.RegistryValue)
                    {
                        // 双保险：即便该项被外部强制传入，也绝不对无可信原值的快照执行删除/回写。
                        if (item.Original == "READ_ERROR") { continue; }
                        string target = item.Target ?? "";
                        int sep = target.IndexOf("::", StringComparison.Ordinal);
                        if (sep <= 0) { continue; }
                        string hive = target.Substring(0, sep);
                        string keyPath = target.Substring(sep + 2);
                        undoStore.SnapshotRegistryValue("Restore", hive, keyPath, item.ValueName, item.Description);

                        using (RegistryKey key = OpenWritable(hive, keyPath))
                        {
                            if (key == null) { failedItems.Add(item.Description + " · " + item.Target); continue; }
                            if (item.Original == "NOT_PRESENT")
                            {
                                key.DeleteValue(item.ValueName, false);
                            }
                            else
                            {
                                SetRegistryValue(key, item.ValueName, DecodeMultiline(item.Original), item.KindText);
                            }
                        }
                        succeeded = true;
                    }
                    else if (item.Kind == BackupKind.File)
                    {
                        string bakPath = ResolveBackupFile(item);
                        if (bakPath == null || !File.Exists(bakPath)) { continue; }

                        undoStore.SnapshotFile("Restore", item.Target, item.Description);
                        if (item.Original == "NOT_PRESENT")
                        {
                            if (File.Exists(item.Target)) { File.Delete(item.Target); }
                            succeeded = true;
                        }
                        else
                        {
                            // 双保险：即使 UI 预检遗漏，副本缺失时也绝不报"已还原"。
                            if (item.BackupMissing) { failedItems.Add(item.Description + " · " + item.Target); continue; }
                            var info = new FileInfo(item.Target);
                            if (info.Exists && info.IsReadOnly) { info.IsReadOnly = false; }
                            File.Copy(bakPath, item.Target, true);
                            succeeded = true;
                        }
                    }
                    else if (item.Kind == BackupKind.FirewallRule)
                    {
                        if (item.Original == "EXISTS")
                        {
                            // 执行前已存在玩家自己的规则，不动
                            continue;
                        }
                        if (!IsSafeNetshRuleName(item.Target)) { continue; }
                        // 原本不存在 → 还原=删除工具加的规则。
                        // 防火墙规则不做撤销快照：清单无 program/direction，无法据此重建规则，
                        // 强行记录 EXISTS 只会让撤销批次里出现一条无法生效的死记录。
                        // 恢复方式：重新运行防火墙设置任务。仅删除成功才计入"已还原"。
                        int exitCode;
                        string so, se;
                        ConsoleCommandManager.RunConsoleCommand("cmd.exe",
                            "/c \"chcp 65001 > NUL && netsh advfirewall firewall delete rule name=\\\"" + item.Target + "\\\"\"",
                            out exitCode, out so, out se);
                        succeeded = exitCode == 0;
                        if (!succeeded) { failedItems.Add(item.Description + " · " + item.Target); }
                    }
                    else if (item.Kind == BackupKind.DefenderExclusion)
                    {
                        if (item.Original == "EXISTS")
                        {
                            // 执行前该目录已在玩家自己的排除列表里，不动
                            continue;
                        }
                        // 原本不存在 → 还原=移除工具添加的排除项。
                        // 不做撤销快照：清单只有路径与存在性，移除后若要恢复，重新运行该任务即可。
                        string removeError;
                        succeeded = DefenderExclusions.Remove(item.Target, out removeError);
                        if (!succeeded) { failedItems.Add(item.Description + " · " + item.Target); }
                    }
                }
                catch (Exception)
                {
                    // 单项失败不中断整批
                    failedItems.Add(item.Description + " · " + item.Target);
                }
                if (succeeded) { restored++; }
            }

            try { undoStore.SaveManifest(); }
            catch (Exception) { }
            return restored;
        }

        /// <summary>解析备份文件路径并拒绝目录穿越（manifest 可能被手工编辑）。</summary>
        private static string ResolveBackupFile(RestoreItem item)
        {
            if (string.IsNullOrEmpty(item.FileRef) || item.FileRef == "-") { return null; }
            string relative = item.FileRef.Replace('/', '\\');
            if (relative.Contains("..") || Path.IsPathRooted(relative)) { return null; }
            return Path.Combine(item.BatchDir, relative);
        }

        /// <summary>阻止来自 manifest 的特殊字符注入 cmd.exe / netsh 命令行。</summary>
        private static bool IsSafeNetshRuleName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) { return false; }
            foreach (char c in name)
            {
                if (c == '"' || c == '%' || c == '&' || c == '|' || c == '<' || c == '>' || c == '^') { return false; }
            }
            return true;
        }

        // ------------------------------------------------------------------
        private static RegistryKey OpenReadOnly(string hive, string keyPath) { return OpenKey(hive, keyPath, false); }
        private static RegistryKey OpenWritable(string hive, string keyPath) { return OpenKey(hive, keyPath, true); }

        private static RegistryKey OpenKey(string hive, string keyPath, bool writable)
        {
            // 关键修复：尊重 writable 语义。
            // - 只读（CheckIdentical 一致性判定）必须用 OpenSubKey，键不存在时返回 null，
            //   绝不创建——否则光是打开还原界面就会凭空新建注册表项，污染系统。
            // - 可写（Restore 回写原值）用 CreateSubKey，以便键被删后仍能重建还原。
            if (hive == "HKCU")
            {
                return writable ? Registry.CurrentUser.CreateSubKey(keyPath) : Registry.CurrentUser.OpenSubKey(keyPath, false);
            }

            // HKLM/HKLM32：OpenBaseKey 返回的 baseKey 必须释放，否则还原对话框
            // 每检测一个注册表项就泄漏一个根键句柄（还原列表可能含几十项）。
            // OpenSubKey/CreateSubKey 返回的子键持有独立安全句柄，baseKey 释放不影响其使用。
            // （Registry.CurrentUser 是静态单例不可释放，已提前走 HKCU 分支。）
            RegistryView view = hive == "HKLM32" ? RegistryView.Registry32 : RegistryView.Default;
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            {
                return writable ? baseKey.CreateSubKey(keyPath) : baseKey.OpenSubKey(keyPath, false);
            }
        }

        private static void SetRegistryValue(RegistryKey key, string name, string text, string kindText)
        {
            switch (kindText)
            {
                case "DWord":
                    key.SetValue(name, int.Parse(text, CultureInfo.InvariantCulture), RegistryValueKind.DWord);
                    break;
                case "QWord":
                    key.SetValue(name, long.Parse(text, CultureInfo.InvariantCulture), RegistryValueKind.QWord);
                    break;
                case "MultiString":
                    key.SetValue(name, text.Split('\n'), RegistryValueKind.MultiString);
                    break;
                case "Binary":
                    key.SetValue(name, Convert.FromBase64String(text), RegistryValueKind.Binary);
                    break;
                case "ExpandString":
                    // REG_EXPAND_SZ 必须按原类型还原，否则 %SystemRoot% 等环境变量不再展开。
                    key.SetValue(name, text, RegistryValueKind.ExpandString);
                    break;
                default:
                    key.SetValue(name, text, RegistryValueKind.String);
                    break;
            }
        }

        private static string Encode(object value)
        {
            if (value is int || value is long) { return Convert.ToInt64(value).ToString(CultureInfo.InvariantCulture); }
            if (value is string[]) { return string.Join("\n", (string[])value); }
            if (value is byte[]) { return Convert.ToBase64String((byte[])value); }
            return value == null ? "" : value.ToString();
        }

        private static string DecodeMultiline(string s) { return s; }

        private static bool FirewallRuleExists(string ruleName)
        {
            if (!IsSafeNetshRuleName(ruleName)) { return false; }
            int exitCode; string stdOut, stdErr;
            ConsoleCommandManager.RunConsoleCommand("cmd.exe",
                "/c \"chcp 65001 > NUL && netsh advfirewall firewall show rule name=\\\"" + ruleName + "\\\"\"",
                out exitCode, out stdOut, out stdErr);
            // 与系统区域设置无关的判定（详见 RegistryTasks.RuleExists 同源注释）：
            // 匹配时输出含表格虚线分隔行；无匹配仅输出本地化提示文本。
            // 弃用「回显规则名」判定：玩家自建规则名可能含非 ASCII 字符，
            // chcp 65001 下回显可能转码损坏导致误判"不存在"而重复添加规则。
            return exitCode == 0 && stdOut != null && stdOut.IndexOf("---", StringComparison.Ordinal) >= 0;
        }

        private static bool FilesEqual(string a, string b)
        {
            if (!File.Exists(a) || !File.Exists(b)) { return false; }
            var fa = new FileInfo(a);
            var fb = new FileInfo(b);
            if (fa.Length != fb.Length) { return false; }
            using (var sa = fa.OpenRead())
            using (var sb = fb.OpenRead())
            {
                const int bufSize = 8192;
                var bufA = new byte[bufSize];
                var bufB = new byte[bufSize];
                while (true)
                {
                    int nA = sa.Read(bufA, 0, bufSize);
                    int nB = sb.Read(bufB, 0, bufSize);
                    if (nA != nB) { return false; }
                    if (nA == 0) { return true; }
                    for (int i = 0; i < nA; i++)
                    {
                        if (bufA[i] != bufB[i]) { return false; }
                    }
                }
            }
        }
    }
}
