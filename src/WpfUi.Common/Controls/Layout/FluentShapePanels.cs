using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>蜂窝面板的错位方向，对应 WinformUi 的 <c>FluentHoneycombOrientation</c>。</summary>
    public enum FluentHoneycombOrientation
    {
        /// <summary>按列排布，单元为平顶六边形，隔列下沉半个单元。</summary>
        Horizontal,

        /// <summary>按行排布，单元为尖顶六边形，隔行内缩半个单元。</summary>
        Vertical
    }

    /// <summary>瀑布面板的生长方向，对应 WinformUi 的 <c>FluentWaterfallOrientation</c>。</summary>
    public enum FluentWaterfallOrientation
    {
        /// <summary>固定列数，每项落到最短的那一列。</summary>
        Vertical,

        /// <summary>固定行数，每项并入最短的那一行。</summary>
        Horizontal
    }

    /// <summary>
    /// 环形面板：把子项排到一个圆周上，子项保持自身尺寸，面板只决定它在环上的落点，
    /// 对应 WinformUi 的 <c>FluentCirclePanel</c>（那边在 <c>OnLayout</c> 里按角度极坐标定位）。
    /// 拨号盘、工具环、围绕中心的头像都用它。
    /// <para>
    /// 蓝本映射说明：<c>Radius = 0</c> 的「按面板尺寸收环」保留；WinForms 的 <c>Size ItemSize</c>
    /// 换成 WPF 的 <see cref="System.Windows.Size"/>（DIP， double 分量）；角度用 <see cref="double"/>
    /// 而非 <c>float</c>（net46 上没有 <c>MathF</c>，也避免精度来回换算）。
    /// <c>AutoScroll</c> 与 <c>RightToLeft</c> 同其它布局面板：前者交给外层
    /// <see cref="FluentScrollViewer"/>，后者交给 <see cref="FrameworkElement.FlowDirection"/>。
    /// 蓝本从不回报包围盒，这里改为「按环径与最大子项算出有限的期望尺寸」，
    /// 有限约束下再收敛到约束值，避免把无限尺寸报给宿主。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 环形面板，把子项排在圆周上。")]
    public class FluentCirclePanel : FluentLayoutPanel
    {
        /// <summary>环径（DIP），0 表示按面板尺寸收环，与蓝本一致。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("环径，0 表示按面板尺寸自动收环。")]
        public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
            "Radius",
            typeof(double),
            typeof(FluentCirclePanel),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>环径（DIP），0 表示自动收环。</summary>
        public double Radius
        {
            get { return (double)GetValue(RadiusProperty); }
            set { SetValue(RadiusProperty, value); }
        }

        /// <summary>第一个子项的角度（度，自右侧顺时针为正），默认 -90 即从正上方开始。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-90d)]
        [Description("第一个子项的角度，度、自右侧顺时针为正。")]
        public static readonly DependencyProperty StartAngleProperty = DependencyProperty.Register(
            "StartAngle",
            typeof(double),
            typeof(FluentCirclePanel),
            new FrameworkPropertyMetadata(-90d, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>第一个子项的角度（度）。</summary>
        public double StartAngle
        {
            get { return (double)GetValue(StartAngleProperty); }
            set { SetValue(StartAngleProperty, value); }
        }

        /// <summary>相邻子项之间的角度（度），0 表示按子项数均分整圈，与蓝本一致。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("相邻子项之间的角度，0 表示均分整圈。")]
        public static readonly DependencyProperty AngleStepProperty = DependencyProperty.Register(
            "AngleStep",
            typeof(double),
            typeof(FluentCirclePanel),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>相邻子项之间的角度（度），0 表示均分整圈。</summary>
        public double AngleStep
        {
            get { return (double)GetValue(AngleStepProperty); }
            set { SetValue(AngleStepProperty, value); }
        }

        /// <summary>强制赋予每个子项的尺寸，两个分量都大于 0 才生效；为空时子项保持自身尺寸。</summary>
        [Category("Fluent UI")]
        [Description("强制赋予每个子项的尺寸，保持 0,0 表示各按自身尺寸。")]
        public static readonly DependencyProperty ItemSizeProperty = DependencyProperty.Register(
            "ItemSize",
            typeof(Size),
            typeof(FluentCirclePanel),
            new FrameworkPropertyMetadata(new Size(0, 0), FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegativeSize));

        /// <summary>强制赋予每个子项的尺寸。</summary>
        public Size ItemSize
        {
            get { return (Size)GetValue(ItemSizeProperty); }
            set { SetValue(ItemSizeProperty, value); }
        }

        /// <summary>
        /// 环心（可视坐标）。对应蓝本的 <c>Center</c>：蓝本取客户区中心，这里取内容区（扣掉
        /// <see cref="FluentLayoutPanel.Padding"/>）中心；布局尚未发生时退化为内容区原点，
        /// 宿主不给约束时按环的自然尺寸定心，与 <c>ArrangeOverride</c> 取同一套算法。
        /// </summary>
        [Browsable(false)]
        [Description("环心坐标（内容区中心）。")]
        public Point Center
        {
            get
            {
                Size area = ContentArea(new Size(ActualWidth, ActualHeight));
                double radius = ResolveRadius(area);
                double width = IsBounded(area.Width) ? area.Width : radius * 2 + _widest;
                double height = IsBounded(area.Height) ? area.Height : radius * 2 + _tallest;
                Point origin = ContentOrigin;
                return new Point(origin.X + width / 2, origin.Y + height / 2);
            }
        }

        /// <summary>子项在环上占用的尺寸（含外边距），Measure 阶段写入、Arrange 阶段复用。</summary>
        private readonly List<Size> _sizes = new List<Size>();

        /// <summary>子项里最大的宽 / 高，环径自动收缩时要用。</summary>
        private double _widest = 1;

        /// <summary>子项里最大的高 / 宽（交叉方向），同上。</summary>
        private double _tallest = 1;

        /// <summary>放开子项约束量取自然尺寸，回报「环径 × 2 + 最大子项」的有限包围盒。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(availableSize);

            _sizes.Clear();
            _widest = 1;
            _tallest = 1;
            for (int i = 0; i < children.Count; i++)
            {
                Size size = ChildOnRing(children[i]);
                _sizes.Add(size);
                _widest = Math.Max(_widest, size.Width);
                _tallest = Math.Max(_tallest, size.Height);
            }

            if (_sizes.Count == 0)
            {
                return new Size(Padding.Left + Padding.Right, Padding.Top + Padding.Bottom);
            }

            double radius = ResolveRadius(area);
            double naturalWidth = radius * 2 + _widest;
            double naturalHeight = radius * 2 + _tallest;
            return new Size(
                ClampTo(availableSize.Width, naturalWidth) + Padding.Left + Padding.Right,
                ClampTo(availableSize.Height, naturalHeight) + Padding.Top + Padding.Bottom);
        }

        /// <summary>按最终尺寸收环、算角度，把每个子项中心落在环上。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(finalSize);
            Point origin = ContentOrigin;
            int count = _sizes.Count;

            if (count == 0)
            {
                ApplySurfaceClip(finalSize);
                return finalSize;
            }

            double radius = ResolveRadius(area);

            // 最终尺寸无约束时（极少见，父级直接丢来无穷大）按环的自然尺寸定心，避免算出 NaN 落点
            double ringWidth = IsBounded(area.Width) ? area.Width : radius * 2 + _widest;
            double ringHeight = IsBounded(area.Height) ? area.Height : radius * 2 + _tallest;
            double centerX = origin.X + ringWidth / 2;
            double centerY = origin.Y + ringHeight / 2;
            double step = AngleStep > 0 ? AngleStep : (count > 1 ? 360d / count : 0);

            for (int i = 0; i < count && i < children.Count; i++)
            {
                UIElement child = children[i];
                Size size = _sizes[i];
                double angle = (StartAngle + step * i) * Math.PI / 180d;
                double x = centerX + radius * Math.Cos(angle) - size.Width / 2;
                double y = centerY + radius * Math.Sin(angle) - size.Height / 2;
                child.Arrange(new Rect(x, y, size.Width, size.Height));
            }

            ApplySurfaceClip(finalSize);
            return finalSize;
        }

        /// <summary>环径：显式给定就用，否则按短边收一半再让出半个子项，无约束时退化成一个子项半径。</summary>
        private double ResolveRadius(Size area)
        {
            if (Radius > 0)
            {
                return Radius;
            }

            if (!IsBounded(area.Width) || !IsBounded(area.Height))
            {
                return Math.Max(_widest, _tallest);
            }

            double half = Math.Max(_widest, _tallest) / 2;
            return Math.Max(1, Math.Min(area.Width, area.Height) / 2 - half);
        }

        /// <summary>
        /// 取子项在环上占的尺寸（含外边距）：设了 <see cref="ItemSize"/> 就按它量、按它算，
        /// 否则放开约束取子项的自然尺寸 —— 与蓝本「先 Measure 再按自身尺寸落点」一致。
        /// </summary>
        private Size ChildOnRing(UIElement child)
        {
            Size item = ItemSize;
            bool forced = item.Width > 0 && item.Height > 0;
            if (forced)
            {
                MeasureChild(child, new Size(item.Width, item.Height));
                Thickness margin = ChildMargin(child);
                return new Size(
                    item.Width + margin.Left + margin.Right,
                    item.Height + margin.Top + margin.Bottom);
            }

            return MeasureChild(child, new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        /// <summary>把期望尺寸收到宿主给的范围之内，宿主无约束时保留自然值。</summary>
        private static double ClampTo(double available, double natural)
        {
            if (!IsBounded(available))
            {
                return Math.Max(0, natural);
            }

            return Math.Max(0, Math.Min(available, natural));
        }
    }

    /// <summary>
    /// 蜂窝面板：子项像蜡巢那样互相咬合地排进六边形格子里，这是普通网格做不到的，
    /// 对应 WinformUi 的 <c>FluentHoneycombPanel</c>。打开 <see cref="ClipChildren"/> 后
    /// 方形控件会被裁成本格的六边形，整片读起来就是一个蜂巢。
    /// <para>
    /// 蓝本映射说明：WinForms 靠 <c>Control.Region</c> 裁子窗口，WPF 的等价物是
    /// <see cref="UIElement.Clip"/>（几何裁剪，抗锯齿更好），本面板在每次排版后按格子尺寸重建
    /// 一次裁剪几何并缓存，关掉开关或子项换格时才回收；蓝本的 <c>IsDisposed</c> 清理在 WPF 里
    /// 不需要（子项离开 <see cref="Panel.Children"/> 时我们会顺手摘掉裁剪）。
    /// <c>Size CellSize</c> 换成 <see cref="System.Windows.Size"/>，<c>AutoScrollMinSize</c>
    /// 换成「回报有限的铺完包围盒 + 外层 <see cref="FluentScrollViewer"/>」。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 蜂窝面板，六边形咬合排布并可裁剪子项。")]
    public class FluentHoneycombPanel : FluentLayoutPanel
    {
        /// <summary>平顶六边形的长短边比（= √3 / 2），与蓝本 <c>FlatRatio</c> 同值。</summary>
        private const double FlatRatio = 0.866d;

        /// <summary>横向列数，0 表示按宽度能塞几个算几个，与蓝本一致。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("横向列数，0 表示自动。")]
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
            "Columns",
            typeof(int),
            typeof(FluentHoneycombPanel),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegativeInt));

        /// <summary>横向列数，0 表示自动。</summary>
        public int Columns
        {
            get { return (int)GetValue(ColumnsProperty); }
            set { SetValue(ColumnsProperty, value); }
        }

        /// <summary>纵向行数，0 表示按高度能塞几行算几行。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("纵向行数，0 表示自动。")]
        public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
            "Rows",
            typeof(int),
            typeof(FluentHoneycombPanel),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegativeInt));

        /// <summary>纵向行数，0 表示自动。</summary>
        public int Rows
        {
            get { return (int)GetValue(RowsProperty); }
            set { SetValue(RowsProperty, value); }
        }

        /// <summary>
        /// 单元尺寸，为空时取最大子项。六边形的形状由 <see cref="Orientation"/> 定死，
        /// 只给一条边时另一条边按 <see cref="FlatRatio"/> 推算，比例不合就是单纯拉伸格子。
        /// </summary>
        [Category("Fluent UI")]
        [Description("单元尺寸，保持 0,0 表示取最大子项。")]
        public static readonly DependencyProperty CellSizeProperty = DependencyProperty.Register(
            "CellSize",
            typeof(Size),
            typeof(FluentHoneycombPanel),
            new FrameworkPropertyMetadata(new Size(0, 0), FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegativeSize));

        /// <summary>单元尺寸。</summary>
        public Size CellSize
        {
            get { return (Size)GetValue(CellSizeProperty); }
            set { SetValue(CellSizeProperty, value); }
        }

        /// <summary>相邻单元之间保留的空隙（DIP），默认 <see cref="FluentLayoutPanel.DefaultCellGap"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultCellGap)]
        [Description("相邻单元之间的空隙。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentHoneycombPanel),
            new FrameworkPropertyMetadata(DefaultCellGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>相邻单元之间的空隙。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>错位方向，默认 <see cref="FluentHoneycombOrientation.Horizontal"/>（平顶、隔列下沉）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentHoneycombOrientation.Horizontal)]
        [Description("蜂窝的错位方向。")]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(FluentHoneycombOrientation),
            typeof(FluentHoneycombPanel),
            new FrameworkPropertyMetadata(FluentHoneycombOrientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>蜂窝的错位方向。</summary>
        public FluentHoneycombOrientation Orientation
        {
            get { return (FluentHoneycombOrientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>
        /// 是否把每个子项裁成本格的六边形。关闭时子项保持方形。
        /// 对应蓝本的 <c>ClipChildren</c>（那边写 <c>Control.Region</c>，这里写 <see cref="UIElement.Clip"/>）。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("把每个子项裁成本格的六边形。")]
        public static readonly DependencyProperty ClipChildrenProperty = DependencyProperty.Register(
            "ClipChildren",
            typeof(bool),
            typeof(FluentHoneycombPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否把子项裁成六边形。</summary>
        public bool ClipChildren
        {
            get { return (bool)GetValue(ClipChildrenProperty); }
            set { SetValue(ClipChildrenProperty, value); }
        }

        /// <summary>已裁剪子项对应的格子尺寸，尺寸没变就不重建裁剪几何。</summary>
        private readonly Dictionary<UIElement, Size> _clipped = new Dictionary<UIElement, Size>();

        /// <summary>子项的自然尺寸缓存（含外边距），Measure 写入、Arrange 复用。</summary>
        private readonly List<Size> _sizes = new List<Size>();

        /// <summary>量出最大子项以确定格子尺寸，回报蜂巢铺完后的有限包围盒。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(availableSize);
            Size unlimited = new Size(double.PositiveInfinity, double.PositiveInfinity);

            _sizes.Clear();
            for (int i = 0; i < children.Count; i++)
            {
                _sizes.Add(MeasureChild(children[i], unlimited));
            }

            if (_sizes.Count == 0)
            {
                ClearClips();
                return new Size(Padding.Left + Padding.Right, Padding.Top + Padding.Bottom);
            }

            double cellWidth;
            double cellHeight;
            MeasureCells(out cellWidth, out cellHeight);
            Size packed = Pack(area, cellWidth, cellHeight, false);
            return new Size(
                NonNegative(packed.Width) + Padding.Left + Padding.Right,
                NonNegative(packed.Height) + Padding.Top + Padding.Bottom);
        }

        /// <summary>按最终尺寸重算行列并摆放，必要时同步六边形裁剪。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(finalSize);

            if (_sizes.Count == 0)
            {
                ApplySurfaceClip(finalSize);
                return finalSize;
            }

            double cellWidth;
            double cellHeight;
            MeasureCells(out cellWidth, out cellHeight);
            Pack(area, cellWidth, cellHeight, true);
            PruneClips(children);
            ApplySurfaceClip(finalSize);
            return finalSize;
        }

        /// <summary>格子尺寸：显式给的 <see cref="CellSize"/> 优先，否则取最大子项（下限 24，与蓝本一致）。</summary>
        private void MeasureCells(out double cellWidth, out double cellHeight)
        {
            bool horizontal = Orientation == FluentHoneycombOrientation.Horizontal;
            Size cell = CellSize;
            double longSide = horizontal
                ? CellLong(cell.Width, cell.Height, FlatRatio)
                : CellLong(cell.Height, cell.Width, 1d / FlatRatio);
            if (longSide > 0)
            {
                cellWidth = Math.Max(1, horizontal ? longSide : Math.Round(longSide * FlatRatio));
                cellHeight = Math.Max(1, horizontal ? Math.Round(longSide * FlatRatio) : longSide);
                return;
            }

            double widest = 24;
            double tallest = 24;
            for (int i = 0; i < _sizes.Count; i++)
            {
                widest = Math.Max(widest, Math.Max(0, _sizes[i].Width));
                tallest = Math.Max(tallest, Math.Max(0, _sizes[i].Height));
            }

            cellWidth = widest;
            cellHeight = tallest;
        }

        /// <summary>显式给了长边就用，只给了短边就按比率反推，都没给返回 0（蓝本 <c>CellLong</c>）。</summary>
        private static double CellLong(double longAxis, double shortAxis, double ratio)
        {
            if (longAxis > 0)
            {
                return longAxis;
            }

            return shortAxis > 0 ? Math.Round(shortAxis / ratio) : 0;
        }

        /// <summary>
        /// 铺一次蜂巢。<paramref name="arrange"/> 为真时顺手把子项摆出去并同步裁剪，
        /// 返回铺完的包围盒（相对内容区原点的宽高，有限值，可直接作为期望尺寸或滚动范围）。
        /// </summary>
        private Size Pack(Size area, double cellWidth, double cellHeight, bool arrange)
        {
            bool horizontal = Orientation == FluentHoneycombOrientation.Horizontal;
            double gap = Math.Max(0, Gap);
            Point origin = ContentOrigin;

            // 蜂窝只在一个轴上咬合，另一个轴普通堆叠
            double xStep = horizontal ? Math.Round(cellWidth * 0.75d) + gap : cellWidth + gap;
            double yStep = horizontal ? cellHeight + gap : Math.Round(cellHeight * 0.75d) + gap;
            double spanX = Math.Max(1, area.Width);
            double spanY = Math.Max(1, area.Height);
            int count = _sizes.Count;
            int autoColumns = IsBounded(area.Width)
                ? Math.Max(1, (int)((spanX - cellWidth) / xStep) + 1)
                : Math.Max(1, (int)Math.Ceiling(Math.Sqrt(count)));
            int autoRows = IsBounded(area.Height)
                ? Math.Max(1, (int)((spanY - cellHeight) / yStep) + 1)
                : Math.Max(1, (int)Math.Ceiling((double)count / autoColumns));

            int columns = Columns > 0 ? Math.Min(Columns, count) : autoColumns;
            int rows = Rows > 0 ? Math.Min(Rows, Ceil(count, columns)) : autoRows;
            if (Rows > 0 && Columns == 0)
            {
                rows = Rows;
                columns = Math.Max(1, Ceil(count, rows));
            }

            columns = Math.Max(1, columns);
            rows = Math.Max(1, rows);

            double right = 0;
            double bottom = 0;
            int total = arrange ? Math.Min(count, InternalChildren.Count) : count;
            for (int i = 0; i < total; i++)
            {
                // 沿咬合轴填满一整列（或整行）再换列，超出请求行列时蜂巢继续往下长
                int column = horizontal ? i / rows : i % columns;
                int row = horizontal ? i % rows : i / columns;
                double stagger = horizontal ? (column % 2) * yStep / 2 : (row % 2) * xStep / 2;
                Rect cell = new Rect(
                    origin.X + column * xStep + (horizontal ? 0 : stagger),
                    origin.Y + row * yStep + (horizontal ? stagger : 0),
                    cellWidth,
                    cellHeight);

                right = Math.Max(right, cell.Right);
                bottom = Math.Max(bottom, cell.Bottom);
                if (!arrange)
                {
                    continue;
                }

                UIElement child = InternalChildren[i];
                child.Arrange(cell);
                ApplyClip(child, cell, horizontal);
            }

            return new Size(
                Math.Max(0, right - origin.X),
                Math.Max(0, bottom - origin.Y));
        }

        /// <summary>向上取整除法，除数非正时原样返回（行列换算用，避免 0 除）。</summary>
        private static int Ceil(int count, int perTrack)
        {
            if (perTrack <= 0)
            {
                return count;
            }

            return (count + perTrack - 1) / perTrack;
        }

        /// <summary>
        /// 按格子描出六边形并交给子项的 <see cref="UIElement.Clip"/>。几何围绕子项自身原点绘制，
        /// 所以只与格子尺寸有关，与它摆在哪儿无关（蓝本 <c>ApplyClip</c> 同款思路）。
        /// </summary>
        private void ApplyClip(UIElement child, Rect cell, bool horizontal)
        {
            Size applied;
            bool known = _clipped.TryGetValue(child, out applied);
            if (!ClipChildren)
            {
                if (known)
                {
                    _clipped.Remove(child);
                    child.Clip = null;
                }

                return;
            }

            Size wanted = new Size(Math.Max(1, cell.Width), Math.Max(1, cell.Height));
            if (known && applied == wanted)
            {
                return;
            }

            _clipped[child] = wanted;
            child.Clip = Hexagon(wanted.Width, wanted.Height, horizontal);
        }

        /// <summary>造一个平顶（horizontal）或尖顶的六边形裁剪几何，并冻结以复用。</summary>
        private static Geometry Hexagon(double width, double height, bool horizontal)
        {
            Point[] corners;
            if (horizontal)
            {
                corners = new Point[]
                {
                    new Point(width / 4, 0),
                    new Point(width * 0.75d, 0),
                    new Point(width, height / 2),
                    new Point(width * 0.75d, height),
                    new Point(width / 4, height),
                    new Point(0, height / 2)
                };
            }
            else
            {
                corners = new Point[]
                {
                    new Point(width / 2, 0),
                    new Point(width, height / 4),
                    new Point(width, height * 0.75d),
                    new Point(width / 2, height),
                    new Point(0, height * 0.75d),
                    new Point(0, height / 4)
                };
            }

            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(corners[0], true, true);
                for (int i = 1; i < corners.Length; i++)
                {
                    context.LineTo(corners[i], false, false);
                }
            }

            geometry.Freeze();
            return geometry;
        }

        /// <summary>关掉裁剪时把已经写上去的几何全部摘掉。</summary>
        private void ClearClips()
        {
            if (_clipped.Count == 0)
            {
                return;
            }

            foreach (KeyValuePair<UIElement, Size> entry in _clipped)
            {
                entry.Key.Clip = null;
            }

            _clipped.Clear();
        }

        /// <summary>摘掉已不在本面板上的子项的裁剪，避免子项被移走后仍带着六边形轮廓。</summary>
        private void PruneClips(UIElementCollection children)
        {
            if (_clipped.Count == 0)
            {
                return;
            }

            List<UIElement> stale = new List<UIElement>();
            foreach (KeyValuePair<UIElement, Size> entry in _clipped)
            {
                if (!children.Contains(entry.Key))
                {
                    stale.Add(entry.Key);
                }
            }

            for (int i = 0; i < stale.Count; i++)
            {
                _clipped.Remove(stale[i]);
                stale[i].Clip = null;
            }
        }
    }

    /// <summary>
    /// 瀑布（masonry）面板：子项保持各自的高度，永远落到最短的那一条轨道上，
    /// 因此高矮不齐的卡片流也能铺得没有空洞，对应 WinformUi 的 <c>FluentWaterfallPanel</c>。
    /// <para>
    /// 蓝本映射说明：蓝本把铺完的包围盒写进 <c>AutoScrollMinSize</c>，这里改为把它作为期望尺寸报出去
    /// ——沿生长方向的期望尺寸<b>允许</b>大于外来约束（这正是滚动的来源），垂直方向则收进约束之内；
    /// 因此请把本面板放进 <see cref="FluentScrollViewer"/> 并打开对应方向的滚动条。
    /// 蓝本用 <c>GetPreferredSize</c> 区分 <c>AutoSize</c> 与非 <c>AutoSize</c> 子项，
    /// WPF 里一律走 Measure：垂直模式按轨道宽度作约束量子项高度（换行文字才能得到真实高度），
    /// 交叉方向一律铺满整条轨道，子项想窄就自己设对齐。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 瀑布面板，短轨优先密铺不同高度的内容。")]
    public class FluentWaterfallPanel : FluentLayoutPanel
    {
        /// <summary>轨道数的上限：轨道数组按本值分配，宿主灌入 <see cref="int.MaxValue"/> 时会直接把内存吃穿。</summary>
        public const int MaxColumns = 1024;

        /// <summary>并行铺排的轨道数，至少 1、至多 <see cref="MaxColumns"/>，默认 2（与蓝本一致）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2)]
        [Description("并行铺排的轨道数。")]
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
            "Columns",
            typeof(int),
            typeof(FluentWaterfallPanel),
            new FrameworkPropertyMetadata(2, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceColumns));

        private static object CoerceColumns(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            if (value < 1)
            {
                return 1;
            }

            return value > MaxColumns ? MaxColumns : value;
        }

        /// <summary>轨道数，至少 1。</summary>
        public int Columns
        {
            get { return (int)GetValue(ColumnsProperty); }
            set { SetValue(ColumnsProperty, value); }
        }

        /// <summary>相邻子项与相邻轨道之间保留的空隙（DIP），默认 <see cref="FluentLayoutPanel.DefaultSpacing"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultSpacing)]
        [Description("相邻子项与轨道之间的空隙。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentWaterfallPanel),
            new FrameworkPropertyMetadata(DefaultSpacing, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceNonNegative));

        /// <summary>相邻子项与轨道之间的空隙。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>生长方向，默认 <see cref="FluentWaterfallOrientation.Vertical"/>（固定列，往下长）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentWaterfallOrientation.Vertical)]
        [Description("面板的生长方向。")]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(FluentWaterfallOrientation),
            typeof(FluentWaterfallPanel),
            new FrameworkPropertyMetadata(FluentWaterfallOrientation.Vertical, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>面板的生长方向。</summary>
        public FluentWaterfallOrientation Orientation
        {
            get { return (FluentWaterfallOrientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>每个子项沿生长方向的长度，Measure 写入、Arrange 复用。</summary>
        private readonly List<double> _along = new List<double>();

        /// <summary>本轮量取沿生长方向长度时使用的轨道厚度，变化超过半像素就重测。</summary>
        private double _measuredTrack = -1;

        /// <summary>子项自己报出的最大交叉尺寸，宿主不给约束时用它兜底轨道厚度。</summary>
        private double _naturalTrack = 1;

        /// <summary>按轨道厚度量子项长度，逐项落到最短轨道，回报铺完的有限尺寸。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(availableSize);
            bool vertical = Orientation == FluentWaterfallOrientation.Vertical;

            _along.Clear();
            if (children.Count == 0)
            {
                _measuredTrack = -1;
                return new Size(Padding.Left + Padding.Right, Padding.Top + Padding.Bottom);
            }

            double gap = Math.Max(0, Gap);
            double span = vertical ? area.Width : area.Height;
            double track = Track(span, gap);
            MeasureAlong(children, vertical, track);
            _measuredTrack = track;

            double applied = track > 0 ? track : _naturalTrack;
            double[] lengths = new double[TrackCount()];
            for (int i = 0; i < _along.Count; i++)
            {
                int shortest = Shortest(lengths);
                lengths[shortest] = lengths[shortest] + _along[i] + gap;
            }

            double far = 0;
            for (int i = 0; i < lengths.Length; i++)
            {
                far = Math.Max(far, lengths[i]);
            }

            double packed = Math.Max(0, far - gap);
            int tracks = lengths.Length;
            double cross = IsBounded(span)
                ? Math.Max(applied, span)
                : applied * tracks + gap * (tracks - 1);
            Size used = vertical
                ? new Size(cross, packed)
                : new Size(packed, cross);
            return new Size(
                used.Width + Padding.Left + Padding.Right,
                used.Height + Padding.Top + Padding.Bottom);
        }

        /// <summary>轨道宽度变化时重量子项长度，然后按最短轨道逐项铺开。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(finalSize);
            bool vertical = Orientation == FluentWaterfallOrientation.Vertical;
            Point origin = ContentOrigin;
            int tracks = TrackCount();

            if (children.Count == 0)
            {
                ApplySurfaceClip(finalSize);
                return finalSize;
            }

            double gap = Math.Max(0, Gap);
            double span = vertical ? area.Width : area.Height;
            double track = Track(span, gap);
            if (Math.Abs(track - _measuredTrack) > 0.5)
            {
                MeasureAlong(children, vertical, track);
                _measuredTrack = track;
            }

            double applied = track > 0 ? track : _naturalTrack;
            double[] lengths = new double[tracks];
            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                double along = i < _along.Count ? _along[i] : (vertical ? child.DesiredSize.Height : child.DesiredSize.Width);
                int shortest = Shortest(lengths);
                double offset = lengths[shortest];
                double x = origin.X + (vertical ? shortest * (applied + gap) : offset);
                double y = origin.Y + (vertical ? offset : shortest * (applied + gap));
                child.Arrange(vertical
                    ? new Rect(x, y, applied, along)
                    : new Rect(x, y, along, applied));
                lengths[shortest] = offset + along + gap;
            }

            ApplySurfaceClip(finalSize);
            return finalSize;
        }

        /// <summary>轨道数（列或行），至少 1。</summary>
        private int TrackCount()
        {
            return Math.Max(1, Columns);
        }

        /// <summary>
        /// 单条轨道的厚度：有限跨度按「(跨度 - 空隙) / 轨道数」算；宿主不给约束时返回 0，
        /// 由调用方回落到子项自己报出的最大交叉尺寸。
        /// </summary>
        private double Track(double span, double gap)
        {
            if (!IsBounded(span))
            {
                return 0;
            }

            return Math.Max(1, (span - gap * (TrackCount() - 1)) / TrackCount());
        }

        /// <summary>
        /// 沿生长方向量每个子项：以轨道厚度为交叉约束，让换行文本得到真实长度；
        /// 轨道未知（宿主无约束）时放开交叉轴，顺带记下最宽的子项作为轨道兜底。
        /// </summary>
        private void MeasureAlong(UIElementCollection children, bool vertical, double track)
        {
            _along.Clear();
            double cross = track > 0 ? track : double.PositiveInfinity;
            double natural = 1;
            for (int i = 0; i < children.Count; i++)
            {
                Size constraint = vertical
                    ? new Size(cross, double.PositiveInfinity)
                    : new Size(double.PositiveInfinity, cross);
                Size size = MeasureChild(children[i], constraint);
                _along.Add(Math.Max(1, vertical ? size.Height : size.Width));
                natural = Math.Max(natural, vertical ? size.Width : size.Height);
            }

            _naturalTrack = track > 0 ? track : natural;
        }

        /// <summary>迄今用得最少的那条轨道，下一项就落在这里（蓝本 <c>Shortest</c>）。</summary>
        private static int Shortest(double[] lengths)
        {
            int best = 0;
            for (int i = 1; i < lengths.Length; i++)
            {
                if (lengths[i] < lengths[best])
                {
                    best = i;
                }
            }

            return best;
        }
    }
}
