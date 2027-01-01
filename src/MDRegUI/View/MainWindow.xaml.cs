using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using MDRegUI.Backup;
using MDRegUI.Config;
using MDRegUI.Infrastructure;
using MDRegUI.Localization;
using MDRegUI.ViewModel;

namespace MDRegUI.View
{
    /// <summary>
    /// 主窗口：布局严格按已确认设计稿（顶栏徽章+主题/语言切换+署名、
    /// 左任务清单三组、右日志、备份摘要条、底部按钮栏+独立说明行）。
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel viewModel;
        private readonly string basePath;

        /// <summary>供 /silent 静默模式复用同一实例（App 直接操作勾选并执行）。</summary>
        public MainWindowViewModel ViewModelForSilent { get { return this.viewModel; } }

        public MainWindow(string basePath, string gameDir)
        {
            this.basePath = basePath;
            this.viewModel = new MainWindowViewModel(basePath, gameDir);
            this.DataContext = this.viewModel;
            this.viewModel.PropertyChanged += this.ViewModel_PropertyChanged;
            InitializeComponent();
            this.ApplyConfiguredWindowSize();
            this.InitLanguageCombo();
            this.ApplyLanguage();
            this.ApplyCustomImages();
            this.viewModel.ApplyRetentionOnStartup();
            this.viewModel.ReportConfigWarnings();
        }

