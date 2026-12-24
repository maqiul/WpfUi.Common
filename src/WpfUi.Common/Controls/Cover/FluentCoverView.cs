using System.Windows.Automation.Peers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 封面墙：等大的封面块按行排布、下方带标题行，聚焦块套强调色描边，行装不下时滚轮滚动，对应 WinformUi 的 <c>FluentCoverView</c>。
    /// <para>
    /// 蓝本 → WPF 逐条映射（蓝本是 <c>FluentControlBase</c> 自绘 + <c>List&lt;Rectangle&gt;</c> 记录落位）：
    /// <list type="bullet">
    /// <item><description>渲染策略：蓝本的 <c>Arrange</c> 是「列数 × 行高」的手算网格（列数 0 表示按宽度自适应），
    /// 命中、滚动、滚动条全基于这份矩形表；为逐条保住这套语义（含 <c>RowCount / EnsureVisible / ScrollBar</c> 的取整规则），
    /// 这里同样自绘 <see cref="OnRender"/>，不套 ItemsControl——本库 <see cref="FluentThumbRate"/>、<c>FluentPagination</c> 已确立自绘先例。</description></item>
    /// <item><description><c>Arrange / ColumnCount / EnsureVisible / HitTest / PaintTile / PaintCaption / PaintScrollBar / DrawCovered</c>
    /// → 同名方法（蓝本私有，这里升为 <c>protected virtual</c> 覆写点）；<c>_tiles</c> 矩形表同为私有 <see cref="List{T}"/>。</description></item>
    /// <item><description>GDI+ 细节换轨：圆角矩形 <c>FluentGraphics.FillRoundedRect</c> → <see cref="FluentPainting.FillRoundedRect"/>；
    /// <c>SetClip + DrawImage</c> 的 cover 裁切 → <see cref="DrawingContext.PushClip"/> + 等比铺放；
    /// <c>BlendOverParent</c> → 半透明令牌画刷直接上屏；<c>Scale()</c> → 恒等（WPF 用 DIP）。</description></item>
    /// <item><description>滚动：<c>_scrollOffset</c> 做成 <c>AffectsRender</c> 的私有依赖属性；点选后的
    /// <c>EnsureVisible</c> 由蓝本的瞬移改为 <see cref="DoubleAnimation"/>，时长取
    /// <see cref="FluentMetrics.MediumAnimationDuration"/>；滚轮保持蓝本的逐行瞬移（滚轮本身就是分步输入，动画反而跟手性差）。</description></item>
    /// <item><description>焦点框：蓝本 <c>ShowFocusCues &amp;&amp; Focused</c> 时在选中块内缩 1 画焦点环 → WPF 用
    /// <c>IsKeyboardFocused</c> + 键盘导航标记（同 <c>FluentPagination</c> 的 <c>_focusWithKeyboard</c> 惯例），
    /// 样式里关掉整控件的默认 <c>FocusVisualStyle</c> 以免出现两层框。</description></item>
    /// <item><description>悬停：蓝本 <c>_hoverIndex</c> + 手型光标 + <c>ControlAltFillQuarternary</c> 预览底 → 同名私有字段、
    /// 同套令牌；<c>Enabled</c> 门控保留。</description></item>
    /// <item><description><c>Items / SelectedIndex / ItemSize / Gap / Columns / ShowDescription / ItemCount / SelectedItem /
    /// RowCount / SelectedIndexChanged / ItemClicked</c> 全部同名保留；钳位（尺寸下限 24、Gap/Columns 非负）与
    /// <c>OnMouseDown</c>「命中即选中再抛 ItemClicked」、键盘左/右/上/下（±列数）/Home/End 逐条照搬。</description></item>
    /// <item><description><c>Size = 480x320</c> 默认尺寸 → <see cref="MeasureOverride"/> 在无限约束下退回
    /// <see cref="PreferredWidth"/> × <see cref="PreferredHeight"/>。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Items")]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    [Description("Fluent 封面墙：等尺寸块分行排布，强调色聚焦框，超行滚轮滚动。")]
    public class FluentCoverView : Control, IFluentCoverOwner
    {
        /// <summary>块底部标题区高度（DIP），蓝本为 34；本库标题下还有一行说明，34 会切掉说明行下沿，故取 40。</summary>
        public const double CaptionHeight = 40;

        /// <summary>滚动条宽（DIP），对应蓝本的 <c>ScrollBarWidth = 6</c>。</summary>
        public const double ScrollBarWidth = 6;

        /// <summary>滚动条滑块最短长度（DIP），对应蓝本的 <c>Scale(28)</c>。</summary>
        public const double ScrollBarMinimumThumb = 28;

        /// <summary>块尺寸下限（DIP），对应蓝本的 <c>Math.Max(24, ...)</c>。</summary>
        public const double MinimumItemSize = 24;

        /// <summary>无限约束下申请的默认宽（对齐蓝本的 <c>Size = 480, 320</c>）。</summary>
        public const double PreferredWidth = 480;

        /// <summary>无限约束下申请的默认高（对齐蓝本的 <c>Size = 480, 320</c>）。</summary>
        public const double PreferredHeight = 320;

        /// <summary>内容滚动位置（DIP），蓝本的 <c>_scrollOffset</c>；AffectsRender 令重绘逐帧跟进动画。</summary>
        private static readonly DependencyProperty ScrollOffsetProperty = DependencyProperty.Register(
            "ScrollOffset",
            typeof(double),
            typeof(FluentCoverView),
            new FrameworkPropertyMetadata(0.0d, FrameworkPropertyMetadataOptions.AffectsRender));

        private readonly FluentCoverItemCollection _items;
        private readonly List<Rect> _tiles = new List<Rect>();
        private int _hoverIndex = -1;
        private double _contentHeight;
        private double _viewportHeight = 1;
        private bool _focusWithKeyboard;

        static FluentCoverView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCoverView), new FrameworkPropertyMetadata(typeof(FluentCoverView)));
        }

        /// <summary>创建封面墙控件。</summary>
        public FluentCoverView()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            _items = new FluentCoverItemCollection(this);
            SetValue(ItemsPropertyKey, _items);

            IsEnabledChanged += delegate { InvalidateVisual(); };
            // 焦点环看的是 IsKeyboardFocused，Tab 进来和走开都不会触发布局，必须自己重绘
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>聚焦的块发生变化时触发，对应蓝本的 <c>SelectedIndexChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("聚焦块发生变化时触发。")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>点击某块后触发（该块此时已聚焦），对应蓝本的 <c>ItemClicked</c>。</summary>
        [Category("Fluent UI")]
        [Description("点击某块后触发，参数保持蓝本的 EventHandler 形态。")]
        public event EventHandler ItemClicked;

        /// <summary><see cref="Items"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        public static readonly DependencyPropertyKey ItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            "Items",
            typeof(FluentCoverItemCollection),
            typeof(FluentCoverView),
            new PropertyMetadata(null));

        /// <summary>封面块集合依赖属性标识。</summary>
        public static readonly DependencyProperty ItemsProperty = ItemsPropertyKey.DependencyProperty;

        /// <summary>按顺序排列的封面块，对应蓝本的 <c>Items</c>。</summary>
        [Category("Fluent UI")]
        [Description("按顺序排列的封面块。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentCoverItemCollection Items
        {
            get { return GetValue(ItemsProperty) as FluentCoverItemCollection; }
        }

        /// <summary>套强调色框的块下标，空集合或负值收敛为 -1，对应蓝本的 <c>SelectedIndex</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-1)]
        [Description("聚焦块下标，-1 表示无块。")]
        public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
            "SelectedIndex",
            typeof(int),
            typeof(FluentCoverView),
            new FrameworkPropertyMetadata(-1, OnSelectedIndexChanged, CoerceSelectedIndex));

        /// <summary>聚焦块下标，见 <see cref="SelectedIndexProperty"/>。</summary>
        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        /// <summary>单个块的尺寸（含标题行），默认 140×116，对应蓝本的 <c>ItemSize</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(Size), "140, 116")]
        [Description("单块尺寸，含标题行。")]
        public static readonly DependencyProperty ItemSizeProperty = DependencyProperty.Register(
            "ItemSize",
            typeof(Size),
            typeof(FluentCoverView),
            new FrameworkPropertyMetadata(new Size(140, 116), FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceItemSize));

        /// <summary>块尺寸，见 <see cref="ItemSizeProperty"/>；两轴下限 <see cref="MinimumItemSize"/>。</summary>
        public Size ItemSize
        {
            get { return (Size)GetValue(ItemSizeProperty); }
            set { SetValue(ItemSizeProperty, value); }
        }

        /// <summary>块间距（横纵同值），默认 8，对应蓝本的 <c>Gap</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(8)]
        [Description("块间距，横纵同值。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(int),
            typeof(FluentCoverView),
            new FrameworkPropertyMetadata(8, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNonNegative));

        /// <summary>块间距，见 <see cref="GapProperty"/>。</summary>
        public int Gap
        {
            get { return (int)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>每行块数，0 表示按宽度尽量排满，对应蓝本的 <c>Columns</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("每行块数，0 表示自适应。")]
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
            "Columns",
            typeof(int),
            typeof(FluentCoverView),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNonNegative));

        /// <summary>每行列数，见 <see cref="ColumnsProperty"/>。</summary>
        public int Columns
        {
            get { return (int)GetValue(ColumnsProperty); }
            set { SetValue(ColumnsProperty, value); }
        }

        /// <summary>是否在标题下方再画一行说明，默认 true，对应蓝本的 <c>ShowDescription</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("在标题下方画第二行说明。")]
        public static readonly DependencyProperty ShowDescriptionProperty = DependencyProperty.Register(
            "ShowDescription",
            typeof(bool),
            typeof(FluentCoverView),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否显示第二行说明，见 <see cref="ShowDescriptionProperty"/>。</summary>
        public bool ShowDescription
        {
            get { return (bool)GetValue(ShowDescriptionProperty); }
            set { SetValue(ShowDescriptionProperty, value); }
        }

        /// <summary>块数，对应蓝本的 <c>ItemCount</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ItemCount
        {
            get { return _items.Count; }
        }

        /// <summary>聚焦的块，画廊为空时为 null，对应蓝本的 <c>SelectedItem</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentCoverItem SelectedItem
        {
            get { return SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : null; }
        }

        /// <summary>当前宽度下块需要的行数，对应蓝本的 <c>RowCount</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int RowCount
        {
            get
            {
                int columns = ColumnCount();
                return columns <= 0 || _items.Count == 0 ? 0 : (_items.Count + columns - 1) / columns;
            }
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentCoverView</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentCoverViewAutomationPeer(this);
        }

        /// <summary>无限约束下退回蓝本的 480×320；给了有限约束就照约束报。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : Math.Max(0, availableSize.Width);
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : Math.Max(0, availableSize.Height);
            return new Size(width, height);
        }

        /// <summary>抛 <see cref="SelectedIndexChanged"/>，对应蓝本的 <c>RaiseSelected</c>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>抛 <see cref="ItemClicked"/>，蓝本此处是内联的空判触发。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnItemClicked(EventArgs e)
        {
            EventHandler handler = ItemClicked;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>蓝本的 <c>ColumnCount()</c>：显式列数优先，否则按可用宽尽量排满，至少 1 列。</summary>
        /// <returns>当前布局的列数。</returns>
        protected virtual int ColumnCount()
        {
            if (Columns > 0)
            {
                return Columns;
            }

            double unit = ItemSize.Width + Gap;
            double available = Math.Max(1, ActualWidth - Padding.Left - Padding.Right);
            return Math.Max(1, (int)((available + Gap) / unit));
        }

        /// <summary>
        /// 蓝本的 <c>Arrange()</c>：按行列铺一遍块矩形表，顺带算内容高、视口高，并把滚动夹回合法区间。
        /// 重绘、命中、滚轮、选前都先走它（蓝本也是这个节奏）。
        /// </summary>
        protected virtual void Arrange()
        {
            _tiles.Clear();
            int columns = ColumnCount();
            double width = ItemSize.Width;
            double height = ItemSize.Height;
            double gap = Gap;
            double left = Padding.Left;
            double top = Padding.Top;
            for (int i = 0; i < _items.Count; i++)
            {
                int row = i / columns;
                int column = i % columns;
                _tiles.Add(new Rect(left + column * (width + gap), top + row * (height + gap), width, height));
            }

            int rows = RowCount;
            _contentHeight = rows == 0 ? 0 : rows * height + (rows - 1) * gap;
            _viewportHeight = Math.Max(1, ActualHeight - Padding.Top - Padding.Bottom);
            double limit = Math.Max(0, _contentHeight - _viewportHeight);
            double offset = (double)GetValue(ScrollOffsetProperty);
            if (offset > limit)
            {
                BeginAnimation(ScrollOffsetProperty, null);
                SetValue(ScrollOffsetProperty, Math.Max(0, Math.Min(offset, limit)));
            }
        }

        /// <summary>
        /// 蓝本的 <c>EnsureVisible(index)</c>：块在视口上方就顶到上沿、在下方就贴到下沿。
        /// 这里把蓝本的瞬移改为时长 <see cref="FluentMetrics.MediumAnimationDuration"/> 的滚动动画。
        /// </summary>
        /// <param name="index">要露出来的块下标。</param>
        protected virtual void EnsureVisible(int index)
        {
            Arrange();
            if (index < 0 || index >= _tiles.Count)
            {
                return;
            }

            Rect tile = _tiles[index];
            double viewTop = (double)GetValue(ScrollOffsetProperty);
            double viewBottom = viewTop + _viewportHeight;
            double target = viewTop;
            if (tile.Top < viewTop)
            {
                target = tile.Top;
            }
            else if (tile.Bottom > viewBottom)
            {
                target = tile.Bottom - _viewportHeight;
            }

            SetScroll(target, true);
        }

        /// <summary>
        /// 点在哪块上（按滚动后的可见位置），空白处返回 -1，对应蓝本的 <c>HitTest</c>（正向遍历，蓝本如此）。
        /// </summary>
        /// <param name="location">控件坐标。</param>
        /// <returns>块下标或 -1。</returns>
        protected virtual int HitTest(Point location)
        {
            double offset = (double)GetValue(ScrollOffsetProperty);
            for (int i = 0; i < _tiles.Count; i++)
            {
                Rect placed = _tiles[i];
                Rect visible = new Rect(placed.Left, placed.Top - offset, placed.Width, placed.Height);
                if (visible.Contains(location))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>整幅重绘：块、滚动条、键盘焦点环，次序与蓝本 <c>OnPaint</c> 一致（先裁掉视口外的行）。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            FluentPalette palette = ApplicationThemeManager.Palette;
            // 蓝本的 Graphics 天生裁到客户区，WPF 的控件默认不裁：整段绘制包进自裁剪，跨边界的半块与最短滚动条不会画到兄弟控件上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                if (Background != null)
                {
                    FluentPainting.FillRoundedRect(drawingContext, Background, new Rect(0, 0, ActualWidth, ActualHeight), FluentMetrics.CardCornerRadius);
                }

                Arrange();
                double offset = (double)GetValue(ScrollOffsetProperty);
                for (int i = 0; i < _tiles.Count; i++)
                {
                    Rect placed = _tiles[i];
                    Rect visible = new Rect(placed.Left, placed.Top - offset, placed.Width, placed.Height);
                    if (visible.Bottom < 0 || visible.Top > ActualHeight)
                    {
                        continue;
                    }

                    PaintTile(drawingContext, palette, _items[i], visible, i);
                }

                PaintScrollBar(drawingContext, palette, offset);

                if (_focusWithKeyboard && IsKeyboardFocused && SelectedIndex >= 0 && SelectedIndex < _tiles.Count)
                {
                    Rect placed = _tiles[SelectedIndex];
                    Rect visible = new Rect(placed.Left, placed.Top - offset, placed.Width, placed.Height);
                    Rect ring = new Rect(visible.X + 1, visible.Y + 1, Math.Max(0, visible.Width - 2), Math.Max(0, visible.Height - 2));
                    FluentPainting.DrawFocusVisual(drawingContext, palette, ring, FluentMetrics.ControlCornerRadius);
                }
            }
        }

        /// <summary>
        /// 画一块：底板（悬停换更重一档的令牌）→ cover 裁切的图 → 标题两行 → 选中 / 悬停描边，
        /// 语义逐条对应蓝本的 <c>PaintTile + PaintCaption</c>。
        /// </summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="palette">当前调色板。</param>
        /// <param name="item">封面块。</param>
        /// <param name="bounds">可见位置。</param>
        /// <param name="index">块下标。</param>
        protected virtual void PaintTile(DrawingContext drawingContext, FluentPalette palette, FluentCoverItem item,
            Rect bounds, int index)
        {
            bool selected = index == SelectedIndex;
            bool hovered = index == _hoverIndex && IsEnabled;
            Rect face = new Rect(bounds.Left, bounds.Top, bounds.Width, Math.Max(1, bounds.Height - CaptionHeight));

            Brush back = hovered ? palette.ControlAltFillQuarternaryBrush : palette.ControlAltFillSecondaryBrush;
            FluentPainting.FillRoundedRect(drawingContext, back, bounds, FluentMetrics.ControlCornerRadius);

            if (item.Image != null)
            {
                DrawCovered(drawingContext, item.Image, face);
            }

            PaintCaption(drawingContext, palette, item, face.Bottom, bounds);

            if (selected)
            {
                Rect stroke = new Rect(bounds.X + 1, bounds.Y + 1, Math.Max(0, bounds.Width - 2), Math.Max(0, bounds.Height - 2));
                drawingContext.DrawRoundedRectangle(null, new Pen(palette.AccentFillDefaultBrush, 2),
                    stroke, FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius);
            }
            else if (hovered)
            {
                Rect stroke = new Rect(bounds.X + 1, bounds.Y + 1, Math.Max(0, bounds.Width - 2), Math.Max(0, bounds.Height - 2));
                drawingContext.DrawRoundedRectangle(null, new Pen(palette.ControlStrokeDefaultBrush, 1),
                    stroke, FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius);
            }
        }

        /// <summary>标题行 + 说明行，位置与字号对应蓝本的 <c>PaintCaption</c>（+3 起 16 高、+19 起 14 高）。</summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="palette">当前调色板。</param>
        /// <param name="item">封面块。</param>
        /// <param name="top">图片面下沿（标题起点）。</param>
        /// <param name="bounds">整块位置。</param>
        protected virtual void PaintCaption(DrawingContext drawingContext, FluentPalette palette, FluentCoverItem item,
            double top, Rect bounds)
        {
            double left = bounds.Left + 4;
            double width = Math.Max(10, bounds.Right - left - 4);
            Brush label = IsEnabled ? palette.TextFillPrimaryBrush : palette.TextFillDisabledBrush;
            Brush detail = IsEnabled ? palette.TextFillSecondaryBrush : palette.TextFillDisabledBrush;

            if (item.Label.Length > 0)
            {
                FormattedText text = FluentPainting.Text(item.Label, label, FluentTypography.Text,
                    FluentTypography.BodySize, FontWeights.SemiBold, width, TextAlignment.Left, this);
                drawingContext.DrawText(text, new Point(left, top + 3));
            }

            if (ShowDescription && item.Description.Length > 0)
            {
                FormattedText text = FluentPainting.Text(item.Description, detail, FluentTypography.Text,
                    FluentTypography.CaptionSize, FontWeights.Normal, width, TextAlignment.Left, this);
                drawingContext.DrawText(text, new Point(left, top + 19));
            }
        }

        /// <summary>
        /// 等比铺满并按区域裁掉溢出（蓝本的 <c>DrawCovered</c>：cover 语义 + <c>SetClip</c>）。
        /// </summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="image">封面图。</param>
        /// <param name="bounds">裁剪与摆放区域。</param>
        protected virtual void DrawCovered(DrawingContext drawingContext, ImageSource image, Rect bounds)
        {
            double scaleX = bounds.Width / Math.Max(1, FluentPainting.PixelWidth(image));
            double scaleY = bounds.Height / Math.Max(1, FluentPainting.PixelHeight(image));
            double ratio = Math.Max(scaleX, scaleY);
            double width = Math.Max(1, FluentPainting.PixelWidth(image) * ratio);
            double height = Math.Max(1, FluentPainting.PixelHeight(image) * ratio);
            Rect dest = new Rect(bounds.Left + (bounds.Width - width) / 2, bounds.Top + (bounds.Height - height) / 2, width, height);

            drawingContext.PushClip(new RectangleGeometry(bounds));
            try
            {
                drawingContext.DrawImage(image, dest);
            }
            finally
            {
                drawingContext.Pop();
            }
        }

        /// <summary>细滚动条：仅内容超高时画，几何与取整规则照搬蓝本的 <c>PaintScrollBar</c>。</summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="palette">当前调色板。</param>
        /// <param name="offset">当前滚动位置。</param>
        protected virtual void PaintScrollBar(DrawingContext drawingContext, FluentPalette palette, double offset)
        {
            if (_contentHeight <= _viewportHeight)
            {
                return;
            }

            double width = ScrollBarWidth;
            double track = _viewportHeight;
            double thumb = Math.Max(ScrollBarMinimumThumb, Math.Round(track * _viewportHeight / _contentHeight));
            double range = Math.Max(1, _contentHeight - _viewportHeight);
            double top = Padding.Top + Math.Round(offset / range * Math.Max(0, track - thumb));
            Rect bounds = new Rect(ActualWidth - width - 2, top, width, thumb);
            FluentPainting.FillRoundedRect(drawingContext, palette.ControlStrongFillDefaultBrush, bounds, width / 2);
        }

        /// <summary>悬停维护：命中块换手型光标并记录 <c>_hoverIndex</c>，同蓝本的 <c>OnMouseMove</c>。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Arrange();
            int hit = HitTest(e.GetPosition(this));
            Cursor = hit >= 0 ? Cursors.Hand : Cursors.Arrow;
            if (hit != _hoverIndex)
            {
                _hoverIndex = hit;
                InvalidateVisual();
            }
        }

        /// <summary>移出后清悬停态，对应蓝本的 <c>OnMouseLeave</c>。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Arrow;
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                InvalidateVisual();
            }
        }

        /// <summary>按下即选中命中块并抛 <see cref="ItemClicked"/>，次序与蓝本 <c>OnMouseDown</c> 一致。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled)
            {
                return;
            }

            _focusWithKeyboard = false;
            Focus();
            Arrange();
            int hit = HitTest(e.GetPosition(this));
            if (hit < 0)
            {
                return;
            }

            if (hit != SelectedIndex)
            {
                SelectedIndex = hit;
            }

            OnItemClicked(EventArgs.Empty);
            e.Handled = true;
        }

        /// <summary>滚轮按「块高 + 间距」整行滚动并夹住两端，同蓝本的 <c>OnMouseWheel</c>。</summary>
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            Arrange();
            double step = ItemSize.Height + Gap;
            double limit = Math.Max(0, _contentHeight - _viewportHeight);
            double target = Math.Max(0, Math.Min(limit, (double)GetValue(ScrollOffsetProperty) - (e.Delta / 120) * step));
            SetScroll(target, false);
            e.Handled = true;
        }

        /// <summary>键盘：左 / 右 ±1，上 / 下 ±列数，Home / End 到两端，同蓝本的 <c>OnKeyDown + StepBy</c>。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            _focusWithKeyboard = true;
            int columns = ColumnCount();
            if (e.Key == Key.Left)
            {
                StepBy(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Right)
            {
                StepBy(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                StepBy(-columns);
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                StepBy(columns);
                e.Handled = true;
            }
            else if (e.Key == Key.Home && _items.Count > 0)
            {
                SelectedIndex = 0;
                e.Handled = true;
            }
            else if (e.Key == Key.End && _items.Count > 0)
            {
                SelectedIndex = _items.Count - 1;
                e.Handled = true;
            }
        }

        /// <summary>集合变化回调：夹回选区（蓝本此路径靠属性联动补事件），对应 <see cref="IFluentCoverOwner"/>。</summary>
        void IFluentCoverOwner.CoverItemsChanged()
        {
            if (SelectedIndex >= _items.Count)
            {
                SelectedIndex = _items.Count - 1;
            }
            else if (SelectedIndex < 0 && _items.Count > 0)
            {
                SelectedIndex = 0;
            }

            InvalidateVisual();
        }

        /// <summary>蓝本的 <c>StepBy</c>：无选中时从 0 起步，越界夹到两端。</summary>
        private void StepBy(int delta)
        {
            if (_items.Count == 0)
            {
                return;
            }

            int start = SelectedIndex < 0 ? 0 : SelectedIndex;
            int target = Math.Max(0, Math.Min(_items.Count - 1, start + delta));
            if (target != SelectedIndex)
            {
                SelectedIndex = target;
            }
        }

        /// <summary>落一个滚动位置：动画走 <see cref="FluentMetrics.MediumAnimationDuration"/>，直写则先停掉在飞的动画。</summary>
        private void SetScroll(double target, bool animate)
        {
            double current = (double)GetValue(ScrollOffsetProperty);
            if (Math.Abs(current - target) < 0.001)
            {
                return;
            }

            if (!animate || !IsLoaded || FluentMetrics.MediumAnimationDuration <= 0)
            {
                BeginAnimation(ScrollOffsetProperty, null);
                SetValue(ScrollOffsetProperty, target);
                return;
            }

            DoubleAnimation animation = new DoubleAnimation(target, new Duration(TimeSpan.FromMilliseconds(FluentMetrics.MediumAnimationDuration)));
            animation.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(ScrollOffsetProperty, animation);
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCoverView view = (FluentCoverView)d;
            view.EnsureVisible((int)e.NewValue);
            view.InvalidateVisual();
            view.OnSelectedIndexChanged(EventArgs.Empty);
        }

        private static object CoerceSelectedIndex(DependencyObject d, object baseValue)
        {
            FluentCoverView view = (FluentCoverView)d;
            int value = (int)baseValue;
            if (value < 0 || view._items.Count == 0)
            {
                return -1;
            }

            return Math.Min(value, view._items.Count - 1);
        }

        private static object CoerceItemSize(DependencyObject d, object baseValue)
        {
            Size size = (Size)baseValue;
            return new Size(FluentPainting.FiniteAtLeast(size.Width, MinimumItemSize),
                FluentPainting.FiniteAtLeast(size.Height, MinimumItemSize));
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            return Math.Max(0, (int)baseValue);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
