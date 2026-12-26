using System;
using System.Collections;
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
    /// K 线图（蜡烛图）：OHLC 区间序列、涨跌色按文化默认（中文红涨绿跌）、阳线空心、
    /// 成交量副图共享槽位与缩放窗口、十字光标与轴端气泡、日线向周 / 月聚合。
    /// </summary>
    [ToolboxItem(true)]
    [Description("K线/蜡烛图。")]
    public class FluentCandlestickChart : FluentCartesianChart
    {
        private readonly List<Candle> _candles = new List<Candle>();

        private Rect _volumeBand;
        private double _volumeMax;
        private Point _mouse;
        private bool _hasMouse;

        static FluentCandlestickChart()
        {
            // 行情图的滚动 / 缩放是主用法，默认开
            EnableZoomProperty.OverrideMetadata(typeof(FluentCandlestickChart), new FrameworkPropertyMetadata(true));
        }

        #region 依赖属性

        /// <summary>OHLC 区间序列；日期走 <c>XValuePath</c>（<c>DateTime</c>、OADate 或可解析文本），聚合按它分组。</summary>
        [Category("Data")]
        public static readonly DependencyProperty IntervalSeriesProperty = DependencyProperty.Register(
            "IntervalSeries", typeof(FluentChartIntervalSeries), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnIntervalChanged));

        public FluentChartIntervalSeries IntervalSeries
        {
            get { return (FluentChartIntervalSeries)GetValue(IntervalSeriesProperty); }
            set { SetValue(IntervalSeriesProperty, value); }
        }

        private static void OnIntervalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCandlestickChart chart = (FluentCandlestickChart)d;
            FluentChartIntervalSeries old = e.OldValue as FluentChartIntervalSeries;
            FluentChartIntervalSeries now = e.NewValue as FluentChartIntervalSeries;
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

        /// <summary>涨色；默认空值按 UI 文化取（中文红涨，其它绿涨）。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty RisingColorProperty = DependencyProperty.Register(
            "RisingColor", typeof(Color), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(Colors.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

        public Color RisingColor
        {
            get { return (Color)GetValue(RisingColorProperty); }
            set { SetValue(RisingColorProperty, value); }
        }

        /// <summary>跌色；默认空值按 UI 文化取。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty FallingColorProperty = DependencyProperty.Register(
            "FallingColor", typeof(Color), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(Colors.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

        public Color FallingColor
        {
            get { return (Color)GetValue(FallingColorProperty); }
            set { SetValue(FallingColorProperty, value); }
        }

        /// <summary>阳线空心（中文看盘习惯）；假则阳线实心。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty HollowRisingProperty = DependencyProperty.Register(
            "HollowRising", typeof(bool), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool HollowRising
        {
            get { return (bool)GetValue(HollowRisingProperty); }
            set { SetValue(HollowRisingProperty, value); }
        }

        /// <summary>影线粗细，夹 0.5..4。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1.0)]
        public static readonly DependencyProperty WickThicknessProperty = DependencyProperty.Register(
            "WickThickness", typeof(double), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceWick));

        public double WickThickness
        {
            get { return (double)GetValue(WickThicknessProperty); }
            set { SetValue(WickThicknessProperty, value); }
        }

        private static object CoerceWick(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.5, 4, 1);
        }

        /// <summary>实体宽度占槽宽比例，夹 0.2..1。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.7)]
        public static readonly DependencyProperty BodyWidthRatioProperty = DependencyProperty.Register(
            "BodyWidthRatio", typeof(double), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(0.7, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceBody));

        public double BodyWidthRatio
        {
            get { return (double)GetValue(BodyWidthRatioProperty); }
            set { SetValue(BodyWidthRatioProperty, value); }
        }

        private static object CoerceBody(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.2, 1, 0.7);
        }

        /// <summary>是否画成交量副图（共享横槽位与缩放窗口）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty ShowVolumeProperty = DependencyProperty.Register(
            "ShowVolume", typeof(bool), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowVolume
        {
            get { return (bool)GetValue(ShowVolumeProperty); }
            set { SetValue(ShowVolumeProperty, value); }
        }

        /// <summary>副图高度占绘图区比例，夹 0.05..0.5。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.22)]
        public static readonly DependencyProperty VolumeHeightRatioProperty = DependencyProperty.Register(
            "VolumeHeightRatio", typeof(double), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(0.22, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceVolumeRatio));

        public double VolumeHeightRatio
        {
            get { return (double)GetValue(VolumeHeightRatioProperty); }
            set { SetValue(VolumeHeightRatioProperty, value); }
        }

        private static object CoerceVolumeRatio(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0.05, 0.5, 0.22);
        }

        /// <summary>主图与副图间隙（DIP），夹 0..40。</summary>
        [Category("Fluent UI")]
        [DefaultValue(6.0)]
        public static readonly DependencyProperty VolumeGapProperty = DependencyProperty.Register(
            "VolumeGap", typeof(double), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceVolumeGap));

        public double VolumeGap
        {
            get { return (double)GetValue(VolumeGapProperty); }
            set { SetValue(VolumeGapProperty, value); }
        }

        private static object CoerceVolumeGap(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 40, 6);
        }

        /// <summary>是否画跟随鼠标的十字线。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowCrosshairProperty = DependencyProperty.Register(
            "ShowCrosshair", typeof(bool), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowCrosshair
        {
            get { return (bool)GetValue(ShowCrosshairProperty); }
            set { SetValue(ShowCrosshairProperty, value); }
        }

        /// <summary>十字线是否在轴端画数值气泡。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        public static readonly DependencyProperty CrosshairLabelProperty = DependencyProperty.Register(
            "CrosshairLabel", typeof(bool), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool CrosshairLabel
        {
            get { return (bool)GetValue(CrosshairLabelProperty); }
            set { SetValue(CrosshairLabelProperty, value); }
        }

        /// <summary>日线向周 / 月聚合；聚合口径：开=首日开、收=末日收、高取最大、低取最小、量求和。</summary>
        [Category("Data")]
        [DefaultValue(FluentChartCandlePeriod.None)]
        public static readonly DependencyProperty PeriodAggregationProperty = DependencyProperty.Register(
            "PeriodAggregation", typeof(FluentChartCandlePeriod), typeof(FluentCandlestickChart),
            new FrameworkPropertyMetadata(FluentChartCandlePeriod.None,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPeriodChanged));

        public FluentChartCandlePeriod PeriodAggregation
        {
            get { return (FluentChartCandlePeriod)GetValue(PeriodAggregationProperty); }
            set { SetValue(PeriodAggregationProperty, value); }
        }

        private static void OnPeriodChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCandlestickChart)d).RefreshData();
        }

        #endregion

        private void OnSeriesChangedHandler(object sender, EventArgs e)
        {
            RefreshData();
        }

        private struct Candle
        {
            public bool Valid;
            public double Open;
            public double High;
            public double Low;
            public double Close;
            public double Volume;
            public string Label;
            public DateTime? Date;
        }

        protected internal override bool UseSlotTip
        {
            get { return false; }
        }

        protected internal override bool RequiresZeroBase
        {
            get { return false; }
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            CartesianLayout layout = Layout;
            return layout == null ? -1 : layout.LastSlot;
        }

        internal override Rect OnMeasurePlot(Rect box, List<ChartData> data, int visibleCount, ChartFrame frame, out string insetInfo)
        {
            Rect plot = base.OnMeasurePlot(box, data, visibleCount, frame, out insetInfo);
            _volumeBand = Rect.Empty;
            CartesianLayout layout = Layout;
            if (layout == null || layout.Plot == Rect.Empty)
            {
                return plot;
            }

            if (ShowVolume && layout.Plot.Height > 90)
            {
                double band = layout.Plot.Height * VolumeHeightRatio;
                double gap = VolumeGap;
                layout.SubChartBand = band;
                layout.Plot = new Rect(layout.Plot.X, layout.Plot.Y, layout.Plot.Width, Math.Max(FluentChartLimits.MinPlotSize, layout.Plot.Height - band - gap));
                _volumeBand = new Rect(layout.Plot.X, layout.Plot.Bottom + gap, layout.Plot.Width, band);
                return layout.Plot;
            }

            layout.SubChartBand = 0;
            return plot;
        }

        internal override void OnDataRebuilt(List<ChartData> data)
        {
            _candles.Clear();
            data.Clear();
            FluentChartIntervalSeries series = IntervalSeries;
            if (series == null || series.ItemsSource == null)
            {
                return;
            }

            foreach (object item in series.ItemsSource)
            {
                Candle candle = new Candle();
                candle.Open = Read(series.OpenPath, item);
                candle.High = Read(series.HighPath, item);
                candle.Low = Read(series.LowPath, item);
                candle.Close = Read(series.ClosePath, item);
                candle.Volume = Read(series.VolumePath, item);
                candle.Valid = ChartScale.IsFinite(candle.Open) && ChartScale.IsFinite(candle.High)
                    && ChartScale.IsFinite(candle.Low) && ChartScale.IsFinite(candle.Close);
                candle.Label = ReadLabel(series, item);
                candle.Date = ReadDate(series, item);
                _candles.Add(candle);
            }

            if (PeriodAggregation != FluentChartCandlePeriod.None)
            {
                Aggregate();
            }

            var built = new ChartData();
            var closes = new double[_candles.Count];
            var lows = new double[_candles.Count];
            var highs = new double[_candles.Count];
            var labels = new string[_candles.Count];
            for (int i = 0; i < _candles.Count; i++)
            {
                Candle candle = _candles[i];
                closes[i] = candle.Valid ? candle.Close : double.NaN;
                lows[i] = candle.Valid ? candle.Low : double.NaN;
                highs[i] = candle.Valid ? candle.High : double.NaN;
                labels[i] = candle.Label;
            }

            built.SourceIndex = 0;
            built.Name = string.IsNullOrEmpty(series.Name) ? UiText.Get("ChartCandles") : series.Name;
            built.Visible = series.Visible;
            built.Owner = series;
            built.Values = closes;
            built.StackLow = lows;
            built.StackHigh = highs;
            built.RangesPinned = true;
            built.Labels = labels;
            built.XValues = new double[0];
            data.Add(built);
        }

        private void Aggregate()
        {
            var merged = new List<Candle>();
            DateTime? currentKey = null;
            for (int i = 0; i < _candles.Count; i++)
            {
                Candle candle = _candles[i];
                DateTime? key = PeriodKey(candle.Date);
                if (currentKey.HasValue && key.HasValue && currentKey.Value.Date == key.Value.Date)
                {
                    Candle head = merged[merged.Count - 1];
                    head.High = Math.Max(head.High, candle.High);
                    head.Low = Math.Min(head.Low, candle.Low);
                    head.Close = candle.Close;
                    if (ChartScale.IsFinite(candle.Volume))
                    {
                        head.Volume += candle.Volume;
                    }

                    merged[merged.Count - 1] = head;
                    continue;
                }

                currentKey = key;
                merged.Add(candle);
            }

            _candles.Clear();
            _candles.AddRange(merged);
        }

        private DateTime? PeriodKey(DateTime? date)
        {
            if (!date.HasValue)
            {
                return null;
            }

            DateTime d = date.Value;
            if (PeriodAggregation == FluentChartCandlePeriod.Month)
            {
                return new DateTime(d.Year, d.Month, 1);
            }

            int shift = d.DayOfWeek == DayOfWeek.Sunday ? 6 : (int)d.DayOfWeek - 1;
            return d.Date.AddDays(-shift);
        }

        private static string ReadLabel(FluentChartIntervalSeries series, object item)
        {
            if (!string.IsNullOrEmpty(series.LabelPath))
            {
                object raw = FluentListBinding.ReadValue(item, series.LabelPath);
                return raw == null ? string.Empty : raw.ToString();
            }

            return string.Empty;
        }

        private static DateTime? ReadDate(FluentChartIntervalSeries series, object item)
        {
            if (string.IsNullOrEmpty(series.XValuePath))
            {
                return null;
            }

            object raw = FluentListBinding.ReadValue(item, series.XValuePath);
            if (raw is DateTime)
            {
                return (DateTime)raw;
            }

            if (raw is string)
            {
                DateTime parsed;
                return DateTime.TryParse((string)raw, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed) ? parsed : (DateTime?)null;
            }

            double oa;
            if (TryDouble(raw, out oa) && oa > 25569 && oa < 2958466)
            {
                return DateTime.FromOADate(oa);
            }

            return null;
        }

        private static double Read(string path, object item)
        {
            double value;
            return !string.IsNullOrEmpty(path) && TryDouble(FluentListBinding.ReadValue(item, path), out value) ? value : double.NaN;
        }

        private static bool TryDouble(object raw, out double value)
        {
            value = double.NaN;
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

        private Color Rising => RisingColor.A > 0 ? RisingColor : ChartPalette.Rising(IsDark);

        private Color Falling => FallingColor.A > 0 ? FallingColor : ChartPalette.Falling(IsDark);

        internal override void OnRenderSeries(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
            if (layout.Plot == Rect.Empty || layout.Y == null || layout.NumericX || layout.Band <= 0)
            {
                return;
            }

            double progress = ChartMath.Bound(layout.Progress, 0.001, 1, 1);
            double bodyW = Math.Max(1, layout.Band * BodyWidthRatio);
            drawingContext.PushClip(new RectangleGeometry(layout.Plot));
            for (int slot = layout.FirstSlot; slot <= layout.LastSlot && slot < _candles.Count; slot++)
            {
                Candle candle = _candles[slot];
                if (!candle.Valid)
                {
                    continue;
                }

                double cx = layout.SlotCenterX(slot, layout);
                double anchor = candle.Open;
                bool rising = candle.Close >= candle.Open;
                Color color = rising ? Rising : Falling;
                Pen pen = ChartDrawing.Pen(color, rising && HollowRising ? 1.2 : WickThickness, FluentChartDash.Solid);
                double yOpen = layout.ValueToY(anchor, layout.Y, layout.Plot);
                double yHigh = layout.ValueToY(anchor + (candle.High - anchor) * progress, layout.Y, layout.Plot);
                double yLow = layout.ValueToY(anchor + (candle.Low - anchor) * progress, layout.Y, layout.Plot);
                double yClose = layout.ValueToY(anchor + (candle.Close - anchor) * progress, layout.Y, layout.Plot);
                drawingContext.DrawLine(pen, new Point(cx, yHigh), new Point(cx, yLow));
                double top = Math.Min(yOpen, yClose);
                double height = Math.Max(1, Math.Abs(yClose - yOpen));
                var body = new Rect(cx - bodyW / 2, top, bodyW, height);
                if (rising && HollowRising)
                {
                    drawingContext.DrawRectangle(null, ChartDrawing.Pen(color, 1.2, FluentChartDash.Solid), body);
                }
                else
                {
                    drawingContext.DrawRectangle(ChartDrawing.Brush(color), null, body);
                }
            }

            drawingContext.Pop();

            if (ShowVolume && _volumeBand != Rect.Empty)
            {
                _volumeMax = 0;
                for (int i = layout.FirstSlot; i <= layout.LastSlot && i < _candles.Count; i++)
                {
                    if (_candles[i].Valid && ChartScale.IsFinite(_candles[i].Volume) && _candles[i].Volume > _volumeMax)
                    {
                        _volumeMax = _candles[i].Volume;
                    }
                }

                if (_volumeMax > 0)
                {
                    Rect clip = _volumeBand;
                    clip.Inflate(0, 1);
                    drawingContext.PushClip(new RectangleGeometry(clip));
                    for (int i = layout.FirstSlot; i <= layout.LastSlot && i < _candles.Count; i++)
                    {
                        Candle candle = _candles[i];
                        if (!candle.Valid || !ChartScale.IsFinite(candle.Volume) || candle.Volume <= 0)
                        {
                            continue;
                        }

                        double cx = layout.SlotCenterX(i, layout);
                        double h = _volumeBand.Height * (candle.Volume / _volumeMax) * progress;
                        Color color = candle.Close >= candle.Open ? Rising : Falling;
                        drawingContext.DrawRectangle(
                            ChartDrawing.Brush(color, (byte)Math.Round(150 * progress)),
                            null,
                            new Rect(cx - bodyW / 2, _volumeBand.Bottom - h, bodyW, h));
                    }

                    drawingContext.Pop();
                }
            }
        }

        internal override void OnDrawOverlay(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
            if (!ShowCrosshair || !_hasMouse || layout.Plot == Rect.Empty)
            {
                return;
            }

            Point pos = _mouse;
            bool inside = pos.X >= layout.Plot.Left && pos.X <= layout.Plot.Right
                && pos.Y >= layout.Plot.Top && pos.Y <= layout.Plot.Bottom;
            if (!inside)
            {
                return;
            }

            Pen cross = ChartDrawing.Pen(palette.TextFillTertiary, 1, FluentChartDash.Dot);
            int slot = layout.SlotAtX(pos.X);
            double snapX = slot >= 0 ? layout.SlotCenterX(slot, layout) : pos.X;
            drawingContext.DrawLine(cross, new Point(snapX, layout.Plot.Top), new Point(snapX, layout.Plot.Bottom + layout.SubChartBand));
            drawingContext.DrawLine(cross, new Point(layout.Plot.Left, pos.Y), new Point(layout.Plot.Right, pos.Y));

            if (!CrosshairLabel || layout.Y == null)
            {
                return;
            }

            double value = layout.YToValue(pos.Y, layout.Y, layout.Plot);
            DrawBubble(drawingContext, palette, ChartFormat.Value(value, AxisTickLabelFormat),
                layout.Plot.Left - 4, pos.Y, true);
            if (slot >= 0 && layout.Labels != null && slot < layout.Labels.Count && !string.IsNullOrEmpty(layout.Labels[slot]))
            {
                DrawBubble(drawingContext, palette, layout.Labels[slot], snapX, layout.Plot.Bottom + layout.SubChartBand + 12, false);
            }
        }

        private void DrawBubble(DrawingContext dc, FluentPalette palette, string text, double centerX, double centerY, bool rightAlign)
        {
            FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal,
                palette.TextOnAccentPrimary, 160);
            double x = rightAlign ? centerX - ft.Width - 10 : centerX - ft.Width / 2;
            if (x < 1)
            {
                x = 1;
            }

            double y = centerY - ft.Height / 2;
            var bounds = new Rect(x - 5, y - 2, ft.Width + 10, ft.Height + 4);
            dc.DrawGeometry(palette.AccentFillDefaultBrush, null, ChartMath.RoundRect(bounds, 3));
            dc.DrawText(ft, new Point(x, y));
        }

        internal override ChartHit OnSeriesHitTest(Point dip, CartesianLayout layout)
        {
            if (layout.NumericX || layout.Band <= 0)
            {
                return ChartHit.None;
            }

            int slot = layout.SlotAtX(dip.X);
            if (slot < 0 || slot >= _candles.Count || !_candles[slot].Valid)
            {
                return ChartHit.None;
            }

            double cx = layout.SlotCenterX(slot, layout);
            double reach = Math.Max(6, layout.Band * BodyWidthRatio / 2 + 2);
            if (Math.Abs(dip.X - cx) > reach)
            {
                return ChartHit.None;
            }

            var hit = ChartHit.None;
            hit.SeriesIndex = 0;
            hit.PointIndex = slot;
            return hit;
        }

        internal override List<ChartTipRow> BuildItemTip(ChartHit hit)
        {
            if (hit.PointIndex < 0 || hit.PointIndex >= _candles.Count || !_candles[hit.PointIndex].Valid)
            {
                return null;
            }

            Candle candle = _candles[hit.PointIndex];
            CartesianLayout layout = Layout;
            string title = layout != null && layout.Labels != null && hit.PointIndex < layout.Labels.Count
                ? layout.Labels[hit.PointIndex]
                : UiText.Get("ChartCandles");
            bool rising = candle.Close >= candle.Open;
            var rows = new List<ChartTipRow>();
            rows.Add(new ChartTipRow(title));
            rows.Add(new ChartTipRow(UiText.Format("ChartOpen", ChartFormat.Value(candle.Open, AxisTickLabelFormat)), ChartDrawing.Brush(rising ? Rising : Falling)));
            rows.Add(new ChartTipRow(UiText.Format("ChartHigh", ChartFormat.Value(candle.High, AxisTickLabelFormat))));
            rows.Add(new ChartTipRow(UiText.Format("ChartLow", ChartFormat.Value(candle.Low, AxisTickLabelFormat))));
            rows.Add(new ChartTipRow(UiText.Format("ChartClose", ChartFormat.Value(candle.Close, AxisTickLabelFormat))));
            if (candle.Open != 0)
            {
                double change = (candle.Close - candle.Open) / Math.Abs(candle.Open) * 100;
                rows.Add(new ChartTipRow(UiText.Format("ChartChange", change.ToString("+0.##;-0.##;0.##", CultureInfo.CurrentCulture))));
            }

            if (ShowVolume && ChartScale.IsFinite(candle.Volume))
            {
                rows.Add(new ChartTipRow(UiText.Format("ChartVolume", ChartFormat.Value(candle.Volume, AxisTickLabelFormat))));
            }

            return rows;
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                string agg = PeriodAggregation == FluentChartCandlePeriod.None ? "raw"
                    : PeriodAggregation == FluentChartCandlePeriod.Week ? "week" : "month";
                return base.DebugLayoutInfo + " candle=" + agg + (_volumeBand != Rect.Empty ? "+vol" : string.Empty);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point pos = e.GetPosition(this);
            if (!_hasMouse || pos != _mouse)
            {
                _mouse = pos;
                _hasMouse = true;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hasMouse)
            {
                _hasMouse = false;
                InvalidateVisual();
            }
        }
    }
}
