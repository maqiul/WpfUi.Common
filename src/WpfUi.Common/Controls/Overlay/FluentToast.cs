using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WpfUi.Common.Interop;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 通知堆叠的原点模式：钉在屏幕工作区角，还是跟着某个宿主窗口角。
    /// </summary>
    public enum ToastAnchor
    {
        /// <summary>
        /// 按 <see cref="SystemParameters.WorkArea"/>（主屏工作区）右上角排布。
        /// 这是蓝本与 1.0.5 及以前的唯一行为，也是不传 owner 时的默认值。
        /// </summary>
        WorkArea,

        /// <summary>
        /// 按 <see cref="Window.Owner"/> 的右上角排布，随其移动 / 缩放 / 最大化 / 跨屏实时重排。
        /// 该模式下宿主窗口不再是全局置顶（<see cref="Window.Topmost"/> 置 false）：
        /// 从属关系已保证它压在 owner 之上，置顶反而会盖住无关应用。没给出锚定窗口时行为退回
        /// <see cref="WorkArea"/>，<see cref="Window.Topmost"/> 也照样留着。
        /// </summary>
        OwnerWindow
    }

    /// <summary>
    /// 应用内 Fluent 通知：在主屏右上角滑入的无边框卡片，多条自动堆叠，
    /// 悬停暂停计时、移开后按剩余时间续计，到时淡出关闭。对应 WinformUi 的 <c>FluentToast</c>。
    /// <para>
    /// 蓝本 → WPF 的逐条映射：
    /// <list type="bullet">
    /// <item><description><c>FluentToast</c>（纯数据类 + <c>Show()</c>）→ 同名同结构；
    /// <c>Title</c> / <c>Message</c> / <c>Severity</c> / <c>Duration</c> 属性同名，静态
    /// <c>Show(title, message, severity, duration)</c> 重载签名一致（该四参重载为二进制兼容原样保留，
    /// 新代码走带可选 <c>owner</c> 的五参重载）。</description></item>
    /// <item><description><c>FluentToastHost : Form</c>（无边框顶层窗口）→ <see cref="FluentToastHost"/> :
    /// <c>Window</c>（<c>WindowStyle.None</c> + <c>AllowsTransparency</c>，与本库 <c>FluentMessageBoxWindow</c> 同款）；
    /// <c>ShowWithoutActivation</c> → WPF 的 <c>Show()</c> 本就不抢激活，另置 <c>ShowActivated=false</c>、<c>Focusable=false</c>。
    /// 蓝本逐帧 <c>Opacity += 0.15</c> 的定时淡入淡出 → <c>DoubleAnimation</c>（时长取
    /// <see cref="FluentMetrics.MediumAnimationDuration"/> / <see cref="FluentMetrics.SlowAnimationDuration"/>）。</description></item>
    /// <item><description><c>FluentToastManager</c>（内部静态：堆叠、间距 12）→ 同名内部静态类；
    /// <c>Screen.PrimaryScreen.WorkingArea</c> → <see cref="SystemParameters.WorkArea"/>（主屏工作区，DIP）。
    /// 蓝本按 DPI 缩放像素值 → WPF 布局天然按 DIP，尺寸 340×74/50 直接用蓝本的 96DPI 设计值。
    /// 蓝本只有屏幕角一种排布，<see cref="ToastAnchor.OwnerWindow"/>（锚定到某个应用窗口并跟随其移动 /
    /// 缩放 / 最大化 / 跨屏，按窗口分组各成一叠）是本库在蓝本之外补的能力。
    /// 排布角是两处刻意偏离之一：蓝本后来把新条钉到工作区<b>右下</b>角、整叠向上生长，本库保持
    /// <b>右上</b>角，因为锚定模式（蓝本没有）同样按窗口右上角排布，两处一致才对得上；
    /// 「排不下就让最旧一条让位」则照抄蓝本，免得卡片停到看不见的屏外继续计时。</description></item>
    /// <item><description>卡片自绘（圆角 8、严重级淡背景 BlendOverParent、24 圆底严重级图标、右侧 22×22 关闭钮）
    /// → 模板化：底色用不透明 <c>SolidBackgroundFillQuarternaryBrush</c> 垫在模板的 <c>Surface</c> 上、
    /// 严重级半透明背景叠在上面，等效蓝本「与父色混合」（蓝本的父色对顶层窗回落成主题背景色），
    /// 且不透出窗口下方内容；其余全部走调色板令牌（见 FluentNotification.xaml）。</description></item>
    /// <item><description><c>_autoClose</c>（WinForms Timer，最小 500ms）→ <c>DispatcherTimer</c>，下限同为 500ms；
    /// 蓝本的 <c>_deadline</c> / <c>_remaining</c>（悬停只暂停、移开按<b>剩余</b>时间续计，免得反复擦过卡片
    /// 把它永久留在屏上）→ 同名字段与同一算法；<c>_fade</c> 定时器的职责并入动画，卸载 / 关闭时统一停表退订。</description></item>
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
            OwnerTopInset = double.NaN;
        }

        /// <summary>标题（粗体行），与正文同时给出时各占一行。</summary>
        public string Title { get; set; }

        /// <summary>正文。</summary>
        public string Message { get; set; }

        /// <summary>严重级别，决定图标、图标圆底色与卡片淡背景。</summary>
        public InfoBarSeverity Severity { get; set; }

        /// <summary>自动消失前的停留时长；指针悬停在卡片上期间暂停。</summary>
        public TimeSpan Duration { get; set; }

        /// <summary>
        /// 锚定宿主：给定时通知挂在该窗口之上，并随它移动 / 缩放 / 最小化恢复。
        /// 与 <see cref="Anchor"/> 的配合：<see cref="ToastAnchor.OwnerWindow"/> 时排布原点取它的右上角；
        /// <see cref="ToastAnchor.WorkArea"/> 时只借它做 z-order 与最小化联动，位置仍是屏幕角。
        /// </summary>
        public Window Owner { get; set; }

        /// <summary>排布原点模式，默认 <see cref="ToastAnchor.WorkArea"/>（与旧版本行为一致）。</summary>
        public ToastAnchor Anchor { get; set; }

        /// <summary>
        /// 锚定窗口时整叠通知额外下移的 DIP 数，用来避开自定义标题栏。
        /// <c>double.NaN</c>（默认）表示自动：owner 是延伸标题栏的 <see cref="FluentWindow"/> 时取它的
        /// <see cref="FluentWindow.TitleBarHeight"/>，否则取 0。
        /// </summary>
        public double OwnerTopInset { get; set; }

        /// <summary>显示这条通知，并返回承载它的宿主窗口供高级处理。</summary>
        public FluentToastHost Show()
        {
            FluentToastHost host = new FluentToastHost();
            host.ApplyFrom(this);
            FluentToastManager.Show(host);
            return host;
        }

        /// <summary>
        /// 一步显示一条通知（蓝本同名静态重载）。为二进制兼容保留：1.0.5 及以前编译出来的调用方绑的就是这个签名。
        /// 新代码用 <see cref="Show(string, string, InfoBarSeverity, TimeSpan?, Window)"/>。
        /// </summary>
        /// <param name="title">标题。</param>
        /// <param name="message">正文。</param>
        /// <param name="severity">严重级别。</param>
        /// <param name="duration">停留时长。</param>
        /// <returns>承载该通知的宿主窗口。</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static FluentToastHost Show(string title, string message,
            InfoBarSeverity severity, TimeSpan? duration)
        {
            return Show(title, message, severity, duration, null);
        }

        /// <summary>一步显示一条通知，可选锚定到指定窗口。</summary>
        /// <param name="title">标题。</param>
        /// <param name="message">正文。</param>
        /// <param name="severity">严重级别，默认信息级。</param>
        /// <param name="duration">停留时长，缺省用默认 4 秒。</param>
        /// <param name="owner">锚定宿主窗口；给定时按它的右上角排布且不全局置顶，传 null 即屏幕工作区角。</param>
        /// <returns>承载该通知的宿主窗口。</returns>
        public static FluentToastHost Show(string title, string message,
            InfoBarSeverity severity = InfoBarSeverity.Informational, TimeSpan? duration = null, Window owner = null)
        {
            FluentToast toast = new FluentToast
            {
                Title = title,
                Message = message,
                Severity = severity,
                Owner = owner
            };

            if (duration.HasValue)
            {
                toast.Duration = duration.Value;
            }

            if (owner != null)
            {
                toast.Anchor = ToastAnchor.OwnerWindow;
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

        /// <summary>本轮自动消失的到期时刻（<see cref="Environment.TickCount"/> 口径），对应蓝本同名字段。</summary>
        private int _deadline;

        /// <summary>悬停时冻结下来的剩余毫秒数，对应蓝本同名字段。</summary>
        private int _remaining;

        private bool _fadingOut;
        private bool _hovered;
        private bool _ownerAttached;
        private bool _ownerPending;

        static FluentToastHost()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToastHost), new FrameworkPropertyMetadata(typeof(FluentToastHost)));

            // 标题沿用基类 Title（无边框 + 不进任务栏，不会有副作用），但单 / 双行版式得跟着它重算，
            // 所以补一个与 Message 同路的回调，省掉「显示后改标题不生效」这条隐坑
            TitleProperty.OverrideMetadata(typeof(FluentToastHost), new FrameworkPropertyMetadata(OnTextPropertyChanged));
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
                DetachOwnerHooks();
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

        /// <summary>排布原点模式：屏幕工作区角（默认）还是 <see cref="Window.Owner"/> 窗口角。</summary>
        [Category("Fluent UI")]
        [DefaultValue(ToastAnchor.WorkArea)]
        public static readonly DependencyProperty AnchorProperty = DependencyProperty.Register(
            "Anchor",
            typeof(ToastAnchor),
            typeof(FluentToastHost),
            new PropertyMetadata(ToastAnchor.WorkArea, OnAnchorPropertyChanged));

        /// <summary>排布原点模式。改成 <see cref="ToastAnchor.OwnerWindow"/> 需要 <see cref="Window.Owner"/> 或
        /// <see cref="FluentToast.Owner"/> 给出锚定窗口，否则仍按屏幕工作区角排布。</summary>
        public ToastAnchor Anchor
        {
            get { return (ToastAnchor)GetValue(AnchorProperty); }
            set { SetValue(AnchorProperty, value); }
        }

        /// <summary>锚定窗口时整叠通知额外下移的 DIP 数；<c>double.NaN</c> 表示自动避开自定义标题栏。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty OwnerTopInsetProperty = DependencyProperty.Register(
            "OwnerTopInset",
            typeof(double),
            typeof(FluentToastHost),
            new PropertyMetadata(double.NaN, OnOwnerTopInsetPropertyChanged));

        /// <summary>锚定窗口时整叠通知额外下移的 DIP 数（只在 <see cref="ToastAnchor.OwnerWindow"/> 下生效）。
        /// 默认 <c>double.NaN</c>＝自动：锚定对象是延伸标题栏的 <see cref="FluentWindow"/> 时取它的
        /// <see cref="FluentWindow.TitleBarHeight"/>，否则取 0。</summary>
        public double OwnerTopInset
        {
            get { return (double)GetValue(OwnerTopInsetProperty); }
            set { SetValue(OwnerTopInsetProperty, value); }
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

            // 图标字形色是只读状态，不经 ApplyFrom（直接 new 宿主窗用）时会是 null，模板一就位就先算一次
            UpdateSeverityGlyphForeground();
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
            OwnerTopInset = toast.OwnerTopInset;

            // 锚定窗口要先落，Anchor 的回调要靠它判断「是否真的有了跟随对象」
            FollowOwner = toast.Owner;
            Anchor = toast.Anchor;
            UpdateTextLayout();
            UpdateSeverityGlyphForeground();
        }

        /// <summary>要跟随的锚定窗口（从属关系可能还没建立，见 <see cref="EnsureOwnerAttached"/>）。</summary>
        internal Window FollowOwner { get; set; }

        /// <summary>当前已订阅跟随事件的窗口，用于对称退订。</summary>
        internal Window WatchedOwner { get; set; }

        /// <summary>建立与锚定窗口的从属关系。WPF 要求 owner 先有 HWND，没建好时挂 <c>SourceInitialized</c> 补一次。</summary>
        internal void EnsureOwnerAttached()
        {
            Window owner = FollowOwner;
            if (owner == null || _ownerAttached || ReferenceEquals(owner, this))
            {
                return;
            }

            if (PresentationSource.FromVisual(owner) != null)
            {
                AttachOwner(owner);
                return;
            }

            if (_ownerPending)
            {
                return;
            }

            _ownerPending = true;
            owner.SourceInitialized += OnOwnerSourceInitialized;
            owner.Closed += OnOwnerClosedBeforeAttach;
        }

        private void AttachOwner(Window owner)
        {
            _ownerAttached = true;
            _ownerPending = false;
            Owner = owner;

            // 补挂成功才算真的锚定上了，此时才摘全局置顶
            ApplyAnchorTopmost();
        }

        private void OnOwnerSourceInitialized(object sender, EventArgs e)
        {
            Window owner = (Window)sender;
            owner.SourceInitialized -= OnOwnerSourceInitialized;
            owner.Closed -= OnOwnerClosedBeforeAttach;
            AttachOwner(owner);
            FluentToastManager.Layout();
        }

        private void OnOwnerClosedBeforeAttach(object sender, EventArgs e)
        {
            Window owner = (Window)sender;
            owner.SourceInitialized -= OnOwnerSourceInitialized;
            owner.Closed -= OnOwnerClosedBeforeAttach;
            _ownerPending = false;
        }

        private void DetachOwnerHooks()
        {
            Window owner = FollowOwner;
            if (_ownerPending && owner != null)
            {
                owner.SourceInitialized -= OnOwnerSourceInitialized;
                owner.Closed -= OnOwnerClosedBeforeAttach;
                _ownerPending = false;
            }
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

            ArmAutoDismiss();
        }

        /// <summary>按完整时长上表，并记下到期时刻（蓝本 OnHandleCreated 的 <c>_deadline</c> 赋值）。</summary>
        private void ArmAutoDismiss()
        {
            int ms = Math.Max(MinAutoDismissMs, (int)Math.Min(_duration.TotalMilliseconds, int.MaxValue - 1));
            _autoClose.Interval = TimeSpan.FromMilliseconds(ms);
            _remaining = ms;
            _deadline = Environment.TickCount + ms;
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

        /// <summary>悬停暂停自动消失计时，并冻结剩余时间（蓝本 <c>OnMouseEnter</c>）。</summary>
        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            PauseAutoDismiss();
        }

        /// <summary>移开后按<b>剩余</b>时间续计（蓝本同款：若整段重来，反复擦过卡片就永远收不掉）。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            ResumeAutoDismiss();
        }

        /// <summary>停表并记下还剩多少毫秒（蓝本 <c>_remaining = _deadline - TickCount</c>）。</summary>
        internal void PauseAutoDismiss()
        {
            _remaining = _deadline - Environment.TickCount;
            _autoClose.Stop();
        }

        /// <summary>用冻结的剩余时间重新上表；剩余已被耗尽（蓝本同款兜底）就退回原时长，不额外续命。</summary>
        internal void ResumeAutoDismiss()
        {
            if (_fadingOut)
            {
                return;
            }

            int ms = Math.Max(1, _remaining > 0 ? _remaining : (int)_autoClose.Interval.TotalMilliseconds);
            _autoClose.Interval = TimeSpan.FromMilliseconds(ms);
            _deadline = Environment.TickCount + ms;
            _autoClose.Stop();
            _autoClose.Start();
        }

        private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentToastHost)d).UpdateTextLayout();
        }

        private static void OnSeverityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentToastHost)d).UpdateSeverityGlyphForeground();
        }

        private static void OnAnchorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentToastHost host = (FluentToastHost)d;
            host.ApplyAnchorTopmost();
            FluentToastManager.SyncWatch(host);
            FluentToastManager.Layout();
        }

        private static void OnOwnerTopInsetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentToastManager.Layout();
        }

        /// <summary>
        /// 锚定到窗口且确实有跟随对象时才摘掉全局置顶：从属关系已经保证压在 owner 之上，置顶会盖住无关应用。
        /// 只写了 <see cref="AnchorProperty"/> 却没给 owner 时排布退回屏幕工作区角，置顶也就得留着，否则通知会躲在别的窗口后面。
        /// </summary>
        private void ApplyAnchorTopmost()
        {
            Topmost = !(Anchor == ToastAnchor.OwnerWindow && FollowOwner != null);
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
    /// 通知堆叠管理器：按锚点分组排布，未锚定的沿用蓝本「主屏工作区右上角、自上而下 12 DIP 间距」，
    /// 锚定到窗口的按该窗口右上角排布并随其移动 / 缩放 / 最大化 / 跨屏重排；一组排到放不下时收起最旧一条。
    /// 另负责兜底清理：应用主窗口关闭或调度器开始关闭时立刻收起所有在屏通知。
    /// </summary>
    internal static class FluentToastManager
    {
        private static readonly List<FluentToastHost> _open = new List<FluentToastHost>();
        private static readonly Dictionary<Window, OwnerWatch> _watches = new Dictionary<Window, OwnerWatch>();

        /// <summary>屏幕工作区分组的字典键（锚定分组用窗口对象本身作键，null 不能当键）。</summary>
        private static readonly object ScreenKey = new object();

        private static bool _shutdownHooked;
        private static Window _watchedMainWindow;

        /// <summary>登记并显示一张卡片，随后重排该锚点下的整叠卡片。</summary>
        public static void Show(FluentToastHost host)
        {
            _open.Insert(0, host);
            HookShutdown();
            host.EnsureOwnerAttached();
            SyncWatch(host);
            Layout();
            host.Show();
        }

        /// <summary>从在屏列表移除并重排（卡片退场后调用）。</summary>
        public static void Remove(FluentToastHost host)
        {
            if (!_open.Remove(host))
            {
                return;
            }

            ReleaseWatch(host);
            Layout();
        }

        /// <summary>按宿主当前锚点补齐或撤掉窗口跟随订阅（登记时、以及 Anchor / 锚定窗口变化时调用）。</summary>
        internal static void SyncWatch(FluentToastHost host)
        {
            Window target = host.Anchor == ToastAnchor.OwnerWindow ? host.FollowOwner : null;
            if (ReferenceEquals(host.WatchedOwner, target))
            {
                return;
            }

            ReleaseWatch(host);
            if (target == null)
            {
                return;
            }

            OwnerWatch watch;
            if (_watches.TryGetValue(target, out watch))
            {
                watch.AddRef();
            }
            else
            {
                _watches[target] = new OwnerWatch(target);
            }

            host.WatchedOwner = target;
        }

        /// <summary>重入守卫：挤除旧卡片会触发它的 Closed → Remove → Layout，不挡住就是无限递归。</summary>
        private static bool _layingOut;

        /// <summary>
        /// 重排在屏卡片：按锚点各自成叠，组内自上而下间距 12（蓝本 <c>Layout</c> 的 DIP 版，
        /// 只是排布角按右上角而非蓝本现在的右下角——与锚定模式对齐）。排到组底放不下时让最旧一条
        /// 先收起（蓝本同款），不然卡片会停在看不见的屏外继续占列表、继续计时。
        /// </summary>
        public static void Layout()
        {
            if (_layingOut || _open.Count == 0)
            {
                return;
            }

            _layingOut = true;
            try
            {
                double gap = FluentToastHost.ScreenMargin;
                Dictionary<object, double> tops = new Dictionary<object, double>();
                foreach (FluentToastHost host in _open.ToArray())
                {
                    bool anchored = host.Anchor == ToastAnchor.OwnerWindow && host.FollowOwner != null;
                    Rect area = anchored ? AnchorRect(host) : SystemParameters.WorkArea;
                    object key = anchored ? (object)host.FollowOwner : ScreenKey;
                    double width = host.Width > 0 ? host.Width : FluentToastHost.CardWidth;
                    double height = host.Height > 0 ? host.Height : FluentToastHost.CardHeightCompact;
                    double top;
                    bool stacked = tops.TryGetValue(key, out top);
                    if (!stacked)
                    {
                        top = area.Top + gap;
                    }

                    // 组里已有卡片且这一张压过底界：让位的是它（越往后越旧），新来的那条永远保位
                    if (stacked && top + height > area.Bottom - gap)
                    {
                        Remove(host);
                        try
                        {
                            host.Close();
                        }
                        catch (InvalidOperationException)
                        {
                            // 已在关闭流程中：忽略
                        }

                        continue;
                    }

                    host.Left = Math.Max(area.Left, area.Right - width - gap);
                    host.Top = top;
                    tops[key] = top + height + gap;
                }
            }
            finally
            {
                _layingOut = false;
            }
        }

        /// <summary>窗口自己关闭 / 用户点掉时由宿主调用，等价蓝本的 FormClosed 清理。</summary>
        internal static void NotifyClosed(FluentToastHost host)
        {
            Remove(host);
        }

        /// <summary>锚定窗口的排布矩形。窗口坐标与工作区同为 DIP，全程不做物理像素换算。</summary>
        private static Rect AnchorRect(FluentToastHost host)
        {
            Window owner = host.FollowOwner;
            double left = owner.Left;
            double top = owner.Top;
            double width = owner.ActualWidth > 0 ? owner.ActualWidth : owner.Width;
            double height = owner.ActualHeight > 0 ? owner.ActualHeight : owner.Height;

            if (double.IsNaN(left) || double.IsInfinity(left) || double.IsNaN(top) || double.IsInfinity(top) ||
                width <= 0 || height <= 0)
            {
                // owner 还没定位（尚未显示）：这轮先按屏幕角排，它显示或移动后自会重排
                return SystemParameters.WorkArea;
            }

            if (owner.WindowState == WindowState.Maximized)
            {
                Rect frame;
                if (TryGetFrameRect(owner, out frame))
                {
                    // 最大化时 WPF 报的窗口矩形含越出工作区的那圈外框（Left / Top 常为负），换成 DWM 实际绘制的外框
                    left = frame.Left;
                    top = frame.Top;
                    width = frame.Width;
                    height = frame.Height;
                }
            }

            double inset = ResolveTopInset(host, owner);
            return new Rect(left, top + inset, width, Math.Max(0, height - inset));
        }

        /// <summary>顶部额外内缩：显式给值优先，否则锚定对象是延伸标题栏的 FluentWindow 时让开标题栏。</summary>
        private static double ResolveTopInset(FluentToastHost host, Window owner)
        {
            double inset = host.OwnerTopInset;
            if (!double.IsNaN(inset))
            {
                return Math.Max(0, inset);
            }

            FluentWindow fluent = owner as FluentWindow;
            if (fluent != null && fluent.ExtendsContentIntoTitleBar)
            {
                return fluent.TitleBarHeight;
            }

            return 0;
        }

        /// <summary>取 DWM 实际绘制的外框并换算成 DIP。</summary>
        private static bool TryGetFrameRect(Window window, out Rect rect)
        {
            rect = Rect.Empty;
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            NativeMethods.NativeRect frame;
            if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS, out frame,
                Marshal.SizeOf(typeof(NativeMethods.NativeRect))) != 0)
            {
                return false;
            }

            PresentationSource source = PresentationSource.FromVisual(window);
            if (source == null || source.CompositionTarget == null)
            {
                return false;
            }

            Point from = source.CompositionTarget.TransformFromDevice.Transform(new Point(frame.Left, frame.Top));
            Point to = source.CompositionTarget.TransformFromDevice.Transform(new Point(frame.Right, frame.Bottom));
            if (to.X <= from.X || to.Y <= from.Y)
            {
                return false;
            }

            rect = new Rect(from, to);
            return true;
        }

        private static void ReleaseWatch(FluentToastHost host)
        {
            Window owner = host.WatchedOwner;
            if (owner == null)
            {
                return;
            }

            host.WatchedOwner = null;
            OwnerWatch watch;
            if (!_watches.TryGetValue(owner, out watch))
            {
                return;
            }

            if (watch.Release() > 0)
            {
                return;
            }

            _watches.Remove(owner);
            watch.Dispose();
        }

        /// <summary>一个锚定窗口的跟随订阅：同窗口的多张卡片共用一组处理器，最后一张收起时退订。</summary>
        private sealed class OwnerWatch
        {
            private readonly Window _owner;
            private int _refs;

            internal OwnerWatch(Window owner)
            {
                _owner = owner;
                _refs = 1;
                owner.LocationChanged += OnOwnerMoved;
                owner.SizeChanged += OnOwnerSized;
                owner.StateChanged += OnOwnerMoved;
                owner.Closed += OnOwnerClosed;
            }

            internal void AddRef()
            {
                _refs++;
            }

            /// <summary>减一张卡片，返回剩余引用数。</summary>
            internal int Release()
            {
                _refs--;
                return _refs;
            }

            internal void Dispose()
            {
                _owner.LocationChanged -= OnOwnerMoved;
                _owner.SizeChanged -= OnOwnerSized;
                _owner.StateChanged -= OnOwnerMoved;
                _owner.Closed -= OnOwnerClosed;
            }

            private void OnOwnerMoved(object sender, EventArgs e)
            {
                Layout();
            }

            private void OnOwnerSized(object sender, SizeChangedEventArgs e)
            {
                Layout();
            }

            private void OnOwnerClosed(object sender, EventArgs e)
            {
                CloseOwnerGroup(_owner);
            }
        }

        /// <summary>锚定窗口关闭时收起它名下整叠通知（<see cref="Remove"/> 里顺带退订并释放引用）。</summary>
        private static void CloseOwnerGroup(Window owner)
        {
            foreach (FluentToastHost host in _open.ToArray())
            {
                if (!ReferenceEquals(host.FollowOwner, owner))
                {
                    continue;
                }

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
