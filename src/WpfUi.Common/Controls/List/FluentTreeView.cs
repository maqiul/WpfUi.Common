using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 树视图。行高 30、缩进 18，展开箭头用 Chevron 字形，选中项左侧出现强调色指示条。
    /// 既可以直接挂 <see cref="FluentTreeNode"/> 集合（本控件内置对应的层级模板），也可以用原生
    /// <see cref="ItemsControl.ItemsSourceProperty"/> + 自定义 <see cref="HierarchicalDataTemplate"/>。
    /// <para>构造时预置了层级模板，而原生 <see cref="ItemsControl"/> 认定 <c>DisplayMemberPath</c> 与
    /// <c>ItemTemplate</c> 互斥，所以按字段取文本要先把手上的模板置空：
    /// <c>tree.ItemTemplate = null; tree.DisplayMemberPath = "Name";</c>。</para>
    /// <para>与蓝本的差异：原生 <see cref="TreeView.SelectedItem"/> 只读且拿到的是条目容器，
    /// 因此另提供类型化的 <see cref="SelectedNode"/>（可读写，赋值会展开祖先链），
    /// 并补上蓝本的 <see cref="SelectedNodeChanged"/>。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 树视图；内置 FluentTreeNode 层级模板，也可自行绑定数据。")]
    public class FluentTreeView : TreeView
    {
        static FluentTreeView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTreeView), new FrameworkPropertyMetadata(typeof(FluentTreeView)));
        }

        public FluentTreeView()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            // 按数据类型匹配模板，用户自己给了 ItemTemplate 或 ItemTemplateSelector 时不会覆盖
            ItemTemplate = NodeTemplate;

            AddHandler(TreeViewItem.ExpandedEvent, new RoutedEventHandler(delegate (object sender, RoutedEventArgs e)
            {
                RaiseExpanded(e.OriginalSource);
            }));
            AddHandler(TreeViewItem.CollapsedEvent, new RoutedEventHandler(delegate (object sender, RoutedEventArgs e)
            {
                RaiseExpanded(e.OriginalSource);
            }));
        }

        /// <summary>节点的展开状态发生变化时触发。</summary>
        public event EventHandler<FluentTreeNodeEventArgs> NodeExpandedChanged;

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentTreeView),
            new PropertyMetadata(new CornerRadius(4)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary><see cref="ItemHeightProperty"/> 的默认行高（DIP）。</summary>
        public const double DefaultItemHeight = 30;

        /// <summary>单行高度的下限（DIP）：再小就点不中，也放不下字形。</summary>
        public const double MinimumItemHeight = 8;

        /// <summary>单行高度的上限（DIP）：条目容器直接把行高当 Height 用，无穷值会让 StackPanel 量出无穷 DesiredSize。</summary>
        public const double MaxItemHeight = 1024;

        /// <summary>单行节点的高度，条目容器按祖先绑定读取。非有限值退回 <see cref="DefaultItemHeight"/>，有限值夹进 [&lt;see cref="MinimumItemHeight"/>, &lt;see cref="MaxItemHeight"/&gt;]。</summary>
        [Category("Fluent UI")]
        [Description("单行节点的高度。")]
        public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
            "ItemHeight",
            typeof(double),
            typeof(FluentTreeView),
            new PropertyMetadata(DefaultItemHeight, null, CoerceItemHeight));

        private static object CoerceItemHeight(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!FluentPainting.IsFinite(value))
            {
                return DefaultItemHeight;
            }

            return Math.Min(Math.Max(value, MinimumItemHeight), MaxItemHeight);
        }

        public double ItemHeight
        {
            get { return (double)GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
        }

        /// <summary><see cref="SelectedNodeChanged"/> 上一次通知到的节点，用于去重：
        /// 数据侧选中与 <see cref="TreeView.SelectedItem" /> 分两步落地，中间态不该多报一次变化。</summary>
        private FluentTreeNode _notifiedNode;

        /// <summary>数据侧已认定选中、但容器可能还没生成出来的节点（根层做了条目虚拟化）。</summary>
        private FluentTreeNode _pendingNode;

        /// <summary><see cref="_pendingNode"/> 所在的根节点，用来在集合改动后判断这个期望值还在不在树上。</summary>
        private FluentTreeNode _pendingRoot;

        /// <summary>当前选中的节点数据，对应蓝本同名的 <c>SelectedNode</c>。赋值会沿数据树找到该节点、
        /// 展开它的各级祖先再选中；选中落在数据侧，所以节点在不在视口里、容器有没有生成都不影响结果。
        /// 节点不在树里时是空操作。传 null 取消选中。</summary>
        [Browsable(false)]
        [Description("当前选中的树节点，赋值可选中深层节点。")]
        public FluentTreeNode SelectedNode
        {
            get
            {
                FluentTreeNode node = NodeOf(SelectedItem);
                return node != null ? node : _pendingNode;
            }
            set { SelectNode(value); }
        }

        /// <summary>选中节点变化后触发，命名对齐蓝本的 <c>SelectedNodeChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("选中节点变化后触发。")]
        public event EventHandler SelectedNodeChanged;

        /// <summary>触发 <see cref="SelectedNodeChanged"/>。</summary>
        protected virtual void OnSelectedNodeChanged(EventArgs e)
        {
            EventHandler handler = SelectedNodeChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>
        /// 选中某节点：祖先的展开与目标节点的选中都写在数据上（见 <see cref="FluentTreeNode.IsSelected"/>），
        /// 根层虚拟化下目标还没生成容器也能选中，等它进视口自然亮起来。
        /// </summary>
        public void SelectNode(FluentTreeNode node)
        {
            if (node == null)
            {
                TreeViewItem current = ContainerFor(SelectedItem);
                if (current != null)
                {
                    current.SetCurrentValue(TreeViewItem.IsSelectedProperty, false);
                }
                else if (_pendingNode != null)
                {
                    _pendingNode.IsSelected = false;
                }

                _pendingNode = null;
                _pendingRoot = null;
                NotifySelectedNode();
                return;
            }

            var path = new System.Collections.Generic.List<object>();
            if (!TryFindPath(Items, node, path))
            {
                return;
            }

            // 旧选中若还留在数据上，等它被重新生成出来就会把选中抢回去，先清掉。
            if (_pendingNode != null && !ReferenceEquals(_pendingNode, node))
            {
                _pendingNode.IsSelected = false;
            }

            for (int i = 0; i < path.Count - 1; i++)
            {
                // 祖先在视口外时容器不存在，展开只能按数据逐层写；容器生成时会读回这个值。
                ((FluentTreeNode)path[i]).IsExpanded = true;
            }

            _pendingNode = node;
            _pendingRoot = path[0] as FluentTreeNode;
            node.IsSelected = true;
            NotifySelectedNode();
        }

        /// <summary>
        /// 根节点集合，命名对齐 WinformUi 的 <c>RootNodes</c>。
        /// 就是 WPF 的 <see cref="ItemsControl.Items"/>（同一个实例，不是快照），蓝本代码里的
        /// <c>treeView.RootNodes.Add(node)</c> 可以原样搬过来。
        /// </summary>
        [Browsable(false)]
        [Description("根节点集合，等价于 Items。")]
        public ItemCollection RootNodes
        {
            get { return Items; }
        }

        /// <summary>
        /// 蓝本的 <c>Rebuild()</c>：把数据树重新灌进条目容器。
        /// WPF 侧 <see cref="FluentTreeNode"/> 自带属性通知、<see cref="FluentTreeNode.Nodes"/> 是可通知集合，
        /// 正常改数据不需要调用；只有在换绑了不支持通知的数据源、或复用同一批对象改完内容界面没跟上时兜底。
        /// 调用后按对象引用还原选中项，不会像重新赋值 <see cref="ItemsControl.ItemsSource"/> 那样丢掉选择。
        /// </summary>
        public void Rebuild()
        {
            FluentTreeNode selected = SelectedNode;

            if (ItemsSource != null)
            {
                var source = ItemsSource;
                ItemsSource = null;
                ItemsSource = source;
            }
            else
            {
                var snapshot = new System.Collections.Generic.List<object>();
                for (int i = 0; i < Items.Count; i++)
                {
                    snapshot.Add(Items[i]);
                }

                Items.Clear();
                for (int i = 0; i < snapshot.Count; i++)
                {
                    Items.Add(snapshot[i]);
                }
            }

            PulseLayout();

            if (selected != null)
            {
                SelectNode(selected);
            }
        }

        /// <summary>
        /// 展开一层后需要再走一次排版，子容器才会被生成。<see cref="UIElement.UpdateLayout" /> 只在
        /// 元素已接到呈现源（窗口已 Show）时起作用，未显示的宿主里得自己按现有尺寸补排一次。
        /// </summary>
        private void PulseLayout()
        {
            UpdateLayout();
            Size size = RenderSize;
            if (size.Width <= 0 || size.Height <= 0)
            {
                return;
            }

            Measure(size);
            Arrange(new Rect(0, 0, size.Width, size.Height));
        }

        /// <summary>
        /// <see cref="TreeView.SelectedItem" /> 绑数据项时给出的是节点数据，直接塞 <see cref="TreeViewItem" /> 时给出的才是容器，
        /// 两种形态在这里归一成节点数据。
        /// </summary>
        private static FluentTreeNode NodeOf(object selected)
        {
            var node = selected as FluentTreeNode;
            if (node != null)
            {
                return node;
            }

            var container = selected as TreeViewItem;
            return container == null ? null : container.DataContext as FluentTreeNode;
        }

        /// <summary>把当前选中项反查成条目容器，数据项要沿树逐层查已生成的容器。</summary>
        private TreeViewItem ContainerFor(object selected)
        {
            if (selected == null)
            {
                return null;
            }

            var container = selected as TreeViewItem;
            if (container != null)
            {
                return container;
            }

            return FindContainerFor(this, selected);
        }

        private static TreeViewItem FindContainerFor(ItemsControl parent, object data)
        {
            for (int i = 0; i < parent.Items.Count; i++)
            {
                var container = parent.ItemContainerGenerator.ContainerFromIndex(i) as TreeViewItem;
                if (container == null)
                {
                    continue;
                }

                if (ReferenceEquals(container.DataContext, data) || ReferenceEquals(container.Header, data))
                {
                    return container;
                }

                TreeViewItem nested = FindContainerFor(container, data);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static bool TryFindPath(System.Collections.IEnumerable items, FluentTreeNode node, System.Collections.Generic.List<object> path)
        {
            return TryFindPath(items, node, path, new System.Collections.Generic.HashSet<FluentTreeNode>());
        }

        /// <summary>带访问集下潜：外部集合绕开 <see cref="FluentTreeNode"/> 的成环守卫时，这里也不能把进程走下去。</summary>
        private static bool TryFindPath(System.Collections.IEnumerable items, FluentTreeNode node, System.Collections.Generic.List<object> path, System.Collections.Generic.HashSet<FluentTreeNode> seen)
        {
            foreach (object item in items)
            {
                var data = item as FluentTreeNode;
                if (data == null || !seen.Add(data))
                {
                    continue;
                }

                path.Add(data);
                if (ReferenceEquals(data, node))
                {
                    return true;
                }

                if (TryFindPath(data.Nodes, node, path, seen))
                {
                    return true;
                }

                path.RemoveAt(path.Count - 1);
            }

            return false;
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == SelectedItemProperty)
            {
                FluentTreeNode real = NodeOf(e.NewValue);
                if (real != null)
                {
                    if (_pendingNode != null && !ReferenceEquals(_pendingNode, real))
                    {
                        // 用户点了别的节点：视图只会让已生成的容器让位，未生成的那个要靠数据清掉。
                        _pendingNode.IsSelected = false;
                    }

                    _pendingNode = real;
                    _pendingRoot = null;
                }
                else if (_pendingNode != null && !_pendingNode.IsSelected)
                {
                    // 折叠祖先这类「容器被丢掉顺带取消选中」的情形，期望值已经不成立了。
                    _pendingNode = null;
                }

                NotifySelectedNode();
            }
        }

        /// <summary>
        /// 条目集合变动后回收失效的期望选中：未生成的容器不会被视图通知，
        /// 根节点被移除或整表重置后，<see cref="SelectedNode"/> 不能继续报一个不在树上的节点。
        /// 只在移除/重置时核对，批量灌数据仍是一趟。
        /// </summary>
        protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            if (_pendingNode == null || _pendingRoot == null)
            {
                return;
            }

            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add)
            {
                return;
            }

            if (!Items.Contains(_pendingRoot))
            {
                _pendingNode.IsSelected = false;
                _pendingNode = null;
                _pendingRoot = null;
                NotifySelectedNode();
            }
        }

        /// <summary>选中节点与上次通知的不是同一个时才触发 <see cref="SelectedNodeChanged"/>。</summary>
        private void NotifySelectedNode()
        {
            FluentTreeNode node = SelectedNode;
            if (ReferenceEquals(node, _notifiedNode))
            {
                return;
            }

            _notifiedNode = node;
            OnSelectedNodeChanged(EventArgs.Empty);
        }

        private static readonly HierarchicalDataTemplate NodeTemplate = CreateNodeTemplate();

        private static HierarchicalDataTemplate CreateNodeTemplate()
        {
            var row = new FrameworkElementFactory(typeof(StackPanel));
            row.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

            var icon = new FrameworkElementFactory(typeof(ContentPresenter));
            icon.SetBinding(ContentPresenter.ContentProperty, new Binding("Icon"));
            icon.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 6, 0));
            icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            icon.SetValue(ContentPresenter.FocusableProperty, false);
            row.AppendChild(icon);

            var text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new Binding("Text"));
            text.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            row.AppendChild(text);

            var template = new HierarchicalDataTemplate(typeof(FluentTreeNode));
            template.ItemsSource = new Binding("Nodes");
            template.VisualTree = row;
            return template;
        }

        private void RaiseExpanded(object source)
        {
            EventHandler<FluentTreeNodeEventArgs> handler = NodeExpandedChanged;
            if (handler == null)
            {
                return;
            }

            TreeViewItem container = source as TreeViewItem;
            handler(this, new FluentTreeNodeEventArgs(container == null ? null : container.DataContext as FluentTreeNode));
        }
    }

    /// <summary><see cref="FluentTreeView.NodeExpandedChanged"/> 的参数。</summary>
    public sealed class FluentTreeNodeEventArgs : EventArgs
    {
        public FluentTreeNodeEventArgs(FluentTreeNode node)
        {
            Node = node;
        }

        /// <summary>状态变化的节点；数据不是 <see cref="FluentTreeNode"/> 时可能为 null。</summary>
        public FluentTreeNode Node { get; private set; }
    }

    /// <summary>
    /// 树节点数据项：文本、图标、标签与子节点集合。<see cref="FluentTreeView"/> 内置了匹配本类型的层级模板，
    /// 因此 <c>RootNodes</c>（WinformUi 的说法）在这里就是直接往 <see cref="ItemsControl.Items"/> 或
    /// <see cref="ItemsControl.ItemsSourceProperty"/> 里放本类型的实例。
    /// </summary>
    public sealed class FluentTreeNode : INotifyPropertyChanged
    {
        public FluentTreeNode()
        {
            Nodes = new FluentTreeNodeCollection(this);
        }

        private string _text = string.Empty;
        private IconElement _icon;
        private bool _isExpanded;
        private bool _isSelected;

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>节点显示文本。</summary>
        public string Text
        {
            get { return _text; }
            set
            {
                if (_text == value)
                {
                    return;
                }

                _text = value ?? string.Empty;
                Raise("Text");
            }
        }

        /// <summary>节点图标；XAML 里可直接写图标名。</summary>
        public IconElement Icon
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

        /// <summary>随节点携带的业务数据。</summary>
        public object Tag { get; set; }

        /// <summary>展开状态，与容器双向同步。</summary>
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

        /// <summary>
        /// 选中状态，与条目容器双向同步。根层做了条目虚拟化，容器可能压根没生成，
        /// 因此程序化选中走这里（见 <see cref="FluentTreeView.SelectNode"/>）比摆容器可靠；
        /// 单选仍由 <see cref="TreeView"/> 维持，换选时旧节点的这项会被写回 false。
        /// </summary>
        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected == value)
                {
                    return;
                }

                _isSelected = value;
                Raise("IsSelected");
            }
        }

        /// <summary>
        /// 子节点集合，构造时即创建（默认实例带「不能把自己装进自己」的守卫，见 <see cref="FluentTreeNodeCollection"/>）；
        /// 保留 setter 是为了能在 XAML 里用隐式集合语法写树，但换上的外部集合不再受该守卫保护。
        /// </summary>
        public ObservableCollection<FluentTreeNode> Nodes { get; set; }

        /// <summary>
        /// 本节点或其任一后代是否是 <paramref name="node"/>。带访问集，
        /// 已经成环的脏数据也不会把调用方一起拖进死循环。
        /// </summary>
        internal bool Holds(FluentTreeNode node)
        {
            if (node == null)
            {
                return false;
            }

            var visited = new System.Collections.Generic.HashSet<FluentTreeNode>();
            var pending = new System.Collections.Generic.Stack<FluentTreeNode>();
            pending.Push(this);

            while (pending.Count > 0)
            {
                FluentTreeNode current = pending.Pop();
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
                    FluentTreeNode child = current.Nodes[i];
                    if (child != null)
                    {
                        pending.Push(child);
                    }
                }
            }

            return false;
        }

        private void Raise(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        /// <summary>
        /// 带成环守卫的子节点集合：把节点装进它自己或它的后代里，拉平与查找会跟着环一直走下去，
        /// 直接栈溢出把进程带走，所以在这里就地拒绝（蓝本 <c>FluentTreeNodeCollection.Guard</c> 同款）。
        /// </summary>
        private sealed class FluentTreeNodeCollection : ObservableCollection<FluentTreeNode>
        {
            private readonly FluentTreeNode _owner;

            public FluentTreeNodeCollection(FluentTreeNode owner)
            {
                _owner = owner;
            }

            protected override void InsertItem(int index, FluentTreeNode item)
            {
                Guard(item);
                base.InsertItem(index, item);
            }

            protected override void SetItem(int index, FluentTreeNode item)
            {
                Guard(item);
                base.SetItem(index, item);
            }

            private void Guard(FluentTreeNode item)
            {
                if (item != null && (ReferenceEquals(item, _owner) || item.Holds(_owner)))
                {
                    throw new ArgumentException("节点不能放进自己里面。", "item");
                }
            }
        }
    }
}
