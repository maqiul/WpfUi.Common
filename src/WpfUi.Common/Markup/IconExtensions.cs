using System;
using System.Windows.Markup;
using System.Windows.Media;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Markup
{
    /// <summary>
    /// XAML 里直接写符号图标：<code>Icon="{ui:SymbolIcon Home24}"</code>，
    /// 填充版 <code>Icon="{ui:SymbolIcon Home24, Filled=True}"</code>。
    /// </summary>
    [ContentProperty(nameof(Symbol))]
    [MarkupExtensionReturnType(typeof(SymbolIcon))]
    public class SymbolIconExtension : MarkupExtension
    {
        public SymbolIconExtension()
        {
        }

        public SymbolIconExtension(SymbolRegular symbol)
        {
            Symbol = symbol;
        }

        public SymbolIconExtension(SymbolRegular symbol, bool filled)
        {
            Symbol = symbol;
            Filled = filled;
        }

        [ConstructorArgument("symbol")]
        public SymbolRegular Symbol { get; set; }

        /// <summary>使用同名的填充符号。</summary>
        public bool Filled { get; set; }

        public double FontSize { get; set; } = 16.0;

        public Brush Foreground { get; set; }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            // Filled=true 时由 SymbolIcon 按名称切到同族填充符号（无同名成员则为空图标）
            SymbolIcon icon = new SymbolIcon(Symbol, FontSize, Filled);

            if (Foreground != null)
            {
                icon.Foreground = Foreground;
            }

            return icon;
        }
    }

    /// <summary>
    /// XAML 里直接写字形图标：<code>Icon="{ui:FontIcon Glyph=&#xE700;}"</code>。
    /// </summary>
    [ContentProperty(nameof(Glyph))]
    [MarkupExtensionReturnType(typeof(FontIcon))]
    public class FontIconExtension : MarkupExtension
    {
        public FontIconExtension()
        {
        }

        public FontIconExtension(string glyph)
        {
            Glyph = glyph;
        }

        [ConstructorArgument("glyph")]
        public string Glyph { get; set; }

        public FontFamily FontFamily { get; set; }

        public double FontSize { get; set; } = double.NaN;

        public Brush Foreground { get; set; }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var icon = new FontIcon { Glyph = Glyph ?? string.Empty };

            if (FontFamily != null)
            {
                icon.FontFamily = FontFamily;
            }

            if (!double.IsNaN(FontSize))
            {
                icon.FontSize = FontSize;
            }

            if (Foreground != null)
            {
                icon.Foreground = Foreground;
            }

            return icon;
        }
    }

    /// <summary>XAML 里直接把图像当图标：<code>Icon="{ui:ImageIcon /Assets/logo.png}"</code>。</summary>
    [ContentProperty(nameof(Source))]
    [MarkupExtensionReturnType(typeof(ImageIcon))]
    public class ImageIconExtension : MarkupExtension
    {
        public ImageIconExtension()
        {
        }

        public ImageIconExtension(ImageSource source)
        {
            Source = source;
        }

        [ConstructorArgument("source")]
        public ImageSource Source { get; set; }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return new ImageIcon { Source = Source };
        }
    }
}
