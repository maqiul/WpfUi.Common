using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 滚动条。14 见方的轨道、6 粗的滑块（悬停或拖动时 8）、最短 24；
    /// <see cref="Dynamic"/> 为真时静止一会儿就淡出，鼠标进入或滚动再淡入，与 WinUI 的自动隐藏一致。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 滚动条；支持 Dynamic 自动淡出。")]
    public class FluentScrollBar : ScrollBar
    {
        static FluentScrollBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentScrollBar), new FrameworkPropertyMetadata(typeof(FluentScrollBar)));
        }

        public FluentScrollBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            _fadeTimer = new DispatcherTimer(DispatcherPriority.Background);
            _fadeTimer.Tick += delegate
            {
                FadeOut();
            };

            // 离树即停表：DispatcherTimer 的 Tick 手柄会把控件钉住，空转的表挡回收也费电
            Loaded += delegate { Touch(); };
            Unloaded += delegate
            {
                _fadeTimer.Stop();
                // 拖到一半被拆树（关页签、收浮层）时滑块的 DragCompleted 未必还能冒泡上来，
                // 不清这个标记就再也淡不出去，控件会一直赖在不透明的揭示态
                _dragging = false;
            };

            // 拖动守卫挂在控件上：滑块在模板里，起止事件会冒泡上来，模板换不换都不影响登记
            AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler(OnThumbDragStarted));
            AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(OnThumbDragCompleted));
        }

        private void OnThumbDragStarted(object sender, DragStartedEventArgs e)
        {
            _dragging = true;
            Reveal();
        }

        private void OnThumbDragCompleted(object sender, DragCompletedEventArgs e)
        {
            _dragging = false;
            Touch();
        }

        /// <summary>静止后自动淡出，鼠标进入或值变化时重新出现。</summary>
        [Category("Fluent UI")]
        [Description("静止后自动淡出，鼠标进入或值变化时重新出现。")]
        public static readonly DependencyProperty DynamicProperty = DependencyProperty.Register(
            "Dynamic",
            typeof(bool),
            typeof(FluentScrollBar),
            new PropertyMetadata(false, OnDynamicChanged));

        public bool Dynamic
        {
            get { return (bool)GetValue(DynamicProperty); }
            set { SetValue(DynamicProperty, value); }
        }

        /// <summary>淡出前的静止时长（毫秒）。</summary>
        [Category("Fluent UI")]
        [Description("淡出前的静止时长（毫秒）。")]
        public static readonly DependencyProperty TimeoutProperty = DependencyProperty.Register(
            "Timeout",
            typeof(int),
            typeof(FluentScrollBar),
            new PropertyMetadata(1000));

        public int Timeout
        {
            get { return (int)GetValue(TimeoutProperty); }
            set { SetValue(TimeoutProperty, value); }
        }

        private const double FadeDurationMs = 150;

        private readonly DispatcherTimer _fadeTimer;
        private bool _faded;
        private bool _dragging;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            Touch();
        }

        protected override void OnValueChanged(double oldValue, double newValue)
        {
            base.OnValueChanged(oldValue, newValue);
            Touch();
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            Touch();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);

            // 拖着滑块时指针可能滑出轨道，此时不能开始淡出。
            // 捕获在模板里的滑块上（不是本控件），所以判 _dragging 而不是 IsMouseCaptured。
            if (!IsMouseCaptured && !_dragging)
            {
                RestartTimer();
            }
        }

        private static void OnDynamicChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentScrollBar bar = (FluentScrollBar)d;
            if (bar.Dynamic)
            {
                bar.RestartTimer();
            }
            else
            {
                bar.Reveal();
            }
        }

        /// <summary>把滚动条恢复到可见状态，并重新计时淡出。</summary>
        private void Touch()
        {
            if (!Dynamic)
            {
                return;
            }

            Reveal();
            RestartTimer();
        }

        private void Reveal()
        {
            _fadeTimer.Stop();
            if (!_faded)
            {
                return;
            }

            _faded = false;
            FadeTo(1.0);
        }

        private void FadeOut()
        {
            if (_faded || _dragging || IsMouseOver)
            {
                return;
            }

            _faded = true;
            FadeTo(0.0);

            // 淡出到位就是终态，别再让表空转；Touch 会重新计时
            _fadeTimer.Stop();
        }

        private void RestartTimer()
        {
            if (!Dynamic)
            {
                return;
            }

            _fadeTimer.Stop();
            _fadeTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, Timeout));
            _fadeTimer.Start();
        }

        private void FadeTo(double target)
        {
            var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(FadeDurationMs))
            {
                FillBehavior = FillBehavior.HoldEnd
            };
            BeginAnimation(OpacityProperty, animation);
        }
    }
}
