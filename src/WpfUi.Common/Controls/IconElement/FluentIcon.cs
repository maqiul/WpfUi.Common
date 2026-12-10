using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 图标呈现器，与 WinformUi 的 <c>FluentIcon</c> 属性面一致：
    /// 支持线性符号 / 填充符号 / 任意字形 / 图像四种来源。
    /// <para>优先级：图像 &gt; 填充符号 &gt; 线性符号 &gt; 字形。着色沿用继承来的 <c>Foreground</c>。</para>
    /// </summary>
    public class FluentIcon : IconElement
    {
        public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(
            nameof(Symbol),
            typeof(SymbolRegular),
            typeof(FluentIcon),
            new PropertyMetadata(SymbolRegular.Empty, OnVisualSourceChanged));

        public static readonly DependencyProperty FilledSymbolProperty = DependencyProperty.Register(
            nameof(FilledSymbol),
            typeof(SymbolFilled),
            typeof(FluentIcon),
            new PropertyMetadata(SymbolFilled.Empty, OnVisualSourceChanged));

        public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
            nameof(Glyph),
            typeof(string),
            typeof(FluentIcon),
            new PropertyMetadata(string.Empty, OnVisualSourceChanged));

        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
            nameof(Source),
            typeof(ImageSource),
            typeof(FluentIcon),
            new PropertyMetadata(null, OnVisualSourceChanged));

        private Grid _root;
        private TextBlock _text;
        private Image _image;

        /// <summary>线性 Fluent 符号。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        [DefaultValue(SymbolRegular.Empty)]
        public SymbolRegular Symbol
        {
            get { return (SymbolRegular)GetValue(SymbolProperty); }
            set { SetValue(SymbolProperty, value); }
        }

        /// <summary>填充 Fluent 符号，优先于 <see cref="Symbol"/>。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        [DefaultValue(SymbolFilled.Empty)]
        public SymbolFilled FilledSymbol
        {
            get { return (SymbolFilled)GetValue(FilledSymbolProperty); }
            set { SetValue(FilledSymbolProperty, value); }
        }

        /// <summary>任意图标字体的字形字符，优先级最低。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        [DefaultValue("")]
        public string Glyph
        {
            get { return (string)GetValue(GlyphProperty); }
            set { SetValue(GlyphProperty, value ?? string.Empty); }
        }

        /// <summary>图像源，优先级最高。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        public ImageSource Source
        {
            get { return (ImageSource)GetValue(SourceProperty); }
            set { SetValue(SourceProperty, value); }
        }

        /// <summary>字形使用的自定义字体族；未指定时按符号类型取内嵌 Fluent 字体。</summary>
        public static readonly DependencyProperty GlyphFontFamilyProperty = DependencyProperty.Register(
            nameof(GlyphFontFamily),
            typeof(FontFamily),
            typeof(FluentIcon),
            new PropertyMetadata(null));

        [Bindable(true)]
        [Category("Appearance")]
        public FontFamily GlyphFontFamily
        {
            get { return (FontFamily)GetValue(GlyphFontFamilyProperty); }
            set { SetValue(GlyphFontFamilyProperty, value); }
        }

        protected override UIElement CreateCore()
        {
            _text = new TextBlock
            {
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Focusable = false,
                Style = null
            };

            _image = new Image
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Focusable = false,
                Style = null
            };

            _root = new Grid();
            _root.Children.Add(_text);
            _root.Children.Add(_image);

            // 字体族用资源引用，切主题（字典重建）后仍能解析
            _text.SetResourceReference(TextBlock.FontSizeProperty, "DefaultIconFontSize");

            ApplyVisual();
            return _root;
        }

        private void ApplyVisual()
        {
            if (_root == null)
            {
                return;
            }

            if (Source != null)
            {
                _image.Source = Source;
                _image.Visibility = Visibility.Visible;
                _text.Visibility = Visibility.Collapsed;
                return;
            }

            _image.Source = null;
            _image.Visibility = Visibility.Collapsed;

            string glyph;
            object fontKey;

            if (FilledSymbol != SymbolFilled.Empty)
            {
                glyph = FilledSymbol.GetString();
                fontKey = "FluentSystemIconsFilled";
            }
            else if (Symbol != SymbolRegular.Empty)
            {
                glyph = Symbol.GetString();
                fontKey = "FluentSystemIconsRegular";
            }
            else if (!string.IsNullOrEmpty(Glyph))
            {
                glyph = Glyph;
                fontKey = null;
            }
            else
            {
                glyph = string.Empty;
                fontKey = null;
            }

            _text.Text = glyph;
            _text.Visibility = string.IsNullOrEmpty(glyph) ? Visibility.Collapsed : Visibility.Visible;

            if (GlyphFontFamily != null)
            {
                _text.FontFamily = GlyphFontFamily;
            }
            else if (fontKey != null)
            {
                _text.SetResourceReference(TextBlock.FontFamilyProperty, fontKey);
            }
            else
            {
                _text.SetResourceReference(TextBlock.FontFamilyProperty, "UiSystemIconFontFamily");
            }
        }

        private static void OnVisualSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentIcon)d).ApplyVisual();
        }
    }
}
