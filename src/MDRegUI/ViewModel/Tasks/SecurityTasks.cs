using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MDRegUI.Config;
using MDRegUI.Localization;

namespace MDRegUI.ViewModel.Tasks
{
    // ====================================================================
    //  感染文件检测（只读诊断）——新增功能，上游不存在
    //
    //  设计依据（全部来自公开资料，逐条可溯源）：
    //  - Win32.Parite/Pinfi 感染特征：入口点指向最后一个节区、节区名以 "."
    //    开头 + 随机字母（如 .mpg / .heb / .spm-），节区数 +1。
    //    来源：TeamT5《Win32.Parite 深度分析與掃描程式》、
    //          Microsoft Malware Protection Center "Virus:Win32/Parite"、
    //          CSDN《遭遇"帕日特"》（三者描述一致）。
    //  - Ramnit 感染特征：追加名为 ".rmnet" 的节区。
    //  - 检测只报告"疑似"，绝不声称"已确认"；不动文件、不做清除——
    //    Parite 修复算法的关键环节（多态解码器解析、OEP 解码密钥运算、
    //    导入表原名存储位置）公开资料不完整，字节级实现只能靠猜，
    //    违反本项目"禁止猜测式修复"硬门槛，故自动清除明确不实现。
    // ====================================================================

    public sealed class InfectedExeCheckTask : TaskBase
    {
        public override string TaskId { get { return "InfectedExeCheck"; } }
        public override string DescriptionKey { get { return "Task_InfectedExeCheck"; } }

        private bool reportedGuidance;

        public override void DoWork(TaskContext ctx)
        {
            var knownGoodHashes = AppConfig.Current.InfectedExeKnownGoodHashes;

            foreach (string rawName in AppConfig.Current.VulnerableAvExes)
            {
                string relative = rawName.Replace('/', Path.DirectorySeparatorChar);
                string path = Path.Combine(ctx.GameDir, relative);
                if (!File.Exists(path))
                {
                    // 文件缺失由 FalsePositive 任务负责硬性报错；此处仅跳过
                    continue;
                }
                this.AnalyzeFile(path, relative, knownGoodHashes);
            }
        }

        private void AnalyzeFile(string path, string displayName, Dictionary<string, string> knownGoodHashes)
        {
            // 1) 已知好哈希白名单：命中即"已验证干净"，跳过启发式
            if (knownGoodHashes.Count > 0)
            {
                string sha256 = ComputeSha256(path);
                string known;
                if (sha256 != null && knownGoodHashes.TryGetValue(Path.GetFileName(path), out known) && known == sha256)
                {
                    this.Info(Strings.F("InfectedExeCheckTask_VerifiedClean", displayName));
                    return;
                }
            }

            try
            {
                var findings = new List<PeInfectionFinding>();
                uint? declaredChecksum;
                uint? actualChecksum;
                if (!PeInspector.Inspect(path, findings, out declaredChecksum, out actualChecksum))
                {
                    this.Warn(Strings.F("InfectedExeCheckTask_NotPe", displayName));
                    return;
                }

                bool suspicious = false;
                foreach (var finding in findings)
                {
                    suspicious = true;
                    if (finding.Kind == PeInfectionFindingKind.PariteStructure)
                    {
                        this.Warn(Strings.F("InfectedExeCheckTask_SuspectedParite", displayName, finding.SectionName));
                    }
                    else if (finding.Kind == PeInfectionFindingKind.KnownVirusSection)
                    {
                        this.Warn(Strings.F("InfectedExeCheckTask_SuspectedSection", displayName, finding.SectionName));
                    }
                }

                if (declaredChecksum.HasValue && actualChecksum.HasValue && declaredChecksum.Value != actualChecksum.Value)
                {
                    // 弱信号：很多老 EXE 校验和从未维护，仅提示不作为感染判定
                    suspicious = true;
                    this.Warn(Strings.F("InfectedExeCheckTask_ChecksumMismatch",
                        displayName,
                        declaredChecksum.Value.ToString("X8", CultureInfo.InvariantCulture),
                        actualChecksum.Value.ToString("X8", CultureInfo.InvariantCulture)));
                }

                if (!suspicious)
                {
                    this.Info(Strings.F("InfectedExeCheckTask_HeuristicClean", displayName));
                }
                else
                {
                    this.ReportGuidanceOnce();
                }
            }
            catch (Exception ex)
            {
                this.Warn(Strings.F("InfectedExeCheckTask_CheckFailed", displayName, ex.Message));
            }
        }

