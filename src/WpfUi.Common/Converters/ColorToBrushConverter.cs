using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace WpfUi.Common.Converters
{
    /// <summary>
    /// <see cref="Color"/> 到 <see cref="Brush"/> 的转换器。
    /// 控件属性沿用 WinformUi 的 <c>Color</c> 语义（如 <c>FluentCardColor.AccentColor</c>），
    /// 模板里要当画刷用时经它转换；全透明视作「未设色」，交给样式触发器回落。
    /// </summary>
    [Description("颜色转画刷转换器")]
    public sealed class ColorToBrushConverter : IValueConverter
    {
        /// <summary>共用实例，省去 XAML 里逐处声明。</summary>
        public static readonly ColorToBrushConverter Instance = new ColorToBrushConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is Color))
            {
                return DependencyProperty.UnsetValue;
            }

            Color color = (Color)value;
            if (color.A == 0)
            {
                return Brushes.Transparent;
            }

            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            SolidColorBrush brush = value as SolidColorBrush;
            return brush == null ? DependencyProperty.UnsetValue : brush.Color;
        }
    }
}
