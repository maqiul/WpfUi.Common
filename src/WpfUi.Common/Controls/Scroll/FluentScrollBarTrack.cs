using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 滚动条轨道。只做一件事：把「滑块最短」顶出去的多余部分收回轨道内。
    /// 原生 <see cref="Track"/> 先按逻辑滑块长度算偏移（轨道长 − 逻辑长度）·比例，再把滑块摆上去；
    /// 而 <c>MinWidth</c> / <c>MinHeight</c> 是在控件夹最终尺寸时才生效的，于是摆位用的是「没被最短夹过」的短长度、
    /// 画出来却是被夹长的实际长度，内容一长，滑块就从轨道末端顶出去、压在翻页箭头按钮上，甚至画出滚动条自身边界。
    /// 这里在基线排完之后按实际长度把起点沿数轴夹回轨道内，
    /// 位置语义与蓝本一致（蓝本是先 <c>Math.Max</c> 夹长度、再算 <c>travel</c>）。
    /// <para>仅因 <see cref="FluentScrollBar"/> 与原生 <see cref="ScrollBar"/> 的模板需要而公开：宿主自铺模板时可直接换用该类型。</para>
    /// </summary>
    [ToolboxItem(false)]
    [Browsable(false)]
    public sealed class FluentScrollBarTrack : Track
    {
        /// <summary>按基线规则排好后，把滑块的起点沿数轴夹回「轨道长 − 滑块实际长」的范围内。</summary>
        /// <param name="arrangeBounds">轨道可用的尺寸。</param>
        /// <returns>基线算出的轨道尺寸。</returns>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Size size = base.ArrangeOverride(arrangeBounds);

            Thumb thumb = Thumb;
            if (thumb == null)
            {
                return size;
            }

            bool horizontal = Orientation == Orientation.Horizontal;
            double span = horizontal ? size.Width : size.Height;
            double length = horizontal ? thumb.RenderSize.Width : thumb.RenderSize.Height;
            if (span <= 0 || length <= 0)
            {
                return size;
            }

            Point origin = thumb.TranslatePoint(new Point(0, 0), this);
            double axis = horizontal ? origin.X : origin.Y;
            double cross = horizontal ? origin.Y : origin.X;

            // 滑块比轨道还长时收不进去，退回到贴起点，至少不往另一端溢出
            double lastStart = Math.Max(0.0, span - length);
            if (axis <= lastStart + 0.01 && axis >= -0.01)
            {
                return size;
            }

            double clamped = Math.Max(0.0, Math.Min(axis, lastStart));
            if (horizontal)
            {
                thumb.Arrange(new Rect(clamped, cross, length, thumb.RenderSize.Height));
            }
            else
            {
                thumb.Arrange(new Rect(cross, clamped, thumb.RenderSize.Width, length));
            }

            return size;
        }
    }
}
