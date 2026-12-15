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
            public string Header;
            public List<RestoreItemViewModel> Items;

            public bool AllChecked
            {
                get { return this.Items.All(i => i.Selected); }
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

        private readonly List<BatchViewModel> batches;
        private readonly string basePath;

        public RestoreDialog(string basePath)
        {
            this.basePath = basePath;
            InitializeComponent();
            this.ApplyLanguage();

            this.batches = new List<BatchViewModel>();
            foreach (var item in RestoreService.LoadItems(basePath))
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
                foreach (var i in b.Items) { i.PropertyChanged += (s, e) => { b.OnPropertyChanged("AllChecked"); }; }
            }
            this.LstBatches.ItemsSource = this.batches;
            this.UpdateRestoreCount();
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
            new RestoreDialog(basePath) { Owner = owner }.ShowDialog();
        }

        private void ApplyLanguage()
        {
            this.LblTitle.Text = Strings.T("RestoreTitle");
            this.LblIntro1.Text = Strings.T("RestoreIntro1");
            this.LblIntro2.Text = Strings.T("RestoreIntro2");
            this.LblUndoNote.Text = Strings.T("RestoreUndoNote");
            this.BtnSelectAll.Content = Strings.T("RestoreBtnSelectAll");
            this.BtnDiffOnly.Content = Strings.T("RestoreBtnDiffOnly");
            this.BtnRun.Content = Strings.T("RestoreBtnRun");
            this.BtnCancel.Content = Strings.T("RestoreBtnCancel");
        }

        private IEnumerable<RestoreItemViewModel> AllItems()
        {
            return this.batches.SelectMany(b => b.Items);
        }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var i in this.AllItems()) { i.Selected = true; }
            this.UpdateRestoreCount();
        }

        private void BtnDiffOnly_Click(object sender, RoutedEventArgs e)
        {
            foreach (var i in this.AllItems()) { i.Selected = !i.Item.IsIdentical; }
            this.UpdateRestoreCount();
        }

        private void BtnRun_Click(object sender, RoutedEventArgs e)
        {
            var selected = this.AllItems().Where(i => i.Selected && i.CanRestore).Select(i => i.Item).ToList();
            if (selected.Count == 0) { this.DialogResult = false; return; }

            int restored = RestoreService.Restore(selected, this.basePath);
            MessageBox.Show(this, Strings.F("RestoreDoneMsg", restored), Strings.T("RestoreDoneTitle"),
                MessageBoxButton.OK, MessageBoxImage.Information);

            // 刷新各项状态
            var vmByItem = new Dictionary<RestoreItem, RestoreItemViewModel>();
            foreach (var b in this.batches) { foreach (var v in b.Items) { vmByItem[v.Item] = v; } }
            var fresh = new List<RestoreItem>(RestoreService.LoadItems(this.basePath));
            this.batches.Clear();
            foreach (var item in fresh)
            {
                var batch = this.batches.FirstOrDefault(x => x.Header == item.BatchName);
                if (batch == null)
                {
                    batch = new BatchViewModel { Header = item.BatchName, Items = new List<RestoreItemViewModel>() };
                    this.batches.Add(batch);
                }
                batch.Items.Add(new RestoreItemViewModel { Item = item, Selected = !item.IsIdentical });
            }
            foreach (var b in this.batches)
            {
                foreach (var i in b.Items)
                {
                    i.PropertyChanged += (s, args) => { b.OnPropertyChanged("AllChecked"); };
                }
            }
            this.LstBatches.ItemsSource = null;
            this.LstBatches.ItemsSource = this.batches;
            this.UpdateRestoreCount();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }

        private void UpdateRestoreCount()
        {
            int n = this.AllItems().Count(i => i.Selected && i.CanRestore);
            this.BtnRun.Content = Strings.T("RestoreBtnRun") + " (" + n + ")";
        }
    }
}
