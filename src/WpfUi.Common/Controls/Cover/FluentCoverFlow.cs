using System.Windows.Automation.Peers;
using System;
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
    /// 封面流：横向一条带，聚焦块满尺寸居中，邻块按距离逐层缩小、变暗并向外“倾斜”，对应 WinformUi 的 <c>FluentCoverFlow</c>。
    /// 方向键、滚轮、点击邻块、拖拽条带都能翻页；聚焦时抛 <see cref="SelectedIndexChanged"/>，点击块时抛 <see cref="ItemClicked"/>。
    /// <para>
    /// 蓝本 → WPF 逐条映射（蓝本是 <c>FluentControlBase</c> 自绘，逐帧 <c>Invalidate</c>）：
    /// <list type="bullet">
    /// <item><description>偏移动画：蓝本用 15ms 计时器 + <c>1-(1-t)^3</c> 缓出公式插值 <c>_offset</c>；
    /// 这里把 <c>_offset</c> 做成 <c>AffectsRender</c> 的私有依赖属性 <c>OffsetProperty</c>，翻页时对其下
    /// <see cref="DoubleAnimation"/> + <see cref="CubicEase"/>(EaseOut)——该缓动就是蓝本的三次缓出公式，
    /// 时长走 <see cref="TransitionDurationProperty"/>，默认取 <see cref="FluentMetrics.SlowAnimationDuration"/>
    /// （蓝本写死 260ms，对齐到既有度量 250ms）。</description></item>
    /// <item><description><c>OnPaint / PaintTile / PaintFace / PaintLabel / DrawCovered</c> → <see cref="OnRender"/> 与
    /// 同名 <see cref="PaintTile"/>、<see cref="PaintFace"/>、<see cref="PaintLabel"/>、<see cref="DrawCovered"/>（提升为
    /// <c>protected virtual</c> 覆写点）；绘制次序保持蓝本的「由外向内、聚焦块最后」。</description></item>
    /// <item><description>GDI+ 的 <c>Matrix(1, 0, shear/H, 1, 0, 0)</c> 纵向剪切 → WPF <see cref="Matrix"/> 同布局的
    /// <see cref="MatrixTransform"/>，<c>PushTransform</c> 包住整个块面；<c>g.SetClip</c> → <see cref="DrawingContext.PushClip"/>；
    /// <c>ImageAttributes</c> 调色矩阵调 alpha → <see cref="DrawingContext.PushOpacity(double)"/>。</description></item>
    /// <item><description><c>ControlHelper.BlendOverParent</c>（半透明令牌预混父底色）→ 直接铺半透明令牌画刷，
    /// WPF 合成器自带 over 混合；<c>Scale()/ScaleF()</c>（96DPI 位图缩放）→ 恒等，WPF 的 DIP 已由系统按 DPI 放大。</description></item>
    /// <item><description>几何语义逐条照搬：距离衰减 <c>pow(NeighbourScale/100, |d|)</c>、步进
    /// <c>round(ItemSize.Width * Overlap/100 * scale)</c>、透明度 <c>255/(1+|d|*0.9)</c>、聚焦判定
    /// <c>|d| &lt; 0.5</c>、仅画中心 ±<see cref="VisibleRankCount"/> 阶、标签带高 <see cref="LabelBand"/>。</description></item>
    /// <item><description><c>HitTest</c>（蓝本私有）→ <see cref="HitTest"/>，保留蓝本「步进不含逐块缩放、自尾向头找」的原算法。</description></item>
    /// <item><description>鼠标四件套：蓝本 <c>OnMouseDown/Move/Up</c> → <see cref="OnMouseLeftButtonDown"/>（记录起点、
    /// 捕获鼠标——蓝本靠 WinForms 的隐式捕获，WPF 需显式 <c>CaptureMouse</c>）、<see cref="OnMouseMove"/>
    /// （移动超 <see cref="DragThreshold"/> 才进入拖拽，同蓝本 <c>Scale(6)</c>）、<see cref="OnMouseLeftButtonUp"/>
    /// （拖拽后取整吸附，否则命中即选中并抛 <c>ItemClicked</c>）。滚轮 <c>Delta&lt;0 → 下一块</c> 与蓝本一致。</description></item>
    /// <item><description>键盘：蓝本 <c>OnKeyDown + IsInputKey</c> → WPF <see cref="OnKeyDown"/> 天然收得到方向键，
    /// 左/右/首页/末页语义不变；蓝本未画焦点框，这里同样不自绘、样式里 <c>FocusVisualStyle</c> 置空。</description></item>
    /// <item><description><c>SelectedIndex / ItemSize / Overlap / NeighbourScale / Perspective / ShowLabels /
    /// ItemCount / SelectedItem / Items / SelectNext / SelectPrevious / SelectedIndexChanged / ItemClicked</c>
    /// 全部同名保留；钳位（索引 0..count-1、尺寸下限 8、Overlap 6..100、NeighbourScale 40..100、Perspective 0..100）逐条照搬。</description></item>
    /// <item><description><c>Size = 520x220</c> 默认尺寸 → <see cref="MeasureOverride"/> 在无限约束下退回
    /// <see cref="PreferredWidth"/> × <see cref="PreferredHeight"/>。</description></item>
    /// <item><description><c>_animTimer.Dispose</c> → 无计时器可释放；动画随依赖属性自然停，<c>Unloaded</c> 仅退订主题事件。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Items")]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    [Description("Fluent 封面流：聚焦居中、邻块缩小倾斜，支持键盘 / 滚轮 / 拖拽 / 点击导航。")]
    public class FluentCoverFlow : Control, IFluentCoverOwner
    {
        /// <summary>中心两侧各画的邻块阶数，对应蓝本 <c>for (rank = 5; ...)</c>。</summary>
        public const int VisibleRankCount = 5;

        /// <summary>邻块缩放率下限，对应蓝本的 <c>MinimumNeighbourScale = 40</c>。</summary>
        public const int MinimumNeighbourScale = 40;

        /// <summary>透视度上限，对应蓝本的 <c>MaximumPerspective = 100</c>。</summary>
        public const int MaximumPerspective = 100;

        /// <summary>块尺寸下限（DIP），对应蓝本的 <c>Math.Max(8, ...)</c>。</summary>
        public const double MinimumItemSize = 8;

        /// <summary>标题带预留高度（DIP），对应蓝本的 <c>Scale(22)</c>。</summary>
        public const double LabelBand = 22;

        /// <summary>进入拖拽所需的移动距离（DIP），对应蓝本的 <c>Scale(6)</c>。</summary>
        public const double DragThreshold = 6;

        /// <summary>无限约束下申请的默认宽（对齐蓝本的 <c>Size = 520, 220</c>）。</summary>
        public const double PreferredWidth = 520;

        /// <summary>无限约束下申请的默认高（对齐蓝本的 <c>Size = 520, 220</c>）。</summary>
        public const double PreferredHeight = 220;

        /// <summary>动画偏移的起算容差，对应蓝本的 <c>0.001f</c>。</summary>
        private const double AnimationEpsilon = 0.001d;

        /// <summary>连续偏移（第几块在正中），蓝本的 <c>_offset</c>；AffectsRender 令重绘逐帧跟进动画。</summary>
        private static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
            "Offset",
            typeof(double),
            typeof(FluentCoverFlow),
            new FrameworkPropertyMetadata(0.0d, FrameworkPropertyMetadataOptions.AffectsRender));

        private readonly FluentCoverItemCollection _items;
        private double _dragStartX;
        private double _dragStartOffset;
        private bool _dragging;
        private bool _syncingSelection;
        private double _syncedOffset;

        static FluentCoverFlow()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCoverFlow), new FrameworkPropertyMetadata(typeof(FluentCoverFlow)));
        }

        /// <summary>创建封面流控件。</summary>
        public FluentCoverFlow()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            _items = new FluentCoverItemCollection(this);
            SetValue(ItemsPropertyKey, _items);

            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>正在聚焦的块发生变化时触发，对应蓝本的 <c>SelectedIndexChanged</c>。</summary>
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
            typeof(FluentCoverFlow),
            new PropertyMetadata(null));

        /// <summary>封面块集合依赖属性标识。</summary>
        public static readonly DependencyProperty ItemsProperty = ItemsPropertyKey.DependencyProperty;

        /// <summary>按顺序排列的封面块。XAML 里直接写子元素即可填充，对应蓝本的 <c>Items</c>。</summary>
        [Category("Fluent UI")]
        [Description("按顺序排列的封面块。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentCoverItemCollection Items
        {
            get { return GetValue(ItemsProperty) as FluentCoverItemCollection; }
        }

        /// <summary>居中的那块的下标，空集合或负值收敛为 -1；赋值带动画，对应蓝本的 <c>SelectedIndex</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-1)]
        [Description("聚焦块下标，-1 表示无块。")]
        public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
            "SelectedIndex",
            typeof(int),
            typeof(FluentCoverFlow),
            new FrameworkPropertyMetadata(-1, OnSelectedIndexChanged, CoerceSelectedIndex));

        /// <summary>聚焦块下标，见 <see cref="SelectedIndexProperty"/>。</summary>
        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        /// <summary>聚焦块的尺寸（邻块由此缩放），默认 150×112，对应蓝本的 <c>ItemSize</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(Size), "150, 112")]
        [Description("聚焦块尺寸，邻块按比例缩放。")]
        public static readonly DependencyProperty ItemSizeProperty = DependencyProperty.Register(
            "ItemSize",
            typeof(Size),
            typeof(FluentCoverFlow),
            new FrameworkPropertyMetadata(new Size(150, 112), FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceItemSize));

        /// <summary>块尺寸，见 <see cref="ItemSizeProperty"/>；两轴下限 <see cref="MinimumItemSize"/>。</summary>
        public Size ItemSize
        {
            get { return (Size)GetValue(ItemSizeProperty); }
            set { SetValue(ItemSizeProperty, value); }
        }

        /// <summary>邻块向中心推进的距离占块宽的百分比（6..100），默认 55，对应蓝本的 <c>Overlap</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(55)]
        [Description("邻块向中心推进的距离，按块宽百分比。")]
        public static readonly DependencyProperty OverlapProperty = DependencyProperty.Register(
            "Overlap",
            typeof(int),
            typeof(FluentCoverFlow),
            new FrameworkPropertyMetadata(55, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceOverlap));

        /// <summary>叠压率，见 <see cref="OverlapProperty"/>。</summary>
        public int Overlap
        {
            get { return (int)GetValue(OverlapProperty); }
            set { SetValue(OverlapProperty, value); }
        }

        /// <summary>紧邻块相对聚焦块的尺寸百分比（40..100），默认 72，对应蓝本的 <c>NeighbourScale</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(72)]
        [Description("紧邻块相对聚焦块的尺寸百分比。")]
        public static readonly DependencyProperty NeighbourScaleProperty = DependencyProperty.Register(
            "NeighbourScale",
            typeof(int),
            typeof(FluentCoverFlow),
            new FrameworkPropertyMetadata(72, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNeighbourScale));

        /// <summary>邻块缩放率，见 <see cref="NeighbourScaleProperty"/>。</summary>
        public int NeighbourScale
        {
            get { return (int)GetValue(NeighbourScaleProperty); }
            set { SetValue(NeighbourScaleProperty, value); }
        }

        /// <summary>邻块向外倾斜的程度，占块高的百分比（0..100），默认 40，对应蓝本的 <c>Perspective</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(40)]
        [Description("邻块倾斜程度，按块高百分比。")]
        public static readonly DependencyProperty PerspectiveProperty = DependencyProperty.Register(
            "Perspective",
            typeof(int),
            typeof(FluentCoverFlow),
            new FrameworkPropertyMetadata(40, FrameworkPropertyMetadataOptions.AffectsRender, null, CoercePerspective));

        /// <summary>透视倾斜度，见 <see cref="PerspectiveProperty"/>。</summary>
        public int Perspective
        {
            get { return (int)GetValue(PerspectiveProperty); }
            set { SetValue(PerspectiveProperty, value); }
        }

        /// <summary>是否在块下方画标题，默认 true，对应蓝本的 <c>ShowLabels</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("在块下方画标题。")]
        public static readonly DependencyProperty ShowLabelsProperty = DependencyProperty.Register(
            "ShowLabels",
            typeof(bool),
            typeof(FluentCoverFlow),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否显示标题，见 <see cref="ShowLabelsProperty"/>。</summary>
        public bool ShowLabels
        {
            get { return (bool)GetValue(ShowLabelsProperty); }
            set { SetValue(ShowLabelsProperty, value); }
        }

        /// <summary>聚焦动画时长（毫秒），默认 <see cref="FluentMetrics.SlowAnimationDuration"/>，0 表示瞬切。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentMetrics.SlowAnimationDuration)]
        [Description("聚焦动画时长（毫秒），默认取 SlowAnimationDuration。")]
        public static readonly DependencyProperty TransitionDurationProperty = DependencyProperty.Register(
            "TransitionDuration",
            typeof(int),
            typeof(FluentCoverFlow),
            new PropertyMetadata(FluentMetrics.SlowAnimationDuration, null, CoerceNonNegative));

        /// <summary>聚焦动画时长（毫秒），见 <see cref="TransitionDurationProperty"/>。</summary>
        public int TransitionDuration
        {
            get { return (int)GetValue(TransitionDurationProperty); }
            set { SetValue(TransitionDurationProperty, value); }
        }

        /// <summary>块数，对应蓝本的 <c>ItemCount</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ItemCount
        {
            get { return _items.Count; }
        }

        /// <summary>聚焦的块，条带为空时为 null，对应蓝本的 <c>SelectedItem</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentCoverItem SelectedItem
        {
            get { return SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : null; }
        }

        /// <summary>聚焦下一块（到底停住），对应蓝本的 <c>SelectNext</c>。</summary>
        public void SelectNext()
        {
            Step(1);
        }

        /// <summary>聚焦上一块（到头停住），对应蓝本的 <c>SelectPrevious</c>。</summary>
        public void SelectPrevious()
        {
            Step(-1);
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentCoverFlow</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentCoverFlowAutomationPeer(this);
        }

        /// <summary>无限约束下退回蓝本的 520×220；给了有限约束就照约束报。</summary>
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

        /// <summary>绘制整条带：按蓝本「由外向内、聚焦最后」的次序，保证聚焦块盖在最上层。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            FluentPalette palette = ApplicationThemeManager.Palette;
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                if (Background != null)
                {
                    FluentPainting.FillRoundedRect(drawingContext, Background, new Rect(0, 0, ActualWidth, ActualHeight), FluentMetrics.CardCornerRadius);
                }

                if (_items.Count == 0)
                {
                    return;
                }

                double offset = (double)GetValue(OffsetProperty);
                int centre = (int)Math.Round(offset);
                for (int rank = VisibleRankCount; rank >= 1; rank--)
                {
                    PaintTile(drawingContext, palette, centre - rank, offset);
                    PaintTile(drawingContext, palette, centre + rank, offset);
                }

                PaintTile(drawingContext, palette, centre, offset);
            }
        }

        /// <summary>
        /// 画一块（含标题行），几何与透明度衰减逐条照搬蓝本的 <c>PaintTile</c>。
        /// </summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="palette">当前调色板。</param>
        /// <param name="index">块下标。</param>
        /// <param name="offset">当前连续偏移。</param>
        protected virtual void PaintTile(DrawingContext drawingContext, FluentPalette palette, int index, double offset)
        {
            if (index < 0 || index >= _items.Count)
            {
                return;
            }

            double width = ItemSize.Width;
            double height = ItemSize.Height;
            FluentCoverItem item = _items[index];
            double distance = index - offset;
            double away = Math.Abs(distance);
            double scale = Math.Pow(NeighbourScale / 100.0, away);
            double tileWidth = Math.Max(1, Math.Round(width * scale));
            double tileHeight = Math.Max(1, Math.Round(height * scale));
            double step = Math.Max(1, Math.Round(width * (Overlap / 100.0) * scale));
            double centreX = ActualWidth / 2 + Math.Round(step * distance);
            Rect bounds = new Rect(centreX - tileWidth / 2, (ClientHeight() - tileHeight) / 2, tileWidth, tileHeight);

            double alpha = Math.Round(255.0 / (1.0 + away * 0.9));
            bool focused = away < 0.5;
            PaintFace(drawingContext, palette, item, bounds, scale, distance, alpha, focused);
            if (ShowLabels && item.Label.Length > 0)
            {
                PaintLabel(drawingContext, palette, item.Label, bounds, alpha, focused, step);
            }
        }

        /// <summary>
        /// 画块面：底板 → 裁切的封面图 → 描边。倾斜用纵向剪切矩阵（远端同时被拉窄），
        /// 与蓝本「GDI+ 只能仿射，靠剪切读出纵深」同款。
        /// </summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="palette">当前调色板。</param>
        /// <param name="item">封面块。</param>
        /// <param name="bounds">块位置。</param>
        /// <param name="scale">该块缩放率。</param>
        /// <param name="distance">距中心的带符号距离。</param>
        /// <param name="alpha">0..255 的淡化值。</param>
        /// <param name="focused">是否为聚焦块。</param>
        protected virtual void PaintFace(DrawingContext drawingContext, FluentPalette palette, FluentCoverItem item,
            Rect bounds, double scale, double distance, double alpha, bool focused)
        {
            double shear = 0;
            if (!focused)
            {
                shear = (Perspective / 100.0) * (bounds.Height / 2.0) * (distance > 0 ? -0.5 : 0.5) * scale;
            }

            drawingContext.PushTransform(new MatrixTransform(new Matrix(1.0, 0.0, shear / Math.Max(1.0, bounds.Height), 1.0, 0.0, 0.0)));
            try
            {
                FluentPainting.FillRoundedRect(drawingContext, palette.ControlAltFillSecondaryBrush, bounds, FluentMetrics.ControlCornerRadius);

                if (item.Image != null)
                {
                    Rect face = bounds;
                    if (focused)
                    {
                        face = new Rect(face.X + 2, face.Y + 2, Math.Max(0, face.Width - 4), Math.Max(0, face.Height - 4));
                    }

                    drawingContext.PushOpacity(Math.Max(0.0, Math.Min(1.0, alpha / 255.0)));
                    try
                    {
                        DrawCovered(drawingContext, item.Image, face);
                    }
                    finally
                    {
                        drawingContext.Pop();
                    }
                }

                Rect stroke = new Rect(bounds.X + 1, bounds.Y + 1, Math.Max(0, bounds.Width - 2), Math.Max(0, bounds.Height - 2));
                if (focused)
                {
                    drawingContext.DrawRoundedRectangle(null,
                        new Pen(palette.AccentFillDefaultBrush, 2), stroke,
                        FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius);
                }
                else
                {
                    Color scrim = palette.SmokeFillDefault;
                    SolidColorBrush shadow = new SolidColorBrush(Color.FromArgb(ToAlphaByte(alpha / 3.0), scrim.R, scrim.G, scrim.B));
                    drawingContext.DrawRoundedRectangle(null, new Pen(shadow, 1),
                        new Rect(bounds.X + 0.5, bounds.Y + 0.5, Math.Max(0, bounds.Width - 1), Math.Max(0, bounds.Height - 1)),
                        FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius);
                }
            }
            finally
            {
                drawingContext.Pop();
            }
        }

        /// <summary>
        /// 等比铺满并按块界裁掉溢出（蓝本的 <c>DrawCovered</c>：cover 语义 + <c>SetClip</c>）。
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

        /// <summary>
        /// 画块下方标题：每块只吃自己到邻块的那段距离，叠压陡时侧边标题省略号截断而不叠字（蓝本 <c>PaintLabel</c> 语义）。
        /// </summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="palette">当前调色板。</param>
        /// <param name="text">标题文字。</param>
        /// <param name="bounds">块位置。</param>
        /// <param name="alpha">0..255 的淡化值。</param>
        /// <param name="focused">是否聚焦块。</param>
        /// <param name="step">该块的步进宽。</param>
        protected virtual void PaintLabel(DrawingContext drawingContext, FluentPalette palette, string text,
            Rect bounds, double alpha, bool focused, double step)
        {
            double allowed = Math.Max(28, step);
            Color token = focused ? palette.TextFillPrimary : palette.TextFillSecondary;
            double labelAlpha = focused ? alpha : Math.Max(0.0, alpha - 60.0);
            SolidColorBrush brush = new SolidColorBrush(Color.FromArgb(ToAlphaByte(labelAlpha), token.R, token.G, token.B));
            FontWeight weight = focused ? FontWeights.SemiBold : FontWeights.Normal;
            FormattedText formatted = FluentPainting.Text(text, brush, FluentTypography.Text,
                FluentTypography.BodySize, weight, allowed, TextAlignment.Center, this);
            FluentPainting.DrawCentered(drawingContext, formatted,
                new Point(bounds.Left + bounds.Width / 2, bounds.Bottom + 4 + 9));
        }

        /// <summary>
        /// 点在哪块上，空条带返回 -1。保留蓝本原算法：步进按满尺寸块宽计、自尾向头倒序找
        /// （注意蓝本绘制才有逐块缩放步进，命中没有，这里不擅自「修正」）。
        /// </summary>
        /// <param name="location">控件坐标。</param>
        /// <returns>块下标或 -1。</returns>
        protected virtual int HitTest(Point location)
        {
            double offset = (double)GetValue(OffsetProperty);
            double width = ItemSize.Width;
            double step = Math.Max(1, Math.Round(width * (Overlap / 100.0)));
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                double distance = i - offset;
                double away = Math.Abs(distance);
                double scale = Math.Pow(NeighbourScale / 100.0, away);
                double tileWidth = Math.Max(1, Math.Round(width * scale));
                double tileHeight = Math.Max(1, Math.Round(ItemSize.Height * scale));
                double centreX = ActualWidth / 2 + Math.Round(step * distance);
                Rect bounds = new Rect(centreX - tileWidth / 2, (ClientHeight() - tileHeight) / 2, tileWidth, tileHeight);
                if (bounds.Contains(location))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>按下：记录拖拽起点并捕获鼠标（蓝本靠 WinForms 隐式捕获，WPF 须显式）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled || _items.Count == 0)
            {
                return;
            }

            Point position = e.GetPosition(this);
            _dragStartX = position.X;
            _dragStartOffset = (double)GetValue(OffsetProperty);
            _dragging = false;
            Focus();
            CaptureMouse();
        }

        /// <summary>拖动：越过阈值后把鼠标位移换算成连续偏移直接推给条带（动画让位，同蓝本停表）。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!IsMouseCaptured || _items.Count == 0)
            {
                return;
            }

            double width = ItemSize.Width;
            double step = Math.Max(1, Math.Round(width * (Overlap / 100.0)));
            double moved = e.GetPosition(this).X - _dragStartX;
            if (!_dragging && Math.Abs(moved) > DragThreshold)
            {
                _dragging = true;
                BeginAnimation(OffsetProperty, null);
            }

            if (!_dragging)
            {
                return;
            }

            double target = _dragStartOffset - moved / step;
            SetValue(OffsetProperty, Math.Max(0.0, Math.Min(Math.Max(0, _items.Count - 1), target)));
        }

        /// <summary>松开：拖过就取整吸附（吸附结果没变则补一段归位动画，同蓝本），没拖就命中选中并抛 <see cref="ItemClicked"/>。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);

            // 先落标志再放捕获：ReleaseMouseCapture 会同步回调 OnLostMouseCapture，不能让它误当成外部抢走收尾
            bool wasDragging = _dragging;
            _dragging = false;
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }

            if (wasDragging)
            {
                SnapDrag();
                return;
            }

            int hit = HitTest(e.GetPosition(this));
            if (hit >= 0)
            {
                if (hit != SelectedIndex)
                {
                    SelectedIndex = hit;
                }

                OnItemClicked(EventArgs.Empty);
            }
        }

        /// <summary>捕获被外部抢走（切窗口、系统弹窗）时按松手收尾，免得条带停在半格、拖拽标志一直粘着。</summary>
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            SnapDrag();
        }

        /// <summary>把当前偏移吸附到整格；吸附结果与当前选中一致时补一段归位动画（同蓝本）。</summary>
        private void SnapDrag()
        {
            int snapped = (int)Math.Round((double)GetValue(OffsetProperty));
            snapped = Math.Max(0, Math.Min(_items.Count - 1, snapped));
            if (snapped == SelectedIndex)
            {
                AnimateTo(snapped);
            }
            else
            {
                SelectedIndex = snapped;
            }
        }

        /// <summary>滚轮：与蓝本一致，向下滚向下一块、向上滚向上一块（蓝本不吞事件，这里吞掉以免外层滚动争轮）。</summary>
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            Step(e.Delta < 0 ? 1 : -1);
            e.Handled = true;
        }

        /// <summary>键盘：左 / 右逐块，Home / End 到两端（蓝本的 <c>IsInputKey</c> 在 WPF 无需对应物）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Left)
            {
                SelectPrevious();
                e.Handled = true;
            }
            else if (e.Key == Key.Right)
            {
                SelectNext();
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

        /// <summary>移出后恢复默认指针，对应蓝本的 <c>OnMouseLeave</c>（蓝本只清光标，不清别的状态）。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Arrow;
        }

        /// <summary>把条带动画到目标下标（蓝本的 <c>AnimateTo</c>，提升为覆写点）：三次缓出，时长取 <see cref="TransitionDuration"/>。</summary>
        /// <param name="target">目标下标；负值表示复位到 0。</param>
        protected virtual void AnimateTo(int target)
        {
            if (target < 0)
            {
                SetOffsetDirect(0.0);
                return;
            }

            double from = (double)GetValue(OffsetProperty);
            if (Math.Abs(from - target) < AnimationEpsilon)
            {
                SetOffsetDirect(target);
                return;
            }

            if (TransitionDuration <= 0)
            {
                SetOffsetDirect(target);
                return;
            }

            DoubleAnimation animation = new DoubleAnimation((double)target, new Duration(TimeSpan.FromMilliseconds(TransitionDuration)));
            animation.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(OffsetProperty, animation);
        }

        /// <summary>蓝本的 <c>ClientHeight()</c>：显示标题时从底部扣掉 <see cref="LabelBand"/>。</summary>
        /// <returns>块排布可用的视觉高。</returns>
        protected virtual double ClientHeight()
        {
            double reserved = ShowLabels ? LabelBand : 0;
            return Math.Max(1, ActualHeight - reserved);
        }

        /// <summary>集合变化回调：夹回选区并把偏移直接落到夹取结果（蓝本此路径不动画），对应显式 <c>IFluentCoverOwner</c> 实现。</summary>
        void IFluentCoverOwner.CoverItemsChanged()
        {
            if (SelectedIndex >= _items.Count)
            {
                int fallback = _items.Count - 1;
                _syncedOffset = Math.Max(0, fallback);
                _syncingSelection = true;
                try
                {
                    SelectedIndex = fallback;
                }
                finally
                {
                    _syncingSelection = false;
                }
            }
            else if (SelectedIndex < 0 && _items.Count > 0)
            {
                _syncedOffset = 0;
                _syncingSelection = true;
                try
                {
                    SelectedIndex = 0;
                }
                finally
                {
                    _syncingSelection = false;
                }
            }

            InvalidateVisual();
        }

        /// <summary>蓝本的 <c>Step</c>：无选中时向后取首块、向前取末块，其余夹到两端。</summary>
        private void Step(int delta)
        {
            int count = _items.Count;
            if (count == 0)
            {
                return;
            }

            int target = SelectedIndex < 0
                ? (delta > 0 ? 0 : count - 1)
                : Math.Max(0, Math.Min(count - 1, SelectedIndex + delta));
            if (target != SelectedIndex)
            {
                SelectedIndex = target;
            }
        }

        /// <summary>停掉动画并把偏移直接写到指定值（蓝本的 <c>_offset = ...; _animTimer.Stop()</c>）。</summary>
        private void SetOffsetDirect(double value)
        {
            BeginAnimation(OffsetProperty, null);
            SetValue(OffsetProperty, value);
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCoverFlow flow = (FluentCoverFlow)d;
            int target = (int)e.NewValue;
            if (flow._syncingSelection)
            {
                flow.SetOffsetDirect(flow._syncedOffset);
            }
            else
            {
                flow.AnimateTo(target);
            }

            flow.OnSelectedIndexChanged(EventArgs.Empty);
        }

        private static object CoerceSelectedIndex(DependencyObject d, object baseValue)
        {
            FluentCoverFlow flow = (FluentCoverFlow)d;
            int value = (int)baseValue;
            if (value < 0 || flow._items.Count == 0)
            {
                return -1;
            }

            return Math.Min(value, flow._items.Count - 1);
        }

        private static object CoerceItemSize(DependencyObject d, object baseValue)
        {
            Size size = (Size)baseValue;
            return new Size(Math.Max(MinimumItemSize, size.Width), Math.Max(MinimumItemSize, size.Height));
        }

        private static object CoerceOverlap(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(6, Math.Min(100, value));
        }

        private static object CoerceNeighbourScale(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(MinimumNeighbourScale, Math.Min(100, value));
        }

        private static object CoercePerspective(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(0, Math.Min(MaximumPerspective, value));
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            return Math.Max(0, (int)baseValue);
        }

        private static byte ToAlphaByte(double alpha)
        {
            long rounded = (long)Math.Round(alpha);
            if (rounded < 0)
            {
                return 0;
            }

            if (rounded > 255)
            {
                return 255;
            }

            return (byte)rounded;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
