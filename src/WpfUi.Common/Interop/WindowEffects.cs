using System;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Interop
{
    /// <summary>
    /// 对 HwndSource 应用 DWM 窗口效果：深色标题栏、系统背景（Mica / Acrylic / Tabbed）、
    /// 圆角偏好、边框与标题栏配色。全部方法在不支持的系统版本上静默降级。
    /// </summary>
    public static class WindowEffects
    {
        private const int DWMSBT_AUTO = 0;
        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_MAINWINDOW = 2;      // Mica
        private const int DWMSBT_TRANSIENTWINDOW = 3; // Acrylic
        private const int DWMSBT_TABBEDWINDOW = 4;

        private const int DWMWCP_DEFAULT = 0;
        private const int DWMWCP_DONOTROUND = 1;
        private const int DWMWCP_ROUND = 2;
        private const int DWMWCP_ROUNDSMALL = 3;

        public static void ApplyDarkTitleBar(IntPtr hwnd, bool dark)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            int value = dark ? 1 : 0;

            // 20 是正式编号；旧 builds 只认 19，两个都试一次最省事
            if (NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
            {
                NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref value, sizeof(int));
            }
        }

        /// <summary>
        /// 应用系统背景。返回 true 表示玻璃背景真的生效了（窗口需要把自身背景设为透明）。
        /// </summary>
        public static bool ApplyBackdrop(IntPtr hwnd, WindowBackdropType backdrop)
        {
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            if (backdrop == WindowBackdropType.None)
            {
                RemoveBackdrop(hwnd);
                return false;
            }

            if (NativeMethods.IsSystemBackdropSupported())
            {
                int value = ToSystemBackdropValue(backdrop);
                if (NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_SYSTEMBACKDROP_TYPE, ref value, sizeof(int)) == 0)
                {
                    // 新属性生效后不要再碰已弃用的 MICA_EFFECT，否则互相覆盖
                    return true;
                }
            }

            // 回退：Win11 21H2 只有布尔型 Mica 开关，Acrylic / Tabbed 无对应能力
            if (backdrop == WindowBackdropType.Mica)
            {
                int enabled = 1;
                return NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_MICA_EFFECT, ref enabled, sizeof(int)) == 0;
            }

            return false;
        }

        public static void RemoveBackdrop(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !NativeMethods.IsSystemBackdropSupported())
            {
                return;
            }

            int none = DWMSBT_NONE;
            NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_SYSTEMBACKDROP_TYPE, ref none, sizeof(int));
        }

        public static void ApplyCornerPreference(IntPtr hwnd, WindowCornerPreference preference)
        {
            if (hwnd == IntPtr.Zero || !NativeMethods.IsRoundedCornerSupported())
            {
                return;
            }

            int value;
            switch (preference)
            {
                case WindowCornerPreference.DoNotRound: value = DWMWCP_DONOTROUND; break;
                case WindowCornerPreference.Round: value = DWMWCP_ROUND; break;
                case WindowCornerPreference.RoundSmall: value = DWMWCP_ROUNDSMALL; break;
                default: value = DWMWCP_DEFAULT; break;
            }

            NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref value, sizeof(int));
        }

        /// <summary>设置窗口边框色；传 null 恢复系统默认，传 <see cref="Colors.Transparent"/> 表示无边框。</summary>
        public static void ApplyBorderColor(IntPtr hwnd, Color? color)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            uint value;
            if (!color.HasValue)
            {
                value = NativeMethods.DWMWA_COLOR_DEFAULT;
            }
            else if (color.Value.A == 0)
            {
                value = NativeMethods.DWMWA_COLOR_NONE;
            }
            else
            {
                // DWM 要求 0x00BBGGRR
                Color c = color.Value;
                value = ((uint)c.B << 16) | ((uint)c.G << 8) | c.R;
            }

            NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_BORDER_COLOR, ref value, sizeof(uint));
        }

        /// <summary>把系统标题栏区域染成指定颜色（自定义标题栏时通常染成透明以让 Mica 透出）。</summary>
        public static void ApplyCaptionColor(IntPtr hwnd, Color? color)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            uint value;
            if (!color.HasValue)
            {
                value = NativeMethods.DWMWA_COLOR_DEFAULT;
            }
            else if (color.Value.A == 0)
            {
                value = NativeMethods.DWMWA_COLOR_NONE;
            }
            else
            {
                Color c = color.Value;
                value = ((uint)c.B << 16) | ((uint)c.G << 8) | c.R;
            }

            NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_CAPTION_COLOR, ref value, sizeof(uint));
        }

        public static void ApplyTitleBarTextColor(IntPtr hwnd, Color? color)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            uint value = color.HasValue
                ? ((uint)color.Value.B << 16) | ((uint)color.Value.G << 8) | color.Value.R
                : NativeMethods.DWMWA_COLOR_DEFAULT;

            NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_TEXT_COLOR, ref value, sizeof(uint));
        }

        /// <summary>
        /// 让系统绘制 / 停止绘制标题栏三键。玻璃帧铺满客户区后，DWM 仍会把原生的
        /// 最小化、最大化、关闭画在自定义按钮之上，摘掉 WS_SYSMENU 它们才消失；
        /// 标题栏交回系统时再把这一位补回去。
        /// </summary>
        public static void SetCaptionButtonsVisible(IntPtr hwnd, bool visible)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            int style = NativeMethods.GetWindowStyle(hwnd);
            bool present = (style & NativeMethods.WS_SYSMENU) != 0;
            if (present == visible)
            {
                return;
            }

            NativeMethods.SetWindowStyle(hwnd, visible ? style | NativeMethods.WS_SYSMENU : style & ~NativeMethods.WS_SYSMENU);

            // 只重算非客户区外观，尺寸、位置、层级、激活都不动
            NativeMethods.SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
        }

        /// <summary>系统三键当前是否还在绘制（供自检与排障）。</summary>
        public static bool AreCaptionButtonsVisible(IntPtr hwnd)
        {
            return hwnd != IntPtr.Zero && (NativeMethods.GetWindowStyle(hwnd) & NativeMethods.WS_SYSMENU) != 0;
        }

        private static int ToSystemBackdropValue(WindowBackdropType backdrop)
        {
            switch (backdrop)
            {
                case WindowBackdropType.Mica: return DWMSBT_MAINWINDOW;
                case WindowBackdropType.Acrylic: return DWMSBT_TRANSIENTWINDOW;
                case WindowBackdropType.Tabbed: return DWMSBT_TABBEDWINDOW;
                case WindowBackdropType.None: return DWMSBT_NONE;
                default: return DWMSBT_AUTO;
            }
        }
    }
}
