using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentButtonGroup"/> 的点击语义，对应 WinformUi 的 <c>FluentButtonGroupSelectionMode</c>。
    /// </summary>
    public enum FluentButtonGroupSelectionMode
    {
        /// <summary>互斥单选：点击任一段即成为唯一选中段，再点已选段仍保持选中。</summary>
        Single,

        /// <summary>多选：任意段可同时选中，点击切换该段。</summary>
        Multiple
    }

    /// <summary>
    /// <see cref="FluentButtonGroup.ItemClicked"/> 的事件参数：带上被点段的下标与原始数据项。
    /// <para>蓝本的 <c>ItemClicked(sender, EventArgs.Empty)</c> 不带负载，WPF 里改成
    /// <see cref="RoutedEventArgs"/> 派生，既保留「谁被点」的信息，也能作为路由事件冒泡。</para>
    /// </summary>
    public sealed class FluentButtonGroupItemEventArgs : RoutedEventArgs
    {
        private readonly int _index;
        private readonly object _item;

        /// <summary>由 <see cref="FluentButtonGroup"/> 在触发 <c>ItemClicked</c> 时构造。</summary>
        /// <param name="routedEvent">要触发的路由事件。</param>
        /// <param name="source">事件源（按钮组本身）。</param>
        /// <param name="index">被点段的下标。</param>
        /// <param name="item">被点段对应的数据项。</param>
        internal FluentButtonGroupItemEventArgs(RoutedEvent routedEvent, object source, int index, object item)
            : base(routedEvent, source)
        {
            _index = index;
            _item = item;
        }

        /// <summary>被点击段在 <see cref="ItemsControl.Items"/> 里的下标。</summary>
        public int Index
        {
            get { return _index; }
        }

        /// <summary>被点击段对应的数据项。</summary>
        public object Item
        {
            get { return _item; }
        }
    }

    /// <summary>
    /// 分段按钮组：若干互斥（或可叠加）的命令画成一枚 Fluent 壳子里的分段条，
    /// 对应 WinformUi 的 <c>FluentButtonGroup</c>。
    /// <para>
    /// 与蓝本的映射（蓝本整条自绘 + 手工命中测试，这里改成真正的 <see cref="ItemsControl"/>）：
    /// <list type="bullet">
    /// <item><description><c>Items</c>（<see cref="IList"/>，可整体替换）→ <see cref="ItemsControl.Items"/> + <see cref="ItemsControl.ItemsSource"/>，XAML 里也可直接写子元素。</description></item>
    /// <item><description><c>DataSource</c> → <see cref="ItemsControl.ItemsSource"/>。</description></item>
    /// <item><description><c>DisplayMember</c> → <see cref="ItemsControl.DisplayMemberPath"/>（还可直接用 <see cref="ItemsControl.ItemTemplate"/>，蓝本没有这个能力）。</description></item>
    /// <item><description><c>ValueMember</c> / <c>SelectedValue</c> → <see cref="ValueMemberPath"/> / <see cref="SelectedValue"/>。</description></item>
    /// <item><description><c>DataMember</c> → <see cref="DataMember"/>：数据源是 DataSet 时指定表名，取字统一走 <c>FluentListBinding</c>。</description></item>
    /// <item><description><c>GetPreferredSize</c> 里的分段宽度分配（内容驱动 + 余量按比例摊分）→ <see cref="FluentButtonGroupPanel"/>。</description></item>
    /// <item><description>悬停 / 按下 / 焦点高亮 → 交给 <see cref="FluentButtonGroupItem"/>（一枚 <see cref="ToggleButton"/>）的原生状态机，不再手画。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 取色：未选中段固定按 <see cref="ControlAppearance.Transparent"/> 走（常态透明、悬停 SubtleFillSecondary、
    /// 按下 SubtleFillTertiary，与蓝本逐条对应），选中段继承 <see cref="Appearance"/>。
    /// 与蓝本的唯一差别：<c>Appearance.Secondary</c> 的选中段按库内 <see cref="AppearanceBehavior"/> 的既有规则
    /// 等同 Primary（强调色），而蓝本此处画中性灰胶囊。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectedIndex")]
    [DefaultEvent("SelectedIndexChanged")]
    [Description("Fluent 分段按钮组，支持单选 / 多选、数据绑定与强调色外观。")]
    public class FluentButtonGroup : ItemsControl
    {
        /// <summary>壳子内边距（DIP），与 WinformUi 的 <c>ShellPadding = 3</c> 对齐。</summary>
        public const double ShellPadding = 3;

        /// <summary>相邻分段之间的缝隙（DIP），与 WinformUi 的 <c>SegmentGap = 1</c> 对齐。</summary>
        public const double SegmentGap = 1;

        /// <summary>单段最小宽度（DIP），与 WinformUi 的 <c>MinimumSegmentWidth = 56</c> 对齐。</summary>
        public const double MinimumSegmentWidth = 56;

        /// <summary>段内文字左右内边距（DIP），与 WinformUi 的 <c>SegmentHorizontalMargin = 14</c> 对齐。</summary>
        public const double SegmentHorizontalMargin = 14;

        private readonly List<int> _active = new List<int>();
        private bool _applyingActive;

        static FluentButtonGroup()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentButtonGroup), new FrameworkPropertyMetadata(typeof(FluentButtonGroup)));
        }

        /// <summary>创建分段按钮组。</summary>
        public FluentButtonGroup()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            // 段的点击经 ButtonBase.Click 冒泡收口：手工放进 Items 的容器同样覆盖得到
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnSegmentClick));
        }

        /// <summary>点击语义：互斥单选还是可叠加多选；切换时清空已有选中（与蓝本一致）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentButtonGroupSelectionMode.Single)]
        [Description("点击语义：Single 互斥单选，Multiple 可叠加多选。")]
        public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(
            "SelectionMode",
            typeof(FluentButtonGroupSelectionMode),
            typeof(FluentButtonGroup),
            new PropertyMetadata(FluentButtonGroupSelectionMode.Single, OnSelectionModeChanged));

        /// <summary>点击语义。</summary>
        public FluentButtonGroupSelectionMode SelectionMode
        {
            get { return (FluentButtonGroupSelectionMode)GetValue(SelectionModeProperty); }
            set { SetValue(SelectionModeProperty, value); }
        }

        /// <summary>选中段（Multiple 模式下为「焦点段」）的配色外观，下发给每个段。</summary>
        [Category("Fluent UI")]
        [DefaultValue(ControlAppearance.Primary)]
        [Description("段的配色外观；Primary 用强调色实心，其余走中性填充。")]
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
            "Appearance",
            typeof(ControlAppearance),
            typeof(FluentButtonGroup),
            new PropertyMetadata(ControlAppearance.Primary, OnAppearanceChanged));

        /// <summary>段的配色外观。</summary>
        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        /// <summary>壳子圆角（DIP），同时下发给首尾两段，默认取度量令牌 ControlCornerRadius。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentButtonGroup),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure, OnCornerRadiusChanged));

        /// <summary>外壳圆角半径。</summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>缝隙上限（DIP）：只为挡住 <see cref="double.MaxValue"/> 这类一加就溢出的灌入值。</summary>
        public const double MaxGap = 4096;

        /// <summary>相邻段之间的缝隙（DIP），默认 <see cref="SegmentGap"/>，负值按 0 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(SegmentGap)]
        [Description("相邻分段之间的间距。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentButtonGroup),
            new FrameworkPropertyMetadata(SegmentGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceGap));

        /// <summary>相邻段之间的间距。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>缝隙的强制回调：负值与 NaN 收 0，无穷与超界值压到 <see cref="MaxGap"/>。</summary>
        internal static object CoerceGap(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!(value > 0))
            {
                return 0.0;
            }

            // NaN 与任何比较都是 false，故用「不大于 0 就归零」一并挡掉；Math.Min 顺带把正无穷压到上限
            return Math.Min(value, MaxGap);
        }

        /// <summary>选中段下标，-1 表示无选中；越界自动收敛（与蓝本的钳位规则一致）。可双向绑定。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-1)]
        [Description("选中段下标，-1 表示无选中。")]
        public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
            "SelectedIndex",
            typeof(int),
            typeof(FluentButtonGroup),
            new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedIndexChanged, CoerceSelectedIndex));

        /// <summary>选中段下标。</summary>
        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        /// <summary>选中段对应的数据项；赋值等价于把 <see cref="SelectedIndex"/> 设为它的下标。可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("选中段对应的数据项。")]
        public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
            "SelectedItem",
            typeof(object),
            typeof(FluentButtonGroup),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemChanged));

        /// <summary>选中段对应的数据项。</summary>
        public object SelectedItem
        {
            get { return GetValue(SelectedItemProperty); }
            set { SetValue(SelectedItemProperty, value); }
        }

        /// <summary>选中段在 <see cref="ValueMemberPath"/> 上的取值；未设路径时即数据项本身。可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("选中段的取值（按 ValueMemberPath 提取）。")]
        public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
            "SelectedValue",
            typeof(object),
            typeof(FluentButtonGroup),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

        /// <summary>选中段的取值。</summary>
        public object SelectedValue
        {
            get { return GetValue(SelectedValueProperty); }
            set { SetValue(SelectedValueProperty, value); }
        }

        /// <summary>取 <see cref="SelectedValue"/> 用的属性路径，对应蓝本的 <c>ValueMember</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("选中段取值的属性路径，等价于 WinformUi 的 ValueMember。")]
        public static readonly DependencyProperty ValueMemberPathProperty = DependencyProperty.Register(
            "ValueMemberPath",
            typeof(string),
            typeof(FluentButtonGroup),
            new PropertyMetadata(string.Empty, OnValueMemberPathChanged));

        /// <summary>选中段取值的属性路径。</summary>
        public string ValueMemberPath
        {
            get { return (string)GetValue(ValueMemberPathProperty); }
            set { SetValue(ValueMemberPathProperty, value); }
        }

        private object _rawDataSource;
        private string _dataMember = string.Empty;

        /// <summary>
        /// 蓝本的 <c>DataSource</c>：普通集合直接转交 WPF 的 <see cref="ItemsControl.ItemsSource"/>，
        /// DataTable / DataSet（配合 <see cref="DataMember"/>）按蓝本语义展平。主用法仍是 <c>ItemsSource</c>，此处是兼容别名。
        /// </summary>
        [Category("Data")]
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.Repaint)]
        public object DataSource
        {
            get { return _rawDataSource; }
            set
            {
                if (!Equals(_rawDataSource, value))
                {
                    _rawDataSource = value;
                    ItemsSource = FluentListBinding.Resolve(_rawDataSource, _dataMember);
                }
            }
        }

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
                    ItemsSource = FluentListBinding.Resolve(_rawDataSource, _dataMember);
                }
            }
        }

        /// <summary>
        /// 段文字的成员名，对应蓝本的 <c>DisplayMember</c>；底层即 WPF 原生的
        /// <see cref="ItemsControl.DisplayMemberPath"/>（优先级低于 <see cref="TextSelector"/>）。
        /// </summary>
        [Category("Data")]
        [DefaultValue("")]
        public string DisplayMember
        {
            get { return DisplayMemberPath ?? string.Empty; }
            set { DisplayMemberPath = value ?? string.Empty; }
        }

        /// <summary>
        /// 选中段取值的成员名，对应蓝本的 <c>ValueMember</c>；底层即本库的 <see cref="ValueMemberPath"/>
        /// （WPF 原生的 <c>SelectedValuePath</c> 在这里不适用，本控件自己维护 <see cref="SelectedValue"/>）。
        /// </summary>
        [Category("Data")]
        [DefaultValue("")]
        public string ValueMember
        {
            get { return ValueMemberPath; }
            set { ValueMemberPath = value ?? string.Empty; }
        }

        /// <summary>
        /// 代码侧的文字选择器，对应蓝本的 <c>TextSelector</c>；置非空即覆盖
        /// <see cref="ItemsControl.DisplayMemberPath"/> 与 <see cref="ItemsControl.ItemTemplate"/> 的取字方式。
        /// </summary>
        [Category("Fluent UI")]
        [Description("段文字的委托选择器；留空则按 DisplayMemberPath / ItemTemplate 取字。")]
        public static readonly DependencyProperty TextSelectorProperty = DependencyProperty.Register(
            "TextSelector",
            typeof(Func<object, string>),
            typeof(FluentButtonGroup),
            new PropertyMetadata(null, OnTextSelectorChanged));

        /// <summary>段文字的委托选择器。</summary>
        public Func<object, string> TextSelector
        {
            get { return GetValue(TextSelectorProperty) as Func<object, string>; }
            set { SetValue(TextSelectorProperty, value); }
        }

        /// <summary>当前处于选中态的段下标（Multiple 模式下可能有多个），按顺序排列。</summary>
        [Browsable(false)]
        public IEnumerable<int> ActiveIndices
        {
            get
            {
                List<int> copy = new List<int>(_active);
                copy.Sort();
                return copy;
            }
        }

        /// <summary>当前处于选中态的段对应的数据项，按 <see cref="ItemsControl.Items"/> 顺序。</summary>
        [Browsable(false)]
        public IList ActiveItems
        {
            get
            {
                List<object> result = new List<object>();
                IEnumerator<int> indices = ActiveIndices.GetEnumerator();
                while (indices.MoveNext())
                {
                    int index = indices.Current;
                    if (index < Items.Count)
                    {
                        result.Add(Items[index]);
                    }
                }

                return result;
            }
        }

        /// <summary>选中段下标变化后触发，命名对齐 WinformUi 的 <c>SelectedIndexChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("选中段下标变化后触发。")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>点击某一段（或键盘回车 / 空格触发该段）后冒泡上来，负载含下标与数据项。</summary>
        [Category("Fluent UI")]
        [Description("点击某一段后触发。")]
        public static readonly RoutedEvent ItemClickedEvent = EventManager.RegisterRoutedEvent(
            "ItemClicked",
            RoutingStrategy.Bubble,
            typeof(EventHandler<FluentButtonGroupItemEventArgs>),
            typeof(FluentButtonGroup));

        /// <summary><see cref="ItemClickedEvent"/> 的 CLR 包装。</summary>
        public event EventHandler<FluentButtonGroupItemEventArgs> ItemClicked
        {
            add { AddHandler(ItemClickedEvent, value); }
            remove { RemoveHandler(ItemClickedEvent, value); }
        }

        /// <summary>某段当前是否处于选中态，等价于蓝本的 <c>GetItemActive</c>。</summary>
        /// <param name="index">段下标。</param>
        /// <returns>该段是否选中；下标越界返回 false。</returns>
        public bool GetItemActive(int index)
        {
            return _active.IndexOf(index) >= 0;
        }

        /// <summary>
        /// 代码设置某段的选中态，等价于蓝本的 <c>SetItemActive</c>。
        /// <para>Single 模式下 <paramref name="value"/> 为 false 会清空选中；
        /// Multiple 模式下焦点段（<see cref="SelectedIndex"/>）跟随最后一次被切开的段，
        /// 全关后回到剩余选中段里下标最小的一枚。</para>
        /// </summary>
        /// <param name="index">段下标。</param>
        /// <param name="value">期望的选中态。</param>
        public void SetItemActive(int index, bool value)
        {
            if (index < 0 || index >= Items.Count)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            if (SelectionMode == FluentButtonGroupSelectionMode.Single)
            {
                SelectedIndex = value ? index : -1;
                return;
            }

            int position = _active.IndexOf(index);
            if (value)
            {
                if (position >= 0)
                {
                    return;
                }

                _active.Add(index);
            }
            else
            {
                if (position < 0)
                {
                    return;
                }

                _active.RemoveAt(position);
            }

            // 焦点段要始终指向一个选中段，全关了才退回 -1（蓝本同款规则）
            int focus = value
                ? index
                : (_active.IndexOf(SelectedIndex) >= 0 ? SelectedIndex : MinActive());

            _applyingActive = true;
            try
            {
                SetCurrentValue(SelectedIndexProperty, focus);
            }
            finally
            {
                _applyingActive = false;
            }

            SyncContainers();
        }

        /// <summary>清空所有选中段。</summary>
        public void ClearActive()
        {
            SelectedIndex = -1;
        }

        /// <summary>段容器换成 <see cref="FluentButtonGroupItem"/>，才能套用分段样式。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentButtonGroupItem();
        }

        /// <summary>手工放进 <see cref="ItemsControl.Items"/> 的段容器原样使用，不再包一层。</summary>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentButtonGroupItem;
        }

        /// <summary>生成容器后立刻下发外观、圆角、选中态与文字选择结果。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            FluentButtonGroupItem container = element as FluentButtonGroupItem;
            if (container == null)
            {
                return;
            }

            Func<object, string> selector = TextSelector;
            if (selector != null && !(item is UIElement))
            {
                container.SetCurrentValue(ContentControl.ContentProperty, selector(item));
                FluentListBinding.ClearDisplayMemberTemplate(container);
            }

            int index = ItemContainerGenerator.IndexFromContainer(container);
            if (index >= 0 && container.ReadLocalValue(ToggleButton.IsCheckedProperty) != DependencyProperty.UnsetValue
                && container.IsChecked == true)
            {
                // XAML 里写 IsChecked="True" 的段视为初始选中（只在容器就位那一次生效）
                container.ClearValue(ToggleButton.IsCheckedProperty);
                if (_active.IndexOf(index) < 0)
                {
                    _active.Add(index);
                }
            }

            ApplyToContainer(container, index);
        }

        /// <summary>Items 增删后整体重扫一遍选中集：WPF 对 XAML 声明的子项发的是 Reset，逐条 Add 会漏。</summary>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            PruneActive();
            CoerceValue(SelectedIndexProperty);
            SyncContainers();

            // 容器要到布局那一轮才生成完，Loaded 优先级再补刷一次状态
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(SyncContainers));
        }

        /// <summary>键盘：左右移焦点段，回车 / 空格切换当前焦点段（与蓝本的按键表一致）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int count = Items.Count;
            if (count == 0)
            {
                return;
            }

            switch (e.Key)
            {
                case Key.Left:
                    SelectedIndex = Math.Max(0, SelectedIndex < 0 ? count - 1 : SelectedIndex - 1);
                    FocusActiveContainer();
                    e.Handled = true;
                    break;

                case Key.Right:
                    SelectedIndex = SelectedIndex >= count - 1 ? 0 : SelectedIndex + 1;
                    FocusActiveContainer();
                    e.Handled = true;
                    break;

                case Key.Enter:
                case Key.Space:
                    if (SelectedIndex >= 0)
                    {
                        SetItemActive(SelectedIndex, !GetItemActive(SelectedIndex));
                        RaiseItemClicked(SelectedIndex);
                    }

                    e.Handled = true;
                    break;
            }
        }

        private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentButtonGroup group = (FluentButtonGroup)d;
            group._active.Clear();
            group.SetCurrentValue(SelectedIndexProperty, -1);
            group.SyncContainers();
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentButtonGroup)d).SyncContainers();
        }

        private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentButtonGroup)d).SyncContainers();
        }

        private static void OnTextSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 文字来源变了就重刷一遍已生成容器的 Content（不重建容器，避免丢焦点）
            ((FluentButtonGroup)d).ApplyTextToContainers();
        }

        private static void OnValueMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentButtonGroup)d).SyncSelectedValue();
        }

        private static object CoerceSelectedIndex(DependencyObject d, object baseValue)
        {
            FluentButtonGroup group = (FluentButtonGroup)d;
            int value = (int)baseValue;
            if (value < -1)
            {
                return -1;
            }

            if (value >= group.Items.Count)
            {
                return Math.Max(-1, group.Items.Count - 1);
            }

            return value;
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentButtonGroup group = (FluentButtonGroup)d;
            int index = (int)e.NewValue;

            if (!group._applyingActive)
            {
                // 蓝本语义：赋 SelectedIndex 就是「唯一选中这一枚」，多选模式下同样先清场
                group._active.Clear();
                if (index >= 0)
                {
                    group._active.Add(index);
                }
            }
            else if (index < 0)
            {
                group._active.Clear();
            }

            group.SyncContainers();
            group.SyncSelectedItem();
            group.SyncSelectedValue();
            group.RaiseSelectedIndexChanged();
        }

        private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentButtonGroup group = (FluentButtonGroup)d;
            if (group._syncingSelection)
            {
                return;
            }

            object item = e.NewValue;
            int index = item == null ? -1 : group.Items.IndexOf(item);
            if (group.SelectedIndex != index)
            {
                group.SelectedIndex = index;
            }
        }

        private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentButtonGroup group = (FluentButtonGroup)d;
            if (group._syncingSelection)
            {
                return;
            }

            if (e.NewValue == null)
            {
                group.SelectedIndex = -1;
                return;
            }

            for (int i = 0; i < group.Items.Count; i++)
            {
                if (Equals(group.GetItemValue(group.Items[i]), e.NewValue))
                {
                    group.SelectedIndex = i;
                    return;
                }
            }
        }

        private bool _syncingSelection;

        private int MinActive()
        {
            int min = -1;
            for (int i = 0; i < _active.Count; i++)
            {
                if (min < 0 || _active[i] < min)
                {
                    min = _active[i];
                }
            }

            return min;
        }

        private void PruneActive()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] >= Items.Count)
                {
                    _active.RemoveAt(i);
                }
            }
        }

        private void OnSegmentClick(object sender, RoutedEventArgs e)
        {
            FluentButtonGroupItem item = e.OriginalSource as FluentButtonGroupItem;
            if (item == null)
            {
                return;
            }

            int index = ItemContainerGenerator.IndexFromContainer(item);
            if (index < 0)
            {
                return;
            }

            if (SelectionMode == FluentButtonGroupSelectionMode.Multiple)
            {
                SetItemActive(index, !GetItemActive(index));
            }
            else
            {
                // Single：再点已选段仍保持选中（蓝本同款）
                SetCurrentValue(SelectedIndexProperty, index);
            }

            RaiseItemClicked(index);
        }

        private void RaiseItemClicked(int index)
        {
            FluentButtonGroupItemEventArgs args = new FluentButtonGroupItemEventArgs(ItemClickedEvent, this, index, Items[index]);
            RaiseEvent(args);
        }

        private void RaiseSelectedIndexChanged()
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void SyncSelectedItem()
        {
            object wanted = SelectedIndex >= 0 && SelectedIndex < Items.Count ? Items[SelectedIndex] : null;
            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedItemProperty, wanted);
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        private void SyncSelectedValue()
        {
            object wanted = SelectedIndex >= 0 && SelectedIndex < Items.Count ? GetItemValue(Items[SelectedIndex]) : null;
            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedValueProperty, wanted);
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        /// <summary>按 <see cref="ValueMemberPath"/> 取项上的值；路径为空前两段分别为「整项」与「无值」。</summary>
        private object GetItemValue(object item)
        {
            string path = ValueMemberPath;
            if (item == null || string.IsNullOrEmpty(path))
            {
                return item;
            }

            return FluentListBinding.ReadValue(item, path);
        }

        private void SyncContainers()
        {
            int count = Items.Count;
            for (int i = 0; i < count; i++)
            {
                FluentButtonGroupItem container = ItemContainerGenerator.ContainerFromIndex(i) as FluentButtonGroupItem;
                if (container != null)
                {
                    ApplyToContainer(container, i);
                }
            }
        }

        /// <summary>把 <see cref="TextSelector"/> 的结果重新写进每个已生成段容器。
        /// 走完整的 Prepare 而非只写内容：撤掉委托时得让 WPF 重新挂回 DisplayMemberPath 的内部模板选择器。</summary>
        private void ApplyTextToContainers()
        {
            int count = Items.Count;
            for (int i = 0; i < count; i++)
            {
                DependencyObject container = ItemContainerGenerator.ContainerFromIndex(i);
                if (container != null && !(Items[i] is UIElement))
                {
                    PrepareContainerForItemOverride(container, Items[i]);
                }
            }
        }

        private void ApplyToContainer(FluentButtonGroupItem container, int index)
        {
            bool isChecked = index >= 0 && _active.IndexOf(index) >= 0;

            // 未选中段固定走 Transparent 取色（常态透明、悬停 SubtleFillSecondary、按下 SubtleFillTertiary），
            // 选中段直接继承按钮组的外观——强调色外观即蓝本的 AccentFill 系列，其它外观即中性 / 状态色。
            container.SetCurrentValue(FluentToggleButton.AppearanceProperty, isChecked ? Appearance : ControlAppearance.Transparent);
            container.SetCurrentValue(FluentButtonGroupItem.OwnerGroupProperty, this);
            container.SetCurrentValue(ToggleButton.IsCheckedProperty, isChecked);

            int count = Items.Count;
            CornerRadius radius = CornerRadius;

            // 只有壳子里的第一 / 末段保留外侧圆角，中间段拉平才有「一枚胶囊被切开」的分段观感
            CornerRadius shape = new CornerRadius(
                count <= 1 || index == 0 ? radius.TopLeft : 0,
                count <= 1 || index == 0 ? radius.TopRight : 0,
                count <= 1 || index == count - 1 ? radius.BottomRight : 0,
                count <= 1 || index == count - 1 ? radius.BottomLeft : 0);
            container.SetCurrentValue(FluentToggleButton.CornerRadiusProperty, shape);
        }

        private void FocusActiveContainer()
        {
            FluentButtonGroupItem container = ItemContainerGenerator.ContainerFromIndex(SelectedIndex) as FluentButtonGroupItem;
            if (container != null)
            {
                container.Focus();
            }
        }
    }

    /// <summary>
    /// 分段按钮组的段容器：<see cref="FluentButtonGroup"/> 自动生成的可选中段，
    /// 对应 WinformUi 自绘分段里的一块热区。
    /// <para>它是一枚真正的 <see cref="FluentToggleButton"/>（外观 / 图标 / 悬停 / 焦点都沿用库内按钮规则），
    /// 额外由宿主下发「本段属于哪个组」（<see cref="OwnerGroupProperty"/>）以便段上直接调用
    /// <see cref="Select"/> / <see cref="Deselect"/>。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 分段按钮组的单段，通常由 FluentButtonGroup 自动生成。")]
    public class FluentButtonGroupItem : FluentToggleButton
    {
        static FluentButtonGroupItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentButtonGroupItem), new FrameworkPropertyMetadata(typeof(FluentButtonGroupItem)));
        }

        /// <summary>创建一个段。</summary>
        public FluentButtonGroupItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>承载本段的 <see cref="FluentButtonGroup"/>，由宿主在生成容器时写入；为 null 时段仍可独立当开关按钮用。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty OwnerGroupProperty = DependencyProperty.Register(
            "OwnerGroup",
            typeof(FluentButtonGroup),
            typeof(FluentButtonGroupItem),
            new PropertyMetadata(null));

        /// <summary>承载本段的按钮组。</summary>
        [Browsable(false)]
        public FluentButtonGroup OwnerGroup
        {
            get { return GetValue(OwnerGroupProperty) as FluentButtonGroup; }
        }

        /// <summary>把本段置为选中（等价于蓝本里点一下该段）。</summary>
        public void Select()
        {
            FluentButtonGroup owner = OwnerGroup;
            if (owner == null)
            {
                SetCurrentValue(ToggleButton.IsCheckedProperty, true);
                return;
            }

            int index = owner.ItemContainerGenerator.IndexFromContainer(this);
            if (index >= 0)
            {
                owner.SetItemActive(index, true);
            }
        }

        /// <summary>把本段取消选中。</summary>
        public void Deselect()
        {
            FluentButtonGroup owner = OwnerGroup;
            if (owner == null)
            {
                SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                return;
            }

            int index = owner.ItemContainerGenerator.IndexFromContainer(this);
            if (index >= 0)
            {
                owner.SetItemActive(index, false);
            }
        }
    }

    /// <summary>
    /// 分段按钮组的排布面板：按内容宽度排开各段，宽度有余时按比例摊分余量，
    /// 宽度不足时等分压缩——逐条对应 WinformUi 的 <c>FluentButtonGroup.LayoutSegments</c>。
    /// </summary>
    public class FluentButtonGroupPanel : Panel
    {
        /// <summary>相邻段之间的间距（DIP），由宿主按钮组下发。</summary>
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentButtonGroupPanel),
            new FrameworkPropertyMetadata(FluentButtonGroup.SegmentGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, FluentButtonGroup.CoerceGap));

        /// <summary>相邻段之间的间距。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        private readonly List<Rect> _rects = new List<Rect>();

        /// <summary>量各段自然宽度，并按可用宽度决定摊余 / 压缩后的分配结果。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            double gap = Gap;
            if (gap < 0)
            {
                gap = 0;
            }

            Size infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
            for (int i = 0; i < children.Count; i++)
            {
                children[i].Measure(infinite);
            }

            double natural = 0;
            double height = 0;
            for (int i = 0; i < children.Count; i++)
            {
                double width = Math.Max(0, children[i].DesiredSize.Width);
                natural += width + (i > 0 ? gap : 0);
                if (children[i].DesiredSize.Height > height)
                {
                    height = children[i].DesiredSize.Height;
                }
            }

            bool constrained = !double.IsNaN(availableSize.Width) && !double.IsPositiveInfinity(availableSize.Width);            double width2 = natural;
            if (constrained && availableSize.Width >= natural)
            {
                width2 = availableSize.Width;
            }
            else if (constrained && children.Count > 0)
            {
                double each = Math.Max(1, (availableSize.Width - gap * (children.Count - 1)) / children.Count);
                width2 = (each + gap) * children.Count - gap;
            }

            BuildRects(width2, height, gap, constrained && availableSize.Width < natural);
            return new Size(Math.Max(0, width2), Math.Max(0, height));
        }

        /// <summary>按 Measure 阶段算好的矩形摆放各段。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            for (int i = 0; i < children.Count; i++)
            {
                Rect rect = i < _rects.Count ? _rects[i] : new Rect(0, 0, 0, 0);
                children[i].Arrange(new Rect(rect.X, rect.Y, Math.Max(0, rect.Width), Math.Max(0, finalSize.Height)));
            }

            return finalSize;
        }

        private void BuildRects(double totalWidth, double rowHeight, double gap, bool compress)
        {
            UIElementCollection children = InternalChildren;
            _rects.Clear();
            if (children.Count == 0)
            {
                return;
            }

            double[] naturals = new double[children.Count];
            double sum = 0;
            for (int i = 0; i < children.Count; i++)
            {
                naturals[i] = Math.Max(0, children[i].DesiredSize.Width);
                sum += naturals[i];
            }

            double extra = totalWidth - (sum + gap * (children.Count - 1));
            double x = 0;
            for (int i = 0; i < children.Count; i++)
            {
                double width;
                if (compress && extra < 0)
                {
                    // 装不下：等分压缩，段内文字自行裁剪（蓝本同款）
                    width = Math.Max(1, (totalWidth - gap * (children.Count - 1)) / children.Count);
                }
                else if (i == children.Count - 1)
                {
                    // 末段吃掉取整余数，保证正好铺满
                    width = Math.Max(0, totalWidth - x);
                }
                else if (extra > 0)
                {
                    width = sum > 0
                        ? Math.Round(naturals[i] + extra * (naturals[i] / sum))
                        : Math.Round(totalWidth / children.Count - gap);
                }
                else
                {
                    width = naturals[i];
                }

                _rects.Add(new Rect(x, 0, width, rowHeight));
                x += width + gap;
            }
        }
    }
}
