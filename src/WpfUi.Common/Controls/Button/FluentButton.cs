using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 按钮：在原生 <see cref="Button"/> 之上补齐 WinformUi 同款的
    /// 九种外观、Fluent 图标宿主与圆角，取色全部走主题令牌资源。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 风格按钮，支持 Appearance 外观、Icon 图标与 CornerRadius 圆角。")]
    [Category("Fluent UI")]
    public class FluentButton : Button, IAppearanceControl, IIconControl
    {
        static FluentButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentButton), new FrameworkPropertyMetadata(typeof(FluentButton)));
        }

        public FluentButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            AppearanceBehavior.SetApplyAppearance(this, true);
        }

        /// <summary>外观语义，决定悬停 / 按下 / 禁用的整套取色。</summary>
        [Category("Fluent UI")]
        [Description("按钮外观：Secondary、Primary、Info、Success、Caution、Danger、Transparent、Dark、Light。")]
        [DefaultValue(ControlAppearance.Secondary)]
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
            "Appearance",
            typeof(ControlAppearance),
            typeof(FluentButton),
            new PropertyMetadata(ControlAppearance.Secondary, OnAppearanceChanged));

        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        /// <summary>
        /// 左侧图标。接受 <see cref="IconElement"/>、<c>SymbolRegular</c> / <c>SymbolFilled</c>
        /// 枚举、字形字符串或 <see cref="System.Windows.Media.ImageSource"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("按钮图标，可直接赋值 SymbolRegular 枚举。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentButton),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>圆角半径，默认与 Fluent 度量 ControlCornerRadius 一致。</summary>
        [Category("Fluent UI")]
        [Description("按钮圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentButton),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var button = (FluentButton)d;
            AppearanceBehavior.Refresh(button);
            button.OnAppearanceChanged((ControlAppearance)e.OldValue, (ControlAppearance)e.NewValue);
        }

        /// <summary>外观变化后的子类扩展点，派生控件据此同步自身的附加取色。</summary>
        protected virtual void OnAppearanceChanged(ControlAppearance previous, ControlAppearance current)
        {
        }
    }
}
