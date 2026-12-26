using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 饼图 / 环形图 / 南丁格尔玫瑰：单序列按值分扇区，悬停与选中扇区可外移，
    /// 标签外侧引线、空间不足自动退内侧、再不足不画（顺序固定）。
    /// </summary>
    [ToolboxItem(true)]
    [Description("饼图/环形图。")]
    public class FluentPieChart : FluentChart
    {
        private readonly List<PieSlice> _slices = new List<PieSlice>();

        private Point _center;
        private double _outerRadius;
        private double _innerRadius;

        #region 依赖属性

        /// <summary>内径比例：0 是饼、0.6 是环，夹 0..0.95。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.0)]
        public static readonly DependencyProperty InnerRadiusRatioProperty = DependencyProperty.Register(
            "InnerRadiusRatio", typeof(double), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceInner));

        public double InnerRadiusRatio
        {
            get { return (double)GetValue(InnerRadiusRatioProperty); }
            set { SetValue(InnerRadiusRatioProperty, value); }
        }

        private static object CoerceInner(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 0.95, 0);
        }

        /// <summary>起始角（度），默认 12 点钟（-90）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-90.0)]
        public static readonly DependencyProperty StartAngleProperty = DependencyProperty.Register(
            "StartAngle", typeof(double), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(-90.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double StartAngle
        {
            get { return (double)GetValue(StartAngleProperty); }
            set { SetValue(StartAngleProperty, value); }
        }

        /// <summary>扇区间隙（度），夹 0..10；零值扇区不占间隙。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.0)]
        public static readonly DependencyProperty SectorGapDegreesProperty = DependencyProperty.Register(
            "SectorGapDegrees", typeof(double), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceGap));

        public double SectorGapDegrees
        {
            get { return (double)GetValue(SectorGapDegreesProperty); }
            set { SetValue(SectorGapDegreesProperty, value); }
        }

        private static object CoerceGap(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 10, 0);
        }

        /// <summary>扇区尺寸口径：常规饼 / 玫瑰角度版 / 玫瑰半径版。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSectorSizing.EqualAngle)]
        public static readonly DependencyProperty SectorSizingProperty = DependencyProperty.Register(
            "SectorSizing", typeof(FluentChartSectorSizing), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(FluentChartSectorSizing.EqualAngle, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartSectorSizing SectorSizing
        {
            get { return (FluentChartSectorSizing)GetValue(SectorSizingProperty); }
            set { SetValue(SectorSizingProperty, value); }
        }

        /// <summary>悬停 / 选中扇区外移比例（相对半径），夹 0..0.2。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.0)]
        public static readonly DependencyProperty ExplodeRatioProperty = DependencyProperty.Register(
            "ExplodeRatio", typeof(double), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceExplode));

        public double ExplodeRatio
        {
            get { return (double)GetValue(ExplodeRatioProperty); }
            set { SetValue(ExplodeRatioProperty, value); }
        }

        private static object CoerceExplode(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 0.2, 0);
        }

        /// <summary>标签位置；外侧空间不足自动退化内侧，再不画。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartLabelStyle.Outside)]
        public static readonly DependencyProperty LabelStyleProperty = DependencyProperty.Register(
            "LabelStyle", typeof(FluentChartLabelStyle), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(FluentChartLabelStyle.Outside, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartLabelStyle LabelStyle
        {
            get { return (FluentChartLabelStyle)GetValue(LabelStyleProperty); }
            set { SetValue(LabelStyleProperty, value); }
        }

        /// <summary>扇区标签里画百分比。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowPercentLabelProperty = DependencyProperty.Register(
            "ShowPercentLabel", typeof(bool), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowPercentLabel
        {
            get { return (bool)GetValue(ShowPercentLabelProperty); }
            set { SetValue(ShowPercentLabelProperty, value); }
        }

        /// <summary>扇区标签里画原始值。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty ShowValueLabelProperty = DependencyProperty.Register(
            "ShowValueLabel", typeof(bool), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowValueLabel
        {
            get { return (bool)GetValue(ShowValueLabelProperty); }
            set { SetValue(ShowValueLabelProperty, value); }
        }

        /// <summary>环心主文案，仅环形（<see cref="InnerRadiusRatio" /> &gt; 0）时绘制。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CenterTextProperty = DependencyProperty.Register(
            "CenterText", typeof(string), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string CenterText
        {
            get { return (string)GetValue(CenterTextProperty); }
            set { SetValue(CenterTextProperty, value); }
        }

        /// <summary>环心数值文案（如合计），仅环形时绘制。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CenterValueProperty = DependencyProperty.Register(
            "CenterValue", typeof(string), typeof(FluentPieChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string CenterValue
        {
            get { return (string)GetValue(CenterValueProperty); }
            set { SetValue(CenterValueProperty, value); }
        }

        /// <summary>可见扇区值之和。</summary>
        public double TotalValue
        {
            get
            {
                double sum = 0;
                for (int i = 0; i < _slices.Count; i++)
                {
                    sum += _slices[i].Value;
                }

                return sum;
            }
        }

        #endregion

        internal struct PieSlice
        {
            public int PointIndex;
            public double Value;
            public double A0;
            public double Sweep;
            public double R1;
            public string Label;
            public Color Color;
        }

        internal override void OnHoverChanged(ChartHit hit)
        {
            InvalidateVisual();
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return first == null || first.Values == null ? -1 : Math.Min(first.Values.Length, FluentChartLimits.MaxPointCount) - 1;
        }

        private void BuildSlices(double progress)
        {
            _slices.Clear();
            List<ChartData> data = Data;
            ChartData series = null;
            for (int i = 0; i < data.Count; i++)
            {
                if (data[i].Visible)
                {
                    series = data[i];
                    break;
                }
            }

            if (series == null || series.Values == null)
            {
                return;
            }

            var values = new List<double>();
            var labels = new List<string>();
            for (int i = 0; i < series.Values.Length; i++)
            {
                double v = series.Values[i];
                if (!ChartScale.IsFinite(v))
                {
                    continue;
                }

                if (v < 0)
                {
                    v = 0;
                }

                values.Add(v);
                labels.Add(series.Labels != null && i < series.Labels.Length && !string.IsNullOrEmpty(series.Labels[i])
                    ? series.Labels[i]
                    : UiText.Format("ChartSeriesFallback", i + 1));
            }

            int count = values.Count;
            if (count == 0)
            {
                return;
            }

            double sum = 0;
            double max = 0;
            int positive = 0;
            for (int i = 0; i < count; i++)
            {
                sum += values[i];
                if (values[i] > max)
                {
                    max = values[i];
                }

                if (values[i] > 0)
                {
                    positive++;
                }
            }

            double gap = SectorGapDegrees;
            double angleFor(int i)
            {
                if (SectorSizing == FluentChartSectorSizing.ValueRadius)
                {
                    return 360.0 / count;
                }

                return sum > 0 ? values[i] / sum * 360 : 360.0 / count;
            }

            double radiusFor(int i)
            {
                if (SectorSizing == FluentChartSectorSizing.EqualAngle || max <= 0)
                {
                    return 1;
                }

                return 0.3 + 0.7 * values[i] / max;
            }

            double cursor = StartAngle;
            for (int i = 0; i < count; i++)
            {
                double sweep = angleFor(i);
                double taken = values[i] > 0 ? gap : 0;
                double drawSweep = Math.Max(0, sweep - taken);
                var slice = new PieSlice();
                slice.PointIndex = i;
                slice.Value = values[i];
                slice.A0 = cursor + taken / 2;
                slice.Sweep = drawSweep * progress;
                slice.R1 = radiusFor(i);
                slice.Label = labels[i];
                slice.Color = ChartPalette.Series(i, IsDark);
                _slices.Add(slice);
                cursor += sweep;
            }
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            Rect plot = frame.Plot;
            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            BuildSlices(progress);

            double sum = 0;
            for (int i = 0; i < _slices.Count; i++)
            {
                sum += _slices[i].Value;
            }

            if (_slices.Count == 0 || sum <= 0)
            {
                FormattedText empty = ChartDrawing.Text(this, UiText.Get("ChartEmpty"), FluentTypography.BodySize,
                    FontWeights.Normal, palette.TextFillTertiary, Math.Max(40, plot.Width));
                drawingContext.DrawText(empty, new Point(plot.Left + (plot.Width - empty.Width) / 2, plot.Top + (plot.Height - empty.Height) / 2));
                return;
            }

            double reserve = LabelStyle == FluentChartLabelStyle.None ? 0.94 : 0.78;
            _center = new Point(plot.Left + plot.Width / 2, plot.Top + plot.Height / 2);
            _outerRadius = Math.Min(plot.Width, plot.Height) / 2 * reserve;
            _innerRadius = _outerRadius * InnerRadiusRatio;
            double explode = _outerRadius * ExplodeRatio;
            ChartHit hover = HoverHit;
            int selected = SelectedPoint;

            for (int i = 0; i < _slices.Count; i++)
            {
                PieSlice slice = _slices[i];
                if (slice.Sweep <= 0)
                {
                    continue;
                }

                Point offset = new Point(0, 0);
                if ((hover.PointIndex == i && hover.SeriesIndex >= 0) || selected == i)
                {
                    double mid = (slice.A0 + slice.Sweep / 2) * Math.PI / 180;
                    offset = new Point(Math.Cos(mid) * explode, Math.Sin(mid) * explode);
                }

                var center = new Point(_center.X + offset.X, _center.Y + offset.Y);
                double r1 = _outerRadius * slice.R1;
                Geometry geo = Sector(center, r1, _innerRadius * slice.R1, slice.A0, slice.Sweep);
                Color fill = ChartPalette.WithAlpha(slice.Color, 235);
                drawingContext.DrawGeometry(ChartDrawing.Brush(fill), ChartDrawing.Pen(palette.ControlSolidFillDefault, 1, FluentChartDash.Solid), geo);
            }

            DrawLabels(drawingContext, palette, sum);
            DrawCenter(drawingContext, palette);
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            if (_outerRadius <= 0 || _slices.Count == 0)
            {
                return ChartHit.None;
            }

            double dx = dip.X - _center.X;
            double dy = dip.Y - _center.Y;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r > _outerRadius * 1.15 || r < _innerRadius)
            {
                return ChartHit.None;
            }

            double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
            double rel = angle - StartAngle;
            while (rel < 0)
            {
                rel += 360;
            }

            double cursor = 0;
            for (int i = 0; i < _slices.Count; i++)
            {
                PieSlice slice = _slices[i];
                if (rel >= cursor && rel < cursor + slice.Sweep)
                {
                    var hit = ChartHit.None;
                    hit.SeriesIndex = 0;
                    hit.PointIndex = i;
                    return hit;
                }

                cursor += slice.Sweep;
            }

            return ChartHit.None;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            if (hit.PointIndex < 0 || hit.PointIndex >= _slices.Count)
            {
                return null;
            }

            PieSlice slice = _slices[hit.PointIndex];
            double total = TotalValue;
            var rows = new List<ChartTipRow>();
            rows.Add(new ChartTipRow(slice.Label, ChartDrawing.Brush(slice.Color)));
            rows.Add(new ChartTipRow("y  " + ChartFormat.Value(slice.Value, AxisTickLabelFormat)));
            if (total > 0)
            {
                rows.Add(new ChartTipRow(ChartFormat.Percent(slice.Value / total)));
            }

            return rows;
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                double sweepSum = 0;
                for (int i = 0; i < _slices.Count; i++)
                {
                    sweepSum += _slices[i].Sweep;
                }

                var ci = CultureInfo.InvariantCulture;
                string ring = _innerRadius > 0 ? " ring=" + (InnerRadiusRatio).ToString("0.###", ci) : string.Empty;
                return base.DebugLayoutInfo + " slices=" + _slices.Count.ToString(ci)
                    + " sweep=" + sweepSum.ToString("0.0#", ci) + ring;
            }
        }

        private void DrawLabels(DrawingContext dc, FluentPalette palette, double total)
        {
            if (LabelStyle == FluentChartLabelStyle.None || (!ShowPercentLabel && !ShowValueLabel))
            {
                return;
            }

            foreach (PieSlice slice in _slices)
            {
                if (slice.Sweep <= 0 || slice.Value <= 0)
                {
                    continue;
                }

                string text = BuildLabel(slice, total);
                double mid = (slice.A0 + slice.Sweep / 2) * Math.PI / 180;
                FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal,
                    palette.TextFillPrimary, 160);

                if (LabelStyle == FluentChartLabelStyle.Inside)
                {
                    TryDrawInside(dc, ft, slice, mid, palette, 0.62);
                    continue;
                }

                double r1 = _outerRadius * slice.R1;
                var anchor = new Point(_center.X + Math.Cos(mid) * r1, _center.Y + Math.Sin(mid) * r1);
                // 标签按侧外推（右半左缘贴环外、左半右缘贴环外），居中锚定会让长标签内半截压到环上
                double dir = Math.Cos(mid) >= 0 ? 1 : -1;
                double edgeX = _center.X + Math.Cos(mid) * (r1 + 12);
                double labelY = _center.Y + Math.Sin(mid) * (r1 + 12);
                Rect box = new Rect(dir > 0 ? edgeX : edgeX - ft.Width, labelY - ft.Height / 2, ft.Width, ft.Height);
                Rect bounds = Frame();
                if (bounds.Contains(box.TopLeft) && bounds.Contains(box.BottomRight))
                {
                    dc.DrawLine(ChartDrawing.Pen(palette.TextFillTertiary, 1, FluentChartDash.Solid), anchor,
                        new Point(edgeX, labelY));
                    dc.DrawText(ft, new Point(box.X, box.Y));
                    continue;
                }

                TryDrawInside(dc, ft, slice, mid, palette, 0.62);
            }
        }

        private void TryDrawInside(DrawingContext dc, FormattedText ft, PieSlice slice, double mid, FluentPalette palette, double at)
        {
            double r1 = _outerRadius * slice.R1;
            double rMid = (_innerRadius + r1) * at;
            var center = new Point(_center.X + Math.Cos(mid) * rMid, _center.Y + Math.Sin(mid) * rMid);
            if (ft.Width > Math.Max(12, r1 - _innerRadius))
            {
                return;
            }

            Color textColor = IsLight(slice.Color) ? Color.FromRgb(0x1a, 0x1a, 0x1a) : Colors.White;
            dc.DrawText(
                ChartDrawing.Text(this, ft.Text, FluentTypography.CaptionSize, FontWeights.Normal, textColor, 160),
                new Point(center.X - ft.Width / 2, center.Y - ft.Height / 2));
        }

        private static bool IsLight(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) > 168;
        }

        private Rect Frame()
        {
            return new Rect(0, 0, ActualWidth, ActualHeight);
        }

        private string BuildLabel(PieSlice slice, double total)
        {
            var parts = new List<string>();
            if (ShowPercentLabel && total > 0)
            {
                parts.Add(ChartFormat.Percent(slice.Value / total));
            }

            if (ShowValueLabel)
            {
                parts.Add(ChartFormat.Value(slice.Value, AxisTickLabelFormat));
            }

            return string.Join(" ", parts);
        }

        private void DrawCenter(DrawingContext dc, FluentPalette palette)
        {
            if (InnerRadiusRatio <= 0)
            {
                return;
            }

            bool hasValue = !string.IsNullOrEmpty(CenterValue);
            FormattedText value = hasValue
                ? ChartDrawing.Text(this, CenterValue, FluentTypography.BodyLargeSize, FontWeights.SemiBold,
                    palette.TextFillPrimary, Math.Max(20, _innerRadius * 1.6))
                : null;
            FormattedText caption = !string.IsNullOrEmpty(CenterText)
                ? ChartDrawing.Text(this, CenterText, FluentTypography.CaptionSize, FontWeights.Normal,
                    palette.TextFillTertiary, Math.Max(20, _innerRadius * 1.6))
                : null;
            double totalH = (value == null ? 0 : value.Height) + (caption == null ? 0 : caption.Height);
            double y = _center.Y - totalH / 2;
            if (value != null)
            {
                dc.DrawText(value, new Point(_center.X - value.Width / 2, y));
                y += value.Height;
            }

            if (caption != null)
            {
                dc.DrawText(caption, new Point(_center.X - caption.Width / 2, y));
            }
        }

        /// <summary>扇区几何：角度制、顺时针，内径为 0 时收成饼。</summary>
        private static Geometry Sector(Point center, double r1, double r0, double a0, double sweep)
        {
            sweep = Math.Min(359.999, sweep);
            double start = a0 * Math.PI / 180;
            double end = (a0 + sweep) * Math.PI / 180;
            var p1 = new Point(center.X + Math.Cos(start) * r1, center.Y + Math.Sin(start) * r1);
            var p2 = new Point(center.X + Math.Cos(end) * r1, center.Y + Math.Sin(end) * r1);
            bool large = sweep > 180;
            var fig = new PathFigure { StartPoint = p1, IsClosed = true };
            fig.Segments.Add(new ArcSegment(p2, new Size(r1, r1), 0, large, SweepDirection.Clockwise, true));
            if (r0 > 0.5)
            {
                var q1 = new Point(center.X + Math.Cos(end) * r0, center.Y + Math.Sin(end) * r0);
                var q0 = new Point(center.X + Math.Cos(start) * r0, center.Y + Math.Sin(start) * r0);
                fig.Segments.Add(new LineSegment(q1, true));
                fig.Segments.Add(new ArcSegment(q0, new Size(r0, r0), 0, large, SweepDirection.Counterclockwise, true));
                fig.Segments.Add(new LineSegment(p1, false));
            }
            else
            {
                fig.Segments.Add(new LineSegment(center, true));
            }

            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return geo;
        }
    }
}
