using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace WpfUi.Common.Theming
{
    /// <summary>
    /// 外观取色行为：把「外观 × 视觉状态」映射到画刷资源键，并以
    /// <see cref="FrameworkElement.SetResourceReference"/> 写成动态资源引用。
    /// <para>
    /// 用资源引用而不是样式触发器有两个好处：切换主题时主题字典就地刷新，引用自动生效；
    /// 不必为九种外观各写一遍悬停 / 按下 / 禁用触发器（那样每个控件的样式都会膨胀上百行）。
    /// </para>
    /// <para>
    /// 用户显式设置过 <c>Background</c> / <c>Foreground</c> / <c>BorderBrush</c> 时不再覆盖，
    /// 判定依据是 <c>ReadLocalValue</c>：显式赋值会留下本地值，动态资源引用不会。
    /// </para>
    /// </summary>
    public static class AppearanceBehavior
    {
        private static readonly ConditionalWeakTable<Control, AppliedKeys> Applied =
            new ConditionalWeakTable<Control, AppliedKeys>();

        public static readonly DependencyProperty ApplyAppearanceProperty = DependencyProperty.RegisterAttached(
            "ApplyAppearance",
            typeof(bool),
            typeof(AppearanceBehavior),
            new PropertyMetadata(false, OnApplyAppearanceChanged));

        public static void SetApplyAppearance(DependencyObject element, bool value)
        {
            element.SetValue(ApplyAppearanceProperty, value);
        }

        public static bool GetApplyAppearance(DependencyObject element)
        {
            return (bool)element.GetValue(ApplyAppearanceProperty);
        }

        /// <summary>
        /// 依据当前外观与视觉状态重设三个画刷引用。控件在 <c>Appearance</c>
        /// 属性变化回调中调用；鼠标 / 启用 / 选中状态由本类挂的事件自动触发。
        /// </summary>
        public static void Refresh(Control control)
        {
            Controls.IAppearanceControl appearanceControl = control as Controls.IAppearanceControl;
            if (appearanceControl == null)
            {
                return;
            }

            string prefix = appearanceControl.Appearance.ToString();

            // 超链按钮虽然复用 Transparent 外观的底，但文字要走强调色，
            // 因此给它单独一套 Link 前缀的令牌（WinformUi 在绘制时直接取 AccentText 系列）。
            if (prefix == "Transparent" && control as Controls.FluentHyperlinkButton != null)
            {
                prefix = "Link";
            }

            // 与 WinformUi 一致：Secondary 外观下选中即等同 Primary（强调色）
            if (prefix == "Secondary" && IsChecked(control))
            {
                prefix = "Primary";
            }

            string suffix = StateSuffix(control);
            AppliedKeys applied = Applied.GetValue(control, _ => new AppliedKeys());

            ApplyKey(control, applied, Control.BackgroundProperty, prefix + "ButtonBackground" + suffix + "Brush", ref applied.BackgroundKey);
            ApplyKey(control, applied, Control.ForegroundProperty, prefix + "ButtonForeground" + suffix + "Brush", ref applied.ForegroundKey);
            ApplyKey(control, applied, Control.BorderBrushProperty, prefix + "ButtonBorderBrush", ref applied.BorderKey);
        }

        private static void OnApplyAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            Control control = d as Control;
            if (control == null || !(bool)e.NewValue)
            {
                return;
            }

            MouseEventHandler mouseStateHandler = delegate { Refresh(control); };
            MouseButtonEventHandler mouseButtonHandler = delegate { Refresh(control); };
            RoutedEventHandler toggleHandler = delegate { Refresh(control); };
            DependencyPropertyChangedEventHandler enabledHandler = delegate { Refresh(control); };

            // 用路由事件而非 DependencyPropertyDescriptor：后者会把实例挂到静态描述符上造成泄漏
            control.MouseEnter += mouseStateHandler;
            control.MouseLeave += mouseStateHandler;
            control.IsEnabledChanged += enabledHandler;

            ButtonBase button = control as ButtonBase;
            if (button != null)
            {
                // 类处理器先于实例处理器执行，此时 IsPressed 已更新
                control.PreviewMouseLeftButtonDown += mouseButtonHandler;
                control.MouseLeftButtonUp += mouseButtonHandler;
                control.LostMouseCapture += mouseStateHandler;
            }

            ToggleButton toggle = control as ToggleButton;
            if (toggle != null)
            {
                toggle.Checked += toggleHandler;
                toggle.Unchecked += toggleHandler;
                toggle.Indeterminate += toggleHandler;
            }

            Refresh(control);
        }

        /// <summary>
        /// 只在「我们没设过」或「键变了 / 用户把值清掉了」时重设引用。
        /// 用自身登记表而不是 <c>ReadLocalValue</c> 判断，是因为
        /// <c>SetResourceReference</c> 之后 <c>ReadLocalValue</c> 返回的是资源引用表达式而非 UnsetValue。
        /// </summary>
        private static void ApplyKey(
            Control control,
            AppliedKeys applied,
            DependencyProperty property,
            string resourceKey,
            ref object slot)
        {
            object local = control.ReadLocalValue(property);
            if (local != DependencyProperty.UnsetValue && !ThemeResourceReference.IsResourceReference(local))
            {
                // 用户显式赋了实值：外观取色让位
                return;
            }

            if (local != DependencyProperty.UnsetValue && Equals(slot, resourceKey))
            {
                return;
            }

            slot = resourceKey;
            control.SetResourceReference(property, resourceKey);
        }

        private sealed class AppliedKeys
        {
            public object BackgroundKey;
            public object ForegroundKey;
            public object BorderKey;
        }

        private static string StateSuffix(Control control)
        {
            if (!control.IsEnabled)
            {
                return "Disabled";
            }

            ButtonBase button = control as ButtonBase;
            if (button != null && button.IsPressed)
            {
                return "Pressed";
            }

            return control.IsMouseOver ? "Hover" : string.Empty;
        }

        private static bool IsChecked(Control control)
        {
            ToggleButton toggle = control as ToggleButton;
            return toggle != null && toggle.IsChecked == true;
        }
    }
}
