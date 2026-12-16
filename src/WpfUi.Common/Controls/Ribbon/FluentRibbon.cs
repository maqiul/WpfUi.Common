using System.Windows.Automation.Peers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 功能区（Ribbon）：一行标签头压在分组的命令面板上，对应 WinformUi 的 <c>FluentRibbon</c>。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>FluentControlBase</c> 100% 自绘 + 矩形命中；这里不能依赖
    /// <c>System.Windows.Controls.Ribbon</c>——.NET Core 起桌面包内没有 Ribbon 程序集——因此按
    /// 「标签行 + 分组行 + 组内大/小按钮 + 分隔线」的模板结构自建）：
    /// <list type="bullet">
    /// <item><description><c>Tabs / SelectedIndex / SelectedTab / SelectedTabChanged / ItemClicked /
    /// ShowScrollButtons / CommandHeight / StatusText / SelectNext / SelectTab</c> → 全部同名；
    /// <c>Add / AddSmall / AddSeparator / AddGroup</c> 等同名保留。</description></item>
    /// <item><description><c>FluentRibbonItem.Image</c> 与 <c>FluentRibbonTab.Image</c>
    /// （蓝本 <c>System.Drawing.Image</c>）→ 同名属性，类型换成 <see cref="ImageSource"/>。</description></item>
    /// <item><description><c>TabStripHeight=32 / TitleHeight=18 / GroupPadding=8 / LargeTileWidth=54 /
    /// SmallRowHeight=26 / SmallIcon=16 / LargeIcon=30 / ChevronWidth=20 / SmallRows=3</c> → 同名公开常量，
    /// 排版逐条对齐蓝本 <c>PaintTabs / PaintPanel / PaintGroup</c>。</description></item>
    /// <item><description><c>_tip</c>（WinForms ToolTip）→ 命令项的 <see cref="FrameworkElement.ToolTip"/>，
    /// 内容取 <see cref="FluentRibbonItem.Description"/>，外观走库内统一工具提示样式。</description></item>
    /// <item><description><c>_scroll</c> + 左右 Chevron + 滚轮横向滚动 → <see cref="ScrollViewer"/>
    /// （横向条隐藏）+ 同名 Chevron 按钮；滚动步长同款 <c>max(120, 视口/2)</c>。</description></item>
    /// <item><description><c>IsInputKey/OnKeyDown</c> 的 Left / Right / Home / End → 同名按键语义照搬
    /// （蓝本没有 Ctrl+Tab，这里也不加）。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 溢出策略：蓝本窄宽度下不是「溢出到下拉」，而是横向滚动加左右 Chevron（滚轮同理），这里照搬滚动，
    /// 不做溢出下拉；因此本控件没有任何 Popup 浮层（若后续加浮层，底色必须用不透明的
    /// <c>SolidBackgroundFillQuarternaryBrush</c>，不得用半透明的 <c>CardBackgroundFillDefaultBrush</c>）。
    /// </para>
    /// <para>
    /// XAML 可直接嵌套书写：<c>[ContentProperty("Tabs")]</c>，标签页 / 分组 / 命令项各自也有内容属性，
    /// 例：<c>&lt;ui:FluentRibbon&gt;&lt;ui:FluentRibbonTab Text="开始"&gt;&lt;ui:FluentRibbonGroup
    /// Title="剪贴板"&gt;&lt;ui:FluentRibbonItem Text="粘贴"/&gt;&lt;/ui:FluentRibbonGroup&gt;
    /// &lt;/ui:FluentRibbonTab&gt;&lt;/ui:FluentRibbon&gt;</c>。集合或项属性一变，
    /// 经 <see cref="OnItemsChanged"/> 合并到布局优先级重排一次。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Tabs")]
    [DefaultProperty("Tabs")]
    [DefaultEvent("ItemClicked")]
    [Description("Fluent 功能区：标签行加分组命令面板，支持大/小磁贴、开关项、分隔线与横向滚动。")]
    public class FluentRibbon : Control
    {
        /// <summary>标签行高度（DIP），对应蓝本的 <c>TabStripHeight = 32</c>。</summary>
        public const double TabStripHeight = 32;

        /// <summary>分组标题行高（DIP），对应蓝本的 <c>TitleHeight = 18</c>。</summary>
        public const double GroupTitleHeight = 18;

        /// <summary>分组两侧留白（DIP），对应蓝本的 <c>GroupPadding = 8</c>。</summary>
        public const double GroupPadding = 8;

        /// <summary>大磁贴最小宽度（DIP），对应蓝本的 <c>LargeTileWidth = 54</c>。</summary>
        public const double LargeTileWidth = 54;

        /// <summary>小命令行最小高度（DIP），对应蓝本的 <c>SmallRowHeight = 26</c>。</summary>
        public const double SmallRowHeight = 26;

        /// <summary>小命令行图标边长（DIP），对应蓝本的 <c>SmallIcon = 16</c>。</summary>
        public const double SmallIconSize = 16;

        /// <summary>大磁贴图标边长（DIP），对应蓝本的 <c>LargeIcon = 30</c>。</summary>
        public const double LargeIconSize = 30;

        /// <summary>滚动 Chevron 按钮边长（DIP），对应蓝本的 <c>ChevronWidth = 20</c>。</summary>
        public const double ChevronWidth = 20;

        /// <summary>小命令每列最多几行，对应蓝本的 <c>SmallRows = 3</c>。</summary>
        public const int SmallRows = 3;

        /// <summary>可用宽度不受限时采用的默认控件宽度（DIP），对应蓝本构造里的 <c>Size(720, …)</c>。</summary>
        public const double DefaultRibbonWidth = 720;

        private const string ScrollBarPartName = "PART_ContentScroll";

        private readonly FluentRibbonTabCollection _tabs;
        private readonly List<FluentRibbonTab> _tabsShown = new List<FluentRibbonTab>();
        private readonly List<FluentRibbonTabHeader> _tabHeaders = new List<FluentRibbonTabHeader>();
        private readonly List<FluentRibbonItemView> _itemViews = new List<FluentRibbonItemView>();

        private Panel _tabPanel;
        private Panel _groupPanel;
        private ScrollViewer _scrollViewer;
        private FrameworkElement _chevronPanel;
        private ButtonBase _leftChevron;
        private ButtonBase _rightChevron;

        private bool _itemsDirty = true;
        private bool _shownDirty = true;
        private bool _rebuilding;
        private bool _normalizing;

        /// <summary>创建功能区控件。</summary>
        public FluentRibbon()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            _tabs = new FluentRibbonTabCollection(this);
        }

        static FluentRibbon()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentRibbon), new FrameworkPropertyMetadata(typeof(FluentRibbon)));
        }

        /// <summary>功能区提供的标签页集合（含隐藏页）。XAML 直接写子元素即可。</summary>
        [Category("Fluent UI")]
        [Description("功能区提供的标签页集合。")]
        public FluentRibbonTabCollection Tabs
        {
            get { return _tabs; }
        }

        /// <summary>
        /// 当前展示页在「可见标签」序列里的下标；空功能区为 -1。
        /// <para>与蓝本一致：这个下标不是 <see cref="Tabs"/> 里的物理位置——隐藏页被跳过。
        /// 越界自动钳位（负值收到 -1，超大收到最后一页），可双向绑定。</para>
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(-1)]
        [Description("当前展示页在可见标签中的下标。")]
        public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
            "SelectedIndex",
            typeof(int),
            typeof(FluentRibbon),
            new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedIndexChanged, CoerceSelectedIndex));

        /// <summary>当前展示页在可见标签中的下标。</summary>
        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        /// <summary>当前展示的标签页；空功能区为 null。对应蓝本的 <c>SelectedTab</c>。</summary>
        [Browsable(false)]
        public FluentRibbonTab SelectedTab
        {
            get
            {
                EnsureTabsShown();
                int at = SelectedIndex;
                return at >= 0 && at < _tabsShown.Count ? _tabsShown[at] : null;
            }
        }

        /// <summary>展示的命令面板（标签行下方）高度（DIP）。蓝本默认 92、下限 40，同名同规则。</summary>
        [Category("Fluent UI")]
        [DefaultValue(CommandHeightDefault)]
        [Description("命令面板高度。")]
        public static readonly DependencyProperty CommandHeightProperty = DependencyProperty.Register(
            "CommandHeight",
            typeof(double),
            typeof(FluentRibbon),
            new FrameworkPropertyMetadata(CommandHeightDefault, FrameworkPropertyMetadataOptions.AffectsMeasure, OnCommandHeightChanged, CoerceCommandHeight));

        /// <summary><see cref="CommandHeight"/> 的默认值，对应蓝本的 92。</summary>
        public const double CommandHeightDefault = 92;

        /// <summary>命令面板高度（DIP）。</summary>
        public double CommandHeight
        {
            get { return (double)GetValue(CommandHeightProperty); }
            set { SetValue(CommandHeightProperty, value); }
        }

        /// <summary>内容放不下时是否在右缘显示左右滚动 Chevron。对应蓝本的 <c>ShowScrollButtons</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("命令组放不下时是否显示横向滚动按钮。")]
        public static readonly DependencyProperty ShowScrollButtonsProperty = DependencyProperty.Register(
            "ShowScrollButtons",
            typeof(bool),
            typeof(FluentRibbon),
            new PropertyMetadata(true, OnShowScrollButtonsChanged));

        /// <summary>是否显示横向滚动按钮。</summary>
        public bool ShowScrollButtons
        {
            get { return (bool)GetValue(ShowScrollButtonsProperty); }
            set { SetValue(ShowScrollButtonsProperty, value); }
        }

        /// <summary>底部状态条文字；空串则不显示状态条。对应蓝本的 <c>StatusText</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("底部状态条文字。")]
        public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(
            "StatusText",
            typeof(string),
            typeof(FluentRibbon),
            new PropertyMetadata(string.Empty, null, CoerceStatusText));

        /// <summary>状态条文字。</summary>
        public string StatusText
        {
            get { return (string)GetValue(StatusTextProperty); }
            set { SetValue(StatusTextProperty, value); }
        }

        /// <summary>展示的标签页变化后触发。命名对齐蓝本的 <c>SelectedTabChanged</c>（蓝本没有 SelectedIndexChanged）。</summary>
        [Category("Fluent UI")]
        [Description("展示的标签页变化后触发。")]
        public event EventHandler SelectedTabChanged;

        /// <summary>任一命令项被激活时触发，负载为被点的项。对应蓝本的 <c>ItemClicked</c>。</summary>
        [Category("Fluent UI")]
        [Description("命令项被点击时触发。")]
        public event EventHandler<FluentRibbonItemEventArgs> ItemClicked;

        /// <summary>按步长切换标签，到两端回绕（与蓝本的 <c>SelectNext</c> 同款取模规则）。</summary>
        /// <param name="step">步长，可为负。</param>
        public void SelectNext(int step)
        {
            EnsureTabsShown();
            int count = _tabsShown.Count;
            if (count == 0)
            {
                return;
            }

            int current = SelectedIndex;
            int at = current < 0 ? 0 : ((current + step) % count + count) % count;
            SelectedIndex = at;
        }

        /// <summary>选中一个属于本功能区且未隐藏的标签页；隐藏页或外来页不生效（蓝本同款）。</summary>
        /// <param name="tab">要选中的标签页。</param>
        public void SelectTab(FluentRibbonTab tab)
        {
            EnsureTabsShown();
            int index = _tabsShown.IndexOf(tab);
            if (index >= 0)
            {
                SelectedIndex = index;
            }
        }

        /// <summary>
        /// 模型层任何结构性 / 视觉性变更都会汇到这里（蓝本的 <c>OnItemsChanged</c> 是 internal 同名）。
        /// 合并到 <see cref="DispatcherPriority.Loaded"/> 只重排一次。
        /// </summary>
        internal void OnItemsChanged()
        {
            _shownDirty = true;
            if (_itemsDirty)
            {
                return;
            }

            _itemsDirty = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(RebuildNow));
        }

        /// <summary>模板就位：抓 PART，接事件，补一次全量重排。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_leftChevron != null)
            {
                _leftChevron.Click -= OnLeftChevronClick;
            }

            if (_rightChevron != null)
            {
                _rightChevron.Click -= OnRightChevronClick;
            }

            if (_scrollViewer != null)
            {
                _scrollViewer.ScrollChanged -= OnScrollChanged;
                _scrollViewer.SizeChanged -= OnScrollSizeChanged;
            }

            _tabPanel = GetTemplateChild("PART_TabPanel") as Panel;
            _groupPanel = GetTemplateChild("PART_GroupPanel") as Panel;
            _scrollViewer = GetTemplateChild(ScrollBarPartName) as ScrollViewer;
            _chevronPanel = GetTemplateChild("PART_ChevronPanel") as FrameworkElement;
            _leftChevron = GetTemplateChild("PART_LeftChevron") as ButtonBase;
            _rightChevron = GetTemplateChild("PART_RightChevron") as ButtonBase;

            if (_leftChevron != null)
            {
                _leftChevron.Click += OnLeftChevronClick;
                // 字形走内嵌 Fluent 图标字体（蓝本的 SymbolRegular.ChevronLeft24 同款码位）
                _leftChevron.Content = FluentTypography.Glyph((int)SymbolRegular.ChevronLeft24);
            }

            if (_rightChevron != null)
            {
                _rightChevron.Click += OnRightChevronClick;
                _rightChevron.Content = FluentTypography.Glyph((int)SymbolRegular.ChevronRight24);
            }

            if (_scrollViewer != null)
            {
                _scrollViewer.ScrollChanged += OnScrollChanged;
                _scrollViewer.SizeChanged += OnScrollSizeChanged;
            }

            RebuildNow();
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentRibbon</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentRibbonAutomationPeer(this);
        }

        /// <summary>自然尺寸：宽度在可用宽度无限时收敛到 <see cref="DefaultRibbonWidth"/>（蓝本的固定 720 宽），避免命令内容把宿主撑爆。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size desired = base.MeasureOverride(availableSize);
            double width = desired.Width;
            if (double.IsNaN(availableSize.Width) || double.IsPositiveInfinity(availableSize.Width))
            {
                width = Math.Min(width, DefaultRibbonWidth);
            }
            else if (availableSize.Width < width)
            {
                width = availableSize.Width;
            }

            return new Size(width, desired.Height);
        }

        /// <summary>按下即夺取焦点，与蓝本 <c>OnMouseDown</c> 里的 <c>Focus()</c> 对应。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();
        }

        /// <summary>滚轮横向滚动命令面板（蓝本 <c>OnMouseWheel</c> 同款方向与开关条件）。</summary>
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!ShowScrollButtons || _scrollViewer == null || _scrollViewer.ScrollableWidth <= 0)
            {
                return;
            }

            double direction = e.Delta < 0 ? 1 : -1;
            ScrollBy(direction);
            e.Handled = true;
        }

        /// <summary>键盘：左 / 右键换标签，Home / End 到首尾（蓝本 <c>OnKeyDown</c> 的键表，逐条对应）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.Key)
            {
                case Key.Left:
                    SelectNext(-1);
                    e.Handled = true;
                    break;

                case Key.Right:
                    SelectNext(1);
                    e.Handled = true;
                    break;

                case Key.Home:
                    SelectedIndex = 0;
                    e.Handled = true;
                    break;

                case Key.End:
                    SelectedIndex = int.MaxValue;
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>引发 <see cref="SelectedTabChanged"/>（蓝本的 <c>RaiseSelected</c>）。</summary>
        protected virtual void OnSelectedTabChanged()
        {
            EventHandler handler = SelectedTabChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 命令项激活的统一入口（蓝本的 <c>Activate</c>）：禁用项与分隔项吞掉；Toggle 项先翻 <c>Checked</c>；
        /// 随后依次触发项自身的 <c>Click</c> 与功能区的 <see cref="ItemClicked"/>。
        /// </summary>
        /// <param name="item">被激活的命令项。</param>
        internal void ActivateItem(FluentRibbonItem item)
        {
            if (!IsEnabled || item == null || !item.Enabled || item.Kind == FluentRibbonItemKind.Separator)
            {
                return;
            }

            if (item.Kind == FluentRibbonItemKind.Toggle)
            {
                item.Checked = !item.Checked;
                SyncToggleVisual(item);
            }

            item.OnClick(EventArgs.Empty);
            EventHandler<FluentRibbonItemEventArgs> handler = ItemClicked;
            if (handler != null)
            {
                handler(this, new FluentRibbonItemEventArgs(item));
            }
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRibbon ribbon = (FluentRibbon)d;
            ribbon.FlagSelected();
            if (ribbon._rebuilding)
            {
                // 重排流程内部改值：本轮重排末尾统一反映，不另起一轮
                return;
            }

            ribbon.RebuildNow();
            if (ribbon._scrollViewer != null && !ribbon._normalizing)
            {
                ribbon._scrollViewer.ScrollToHorizontalOffset(0);
            }

            if (!ribbon._normalizing)
            {
                ribbon.OnSelectedTabChanged();
            }
        }

        private static object CoerceSelectedIndex(DependencyObject d, object baseValue)
        {
            FluentRibbon ribbon = (FluentRibbon)d;
            int value = (int)baseValue;
            if (value < -1)
            {
                return -1;
            }

            ribbon.EnsureTabsShown();
            if (ribbon._tabsShown.Count == 0)
            {
                return -1;
            }

            return value >= ribbon._tabsShown.Count ? ribbon._tabsShown.Count - 1 : value;
        }

        private static void OnCommandHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 分组的行列高度是在重排时按命令面板高度烘焙的，改值即重排一次
            ((FluentRibbon)d).OnItemsChanged();
        }

        private static object CoerceCommandHeight(DependencyObject d, object baseValue)
        {
            // Math.Max 放 NaN 和正无穷过关，两者都会把 Infinity/NaN 带进子项测量
            double value = (double)baseValue;
            return FluentPainting.FiniteAtLeast(value, 40);
        }

        private static void OnShowScrollButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentRibbon)d).UpdateChevrons();
        }

        private static object CoerceStatusText(DependencyObject d, object baseValue)
        {
            object value = baseValue;
            return value == null ? string.Empty : value;
        }

        private void OnLeftChevronClick(object sender, RoutedEventArgs e)
        {
            ScrollBy(-1);
        }

        private void OnRightChevronClick(object sender, RoutedEventArgs e)
        {
            ScrollBy(1);
        }

        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            UpdateChevrons();
        }

        private void OnScrollSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateChevrons();
        }

        /// <summary>滚动一步（方向 ±1），步长 max(120, 视口/2)，与蓝本 <c>Scroll</c> 一致。</summary>
        private void ScrollBy(double direction)
        {
            if (_scrollViewer == null)
            {
                return;
            }

            double step = Math.Max(120, _scrollViewer.ViewportWidth / 2);
            double last = Math.Max(0, _scrollViewer.ScrollableWidth);
            double next = Math.Max(0, Math.Min(last, _scrollViewer.HorizontalOffset + direction * step));
            if (Math.Abs(next - _scrollViewer.HorizontalOffset) > 0.25)
            {
                _scrollViewer.ScrollToHorizontalOffset(next);
            }
        }

        /// <summary>可见标签缓存失效时重建一次（蓝本的 <c>_tabsShown</c> 缓存）。</summary>
        private void EnsureTabsShown()
        {
            if (!_shownDirty)
            {
                return;
            }

            _tabsShown.Clear();
            for (int i = 0; i < _tabs.Count; i++)
            {
                FluentRibbonTab tab = _tabs[i];
                if (tab.Visible)
                {
                    _tabsShown.Add(tab);
                }
            }

            _shownDirty = false;
        }

        /// <summary>按当前下标给所有页签重新盖 <c>IsSelected</c> 旗（蓝本的 <c>FlagSelected</c>）。</summary>
        private void FlagSelected()
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                _tabs[i].IsSelected = false;
            }

            int at = SelectedIndex;
            if (at >= 0 && at < _tabsShown.Count)
            {
                _tabsShown[at].IsSelected = true;
            }
        }

        /// <summary>
        /// 全量重排：刷新可见缓存、把选择收敛到有效页、重建标签头与命令面板。
        /// 模板未就位时保留脏标记，等 <see cref="OnApplyTemplate"/> 再补跑。
        /// </summary>
        private void RebuildNow()
        {
            if (_tabPanel == null || _groupPanel == null)
            {
                _itemsDirty = true;
                return;
            }

            if (_rebuilding)
            {
                return;
            }

            _itemsDirty = false;
            _rebuilding = true;
            try
            {
                FluentRibbonItemView focused = Keyboard.FocusedElement as FluentRibbonItemView;
                FluentRibbonItem restore = focused != null ? focused.LinkedItem : null;

                FluentRibbonTab keep = CurrentTabUnsafe();
                EnsureTabsShown();
                CoerceValue(SelectedIndexProperty);

                int index = keep == null ? -1 : _tabsShown.IndexOf(keep);
                int current = SelectedIndex;
                if (index < 0)
                {
                    index = current >= 0 && current < _tabsShown.Count ? current : 0;
                }

                if (_tabsShown.Count == 0)
                {
                    index = -1;
                }

                if (index != current)
                {
                    _normalizing = true;
                    try
                    {
                        SetCurrentValue(SelectedIndexProperty, index);
                    }
                    finally
                    {
                        _normalizing = false;
                    }
                }

                FlagSelected();
                BuildTabs();
                BuildGroups();
                RestoreItemFocus(restore);
            }
            finally
            {
                _rebuilding = false;
            }

            UpdateChevrons();
        }

        /// <summary>不刷新缓存地取当前选中页（重排过程中要先拿旧页签再刷新）。</summary>
        private FluentRibbonTab CurrentTabUnsafe()
        {
            int at = SelectedIndex;
            return at >= 0 && at < _tabsShown.Count ? _tabsShown[at] : null;
        }

        /// <summary>重建标签头行：可见页每页一枚 <see cref="FluentRibbonTabHeader"/>。</summary>
        private void BuildTabs()
        {
            _tabPanel.Children.Clear();
            _tabHeaders.Clear();

            int selected = SelectedIndex;
            for (int i = 0; i < _tabsShown.Count; i++)
            {
                FluentRibbonTab tab = _tabsShown[i];
                FluentRibbonTabHeader header = new FluentRibbonTabHeader();
                header.LinkedTab = tab;
                header.Content = tab.Text;
                header.Image = tab.Image;
                header.IsActive = i == selected;

                FluentRibbonTab captured = tab;
                header.Click += delegate { OnTabHeaderClick(captured); };

                _tabPanel.Children.Add(header);
                _tabHeaders.Add(header);
            }
        }

        private void OnTabHeaderClick(FluentRibbonTab tab)
        {
            Focus();
            EnsureTabsShown();
            int index = _tabsShown.IndexOf(tab);
            if (index >= 0 && index != SelectedIndex)
            {
                SelectedIndex = index;
            }
        }

        /// <summary>重建命令面板：可见分组逐个排开，组间发丝线，组内大磁贴 / 小命令列 / 分隔线。</summary>
        private void BuildGroups()
        {
            _groupPanel.Children.Clear();
            _itemViews.Clear();

            int at = SelectedIndex;
            if (at < 0 || at >= _tabsShown.Count)
            {
                return;
            }

            FluentRibbonTab tab = _tabsShown[at];
            double area = Math.Max(24, CommandHeight - GroupTitleHeight);
            bool first = true;

            for (int i = 0; i < tab.Groups.Count; i++)
            {
                FluentRibbonGroup group = tab.Groups[i];
                if (!group.Visible)
                {
                    continue;
                }

                _groupPanel.Children.Add(BuildGroup(group, first, area));
                first = false;
            }
        }

        /// <summary>搭一个分组：[发丝线] + 标题 + 命令区（蓝本 PaintGroup 的三件套）。</summary>
        private FrameworkElement BuildGroup(FluentRibbonGroup group, bool first, double area)
        {
            Border wrap = new Border();
            wrap.Margin = new Thickness(GroupPadding, 0, GroupPadding, 0);
            wrap.VerticalAlignment = VerticalAlignment.Top;

            Grid layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition());
            layout.ColumnDefinitions.Add(new ColumnDefinition());
            wrap.Child = layout;

            if (!first)
            {
                // 组间发丝线：上下各收 6 / 一个标题行，蓝本同款留白
                Border hair = new Border();
                hair.Width = 1;
                hair.HorizontalAlignment = HorizontalAlignment.Left;
                hair.VerticalAlignment = VerticalAlignment.Stretch;
                hair.Margin = new Thickness(0, 6, 0, GroupTitleHeight);
                hair.SetResourceReference(Border.BackgroundProperty, "ControlStrokeTertiaryBrush");
                Grid.SetColumn(hair, 0);
                layout.Children.Add(hair);
            }

            DockPanel body = new DockPanel();
            Grid.SetColumn(body, first ? 0 : 1);
            layout.Children.Add(body);

            TextBlock title = new TextBlock();
            title.Text = group.Title;
            title.Height = GroupTitleHeight;
            title.TextAlignment = TextAlignment.Center;
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            title.VerticalAlignment = VerticalAlignment.Center;
            title.SetResourceReference(TextBlock.FontSizeProperty, "CaptionFontSize");
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextFillSecondaryBrush");
            DockPanel.SetDock(title, Dock.Bottom);
            body.Children.Add(title);

            StackPanel commands = new StackPanel();
            commands.Orientation = Orientation.Horizontal;
            commands.Height = Math.Max(24, area - 4);
            Grid.SetIsSharedSizeScope(commands, true);
            body.Children.Add(commands);

            List<FluentRibbonItem> smallRun = new List<FluentRibbonItem>();
            for (int i = 0; i < group.Items.Count; i++)
            {
                FluentRibbonItem item = group.Items[i];
                if (item.Kind == FluentRibbonItemKind.Separator)
                {
                    FlushSmallColumn(commands, smallRun);
                    smallRun.Clear();
                    commands.Children.Add(BuildSeparator());
                    continue;
                }

                if (item.Large)
                {
                    FlushSmallColumn(commands, smallRun);
                    smallRun.Clear();
                    commands.Children.Add(CreateItemView(item, true));
                    continue;
                }

                smallRun.Add(item);
                if (smallRun.Count == SmallRows)
                {
                    FlushSmallColumn(commands, smallRun);
                    smallRun.Clear();
                }
            }

            FlushSmallColumn(commands, smallRun);
            return wrap;
        }

        /// <summary>把攒下的一列小命令装进一列三行的格子里（蓝本 column-major 的叠放列）。</summary>
        private void FlushSmallColumn(Panel commands, List<FluentRibbonItem> smallRun)
        {
            if (smallRun.Count == 0)
            {
                return;
            }

            Grid column = new Grid();
            ColumnDefinition shared = new ColumnDefinition();
            shared.Width = GridLength.Auto;
            shared.SharedSizeGroup = "UiRibbonSmallColumn";
            column.ColumnDefinitions.Add(shared);

            for (int r = 0; r < SmallRows; r++)
            {
                RowDefinition row = new RowDefinition();
                row.Height = new GridLength(1, GridUnitType.Star);
                column.RowDefinitions.Add(row);
            }

            for (int r = 0; r < smallRun.Count; r++)
            {
                FluentRibbonItemView view = CreateItemView(smallRun[r], false);
                view.MinHeight = SmallRowHeight;
                Grid.SetRow(view, r);
                column.Children.Add(view);
            }

            commands.Children.Add(column);
        }

        /// <summary>分隔项：8 DIP 宽、两侧各收 8 的竖发丝线，不带任何文字（蓝本同款）。</summary>
        private FrameworkElement BuildSeparator()
        {
            Border cell = new Border();
            cell.Width = 8;

            Border line = new Border();
            line.Width = 1;
            line.HorizontalAlignment = HorizontalAlignment.Center;
            line.VerticalAlignment = VerticalAlignment.Stretch;
            line.Margin = new Thickness(0, 8, 0, 8);
            line.SetResourceReference(Border.BackgroundProperty, "ControlStrokeTertiaryBrush");
            cell.Child = line;
            return cell;
        }

        /// <summary>为一条命令项生成可视化容器并接好点击 / 提示 / 状态。</summary>
        private FluentRibbonItemView CreateItemView(FluentRibbonItem item, bool large)
        {
            FluentRibbonItemView view = new FluentRibbonItemView();
            view.LinkedItem = item;
            view.Text = item.Text;
            view.Image = item.Image;
            view.Kind = item.Kind;
            view.IsLarge = large;
            view.IsChecked = item.Kind == FluentRibbonItemKind.Toggle && item.Checked;
            view.IsEnabled = item.Enabled;

            if (!string.IsNullOrEmpty(item.Description))
            {
                view.ToolTip = item.Description;
            }

            FluentRibbonItem captured = item;
            view.Click += delegate { ActivateItem(captured); };
            _itemViews.Add(view);
            return view;
        }

        /// <summary>Toggle 项被点后立即把合闸态写回现存视图，不等下一轮重排。</summary>
        private void SyncToggleVisual(FluentRibbonItem item)
        {
            for (int i = 0; i < _itemViews.Count; i++)
            {
                FluentRibbonItemView view = _itemViews[i];
                if (ReferenceEquals(view.LinkedItem, item))
                {
                    view.IsChecked = item.Checked;
                }
            }
        }

        /// <summary>重排会重建容器，若焦点原本落在某命令项上，重建后送回同一项的新视图。</summary>
        private void RestoreItemFocus(FluentRibbonItem item)
        {
            if (item == null)
            {
                return;
            }

            for (int i = 0; i < _itemViews.Count; i++)
            {
                if (ReferenceEquals(_itemViews[i].LinkedItem, item))
                {
                    _itemViews[i].Focus();
                    return;
                }
            }
        }

        /// <summary>按内容宽度与视口之比刷新 Chevron 组的显隐与各枚可用性（蓝本 PaintScrollButtons 同款判定）。</summary>
        private void UpdateChevrons()
        {
            if (_chevronPanel == null || _scrollViewer == null)
            {
                return;
            }

            bool overflow = ShowScrollButtons && _scrollViewer.ScrollableWidth > 0.5;
            _chevronPanel.Visibility = overflow ? Visibility.Visible : Visibility.Collapsed;
            if (!overflow)
            {
                return;
            }

            if (_leftChevron != null)
            {
                _leftChevron.IsEnabled = _scrollViewer.HorizontalOffset > 0.5;
            }

            if (_rightChevron != null)
            {
                _rightChevron.IsEnabled = _scrollViewer.HorizontalOffset < _scrollViewer.ScrollableWidth - 0.5;
            }
        }
    }

    /// <summary>
    /// 功能区标签头的可视化容器：蓝本是自绘矩形热区，这里是一枚真正的按钮（<see cref="Button"/>），
    /// 由 <see cref="FluentRibbon"/> 在重排时按可见标签逐枚生成。
    /// <para><see cref="IsActive"/> 承载蓝本选中态（强调色文字 + 淡底 + 底部 3 DIP 指示条），
    /// <see cref="Image"/> 对应蓝本 <c>FluentRibbonTab.Image</c>（类型已映射为 <see cref="ImageSource"/>）。
    /// 外观模板在 <c>Themes/Controls/FluentRibbon.xaml</c>。</para>
    /// </summary>
    [ToolboxItem(false)]
    [Description("功能区标签头容器，通常由 FluentRibbon 自动生成。")]
    public class FluentRibbonTabHeader : Button
    {
        static FluentRibbonTabHeader()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentRibbonTabHeader), new FrameworkPropertyMetadata(typeof(FluentRibbonTabHeader)));
        }

        /// <summary>创建标签头。</summary>
        public FluentRibbonTabHeader()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>本头对应的标签页数据（内部链路，点击时交还给宿主）。</summary>
        internal FluentRibbonTab LinkedTab;

        /// <summary>是否为当前展示页（蓝本的选中态）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("是否为当前展示页。")]
        public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
            "IsActive",
            typeof(bool),
            typeof(FluentRibbonTabHeader),
            new PropertyMetadata(false));

        /// <summary>是否为当前展示页。</summary>
        public bool IsActive
        {
            get { return (bool)GetValue(IsActiveProperty); }
            set { SetValue(IsActiveProperty, value); }
        }

        /// <summary>标签头左侧图标；对应蓝本 <c>FluentRibbonTab.Image</c>，类型映射为 <see cref="ImageSource"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("标签头图标。")]
        public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
            "Image",
            typeof(ImageSource),
            typeof(FluentRibbonTabHeader),
            new PropertyMetadata(null));

        /// <summary>标签头图标。</summary>
        public ImageSource Image
        {
            get { return GetValue(ImageProperty) as ImageSource; }
            set { SetValue(ImageProperty, value); }
        }
    }

    /// <summary>
    /// 命令项的可视化容器：蓝本里大磁贴与小命令行都是自绘热区，这里统一为一枚 <see cref="ToggleButton"/>，
    /// 由 <see cref="IsLarge"/> 决定走「图标在上文字在下」还是「图标在左文字在右」两种模板布局，
    /// 开关态（<see cref="FluentRibbonItemKind.Toggle"/>）直接复用 <see cref="ToggleButton.IsChecked"/> 状态机。
    /// <para>悬停 / 按下 / 合闸 / 禁用的取色逐条对应蓝本的 <c>PaintSurface</c>；
    /// 点击的合闸翻转与事件由宿主 <see cref="FluentRibbon"/> 的 <c>ActivateItem</c> 统一收口，
    /// 因此 <see cref="OnToggle"/> 被空置，防止 WPF 默认的自翻态与数据层的 <c>Checked</c> 打架。</para>
    /// </summary>
    [ToolboxItem(false)]
    [Description("功能区命令项容器，通常由 FluentRibbon 自动生成。")]
    public class FluentRibbonItemView : ToggleButton
    {
        static FluentRibbonItemView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentRibbonItemView), new FrameworkPropertyMetadata(typeof(FluentRibbonItemView)));
        }

        /// <summary>创建命令项容器。</summary>
        public FluentRibbonItemView()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>本视图承载的命令项数据（内部链路，点击与焦点恢复都按它匹配）。</summary>
        internal FluentRibbonItem LinkedItem;

        /// <summary>命令标题，对应蓝本画在磁贴下 / 行首的 <c>Text</c>。</summary>
        [Category("Fluent UI")]
        [Description("命令标题。")]
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(FluentRibbonItemView),
            new PropertyMetadata(string.Empty));

        /// <summary>命令标题。</summary>
        public string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        /// <summary>命令图标，对应蓝本 <c>FluentRibbonItem.Image</c>（类型映射为 <see cref="ImageSource"/>）；为空时画占位框。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("命令图标。")]
        public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
            "Image",
            typeof(ImageSource),
            typeof(FluentRibbonItemView),
            new PropertyMetadata(null));

        /// <summary>命令图标。</summary>
        public ImageSource Image
        {
            get { return GetValue(ImageProperty) as ImageSource; }
            set { SetValue(ImageProperty, value); }
        }

        /// <summary>命令种类，决定合闸底色与描边是否生效（蓝本的 <c>Kind</c>）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentRibbonItemKind.Button)]
        [Description("命令种类。")]
        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            "Kind",
            typeof(FluentRibbonItemKind),
            typeof(FluentRibbonItemView),
            new PropertyMetadata(FluentRibbonItemKind.Button));

        /// <summary>命令种类。</summary>
        public FluentRibbonItemKind Kind
        {
            get { return (FluentRibbonItemKind)GetValue(KindProperty); }
            set { SetValue(KindProperty, value); }
        }

        /// <summary>是否为「图标在上」的大磁贴布局（蓝本的 <c>Large</c>）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("true 为大磁贴布局，false 为小命令行布局。")]
        public static readonly DependencyProperty IsLargeProperty = DependencyProperty.Register(
            "IsLarge",
            typeof(bool),
            typeof(FluentRibbonItemView),
            new PropertyMetadata(true));

        /// <summary>是否为大磁贴布局。</summary>
        public bool IsLarge
        {
            get { return (bool)GetValue(IsLargeProperty); }
            set { SetValue(IsLargeProperty, value); }
        }

        /// <summary>空置默认自翻：合闸态一律由 <see cref="FluentRibbon.ActivateItem"/> 写回数据层再同步过来。</summary>
        protected override void OnToggle()
        {
        }
    }
}
