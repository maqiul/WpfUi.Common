using System;
using System.Runtime.InteropServices;

namespace WpfUi.Common.Interop
{
    /// <summary>
    /// 窗口效果需要的 Win32 / DWM 入口。手写 P/Invoke（不引入 CsWin32 依赖），
    /// 全部为 Win7/Win10 起可用；Windows 11 专属属性调用点均带版本判定与静默失败。
    /// </summary>
    internal static class NativeMethods
    {
        // DwmSetWindowAttribute 的属性编号
        internal const int DWMWA_TRANSITIONS_FORCEDISABLED = 3;
        internal const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19; // Windows 10 2004 ~ 21H1
        internal const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;    // Windows 10 21H2+
        internal const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        internal const int DWMWA_BORDER_COLOR = 34;
        internal const int DWMWA_CAPTION_COLOR = 35;
        internal const int DWMWA_TEXT_COLOR = 36;
        internal const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        internal const int DWMWA_MICA_EFFECT = 102;               // Windows 11 21H2，22621 起被上面取代

        // DWMWA_COLOR_*
        internal const uint DWMWA_COLOR_DEFAULT = 0xFFFFFFFF;
        internal const uint DWMWA_COLOR_NONE = 0xFFFFFFFE;

        // 窗口样式：自定义标题栏要摘掉 WS_SYSMENU，DWM 才不画原生三键
        internal const int GWL_STYLE = -16;
        internal const int WS_SYSMENU = 0x00080000;

        internal const uint SWP_NOSIZE = 0x0001;
        internal const uint SWP_NOMOVE = 0x0002;
        internal const uint SWP_NOZORDER = 0x0004;
        internal const uint SWP_NOACTIVATE = 0x0010;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        internal static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        internal static extern int GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        internal static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        /// <summary>
        /// 读 GWL_STYLE。64 位上只有 Ptr 版是真导出、32 位上根本没有 Ptr 导出，
        /// 所以按指针宽度分派；样式本身是 32 位值，取低 32 位即可。
        /// </summary>
        internal static int GetWindowStyle(IntPtr hWnd)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, GWL_STYLE).ToInt32() : GetWindowLong32(hWnd, GWL_STYLE);
        }

        internal static void SetWindowStyle(IntPtr hWnd, int style)
        {
            if (IntPtr.Size == 8)
            {
                SetWindowLongPtr64(hWnd, GWL_STYLE, new IntPtr(style));
            }
            else
            {
                SetWindowLong32(hWnd, GWL_STYLE, style);
            }
        }

        /// <summary>Windows 11 22H2（build 22621）起 DWMWA_SYSTEMBACKDROP_TYPE 才可用。</summary>
        internal static bool IsSystemBackdropSupported()
        {
            return TryGetWindowsBuild(out int build) && build >= 22621;
        }

        /// <summary>Windows 10 1809（build 17763）起支持圆角与深色标题栏。</summary>
        internal static bool IsRoundedCornerSupported()
        {
            return TryGetWindowsBuild(out int build) && build >= 17763;
        }

        private static bool TryGetWindowsBuild(out int build)
        {
            build = 0;
            try
            {
                // Environment.OSVersion.Version.Build 在带 manifest 的进程中返回真实内部版本号
                build = Environment.OSVersion.Version.Build;
                return build > 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
