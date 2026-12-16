using System.Windows.Automation.Peers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>属性网格的排序方式，对应蓝本的 <c>FluentPropertyGridSortMode</c>。</summary>
    public enum FluentPropertyGridSortMode
    {
        /// <summary>按分类分组，分类头可折叠。</summary>
        Categorized,

        /// <summary>不分组，按显示名平铺。</summary>
        Alphabetical
    }

    /// <summary><see cref="FluentPropertyGrid.PropertyChanged"/> 事件的参数，对应蓝本同名类。</summary>
    public class FluentPropertyGridValueChangedEventArgs : EventArgs
    {
        /// <summary>创建事件参数。</summary>
        /// <param name="propertyName">被写入的属性显示名。</param>
        /// <param name="oldValue">写入前的旧值。</param>
        /// <param name="newValue">写入成功的新值。</param>
        public FluentPropertyGridValueChangedEventArgs(string propertyName, object oldValue, object newValue)
        {
            PropertyName = propertyName;
            OldValue = oldValue;
            NewValue = newValue;
        }

        /// <summary>被写入的属性显示名（<c>DisplayName</c>）。</summary>
        public string PropertyName { get; private set; }

        /// <summary>写入前的旧值。</summary>
        public object OldValue { get; private set; }

        /// <summary>写入成功的新值。</summary>
        public object NewValue { get; private set; }
    }

    /// <summary>
    /// Fluent 属性网格：反射编辑一个普通对象的公开属性——分类头（折叠三角 + 计数）、
    /// 名 / 值两列表格、底部说明区、顶部工具条（分组 / 平铺切换 + 刷新），对应 WinformUi 的
    /// <c>FluentPropertyGrid</c>。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>FluentControlBase</c> 整块 OnPaint 自绘 + 嵌入式 WinForms 编辑器，
    /// 这里改成「<see cref="Control"/> + 模板 + <see cref="ItemsControl"/> 行模板」的方案，
    /// 换主题时颜色随 DynamicResource 自动跟上）：
    /// <list type="bullet">
    /// <item><description><c>SelectedObject / SortMode / ShowToolbar / ShowHelp / IsReadOnly /
    /// SplitterPercent / RowCount / SelectedProperty / Reload / ExpandAll / CollapseAll /
    /// SelectProperty / PropertyChanged</c> → 同名依赖属性、CLR 属性与方法；
    /// <c>SplitterPercent</c> 依旧钳制在 20..80（默认同为 42）。</description></item>
    /// <item><description>反射元数据语义原样保留：走 <c>TypeDescriptor.GetProperties</c>，
    /// <c>BrowsableAttribute</c>（<c>IsBrowsable</c> 过滤）、<c>CategoryAttribute</c>（分组）、
    /// <c>DisplayNameAttribute</c> / <c>DescriptionAttribute</c>（显示名与帮助区）、
    /// <c>ReadOnlyAttribute</c>（<c>IsReadOnly</c> 禁编辑 + 置灰）均由 <c>PropertyDescriptor</c> 统一兑现。</description></item>
    /// <item><description><c>OnPaint</c> 的 <c>PaintToolbar / PaintHeader / PaintProperty / PaintHelp</c>
    /// → <c>FluentProperty.xaml</c> 里的工具条带、行 <c>DataTemplate</c>（三角、计数、选中带、悬停带、
    /// 强调色指示条、非默认值加粗）与帮助带；尺寸沿用蓝本常量（工具条 26、分类头 24、属性行 23、帮助区 44、
    /// 名字列最小 70）。</description></item>
    /// <item><description><c>OnMouseDown</c> 的行命中（点分类头折叠、点值列开编辑、点在名字列的 bool 行上直接取反）
    /// → <c>OnPreviewMouseLeftButtonDown</c> 里沿可视树上溯找行模型，按 <c>LabelPixelWidth</c> 判定名 / 值列；
    /// <c>OnMouseWheel</c> 与手绘滚动条 → 交给 <c>FluentScrollViewer</c> 原生滚动；
    /// 分隔条拖拽（<c>_draggingThumb</c> 一段）→ 覆盖在行上的 <c>GridSplitter</c>（做法同本库
    /// <c>FluentSplitContainer</c>：拖动换算成百分比并回写 <c>SplitterPercent</c>）。</description></item>
    /// <item><description>单元格编辑器（蓝本 <c>CreateEditor</c> 的文本 / 布尔 / 枚举下拉 / 数值）
    /// → 复用本库 <c>FluentTextBox / FluentCheckBox / FluentComboBox / FluentNumberBox</c>，
    /// 并增强：日期属性用 <c>FluentDatePicker</c>、时间段用 <c>FluentTimePicker</c>
    /// （蓝本走类型转换器把日期当文本编辑，语义不变、观感升级）。
    /// 编辑器宿主在值列的 <c>PART_EditorHost</c> 里，Enter 提交、Esc 取消、失焦提交
    /// （蓝本 <c>OnEditorKeyDown / OnEditorLostFocus / OnEditorCommit</c> 逐条对应，
    /// 下拉展开中不提交的判断改为 <c>IsDropDownOpen</c>）。</description></item>
    /// <item><description>写值链路保持蓝本语义：先取旧值再 <c>SetValue</c>，转换失败保留编辑器并全选重选
    /// （<c>InvalidEdit</c>）；setter 抛异常不崩溃、保留旧值，编辑器描边短暂变红色令牌色作为可见反馈，
    /// 成功后刷新该行文字 / 加粗态、帮助区并抛 <see cref="PropertyChanged"/>。</description></item>
    /// <item><description>键盘（<c>IsInputKey + OnKeyDown</c>）逐键对应：上 / 下移选中行、
    /// 左折叠所选行分类、右展开所选分类头、Enter / F2 进编辑、Space 折叠分类或取反 bool、Esc 取消编辑。</description></item>
    /// <item><description>行为差异：分类切换 / 重建后按「选中的属性描述符」恢复选中（蓝本按行号恢复，
    /// 分组折叠后行号会漂移）；帮助区在分类模式显示「分类 | 显示名」与蓝本一致；
    /// 平铺模式下 <c>ExpandAll / CollapseAll</c> 与折叠集合照旧维护但不可见（同蓝本）。</description></item>
    /// </list>
    /// 提醒：本类的 <c>PropertyChanged</c> 事件与 <c>System.ComponentModel.PropertyChanged</c> 同名，
    /// 类内如需引用后者必须写全限定名。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PropertyChanged")]
    [DefaultProperty("SelectedObject")]
    [TemplatePart(Name = PartItems, Type = typeof(ItemsControl))]
    [TemplatePart(Name = PartScroll, Type = typeof(ScrollViewer))]
    [TemplatePart(Name = PartSplitter, Type = typeof(GridSplitter))]
    [TemplatePart(Name = PartCategorizedButton, Type = typeof(ToggleButton))]
    [TemplatePart(Name = PartAlphabeticalButton, Type = typeof(ToggleButton))]
    [TemplatePart(Name = PartReloadButton, Type = typeof(Button))]
    [Description("Fluent 属性网格：反射编辑对象的公开属性，支持分组/平铺、折叠、行内编辑与底部说明。")]
    public class FluentPropertyGrid : Control
    {
        /// <summary>行集合（含分类头行）的模板部件名。</summary>
        public const string PartItems = "PART_Items";

        /// <summary>滚动宿主的模板部件名。</summary>
        public const string PartScroll = "PART_Scroll";

        /// <summary>名 / 值列分隔条的模板部件名。</summary>
        public const string PartSplitter = "PART_Splitter";

        /// <summary>分组模式工具按钮的模板部件名。</summary>
        public const string PartCategorizedButton = "PART_CategorizedButton";

        /// <summary>平铺模式工具按钮的模板部件名。</summary>
        public const string PartAlphabeticalButton = "PART_AlphabeticalButton";

        /// <summary>刷新（Reload）工具按钮的模板部件名。</summary>
        public const string PartReloadButton = "PART_ReloadButton";

        /// <summary>属性行内编辑器的宿主 ContentControl 模板部件名（定义在行模板里）。</summary>
        public const string PartEditorHost = "PART_EditorHost";

        /// <summary>工具条带高度（DIP），对应蓝本的 <c>ToolbarHeight = 26</c>。</summary>
        public const double ToolbarHeight = 26;

        /// <summary>分类头行高（DIP），对应蓝本的 <c>HeaderRowHeight = 24</c>。</summary>
        public const double HeaderRowHeight = 24;

        /// <summary>属性行高（DIP），对应蓝本的 <c>PropertyRowHeight = 23</c>。</summary>
        public const double PropertyRowHeight = 23;

        /// <summary>底部说明区高度（DIP），对应蓝本的 <c>HelpHeight = 44</c>。</summary>
        public const double HelpHeight = 44;

        /// <summary>名字列的最小宽度（DIP），对应蓝本的 <c>MinimumLabelWidth = 70</c>。</summary>
        public const double MinimumLabelWidth = 70;

        /// <summary><see cref="SplitterPercent"/> 的下限，对应蓝本钳制的 20。</summary>
        public const int MinSplitterPercent = 20;

        /// <summary><see cref="SplitterPercent"/> 的上限，对应蓝本钳制的 80。</summary>
        public const int MaxSplitterPercent = 80;

        private static readonly TimeSpan InvalidFlashDuration = TimeSpan.FromMilliseconds(1200);

        private readonly ObservableCollection<FluentPropertyGridRow> _rows;
        private readonly HashSet<string> _collapsed;
        private ItemsControl _items;
        private GridSplitter _splitter;
        private ToggleButton _categorizedButton;
        private ToggleButton _alphabeticalButton;
        private Button _reloadButton;
        private int _selected = -1;
        private ContentControl _editorHost;
        private FrameworkElement _editor;
        private FluentPropertyGridRow _editingRow;
        private PropertyDescriptor _editingDescriptor;
        private DispatcherTimer _invalidTimer;
        private Control _invalidEditor;

        static FluentPropertyGrid()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentPropertyGrid), new FrameworkPropertyMetadata(typeof(FluentPropertyGrid)));
        }

        /// <summary>创建属性网格。</summary>
        public FluentPropertyGrid()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            _rows = new ObservableCollection<FluentPropertyGridRow>();
            _collapsed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            SizeChanged += delegate { UpdateMetrics(); };
        }

        /// <summary>某个属性被成功写入后触发，对应蓝本的 <c>PropertyChanged</c>。
        /// 注意与 <c>System.ComponentModel.PropertyChanged</c> 同名，外部订阅时按需全限定。</summary>
        [Category("Fluent UI")]
        [Description("属性值被成功写入后触发。")]
        public event EventHandler<FluentPropertyGridValueChangedEventArgs> PropertyChanged;

        /// <summary>被列出公开属性的目标实例。对应蓝本 <c>SelectedObject</c>（换对象时取消编辑并清空选中）。</summary>
        [Category("数据")]
        [DefaultValue(null)]
        [Description("要编辑的目标对象；按 TypeDescriptor 反射其公开属性。")]
        public static readonly DependencyProperty SelectedObjectProperty = DependencyProperty.Register(
            "SelectedObject",
            typeof(object),
            typeof(FluentPropertyGrid),
            new FrameworkPropertyMetadata(null, OnSelectedObjectChanged));

        /// <summary>目标对象，见 <see cref="SelectedObjectProperty"/>。</summary>
        public object SelectedObject
        {
            get { return GetValue(SelectedObjectProperty); }
            set { SetValue(SelectedObjectProperty, value); }
        }

        /// <summary>行排序方式：分组或平铺。对应蓝本 <c>SortMode</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentPropertyGridSortMode.Categorized)]
        [Description("行排序方式：按分类分组，或按显示名平铺。")]
        public static readonly DependencyProperty SortModeProperty = DependencyProperty.Register(
            "SortMode",
            typeof(FluentPropertyGridSortMode),
            typeof(FluentPropertyGrid),
            new FrameworkPropertyMetadata(FluentPropertyGridSortMode.Categorized, OnSortModeChanged));

        /// <summary>排序方式，见 <see cref="SortModeProperty"/>。</summary>
        public FluentPropertyGridSortMode SortMode
        {
            get { return (FluentPropertyGridSortMode)GetValue(SortModeProperty); }
            set { SetValue(SortModeProperty, value); }
        }

        /// <summary>是否显示顶部工具条（分组 / 平铺切换 + 刷新）。对应蓝本 <c>ShowToolbar</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示顶部工具条。")]
        public static readonly DependencyProperty ShowToolbarProperty = DependencyProperty.Register(
            "ShowToolbar",
            typeof(bool),
            typeof(FluentPropertyGrid),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否显示工具条，见 <see cref="ShowToolbarProperty"/>。</summary>
        public bool ShowToolbar
        {
            get { return (bool)GetValue(ShowToolbarProperty); }
            set { SetValue(ShowToolbarProperty, value); }
        }

        /// <summary>是否显示底部说明区（选中属性的「分类 | 名称」与描述）。对应蓝本 <c>ShowHelp</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示底部说明区。")]
        public static readonly DependencyProperty ShowHelpProperty = DependencyProperty.Register(
            "ShowHelp",
            typeof(bool),
            typeof(FluentPropertyGrid),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否显示说明区，见 <see cref="ShowHelpProperty"/>。</summary>
        public bool ShowHelp
        {
            get { return (bool)GetValue(ShowHelpProperty); }
            set { SetValue(ShowHelpProperty, value); }
        }

        /// <summary>整表只读：叠加在每个属性自身的只读状态之上，禁止一切编辑。对应蓝本 <c>IsReadOnly</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("整体禁止编辑。")]
        public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
            "IsReadOnly",
            typeof(bool),
            typeof(FluentPropertyGrid),
            new PropertyMetadata(false, OnIsReadOnlyChanged));

        /// <summary>是否整表只读，见 <see cref="IsReadOnlyProperty"/>。</summary>
        public bool IsReadOnly
        {
            get { return (bool)GetValue(IsReadOnlyProperty); }
            set { SetValue(IsReadOnlyProperty, value); }
        }

        /// <summary>名字列占宽度的百分比，钳制在 20 到 80（默认 42）。对应蓝本 <c>SplitterPercent</c>；
        /// 拖动 <c>PART_Splitter</c> 会实时改写它，因此可双向绑定记住比例。</summary>
        [Category("Fluent UI")]
        [DefaultValue(42)]
        [Description("名字列宽度占比（20 到 80）。")]
        public static readonly DependencyProperty SplitterPercentProperty = DependencyProperty.Register(
            "SplitterPercent",
            typeof(int),
            typeof(FluentPropertyGrid),
            new FrameworkPropertyMetadata(42, OnSplitterPercentChanged, CoerceSplitterPercent));

        /// <summary>名字列占比，见 <see cref="SplitterPercentProperty"/>。</summary>
        public int SplitterPercent
        {
            get { return (int)GetValue(SplitterPercentProperty); }
            set { SetValue(SplitterPercentProperty, value); }
        }

        /// <summary>名字列的当前像素宽度（由 <see cref="SplitterPercent"/> 与控件宽度算出，行模板据此对齐两列）。
        /// 蓝本没有该公开成员，是其私有 <c>LabelWidth()</c> 的绑定投影。</summary>
        private static readonly DependencyPropertyKey LabelPixelWidthPropertyKey = DependencyProperty.RegisterReadOnly(
            "LabelPixelWidth",
            typeof(double),
            typeof(FluentPropertyGrid),
            new FrameworkPropertyMetadata(MinimumLabelWidth, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary><see cref="LabelPixelWidth"/> 的依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty LabelPixelWidthProperty = LabelPixelWidthPropertyKey.DependencyProperty;

        /// <summary>名字列当前像素宽度，见 <see cref="LabelPixelWidthProperty"/>。</summary>
        [Browsable(false)]
        public double LabelPixelWidth
        {
            get { return (double)GetValue(LabelPixelWidthProperty); }
        }

        /// <summary>帮助区标题（「分类 | 显示名」）的只读依赖属性标识，供模板绑定。蓝本在 PaintHelp 里现算。</summary>
        private static readonly DependencyPropertyKey HelpTitlePropertyKey = DependencyProperty.RegisterReadOnly(
            "HelpTitle",
            typeof(string),
            typeof(FluentPropertyGrid),
            new PropertyMetadata(string.Empty));

        /// <summary><see cref="HelpTitle"/> 的依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty HelpTitleProperty = HelpTitlePropertyKey.DependencyProperty;

        /// <summary>帮助区标题：选中属性的「分类 | 显示名」；未选中属性时为空。</summary>
        [Browsable(false)]
        public string HelpTitle
        {
            get { return (string)GetValue(HelpTitleProperty); }
        }

        /// <summary>帮助区描述（<c>DescriptionAttribute</c>）的只读依赖属性标识，供模板绑定。</summary>
        private static readonly DependencyPropertyKey HelpDescriptionPropertyKey = DependencyProperty.RegisterReadOnly(
            "HelpDescription",
            typeof(string),
            typeof(FluentPropertyGrid),
            new PropertyMetadata(string.Empty));

        /// <summary><see cref="HelpDescription"/> 的依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty HelpDescriptionProperty = HelpDescriptionPropertyKey.DependencyProperty;

        /// <summary>帮助区描述文字。</summary>
        [Browsable(false)]
        public string HelpDescription
        {
            get { return (string)GetValue(HelpDescriptionProperty); }
        }

        /// <summary>可见行数（含分类头行），对应蓝本 <c>RowCount</c>。</summary>
        [Browsable(false)]
        [Description("当前可见行数（含分类头）。")]
        public int RowCount
        {
            get { return _rows.Count; }
        }

        /// <summary>选中属性的显示名；未选中属性行时为空串。对应蓝本 <c>SelectedProperty</c>。</summary>
        [Browsable(false)]
        [Description("选中属性的显示名。")]
        public string SelectedProperty
        {
            get
            {
                FluentPropertyGridRow row = RowAt(_selected);
                return row == null || row.Descriptor == null ? string.Empty : row.Descriptor.DisplayName;
            }
        }

        /// <summary>从对象重新读取全部值，保留分组折叠与选中。对应蓝本 <c>Reload</c>。</summary>
        public void Reload()
        {
            EndEdit(true);
            Rebuild();
        }

        /// <summary>展开所有折叠的分类。对应蓝本 <c>ExpandAll</c>。</summary>
        public void ExpandAll()
        {
            _collapsed.Clear();
            Rebuild();
        }

        /// <summary>折叠全部分类。对应蓝本 <c>CollapseAll</c>。</summary>
        public void CollapseAll()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].IsHeader)
                {
                    _collapsed.Add(_rows[i].Title);
                }
            }

            Rebuild();
        }

        /// <summary>按显示名或成员名选中一个属性并滚动到可见位置。对应蓝本 <c>SelectProperty</c>。</summary>
        /// <param name="name">属性显示名或 CLR 成员名（大小写不敏感）。</param>
        /// <returns>找到并选中返回 true；当前行表里没有返回 false。</returns>
        public bool SelectProperty(string name)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                PropertyDescriptor descriptor = _rows[i].Descriptor;
                if (descriptor != null
                    && (string.Equals(descriptor.DisplayName, name, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(descriptor.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    SelectIndex(i);
                    EnsureVisible(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentPropertyGrid</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentPropertyGridAutomationPeer(this);
        }

        /// <summary>模板就位：接管行集合、工具条按钮、分隔条，并补齐字形与初值。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _items = GetTemplateChild(PartItems) as ItemsControl;
            if (_items != null)
            {
                _items.ItemsSource = _rows;
            }

            _categorizedButton = GetTemplateChild(PartCategorizedButton) as ToggleButton;
            if (_categorizedButton != null)
            {
                _categorizedButton.Content = FluentTypography.Glyph((int)SymbolRegular.AppsListDetail24);
                _categorizedButton.Click += delegate { SortMode = FluentPropertyGridSortMode.Categorized; };
            }

            _alphabeticalButton = GetTemplateChild(PartAlphabeticalButton) as ToggleButton;
            if (_alphabeticalButton != null)
            {
                _alphabeticalButton.Content = FluentTypography.Glyph((int)SymbolRegular.TextSortAscending24);
                _alphabeticalButton.Click += delegate { SortMode = FluentPropertyGridSortMode.Alphabetical; };
            }

            _reloadButton = GetTemplateChild(PartReloadButton) as Button;
            if (_reloadButton != null)
            {
                _reloadButton.Content = FluentTypography.Glyph((int)SymbolRegular.ArrowClockwise24);
                _reloadButton.Click += delegate { Reload(); };
            }

            _splitter = GetTemplateChild(PartSplitter) as GridSplitter;
            if (_splitter != null)
            {
                _splitter.DragDelta += OnSplitterDragDelta;
                _splitter.DragCompleted += delegate { EndEdit(true, true); };
            }

            SyncToolbarButtons();
            UpdateMetrics();
            Rebuild();
        }

        /// <summary>左键按下：分类头折叠 / 属性行选中 / 值列开编辑 / bool 行名列取反（蓝本 <c>OnMouseDown</c> 的行命中语义）。</summary>
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);

            DependencyObject source = e.OriginalSource as DependencyObject;
            if (source != null && (FindAncestor<ButtonBase>(source) != null || FindAncestor<GridSplitter>(source) != null))
            {
                // 工具条按钮与分隔条自己处理点击，蓝本同样在行命中之前 return，不提交编辑器
                return;
            }

            FluentPropertyGridRow row = null;
            DependencyObject node = e.OriginalSource as DependencyObject;
            while (node != null)
            {
                FrameworkElement element = node as FrameworkElement;
                if (element != null)
                {
                    row = element.DataContext as FluentPropertyGridRow;
                    if (row != null)
                    {
                        break;
                    }
                }

                node = VisualTreeHelper.GetParent(node);
            }

            if (row == null)
            {
                EndEdit(true);
                return;
            }

            Focus();

            if (row.IsHeader)
            {
                EndEdit(true);
                Toggle(row.Title);
                e.Handled = true;
                return;
            }

            int index = _rows.IndexOf(row);
            if (ReferenceEquals(_editingRow, row) && IsInsideEditor(source, row))
            {
                // 这一行已经开着编辑器，且点的是编辑器自身：把点击交还给编辑器去放光标、选文字
                return;
            }

            SelectIndex(index);

            // 名 / 值列命中判定按蓝本对整行宽度算，因此取行容器的坐标而不是被命中的子元素
            FrameworkElement container = _items != null
                ? _items.ItemContainerGenerator.ContainerFromIndex(index) as FrameworkElement
                : null;
            double x = container != null ? e.GetPosition(container).X : e.GetPosition(this).X;
            if (x >= LabelPixelWidth)
            {
                BeginEdit(row);
            }
            else if (row.Descriptor != null && row.Descriptor.PropertyType == typeof(bool) && CanEdit(row.Descriptor))
            {
                ToggleBool(row);
            }

            e.Handled = true;
        }

        /// <summary>键盘导航：上 / 下行、左 / 右折叠展开、Enter / F2 编辑、Space 切换、Esc 取消（蓝本 <c>OnKeyDown</c> 逐键对应）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_editor != null)
            {
                // 编辑中由编辑器自己处理按键（Enter / Esc 挂在编辑器事件上）
                return;
            }

            switch (e.Key)
            {
                case Key.Up:
                    Step(-1);
                    e.Handled = true;
                    break;

                case Key.Down:
                    Step(1);
                    e.Handled = true;
                    break;

                case Key.Left:
                    if (SortMode == FluentPropertyGridSortMode.Categorized)
                    {
                        CollapseSelected();
                    }

                    e.Handled = true;
                    break;

                case Key.Right:
                    if (SortMode == FluentPropertyGridSortMode.Categorized)
                    {
                        ExpandSelected();
                    }

                    e.Handled = true;
                    break;

                case Key.Enter:
                case Key.F2:
                    FluentPropertyGridRow entered = RowAt(_selected);
                    if (entered != null && entered.Descriptor != null)
                    {
                        BeginEdit(entered);
                    }

                    e.Handled = true;
                    break;

                case Key.Space:
                    ToggleSelected();
                    e.Handled = true;
                    break;

                case Key.Escape:
                    EndEdit(false);
                    e.Handled = true;
                    break;
            }
        }

        private FluentPropertyGridRow RowAt(int index)
        {
            return index >= 0 && index < _rows.Count ? _rows[index] : null;
        }

        /// <summary>按蓝本 <c>Rebuild</c> 重建行表：过滤 browsable、按模式分组 / 平铺，并尽量恢复原选中项。</summary>
        private void Rebuild()
        {
            EndEdit(false);

            FluentPropertyGridRow previous = RowAt(_selected);
            PropertyDescriptor keep = previous != null ? previous.Descriptor : null;
            string keepHeader = previous != null && previous.IsHeader ? previous.Title : null;

            _rows.Clear();
            object target = SelectedObject;
            if (target != null)
            {
                PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(target);
                List<PropertyDescriptor> visible = new List<PropertyDescriptor>();
                foreach (PropertyDescriptor descriptor in properties)
                {
                    if (descriptor.IsBrowsable)
                    {
                        visible.Add(descriptor);
                    }
                }

                if (SortMode == FluentPropertyGridSortMode.Alphabetical)
                {
                    visible.Sort(delegate(PropertyDescriptor a, PropertyDescriptor b)
                    {
                        return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                    });

                    for (int i = 0; i < visible.Count; i++)
                    {
                        FluentPropertyGridRow row = CreatePropertyRow(visible[i]);
                        _rows.Add(row);
                    }
                }
                else
                {
                    SortedList<string, List<PropertyDescriptor>> categories =
                        new SortedList<string, List<PropertyDescriptor>>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < visible.Count; i++)
                    {
                        PropertyDescriptor descriptor = visible[i];
                        List<PropertyDescriptor> bucket;
                        if (!categories.TryGetValue(descriptor.Category, out bucket))
                        {
                            bucket = new List<PropertyDescriptor>();
                            categories[descriptor.Category] = bucket;
                        }

                        bucket.Add(descriptor);
                    }

                    foreach (KeyValuePair<string, List<PropertyDescriptor>> pair in categories)
                    {
                        pair.Value.Sort(delegate(PropertyDescriptor a, PropertyDescriptor b)
                        {
                            return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                        });

                        FluentPropertyGridRow header = new FluentPropertyGridRow(pair.Key, null);
                        header.IsExpanded = !_collapsed.Contains(pair.Key);
                        header.ItemCount = pair.Value.Count;
                        _rows.Add(header);

                        if (header.IsExpanded)
                        {
                            for (int i = 0; i < pair.Value.Count; i++)
                            {
                                _rows.Add(CreatePropertyRow(pair.Value[i]));
                            }
                        }
                    }
                }
            }

            _selected = -1;
            for (int i = 0; i < _rows.Count; i++)
            {
                FluentPropertyGridRow row = _rows[i];
                if (keep != null && ReferenceEquals(row.Descriptor, keep))
                {
                    _selected = i;
                    break;
                }

                if (keep == null && keepHeader != null && row.IsHeader
                    && string.Equals(row.Title, keepHeader, StringComparison.OrdinalIgnoreCase))
                {
                    _selected = i;
                    break;
                }
            }

            if (_selected >= 0)
            {
                _rows[_selected].IsSelected = true;
            }

            UpdateReadOnlyStates();
            UpdateHelp();
        }

        private FluentPropertyGridRow CreatePropertyRow(PropertyDescriptor descriptor)
        {
            FluentPropertyGridRow row = new FluentPropertyGridRow(descriptor.Category, descriptor);
            RefreshRow(row);
            return row;
        }

        private void RefreshRow(FluentPropertyGridRow row)
        {
            if (row == null || row.Descriptor == null)
            {
                return;
            }

            row.ValueText = ValueText(row.Descriptor);
            row.IsNonDefault = NonDefault(row.Descriptor);
            row.IsReadOnlyRow = row.Descriptor.IsReadOnly || IsReadOnly;
        }

        private void UpdateReadOnlyStates()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                FluentPropertyGridRow row = _rows[i];
                row.IsReadOnlyRow = !row.IsHeader && ((row.Descriptor != null && row.Descriptor.IsReadOnly) || IsReadOnly);
            }
        }

        /// <summary>名字列像素宽：按 <see cref="SplitterPercent"/> 换算并用 70 的下限托底（蓝本 <c>LabelWidth()</c>）。</summary>
        private void UpdateMetrics()
        {
            double width = ActualWidth > 0 ? ActualWidth : 0;
            double label = Math.Max(MinimumLabelWidth, Math.Round(width * SplitterPercent / 100.0));
            SetValue(LabelPixelWidthPropertyKey, label);
        }

        /// <summary>值列文字，逐条照搬蓝本 <c>ValueText</c>：读不到报 <c>{not available}</c>、null 报 <c>(null)</c>、
        /// 数组报「N item(s)」、其余走类型转换器的不变文化字符串。</summary>
        private string ValueText(PropertyDescriptor descriptor)
        {
            object value;
            try
            {
                value = descriptor.GetValue(SelectedObject);
            }
            catch (Exception)
            {
                return "{not available}";
            }

            if (value == null)
            {
                return "(null)";
            }

            if (descriptor.PropertyType.IsArray)
            {
                Array items = value as Array;
                return items == null ? value.ToString() : items.Length + " item(s)";
            }

            try
            {
                string text = descriptor.Converter.ConvertToInvariantString(value);
                return string.IsNullOrEmpty(text) ? value.ToString() : text;
            }
            catch (Exception)
            {
                return value.ToString();
            }
        }

        private object ReadValue(PropertyDescriptor descriptor)
        {
            try
            {
                return descriptor.GetValue(SelectedObject);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private bool NonDefault(PropertyDescriptor descriptor)
        {
            try
            {
                return descriptor.ShouldSerializeValue(SelectedObject);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void UpdateHelp()
        {
            FluentPropertyGridRow row = RowAt(_selected);
            if (row == null || row.Descriptor == null)
            {
                SetValue(HelpTitlePropertyKey, string.Empty);
                SetValue(HelpDescriptionPropertyKey, string.Empty);
                return;
            }

            string title = row.Descriptor.DisplayName;
            if (!string.IsNullOrEmpty(row.CategoryName) && SortMode != FluentPropertyGridSortMode.Alphabetical)
            {
                title = row.CategoryName + " | " + title;
            }

            SetValue(HelpTitlePropertyKey, title);
            SetValue(HelpDescriptionPropertyKey, row.DescriptionText ?? string.Empty);
        }

        private void Toggle(string category)
        {
            if (_collapsed.Contains(category))
            {
                _collapsed.Remove(category);
            }
            else
            {
                _collapsed.Add(category);
            }

            Rebuild();
        }

        private void Step(int delta)
        {
            if (_rows.Count == 0)
            {
                return;
            }

            int next = _selected + delta;
            int index = next < 0 ? 0 : (next >= _rows.Count ? _rows.Count - 1 : next);
            SelectIndex(index);
            EnsureVisible(index);
        }

        private void CollapseSelected()
        {
            FluentPropertyGridRow row = RowAt(_selected);
            if (row != null && !row.IsHeader)
            {
                _collapsed.Add(row.Title);
                Rebuild();
            }
        }

        private void ExpandSelected()
        {
            FluentPropertyGridRow row = RowAt(_selected);
            if (row != null && row.IsHeader && _collapsed.Contains(row.Title))
            {
                _collapsed.Remove(row.Title);
                Rebuild();
            }
        }

        private void ToggleSelected()
        {
            FluentPropertyGridRow row = RowAt(_selected);
            if (row == null)
            {
                return;
            }

            if (row.IsHeader)
            {
                Toggle(row.Title);
                return;
            }

            if (row.Descriptor != null && row.Descriptor.PropertyType == typeof(bool) && CanEdit(row.Descriptor))
            {
                ToggleBool(row);
            }
        }

        /// <summary>直接取反 bool 属性（蓝本点名字列 / Space 的 <c>Write(!current)</c>）；
        /// 写入失败时打开该行编辑器，让红闪反馈有处安放。</summary>
        private void ToggleBool(FluentPropertyGridRow row)
        {
            object current = ReadValue(row.Descriptor);
            if (current is bool)
            {
                if (!Write(row.Descriptor, !(bool)current))
                {
                    BeginEdit(row);
                }
            }
        }

        private void SelectIndex(int index)
        {
            FluentPropertyGridRow old = RowAt(_selected);
            if (old != null && index != _selected)
            {
                old.IsSelected = false;
            }

            _selected = index;
            FluentPropertyGridRow next = RowAt(index);
            if (next != null)
            {
                next.IsSelected = true;
            }

            UpdateHelp();
        }

        private void EnsureVisible(int index)
        {
            if (_items == null || index < 0 || index >= _rows.Count)
            {
                return;
            }

            _items.UpdateLayout();
            FrameworkElement container = _items.ItemContainerGenerator.ContainerFromIndex(index) as FrameworkElement;
            if (container != null)
            {
                container.BringIntoView();
            }
        }

        private bool CanEdit(PropertyDescriptor descriptor)
        {
            return !IsReadOnly && descriptor != null && !descriptor.IsReadOnly;
        }

        /// <summary>在值列宿主里挂出与属性类型匹配的编辑器（蓝本 <c>BeginEdit / CreateEditor / LoadEditor</c>）。</summary>
        private void BeginEdit(FluentPropertyGridRow row)
        {
            if (row == null || row.IsHeader || row.Descriptor == null || !CanEdit(row.Descriptor))
            {
                return;
            }

            if (ReferenceEquals(_editingRow, row))
            {
                return;
            }

            EndEdit(true, true);

            FrameworkElement editor = CreateEditor(row.Descriptor);
            ContentControl host = FindEditorHost(row);
            if (editor == null || host == null)
            {
                return;
            }

            _editingRow = row;
            _editingDescriptor = row.Descriptor;
            _editor = editor;
            _editorHost = host;

            host.Content = editor;
            row.IsEditing = true;
            LoadEditor(editor, row.Descriptor);
            // 提交类事件必须在灌值之后再挂，否则「读当前值」会被当成一次编辑立刻关闭编辑器（蓝本 LoadEditor 同款注意事项）
            AttachEditorHandlers(editor);
            editor.Focus();
        }

        private FrameworkElement CreateEditor(PropertyDescriptor descriptor)
        {
            Type type = descriptor.PropertyType;
            FrameworkElement editor;

            if (type == typeof(bool))
            {
                FluentCheckBox check = new FluentCheckBox();
                check.Content = string.Empty;
                editor = check;
            }
            else if (type.IsEnum)
            {
                FluentComboBox combo = new FluentComboBox();
                foreach (string name in Enum.GetNames(type))
                {
                    combo.Items.Add(name);
                }

                editor = combo;
            }
            else if (type == typeof(DateTime))
            {
                FluentDatePicker picker = new FluentDatePicker();
                editor = picker;
            }
            else if (type == typeof(TimeSpan))
            {
                FluentTimePicker picker = new FluentTimePicker();
                editor = picker;
            }
            else if (IsNumeric(type))
            {
                FluentNumberBox number = new FluentNumberBox();
                editor = number;
            }
            else if (descriptor.Converter.CanConvertFrom(typeof(string)))
            {
                FluentTextBox box = new FluentTextBox();
                editor = box;
            }
            else
            {
                return null;
            }

            // 行高 23 容不下令牌默认 32 的控件高度，编辑器压到与蓝本一致的「行高减 2」
            editor.SetValue(FrameworkElement.HeightProperty, Math.Max(18, PropertyRowHeight - 2));
            editor.SetValue(FrameworkElement.MinHeightProperty, 0.0);
            editor.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            return editor;
        }

        /// <summary>灌值完成后挂编辑器的提交 / 取消 / 失焦事件（与 <see cref="DetachEditorHandlers"/> 成对）。</summary>
        private void AttachEditorHandlers(FrameworkElement editor)
        {
            FluentCheckBox check = editor as FluentCheckBox;
            if (check != null)
            {
                check.Click += OnEditorCheckCommit;
                return;
            }

            FluentComboBox combo = editor as FluentComboBox;
            if (combo != null)
            {
                combo.SelectionChanged += OnEditorComboCommit;
                combo.LostFocus += OnEditorLostFocus;
                return;
            }

            FluentDatePicker date = editor as FluentDatePicker;
            if (date != null)
            {
                date.DateSelected += OnEditorPickerCommit;
                date.LostFocus += OnEditorLostFocus;
                return;
            }

            FluentTimePicker time = editor as FluentTimePicker;
            if (time != null)
            {
                time.TimeSelected += OnEditorPickerCommit;
                time.LostFocus += OnEditorLostFocus;
                return;
            }

            TextBox box = editor as TextBox;
            if (box != null)
            {
                box.PreviewKeyDown += OnEditorPreviewKeyDown;
                box.LostFocus += OnEditorLostFocus;
            }
        }

        private static bool IsNumeric(Type type)
        {
            return type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
                || type == typeof(uint) || type == typeof(ulong) || type == typeof(ushort) || type == typeof(sbyte)
                || type == typeof(double) || type == typeof(float) || type == typeof(decimal);
        }

        /// <summary>把当前值灌进编辑器；事件都在加载值之后才挂（CreateEditor 里挂的是提交类事件，
        /// 这里的赋值只动值本身，枚举下拉的下标赋值不会触发写回路径）。对应蓝本 <c>LoadEditor</c> 的注意事项。</summary>
        private void LoadEditor(FrameworkElement editor, PropertyDescriptor descriptor)
        {
            object value = ReadValue(descriptor);

            FluentCheckBox check = editor as FluentCheckBox;
            if (check != null)
            {
                check.IsChecked = value is bool && (bool)value;
                return;
            }

            FluentComboBox combo = editor as FluentComboBox;
            if (combo != null)
            {
                if (value != null)
                {
                    combo.SelectedIndex = Array.IndexOf(Enum.GetNames(value.GetType()), value.ToString());
                }

                return;
            }

            FluentDatePicker date = editor as FluentDatePicker;
            if (date != null)
            {
                if (value is DateTime)
                {
                    date.SelectedDate = (DateTime)value;
                }

                return;
            }

            FluentTimePicker time = editor as FluentTimePicker;
            if (time != null)
            {
                if (value is TimeSpan)
                {
                    time.SelectedTime = (TimeSpan)value;
                }

                return;
            }

            FluentNumberBox number = editor as FluentNumberBox;
            if (number != null)
            {
                try
                {
                    number.Value = value == null ? 0d : Convert.ToDouble(value, CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    number.Value = 0d;
                }

                number.SelectAll();
                return;
            }

            FluentTextBox box = editor as FluentTextBox;
            if (box != null)
            {
                try
                {
                    box.Text = value == null ? string.Empty : descriptor.Converter.ConvertToString(value);
                }
                catch (Exception)
                {
                    box.Text = value == null ? string.Empty : value.ToString();
                }

                box.SelectAll();
            }
        }

        /// <summary>把编辑器内容解析回属性值并写回；解析或写入失败返回 false 让编辑器保留（蓝本
        /// <c>CommitEditor</c> + <c>InvalidEdit</c> 全选重试的语义，这里补成可见的红闪且不让半途关闭）。</summary>
        private bool CommitEditor(FrameworkElement editor, PropertyDescriptor descriptor)
        {
            if (editor == null || descriptor == null)
            {
                return true;
            }

            object next;

            FluentCheckBox check = editor as FluentCheckBox;
            if (check != null)
            {
                return Write(descriptor, check.IsChecked == true);
            }

            FluentComboBox combo = editor as FluentComboBox;
            if (combo != null)
            {
                if (combo.SelectedIndex < 0)
                {
                    // 没选任何项：蓝本直接返回不写值，编辑器照常关闭
                    return true;
                }

                try
                {
                    next = Enum.Parse(descriptor.PropertyType,
                        Convert.ToString(combo.Items[combo.SelectedIndex], CultureInfo.InvariantCulture));
                }
                catch (Exception)
                {
                    return true;
                }

                return Write(descriptor, next);
            }

            FluentDatePicker date = editor as FluentDatePicker;
            if (date != null)
            {
                return Write(descriptor, date.SelectedDate);
            }

            FluentTimePicker time = editor as FluentTimePicker;
            if (time != null)
            {
                return Write(descriptor, time.SelectedTime);
            }

            FluentNumberBox number = editor as FluentNumberBox;
            if (number != null)
            {
                try
                {
                    next = Convert.ChangeType(number.Value, descriptor.PropertyType, CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    InvalidEdit(number);
                    return false;
                }

                return Write(descriptor, next);
            }

            FluentTextBox box = editor as FluentTextBox;
            if (box != null)
            {
                try
                {
                    next = descriptor.Converter.ConvertFromInvariantString(box.Text);
                }
                catch (Exception)
                {
                    InvalidEdit(box);
                    return false;
                }

                return Write(descriptor, next);
            }

            return true;
        }

        /// <summary>写回目标对象：setter 抛异常不崩溃、保留旧值并闪红描边（返回 false，编辑器保留）；
        /// 成功后刷新行与帮助区并抛事件（蓝本 <c>Write</c> 的语义，异常反馈按移植要求补成可见）。</summary>
        private bool Write(PropertyDescriptor descriptor, object value)
        {
            object previous;
            try
            {
                previous = descriptor.GetValue(SelectedObject);
                descriptor.SetValue(SelectedObject, value);
            }
            catch (Exception)
            {
                FlashInvalid(_editor);
                return false;
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                if (ReferenceEquals(_rows[i].Descriptor, descriptor))
                {
                    RefreshRow(_rows[i]);
                    break;
                }
            }

            UpdateHelp();

            EventHandler<FluentPropertyGridValueChangedEventArgs> handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new FluentPropertyGridValueChangedEventArgs(descriptor.DisplayName, previous, value));
            }

            return true;
        }

        /// <summary>文本解析失败：保留编辑器并全选重选（蓝本 <c>InvalidEdit</c>），另加一次红闪提示。</summary>
        private void InvalidEdit(FrameworkElement editor)
        {
            TextBox box = editor as TextBox;
            if (box != null)
            {
                box.SelectAll();
            }

            FlashInvalid(editor);
        }

        private void FlashInvalid(FrameworkElement editor)
        {
            Control control = editor as Control;
            if (control == null)
            {
                return;
            }

            control.SetValue(Control.BorderBrushProperty, ApplicationThemeManager.Palette.SystemFillCriticalBrush);
            _invalidEditor = control;

            if (_invalidTimer == null)
            {
                _invalidTimer = new DispatcherTimer();
                _invalidTimer.Interval = InvalidFlashDuration;
                _invalidTimer.Tick += delegate
                {
                    _invalidTimer.Stop();
                    if (_invalidEditor != null)
                    {
                        _invalidEditor.ClearValue(Control.BorderBrushProperty);
                        _invalidEditor = null;
                    }
                };
            }

            _invalidTimer.Stop();
            _invalidTimer.Start();
        }

        /// <summary>在行容器里找值列的编辑器宿主（模板部件 <c>PART_EditorHost</c>）。</summary>
        private ContentControl FindEditorHost(FluentPropertyGridRow row)
        {
            if (_items == null)
            {
                return null;
            }

            _items.UpdateLayout();
            DependencyObject container = _items.ItemContainerGenerator.ContainerFromItem(row);
            return container == null ? null : FindDescendant<ContentControl>(container, PartEditorHost);
        }

        /// <summary>命中的可视元素是否落在给定行的编辑器之内（编辑器自身算在内）。</summary>
        private bool IsInsideEditor(DependencyObject source, FluentPropertyGridRow row)
        {
            ContentControl host = FindEditorHost(row);
            if (host == null || source == null)
            {
                return false;
            }

            DependencyObject node = source;
            while (node != null)
            {
                if (ReferenceEquals(node, host))
                {
                    return true;
                }

                node = VisualTreeHelper.GetParent(node);
            }

            return false;
        }

        private static T FindDescendant<T>(DependencyObject root, string name) where T : FrameworkElement
        {
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                T typed = child as T;
                if (typed != null && typed.Name == name)
                {
                    return typed;
                }

                T nested = FindDescendant<T>(child, name);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static T FindAncestor<T>(DependencyObject start) where T : DependencyObject
        {
            DependencyObject node = start;
            while (node != null)
            {
                T match = node as T;
                if (match != null)
                {
                    return match;
                }

                node = VisualTreeHelper.GetParent(node);
            }

            return null;
        }

        /// <summary>关闭编辑器并尝试提交；提交不合法时编辑器保留（对应蓝本 Enter / 失焦提交 + <c>InvalidEdit</c>）。</summary>
        private void EndEdit(bool commit)
        {
            EndEdit(commit, false);
        }

        /// <summary>关闭编辑器；<paramref name="force"/> 为真时即便提交不合法也强制收尾
        /// （换对象、换模式、拖分隔条、点其它行等蓝本会直接销毁宿主编辑器的场景）。</summary>
        private void EndEdit(bool commit, bool force)
        {
            if (_editor == null)
            {
                return;
            }

            FrameworkElement dying = _editor;
            ContentControl host = _editorHost;
            FluentPropertyGridRow row = _editingRow;
            PropertyDescriptor descriptor = _editingDescriptor;

            if (commit)
            {
                // 提交时编辑器仍挂在树上，供 InvalidEdit 全选重试 / 闪红
                if (!CommitEditor(dying, descriptor) && !force)
                {
                    return;
                }
            }

            _editor = null;
            _editorHost = null;
            _editingRow = null;
            _editingDescriptor = null;

            if (row != null)
            {
                row.IsEditing = false;
            }

            DetachEditorHandlers(dying);
            if (host != null)
            {
                host.Content = null;
            }
        }

        private void DetachEditorHandlers(FrameworkElement editor)
        {
            FluentCheckBox check = editor as FluentCheckBox;
            if (check != null)
            {
                check.Click -= OnEditorCheckCommit;
                return;
            }

            FluentComboBox combo = editor as FluentComboBox;
            if (combo != null)
            {
                combo.SelectionChanged -= OnEditorComboCommit;
                combo.LostFocus -= OnEditorLostFocus;
                return;
            }

            FluentPickerBase picker = editor as FluentPickerBase;
            if (picker != null)
            {
                FluentDatePicker date = picker as FluentDatePicker;
                if (date != null)
                {
                    date.DateSelected -= OnEditorPickerCommit;
                }

                FluentTimePicker time = picker as FluentTimePicker;
                if (time != null)
                {
                    time.TimeSelected -= OnEditorPickerCommit;
                }

                picker.LostFocus -= OnEditorLostFocus;
                return;
            }

            TextBox box = editor as TextBox;
            if (box != null)
            {
                box.PreviewKeyDown -= OnEditorPreviewKeyDown;
                box.LostFocus -= OnEditorLostFocus;
            }
        }

        private void OnEditorPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                EndEdit(true);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                EndEdit(false);
                e.Handled = true;
            }
        }

        private void OnEditorLostFocus(object sender, RoutedEventArgs e)
        {
            FluentComboBox combo = sender as FluentComboBox;
            if (combo != null && combo.IsDropDownOpen)
            {
                // 下拉浮层在独立窗口里，选择过程中焦点会短暂离开编辑器本体（蓝本 DroppedDown 判断的 WPF 版）
                return;
            }

            FluentPickerBase picker = sender as FluentPickerBase;
            if (picker != null && picker.IsDropDownOpen)
            {
                return;
            }

            EndEdit(true);
        }

        private void OnEditorCheckCommit(object sender, RoutedEventArgs e)
        {
            // 勾选即提交：与蓝本一致走派发，避免在控件自身事件里拆自己的台
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (ReferenceEquals(_editor, sender))
                {
                    EndEdit(true);
                }
            }), DispatcherPriority.Background);
        }

        private void OnEditorComboCommit(object sender, SelectionChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (ReferenceEquals(_editor, sender))
                {
                    EndEdit(true);
                }
            }), DispatcherPriority.Background);
        }

        private void OnEditorPickerCommit(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (ReferenceEquals(_editor, sender))
                {
                    EndEdit(true);
                }
            }), DispatcherPriority.Background);
        }

        private void OnSplitterDragDelta(object sender, DragDeltaEventArgs e)
        {
            double width = ActualWidth > 0 ? ActualWidth : 1;
            double target = LabelPixelWidth + e.HorizontalChange;
            int percent = (int)Math.Round(target * 100.0 / width);
            SplitterPercent = Math.Max(MinSplitterPercent, Math.Min(MaxSplitterPercent, percent));
            e.Handled = true;
        }

        private void SyncToolbarButtons()
        {
            if (_categorizedButton != null)
            {
                _categorizedButton.IsChecked = SortMode == FluentPropertyGridSortMode.Categorized;
            }

            if (_alphabeticalButton != null)
            {
                _alphabeticalButton.IsChecked = SortMode == FluentPropertyGridSortMode.Alphabetical;
            }
        }

        private static void OnSelectedObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPropertyGrid grid = (FluentPropertyGrid)d;
            grid.EndEdit(false);
            grid._selected = -1;
            grid.Rebuild();
        }

        private static void OnSortModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPropertyGrid grid = (FluentPropertyGrid)d;
            grid.SyncToolbarButtons();
            grid.Rebuild();
        }

        private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPropertyGrid grid = (FluentPropertyGrid)d;
            grid.EndEdit(false);
            grid.UpdateReadOnlyStates();
        }

        private static void OnSplitterPercentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPropertyGrid grid = (FluentPropertyGrid)d;
            grid.EndEdit(true, true);
            grid.UpdateMetrics();
        }

        private static object CoerceSplitterPercent(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(MinSplitterPercent, Math.Min(MaxSplitterPercent, value));
        }
    }
}
