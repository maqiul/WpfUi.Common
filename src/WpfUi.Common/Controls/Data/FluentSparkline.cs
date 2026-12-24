using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentSparkline"/> 的画法。
    /// </summary>
    public enum FluentSparklineKind
    {
        /// <summary>一条折线，最省地方，读走向。</summary>
        Line,
        /// <summary>折线下方填到基线，读量级。</summary>
        Area,
        /// <summary>逐点一根柱子，读离散对比。</summary>
        Column
    }

    /// <summary>
    /// 迷你走势图：把一串数值画成折线 / 面积 / 柱状，用来塞进表格单元格、卡片角落这类
    /// 放不下一张完整图表的地方——只表达「这段数据在往哪走」。
    /// <para>
    /// 数据走 <see cref="ItemsSource"/>：集合里直接放数字（<c>double</c>、<c>int</c>、<c>decimal</c>…）即可，
    /// 放对象时配 <see cref="ValuePath"/> 指到数值属性。取不到数或非有限的项被跳过，不会把折线扯断。
    /// 纵轴默认按数据自动取上下界，也可以用 <see cref="Minimum"/> / <see cref="Maximum"/> 钉死，
    /// 好让同一列里几行的走势能横向比。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("ItemsSource")]
    [Description("迷你走势图：折线 / 面积 / 柱状，用于表格与卡片内嵌的数据走向。")]
    public class FluentSparkline : Control
    {
        /// <summary>一次绘制的点数上限，超出只取前面的点。</summary>
        public const int MaxPointCount = 4096;

        /// <summary>线宽上限（DIP）。</summary>
        public const double MaxStrokeThickness = 24;

        private const double DefaultStrokeThickness = 2d;
        private const double DefaultColumnGap = 2d;
        private const double DefaultCornerRadius = 1.5d;
        private const double PreferredWidth = 160d;
        private const double PreferredHeight = 40d;
        private const double MinStrokeThickness = 0.5d;
        private const double MaxColumnGap = 64d;
        private const double MaxCornerRadius = 16d;
        private const byte AreaFillAlpha = 46;
        private const double DotRadiusRatio = 1.6;

        private Brush _areaCache;
        private Color _areaCacheColor;

        static FluentSparkline()
        {
            FocusableProperty.OverrideMetadata(typeof(FluentSparkline), new FrameworkPropertyMetadata(false));
        }

        /// <summary>创建一条迷你走势图。</summary>
        public FluentSparkline()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            IsEnabledChanged += delegate { InvalidateVisual(); };
            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                InvalidateVisual();
            };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>画法，默认折线。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentSparklineKind.Line)]
        [Description("走势画法。")]
        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            "Kind",
            typeof(FluentSparklineKind),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(FluentSparklineKind.Line, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentSparklineKind Kind
        {
            get { return (FluentSparklineKind)GetValue(KindProperty); }
            set { SetValue(KindProperty, value); }
        }

        /// <summary>数值序列：直接放数字，或放对象配合 <see cref="ValuePath"/>。</summary>
        [Category("Fluent UI")]
        [Description("数值序列。")]
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource",
            typeof(IEnumerable),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnItemsSourceChanged));

        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentSparkline sparkline = (FluentSparkline)d;
            INotifyCollectionChanged old = e.OldValue as INotifyCollectionChanged;
            if (old != null)
            {
                old.CollectionChanged -= sparkline.OnSourceChanged;
            }

            INotifyCollectionChanged added = e.NewValue as INotifyCollectionChanged;
            if (added != null)
            {
                added.CollectionChanged += sparkline.OnSourceChanged;
            }

            sparkline.InvalidateVisual();
        }

        private void OnSourceChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>从每个数据项取数值的属性路径，支持点号分段；为空表示数据项本身就是数字。</summary>
        [Category("Fluent UI")]
        [Description("取数值的属性路径，为空表示数据项本身就是数字。")]
        public static readonly DependencyProperty ValuePathProperty = DependencyProperty.Register(
            "ValuePath",
            typeof(string),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string ValuePath
        {
            get { return (string)GetValue(ValuePathProperty); }
            set { SetValue(ValuePathProperty, value); }
        }

        /// <summary>纵轴下界；保持 <c>NaN</c>（默认）则按数据自动取值。</summary>
        [Category("Fluent UI")]
        [Description("纵轴下界，NaN 表示按数据自动取值。")]
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum",
            typeof(double),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceBound));

        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        /// <summary>纵轴上界；保持 <c>NaN</c>（默认）则按数据自动取值。</summary>
        [Category("Fluent UI")]
        [Description("纵轴上界，NaN 表示按数据自动取值。")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum",
            typeof(double),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceBound));

        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        /// <summary>折线颜色与柱子填充色；为空时用主题强调色。</summary>
        [Category("Fluent UI")]
        [Description("折线颜色与柱子填充色，为空时用主题强调色。")]
        public static readonly DependencyProperty StrokeBrushProperty = DependencyProperty.Register(
            "StrokeBrush",
            typeof(Brush),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush StrokeBrush
        {
            get { return (Brush)GetValue(StrokeBrushProperty); }
            set { SetValue(StrokeBrushProperty, value); }
        }

        /// <summary>面积画的填充色；为空时由线条色淡出（也受 <see cref="AutoTrendColor"/> 影响）。</summary>
        [Category("Fluent UI")]
        [Description("面积画的填充色，为空时由线条色淡出。")]
        public static readonly DependencyProperty FillBrushProperty = DependencyProperty.Register(
            "FillBrush",
            typeof(Brush),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush FillBrush
        {
            get { return (Brush)GetValue(FillBrushProperty); }
            set { SetValue(FillBrushProperty, value); }
        }

        /// <summary>按首末之差自动上色：涨绿、跌红、平局强调色，适合状态列。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("按首末之差自动上色。")]
        public static readonly DependencyProperty AutoTrendColorProperty = DependencyProperty.Register(
            "AutoTrendColor",
            typeof(bool),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool AutoTrendColor
        {
            get { return (bool)GetValue(AutoTrendColorProperty); }
            set { SetValue(AutoTrendColorProperty, value); }
        }

        /// <summary>线宽（柱状画法下不参与绘制，仅影响末点标记大小与留边）。</summary>
        [Category("Fluent UI")]
        [Description("线宽。")]
        public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
            "StrokeThickness",
            typeof(double),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(DefaultStrokeThickness, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceStrokeThickness));

        public double StrokeThickness
        {
            get { return (double)GetValue(StrokeThicknessProperty); }
            set { SetValue(StrokeThicknessProperty, value); }
        }

        /// <summary>柱状画法下柱与柱的间距。</summary>
        [Category("Fluent UI")]
        [Description("柱状画法下的柱间距。")]
        public static readonly DependencyProperty ColumnGapProperty = DependencyProperty.Register(
            "ColumnGap",
            typeof(double),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(DefaultColumnGap, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceColumnGap));

        public double ColumnGap
        {
            get { return (double)GetValue(ColumnGapProperty); }
            set { SetValue(ColumnGapProperty, value); }
        }

        /// <summary>柱子的圆角半径。</summary>
        [Category("Fluent UI")]
        [Description("柱子的圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(double),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(DefaultCornerRadius, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceCornerRadius));

        public double CornerRadius
        {
            get { return (double)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>是否在末点画一个强调圆点，指向「现在」。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否在末点画强调圆点。")]
        public static readonly DependencyProperty HighlightLastProperty = DependencyProperty.Register(
            "HighlightLast",
            typeof(bool),
            typeof(FluentSparkline),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool HighlightLast
        {
            get { return (bool)GetValue(HighlightLastProperty); }
            set { SetValue(HighlightLastProperty, value); }
        }

        /// <summary>轴界强制回调：非有限的无穷一律当作未设置（<c>NaN</c>），有限值原样保留。</summary>
        private static object CoerceBound(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return FluentPainting.IsFinite(value) ? value : double.NaN;
        }

        private static object CoerceStrokeThickness(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value))
            {
                return DefaultStrokeThickness;
            }

            if (value < MinStrokeThickness)
            {
                return MinStrokeThickness;
            }

            return value > MaxStrokeThickness ? MaxStrokeThickness : value;
        }

        private static object CoerceColumnGap(DependencyObject d, object baseValue)
        {
            return Bounded(baseValue, 0d, MaxColumnGap, DefaultColumnGap);
        }

        private static object CoerceCornerRadius(DependencyObject d, object baseValue)
        {
            return Bounded(baseValue, 0d, MaxCornerRadius, DefaultCornerRadius);
        }

        private static object Bounded(object baseValue, double floor, double ceil, double fallback)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value))
            {
                return fallback;
            }

            if (value < floor)
            {
                return floor;
            }

            return value > ceil ? ceil : value;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                double width = ActualWidth;
                double height = ActualHeight;
                if (width <= 0 || height <= 0)
                {
                    return;
                }

                double[] values = ReadValues();
                if (values.Length == 0)
                {
                    return;
                }

                double min;
                double max;
                ResolveBounds(values, out min, out max);

                FluentPalette palette = ApplicationThemeManager.Palette;
                Brush stroke = StrokeBrush ?? TrendBrush(palette, values);
                double thickness = Math.Max(MinStrokeThickness, StrokeThickness);
                // 末点圆点是以数据点为心的整圆，留白要盖住它的整半径；只留「半个线宽 + 半径增量」会把圆环切在框边上（蓝本同款）
                double inset = HighlightLast ? thickness * DotRadiusRatio : thickness / 2;
                Rect plot = new Rect(inset, inset, Math.Max(1, width - inset * 2), Math.Max(1, height - inset * 2));

                if (Kind == FluentSparklineKind.Column)
                {
                    DrawColumns(drawingContext, stroke, values, min, max, plot);
                    return;
                }

                Point[] points = MapPoints(values, min, max, plot);
                if (Kind == FluentSparklineKind.Area)
                {
                    drawingContext.DrawGeometry(FillBrush ?? AreaFill(stroke, palette), null, BuildArea(points, plot));
                }

                Pen pen = new Pen(stroke, thickness)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round,
                    LineJoin = PenLineJoin.Round
                };
                pen.Freeze();
                drawingContext.DrawGeometry(null, pen, BuildLine(points));

                if (HighlightLast)
                {
                    Point last = points[points.Length - 1];
                    double radius = thickness * DotRadiusRatio;
                    drawingContext.DrawEllipse(stroke, null, last, radius, radius);
                }
            }
        }

        /// <summary>把数据项收成有限数值数组：取不到数、非数字、非有限的项一律跳过。</summary>
        private double[] ReadValues()
        {
            IEnumerable source = ItemsSource;
            if (source == null)
            {
                return new double[0];
            }

            string path = ValuePath;
            bool byPath = !string.IsNullOrEmpty(path);
            var values = new List<double>();
            foreach (object item in source)
            {
                object raw = byPath ? FluentListBinding.ReadValue(item, path) : item;
                double value;
                if (!TryToDouble(raw, out value))
                {
                    continue;
                }

                values.Add(value);
                if (values.Count >= MaxPointCount)
                {
                    break;
                }
            }

            return values.ToArray();
        }

        private static bool TryToDouble(object raw, out double value)
        {
            value = 0d;
            if (raw == null)
            {
                return false;
            }

            if (raw is double)
            {
                value = (double)raw;
                return FluentPainting.IsFinite(value);
            }

            try
            {
                value = Convert.ToDouble(raw, System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (InvalidCastException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }

            return FluentPainting.IsFinite(value);
        }

        /// <summary>定纵轴上下界：显式值优先，其余按数据；上下界重合时留一格余量，免得除法塌成零。</summary>
        private void ResolveBounds(double[] values, out double min, out double max)
        {
            double low = values[0];
            double high = values[0];
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] < low)
                {
                    low = values[i];
                }

                if (values[i] > high)
                {
                    high = values[i];
                }
            }

            double floor = Minimum;
            double ceil = Maximum;
            if (!double.IsNaN(floor))
            {
                low = floor;
            }

            if (!double.IsNaN(ceil))
            {
                high = ceil;
            }

            if (high <= low)
            {
                // 全平的一组数（或宿主把上下界写反）也要画得出来：以中线为轴撑开一格
                double center = (high + low) / 2;
                double room = center == 0 ? 1 : Math.Abs(center);
                min = center - room;
                max = center + room;
                return;
            }

            min = low;
            max = high;
        }

        private Point[] MapPoints(double[] values, double min, double max, Rect plot)
        {
            Point[] points = new Point[values.Length];
            double span = max - min;
            double step = values.Length > 1 ? plot.Width / (values.Length - 1) : 0;
            for (int i = 0; i < values.Length; i++)
            {
                double x = values.Length > 1 ? plot.Left + i * step : plot.Left + plot.Width / 2;
                double y = plot.Bottom - (values[i] - min) / span * plot.Height;
                points[i] = new Point(x, y);
            }

            return points;
        }

        private static Geometry BuildLine(Point[] points)
        {
            var figure = new PathFigure { StartPoint = points[0], IsClosed = false };
            for (int i = 1; i < points.Length; i++)
            {
                figure.Segments.Add(new LineSegment(points[i], true));
            }

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            geometry.Freeze();
            return geometry;
        }

        /// <summary>面积路径：折线原路返回，落到绘图区底边（柱子才看零线在哪）。</summary>
        private static Geometry BuildArea(Point[] points, Rect plot)
        {
            double baseline = plot.Bottom;
            var figure = new PathFigure { StartPoint = new Point(points[0].X, baseline), IsClosed = true };
            figure.Segments.Add(new LineSegment(points[0], true));
            for (int i = 1; i < points.Length; i++)
            {
                figure.Segments.Add(new LineSegment(points[i], true));
            }

            figure.Segments.Add(new LineSegment(new Point(points[points.Length - 1].X, baseline), true));

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            geometry.Freeze();
            return geometry;
        }

        private void DrawColumns(DrawingContext drawingContext, Brush brush, double[] values, double min, double max, Rect plot)
        {
            double gap = Math.Max(0, ColumnGap);
            double bar = Math.Max(1, (plot.Width - gap * (values.Length - 1)) / values.Length);
            double span = max - min;
            double top = (0 - min) / span;
            if (double.IsNaN(top) || double.IsInfinity(top))
            {
                top = 0;
            }

            double baseline = plot.Bottom - Math.Max(0, Math.Min(1, top)) * plot.Height;
            double radius = Math.Min(CornerRadius, bar / 2);
            for (int i = 0; i < values.Length; i++)
            {
                double x = plot.Left + i * (bar + gap);
                double y = plot.Bottom - (values[i] - min) / span * plot.Height;
                Rect bounds = new Rect(x, Math.Min(y, baseline), bar, Math.Max(1, Math.Abs(baseline - y)));
                FluentPainting.FillRoundedRect(drawingContext, brush, bounds, radius);
            }
        }

        private Brush TrendBrush(FluentPalette palette, double[] values)
        {
            if (!AutoTrendColor)
            {
                return palette.AccentFillDefaultBrush;
            }

            double head = values[0];
            double tail = values[values.Length - 1];
            if (tail > head)
            {
                return palette.SystemFillSuccessBrush;
            }

            return tail < head ? palette.SystemFillCriticalBrush : palette.AccentFillDefaultBrush;
        }

        /// <summary>面积填充：拿线色淡出一层，主题切换或换色后跟着重建，避免每帧新建画刷。</summary>
        private Brush AreaFill(Brush stroke, FluentPalette palette)
        {
            Color tint = palette.AccentFillDefault;
            SolidColorBrush solid = stroke as SolidColorBrush;
            if (solid != null)
            {
                tint = solid.Color;
            }

            Color wash = Color.FromArgb(AreaFillAlpha, tint.R, tint.G, tint.B);
            if (_areaCache == null || _areaCacheColor != wash)
            {
                var brush = new SolidColorBrush(wash);
                brush.Freeze();
                _areaCache = brush;
                _areaCacheColor = wash;
            }

            return _areaCache;
        }
    }
}
