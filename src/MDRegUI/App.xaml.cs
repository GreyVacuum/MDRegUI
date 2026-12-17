using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using MDRegUI.Config;
using MDRegUI.Localization;
using MDRegUI.ViewModel;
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

            // P5：单实例互斥
            bool createdNew;
            singleInstanceMutex = new Mutex(true, "MDRegUI_SingleInstance_" + basePath.GetHashCode().ToString("x8"), out createdNew);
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

            // 主题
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
            bool silent = ContainsSilent(e.Args);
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
