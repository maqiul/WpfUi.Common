using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 所有图标元素的基类：内部承载一个可视子元素（字形或图像），
    /// 并让 <see cref="Foreground"/> 沿属性继承从宿主控件流下来。
    /// <para>派生类实现 <see cref="CreateCore"/> 创建子元素，并在自身属性变化时更新它。</para>
    /// </summary>
    [TypeConverter(typeof(IconElementTypeConverter))]
    public abstract class IconElement : Decorator
    {
        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(IconElement),
            new FrameworkPropertyMetadata(
                Brushes.Black,
                FrameworkPropertyMetadataOptions.Inherits,
                OnForegroundChanged));

        static IconElement()
        {
            // 图标本身不参与焦点与 Tab 顺序，交给宿主控件处理
            FocusableProperty.OverrideMetadata(typeof(IconElement), new FrameworkPropertyMetadata(false));
            KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(IconElement), new FrameworkPropertyMetadata(false));
        }

        protected IconElement()
        {
            IsHitTestVisible = false;
            Child = CreateCore();
        }

        /// <summary>图标着色。默认继承宿主控件的文字颜色。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
        public Brush Foreground
        {
            get { return (Brush)GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        /// <summary>内部渲染用的元素（<see cref="Decorator.Child"/> 的强类型视图）。</summary>
        protected UIElement Core => Child;

        /// <summary>
        /// 把任意图标来源（符号枚举 / 字形字符串 / 图像源 / 现成图标元素）归一为图标元素，
        /// 供各控件的 <c>Icon</c> 依赖属性做属性强制（coercion）使用。
        /// </summary>
        public static object CoerceIcon(DependencyObject d, object baseValue)
        {
            if (baseValue == null)
            {
                return null;
            }

            if (baseValue is IconElement)
            {
                return baseValue;
            }

            if (baseValue is SymbolRegular regular)
            {
                return regular == SymbolRegular.Empty ? null : new SymbolIcon(regular);
            }

            if (baseValue is SymbolFilled filled)
            {
                return filled == SymbolFilled.Empty ? null : new SymbolIcon(filled);
            }

            if (baseValue is string text)
            {
                // 字符串既可能是符号枚举名（XAML 里写 Icon="Play20"），也可能是直接的字形字符
                return IconElementTypeConverter.FromString(text);
            }

            if (baseValue is ImageSource image)
            {
                return new ImageIcon { Source = image };
            }

            return null;
        }

        /// <summary>
        /// 让 <c>button.Icon = SymbolRegular.Home24</c> 这样的写法直接编译通过：
        /// 转换声明在基类上，任何以 <see cref="IconElement"/> 为目标的赋值都能命中。
        /// </summary>
        public static implicit operator IconElement(SymbolRegular symbol)
        {
            return symbol == SymbolRegular.Empty ? null : new SymbolIcon(symbol);
        }

        public static implicit operator IconElement(SymbolFilled symbol)
        {
            return symbol == SymbolFilled.Empty ? null : new SymbolIcon(symbol);
        }

        /// <summary>由派生类创建实际渲染的子元素。</summary>
        protected abstract UIElement CreateCore();

        private static void OnForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // Foreground 带 Inherits，变化会由 WPF 自动传播到内部 TextBlock；
            // 这里显式失效测量，避免某些画刷引用（如 DynamicResource）切换后尺寸不更新。
            UIElement element = d as UIElement;
            if (element != null)
            {
                element.InvalidateMeasure();
            }
        }
    }
}
