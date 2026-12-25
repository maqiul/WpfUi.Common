using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentTransitioningContentControl"/> 换页时播放的动画，
    /// 对应 WinformUi 的同名枚举 <c>FluentContentTransition</c>。
    /// </summary>
    public enum FluentContentTransition
    {
        /// <summary>不动画，直接换页。</summary>
        None,

        /// <summary>新页淡入，旧页淡出（合成后等价于两页交叉溶解）。</summary>
        Fade,

        /// <summary>页面向左行进：新页自右侧入场。</summary>
        SlideLeft,

        /// <summary>页面向右行进：新页自左侧入场。</summary>
        SlideRight,

        /// <summary>页面向上行进：新页自下方入场。</summary>
        SlideUp,

        /// <summary>页面向下行进：新页自上方入场。</summary>
        SlideDown
    }

    /// <summary>
    /// 单页内容宿主：换页时不硬切，而是播一段 <see cref="Transition"/> 指定的动画。
    /// 对应 WinformUi 的 <c>FluentTransitioningContentControl</c>（参考实现里的 transitioning content control）。
    /// <para>
    /// WPF 化的取舍：蓝本是个 <c>Panel</c>，靠 <c>Controls.Add</c> 把两页叠在一起，
    /// 淡入淡出还得先把两页各截一张位图（GDI+ 无法让子窗口互相合成），滑动则逐帧改 <c>Bounds</c>；
    /// 这里直接派生自 <see cref="ContentControl"/>，<c>Show(Control)</c> 退化成了 <see cref="ContentControl.Content"/>
    /// 赋值（<see cref="Show(object)"/> 只是给了一层同名外壳），换页动画交给 <see cref="Storyboard"/>
    /// 作用于模板里的 <c>PART_ContentPresenter</c>——WPF 的可视元素本来就能被动画驱动，不需要位图快照，
    /// 因此也没有那层内部 overlay 控件。代价是旧页不再「同时」参与动画：淡出由新页的淡入承担，
    /// 滑动只移动入场的那一页（这正是 wpfui / WinUI 的 TransitioningContentControl 的做法）。
    /// </para>
    /// <para>
    /// 没有动画计时器：时长由 Storyboard 自己走完，控件从可视树摘掉时会立即收尾（旧动画清掉、
    /// <c>TransitionCompleted</c> 补发），不会留下半透明的内容。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Content")]
    [TemplatePart(Name = FluentTransitioningContentControl.PartContentPresenter, Type = typeof(ContentPresenter))]
    [Description("Fluent 换页内容宿主，Content 变化时淡入或滑入。")]
    public class FluentTransitioningContentControl : ContentControl
    {
        /// <summary>内容呈现器的模板部件名。</summary>
        public const string PartContentPresenter = "PART_ContentPresenter";

        /// <summary>滑动动画作用的属性路径：呈现器自带的那块平移画板的横向偏移。</summary>
        private const string SlideXPath = "(UIElement.RenderTransform).(TranslateTransform.X)";

        /// <summary>滑动动画作用的属性路径：呈现器自带的那块平移画板的纵向偏移。</summary>
        private const string SlideYPath = "(UIElement.RenderTransform).(TranslateTransform.Y)";

        /// <summary>默认换页时长（毫秒），与蓝本一致。</summary>
        public const int DefaultDuration = 260;

        /// <summary>换页时长下限，0 表示直接切页。</summary>
        public const int MinimumDuration = 0;

        private ContentPresenter _presenter;
        private Storyboard _storyboard;
        private bool _transitioning;

        static FluentTransitioningContentControl()
        {
            FluentContainerDefaults.Apply(typeof(FluentTransitioningContentControl));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTransitioningContentControl),
                new FrameworkPropertyMetadata(typeof(FluentTransitioningContentControl)));
        }

        /// <summary>创建换页内容宿主。</summary>
        public FluentTransitioningContentControl()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SizeChanged += delegate
            {
                if (IsTransitioning)
                {
                    // 动画的位移是按入场时的边长算的，中途改尺寸就立刻收尾，免得页面停在半路
                    CompleteTransition();
                }
            };
            Unloaded += delegate
            {
                if (IsTransitioning)
                {
                    CompleteTransition();
                }
            };
        }

        /// <summary>一次换页动画开始播放时触发，对应蓝本的 <c>TransitionStarted</c>。</summary>
        [Category("Fluent UI")]
        [Description("换页动画开始时触发。")]
        public event EventHandler TransitionStarted;

        /// <summary>换页动画播完（或被直接收尾）时触发，对应蓝本的 <c>TransitionCompleted</c>。</summary>
        [Category("Fluent UI")]
        [Description("换页动画结束时触发。")]
        public event EventHandler TransitionCompleted;

        /// <summary>换页时播放哪种动画，默认淡入。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentContentTransition.Fade)]
        [Description("换页时播放的动画类型。")]
        public static readonly DependencyProperty TransitionProperty = DependencyProperty.Register(
            "Transition",
            typeof(FluentContentTransition),
            typeof(FluentTransitioningContentControl),
            new PropertyMetadata(FluentContentTransition.Fade));

        /// <summary>换页动画类型，见 <see cref="TransitionProperty"/>。</summary>
        public FluentContentTransition Transition
        {
            get { return (FluentContentTransition)GetValue(TransitionProperty); }
            set { SetValue(TransitionProperty, value); }
        }

        /// <summary>换页动画时长（毫秒），0 表示直接切页；负值按 0 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultDuration)]
        [Description("换页动画时长（毫秒），0 表示不动画。")]
        public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
            "Duration",
            typeof(int),
            typeof(FluentTransitioningContentControl),
            new PropertyMetadata(DefaultDuration, null, CoerceDuration));

        /// <summary>换页动画时长（毫秒），见 <see cref="DurationProperty"/>。</summary>
        public int Duration
        {
            get { return (int)GetValue(DurationProperty); }
            set { SetValue(DurationProperty, value); }
        }

        /// <summary><see cref="IsTransitioning"/> 的只读依赖属性标识。</summary>
        public static readonly DependencyPropertyKey IsTransitioningPropertyKey = DependencyProperty.RegisterReadOnly(
            "IsTransitioning",
            typeof(bool),
            typeof(FluentTransitioningContentControl),
            new PropertyMetadata(false));

        /// <summary>是否正在换页的依赖属性标识。</summary>
        public static readonly DependencyProperty IsTransitioningProperty = IsTransitioningPropertyKey.DependencyProperty;

        /// <summary>是否有一段换页动画正在播放，对应蓝本的 <c>IsTransitioning</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsTransitioning
        {
            get { return (bool)GetValue(IsTransitioningProperty); }
        }

        /// <summary>
        /// 蓝本 <c>Show(Control page)</c> 的等价写法：给 <see cref="ContentControl.Content"/> 赋值即可，
        /// 这里保留同名方法只是为了让移植代码读起来一一对应。
        /// </summary>
        /// <param name="page">要显示的那一页，可以是任意内容对象或 <see cref="UIElement"/>。</param>
        public void Show(object page)
        {
            Content = page;
        }

        /// <summary>模板套上时抓住内容呈现器；抓不到就把动画挂到控件自身，保证不空转。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _presenter = GetTemplateChild(PartContentPresenter) as ContentPresenter;
        }

        /// <summary>内容变化即换页：可动画的条件是模板已就位、已加载、且 <see cref="Transition"/> / <see cref="Duration"/> 允许。</summary>
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            base.OnContentChanged(oldContent, newContent);
            if (ReferenceEquals(oldContent, newContent))
            {
                return;
            }

            if (IsTransitioning)
            {
                CompleteTransition();
            }

            if (!CanAnimate || newContent == null)
            {
                RaiseTransitionCompleted();
                return;
            }

            StartTransition();
        }

        private bool CanAnimate
        {
            get { return IsLoaded && IsVisible && _presenter != null && Duration > 0 && Transition != FluentContentTransition.None; }
        }

        /// <summary>把入场动画挂到内容呈现器上：淡入 + 按方向自对侧平移到位。</summary>
        private void StartTransition()
        {
            EnsureTransform(_presenter);

            Storyboard storyboard = new Storyboard();
            TimeSpan duration = TimeSpan.FromMilliseconds(Duration);
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            DoubleAnimation fade = new DoubleAnimation(0d, 1d, duration) { EasingFunction = ease };
            Storyboard.SetTarget(fade, _presenter);
            Storyboard.SetTargetProperty(fade, new PropertyPath(UIElement.OpacityProperty));
            storyboard.Children.Add(fade);

            double offsetX = HorizontalOffset();
            double offsetY = VerticalOffset();
            if (offsetX != 0)
            {
                DoubleAnimation shift = new DoubleAnimation(offsetX * ActualWidth, 0d, duration) { EasingFunction = ease };
                Storyboard.SetTarget(shift, _presenter);
                Storyboard.SetTargetProperty(shift, new PropertyPath(SlideXPath));
                storyboard.Children.Add(shift);
            }

            if (offsetY != 0)
            {
                DoubleAnimation shift = new DoubleAnimation(offsetY * ActualHeight, 0d, duration) { EasingFunction = ease };
                Storyboard.SetTarget(shift, _presenter);
                Storyboard.SetTargetProperty(shift, new PropertyPath(SlideYPath));
                storyboard.Children.Add(shift);
            }

            storyboard.Completed += delegate { CompleteTransition(); };

            _transitioning = true;
            SetValue(IsTransitioningPropertyKey, true);

            // Compose：连续换页时新动画从旧动画的当前值接着走，页面不会先弹回原点
            storyboard.Begin(_presenter, HandoffBehavior.Compose, true);
            _storyboard = storyboard;
            RaiseTransitionStarted();
        }

        /// <summary>立刻把换页动画收尾：清掉动画残留值，恢复不透明与零位移，并补发完成事件。</summary>
        private void CompleteTransition()
        {
            if (_presenter != null)
            {
                if (_storyboard != null)
                {
                    Storyboard running = _storyboard;
                    _storyboard = null;
                    running.Stop(_presenter);
                }

                _presenter.BeginAnimation(UIElement.OpacityProperty, null);
                TranslateTransform transform = _presenter.RenderTransform as TranslateTransform;
                if (transform != null)
                {
                    transform.BeginAnimation(TranslateTransform.XProperty, null);
                    transform.BeginAnimation(TranslateTransform.YProperty, null);
                    transform.X = 0;
                    transform.Y = 0;
                }
            }

            if (!_transitioning)
            {
                return;
            }

            _transitioning = false;
            SetValue(IsTransitioningPropertyKey, false);
            RaiseTransitionCompleted();
        }

        /// <summary>内容呈现器需要一块可平移的画板，模板没给就补一块。</summary>
        private static void EnsureTransform(ContentPresenter presenter)
        {
            if (presenter.RenderTransform is TranslateTransform)
            {
                return;
            }

            presenter.RenderTransform = new TranslateTransform();
        }

        /// <summary>入场页在水平方向的出发位置（以控件宽度为单位），非横向滑动为 0。</summary>
        private double HorizontalOffset()
        {
            if (Transition == FluentContentTransition.SlideLeft)
            {
                return 1d;
            }

            return Transition == FluentContentTransition.SlideRight ? -1d : 0d;
        }

        /// <summary>入场页在垂直方向的出发位置（以控件高度为单位），非纵向滑动为 0。</summary>
        private double VerticalOffset()
        {
            if (Transition == FluentContentTransition.SlideUp)
            {
                return 1d;
            }

            return Transition == FluentContentTransition.SlideDown ? -1d : 0d;
        }

        private static object CoerceDuration(DependencyObject d, object baseValue)
        {
            return Math.Max(MinimumDuration, (int)baseValue);
        }

        private void RaiseTransitionStarted()
        {
            EventHandler handler = TransitionStarted;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void RaiseTransitionCompleted()
        {
            EventHandler handler = TransitionCompleted;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
