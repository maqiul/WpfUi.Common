using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentTimelineItem"/> 的节点状态，决定节点圆点的取色。
    /// </summary>
    public enum FluentTimelineState
    {
        /// <summary>中性事件：灰点。</summary>
        Default,
        /// <summary>进行中的一步：强调色点，外圈多一圈光环。</summary>
        Current,
        /// <summary>已完成：绿色点。</summary>
        Done,
        /// <summary>失败 / 被驳回：红色点。</summary>
        Failed
    }

    /// <summary>
    /// 时间线的一条（<see cref="FluentTimeline"/> 的条目容器）：左侧一个状态节点连着竖线，
    /// 右侧依次是时刻、标题、说明，再往下是 <c>Content</c>（放附件、审批人等自定义内容）。
    /// <para>
    /// 竖线画在本条目自己的格子里，从节点下缘一直铺到条目底边，所以相邻条目的线段首尾相接、
    /// 中间不断。条目之间的间距用 <see cref="Control.Padding"/> 的下边给（默认 <c>0,0,0,16</c>）：
    /// 它作用在内容列上而不是整格外层，线段照样穿过这段空隙。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Content")]
    [DefaultProperty("Content")]
    [Description("时间线条目：状态节点 + 时刻 + 标题 + 说明 + 自定义内容。")]
    public class FluentTimelineItem : ContentControl
    {
        /// <summary>节点圆点的默认直径（DIP）。</summary>
        public const double DefaultNodeSize = 14;

        /// <summary>节点圆点的最大直径（DIP）。</summary>
        public const double MaxNodeSize = 64;

        /// <summary>节点列与内容列之间的默认横向间距（DIP）。</summary>
        public const double DefaultColumnGap = 12;

        /// <summary>横向间距的上限（DIP）。</summary>
        public const double MaxColumnGap = 512;

        /// <summary>父级最近一次下发的间距：用来分辨条目上的本地值是宿主手写的还是我们推的（不进公开 API）。</summary>
        internal double PushedGap = double.NaN;

        /// <summary>父级最近一次下发的连接线开关，<c>-1</c> 表示从未下发。</summary>
        internal int PushedConnector = -1;

        static FluentTimelineItem()
        {
            FluentContainerDefaults.Apply(typeof(FluentTimelineItem));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTimelineItem), new FrameworkPropertyMetadata(typeof(FluentTimelineItem)));
        }

        /// <summary>创建一条时间线。</summary>
        public FluentTimelineItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            IsTabStop = false;
        }

        /// <summary>条目的主标题，例如「部门经理审批通过」。</summary>
        [Category("Fluent UI")]
        [Description("条目的主标题。")]
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
            "Header",
            typeof(string),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public string Header
        {
            get { return (string)GetValue(HeaderProperty); }
            set { SetValue(HeaderProperty, value); }
        }

        /// <summary>时刻或阶段短标签，以小字显示在标题上方，例如「2026-12-17 09:30」。</summary>
        [Category("Fluent UI")]
        [Description("时刻或阶段短标签，显示在标题上方。")]
        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            "Label",
            typeof(string),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public string Label
        {
            get { return (string)GetValue(LabelProperty); }
            set { SetValue(LabelProperty, value); }
        }

        /// <summary>说明正文，自动换行。</summary>
        [Category("Fluent UI")]
        [Description("条目的说明正文。")]
        public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
            "Description",
            typeof(string),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public string Description
        {
            get { return (string)GetValue(DescriptionProperty); }
            set { SetValue(DescriptionProperty, value); }
        }

        /// <summary>节点里的图标（<see cref="SymbolIcon"/> 或任意可视元素）；为空时节点只是圆点。</summary>
        [Category("Fluent UI")]
        [Description("节点里的图标，为空时节点只是圆点。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public object Icon
        {
            get { return GetValue(IconProperty); }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>节点状态，决定取色，见 <see cref="FluentTimelineState"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentTimelineState.Default)]
        [Description("节点状态，决定节点取色。")]
        public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
            "State",
            typeof(FluentTimelineState),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(FluentTimelineState.Default, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentTimelineState State
        {
            get { return (FluentTimelineState)GetValue(StateProperty); }
            set { SetValue(StateProperty, value); }
        }

        /// <summary>是否为时间线的最后一条；最后一条不再往下画竖线，由 <see cref="FluentTimeline"/> 维护。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("是否为最后一条（决定竖线是否在下方收尾）。")]
        public static readonly DependencyProperty IsLastProperty = DependencyProperty.Register(
            "IsLast",
            typeof(bool),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public bool IsLast
        {
            get { return (bool)GetValue(IsLastProperty); }
            set { SetValue(IsLastProperty, value); }
        }

        /// <summary>是否画本条目下方的连接线；<see cref="FluentTimeline"/> 会把自己的同名开关下发过来。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否画本条目下方的连接线。")]
        public static readonly DependencyProperty ShowConnectorProperty = DependencyProperty.Register(
            "ShowConnector",
            typeof(bool),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public bool ShowConnector
        {
            get { return (bool)GetValue(ShowConnectorProperty); }
            set { SetValue(ShowConnectorProperty, value); }
        }

        /// <summary>节点列与内容列的横向间距。</summary>
        [Category("Fluent UI")]
        [Description("节点列与内容列的横向间距。")]
        public static readonly DependencyProperty ColumnGapProperty = DependencyProperty.Register(
            "ColumnGap",
            typeof(double),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(DefaultColumnGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceColumnGap));

        public double ColumnGap
        {
            get { return (double)GetValue(ColumnGapProperty); }
            set { SetValue(ColumnGapProperty, value); }
        }

        private static object CoerceColumnGap(DependencyObject d, object baseValue)
        {
            return FluentTimeline.CoerceGapValue(d, baseValue);
        }

        /// <summary>节点圆点直径，钳制在 6 到 <see cref="MaxNodeSize"/>。</summary>
        [Category("Fluent UI")]
        [Description("节点圆点直径。")]
        public static readonly DependencyProperty NodeSizeProperty = DependencyProperty.Register(
            "NodeSize",
            typeof(double),
            typeof(FluentTimelineItem),
            new FrameworkPropertyMetadata(DefaultNodeSize, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNodeSize));

        public double NodeSize
        {
            get { return (double)GetValue(NodeSizeProperty); }
            set { SetValue(NodeSizeProperty, value); }
        }

        private static object CoerceNodeSize(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value))
            {
                return DefaultNodeSize;
            }

            if (value < 6d)
            {
                return 6d;
            }

            return value > MaxNodeSize ? MaxNodeSize : value;
        }
    }

    /// <summary>
    /// 竖向时间线：审批流、操作日志、物流轨迹这类「按时间排列的若干事件」。
    /// <para>
    /// 用法与 <see cref="FluentBreadcrumbBar"/> 同族——可以直接往 <c>Items</c> 里写
    /// <see cref="FluentTimelineItem"/>，也可以塞任意对象：非条目对象会被包成一条，
    /// 对象本身进 <c>Content</c>。取数据字段做标题时配 <see cref="ItemsControl.DisplayMemberPath"/>
    /// 或在 <c>ItemContainerStyle</c> 里绑。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Items")]
    [Description("竖向时间线，逐条事件配状态节点。")]
    public class FluentTimeline : ItemsControl
    {
        static FluentTimeline()
        {
            FluentContainerDefaults.Apply(typeof(FluentTimeline));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTimeline), new FrameworkPropertyMetadata(typeof(FluentTimeline)));
        }

        /// <summary>创建一条时间线。</summary>
        public FluentTimeline()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>所有条目的横向间距默认值，见 <see cref="FluentTimelineItem.ColumnGapProperty"/>。</summary>
        [Category("Fluent UI")]
        [Description("所有条目的节点列与内容列横向间距。")]
        public static readonly DependencyProperty ColumnGapProperty = DependencyProperty.Register(
            "ColumnGap",
            typeof(double),
            typeof(FluentTimeline),
            GapMetadata());

        /// <summary>先给属性变化回调，再单独挂强制回调：FrameworkPropertyMetadata 的五参重载把校验委托排在强制之前，混着写容易接错。</summary>
        private static FrameworkPropertyMetadata GapMetadata()
        {
            FrameworkPropertyMetadata metadata = new FrameworkPropertyMetadata(FluentTimelineItem.DefaultColumnGap, FrameworkPropertyMetadataOptions.AffectsMeasure, OnColumnGapChanged);
            metadata.CoerceValueCallback = CoerceGapValue;
            return metadata;
        }

        public double ColumnGap
        {
            get { return (double)GetValue(ColumnGapProperty); }
            set { SetValue(ColumnGapProperty, value); }
        }

        /// <summary>间距的强制回调：负数与 NaN 收 0，无穷与超界值压到 <see cref="FluentTimelineItem.MaxColumnGap"/>。</summary>
        internal static object CoerceGapValue(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!(value > 0))
            {
                return 0.0;
            }

            return Math.Min(value, FluentTimelineItem.MaxColumnGap);
        }

        private static void OnColumnGapChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentTimeline)d).ApplyItemDefaults();
        }

        /// <summary>是否画贯穿各条目的竖向连接线；关掉后每条只剩自己的节点。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否画竖向连接线。")]
        public static readonly DependencyProperty ShowConnectorProperty = DependencyProperty.Register(
            "ShowConnector",
            typeof(bool),
            typeof(FluentTimeline),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure, OnShowConnectorChanged));

        public bool ShowConnector
        {
            get { return (bool)GetValue(ShowConnectorProperty); }
            set { SetValue(ShowConnectorProperty, value); }
        }

        private static void OnShowConnectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentTimeline)d).ApplyItemDefaults();
        }

        /// <summary>直接放 <see cref="FluentTimelineItem"/> 时原样使用，不再包一层。</summary>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentTimelineItem;
        }

        /// <summary>为任意对象生成 <see cref="FluentTimelineItem"/> 容器。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentTimelineItem();
        }

        /// <summary>容器就位：普通对象塞进 <c>Content</c>，并下发间距、连接线开关与末尾收尾标记。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            FluentTimelineItem container = element as FluentTimelineItem;
            if (container == null)
            {
                return;
            }

            // 直接把条目写进 Items 时容器就是条目本身，再把 Content 指回自己会造出无限嵌套的逻辑树
            if (!ReferenceEquals(container, item))
            {
                container.SetCurrentValue(ContentControl.ContentProperty, item);
            }

            int index = Items.IndexOf(item);
            ApplyDefaults(container, index);
        }

        /// <summary>条目增减后重发收尾标记，否则下方竖线会留在旧的最后一条上。</summary>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            ApplyItemDefaults();
        }

        /// <summary>把横向间距、连接线开关与末尾收尾标记重发给全部已生成的容器。</summary>
        private void ApplyItemDefaults()
        {
            for (int i = 0; i < Items.Count; i++)
            {
                FluentTimelineItem container = ItemContainerGenerator.ContainerFromIndex(i) as FluentTimelineItem;
                if (container != null)
                {
                    ApplyDefaults(container, i);
                }
            }
        }

        private void ApplyDefaults(FluentTimelineItem container, int index)
        {
            // 条目上的本地值分两种：宿主手写的要留着，我们上一轮推下去的可以覆盖。
            // 判据是「当前值等于我们最后推的值」，所以父级第二次改开关仍然能传下去。
            if (container.ReadLocalValue(FluentTimelineItem.ColumnGapProperty) == DependencyProperty.UnsetValue
                || container.ColumnGap == container.PushedGap)
            {
                container.PushedGap = ColumnGap;
                container.SetCurrentValue(FluentTimelineItem.ColumnGapProperty, ColumnGap);
            }

            if (container.ReadLocalValue(FluentTimelineItem.ShowConnectorProperty) == DependencyProperty.UnsetValue
                || (container.PushedConnector >= 0 && container.ShowConnector == (container.PushedConnector == 1)))
            {
                container.PushedConnector = ShowConnector ? 1 : 0;
                container.SetCurrentValue(FluentTimelineItem.ShowConnectorProperty, ShowConnector);
            }

            container.SetCurrentValue(FluentTimelineItem.IsLastProperty, index >= 0 && index == Items.Count - 1);
        }
    }
}
