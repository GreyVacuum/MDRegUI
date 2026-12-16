using System.Collections.Generic;
using System.ComponentModel;
using MDRegUI.Localization;
using MDRegUI.ViewModel.Tasks;

namespace MDRegUI.ViewModel
{
    /// <summary>日志条目：分组名（任务显示名）+ 级别 + 文本。</summary>
    public sealed class MessageItemViewModel : Mvvm.ObservableObject
    {
        private string category;
        private MessageLevel level;
        private string text;

        public string Category { get { return this.category; } set { this.SetProperty(ref this.category, value, "Category"); } }
        public MessageLevel Level
        {
            get { return this.level; }
            set { this.SetProperty(ref this.level, value, "Level"); }
        }
        public string Text { get { return this.text; } set { this.SetProperty(ref this.text, value, "Text"); } }

        public MessageItemViewModel(string category, MessageLevel level, string text)
        {
            this.category = category;
            this.level = level;
            this.text = text;
        }

        /// <summary>语言切换后刷新绑定（对外公开，供 VM 调用）。</summary>
        public void RefreshDisplay()
        {
            this.OnPropertyChanged("Category");
        }
    }

    /// <summary>任务清单条目（左栏复选框）。</summary>
    public sealed class TaskCheckItem : Mvvm.ObservableObject
    {
        private bool isChecked;
        private bool isVisible = true;

        public TaskDefinition Definition;
        public string Id { get { return Definition.Id; } }
        public string DisplayName { get { return Strings.T(Definition.DescriptionKey); } }
        /// <summary>悬停描述：做什么 / 改哪里 / 可否还原（四语），随语言切换刷新。</summary>
        public string Description { get { return Strings.T("TaskDesc_" + Definition.Id); } }
        public string GroupKey { get { return Strings.T(TaskCatalog.GroupHeaderKey(Definition.Group)); } }
        public TaskGroup Group { get { return Definition.Group; } }
        public bool Modifies { get { return Definition.Modifies; } }
        public string Badge { get { return Definition.ModifyBadgeKey == null ? "" : Strings.T(Definition.ModifyBadgeKey); } }
        public bool HasBadge { get { return Definition.ModifyBadgeKey != null; } }

        public bool IsChecked
        {
            get { return this.isChecked; }
            set { this.SetProperty(ref this.isChecked, value, "IsChecked"); }
        }

        public bool IsVisible
        {
            get { return this.isVisible; }
            set { this.SetProperty(ref this.isVisible, value, "IsVisible"); }
        }

        /// <summary>语言切换后刷新绑定（对外公开，供 VM 调用）。</summary>
        public void RefreshDisplay()
        {
            this.OnPropertyChanged("DisplayName");
            this.OnPropertyChanged("Description");
            this.OnPropertyChanged("GroupKey");
            this.OnPropertyChanged("Badge");
        }
    }

    /// <summary>
    /// 任务分组视图：承载"组标题 + 本组全选三态勾选框"。
    /// 复用 ObservableObject，不引入新框架；IsAllChecked 为 null 表示部分选中。
    /// </summary>
    public sealed class TaskGroupViewModel : Mvvm.ObservableObject
    {
        public TaskGroup Group { get; private set; }
        public string Header { get { return Strings.T(TaskCatalog.GroupHeaderKey(this.Group)); } }
        public readonly List<TaskCheckItem> Items = new List<TaskCheckItem>();

        public TaskGroupViewModel(TaskGroup group) { this.Group = group; }

        public bool? IsAllChecked
        {
            get
            {
                if (this.Items.Count == 0) { return false; }
                int checkedCount = 0;
                foreach (var i in this.Items) { if (i.IsChecked) { checkedCount++; } }
                if (checkedCount == 0) { return false; }
                if (checkedCount == this.Items.Count) { return true; }
                return null; // 部分选中（灰态）
            }
            set
            {
                // 组头三态框点击已全选(true)时 WPF 回写 null；视为"清除本组全选"，
                // 否则 UI 灰态与子项数据不同步、随后被 RefreshAllChecked 弹回 true。
                bool check = value ?? false;
                foreach (var i in this.Items) { i.IsChecked = check; }
                this.OnPropertyChanged("IsAllChecked");
            }
        }

        /// <summary>任一子项勾选变化后，刷新本组三态显示。</summary>
        public void RefreshAllChecked() { this.OnPropertyChanged("IsAllChecked"); }
        /// <summary>语言切换后刷新组标题。</summary>
        public void RefreshHeader() { this.OnPropertyChanged("Header"); }
    }
}
