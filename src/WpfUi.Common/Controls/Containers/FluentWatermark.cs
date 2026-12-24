using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 水印层：把一段文字按角度旋转后平铺（或居中单枚）画在内容之下，用于标记草稿、加盖品牌。
    /// 对应 WinformUi 的 <c>FluentWatermark</c>（那边是自带子控件的自绘 <c>Panel</c>）。
    /// <para>
    /// WPF 化的取舍与属性映射：
    /// <list type="bullet">
    /// <item>宿主语义由 <see cref="Decorator"/> 承担 —— <c>&lt;ui:FluentWatermark&gt; 里直接放被水印覆盖的内容</c>，
    /// <see cref="OnRender"/> 的绘制位于子元素之下，等价于蓝本「画在子控件背后」；</item>
    /// <item>蓝本的 <c>override Text</c>（Panel 自带的 Text 并非渲染属性）在这里是全新的
    /// <see cref="Text"/> 依赖属性；</item>
    /// <item><c>WatermarkColor = Color.Empty</c> 的「跟随主题」在 WPF 里没有对应值，
    /// 改用 <see cref="Colors.Transparent"/> 作为哨兵（与本库 <c>FluentCardColor.AccentColor</c> 同一约定）；</item>
    /// <item>GDI+ 需要手工把半透明色与底色混合，这里只压 alpha 后交给 WPF 合成器；
    /// 蓝本按 96 dpi 缩放字号，WPF 的 DIP 已内置该缩放，故 <see cref="FontSize"/> 直接就是 DIP；</item>
    /// <item>整层默认 <c>IsHitTestVisible = false</c>，水印不会抢走内容的鼠标输入。</item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("平铺旋转文字水印层，覆盖在其内容之下。")]
    public class FluentWatermark : Decorator
    {
        /// <summary>无宿主内容时申请的默认宽（DIP），与 WinformUi 的默认 Size 对齐。</summary>
        public const double PreferredWidth = 360;

        /// <summary>无宿主内容时申请的默认高（DIP），与 WinformUi 的默认 Size 对齐。</summary>
        public const double PreferredHeight = 240;

        /// <summary>单个水印单元的最小边长（DIP），蓝本同款 16。</summary>
        public const double MinimumTileSize = 16;

        /// <summary>字号下限（DIP），蓝本同款 6。</summary>
        public const double MinimumFontSize = 6;

        /// <summary>创建水印层。</summary>
        public FluentWatermark()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            IsHitTestVisible = false;
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>水印文字，默认与蓝本一致取 "Watermark"；空串不绘制。</summary>
        [Category("Fluent UI")]
        [DefaultValue("Watermark")]
        [Localizable(true)]
        [Description("水印文字，空串则不绘制。")]
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata("Watermark", FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>水印文字，见 <see cref="TextProperty"/>。</summary>
        public string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value ?? string.Empty); }
        }

        /// <summary>每枚水印的旋转角度（度，顺时针为正），默认与蓝本一致取 -30。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-30d)]
        [Description("每枚水印的旋转角度（度）。")]
        public static readonly DependencyProperty AngleProperty = DependencyProperty.Register(
            "Angle",
            typeof(double),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata(-30d, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>旋转角度，见 <see cref="AngleProperty"/>。</summary>
        public double Angle
        {
            get { return (double)GetValue(AngleProperty); }
            set { SetValue(AngleProperty, value); }
        }

        /// <summary>水印浓度，0（不可见）到 1（实心），负值按 0、大于 1 按 1 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.12d)]
        [Description("水印浓度，0 到 1。")]
        public static readonly DependencyProperty WatermarkOpacityProperty = DependencyProperty.Register(
            "WatermarkOpacity",
            typeof(double),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata(0.12d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceOpacity));

        /// <summary>水印浓度，见 <see cref="WatermarkOpacityProperty"/>。改名是为了不遮住 <c>UIElement.Opacity</c>。</summary>
        public double WatermarkOpacity
        {
            get { return (double)GetValue(WatermarkOpacityProperty); }
            set { SetValue(WatermarkOpacityProperty, value); }
        }

        /// <summary>是否平铺：为真时按 <see cref="TileWidth"/> / <see cref="TileHeight"/> 铺满整面，为假时居中单枚。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("平铺水印，关闭则只在正中画一枚。")]
        public static readonly DependencyProperty TileProperty = DependencyProperty.Register(
            "Tile",
            typeof(bool),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否平铺，见 <see cref="TileProperty"/>。</summary>
        public bool Tile
        {
            get { return (bool)GetValue(TileProperty); }
            set { SetValue(TileProperty, value); }
        }

        /// <summary>平铺单元宽度（DIP），小于 16 按 16 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(200d)]
        [Description("平铺单元宽度。")]
        public static readonly DependencyProperty TileWidthProperty = DependencyProperty.Register(
            "TileWidth",
            typeof(double),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata(200d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceTileWidth));

        /// <summary>平铺单元宽度，见 <see cref="TileWidthProperty"/>。</summary>
        public double TileWidth
        {
            get { return (double)GetValue(TileWidthProperty); }
            set { SetValue(TileWidthProperty, value); }
        }

        /// <summary>平铺单元高度（DIP），小于 16 按 16 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(140d)]
        [Description("平铺单元高度。")]
        public static readonly DependencyProperty TileHeightProperty = DependencyProperty.Register(
            "TileHeight",
            typeof(double),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata(140d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceTileHeight));

        /// <summary>平铺单元高度，见 <see cref="TileHeightProperty"/>。</summary>
        public double TileHeight
        {
            get { return (double)GetValue(TileHeightProperty); }
            set { SetValue(TileHeightProperty, value); }
        }

        /// <summary>
        /// 水印颜色。保持默认的 <see cref="Colors.Transparent"/> 表示「未指定」，
        /// 由绘制时回落到主题正文次级文字色（对应蓝本的 <c>Color.Empty</c>）。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(Color), "Transparent")]
        [Description("水印颜色，保持 Transparent 则跟随主题文字色。")]
        public static readonly DependencyProperty WatermarkColorProperty = DependencyProperty.Register(
            "WatermarkColor",
            typeof(Color),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata(Colors.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>水印颜色，见 <see cref="WatermarkColorProperty"/>。</summary>
        public Color WatermarkColor
        {
            get { return (Color)GetValue(WatermarkColorProperty); }
            set { SetValue(WatermarkColorProperty, value); }
        }

        /// <summary>水印字号（DIP），小于 6 按 6 处理；蓝本的像素字号按 96 dpi 换算即为本值。</summary>
        [Category("Fluent UI")]
        [DefaultValue(20d)]
        [Description("水印字号。")]
        public static readonly DependencyProperty FontSizeProperty = DependencyProperty.Register(
            "FontSize",
            typeof(double),
            typeof(FluentWatermark),
            new FrameworkPropertyMetadata(20d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceFontSize));

        /// <summary>水印字号，见 <see cref="FontSizeProperty"/>。</summary>
        public double FontSize
        {
            get { return (double)GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        /// <summary>有内容时透传其测量结果；无内容时给出蓝本同款的默认尺寸，且不超过宿主给定的有限约束。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElement child = Child;
            if (child != null)
            {
                child.Measure(availableSize);
                return child.DesiredSize;
            }

            return new Size(ResolveDefault(availableSize.Width, PreferredWidth), ResolveDefault(availableSize.Height, PreferredHeight));
        }

        /// <summary>无内容时铺满宿主给定的有限面积，有内容时交回 <see cref="Decorator"/> 的原生摆放。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (Child == null)
            {
                return finalSize;
            }

            return base.ArrangeOverride(finalSize);
        }

        /// <summary>在内容之下绘制旋转平铺的水印文字。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                string text = Text;
                double opacity = WatermarkOpacity;
                if (string.IsNullOrEmpty(text) || opacity <= 0)
                {
                    return;
                }

                double width = RenderSize.Width;
                double height = RenderSize.Height;
                if (width <= 0 || height <= 0)
                {
                    return;
                }

                Color baseColor = WatermarkColor == Colors.Transparent ? ApplicationThemeManager.Palette.TextFillSecondary : WatermarkColor;
                byte alpha = (byte)Math.Round((double)baseColor.A * Math.Min(1d, opacity));
                SolidColorBrush brush = new SolidColorBrush(Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B));
                brush.Freeze();

                double tileWidth = TileWidth;
                double tileHeight = TileHeight;
                FormattedText formatted = FluentPainting.Text(
                    text,
                    brush,
                    FluentTypography.Text,
                    FontSize,
                    FontWeights.Bold,
                    Tile ? tileWidth : width,
                    TextAlignment.Center,
                    this);

                if (Tile)
                {
                    int columns = (int)(width / tileWidth) + 2;
                    int rows = (int)(height / tileHeight) + 2;
                    for (int row = -1; row < rows; row++)
                    {
                        for (int column = -1; column < columns; column++)
                        {
                            DrawMark(drawingContext, formatted, column * tileWidth + tileWidth / 2, row * tileHeight + tileHeight / 2);
                        }
                    }

                    return;
                }

                DrawMark(drawingContext, formatted, width / 2, height / 2);
            }
        }

        /// <summary>把坐标系挪到单元中心并旋转，然后在原点居中画一枚水印。</summary>
        private void DrawMark(DrawingContext drawingContext, FormattedText text, double centerX, double centerY)
        {
            drawingContext.PushTransform(new TranslateTransform(centerX, centerY));
            drawingContext.PushTransform(new RotateTransform(Angle));
            FluentPainting.DrawCentered(drawingContext, text, new Point(0, 0));
            drawingContext.Pop();
            drawingContext.Pop();
        }

        private static object CoerceOpacity(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value) || value < 0)
            {
                return 0d;
            }

            return value > 1 ? 1d : value;
        }

        private static object CoerceTileWidth(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return double.IsNaN(value) || value < MinimumTileSize ? MinimumTileSize : value;
        }

        private static object CoerceTileHeight(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return double.IsNaN(value) || value < MinimumTileSize ? MinimumTileSize : value;
        }

        private static object CoerceFontSize(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return double.IsNaN(value) || value < MinimumFontSize ? MinimumFontSize : value;
        }

        /// <summary>宿主给出有限约束时按约束取默认尺寸，否则取不了无限大就退回蓝本默认值。</summary>
        private static double ResolveDefault(double availableSize, double preferred)
        {
            if (double.IsNaN(availableSize) || double.IsPositiveInfinity(availableSize))
            {
                return preferred;
            }

            return Math.Max(0, Math.Min(preferred, availableSize));
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
