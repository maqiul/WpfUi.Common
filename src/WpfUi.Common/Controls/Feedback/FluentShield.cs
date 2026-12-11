using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 盾牌徽标：两段式状态横幅按钮，左段 <see cref="Subject"/> 说明「报的是什么」，
    /// 右段 <see cref="Status"/> 给出「结论」，右段配色由 <see cref="Appearance"/> 决定。
    /// 对应 WinformUi 的 <c>FluentShield</c>。
    /// <para>WPF 化取舍：那边是自绘标签（TabStop=false、不可交互），这里派生自
    /// <see cref="ButtonBase"/>，点击语义直接走原生 <c>Click</c> 路由事件；
    /// 尺寸自适应由模板的自然测量承担，不再需要 <c>SizeToContent</c> /
    /// <c>GetPreferredSize</c>；<c>Text</c> 保留为 <see cref="Status"/> 的同名别名（ButtonBase 的 Content
    /// 在模板里不渲染，结论段一律写 <see cref="Status"/>）。</para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Status")]
    [Description("Fluent 盾牌徽标：左段主体、右段结论，Appearance 决定右段配色，可点击。")]
    public class FluentShield : ButtonBase, IAppearanceControl, IIconControl
    {
        static FluentShield()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentShield), new FrameworkPropertyMetadata(typeof(FluentShield)));
        }

        /// <summary>创建盾牌徽标。</summary>
        public FluentShield()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>左段文字：被报告的对象。默认与 WinformUi 一致取 "build"。</summary>
        [Category("Fluent UI")]
        [Description("左段文字（被报告的对象）。")]
        public static readonly DependencyProperty SubjectProperty = DependencyProperty.Register(
            "Subject",
            typeof(string),
            typeof(FluentShield),
            new FrameworkPropertyMetadata("build", FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>左段文字：被报告的对象，见 <see cref="SubjectProperty"/>。</summary>
        public string Subject
        {
            get { return (string)GetValue(SubjectProperty); }
            set { SetValue(SubjectProperty, value); }
        }

        /// <summary>右段文字：结论。默认与 WinformUi 一致取 "passing"，也是 <c>[DefaultProperty]</c>。</summary>
        [Category("Fluent UI")]
        [Description("右段文字（结论）。")]
        public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
            "Status",
            typeof(string),
            typeof(FluentShield),
            new FrameworkPropertyMetadata("passing", FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>右段文字：结论，见 <see cref="StatusProperty"/>。</summary>
        public string Status
        {
            get { return (string)GetValue(StatusProperty); }
            set { SetValue(StatusProperty, value); }
        }

        /// <summary>
        /// <see cref="Status"/> 的蓝本别名：蓝本继承自控件基类的 <c>Text</c>，
        /// 并明确写成「Alias of Status」，所以 <c>shield.Text = "passing"</c> 与本库的 <c>Status</c> 同一份文字。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Text
        {
            get { return Status; }
            set { Status = value; }
        }

        /// <summary>
        /// 画在最左（主体段内）的图标，可直接赋值 <c>SymbolRegular</c> 枚举、字形字符串或图像源；
        /// 留空则不显示。蓝本默认带盾牌字形，这里默认留空，避免给所有宿主页面强加图标。
        /// </summary>
        [Category("Fluent UI")]
        [Description("徽标图标，可直接赋值 SymbolRegular 枚举；留空不显示。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentShield),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        /// <summary>最左图标，见 <see cref="IconProperty"/>。</summary>
        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>右段配色语义：Danger 取严重色、Caution 取注意色、Success 取成功色、
        /// Primary / Secondary 取强调色、Info 取信息色，其余走中性强填充（与蓝本的映射一致）。</summary>
        [Category("Fluent UI")]
        [Description("右段（结论）的配色外观。")]
        [DefaultValue(ControlAppearance.Success)]
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
            "Appearance",
            typeof(ControlAppearance),
            typeof(FluentShield),
            new PropertyMetadata(ControlAppearance.Success));

        /// <summary>右段配色外观，见 <see cref="AppearanceProperty"/>。</summary>
        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        /// <summary>整枚胶囊的圆角半径（两段各取一半圆角，由模板里的转换器拆分）。</summary>
        [Category("Fluent UI")]
        [Description("徽标圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(double),
            typeof(FluentShield),
            new FrameworkPropertyMetadata(FluentMetrics.ControlCornerRadius, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>圆角半径，见 <see cref="CornerRadiusProperty"/>。</summary>
        public double CornerRadius
        {
            get { return (double)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }
    }

    /// <summary>
    /// 把 <see cref="FluentShield.CornerRadius"/>（double）换算成分段圆角：
    /// 参数 "Left" 只圆左侧两角、"Right" 只圆右侧两角，缺省四角全圆。
    /// <para>公开仅因 XAML 模板需要实例化它，属于框架内部支撑件，不要在业务代码里直接使用。</para>
    /// </summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class FluentShieldSegmentCornerRadiusConverter : IValueConverter
    {
        /// <summary>执行换算：输入非 double 或 UnsetValue 时返回零圆角。</summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double radius = value is double ? (double)value : 0d;
            string side = parameter as string;
            if (side == "Left")
            {
                return new CornerRadius(radius, radius, 0, 0);
            }

            if (side == "Right")
            {
                return new CornerRadius(0, 0, radius, radius);
            }

            return new CornerRadius(radius);
        }

        /// <summary>单向换算，不支持反向。</summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
