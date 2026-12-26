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
    /// 仪表盘：刻度环 + 指示器（指针 / 进度环 / 无），多指示器为同心环。
    /// 角度映射 <c>Start..End</c> 默认 <c>-210..30</c>（ECharts 同款），空指示器时画表盘骨架。
    /// </summary>
    [ToolboxItem(true)]
    [Description("仪表盘。")]
    [DefaultProperty("Indicators")]
    public class FluentGaugeChart : FluentChart
    {
        private readonly List<FluentGaugeStop> _stops = new List<FluentGaugeStop>();
        private Point _center;
        private double _radius;

        #region 依赖属性

        /// <summary>指示器集合；空时只画表盘骨架（0..100 量程）。</summary>
        [Category("Data")]
        public static readonly DependencyProperty IndicatorsProperty = DependencyProperty.Register(
            "Indicators", typeof(FluentGaugeIndicatorCollection), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnIndicatorsChanged));

#if NETFRAMEWORK
        [System.ComponentModel.Editor(typeof(WpfUi.Common.Design.FluentGaugeIndicatorCollectionEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public FluentGaugeIndicatorCollection Indicators
        {
            get { return (FluentGaugeIndicatorCollection)GetValue(IndicatorsProperty); }
            set { SetValue(IndicatorsProperty, value); }
        }

        private static void OnIndicatorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGaugeChart chart = (FluentGaugeChart)d;
            FluentGaugeIndicatorCollection old = e.OldValue as FluentGaugeIndicatorCollection;
            FluentGaugeIndicatorCollection now = e.NewValue as FluentGaugeIndicatorCollection;
            if (old != null)
            {
                old.Changed -= chart.OnCollectionChanged;
            }

            if (now != null)
            {
                now.Changed += chart.OnCollectionChanged;
            }

            chart.InvalidateVisual();
        }

        /// <summary>分段色停靠点；offset 非递增时按 offset 排序后使用。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty ColorStopsProperty = DependencyProperty.Register(
            "ColorStops", typeof(FluentGaugeStopCollection), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnStopsChanged));

