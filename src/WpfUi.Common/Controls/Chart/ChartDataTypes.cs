using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 热力图的一个格子：行下标、列下标与值。
    /// <para>也可以不建本类型，直接给 <c>Cells</c> 塞一个二维数组（<c>double[][]</c>，允许锯齿），
    /// 下标即行列；稀疏数据用本类型只给有值的格子。</para>
    /// </summary>
    public sealed class FluentChartHeatCell
    {
        /// <summary>创建一个格子。</summary>
        /// <param name="row">行下标，对应 <c>Rows</c>。</param>
        /// <param name="column">列下标，对应 <c>Columns</c>。</param>
        /// <param name="value">值；<see cref="double.NaN"/> 表示没有数据。</param>
        public FluentChartHeatCell(int row, int column, double value)
        {
            Row = row;
            Column = column;
            Value = value;
        }

        /// <summary>行下标。</summary>
        public int Row { get; set; }

        /// <summary>列下标。</summary>
        public int Column { get; set; }

        /// <summary>值，<see cref="double.NaN"/> 表示无数据（按空格底色绘制，不参与色阶取域）。</summary>
        public double Value { get; set; }
    }

    /// <summary>
    /// 层级图（树图、旭日）的节点。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentChartHierarchyNode : DependencyObject
    {
        /// <summary>任一影响绘制的属性变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        /// <summary>节点名。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            "Label", typeof(string), typeof(FluentChartHierarchyNode), new PropertyMetadata(string.Empty, OnChanged));

        public string Label
        {
            get { return (string)GetValue(LabelProperty); }
            set { SetValue(LabelProperty, value); }
        }

        /// <summary>节点值；叶子之间的面积比由此决定。父节点留空时自动取子节点之和。</summary>
        [Category("Fluent UI")]
        [Description("节点值，父节点留空则取子节点之和。")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(FluentChartHierarchyNode), new PropertyMetadata(double.NaN, OnChanged));

        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>节点色；留空时按色阶与深度自动取。</summary>
        [Category("Fluent UI")]
        [Description("节点色，留空时按色阶自动取。")]
        public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
            "Fill", typeof(Brush), typeof(FluentChartHierarchyNode), new PropertyMetadata(null, OnChanged));

        public Brush Fill
        {
            get { return (Brush)GetValue(BrushProperty); }
            set { SetValue(BrushProperty, value); }
        }

        /// <summary>父节点；由所属 <see cref="Children"/> 集合维护，根节点为 <c>null</c>。</summary>
        [Category("Fluent UI")]
        [Description("父节点，由所属集合维护。")]
        public FluentChartHierarchyNode Parent { get; internal set; }

        /// <summary>子节点。</summary>
        [Category("Fluent UI")]
        [Description("子节点。")]
        public FluentChartHierarchyNodeCollection Children
        {
            get { return _children ?? (_children = new FluentChartHierarchyNodeCollection(this)); }
        }

        private FluentChartHierarchyNodeCollection _children;

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChartHierarchyNode node = (FluentChartHierarchyNode)d;
            EventHandler handler = node.Changed;
            if (handler != null)
            {
                handler(node, EventArgs.Empty);
            }
        }

        internal void RaiseChanged()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentChartHierarchyNode.Children"/>：挡住「把节点塞进自己的子孙里」这类脏数据，
    /// 否则铺 layout 时会沿着环递归到栈溢出。
    /// </summary>
    public sealed class FluentChartHierarchyNodeCollection : Collection<FluentChartHierarchyNode>
    {
        private readonly FluentChartHierarchyNode _owner;

        internal FluentChartHierarchyNodeCollection(FluentChartHierarchyNode owner)
        {
            _owner = owner;
        }

        protected override void InsertItem(int index, FluentChartHierarchyNode item)
        {
            if (item == null)
            {
                throw new ArgumentException("层级节点不能为 null。", "item");
            }

            Guard(item);
            item.Parent = _owner;
            base.InsertItem(index, item);
            Notify();
        }

        protected override void SetItem(int index, FluentChartHierarchyNode item)
        {
            if (item == null)
            {
                throw new ArgumentException("层级节点不能为 null。", "item");
            }

            Guard(item);
            FluentChartHierarchyNode old = this[index];
            if (old != null && !ReferenceEquals(old, item))
            {
                old.Parent = null;
            }

            item.Parent = _owner;
            base.SetItem(index, item);
            Notify();
        }

        protected override void RemoveItem(int index)
        {
            FluentChartHierarchyNode old = this[index];
            if (old != null)
            {
                old.Parent = null;
            }

            base.RemoveItem(index);
            Notify();
        }

        protected override void ClearItems()
        {
            foreach (FluentChartHierarchyNode child in Items)
            {
                if (child != null)
                {
                    child.Parent = null;
                }
            }

            base.ClearItems();
            Notify();
        }

        /// <summary>
        /// 环守卫：新节点的祖先链里出现了本集合的宿主节点，就等于把节点塞进了它自己的子孙下，
        /// 铺布局时会沿环无限递归（与 <c>FluentTreeNode</c> 的守卫同款）。
        /// </summary>
        private void Guard(FluentChartHierarchyNode item)
        {
            FluentChartHierarchyNode walk = item;
            while (walk != null)
            {
                if (ReferenceEquals(walk, _owner))
                {
                    throw new ArgumentException("不能把节点放进它自己的子孙里，层级图会沿着环无限递归。");
                }

                walk = walk.Parent;
            }
        }

        private void Notify()
        {
            if (_owner != null)
            {
                _owner.RaiseChanged();
            }
        }
    }

    /// <summary>
    /// 桑基图的一个节点。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentChartSankeyNode : DependencyObject
    {
        /// <summary>任一影响绘制的属性变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        /// <summary>节点标识，链路靠它对接。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
            "Name", typeof(string), typeof(FluentChartSankeyNode), new PropertyMetadata(string.Empty, OnChanged));

        public string Name
        {
            get { return (string)GetValue(NameProperty); }
            set { SetValue(NameProperty, value); }
        }

        /// <summary>显示名，留空时用 <see cref="Name"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            "Label", typeof(string), typeof(FluentChartSankeyNode), new PropertyMetadata(string.Empty, OnChanged));

        public string Label
        {
            get { return (string)GetValue(LabelProperty); }
            set { SetValue(LabelProperty, value); }
        }

        /// <summary>节点色；留空时按序列色板取。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
            "Fill", typeof(Brush), typeof(FluentChartSankeyNode), new PropertyMetadata(null, OnChanged));

        public Brush Fill
        {
            get { return (Brush)GetValue(BrushProperty); }
            set { SetValue(BrushProperty, value); }
        }

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChartSankeyNode node = (FluentChartSankeyNode)d;
            EventHandler handler = node.Changed;
            if (handler != null)
            {
                handler(node, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// 桑基图的一条带权链路。<see cref="Source"/> 与 <see cref="Target"/> 写节点名或节点序号都行。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentChartSankeyLink : DependencyObject
    {
        /// <summary>任一影响绘制的属性变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        /// <summary>源头：节点名或节点序号的字符串写法。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
            "Source", typeof(string), typeof(FluentChartSankeyLink), new PropertyMetadata(string.Empty, OnChanged));

        public string Source
        {
            get { return (string)GetValue(SourceProperty); }
            set { SetValue(SourceProperty, value); }
        }

        /// <summary>目标：节点名或节点序号的字符串写法。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
            "Target", typeof(string), typeof(FluentChartSankeyLink), new PropertyMetadata(string.Empty, OnChanged));

        public string Target
        {
            get { return (string)GetValue(TargetProperty); }
            set { SetValue(TargetProperty, value); }
        }

        /// <summary>流量。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(FluentChartSankeyLink), new PropertyMetadata(double.NaN, OnChanged));

        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>源头节点对象（与 <see cref="Source"/> 二选一，优先本对象）。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty FromProperty = DependencyProperty.Register(
            "From", typeof(FluentChartSankeyNode), typeof(FluentChartSankeyLink), new PropertyMetadata(null, OnChanged));

        public FluentChartSankeyNode From
        {
            get { return (FluentChartSankeyNode)GetValue(FromProperty); }
            set { SetValue(FromProperty, value); }
        }

        /// <summary>目标节点对象（与 <see cref="Target"/> 二选一，优先本对象）。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty ToProperty = DependencyProperty.Register(
            "To", typeof(FluentChartSankeyNode), typeof(FluentChartSankeyLink), new PropertyMetadata(null, OnChanged));

        public FluentChartSankeyNode To
        {
            get { return (FluentChartSankeyNode)GetValue(ToProperty); }
            set { SetValue(ToProperty, value); }
        }

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChartSankeyLink link = (FluentChartSankeyLink)d;
            EventHandler handler = link.Changed;
            if (handler != null)
            {
                handler(link, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentSankeyChart.Nodes" />：任一节点变化都上抛 <see cref="Changed" />。
    /// </summary>
    public sealed class FluentChartSankeyNodeCollection : ObservableCollection<FluentChartSankeyNode>
    {
        /// <summary>集合或其中任一节点发生变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        private readonly Dictionary<FluentChartSankeyNode, EventHandler> _hooks =
            new Dictionary<FluentChartSankeyNode, EventHandler>();

        protected override void InsertItem(int index, FluentChartSankeyNode item)
        {
            base.InsertItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void RemoveItem(int index)
        {
            Unhook(this[index]);
            base.RemoveItem(index);
            Raise();
        }

        protected override void SetItem(int index, FluentChartSankeyNode item)
        {
            Unhook(this[index]);
            base.SetItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void ClearItems()
        {
            foreach (KeyValuePair<FluentChartSankeyNode, EventHandler> pair in _hooks)
            {
                pair.Key.Changed -= pair.Value;
            }

            _hooks.Clear();
            base.ClearItems();
            Raise();
        }

        private void Hook(FluentChartSankeyNode item)
        {
            if (item == null || _hooks.ContainsKey(item))
            {
                return;
            }

            EventHandler handler = delegate { Raise(); };
            item.Changed += handler;
            _hooks[item] = handler;
        }

        private void Unhook(FluentChartSankeyNode item)
        {
            EventHandler handler;
            if (item == null || !_hooks.TryGetValue(item, out handler))
            {
                return;
            }

            item.Changed -= handler;
            _hooks.Remove(item);
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentSankeyChart.Links" />：任一链路变化都上抛 <see cref="Changed" />。
    /// </summary>
    public sealed class FluentChartSankeyLinkCollection : ObservableCollection<FluentChartSankeyLink>
    {
        /// <summary>集合或其中任一链路发生变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        private readonly Dictionary<FluentChartSankeyLink, EventHandler> _hooks =
            new Dictionary<FluentChartSankeyLink, EventHandler>();

        protected override void InsertItem(int index, FluentChartSankeyLink item)
        {
            base.InsertItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void RemoveItem(int index)
        {
            Unhook(this[index]);
            base.RemoveItem(index);
            Raise();
        }

        protected override void SetItem(int index, FluentChartSankeyLink item)
        {
            Unhook(this[index]);
            base.SetItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void ClearItems()
        {
            foreach (KeyValuePair<FluentChartSankeyLink, EventHandler> pair in _hooks)
            {
                pair.Key.Changed -= pair.Value;
            }

            _hooks.Clear();
            base.ClearItems();
            Raise();
        }

        private void Hook(FluentChartSankeyLink item)
        {
            if (item == null || _hooks.ContainsKey(item))
            {
                return;
            }

            EventHandler handler = delegate { Raise(); };
            item.Changed += handler;
            _hooks[item] = handler;
        }

        private void Unhook(FluentChartSankeyLink item)
        {
            EventHandler handler;
            if (item == null || !_hooks.TryGetValue(item, out handler))
            {
                return;
            }

            item.Changed -= handler;
            _hooks.Remove(item);
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// 雷达图的一根指标轴。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentRadarIndicator : DependencyObject
    {
        /// <summary>任一影响绘制的属性变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        /// <summary>指标名，画在最外环外侧。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
            "Name", typeof(string), typeof(FluentRadarIndicator), new PropertyMetadata(string.Empty, OnChanged));

        public string Name
        {
            get { return (string)GetValue(NameProperty); }
            set { SetValue(NameProperty, value); }
        }

        /// <summary>轴下界；<c>NaN</c> = 按可见序列该列自动取。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum", typeof(double), typeof(FluentRadarIndicator), new PropertyMetadata(double.NaN, OnChanged));

        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        /// <summary>轴上界；<c>NaN</c> = 按可见序列该列自动取。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum", typeof(double), typeof(FluentRadarIndicator), new PropertyMetadata(double.NaN, OnChanged));

        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRadarIndicator self = (FluentRadarIndicator)d;
            EventHandler handler = self.Changed;
            if (handler != null)
            {
                handler(self, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentRadarChart.Indicators"/>：任一指标变化都会通知控件重排。
    /// </summary>
    public sealed class FluentRadarIndicatorCollection : ObservableCollection<FluentRadarIndicator>
    {
        /// <summary>集合或其中任一指标发生变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        private readonly Dictionary<FluentRadarIndicator, EventHandler> _hooks =
            new Dictionary<FluentRadarIndicator, EventHandler>();

        protected override void InsertItem(int index, FluentRadarIndicator item)
        {
            base.InsertItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void RemoveItem(int index)
        {
            Unhook(this[index]);
            base.RemoveItem(index);
            Raise();
        }

        protected override void SetItem(int index, FluentRadarIndicator item)
        {
            Unhook(this[index]);
            base.SetItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void ClearItems()
        {
            foreach (KeyValuePair<FluentRadarIndicator, EventHandler> pair in _hooks)
            {
                pair.Key.Changed -= pair.Value;
            }

            _hooks.Clear();
            base.ClearItems();
            Raise();
        }

        private void Hook(FluentRadarIndicator item)
        {
            if (item == null || _hooks.ContainsKey(item))
            {
                return;
            }

            EventHandler handler = delegate { Raise(); };
            item.Changed += handler;
            _hooks[item] = handler;
        }

        private void Unhook(FluentRadarIndicator item)
        {
            EventHandler handler;
            if (item == null || !_hooks.TryGetValue(item, out handler))
            {
                return;
            }

            item.Changed -= handler;
            _hooks.Remove(item);
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// 仪表盘的指示器：一个 <see cref="Value"/> 配一段 <see cref="Minimum"/>..
    /// <see cref="Maximum"/>，多条即同心环。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentGaugeIndicator : DependencyObject
    {
        /// <summary>任一影响绘制的属性变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        /// <summary>指示器名。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
            "Name", typeof(string), typeof(FluentGaugeIndicator), new PropertyMetadata(string.Empty, OnChanged));

        public string Name
        {
            get { return (string)GetValue(NameProperty); }
            set { SetValue(NameProperty, value); }
        }

        /// <summary>读数。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(FluentGaugeIndicator), new PropertyMetadata(double.NaN, OnChanged));

        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>量程下界。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum", typeof(double), typeof(FluentGaugeIndicator), new PropertyMetadata(0.0, OnChanged));

        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        /// <summary>量程上界。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum", typeof(double), typeof(FluentGaugeIndicator), new PropertyMetadata(100.0, OnChanged));

        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        /// <summary>指示色；留空按序列色板取。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
            "Color", typeof(Color), typeof(FluentGaugeIndicator), new PropertyMetadata(Colors.Transparent, OnChanged));

        public Color Color
        {
            get { return (Color)GetValue(ColorProperty); }
            set { SetValue(ColorProperty, value); }
        }

        /// <summary>该环半径比例（1 = 最外圈），夹 0.05..1；留空按序号均分。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty RadiusRatioProperty = DependencyProperty.Register(
            "RadiusRatio", typeof(double), typeof(FluentGaugeIndicator), new PropertyMetadata(double.NaN, OnChanged));

        public double RadiusRatio
        {
            get { return (double)GetValue(RadiusRatioProperty); }
            set { SetValue(RadiusRatioProperty, value); }
        }

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGaugeIndicator self = (FluentGaugeIndicator)d;
            EventHandler handler = self.Changed;
            if (handler != null)
            {
                handler(self, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentGaugeChart.Indicators"/>：集合与单项变化都通知控件重画。
    /// </summary>
    public sealed class FluentGaugeIndicatorCollection : ObservableCollection<FluentGaugeIndicator>
    {
        /// <summary>集合或其中任一指示器发生变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        private readonly Dictionary<FluentGaugeIndicator, EventHandler> _hooks =
            new Dictionary<FluentGaugeIndicator, EventHandler>();

        protected override void InsertItem(int index, FluentGaugeIndicator item)
        {
            base.InsertItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void RemoveItem(int index)
        {
            Unhook(this[index]);
            base.RemoveItem(index);
            Raise();
        }

        protected override void SetItem(int index, FluentGaugeIndicator item)
        {
            Unhook(this[index]);
            base.SetItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void ClearItems()
        {
            foreach (KeyValuePair<FluentGaugeIndicator, EventHandler> pair in _hooks)
            {
                pair.Key.Changed -= pair.Value;
            }

            _hooks.Clear();
            base.ClearItems();
            Raise();
        }

        private void Hook(FluentGaugeIndicator item)
        {
            if (item == null || _hooks.ContainsKey(item))
            {
                return;
            }

            EventHandler handler = delegate { Raise(); };
            item.Changed += handler;
            _hooks[item] = handler;
        }

        private void Unhook(FluentGaugeIndicator item)
        {
            EventHandler handler;
            if (item == null || !_hooks.TryGetValue(item, out handler))
            {
                return;
            }

            item.Changed -= handler;
            _hooks.Remove(item);
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// 仪表盘色带的一个分段停靠点。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentGaugeStop : DependencyObject
    {
        /// <summary>任一影响绘制的属性变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        /// <summary>停靠位置（量程归一 0..1）。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
            "Offset", typeof(double), typeof(FluentGaugeStop), new PropertyMetadata(0.0, OnChanged));

        public double Offset
        {
            get { return (double)GetValue(OffsetProperty); }
            set { SetValue(OffsetProperty, value); }
        }

        /// <summary>该位置的颜色。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
            "Color", typeof(Color), typeof(FluentGaugeStop), new PropertyMetadata(Colors.Transparent, OnChanged));

        public Color Color
        {
            get { return (Color)GetValue(ColorProperty); }
            set { SetValue(ColorProperty, value); }
        }

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGaugeStop self = (FluentGaugeStop)d;
            EventHandler handler = self.Changed;
            if (handler != null)
            {
                handler(self, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentGaugeChart.ColorStops"/>：offset 非递增时控件会按 offset 排序后再用。
    /// </summary>
    public sealed class FluentGaugeStopCollection : ObservableCollection<FluentGaugeStop>
    {
        /// <summary>集合或其中任一分段发生变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        private readonly Dictionary<FluentGaugeStop, EventHandler> _hooks =
            new Dictionary<FluentGaugeStop, EventHandler>();

        protected override void InsertItem(int index, FluentGaugeStop item)
        {
            base.InsertItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void RemoveItem(int index)
        {
            Unhook(this[index]);
            base.RemoveItem(index);
            Raise();
        }

        protected override void SetItem(int index, FluentGaugeStop item)
        {
            Unhook(this[index]);
            base.SetItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void ClearItems()
        {
            foreach (KeyValuePair<FluentGaugeStop, EventHandler> pair in _hooks)
            {
                pair.Key.Changed -= pair.Value;
            }

            _hooks.Clear();
            base.ClearItems();
            Raise();
        }

        private void Hook(FluentGaugeStop item)
        {
            if (item == null || _hooks.ContainsKey(item))
            {
                return;
            }

            EventHandler handler = delegate { Raise(); };
            item.Changed += handler;
            _hooks[item] = handler;
        }

        private void Unhook(FluentGaugeStop item)
        {
            EventHandler handler;
            if (item == null || !_hooks.TryGetValue(item, out handler))
            {
                return;
            }

            item.Changed -= handler;
            _hooks.Remove(item);
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
