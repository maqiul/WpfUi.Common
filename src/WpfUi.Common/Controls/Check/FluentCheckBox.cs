using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 复选框：20 DIP 圆角方框，勾选画对勾、三态画横杠。
    /// 对应 WinformUi 的 <c>FluentCheckBox</c>；三态开关在 WPF 里叫
    /// <see cref="ToggleButton.IsThreeState"/>，状态值统一用 <see cref="ToggleButton.IsChecked"/>（<c>bool?</c>）。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 复选框，支持三态。")]
    public class FluentCheckBox : CheckBox
    {
        /// <summary>方框边长，与 WinformUi 的 20 对齐。</summary>
        public const double BoxSize = 20;

        static FluentCheckBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCheckBox), new FrameworkPropertyMetadata(typeof(FluentCheckBox)));
        }

        public FluentCheckBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }
    }

    /// <summary>
    /// 单选按钮：20 DIP 圆形外框 + 实心圆点（按下时收窄到 8）。
    /// 对应 WinformUi 的 <c>FluentRadioButton</c>；分组沿用 WPF 规则：
    /// 同一父容器内互斥，跨容器时用 <see cref="RadioButton.GroupName"/> 显式归组。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 单选按钮。")]
    public class FluentRadioButton : RadioButton
    {
        /// <summary>外框直径，与 WinformUi 的 20 对齐。</summary>
        public const double CircleSize = 20;

        static FluentRadioButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentRadioButton), new FrameworkPropertyMetadata(typeof(FluentRadioButton)));
        }

        public FluentRadioButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }
    }
}