#if NETFRAMEWORK
        [System.ComponentModel.Editor(typeof(WpfUi.Common.Design.FluentGaugeStopCollectionEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public FluentGaugeStopCollection ColorStops
        {
            get { return (FluentGaugeStopCollection)GetValue(ColorStopsProperty); }
            set { SetValue(ColorStopsProperty, value); }
        }

        private static void OnStopsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGaugeChart chart = (FluentGaugeChart)d;
            FluentGaugeStopCollection old = e.OldValue as FluentGaugeStopCollection;
            FluentGaugeStopCollection now = e.NewValue as FluentGaugeStopCollection;
            if (old != null)
            {
                old.Changed -= chart.OnCollectionChanged;
            }

            if (now != null)
            {
                now.Changed += chart.OnCollectionChanged;
            }

            chart.InvalidateVisual();
        }

        private void OnCollectionChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>起始角（度）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-210.0)]
        public static readonly DependencyProperty StartAngleProperty = DependencyProperty.Register(
            "StartAngle", typeof(double), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(-210.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double StartAngle
        {
            get { return (double)GetValue(StartAngleProperty); }
            set { SetValue(StartAngleProperty, value); }
        }

        /// <summary>结束角（度），须大于起始角（倒置时自动交换）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(30.0)]
        public static readonly DependencyProperty EndAngleProperty = DependencyProperty.Register(
            "EndAngle", typeof(double), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(30.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double EndAngle
        {
            get { return (double)GetValue(EndAngleProperty); }
            set { SetValue(EndAngleProperty, value); }
        }

        /// <summary>指针类型。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartPointerType.Needle)]
        public static readonly DependencyProperty PointerTypeProperty = DependencyProperty.Register(
            "PointerType", typeof(FluentChartPointerType), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(FluentChartPointerType.Needle, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartPointerType PointerType
        {
            get { return (FluentChartPointerType)GetValue(PointerTypeProperty); }
            set { SetValue(PointerTypeProperty, value); }
        }

        /// <summary>分段数（刻度期望），nice 化后实际刻度数以域为准，夹 2..60。</summary>
        [Category("Fluent UI")]
        [DefaultValue(10)]
        public static readonly DependencyProperty SplitCountProperty = DependencyProperty.Register(
            "SplitCount", typeof(int), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(10, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceSplit));

        public int SplitCount
        {
            get { return (int)GetValue(SplitCountProperty); }
            set { SetValue(SplitCountProperty, value); }
        }

        private static object CoerceSplit(DependencyObject d, object baseValue)
        {
            int v = (int)baseValue;
            if (v < 2)
            {
                return 2;
            }

            return v > 60 ? 60 : v;
        }

        /// <summary>是否画刻度短线。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowTicksProperty = DependencyProperty.Register(
            "ShowTicks", typeof(bool), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowTicks
        {
            get { return (bool)GetValue(ShowTicksProperty); }
            set { SetValue(ShowTicksProperty, value); }
        }

        /// <summary>是否画分段线。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowSplitLinesProperty = DependencyProperty.Register(
            "ShowSplitLines", typeof(bool), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowSplitLines
        {
            get { return (bool)GetValue(ShowSplitLinesProperty); }
            set { SetValue(ShowSplitLinesProperty, value); }
        }

        /// <summary>是否画刻度数字。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowAxisLabelProperty = DependencyProperty.Register(
            "ShowAxisLabel", typeof(bool), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowAxisLabel
        {
            get { return (bool)GetValue(ShowAxisLabelProperty); }
            set { SetValue(ShowAxisLabelProperty, value); }
        }

        /// <summary>环带厚度相对半径，夹 0.02..0.5。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.16)]
        public static readonly DependencyProperty AxisBandRatioProperty = DependencyProperty.Register(
            "AxisBandRatio", typeof(double), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(0.16, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceBand));

        public double AxisBandRatio
        {
            get { return (double)GetValue(AxisBandRatioProperty); }
            set { SetValue(AxisBandRatioProperty, value); }
        }

        private static object CoerceBand(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.02, 0.5, 0.16);
        }

        /// <summary>最内环外沿相对半径，夹 0.2..0.95。默认 0.6：再高会把指示环挤成细条。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.6)]
        public static readonly DependencyProperty AxisBandInnerRatioProperty = DependencyProperty.Register(
            "AxisBandInnerRatio", typeof(double), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(0.6, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceInnerBand));

        public double AxisBandInnerRatio
        {
            get { return (double)GetValue(AxisBandInnerRatioProperty); }
            set { SetValue(AxisBandInnerRatioProperty, value); }
        }

        private static object CoerceInnerBand(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.2, 0.95, 0.6);
        }

        /// <summary>是否在环心显示读数。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowValueTextProperty = DependencyProperty.Register(
            "ShowValueText", typeof(bool), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowValueText
        {
            get { return (bool)GetValue(ShowValueTextProperty); }
            set { SetValue(ShowValueTextProperty, value); }
        }

        /// <summary>读数格式（<see cref="ChartFormat" /> 口径），空则自动。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty ValueTextFormatProperty = DependencyProperty.Register(
            "ValueTextFormat", typeof(string), typeof(FluentGaugeChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string ValueTextFormat
        {
            get { return (string)GetValue(ValueTextFormatProperty); }
            set { SetValue(ValueTextFormatProperty, value); }
        }

        #endregion

        /// <summary>值到角度（度）：Start..End 线性映射，值夹到量程内。</summary>
        internal double ValueAngleFor(double value, double lo, double hi)
        {
            double start = StartAngle;
            double end = EndAngle;
            if (end <= start)
            {
                double swap = start;
                start = end;
                end = swap;
            }

            double span = hi - lo;
            double t = span > 0 ? (value - lo) / span : 0;
            t = ChartMath.Bound(t, 0, 1, 0);
            return start + (end - start) * t;
        }

        private void RebuildStops()
        {
            _stops.Clear();
            FluentGaugeStopCollection collection = ColorStops;
            if (collection == null || collection.Count == 0)
            {
                return;
            }

            for (int i = 0; i < collection.Count; i++)
            {
                FluentGaugeStop stop = collection[i];
                if (stop == null || stop.Color.A == 0)
                {
                    continue;
                }

                _stops.Add(stop);
            }

            _stops.Sort(delegate (FluentGaugeStop a, FluentGaugeStop b)
            {
                return a.Offset.CompareTo(b.Offset);
            });
        }

        /// <summary>量程归一位置对应的分段色；无停靠点返回 <c>null</c>。</summary>
        internal Color? StopColorAt(double t)
        {
            if (_stops.Count == 0)
            {
                return null;
            }

            t = ChartMath.Bound(t, 0, 1, 0);
            Color picked = _stops[0].Color;
            for (int i = 0; i < _stops.Count; i++)
            {
                if (_stops[i].Offset <= t)
                {
                    picked = _stops[i].Color;
                }
                else
                {
                    break;
                }
            }

            return picked;
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            int count = Indicators != null ? Indicators.Count : 0;
            return count - 1;
        }

        /// <summary>表盘按指示器作画，空指示器也要出骨架，不走基类空态。</summary>
        protected internal override bool HasOwnContent
        {
            get { return true; }
        }

        /// <summary>WPF 枚举没有 Meter，取最接近的 ProgressBar。</summary>
        protected internal override System.Windows.Automation.Peers.AutomationControlType ChartAutomationControlType
        {
            get { return System.Windows.Automation.Peers.AutomationControlType.ProgressBar; }
        }

        /// <summary>读屏摘要给「名 = 值 / 量程」，无指示器时退回基类空态文案。</summary>
        public override string GetAccessibleSummary()
        {
            int count = Indicators != null ? Indicators.Count : 0;
            if (count == 0)
            {
                return UiText.Get("ChartEmpty");
            }

            var ci = CultureInfo.InvariantCulture;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++)
            {
                FluentGaugeIndicator indicator = Indicators[i];
                if (indicator == null)
                {
                    continue;
                }

                if (sb.Length > 0)
                {
                    sb.Append('；');
                }

                string label = string.IsNullOrEmpty(indicator.Name)
                    ? UiText.Format("ChartSeriesFallback", i + 1)
                    : indicator.Name;
                double ilo = ChartScale.IsFinite(indicator.Minimum) ? indicator.Minimum : 0;
                double ihi = ChartScale.IsFinite(indicator.Maximum) && indicator.Maximum > ilo ? indicator.Maximum : 100;
                sb.Append(label).Append(" = ")
                    .Append(ChartScale.IsFinite(indicator.Value) ? indicator.Value.ToString("0.###", ci) : "-")
                    .Append(" / ").Append(ilo.ToString("0.###", ci)).Append("..").Append(ihi.ToString("0.###", ci));
            }

            return sb.Length > 0 ? sb.ToString() : UiText.Get("ChartEmpty");
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            Rect plot = frame.Plot;
            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            RebuildStops();

            int count = Indicators != null ? Indicators.Count : 0;
            double lo = 0;
            double hi = 100;
            if (count > 0)
            {
                FluentGaugeIndicator first = Indicators[0];
                if (first != null)
                {
                    if (ChartScale.IsFinite(first.Minimum))
                    {
                        lo = first.Minimum;
                    }

                    if (ChartScale.IsFinite(first.Maximum) && first.Maximum > lo)
                    {
                        hi = first.Maximum;
                    }
                }
            }

            _center = new Point(plot.Left + plot.Width / 2, plot.Top + plot.Height / 2);
            _radius = Math.Min(plot.Width, plot.Height) / 2 - 26;
            if (_radius < FluentChartLimits.MinPlotSize)
            {
                return;
            }

            ChartScale scale = ChartScale.Create(lo, hi, lo, hi, Math.Max(2, SplitCount - 1));
            double dialLo = scale.Lo;
            double dialHi = scale.Hi;

            // 刻度环（外沿 = 半径，厚度 = AxisBandRatio）
            double bandOuter = _radius;
            double bandInner = _radius * (1 - AxisBandRatio);
            Pen track = ChartDrawing.Pen(palette.ControlFillTertiary, _radius * AxisBandRatio, FluentChartDash.Solid);
            drawingContext.DrawGeometry(null, track, Arc(_center, (bandOuter + bandInner) / 2, ValueAngleFor(dialLo, dialLo, dialHi), ValueAngleFor(dialHi, dialLo, dialHi)));

            Pen tickPen = ChartDrawing.Pen(palette.TextFillTertiary, 1, FluentChartDash.Solid);
            Pen splitPen = ChartDrawing.Pen(palette.DividerStrokeDefault, 1, FluentChartDash.Solid);
            for (int i = 0; i < scale.Ticks.Length; i++)
            {
                double tick = scale.Ticks[i];
                double angle = ValueAngleFor(tick, dialLo, dialHi);
                if (ShowSplitLines)
                {
                    drawingContext.DrawLine(splitPen, Polar(angle, bandInner), Polar(angle, bandOuter));
                }

                if (ShowTicks)
                {
                    Point a = Polar(angle, bandOuter + 1);
                    Point b = Polar(angle, bandOuter - _radius * AxisBandRatio * 0.45);
                    drawingContext.DrawLine(tickPen, a, b);
                }

                if (ShowAxisLabel)
                {
                    FormattedText ft = ChartDrawing.Text(this, ChartFormat.Value(tick, AxisTickLabelFormat), FluentTypography.CaptionSize,
                        FontWeights.Normal, palette.TextFillSecondary, 80);
                    Point p = Polar(angle, bandOuter + 12);
                    drawingContext.DrawText(ft, new Point(p.X - ft.Width / 2, p.Y - ft.Height / 2));
                }
            }

            double ringTop = bandInner;
            double ringFloor = _radius * AxisBandInnerRatio;
            double ringStep = count > 1 ? Math.Max(3, (ringTop - ringFloor) / count) : ringTop - ringFloor;
            for (int i = 0; i < count; i++)
            {
                FluentGaugeIndicator indicator = Indicators[i];
                if (indicator == null)
                {
                    continue;
                }

                double ilo = ChartScale.IsFinite(indicator.Minimum) ? indicator.Minimum : 0;
                double ihi = ChartScale.IsFinite(indicator.Maximum) && indicator.Maximum > ilo ? indicator.Maximum : 100;
                double outer = indicator.RadiusRatio > 0 && ChartScale.IsFinite(indicator.RadiusRatio)
                    ? _radius * ChartMath.Bound(indicator.RadiusRatio, 0.05, 1, 1)
                    : ringTop - i * ringStep;
                double thick = Math.Min(ringStep > 3 ? ringStep * 0.7 : ringStep, _radius * AxisBandRatio);
                double midR = outer - thick / 2;
                Color color = indicator.Color.A > 0 ? indicator.Color : SeriesColor(i);

                Pen ringTrack = ChartDrawing.Pen(palette.ControlFillTertiary, thick, FluentChartDash.Solid);
                drawingContext.DrawGeometry(null, ringTrack, Arc(_center, midR, ValueAngleFor(ilo, ilo, ihi), ValueAngleFor(ihi, ilo, ihi)));

                if (ChartScale.IsFinite(indicator.Value))
                {
                    DrawValueArc(drawingContext, _center, midR, ilo, ihi, indicator.Value, color, thick, progress);
                }
            }

            if (count > 0 && PointerType == FluentChartPointerType.Needle)
            {
                FluentGaugeIndicator first = Indicators[0];
                if (first != null && ChartScale.IsFinite(first.Value))
                {
                    double ilo = ChartScale.IsFinite(first.Minimum) ? first.Minimum : 0;
                    double ihi = ChartScale.IsFinite(first.Maximum) && first.Maximum > ilo ? first.Maximum : 100;
                    double angle = ValueAngleFor(first.Value, ilo, ihi);
                    double eased = ValueAngleFor(ilo, ilo, ihi) + (angle - ValueAngleFor(ilo, ilo, ihi)) * progress;
                    DrawNeedle(drawingContext, palette, eased, ringFloor * 0.94);
                }
            }

            if (ShowValueText && count > 0)
            {
                FluentGaugeIndicator first = Indicators[0];
                if (first != null && ChartScale.IsFinite(first.Value))
                {
                    string text = ChartFormat.Value(first.Value, ValueTextFormat);
                    FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.BodyLargeSize, FontWeights.SemiBold,
                        palette.TextFillPrimary, Math.Max(40, ringFloor * 1.4));
                    double y = PointerType == FluentChartPointerType.Needle ? _center.Y + _radius * 0.18 : _center.Y - ft.Height / 2;
                    drawingContext.DrawText(ft, new Point(_center.X - ft.Width / 2, y));
                    if (!string.IsNullOrEmpty(first.Name))
                    {
                        FormattedText name = ChartDrawing.Text(this, first.Name, FluentTypography.CaptionSize, FontWeights.Normal,
                            palette.TextFillTertiary, Math.Max(40, ringFloor * 1.4));
                        drawingContext.DrawText(name, new Point(_center.X - name.Width / 2, y + ft.Height + 2));
                    }
                }
            }
        }

        private void DrawValueArc(DrawingContext dc, Point center, double r, double lo, double hi, double value, Color color, double thick, double progress)
        {
            double t = hi > lo ? (value - lo) / (hi - lo) : 0;
            t = ChartMath.Bound(t, 0, 1, 0) * progress;
            double angleStart = ValueAngleFor(lo, lo, hi);
            double angleEnd = angleStart + (ValueAngleFor(hi, lo, hi) - angleStart) * t;
            if (_stops.Count > 0)
            {
                // 分段着色：按停靠点切弧，边界处换色
                double sweep = ValueAngleFor(hi, lo, hi) - angleStart;
                double cursor = 0;
                for (int i = 0; i < _stops.Count; i++)
                {
                    double stop = ChartMath.Bound(_stops[i].Offset, 0, 1, 0);
                    if (stop <= cursor)
                    {
                        continue;
                    }

                    double upto = Math.Min(stop, t);
                    if (upto > cursor)
                    {
                        dc.DrawGeometry(null, ChartDrawing.Pen(_stops[i].Color, thick, FluentChartDash.Solid),
                            Arc(center, r, angleStart + sweep * cursor, angleStart + sweep * upto));
                    }

                    cursor = stop;
                    if (cursor >= t)
                    {
                        break;
                    }
                }

                return;
            }

            Color eased = ChartPalette.WithAlpha(color, (byte)Math.Round(235 * progress));
            dc.DrawGeometry(null, ChartDrawing.Pen(eased, thick, FluentChartDash.Solid), Arc(center, r, angleStart, angleEnd));
        }

        private void DrawNeedle(DrawingContext dc, FluentPalette palette, double angle, double length)
        {
            Point tip = Polar(angle, length);
            Point back = Polar(angle + 180, length * 0.12);
            Point left = Polar(angle - 90, length * 0.035);
            Point right = Polar(angle + 90, length * 0.035);
            var fig = new PathFigure { StartPoint = tip, IsClosed = true };
            fig.Segments.Add(new LineSegment(right, true));
            fig.Segments.Add(new LineSegment(back, true));
            fig.Segments.Add(new LineSegment(left, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            dc.DrawGeometry(ChartDrawing.Brush(palette.TextFillPrimary), null, geo);
            dc.DrawEllipse(ChartDrawing.Brush(palette.TextFillPrimary), null, _center, 5, 5);
            dc.DrawEllipse(ChartDrawing.Brush(palette.ControlSolidFillDefault), null, _center, 2.5, 2.5);
        }

        private Point Polar(double angleDeg, double radius)
        {
            double rad = angleDeg * Math.PI / 180;
            return new Point(_center.X + Math.Cos(rad) * radius, _center.Y + Math.Sin(rad) * radius);
        }

        private static Geometry Arc(Point center, double r, double a0, double a1)
        {
            double sweep = a1 - a0;
            if (Math.Abs(sweep) < 0.05 || r <= 0)
            {
                return new PathGeometry();
            }

            bool clockwise = sweep > 0;
            sweep = Math.Min(Math.Abs(sweep), 359.99);
            Point p0 = new Point(center.X + Math.Cos(a0 * Math.PI / 180) * r, center.Y + Math.Sin(a0 * Math.PI / 180) * r);
            Point p1 = new Point(center.X + Math.Cos((a0 + (clockwise ? sweep : -sweep)) * Math.PI / 180) * r,
                center.Y + Math.Sin((a0 + (clockwise ? sweep : -sweep)) * Math.PI / 180) * r);
            var fig = new PathFigure { StartPoint = p0, IsClosed = false };
            fig.Segments.Add(new ArcSegment(p1, new Size(r, r), 0, sweep > 180, clockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return geo;
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            int count = Indicators != null ? Indicators.Count : 0;
            if (count == 0 || _radius <= 0)
            {
                return ChartHit.None;
            }

            double dx = dip.X - _center.X;
            double dy = dip.Y - _center.Y;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r > _radius + 24 || r < _radius * 0.2)
            {
                return ChartHit.None;
            }

            var hit = ChartHit.None;
            hit.SeriesIndex = 0;
            hit.PointIndex = 0;
            return hit;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            int count = Indicators != null ? Indicators.Count : 0;
            if (count == 0)
            {
                return null;
            }

            var rows = new List<ChartTipRow>();
            for (int i = 0; i < count; i++)
            {
                FluentGaugeIndicator indicator = Indicators[i];
                if (indicator == null)
                {
                    continue;
                }

                string label = string.IsNullOrEmpty(indicator.Name)
                    ? UiText.Format("ChartSeriesFallback", i + 1)
                    : indicator.Name;
                string value = ChartScale.IsFinite(indicator.Value)
                    ? ChartFormat.Value(indicator.Value, ValueTextFormat)
                    : ChartFormat.Value(double.NaN, ValueTextFormat);
                double ilo = ChartScale.IsFinite(indicator.Minimum) ? indicator.Minimum : 0;
                double ihi = ChartScale.IsFinite(indicator.Maximum) && indicator.Maximum > ilo ? indicator.Maximum : 100;
                string range = ChartFormat.Value(ilo, AxisTickLabelFormat) + ".." + ChartFormat.Value(ihi, AxisTickLabelFormat);
                Color color = indicator.Color.A > 0 ? indicator.Color : SeriesColor(i);
                rows.Add(new ChartTipRow(label + " = " + value + " / " + range, ChartDrawing.Brush(color)));
            }

            return rows.Count > 0 ? rows : null;
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                var ci = CultureInfo.InvariantCulture;
                return base.DebugLayoutInfo + " gauge=" + (Indicators != null ? Indicators.Count.ToString(ci) : "0")
                    + " " + StartAngle.ToString("0.#", ci) + ".." + EndAngle.ToString("0.#", ci)
                    + " stops=" + _stops.Count.ToString(ci);
            }
        }
    }
}
