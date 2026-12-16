using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentElementGroup"/> 填充单元格的方向，对应 WinformUi 的同名枚举。</summary>
    public enum FluentElementGroupDirection
    {
        /// <summary>自左向右填充，一行放不下就换到下一行。</summary>
        LeftToRight,

        /// <summary>自上向下填充，一列放不下就换到下一列。</summary>
        TopToBottom
    }

    /// <summary>
    /// 元素分组面板：给每个子项分配一个等大的单元格，超出可用面积时自动折行，
    /// 并支持「当前选中项」的高亮。对应 WinformUi 的 <c>FluentElementGroup</c>
    /// （那边是参照参考实现的 <c>ElementGroup</c> 做的自绘 <see cref="Panel"/>）。
    /// <para>
    /// WPF 化的取舍：蓝本的折行基准是控件的实际 <c>Width / Height</c>（在 <c>OnLayout</c> 里算），
    /// 这里改为按 <see cref="MeasureOverride"/> 传入的可用面积算，于是分组面板可以直接放进
    /// <see cref="StackPanel"/>、<see cref="Grid"/> 等自动尺寸的宿主而不必先给死尺寸；
    /// 蓝本用 <c>child.Visible = false</c> 藏起放不下的项，这里等价地写
    /// <see cref="UIElement.VisibilityProperty"/> 的当前值（<see cref="Visibility.Collapsed"/>），
    /// 不覆盖用户在 XAML 里显式写下的 <c>Visibility</c>。
    /// </para>
    /// <para>
    /// 选中语义是蓝本没有、WPF 侧补齐的能力：蓝本的分组面板只做布局，选中高亮由宿主自己做；
    /// 这里提供 <see cref="SelectedIndex"/> 与附加属性 <see cref="IsSelectedProperty"/>，
    /// 由面板统一画出选中框并抛出 <see cref="SelectionChanged"/>，宿主仍可按需自行渲染。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 元素分组面板：等大单元格自动折行，可带选中项高亮。")]
    public class FluentElementGroup : FluentLayoutPanel
    {
        /// <summary>默认单元格间距（DIP），与 WinformUi 的 <c>Gap = 6</c> 对齐。</summary>
        public const double DefaultGap = 6;

        /// <summary>自动求单元格尺寸时的下限（DIP），蓝本同款 24。</summary>
        public const double MinimumCellSize = 24;

        private static readonly Size UnboundedConstraint = new Size(double.PositiveInfinity, double.PositiveInfinity);

        private readonly Dictionary<UIElement, Size> _sizes = new Dictionary<UIElement, Size>();
        private readonly List<Rect> _cells = new List<Rect>();
        private bool _syncingSelection;
        private bool _adoptionPending;

        static FluentElementGroup()
        {
            PaddingProperty.OverrideMetadata(typeof(FluentElementGroup), new FrameworkPropertyMetadata(new Thickness(DefaultGap)));
        }

        /// <summary>创建元素分组面板；主题注入与换肤重绘由 <see cref="FluentLayoutPanel"/> 基类负责。</summary>
        public FluentElementGroup()
        {
        }

        /// <summary>单元格边长与间距的上限（DIP）：单元格尺寸一旦大到让「边长 × 列数」溢出，Arrange 就会收到无穷矩形并直接抛异常。</summary>
        public const double MaxCellSize = 4096;

        /// <summary>单元格宽度（DIP）；0 表示取最宽子项的自然宽度（不低于 <see cref="MinimumCellSize"/>）。负值与 NaN 按 0（自动）处理，上限 <see cref="MaxCellSize"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("单元格宽度，0 表示按最宽的子项自动取值。")]
        public static readonly DependencyProperty CellWidthProperty = DependencyProperty.Register(
            "CellWidth",
            typeof(double),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutParameterChanged, CoerceCellSize));

        /// <summary>单元格宽度，见 <see cref="CellWidthProperty"/>。</summary>
        public double CellWidth
        {
            get { return (double)GetValue(CellWidthProperty); }
            set { SetValue(CellWidthProperty, value); }
        }

        /// <summary>单元格边长的强制回调：NaN 与负数收 0（即自动取值），正无穷与超界值压到 <see cref="MaxCellSize"/>。</summary>
        private static object CoerceCellSize(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!(value > 0))
            {
                return 0d;
            }

            return Math.Min(value, MaxCellSize);
        }

        /// <summary>单元格高度（DIP）；0 表示取最高子项的自然高度（不低于 <see cref="MinimumCellSize"/>）。负值与 NaN 按 0（自动）处理，上限 <see cref="MaxCellSize"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("单元格高度，0 表示按最高的子项自动取值。")]
        public static readonly DependencyProperty CellHeightProperty = DependencyProperty.Register(
            "CellHeight",
            typeof(double),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutParameterChanged, CoerceCellSize));

        /// <summary>单元格高度，见 <see cref="CellHeightProperty"/>。</summary>
        public double CellHeight
        {
            get { return (double)GetValue(CellHeightProperty); }
            set { SetValue(CellHeightProperty, value); }
        }

        /// <summary>相邻单元格之间的水平 / 垂直间距（DIP），负值与非有限值按 0 处理，上限 <see cref="MaxCellSize"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultGap)]
        [Description("单元格之间的间距。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(DefaultGap, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutParameterChanged, CoerceCellSize));

        /// <summary>单元格间距，见 <see cref="GapProperty"/>。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>行数上限，0 表示不限行数（折行不受约束）；超出容量的子项会被折叠。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("行数上限，0 表示不限制；放不下的子项折叠隐藏。")]
        public static readonly DependencyProperty MaxRowsProperty = DependencyProperty.Register(
            "MaxRows",
            typeof(int),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutParameterChanged));

        /// <summary>行数上限，见 <see cref="MaxRowsProperty"/>。</summary>
        public int MaxRows
        {
            get { return (int)GetValue(MaxRowsProperty); }
            set { SetValue(MaxRowsProperty, value < 0 ? 0 : value); }
        }

        /// <summary>列数上限，0 表示按可用宽度自动决定列数；超出容量的子项会被折叠。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("列数上限，0 表示按可用宽度自动取值；放不下的子项折叠隐藏。")]
        public static readonly DependencyProperty MaxColumnsProperty = DependencyProperty.Register(
            "MaxColumns",
            typeof(int),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutParameterChanged));

        /// <summary>列数上限，见 <see cref="MaxColumnsProperty"/>。</summary>
        public int MaxColumns
        {
            get { return (int)GetValue(MaxColumnsProperty); }
            set { SetValue(MaxColumnsProperty, value < 0 ? 0 : value); }
        }

        /// <summary>填充方向，对应蓝本的 <c>Direction</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentElementGroupDirection.LeftToRight)]
        [Description("单元格填充方向：自左向右折行，或自上向下折列。")]
        public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
            "Direction",
            typeof(FluentElementGroupDirection),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(FluentElementGroupDirection.LeftToRight, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutParameterChanged));

        /// <summary>单元格填充方向，见 <see cref="DirectionProperty"/>。</summary>
        public FluentElementGroupDirection Direction
        {
            get { return (FluentElementGroupDirection)GetValue(DirectionProperty); }
            set { SetValue(DirectionProperty, value); }
        }

        /// <summary>选中项的零基下标；-1 表示没有选中项。子项尚未摆放时越界会被夹到有效范围。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-1)]
        [Description("选中项的下标，-1 表示无选中项。")]
        public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
            "SelectedIndex",
            typeof(int),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.AffectsRender, OnSelectedIndexChanged));

        /// <summary>选中项下标，见 <see cref="SelectedIndexProperty"/>。</summary>
        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        /// <summary><see cref="SelectedItem"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        private static readonly DependencyPropertyKey SelectedItemPropertyKey = DependencyProperty.RegisterReadOnly(
            "SelectedItem",
            typeof(UIElement),
            typeof(FluentElementGroup),
            new PropertyMetadata(null));

        /// <summary>选中项依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty SelectedItemProperty = SelectedItemPropertyKey.DependencyProperty;

        /// <summary>当前选中的子项，无选中项时为 <c>null</c>。</summary>
        [Browsable(false)]
        public UIElement SelectedItem
        {
            get { return GetValue(SelectedItemProperty) as UIElement; }
        }

        /// <summary>
        /// 附加到子项上的选中标记：置真即等价于把所属分组的 <see cref="SelectedIndex"/>
        /// 指向该子项，反向也会由分组统一回写，因此 XAML 里可以直接写
        /// <c>ui:FluentElementGroup.IsSelected="True"</c>。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("标记该子项为其所属 FluentElementGroup 的选中项。")]
        public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.RegisterAttached(
            "IsSelected",
            typeof(bool),
            typeof(FluentElementGroup),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnChildIsSelectedChanged));

        /// <summary>读取子项上的 <see cref="IsSelectedProperty"/> 标记。</summary>
        /// <param name="element">要读取标记的元素。</param>
        /// <returns>该子项是否被标记为选中。</returns>
        public static bool GetIsSelected(DependencyObject element)
        {
            return (bool)element.GetValue(IsSelectedProperty);
        }

        /// <summary>写入子项上的 <see cref="IsSelectedProperty"/> 标记。</summary>
        /// <param name="element">要写入标记的元素。</param>
        /// <param name="value">是否选中。</param>
        public static void SetIsSelected(DependencyObject element, bool value)
        {
            element.SetValue(IsSelectedProperty, value);
        }

        /// <summary>选中项发生变化时触发，负载沿用 WPF 的 <see cref="SelectionChangedEventArgs"/>。</summary>
        public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
            "SelectionChanged",
            RoutingStrategy.Bubble,
            typeof(SelectionChangedEventHandler),
            typeof(FluentElementGroup));

        /// <summary><see cref="SelectionChangedEvent"/> 的 CLR 包装。</summary>
        [Category("Fluent UI")]
        [Description("选中项发生变化后触发。")]
        public event SelectionChangedEventHandler SelectionChanged
        {
            add { AddHandler(SelectionChangedEvent, value); }
            remove { RemoveHandler(SelectionChangedEvent, value); }
        }

        /// <summary>选中子项，等价于写 <see cref="SelectedIndex"/>；越界时按无选中处理（-1）。</summary>
        /// <param name="index">要选中的子项下标。</param>
        public void Select(int index)
        {
            if (index < -1 || index >= InternalChildren.Count)
            {
                index = -1;
            }

            SelectedIndex = index;
        }

        /// <summary>取消选中，等价于把 <see cref="SelectedIndex"/> 置为 -1。</summary>
        public void ClearSelection()
        {
            SelectedIndex = -1;
        }

        /// <summary>
        /// 把「XAML 里预先标了 <see cref="IsSelectedProperty"/> 的子项」收编为当前选中项。
        /// 解析 XAML 时子项还没接进可视树，附加属性回调找不到分组，故压到布局完成后再补一次。
        /// </summary>
        private void ScheduleSelectionAdoption()
        {
            if (_adoptionPending)
            {
                return;
            }

            _adoptionPending = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(AdoptMarkedSelection));
        }

        private void AdoptMarkedSelection()
        {
            _adoptionPending = false;
            if (SelectedIndex >= 0)
            {
                return;
            }

            UIElementCollection children = InternalChildren;
            for (int i = 0; i < children.Count; i++)
            {
                if (GetIsSelected(children[i]))
                {
                    Select(i);
                    return;
                }
            }
        }

        /// <summary>
        /// 按可用面积定出单元格尺寸与行列数，量好每个子项并记下单元格矩形；
        /// 超出容量的子项折叠隐藏（与蓝本把 <c>Visible</c> 置假一致）。
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            ScheduleSelectionAdoption();
            Thickness padding = Padding;
            double gap = Gap < 0 ? 0 : Gap;
            double cellWidth = CellWidth > 0 ? CellWidth : 0;
            double cellHeight = CellHeight > 0 ? CellHeight : 0;
            double areaWidth = AvailableArea(availableSize.Width, padding.Left, padding.Right);
            double areaHeight = AvailableArea(availableSize.Height, padding.Top, padding.Bottom);

            Dictionary<UIElement, Size> fresh = new Dictionary<UIElement, Size>(children.Count);
            if (cellWidth <= 0 || cellHeight <= 0)
            {
                // 自动单元格：取所有子项自然尺寸的最大值，蓝本同样以 24 为下限
                double widest = MinimumCellSize;
                double tallest = MinimumCellSize;
                for (int i = 0; i < children.Count; i++)
                {
                    Size natural = ReadChildSize(children[i], fresh);
                    if (natural.Width > widest)
                    {
                        widest = natural.Width;
                    }

                    if (natural.Height > tallest)
                    {
                        tallest = natural.Height;
                    }
                }

                if (cellWidth <= 0)
                {
                    cellWidth = widest;
                }

                if (cellHeight <= 0)
                {
                    cellHeight = tallest;
                }
            }

            _sizes.Clear();
            foreach (KeyValuePair<UIElement, Size> entry in fresh)
            {
                _sizes.Add(entry.Key, entry.Value);
            }

            _cells.Clear();
            if (children.Count == 0)
            {
                return new Size(Math.Max(0, padding.Left + padding.Right), Math.Max(0, padding.Top + padding.Bottom));
            }

            int rows;
            int columns;
            ComputeGrid(children.Count, areaWidth, areaHeight, cellWidth, cellHeight, gap, out rows, out columns);
            int capacity = rows * columns;

            for (int i = 0; i < children.Count; i++)
            {
                int row = Direction == FluentElementGroupDirection.LeftToRight ? i / columns : i % rows;
                int column = Direction == FluentElementGroupDirection.LeftToRight ? i % columns : i / rows;
                UIElement child = children[i];
                if (i >= capacity)
                {
                    SetChildVisibility(child, false);
                    _cells.Add(new Rect(0, 0, 0, 0));
                    continue;
                }

                SetChildVisibility(child, true);
                child.Measure(new Size(cellWidth, cellHeight));
                _cells.Add(new Rect(
                    padding.Left + column * (cellWidth + gap),
                    padding.Top + row * (cellHeight + gap),
                    cellWidth,
                    cellHeight));
            }

            double width = padding.Left + padding.Right + columns * cellWidth + Math.Max(0, columns - 1) * gap;
            double height = padding.Top + padding.Bottom + rows * cellHeight + Math.Max(0, rows - 1) * gap;
            return new Size(Math.Max(0, width), Math.Max(0, height));
        }

        /// <summary>按 <see cref="MeasureOverride"/> 记下的单元格矩形摆放子项。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                if (!child.IsVisible)
                {
                    continue;
                }

                Rect rect = i < _cells.Count ? _cells[i] : new Rect(0, 0, 0, 0);
                child.Arrange(rect);
            }

            return finalSize;
        }

        /// <summary>画完面板底色后，为选中单元格补一圈强调色描边与淡底。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            int index = SelectedIndex;
            if (index < 0 || index >= _cells.Count)
            {
                return;
            }

            Rect cell = _cells[index];
            if (cell.Width <= 0 || cell.Height <= 0)
            {
                return;
            }

            FluentPalette palette = ApplicationThemeManager.Palette;
            Rect bounds = new Rect(cell.X + 1, cell.Y + 1, Math.Max(0, cell.Width - 2), Math.Max(0, cell.Height - 2));
            double radius = Math.Max(2, cell.Width * 0.02);
            drawingContext.DrawRoundedRectangle(palette.AccentFillSecondaryBrush, null, bounds, radius, radius);
            drawingContext.DrawRoundedRectangle(null, new Pen(palette.SystemAccentColorPrimaryBrush, 2), bounds, radius, radius);
        }

        /// <summary>行列数判定：显式上限优先，其次由可用面积推算（与蓝本 <c>OnLayout</c> 同式）。</summary>
        private void ComputeGrid(int count, double areaWidth, double areaHeight, double cellWidth, double cellHeight, double gap, out int rows, out int columns)
        {
            int autoColumns = LinesOf(areaWidth, cellWidth, gap, count);
            int autoRows = LinesOf(areaHeight, cellHeight, gap, count);

            if (Direction == FluentElementGroupDirection.LeftToRight)
            {
                int wantedColumns = MaxColumns > 0 ? Math.Min(MaxColumns, count) : Math.Min(autoColumns, count);
                columns = Math.Max(1, wantedColumns);
                int needed = Ceil(count, columns);
                rows = Math.Max(1, MaxRows > 0 ? Math.Min(MaxRows, needed) : needed);
                return;
            }

            int wantedRows = MaxRows > 0 ? Math.Min(MaxRows, count) : Math.Min(autoRows, count);
            rows = Math.Max(1, wantedRows);
            int neededColumns = Ceil(count, rows);
            columns = Math.Max(1, MaxColumns > 0 ? Math.Min(MaxColumns, neededColumns) : neededColumns);
        }

        /// <summary>
        /// 一个方向上排得下几格：算不出的（单元格退化为 0 尺寸）按条目数铺开。
        /// </summary>
        private static int LinesOf(double area, double cell, double gap, int count)
        {
            if (cell + gap <= 0)
            {
                return count;
            }

            // 宿主不限尺寸时 area 是 double.MaxValue，商远超 int 范围，强转会溢出成负数再被夹成 1
            double lines = (area + gap) / (cell + gap);
            if (!(lines >= 1))
            {
                return 1;
            }

            return (int)Math.Min(count, Math.Floor(lines));
        }

        private static int Ceil(int value, int divisor)
        {
            if (divisor <= 0)
            {
                return value;
            }

            return (value + divisor - 1) / divisor;
        }

        /// <summary>扣掉内边距后的可用面积；宿主未限定尺寸（无穷或 NaN）时返回一个足够大的数。</summary>
        private static double AvailableArea(double total, double before, double after)
        {
            if (double.IsNaN(total) || double.IsPositiveInfinity(total))
            {
                return double.MaxValue;
            }

            double thickness = (double.IsNaN(before) ? 0 : before) + (double.IsNaN(after) ? 0 : after);
            return Math.Max(0, total - thickness);
        }

        /// <summary>
        /// 取子项自然尺寸：可见的直接量；已被折起来的子项量出来恒为 0，
        /// 只能沿用上一次量到的值，否则自动单元格会被折叠项压成最小尺寸。
        /// </summary>
        private Size ReadChildSize(UIElement child, Dictionary<UIElement, Size> fresh)
        {
            Size size;
            if (child.Visibility == Visibility.Visible)
            {
                child.Measure(UnboundedConstraint);
                size = child.DesiredSize;
            }
            else if (!_sizes.TryGetValue(child, out size))
            {
                size = new Size(0, 0);
            }

            if (double.IsNaN(size.Width))
            {
                size = new Size(0, size.Height);
            }

            if (double.IsNaN(size.Height))
            {
                size = new Size(size.Width, 0);
            }

            fresh[child] = size;
            return size;
        }

        private static void SetChildVisibility(UIElement child, bool visible)
        {
            Visibility wanted = visible ? Visibility.Visible : Visibility.Collapsed;
            if (child.Visibility != wanted)
            {
                child.SetCurrentValue(UIElement.VisibilityProperty, wanted);
            }
        }

        private static void OnLayoutParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentElementGroup group = (FluentElementGroup)d;
            group.InvalidateMeasure();
            group.InvalidateVisual();
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentElementGroup group = (FluentElementGroup)d;
            group.ApplySelection((int)e.OldValue, (int)e.NewValue);
        }

        /// <summary>把选中态同步到子项的附加属性，并抛出 <see cref="SelectionChangedEvent"/>。</summary>
        private void ApplySelection(int oldIndex, int newIndex)
        {
            if (_syncingSelection)
            {
                return;
            }

            _syncingSelection = true;
            try
            {
                UIElementCollection children = InternalChildren;
                if (oldIndex >= 0 && oldIndex < children.Count)
                {
                    children[oldIndex].SetCurrentValue(IsSelectedProperty, false);
                }

                UIElement added = null;
                if (newIndex >= 0 && newIndex < children.Count)
                {
                    added = children[newIndex];
                    added.SetCurrentValue(IsSelectedProperty, true);
                }

                SetValue(SelectedItemPropertyKey, added);
                InvalidateVisual();

                List<object> addedItems = new List<object>();
                List<object> removedItems = new List<object>();
                if (added != null)
                {
                    addedItems.Add(added);
                }

                if (oldIndex >= 0 && oldIndex < children.Count && !ReferenceEquals(children[oldIndex], added))
                {
                    removedItems.Add(children[oldIndex]);
                }

                RaiseEvent(new SelectionChangedEventArgs(SelectionChangedEvent, addedItems, removedItems));
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        private static void OnChildIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            UIElement element = d as UIElement;
            if (element == null)
            {
                return;
            }

            FluentElementGroup group = FindGroup(element);
            if (group == null || group._syncingSelection)
            {
                return;
            }

            int index = group.InternalChildren.IndexOf(element);
            if (index < 0)
            {
                return;
            }

            if ((bool)e.NewValue)
            {
                if (group.SelectedIndex != index)
                {
                    group.SelectedIndex = index;
                }
            }
            else if (group.SelectedIndex == index)
            {
                group.SelectedIndex = -1;
            }
        }

        /// <summary>沿可视树向上找承载该子项的分组面板。</summary>
        private static FluentElementGroup FindGroup(DependencyObject element)
        {
            DependencyObject parent = VisualTreeHelper.GetParent(element);
            while (parent != null)
            {
                FluentElementGroup group = parent as FluentElementGroup;
                if (group != null)
                {
                    return group;
                }

                parent = VisualTreeHelper.GetParent(parent);
            }

            return null;
        }
    }
}
