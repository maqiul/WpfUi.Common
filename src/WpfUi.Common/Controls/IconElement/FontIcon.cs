using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 用字形（glyph）渲染的图标。内部只有一个居中的 <see cref="TextBlock"/>，
    /// 字体、字号、颜色都走 WPF 的属性继承，因此宿主控件设置
    /// <c>Foreground</c> / <c>FontSize</c> 会自动作用到图标上。
    /// </summary>
    public class FontIcon : IconElement
    {
        public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
            nameof(Glyph),
            typeof(string),
            typeof(FontIcon),
            new PropertyMetadata(string.Empty, OnGlyphChanged));

        public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(
            typeof(FontIcon),
            new FrameworkPropertyMetadata(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FrameworkPropertyMetadataOptions.Inherits));

        public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(
            typeof(FontIcon),
            new FrameworkPropertyMetadata(16.0, FrameworkPropertyMetadataOptions.Inherits));

        public static readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(
            typeof(FontIcon),
            new FrameworkPropertyMetadata(FontStyles.Normal, FrameworkPropertyMetadataOptions.Inherits));

        public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(
            typeof(FontIcon),
            new FrameworkPropertyMetadata(FontWeights.Normal, FrameworkPropertyMetadataOptions.Inherits));

        private TextBlock _text;

        public FontIcon()
        {
            SetResourceReference(FontSizeProperty, "DefaultIconFontSize");
        }

        public FontIcon(string glyph)
        {
            SetResourceReference(FontSizeProperty, "DefaultIconFontSize");
            Glyph = glyph ?? string.Empty;
        }

        /// <summary>要渲染的字形字符（来自任意图标字体）。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        [DefaultValue("")]
        public string Glyph
        {
            get { return (string)GetValue(GlyphProperty); }
            set { SetValue(GlyphProperty, value); }
        }

        [Bindable(true)]
        [Category("Appearance")]
        public FontFamily FontFamily
        {
            get { return (FontFamily)GetValue(FontFamilyProperty); }
            set { SetValue(FontFamilyProperty, value); }
        }

        [Bindable(true)]
        [Category("Appearance")]
        [TypeConverter(typeof(FontSizeConverter))]
        public double FontSize
        {
            get { return (double)GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        [Bindable(true)]
        [Category("Appearance")]
        public FontStyle FontStyle
        {
            get { return (FontStyle)GetValue(FontStyleProperty); }
            set { SetValue(FontStyleProperty, value); }
        }

        [Bindable(true)]
        [Category("Appearance")]
        public FontWeight FontWeight
        {
            get { return (FontWeight)GetValue(FontWeightProperty); }
            set { SetValue(FontWeightProperty, value); }
        }

        protected override UIElement CreateCore()
        {
            _text = new TextBlock
            {
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                Focusable = false,
                Style = null
            };

            if (!string.IsNullOrEmpty(Glyph))
            {
                _text.Text = Glyph;
            }

            return _text;
        }

        private static void OnGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FontIcon icon = (FontIcon)d;
            if (icon._text != null)
            {
                icon._text.Text = (string)e.NewValue ?? string.Empty;
            }
        }
    }
}
