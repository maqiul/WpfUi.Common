using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 多选下拉框：一枚 Fluent 输入壳 + 箭头，展开后是可勾选的条目列表，
    /// 对应 WinformUi 的 <c>FluentCheckComboBox</c>。
    /// <para>
    /// 选型说明：蓝本自己画壳并把 <c>FluentCheckedListBox</c> 塞进 <c>FluentPopupForm</c>。
    /// WPF 里浮层就是 <see cref="System.Windows.Controls.Primitives.Popup"/>，条目生成就是 <see cref="ItemsControl"/>，
    /// 因此本类派生自 <see cref="ItemsControl"/>（不是 <see cref="System.Windows.Controls.Primitives.Selector"/>/ComboBox：
    /// 多选没有「唯一选中项」语义，硬套 Selector 反而要与原生 SelectionMode 打架），
    /// 浮层内的条目用 <see cref="FluentCheckComboBoxItem"/>，观感直接复用库内
    /// <see cref="FluentCheckedListBoxItem"/> 的勾选框样式。
    /// </para>
    /// <para>
    /// 与蓝本的映射：
    /// <list type="bullet">
    /// <item><description><c>Items</c>（可整体赋值的 <see cref="IList"/>）→ <see cref="ItemsControl.Items"/>；<c>DataSource</c> → <see cref="ItemsControl.ItemsSource"/>。</description></item>
    /// <item><description><c>DisplayMember</c> → <see cref="ItemsControl.DisplayMemberPath"/>（也可用 <see cref="ItemsControl.ItemTemplate"/>）；<c>ValueMember</c> → <see cref="ValueMemberPath"/>；<c>DataMember</c> 未移植（数据源展平由绑定层负责）。</description></item>
    /// <item><description><c>TextSelector</c> → 同名依赖属性（<see cref="Func{T,TResult}"/>），优先级高于 DisplayMemberPath。</description></item>
    /// <item><description><c>DroppedDown</c>（只读）→ 保留只读语义，另提供可双向绑定的 <see cref="IsDropDownOpen"/>；<c>_popup</c> / <c>FluentPopupForm</c> → 模板部件 <c>PART_Popup</c>。</description></item>
    /// <item><description>蓝本高度 <c>min(items*ItemHeight+8, MaxDropDownHeight)</c> → WPF 直接 <c>MaxHeight</c> + 内部滚动，短列表自然收缩。</description></item>
    /// <item><description>勾选集合按 <b>条目对象</b> 保存（与蓝本一致），所以中间插入 / 删除不会串位；换数据源时按 <c>PruneChecked</c> 的规则丢弃已不在列表里的项。</description></item>
    /// </list>
    /// 新增（蓝本没有）：<see cref="ItemCheck"/> 可否决单次勾选，沿用库内
    /// <see cref="FluentItemCheckEventArgs"/>；以及 <see cref="CornerRadius"/>。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("CheckedItemsChanged")]
    [TemplatePart(Name = "PART_Popup", Type = typeof(System.Windows.Controls.Primitives.Popup))]
    [Description("Fluent 多选下拉框；勾选项以分隔符汇总在壳内，下拉默认保持展开。")]
    public class FluentCheckComboBox : ItemsControl
    {
        private readonly List<object> _checked = new List<object>();
        private bool _applyingCheck;
        private bool _refreshingItems;

        static FluentCheckComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCheckComboBox), new FrameworkPropertyMetadata(typeof(FluentCheckComboBox)));
        }

        /// <summary>创建多选下拉框。</summary>
        public FluentCheckComboBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            // 禁用后收不到鼠标，浮层会挂在屏幕上，这里显式收起
            IsEnabledChanged += delegate(object sender, DependencyPropertyChangedEventArgs args)
            {
                if (!IsEnabled)
                {
                    CloseDropDown();
                }
            };
        }

        /// <summary>下拉是否展开，可双向绑定；蓝本由 <c>OpenDropDown/CloseDropDown</c> 驱动弹出窗，这里统一成状态属性。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("下拉是否展开。")]
        public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
            "IsDropDownOpen",
            typeof(bool),
            typeof(FluentCheckComboBox),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsDropDownOpenChanged));

        /// <summary>下拉是否展开。</summary>
        public bool IsDropDownOpen
        {
            get { return (bool)GetValue(IsDropDownOpenProperty); }
            set { SetValue(IsDropDownOpenProperty, value); }
        }

        /// <summary>蓝本的只读 <c>DroppedDown</c>：下拉当前是否展开。</summary>
        [Browsable(false)]
        public bool DroppedDown
        {
            get { return IsDropDownOpen; }
        }

        /// <summary>汇总文字里各项之间的分隔符，默认 <c>", "</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(", ")]
        [Description("壳内汇总文字的分隔符。")]
        public static readonly DependencyProperty SeparatorProperty = DependencyProperty.Register(
            "Separator",
            typeof(string),
            typeof(FluentCheckComboBox),
            new PropertyMetadata(", ", OnSummarySourceChanged));

        /// <summary>壳内汇总文字的分隔符。</summary>
        public string Separator
        {
            get { return (string)GetValue(SeparatorProperty); }
            set { SetValue(SeparatorProperty, value ?? string.Empty); }
        }

        /// <summary>一项都没勾时显示的占位文字。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("无勾选时的占位文字。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentCheckComboBox),
            new PropertyMetadata(string.Empty, OnPlaceholderTextChanged));

        /// <summary>无勾选时的占位文字。</summary>
        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value ?? string.Empty); }
        }

        /// <summary>下拉的最大高度（DIP），最小 32；超出后内部滚动。</summary>
        [Category("Fluent UI")]
        [Description("下拉浮层的最大高度。")]
        public static readonly DependencyProperty MaxDropDownHeightProperty = DependencyProperty.Register(
            "MaxDropDownHeight",
            typeof(double),
            typeof(FluentCheckComboBox),
            new FrameworkPropertyMetadata(320.0, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceMaxDropDownHeight));

        /// <summary>下拉浮层的最大高度。</summary>
        public double MaxDropDownHeight
        {
            get { return (double)GetValue(MaxDropDownHeightProperty); }
            set { SetValue(MaxDropDownHeightProperty, value); }
        }

        /// <summary>壳内最多列出几项，超出折叠成「+N」；0 表示全列（与蓝本同义）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("壳内列出的勾选项上限，0 表示全部列出。")]
        public static readonly DependencyProperty MaxSelectedItemsDisplayProperty = DependencyProperty.Register(
            "MaxSelectedItemsDisplay",
            typeof(int),
            typeof(FluentCheckComboBox),
            new PropertyMetadata(0, OnSummarySourceChanged, CoerceNonNegative));

        /// <summary>壳内列出的勾选项上限。</summary>
        public int MaxSelectedItemsDisplay
        {
            get { return (int)GetValue(MaxSelectedItemsDisplayProperty); }
            set { SetValue(MaxSelectedItemsDisplayProperty, value); }
        }

        /// <summary>勾完一项后是否保持下拉展开（蓝本默认 true）。</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("勾选后是否保持下拉展开。")]
        public static readonly DependencyProperty KeepDropDownOpenProperty = DependencyProperty.Register(
            "KeepDropDownOpen",
            typeof(bool),
            typeof(FluentCheckComboBox),
            new PropertyMetadata(true));

        /// <summary>勾选后是否保持下拉展开。</summary>
        public bool KeepDropDownOpen
        {
            get { return (bool)GetValue(KeepDropDownOpenProperty); }
            set { SetValue(KeepDropDownOpenProperty, value); }
        }

        /// <summary>取 <see cref="CheckedValues"/> 用的属性路径，对应蓝本的 <c>ValueMember</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("勾选项取值的属性路径，等价于 WinformUi 的 ValueMember。")]
        public static readonly DependencyProperty ValueMemberPathProperty = DependencyProperty.Register(
            "ValueMemberPath",
            typeof(string),
            typeof(FluentCheckComboBox),
            new PropertyMetadata(string.Empty));

        /// <summary>勾选项取值的属性路径。</summary>
        public string ValueMemberPath
        {
            get { return (string)GetValue(ValueMemberPathProperty); }
            set { SetValue(ValueMemberPathProperty, value ?? string.Empty); }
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
        /// 显示文字的成员名，对应蓝本的 <c>DisplayMember</c>；底层即 WPF 原生的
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
        /// 勾选项取值的成员名，对应蓝本的 <c>ValueMember</c>；底层即本库的 <see cref="ValueMemberPath"/>
        /// （WPF 原生的 <c>SelectedValuePath</c> 在这里不适用，勾选是多值的）。
        /// </summary>
        [Category("Data")]
        [DefaultValue("")]
        public string ValueMember
        {
            get { return ValueMemberPath; }
            set { ValueMemberPath = value ?? string.Empty; }
        }

        /// <summary>代码侧的文字选择器，对应蓝本的 <c>TextSelector</c>；置非空即覆盖 <see cref="ItemsControl.DisplayMemberPath"/> 的取字方式。</summary>
        [Category("Fluent UI")]
        [Description("条目文字的委托选择器。")]
        public static readonly DependencyProperty TextSelectorProperty = DependencyProperty.Register(
            "TextSelector",
            typeof(Func<object, string>),
            typeof(FluentCheckComboBox),
            new PropertyMetadata(null, OnTextSelectorChanged));

        /// <summary>条目文字的委托选择器。</summary>
        public Func<object, string> TextSelector
        {
            get { return GetValue(TextSelectorProperty) as Func<object, string>; }
            set { SetValue(TextSelectorProperty, value); }
        }

        /// <summary>外壳圆角，默认取度量令牌 ControlCornerRadius。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentCheckComboBox),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>外壳圆角半径。</summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private static readonly DependencyPropertyKey SummaryTextPropertyKey = DependencyProperty.RegisterReadOnly(
            "SummaryText",
            typeof(string),
            typeof(FluentCheckComboBox),
            new PropertyMetadata(string.Empty));

        /// <summary>壳内汇总文字：<see cref="SummaryText"/> 的依赖属性标识（只读）。</summary>
        public static readonly DependencyProperty SummaryTextProperty = SummaryTextPropertyKey.DependencyProperty;

        /// <summary>壳内汇总文字：勾选项按 <see cref="Separator"/> 拼接，超过 <see cref="MaxSelectedItemsDisplay"/> 折叠为「+N」。</summary>
        [Browsable(false)]
        public string SummaryText
        {
            get { return (string)GetValue(SummaryTextProperty); }
        }

        /// <summary>当前勾选项的快照，按列表顺序。</summary>
        [Browsable(false)]
        public IList CheckedItems
        {
            get
            {
                List<object> result = new List<object>();
                for (int i = 0; i < Items.Count; i++)
                {
                    if (_checked.IndexOf(Items[i]) >= 0)
                    {
                        result.Add(Items[i]);
                    }
                }

                return result;
            }
        }

        /// <summary>当前勾选项在 <see cref="ValueMemberPath"/> 上的取值；未设路径时即条目本身。</summary>
        [Browsable(false)]
        public IList CheckedValues
        {
            get
            {
                List<object> result = new List<object>();
                for (int i = 0; i < Items.Count; i++)
                {
                    if (_checked.IndexOf(Items[i]) >= 0)
                    {
                        result.Add(GetValueOfItem(Items[i]));
                    }
                }

                return result;
            }
        }

        /// <summary>当前勾选项的下标，按列表顺序。</summary>
        [Browsable(false)]
        public IEnumerable<int> CheckedIndices
        {
            get
            {
                List<int> indices = new List<int>();
                for (int i = 0; i < Items.Count; i++)
                {
                    if (_checked.IndexOf(Items[i]) >= 0)
                    {
                        indices.Add(i);
                    }
                }

                return indices;
            }
        }

        /// <summary>勾选集合变化后触发，命名对齐 WinformUi 的 <c>CheckedItemsChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("勾选集合变化后触发。")]
        public event EventHandler CheckedItemsChanged;

        /// <summary>下拉展开后触发。</summary>
        [Category("Fluent UI")]
        [Description("下拉展开后触发。")]
        public event EventHandler DropDownOpened;

        /// <summary>下拉收起后触发。</summary>
        [Category("Fluent UI")]
        [Description("下拉收起后触发。")]
        public event EventHandler DropDownClosed;

        /// <summary>单项即将改变勾选态时触发，置 <see cref="FluentItemCheckEventArgs.Cancel"/> 可否决（蓝本靠内层列表的 ItemCheck，这里提到控件本体）。</summary>
        [Category("Fluent UI")]
        [Description("单项勾选前触发，可否决。")]
        public event EventHandler<FluentItemCheckEventArgs> ItemCheck;

        /// <summary>某项当前是否勾选，等价于蓝本的 <c>GetItemChecked</c>。</summary>
        /// <param name="index">条目下标。</param>
        /// <returns>是否勾选；下标越界返回 false。</returns>
        public bool GetItemChecked(int index)
        {
            return index >= 0 && index < Items.Count && _checked.IndexOf(Items[index]) >= 0;
        }

        /// <summary>代码设置某项勾选，会走 <see cref="ItemCheck"/> 否决流程；等价于蓝本的 <c>SetItemChecked</c>。</summary>
        /// <param name="index">条目下标。</param>
        /// <param name="value">期望的勾选态。</param>
        public void SetItemChecked(int index, bool value)
        {
            if (index < 0 || index >= Items.Count)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            ApplyCheck(index, value);
        }

        /// <summary>全部勾选（对应蓝本的 <c>SelectAll</c>，不走否决）。</summary>
        public void SelectAll()
        {
            SetAll(true);
        }

        /// <summary>清空勾选（对应蓝本的 <c>ClearSelection</c>，不走否决）。</summary>
        public void ClearSelection()
        {
            SetAll(false);
        }

        /// <summary>
        /// 重读一遍条目集合，对应蓝本的 <c>RefreshItems()</c>：条目来自不支持通知的数据源
        /// （普通 <c>List</c> / 数组，或在别处被改过）时，用它把界面与勾选对齐当前内容。
        /// 重读后已不在列表里的勾选项会被剪掉并发出 <see cref="CheckedItemsChanged"/>（蓝本同款）。
        /// <c>Items</c> 自有时用 <c>ItemCollection.Refresh()</c>，挂 <see cref="ItemsControl.ItemsSourceProperty"/>
        /// 时改为摘除再挂回，与本库 <c>FluentGridView.RefreshItems</c> 同一手法。
        /// </summary>
        public void RefreshItems()
        {
            // 重读期间按住剪除：换 ItemsSource 会先经过一次「集合清空」，照原样剪就把仍然
            // 在新列表里的勾选一起丢了（蓝本剪的是「已不在列表」，不是「重读过一遍」）。
            _refreshingItems = true;
            try
            {
                if (ItemsSource == null)
                {
                    if (Items.Count > 0)
                    {
                        Items.Refresh();
                    }
                }
                else
                {
                    IEnumerable source = ItemsSource;
                    ItemsSource = null;
                    ItemsSource = source;
                }
            }
            finally
            {
                _refreshingItems = false;
            }

            bool dropped = PruneChecked();
            UpdateSummary();
            SyncContainers();
            if (dropped)
            {
                RaiseCheckedItemsChanged();
            }
        }

        /// <summary>展开下拉；禁用或列表为空时忽略（与蓝本同）。</summary>
        public void OpenDropDown()
        {
            if (IsDropDownOpen || !IsEnabled || Items.Count == 0)
            {
                return;
            }

            SetCurrentValue(IsDropDownOpenProperty, true);
        }

        /// <summary>收起下拉。</summary>
        public void CloseDropDown()
        {
            if (!IsDropDownOpen)
            {
                return;
            }

            SetCurrentValue(IsDropDownOpenProperty, false);
        }

        /// <summary>取条目用于显示的文字：优先 <see cref="TextSelector"/>，其次 <see cref="ItemsControl.DisplayMemberPath"/>，最后 <c>ToString()</c>。</summary>
        /// <param name="item">数据条目。</param>
        /// <returns>显示文字。</returns>
        public string GetItemText(object item)
        {
            Func<object, string> selector = TextSelector;
            if (selector != null)
            {
                return selector(item) ?? string.Empty;
            }

            string path = DisplayMemberPath;
            if (item != null && !string.IsNullOrEmpty(path))
            {
                object value = FluentListBinding.ReadValue(item, path);
                return value == null ? string.Empty : value.ToString();
            }

            return item == null ? string.Empty : item.ToString();
        }

        /// <summary>条目容器换成 <see cref="FluentCheckComboBoxItem"/>。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentCheckComboBoxItem();
        }

        /// <summary>手工写进 <c>&lt;ui:FluentCheckComboBox&gt;</c> 里的容器原样使用。</summary>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentCheckComboBoxItem;
        }

        /// <summary>生成容器时挂上宿主、写入下标与勾选态，并套用文字选择结果。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            FluentCheckComboBoxItem container = element as FluentCheckComboBoxItem;
            if (container == null)
            {
                return;
            }

            int index = ItemContainerGenerator.IndexFromContainer(container);
            container.CheckOwner = this;
            container.Index = index;
            container.SetState(_checked.IndexOf(item) >= 0 ? CheckState.Checked : CheckState.Unchecked);

            if (TextSelector != null && !(item is UIElement))
            {
                container.SetCurrentValue(ContentControl.ContentProperty, GetItemText(item));
                FluentListBinding.ClearDisplayMemberTemplate(container);
            }
        }

        /// <summary>释放容器时摘掉宿主引用，避免浮层里的条目继续指着我。</summary>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            FluentCheckComboBoxItem container = element as FluentCheckComboBoxItem;
            if (container != null)
            {
                container.CheckOwner = null;
            }

            base.ClearContainerForItemOverride(element, item);
        }

        /// <summary>条目集合变化：勾选按对象跟随，越界的丢弃（蓝本的 <c>PruneChecked</c>），并刷新汇总文字。</summary>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);

            // 重读期间的清空不算变化，勾留在 RefreshItems 末尾按最终内容剪
            if (_refreshingItems)
            {
                UpdateSummary();
                return;
            }

            bool dropped = PruneChecked();
            UpdateSummary();
            SyncContainers();

            // 剪掉的勾选项要发声，否则监听 CheckedItemsChanged 的宿主还在按旧集合筛选（蓝本同款）
            if (dropped)
            {
                RaiseCheckedItemsChanged();
            }
        }

        /// <summary>键盘：F4 / 空格 / 回车切换下拉，Esc 收起（蓝本同款按键表）。</summary>
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape && IsDropDownOpen)
            {
                CloseDropDown();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.F4 || e.Key == Key.Space || e.Key == Key.Enter ||
                (e.Key == Key.Down && Keyboard.Modifiers == ModifierKeys.Alt) ||
                (e.Key == Key.Up && Keyboard.Modifiers == ModifierKeys.Alt))
            {
                if (IsDropDownOpen)
                {
                    CloseDropDown();
                }
                else
                {
                    OpenDropDown();
                }

                e.Handled = true;
            }
        }

        /// <summary>内部：条目点击勾选后由容器调用，走否决 + <see cref="KeepDropDownOpen"/>。</summary>
        internal bool RequestToggle(int index)
        {
            if (index < 0 || index >= Items.Count)
            {
                return false;
            }

            bool changed = ApplyCheck(index, !GetItemChecked(index));
            if (changed && !KeepDropDownOpen)
            {
                CloseDropDown();
            }

            return changed;
        }

        private bool ApplyCheck(int index, bool value)
        {
            if (_applyingCheck || index < 0 || index >= Items.Count || GetItemChecked(index) == value)
            {
                return false;
            }

            object item = Items[index];
            CheckState previous = value ? CheckState.Unchecked : CheckState.Checked;
            CheckState next = value ? CheckState.Checked : CheckState.Unchecked;

            _applyingCheck = true;
            try
            {
                EventHandler<FluentItemCheckEventArgs> handler = ItemCheck;
                if (handler != null)
                {
                    FluentItemCheckEventArgs args = new FluentItemCheckEventArgs(index, previous, next, item);
                    handler(this, args);
                    if (args.Cancel)
                    {
                        return false;
                    }

                    // 处理器也可以改判结果（例如强制三态收回），这里以最终的 NewValue 为准
                    value = args.NewValue == CheckState.Checked;
                }
            }
            finally
            {
                _applyingCheck = false;
            }

            if (value)
            {
                if (_checked.IndexOf(item) < 0)
                {
                    _checked.Add(item);
                }
            }
            else
            {
                _checked.Remove(item);
            }

            SyncContainers();
            UpdateSummary();
            RaiseCheckedItemsChanged();
            return true;
        }

        private void SetAll(bool value)
        {
            if (value)
            {
                List<object> added = new List<object>();
                for (int i = 0; i < Items.Count; i++)
                {
                    object item = Items[i];
                    if (_checked.IndexOf(item) < 0)
                    {
                        added.Add(item);
                    }
                }

                // 已经全是目标状态就什么都不报：宿主多半在事件里重画整页（蓝本 SetAll 的同款判定）
                if (added.Count == 0)
                {
                    return;
                }

                for (int i = 0; i < added.Count; i++)
                {
                    _checked.Add(added[i]);
                }
            }
            else
            {
                if (_checked.Count == 0)
                {
                    return;
                }

                _checked.Clear();
            }

            SyncContainers();
            UpdateSummary();
            RaiseCheckedItemsChanged();
        }

        private void RaiseCheckedItemsChanged()
        {
            EventHandler handler = CheckedItemsChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>丢弃不再出现在列表里的勾选项，避免状态跨数据源泄漏；有丢弃时返回 true（对应蓝本 <c>PruneChecked</c> 的返回值）。</summary>
        private bool PruneChecked()
        {
            List<object> stale = new List<object>();
            for (int i = 0; i < _checked.Count; i++)
            {
                if (Items.IndexOf(_checked[i]) < 0)
                {
                    stale.Add(_checked[i]);
                }
            }

            for (int i = 0; i < stale.Count; i++)
            {
                _checked.Remove(stale[i]);
            }

            return stale.Count > 0;
        }

        private void SyncContainers()
        {
            int count = Items.Count;
            for (int i = 0; i < count; i++)
            {
                FluentCheckComboBoxItem container = ItemContainerGenerator.ContainerFromIndex(i) as FluentCheckComboBoxItem;
                if (container != null)
                {
                    container.SetState(GetItemChecked(i) ? CheckState.Checked : CheckState.Unchecked);
                }
            }
        }

        private void UpdateSummary()
        {
            List<int> indices = new List<int>();
            for (int i = 0; i < Items.Count; i++)
            {
                if (_checked.IndexOf(Items[i]) >= 0)
                {
                    indices.Add(i);
                }
            }

            if (indices.Count == 0)
            {
                SetValue(SummaryTextPropertyKey, string.Empty);
                return;
            }

            int limit = MaxSelectedItemsDisplay;
            int shown = limit > 0 ? Math.Min(limit, indices.Count) : indices.Count;
            List<string> parts = new List<string>();
            for (int i = 0; i < shown; i++)
            {
                parts.Add(GetItemText(Items[indices[i]]));
            }

            if (indices.Count > shown)
            {
                parts.Add("+" + (indices.Count - shown).ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            SetValue(SummaryTextPropertyKey, string.Join(Separator, parts.ToArray()));
        }

        private object GetValueOfItem(object item)
        {
            string path = ValueMemberPath;
            if (item == null || string.IsNullOrEmpty(path))
            {
                return item;
            }

            return FluentListBinding.ReadValue(item, path);
        }

        private static object CoerceMaxDropDownHeight(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return value < 32 ? 32 : value;
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 0 ? 0 : value;
        }

        private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCheckComboBox box = (FluentCheckComboBox)d;
            if ((bool)e.NewValue)
            {
                box.SyncContainers();
                EventHandler opened = box.DropDownOpened;
                if (opened != null)
                {
                    opened(box, EventArgs.Empty);
                }
            }
            else
            {
                EventHandler closed = box.DropDownClosed;
                if (closed != null)
                {
                    closed(box, EventArgs.Empty);
                }
            }
        }

        private static void OnSummarySourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCheckComboBox)d).UpdateSummary();
        }

        private static void OnPlaceholderTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 占位文字与汇总文字互斥显示，交给样式触发器；这里只需重算汇总
            ((FluentCheckComboBox)d).UpdateSummary();
        }

        private static void OnTextSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCheckComboBox box = (FluentCheckComboBox)d;
            box.SyncContainers();
            box.UpdateSummary();
        }
    }

    /// <summary>
    /// <see cref="FluentCheckComboBox"/> 的条目容器：直接继承库内的
    /// <see cref="FluentCheckedListBoxItem"/>，勾选框观感与复选列表完全一致，
    /// 只把「点击 / 空格」的落点从复选列表换成多选下拉。
    /// </summary>
    [ToolboxItem(false)]
    [Description("Fluent 多选下拉框的条目容器。")]
    public class FluentCheckComboBoxItem : FluentCheckedListBoxItem
    {
        static FluentCheckComboBoxItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCheckComboBoxItem), new FrameworkPropertyMetadata(typeof(FluentCheckComboBoxItem)));
        }

        /// <summary>宿主多选下拉框，由 <see cref="FluentCheckComboBox"/> 在生成容器时写入。</summary>
        internal FluentCheckComboBox CheckOwner
        {
            get { return _owner; }
            set { _owner = value; }
        }

        private FluentCheckComboBox _owner;

        /// <summary>切换本项勾选，走宿主的否决流程。</summary>
        public void Toggle()
        {
            FluentCheckComboBox owner = CheckOwner;
            if (owner != null)
            {
                owner.RequestToggle(Index);
            }
        }

        /// <summary>整行点击即切换勾选（蓝本的下拉里点哪都算）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (CheckOwner != null)
            {
                Focus();
                Toggle();
                e.Handled = true;
            }

            base.OnMouseLeftButtonDown(e);
        }

        /// <summary>空格切换勾选，Esc 收起下拉。</summary>
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            FluentCheckComboBox owner = CheckOwner;
            if (owner == null)
            {
                base.OnPreviewKeyDown(e);
                return;
            }

            if (e.Key == Key.Space)
            {
                Toggle();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                owner.CloseDropDown();
                e.Handled = true;
            }

            base.OnPreviewKeyDown(e);
        }
    }
}
