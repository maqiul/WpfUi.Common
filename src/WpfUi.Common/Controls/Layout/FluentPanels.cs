using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 换行面板：从左到右排成一行，放不下就折到下一行，
    /// 对应 WinformUi 的 <c>FluentWrapPanel</c>（那边直接继承 <c>FlowLayoutPanel</c>，
    /// 打开 <c>WrapContents</c> 并覆写背景绘制）。
    /// <para>
    /// WPF 已有 <see cref="System.Windows.Controls.WrapPanel"/>，本面板保留它的用法（同名
    /// <see cref="Orientation"/>、按内容自然尺寸折行），并补上原生面板没有的四件事：
    /// <list type="bullet">
    /// <item><description><see cref="ItemSpacing"/> / <see cref="RowSpacing"/>：项间与行间空隙。
    /// 原生 <c>WrapPanel</c> 只能靠给每个子项加 <c>Margin</c> 凑间距，且最后一项的右边距会算进宽度。</description></item>
    /// <item><description><see cref="UniformCells"/>：把所有项折成同一尺寸（蓝本注释里那句
    /// "uniform equal-size items" 的语义），原生面板没有这个开关。</description></item>
    /// <item><description><see cref="FluentLayoutPanel.Padding"/> 与 <see cref="FluentLayoutPanel.CornerRadius"/>：
    /// 原生 <c>WrapPanel</c> 既不吃内边距也不能画圆角。</description></item>
    /// <item><description>间距与内边距都不参与「贴边」计算：空隙只加在两项之间，行尾不留。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 蓝本映射说明：<c>FlowLayoutPanel.WrapContents = true</c> 即本面板的默认行为（无开关）；
    /// <c>FlowDirection.LeftToRight</c> 是默认，若要反向排列改 <see cref="FrameworkElement.FlowDirection"/>
    /// （WPF 布局系统会自动镜像整棵子树，不需要额外属性）；<c>AutoScroll</c> 无对应物，
    /// 请把本面板放进 <see cref="FluentScrollViewer"/> 并开启对应方向的滚动条；
    /// 蓝本的 <c>OnPaintBackground</c> 在 WPF 里由 <see cref="Panel.Background"/> 承担，
    /// 默认透明以让宿主表面透出，需要底色时赋一个令牌画刷（如
    /// <c>Background="{DynamicResource SolidBackgroundFillBaseBrush}"</c>）。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 换行面板，支持项间距、行间距与等尺寸单元格。")]
    public class FluentWrapPanel : FluentLayoutPanel
    {
        /// <summary>排列方向：水平即逐行折行，垂直即逐列折列，语义与原生 <c>WrapPanel.Orientation</c> 一致。</summary>
        [Category("Fluent UI")]
        [Description("排列方向，水平逐行折行，垂直逐列折列。")]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(Orientation),
            typeof(FluentWrapPanel),
            new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>排列方向。</summary>
        public Orientation Orientation
        {
            get { return (Orientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>同一行（垂直排列时为同一列）内两邻项之间的空隙（DIP），默认 <see cref="FluentLayoutPanel.DefaultSpacing"/>，负值按 0 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultSpacing)]
        [Description("同一行内两邻项之间的空隙。")]
        public static readonly DependencyProperty ItemSpacingProperty = DependencyProperty.Register(
            "ItemSpacing",
            typeof(double),
            typeof(FluentWrapPanel),
            new FrameworkPropertyMetadata(DefaultSpacing, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>同一行内两邻项之间的空隙，负值按 0 处理。</summary>
        public double ItemSpacing
        {
            get { return (double)GetValue(ItemSpacingProperty); }
            set { SetValue(ItemSpacingProperty, value); }
        }

        /// <summary>相邻两行（垂直排列时为两列）之间的空隙（DIP），默认 <see cref="FluentLayoutPanel.DefaultSpacing"/>，负值按 0 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultSpacing)]
        [Description("相邻两行之间的空隙。")]
        public static readonly DependencyProperty RowSpacingProperty = DependencyProperty.Register(
            "RowSpacing",
            typeof(double),
            typeof(FluentWrapPanel),
            new FrameworkPropertyMetadata(DefaultSpacing, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>相邻两行之间的空隙，负值按 0 处理。</summary>
        public double RowSpacing
        {
            get { return (double)GetValue(RowSpacingProperty); }
            set { SetValue(RowSpacingProperty, value); }
        }

        /// <summary>
        /// 是否把所有项折成同一尺寸（取最大子项）再排布，对应蓝本「等尺寸项」的用法；
        /// 关闭时每项按自己的尺寸占位，与原生 <c>WrapPanel</c> 一致。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("把所有项折成同一尺寸（取最大子项）再排布。")]
        public static readonly DependencyProperty UniformCellsProperty = DependencyProperty.Register(
            "UniformCells",
            typeof(bool),
            typeof(FluentWrapPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否把所有项折成同一尺寸再排布。</summary>
        public bool UniformCells
        {
            get { return (bool)GetValue(UniformCellsProperty); }
            set { SetValue(UniformCellsProperty, value); }
        }

        /// <summary>子项沿排列方向的尺寸，Measure 阶段写入，Arrange 阶段复用以避免二次测量。</summary>
        private readonly List<double> _mains = new List<double>();

        /// <summary>子项垂直于排列方向的尺寸，同上。</summary>
        private readonly List<double> _crosses = new List<double>();

        /// <summary>与 <see cref="Panel.InternalChildren"/> 下标对应的摆放矩形（内容区坐标）。</summary>
        private readonly List<Rect> _rects = new List<Rect>();

        /// <summary>按可用宽度（或高度）折行，回报有限尺寸的包围盒。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(availableSize);
            bool horizontal = Orientation == Orientation.Horizontal;
            Size constraint = horizontal
                ? new Size(area.Width, double.PositiveInfinity)
                : new Size(double.PositiveInfinity, area.Height);

            _mains.Clear();
            _crosses.Clear();
            for (int i = 0; i < children.Count; i++)
            {
                Size size = MeasureChild(children[i], constraint);
                _mains.Add(horizontal ? size.Width : size.Height);
                _crosses.Add(horizontal ? size.Height : size.Width);
            }

            _rects.Clear();
            Size used = Flow(area);
            return new Size(
                NonNegative(used.Width) + Padding.Left + Padding.Right,
                NonNegative(used.Height) + Padding.Top + Padding.Bottom);
        }

        /// <summary>用 Measure 记下的子项尺寸按最终尺寸重新流一次，再把子项摆出去。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(finalSize);
            Point origin = ContentOrigin;

            _rects.Clear();
            Flow(area);

            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];

                // 折叠的子项 DesiredSize 本就是 0，Flow 会给出零号矩形；Hidden 的子项仍要占位，
                // 所以这里不能按 IsVisible 跳过，只在没有矩形时兜底摆成 0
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
        /// 流式排布主体：算出（并回填）每个子项的矩形，返回内容区里实际占用的宽高。
        /// 空隙只加在两项之间；单一项超过行宽时独占一行并允许溢出（与原生 <c>WrapPanel</c> 一致）。
        /// </summary>
        private Size Flow(Size area)
        {
            bool horizontal = Orientation == Orientation.Horizontal;
            double itemSpacing = Math.Max(0, ItemSpacing);
            double rowSpacing = Math.Max(0, RowSpacing);
            double limit = horizontal ? area.Width : area.Height;
            bool bounded = IsBounded(limit);

            double cellMain = 0;
            double cellCross = 0;
            if (UniformCells)
            {
                for (int i = 0; i < _mains.Count; i++)
                {
                    cellMain = Math.Max(cellMain, _mains[i]);
                    cellCross = Math.Max(cellCross, _crosses[i]);
                }
            }

            double along = 0;
            double crossPos = 0;
            double rowCross = 0;
            double maxAlong = 0;
            double totalCross = 0;
            bool rowHasItem = false;

            for (int i = 0; i < _mains.Count; i++)
            {
                double main = UniformCells ? cellMain : _mains[i];
                double cross = UniformCells ? cellCross : _crosses[i];
                if (main <= 0 && cross <= 0)
                {
                    // 折叠（DesiredSize = 0）或确实空的子项：既不占位也不产生间距，
                    // 但仍写一个零矩形，保证 _rects 与 Children 下标一一对应
                    _rects.Add(new Rect(
                        horizontal ? along : crossPos,
                        horizontal ? crossPos : along,
                        0,
                        0));
                    continue;
                }

                if (rowHasItem)
                {
                    if (bounded && along + itemSpacing + main > limit)
                    {
                        along = 0;
                        crossPos += rowCross + rowSpacing;
                        rowCross = 0;
                        rowHasItem = false;
                    }
                    else
                    {
                        along += itemSpacing;
                    }
                }

                double x = horizontal ? along : crossPos;
                double y = horizontal ? crossPos : along;
                Size slot = horizontal ? new Size(main, cross) : new Size(cross, main);
                _rects.Add(new Rect(x, y, slot.Width, slot.Height));

                along += main;
                rowCross = Math.Max(rowCross, cross);
                rowHasItem = true;
                maxAlong = Math.Max(maxAlong, along);
                totalCross = Math.Max(totalCross, crossPos + rowCross);
            }

            return new Size(maxAlong, totalCross);
        }
    }

    /// <summary>
    /// 等分单元格面板：子项按固定的 行 × 列 铺成同样大小的格子，
    /// 对应 WinformUi 的 <c>FluentUniformGrid</c>（那边直接继承 <c>Panel</c> 并在 <c>OnLayout</c> 里手排）。
    /// <para>
    /// WPF 已有 <see cref="System.Windows.Controls.Primitives.UniformGrid"/>，本面板与它的差别：
    /// <list type="bullet">
    /// <item><description><see cref="Gap"/>：格子之间的空隙，原生一格都不留。</description></item>
    /// <item><description><see cref="FluentLayoutPanel.Padding"/> / <see cref="FluentLayoutPanel.CornerRadius"/>：原生面板两者都没有。</description></item>
    /// <item><description><see cref="HideOverflowCells"/>：格子数超出 行×列 时把多出来的子项折起来
    /// （蓝本 <c>OnLayout</c> 里那句 <c>Controls[i].Visible = false</c>），原生面板会继续追加一行并把内容挤扁。</description></item>
    /// <item><description>行列推导沿用蓝本规则，与原生不同：<see cref="Columns"/> 默认为 1（原生为 0 = 自动），
    /// 因此「只设 Rows」与「两者都留默认」的推法都跟原生不一样；原生的
    /// <c>FirstColumn</c> / <c>FirstRow</c>（起始偏移）蓝本没有，本面板也不提供。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 蓝本映射说明：格子尺寸在蓝本里由控件当前宽高整除得出，这里等价地用最终排版尺寸得出；
    /// 无约束时可期望尺寸回落到「最大子项 × 行列数」，因此放进 <see cref="StackPanel"/>
    /// 之类无限轴宿主时不会报出无穷大。滚动同样交给外层 <see cref="FluentScrollViewer"/>。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 等分单元格面板，支持格子间距与溢出折叠。")]
    public class FluentUniformGrid : FluentLayoutPanel
    {
        /// <summary>行数，0 表示由 <see cref="Columns"/> 与子项数自动推导（与蓝本一致）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("行数，0 表示自动推导。")]
        public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
            "Rows",
            typeof(int),
            typeof(FluentUniformGrid),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegativeInt));

        /// <summary>行数，0 表示自动推导。</summary>
        public int Rows
        {
            get { return (int)GetValue(RowsProperty); }
            set { SetValue(RowsProperty, value); }
        }

        /// <summary>列数，至少 1，默认 1（蓝本同款默认值）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1)]
        [Description("列数，至少 1。")]
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
            "Columns",
            typeof(int),
            typeof(FluentUniformGrid),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceAtLeastOne));

        /// <summary>列数，至少 1。</summary>
        public int Columns
        {
            get { return (int)GetValue(ColumnsProperty); }
            set { SetValue(ColumnsProperty, value); }
        }

        /// <summary>格子之间的水平 / 垂直空隙（DIP），默认 <see cref="FluentLayoutPanel.DefaultSpacing"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultSpacing)]
        [Description("格子之间的空隙。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentUniformGrid),
            new FrameworkPropertyMetadata(DefaultSpacing, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>格子之间的空隙，负值按 0 处理。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>子项数超出 行 × 列 时是否把放不下的那些折起来（对应蓝本的 <c>Visible = false</c>）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("超出行列数的子项是否折叠，关闭则继续追加格子。")]
        public static readonly DependencyProperty HideOverflowCellsProperty = DependencyProperty.Register(
            "HideOverflowCells",
            typeof(bool),
            typeof(FluentUniformGrid),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>超出 行 × 列 的子项是否折叠。</summary>
        public bool HideOverflowCells
        {
            get { return (bool)GetValue(HideOverflowCellsProperty); }
            set { SetValue(HideOverflowCellsProperty, value); }
        }

        /// <summary>被本面板折起来的子项，恢复时只动自己折的那些，不覆盖用户自己设的 <c>Collapsed</c>。</summary>
        private readonly List<UIElement> _collapsedCells = new List<UIElement>();

        /// <summary>子项上一次可见时的量取尺寸，被折起来的格子靠它复述大小。</summary>
        private readonly Dictionary<UIElement, Size> _cellSizes = new Dictionary<UIElement, Size>();

        /// <summary>Measure 量到的最大格子宽：宿主不给约束（Arrange 收到无穷大）时靠它摆放。</summary>
        private double _naturalCellWidth;

        /// <summary>Measure 量到的最大格子高：同上。</summary>
        private double _naturalCellHeight;

        /// <summary>按蓝本规则推导行列，再量出格子尺寸并回报有限的期望尺寸。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            int count = children.Count;
            Size area = ContentArea(availableSize);

            if (count == 0)
            {
                _naturalCellWidth = 0;
                _naturalCellHeight = 0;
                return new Size(Padding.Left + Padding.Right, Padding.Top + Padding.Bottom);
            }

            int rows;
            int columns;
            SolveTracks(count, out rows, out columns);

            double gap = Math.Max(0, Gap);
            double cellWidth = TrackSize(area.Width, columns, gap);
            double cellHeight = TrackSize(area.Height, rows, gap);
            Size constraint = new Size(
                cellWidth > 0 ? cellWidth : double.PositiveInfinity,
                cellHeight > 0 ? cellHeight : double.PositiveInfinity);

            double widest = 0;
            double tallest = 0;
            for (int i = 0; i < count; i++)
            {
                Size size = ReadCellSize(children[i], constraint);
                widest = Math.Max(widest, size.Width);
                tallest = Math.Max(tallest, size.Height);
            }

            _naturalCellWidth = widest;
            _naturalCellHeight = tallest;

            double naturalWidth = IsBounded(area.Width) ? area.Width : widest * columns + gap * (columns - 1);
            double naturalHeight = IsBounded(area.Height) ? area.Height : tallest * rows + gap * (rows - 1);
            return new Size(
                NonNegative(naturalWidth) + Padding.Left + Padding.Right,
                NonNegative(naturalHeight) + Padding.Top + Padding.Bottom);
        }

        /// <summary>按最终尺寸整除格子并摆放，超出行列的子项按开关折叠。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            int count = children.Count;
            Size area = ContentArea(finalSize);
            Point origin = ContentOrigin;

            if (count == 0)
            {
                ApplySurfaceClip(finalSize);
                return finalSize;
            }

            int rows;
            int columns;
            SolveTracks(count, out rows, out columns);
            double gap = Math.Max(0, Gap);

            // 蓝本除的是 ClientSize，永远有限；WPF 的 finalSize 理论上可以是无穷大（宿主不管），
            // 这时退回 Measure 量到的自然格子，绝不把无穷大宽度塞给子项
            double cellWidth = IsBounded(area.Width)
                ? Math.Max(0, (area.Width - gap * (columns - 1)) / columns)
                : Math.Max(0, _naturalCellWidth);
            double cellHeight = IsBounded(area.Height)
                ? Math.Max(0, (area.Height - gap * (rows - 1)) / rows)
                : Math.Max(0, _naturalCellHeight);

            for (int i = 0; i < count; i++)
            {
                UIElement child = children[i];
                int row = i / columns;
                int column = i % columns;
                bool overflows = HideOverflowCells && row >= rows;
                if (overflows)
                {
                    if (child.Visibility == Visibility.Visible && !_collapsedCells.Contains(child))
                    {
                        _collapsedCells.Add(child);
                        child.SetCurrentValue(UIElement.VisibilityProperty, Visibility.Collapsed);
                    }

                    continue;
                }

                if (_collapsedCells.Remove(child))
                {
                    child.SetCurrentValue(UIElement.VisibilityProperty, Visibility.Visible);
                }

                child.Arrange(new Rect(
                    origin.X + column * (cellWidth + gap),
                    origin.Y + row * (cellHeight + gap),
                    cellWidth,
                    cellHeight));
            }

            ApplySurfaceClip(finalSize);
            return finalSize;
        }

        /// <summary>
        /// 行列推导，逐条照搬蓝本 <c>OnLayout</c>：只给列就补行，只给行就补列，
        /// 两者都是默认值时按「一行一项」铺开。
        /// </summary>
        private void SolveTracks(int count, out int rows, out int columns)
        {
            columns = Math.Max(1, Columns);
            rows = Math.Max(0, Rows);
            if (rows == 0 && columns > 1)
            {
                rows = (count + columns - 1) / columns;
            }
            else if (rows > 0 && columns == 1 && count > rows)
            {
                columns = (count + rows - 1) / rows;
            }

            if (rows == 0)
            {
                rows = count;
                columns = 1;
            }
        }

        /// <summary>
        /// 有限约束下按「可用长 - 空隙」整除出一格；无约束时返回 0，由调用方换成无穷大约束去量子项。
        /// </summary>
        private static double TrackSize(double available, int tracks, double gap)
        {
            if (!IsBounded(available) || tracks <= 0)
            {
                return 0;
            }

            return Math.Max(0, (available - gap * (tracks - 1)) / tracks);
        }

        /// <summary>量一格尺寸；被折起来的子项量出来恒为 0，只能沿用上一次可见时的尺寸。</summary>
        private Size ReadCellSize(UIElement child, Size constraint)
        {
            if (child.Visibility == Visibility.Visible)
            {
                Size size = MeasureChild(child, constraint);
                _cellSizes[child] = size;
                return size;
            }

            Size cached;
            if (_cellSizes.TryGetValue(child, out cached))
            {
                return cached;
            }

            return new Size(0, 0);
        }
    }
}
