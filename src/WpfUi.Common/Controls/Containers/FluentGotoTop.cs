using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentGotoTop"/> 每次激活把目标滚向哪一端，对应 WinformUi 的同名枚举。</summary>
    public enum FluentGotoTopDirection
    {
        /// <summary>向上滚（回到顶部方向）。</summary>
        Up,

        /// <summary>向下滚（滚到底部方向）。</summary>
        Down
    }

    /// <summary>
    /// 滚动跳转按钮：每次点击按 <see cref="Step"/> 的距离把目标滚动容器平滑挪动一段，
    /// <see cref="Duration"/> 为 0 时直接跳到位。对应 WinformUi 的 <c>FluentGotoTop</c>
    /// （那边派生自 <c>FluentButton</c>，用 WinForms <c>Timer</c> 逐帧推 <c>AutoScrollPosition</c> /
    /// <c>TopIndex</c> / 鼠标滚轮消息）。
    /// <para>
    /// WPF 化的属性映射：
    /// <list type="bullet">
    /// <item>蓝本的 <c>Target</c> 是「任意 Control」，靠枚举 ScrollableControl / ListBox / DataGridView /
    /// TextBox / TreeView 并混入 Win32 消息实现；WPF 里这些控件一律由 <see cref="ScrollViewer"/>
    /// （或自带 ScrollViewer 模板的 <c>ListBox</c> 等）承载滚动，故 <see cref="Target"/> 收窄为
    /// <see cref="ScrollViewer"/>，一个入口覆盖蓝本的全部分支；</item>
    /// <item>另提供附加属性 <see cref="IsGotoTopTargetProperty"/>：在 XAML 里给某个
    /// <see cref="ScrollViewer"/> 打上 <c>ui:FluentGotoTop.IsGotoTopTarget="True"</c>，
    /// 按钮在未显式设 <see cref="Target"/> 时会自动向上 / 向内查找它，退化为最近的祖先
    /// <see cref="ScrollViewer"/>，对应蓝本在设计器里拖控件连线选 <c>Target</c> 的用法；</item>
    /// <item><c>Step</c> 由设备像素改为 DIP（<see cref="double"/>），高分屏下滚动距离不再随 dpi 变化；</item>
    /// <item>滑行动画沿用蓝本的 15ms 节拍与三次缓出曲线，但计时器换成 <see cref="DispatcherTimer"/>，
    /// 位移改写 <see cref="ScrollViewer.ScrollToVerticalOffset"/>，无需再发送滚轮消息；</item>
    /// <item>蓝本 <c>Direction</c> 切换时会替换内置箭头图标（用户自定义图标保持不变），
    /// 这里靠读取 <see cref="SymbolIcon.Symbol"/> 判定「仍是内置箭头」后原地改字形，保留填充字重与字号。</item>
    /// </list>
    /// </para>
    /// <para>
    /// 样式：本类不改写 <c>DefaultStyleKey</c>，直接沿用 <see cref="FluentButton"/> 的主题样式，
    /// 因此外观、图标位、悬停与按下反馈与普通 Fluent 按钮完全一致（与库内
    /// <c>FluentProgressButton</c> 同一取舍），主题字典里无需为它另立条目。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("Click")]
    [Description("滚动跳转按钮：把目标 ScrollViewer 按步长平滑滚向顶部或底部。")]
    public class FluentGotoTop : FluentButton
    {
        /// <summary>默认单次滚动距离（DIP），与 WinformUi 的 <c>Step = 96</c> 对齐。</summary>
        public const double DefaultStep = 96;

        /// <summary>默认滑行时长（毫秒），与 WinformUi 的 <c>Duration = 220</c> 对齐。</summary>
        public const int DefaultDuration = 220;

        /// <summary>滑行节拍（毫秒），蓝本同款 15。</summary>
        public const int TickInterval = 15;

        // 附加属性检索目标容器时的访问上限，避免在超大可视树上做无界遍历
        private const int SearchBudget = 512;

        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private double _planned;
        private double _applied;
        private DateTime _started;
        private ScrollViewer _boundTarget;

        /// <summary>创建滚动跳转按钮，默认图标为向上箭头、步长 <see cref="DefaultStep"/>。</summary>
        public FluentGotoTop()
        {
            SetCurrentValue(IconProperty, SymbolRegular.ArrowUp24);
            _timer.Interval = TimeSpan.FromMilliseconds(TickInterval);
            _timer.Tick += OnTick;
            Unloaded += new RoutedEventHandler(OnGotoTopUnloaded);
        }

        /// <summary>本按钮要驱动的滚动容器；留空则自动查找（见类说明）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("要滚动的目标 ScrollViewer，留空则自动查找标记或祖先 ScrollViewer。")]
        public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
            "Target",
            typeof(ScrollViewer),
            typeof(FluentGotoTop),
            new PropertyMetadata(null));

        /// <summary>目标滚动容器，见 <see cref="TargetProperty"/>。</summary>
        public ScrollViewer Target
        {
            get { return GetValue(TargetProperty) as ScrollViewer; }
            set { SetValue(TargetProperty, value); }
        }

        /// <summary>
        /// 附加到 <see cref="ScrollViewer"/> 上的标记：按钮未显式设 <see cref="Target"/> 时，
        /// 会优先选用可视树里第一个打上本标记的滚动容器。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("标记该 ScrollViewer 为 FluentGotoTop 的默认滚动目标。")]
        public static readonly DependencyProperty IsGotoTopTargetProperty = DependencyProperty.RegisterAttached(
            "IsGotoTopTarget",
            typeof(bool),
            typeof(FluentGotoTop),
            new PropertyMetadata(false));

        /// <summary>读取某元素上的 <see cref="IsGotoTopTargetProperty"/> 标记。</summary>
        /// <param name="element">要读取标记的元素。</param>
        /// <returns>是否被标记为默认滚动目标。</returns>
        public static bool GetIsGotoTopTarget(DependencyObject element)
        {
            return (bool)element.GetValue(IsGotoTopTargetProperty);
        }

        /// <summary>写入某元素上的 <see cref="IsGotoTopTargetProperty"/> 标记。</summary>
        /// <param name="element">要写入标记的元素。</param>
        /// <param name="value">是否标记为默认滚动目标。</param>
        public static void SetIsGotoTopTarget(DependencyObject element, bool value)
        {
            element.SetValue(IsGotoTopTargetProperty, value);
        }

        /// <summary>单次激活走过的距离（DIP），小于 1 按 1 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultStep)]
        [Description("单次激活滚动的距离（DIP）。")]
        public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
            "Step",
            typeof(double),
            typeof(FluentGotoTop),
            new PropertyMetadata(DefaultStep, null, CoerceStep));

        /// <summary>单次滚动距离，见 <see cref="StepProperty"/>。</summary>
        public double Step
        {
            get { return (double)GetValue(StepProperty); }
            set { SetValue(StepProperty, value); }
        }

        /// <summary>滑行时长（毫秒），0 表示一次跳到位，负值按 0 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultDuration)]
        [Description("滑行时长（毫秒），0 表示直接跳到位。")]
        public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
            "Duration",
            typeof(int),
            typeof(FluentGotoTop),
            new PropertyMetadata(DefaultDuration, null, CoerceDuration));

        /// <summary>滑行时长，见 <see cref="DurationProperty"/>。</summary>
        public int Duration
        {
            get { return (int)GetValue(DurationProperty); }
            set { SetValue(DurationProperty, value); }
        }

        /// <summary>滚动方向；只在图标仍是内置箭头时同步换字形。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentGotoTopDirection.Up)]
        [Description("滚动方向：向上（回顶）或向下（到底）。")]
        public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
            "Direction",
            typeof(FluentGotoTopDirection),
            typeof(FluentGotoTop),
            new PropertyMetadata(FluentGotoTopDirection.Up, OnDirectionChanged));

        /// <summary>滚动方向，见 <see cref="DirectionProperty"/>。</summary>
        public FluentGotoTopDirection Direction
        {
            get { return (FluentGotoTopDirection)GetValue(DirectionProperty); }
            set { SetValue(DirectionProperty, value); }
        }

        /// <summary><see cref="IsScrolling"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        private static readonly DependencyPropertyKey IsScrollingPropertyKey = DependencyProperty.RegisterReadOnly(
            "IsScrolling",
            typeof(bool),
            typeof(FluentGotoTop),
            new PropertyMetadata(false));

        /// <summary>滑行中依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty IsScrollingProperty = IsScrollingPropertyKey.DependencyProperty;

        /// <summary>是否还有一次滑行正在跑。</summary>
        [Browsable(false)]
        public bool IsScrolling
        {
            get { return (bool)GetValue(IsScrollingProperty); }
        }

        /// <summary>
        /// 按 <see cref="Step"/> 与 <see cref="Direction"/> 滚动一次目标容器：
        /// <see cref="Duration"/> 为 0 时立刻到位，否则按三次缓出曲线滑行。
        /// 找不到目标容器时什么都不做（与蓝本一致）。
        /// </summary>
        public void PerformGoto()
        {
            ScrollViewer target = ResolveTarget();
            if (target == null)
            {
                return;
            }

            _boundTarget = target;
            StopGlide();
            _planned = Step * (Direction == FluentGotoTopDirection.Up ? -1 : 1);
            _applied = 0;
            if (Duration <= 0)
            {
                ScrollBy(_planned);
                return;
            }

            _started = DateTime.UtcNow;
            _timer.Start();
            SetValue(IsScrollingPropertyKey, true);
        }

        /// <summary>点击即滚动一次，对应蓝本在 <c>OnClick</c> 里调用 <c>PerformGoto</c>。</summary>
        protected override void OnClick()
        {
            base.OnClick();
            PerformGoto();
        }

        /// <summary>脱离可视树时中止滑行并放开目标引用，等价于蓝本在 <c>Dispose</c> 里停表。</summary>
        private void OnGotoTopUnloaded(object sender, RoutedEventArgs e)
        {
            StopGlide();
            _boundTarget = null;
        }

        private static void OnDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGotoTop button = (FluentGotoTop)d;
            button.SyncIcon();
        }

        /// <summary>图标仍是内置箭头时，把字形换成与 <see cref="Direction"/> 匹配的那一枚。</summary>
        private void SyncIcon()
        {
            SymbolIcon symbol = Icon as SymbolIcon;
            if (symbol == null)
            {
                return;
            }

            if (symbol.Symbol != SymbolRegular.ArrowUp24 && symbol.Symbol != SymbolRegular.ArrowDown24)
            {
                return;
            }

            symbol.SetCurrentValue(
                SymbolIcon.SymbolProperty,
                Direction == FluentGotoTopDirection.Up ? SymbolRegular.ArrowUp24 : SymbolRegular.ArrowDown24);
        }

        private void OnTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _started).TotalMilliseconds;
            double t = Duration <= 0 ? 1d : elapsed / Duration;
            if (t > 1d)
            {
                t = 1d;
            }

            double progress = 1d - Math.Pow(1d - t, 3d);
            double delta = _planned * progress - _applied;
            if (delta != 0)
            {
                if (!ScrollBy(delta))
                {
                    return;
                }

                _applied += delta;
            }

            if (t < 1d)
            {
                return;
            }

            double rest = _planned - _applied;
            StopGlide();
            if (rest != 0)
            {
                ScrollBy(rest);
            }
        }

        private void StopGlide()
        {
            _timer.Stop();
            _applied = 0;
            _planned = 0;
            SetValue(IsScrollingPropertyKey, false);
        }

        /// <summary>把目标容器的垂直偏移挪动 <paramref name="delta"/>；返回是否真的还能滚。</summary>
        private bool ScrollBy(double delta)
        {
            if (delta == 0)
            {
                return true;
            }

            ScrollViewer target = _boundTarget;
            if (target == null)
            {
                StopGlide();
                return false;
            }

            target.ScrollToVerticalOffset(target.VerticalOffset + delta);
            return true;
        }

        /// <summary>
        /// 目标解析顺序：显式 <see cref="Target"/> → 向上遇到的带标记
        /// <see cref="ScrollViewer"/> → 全树里第一个带标记的 <see cref="ScrollViewer"/>
        /// → 最近的祖先 <see cref="ScrollViewer"/>。
        /// </summary>
        private ScrollViewer ResolveTarget()
        {
            ScrollViewer explicitTarget = Target;
            if (explicitTarget != null)
            {
                return explicitTarget;
            }

            DependencyObject node = this;
            DependencyObject root = this;
            ScrollViewer ancestor = null;
            while (node != null)
            {
                ScrollViewer viewer = node as ScrollViewer;
                if (viewer != null)
                {
                    if (GetIsGotoTopTarget(viewer))
                    {
                        return viewer;
                    }

                    if (ancestor == null)
                    {
                        ancestor = viewer;
                    }
                }

                DependencyObject parent = NodeParent(node);
                if (parent == null)
                {
                    root = node;
                    break;
                }

                node = parent;
            }

            int budget = SearchBudget;
            ScrollViewer marked = FindMarked(root, ref budget);
            return marked != null ? marked : ancestor;
        }

        /// <summary>深度优先找被标记的滚动容器，<paramref name="budget"/> 用尽即停。</summary>
        private static ScrollViewer FindMarked(DependencyObject node, ref int budget)
        {
            if (node == null || budget <= 0)
            {
                return null;
            }

            budget--;
            ScrollViewer viewer = node as ScrollViewer;
            if (viewer != null && GetIsGotoTopTarget(viewer))
            {
                return viewer;
            }

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
            {
                ScrollViewer found = FindMarked(VisualTreeHelper.GetChild(node, i), ref budget);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static DependencyObject NodeParent(DependencyObject node)
        {
            DependencyObject visualParent = node is Visual ? VisualTreeHelper.GetParent(node) : null;
            return visualParent != null ? visualParent : LogicalTreeHelper.GetParent(node);
        }

        private static object CoerceStep(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return double.IsNaN(value) || value < 1 ? 1d : value;
        }

        private static object CoerceDuration(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 0 ? 0 : value;
        }
    }
}
