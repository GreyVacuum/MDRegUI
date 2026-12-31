using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using MDRegUI.Backup;
using MDRegUI.Config;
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
            this.InitLanguageCombo();
            this.ApplyLanguage();
            this.viewModel.ApplyRetentionOnStartup();
            this.viewModel.ReportConfigWarnings();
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
            this.Title = this.viewModel.WindowHeader.Length > 0
                ? this.viewModel.AppTitle + " — " + this.viewModel.WindowHeader
                : this.viewModel.AppTitle;
        }

        // ---- 语言下拉框 ----
        private void InitLanguageCombo()
        {
            this.CmbLanguage.Items.Clear();
            this.CmbLanguage.Items.Add(Strings.SimplifiedChinese);
            this.CmbLanguage.Items.Add(Strings.TraditionalChinese);
            this.CmbLanguage.Items.Add(Strings.English);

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
        private void BtnTheme_Click(object sender, RoutedEventArgs e)
        {
            this.viewModel.ThemeCommand.Execute(null);
            this.UpdateThemeButton();
        }

        private void UpdateThemeButton()
        {
            this.BtnTheme.Content = ThemeManager.Current == ThemeManager.Light ? "☀" : "☾";
        }

        // ---- 语言相关标签刷新 ----
        private void ApplyLanguage()
        {
            this.LblTitle.Text = this.viewModel.AppTitle;
            this.LblSubtitle.Text = this.viewModel.AppSubtitle;
            this.LblAuthor.Text = this.viewModel.AuthorDisplay;
            this.LblAuthor.Visibility = this.viewModel.ShowAuthor ? Visibility.Visible : Visibility.Collapsed;
            this.LblTaskList.Text = Strings.F("TaskListHeader", this.viewModel.Tasks.Count);
            this.LblSelectAll.Text = Strings.T("SelectAll");
            this.ChkSelectAll.ToolTip = Strings.T("SelectAllTip");
            this.LblLog.Text = Strings.T("LogHeader");
            this.LblLogHint.Text = Strings.T("LogHint");
            this.LblHint.Text = Strings.T("HintHover");
            this.BtnSaveLog.Content = Strings.T("BtnSaveLog");
            this.BtnRun.Content = this.viewModel.RunButtonText;
            this.BtnRestore.Content = Strings.T("BtnRestore");
            this.LblGitHub.Text = Strings.T("BtnGitHub");
            this.BtnGitHub.Visibility = this.viewModel.ShowGitHubLink ? Visibility.Visible : Visibility.Collapsed;
            this.BtnTheme.ToolTip = Strings.T("ThemeTooltip");
            this.CmbLanguage.ToolTip = Strings.T("LangTooltip");
            this.UpdateTitle();
            this.UpdateThemeButton();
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
                : ConfirmDialog.Show(this, modifying);
            if (!confirmed) { return; }
            this.viewModel.Run();
        }

        // ---- 还原备份：打开还原对话框（可选择、逐项还原） ----
        private void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            if (this.viewModel.IsRunning) { return; }
            RestoreDialog.Show(this, this.basePath);
        }
    }
}
