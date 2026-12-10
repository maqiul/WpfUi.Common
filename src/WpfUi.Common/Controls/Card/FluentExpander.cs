using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 折叠面板：48 DIP 表头 + 可展开内容，箭头随状态旋转。
    /// 对应 WinformUi 的 <c>FluentExpander</c>；那边往 <c>ContentPanel</c> 里加子控件，
    /// WPF 直接给 <see cref="ContentControl.Content"/> 赋值即可。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 折叠面板，支持 HeaderIcon 与展开动画。")]
    public class FluentExpander : Expander
    {
        /// <summary>表头高度，与 WinformUi 的固定 48 对齐。</summary>
        public const double HeaderHeight = 48;

        static FluentExpander()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentExpander), new FrameworkPropertyMetadata(typeof(FluentExpander)));
            IsExpandedProperty.OverrideMetadata(typeof(FluentExpander), new FrameworkPropertyMetadata(false, OnIsExpandedChanged));
        }

        public FluentExpander()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>表头左侧图标，可直接赋值 <c>SymbolRegular</c> 枚举；保持空枚举则不显示。</summary>
        [Category("Fluent UI")]
        [Description("表头图标，可直接赋值 SymbolRegular 枚举。")]
        public static readonly DependencyProperty HeaderIconProperty = DependencyProperty.Register(
            "HeaderIcon",
            typeof(object),
            typeof(FluentExpander),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement HeaderIcon
        {
            get { return GetValue(HeaderIconProperty) as IconElement; }
            set { SetValue(HeaderIconProperty, value); }
        }

        /// <summary>圆角半径。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentExpander),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.CardCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>展开状态改变，语义等同 WinformUi 的 <c>ExpandedChanged</c>。</summary>
        public event EventHandler ExpandedChanged;

        private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentExpander expander = (FluentExpander)d;
            EventHandler handler = expander.ExpandedChanged;
            if (handler != null)
            {
                handler(expander, EventArgs.Empty);
            }
        }
    }

    /// <summary>卡片样式的折叠面板，对应 WinformUi 的 <c>FluentCardExpander</c>。</summary>
    [ToolboxItem(true)]
    [Description("以卡片表面呈现的 Fluent 折叠面板。")]
    public class FluentCardExpander : FluentExpander
    {
        static FluentCardExpander()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCardExpander), new FrameworkPropertyMetadata(typeof(FluentCardExpander)));
        }
    }
}
