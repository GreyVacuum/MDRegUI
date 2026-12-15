using System.Collections.Generic;
using System.Linq;
using System.Windows;
using MDRegUI.Localization;
using MDRegUI.ViewModel;

namespace MDRegUI.View
{
    /// <summary>
    /// 执行确认弹窗：只列出"会修改电脑"的任务（注册表/文件徽标），
    /// 黄条注明执行前将自动备份。只读诊断项不进弹窗。
    /// </summary>
    public partial class ConfirmDialog : Window
    {
        public ConfirmDialog()
        {
            InitializeComponent();
        }

        /// <summary>展示待执行的修改类任务清单；true=确认执行。</summary>
        public static bool Show(Window owner, List<TaskCheckItem> modifyingItems)
        {
            var dlg = new ConfirmDialog { Owner = owner };
            dlg.LstItems.ItemsSource = modifyingItems;
            int count = modifyingItems.Count;
            int registryCount = modifyingItems.Count(t => t.Definition.ModifyBadgeKey == "BadgeRegistry");
            int fileCount = count - registryCount;
            dlg.LblTitle.Text = Strings.T("ConfirmTitle");
            dlg.LblIntro.Text = Strings.F("ConfirmIntro", count, registryCount + fileCount);
            dlg.LblBackupNote.Text = Strings.F("BackupSummary", count, "Backup\\");
            dlg.BtnBack.Content = Strings.T("ConfirmBtnBack");
            dlg.BtnConfirm.Content = Strings.T("ConfirmBtnRun");
            return dlg.ShowDialog() == true;
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}
