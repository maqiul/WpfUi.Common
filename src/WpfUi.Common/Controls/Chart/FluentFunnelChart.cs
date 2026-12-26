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
    /// 漏斗图：按值降序 / 升序 / 原序铺层，宽度取值的线性映射。
    /// 百分比口径写死为<b>相对上一层</b>（与 ECharts 的相对最大值不同），首层恒 100%。
    /// </summary>
    [ToolboxItem(true)]
    [Description("漏斗图。")]
    public class FluentFunnelChart : FluentChart
    {
        private readonly List<FunnelLayer> _layers = new List<FunnelLayer>();
        private Rect _plotRect;
        private double _bandCx;

        #region 依赖属性

        /// <summary>层排序方式。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartFunnelSort.Descending)]
        public static readonly DependencyProperty SortOrderProperty = DependencyProperty.Register(
            "SortOrder", typeof(FluentChartFunnelSort), typeof(FluentFunnelChart),
            new FrameworkPropertyMetadata(FluentChartFunnelSort.Descending, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public FluentChartFunnelSort SortOrder
        {
            get { return (FluentChartFunnelSort)GetValue(SortOrderProperty); }
            set { SetValue(SortOrderProperty, value); }
        }

        /// <summary>层形状。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartFunnelShape.Trapezoid)]
        public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
            "Shape", typeof(FluentChartFunnelShape), typeof(FluentFunnelChart),
            new FrameworkPropertyMetadata(FluentChartFunnelShape.Trapezoid, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public FluentChartFunnelShape Shape
        {
            get { return (FluentChartFunnelShape)GetValue(ShapeProperty); }
            set { SetValue(ShapeProperty, value); }
        }

        /// <summary>最小值对应的宽度百分比，夹 1..100；与 <see cref="MaxSize" /> 冲突时互换。</summary>
        [Category("Fluent UI")]
        [DefaultValue(10.0)]
        public static readonly DependencyProperty MinSizeProperty = DependencyProperty.Register(
            "MinSize", typeof(double), typeof(FluentFunnelChart),
            new FrameworkPropertyMetadata(10.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceSize));

        public double MinSize
        {
            get { return (double)GetValue(MinSizeProperty); }
            set { SetValue(MinSizeProperty, value); }
        }

        /// <summary>最大值对应的宽度百分比，夹 1..100。</summary>
        [Category("Fluent UI")]
        [DefaultValue(100.0)]
        public static readonly DependencyProperty MaxSizeProperty = DependencyProperty.Register(
            "MaxSize", typeof(double), typeof(FluentFunnelChart),
            new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceSize));

        public double MaxSize
        {
            get { return (double)GetValue(MaxSizeProperty); }
            set { SetValue(MaxSizeProperty, value); }
        }

        private static object CoerceSize(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 1, 100, 10);
        }

        /// <summary>层间距 DIP，夹 0..32。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2.0)]
        public static readonly DependencyProperty LayerGapProperty = DependencyProperty.Register(
            "LayerGap", typeof(double), typeof(FluentFunnelChart),
            new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceGap));

        public double LayerGap
        {
            get { return (double)GetValue(LayerGapProperty); }
            set { SetValue(LayerGapProperty, value); }
        }

        private static object CoerceGap(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 32, 2);
        }

        /// <summary>是否在层左侧写层名（带引线）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowLabelProperty = DependencyProperty.Register(
            "ShowLabel", typeof(bool), typeof(FluentFunnelChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public bool ShowLabel
        {
            get { return (bool)GetValue(ShowLabelProperty); }
            set { SetValue(ShowLabelProperty, value); }
        }

        /// <summary>是否在层右侧写相对上一层的百分比。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowPercentProperty = DependencyProperty.Register(
            "ShowPercent", typeof(bool), typeof(FluentFunnelChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public bool ShowPercent
        {
            get { return (bool)GetValue(ShowPercentProperty); }
            set { SetValue(ShowPercentProperty, value); }
        }

        private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentFunnelChart)d;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        #endregion

        internal struct FunnelLayer
        {
            public string Name;
            public double Value;
            public double TopWidth;
            public double BottomWidth;
            public double Y;
            public double Height;
            public double PercentOfPrev;
        }

        /// <summary>层数据（含排序与宽度映射），绘制与命中共用。</summary>
        private void BuildLayers(Rect plot, double progress)
        {
            _layers.Clear();
            List<ChartData> data = Data;
            ChartData series = null;
            for (int i = 0; i < data.Count; i++)
            {
                if (data[i].Visible && data[i].Values != null && data[i].Values.Length > 0)
                {
                    series = data[i];
                    break;
                }
            }

            if (series == null)
            {
                return;
            }

            var pairs = new List<FunnelLayer>();
            for (int i = 0; i < series.Values.Length; i++)
            {
                double v = series.Values[i];
                if (!ChartScale.IsFinite(v) || v < 0)
                {
                    continue;
                }

                var layer = new FunnelLayer();
                layer.Name = series.Labels != null && i < series.Labels.Length && !string.IsNullOrEmpty(series.Labels[i])
                    ? series.Labels[i]
                    : UiText.Format("ChartSeriesFallback", i + 1);
                layer.Value = v;
                pairs.Add(layer);
            }

            if (pairs.Count == 0)
            {
                return;
            }

            if (SortOrder == FluentChartFunnelSort.Descending)
            {
                pairs.Sort(delegate (FunnelLayer a, FunnelLayer b)
                {
                    return b.Value.CompareTo(a.Value);
                });
            }
            else if (SortOrder == FluentChartFunnelSort.Ascending)
            {
                pairs.Sort(delegate (FunnelLayer a, FunnelLayer b)
                {
                    return a.Value.CompareTo(b.Value);
                });
            }

            double min = double.MaxValue;
            double max = 0;
            for (int i = 0; i < pairs.Count; i++)
            {
                if (pairs[i].Value < min)
                {
                    min = pairs[i].Value;
                }

                if (pairs[i].Value > max)
                {
                    max = pairs[i].Value;
                }
            }

            double lo = MinSize;
            double hi = MaxSize;
            if (lo > hi)
            {
                double swap = lo;
                lo = hi;
                hi = swap;
            }

            double span = max - min;
            var arr = pairs.ToArray();
            for (int i = 0; i < arr.Length; i++)
            {
                double t = span > 0 ? (arr[i].Value - min) / span : 1;
                arr[i].TopWidth = plot.Width * (lo + (hi - lo) * t) / 100 * progress;
            }

            double gap = Math.Min(LayerGap, plot.Height / Math.Max(1, arr.Length) / 4);
            double band = (plot.Height - gap * (arr.Length - 1)) / arr.Length;
            for (int i = 0; i < arr.Length; i++)
            {
                double next = i + 1 < arr.Length ? arr[i + 1].TopWidth : arr[i].TopWidth;
                arr[i].Y = plot.Top + i * (band + gap);
                arr[i].Height = Math.Max(1, band * progress);
                arr[i].BottomWidth = Shape == FluentChartFunnelShape.Rectangle ? arr[i].TopWidth : next;
                arr[i].PercentOfPrev = i == 0 || arr[i - 1].Value <= 0
                    ? 100
                    : arr[i].Value / arr[i - 1].Value * 100;
            }

            _layers.AddRange(arr);
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            _plotRect = frame.Plot;
            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            BuildLayers(frame.Plot, progress);
            if (_layers.Count == 0)
            {
                return;
            }

            // 层名与百分比各占一条侧栏：先按最宽标签收口带区，最宽层的层名才不会被裁到控件外
            double nameWidth = 0;
            if (ShowLabel)
            {
                foreach (FunnelLayer probe in _layers)
                {
                    FormattedText ft = ChartDrawing.Text(this, probe.Name, FluentTypography.CaptionSize,
                        FontWeights.Normal, palette.TextFillSecondary, 120);
                    nameWidth = Math.Max(nameWidth, ft.Width);
                }
            }
            double leftGut = ShowLabel ? Math.Min(nameWidth + 26, frame.Plot.Width * 0.4) : 0;
            double rightGut = ShowPercent ? Math.Min(62, frame.Plot.Width * 0.2) : 0;
            double avail = Math.Max(40, frame.Plot.Width - leftGut - rightGut);
            double scale = avail / Math.Max(1, frame.Plot.Width);
            if (scale < 1)
            {
                for (int i = 0; i < _layers.Count; i++)
                {
                    FunnelLayer layer = _layers[i];
                    layer.TopWidth *= scale;
                    layer.BottomWidth *= scale;
                    _layers[i] = layer;
                }
            }
            _bandCx = frame.Plot.Left + leftGut + avail / 2;

            ChartHit hover = HoverHit;
            int selected = SelectedPoint;
            for (int i = 0; i < _layers.Count; i++)
            {
                FunnelLayer layer = _layers[i];
                Color color = ChartPalette.Series(i, IsDark);
                double cx = _bandCx;
                Geometry geo;
                if (Shape == FluentChartFunnelShape.Rectangle)
                {
                    geo = new RectangleGeometry(new Rect(cx - layer.TopWidth / 2, layer.Y, layer.TopWidth, layer.Height));
                }
                else
                {
                    var fig = new PathFigure { StartPoint = new Point(cx - layer.TopWidth / 2, layer.Y), IsClosed = true };
                    fig.Segments.Add(new LineSegment(new Point(cx + layer.TopWidth / 2, layer.Y), true));
                    fig.Segments.Add(new LineSegment(new Point(cx + layer.BottomWidth / 2, layer.Y + layer.Height), true));
                    fig.Segments.Add(new LineSegment(new Point(cx - layer.BottomWidth / 2, layer.Y + layer.Height), true));
                    var path = new PathGeometry();
                    path.Figures.Add(fig);
                    path.Freeze();
                    geo = path;
                }

                byte alpha = hover.PointIndex == i || selected == i ? (byte)255 : (byte)215;
                drawingContext.DrawGeometry(ChartDrawing.Brush(ChartPalette.WithAlpha(color, alpha)), null, geo);

                double midY = layer.Y + layer.Height / 2;
                if (ShowLabel)
                {
                    // 手动按 ft.Width 右贴边定位，必须左对齐取墨宽；Right 对齐会让墨落到定位框右缘，窄层时压到百分比上
                    FormattedText ft = ChartDrawing.Text(this, layer.Name, FluentTypography.CaptionSize, FontWeights.Normal,
                        palette.TextFillSecondary, 120);
                    double edge = cx - Math.Max(layer.TopWidth, layer.BottomWidth) / 2;
                    DrawLeader(drawingContext, palette, new Point(edge - 4, midY), new Point(edge - 12, midY));
                    DrawLeader(drawingContext, palette, new Point(edge - 12, midY), new Point(edge - 16, midY - ft.Height / 2 - 2));
                    drawingContext.DrawText(ft, new Point(edge - 18 - ft.Width, midY - ft.Height / 2));
                }

                if (ShowPercent)
                {
                    var ci = CultureInfo.CurrentCulture;
                    string pct = layer.PercentOfPrev.ToString("0.#", ci) + "%";
                    FormattedText ft = ChartDrawing.Text(this, pct, FluentTypography.CaptionSize, FontWeights.SemiBold,
                        palette.TextFillPrimary, 80, TextAlignment.Left);
                    double edge = cx + Math.Max(layer.TopWidth, layer.BottomWidth) / 2;
                    DrawLeader(drawingContext, palette, new Point(edge + 4, midY), new Point(edge + 12, midY));
                    drawingContext.DrawText(ft, new Point(edge + 16, midY - ft.Height / 2));
                }
            }
        }

        private static void DrawLeader(DrawingContext dc, FluentPalette palette, Point a, Point b)
        {
            dc.DrawLine(ChartDrawing.Pen(palette.DividerStrokeDefault, 1, FluentChartDash.Solid), a, b);
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            for (int i = 0; i < _layers.Count; i++)
            {
                FunnelLayer layer = _layers[i];
                if (dip.Y < layer.Y || dip.Y > layer.Y + layer.Height)
                {
                    continue;
                }

                double width = Math.Max(layer.TopWidth, layer.BottomWidth) / 2;
                double cx = _bandCx;
                if (dip.X >= cx - width && dip.X <= cx + width)
                {
                    var hit = ChartHit.None;
                    hit.ItemIndex = i;
                    hit.PointIndex = i;
                    return hit;
                }
            }

            return ChartHit.None;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            if (hit.PointIndex < 0 || hit.PointIndex >= _layers.Count)
            {
                return null;
            }

            FunnelLayer layer = _layers[hit.PointIndex];
            var rows = new List<ChartTipRow>();
            var ci = CultureInfo.CurrentCulture;
            string percent = layer.PercentOfPrev.ToString("0.#", ci) + "%";
            rows.Add(new ChartTipRow(layer.Name + " = " + ChartFormat.Value(layer.Value, AxisTickLabelFormat)
                + " (" + UiText.Format("ChartLayerOf", percent) + ")",
                ChartDrawing.Brush(ChartPalette.Series(hit.PointIndex, IsDark))));
            return rows;
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return _layers.Count - 1;
        }

        public override string GetAccessibleSummary()
        {
            if (_layers.Count == 0)
            {
                return UiText.Get("ChartEmpty");
            }

            double total = 0;
            for (int i = 0; i < _layers.Count; i++)
            {
                total += _layers[i].Value;
            }

            return _layers.Count + " " + UiText.Get("ChartTotal") + " " + ChartFormat.Value(total, AxisTickLabelFormat)
                + " / " + _layers[0].Name + " " + ChartFormat.Value(_layers[0].Value, AxisTickLabelFormat);
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                var ci = CultureInfo.InvariantCulture;
                return base.DebugLayoutInfo + " funnel=" + _layers.Count.ToString(ci) + " " + Shape
                    + " " + SortOrder + " gap=" + LayerGap.ToString("0.#", ci);
            }
        }
    }
}
