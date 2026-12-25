using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 卡片：一层圆角表面 + 1px 描边，承载任意单元素内容。
    /// 对应 WinformUi 的 <c>FluentCard</c>；WinForms 里它是容器控件，
    /// WPF 用 <see cref="ContentControl"/> 表达同一语义，多个子元素请嵌 <see cref="Panel"/>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 卡片容器，圆角表面 + 描边，Padding 默认 12。")]
    public class FluentCard : ContentControl
    {
        static FluentCard()
        {
            FluentContainerDefaults.Apply(typeof(FluentCard));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCard), new FrameworkPropertyMetadata(typeof(FluentCard)));
            PaddingProperty.OverrideMetadata(typeof(FluentCard), new FrameworkPropertyMetadata(new Thickness(FluentMetrics.PageMargin)));
        }

        public FluentCard()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>卡片圆角，默认取度量令牌 CardCornerRadius（8）。</summary>
        [Category("Fluent UI")]
        [Description("卡片圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentCard),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.CardCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }
    }

    /// <summary>
    /// 可点击卡片：整张卡即一个按钮，支持 <c>Command</c> 与键盘 Enter / Space。
    /// 对应 WinformUi 的 <c>FluentCardAction</c>；那边直接派生自 FluentCard，
    /// 这里为了拿到命令绑定与焦点语义改挂 <see cref="Button"/>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("可点击的 Fluent 卡片，悬停与按下会改变表面底色。")]
    public class FluentCardAction : Button
    {
        static FluentCardAction()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCardAction), new FrameworkPropertyMetadata(typeof(FluentCardAction)));
            PaddingProperty.OverrideMetadata(typeof(FluentCardAction), new FrameworkPropertyMetadata(new Thickness(FluentMetrics.PageMargin)));
        }

        public FluentCardAction()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>卡片圆角。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentCardAction),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.CardCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }
    }

    /// <summary>
    /// 带左侧色条的卡片，用于在列表里标记状态。
    /// 对应 WinformUi 的 <c>FluentCardColor</c>：<see cref="AccentColor"/> 保持透明即跟随主题强调色。
    /// </summary>
    [ToolboxItem(true)]
    [Description("左侧带强调色条的 Fluent 卡片。")]
    public class FluentCardColor : FluentCard
    {
        static FluentCardColor()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCardColor), new FrameworkPropertyMetadata(typeof(FluentCardColor)));
        }

        /// <summary>
        /// 色条颜色。默认 <see cref="Colors.Transparent"/> 表示「未指定」，
        /// 由样式回落到主题强调色，对应 WinformUi 里 <c>Color.Empty</c> 的语义。
        /// </summary>
        [Category("Fluent UI")]
        [Description("左侧色条颜色，保持 Transparent 则使用主题强调色。")]
        [DefaultValue(typeof(Color), "Transparent")]
        public static readonly DependencyProperty AccentColorProperty = DependencyProperty.Register(
            "AccentColor",
            typeof(Color),
            typeof(FluentCardColor),
            new PropertyMetadata(Colors.Transparent));

        public Color AccentColor
        {
            get { return (Color)GetValue(AccentColorProperty); }
            set { SetValue(AccentColorProperty, value); }
        }
    }
}
