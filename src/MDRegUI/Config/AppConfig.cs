using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using MDRegUI.Infrastructure;

namespace MDRegUI.Config
{
    /// <summary>
    /// MDRegUI.cfg 的强类型视图。文件缺失时全部走内置默认值。
    /// 未识别的键收集到 UnknownKeys 列表，由主窗口在日志中警告（不静默忽略）。
    /// </summary>
    public sealed class AppConfig
    {
        /// <summary>exe 内嵌默认配置的清单资源名（csproj 以 LogicalName 固定，跨工程样式稳定）。</summary>
        public const string EmbeddedCfgName = "MDRegUI.cfg";

        /// <summary>
        /// 本编译版本是否携带内嵌默认配置（内嵌属特殊版）：标准版（Release / Debug）为 false，
        /// 此时外部 MDRegUI.cfg 必须存在（NO_EMBED_CFG）；仅内嵌版（ReleaseEmbed）为 true。
        /// </summary>
        public static readonly bool HasEmbeddedDefault =
#if NO_EMBED_CFG
            false;
#else
            true;
#endif

        /// <summary>
        /// 纯内嵌版（ReleaseEmbedOnly，csproj 定义 EMBED_CFG_ONLY）为 true：
        /// 配置只读 exe 内嵌资源，外部 MDRegUI.cfg 存在也一律忽略（不读、不解析）。
        /// </summary>
        public static readonly bool IgnoresExternalConfig =
#if EMBED_CFG_ONLY
            true;
#else
            false;
#endif

        /// <summary>加载期致命错误：非空表示不得继续启动（目前仅标准版缺少外部 cfg 时产生）。</summary>
        public string FatalError { get; private set; }

        /// <summary>编译变体标识（诊断报告用）：standard / embedded / embedded-only。</summary>
        public static string BuildVariant
        {
            get
            {
#if EMBED_CFG_ONLY
                return "embedded-only";
#elif NO_EMBED_CFG
                return "standard";
#else
                return "embedded";
#endif
            }
        }

        /// <summary>配置来源（诊断报告用）：external / embedded / built-in。</summary>
        public string ConfigSource = "built-in";

        /// <summary>已加载配置文本的 SHA256（UTF-8 归一化，诊断报告用）；未加载成功时为空。</summary>
        public string ConfigHash = "";

        public static AppConfig Current { get; private set; }

        public List<string> Warnings { get; private set; }

        // ---- [General] ----
        public string Language = "auto";
        // 窗口初始尺寸（"宽x高"，默认 960x640）：布局下限 860x520 与屏幕工作区在运行时二次夹取。
        // 品牌长标题 / 自定义徽标的作者可放宽窗口，避免 TextTrimming 截断。
        public string WindowSize = "960x640";
        // 首次启动（MDRegUI.ini 尚无 Theme 记录）时的默认主题：Dark / Light。
        // 玩家切换主题后记入 MDRegUI.ini，以玩家选择为准（与 AutoBackup 的 UiState 优先语义一致）。
        public string DefaultTheme = "Dark";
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

        // ---- [General] 游戏目录定位：exe 放在游戏目录的子文件夹时，向上定位游戏本体 ----
        // 开关默认关闭（行为与上游一致：exe 所在目录即游戏目录）。
        // 开启后按 GameDir 相对 exe 解析出游戏根目录；留空默认 ".."（退一步到父目录）。
        public bool GameDirFromParent = false;
        public string GameDir = "..";

        // ---- [General] 自定义图像（默认关闭：EnableCustomImages=false 时使用程序内置图标）----
        // 路径可为相对 exe 目录或绝对路径；留空 / 文件不存在 / 无法加载时回退内置图并在日志警告。
        public bool EnableCustomImages = false;
        public string CustomAppIcon = "";      // 替换 icon.ico（窗口图标）
        public string CustomBannerImage = "";  // 替换 soviet.png（顶栏徽标）

        // ---- [General] 诊断报告：是否附「生效配置快照」----
        // 默认 false：快照含本机路径（GameDir/BackupDir 等），分享报告前应自知；
        // 分发整合包排障时可在自己的 cfg 里设为 true。
        public bool DiagReportIncludeConfig = false;

