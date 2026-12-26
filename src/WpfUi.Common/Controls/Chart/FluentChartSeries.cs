using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 图表族的统一上限。超限的数据按「取前面的、后面的不画」处理，不抛异常——
    /// 宿主绑错一个对象也不该让界面崩掉，但手册里写明这几条线，免得以为全画了。
    /// </summary>
    public static class FluentChartLimits
    {
        /// <summary>一个图表最多参与绘制的序列条数，后面的序列不画、不进图例、不参与刻度。</summary>
        public const int MaxSeries = 32;

        /// <summary>每条序列最多参与绘制的点数，超出截断取前 <c>MaxPointCount</c> 个。</summary>
        public const int MaxPointCount = 65536;

        /// <summary>类目轴最多参与布局的类目数。</summary>
        public const int MaxCategoryCount = 20000;

        /// <summary>热力图最多参与绘制的单元格数。</summary>
        public const int MaxHeatCells = 200000;

        /// <summary>层级图（树图、旭日）最多参与布局的节点数。</summary>
        public const int MaxTreeNodes = 20000;

        /// <summary>桑基图节点上限；超限抛异常，静默截断会得到一张拓扑错乱的图。</summary>
        public const int MaxSankeyNodes = 512;

        /// <summary>桑基图链路上限；超限抛异常，理由同 <see cref="MaxSankeyNodes" />。</summary>
        public const int MaxSankeyLinks = 4096;

        /// <summary>绘图区短于此值（DIP）时只画空态，不画轴——挤出来的刻度只会互相压字。</summary>
        public const double MinPlotSize = 16;
    }

    /// <summary>
    /// 图表的一条序列：数据从哪来、叫什么、画成什么色与线型、当前是否参与绘制。
    /// <para>
    /// <see cref="ItemsSource"/> 里直接放数字（<c>double</c> / <c>int</c> / <c>decimal</c>…）即可，
    /// 放对象时配 <see cref="ValuePath"/>（数值）、<see cref="LabelPath"/>（类目名）、
    /// <see cref="XValuePath"/>（数值轴的 x）指到属性，路径支持点号分段。
    /// 取不到数、<c>NaN</c>、<c>±Infinity</c> 的项按「缺失」处理：占住槽位但不画，
    /// 折线在此断开，不会把整条线扯出画布。
    /// </para>
    /// <para>
    /// 本类型是 <see cref="DependencyObject"/>，属性都能在 XAML 里写与绑定。
    /// 注意序列被集合收养后才进得了逻辑树，集合内用 <c>{Binding}</c> 取宿主 DataContext 不可靠，
    /// 需要绑数据源时给 <see cref="ItemsSource"/> 写 <c>{Binding ElementName=…}</c> / <c>{StaticResource …}</c>，
    /// 或直接在代码里赋值。
    /// </para>
    /// </summary>
    [ToolboxItem(false)]
    public class FluentChartSeries : DependencyObject
    {
        /// <summary>任一影响绘制的属性变化时触发（库内部用于让宿主图表重算刻度并重绘）。</summary>
        internal event EventHandler Changed;

        /// <summary>序列名，供图例与提示框显示；留空时图表按「序列 N」自动编号。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("序列名，留空则自动编号。")]
        public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
            "Name", typeof(string), typeof(FluentChartSeries), new PropertyMetadata(string.Empty, OnChanged));

        /// <summary>序列名。</summary>
        public string Name
        {
            get { return (string)GetValue(NameProperty); }
            set { SetValue(NameProperty, value); }
        }

        /// <summary>数据集合：直接放数字，或放对象配合各 <c>*Path</c> 取值。</summary>
        [Category("Fluent UI")]
        [Description("数据集合。")]
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource", typeof(IEnumerable), typeof(FluentChartSeries), new PropertyMetadata(null, OnItemsSourceChanged));

        /// <summary>数据集合。</summary>
        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        /// <summary>取数值的属性路径；为空表示数据项本身就是数字。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取数值的属性路径，为空表示数据项本身就是数字。")]
        public static readonly DependencyProperty ValuePathProperty = DependencyProperty.Register(
            "ValuePath", typeof(string), typeof(FluentChartSeries), new PropertyMetadata(string.Empty, OnChanged));

        /// <summary>取数值的属性路径。</summary>
        public string ValuePath
        {
            get { return (string)GetValue(ValuePathProperty); }
            set { SetValue(ValuePathProperty, value); }
        }

        /// <summary>取类目名的属性路径；为空时用序号兜底。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取类目名的属性路径。")]
        public static readonly DependencyProperty LabelPathProperty = DependencyProperty.Register(
            "LabelPath", typeof(string), typeof(FluentChartSeries), new PropertyMetadata(string.Empty, OnChanged));

        /// <summary>取类目名的属性路径。</summary>
        public string LabelPath
        {
            get { return (string)GetValue(LabelPathProperty); }
            set { SetValue(LabelPathProperty, value); }
        }

        /// <summary>取横数值的属性路径，供数值型 x 轴（散点、气泡）使用；为空时 x 退化为序号。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取横数值的属性路径，为空时 x 退化为序号。")]
        public static readonly DependencyProperty XValuePathProperty = DependencyProperty.Register(
            "XValuePath", typeof(string), typeof(FluentChartSeries), new PropertyMetadata(string.Empty, OnChanged));

        /// <summary>取横数值的属性路径。</summary>
        public string XValuePath
        {
            get { return (string)GetValue(XValuePathProperty); }
            set { SetValue(XValuePathProperty, value); }
        }

        /// <summary>线色 / 柱面色；为空时按内部 <c>ChartPalette</c> 的序列色板取色。</summary>
        [Category("Fluent UI")]
        [Description("线色与柱面色，为空时按序列色板取色。")]
        public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
            "Stroke", typeof(Brush), typeof(FluentChartSeries), new PropertyMetadata(null, OnChanged));

        /// <summary>线色 / 柱面色。</summary>
        public Brush Stroke
        {
            get { return (Brush)GetValue(StrokeProperty); }
            set { SetValue(StrokeProperty, value); }
        }

        /// <summary>面积 / 扇区的填充色；为空时由 <see cref="Stroke"/> 淡出。</summary>
        [Category("Fluent UI")]
        [Description("面积与扇区的填充色，为空时由线色淡出。")]
        public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
            "Fill", typeof(Brush), typeof(FluentChartSeries), new PropertyMetadata(null, OnChanged));

        /// <summary>面积 / 扇区的填充色。</summary>
        public Brush Fill
        {
            get { return (Brush)GetValue(FillProperty); }
            set { SetValue(FillProperty, value); }
        }

        /// <summary>线型；默认为实线。为 <see cref="FluentChartDash.Solid" /> 且宿主未指定 <see cref="Stroke" /> 时，
        /// 色板循环到第 9 条序列起由图表自动改成虚线。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartDash.Solid)]
        [Description("线型。")]
        public static readonly DependencyProperty DashProperty = DependencyProperty.Register(
            "Dash", typeof(FluentChartDash), typeof(FluentChartSeries), new PropertyMetadata(FluentChartDash.Solid, OnChanged));

        /// <summary>线型。</summary>
        public FluentChartDash Dash
        {
            get { return (FluentChartDash)GetValue(DashProperty); }
            set { SetValue(DashProperty, value); }
        }

        /// <summary>点标记形状，仅带标记的图表（折线、散点）读取。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSymbol.Default)]
        [Description("点标记形状。")]
        public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(
            "Symbol", typeof(FluentChartSymbol), typeof(FluentChartSeries), new PropertyMetadata(FluentChartSymbol.Default, OnChanged));

        /// <summary>点标记形状。</summary>
        public FluentChartSymbol Symbol
        {
            get { return (FluentChartSymbol)GetValue(SymbolProperty); }
            set { SetValue(SymbolProperty, value); }
        }

        /// <summary>是否参与绘制。关掉后不进刻度、不进命中、不进提示框，图例里显示为置灰项。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否参与绘制。")]
        public static readonly DependencyProperty VisibleProperty = DependencyProperty.Register(
            "Visible", typeof(bool), typeof(FluentChartSeries), new PropertyMetadata(true, OnChanged));

        /// <summary>是否参与绘制。</summary>
        public bool Visible
        {
            get { return (bool)GetValue(VisibleProperty); }
            set { SetValue(VisibleProperty, value); }
        }

        /// <summary>挂在哪条数值轴上：0 = 近侧轴（左 / 下），1 = 远侧轴（右 / 上）；只支持 0 与 1。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("挂在哪条数值轴上，0 为近侧、1 为远侧。")]
        public static readonly DependencyProperty AxisIdProperty = DependencyProperty.Register(
            "AxisId", typeof(int), typeof(FluentChartSeries), new PropertyMetadata(0, OnAxisIdChanged));

        /// <summary>挂在哪条数值轴上。</summary>
        public int AxisId
        {
            get { return (int)GetValue(AxisIdProperty); }
            set { SetValue(AxisIdProperty, value); }
        }

        /// <summary>命名堆叠组：同组的序列叠在同一根柱 / 同一条线上，空值序列自成一组。仅在堆叠模式下生效。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("命名堆叠组，仅在堆叠模式下生效。")]
        public static readonly DependencyProperty StackGroupProperty = DependencyProperty.Register(
            "StackGroup", typeof(string), typeof(FluentChartSeries), new PropertyMetadata(string.Empty, OnChanged));

        /// <summary>命名堆叠组。</summary>
        public string StackGroup
        {
            get { return (string)GetValue(StackGroupProperty); }
            set { SetValue(StackGroupProperty, value); }
        }

        /// <summary>宿主自定义数据，图表不读。</summary>
        [Category("Fluent UI")]
        [Description("宿主自定义数据，图表不读。")]
        public static readonly DependencyProperty TagProperty = DependencyProperty.Register(
            "Tag", typeof(object), typeof(FluentChartSeries), new PropertyMetadata(null, OnChanged));

        /// <summary>宿主自定义数据。</summary>
        public object Tag
        {
            get { return GetValue(TagProperty); }
            set { SetValue(TagProperty, value); }
        }

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChartSeries series = (FluentChartSeries)d;
            series.Raise();
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChartSeries series = (FluentChartSeries)d;
            INotifyCollectionChanged old = e.OldValue as INotifyCollectionChanged;
            if (old != null)
            {
                old.CollectionChanged -= series.OnSourceChanged;
            }

            INotifyCollectionChanged added = e.NewValue as INotifyCollectionChanged;
            if (added != null)
            {
                added.CollectionChanged += series.OnSourceChanged;
            }

            series.Raise();
        }

        private static void OnAxisIdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChartSeries series = (FluentChartSeries)d;
            int value = (int)e.NewValue;
            if (value != 0 && value != 1)
            {
                throw new ArgumentOutOfRangeException("AxisId", value, "图表只支持两条数值轴，AxisId 只能是 0 或 1。");
            }

            series.Raise();
        }

        private void OnSourceChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            Raise();
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>派生类新增属性的变更通知入口。</summary>
        internal void RaiseChanged()
        {
            Raise();
        }
    }

    /// <summary>
    /// K 线序列：除数值外还要开 / 高 / 低 / 收四个价，可带一路成交量。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentChartIntervalSeries : FluentChartSeries
    {
        /// <summary>取开盘价的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取开盘价的属性路径。")]
        public static readonly DependencyProperty OpenPathProperty = DependencyProperty.Register(
            "OpenPath", typeof(string), typeof(FluentChartIntervalSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string OpenPath
        {
            get { return (string)GetValue(OpenPathProperty); }
            set { SetValue(OpenPathProperty, value); }
        }

        /// <summary>取最高价的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取最高价的属性路径。")]
        public static readonly DependencyProperty HighPathProperty = DependencyProperty.Register(
            "HighPath", typeof(string), typeof(FluentChartIntervalSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string HighPath
        {
            get { return (string)GetValue(HighPathProperty); }
            set { SetValue(HighPathProperty, value); }
        }

        /// <summary>取最低价的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取最低价的属性路径。")]
        public static readonly DependencyProperty LowPathProperty = DependencyProperty.Register(
            "LowPath", typeof(string), typeof(FluentChartIntervalSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string LowPath
        {
            get { return (string)GetValue(LowPathProperty); }
            set { SetValue(LowPathProperty, value); }
        }

        /// <summary>取收盘价的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取收盘价的属性路径。")]
        public static readonly DependencyProperty ClosePathProperty = DependencyProperty.Register(
            "ClosePath", typeof(string), typeof(FluentChartIntervalSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string ClosePath
        {
            get { return (string)GetValue(ClosePathProperty); }
            set { SetValue(ClosePathProperty, value); }
        }

        /// <summary>取成交量的属性路径；留空则不画成交量副图。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("取成交量的属性路径，留空则不画成交量副图。")]
        public static readonly DependencyProperty VolumePathProperty = DependencyProperty.Register(
            "VolumePath", typeof(string), typeof(FluentChartIntervalSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string VolumePath
        {
            get { return (string)GetValue(VolumePathProperty); }
            set { SetValue(VolumePathProperty, value); }
        }

        private static void OnExtraChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentChartIntervalSeries)d).RaiseChanged();
        }
    }

    /// <summary>
    /// 箱线图序列：五数概括加离群点。留空任一路径时该箱由 <see cref="FluentChartSeries.ItemsSource"/> 的原始样本算出。
    /// </summary>
    [ToolboxItem(false)]
    public sealed class FluentChartBoxSeries : FluentChartSeries
    {
        /// <summary>取下沿（须线端点）的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty MinimumPathProperty = DependencyProperty.Register(
            "MinimumPath", typeof(string), typeof(FluentChartBoxSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string MinimumPath
        {
            get { return (string)GetValue(MinimumPathProperty); }
            set { SetValue(MinimumPathProperty, value); }
        }

        /// <summary>取第一四分位的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty FirstQuartilePathProperty = DependencyProperty.Register(
            "FirstQuartilePath", typeof(string), typeof(FluentChartBoxSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string FirstQuartilePath
        {
            get { return (string)GetValue(FirstQuartilePathProperty); }
            set { SetValue(FirstQuartilePathProperty, value); }
        }

        /// <summary>取中位数的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty MedianPathProperty = DependencyProperty.Register(
            "MedianPath", typeof(string), typeof(FluentChartBoxSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string MedianPath
        {
            get { return (string)GetValue(MedianPathProperty); }
            set { SetValue(MedianPathProperty, value); }
        }

        /// <summary>取第三四分位的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty ThirdQuartilePathProperty = DependencyProperty.Register(
            "ThirdQuartilePath", typeof(string), typeof(FluentChartBoxSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string ThirdQuartilePath
        {
            get { return (string)GetValue(ThirdQuartilePathProperty); }
            set { SetValue(ThirdQuartilePathProperty, value); }
        }

        /// <summary>取上沿（须线端点）的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty MaximumPathProperty = DependencyProperty.Register(
            "MaximumPath", typeof(string), typeof(FluentChartBoxSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string MaximumPath
        {
            get { return (string)GetValue(MaximumPathProperty); }
            set { SetValue(MaximumPathProperty, value); }
        }

        /// <summary>取离群样本的属性路径，指向一个数字集合或逗号分隔串。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty OutlierPathProperty = DependencyProperty.Register(
            "OutlierPath", typeof(string), typeof(FluentChartBoxSeries), new PropertyMetadata(string.Empty, OnExtraChanged));

        public string OutlierPath
        {
            get { return (string)GetValue(OutlierPathProperty); }
            set { SetValue(OutlierPathProperty, value); }
        }

        private static void OnExtraChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentChartBoxSeries)d).RaiseChanged();
        }
    }

    /// <summary>
    /// 图表的序列集合：收养序列时挂上变更通知，任一改动都会让宿主图表重算刻度并重绘。
    /// </summary>
    public sealed class FluentChartSeriesCollection : ObservableCollection<FluentChartSeries>
    {
        /// <summary>集合或其中任一序列发生变化时触发（库内部使用）。</summary>
        internal event EventHandler Changed;

        private readonly Dictionary<FluentChartSeries, EventHandler> _hooks =
            new Dictionary<FluentChartSeries, EventHandler>();

        protected override void InsertItem(int index, FluentChartSeries item)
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

        protected override void SetItem(int index, FluentChartSeries item)
        {
            Unhook(this[index]);
            base.SetItem(index, item);
            Hook(item);
            Raise();
        }

        protected override void ClearItems()
        {
            foreach (KeyValuePair<FluentChartSeries, EventHandler> pair in _hooks)
            {
                pair.Key.Changed -= pair.Value;
            }

            _hooks.Clear();
            base.ClearItems();
            Raise();
        }

        private void Hook(FluentChartSeries item)
        {
            if (item == null || _hooks.ContainsKey(item))
            {
                return;
            }

            EventHandler handler = delegate { Raise(); };
            item.Changed += handler;
            _hooks[item] = handler;
        }

        private void Unhook(FluentChartSeries item)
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
