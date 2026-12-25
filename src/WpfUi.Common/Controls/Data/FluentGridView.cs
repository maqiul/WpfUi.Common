using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentGridView.ItemClicked"/> 的参数，对应蓝本的 <c>FluentGridViewItemClickEventArgs</c>。
    /// </summary>
    public class FluentGridViewItemClickEventArgs : EventArgs
    {
        /// <summary>创建事件参数。</summary>
        /// <param name="index">被点击条目在列表中的下标。</param>
        /// <param name="item">被点击的数据条目。</param>
        public FluentGridViewItemClickEventArgs(int index, object item)
        {
            Index = index;
            Item = item;
        }

        /// <summary>被点击条目的下标。</summary>
        public int Index { get; private set; }

        /// <summary>被点击的数据条目。</summary>
        public object Item { get; private set; }
    }

    /// <summary>
    /// Fluent 图块网格，对应蓝本的 <c>FluentGridView</c>（图块网格、单选、滚动、键盘导航）。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>FluentControlBase</c> 全自绘：手工栅格度量 <c>ComputeGridMetrics</c>、
    /// 滚动偏移 <c>_scrollOffset</c>、命中测试 <c>HitTestIndex</c>、键盘 <c>OnKeyDown</c>）：
    /// <list type="bullet">
    /// <item><description>自绘网格 → 派生 <see cref="ListBox"/> + <c>WrapPanel</c> 面板：换行、滚动条、
    /// 滚轮、上下/左右/Home/End 键盘导航与 <c>EnsureVisible</c> 全部交给原生 Selector 机制。</description></item>
    /// <item><description><c>ItemsSource</c>/<c>DataSource</c> → <see cref="ItemsControl.ItemsSourceProperty"/>；
    /// <c>DataSource</c> 保留为同名别名属性。蓝本的 <c>Items</c> 赋值在 WPF 里即 <c>Items</c>/<c>ItemsSource</c> 本体。</description></item>
    /// <item><description><c>DisplayMember</c> → 同名依赖属性（自取属性路径，不与 <c>ItemTemplate</c> 冲突）；
    /// <c>ValueMember</c> → 同名依赖属性，写穿到原生 <see cref="Selector.SelectedValuePathProperty"/>；
    /// <c>SelectedValue</c> 由原生 <see cref="Selector"/> 直接提供；<c>DataMember</c> → 同名依赖属性，数据源是 DataSet 时按表名选表。</description></item>
    /// <item><description><c>TextSelector</c> / <c>IconSelector</c> → 同名依赖属性；取字优先级与蓝本一致：
    /// TextSelector &gt; DisplayMember 路径反射 &gt; <c>ToString()</c>。</description></item>
    /// <item><description><c>TileSize</c>（&lt; 24 收敛）/ <c>Spacing</c>（&lt; 0 收敛，上限 <c>MaxSpacing</c>）/ <c>StretchTiles</c> → 同名依赖属性；
    /// 蓝本 <c>ComputeGridMetrics</c> 的列数与单元宽算法原样移植（DIP 即逻辑像素，无需 Scale），
    /// 结果发布为只读属性 <see cref="ComputedTileWidth"/> 等，由条目容器样式消费。</description></item>
    /// <item><description><c>PaintTile</c> 可覆写 → <see cref="FluentGridViewItem.PaintTile"/> 保护虚方法
    /// （在模板底层追加绘制）；整体换外观更推荐替换 <c>ItemContainerStyle</c>。</description></item>
    /// <item><description><c>SelectedIndexChanged</c> / <c>ItemClicked</c> → 同名 CLR 事件；
    /// <c>RefreshItems</c> → 同名方法（<c>Items</c> 用 <c>Items.Refresh()</c>，<c>ItemsSource</c> 用摘挂重绑）。</description></item>
    /// </list>
    /// 注意：<c>WrapPanel</c> 面板不做条目虚拟化（原生 VirtualizingStackPanel 才做），与蓝本的
    /// 「只画可见行」相比在极端数据量下更贵，但外观语义与蓝本一致且样式可换。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 图块网格；WrapPanel 排布圆角图块，支持 ItemsSource 绑定与图块尺寸/间距设置。")]
    public class FluentGridView : ListBox
    {
        static FluentGridView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentGridView), new FrameworkPropertyMetadata(typeof(FluentGridView)));
            CornerRadiusProperty = FluentListBox.CornerRadiusProperty.AddOwner(typeof(FluentGridView));
        }

        /// <summary>创建图块网格。</summary>
        public FluentGridView()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            SizeChanged += delegate { UpdateTileMetrics(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };

            // 蓝本在 MouseUp 命中图块时触发 ItemClicked；这里在冒泡阶段找条目容器
            AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(OnGridItemMouseUp));
        }

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public static readonly DependencyProperty CornerRadiusProperty;

        /// <summary>外壳圆角。</summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>单个图块的尺寸，对应蓝本的 <c>TileSize</c>；宽高小于 24 时自动收敛（蓝本同款下限）。</summary>
        [Category("Layout")]
        [Description("单个图块的尺寸；小于 24 的宽高会被收敛到 24。")]
        public static readonly DependencyProperty TileSizeProperty = DependencyProperty.Register(
            "TileSize",
            typeof(Size),
            typeof(FluentGridView),
            new FrameworkPropertyMetadata(new Size(88, 88), FrameworkPropertyMetadataOptions.AffectsMeasure, OnTileMetricsChanged, CoerceTileSize));

        /// <summary>单个图块的尺寸。</summary>
        public Size TileSize
        {
            get { return (Size)GetValue(TileSizeProperty); }
            set { SetValue(TileSizeProperty, value); }
        }

        /// <summary>图块间距的上限（DIP）：再大就会把半间距外边距加成无穷，布局直接抛 DesiredSize。</summary>
        public const double MaxSpacing = 4096;

        /// <summary>图块间距，对应蓝本的 <c>Spacing</c>；负值与非有限值收敛为 0，上限 <see cref="MaxSpacing"/>。</summary>
        [Category("Layout")]
        [Description("图块之间的间距；负值与 NaN / 无穷按 0 处理，超过上限按上限。")]
        public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
            "Spacing",
            typeof(double),
            typeof(FluentGridView),
            new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsMeasure, OnTileMetricsChanged, CoerceSpacing));

        /// <summary>图块间距。</summary>
        public double Spacing
        {
            get { return (double)GetValue(SpacingProperty); }
            set { SetValue(SpacingProperty, value); }
        }

        /// <summary>是否用整行铺满图块，对应蓝本的 <c>StretchTiles</c>；false 时保持 <see cref="TileSize"/> 宽度。</summary>
        [Category("Layout")]
        [DefaultValue(true)]
        [Description("用整行铺满整块图块，而不是保持固定图块宽度。")]
        public static readonly DependencyProperty StretchTilesProperty = DependencyProperty.Register(
            "StretchTiles",
            typeof(bool),
            typeof(FluentGridView),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure, OnTileMetricsChanged));

        /// <summary>是否用整行铺满图块。</summary>
        public bool StretchTiles
        {
            get { return (bool)GetValue(StretchTilesProperty); }
            set { SetValue(StretchTilesProperty, value); }
        }

        /// <summary>文字委托选择器，对应蓝本的 <c>TextSelector</c>；优先级高于 <see cref="DisplayMember"/>。</summary>
        [Category("Data")]
        [Description("条目文字的委托选择器；留空则按 DisplayMember 路径或 ToString 取字。")]
        public static readonly DependencyProperty TextSelectorProperty = DependencyProperty.Register(
            "TextSelector",
            typeof(Func<object, string>),
            typeof(FluentGridView),
            new PropertyMetadata(null, OnSelectorChanged));

        /// <summary>文字委托选择器。</summary>
        public Func<object, string> TextSelector
        {
            get { return GetValue(TextSelectorProperty) as Func<object, string>; }
            set { SetValue(TextSelectorProperty, value); }
        }

        /// <summary>图标委托选择器，对应蓝本的 <c>IconSelector</c>；返回 <see cref="SymbolRegular.Empty"/> 时该图块不画图标。</summary>
        [Category("Data")]
        [Description("条目图标的委托选择器；绘制在标题上方。")]
        public static readonly DependencyProperty IconSelectorProperty = DependencyProperty.Register(
            "IconSelector",
            typeof(Func<object, SymbolRegular>),
            typeof(FluentGridView),
            new PropertyMetadata(null, OnSelectorChanged));

        /// <summary>图标委托选择器。</summary>
        public Func<object, SymbolRegular> IconSelector
        {
            get { return GetValue(IconSelectorProperty) as Func<object, SymbolRegular>; }
            set { SetValue(IconSelectorProperty, value); }
        }

        /// <summary>取字属性路径，对应蓝本的 <c>DisplayMember</c>。不走原生 <c>DisplayMemberPath</c>，
        /// 以免与自定义图块模板互斥；取字规则与蓝本的 ListBinding.GetItemText 相同（支持点分路径）。</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("图块标题取字的属性路径，等价于 WinformUi 的 DisplayMember。")]
        public static readonly DependencyProperty DisplayMemberProperty = DependencyProperty.Register(
            "DisplayMember",
            typeof(string),
            typeof(FluentGridView),
            new PropertyMetadata(string.Empty, OnSelectorChanged));

        /// <summary>取字属性路径。</summary>
        public string DisplayMember
        {
            get { return (string)GetValue(DisplayMemberProperty); }
            set { SetValue(DisplayMemberProperty, value ?? string.Empty); }
        }

        /// <summary>取值属性路径，对应蓝本的 <c>ValueMember</c>；写穿到原生 <see cref="Selector.SelectedValuePathProperty"/>。</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("SelectedValue 取值的属性路径，等价于 WinformUi 的 ValueMember。")]
        public static readonly DependencyProperty ValueMemberProperty = DependencyProperty.Register(
            "ValueMember",
            typeof(string),
            typeof(FluentGridView),
            new PropertyMetadata(string.Empty, OnValueMemberChanged));

        /// <summary>取值属性路径。</summary>
        public string ValueMember
        {
            get { return (string)GetValue(ValueMemberProperty); }
            set { SetValue(ValueMemberProperty, value ?? string.Empty); }
        }

        /// <summary>
        /// 数据源别名，对应蓝本的 <c>DataSource</c>：普通集合转交 <see cref="ItemsControl.ItemsSourceProperty"/>，
        /// DataTable / DataSet 配合 <see cref="DataMember"/> 展平；解析不出集合的类型按蓝本语义抛 <see cref="InvalidOperationException"/>。
        /// </summary>
        [Category("Data")]
        [Browsable(false)]
        [Description("数据源；按蓝本语义解析后写入 ItemsSource。")]
        public object DataSource
        {
            get { return _rawDataSource; }
            set
            {
                if (!Equals(_rawDataSource, value))
                {
                    _rawDataSource = value;
                    Rebind();
                }
            }
        }

        private object _rawDataSource;
        private string _dataMember = string.Empty;

        /// <summary>数据源是 DataSet 时要用的表名，对应蓝本的 <c>DataMember</c>。</summary>
        [Category("Data")]
        [DefaultValue("")]
        [RefreshProperties(RefreshProperties.Repaint)]
        public string DataMember
        {
            get { return _dataMember; }
            set
            {
                string next = value ?? string.Empty;
                if (_dataMember != next)
                {
                    _dataMember = next;
                    Rebind();
                }
            }
        }

        /// <summary>按 <see cref="DataSource"/> / <see cref="DataMember"/> 重新解析一次并写回 ItemsSource。</summary>
        private void Rebind()
        {
            IEnumerable resolved = FluentListBinding.Resolve(_rawDataSource, _dataMember);
            if (_rawDataSource != null && resolved == null)
            {
                throw new InvalidOperationException("DataSource 必须是 IEnumerable / IListSource / DataTable / DataSet（WPF 下请直接使用 ItemsSource）。");
            }

            SetCurrentValue(ItemsSourceProperty, resolved);
        }

        private static readonly DependencyPropertyKey ComputedTileWidthPropertyKey = DependencyProperty.RegisterReadOnly(
            "ComputedTileWidth",
            typeof(double),
            typeof(FluentGridView),
            new PropertyMetadata(88.0));

        /// <summary>计算图块宽度的依赖属性标识（只读）。</summary>
        public static readonly DependencyProperty ComputedTileWidthProperty = ComputedTileWidthPropertyKey.DependencyProperty;

        /// <summary>当前布局下每个图块的实际宽度（蓝本 <c>ComputeGridMetrics</c> 的结果）。</summary>
        [Browsable(false)]
        public double ComputedTileWidth
        {
            get { return (double)GetValue(ComputedTileWidthProperty); }
        }

        private static readonly DependencyPropertyKey ComputedTileHeightPropertyKey = DependencyProperty.RegisterReadOnly(
            "ComputedTileHeight",
            typeof(double),
            typeof(FluentGridView),
            new PropertyMetadata(88.0));

        /// <summary>计算图块高度的依赖属性标识（只读）。</summary>
        public static readonly DependencyProperty ComputedTileHeightProperty = ComputedTileHeightPropertyKey.DependencyProperty;

        /// <summary>当前布局下每个图块的实际高度。</summary>
        [Browsable(false)]
        public double ComputedTileHeight
        {
            get { return (double)GetValue(ComputedTileHeightProperty); }
        }

        private static readonly DependencyPropertyKey ComputedTileMarginPropertyKey = DependencyProperty.RegisterReadOnly(
            "ComputedTileMargin",
            typeof(Thickness),
            typeof(FluentGridView),
            new PropertyMetadata(new Thickness(3)));

        /// <summary>计算图块外边距的依赖属性标识（只读）。</summary>
        public static readonly DependencyProperty ComputedTileMarginProperty = ComputedTileMarginPropertyKey.DependencyProperty;

        /// <summary>图块四周的外边距：一个单元占的推进量，条目宽高加上一圈 <see cref="ComputedTileMargin"/>。</summary>
        [Browsable(false)]
        public Thickness ComputedTileMargin
        {
            get { return (Thickness)GetValue(ComputedTileMarginProperty); }
        }

        private static readonly DependencyPropertyKey ComputedCellWidthPropertyKey = DependencyProperty.RegisterReadOnly(
            "ComputedCellWidth",
            typeof(double),
            typeof(FluentGridView),
            new PropertyMetadata(94.0));

        internal static readonly DependencyProperty ComputedCellWidthProperty = ComputedCellWidthPropertyKey.DependencyProperty;

        /// <summary>横向一个格子的推进量（图块宽 + 间距），<see cref="VirtualWrapPanel"/> 按它排行。</summary>
        internal double ComputedCellWidth
        {
            get { return (double)GetValue(ComputedCellWidthProperty); }
        }

        private static readonly DependencyPropertyKey ComputedCellHeightPropertyKey = DependencyProperty.RegisterReadOnly(
            "ComputedCellHeight",
            typeof(double),
            typeof(FluentGridView),
            new PropertyMetadata(94.0));

        internal static readonly DependencyProperty ComputedCellHeightProperty = ComputedCellHeightPropertyKey.DependencyProperty;

        /// <summary>纵向一个格子的推进量（图块高 + 间距）。</summary>
        internal double ComputedCellHeight
        {
            get { return (double)GetValue(ComputedCellHeightProperty); }
        }

        private static readonly DependencyPropertyKey ComputedTileColumnsPropertyKey = DependencyProperty.RegisterReadOnly(
            "ComputedTileColumns",
            typeof(int),
            typeof(FluentGridView),
            new PropertyMetadata(1));

        internal static readonly DependencyProperty ComputedTileColumnsProperty = ComputedTileColumnsPropertyKey.DependencyProperty;

        /// <summary>当前布局的列数： StretchTiles 的图块宽就是按它算的，面板必须用同一个数才不会错位。</summary>
        internal int ComputedTileColumns
        {
            get { return (int)GetValue(ComputedTileColumnsProperty); }
        }

        /// <summary>选中项下标变化后触发，命名对齐蓝本的 <c>SelectedIndexChanged</c>。</summary>
        [Category("Behavior")]
        [Description("SelectedIndex 变化后触发。")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>左键在图块上抬起后触发，命名对齐蓝本的 <c>ItemClicked</c>。</summary>
        [Category("Behavior")]
        [Description("图块被左键点击后触发。")]
        public event EventHandler<FluentGridViewItemClickEventArgs> ItemClicked;

        /// <summary>触发 <see cref="ItemClicked"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnItemClicked(FluentGridViewItemClickEventArgs e)
        {
            EventHandler<FluentGridViewItemClickEventArgs> handler = ItemClicked;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>取条目用于显示的文字：优先 <see cref="TextSelector"/>，其次 <see cref="DisplayMember"/> 路径，最后 <c>ToString()</c>。</summary>
        /// <param name="item">数据条目。</param>
        /// <returns>图块标题文字。</returns>
        public string GetItemText(object item)
        {
            Func<object, string> selector = TextSelector;
            if (selector != null)
            {
                return selector(item) ?? string.Empty;
            }

            string path = DisplayMember;
            if (item != null && !string.IsNullOrEmpty(path))
            {
                object value = ReadPath(item, path);
                return value == null ? string.Empty : value.ToString();
            }

            return item == null ? string.Empty : item.ToString();
        }

        /// <summary>取条目的图块图标：仅由 <see cref="IconSelector"/> 决定，未设时返回 <see cref="SymbolRegular.Empty"/>。</summary>
        /// <param name="item">数据条目。</param>
        /// <returns>图标符号。</returns>
        public SymbolRegular GetItemSymbol(object item)
        {
            Func<object, SymbolRegular> selector = IconSelector;
            return selector != null ? selector(item) : SymbolRegular.Empty;
        }

        /// <summary>重新解析数据并刷新全部图块，对应蓝本的 <c>RefreshItems</c>（绑定列表原地变化后调用）。
        /// 蓝本直接重画，WPF 里绑定列表没有就地重画入口：<c>Items</c> 自有用 <c>ItemCollection.Refresh()</c>，
        /// 挂 <see cref="ItemsControl.ItemsSourceProperty"/> 时改为摘除再挂回（选中下标会尽量保留）。</summary>
        public void RefreshItems()
        {
            if (ItemsSource == null)
            {
                if (Items.Count > 0)
                {
                    Items.Refresh();
                }
            }
            else
            {
                int keepIndex = SelectedIndex;
                IEnumerable source = ItemsSource;
                ItemsSource = null;
                ItemsSource = source;
                if (keepIndex >= 0 && keepIndex < Items.Count && SelectedIndex != keepIndex)
                {
                    SelectedIndex = keepIndex;
                }
            }

            UpdateTileMetrics();
        }

        /// <summary>条目容器换成 <see cref="FluentGridViewItem"/>。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentGridViewItem();
        }

        /// <summary>手工写进 XAML 的容器原样使用。</summary>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentGridViewItem;
        }

        /// <summary>生成容器时写入选择器解析出的标题与图标。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            FluentGridViewItem container = element as FluentGridViewItem;
            if (container != null)
            {
                container.SetCurrentValue(FluentGridViewItem.TileTextProperty, GetItemText(item));
                container.SetCurrentValue(FluentGridViewItem.TileSymbolProperty, GetItemSymbol(item));
            }
        }

        /// <summary>数据源切换后重算图块度量。</summary>
        protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
        {
            base.OnItemsSourceChanged(oldValue, newValue);
            UpdateTileMetrics();
        }

        /// <summary>选中下标变化时补发蓝本语义的 <see cref="SelectedIndexChanged"/>。</summary>
        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            if (SelectedIndex != _lastRaisedIndex)
            {
                _lastRaisedIndex = SelectedIndex;
                EventHandler handler = SelectedIndexChanged;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        private int _lastRaisedIndex = -1;

        private void OnGridItemMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            FluentGridViewItem container = FindItemContainer(e.OriginalSource as DependencyObject);
            if (container == null)
            {
                return;
            }

            int index = ItemContainerGenerator.IndexFromContainer(container);
            if (index >= 0)
            {
                OnItemClicked(new FluentGridViewItemClickEventArgs(index, container.DataContext));
            }
        }

        private static FluentGridViewItem FindItemContainer(DependencyObject source)
        {
            DependencyObject current = source;
            while (current != null)
            {
                FluentGridViewItem container = current as FluentGridViewItem;
                if (container != null)
                {
                    return container;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        /// <summary>移植蓝本 ComputeGridMetrics：按可用宽度算出整列数与单元宽，StretchTiles 时铺满。</summary>
        private void UpdateTileMetrics()
        {
            UpdateTileMetrics(ActualWidth);
        }

        /// <summary>
        /// 按给定的换行宽度算图块度量。控件实宽含内边距、边框和滚动条，比面板真正能排图块的宽度宽几个像素，
        /// 用它是铺不满就溢出；<see cref="VirtualWrapPanel"/> 排布时会把自己的视口宽传进来按它铺。
        /// </summary>
        internal void UpdateTileMetrics(double surfaceWidth)
        {
            double spacing = Math.Max(0, Spacing);
            double tileWidth = Math.Max(24, TileSize.Width);
            double tileHeight = Math.Max(24, TileSize.Height);
            double available = Math.Max(1, surfaceWidth - spacing);
            int columns = (int)Math.Floor((available + spacing) / (tileWidth + spacing));
            if (columns < 1)
            {
                columns = 1;
            }

            double cellWidth = StretchTiles ? (available - (columns - 1) * spacing) / columns : tileWidth;
            if (cellWidth < 1)
            {
                cellWidth = 1;
            }

            SetValue(ComputedTileWidthPropertyKey, cellWidth);
            SetValue(ComputedTileHeightPropertyKey, tileHeight);
            SetValue(ComputedTileMarginPropertyKey, new Thickness(spacing / 2));
            SetValue(ComputedCellWidthPropertyKey, cellWidth + spacing);
            SetValue(ComputedCellHeightPropertyKey, tileHeight + spacing);
            SetValue(ComputedTileColumnsPropertyKey, columns);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            UpdateTileMetrics();
        }

        private static void OnTileMetricsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGridView grid = (FluentGridView)d;
            grid.UpdateTileMetrics();
        }

        private static void OnSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGridView grid = (FluentGridView)d;
            grid.RefreshContainers();
        }

        private static void OnValueMemberChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGridView grid = (FluentGridView)d;
            string path = (string)e.NewValue;
            if (grid.SelectedValuePath != path)
            {
                grid.SetCurrentValue(Selector.SelectedValuePathProperty, path);
            }
        }

        /// <summary>选择器变化后把已生成的容器文字/图标重写一遍（未生成的容器会在 Prepare 时自然取到新值）。</summary>
        private void RefreshContainers()
        {
            for (int i = 0; i < Items.Count; i++)
            {
                FluentGridViewItem container = ItemContainerGenerator.ContainerFromIndex(i) as FluentGridViewItem;
                if (container != null)
                {
                    container.SetCurrentValue(FluentGridViewItem.TileTextProperty, GetItemText(Items[i]));
                    container.SetCurrentValue(FluentGridViewItem.TileSymbolProperty, GetItemSymbol(Items[i]));
                }
            }
        }

        private static object CoerceTileSize(DependencyObject d, object baseValue)
        {
            Size size = (Size)baseValue;
            return new Size(FluentPainting.FiniteAtLeast(size.Width, 24),
                FluentPainting.FiniteAtLeast(size.Height, 24));
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            // Math.Max 对 NaN 原样返回、正无穷照收，两者都会带进布局与绘制
            double value = (double)baseValue;
            return double.IsNaN(value) || double.IsInfinity(value) || value < 0 ? 0d : value;
        }

        /// <summary>间距还要再压一层上限：天文数字的半间距外边距会让 WrapPanel 量出无穷宽。</summary>
        private static object CoerceSpacing(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return value > 0 ? Math.Min(value, MaxSpacing) : 0d;
        }

        /// <summary>按点分属性路径取值（与蓝本 ListBinding 的取字路径语义一致）。</summary>
        private static object ReadPath(object source, string path)
        {
            return FluentListBinding.ReadValue(source, path);
        }
    }

    /// <summary>
    /// <see cref="FluentGridView"/> 的条目容器：模板从 <see cref="TileText"/> / <see cref="TileSymbol"/>
    /// 取值（两者由宿主在 Prepare 阶段按选择器写入）。外观见 Themes/Controls/FluentData.xaml。
    /// 蓝本的 <c>PaintTile(Graphics, int, RectangleF)</c> 在这里映射为 <see cref="PaintTile"/> 覆写点。
    /// </summary>
    public class FluentGridViewItem : ListBoxItem
    {
        static FluentGridViewItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentGridViewItem), new FrameworkPropertyMetadata(typeof(FluentGridViewItem)));
        }

        /// <summary>图块标题文字。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty TileTextProperty = DependencyProperty.Register(
            "TileText",
            typeof(string),
            typeof(FluentGridViewItem),
            new PropertyMetadata(string.Empty));

        /// <summary>图块标题文字。</summary>
        public string TileText
        {
            get { return (string)GetValue(TileTextProperty); }
            set { SetValue(TileTextProperty, value); }
        }

        /// <summary>图块图标符号；<see cref="SymbolRegular.Empty"/> 时模板收起图标行。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty TileSymbolProperty = DependencyProperty.Register(
            "TileSymbol",
            typeof(SymbolRegular),
            typeof(FluentGridViewItem),
            new PropertyMetadata(SymbolRegular.Empty));

        /// <summary>图块图标符号。</summary>
        public SymbolRegular TileSymbol
        {
            get { return (SymbolRegular)GetValue(TileSymbolProperty); }
            set { SetValue(TileSymbolProperty, value); }
        }

        /// <summary>在图块底板上追加自绘内容，对应蓝本的 <c>PaintTile</c> 覆写点。
        /// 默认什么都不画（外观全部来自模板）；绘制位于模板内容之下、且不带条目下标（可用 <see cref="ContentControl.Content"/> 自行定位数据）。</summary>
        /// <param name="drawingContext">绘制上下文。</param>
        /// <param name="bounds">图块边界。</param>
        protected virtual void PaintTile(DrawingContext drawingContext, Rect bounds)
        {
        }

        /// <summary>先走基类模板渲染，再给 <see cref="PaintTile"/> 一次追加绘制的机会。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            PaintTile(drawingContext, new Rect(0, 0, ActualWidth, ActualHeight));
        }
    }
}
