using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Input;
using MDRegUI.Backup;
using MDRegUI.Config;
using MDRegUI.Localization;
using MDRegUI.Mvvm;
using MDRegUI.ViewModel.Tasks;

namespace MDRegUI.ViewModel
{
    /// <summary>
    /// 主窗口 ViewModel：任务清单、执行编排（并行 TaskManager）、日志收集与导出、
    /// 自动落盘、备份摘要。对话框交互由 View 发起，通过本类提供的方法完成。
    /// </summary>
    public class MainWindowViewModel : Mvvm.ObservableObject
    {
        private readonly string basePath;
        private readonly string gameDir;
        private TaskManager mainTaskManager;
        private BackupStore currentBackup;
        private int lastBackupCount;
        private string lastBackupBatchName;
        private readonly List<string> autoSavedLogs = new List<string>();

        public ObservableCollection<TaskCheckItem> Tasks { get; private set; }
        public ObservableCollection<MessageItemViewModel> Messages { get; private set; }
        public ReadOnlyObservableCollection<MessageItemViewModel> MessagesView { get; private set; }
        public ObservableCollection<TaskGroupViewModel> TaskGroups { get; private set; }

        // 三个固定分组（顺序即 UI 顺序），供"每组全选"使用
        private static readonly TaskGroup[] GroupOrder = new[] { TaskGroup.Diagnostics, TaskGroup.Registry, TaskGroup.File };

        public MainWindowViewModel(string basePath, string gameDir)
        {
            this.basePath = basePath;
            this.gameDir = gameDir;

            this.Tasks = new ObservableCollection<TaskCheckItem>();
            this.Messages = new ObservableCollection<MessageItemViewModel>();
            this.MessagesView = new ReadOnlyObservableCollection<MessageItemViewModel>(this.Messages);

            // 先建三个分组，再把任务按组挂入（用于每组三态全选）
            this.TaskGroups = new ObservableCollection<TaskGroupViewModel>();
            foreach (var g in GroupOrder) { this.TaskGroups.Add(new TaskGroupViewModel(g)); }

            foreach (var def in TaskCatalog.All)
            {
                bool check = UiState.Current.HasTaskChecks
                    ? (UiState.Current.TaskChecks.ContainsKey(def.Id) ? UiState.Current.TaskChecks[def.Id] : AppConfig.Current.GetTaskDefault(def.Id))
                    : AppConfig.Current.GetTaskDefault(def.Id);
                var item = new TaskCheckItem { Definition = def, IsChecked = check };
                this.Tasks.Add(item);
                this.FindGroup(def.Group).Items.Add(item);
                // 单个任务勾选变化 → 联动本组三态 + 全局三态
                item.PropertyChanged += this.TaskItem_PropertyChanged;
            }

            this.RunCommand = new RelayCommand(this.Run, () => !this.IsRunning);
            this.SaveLogCommand = new RelayCommand(this.SaveLog, () => !this.IsRunning && this.Messages.Count > 0);
            this.GitHubCommand = new RelayCommand(this.OpenGitHub);
            this.ThemeCommand = new RelayCommand(this.ToggleTheme);
        }

        // ---- 绑定属性 ----
        private bool isRunning;
        public bool IsRunning
        {
            get { return this.isRunning; }
            private set { this.SetProperty(ref this.isRunning, value, "IsRunning"); OnPropertyChanged("RunButtonText"); OnPropertyChanged("WindowHeader"); }
        }

        public string RunButtonText
        {
            get { return this.IsRunning ? Strings.F("BtnRunRunning", this.mainTaskManager == null ? 0 : this.mainTaskManager.WaitCount) : Strings.T("BtnRun"); }
        }

        public string AppName { get { return Strings.T("AppDisplayName"); } }
        public string AppTitle { get { return Strings.T("AppNameFull"); } }
        public string AppSubtitle { get { return Strings.T("AppSubtitle"); } }
        public string AuthorDisplay { get { return Strings.T("AuthorDisplay"); } }
        public string WindowHeader { get { return this.IsRunning ? Strings.F("BtnRunRunning", this.mainTaskManager == null ? 0 : this.mainTaskManager.WaitCount) : ""; } }

        public bool ShowSourceProject { get { return AppConfig.Current.ShowSourceProject; } }
        public bool ShowAuthor { get { return AppConfig.Current.ShowAuthor; } }
        public bool ShowGitHubLink { get { return AppConfig.Current.ShowGitHubLink; } }

        private string backupSummary;
        public string BackupSummary
        {
            get { return this.backupSummary; }
            private set { this.SetProperty(ref this.backupSummary, value, "BackupSummary"); OnPropertyChanged("HasBackupSummary"); }
        }
        public bool HasBackupSummary { get { return !string.IsNullOrEmpty(this.backupSummary); } }

        public string RepoUri { get { return "https://github.com/GreyVacuum/MDRegUI"; } }

