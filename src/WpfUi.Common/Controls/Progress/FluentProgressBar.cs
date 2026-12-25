using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 进度条：4px 高的圆角轨道 + 强调色进度块，确定态按比例填充、不确定态一段滑块循环扫过。
    /// 对应 WinformUi 的 <c>FluentProgressBar</c>；范围属性直接继承 WPF 的 <see cref="RangeBase"/>，
    /// 因此 <c>Value</c> 的夹取与 <c>ValueChanged</c> 都是原生行为。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 进度条，IsIndeterminate=True 时改为循环扫动的不定进度。")]
    [TemplatePart(Name = "PART_Track", Type = typeof(FrameworkElement))]
    [TemplatePart(Name = "PART_Indicator", Type = typeof(FrameworkElement))]
    public class FluentProgressBar : RangeBase
    {
        /// <summary>轨道高度（WinformUi 同款 4）。</summary>
        public const double TrackHeight = 4;

        /// <summary>不确定态滑块占轨道长度的比例。</summary>
        public const double IndeterminateFraction = 0.35;

        /// <summary>不确定态一次扫过的时长（秒）。</summary>
        public const double IndeterminateSeconds = 1.2;

        private FrameworkElement _track;
        private FrameworkElement _indicator;
        private TranslateTransform _glide;
        private double _glideFrom = double.NaN;
        private double _glideTo = double.NaN;

        static FluentProgressBar()
        {
            FluentContainerDefaults.Apply(typeof(FluentProgressBar));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentProgressBar), new FrameworkPropertyMetadata(typeof(FluentProgressBar)));

            // RangeBase 默认 0~1（滑条用的），进度条要跟 WinformUi 一样是百分比刻度；
            // 只换默认值，夹取回调由元数据合并沿用基类的
            MaximumProperty.OverrideMetadata(typeof(FluentProgressBar), new FrameworkPropertyMetadata(100.0, OnRangeChanged));
            MinimumProperty.OverrideMetadata(typeof(FluentProgressBar), new FrameworkPropertyMetadata(0.0, OnRangeChanged));
        }

        public FluentProgressBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            ValueChanged += delegate { RefreshGeometry(); };
            SizeChanged += delegate { RefreshGeometry(); };
        }

        /// <summary>是否为不确定态；关掉后进度块回到按 <see cref="RangeBase.Value"/> 填充。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty IsIndeterminateProperty = DependencyProperty.Register(
            "IsIndeterminate",
            typeof(bool),
            typeof(FluentProgressBar),
            new PropertyMetadata(false, OnIsIndeterminateChanged));

        public bool IsIndeterminate
        {
            get { return (bool)GetValue(IsIndeterminateProperty); }
            set { SetValue(IsIndeterminateProperty, value); }
        }

        /// <summary>当前值在 <c>Minimum..Maximum</c> 中的占比（0~1），范围非法时按 0 处理。</summary>
        [Browsable(false)]
        public double Fraction
        {
            get
            {
                double range = Maximum - Minimum;
                if (range <= 0)
                {
                    return 0;
                }

                double value = (Value - Minimum) / range;
                return value < 0 ? 0 : (value > 1 ? 1 : value);
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _track = GetTemplateChild("PART_Track") as FrameworkElement;
            _indicator = GetTemplateChild("PART_Indicator") as FrameworkElement;
            RefreshGeometry();
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentProgressBar)d).RefreshGeometry();
        }

        private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentProgressBar)d).RefreshGeometry();
        }

        /// <summary>
        /// 轨道与滑块都是普通 Border，宽度只能在这里按占比下发；
        /// 放在代码里而不是加转换器，是因为模板要同时服务确定态与扫动滑块两种宽度。
        /// </summary>
        private void RefreshGeometry()
        {
            if (_indicator == null)
            {
                return;
            }

            double width = _track != null && _track.ActualWidth > 0 ? _track.ActualWidth : ActualWidth;

            if (IsIndeterminate)
            {
                _indicator.Width = width * IndeterminateFraction;
                StartGlide(width);
                return;
            }

            StopGlide();
            _indicator.Width = width * Fraction;
        }

        private void StartGlide(double trackWidth)
        {
            if (trackWidth <= 0)
            {
                return;
            }

            double from = -trackWidth * IndeterminateFraction;
            double to = trackWidth;

            // 尺寸没变就别重启，否则每次布局都会把滑块拽回起点跳一下
            if (_glide != null && Math.Abs(_glideFrom - from) < 0.5 && Math.Abs(_glideTo - to) < 0.5)
            {
                return;
            }

            StopGlide();
            _glide = new TranslateTransform { X = from };
            _indicator.RenderTransform = _glide;

            var animation = new DoubleAnimation(from, to, new Duration(TimeSpan.FromSeconds(IndeterminateSeconds)))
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

            if (_indicator != null)
            {
                _indicator.RenderTransform = null;
            }

            _glideFrom = double.NaN;
            _glideTo = double.NaN;
        }
    }
}
