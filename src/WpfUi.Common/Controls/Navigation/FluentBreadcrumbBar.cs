using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 面包屑条目点击事件参数：带上被点条目的索引与原始数据项。
    /// 对应 WinformUi 面包屑的 <c>ItemClicked(sender, index)</c>，
    /// 这里换成 <see cref="RoutedEventArgs"/> 以便作为路由事件冒泡。
    /// </summary>
    public sealed class FluentBreadcrumbItemEventArgs : RoutedEventArgs
    {
        private readonly int _index;
        private readonly object _item;

        /// <summary>由 <see cref="FluentBreadcrumbBar"/> 在触发 <c>ItemClicked</c> 时构造。</summary>
        internal FluentBreadcrumbItemEventArgs(RoutedEvent routedEvent, object source, int index, object item)
            : base(routedEvent, source)
        {
            _index = index;
            _item = item;
        }

        /// <summary>被点击条目在路径中的下标（0 起）。</summary>
        public int Index
        {
            get { return _index; }
        }

        /// <summary>被点击条目的原始数据项（字符串路径时为该项文字）。</summary>
        public object Item
        {
            get { return _item; }
        }
    }

    /// <summary>
    /// 面包屑条目：<see cref="FluentBreadcrumbBar"/> 自动生成的容器，本身是可聚焦、
    /// 可回车 / 空格触发的 <see cref="ButtonBase"/>。路径末项由父栏标记为
    /// <see cref="IsCurrentPage"/>，呈现为当前页（不加悬停高亮、不画分隔符、不可点、字重更粗）。
    /// 对应 WinformUi 面包屑条里的单个条目，那边整条自绘，这里一项一控件。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 面包屑条目，通常由 FluentBreadcrumbBar 自动生成。")]
    public class FluentBreadcrumbItem : ButtonBase
    {
        static FluentBreadcrumbItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentBreadcrumbItem), new FrameworkPropertyMetadata(typeof(FluentBreadcrumbItem)));
        }

        /// <summary>创建面包屑条目。</summary>
        public FluentBreadcrumbItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>是否为路径末项（当前页）。由 <see cref="FluentBreadcrumbBar"/> 维护，请勿手工赋值。</summary>
        [Category("Fluent UI")]
        [Description("是否为路径末项（当前页）：不可点击、无分隔符、字重更粗。")]
        public static readonly DependencyProperty IsCurrentPageProperty = DependencyProperty.Register(
            "IsCurrentPage",
            typeof(bool),
            typeof(FluentBreadcrumbItem),
            new PropertyMetadata(false, OnIsCurrentPageChanged));

        /// <summary>当前页标记，见 <see cref="IsCurrentPageProperty"/>；由父栏维护，外部只读。</summary>
        public bool IsCurrentPage
        {
            get { return (bool)GetValue(IsCurrentPageProperty); }
            internal set { SetValue(IsCurrentPageProperty, value); }
        }

        private static void OnIsCurrentPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentBreadcrumbItem item = (FluentBreadcrumbItem)d;

            // 当前页不进 Tab 顺序；可点条目沿用 ButtonBase 默认可聚焦，回车 / 空格由 ButtonBase 原生触发 Click
            item.Focusable = !item.IsCurrentPage;
            KeyboardNavigation.SetIsTabStop(item, !item.IsCurrentPage);
        }
    }

    /// <summary>
    /// 面包屑栏：以「条目 + 右向尖角分隔符」呈现层级路径，末项即当前页。
    /// 对应 WinformUi 的 <c>FluentBreadcrumbBar</c>（定义在 FluentTabControl.cs 尾部，
    /// 整条自绘 + 命中测试），WPF 化改为真正的 <see cref="ItemsControl"/>：
    /// 条目是自动生成的 <see cref="FluentBreadcrumbItem"/> 容器，悬停 / 焦点 / 键盘都交给原生状态机。
    /// <para><see cref="ItemsControl.Items"/> 里放字符串或任意对象（对象按 <c>ToString()</c> 显示）。
    /// 点击非末项触发 <see cref="ItemClicked"/>；蓝本里「整条鼠标手型、TabStop=false」由条目各自承接。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 面包屑栏，末项为当前页，点击条目触发 ItemClicked。")]
    public class FluentBreadcrumbBar : ItemsControl
    {
        static FluentBreadcrumbBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentBreadcrumbBar), new FrameworkPropertyMetadata(typeof(FluentBreadcrumbBar)));
        }

        /// <summary>创建面包屑栏。</summary>
        public FluentBreadcrumbBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            // 容器点击经 Click 冒泡统一收口：手工放进 Items 的条目容器也能覆盖到
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnItemClick));
            ItemContainerGenerator.StatusChanged += delegate { UpdateCurrentItem(); };
        }

        /// <summary>点击了非末项条目：负载含条目下标与原始数据项，语义等同 WinformUi 的 <c>ItemClicked(sender, index)</c>。</summary>
        public static readonly RoutedEvent ItemClickedEvent = EventManager.RegisterRoutedEvent(
            "ItemClicked",
            RoutingStrategy.Bubble,
            typeof(EventHandler<FluentBreadcrumbItemEventArgs>),
            typeof(FluentBreadcrumbBar));

        /// <summary>条目点击路由事件的 CLR 包装，见 <see cref="ItemClickedEvent"/>。</summary>
        public event EventHandler<FluentBreadcrumbItemEventArgs> ItemClicked
        {
            add { AddHandler(ItemClickedEvent, value); }
            remove { RemoveHandler(ItemClickedEvent, value); }
        }

        /// <summary>整体替换路径，对应 WinformUi 的 <c>SetPath(params string[])</c>。
        /// 使用 <see cref="ItemsControl.ItemsSource"/> 绑定时请改数据源而不是调本方法。</summary>
        public void SetPath(params string[] items)
        {
            Items.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    Items.Add(items[i]);
                }
            }
        }

        /// <summary>条目原样作容器（手工放 <see cref="FluentBreadcrumbItem"/> 时不再包一层）。</summary>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentBreadcrumbItem;
        }

        /// <summary>为字符串 / 普通对象生成 <see cref="FluentBreadcrumbItem"/> 容器。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentBreadcrumbItem();
        }

        /// <summary>Items 变化（含换绑 ItemsSource 后集合被整体刷新）后重排「当前页」标记。</summary>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            ScheduleCurrentItemRefresh();
        }

        /// <summary>模板就位后补一次标记（首帧容器此时才生成）。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            UpdateCurrentItem();
        }

        private void OnItemClick(object sender, RoutedEventArgs e)
        {
            FluentBreadcrumbItem item = e.OriginalSource as FluentBreadcrumbItem;
            if (item == null || item.IsCurrentPage)
            {
                return;
            }

            int index = ItemContainerGenerator.IndexFromContainer(item);
            if (index < 0)
            {
                return;
            }

            FluentBreadcrumbItemEventArgs args = new FluentBreadcrumbItemEventArgs(ItemClickedEvent, this, index, item.Content);
            RaiseEvent(args);
        }

        private void ScheduleCurrentItemRefresh()
        {
            // 集合变化发生在布局之前，容器还没就位；压到 Loaded 优先级、渲染完成后统一刷新
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(UpdateCurrentItem));
        }

        private void UpdateCurrentItem()
        {
            if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
            {
                return;
            }

            int count = Items.Count;
            for (int i = 0; i < count; i++)
            {
                FluentBreadcrumbItem item = ItemContainerGenerator.ContainerFromIndex(i) as FluentBreadcrumbItem;
                if (item != null)
                {
                    item.IsCurrentPage = i == count - 1;
                }
            }
        }
    }
}
