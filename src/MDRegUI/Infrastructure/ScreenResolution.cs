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
            ScreenResolution parsed;
            if (!TryParse(resolution, out parsed))
            {
                throw new FormatException("Invalid resolution string: " + resolution);
            }
            this.Width = parsed.Width;
            this.Height = parsed.Height;
        }

        /// <summary>
        /// 健壮解析：兼容 x / X / × 三种分隔符；任一维非法或 ≤0 返回 false。
        /// 供配置层校验 MaxGameResolution / FallbackGameResolution，避免玩家手改 cfg 时崩溃。
        /// </summary>
        public static bool TryParse(string resolution, out ScreenResolution result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(resolution)) { return false; }
            string normalized = resolution.Trim().Replace('X', 'x').Replace('×', 'x');
            var parts = normalized.Split(new char[] { 'x' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) { return false; }
            int w, h;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out w)) { return false; }
            if (!int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) { return false; }
            if (w <= 0 || h <= 0) { return false; }
            result = new ScreenResolution(w, h);
            return true;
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
