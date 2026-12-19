using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 无边框浮层宿主：把任意内容以圆角卡片贴在锚点控件下方（放不下自动翻到上方），
    /// 对应 WinformUi 的 <c>FluentPopupForm</c>（ComboBox / AutoSuggestBox / 各 picker 共用的那个浮窗）。
    /// <para>
    /// 与蓝本的映射（蓝本是一个无边框、不占任务栏、TopMost 的 <c>Form</c>，这里换成 WPF 的
    /// <see cref="Popup"/> 承载，控件本体被搬进浮层里渲染，用法与 <see cref="FluentFlyout"/> 一致）：
    /// <list type="bullet">
    /// <item><description><c>FormBorderStyle.None / ShowInTaskbar=false / TopMost</c> → WPF <c>Popup</c> 天然无框、不占任务栏、总是浮在主窗之上。</description></item>
    /// <item><description><c>CS_DROPSHADOW</c>（类样式阴影）→ 主题样式 <c>FluentOverlay.xaml</c> 里浮层外壳的 <c>DropShadowEffect</c>。</description></item>
    /// <item><description><c>ApplyRoundedRegion</c>（圆角区域裁剪）+ <c>SurfaceStrokeDefault</c> 描边 → 外壳 Border 的 <c>OverlayCornerRadius</c> + <c>CardElevationBorderBrush</c>（库内浮层统一用立体描边，观感与各 picker 一致）。</description></item>
    /// <item><description><c>BackColor = AcrylicBackgroundFillDefault</c> → 本库浮层表面统一用不透明的 <c>SolidBackgroundFillQuarternaryBrush</c>（半透明底会透出底下的页面内容，属库内已修的缺陷，见 FluentPickerBase 同款处理）。</description></item>
    /// <item><description><c>OnDeactivate → Close</c> → <c>Popup.StaysOpen=false</c> 的 light-dismiss：点浮层外部或窗口失焦即收起。</description></item>
    /// <item><description><c>OnKeyDown(Escape) → Close</c> → <see cref="OnKeyDown"/> 里同款（焦点在浮层内时生效；<see cref="NoActivate"/> 为 true 时按键留在宿主，由宿主转发，语义与蓝本一致）。</description></item>
    /// <item><description><c>NoActivate</c> + <c>WM_MOUSEACTIVATE/MA_NOACTIVATE</c> → 同名属性：<c>false</c>（默认）打开时把键盘焦点收进浮层（Esc / 方向键直接可用，等价于蓝本激活浮窗）；<c>true</c> 时焦点留在宿主（供边打字边选建议的场景）。</description></item>
    /// <item><description><c>ShowBelow(anchor, popupHeight, popupWidth = 0)</c>（手工定位 + WorkingArea 夹取/上下翻转）→ 同名方法重载；上下翻转交给 <c>Popup</c> 的 <see cref="PlacementMode.Bottom"/> 优先 + 自动回落，尺寸夹取留在本地做（WPF 只换边、不收超出工作区的宽高）。</description></item>
    /// <item><description><c>Width = Max(anchor.Width, 120)</c> 的缺省宽度 → <see cref="MinimumPopupWidth"/> + 同名算法（按锚点 <see cref="FrameworkElement.ActualWidth"/> 计）。</description></item>
    /// </list>
    /// 蓝本没有而新增：<see cref="IsOpen"/> 依赖属性（可双向绑定，替代 Show/Close 的过程式接口）、
    /// <see cref="Placement"/> / <see cref="HorizontalOffset"/> / <see cref="VerticalOffset"/> 定位参数。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 无边框浮层宿主：贴在锚点下方/上方的圆角卡片，点外部或 Esc 自动收起。")]
    public class FluentPopup : ContentControl
    {
        /// <summary>未指定宽度时的最小浮层宽度（DIP），对应蓝本的 <c>Math.Max(anchor.Width, 120)</c>。</summary>
        public const double MinimumPopupWidth = 120;

        private Popup _popup;
        private FrameworkElement _anchor;
        private bool _popupOpen;
        private bool _syncingOpen;

        static FluentPopup()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentPopup), new FrameworkPropertyMetadata(typeof(FluentPopup)));
        }

        /// <summary>创建浮层宿主。</summary>
        public FluentPopup()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>主题切换后刷新（外壳取色走 DynamicResource，这里只兜底重绘）。</summary>
        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>
        /// 是否正在显示。可双向绑定；蓝本用 <c>Show(owner)</c> / <c>Close()</c> 过程式控制，
        /// 这里统一成状态属性，绑定到它即可外部开关。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("浮层是否正在显示。")]
        public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
            "IsOpen",
            typeof(bool),
            typeof(FluentPopup),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenPropertyChanged));

        /// <summary>浮层是否正在显示。</summary>
        public bool IsOpen
        {
            get { return (bool)GetValue(IsOpenProperty); }
            set { SetValue(IsOpenProperty, value); }
        }

        /// <summary>是否在显示本浮层前保持宿主焦点：false（默认）焦点收进浮层，Esc 与方向键直接可用；true 供「边打字边选」的建议列表（蓝本 NoActivate 同款）。</summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("打开时是否把键盘焦点收进浮层；true 表示焦点留在宿主。")]
        public bool NoActivate { get; set; }

        /// <summary>相对锚点的弹出方向，默认在锚点下方；放不下时 Popup 自动翻到上方（对应蓝本的手工翻转）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(PlacementMode.Bottom)]
        public PlacementMode Placement { get; set; }

        /// <summary>横向偏移（DIP）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.0)]
        public double HorizontalOffset { get; set; }

        /// <summary>纵向偏移（DIP），默认留 4，与库内各浮层一致。</summary>
        [Category("Fluent UI")]
        [DefaultValue(4.0)]
        public double VerticalOffset { get; set; }

        /// <summary>浮层显示后触发（对应蓝本 <c>Form.Shown</c> 时机）。</summary>
        [Category("Fluent UI")]
        [Description("浮层显示后触发。")]
        public event EventHandler Opened;

        /// <summary>浮层收起后触发（对应蓝本 <c>Form</c> 的关闭时机）。</summary>
        [Category("Fluent UI")]
        [Description("浮层收起后触发。")]
        public event EventHandler Closed;

        /// <summary>在锚点下方浮出，宽度取锚点宽度（不足 120 补到 120），高度由内容决定。</summary>
        /// <param name="anchor">定位锚点。</param>
        public void ShowBelow(FrameworkElement anchor)
        {
            ShowBelow(anchor, double.NaN, double.NaN);
        }

        /// <summary>在锚点下方浮出并指定高度，宽度取锚点宽度（不足 120 补到 120）。</summary>
        /// <param name="anchor">定位锚点。</param>
        /// <param name="popupHeight">浮层高度（DIP）；NaN 或 &lt;=0 表示按内容自适应。</param>
        public void ShowBelow(FrameworkElement anchor, double popupHeight)
        {
            ShowBelow(anchor, popupHeight, double.NaN);
        }

        /// <summary>
        /// 在锚点下方浮出并指定尺寸，对应蓝本的 <c>ShowBelow(anchor, popupHeight, popupWidth)</c>。
        /// 蓝本的手工「越界翻到上方」交给 Popup 的优先下方 + 自动回落完成；
        /// 尺寸钳制留在本地做（蓝本 <c>PlacePopup</c> 同款）：WPF 只会换边，不会把超出屏幕的宽高收回来，
        /// 而比工作区还高的浮层两头都够不着。多屏取主屏工作区，与本库浮层既有口径一致。
        /// </summary>
        /// <param name="anchor">定位锚点。</param>
        /// <param name="popupHeight">浮层高度（DIP）；NaN 或 &lt;=0 表示按内容自适应。</param>
        /// <param name="popupWidth">浮层宽度（DIP）；NaN 或 &lt;=0 表示取锚点宽度（下限 <see cref="MinimumPopupWidth"/>）。</param>
        public void ShowBelow(FrameworkElement anchor, double popupHeight, double popupWidth)
        {
            if (anchor == null)
            {
                return;
            }

            _anchor = anchor;
            Rect area = SystemParameters.WorkArea;

            if (FluentPainting.IsFinite(popupWidth) && popupWidth > 0)
            {
                Width = Math.Min(popupWidth, area.Width);
            }
            else
            {
                double anchorWidth = FluentPainting.IsFinite(anchor.ActualWidth) ? anchor.ActualWidth : 0;
                Width = Math.Min(Math.Max(anchorWidth, MinimumPopupWidth), area.Width);
            }

            if (FluentPainting.IsFinite(popupHeight) && popupHeight > 0)
            {
                Height = Math.Min(popupHeight, area.Height);
            }
            else
            {
                ClearValue(HeightProperty);
            }

            SetCurrentValue(IsOpenProperty, true);
        }

        /// <summary>收起浮层，对应蓝本的 <c>Close()</c>。</summary>
        public void Close()
        {
            if (!IsOpen && !_popupOpen)
            {
                return;
            }

            SetCurrentValue(IsOpenProperty, false);
        }

        /// <summary>Esc 收起浮层（蓝本 OnKeyDown 同款；焦点需在本浮层内，即 <see cref="NoActivate"/> 为 false）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape && _popupOpen)
            {
                Close();
                e.Handled = true;
            }
        }

        private static void OnIsOpenPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPopup popup = (FluentPopup)d;
            popup.ApplyOpen((bool)e.NewValue);
        }

        private void ApplyOpen(bool open)
        {
            if (_syncingOpen)
            {
                return;
            }

            if (open)
            {
                Popup host = EnsurePopup();
                if (host == null)
                {
                    return;
                }

                host.IsOpen = true;
            }
            else if (_popup != null)
            {
                _popup.IsOpen = false;
            }
        }

        private Popup EnsurePopup()
        {
            FrameworkElement target = _anchor;
            if (target == null)
            {
                target = Parent as FrameworkElement;
            }

            if (target == null || ReferenceEquals(target, this))
            {
                return null;
            }

            if (_popup == null)
            {
                // 内联写在 XAML 里时本控件已有父级，直接塞进 Popup.Child 会抛「已是其它元素的逻辑子元素」
                DetachFromParent();

                _popup = new Popup
                {
                    Child = this,
                    AllowsTransparency = true,
                    StaysOpen = false,
                    // 浮层窗口本身要能吃焦点，否则 Esc 与方向键根本进不来（NoActivate 时反过来留给宿主）
                    Focusable = !NoActivate,
                    PopupAnimation = PopupAnimation.None
                };
                _popup.Opened += OnPopupOpened;
                _popup.Closed += OnPopupClosed;
            }

            _popup.PlacementTarget = target;
            _popup.Placement = Placement;
            _popup.HorizontalOffset = HorizontalOffset;
            _popup.VerticalOffset = VerticalOffset;
            return _popup;
        }

        /// <summary>
        /// 把自身从当前父级摘下来，交给 <see cref="Popup"/> 托管。逻辑父与视觉父都要试：
        /// 只在代码里 new 出来的浮层没有父级，写在 XAML 里的会挂在面板或内容位上。
        /// </summary>
        private void DetachFromParent()
        {
            object logical = Parent;
            Panel panel = logical as Panel;
            if (panel != null)
            {
                panel.Children.Remove(this);
                return;
            }

            ContentControl owner = logical as ContentControl;
            if (owner != null && ReferenceEquals(owner.Content, this))
            {
                owner.Content = null;
                return;
            }

            ItemsControl items = logical as ItemsControl;
            if (items != null && items.Items.Contains(this))
            {
                items.Items.Remove(this);
                return;
            }

            DependencyObject visual = VisualTreeHelper.GetParent(this);
            Panel visualPanel = visual as Panel;
            if (visualPanel != null)
            {
                visualPanel.Children.Remove(this);
                return;
            }

            Decorator decorator = visual as Decorator;
            if (decorator != null && ReferenceEquals(decorator.Child, this))
            {
                decorator.Child = null;
            }
        }

        private void OnPopupOpened(object sender, EventArgs e)
        {
            _popupOpen = true;

            // 蓝本 NoActivate=false 时浮窗会激活夺焦；WPF 里等价做法是把键盘焦点收进浮层
            if (!NoActivate)
            {
                Focusable = true;
                Focus();
            }

            EventHandler handler = Opened;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void OnPopupClosed(object sender, EventArgs e)
        {
            _popupOpen = false;

            if (IsOpen)
            {
                _syncingOpen = true;
                SetValue(IsOpenProperty, false);
                _syncingOpen = false;
            }

            EventHandler handler = Closed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
