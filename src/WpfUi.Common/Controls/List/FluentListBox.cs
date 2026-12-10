using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 列表框。行高 32，选中项左侧出现 3×16 的强调色指示条，悬停与选中共用同一层浅底。
    /// 条目容器直接用原生 <see cref="ListBoxItem"/>，样式由本控件的 ItemContainerStyle 提供，可以整体替换。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 列表框；条目行高与选中指示条统一由样式控制，支持 ItemsSource 数据绑定。")]
    public class FluentListBox : ListBox
    {
        static FluentListBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentListBox), new FrameworkPropertyMetadata(typeof(FluentListBox)));
        }

        public FluentListBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentListBox),
            new PropertyMetadata(new CornerRadius(4)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>单行条目的高度；条目容器通过祖先绑定读取本值，派生控件可改默认值。</summary>
        [Category("Fluent UI")]
        [Description("单行条目的高度。")]
        public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
            "ItemHeight",
            typeof(double),
            typeof(FluentListBox),
            new PropertyMetadata(32.0));

        public double ItemHeight
        {
            get { return (double)GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
        }
    }
}
