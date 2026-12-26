using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 柱状 / 条形图：竖横两向、并排分组、命名堆叠组、百分比堆叠、圆角外端、堆叠总量标签、
    /// 直方图分箱、浮置区间（甘特条）与象形柱。柱类不降采样，密度过高时按缩放窗口滚动。
    /// </summary>
    [ToolboxItem(true)]
    [Description("柱状/条形图表。")]
    public class FluentBarChart : FluentCartesianChart
    {
        private const double HitExpand = 2.0;
        private const double MinBarWidth = 2.0;
        private const int MaxBins = 200;

        private readonly List<BarSeg> _bars = new List<BarSeg>();
        private readonly List<BarColumn> _columns = new List<BarColumn>();

        private CartesianLayout _barsLayout;
        private double _barsProgress = -1;
        private bool _barsStacked;
        private int _overlapCount;

        #region 依赖属性

        /// <summary>柱子朝向。横向时类目轴在左、数值轴在下，堆叠方向 / 圆角端 / 总量标签位置全部镜像。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartOrientation.Vertical)]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation", typeof(FluentChartOrientation), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(FluentChartOrientation.Vertical,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartOrientation Orientation
        {
            get { return (FluentChartOrientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>多序列成组方式：<c>None</c> 并排、<c>Value</c> 堆叠、<c>Percent</c> 百分比堆叠（数值轴钉死 0..100）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartStackMode.None)]
        public static readonly DependencyProperty GroupModeProperty = DependencyProperty.Register(
            "GroupMode", typeof(FluentChartStackMode), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(FluentChartStackMode.None,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartStackMode GroupMode
        {
            get { return (FluentChartStackMode)GetValue(GroupModeProperty); }
            set { SetValue(GroupModeProperty, value); }
        }

        /// <summary>柱宽占槽宽的比例，夹 0.1..1；并排时同槽各柱再等分这条带。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.6)]
        public static readonly DependencyProperty BarWidthRatioProperty = DependencyProperty.Register(
            "BarWidthRatio", typeof(double), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(0.6,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                null, CoerceWidthRatio));

        public double BarWidthRatio
        {
            get { return (double)GetValue(BarWidthRatioProperty); }
            set { SetValue(BarWidthRatioProperty, value); }
        }

        private static object CoerceWidthRatio(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.1, 1, 0.6);
        }

        /// <summary>并排分组内柱间距（DIP），夹 0..64。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2.0)]
        public static readonly DependencyProperty BarGapProperty = DependencyProperty.Register(
            "BarGap", typeof(double), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(2.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                null, CoerceGap));

        public double BarGap
        {
            get { return (double)GetValue(BarGapProperty); }
            set { SetValue(BarGapProperty, value); }
        }

        private static object CoerceGap(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 64, 2);
        }

        /// <summary>
        /// 柱端圆角半径。只圆远离基线的一端（从基线长出来的视觉）；给负值改为圆靠基线的一端，
        /// 半径取绝对值，绘制时再夹到短边一半。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(2.0)]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius", typeof(double), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender,
                null, CoerceCorner));

        public double CornerRadius
        {
            get { return (double)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private static object CoerceCorner(DependencyObject d, object baseValue)
        {
            double v = (double)baseValue;
            if (double.IsNaN(v) || double.IsInfinity(v))
            {
                return 2.0;
            }

            return v < -32 ? -32 : (v > 32 ? 32 : v);
        }

        /// <summary>堆叠柱顶端标该柱原始值总和（百分比堆叠下标归一前的真实和）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty StackTotalLabelProperty = DependencyProperty.Register(
            "StackTotalLabel", typeof(bool), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool StackTotalLabel
        {
            get { return (bool)GetValue(StackTotalLabelProperty); }
            set { SetValue(StackTotalLabelProperty, value); }
        }

        /// <summary>
        /// 直方图箱数。大于 0 进入直方图模式（忽略 <c>Series</c>，把 <c>ItemsSource</c> 的数值分箱）；
        /// 为 0 但 <c>HistogramBinRule</c> 不是 <c>Auto</c> 时也进入，箱数按规则自动。
        /// </summary>
        [Category("Data")]
        [DefaultValue(0)]
        public static readonly DependencyProperty HistogramBinsProperty = DependencyProperty.Register(
            "HistogramBins", typeof(int), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnHistoChanged, CoerceBins));

        public int HistogramBins
        {
            get { return (int)GetValue(HistogramBinsProperty); }
            set { SetValue(HistogramBinsProperty, value); }
        }

        private static object CoerceBins(DependencyObject d, object baseValue)
        {
            int v = (int)baseValue;
            return v < 0 ? 0 : (v > MaxBins ? MaxBins : v);
        }

        /// <summary>直方图自动箱数规则；与 <c>HistogramBins&gt;0</c> 同时给出时箱数以 <c>HistogramBins</c> 为准。</summary>
        [Category("Data")]
        [DefaultValue(FluentChartBinRule.Auto)]
        public static readonly DependencyProperty HistogramBinRuleProperty = DependencyProperty.Register(
            "HistogramBinRule", typeof(FluentChartBinRule), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(FluentChartBinRule.Auto,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnHistoChanged));

        public FluentChartBinRule HistogramBinRule
        {
            get { return (FluentChartBinRule)GetValue(HistogramBinRuleProperty); }
            set { SetValue(HistogramBinRuleProperty, value); }
        }

        /// <summary>浮置区间数据源（甘特条）；设置后 <c>Series</c> 与 <c>ValuePath</c> 忽略，值域取每条的起..止。</summary>
        [Category("Data")]
        public static readonly DependencyProperty RangeItemsSourceProperty = DependencyProperty.Register(
            "RangeItemsSource", typeof(IEnumerable), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnRangeChanged));

        public IEnumerable RangeItemsSource
        {
            get { return (IEnumerable)GetValue(RangeItemsSourceProperty); }
            set { SetValue(RangeItemsSourceProperty, value); }
        }

        /// <summary>区间起点属性路径。</summary>
        [Category("Data")]
        [DefaultValue("")]
        public static readonly DependencyProperty StartPathProperty = DependencyProperty.Register(
            "StartPath", typeof(string), typeof(FluentBarChart),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender, OnRangeChanged));

        public string StartPath
        {
            get { return (string)GetValue(StartPathProperty); }
            set { SetValue(StartPathProperty, value); }
        }

        /// <summary>区间终点属性路径。</summary>
        [Category("Data")]
        [DefaultValue("")]
        public static readonly DependencyProperty EndPathProperty = DependencyProperty.Register(
            "EndPath", typeof(string), typeof(FluentBarChart),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender, OnRangeChanged));

        public string EndPath
        {
            get { return (string)GetValue(EndPathProperty); }
            set { SetValue(EndPathProperty, value); }
        }

        /// <summary>象形柱：柱体沿长度方向平铺该符号并裁到柱形；<c>None</c>（默认）画普通矩形。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSymbol.None)]
        public static readonly DependencyProperty SymbolKindProperty = DependencyProperty.Register(
            "SymbolKind", typeof(FluentChartSymbol), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(FluentChartSymbol.None, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartSymbol SymbolKind
        {
            get { return (FluentChartSymbol)GetValue(SymbolKindProperty); }
            set { SetValue(SymbolKindProperty, value); }
        }

        /// <summary>象形柱符号直径相对柱宽的比例，夹 0.2..3。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1.0)]
        public static readonly DependencyProperty SymbolSizeRatioProperty = DependencyProperty.Register(
            "SymbolSizeRatio", typeof(double), typeof(FluentBarChart),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceSymbolRatio));

        public double SymbolSizeRatio
        {
            get { return (double)GetValue(SymbolSizeRatioProperty); }
            set { SetValue(SymbolSizeRatioProperty, value); }
        }

        private static object CoerceSymbolRatio(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.2, 3, 1);
        }

        private static void OnHistoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentBarChart)d).RefreshData();
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentBarChart)d).RefreshData();
        }

        #endregion

        #region 基类口径

        protected internal override bool CategoriesOnY
        {
            get { return Orientation == FluentChartOrientation.Horizontal; }
        }

        protected internal override FluentChartStackMode StackModeCore
        {
            get { return GroupMode; }
        }

        /// <summary>普通柱基线必须可见；浮置区间从起点起画，不钉零。</summary>
        protected internal override bool RequiresZeroBase
        {
            get { return RangeItemsSource == null; }
        }

        /// <summary>区间模式逐条报「起 ~ 止」，不走槽位聚合值行。</summary>
        protected internal override bool UseSlotTip
        {
            get { return RangeItemsSource == null; }
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            CartesianLayout layout = Layout;
            return layout == null ? -1 : layout.LastSlot;
        }

        #endregion

        #region 数据变换（直方图 / 区间）

        private bool HistogramActive
        {
            get { return HistogramBins > 0 || HistogramBinRule != FluentChartBinRule.Auto; }
        }

        internal override void OnDataRebuilt(List<ChartData> data)
        {
            if (RangeItemsSource != null)
            {
                BuildRangeSeries(data);
                return;
            }

            if (HistogramActive)
            {
                BuildHistogram(data);
            }
        }

        private void BuildRangeSeries(List<ChartData> data)
        {
            var starts = new List<double>();
            var ends = new List<double>();
            var labels = new List<string>();
            foreach (object item in RangeItemsSource)
            {
                double start;
                double end;
                if (!TryRead(item, StartPath, out start) || !TryRead(item, EndPath, out end))
                {
                    start = double.NaN;
                    end = double.NaN;
                }

                starts.Add(start);
                ends.Add(end);
                labels.Add(ReadLabel(item));
            }

            var series = new ChartData();
            series.SourceIndex = 0;
            series.Name = UiText.Get("ChartRange");
            series.Visible = true;
            series.Dash = FluentChartDash.Solid;
            series.Symbol = FluentChartSymbol.Default;
            series.Labels = labels.ToArray();
            series.Values = ends.ToArray();
            series.XValues = starts.ToArray();
            series.StackLow = starts.ToArray();
            series.StackHigh = ends.ToArray();
            series.RangesPinned = true;
            data.Clear();
            data.Add(series);
        }

        private void BuildHistogram(List<ChartData> data)
        {
            var values = new List<double>();
            IEnumerable source = ItemsSource;
            if (source != null)
            {
                foreach (object item in source)
                {
                    double v;
                    if (TryRead(item, ValuePath, out v) && ChartScale.IsFinite(v))
                    {
                        values.Add(v);
                    }
                }
            }

            data.Clear();
            if (values.Count == 0)
            {
                return;
            }

            values.Sort();
            double min = values[0];
            double max = values[values.Count - 1];
            int bins = HistogramBins > 0 ? HistogramBins : AutoBinCount(values, HistogramBinRule);
            if (bins < 1)
            {
                bins = 1;
            }

            if (bins > MaxBins)
            {
                bins = MaxBins;
            }

            var counts = new double[bins];
            var labels = new string[bins];
            double span = max - min;
            for (int i = 0; i < bins; i++)
            {
                double lo0 = span <= 0 ? min : min + span * i / bins;
                double hi0 = span <= 0 ? max : min + span * (i + 1) / bins;
                labels[i] = ChartFormat.Value(lo0, AxisTickLabelFormat) + " ~ " + ChartFormat.Value(hi0, AxisTickLabelFormat);
            }

            foreach (double v in values)
            {
                int idx = span <= 0 ? 0 : (int)Math.Floor((v - min) / span * bins);
                if (idx >= bins)
                {
                    idx = bins - 1;
                }

                if (idx < 0)
                {
                    idx = 0;
                }

                counts[idx]++;
            }

            var mids = new double[bins];
            for (int i = 0; i < bins; i++)
            {
                mids[i] = span <= 0 ? min : min + span * (i + 0.5) / bins;
            }

            var series = new ChartData();
            series.SourceIndex = 0;
            series.Name = UiText.Get("ChartHistogram");
            series.Visible = true;
            series.Dash = FluentChartDash.Solid;
            series.Symbol = FluentChartSymbol.Default;
            series.Labels = labels;
            series.Values = counts;
            series.XValues = mids;
            data.Add(series);
        }

        private static int AutoBinCount(List<double> sorted, FluentChartBinRule rule)
        {
            int n = sorted.Count;
            if (n < 2)
            {
                return 1;
            }

            int sturges = (int)Math.Ceiling(Math.Log(n, 2)) + 1;
            if (rule == FluentChartBinRule.Sturges)
            {
                return sturges;
            }

            double q1 = ChartMath.Percentile(sorted.ToArray(), 0.25);
            double q3 = ChartMath.Percentile(sorted.ToArray(), 0.75);
            double iqr = q3 - q1;
            double range = sorted[n - 1] - sorted[0];
            double h = 2 * iqr / Math.Pow(n, 1.0 / 3.0);
            if (rule == FluentChartBinRule.FreedmanDiaconis || !(h > 0) || !(range > 0))
            {
                return !(h > 0) || !(range > 0) ? sturges : Math.Max(1, (int)Math.Ceiling(range / h));
            }

            // Auto：FD 优先，退化（IQR=0）落 Sturges
            return h > 0 && range > 0 ? Math.Max(1, (int)Math.Ceiling(range / h)) : sturges;
        }

        private static bool TryRead(object item, string path, out double value)
        {
            value = double.NaN;
            object raw = string.IsNullOrEmpty(path) ? item : FluentListBinding.ReadValue(item, path);
            if (raw == null)
            {
                return false;
            }

            if (raw is string)
            {
                return double.TryParse((string)raw, NumberStyles.Any, CultureInfo.CurrentCulture, out value);
            }

            try
            {
                value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private string ReadLabel(object item)
        {
            if (!string.IsNullOrEmpty(LabelPath))
            {
                object raw = FluentListBinding.ReadValue(item, LabelPath);
                return raw == null ? string.Empty : raw.ToString();
            }

            if (item != null && !(item is IConvertible && IsNumericish(item)))
            {
                return item.ToString();
            }

            return string.Empty;
        }

        private static bool IsNumericish(object item)
        {
            return item is double || item is float || item is int || item is long || item is short || item is byte
                || item is decimal || item is uint || item is ulong || item is ushort || item is sbyte;
        }

        #endregion

        #region 柱几何

        private sealed class BarSeg
        {
            public int SeriesIndex;
            public int Slot;
            public Rect Bounds;
            public double BasePx;
            public double TipPx;
            public Brush Fill;
        }

        private sealed class BarColumn
        {
            public int Slot;
            public double CrossCenter;
            public double TipPx;
            public double TipWeight;
            public double Sum;
            public bool Has;
        }

        /// <summary>可见序列的分组列数：并排每条一列；堆叠按有效组（空组名自成一列）。</summary>
        private int ColumnCount()
        {
            List<ChartData> visible = VisibleData;
            if (GroupMode == FluentChartStackMode.None)
            {
                return visible.Count;
            }

            var keys = new HashSet<string>();
            for (int i = 0; i < visible.Count; i++)
            {
                ChartData s = visible[i];
                keys.Add(string.IsNullOrEmpty(s.StackGroup) ? "#" + s.SourceIndex : s.StackGroup);
            }

            return Math.Max(1, keys.Count);
        }

        internal override Rect OnMeasurePlot(Rect box, List<ChartData> data, int visibleCount, ChartFrame frame, out string insetInfo)
        {
            Rect plot = base.OnMeasurePlot(box, data, visibleCount, frame, out insetInfo);
            UpdateOverlap();
            return plot;
        }

        /// <summary>槽带太窄放不下分柱时整组重叠，图例尾部标 ×N；结果变了补一次 measure 让图例带宽跟上来。</summary>
        private void UpdateOverlap()
        {
            CartesianLayout layout = Layout;
            int next = 0;
            if (layout != null && layout.Band > 0 && !layout.NumericX && layout.CategoryCount > 0)
            {
                int n = ColumnCount();
                double group = layout.Band * BarWidthRatio;
                double sub = (group - Math.Max(0, n - 1) * BarGap) / Math.Max(1, n);
                if (sub < MinBarWidth)
                {
                    next = n;
                }
            }

            if (next != _overlapCount)
            {
                _overlapCount = next;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }

        internal override string LegendLabel(ChartData item)
        {
            return _overlapCount > 1 ? item.Name + " ×" + _overlapCount.ToString(CultureInfo.CurrentCulture) : item.Name;
        }

        private void BuildBars(CartesianLayout layout, double progress)
        {
            _bars.Clear();
            _columns.Clear();
            _barsLayout = layout;
            _barsProgress = progress;
            if (layout == null || layout.Plot == Rect.Empty || layout.Y == null || layout.NumericX
                || layout.CategoryCount <= 0 || layout.Band <= 0)
            {
                return;
            }

            _barsStacked = layout.Stacked;
            bool horizontal = layout.Horizontal;
            List<ChartData> all = Data;
            int n = ColumnCount();
            double groupExtent = layout.Band * BarWidthRatio;
            double gap = BarGap;
            bool overlap = _overlapCount > 1;
            double subW = overlap ? groupExtent : (groupExtent - Math.Max(0, n - 1) * gap) / Math.Max(1, n);

            // 序列 → 列号：并排按出现序；堆叠按有效组
            var columnOf = new int[all.Count];
            var keys = new List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                if (!all[i].Visible)
                {
                    columnOf[i] = -1;
                    continue;
                }

                string key = GroupMode == FluentChartStackMode.None
                    ? "#" + i
                    : (string.IsNullOrEmpty(all[i].StackGroup) ? "#" + all[i].SourceIndex : all[i].StackGroup);
                int c = keys.IndexOf(key);
                if (c < 0)
                {
                    c = keys.Count;
                    keys.Add(key);
                }

                columnOf[i] = c;
            }

            var columns = new BarColumn[keys.Count];
            for (int slot = layout.FirstSlot; slot <= layout.LastSlot; slot++)
            {
                double slotCenter = horizontal ? layout.SlotCenterY(slot, layout) : layout.SlotCenterX(slot, layout);
                for (int c = 0; c < keys.Count; c++)
                {
                    double crossCenter = overlap
                        ? slotCenter
                        : slotCenter - groupExtent / 2 + subW / 2 + c * (subW + gap);
                    var col = new BarColumn();
                    col.Slot = slot;
                    col.CrossCenter = crossCenter;
                    columns[c] = col;
                    _columns.Add(col);
                }

                for (int i = 0; i < all.Count; i++)
                {
                    ChartData series = all[i];
                    if (!series.Visible || columnOf[i] < 0 || series.Values == null || slot >= series.Values.Length)
                    {
                        continue;
                    }

                    double lo;
                    double hi;
                    if (series.RangesPinned)
                    {
                        if (series.StackLow == null || series.StackHigh == null
                            || slot >= series.StackLow.Length || slot >= series.StackHigh.Length)
                        {
                            continue;
                        }

                        lo = series.StackLow[slot];
                        hi = series.StackHigh[slot];
                        if (ChartScale.IsFinite(lo) && ChartScale.IsFinite(hi))
                        {
                            hi = lo + (hi - lo) * progress;
                        }
                    }
                    else if (layout.Stacked && series.StackLow != null && series.StackHigh != null
                             && slot < series.StackLow.Length && slot < series.StackHigh.Length)
                    {
                        lo = series.StackLow[slot] * progress;
                        hi = series.StackHigh[slot] * progress;
                    }
                    else
                    {
                        lo = 0;
                        hi = series.Values[slot] * progress;
                    }

                    if (!ChartScale.IsFinite(lo) || !ChartScale.IsFinite(hi) || lo == hi)
                    {
                        continue;
                    }

                    ChartScale scale = series.AxisId == 1 && layout.Y2 != null ? layout.Y2 : layout.Y;
                    double basePx = horizontal ? layout.ValueToX(lo, scale, layout.Plot) : layout.ValueToY(lo, scale, layout.Plot);
                    double tipPx = horizontal ? layout.ValueToX(hi, scale, layout.Plot) : layout.ValueToY(hi, scale, layout.Plot);

                    var seg = new BarSeg();
                    seg.SeriesIndex = i;
                    seg.Slot = slot;
                    seg.BasePx = basePx;
                    seg.TipPx = tipPx;
                    seg.Fill = series.Fill ?? ChartDrawing.Brush(SeriesColor(i));
                    double crossCenter = columns[columnOf[i]].CrossCenter;
                    Rect bounds;
                    if (horizontal)
                    {
                        double x0 = Math.Min(basePx, tipPx);
                        double x1 = Math.Max(basePx, tipPx);
                        bounds = new Rect(x0, crossCenter - subW / 2, x1 - x0, subW);
                    }
                    else
                    {
                        double y0 = Math.Min(basePx, tipPx);
                        double y1 = Math.Max(basePx, tipPx);
                        bounds = new Rect(crossCenter - subW / 2, y0, subW, y1 - y0);
                    }

                    bounds.Intersect(layout.Plot);
                    if (bounds.Width < 0.1 || bounds.Height < 0.1)
                    {
                        continue;
                    }

                    seg.Bounds = bounds;
                    _bars.Add(seg);

                    BarColumn col = columns[columnOf[i]];
                    double raw = series.Values[slot];
                    if (ChartScale.IsFinite(raw))
                    {
                        if (!col.Has || Math.Abs(hi) >= Math.Abs(col.TipWeight))
                        {
                            col.TipWeight = hi;
                            col.TipPx = tipPx;
                        }

                        col.Sum += raw;
                        col.Has = true;
                    }
                }
            }
        }

        private Geometry BarGeometry(BarSeg seg, bool horizontal)
        {
            double radius = Math.Abs(CornerRadius);
            bool roundTip = CornerRadius >= 0;
            bool tipAtMaxEdge = seg.TipPx >= seg.BasePx;
            if (radius <= 0)
            {
                return ChartMath.RoundRect(seg.Bounds, 0);
            }

            if (horizontal)
            {
                // 横条圆左右端：tipAtMaxEdge=右端是柱头
                bool roundRight = tipAtMaxEdge ? roundTip : !roundTip;
                return RoundSides(seg.Bounds, radius, !roundRight, roundRight);
            }

            // 纵条：值大在上（像素 y 小），tipAtMaxEdge=柱头在下端
            bool roundTop = tipAtMaxEdge ? !roundTip : roundTip;
            return ChartMath.RoundRectEnds(seg.Bounds, radius, roundTop, !roundTop);
        }

        /// <summary>只圆左右端的矩形（横向柱专用，镜像 <c>RoundRectEnds</c> 的语义）。</summary>
        private static Geometry RoundSides(Rect b, double radius, bool roundLeft, bool roundRight)
        {
            double max = Math.Min(b.Width, b.Height) / 2;
            double r = radius > max ? max : radius;
            if (r <= 0 || (roundLeft && roundRight))
            {
                return ChartMath.RoundRect(b, r);
            }

            var figure = new PathFigure { IsClosed = true, IsFilled = true };
            double x = b.Left;
            double y = b.Top;
            double w = b.Width;
            double h = b.Height;
            if (roundLeft)
            {
                figure.StartPoint = new Point(x + w, y);
                figure.Segments.Add(new LineSegment(new Point(x + r, y), true));
                figure.Segments.Add(new ArcSegment(new Point(x, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(x, y + h - r), true));
                figure.Segments.Add(new ArcSegment(new Point(x + r, y + h), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(x + w, y + h), true));
            }
            else
            {
                figure.StartPoint = new Point(x, y);
                figure.Segments.Add(new LineSegment(new Point(x + w - r, y), true));
                figure.Segments.Add(new ArcSegment(new Point(x + w, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(x + w, y + h - r), true));
                figure.Segments.Add(new ArcSegment(new Point(x + w - r, y + h), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(x, y + h), true));
            }

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            geometry.Freeze();
            return geometry;
        }

        private void DrawPictorial(DrawingContext dc, BarSeg seg, bool horizontal, FluentChartSymbol symbol)
        {
            double cross = horizontal ? seg.Bounds.Height : seg.Bounds.Width;
            double along = horizontal ? seg.Bounds.Width : seg.Bounds.Height;
            double g = cross * SymbolSizeRatio;
            if (g < 1)
            {
                g = 1;
            }

            dc.PushClip(new RectangleGeometry(seg.Bounds));
            Brush brush = seg.Fill;
            double crossCenter = horizontal ? seg.Bounds.Y + seg.Bounds.Height / 2 : seg.Bounds.X + seg.Bounds.Width / 2;
            int steps = (int)Math.Ceiling(along / g);
            double dir = seg.TipPx >= seg.BasePx ? 1 : -1;
            for (int i = 0; i < steps; i++)
            {
                double center = seg.BasePx + dir * (i + 0.5) * g;
                if (dir > 0 ? center > Math.Max(seg.BasePx, seg.TipPx) : center < Math.Min(seg.BasePx, seg.TipPx))
                {
                    center = Math.Max(seg.BasePx, seg.TipPx);
                }

                Point pt = horizontal ? new Point(center, crossCenter) : new Point(crossCenter, center);
                dc.DrawGeometry(brush, null, ChartMath.Symbol(symbol, pt, g / 2));
            }

            dc.Pop();
        }

        #endregion

        #region 绘制 / 命中 / 提示

        internal override void OnRenderSeries(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
            double progress = ChartMath.Bound(layout.Progress, 0.001, 1, 1);
            BuildBars(layout, progress);
            if (_bars.Count == 0)
            {
                return;
            }

            bool horizontal = layout.Horizontal;
            drawingContext.PushClip(new RectangleGeometry(layout.Plot));
            FluentChartSymbol pictorial = SymbolKind;
            bool glyph = pictorial != FluentChartSymbol.None && pictorial != FluentChartSymbol.Default;
            for (int i = 0; i < _bars.Count; i++)
            {
                BarSeg seg = _bars[i];
                if (glyph)
                {
                    DrawPictorial(drawingContext, seg, horizontal, pictorial);
                }
                else
                {
                    drawingContext.DrawGeometry(seg.Fill, null, BarGeometry(seg, horizontal));
                }
            }

            drawingContext.Pop();
        }

        internal override void OnDrawOverlay(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
            if (!StackTotalLabel || GroupMode == FluentChartStackMode.None || !_barsStacked || layout.Plot == Rect.Empty)
            {
                return;
            }

            bool horizontal = layout.Horizontal;
            for (int i = 0; i < _columns.Count; i++)
            {
                BarColumn col = _columns[i];
                if (!col.Has)
                {
                    continue;
                }

                FormattedText ft = ChartDrawing.Text(this, ChartFormat.Value(col.Sum, AxisTickLabelFormat),
                    FluentTypography.CaptionSize, FontWeights.SemiBold, palette.TextFillSecondary, 240);
                double x;
                double y;
                if (horizontal)
                {
                    x = col.TipPx + 4;
                    if (x + ft.Width > layout.Plot.Right)
                    {
                        // 柱梢顶到绘图区右缘时外侧放不下：压回柱内改用反色，别让灰字糊在深色柱上看不见
                        x = Math.Max(layout.Plot.Left + 2, col.TipPx - ft.Width - 4);
                        ft = ChartDrawing.Text(this, ChartFormat.Value(col.Sum, AxisTickLabelFormat),
                            FluentTypography.CaptionSize, FontWeights.SemiBold, palette.CardBackgroundFillDefault, 240);
                    }

                    y = col.CrossCenter - ft.Height / 2;
                }
                else
                {
                    x = col.CrossCenter - ft.Width / 2;
                    if (x < 1)
                    {
                        x = 1;
                    }

                    y = col.TipPx - ft.Height - 3;
                    if (y < layout.Plot.Top - 14)
                    {
                        y = layout.Plot.Top - 14;
                    }
                }

                drawingContext.DrawText(ft, new Point(x, y));
            }
        }

        internal override ChartHit OnSeriesHitTest(Point dip, CartesianLayout layout)
        {
            double progress = ChartMath.Bound(layout.Progress, 0.001, 1, 1);
            if (!ReferenceEquals(_barsLayout, layout) || Math.Abs(_barsProgress - progress) > 0.001)
            {
                BuildBars(layout, progress);
            }

            int slot = layout.Horizontal ? layout.SlotAtY(dip.Y) : layout.SlotAtX(dip.X);
            if (slot < 0)
            {
                return ChartHit.None;
            }

            for (int i = _bars.Count - 1; i >= 0; i--)
            {
                BarSeg seg = _bars[i];
                if (seg.Slot != slot)
                {
                    continue;
                }

                Rect hitRect = new Rect(seg.Bounds.X - HitExpand, seg.Bounds.Y - HitExpand,
                    seg.Bounds.Width + HitExpand * 2, seg.Bounds.Height + HitExpand * 2);
                if (hitRect.Contains(dip))
                {
                    var hit = ChartHit.None;
                    hit.SeriesIndex = seg.SeriesIndex;
                    hit.PointIndex = slot;
                    return hit;
                }
            }

            return ChartHit.None;
        }

        internal override List<ChartTipRow> BuildItemTip(ChartHit hit)
        {
            if (RangeItemsSource == null || hit.PointIndex < 0 || hit.SeriesIndex < 0)
            {
                return null;
            }

            List<ChartData> all = Data;
            if (hit.SeriesIndex >= all.Count)
            {
                return null;
            }

            ChartData series = all[hit.SeriesIndex];
            int slot = hit.PointIndex;
            CartesianLayout layout = Layout;
            string title = layout != null && layout.Labels != null && slot < layout.Labels.Count
                ? layout.Labels[slot]
                : (slot + 1).ToString(CultureInfo.CurrentCulture);
            var rows = new List<ChartTipRow>();
            rows.Add(new ChartTipRow(string.IsNullOrEmpty(title) ? series.Name : title));
            double start = series.StackLow != null && slot < series.StackLow.Length ? series.StackLow[slot] : double.NaN;
            double end = series.StackHigh != null && slot < series.StackHigh.Length ? series.StackHigh[slot] : double.NaN;
            string text = ChartFormat.Value(start, AxisTickLabelFormat) + " ~ " + ChartFormat.Value(end, AxisTickLabelFormat);
            rows.Add(new ChartTipRow(series.Name + "  " + text, ChartDrawing.Brush(SeriesColor(hit.SeriesIndex))));
            return rows;
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                string mode = GroupMode == FluentChartStackMode.None ? "group"
                    : GroupMode == FluentChartStackMode.Value ? "stack" : "percent";
                return base.DebugLayoutInfo + " bar=" + mode + (Orientation == FluentChartOrientation.Horizontal ? "/h" : "/v")
                    + (_overlapCount > 1 ? " x" + _overlapCount.ToString(CultureInfo.InvariantCulture) : string.Empty);
            }
        }

        #endregion
    }
}
