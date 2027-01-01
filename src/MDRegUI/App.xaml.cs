using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using MDRegUI.Config;
using MDRegUI.Localization;
using MDRegUI.ViewModel;
using MDRegUI.ViewModel.Tasks;
using MDRegUI.View;

namespace MDRegUI
{
    /// <summary>
    /// 应用入口（P5）：单实例互斥、未捕获异常兜底转存日志、
    /// 配置/状态加载、游戏目录校验、/silent 静默模式。
    /// </summary>
    public partial class App : Application
    {
        private static Mutex singleInstanceMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // P5：未捕获异常兜底
            DispatcherUnhandledException += (s, args) =>
            {
                DumpCrashLog(args.Exception);
                args.Handled = true;
                MessageBox.Show(args.Exception.Message, "MDRegUI", MessageBoxButton.OK, MessageBoxImage.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                DumpCrashLog(args.ExceptionObject as Exception);
            };

            string basePath = AppDomain.CurrentDomain.SetupInformation.ApplicationBase;

            // P5：单实例互斥。名称由路径的确定性哈希生成。
            // 注：Mutex 构造函数不会抛 AbandonedMutexException（废弃互斥体只在 WaitOne 时抛出）；
            // 崩溃残留的互斥体在进程死亡后已被操作系统回收，此处构造必然 createdNew=true，
            // createdNew=false 仅表示另一实例仍在运行——两种情况均无需 try/catch。
            bool createdNew;
            string mutexName = "MDRegUI_SingleInstance_" + GetPathToken(basePath);
            singleInstanceMutex = new Mutex(true, mutexName, out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(Strings.T("SingleInstance"), "MDRegUI", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            // 配置加载（MDRegUI.cfg，缺失时全内置默认值）
            AppConfig.Load(basePath);
            UiState.Load(basePath);

            // 语言：cfg Language=auto → 跟随系统；UiState 记忆优先（UI 手动切换）
            if (UiState.Current.Language != null && UiState.Current.Language != "auto")
            {
                Strings.SetLanguage(UiState.Current.Language);
            }
            else
            {
                Strings.SetLanguageAuto(AppConfig.Current.Language);
            }

            bool silent = ContainsSilent(e.Args);

            // 标准版（无内嵌默认配置）缺少外部 MDRegUI.cfg 时拒绝启动：
            // 交互模式弹窗提示；静默模式不弹窗、写日志后退出。退出码 2 便于安装脚本区分。
            if (!string.IsNullOrEmpty(AppConfig.Current.FatalError))
            {
                if (!silent)
                {
                    MessageBox.Show(
                        Strings.F("ConfigRequiredMsg", Path.Combine(basePath, AppConfig.EmbeddedCfgName)),
                        Strings.T("ConfigRequiredTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    try
                    {
                        string logsDir = Path.Combine(basePath, "Logs");
                        Directory.CreateDirectory(logsDir);
                        File.WriteAllText(Path.Combine(logsDir, "MDRegUI-config-required.log"),
                            AppConfig.Current.FatalError + " (base: " + basePath + ")\r\n");
                    }
                    catch (Exception) { }
                }
                Shutdown(2);
                return;
            }

            // 自保护：启动时对本程序自身 exe 做感染检测（与 InfectedExeCheck 同一套结构特征）。
            // 被感染的本程序一旦运行即成为文件感染型病毒的传播源，必须拒绝启动；
            // 静默模式不弹窗，写检查报告到 Logs\ 后直接退出。
            if (DetectSelfInfection(basePath, silent))
            {
                Shutdown();
                return;
            }

            // 主题：玩家切换过（MDRegUI.ini 有 Theme 记录）以玩家为准；
            // 首次启动无记录时采用 cfg [General] DefaultTheme（分发作者可定浅色默认）。
            if (!UiState.Current.HasTheme)
            {
                UiState.Current.Theme = AppConfig.Current.DefaultTheme;
            }
            ThemeManager.Apply(UiState.Current.Theme);

            // 游戏目录校验：默认 exe 所在目录即游戏目录；若 cfg 开启 GameDirFromParent，
            // 则按 GameDir 相对 exe 定位游戏本体（exe 放在游戏子文件夹时的场景）。
            // 注意 basePath 仍是 exe 目录——备份/日志/配置始终在 exe 旁，不随游戏目录移动。
            string gameDir = AppConfig.Current.ResolveGameDir(basePath);
            string missing;
            if (!CheckGameDirectory(gameDir, out missing))
            {
                MessageBox.Show(Strings.F("NotInGameDirMsg", AppConfig.Current.GameName, missing),
                    Strings.T("NotInGameDirTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
                return;
            }

            // /silent 静默模式（P2）：全 cfg 默认任务 + 自动备份 + 日志自动落盘，无 UI
            var window = new MainWindow(basePath, gameDir);
            if (silent)
            {
                window.Show();
                window.Hide(); // 无交互：窗口隐藏，仅保留消息循环
                RunSilent(window, basePath);
            }
            else
            {
                window.Show();
            }
        }

        /// <summary>自保护：检测本程序 exe 是否携带文件感染型病毒（Parite）结构特征。
        /// 返回 true 表示已拒绝运行（交互模式已弹窗 / 静默模式已写报告）。
        /// 交互模式下若为 Parite 感染且全部修复闸门通过，提供自修复选项：
        /// 感染文件重命名为备份（Windows 允许重命名运行中的 exe），修复字节写回原路径。
        /// 自身读取或解析失败时放行——不构成传播路径，且与下游任务
        /// 「只拒绝确定的风险，失败不臆断」的策略一致。</summary>
        private static bool DetectSelfInfection(string basePath, bool silent)
        {
            try
            {
                string selfExe = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe)) { return false; }
                PeInfo selfPe = PeInspector.Parse(File.ReadAllBytes(selfExe));
                if (selfPe == null) { return false; }
                var findings = PeInspector.FindInfections(selfPe);
                if (findings.Count == 0) { return false; }

                var detail = new StringBuilder();
                bool parite = false;
                foreach (PeInfectionFinding f in findings)
                {
                    string section = string.IsNullOrEmpty(f.SectionName) ? "?" : f.SectionName;
                    detail.AppendLine("- " + Strings.F(KindKey(f.Kind), section));
                    if (f.Kind == PeInfectionFindingKind.PariteStructure
                        || f.Kind == PeInfectionFindingKind.PariteIatHijack) { parite = true; }
                }
                string refuseText = Strings.F("SelfInfectedMsg", selfExe, detail.ToString().TrimEnd());

                if (silent)
                {
                    // 静默模式（非交互）：不擅自修改自身文件——写检查报告后直接退出
                    try
                    {
                        string logsDir = Path.Combine(basePath, "Logs");
                        Directory.CreateDirectory(logsDir);
                        File.WriteAllText(Path.Combine(logsDir, "MDRegUI-selfcheck-"
                            + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md"),
                            "# MDRegUI self-check: infection detected, run refused\n\n```\n"
                            + selfExe + "\n" + detail + "```");
                    }
                    catch (Exception) { }
                    return true;
                }

                // 交互模式：Parite 结构齐全时，用与 DisinfectParite 任务同一引擎尝试修复
                DisinfectResult repair = parite ? PariteDisinfector.Repair(selfPe) : null;
                if (repair == null || !repair.Success)
                {
                    // 无法自修复（非 Parite / 任一闸门拒绝）→ 维持拒绝行为，附失败原因
                    string why = repair != null ? repair.FailureReason : Strings.T("SelfRepairNotParite");
                    MessageBox.Show(refuseText + "\n\n" + Strings.F("SelfRepairNotPossible", why),
                        Strings.T("SelfInfectedTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                    return true;
                }

                var choice = MessageBox.Show(
                    Strings.F("SelfRepairPromptMsg",
                        selfExe,
                        detail.ToString().TrimEnd(),
                        repair.OepRva.ToString("X", CultureInfo.InvariantCulture),
                        repair.RestoredImport1,
                        repair.RestoredImport2),
                    Strings.T("SelfInfectedTitle"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (choice != MessageBoxResult.Yes)
                {
                    MessageBox.Show(refuseText, Strings.T("SelfInfectedTitle"),
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return true;
                }

                string backupPath;
                string err;
                if (!SelfRepairWrite(selfExe, repair.Data, out backupPath, out err))
                {
                    MessageBox.Show(refuseText + "\n\n" + Strings.F("SelfRepairNotPossible", err),
                        Strings.T("SelfInfectedTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                    return true;
                }

                MessageBox.Show(Strings.F("SelfRepairedMsg", selfExe, backupPath),
                    Strings.T("SelfInfectedTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>自修复落盘（方案 A，写盘零风险次序）：先把修复字节写到临时文件并回读
        /// 逐字节比对；再把感染的本体重命名为带时间戳的 .infected-*.backup（保留证据与
        /// 回滚路径）；最后把临时文件挪到原路径。若放置失败则把备份移回原位回滚，
        /// 保证目录里始终存在本程序文件。返回 false 时 error 带原因。</summary>
        private static bool SelfRepairWrite(string selfExe, byte[] repaired, out string backupPath, out string error)
        {
            backupPath = null;
            error = null;
            string tempPath = selfExe + ".repaired.tmp";
            try
            {
                File.WriteAllBytes(tempPath, repaired);
                using (FileStream fs = File.OpenRead(tempPath))
                {
                    if (fs.Length != repaired.Length)
                    {
                        error = "repaired temp file size mismatch";
                        return false;
                    }
                    for (int i = 0; i < repaired.Length; i++)
                    {
                        if (fs.ReadByte() != repaired[i])
                        {
                            error = "repaired temp file content mismatch at offset " + i.ToString(CultureInfo.InvariantCulture);
                            return false;
                        }
                    }
                }

                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                backupPath = selfExe + ".infected-" + stamp + ".backup";
                try { File.Move(selfExe, backupPath); }
                catch (Exception ex) { backupPath = null; error = "cannot rename the running executable: " + ex.Message; return false; }

                try { File.Move(tempPath, selfExe); }
                catch (Exception ex)
                {
                    try { File.Move(backupPath, selfExe); backupPath = null; }
                    catch (Exception) { }
                    error = "cannot place the repaired executable: " + ex.Message;
                    return false;
                }
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
            finally { try { if (File.Exists(tempPath)) { File.Delete(tempPath); } } catch (Exception) { } }
        }

        private static string KindKey(PeInfectionFindingKind kind)
        {
            switch (kind)
            {
                case PeInfectionFindingKind.PariteStructure: return "SelfFinding_PariteStructure";
                case PeInfectionFindingKind.PariteIatHijack: return "SelfFinding_PariteIatHijack";
                default: return "SelfFinding_KnownVirusSection";
            }
        }

        /// <summary>路径的确定性 token：避免 string.GetHashCode 跨 CLR 版本差异，且不含路径非法字符。</summary>
        private static string GetPathToken(string path)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToLowerInvariant()));
                var sb = new StringBuilder();
                for (int i = 0; i < 8; i++) { sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture)); }
                return sb.ToString();
            }
        }

        private static bool ContainsSilent(string[] args)
        {
            foreach (string a in args)
            {
                if (string.Equals(a, "/silent", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(a, "-silent", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>P2：静默执行所有 cfg 默认勾选的任务，完成后退出。</summary>
        private static void RunSilent(MainWindow window, string basePath)
        {
            var vm = window.ViewModelForSilent;
            // 静默模式忽略勾选记忆，全部按 cfg 默认值；同时统计是否有任何任务被勾选。
            bool anyChecked = false;
            foreach (var t in vm.Tasks)
            {
                // 静默模式同样尊重禁用配置：被禁用的任务即使 cfg 默认勾选也不执行。
                t.IsChecked = t.IsEnabled && AppConfig.Current.GetTaskDefault(t.Id);
                anyChecked |= t.IsChecked;
            }

            // 零勾选修复：Run() 在 selected.Count==0 时提前返回，永远不会把 IsRunning
            // 置 true / false，因此下面的 PropertyChanged 订阅收不到信号会导致进程永久挂起，
            // 且不落盘日志。这里在订阅前先收尾退出，保证静默安装脚本不会卡死。
            if (!anyChecked)
            {
                Current.Shutdown();
                return;
            }

            System.ComponentModel.PropertyChangedEventHandler onProp = null;
            onProp = (s, e) =>
            {
                if (e.PropertyName == "IsRunning" && !vm.IsRunning)
                {
                    vm.PropertyChanged -= onProp;
                    Current.Shutdown(); // 日志已在 CompleteRun 中自动落盘
                }
            };
            vm.PropertyChanged += onProp;
            vm.Run();
            // 若 cfg 默认勾选为空，Run() 会直接返回而不触发 IsRunning 变化，须主动退出避免进程挂起
            if (!vm.IsRunning)
            {
                vm.PropertyChanged -= onProp;
                Current.Shutdown();
            }
        }

        /// <summary>游戏目录校验：任一必需 exe 存在即通过。</summary>
        private static bool CheckGameDirectory(string gameDir, out string missing)
        {
            foreach (string exe in new string[] {
                AppConfig.Current.GameExeName,
                AppConfig.Current.SecondaryGameExeName,
                AppConfig.Current.LauncherExeName })
            {
                if (File.Exists(Path.Combine(gameDir, exe))) { missing = null; return true; }
            }
            missing = AppConfig.Current.GameExeName;
            return false;
        }

        /// <summary>P5：崩溃信息转存 Logs\\，避免闪退无迹可查。</summary>
        private static void DumpCrashLog(Exception ex)
        {
            if (ex == null) { return; }
            try
            {
                string logsDir = AppConfig.Current.ResolveLogDir(AppDomain.CurrentDomain.SetupInformation.ApplicationBase);
                Directory.CreateDirectory(logsDir);
                string name = "MDRegUI-crash-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md";
                File.WriteAllText(Path.Combine(logsDir, name),
                    "# MDRegUI Crash Log\n\n```\n" + ex.ToString() + "\n```\n");
            }
            catch (Exception) { }
        }
    }
}
