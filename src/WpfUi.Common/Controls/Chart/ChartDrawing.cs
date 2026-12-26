using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 图表绘制的小工具：定色画刷缓存、文本与画笔构造。
    /// <para>
    /// <see cref="FluentPainting.Text" /> 每次都要新建 <see cref="FormattedText" />，一帧里图表要量的文本
    /// 比常规控件多一个量级；色板取色全是纯色，静态缓存一份画刷就够全部实例共用。画笔只在
    /// 库内取色（纯色）时进缓存，宿主自带画刷时现建不缓存——画刷可变，拿它当键不安全。
    /// </para>
    /// </summary>
    internal static class ChartDrawing
    {
        private static readonly Dictionary<Color, SolidColorBrush> Brushes = new Dictionary<Color, SolidColorBrush>();
        private static readonly Dictionary<string, Pen> Pens = new Dictionary<string, Pen>();

        /// <summary>取（并缓存）一个冻结的纯色画刷。</summary>
        public static SolidColorBrush Brush(Color color)
        {
            SolidColorBrush brush;
            if (Brushes.TryGetValue(color, out brush))
            {
                return brush;
            }

            brush = new SolidColorBrush(color);
            brush.Freeze();
            Brushes[color] = brush;
            return brush;
        }

        /// <summary>取一个带透明度的纯色画刷（区域填充、悬停高亮用）。</summary>
        public static SolidColorBrush Brush(Color color, byte alpha)
        {
            return Brush(Color.FromArgb(alpha, color.R, color.G, color.B));
        }

        /// <summary>画笔：纯色 + 线宽 + 线型，结果冻结并缓存。</summary>
        public static Pen Pen(Color color, double thickness, FluentChartDash dash)
        {
            string key = color.R + "," + color.G + "," + color.B + "," + thickness.ToString("0.##") + "," + dash;
            Pen pen;
            if (Pens.TryGetValue(key, out pen))
            {
                return pen;
            }

            pen = new Pen(Brush(color), Math.Max(0.5, thickness));
            double[] pattern = DashPattern(dash, thickness);
            if (pattern != null)
            {
                pen.DashStyle = new DashStyle(pattern, 0);
            }

            pen.Freeze();
            Pens[key] = pen;
            return pen;
        }

        /// <summary>画笔：宿主自带的任意画刷，现建不缓存（可冻结时冻结）。</summary>
        public static Pen Pen(Brush brush, double thickness, FluentChartDash dash)
        {
            SolidColorBrush solid = brush as SolidColorBrush;
            if (solid != null)
            {
                return Pen(solid.Color, thickness, dash);
            }

            var pen = new Pen(brush, Math.Max(0.5, thickness));
            double[] pattern = DashPattern(dash, thickness);
            if (pattern != null)
            {
                pen.DashStyle = new DashStyle(pattern, 0);
            }

            if (brush.CanFreeze)
            {
                pen.Freeze();
            }

            return pen;
        }

        /// <summary>线型对应的虚线段（乘线宽，保证细线也看得清断口）。</summary>
        public static double[] DashPattern(FluentChartDash dash, double thickness)
        {
            double unit = Math.Max(1, thickness);
            switch (dash)
            {
                case FluentChartDash.Dash:
                    return new double[] { 4 * unit, 3 * unit };
                case FluentChartDash.Dot:
                    return new double[] { 1 * unit, 3 * unit };
                case FluentChartDash.DashDot:
                    return new double[] { 6 * unit, 3 * unit, 1 * unit, 3 * unit };
                default:
                    return null;
            }
        }

        /// <summary>正体文本（图表内所有文字统一走正文族，数字不切等宽）。</summary>
        public static FormattedText Text(Visual reference, string text, double size, FontWeight weight, Color color, double maxWidth)
        {
            return FluentPainting.Text(text ?? string.Empty, Brush(color), FluentTypography.Text, size, weight,
                Math.Max(10, maxWidth), TextAlignment.Left, reference);
        }

        /// <summary>正体文本（画刷版，供渐变等非纯色场合）。</summary>
        public static FormattedText Text(Visual reference, string text, double size, FontWeight weight, Brush brush, double maxWidth)
        {
            return FluentPainting.Text(text ?? string.Empty, brush, FluentTypography.Text, size, weight,
                Math.Max(10, maxWidth), TextAlignment.Left, reference);
        }

        /// <summary>对齐方式可指的文本（轴标签居中 / 右对齐用）。</summary>
        public static FormattedText Text(Visual reference, string text, double size, FontWeight weight, Color color, double maxWidth, TextAlignment alignment)
        {
            return FluentPainting.Text(text ?? string.Empty, Brush(color), FluentTypography.Text, size, weight,
                Math.Max(10, maxWidth), alignment, reference);
        }
    }
}
