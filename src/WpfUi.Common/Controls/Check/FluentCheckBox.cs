using System;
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
    /// 状态变化除 WPF 的 <see cref="ToggleButton.Checked"/> / <see cref="ToggleButton.Unchecked"/> 外，
    /// 另抛蓝本同名的 <see cref="CheckedChanged"/> 与 <see cref="CheckStateChanged"/>。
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

        /// <summary>
        /// 是否启用三态，命名对齐蓝本的 <c>ThreeState</c>；底层即 WPF 原生的
        /// <see cref="ToggleButton.IsThreeState"/>（主用法仍是原生名，此属性为蓝本兼容别名）。
        /// 三态值本身蓝本用 <c>CheckState</c> 枚举，WPF 统一由 <see cref="ToggleButton.IsChecked"/> 的 <c>bool?</c> 表达。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("是否启用三态，等价于 IsThreeState。")]
        public bool ThreeState
        {
            get { return IsThreeState; }
            set { IsThreeState = value; }
        }

        /// <summary>勾选态变化后触发，命名对齐 WinformUi 的 <c>CheckedChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("勾选态变化后触发。")]
        public event EventHandler CheckedChanged;

        /// <summary>三态值变化后触发（含进入 / 离开不确定态），对应 WinformUi 的 <c>CheckStateChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("三态值变化后触发。")]
        public event EventHandler CheckStateChanged;

        /// <summary>触发 <see cref="CheckedChanged"/>。</summary>
        protected virtual void OnCheckedChanged(EventArgs e)
        {
            EventHandler handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>触发 <see cref="CheckStateChanged"/>。</summary>
        protected virtual void OnCheckStateChanged(EventArgs e)
        {
            EventHandler handler = CheckStateChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            // 蓝本在 CheckState 的 setter 里成对抛这两个事件，WPF 侧唯一可靠的汇聚点就是属性变化回调
            if (e.Property == IsCheckedProperty)
            {
                OnCheckedChanged(EventArgs.Empty);
                OnCheckStateChanged(EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// 单选按钮：20 DIP 圆形外框 + 实心圆点（按下时收窄到 8）。
    /// 对应 WinformUi 的 <c>FluentRadioButton</c>；分组沿用 WPF 规则：
    /// 同一父容器内互斥，跨容器时用 <see cref="RadioButton.GroupName"/> 显式归组。
    /// 选中变化除 WPF 的 <see cref="ToggleButton.Checked"/> / <see cref="ToggleButton.Unchecked"/>
    /// 外，另抛蓝本同名的 <see cref="CheckedChanged"/>。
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

        /// <summary>选中态变化后触发，命名对齐 WinformUi 的 <c>CheckedChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("选中态变化后触发。")]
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
