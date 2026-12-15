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
            set { this.SetProperty(ref this.level, value, "Level"); OnPropertyChanged("LevelBrushKey"); }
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
            this.OnPropertyChanged("GroupKey");
            this.OnPropertyChanged("Badge");
        }
    }
}