        public ICommand RunCommand { get; private set; }
        public ICommand SaveLogCommand { get; private set; }
        public ICommand GitHubCommand { get; private set; }
        public ICommand ThemeCommand { get; private set; }

        public void RefreshLanguage()
        {
            OnPropertyChanged("AppTitle");
            OnPropertyChanged("AppSubtitle");
            OnPropertyChanged("AuthorDisplay");
            OnPropertyChanged("RunButtonText");
            OnPropertyChanged("BackupSummary");
            foreach (var t in this.Tasks) { t.RefreshDisplay(); }
            foreach (var g in this.TaskGroups) { g.RefreshHeader(); }
            foreach (var m in this.Messages) { m.RefreshDisplay(); }
        }

        // ---- 配置校验警告（P1）----
        public void ReportConfigWarnings()
        {
            if (AppConfig.Current.Warnings.Count == 0) { return; }
            // 每条警告都用 ConfigWarnHeader 作为分组名，BuildLogMarkdown 会自动输出一次分组标题；
            // 不再额外插入一条空正文的同名标题（否则 UI 日志重复显示 N+1 次分组名）。
            foreach (string w in AppConfig.Current.Warnings)
            {
                this.AddMessage(Strings.F("ConfigWarnHeader", AppConfig.Current.Warnings.Count), MessageLevel.Warning,
                    Strings.F("CfgWarnItem", w));
            }
        }

        private void AddMessage(string category, MessageLevel level, string text)
        {
            this.Messages.Add(new MessageItemViewModel(category, level, text));
            CommandManager.InvalidateRequerySuggested();
        }

        // ---- 执行 ----
        /// <summary>勾选的任务里将修改电脑的项目（确认弹窗数据源）。</summary>
        public List<TaskCheckItem> GetModifyingChecked()
        {
            return this.Tasks.Where(t => t.IsChecked && t.Modifies).ToList();
        }

        public int GetCheckedCount()
        {
            return this.Tasks.Count(t => t.IsChecked);
        }

        private TaskGroupViewModel FindGroup(TaskGroup group)
        {
            foreach (var g in this.TaskGroups) { if (g.Group == group) { return g; } }
            return null;
        }

