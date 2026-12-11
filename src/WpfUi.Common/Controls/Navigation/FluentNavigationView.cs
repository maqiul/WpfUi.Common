using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>导航栏的摆放方式。</summary>
    public enum NavigationPaneDisplayMode
    {
        /// <summary>左侧常驻，可折叠成图标条。</summary>
        Left,

        /// <summary>左侧默认收成图标条，展开时把内容顶过去。</summary>
        LeftCompact,

        /// <summary>左侧默认隐藏，点菜单按钮时以浮层方式盖在内容之上。</summary>
        LeftMinimal,

        /// <summary>顶部横向排列。</summary>
        Top
    }

    /// <summary>
    /// 导航项基类（对应 WinformUi 的 <c>NavigationViewItem</c> 家族）：自身即可视容器，
    /// 所以 XAML 里可以直接写 <c>&lt;ui:NavigationViewItem Content="主页" Icon="Home24"/&gt;</c>。
    /// <para><see cref="ContentControl.Content"/> 即项文字，<see cref="FrameworkElement.Tag"/> 作为导航参数传给目标页。</para>
    /// </summary>
    public abstract class NavigationViewItemBase : ContentControl
    {
        /// <summary>项图标。可给符号枚举、字形字符串或现成的 <see cref="IconElement"/>。</summary>
        [Category("Fluent UI")]
        [Description("导航项图标。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(NavigationViewItemBase),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>点击后要导航到的页面类型；为 null 时只切换选中、不换页。</summary>
        [Category("Fluent UI")]
        [Description("点击后导航到的页面类型。")]
        public static readonly DependencyProperty TargetPageTypeProperty = DependencyProperty.Register(
            "TargetPageType",
            typeof(Type),
            typeof(NavigationViewItemBase),
            new PropertyMetadata(null));

        public Type TargetPageType
        {
            get { return GetValue(TargetPageTypeProperty) as Type; }
            set { SetValue(TargetPageTypeProperty, value); }
        }

        /// <summary>该项是否可被选中并响应点击（分区标题与分隔线为 false）。</summary>
        internal virtual bool IsSelectable
        {
            get { return false; }
        }

        /// <summary>沿可视树向上找到承载它的 <see cref="FluentNavigationView"/>。</summary>
        internal static FluentNavigationView FindOwnerView(DependencyObject source)
        {
            while (source != null)
            {
                FluentNavigationView view = source as FluentNavigationView;
                if (view != null)
                {
                    return view;
                }

                source = source is Visual || source is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(source)
                    : LogicalTreeHelper.GetParent(source);
            }

            return null;
        }
    }

    /// <summary>导航栏里的普通可点击项。</summary>
    [ToolboxItem(true)]
    [Description("Fluent 导航项。")]
    public class NavigationViewItem : NavigationViewItemBase
    {
        static NavigationViewItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NavigationViewItem), new FrameworkPropertyMetadata(typeof(NavigationViewItem)));
            FocusableProperty.OverrideMetadata(typeof(NavigationViewItem), new FrameworkPropertyMetadata(true));
        }

        /// <summary>用文字、图标与目标页创建导航项。</summary>
        public NavigationViewItem(string content, IconElement icon, Type targetPageType)
        {
            Content = content;
            Icon = icon;
            TargetPageType = targetPageType;
        }

        /// <summary>创建导航项。</summary>
        public NavigationViewItem()
        {
        }

        /// <summary>是否为当前选中项，由宿主 <see cref="FluentNavigationView"/> 维护。</summary>
        [Category("Fluent UI")]
        [Description("是否为当前选中项。")]
        public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
            "IsSelected",
            typeof(bool),
            typeof(NavigationViewItem),
            new FrameworkPropertyMetadata(false));

        public bool IsSelected
        {
            get { return (bool)GetValue(IsSelectedProperty); }
            set { SetValue(IsSelectedProperty, value); }
        }

        internal override bool IsSelectable
        {
            get { return true; }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            FluentNavigationView view = FindOwnerView(this);
            if (view != null)
            {
                view.SelectItem(this, true);
                e.Handled = true;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Enter || e.Key == Key.Space)
            {
                FluentNavigationView view = FindOwnerView(this);
                if (view != null)
                {
                    view.SelectItem(this, true);
                    e.Handled = true;
                }
            }
        }
    }

    /// <summary>导航分区标题，不可选中；导航栏收成图标条时隐藏。</summary>
    [ToolboxItem(true)]
    [Description("Fluent 导航分区标题。")]
    public class NavigationViewItemHeader : NavigationViewItemBase
    {
        static NavigationViewItemHeader()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NavigationViewItemHeader), new FrameworkPropertyMetadata(typeof(NavigationViewItemHeader)));
        }

        /// <summary>用文字创建分区标题。</summary>
        public NavigationViewItemHeader(string text)
        {
            Content = text;
        }

        /// <summary>创建分区标题。</summary>
        public NavigationViewItemHeader()
        {
        }
    }

    /// <summary>导航分隔线，不可选中。</summary>
    [ToolboxItem(true)]
    [Description("Fluent 导航分隔线。")]
    public class NavigationViewItemSeparator : NavigationViewItemBase
    {
        static NavigationViewItemSeparator()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NavigationViewItemSeparator), new FrameworkPropertyMetadata(typeof(NavigationViewItemSeparator)));
        }
    }

    /// <summary>
    /// 导航视图（对应 WinformUi 的 <c>FluentNavigationView</c>）：导航栏 + 内嵌 <see cref="FluentFrame"/>，
    /// 点选导航项即按 <see cref="NavigationViewItemBase.TargetPageType"/> 换页。
    /// <para>
    /// 与 WinformUi 的度量一致：项高 38、汉堡行高 48、图标 16、选中项左侧 3×16 强调色指示条；
    /// 收起态宽 48 只留图标，此时分区标题让位、分隔线变矮。样式全部在
    /// <c>Themes/Controls/FluentNavigation.xaml</c>，代码只负责选中、导航与几何推导。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Items")]
    [DefaultProperty("Items")]
    [TemplatePart(Name = PartPane, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartItemsHost, Type = typeof(ItemsControl))]
    [TemplatePart(Name = PartFooterItemsHost, Type = typeof(ItemsControl))]
    [TemplatePart(Name = PartFrame, Type = typeof(FluentFrame))]
    [TemplatePart(Name = PartPaneToggle, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PartBackButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PartScrim, Type = typeof(UIElement))]
    [Description("Fluent 导航视图；导航栏 + 内容帧。")]
    public class FluentNavigationView : Control
    {
        private const string PartPane = "PART_Pane";
        private const string PartItemsHost = "PART_ItemsHost";
        private const string PartFooterItemsHost = "PART_FooterItemsHost";
        private const string PartFrame = "PART_Frame";
        private const string PartPaneToggle = "PART_PaneToggle";
        private const string PartBackButton = "PART_BackButton";
        private const string PartScrim = "PART_Scrim";
        private const string PartFooterDivider = "PART_FooterDivider";

        static FluentNavigationView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentNavigationView), new FrameworkPropertyMetadata(typeof(FluentNavigationView)));
        }

        /// <summary>创建导航视图。</summary>
        public FluentNavigationView()
        {
            var items = new ObservableCollection<NavigationViewItemBase>();
            var footerItems = new ObservableCollection<NavigationViewItemBase>();
            items.CollectionChanged += delegate { RefreshHosts(); };
            footerItems.CollectionChanged += delegate { RefreshHosts(); };
            SetValue(ItemsPropertyKey, items);
            SetValue(FooterItemsPropertyKey, footerItems);
            SetValue(PaneVisualWidthPropertyKey, 220.0);
        }

        /// <summary>选中项变化后触发。</summary>
        public event EventHandler SelectionChanged;

        /// <summary>
        /// 导航项集合。注册成只读依赖属性（与 <c>ItemsControl.Items</c> 同一套路）：
        /// 纯 CLR 只读属性返回泛型集合时，XAML 的 <c>&lt;View.Items&gt;</c> 元素写法会报 MC3080，
        /// 只有走 PropertyKey 的只读属性才允许标记扩展往里追加子项。
        /// </summary>
        [Category("Fluent UI")]
        [Description("导航栏上方的导航项。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public static readonly DependencyPropertyKey ItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            "Items",
            typeof(ObservableCollection<NavigationViewItemBase>),
            typeof(FluentNavigationView),
            new PropertyMetadata(null));

        /// <summary><see cref="Items"/> 的依赖属性标识。</summary>
        public static readonly DependencyProperty ItemsProperty = ItemsPropertyKey.DependencyProperty;

        /// <summary>导航栏上方的导航项；XAML 里直接写子元素即可填充。</summary>
        public ObservableCollection<NavigationViewItemBase> Items
        {
            get { return GetValue(ItemsProperty) as ObservableCollection<NavigationViewItemBase>; }
        }

        /// <summary><see cref="FooterItems"/> 的只读依赖属性标识。</summary>
        [Category("Fluent UI")]
        [Description("钉在导航栏底部的导航项。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public static readonly DependencyPropertyKey FooterItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            "FooterItems",
            typeof(ObservableCollection<NavigationViewItemBase>),
            typeof(FluentNavigationView),
            new PropertyMetadata(null));

        /// <summary><see cref="FooterItems"/> 的依赖属性标识。</summary>
        public static readonly DependencyProperty FooterItemsProperty = FooterItemsPropertyKey.DependencyProperty;

        /// <summary>钉在导航栏底部的导航项。</summary>
        public ObservableCollection<NavigationViewItemBase> FooterItems
        {
            get { return GetValue(FooterItemsProperty) as ObservableCollection<NavigationViewItemBase>; }
        }

        /// <summary>数据源形式的导航项；赋值即覆盖 <see cref="Items"/>。</summary>
        [Category("Fluent UI")]
        [Description("导航项数据源。")]
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource",
            typeof(IEnumerable),
            typeof(FluentNavigationView),
            new PropertyMetadata(null, OnItemsSourceChanged));

        public IEnumerable ItemsSource
        {
            get { return GetValue(ItemsSourceProperty) as IEnumerable; }
            set { SetValue(ItemsSourceProperty, value); }
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentNavigationView view = (FluentNavigationView)d;
            view.Items.Clear();
            IEnumerable source = e.NewValue as IEnumerable;
            if (source != null)
            {
                foreach (object item in source)
                {
                    NavigationViewItemBase navItem = item as NavigationViewItemBase;
                    if (navItem != null)
                    {
                        view.Items.Add(navItem);
                    }
                }
            }

            view.RefreshHosts();
        }

        /// <summary>
        /// 导航栏摆放方式。切到 <see cref="NavigationPaneDisplayMode.LeftCompact"/> /
        /// <see cref="NavigationPaneDisplayMode.LeftMinimal"/> 会把 <see cref="IsPaneOpen"/> 置回 false。
        /// </summary>
        [Category("Fluent UI")]
        [Description("导航栏摆放方式。切到 Compact/Minimal 时会自动收起导航栏。")]
        public static readonly DependencyProperty PaneDisplayModeProperty = DependencyProperty.Register(
            "PaneDisplayMode",
            typeof(NavigationPaneDisplayMode),
            typeof(FluentNavigationView),
            new PropertyMetadata(NavigationPaneDisplayMode.Left, OnPaneDisplayModeChanged));

        public NavigationPaneDisplayMode PaneDisplayMode
        {
            get { return (NavigationPaneDisplayMode)GetValue(PaneDisplayModeProperty); }
            set { SetValue(PaneDisplayModeProperty, value); }
        }

        /// <summary>展开态导航栏宽度（DIP），与 WinformUi 默认 220 一致。</summary>
        [Category("Fluent UI")]
        [Description("展开态导航栏宽度。")]
        public static readonly DependencyProperty PaneWidthProperty = DependencyProperty.Register(
            "PaneWidth",
            typeof(double),
            typeof(FluentNavigationView),
            new FrameworkPropertyMetadata(220.0, OnLayoutChanged));

        public double PaneWidth
        {
            get { return (double)GetValue(PaneWidthProperty); }
            set { SetValue(PaneWidthProperty, value); }
        }

        /// <summary>收起态（仅图标）导航栏宽度（DIP）。</summary>
        [Category("Fluent UI")]
        [Description("收起态导航栏宽度。")]
        public static readonly DependencyProperty CompactPaneWidthProperty = DependencyProperty.Register(
            "CompactPaneWidth",
            typeof(double),
            typeof(FluentNavigationView),
            new FrameworkPropertyMetadata(48.0, OnLayoutChanged));

        public double CompactPaneWidth
        {
            get { return (double)GetValue(CompactPaneWidthProperty); }
            set { SetValue(CompactPaneWidthProperty, value); }
        }

        /// <summary>
        /// 导航栏是否展开。汉堡按钮切换它；Minimal 模式下展开即为浮层。
        /// 赋 <see cref="PaneDisplayMode"/> 为 Compact / Minimal 时会把它改成 false，反向不会自动改，
        /// 所以在切换模式之后再显式设 <c>true</c> 仍然有效。
        /// </summary>
        [Category("Fluent UI")]
        [Description("导航栏是否展开。")]
        public static readonly DependencyProperty IsPaneOpenProperty = DependencyProperty.Register(
            "IsPaneOpen",
            typeof(bool),
            typeof(FluentNavigationView),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnLayoutChanged));

        public bool IsPaneOpen
        {
            get { return (bool)GetValue(IsPaneOpenProperty); }
            set { SetValue(IsPaneOpenProperty, value); }
        }

        /// <summary>是否显示返回按钮。</summary>
        [Category("Fluent UI")]
        [Description("是否显示返回按钮。")]
        public static readonly DependencyProperty IsBackButtonVisibleProperty = DependencyProperty.Register(
            "IsBackButtonVisible",
            typeof(bool),
            typeof(FluentNavigationView),
            new PropertyMetadata(true));

        public bool IsBackButtonVisible
        {
            get { return (bool)GetValue(IsBackButtonVisibleProperty); }
            set { SetValue(IsBackButtonVisibleProperty, value); }
        }

        /// <summary>导航栏底色。默认与页面同层，展开为浮层时才真正遮住内容。</summary>
        [Category("Fluent UI")]
        [Description("导航栏底色。")]
        public static readonly DependencyProperty PaneBackgroundProperty = DependencyProperty.Register(
            "PaneBackground",
            typeof(Brush),
            typeof(FluentNavigationView),
            new PropertyMetadata(null));

        public Brush PaneBackground
        {
            get { return GetValue(PaneBackgroundProperty) as Brush; }
            set { SetValue(PaneBackgroundProperty, value); }
        }

        private static readonly DependencyPropertyKey PaneVisualWidthPropertyKey = DependencyProperty.RegisterReadOnly(
            "PaneVisualWidth", typeof(double), typeof(FluentNavigationView), new PropertyMetadata(220.0));

        /// <summary><see cref="PaneVisualWidth"/> 的依赖属性。</summary>
        public static readonly DependencyProperty PaneVisualWidthProperty = PaneVisualWidthPropertyKey.DependencyProperty;

        /// <summary>导航栏此刻占据的宽度（DIP）；Top 模式为 0，此时由模板改用固定行高。</summary>
        [Browsable(false)]
        public double PaneVisualWidth
        {
            get { return (double)GetValue(PaneVisualWidthProperty); }
            private set { SetValue(PaneVisualWidthPropertyKey, value); }
        }

        private static readonly DependencyPropertyKey ContentInsetPropertyKey = DependencyProperty.RegisterReadOnly(
            "ContentInset", typeof(Thickness), typeof(FluentNavigationView), new PropertyMetadata(new Thickness(220, 0, 0, 0)));

        /// <summary><see cref="ContentInset"/> 的依赖属性。</summary>
        public static readonly DependencyProperty ContentInsetProperty = ContentInsetPropertyKey.DependencyProperty;

        /// <summary>内容区为让开导航栏所需的边距；模板用它给内容列定位。</summary>
        [Browsable(false)]
        public Thickness ContentInset
        {
            get { return (Thickness)GetValue(ContentInsetProperty); }
            private set { SetValue(ContentInsetPropertyKey, value); }
        }

        private static readonly DependencyPropertyKey IsPaneCompactPropertyKey = DependencyProperty.RegisterReadOnly(
            "IsPaneCompact", typeof(bool), typeof(FluentNavigationView), new PropertyMetadata(false));

        /// <summary><see cref="IsPaneCompact"/> 的依赖属性；导航项样式据此隐藏文字。</summary>
        public static readonly DependencyProperty IsPaneCompactProperty = IsPaneCompactPropertyKey.DependencyProperty;

        /// <summary>导航栏是否处于仅图标的收起态。</summary>
        [Browsable(false)]
        public bool IsPaneCompact
        {
            get { return (bool)GetValue(IsPaneCompactProperty); }
            private set { SetValue(IsPaneCompactPropertyKey, value); }
        }

        private static readonly DependencyPropertyKey CanGoBackPropertyKey = DependencyProperty.RegisterReadOnly(
            "CanGoBack", typeof(bool), typeof(FluentNavigationView), new PropertyMetadata(false));

        /// <summary><see cref="CanGoBack"/> 的依赖属性。</summary>
        public static readonly DependencyProperty CanGoBackProperty = CanGoBackPropertyKey.DependencyProperty;

        /// <summary>内嵌导航帧是否有可后退的历史。</summary>
        [Browsable(false)]
        public bool CanGoBack
        {
            get { return (bool)GetValue(CanGoBackProperty); }
            private set { SetValue(CanGoBackPropertyKey, value); }
        }

        private static readonly DependencyPropertyKey SelectedItemPropertyKey = DependencyProperty.RegisterReadOnly(
            "SelectedItem", typeof(NavigationViewItem), typeof(FluentNavigationView), new PropertyMetadata(null));

        /// <summary><see cref="SelectedItem"/> 的依赖属性。</summary>
        public static readonly DependencyProperty SelectedItemProperty = SelectedItemPropertyKey.DependencyProperty;

        /// <summary>当前选中项；赋值等价于 <see cref="SelectItem(NavigationViewItemBase,bool)"/> 且触发导航。</summary>
        [Browsable(false)]
        [Description("当前选中的导航项。")]
        public NavigationViewItem SelectedItem
        {
            get { return (NavigationViewItem)GetValue(SelectedItemProperty); }
            set { SelectItem(value, true); }
        }

        /// <summary>内嵌的导航帧，需要直接控制导航时使用。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentFrame Frame
        {
            get { return _frame; }
        }

        private ItemsControl _itemsHost;
        private ItemsControl _footerItemsHost;
        private FluentFrame _frame;
        private ButtonBase _backButton;
        private ButtonBase _paneToggle;
        private UIElement _scrim;
        private FrameworkElement _footerDivider;

        /// <summary>选中某个导航项；<paramref name="navigate"/> 为 true 且该项设了目标页时执行导航。</summary>
        public void SelectItem(NavigationViewItemBase item, bool navigate)
        {
            NavigationViewItem selectable = item as NavigationViewItem;
            if (selectable == null || ReferenceEquals(SelectedItem, selectable) || !selectable.IsEnabled)
            {
                return;
            }

            NavigationViewItem previous = SelectedItem;
            if (previous != null)
            {
                previous.IsSelected = false;
            }

            SetValue(SelectedItemPropertyKey, selectable);
            selectable.IsSelected = true;

            if (navigate && selectable.TargetPageType != null && _frame != null)
            {
                _frame.Navigate(selectable.TargetPageType, selectable.Tag);
            }

            RaiseSelectionChanged();
        }

        /// <summary>后退一页，并把高亮同步到退到的那一页。</summary>
        public void GoBack()
        {
            if (_frame == null)
            {
                return;
            }

            _frame.GoBack();
            SyncSelectionToFrame();
        }

        /// <summary>前进一页，并把高亮同步到前进到的那一页。</summary>
        public void GoForward()
        {
            if (_frame == null)
            {
                return;
            }

            _frame.GoForward();
            SyncSelectionToFrame();
        }

        /// <summary>直接导航到某个页面；若存在指向该页的导航项则顺带选中。</summary>
        public FrameworkElement Navigate(Type pageType, object parameter)
        {
            FrameworkElement page = _frame == null ? null : _frame.Navigate(pageType, parameter);
            SelectItemByPageType(pageType, parameter);
            return page;
        }

        /// <summary>把选中高亮切到指向 <paramref name="pageType"/> 的导航项（不触发导航）。</summary>
        public void SelectItemByPageType(Type pageType)
        {
            SelectItemByPageType(pageType, null);
        }

        /// <summary>
        /// 按页型 + 导航参数选中对应项：同一页型可以挂多个带不同 Tag 的导航项，
        /// 只按类型回查会把高亮落到第一个同名项上，前后退时就会出现「页面对、高亮错」。
        /// </summary>
        /// <param name="pageType">目标页类型。</param>
        /// <param name="parameter">导航参数，与导航项的 Tag 比较；为空表示不做参数匹配。</param>
        public void SelectItemByPageType(Type pageType, object parameter)
        {
            NavigationViewItem match = FindItem(pageType, parameter, Items);
            if (match == null)
            {
                match = FindItem(pageType, parameter, FooterItems);
            }

            if (match == null || ReferenceEquals(match, SelectedItem))
            {
                return;
            }

            SelectItem(match, false);
            RaiseSelectionChanged();
        }

        private static NavigationViewItem FindItem(Type pageType, object parameter, IEnumerable<NavigationViewItemBase> source)
        {
            if (pageType == null)
            {
                return null;
            }

            NavigationViewItem sameType = null;
            foreach (NavigationViewItemBase item in source)
            {
                NavigationViewItem selectable = item as NavigationViewItem;
                if (selectable == null || selectable.TargetPageType != pageType)
                {
                    continue;
                }

                if (Equals(selectable.Tag, parameter))
                {
                    return selectable;
                }

                if (sameType == null)
                {
                    sameType = selectable;
                }
            }

            // 没有带该参数的项时退回按类型匹配（例如外部直接 Navigate 到某个页型）
            return parameter == null ? sameType : null;
        }

        private static NavigationViewItem FindItem(Type pageType, IEnumerable<NavigationViewItemBase> source)
        {
            return FindItem(pageType, null, source);
        }

        private void RaiseSelectionChanged()
        {
            EventHandler handler = SelectionChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void SyncSelectionToFrame()
        {
            if (_frame != null)
            {
                SelectItemByPageType(_frame.CurrentPageType, _frame.CurrentParameter);
            }

            UpdateBackState();
        }

        private void UpdateBackState()
        {
            CanGoBack = _frame != null && _frame.CanGoBack;
        }

        private void RefreshHosts()
        {
            if (_itemsHost != null)
            {
                _itemsHost.ItemsSource = Items;
            }

            if (_footerItemsHost != null)
            {
                _footerItemsHost.ItemsSource = FooterItems;
            }

            if (_footerDivider != null)
            {
                // 底部项为空时那条线会凭空悬在导航栏中间；顶栏模式也没有「底部」可言
                _footerDivider.Visibility = FooterItems.Count > 0 && PaneDisplayMode != NavigationPaneDisplayMode.Top
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            AdoptPreselectedItem();
        }

        /// <summary>
        /// XAML 直接在项上写 <c>IsSelected="True"</c> 时，项目加入集合那一刻还没有可用视图，
        /// 单靠该项的属性变化通知不到这里；每次刷新集合时补一次收养，保证首屏有页可看。
        /// </summary>
        private void AdoptPreselectedItem()
        {
            if (SelectedItem != null)
            {
                return;
            }

            foreach (NavigationViewItemBase baseItem in Items)
            {
                NavigationViewItem item = baseItem as NavigationViewItem;
                if (item != null && item.IsSelected && item.IsEnabled)
                {
                    SelectItem(item, true);
                    return;
                }
            }

            foreach (NavigationViewItemBase baseItem in FooterItems)
            {
                NavigationViewItem item = baseItem as NavigationViewItem;
                if (item != null && item.IsSelected && item.IsEnabled)
                {
                    SelectItem(item, true);
                    return;
                }
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_paneToggle != null)
            {
                _paneToggle.Click -= OnPaneToggleClick;
            }

            if (_backButton != null)
            {
                _backButton.Click -= OnBackClick;
            }

            if (_scrim != null)
            {
                _scrim.MouseLeftButtonDown -= OnScrimClick;
            }

            if (_frame != null)
            {
                _frame.Navigated -= OnFrameNavigated;
            }

            _itemsHost = GetTemplateChild(PartItemsHost) as ItemsControl;
            _footerItemsHost = GetTemplateChild(PartFooterItemsHost) as ItemsControl;
            _frame = GetTemplateChild(PartFrame) as FluentFrame;
            _backButton = GetTemplateChild(PartBackButton) as ButtonBase;
            _paneToggle = GetTemplateChild(PartPaneToggle) as ButtonBase;
            _scrim = GetTemplateChild(PartScrim) as UIElement;
            _footerDivider = GetTemplateChild(PartFooterDivider) as FrameworkElement;

            if (_paneToggle != null)
            {
                _paneToggle.Click += OnPaneToggleClick;
            }

            if (_backButton != null)
            {
                _backButton.Click += OnBackClick;
            }

            if (_scrim != null)
            {
                _scrim.MouseLeftButtonDown += OnScrimClick;
            }

            if (_frame != null)
            {
                _frame.Navigated += OnFrameNavigated;
            }

            RefreshHosts();

            NavigationViewItem selected = SelectedItem;
            if (selected != null)
            {
                selected.IsSelected = true;

                // XAML 里预先选中的项构造时还没有帧可导航，模板落地后补一次，否则首屏是空白内容区
                if (_frame != null && _frame.CurrentPage == null && selected.IsEnabled && selected.TargetPageType != null)
                {
                    _frame.Navigate(selected.TargetPageType, selected.Tag);
                }
            }

            UpdateMetrics();
            UpdateBackState();
        }

        private void OnScrimClick(object sender, MouseButtonEventArgs e)
        {
            IsPaneOpen = false;
            e.Handled = true;
        }

        private void OnFrameNavigated(object sender, EventArgs e)
        {
            UpdateBackState();
        }

        private void OnBackClick(object sender, RoutedEventArgs e)
        {
            GoBack();
        }

        private void OnPaneToggleClick(object sender, RoutedEventArgs e)
        {
            IsPaneOpen = !IsPaneOpen;
        }

        private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentNavigationView)d).UpdateMetrics();
        }

        /// <summary>
        /// 切到 <c>LeftCompact</c> / <c>LeftMinimal</c> 时把 <see cref="IsPaneOpen"/> 落回 false。
        /// 两者的设计意图都是「默认收起」（前者收成图标条、后者藏到汉堡后面），而 <c>IsPaneOpen</c> 的默认值是
        /// true 且几何只看它，不改写就会出现：Minimal 出厂即浮层 + 遮罩压住内容，Compact 直接退化成 <c>Left</c> 的全宽常驻栏。
        /// 之后消费者再显式赋 <c>IsPaneOpen</c> 仍然有效（属性赋值顺序决定谁最终生效）。
        /// </summary>
        private static void OnPaneDisplayModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentNavigationView view = (FluentNavigationView)d;
            NavigationPaneDisplayMode mode = (NavigationPaneDisplayMode)e.NewValue;
            if (mode == NavigationPaneDisplayMode.LeftCompact || mode == NavigationPaneDisplayMode.LeftMinimal)
            {
                view.IsPaneOpen = false;
            }

            view.UpdateMetrics();
        }

        /// <summary>顶栏模式下导航栏的高度。</summary>
        public const double TopPaneHeight = 48;

        private static readonly DependencyPropertyKey IsPaneOverlayPropertyKey = DependencyProperty.RegisterReadOnly(
            "IsPaneOverlay", typeof(bool), typeof(FluentNavigationView), new PropertyMetadata(false));

        /// <summary><see cref="IsPaneOverlay"/> 的依赖属性。</summary>
        public static readonly DependencyProperty IsPaneOverlayProperty = IsPaneOverlayPropertyKey.DependencyProperty;

        /// <summary>导航栏此刻是否以浮层方式盖在内容之上（而非顶开内容）。</summary>
        [Browsable(false)]
        public bool IsPaneOverlay
        {
            get { return (bool)GetValue(IsPaneOverlayProperty); }
            private set { SetValue(IsPaneOverlayPropertyKey, value); }
        }

        private static readonly DependencyPropertyKey IsPaneToggleOnlyPropertyKey = DependencyProperty.RegisterReadOnly(
            "IsPaneToggleOnly", typeof(bool), typeof(FluentNavigationView), new PropertyMetadata(false));

        /// <summary><see cref="IsPaneToggleOnly"/> 的依赖属性。</summary>
        public static readonly DependencyProperty IsPaneToggleOnlyProperty = IsPaneToggleOnlyPropertyKey.DependencyProperty;

        /// <summary>
        /// 导航栏此刻是否只剩汉堡按钮那一列：仅在 <see cref="NavigationPaneDisplayMode.LeftMinimal"/> 且未展开时为 true。
        /// 模板据此把项列表整块折叠，只留唤出浮层的按钮。
        /// </summary>
        [Browsable(false)]
        public bool IsPaneToggleOnly
        {
            get { return (bool)GetValue(IsPaneToggleOnlyProperty); }
            private set { SetValue(IsPaneToggleOnlyPropertyKey, value); }
        }

        private void UpdateMetrics()
        {
            bool minimal = PaneDisplayMode == NavigationPaneDisplayMode.LeftMinimal;
            bool compact = PaneDisplayMode != NavigationPaneDisplayMode.Top && !IsPaneOpen;
            IsPaneCompact = compact;
            IsPaneOverlay = minimal;
            IsPaneToggleOnly = minimal && !IsPaneOpen;

            if (PaneDisplayMode == NavigationPaneDisplayMode.Top)
            {
                PaneVisualWidth = 0;
                ContentInset = new Thickness(0, TopPaneHeight, 0, 0);
                return;
            }

            if (compact)
            {
                // Minimal 也保留一条 CompactPaneWidth 宽的列（模板把项列表折起来，只剩汉堡）。
                // 按 0 宽收起会把汉堡一起裁掉，浮层再也唤不出来。
                PaneVisualWidth = CompactPaneWidth;
                ContentInset = new Thickness(CompactPaneWidth, 0, 0, 0);
                return;
            }

            PaneVisualWidth = PaneWidth;
            // Minimal 展开时导航栏盖在内容之上，内容仍旧只让出那一列，展开/收起不改变内容位置
            ContentInset = minimal ? new Thickness(CompactPaneWidth, 0, 0, 0) : new Thickness(PaneWidth, 0, 0, 0);
            RefreshHosts();
        }
    }
}
