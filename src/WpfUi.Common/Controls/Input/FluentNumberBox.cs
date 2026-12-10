using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 数字框：文本框加一组上下微调按钮，值始终夹在
    /// <see cref="Minimum"/> / <see cref="Maximum"/> 之间，按当前区域格式显示。
    /// <para>
    /// 输入过程中不改值（否则刚敲一个负号就会被顶回去），
    /// 只在回车、失焦或点按钮时提交；提交失败（空串、乱码）还原成当前值。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 数字框，支持上下微调、键盘步进与区域格式。")]
    public class FluentNumberBox : FluentTextBox
    {
        static FluentNumberBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentNumberBox), new FrameworkPropertyMetadata(typeof(FluentNumberBox)));
        }

        public FluentNumberBox()
        {
            Text = Value.ToString(CultureInfo.CurrentCulture);
        }

        /// <summary>数值变化（含钳位后的变化）。</summary>
        public event EventHandler ValueChanged;

        [Category("Fluent UI")]
        [Description("当前数值。")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(double),
            typeof(FluentNumberBox),
            new FrameworkPropertyMetadata(0.0, OnValueChanged, CoerceValue));

        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("允许的最小值。")]
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum",
            typeof(double),
            typeof(FluentNumberBox),
            new PropertyMetadata(double.MinValue, OnLimitChanged));

        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("允许的最大值。")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum",
            typeof(double),
            typeof(FluentNumberBox),
            new PropertyMetadata(double.MaxValue, OnLimitChanged));

        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("单击微调按钮、按上下方向键或滚动鼠标滚轮时的步进量。")]
        public static readonly DependencyProperty SmallChangeProperty = DependencyProperty.Register(
            "SmallChange",
            typeof(double),
            typeof(FluentNumberBox),
            new PropertyMetadata(1.0));

        public double SmallChange
        {
            get { return (double)GetValue(SmallChangeProperty); }
            set { SetValue(SmallChangeProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("按 PageUp/PageDown 键时的步进量。")]
        public static readonly DependencyProperty LargeChangeProperty = DependencyProperty.Register(
            "LargeChange",
            typeof(double),
            typeof(FluentNumberBox),
            new PropertyMetadata(10.0));

        public double LargeChange
        {
            get { return (double)GetValue(LargeChangeProperty); }
            set { SetValue(LargeChangeProperty, value); }
        }

        /// <summary>把当前文本解析并提交为数值；无法解析时还原为当前值的文本形式。</summary>
        public void CommitText()
        {
            double parsed;
            if (!double.TryParse(Text, NumberStyles.Number, CultureInfo.CurrentCulture, out parsed))
            {
                SyncText(Value);
                return;
            }

            if (parsed == Value)
            {
                // 值没变（例如输入 1.50）时属性回调不会触发，这里手动把文本规整成显示形式
                SyncText(parsed);
            }
            else
            {
                Value = parsed;
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            RepeatButton up = Template.FindName("PART_SpinUp", this) as RepeatButton;
            RepeatButton down = Template.FindName("PART_SpinDown", this) as RepeatButton;

            if (up != null)
            {
                up.Click += delegate { Step(SmallChange); };
            }

            if (down != null)
            {
                down.Click += delegate { Step(-SmallChange); };
            }
        }

        // 上下键在 TextBox 层就被消化掉了，只能在 Preview 阶段接管步进
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Up)
            {
                Step(SmallChange);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Down)
            {
                Step(-SmallChange);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.PageUp)
            {
                Step(LargeChange);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.PageDown)
            {
                Step(-LargeChange);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Enter)
            {
                CommitText();
                e.Handled = true;
                return;
            }

            base.OnPreviewKeyDown(e);
        }

        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            // 只在已有焦点时接管滚轮，否则鼠标划过数字框就翻不动页面了
            if (IsKeyboardFocusWithin && !IsReadOnly)
            {
                Step(e.Delta > 0 ? SmallChange : -SmallChange);
                e.Handled = true;
                return;
            }

            base.OnPreviewMouseWheel(e);
        }

        protected override void OnLostFocus(RoutedEventArgs e)
        {
            base.OnLostFocus(e);
            CommitText();
        }

        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private void Step(double delta)
        {
            Value = Value + delta;
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentNumberBox box = (FluentNumberBox)d;
            box.SyncText((double)e.NewValue);
            box.OnValueChanged(EventArgs.Empty);
        }

        private static object CoerceValue(DependencyObject d, object baseValue)
        {
            FluentNumberBox box = (FluentNumberBox)d;
            double value = (double)baseValue;
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                // 非有限值没有可显示的形态，保持原值不动
                return box.Value;
            }

            return Math.Max(box.Minimum, Math.Min(box.Maximum, value));
        }

        private static void OnLimitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            d.CoerceValue(ValueProperty);
        }

        private void SyncText(double value)
        {
            Text = value.ToString(CultureInfo.CurrentCulture);
        }
    }
}
