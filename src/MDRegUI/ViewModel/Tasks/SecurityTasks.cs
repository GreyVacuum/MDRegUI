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
    //  感染文件检测（只读）与 Parite 感染清除（修改类）——新增功能，上游不存在
    //
    //  全部技术依据（逐条可溯源，零猜测）：
    //  - Win32.Parite/Pinfi 感染特征：入口点指向最后一个节区、节区名以 "."
    //    开头 + 随机字母（如 .mpg / .heb / .spm-），节区数 +1。
    //    来源：TeamT5《Win32.Parite 深度分析與掃描程式》、
    //          Microsoft MMPC《Virus:Win32/Parite》、CSDN《遭遇"帕日特"》。
    //  - Ramnit 感染特征：追加名为 ".rmnet" 的节区（公开分析一致）。
    //  - 导入表劫持特征：kernel32 导入表前两个 Thunk 被替换为
    //    LoadLibraryA / GetProcAddress 且其 RVA 指向病毒节区。
    //    来源：360百科《Virus.Win32.Parite.A》词条、52pojie 解码后配置结构 dump。
    //  - 清除算法：BitDefender 官方 Parite Removal Tool 反汇编逐条核对
    //    （antiparite-en UPX 卸壳后：检测例程 0x403D8E / 修复例程 0x403F82），
    //    并与 TeamT5 博客配置 dump（call=0x00419020 区域）、52pojie 公开描述三方交叉印证：
    //      key    = 入口点起首条 imm32 指令（0x68 或 (b&0xB0)==0xB0）的操作数
    //      call   = 病毒节起始 [0x0A,0x60) 内 0x75 xx（xx>0xD0 回跳 jne）之后的
    //               0x90 填充尽头，滑动 XOR key 解密（≤2 字节回退）解出 0xE8 处
    //      oep    = *(call+0x0C) ^ key
    //      off1   = *(call+0x2C) ^ key       // 被劫持数组 #1 的文件偏移
    //      v1/v2  = *(call+0x30/0x34) ^ key  // 数组 #1 前两项原值（IMAGE_IMPORT_BY_NAME 结构 RVA）
    //      off2   = *(call+0x38) ^ key       // 数组 #2 文件偏移（0 = 无）
    //      v3/v4  = *(call+0x3C/0x40) ^ key
    //      原值逐字写回（无 ±2 调整）；EP=oep；清零末节头；NumberOfSections--；
    //      SizeOfImage 回退到病毒节 VA；病毒节物理居末时截断还原
    //    已知局限：变种 C（官方 hash 0x6D9C9C20，OEP 经 v1/v3 交错密钥二次加密）
    //    在配置一致性闸门处拒绝，不盲修；与 52pojie ResidentKiller 附件完整源码
    //    （需论坛登录，未获取）的语义差异已在审查文档披露。
    //  - 安全闸门：任何一步校验不过即拒绝动手（文件原样不动），且修改全部在
    //    内存缓冲完成、回读验证通过后才写盘；写盘前强制 BackupStore 快照可还原。
    //  ====================================================================

    public sealed class InfectedExeCheckTask : TaskBase
    {
        public override string TaskId { get { return "InfectedExeCheck"; } }
        public override string DescriptionKey { get { return "Task_InfectedExeCheck"; } }

        public override void DoWork(TaskContext ctx)
        {
            var knownGoodHashes = AppConfig.Current.InfectedExeKnownGoodHashes;
            foreach (var target in ScanTargets.Enumerate(ctx))
            {
                this.AnalyzeFile(target.Value, target.Key, knownGoodHashes);
            }
        }

        private void AnalyzeFile(string path, string displayName, Dictionary<string, string> knownGoodHashes)
        {
            // 1) 已知好哈希白名单：命中即"已验证干净"
            if (knownGoodHashes.Count > 0)
            {
                string sha256 = FileHash.ComputeSha256(path);
                string known;
                if (sha256 != null && knownGoodHashes.TryGetValue(Path.GetFileName(path), out known) && known == sha256)
                {
                    this.Info(Strings.F("InfectedExeCheckTask_VerifiedClean", displayName));
                    return;
                }
            }

            try
            {
                PeInfo pe = PeInspector.Parse(File.ReadAllBytes(path));
                if (pe == null)
                {
                    this.Warn(Strings.F("InfectedExeCheckTask_NotPe", displayName));
                    return;
                }

                var findings = PeInspector.FindInfections(pe);
                bool suspicious = false;
                foreach (PeInfectionFinding finding in findings)
                {
                    suspicious = true;
                    if (finding.Kind == PeInfectionFindingKind.PariteStructure)
                    {
                        this.Warn(Strings.F("InfectedExeCheckTask_SuspectedParite", displayName, finding.SectionName));
                    }
                    else if (finding.Kind == PeInfectionFindingKind.PariteIatHijack)
                    {
                        this.Warn(Strings.F("InfectedExeCheckTask_IatHijack", displayName, finding.SectionName));
                    }
                    else if (finding.Kind == PeInfectionFindingKind.KnownVirusSection)
                    {
                        this.Warn(Strings.F("InfectedExeCheckTask_SuspectedSection", displayName, finding.SectionName));
                    }
                }

                if (pe.DeclaredChecksum != 0)
                {
                    uint actual = PeInspector.ComputePeChecksum(pe.Data, pe.ChecksumFieldOffset);
                    if (actual != pe.DeclaredChecksum)
                    {
                        // 弱信号：很多老 EXE 校验和从未维护，仅提示不作为感染判定
                        suspicious = true;
                        this.Warn(Strings.F("InfectedExeCheckTask_ChecksumMismatch",
                            displayName,
                            pe.DeclaredChecksum.ToString("X8", CultureInfo.InvariantCulture),
                            actual.ToString("X8", CultureInfo.InvariantCulture)));
                    }
                }

                if (!suspicious)
                {
                    this.Info(Strings.F("InfectedExeCheckTask_HeuristicClean", displayName));
                }
                else
                {
                    this.Warn(Strings.T("InfectedExeCheckTask_Guidance"));
                }
            }
            catch (Exception ex)
            {
                this.Warn(Strings.F("InfectedExeCheckTask_CheckFailed", displayName, ex.Message));
            }
        }

        private void Info(string text) { TaskReporter.Info(this, text); }
        private void Warn(string text) { TaskReporter.Warn(this, text); }
    }

    /// <summary>Parite 感染清除（修改类，cfg 默认关闭）。只处理结构完全匹配已知可修复变体的文件。</summary>
    public sealed class DisinfectPariteTask : TaskBase
    {
        public override string TaskId { get { return "DisinfectParite"; } }
        public override string DescriptionKey { get { return "Task_DisinfectParite"; } }

        public override void DoWork(TaskContext ctx)
        {
            foreach (var target in ScanTargets.Enumerate(ctx))
            {
                this.ProcessFile(ctx, target.Value, target.Key);
            }
        }

        private void ProcessFile(TaskContext ctx, string path, string displayName)
        {
            // 已知好哈希 → 已验证干净，跳过
            var knownGoodHashes = AppConfig.Current.InfectedExeKnownGoodHashes;
            if (knownGoodHashes.Count > 0)
            {
                string sha256 = FileHash.ComputeSha256(path);
                string known;
                if (sha256 != null && knownGoodHashes.TryGetValue(Path.GetFileName(path), out known) && known == sha256)
                {
                    this.Info(Strings.F("InfectedExeCheckTask_VerifiedClean", displayName));
                    return;
                }
            }

            PeInfo pe;
            try
            {
                pe = PeInspector.Parse(File.ReadAllBytes(path));
            }
            catch (Exception ex)
            {
                this.Warn(Strings.F("InfectedExeCheckTask_CheckFailed", displayName, ex.Message));
                return;
            }
            if (pe == null)
            {
                this.Warn(Strings.F("InfectedExeCheckTask_NotPe", displayName));
                return;
            }

            var findings = PeInspector.FindInfections(pe);
            bool parite = findings.Any(f => f.Kind == PeInfectionFindingKind.PariteStructure
                                         || f.Kind == PeInfectionFindingKind.PariteIatHijack);
            if (!parite)
            {
                this.Info(Strings.F("DisinfectPariteTask_NotInfected", displayName));
                return;
            }

            DisinfectResult result = PariteDisinfector.Repair(pe);
            if (!result.Success)
            {
                // 任何闸门不过 → 拒绝动手，文件原样不动
                this.Warn(Strings.F("DisinfectPariteTask_NotReparable", displayName, result.FailureReason));
                this.Warn(Strings.T("InfectedExeCheckTask_Guidance"));
                return;
            }

            // 修改类：先快照（可还原），后写盘。写盘内容已在内存中回读验证。
            ctx.Backup.SnapshotFile(this.TaskId, path, Strings.T("Backup_Desc_GameFile"));
            File.WriteAllBytes(path, result.Data);

            this.Warn(Strings.F("DisinfectPariteTask_Fixed",
                displayName,
                result.OepRva.ToString("X", CultureInfo.InvariantCulture),
                result.RestoredImport1,
                result.RestoredImport2,
                result.RemovedSectionName,
                result.SizeRestored ? " " + Strings.T("DisinfectPariteTask_SizeRestored") : ""));
            this.Warn(Strings.T("InfectedExeCheckTask_Guidance"));
        }

        private void Info(string text) { TaskReporter.Info(this, text); }
        private void Warn(string text) { TaskReporter.Warn(this, text); }
    }

    /// <summary>感染检测/清除共用的扫描目标：cfg VulnerableAvExes + 游戏主程序/启动器，按完整路径去重。</summary>
    internal static class ScanTargets
    {
        public static List<KeyValuePair<string, string>> Enumerate(TaskContext ctx)
        {
            // Key = 相对显示名；Value = 完整路径
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var targets = new List<KeyValuePair<string, string>>();
            var candidates = new List<string>(AppConfig.Current.VulnerableAvExes);
            candidates.Add(AppConfig.Current.GameExeName);
            candidates.Add(AppConfig.Current.SecondaryGameExeName);
            candidates.Add(AppConfig.Current.LauncherExeName);

            foreach (string raw in candidates)
            {
                string relative = raw.Replace('/', Path.DirectorySeparatorChar);
                string full = Path.Combine(ctx.GameDir, relative);
                if (!File.Exists(full) || !seen.Add(full)) { continue; }
                targets.Add(new KeyValuePair<string, string>(relative, full));
            }
            return targets;
        }
    }

    internal static class FileHash
    {
        public static string ComputeSha256(string path)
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
    }

    internal enum PeInfectionFindingKind { PariteStructure, PariteIatHijack, KnownVirusSection }

    internal sealed class PeInfectionFinding
    {
        public PeInfectionFindingKind Kind;
        public string SectionName;
    }

    internal sealed class PeSection
    {
        public string Name;
        public uint VirtualSize;
        public uint VirtualAddress;
        public uint SizeOfRawData;
        public uint PointerToRawData;
        public uint Characteristics;

        public long Span { get { return Math.Max(this.VirtualSize, this.SizeOfRawData); } }
    }

    /// <summary>
    /// 最小 PE32 头解析结果（只读、纯静态、全部带边界防护）。
    /// </summary>
    internal sealed class PeInfo
    {
        public byte[] Data;
        public ushort NumberOfSections;
        public uint EntryPointRva;
        public uint ImageBase;
        public uint DeclaredChecksum;
        public uint SizeOfImage;
        public int ChecksumFieldOffset;
        public int CoffHeaderOffset;
        public int OptionalHeaderOffset;
        public int SectionTableOffset;
        public uint ImportDirectoryRva;
        public List<PeSection> Sections;
        public PeSection LastSection;

        /// <summary>RVA → 文件内 raw offset；RVA 落在节区的纯虚拟区域或越界时返回 -1。</summary>
        public int RvaToRaw(uint rva)
        {
            foreach (PeSection s in this.Sections)
            {
                if (rva >= s.VirtualAddress && rva < s.VirtualAddress + (uint)s.Span)
                {
                    long delta = rva - s.VirtualAddress;
                    if (delta >= s.SizeOfRawData) { return -1; } // 纯虚拟区（如 BSS）
                    long raw = s.PointerToRawData + delta;
                    if (raw < 0 || raw + 1 > this.Data.Length) { return -1; }
                    return (int)raw;
                }
            }
            return -1;
        }

        public PeSection SectionContainingRva(uint rva)
        {
            foreach (PeSection s in this.Sections)
            {
                if (rva >= s.VirtualAddress && rva < s.VirtualAddress + (uint)s.Span) { return s; }
            }
            return null;
        }
    }

    /// <summary>PE 解析与感染特征判定。</summary>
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

        public static PeInfo Parse(byte[] data)
        {
            // ---- DOS 头 ----
            if (data.Length < 0x40 || data[0] != 0x4D || data[1] != 0x5A) { return null; } // "MZ"
            int peOffset = BitConverter.ToInt32(data, 0x3C);                                  // e_lfanew
            if (peOffset < 0 || peOffset + 4 + 20 > data.Length) { return null; }
            if (data[peOffset] != 0x50 || data[peOffset + 1] != 0x45
                || data[peOffset + 2] != 0 || data[peOffset + 3] != 0) { return null; }      // "PE\0\0"

            // ---- COFF 头（20 字节）----
            int coff = peOffset + 4;
            ushort numberOfSections = BitConverter.ToUInt16(data, coff + 2);
            ushort sizeOfOptionalHeader = BitConverter.ToUInt16(data, coff + 16);
            int optionalHeader = coff + 20;
            int sectionTable = optionalHeader + sizeOfOptionalHeader;
            if (numberOfSections == 0 || sectionTable + 40 * numberOfSections > data.Length) { return null; }

            // ---- Optional 头（仅 PE32）----
            if (optionalHeader + 2 > data.Length) { return null; }
            ushort magic = BitConverter.ToUInt16(data, optionalHeader);
            if (magic != 0x10B) { return null; } // RA2/YR 全部为 32 位

            // PE32 布局：AddressOfEntryPoint +16，ImageBase +28，SizeOfImage +56，CheckSum +64，导入目录 DataDirectory[1]
            if (optionalHeader + 68 + 4 > data.Length || optionalHeader + 96 + 8 > data.Length) { return null; }
            uint entryPointRva = BitConverter.ToUInt32(data, optionalHeader + 16);
            uint imageBase = BitConverter.ToUInt32(data, optionalHeader + 28);
            uint sizeOfImage = BitConverter.ToUInt32(data, optionalHeader + 56);
            uint declaredChecksum = BitConverter.ToUInt32(data, optionalHeader + 64);
            uint importDirRva = BitConverter.ToUInt32(data, optionalHeader + 96 + 8);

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
                    PointerToRawData = BitConverter.ToUInt32(data, baseOff + 20),
                    Characteristics = BitConverter.ToUInt32(data, baseOff + 36),
                });
            }

            return new PeInfo
            {
                Data = data,
                NumberOfSections = numberOfSections,
                EntryPointRva = entryPointRva,
                ImageBase = imageBase,
                DeclaredChecksum = declaredChecksum,
                SizeOfImage = sizeOfImage,
                ChecksumFieldOffset = optionalHeader + 64,
                CoffHeaderOffset = coff,
                OptionalHeaderOffset = optionalHeader,
                SectionTableOffset = sectionTable,
                ImportDirectoryRva = importDirRva,
                Sections = sections,
                LastSection = sections[sections.Count - 1],
            };
        }

        /// <summary>感染特征判定（只读，不改数据）。</summary>
        public static List<PeInfectionFinding> FindInfections(PeInfo pe)
        {
            var findings = new List<PeInfectionFinding>();
            PeSection last = pe.LastSection;

            // Win32.Parite/Pinfi：EP 落在追加的末节区，节名 "." + 随机字母。排除常见良性末节名。
            long span = last.Span;
            bool epInLastSection = pe.EntryPointRva != 0
                && pe.EntryPointRva >= last.VirtualAddress
                && pe.EntryPointRva < last.VirtualAddress + span;
            if (epInLastSection
                && last.SizeOfRawData > 0
                && last.Name.StartsWith(".", StringComparison.Ordinal)
                && last.Name.Length >= 4
                && !BenignLastSectionNames.Contains(last.Name))
            {
                findings.Add(new PeInfectionFinding { Kind = PeInfectionFindingKind.PariteStructure, SectionName = last.Name });
            }

            // 导入表劫持：kernel32 前两个 Thunk RVA 指向病毒节区（高置信 Parite 特征）
            string hijackedSection;
            if (FindKernel32Hijack(pe, out hijackedSection))
            {
                findings.Add(new PeInfectionFinding { Kind = PeInfectionFindingKind.PariteIatHijack, SectionName = hijackedSection });
            }

            // 已知病毒节区名黑名单（精确匹配）
            foreach (PeSection section in pe.Sections)
            {
                if (KnownVirusSectionNames.Contains(section.Name))
                {
                    findings.Add(new PeInfectionFinding { Kind = PeInfectionFindingKind.KnownVirusSection, SectionName = section.Name });
                }
            }
            return findings;
        }

        /// <summary>定位 kernel32 导入描述符；未找到返回 -1。</summary>
        public static int FindKernel32Descriptor(PeInfo pe)
        {
            if (pe.ImportDirectoryRva == 0) { return -1; }
            int raw = pe.RvaToRaw(pe.ImportDirectoryRva);
            if (raw < 0) { return -1; }
            byte[] data = pe.Data;
            // 每个描述符 20 字节：OriginalFirstThunk(0) TimeDateStamp(4) ForwarderChain(8) Name(12) FirstThunk(16)
            while (raw + 20 <= data.Length)
            {
                uint firstThunk = BitConverter.ToUInt32(data, raw + 16);
                if (firstThunk == 0) { break; } // 描述符数组以全零项结束
                uint nameRva = BitConverter.ToUInt32(data, raw + 12);
                int nameRaw = pe.RvaToRaw(nameRva);
                if (nameRaw >= 0 && ReadAsciiString(data, nameRaw, 64).Equals("kernel32.dll", StringComparison.OrdinalIgnoreCase))
                {
                    return raw;
                }
                raw += 20;
            }
            return -1;
        }

        /// <summary>
        /// 检测 kernel32 导入表前两个 Thunk 是否被劫持（RVA 指向 virusSection 所在节区）。
        /// 来源：360百科 + 52pojie 配置 dump（LoadLibraryA/GetProcAddress 替换原前两个导入）。
        /// </summary>
        private static bool FindKernel32Hijack(PeInfo pe, out string virusSectionName)
        {
            virusSectionName = null;
            PeSection last = pe.LastSection;
            int k32 = FindKernel32Descriptor(pe);
            if (k32 < 0) { return false; }
            byte[] data = pe.Data;

            // ILT（OriginalFirstThunk）与 IAT（FirstThunk）在磁盘上都存名字 RVA
            foreach (uint thunkArrayRva in new uint[] { BitConverter.ToUInt32(data, k32), BitConverter.ToUInt32(data, k32 + 16) })
            {
                if (thunkArrayRva == 0) { continue; }
                int thunkRaw = pe.RvaToRaw(thunkArrayRva);
                if (thunkRaw < 0 || thunkRaw + 8 > data.Length) { continue; }
                uint t0 = BitConverter.ToUInt32(data, thunkRaw);
                uint t1 = BitConverter.ToUInt32(data, thunkRaw + 4);
                if (InSectionRva(t0, last) && InSectionRva(t1, last))
                {
                    virusSectionName = last.Name;
                    return true;
                }
            }
            return false;
        }

        private static bool InSectionRva(uint rva, PeSection s)
        {
            return rva != 0 && rva >= s.VirtualAddress && rva < s.VirtualAddress + (uint)s.Span;
        }

        /// <summary>读取 NUL 结尾的 ASCII 字符串（最多 maxChars 字节）；含不可打印字符返回空串。</summary>
        public static string ReadAsciiString(byte[] data, int offset, int maxChars)
        {
            if (offset < 0 || offset >= data.Length) { return string.Empty; }
            int end = Math.Min(offset + maxChars, data.Length);
            var sb = new StringBuilder(maxChars);
            for (int i = offset; i < end; i++)
            {
                byte b = data[i];
                if (b == 0) { return sb.ToString(); }
                if (b < 0x20 || b > 0x7E) { return string.Empty; } // 含不可打印字符视为无效
                sb.Append((char)b);
            }
            return string.Empty; // 未在范围内遇到 NUL
        }

        /// <summary>标准 PE 校验和算法：16 位字累加折叠，校验和字段本身按 0 参与计算，末尾补文件大小。</summary>
        public static uint ComputePeChecksum(byte[] data, int checksumFieldOffset)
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
    }

    internal sealed class DisinfectResult
    {
        public bool Success;
        public string FailureReason = "";
        public byte[] Data;
        public uint OepRva;
        public string RestoredImport1 = "";
        public string RestoredImport2 = "";
        public string RemovedSectionName = "";
        public bool SizeRestored;
    }

    /// <summary>
    /// Parite 清除器（52pojie ResidentKiller 源码语义 + 逐项安全闸门 + 写盘前回读验证）。
    /// 修改全部在内存缓冲进行；任一闸门不过即返回失败，原始数据不被触碰。
    /// </summary>
    internal static class PariteDisinfector
    {
        public static DisinfectResult Repair(PeInfo pe)
        {
            var result = new DisinfectResult();
            try
            {
                return RepairCore(pe, result);
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.FailureReason = "exception: " + ex.Message;
                return result;
            }
        }

        private static DisinfectResult RepairCore(PeInfo pe, DisinfectResult result)
        {
            byte[] data = pe.Data;
            PeSection virus = pe.LastSection;

            // ---- 步骤 1：从 EP 起扫描首条 imm32 指令取 XOR key（官方同款启发式）----
            int epRaw = pe.RvaToRaw(pe.EntryPointRva);
            if (epRaw < 0) { return Fail(result, "entry point has no raw data"); }
            int virusRawStart = (int)virus.PointerToRawData;
            int virusRawEnd = (int)Math.Min((long)virus.PointerToRawData + virus.SizeOfRawData, data.Length);

            int keyPos = ScanImm32(data, epRaw, virusRawEnd);
            if (keyPos < 0 || keyPos + 5 > virusRawEnd) { return Fail(result, "decoder key instruction not found"); }
            uint key = BitConverter.ToUInt32(data, keyPos + 1);

            // ---- 步骤 2（官方语义）：定位解码器回跳指令后的 0xE8 call，配置块以 call 为基准 ----
            int callRaw = FindDecoderCall(data, virusRawStart, virusRawEnd, key);
            if (callRaw < 0 || callRaw + 0x44 > virusRawEnd)
            {
                return Fail(result, "decoder call / config block not found");
            }

            uint oep = BitConverter.ToUInt32(data, callRaw + 0x0C) ^ key;
            uint off1 = BitConverter.ToUInt32(data, callRaw + 0x2C) ^ key;
            uint v1 = BitConverter.ToUInt32(data, callRaw + 0x30) ^ key;
            uint v2 = BitConverter.ToUInt32(data, callRaw + 0x34) ^ key;
            uint off2 = BitConverter.ToUInt32(data, callRaw + 0x38) ^ key;
            uint v3 = BitConverter.ToUInt32(data, callRaw + 0x3C) ^ key;
            uint v4 = BitConverter.ToUInt32(data, callRaw + 0x40) ^ key;

            // ---- 步骤 2b（官方 0x401000 CRC32 / 0x403f06 比对语义）：解密 call 目标处 0x50 字节
            // 计算 CRC32，识别变种 C（hash 0x6d9c9c20：OEP 受交错掩码二次加密，40416d→4041ac）。
            // 该变种的本工具不支持解掩码，必须确定性拒绝——否则 OEP 闸门只是概率性兜底，可能写坏 EP。
            // A/B 变种（0xc8e79644 / 0xb2740f34）与未知 hash 均走普通修复路径（官方 jne 4041ae 同款）。
            {
                // 官方语义：在副本上解密 [call, call+0x300) 的 dword（dword@call = 定位时解出的
                // E8+rel32 低 3 字节，官方成功路径不恢复；rel32 取自解密后的 call+1 dword）
                byte[] tmp = (byte[])data.Clone();
                int decEnd = Math.Min(callRaw + 0x300, data.Length);
                for (int o = callRaw; o + 4 <= decEnd; o += 4)
                {
                    WriteUInt32(tmp, o, BitConverter.ToUInt32(tmp, o) ^ key);
                }
                uint rel32 = BitConverter.ToUInt32(tmp, callRaw + 1);
                long target = (long)callRaw + 5 + rel32;
                if (target < 0 || target + 0x50 > data.Length)
                {
                    return Fail(result, "decoder call target out of bounds");
                }
                uint variantHash = Crc32(tmp, (int)target, 0x50);
                if (variantHash == 0x6d9c9c20u)
                {
                    return Fail(result, "variant C (interleaved OEP mask) is not supported; refusing");
                }
            }

            // 闸门：OEP 必须落在非病毒节区且有 raw 数据
            PeSection oepSection = pe.SectionContainingRva(oep);
            if (oepSection == null || oepSection == virus || oepSection.SizeOfRawData == 0)
            {
                return Fail(result, "decoded OEP outside a valid non-virus section");
            }

            // 闸门：原值必须是非病毒节区内可读的导入名结构（IMAGE_IMPORT_BY_NAME = Hint 2 字节 + Name）
            if (!IsValidImportStructRva(pe, virus, v1) || !IsValidImportStructRva(pe, virus, v2) || v1 == v2)
            {
                return Fail(result, "decoded import struct RVAs invalid");
            }
            string name1 = ReadImportName(pe, v1 + 2);
            string name2 = ReadImportName(pe, v2 + 2);
            if (name1.Length == 0 || name2.Length == 0)
            {
                return Fail(result, "decoded import names are not readable ASCII");
            }

            // ---- 步骤 3：定位 kernel32 描述符并确认前两个 Thunk 被劫持（硬闸门）----
            int k32 = PeInspector.FindKernel32Descriptor(pe);
            if (k32 < 0) { return Fail(result, "kernel32 import descriptor not found"); }
            uint iltRva = BitConverter.ToUInt32(data, k32);
            uint iatRva = BitConverter.ToUInt32(data, k32 + 16);
            bool iltHijacked = iltRva != 0 && ThunkArrayHijacked(pe, iltRva);
            bool iatHijacked = iatRva != 0 && ThunkArrayHijacked(pe, iatRva);
            if (!iltHijacked && !iatHijacked)
            {
                return Fail(result, "kernel32 first two import thunks not hijacked");
            }

            // 闸门：配置声明的劫持位置必须与运行时检测到的被劫持数组一一对应
            int iltRaw = pe.RvaToRaw(iltRva);
            int iatRaw = pe.RvaToRaw(iatRva);
            var plan = new List<uint[]>();   // { arrayRva, value1, value2 }
            bool iltPlanned = false, iatPlanned = false;
            if (off1 == (uint)iltRaw && iltHijacked) { plan.Add(new[] { iltRva, v1, v2 }); iltPlanned = true; }
            else if (off1 == (uint)iatRaw && iatHijacked) { plan.Add(new[] { iatRva, v1, v2 }); iatPlanned = true; }
            else { return Fail(result, "config hijack offset #1 does not match a hijacked thunk array"); }
            if (off2 != 0)
            {
                if (!IsValidImportStructRva(pe, virus, v3) || !IsValidImportStructRva(pe, virus, v4) || v3 == v4)
                {
                    return Fail(result, "decoded import struct RVAs #2 invalid");
                }
                if (off2 == (uint)iltRaw && iltHijacked && !iltPlanned) { plan.Add(new[] { iltRva, v3, v4 }); iltPlanned = true; }
                else if (off2 == (uint)iatRaw && iatHijacked && !iatPlanned) { plan.Add(new[] { iatRva, v3, v4 }); iatPlanned = true; }
                else { return Fail(result, "config hijack offset #2 does not match a hijacked thunk array"); }
            }

            // ---- 步骤 4：在内存中执行修复（原值回写 / OEP / 节头 / SizeOfImage / 截断）----
            foreach (uint[] w in plan) { WriteThunkArray(pe, w[0], w[1], w[2]); }

            WriteUInt32(data, pe.OptionalHeaderOffset + 16, oep);  // AddressOfEntryPoint = OEP

            // 清零病毒节头（40 字节）并减节
            int virusHeaderOffset = pe.SectionTableOffset + 40 * (pe.NumberOfSections - 1);
            if (virusHeaderOffset + 40 > data.Length) { return Fail(result, "virus section header out of bounds"); }
            Array.Clear(data, virusHeaderOffset, 40);
            WriteUInt16(data, pe.CoffHeaderOffset + 2, (ushort)(pe.NumberOfSections - 1));

            // SizeOfImage 回退到病毒节 VA（病毒节为最后一节；与 CSDN 手工修复值 0x4D000→0x4C000 一致）
            uint newSizeOfImage = virus.VirtualAddress;
            if (newSizeOfImage == 0 || newSizeOfImage >= pe.SizeOfImage)
            {
                return Fail(result, "SizeOfImage rollback value invalid");
            }
            WriteUInt32(data, pe.OptionalHeaderOffset + 56, newSizeOfImage);

            // 截断：仅当病毒节物理上位于文件末尾（其后不可能有 overlay 或其他数据）才恢复原始大小
            bool sizeRestored = false;
            if ((long)virus.PointerToRawData + virus.SizeOfRawData == data.Length && virus.PointerToRawData > 0)
            {
                Array.Resize(ref data, (int)virus.PointerToRawData);
                sizeRestored = true;
            }

            // ---- 步骤 5：写盘前回读验证（失败则不写盘）----
            PeInfo check = PeInspector.Parse(data);
            if (check == null) { return Fail(result, "post-fix PE re-parse failed"); }
            var postFindings = PeInspector.FindInfections(check);
            if (postFindings.Any(f => f.Kind == PeInfectionFindingKind.PariteStructure
                                   || f.Kind == PeInfectionFindingKind.PariteIatHijack))
            {
                return Fail(result, "post-fix verification still detects Parite signatures");
            }
            int k32After = PeInspector.FindKernel32Descriptor(check);
            if (k32After < 0) { return Fail(result, "post-fix kernel32 descriptor missing"); }
            string name1After = ReadThunkName(check, BitConverter.ToUInt32(data, k32After), 0);
            string name2After = ReadThunkName(check, BitConverter.ToUInt32(data, k32After), 1);
            if (name1After != name1 || name2After != name2)
            {
                return Fail(result, "post-fix import names mismatch");
            }

            result.Success = true;
            result.Data = data;
            result.OepRva = oep;
            result.RestoredImport1 = name1;
            result.RestoredImport2 = name2;
            result.RemovedSectionName = virus.Name;
            result.SizeRestored = sizeRestored;
            return result;
        }

        private static DisinfectResult Fail(DisinfectResult result, string reason)
        {
            result.Success = false;
            result.FailureReason = reason;
            return result;
        }

        /// <summary>官方同款启发式：在 [start,end) 内找第一条 0x68（push imm32）或 (b&0xB0)==0xB0（mov r32,imm32）指令。</summary>
        private static int ScanImm32(byte[] data, int start, int end)
        {
            for (int i = start; i + 5 <= end; i++)
            {
                byte b = data[i];
                if (b == 0x68 || (b & 0xB0) == 0xB0) { return i; }
            }
            return -1;
        }

        /// <summary>BitDefender 官方语义：在病毒节起始 [0x0A,0x60) 窗口内找解码器回跳指令
        /// 0x75 xx（xx&gt;0xD0，向后跳的 jne），跳过其后的 0x90 填充（官方以 0x60 为界，40408e–40409a），
        /// 从该处起按字节回退（最多 2 字节）以 key 解密，直到低字节解出 0xE8（call rel32）。纯计算，
        /// 不改动缓冲区。找不到返回 -1。</summary>
        private static int FindDecoderCall(byte[] data, int virusRawStart, int virusRawEnd, uint key)
        {
            int limit = Math.Min(virusRawStart + 0x60, virusRawEnd - 5);
            int padLimit = Math.Min(virusRawStart + 0x60, virusRawEnd);
            for (int i = virusRawStart + 0x0A; i < limit; i++)
            {
                if (data[i] != 0x75 || data[i + 1] <= 0xD0) { continue; }
                int p = i + 2;
                while (p < padLimit && data[p] == 0x90) { p++; }
                for (int a = 0; a < 3 && p - a >= virusRawStart; a++)
                {
                    if (p - a + 4 > data.Length) { break; }
                    uint v = BitConverter.ToUInt32(data, p - a) ^ key;
                    if ((v & 0xFF) == 0xE8) { return p - a; }
                }
            }
            return -1;
        }

        /// <summary>标准反射 CRC32（多项式 0xEDB88320），与官方 0x401000 查表实现（0x40d030 处
        /// 标准表）语义一致，用于解码后代码块的变种识别。</summary>
        private static uint Crc32(byte[] data, int offset, int count)
        {
            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < count; i++)
            {
                crc ^= data[offset + i];
                for (int b = 0; b < 8; b++)
                {
                    uint mask = (crc & 1) != 0 ? 0xEDB88320u : 0u;
                    crc = (crc >> 1) ^ mask;
                }
            }
            return ~crc;
        }

        /// <summary>闸门：导入名结构 RVA 必须落在非病毒节区的可读 raw 数据内且不越过 SizeOfImage。</summary>
        private static bool IsValidImportStructRva(PeInfo pe, PeSection virus, uint structRva)
        {
            return structRva >= 2 && structRva < pe.SizeOfImage
                   && !InSectionRva(structRva, virus)
                   && pe.RvaToRaw(structRva) >= 0;
        }

        private static bool InSectionRva(uint rva, PeSection s)
        {
            return rva != 0 && rva >= s.VirtualAddress && rva < s.VirtualAddress + (uint)s.Span;
        }

        /// <summary>读取 ILT/IAT 数组第 index 项指向的导入名字符串。Thunk 指向 IMAGE_IMPORT_BY_NAME
        /// 结构（Hint 2 字节 + Name），故 Name 在 entryRva + 2。</summary>
        private static string ReadThunkName(PeInfo pe, uint thunkArrayRva, int index)
        {
            int arrayRaw = pe.RvaToRaw(thunkArrayRva);
            if (arrayRaw < 0 || arrayRaw + 4 * (index + 1) > pe.Data.Length) { return ""; }
            uint entryRva = BitConverter.ToUInt32(pe.Data, arrayRaw + 4 * index);
            if (entryRva < 2) { return ""; }
            int nameRaw = pe.RvaToRaw(entryRva + 2);
            if (nameRaw < 0) { return ""; }
            return PeInspector.ReadAsciiString(pe.Data, nameRaw, 64);
        }

        /// <summary>检查 Thunk 数组前两项是否均指向病毒节区（劫持确认）。</summary>
        private static bool ThunkArrayHijacked(PeInfo pe, uint thunkArrayRva)
        {
            int arrayRaw = pe.RvaToRaw(thunkArrayRva);
            if (arrayRaw < 0 || arrayRaw + 8 > pe.Data.Length) { return false; }
            uint t0 = BitConverter.ToUInt32(pe.Data, arrayRaw);
            uint t1 = BitConverter.ToUInt32(pe.Data, arrayRaw + 4);
            return InSectionRva(t0, pe.LastSection) && InSectionRva(t1, pe.LastSection);
        }

        /// <summary>把 ILT/IAT 数组前两项逐字回写为配置解出的原值（IMAGE_IMPORT_BY_NAME 结构 RVA，
        /// 与 BitDefender 官方实现一致：写回值不做任何 ±2 调整）。</summary>
        private static void WriteThunkArray(PeInfo pe, uint thunkArrayRva, uint v1, uint v2)
        {
            int arrayRaw = pe.RvaToRaw(thunkArrayRva);
            if (arrayRaw < 0 || arrayRaw + 8 > pe.Data.Length) { throw new InvalidOperationException("thunk array out of bounds"); }
            WriteUInt32(pe.Data, arrayRaw, v1);
            WriteUInt32(pe.Data, arrayRaw + 4, v2);
        }

        /// <summary>读取导入名字符串（Name RVA 处的 NUL 结尾 ASCII）。</summary>
        private static string ReadImportName(PeInfo pe, uint nameRva)
        {
            int raw = pe.RvaToRaw(nameRva);
            if (raw < 0) { return ""; }
            return PeInspector.ReadAsciiString(pe.Data, raw, 64);
        }

        private static void WriteUInt32(byte[] data, int offset, uint value)
        {
            data[offset] = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
            data[offset + 2] = (byte)(value >> 16);
            data[offset + 3] = (byte)(value >> 24);
        }

        private static void WriteUInt16(byte[] data, int offset, ushort value)
        {
            data[offset] = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
        }
    }
}
