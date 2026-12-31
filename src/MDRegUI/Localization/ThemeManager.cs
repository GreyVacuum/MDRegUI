using System;
using System.Windows;

namespace MDRegUI.Localization
{
    /// <summary>
    /// 日夜主题切换：Dark.xaml / Light.xaml 两套 ResourceDictionary，运行时动态替换。
    /// 控件一律 DynamicResource，切主题无需重建窗口。
    /// </summary>
    public static class ThemeManager
    {
        public const string Dark = "Dark";
        public const string Light = "Light";

        private static Uri DarkUri = new Uri("Themes/Dark.xaml", UriKind.Relative);
        private static Uri LightUri = new Uri("Themes/Light.xaml", UriKind.Relative);

        public static string Current { get; private set; }

        public static void Apply(string theme)
        {
            string target = theme == Light ? Light : Dark;
            if (Current == target) { return; }
            var uri = target == Light ? LightUri : DarkUri;
            Current = target;

            var dictionaries = Application.Current.Resources.MergedDictionaries;
            for (int i = dictionaries.Count - 1; i >= 0; i--)
            {
                if (dictionaries[i].Source == DarkUri || dictionaries[i].Source == LightUri)
                {
                    dictionaries.RemoveAt(i);
                }
            }
            dictionaries.Add(new ResourceDictionary { Source = uri });
        }

        public static string Toggle()
        {
            string next = Current == Light ? Dark : Light;
            Apply(next);
            return next;
        }
    }
}
