using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;

namespace WpfUi.Common.Theming
{
    /// <summary>
    /// 监听系统的主题 / 强调色变化，在「跟随系统」模式下自动换肤。
    /// 通过给窗口挂 <see cref="HwndSource"/> 消息钩子实现，不依赖 Microsoft.Win32.SystemEvents
    /// （.NET 6+ 需要额外程序集，这里避免引入）。
    /// </summary>
    public static class SystemThemeWatcher
    {
        private const int WM_SYSCOLORCHANGE = 0x0015;
        private const int WM_THEMECHANGED = 0x0131;
        private const int WM_SETTINGCHANGE = 0x0312;
        private const int WM_DWMCOLORIZATIONCOLORCHANGED = 0x0320;

        private static readonly List<WatchedWindow> Watched = new List<WatchedWindow>();

        /// <summary>
        /// 开始监听指定窗口的系统消息。<c>FluentWindow</c> 在
        /// <see cref="Window.OnSourceInitialized"/> 里已默认调用；普通 <see cref="Window"/>
        /// 若也想跟随系统，可在同一时机调用本方法。
        /// </summary>
        public static void Watch(Window window)
        {
            if (window == null)
            {
                return;
            }

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            // 静态表里存的是窗口条目：窗口没走 Closed 就被丢弃时，条目连同它强引用的
            // HwndSource 会一直留在表上，故每次登记先清一遍已经失效的
            for (int i = Watched.Count - 1; i >= 0; i--)
            {
                WatchedWindow entry = Watched[i];
                if (entry.Target == null)
                {
                    entry.Remove();
                    Watched.RemoveAt(i);
                    continue;
                }

                if (entry.Matches(window))
                {
                    return;
                }
            }

            HwndSource source = HwndSource.FromHwnd(handle);
            if (source == null)
            {
                return;
            }

            source.AddHook(WndProc);
            Watched.Add(new WatchedWindow(window, source));
        }

        /// <summary>停止监听并摘除钩子；窗口关闭时会自动调用。</summary>
        public static void Unwatch(Window window)
        {
            for (int i = Watched.Count - 1; i >= 0; i--)
            {
                if (Watched[i].Matches(window))
                {
                    Watched[i].Remove();
                    Watched.RemoveAt(i);
                }
            }
        }

        private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            switch (msg)
            {
                case WM_DWMCOLORIZATIONCOLORCHANGED:
                    // 强调色变化与深浅色无关，任何模式下都应重新派生
                    ApplicationThemeManager.RefreshAccent();
                    break;

                case WM_SETTINGCHANGE:
                case WM_SYSCOLORCHANGE:
                case WM_THEMECHANGED:
                    ApplicationThemeManager.RefreshSystemColors();
                    break;
            }

            return IntPtr.Zero;
        }

        private sealed class WatchedWindow
        {
            private readonly WeakReference _window;
            private readonly HwndSource _source;

            public WatchedWindow(Window window, HwndSource source)
            {
                _window = new WeakReference(window);
                _source = source;
                window.Closed += OnClosed;
            }

            /// <summary>窗口是否还在（被回收即 null，条目该清）。</summary>
            public Window Target
            {
                get { return _window.Target as Window; }
            }

            public bool Matches(Window window)
            {
                return ReferenceEquals(_window.Target, window);
            }

            public void Remove()
            {
                Window window = _window.Target as Window;
                if (window != null)
                {
                    window.Closed -= OnClosed;
                }

                if (_source != null)
                {
                    try
                    {
                        _source.RemoveHook(WndProc);
                    }
                    catch (ObjectDisposedException)
                    {
                        // 窗口销毁时句柄已释放，钩子随之失效
                    }
                }
            }

            private void OnClosed(object sender, EventArgs e)
            {
                Unwatch((Window)sender);
            }
        }
    }
}
