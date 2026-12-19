using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 浏览器式选项卡（对应 WinformUi 的 <c>FluentTabView</c>）：在 <see cref="FluentTabControl"/> 之上
    /// 加「可关闭页签 + 右上角加号 + 拖动重排」，表头放不下时换行堆叠，与蓝本的多行排布一致。
    /// <para>
    /// 蓝本用 <c>FluentTabViewPage</c> 自己维护页面集合；WPF 这边页签就是 <see cref="FluentTabViewItem"/>，
    /// 内容照旧走 <see cref="ContentControl.Content"/>，因此 ItemsSource、绑定、模板全部可用。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedIndexChanged")]
    [Description("可关闭、可加页、可拖动重排的 Fluent 选项卡。")]
    public class FluentTabView : FluentTabControl
    {
        private const string PartAddButton = "PART_AddButton";

        private Button _addButton;
        private bool _isDraggingTab;
        private int _dragIndex = -1;
        private Point _dragAnchor;

        static FluentTabView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTabView), new FrameworkPropertyMetadata(typeof(FluentTabView)));
        }

        /// <summary>创建选项卡视图。</summary>
        public FluentTabView()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            AddHandler(FluentTabItem.CloseRequestedEvent, new RoutedEventHandler(OnTabCloseRequested));
            PreviewMouseLeftButtonDown += OnHeaderPreviewMouseDown;
            PreviewMouseMove += OnHeaderPreviewMouseMove;
            PreviewMouseLeftButtonUp += OnHeaderPreviewMouseUp;
            // 捕获被别处抢走时收尾事件根本不会送到（蓝本 OnCaptureLost 兜的就是这一段）
            AddHandler(Mouse.LostMouseCaptureEvent, new MouseEventHandler(OnHeaderLostMouseCapture), true);
        }

        /// <summary>是否显示右上角加号并允许新增页签。默认 true。</summary>
        [Category("Fluent UI")]
        [Description("是否显示右上角加号并允许新增页签。")]
        public static readonly DependencyProperty CanAddTabsProperty = DependencyProperty.Register(
            "CanAddTabs",
            typeof(bool),
            typeof(FluentTabView),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public bool CanAddTabs
        {
            get { return (bool)GetValue(CanAddTabsProperty); }
            set { SetValue(CanAddTabsProperty, value); }
        }

        /// <summary>是否允许按住表头左右拖动换序。默认 true。</summary>
        [Category("Fluent UI")]
        [Description("是否允许拖动表头换序。")]
        public static readonly DependencyProperty CanReorderTabsProperty = DependencyProperty.Register(
            "CanReorderTabs",
            typeof(bool),
            typeof(FluentTabView),
            new PropertyMetadata(true));

        public bool CanReorderTabs
        {
            get { return (bool)GetValue(CanReorderTabsProperty); }
            set { SetValue(CanReorderTabsProperty, value); }
        }

        /// <summary>新页签的默认关闭策略：只有页签自己没显式设过 <see cref="FluentTabItem.IsClosable"/> 时才生效。</summary>
        [Category("Fluent UI")]
        [Description("页签默认是否可关闭。")]
        public static readonly DependencyProperty CanCloseTabsProperty = DependencyProperty.Register(
            "CanCloseTabs",
            typeof(bool),
            typeof(FluentTabView),
            new PropertyMetadata(true, OnCanCloseTabsChanged));

        public bool CanCloseTabs
        {
            get { return (bool)GetValue(CanCloseTabsProperty); }
            set { SetValue(CanCloseTabsProperty, value); }
        }

        private static void OnCanCloseTabsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentTabView)d).ApplyClosablePolicy();
        }

        /// <summary>
        /// 把 <see cref="CanCloseTabs"/> 下发给每个没被用户显式设过的页签。
        /// 集合变化时也要重跑：XAML 里的页签是整批进集合的（Reset），逐条判断会漏掉它们。
        /// </summary>
        private void ApplyClosablePolicy()
        {
            bool canClose = CanCloseTabs;
            for (int i = 0; i < Items.Count; i++)
            {
                FluentTabViewItem tab = Items[i] as FluentTabViewItem;
                if (tab != null && !tab.IsClosableExplicit)
                {
                    tab.ApplyClosablePolicy(canClose);
                }
            }
        }

        /// <summary>即将新增页签时触发；把 <c>Cancel</c> 置为 true 可否掉这次新增。</summary>
        public event EventHandler<TabViewTabAddingEventArgs> TabAdding;

        /// <summary>即将关闭页签时触发；把 <c>Cancel</c> 置为 true 可否掉这次关闭。</summary>
        public event EventHandler<TabViewTabClosingEventArgs> TabClosing;

        /// <summary>当前选中的页签。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentTabViewItem SelectedTab
        {
            get { return SelectedItem as FluentTabViewItem; }
            set { SelectedItem = value; }
        }

        /// <summary>蓝本命名的别名，与 <see cref="SelectedTab"/> 同一个页签（蓝本的 <c>FluentTabViewPage</c> 在本库是 <see cref="FluentTabViewItem"/>）。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentTabViewItem SelectedPage
        {
            get { return SelectedTab; }
            set { SelectedTab = value; }
        }

        /// <summary>
        /// 新增一个页签：先抛 <see cref="TabAdding"/>，处理程序可以取消、也可以塞进自己的页签；
        /// 没页签时按 <c>title</c>（或按宿主 UI 文化取词的兜底名，见 <c>UiText.TabFallback</c>）建一个，
        /// 加完立刻选中它。
        /// </summary>
        /// <returns>实际加入的页签；被取消时返回 null。</returns>
        public FluentTabViewItem AddTab(FluentTabViewItem tab, string title)
        {
            TabViewTabAddingEventArgs args = new TabViewTabAddingEventArgs(tab);
            OnTabAdding(args);
            if (args.Cancel)
            {
                return null;
            }

            FluentTabViewItem target = args.Tab;
            if (target == null)
            {
                target = new FluentTabViewItem();
                args.Tab = target;
                title = title ?? UiText.TabFallback(Items.Count + 1);
            }

            RegisterPage(target, title);
            SelectedItem = target;
            return target;
        }

        /// <summary>不带上标题的新增，等价于点加号。</summary>
        public FluentTabViewItem AddTab()
        {
            return AddTab(null, null);
        }

        /// <summary>
        /// 页签集合，命名对齐 WinformUi 的 <c>Pages</c>（蓝本的 <c>FluentTabViewPage</c> 在本库是 <see cref="FluentTabViewItem"/>）。
        /// 返回的就是 WPF 的 <see cref="ItemsControl.Items"/>，可直接枚举与增删。
        /// </summary>
        [Browsable(false)]
        [Description("页签集合，等价于 Items。")]
        public ItemCollection Pages
        {
            get { return Items; }
        }

        /// <summary>
        /// 蓝本的 <c>AddPage(page, title)</c>：只登记页签、不抛 <see cref="TabAdding"/>，
        /// 用于在事件处理程序之外自己造好页签再塞进来。页签已存在或传 null 时什么都不做；
        /// 当前没有任何选中项时，新页签会被选中（本库沿用 WPF 规则，不会自动抢选已有选中项）。
        /// </summary>
        /// <param name="page">要登记的页签。</param>
        /// <param name="title">页签标题；传 null 保留页签自己的 <see cref="FluentTabViewItem.Title"/>。</param>
        public void AddPage(FluentTabViewItem page, string title)
        {
            RegisterPage(page, title);
            if (SelectedIndex < 0)
            {
                SelectedItem = page;
            }
        }

        /// <summary><see cref="AddPage(FluentTabViewItem,string)"/> 的省略标题重载。</summary>
        public void AddPage(FluentTabViewItem page)
        {
            AddPage(page, null);
        }

        /// <summary>把页签加进条带：套用标题、继承可关闭策略，重复登记直接跳过。</summary>
        private void RegisterPage(FluentTabViewItem page, string title)
        {
            if (page == null || Items.Contains(page))
            {
                return;
            }

            if (title != null)
            {
                page.Title = title;
            }

            if (!page.IsClosableExplicit)
            {
                page.ApplyClosablePolicy(CanCloseTabs);
            }

            Items.Add(page);
        }

        /// <summary>派生类可在此拦截新增：改 <c>args.Tab</c> 换页签，或置 <c>args.Cancel</c> 取消。</summary>
        protected virtual void OnTabAdding(TabViewTabAddingEventArgs args)
        {
            EventHandler<TabViewTabAddingEventArgs> handler = TabAdding;
            if (handler != null)
            {
                handler(this, args);
            }
        }

        /// <summary>派生类可在此拦截关闭：置 <c>args.Cancel</c> 即可留下页签。</summary>
        protected virtual void OnTabClosing(TabViewTabClosingEventArgs args)
        {
            EventHandler<TabViewTabClosingEventArgs> handler = TabClosing;
            if (handler != null)
            {
                handler(this, args);
            }
        }

        /// <summary>关掉某个页签，会先走 <see cref="TabClosing"/>；被取消或页签不属于本视图时返回 false。</summary>
        public bool CloseTab(FluentTabViewItem tab)
        {
            if (tab == null || !Items.Contains(tab))
            {
                return false;
            }

            TabViewTabClosingEventArgs args = new TabViewTabClosingEventArgs(tab);
            OnTabClosing(args);
            if (args.Cancel)
            {
                return false;
            }

            Items.Remove(tab);
            return true;
        }

        /// <summary>关掉当前选中的页签。</summary>
        public bool CloseSelectedTab()
        {
            return CloseTab(SelectedTab);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (_addButton != null)
            {
                _addButton.Click -= OnAddButtonClick;
            }

            _addButton = GetTemplateChild(PartAddButton) as Button;
            if (_addButton != null)
            {
                _addButton.Click += OnAddButtonClick;
            }
        }

        private void OnAddButtonClick(object sender, RoutedEventArgs e)
        {
            AddTab();
        }

        private void OnTabCloseRequested(object sender, RoutedEventArgs e)
        {
            FluentTabItem item = e.Source as FluentTabItem;
            if (item == null)
            {
                return;
            }

            CloseTab(item as FluentTabViewItem);
            e.Handled = true;
        }

        /// <summary>
        /// 页签数量变化后刷新表头高度与默认关闭策略；绑定 ItemsSource 时不介入页签集合。
        /// </summary>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            ApplyTabHeight();
            ApplyClosablePolicy();
        }

        #region 拖动换序

        private void OnHeaderPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!CanReorderTabs || e.ChangedButton != MouseButton.Left || ItemsSource != null)
            {
                return;
            }

            FluentTabItem tab = FindTab(e.OriginalSource as DependencyObject);
            if (tab == null)
            {
                return;
            }

            _dragIndex = Items.IndexOf(tab);
            _dragAnchor = e.GetPosition(this);
            if (_dragIndex < 0)
            {
                return;
            }

            _isDraggingTab = true;
        }

        private void OnHeaderPreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDraggingTab)
            {
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                // 抬起没送到（捕获被抢走等）时留下的旧状态，会让下一次随手横扫表头按旧索引误换序
                EndTabDrag();
                return;
            }

            Point point = e.GetPosition(this);

            // 位移超过 4 DIP 才算拖动，否则点一下就会误换序
            if (Math.Abs(point.X - _dragAnchor.X) < 4 && Math.Abs(point.Y - _dragAnchor.Y) < 4)
            {
                return;
            }

            FluentTabItem target = FindTab(e.OriginalSource as DependencyObject);
            if (target == null || ReferenceEquals(target, Items[_dragIndex]))
            {
                return;
            }

            int to = Items.IndexOf(target);
            if (to < 0 || to == _dragIndex)
            {
                return;
            }

            object moved = Items[_dragIndex];
            object selected = SelectedItem;
            Items.RemoveAt(_dragIndex);
            Items.Insert(to, moved);

            // 拖的正是选中页签时，移除会让 Selector 丢掉选中、内容区一片空白；按引用还原（蓝本 MoveTab 同款）
            if (selected != null && !ReferenceEquals(selected, SelectedItem))
            {
                SetCurrentValue(SelectedItemProperty, selected);
            }

            _dragIndex = to;
            _dragAnchor = point;
        }

        private void OnHeaderPreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            EndTabDrag();
        }

        private void OnHeaderLostMouseCapture(object sender, MouseEventArgs e)
        {
            EndTabDrag();
        }

        private void EndTabDrag()
        {
            _isDraggingTab = false;
            _dragIndex = -1;
        }

        private FluentTabItem FindTab(DependencyObject source)
        {
            while (source != null && !(source is FluentTabItem))
            {
                source = VisualTreeHelper.GetParent(source);
                if (source == null)
                {
                    return null;
                }
            }

            return source as FluentTabItem;
        }

        #endregion
    }

    /// <summary>
    /// <see cref="FluentTabView"/> 的页签：标题既能用 <see cref="Title"/> 直接给字符串，
    /// 也能用 WPF 的 <see cref="ContentControl.Content"/>；两者都填时表头显示 Content。
    /// </summary>
    [ToolboxItem(true)]
    [Description("可关闭、带图标的 Fluent 页签。")]
    public class FluentTabViewItem : FluentTabItem
    {
        private bool _isClosableExplicit;
        private bool _closableSnapshotTaken;
        private bool _applyingPolicy;

        static FluentTabViewItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTabViewItem), new FrameworkPropertyMetadata(typeof(FluentTabViewItem)));
        }

        /// <summary>创建页签。</summary>
        public FluentTabViewItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>页签标题，对应 WinformUi 页面集合里每页的 Text。</summary>
        [Category("Fluent UI")]
        [Description("页签标题。")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title",
            typeof(string),
            typeof(FluentTabViewItem),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        /// <summary>
        /// 是否被用户显式赋过 <see cref="FluentTabItem.IsClosable"/>；显式赋过的页签不受容器策略影响。
        /// <para>第一次被问到时看一眼本地值：XAML 写 <c>IsClosable="False"</c> 即使等于默认值也会留下本地值，
        /// 而属性回调对「赋了个默认值」是察觉不到的，只靠回调会漏掉这一种写法。</para>
        /// </summary>
        internal bool IsClosableExplicit
        {
            get
            {
                if (!_closableSnapshotTaken)
                {
                    _isClosableExplicit = ReadLocalValue(IsClosableProperty) != DependencyProperty.UnsetValue;
                    _closableSnapshotTaken = true;
                }

                return _isClosableExplicit;
            }
        }

        /// <summary>用户赋值（XAML 特性或代码）都算「显式」，容器策略下发的那一次不算。</summary>
        protected override void OnIsClosableValueChanged()
        {
            if (!_applyingPolicy)
            {
                _isClosableExplicit = true;
                _closableSnapshotTaken = true;
            }
        }

        /// <summary>容器下发关闭策略专用：写入值但不把页签标记成「用户设过」。</summary>
        internal void ApplyClosablePolicy(bool value)
        {
            _applyingPolicy = true;
            try
            {
                SetValue(IsClosableProperty, value);
            }
            finally
            {
                _applyingPolicy = false;
            }
        }
    }

    /// <summary><see cref="FluentTabView.TabAdding"/> 的负载。</summary>
    public sealed class TabViewTabAddingEventArgs : CancelEventArgs
    {
        internal TabViewTabAddingEventArgs(FluentTabViewItem tab)
        {
            Tab = tab;
        }

        /// <summary>即将加入的页签；处理程序可以换成自己的实例。</summary>
        public FluentTabViewItem Tab { get; internal set; }

        /// <summary>蓝本命名的别名，与 <see cref="Tab"/> 同一个对象。</summary>
        public FluentTabViewItem Page
        {
            get { return Tab; }
            internal set { Tab = value; }
        }
    }

    /// <summary><see cref="FluentTabView.TabClosing"/> 的负载。</summary>
    public sealed class TabViewTabClosingEventArgs : CancelEventArgs
    {
        internal TabViewTabClosingEventArgs(FluentTabViewItem tab)
        {
            Tab = tab;
        }

        /// <summary>即将关闭的页签。</summary>
        public FluentTabViewItem Tab { get; private set; }

        /// <summary>蓝本命名的别名，与 <see cref="Tab"/> 同一个对象。</summary>
        public FluentTabViewItem Page
        {
            get { return Tab; }
        }
    }
}