        private void ReportGuidanceOnce()
        {
            if (this.reportedGuidance) { return; }
            this.reportedGuidance = true;
            this.Warn(Strings.T("InfectedExeCheckTask_Guidance"));
        }

        private static string ComputeSha256(string path)
        {
            try
            {
                using (var hash = System.Security.Cryptography.SHA256.Create())
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    return BytesToHex(hash.ComputeHash(file));
                }
            }
            catch (Exception) { return null; }
        }

        private static string BytesToHex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) { sb.Append(b.ToString("x2", CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }

        private void Info(string text) { TaskReporter.Info(this, text); }
        private void Warn(string text) { TaskReporter.Warn(this, text); }
    }

    internal enum PeInfectionFindingKind { PariteStructure, KnownVirusSection }

    internal sealed class PeInfectionFinding
    {
        public PeInfectionFindingKind Kind;
        public string SectionName;
    }

    /// <summary>
    /// 最小 PE32 头解析器（只读、纯静态、全部带边界防护）。
    /// 只提取感染判定所需的字段：节区表、入口点、校验和。
    /// </summary>
    internal static class PeInspector
    {
        /// <summary>常见良性末节名：即使入口点落在此类节区也不视为感染特征。</summary>
        internal static readonly HashSet<string> BenignLastSectionNames = new HashSet<string>(StringComparer.Ordinal)
        {
            ".text", ".itext", ".data", ".rdata", ".idata", ".edata", ".pdata",
            ".bss", ".tls", ".rsrc", ".reloc", ".debug", ".didata", ".gfids", ".giods",
        };

        /// <summary>已知感染节区名黑名单（精确匹配，全部有公开出处）。</summary>
        internal static readonly HashSet<string> KnownVirusSectionNames = new HashSet<string>(StringComparer.Ordinal)
        {
            ".rmnet",   // Win32.Ramnit（追加节区，公开分析一致）
        };

        public static bool Inspect(string path, List<PeInfectionFinding> findings,
            out uint? declaredChecksum, out uint? actualChecksum)
        {
            declaredChecksum = null;
            actualChecksum = null;

            byte[] data = File.ReadAllBytes(path);

            // ---- DOS 头 ----
            if (data.Length < 0x40 || data[0] != 0x4D || data[1] != 0x5A) { return false; } // "MZ"
            int peOffset = BitConverter.ToInt32(data, 0x3C);                                  // e_lfanew
            if (peOffset < 0 || peOffset + 4 + 20 > data.Length) { return false; }
            if (data[peOffset] != 0x50 || data[peOffset + 1] != 0x45
                || data[peOffset + 2] != 0 || data[peOffset + 3] != 0) { return false; }      // "PE\0\0"

            // ---- COFF 头（20 字节）----
            int coff = peOffset + 4;
            ushort numberOfSections = BitConverter.ToUInt16(data, coff + 2);
            ushort sizeOfOptionalHeader = BitConverter.ToUInt16(data, coff + 16);
            int optionalHeader = coff + 20;
            int sectionTable = optionalHeader + sizeOfOptionalHeader;
            if (numberOfSections == 0 || sectionTable + 40 * numberOfSections > data.Length) { return false; }

            // ---- Optional 头 ----
            if (optionalHeader + 2 > data.Length) { return false; }
            ushort magic = BitConverter.ToUInt16(data, optionalHeader);
            if (magic != 0x10B) { return false; } // 仅支持 PE32（RA2/YR 全部为 32 位）

            // PE32 布局：AddressOfEntryPoint 在 Optional 头 +16；CheckSum 在 +64（PE32/PE32+ 同偏移）
            if (optionalHeader + 16 + 4 > data.Length || optionalHeader + 64 + 4 > data.Length) { return false; }
            uint entryPointRva = BitConverter.ToUInt32(data, optionalHeader + 16);
            declaredChecksum = BitConverter.ToUInt32(data, optionalHeader + 64);

            // ---- 节区表 ----
            var sections = new List<PeSection>(numberOfSections);
            for (int i = 0; i < numberOfSections; i++)
            {
                int baseOff = sectionTable + 40 * i;
                string name = Encoding.ASCII.GetString(data, baseOff, 8);
                int nul = name.IndexOf('\0');
                if (nul >= 0) { name = name.Substring(0, nul); }
                sections.Add(new PeSection
                {
                    Name = name,
                    VirtualSize = BitConverter.ToUInt32(data, baseOff + 8),
                    VirtualAddress = BitConverter.ToUInt32(data, baseOff + 12),
                    SizeOfRawData = BitConverter.ToUInt32(data, baseOff + 16),
                });
            }

            // ---- 感染特征判定 ----
            var last = sections[sections.Count - 1];
            long span = Math.Max(last.VirtualSize, last.SizeOfRawData);
            bool epInLastSection = entryPointRva != 0
                && entryPointRva >= last.VirtualAddress
                && entryPointRva < last.VirtualAddress + span;

            // Win32.Parite/Pinfi：EP 落在追加的末节区，节名 "." + 随机字母（如 .mpg/.heb/.spm-）。
            // 排除常见良性末节名，降低误报。
            if (epInLastSection
                && last.SizeOfRawData > 0
                && last.Name.StartsWith(".", StringComparison.Ordinal)
                && last.Name.Length >= 4
                && !BenignLastSectionNames.Contains(last.Name))
            {
                findings.Add(new PeInfectionFinding { Kind = PeInfectionFindingKind.PariteStructure, SectionName = last.Name });
            }

            // 已知病毒节区名黑名单（精确匹配）
            foreach (var section in sections)
            {
                if (KnownVirusSectionNames.Contains(section.Name))
                {
                    findings.Add(new PeInfectionFinding { Kind = PeInfectionFindingKind.KnownVirusSection, SectionName = section.Name });
                }
            }

            // ---- PE 校验和（仅当声明值非零时校验）----
            if (declaredChecksum.Value != 0)
            {
                actualChecksum = ComputePeChecksum(data, optionalHeader + 64);
            }
            return true;
        }

        /// <summary>标准 PE 校验和算法：16 位字累加折叠，校验和字段本身按 0 参与计算，末尾补文件大小。</summary>
        private static uint ComputePeChecksum(byte[] data, int checksumFieldOffset)
        {
            ulong sum = 0;
            int offset = 0;
            // 手工步进：跳过校验和字段时必须精确前移 4 字节，不能与常规 2 字节步进叠加
            while (offset < data.Length)
            {
                if (offset == checksumFieldOffset) { offset += 4; continue; }
                ushort word = (ushort)(offset + 1 < data.Length
                    ? BitConverter.ToUInt16(data, offset)
                    : (ushort)data[offset]); // 奇数长度末字节按高字节补 0
                sum += word;
                sum = (sum & 0xFFFF) + (sum >> 16);
                offset += 2;
            }
            sum = (sum & 0xFFFF) + (sum >> 16);
            sum += (ulong)data.Length;
            return (uint)sum;
        }

        private sealed class PeSection
        {
            public string Name;
            public uint VirtualSize;
            public uint VirtualAddress;
            public uint SizeOfRawData;
        }
    }
}
