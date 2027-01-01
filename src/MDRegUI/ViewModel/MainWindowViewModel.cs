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
                // 白名单：不在名单内的任务根本不进入清单（隐藏，玩家看不到也执行不到）。
                if (!AppConfig.Current.IsTaskVisible(def.Id)) { continue; }

                bool enabled = !AppConfig.Current.IsTaskDisabled(def.Id);
                bool check = enabled && (UiState.Current.HasTaskChecks
                    ? (UiState.Current.TaskChecks.ContainsKey(def.Id) ? UiState.Current.TaskChecks[def.Id] : AppConfig.Current.GetTaskDefault(def.Id))
                    : AppConfig.Current.GetTaskDefault(def.Id));
                var item = new TaskCheckItem { Definition = def, IsChecked = check, IsEnabled = enabled };
                this.Tasks.Add(item);
                this.FindGroup(def.Group).Items.Add(item);
                // 单个任务勾选变化 → 联动本组三态 + 全局三态
                item.PropertyChanged += this.TaskItem_PropertyChanged;
            }

            // 隐藏空组：白名单裁剪后若某组没有任何可见任务，就把整组从界面移除。
            for (int i = this.TaskGroups.Count - 1; i >= 0; i--)
            {
                if (this.TaskGroups[i].Items.Count == 0) { this.TaskGroups.RemoveAt(i); }
            }

            // 未知任务 ID 告警：EnabledTasks / DisabledTasks 里写了清单中不存在的 ID 时提示，
            // 帮助分发者发现拼写错误（仅在 ReportConfigWarnings 之前的构造期收集到 Warnings）。
            // 总开关关闭时列表不生效，也就不告警。
            foreach (string id in (AppConfig.Current.EnableTaskTrimming
                        ? AppConfig.Current.EnabledTasks.Concat(AppConfig.Current.DisabledTasks)
                        : Enumerable.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!TaskCatalog.All.Any(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase)))
                {
                    AppConfig.Current.Warnings.Add("Unknown task id '" + id + "' in [Tasks] EnabledTasks/DisabledTasks; ignored.");
                }
            }

            this.RunCommand = new RelayCommand(this.Run, () => !this.IsRunning);
            this.SaveLogCommand = new RelayCommand(this.SaveLog, () => !this.IsRunning && this.Messages.Count > 0);
            this.ExportDiagCommand = new RelayCommand(this.ExportDiagnosticReport, () => !this.IsRunning);
            this.GitHubCommand = new RelayCommand(this.OpenGitHub);
            this.SourceProjectCommand = new RelayCommand(this.OpenSourceProject);
            this.ThemeCommand = new RelayCommand(this.ToggleTheme);
        }

        // 执行前自动备份开关：玩家手动选择(UiState)优先，否则用 cfg 默认值。
        // 关闭时 BackupStore 走 enabled=false，快照全部 no-op（任务仍执行，但事后不可还原）。
        public bool AutoBackupEnabled
        {
            get { return UiState.Current.AutoBackup.HasValue ? UiState.Current.AutoBackup.Value : AppConfig.Current.AutoBackup; }
            set
            {
                UiState.Current.AutoBackup = value;
                UiState.Current.Save();
                this.OnPropertyChanged("AutoBackupEnabled");
            }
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

        // 品牌显示：cfg [Brand] 显式配置了非空值就用它（mod 定制，不随语言切换）；
        // 否则回退内置四语本地化，保持默认行为不变。
        private static string BrandText(string configured, string localizationKey)
        {
            return string.IsNullOrWhiteSpace(configured) ? Strings.T(localizationKey) : configured.Trim();
        }
        public string AppName { get { return BrandText(AppConfig.Current.AppDisplayName, "AppDisplayName"); } }
        public string AppTitle { get { return BrandText(AppConfig.Current.AppTitle, "AppNameFull"); } }
        // 留空 = 同 AppTitle（文档承诺）：这样 AppTitle 设了品牌而 WindowTitle 留空时，
        // 任务栏标题跟随顶栏品牌名，而不是回退到内置名。
        public string WindowTitle { get { return string.IsNullOrWhiteSpace(AppConfig.Current.WindowTitle) ? this.AppTitle : AppConfig.Current.WindowTitle.Trim(); } }
        public string AppSubtitle { get { return BrandText(AppConfig.Current.AppSubtitle, "AppSubtitle"); } }
        public string AuthorDisplay { get { return BrandText(AppConfig.Current.AuthorDisplay, "AuthorDisplay"); } }

        // 日志/诊断文件名前缀：与 CleanupService 共用 AppConfig.GetFilePrefix() 单一事实源，
        // 避免"生成用一套前缀、清理识别用另一套"的契约分叉。
        public string FilePrefix { get { return AppConfig.Current.GetFilePrefix(); } }
        public string WindowHeader { get { return this.IsRunning ? Strings.F("BtnRunRunning", this.mainTaskManager == null ? 0 : this.mainTaskManager.WaitCount) : ""; } }

        public bool ShowSourceProject { get { return AppConfig.Current.ShowSourceProject; } }
        public bool ShowAuthor { get { return AppConfig.Current.ShowAuthor; } }
        public bool ShowGitHubLink { get { return AppConfig.Current.ShowGitHubLink; } }

        /// <summary>执行后自动保存日志开关：玩家手动选择(UiState)优先，否则用 cfg 默认值。
        /// 注意：不能命名为 AutoSaveLog——本类已有同名方法 AutoSaveLog() 负责实际落盘，会 CS0102 冲突。</summary>
        public bool AutoSaveLogEnabled
        {
            get { return UiState.Current.AutoSaveLog.HasValue ? UiState.Current.AutoSaveLog.Value : AppConfig.Current.AutoSaveLog; }
            set
            {
                UiState.Current.AutoSaveLog = value;
                UiState.Current.Save();
                this.OnPropertyChanged("AutoSaveLogEnabled");
            }
        }

        private string backupSummary;
        public string BackupSummary
        {
            get { return this.backupSummary; }
            private set { this.SetProperty(ref this.backupSummary, value, "BackupSummary"); OnPropertyChanged("HasBackupSummary"); }
        }
        public bool HasBackupSummary { get { return !string.IsNullOrEmpty(this.backupSummary); } }

        // 主页按钮：cfg [Brand] HomepageUrl 非空（已校验为绝对 http/https）时指向分发者指定页面；
        // 留空沿用内置仓库地址。上游源码项目链接固定不可改写（GPL 归属）。
        public string RepoUri
        {
            get
            {
                string custom = AppConfig.Current.HomepageUrl;
                return string.IsNullOrWhiteSpace(custom) ? "https://github.com/GreyVacuum/MDRegUI" : custom.Trim();
            }
        }
        public string GitHubLabel { get { return BrandText(AppConfig.Current.HomepageLabel, "BtnGitHub"); } }
        public string SourceProjectUri { get { return "https://github.com/SadPencil/Mo3RegUI"; } }

        public ICommand RunCommand { get; private set; }
        public ICommand SaveLogCommand { get; private set; }
        public ICommand ExportDiagCommand { get; private set; }
        public ICommand GitHubCommand { get; private set; }
        public ICommand SourceProjectCommand { get; private set; }
        public ICommand ThemeCommand { get; private set; }

        public void RefreshLanguage()
        {
            OnPropertyChanged("AppTitle");
            OnPropertyChanged("WindowTitle");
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
            // 日志列表只绑定 Text，Category 不显示。把统计标题并入首条可见文本，
            // 否则标题永远不会出现、且会多出一条空白日志行，玩家看不懂这些警告从何而来。
            string header = Strings.F("ConfigWarnHeader", AppConfig.Current.Warnings.Count);
            this.AddMessage(header, MessageLevel.Warning, header, "ConfigWarnHeader");
            foreach (string w in AppConfig.Current.Warnings)
            {
                this.AddMessage(header, MessageLevel.Warning, Strings.F("CfgWarnItem", w), "ConfigWarnHeader");
            }
        }

        private void AddMessage(string category, MessageLevel level, string text)
        {
            this.AddMessage(category, level, text, null);
        }

        private void AddMessage(string category, MessageLevel level, string text, string categoryKey)
        {
            this.Messages.Add(new MessageItemViewModel(category, level, text, categoryKey));
            CommandManager.InvalidateRequerySuggested();
        }

        // ---- 执行 ----
        /// <summary>勾选的任务里将修改电脑的项目（确认弹窗数据源）。</summary>
        public List<TaskCheckItem> GetModifyingChecked()
        {
            return this.Tasks.Where(t => t.IsEnabled && t.IsChecked && t.Modifies).ToList();
        }

        public int GetCheckedCount()
        {
            // 被禁用的任务强制未勾选，这里再过滤一层作为保险。
            return this.Tasks.Count(t => t.IsEnabled && t.IsChecked);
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
                // 全选/灰态按启用项计算：禁用项不参与，避免"禁用项存在导致永远无法全选"。
                int total = this.Tasks.Count(t => t.IsEnabled);
                if (n == total) { return true; }
                return null;
            }
            set
            {
                // 三态框点击已全选(true)时，WPF 会把 IsChecked 置为 null 再回写 setter。
                // 若此时直接 return，UI 停在灰态而源数据未变，下一次 PropertyChanged 又弹回 true，
                // 表现为"点一次无反应/状态回弹"。把 null 明确视为"全不选"，UI 与数据始终一致。
                bool check = value ?? false;
                foreach (var t in this.Tasks) { if (t.IsEnabled) { t.IsChecked = check; } }
                foreach (var g in this.TaskGroups) { g.RefreshAllChecked(); }
                this.OnPropertyChanged("IsAllChecked");
            }
        }

        public void Run()
        {
            // 防重入：Command 与 Click 若被同时触发，或静默/手动路径叠加，
            // 绝不允许第二次启动覆盖正在运行的批次（会导致备份清单错乱、任务重复执行）。
            if (this.IsRunning) { return; }
            // 双保险：即便某禁用项被程序化置为勾选，也绝不在执行阶段运行它。
            var selected = this.Tasks.Where(t => t.IsEnabled && t.IsChecked)
                .Select(t => new TaskInstance { Task = t.Definition.Create() })
                .ToList();
            if (selected.Count == 0) { return; }

            this.IsRunning = true;
            this.lastBackupCount = 0;
            this.currentBackup = null;
            this.mainTaskManager = null;

            // 初始化阶段（建备份批次、建任务管理器、启动 worker）任何异常都必须复位 IsRunning，
            // 否则界面永久锁死在"执行中"（按钮全灰、无法再操作），静默模式更会永久挂起。
            // 复位会触发 IsRunning true→false，静默模式的 onProp 因此正常收尾退出。
            try
            {
                // 玩家关闭自动备份时 BackupStore 走 enabled=false：快照 no-op，任务仍执行但事后不可还原。
                this.currentBackup = BackupStore.StartNew(this.basePath, this.AutoBackupEnabled);

                var ctx = new TaskContext { GameDir = this.gameDir, Backup = this.currentBackup };

                this.mainTaskManager = new TaskManager(selected);
                this.mainTaskManager.ReportMessage += (object s, TaskMessageEventArgs e) =>
                {
                    var task = s as ITask;
                    string categoryKey = task == null ? null : task.DescriptionKey;
                    string category = categoryKey == null ? "" : Strings.T(categoryKey);
                    // 传 key：切换语言后导出的日志，分类标题随当前语言重译。
                    this.AddMessage(category, e.Level, e.Text, categoryKey);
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
                // 以一条 Critical 日志告知玩家，并复位运行状态，界面恢复可操作。
                // Category 用无占位符的 FailedTitle；Text 用原始异常信息。
                this.AddMessage(Strings.T("TaskManager_FailedTitle"), MessageLevel.Critical,
                    Strings.F("TaskManager_ExecutionFailed", ex.Message), "TaskManager_FailedTitle");
                this.IsRunning = false;
                OnPropertyChanged("RunButtonText");
                OnPropertyChanged("WindowHeader");
            }
        }

        private void CompleteRun()
        {
            // 防重入闸：完成事件只能触发一次收尾（IsRunning 已被首个完成路径置 false，
            // 后续任何迟到的 TaskCompleted / 尾部兜底触发都会在此被拦截）。
            if (!this.IsRunning) { return; }
            this.IsRunning = false;

            // 备份清单落盘 + 保留策略。单项失败（磁盘满/权限）不应吞掉后面的完成摘要与日志落盘。
            if (this.currentBackup != null)
            {
                try
                {
                    this.currentBackup.SaveManifest();
                    this.lastBackupCount = this.currentBackup.Count;
                    this.lastBackupBatchName = this.currentBackup.BatchName;
                }
                catch (Exception ex)
                {
                    this.AddMessage(Strings.T("LogHeader"), MessageLevel.Warning,
                        "Backup manifest save failed: " + ex.Message, "LogHeader");
                }
                try { RestoreService.ApplyRetention(this.basePath, AppConfig.Current.RetentionRuns); }
                catch (Exception) { } // 保留策略清理失败不影响主流程
                this.BackupSummary = this.lastBackupCount > 0
                    ? Strings.F("BackupSummary", this.lastBackupCount, this.lastBackupBatchName)
                    : "";
            }

            // 关闭自动备份且有修改类任务时，留一条醒目提示：本次改动不可撤销。
            // 玩家事后常会疑惑"为什么还原列表里没有这次的修改"，这条日志解释原因。
            if (!this.AutoBackupEnabled && this.Tasks.Any(t => t.IsEnabled && t.IsChecked && t.Modifies))
            {
                this.AddMessage(Strings.T("LogHeader"), MessageLevel.Warning,
                    Strings.T("AutoBackupOffWarn"), "LogHeader");
            }

            // 记忆勾选状态
            UiState.Current.TaskChecks.Clear();
            foreach (var t in this.Tasks) { UiState.Current.TaskChecks[t.Id] = t.IsChecked; }
            UiState.Current.Save();

            // 完成摘要先入列，再自动落盘，保证日志包含"全部任务已完成"统计行
            this.AddMessage(Strings.T("CompleteTitle"), MessageLevel.Info,
                Strings.F("CompleteMsg", this.GetCheckedCount()), "CompleteTitle");

            // 日志自动落盘（P3）：在摘要写入之后，落盘的日志才完整
            this.AutoSaveLog();

            // 日志保留策略：只保留最近 N 份（cfg LogRetentionRuns=0 时不做任何事）
            try { CleanupService.ApplyLogRetention(this.basePath, AppConfig.Current.LogRetentionRuns); }
            catch (Exception) { }
        }

        // ---- 日志导出 ----
        public void SaveLog()
        {
            var dialog = new Microsoft.Win32.SaveFileDialog();
            dialog.FileName = this.FilePrefix + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md";
            dialog.Filter = "Markdown (*.md)|*.md";
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dialog.FileName, this.BuildLogMarkdown(), new UTF8Encoding(false));
                    this.AddMessage(Strings.T("LogSavedTitle"), MessageLevel.Info, dialog.FileName, "LogSavedTitle");
                }
                catch (Exception ex)
                {
                    this.AddMessage(Strings.T("LogSavedTitle"), MessageLevel.Error, ex.Message, "LogSavedTitle");
                }
            }
        }

        /// <summary>
        /// 导出诊断报告：同步重跑所有"纯只读"诊断任务（不含会改注册表的 PathCheck），
        /// 收集其消息生成一份可分享的文本报告。不执行任何修改，玩家可放心用于求助。
        /// </summary>
        public void ExportDiagnosticReport()
        {
            if (this.IsRunning) { return; }
            var collected = new List<MessageItemViewModel>();
            var ctx = new TaskContext { GameDir = this.gameDir, Backup = null };
            foreach (var def in TaskCatalog.All)
            {
                if (def.Group != TaskGroup.Diagnostics || def.Modifies) { continue; }
                ITask task;
                try { task = def.Create(); }
                catch (Exception) { continue; }
                task.ReportMessage += (object s, TaskMessageEventArgs e) =>
                {
                    string category = Strings.T(def.DescriptionKey);
                    collected.Add(new MessageItemViewModel(category, e.Level, e.Text));
                };
                try { task.DoWork(ctx); }
                catch (Exception ex)
                {
                    collected.Add(new MessageItemViewModel(Strings.T(def.DescriptionKey),
                        MessageLevel.Warning, ex.Message));
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("# " + Strings.T("DiagReportTitle"));
            sb.AppendLine();
            sb.AppendLine("- " + this.AppTitle);
            sb.AppendLine("- " + this.AuthorDisplay);
            sb.AppendLine("- " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("- GameDir: `" + this.gameDir + "`");
            // 构建与配置指纹：远程排障时一眼确认用户是哪一版 exe、配置来自外部/内嵌、是否被改过。
            sb.AppendLine("- " + Strings.T("DiagBuildVariant") + ": `" + AppConfig.BuildVariant + "`");
            sb.AppendLine("- " + Strings.T("DiagConfigSource") + ": `" + AppConfig.Current.ConfigSource + "`");
            sb.AppendLine("- " + Strings.T("DiagConfigHash") + ": `"
                + (string.IsNullOrEmpty(AppConfig.Current.ConfigHash) ? "-" : AppConfig.Current.ConfigHash) + "`");
            sb.AppendLine();
            // cfg 加载期告警（未知键/非法值/越界项）：诊断报告始终附带，
            // 否则玩家发来的报告看不到「拼错的键被忽略」这类配置问题（它们只出现在主界面日志）。
            if (AppConfig.Current.Warnings.Count > 0)
            {
                sb.AppendLine("## " + Strings.T("DiagConfigWarnings"));
                sb.AppendLine();
                foreach (string w in AppConfig.Current.Warnings)
                {
                    sb.AppendLine("- ⚠ " + w);
                }
                sb.AppendLine();
            }
            string current = null;
            foreach (var m in collected)
            {
                if (m.Category != current) { current = m.Category; sb.AppendLine("## " + current); sb.AppendLine(); }
                string icon = m.Level == MessageLevel.Warning ? "⚠"
                            : m.Level == MessageLevel.Error ? "✖"
                            : m.Level == MessageLevel.Critical ? "‼" : "✔";
                if (m.Text.Length > 0) { sb.AppendLine("- " + icon + " " + m.Text); }
            }

            // 可选：附生效配置快照（cfg [General] DiagReportIncludeConfig=true 时才加，默认关）。
            // 只列强类型字段的实际生效值（不贴 cfg 原文/注释），便于作者远程核对玩家到底跑的是什么配置。
            if (AppConfig.Current.DiagReportIncludeConfig)
            {
                sb.AppendLine();
                sb.AppendLine("## " + Strings.T("DiagConfigSnapshot"));
                sb.AppendLine();
                sb.AppendLine("```ini");
                sb.AppendLine(BuildConfigSnapshot());
                sb.AppendLine("```");
            }

            var dialog = new Microsoft.Win32.SaveFileDialog();
            dialog.FileName = this.FilePrefix + "-Diag-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md";
            dialog.Filter = "Markdown (*.md)|*.md";
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(false));
                    this.AddMessage(Strings.T("DiagReportSavedTitle"),
                        MessageLevel.Info, dialog.FileName, "DiagReportSavedTitle");
                }
                catch (Exception ex)
                {
                    this.AddMessage(Strings.T("DiagReportTitle"),
                        MessageLevel.Error, ex.Message, "DiagReportTitle");
                }
            }
        }

        /// <summary>
        /// 生成「生效配置快照」（诊断报告用）：按 cfg 分区列出强类型字段的实际生效值。
        /// 只输出解析后的值（不复制 cfg 原文/注释）；空字符串表示未覆盖、使用内置默认。
        /// </summary>
        private static string BuildConfigSnapshot()
        {
            var c = AppConfig.Current;
            var sb = new StringBuilder();
            sb.AppendLine("[Brand]");
            sb.AppendLine("AppTitle=" + c.AppTitle);
            sb.AppendLine("WindowTitle=" + c.WindowTitle);
            sb.AppendLine("AppSubtitle=" + c.AppSubtitle);
            sb.AppendLine("AuthorDisplay=" + c.AuthorDisplay);
            sb.AppendLine("AppDisplayName=" + c.AppDisplayName);
            sb.AppendLine("HomepageUrl=" + c.HomepageUrl);
            sb.AppendLine("HomepageLabel=" + c.HomepageLabel);
            sb.AppendLine("[General]");
            sb.AppendLine("Language=" + c.Language);
            sb.AppendLine("WindowSize=" + c.WindowSize);
            sb.AppendLine("DefaultTheme=" + c.DefaultTheme);
            sb.AppendLine("GameName=" + c.GameName);
            sb.AppendLine("LauncherExeName=" + c.LauncherExeName);
            sb.AppendLine("GameExeName=" + c.GameExeName);
            sb.AppendLine("SecondaryGameExeName=" + c.SecondaryGameExeName);
            sb.AppendLine("GameConfigIniName=" + c.GameConfigIniName);
            sb.AppendLine("RequireBlowfishRegistration=" + B(c.RequireBlowfishRegistration));
            sb.AppendLine("CheckNonAsciiUsername=" + B(c.CheckNonAsciiUsername));
            sb.AppendLine("FirewallRulePrefix=" + c.FirewallRulePrefix);
            sb.AppendLine("ShowSourceProject=" + B(c.ShowSourceProject));
            sb.AppendLine("ShowAuthor=" + B(c.ShowAuthor));
            sb.AppendLine("ShowGitHubLink=" + B(c.ShowGitHubLink));
            sb.AppendLine("GameDirFromParent=" + B(c.GameDirFromParent));
            sb.AppendLine("GameDir=" + c.GameDir);
            sb.AppendLine("EnableCustomImages=" + B(c.EnableCustomImages));
            sb.AppendLine("CustomAppIcon=" + c.CustomAppIcon);
            sb.AppendLine("CustomBannerImage=" + c.CustomBannerImage);
            sb.AppendLine("DiagReportIncludeConfig=" + B(c.DiagReportIncludeConfig));
            sb.AppendLine("[TaskParams]");
            sb.AppendLine("MaxGameResolution=" + c.MaxGameResolution);
            sb.AppendLine("FallbackGameResolution=" + c.FallbackGameResolution);
            sb.AppendLine("ForegroundLockTimeoutMs=" + c.ForegroundLockTimeoutMs);
            sb.AppendLine("CnCDDrawDllName=" + c.CnCDDrawDllName);
            sb.AppendLine("CnCDDrawIniName=" + c.CnCDDrawIniName);
            sb.AppendLine("ClientVolumeDefault=" + c.ClientVolumeDefault.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("Ra2InstallPathExe=" + c.Ra2InstallPathExe);
            sb.AppendLine("YrInstallPathExe=" + c.YrInstallPathExe);
            sb.AppendLine("DefaultUserName=" + c.DefaultUserName);
            sb.AppendLine("VulnerableAvExes=" + string.Join(",", c.VulnerableAvExes));
            sb.AppendLine("ObsoleteFiles=" + string.Join(",", c.ObsoleteFiles));
            sb.AppendLine("FirewallExtraExes=" + string.Join(",", c.FirewallExtraExes));
            sb.AppendLine("InfectedExeKnownGoodHashes="
                + string.Join(";", c.InfectedExeKnownGoodHashes.Select(kv => kv.Key + "=" + kv.Value)));
            sb.AppendLine("[Backup]");
            sb.AppendLine("RetentionRuns=" + c.RetentionRuns);
            sb.AppendLine("LogRetentionRuns=" + c.LogRetentionRuns);
            sb.AppendLine("BackupDir=" + c.BackupDir);
            sb.AppendLine("LogDir=" + c.LogDir);
            sb.AppendLine("AutoBackup=" + B(c.AutoBackup));
            sb.AppendLine("AutoSaveLog=" + B(c.AutoSaveLog));
            sb.AppendLine("[Tasks]");
            sb.AppendLine("EnableTaskTrimming=" + B(c.EnableTaskTrimming));
            sb.AppendLine("EnabledTasks=" + string.Join(",", c.EnabledTasks));
            sb.AppendLine("DisabledTasks=" + string.Join(",", c.DisabledTasks));
            foreach (var def in TaskCatalog.All)
            {
                string state = B(c.GetTaskDefault(def.Id));
                if (c.IsTaskDisabled(def.Id)) { state += " (disabled)"; }
                if (!c.IsTaskVisible(def.Id)) { state += " (hidden)"; }
                sb.AppendLine(def.Id + "=" + state);
            }
            return sb.ToString().TrimEnd();
        }

        private static string B(bool value) { return value ? "true" : "false"; }

        private void AutoSaveLog()
        {
            // 玩家关闭了"执行后自动保存日志"：不落盘、也不写"已保存"日志。
            // 手动"保存日志"按钮(SaveLog)不受影响，仍可随时导出。
            if (!this.AutoSaveLogEnabled) { return; }
            try
            {
                string logsDir = AppConfig.Current.ResolveLogDir(this.basePath);
                Directory.CreateDirectory(logsDir);
                string name = this.FilePrefix + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".md";
                File.WriteAllText(Path.Combine(logsDir, name), this.BuildLogMarkdown(), new UTF8Encoding(false));
                this.autoSavedLogs.Add(name);
                this.AddMessage(Strings.T("LogHeader"), MessageLevel.Info,
                    Strings.F("LogAutoSaved", name), "LogHeader");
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
            sb.AppendLine("# " + this.AppTitle);
            sb.AppendLine();
            sb.AppendLine("- " + this.AuthorDisplay);
            sb.AppendLine("- " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("- GameDir: `" + this.gameDir + "`");
            // 构建与配置指纹：远程排障时一眼确认用户是哪一版 exe、配置来自外部/内嵌、是否被改过。
            sb.AppendLine("- " + Strings.T("DiagBuildVariant") + ": `" + AppConfig.BuildVariant + "`");
            sb.AppendLine("- " + Strings.T("DiagConfigSource") + ": `" + AppConfig.Current.ConfigSource + "`");
            sb.AppendLine("- " + Strings.T("DiagConfigHash") + ": `"
                + (string.IsNullOrEmpty(AppConfig.Current.ConfigHash) ? "-" : AppConfig.Current.ConfigHash) + "`");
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

        private void OpenSourceProject()
        {
            try
            {
                System.Diagnostics.Process.Start(this.SourceProjectUri);
            }
            catch (Exception) { }
        }

        public void ApplyRetentionOnStartup()
        {
            RestoreService.ApplyRetention(this.basePath, AppConfig.Current.RetentionRuns);
            try { CleanupService.ApplyLogRetention(this.basePath, AppConfig.Current.LogRetentionRuns); }
            catch (Exception) { }
        }
    }
}
