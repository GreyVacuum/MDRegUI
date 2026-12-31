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

        /// <summary>展示待执行的修改类任务清单；true=确认执行。
        /// totalChecked=用户勾选的总任务数（含只读诊断项），count=其中会修改电脑的任务数。</summary>
        public static bool Show(Window owner, List<TaskCheckItem> modifyingItems, int totalChecked)
        {
            var dlg = new ConfirmDialog { Owner = owner };
            dlg.LstItems.ItemsSource = modifyingItems;
            int count = modifyingItems.Count;
            dlg.LblTitle.Text = Strings.T("ConfirmTitle");
            // ConfirmIntro: {0}=勾选总数, {1}=其中会修改电脑的数量。两者语义不同，不可传同一个值。
            dlg.LblIntro.Text = Strings.F("ConfirmIntro", totalChecked, count);
            dlg.LblBackupNote.Text = Strings.F("ConfirmBackupNote", count);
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
