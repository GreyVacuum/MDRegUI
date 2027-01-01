using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MDRegUI.Infrastructure
{
    /// <summary>
    /// 内置 INI 文档模型：行级解析，保留原有注释与空行（游戏 INI 与本工具配置共用）。
    /// 方言：[Section] / Key=Value，';' 或 '#' 开头为注释，键名不区分大小写。
    /// </summary>
    public sealed class IniDocument
    {
        public sealed class Entry
        {
            public string Key;          // 原始键名（大小写保留）
            public string LowerKey;
            public string Value;
            public bool Modified;       // true=程序改过，写出时用 Key=Value 重造行
        }

        public sealed class Section
        {
            public string Name;
            public List<Entry> Entries = new List<Entry>();
            public Entry GetOrAdd(string key)
            {
                string lower = key.ToLowerInvariant();
                foreach (var e in Entries)
                {
                    if (e.LowerKey == lower) { return e; }
                }
                var ne = new Entry { Key = key, LowerKey = lower, Value = "", Modified = true };
                Entries.Add(ne);
                return ne;
            }
            public bool TryGet(string key, out Entry entry)
            {
                string lower = key.ToLowerInvariant();
                foreach (var e in Entries)
                {
                    if (e.LowerKey == lower) { entry = e; return true; }
                }
                entry = null; return false;
            }
        }

        private List<object> Lines = new List<object>();  // string=原样行；Section=区
        private Dictionary<string, Section> Sections = new Dictionary<string, Section>(StringComparer.OrdinalIgnoreCase);
        private Section CurrentSection;

        /// <summary>读取该文件时探测到的编码；EditIniFile 依此原编码写回，避免中文 ini 乱码。</summary>
        public Encoding SourceEncoding { get; private set; }

        public string this[string section, string key]
        {
            get
            {
                Section s; if (!Sections.TryGetValue(section, out s)) { return null; }
                Entry e; if (!s.TryGet(key, out e)) { return null; }
                return e.Value;
            }
        }

        public bool HasSection(string section) { return Sections.ContainsKey(section); }

        /// <summary>按文档顺序返回全部区（含新建区）。</summary>
        public IEnumerable<Section> GetAllSections()
        {
            foreach (object line in Lines)
            {
                var s = line as Section;
                if (s != null) { yield return s; }
            }
        }

        public Section GetSectionOrNew(string section)
        {
            Section s;
            if (!Sections.TryGetValue(section, out s))
            {
                s = new Section { Name = section };
                Sections[section] = s;
                Lines.Add(s);
            }
            return s;
        }

        public void SetValue(string section, string key, string value)
        {
            var s = GetSectionOrNew(section);
            var e = s.GetOrAdd(key);
            e.Value = value;
            e.Modified = true;
        }

        public static IniDocument Parse(string text)
        {
            return Parse(text, null);
        }

        /// <summary>解析文本，并记录其来源编码以供原编码写回。</summary>
        public static IniDocument Parse(string text, Encoding sourceEncoding)
        {
            var doc = new IniDocument();
            doc.SourceEncoding = sourceEncoding;
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                string line = raw;
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith(";") || trimmed.StartsWith("#"))
                {
                    doc.Lines.Add(line);
                    continue;
                }
                if (trimmed.StartsWith("[") && trimmed.Contains("]"))
                {
                    int end = trimmed.IndexOf(']');
                    string name = trimmed.Substring(1, end - 1).Trim();
                    Section s;
                    if (doc.Sections.TryGetValue(name, out s))
                    {
                        // 重复区头：只把当前区切换到已存在的区，不再向 Lines 追加。
                        // 否则每次写回都会复制一份区，导致 [Video] 等区头指数级累积。
                        doc.CurrentSection = s;
                    }
                    else
                    {
                        s = new Section { Name = name };
                        doc.Sections[name] = s;
                        doc.Lines.Add(s);
                        doc.CurrentSection = s;
                    }
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq > 0 && doc.CurrentSection != null)
                {
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    // 区内重复键：更新首个匹配项而非再追加一条，避免同名键反复写入。
                    Entry existing;
                    if (doc.CurrentSection.TryGet(key, out existing))
                    {
                        existing.Value = value;
                    }
                    else
                    {
                        doc.CurrentSection.Entries.Add(new Entry { Key = key, LowerKey = key.ToLowerInvariant(), Value = value, Modified = false });
                    }
                }
                else
                {
                    doc.Lines.Add(line); // 无法归类的行原样保留
                }
            }
            return doc;
        }

        public override string ToString()
        {
            // 逐行输出：区头由这里统一生成一次（Parse 不再把区头行塞进 Preamble），
            // 避免"区头重复 + 尾部空行"在反复读写中累积。
            var output = new List<string>();
            foreach (object line in Lines)
            {
                var s = line as Section;
                if (s != null)
                {
                    output.Add("[" + s.Name + "]");
                    foreach (var e in s.Entries)
                    {
                        output.Add(e.Key + "=" + e.Value);
                    }
                }
                else
                {
                    output.Add((string)line);
                }
            }
            // 去掉末尾因文本分割产生的多余空行，最多保留一个结尾换行。
            while (output.Count > 0 && output[output.Count - 1].Length == 0)
            {
                output.RemoveAt(output.Count - 1);
            }
            if (output.Count == 0) { return ""; }
            return string.Join("\n", output) + "\n";
        }

        /// <summary>
        /// 兼容旧签名：仅返回解码后的文本（调用方若不写回可沿用）。
        /// </summary>
        public static string ReadFile(string path)
        {
            Encoding ignored;
            return ReadFile(path, out ignored);
        }

        /// <summary>
        /// 按文件真实编码读取，并返回所用编码供原编码写回。
        /// 策略（保守，优先不破坏既有 UTF-8 文件）：
        ///   1) 带 UTF-8 BOM → UTF-8(带 BOM)；
        ///   2) 字节序列是合法 UTF-8（含纯 ASCII）→ UTF-8(无 BOM)；
        ///   3) 否则按系统 ANSI 代码页（中文 Windows 即 GBK/936）读取。
        /// 中文玩家用记事本把 ini 存成 ANSI/GBK 时，旧实现按 UTF-8 读会得到 U+FFFD
        /// 并有损写回，导致中文名/注释不可逆乱码；此策略可避免该问题。
        /// </summary>
        public static string ReadFile(string path, out Encoding encoding)
        {
            return ReadBytes(File.ReadAllBytes(path), out encoding);
        }

        /// <summary>
        /// 与 ReadFile 相同的编码探测策略，直接作用于内存字节序列。
        /// 供嵌入式默认配置（Assembly manifest resource）等非文件来源复用。
        /// </summary>
        public static string ReadBytes(byte[] bytes, out Encoding encoding)
        {
            // 1) UTF-8 BOM
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                encoding = new UTF8Encoding(true);
                return encoding.GetString(bytes, 3, bytes.Length - 3);
            }
            // 2) 严格 UTF-8 校验：非法字节序列会抛 DecoderFallbackException
            var strictUtf8 = new UTF8Encoding(false, true);
            try
            {
                string text = strictUtf8.GetString(bytes);
                encoding = new UTF8Encoding(false);
                return text;
            }
            catch (DecoderFallbackException)
            {
                // 3) 回退系统 ANSI 代码页（中文系统=GBK）。失败时退回默认编码。
                try { encoding = Encoding.GetEncoding(0); }
                catch (Exception) { encoding = Encoding.Default; }
                return encoding.GetString(bytes);
            }
        }

        public static void WriteFile(string path, string content)
        {
            File.WriteAllText(path, content, new UTF8Encoding(false));
        }

        /// <summary>按指定编码写回；encoding 为 null 时沿用无 BOM UTF-8。</summary>
        public static void WriteFile(string path, string content, Encoding encoding)
        {
            File.WriteAllText(path, content, encoding ?? new UTF8Encoding(false));
        }
    }

    /// <summary>
    /// 与上游 MyIniParserHelper 等价的文件级读写入口（带共享锁由调用方持有）。
    /// </summary>
    public static class IniHelper
    {
        public static void ReadIniFile(string filename, Action<IniDocument> readAction)
        {
            Encoding encoding;
            string text = IniDocument.ReadFile(filename, out encoding);
            var ini = IniDocument.Parse(text, encoding);
            readAction(ini);
        }

        public static void EditIniFile(string filename, Action<IniDocument> editAction)
        {
            Encoding encoding;
            string text = IniDocument.ReadFile(filename, out encoding);
            var ini = IniDocument.Parse(text, encoding);
            editAction(ini);
            // 按读取时的原编码写回：GBK 文件不会被改成 UTF-8 而令中文内容乱码。
            IniDocument.WriteFile(filename, ini.ToString(), encoding);
        }
    }
}
