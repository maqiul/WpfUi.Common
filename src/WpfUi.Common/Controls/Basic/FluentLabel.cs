using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 文本标签：默认取次级文字令牌，禁用时自动转灰。
    /// 对应 WinformUi 的 <c>FluentLabel</c>。继承 <see cref="TextBlock"/> 以保留 <c>Text</c> 属性名。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 文本标签，UseSecondaryColor 控制主次级文字色。")]
    public class FluentLabel : TextBlock
    {
        public FluentLabel()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SetResourceReference(TextBlock.FontFamilyProperty, "UiTextFontFamily");
            SetResourceReference(TextBlock.FontSizeProperty, "BodyFontSize");
            IsEnabledChanged += delegate { RefreshForeground(); };
            RefreshForeground();
        }

        /// <summary>是否使用次级文字色（WinformUi 默认即为 true）；关掉则回到主文字色。</summary>
        [Category("Fluent UI")]
        [Description("true 使用次级文字色，false 使用主文字色；禁用时始终取禁用文字色。")]
        [DefaultValue(true)]
        public static readonly DependencyProperty UseSecondaryColorProperty = DependencyProperty.Register(
            "UseSecondaryColor",
            typeof(bool),
            typeof(FluentLabel),
            new PropertyMetadata(true, OnUseSecondaryColorChanged));

        public bool UseSecondaryColor
        {
            get { return (bool)GetValue(UseSecondaryColorProperty); }
            set { SetValue(UseSecondaryColorProperty, value); }
        }

        private static void OnUseSecondaryColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentLabel)d).RefreshForeground();
        }

        private void RefreshForeground()
        {
            string key = !IsEnabled
                ? "TextFillDisabledBrush"
                : UseSecondaryColor ? "TextFillSecondaryBrush" : "TextFillPrimaryBrush";

            // 用户手工赋过值就交还控制权，语义与按钮的「显式赋值优先」一致
            ThemeResourceReference.TryApply(this, TextElement.ForegroundProperty, key);
        }
    }

    /// <summary>
    /// 分隔线，对应 WinformUi 的 <c>FluentSeparator</c>。
    /// WPF 原生 <see cref="Separator"/> 只在菜单 / 工具条里有外观，这里给出可独立使用的横线与竖线。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 分隔线，Orientation 支持水平与垂直。")]
    public class FluentSeparator : Separator
    {
        static FluentSeparator()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentSeparator), new FrameworkPropertyMetadata(typeof(FluentSeparator)));
            FocusableProperty.OverrideMetadata(typeof(FluentSeparator), new FrameworkPropertyMetadata(false));
        }

        public FluentSeparator()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>线条方向，默认水平。</summary>
        [Category("Fluent UI")]
        [DefaultValue(Orientation.Horizontal)]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(Orientation),
            typeof(FluentSeparator),
            new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public Orientation Orientation
        {
            get { return (Orientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }
    }

    /// <summary>
    /// 超链按钮：透明外观 + 强调色文字，可选 <see cref="NavigateUri"/> 直接开浏览器。
    /// 对应 WinformUi 的 <c>FluentHyperlinkButton</c>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 超链按钮，可设置 NavigateUri 用系统默认方式打开链接。")]
    public class FluentHyperlinkButton : FluentButton
    {
        static FluentHyperlinkButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentHyperlinkButton), new FrameworkPropertyMetadata(typeof(FluentHyperlinkButton)));
        }

        public FluentHyperlinkButton()
        {
            SetCurrentValue(AppearanceProperty, ControlAppearance.Transparent);
            Cursor = Cursors.Hand;
            Padding = new Thickness(8, 4, 8, 4);
        }

        /// <summary>点击后用系统默认方式打开的地址；留空则只触发 <see cref="ButtonBase.Click"/>。</summary>
        [Category("Fluent UI")]
        [Description("非空时点击会用系统默认方式打开该地址。")]
        public static readonly DependencyProperty NavigateUriProperty = DependencyProperty.Register(
            "NavigateUri",
            typeof(string),
            typeof(FluentHyperlinkButton),
            new PropertyMetadata(string.Empty));

        public string NavigateUri
        {
            get { return (string)GetValue(NavigateUriProperty); }
            set { SetValue(NavigateUriProperty, value); }
        }

        protected override void OnClick()
        {
            base.OnClick();

            string uri = NavigateUri;
            if (string.IsNullOrEmpty(uri))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            }
            catch (Exception)
            {
                // 与 WinformUi 一致：打开链接失败不打断点击流程
            }
        }
    }

    /// <summary>
    /// 开关：40x20 胶囊轨道 + 滑动滑块，右侧状态文字随勾选切换。
    /// 对应 WinformUi 的 <c>FluentToggleSwitch</c>；状态属性沿用 WPF 的 <see cref="ToggleButton.IsChecked"/>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 开关，OnContent / OffContent 为轨道右侧的状态文字。")]
    public class FluentToggleSwitch : ToggleButton
    {
        /// <summary>轨道宽（WinformUi 同款 40x20）。</summary>
        public const double TrackWidth = 40;

        /// <summary>轨道高。</summary>
        public const double TrackHeight = 20;

        static FluentToggleSwitch()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToggleSwitch), new FrameworkPropertyMetadata(typeof(FluentToggleSwitch)));
        }

        public FluentToggleSwitch()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>
        /// 勾选时轨道右侧显示的文字，对应 WinformUi 的 OnContent。
        /// 默认随宿主 UI 文化取词：中文 <c>开</c>、其余 <c>On</c>（蓝本固定写 <c>On</c>），取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("勾选时显示的文字，默认随宿主 UI 文化取词（中文「开」/其余「On」）。")]
        public static readonly DependencyProperty OnContentProperty = DependencyProperty.Register(
            "OnContent",
            typeof(string),
            typeof(FluentToggleSwitch),
            new PropertyMetadata(UiText.Get("On")));

        public string OnContent
        {
            get { return (string)GetValue(OnContentProperty); }
            set { SetValue(OnContentProperty, value); }
        }

        /// <summary>
        /// 未勾选时轨道右侧显示的文字，对应 WinformUi 的 OffContent。
        /// 默认随宿主 UI 文化取词：中文 <c>关</c>、其余 <c>Off</c>（蓝本固定写 <c>Off</c>），取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("未勾选时显示的文字，默认随宿主 UI 文化取词（中文「关」/其余「Off」）。")]
        public static readonly DependencyProperty OffContentProperty = DependencyProperty.Register(
            "OffContent",
            typeof(string),
            typeof(FluentToggleSwitch),
            new PropertyMetadata(UiText.Get("Off")));

        public string OffContent
        {
            get { return (string)GetValue(OffContentProperty); }
            set { SetValue(OffContentProperty, value); }
        }

        /// <summary>开关状态变化后触发，命名对齐 WinformUi 的 <c>CheckedChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("开关状态变化后触发。")]
        public event EventHandler CheckedChanged;

        /// <summary>触发 <see cref="CheckedChanged"/>。</summary>
        protected virtual void OnCheckedChanged(EventArgs e)
        {
            EventHandler handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == IsCheckedProperty)
            {
                OnCheckedChanged(EventArgs.Empty);
            }
        }
    }
}