        // ---- [Tasks] 默认勾选 ----
        public Dictionary<string, bool> TaskDefaults = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        // 任务显示/禁用控制（供分发者按需要裁剪任务清单）：
        //   EnableTaskTrimming 总开关：false 时忽略下面两个列表、恢复全部任务（默认 true=列表生效）。
        //   EnabledTasks  白名单：非空时只显示名单内任务；空/缺失=显示全部（默认）。
        //   DisabledTasks 黑名单：名单内任务仍显示但灰掉、不可勾选、执行时跳过。
        // 两个列表均为逗号分隔的任务 ID；未知 ID 由主窗口记警告。
        public bool EnableTaskTrimming = true;
        public List<string> EnabledTasks = new List<string>();
        public List<string> DisabledTasks = new List<string>();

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

        /// <summary>UserName 任务在无法从 Windows 用户名得到可用昵称时的兜底昵称；留空=内置 NewPlayer。</summary>
        public string DefaultUserName = "";

        /// <summary>
        /// InfectedExeCheck 的已知干净文件哈希白名单：文件名（不含路径，不区分大小写）→ 64 位十六进制 SHA256。
        /// </summary>
        public Dictionary<string, string> InfectedExeKnownGoodHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// RemoveObsoleteFiles 要删除的过时文件清单（相对游戏目录，逗号分隔）。
        /// 默认 wsock32.dll（上游行为）；显式留空=不删任何文件。合法性与越界校验见 ParseGameRelativePaths。
        /// </summary>
        public List<string> ObsoleteFiles = new List<string>(new string[] { "wsock32.dll" });

        /// <summary>
        /// FirewallSetting 额外添加例外的进程（相对游戏目录，逗号分隔），追加在固定四项之后。
        /// 用于自定义客户端 / 启动器文件名不在默认清单（Resources/clientdx|ogl|xna.exe）的 mod。
        /// </summary>
        public List<string> FirewallExtraExes = new List<string>();

        // ---- [Brand] 品牌定制（mod / 分发版用）----
        // 留空 = 使用内置四语本地化值（Strings.T），默认行为完全不变。
        // 非空 = 覆盖界面显示文本，且不随界面语言切换（mod 作者定义的固定品牌）。
        public string AppTitle = "";          // 顶栏大标题 + 日志/诊断报告标题
        public string WindowTitle = "";       // 窗口标题栏（可与 AppTitle 不同）
        public string AppSubtitle = "";
        public string AuthorDisplay = "";
        public string AppDisplayName = "";
        /// <summary>底部主页按钮的目标链接（仅 http/https；留空=内置仓库地址）。</summary>
        public string HomepageUrl = "";
        /// <summary>底部主页按钮的文字（留空=随语言的内置文字）。</summary>
        public string HomepageLabel = "";

        // ---- [Backup] ----
        public int RetentionRuns = 0;
        // 日志文件保留数（与 RetentionRuns 对称）：0=永久保留全部；N=仅保留最近 N 份日志。
        public int LogRetentionRuns = 0;
        // 备份批次根目录 / 日志目录。默认收拢到 exe 目录下的 RegDatas\Backup 与 RegDatas\Logs。
        // 可填相对路径（基于 exe 目录）或绝对路径；留空/非法时回退默认值。
        // 统一用正斜杠：Windows 与 .NET 均支持，避免反斜杠在跨平台/配置文件中的歧义。
        public string BackupDir = "RegDatas/Backup";
        public string LogDir = "RegDatas/Logs";
        // 执行任务前是否自动快照原始状态（注册表/文件），供"还原备份"撤销。默认 true（保持内置行为）。
        // 关闭后修改类任务仍会执行，但不产生备份、事后无法用"还原备份"撤销——界面有风险提示。
        public bool AutoBackup = true;
        // 执行任务后是否自动把日志落盘到日志目录。默认 true（保持内置行为）。
        public bool AutoSaveLog = true;

