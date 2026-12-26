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
    /// 散点 / 气泡图：数值横轴（可退化为类目槽位）、sqrt 面积映射的气泡尺寸、
    /// 逐点提示、线性回归与滑动均线趋势线。散点不降采样，超 <c>MaxPointCount</c> 截断。
    /// </summary>
    [ToolboxItem(true)]
    [Description("散点/气泡图表。")]
    public class FluentScatterChart : FluentCartesianChart
    {
        private const double DotRadius = 4.0;
        private const double HitRadius = 12.0;

        private readonly List<ScatterPt> _points = new List<ScatterPt>();

        // 线性回归端点（像素系），仅最近一次绘制有效；供冒烟断言 a·x+b 端点
        internal Point[] TrendEnds;
        private CartesianLayout _pointsLayout;
        private double _pointsProgress = -1;

        static FluentScatterChart()
        {
            // 散点的横轴天然按数值摆位；宿主想回到类目槽位可显式设 Category
            XAxisKindProperty.OverrideMetadata(typeof(FluentScatterChart),
                new FrameworkPropertyMetadata(FluentChartAxisKind.Value));
        }

        #region 依赖属性

        /// <summary>气泡尺寸取值路径；非空即气泡图，半径按 sqrt 面积映射。类目横轴也可用。</summary>
        [Category("Data")]
        [DefaultValue("")]
        public static readonly DependencyProperty SizeValuePathProperty = DependencyProperty.Register(
            "SizeValuePath", typeof(string), typeof(FluentScatterChart),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender, OnVisualChanged));

        public string SizeValuePath
        {
            get { return (string)GetValue(SizeValuePathProperty); }
            set { SetValue(SizeValuePathProperty, value); }
        }

        /// <summary>最小气泡半径，夹 0.5..64。</summary>
        [Category("Fluent UI")]
        [DefaultValue(3.0)]
        public static readonly DependencyProperty MinBubbleRadiusProperty = DependencyProperty.Register(
            "MinBubbleRadius", typeof(double), typeof(FluentScatterChart),
            new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceMinRadius));

        public double MinBubbleRadius
        {
            get { return (double)GetValue(MinBubbleRadiusProperty); }
            set { SetValue(MinBubbleRadiusProperty, value); }
        }

        private static object CoerceMinRadius(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.5, 64, 3);
        }

        /// <summary>最大气泡半径，夹 1..96。</summary>
        [Category("Fluent UI")]
        [DefaultValue(24.0)]
        public static readonly DependencyProperty MaxBubbleRadiusProperty = DependencyProperty.Register(
            "MaxBubbleRadius", typeof(double), typeof(FluentScatterChart),
            new FrameworkPropertyMetadata(24.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceMaxRadius));

        public double MaxBubbleRadius
        {
            get { return (double)GetValue(MaxBubbleRadiusProperty); }
            set { SetValue(MaxBubbleRadiusProperty, value); }
        }

        private static object CoerceMaxRadius(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 1, 96, 24);
        }

        /// <summary>非气泡模式的点形状（序列级 <c>Symbol</c> 可覆写）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSymbol.Circle)]
        public static readonly DependencyProperty SymbolKindProperty = DependencyProperty.Register(
            "SymbolKind", typeof(FluentChartSymbol), typeof(FluentScatterChart),
            new FrameworkPropertyMetadata(FluentChartSymbol.Circle, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartSymbol SymbolKind
        {
            get { return (FluentChartSymbol)GetValue(SymbolKindProperty); }
            set { SetValue(SymbolKindProperty, value); }
        }

        /// <summary>点的填充不透明度（0..255），密集重叠时透出层次。</summary>
        [Category("Fluent UI")]
        [DefaultValue((byte)200)]
        public static readonly DependencyProperty PointOpacityProperty = DependencyProperty.Register(
            "PointOpacity", typeof(byte), typeof(FluentScatterChart),
            new FrameworkPropertyMetadata((byte)200, FrameworkPropertyMetadataOptions.AffectsRender));

        public byte PointOpacity
        {
            get { return (byte)GetValue(PointOpacityProperty); }
            set { SetValue(PointOpacityProperty, value); }
        }

        /// <summary>是否为每条序列叠加趋势线。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty ShowTrendLineProperty = DependencyProperty.Register(
            "ShowTrendLine", typeof(bool), typeof(FluentScatterChart),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowTrendLine
        {
            get { return (bool)GetValue(ShowTrendLineProperty); }
            set { SetValue(ShowTrendLineProperty, value); }
        }

        /// <summary>趋势线类型。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartTrendMode.Linear)]
        public static readonly DependencyProperty TrendLineModeProperty = DependencyProperty.Register(
            "TrendLineMode", typeof(FluentChartTrendMode), typeof(FluentScatterChart),
            new FrameworkPropertyMetadata(FluentChartTrendMode.Linear, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartTrendMode TrendLineMode
        {
            get { return (FluentChartTrendMode)GetValue(TrendLineModeProperty); }
            set { SetValue(TrendLineModeProperty, value); }
        }

        private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentScatterChart)d).RefreshData();
        }

        #endregion

        protected internal override bool UseSlotTip
        {
            get { return false; }
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return -1;
        }

        internal override void OnDataRebuilt(List<ChartData> data)
        {
            if (string.IsNullOrEmpty(SizeValuePath))
            {
                return;
            }

            for (int i = 0; i < data.Count; i++)
            {
                ChartData series = data[i];
                IEnumerable source = series.Owner != null ? series.Owner.ItemsSource : ItemsSource;
                if (source == null)
                {
                    continue;
                }

                var sizes = new List<double>();
                foreach (object item in source)
                {
                    object raw = FluentListBinding.ReadValue(item, SizeValuePath);
                    double v;
                    sizes.Add(TrySize(raw, out v) ? v : double.NaN);
                }

                series.Sizes = sizes.ToArray();
            }
        }

        private static bool TrySize(object raw, out double value)
        {
            value = double.NaN;
            if (raw == null || raw is string)
            {
                return false;
            }

            try
            {
                value = Convert.ToDouble(raw, System.Globalization.CultureInfo.InvariantCulture);
                return ChartScale.IsFinite(value);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private struct ScatterPt
        {
            public int SeriesIndex;
            public int PointIndex;
            public Point Center;
            public double Radius;
            public FluentChartSymbol Symbol;
        }

        internal override void OnRenderSeries(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
            if (layout.Plot == Rect.Empty)
            {
                return;
            }

            double progress = ChartMath.Bound(layout.Progress, 0.001, 1, 1);
            BuildPoints(layout, progress);

            Rect clip = layout.Plot;
            clip.Inflate(1, 1);
            drawingContext.PushClip(new RectangleGeometry(clip));

            // 入场：半径与不透明度同时插值
            byte alpha = (byte)Math.Round((double)PointOpacity * progress);
            List<ChartData> all = Data;
            for (int i = 0; i < all.Count; i++)
            {
                ChartData series = all[i];
                if (!series.Visible)
                {
                    continue;
                }

                Color color = SeriesColor(i);
                Brush hostFill = series.Fill;
                for (int p = 0; p < _points.Count; p++)
                {
                    ScatterPt pt = _points[p];
                    if (pt.SeriesIndex != i)
                    {
                        continue;
                    }

                    Brush fill = hostFill ?? ChartDrawing.Brush(color, alpha);
                    double r = pt.Radius * progress;
                    drawingContext.DrawGeometry(fill, null, ChartMath.Symbol(pt.Symbol, pt.Center, Math.Max(0.4, r)));
                }
            }

            if (ShowTrendLine)
            {
                DrawTrendLines(drawingContext, layout, progress);
            }

            drawingContext.Pop();
        }

        private void BuildPoints(CartesianLayout layout, double progress)
        {
            _points.Clear();
            _pointsLayout = layout;
            _pointsProgress = progress;
            if (layout.Plot == Rect.Empty || layout.Y == null)
            {
                return;
            }

            List<ChartData> all = Data;
            for (int i = 0; i < all.Count; i++)
            {
                ChartData series = all[i];
                if (!series.Visible || series.Values == null)
                {
                    continue;
                }

                ChartScale scale = series.AxisId == 1 && layout.Y2 != null ? layout.Y2 : layout.Y;
                double sMin = double.NaN;
                double sMax = double.NaN;
                if (series.Sizes != null)
                {
                    for (int j = 0; j < series.Sizes.Length; j++)
                    {
                        if (!ChartScale.IsFinite(series.Sizes[j]))
                        {
                            continue;
                        }

                        if (!ChartScale.IsFinite(sMin) || series.Sizes[j] < sMin)
                        {
                            sMin = series.Sizes[j];
                        }

                        if (!ChartScale.IsFinite(sMax) || series.Sizes[j] > sMax)
                        {
                            sMax = series.Sizes[j];
                        }
                    }
                }

                double rMin = Math.Max(0.5, MinBubbleRadius);
                double rMax = Math.Max(rMin + 1, MaxBubbleRadius);
                FluentChartSymbol symbol = series.Symbol == FluentChartSymbol.Default || series.Symbol == FluentChartSymbol.None
                    ? SymbolKind
                    : series.Symbol;
                if (symbol == FluentChartSymbol.None)
                {
                    continue;
                }

                for (int j = 0; j < series.Values.Length; j++)
                {
                    if (!ChartScale.IsFinite(series.Values[j]))
                    {
                        continue;
                    }

                    double x;
                    if (layout.NumericX)
                    {
                        if (layout.Xv == null || series.XValues == null || j >= series.XValues.Length
                            || !ChartScale.IsFinite(series.XValues[j]))
                        {
                            continue;
                        }

                        x = layout.ValueToX(series.XValues[j], layout.Xv, layout.Plot);
                    }
                    else
                    {
                        if (j < layout.FirstSlot || j > layout.LastSlot)
                        {
                            continue;
                        }

                        x = layout.SlotCenterX(j, layout);
                    }

                    double y = layout.ValueToY(series.Values[j], scale, layout.Plot);
                    double r = DotRadius;
                    if (series.Sizes != null && j < series.Sizes.Length && ChartScale.IsFinite(sMin))
                    {
                        double v = ChartScale.IsFinite(series.Sizes[j]) ? series.Sizes[j] : sMin;
                        double t = sMax > sMin ? (v - sMin) / (sMax - sMin) : 0.5;
                        r = rMin + (rMax - rMin) * Math.Sqrt(ChartMath.Bound(t, 0, 1, 0.5));
                    }

                    var pt = new ScatterPt();
                    pt.SeriesIndex = i;
                    pt.PointIndex = j;
                    pt.Center = new Point(x, y);
                    pt.Radius = r;
                    pt.Symbol = symbol;
                    _points.Add(pt);
                }
            }
        }

        private void DrawTrendLines(DrawingContext dc, CartesianLayout layout, double progress)
        {
            TrendEnds = null;
            List<ChartData> all = Data;
            for (int i = 0; i < all.Count; i++)
            {
                ChartData series = all[i];
                if (!series.Visible || series.Values == null || series.Values.Length < 2)
                {
                    continue;
                }

                ChartScale scale = series.AxisId == 1 && layout.Y2 != null ? layout.Y2 : layout.Y;
                var xs = new List<double>();
                var ys = new List<double>();
                for (int j = 0; j < series.Values.Length; j++)
                {
                    double xVal;
                    if (layout.NumericX)
                    {
                        if (series.XValues == null || j >= series.XValues.Length || !ChartScale.IsFinite(series.XValues[j])
                            || layout.Xv == null)
                        {
                            continue;
                        }

                        xVal = layout.ValueToX(series.XValues[j], layout.Xv, layout.Plot);
                    }
                    else
                    {
                        xVal = layout.SlotCenterX(j, layout);
                    }

                    double yVal = ChartScale.IsFinite(series.Values[j]) ? layout.ValueToY(series.Values[j], scale, layout.Plot) : double.NaN;
                    if (!ChartScale.IsFinite(yVal))
                    {
                        continue;
                    }

                    xs.Add(xVal);
                    ys.Add(yVal);
                }

                if (xs.Count < 2)
                {
                    continue;
                }

                Pen pen = ChartDrawing.Pen(ChartPalette.WithAlpha(SeriesColor(i), (byte)Math.Round(170 * progress)), 1.5, FluentChartDash.Solid);
                if (TrendLineMode == FluentChartTrendMode.Linear)
                {
                    int n = xs.Count;
                    double sx = 0;
                    double sy = 0;
                    double sxx = 0;
                    double sxy = 0;
                    for (int k = 0; k < n; k++)
                    {
                        sx += xs[k];
                        sy += ys[k];
                        sxx += xs[k] * xs[k];
                        sxy += xs[k] * ys[k];
                    }

                    double denom = n * sxx - sx * sx;
                    if (Math.Abs(denom) < 1e-9)
                    {
                        continue;
                    }

                    double slope = (n * sxy - sx * sy) / denom;
                    double intercept = (sy - slope * sx) / n;
                    TrendEnds = new[]
                    {
                        new Point(xs[0], slope * xs[0] + intercept),
                        new Point(xs[n - 1], slope * xs[n - 1] + intercept)
                    };
                    dc.DrawLine(pen, TrendEnds[0], TrendEnds[1]);
                }
                else
                {
                    int n = xs.Count;
                    int window = Math.Max(3, Math.Min(21, n / 10));
                    var pts = new List<Point>(n);
                    double runX = 0;
                    double runY = 0;
                    var q = new Queue<double>();
                    for (int k = 0; k < n; k++)
                    {
                        q.Enqueue(ys[k]);
                        q.Enqueue(xs[k]);
                        runY += ys[k];
                        runX += xs[k];
                        if (q.Count > window * 2)
                        {
                            runY -= q.Dequeue();
                            runX -= q.Dequeue();
                        }

                        int count = q.Count / 2;
                        pts.Add(new Point(runX / count, runY / count));
                    }

                    for (int k = 1; k < pts.Count; k++)
                    {
                        dc.DrawLine(pen, pts[k - 1], pts[k]);
                    }
                }
            }
        }

        internal override ChartHit OnSeriesHitTest(Point dip, CartesianLayout layout)
        {
            double progress = ChartMath.Bound(layout.Progress, 0.001, 1, 1);
            if (!ReferenceEquals(_pointsLayout, layout) || Math.Abs(_pointsProgress - progress) > 0.001)
            {
                BuildPoints(layout, progress);
            }

            if (layout.Plot == Rect.Empty || !layout.Plot.Contains(dip))
            {
                return ChartHit.None;
            }

            ChartHit hit = ChartHit.None;
            double best = double.MaxValue;
            for (int i = 0; i < _points.Count; i++)
            {
                ScatterPt pt = _points[i];
                double dx = pt.Center.X - dip.X;
                double dy = pt.Center.Y - dip.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                double reach = Math.Max(pt.Radius, HitRadius * 0.5);
                if (d <= reach + 2 && d < best)
                {
                    best = d;
                    hit.SeriesIndex = pt.SeriesIndex;
                    hit.PointIndex = pt.PointIndex;
                }
            }

            return hit;
        }

        internal override List<ChartTipRow> BuildItemTip(ChartHit hit)
        {
            List<ChartData> all = Data;
            if (hit.SeriesIndex < 0 || hit.SeriesIndex >= all.Count || hit.PointIndex < 0)
            {
                return null;
            }

            ChartData series = all[hit.SeriesIndex];
            int j = hit.PointIndex;
            var rows = new List<ChartTipRow>();
            CartesianLayout layout = Layout;
            string title = series.Name;
            if (layout != null && !layout.NumericX && layout.Labels != null && j < layout.Labels.Count)
            {
                title = layout.Labels[j] + " · " + series.Name;
            }

            rows.Add(new ChartTipRow(title));

            string xText = layout != null && layout.NumericX && series.XValues != null && j < series.XValues.Length
                ? ChartFormat.Value(series.XValues[j], AxisTickLabelFormat)
                : (j + 1).ToString(CultureInfo.CurrentCulture);
            rows.Add(new ChartTipRow("x  " + xText, ChartDrawing.Brush(SeriesColor(hit.SeriesIndex))));
            double y = series.Values != null && j < series.Values.Length ? series.Values[j] : double.NaN;
            rows.Add(new ChartTipRow("y  " + ChartFormat.Value(y, AxisTickLabelFormat)));
            if (series.Sizes != null && j < series.Sizes.Length)
            {
                rows.Add(new ChartTipRow("size  " + ChartFormat.Value(series.Sizes[j], AxisTickLabelFormat)));
            }

            return rows;
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                return base.DebugLayoutInfo + " pts=" + _points.Count.ToString(CultureInfo.InvariantCulture)
                    + (string.IsNullOrEmpty(SizeValuePath) ? string.Empty : " bubble");
            }
        }
    }
}
