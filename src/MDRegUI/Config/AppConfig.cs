using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MDRegUI.Infrastructure;

namespace MDRegUI.Config
{
    /// <summary>
    /// MDRegUI.cfg 的强类型视图。文件缺失时全部走内置默认值。
    /// 未识别的键收集到 UnknownKeys 列表，由主窗口在日志中警告（不静默忽略）。
    /// </summary>
    public sealed class AppConfig
    {
        public static AppConfig Current { get; private set; }

        public List<string> Warnings { get; private set; }

        // ---- [General] ----
        public string Language = "auto";
        public string GameName = "RA2-MD";
        public string LauncherExeName = "RA2MD.exe";
        public string GameExeName = "gamemd.exe";
        public string SecondaryGameExeName = "Syringe.exe";
        public string GameConfigIniName = "RA2MD.ini";
        public bool RequireBlowfishRegistration = false;
        public bool CheckNonAsciiUsername = false;
        public string FirewallRulePrefix = "MDRegUI";
        public bool ShowSourceProject = true;
        public bool ShowAuthor = true;
        public bool ShowGitHubLink = true;

        // ---- [Tasks] 默认勾选 ----
        public Dictionary<string, bool> TaskDefaults = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // ---- [TaskParams] ----
        public string MaxGameResolution = "1920x1200";
        public string FallbackGameResolution = "1920x1080";
        public int ForegroundLockTimeoutMs = 200000; // 0x30D40，与上游默认一致
        public string CnCDDrawDllName = "cnc-ddraw.dll";
        public string CnCDDrawIniName = "cnc-ddraw.ini";
        public double ClientVolumeDefault = 0.8;
        public string Ra2InstallPathExe = "RA2.EXE";
        public string YrInstallPathExe = "RA2MD.EXE";
        public List<string> VulnerableAvExes = new List<string>(new string[] {
            "cncnet5.dll", "ares.dll", "Phobos.dll", "Syringe.exe", "Resources/ddraw_dxwnd.dll",
        });

        /// <summary>
        /// InfectedExeCheck 的已知干净文件哈希白名单：文件名（不含路径，不区分大小写）→ 64 位十六进制 SHA256。
        /// </summary>
        public Dictionary<string, string> InfectedExeKnownGoodHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // ---- [Backup] ----
        public int RetentionRuns = 0;

        public static void Load(string basePath)
        {
            var cfg = new AppConfig();
            cfg.Warnings = new List<string>();
            string path = Path.Combine(basePath, "MDRegUI.cfg");

            if (!File.Exists(path))
            {
                cfg.Warnings.Add("MDRegUI.cfg not found; using built-in defaults.");
                Current = cfg;
                return;
            }

            var ini = IniDocument.Parse(IniDocument.ReadFile(path));
            var known = BuildKnownKeys();

            foreach (var section in ini.GetAllSections())
            {
                List<string> knownKeys;
                if (!known.TryGetValue(section.Name, out knownKeys))
                {
                    cfg.Warnings.Add(string.Format("Unknown section [{0}] in MDRegUI.cfg; ignored.", section.Name));
                    continue;
                }
                foreach (var entry in section.Entries)
                {
                    if (!knownKeys.Contains(entry.Key, StringComparer.OrdinalIgnoreCase))
                    {
                        cfg.Warnings.Add(string.Format("Unknown key '{0}' in [{1}] (MDRegUI.cfg); ignored.", entry.Key, section.Name));
                        continue;
                    }
                    cfg.Apply(section.Name, entry.Key, entry.Value);
                }
            }

            Current = cfg;
        }

        private static Dictionary<string, List<string>> BuildKnownKeys()
        {
            var known = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                { "Meta", new List<string> { "ConfigVersion" } },
                {
                    "General", new List<string>
                    {
                        "Language", "GameName", "LauncherExeName", "GameExeName", "SecondaryGameExeName",
                        "GameConfigIniName", "RequireBlowfishRegistration", "CheckNonAsciiUsername",
                        "FirewallRulePrefix", "ShowSourceProject", "ShowAuthor", "ShowGitHubLink",
                    }
                },
                {
                    "Tasks", new List<string>
                    {
                        "BasicInfo", "RuntimeComponent", "EncodingCheck", "PathCheck", "QRes", "FalsePositive",
                        "InfectedExeCheck", "DisinfectParite",
                        "SpeakerNum", "NetworkInterface", "DirectXRuntime",
                        "Ra2Reg", "CompatibilitySetting", "ForegroundLockTimeout", "DDrawDLL", "ProcessMitigation",
                        "FirewallSetting", "XboxGameBar",
                        "UserName", "Resolution", "Renderer", "ClientVolume", "RemoveObsoleteFiles", "RemoveZoneIdentifier",
                    }
                },
                {
                    "TaskParams", new List<string>
                    {
                        "MaxGameResolution", "FallbackGameResolution", "ForegroundLockTimeoutMs",
                        "CnCDDrawDllName", "CnCDDrawIniName", "ClientVolumeDefault",
                        "Ra2InstallPathExe", "YrInstallPathExe", "VulnerableAvExes",
                        "InfectedExeKnownGoodHashes",
                    }
                },
                { "Backup", new List<string> { "RetentionRuns" } },
            };
            return known;
        }

