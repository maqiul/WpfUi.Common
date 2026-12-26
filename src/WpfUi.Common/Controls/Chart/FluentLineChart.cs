using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 折线 / 面积图：类目或数值横轴、多序列、命名堆叠组、双 Y 轴、区域渐变、平滑曲线、
    /// 滚轮缩放与拖拽平移，点数超限时自动 LTTB 降采样。
    /// </summary>
    [ToolboxItem(true)]
    [Description("折线/面积图表。")]
    public class FluentLineChart : FluentCartesianChart
    {
        private const int MarkerAutoLimit = 120;
        private const double LttbDensity = 1.5;
        private const double ValueHitRadius = 14;

        private bool _markerExplicit;

        /// <summary>折线是缩放的头号场景，默认开；其余笛卡尔叶子维持基类的关。</summary>
        static FluentLineChart()
        {
            EnableZoomProperty.OverrideMetadata(typeof(FluentLineChart), new FrameworkPropertyMetadata(true));
        }

        #region 依赖属性

        /// <summary>是否画线下区域（面积图）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty ShowAreaProperty = DependencyProperty.Register(
            "ShowArea", typeof(bool), typeof(FluentLineChart),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowArea
        {
            get { return (bool)GetValue(ShowAreaProperty); }
            set { SetValue(ShowAreaProperty, value); }
        }

        /// <summary>区域填充不透明度（0..255）。默认 46，与 <c>FluentSparkline</c> 同值。</summary>
        [Category("Fluent UI")]
        [DefaultValue((byte)46)]
        public static readonly DependencyProperty AreaOpacityProperty = DependencyProperty.Register(
            "AreaOpacity", typeof(byte), typeof(FluentLineChart),
            new FrameworkPropertyMetadata((byte)46, FrameworkPropertyMetadataOptions.AffectsRender));

        public byte AreaOpacity
        {
            get { return (byte)GetValue(AreaOpacityProperty); }
            set { SetValue(AreaOpacityProperty, value); }
        }

        /// <summary>区域是否顶浓底淡渐变；假则平涂。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty AreaGradientProperty = DependencyProperty.Register(
            "AreaGradient", typeof(bool), typeof(FluentLineChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool AreaGradient
        {
            get { return (bool)GetValue(AreaGradientProperty); }
            set { SetValue(AreaGradientProperty, value); }
        }

        /// <summary>平滑曲线：Catmull-Rom 转三次贝塞尔，张力固定 1/6。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty SmoothProperty = DependencyProperty.Register(
            "Smooth", typeof(bool), typeof(FluentLineChart),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool Smooth
        {
            get { return (bool)GetValue(SmoothProperty); }
            set { SetValue(SmoothProperty, value); }
        }

        /// <summary>堆叠方式。命名堆叠组见 <c>FluentChartSeries.StackGroup</c>；<c>Percent</c> 时数值轴钉死 0..100。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartStackMode.None)]
        public static readonly DependencyProperty StackModeProperty = DependencyProperty.Register(
            "StackMode", typeof(FluentChartStackMode), typeof(FluentLineChart),
            new FrameworkPropertyMetadata(FluentChartStackMode.None, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartStackMode StackMode
        {
            get { return (FluentChartStackMode)GetValue(StackModeProperty); }
            set { SetValue(StackModeProperty, value); }
        }

        protected internal override FluentChartStackMode StackModeCore
        {
            get { return StackMode; }
        }

        /// <summary>线宽，夹 0.5..24。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2.0)]
        public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
            "StrokeThickness", typeof(double), typeof(FluentLineChart),
            new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender, OnVisualChanged, CoerceThickness));

        public double StrokeThickness
        {
            get { return (double)GetValue(StrokeThicknessProperty); }
            set { SetValue(StrokeThicknessProperty, value); }
        }

        private static object CoerceThickness(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.5, 24, 2);
        }

        /// <summary>
        /// 是否画数据点标记。没显式赋值时自动：总点数不超过 120 才画，避免密集折线糊成麻点。
        /// </summary>
        [Category("Fluent UI")]
        [Description("是否画数据点标记。")]
        public static readonly DependencyProperty ShowMarkerProperty = DependencyProperty.Register(
            "ShowMarker", typeof(bool), typeof(FluentLineChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnShowMarkerChanged));

        public bool ShowMarker
        {
            get { return (bool)GetValue(ShowMarkerProperty); }
            set { SetValue(ShowMarkerProperty, value); }
        }

        private static void OnShowMarkerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentLineChart)d)._markerExplicit = true;
        }

        /// <summary>标记半径，夹 1..12。</summary>
        [Category("Fluent UI")]
        [DefaultValue(3.0)]
        public static readonly DependencyProperty MarkerRadiusProperty = DependencyProperty.Register(
            "MarkerRadius", typeof(double), typeof(FluentLineChart),
            new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender, OnVisualChanged, CoerceRadius));

        public double MarkerRadius
        {
            get { return (double)GetValue(MarkerRadiusProperty); }
            set { SetValue(MarkerRadiusProperty, value); }
        }

        private static object CoerceRadius(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 1, 12, 3);
        }

        private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentLineChart)d).InvalidateVisual();
        }

        #endregion

        private bool MarkerShown
        {
            get
            {
                if (_markerExplicit)
                {
                    return ShowMarker;
                }

                List<ChartData> visible = VisibleData;
                int total = 0;
                for (int i = 0; i < visible.Count && total <= MarkerAutoLimit; i++)
                {
                    total += visible[i].Values == null ? 0 : visible[i].Values.Length;
                }

                return total <= MarkerAutoLimit;
            }
        }

        internal override void OnRenderSeries(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
            if (layout.Plot == Rect.Empty)
            {
                return;
            }

            double progress = ChartMath.Bound(layout.Progress, 0.001, 1, 1);

            // 入场动画：按横向进度裁剪，区域与线一起被扫出来
            drawingContext.PushClip(new RectangleGeometry(new Rect(
                layout.Plot.Left, layout.Plot.Top, layout.Plot.Width * progress, layout.Plot.Height + layout.BottomBand + 2)));

            var runs = new List<List<Point>>();
            var bases = new List<List<Point>>();
            List<ChartData> all = Data;
            for (int i = 0; i < all.Count; i++)
            {
                ChartData series = all[i];
                if (!series.Visible)
                {
                    continue;
                }

                BuildRuns(series, layout, runs, bases);
                if (ShowArea && runs.Count > 0)
                {
                    DrawAreas(drawingContext, runs, bases, series, i);
                }

                Pen pen = ChartDrawing.Pen(SeriesColor(i), StrokeThickness, ResolvedSeriesDash(i));
                for (int r = 0; r < runs.Count; r++)
                {
                    if (runs[r].Count < 1)
                    {
                        continue;
                    }

                    drawingContext.DrawGeometry(null, pen, Smooth && runs[r].Count > 2 ? SmoothPath(runs[r]) : PolyPath(runs[r]));
                }

                if (MarkerShown)
                {
                    DrawMarkers(drawingContext, runs, series, i, palette);
                }

                runs.Clear();
                bases.Clear();
            }

            drawingContext.Pop();
        }

        /// <summary>把一条序列（经堆叠与降采样）翻成若干段屏幕折线，基线点对应下包络（堆叠）或轴底。</summary>
        private void BuildRuns(ChartData series, CartesianLayout layout, List<List<Point>> runs, List<List<Point>> bases)
        {
            double[] values = layout.Stacked && series.StackHigh != null ? series.StackHigh : series.Values;
            if (values == null || layout.Y == null)
            {
                return;
            }

            double[] lows = layout.Stacked ? series.StackLow : null;
            ChartScale scale = series.AxisId == 1 && layout.Y2 != null ? layout.Y2 : layout.Y;
            double baseline = layout.Plot.Bottom;

            // 先在窗口内取原始点对，超限时对整段做一次 LTTB
            var xs = new List<double>(values.Length);
            var ys = new List<double>(values.Length);
            for (int i = 0; i < values.Length; i++)
            {
                if (layout.CategoryCount > 0 && (i < layout.FirstSlot || i > layout.LastSlot))
                {
                    continue;
                }

                double x;
                if (layout.NumericX)
                {
                    if (layout.Xv == null || i >= series.XValues.Length || !ChartScale.IsFinite(series.XValues[i]))
                    {
                        xs.Add(double.NaN);
                        ys.Add(double.NaN);
                        continue;
                    }

                    x = layout.ValueToX(series.XValues[i], layout.Xv, layout.Plot);
                }
                else
                {
                    x = layout.SlotCenterX(i, layout);
                }

                xs.Add(x);
                ys.Add(ChartScale.IsFinite(values[i]) ? layout.ValueToY(values[i], scale, layout.Plot) : double.NaN);
            }

            List<int> picked = null;
            if (layout.NumericX && xs.Count > layout.Plot.Width * LttbDensity && layout.Xv != null)
            {
                picked = new List<int>(ChartMath.Lttb(xs.ToArray(), ys.ToArray(), (int)Math.Max(2, layout.Plot.Width)));
            }

            List<Point> current = null;
            List<Point> currentBase = null;
            for (int n = 0; n < xs.Count; n++)
            {
                if (picked != null && picked.BinarySearch(n) < 0)
                {
                    continue;
                }

                double px = xs[n];
                double py = ys[n];
                if (!ChartScale.IsFinite(px) || !ChartScale.IsFinite(py))
                {
                    current = null;
                    currentBase = null;
                    continue;
                }

                if (current == null)
                {
                    current = new List<Point>();
                    currentBase = new List<Point>();
                    runs.Add(current);
                    bases.Add(currentBase);
                }

                current.Add(new Point(px, py));
                double by = baseline;
                if (lows != null)
                {
                    int src = IndexInSource(series, n, layout);
                    if (src >= 0 && src < lows.Length && ChartScale.IsFinite(lows[src]))
                    {
                        by = layout.ValueToY(lows[src], scale, layout.Plot);
                    }
                }

                currentBase.Add(new Point(px, by));
            }
        }

        /// <summary>LTTB 选点下标 → 原始数据下标（类目窗口里两点相邻即槽位差，需要按序还原）。</summary>
        private static int IndexInSource(ChartData series, int pickedIndex, CartesianLayout layout)
        {
            // BuildRuns 只在窗口内取点且保序，n 就是窗口内第 n 个 → 槽位即 FirstSlot+n；数值 x 同理按序列下标
            if (layout.CategoryCount > 0)
            {
                return layout.FirstSlot + pickedIndex;
            }

            return pickedIndex < series.Values.Length ? pickedIndex : -1;
        }

        private void DrawAreas(DrawingContext dc, List<List<Point>> runs, List<List<Point>> bases, ChartData series, int index)
        {
            Color color = SeriesColor(index);
            Brush hostFill = series.Fill;
            for (int r = 0; r < runs.Count; r++)
            {
                List<Point> line = runs[r];
                List<Point> basePts = bases[r];
                if (line.Count < 2)
                {
                    continue;
                }

                var figure = new PathFigure { StartPoint = line[0], IsClosed = true };
                for (int i = 1; i < line.Count; i++)
                {
                    figure.Segments.Add(new LineSegment(line[i], true));
                }

                for (int i = basePts.Count - 1; i >= 0; i--)
                {
                    figure.Segments.Add(new LineSegment(basePts[i], true));
                }

                var geo = new PathGeometry();
                geo.Figures.Add(figure);

                Brush fill = hostFill ?? (AreaGradient ? GradientAreaBrush(color, AreaOpacity) : ChartDrawing.Brush(color, AreaOpacity));
                dc.DrawGeometry(fill, null, geo);
            }
        }

        private static readonly Dictionary<Color, LinearGradientBrush> GradientCache = new Dictionary<Color, LinearGradientBrush>();

        private static LinearGradientBrush GradientAreaBrush(Color color, byte alpha)
        {
            LinearGradientBrush brush;
            if (GradientCache.TryGetValue(color, out brush))
            {
                return brush;
            }

            brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1),
                MappingMode = BrushMappingMode.RelativeToBoundingBox
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, color.R, color.G, color.B), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(alpha / 6), color.R, color.G, color.B), 1));
            brush.Freeze();
            GradientCache[color] = brush;
            return brush;
        }

        private void DrawMarkers(DrawingContext dc, List<List<Point>> runs, ChartData series, int index, FluentPalette palette)
        {
            FluentChartSymbol symbol = series.Symbol == FluentChartSymbol.Default ? FluentChartSymbol.Circle : series.Symbol;
            if (symbol == FluentChartSymbol.None)
            {
                return;
            }

            Brush fill = ChartDrawing.Brush(SeriesColor(index));
            Pen stroke = ChartDrawing.Pen(palette.CardBackgroundFillDefault, 1, FluentChartDash.Solid);
            for (int r = 0; r < runs.Count; r++)
            {
                List<Point> line = runs[r];
                for (int i = 0; i < line.Count; i++)
                {
                    dc.DrawGeometry(fill, stroke, ChartMath.Symbol(symbol, line[i], MarkerRadius));
                }
            }
        }

        private static Geometry PolyPath(List<Point> pts)
        {
            var figure = new PathFigure { StartPoint = pts[0], IsClosed = false };
            for (int i = 1; i < pts.Count; i++)
            {
                figure.Segments.Add(new LineSegment(pts[i], true));
            }

            var geo = new PathGeometry();
            geo.Figures.Add(figure);
            return geo;
        }

        /// <summary>张力固定 1/6 的 Catmull-Rom 平滑。</summary>
        private static Geometry SmoothPath(List<Point> pts)
        {
            var figure = new PathFigure { StartPoint = pts[0], IsClosed = false };
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Point p0 = pts[Math.Max(0, i - 1)];
                Point p1 = pts[i];
                Point p2 = pts[i + 1];
                Point p3 = pts[Math.Min(pts.Count - 1, i + 2)];
                var c1 = new Point(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6);
                var c2 = new Point(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6);
                figure.Segments.Add(new BezierSegment(c1, c2, p2, true));
            }

            var geo = new PathGeometry();
            geo.Figures.Add(figure);
            return geo;
        }

        internal override ChartHit OnSeriesHitTest(Point dip, CartesianLayout layout)
        {
            if (layout.NumericX)
            {
                return ValueAxisHit(dip, layout);
            }

            int slot = layout.SlotAtX(dip.X);
            if (slot < 0)
            {
                return ChartHit.None;
            }

            List<ChartData> all = Data;
            var hit = ChartHit.None;
            hit.PointIndex = slot;
            double best = double.MaxValue;
            var column = new List<int>();
            for (int i = 0; i < all.Count; i++)
            {
                ChartData series = all[i];
                if (!series.Visible || series.Values == null || slot >= series.Values.Length)
                {
                    continue;
                }

                column.Add(i);
                double[] values = layout.Stacked && series.StackHigh != null ? series.StackHigh : series.Values;
                if (!ChartScale.IsFinite(values[slot]))
                {
                    continue;
                }

                ChartScale scale = series.AxisId == 1 && layout.Y2 != null ? layout.Y2 : layout.Y;
                double y = layout.ValueToY(values[slot], scale, layout.Plot);
                double d = Math.Abs(y - dip.Y);
                if (d < best)
                {
                    best = d;
                    hit.SeriesIndex = i;
                }
            }

            if (column.Count == 0)
            {
                return ChartHit.None;
            }

            hit.ColumnSeries = column;
            if (hit.SeriesIndex < 0)
            {
                hit.SeriesIndex = column[0];
            }

            return hit;
        }

        /// <summary>数值横轴按最近点命中（<see cref="ValueHitRadius" /> DIP 内），够不着就不算命中。</summary>
        private ChartHit ValueAxisHit(Point dip, CartesianLayout layout)
        {
            List<ChartData> all = Data;
            var hit = ChartHit.None;
            double best = ValueHitRadius * ValueHitRadius;
            for (int i = 0; i < all.Count; i++)
            {
                ChartData series = all[i];
                if (!series.Visible || series.Values == null || layout.Xv == null)
                {
                    continue;
                }

                ChartScale scale = series.AxisId == 1 && layout.Y2 != null ? layout.Y2 : layout.Y;
                double[] values = layout.Stacked && series.StackHigh != null ? series.StackHigh : series.Values;
                for (int j = 0; j < values.Length && j < series.XValues.Length; j++)
                {
                    if (!ChartScale.IsFinite(values[j]) || !ChartScale.IsFinite(series.XValues[j]))
                    {
                        continue;
                    }

                    double x = layout.ValueToX(series.XValues[j], layout.Xv, layout.Plot);
                    double y = layout.ValueToY(values[j], scale, layout.Plot);
                    double dx = x - dip.X;
                    double dy = y - dip.Y;
                    double d = dx * dx + dy * dy;
                    if (d < best)
                    {
                        best = d;
                        hit.SeriesIndex = i;
                        hit.PointIndex = j;
                    }
                }
            }

            return hit;
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            CartesianLayout layout = Layout;
            return layout == null || layout.NumericX ? -1 : layout.LastSlot;
        }
    }
}
