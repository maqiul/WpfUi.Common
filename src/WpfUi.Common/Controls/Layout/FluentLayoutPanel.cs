using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 布局面板的公共基类（对应 WinformUi 各布局面板共用的
    /// <c>ControlHelper.PaintFullBackground</c> + <c>Padding</c> 那一层）。
    /// <para>
    /// 它只做三件蓝本里每个面板都要重复一遍的事：
    /// <list type="number">
    /// <item><description><see cref="Padding"/>：蓝本直接取 WinForms <c>Control.Padding</c>，
    /// WPF 的 <see cref="Panel"/> 没有这个属性，这里补上一个同名依赖属性，语义一致（内容区往里缩）。</description></item>
    /// <item><description><see cref="CornerRadius"/> + 圆角表面：蓝本的 <c>PaintFullBackground</c> 铺的是
    /// 整块矩形（GDI+ 双缓冲必须先把背景填满），WPF 里矩形背景交给继承来的 <see cref="Panel.Background"/> 即可，
    /// 只有「画成圆角」这件事需要自己接管 <c>OnRender</c>，并顺手把子项裁到圆角表面之内。</description></item>
    /// <item><description>主题跟随：构造时 <c>EnsureInstalled</c> 兜底注入令牌字典，
    /// 并在 <see cref="ApplicationThemeManager.ThemeChanged"/> 时重绘。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 与蓝本的两处刻意差异，写在每个派生面板的类说明里：
    /// 蓝本把 WinForms 的 <c>AutoScroll</c> / <c>AutoScrollMinSize</c> 当作「把铺完的包围盒报给宿主」的手段，
    /// WPF 等价做法是把有限尺寸作为期望尺寸报出去、外层套 <see cref="FluentScrollViewer"/>；
    /// 蓝本的 <c>RightToLeft</c> / <c>FlowDirection</c> 映射到 WPF 的 <see cref="FrameworkElement.FlowDirection"/>。
    /// </para>
    /// <para>本类是抽象基类，不可实例化，故 <c>ToolboxItem(false)</c>。</para>
    /// </summary>
    [ToolboxItem(false)]
    [Description("Fluent 布局面板基类：内边距、圆角表面与主题跟随。")]
    public abstract class FluentLayoutPanel : Panel
    {
        /// <summary>蓝本各面板的默认项间距（DIP），对应 <c>Spacing = 6</c> / <c>Gap = 6</c>。</summary>
        public const double DefaultSpacing = 6;

        /// <summary>蓝本蜂窝面板的默认单元间距（DIP），对应 <c>Gap = 4</c>。</summary>
        public const double DefaultCellGap = 4;

        private Rect _clipBounds = Rect.Empty;
        private double _clipRadius = -1;
        private bool _themeHooked;

        /// <summary>创建布局面板：兜底注入主题令牌，并挂上换肤重绘。</summary>
        protected FluentLayoutPanel()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Loaded += delegate { HookTheme(); };
            Unloaded += delegate { UnhookTheme(); };
        }

        /// <summary>内容区内缩距离（DIP），语义等同 WinForms 的 <c>Control.Padding</c>，默认 0。分量非有限或为负按 0，超上限压到 <see cref="MaxPadding"/>。</summary>
        [Category("Fluent UI")]
        [Description("内容区内缩距离，语义等同 WinForms 的 Control.Padding。")]
        public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
            "Padding",
            typeof(Thickness),
            typeof(FluentLayoutPanel),
            new FrameworkPropertyMetadata(new Thickness(0), FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoercePadding));

        /// <summary>单侧内缩距离的上限（DIP）：两侧相加一旦溢出成无穷，面板就量不出有限尺寸。</summary>
        public const double MaxPadding = 4096;

        private static object CoercePadding(DependencyObject d, object baseValue)
        {
            var padding = (Thickness)baseValue;
            return new Thickness(ClampPadding(padding.Left), ClampPadding(padding.Top), ClampPadding(padding.Right), ClampPadding(padding.Bottom));
        }

        private static double ClampPadding(double value)
        {
            // NaN 与任何比较都是 false，「不大于 0 就归零」一并挡掉；Math.Min 顺带把正无穷压到上限
            if (!(value > 0))
            {
                return 0.0;
            }

            return Math.Min(value, MaxPadding);
        }

        /// <summary>内容区内缩距离（DIP）。</summary>
        public Thickness Padding
        {
            get { return (Thickness)GetValue(PaddingProperty); }
            set { SetValue(PaddingProperty, value); }
        }

        /// <summary>
        /// 表面圆角半径，默认全 0（直角）。为 0 时背景交给 <see cref="Panel.Background"/> 直接铺满，
        /// 大于 0 时本类接管绘制：按圆角画出 <see cref="Panel.Background"/>，并把子项裁到圆角轮廓内。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(CornerRadius), "0,0,0,0")]
        [Description("表面圆角半径；大于 0 时按圆角绘制背景并裁剪子项。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentLayoutPanel),
            new FrameworkPropertyMetadata(new CornerRadius(0), FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>表面圆角半径。</summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>
        /// 间距类依赖属性的强制回调：NaN / 负数 / 正无穷一律收成 0，
        /// 让 XAML 里写错或绑定给出脏值时面板依旧能量出有限尺寸。
        /// </summary>
        /// <param name="d">目标面板（未使用）。</param>
        /// <param name="baseValue">待写入的值。</param>
        /// <returns>收敛后的值。</returns>
        protected static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value) || double.IsPositiveInfinity(value) || value < 0)
            {
                // 装箱结果要和属性类型一致：写 0 会装箱成 Int32，属性系统随后按 double 校验并直接抛「不是有效值」
                return 0d;
            }

            return value;
        }

        /// <summary>
        /// 计数类依赖属性的强制回调：不小于 0（行数这类「0 = 自动」的量）。
        /// </summary>
        /// <param name="d">目标面板（未使用）。</param>
        /// <param name="baseValue">待写入的值。</param>
        /// <returns>非负值。</returns>
        protected static object CoerceNonNegativeInt(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 0 ? 0 : value;
        }

        /// <summary>
        /// 计数类依赖属性的强制回调：至少 1（列数、轨道数这类不能为 0 的量）。
        /// </summary>
        /// <param name="d">目标面板（未使用）。</param>
        /// <param name="baseValue">待写入的值。</param>
        /// <returns>不小于 1 的值。</returns>
        protected static object CoerceAtLeastOne(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 1 ? 1 : value;
        }

        /// <summary>
        /// 尺寸类依赖属性的强制回调：NaN 与负分量收 0，正无穷保留（让「不设尺寸」与「不设上限」仍可表达）。
        /// </summary>
        /// <param name="d">目标面板（未使用）。</param>
        /// <param name="baseValue">待写入的尺寸。</param>
        /// <returns>各分量非负的尺寸。</returns>
        protected static object CoerceNonNegativeSize(DependencyObject d, object baseValue)
        {
            Size value = (Size)baseValue;
            double width = value.Width;
            double height = value.Height;
            if (double.IsNaN(width) || width < 0)
            {
                width = 0;
            }

            if (double.IsNaN(height) || height < 0)
            {
                height = 0;
            }

            return new Size(width, height);
        }

        /// <summary>把 <see cref="Padding"/> 折进可用尺寸，得到内容区尺寸；无法约束的轴保持无穷大。</summary>
        /// <param name="available">外来约束尺寸。</param>
        /// <returns>内容区宽高（非负；未约束的轴为 <see cref="double.PositiveInfinity"/>）。</returns>
        protected Size ContentArea(Size available)
        {
            Thickness padding = Padding;
            double width = available.Width;
            double height = available.Height;
            if (!IsBounded(width))
            {
                width = double.PositiveInfinity;
            }
            else
            {
                width = Math.Max(0, width - padding.Left - padding.Right);
            }

            if (!IsBounded(height))
            {
                height = double.PositiveInfinity;
            }
            else
            {
                height = Math.Max(0, height - padding.Top - padding.Bottom);
            }

            return new Size(width, height);
        }

        /// <summary>内容区左上角（即 <see cref="Padding"/> 的 Left / Top）。</summary>
        protected Point ContentOrigin
        {
            get { return new Point(Padding.Left, Padding.Top); }
        }

        /// <summary>
        /// 量一个子项并回报其含外边距的尺寸；不可见的子项回报零尺寸（WPF 原生行为，交给调用方跳过）。
        /// </summary>
        /// <param name="child">要量的子项，允许为 null。</param>
        /// <param name="constraint">给子项的约束尺寸。</param>
        /// <returns>子项的 <see cref="UIElement.DesiredSize"/>，NaN 分量归零。</returns>
        protected static Size MeasureChild(UIElement child, Size constraint)
        {
            if (child == null)
            {
                return new Size(0, 0);
            }

            child.Measure(constraint);
            Size size = child.DesiredSize;
            if (double.IsNaN(size.Width))
            {
                size = new Size(0, size.Height);
            }

            if (double.IsNaN(size.Height))
            {
                size = new Size(size.Width, 0);
            }

            return size;
        }

        /// <summary>取子项自身的 <see cref="FrameworkElement.Margin"/>，非 FrameworkElement 时为零。</summary>
        /// <param name="child">目标子项。</param>
        /// <returns>子项外边距。</returns>
        protected static Thickness ChildMargin(UIElement child)
        {
            FrameworkElement element = child as FrameworkElement;
            if (element == null)
            {
                return new Thickness(0);
            }

            Thickness margin = element.Margin;
            if (double.IsNaN(margin.Left) || double.IsNaN(margin.Top) || double.IsNaN(margin.Right) || double.IsNaN(margin.Bottom))
            {
                return new Thickness(0);
            }

            return margin;
        }

        /// <summary>尺寸是否有限可用（既不是 NaN 也不是无穷大）。</summary>
        /// <param name="value">待判定的长度。</param>
        /// <returns>有限返回真，否则假。</returns>
        protected static bool IsBounded(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <summary>非负化：NaN 与负数一律按 0 处理，正无穷保持原值。</summary>
        /// <param name="value">待处理长度。</param>
        /// <returns>可安全参与布局的长度。</returns>
        protected static double NonNegative(double value)
        {
            if (double.IsNaN(value) || value < 0)
            {
                return 0;
            }

            return value;
        }

        /// <summary>
        /// 沿可视 / 逻辑树向上找指定类型的面板宿主；附加属性变更回调用它把失效传给父面板。
        /// </summary>
        /// <typeparam name="TOwner">要找的面板类型。</typeparam>
        /// <param name="child">起点元素。</param>
        /// <returns>最近的匹配祖先，找不到返回 null。</returns>
        internal static TOwner FindOwner<TOwner>(DependencyObject child) where TOwner : class
        {
            DependencyObject current = child;
            while (current != null)
            {
                TOwner match = current as TOwner;
                if (match != null)
                {
                    return match;
                }

                current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(current)
                    : LogicalTreeHelper.GetParent(current);
            }

            return null;
        }

        /// <summary>
        /// 圆角为 0 时把背景绘制完全交回 <see cref="Panel"/>，否则自己画一块圆角表面。
        /// 这正是蓝本 <c>OnPaintBackground</c> 的 WPF 版：WinForms 要手工铺满缓冲，WPF 只需处理圆角。
        /// </summary>
        /// <param name="drawingContext">绘制上下文。</param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            double radius = SurfaceRadius();
            if (radius <= 0)
            {
                base.OnRender(drawingContext);
                return;
            }

            Brush fill = Background;
            if (fill == null)
            {
                return;
            }

            FluentPainting.FillRoundedRect(drawingContext, fill, new Rect(0, 0, ActualWidth, ActualHeight), radius);
        }

        /// <summary>
        /// 排版结束时按圆角裁一次表面。四个角取最小值并收敛到短边一半，
        /// 与 <see cref="FluentPainting.FillRoundedRect"/> 的收敛规则保持一致，免得裁剪与填充对不上。
        /// </summary>
        /// <param name="finalSize">本次排定的面板尺寸。</param>
        protected void ApplySurfaceClip(Size finalSize)
        {
            double radius = SurfaceRadius();
            Rect bounds = new Rect(0, 0, Math.Max(0, finalSize.Width), Math.Max(0, finalSize.Height));
            if (radius <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
            {
                _clipBounds = Rect.Empty;
                _clipRadius = -1;
                if (Clip != null)
                {
                    Clip = null;
                }

                return;
            }

            if (radius > Math.Min(bounds.Width, bounds.Height) / 2)
            {
                radius = Math.Min(bounds.Width, bounds.Height) / 2;
            }

            if (_clipRadius == radius && _clipBounds == bounds)
            {
                return;
            }

            _clipRadius = radius;
            _clipBounds = bounds;
            Clip = new RectangleGeometry(bounds, radius, radius);
        }

        /// <summary>四个角里的最小半径；负数按 0 处理。</summary>
        private double SurfaceRadius()
        {
            CornerRadius corner = CornerRadius;
            double radius = Math.Min(corner.TopLeft, Math.Min(corner.TopRight, Math.Min(corner.BottomLeft, corner.BottomRight)));
            if (double.IsNaN(radius) || radius < 0)
            {
                return 0;
            }

            return radius;
        }

        /// <summary>挂接换肤事件（只挂一次，Loaded 可能重复触发）。</summary>
        private void HookTheme()
        {
            if (_themeHooked)
            {
                return;
            }

            _themeHooked = true;
            ApplicationThemeManager.ThemeChanged += OnThemeChanged;
        }

        /// <summary>摘掉换肤事件，避免控件从树上摘除后仍被静态事件持有。</summary>
        private void UnhookTheme()
        {
            if (!_themeHooked)
            {
                return;
            }

            _themeHooked = false;
            ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
        }

        /// <summary>主题切换后重绘表面；令牌画刷本身会随字典替换而更新。</summary>
        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
