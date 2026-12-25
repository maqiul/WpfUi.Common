using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 圆弧：在自身范围内画一段带圆头的圆环弧，常用于仪表盘、环形进度底与装饰。
    /// 对应 WinformUi 的 <c>FluentArc</c>（定义在 <c>FluentMisc.cs</c>，那边用 GDI+ 的
    /// <c>Graphics.DrawArc</c> 加圆头画笔自绘）。
    /// <para>
    /// WPF 化的属性映射：蓝本的 <c>RectangleF(_thickness/2, ..., Width - _thickness, Height - _thickness)</c>
    /// 直接对应 <see cref="Rect"/>，圆头画笔对应 <see cref="Pen.StartLineCap"/> /
    /// <see cref="Pen.EndLineCap"/> 为 <see cref="PenLineCap.Round"/>；角度约定与 GDI+ 保持一致
    /// （0 度指向 3 点钟方向，顺时针为正，正值扫过 <see cref="EndAngle"/> − <see cref="StartAngle"/>）。
    /// <c>ArcColor = Color.Empty</c> 的「跟随主题」换成 <see cref="Colors.Transparent"/> 哨兵，
    /// 未指定时取主题强调色；蓝本的固定 48×48 默认尺寸转为 <see cref="MeasureOverride"/>
    /// 里的自然尺寸，宿主给有限约束时按约束铺放。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 圆弧：可设起止角度与线宽的部分圆环，默认取主题强调色。")]
    public class FluentArc : Control
    {
        static FluentArc()
        {
            FluentContainerDefaults.Apply(typeof(FluentArc));
        }

        /// <summary>未显式给尺寸时申请的默认边长（DIP），与 WinformUi 的默认 Size 对齐。</summary>
        public const double DefaultSize = 48;

        /// <summary>线宽下限（DIP）。</summary>
        public const double MinimumThickness = 0.5;

        /// <summary>创建圆弧控件。</summary>
        public FluentArc()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            IsTabStop = false;
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>起始角度（度，0 度指向 3 点钟方向，顺时针为正），与蓝本默认 0 一致。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("起始角度（度），0 度指向 3 点钟方向，顺时针为正。")]
        public static readonly DependencyProperty StartAngleProperty = DependencyProperty.Register(
            "StartAngle",
            typeof(double),
            typeof(FluentArc),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>起始角度，见 <see cref="StartAngleProperty"/>。</summary>
        public double StartAngle
        {
            get { return (double)GetValue(StartAngleProperty); }
            set { SetValue(StartAngleProperty, value); }
        }

        /// <summary>终止角度（度），与蓝本默认 270 一致；等于起始角度时不绘制。</summary>
        [Category("Fluent UI")]
        [DefaultValue(270d)]
        [Description("终止角度（度），与起始角度相同则不绘制。")]
        public static readonly DependencyProperty EndAngleProperty = DependencyProperty.Register(
            "EndAngle",
            typeof(double),
            typeof(FluentArc),
            new FrameworkPropertyMetadata(270d, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>终止角度，见 <see cref="EndAngleProperty"/>。</summary>
        public double EndAngle
        {
            get { return (double)GetValue(EndAngleProperty); }
            set { SetValue(EndAngleProperty, value); }
        }

        /// <summary>弧线线宽（DIP），小于 0.5 按 0.5 处理，同时决定环形外接矩形的外缩。</summary>
        [Category("Fluent UI")]
        [DefaultValue(4d)]
        [Description("弧线线宽。")]
        public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
            "Thickness",
            typeof(double),
            typeof(FluentArc),
            new FrameworkPropertyMetadata(4d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceThickness));

        /// <summary>线宽，见 <see cref="ThicknessProperty"/>。</summary>
        public double Thickness
        {
            get { return (double)GetValue(ThicknessProperty); }
            set { SetValue(ThicknessProperty, value); }
        }

        /// <summary>
        /// 弧线颜色。保持默认的 <see cref="Colors.Transparent"/> 表示「未指定」，绘制时回落到
        /// 主题强调色（对应蓝本的 <c>Color.Empty</c>，也与本库 <c>FluentCardColor</c> 同一约定）。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(Color), "Transparent")]
        [Description("弧线颜色，保持 Transparent 则使用主题强调色。")]
        public static readonly DependencyProperty ArcColorProperty = DependencyProperty.Register(
            "ArcColor",
            typeof(Color),
            typeof(FluentArc),
            new FrameworkPropertyMetadata(Colors.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>弧线颜色，见 <see cref="ArcColorProperty"/>。</summary>
        public Color ArcColor
        {
            get { return (Color)GetValue(ArcColorProperty); }
            set { SetValue(ArcColorProperty, value); }
        }

        /// <summary>宿主给了有限约束就交回约束，否则申请蓝本同款的 48×48。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(Resolve(availableSize.Width), Resolve(availableSize.Height));
        }

        /// <summary>画出一段圆头圆弧；整圆（扫过 360 度及以上）退化为等宽圆环。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            double width = ActualWidth;
            double height = ActualHeight;
            double thickness = Thickness;
            double sweep = EndAngle - StartAngle;
            if (width <= 0 || height <= 0 || Math.Abs(sweep) < 0.01)
            {
                return;
            }

            Rect bounds = new Rect(thickness / 2, thickness / 2, Math.Max(0, width - thickness), Math.Max(0, height - thickness));
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            Brush brush = ArcColor == Colors.Transparent
                ? ApplicationThemeManager.Palette.SystemAccentColorPrimaryBrush
                : FrozenBrush(ArcColor);
            Pen pen = new Pen(brush, thickness);
            pen.StartLineCap = PenLineCap.Round;
            pen.LineJoin = PenLineJoin.Round;
            pen.EndLineCap = PenLineCap.Round;
            pen.Freeze();

            if (Math.Abs(sweep) >= 360)
            {
                drawingContext.DrawEllipse(null, pen, new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2), bounds.Width / 2, bounds.Height / 2);
                return;
            }

            Point start = PointAt(bounds, StartAngle);
            Point end = PointAt(bounds, EndAngle);
            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(start, false, false);
                context.ArcTo(
                    end,
                    new Size(bounds.Width / 2, bounds.Height / 2),
                    0,
                    Math.Abs(sweep) > 180,
                    sweep > 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                    true,
                    false);
            }

            geometry.Freeze();
            drawingContext.DrawGeometry(null, pen, geometry);
        }

        /// <summary>按 GDI+ 的角度约定取椭圆上的点：0 度在 3 点钟方向，顺时针为正。</summary>
        private static Point PointAt(Rect bounds, double degrees)
        {
            double radians = degrees * Math.PI / 180d;
            return new Point(
                bounds.X + bounds.Width / 2 + Math.Cos(radians) * bounds.Width / 2,
                bounds.Y + bounds.Height / 2 + Math.Sin(radians) * bounds.Height / 2);
        }

        private static Brush FrozenBrush(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static object CoerceThickness(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return double.IsNaN(value) || value < MinimumThickness ? MinimumThickness : value;
        }

        private static double Resolve(double available)
        {
            if (double.IsNaN(available) || double.IsPositiveInfinity(available))
            {
                return DefaultSize;
            }

            return Math.Max(0, available);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
