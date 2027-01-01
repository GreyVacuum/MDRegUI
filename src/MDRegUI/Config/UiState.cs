using System;
using System.Collections.Generic;
using System.IO;
using MDRegUI.Infrastructure;

namespace MDRegUI.Config
{
    /// <summary>
    /// MDRegUI.ini（程序自动维护）：记忆玩家的任务勾选状态、主题、界面语言。
    /// 文件损坏/缺失时回退到 MDRegUI.cfg 默认值，功能不受影响。
    /// </summary>
    public sealed class UiState
    {
        public static UiState Current { get; private set; }

        public string Theme = "Dark";                    // Dark | Light
        public bool HasTheme = false;                    // MDRegUI.ini 是否已有主题记录（决定是否采用 cfg DefaultTheme）
        public string Language = "auto";                 // auto | zh-Hans | zh-Hant | en | ru
        // null = 未记忆（使用 cfg 默认值）；true/false = 玩家手动选择过
        public bool? AutoBackup = null;
        public bool? AutoSaveLog = null;
        public Dictionary<string, bool> TaskChecks = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        public bool HasTaskChecks = false;               // 是否存在勾选记忆（决定首次启动用 cfg 默认值）

        private readonly string path;

        public UiState(string basePath)
        {
            this.path = Path.Combine(basePath, "MDRegUI.ini");
        }

        public static void Load(string basePath)
        {
            var state = new UiState(basePath);
            try
            {
                if (File.Exists(state.path))
                {
                    var ini = IniDocument.Parse(IniDocument.ReadFile(state.path));
                    string theme = ini["UiState", "Theme"];
                    if (theme == "Dark" || theme == "Light") { state.Theme = theme; state.HasTheme = true; }
                    string lang = ini["UiState", "Language"];
                    if (lang == "auto" || lang == "zh-Hans" || lang == "zh-Hant" || lang == "en" || lang == "ru") { state.Language = lang; }
                    string autoBak = ini["UiState", "AutoBackup"];
                    if (!string.IsNullOrEmpty(autoBak))
                    {
                        bool ab;
                        if (bool.TryParse(autoBak, out ab)) { state.AutoBackup = ab; }
                    }
                    string autoLog = ini["UiState", "AutoSaveLog"];
                    if (!string.IsNullOrEmpty(autoLog))
                    {
                        bool al;
                        if (bool.TryParse(autoLog, out al)) { state.AutoSaveLog = al; }
                    }

                    foreach (var kv in EnumerateEntries(ini, "TaskChecks"))
                    {
                        bool b;
                        if (bool.TryParse(kv.Value, out b))
                        {
                            state.TaskChecks[kv.Key] = b;
                            state.HasTaskChecks = true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 文件损坏 → 记忆丢失，回退 cfg 默认值
                state = new UiState(basePath);
            }
            Current = state;
        }

        private struct KeyValue { public string Key; public string Value; }

        private static IEnumerable<KeyValue> EnumerateEntries(IniDocument ini, string section)
        {
            foreach (var s in ini.GetAllSections())
            {
                if (string.Equals(s.Name, section, StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var e in s.Entries) { yield return new KeyValue { Key = e.Key, Value = e.Value }; }
                }
            }
        }

        public void Save()
        {
            try
            {
                var ini = new IniDocument();
                ini.SetValue("UiState", "Theme", Theme);
                ini.SetValue("UiState", "Language", Language);
                if (this.AutoBackup.HasValue)
                {
                    ini.SetValue("UiState", "AutoBackup", this.AutoBackup.Value ? "true" : "false");
                }
                if (this.AutoSaveLog.HasValue)
                {
                    ini.SetValue("UiState", "AutoSaveLog", this.AutoSaveLog.Value ? "true" : "false");
                }
                foreach (var kv in TaskChecks)
                {
                    ini.SetValue("TaskChecks", kv.Key, kv.Value ? "true" : "false");
                }
                IniDocument.WriteFile(path, ini.ToString());
            }
            catch (Exception)
            {
                // 保存失败不影响主流程
            }
        }
    }
}
