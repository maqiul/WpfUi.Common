using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WpfUi.Common.Controls
{
    /// <summary>任务栏按钮上显示的进度状态。数值与 shell 的 <c>TBPFLAG</c> 一致，可直接透传。</summary>
    public enum TaskbarProgressState
    {
        /// <summary>不显示进度。</summary>
        None = 0,

        /// <summary>显示不定进度动画。</summary>
        Indeterminate = 1,

        /// <summary>以常规色显示确定进度。</summary>
        Normal = 2,

        /// <summary>以错误色显示确定进度。</summary>
        Error = 4,

        /// <summary>以暂停色显示确定进度。</summary>
        Paused = 8
    }

    /// <summary>
    /// 在窗口对应的任务栏按钮上显示不定、确定、暂停或错误进度。
    /// 对应 WinformUi 的 <c>FluentTaskbarProgress</c>：同样放进组件托盘、指一个窗口即可，
    /// 数值改动实时生效；区别是句柄取自 <see cref="Window"/>，需等 <c>SourceInitialized</c> 之后才有真实的 Win32 句柄。
    /// </summary>
    [ToolboxItem(true)]
    [Description("在任务栏按钮上显示进度，指一个 Window 即可。")]
    public sealed class FluentTaskbarProgress : Component
    {
        private Window _window;
        private TaskbarProgressState _state;
        private int _value;
        private int _total = 100;
        private bool _subscribed;

        public FluentTaskbarProgress()
        {
        }

        /// <summary>初始化并自动挂到指定容器（设计器组件托盘）上。</summary>
        public FluentTaskbarProgress(IContainer container)
            : this()
        {
            container?.Add(this);
        }

        /// <summary>显示进度的窗口；换窗口会先清掉旧窗口任务栏上的进度。</summary>
        [Category("Behavior")]
        [DefaultValue(null)]
        public Window Window
        {
            get { return _window; }
            set
            {
                if (ReferenceEquals(_window, value))
                {
                    return;
                }

                if (_window != null)
                {
                    Unsubscribe();
                    ApplyCore(_window, TaskbarProgressState.None, 0, 100);
                }

                _window = value;
                if (_window == null)
                {
                    return;
                }

                _window.SourceInitialized += OnWindowSourceInitialized;
                _window.Closed += OnWindowClosed;
                _subscribed = true;
                Apply();
            }
        }

        /// <summary>任务栏进度状态。</summary>
        [Category("Behavior")]
        [DefaultValue(TaskbarProgressState.None)]
        public TaskbarProgressState State
        {
            get { return _state; }
            set
            {
                if (_state == value)
                {
                    return;
                }

                _state = value;
                Apply();
            }
        }

        /// <summary>已完成量，配合 <see cref="Total"/> 使用；负值按 0 处理。</summary>
        [Category("Behavior")]
        [DefaultValue(0)]
        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(0, value);
                if (clamped == _value)
                {
                    return;
                }

                _value = clamped;
                Apply();
            }
        }

        /// <summary>进度总量，非正值按 100 处理。</summary>
        [Category("Behavior")]
        [DefaultValue(100)]
        public int Total
        {
            get { return _total; }
            set
            {
                int normalized = value <= 0 ? 100 : value;
                if (normalized == _total)
                {
                    return;
                }

                _total = normalized;
                Apply();
            }
        }

        /// <summary>当前系统是否提供任务栏进度接口（Windows 7 起）。</summary>
        public static bool IsSupported
        {
            get
            {
                try
                {
                    Version version = Environment.OSVersion.Version;
                    return version.Major > 6 || (version.Major == 6 && version.Minor >= 1);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>按当前状态与数值重下发一次，句柄重建后可手动调用。</summary>
        public void Apply()
        {
            ApplyCore(_window, _state, _value, _total);
        }

        /// <summary>清掉任务栏按钮上的进度，并把 <see cref="State"/> 复位为 <see cref="TaskbarProgressState.None"/>。</summary>
        public void Reset()
        {
            _state = TaskbarProgressState.None;
            Apply();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Unsubscribe();
            }

            base.Dispose(disposing);
        }

        // shell 接口属于窗口所在线程，工作线程上来的更新要转回 UI 线程，不能在子线程另建一个 shell 对象
        private static void ApplyCore(Window window, TaskbarProgressState state, int value, int total)
        {
            if (window == null)
            {
                return;
            }

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                // 窗口还没生成句柄，SourceInitialized 触发时会再补一次
                return;
            }

            Dispatcher dispatcher = window.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(new Action(delegate { ApplyCore(window, state, value, total); }));
                return;
            }

            ApplyToHandle(handle, state, value, total);
        }

        private static void ApplyToHandle(IntPtr handle, TaskbarProgressState state, int value, int total)
        {
            if (!IsSupported)
            {
                return;
            }

            ITaskbarList3 taskbar = GetTaskbar();
            if (taskbar == null)
            {
                return;
            }

            try
            {
                if (taskbar.SetProgressState(handle, (int)state) < 0)
                {
                    return;
                }

                if (state == TaskbarProgressState.Indeterminate || state == TaskbarProgressState.None)
                {
                    return;
                }

                int normalizedTotal = total <= 0 ? 100 : total;
                ulong completed = (ulong)Math.Max(0, Math.Min(value, normalizedTotal));
                taskbar.SetProgressValue(handle, completed, (ulong)normalizedTotal);
            }
            catch (Exception)
            {
                // 接口不可用（老系统、组策略、非 STA 调用）时静默放弃，进度不显示即可
            }
        }

        // 每个 UI 线程一个 shell 对象并常驻：释放它会让任务栏按钮丢掉正在显示的进度条
        [ThreadStatic]
        private static ITaskbarList3 _taskbar;

        private static ITaskbarList3 GetTaskbar()
        {
            if (_taskbar != null)
            {
                return _taskbar;
            }

            try
            {
                Type type = Type.GetTypeFromCLSID(TaskbarListClsid);
                if (type == null)
                {
                    return null;
                }

                ITaskbarList3 taskbar = (ITaskbarList3)Activator.CreateInstance(type);
                if (taskbar.HrInit() == 0)
                {
                    _taskbar = taskbar;
                }
            }
            catch (Exception)
            {
            }

            return _taskbar;
        }

        private void OnWindowSourceInitialized(object sender, EventArgs e)
        {
            Apply();
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            _state = TaskbarProgressState.None;
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            _window.SourceInitialized -= OnWindowSourceInitialized;
            _window.Closed -= OnWindowClosed;
            _subscribed = false;
        }

        private static readonly Guid TaskbarListClsid = new Guid("56FDF344-FD6D-11D0-958A-006097C9A090");

        // ITaskbarList3 必须按继承顺序把基类方法全部重声明，漏一个就会让 SetProgressState 落到错误的槽位上
        [ComImport]
        [Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ITaskbarList3
        {
            [PreserveSig]
            int HrInit();

            [PreserveSig]
            int AddTab(IntPtr hwnd);

            [PreserveSig]
            int DeleteTab(IntPtr hwnd);

            [PreserveSig]
            int ActivateTab(IntPtr hwnd);

            [PreserveSig]
            int SetActiveAlt(IntPtr hwnd);

            [PreserveSig]
            int MarkFullscreenWindow(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool fullscreen);

            [PreserveSig]
            int SetProgressValue(IntPtr hwnd, ulong completed, ulong total);

            [PreserveSig]
            int SetProgressState(IntPtr hwnd, int flags);
        }
    }
}
