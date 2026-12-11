using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 选项卡容器（对应 WinformUi 的 <c>FluentTabControl</c>）：直接继承 WPF 的
    /// <see cref="TabControl"/>，只换外观与表头行为，Items / SelectedItem / SelectedIndex
    /// 这套数据语义原样保留，绑定与 <c>ContentTemplate</c> 都能照常使用。
    /// <para>
    /// 蓝本自己维护 <c>TabPages</c> 列表并把内容面板叠在控件上；WPF 已有 <see cref="TabItem"/> 与
    /// <see cref="TabControl"/> 的配对机制，再做一套只会和 XAML 打架，所以这里只做外观层。
    /// 想要「可关闭 / 可加页 / 可拖动重排」的浏览器式选项卡用 <see cref="FluentTabView"/>。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Items")]
    [Description("Fluent 风格选项卡容器，支持顶部与底部两种表头位置。")]
    public class FluentTabControl : TabControl
    {
        /// <summary>表头行高度，与 WinformUi 的 36 对齐。</summary>
        public const double DefaultTabHeight = 36;

        static FluentTabControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTabControl), new FrameworkPropertyMetadata(typeof(FluentTabControl)));
        }

        /// <summary>创建 Fluent 选项卡容器。</summary>
        public FluentTabControl()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>单个表头的高度；小于 24 时按 24 处理，与蓝本一致。</summary>
        [Category("Fluent UI")]
        [Description("单个表头的高度。")]
        public static readonly DependencyProperty TabHeightProperty = DependencyProperty.Register(
            "TabHeight",
            typeof(double),
            typeof(FluentTabControl),
            new FrameworkPropertyMetadata(DefaultTabHeight, FrameworkPropertyMetadataOptions.AffectsMeasure, OnTabHeightChanged, CoerceTabHeight));

        public double TabHeight
        {
            get { return (double)GetValue(TabHeightProperty); }
            set { SetValue(TabHeightProperty, value); }
        }

        /// <summary>
        /// 页签集合，命名对齐 WinformUi 的 <c>TabPages</c>。
        /// 返回的就是 WPF 的 <see cref="ItemsControl.Items"/>（同一实例，不是快照），蓝本的
        /// <c>tabControl.TabPages.Add(page)</c> 可直接写成 <c>tabControl.TabPages.Add(new FluentTabItem(...))</c>。
        /// 蓝本的 <c>FluentTabPage</c> 在本库对应 <see cref="FluentTabItem"/>。
        /// </summary>
        [Browsable(false)]
        [Description("页签集合，等价于 Items。")]
        public ItemCollection TabPages
        {
            get { return Items; }
        }

        /// <summary>追加一个页签并返回它，对应蓝本 <c>AddTab(text, content)</c>；
        /// 首个页签会自动成为选中项（WPF 的 <c>Selector.SelectedIndex</c> 规则）。</summary>
        public FluentTabItem AddTab(string text, object content)
        {
            var tab = new FluentTabItem(text, content);
            Items.Add(tab);
            if (SelectedIndex < 0)
            {
                SelectedIndex = 0;
            }

            return tab;
        }

        private static object CoerceTabHeight(DependencyObject d, object baseValue)        {
            double value = (double)baseValue;
            return value < 24 ? 24 : value;
        }

        private static void OnTabHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTabControl control = (FluentTabControl)d;
            control.ApplyTabHeight();
        }

        /// <summary>把 <see cref="TabHeight"/> 下发给每个表头容器；换页、加页后都要重跑一遍。</summary>
        protected void ApplyTabHeight()
        {
            double height = TabHeight;
            for (int i = 0; i < Items.Count; i++)
            {
                FluentTabItem tab = ItemContainerGenerator.ContainerFromIndex(i) as FluentTabItem;
                if (tab != null)
                {
                    tab.SetStripHeight(height);
                }
            }
        }

        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentTabItem();
        }

        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentTabItem;
        }

        protected override void OnItemsSourceChanged(System.Collections.IEnumerable oldValue, System.Collections.IEnumerable newValue)
        {
            base.OnItemsSourceChanged(oldValue, newValue);
            ApplyTabHeight();
        }

        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            RaiseSelectedIndexChanged();
        }

        /// <summary>选中项变化后触发，命名对齐 WinformUi 的 <c>SelectedIndexChanged</c>。</summary>
        public event EventHandler SelectedIndexChanged;

        internal void RaiseSelectedIndexChanged()
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// Fluent 选项卡页签（对应 WinformUi 选项卡的「一页」）：在 <see cref="TabItem"/> 之上补一个
    /// 可直接赋 <see cref="SymbolRegular"/> 的 <see cref="Icon"/>，其余语义完全交给 WPF。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 选项卡页签，支持 SymbolRegular 图标。")]
    public class FluentTabItem : TabItem
    {
        private const string PartCloseButton = "PART_CloseButton";

        private Button _closeButton;

        static FluentTabItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTabItem), new FrameworkPropertyMetadata(typeof(FluentTabItem)));
        }

        /// <summary>创建页签。</summary>
        public FluentTabItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>按蓝本 <c>FluentTabPage(text, content)</c> 的写法一次给足表头文字与页内容。</summary>
        public FluentTabItem(string text, object content)
            : this()
        {
            Header = text;
            Content = content;
        }

        /// <summary>表头上的关闭按钮被按下时冒泡上来，由 <see cref="FluentTabView"/> 决定要不要真的关掉。</summary>
        public static readonly RoutedEvent CloseRequestedEvent = EventManager.RegisterRoutedEvent(
            "CloseRequested",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(FluentTabItem));

        public event RoutedEventHandler CloseRequested
        {
            add { AddHandler(CloseRequestedEvent, value); }
            remove { RemoveHandler(CloseRequestedEvent, value); }
        }

        /// <summary>表头左侧图标，可直接赋值 <c>SymbolRegular</c> 枚举；保持空枚举则不显示。</summary>
        [Category("Fluent UI")]
        [Description("表头图标，可直接赋值 SymbolRegular 枚举。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentTabItem),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>
        /// 表头是否画关闭按钮。由 <see cref="FluentTabView"/> 的关闭策略写入，普通选项卡用不上。
        /// <para>这里用属性回调而不是派生类里再藏一个 setter：XAML 写 <c>IsClosable="False"</c> 时
        /// 解析器认的是这根依赖属性（属主是本类），派生类的 <c>new</c> 属性根本不会被调用，
        /// 「用户设过」这件事只能从属性变化本身得知。</para>
        /// </summary>
        [Category("Fluent UI")]
        [Description("表头是否显示关闭按钮。")]
        public static readonly DependencyProperty IsClosableProperty = DependencyProperty.Register(
            "IsClosable",
            typeof(bool),
            typeof(FluentTabItem),
            new PropertyMetadata(false, OnIsClosableChanged));

        public bool IsClosable
        {
            get { return (bool)GetValue(IsClosableProperty); }
            set { SetValue(IsClosableProperty, value); }
        }

        private static void OnIsClosableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentTabItem)d).OnIsClosableValueChanged();
        }

        /// <summary><see cref="IsClosableProperty"/> 变化时调用，派生类可据此区分用户赋值与容器策略下发。</summary>
        protected virtual void OnIsClosableValueChanged()
        {
        }

        internal static readonly DependencyPropertyKey StripHeightPropertyKey = DependencyProperty.RegisterReadOnly(
            "StripHeight",
            typeof(double),
            typeof(FluentTabItem),
            new FrameworkPropertyMetadata(FluentTabControl.DefaultTabHeight, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>当前表头行高，由所属 <see cref="FluentTabControl"/> 统一下发。</summary>
        public static readonly DependencyProperty StripHeightProperty = StripHeightPropertyKey.DependencyProperty;

        public double StripHeight
        {
            get { return (double)GetValue(StripHeightProperty); }
        }

        internal void SetStripHeight(double value)
        {
            SetValue(StripHeightPropertyKey, value);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (_closeButton != null)
            {
                _closeButton.Click -= OnCloseButtonClick;
            }

            _closeButton = GetTemplateChild(PartCloseButton) as Button;
            if (_closeButton != null)
            {
                _closeButton.Click += OnCloseButtonClick;
            }
        }

        private void OnCloseButtonClick(object sender, RoutedEventArgs e)
        {
            RaiseEvent(new RoutedEventArgs(CloseRequestedEvent, this));
        }
    }
}
