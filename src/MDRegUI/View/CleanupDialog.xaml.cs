using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using MDRegUI.Backup;
using MDRegUI.Localization;

namespace MDRegUI.View
{
    /// <summary>清理备份批次与日志的对话框。核心增删逻辑在 CleanupService，本类只做交互。</summary>
    public partial class CleanupDialog : Window
    {
        private readonly string basePath;
        private readonly ObservableCollection<ItemVM> items = new ObservableCollection<ItemVM>();

        private sealed class ItemVM : INotifyPropertyChanged
        {
            public CleanupService.CleanupItem Data;
            private bool selected;
            public bool Selected
            {
                get { return this.selected; }
                set { if (this.selected != value) { this.selected = value; OnP("Selected"); } }
            }
            public string Name { get { return this.Data.Name; } }
            public string SizeText { get { return this.Data.SizeText; } }
            public string DateText { get { return this.Data.DateText; } }
            public string KindText
            {
                get
                {
                    return this.Data.Kind == CleanupService.CleanupKind.Backup
                        ? Strings.T("CleanupKindBackup") : Strings.T("CleanupKindLog");
                }
            }
            public event PropertyChangedEventHandler PropertyChanged;
            private void OnP(string n) { var h = this.PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(n)); }
        }

        public CleanupDialog(string basePath)
        {
            this.basePath = basePath;
            InitializeComponent();
            ApplyLanguage();
            Reload();
        }

        public static void Show(Window owner, string basePath)
        {
            new CleanupDialog(basePath) { Owner = owner }.ShowDialog();
        }

        private void ApplyLanguage()
        {
            this.Title = Strings.T("CleanupTitle");
            this.LblTitle.Text = Strings.T("CleanupTitle");
            this.LblIntro1.Text = Strings.T("CleanupIntro1");
            this.LblIntro2.Text = Strings.T("CleanupIntro2");
            this.BtnSelectAll.Content = Strings.T("CleanupSelectAll");
            this.BtnSelectNone.Content = Strings.T("CleanupSelectNone");
            this.BtnKeepRecent.Content = Strings.F("CleanupKeepRecent", 3, 10);
            this.BtnKeepRecent.ToolTip = this.BtnKeepRecent.Content;
            this.BtnDelete.Content = Strings.T("CleanupDelete");
            this.BtnCancel.Content = Strings.T("CleanupCancel");
        }

        private void Reload()
        {
            this.items.Clear();
            foreach (var d in CleanupService.GetItems(this.basePath))
            {
                this.items.Add(new ItemVM { Data = d, Selected = false });
            }
            this.LstItems.ItemsSource = this.items;
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            var sel = this.items.Where(i => i.Selected).ToList();
            long bytes = sel.Where(i => !i.Data.IsDirectory).Sum(i => i.Data.SizeBytes);
            int backups = sel.Count(i => i.Data.Kind == CleanupService.CleanupKind.Backup);
            int logs = sel.Count(i => i.Data.Kind == CleanupService.CleanupKind.Log);
            string size = bytes < 1024 * 1024
                ? (bytes / 1024.0).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " KB"
                : (bytes / (1024.0 * 1024.0)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB";
            this.LblSummary.Text = Strings.F("CleanupSummary", backups, logs, size);
        }

        private void Item_Checked(object sender, RoutedEventArgs e) { UpdateSummary(); }
        private void Item_Unchecked(object sender, RoutedEventArgs e) { UpdateSummary(); }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var i in this.items) { i.Selected = true; }
        }

        private void BtnSelectNone_Click(object sender, RoutedEventArgs e)
        {
            foreach (var i in this.items) { i.Selected = false; }
        }

        private void BtnKeepRecent_Click(object sender, RoutedEventArgs e)
        {
            // 备份保留最近 3 个、日志保留最近 10 个，其余选中。
            // GetItems 已按时间降序，索引 0 最新。
            const int keepBackups = 3, keepLogs = 10;
            int bi = 0, li = 0;
            foreach (var i in this.items)
            {
                bool keep = i.Data.Kind == CleanupService.CleanupKind.Backup
                    ? (bi++ < keepBackups) : (li++ < keepLogs);
                i.Selected = !keep;
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var sel = this.items.Where(i => i.Selected).Select(i => i.Data).ToList();
            if (sel.Count == 0)
            {
                MessageBox.Show(this, Strings.T("CleanupNoneSelected"), Strings.T("CleanupTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            // 二次确认：明确删除不可恢复 + 项数
            var result = MessageBox.Show(this,
                Strings.F("CleanupConfirm", sel.Count), Strings.T("CleanupTitle"),
                MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (result != MessageBoxResult.OK) { return; }

            List<string> failed;
            int ok = CleanupService.Delete(sel, this.basePath, out failed);
            Reload();
            string msg = failed.Count > 0
                ? Strings.F("CleanupDoneWithFail", ok, failed.Count)
                : Strings.F("CleanupDone", ok);
            MessageBox.Show(this, msg, Strings.T("CleanupTitle"), MessageBoxButton.OK,
                failed.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}