        public static void Load(string basePath)
        {
            var cfg = new AppConfig();
            cfg.Warnings = new List<string>();
            string path = Path.Combine(basePath, "MDRegUI.cfg");

            // 配置来源（三种编译变体，见 csproj 配置分类）：
            //   标准版（Release / Debug）    : 外部 MDRegUI.cfg 必须存在，缺失致命（NO_EMBED_CFG）；
            //   内嵌版（ReleaseEmbed）       : 外部优先，缺失回退 exe 内嵌默认值；
            //   纯内嵌版（ReleaseEmbedOnly） : 只读内嵌资源，外部文件存在也一律不读（EMBED_CFG_ONLY）。
            // 内嵌资源编译时打入（EmbeddedResource，清单资源名 MDRegUI.cfg），只读、不写盘。
            string text;
            Encoding detected;
#if EMBED_CFG_ONLY
            // 纯内嵌版：配置完全由发行固化在 exe 内，外部 MDRegUI.cfg 被忽略。
            if (!TryReadEmbeddedCfg(cfg, out text, out detected))
            {
                Current = cfg;
                return;
            }
            cfg.ConfigSource = "embedded";
            cfg.ConfigHash = ComputeHash(text);
            cfg.Warnings.Add("External MDRegUI.cfg is ignored by this build; using embedded default config.");
#else
            if (File.Exists(path))
            {
                // 用编码探测重载：玩家用记事本把 cfg 存成 ANSI/GBK 时，中文 GameName /
                // 自定义图片路径不再变成 U+FFFD 乱码。cfg 只读不写回，无副作用。
                // 读取失败（文件被占用 / 权限不足 / 磁盘错误）不得冒泡导致启动崩溃，
                // 记一条警告后回退全部内置默认值。
                try
                {
                    text = IniDocument.ReadFile(path, out detected);
                }
                catch (Exception ex)
                {
                    cfg.Warnings.Add("MDRegUI.cfg could not be read (" + ex.Message + "); using built-in defaults.");
                    Current = cfg;
                    return;
                }
                cfg.ConfigSource = "external";
                cfg.ConfigHash = ComputeHash(text);
            }
            else
            {
#if NO_EMBED_CFG
                // 标准版（Release / Debug，exe 内不含默认配置）：外部 MDRegUI.cfg 必须存在。
                // 缺失即致命——拒绝继续启动（App.OnStartup 弹窗并退出，退出码 2），
                // 不得回退内置字段默认值静默运行：那样用户编辑的外部 cfg 没被加载也无从察觉。
                cfg.FatalError = "MDRegUI.cfg is required beside the executable; this build has no embedded default.";
                Current = cfg;
                return;
#else
                if (!TryReadEmbeddedCfg(cfg, out text, out detected))
                {
                    Current = cfg;
                    return;
                }
                cfg.ConfigSource = "embedded";
                cfg.ConfigHash = ComputeHash(text);
                cfg.Warnings.Add("MDRegUI.cfg not found; using embedded default config (place MDRegUI.cfg beside the exe to customize).");
#endif
            }
#endif

            IniDocument ini;
            try
            {
                ini = IniDocument.Parse(text, detected);
            }
            catch (Exception ex)
            {
                cfg.Warnings.Add("MDRegUI.cfg could not be parsed (" + ex.Message + "); using built-in defaults.");
                Current = cfg;
                return;
            }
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

#if !NO_EMBED_CFG
        /// <summary>从 exe 内嵌清单资源读取默认配置文本（内嵌版 / 纯内嵌版共用）。
        /// 资源缺失或读取失败时记警告并返回 false（调用方回退内置字段默认值）。</summary>
        private static bool TryReadEmbeddedCfg(AppConfig cfg, out string text, out Encoding detected)
        {
            text = null;
            detected = null;
            Stream embedded = null;
            try
            {
                embedded = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedCfgName);
                if (embedded == null)
                {
                    cfg.Warnings.Add("MDRegUI.cfg not found and no embedded default; using built-in defaults.");
                    return false;
                }
                using (var ms = new MemoryStream())
                {
                    embedded.CopyTo(ms);
                    text = IniDocument.ReadBytes(ms.ToArray(), out detected);
                }
                return true;
            }
            catch (Exception ex)
            {
                cfg.Warnings.Add("Embedded default config could not be read (" + ex.Message + "); using built-in defaults.");
                return false;
            }
            finally
            {
                if (embedded != null) { embedded.Dispose(); }
            }
        }
#endif

