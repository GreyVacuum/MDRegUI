using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using MDRegUI.Backup;
using MDRegUI.Config;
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
                        case BackupKind.DefenderExclusion: return Strings.T("Backup_DefenderExclusion");
                        default: return Strings.T("Backup_FirewallRule");
                    }
                }
            }
            // 备份副本缺失的 File 项不可还原（事前预检拦截），避免用户勾选后还原失败。
            public bool CanRestore { get { return !this.Item.IsIdentical && !this.Item.BackupMissing; } }
            public bool IsVisible { get { return true; } }
            public string StatusText
            {
                get
                {
                    if (this.Item.BackupMissing) { return Strings.T("RestoreBackupMissing"); }
                    if (this.Item.Original == "READ_ERROR") { return Strings.T("RestoreOriginalReadError"); }
                    return this.Item.IsIdentical ? Strings.T("RestoreStatusSame") : Strings.T("RestoreStatusDiff");
                }
            }

            public string OriginalSummary
            {
                get
                {
                    if (this.Item.Original == "NOT_PRESENT") { return Strings.T("RestoreOriginalAbsent"); }
                    if (this.Item.Original == "EXISTS") { return Strings.T("RestoreOriginalExists"); }
                    if (this.Item.Original == "READ_ERROR") { return Strings.T("RestoreOriginalReadError"); }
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
                // 不可还原项（已一致 / 备份副本缺失）永远不勾选，防御所有赋值路径（构造、全选、差异选）。
                set { this.SetProperty(ref this.selected, value && this.CanRestore, "Selected"); }
            }
        }

        /// <summary>一个备份批次。</summary>
        private sealed class BatchViewModel : INotifyPropertyChanged
        {
            public string Header; // 分组 key：批次目录名（保持原样，用于分组匹配）
            // 关键修复：XAML 用 {Binding Items} 绑定分组子项。WPF 绑定引擎只解析 CLR 属性，
            // 之前声明为字段导致绑定静默失败、分组子项根本不渲染。改为可写属性，
            // 保留对象初始化器 `new BatchViewModel { Items = ... }` 的写法与 foreach 遍历。
            public List<RestoreItemViewModel> Items { get; set; }

            // P4：批次头显示文案，用上已定义却未使用的 RestoreBatchHeader（三语）。
            // 保留 Header 纯作 key，显示走 DisplayHeader，避免破坏 b.Header == item.BatchName 的分组匹配。
            public string DisplayHeader
            {
                get { return Strings.F("RestoreBatchHeader", this.Header, this.Items.Count); }
            }

            // 整批没有任何可还原项时，批次头全选框禁用，避免玩家点它却毫无反应的困惑。
            public bool HasRestorable { get { return this.Items.Any(i => i.CanRestore); } }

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
            this.SortBatchesNewestFirst();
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
            var selected = this.AllItems().Where(i => i.Selected && i.CanRestore).Select(i => i.Item).ToList();
            if (selected.Count == 0) { this.DialogResult = false; return; }

            List<string> failed;
            int restored = RestoreService.Restore(selected, this.basePath, out failed);
            // 失败项落盘到 Logs\，避免"已还原 N 项"虚报掩盖问题；玩家可凭日志求助。
            if (failed.Count > 0) { WriteFailedLog(failed); }
            string doneText = failed.Count > 0
                ? Strings.F("RestoreDoneWithFail", restored, failed.Count)
                : Strings.F("RestoreDoneMsg", restored);
            MessageBoxImage icon = failed.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information;
            MessageBox.Show(this, doneText, Strings.T("RestoreDoneTitle"), MessageBoxButton.OK, icon);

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
            this.SortBatchesNewestFirst(); // 重建后重新按最新在前排序，避免顺序跳回旧版
            this.LstBatches.ItemsSource = null;
            this.LstBatches.ItemsSource = this.batches;
            this.UpdateRestoreCount();
        }

        private void WriteFailedLog(List<string> failed)
        {
            try
            {
                string logsDir = AppConfig.Current.ResolveLogDir(this.basePath);
                System.IO.Directory.CreateDirectory(logsDir);
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
                string path = System.IO.Path.Combine(logsDir, "MDRegUI-RestoreFailed-" + stamp + ".md");
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("# " + Strings.T("RestoreFailedListTitle"));
                sb.AppendLine();
                foreach (string f in failed) { sb.AppendLine("- " + f); }
                System.IO.File.WriteAllText(path, sb.ToString(), new System.Text.UTF8Encoding(false));
            }
            catch (Exception) { }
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

        /// <summary>
        /// 界面按批次名(时间戳)降序显示——最近的备份排最前，玩家不必滚到底部。
        /// 只影响显示顺序；RestoreService.ListBatches 仍按时间正序，因为
        /// 保留策略 ApplyRetention 依赖它删除最旧批次，两者不可混淆。
        /// </summary>
        private void SortBatchesNewestFirst()
        {
            this.batches.Sort((x, y) => string.Compare(y.Header, x.Header, StringComparison.Ordinal));
        }
    }
}
