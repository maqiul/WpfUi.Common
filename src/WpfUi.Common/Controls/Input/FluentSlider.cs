using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 滑块：4 DIP 轨道 + 20 DIP 复合手柄（实心外圈套强调色内点，按下时内点收窄）。
    /// 对应 WinformUi 的 <c>FluentSlider</c>，直接继承原生 <see cref="Slider"/>：
    /// 方向键 / Home / End / PageUp / PageDown、刻度线绘制、RTL 与无障碍都由原生实现，
    /// 本类只把默认量程、步长和滚轮行为调成 WinformUi 的样子。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 滑块，支持水平与垂直方向、刻度线与键盘微调。")]
    public class FluentSlider : Slider
    {
        /// <summary>手柄直径，与 WinformUi 的 20 对齐。</summary>
        public const double ThumbSize = 20;

        /// <summary>轨道粗细，与 WinformUi 的 4 对齐。</summary>
        public const double TrackHeight = 4;

        /// <summary>水平方向的默认宽高（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredWidth = 200;

        /// <summary>水平方向的默认高（留出刻度线的位置）。</summary>
        public const double PreferredHeight = 32;

        /// <summary>量程小于该值时，自动步长仍按 1 计，避免出现 0 步长。</summary>
        private const double StepDivisor = 100d;

        private bool _autoSmallChange = true;
        private bool _syncingSmallChange;

        static FluentSlider()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentSlider), new FrameworkPropertyMetadata(typeof(FluentSlider)));

            // WinformUi 按下轨道即把值落到点击处，原生叫 IsMoveToPointEnabled
            IsMoveToPointEnabledProperty.OverrideMetadata(typeof(FluentSlider), new FrameworkPropertyMetadata(true));

            // WinformUi 只要给了 TickFrequency 就画下方刻度，这里把默认摆放一并定好
            TickPlacementProperty.OverrideMetadata(typeof(FluentSlider), new FrameworkPropertyMetadata(System.Windows.Controls.Primitives.TickPlacement.BottomRight));

            // 原生默认 0.1，会让没设过间隔的滑块凭空冒出一排刻度
            TickFrequencyProperty.OverrideMetadata(typeof(FluentSlider), new FrameworkPropertyMetadata(0.0));

            MinimumProperty.OverrideMetadata(typeof(FluentSlider), new FrameworkPropertyMetadata(0.0, OnRangeBaseChanged));
            MaximumProperty.OverrideMetadata(typeof(FluentSlider), new FrameworkPropertyMetadata(100.0, OnRangeBaseChanged));
            SmallChangeProperty.OverrideMetadata(typeof(FluentSlider), new FrameworkPropertyMetadata(1.0, OnSmallChanged));
        }

        public FluentSlider()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            UpdateAutoSmallChange();
        }

        /// <summary>量程变化时同步自动步长；显式设过 <see cref="RangeBase.SmallChange"/> 后不再跟随。</summary>
        private static void OnRangeBaseChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentSlider)d).UpdateAutoSmallChange();
        }

        private static void OnSmallChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var slider = (FluentSlider)d;

            // 自己回写自动值时不能把「自动跟随」关掉
            if (!slider._syncingSmallChange)
            {
                slider._autoSmallChange = false;
            }
        }

        private void UpdateAutoSmallChange()
        {
            if (!_autoSmallChange)
            {
                return;
            }

            _syncingSmallChange = true;
            try
            {
                SmallChange = Math.Max(0, Maximum - Minimum) / StepDivisor;
            }
            finally
            {
                _syncingSmallChange = false;
            }
        }

        /// <summary>滚轮一格走 3 个小步，与 WinformUi 一致（原生按 LargeChange 走，步子太大）。</summary>
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!IsEnabled)
            {
                return;
            }

            double step = Math.Max(0, Maximum - Minimum) / StepDivisor * 3;
            double delta = e.Delta > 0 ? step : -step;
            Value = IsDirectionReversed ? Value - delta : Value + delta;
            e.Handled = true;
        }
    }
}
