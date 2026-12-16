using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentProgressButton"/> 内部的进度绘制方式。</summary>
    public enum FluentProgressStyle
    {
        /// <summary>随 <see cref="FluentProgressButton.ProgressValue"/> 增长的确定进度条。</summary>
        Continuous,

        /// <summary>在按钮内循环滑过的不定进度段。</summary>
        Cyclic
    }

    /// <summary>
    /// 既是按钮又是进度条：空闲时正常响应点击，进入进度态后在圆角外壳底部画一条进度带并屏蔽点击。
    /// 对应 WinformUi 的 <c>FluentProgressButton</c>；外壳直接沿用 <c>FluentButton</c> 的模板，
    /// 外观、图标、圆角与悬停反馈因此与普通按钮完全一致，进度带落在模板预留的 <c>PART_Progress</c> 上。
    /// </summary>
    [ToolboxItem(true)]
    [Description("进度按钮，IsProgressing=True 时在按钮底部显示确定或循环进度并屏蔽点击。")]
    [TemplatePart(Name = "PART_Progress", Type = typeof(Border))]
    public class FluentProgressButton : FluentButton
    {
        /// <summary>循环态滑块占按钮宽度的比例（WinformUi 同款 0.34）。</summary>
        public const double CyclicFraction = 0.34;

        /// <summary>循环态滑一次的时长（秒），等价于 WinformUi 每 40ms 推进 0.02。</summary>
        public const double CyclicSeconds = 2.68;

        /// <summary>进度带的默认粗细。</summary>
        public const double DefaultProgressThickness = 3;

        // 与外壳边框留出 1px，进度带自己再收 1px，避免圆角处压住描边
        private const double EdgeInset = 2;

        private Border _progress;
        private TranslateTransform _glide;
        private double _glideFrom = double.NaN;
        private double _glideTo = double.NaN;

        public FluentProgressButton()
        {
            SizeChanged += delegate { UpdateVisual(); };
        }

        /// <summary>是否处于进度态：为真时按钮不再触发 <c>Click</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("是否处于进度态，为真时屏蔽点击。")]
        public static readonly DependencyProperty IsProgressingProperty = DependencyProperty.Register(
            "IsProgressing",
            typeof(bool),
            typeof(FluentProgressButton),
            new PropertyMetadata(false, OnVisualPropertyChanged));

        public bool IsProgressing
        {
            get { return (bool)GetValue(IsProgressingProperty); }
            set { SetValue(IsProgressingProperty, value); }
        }

        /// <summary>确定态还是循环态；与 WinformUi 的 <c>FluentProgressStyle</c> 同义。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentProgressStyle.Continuous)]
        [Description("进度绘制方式：Continuous 按比例填充，Cyclic 循环滑过。")]
        public static readonly DependencyProperty ProgressStyleProperty = DependencyProperty.Register(
            "ProgressStyle",
            typeof(FluentProgressStyle),
            typeof(FluentProgressButton),
            new PropertyMetadata(FluentProgressStyle.Continuous, OnVisualPropertyChanged));

        public FluentProgressStyle ProgressStyle
        {
            get { return (FluentProgressStyle)GetValue(ProgressStyleProperty); }
            set { SetValue(ProgressStyleProperty, value); }
        }

        /// <summary>当前进度值，自动夹取到 <c>0..ProgressMaximum</c>。</summary>
        [Category("Data")]
        [DefaultValue(0.0)]
        [Description("当前进度值。")]
        public static readonly DependencyProperty ProgressValueProperty = DependencyProperty.Register(
            "ProgressValue",
            typeof(double),
            typeof(FluentProgressButton),
            new PropertyMetadata(0.0, OnProgressValueChanged));

        public double ProgressValue
        {
            get { return (double)GetValue(ProgressValueProperty); }
            set { SetValue(ProgressValueProperty, value); }
        }

        /// <summary>进度总量，非正值按 1 处理。</summary>
        [Category("Data")]
        [DefaultValue(100.0)]
        [Description("进度总量。")]
        public static readonly DependencyProperty ProgressMaximumProperty = DependencyProperty.Register(
            "ProgressMaximum",
            typeof(double),
            typeof(FluentProgressButton),
            new PropertyMetadata(100.0, OnProgressMaximumChanged));

        public double ProgressMaximum
        {
            get { return (double)GetValue(ProgressMaximumProperty); }
            set { SetValue(ProgressMaximumProperty, value); }
        }

        /// <summary>进度带粗细，最小 1。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultProgressThickness)]
        [Description("进度带粗细。")]
        public static readonly DependencyProperty ProgressThicknessProperty = DependencyProperty.Register(
            "ProgressThickness",
            typeof(double),
            typeof(FluentProgressButton),
            new PropertyMetadata(DefaultProgressThickness, OnVisualPropertyChanged, CoerceProgressThickness));

        public double ProgressThickness
        {
            get { return (double)GetValue(ProgressThicknessProperty); }
            set { SetValue(ProgressThicknessProperty, value); }
        }

        /// <summary>当前进度占比（0~1），总量非法时按 0 处理。</summary>
        [Browsable(false)]
        public double Fraction
        {
            get
            {
                double maximum = ProgressMaximum;
                if (maximum <= 0)
                {
                    return 0;
                }

                double fraction = ProgressValue / maximum;
                return fraction < 0 ? 0 : (fraction > 1 ? 1 : fraction);
            }
        }

        /// <summary>开始进度显示，等价于 <c>IsProgressing = true</c>，同时清零数值。</summary>
        public void StartProgress()
        {
            ProgressValue = 0;
            IsProgressing = true;
        }

        /// <summary>结束进度显示并清零数值。</summary>
        public void StopProgress()
        {
            IsProgressing = false;
            ProgressValue = 0;
        }

        /// <summary>在当前进度上累加，超出总量部分按总量截断。</summary>
        public void Increment(double value)
        {
            ProgressValue = ProgressValue + value;
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _progress = GetTemplateChild("PART_Progress") as Border;
            UpdateVisual();
        }

        protected override void OnClick()
        {
            if (IsProgressing)
            {
                return;
            }

            base.OnClick();
        }

        protected override void OnAppearanceChanged(ControlAppearance previous, ControlAppearance current)
        {
            // 进度带的取色跟着外观走，外观一改就要重发资源引用
            UpdateVisual();
        }

        private static void OnProgressValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var button = (FluentProgressButton)d;
            double next = (double)e.NewValue;
            if (double.IsNaN(next) || double.IsInfinity(next))
            {
                // 非有限值会一路带进 Width 和动画，按手册口径退回原值
                button.SetCurrentValue(ProgressValueProperty, (double)e.OldValue);
                return;
            }

            double clamped = Math.Max(0, Math.Min(button.ProgressMaximum, next));
            if (!Equals(clamped, button.ProgressValue))
            {
                // 不用 CoerceValueCallback：WPF 重新求值时读的是赋值原值，
                // 抬高 ProgressMaximum 会把早就越界的旧值又拉回满格
                button.SetCurrentValue(ProgressValueProperty, clamped);
                return;
            }

            button.UpdateVisual();
        }

        private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentProgressButton)d).UpdateVisual();
        }

        private static object CoerceProgressThickness(DependencyObject d, object baseValue)
        {
            // value < 1 放 NaN 过关，NaN 直接赋给 Border.Height 就是要抛的无效值
            return FluentPainting.FiniteAtLeast((double)baseValue, 1);
        }

        private static void OnProgressMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var button = (FluentProgressButton)d;
            double maximum = button.ProgressMaximum;
            if (double.IsNaN(maximum) || double.IsInfinity(maximum) || maximum <= 0)
            {
                // 总量非正会让占比失去意义，蓝本回落到 1（任何正值即满格），这里保持同值
                button.SetCurrentValue(ProgressMaximumProperty, 1.0);
                return;
            }

            double clamped = Math.Max(0, Math.Min(maximum, button.ProgressValue));
            if (!Equals(clamped, button.ProgressValue))
            {
                // 回写夹取结果，回调里会顺带重画
                button.SetCurrentValue(ProgressValueProperty, clamped);
                return;
            }

            button.UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (_progress == null)
            {
                return;
            }

            // 确定态只要设了值就画，哪怕还没进入进度态（WinformUi 同款语义）
            bool determinate = ProgressStyle == FluentProgressStyle.Continuous && ProgressValue > 0;
            _progress.Visibility = IsProgressing || determinate ? Visibility.Visible : Visibility.Collapsed;
            _progress.Height = ProgressThickness;
            _progress.CornerRadius = new CornerRadius(ProgressThickness / 2);
            _progress.SetResourceReference(
                Border.BackgroundProperty,
                Appearance == ControlAppearance.Primary ? "TextOnAccentPrimaryBrush" : "SystemAccentColorPrimaryBrush");

            double width = TrackWidth();
            if (ProgressStyle == FluentProgressStyle.Continuous)
            {
                StopGlide();
                _progress.Width = width * Fraction;
                return;
            }

            if (!IsProgressing)
            {
                // 循环态没有数值可依，没进入进度态就彻底停表
                StopGlide();
                _progress.Width = 0;
                return;
            }

            _progress.Width = width * CyclicFraction;
            StartGlide(width);
        }

        private double TrackWidth()
        {
            var host = _progress != null ? _progress.Parent as FrameworkElement : null;
            double width = host != null ? host.ActualWidth - EdgeInset * 2 : 0;
            return width < 0 ? 0 : width;
        }

        private void StartGlide(double trackWidth)
        {
            if (trackWidth <= 0)
            {
                return;
            }

            double from = -trackWidth * CyclicFraction;
            double to = trackWidth;

            // 宽度没变就别重启动画，否则每次布局都会把滑块拽回起点跳一下
            if (_glide != null && Math.Abs(_glideFrom - from) < 0.5 && Math.Abs(_glideTo - to) < 0.5)
            {
                return;
            }

            StopGlide();
            _glide = new TranslateTransform { X = from };
            _progress.RenderTransform = _glide;

            var animation = new DoubleAnimation(from, to, new Duration(TimeSpan.FromSeconds(CyclicSeconds)))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };

            _glide.BeginAnimation(TranslateTransform.XProperty, animation);
            _glideFrom = from;
            _glideTo = to;
        }

        private void StopGlide()
        {
            if (_glide != null)
            {
                _glide.BeginAnimation(TranslateTransform.XProperty, null);
                _glide = null;
            }

            if (_progress != null)
            {
                _progress.RenderTransform = null;
            }

            _glideFrom = double.NaN;
            _glideTo = double.NaN;
        }
    }
}
