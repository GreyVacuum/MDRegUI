using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using MDRegUI.Backup;
using MDRegUI.Localization;
using MDRegUI.Mvvm;

namespace MDRegUI.View
{
    /// <summary>
    /// 还原对话框（可选择、逐项还原）：按备份批次分组 → 每项三要素
    /// （类型徽标 + 来源任务 + 人话描述），第二行灰字完整路径 + 原值摘要；
    /// 默认仅勾选差异项；还原前自动二次快照（可撤销）。
    /// </summary>
    public partial class RestoreDialog : Window
    {
        /// <summary>单条还原项的界面包装。</summary>
        private sealed class RestoreItemViewModel : ObservableObject
        {
            public RestoreItem Item;
            private bool selected;

            public string TaskName { get { return Strings.T("Task_" + this.Item.TaskId); } }
            public string Description { get { return this.Item.Description; } }
            public string KindText
            {
                get
                {
                    switch (this.Item.Kind)
                    {
                        case BackupKind.RegistryValue: return Strings.T("Backup_RegistryValue");
                        case BackupKind.File: return Strings.T("Backup_File");
                        default: return Strings.T("Backup_FirewallRule");
                    }
                }
            }
            public bool CanRestore { get { return !this.Item.IsIdentical; } }
            public bool IsVisible { get { return true; } }
            public string StatusText { get { return this.Item.IsIdentical ? Strings.T("RestoreStatusSame") : Strings.T("RestoreStatusDiff"); } }

            public string OriginalSummary
            {
                get
                {
                    if (this.Item.Original == "NOT_PRESENT") { return Strings.T("RestoreOriginalAbsent"); }
                    string v = this.Item.Original.Replace("\n", " | ");
                    return v.Length > 80 ? v.Substring(0, 80) + "…" : v;
                }
            }

            public string Detail
            {
                get
                {
                    string target = this.Item.Kind == BackupKind.RegistryValue
                        ? this.Item.Target + " · " + this.Item.ValueName
                        : this.Item.Target;
                    return target + "  →  " + this.OriginalSummary;
                }
            }

            public string HoverInfo { get { return this.Detail; } }

            public bool Selected
            {
                get { return this.selected; }
                set { this.SetProperty(ref this.selected, value, "Selected"); }
            }
        }

        /// <summary>一个备份批次。</summary>
        private sealed class BatchViewModel : INotifyPropertyChanged
        {
            public string Header; // 分组 key：批次目录名（保持原样，用于分组匹配）
            public List<RestoreItemViewModel> Items;

            // P4：批次头显示文案，用上已定义却未使用的 RestoreBatchHeader（三语）。
            // 保留 Header 纯作 key，显示走 DisplayHeader，避免破坏 b.Header == item.BatchName 的分组匹配。
            public string DisplayHeader
            {
                get { return Strings.F("RestoreBatchHeader", this.Header, this.Items.Count); }
            }

