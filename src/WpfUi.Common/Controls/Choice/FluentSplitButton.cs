using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 带浮层的按钮基类：主区执行动作、箭头区展开内容，对应 WinformUi 的
    /// <c>FluentSplitButton</c> / <c>FluentDropDownButton</c> 的共同部分。
    /// <para>
    /// 蓝本用 <c>ContextMenuStrip Flyout</c> 承载浮层，WPF 里换成主题字典里的
    /// <see cref="Popup"/>（模板部件 <c>PART_Popup</c>）：
    /// <list type="bullet">
    /// <item><description><c>Flyout</c>（ContextMenuStrip）→ <see cref="Flyout"/>（任意内容）+ <see cref="FlyoutContentTemplate"/>，要菜单语义就把 <see cref="FluentMenu"/> 放进 <see cref="Flyout"/>。</description></item>
    /// <item><description><c>OnMouseDown</c> 里 <c>e.X &gt;= Width - 32</c> 的箭头命中判定 → <see cref="ChevronHitZone"/> 常量 + <see cref="IsInChevronZone"/></description></item>
    /// <item><description>浮层定位 <c>(0, Height)</c> → <c>Placement="Bottom"</c> + <see cref="FlyoutPlacement"/>；点外部自动收起由 <c>StaysOpen=False</c> 负责。</description></item>
    /// <item><description><c>ContextMenuStrip.Opening/Closed</c> → <see cref="FlyoutOpened"/> / <see cref="FlyoutClosed"/>。</description></item>
    /// </list>
    /// </para>
    /// <para>本类不重写 <c>DefaultStyleKey</c>，样式由两个具体子类各自提供。</para>
    /// </summary>
    [ToolboxItem(false)]
    [Description("带浮层的 Fluent 按钮基类，请改用 FluentSplitButton 或 FluentDropDownButton。")]
    [TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
    public abstract class FluentFlyoutButton : FluentButton
    {
        /// <summary>箭头热区宽度（DIP），与 WinformUi 的 <c>Width - 32</c> 判定一致。</summary>
        public const double ChevronHitZone = 32;

        private bool _chevronPressed;

        /// <summary>创建带浮层的按钮。</summary>
        protected FluentFlyoutButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>浮层内容（任意对象，通常是 <see cref="FluentMenu"/>、<see cref="StackPanel"/> 或数据对象）。</summary>
        [Category("Fluent UI")]
        [Description("点击箭头时展开的浮层内容。")]
        public static readonly DependencyProperty FlyoutProperty = DependencyProperty.Register(
            "Flyout",
            typeof(object),
            typeof(FluentFlyoutButton),
            new PropertyMetadata(null, OnFlyoutChanged));

        /// <summary>浮层内容。</summary>
        public object Flyout
        {
            get { return GetValue(FlyoutProperty); }
            set { SetValue(FlyoutProperty, value); }
        }

        /// <summary>浮层内容的数据模板；<see cref="Flyout"/> 放数据对象时用。</summary>
        [Category("Fluent UI")]
        [Description("浮层内容的数据模板。")]
        public static readonly DependencyProperty FlyoutContentTemplateProperty = DependencyProperty.Register(
            "FlyoutContentTemplate",
            typeof(DataTemplate),
            typeof(FluentFlyoutButton),
            new PropertyMetadata(null));

        /// <summary>浮层内容的数据模板。</summary>
        public DataTemplate FlyoutContentTemplate
        {
            get { return GetValue(FlyoutContentTemplateProperty) as DataTemplate; }
            set { SetValue(FlyoutContentTemplateProperty, value); }
        }

        /// <summary>浮层是否展开，可双向绑定；蓝本靠 <c>ContextMenuStrip.Show/Close</c>，这里统一成状态属性。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("浮层是否展开。")]
        public static readonly DependencyProperty IsFlyoutOpenProperty = DependencyProperty.Register(
            "IsFlyoutOpen",
            typeof(bool),
            typeof(FluentFlyoutButton),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsFlyoutOpenChanged));

        /// <summary>浮层是否展开。</summary>
        public bool IsFlyoutOpen
        {
            get { return (bool)GetValue(IsFlyoutOpenProperty); }
            set { SetValue(IsFlyoutOpenProperty, value); }
        }

        /// <summary>浮层相对按钮的摆放方向，默认 <see cref="PlacementMode.Bottom"/>。</summary>
        [Category("Fluent UI")]
        [Description("浮层摆放方向。")]
        public static readonly DependencyProperty FlyoutPlacementProperty = DependencyProperty.Register(
            "FlyoutPlacement",
            typeof(PlacementMode),
            typeof(FluentFlyoutButton),
            new PropertyMetadata(PlacementMode.Bottom));

        /// <summary>浮层摆放方向。</summary>
        public PlacementMode FlyoutPlacement
        {
            get { return (PlacementMode)GetValue(FlyoutPlacementProperty); }
            set { SetValue(FlyoutPlacementProperty, value); }
        }

        /// <summary>浮层最大高度（DIP），超出后内部滚动；默认 <see cref="double.NaN"/> 表示不限制。</summary>
        [Category("Fluent UI")]
        [Description("浮层最大高度，NaN 表示不限制。")]
        public static readonly DependencyProperty MaxFlyoutHeightProperty = DependencyProperty.Register(
            "MaxFlyoutHeight",
            typeof(double),
            typeof(FluentFlyoutButton),
            new PropertyMetadata(double.NaN));

        /// <summary>浮层最大高度。</summary>
        public double MaxFlyoutHeight
        {
            get { return (double)GetValue(MaxFlyoutHeightProperty); }
            set { SetValue(MaxFlyoutHeightProperty, value); }
        }

        /// <summary>浮层是否至少与按钮同宽，对应蓝本菜单常有的「不齐」问题。</summary>
        [Category("Fluent UI")]
        [Description("浮层最小宽度是否跟随按钮宽度。")]
        public static readonly DependencyProperty FlyoutMatchesButtonWidthProperty = DependencyProperty.Register(
            "FlyoutMatchesButtonWidth",
            typeof(bool),
            typeof(FluentFlyoutButton),
            new PropertyMetadata(true));

        /// <summary>浮层最小宽度是否跟随按钮宽度。</summary>
        public bool FlyoutMatchesButtonWidth
        {
            get { return (bool)GetValue(FlyoutMatchesButtonWidthProperty); }
            set { SetValue(FlyoutMatchesButtonWidthProperty, value); }
        }

        /// <summary>浮层展开后触发。</summary>
        [Category("Fluent UI")]
        [Description("浮层展开后触发。")]
        public event EventHandler FlyoutOpened;

        /// <summary>浮层收起后触发。</summary>
        [Category("Fluent UI")]
        [Description("浮层收起后触发。")]
        public event EventHandler FlyoutClosed;

        /// <summary>展开浮层。</summary>
        public void OpenFlyout()
        {
            SetCurrentValue(IsFlyoutOpenProperty, true);
        }

        /// <summary>收起浮层。</summary>
        public void CloseFlyout()
        {
            SetCurrentValue(IsFlyoutOpenProperty, false);
        }

        /// <summary>切换浮层开合。</summary>
        public void ToggleFlyout()
        {
            SetCurrentValue(IsFlyoutOpenProperty, !IsFlyoutOpen);
        }

        /// <summary>
        /// 判定一次点击是否落在右侧箭头热区（蓝本的 <c>e.X &gt;= Width - 32</c>）。
        /// </summary>
        /// <param name="position">相对按钮左上角的坐标。</param>
        /// <returns>落在箭头热区返回 true。</returns>
        protected bool IsInChevronZone(Point position)
        {
            return position.X >= ActualWidth - ChevronHitZone;
        }

        /// <summary>
        /// 按下时的命中判定：记录是否落在箭头热区，并按 <see cref="OpensOnMouseDown"/> 决定是否展开浮层。
        /// <para>浮层已开时不会走到这里——<c>StaysOpen=False</c> 的 Popup 抓走了鼠标，那一下点击被浮层吞掉用于收起。</para>
        /// </summary>
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Point position = e.GetPosition(this);
            _chevronPressed = IsInChevronZone(position);
            if (OpensOnMouseDown(position))
            {
                OpenFlyout();
            }

            base.OnPreviewMouseLeftButtonDown(e);
        }

        /// <summary>按下点是否应当立刻展开浮层；基类不展开，子类按需改写。</summary>
        /// <param name="position">相对按钮左上角的按下坐标。</param>
        /// <returns>立刻展开返回 true。</returns>
        protected virtual bool OpensOnMouseDown(Point position)
        {
            return false;
        }

        /// <summary>箭头区命中状态，供子类的 <c>OnClick</c> 判断是否吞掉主命令。</summary>
        protected bool ChevronPressed
        {
            get { return _chevronPressed; }
        }

        /// <summary>抬起后清掉命中记忆，避免下一次点主区被上一次按在箭头上的记录误吞。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            try
            {
                base.OnMouseLeftButtonUp(e);
            }
            finally
            {
                _chevronPressed = false;
            }
        }

        /// <summary>
        /// 失去捕获（浮层抢走鼠标、在按钮外抬起等）后补一次清零。
        /// 必须异步：ButtonBase 是先 ReleaseCapture 再 OnClick，同帧清掉会让箭头区的抑制判定失效。
        /// </summary>
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { _chevronPressed = false; }));
        }

        /// <summary>浮层内容换掉时，若正展开则重开一次，保证新内容立刻呈现。</summary>
        private static void OnFlyoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentFlyoutButton button = (FluentFlyoutButton)d;
            if (!button.IsFlyoutOpen)
            {
                return;
            }

            button.CloseFlyout();
            button.OpenFlyout();
        }

        private static void OnIsFlyoutOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentFlyoutButton button = (FluentFlyoutButton)d;
            EventHandler handler = (bool)e.NewValue ? button.FlyoutOpened : button.FlyoutClosed;
            if (handler != null)
            {
                handler(button, EventArgs.Empty);
            }
        }

        /// <summary>键盘：Esc 收起浮层，F4 展开 / 收起（蓝本没有键盘语义，这里补齐 WPF 惯例）。</summary>
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape && IsFlyoutOpen)
            {
                CloseFlyout();
                e.Handled = true;
            }
            else if (e.Key == Key.F4)
            {
                ToggleFlyout();
                e.Handled = true;
            }
        }
    }

    /// <summary>
    /// 分段按钮（主命令 + 箭头展开）：对应 WinformUi 的 <c>FluentSplitButton</c>。
    /// <para>
    /// 左侧主区执行 <see cref="System.Windows.Controls.Primitives.ButtonBase.Command"/> / 触发
    /// <see cref="System.Windows.Controls.Primitives.ButtonBase.Click"/>，右侧 32 DIP 箭头区只展开浮层——
    /// 蓝本用 <c>_chevronClicked</c> 标记在 <c>OnClick</c> 里吞掉主命令，这里同样在
    /// <see cref="FluentFlyoutButton.OnPreviewMouseLeftButtonDown"/> 记录命中区、在 <c>OnClick</c> 里决定是否回调基类。
    /// </para>
    /// <para>蓝本构造里的 <c>Padding = 12,6,40,6</c> 与竖分割线（<c>Width-32</c> 处、上下各留 6）
    /// 改由主题样式给出（<c>11,5,40,6</c> + 一根 <c>ControlStrokeDefault</c> 分隔线 + <c>&amp;#xE70D;</c> 箭头字形）。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 分段按钮：左半执行命令，右半箭头展开浮层。")]
    public class FluentSplitButton : FluentFlyoutButton
    {
        static FluentSplitButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentSplitButton), new FrameworkPropertyMetadata(typeof(FluentSplitButton)));
        }

        /// <summary>创建分段按钮。</summary>
        public FluentSplitButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>箭头区按下即展开浮层，且吞掉随后的 Click / Command（与蓝本一致）。</summary>
        protected override bool OpensOnMouseDown(Point position)
        {
            return IsInChevronZone(position);
        }

        /// <summary>箭头区命中时吞掉 Click 与 Command，只保留浮层。</summary>
        protected override void OnClick()
        {
            if (ChevronPressed)
            {
                return;
            }

            base.OnClick();
        }
    }
}
