using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 箱线图：每个槽位给一组原始数值即可，统计量（五数概括、Tukey 1.5×IQR 须、离群点、均值）
    /// 由控件现算；序列给 <see cref="FluentChartBoxSeries" /> 并填好路径时直接采用预统计量。
    /// 箱线不降采样。
    /// </summary>
    [ToolboxItem(true)]
    [Description("箱线图。")]
    public class FluentBoxplotChart : FluentCartesianChart
    {
        private const double MeanRadius = 4.0;
        private const double HitExpand = 2.0;

        private readonly List<BoxRect> _hits = new List<BoxRect>();
        private CartesianLayout _hitsLayout;

        #region 依赖属性

        /// <summary>预统计量箱线序列（给 <c>FirstQuartilePath</c> / <c>MedianPath</c> / <c>ThirdQuartilePath</c> 即按预统计量画）；
        /// 不给时 <c>Series</c> / <c>ItemsSource</c> 每个槽位放一组原始数值由控件现算。</summary>
        [Category("Data")]
        public static readonly DependencyProperty BoxSeriesProperty = DependencyProperty.Register(
            "BoxSeries", typeof(FluentChartBoxSeries), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnBoxSeriesChanged));

        public FluentChartBoxSeries BoxSeries
        {
            get { return (FluentChartBoxSeries)GetValue(BoxSeriesProperty); }
            set { SetValue(BoxSeriesProperty, value); }
        }

        private static void OnBoxSeriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentBoxplotChart chart = (FluentBoxplotChart)d;
            FluentChartBoxSeries old = e.OldValue as FluentChartBoxSeries;
            FluentChartBoxSeries now = e.NewValue as FluentChartBoxSeries;
            if (old != null)
            {
                old.Changed -= chart.OnSeriesChangedHandler;
            }

            if (now != null)
            {
                now.Changed += chart.OnSeriesChangedHandler;
            }

            chart.RefreshData();
        }

        private void OnSeriesChangedHandler(object sender, EventArgs e)
        {
            RefreshData();
        }

        /// <summary>Tukey 围栏倍数，夹 0..3（0 = 须线收成四分位间距）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1.5)]
        public static readonly DependencyProperty WhiskerRatioProperty = DependencyProperty.Register(
            "WhiskerRatio", typeof(double), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(1.5, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceWhiskerRatio));

        public double WhiskerRatio
        {
            get { return (double)GetValue(WhiskerRatioProperty); }
            set { SetValue(WhiskerRatioProperty, value); }
        }

        private static object CoerceWhiskerRatio(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 3, 1.5);
        }

        /// <summary>四分位口径：Inclusive = type-7 线性插值（numpy 默认），Exclusive = Tukey 合页。</summary>
        [Category("Data")]
        [DefaultValue(FluentChartQuartileMethod.Inclusive)]
        public static readonly DependencyProperty QuartileMethodProperty = DependencyProperty.Register(
            "QuartileMethod", typeof(FluentChartQuartileMethod), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(FluentChartQuartileMethod.Inclusive,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnQuartileMethodChanged));

        public FluentChartQuartileMethod QuartileMethod
        {
            get { return (FluentChartQuartileMethod)GetValue(QuartileMethodProperty); }
            set { SetValue(QuartileMethodProperty, value); }
        }

        private static void OnQuartileMethodChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentBoxplotChart)d).RefreshData();
        }

        /// <summary>箱体宽度占槽宽的比例，夹 0.1..1。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.6)]
        public static readonly DependencyProperty BoxWidthRatioProperty = DependencyProperty.Register(
            "BoxWidthRatio", typeof(double), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(0.6, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceWidthRatio));

        public double BoxWidthRatio
        {
            get { return (double)GetValue(BoxWidthRatioProperty); }
            set { SetValue(BoxWidthRatioProperty, value); }
        }

        private static object CoerceWidthRatio(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.1, 1, 0.6);
        }

        /// <summary>须帽宽度相对箱宽的比例，夹 0.1..1。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.5)]
        public static readonly DependencyProperty CapWidthRatioProperty = DependencyProperty.Register(
            "CapWidthRatio", typeof(double), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(0.5, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceCapRatio));

        public double CapWidthRatio
        {
            get { return (double)GetValue(CapWidthRatioProperty); }
            set { SetValue(CapWidthRatioProperty, value); }
        }

        private static object CoerceCapRatio(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.1, 1, 0.5);
        }

        /// <summary>是否画离群点（围栏之外）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowOutliersProperty = DependencyProperty.Register(
            "ShowOutliers", typeof(bool), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowOutliers
        {
            get { return (bool)GetValue(ShowOutliersProperty); }
            set { SetValue(ShowOutliersProperty, value); }
        }

        /// <summary>离群点圆点半径（DIP），夹 0.5..16。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2.5)]
        public static readonly DependencyProperty OutlierRadiusProperty = DependencyProperty.Register(
            "OutlierRadius", typeof(double), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(2.5, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceOutlierRadius));

        public double OutlierRadius
        {
            get { return (double)GetValue(OutlierRadiusProperty); }
            set { SetValue(OutlierRadiusProperty, value); }
        }

        private static object CoerceOutlierRadius(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.5, 16, 2.5);
        }

        /// <summary>是否画均值菱形。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty MeanMarkerProperty = DependencyProperty.Register(
            "MeanMarker", typeof(bool), typeof(FluentBoxplotChart),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool MeanMarker
        {
            get { return (bool)GetValue(MeanMarkerProperty); }
            set { SetValue(MeanMarkerProperty, value); }
        }

        #endregion

        /// <summary>一条箱线的统计量（像素无关，值域坐标）。</summary>
        internal sealed class BoxStat
        {
            public bool Valid;
            public double WhiskLo;
            public double Q1;
            public double Median;
            public double Q3;
            public double WhiskHi;
            public double Mean;
            public double[] Outliers = new double[0];
        }

        private struct BoxRect
        {
            public int SeriesIndex;
            public int Slot;
            public Rect Bounds;
        }

        protected internal override bool UseSlotTip
        {
            get { return false; }
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            CartesianLayout layout = Layout;
            return layout == null ? -1 : layout.LastSlot;
        }

        internal override void OnDataRebuilt(List<ChartData> data)
        {
            if (BoxSeries != null && BoxSeries.ItemsSource != null)
            {
                var built = new ChartData();
                built.Owner = BoxSeries;
                built.SourceIndex = 0;
                built.Name = string.IsNullOrEmpty(BoxSeries.Name) ? UiText.Format("ChartSeriesFallback", 1) : BoxSeries.Name;
                built.Visible = BoxSeries.Visible;
                var labels = new List<string>();
                foreach (object item in BoxSeries.ItemsSource)
                {
                    object raw = string.IsNullOrEmpty(BoxSeries.LabelPath) ? null : FluentListBinding.ReadValue(item, BoxSeries.LabelPath);
                    labels.Add(raw == null ? string.Empty : raw.ToString());
                }

                built.Labels = labels.ToArray();
                data.Clear();
                data.Add(built);
            }

            for (int i = 0; i < data.Count; i++)
            {
                ChartData series = data[i];
                IEnumerable source = series.Owner != null ? series.Owner.ItemsSource : ItemsSource;
                if (source == null)
                {
                    continue;
                }

                FluentChartBoxSeries box = series.Owner as FluentChartBoxSeries;
                bool precomputed = box != null && HasAnyStatPath(box);
                var stats = new List<BoxStat>();
                var lows = new List<double>();
                var highs = new List<double>();
                var meds = new List<double>();
                foreach (object item in source)
                {
                    BoxStat stat = precomputed ? ReadStat(box, item) : ComputeStat(item, series.Owner == null ? ValuePath : series.Owner.ValuePath);
                    if (!stat.Valid && precomputed)
                    {
                        // 同一序列允许混合：这条没给预统计量就退回按 ValuePath 现算，别让槽位整个消失
                        stat = ComputeStat(item, series.Owner == null ? ValuePath : series.Owner.ValuePath);
                    }

                    stats.Add(stat);
                    lows.Add(stat.Valid ? Math.Min(stat.WhiskLo, stat.Outliers.Length > 0 ? stat.Outliers[0] : stat.WhiskLo) : double.NaN);
                    highs.Add(stat.Valid ? Math.Max(stat.WhiskHi, stat.Outliers.Length > 0 ? stat.Outliers[stat.Outliers.Length - 1] : stat.WhiskHi) : double.NaN);
                    meds.Add(stat.Valid ? stat.Median : double.NaN);
                }

                series.Stats = stats.ToArray();
                series.Values = meds.ToArray();
                series.XValues = new double[0];
                series.StackLow = lows.ToArray();
                series.StackHigh = highs.ToArray();
                series.RangesPinned = true;
            }
        }

        private static bool HasAnyStatPath(FluentChartBoxSeries box)
        {
            return !string.IsNullOrEmpty(box.FirstQuartilePath) || !string.IsNullOrEmpty(box.MedianPath)
                || !string.IsNullOrEmpty(box.ThirdQuartilePath);
        }

        private static BoxStat ReadStat(FluentChartBoxSeries box, object item)
        {
            var stat = new BoxStat();
            double q1;
            double med;
            double q3;
            if (!TryNum(box.FirstQuartilePath, item, out q1) || !TryNum(box.MedianPath, item, out med) || !TryNum(box.ThirdQuartilePath, item, out q3))
            {
                return stat;
            }

            double lo;
            double hi;
            stat.Q1 = q1;
            stat.Median = med;
            stat.Q3 = q3;
            stat.WhiskLo = TryNum(box.MinimumPath, item, out lo) ? lo : q1;
            stat.WhiskHi = TryNum(box.MaximumPath, item, out hi) ? hi : q3;
            stat.Valid = true;
            List<double> outliers = new List<double>();
            object rawOut = string.IsNullOrEmpty(box.OutlierPath) ? null : FluentListBinding.ReadValue(item, box.OutlierPath);
            IEnumerable seq = rawOut as IEnumerable;
            if (seq != null)
            {
                foreach (object o in seq)
                {
                    double v;
                    if (TryNumber(o, out v))
                    {
                        outliers.Add(v);
                    }
                }
            }

            outliers.Sort();
            stat.Outliers = outliers.ToArray();
            stat.Mean = stat.WhiskLo + (stat.WhiskHi - stat.WhiskLo) / 2;
            return stat;
        }

        private BoxStat ComputeStat(object item, string valuePath)
        {
            var stat = new BoxStat();
            var values = new List<double>();
            object container = string.IsNullOrEmpty(valuePath) ? item : FluentListBinding.ReadValue(item, valuePath);
            IEnumerable seq = container as IEnumerable;
            string s = container as string;
            if (seq != null && s == null)
            {
                foreach (object o in seq)
                {
                    double v;
                    if (TryNumber(o, out v) && ChartScale.IsFinite(v))
                    {
                        values.Add(v);
                    }
                }
            }
            else
            {
                double single;
                if (TryNumber(container, out single) && ChartScale.IsFinite(single))
                {
                    values.Add(single);
                }
            }

            if (values.Count == 0)
            {
                return stat;
            }

            values.Sort();
            stat.Median = ChartMath.Percentile(values.ToArray(), 0.5);
            if (QuartileMethod == FluentChartQuartileMethod.Exclusive)
            {
                // Tukey 合页：奇数个时中位数不进上下半区
                int n = values.Count;
                int half = n / 2;
                stat.Q1 = HingeMedian(values, 0, half);
                stat.Q3 = HingeMedian(values, n - half, n);
            }
            else
            {
                stat.Q1 = ChartMath.Percentile(values.ToArray(), 0.25);
                stat.Q3 = ChartMath.Percentile(values.ToArray(), 0.75);
            }

            double iqr = stat.Q3 - stat.Q1;
            double fenceLo = stat.Q1 - WhiskerRatio * iqr;
            double fenceHi = stat.Q3 + WhiskerRatio * iqr;
            var outliers = new List<double>();
            double whiskLo = double.NaN;
            double whiskHi = double.NaN;
            double mean = 0;
            foreach (double v in values)
            {
                mean += v;
                if (v < fenceLo || v > fenceHi)
                {
                    outliers.Add(v);
                    continue;
                }

                if (!ChartScale.IsFinite(whiskLo) || v < whiskLo)
                {
                    whiskLo = v;
                }

                if (!ChartScale.IsFinite(whiskHi) || v > whiskHi)
                {
                    whiskHi = v;
                }
            }

            stat.Mean = mean / values.Count;
            if (!ChartScale.IsFinite(whiskLo))
            {
                whiskLo = stat.Median;
                whiskHi = stat.Median;
            }

            stat.WhiskLo = whiskLo;
            stat.WhiskHi = whiskHi;
            stat.Outliers = outliers.ToArray();
            stat.Valid = true;
            return stat;
        }

        /// <summary>半区中位数（偶数取两中平均）。</summary>
        private static double HingeMedian(List<double> sorted, int from, int to)
        {
            int count = to - from;
            if (count <= 0)
            {
                return sorted[Math.Min(from, sorted.Count - 1)];
            }

            if (count % 2 == 1)
            {
                return sorted[from + count / 2];
            }

            return (sorted[from + count / 2 - 1] + sorted[from + count / 2]) / 2;
        }

        private static bool TryNum(string path, object item, out double value)
        {
            value = double.NaN;
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            return TryNumber(FluentListBinding.ReadValue(item, path), out value) && ChartScale.IsFinite(value);
        }

        private static bool TryNumber(object raw, out double value)
        {
            value = double.NaN;
            if (raw == null || raw is string)
            {
                return false;
            }

            try
            {
                value = Convert.ToDouble(raw, System.Globalization.CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal override void OnRenderSeries(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
            _hits.Clear();
            _hitsLayout = layout;
            if (layout.Plot == Rect.Empty || layout.Y == null || layout.NumericX
                || layout.CategoryCount <= 0 || layout.Band <= 0)
            {
                return;
            }

            double progress = ChartMath.Bound(layout.Progress, 0.001, 1, 1);
            List<ChartData> all = Data;
            int columns = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Visible)
                {
                    columns++;
                }
            }

            if (columns == 0)
            {
                return;
            }

            double groupExtent = layout.Band * BoxWidthRatio;
            double subW = groupExtent / columns;
            Rect clip = layout.Plot;
            clip.Inflate(0, 6);
            drawingContext.PushClip(new RectangleGeometry(clip));
            int column = 0;
            for (int i = 0; i < all.Count; i++)
            {
                ChartData series = all[i];
                if (!series.Visible || series.Stats == null)
                {
                    continue;
                }

                ChartScale scale = series.AxisId == 1 && layout.Y2 != null ? layout.Y2 : layout.Y;
                Color color = SeriesColor(i);
                Pen linePen = ChartDrawing.Pen(color, 1.2, FluentChartDash.Solid);
                Pen medianPen = ChartDrawing.Pen(color, 2.0, FluentChartDash.Solid);
                Brush boxFill = series.Fill ?? ChartDrawing.Brush(color, 72);
                for (int slot = layout.FirstSlot; slot <= layout.LastSlot && slot < series.Stats.Length; slot++)
                {
                    BoxStat stat = series.Stats[slot] as BoxStat;
                    if (stat == null || !stat.Valid)
                    {
                        continue;
                    }

                    double slotCenter = layout.SlotCenterX(slot, layout);
                    double cx = slotCenter - groupExtent / 2 + (column + 0.5) * subW;
                    double y = ValueAt(stat.Median + (stat.Q1 - stat.Median) * progress, scale, layout);
                    double y3 = ValueAt(stat.Median + (stat.Q3 - stat.Median) * progress, scale, layout);
                    double yHi = ValueAt(stat.Median + (stat.WhiskHi - stat.Median) * progress, scale, layout);
                    double yLo = ValueAt(stat.Median + (stat.WhiskLo - stat.Median) * progress, scale, layout);
                    double yMed = ValueAt(stat.Median, scale, layout);

                    drawingContext.DrawLine(linePen, new Point(cx, yHi), new Point(cx, y3));
                    drawingContext.DrawLine(linePen, new Point(cx, y), new Point(cx, yLo));
                    double capW = subW * CapWidthRatio;
                    drawingContext.DrawLine(linePen, new Point(cx - capW / 2, yHi), new Point(cx + capW / 2, yHi));
                    drawingContext.DrawLine(linePen, new Point(cx - capW / 2, yLo), new Point(cx + capW / 2, yLo));

                    var boxRect = new Rect(cx - subW / 2, Math.Min(y, y3), subW, Math.Max(1, Math.Abs(y3 - y)));
                    drawingContext.DrawRectangle(boxFill, linePen, boxRect);
                    drawingContext.DrawLine(medianPen, new Point(boxRect.Left, yMed), new Point(boxRect.Right, yMed));

                    if (MeanMarker)
                    {
                        double yMean = ValueAt(stat.Median + (stat.Mean - stat.Median) * progress, scale, layout);
                        drawingContext.DrawGeometry(
                            ChartDrawing.Brush(color),
                            ChartDrawing.Pen(palette.CardBackgroundFillDefault, 1, FluentChartDash.Solid),
                            ChartMath.Symbol(FluentChartSymbol.Diamond, new Point(cx, yMean), MeanRadius));
                    }

                    if (ShowOutliers && stat.Outliers.Length > 0)
                    {
                        Brush outlierBrush = ChartDrawing.Brush(color, 140);
                        for (int o = 0; o < stat.Outliers.Length; o++)
                        {
                            double yOut = ValueAt(stat.Median + (stat.Outliers[o] - stat.Median) * progress, scale, layout);
                            drawingContext.DrawGeometry(outlierBrush, linePen, ChartMath.Symbol(FluentChartSymbol.Circle, new Point(cx, yOut), OutlierRadius));
                        }
                    }

                    var hit = new BoxRect();
                    hit.SeriesIndex = i;
                    hit.Slot = slot;
                    double top = Math.Min(yLo, yHi);
                    double bottom = Math.Max(yLo, yHi);
                    if (ShowOutliers && stat.Outliers.Length > 0)
                    {
                        top = Math.Min(top, ValueAt(stat.Outliers[0], scale, layout));
                        bottom = Math.Max(bottom, ValueAt(stat.Outliers[stat.Outliers.Length - 1], scale, layout));
                    }

                    hit.Bounds = new Rect(cx - subW / 2, top, subW, Math.Max(2, bottom - top));
                    _hits.Add(hit);
                }

                column++;
            }

            drawingContext.Pop();
        }

        private static double ValueAt(double value, ChartScale scale, CartesianLayout layout)
        {
            return layout.ValueToY(value, scale, layout.Plot);
        }

        internal override ChartHit OnSeriesHitTest(Point dip, CartesianLayout layout)
        {
            if (!ReferenceEquals(_hitsLayout, layout))
            {
                InvalidateVisual();
            }

            int slot = layout.Horizontal ? layout.SlotAtY(dip.Y) : layout.SlotAtX(dip.X);
            if (slot < 0)
            {
                return ChartHit.None;
            }

            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                BoxRect hitRect = _hits[i];
                if (hitRect.Slot != slot)
                {
                    continue;
                }

                var bounds = new Rect(hitRect.Bounds.X - HitExpand, hitRect.Bounds.Y - HitExpand,
                    hitRect.Bounds.Width + HitExpand * 2, hitRect.Bounds.Height + HitExpand * 2);
                if (bounds.Contains(dip))
                {
                    var hit = ChartHit.None;
                    hit.SeriesIndex = hitRect.SeriesIndex;
                    hit.PointIndex = slot;
                    return hit;
                }
            }

            return ChartHit.None;
        }

        internal override List<ChartTipRow> BuildItemTip(ChartHit hit)
        {
            List<ChartData> all = Data;
            if (hit.SeriesIndex < 0 || hit.SeriesIndex >= all.Count || hit.PointIndex < 0)
            {
                return null;
            }

            ChartData series = all[hit.SeriesIndex];
            if (series.Stats == null || hit.PointIndex >= series.Stats.Length)
            {
                return null;
            }

            BoxStat stat = series.Stats[hit.PointIndex] as BoxStat;
            if (stat == null || !stat.Valid)
            {
                return null;
            }

            CartesianLayout layout = Layout;
            string title = series.Name;
            if (layout != null && layout.Labels != null && hit.PointIndex < layout.Labels.Count)
            {
                title = layout.Labels[hit.PointIndex] + " · " + series.Name;
            }

            var rows = new List<ChartTipRow>();
            rows.Add(new ChartTipRow(title));
            Brush chip = ChartDrawing.Brush(SeriesColor(hit.SeriesIndex));
            rows.Add(new ChartTipRow(UiText.Format("ChartBoxWhiskerHi", ChartFormat.Value(stat.WhiskHi, AxisTickLabelFormat)), chip));
            rows.Add(new ChartTipRow(UiText.Format("ChartBoxQ3", ChartFormat.Value(stat.Q3, AxisTickLabelFormat))));
            rows.Add(new ChartTipRow(UiText.Format("ChartBoxMedian", ChartFormat.Value(stat.Median, AxisTickLabelFormat))));
            rows.Add(new ChartTipRow(UiText.Format("ChartBoxQ1", ChartFormat.Value(stat.Q1, AxisTickLabelFormat))));
            rows.Add(new ChartTipRow(UiText.Format("ChartBoxWhiskerLo", ChartFormat.Value(stat.WhiskLo, AxisTickLabelFormat))));
            rows.Add(new ChartTipRow(UiText.Format("ChartBoxMean", ChartFormat.Value(stat.Mean, AxisTickLabelFormat))));
            rows.Add(new ChartTipRow(UiText.Format("ChartBoxOutliers", stat.Outliers.Length.ToString(System.Globalization.CultureInfo.CurrentCulture))));
            return rows;
        }
    }
}
