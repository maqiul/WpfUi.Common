using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 符号枚举与字形 / 画刷之间的转换辅助。Regular 与 Filled 的码位不同，
    /// 同族互转按成员名查表（见 <see cref="SymbolMapping" />），不能数值强转。
    /// </summary>
    public static class SymbolExtensions
    {
        /// <summary>取字形字符（码位 &gt; 0 时）。</summary>
        public static char GetGlyph(this SymbolRegular symbol)
        {
            int codepoint = (int)symbol;
            return codepoint <= 0 ? char.MinValue : (char)codepoint;
        }

        /// <summary>取可直接赋给 <c>Text</c> 的字形字符串。</summary>
        public static string GetString(this SymbolRegular symbol)
        {
            int codepoint = (int)symbol;
            return codepoint <= 0 ? string.Empty : char.ConvertFromUtf32(codepoint);
        }

        public static char GetGlyph(this SymbolFilled symbol)
        {
            int codepoint = (int)symbol;
            return codepoint <= 0 ? char.MinValue : (char)codepoint;
        }

        public static string GetString(this SymbolFilled symbol)
        {
            int codepoint = (int)symbol;
            return codepoint <= 0 ? string.Empty : char.ConvertFromUtf32(codepoint);
        }

        /// <summary>切换到同名的填充符号；无同名成员时返回 <see cref="SymbolFilled.Empty" />。</summary>
        public static SymbolFilled Swap(this SymbolRegular symbol)
        {
            return SymbolMapping.ToFilled(symbol);
        }

        /// <summary>切换到同名的线性符号；无同名成员时返回 <see cref="SymbolRegular.Empty" />。</summary>
        public static SymbolRegular Swap(this SymbolFilled symbol)
        {
            return SymbolMapping.ToRegular(symbol);
        }

        /// <summary>
        /// 按名称模糊查找线性符号（大小写与下划线不敏感），找不到返回
        /// <see cref="SymbolRegular.Empty" />。供字符串形式的图标名（如 XAML 里的 <c>Icon="Home24"</c>）使用。
        /// </summary>
        public static bool TryParse(string name, out SymbolRegular symbol)
        {
            symbol = SymbolRegular.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            Dictionary<string, SymbolRegular> index = NameIndex.Regular;
            return index.TryGetValue(Normalize(name), out symbol);
        }

        internal static string Normalize(string value)
        {
            var builder = new System.Text.StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(char.ToUpperInvariant(c));
                }
            }

            return builder.ToString();
        }

        private static class NameIndex
        {
            private static Dictionary<string, SymbolRegular> _regular;

            public static Dictionary<string, SymbolRegular> Regular
            {
                get
                {
                    if (_regular == null)
                    {
                        var index = new Dictionary<string, SymbolRegular>(StringComparer.Ordinal);
                        foreach (SymbolRegular value in Enum.GetValues(typeof(SymbolRegular)))
                        {
                            index[Normalize(value.ToString())] = value;
                        }

                        _regular = index;
                    }

                    return _regular;
                }
            }
        }
    }
}
