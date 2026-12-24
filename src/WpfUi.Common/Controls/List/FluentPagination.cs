using System.Windows.Automation.Peers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentPagination.PageIndexChanged"/> 的负载。</summary>
    public class FluentPaginationEventArgs : EventArgs
    {
        internal FluentPaginationEventArgs(int pageIndex, int pageCount)
        {
            PageIndex = pageIndex;
            PageCount = pageCount;
        }

        /// <summary>切换后的页码，从 1 开始。</summary>
        public int PageIndex { get; private set; }

        /// <summary>当前数据量对应的总页数。</summary>
        public int PageCount { get; private set; }
    }

    /// <summary>
    /// 分页条：左右翻页箭头 + 中间页码按钮，页数超出时折成省略号，左侧可选「首项-末项 / 总数」摘要
    /// （对应 WinformUi 的 <c>FluentPagination</c>，即 WinUI 参考示例里的 Pagination）。
    /// 绘制走 <see cref="OnRender"/>，取色全部来自主题调色板。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("PageIndex")]
    [Description("分页条，页码按钮带省略号折叠，支持键盘翻页。")]
    public class FluentPagination : Control
    {
        private const int ButtonHeight = 30;
        private const int ButtonGap = 6;
        private const int EllipsisWidth = 22;
        private const double SlotPadding = 16;
        private const double GlyphSize = 12;

        /// <summary>未显式给宽度时申请的默认宽（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredWidth = 460;

        /// <summary>未显式给高度时申请的默认高（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredHeight = 38;

        private readonly List<Rect> _buttonRects = new List<Rect>();
        private readonly List<int> _buttonPages = new List<int>();

        private int _hoveredButton = -1;
        private int _pressedButton = -1;
        private int _currentSlot = -1;
        private bool _focusWithKeyboard;

        public FluentPagination()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            // 蓝本只在键盘聚焦时画一圈自绘焦点环，没有系统虚线框。这里钉一个本地 null：
            // 本地值优先级高于样式触发器，宿主或后续主题样式都塞不进框架的虚线 adorner。
            FocusVisualStyle = null;
            Cursor = Cursors.Arrow;
            IsEnabledChanged += delegate { InvalidateVisual(); };
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>页码变化（点击、键盘或代码赋值皆可触发）。</summary>
        [Category("Behavior")]
        [Description("页码变化时触发。")]
        public event EventHandler<FluentPaginationEventArgs> PageIndexChanged;

        /// <summary>被分页的条目总数。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("数据总量。")]
        public static readonly DependencyProperty DataCountProperty = DependencyProperty.Register(
            "DataCount",
            typeof(int),
            typeof(FluentPagination),
            new PropertyMetadata(0, OnRangeSizeChanged, CoerceNonNegative));

        public int DataCount
        {
            get { return (int)GetValue(DataCountProperty); }
            set { SetValue(DataCountProperty, value); }
        }

        /// <summary>每页提供的条目数。</summary>
        [Category("Fluent UI")]
        [DefaultValue(10)]
        [Description("每页条目数。")]
        public static readonly DependencyProperty PageSizeProperty = DependencyProperty.Register(
            "PageSize",
            typeof(int),
            typeof(FluentPagination),
            new PropertyMetadata(10, OnRangeSizeChanged, CoerceAtLeastOne));

        public int PageSize
        {
            get { return (int)GetValue(PageSizeProperty); }
            set { SetValue(PageSizeProperty, value); }
        }

        /// <summary>当前页码，从 1 开始，超出范围会被夹到可用区间。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1)]
        [Description("当前页码，从 1 开始。")]
        public static readonly DependencyProperty PageIndexProperty = DependencyProperty.Register(
            "PageIndex",
            typeof(int),
            typeof(FluentPagination),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender, OnPageIndexChanged));

        public int PageIndex
        {
            get { return (int)GetValue(PageIndexProperty); }
            set { SetValue(PageIndexProperty, value); }
        }

        /// <summary>页码按钮数量上限：总页数不超过本值 + 2 时全部平铺，超过才折成省略号。</summary>
        [Category("Fluent UI")]
        [DefaultValue(5)]
        [Description("页码按钮上限，总页数超过本值 + 2 则折叠为省略号。")]
        public static readonly DependencyProperty MaxPageButtonsProperty = DependencyProperty.Register(
            "MaxPageButtons",
            typeof(int),
            typeof(FluentPagination),
            new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceAtLeastOne));

        public int MaxPageButtons
        {
            get { return (int)GetValue(MaxPageButtonsProperty); }
            set { SetValue(MaxPageButtonsProperty, value); }
        }

        /// <summary>是否在按钮左侧画出「首项-末项 / 总数」摘要。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示条目区间摘要。")]
        public static readonly DependencyProperty ShowSummaryProperty = DependencyProperty.Register(
            "ShowSummary",
            typeof(bool),
            typeof(FluentPagination),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowSummary
        {
            get { return (bool)GetValue(ShowSummaryProperty); }
            set { SetValue(ShowSummaryProperty, value); }
        }

        /// <summary>当前数据量与每页条目数算出的总页数，至少 1。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int PageCount
        {
            get { return Math.Max(1, (DataCount + PageSize - 1) / PageSize); }
        }

        /// <summary>翻到上一页（已在首页则不动）。</summary>
        public void GoPrevious()
        {
            SetCurrentValue(PageIndexProperty, PageIndex - 1);
        }

        /// <summary>翻到下一页（已在末页则不动）。</summary>
        public void GoNext()
        {
            SetCurrentValue(PageIndexProperty, PageIndex + 1);
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentPagination</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentPaginationAutomationPeer(this);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height;
            return new Size(width, height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                LayoutButtons();

                RenderArrow(drawingContext, 0, true);
                for (int i = 1; i < _buttonRects.Count - 1; i++)
                {
                    RenderSlot(drawingContext, i);
                }

                RenderArrow(drawingContext, _buttonRects.Count - 1, false);

                if (ShowSummary)
                {
                    RenderSummary(drawingContext);
                }

                if (IsKeyboardFocused && _focusWithKeyboard && _buttonRects.Count > 1)
                {
                    Rect first = _buttonRects[0];
                    Rect last = _buttonRects[_buttonRects.Count - 1];
                    var ring = new Rect(first.X - 2, first.Y - 2, last.Right - first.X + 4, ButtonHeight + 4);
                    FluentPainting.DrawFocusVisual(drawingContext, Palette, ring, FluentMetrics.ControlCornerRadius);
                }
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled)
            {
                return;
            }

            _focusWithKeyboard = false;
            _pressedButton = HitButton(e.GetPosition(this));
            Focus();
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            int index = HitButton(e.GetPosition(this));
            if (index >= 0 && index == _pressedButton)
            {
                Activate(index);
            }

            if (_pressedButton != -1)
            {
                _pressedButton = -1;
                InvalidateVisual();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = HitButton(e.GetPosition(this));
            if (index != _hoveredButton)
            {
                _hoveredButton = index;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);

            // 没有捕获鼠标，按下后拖出控件就收不到 Up，按压态会一直粘着
            if (_hoveredButton >= 0 || _pressedButton != -1)
            {
                _hoveredButton = -1;
                _pressedButton = -1;
                InvalidateVisual();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            _focusWithKeyboard = true;
            switch (e.Key)
            {
                case Key.Left:
                    GoPrevious();
                    e.Handled = true;
                    break;
                case Key.Right:
                    GoNext();
                    e.Handled = true;
                    break;
                case Key.Home:
                    SetCurrentValue(PageIndexProperty, 1);
                    e.Handled = true;
                    break;
                case Key.End:
                    SetCurrentValue(PageIndexProperty, PageCount);
                    e.Handled = true;
                    break;
            }
        }

        private void Activate(int index)
        {
            if (index == 0)
            {
                GoPrevious();
                return;
            }

            if (index == _buttonPages.Count - 1)
            {
                GoNext();
                return;
            }

            int page = _buttonPages[index];
            if (page > 0)
            {
                SetCurrentValue(PageIndexProperty, page);
            }
        }

        private int HitButton(Point point)
        {
            for (int i = 0; i < _buttonRects.Count; i++)
            {
                if (_buttonRects[i].Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>重建按钮条：整体右对齐，同时记下命中矩形。</summary>
        private void LayoutButtons()
        {
            _buttonRects.Clear();
            _buttonPages.Clear();
            List<int> pages = BuildPages();
            double arrow = ButtonHeight;

            double width = arrow * 2 + ButtonGap * (pages.Count + 1);
            var slots = new List<double>();
            foreach (int page in pages)
            {
                double slot = page == 0 ? EllipsisWidth : SlotWidth(page);
                slots.Add(slot);
                width += slot + ButtonGap;
            }

            double top = Math.Max(0, (ActualHeight - ButtonHeight) / 2);
            double x = Math.Max(Padding.Left, ActualWidth - Padding.Right - width);
            _buttonRects.Add(new Rect(x, top, arrow, ButtonHeight));
            _buttonPages.Add(-1);
            x += arrow + ButtonGap;

            for (int i = 0; i < pages.Count; i++)
            {
                _buttonRects.Add(new Rect(x, top, slots[i], ButtonHeight));
                _buttonPages.Add(pages[i]);
                x += slots[i] + ButtonGap;
            }

            _buttonRects.Add(new Rect(x, top, arrow, ButtonHeight));
            _buttonPages.Add(-2);
            _currentSlot = _buttonPages.IndexOf(PageIndex);
        }

        private List<int> BuildPages()
        {
            var pages = new List<int>();
            int total = PageCount;
            if (total <= MaxPageButtons + 2)
            {
                for (int p = 1; p <= total; p++)
                {
                    pages.Add(p);
                }

                return pages;
            }

            int window = Math.Max(1, MaxPageButtons - 2);
            int left = Math.Max(2, PageIndex - window / 2);
            int right = Math.Min(total - 1, left + window - 1);
            left = Math.Max(2, right - window + 1);

            pages.Add(1);
            if (left > 2)
            {
                pages.Add(0);
            }

            for (int p = left; p <= right; p++)
            {
                pages.Add(p);
            }

            if (right < total - 1)
            {
                pages.Add(0);
            }

            pages.Add(total);
            return pages;
        }

        private double SlotWidth(int page)
        {
            FormattedText text = FluentPainting.Text(page.ToString(CultureInfo.InvariantCulture),
                Palette.TextFillPrimaryBrush, FluentTypography.Text, FluentTypography.BodySize, FontWeights.SemiBold,
                1000, TextAlignment.Center, this);
            return Math.Max(ButtonHeight, text.Width + SlotPadding);
        }

        private void RenderSummary(DrawingContext drawingContext)
        {
            int first = DataCount == 0 ? 0 : (PageIndex - 1) * PageSize + 1;
            int last = Math.Min(DataCount, PageIndex * PageSize);
            string text = first + "-" + last + " / " + DataCount;
            Brush color = IsEnabled ? Palette.TextFillSecondaryBrush : Palette.TextFillDisabledBrush;
            double top = Math.Max(0, (ActualHeight - ButtonHeight) / 2);
            double left = Padding.Left;
            double right = _buttonRects.Count > 0 ? _buttonRects[0].Left - 12 : ActualWidth - Padding.Right;
            var bounds = new Rect(left, top, Math.Max(0, right - left), ButtonHeight);

            FormattedText summary = FluentPainting.Text(text, color, FluentTypography.Text, FluentTypography.BodySize,
                FontWeights.Normal, bounds.Width, TextAlignment.Left, this);
            drawingContext.DrawText(summary, new Point(bounds.X, bounds.Y + (bounds.Height - summary.Height) / 2));
        }

        private void RenderArrow(DrawingContext drawingContext, int index, bool previous)
        {
            Rect bounds = _buttonRects[index];
            bool enabled = IsEnabled && (previous ? PageIndex > 1 : PageIndex < PageCount);
            RenderSurface(drawingContext, bounds, index, enabled);
            Brush glyph = enabled ? Palette.TextFillPrimaryBrush : Palette.TextFillDisabledBrush;
            int symbol = previous ? (int)SymbolRegular.ChevronLeft24 : (int)SymbolRegular.ChevronRight24;
            FluentPainting.DrawGlyph(drawingContext, FluentTypography.Glyph(symbol), glyph, GlyphSize, bounds, this);
        }

        private void RenderSlot(DrawingContext drawingContext, int index)
        {
            Rect bounds = _buttonRects[index];
            int page = _buttonPages[index];
            var center = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
            if (page == 0)
            {
                Brush dim = IsEnabled ? Palette.TextFillSecondaryBrush : Palette.TextFillDisabledBrush;
                FormattedText ellipsis = FluentPainting.Text("…", dim, FluentTypography.Text, FluentTypography.BodySize,
                    FontWeights.Normal, bounds.Width, TextAlignment.Center, this);
                drawingContext.DrawText(ellipsis, new Point(bounds.X, bounds.Y + (bounds.Height - ellipsis.Height) / 2));
                return;
            }

            bool current = index == _currentSlot;
            RenderSurface(drawingContext, bounds, index, true);
            Brush text = current
                ? Palette.TextOnAccentPrimaryBrush
                : IsEnabled ? Palette.TextFillPrimaryBrush : Palette.TextFillDisabledBrush;
            FontWeight weight = current ? FontWeights.SemiBold : FontWeights.Normal;
            FormattedText label = FluentPainting.Text(page.ToString(CultureInfo.InvariantCulture), text,
                FluentTypography.Text, FluentTypography.BodySize, weight, bounds.Width, TextAlignment.Center, this);
            drawingContext.DrawText(label, new Point(bounds.X, center.Y - label.Height / 2));
        }

        private void RenderSurface(DrawingContext drawingContext, Rect bounds, int index, bool enabled)
        {
            if (!enabled)
            {
                return;
            }

            bool current = index == _currentSlot;
            var surface = new Rect(bounds.X + 0.5, bounds.Y + 0.5, Math.Max(0, bounds.Width - 1), ButtonHeight - 1);
            drawingContext.DrawRoundedRectangle(FillFor(index, current), null, surface,
                FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius);

            if (!current)
            {
                FluentPainting.DrawElevationBorder(drawingContext, Palette, surface, FluentMetrics.ControlCornerRadius);
            }
        }

        private Brush FillFor(int index, bool current)
        {
            if (current)
            {
                return Palette.SystemAccentColorPrimaryBrush;
            }

            if (!IsEnabled)
            {
                return Palette.ControlFillDisabledBrush;
            }

            if (index == _pressedButton)
            {
                return Palette.ControlFillTertiaryBrush;
            }

            if (index == _hoveredButton)
            {
                return Palette.ControlFillSecondaryBrush;
            }

            return Palette.ControlFillDefaultBrush;
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            return Math.Max(0, (int)baseValue);
        }

        private static object CoerceAtLeastOne(DependencyObject d, object baseValue)
        {
            return Math.Max(1, (int)baseValue);
        }

        private static void OnRangeSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var pagination = (FluentPagination)d;
            pagination.ClampPageIndex();
            pagination.InvalidateVisual();
        }

        private static void OnPageIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var pagination = (FluentPagination)d;
            int clamped = Math.Max(1, Math.Min(pagination.PageCount, (int)e.NewValue));
            if (clamped != pagination.PageIndex)
            {
                // 回写夹好的页码，第二次回调才发事件，调用方永远只看到合法值
                pagination.SetCurrentValue(PageIndexProperty, clamped);
                return;
            }

            pagination.InvalidateVisual();
            pagination.OnPageIndexChanged(new FluentPaginationEventArgs(pagination.PageIndex, pagination.PageCount));
        }

        private void ClampPageIndex()
        {
            int clamped = Math.Max(1, Math.Min(PageCount, PageIndex));
            if (clamped != PageIndex)
            {
                SetCurrentValue(PageIndexProperty, clamped);
                return;
            }

            InvalidateVisual();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        protected virtual void OnPageIndexChanged(FluentPaginationEventArgs e)
        {
            EventHandler<FluentPaginationEventArgs> handler = PageIndexChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private static FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }
    }
}
