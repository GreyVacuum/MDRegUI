using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using MDRegUI.Config;
using MDRegUI.Infrastructure;
using MDRegUI.Localization;
using MDRegUI.ViewModel.Tasks;
using MDRegUI.View;

namespace MDRegUI.View
{
    /// <summary>bool 取反（执行中禁用任务勾选）。</summary>
    public sealed class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !(value is bool && (bool)value);
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !(value is bool && (bool)value);
        }
    }

    /// <summary>多个 bool 全部为 true 才返回 true（用于叠加"任务启用"与"非执行中"）。</summary>
    public sealed class AllTrueConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length == 0) { return true; }
            foreach (object v in values)
            {
                if (!(v is bool) || !(bool)v) { return false; }
            }
            return true;
        }
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>bool → Visibility。</summary>
    public sealed class BoolToVisConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (value is bool && (bool)value) ? Visibility.Visible : Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>日志等级 → 颜色（当前主题的 BrLog* 资源）。</summary>
    public sealed class LevelToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string key;
            switch (value is MessageLevel ? (MessageLevel)value : MessageLevel.Info)
            {
                case MessageLevel.Warning: key = "BrLogWarn"; break;
                case MessageLevel.Error:
                case MessageLevel.Critical: key = "BrLogError"; break;
                default: key = "BrLogInfo"; break;
            }
            var brush = Application.Current != null ? Application.Current.TryFindResource(key) as Brush : null;
            return brush ?? Brushes.Gray;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
