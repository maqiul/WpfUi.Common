using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 笛卡尔系图表（折线 / 柱状 / 散点 / K 线 / 箱线）的公共层：坐标轴域与刻度、绘图区留白、
    /// 网格、堆叠计算、缩放平移与按槽位聚合的提示框。
    /// <para>
    /// 叶子只管 <see cref="OnRenderSeries" /> 与 <see cref="OnSeriesHitTest" />；轴怎么摆、域怎么取、
    /// 缩放窗口怎么夹，全部收敛在这里，保证同类图表的刻度断言可以共用一组期望值。
    /// </para>
    /// </summary>
    public abstract class FluentCartesianChart : FluentChart
    {
        private const double AxisPad = 6;
        private const double TickGap = 6;
        private const double AxisTitleBand = 18;
        private const double PlotPad = 8;
        private const double MinSlotLabelWidth = 44;
        private const double MinZoomSpan = 0.02;
        private const double PanSlop = 3;
        private const int LabelMeasureCap = 300;

        private CartesianLayout _layout;
        private Rect _measureBox;
        private bool _layoutDirty = true;
        private bool _panning;
        private Point _panAnchor;
        private double _panZoomStart;
        private double _panZoomEnd;

        /// <summary>创建笛卡尔图表。</summary>
        protected FluentCartesianChart()
        {
            _layoutDirty = true;
        }

        #region 依赖属性

        /// <summary>横轴类型。默认类目轴；<c>Value</c> 时按 <c>XValuePath</c> 定横位置。<c>Time</c> 与 <c>Log</c> 本版未实现，赋值抛异常。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartAxisKind.Category)]
        [Description("横轴类型。")]
        public static readonly DependencyProperty XAxisKindProperty = DependencyProperty.Register(
            "XAxisKind", typeof(FluentChartAxisKind), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(FluentChartAxisKind.Category, FrameworkPropertyMetadataOptions.AffectsRender, OnAxisKindChanged));

        public FluentChartAxisKind XAxisKind
        {
            get { return (FluentChartAxisKind)GetValue(XAxisKindProperty); }
            set { SetValue(XAxisKindProperty, value); }
        }

        private static void OnAxisKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentChartAxisKind kind = (FluentChartAxisKind)e.NewValue;
            if (kind == FluentChartAxisKind.Time || kind == FluentChartAxisKind.Log)
            {
                throw new ArgumentOutOfRangeException("XAxisKind", "时间轴与对数轴本版本未实现，请改用 Category 或 Value。");
            }

            FluentCartesianChart chart = (FluentCartesianChart)d;
            chart._layoutDirty = true;
            chart.InvalidateChart();
        }

        /// <summary>是否画数值轴方向的网格线（点划，与轴同色系的浅分隔色）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否画网格线。")]
        public static readonly DependencyProperty ShowGridLinesProperty = DependencyProperty.Register(
            "ShowGridLines", typeof(bool), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowGridLines
        {
            get { return (bool)GetValue(ShowGridLinesProperty); }
            set { SetValue(ShowGridLinesProperty, value); }
        }

        /// <summary>是否画轴线本体。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否画轴线。")]
        public static readonly DependencyProperty ShowAxisLinesProperty = DependencyProperty.Register(
            "ShowAxisLines", typeof(bool), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowAxisLines
        {
            get { return (bool)GetValue(ShowAxisLinesProperty); }
            set { SetValue(ShowAxisLinesProperty, value); }
        }

        /// <summary>横轴标题，画在轴标签外侧居中。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty XAxisTitleProperty = DependencyProperty.Register(
            "XAxisTitle", typeof(string), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public string XAxisTitle
        {
            get { return (string)GetValue(XAxisTitleProperty); }
            set { SetValue(XAxisTitleProperty, value); }
        }

        /// <summary>纵轴标题，竖排画在轴标签外侧居中。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty YAxisTitleProperty = DependencyProperty.Register(
            "YAxisTitle", typeof(string), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public string YAxisTitle
        {
            get { return (string)GetValue(YAxisTitleProperty); }
            set { SetValue(YAxisTitleProperty, value); }
        }

        /// <summary>左（主）数值轴钉死下界；<see cref="double.NaN" /> 表示自动。钉死值只向外 nice 扩，不会把数据裁掉。</summary>
        [Category("Fluent UI")]
        [DefaultValue(double.NaN)]
        public static readonly DependencyProperty LeftAxisMinProperty = DependencyProperty.Register(
            "LeftAxisMin", typeof(double), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, OnHostBoundChanged));

        public double LeftAxisMin
        {
            get { return (double)GetValue(LeftAxisMinProperty); }
            set { SetValue(LeftAxisMinProperty, value); }
        }

        /// <summary>左（主）数值轴钉死上界。</summary>
        [Category("Fluent UI")]
        [DefaultValue(double.NaN)]
        public static readonly DependencyProperty LeftAxisMaxProperty = DependencyProperty.Register(
            "LeftAxisMax", typeof(double), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, OnHostBoundChanged));

        public double LeftAxisMax
        {
            get { return (double)GetValue(LeftAxisMaxProperty); }
            set { SetValue(LeftAxisMaxProperty, value); }
        }

        /// <summary>右（副）数值轴钉死下界，仅当存在 <c>AxisId=1</c> 的可见序列时生效。</summary>
        [Category("Fluent UI")]
        [DefaultValue(double.NaN)]
        public static readonly DependencyProperty RightAxisMinProperty = DependencyProperty.Register(
            "RightAxisMin", typeof(double), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, OnHostBoundChanged));

        public double RightAxisMin
        {
            get { return (double)GetValue(RightAxisMinProperty); }
            set { SetValue(RightAxisMinProperty, value); }
        }

        /// <summary>右（副）数值轴钉死上界。</summary>
        [Category("Fluent UI")]
        [DefaultValue(double.NaN)]
        public static readonly DependencyProperty RightAxisMaxProperty = DependencyProperty.Register(
            "RightAxisMax", typeof(double), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, OnHostBoundChanged));

        public double RightAxisMax
        {
            get { return (double)GetValue(RightAxisMaxProperty); }
            set { SetValue(RightAxisMaxProperty, value); }
        }

        private static void OnHostBoundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCartesianChart chart = (FluentCartesianChart)d;
            chart._layoutDirty = true;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        /// <summary>是否允许滚轮缩放与拖拽平移。折线与 K 线把默认改成了真。</summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        public static readonly DependencyProperty EnableZoomProperty = DependencyProperty.Register(
            "EnableZoom", typeof(bool), typeof(FluentCartesianChart), new FrameworkPropertyMetadata(false));

        public bool EnableZoom
        {
            get { return (bool)GetValue(EnableZoomProperty); }
            set { SetValue(EnableZoomProperty, value); }
        }

        /// <summary>缩放窗口起点（全量域的 0..1）。</summary>
        [Category("Behavior")]
        [DefaultValue(0.0)]
        public static readonly DependencyProperty ZoomStartProperty = DependencyProperty.Register(
            "ZoomStart", typeof(double), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender, OnZoomWindowChanged, CoerceZoomStart));

        public double ZoomStart
        {
            get { return (double)GetValue(ZoomStartProperty); }
            set { SetValue(ZoomStartProperty, value); }
        }

        /// <summary>缩放窗口终点（全量域的 0..1）。</summary>
        [Category("Behavior")]
        [DefaultValue(1.0)]
        public static readonly DependencyProperty ZoomEndProperty = DependencyProperty.Register(
            "ZoomEnd", typeof(double), typeof(FluentCartesianChart),
            new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender, OnZoomWindowChanged, CoerceZoomEnd));

        public double ZoomEnd
        {
            get { return (double)GetValue(ZoomEndProperty); }
            set { SetValue(ZoomEndProperty, value); }
        }

        private static object CoerceZoomStart(DependencyObject d, object baseValue)
        {
            double v = ChartMath.Bound((double)baseValue, 0, 1, 0);
            return Math.Max(0, Math.Min(v, 1 - MinZoomSpan));
        }

        private static object CoerceZoomEnd(DependencyObject d, object baseValue)
        {
            double v = ChartMath.Bound((double)baseValue, 0, 1, 1);
            return Math.Min(1, Math.Max(v, MinZoomSpan));
        }

        private static void OnZoomWindowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCartesianChart chart = (FluentCartesianChart)d;
            chart._layoutDirty = true;
            chart.InvalidateVisual();
        }

        #endregion

        #region 堆叠与布局

        /// <summary>叶子声明本控件的堆叠口径（折线 <c>StackMode</c>、柱状 <c>GroupMode</c> 映射到这里）。</summary>
        protected internal virtual FluentChartStackMode StackModeCore
        {
            get { return FluentChartStackMode.None; }
        }

        /// <summary>柱状族置真：类目轴改竖排在左、数值轴改横排在下。其余保持假。</summary>
        protected internal virtual bool CategoriesOnY
        {
            get { return false; }
        }

        /// <summary>当前布局；数据或尺寸没变时命中缓存。</summary>
        internal CartesianLayout Layout
        {
            get
            {
                EnsureLayout();
                return _layout;
            }
        }

        /// <summary>基类算完标题图例后的绘图区：这里再扣掉轴留白。</summary>
        internal override Rect OnMeasurePlot(Rect box, List<ChartData> data, int visibleCount, ChartFrame frame, out string insetInfo)
        {
            insetInfo = string.Empty;
            if (visibleCount == 0 || box.Width < 32 || box.Height < 32)
            {
                return box;
            }

            CartesianLayout draft = ComputeLayout(box);
            draft.Progress = frame.Progress;
            _layout = draft;
            _measureBox = box;
            _layoutDirty = false;
            insetInfo = "left=" + draft.LeftGutter.ToString("0.#") + " right=" + draft.RightGutter.ToString("0.#");
            return draft.Plot;
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                CartesianLayout layout = Layout;
                if (layout == null || layout.Y == null)
                {
                    return base.DebugLayoutInfo + " layout=none";
                }

                var ci = System.Globalization.CultureInfo.InvariantCulture;
                string axis = layout.CategoryCount > 0
                    ? "cat" + layout.CategoryCount + "[" + layout.FirstSlot + ".." + layout.LastSlot + "]"
                    : "value";
                return base.DebugLayoutInfo + " y=" + layout.Y.Lo.ToString("0.####", ci)
                    + ".." + layout.Y.Hi.ToString("0.####", ci)
                    + "/" + layout.Y.Step.ToString("0.####", ci)
                    + " x=" + axis;
            }
        }

        private CartesianLayout ComputeLayout(Rect box)
        {
            List<ChartData> visible = VisibleData;
            CartesianLayout layout = new CartesianLayout();
            layout.Horizontal = CategoriesOnY;
            layout.NumericX = XAxisKind == FluentChartAxisKind.Value && !layout.Horizontal;
            double plotPad = PlotPad;

            // 槽位：类目轴取最长序列的长度（夹上限），数值 x 轴无槽位
            int slots = 0;
            List<string> labels = null;
            if (!layout.NumericX)
            {
                for (int i = 0; i < visible.Count; i++)
                {
                    int len = visible[i].Labels == null ? 0 : visible[i].Labels.Length;
                    if (len > slots)
                    {
                        slots = len;
                    }
                }

                if (slots > FluentChartLimits.MaxCategoryCount)
                {
                    slots = FluentChartLimits.MaxCategoryCount;
                }

                labels = new List<string>(slots);
                for (int i = 0; i < slots; i++)
                {
                    labels.Add(PickLabel(visible, i));
                }
            }

            layout.Labels = labels;
            layout.CategoryCount = slots;

            // 缩放窗口（按槽位比例；数值 x 轴按域比例，先记在全量域上）
            if (slots > 1)
            {
                double s = ChartMath.Bound(ZoomStart, 0, 1, 0);
                double e = ChartMath.Bound(ZoomEnd, 0, 1, 1);
                layout.FirstSlot = Math.Min(slots - 2, (int)Math.Floor(s * (slots - 1) + 1e-9));
                layout.LastSlot = Math.Max(layout.FirstSlot + 1, Math.Min(slots - 1, (int)Math.Ceiling(e * (slots - 1) - 1e-9)));
            }
            else
            {
                layout.FirstSlot = 0;
                layout.LastSlot = Math.Max(0, slots - 1);
            }

            // 堆叠范围先算出来，取域要用叠后的上下界
            ChartStacking.Build(visible, StackModeCore, layout.CategoryCount, out layout.Stacked);

            int targetMain = Math.Max(2, Math.Min(8, (int)(layout.Horizontal ? Math.Max(2, box.Width - 2 * plotPad) / 56 : Math.Max(2, box.Height - 2 * plotPad) / 36)));

            layout.Y = BuildScale(visible, 0, layout, targetMain, LeftAxisMin, LeftAxisMax);
            bool hasSecond = false;
            for (int i = 0; i < visible.Count; i++)
            {
                if (visible[i].AxisId == 1)
                {
                    hasSecond = true;
                    break;
                }
            }

            layout.Y2 = hasSecond ? BuildScale(visible, 1, layout, Math.Max(2, targetMain - 1), RightAxisMin, RightAxisMax) : null;

            if (layout.NumericX)
            {
                layout.Xv = BuildXScale(visible, targetMain);
                layout.FirstSlot = 0;
                layout.LastSlot = visible.Count > 0 ? MaxLength(visible) - 1 : 0;
            }

            // 留白：数值轴标签、类目标签、轴标题
            FluentPalette palette = ApplicationThemeManager.Palette;
            double tickWidth = layout.Horizontal ? 0 : MaxTickWidth(layout.NumericX ? layout.Y : layout.Y, palette);
            double secondWidth = layout.Y2 == null ? 0 : MaxTickWidth(layout.Y2, palette);
            double numericHeight = FluentTypography.CaptionSize * 1.35 + TickGap;
            bool catOnLeft = layout.Horizontal;
            double catWidth = catOnLeft && layout.Labels != null
                ? MaxCategoryWidth(layout.Labels, layout.FirstSlot, layout.LastSlot, palette)
                : 0;

            layout.LeftGutter = PlotPad + (catOnLeft ? catWidth : tickWidth) + (string.IsNullOrEmpty(YAxisTitle) ? 0 : AxisTitleBand);
            layout.RightGutter = PlotPad + (!catOnLeft ? secondWidth : 0);
            layout.TopPad = PlotPad;
            layout.BottomLabelExtent = catOnLeft ? numericHeight : (layout.NumericX ? numericHeight : MaxCategoryHeight(layout.Labels, layout.FirstSlot, layout.LastSlot, palette));
            layout.BottomBand = layout.BottomLabelExtent + (string.IsNullOrEmpty(XAxisTitle) ? 0 : AxisTitleBand);

            double plotLeft = Math.Min(box.Left + layout.LeftGutter, Math.Max(box.Left, box.Right - FluentChartLimits.MinPlotSize - layout.RightGutter));
            double plotTop = box.Top + layout.TopPad;
            double plotRight = Math.Max(box.Right - layout.RightGutter, plotLeft + FluentChartLimits.MinPlotSize);
            double plotBottom = Math.Max(box.Bottom - layout.BottomBand, plotTop + FluentChartLimits.MinPlotSize);
            if (plotRight - plotLeft < FluentChartLimits.MinPlotSize || plotBottom - plotTop < FluentChartLimits.MinPlotSize)
            {
                layout.Plot = Rect.Empty;
                layout.Band = 0;
                return layout;
            }

            layout.Plot = new Rect(plotLeft, plotTop, plotRight - plotLeft, plotBottom - plotTop);
            int visibleSlots = layout.LastSlot - layout.FirstSlot + 1;
            if (layout.NumericX || slots == 0 || visibleSlots <= 0)
            {
                layout.Band = 0;
            }
            else if (layout.Horizontal)
            {
                layout.Band = layout.Plot.Height / visibleSlots;
            }
            else
            {
                layout.Band = layout.Plot.Width / visibleSlots;
            }

            return layout;
        }

        private static string PickLabel(List<ChartData> visible, int index)
        {
            for (int i = 0; i < visible.Count; i++)
            {
                string[] labels = visible[i].Labels;
                if (labels != null && index < labels.Length && !string.IsNullOrEmpty(labels[index]))
                {
                    return labels[index];
                }
            }

            return (index + 1).ToString(System.Globalization.CultureInfo.CurrentCulture);
        }

        private static int MaxLength(List<ChartData> visible)
        {
            int len = 0;
            for (int i = 0; i < visible.Count; i++)
            {
                if (visible[i].Values != null && visible[i].Values.Length > len)
                {
                    len = visible[i].Values.Length;
                }
            }

            return len;
        }

        private ChartScale BuildScale(List<ChartData> visible, int axisId, CartesianLayout layout, int target, double hostMin, double hostMax)
        {
            double min = double.NaN;
            double max = double.NaN;
            for (int i = 0; i < visible.Count; i++)
            {
                ChartData series = visible[i];
                if (series.AxisId != axisId)
                {
                    continue;
                }

                double[] lows = series.StackLow;
                double[] highs = series.StackHigh;
                double[] src = series.Values;
                if (src == null)
                {
                    continue;
                }

                for (int j = 0; j < src.Length; j++)
                {
                    double lo;
                    double hi;
                    if (lows != null && highs != null && j < lows.Length && j < highs.Length)
                    {
                        lo = lows[j];
                        hi = highs[j];
                    }
                    else
                    {
                        lo = src[j];
                        hi = src[j];
                    }

                    if (!ChartScale.IsFinite(lo) || !ChartScale.IsFinite(hi))
                    {
                        continue;
                    }

                    if (!ChartScale.IsFinite(min) || lo < min)
                    {
                        min = lo;
                    }

                    if (!ChartScale.IsFinite(max) || hi > max)
                    {
                        max = hi;
                    }
                }
            }

            if (StackModeCore == FluentChartStackMode.Percent && layout.Stacked)
            {
                return ChartScale.CreateFixed(0, 100, target);
            }

            if (!ChartScale.IsFinite(min) || !ChartScale.IsFinite(max))
            {
                min = 0;
                max = 1;
            }

            // 柱状与堆叠折线含正值时基线必须留在域内，否则柱子悬空
            if (RequiresZeroBase && ChartScale.IsFinite(max) && max > 0 && min > 0)
            {
                min = 0;
            }
            else if (RequiresZeroBase && ChartScale.IsFinite(min) && min < 0 && max < 0)
            {
                max = 0;
            }

            bool hostPinned = ChartScale.IsFinite(hostMin) || ChartScale.IsFinite(hostMax);
            if (hostPinned)
            {
                return ChartScale.Create(min, max, hostMin, hostMax, target);
            }

            return ChartScale.Create(min, max, target);
        }

        /// <summary>数值轴是否需要把零基线包进域里（柱状真，折线假——折线悬空是常态）。</summary>
        protected internal virtual bool RequiresZeroBase
        {
            get { return false; }
        }

        private ChartScale BuildXScale(List<ChartData> visible, int target)
        {
            double min = double.NaN;
            double max = double.NaN;
            for (int i = 0; i < visible.Count; i++)
            {
                double[] xs = visible[i].XValues;
                if (xs == null)
                {
                    continue;
                }

                for (int j = 0; j < xs.Length; j++)
                {
                    if (!ChartScale.IsFinite(xs[j]))
                    {
                        continue;
                    }

                    if (!ChartScale.IsFinite(min) || xs[j] < min)
                    {
                        min = xs[j];
                    }

                    if (!ChartScale.IsFinite(max) || xs[j] > max)
                    {
                        max = xs[j];
                    }
                }
            }

            if (!ChartScale.IsFinite(min))
            {
                return ChartScale.CreateFixed(0, 1, target);
            }

            ChartScale full = ChartScale.Create(min, max, target);
            double s = ChartMath.Bound(ZoomStart, 0, 1, 0);
            double e = ChartMath.Bound(ZoomEnd, 0, 1, 1);
            if (s <= 0 && e >= 1)
            {
                return full;
            }

            double viewLo = full.Lo + s * full.Span;
            double viewHi = full.Lo + e * full.Span;
            return ChartScale.Create(viewLo, viewHi, target);
        }

        private double MaxTickWidth(ChartScale scale, FluentPalette palette)
        {
            double worst = 24;
            if (scale == null)
            {
                return worst + TickGap;
            }

            foreach (double tick in scale.Ticks)
            {
                string text = ChartFormat.Value(tick, AxisTickLabelFormat);
                FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, palette.TextFillSecondary, 200);
                worst = Math.Max(worst, Math.Ceiling(ft.Width));
            }

            return worst + TickGap;
        }

        private double MaxCategoryWidth(List<string> labels, int first, int last, FluentPalette palette)
        {
            double worst = 30;
            int measured = 0;
            for (int i = first; i <= last && labels != null && i < labels.Count; i++)
            {
                if (++measured > LabelMeasureCap)
                {
                    break;
                }

                FormattedText ft = ChartDrawing.Text(this, labels[i], FluentTypography.CaptionSize, FontWeights.Normal, palette.TextFillSecondary, 200);
                worst = Math.Max(worst, Math.Min(160, Math.Ceiling(ft.Width)));
            }

            return worst + TickGap;
        }

        private static double MaxCategoryHeight(List<string> labels, int first, int last, FluentPalette palette)
        {
            return FluentTypography.CaptionSize * 1.4 + TickGap;
        }

        private void EnsureLayout()
        {
            if ((_layout == null || _layoutDirty) && _measureBox.Width > 0 && _measureBox.Height > 0)
            {
                _layout = ComputeLayout(_measureBox);
                _layoutDirty = false;
            }
        }

        #endregion

        #region 绘制

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            EnsureLayout();
            if (_layout == null || _layout.Plot == Rect.Empty || _layout.Plot.Width < FluentChartLimits.MinPlotSize)
            {
                return;
            }

            DrawGrid(drawingContext, palette, _layout);
            DrawAxes(drawingContext, palette, _layout);
            OnRenderSeries(drawingContext, palette, _layout);
            OnDrawOverlay(drawingContext, palette, _layout);
        }

        private void DrawGrid(DrawingContext dc, FluentPalette palette, CartesianLayout layout)
        {
            if (!ShowGridLines)
            {
                return;
            }

            Pen pen = ChartDrawing.Pen(palette.SurfaceStrokeDefault, 1, FluentChartDash.Dot);
            if (layout.Horizontal)
            {
                if (layout.Y != null)
                {
                    foreach (double tick in layout.Y.Ticks)
                    {
                        double x = layout.ValueToX(tick, layout.Y, layout.Plot);
                        dc.DrawLine(pen, new Point(x, layout.Plot.Top), new Point(x, layout.Plot.Bottom));
                    }
                }
            }
            else
            {
                if (layout.Y != null)
                {
                    foreach (double tick in layout.Y.Ticks)
                    {
                        double y = layout.ValueToY(tick, layout.Y, layout.Plot);
                        dc.DrawLine(pen, new Point(layout.Plot.Left, y), new Point(layout.Plot.Right, y));
                    }
                }

                if (layout.NumericX && layout.Xv != null)
                {
                    foreach (double tick in layout.Xv.Ticks)
                    {
                        double x = layout.ValueToX(tick, layout.Xv, layout.Plot);
                        dc.DrawLine(pen, new Point(x, layout.Plot.Top), new Point(x, layout.Plot.Bottom));
                    }
                }
            }
        }

        private void DrawAxes(DrawingContext dc, FluentPalette palette, CartesianLayout layout)
        {
            Rect plot = layout.Plot;
            if (ShowAxisLines)
            {
                Pen axisPen = ChartDrawing.Pen(palette.DividerStrokeDefault, 1, FluentChartDash.Solid);
                dc.DrawLine(axisPen, new Point(plot.Left, plot.Top), new Point(plot.Left, plot.Bottom));
                dc.DrawLine(axisPen, new Point(plot.Left, plot.Bottom), new Point(plot.Right, plot.Bottom));
            }

            Color label = palette.TextFillSecondary;
            if (layout.Y != null)
            {
                foreach (double tick in layout.Y.Ticks)
                {
                    string text = ChartFormat.Value(tick, AxisTickLabelFormat);
                    if (layout.Horizontal)
                    {
                        double x = layout.ValueToX(tick, layout.Y, plot);
                        FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, label, 120);
                        dc.DrawText(ft, new Point(x - ft.Width / 2, plot.Bottom + TickGap));
                    }
                    else
                    {
                        double y = layout.ValueToY(tick, layout.Y, plot);
                        FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, label, 120);
                        dc.DrawText(ft, new Point(plot.Left - TickGap - ft.Width, y - ft.Height / 2));
                    }
                }
            }

            if (layout.NumericX && layout.Xv != null)
            {
                foreach (double tick in layout.Xv.Ticks)
                {
                    string text = ChartFormat.Value(tick, AxisTickLabelFormat);
                    double x = layout.ValueToX(tick, layout.Xv, plot);
                    FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, label, 120);
                    dc.DrawText(ft, new Point(x - ft.Width / 2, plot.Bottom + TickGap + layout.SubChartBand));
                }
            }

            if (layout.Y2 != null)
            {
                foreach (double tick in layout.Y2.Ticks)
                {
                    string text = ChartFormat.Value(tick, AxisTickLabelFormat);
                    double y = layout.ValueToY(tick, layout.Y2, plot);
                    FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, label, 120);
                    dc.DrawText(ft, new Point(plot.Right + TickGap, y - ft.Height / 2));
                }
            }

            if (layout.Labels != null)
            {
                int step = CategoryLabelStep(layout, plot);
                for (int i = layout.FirstSlot; i <= layout.LastSlot && i < layout.Labels.Count; i++)
                {
                    if ((i - layout.FirstSlot) % step != 0)
                    {
                        continue;
                    }

                    string text = layout.Labels[i];
                    if (layout.Horizontal)
                    {
                        double y = layout.SlotCenterY(i, layout);
                        FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, label, Math.Max(24, plot.Left - PlotPad - TickGap));
                        dc.DrawText(ft, new Point(plot.Left - TickGap - ft.Width, y - ft.Height / 2));
                    }
                    else
                    {
                        double x = layout.SlotCenterX(i, layout);
                        FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, label, Math.Max(24, layout.Band * step - 8));
                        dc.DrawText(ft, new Point(x - ft.Width / 2, plot.Bottom + TickGap + layout.SubChartBand));
                    }
                }
            }

            if (!string.IsNullOrEmpty(XAxisTitle))
            {
                double cy = plot.Bottom + layout.BottomLabelExtent + TickGap + layout.SubChartBand;
                FormattedText ft = ChartDrawing.Text(this, XAxisTitle, FluentTypography.CaptionSize, FontWeights.SemiBold, palette.TextFillTertiary, Math.Max(24, plot.Width));
                dc.DrawText(ft, new Point(plot.Left + (plot.Width - ft.Width) / 2, cy));
            }

            if (!string.IsNullOrEmpty(YAxisTitle))
            {
                double cx = layout.Horizontal
                    ? PlotPad + AxisTitleBand / 2
                    : plot.Left - TickGap - MaxTickWidth(layout.Y, palette) - AxisTitleBand / 2 + TickGap;
                double cy = plot.Top + plot.Height / 2;
                FormattedText ft = ChartDrawing.Text(this, YAxisTitle, FluentTypography.CaptionSize, FontWeights.SemiBold, palette.TextFillTertiary, Math.Max(24, plot.Height));
                dc.PushTransform(new RotateTransform(-90, cx, cy));
                dc.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height / 2));
                dc.Pop();
            }
        }

        private int CategoryLabelStep(CartesianLayout layout, Rect plot)
        {
            if (layout.Horizontal)
            {
                return 1;
            }

            int visibleSlots = layout.LastSlot - layout.FirstSlot + 1;
            if (visibleSlots <= 1)
            {
                return 1;
            }

            double perSlot = plot.Width / visibleSlots;
            return Math.Max(1, (int)Math.Ceiling(MinSlotLabelWidth / Math.Max(1, perSlot)));
        }

        /// <summary>叶子画自己的图元（序列、箱体、蜡烛）。</summary>
        internal abstract void OnRenderSeries(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout);

        /// <summary>叶子的覆盖层（十字线、均值线等），画在序列之上。</summary>
        internal virtual void OnDrawOverlay(DrawingContext drawingContext, FluentPalette palette, CartesianLayout layout)
        {
        }

        #endregion

        #region 命中与提示

        internal override ChartHit OnHitTest(Point dip)
        {
            EnsureLayout();
            if (_layout == null || _layout.Plot == Rect.Empty || !_layout.Plot.Contains(dip))
            {
                return ChartHit.None;
            }

            ChartHit hit = OnSeriesHitTest(dip, _layout);
            return hit;
        }

        /// <summary>叶子判定绘图区内的命中。</summary>
        internal abstract ChartHit OnSeriesHitTest(Point dip, CartesianLayout layout);

        /// <summary>提示框：槽位触发（列出该槽所有可见序列），叶子可补充特殊行。</summary>
        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            List<ChartData> all = Data;
            if (hit.PointIndex < 0 || hit.SeriesIndex < 0 || hit.SeriesIndex >= all.Count)
            {
                return null;
            }

            if (!UseSlotTip)
            {
                return BuildItemTip(hit);
            }

            int slot = hit.PointIndex;
            List<ChartData> visible = VisibleData;
            var rows = new List<ChartTipRow>();
            string title = _layout != null && _layout.Labels != null && slot < _layout.Labels.Count ? _layout.Labels[slot] : string.Empty;
            if (string.IsNullOrEmpty(title))
            {
                ChartData anchor = all[hit.SeriesIndex];
                title = slot < anchor.XValues.Length && ChartScale.IsFinite(anchor.XValues[slot])
                    ? ChartFormat.Value(anchor.XValues[slot], AxisTickLabelFormat)
                    : (slot + 1).ToString(System.Globalization.CultureInfo.CurrentCulture);
            }

            rows.Add(new ChartTipRow(title));
            for (int i = 0; i < visible.Count; i++)
            {
                ChartData series = visible[i];
                double value = series.Values != null && slot < series.Values.Length ? series.Values[slot] : double.NaN;
                rows.Add(new ChartTipRow(series.Name + "  " + ChartFormat.Value(value, AxisTickLabelFormat), ChartDrawing.Brush(SeriesColor(Data.IndexOf(series)))));
            }

            List<ChartTipRow> extra = BuildItemTip(hit);
            if (extra != null)
            {
                rows.AddRange(extra);
            }

            return rows;
        }

        /// <summary>槽位聚合提示（折线 / 柱状 / K 线），散点类关掉改逐点。</summary>
        protected internal virtual bool UseSlotTip
        {
            get { return true; }
        }

        /// <summary>叶子补充的提示行（返回 <c>null</c> 表示没有）。</summary>
        internal virtual List<ChartTipRow> BuildItemTip(ChartHit hit)
        {
            return null;
        }

        #endregion

        #region 缩放与平移

        protected internal void ZoomToInternal(double start, double end)
        {
            double s = ChartMath.Bound(start, 0, 1, 0);
            double e = ChartMath.Bound(end, 0, 1, 1);
            if (e - s < MinZoomSpan)
            {
                double mid = (s + e) / 2;
                s = Math.Max(0, mid - MinZoomSpan / 2);
                e = Math.Min(1, mid + MinZoomSpan / 2);
            }

            if (Math.Abs(s - ZoomStart) < 1e-9 && Math.Abs(e - ZoomEnd) < 1e-9)
            {
                return;
            }

            // 先收口另一端再给起点，避免双向 coercion 互相顶回原值
            ZoomEnd = e;
            ZoomStart = s;
            _layoutDirty = true;
            InvalidateVisual();
        }

        protected override void OnResetZoom()
        {
            ResetZoom();
        }

        /// <summary>把缩放窗口恢复到全量域。<c>EnableZoom</c> 为假时无操作。</summary>
        public void ResetZoom()
        {
            if (!EnableZoom)
            {
                return;
            }

            ZoomToInternal(0, 1);
        }

        /// <summary>把缩放窗口设到全量域的 [start, end]（0..1 比例，越界自动夹）。</summary>
        public void ZoomTo(double start, double end)
        {
            ZoomToInternal(start, end);
        }

        protected internal override void OnChartMouseWheel(MouseWheelEventArgs e)
        {
            if (!EnableZoom)
            {
                return;
            }

            Point p = e.GetPosition(this);
            EnsureLayout();
            if (_layout == null || _layout.Plot == Rect.Empty)
            {
                return;
            }

            double ratio = AnchorRatio(p, _layout);
            double factor = e.Delta > 0 ? 1 / 1.2 : 1.2;
            double s = ZoomStart;
            double en = ZoomEnd;
            double width = (en - s) * factor;
            if (width > 1)
            {
                width = 1;
            }

            if (width < MinZoomSpan)
            {
                width = MinZoomSpan;
            }

            double anchor = s + ratio * (en - s);
            ZoomToInternal(anchor - ratio * width, anchor + (1 - ratio) * width);
            e.Handled = true;
        }

        private static double AnchorRatio(Point p, CartesianLayout layout)
        {
            double length = layout.Plot.Width;
            double pos = p.X - layout.Plot.Left;
            if (layout.Horizontal)
            {
                length = layout.Plot.Height;
                pos = p.Y - layout.Plot.Top;
            }

            return ChartMath.Bound(length <= 0 ? 0 : pos / length, 0, 1, 0);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (EnableZoom && e.ClickCount == 2)
            {
                ResetZoom();
                e.Handled = true;
                return;
            }

            EnsureLayout();
            if (EnableZoom && _layout != null && _layout.Plot != Rect.Empty && _layout.Plot.Contains(e.GetPosition(this)))
            {
                _panning = true;
                _panAnchor = e.GetPosition(this);
                _panZoomStart = ZoomStart;
                _panZoomEnd = ZoomEnd;
                CaptureMouse();
            }

            base.OnMouseLeftButtonDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_panning && EnableZoom && (e.LeftButton == MouseButtonState.Pressed))
            {
                Point p = e.GetPosition(this);
                double dx = p.X - _panAnchor.X;
                double dy = p.Y - _panAnchor.Y;
                double delta = (_panZoomEnd - _panZoomStart) * -(layoutLength() == 0 ? 0 : (layoutHorizontal() ? dy : dx) / layoutLength());
                ZoomToInternal(_panZoomStart + delta, _panZoomEnd + delta);
                return;
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (_panning)
            {
                _panning = false;
                ReleaseMouseCapture();
            }

            base.OnMouseLeftButtonUp(e);
        }

        private bool layoutHorizontal()
        {
            EnsureLayout();
            return _layout != null && _layout.Horizontal;
        }

        private double layoutLength()
        {
            EnsureLayout();
            if (_layout == null || _layout.Plot == Rect.Empty)
            {
                return 0;
            }

            return _layout.Horizontal ? _layout.Plot.Height : _layout.Plot.Width;
        }

        #endregion
    }

    /// <summary>
    /// 一次笛卡尔布局的结果：绘图区、双数值轴域、槽位几何与堆叠范围。
    /// </summary>
    internal sealed class CartesianLayout
    {
        /// <summary>扣完轴留白的绘图区。</summary>
        public Rect Plot;

        /// <summary>类目轴是否竖排（横向条形）。</summary>
        public bool Horizontal;

        /// <summary>横轴是否数值型。</summary>
        public bool NumericX;

        /// <summary>槽位总数（类目）；数值 x 轴时为 0。</summary>
        public int CategoryCount;

        /// <summary>缩放窗口首槽。</summary>
        public int FirstSlot;

        /// <summary>缩放窗口末槽（含）。</summary>
        public int LastSlot;

        /// <summary>每槽带宽（DIP）。</summary>
        public double Band;

        /// <summary>主数值轴（左 / 下）。</summary>
        public ChartScale Y;

        /// <summary>副数值轴（右），无 <c>AxisId=1</c> 序列时为 <c>null</c>。</summary>
        public ChartScale Y2;

        /// <summary>数值横轴域（仅 <see cref="NumericX" />）。</summary>
        public ChartScale Xv;

        /// <summary>槽位标签。</summary>
        public List<string> Labels;

        /// <summary>堆叠是否实际生效（<c>None</c> 或数值 x 轴时假）。</summary>
        public bool Stacked;

        public double LeftGutter;
        public double RightGutter;
        public double TopPad;
        public double BottomBand;

        /// <summary>轴标签带（不含轴标题）的高度，画轴标题时垫在它下面。</summary>
        public double BottomLabelExtent;

        /// <summary>绘图区与底部标签带之间的副图高度（K 线成交量副图专用，其余为 0）。</summary>
        public double SubChartBand;

        /// <summary>入场动画进度（叶子按需裁剪用）。</summary>
        public double Progress = 1;

        /// <summary>第 <c>slot</c> 槽中心的横坐标。</summary>
        public double SlotCenterX(int slot, CartesianLayout layout)
        {
            return layout.Plot.Left + (slot - layout.FirstSlot + 0.5) * layout.Band;
        }

        /// <summary>第 <c>slot</c> 槽中心的纵坐标。</summary>
        public double SlotCenterY(int slot, CartesianLayout layout)
        {
            return layout.Plot.Bottom - (slot - layout.FirstSlot + 0.5) * layout.Band;
        }

        /// <summary>数值 → 纵坐标（底边为下界）。</summary>
        public double ValueToY(double value, ChartScale scale, Rect plot)
        {
            return scale.Offset(value, plot.Bottom, -plot.Height);
        }

        /// <summary>数值 → 横坐标。</summary>
        public double ValueToX(double value, ChartScale scale, Rect plot)
        {
            return scale.Offset(value, plot.Left, plot.Width);
        }

        /// <summary>纵坐标 → 数值（横向数值轴时横坐标 → 数值）。</summary>
        public double YToValue(double y, ChartScale scale, Rect plot)
        {
            return scale.ValueAt(plot.Bottom - y, plot.Height);
        }

        /// <summary>横坐标 → 槽位下标；窗口外夹到边界。</summary>
        public int SlotAtX(double x)
        {
            int count = LastSlot - FirstSlot + 1;
            if (count <= 0 || Band <= 0)
            {
                return -1;
            }

            int slot = FirstSlot + (int)Math.Floor((x - Plot.Left) / Band);
            return slot < FirstSlot || slot > LastSlot ? -1 : slot;
        }

        /// <summary>纵坐标 → 槽位下标（横向条形）。</summary>
        public int SlotAtY(double y)
        {
            int count = LastSlot - FirstSlot + 1;
            if (count <= 0 || Band <= 0)
            {
                return -1;
            }

            int slot = FirstSlot + (int)Math.Floor((Plot.Bottom - y) / Band);
            return slot < FirstSlot || slot > LastSlot ? -1 : slot;
        }
    }

    /// <summary>
    /// 堆叠范围计算：把每条序列的 <c>StackLow / StackHigh</c> 填成叠后上下界。
    /// <para>
    /// 分组口径：同 <c>StackGroup</c>（非空）的序列叠一摞，空组名的每条自成一摞。
    /// <c>Percent</c> 用每个槽位「同组正值之和」归一到 0..100，负值按同分母向下累加；
    /// 数值 x 轴（<c>targetSlots&lt;=0</c> 的连续坐标）不做堆叠——按 x 对位没有稳定的「同一槽」。
    /// </para>
    /// </summary>
    internal static class ChartStacking
    {
        public static void Build(List<ChartData> visible, FluentChartStackMode mode, int slotCount, out bool applied)
        {
            applied = false;
            if (visible == null || visible.Count == 0)
            {
                return;
            }

            if (mode == FluentChartStackMode.None || slotCount <= 0)
            {
                foreach (ChartData series in visible)
                {
                    if (series.RangesPinned)
                    {
                        continue;
                    }

                    series.StackLow = null;
                    series.StackHigh = null;
                }

                return;
            }

            applied = true;

            // 按组分桶：组键 = StackGroup（空组用序列自身序号保证互不相干）
            var groups = new Dictionary<string, List<ChartData>>();
            foreach (ChartData series in visible)
            {
                string key = string.IsNullOrEmpty(series.StackGroup) ? "#" + series.SourceIndex : series.StackGroup;
                List<ChartData> bucket;
                if (!groups.TryGetValue(key, out bucket))
                {
                    bucket = new List<ChartData>();
                    groups[key] = bucket;
                }

                bucket.Add(series);
            }

            foreach (KeyValuePair<string, List<ChartData>> pair in groups)
            {
                List<ChartData> bucket = pair.Value;
                int n = slotCount;
                double[] baseLow = new double[n];
                double[] baseHigh = new double[n];
                for (int i = 0; i < n; i++)
                {
                    baseLow[i] = 0;
                    baseHigh[i] = 0;
                }

                // 百分比堆叠先求每个槽的正值总额
                double[] totals = mode == FluentChartStackMode.Percent ? new double[n] : null;
                if (totals != null)
                {
                    for (int s = 0; s < bucket.Count; s++)
                    {
                        double[] values = bucket[s].Values;
                        if (values == null)
                        {
                            continue;
                        }

                        for (int i = 0; i < n && i < values.Length; i++)
                        {
                            if (ChartScale.IsFinite(values[i]) && values[i] > 0)
                            {
                                totals[i] += values[i];
                            }
                        }
                    }
                }

                foreach (ChartData series in bucket)
                {
                    double[] values = series.Values;
                    int len = values == null ? 0 : values.Length;
                    double[] lows = new double[n];
                    double[] highs = new double[n];
                    for (int i = 0; i < n; i++)
                    {
                        double v = i < len ? values[i] : double.NaN;
                        double scaled = v;
                        if (totals != null)
                        {
                            double total = totals[i];
                            scaled = ChartScale.IsFinite(v) && total > 0 ? v / total * 100 : double.NaN;
                        }

                        if (!ChartScale.IsFinite(scaled))
                        {
                            lows[i] = baseLow[i];
                            highs[i] = baseHigh[i];
                            continue;
                        }

                        if (scaled >= 0)
                        {
                            lows[i] = baseHigh[i] >= 0 ? baseHigh[i] : 0;
                            if (baseHigh[i] < 0)
                            {
                                lows[i] = 0;
                            }

                            highs[i] = lows[i] + scaled;
                            baseHigh[i] = Math.Max(baseHigh[i], highs[i]);
                            if (baseLow[i] > 0)
                            {
                                baseLow[i] = 0;
                            }
                        }
                        else
                        {
                            highs[i] = baseLow[i] <= 0 ? baseLow[i] : 0;
                            lows[i] = highs[i] + scaled;
                            baseLow[i] = Math.Min(baseLow[i], lows[i]);
                            if (baseHigh[i] < 0)
                            {
                                baseHigh[i] = 0;
                            }
                        }
                    }

                    series.StackLow = lows;
                    series.StackHigh = highs;
                }
            }
        }
    }
}
