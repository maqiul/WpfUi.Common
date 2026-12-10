using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>抽屉滑入所来自的边（与蓝本 <c>FluentDrawerPlacement</c> 同名同序）。</summary>
    public enum FluentDrawerPlacement
    {
        /// <summary>从左边滑入。</summary>
        Left,

        /// <summary>从右边滑入。</summary>
        Right,

        /// <summary>从上边滑入。</summary>
        Top,

        /// <summary>从下边滑入。</summary>
        Bottom
    }

    /// <summary>
    /// 滑入式侧边面板：从所在容器（或经 <see cref="ShowIn"/> 注入的宿主窗口）的某条边滑入，
    /// 可选半透明遮罩，点遮罩 / Esc 关闭。对应 WinformUi 的 <c>FluentDrawer</c>。
    /// <para>
    /// 蓝本 → WPF 的逐条映射：
    /// <list type="bullet">
    /// <item><description><c>FluentDrawer : Panel</c>（塞进父容器的子控件）→ <see cref="FluentDrawer"/> :
    /// <c>ContentControl</c>：遮罩 + 滑层都在自身模板内同层渲染，摆放方式是把抽屉放进要覆盖的布局区域
    /// （或 <see cref="ShowIn"/> 借 <c>WindowOverlayHost</c> 盖到宿主窗口上，对应蓝本的「铺满 Parent」）。</description></item>
    /// <item><description><c>Opening / Closing</c>（<c>CancelEventHandler</c>，可取消）、<c>Opened / Closed</c>、
    /// <c>Open / Close / Toggle</c>、<c>IsOpen / IsAnimating</c>、<c>Placement / PanelWidth / Duration /
    /// ShowScrim / ScrimOpacity / CloseOnScrimClick / CloseOnEscape</c> → 全部同名；
    /// 中途反向开合沿用蓝本的「从当前进度续跑」语义。</description></item>
    /// <item><description>蓝本 15ms 定时器 + <c>1-(1-t)^3</c> 三次缓出 + <c>Spent()</c> 反推已耗时
    /// → <c>DoubleAnimation</c>（<see cref="CubicEase"/> EaseOut，剩余时长按同一反函数
    /// <c>duration × (1-q)^(1/3)</c> 折算）；<c>Duration=0</c> 仍表示瞬开瞬关。</description></item>
    /// <item><description><c>FluentDrawerScrim</c>（GDI 无逐窗口 alpha，只能画父容器快照 + 黑纱）
    /// → 真半透明遮罩 Border（<c>SmokeFillDefaultBrush</c>），随滑动进度调不透明度；
    /// <c>ScrimOpacity</c> 的 0..1 归一为遮罩层不透明度（0.55 即本库对话框同款标准烟罩，更大只封顶不加深）。</description></item>
    /// <item><description>面板底色蓝本用 <c>LayerFillDefault</c>（半透明）→ 改用不透明
    /// <c>SolidBackgroundFillQuarternaryBrush</c>，避免透出下层内容；面向内容的 1px 内沿描边仍用
    /// <c>SurfaceStrokeFlyout</c>，按 <see cref="Placement"/> 由模板触发器换边。</description></item>
    /// <item><description><c>ProcessCmdKey</c> 拦截 Esc → 挂到所在 <c>Window</c> 的
    /// <c>PreviewKeyDown</c>（打开期间），退场 / 卸载时摘除；父容器尺寸变化蓝本要重算 Bounds，
    /// WPF 由布局自动完成。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 滑入面板，从 Placement 边滑入，可带遮罩点按关闭。")]
    public class FluentDrawer : ContentControl
    {
        /// <summary>面板默认厚度（DIP），对应蓝本的 280。</summary>
        public const double DefaultPanelWidth = 280;

        /// <summary>面板厚度下限，对应蓝本的 <c>Math.Max(24, value)</c>。</summary>
        public const double MinPanelWidth = 24;

        /// <summary>默认滑动时长（毫秒），对应蓝本的 240；0 表示瞬开瞬关。</summary>
        public const int DefaultDurationMs = 240;

        /// <summary>遮罩默认强度，对应蓝本的 0.55。</summary>
        public const double DefaultScrimOpacity = 0.55;

        private readonly TranslateTransform _slide = new TranslateTransform();
        private Border _scrim;
        private Border _panel;
        private Window _windowHook;
        private WindowOverlayHost _overlayHost;
        private bool _isOpen;
        private bool _opening;
        private bool _animating;
        private int _epoch;

        static FluentDrawer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentDrawer), new FrameworkPropertyMetadata(typeof(FluentDrawer)));
        }

        /// <summary>创建抽屉（初始为收起态，样式里默认折叠）。</summary>
        public FluentDrawer()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;
            IsTabStop = false;

            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                if (_isOpen || _animating)
                {
                    EnsureWindowHook();
                }
            };
            Unloaded += delegate
            {
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                DetachWindowHook();
            };
        }

        /// <summary>滑入所来自的边。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentDrawerPlacement.Left)]
        public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
            "Placement",
            typeof(FluentDrawerPlacement),
            typeof(FluentDrawer),
            new PropertyMetadata(FluentDrawerPlacement.Left, OnPlacementPropertyChanged));

        /// <summary>滑入边。</summary>
        
        public FluentDrawerPlacement Placement
        {
            get { return (FluentDrawerPlacement)GetValue(PlacementProperty); }
            set { SetValue(PlacementProperty, value); }
        }

        /// <summary>面板从边向内量出的厚度（DIP，下限 24）。蓝本是设备像素，WPF 用逻辑像素。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultPanelWidth)]
        public static readonly DependencyProperty PanelWidthProperty = DependencyProperty.Register(
            "PanelWidth",
            typeof(double),
            typeof(FluentDrawer),
            new FrameworkPropertyMetadata(DefaultPanelWidth, OnPanelWidthPropertyChanged, CoercePanelWidth));

        /// <summary>面板厚度（DIP）。</summary>
        
        public double PanelWidth
        {
            get { return (double)GetValue(PanelWidthProperty); }
            set { SetValue(PanelWidthProperty, value); }
        }

        /// <summary>滑动时长（毫秒）；0 表示瞬开瞬关（蓝本同款）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultDurationMs)]
        public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
            "Duration",
            typeof(int),
            typeof(FluentDrawer),
            new FrameworkPropertyMetadata(DefaultDurationMs, null, CoerceDuration));

        /// <summary>滑动时长（毫秒），0 为瞬开瞬关。</summary>
        
        public int Duration
        {
            get { return (int)GetValue(DurationProperty); }
            set { SetValue(DurationProperty, value); }
        }

        /// <summary>是否压暗面板背后的内容，并允许点遮罩关闭。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowScrimProperty = DependencyProperty.Register(
            "ShowScrim",
            typeof(bool),
            typeof(FluentDrawer),
            new PropertyMetadata(true));

        /// <summary>是否显示遮罩。</summary>
        
        public bool ShowScrim
        {
            get { return (bool)GetValue(ShowScrimProperty); }
            set { SetValue(ShowScrimProperty, value); }
        }

        /// <summary>遮罩强度（0 到 1，钳位）。0.55 即本库标准烟罩，再大按上限处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultScrimOpacity)]
        public static readonly DependencyProperty ScrimOpacityProperty = DependencyProperty.Register(
            "ScrimOpacity",
            typeof(double),
            typeof(FluentDrawer),
            new FrameworkPropertyMetadata(DefaultScrimOpacity, OnScrimOpacityPropertyChanged, CoerceScrimOpacity));

        /// <summary>遮罩强度。</summary>
        
        public double ScrimOpacity
        {
            get { return (double)GetValue(ScrimOpacityProperty); }
            set { SetValue(ScrimOpacityProperty, value); }
        }

        /// <summary>点击遮罩是否关闭面板（蓝本同名，仅在完全展开后生效）。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        public static readonly DependencyProperty CloseOnScrimClickProperty = DependencyProperty.Register(
            "CloseOnScrimClick",
            typeof(bool),
            typeof(FluentDrawer),
            new PropertyMetadata(true));

        /// <summary>点遮罩是否关闭。</summary>
        
        public bool CloseOnScrimClick
        {
            get { return (bool)GetValue(CloseOnScrimClickProperty); }
            set { SetValue(CloseOnScrimClickProperty, value); }
        }

        /// <summary>按 Esc 是否关闭面板（蓝本同名）。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        public static readonly DependencyProperty CloseOnEscapeProperty = DependencyProperty.Register(
            "CloseOnEscape",
            typeof(bool),
            typeof(FluentDrawer),
            new PropertyMetadata(true));

        /// <summary>Esc 是否关闭。</summary>
        
        public bool CloseOnEscape
        {
            get { return (bool)GetValue(CloseOnEscapeProperty); }
            set { SetValue(CloseOnEscapeProperty, value); }
        }

        /// <summary>开合进度（0 收起、1 全开），由滑动动画驱动；内部实现细节，蓝本对应 <c>_along</c>。</summary>
        internal static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
            "Progress",
            typeof(double),
            typeof(FluentDrawer),
            new PropertyMetadata(0.0, OnProgressPropertyChanged));

        /// <summary>面板是否已完全打开。</summary>
        [Browsable(false)]
        public bool IsOpen
        {
            get { return _isOpen; }
        }

        /// <summary>是否正在滑动。</summary>
        [Browsable(false)]
        public bool IsAnimating
        {
            get { return _animating; }
        }

        /// <summary>面板开始滑入前触发；置 <c>Cancel</c> 可阻止打开（蓝本同名）。</summary>
        [Category("Behavior")]
        [Description("面板开始滑入前触发，可取消。")]
        public event CancelEventHandler Opening;

        /// <summary>面板开始滑出前触发；仅当面板已完全打开时派发，置 <c>Cancel</c> 可保持打开（蓝本同名）。</summary>
        [Category("Behavior")]
        [Description("面板开始滑出前触发，可取消。")]
        public event CancelEventHandler Closing;

        /// <summary>面板完全打开后触发。</summary>
        [Category("Behavior")]
        [Description("面板完全打开后触发。")]
        public event EventHandler Opened;

        /// <summary>面板完全收起后触发。</summary>
        [Category("Behavior")]
        [Description("面板完全收起后触发。")]
        public event EventHandler Closed;

        /// <summary>滑入到所在布局区域之上（蓝本同名；未挂进任何容器时不做任何事）。</summary>
        public void Open()
        {
            // 蓝本要求 Parent != null；WPF 对应“已挂进某个容器”
            if (Parent == null || (_opening && (_isOpen || _animating)))
            {
                return;
            }

            CancelEventArgs cancel = new CancelEventArgs();
            CancelEventHandler handler = Opening;
            if (handler != null)
            {
                handler(this, cancel);
            }

            if (cancel.Cancel)
            {
                return;
            }

            _opening = true;
            SetCurrentValue(VisibilityProperty, Visibility.Visible);
            EnsureWindowHook();

            if (!_animating)
            {
                // 蓝本非续播路径先 ApplyBounds(0f)：从头开始，且遮罩重新计一层（不存在快照二次压暗问题）
                BeginAnimation(ProgressProperty, null);
                SetValue(ProgressProperty, 0.0);
            }

            Start((double)GetValue(ProgressProperty));
        }

        /// <summary>滑出收起（蓝本同名；滑入途中调用则原地反向，滑出途中调用不做任何事）。</summary>
        public void Close()
        {
            if (!_isOpen && (!_animating || !_opening))
            {
                return;
            }

            if (_isOpen)
            {
                CancelEventArgs cancel = new CancelEventArgs();
                CancelEventHandler handler = Closing;
                if (handler != null)
                {
                    handler(this, cancel);
                }

                if (cancel.Cancel)
                {
                    return;
                }
            }

            _opening = false;
            Start((double)GetValue(ProgressProperty));
        }

        /// <summary>开关联动：开着就关，关着就开（蓝本同名）。</summary>
        public void Toggle()
        {
            if (_isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        /// <summary>挂到宿主窗口之上并滑入：等价蓝本「铺满 Parent 容器」的零摆放用法，遮罩与滑层由 <c>WindowOverlayHost</c> 承载。</summary>
        /// <param name="owner">要覆盖的宿主窗口。</param>
        public void ShowIn(Window owner)
        {
            if (owner == null || _overlayHost != null)
            {
                return;
            }

            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
            _overlayHost = new WindowOverlayHost(owner);
            _overlayHost.Attach(this);
            Open();
        }

        /// <summary>模板套上后接遮罩 / 滑层部件并同步一次几何。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_scrim != null)
            {
                _scrim.MouseLeftButtonUp -= OnScrimMouseLeftButtonUp;
            }

            _scrim = GetTemplateChild("PART_Scrim") as Border;
            _panel = GetTemplateChild("PART_Panel") as Border;

            if (_scrim != null)
            {
                _scrim.MouseLeftButtonUp += OnScrimMouseLeftButtonUp;
            }

            if (_panel != null)
            {
                _panel.RenderTransform = _slide;
            }

            UpdateOverlay();
        }

        /// <summary>启动一段滑动；时长为 0 时按蓝本语义直接落到目标态并收尾。</summary>
        private void Start(double from)
        {
            int total = Duration;
            if (total <= 0)
            {
                _animating = false;
                _epoch++;
                BeginAnimation(ProgressProperty, null);
                SetValue(ProgressProperty, _opening ? 1.0 : 0.0);
                Finish();
                return;
            }

            double target = _opening ? 1.0 : 0.0;
            double forward = _opening ? from : 1.0 - from;
            forward = Math.Max(0.0, Math.Min(1.0, forward));

            // 蓝本 Spent()：已走进度按三次缓出反函数折算，剩余时长 = 总时长 × (1 - q)^(1/3)
            double remaining = total * Math.Pow(1.0 - forward, 1.0 / 3.0);

            _animating = true;
            _epoch++;
            int epoch = _epoch;

            DoubleAnimation anim = new DoubleAnimation(from, target, TimeSpan.FromMilliseconds(Math.Max(1.0, remaining)));
            anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            anim.Completed += delegate
            {
                // 中途被反向滑动顶掉的旧动画（HandoffState 为 Snapshot）在这里被 epoch 挡掉
                if (epoch != _epoch)
                {
                    return;
                }

                BeginAnimation(ProgressProperty, null);
                SetValue(ProgressProperty, target);
                _animating = false;
                Finish();
            };
            BeginAnimation(ProgressProperty, anim, HandoffBehavior.SnapshotAndReplace);
        }

        /// <summary>滑动结束后的落位：收起态藏整层并拆掉窗口挂点，然后派发 Opened / Closed。</summary>
        private void Finish()
        {
            _isOpen = _opening;
            if (!_isOpen)
            {
                SetCurrentValue(VisibilityProperty, Visibility.Collapsed);
                DetachWindowHook();
                if (_overlayHost != null)
                {
                    WindowOverlayHost dying = _overlayHost;
                    _overlayHost = null;
                    dying.Detach();
                }
            }

            if (_isOpen)
            {
                EventHandler opened = Opened;
                if (opened != null)
                {
                    opened(this, EventArgs.Empty);
                }
            }
            else
            {
                EventHandler closed = Closed;
                if (closed != null)
                {
                    closed(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>按当前进度摆滑层位移与遮罩浓度（蓝本 <c>ApplyBounds</c> + <c>ScrimAlpha</c> 的组合）。</summary>
        private void UpdateOverlay()
        {
            if (_panel == null)
            {
                return;
            }

            double progress = (double)GetValue(ProgressProperty);
            progress = Math.Max(0.0, Math.Min(1.0, progress));
            double thickness = Math.Max(MinPanelWidth, PanelWidth);

            switch (Placement)
            {
                case FluentDrawerPlacement.Right:
                    _panel.Width = thickness;
                    _panel.ClearValue(HeightProperty);
                    _slide.X = thickness * (1.0 - progress);
                    _slide.Y = 0;
                    break;

                case FluentDrawerPlacement.Top:
                    _panel.ClearValue(WidthProperty);
                    _panel.Height = thickness;
                    _slide.X = 0;
                    _slide.Y = -thickness * (1.0 - progress);
                    break;

                case FluentDrawerPlacement.Bottom:
                    _panel.ClearValue(WidthProperty);
                    _panel.Height = thickness;
                    _slide.X = 0;
                    _slide.Y = thickness * (1.0 - progress);
                    break;

                default:
                    _panel.Width = thickness;
                    _panel.ClearValue(HeightProperty);
                    _slide.X = -thickness * (1.0 - progress);
                    _slide.Y = 0;
                    break;
            }

            if (_scrim != null)
            {
                double strength = ScrimOpacity / DefaultScrimOpacity;
                _scrim.Opacity = progress * Math.Max(0.0, Math.Min(1.0, strength));
            }
        }

        /// <summary>遮罩点按：只在完全展开且允许时关闭（蓝本 <c>OnScrimClicked</c>）。</summary>
        private void OnScrimMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (CloseOnScrimClick && _isOpen)
            {
                Close();
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            // 模板画刷全走 DynamicResource，这里只需保证与主题相关的派生态同步
            UpdateOverlay();
        }

        /// <summary>挂到所在窗口的 PreviewKeyDown，等价蓝本在父级链上拦截 Esc。</summary>
        private void EnsureWindowHook()
        {
            Window window = Window.GetWindow(this);
            if (ReferenceEquals(window, _windowHook))
            {
                return;
            }

            DetachWindowHook();
            _windowHook = window;
            if (_windowHook != null)
            {
                _windowHook.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnWindowPreviewKeyDown), true);
            }
        }

        private void DetachWindowHook()
        {
            if (_windowHook != null)
            {
                _windowHook.RemoveHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnWindowPreviewKeyDown));
                _windowHook = null;
            }
        }

        private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (CloseOnEscape && _isOpen && e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        }

        private static void OnPlacementPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentDrawer)d).UpdateOverlay();
        }

        private static void OnPanelWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentDrawer)d).UpdateOverlay();
        }

        private static void OnScrimOpacityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentDrawer)d).UpdateOverlay();
        }

        private static void OnProgressPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentDrawer)d).UpdateOverlay();
        }

        private static object CoercePanelWidth(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return Math.Max(MinPanelWidth, value);
        }

        private static object CoerceDuration(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(0, value);
        }

        private static object CoerceScrimOpacity(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return Math.Max(0.0, Math.Min(1.0, value));
        }
    }
}
