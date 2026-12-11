using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 滚动查看器。默认把细滚动条浮在内容之上（不占布局宽度），
    /// 关掉 <see cref="IsOverlayScrollBars"/> 后回到传统布局：滚动条占一格、内容随之收窄。
    /// 滚动、键盘与滚轮行为全部沿用原生 <see cref="ScrollViewer"/>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 滚动查看器；浮层细滚动条，静止后自动淡出。")]
    public class FluentScrollViewer : ScrollViewer
    {
        static FluentScrollViewer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentScrollViewer), new FrameworkPropertyMetadata(typeof(FluentScrollViewer)));
        }

        public FluentScrollViewer()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>滚动条是否浮在内容之上。</summary>
        [Category("Fluent UI")]
        [Description("滚动条是否浮在内容之上。")]
        public static readonly DependencyProperty IsOverlayScrollBarsProperty = DependencyProperty.Register(
            "IsOverlayScrollBars",
            typeof(bool),
            typeof(FluentScrollViewer),
            new PropertyMetadata(true));

        public bool IsOverlayScrollBars
        {
            get { return (bool)GetValue(IsOverlayScrollBarsProperty); }
            set { SetValue(IsOverlayScrollBarsProperty, value); }
        }

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentScrollViewer),
            new PropertyMetadata(new CornerRadius(0)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>
        /// 纵向滚动位置，对应蓝本的 <c>ScrollOffset</c>（蓝本是 <c>int</c>，WPF 的偏移量是 <c>double</c>）。
        /// 底层即 <see cref="ScrollViewer.VerticalOffset"/> / <see cref="ScrollViewer.ScrollToVerticalOffset"/>，
        /// 赋值会自动夹到 <c>[0, ScrollableHeight]</c>，与蓝本的钳位一致。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double ScrollOffset
        {
            get { return VerticalOffset; }
            set { ScrollToVerticalOffset(value); }
        }
    }
}
