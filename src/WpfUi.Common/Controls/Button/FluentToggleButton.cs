using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 开关按钮（按下后保持选中态）。<c>Secondary</c> 外观下选中即按强调色呈现，
    /// 与 WinformUi 的 <c>ControlHelper.GetFill</c> 规则一致。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 风格开关按钮，选中态使用强调色填充。")]
    [Category("Fluent UI")]
    public class FluentToggleButton : ToggleButton, IAppearanceControl, IIconControl, ICheckableAppearanceControl
    {
        static FluentToggleButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentToggleButton), new FrameworkPropertyMetadata(typeof(FluentToggleButton)));
        }

        public FluentToggleButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            AppearanceBehavior.SetApplyAppearance(this, true);
        }

        [Category("Fluent UI")]
        [Description("按钮外观。")]
        [DefaultValue(ControlAppearance.Secondary)]
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
            "Appearance",
            typeof(ControlAppearance),
            typeof(FluentToggleButton),
            new PropertyMetadata(ControlAppearance.Secondary, OnAppearanceChanged));

        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("按钮图标，可直接赋值 SymbolRegular 枚举。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentToggleButton),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("按钮圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentToggleButton),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            AppearanceBehavior.Refresh((Control)d);
        }

        /// <summary>按下态变化后触发，命名对齐 WinformUi 的 <c>CheckedChanged</c>；
        /// WPF 原生的 <see cref="ToggleButton.Checked"/> / <see cref="ToggleButton.Unchecked"/> 同时照常抛出。</summary>
        [Category("Fluent UI")]
        [Description("按下态变化后触发。")]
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