        private static Dictionary<string, List<string>> BuildKnownKeys()
        {
            var known = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                { "Meta", new List<string> { "ConfigVersion" } },
                { "Brand", new List<string> { "AppTitle", "WindowTitle", "AppSubtitle", "AuthorDisplay", "AppDisplayName", "HomepageUrl", "HomepageLabel" } },
                {
                    "General", new List<string>
                    {
                        "Language", "WindowSize", "DefaultTheme", "GameName", "LauncherExeName", "GameExeName", "SecondaryGameExeName",
                        "GameConfigIniName", "RequireBlowfishRegistration", "CheckNonAsciiUsername",
                        "FirewallRulePrefix", "ShowSourceProject", "ShowAuthor", "ShowGitHubLink",
                        "GameDirFromParent", "GameDir",
                        "EnableCustomImages", "CustomAppIcon", "CustomBannerImage",
                        "DiagReportIncludeConfig",
                    }
                },
                {
                    "Tasks", new List<string>
                    {
                        "BasicInfo", "RuntimeComponent", "EncodingCheck", "PathCheck", "QRes", "FalsePositive",
                        "InfectedExeCheck", "DisinfectParite",
                        "SpeakerNum", "NetworkInterface", "DirectXRuntime",
                        "Ra2Reg", "CompatibilitySetting", "ForegroundLockTimeout", "DDrawDLL", "ProcessMitigation",
                        "FirewallSetting", "DefenderExclusion", "XboxGameBar",
                        "UserName", "Resolution", "Renderer", "ClientVolume", "RemoveObsoleteFiles", "RemoveZoneIdentifier",
                        // 裁剪控制键（非任务开关）
                        "EnableTaskTrimming", "EnabledTasks", "DisabledTasks",
                    }
                },
                {
                    "TaskParams", new List<string>
                    {
                        "MaxGameResolution", "FallbackGameResolution", "ForegroundLockTimeoutMs",
                        "CnCDDrawDllName", "CnCDDrawIniName", "ClientVolumeDefault",
                        "Ra2InstallPathExe", "YrInstallPathExe", "VulnerableAvExes",
                        "DefaultUserName", "InfectedExeKnownGoodHashes",
                        "ObsoleteFiles", "FirewallExtraExes",
                    }
                },
                { "Backup", new List<string> { "RetentionRuns", "LogRetentionRuns", "BackupDir", "LogDir", "AutoBackup", "AutoSaveLog" } },
            };
            return known;
        }

