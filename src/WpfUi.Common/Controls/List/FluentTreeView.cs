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

        /// <summary>单行节点的高度，条目容器按祖先绑定读取。</summary>
        [Category("Fluent UI")]
        [Description("单行节点的高度。")]
        public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
            "ItemHeight",
            typeof(double),
            typeof(FluentTreeView),
            new PropertyMetadata(30.0));

        public double ItemHeight
        {
            get { return (double)GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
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
            Nodes = new ObservableCollection<FluentTreeNode>();
        }

        private string _text = string.Empty;
        private IconElement _icon;
        private bool _isExpanded;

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

        /// <summary>子节点集合，构造时即创建；保留 setter 是为了能在 XAML 里用隐式集合语法写树。</summary>
        public ObservableCollection<FluentTreeNode> Nodes { get; set; }

        private void Raise(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
