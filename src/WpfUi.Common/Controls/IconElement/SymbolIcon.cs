using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent System Icons 符号图标：给定 <see cref="SymbolRegular"/> / <see cref="SymbolFilled"/>
    /// 枚举成员，自动取字形并切换到对应字重（内嵌字体，无需安装）。
    /// </summary>
    public class SymbolIcon : FontIcon
    {
        public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(
            nameof(Symbol),
            typeof(SymbolRegular),
            typeof(SymbolIcon),
            new PropertyMetadata(SymbolRegular.Empty, OnSymbolChanged));

        public static readonly DependencyProperty FilledProperty = DependencyProperty.Register(
            nameof(Filled),
            typeof(bool),
            typeof(SymbolIcon),
            new PropertyMetadata(false, OnFilledChanged));

        private SymbolFilled _filledSymbol = SymbolFilled.Empty;

        public SymbolIcon()
        {
            UseEmbeddedFont(false);
        }

        public SymbolIcon(SymbolRegular symbol, double fontSize = 16.0, bool filled = false)
        {
            FontSize = fontSize;
            Filled = filled;
            Symbol = symbol;
            if (!filled)
            {
                UseEmbeddedFont(false);
            }
        }

        public SymbolIcon(SymbolFilled filledSymbol, double fontSize = 16.0)
        {
            FontSize = fontSize;
            FilledSymbol = filledSymbol;
        }

        /// <summary>线性（Regular）符号。与 <see cref="FilledSymbol"/> 互斥，后设置的生效。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        [DefaultValue(SymbolRegular.Empty)]
        public SymbolRegular Symbol
        {
            get { return (SymbolRegular)GetValue(SymbolProperty); }
            set { SetValue(SymbolProperty, value); }
        }

        /// <summary>是否使用填充（Filled）字重的同族图标。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        [DefaultValue(false)]
        public bool Filled
        {
            get { return (bool)GetValue(FilledProperty); }
            set { SetValue(FilledProperty, value); }
        }

        /// <summary>
        /// 填充符号。赋值即等价于把同名线性符号切换到填充字重；
        /// <see cref="SymbolFilled.Empty"/> 表示不指定。
        /// </summary>
        [Bindable(true)]
        [Category("Appearance")]
        [DefaultValue(SymbolFilled.Empty)]
        public SymbolFilled FilledSymbol
        {
            get { return _filledSymbol; }
            set
            {
                if (_filledSymbol == value)
                {
                    return;
                }

                _filledSymbol = value;
                if (value != SymbolFilled.Empty)
                {
                    _suppressSymbolSync = true;
                    Filled = true;
                    Symbol = SymbolMapping.ToRegular(value);
                    _suppressSymbolSync = false;
                    ApplyGlyph(value.GetString(), true);
                }
            }
        }

        private bool _suppressSymbolSync;

        /// <summary>让 <see cref="SymbolRegular"/> 能直接赋给图标属性（含 <c>Icon = SymbolRegular.Home24</c>）。</summary>
        public static implicit operator SymbolIcon(SymbolRegular symbol)
        {
            return new SymbolIcon(symbol);
        }

        /// <summary>让 <see cref="SymbolFilled"/> 能直接赋给图标属性。</summary>
        public static implicit operator SymbolIcon(SymbolFilled symbol)
        {
            return new SymbolIcon(symbol);
        }

        protected override UIElement CreateCore()
        {
            UIElement core = base.CreateCore();
            ApplyGlyph(Symbol.GetString(), Filled);
            return core;
        }

        private static void OnSymbolChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            SymbolIcon icon = (SymbolIcon)d;
            if (icon._suppressSymbolSync)
            {
                return;
            }

            SymbolRegular symbol = (SymbolRegular)e.NewValue;
            if (symbol == SymbolRegular.Empty)
            {
                icon._filledSymbol = SymbolFilled.Empty;
                icon.ApplyGlyph(string.Empty, icon.Filled);
                return;
            }

            if (icon.Filled)
            {
                icon._filledSymbol = SymbolMapping.ToFilled(symbol);
                icon.ApplyGlyph(icon._filledSymbol.GetString(), true);
            }
            else
            {
                icon._filledSymbol = SymbolFilled.Empty;
                icon.ApplyGlyph(symbol.GetString(), false);
            }
        }

        private static void OnFilledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            SymbolIcon icon = (SymbolIcon)d;
            if (icon._suppressSymbolSync)
            {
                return;
            }

            bool filled = (bool)e.NewValue;
            if (filled)
            {
                icon._filledSymbol = SymbolMapping.ToFilled(icon.Symbol);
                icon.ApplyGlyph(icon._filledSymbol.GetString(), true);
            }
            else
            {
                SymbolRegular regular = icon.Symbol;
                icon._filledSymbol = SymbolFilled.Empty;
                icon.ApplyGlyph(regular.GetString(), false);
            }
        }

        /// <summary>写入字形，并把字体族指向对应的内嵌字体（用资源引用，切主题时自动重解析）。</summary>
        private void ApplyGlyph(string glyph, bool filled)
        {
            SetCurrentValue(GlyphProperty, glyph ?? string.Empty);
            UseEmbeddedFont(filled);
        }

        private void UseEmbeddedFont(bool filled)
        {
            SetResourceReference(FontFamilyProperty, filled ? "FluentSystemIconsFilled" : "FluentSystemIconsRegular");
        }
    }

    /// <summary>
    /// 两种字重的符号枚举之间的名称映射。Fluent System Icons 的 Regular 与 Filled
    /// 码位不同，因此按成员名互查，不能用数值强转。
    /// </summary>
    internal static class SymbolMapping
    {
        private static System.Collections.Generic.Dictionary<string, SymbolFilled> _regularToFilled;
        private static System.Collections.Generic.Dictionary<string, SymbolRegular> _filledToRegular;

        internal static SymbolFilled ToFilled(SymbolRegular regular)
        {
            EnsureMaps();

            SymbolFilled filled;
            return _regularToFilled.TryGetValue(regular.ToString(), out filled) ? filled : SymbolFilled.Empty;
        }

        internal static SymbolRegular ToRegular(SymbolFilled filled)
        {
            EnsureMaps();

            SymbolRegular regular;
            return _filledToRegular.TryGetValue(filled.ToString(), out regular) ? regular : SymbolRegular.Empty;
        }

        private static void EnsureMaps()
        {
            if (_regularToFilled != null)
            {
                return;
            }

            var toFilled = new System.Collections.Generic.Dictionary<string, SymbolFilled>(StringComparer.Ordinal);
            foreach (SymbolFilled value in Enum.GetValues(typeof(SymbolFilled)))
            {
                toFilled[value.ToString()] = value;
            }

            var toRegular = new System.Collections.Generic.Dictionary<string, SymbolRegular>(StringComparer.Ordinal);
            foreach (SymbolRegular value in Enum.GetValues(typeof(SymbolRegular)))
            {
                toRegular[value.ToString()] = value;
            }

            _regularToFilled = toFilled;
            _filledToRegular = toRegular;
        }
    }
}