        private void Apply(string section, string key, string value)
        {
            string v = StripInlineComment(value);
            try
            {
                switch (section.ToLowerInvariant())
                {
                    case "meta":
                        // ConfigVersion=1 校验；其他版本号仅提示
                        if (v != "1") { Warnings.Add("ConfigVersion is not 1; the config may not be fully understood."); }
                        break;
                    case "brand":
                        // 品牌覆盖：空值 = 使用内置四语值（在 ViewModel 处理）。
                        // v 已剥行尾注释（空白+;/#）；品牌文本本身（中文/破折号等）原样保留。
                        switch (key.ToLowerInvariant())
                        {
                            case "apptitle": AppTitle = v; break;
                            case "windowtitle": WindowTitle = v; break;
                            case "appsubtitle": AppSubtitle = v; break;
                            case "authordisplay": AuthorDisplay = v; break;
                            case "appdisplayname": AppDisplayName = v; break;
                            case "homepageurl":
                                // 只接受绝对 http/https URL：避免配置成 file: / 自定义协议被 Process.Start 打开。
                                if (v.Length == 0) { HomepageUrl = ""; }
                                else
                                {
                                    Uri parsed;
                                    if (Uri.TryCreate(v, UriKind.Absolute, out parsed)
                                        && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps))
                                    { HomepageUrl = v; }
                                    else { Warnings.Add(string.Format("Invalid HomepageUrl '{0}' (must be an absolute http/https URL); default kept.", v)); }
                                }
                                break;
                            case "homepagelabel": HomepageLabel = v; break;
                        }
                        break;
                    case "general":
                        switch (key.ToLowerInvariant())
                        {
                            case "language": Language = v; break;
                            case "windowsize":
                                if (ScreenResolution.TryParse(v, out _)) { WindowSize = v; }
                                else { Warnings.Add(string.Format("Invalid WindowSize '{0}' (expected WxH); default kept.", v)); }
                                break;
                            case "defaulttheme":
                                if (string.Equals(v, "light", StringComparison.OrdinalIgnoreCase)) { DefaultTheme = "Light"; }
                                else if (string.Equals(v, "dark", StringComparison.OrdinalIgnoreCase)) { DefaultTheme = "Dark"; }
                                else { Warnings.Add(string.Format("Invalid DefaultTheme '{0}' (must be Dark or Light); default kept.", v)); }
                                break;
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
                            case "gamedirfromparent": GameDirFromParent = ParseBoolWarn(v, GameDirFromParent, key, section); break;
                            // 路径值用 StripPathComment：保留 '#'，仅剥离「空白+分号」行尾注释。
                            case "gamedir": GameDir = StripPathComment(value); break;
                            case "enablecustomimages": EnableCustomImages = ParseBoolWarn(v, EnableCustomImages, key, section); break;
                            // 路径值专用剥离：只认「空白+分号」为行尾注释。
                            // 不能用 StripInlineComment（它会把合法路径中的 '#' 当注释），
                            // 也不能原样 Trim（会把行尾注释算进路径导致文件找不到）。
                            case "customappicon": CustomAppIcon = StripPathComment(value); break;
                            case "custombannerimage": CustomBannerImage = StripPathComment(value); break;
                            case "diagreportincludeconfig": DiagReportIncludeConfig = ParseBoolWarn(v, DiagReportIncludeConfig, key, section); break;
                        }
                        break;
                    case "tasks":
                        if (key.Equals("EnableTaskTrimming", StringComparison.OrdinalIgnoreCase))
                        {
                            EnableTaskTrimming = ParseBoolWarn(v, EnableTaskTrimming, key, section);
                        }
                        else if (key.Equals("EnabledTasks", StringComparison.OrdinalIgnoreCase))
                        {
                            EnabledTasks = ParseIdList(value);
                        }
                        else if (key.Equals("DisabledTasks", StringComparison.OrdinalIgnoreCase))
                        {
                            DisabledTasks = ParseIdList(value);
                        }
                        else
                        {
                            TaskDefaults[key] = ParseBoolWarn(v, true, key, section);
                        }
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
                                // 列表用逗号分隔（';' 是 INI 注释符，不再兼作分隔符，从根源上消除歧义）：
                                //   VulnerableAvExes=cncnet5.dll,ares.dll ; 我的注释
                                // 先对整行剥离行尾注释，再按逗号拆分。为兼容旧版用分号分隔的 cfg，
                                // 仅当整行不含逗号时才回退按分号拆分。StripInlineComment 只在
                                // ";/# 前有空白"时剥离，故 "ares#1.dll" 这类文件名不受影响。
                                string avList = StripInlineComment(value);
                                char avSep = avList.Contains(",") ? ',' : ';';
                                VulnerableAvExes = avList.Split(new char[] { avSep }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
                                break;
                            case "defaultusername": DefaultUserName = v; break;
                            case "infectedexeknowngoodhashes":
                                ParseKnownGoodHashes(v);
                                break;
                            // 两个清单都只接受「游戏目录内的相对路径」：解析阶段就拒绝绝对路径 / 盘符 / '..' 越界，
                            // 非法条目逐条告警跳过（不静默忽略）。
                            case "obsoletefiles":
                                ObsoleteFiles = ParseGameRelativePaths(value, key, section);
                                break;
                            case "firewallextraexes":
                                FirewallExtraExes = ParseGameRelativePaths(value, key, section);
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
                        else if (key.Equals("LogRetentionRuns", StringComparison.OrdinalIgnoreCase))
                        {
                            int logRetention;
                            if (int.TryParse(v, out logRetention) && logRetention >= 0) { LogRetentionRuns = logRetention; }
                            else { Warnings.Add(string.Format("Invalid LogRetentionRuns '{0}' (must be >= 0); default kept.", v)); }
                        }
                        // 路径值用 StripPathComment：只认「空白+分号」行尾注释，保留路径中的 '#'。
                        else if (key.Equals("BackupDir", StringComparison.OrdinalIgnoreCase)) BackupDir = StripPathComment(value);
                        else if (key.Equals("LogDir", StringComparison.OrdinalIgnoreCase)) LogDir = StripPathComment(value);
                        else if (key.Equals("AutoBackup", StringComparison.OrdinalIgnoreCase)) AutoBackup = ParseBoolWarn(v, AutoBackup, key, section);
                        else if (key.Equals("AutoSaveLog", StringComparison.OrdinalIgnoreCase)) AutoSaveLog = ParseBoolWarn(v, AutoSaveLog, key, section);
                        break;
                }
            }
            catch (Exception)
            {
                Warnings.Add(string.Format("Invalid value '{0}' for '{1}' in [{2}]; default kept.", v, key, section));
            }
        }

