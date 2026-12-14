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
        internal const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;       // DWM 实际绘制的外框（设备像素，不含最大化时越界的那圈阴影）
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

        [DllImport("dwmapi.dll", PreserveSig = true)]
        internal static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out NativeRect pvAttribute, int cbAttribute);

        /// <summary>Win32 <c>RECT</c>，设备像素。</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        internal static extern int GetDpiForWindow(IntPtr hwnd);

        /// <summary>ntdll 导出的真实版本号读取，不受应用清单 compatibility shim 影响。</summary>
        [DllImport("ntdll.dll")]
        private static extern int RtlGetVersion(ref OsVersionInfoEx versionInfoEx);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OsVersionInfoEx
        {
            public int dwOSVersionInfoSize;
            public int dwMajorVersion;
            public int dwMinorVersion;
            public int dwBuildNumber;
            public int dwPlatformId;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;

            public ushort wServicePackMajor;
            public ushort wServicePackMinor;
            public ushort wSuiteMask;
            public byte wProductType;
            public byte wReserved;
        }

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

        private static int _cachedBuild;

        private static bool TryGetWindowsBuild(out int build)
        {
            build = WindowsBuild();
            return build > 0;
        }

        /// <summary>
        /// 真实系统内部版本号。<see cref="Environment.OSVersion"/> 在 .NET Framework 上取的是
        /// GetVersionEx，受宿主应用清单 supportedOS 声明限制：没声明 Win10/11 兼容的 net46 程序
        /// 永远读到 6.2.9200，Mica、圆角、深色标题栏会被误判成「系统不支持」而整体退回经典外观。
        /// 故改走不经兼容性垫片（compatibility shim）的 ntdll!RtlGetVersion，取不到才退回 OSVersion。
        /// </summary>
        private static int WindowsBuild()
        {
            if (_cachedBuild != 0)
            {
                return _cachedBuild;
            }

            int build = 0;
            try
            {
                OsVersionInfoEx info = new OsVersionInfoEx();
                info.dwOSVersionInfoSize = Marshal.SizeOf(typeof(OsVersionInfoEx));
                if (RtlGetVersion(ref info) == 0 && info.dwBuildNumber > 0)
                {
                    build = info.dwBuildNumber;
                }
            }
            catch (Exception)
            {
                build = 0;
            }

            if (build == 0)
            {
                try
                {
                    build = Environment.OSVersion.Version.Build;
                }
                catch (Exception)
                {
                    build = 0;
                }
            }

            _cachedBuild = build;
            return build;
        }
    }
}