            public bool AllChecked
            {
                // P2：只统计"可还原"项。已一致项恒不可选，若计入则 All() 永远 false，
                // 批次头全选框点选后会被 WPF 弹回未勾选。
                get
                {
                    var restorable = this.Items.Where(i => i.CanRestore).ToList();
                    return restorable.Count > 0 && restorable.All(i => i.Selected);
                }
                set
                {
                    foreach (var i in this.Items)
                    {
                        if (i.CanRestore) { i.Selected = value; }
                    }
                    this.OnPropertyChanged("AllChecked");
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            public void OnPropertyChanged(string name)
            {
                var h = this.PropertyChanged;
                if (h != null) { h(this, new PropertyChangedEventArgs(name)); }
            }
        }

        private readonly List<BatchViewModel> batches = new List<BatchViewModel>();
        private readonly string basePath;
        private bool isRestoring;

        /// <summary>Show 已完成一次 LoadItems（含逐项 netsh 检测），直接复用，避免重复扫描。</summary>
        private RestoreDialog(string basePath, List<RestoreItem> items)
        {
            this.basePath = basePath;
            InitializeComponent();
            this.ApplyLanguage();
            this.RebuildBatches(items);
            // 还原执行期间禁止关窗（后台 worker 仍在写注册表/文件/防火墙）。
            this.Closing += (s, e) => { if (this.isRestoring) { e.Cancel = true; } };
        }

        public static void Show(Window owner, string basePath)
        {
            var items = RestoreService.LoadItems(basePath);
            if (items.Count == 0)
            {
                MessageBox.Show(owner, Strings.T("RestoreNoneMsg"), Strings.T("RestoreNoneTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            new RestoreDialog(basePath, items) { Owner = owner }.ShowDialog();
        }

        private void RebuildBatches(List<RestoreItem> items)
        {
            this.batches.Clear();
            foreach (var item in items)
            {
                var vm = new RestoreItemViewModel { Item = item, Selected = !item.IsIdentical };
                var batch = this.batches.FirstOrDefault(b => b.Header == item.BatchName);
                if (batch == null)
                {
                    batch = new BatchViewModel { Header = item.BatchName, Items = new List<RestoreItemViewModel>() };
                    this.batches.Add(batch);
                }
                batch.Items.Add(vm);
            }

            foreach (var b in this.batches)
            {
                foreach (var i in b.Items)
                {
                    // 单项勾选变化必须同步批次头全选框与"执行还原（N 项）"按钮计数
                    i.PropertyChanged += (s, e) =>
                    {
                        b.OnPropertyChanged("AllChecked");
                        this.UpdateRestoreCount();
                    };
                }
            }
            this.LstBatches.ItemsSource = null;
            this.LstBatches.ItemsSource = this.batches;
            this.UpdateRestoreCount();
        }

        private void ApplyLanguage()
        {
            this.LblTitle.Text = Strings.T("RestoreTitle");
            this.LblIntro1.Text = Strings.T("RestoreIntro1");
            this.LblIntro2.Text = Strings.T("RestoreIntro2");
            this.LblUndoNote.Text = Strings.T("RestoreUndoNote");
            this.BtnSelectAll.Content = Strings.T("RestoreBtnSelectAll");
            this.BtnDiffOnly.Content = Strings.T("RestoreBtnDiffOnly");
            this.BtnCancel.Content = Strings.T("RestoreBtnCancel");
        }

        private IEnumerable<RestoreItemViewModel> AllItems()
        {
            return this.batches.SelectMany(b => b.Items);
        }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            // P3：只勾选可还原项，避免"已一致·无需还原"项显示灰色勾选造成误解。
            foreach (var i in this.AllItems()) { if (i.CanRestore) { i.Selected = true; } }
            this.UpdateRestoreCount();
        }

        private void BtnDiffOnly_Click(object sender, RoutedEventArgs e)
        {
            foreach (var i in this.AllItems()) { i.Selected = !i.Item.IsIdentical; }
            this.UpdateRestoreCount();
        }

        private void BtnRun_Click(object sender, RoutedEventArgs e)
        {
            if (this.isRestoring) { return; }
            var selected = this.AllItems().Where(i => i.Selected && i.CanRestore).Select(i => i.Item).ToList();
            if (selected.Count == 0) { this.DialogResult = false; return; }

            // 还原可能逐项调用 netsh（每项受 60 秒超时保护），在 UI 线程同步执行会令窗口假死；
            // 移入后台 worker 执行，期间禁用全部按钮并阻止关窗，完成后回 UI 线程弹结果并刷新。
            this.isRestoring = true;
            this.SetUiEnabled(false);
            this.Cursor = System.Windows.Input.Cursors.Wait;

            string basePath = this.basePath;
            var worker = new System.ComponentModel.BackgroundWorker();
            worker.DoWork += (s, e2) =>
            {
                int restored = RestoreService.Restore(selected, basePath);
                var items = RestoreService.LoadItems(basePath);
                e2.Result = new System.Tuple<int, List<RestoreItem>>(restored, items);
            };
            worker.RunWorkerCompleted += (s, e2) =>
            {
                this.isRestoring = false;
                this.Cursor = System.Windows.Input.Cursors.Arrow;
                this.SetUiEnabled(true);

                var result = e2.Result as System.Tuple<int, List<RestoreItem>>;
                if (e2.Error != null)
                {
                    MessageBox.Show(this, Strings.F("TaskManager_ExecutionFailed", e2.Error.Message),
                        Strings.T("RestoreDoneTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else if (result != null)
                {
                    MessageBox.Show(this, Strings.F("RestoreDoneMsg", result.Item1),
                        Strings.T("RestoreDoneTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                }

                // 刷新各项状态（包含还原自身产生的撤销快照批次）
                if (result != null) { this.RebuildBatches(result.Item2); }
            };
            worker.RunWorkerAsync();
        }

        private void SetUiEnabled(bool enabled)
        {
            this.BtnRun.IsEnabled = enabled;
            this.BtnSelectAll.IsEnabled = enabled;
            this.BtnDiffOnly.IsEnabled = enabled;
            this.BtnCancel.IsEnabled = enabled;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }

        private void UpdateRestoreCount()
        {
            int n = this.AllItems().Count(i => i.Selected && i.CanRestore);
            this.BtnRun.Content = Strings.F("RestoreBtnRun", n);
        }
    }
}
