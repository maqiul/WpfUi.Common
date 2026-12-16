using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 分栏容器：两块面板中间夹一条可拖动的分隔条。对应 WinformUi 的
    /// <c>FluentSplitContainer</c>（那边直接继承原生 <c>SplitContainer</c> 并自绘分隔条）。
    /// <para>
    /// WPF 里没有 <c>SplitContainer</c>，惯用等价物是「<see cref="Grid"/> + <see cref="GridSplitter"/>」，
    /// 本控件即按此实现，并把蓝本的公开语义逐项映射过来：
    /// <list type="bullet">
    /// <item><c>Panel1 / Panel2</c>（两块可放任意控件的面板）→ <see cref="Pane1"/> / <see cref="Pane2"/>
    /// 两个内容槽（模板里是 <see cref="ContentPresenter"/>，放多个元素时自行嵌一层面板）；</item>
    /// <item><c>SplitterWidth</c> → <see cref="SplitterWidth"/>（默认同为 8）；
    /// <c>Panel1MinSize / Panel2MinSize</c> → <see cref="Pane1MinSize"/> / <see cref="Pane2MinSize"/>
    /// （默认同为 25，夹住拖动与比例换算）；</item>
    /// <item><c>Orientation</c> 沿用 WPF 的 <see cref="Orientation"/>，含义与 WinForms 一致：
    /// <see cref="Orientation.Vertical"/> 表示分隔条竖直、左右分栏；</item>
    /// <item><c>SplitterRatio</c> 与 <c>SetSplitterRatio(double)</c> 原样保留（含越界抛
    /// <see cref="ArgumentOutOfRangeException"/>、尺寸未就绪时挂起等布局再算）；
    /// <c>SplitterDistance</c> 在蓝本里是可写像素距离，这里保留为只读回值，
    /// 调整一律走 <see cref="SplitterRatio"/> 或拖动，避免「像素 + 比例」两套真值互相打架；</item>
    /// <item>蓝本在 <c>SetBoundsCore</c> 里重新夹住越界的分隔条，这里由 <see cref="System.Windows.FrameworkElement.SizeChanged"/>
    /// 重算比例实现，控件变窄时不会把分隔条推出可视区；</item>
    /// <item><c>SplitterMoved</c> / <c>SplitterMoving</c> 两个事件保留为路由事件；
    /// <c>SplitterIncrement</c>（原生 SplitContainer 的步进量）在 WPF 的连续拖动模型里没有对应物，未移植；</item>
    /// <item>分隔条外观（中性底 + 中线 + 三粒圆点，蓝本 <c>OnPaint</c> 同款）改由样式绘制，
    /// 换主题时随 DynamicResource 自动跟上。</item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SplitterMoved")]
    [TemplatePart(Name = PartRoot, Type = typeof(Grid))]
    [TemplatePart(Name = PartPane1, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartPane2, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartSplitter, Type = typeof(GridSplitter))]
    [Description("Fluent 分栏容器：两块面板加一条可拖动分隔条，支持比例设置与最小尺寸夹取。")]
    public class FluentSplitContainer : Control
    {
        /// <summary>根网格的模板部件名。</summary>
        public const string PartRoot = "PART_Root";

        /// <summary>第一块面板内容位的模板部件名。</summary>
        public const string PartPane1 = "PART_Pane1";

        /// <summary>第二块面板内容位的模板部件名。</summary>
        public const string PartPane2 = "PART_Pane2";

        /// <summary>分隔条的模板部件名。</summary>
        public const string PartSplitter = "PART_Splitter";

        /// <summary>默认分隔条宽度（DIP），与 WinformUi 的 <c>SplitterWidth = 8</c> 对齐。</summary>
        public const double DefaultSplitterWidth = 8;

        /// <summary>默认面板最小尺寸（DIP），与 WinformUi 的 <c>Panel1MinSize = 25</c> 对齐。</summary>
        public const double DefaultMinSize = 25;

        private Grid _root;
        private FrameworkElement _pane1;
        private FrameworkElement _pane2;
        private GridSplitter _splitter;
        private ColumnDefinition _pane1Column;
        private ColumnDefinition _pane2Column;
        private RowDefinition _pane1Row;
        private RowDefinition _pane2Row;
        private bool _dragging;
        private bool _syncingRatio;
        private double? _pendingRatio;

        static FluentSplitContainer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentSplitContainer), new FrameworkPropertyMetadata(typeof(FluentSplitContainer)));
        }

        /// <summary>创建分栏容器。</summary>
        public FluentSplitContainer()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SizeChanged += delegate { ApplyLayout(); };
        }

        /// <summary>分隔条拖动过程中触发，对应 WinformUi 的 <c>SplitterMoving</c>。</summary>
        public static readonly RoutedEvent SplitterMovingEvent = EventManager.RegisterRoutedEvent(
            "SplitterMoving",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(FluentSplitContainer));

        /// <summary><see cref="SplitterMovingEvent"/> 的 CLR 包装。</summary>
        [Category("Fluent UI")]
        [Description("拖动分隔条过程中触发。")]
        public event RoutedEventHandler SplitterMoving
        {
            add { AddHandler(SplitterMovingEvent, value); }
            remove { RemoveHandler(SplitterMovingEvent, value); }
        }

        /// <summary>分隔条停止拖动后触发，对应 WinformUi 的 <c>SplitterMoved</c>。</summary>
        public static readonly RoutedEvent SplitterMovedEvent = EventManager.RegisterRoutedEvent(
            "SplitterMoved",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(FluentSplitContainer));

        /// <summary><see cref="SplitterMovedEvent"/> 的 CLR 包装。</summary>
        [Category("Fluent UI")]
        [Description("拖动分隔条结束后触发。")]
        public event RoutedEventHandler SplitterMoved
        {
            add { AddHandler(SplitterMovedEvent, value); }
            remove { RemoveHandler(SplitterMovedEvent, value); }
        }

        /// <summary>分栏方向：<see cref="Orientation.Vertical"/> 左右分栏，<see cref="Orientation.Horizontal"/> 上下分栏。</summary>
        [Category("Fluent UI")]
        [DefaultValue(Orientation.Vertical)]
        [Description("分栏方向：Vertical 左右分栏，Horizontal 上下分栏。")]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(Orientation),
            typeof(FluentSplitContainer),
            new FrameworkPropertyMetadata(Orientation.Vertical, FrameworkPropertyMetadataOptions.AffectsMeasure, OnOrientationChanged));

        /// <summary>分栏方向，见 <see cref="OrientationProperty"/>。</summary>
        public Orientation Orientation
        {
            get { return (Orientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>第一块（左 / 上）面板的内容，任意对象；数据对象请配 <c>ContentTemplate</c> 或自行套面板。</summary>
        [Category("Fluent UI")]
        [Description("左侧或上方面板的内容。")]
        public static readonly DependencyProperty Pane1Property = DependencyProperty.Register(
            "Pane1",
            typeof(object),
            typeof(FluentSplitContainer),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>第一块面板内容，见 <see cref="Pane1Property"/>。</summary>
        public object Pane1
        {
            get { return GetValue(Pane1Property); }
            set { SetValue(Pane1Property, value); }
        }

        /// <summary>第二块（右 / 下）面板的内容。</summary>
        [Category("Fluent UI")]
        [Description("右侧或下方面板的内容。")]
        public static readonly DependencyProperty Pane2Property = DependencyProperty.Register(
            "Pane2",
            typeof(object),
            typeof(FluentSplitContainer),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>第二块面板内容，见 <see cref="Pane2Property"/>。</summary>
        public object Pane2
        {
            get { return GetValue(Pane2Property); }
            set { SetValue(Pane2Property, value); }
        }

        /// <summary>分隔条厚度（DIP），小于 1 按 1 处理；对应蓝本的 <c>SplitterWidth</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultSplitterWidth)]
        [Description("分隔条厚度。")]
        public static readonly DependencyProperty SplitterWidthProperty = DependencyProperty.Register(
            "SplitterWidth",
            typeof(double),
            typeof(FluentSplitContainer),
            new FrameworkPropertyMetadata(DefaultSplitterWidth, FrameworkPropertyMetadataOptions.AffectsMeasure, OnGeometryParameterChanged, CoerceSplitterWidth));

        /// <summary>分隔条厚度，见 <see cref="SplitterWidthProperty"/>。</summary>
        public double SplitterWidth
        {
            get { return (double)GetValue(SplitterWidthProperty); }
            set { SetValue(SplitterWidthProperty, value); }
        }

        /// <summary>第一块面板的最小尺寸（DIP），对应蓝本的 <c>Panel1MinSize</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultMinSize)]
        [Description("第一块面板的最小宽度 / 高度。")]
        public static readonly DependencyProperty Pane1MinSizeProperty = DependencyProperty.Register(
            "Pane1MinSize",
            typeof(double),
            typeof(FluentSplitContainer),
            new FrameworkPropertyMetadata(DefaultMinSize, FrameworkPropertyMetadataOptions.AffectsMeasure, OnGeometryParameterChanged, CoercePaneMinSize));

        /// <summary>第一块面板最小尺寸，见 <see cref="Pane1MinSizeProperty"/>。</summary>
        public double Pane1MinSize
        {
            get { return (double)GetValue(Pane1MinSizeProperty); }
            set { SetValue(Pane1MinSizeProperty, value); }
        }

        /// <summary>第二块面板的最小尺寸（DIP），对应蓝本的 <c>Panel2MinSize</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultMinSize)]
        [Description("第二块面板的最小宽度 / 高度。")]
        public static readonly DependencyProperty Pane2MinSizeProperty = DependencyProperty.Register(
            "Pane2MinSize",
            typeof(double),
            typeof(FluentSplitContainer),
            new FrameworkPropertyMetadata(DefaultMinSize, FrameworkPropertyMetadataOptions.AffectsMeasure, OnGeometryParameterChanged, CoercePaneMinSize));

        /// <summary>第二块面板最小尺寸，见 <see cref="Pane2MinSizeProperty"/>。</summary>
        public double Pane2MinSize
        {
            get { return (double)GetValue(Pane2MinSizeProperty); }
            set { SetValue(Pane2MinSizeProperty, value); }
        }

        /// <summary>
        /// 分隔条在容器中的位置比例（0..1），对应蓝本的 <c>SplitterRatio</c>。
        /// 拖动分隔条会把它改写为实际位置，因此绑定本属性即可回读或预设分栏比例。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(0.5d)]
        [Description("分隔条位置比例（0 到 1）。")]
        public static readonly DependencyProperty SplitterRatioProperty = DependencyProperty.Register(
            "SplitterRatio",
            typeof(double),
            typeof(FluentSplitContainer),
            new FrameworkPropertyMetadata(0.5d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnSplitterRatioChanged, CoerceSplitterRatio));

        /// <summary>分隔条位置比例，见 <see cref="SplitterRatioProperty"/>。</summary>
        public double SplitterRatio
        {
            get { return (double)GetValue(SplitterRatioProperty); }
            set { SetValue(SplitterRatioProperty, value); }
        }

        /// <summary><see cref="SplitterDistance"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        private static readonly DependencyPropertyKey SplitterDistancePropertyKey = DependencyProperty.RegisterReadOnly(
            "SplitterDistance",
            typeof(double),
            typeof(FluentSplitContainer),
            new PropertyMetadata(0d));

        /// <summary>分隔条像素距离依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty SplitterDistanceProperty = SplitterDistancePropertyKey.DependencyProperty;

        /// <summary>第一块面板当前占用的像素距离（DIP），由比例与当前尺寸算出。</summary>
        [Browsable(false)]
        public double SplitterDistance
        {
            get { return (double)GetValue(SplitterDistanceProperty); }
        }

        /// <summary>按蓝本语义设置分栏比例：越界抛异常，尺寸未就绪时挂起、布局回来后自动生效。</summary>
        /// <param name="ratio">新的分隔条位置比例，取值 0 到 1。</param>
        public void SetSplitterRatio(double ratio)
        {
            if (double.IsNaN(ratio) || ratio < 0d || ratio > 1d)
            {
                throw new ArgumentOutOfRangeException("ratio");
            }

            _pendingRatio = ratio;
            ApplyLayout();
        }

        /// <summary>模板就位后接管网格：建行列、摆放两个面板与分隔条，并挂上拖动事件。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_splitter != null)
            {
                _splitter.DragDelta -= OnSplitterDragDelta;
                _splitter.DragCompleted -= OnSplitterDragCompleted;
            }

            _root = GetTemplateChild(PartRoot) as Grid;
            _pane1 = GetTemplateChild(PartPane1) as FrameworkElement;
            _pane2 = GetTemplateChild(PartPane2) as FrameworkElement;
            _splitter = GetTemplateChild(PartSplitter) as GridSplitter;

            if (_splitter != null)
            {
                _splitter.DragDelta += OnSplitterDragDelta;
                _splitter.DragCompleted += OnSplitterDragCompleted;
            }

            EnsureDefinitions();
            ApplyLayout();
        }

        /// <summary>
        /// 有限面积内铺满，面积未限时按内容的自然尺寸申请，返回的期望尺寸恒为有限值。
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size desired = base.MeasureOverride(availableSize);
            return new Size(Resolved(availableSize.Width, desired.Width), Resolved(availableSize.Height, desired.Height));
        }

        /// <summary>摆放模板后按当前尺寸重算分隔条位置（等价于蓝本在 <c>SetBoundsCore</c> 里重新夹取）。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Size arranged = base.ArrangeOverride(finalSize);
            ApplyLayout();
            return arranged;
        }

        /// <summary>宿主给了有限约束就照约束走，没给则用内容的自然尺寸。</summary>
        private static double Resolved(double available, double natural)
        {
            if (double.IsNaN(available) || double.IsPositiveInfinity(available))
            {
                return double.IsNaN(natural) || double.IsPositiveInfinity(natural) ? 0 : Math.Max(0, natural);
            }

            return Math.Max(0, available);
        }

        /// <summary>
        /// 按方向准备网格：方向栏（列或行）分成「面板 / 分隔条 / 面板」三段，
        /// 另一轴收成一段，并把两个面板与分隔条挂到对应位置。
        /// </summary>
        private void EnsureDefinitions()
        {
            Grid root = _root;
            if (root == null)
            {
                return;
            }

            _pane1Column = null;
            _pane2Column = null;
            _pane1Row = null;
            _pane2Row = null;

            bool columns = Orientation == Orientation.Vertical;
            root.ColumnDefinitions.Clear();
            root.RowDefinitions.Clear();

            if (columns)
            {
                _pane1Column = new ColumnDefinition();
                ColumnDefinition splitterColumn = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) };
                _pane2Column = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
                root.ColumnDefinitions.Add(_pane1Column);
                root.ColumnDefinitions.Add(splitterColumn);
                root.ColumnDefinitions.Add(_pane2Column);
                root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            }
            else
            {
                _pane1Row = new RowDefinition();
                _pane2Row = new RowDefinition { Height = new GridLength(1, GridUnitType.Star) };
                root.RowDefinitions.Add(_pane1Row);
                root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) });
                root.RowDefinitions.Add(_pane2Row);
                root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            if (_pane1 != null)
            {
                Grid.SetColumn(_pane1, 0);
                Grid.SetRow(_pane1, 0);
            }

            if (_pane2 != null)
            {
                Grid.SetColumn(_pane2, columns ? 2 : 0);
                Grid.SetRow(_pane2, columns ? 0 : 2);
            }

            if (_splitter != null)
            {
                Grid.SetColumn(_splitter, columns ? 1 : 0);
                Grid.SetRow(_splitter, columns ? 0 : 1);
                _splitter.ResizeBehavior = GridResizeBehavior.PreviousAndNext;
                _splitter.ResizeDirection = columns ? GridResizeDirection.Columns : GridResizeDirection.Rows;
            }
        }

        /// <summary>把比例换算成第一块的像素尺寸，并按两侧最小尺寸夹取后写回网格。</summary>
        private void ApplyLayout()
        {
            if (_root == null)
            {
                return;
            }

            // 尺寸就绪后才能把挂起的比例落成像素，否则按原样等下一次布局
            if (_pendingRatio.HasValue && ActualWidth > 0 && ActualHeight > 0)
            {
                double pending = _pendingRatio.Value;
                _pendingRatio = null;
                _syncingRatio = true;
                SetCurrentValue(SplitterRatioProperty, pending);
                _syncingRatio = false;
            }

            bool columns = Orientation == Orientation.Vertical;
            double total = columns ? ActualWidth : ActualHeight;
            if (total <= 0)
            {
                return;
            }

            double distance = ResolveDistance(total, columns);
            double maximum = Math.Max(Pane1MinSize, total - SplitterWidth - Pane2MinSize);
            if (columns)
            {
                if (_pane1Column != null)
                {
                    _pane1Column.Width = new GridLength(distance);
                    _pane1Column.MinWidth = Pane1MinSize;
                    _pane1Column.MaxWidth = maximum;
                }

                if (_pane2Column != null)
                {
                    _pane2Column.MinWidth = Pane2MinSize;
                }

                if (_splitter != null)
                {
                    _splitter.Width = SplitterWidth;
                    _splitter.MinWidth = SplitterWidth;
                    _splitter.Height = double.NaN;
                }
            }
            else
            {
                if (_pane1Row != null)
                {
                    _pane1Row.Height = new GridLength(distance);
                    _pane1Row.MinHeight = Pane1MinSize;
                    _pane1Row.MaxHeight = maximum;
                }

                if (_pane2Row != null)
                {
                    _pane2Row.MinHeight = Pane2MinSize;
                }

                if (_splitter != null)
                {
                    _splitter.Height = SplitterWidth;
                    _splitter.MinHeight = SplitterWidth;
                    _splitter.Width = double.NaN;
                }
            }

            SetValue(SplitterDistancePropertyKey, distance);
        }

        /// <summary>
        /// 当前分隔条像素距离：拖动中取网格里的实际值（否则会把用户刚拖出的位置拽回去），
        /// 其余情况按 <see cref="SplitterRatio"/> 换算并用两侧最小尺寸夹取。
        /// </summary>
        private double ResolveDistance(double total, bool columns)
        {
            if (_dragging)
            {
                double actual = columns
                    ? (_pane1Column != null ? _pane1Column.ActualWidth : double.NaN)
                    : (_pane1Row != null ? _pane1Row.ActualHeight : double.NaN);
                if (!double.IsNaN(actual))
                {
                    return Math.Max(0, actual);
                }
            }

            double maximum = total - SplitterWidth - Pane2MinSize;
            double lower = Math.Max(0, Math.Min(Pane1MinSize, maximum));
            double upper = Math.Max(lower, maximum);
            return Math.Max(lower, Math.Min(upper, total * SplitterRatio));
        }

        private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentSplitContainer container = (FluentSplitContainer)d;
            container.EnsureDefinitions();
            container.ApplyLayout();
        }

        private static void OnGeometryParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentSplitContainer container = (FluentSplitContainer)d;
            container.ApplyLayout();
        }

        private static void OnSplitterRatioChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentSplitContainer container = (FluentSplitContainer)d;
            if (container._syncingRatio)
            {
                return;
            }

            container._pendingRatio = null;
            container.ApplyLayout();
        }

        /// <summary>面板最小尺寸的强制回调：负值归 0；NaN 与无穷谈不上「最小」，也归 0，否则列宽会被写成非法值。</summary>
        private static object CoercePaneMinSize(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return value > 0 && !double.IsInfinity(value) ? value : 0d;
        }

        private static object CoerceSplitterWidth(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            // 正无穷同样不能落到 Width/MaxWidth 上，和 NaN 一起退回默认厚度
            return double.IsNaN(value) || double.IsInfinity(value) || value < 1 ? DefaultSplitterWidth : value;
        }

        private static object CoerceSplitterRatio(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value) || value < 0d)
            {
                return 0d;
            }

            return value > 1d ? 1d : value;
        }

        private void OnSplitterDragDelta(object sender, DragDeltaEventArgs e)
        {
            _dragging = true;
            RaiseEvent(new RoutedEventArgs(SplitterMovingEvent, this));
        }

        private void OnSplitterDragCompleted(object sender, DragCompletedEventArgs e)
        {
            _dragging = false;

            bool columns = Orientation == Orientation.Vertical;
            double total = columns ? ActualWidth : ActualHeight;
            if (total > 0)
            {
                double distance = ResolveDistance(total, columns);
                _syncingRatio = true;
                SetCurrentValue(SplitterRatioProperty, Math.Max(0d, Math.Min(1d, distance / total)));
                _syncingRatio = false;
                SetValue(SplitterDistancePropertyKey, distance);
            }

            RaiseEvent(new RoutedEventArgs(SplitterMovedEvent, this));
        }
    }
}
