using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 图表族公共基类：标题、图例、提示框、入场动画、空态、导出、键盘与无障碍摘要。
    /// <para>
    /// 子类只管两件事——把数据画进 <see cref="ChartFrame.Plot" />（<see cref="OnRenderChart" />）
    /// 与把客户区坐标翻成命中对象（<see cref="OnHitTest" />）。轴、缩放、色板这些共用能力
    /// 分别放在 <see cref="FluentCartesianChart" /> 与本类里，公开属性名与默认值两侧保持一致。
    /// </para>
    /// </summary>
    [DefaultProperty("Series")]
    public abstract class FluentChart : Control
    {
        private const double TitleGap = 6;
        private const double LegendGap = 8;
        private const double LegendChip = 10;
        private const double LegendChipGap = 6;
        private const double LegendItemPad = 14;
        private const double DefaultPreferredWidth = 420;
        private const double DefaultPreferredHeight = 260;

        private static readonly TimeSpan AnimationTick = TimeSpan.FromMilliseconds(15);

        private FluentChartSeriesCollection _seriesHook;
        private readonly List<ChartData> _data = new List<ChartData>();
        private readonly List<LegendSlot> _legendSlots = new List<LegendSlot>();

        private DispatcherTimer _timer;
        private double _elapsedMs;
        private bool _animationStarted;
        private bool _animationComplete;
        private bool _dataDirty = true;
        private bool _legendExplicit;
        private ChartFrame _frame;
        private ToolTip _tip;
        private ChartTipPanel _tipPanel;
        private ChartHit _hover = ChartHit.None;
        private int _selected = -1;

        /// <summary>创建图表控件。</summary>
        protected FluentChart()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = true;
            IsTabStop = true;

            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                InvalidateChart();
                StartAnimation();
                InvalidateVisual();
            };
            Unloaded += delegate
            {
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                StopAnimation();
                CloseTip();
            };
            IsEnabledChanged += delegate { InvalidateVisual(); };
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            _dataDirty = true;
            InvalidateVisual();
        }

        #region 依赖属性

        /// <summary>图表标题，画在顶部；留空不占高度。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("图表标题。")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title", typeof(string), typeof(FluentChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        /// <summary>序列集合。给了多条序列就用它，<see cref="ItemsSource"/> 那组顶层属性视为单条序列。</summary>
        [Category("Fluent UI")]
        [Description("序列集合。")]
        public static readonly DependencyProperty SeriesProperty = DependencyProperty.Register(
            "Series", typeof(FluentChartSeriesCollection), typeof(FluentChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnSeriesChanged));

