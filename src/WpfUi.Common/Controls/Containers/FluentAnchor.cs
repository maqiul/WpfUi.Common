using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 锚定容器：把唯一子元素按「可用面积的相对坐标」摆放，<c>(0,0)</c> 是左上、<c>(1,1)</c> 是右下。
    /// 对应 WinformUi 的 <c>FluentAnchor</c>（定义在 <c>FluentMisc.cs</c>，那边是只认第一个子控件的 <c>Panel</c>）。
    /// <para>
    /// WPF 化的属性映射：蓝本虽然继承 <c>Panel</c>，但 <c>OnLayout</c> 里只取 <c>Controls[0]</c>，
    /// 语义上就是「单子元素宿主」，故改用 <see cref="Decorator"/>（XAML 里直接写一个子元素即可）；
    /// 蓝本的 <c>PointF RelativePosition</c> 换成 WPF 的 <see cref="Point"/>，
    /// 蓝本用 <c>child.Width / Height</c> 算偏移，这里改用布局后的 <c>DesiredSize</c>，
    /// 于是子元素可以完全交给自动尺寸；越出左上角的部分同蓝本一样夹回 <c>0</c>。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 锚定容器，把子元素按 0..1 的相对坐标摆在可用面积内。")]
    public class FluentAnchor : Decorator
    {
        /// <summary>创建锚定容器，默认把子元素摆在中部（与蓝本同款 0.5, 0.5）。</summary>
        public FluentAnchor()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>
        /// 子元素在可用面积中的相对坐标，两个分量各取 0..1：
        /// <c>(0.5, 0.5)</c> 居中（蓝本默认值），<c>(1, 1)</c> 贴右下角。越界值按 0..1 夹取。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(Point), "0.5, 0.5")]
        [Description("子元素的相对位置，0 到 1 分别对应左上与右下。")]
        public static readonly DependencyProperty RelativePositionProperty = DependencyProperty.Register(
            "RelativePosition",
            typeof(Point),
            typeof(FluentAnchor),
            new FrameworkPropertyMetadata(new Point(0.5, 0.5), FrameworkPropertyMetadataOptions.AffectsMeasure, OnRelativePositionChanged, CoerceRelativePosition));

        /// <summary>相对坐标，见 <see cref="RelativePositionProperty"/>。</summary>
        public Point RelativePosition
        {
            get { return (Point)GetValue(RelativePositionProperty); }
            set { SetValue(RelativePositionProperty, value); }
        }

        /// <summary>
        /// 子元素按不受限尺寸测量（锚定不该压缩子元素内容），本控件自身则铺满宿主给的有限面积，
        /// 未受限时退化为子元素的自然尺寸。
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElement child = Child;
            if (child == null)
            {
                return new Size(Fill(availableSize.Width), Fill(availableSize.Height));
            }

            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Size desired = child.DesiredSize;
            return new Size(
                FillOr(availableSize.Width, desired.Width),
                FillOr(availableSize.Height, desired.Height));
        }

        /// <summary>按 <see cref="RelativePosition"/> 把子元素摆进可用面积，超出左上角的部分夹回 0。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElement child = Child;
            if (child == null)
            {
                return finalSize;
            }

            Point position = RelativePosition;
            double width = double.IsNaN(child.DesiredSize.Width) ? 0 : Math.Max(0, child.DesiredSize.Width);
            double height = double.IsNaN(child.DesiredSize.Height) ? 0 : Math.Max(0, child.DesiredSize.Height);
            double x = (finalSize.Width - width) * position.X;
            double y = (finalSize.Height - height) * position.Y;
            child.Arrange(new Rect(Math.Max(0, x), Math.Max(0, y), width, height));
            return finalSize;
        }

        private static void OnRelativePositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentAnchor anchor = (FluentAnchor)d;
            anchor.InvalidateMeasure();
            anchor.InvalidateArrange();
        }

        private static object CoerceRelativePosition(DependencyObject d, object baseValue)
        {
            Point value = (Point)baseValue;
            return new Point(ClampUnit(value.X), ClampUnit(value.Y));
        }

        private static double ClampUnit(double value)
        {
            if (double.IsNaN(value) || value < 0)
            {
                return 0;
            }

            return value > 1 ? 1 : value;
        }

        /// <summary>面积未受限时按 0 申请（容器本身没有自然尺寸）。</summary>
        private static double Fill(double available)
        {
            return double.IsNaN(available) || double.IsPositiveInfinity(available) ? 0 : Math.Max(0, available);
        }

        /// <summary>面积未受限时退回子元素的自然尺寸，受限时铺满。</summary>
        private static double FillOr(double available, double natural)
        {
            if (double.IsNaN(available) || double.IsPositiveInfinity(available))
            {
                return double.IsNaN(natural) || double.IsPositiveInfinity(natural) ? 0 : Math.Max(0, natural);
            }

            return Math.Max(0, available);
        }
    }
}
