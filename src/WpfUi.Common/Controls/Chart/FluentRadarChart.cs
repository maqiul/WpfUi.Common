using System;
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
    /// 雷达图：每条序列沿指标轴铺成多边形，共享或独立量程，悬停按轴列触发。
    /// 角度约定：第 i 根轴 <c>-90 + i·360/n</c>（12 点钟起顺时针）。
    /// </summary>
    [ToolboxItem(true)]
    [Description("雷达图。")]
    public class FluentRadarChart : FluentChart
    {
        private readonly List<RadarAxis> _axes = new List<RadarAxis>();
        private Point _center;
        private double _radius;

        #region 依赖属性

        /// <summary>指标轴集合；空时按最长序列自动生成 <c>指标 1..n</c>。</summary>
        [Category("Data")]
        public static readonly DependencyProperty IndicatorsProperty = DependencyProperty.Register(
            "Indicators", typeof(FluentRadarIndicatorCollection), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnIndicatorsChanged));

        public FluentRadarIndicatorCollection Indicators
        {
            get { return (FluentRadarIndicatorCollection)GetValue(IndicatorsProperty); }
            set { SetValue(IndicatorsProperty, value); }
        }

        private static void OnIndicatorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRadarChart chart = (FluentRadarChart)d;
            FluentRadarIndicatorCollection old = e.OldValue as FluentRadarIndicatorCollection;
            FluentRadarIndicatorCollection now = e.NewValue as FluentRadarIndicatorCollection;
            if (old != null)
            {
                old.Changed -= chart.OnCollectionChanged;
            }

            if (now != null)
            {
                now.Changed += chart.OnCollectionChanged;
            }

            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        private void OnCollectionChanged(object sender, EventArgs e)
        {
            InvalidateMeasure();
            InvalidateVisual();
        }

        /// <summary>全部指标共用一套量程（真则可直接横向比形状）。</summary>
        [Category("Data")]
        [DefaultValue(true)]
        public static readonly DependencyProperty SharedScaleProperty = DependencyProperty.Register(
            "SharedScale", typeof(bool), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnScaleModeChanged));

        public bool SharedScale
        {
            get { return (bool)GetValue(SharedScaleProperty); }
            set { SetValue(SharedScaleProperty, value); }
        }

        private static void OnScaleModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRadarChart chart = (FluentRadarChart)d;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        /// <summary>网格形状：折线多边形或圆。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartRadarShape.Polygon)]
        public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
            "Shape", typeof(FluentChartRadarShape), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata(FluentChartRadarShape.Polygon, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartRadarShape Shape
        {
            get { return (FluentChartRadarShape)GetValue(ShapeProperty); }
            set { SetValue(ShapeProperty, value); }
        }

        /// <summary>网格环数，夹 2..12。</summary>
        [Category("Fluent UI")]
        [DefaultValue(5)]
        public static readonly DependencyProperty GridLevelsProperty = DependencyProperty.Register(
            "GridLevels", typeof(int), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceGridLevels));

        public int GridLevels
        {
            get { return (int)GetValue(GridLevelsProperty); }
            set { SetValue(GridLevelsProperty, value); }
        }

        private static object CoerceGridLevels(DependencyObject d, object baseValue)
        {
            int v = (int)baseValue;
            if (v < 2 || double.IsNaN((double)baseValue))
            {
                return 2;
            }

            return v > 12 ? 12 : v;
        }

        /// <summary>是否填充序列区域。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowAreaFillProperty = DependencyProperty.Register(
            "ShowAreaFill", typeof(bool), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowAreaFill
        {
            get { return (bool)GetValue(ShowAreaFillProperty); }
            set { SetValue(ShowAreaFillProperty, value); }
        }

        /// <summary>区域填充不透明度 0..255。</summary>
        [Category("Fluent UI")]
        [DefaultValue((byte)60)]
        public static readonly DependencyProperty AreaOpacityProperty = DependencyProperty.Register(
            "AreaOpacity", typeof(byte), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata((byte)60, FrameworkPropertyMetadataOptions.AffectsRender));

        public byte AreaOpacity
        {
            get { return (byte)GetValue(AreaOpacityProperty); }
            set { SetValue(AreaOpacityProperty, value); }
        }

        /// <summary>是否在顶点画标记点。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowMarkerProperty = DependencyProperty.Register(
            "ShowMarker", typeof(bool), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowMarker
        {
            get { return (bool)GetValue(ShowMarkerProperty); }
            set { SetValue(ShowMarkerProperty, value); }
        }

        /// <summary>标记点半径，夹 1..12。</summary>
        [Category("Fluent UI")]
        [DefaultValue(3.0)]
        public static readonly DependencyProperty MarkerRadiusProperty = DependencyProperty.Register(
            "MarkerRadius", typeof(double), typeof(FluentRadarChart),
            new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceMarker));

        public double MarkerRadius
        {
            get { return (double)GetValue(MarkerRadiusProperty); }
            set { SetValue(MarkerRadiusProperty, value); }
        }

        private static object CoerceMarker(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 1, 12, 3);
        }

        #endregion

        internal struct RadarAxis
        {
            public double Angle;
            public double Lo;
            public double Hi;
            public string Name;
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return _axes.Count - 1;
        }

        private void BuildAxes()
        {
            _axes.Clear();
            List<ChartData> data = Data;
            int n = Indicators != null && Indicators.Count > 0 ? Indicators.Count : 0;
            if (n == 0)
            {
                for (int i = 0; i < data.Count; i++)
                {
                    if (data[i].Visible && data[i].Values != null && data[i].Values.Length > n)
                    {
                        n = data[i].Values.Length;
                    }
                }

                n = Math.Min(n, FluentChartLimits.MaxCategoryCount);
            }

            if (n < 3)
            {
                return;
            }

            double sharedLo = double.NaN;
            double sharedHi = double.NaN;
            if (SharedScale)
            {
                for (int i = 0; i < data.Count; i++)
                {
                    if (!data[i].Visible || data[i].Values == null)
                    {
                        continue;
                    }

                    for (int j = 0; j < data[i].Values.Length && j < n; j++)
                    {
                        double v = data[i].Values[j];
                        if (!ChartScale.IsFinite(v))
                        {
                            continue;
                        }

                        if (!ChartScale.IsFinite(sharedLo) || v < sharedLo)
                        {
                            sharedLo = v;
                        }

                        if (!ChartScale.IsFinite(sharedHi) || v > sharedHi)
                        {
                            sharedHi = v;
                        }
                    }
                }

                ChartScale scale = ChartScale.Create(
                    ChartScale.IsFinite(sharedLo) ? sharedLo : 0,
                    ChartScale.IsFinite(sharedHi) ? sharedHi : 1,
                    Math.Max(2, GridLevels - 1));
                sharedLo = scale.Lo;
                sharedHi = scale.Hi;
            }

            for (int i = 0; i < n; i++)
            {
                RadarAxis axis = new RadarAxis();
                axis.Angle = -90 + i * 360.0 / n;
                FluentRadarIndicator ind = Indicators != null && i < Indicators.Count ? Indicators[i] : null;
                axis.Name = ind != null && !string.IsNullOrEmpty(ind.Name)
                    ? ind.Name
                    : UiText.Format("ChartSeriesFallback", i + 1);

                double lo;
                double hi;
                if (SharedScale)
                {
                    lo = sharedLo;
                    hi = sharedHi;
                }
                else
                {
                    lo = ind != null && ChartScale.IsFinite(ind.Minimum) ? ind.Minimum : double.NaN;
                    hi = ind != null && ChartScale.IsFinite(ind.Maximum) ? ind.Maximum : double.NaN;
                    if (!ChartScale.IsFinite(lo) || !ChartScale.IsFinite(hi))
                    {
                        for (int s = 0; s < data.Count; s++)
                        {
                            if (!data[s].Visible || data[s].Values == null || i >= data[s].Values.Length)
                            {
                                continue;
                            }

                            double v = data[s].Values[i];
                            if (!ChartScale.IsFinite(v))
                            {
                                continue;
                            }

                            if (!ChartScale.IsFinite(lo) || v < lo)
                            {
                                lo = v;
                            }

                            if (!ChartScale.IsFinite(hi) || v > hi)
                            {
                                hi = v;
                            }
                        }
                    }

                    if (!ChartScale.IsFinite(lo) || !ChartScale.IsFinite(hi))
                    {
                        lo = 0;
                        hi = 1;
                    }

                    if (hi <= lo)
                    {
                        hi = lo + 1;
                    }
                }

                if (ind != null)
                {
                    if (SharedScale && ChartScale.IsFinite(ind.Minimum))
                    {
                        lo = Math.Min(lo, ind.Minimum);
                    }

                    if (SharedScale && ChartScale.IsFinite(ind.Maximum))
                    {
                        hi = Math.Max(hi, ind.Maximum);
                    }
                }

                axis.Lo = lo;
                axis.Hi = hi;
                _axes.Add(axis);
            }
        }

        private double RadiusAt(int axisIndex, double value, double progress)
        {
            RadarAxis axis = _axes[axisIndex];
            double span = axis.Hi - axis.Lo;
            double t = span > 0 ? (value - axis.Lo) / span : 0;
            t = ChartMath.Bound(t, 0, 1, 0) * progress;
            return _radius * t;
        }

        private Point PointAt(int axisIndex, double radius)
        {
            double rad = _axes[axisIndex].Angle * Math.PI / 180;
            return new Point(_center.X + Math.Cos(rad) * radius, _center.Y + Math.Sin(rad) * radius);
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            Rect plot = frame.Plot;
            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            BuildAxes();
            if (_axes.Count < 3)
            {
                FormattedText empty = ChartDrawing.Text(this, UiText.Get("ChartEmpty"), FluentTypography.BodySize,
                    FontWeights.Normal, palette.TextFillTertiary, Math.Max(40, plot.Width));
                drawingContext.DrawText(empty, new Point(plot.Left + (plot.Width - empty.Width) / 2, plot.Top + (plot.Height - empty.Height) / 2));
                return;
            }

            _center = new Point(plot.Left + plot.Width / 2, plot.Top + plot.Height / 2);
            _radius = Math.Min(plot.Width, plot.Height) / 2 - 34;
            if (_radius < FluentChartLimits.MinPlotSize)
            {
                return;
            }

            Pen gridPen = ChartDrawing.Pen(palette.DividerStrokeDefault, 1, FluentChartDash.Solid);
            int levels = GridLevels;
            for (int level = 1; level <= levels; level++)
            {
                double r = _radius * level / levels;
                if (Shape == FluentChartRadarShape.Circle)
                {
                    drawingContext.DrawEllipse(null, gridPen, _center, r, r);
                }
                else
                {
                    var pts = new List<Point>();
                    for (int i = 0; i < _axes.Count; i++)
                    {
                        pts.Add(PointAt(i, r));
                    }

                    drawingContext.DrawGeometry(null, gridPen, Poly(pts));
                }
            }

            for (int i = 0; i < _axes.Count; i++)
            {
                drawingContext.DrawLine(gridPen, _center, PointAt(i, _radius));
                // 居中对齐时 WPF 把行排在 MaxTextWidth 框内，按 ft.Width 定位会整体右偏 (140−字宽)/2，
                // 这里按字宽排版再手动居中
                FormattedText ft = ChartDrawing.Text(this, _axes[i].Name, FluentTypography.CaptionSize, FontWeights.Normal,
                    palette.TextFillSecondary, 140);
                Point outer = PointAt(i, _radius + 8 + ft.Height / 2);
                double x = outer.X;
                double dy = Math.Sin(_axes[i].Angle * Math.PI / 180);
                double y = outer.Y + (dy > 0.3 ? ft.Height / 2 : dy < -0.3 ? -ft.Height / 2 : 0);
                drawingContext.DrawText(ft, new Point(x - ft.Width / 2, y - ft.Height / 2));
            }

            List<ChartData> data = Data;
            for (int s = 0; s < data.Count; s++)
            {
                ChartData series = data[s];
                if (!series.Visible || series.Values == null)
                {
                    continue;
                }

                Color color = series.Stroke is SolidColorBrush ? ((SolidColorBrush)series.Stroke).Color : SeriesColor(s);
                var pts = new List<Point>();
                var missing = new List<bool>();
                for (int i = 0; i < _axes.Count; i++)
                {
                    double v = i < series.Values.Length ? series.Values[i] : double.NaN;
                    bool gap = !ChartScale.IsFinite(v);
                    pts.Add(PointAt(i, gap ? 0 : RadiusAt(i, v, progress)));
                    missing.Add(gap);
                }

                Geometry geo = Poly(pts);
                if (ShowAreaFill)
                {
                    drawingContext.DrawGeometry(ChartDrawing.Brush(color, AreaOpacity), null, geo);
                }

                drawingContext.DrawGeometry(null, ChartDrawing.Pen(series.Stroke ?? ChartDrawing.Brush(color), 1.6, series.Dash), geo);

                if (ShowMarker)
                {
                    for (int i = 0; i < pts.Count; i++)
                    {
                        if (missing[i])
                        {
                            continue;
                        }

                        drawingContext.DrawGeometry(ChartDrawing.Brush(color), null,
                            ChartMath.Symbol(FluentChartSymbol.Circle, pts[i], MarkerRadius * progress));
                    }
                }
            }
        }

        private static Geometry Poly(List<Point> pts)
        {
            var fig = new PathFigure { StartPoint = pts[0], IsClosed = true };
            for (int i = 1; i < pts.Count; i++)
            {
                fig.Segments.Add(new LineSegment(pts[i], true));
            }

            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return geo;
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            if (_axes.Count < 3 || _radius <= 0)
            {
                return ChartHit.None;
            }

            double dx = dip.X - _center.X;
            double dy = dip.Y - _center.Y;
            if (Math.Sqrt(dx * dx + dy * dy) > _radius + 24)
            {
                return ChartHit.None;
            }

            double angle = Math.Atan2(dy, dx) * 180 / Math.PI + 90;
            while (angle < 0)
            {
                angle += 360;
            }

            int n = _axes.Count;
            int idx = (int)Math.Round(angle / (360.0 / n)) % n;
            var hit = ChartHit.None;
            hit.SeriesIndex = 0;
            hit.PointIndex = idx;
            return hit;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            if (hit.PointIndex < 0 || hit.PointIndex >= _axes.Count)
            {
                return null;
            }

            int axis = hit.PointIndex;
            var rows = new List<ChartTipRow>();
            rows.Add(new ChartTipRow(_axes[axis].Name));
            List<ChartData> data = Data;
            for (int s = 0; s < data.Count; s++)
            {
                ChartData series = data[s];
                if (!series.Visible || series.Values == null || axis >= series.Values.Length)
                {
                    continue;
                }

                rows.Add(new ChartTipRow(series.Name + "  " + ChartFormat.Value(series.Values[axis], AxisTickLabelFormat),
                    ChartDrawing.Brush(SeriesColor(s))));
            }

            return rows;
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                var ci = CultureInfo.InvariantCulture;
                if (_axes.Count == 0)
                {
                    return base.DebugLayoutInfo + " radar=none";
                }

                return base.DebugLayoutInfo + " radar=" + _axes.Count.ToString(ci) + "a"
                    + (SharedScale ? " shared" : " per") + " a0=" + _axes[0].Angle.ToString("0.##", ci)
                    + " a1=" + (_axes.Count > 1 ? _axes[1].Angle.ToString("0.##", ci) : "-");
            }
        }
    }
}
