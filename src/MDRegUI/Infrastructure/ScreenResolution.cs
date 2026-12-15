using System;
using System.Globalization;
using MDRegUI.Infrastructure;

namespace MDRegUI.Infrastructure
{
    /// <summary>
    /// 单个屏幕分辨率（沿用上游 ScreenResolution 语义：Fits 判定 + 隐式字符串转换）。
    /// </summary>
    public sealed class ScreenResolution : IComparable<ScreenResolution>
    {
        public int Width { get; private set; }
        public int Height { get; private set; }

        public ScreenResolution(int width, int height)
        {
            this.Width = width;
            this.Height = height;
        }

        public ScreenResolution(string resolution)
        {
            var parts = resolution.Trim().Split('x');
            this.Width = int.Parse(parts[0], CultureInfo.InvariantCulture);
            this.Height = int.Parse(parts[1], CultureInfo.InvariantCulture);
        }

        public override string ToString() { return this.Width + "x" + this.Height; }

        /// <summary>上游语义：this >= child（宽高均不小于）视为容纳。</summary>
        public bool Fits(ScreenResolution child)
        {
            return this.Width >= child.Width && this.Height >= child.Height;
        }

        public int CompareTo(ScreenResolution other)
        {
            if (other == null) { return 1; }
            int w = this.Width.CompareTo(other.Width);
            if (w != 0) { return w; }
            return this.Height.CompareTo(other.Height);
        }

        public static ScreenResolution GetDesktopScreenResolution()
        {
            // Note: declare DPI awareness in the manifest file, otherwise the result is wrong
            int monitor_width = NativeMethods.GetSystemMetrics(NativeConstants.SM_CXSCREEN);
            int monitor_height = NativeMethods.GetSystemMetrics(NativeConstants.SM_CYSCREEN);
            return new ScreenResolution(monitor_width, monitor_height);
        }
    }
}
