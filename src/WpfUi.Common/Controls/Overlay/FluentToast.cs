using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 应用内 Fluent 通知：在主屏右上角滑入的无边框卡片，多条自动堆叠，
    /// 悬停暂停计时、移开后重新计时，到时淡出关闭。对应 WinformUi 的 <c>FluentToast</c>。
    /// <para>
    /// 蓝本 → WPF 的逐条映射：
    /// <list type="bullet">
    /// <item><description><c>FluentToast</c>（纯数据类 + <c>Show()</c>）→ 同名同结构；
    /// <c>Title</c> / <c>Message</c> / <c>Severity</c> / <c>Duration</c> 属性同名，静态
    /// <c>Show(title, message, severity, duration)</c> 重载签名一致。</description></item>
    /// <item><description><c>FluentToastHost : Form</c>（无边框顶层窗口）→ <see cref="FluentToastHost"/> :
    /// <c>Window</c>（<c>WindowStyle.None</c> + <c>AllowsTransparency</c>，与本库 <c>FluentMessageBoxWindow</c> 同款）；
    /// <c>ShowWithoutActivation</c> → WPF 的 <c>Show()</c> 本就不抢激活，另置 <c>ShowActivated=false</c>、<c>Focusable=false</c>。
    /// 蓝本逐帧 <c>Opacity += 0.15</c> 的定时淡入淡出 → <c>DoubleAnimation</c>（时长取
    /// <see cref="FluentMetrics.MediumAnimationDuration"/> / <see cref="FluentMetrics.SlowAnimationDuration"/>）。</description></item>
    /// <item><description><c>FluentToastManager</c>（内部静态：右上角堆叠、间距 12）→ 同名内部静态类；
    /// <c>Screen.PrimaryScreen.WorkingArea</c> → <see cref="SystemParameters.WorkArea"/>（主屏工作区，DIP）。
    /// 蓝本按 DPI 缩放像素值 → WPF 布局天然按 DIP，尺寸 340×74/50 直接用蓝本的 96DPI 设计值。</description></item>
    /// <item><description>卡片自绘（圆角 8、严重级淡背景 BlendOverParent、24 圆底严重级图标、右侧 22×22 关闭钮）
    /// → 模板化：底色用不透明 <c>SolidBackgroundFillQuarternaryBrush</c> 垫底、严重级半透明背景叠在上面，
    /// 等效蓝本「与父色混合」且不透出窗口下方内容；其余全部走调色板令牌（见 FluentNotification.xaml）。</description></item>
    /// <item><description><c>_autoClose</c>（WinForms Timer，最小 500ms）→ <c>DispatcherTimer</c>，下限同为 500ms；
    /// <c>_fade</c> 定时器的职责并入动画，卸载 / 关闭时统一停表退订。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    public sealed class FluentToast
    {
        /// <summary>创建一条默认 4 秒、信息级（Informational）的通知。</summary>
        public FluentToast()
        {
            Duration = TimeSpan.FromSeconds(4);
            Severity = InfoBarSeverity.Informational;
        }

        /// <summary>标题（粗体行），与正文同时给出时各占一行。</summary>
        public string Title { get; set; }

        /// <summary>正文。</summary>
        public string Message { get; set; }

        /// <summary>严重级别，决定图标、图标圆底色与卡片淡背景。</summary>
        public InfoBarSeverity Severity { get; set; }

        /// <summary>自动消失前的停留时长；指针悬停在卡片上期间暂停。</summary>
        public TimeSpan Duration { get; set; }

        /// <summary>显示这条通知，并返回承载它的宿主窗口供高级处理。</summary>
        public FluentToastHost Show()
        {
            FluentToastHost host = new FluentToastHost();
            host.ApplyFrom(this);
            FluentToastManager.Show(host);
            return host;
        }

        /// <summary>一步显示一条通知（蓝本同名静态重载）。</summary>
        /// <param name="title">标题。</param>
        /// <param name="message">正文。</param>
        /// <param name="severity">严重级别，默认信息级。</param>
        /// <param name="duration">停留时长，缺省用默认 4 秒。</param>
        /// <returns>承载该通知的宿主窗口。</returns>
        public static FluentToastHost Show(string title, string message,
            InfoBarSeverity severity = InfoBarSeverity.Informational, TimeSpan? duration = null)
        {
            FluentToast toast = new FluentToast
            {
                Title = title,
                Message = message,
                Severity = severity
            };

            if (duration.HasValue)
            {
                toast.Duration = duration.Value;
            }

            return toast.Show();
        }
    }

    /// <summary>
    /// 承载单张通知卡片的无边框窗口，由 <see cref="FluentToastManager"/> 统一堆叠与清理。
    /// 对应蓝本的 <c>FluentToastHost : Form</c>；卡片的视觉在 FluentNotification.xaml 的隐式样式里。
    /// 标题直接沿用 <see cref="Window.Title"/>（无边框 + 不进任务栏，不会有副作用），
    /// 不再另注册同名依赖属性去遮蔽基类成员；正文与级别才是本类型新增的 <see cref="Message"/> / <see cref="Severity"/>。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentToastHost : Window
    {
        /// <summary>卡片宽度（DIP），对应蓝本的 340。</summary>
        public const double CardWidth = 340;

        /// <summary>标题与正文齐全时的卡片高度，对应蓝本的 74。</summary>
        public const double CardHeightFull = 74;

        /// <summary>只有单行文字时的卡片高度，对应蓝本的 50。</summary>
        public const double CardHeightCompact = 50;

        /// <summary>自动消失的最小间隔毫秒数，对应蓝本的 <c>Math.Max(500, ...)</c>。</summary>
        public const int MinAutoDismissMs = 500;

        /// <summary>卡片与屏幕边缘及相邻卡片的间距，对应蓝本的 12。</summary>
        public const double ScreenMargin = 12;

        private readonly DispatcherTimer _autoClose;
        private ButtonBase _dismiss;
        private TimeSpan _duration = TimeSpan.FromSeconds(4);
        private bool _fadingOut;
        private bool _hovered;

        static FluentToastHost()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToastHost), new FrameworkPropertyMetadata(typeof(FluentToastHost)));
        }

        /// <summary>创建通知宿主窗口：无边框、半透明合成、置顶、不进任务栏、不抢激活。</summary>
        public FluentToastHost()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Focusable = false;
            Background = Brushes.Transparent;
            WindowStartupLocation = WindowStartupLocation.Manual;
            UseLayoutRounding = true;
            Width = CardWidth;
            Height = CardHeightCompact;
            Opacity = 0;

            _autoClose = new DispatcherTimer();
            _autoClose.Tick += delegate { BeginDismiss(); };

            Loaded += OnHostLoaded;
            Unloaded += delegate
            {
                _autoClose.Stop();
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
            };
            Closed += delegate
            {
                _autoClose.Stop();
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                FluentToastManager.NotifyClosed(this);
            };
        }

        /// <summary>正文。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
            "Message",
            typeof(string),
            typeof(FluentToastHost),
            new PropertyMetadata(string.Empty, OnTextPropertyChanged));

        /// <summary>正文文字。</summary>
        public string Message
        {
            get { return (string)GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        /// <summary>严重级别（决定模板里的图标与配色触发器）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(InfoBarSeverity.Informational)]
        public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(
            "Severity",
            typeof(InfoBarSeverity),
            typeof(FluentToastHost),
            new PropertyMetadata(InfoBarSeverity.Informational, OnSeverityPropertyChanged));

        /// <summary>严重级别。</summary>
        public InfoBarSeverity Severity
        {
            get { return (InfoBarSeverity)GetValue(SeverityProperty); }
            set { SetValue(SeverityProperty, value); }
        }

        /// <summary>标题与正文是否都在的只读键（模板据此在两行版式与单行版式之间切换）。</summary>
        private static readonly DependencyPropertyKey HasBothTextPropertyKey = DependencyProperty.RegisterReadOnly(
            "HasBothText",
            typeof(bool),
            typeof(FluentToastHost),
            new PropertyMetadata(false));

        /// <summary>标题与正文是否都在（只读，供样式模板取用）。</summary>
        public static readonly DependencyProperty HasBothTextProperty = HasBothTextPropertyKey.DependencyProperty;

        /// <summary>标题与正文是否都在（只读状态，供样式模板取用）。</summary>
        public bool HasBothText
        {
            get { return (bool)GetValue(HasBothTextProperty); }
        }

        /// <summary>单行版式实际显示的文字的只读键（蓝本：有标题用标题，否则用正文）。</summary>
        private static readonly DependencyPropertyKey SingleTextPropertyKey = DependencyProperty.RegisterReadOnly(
            "SingleText",
            typeof(string),
            typeof(FluentToastHost),
            new PropertyMetadata(string.Empty));

        /// <summary>单行版式实际显示的文字（只读，供样式模板取用）。</summary>
        public static readonly DependencyProperty SingleTextProperty = SingleTextPropertyKey.DependencyProperty;

        /// <summary>单行版式实际显示的文字（只读状态，供样式模板取用）。</summary>
        public string SingleText
        {
            get { return (string)GetValue(SingleTextProperty); }
        }

        /// <summary>单行文字是否取自标题的只读键（蓝本：取标题时用粗体主文字色，取正文时用常规次文字色）。</summary>
        private static readonly DependencyPropertyKey SingleTextStrongPropertyKey = DependencyProperty.RegisterReadOnly(
            "SingleTextStrong",
            typeof(bool),
            typeof(FluentToastHost),
            new PropertyMetadata(false));

        /// <summary>单行文字是否取自标题（只读，供样式模板取用）。</summary>
        public static readonly DependencyProperty SingleTextStrongProperty = SingleTextStrongPropertyKey.DependencyProperty;

        /// <summary>单行文字是否取自标题（只读状态，供样式模板取用）。</summary>
        public bool SingleTextStrong
        {
            get { return (bool)GetValue(SingleTextStrongProperty); }
        }

        /// <summary>严重级圆形图标上的字形画刷的只读键（蓝本：恒白，仅浅色主题的警告级改用近黑主文字色）。</summary>
        private static readonly DependencyPropertyKey SeverityGlyphForegroundPropertyKey = DependencyProperty.RegisterReadOnly(
            "SeverityGlyphForeground",
            typeof(Brush),
            typeof(FluentToastHost),
            new PropertyMetadata(null));

        /// <summary>严重级圆形图标上的字形画刷（只读，供样式模板取用）。</summary>
        public static readonly DependencyProperty SeverityGlyphForegroundProperty = SeverityGlyphForegroundPropertyKey.DependencyProperty;

        /// <summary>严重级圆形图标上的字形画刷（只读状态，供样式模板取用）。</summary>
        public Brush SeverityGlyphForeground
        {
            get { return (Brush)GetValue(SeverityGlyphForegroundProperty); }
        }

        /// <summary>接上模板里的关闭按钮（蓝本在 OnMouseUp 里命中 CloseRect，这里换成真按钮）。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_dismiss != null)
            {
                _dismiss.Click -= OnDismissClick;
            }

            _dismiss = GetTemplateChild("PART_Dismiss") as ButtonBase;
            if (_dismiss != null)
            {
                _dismiss.Click += OnDismissClick;
            }
        }

        private void OnDismissClick(object sender, RoutedEventArgs e)
        {
            BeginDismiss();
        }

        /// <summary>立即开始消失（蓝本内部 <c>BeginDismiss</c> 的公开化，便于调用方主动收起）。</summary>
        public void Dismiss()
        {
            BeginDismiss();
        }

        /// <summary>指针是否停留在卡片上（蓝本同名内部状态）。</summary>
        internal bool IsHovered
        {
            get { return _hovered; }
        }

        /// <summary>由 <see cref="FluentToast.Show()"/> 把数据拷贝进窗口属性。</summary>
        internal void ApplyFrom(FluentToast toast)
        {
            _duration = toast.Duration;
            Title = toast.Title;
            Message = toast.Message;
            Severity = toast.Severity;
            UpdateTextLayout();
            UpdateSeverityGlyphForeground();
        }

        /// <summary>淡入并开始自动消失计时；同时挂上主题变更订阅。</summary>
        private void OnHostLoaded(object sender, RoutedEventArgs e)
        {
            // 先退订再订阅：Loaded 理论上可重复触发，避免叠加
            ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
            ApplicationThemeManager.ThemeChanged += OnThemeChanged;

            // 蓝本 OnHandleCreated：起淡入（每 30ms +0.15 ≈ 200ms）并启动自动消失计时
            DoubleAnimation fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(FluentMetrics.MediumAnimationDuration));
            BeginAnimation(OpacityProperty, fadeIn);

            _autoClose.Interval = TimeSpan.FromMilliseconds(Math.Max(MinAutoDismissMs, _duration.TotalMilliseconds));
            _autoClose.Stop();
            _autoClose.Start();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            UpdateSeverityGlyphForeground();
        }

        /// <summary>开始退场：停表、淡出（蓝本每 30ms -0.1 ≈ 300ms），动画收尾后关闭宿主窗口。</summary>
        private void BeginDismiss()
        {
            if (_fadingOut)
            {
                return;
            }

            _fadingOut = true;
            _autoClose.Stop();

            if (!IsVisible)
            {
                Close();
                return;
            }

            DoubleAnimation fadeOut = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(FluentMetrics.SlowAnimationDuration));
            fadeOut.Completed += delegate { Dispatcher.BeginInvoke(new Action(delegate { Close(); }), DispatcherPriority.Background); };
            BeginAnimation(OpacityProperty, fadeOut);
        }

        /// <summary>悬停暂停自动消失计时（蓝本 <c>OnMouseEnter</c>）。</summary>
        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            _autoClose.Stop();
        }

        /// <summary>移开后重新计时（蓝本用整段时长重启计时器，这里保持一致）。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            if (!_fadingOut)
            {
                _autoClose.Stop();
                _autoClose.Start();
            }
        }

        private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentToastHost)d).UpdateTextLayout();
        }

        private static void OnSeverityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentToastHost)d).UpdateSeverityGlyphForeground();
        }

        /// <summary>按标题 / 正文的有无切换单双行版式，并同步蓝本的 74 / 50 高度。</summary>
        private void UpdateTextLayout()
        {
            bool hasTitle = !string.IsNullOrEmpty(Title);
            bool hasMessage = !string.IsNullOrEmpty(Message);
            bool hasBoth = hasTitle && hasMessage;
            SetValue(HasBothTextPropertyKey, hasBoth);
            SetValue(SingleTextStrongPropertyKey, hasTitle);
            SetValue(SingleTextPropertyKey, hasTitle ? Title : Message);
            Height = hasBoth ? CardHeightFull : CardHeightCompact;
        }

        /// <summary>图标字形颜色：恒用反色文字令牌，仅浅色主题警告级改用主文字色（蓝本同款特例）。</summary>
        private void UpdateSeverityGlyphForeground()
        {
            FluentPalette palette = ApplicationThemeManager.Palette;
            bool darkGlyph = Severity == InfoBarSeverity.Warning && ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Light;
            SetValue(SeverityGlyphForegroundPropertyKey, darkGlyph ? palette.TextFillPrimaryBrush : palette.TextOnAccentSelectedTextBrush);
        }
    }

    /// <summary>
    /// 通知堆叠管理器：主屏工作区右上角、自上而下按 12 DIP 间距排布（蓝本同名内部类的直译）。
    /// 另负责兜底清理：应用主窗口关闭或调度器开始关闭时立刻收起所有在屏通知。
    /// </summary>
    internal static class FluentToastManager
    {
        private static readonly List<FluentToastHost> _open = new List<FluentToastHost>();
        private static bool _shutdownHooked;
        private static Window _watchedMainWindow;

        /// <summary>登记并显示一张卡片，随后重排所有在屏卡片。</summary>
        public static void Show(FluentToastHost host)
        {
            _open.Insert(0, host);
            HookShutdown();
            Layout();
            host.Show();
        }

        /// <summary>从在屏列表移除并重排（卡片退场后调用）。</summary>
        public static void Remove(FluentToastHost host)
        {
            if (_open.Remove(host))
            {
                Layout();
            }
        }

        /// <summary>重排在屏卡片：右上角对齐，间距 12（蓝本 <c>Layout</c> 的 DIP 版）。</summary>
        public static void Layout()
        {
            Rect area = SystemParameters.WorkArea;
            double gap = FluentToastHost.ScreenMargin;
            double top = area.Top + gap;
            foreach (FluentToastHost host in _open)
            {
                double width = host.Width > 0 ? host.Width : FluentToastHost.CardWidth;
                double height = host.Height > 0 ? host.Height : FluentToastHost.CardHeightCompact;
                host.Left = Math.Max(area.Left, area.Right - width - gap);
                host.Top = top;
                top += height + gap;
            }
        }

        /// <summary>窗口自己关闭 / 用户点掉时由宿主调用，等价蓝本的 FormClosed 清理。</summary>
        internal static void NotifyClosed(FluentToastHost host)
        {
            Remove(host);
        }

        /// <summary>应用退出时立刻收起全部通知，避免残留窗口阻止或延迟进程结束。</summary>
        private static void CloseAll()
        {
            FluentToastHost[] snapshot = _open.ToArray();
            foreach (FluentToastHost host in snapshot)
            {
                Remove(host);
                try
                {
                    host.Close();
                }
                catch (InvalidOperationException)
                {
                    // 已处于关闭流程中：忽略
                }
            }
        }

        private static void HookShutdown()
        {
            Application application = Application.Current;
            if (application == null)
            {
                return;
            }

            if (!_shutdownHooked)
            {
                application.Dispatcher.ShutdownStarted += delegate { CloseAll(); };
                _shutdownHooked = true;
            }

            Window main = application.MainWindow;
            if (main != null && !ReferenceEquals(main, _watchedMainWindow))
            {
                if (_watchedMainWindow != null)
                {
                    _watchedMainWindow.Closed -= OnMainWindowClosed;
                }

                _watchedMainWindow = main;
                main.Closed += OnMainWindowClosed;
            }
        }

        private static void OnMainWindowClosed(object sender, EventArgs e)
        {
            CloseAll();
        }
    }
}
