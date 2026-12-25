using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 自定义标题栏窗口的内容面板：宿主窗口「无边框 + 最大化」时自动按系统缩放边框厚度补出一层
    /// 内边距（否则内容会被顶到屏幕外），并在缺少现代窗口自动描边的系统上补一条发丝窗口边框。
    /// 对应 WinformUi 的 <c>FluentClientAreaBorder</c>（那边是自绘 <c>Panel</c>）。
    /// <para>
    /// WPF 化的属性映射：
    /// <list type="bullet">
    /// <item>蓝本直接改写 <c>Padding</c> 属性，会覆盖用户在 XAML 里写的内边距；这里保持
    /// <see cref="Control.Padding"/> 归用户所有，边框厚度另算成只读属性
    /// <see cref="EffectivePadding"/>，由模板里的外壳 Border 使用，两者相加即蓝本的净效果；</item>
    /// <item><c>FindForm()</c> + <c>Form.LocationChanged / Resize</c> 换成
    /// <see cref="Window.GetWindow"/> + <see cref="Window.StateChanged"/>，并额外监听
    /// <c>WindowStyle</c> / <c>ResizeMode</c> 的属性变化（蓝本的 <c>FormBorderStyle</c> 在 WinForms
    /// 里同样没有变更事件，那边只在窗口移动时顺带重算）；</item>
    /// <item><c>SystemInformation.FrameBorderSize</c> 换成 <see cref="SystemParameters.WindowResizeBorderThickness"/>
    /// （已是 DIP，无需再除 dpi）；</item>
    /// <item>老系统的发丝边框不再逐帧自绘，而由样式触发器在 <see cref="NeedsSystemBorder"/> 为真时
    /// 挂上 <c>SurfaceStrokeDefaultBrush</c>，换主题自动跟随，因此本类自身不需要 <c>InvalidateVisual</c> 重绘。</item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("自定义标题栏窗口的内容面板：最大化时补缩放边框内边距，老系统上补窗口发丝描边。")]
    public class FluentClientAreaBorder : ContentControl
    {
        private Window _trackedWindow;
        private readonly EventHandler _chromeChanged;
        private static bool? _modernBorderSupported;

        static FluentClientAreaBorder()
        {
            FluentContainerDefaults.Apply(typeof(FluentClientAreaBorder));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentClientAreaBorder), new FrameworkPropertyMetadata(typeof(FluentClientAreaBorder)));
            PaddingProperty.OverrideMetadata(typeof(FluentClientAreaBorder), new FrameworkPropertyMetadata(new Thickness(0), OnPaddingChanged));
        }

        /// <summary>创建窗口客户区面板。</summary>
        public FluentClientAreaBorder()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            _chromeChanged = new EventHandler(OnWindowStateChanged);
            Loaded += new RoutedEventHandler(OnLoadedRewriteInsets);
            Unloaded += delegate { UnhookWindow(); };
            SetCurrentValue(NeedsSystemBorderProperty, !IsModernWindowBorderSupported());
            UpdateInsets();
        }

        /// <summary>是否在「无边框 + 最大化」时自动补出缩放边框厚度的内边距，对应蓝本的隐式行为。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("宿主窗口无边框且最大化时，自动补出系统缩放边框厚度的内边距。")]
        public static readonly DependencyProperty UseResizeFramePaddingProperty = DependencyProperty.Register(
            "UseResizeFramePadding",
            typeof(bool),
            typeof(FluentClientAreaBorder),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure, OnInsetParameterChanged));

        /// <summary>自动补边距开关，见 <see cref="UseResizeFramePaddingProperty"/>。</summary>
        public bool UseResizeFramePadding
        {
            get { return (bool)GetValue(UseResizeFramePaddingProperty); }
            set { SetValue(UseResizeFramePaddingProperty, value); }
        }

        /// <summary>
        /// 是否需要由本控件补画窗口发丝描边：构造时按系统版本自动判定（Windows 10 及以上为假），
        /// 宿主可显式覆盖。样式在取真时挂上 <c>1</c> 粗的 <c>SurfaceStrokeDefaultBrush</c> 描边。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("缺少现代窗口描边的系统上补画窗口发丝边框，构造时按系统版本自动判定，可手动覆盖。")]
        public static readonly DependencyProperty NeedsSystemBorderProperty = DependencyProperty.Register(
            "NeedsSystemBorder",
            typeof(bool),
            typeof(FluentClientAreaBorder),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否需要补画窗口发丝边框，见 <see cref="NeedsSystemBorderProperty"/>。</summary>
        public bool NeedsSystemBorder
        {
            get { return (bool)GetValue(NeedsSystemBorderProperty); }
            set { SetValue(NeedsSystemBorderProperty, value); }
        }

        /// <summary><see cref="FramePadding"/> 的只读依赖属性标识。</summary>
        private static readonly DependencyPropertyKey FramePaddingPropertyKey = DependencyProperty.RegisterReadOnly(
            "FramePadding",
            typeof(Thickness),
            typeof(FluentClientAreaBorder),
            new PropertyMetadata(new Thickness(0)));

        /// <summary>本控件为无边框最大化窗口额外算出的内边距依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty FramePaddingProperty = FramePaddingPropertyKey.DependencyProperty;

        /// <summary>由窗口边框厚度算出的额外内边距；非无边框最大化状态为 0。</summary>
        [Browsable(false)]
        public Thickness FramePadding
        {
            get { return (Thickness)GetValue(FramePaddingProperty); }
        }

        /// <summary><see cref="EffectivePadding"/> 的只读依赖属性标识。</summary>
        private static readonly DependencyPropertyKey EffectivePaddingPropertyKey = DependencyProperty.RegisterReadOnly(
            "EffectivePadding",
            typeof(Thickness),
            typeof(FluentClientAreaBorder),
            new FrameworkPropertyMetadata(new Thickness(0), FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>用户内边距与边框内边距之和，模板外壳据此摆放内容依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty EffectivePaddingProperty = EffectivePaddingPropertyKey.DependencyProperty;

        /// <summary>真正下发给内容的内边距：<see cref="Control.Padding"/> 加 <see cref="FramePadding"/>。</summary>
        [Browsable(false)]
        public Thickness EffectivePadding
        {
            get { return (Thickness)GetValue(EffectivePaddingProperty); }
        }

        /// <summary>
        /// 重算 <see cref="FramePadding"/> 与 <see cref="EffectivePadding"/>。
        /// 宿主在运行期改 <c>WindowStyle</c> / <c>ResizeMode</c> 之外主动换窗口时可调本方法；
        /// 常规状态切换由本控件监听宿主窗口自动完成。对应蓝本的 <c>UpdatePadding</c>。
        /// </summary>
        public void UpdateInsets()
        {
            double inset = 0;
            if (UseResizeFramePadding)
            {
                Window window = _trackedWindow ?? Window.GetWindow(this);
                if (window != null
                    && window.WindowState == WindowState.Maximized
                    && (window.WindowStyle == WindowStyle.None || window.ResizeMode == ResizeMode.NoResize))
                {
                    Thickness frame = SystemParameters.WindowResizeBorderThickness;
                    inset = Math.Max(frame.Left, Math.Max(frame.Right, Math.Max(frame.Top, frame.Bottom)));
                }
            }

            Thickness padding = Padding;
            Thickness framePadding = new Thickness(inset, inset, inset, inset);
            Thickness effective = new Thickness(
                Math.Max(0, padding.Left) + inset,
                Math.Max(0, padding.Top) + inset,
                Math.Max(0, padding.Right) + inset,
                Math.Max(0, padding.Bottom) + inset);

            SetValue(FramePaddingPropertyKey, framePadding);
            SetValue(EffectivePaddingPropertyKey, effective);
            InvalidateMeasure();
        }

        private static void OnPaddingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentClientAreaBorder border = (FluentClientAreaBorder)d;
            border.UpdateInsets();
        }

        private static void OnInsetParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentClientAreaBorder border = (FluentClientAreaBorder)d;
            border.UpdateInsets();
        }

        private void OnLoadedRewriteInsets(object sender, RoutedEventArgs e)
        {
            HookWindow();
            UpdateInsets();
        }

        /// <summary>接上当前宿主窗口的状态变化；宿主换人时先摘掉旧窗口的事件。</summary>
        private void HookWindow()
        {
            Window window = Window.GetWindow(this);
            if (ReferenceEquals(_trackedWindow, window))
            {
                return;
            }

            UnhookWindow();
            _trackedWindow = window;
            if (window == null)
            {
                return;
            }

            window.StateChanged += OnWindowStateChanged;
            window.LocationChanged += OnWindowStateChanged;
            WindowChromeHook.Change(window, Window.WindowStyleProperty, _chromeChanged, true);
            WindowChromeHook.Change(window, Window.ResizeModeProperty, _chromeChanged, true);
            window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(UpdateInsets));
        }

        private void UnhookWindow()
        {
            Window window = _trackedWindow;
            if (window == null)
            {
                return;
            }

            window.StateChanged -= OnWindowStateChanged;
            window.LocationChanged -= OnWindowStateChanged;
            WindowChromeHook.Change(window, Window.WindowStyleProperty, _chromeChanged, false);
            WindowChromeHook.Change(window, Window.ResizeModeProperty, _chromeChanged, false);
            _trackedWindow = null;
        }

        private void OnWindowStateChanged(object sender, EventArgs e)
        {
            UpdateInsets();
        }

        /// <summary>
        /// <c>WindowStyle</c> / <c>ResizeMode</c> 没有变更事件，用
        /// <see cref="DependencyPropertyDescriptor"/> 补一个；与蓝本一致，变化后只重算内边距。
        /// </summary>
        private static class WindowChromeHook
        {
            private static readonly DependencyPropertyDescriptor WindowStyleDescriptor =
                DependencyPropertyDescriptor.FromProperty(Window.WindowStyleProperty, typeof(Window));

            private static readonly DependencyPropertyDescriptor ResizeModeDescriptor =
                DependencyPropertyDescriptor.FromProperty(Window.ResizeModeProperty, typeof(Window));

            internal static void Change(Window window, DependencyProperty property, EventHandler handler, bool subscribe)
            {
                DependencyPropertyDescriptor descriptor = ReferenceEquals(property, Window.WindowStyleProperty)
                    ? WindowStyleDescriptor
                    : ResizeModeDescriptor;
                if (descriptor == null || handler == null)
                {
                    return;
                }

                if (subscribe)
                {
                    descriptor.AddValueChanged(window, handler);
                    return;
                }

                descriptor.RemoveValueChanged(window, handler);
            }
        }

        /// <summary>
        /// 系统是否自带现代窗口描边（Windows 10 及以上）。
        /// <see cref="Environment.OSVersion"/> 受应用清单兼容性声明影响，net46 上可能一直报 6.2，
        /// 故改读 <c>CurrentMajorVersionNumber</c>；读不到时按「有新描边」处理，宁可不画也不画错。
        /// </summary>
        private static bool IsModernWindowBorderSupported()
        {
            if (_modernBorderSupported.HasValue)
            {
                return _modernBorderSupported.Value;
            }

            bool supported = true;
            try
            {
                RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                if (key != null)
                {
                    object major = key.GetValue("CurrentMajorVersionNumber");
                    key.Close();
                    if (major is int)
                    {
                        supported = (int)major >= 10;
                    }
                }
            }
            catch (Exception)
            {
                supported = true;
            }

            _modernBorderSupported = supported;
            return supported;
        }
    }
}
