using System.Windows.Automation.Peers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 穿梭方向：条目从源列表走到目标列表，还是反向走回来（蓝本同名枚举）。
    /// </summary>
    public enum TransferDirection
    {
        /// <summary>源列表 → 目标列表。</summary>
        Forward,

        /// <summary>目标列表 → 源列表。</summary>
        Back
    }

    /// <summary>
    /// <see cref="FluentTransfer.Transferred"/> 的载荷（蓝本同名事件参数）。
    /// </summary>
    public class FluentTransferEventArgs : EventArgs
    {
        /// <summary>创建一次移动事件的载荷。</summary>
        /// <param name="items">本次移动的条目，按到达后的顺序排列。</param>
        /// <param name="direction">移动方向。</param>
        public FluentTransferEventArgs(IList items, TransferDirection direction)
        {
            Items = items;
            Direction = direction;
        }

        /// <summary>本次移动的条目，按它们在新列表里的顺序给出。</summary>
        public IList Items { get; private set; }

        /// <summary>移动方向。</summary>
        public TransferDirection Direction { get; private set; }
    }

    /// <summary>
    /// 双列表穿梭框：条目在源列表与目标列表之间成批往返，中间一列按钮负责移动
    /// （对应 WinformUi 的 <c>FluentTransfer</c>，即参考实现里的 Transfer）。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>Panel</c> + 手工 <c>OnLayout</c> 摆位）：
    /// <list type="bullet">
    /// <item><description><c>Items</c> / <c>TargetItems</c>（<c>IList</c>）→ <see cref="SourceItems"/> / <see cref="TargetItems"/> 依赖属性，便于数据绑定；仍是同一套 <c>IList</c> 原地增删的语义。</description></item>
    /// <item><description><c>SourceTitle</c> / <c>TargetTitle</c>（默认 Available / Selected，标题带条目计数）→ 同名属性，计数由 <see cref="TextBlock"/> 刷新。</description></item>
    /// <item><description><c>CanMultipleSelect</c>（蓝本注释明确是「ctrl 点击多选」）→ 同名属性，落到 WPF 的 <see cref="ListBox.SelectionMode"/>：多选走 <see cref="SelectionMode.Extended"/>，单选走 <see cref="SelectionMode.Single"/>。</description></item>
    /// <item><description><c>ShowAllButtons</c> → 同名属性，关掉后只留「移动选中项」两枚按钮。</description></item>
    /// <item><description><c>MoveSelected</c> / <c>MoveAll</c> / <c>MoveSelectedBack</c> / <c>MoveAllBack</c> 与 <c>SelectedSourceItems</c> / <c>SelectedTargetItems</c> → 同名方法/属性，逆序摘取、<c>Insert(0, item)</c> 保序的移动算法逐条照搬。</description></item>
    /// <item><description><c>Transferred</c> → 同名事件；「没有选中项时不触发、但全量移动即使为空也触发」这一蓝本行为同样保留。</description></item>
    /// <item><description><c>TitleHeight</c> 24 / <c>ButtonColumnWidth</c> 44 / <c>ColumnGap</c> 8 / <c>Padding</c> 8 / 按钮 30 高、间距 6 / 列表最小宽 60 → 同名常量，改成 <see cref="Grid"/> 的行列与间距。</description></item>
    /// </list>
    /// 蓝本自绘的两块列表卡片在 WPF 里由 <see cref="FluentListBox"/> 自带的外壳承担，
    /// 按钮与列表全部复用本库控件，没有任何自绘列表；两侧都不使用浮层。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 双列表穿梭框，支持多选、批量移动与移动事件。")]
    public class FluentTransfer : Grid
    {
        /// <summary>标题行高，对应蓝本的 <c>TitleHeight = 24</c>。</summary>
        public const double TitleHeight = 24;

        /// <summary>中间按钮列宽，对应蓝本的 <c>ButtonColumnWidth = 44</c>。</summary>
        public const double ButtonColumnWidth = 44;

        /// <summary>列间距，对应蓝本的 <c>ColumnGap = 8</c>。</summary>
        public const double ColumnGap = 8;

        /// <summary>四周留白，对应蓝本构造函数里的 <c>Padding = 8</c>。</summary>
        public const double EdgePadding = 8;

        /// <summary>单枚移动按钮的高度（蓝本的 30）。</summary>
        public const double ButtonHeight = 30;

        /// <summary>按钮之间的间距（蓝本的 6）。</summary>
        public const double ButtonGap = 6;

        /// <summary>单侧列表的最小宽度（蓝本布局里的 <c>Math.Max(60, …)</c>）。</summary>
        public const double ListMinWidth = 60;

        /// <summary>蓝本的默认宽度 520。</summary>
        public const double PreferredWidth = 520;

        /// <summary>蓝本的默认高度 260。</summary>
        public const double PreferredHeight = 260;

        private readonly FluentListBox _sourceList = new FluentListBox();
        private readonly FluentListBox _targetList = new FluentListBox();
        private readonly TextBlock _sourceTitleText = new TextBlock();
        private readonly TextBlock _targetTitleText = new TextBlock();
        private readonly StackPanel _buttonColumn = new StackPanel();
        private readonly FluentButton _moveSelected = new FluentButton();
        private readonly FluentButton _moveAll = new FluentButton();
        private readonly FluentButton _moveBackSelected = new FluentButton();
        private readonly FluentButton _moveAllBack = new FluentButton();
        private readonly List<object> _sourceItems = new List<object>();
        private readonly List<object> _targetItems = new List<object>();
        private IList _source;
        private IList _target;

        /// <summary>创建穿梭框：留白行列 + 两侧标题 + 两个本库列表 + 中间一列移动按钮。</summary>
        public FluentTransfer()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            _source = _sourceItems;
            _target = _targetItems;

            // 蓝本用 Padding=8 + 手工摆位，这里把留白摊进行列：
            // 行 = 上留白 / 标题 / 列表 / 下留白，列 = 左留白 / 源 / 间距 / 按钮 / 间距 / 目标 / 右留白。
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(EdgePadding) });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(EdgePadding) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(EdgePadding) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = ListMinWidth });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ColumnGap) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ColumnGap) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = ListMinWidth });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(EdgePadding) });

            ConfigureTitle(_sourceTitleText);
            ConfigureTitle(_targetTitleText);
            Grid.SetRow(_sourceTitleText, 1);
            Grid.SetColumn(_sourceTitleText, 1);
            Grid.SetRow(_targetTitleText, 1);
            Grid.SetColumn(_targetTitleText, 5);
            Children.Add(_sourceTitleText);
            Children.Add(_targetTitleText);

            ConfigureList(_sourceList, _source);
            ConfigureList(_targetList, _target);
            Grid.SetRow(_sourceList, 2);
            Grid.SetColumn(_sourceList, 1);
            Grid.SetRow(_targetList, 2);
            Grid.SetColumn(_targetList, 5);
            Children.Add(_sourceList);
            Children.Add(_targetList);

            _buttonColumn.Orientation = Orientation.Vertical;
            _buttonColumn.VerticalAlignment = VerticalAlignment.Center;
            _buttonColumn.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetRow(_buttonColumn, 2);
            Grid.SetColumn(_buttonColumn, 3);
            Children.Add(_buttonColumn);

            ConfigureButton(_buttonColumn, _moveSelected, SymbolRegular.ArrowRight24, delegate { MoveSelected(_sourceList, TransferDirection.Forward); });
            ConfigureButton(_buttonColumn, _moveAll, SymbolRegular.ArrowStepOver20, delegate { MoveAll(_sourceList, TransferDirection.Forward); });
            ConfigureButton(_buttonColumn, _moveBackSelected, SymbolRegular.ArrowLeft24, delegate { MoveSelected(_targetList, TransferDirection.Back); });
            ConfigureButton(_buttonColumn, _moveAllBack, SymbolRegular.ArrowStepBack20, delegate { MoveAll(_targetList, TransferDirection.Back); });
            // 末枚按钮不再需要行间距，蓝本的堆叠高度只算三处间隙
            _moveAllBack.ClearValue(FrameworkElement.MarginProperty);

            ApplySelectionMode();
            UpdateTitles();
            ApplyTitleColors();

            IsEnabledChanged += delegate { ApplyTitleColors(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>源侧条目集合（蓝本的 <c>Items</c>）。赋值非 <c>IList</c> 或定长集合时会内部复制成可搬移的列表。</summary>
        [Category("Fluent UI")]
        [Description("源列表（待选择）的条目集合。")]
        public static readonly DependencyProperty SourceItemsProperty = DependencyProperty.Register(
            "SourceItems",
            typeof(IList),
            typeof(FluentTransfer),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSourceItemsPropertyChanged));

        /// <summary>源侧条目集合。</summary>
        public IList SourceItems
        {
            get { return _source; }
            set { SetValue(SourceItemsProperty, value); }
        }

        /// <summary>
        /// 蓝本命名的别名，等价于 <see cref="SourceItems"/>（蓝本的 <c>Items</c> 就是待选项那一侧，
        /// 已选侧同样是原生的 <see cref="TargetItems"/>）。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList Items
        {
            get { return SourceItems; }
            set { SourceItems = value; }
        }

        /// <summary>目标侧条目集合（蓝本同名属性）。</summary>
        [Category("Fluent UI")]
        [Description("目标列表（已选择）的条目集合。")]
        public static readonly DependencyProperty TargetItemsProperty = DependencyProperty.Register(
            "TargetItems",
            typeof(IList),
            typeof(FluentTransfer),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTargetItemsPropertyChanged));

        /// <summary>目标侧条目集合。</summary>
        public IList TargetItems
        {
            get { return _target; }
            set { SetValue(TargetItemsProperty, value); }
        }

        /// <summary>
        /// 源列表标题。默认随宿主 UI 文化取词：中文 <c>可选项</c>、其余 <c>Available</c>（蓝本固定写 <c>Available</c>）；
        /// 为空时不显示计数。取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("源列表上方的标题，默认随宿主 UI 文化取词（中文「可选项」/其余「Available」）。")]
        public static readonly DependencyProperty SourceTitleProperty = DependencyProperty.Register(
            "SourceTitle",
            typeof(string),
            typeof(FluentTransfer),
            new PropertyMetadata(UiText.Get("Available"), OnTitlePropertyChanged));

        /// <summary>源列表标题。</summary>
        public string SourceTitle
        {
            get { return (string)GetValue(SourceTitleProperty); }
            set { SetValue(SourceTitleProperty, value); }
        }

        /// <summary>
        /// 目标列表标题。默认随宿主 UI 文化取词：中文 <c>已选项</c>、其余 <c>Selected</c>（蓝本固定写 <c>Selected</c>），
        /// 取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("目标列表上方的标题，默认随宿主 UI 文化取词（中文「已选项」/其余「Selected」）。")]
        public static readonly DependencyProperty TargetTitleProperty = DependencyProperty.Register(
            "TargetTitle",
            typeof(string),
            typeof(FluentTransfer),
            new PropertyMetadata(UiText.Get("Selected"), OnTitlePropertyChanged));

        /// <summary>目标列表标题。</summary>
        public string TargetTitle
        {
            get { return (string)GetValue(TargetTitleProperty); }
            set { SetValue(TargetTitleProperty, value); }
        }

        /// <summary>两侧列表是否允许多选（蓝本同名属性）。关掉后同时只有一项可移动，批量移动仍然可用。</summary>
        [Category("Behavior")]
        [Description("两侧列表是否允许 Ctrl 多选。")]
        [DefaultValue(true)]
        public static readonly DependencyProperty CanMultipleSelectProperty = DependencyProperty.Register(
            "CanMultipleSelect",
            typeof(bool),
            typeof(FluentTransfer),
            new PropertyMetadata(true, OnCanMultipleSelectPropertyChanged));

        /// <summary>是否允许多选。</summary>
        public bool CanMultipleSelect
        {
            get { return (bool)GetValue(CanMultipleSelectProperty); }
            set { SetValue(CanMultipleSelectProperty, value); }
        }

        /// <summary>是否显示「全部移动」两枚按钮（蓝本同名属性）。</summary>
        [Category("Behavior")]
        [Description("是否显示整批移动的按钮。")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowAllButtonsProperty = DependencyProperty.Register(
            "ShowAllButtons",
            typeof(bool),
            typeof(FluentTransfer),
            new PropertyMetadata(true, OnShowAllButtonsPropertyChanged));

        /// <summary>是否显示批量移动按钮。</summary>
        public bool ShowAllButtons
        {
            get { return (bool)GetValue(ShowAllButtonsProperty); }
            set { SetValue(ShowAllButtonsProperty, value); }
        }

        /// <summary>源列表当前选中的条目快照（蓝本同名属性）。</summary>
        public IList SelectedSourceItems
        {
            get { return Snapshot(_sourceList, _source); }
        }

        /// <summary>目标列表当前选中的条目快照（蓝本同名属性）。</summary>
        public IList SelectedTargetItems
        {
            get { return Snapshot(_targetList, _target); }
        }

        /// <summary>条目移动完成后触发，载荷见 <see cref="FluentTransferEventArgs"/>。</summary>
        [Category("Fluent UI")]
        [Description("条目在两个列表之间移动后触发。")]
        public event EventHandler<FluentTransferEventArgs> Transferred;

        /// <summary>触发 <see cref="Transferred"/>。</summary>
        /// <param name="e">移动载荷。</param>
        protected virtual void OnTransferred(FluentTransferEventArgs e)
        {
            EventHandler<FluentTransferEventArgs> handler = Transferred;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>把源列表的选中项移动到目标列表（蓝本同名方法）。</summary>
        public void MoveSelected()
        {
            MoveSelected(_sourceList, TransferDirection.Forward);
        }

        /// <summary>把源列表剩余条目全部移动到目标列表。</summary>
        public void MoveAll()
        {
            MoveAll(_sourceList, TransferDirection.Forward);
        }

        /// <summary>把目标列表的选中项移回源列表。</summary>
        public void MoveSelectedBack()
        {
            MoveSelected(_targetList, TransferDirection.Back);
        }

        /// <summary>把目标列表条目全部移回源列表。</summary>
        public void MoveAllBack()
        {
            MoveAll(_targetList, TransferDirection.Back);
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentTransfer</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentTransferAutomationPeer(this);
        }

        /// <summary>有限面积内铺满，未受约束时按蓝本的 520×260 申请尺寸。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size constrained = new Size(
                Resolve(availableSize.Width, PreferredWidth),
                Resolve(availableSize.Height, PreferredHeight));
            return base.MeasureOverride(constrained);
        }

        /// <summary>移动选中项：按下标降序摘取、逐个插到对侧列表头部，于是相对顺序保持不变（蓝本算法）。</summary>
        private void MoveSelected(FluentListBox fromList, TransferDirection direction)
        {
            IList from = direction == TransferDirection.Forward ? _source : _target;
            IList to = direction == TransferDirection.Forward ? _target : _source;
            int[] indices = SelectedIndices(fromList);
            if (indices.Length == 0)
            {
                return;
            }

            List<object> moved = new List<object>();
            for (int index = indices.Length - 1; index >= 0; index--)
            {
                object item = from[indices[index]];
                from.RemoveAt(indices[index]);
                to.Insert(0, item);
                moved.Insert(0, item);
            }

            Finish(fromList, moved, direction);
        }

        /// <summary>整批移动：从头逐个搬到对侧尾部（蓝本算法）。</summary>
        private void MoveAll(FluentListBox fromList, TransferDirection direction)
        {
            IList from = direction == TransferDirection.Forward ? _source : _target;
            IList to = direction == TransferDirection.Forward ? _target : _source;
            List<object> moved = new List<object>();
            while (from.Count > 0)
            {
                object item = from[0];
                from.RemoveAt(0);
                to.Add(item);
                moved.Add(item);
            }

            Finish(fromList, moved, direction);
        }

        /// <summary>移动收尾：清选中、刷两侧观感、发事件（蓝本 <c>Finish</c>）。</summary>
        private void Finish(FluentListBox fromList, List<object> moved, TransferDirection direction)
        {
            if (fromList.SelectionMode != SelectionMode.Single)
            {
                fromList.SelectedItems.Clear();
            }
            else
            {
                fromList.SelectedIndex = -1;
            }
            RefreshList(_sourceList, _source);
            RefreshList(_targetList, _target);
            UpdateTitles();
            OnTransferred(new FluentTransferEventArgs(moved, direction));
        }

        /// <summary>标题排版：24 高、半粗、超宽省略，字体字号取主题令牌。</summary>
        private static void ConfigureTitle(TextBlock title)
        {
            title.MinHeight = TitleHeight;
            title.VerticalAlignment = VerticalAlignment.Center;
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            title.FontWeight = FontWeights.SemiBold;
            title.SetResourceReference(TextBlock.FontFamilyProperty, "UiTextFontFamily");
            title.SetResourceReference(TextBlock.FontSizeProperty, "BodyFontSize");
        }

        /// <summary>列表初始化：条目源、最小宽度与多选模式（蓝本的 <c>MultiSelect</c>）。</summary>
        private static void ConfigureList(FluentListBox list, IList items)
        {
            list.MinWidth = ListMinWidth;
            list.ItemsSource = items;
        }

        /// <summary>移动按钮：次要外观、仅图标、不参与 Tab（蓝本的 <c>ConfigureButton</c>），并挂进中间那一列。</summary>
        private static void ConfigureButton(StackPanel column, FluentButton button, SymbolRegular icon, RoutedEventHandler onClick)
        {
            button.Appearance = ControlAppearance.Secondary;
            button.Icon = new SymbolIcon(icon);
            button.IsTabStop = false;
            button.Width = ButtonColumnWidth;
            button.Height = ButtonHeight;
            button.Margin = new Thickness(0, 0, 0, ButtonGap);
            button.Click += onClick;
            column.Children.Add(button);
        }

        /// <summary>把 <see cref="CanMultipleSelect"/> 翻成本库列表的选取模式。</summary>
        private void ApplySelectionMode()
        {
            SelectionMode mode = CanMultipleSelect ? SelectionMode.Extended : SelectionMode.Single;
            _sourceList.SelectionMode = mode;
            _targetList.SelectionMode = mode;
        }

        private static int[] SelectedIndices(FluentListBox list)
        {
            List<int> indices = new List<int>();
            foreach (object item in list.SelectedItems)
            {
                int index = list.Items.IndexOf(item);
                if (index >= 0 && !indices.Contains(index))
                {
                    indices.Add(index);
                }
            }

            indices.Sort();
            return indices.ToArray();
        }

        private static IList Snapshot(FluentListBox list, IList source)
        {
            List<object> snapshot = new List<object>();
            foreach (int index in SelectedIndices(list))
            {
                if (source != null && index < source.Count)
                {
                    snapshot.Add(source[index]);
                }
            }

            return snapshot;
        }

        /// <summary>
        /// 集合变更后让列表重新取数：换了集合实例先重挂一次（构造期挂的是空引用，事后才赋值就靠这一步），
        /// 同一实例的可通知集合交给视图自己刷新，普通 <see cref="List{T}"/> 只能再空挂一次才会反映原地增删（对应蓝本的 Invalidate）。
        /// </summary>
        private static void RefreshList(FluentListBox list, IList items)
        {
            if (!ReferenceEquals(list.ItemsSource, items))
            {
                list.ItemsSource = items;
                return;
            }

            if (items is INotifyCollectionChanged)
            {
                return;
            }

            list.ItemsSource = null;
            list.ItemsSource = items;
        }

        /// <summary>把外部集合归一化成可原地增删的 <see cref="IList"/>：定长或非列表集合复制一份。</summary>
        private static IList Normalize(IList source, IList fallback)
        {
            if (source == null)
            {
                return fallback;
            }

            if (source.IsReadOnly || source.IsFixedSize)
            {
                List<object> copy = new List<object>();
                foreach (object item in source)
                {
                    copy.Add(item);
                }

                return copy;
            }

            return source;
        }

        private static void OnSourceItemsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTransfer transfer = (FluentTransfer)d;
            transfer._source = Normalize(e.NewValue as IList, transfer._sourceItems);
            RefreshList(transfer._sourceList, transfer._source);
            transfer.UpdateTitles();
        }

        private static void OnTargetItemsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTransfer transfer = (FluentTransfer)d;
            transfer._target = Normalize(e.NewValue as IList, transfer._targetItems);
            RefreshList(transfer._targetList, transfer._target);
            transfer.UpdateTitles();
        }

        private static void OnTitlePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentTransfer)d).UpdateTitles();
        }

        private static void OnCanMultipleSelectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentTransfer)d).ApplySelectionMode();
        }

        private static void OnShowAllButtonsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTransfer transfer = (FluentTransfer)d;
            Visibility visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
            transfer._moveAll.Visibility = visibility;
            transfer._moveAllBack.Visibility = visibility;
        }

        private static double Resolve(double available, double preferred)
        {
            if (double.IsNaN(available) || double.IsPositiveInfinity(available))
            {
                return preferred;
            }

            return Math.Max(0, available);
        }

        /// <summary>标题文本带条目计数，与蓝本 <c>DrawTitle</c> 的 <c>text + " (" + count + ")"</c> 一致。</summary>
        private void UpdateTitles()
        {
            _sourceTitleText.Text = ComposeTitle(SourceTitle, _source == null ? 0 : _source.Count);
            _targetTitleText.Text = ComposeTitle(TargetTitle, _target == null ? 0 : _target.Count);
        }

        private static string ComposeTitle(string title, int count)
        {
            if (string.IsNullOrEmpty(title))
            {
                return string.Empty;
            }

            return title + " (" + count + ")";
        }

        /// <summary>标题取色：可用态走主文本令牌，禁用态走禁用令牌（蓝本按 <c>Enabled</c> 分档）。</summary>
        private void ApplyTitleColors()
        {
            string key = IsEnabled ? "TextFillPrimaryBrush" : "TextFillDisabledBrush";
            _sourceTitleText.SetResourceReference(TextBlock.ForegroundProperty, key);
            _targetTitleText.SetResourceReference(TextBlock.ForegroundProperty, key);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTitleColors();
        }
    }
}
