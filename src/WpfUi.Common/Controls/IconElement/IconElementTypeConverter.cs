using System;
using System.ComponentModel;
using System.Globalization;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 字符串到图标元素的归一：按 <see cref="SymbolRegular"/> 成员名解析成
    /// <see cref="SymbolIcon"/>；单个字符按自定义字形处理（<see cref="FontIcon"/>）。
    /// <para>
    /// 控件的 <c>Icon</c> 依赖属性为方便接收枚举 / 图像源，登记类型是 <c>object</c>，
    /// 因此 XAML 特性 <c>Icon="Play20"</c> 交进来的是原始字符串，最终由
    /// <see cref="IconElement.CoerceIcon"/> 调用 <see cref="FromString"/> 完成解析。
    /// </para>
    /// <para>
    /// 要填充字重请改用元素写法（<c>&lt;ui:SymbolIcon Filled="True" /&gt;</c>）或代码赋值
    /// <c>SymbolFilled</c>：两套枚举成员名完全同名，靠字符串区分不了字重。
    /// </para>
    /// </summary>
    public sealed class IconElementTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string text = value as string;
            if (text == null)
            {
                return base.ConvertFrom(context, culture, value);
            }

            IconElement icon = FromString(text);
            if (icon == null && !string.IsNullOrWhiteSpace(text))
            {
                throw new NotSupportedException(
                    "无法把 \"" + text.Trim() + "\" 解析为图标：它既不是 SymbolRegular 的成员名，也不是单个字形字符。");
            }

            return icon;
        }

        /// <summary>
        /// 解析字符串图标来源：空白得到「无图标」，枚举名得到符号图标，
        /// 单个字符得到该字形的图标，其余返回 <c>null</c>。
        /// <para>属性强制回调里抛异常会被 WPF 吞掉并留下更难懂的错误，故这里只返回空。</para>
        /// </summary>
        internal static IconElement FromString(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string trimmed = text.Trim();

            SymbolRegular symbol;
            if (Enum.TryParse(trimmed, ignoreCase: true, out symbol) && symbol != SymbolRegular.Empty)
            {
                return new SymbolIcon(symbol);
            }

            // 认不出枚举名时，只接受「单个字符」当作自定义字形；其余一律视为无图标
            return trimmed.Length == 1 ? new FontIcon { Glyph = trimmed } : null;
        }
    }
}
