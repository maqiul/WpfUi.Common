using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 徽标：胶囊底 + 一小段文字，用于计数或状态标记。对应 WinformUi 的 <c>FluentBadge</c>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 徽标，默认显示 1 个字符的强调色胶囊。")]
    public class FluentBadge : ContentControl, IAppearanceControl
    {
        static FluentBadge()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentBadge), new FrameworkPropertyMetadata(typeof(FluentBadge)));
        }

        public FluentBadge()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SetCurrentValue(ContentProperty, "1");
        }

        /// <summary>配色外观，取值与按钮一致（Primary / Info / Success / Caution / Danger …）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(ControlAppearance.Primary)]
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
            "Appearance",
            typeof(ControlAppearance),
            typeof(FluentBadge),
            new PropertyMetadata(ControlAppearance.Primary, OnAppearanceChanged));

        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 胶囊底 / 文字都来自外观令牌，改了值要重新登记资源引用
            AppearanceBehavior.Refresh((FluentBadge)d);
        }
    }

    /// <summary>信息徽标严重程度，取值与 WinformUi 的 <c>InfoBadgeSeverity</c> 一致。</summary>
    public enum InfoBadgeSeverity
    {
        /// <summary>强调色（默认）。</summary>
        Attention,

        /// <summary>信息。</summary>
        Informational,

        /// <summary>成功。</summary>
        Success,

        /// <summary>注意。</summary>
        Caution,

        /// <summary>严重。</summary>
        Critical
    }

    /// <summary>
    /// 信息徽标：<c>Value</c> 为 0 时是 10x10 圆点，大于 0 时自动按实测文字宽度加宽成数字胶囊。
    /// 对应 WinformUi 的 <c>FluentInfoBadge</c>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 信息徽标，Value=0 为圆点，>0 显示数字并按实测宽度自动加宽。")]
    public class FluentInfoBadge : Control
    {
        /// <summary>胶囊高度（蓝本 FitSize 的 16）。</summary>
        public const double BadgeHeight = 16;

        /// <summary>圆点直径（蓝本 1.8.1 起定为 10，与文档口径一致）。</summary>
        public const double DotSize = 10;

        /// <summary>数字胶囊最小宽度。</summary>
        public const double MinNumericWidth = 18;

        /// <summary>数字胶囊左右内边距之和（蓝本 FitSize 的 Scale(8)）。</summary>
        public const double NumericPadding = 8;

        /// <summary>单个数字占宽。</summary>
        public const double DigitWidth = 7;

        static FluentInfoBadge()
        {
            FluentContainerDefaults.Apply(typeof(FluentInfoBadge));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentInfoBadge), new FrameworkPropertyMetadata(typeof(FluentInfoBadge)));
        }

        public FluentInfoBadge()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>显示的数字；小于等于 0 时只显示圆点。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(FluentInfoBadge),
            new FrameworkPropertyMetadata(0, OnValueChanged));

        public int Value
        {
            get { return (int)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>严重程度，决定底色。</summary>
        [Category("Fluent UI")]
        [DefaultValue(InfoBadgeSeverity.Attention)]
        public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(
            "Severity",
            typeof(InfoBadgeSeverity),
            typeof(FluentInfoBadge),
            new PropertyMetadata(InfoBadgeSeverity.Attention));

        public InfoBadgeSeverity Severity
        {
            get { return (InfoBadgeSeverity)GetValue(SeverityProperty); }
            set { SetValue(SeverityProperty, value); }
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentInfoBadge badge = (FluentInfoBadge)d;

            // 模板只认布尔触发器，把「是不是圆点」在这里算好
            badge.SetValue(IsDotProperty, badge.Value <= 0);
            badge.InvalidateMeasure();
        }

        /// <summary>Value 是否小于等于 0（模板据此在圆点与数字胶囊之间切换）。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty IsDotProperty = DependencyProperty.Register(
            "IsDot",
            typeof(bool),
            typeof(FluentInfoBadge),
            new PropertyMetadata(true));

        public bool IsDot
        {
            get { return (bool)GetValue(IsDotProperty); }
        }

        /// <summary>数字位数决定的期望宽度；圆点固定 <see cref="DotSize"/> 方形。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            if (Value <= 0)
            {
                return new Size(DotSize, DotSize);
            }

            return new Size(Math.Max(MinNumericWidth, NumericPadding + MeasureCaptionWidth()), BadgeHeight);
        }

        /// <summary>
        /// 用本控件实际生效的字体量一次数字宽度（蓝本 1.8.1 起改成实测，不再按位数估算）；
        /// 量不了（字体没定、测量异常）才退回 <see cref="DigitWidth"/> 的每字估算。
        /// </summary>
        private double MeasureCaptionWidth()
        {
            try
            {
                FontFamily family = FontFamily;
                if (family == null)
                {
                    return DigitWidth * Value.ToString().Length;
                }

                FormattedText text = FluentPainting.Text(
                    Value.ToString(),
                    Brushes.Black,
                    family,
                    FontSize,
                    FontWeights.SemiBold,
                    double.MaxValue,
                    TextAlignment.Left,
                    this);
                double width = text.WidthIncludingTrailingWhitespace;
                return width > 0 ? width : DigitWidth * Value.ToString().Length;
            }
            catch (InvalidOperationException)
            {
                return DigitWidth * Value.ToString().Length;
            }
        }
    }
}
