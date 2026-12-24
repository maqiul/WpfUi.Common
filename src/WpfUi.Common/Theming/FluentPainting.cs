using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WpfUi.Common.Theming
{
    /// <summary>
    /// 自绘控件共用的绘制小工具。WinformUi 里这些活儿由 <c>FluentGraphics</c> 承担，
    /// 差别是 GDI+ 要手工混合半透明色，WPF 直接把带 alpha 的画刷交给合成器即可。
    /// </summary>
    internal static class FluentPainting
    {
        /// <summary>
        /// 每设备独立像素与逻辑像素的比值。net46 没有 <c>VisualTreeHelper.GetDpi</c>，
        /// 取组成变换的 M11（等于 DPI/96），四个目标框架上行为一致。
        /// </summary>
        public static double PixelsPerDip(Visual visual)
        {
            PresentationSource source = PresentationSource.FromVisual(visual);
            return source != null && source.CompositionTarget != null ? source.CompositionTarget.TransformToDevice.M11 : 1.0;
        }

        private static readonly string[] PreferredMonoFamilies = { "Fira Code", "Cascadia Code", "JetBrains Mono", "Consolas" };

        private static FontFamily _monoFamily;

        /// <summary>
        /// 等宽字族：按 <see cref="PreferredMonoFamilies"/> 的顺序取系统里第一个装着的编程字体，
        /// 都没有就退到 Courier New（Windows 自带，永远拿得到）。字族名只解析一次。
        /// </summary>
        public static FontFamily Mono
        {
            get
            {
                if (_monoFamily != null)
                {
                    return _monoFamily;
                }

                string picked = null;
                foreach (FontFamily family in Fonts.SystemFontFamilies)
                {
                    foreach (string candidate in PreferredMonoFamilies)
                    {
                        if (string.Equals(family.Source, candidate, StringComparison.OrdinalIgnoreCase))
                        {
                            picked = candidate;
                            break;
                        }
                    }

                    if (picked != null)
                    {
                        break;
                    }
                }

                _monoFamily = new FontFamily(picked ?? "Courier New");
                return _monoFamily;
            }
        }

        /// <summary>
        /// 图像源的像素宽。<see cref="ImageSource"/> 本身只有逻辑尺寸（DIP），位图才有真实像素；
        /// 矢量源（<c>DrawingImage</c> 等）退回逻辑宽，96DPI 下两者等值。
        /// </summary>
        public static int PixelWidth(ImageSource source)
        {
            if (source == null)
            {
                return 0;
            }

            BitmapSource bitmap = source as BitmapSource;
            if (bitmap != null)
            {
                return bitmap.PixelWidth;
            }

            return (int)Math.Round(source.Width);
        }

        /// <summary>图像源的像素高，规则同 <see cref="PixelWidth"/>。</summary>
        public static int PixelHeight(ImageSource source)
        {
            if (source == null)
            {
                return 0;
            }

            BitmapSource bitmap = source as BitmapSource;
            if (bitmap != null)
            {
                return bitmap.PixelHeight;
            }

            return (int)Math.Round(source.Height);
        }

        /// <summary>矩形中心点。net46 的 <c>Rect</c> 没有 <c>Center</c> 属性，四个目标框架统一用本方法。</summary>
        public static Point Center(Rect bounds)
        {
            return new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        }

        /// <summary>
        /// 把绘制裁到控件自身矩形，返回 <c>using</c> 用完即弹出。WPF 的 <see cref="FrameworkElement"/> 默认
        /// <c>ClipToBounds=false</c>，而蓝本的 GDI+ <c>Graphics</c> 天生裁在客户区里——自绘控件照搬
        /// 绘制算术后，跨边界的半行、半块与「最短长度顶过视口」的滚动条在 WPF 会画到兄弟控件身上。
        /// <see cref="DrawingContext.PushClip"/> 只有配对的 <c>Pop</c>，这里包成令牌免得中途 return 漏弹。
        /// </summary>
        public static IDisposable ClipToSelf(DrawingContext drawingContext, FrameworkElement element)
        {
            drawingContext.PushClip(new RectangleGeometry(
                new Rect(0, 0, Math.Max(0, element.ActualWidth), Math.Max(0, element.ActualHeight))));
            return new PopOnDispose(drawingContext);
        }

        private sealed class PopOnDispose : IDisposable
        {
            private DrawingContext _drawingContext;

            internal PopOnDispose(DrawingContext drawingContext)
            {
                _drawingContext = drawingContext;
            }

            public void Dispose()
            {
                DrawingContext drawingContext = _drawingContext;
                if (drawingContext == null)
                {
                    return;
                }

                _drawingContext = null;
                drawingContext.Pop();
            }
        }

        /// <summary>
        /// 排版框宽度取值域。FormattedText 的 MaxTextWidth 只接受 (0, 上限] 内的有限值，
        /// 传入 NaN、无穷或超上限会直接抛异常，控件在 OnRender 里算出的宽度必须先夹一道。
        /// </summary>
        internal const double ParagraphWidthLimit = 3579139.4066666667;

        /// <summary>把排版框宽度夹进 <see cref="ParagraphWidthLimit"/>，非正与 NaN 落到 1。</summary>
        internal static double ClampParagraphWidth(double maxWidth)
        {
            // NaN 与任何比较都是 false，写成 maxWidth < 1 会放 NaN 过关
            if (!(maxWidth > 1.0))
            {
                return 1.0;
            }

            return maxWidth > ParagraphWidthLimit ? ParagraphWidthLimit : maxWidth;
        }

        /// <summary>
        /// 尺寸类分量的下限夹取。<see cref="Math.Max(double,double)"/> 对 NaN 原样返回、对正无穷照单收下，
        /// 两者一路带进布局就会抛「DesiredSize 不能是 NaN/无穷」，这里统一压回下限。
        /// </summary>
        /// <param name="value">待夹取的值。</param>
        /// <param name="floor">下限，非有限值与更小的值都落到它。</param>
        /// <returns>有限且不小于下限的值。</returns>
        internal static double FiniteAtLeast(double value, double floor)
        {
            return value > floor && !double.IsPositiveInfinity(value) ? value : floor;
        }

        /// <summary>
        /// 数值是否为可直接参与布局与绘制的有限值。net46 没有 <c>double.IsFinite</c>，统一走这里。
        /// </summary>
        /// <param name="value">待判定的值。</param>
        /// <returns>非 NaN 且非无穷时为 true。</returns>
        internal static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <summary>造一段单行、超宽省略、按 alignment 对齐的文字。</summary>
        public static FormattedText Text(string text, Brush brush, FontFamily family, double size, FontWeight weight, double maxWidth, TextAlignment alignment, Visual reference)
        {
            var typeface = new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal);
            FormattedText formatted = CreateText(text ?? string.Empty, typeface, size, brush, reference);
            formatted.MaxTextWidth = ClampParagraphWidth(maxWidth);
            formatted.MaxLineCount = 1;
            formatted.Trimming = TextTrimming.CharacterEllipsis;
            formatted.TextAlignment = alignment;
            return formatted;
        }

        /// <summary>
        /// 把文字画在 center 正中。
        /// <see cref="Text"/> 造出来的文字带着有限的 MaxTextWidth，居中对齐时 WPF 是把行排在
        /// 那个排版框里，而 <see cref="FormattedText.Width"/> 只报行宽本身；按 Width 定位等于
        /// 又偏移了 (MaxTextWidth - Width) / 2，所以居中要按排版框宽度算。
        /// </summary>
        public static void DrawCentered(DrawingContext drawingContext, FormattedText text, Point center)
        {
            double width = text.Width;
            if (text.TextAlignment == TextAlignment.Center && !double.IsPositiveInfinity(text.MaxTextWidth))
            {
                width = text.MaxTextWidth;
            }

            drawingContext.DrawText(text, new Point(center.X - width / 2, center.Y - text.Height / 2));
        }

        /// <summary>圆角矩形填充，radius 超过短边一半时自动收敛，免得画出花瓣。</summary>
        public static void FillRoundedRect(DrawingContext drawingContext, Brush brush, Rect bounds, double radius)
        {
            double clamp = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);
            drawingContext.DrawRoundedRectangle(brush, null, bounds, clamp, clamp);
        }

        /// <summary>焦点外框：2 粗的外圈加 1 粗的内圈，与 WinformUi 的 DrawFocusVisual 同款。</summary>
        public static void DrawFocusVisual(DrawingContext drawingContext, FluentPalette palette, Rect bounds, double radius)
        {
            drawingContext.DrawRoundedRectangle(null, new Pen(palette.FocusStrokeOuterBrush, 2), bounds, radius + 1, radius + 1);
            Rect inner = new Rect(bounds.X + 2, bounds.Y + 2, Math.Max(0, bounds.Width - 4), Math.Max(0, bounds.Height - 4));
            drawingContext.DrawRoundedRectangle(null, new Pen(palette.FocusStrokeInnerBrush, 1), inner, radius, radius);
        }

        /// <summary>
        /// Fluent 立体描边：底部 3 DIP 内由重转轻，其余三面统一用轻色，对应 WinformUi 的 DrawElevationBorder。
        /// 与主题字典里的 <c>ControlElevationBorderBrush</c> 同一套几何（共用 <see cref="ElevationBorder"/>），
        /// 自绘外壳与模板外壳因此不会出现两种边框观感。
        /// </summary>
        public static void DrawElevationBorder(DrawingContext drawingContext, FluentPalette palette, Rect bounds, double radius)
        {
            drawingContext.DrawRoundedRectangle(null, new Pen(ControlElevationBorder(palette), 1), bounds, radius, radius);
        }

        private static FluentPalette _elevationPalette;
        private static Brush _elevationBorder;

        /// <summary>常态控件描边（上轻下重的底部渐隐带），按调色板缓存。</summary>
        public static Brush ControlElevationBorder(FluentPalette palette)
        {
            if (!ReferenceEquals(_elevationPalette, palette))
            {
                _elevationBorder = ElevationBorder(palette.ControlStrokeSecondary, palette.ControlStrokeDefault);
                _elevationPalette = palette;
            }

            return _elevationBorder;
        }

        /// <summary>
        /// 造一条底部 3 DIP 的浮起描边渐变。WinUI 的浮起感只在底部 3 DIP 内「由重转轻」，
        /// 其余三面统一用轻色；若把渐变铺满整个高度，32 DIP 高的壳子上半截会被拉淡到几乎看不见。
        /// </summary>
        public static LinearGradientBrush ElevationBorder(Color strongerBottom, Color lighterTop)
        {
            var brush = new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 3),
                // 轴心翻到包围盒中线，3 DIP 的渐变带就从顶端挪到底端
                RelativeTransform = new ScaleTransform(0.0, 0.5, 1.0, -1.0)
            };
            brush.GradientStops.Add(new GradientStop(strongerBottom, 0.33));
            brush.GradientStops.Add(new GradientStop(lighterTop, 1.0));
            brush.Freeze();
            return brush;
        }

        /// <summary>把图标字形在 bounds 正中画出来。</summary>
        public static void DrawGlyph(DrawingContext drawingContext, string glyph, Brush brush, double size, Rect bounds, Visual reference)
        {
            FormattedText text = Text(glyph, brush, FluentTypography.RegularIcon, size, FontWeights.Normal, bounds.Width, TextAlignment.Center, reference);
            drawingContext.DrawText(text, new Point(bounds.X, bounds.Y + (bounds.Height - text.Height) / 2));
        }

#if NET46
        // net46 的 FormattedText 还没有 pixelsPerDip 重载（带该重载的那版把第 7 参换成了 NumberSubstitution）
        private static FormattedText CreateText(string text, Typeface typeface, double size, Brush brush, Visual reference)
        {
            return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, brush);
        }
#else
        private static FormattedText CreateText(string text, Typeface typeface, double size, Brush brush, Visual reference)
        {
            return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, brush, PixelsPerDip(reference));
        }
#endif
    }
}
