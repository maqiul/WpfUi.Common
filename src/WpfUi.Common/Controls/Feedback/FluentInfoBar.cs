using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>信息条严重程度，取值与 WinformUi 的 <c>InfoBarSeverity</c> 一致。</summary>
    public enum InfoBarSeverity
    {
        /// <summary>一般信息（强调色）。</summary>
        Informational,

        /// <summary>成功。</summary>
        Success,

        /// <summary>警告。</summary>
        Warning,

        /// <summary>错误。</summary>
        Error
    }

    /// <summary>
    /// 信息条：左侧严重程度图标、上方标题、下方正文，右侧可选关闭按钮。
    /// 对应 WinformUi 的 <c>FluentInfoBar</c>，配色全部取系统状态色令牌。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 信息条，Severity 决定状态色与图标，IsClosable 显示关闭按钮。")]
    public class FluentInfoBar : Control, IIconControl
    {
        /// <summary>关闭按钮热区边长（WinformUi 同款 24）。</summary>
        public const double CloseButtonSize = 24;

        private ButtonBase _closeButton;
        private bool _iconExplicit;
        private bool _applyingIcon;

        static FluentInfoBar()
        {
            FluentContainerDefaults.Apply(typeof(FluentInfoBar));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentInfoBar), new FrameworkPropertyMetadata(typeof(FluentInfoBar)));
        }

        public FluentInfoBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>标题，取强体字重；留空则只正文一行。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title",
            typeof(string),
            typeof(FluentInfoBar),
            new PropertyMetadata(string.Empty));

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        /// <summary>正文。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
            "Message",
            typeof(string),
            typeof(FluentInfoBar),
            new PropertyMetadata(string.Empty));

        public string Message
        {
            get { return (string)GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        /// <summary>严重程度，决定底色、图标圆与图标字形。</summary>
        [Category("Fluent UI")]
        [DefaultValue(InfoBarSeverity.Informational)]
        public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(
            "Severity",
            typeof(InfoBarSeverity),
            typeof(FluentInfoBar),
            new FrameworkPropertyMetadata(InfoBarSeverity.Informational, OnSeverityChanged));

        public InfoBarSeverity Severity
        {
            get { return (InfoBarSeverity)GetValue(SeverityProperty); }
            set { SetValue(SeverityProperty, value); }
        }

        /// <summary>是否显示关闭按钮。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty IsClosableProperty = DependencyProperty.Register(
            "IsClosable",
            typeof(bool),
            typeof(FluentInfoBar),
            new PropertyMetadata(true));

        public bool IsClosable
        {
            get { return (bool)GetValue(IsClosableProperty); }
            set { SetValue(IsClosableProperty, value); }
        }

        /// <summary>自定义图标；留空时按 <see cref="Severity"/> 自动取状态图标。</summary>
        [Category("Fluent UI")]
        [Description("留空表示跟随 Severity 自动选择图标。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(IconElement),
            typeof(FluentInfoBar),
            new PropertyMetadata(null, OnIconChanged));

        public IconElement Icon
        {
            get { return (IconElement)GetValue(IconProperty); }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>图标圆上的字形颜色：浅色主题的警告用近黑，其余为白，保证对比度。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty SeverityIconForegroundProperty = DependencyProperty.Register(
            "SeverityIconForeground",
            typeof(Brush),
            typeof(FluentInfoBar),
            new PropertyMetadata(Brushes.White));

        public Brush SeverityIconForeground
        {
            get { return (Brush)GetValue(SeverityIconForegroundProperty); }
            set { SetValue(SeverityIconForegroundProperty, value); }
        }

        /// <summary>点击关闭按钮时触发，先于 <see cref="Closed"/>。</summary>
        [Category("Fluent UI")]
        public event EventHandler CloseButtonClick;

        /// <summary>信息条已收起时触发。</summary>
        [Category("Fluent UI")]
        public event EventHandler Closed;

        private static void OnSeverityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentInfoBar bar = (FluentInfoBar)d;
            bar.ApplySeverityIcon();
            bar.RefreshSeverityForeground();
        }

        private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentInfoBar)d;
            // 自动填充也会走到这里，只有用户给的图标才算显式赋值
            if (!bar._applyingIcon)
            {
                bar._iconExplicit = e.NewValue != null;
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_closeButton != null)
            {
                _closeButton.Click -= OnCloseButtonClick;
            }

            _closeButton = GetTemplateChild("PART_CloseButton") as ButtonBase;
            if (_closeButton != null)
            {
                _closeButton.Click += OnCloseButtonClick;
            }

            ApplySeverityIcon();
            RefreshSeverityForeground();
        }

        private void OnCloseButtonClick(object sender, RoutedEventArgs e)
        {
            CloseButtonClick?.Invoke(this, EventArgs.Empty);
            SetCurrentValue(VisibilityProperty, Visibility.Collapsed);
            Closed?.Invoke(this, EventArgs.Empty);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            RefreshSeverityForeground();
        }

        private void ApplySeverityIcon()
        {
            if (_iconExplicit)
            {
                return;
            }

            SymbolRegular symbol;
            switch (Severity)
            {
                case InfoBarSeverity.Success:
                    symbol = SymbolRegular.Checkmark16;
                    break;
                case InfoBarSeverity.Warning:
                    symbol = SymbolRegular.Warning16;
                    break;
                case InfoBarSeverity.Error:
                    symbol = SymbolRegular.Dismiss16;
                    break;
                default:
                    symbol = SymbolRegular.Info16;
                    break;
            }

            _applyingIcon = true;
            try
            {
                SetCurrentValue(IconProperty, new SymbolIcon(symbol, 12));
            }
            finally
            {
                _applyingIcon = false;
            }
        }

        private void RefreshSeverityForeground()
        {
            ClearValue(SeverityIconForegroundProperty);
            bool darkGlyph = Severity == InfoBarSeverity.Warning
                && ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Light;

            // 琥珀底配白字在浅色主题下几乎看不见，这里退回近黑文字（与 WinformUi 同值）
            SetValue(SeverityIconForegroundProperty, darkGlyph
                ? new SolidColorBrush(Color.FromArgb(228, 0, 0, 0))
                : Brushes.White);
        }
    }
}
