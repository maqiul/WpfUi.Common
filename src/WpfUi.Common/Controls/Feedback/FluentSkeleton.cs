using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentSkeleton"/> 的占位形状。
    /// </summary>
    public enum FluentSkeletonShape
    {
        /// <summary>头像圆 + 几行文字条，适合一条列表项或一段正文。</summary>
        Lines,
        /// <summary>一整块圆角矩形，适合一张卡片或一张图。</summary>
        Block,
        /// <summary>一个正圆，适合头像或图标位。</summary>
        Circle
    }

    /// <summary>
    /// 骨架屏占位：按目标区域的形状画一块灰色轮廓，上面扫一道高光，用来在数据到达前
    /// 先把版式撑住，比转圈的进度环更能告诉用户「这里将出现什么」。
    /// <para>
    /// 三种形状：<see cref="FluentSkeletonShape.Lines"/>（头像 + 若干行）、
    /// <see cref="FluentSkeletonShape.Block"/>（一整块）、<see cref="FluentSkeletonShape.Circle"/>（正圆）。
    /// 高光由一条 <see cref="DoubleAnimation"/> 驱动只读的 <see cref="ShimmerPhase"/> 完成，
    /// 离开可视树或 <see cref="Animate"/> 关掉时动画立刻停，不会在后台空转。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Shape")]
    [Description("骨架屏占位：灰块配扫过的高光，撑住尚未加载内容的版式。")]
    public class FluentSkeleton : Control
    {
        /// <summary>一次高光扫过的时长（秒）。</summary>
        public const double ShimmerSeconds = 1.6;

        /// <summary><see cref="Lines"/> 的行数上限。</summary>
        public const int MaxLines = 64;

        /// <summary>各尺寸属性的上限（DIP）。</summary>
        public const double MaxLength = 512;

        private const double DefaultRowHeight = 14d;
        private const double DefaultRowGap = 10d;
        private const double DefaultCornerRadius = 4d;
        private const double DefaultAvatarSize = 40d;
        private const double PreferredLinesWidth = 240d;
        private const double PreferredLinesHeight = 64d;
        private const double PreferredBlockSize = 120d;
        private const byte MaxHighlightAlpha = 90;

        private LinearGradientBrush _band;
        private bool _animating;

        static FluentSkeleton()
        {
            FocusableProperty.OverrideMetadata(typeof(FluentSkeleton), new FrameworkPropertyMetadata(false));
        }

        /// <summary>创建骨架屏占位。</summary>
        public FluentSkeleton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            // 系统关掉动画时不起高光扫动，只留静态灰块
            if (!SystemParameters.ClientAreaAnimation)
            {
                SetCurrentValue(AnimateProperty, false);
            }

            IsEnabledChanged += delegate { InvalidateVisual(); };
            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                SyncShimmer();
            };
            Unloaded += delegate
            {
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                StopShimmer();
            };
            IsVisibleChanged += delegate { SyncShimmer(); };
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>占位形状，默认「头像 + 若干行」。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentSkeletonShape.Lines)]
        [Description("占位形状。")]
        public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
            "Shape",
            typeof(FluentSkeletonShape),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(FluentSkeletonShape.Lines, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public FluentSkeletonShape Shape
        {
            get { return (FluentSkeletonShape)GetValue(ShapeProperty); }
            set { SetValue(ShapeProperty, value); }
        }

        /// <summary><see cref="FluentSkeletonShape.Lines"/> 形状下的行数，钳制在 1 到 <see cref="MaxLines"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(3)]
        [Description("行数形状下的行数。")]
        public static readonly DependencyProperty LinesProperty = DependencyProperty.Register(
            "Lines",
            typeof(int),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(3, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceLines));

        public int Lines
        {
            get { return (int)GetValue(LinesProperty); }
            set { SetValue(LinesProperty, value); }
        }

        private static object CoerceLines(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            if (value < 1)
            {
                return 1;
            }

            return value > MaxLines ? MaxLines : value;
        }

        /// <summary>每行的厚度。</summary>
        [Category("Fluent UI")]
        [Description("每行的厚度。")]
        public static readonly DependencyProperty RowHeightProperty = DependencyProperty.Register(
            "RowHeight",
            typeof(double),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(DefaultRowHeight, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceRowSize));

        public double RowHeight
        {
            get { return (double)GetValue(RowHeightProperty); }
            set { SetValue(RowHeightProperty, value); }
        }

        private static object CoerceRowSize(DependencyObject d, object baseValue)
        {
            return SizeBetween(baseValue, 4d, DefaultRowHeight);
        }

        /// <summary>行间距。</summary>
        [Category("Fluent UI")]
        [Description("行间距。")]
        public static readonly DependencyProperty RowGapProperty = DependencyProperty.Register(
            "RowGap",
            typeof(double),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(DefaultRowGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceRowGap));

        public double RowGap
        {
            get { return (double)GetValue(RowGapProperty); }
            set { SetValue(RowGapProperty, value); }
        }

        private static object CoerceRowGap(DependencyObject d, object baseValue)
        {
            return SizeBetween(baseValue, 0d, DefaultRowGap);
        }

        /// <summary>行与方块的圆角半径。</summary>
        [Category("Fluent UI")]
        [Description("行与方块的圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(double),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(DefaultCornerRadius, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceCornerRadius));

        public double CornerRadius
        {
            get { return (double)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private static object CoerceCornerRadius(DependencyObject d, object baseValue)
        {
            return SizeBetween(baseValue, 0d, DefaultCornerRadius);
        }

        /// <summary>是否画左侧的头像圆（仅 <see cref="FluentSkeletonShape.Lines"/> 形状）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否画左侧的头像圆。")]
        public static readonly DependencyProperty ShowAvatarProperty = DependencyProperty.Register(
            "ShowAvatar",
            typeof(bool),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public bool ShowAvatar
        {
            get { return (bool)GetValue(ShowAvatarProperty); }
            set { SetValue(ShowAvatarProperty, value); }
        }

        /// <summary>头像圆的直径。</summary>
        [Category("Fluent UI")]
        [Description("头像圆的直径。")]
        public static readonly DependencyProperty AvatarSizeProperty = DependencyProperty.Register(
            "AvatarSize",
            typeof(double),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(DefaultAvatarSize, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceAvatarSize));

        public double AvatarSize
        {
            get { return (double)GetValue(AvatarSizeProperty); }
            set { SetValue(AvatarSizeProperty, value); }
        }

        private static object CoerceAvatarSize(DependencyObject d, object baseValue)
        {
            return SizeBetween(baseValue, 8d, DefaultAvatarSize);
        }

        /// <summary>是否扫高光；关掉后只剩静态灰块。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否扫高光动画。")]
        public static readonly DependencyProperty AnimateProperty = DependencyProperty.Register(
            "Animate",
            typeof(bool),
            typeof(FluentSkeleton),
            new PropertyMetadata(true, OnAnimateChanged));

        public bool Animate
        {
            get { return (bool)GetValue(AnimateProperty); }
            set { SetValue(AnimateProperty, value); }
        }

        private static void OnAnimateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentSkeleton)d).SyncShimmer();
        }

        /// <summary>
        /// 高光当前位置（0 在左外侧、1 在右外侧），动画驱动，供自定义绘制读取。
        /// <para>
        /// 这里刻意不用 <c>RegisterReadOnly</c>：只读依赖属性带 <c>IsAnimationProhibited</c> 标记，
        /// <c>BeginAnimation</c> 会直接抛「不是可动态的」。CLR 包装仍只给读，写入只走动画与内部复位。
        /// </para>
        /// </summary>
        public static readonly DependencyProperty ShimmerPhaseProperty = DependencyProperty.Register(
            "ShimmerPhase",
            typeof(double),
            typeof(FluentSkeleton),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        public double ShimmerPhase
        {
            get { return (double)GetValue(ShimmerPhaseProperty); }
        }

        /// <summary>把尺寸夹进 <c>[floor, MaxLength]</c>；NaN 退回该属性的默认值，无穷按边界收。</summary>
        private static object SizeBetween(object baseValue, double floor, double fallback)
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

            return value > MaxLength ? MaxLength : value;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = Shape == FluentSkeletonShape.Lines ? PreferredLinesWidth : PreferredBlockSize;
            double height = Shape == FluentSkeletonShape.Lines ? LinesExtent() : PreferredBlockSize;
            return new Size(double.IsInfinity(availableSize.Width) ? width : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? height : availableSize.Height);
        }

        /// <summary>行数形状的自然高度：行堆叠与头像取大者。</summary>
        private double LinesExtent()
        {
            int rows = RowCount();
            double stack = rows * RowHeight + (rows - 1) * RowGap;
            return ShowAvatar ? Math.Max(stack, AvatarSize) : stack;
        }

        private int RowCount()
        {
            int lines = Lines;
            return lines < 1 ? 1 : (lines > MaxLines ? MaxLines : lines);
        }

        /// <summary>在显示中、启用且开启动画时才跑高光。</summary>
        private void SyncShimmer()
        {
            if (Animate && IsVisible && IsLoaded)
            {
                StartShimmer();
                return;
            }

            StopShimmer();
        }

        private void StartShimmer()
        {
            if (_animating)
            {
                return;
            }

            var animation = new DoubleAnimation(0d, 1d, new Duration(TimeSpan.FromSeconds(ShimmerSeconds)))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };

            BeginAnimation(ShimmerPhaseProperty, animation);
            _animating = true;
        }

        private void StopShimmer()
        {
            if (!_animating)
            {
                return;
            }

            BeginAnimation(ShimmerPhaseProperty, null);
            SetValue(ShimmerPhaseProperty, 0d);
            _animating = false;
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

                FluentPalette palette = ApplicationThemeManager.Palette;
                Brush fill = IsEnabled ? palette.SubtleFillTertiaryBrush : palette.SubtleFillDisabledBrush;
                DrawShape(drawingContext, fill, width, height);

                if (!_animating)
                {
                    return;
                }

                Brush band = BuildBand(palette, width);
                DrawShape(drawingContext, band, width, height);
            }
        }

        /// <summary>按当前形状用给定画笔画一遍，占位块与高光带走同一条路径。</summary>
        private void DrawShape(DrawingContext drawingContext, Brush brush, double width, double height)
        {
            if (Shape == FluentSkeletonShape.Block)
            {
                FluentPainting.FillRoundedRect(drawingContext, brush, new Rect(0, 0, width, height), CornerRadius);
                return;
            }

            if (Shape == FluentSkeletonShape.Circle)
            {
                double diameter = Math.Min(width, height);
                drawingContext.DrawEllipse(brush, null, new Point(width / 2, height / 2), diameter / 2, diameter / 2);
                return;
            }

            DrawLines(drawingContext, brush, width, height);
        }

        private void DrawLines(DrawingContext drawingContext, Brush brush, double width, double height)
        {
            int rows = RowCount();
            double rowHeight = RowHeight;
            double rowGap = RowGap;
            double left = 0;
            if (ShowAvatar)
            {
                double diameter = Math.Min(AvatarSize, height);
                drawingContext.DrawEllipse(brush, null, new Point(diameter / 2, height / 2), diameter / 2, diameter / 2);
                left = diameter + (rowGap > 0 ? rowGap : 4);
            }

            double track = Math.Max(1, width - left);
            double total = rows * rowHeight + (rows - 1) * rowGap;
            double top = Math.Max(0, (height - total) / 2);
            double radius = Math.Min(CornerRadius, rowHeight / 2);
            for (int i = 0; i < rows; i++)
            {
                // 末行收成三分之二，读起来像一段没写完的正文
                double rowWidth = i == rows - 1 && rows > 1 ? track * 2 / 3 : track;
                Rect row = new Rect(left, top + i * (rowHeight + rowGap), Math.Max(1, rowWidth), rowHeight);
                FluentPainting.FillRoundedRect(drawingContext, brush, row, radius);
            }
        }

        /// <summary>
        /// 造一条横扫整块区域的高光带：绝对坐标映射，所以多个占位块共享同一道波峰，
        /// 看起来是「一张骨架被扫过」而不是每块各自闪。色调跟着主题走，浅深两边都看得见。
        /// </summary>
        private Brush BuildBand(FluentPalette palette, double width)
        {
            Color tint = palette.TextFillSecondary;
            Color clear = Color.FromArgb(0, tint.R, tint.G, tint.B);
            Color peak = Color.FromArgb((byte)Math.Min((int)tint.A, (int)MaxHighlightAlpha), tint.R, tint.G, tint.B);

            if (_band == null)
            {
                _band = new LinearGradientBrush();
                _band.MappingMode = BrushMappingMode.Absolute;
                _band.StartPoint = new Point(0, 0);
                _band.EndPoint = new Point(1, 0);
                _band.GradientStops.Add(new GradientStop(clear, 0d));
                _band.GradientStops.Add(new GradientStop(peak, 0d));
                _band.GradientStops.Add(new GradientStop(clear, 0d));
            }

            // 波峰从左外侧走到右外侧，端点处三段偏移会挤到同一头，画出来正好是「没有带子」
            double center = -0.5 + ShimmerPhase * 2;
            _band.EndPoint = new Point(Math.Max(1, width), 0);
            _band.GradientStops[0].Color = clear;
            _band.GradientStops[1].Color = peak;
            _band.GradientStops[2].Color = clear;
            _band.GradientStops[0].Offset = Between(center - 0.35);
            _band.GradientStops[1].Offset = Between(center);
            _band.GradientStops[2].Offset = Between(center + 0.35);
            return _band;
        }

        private static double Between(double value)
        {
            return value < 0 ? 0 : (value > 1 ? 1 : value);
        }
    }
}