        private void TaskItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != "IsChecked") { return; }
            var item = sender as TaskCheckItem;
            if (item != null)
            {
                var g = this.FindGroup(item.Group);
                if (g != null) { g.RefreshAllChecked(); }
            }
            this.OnPropertyChanged("IsAllChecked");
        }

        /// <summary>全局三态全选：true=全选，false=全不选，null=部分选中。</summary>
        public bool? IsAllChecked
        {
            get
            {
                int n = this.GetCheckedCount();
                if (n == 0) { return false; }
                if (n == this.Tasks.Count) { return true; }
                return null;
            }
            set
            {
                if (value == null) { return; } // 三态灰态时不改动
                bool check = value.Value;
                foreach (var t in this.Tasks) { t.IsChecked = check; }
                foreach (var g in this.TaskGroups) { g.RefreshAllChecked(); }
                this.OnPropertyChanged("IsAllChecked");
            }
        }

        public void Run()
        {
            // 防重入：Command 与 Click 若被同时触发，或静默/手动路径叠加，
            // 绝不允许第二次启动覆盖正在运行的批次（会导致备份清单错乱、任务重复执行）。
            if (this.IsRunning) { return; }
            var selected = this.Tasks.Where(t => t.IsChecked)
                .Select(t => new TaskInstance { Task = t.Definition.Create() })
                .ToList();
            if (selected.Count == 0) { return; }

            this.IsRunning = true;
            this.lastBackupCount = 0;
            this.currentBackup = null;
            this.mainTaskManager = null;

            try
            {
                this.currentBackup = BackupStore.StartNew(this.basePath);

                var ctx = new TaskContext { GameDir = this.gameDir, Backup = this.currentBackup };

                this.mainTaskManager = new TaskManager(selected);
                this.mainTaskManager.ReportMessage += (object s, TaskMessageEventArgs e) =>
                {
                    var task = s as ITask;
                    string category = task == null ? "" : Strings.T(task.DescriptionKey);
                    this.AddMessage(category, e.Level, e.Text);
                };
                this.mainTaskManager.TaskCompleted += (object s, TaskCompletedEventArgs e) =>
                {
                    OnPropertyChanged("RunButtonText");
                    OnPropertyChanged("WindowHeader");
                    if (this.mainTaskManager.WaitCount == 0)
                    {
                        this.CompleteRun();
                    }
                };

                this.mainTaskManager.RunAsync(ctx);
            }
            catch (Exception ex)
            {
                // 启动阶段任何异常都不能让 IsRunning 永久为真（否则按钮/还原/静默模式全部锁死）。
                if (this.currentBackup != null)
                {
                    try { this.currentBackup.SaveManifest(); } catch (Exception) { }
                }
                this.AddMessage(Strings.T("AppDisplayName"), MessageLevel.Critical,
                    Strings.F("TaskManager_ExecutionFailed", ex.Message));
                this.IsRunning = false;
            }
        }

        private void CompleteRun()
        {
            // 防重入闸：完成事件只能触发一次收尾（IsRunning 已被首个完成路径置 false，
            // 后续任何迟到的 TaskCompleted / 尾部兜底触发都会在此被拦截）。
            if (!this.IsRunning) { return; }
            this.IsRunning = false;

            // 备份清单落盘 + 保留策略（失败不阻断勾选记忆与日志落盘）
            if (this.currentBackup != null)
            {
                try
                {
                    this.currentBackup.SaveManifest();
                    this.lastBackupCount = this.currentBackup.Count;
                    this.lastBackupBatchName = this.currentBackup.BatchName;
                    RestoreService.ApplyRetention(this.basePath, AppConfig.Current.RetentionRuns);
                    this.BackupSummary = this.lastBackupCount > 0
                        ? Strings.F("BackupSummary", this.lastBackupCount, this.lastBackupBatchName)
                        : "";
                }
                catch (Exception ex)
                {
                    this.AddMessage(Strings.T("AppDisplayName"), MessageLevel.Warning, ex.Message);
                }
            }

            // 记忆勾选状态
            UiState.Current.TaskChecks.Clear();
            foreach (var t in this.Tasks) { UiState.Current.TaskChecks[t.Id] = t.IsChecked; }
            UiState.Current.Save();

            // 日志自动落盘（P3）
            this.AutoSaveLog();

            this.AddMessage(Strings.T("CompleteTitle"), MessageLevel.Info,
                Strings.F("CompleteMsg", this.GetCheckedCount()));
        }

        // ---- 日志导出 ----
        public void SaveLog()
        {
            var dialog = new Microsoft.Win32.SaveFileDialog();
            dialog.FileName = "MDRegUI-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md";
            dialog.Filter = "Markdown (*.md)|*.md";
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dialog.FileName, this.BuildLogMarkdown(), new UTF8Encoding(false));
                    this.AddMessage(Strings.T("LogSavedTitle"), MessageLevel.Info, dialog.FileName);
                }
                catch (Exception ex)
                {
                    this.AddMessage(Strings.T("LogSavedTitle"), MessageLevel.Error, ex.Message);
                }
            }
        }

        private void AutoSaveLog()
        {
            try
            {
                string logsDir = Path.Combine(this.basePath, "Logs");
                Directory.CreateDirectory(logsDir);
                string name = "MDRegUI-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md";
                File.WriteAllText(Path.Combine(logsDir, name), this.BuildLogMarkdown(), new UTF8Encoding(false));
                this.autoSavedLogs.Add(name);
                this.AddMessage(Strings.T("LogHeader"), MessageLevel.Info,
                    Strings.F("LogAutoSaved", name));
            }
            catch (Exception ex)
            {
                // 自动落盘失败不影响主流程，但明确提示原因，避免静默吞异常
                this.AddMessage(Strings.T("LogHeader"), MessageLevel.Warning, ex.Message);
            }
        }

        public string BuildLogMarkdown()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# " + Strings.T("AppNameFull"));
            sb.AppendLine();
            sb.AppendLine("- " + this.AuthorDisplay);
            sb.AppendLine("- " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("- GameDir: `" + this.gameDir + "`");
            sb.AppendLine();

            string current = null;
            foreach (var m in this.Messages)
            {
                if (m.Category != current)
                {
                    current = m.Category;
                    sb.AppendLine("## " + current);
                    sb.AppendLine();
                }
                string icon;
                switch (m.Level)
                {
                    case MessageLevel.Warning: icon = "⚠"; break;
                    case MessageLevel.Error: icon = "✖"; break;
                    case MessageLevel.Critical: icon = "‼"; break;
                    default: icon = "✔"; break;
                }
                if (m.Text.Length > 0) { sb.AppendLine("- " + icon + " " + m.Text); }
                else { sb.AppendLine(); }
            }
            return sb.ToString();
        }

        // ---- 主题 / 语言 ----
        private void ToggleTheme()
        {
            UiState.Current.Theme = ThemeManager.Toggle();
            UiState.Current.Save();
        }

        public void ChangeLanguage(string lang)
        {
            if (lang == "auto") { Strings.SetLanguageAuto("auto"); }
            else { Strings.SetLanguage(lang); }
            UiState.Current.Language = lang;
            UiState.Current.Save();
            this.RefreshLanguage();
        }

        private void OpenGitHub()
        {
            try
            {
                System.Diagnostics.Process.Start(this.RepoUri);
            }
            catch (Exception) { }
        }

        public void ApplyRetentionOnStartup()
        {
            RestoreService.ApplyRetention(this.basePath, AppConfig.Current.RetentionRuns);
        }
    }
}
