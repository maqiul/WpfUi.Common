using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 图块网格的虚拟化换行面板：按「等宽等高单元」排行，只生成落在视口里的那几行容器。
    /// <para>
    /// 原生 <see cref="WrapPanel" /> 是纯布局面板，一万块图就把一万块全实例化。本面板自己充当
    /// <see cref="IScrollInfo" />（宿主 <see cref="ScrollViewer" /> 需要 <c>CanContentScroll=True</c>），
    /// 用 <see cref="IItemContainerGenerator.StartAt(GeneratorPosition, GeneratorDirection)" /> 直接跳到可视区首个条目再生成，Extent /
    /// Viewport / Offset 全按像素自报，所以滚轮、拖拽、键盘导航与 <c>MakeVisible</c> 的语义跟原生一致。
    /// </para>
    /// <para>
    /// 单元尺寸每轮排布重读一次：宿主是 <see cref="FluentGridView" /> 时取它算好的图块度量（含列数，
    /// <c>StretchTiles</c> 的宽度就是按那套列数分的），其它宿主退回读首个容器的显式宽高加外边距。
    /// 本面板只在等尺寸前提下排行，宿主若换成不定尺寸的条目样式，请把 <c>ItemsPanel</c> 改回 <c>WrapPanel</c>。
    /// </para>
    /// </summary>
    internal sealed class VirtualWrapPanel : VirtualizingPanel, IScrollInfo
    {
        /// <summary>可视上下各多留的行数，滚动时不至于先看到空白。</summary>
        private const int BufferRows = 1;

        private double _offsetX;
        private double _offsetY;
        private double _viewportWidth;
        private double _viewportHeight;
        private double _extentWidth;
        private double _extentHeight;
        private double _cellWidth;
        private double _cellHeight;
        private int _columns = 1;
        private ScrollViewer _scrollOwner;

        public VirtualWrapPanel()
        {
            // 面板自己就是 items host，生成器读的是挂在面板上的这两个附加属性
            SetValue(IsVirtualizingProperty, true);
            SetValue(VirtualizationModeProperty, VirtualizationMode.Recycling);
        }

        /// <summary>滚动宿主。</summary>
        public ScrollViewer ScrollOwner
        {
            get { return _scrollOwner; }
            set { _scrollOwner = value; }
        }

        /// <summary>横向不滚动：换行面板按视口宽排行，横向溢出交给排行数变化消化。</summary>
        public bool CanHorizontallyScroll { get; set; }

        /// <summary>纵向可滚动。</summary>
        public bool CanVerticallyScroll { get; set; }

        public double ExtentWidth
        {
            get { return _extentWidth; }
        }

        public double ExtentHeight
        {
            get { return _extentHeight; }
        }

        public double ViewportWidth
        {
            get { return _viewportWidth; }
        }

        public double ViewportHeight
        {
            get { return _viewportHeight; }
        }

        public double HorizontalOffset
        {
            get { return _offsetX; }
        }

        public double VerticalOffset
        {
            get { return _offsetY; }
        }

        /// <summary>
        /// 条目生成器。<see cref="VirtualizingPanel.ItemContainerGenerator" /> 要等面板被登记成 items host
        /// 之后才连上，首轮排布里它是 null，所以一律从宿主控件取同一个生成器对象。
        /// </summary>
        private IItemContainerGenerator OwnerGenerator
        {
            get
            {
                ItemsControl owner = ItemsControl.GetItemsOwner(this);
                return owner != null ? owner.ItemContainerGenerator : null;
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            ItemsControl owner = ItemsControl.GetItemsOwner(this);
            int count = owner != null && owner.HasItems ? owner.Items.Count : 0;
            if (count == 0)
            {
                RemoveAllContainers();
                _cellWidth = 0;
                _cellHeight = 0;
                _columns = 1;
                _extentWidth = 0;
                _extentHeight = 0;
                RaiseScrollInfo();
                return new Size(0, 0);
            }

            // 首轮布局拿不到视口：以宿主控件的实宽实高兜底，与 FluentGridView 算列数用的同一个基准
            double width = double.IsInfinity(availableSize.Width) ? owner.ActualWidth : availableSize.Width;
            if (width <= 0)
            {
                width = _viewportWidth;
            }

            double height = double.IsInfinity(availableSize.Height) ? owner.ActualHeight : availableSize.Height;
            if (height <= 0)
            {
                height = _viewportHeight;
            }

            _viewportWidth = Math.Max(0, width);
            _viewportHeight = Math.Max(0, height);

            LearnCell(owner, count);

            int rows = (int)Math.Ceiling(count / (double)_columns);
            _extentWidth = _columns * _cellWidth;
            _extentHeight = rows * _cellHeight;
            ClampOffsets(rows);

            double viewport = _viewportHeight;
            int firstRow = (int)Math.Floor(_offsetY / _cellHeight);
            int lastRow = (int)Math.Floor((_offsetY + viewport) / _cellHeight);
            int first = Math.Max(0, (firstRow - BufferRows) * _columns);
            int last = Math.Min(count - 1, (lastRow + BufferRows + 1) * _columns - 1);
            RealizeWindow(first, last);

            for (int i = 0; i < InternalChildren.Count; i++)
            {
                Thickness margin = MarginOf(InternalChildren[i]);
                InternalChildren[i].Measure(new Size(
                    Math.Max(0, _cellWidth - margin.Left - margin.Right),
                    Math.Max(0, _cellHeight - margin.Top - margin.Bottom)));
            }

            RaiseScrollInfo();
            return new Size(Math.Min(_extentWidth, _viewportWidth), Math.Min(_extentHeight, _viewportHeight));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_cellWidth <= 0 || _cellHeight <= 0 || InternalChildren.Count == 0)
            {
                return finalSize;
            }

            bool rightToLeft = FlowDirection == FlowDirection.RightToLeft;
            double available = _viewportWidth > 0 ? _viewportWidth : finalSize.Width;
            int first = FirstRealizedIndex;
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                Thickness margin = MarginOf(child);
                int index = first + i;
                int row = index / _columns;
                int column = index - row * _columns;
                double cellX = column * _cellWidth - _offsetX;
                if (rightToLeft)
                {
                    cellX = available - cellX - _cellWidth;
                }

                double cellY = row * _cellHeight - _offsetY;
                child.Arrange(new Rect(
                    cellX + margin.Left,
                    cellY + margin.Top,
                    Math.Max(0, _cellWidth - margin.Left - margin.Right),
                    Math.Max(0, _cellHeight - margin.Top - margin.Bottom)));
            }

            return finalSize;
        }

        /// <summary>当前实化窗口第一个条目的数据下标；容器与数据下标按序一一对应。</summary>
        private int FirstRealizedIndex
        {
            get
            {
                if (InternalChildren.Count == 0)
                {
                    return 0;
                }

                IItemContainerGenerator generator = OwnerGenerator;
                if (generator == null)
                {
                    return 0;
                }

                return generator.IndexFromGeneratorPosition(new GeneratorPosition(0, 0));
            }
        }

        /// <summary>
        /// 定下单元尺寸与列数。宿主是 <see cref="FluentGridView" /> 时直接读它算好的图块度量——
        /// <c>StretchTiles</c> 的图块宽就是按宿主那套列数算的，面板另算一遍会在右边缘挤出一列空隙。
        /// 其它宿主按通用口径读首个容器（显式宽高优先，量不到才用 DesiredSize），并在下一次排布继续校正。
        /// </summary>
        private void LearnCell(ItemsControl owner, int count)
        {
            FluentGridView grid = owner as FluentGridView;
            if (grid != null)
            {
                if (_viewportWidth > 0)
                {
                    grid.UpdateTileMetrics(_viewportWidth);
                }

                _cellWidth = Math.Max(1, grid.ComputedCellWidth);
                _cellHeight = Math.Max(1, grid.ComputedCellHeight);
                _columns = Math.Max(1, grid.ComputedTileColumns);
                return;
            }

            if (InternalChildren.Count == 0)
            {
                MeasureSample(count);
            }

            if (InternalChildren.Count == 0)
            {
                _cellWidth = _viewportWidth > 0 ? _viewportWidth : 1;
                _cellHeight = Math.Max(1, _cellHeight);
                _columns = 1;
                return;
            }

            UIElement child = InternalChildren[0];
            Thickness margin = MarginOf(child);
            FrameworkElement element = child as FrameworkElement;
            double width = element != null && element.Width > 0 ? element.Width : child.DesiredSize.Width;
            double height = element != null && element.Height > 0 ? element.Height : child.DesiredSize.Height;
            _cellWidth = Math.Max(1, width + margin.Left + margin.Right);
            _cellHeight = Math.Max(1, height + margin.Top + margin.Bottom);
            int columns = (int)Math.Floor(_viewportWidth / _cellWidth);
            _columns = columns < 1 ? 1 : columns;
        }

        private static Thickness MarginOf(UIElement child)
        {
            FrameworkElement element = child as FrameworkElement;
            return element != null ? element.Margin : new Thickness(0);
        }

        /// <summary>量一块图当样本：通用宿主在没有容器时补一个，够读出单元尺寸即可。</summary>
        private void MeasureSample(int count)
        {
            IItemContainerGenerator generator = OwnerGenerator;
            if (generator == null)
            {
                return;
            }

            int sample = Math.Min(count - 1, Math.Max(0, VisibleTopIndex()));
            using (generator.StartAt(generator.GeneratorPositionFromIndex(sample), GeneratorDirection.Forward, true))
            {
                bool created;
                UIElement child = generator.GenerateNext(out created) as UIElement;
                if (child == null)
                {
                    return;
                }

                if (created && InternalChildren.IndexOf(child) < 0)
                {
                    AddInternalChild(child);
                }

                generator.PrepareItemContainer(child);
            }

            if (InternalChildren.Count > 0)
            {
                InternalChildren[0].Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            }
        }

        /// <summary>视口顶端所在的条目下标（单元尺寸未知时算不出，取 0）。</summary>
        private int VisibleTopIndex()
        {
            if (_cellHeight <= 0)
            {
                return 0;
            }

            return (int)Math.Floor(_offsetY / _cellHeight) * _columns;
        }

        /// <summary>
        /// 把容器集合收敛到 <paramref name="first" /> 到 <paramref name="last" /> 这一段。
        /// 滚动一次通常只挪一行，所以优先只收掉出界的头尾、再补新进视口的那些；
        /// 窗口完全不重叠（拖滚动条跳跃）才整段重建。
        /// </summary>
        private void RealizeWindow(int first, int last)
        {
            IItemContainerGenerator generator = OwnerGenerator;
            if (generator == null || last < first)
            {
                RemoveAllContainers();
                return;
            }

            if (InternalChildren.Count == 0)
            {
                GenerateForward(generator, first, last);
                return;
            }

            int current = generator.IndexFromGeneratorPosition(new GeneratorPosition(0, 0));
            int currentLast = current + InternalChildren.Count - 1;
            if (current == first && currentLast == last)
            {
                return;
            }

            if (last < current || first > currentLast)
            {
                RemoveAllContainers();
                GenerateForward(generator, first, last);
                return;
            }

            while (InternalChildren.Count > 0
                && generator.IndexFromGeneratorPosition(new GeneratorPosition(0, 0)) < first)
            {
                DropContainer(generator, 0);
            }

            while (InternalChildren.Count > 0
                && generator.IndexFromGeneratorPosition(new GeneratorPosition(0, 0)) + InternalChildren.Count - 1 > last)
            {
                DropContainer(generator, InternalChildren.Count - 1);
            }

            while (InternalChildren.Count > 0
                && generator.IndexFromGeneratorPosition(new GeneratorPosition(0, 0)) > first)
            {
                int head = generator.IndexFromGeneratorPosition(new GeneratorPosition(0, 0));
                using (generator.StartAt(generator.GeneratorPositionFromIndex(head - 1), GeneratorDirection.Backward, true))
                {
                    bool created;
                    UIElement child = generator.GenerateNext(out created) as UIElement;
                    if (child == null)
                    {
                        return;
                    }

                    if (created && InternalChildren.IndexOf(child) < 0)
                    {
                        InsertInternalChild(0, child);
                    }

                    generator.PrepareItemContainer(child);
                }
            }

            if (InternalChildren.Count > 0)
            {
                first = generator.IndexFromGeneratorPosition(new GeneratorPosition(0, 0)) + InternalChildren.Count;
            }

            if (last >= first)
            {
                GenerateForward(generator, first, last);
            }
        }

        /// <summary>从 <paramref name="first" /> 起往后把窗口补满。</summary>
        private void GenerateForward(IItemContainerGenerator generator, int first, int last)
        {
            using (generator.StartAt(generator.GeneratorPositionFromIndex(first), GeneratorDirection.Forward, true))
            {
                for (int index = first; index <= last; index++)
                {
                    bool created;
                    UIElement child = generator.GenerateNext(out created) as UIElement;
                    if (child == null)
                    {
                        return;
                    }

                    if (created && InternalChildren.IndexOf(child) < 0)
                    {
                        AddInternalChild(child);
                    }

                    generator.PrepareItemContainer(child);
                }
            }
        }

        /// <summary>交还面板里第 <paramref name="ordinal" /> 个容器。</summary>
        private void DropContainer(IItemContainerGenerator generator, int ordinal)
        {
            UIElement child = InternalChildren[ordinal];
            generator.Remove(new GeneratorPosition(ordinal, 0), 1);
            int index = InternalChildren.IndexOf(child);
            if (index >= 0)
            {
                RemoveInternalChildRange(index, 1);
            }
        }

        private void RemoveAllContainers()
        {
            if (InternalChildren.Count == 0)
            {
                return;
            }

            List<UIElement> children = new List<UIElement>();
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                children.Add(InternalChildren[i]);
            }

            IItemContainerGenerator generator = OwnerGenerator;
            if (generator != null)
            {
                generator.Remove(new GeneratorPosition(0, 0), children.Count);
            }

            for (int i = children.Count - 1; i >= 0; i--)
            {
                int index = InternalChildren.IndexOf(children[i]);
                if (index >= 0)
                {
                    RemoveInternalChildRange(index, 1);
                }
            }
        }

        private void ClampOffsets(int rows)
        {
            double maxVertical = Math.Max(0, rows * _cellHeight - _viewportHeight);
            if (_offsetY > maxVertical)
            {
                _offsetY = maxVertical;
            }

            if (_offsetY < 0)
            {
                _offsetY = 0;
            }

            _offsetX = 0;
        }

        private void RaiseScrollInfo()
        {
            if (_scrollOwner != null)
            {
                _scrollOwner.InvalidateScrollInfo();
            }
        }

        public void LineUp()
        {
            SetVerticalOffset(_offsetY - _cellHeight);
        }

        public void LineDown()
        {
            SetVerticalOffset(_offsetY + _cellHeight);
        }

        public void LineLeft()
        {
        }

        public void LineRight()
        {
        }

        public void PageUp()
        {
            SetVerticalOffset(_offsetY - _viewportHeight);
        }

        public void PageDown()
        {
            SetVerticalOffset(_offsetY + _viewportHeight);
        }

        public void PageLeft()
        {
        }

        public void PageRight()
        {
        }

        public void MouseWheelUp()
        {
            SetVerticalOffset(_offsetY - _cellHeight * 3);
        }

        public void MouseWheelDown()
        {
            SetVerticalOffset(_offsetY + _cellHeight * 3);
        }

        public void MouseWheelLeft()
        {
        }

        public void MouseWheelRight()
        {
        }

        public void SetHorizontalOffset(double offset)
        {
        }

        public void SetVerticalOffset(double offset)
        {
            double clamped = Math.Max(0, Math.Min(offset, Math.Max(0, _extentHeight - _viewportHeight)));
            if (Math.Abs(clamped - _offsetY) < 0.01)
            {
                return;
            }

            _offsetY = clamped;
            InvalidateMeasure();
            RaiseScrollInfo();
        }

        /// <summary>把某个容器滚进视口：键盘导航与 <c>BringIntoView</c> 都走这条。</summary>
        public Rect MakeVisible(Visual visual, Rect rectangle)
        {
            UIElement element = visual as UIElement;
            if (element == null || _cellHeight <= 0 || InternalChildren.Count == 0)
            {
                return Rect.Empty;
            }

            int ordinal = InternalChildren.IndexOf(element);
            if (ordinal < 0)
            {
                return Rect.Empty;
            }

            int index = FirstRealizedIndex + ordinal;
            double top = (index / _columns) * _cellHeight - _offsetY;
            double bottom = top + _cellHeight;
            if (top < 0)
            {
                SetVerticalOffset(_offsetY + top);
            }
            else if (bottom > _viewportHeight)
            {
                SetVerticalOffset(_offsetY + bottom - _viewportHeight);
            }

            return new Rect(rectangle.X, top, rectangle.Width, rectangle.Height);
        }
    }
}