#if NETFRAMEWORK
        [System.ComponentModel.Editor(typeof(WpfUi.Common.Design.FluentChartSeriesCollectionEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public FluentChartSeriesCollection Series
        {
            get { return (FluentChartSeriesCollection)GetValue(SeriesProperty); }
            set { SetValue(SeriesProperty, value); }
        }

        private static void OnSeriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChart chart = (FluentChart)d;
            chart.HookSeries(e.NewValue as FluentChartSeriesCollection);
            chart._dataDirty = true;
            chart.StartAnimation();
            chart.InvalidateChart();
        }

        /// <summary>顶层单序列的数据集合：直接放数字，或放对象配合各 <c>*Path</c>。</summary>
        [Category("Fluent UI")]
        [Description("顶层单序列的数据集合。")]
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource", typeof(IEnumerable), typeof(FluentChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnItemsSourceChanged));

        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChart chart = (FluentChart)d;
            chart._dataDirty = true;
            chart.StartAnimation();
            chart.InvalidateChart();
        }

        /// <summary>顶层单序列取数值的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("顶层单序列取数值的属性路径。")]
        public static readonly DependencyProperty ValuePathProperty = DependencyProperty.Register(
            "ValuePath", typeof(string), typeof(FluentChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnDataPathChanged));

        public string ValuePath
        {
            get { return (string)GetValue(ValuePathProperty); }
            set { SetValue(ValuePathProperty, value); }
        }

        /// <summary>顶层单序列取类目名的属性路径。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("顶层单序列取类目名的属性路径。")]
        public static readonly DependencyProperty LabelPathProperty = DependencyProperty.Register(
            "LabelPath", typeof(string), typeof(FluentChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnDataPathChanged));

        public string LabelPath
        {
            get { return (string)GetValue(LabelPathProperty); }
            set { SetValue(LabelPathProperty, value); }
        }

        /// <summary>顶层单序列取横数值的属性路径（数值型 x 轴用）。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("顶层单序列取横数值的属性路径。")]
        public static readonly DependencyProperty XValuePathProperty = DependencyProperty.Register(
            "XValuePath", typeof(string), typeof(FluentChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnDataPathChanged));

        public string XValuePath
        {
            get { return (string)GetValue(XValuePathProperty); }
            set { SetValue(XValuePathProperty, value); }
        }

        private static void OnDataPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChart chart = (FluentChart)d;
            chart._dataDirty = true;
            chart.InvalidateChart();
        }

        /// <summary>
        /// 是否显示图例。没显式赋值时按序列数自动：多于一条显示，单条隐藏；一旦赋值（哪怕赋成和自动相同
        /// 的值）就以显式值为准。
        /// </summary>
        [Category("Fluent UI")]
        [Description("是否显示图例。")]
        public static readonly DependencyProperty ShowLegendProperty = DependencyProperty.Register(
            "ShowLegend", typeof(bool), typeof(FluentChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnShowLegendChanged));

        public bool ShowLegend
        {
            get { return (bool)GetValue(ShowLegendProperty); }
            set { SetValue(ShowLegendProperty, value); }
        }

        /// <summary>图例位置，默认上方。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartLegendPosition.Top)]
        [Description("图例位置。")]
        public static readonly DependencyProperty LegendPositionProperty = DependencyProperty.Register(
            "LegendPosition", typeof(FluentChartLegendPosition), typeof(FluentChart),
            new FrameworkPropertyMetadata(FluentChartLegendPosition.Top, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnLegendChanged));

        public FluentChartLegendPosition LegendPosition
        {
            get { return (FluentChartLegendPosition)GetValue(LegendPositionProperty); }
            set { SetValue(LegendPositionProperty, value); }
        }

        /// <summary>图例这次到底画不画（显式值优先，未显式时序列数大于一才画）。</summary>
        protected internal bool LegendShown
        {
            get { return _legendExplicit ? ShowLegend : Data.Count > 1; }
        }

        private static void OnShowLegendChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChart chart = (FluentChart)d;
            chart._legendExplicit = true;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        private static void OnLegendChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChart chart = (FluentChart)d;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        /// <summary>是否在悬停数据对象时浮出提示框。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("悬停时是否浮出数据提示。")]
        public static readonly DependencyProperty EnableToolTipProperty = DependencyProperty.Register(
            "EnableToolTip", typeof(bool), typeof(FluentChart), new FrameworkPropertyMetadata(true));

        public bool EnableToolTip
        {
            get { return (bool)GetValue(EnableToolTipProperty); }
            set { SetValue(EnableToolTipProperty, value); }
        }

        /// <summary>
        /// 数值文本格式。留空或 <c>{}</c> 走自适应（千分位 + 最多两位小数）；
        /// 含 <c>{0}</c> 的按 <c>string.Format</c> 展开；其余当成数字格式串（如 <c>N0</c>）。不做单位缩写。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue("{}")]
        [Description("数值文本格式。")]
        public static readonly DependencyProperty AxisTickLabelFormatProperty = DependencyProperty.Register(
            "AxisTickLabelFormat", typeof(string), typeof(FluentChart),
            new FrameworkPropertyMetadata("{}", FrameworkPropertyMetadataOptions.AffectsRender, OnLegendChanged));

        public string AxisTickLabelFormat
        {
            get { return (string)GetValue(AxisTickLabelFormatProperty); }
            set { SetValue(AxisTickLabelFormatProperty, value); }
        }

        /// <summary>是否播放入场动画。系统关掉动画效果或处于设计器时自动不播。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("是否播放入场动画。")]
        public static readonly DependencyProperty EnableAnimationProperty = DependencyProperty.Register(
            "EnableAnimation", typeof(bool), typeof(FluentChart), new FrameworkPropertyMetadata(true, OnAnimationSettingChanged));

        public bool EnableAnimation
        {
            get { return (bool)GetValue(EnableAnimationProperty); }
            set { SetValue(EnableAnimationProperty, value); }
        }

        /// <summary>入场动画时长（毫秒），夹在 0..2000；0 表示直接画终态。</summary>
        [Category("Behavior")]
        [DefaultValue(240)]
        [Description("入场动画时长（毫秒）。")]
        public static readonly DependencyProperty AnimationDurationMsProperty = DependencyProperty.Register(
            "AnimationDurationMs", typeof(int), typeof(FluentChart),
            new FrameworkPropertyMetadata(240, OnAnimationSettingChanged, CoerceDuration));

        public int AnimationDurationMs
        {
            get { return (int)GetValue(AnimationDurationMsProperty); }
            set { SetValue(AnimationDurationMsProperty, value); }
        }

        private static object CoerceDuration(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            if (value < 0)
            {
                return 0;
            }

            return value > 2000 ? 2000 : value;
        }

        private static void OnAnimationSettingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChart chart = (FluentChart)d;
            if (!chart.CanAnimate())
            {
                chart.StopAnimation();
                chart._elapsedMs = 0;
                chart.InvalidateVisual();
            }
        }

        /// <summary>没有可画数据时的占位文案，默认随宿主 UI 文化取词。</summary>
        [Category("Fluent UI")]
        [Description("无数据时的占位文案。")]
        public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
            "EmptyText", typeof(string), typeof(FluentChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string EmptyText
        {
            get { return (string)GetValue(EmptyTextProperty); }
            set { SetValue(EmptyTextProperty, value); }
        }

        #endregion

        #region 事件

        /// <summary>左键点击数据对象时触发。</summary>
        [Category("Behavior")]
        [Description("点击数据对象时触发。")]
        public event EventHandler<FluentChartPointEventArgs> PointClicked;

        /// <summary>悬停对象变化时触发。</summary>
        [Category("Behavior")]
        [Description("悬停对象变化时触发。")]
        public event EventHandler<FluentChartPointEventArgs> PointHoverChanged;

        /// <summary>图例项被点击、即将切换可见性时触发；把 <c>Cancel</c> 置真可否决这次切换。</summary>
        [Category("Behavior")]
        [Description("图例项被点击时触发，可取消。")]
        public event EventHandler<FluentChartLegendEventArgs> LegendItemClicked;

        /// <summary>任一序列的可见性变化后触发（点击图例或宿主自己写 <c>Visible</c> 都会走到）。</summary>
        [Category("Behavior")]
        [Description("序列可见性变化后触发。")]
        public event EventHandler<FluentChartSeriesEventArgs> SeriesVisibilityChanged;

        #endregion

        #region 数据读取

        /// <summary>当前参与绘制的数据是否已经脏了（子类布局缓存的判据）。</summary>
        protected internal bool DataDirty
        {
            get { return _dataDirty; }
        }

        /// <summary>已解析好的序列数据，含被隐藏的序列（<see cref="ChartData.Visible" /> 为假）。</summary>
        internal List<ChartData> Data
        {
            get
            {
                if (_dataDirty)
                {
                    RebuildData();
                }

                return _data;
            }
        }

        /// <summary>可见序列（参与刻度、命中与绘制的），顺序与 <see cref="Data" /> 一致。</summary>
        internal List<ChartData> VisibleData
        {
            get
            {
                List<ChartData> all = Data;
                var list = new List<ChartData>(all.Count);
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].Visible)
                    {
                        list.Add(all[i]);
                    }
                }

                return list;
            }
        }

        private void HookSeries(FluentChartSeriesCollection collection)
        {
            if (_seriesHook != null)
            {
                _seriesHook.Changed -= OnSeriesCollectionChanged;
            }

            _seriesHook = collection;
            if (_seriesHook != null)
            {
                _seriesHook.Changed += OnSeriesCollectionChanged;
            }
        }

        private void OnSeriesCollectionChanged(object sender, EventArgs e)
        {
            _dataDirty = true;
            InvalidateChart();
        }

        private void RebuildData()
        {
            _data.Clear();
            FluentChartSeriesCollection collection = Series;
            if (collection != null && collection.Count > 0)
            {
                for (int i = 0; i < collection.Count && i < FluentChartLimits.MaxSeries; i++)
                {
                    FluentChartSeries series = collection[i];
                    if (series == null)
                    {
                        continue;
                    }

                    _data.Add(ReadSeries(series, i, series.Name, series.ItemsSource, series.ValuePath, series.LabelPath, series.XValuePath,
                        series.Stroke, series.Fill, series.Dash, series.Symbol, series.Visible, series.AxisId, series.StackGroup));
                }
            }
            else
            {
                IEnumerable source = ItemsSource;
                if (source != null)
                {
                    _data.Add(ReadSeries(null, 0, string.Empty, source, ValuePath, LabelPath, XValuePath,
                        null, null, FluentChartDash.Solid, FluentChartSymbol.Default, true, 0, string.Empty));
                }
            }

            EnsureNames();
            OnDataRebuilt(_data);
            _dataDirty = false;
        }

        /// <summary>
        /// 数据重建完成钩子：直方图分箱、浮置区间这类「换一份喂给布局的数据」的叶子在这里改写 <paramref name="data" />。
        /// <para>只在脏重建时跑到；改这条链路上的属性要顺带 <see cref="RefreshData" /> 让数据失效。</para>
        /// </summary>
        internal virtual void OnDataRebuilt(List<ChartData> data)
        {
        }

        /// <summary>图例上这条序列显示什么名字；柱状在重叠绘制时覆写加「×N」。</summary>
        internal virtual string LegendLabel(ChartData item)
        {
            return item.Name;
        }

        /// <summary>没给名字的序列按「序列 N」编号，图例和提示框都靠它认。</summary>
        private void EnsureNames()
        {
            for (int i = 0; i < _data.Count; i++)
            {
                ChartData item = _data[i];
                if (string.IsNullOrEmpty(item.Name))
                {
                    item.Name = UiText.Format("ChartSeriesFallback", i + 1);
                }
            }
        }

        private static ChartData ReadSeries(FluentChartSeries owner, int index, string name, IEnumerable source,
            string valuePath, string labelPath, string xPath, Brush stroke, Brush fill,
            FluentChartDash dash, FluentChartSymbol symbol, bool visible, int axisId, string stackGroup)
        {
            var data = new ChartData();
            data.Owner = owner;
            data.SourceIndex = index;
            data.Name = name ?? string.Empty;
            data.Stroke = stroke;
            data.Fill = fill;
            data.Dash = dash;
            data.Symbol = symbol;
            data.Visible = visible;
            data.AxisId = axisId == 1 ? 1 : 0;
            data.StackGroup = stackGroup ?? string.Empty;

            if (source == null)
            {
                data.Values = new double[0];
                data.XValues = new double[0];
                data.Labels = new string[0];
                return data;
            }

            bool byValuePath = !string.IsNullOrEmpty(valuePath);
            bool byLabelPath = !string.IsNullOrEmpty(labelPath);
            bool byXPath = !string.IsNullOrEmpty(xPath);
            var values = new List<double>();
            var xs = new List<double>();
            var labels = new List<string>();

            foreach (object item in source)
            {
                object raw = byValuePath ? FluentListBinding.ReadValue(item, valuePath) : item;
                double value;
                if (!TryToDouble(raw, out value))
                {
                    value = double.NaN;
                }

                double x = double.NaN;
                if (byXPath)
                {
                    object rawX = FluentListBinding.ReadValue(item, xPath);
                    TryToDouble(rawX, out x);
                }

                string label;
                if (byLabelPath)
                {
                    object rawLabel = FluentListBinding.ReadValue(item, labelPath);
                    label = rawLabel == null ? string.Empty : rawLabel.ToString();
                }
                else if (!byValuePath && item != null && !IsNumeric(item))
                {
                    label = item.ToString();
                }
                else
                {
                    label = (values.Count + 1).ToString(CultureInfo.CurrentCulture);
                }

                values.Add(value);
                xs.Add(x);
                labels.Add(label);
                if (values.Count >= FluentChartLimits.MaxPointCount)
                {
                    break;
                }
            }

            data.Values = values.ToArray();
            data.XValues = xs.ToArray();
            data.Labels = labels.ToArray();
            return data;
        }

        private static bool IsNumeric(object item)
        {
            return item is double || item is float || item is int || item is long || item is short || item is byte
                || item is decimal || item is uint || item is ulong || item is ushort || item is sbyte;
        }

        internal static bool TryToDouble(object raw, out double value)
        {
            value = 0d;
            if (raw == null)
            {
                return false;
            }

            if (raw is double)
            {
                value = (double)raw;
                return ChartScale.IsFinite(value);
            }

            try
            {
                value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            }
            catch (InvalidCastException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }

            return ChartScale.IsFinite(value);
        }

        #endregion

        #region 布局与绘制

        /// <summary>本控件在 unconstrained 时的建议尺寸（子类可覆写，例如仪表盘更方）。</summary>
        protected virtual Size PreferredSize
        {
            get { return new Size(DefaultPreferredWidth, DefaultPreferredHeight); }
        }

        /// <summary>图例在左右两侧时最多留给图例的宽度（DIP）。</summary>
        protected virtual double LegendSideBudget
        {
            get { return 148; }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredSize.Width : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredSize.Height : availableSize.Height;
            return new Size(width, height);
        }

        /// <summary>清掉数据与布局缓存并重绘。数据变了、主题变了、缩放变了都走这里。</summary>
        protected internal void InvalidateChart()
        {
            _dataDirty = true;
            InvalidateVisual();
        }

        /// <summary>丢弃全部缓存并重新取数、重排、重绘。宿主就地改了绑定对象里的数值时用这个。</summary>
        public void RefreshData()
        {
            _dataDirty = true;
            InvalidateChart();
        }

        /// <summary>冒烟核对布局用的调试串（子类续写轴的域与步长）。</summary>
        internal virtual string DebugLayoutInfo
        {
            get { return "plot=" + _frame.Plot; }
        }

        /// <summary>当前入场动画进度（0..1，已套缓动）。终态恒为 1。</summary>
        protected internal double AnimationProgress
        {
            get
            {
                if (!CanAnimate())
                {
                    return 1;
                }

                int duration = AnimationDurationMs;
                if (duration <= 0 || _animationComplete)
                {
                    return 1;
                }

                if (!_animationStarted)
                {
                    return 0;
                }

                return ChartMath.EaseOutCubic(_elapsedMs / duration);
            }
        }

        private bool CanAnimate()
        {
            if (!EnableAnimation || !IsEnabled)
            {
                return false;
            }

            if (DesignerProperties.GetIsInDesignMode(this))
            {
                return false;
            }

            return SystemParameters.ClientAreaAnimation;
        }

        private void StartAnimation()
        {
            if (!CanAnimate())
            {
                _animationStarted = false;
                return;
            }

            _animationStarted = true;
            _animationComplete = false;
            _elapsedMs = 0;
            if (AnimationDurationMs <= 0)
            {
                _animationStarted = false;
                return;
            }

            if (_timer == null)
            {
                _timer = new DispatcherTimer { Interval = AnimationTick };
                _timer.Tick += OnAnimationTick;
            }

            _timer.Start();
        }

        private void StopAnimation()
        {
            if (_timer != null)
            {
                _timer.Stop();
            }
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            _elapsedMs += AnimationTick.TotalMilliseconds;
            if (_elapsedMs >= AnimationDurationMs)
            {
                _elapsedMs = AnimationDurationMs;
                StopAnimation();
            }

            InvalidateVisual();
        }

        /// <summary>直接跳到动画终态（导出与冒烟用，免得等时序）。</summary>
        internal void CompleteAnimation()
        {
            StopAnimation();
            _animationStarted = false;
            _animationComplete = true;
            _elapsedMs = 0;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // 蓝本 GDI+ 天生裁在客户区里，WPF 控件默认不裁：整段绘制包进自裁剪（见 1.3.3 的口径）
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                double width = ActualWidth;
                double height = ActualHeight;
                if (width <= 0 || height <= 0)
                {
                    return;
                }

                FluentPalette palette = ApplicationThemeManager.Palette;
                ChartFrame frame = BuildFrame(width, height);
                _frame = frame;
                if (frame.Empty)
                {
                    DrawEmpty(drawingContext, palette, frame);
                    return;
                }

                if (frame.BackgroundBrush != null)
                {
                    drawingContext.DrawRectangle(frame.BackgroundBrush, null, frame.Plot);
                }

                OnRenderChart(drawingContext, palette, frame);
                if (LegendShown)
                {
                    DrawLegend(drawingContext, palette, frame);
                }

                DrawTitle(drawingContext, palette, frame);
                if (IsFocused && IsKeyboardFocusWithin)
                {
                    FluentPainting.DrawFocusVisual(drawingContext, palette, new Rect(0.5, 0.5, width - 1, height - 1), 2);
                }
            }
        }

        /// <summary>算出标题 / 图例 / 绘图区的分配。子类要额外扣轴宽时覆写 <see cref="OnMeasurePlot" />。</summary>
        private ChartFrame BuildFrame(double width, double height)
        {
            var frame = new ChartFrame();
            frame.Bounds = new Rect(0, 0, width, height);
            frame.Progress = AnimationProgress;
            frame.BackgroundBrush = PlotBackgroundBrush;

            List<ChartData> data = Data;
            int visibleCount = 0;
            for (int i = 0; i < data.Count; i++)
            {
                if (data[i].Visible)
                {
                    visibleCount++;
                }
            }

            frame.HasSeries = data.Count > 0;
            frame.VisibleSeriesCount = visibleCount;
            frame.Empty = !HasPlottableData(data, visibleCount) && !HasOwnContent;

            double top = 0;
            double bottom = height;
            double left = 0;
            double right = width;

            if (!string.IsNullOrEmpty(Title))
            {
                double titleHeight = FluentTypography.BodyLargeSize + TitleGap;
                if (frame.Empty)
                {
                    titleHeight = 0;
                }

                top += titleHeight;
            }

            if (LegendShown && !frame.Empty)
            {
                BuildLegendSlots(width, height - top, ref left, ref right, ref top, ref bottom, data);
            }

            Rect box = new Rect(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
            box = OnMeasurePlot(box, data, visibleCount, frame, out frame.PlotInsetInfo);
            frame.Plot = box;
            frame.Empty = frame.Empty || box.Width < FluentChartLimits.MinPlotSize || box.Height < FluentChartLimits.MinPlotSize;
            return frame;
        }

        /// <summary>不靠 <c>Series</c> 数据的图表（仪表盘按指示器列表作画）覆写此属性声明有内容，
        /// 否则基类会在空态分支里把自绘内容整段跳过。</summary>
        protected internal virtual bool HasOwnContent
        {
            get { return false; }
        }

        /// <summary>有没有值得画的东西：全隐藏、空集合、整条序列都是缺失值都算没有。</summary>
        private static bool HasPlottableData(List<ChartData> data, int visibleCount)        {
            if (data.Count == 0 || visibleCount == 0)
            {
                return false;
            }

            for (int i = 0; i < data.Count; i++)
            {
                ChartData item = data[i];
                if (!item.Visible)
                {
                    continue;
                }

                if (item.HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>子类从这里扣掉轴、色阶条等自身占位，返回真正的绘图区。</summary>
        internal virtual Rect OnMeasurePlot(Rect box, List<ChartData> data, int visibleCount, ChartFrame frame, out string insetInfo)
        {
            insetInfo = string.Empty;
            return box;
        }

        /// <summary>绘图区底色，默认不铺（多数图表直接透出卡片底）。</summary>
        protected virtual Brush PlotBackgroundBrush
        {
            get { return null; }
        }

        private void BuildLegendSlots(double width, double height, ref double left, ref double right, ref double top, ref double bottom,
            List<ChartData> data)
        {
            double rowHeight = FluentTypography.CaptionSize + 6;
            FluentChartLegendPosition position = LegendPosition;
            bool side = position == FluentChartLegendPosition.Left || position == FluentChartLegendPosition.Right;
            if (side)
            {
                double band = LegendSideBudget;
                _legendBand = position == FluentChartLegendPosition.Left
                    ? new Rect(left, top, band, Math.Max(0, bottom - top))
                    : new Rect(right - band, top, band, Math.Max(0, bottom - top));
                if (position == FluentChartLegendPosition.Left)
                {
                    left += band + LegendGap;
                }
                else
                {
                    right -= band + LegendGap;
                }
            }
            else
            {
                double plotWidth = Math.Max(0, right - left);
                double avail = Math.Max(0, bottom - top);
                // 图例最多吃掉三成高度：窄控件 + 多序列时行数是 O(n)，不设上限会把绘图区整个压没
                double band = Math.Min(CountLegendRows(data, plotWidth) * rowHeight, avail * 0.3);
                if (position == FluentChartLegendPosition.Top)
                {
                    _legendBand = new Rect(left, top, plotWidth, band);
                    top += band + LegendGap;
                }
                else
                {
                    bottom = Math.Max(top, bottom - band - LegendGap);
                    _legendBand = new Rect(left, bottom, plotWidth, band);
                }
            }

            if (right < left)
            {
                right = left;
            }

            if (bottom < top)
            {
                bottom = top;
            }

        }

        private Rect _legendBand;

        private int CountLegendRows(List<ChartData> data, double width)
        {
            double x = 0;
            int rows = 1;
            for (int i = 0; i < data.Count; i++)
            {
                double itemWidth = MeasureLegendItem(LegendLabel(data[i]), false) + LegendItemPad;
                if (x > 0 && x + itemWidth > width)
                {
                    rows++;
                    x = 0;
                }

                x += itemWidth;
            }

            return rows;
        }

        private double MeasureLegendItem(string text, bool side)
        {
            double max = side ? LegendSideBudget - LegendChip - LegendChipGap - 8 : 240;
            FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal,
                Colors.Black, Math.Max(16, max));
            // 槽位里还要放色块与间隙，量宽必须把它们算进去，否则绘制时按 itemWidth−chip−gap 裁字
            return Math.Ceiling(ft.WidthIncludingTrailingWhitespace) + LegendChip + LegendChipGap;
        }

        private void DrawLegend(DrawingContext dc, FluentPalette palette, ChartFrame frame)
        {
            _legendSlots.Clear();
            List<ChartData> data = Data;
            bool side = LegendPosition == FluentChartLegendPosition.Left || LegendPosition == FluentChartLegendPosition.Right;
            double rowHeight = FluentTypography.CaptionSize + 6;
            double x = _legendBand.Left + 4;
            double y = _legendBand.Top;
            if (side)
            {
                x = _legendBand.Left + 4;
                y = _legendBand.Top;
            }

            for (int i = 0; i < data.Count; i++)
            {
                ChartData item = data[i];
                double itemWidth = MeasureLegendItem(LegendLabel(item), side) + LegendItemPad;
                if (!side && x > _legendBand.Left + 4 && x + itemWidth > _legendBand.Right)
                {
                    x = _legendBand.Left + 4;
                    y += rowHeight;
                }

                if (y + rowHeight > _legendBand.Bottom + 0.5)
                {
                    break;
                }

                var slot = new LegendSlot();
                slot.SeriesIndex = i;
                slot.Bounds = new Rect(x, y, itemWidth, rowHeight);
                Color chip = SeriesColor(i);
                Brush chipBrush = item.Visible ? ChartDrawing.Brush(chip) : palette.TextFillDisabledBrush;
                double chipTop = y + (rowHeight - LegendChip) / 2;
                dc.DrawRectangle(chipBrush, null, new Rect(x, chipTop, LegendChip, LegendChip));
                dc.DrawText(ChartDrawing.Text(this, LegendLabel(item), FluentTypography.CaptionSize, FontWeights.Normal,
                    (item.Visible ? palette.TextFillSecondary : palette.TextFillDisabled), Math.Max(16, itemWidth - LegendChip - LegendChipGap)),
                    new Point(x + LegendChip + LegendChipGap, y + (rowHeight - FluentTypography.CaptionSize * 1.27) / 2));
                _legendSlots.Add(slot);
                x += itemWidth;
                if (side)
                {
                    x = _legendBand.Left + 4;
                    y += rowHeight;
                }
            }
        }

        private void DrawTitle(DrawingContext dc, FluentPalette palette, ChartFrame frame)
        {
            if (string.IsNullOrEmpty(Title) || frame.Empty)
            {
                return;
            }

            dc.DrawText(ChartDrawing.Text(this, Title, FluentTypography.BodyLargeSize, FontWeights.SemiBold,
                palette.TextFillPrimary, Math.Max(16, frame.Bounds.Width - 8)), new Point(4, 2));
        }

        private void DrawEmpty(DrawingContext dc, FluentPalette palette, ChartFrame frame)
        {
            string text = string.IsNullOrEmpty(EmptyText) ? UiText.Get("ChartEmpty") : EmptyText;
            FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.BodySize, FontWeights.Normal,
                palette.TextFillSecondary, Math.Max(16, frame.Bounds.Width - 16));
            dc.DrawText(ft, new Point((frame.Bounds.Width - ft.Width) / 2, (frame.Bounds.Height - ft.Height) / 2));
        }

        /// <summary>当前是否深色主题（图表色板按主题切换）。</summary>
        protected internal static bool IsDark
        {
            get { return ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark; }
        }

        /// <summary>序列实色：宿主显式给过纯色刷就用宿主的，否则按主题色板循环取。</summary>
        protected internal Color SeriesColor(int index)
        {
            List<ChartData> data = Data;
            if (index >= 0 && index < data.Count)
            {
                SolidColorBrush own = data[index].Stroke as SolidColorBrush;
                if (own != null)
                {
                    return own.Color;
                }
            }

            return ChartPalette.Series(index, IsDark);
        }

        /// <summary>画线用的画刷：保留宿主给的非纯色刷（渐变等）。</summary>
        protected internal Brush SeriesStroke(int index)
        {
            List<ChartData> data = Data;
            if (index >= 0 && index < data.Count && data[index].Stroke != null)
            {
                return data[index].Stroke;
            }

            return ChartDrawing.Brush(SeriesColor(index));
        }

        /// <summary>序列默认线型：宿主显式给过 <see cref="FluentChartSeries.Dash" /> 就用宿主的。</summary>
        protected internal FluentChartDash ResolvedSeriesDash(int index)
        {
            List<ChartData> data = Data;
            if (index < 0 || index >= data.Count)
            {
                return FluentChartDash.Solid;
            }

            ChartData item = data[index];
            if (item.Dash != FluentChartDash.Solid || item.Stroke != null)
            {
                return item.Dash;
            }

            return ChartPalette.SeriesDash(index);
        }

        /// <summary>子类画自己的内容。</summary>
        internal abstract void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame);

        /// <summary>子类把客户区坐标（DIP）翻成命中对象。</summary>
        internal abstract ChartHit OnHitTest(Point dip);

        /// <summary>子类给出这个命中对象在提示框里的行（首项一般是标题）。</summary>
        internal abstract List<ChartTipRow> OnBuildTipRows(ChartHit hit);

        #endregion

        #region 交互

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ChartHit hit = OnHitTest(e.GetPosition(this));
            if (!SameHit(hit, _hover))
            {
                _hover = hit;
                RaiseHover(hit);
            }

            if (!EnableToolTip || !IsEnabled)
            {
                CloseTip();
                return;
            }

            List<ChartTipRow> rows = hit.HasTarget ? OnBuildTipRows(hit) : null;
            if (rows == null || rows.Count == 0)
            {
                CloseTip();
                return;
            }

            ShowTip(rows, e.GetPosition(this));
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = ChartHit.None;
            RaiseHover(_hover);
            CloseTip();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();
            ChartHit hit = OnHitTest(e.GetPosition(this));
            if (!hit.HasTarget)
            {
                if (TryLegendHit(e.GetPosition(this)))
                {
                    e.Handled = true;
                    return;
                }

                return;
            }

            _selected = hit.PointIndex >= 0 ? hit.PointIndex : hit.ItemIndex;
            RaisePointClicked(hit);
            InvalidateVisual();
            e.Handled = true;
        }

        /// <summary>图例点击命中：命中就切可见性（子类可覆写来限制）。</summary>
        private bool TryLegendHit(Point dip)
        {
            if (!LegendShown)
            {
                return false;
            }

            for (int i = 0; i < _legendSlots.Count; i++)
            {
                if (_legendSlots[i].Bounds.Contains(dip))
                {
                    return ToggleSeries(_legendSlots[i].SeriesIndex);
                }
            }

            return false;
        }

        /// <summary>切换某条序列的可见性；<see cref="LegendItemClicked" /> 可否决。</summary>
        protected internal bool ToggleSeries(int index)
        {
            List<ChartData> data = Data;
            if (index < 0 || index >= data.Count || data[index].Owner == null)
            {
                return false;
            }

            var args = new FluentChartLegendEventArgs(data[index].Owner, index, !data[index].Visible);
            EventHandler<FluentChartLegendEventArgs> handler = LegendItemClicked;
            if (handler != null)
            {
                handler(this, args);
            }

            if (args.Cancel)
            {
                return true;
            }

            bool before = data[index].Visible;
            data[index].Owner.Visible = args.NextVisible;
            _dataDirty = true;
            InvalidateChart();
            if (before != args.NextVisible)
            {
                RaiseSeriesVisibility(data[index].Owner, index, args.NextVisible);
            }

            return true;
        }

        /// <summary>按序列下标设置可见性（宿主自己接图例时用）。</summary>
        public void SetSeriesVisible(int index, bool visible)
        {
            List<ChartData> data = Data;
            if (index < 0 || index >= data.Count || data[index].Owner == null)
            {
                return;
            }

            if (data[index].Visible == visible)
            {
                return;
            }

            data[index].Owner.Visible = visible;
            _dataDirty = true;
            InvalidateChart();
            RaiseSeriesVisibility(data[index].Owner, index, visible);
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            OnChartMouseWheel(e);
        }

        /// <summary>带缩放的图表覆写这里处理滚轮。</summary>
        protected internal virtual void OnChartMouseWheel(MouseWheelEventArgs e)
        {
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            List<ChartData> data = VisibleData;
            if (data.Count == 0)
            {
                return;
            }

            int max = MaxSelectableIndex(data[0]);
            if (max < 0)
            {
                return;
            }

            if (e.Key == Key.Escape)
            {
                CloseTip();
                e.Handled = true;
                return;
            }

            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.D0)
            {
                OnResetZoom();
                e.Handled = true;
                return;
            }

            int next = _selected;
            switch (e.Key)
            {
                case Key.Left:
                case Key.Up:
                    next = _selected < 0 ? 0 : Math.Max(0, _selected - 1);
                    break;
                case Key.Right:
                case Key.Down:
                    next = _selected < 0 ? 0 : Math.Min(max, _selected + 1);
                    break;
                case Key.Home:
                    next = 0;
                    break;
                case Key.End:
                    next = max;
                    break;
                case Key.Enter:
                case Key.Space:
                    if (_selected >= 0)
                    {
                        RaisePointClicked(SelectionHit(data, _selected));
                    }

                    e.Handled = true;
                    return;
                default:
                    return;
            }

            _selected = next;
            InvalidateVisual();
            e.Handled = true;
        }

        /// <summary>这条序列上能用方向键走到的最大下标；-1 表示不支持。</summary>
        internal virtual int MaxSelectableIndex(ChartData first)
        {
            return first.Values == null || first.Values.Length == 0 ? -1 : first.Values.Length - 1;
        }

        private ChartHit SelectionHit(List<ChartData> data, int index)
        {
            ChartHit hit = ChartHit.None;
            hit.SeriesIndex = data.Count > 0 ? Data.IndexOf(data[0]) : -1;
            hit.PointIndex = index;
            return hit;
        }

        /// <summary>键盘 Ctrl+0 请求复位缩放（不带缩放的图表无操作）。</summary>
        protected virtual void OnResetZoom()
        {
        }

        private static bool SameHit(ChartHit a, ChartHit b)
        {
            return a.SeriesIndex == b.SeriesIndex && a.PointIndex == b.PointIndex && a.ItemIndex == b.ItemIndex && a.LinkIndex == b.LinkIndex;
        }

        private void RaiseHover(ChartHit hit)
        {
            OnHoverChanged(hit);
            EventHandler<FluentChartPointEventArgs> handler = PointHoverChanged;
            if (handler != null)
            {
                handler(this, BuildArgs(hit));
            }
        }

        /// <summary>悬停目标变化（含移出）；扇区外移一类效果在这里起重绘。</summary>
        internal virtual void OnHoverChanged(ChartHit hit)
        {
        }

        private void RaisePointClicked(ChartHit hit)
        {
            EventHandler<FluentChartPointEventArgs> handler = PointClicked;
            if (handler != null)
            {
                handler(this, BuildArgs(hit));
            }
        }

        private FluentChartPointEventArgs BuildArgs(ChartHit hit)
        {
            var args = new FluentChartPointEventArgs();
            args.SeriesIndex = hit.SeriesIndex;
            args.PointIndex = hit.PointIndex;
            args.ItemIndex = hit.ItemIndex;
            args.LinkIndex = hit.LinkIndex;
            List<ChartData> data = Data;
            if (hit.SeriesIndex >= 0 && hit.SeriesIndex < data.Count)
            {
                ChartData item = data[hit.SeriesIndex];
                args.Series = item.Owner;
                args.Name = item.Name;
                if (hit.PointIndex >= 0 && hit.PointIndex < item.Values.Length)
                {
                    args.Value = item.Values[hit.PointIndex];
                    args.Label = hit.PointIndex < item.Labels.Length ? item.Labels[hit.PointIndex] : string.Empty;
                }
            }

            return args;
        }

        private void RaiseSeriesVisibility(FluentChartSeries series, int index, bool visible)
        {
            EventHandler<FluentChartSeriesEventArgs> handler = SeriesVisibilityChanged;
            if (handler != null)
            {
                var args = new FluentChartSeriesEventArgs();
                args.Series = series;
                args.SeriesIndex = index;
                args.Visible = visible;
                handler(this, args);
            }
        }

        /// <summary>命中对象（冒烟与宿主自定义交互用，DIP 坐标）。</summary>
        internal ChartHit HitTestFor(Point dip)
        {
            return OnHitTest(dip);
        }

        /// <summary>当前悬停对象。</summary>
        internal ChartHit HoverHit
        {
            get { return _hover; }
        }

        /// <summary>当前选中点下标（点击 / 键盘），-1 表示没有。</summary>
        internal int SelectedPoint
        {
            get { return _selected; }
        }

        /// <summary>已解析的绘图区矩形（布局完成后有效）。</summary>
        internal Rect PlotRect
        {
            get { return _frame.Plot; }
        }

        internal List<ChartData> PeekData()
        {
            return Data;
        }

        #endregion

        #region 提示框

        private void ShowTip(List<ChartTipRow> rows, Point cursor)
        {
            if (_tipPanel == null)
            {
                _tipPanel = new ChartTipPanel(this);
                _tip = new ToolTip
                {
                    Content = _tipPanel,
                    PlacementTarget = this,
                    Placement = PlacementMode.Relative,
                    StaysOpen = true,
                    Focusable = false,
                    HorizontalOffset = 0,
                    VerticalOffset = 0
                };
            }

            _tipPanel.Rows = rows;
            _tipPanel.InvalidateMeasure();
            _tipPanel.InvalidateVisual();
            _tipPanel.UpdateLayout();

            double offset = 12;
            double x = cursor.X + offset;
            double y = cursor.Y + offset;
            double tipWidth = _tipPanel.DesiredSize.Width;
            double tipHeight = _tipPanel.DesiredSize.Height;
            if (x + tipWidth > ActualWidth)
            {
                x = cursor.X - tipWidth - offset;
            }

            if (x < 0)
            {
                x = 0;
            }

            if (y + tipHeight > ActualHeight)
            {
                y = cursor.Y - tipHeight - offset;
            }

            if (y < 0)
            {
                y = 0;
            }

            _tip.HorizontalOffset = x;
            _tip.VerticalOffset = y;
            if (!_tip.IsOpen)
            {
                _tip.IsOpen = true;
            }
        }

        private void CloseTip()
        {
            if (_tip != null && _tip.IsOpen)
            {
                _tip.IsOpen = false;
            }
        }

        /// <summary>提示框当前内容；没弹出时为空。冒烟按它核对提示语义，导出图里不含提示框。</summary>
        internal List<ChartTipRow> PeekTipRows()
        {
            return _tipPanel == null ? null : _tipPanel.Rows;
        }

        /// <summary>把提示行画成一个自绘元素，交给 <see cref="ToolTip" /> 承载。</summary>
        private sealed class ChartTipPanel : FrameworkElement
        {
            private readonly FluentChart _owner;
            private const double Pad = 8;
            private const double LineGap = 3;
            private const double ChipSize = 8;
            private const double ChipGap = 6;

            public ChartTipPanel(FluentChart owner)
            {
                _owner = owner;
                ApplicationThemeManager.EnsureInstalled(this);
            }

            public List<ChartTipRow> Rows { get; set; }

            protected override Size MeasureOverride(Size availableSize)
            {
                double width = 0;
                double height = 0;
                List<ChartTipRow> rows = Rows;
                if (rows == null || rows.Count == 0)
                {
                    return new Size(0, 0);
                }

                FluentPalette palette = ApplicationThemeManager.Palette;
                for (int i = 0; i < rows.Count; i++)
                {
                    FormattedText ft = ChartDrawing.Text(this, rows[i].Text, FluentTypography.CaptionSize,
                        i == 0 ? FontWeights.SemiBold : FontWeights.Normal, palette.TextFillPrimary, 400);
                    double chip = rows[i].Chip == null ? 0 : ChipSize + ChipGap;
                    width = Math.Max(width, chip + ft.WidthIncludingTrailingWhitespace);
                    height += ft.Height + (i == 0 ? 0 : LineGap);
                }

                return new Size(width + Pad * 2, height + Pad * 2);
            }

            protected override void OnRender(DrawingContext drawingContext)
            {
                base.OnRender(drawingContext);
                using (FluentPainting.ClipToSelf(drawingContext, this))
                {
                    List<ChartTipRow> rows = Rows;
                    if (rows == null || rows.Count == 0)
                    {
                        return;
                    }

                    FluentPalette palette = ApplicationThemeManager.Palette;
                    double y = Pad;
                    for (int i = 0; i < rows.Count; i++)
                    {
                        FormattedText ft = ChartDrawing.Text(this, rows[i].Text, FluentTypography.CaptionSize,
                            i == 0 ? FontWeights.SemiBold : FontWeights.Normal, palette.TextFillPrimary, Math.Max(16, ActualWidth - Pad * 2));
                        double x = Pad;
                        if (rows[i].Chip != null)
                        {
                            drawingContext.DrawRectangle(rows[i].Chip, null, new Rect(x, y + (ft.Height - ChipSize) / 2, ChipSize, ChipSize));
                            x += ChipSize + ChipGap;
                        }

                        drawingContext.DrawText(ft, new Point(x, y));
                        y += ft.Height + LineGap;
                    }
                }
            }
        }

        #endregion

        #region 导出与摘要

        /// <summary>数据是否有任何可绘制内容（空态判定用）。</summary>
        protected internal bool HasData
        {
            get
            {
                List<ChartData> data = Data;
                for (int i = 0; i < data.Count; i++)
                {
                    if (data[i].Visible && data[i].HasValue)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// 离屏渲染成位图：按 96 DPI 画进一块临时画布，不含提示框与焦点框，动画取终态。
        /// <para>与控件当前尺寸无关，导出多大由入参决定。</para>
        /// </summary>
        /// <param name="width">宽度（DIP），夹 32..4096。</param>
        /// <param name="height">高度（DIP），夹 32..4096。</param>
        public virtual RenderTargetBitmap ToBitmap(int width, int height)
        {
            int w = width < 32 ? 32 : (width > 4096 ? 4096 : width);
            int h = height < 32 ? 32 : (height > 4096 ? 4096 : height);
            CloseTip();
            CompleteAnimation();

            var target = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                RenderInto(dc, w, h);
            }

            target.Render(visual);
            target.Freeze();
            return target;
        }

        /// <summary>在给定画布上按指定尺寸渲染一遍（不含系统焦点框）。</summary>
        internal void RenderInto(DrawingContext drawingContext, double width, double height)
        {
            ChartFrame frame = BuildFrame(width, height);
            _frame = frame;
            FluentPalette palette = ApplicationThemeManager.Palette;
            if (frame.Empty)
            {
                DrawEmpty(drawingContext, palette, frame);
                return;
            }

            if (frame.BackgroundBrush != null)
            {
                drawingContext.DrawRectangle(frame.BackgroundBrush, null, frame.Plot);
            }

            OnRenderChart(drawingContext, palette, frame);
            if (LegendShown)
            {
                DrawLegend(drawingContext, palette, frame);
            }

            DrawTitle(drawingContext, palette, frame);
        }

        /// <summary>把图表导出成 PNG 文件。路径非法时抛 <see cref="ArgumentException" />，不静默失败。</summary>
        /// <param name="path">目标文件名。</param>
        /// <param name="width">宽度（DIP）。</param>
        /// <param name="height">高度（DIP）。</param>
        public void SavePng(string path, int width, int height)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("导出路径不能为空。", "path");
            }

            string full;
            try
            {
                full = System.IO.Path.GetFullPath(path);
            }
            catch (Exception e)
            {
                throw new ArgumentException("导出路径非法：" + path, "path", e);
            }

            RenderTargetBitmap bitmap = ToBitmap(width, height);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (System.IO.Stream stream = System.IO.File.Create(full))
            {
                encoder.Save(stream);
            }
        }

        /// <summary>
        /// 交给 UIA 的控件类型。WPF 的 <see cref="AutomationControlType" /> 枚举没有 Chart / Meter / Pie
        /// （UIA 规范里有、WPF 未暴露），跨端契约里的映射落到这里就取最接近的可用值：Gauge 用 ProgressBar、
        /// Heatmap 用 Table，其余保持 Custom，摘要文本走 <see cref="GetAccessibleSummary" />。
        /// </summary>
        protected internal virtual AutomationControlType ChartAutomationControlType
        {
            get { return AutomationControlType.Custom; }
        }

        /// <summary>给读屏用的文字摘要；子类覆写以给出更有信息量的内容。</summary>
        public virtual string GetAccessibleSummary()
        {
            List<ChartData> data = VisibleData;
            if (data.Count == 0)
            {
                return UiText.Get("ChartEmpty");
            }

            int points = 0;
            for (int i = 0; i < data.Count; i++)
            {
                points += data[i].Values.Length;
            }

            double min = double.NaN;
            double max = double.NaN;
            string minLabel = string.Empty;
            string maxLabel = string.Empty;
            for (int i = 0; i < data.Count; i++)
            {
                ChartData item = data[i];
                for (int j = 0; j < item.Values.Length; j++)
                {
                    double v = item.Values[j];
                    if (!ChartScale.IsFinite(v))
                    {
                        continue;
                    }

                    if (!ChartScale.IsFinite(min) || v < min)
                    {
                        min = v;
                        minLabel = j < item.Labels.Length ? item.Labels[j] : string.Empty;
                    }

                    if (!ChartScale.IsFinite(max) || v > max)
                    {
                        max = v;
                        maxLabel = j < item.Labels.Length ? item.Labels[j] : string.Empty;
                    }
                }
            }

            return UiText.Format("ChartSummary", data.Count, points,
                ChartFormat.Value(max, AxisTickLabelFormat), maxLabel,
                ChartFormat.Value(min, AxisTickLabelFormat), minLabel);
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentChartAutomationPeer(this);
        }

        #endregion
    }

    /// <summary>
    /// 一次图表布局的结果：客户区、标题 / 图例占位之后的绘图区、动画进度。
    /// </summary>
    internal struct ChartFrame
    {
        /// <summary>客户区。</summary>
        public Rect Bounds;

        /// <summary>扣掉标题与图例之后的可用区，再交给各引擎扣轴。</summary>
        public Rect Plot;

        /// <summary>入场动画进度（0..1，已套缓动）。</summary>
        public double Progress;

        /// <summary>没有可画数据。</summary>
        public bool Empty;

        /// <summary>有序列（不一定可见）。</summary>
        public bool HasSeries;

        /// <summary>可见序列条数。</summary>
        public int VisibleSeriesCount;

        /// <summary>绘图区底色。</summary>
        public Brush BackgroundBrush;

        /// <summary>子类在 <c>OnMeasurePlot</c> 里回给基类的调试说明（不参与绘制）。</summary>
        public string PlotInsetInfo;
    }

    /// <summary>
    /// 一条序列解析完的数据。缺失点用 <see cref="double.NaN" /> 占位，槽位不会被抹掉。
    /// </summary>
    internal sealed class ChartData
    {
        public FluentChartSeries Owner;
        public int SourceIndex;
        public string Name;
        public string[] Labels;
        public double[] Values;
        public double[] XValues;
        public Brush Stroke;
        public Brush Fill;
        public FluentChartDash Dash;
        public FluentChartSymbol Symbol;
        public bool Visible;
        public int AxisId;
        public string StackGroup;

        /// <summary>上下界由叶子钉死（浮置区间），堆叠计算的 None 档不得清空。</summary>
        public bool RangesPinned;

        /// <summary>散点气泡的尺寸通道（叶子自填，可空）。</summary>
        public double[] Sizes;

        /// <summary>箱线统计通道（叶子自填，逐槽一个对象，可空）。</summary>
        public object[] Stats;

        /// <summary>堆叠下界（非堆叠时全 0）；由笛卡尔层在取域前写好。</summary>
        public double[] StackLow;

        /// <summary>堆叠上界（非堆叠时等于原值）。</summary>
        public double[] StackHigh;

        /// <summary>是否至少有一个有限值。</summary>
        public bool HasValue
        {
            get
            {
                if (Values == null)
                {
                    return false;
                }

                for (int i = 0; i < Values.Length; i++)
                {
                    if (ChartScale.IsFinite(Values[i]))
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }

    /// <summary>图例上的一项占位。</summary>
    internal struct LegendSlot
    {
        public int SeriesIndex;
        public Rect Bounds;
    }

    /// <summary>提示框的一行：可选色块 + 文本。</summary>
    internal sealed class ChartTipRow
    {
        public ChartTipRow(string text)
        {
            Text = text;
        }

        public ChartTipRow(string text, Brush chip)
        {
            Text = text;
            Chip = chip;
        }

        public string Text;
        public Brush Chip;
    }
}