        /// <summary>
        /// 应用 cfg [General] WindowSize（"宽x高"）：下限夹到布局最小尺寸（XAML MinWidth/MinHeight），
        /// 上限夹到屏幕工作区，避免作者配置过大导致窗口超出屏幕不可操作。
        /// </summary>
        private void ApplyConfiguredWindowSize()
        {
            ScreenResolution size;
            if (!ScreenResolution.TryParse(AppConfig.Current.WindowSize, out size)) { return; }
            double w = Math.Max(this.MinWidth, size.Width);
            double h = Math.Max(this.MinHeight, size.Height);
            double areaW = SystemParameters.WorkArea.Width;
            double areaH = SystemParameters.WorkArea.Height;
            if (areaW > 0) { w = Math.Min(w, Math.Max(this.MinWidth, areaW)); }
            if (areaH > 0) { h = Math.Min(h, Math.Max(this.MinHeight, areaH)); }
            this.Width = w;
            this.Height = h;
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "IsRunning")
            {
                // 执行中标题栏显示剩余任务数（由 WindowHeader 承担）
                this.UpdateTitle();
            }
            if (e.PropertyName == "RunButtonText")
            {
                this.BtnRun.Content = this.viewModel.RunButtonText;
            }
        }

        private void UpdateTitle()
        {
            // 标题栏用 WindowTitle（cfg [Brand] WindowTitle 可与 AppTitle 不同；留空=同 AppTitle）
            this.Title = this.viewModel.WindowHeader.Length > 0
                ? this.viewModel.WindowTitle + " — " + this.viewModel.WindowHeader
                : this.viewModel.WindowTitle;
        }

        // ---- 语言下拉框 ----
        private void InitLanguageCombo()
        {
            this.CmbLanguage.Items.Clear();
            this.CmbLanguage.Items.Add(Strings.SimplifiedChinese);
            this.CmbLanguage.Items.Add(Strings.TraditionalChinese);
            this.CmbLanguage.Items.Add(Strings.English);
            this.CmbLanguage.Items.Add(Strings.Russian);

            string stored = UiState.Current.Language;
            this.CmbLanguage.SelectedItem = string.IsNullOrEmpty(stored) || stored == "auto"
                ? Strings.CurrentLanguage   // auto → 显示当前生效语言
                : stored;
        }

        private void CmbLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (this.CmbLanguage.SelectedItem == null) { return; }
            string lang = this.CmbLanguage.SelectedItem.ToString();
            if (lang == Strings.CurrentLanguage) { this.ApplyLanguage(); return; }
            this.viewModel.ChangeLanguage(lang);
            this.ApplyLanguage();
        }

        // ---- 主题切换 ----
        private void LblSourceProject_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            this.viewModel.SourceProjectCommand.Execute(null);
        }

        private void BtnTheme_Click(object sender, RoutedEventArgs e)
        {
            this.viewModel.ThemeCommand.Execute(null);
            this.UpdateThemeButton();
        }

        private void UpdateThemeButton()
        {
            // 图标由主题资源 ImgThemeIcon 驱动（DynamicResource 自动随主题切换）：
            // 深色主题显示太阳（点击切亮色），浅色主题显示月亮（点击切暗色）。
            // 这里不再改 Content，避免覆盖 XAML 里的 Image。
        }

        // ---- 语言相关标签刷新 ----
        private void ApplyLanguage()
        {
            this.LblTitle.Text = this.viewModel.AppTitle;
            this.LblSubtitle.Text = this.viewModel.AppSubtitle;
            this.LblAuthor.Text = this.viewModel.AuthorDisplay;
            this.LblAuthor.Visibility = this.viewModel.ShowAuthor ? Visibility.Visible : Visibility.Collapsed;
            this.LblSourceProject.Text = Strings.T("SourceProjectLink");
            this.LblSourceProject.Visibility = this.viewModel.ShowSourceProject ? Visibility.Visible : Visibility.Collapsed;
            this.LblTaskList.Text = Strings.F("TaskListHeader", this.viewModel.Tasks.Count);
            this.LblSelectAll.Text = Strings.T("SelectAll");
            this.ChkSelectAll.ToolTip = Strings.T("SelectAllTip");
            this.LblLog.Text = Strings.T("LogHeader");
            this.LblLogHint.Text = Strings.T("LogHint");
            this.LblHint.Text = Strings.T("HintHover");
            this.LblAutoBackup.Text = Strings.T("AutoBackup");
            this.ChkAutoBackup.ToolTip = Strings.T("AutoBackupTip");
            this.LblAutoSaveLog.Text = Strings.T("AutoSaveLog");
            this.BtnSaveLog.Content = Strings.T("BtnSaveLog");
            this.BtnDiag.Content = Strings.T("BtnDiag");
            this.BtnCleanup.Content = Strings.T("BtnCleanup");
            this.BtnRun.Content = this.viewModel.RunButtonText;
            this.BtnRestore.Content = Strings.T("BtnRestore");
            this.LblGitHub.Text = this.viewModel.GitHubLabel;
            this.BtnGitHub.Visibility = this.viewModel.ShowGitHubLink ? Visibility.Visible : Visibility.Collapsed;
            this.BtnTheme.ToolTip = Strings.T("ThemeTooltip");
            this.CmbLanguage.ToolTip = Strings.T("LangTooltip");
            this.UpdateTitle();
            this.UpdateThemeButton();
        }

        // ---- 自定义图像：cfg EnableCustomImages=true 时替换应用图标与顶栏徽标 ----
        /// <summary>
        /// 按 cfg 配置替换「应用程序图标」与「顶栏徽标」。
        /// 默认关闭时保持 XAML 内置图（icon.ico 医生图标 / soviet.png 苏联徽标）不变。
        /// 路径可为相对 exe 目录或绝对路径；文件缺失 / 解码失败时回退内置图并记警告。
        /// </summary>
        private void ApplyCustomImages()
        {
            var cfg = AppConfig.Current;
            if (cfg == null || !cfg.EnableCustomImages) { return; }

            // 应用图标（窗口标题栏 / 任务栏）
            if (!string.IsNullOrWhiteSpace(cfg.CustomAppIcon))
            {
                BitmapImage icon = TryLoadImage(cfg.CustomAppIcon, "CustomAppIcon");
                if (icon != null) { this.Icon = icon; }
            }

            // 顶栏徽标（原苏联位置）
            if (!string.IsNullOrWhiteSpace(cfg.CustomBannerImage))
            {
                BitmapImage banner = TryLoadImage(cfg.CustomBannerImage, "CustomBannerImage");
                if (banner != null) { this.ImgBanner.Source = banner; }
            }
        }

        /// <summary>
        /// 加载单张图片：相对路径基于 exe 目录；失败时记录 cfg 警告并返回 null（保留内置图）。
        /// 使用 OnLoad 缓存选项，加载完成后立即释放文件句柄，避免自定义图片文件被进程锁定。
        /// </summary>
        private BitmapImage TryLoadImage(string configuredPath, string keyName)
        {
            string full = configuredPath.Trim();
            if (!Path.IsPathRooted(full)) { full = Path.Combine(this.basePath, full); }
            if (!File.Exists(full))
            {
                AppConfig.Current.Warnings.Add(string.Format(
                    "Custom image '{0}' file not found ('{1}'); built-in image kept.", keyName, full));
                return null;
            }
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(full, UriKind.Absolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze(); // 跨线程安全，且不再绑定源文件
                return bmp;
            }
            catch (Exception ex)
            {
                AppConfig.Current.Warnings.Add(string.Format(
                    "Custom image '{0}' could not be loaded ('{1}'): {2}; built-in image kept.",
                    keyName, full, ex.Message));
                return null;
            }
        }

        // ---- 开始执行：先弹确认对话框（列出所有修改类任务），确认后才执行 ----
        private void BtnRun_Click(object sender, RoutedEventArgs e)
        {
            if (this.viewModel.IsRunning) { return; }
            if (this.viewModel.GetCheckedCount() == 0)
            {
                MessageBox.Show(this, Strings.T("NoTaskSelected"), Strings.T("ConfirmTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var modifying = this.viewModel.GetModifyingChecked();
            bool confirmed = modifying.Count == 0
                ? MessageBox.Show(this,
                    Strings.F("ConfirmIntro", this.viewModel.GetCheckedCount(), 0),
                    Strings.T("ConfirmTitle"), MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK
                : ConfirmDialog.Show(this, modifying, this.viewModel.GetCheckedCount());
            if (!confirmed) { return; }
            this.viewModel.Run();
        }

        // ---- 还原备份：打开还原对话框（可选择、逐项还原） ----
        private void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            if (this.viewModel.IsRunning) { return; }
            RestoreDialog.Show(this, this.basePath);
        }

        // ---- 清理备份与日志：打开清理对话框（可选择、二次确认） ----
        private void BtnCleanup_Click(object sender, RoutedEventArgs e)
        {
            if (this.viewModel.IsRunning) { return; }
            CleanupDialog.Show(this, this.basePath);
        }
    }
}
