using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WpfUi.Common.Interop;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 系统托盘（通知区域）图标组件：tooltip、图标、主题化右键菜单、气球提示与逐键鼠标事件。
    /// 对应 WinformUi 的 <c>FluentNotifyIcon</c>。
    /// <para>
    /// 与蓝本的映射（蓝本整个包了一层 <c>System.Windows.Forms.NotifyIcon</c>，本库是纯 WPF，
    /// 既不能引 WinForms 也不能引 System.Drawing，于是直接落到 shell 托盘的 Win32 接口上，
    /// P/Invoke 与结构体见 <see cref="ShellNotifyIcon"/>）：
    /// <list type="bullet">
    /// <item><description><c>NotifyIcon.Text</c> → 同名 <see cref="TooltipText"/>，同样截断到 63 字符（<c>szTip</c> 是 64 个 WCHAR，含结尾 0）。</description></item>
    /// <item><description><c>NotifyIcon.Icon</c>（<c>System.Drawing.Icon</c>）→ <see cref="ImageSource"/> 型的 <see cref="Icon"/>；HICON 由 <c>CreateIconIndirect</c>（底朝上的 32bpp 颜色面 + 1bpp 掩码面）自己造，失败时退到 <c>CreateIcon</c>，全程不碰 System.Drawing。</description></item>
    /// <item><description><c>SetIcon(Bitmap)</c> → <see cref="SetIcon(BitmapSource)"/>，另有 <see cref="SetIconFromIco"/> 直接吃 .ico 字节流走 <c>CreateIconFromResourceEx</c>。</description></item>
    /// <item><description><c>FluentContextMenuStrip</c> → 本库的 <see cref="FluentContextMenu"/>（<c>Menu</c> 属性），右键时在光标处弹出，复用既有菜单外观，不自建浮层。</description></item>
    /// <item><description><c>ToolTipIcon</c>（WinForms 枚举）→ 本库的 <see cref="FluentToolTipIcon"/>，数值与 <c>NIIF_*</c> 对齐。</description></item>
    /// <item><description><c>Application.OpenForms</c> 里挑第一个窗体 <c>Activate()</c> → <see cref="Application.Windows"/> 里挑第一个可见 <see cref="Window"/>，最小化先还原。</description></item>
    /// <item><description>鼠标 / 气球事件：蓝本靠 WinForms 的 <c>MouseClick</c> / <c>BalloonTip*</c>，这里由消息窗口收 <c>WM_APP</c> 回调后按 <c>lParam</c> 低 16 位的鼠标消息翻译。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 消息接收：<see cref="HwndSource"/> + <see cref="HwndSourceParameters"/> 造一个父窗口为
    /// <c>HWND_MESSAGE</c> 的消息窗口（不显示、不进 Z 序），尺寸 0×0。<c>HwndSource</c> 的回调在
    /// 创建它的线程上派发，所以 <see cref="Register"/> 应当在 UI 线程调用；弹菜单前会切回菜单自己的
    /// <see cref="Dispatcher"/>。生命周期上，进程退出、<c>Application.Exit</c>、explorer 重启
    /// （<c>TaskbarCreated</c> 广播）都做了处理，<see cref="Dispose(bool)"/> 里删图标、摘钩子、释放 HICON。
    /// </para>
    /// </summary>
    [DefaultEvent("LeftClick")]
    [ToolboxItem(true)]
    [Description("Fluent 系统托盘图标：tooltip、气球提示与主题化右键菜单。")]
    public class FluentNotifyIcon : Component
    {
        /// <summary><c>szTip</c> 可容纳的有效字符数（64 个 WCHAR 去掉结尾 0）。</summary>
        public const int TooltipMaxLength = 63;

        /// <summary><c>szInfo</c> 可容纳的有效字符数（256 个 WCHAR 去掉结尾 0）。</summary>
        public const int BalloonTextMaxLength = 255;

        /// <summary><c>szInfoTitle</c> 可容纳的有效字符数（64 个 WCHAR 去掉结尾 0）。</summary>
        public const int BalloonTitleMaxLength = 63;

        /// <summary>同一消息窗口内的图标标识，本库固定 1（一个组件一个图标）。</summary>
        private const int IconId = 1;

        /// <summary>消息窗口类名，只为调试时的窗口文本好看。</summary>
        private const string MessageWindowName = "WpfUiCommonFluentNotifyIconMessageWindow";

        // WS_CHILD 与 HWND_MESSAGE 搭配是消息窗口的常规写法；失败时回退成 0 样式的顶层隐形窗口
        private const int WS_CHILD = unchecked((int)0x40000000);

        /// <summary>悬浮文本（原文照存，写进 shell 时才截断，避免 setter 把用户的值改坏）。</summary>
        private string _tooltipText = string.Empty;

        /// <summary>图标源（WPF 原生 <see cref="ImageSource"/>，对应蓝本的 <c>System.Drawing.Icon</c>）。</summary>
        private ImageSource _icon;

        /// <summary>直接给出的 .ico 字节流；有值时优先于 <see cref="_icon"/>。</summary>
        private byte[] _iconBytes;

        /// <summary>右键弹出的菜单（本库的 <see cref="FluentContextMenu"/>，外观复用既有样式）。</summary>
        private FluentContextMenu _menu;

        /// <summary>左键点击是否把主窗口唤到前台。</summary>
        private bool _focusOnLeftClick = true;

        /// <summary>右键是否弹出菜单。</summary>
        private bool _menuOnRightClick = true;

        /// <summary>气球提示的期望停留时长。</summary>
        private TimeSpan _balloonTimeout = TimeSpan.FromSeconds(3);

        /// <summary>承载托盘回调消息的窗口宿主（消息窗口，失败时是顶层隐形窗口）。</summary>
        private HwndSource _source;

        /// <summary><see cref="_source"/> 的窗口句柄，作为 <c>NOTIFYICONDATA.hWnd</c>。</summary>
        private IntPtr _handle = IntPtr.Zero;

        /// <summary>当前交给 shell 的图标句柄，切图与释放时都要 <c>DestroyIcon</c>。</summary>
        private IntPtr _iconHandle = IntPtr.Zero;

        /// <summary>广播消息 <c>TaskbarCreated</c> 的编号，用于 explorer 重启后重新注册。</summary>
        private int _taskbarCreatedMessage;

        /// <summary>是否已经 <c>NIM_ADD</c> 成功（<see cref="IsRegistered"/> 的后端字段）。</summary>
        private bool _registered;

        /// <summary>shell 是否会回 <c>*DBLCLK</c>（版本 4 生效时为真）。</summary>
        private bool _shellReportsDoubleClick;

        /// <summary>是否已挂上 <c>Application.Exit</c> / 进程退出钩子，避免重复订阅。</summary>
        private bool _applicationExitHooked;

        /// <summary><see cref="Dispose"/> 重入保护。</summary>
        private bool _disposed;

        // 版本低于 4 时 shell 不给 *DBLCLK，自己按双击间隔判定
        private int _lastUpButton = -1;
        private int _lastUpTick;

        // 版本 4 下 shell 忽略 uTimeout，用定时器把「超时关闭」补回蓝本语义
        private DispatcherTimer _balloonTimer;
        private bool _balloonShown;

        /// <summary>创建托盘图标组件（未注册，需调用 <see cref="Register"/> 或把 <see cref="Visible"/> 置真）。</summary>
        public FluentNotifyIcon()
        {
            // 进程退出前必须 NIM_DELETE，否则 explorer 里会残留「幽灵图标」（句柄已失效但还在托盘占位）
            AppDomain.CurrentDomain.ProcessExit += new EventHandler(OnProcessExit);
        }

        /// <summary>指针停在托盘图标上时显示的文本。对应蓝本的 <c>TooltipText</c>。</summary>
        [Category("Behavior")]
        [DefaultValue("")]
        [Localizable(true)]
        public string TooltipText
        {
            get { return _tooltipText; }
            set
            {
                _tooltipText = value ?? string.Empty;
                if (_registered)
                {
                    Modify(ShellNotifyIcon.NIF_TIP | ShellNotifyIcon.NIF_ICON);
                }
            }
        }

        /// <summary>
        /// 托盘图标。蓝本是 <c>System.Drawing.Icon</c>，这里换成 WPF 原生的 <see cref="ImageSource"/>：
        /// 位图、<see cref="DrawingImage"/> 都可以，内部按系统图标尺寸取像素造 HICON。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(null)]
        public ImageSource Icon
        {
            get { return _icon; }
            set
            {
                _icon = value;
                _iconBytes = null;
                UpdateIconHandle();
            }
        }

        /// <summary>
        /// 便捷方法：由位图设托盘图标，对应蓝本的 <c>SetIcon(Bitmap)</c>（WPF 侧就是 <see cref="BitmapSource"/>）。
        /// </summary>
        /// <param name="bitmap">位图；传 null 表示清除图标。</param>
        public void SetIcon(BitmapSource bitmap)
        {
            Icon = bitmap;
        }

        /// <summary>
        /// 便捷方法：直接给出 .ico 文件字节流，走 <c>CreateIconFromResourceEx</c>（与蓝本「用应用图标或自定义 .ico」等价）。
        /// 多帧时挑最接近系统图标尺寸的一帧；遇到 <c>CreateIconFromResourceEx</c> 不认的 PNG 帧会自动回退到像素重建。
        /// </summary>
        /// <param name="icoBytes">.ico 文件的完整字节内容；传 null 或空数组表示清除图标。</param>
        public void SetIconFromIco(byte[] icoBytes)
        {
            _icon = null;
            _iconBytes = icoBytes;
            UpdateIconHandle();
        }

        /// <summary>
        /// 右键弹出的菜单。蓝本是 <c>FluentContextMenuStrip</c>，本库对应 <see cref="FluentContextMenu"/>；
        /// 外观完全复用本库既有样式（菜单浮层外壳由 <c>Themes/Controls/FluentMenu.xaml</c> 统一提供，
        /// 深浅色随 <see cref="WpfUi.Common.Theming.ApplicationThemeManager"/> 自动切换），这里不再新造任何浮层。
        /// <see cref="MenuOnRightClick"/> 为假时不会弹出，只发 <see cref="RightClick"/> 事件。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(null)]
        public FluentContextMenu Menu
        {
            get { return _menu; }
            set { _menu = value; }
        }

        /// <summary>左键点击时把应用主窗口唤到前台。对应蓝本的 <c>FocusOnLeftClick</c>。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("左键点击时还原并激活应用的第一个可见窗口。")]
        public bool FocusOnLeftClick
        {
            get { return _focusOnLeftClick; }
            set { _focusOnLeftClick = value; }
        }

        /// <summary>右键时弹出 <see cref="Menu"/>。对应蓝本的 <c>MenuOnRightClick</c>。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        public bool MenuOnRightClick
        {
            get { return _menuOnRightClick; }
            set { _menuOnRightClick = value; }
        }

        /// <summary>
        /// 气球提示的停留时长，对应蓝本的 <c>BalloonTimeout</c>。
        /// shell 在版本 4 下会忽略 <c>uTimeout</c>，因此本库额外用定时器在时长到点后主动撤掉气球。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(typeof(TimeSpan), "00:00:03")]
        public TimeSpan BalloonTimeout
        {
            get { return _balloonTimeout; }
            set { _balloonTimeout = value; }
        }

        /// <summary>图标当前是否已注册进通知区域。蓝本写成表达式体属性，本库风格要求完整属性体。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsRegistered
        {
            get { return _registered; }
        }

        /// <summary>显示 / 隐藏托盘图标，等价于 <see cref="Register"/> / <see cref="Unregister"/>。</summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        public bool Visible
        {
            get { return _registered; }
            set
            {
                if (value)
                {
                    Register();
                }
                else
                {
                    Unregister();
                }
            }
        }

        /// <summary>左键单击。</summary>
        [Category("Behavior")]
        [Description("托盘图标左键单击。")]
        public event RoutedNotifyIconEventHandler LeftClick;

        /// <summary>左键双击。</summary>
        [Category("Behavior")]
        [Description("托盘图标左键双击。")]
        public event RoutedNotifyIconEventHandler LeftDoubleClick;

        /// <summary>右键单击（弹出 <see cref="Menu"/> 的同时触发）。</summary>
        [Category("Behavior")]
        [Description("托盘图标右键单击。")]
        public event RoutedNotifyIconEventHandler RightClick;

        /// <summary>右键双击。</summary>
        [Category("Behavior")]
        [Description("托盘图标右键双击。")]
        public event RoutedNotifyIconEventHandler RightDoubleClick;

        /// <summary>中键单击。</summary>
        [Category("Behavior")]
        [Description("托盘图标中键单击。")]
        public event RoutedNotifyIconEventHandler MiddleClick;

        /// <summary>中键双击。</summary>
        [Category("Behavior")]
        [Description("托盘图标中键双击。")]
        public event RoutedNotifyIconEventHandler MiddleDoubleClick;

        /// <summary>气球提示出现后触发，对应蓝本的 <c>BalloonTipShown</c>。</summary>
        [Category("Behavior")]
        [Description("气球提示出现。")]
        public event EventHandler BalloonTipShown;

        /// <summary>气球提示关闭（用户关掉或超时）后触发，对应蓝本的 <c>BalloonTipClosed</c>。</summary>
        [Category("Behavior")]
        [Description("气球提示关闭。")]
        public event EventHandler BalloonTipClosed;

        /// <summary>用户点击气球提示后触发，对应蓝本的 <c>BalloonTipClicked</c>。</summary>
        [Category("Behavior")]
        [Description("用户点击气球提示。")]
        public event EventHandler BalloonTipClicked;

        /// <summary>把图标注册到通知区域。重复调用是幂等的（已注册时改为更新）。</summary>
        public void Register()
        {
            if (_disposed)
            {
                return;
            }

            EnsureMessageWindow();
            HookApplicationExit();

            bool wasRegistered = _registered;
            _registered = true;

            if (!wasRegistered)
            {
                ShellNotifyIcon.NotifyIconData data = BuildData(ShellNotifyIcon.NIF_MESSAGE | ShellNotifyIcon.NIF_ICON | ShellNotifyIcon.NIF_TIP);
                if (!ShellNotifyIcon.Shell_NotifyIcon(ShellNotifyIcon.NIM_ADD, ref data))
                {
                    // 加不进去（explorer 正在重启等）就别把状态记成已注册，下次 Register() 重试
                    _registered = false;
                    return;
                }

                // 请求版本 4：shell 会直接回传 *DBLCLK 与 NIN_*。老 shell / 缺 comctl32 v6 清单时失败，
                // 失败也无妨——双击改由本库按 GetDoubleClickTime 自己判定。
                ShellNotifyIcon.NotifyIconData version = BuildData(ShellNotifyIcon.NIF_MESSAGE);
                version.uTimeoutOrVersion = ShellNotifyIcon.NOTIFYICON_VERSION_4;
                _shellReportsDoubleClick = ShellNotifyIcon.Shell_NotifyIcon(ShellNotifyIcon.NIM_SETVERSION, ref version);
            }
            else
            {
                Modify(ShellNotifyIcon.NIF_MESSAGE | ShellNotifyIcon.NIF_ICON | ShellNotifyIcon.NIF_TIP);
            }
        }

        /// <summary>从通知区域移除图标。移除后可以再次 <see cref="Register"/>。</summary>
        public void Unregister()
        {
            if (!_registered)
            {
                return;
            }

            StopBalloonTimer();
            DeleteFromShell();
            _registered = false;
            _shellReportsDoubleClick = false;
            _lastUpButton = -1;
        }

        /// <summary>显示一个只带当前 <see cref="TooltipText"/> 作标题的气球提示。</summary>
        /// <param name="timeout">停留时长；shell 自身还会按系统策略钳制上下界。</param>
        public void ShowBalloonTip(TimeSpan timeout)
        {
            ShowBalloonTip(timeout, _tooltipText, string.Empty, FluentToolTipIcon.Info);
        }

        /// <summary>显示带标题、正文与图标的气球提示，对应蓝本的同名重载。</summary>
        /// <param name="timeout">停留时长。</param>
        /// <param name="title">气球标题（截断到 <see cref="BalloonTitleMaxLength"/>）。</param>
        /// <param name="message">气球正文（截断到 <see cref="BalloonTextMaxLength"/>）。</param>
        /// <param name="icon">气球图标，语义与 WinForms 的 <c>ToolTipIcon</c> 一致，默认 <see cref="FluentToolTipIcon.Info"/>。</param>
        public void ShowBalloonTip(TimeSpan timeout, string title, string message, FluentToolTipIcon icon = FluentToolTipIcon.Info)
        {
            if (!_registered)
            {
                return;
            }

            ShellNotifyIcon.NotifyIconData data = BuildData(ShellNotifyIcon.NIF_INFO | ShellNotifyIcon.NIF_ICON | ShellNotifyIcon.NIF_TIP);
            data.szInfo = Truncate(message, BalloonTextMaxLength);
            data.szInfoTitle = Truncate(title, BalloonTitleMaxLength);
            data.dwInfoFlags = ToInfoFlags(icon);

            int milliseconds = timeout <= TimeSpan.Zero ? 0 : (int)Math.Min(int.MaxValue, timeout.TotalMilliseconds);
            data.uTimeoutOrVersion = milliseconds;

            _balloonShown = true;
            ShellNotifyIcon.Shell_NotifyIcon(ShellNotifyIcon.NIM_MODIFY, ref data);
            ScheduleBalloonHide(milliseconds);
        }

        /// <summary>注销托盘图标、释放 HICON 与消息窗口。对应蓝本的 <c>Dispose(bool)</c>。</summary>
        /// <param name="disposing">true 表示由 <c>IDisposable.Dispose</c> 显式触发。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;

                AppDomain.CurrentDomain.ProcessExit -= new EventHandler(OnProcessExit);
                Application application = Application.Current;
                if (application != null && _applicationExitHooked)
                {
                    application.Exit -= new ExitEventHandler(OnApplicationExit);
                    _applicationExitHooked = false;
                }

                Unregister();
                ReleaseIconHandle();
                DestroyMessageWindow();
            }

            base.Dispose(disposing);
        }

        /// <summary>把 <see cref="FluentToolTipIcon"/> 映射到 <c>NIIF_*</c> 位。</summary>
        private static int ToInfoFlags(FluentToolTipIcon icon)
        {
            switch (icon)
            {
                case FluentToolTipIcon.None:
                    return ShellNotifyIcon.NIIF_NONE;

                case FluentToolTipIcon.Warning:
                    return ShellNotifyIcon.NIIF_WARNING;

                case FluentToolTipIcon.Error:
                    return ShellNotifyIcon.NIIF_ERROR;

                default:
                    return ShellNotifyIcon.NIIF_INFO;
            }
        }

        /// <summary>按 shell 的上限截断文本，避免 marshal 定长缓冲区时越界（蓝本的 <c>Truncate</c>）。</summary>
        private static string Truncate(string value, int maxChars)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return value.Length > maxChars ? value.Substring(0, maxChars) : value;
        }

        /// <summary>组装 <c>NOTIFYICONDATAW</c>：<c>cbSize</c> 一律用 <c>Marshal.SizeOf</c> 取运行时真实尺寸。</summary>
        private ShellNotifyIcon.NotifyIconData BuildData(int flags)
        {
            ShellNotifyIcon.NotifyIconData data = new ShellNotifyIcon.NotifyIconData();
            ShellNotifyIcon.PrepareSize(ref data);
            data.hWnd = _handle;
            data.uID = IconId;
            data.uFlags = flags;
            data.uCallbackMessage = ShellNotifyIcon.WM_TRAY_CALLBACK;
            data.hIcon = _iconHandle;
            data.szTip = Truncate(_tooltipText, TooltipMaxLength);
            data.szInfo = string.Empty;
            data.szInfoTitle = string.Empty;
            data.uTimeoutOrVersion = 0;
            data.dwInfoFlags = 0;
            return data;
        }

        /// <summary>按 <paramref name="flags"/> 做一次 NIM_MODIFY。</summary>
        private void Modify(int flags)
        {
            if (!_registered || _handle == IntPtr.Zero)
            {
                return;
            }

            ShellNotifyIcon.NotifyIconData data = BuildData(flags);
            ShellNotifyIcon.Shell_NotifyIcon(ShellNotifyIcon.NIM_MODIFY, ref data);
        }

        /// <summary>从 shell 摘掉图标。可以在任意线程调用（不触碰 <see cref="HwndSource"/>，只发一次 NIM_DELETE）。</summary>
        private void DeleteFromShell()
        {
            if (_handle == IntPtr.Zero)
            {
                return;
            }

            try
            {
                ShellNotifyIcon.NotifyIconData data = BuildData(0);
                ShellNotifyIcon.Shell_NotifyIcon(ShellNotifyIcon.NIM_DELETE, ref data);
            }
            catch (Exception)
            {
                // 退出路径上 shell 可能已经不可用，忽略即可
            }
        }

        /// <summary>建消息窗口（父窗口 <c>HWND_MESSAGE</c>），失败则退化为 0×0 的顶层隐形窗口。</summary>
        private void EnsureMessageWindow()
        {
            if (_source != null && _handle != IntPtr.Zero)
            {
                return;
            }

            try
            {
                // 消息窗口：父窗口 HWND_MESSAGE + WS_CHILD，尺寸 0×0 且不带 WS_VISIBLE，因此不会出现在任务栏或桌面上。
                HwndSourceParameters parameters = new HwndSourceParameters(MessageWindowName, 0, 0);
                parameters.PositionX = 0;
                parameters.PositionY = 0;
                parameters.WindowStyle = WS_CHILD;
                parameters.ParentWindow = ShellNotifyIcon.HWND_MESSAGE;
                _source = new HwndSource(parameters);
            }
            catch (Exception)
            {
                _source = null;
            }

            if (_source == null)
            {
                // 个别环境（Dispatcher 状态异常 / 无窗口站）下建不出消息窗口，退化成不进 Z 序的隐形顶层窗口
                HwndSourceParameters fallback = new HwndSourceParameters(MessageWindowName, 0, 0);
                fallback.WindowStyle = 0;
                _source = new HwndSource(fallback);
            }

            _handle = _source.Handle;
            _source.AddHook(new HwndSourceHook(WndProc));

            if (_taskbarCreatedMessage == 0)
            {
                _taskbarCreatedMessage = ShellNotifyIcon.RegisterWindowMessage(ShellNotifyIcon.TASKBAR_CREATED_MESSAGE);
            }
        }

        /// <summary>摘钩子并销毁消息窗口。</summary>
        private void DestroyMessageWindow()
        {
            HwndSource source = _source;
            _source = null;
            _handle = IntPtr.Zero;
            if (source == null)
            {
                return;
            }

            try
            {
                source.RemoveHook(new HwndSourceHook(WndProc));
            }
            catch (Exception)
            {
                // 窗口已销毁时钩子随之失效
            }

            try
            {
                source.Dispose();
            }
            catch (Exception)
            {
                // 同上
            }
        }

        /// <summary>消息窗口过程：把托盘回调消息翻译成事件，顺带处理 explorer 重启。</summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (_taskbarCreatedMessage != 0 && msg == _taskbarCreatedMessage)
            {
                // explorer 崩溃 / 重启后托盘里的图标全没了，注册状态要重建一遍
                if (_registered)
                {
                    _registered = false;
                    Register();
                }

                handled = false;
                return IntPtr.Zero;
            }

            if (msg != ShellNotifyIcon.WM_TRAY_CALLBACK)
            {
                return IntPtr.Zero;
            }

            // lParam 低 16 位是鼠标 / NIN_* 消息号；x64 上 lParam 是 64 位，必须先按 long 取低位再转 int
            int mouseMessage = unchecked((int)(lParam.ToInt64() & 0xFFFF));
            HandleTrayMessage(mouseMessage);
            handled = true;
            return IntPtr.Zero;
        }

        /// <summary>分发托盘回调消息。</summary>
        private void HandleTrayMessage(int mouseMessage)
        {
            switch (mouseMessage)
            {
                case ShellNotifyIcon.WM_LBUTTONUP:
                    HandleButtonUp(0, LeftClick, LeftDoubleClick, true);
                    break;

                case ShellNotifyIcon.WM_LBUTTONDBLCLK:
                    _shellReportsDoubleClick = true;
                    Raise(LeftDoubleClick);
                    break;

                case ShellNotifyIcon.WM_RBUTTONUP:
                    HandleButtonUp(1, RightClick, RightDoubleClick, false);
                    ShowMenu();
                    break;

                case ShellNotifyIcon.WM_RBUTTONDBLCLK:
                    _shellReportsDoubleClick = true;
                    Raise(RightDoubleClick);
                    break;

                case ShellNotifyIcon.WM_MBUTTONUP:
                    HandleButtonUp(2, MiddleClick, MiddleDoubleClick, false);
                    break;

                case ShellNotifyIcon.WM_MBUTTONDBLCLK:
                    _shellReportsDoubleClick = true;
                    Raise(MiddleDoubleClick);
                    break;

                case ShellNotifyIcon.NIN_BALLOONSHOW:
                    _balloonShown = true;
                    RaiseBalloon(BalloonTipShown);
                    break;

                case ShellNotifyIcon.NIN_BALLOONHIDE:
                case ShellNotifyIcon.NIN_BALLOONTIMEOUT:
                    if (_balloonShown)
                    {
                        _balloonShown = false;
                        StopBalloonTimer();
                        RaiseBalloon(BalloonTipClosed);
                    }

                    break;

                case ShellNotifyIcon.NIN_BALLOONUSERCLICK:
                    RaiseBalloon(BalloonTipClicked);
                    break;
            }
        }

        /// <summary>
        /// 处理按键抬起：总是发单击事件；若 shell 没给 <c>*DBLCLK</c>（版本 &lt; 4），
        /// 再按 <c>GetDoubleClickTime</c> 自己判定双击——与蓝本（WinForms 每次抬起都发 Click、
        /// 双击额外再发一次 DoubleClick）语义一致。
        /// </summary>
        private void HandleButtonUp(int button, RoutedNotifyIconEventHandler clickHandler, RoutedNotifyIconEventHandler doubleClickHandler, bool focusMain)
        {
            Raise(clickHandler);
            if (focusMain && _focusOnLeftClick)
            {
                FocusMainWindow();
            }

            int now = Environment.TickCount;
            int previous = _lastUpTick;
            int previousButton = _lastUpButton;
            _lastUpButton = button;
            _lastUpTick = now;

            if (_shellReportsDoubleClick)
            {
                return;
            }

            int interval = unchecked((int)(long)ShellNotifyIcon.GetDoubleClickTime());
            if (previousButton == button && unchecked(now - previous) <= interval)
            {
                Raise(doubleClickHandler);
                _lastUpButton = -1; // 三连点不再重复报双击
            }
        }

        /// <summary>触发一个 <see cref="RoutedNotifyIconEventHandler"/> 事件。</summary>
        private void Raise(RoutedNotifyIconEventHandler handler)
        {
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>触发一个 <see cref="EventHandler"/> 事件。</summary>
        private void RaiseBalloon(EventHandler handler)
        {
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>在光标位置弹出 <see cref="Menu"/>。回调线程若不是菜单所属线程，切回它的 Dispatcher。</summary>
        private void ShowMenu()
        {
            FluentContextMenu menu = _menu;
            if (menu == null || !_menuOnRightClick)
            {
                return;
            }

            Dispatcher dispatcher = menu.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { ShowMenu(); }));
                return;
            }

            try
            {
                Window owner = ResolveMainWindow(false);
                if (owner != null)
                {
                    menu.PlacementTarget = owner;

                    // 托盘消息窗口没有前台权限；把真正的业务窗口提到前面，浮层才能在点击别处时正常关闭
                    IntPtr ownerHandle = new WindowInteropHelper(owner).Handle;
                    if (ownerHandle != IntPtr.Zero)
                    {
                        ShellNotifyIcon.SetForegroundWindow(ownerHandle);
                    }
                }
                else
                {
                    ShellNotifyIcon.SetForegroundWindow(_handle);
                }

                menu.Placement = PlacementMode.MousePoint;
                menu.IsOpen = true;
            }
            catch (Exception)
            {
                // 没有可用可视化宿主（应用已关窗等）时静默跳过，不影响事件本身
            }
        }

        /// <summary>左键单击时还原并激活应用主窗口，对应蓝本的 <c>FocusMainWindow</c>。</summary>
        private void FocusMainWindow()
        {
            Window target = ResolveMainWindow(true);
            if (target == null)
            {
                return;
            }

            try
            {
                if (target.WindowState == WindowState.Minimized)
                {
                    target.WindowState = WindowState.Normal;
                }

                if (!target.IsVisible)
                {
                    target.Show();
                }

                target.Activate();
            }
            catch (Exception)
            {
                // 窗口正在关闭过程中 Activate 会抛异常，忽略
            }
        }

        /// <summary>
        /// 挑一个业务窗口：优先第一个可见窗口，其次第一个未销毁窗口，最后 <see cref="Application.MainWindow"/>。
        /// 蓝本遍历 <c>Application.OpenForms</c> 并跳过 <c>FluentToastHost</c>；本库的浮层宿主不是 <see cref="Window"/>，
        /// 因此不需要同类过滤。
        /// </summary>
        private static Window ResolveMainWindow(bool onlyVisible)
        {
            Application application = Application.Current;
            if (application == null)
            {
                return null;
            }

            Window fallback = null;
            foreach (Window window in application.Windows)
            {
                if (window.IsVisible)
                {
                    return window;
                }

                if (fallback == null && !onlyVisible)
                {
                    fallback = window;
                }
            }

            return fallback ?? application.MainWindow;
        }

        /// <summary>用 <see cref="DispatcherTimer"/> 在 <see cref="BalloonTimeout"/> 到点后主动撤掉气球。</summary>
        private void ScheduleBalloonHide(int milliseconds)
        {
            if (milliseconds <= 0 || !_shellReportsDoubleClick)
            {
                return; // 版本 < 4 时 uTimeout 本身就生效，不必多此一举
            }

            StopBalloonTimer();
            _balloonTimer = new DispatcherTimer(DispatcherPriority.Background);
            _balloonTimer.Interval = TimeSpan.FromMilliseconds(milliseconds);
            _balloonTimer.Tick += new EventHandler(OnBalloonTimerTick);
            _balloonTimer.Start();
        }

        /// <summary>定时器到点：清空 <c>szInfo</c> 让 shell 撤走气球。</summary>
        private void OnBalloonTimerTick(object sender, EventArgs e)
        {
            StopBalloonTimer();
            if (!_balloonShown)
            {
                return;
            }

            ShellNotifyIcon.NotifyIconData data = BuildData(ShellNotifyIcon.NIF_INFO | ShellNotifyIcon.NIF_ICON | ShellNotifyIcon.NIF_TIP);
            data.szInfo = string.Empty;
            data.szInfoTitle = string.Empty;
            data.dwInfoFlags = ShellNotifyIcon.NIIF_NONE;
            ShellNotifyIcon.Shell_NotifyIcon(ShellNotifyIcon.NIM_MODIFY, ref data);
        }

        /// <summary>停掉并释放气球定时器。</summary>
        private void StopBalloonTimer()
        {
            DispatcherTimer timer = _balloonTimer;
            _balloonTimer = null;
            if (timer == null)
            {
                return;
            }

            timer.Stop();
            timer.Tick -= new EventHandler(OnBalloonTimerTick);
        }

        /// <summary>进程退出：先把图标从托盘摘掉（此时 UI 线程可能已经收尾，只发 NIM_DELETE）。</summary>
        private void OnProcessExit(object sender, EventArgs e)
        {
            DeleteFromShell();
            _registered = false;
        }

        /// <summary>应用退出：同上，时机更早、更可靠。</summary>
        private void OnApplicationExit(object sender, ExitEventArgs e)
        {
            DeleteFromShell();
            _registered = false;
        }

        /// <summary>首次注册时才挂 <c>Application.Exit</c>（构造时 <see cref="Application.Current"/> 可能还没建好）。</summary>
        private void HookApplicationExit()
        {
            if (_applicationExitHooked)
            {
                return;
            }

            Application application = Application.Current;
            if (application != null)
            {
                application.Exit += new ExitEventHandler(OnApplicationExit);
                _applicationExitHooked = true;
            }
        }

        /// <summary>重建 HICON 并在已注册时刷新托盘；切图 / 卸载都会释放旧句柄，避免 GDI 泄漏。</summary>
        private void UpdateIconHandle()
        {
            IntPtr created = IntPtr.Zero;
            try
            {
                int size = PreferredIconSize();
                byte[] ico = _iconBytes;
                if (ico != null && ico.Length > 0)
                {
                    created = CreateIconFromIcoBytes(ico, size);
                }

                if (created == IntPtr.Zero && _icon != null)
                {
                    created = CreateIconFromImage(_icon, size);
                }
            }
            catch (Exception)
            {
                created = IntPtr.Zero;
            }

            // 新句柄先顶上、推给 shell，再弃旧句柄：反过来的话中间那一下 shell 手里是已销毁的 HICON，
            // 托盘会闪过空白或默认图标（蓝本 SetIcon 的同一顺序判定）。
            IntPtr previous = _iconHandle;
            _iconHandle = created;

            if (_registered)
            {
                Modify(ShellNotifyIcon.NIF_ICON | ShellNotifyIcon.NIF_TIP);
            }

            if (previous != IntPtr.Zero)
            {
                ShellNotifyIcon.DestroyIcon(previous);
            }
        }

        /// <summary>释放当前 HICON。</summary>
        private void ReleaseIconHandle()
        {
            if (_iconHandle != IntPtr.Zero)
            {
                ShellNotifyIcon.DestroyIcon(_iconHandle);
                _iconHandle = IntPtr.Zero;
            }
        }

        /// <summary>托盘图标的目标边长：取系统大图标尺寸（shell 会按 DPI 自行缩放），取不到时用 32。</summary>
        private static int PreferredIconSize()
        {
            int width = 0;
            int height = 0;
            try
            {
                width = NativeMethods.GetSystemMetrics(ShellNotifyIcon.SM_CXICON);
                height = NativeMethods.GetSystemMetrics(ShellNotifyIcon.SM_CYICON);
            }
            catch (Exception)
            {
                width = 0;
            }

            if (width <= 0)
            {
                width = 32;
            }

            if (height <= 0)
            {
                height = width;
            }

            return Math.Max(width, height);
        }

        /// <summary>
        /// 由 <see cref="ImageSource"/> 造 HICON：先渲染成边长相同的 32bpp 预乘位图，<c>CopyPixels</c> 取像素并还原
        /// 非预乘 BGRA，再交给 <see cref="CreateIconFromPixels"/>（内部先试 <c>CreateIconIndirect</c>，
        /// 不成再退 <c>CreateIcon</c>）。全程不碰 System.Drawing。
        /// </summary>
        private static IntPtr CreateIconFromImage(ImageSource source, int size)
        {
            if (source == null || size <= 0)
            {
                return IntPtr.Zero;
            }

            BitmapSource bitmap = ToSquareBitmap(source, size);
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[stride * height];
            bitmap.CopyPixels(pixels, stride, 0);
            Unpremultiply(pixels);
            return CreateIconFromPixels(pixels, width, height);
        }

        /// <summary>把任意 <see cref="ImageSource"/>（含 DrawingImage 这类非位图源）等比拉平到 size×size 的 32bpp 位图。</summary>
        private static BitmapSource ToSquareBitmap(ImageSource source, int size)
        {
            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                context.DrawImage(source, new Rect(0, 0, size, size));
            }

            RenderTargetBitmap target = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            target.Render(visual);
            target.Freeze();
            return target;
        }

        /// <summary>Pbgra32 → 直 α 的 BGRA：GDI 的图标颜色面期望非预乘数据，否则半透明边缘会发暗。</summary>
        private static void Unpremultiply(byte[] pixels)
        {
            for (int i = 0; i + 3 < pixels.Length; i += 4)
            {
                int alpha = pixels[i + 3];
                if (alpha == 0 || alpha == 255)
                {
                    continue;
                }

                pixels[i] = (byte)Math.Min(255, pixels[i] * 255 / alpha);
                pixels[i + 1] = (byte)Math.Min(255, pixels[i + 1] * 255 / alpha);
                pixels[i + 2] = (byte)Math.Min(255, pixels[i + 2] * 255 / alpha);
            }
        }

        /// <summary>
        /// 用 32bpp BGRA 像素造 HICON。<c>CopyPixels</c> 交出的是自顶向下的行序，而 GDI 造图标的两个入口都按
        /// 「自底向上、行 DWORD 对齐」解释数据，所以先把颜色面与 1bpp AND 掩码翻成底朝上：
        /// α 为 0 的像素在掩码里置 1（AND 掩码的 1 表示透出背景）。掩码全 0 时行序翻转与否等价，
        /// 但想让半透明轮廓在 Windows 10/11 的托盘里正确显示就得认真填。
        /// </summary>
        private static IntPtr CreateIconFromPixels(byte[] pixels, int width, int height)
        {
            if (pixels == null || width <= 0 || height <= 0)
            {
                return IntPtr.Zero;
            }

            int colorStride = width * 4;
            int maskStride = ((width + 31) / 32) * 4;
            if (pixels.Length < colorStride * height)
            {
                return IntPtr.Zero;
            }

            byte[] colorPlane = new byte[colorStride * height];
            byte[] maskPlane = new byte[maskStride * height];
            for (int y = 0; y < height; y++)
            {
                int sourceRow = y * colorStride;
                int targetRow = (height - 1 - y) * colorStride;
                Buffer.BlockCopy(pixels, sourceRow, colorPlane, targetRow, colorStride);

                int maskRow = (height - 1 - y) * maskStride;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[sourceRow + x * 4 + 3] == 0)
                    {
                        maskPlane[maskRow + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }

            IntPtr handle = CreateIconFromPlanes(colorPlane, maskPlane, width, height);
            if (handle != IntPtr.Zero)
            {
                return handle;
            }

            // 主路径没成就退到 CreateIcon：它只吃内存数组，不需要 DIB 段，也就没有位图朝向的坑。
            return ShellNotifyIcon.CreateIcon(IntPtr.Zero, width, height, 1, 32, maskPlane, colorPlane);
        }

        /// <summary>
        /// <c>CreateIconIndirect</c> 那条路：造两幅自底向上的 DIB 段（32bpp 颜色面 + 1bpp 掩码面）、拷入像素、
        /// 合成图标，随后立刻 <c>DeleteObject</c> 两幅 DIB（HICON 自带副本，留着只会泄漏 GDI 对象）。
        /// <para>
        /// 位图必须底朝上：负高度（自顶向下）的颜色面在实测里让 <c>CreateIconIndirect</c> 稳定返回 NULL，
        /// 换成正高度即可。字段用 int 表达原生 BOOL，见 <see cref="ShellNotifyIcon.IconInfo"/>。
        /// </para>
        /// </summary>
        private static IntPtr CreateIconFromPlanes(byte[] colorPlane, byte[] maskPlane, int width, int height)
        {
            IntPtr colorBits;
            IntPtr colorBitmap = CreateDib(width, height, 32, out colorBits);
            if (colorBitmap == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            Marshal.Copy(colorPlane, 0, colorBits, colorPlane.Length);

            IntPtr maskBits;
            IntPtr maskBitmap = CreateDib(width, height, 1, out maskBits);
            if (maskBitmap == IntPtr.Zero)
            {
                ShellNotifyIcon.DeleteObject(colorBitmap);
                return IntPtr.Zero;
            }

            Marshal.Copy(maskPlane, 0, maskBits, maskPlane.Length);

            ShellNotifyIcon.IconInfo info = new ShellNotifyIcon.IconInfo();
            info.fIcon = 1;
            info.fClipMask = 1;
            info.hbmColor = colorBitmap;
            info.hbmMask = maskBitmap;
            IntPtr handle = ShellNotifyIcon.CreateIconIndirect(ref info);

            ShellNotifyIcon.DeleteObject(colorBitmap);
            ShellNotifyIcon.DeleteObject(maskBitmap);
            return handle;
        }

        /// <summary>
        /// 建一幅 <paramref name="bpp"/> 位深、自底向上的 BI_RGB DIB。<c>ppvBits</c> 先落到局部变量再赋给
        /// 出参：把 <c>out</c> 形参直接转发给 P/Invoke 的 <c>out</c> 实参在实测里拿不到像素地址。
        /// </summary>
        private static IntPtr CreateDib(int width, int height, int bpp, out IntPtr bits)
        {
            ShellNotifyIcon.BitmapInfo info = new ShellNotifyIcon.BitmapInfo();
            info.bmiHeader.biSize = Marshal.SizeOf(typeof(ShellNotifyIcon.BitmapInfoHeader));
            info.bmiHeader.biWidth = width;
            info.bmiHeader.biHeight = height;
            info.bmiHeader.biPlanes = 1;
            info.bmiHeader.biBitCount = (short)bpp;
            info.bmiHeader.biCompression = 0; // BI_RGB
            info.bmiHeader.biSizeImage = 0;
            info.bmiHeader.biClrUsed = 0;

            IntPtr pixelBuffer;
            IntPtr created = ShellNotifyIcon.CreateDIBSection(IntPtr.Zero, ref info, ShellNotifyIcon.DIB_RGB_COLORS, out pixelBuffer, IntPtr.Zero, 0);
            bits = pixelBuffer;
            if (created == IntPtr.Zero || bits == IntPtr.Zero)
            {
                bits = IntPtr.Zero;
                return IntPtr.Zero;
            }

            return created;
        }

        /// <summary>
        /// 由 .ico 字节流造 HICON：解析 ICONDIR 挑最接近 <paramref name="size"/> 的一帧，
        /// 把该帧数据交给 <c>CreateIconFromResourceEx</c>；PNG 帧（Vista 之后的 .ico 常见）在部分系统上会失败，
        /// 失败时回退成「用 WPF 解码 .ico 再走像素路径」。
        /// </summary>
        private static IntPtr CreateIconFromIcoBytes(byte[] ico, int size)
        {
            if (ico == null || ico.Length < 22)
            {
                return IntPtr.Zero;
            }

            int frameCount = ico[4] | (ico[5] << 8);
            int bestEntry = -1;
            int bestScore = int.MaxValue;
            for (int i = 0; i < frameCount; i++)
            {
                int entry = 6 + i * 16;
                if (entry + 16 > ico.Length)
                {
                    break;
                }

                int width = ico[entry] == 0 ? 256 : ico[entry];
                int score = Math.Abs(width - size);

                // 同分时偏向更大的帧（高 DPI 下 shell 还能自行缩）
                if (score < bestScore)
                {
                    bestScore = score;
                    bestEntry = entry;
                }
            }

            if (bestEntry < 0)
            {
                return IntPtr.Zero;
            }

            int imageSize = ico[bestEntry + 8] | (ico[bestEntry + 9] << 8) | (ico[bestEntry + 10] << 16) | (ico[bestEntry + 11] << 24);
            int imageOffset = ico[bestEntry + 12] | (ico[bestEntry + 13] << 8) | (ico[bestEntry + 14] << 16) | (ico[bestEntry + 15] << 24);
            if (imageSize <= 0 || imageOffset <= 0 || imageOffset + imageSize > ico.Length)
            {
                return IntPtr.Zero;
            }

            byte[] frame = new byte[imageSize];
            Buffer.BlockCopy(ico, imageOffset, frame, 0, imageSize);

            IntPtr handle = ShellNotifyIcon.CreateIconFromResourceEx(frame, imageSize, 1, ShellNotifyIcon.ICON_RESOURCE_VERSION, size, size, 0);
            if (handle != IntPtr.Zero)
            {
                return handle;
            }

            BitmapImage decoded = DecodeIco(ico);
            return decoded == null ? IntPtr.Zero : CreateIconFromImage(decoded, size);
        }

        /// <summary>用 WPF 的图像解码器把 .ico 字节读成 <see cref="BitmapImage"/>（供像素路径回退使用）。</summary>
        private static BitmapImage DecodeIco(byte[] ico)
        {
            try
            {
                using (MemoryStream stream = new MemoryStream(ico, 0, ico.Length))
                {
                    BitmapImage image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>托盘图标点击事件委托，命名与蓝本的 <c>RoutedNotifyIconEventHandler</c> 对齐。</summary>
    /// <param name="sender">托盘图标组件。</param>
    /// <param name="e">事件参数（蓝本同样只传 <see cref="EventArgs.Empty"/>）。</param>
    public delegate void RoutedNotifyIconEventHandler(object sender, EventArgs e);

    /// <summary>
    /// 气球提示的图标类型。蓝本用的是 WinForms 的 <c>ToolTipIcon</c>，本库不能引 WinForms，
    /// 因此按 <c>NIIF_*</c> 的数值给出同名枚举（None / Info / Warning / Error 与 <c>ShellNotifyIcon</c> 里的常量逐一对应）。
    /// </summary>
    public enum FluentToolTipIcon
    {
        /// <summary>不带图标（<c>NIIF_NONE</c>）。</summary>
        None = 0,

        /// <summary>信息图标（<c>NIIF_INFO</c>）。</summary>
        Info = 1,

        /// <summary>警告图标（<c>NIIF_WARNING</c>）。</summary>
        Warning = 2,

        /// <summary>错误图标（<c>NIIF_ERROR</c>）。</summary>
        Error = 3
    }
}