        private void Apply(string section, string key, string value)
        {
            string v = value.Trim();
            try
            {
                switch (section.ToLowerInvariant())
                {
                    case "meta":
                        // ConfigVersion=1 校验；其他版本号仅提示
                        if (v != "1") { Warnings.Add("ConfigVersion is not 1; the config may not be fully understood."); }
                        break;
                    case "general":
                        switch (key.ToLowerInvariant())
                        {
                            case "language": Language = v; break;
                            case "gamename": GameName = v; break;
                            case "launcherexename": LauncherExeName = v; break;
                            case "gameexename": GameExeName = v; break;
                            case "secondarygameexename": SecondaryGameExeName = v; break;
                            case "gameconfigininame": GameConfigIniName = v; break;
                            case "requireblowfishregistration": RequireBlowfishRegistration = ParseBoolWarn(v, RequireBlowfishRegistration, key, section); break;
                            case "checknonasciiusername": CheckNonAsciiUsername = ParseBoolWarn(v, CheckNonAsciiUsername, key, section); break;
                            case "firewallruleprefix": FirewallRulePrefix = v; break;
                            case "showsourceproject": ShowSourceProject = ParseBoolWarn(v, ShowSourceProject, key, section); break;
                            case "showauthor": ShowAuthor = ParseBoolWarn(v, ShowAuthor, key, section); break;
                            case "showgithublink": ShowGitHubLink = ParseBoolWarn(v, ShowGitHubLink, key, section); break;
                        }
                        break;
                    case "tasks":
                        TaskDefaults[key] = ParseBoolWarn(v, true, key, section);
                        break;
                    case "taskparams":
                        switch (key.ToLowerInvariant())
                        {
                            case "maxgameresolution":
                                if (ScreenResolution.TryParse(v, out _)) { MaxGameResolution = v; }
                                else { Warnings.Add(string.Format("Invalid MaxGameResolution '{0}'; default kept.", v)); }
                                break;
                            case "fallbackgameresolution":
                                if (ScreenResolution.TryParse(v, out _)) { FallbackGameResolution = v; }
                                else { Warnings.Add(string.Format("Invalid FallbackGameResolution '{0}'; default kept.", v)); }
                                break;
                            case "foregroundlocktimeoutms":
                                int timeout;
                                if (int.TryParse(v, out timeout) && timeout > 0) { ForegroundLockTimeoutMs = timeout; }
                                else { Warnings.Add(string.Format("Invalid ForegroundLockTimeoutMs '{0}' (must be > 0); default kept.", v)); }
                                break;
                            case "cncddrawdllname": CnCDDrawDllName = v; break;
                            case "cncddrawininame": CnCDDrawIniName = v; break;
                            case "clientvolumedefault":
                                double volume;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out volume)
                                    && volume >= 0 && volume <= 1) { ClientVolumeDefault = volume; }
                                else { Warnings.Add(string.Format("Invalid ClientVolumeDefault '{0}' (must be 0..1); default kept.", v)); }
                                break;
                            case "ra2installpathexe": Ra2InstallPathExe = v; break;
                            case "yrinstallpathexe": YrInstallPathExe = v; break;
                            case "vulnerableavexes":
                                VulnerableAvExes = v.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
                                break;
                            case "infectedexeknowngoodhashes":
                                ParseKnownGoodHashes(v);
                                break;
                        }
                        break;
                    case "backup":
                        if (key.Equals("RetentionRuns", StringComparison.OrdinalIgnoreCase))
                        {
                            int retention;
                            if (int.TryParse(v, out retention) && retention >= 0) { RetentionRuns = retention; }
                            else { Warnings.Add(string.Format("Invalid RetentionRuns '{0}' (must be >= 0); default kept.", v)); }
                        }
                        break;
                }
            }
            catch (Exception)
            {
                Warnings.Add(string.Format("Invalid value '{0}' for '{1}' in [{2}]; default kept.", v, key, section));
            }
        }

        /// <summary>
        /// 解析 InfectedExeKnownGoodHashes：格式 "文件名=SHA256;文件名2=SHA256"。
        /// 非法条目（缺 =、哈希长度/字符不合法）逐条告警并跳过，不静默忽略。
        /// </summary>
        private void ParseKnownGoodHashes(string v)
        {
            this.InfectedExeKnownGoodHashes.Clear();
            foreach (string raw in v.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string entry = raw.Trim();
                int eq = entry.IndexOf('=');
                if (eq <= 0 || eq == entry.Length - 1)
                {
                    this.Warnings.Add(string.Format("Invalid InfectedExeKnownGoodHashes entry '{0}' (expected name=SHA256); entry skipped.", entry));
                    continue;
                }
                string fileName = entry.Substring(0, eq).Trim();
                string hash = entry.Substring(eq + 1).Trim().ToUpperInvariant();
                if (fileName.Length == 0 || hash.Length != 64 || !hash.All(c => Uri.IsHexDigit(c)))
                {
                    this.Warnings.Add(string.Format("Invalid InfectedExeKnownGoodHashes entry '{0}' (name empty or hash is not 64 hex chars); entry skipped.", entry));
                    continue;
                }
                this.InfectedExeKnownGoodHashes[fileName] = hash;
            }
        }

        private bool ParseBoolWarn(string v, bool fallback, string key, string section)
        {
            bool b;
            if (bool.TryParse(v, out b)) { return b; }
            if (v == "1") { return true; }
            if (v == "0") { return false; }
            // 不静默忽略无法识别的布尔值，与未知键的告警策略一致
            this.Warnings.Add(string.Format("Invalid boolean '{0}' for '{1}' in [{2}]; default kept.", v, key, section));
            return fallback;
        }

        public bool GetTaskDefault(string taskId)
        {
            bool value;
            if (TaskDefaults.TryGetValue(taskId, out value)) { return value; }
            return true; // 与上游行为一致：默认全开
        }
    }
}
