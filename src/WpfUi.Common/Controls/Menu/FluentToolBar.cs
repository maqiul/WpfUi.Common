using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 工具条：横向（或纵向）平铺一组按钮、开关按钮、拆分按钮、分隔线、文字标签，
    /// 宽度不够时把放不下的条目折进右端的「…」溢出菜单。
    /// 对应 WinformUi 的 <c>FluentToolStrip</c>（继承原生 <c>ToolStrip</c> 的那个蓝本类）。
    /// <para>
    /// 蓝本 → WPF 的映射：
    /// <list type="bullet">
    /// <item><description><c>ToolStrip</c> → 本类（<see cref="ItemsControl"/>）。WPF 里没有 ToolStrip / StatusStrip，
    /// 条状容器一律走 ItemsControl + 自绘排版面板，与本库 <see cref="FluentStatusStrip"/> 的处理一致。</description></item>
    /// <item><description><c>ToolStripButton</c> → <see cref="FluentToolBarButton"/>（继承 <see cref="FluentButton"/>）；
    /// <c>ToolStripButton.CheckOnClick</c> → <see cref="FluentToolBarToggleButton"/>（继承 <see cref="FluentToggleButton"/>，
    /// 保持按下态）；<c>ToolStripSplitButton</c> → <see cref="FluentToolBarSplitButton"/>（继承 <see cref="FluentSplitButton"/>，
    /// 主体执行 + 箭头下拉）；<c>ToolStripSeparator</c> → <see cref="FluentToolBarSeparator"/>；
    /// <c>ToolStripLabel</c> → <see cref="FluentToolBarLabel"/>。</description></item>
    /// <item><description><c>LayoutStyle.Horizontal</c> 与 <c>ToolStrip.CanOverflow</c> / <c>OverflowButton</c>
    /// → <see cref="Orientation"/> + <see cref="IsOverflowEnabled"/> + 模板里的 <c>PART_OverflowButton</c>。
    /// 蓝本的溢出折叠由 WinForms ToolStrip 免费提供，这里必须自己算：测量阶段先量出每个条目的自然尺寸，
    /// 按可用宽度算放得下的条数，再把放不下的容器从条目面板搬进浮层面板，见 <see cref="MeasureOverride"/>。
    /// 原生 <see cref="ToolBar"/> 也是这么搬的，但它靠的是框架内部接口——公开 API 里改动 ItemsHost 面板的
    /// <c>Children</c> 会直接抛异常，因此本控件虽然继承 <see cref="ItemsControl"/>，模板里却<b>不</b>标
    /// <c>IsItemsHost</c>：容器由 <see cref="ContainerFromIndex"/> 这一套自托管逻辑生成与搬移，
    /// <c>ItemContainerGenerator</c> 保持未启动状态。</description></item>
    /// <item><description><c>ImageScalingSize = 16×16</c> → 条目的 <see cref="FluentButton.Icon"/>（图标尺寸由
    /// <see cref="IconElement"/> 自己按字号走），不再逐条设置位图尺寸；</description></item>
    /// <item><description><c>GripStyle.Hidden</c> → 不移植（WPF 工具条没有抓取把手概念）；
    /// <c>AutoSize</c> / <c>Dock = Top</c> → 交给宿主面板（<c>DockPanel</c> / <c>RowDefinition</c>），
    /// 样式里已给 <c>HorizontalAlignment = Stretch</c>；</description></item>
    /// <item><description><c>Padding(6,3,6,3)</c> → 样式的 <c>Padding</c>，数值沿用蓝本；</description></item>
    /// <item><description><c>ToolStripItem.ToolTipText</c> → 直接写 WPF 的 <c>ToolTip</c>，
    /// 总开关保留为 <see cref="ShowItemToolTips"/>；<c>ToolStripItem.Click</c> → <see cref="ItemClick"/>；</description></item>
    /// <item><description><c>Enabled = false</c> 的置灰 → 条目禁用态，由外观令牌矩阵给 <c>TextFillDisabled</c>。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 为什么蓝本用 Renderer、这里用样式：蓝本的 <c>FluentToolStripStripRenderer</c> 要在 GDI+ 里逐像素画
    /// 「条带底色 + 底边 1px 分隔线」，而 <c>FluentToolStripRenderer</c> 负责条目悬停 / 按下的圆角块——
    /// WinForms 的 ToolStrip 没有可视树，能改的只有 OnRender 回调，所以所有外观都只能塞进 ToolStripRenderer。
    /// WPF 有样式、模板与 DynamicResource 令牌：条带底色与分隔线落到模板里的 <c>Border</c>，
    /// 条目的悬停带 / 按下带 / 禁用文字由 <see cref="AppearanceBehavior"/> 按 <c>Appearance</c> 语义
    /// 自动挂上令牌引用（悬停 <c>SubtleFillSecondary</c>、按下 <c>SubtleFillTertiary</c>、禁用 <c>TextFillDisabled</c>，
    /// 与蓝本渲染器取的色完全同源），主题切换时不需要任何订阅或重绘代码。
    /// 因此本类只保留「排版 + 溢出计算 + 容器生成」三件事，外观全部交给 <c>Themes/Controls/FluentToolBar.xaml</c>。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Items")]
    [TemplatePart(Name = "PART_ItemsPanel", Type = typeof(Panel))]
    [TemplatePart(Name = "PART_OverflowButton", Type = typeof(ToggleButton))]
    [TemplatePart(Name = "PART_OverflowPopup", Type = typeof(Popup))]
    [TemplatePart(Name = "PART_OverflowHost", Type = typeof(Panel))]
    [Description("Fluent 工具条，支持横向 / 纵向排布与「…」溢出菜单。")]
    public class FluentToolBar : ItemsControl
    {
        /// <summary>模板里条目面板的名称。刻意<b>不</b>标 <c>IsItemsHost</c>：条目由本控件自己生成与搬移。</summary>
        public const string PartItemsPanel = "PART_ItemsPanel";

        /// <summary>模板里溢出按钮的名称，类型须为 <see cref="ToggleButton"/>。</summary>
        public const string PartOverflowButton = "PART_OverflowButton";

        /// <summary>模板里溢出浮层的名称，类型须为 <see cref="Popup"/>。</summary>
        public const string PartOverflowPopup = "PART_OverflowPopup";

        /// <summary>模板里承载溢出条目的面板名称，位于 <see cref="PartOverflowPopup"/> 内部。</summary>
        public const string PartOverflowHost = "PART_OverflowHost";

        /// <summary>条目默认间距（DIP），取 <see cref="FluentMetrics.GapSmall"/> 的同值常量。</summary>
        public const double DefaultGap = 4;

        /// <summary>溢出按钮沿主轴占用的尺寸（DIP），预留空间时按此值扣除。</summary>
        public const double OverflowButtonSize = 28;

        private static readonly Size UnboundedConstraint = new Size(double.PositiveInfinity, double.PositiveInfinity);

        private Panel _itemsPanel;
        private Panel _overflowHost;
        private ToggleButton _overflowButton;
        private readonly Dictionary<UIElement, Size> _naturalSizes = new Dictionary<UIElement, Size>();
        private readonly List<UIElement> _containers = new List<UIElement>();
        private readonly List<object> _containerItems = new List<object>();
        private bool _applyingOverflow;

        // 工具条是条带容器，不是按钮：给 DefaultStyleKey 挂上自身类型以取到本库的隐式样式；
        // Tab 焦点交给条目自己，条带本身不占 Tab 位。
        static FluentToolBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToolBar), new FrameworkPropertyMetadata(typeof(FluentToolBar)));
        }

        /// <summary>创建工具条。</summary>
        public FluentToolBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnChildClick));
        }

        /// <summary>排版方向：水平（默认）或垂直，对应蓝本的 <c>LayoutStyle</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(Orientation.Horizontal)]
        [Description("条目排布方向，水平或垂直。")]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(Orientation),
            typeof(FluentToolBar),
            new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure, OnOrientationChanged));

        /// <summary>排版方向，见 <see cref="OrientationProperty"/>。</summary>
        public Orientation Orientation
        {
            get { return (Orientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>条目之间的间距（DIP），负值与非有限值按 0 处理，上限 <see cref="MaxGap"/>；下发给 <see cref="FluentToolBarPanel"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultGap)]
        [Description("条目之间的间距。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentToolBar),
            new FrameworkPropertyMetadata(DefaultGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceGap));

        /// <summary>缝隙上限（DIP）：只为挡住 <see cref="double.MaxValue"/> 这类一加就溢出的灌入值。</summary>
        public const double MaxGap = 4096;

        /// <summary>缝隙的强制回调：负值与 NaN 收 0，无穷与超界值压到 <see cref="MaxGap"/>。</summary>
        internal static object CoerceGap(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!(value > 0))
            {
                return 0.0;
            }

            return Math.Min(value, MaxGap);
        }

        /// <summary>条目间距，见 <see cref="GapProperty"/>。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>是否允许溢出，对应蓝本的 <c>CanOverflow</c>；关掉后条目一律排在条上（可能被裁切）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("宽度不足时是否把多余条目折进「…」溢出菜单。")]
        public static readonly DependencyProperty IsOverflowEnabledProperty = DependencyProperty.Register(
            "IsOverflowEnabled",
            typeof(bool),
            typeof(FluentToolBar),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>溢出开关，见 <see cref="IsOverflowEnabledProperty"/>。</summary>
        public bool IsOverflowEnabled
        {
            get { return (bool)GetValue(IsOverflowEnabledProperty); }
            set { SetValue(IsOverflowEnabledProperty, value); }
        }

        /// <summary>是否显示条目的悬停提示，对应蓝本的 <c>ShowItemToolTips</c>；提示文字直接写条目的 <c>ToolTip</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示条目的悬停提示。")]
        public static readonly DependencyProperty ShowItemToolTipsProperty = DependencyProperty.Register(
            "ShowItemToolTips",
            typeof(bool),
            typeof(FluentToolBar),
            new PropertyMetadata(true, OnShowItemToolTipsChanged));

        /// <summary>条目悬停提示开关，见 <see cref="ShowItemToolTipsProperty"/>。</summary>
        public bool ShowItemToolTips
        {
            get { return (bool)GetValue(ShowItemToolTipsProperty); }
            set { SetValue(ShowItemToolTipsProperty, value); }
        }

        /// <summary>溢出菜单是否展开。模板里的「…」按钮与浮层双向绑定到本属性，代码也可主动开合。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("溢出菜单是否展开。")]
        public static readonly DependencyProperty IsOverflowOpenProperty = DependencyProperty.Register(
            "IsOverflowOpen",
            typeof(bool),
            typeof(FluentToolBar),
            new PropertyMetadata(false));

        /// <summary>溢出菜单展开状态，见 <see cref="IsOverflowOpenProperty"/>。</summary>
        public bool IsOverflowOpen
        {
            get { return (bool)GetValue(IsOverflowOpenProperty); }
            set { SetValue(IsOverflowOpenProperty, value); }
        }

        private static readonly DependencyPropertyKey HasOverflowItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            "HasOverflowItems",
            typeof(bool),
            typeof(FluentToolBar),
            new PropertyMetadata(false));

        /// <summary>「是否有溢出条目」的属性标识（只读，由排版计算写入）。</summary>
        public static readonly DependencyProperty HasOverflowItemsProperty = HasOverflowItemsPropertyKey.DependencyProperty;

        /// <summary>当前是否有条目被折进溢出菜单，模板据此决定「…」按钮显隐。</summary>
        public bool HasOverflowItems
        {
            get { return (bool)GetValue(HasOverflowItemsProperty); }
        }

        private static readonly DependencyPropertyKey HiddenItemCountPropertyKey = DependencyProperty.RegisterReadOnly(
            "HiddenItemCount",
            typeof(int),
            typeof(FluentToolBar),
            new PropertyMetadata(0));

        /// <summary>被折进溢出菜单的条目数量，见 <see cref="HiddenItemCount"/>。</summary>
        public static readonly DependencyProperty HiddenItemCountProperty = HiddenItemCountPropertyKey.DependencyProperty;

        /// <summary>当前被隐藏的条目数量。</summary>
        public int HiddenItemCount
        {
            get { return (int)GetValue(HiddenItemCountProperty); }
        }

        private static readonly DependencyPropertyKey IsOverflowedPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "IsOverflowed",
            typeof(bool),
            typeof(FluentToolBar),
            new PropertyMetadata(false));

        /// <summary>标记某个容器当前被折进了溢出菜单，样式据此把条目拉满宽度并改回横向分隔线。</summary>
        public static readonly DependencyProperty IsOverflowedProperty = IsOverflowedPropertyKey.DependencyProperty;

        /// <summary>读取容器是否处于溢出菜单中。</summary>
        /// <param name="element">要查询的元素（通常是条目容器）。</param>
        /// <returns>处于溢出菜单中返回 true。</returns>
        public static bool GetIsOverflowed(DependencyObject element)
        {
            if (element == null)
            {
                return false;
            }

            return (bool)element.GetValue(IsOverflowedProperty);
        }

        /// <summary>
        /// 分隔线应有的方向（沿 <see cref="Orientation"/> 反推的「垂直于条带」方向），由工具条下发并沿可视树继承，
        /// <see cref="FluentToolBarSeparator"/> 的样式直接绑它。做成继承型附加属性是为了让折进浮层的条目也拿得到，
        /// 同时把「用户显式写 Orientation」的优先级留给样式之外的本地值。
        /// </summary>
        [Category("Fluent UI")]
        [Description("工具条下发给分隔线的方向，一般由工具条自动维护。")]
        public static readonly DependencyProperty SeparatorOrientationProperty = DependencyProperty.RegisterAttached(
            "SeparatorOrientation",
            typeof(Orientation),
            typeof(FluentToolBar),
            new FrameworkPropertyMetadata(Orientation.Vertical, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>读取元素继承到的分隔线方向。</summary>
        /// <param name="element">目标元素。</param>
        /// <returns>分隔线方向。</returns>
        public static Orientation GetSeparatorOrientation(DependencyObject element)
        {
            return (Orientation)element.GetValue(SeparatorOrientationProperty);
        }

        /// <summary>写入分隔线方向（工具条自己维护，业务代码一般无需调用）。</summary>
        /// <param name="element">目标元素。</param>
        /// <param name="value">分隔线方向。</param>
        public static void SetSeparatorOrientation(DependencyObject element, Orientation value)
        {
            element.SetValue(SeparatorOrientationProperty, value);
        }

        /// <summary>条目被点击时触发，<see cref="RoutedEventArgs.Source"/> 是被点击的条目容器
        /// （对应蓝本给每个 <c>ToolStripButton.Click</c> 挂处理器）。</summary>
        public static readonly RoutedEvent ItemClickEvent = EventManager.RegisterRoutedEvent(
            "ItemClick",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(FluentToolBar));

        /// <summary><see cref="ItemClickEvent"/> 的 CLR 包装。</summary>
        [Category("Fluent UI")]
        [Description("工具条条目被点击时触发。")]
        public event RoutedEventHandler ItemClick
        {
            add { AddHandler(ItemClickEvent, value); }
            remove { RemoveHandler(ItemClickEvent, value); }
        }

        /// <summary>水平方向排版时为 true，供条目类与样式逻辑复用。</summary>
        protected bool IsHorizontal
        {
            get { return Orientation == Orientation.Horizontal; }
        }

        /// <summary>模板就位：抓条目面板、溢出按钮与溢出承载面板，把容器重新落进面板，随后重算一次溢出。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _itemsPanel = GetTemplateChild(PartItemsPanel) as Panel;
            _overflowHost = GetTemplateChild(PartOverflowHost) as Panel;
            _overflowButton = GetTemplateChild(PartOverflowButton) as ToggleButton;
            _naturalSizes.Clear();
            SyncContainers();
            NormalizeHosting();
            InvalidateMeasure();
        }

        /// <summary>
        /// 先以无限约束走一遍模板测量（把容器全部量出自然尺寸），据此算出放得下的条目数，
        /// 把放不下的容器搬进溢出面板，最后按真实可用尺寸再测一次。
        /// </summary>
        /// <param name="availableSize">父级给出的可用尺寸。</param>
        /// <returns>工具条自身需要的尺寸（可见条目的自然尺寸）。</returns>
        protected override Size MeasureOverride(Size availableSize)
        {
            SyncContainers();
            Size natural = base.MeasureOverride(UnboundedConstraint);
            if (UpdateOverflow(availableSize))
            {
                natural = base.MeasureOverride(availableSize);
            }

            return natural;
        }

        /// <summary>条目变化后重建容器并复位到条目面板，让索引记账与可视树重新对齐，再重算溢出。</summary>
        /// <param name="e">集合变化参数。</param>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            SyncContainers();
            NormalizeHosting();
            InvalidateMeasure();
        }

        /// <summary>第 <paramref name="index"/> 个条目当前的容器；下标越界返回 null。</summary>
        /// <param name="index">条目下标。</param>
        /// <returns>条目容器（多数情况下就是条目自己）。</returns>
        public DependencyObject ContainerFromIndex(int index)
        {
            if (index < 0 || index >= _containers.Count)
            {
                return null;
            }

            return _containers[index];
        }

        /// <summary>容器对应的条目下标；容器不属于本工具条返回 -1。</summary>
        /// <param name="container">条目容器。</param>
        /// <returns>条目下标。</returns>
        public int IndexFromContainer(DependencyObject container)
        {
            for (int i = 0; i < _containers.Count; i++)
            {
                if (ReferenceEquals(_containers[i], container))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>容器承载的条目数据；容器不属于本工具条返回 null。</summary>
        /// <param name="container">条目容器。</param>
        /// <returns>条目数据。</returns>
        public object ItemFromContainer(DependencyObject container)
        {
            int index = IndexFromContainer(container);
            return index < 0 ? null : _containerItems[index];
        }

        /// <summary>
        /// 按 <see cref="ItemsControl.Items"/> 逐条落成容器：可视元素原样当容器用（与蓝本的
        /// <c>ToolStripItem</c> 一致），字符串 / 普通对象包一层 <see cref="FluentToolBarButton"/>。
        /// 幂等：容器与条目没变就不动，避免每轮测量重建缓存。
        /// </summary>
        private void SyncContainers()
        {
            List<UIElement> next = new List<UIElement>(Items.Count);
            List<object> nextItems = new List<object>(Items.Count);
            for (int i = 0; i < Items.Count; i++)
            {
                object item = Items[i];
                UIElement container = IsItemItsOwnContainerOverride(item) ? (UIElement)item : ReuseOrBuild(item);
                if (container == null)
                {
                    continue;
                }

                if (next.Contains(container))
                {
                    continue;
                }

                next.Add(container);
                nextItems.Add(item);
                PrepareContainer(container, item);
            }

            if (SameContainers(next))
            {
                return;
            }

            _containers.Clear();
            _containerItems.Clear();
            for (int i = 0; i < next.Count; i++)
            {
                _containers.Add(next[i]);
                _containerItems.Add(nextItems[i]);
            }

            DetachOrphans();
            NormalizeHosting();
            _naturalSizes.Clear();
        }

        /// <summary>
        /// 数据条目（字符串 / 普通对象）复用上一轮已包好的容器：每轮测量新建会让面板反复清空，
        /// 条目既拿不到事件也保不住状态。找不到同一条目才新建。
        /// </summary>
        private UIElement ReuseOrBuild(object item)
        {
            for (int i = 0; i < _containerItems.Count; i++)
            {
                if (Equals(_containerItems[i], item) && _containers[i] != null)
                {
                    return _containers[i];
                }
            }

            return CreateContainer(item);
        }

        /// <summary>容器序列是否与上一轮完全一致（同序同对象）。</summary>
        private bool SameContainers(List<UIElement> next)
        {
            if (next.Count != _containers.Count)
            {
                return false;
            }

            for (int i = 0; i < next.Count; i++)
            {
                if (!ReferenceEquals(next[i], _containers[i]))
                {
                    return false;
                }

                if (!Equals(Items[i], _containerItems[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 为不属于可视元素的条目生成容器。默认给出 <see cref="FluentToolBarButton"/>；
        /// 需要自定义条目样式（例如带下拉菜单的条目）时覆写本方法。
        /// </summary>
        /// <returns>新的条目容器。</returns>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentToolBarButton();
        }

        /// <summary>已经是可视元素（各类条目、原生按钮等）的条目原样使用，不再包一层。</summary>
        /// <param name="item">待判定的条目。</param>
        /// <returns>条目可直接作为容器返回 true。</returns>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is UIElement;
        }

        /// <summary>走 <see cref="GetContainerForItemOverride"/> 造容器并把条目塞进 <c>Content</c>。</summary>
        private UIElement CreateContainer(object item)
        {
            DependencyObject created = GetContainerForItemOverride();
            UIElement container = created as UIElement;
            if (container == null)
            {
                return null;
            }

            ContentControl contentHost = created as ContentControl;
            if (contentHost != null)
            {
                contentHost.SetCurrentValue(ContentControl.ContentProperty, item);
            }

            return container;
        }

        /// <summary>容器就位后补提示开关并清掉自然尺寸缓存。</summary>
        private void PrepareContainer(UIElement container, object item)
        {
            Control control = container as Control;
            if (control != null)
            {
                ToolTipService.SetIsEnabled(control, ShowItemToolTips);
            }

            _naturalSizes.Remove(container);
        }

        /// <summary>
        /// 把条目从工具条自身的逻辑子树里摘出来，它才能落进面板。
        /// <see cref="ItemsControl"/> 会把 <c>Items</c> 里的可视元素挂成自己的逻辑子，
        /// 而 <c>Panel.Children.Add</c> 要求改判逻辑父，不先解除就直接抛「已经是另一个元素的逻辑子元素」。
        /// 正常的 ItemsControl 靠条目宿主面板代管这层关系，本控件自托管，就得自己动手。
        /// </summary>
        private void Adopt(UIElement element)
        {
            if (element == null)
            {
                return;
            }

            if (ReferenceEquals(LogicalTreeHelper.GetParent(element), this))
            {
                RemoveLogicalChild(element);
            }
        }

        /// <summary>把不再对应任何条目的容器从两个面板里都摘掉，避免删条目后浮层残留。</summary>
        private void DetachOrphans()
        {
            DetachFrom(_itemsPanel);
            DetachFrom(_overflowHost);
        }

        /// <summary>从指定面板里摘掉不属于当前容器序列的孩子。</summary>
        private void DetachFrom(Panel panel)
        {
            if (panel == null)
            {
                return;
            }

            for (int i = panel.Children.Count - 1; i >= 0; i--)
            {
                UIElement child = panel.Children[i] as UIElement;
                if (child != null && !_containers.Contains(child))
                {
                    panel.Children.RemoveAt(i);
                }
            }
        }

        /// <summary>展开溢出菜单。</summary>
        public void OpenOverflow()
        {
            if (HasOverflowItems)
            {
                SetCurrentValue(IsOverflowOpenProperty, true);
            }
        }

        /// <summary>收起溢出菜单。</summary>
        public void CloseOverflow()
        {
            SetCurrentValue(IsOverflowOpenProperty, false);
        }

        /// <summary>
        /// 条目内容变了但尺寸没触发重排时（例如替换了图标或改了文字）调用，
        /// 清掉自然尺寸缓存并重新排版。
        /// </summary>
        public void RefreshOverflow()
        {
            _naturalSizes.Clear();
            InvalidateMeasure();
        }

        private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentToolBar bar = (FluentToolBar)d;
            bar.SyncSeparatorOrientation();
            bar._naturalSizes.Clear();
            bar.InvalidateMeasure();
        }

        /// <summary>把「垂直于条带」的分隔线方向下发给子树（横条用竖线、竖条用横线）。</summary>
        private void SyncSeparatorOrientation()
        {
            SetSeparatorOrientation(this, IsHorizontal ? Orientation.Vertical : Orientation.Horizontal);
        }

        private static void OnShowItemToolTipsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentToolBar bar = (FluentToolBar)d;
            for (int i = 0; i < bar._containers.Count; i++)
            {
                Control container = bar._containers[i] as Control;
                if (container != null)
                {
                    ToolTipService.SetIsEnabled(container, bar.ShowItemToolTips);
                }
            }
        }

        private void OnChildClick(object sender, RoutedEventArgs e)
        {
            DependencyObject source = e.OriginalSource as DependencyObject;
            UIElement container = FindContainerOf(source);
            if (container == null)
            {
                return;
            }

            RoutedEventArgs args = new RoutedEventArgs(ItemClickEvent, container);
            RaiseEvent(args);
        }

        /// <summary>从事件源往上找，直到落在本工具条的某个条目容器上。</summary>
        private UIElement FindContainerOf(DependencyObject source)
        {
            List<UIElement> containers = CollectContainers();
            if (containers == null || source == null)
            {
                return null;
            }

            DependencyObject current = source;
            while (current != null && !ReferenceEquals(current, this))
            {
                for (int i = 0; i < containers.Count; i++)
                {
                    if (ReferenceEquals(current, containers[i]))
                    {
                        return containers[i];
                    }
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        /// <summary>按条目顺序给出当前容器序列；还没有容器时返回 null（本轮不裁）。</summary>
        private List<UIElement> CollectContainers()
        {
            if (_containers.Count == 0)
            {
                return null;
            }

            return new List<UIElement>(_containers);
        }

        /// <summary>算出该放多少条目在条上，并执行容器搬移；有搬移动作时返回 true（需要重测）。</summary>
        private bool UpdateOverflow(Size availableSize)
        {
            if (_applyingOverflow || _itemsPanel == null)
            {
                return false;
            }

            List<UIElement> containers = CollectContainers();
            if (containers == null || containers.Count == 0)
            {
                return false;
            }

            bool horizontal = IsHorizontal;
            double constraint = horizontal ? availableSize.Width : availableSize.Height;
            bool bounded = !double.IsNaN(constraint) && !double.IsPositiveInfinity(constraint);

            // 模板没给溢出承载面板（被换过模板）时不折叠，否则条目会被搬进空气里直接消失
            if (!IsOverflowEnabled || !bounded || _overflowHost == null)
            {
                return ApplyOverflow(containers, containers.Count);
            }

            double gap = Gap < 0 ? 0 : Gap;
            double budget = constraint - ChromeExtent(horizontal);
            List<double> extents = new List<double>(containers.Count);
            double total = 0;
            for (int i = 0; i < containers.Count; i++)
            {
                double extent = NaturalExtent(containers[i], horizontal);
                extents.Add(extent);
                total += extent;
                if (i > 0)
                {
                    total += gap;
                }
            }

            int visibleCount = containers.Count;
            if (total > budget)
            {
                double usable = budget - OverflowExtent() - gap;
                double used = 0;
                visibleCount = 0;
                for (int i = 0; i < extents.Count; i++)
                {
                    double next = extents[i] + (i > 0 ? gap : 0);
                    if (used + next > usable && visibleCount > 0)
                    {
                        break;
                    }

                    used += next;
                    visibleCount++;
                }
            }

            return ApplyOverflow(containers, visibleCount);
        }

        /// <summary>把容器按可见数切成「在条上」与「进浮层」两段，并刷新只读的溢出状态。</summary>
        private bool ApplyOverflow(List<UIElement> containers, int visibleCount)
        {
            bool changed = false;
            int hidden = 0;
            _applyingOverflow = true;
            try
            {
                for (int i = 0; i < containers.Count; i++)
                {
                    UIElement element = containers[i];
                    bool overflowed = i >= visibleCount;
                    if (overflowed)
                    {
                        hidden++;
                    }

                    if (GetIsOverflowed(element) != overflowed)
                    {
                        element.SetValue(IsOverflowedPropertyKey, overflowed);
                    }

                    bool inMain = _itemsPanel != null && _itemsPanel.Children.Contains(element);
                    bool inOverflow = _overflowHost != null && _overflowHost.Children.Contains(element);
                    if (overflowed && inMain)
                    {
                        _itemsPanel.Children.Remove(element);
                        if (_overflowHost != null)
                        {
                            Adopt(element);
                            _overflowHost.Children.Add(element);
                        }

                        changed = true;
                    }
                    else if (!overflowed && inOverflow)
                    {
                        _overflowHost.Children.Remove(element);
                        if (_itemsPanel != null)
                        {
                            Adopt(element);
                            _itemsPanel.Children.Add(element);
                        }

                        changed = true;
                    }
                }
            }
            finally
            {
                _applyingOverflow = false;
            }

            bool any = hidden > 0;
            if (HasOverflowItems != any)
            {
                SetValue(HasOverflowItemsPropertyKey, any);
            }

            if (HiddenItemCount != hidden)
            {
                SetValue(HiddenItemCountPropertyKey, hidden);
            }

            if (!any && IsOverflowOpen)
            {
                SetCurrentValue(IsOverflowOpenProperty, false);
            }

            return changed;
        }

        /// <summary>复位：条目变化后把所有容器按条目顺序收回条目面板，让生成器的记账重新对齐可视树。</summary>
        private void NormalizeHosting()
        {
            if (_applyingOverflow || _itemsPanel == null)
            {
                return;
            }

            List<UIElement> containers = CollectContainers();
            if (containers == null)
            {
                return;
            }

            _applyingOverflow = true;
            try
            {
                if (_overflowHost != null && _overflowHost.Children.Count > 0)
                {
                    List<UIElement> parked = new List<UIElement>(_overflowHost.Children.Count);
                    for (int i = 0; i < _overflowHost.Children.Count; i++)
                    {
                        parked.Add(_overflowHost.Children[i]);
                    }

                    for (int i = 0; i < parked.Count; i++)
                    {
                        _overflowHost.Children.Remove(parked[i]);
                    }
                }

                for (int i = 0; i < containers.Count; i++)
                {
                    UIElement element = containers[i];
                    int at = _itemsPanel.Children.IndexOf(element);
                    if (at < 0)
                    {
                        Adopt(element);
                        _itemsPanel.Children.Add(element);
                    }
                    else if (at != i)
                    {
                        _itemsPanel.Children.RemoveAt(at);
                        Adopt(element);
                        _itemsPanel.Children.Insert(Math.Min(i, _itemsPanel.Children.Count), element);
                    }
                }

                for (int i = _itemsPanel.Children.Count - 1; i >= 0; i--)
                {
                    UIElement child = _itemsPanel.Children[i] as UIElement;
                    if (child != null && containers.IndexOf(child) < 0)
                    {
                        _itemsPanel.Children.RemoveAt(i);
                    }
                }
            }
            finally
            {
                _applyingOverflow = false;
            }

            _naturalSizes.Clear();
        }

        /// <summary>取条目沿主轴的自然尺寸。在条上的直接量；已折进浮层且菜单开着时用缓存，免得和浮层的排版互相打脏。</summary>
        private double NaturalExtent(UIElement element, bool horizontal)
        {
            bool parked = _overflowHost != null && _overflowHost.Children.Contains(element);
            Size size;
            if (parked && IsOverflowOpen && _naturalSizes.TryGetValue(element, out size))
            {
                return horizontal ? Sane(size.Width) : Sane(size.Height);
            }

            element.Measure(UnboundedConstraint);
            size = new Size(element.DesiredSize.Width, element.DesiredSize.Height);
            _naturalSizes[element] = size;
            return horizontal ? Sane(size.Width) : Sane(size.Height);
        }

        /// <summary>溢出按钮沿主轴要占的尺寸：模板里已就位就用它实测的值，否则退回常量 <see cref="OverflowButtonSize"/>。</summary>
        private double OverflowExtent()
        {
            if (_overflowButton != null && _overflowButton.IsVisible)
            {
                double extent = IsHorizontal
                    ? Math.Max(Sane(_overflowButton.ActualWidth), Sane(_overflowButton.DesiredSize.Width))
                    : Math.Max(Sane(_overflowButton.ActualHeight), Sane(_overflowButton.DesiredSize.Height));
                if (extent > 0)
                {
                    return extent;
                }
            }

            return OverflowButtonSize;
        }

        /// <summary>条带自身沿主轴要吃掉的装饰尺寸：内边距 + 边框（分隔线由边框承担）。</summary>
        private double ChromeExtent(bool horizontal)
        {
            Thickness padding = Padding;
            Thickness border = BorderThickness;
            double chrome = horizontal
                ? padding.Left + padding.Right + border.Left + border.Right
                : padding.Top + padding.Bottom + border.Top + border.Bottom;

            return Sane(chrome);
        }

        private static double Sane(double value)
        {
            if (double.IsNaN(value) || double.IsNegativeInfinity(value) || double.IsPositiveInfinity(value))
            {
                return 0;
            }

            return value < 0 ? 0 : value;
        }
    }

    /// <summary>
    /// 工具条排版面板：沿 <see cref="Orientation"/> 单行摆放条目，条目之间留 <see cref="Gap"/>。
    /// <para>WPF 的 <see cref="StackPanel"/> 已经能做这件事，但溢出搬移需要在测量阶段拿到每个孩子的
    /// 自然尺寸，独立面板便于后续扩展（例如弹簧、分组）。仅因 <see cref="FluentToolBar"/> 的模板需要而公开。</para>
    /// </summary>
    [ToolboxItem(false)]
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class FluentToolBarPanel : Panel
    {
        private static readonly Size UnboundedConstraint = new Size(double.PositiveInfinity, double.PositiveInfinity);

        /// <summary>排布方向，由 <see cref="FluentToolBar.Orientation"/> 下发。</summary>
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(Orientation),
            typeof(FluentToolBarPanel),
            new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>排布方向，见 <see cref="OrientationProperty"/>。</summary>
        public Orientation Orientation
        {
            get { return (Orientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>条目间距（DIP），由 <see cref="FluentToolBar.Gap"/> 下发，负值按 0 处理。</summary>
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentToolBarPanel),
            new FrameworkPropertyMetadata(FluentToolBar.DefaultGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, FluentToolBar.CoerceGap));

        /// <summary>条目间距，见 <see cref="GapProperty"/>。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>每个孩子都按自然尺寸量一遍，主轴累加、交叉轴取最大。</summary>
        /// <param name="availableSize">父级可用尺寸（本面板不拉伸填满）。</param>
        /// <returns>条目排布后的自然尺寸。</returns>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            bool horizontal = Orientation == Orientation.Horizontal;
            double gap = Gap < 0 ? 0 : Gap;
            double main = 0;
            double cross = 0;

            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                child.Measure(UnboundedConstraint);
                double extent = horizontal ? child.DesiredSize.Width : child.DesiredSize.Height;
                double thickness = horizontal ? child.DesiredSize.Height : child.DesiredSize.Width;
                if (double.IsNaN(extent))
                {
                    extent = 0;
                }

                main += extent;
                if (i > 0)
                {
                    main += gap;
                }

                if (!double.IsNaN(thickness) && thickness > cross)
                {
                    cross = thickness;
                }
            }

            Size result = horizontal ? new Size(main, cross) : new Size(cross, main);
            if (double.IsNaN(result.Width))
            {
                result = new Size(0, result.Height);
            }

            if (double.IsNaN(result.Height))
            {
                result = new Size(result.Width, 0);
            }

            return result;
        }

        /// <summary>沿主轴依次摆放；交叉轴给出整块区域，由条目自己的对齐属性决定居中还是拉伸。</summary>
        /// <param name="finalSize">面板最终尺寸。</param>
        /// <returns>原样返回 <paramref name="finalSize"/>。</returns>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            bool horizontal = Orientation == Orientation.Horizontal;
            double gap = Gap < 0 ? 0 : Gap;
            double offset = 0;
            double width = double.IsNaN(finalSize.Width) || double.IsPositiveInfinity(finalSize.Width) ? 0 : Math.Max(0, finalSize.Width);
            double height = double.IsNaN(finalSize.Height) || double.IsPositiveInfinity(finalSize.Height) ? 0 : Math.Max(0, finalSize.Height);

            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                if (horizontal)
                {
                    double childWidth = double.IsNaN(child.DesiredSize.Width) ? 0 : Math.Max(0, child.DesiredSize.Width);
                    child.Arrange(new Rect(offset, 0, childWidth, height));
                    offset += childWidth + gap;
                }
                else
                {
                    double childHeight = double.IsNaN(child.DesiredSize.Height) ? 0 : Math.Max(0, child.DesiredSize.Height);
                    child.Arrange(new Rect(0, offset, width, childHeight));
                    offset += childHeight + gap;
                }
            }

            return finalSize;
        }
    }

    /// <summary>
    /// 工具条按钮：对应蓝本的 <c>ToolStripButton</c>。
    /// <para>直接复用 <see cref="FluentButton"/> 的图标 / 外观 / 命令体系，只把默认外观改成
    /// <see cref="ControlAppearance.Transparent"/>——这正是蓝本渲染器给条目的效果：平时与条带同色，
    /// 悬停浮出一块 <c>SubtleFillSecondary</c> 圆角带，按下转 <c>SubtleFillTertiary</c>，禁用走 <c>TextFillDisabled</c>。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 工具条按钮。")]
    public class FluentToolBarButton : FluentButton
    {
        static FluentToolBarButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToolBarButton), new FrameworkPropertyMetadata(typeof(FluentToolBarButton)));
        }

        /// <summary>创建工具条按钮。</summary>
        public FluentToolBarButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SetCurrentValue(AppearanceProperty, ControlAppearance.Transparent);
        }
    }

    /// <summary>
    /// 工具条开关按钮：对应蓝本的 <c>ToolStripButton.CheckOnClick = true</c>，点击后保持按下态。
    /// <para>复用 <see cref="FluentToggleButton"/>，外观默认 <see cref="ControlAppearance.Secondary"/>：
    /// 本库对 Secondary 的规则是「选中即等同 Primary」，于是未选中是淡底、选中是强调色，
    /// 状态一眼可辨；蓝本靠 GDI+ 自己画按下块，这里交给外观令牌矩阵。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 工具条开关按钮，点击后保持按下状态。")]
    public class FluentToolBarToggleButton : FluentToggleButton
    {
        static FluentToolBarToggleButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToolBarToggleButton), new FrameworkPropertyMetadata(typeof(FluentToolBarToggleButton)));
        }

        /// <summary>创建工具条开关按钮。</summary>
        public FluentToolBarToggleButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }
    }

    /// <summary>
    /// 工具条拆分按钮：对应蓝本的 <c>ToolStripSplitButton</c>——左半执行主命令，右半箭头弹出浮层。
    /// <para>复用 <see cref="FluentSplitButton"/> 的 <c>Flyout / IsFlyoutOpen / FlyoutPlacement</c> 全套浮层机制，
    /// 箭头命中区仍是 <see cref="FluentFlyoutButton.ChevronHitZone"/>（32 DIP），因此样式里的右内边距保持 32 以上，
    /// 免得命中区压到主命令文字上。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 工具条拆分按钮，主体执行命令、箭头展开浮层。")]
    public class FluentToolBarSplitButton : FluentSplitButton
    {
        static FluentToolBarSplitButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToolBarSplitButton), new FrameworkPropertyMetadata(typeof(FluentToolBarSplitButton)));
        }

        /// <summary>创建工具条拆分按钮。</summary>
        public FluentToolBarSplitButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SetCurrentValue(AppearanceProperty, ControlAppearance.Transparent);
        }
    }

    /// <summary>
    /// 工具条分隔线：对应蓝本的 <c>ToolStripSeparator</c>。
    /// <para>方向自动跟随所属 <see cref="FluentToolBar"/>：横条上是竖线、竖条上是横线，
    /// 折进溢出菜单后一律转成横线。这套规则写在样式里（<c>Orientation</c> 由样式 Setter 绑到工具条下发的
    /// <see cref="FluentToolBar.SeparatorOrientationProperty"/>，溢出态由 <c>IsOverflowed</c> 触发器覆盖），
    /// 因此在条目上显式写 <c>Orientation="Horizontal"</c> 仍是本地值优先，不会被工具条改写。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 工具条分隔线，默认随工具条方向自动切换。")]
    public class FluentToolBarSeparator : FluentSeparator
    {
        static FluentToolBarSeparator()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToolBarSeparator), new FrameworkPropertyMetadata(typeof(FluentToolBarSeparator)));
            FocusableProperty.OverrideMetadata(typeof(FluentToolBarSeparator), new FrameworkPropertyMetadata(false));
        }

        /// <summary>创建工具条分隔线。</summary>
        public FluentToolBarSeparator()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }
    }

    /// <summary>
    /// 工具条文字标签：对应蓝本的 <c>ToolStripLabel</c>，用于在条上放一段说明文字。
    /// <para>复用 <see cref="FluentLabel"/>（禁用语义、主次文字色令牌都现成），只是按条带尺寸收紧了外边距并垂直居中。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 工具条文字标签。")]
    public class FluentToolBarLabel : FluentLabel
    {
        /// <summary>创建工具条文字标签。</summary>
        public FluentToolBarLabel()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Margin = new Thickness(6, 0, 6, 0);
            VerticalAlignment = VerticalAlignment.Center;
        }
    }
}