        /// <summary>配置文本指纹（UTF-8 归一化 SHA256），用于诊断报告标注与问题比对。</summary>
        private static string ComputeHash(string text)
        {
            try
            {
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                    var sb = new StringBuilder(hash.Length * 2);
                    foreach (byte b in hash) { sb.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)); }
                    return sb.ToString();
                }
            }
            catch (Exception) { return ""; }
        }

        /// <summary>
        /// 解析「游戏目录内的相对路径」清单（逗号分隔，用于 ObsoleteFiles / FirewallExtraExes）。
        /// 拒绝：绝对路径、盘符/冒号、'..' 越界、含引号或通配/重定向符、控制字符；非法条目逐条告警并跳过。
        /// 反斜杠归一为正斜杠，去重（不区分大小写）。清理类任务不得经由配置越出游戏目录。
        /// </summary>
        private List<string> ParseGameRelativePaths(string value, string key, string section)
        {
            string body = StripInlineComment(value);
            var list = new List<string>();
            if (body.Length == 0) { return list; }
            foreach (string raw in body.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string entry = raw.Trim().Replace('\\', '/');
                if (entry.Length == 0) { continue; }
                bool bad = entry.IndexOf(':') >= 0
                    || entry.StartsWith("/", StringComparison.Ordinal)
                    || entry.IndexOfAny(Path.GetInvalidPathChars()) >= 0
                    || entry.IndexOfAny(new char[] { '"', '\'', '<', '>', '|', '*', '?' }) >= 0
                    || entry.Any(c => c < 0x20)
                    || entry.Split('/').Any(seg => seg == "..");
                if (bad)
                {
                    Warnings.Add(string.Format(
                        "Invalid {0} entry '{1}' (must be a relative path inside the game folder); entry skipped.",
                        key, raw.Trim()));
                    continue;
                }
                if (!list.Contains(entry, StringComparer.OrdinalIgnoreCase)) { list.Add(entry); }
            }
            return list;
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

        /// <summary>
        /// 剥离行尾内联注释，例如 "false   ; 说明" → "false"。
        /// 仅当 ; 或 # 前面是空白字符时才视为注释起始，避免误伤
        /// VulnerableAvExes=cncnet5.dll;ares.dll 这类无空白的分号分隔列表值。
        /// 行首注释由 IniDocument.Parse 负责，这里只处理「值后」注释。
        /// </summary>
        private static string StripInlineComment(string value)
        {
            if (value == null) { return ""; }
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if ((c == ';' || c == '#') && i > 0 && char.IsWhiteSpace(value[i - 1]))
                {
                    return value.Substring(0, i).Trim();
                }
            }
            return value.Trim();
        }

        /// <summary>
        /// 路径值专用：仅把「空白 + 分号 ;」视为行尾注释并剥离。
        /// Windows 路径中分号非法（可作可靠分隔），但 '#' 合法（目录名可含 #），
        /// 故不能复用 StripInlineComment（后者会误伤 '#'）。
        /// </summary>
        private static string StripPathComment(string value)
        {
            if (value == null) { return ""; }
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == ';' && i > 0 && char.IsWhiteSpace(value[i - 1]))
                {
                    return value.Substring(0, i).Trim();
                }
            }
            return value.Trim();
        }

        /// <summary>解析逗号分隔的任务 ID 列表：先剥行尾注释，再按逗号拆分、去空白、过滤空项。</summary>
        private static List<string> ParseIdList(string value)
        {
            string body = StripInlineComment(value);
            return body.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>任务是否应显示：白名单为空=全部显示；否则仅显示名单内任务。</summary>
        public bool IsTaskVisible(string taskId)
        {
            // 总开关关闭 = 裁剪功能整体停用，恢复全部任务。
            if (!EnableTaskTrimming) { return true; }
            return EnabledTasks.Count == 0 || EnabledTasks.Contains(taskId, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>任务是否被禁用：在黑名单内即为禁用（显示但灰掉、不可勾选、执行跳过）。</summary>
        public bool IsTaskDisabled(string taskId)
        {
            if (!EnableTaskTrimming) { return false; }
            return DisabledTasks.Contains(taskId, StringComparer.OrdinalIgnoreCase);
        }

        // 带告警版本：不静默忽略无法识别的布尔值，与未知键的告警策略一致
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

        // 解析失败时抛出 FormatException，由 Apply 的 catch 统一记录警告并保留默认值，
        // 与 MaxGameResolution 等项的「非法值告警」承诺一致，不再静默忽略非法配置。
        private static bool ParseBool(string v, bool fallback)
        {
            bool b;
            if (bool.TryParse(v, out b)) { return b; }
            if (v == "1") { return true; }
            if (v == "0") { return false; }
            throw new FormatException("Invalid boolean value.");
        }

        private static int ParseInt(string v, int fallback)
        {
            int i;
            if (int.TryParse(v, out i)) { return i; }
            throw new FormatException("Invalid integer value.");
        }

        private static double ParseDouble(string v, double fallback)
        {
            double d;
            if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d)) { return d; }
            throw new FormatException("Invalid double value.");
        }

        // 默认关闭的任务：排除整个游戏目录会让实时防护不再扫描其中文件，
        // 感染型病毒（Sality / Jadtre 等）会寄生 exe，故默认不替玩家勾选。
        // 仅当 cfg 未显式配置该项时生效；玩家在 [Tasks] 显式写 true 仍可开启。
        private static readonly HashSet<string> DefaultOffTasks = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DefenderExclusion",
        };

        public bool GetTaskDefault(string taskId)
        {
            bool value;
            if (TaskDefaults.TryGetValue(taskId, out value)) { return value; }
            if (DefaultOffTasks.Contains(taskId)) { return false; }
            return true; // 与上游行为一致：其余任务默认全开
        }

        /// <summary>
        /// 解析备份批次根目录：配置为空/非法时回退 basePath\Backup。
        /// 相对路径基于 exe 目录(basePath)，绝对路径原样使用。
        /// </summary>
        public string ResolveBackupRoot(string basePath)
        {
            return ResolveDir(basePath, BackupDir, "RegDatas/Backup");
        }

        /// <summary>解析日志目录：配置为空/非法时回退 basePath/RegDatas/Logs。</summary>
        public string ResolveLogDir(string basePath)
        {
            return ResolveDir(basePath, LogDir, "RegDatas/Logs");
        }

        /// <summary>
        /// 日志/诊断文件名前缀（单一事实源）：取品牌短名 AppDisplayName，
        /// 清洗掉 Windows 文件名非法字符与空格；空/全非法时回退 "MDRegUI"。
        /// 文件名生成（MainWindowViewModel）与清理识别（CleanupService）必须共用此方法，
        /// 避免两处重复实现将来分叉导致"新日志无法清理"。
        /// </summary>
        public string GetFilePrefix()
        {
            string raw = AppDisplayName;
            if (string.IsNullOrWhiteSpace(raw)) { return "MDRegUI"; }
            string safe = new string(raw.Where(c => !Path.GetInvalidFileNameChars().Contains(c) && c != ' ').ToArray()).Trim();
            return safe.Length == 0 ? "MDRegUI" : safe;
        }

        /// <summary>
        /// 解析游戏根目录：开关关闭时就是 exe 所在目录(basePath)；
        /// 开启时按 GameDir 相对 exe 解析（".."退一步、"../.."退两步，也接受反斜杠或绝对路径）；
        /// 配置为空/非法时回退到 basePath 的父目录（退一步）。
        /// </summary>
        public string ResolveGameDir(string basePath)
        {
            if (!GameDirFromParent) { return basePath; }
            try
            {
                string p = string.IsNullOrWhiteSpace(GameDir) ? ".." : GameDir.Trim();
                // 兼容玩家写反斜杠 "..\\.."：统一成正斜杠再交给 Path 处理。
                p = p.Replace('\\', '/');
                if (Path.IsPathRooted(p)) { return Path.GetFullPath(p); }
                return Path.GetFullPath(Path.Combine(basePath, p));
            }
            catch (Exception)
            {
                return Directory.GetParent(basePath) != null ? Directory.GetParent(basePath).FullName : basePath;
            }
        }

        private static string ResolveDir(string basePath, string configured, string fallbackName)
        {
            if (string.IsNullOrWhiteSpace(configured)) { return Path.Combine(basePath, fallbackName); }
            try
            {
                string p = configured.Trim();
                // 拒绝含非法路径字符的配置，避免后续目录操作抛异常。
                if (p.IndexOfAny(Path.GetInvalidPathChars()) >= 0) { return Path.Combine(basePath, fallbackName); }
                return Path.IsPathRooted(p) ? Path.GetFullPath(p) : Path.GetFullPath(Path.Combine(basePath, p));
            }
            catch (Exception)
            {
                return Path.Combine(basePath, fallbackName);
            }
        }
    }
}
