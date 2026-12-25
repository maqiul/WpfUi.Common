using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentTreeGrid"/> 的列定义，对应蓝本的 <c>FluentTreeGridColumn</c>。
    /// <para>蓝本换算：<c>Width == 0</c> 的「填充列」语义原样保留，剩余宽度均分算法照搬蓝本
    /// <c>ColumnEdges</c>（定宽列先占位，填充列均分余量）；<c>System.Windows.Forms.HorizontalAlignment</c>
    /// → WPF 的 <see cref="System.Windows.HorizontalAlignment"/>。</para>
    /// </summary>
    public class FluentTreeGridColumn : INotifyPropertyChanged
    {
        /// <summary>创建列定义。</summary>
        public FluentTreeGridColumn()
        {
        }

        /// <summary>创建列定义。</summary>
        /// <param name="title">列标题。</param>
        /// <param name="width">列宽（DIP）；0 表示填充列。</param>
        public FluentTreeGridColumn(string title, double width)
        {
            _title = title ?? string.Empty;
            _width = width;
        }

        private string _title = string.Empty;
        private double _width;
        private HorizontalAlignment _textAlign = HorizontalAlignment.Left;

        /// <summary>列属性变化通知，网格订阅后自动重排列。</summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>列标题，对应蓝本的 <c>Title</c>。</summary>
        [DefaultValue("")]
        public string Title
        {
            get { return _title; }
            set
            {
                string safe = value ?? string.Empty;
                if (_title == safe)
                {
                    return;
                }

                _title = safe;
                Raise("Title");
            }
        }

        /// <summary>列宽（DIP）；0 与其余填充列均分剩余宽度，对应蓝本的 <c>Width</c>。</summary>
        [DefaultValue(0.0)]
        public double Width
        {
            get { return _width; }
            set
            {
                double clamped = value < 0 ? 0 : value;
                if (_width == clamped)
                {
                    return;
                }

                _width = clamped;
                Raise("Width");
            }
        }

        /// <summary>列内文字对齐，对应蓝本的 <c>TextAlign</c>。</summary>
        [DefaultValue(HorizontalAlignment.Left)]
        public HorizontalAlignment TextAlign
        {
            get { return _textAlign; }
            set
            {
                if (_textAlign == value)
                {
                    return;
                }

                _textAlign = value;
                Raise("TextAlign");
            }
        }

        private void Raise(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }

    /// <summary>
    /// <see cref="FluentTreeGrid"/> 的树节点，对应蓝本的 <c>FluentTreeGridNode</c>。
    /// <para>蓝本换算：<c>Nodes</c> 由 <c>List</c> 换成 <see cref="ObservableCollection{T}"/>，
    /// <c>IsExpanded</c> 带属性通知——蓝本改完要手调 <c>Rebuild</c>，本库会跟着重排可见行；
    /// <c>Cells</c> 仍是「第一列之外」的单元格文字表（列 c 取 <c>Cells[c - 1]</c>，列 0 回退 <c>Text</c>），
    /// 原地改 <c>Cells</c> 内容后仍需调 <see cref="FluentTreeGrid.Rebuild"/>。蓝本的 internal
    /// <c>Parent</c> 字段在这里是 internal 属性，语义相同（扁平化时回填）。</para>
    /// </summary>
    public class FluentTreeGridNode : INotifyPropertyChanged
    {
        /// <summary>创建节点。</summary>
        public FluentTreeGridNode()
        {
            Cells = new List<string>();
            Nodes = new FluentTreeGridNodeCollection(this);
        }

        /// <summary>创建节点。</summary>
        /// <param name="text">首列（树列）文字。</param>
        /// <param name="children">子节点。</param>
        public FluentTreeGridNode(string text, params FluentTreeGridNode[] children)
        {
            _text = text ?? string.Empty;
            Cells = new List<string>();
            Nodes = new FluentTreeGridNodeCollection(this);
            if (children != null)
            {
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i] != null)
                    {
                        Nodes.Add(children[i]);
                    }
                }
            }
        }

        private string _text = string.Empty;
        private SymbolRegular _icon = SymbolRegular.Empty;
        private bool _isExpanded;

        /// <summary>节点属性变化通知。</summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>首列文字，对应蓝本的 <c>Text</c>。</summary>
        [DefaultValue("")]
        public string Text
        {
            get { return _text; }
            set
            {
                string safe = value ?? string.Empty;
                if (_text == safe)
                {
                    return;
                }

                _text = safe;
                Raise("Text");
            }
        }

        /// <summary>树列图标，对应蓝本的 <c>Icon</c>；<see cref="SymbolRegular.Empty"/> 表示不画。</summary>
        [DefaultValue(SymbolRegular.Empty)]
        public SymbolRegular Icon
        {
            get { return _icon; }
            set
            {
                if (_icon == value)
                {
                    return;
                }

                _icon = value;
                Raise("Icon");
            }
        }

        /// <summary>随节点携带的业务数据，对应蓝本的 <c>Tag</c>。</summary>
        public object Tag { get; set; }

        /// <summary>第一列之外的单元格文字，索引规则与蓝本一致（列 c 取 <c>Cells[c - 1]</c>）。</summary>
        public List<string> Cells { get; private set; }

        /// <summary>展开状态，对应蓝本的 <c>IsExpanded</c>；变化会自动重排可见行并触发
        /// <see cref="FluentTreeGrid.NodeExpandedChanged"/>。</summary>
        [DefaultValue(false)]
        public bool IsExpanded
        {
            get { return _isExpanded; }
            set
            {
                if (_isExpanded == value)
                {
                    return;
                }

                _isExpanded = value;
                Raise("IsExpanded");
            }
        }

        /// <summary>子节点集合，对应蓝本的 <c>Nodes</c>。</summary>
        public ObservableCollection<FluentTreeGridNode> Nodes { get; private set; }

        /// <summary>扁平化时回填的父节点，对应蓝本的 internal 字段 <c>Parent</c>。</summary>
        internal FluentTreeGridNode Parent { get; set; }

        private void Raise(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        /// <summary>
        /// 本节点或其任一后代是否是 <paramref name="node"/>。带访问集，已成环的脏数据也不会把调用方拖进死循环。
        /// </summary>
        internal bool Holds(FluentTreeGridNode node)
        {
            if (node == null)
            {
                return false;
            }

            var visited = new HashSet<FluentTreeGridNode>();
            var pending = new Stack<FluentTreeGridNode>();
            pending.Push(this);

            while (pending.Count > 0)
            {
                FluentTreeGridNode current = pending.Pop();
                if (ReferenceEquals(current, node))
                {
                    return true;
                }

                if (!visited.Add(current))
                {
                    continue;
                }

                for (int i = 0; i < current.Nodes.Count; i++)
                {
                    FluentTreeGridNode child = current.Nodes[i];
                    if (child != null)
                    {
                        pending.Push(child);
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 带成环守卫的子节点集合：把节点装进它自己或它的后代里，拉平会跟着环一直走下去，
        /// 直接栈溢出把进程带走，所以在这里就地拒绝（蓝本 <c>FluentTreeGridNodeCollection.Guard</c> 同款）。
        /// </summary>
        private sealed class FluentTreeGridNodeCollection : ObservableCollection<FluentTreeGridNode>
        {
            private readonly FluentTreeGridNode _owner;

            public FluentTreeGridNodeCollection(FluentTreeGridNode owner)
            {
                _owner = owner;
            }

            protected override void InsertItem(int index, FluentTreeGridNode item)
            {
                Guard(item);
                base.InsertItem(index, item);
            }

            protected override void SetItem(int index, FluentTreeGridNode item)
            {
                Guard(item);
                base.SetItem(index, item);
            }

            private void Guard(FluentTreeGridNode item)
            {
                if (item != null && (ReferenceEquals(item, _owner) || item.Holds(_owner)))
                {
                    throw new ArgumentException("节点不能放进自己里面。", "item");
                }
            }
        }
    }

    /// <summary>
    /// 扁平化后的一行：节点引用 + 深度 + 单元格快照。蓝本用 <c>_visibleRows</c> + <c>_depths</c>
    /// 两个表做同一件事，WPF 里做成行对象交给 <see cref="ListView"/> 的条目机制承载，才能用数据模板
    /// 画列。蓝本的取列函数 <c>Item(col)</c> 在 WPF 绑定里对应 <see cref="GetCellText"/> /
    /// <see cref="FluentTreeGrid"/> 内部的列绑定（绑定索引器需要属性路径，这里直接绑 <c>Cells</c>
    /// 再换算）。
    /// </summary>
    public sealed class FluentTreeGridRow : INotifyPropertyChanged
    {
        /// <summary>创建行对象。</summary>
        /// <param name="node">对应的树节点。</param>
        /// <param name="depth">层级，根为 0。</param>
        public FluentTreeGridRow(FluentTreeGridNode node, int depth)
        {
            Node = node;
            Depth = depth;
        }

        /// <summary>行对应的树节点。</summary>
        public FluentTreeGridNode Node { get; private set; }

        /// <summary>层级，根为 0，对应蓝本的 <c>_depths</c>。</summary>
        public int Depth { get; private set; }

        /// <summary>节点文字（绑定入口）。</summary>
        public string Text
        {
            get { return Node == null ? string.Empty : Node.Text; }
        }

        /// <summary>节点图标（绑定入口）。</summary>
        public SymbolRegular Icon
        {
            get { return Node == null ? SymbolRegular.Empty : Node.Icon; }
        }

        /// <summary>随节点携带的业务数据。</summary>
        public object Tag
        {
            get { return Node == null ? null : Node.Tag; }
        }

        /// <summary>行的展开状态：读写直通节点，保持蓝本「展开态由节点持有」的语义。</summary>
        public bool IsExpanded
        {
            get { return Node != null && Node.IsExpanded; }
            set
            {
                if (Node != null && Node.IsExpanded != value)
                {
                    Node.IsExpanded = value;
                }
            }
        }

        /// <summary>是否有子节点，控制箭头可见性。</summary>
        public bool HasChildren
        {
            get { return Node != null && Node.Nodes.Count > 0; }
        }

        /// <summary>树列缩进左边距：6 + 深度 × 18，与蓝本画箭头用的 <c>chevronX</c> 公式一致。</summary>
        public Thickness IndentMargin
        {
            get { return new Thickness(6 + Depth * 18, 0, 0, 0); }
        }

        /// <summary>取单元格文字：列 0 回退节点 <c>Text</c>，其余列取 <c>Cells[c - 1]</c>，越界回空串，
        /// 与蓝本的取列规则逐条一致。</summary>
        /// <param name="column">列索引。</param>
        /// <returns>单元格文字。</returns>
        public string GetCellText(int column)
        {
            if (Node == null)
            {
                return string.Empty;
            }

            if (column <= 0)
            {
                return Node.Text;
            }

            List<string> cells = Node.Cells;
            if (cells == null || column - 1 >= cells.Count)
            {
                return string.Empty;
            }

            return cells[column - 1];
        }

        /// <summary>属性变化通知。</summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>节点属性变化时由网格转发，让行内绑定跟着刷新。</summary>
        internal void RaiseNodeChanged()
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs("Text"));
                handler(this, new PropertyChangedEventArgs("Icon"));
                handler(this, new PropertyChangedEventArgs("IsExpanded"));
                handler(this, new PropertyChangedEventArgs("HasChildren"));
                handler(this, new PropertyChangedEventArgs("Node"));
            }
        }
    }

    /// <summary>
    /// 树形多列表格，对应蓝本的 <c>FluentTreeGrid</c>（表头 + 可展开多列行 + 整行选中）。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>FluentControlBase</c> 全自绘：手工扁平化 <c>AppendVisible</c>、
    /// 逐行 Paint、滚动偏移、<c>ColumnEdges</c> 列宽）：
    /// <list type="bullet">
    /// <item><description>模型 <see cref="FluentTreeGridColumn"/> / <see cref="FluentTreeGridNode"/> 名字与语义原样保留；
    /// 扁平化算法（深度优先，只展开 <c>IsExpanded</c> 的子树、回填 <c>Parent</c>）逐条照搬，
    /// 输出 <see cref="VisibleRows"/>。</description></item>
    /// <item><description>渲染改用原生 <see cref="ListView"/> + <see cref="GridView"/>：表头、列分隔、
    /// 整行选中、横向滚动与滚轮都由原生机制承担。<c>ItemsSource</c> 内部占用（指向扁平行），
    /// 蓝本没有对应物，故不暴露。</description></item>
    /// <item><description>列宽：定宽列 → <see cref="GridViewColumn.Width"/>；填充列（<c>Width == 0</c>）
    /// 按蓝本 <c>ColumnEdges</c> 同款公式「(可视宽 − 边框 − 定宽合计) ÷ 填充数」均分，窗口尺寸变化时只重算列宽、不重建行。</description></item>
    /// <item><description><c>Rebuild()</c> → 同名公开方法；与蓝本不同，本库在 <c>IsExpanded</c> / 节点集合变化时
    /// 会自动重建，且重建前后按节点引用保留选中。</description></item>
    /// <item><description><c>SelectedNodeChanged</c> / <c>NodeExpandedChanged</c> → 同名事件；键盘语义对齐：
    /// 上/下/家/尾移动选中（原生 Selector 承担），右展开、左收起（本控件拦截），叶子或未展开时右/左不误消费。</description></item>
    /// <item><description>蓝本行选中画的 3 宽强调色竖条 + 悬停浅底 → 条目模板里的 <c>Pill</c> 矩形与触发器，
    /// 表头带与列竖线 → 表头样式与行底边线（见 <c>Themes/Controls/FluentData.xaml</c>）。</description></item>
    /// </list>
    /// 取舍说明：没有沿用蓝本的 OnRender 自绘——表头命中、列宽拖拽、滚动条与虚拟化在 WPF 都有现成机制，
    /// 自绘等于全部重造；「树列 = 缩进 + 箭头 + 图标 + 文字」用带绑定单元模板实现，外观与交互语义逐条对齐。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 树形表格；树节点按列展开，支持填充列、整行选中与右/左键展开收起。")]
    public class FluentTreeGrid : ListView
    {
        static FluentTreeGrid()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTreeGrid), new FrameworkPropertyMetadata(typeof(FluentTreeGrid)));
            CornerRadiusProperty = FluentListBox.CornerRadiusProperty.AddOwner(typeof(FluentTreeGrid));
            ItemHeightProperty = FluentListBox.ItemHeightProperty.AddOwner(typeof(FluentTreeGrid), new PropertyMetadata(30.0));
        }

        /// <summary>创建树形表格。</summary>
        public FluentTreeGrid()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            ItemsSource = _rows;
            RootNodes.CollectionChanged += OnRootNodesChanged;
            Columns.CollectionChanged += OnColumnsChanged;

            SizeChanged += delegate { UpdateFillColumnWidths(); };
            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                ApplyHeaderStyle(View as GridView);
            };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        private readonly ObservableCollection<FluentTreeGridRow> _rows = new ObservableCollection<FluentTreeGridRow>();
        private bool _rebuildPending;
        private readonly ObservableCollection<FluentTreeGridColumn> _columns = new ObservableCollection<FluentTreeGridColumn>();
        private readonly ObservableCollection<FluentTreeGridNode> _rootNodes = new ObservableCollection<FluentTreeGridNode>();
        private readonly HashSet<FluentTreeGridNode> _hookedNodes = new HashSet<FluentTreeGridNode>();

        /// <summary>正在拉平的那条分支：脏数据成环时用来收手，免得递归把进程带下去。</summary>
        private readonly HashSet<FluentTreeGridNode> _appendPath = new HashSet<FluentTreeGridNode>();
        private readonly HashSet<FluentTreeGridColumn> _hookedColumns = new HashSet<FluentTreeGridColumn>();
        private readonly HashSet<FluentTreeGridNode> _liveNodes = new HashSet<FluentTreeGridNode>();
        private readonly CellTextConverter _cellConverter = new CellTextConverter();
        private bool _suppressSelectionEvent;

        /// <summary>因父级折叠而暂时不在可见行里的选中节点：节点仍属于本表，展开后要还原（蓝本 Rebuild 的 Owner 判定）。</summary>
        private FluentTreeGridNode _heldSelected;

        /// <summary>列集合，对应蓝本的 <c>Columns</c>；改动自动重排列。</summary>
        [Category("Appearance")]
        [Description("列定义集合；改动后自动重建列与可见行。")]
        public ObservableCollection<FluentTreeGridColumn> Columns { get { return _columns; } }

        /// <summary>根节点集合，对应蓝本的 <c>RootNodes</c>；网格按展开状态把它扁平化成行。</summary>
        [Category("Data")]
        [Description("根节点集合。")]
        public ObservableCollection<FluentTreeGridNode> RootNodes { get { return _rootNodes; } }

        /// <summary>当前扁平化出的可见行，对应蓝本的 <c>_visibleRows</c>。</summary>
        [Browsable(false)]
        public ReadOnlyCollection<FluentTreeGridRow> VisibleRows
        {
            get
            {
                FlushRebuild();
                return new ReadOnlyCollection<FluentTreeGridRow>(_rows);
            }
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

        /// <summary>单行高度；蓝本是常量 30 DIP（<c>BaseRowHeight</c>），这里做成可调属性。</summary>
        [Category("Fluent UI")]
        [Description("单行高度（DIP）。")]
        public static readonly DependencyProperty ItemHeightProperty;

        /// <summary>单行高度。</summary>
        public double ItemHeight
        {
            get { return (double)GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
        }

        /// <summary>选中节点，对应蓝本的 <c>SelectedNode</c>；赋值时滚动到可见并触发选中事件。父级折叠导致行暂时不可见时，仍返回被折叠挡住的那个节点。</summary>
        [Browsable(false)]
        [Description("当前选中的树节点；赋值时不在可见行内则忽略，父级折叠期间保留原选中。")]
        public FluentTreeGridNode SelectedNode
        {
            get
            {
                FluentTreeGridRow row = SelectedItem as FluentTreeGridRow;
                return row == null ? _heldSelected : row.Node;
            }
            set
            {
                FlushRebuild();
                for (int i = 0; i < _rows.Count; i++)
                {
                    if (ReferenceEquals(_rows[i].Node, value))
                    {
                        if (SelectedItem != _rows[i])
                        {
                            SelectedItem = _rows[i];
                        }

                        ScrollIntoView(_rows[i]);
                        return;
                    }
                }
            }
        }

        /// <summary>选中节点变化时触发，对应蓝本的 <c>SelectedNodeChanged</c>。</summary>
        [Category("Behavior")]
        [Description("SelectedNode 变化后触发。")]
        public event EventHandler SelectedNodeChanged;

        /// <summary>节点展开/收起后触发，对应蓝本的 <c>NodeExpandedChanged</c>。</summary>
        [Category("Behavior")]
        [Description("节点展开状态变化并重建可见行后触发。")]
        public event EventHandler NodeExpandedChanged;

        /// <summary>触发 <see cref="NodeExpandedChanged"/>。</summary>
        protected virtual void OnNodeExpandedChanged()
        {
            EventHandler handler = NodeExpandedChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 根集合 / 子集合的纯新增合批到本轮派发结束再做一次重建：逐条 <c>Add</c> 各自触发整表重建
        /// 会让 N 次插入走到 O(N^2)（实测 1 万个根节点 165 秒，合批后同量级不到 1 秒）。
        /// 需要立刻读到行的人体入口都走 <see cref="FlushRebuild"/>，语义对宿主不变。
        /// </summary>
        private void QueueRebuild()
        {
            if (_rebuildPending)
            {
                return;
            }

            _rebuildPending = true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, new Action(FlushRebuild));
        }

        /// <summary>把合批挂着的重建立刻做掉；没有挂单时零成本返回。</summary>
        private void FlushRebuild()
        {
            if (!_rebuildPending)
            {
                return;
            }

            _rebuildPending = false;
            Rebuild();
        }

        /// <summary>重建可见行与列，对应蓝本的 <c>Rebuild</c>；重建前后按节点引用保留选中。</summary>
        public void Rebuild()
        {
            FluentTreeGridNode previous = SelectedNode ?? _heldSelected;
            _suppressSelectionEvent = true;
            try
            {
                _liveNodes.Clear();
                _rows.Clear();
                for (int i = 0; i < _rootNodes.Count; i++)
                {
                    FluentTreeGridNode root = _rootNodes[i];
                    root.Parent = null;
                    AppendVisible(root, 0);
                }

                RebuildColumns();
            }
            finally
            {
                _suppressSelectionEvent = false;
            }

            // 与「当前行」而不是 SelectedNode 比较：折叠挡住时 getter 会回落到保留位，
            // 拿它判定会让重展开这条路永远进不来。
            FluentTreeGridRow current = SelectedItem as FluentTreeGridRow;
            if (previous != null && (current == null || !ReferenceEquals(current.Node, previous)))
            {
                FluentTreeGridRow row = FindRow(previous);
                if (row != null)
                {
                    _heldSelected = null;
                    _suppressSelectionEvent = true;
                    try
                    {
                        SelectedItem = row;
                    }
                    finally
                    {
                        _suppressSelectionEvent = false;
                    }
                }
                else if (_hookedNodes.Contains(previous))
                {
                    // 节点只是被父级折叠挡住、没离开树：选中留着，等它重新出现在可见行里再还原。
                    // 在这里发一次空选中事件会让宿主丢掉筛选/详情上下文，重展开也回不来（蓝本 Rebuild 同款判定）。
                    _heldSelected = previous;
                }
                else
                {
                    _heldSelected = null;
                    RaiseSelectedNodeChanged();
                }
            }
        }

        /// <summary>蓝本的 <c>AppendVisible</c>：深度优先追加可见行，父指针随走随回填。</summary>
        private void AppendVisible(FluentTreeGridNode node, int depth)
        {
            // 脏数据成环时这条递归走不完（栈溢出直接带走进程），节点已在当前分支上就收手
            if (!_appendPath.Add(node))
            {
                return;
            }

            try
            {
                EnsureHooked(node);
                _liveNodes.Add(node);
                _rows.Add(new FluentTreeGridRow(node, depth));

                if (!node.IsExpanded || node.Nodes.Count == 0)
                {
                    return;
                }

                for (int i = 0; i < node.Nodes.Count; i++)
                {
                    FluentTreeGridNode child = node.Nodes[i];
                    child.Parent = node;
                    AppendVisible(child, depth + 1);
                }
            }
            finally
            {
                _appendPath.Remove(node);
            }
        }

        private FluentTreeGridRow FindRow(FluentTreeGridNode node)
        {
            FlushRebuild();
            for (int i = 0; i < _rows.Count; i++)
            {
                if (ReferenceEquals(_rows[i].Node, node))
                {
                    return _rows[i];
                }
            }

            return null;
        }

        /// <summary>按 <see cref="Columns"/> 重建 <see cref="GridView"/>；第 0 列挂树列模板，其余列按
        /// <see cref="FluentTreeGridColumn.TextAlign"/> 对齐。</summary>
        private void RebuildColumns()
        {
            GridView grid = new GridView();
            for (int i = 0; i < _columns.Count; i++)
            {
                FluentTreeGridColumn source = _columns[i];
                GridViewColumn column = new GridViewColumn();
                column.Header = source.Title;

                double width = source.Width;
                if (width <= 0)
                {
                    width = ComputeFillWidth();
                }

                column.Width = Math.Max(20, width);
                column.CellTemplate = i == 0 ? BuildTreeCellTemplate() : BuildCellTemplate(i, source.TextAlign, source);
                if (source.TextAlign != HorizontalAlignment.Left)
                {
                    column.HeaderTemplate = BuildHeaderTemplate(source.TextAlign);
                }

                grid.Columns.Add(column);
            }

            ApplyHeaderStyle(grid);
            View = grid;
        }

        /// <summary>填充列均分「可视宽 − 边框 − 定宽合计」，与蓝本 <c>ColumnEdges</c> 同款。</summary>
        private double ComputeFillWidth()
        {
            double fixedTotal = 0;
            int fillCount = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].Width > 0)
                {
                    fixedTotal += _columns[i].Width;
                }
                else
                {
                    fillCount++;
                }
            }

            if (fillCount == 0)
            {
                return 100;
            }

            double remaining = Math.Max(0, ActualWidth - 4 - fixedTotal);
            return Math.Max(20, remaining / fillCount);
        }

        /// <summary>尺寸/列宽变化时原位同步列宽（定宽列取定义值，填充列均分余量；不重建行对象）。</summary>
        private void UpdateFillColumnWidths()
        {
            GridView grid = View as GridView;
            if (grid == null || grid.Columns.Count != _columns.Count)
            {
                return;
            }

            double fill = ComputeFillWidth();
            for (int i = 0; i < _columns.Count; i++)
            {
                double width = _columns[i].Width;
                if (width <= 0)
                {
                    width = fill;
                }

                grid.Columns[i].Width = Math.Max(20, width);
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            // 样式里全部走 DynamicResource；这里只需让自绘的箭头等立即重取调色板
            InvalidateMeasure();
        }

        /// <summary>表头样式来自本控件的样式字典；找不到时保持 GridView 默认表头，不抛。</summary>
        private void ApplyHeaderStyle(GridView grid)
        {
            if (grid == null)
            {
                return;
            }

            object style = TryFindResource("FluentTreeGridColumnHeaderStyle");
            Style headerStyle = style as Style;
            if (headerStyle != null)
            {
                grid.ColumnHeaderContainerStyle = headerStyle;
            }
        }

        /// <summary>模板就绪后接表头横向滚动同步；先把合批挂着的重建做掉，免得首帧按旧行集排列宽。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            FlushRebuild();
            HookHeaderScroll();
            ApplyHeaderStyle(View as GridView);
        }

        private ScrollViewer _syncedBody;
        private ScrollViewer _headerHost;

        /// <summary>表头固定在壳里，横向滚动时把偏移转授给表头容器，保证列与单元格对齐（同 FluentListView 的做法）。</summary>
        private void HookHeaderScroll()
        {
            if (_syncedBody != null)
            {
                _syncedBody.ScrollChanged -= OnBodyScrollChanged;
                _syncedBody = null;
            }

            _headerHost = GetTemplateChild("TreeGridHeaderScroll") as ScrollViewer;
            _syncedBody = GetTemplateChild("TreeGridListScroll") as ScrollViewer;
            if (_syncedBody == null || _headerHost == null)
            {
                return;
            }

            _syncedBody.ScrollChanged += OnBodyScrollChanged;
        }

        private void OnBodyScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            _headerHost.ScrollToHorizontalOffset(e.HorizontalOffset);
        }

        /// <summary>蓝本的键盘语义：右展开、左收起，其余交回原生 Selector（上/下/家/尾移动选中）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            FluentTreeGridRow row = SelectedItem as FluentTreeGridRow;
            if (e.Key == Key.Right && row != null && row.HasChildren && !row.IsExpanded)
            {
                row.IsExpanded = true;
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Left && row != null && row.IsExpanded)
            {
                row.IsExpanded = false;
                e.Handled = true;
                return;
            }

            base.OnKeyDown(e);
        }

        /// <summary>选中变化时按蓝本语义发 <see cref="SelectedNodeChanged"/>。</summary>
        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            if (!_suppressSelectionEvent)
            {
                // 明确换了选中，折叠保留位就作废
                _heldSelected = null;
                RaiseSelectedNodeChanged();
            }
        }

        private void RaiseSelectedNodeChanged()
        {
            EventHandler handler = SelectedNodeChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>列集合变化：新增列挂属性钩子（改动自动重排），移除列摘钩，然后整表重建。</summary>
        private void OnColumnsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                UnhookDetachedColumns();
            }
            else if (e.OldItems != null)
            {
                for (int i = 0; i < e.OldItems.Count; i++)
                {
                    UnhookColumn(e.OldItems[i] as FluentTreeGridColumn);
                }
            }

            if (e.NewItems != null)
            {
                for (int i = 0; i < e.NewItems.Count; i++)
                {
                    HookColumn(e.NewItems[i] as FluentTreeGridColumn);
                }
            }

            Rebuild();
        }

        /// <summary>根集合变化：新节点递归挂钩，移除节点递归摘钩，然后重建。</summary>
        private void OnRootNodesChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Clear 只发 Reset，此时 OldItems 是 null，不单独兜一遍就把整棵树的钩子全漏下
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                UnhookDetachedNodes();
            }
            else if (e.OldItems != null)
            {
                for (int i = 0; i < e.OldItems.Count; i++)
                {
                    FluentTreeGridNode node = e.OldItems[i] as FluentTreeGridNode;
                    if (node != null)
                    {
                        UnhookNode(node);
                    }
                }
            }

            // 只有纯新增走合批：移除要当场广播选中丢失，不能等下一轮派发
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                QueueRebuild();
            }
            else
            {
                Rebuild();
            }
        }

        private void HookColumn(FluentTreeGridColumn column)
        {
            if (column == null || !_hookedColumns.Add(column))
            {
                return;
            }

            column.PropertyChanged += OnColumnPropertyChanged;
        }

        /// <summary>摘掉列钩子：不摘的话移除的列会一直把本控件钉在它的事件表上。</summary>
        private void UnhookColumn(FluentTreeGridColumn column)
        {
            if (column == null || !_hookedColumns.Remove(column))
            {
                return;
            }

            column.PropertyChanged -= OnColumnPropertyChanged;
        }

        /// <summary>摘掉全部已挂钩子但已不在列集合里的列。</summary>
        private void UnhookDetachedColumns()
        {
            var snapshot = new FluentTreeGridColumn[_hookedColumns.Count];
            _hookedColumns.CopyTo(snapshot);
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (!_columns.Contains(snapshot[i]))
                {
                    UnhookColumn(snapshot[i]);
                }
            }
        }

        private void OnColumnPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Width")
            {
                UpdateFillColumnWidths();
            }
            else
            {
                Rebuild();
            }
        }

        /// <summary>给节点（含全部后代）挂属性/子集合钩子；<see cref="_hookedNodes"/> 防重复订阅。</summary>
        private void EnsureHooked(FluentTreeGridNode node)
        {
            if (!_hookedNodes.Add(node))
            {
                return;
            }

            node.PropertyChanged += OnNodePropertyChanged;
            node.Nodes.CollectionChanged += OnNodeChildrenChanged;
            for (int i = 0; i < node.Nodes.Count; i++)
            {
                EnsureHooked(node.Nodes[i]);
            }
        }

        private void UnhookNode(FluentTreeGridNode node)
        {
            if (node == null || !_hookedNodes.Remove(node))
            {
                return;
            }

            node.PropertyChanged -= OnNodePropertyChanged;
            node.Nodes.CollectionChanged -= OnNodeChildrenChanged;
            for (int i = 0; i < node.Nodes.Count; i++)
            {
                UnhookNode(node.Nodes[i]);
            }
        }

        /// <summary>
        /// 集合 Clear 只发 Reset、拿不到被移除的项，只能按当前存活集合清扫一次：
        /// 摘不到的钩子会让被丢弃的节点一直把本控件钉在它的事件表上。
        /// </summary>
        private void UnhookDetachedNodes()
        {
            var alive = new HashSet<FluentTreeGridNode>();
            for (int i = 0; i < _rootNodes.Count; i++)
            {
                MarkAlive(_rootNodes[i], alive);
            }

            var snapshot = new FluentTreeGridNode[_hookedNodes.Count];
            _hookedNodes.CopyTo(snapshot);
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (!alive.Contains(snapshot[i]))
                {
                    UnhookNode(snapshot[i]);
                }
            }
        }

        /// <summary>沿 Nodes 递归标记仍挂在树上的节点，防环靠 <see cref="HashSet{T}.Add"/>。</summary>
        private static void MarkAlive(FluentTreeGridNode node, HashSet<FluentTreeGridNode> alive)
        {
            if (node == null || !alive.Add(node))
            {
                return;
            }

            for (int i = 0; i < node.Nodes.Count; i++)
            {
                MarkAlive(node.Nodes[i], alive);
            }
        }

        /// <summary>节点属性变化：展开态走整表重建，文字/图标只刷新行内绑定。</summary>
        private void OnNodePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            FluentTreeGridNode node = (FluentTreeGridNode)sender;
            if (!_liveNodes.Contains(node))
            {
                return;
            }

            if (e.PropertyName == "IsExpanded")
            {
                Rebuild();
                OnNodeExpandedChanged();
                return;
            }

            FluentTreeGridRow row = FindRow(node);
            if (row != null)
            {
                row.RaiseNodeChanged();
            }
        }

        private void OnNodeChildrenChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // 摘钩要和挂钩对称：子节点被移走后若仍带着钩子，它一次属性改动就能把整表重建拖起来
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                UnhookDetachedNodes();
            }
            else if (e.OldItems != null)
            {
                for (int i = 0; i < e.OldItems.Count; i++)
                {
                    UnhookNode(e.OldItems[i] as FluentTreeGridNode);
                }
            }

            if (e.NewItems != null)
            {
                for (int i = 0; i < e.NewItems.Count; i++)
                {
                    FluentTreeGridNode node = e.NewItems[i] as FluentTreeGridNode;
                    if (node != null)
                    {
                        EnsureHooked(node);
                    }
                }
            }

            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                QueueRebuild();
            }
            else
            {
                Rebuild();
            }
        }

        /// <summary>树列（第 0 列）单元模板：缩进 + 箭头 + 图标 + 文字，对应蓝本的 chevron/icon/text 排版。</summary>
        private DataTemplate BuildTreeCellTemplate()
        {
            FrameworkElementFactory panel = new FrameworkElementFactory(typeof(Grid));

            FrameworkElementFactory stack = new FrameworkElementFactory(typeof(StackPanel));
            stack.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
            stack.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            stack.SetBinding(FrameworkElement.MarginProperty, new Binding("IndentMargin"));
            panel.AppendChild(stack);

            FrameworkElementFactory chevron = new FrameworkElementFactory(typeof(FluentTreeGridChevron));
            chevron.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            stack.AppendChild(chevron);

            FrameworkElementFactory icon = new FrameworkElementFactory(typeof(SymbolIcon));
            icon.SetValue(FrameworkElement.WidthProperty, 16.0);
            icon.SetValue(FrameworkElement.HeightProperty, 16.0);
            icon.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 4, 0));
            icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            icon.SetBinding(SymbolIcon.SymbolProperty, new Binding("Icon"));
            DataTrigger hideIcon = new DataTrigger();
            hideIcon.Binding = new Binding("Icon");
            hideIcon.Value = SymbolRegular.Empty;
            hideIcon.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed));
            Style iconStyle = new Style(typeof(SymbolIcon));
            iconStyle.Triggers.Add(hideIcon);
            icon.SetValue(FrameworkElement.StyleProperty, iconStyle);
            stack.AppendChild(icon);

            FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new Binding("Text"));
            text.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            stack.AppendChild(text);

            DataTemplate template = new DataTemplate();
            template.VisualTree = panel;
            return template;
        }

        /// <summary>普通列单元格模板：按列号取 <c>Cells</c> 文字并按 <see cref="FluentTreeGridColumn.TextAlign"/> 对齐；
        /// 非首列带一条左边线，对应蓝本的列间竖分隔。</summary>
        private DataTemplate BuildCellTemplate(int columnIndex, HorizontalAlignment align, FluentTreeGridColumn source)
        {
            FrameworkElementFactory cellBorder = new FrameworkElementFactory(typeof(Border));
            cellBorder.SetValue(Border.BorderThicknessProperty, new Thickness(columnIndex == 0 ? 0 : 1, 0, 0, 0));
            cellBorder.SetResourceReference(Border.BorderBrushProperty, "DividerStrokeDefaultBrush");
            cellBorder.SetValue(Border.SnapsToDevicePixelsProperty, true);

            FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
            Binding cellBinding = new Binding("Node.Cells");
            cellBinding.Mode = BindingMode.OneWay;
            cellBinding.Converter = _cellConverter;
            cellBinding.ConverterParameter = columnIndex;
            text.SetBinding(TextBlock.TextProperty, cellBinding);
            text.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            text.SetValue(TextBlock.MarginProperty, new Thickness(6, 0, 6, 0));
            text.SetValue(TextBlock.TextAlignmentProperty, ToTextAlignment(align));
            cellBorder.AppendChild(text);

            DataTemplate template = new DataTemplate();
            template.VisualTree = cellBorder;
            return template;
        }

        /// <summary>列头模板：标题文字按列对齐。</summary>
        private static DataTemplate BuildHeaderTemplate(HorizontalAlignment align)
        {
            FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new Binding("."));
            text.SetValue(TextBlock.TextAlignmentProperty, ToTextAlignment(align));
            text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);

            DataTemplate template = new DataTemplate();
            template.VisualTree = text;
            return template;
        }

        /// <summary>蓝本的 Near/Center/Far 对齐换算成 WPF 的 <see cref="TextAlignment"/>。</summary>
        private static TextAlignment ToTextAlignment(HorizontalAlignment align)
        {
            if (align == HorizontalAlignment.Center)
            {
                return TextAlignment.Center;
            }

            if (align == HorizontalAlignment.Right)
            {
                return TextAlignment.Right;
            }

            return TextAlignment.Left;
        }

        /// <summary>把 <c>Node.Cells</c> 按列号换算成文字（列 0 回退 <c>Text</c>，规则同蓝本）。</summary>
        private sealed class CellTextConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                List<string> cells = value as List<string>;
                int column = System.Convert.ToInt32(parameter, System.Globalization.CultureInfo.InvariantCulture);
                if (cells == null || column <= 0 || column - 1 >= cells.Count)
                {
                    return string.Empty;
                }

                return cells[column - 1] ?? string.Empty;
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                return Binding.DoNothing;
            }
        }
    }

    /// <summary>
    /// 树形表格行前的展开箭头：14 见方的 Chevron 字形按钮（右 E76C / 下 E70D 两态），点击请求宿主
    /// 切换所属行的展开态且不改变选中，与蓝本「点箭头只展开、不选中」一致。
    /// <para>
    /// 自绘说明（为何不用 <c>ToggleButton</c> 模板）：箭头必须知道所属 <see cref="FluentTreeGridRow"/>
    /// 才能在 <see cref="GridView"/> 单元模板里画出正确的一态字形；用 ToggleButton 反而要样式挂钩再反查
    /// 行对象。这里 60 行代码换来与蓝本逐条对齐的命中与观感，并且不依赖样式字典的内部键；无子节点时
    /// 整枚收起（Measure 归零），与蓝本叶子节点不画箭头一致。
    /// </para>
    /// </summary>
    public class FluentTreeGridChevron : Control
    {
        static FluentTreeGridChevron()
        {
            WidthProperty.OverrideMetadata(typeof(FluentTreeGridChevron), new FrameworkPropertyMetadata(14.0));
            HeightProperty.OverrideMetadata(typeof(FluentTreeGridChevron), new FrameworkPropertyMetadata(14.0));
            FocusableProperty.OverrideMetadata(typeof(FluentTreeGridChevron), new FrameworkPropertyMetadata(false));
        }

        /// <summary>创建箭头。</summary>
        public FluentTreeGridChevron()
        {
            Cursor = Cursors.Hand;
            IsVisibleChanged += delegate { InvalidateVisual(); };
        }

        /// <summary>所属行：单元模板的 DataContext 就是行对象。</summary>
        private FluentTreeGridRow OwnerRow
        {
            get { return DataContext as FluentTreeGridRow; }
        }

        /// <summary>无子节点时不占位（蓝本叶子节点没有箭头）。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            FluentTreeGridRow row = OwnerRow;
            if (row == null || !row.HasChildren)
            {
                return new Size(0, 0);
            }

            return new Size(14, 14);
        }

        /// <summary>铺一层透明底保证整块 14×14 可命中，然后用 Segoe 系统图标字体检 E76C / E70D 箭头
        /// （与 <c>FluentTreeExpandToggleStyle</c> 同款字形与字体）。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));

            FluentTreeGridRow row = OwnerRow;
            if (row == null || !row.HasChildren)
            {
                return;
            }

            string glyph = FluentTypography.Glyph(row.IsExpanded ? 0xE70D : 0xE76C);
            FormattedText text = FluentPainting.Text(
                glyph,
                ApplicationThemeManager.Palette.TextFillSecondaryBrush,
                FluentTypography.SystemIcon,
                10,
                FontWeights.Normal,
                ActualWidth,
                TextAlignment.Center,
                this);
            FluentPainting.DrawCentered(drawingContext, text, new Point(ActualWidth / 2, ActualHeight / 2));
        }

        /// <summary>按下即请求宿主切换展开态，并吃掉事件避免连带选中该行（蓝本同款语义）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            FluentTreeGridRow row = OwnerRow;
            if (row == null || !row.HasChildren)
            {
                return;
            }

            DependencyObject parent = VisualTreeHelper.GetParent(this);
            while (parent != null)
            {
                FluentTreeGrid grid = parent as FluentTreeGrid;
                if (grid != null)
                {
                    row.IsExpanded = !row.IsExpanded;
                    break;
                }

                parent = VisualTreeHelper.GetParent(parent);
            }

            e.Handled = true;
        }
    }
}
