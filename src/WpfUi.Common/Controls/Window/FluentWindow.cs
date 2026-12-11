using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using WpfUi.Common.Interop;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 窗口：自动套用深浅色标题栏、Windows 11 系统背景（Mica / Acrylic / Tabbed）
    /// 与圆角，并跟随系统主题变化。把 <see cref="FluentTitleBar"/> 放进内容顶部并把
    /// <see cref="ExtendsContentIntoTitleBar"/> 置为 <c>true</c> 即可获得全屏宽标题栏。
    /// </summary>
    [ToolboxItem(true)]
    [Description("带 Fluent 标题栏效果与系统背景（Mica / Acrylic）的窗口。")]
    [Category("Fluent UI")]
    public class FluentWindow : Window
    {
        private bool _backdropApplied;
        private bool _backgroundForcedTransparent;
        private double _appliedGlassFrame = double.NaN;

        public FluentWindow()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            ApplicationThemeManager.ThemeChanged += OnManagerThemeChanged;
            SetResourceReference(BackgroundProperty, "ApplicationBackgroundBrush");
        }

        /// <summary>系统背景类型。不支持的系统（Windows 10）会自动退回纯色背景。</summary>
        [Category("Fluent UI")]
        [Description("Mica / Acrylic / Tabbed / None。")]
        [DefaultValue(WindowBackdropType.Mica)]
        public static readonly DependencyProperty WindowBackdropProperty = DependencyProperty.Register(
            "WindowBackdrop",
            typeof(WindowBackdropType),
            typeof(FluentWindow),
            new PropertyMetadata(WindowBackdropType.Mica, OnWindowBackdropChanged));

        public WindowBackdropType WindowBackdrop
        {
            get { return (WindowBackdropType)GetValue(WindowBackdropProperty); }
            set { SetValue(WindowBackdropProperty, value); }
        }

        /// <summary>蓝本命名的别名，与 <see cref="WindowBackdrop"/> 同一个属性（主用法仍是 <c>WindowBackdrop</c>）。</summary>
        [Category("Fluent UI")]
        [Description("系统背景板类型，等价于 WindowBackdrop。")]
        [DefaultValue(WindowBackdropType.Mica)]
        public WindowBackdropType BackdropType
        {
            get { return WindowBackdrop; }
            set { WindowBackdrop = value; }
        }

        /// <summary>窗口圆角偏好（映射到 DWMWA_WINDOW_CORNER_PREFERENCE）。</summary>
        [Category("Fluent UI")]
        [Description("系统默认 / 方角 / 大圆角 / 小圆角。")]
        [DefaultValue(WindowCornerPreference.Default)]
        public static readonly DependencyProperty CornerPreferenceProperty = DependencyProperty.Register(
            "CornerPreference",
            typeof(WindowCornerPreference),
            typeof(FluentWindow),
            new PropertyMetadata(WindowCornerPreference.Default, OnWindowBackdropChanged));

        public WindowCornerPreference CornerPreference
        {
            get { return (WindowCornerPreference)GetValue(CornerPreferenceProperty); }
            set { SetValue(CornerPreferenceProperty, value); }
        }

        /// <summary>
        /// 把内容延伸到标题栏区域：启用后由 <see cref="FluentTitleBar"/> 承担标题栏绘制，
        /// 窗口的系统背景因此能铺满整块客户区。Mica / Acrylic 只在这种配置下可见，
        /// 不启用时窗口退回纯色背景，因为 WPF 自己的表面会盖住系统背景。
        /// </summary>
        [Category("Fluent UI")]
        [Description("内容延伸至标题栏。")]
        [DefaultValue(false)]
        public static readonly DependencyProperty ExtendsContentIntoTitleBarProperty = DependencyProperty.Register(
            "ExtendsContentIntoTitleBar",
            typeof(bool),
            typeof(FluentWindow),
            new PropertyMetadata(false, OnExtendsContentIntoTitleBarChanged));

        public bool ExtendsContentIntoTitleBar
        {
            get { return (bool)GetValue(ExtendsContentIntoTitleBarProperty); }
            set { SetValue(ExtendsContentIntoTitleBarProperty, value); }
        }

        /// <summary>是否强制深色标题栏（不设置则跟随应用主题）。</summary>
        [Category("Fluent UI")]
        [Description("null 表示跟随当前主题。")]
        public static readonly DependencyProperty UseDarkTitleBarProperty = DependencyProperty.Register(
            "UseDarkTitleBar",
            typeof(bool?),
            typeof(FluentWindow),
            new PropertyMetadata(null, OnWindowBackdropChanged));

        public bool? UseDarkTitleBar
        {
            get { return (bool?)GetValue(UseDarkTitleBarProperty); }
            set { SetValue(UseDarkTitleBarProperty, value); }
        }

        /// <summary>标题栏背景色（DWMWA_CAPTION_COLOR），null 表示交给系统。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CaptionColorProperty = DependencyProperty.Register(
            "CaptionColor",
            typeof(Color?),
            typeof(FluentWindow),
            new PropertyMetadata(null, OnWindowBackdropChanged));

        public Color? CaptionColor
        {
            get { return (Color?)GetValue(CaptionColorProperty); }
            set { SetValue(CaptionColorProperty, value); }
        }

        /// <summary>窗口边框色（DWMWA_BORDER_COLOR），null 表示交给系统。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty BorderColorProperty = DependencyProperty.Register(
            "BorderColor",
            typeof(Color?),
            typeof(FluentWindow),
            new PropertyMetadata(null, OnWindowBackdropChanged));

        public Color? BorderColor
        {
            get { return (Color?)GetValue(BorderColorProperty); }
            set { SetValue(BorderColorProperty, value); }
        }

        /// <summary>
        /// 系统背景属性是否申请成功（Windows 10 上为 false）。
        /// 背景真正透出还需要延伸标题栏，见 <see cref="ExtendsContentIntoTitleBar"/>。
        /// </summary>
        [Browsable(false)]
        public bool IsBackdropApplied => _backdropApplied;

        /// <summary>
        /// 标题栏高度（DIP），同时用作 <c>WindowChrome.CaptionHeight</c>，
        /// 与 <see cref="FluentTitleBar"/> 的默认高度保持一致。
        /// </summary>
        public static readonly DependencyProperty TitleBarHeightProperty = DependencyProperty.Register(
            "TitleBarHeight",
            typeof(double),
            typeof(FluentWindow),
            new FrameworkPropertyMetadata(FluentTitleBar.DefaultHeight, FrameworkPropertyMetadataOptions.AffectsMeasure, OnTitleBarHeightChanged));

        public double TitleBarHeight
        {
            get { return (double)GetValue(TitleBarHeightProperty); }
            set { SetValue(TitleBarHeightProperty, value); }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            SystemThemeWatcher.Watch(this);
            RefreshEffects();
        }

        protected override void OnClosed(EventArgs e)
        {
            ApplicationThemeManager.ThemeChanged -= OnManagerThemeChanged;
            SystemThemeWatcher.Unwatch(this);
            base.OnClosed(e);
        }

        private static void OnWindowBackdropChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var window = (FluentWindow)d;
            if (window.IsInitialized)
            {
                window.RefreshEffects();
            }
        }

        private static void OnExtendsContentIntoTitleBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var window = (FluentWindow)d;
            window.ApplyChrome();
            if (window.IsInitialized)
            {
                window.RefreshEffects();
            }
        }

        private static void OnTitleBarHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentWindow)d).ApplyChrome();
        }

        private void OnManagerThemeChanged(object sender, EventArgs e)
        {
            if (IsInitialized)
            {
                RefreshEffects();
            }
        }

        /// <summary>
        /// 把系统窗口能力一次性配齐：标题栏深浅色、圆角、系统背景与背景画刷。
        /// 主题切换、属性改动都走这里，保证任何时刻的状态都是重算出来的，不依赖增量修补。
        /// </summary>
        private void RefreshEffects()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            bool dark = UseDarkTitleBar ?? ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
            WindowEffects.ApplyDarkTitleBar(hwnd, dark);
            WindowEffects.ApplyCornerPreference(hwnd, CornerPreference);
            WindowEffects.ApplyCaptionColor(hwnd, CaptionColor);
            WindowEffects.ApplyBorderColor(hwnd, BorderColor);

            _backdropApplied = WindowEffects.ApplyBackdrop(hwnd, WindowBackdrop);
            ApplyChrome();
            ApplyBackground();
        }

        /// <summary>
        /// 系统背景是否真的能看见。玻璃帧只在延伸标题栏时铺满客户区，
        /// 没延伸的话 WPF 会用自己的表面盖住背景，此时按纯色背景处理。
        /// </summary>
        private bool IsBackdropVisible => _backdropApplied && ExtendsContentIntoTitleBar;

        private void ApplyBackground()
        {
            if (IsBackdropVisible)
            {
                if (HasUserBackground())
                {
                    return;
                }

                // 背景必须留空，否则 WPF 会把 DWM 画在窗口底下的系统背景盖住
                SetValue(BackgroundProperty, Brushes.Transparent);
                _backgroundForcedTransparent = true;
                return;
            }

            if (HasUserBackground())
            {
                return;
            }

            ClearValue(BackgroundProperty);
            SetResourceReference(BackgroundProperty, "ApplicationBackgroundBrush");
            _backgroundForcedTransparent = false;
        }

        /// <summary>
        /// 用户是否显式指定过背景。构造函数留下的动态资源引用不算：
        /// <c>ReadLocalValue</c> 对它同样返回非 UnsetValue，而 <c>GetResourceReference</c> 不是公开 API，
        /// 只能按类型名识别；自己塞进去的透明画刷则用标记位排除。
        /// </summary>
        private bool HasUserBackground()
        {
            if (_backgroundForcedTransparent)
            {
                return false;
            }

            object local = ReadLocalValue(BackgroundProperty);
            return local != DependencyProperty.UnsetValue && local.GetType().Name != "ResourceReferenceExpression";
        }

        /// <summary>启用延伸标题栏时挂上 WindowChrome，让系统仍然负责拖动、贴边与缩放。</summary>
        private void ApplyChrome()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (!ExtendsContentIntoTitleBar)
            {
                WindowChrome.SetWindowChrome(this, null);
                _appliedGlassFrame = double.NaN;
                WindowEffects.SetCaptionButtonsVisible(hwnd, true);
                return;
            }

            // 玻璃帧铺满整窗（-1），DWM 才会把系统背景画到客户区底下；
            // 没有背景时留一丝厚度，边框仍由系统绘制。
            double glass = IsBackdropVisible ? -1 : 0.00001;
            if (_appliedGlassFrame == glass)
            {
                // 厚度没变，只是标题栏高度在动，改现有 WindowChrome 的属性即可
                WindowChrome existing = WindowChrome.GetWindowChrome(this);
                if (existing != null)
                {
                    existing.CaptionHeight = TitleBarHeight;
                }
            }
            else
            {
                _appliedGlassFrame = glass;
                var chrome = new WindowChrome
                {
                    CaptionHeight = TitleBarHeight,
                    ResizeBorderThickness = new Thickness(SystemParameters.ResizeFrameVerticalBorderWidth + 2),
                    GlassFrameThickness = new Thickness(glass),
                    CornerRadius = new CornerRadius(0),
                    UseAeroCaptionButtons = false
                };

                WindowChrome.SetWindowChrome(this, chrome);
            }

            // 三键由 FluentTitleBar 自己画，系统的必须收掉，否则叠在同一处看着像重影
            WindowEffects.SetCaptionButtonsVisible(hwnd, false);
        }
    }
}
