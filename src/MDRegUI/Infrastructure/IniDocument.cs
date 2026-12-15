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
            public List<string> Preamble = new List<string>();   // 区头前的注释/空行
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
            var doc = new IniDocument();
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
                    if (!doc.Sections.TryGetValue(name, out s))
                    {
                        s = new Section { Name = name };
                        doc.Sections[name] = s;
                    }
                    // 区头行作为该区的前导行记录，保持原样写出
                    s.Preamble.Add(line);
                    doc.Lines.Add(s);
                    doc.CurrentSection = s;
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq > 0 && doc.CurrentSection != null)
                {
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    doc.CurrentSection.Entries.Add(new Entry { Key = key, LowerKey = key.ToLowerInvariant(), Value = value, Modified = false });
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
            var sb = new StringBuilder();
            bool firstBlock = true;
            foreach (object line in Lines)
            {
                var s = line as Section;
                if (s != null)
                {
                    if (!firstBlock) { sb.AppendLine(); }
                    firstBlock = false;
                    foreach (string p in s.Preamble) { sb.AppendLine(p); }
                    sb.Append('[').Append(s.Name).AppendLine("]");
                    foreach (var e in s.Entries)
                    {
                        sb.Append(e.Key).Append('=').AppendLine(e.Value);
                    }
                }
                else
                {
                    if (!firstBlock) { /* 原样行直接写 */ }
                    sb.AppendLine((string)line);
                }
            }
            return sb.ToString();
        }

        public static string ReadFile(string path)
        {
            // 与上游一致：按 UTF-8（无 BOM 也接受）读取
            return File.ReadAllText(path, new UTF8Encoding(false));
        }

        public static void WriteFile(string path, string content)
        {
            File.WriteAllText(path, content, new UTF8Encoding(false));
        }
    }

    /// <summary>
    /// 与上游 MyIniParserHelper 等价的文件级读写入口（带共享锁由调用方持有）。
    /// </summary>
    public static class IniHelper
    {
        public static void ReadIniFile(string filename, Action<IniDocument> readAction)
        {
            var ini = IniDocument.Parse(IniDocument.ReadFile(filename));
            readAction(ini);
        }

        public static void EditIniFile(string filename, Action<IniDocument> editAction)
        {
            var ini = IniDocument.Parse(IniDocument.ReadFile(filename));
            editAction(ini);
            IniDocument.WriteFile(filename, ini.ToString());
        }
    }
}
