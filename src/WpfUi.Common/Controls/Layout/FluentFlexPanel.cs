using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentFlexPanel"/> 的主轴方向，对应 WinformUi 的 <c>FluentFlexDirection</c>。
    /// </summary>
    public enum FluentFlexDirection
    {
        /// <summary>子项自左向右排。</summary>
        Row,

        /// <summary>子项自上向下排。</summary>
        Column,

        /// <summary>子项自右向左排（顺序反转，不是文字镜像）。</summary>
        RowReverse,

        /// <summary>子项自下向上排（顺序反转）。</summary>
        ColumnReverse
    }

    /// <summary>
    /// <see cref="FluentFlexPanel"/> 沿主轴如何分配剩余空间，对应 WinformUi 的 <c>FluentFlexJustify</c>。
    /// </summary>
    public enum FluentFlexJustify
    {
        /// <summary>子项贴起点，剩余空间留在末端。</summary>
        Start,

        /// <summary>子项居中，剩余空间前后各一半。</summary>
        Center,

        /// <summary>子项贴末端，剩余空间留在起点。</summary>
        End,

        /// <summary>剩余空间全部加在子项之间，两端不留。</summary>
        SpaceBetween,

        /// <summary>剩余空间环绕每个子项，两端各留半格。</summary>
        SpaceAround,

        /// <summary>剩余空间均分成同样多的间隙，两端各算一份。</summary>
        SpaceEvenly
    }

    /// <summary>
    /// <see cref="FluentFlexPanel"/> 在交叉轴上如何放置子项，对应 WinformUi 的 <c>FluentFlexAlign</c>。
    /// </summary>
    public enum FluentFlexAlign
    {
        /// <summary>贴本行起点一侧。</summary>
        Start,

        /// <summary>在本行内居中。</summary>
        Center,

        /// <summary>贴本行末端一侧。</summary>
        End,

        /// <summary>撑满本行的厚度。</summary>
        Stretch
    }

    /// <summary>
    /// Flexbox 面板：子项沿一条主轴流动、必要时折行，剩余空间按规则而非坐标分配，
    /// 对应 WinformUi 的 <c>FluentFlexPanel</c>（那边在 <c>OnLayout</c> 里手写分行与 <c>Place</c>）。
    /// 工具栏、芯片行、卡片头这类「宽度由内容决定而不是由设计器决定」的场合就用它。
    /// <para>
    /// 蓝本映射与取舍：
    /// <list type="bullet">
    /// <item><description>蓝本的 <c>ChildSizes</c>（记住子项设计尺寸、免得把上一次排版结果当成偏好）
    /// 在 WPF 里不需要：Measure 拿到的 <see cref="UIElement.DesiredSize"/> 就是子项自身的意愿尺寸，
    /// 排版结果不会回写进子项属性。</description></item>
    /// <item><description>蓝本对 <c>AutoSize</c> 子项「只定位不定尺寸」的特判，换成 WPF 原生机制：
    /// <see cref="AlignItems"/> 为 <see cref="FluentFlexAlign.Stretch"/> 时把整行厚度的矩形交给子项，
    /// 子项自己的 <c>HorizontalAlignment</c> / <c>VerticalAlignment</c> 决定它是撑满还是保持自然尺寸。</description></item>
    /// <item><description><c>Padding</c> 由 <see cref="FluentLayoutPanel.Padding"/> 提供；
    /// <c>AutoScroll</c> + <c>AutoScrollMinSize</c> 换成「回报有限的期望尺寸 + 外层套
    /// <see cref="FluentScrollViewer"/>」；<c>RightToLeft</c> 交给
    /// <see cref="FrameworkElement.FlowDirection"/>（布局系统自动镜像整棵子树）。</description></item>
    /// <item><description>折行时主轴按可用长度量子项（换行文本能量出真实高度），
    /// 不折行且主轴无约束时放开主轴取自然尺寸，因此永不回报无穷大期望尺寸。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 蓝本之外补两个附加属性把 flex 真正补齐：<see cref="ItemGrowProperty"/>（子项分主轴剩余空间的权重，
    /// 对应 CSS 的 <c>flex-grow</c>）与 <see cref="ItemBasisProperty"/>（子项主轴基准尺寸，对应 <c>flex-basis</c>）。
    /// 交叉轴的单子项例外直接用 WPF 自身的对齐属性，不再造一个 <c>align-self</c>。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent Flexbox 面板，按主轴流动、折行并分配剩余空间。")]
    public class FluentFlexPanel : FluentLayoutPanel
    {
        /// <summary>主轴方向，默认 <see cref="FluentFlexDirection.Row"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentFlexDirection.Row)]
        [Description("子项流动的主轴方向。")]
        public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
            "Direction",
            typeof(FluentFlexDirection),
            typeof(FluentFlexPanel),
            new FrameworkPropertyMetadata(FluentFlexDirection.Row, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>子项流动的主轴方向。</summary>
        public FluentFlexDirection Direction
        {
            get { return (FluentFlexDirection)GetValue(DirectionProperty); }
            set { SetValue(DirectionProperty, value); }
        }

        /// <summary>主轴用完时是否起第二行，默认 false（与蓝本一致）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("主轴用完时是否起第二行。")]
        public static readonly DependencyProperty WrapProperty = DependencyProperty.Register(
            "Wrap",
            typeof(bool),
            typeof(FluentFlexPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>主轴用完时是否起第二行。</summary>
        public bool Wrap
        {
            get { return (bool)GetValue(WrapProperty); }
            set { SetValue(WrapProperty, value); }
        }

        /// <summary>主轴剩余空间的分配方式，默认 <see cref="FluentFlexJustify.Start"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentFlexJustify.Start)]
        [Description("剩余空间沿主轴的分配方式。")]
        public static readonly DependencyProperty JustifyContentProperty = DependencyProperty.Register(
            "JustifyContent",
            typeof(FluentFlexJustify),
            typeof(FluentFlexPanel),
            new FrameworkPropertyMetadata(FluentFlexJustify.Start, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>剩余空间沿主轴的分配方式。</summary>
        public FluentFlexJustify JustifyContent
        {
            get { return (FluentFlexJustify)GetValue(JustifyContentProperty); }
            set { SetValue(JustifyContentProperty, value); }
        }

        /// <summary>交叉轴上的对齐方式，默认 <see cref="FluentFlexAlign.Stretch"/>（与蓝本一致）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentFlexAlign.Stretch)]
        [Description("子项在交叉轴上的对齐方式。")]
        public static readonly DependencyProperty AlignItemsProperty = DependencyProperty.Register(
            "AlignItems",
            typeof(FluentFlexAlign),
            typeof(FluentFlexPanel),
            new FrameworkPropertyMetadata(FluentFlexAlign.Stretch, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>子项在交叉轴上的对齐方式。</summary>
        public FluentFlexAlign AlignItems
        {
            get { return (FluentFlexAlign)GetValue(AlignItemsProperty); }
            set { SetValue(AlignItemsProperty, value); }
        }

        /// <summary>子项之间以及折行后行与行之间的空隙（DIP），默认 <see cref="FluentLayoutPanel.DefaultSpacing"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultSpacing)]
        [Description("子项之间与行与行之间的空隙。")]
        public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
            "Spacing",
            typeof(double),
            typeof(FluentFlexPanel),
            new FrameworkPropertyMetadata(DefaultSpacing, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>子项之间以及行与行之间的空隙。</summary>
        public double Spacing
        {
            get { return (double)GetValue(SpacingProperty); }
            set { SetValue(SpacingProperty, value); }
        }

        /// <summary>
        /// 子项分主轴剩余空间的权重（蓝本没有的补项，对应 CSS <c>flex-grow</c>）：
        /// 大于 0 时该行先按权重吃满剩余空间，剩下的才交给 <see cref="JustifyContent"/>；
        /// 同一行权重之和小于 1 时按「权重 × 剩余空间」直接给，不做归一化。
        /// XAML 用法：<c>&lt;Button ui:FluentFlexPanel.ItemGrow="1"/&gt;</c>。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(double), "0")]
        [Description("子项分主轴剩余空间的权重，0 表示不参与分配。")]
        public static readonly DependencyProperty ItemGrowProperty = DependencyProperty.RegisterAttached(
            "ItemGrow",
            typeof(double),
            typeof(FluentFlexPanel),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnItemLayoutChanged));

        /// <summary>读取子项的主轴增长权重。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>增长权重。</returns>
        public static double GetItemGrow(DependencyObject element)
        {
            return (double)element.GetValue(ItemGrowProperty);
        }

        /// <summary>设置子项的主轴增长权重；负值在排版时按 0 处理。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">增长权重。</param>
        public static void SetItemGrow(DependencyObject element, double value)
        {
            element.SetValue(ItemGrowProperty, value);
        }

        /// <summary>
        /// 子项主轴基准尺寸（DIP，蓝本没有的补项，对应 CSS <c>flex-basis</c>）：
        /// 默认 <see cref="double.NaN"/> 表示「自动」，取子项量出来的尺寸；给了有限值就以它为主轴尺寸。
        /// XAML 用法：<c>&lt;TextBox ui:FluentFlexPanel.ItemBasis="160"/&gt;</c>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("子项主轴基准尺寸，保持 NaN 表示按自然尺寸。")]
        public static readonly DependencyProperty ItemBasisProperty = DependencyProperty.RegisterAttached(
            "ItemBasis",
            typeof(double),
            typeof(FluentFlexPanel),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure, OnItemLayoutChanged));

        /// <summary>读取子项的主轴基准尺寸。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>基准尺寸，<see cref="double.NaN"/> 表示自动。</returns>
        public static double GetItemBasis(DependencyObject element)
        {
            return (double)element.GetValue(ItemBasisProperty);
        }

        /// <summary>设置子项的主轴基准尺寸。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">基准尺寸，<see cref="double.NaN"/> 表示自动。</param>
        public static void SetItemBasis(DependencyObject element, double value)
        {
            element.SetValue(ItemBasisProperty, value);
        }

        /// <summary>子项沿主轴的自然尺寸（已套用 <see cref="ItemBasisProperty"/>），Measure 阶段写入。</summary>
        private readonly List<double> _mains = new List<double>();

        /// <summary>子项沿交叉轴的自然尺寸，Measure 阶段写入。</summary>
        private readonly List<double> _crosses = new List<double>();

        /// <summary>子项增长权重的缓存，避免排版中途再读附加属性。</summary>
        private readonly List<double> _grow = new List<double>();

        /// <summary>与子项下标一一对应的摆放矩形（内容区坐标），由 <see cref="Layout"/> 回填。</summary>
        private readonly List<Rect> _rects = new List<Rect>();

        /// <summary>各行沿主轴最远端的记录值，<see cref="Layout"/> 的局部累加量。</summary>
        private double _mainFar;

        /// <summary>量取子项尺寸后按当前规则试排一次，回报有限的期望尺寸。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(availableSize);
            bool horizontal = Direction == FluentFlexDirection.Row || Direction == FluentFlexDirection.RowReverse;
            bool wraps = Wrap;

            // 折行时按可用长度量，换行文本才能得到真实高度；不折行则放开主轴让子项报自然尺寸
            Size constraint = horizontal
                ? new Size(wraps && IsBounded(area.Width) ? area.Width : double.PositiveInfinity, area.Height)
                : new Size(area.Width, wraps && IsBounded(area.Height) ? area.Height : double.PositiveInfinity);

            _mains.Clear();
            _crosses.Clear();
            _grow.Clear();
            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                Size size = MeasureChild(child, constraint);
                double main = horizontal ? size.Width : size.Height;
                double cross = horizontal ? size.Height : size.Width;
                double basis = GetItemBasis(child);
                if (IsBounded(basis))
                {
                    main = Math.Max(0, basis);
                }

                _mains.Add(main);
                _crosses.Add(cross);
                _grow.Add(Math.Max(0, GetItemGrow(child)));
            }

            ResetRects(children.Count);
            Size used = Layout(area);
            return new Size(
                NonNegative(used.Width) + Padding.Left + Padding.Right,
                NonNegative(used.Height) + Padding.Top + Padding.Bottom);
        }

        /// <summary>按最终尺寸重排一次再摆放；子项尺寸沿用 Measure 结果，不做二次测量。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(finalSize);
            Point origin = ContentOrigin;

            ResetRects(children.Count);
            Layout(area);

            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];

                // 折叠子项量出来就是 0×0，摆成零矩形自然不占位；Hidden 子项仍须占位，
                // 故不能按 IsVisible 跳过，只在矩形表缺项时兜底
                if (i >= _rects.Count)
                {
                    child.Arrange(new Rect(origin.X, origin.Y, 0, 0));
                    continue;
                }

                Rect rect = _rects[i];
                child.Arrange(new Rect(origin.X + rect.X, origin.Y + rect.Y, rect.Width, rect.Height));
            }

            ApplySurfaceClip(finalSize);
            return finalSize;
        }

        /// <summary>
        /// 分行 + 分配剩余空间 + 逐行摆放，判定逐条对齐蓝本的 <c>Arrange</c> / <c>BuildLines</c> / <c>Place</c>。
        /// 主轴无约束时以「内容实际长度」作为反向排列的镜像基准，因此 <c>RowReverse</c> 在自适应宿主里也成立。
        /// </summary>
        /// <param name="area">内容区尺寸（未计内边距）。</param>
        /// <returns>实际占用的宽高，恒为有限值。</returns>
        private Size Layout(Size area)
        {
            bool horizontal = Direction == FluentFlexDirection.Row || Direction == FluentFlexDirection.RowReverse;
            bool reversed = Direction == FluentFlexDirection.RowReverse || Direction == FluentFlexDirection.ColumnReverse;
            double spacing = Math.Max(0, Spacing);
            double mainAvailable = horizontal ? area.Width : area.Height;
            double crossAvailable = horizontal ? area.Height : area.Width;
            bool mainBounded = IsBounded(mainAvailable);

            List<List<int>> lines = BuildLines(mainBounded ? mainAvailable : double.PositiveInfinity, spacing);
            if (lines.Count == 0)
            {
                return new Size(0, 0);
            }

            // Stretch：把交叉轴可用长度均分给各行，行厚不小于内容本身（蓝本的 share 同款算法）
            double share = 0;
            if (AlignItems == FluentFlexAlign.Stretch && IsBounded(crossAvailable))
            {
                double slack = Math.Max(0, crossAvailable - spacing * (lines.Count - 1));
                share = slack / lines.Count;
            }

            double crossUsed = 0;
            _mainFar = 0;
            for (int line = 0; line < lines.Count; line++)
            {
                List<int> indexes = lines[line];
                double thickness = 0;
                for (int i = 0; i < indexes.Count; i++)
                {
                    thickness = Math.Max(thickness, _crosses[indexes[i]]);
                }

                double lineThickness = AlignItems == FluentFlexAlign.Stretch ? Math.Max(thickness, share) : thickness;
                Place(indexes, mainBounded ? mainAvailable : double.PositiveInfinity, lineThickness, crossUsed, spacing, horizontal, reversed);
                crossUsed += lineThickness + spacing;
            }

            double totalCross = Math.Max(0, crossUsed - spacing);
            return horizontal
                ? new Size(Math.Max(0, _mainFar), totalCross)
                : new Size(totalCross, Math.Max(0, _mainFar));
        }

        /// <summary>按蓝本 <c>BuildLines</c> 的规则分组：放不下才换行，单项再宽也独占一行往下走。</summary>
        private List<List<int>> BuildLines(double available, double spacing)
        {
            List<List<int>> lines = new List<List<int>>();
            List<int> current = new List<int>();
            double used = 0;
            for (int i = 0; i < _mains.Count; i++)
            {
                double added = current.Count == 0 ? _mains[i] : _mains[i] + spacing;
                if (Wrap && current.Count > 0 && used + added > available)
                {
                    lines.Add(current);
                    current = new List<int>();
                    used = 0;
                    added = _mains[i];
                }

                current.Add(i);
                used += added;
            }

            if (current.Count > 0)
            {
                lines.Add(current);
            }

            return lines;
        }

        /// <summary>
        /// 摆一行：先按 <see cref="ItemGrowProperty"/> 吃掉剩余空间，剩下的空隙交给
        /// <see cref="JustifyContent"/> 折成「起点头寸 + 项间距」，最后按交叉轴对齐写回矩形。
        /// </summary>
        private void Place(
            List<int> indexes,
            double available,
            double thickness,
            double crossUsed,
            double spacing,
            bool horizontal,
            bool reversed)
        {
            int count = indexes.Count;
            double content = 0;
            double growTotal = 0;
            for (int i = 0; i < count; i++)
            {
                int index = indexes[i];
                content += _mains[index];
                growTotal += _grow[index];
            }

            int gaps = Math.Max(0, count - 1);
            content += spacing * gaps;
            bool bounded = IsBounded(available);
            double extra = bounded ? Math.Max(0, available - content) : 0;

            double[] sizes = new double[count];
            for (int i = 0; i < count; i++)
            {
                sizes[i] = _mains[indexes[i]];
            }

            if (growTotal > 0 && extra > 0)
            {
                double factor = extra / growTotal;
                for (int i = 0; i < count; i++)
                {
                    if (_grow[indexes[i]] <= 0)
                    {
                        continue;
                    }

                    double granted = _grow[indexes[i]] * factor;
                    sizes[i] += granted;
                    content += granted;
                }

                extra = Math.Max(0, available - content);
            }

            double lead;
            double stride;
            switch (JustifyContent)
            {
                case FluentFlexJustify.Center:
                    lead = extra / 2;
                    stride = spacing;
                    break;
                case FluentFlexJustify.End:
                    lead = extra;
                    stride = spacing;
                    break;
                case FluentFlexJustify.SpaceBetween:
                    lead = 0;
                    stride = spacing + (gaps > 0 ? extra / gaps : 0);
                    break;
                case FluentFlexJustify.SpaceAround:
                    lead = gaps > 0 ? extra / (count * 2) : extra / 2;
                    stride = spacing + (gaps > 0 ? extra / count : 0);
                    break;
                case FluentFlexJustify.SpaceEvenly:
                    lead = count > 0 ? extra / (count + 1) : 0;
                    stride = spacing + (count > 0 ? extra / (count + 1) : 0);
                    break;
                default:
                    lead = 0;
                    stride = spacing;
                    break;
            }

            double mirrorBase = bounded ? available : content;
            double cursor = lead;
            FluentFlexAlign items = AlignItems;
            for (int i = 0; i < count; i++)
            {
                int index = indexes[i];
                double along = sizes[i];
                double across = items == FluentFlexAlign.Stretch ? thickness : _crosses[index];
                double crossOffset = crossUsed;
                if (items == FluentFlexAlign.Center)
                {
                    crossOffset += Math.Max(0, thickness - across) / 2;
                }
                else if (items == FluentFlexAlign.End)
                {
                    crossOffset += Math.Max(0, thickness - across);
                }

                double first = cursor;
                if (reversed)
                {
                    // 镜像：集合里靠前的项排在最远端（蓝本用 ClientSize 收边，这里用可用长度或内容长度）
                    first = Math.Max(0, mirrorBase - cursor - along);
                }

                double x = horizontal ? first : crossOffset;
                double y = horizontal ? crossOffset : first;
                _rects[index] = new Rect(x, y, along, across);
                _mainFar = Math.Max(_mainFar, cursor + along);
                cursor += along + stride;
            }
        }

        /// <summary>把矩形表重置成与子项数等长的零矩形，供 <see cref="Place"/> 按下标写回。</summary>
        private void ResetRects(int count)
        {
            _rects.Clear();
            for (int i = 0; i < count; i++)
            {
                _rects.Add(new Rect(0, 0, 0, 0));
            }
        }

        /// <summary>子项上的附加属性变了就找回所属面板失效度量（<see cref="FluentLayoutPanel.FindOwner{TOwner}"/>）。</summary>
        private static void OnItemLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentFlexPanel owner = FindOwner<FluentFlexPanel>(d);
            if (owner != null)
            {
                owner.InvalidateMeasure();
            }
        }
    }
}
