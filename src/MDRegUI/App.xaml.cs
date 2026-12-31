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

            // P5：单实例互斥。名称由路径的确定性哈希生成；上一次进程崩溃留下的废弃互斥体
            // 会抛 AbandonedMutexException，此时当前线程已获得所有权，应正常启动而非崩溃。
            bool createdNew;
            string mutexName = "MDRegUI_SingleInstance_" + GetPathToken(basePath);
            try
            {
                singleInstanceMutex = new Mutex(true, mutexName, out createdNew);
            }
            catch (AbandonedMutexException)
            {
                createdNew = true;
            }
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

            // 游戏目录校验（与上游一致：exe 必须在游戏目录内）
            string gameDir = basePath;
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
            // 静默模式忽略勾选记忆，全部按 cfg 默认值
            foreach (var t in vm.Tasks) { t.IsChecked = AppConfig.Current.GetTaskDefault(t.Id); }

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
                string logsDir = Path.Combine(AppDomain.CurrentDomain.SetupInformation.ApplicationBase, "Logs");
                Directory.CreateDirectory(logsDir);
                string name = "MDRegUI-crash-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md";
                File.WriteAllText(Path.Combine(logsDir, name),
                    "# MDRegUI Crash Log\n\n```\n" + ex.ToString() + "\n```\n");
            }
            catch (Exception) { }
        }
    }
}
