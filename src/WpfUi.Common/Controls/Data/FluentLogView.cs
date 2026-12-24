using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 自绘日志视图：一行一条 <see cref="FluentLogEntry"/>，级别徽标 + 时间戳 + 来源 + 消息，
    /// 支持级别筛选、关键字搜索、自动跟随底部、条数上限环形裁剪、复制与导出。
    /// <para>
    /// 行不用 <see cref="ItemsControl"/> 生成容器：日志控件的常态是几千到十万条常驻，
    /// 每行一个可视元素会把布局与虚拟化成本全压给 WPF，而这里每行只有四段文字。
    /// 因此只画视口内那几十行——滚动、滚轮、触摸惯性交给模板里的
    /// <see cref="FluentScrollViewer"/>（内部件 <see cref="LogRowSurface"/> 负责报总高度），
    /// 行号、悬停、选中、拖选、键盘导航全部自绘自管。
    /// </para>
    /// <para>
    /// 单行等高、超宽省略号，不做横向滚动也不折行：日志列宽稳定才好扫读，长文本靠悬停看全文，
    /// 靠 <see cref="CopyVisibleToClipboard"/> 与 <see cref="ExportTo(string)"/> 整段取走。
    /// </para>
    /// <para>蓝本 WinformUi 没有对应控件，属本库补充。</para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Entries")]
    [DefaultEvent("EntryActivated")]
    [TemplatePart(Name = "PART_Scroll", Type = typeof(ScrollViewer))]
    [TemplatePart(Name = "PART_Toolbar", Type = typeof(FrameworkElement))]
    [TemplatePart(Name = "PART_LevelHost", Type = typeof(Panel))]
    [TemplatePart(Name = "PART_Search", Type = typeof(TextBox))]
    [TemplatePart(Name = "PART_AutoScroll", Type = typeof(ToggleButton))]
    [TemplatePart(Name = "PART_Copy", Type = typeof(ButtonBase))]
    [TemplatePart(Name = "PART_Clear", Type = typeof(ButtonBase))]
    [TemplatePart(Name = "PART_Status", Type = typeof(TextBlock))]
    [TemplatePart(Name = "PART_Unread", Type = typeof(ButtonBase))]
    [Description("Fluent 日志视图：级别筛选、关键字搜索、自动跟随底部、上限裁剪、复制与导出，全部自绘。")]
    public class FluentLogView : Control
    {
        /// <summary>滚动宿主的模板部件名。</summary>
        public const string PartScroll = "PART_Scroll";

        /// <summary>工具条容器的模板部件名。</summary>
        public const string PartToolbar = "PART_Toolbar";

        /// <summary>级别筛选按钮带的模板部件名。</summary>
        public const string PartLevelHost = "PART_LevelHost";

        /// <summary>搜索框的模板部件名。</summary>
        public const string PartSearch = "PART_Search";

        /// <summary>自动跟随开关的模板部件名。</summary>
        public const string PartAutoScroll = "PART_AutoScroll";

        /// <summary>复制按钮的模板部件名。</summary>
        public const string PartCopy = "PART_Copy";

        /// <summary>清空按钮的模板部件名。</summary>
        public const string PartClear = "PART_Clear";

        /// <summary>计数状态文字的模板部件名。</summary>
        public const string PartStatus = "PART_Status";

        /// <summary>「N 条新日志」跳转按钮的模板部件名。</summary>
        public const string PartUnread = "PART_Unread";

        /// <summary>默认行高（DIP）。</summary>
        public const double DefaultRowHeight = 24;

        private const double ColumnGap = 8;
        private const double BadgePadX = 5;
        private const double PillWidth = 3;
        private const double BottomEpsilon = 1.5;

        private readonly List<FluentLogEntry> _all = new List<FluentLogEntry>();
        private readonly List<FluentLogEntry> _rows = new List<FluentLogEntry>();
        private readonly List<int> _rowAllIndex = new List<int>();
        private readonly SortedSet<int> _selected = new SortedSet<int>();

        private LogRowSurface _surface;
        private ScrollViewer _scroll;
        private Panel _levelHost;
        private TextBox _searchBox;
        private ToggleButton _autoToggle;
        private ButtonBase _copyButton;
        private ButtonBase _clearButton;
        private ButtonBase _unreadButton;
        private TextBlock _statusText;
        private FrameworkElement _toolbar;

        private INotifyCollectionChanged _watched;
        private int _anchor = -1;
        private int _focus = -1;
        private int _hover = -1;
        private int _trimmed;
        private int _publishedCount = -1;
        private int _publishedSingle = -2;
        private bool _trimming;
        private bool _followingQueued;
        private bool _holdQueued;
        private double _holdOffset;
        private bool _syncingToolbar;
        private bool _keyboardFocus;
        private bool _metricsDirty = true;

        private double _textSize;
        private double _numberWidth;
        private double _badgeWidth;
        private double _timeWidth;
        private double _sourceWidth;
        private FontFamily _uiFamily;
        private FontFamily _monoFamily = FluentTypography.Text;

        static FluentLogView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentLogView), new FrameworkPropertyMetadata(typeof(FluentLogView)));
            FocusableProperty.OverrideMetadata(typeof(FluentLogView), new FrameworkPropertyMetadata(true));
        }

        /// <summary>造一个空日志视图。</summary>
        public FluentLogView()
        {
            // 焦点框自绘（PaintRow 里那圈），本地空值挡住宿主样式塞进来的 WPF 默认虚线框
            FocusVisualStyle = null;
            ApplicationThemeManager.EnsureInstalled(this);
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>要显示的条目集合。绑宿主自己的集合时控件订阅变更通知，不复制快照。</summary>
        [Category("Fluent UI")]
        [Description("日志条目集合（IEnumerable&lt;FluentLogEntry&gt;）；绑定可变集合时，追加与上限裁剪都会回写到集合。")]
        public static readonly DependencyProperty EntriesProperty = DependencyProperty.Register(
            "Entries",
            typeof(IEnumerable),
            typeof(FluentLogView),
            new PropertyMetadata(null, OnEntriesChanged));

        public IEnumerable Entries
        {
            get { return (IEnumerable)GetValue(EntriesProperty); }
            set { SetValue(EntriesProperty, value); }
        }

        /// <summary>显示哪些级别。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentLogLevels.All)]
        [Description("级别筛选（位标志）。工具条上那六个按钮改的就是它。")]
        public static readonly DependencyProperty VisibleLevelsProperty = DependencyProperty.Register(
            "VisibleLevels",
            typeof(FluentLogLevels),
            typeof(FluentLogView),
            new PropertyMetadata(FluentLogLevels.All, OnFilterChanged));

        public FluentLogLevels VisibleLevels
        {
            get { return (FluentLogLevels)GetValue(VisibleLevelsProperty); }
            set { SetValue(VisibleLevelsProperty, value); }
        }

        /// <summary>关键字；空串表示不按文本筛。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("搜索文本，忽略大小写。")]
        public static readonly DependencyProperty SearchTextProperty = DependencyProperty.Register(
            "SearchText",
            typeof(string),
            typeof(FluentLogView),
            new PropertyMetadata(string.Empty, OnFilterChanged));

        public string SearchText
        {
            get { return (string)GetValue(SearchTextProperty); }
            set { SetValue(SearchTextProperty, value); }
        }

        /// <summary>关键字在哪些字段里找。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentLogSearchFields.All)]
        [Description("搜索范围：消息、来源或两者。")]
        public static readonly DependencyProperty SearchInProperty = DependencyProperty.Register(
            "SearchIn",
            typeof(FluentLogSearchFields),
            typeof(FluentLogView),
            new PropertyMetadata(FluentLogSearchFields.All, OnFilterChanged));

        public FluentLogSearchFields SearchIn
        {
            get { return (FluentLogSearchFields)GetValue(SearchInProperty); }
            set { SetValue(SearchInProperty, value); }
        }

        /// <summary>是否始终跟随最新一条。用户往上滚会自动脱离，滚回底部会自动重新咬住。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("自动跟随底部。")]
        public static readonly DependencyProperty IsAutoScrollProperty = DependencyProperty.Register(
            "IsAutoScroll",
            typeof(bool),
            typeof(FluentLogView),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsAutoScrollChanged));

        public bool IsAutoScroll
        {
            get { return (bool)GetValue(IsAutoScrollProperty); }
            set { SetValue(IsAutoScrollProperty, value); }
        }

        /// <summary>常驻条数上限，超了从最早一条开始丢。</summary>
        [Category("Fluent UI")]
        [DefaultValue(5000)]
        [Description("条目上限，超出后先进先出裁剪。")]
        public static readonly DependencyProperty MaxEntriesProperty = DependencyProperty.Register(
            "MaxEntries",
            typeof(int),
            typeof(FluentLogView),
            new PropertyMetadata(5000, OnMaxEntriesChanged, CoerceAtLeastOne));

        public int MaxEntries
        {
            get { return (int)GetValue(MaxEntriesProperty); }
            set { SetValue(MaxEntriesProperty, value); }
        }

        /// <summary>单行高度（DIP），夹在 14 到 64。行等高手绘与虚拟化才成立。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultRowHeight)]
        [Description("行高。")]
        public static readonly DependencyProperty RowHeightProperty = DependencyProperty.Register(
            "RowHeight",
            typeof(double),
            typeof(FluentLogView),
            new PropertyMetadata(DefaultRowHeight, OnRowHeightChanged, CoerceRowHeight));

        public double RowHeight
        {
            get { return (double)GetValue(RowHeightProperty); }
            set { SetValue(RowHeightProperty, value); }
        }

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentLogView),
            new PropertyMetadata(new CornerRadius(4)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>画级别徽标（TRC / DBG / INF / WRN / ERR / FTL）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示级别徽标。")]
        public static readonly DependencyProperty ShowLevelBadgeProperty = DependencyProperty.Register(
            "ShowLevelBadge",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(true, OnLayoutOptionChanged));

        public bool ShowLevelBadge
        {
            get { return (bool)GetValue(ShowLevelBadgeProperty); }
            set { SetValue(ShowLevelBadgeProperty, value); }
        }

        /// <summary>画时间戳列。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示时间戳。")]
        public static readonly DependencyProperty ShowTimestampProperty = DependencyProperty.Register(
            "ShowTimestamp",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(true, OnLayoutOptionChanged));

        public bool ShowTimestamp
        {
            get { return (bool)GetValue(ShowTimestampProperty); }
            set { SetValue(ShowTimestampProperty, value); }
        }

        /// <summary>时间戳格式串。</summary>
        [Category("Fluent UI")]
        [DefaultValue("HH:mm:ss.fff")]
        [Localizable(false)]
        [Description("时间戳的日期格式串。")]
        public static readonly DependencyProperty TimestampFormatProperty = DependencyProperty.Register(
            "TimestampFormat",
            typeof(string),
            typeof(FluentLogView),
            new PropertyMetadata("HH:mm:ss.fff", OnLayoutOptionChanged));

        public string TimestampFormat
        {
            get { return (string)GetValue(TimestampFormatProperty); }
            set { SetValue(TimestampFormatProperty, value); }
        }

        /// <summary>画来源列。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示来源列。")]
        public static readonly DependencyProperty ShowSourceProperty = DependencyProperty.Register(
            "ShowSource",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(true, OnLayoutOptionChanged));

        public bool ShowSource
        {
            get { return (bool)GetValue(ShowSourceProperty); }
            set { SetValue(ShowSourceProperty, value); }
        }

        /// <summary>来源列宽（DIP），0 到 4096，非有限值夹到 0。</summary>
        [Category("Fluent UI")]
        [DefaultValue(120.0)]
        [Description("来源列宽。")]
        public static readonly DependencyProperty SourceColumnWidthProperty = DependencyProperty.Register(
            "SourceColumnWidth",
            typeof(double),
            typeof(FluentLogView),
            new PropertyMetadata(120.0, OnLayoutOptionChanged, CoerceColumnWidth));

        public double SourceColumnWidth
        {
            get { return (double)GetValue(SourceColumnWidthProperty); }
            set { SetValue(SourceColumnWidthProperty, value); }
        }

        /// <summary>最左边画一列全局行号（被裁掉的不占号，序号连续）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("是否显示行号。")]
        public static readonly DependencyProperty ShowRowNumbersProperty = DependencyProperty.Register(
            "ShowRowNumbers",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(false, OnLayoutOptionChanged));

        public bool ShowRowNumbers
        {
            get { return (bool)GetValue(ShowRowNumbersProperty); }
            set { SetValue(ShowRowNumbersProperty, value); }
        }

        /// <summary>消息列用等宽字族（行号、时间戳与徽标本来就是等宽）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("消息列用等宽字体。")]
        public static readonly DependencyProperty MonospaceProperty = DependencyProperty.Register(
            "Monospace",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(true, OnLayoutOptionChanged));

        public bool Monospace
        {
            get { return (bool)GetValue(MonospaceProperty); }
            set { SetValue(MonospaceProperty, value); }
        }

        /// <summary>消息文字跟着级别着色。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("消息文字按级别着色。")]
        public static readonly DependencyProperty ColorizeMessageProperty = DependencyProperty.Register(
            "ColorizeMessage",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(true, OnPaintOptionChanged));

        public bool ColorizeMessage
        {
            get { return (bool)GetValue(ColorizeMessageProperty); }
            set { SetValue(ColorizeMessageProperty, value); }
        }

        /// <summary>奇偶行交替底色。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("隔行底色。默认不开，级别配色已经够区分。")]
        public static readonly DependencyProperty AlternatingRowsProperty = DependencyProperty.Register(
            "AlternatingRows",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(false, OnPaintOptionChanged));

        public bool AlternatingRows
        {
            get { return (bool)GetValue(AlternatingRowsProperty); }
            set { SetValue(AlternatingRowsProperty, value); }
        }

        /// <summary>内置工具条（搜索、级别筛选、跟随、复制、清空、计数）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示内置工具条。宿主换模板时可关掉。")]
        public static readonly DependencyProperty ShowToolbarProperty = DependencyProperty.Register(
            "ShowToolbar",
            typeof(bool),
            typeof(FluentLogView),
            new PropertyMetadata(true, OnShowToolbarChanged));

        public bool ShowToolbar
        {
            get { return (bool)GetValue(ShowToolbarProperty); }
            set { SetValue(ShowToolbarProperty, value); }
        }

        /// <summary>没有可显示条目时的占位文字，留空走 <c>UiText</c> 的 <c>LogEmpty</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("空态提示文字。")]
        public static readonly DependencyProperty EmptyMessageProperty = DependencyProperty.Register(
            "EmptyMessage",
            typeof(string),
            typeof(FluentLogView),
            new PropertyMetadata(string.Empty, OnPaintOptionChanged));

        public string EmptyMessage
        {
            get { return (string)GetValue(EmptyMessageProperty); }
            set { SetValue(EmptyMessageProperty, value); }
        }

        private static readonly DependencyPropertyKey VisibleCountPropertyKey = DependencyProperty.RegisterReadOnly(
            "VisibleCount", typeof(int), typeof(FluentLogView), new PropertyMetadata(0));

        /// <summary>筛选后实际显示的行数。</summary>
        public static readonly DependencyProperty VisibleCountProperty = VisibleCountPropertyKey.DependencyProperty;

        public int VisibleCount
        {
            get { return (int)GetValue(VisibleCountProperty); }
        }

        private static readonly DependencyPropertyKey TotalCountPropertyKey = DependencyProperty.RegisterReadOnly(
            "TotalCount", typeof(int), typeof(FluentLogView), new PropertyMetadata(0));

        /// <summary>常驻条目数（不含被裁掉的）。</summary>
        public static readonly DependencyProperty TotalCountProperty = TotalCountPropertyKey.DependencyProperty;

        public int TotalCount
        {
            get { return (int)GetValue(TotalCountProperty); }
        }

        private static readonly DependencyPropertyKey UnreadCountPropertyKey = DependencyProperty.RegisterReadOnly(
            "UnreadCount", typeof(int), typeof(FluentLogView), new PropertyMetadata(0));

        /// <summary>脱离底部之后新到的条数。</summary>
        public static readonly DependencyProperty UnreadCountProperty = UnreadCountPropertyKey.DependencyProperty;

        public int UnreadCount
        {
            get { return (int)GetValue(UnreadCountProperty); }
        }

        private static readonly DependencyPropertyKey TrimmedCountPropertyKey = DependencyProperty.RegisterReadOnly(
            "TrimmedCount", typeof(int), typeof(FluentLogView), new PropertyMetadata(0));

        /// <summary>从建好到现在被上限裁掉的条数，只增不减。</summary>
        public static readonly DependencyProperty TrimmedCountProperty = TrimmedCountPropertyKey.DependencyProperty;

        public int TrimmedCount
        {
            get { return (int)GetValue(TrimmedCountProperty); }
        }

        private static readonly DependencyPropertyKey SelectedIndexPropertyKey = DependencyProperty.RegisterReadOnly(
            "SelectedIndex", typeof(int), typeof(FluentLogView), new PropertyMetadata(-1));

        /// <summary>单选时那一行的下标（按显示行算）；多选或没有选中都是 -1。</summary>
        public static readonly DependencyProperty SelectedIndexProperty = SelectedIndexPropertyKey.DependencyProperty;

        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
        }

        private static readonly DependencyPropertyKey SelectedItemPropertyKey = DependencyProperty.RegisterReadOnly(
            "SelectedItem", typeof(FluentLogEntry), typeof(FluentLogView), new PropertyMetadata(null));

        /// <summary><see cref="SelectedIndex"/> 对应的那条。</summary>
        public static readonly DependencyProperty SelectedItemProperty = SelectedItemPropertyKey.DependencyProperty;

        public FluentLogEntry SelectedItem
        {
            get { return (FluentLogEntry)GetValue(SelectedItemProperty); }
        }

        /// <summary>当前选中的行下标（可见行序），按序展开，供复制与批量处理用。</summary>
        public IList<int> SelectedIndexes
        {
            get { return new List<int>(_selected); }
        }

        /// <summary>选中行变化后广播。</summary>
        public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
            "SelectionChanged", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(FluentLogView));

        [Category("Behavior")]
        [Description("选中行集合变化。")]
        public event RoutedEventHandler SelectionChanged
        {
            add { AddHandler(SelectionChangedEvent, value); }
            remove { RemoveHandler(SelectionChangedEvent, value); }
        }

        /// <summary>条目进视图后广播，被筛掉的也播（宿主可用来做计数与告警联动）。</summary>
        public static readonly RoutedEvent EntryAddedEvent = EventManager.RegisterRoutedEvent(
            "EntryAdded", RoutingStrategy.Bubble, typeof(FluentLogEntryEventHandler), typeof(FluentLogView));

        [Category("Behavior")]
        [Description("一条日志进入视图。")]
        public event FluentLogEntryEventHandler EntryAdded
        {
            add { AddHandler(EntryAddedEvent, value); }
            remove { RemoveHandler(EntryAddedEvent, value); }
        }

        /// <summary>双击某行或在该行上按 Enter 时广播。</summary>
        public static readonly RoutedEvent EntryActivatedEvent = EventManager.RegisterRoutedEvent(
            "EntryActivated", RoutingStrategy.Bubble, typeof(FluentLogEntryEventHandler), typeof(FluentLogView));

        [Category("Behavior")]
        [Description("双击条目，或在条目上按回车。")]
        public event FluentLogEntryEventHandler EntryActivated
        {
            add { AddHandler(EntryActivatedEvent, value); }
            remove { RemoveHandler(EntryActivatedEvent, value); }
        }

        /// <summary>因上限裁掉条目后广播，参数带这次裁掉的条数。</summary>
        public static readonly RoutedEvent EntriesTrimmedEvent = EventManager.RegisterRoutedEvent(
            "EntriesTrimmed", RoutingStrategy.Bubble, typeof(EventHandler<FluentLogTrimmedEventArgs>), typeof(FluentLogView));

        [Category("Behavior")]
        [Description("上限裁剪掉了若干条最早的日志。")]
        public event EventHandler<FluentLogTrimmedEventArgs> EntriesTrimmed
        {
            add { AddHandler(EntriesTrimmedEvent, value); }
            remove { RemoveHandler(EntriesTrimmedEvent, value); }
        }

        /// <summary>当前显示出来的条目，顺序与行序一致。</summary>
        public IList<FluentLogEntry> VisibleEntries
        {
            get { return new List<FluentLogEntry>(_rows); }
        }

        /// <summary>选中的条目，按行序。</summary>
        public IList<FluentLogEntry> SelectedEntries
        {
            get
            {
                var picked = new List<FluentLogEntry>(_selected.Count);
                foreach (int index in _selected)
                {
                    if (index >= 0 && index < _rows.Count)
                    {
                        picked.Add(_rows[index]);
                    }
                }

                return picked;
            }
        }

        /// <summary>常驻条目里某个级别的条数。</summary>
        /// <param name="level">级别。</param>
        /// <returns>条数。</returns>
        public int CountFor(FluentLogLevel level)
        {
            int found = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].Level == level)
                {
                    found++;
                }
            }

            return found;
        }

        /// <summary>取某一行的条目，越界返回 null。</summary>
        /// <param name="rowIndex">显示行下标。</param>
        /// <returns>条目。</returns>
        public FluentLogEntry EntryAt(int rowIndex)
        {
            return rowIndex >= 0 && rowIndex < _rows.Count ? _rows[rowIndex] : null;
        }

        /// <summary>追加一条 <see cref="FluentLogLevel.Trace" /> 日志。</summary>
        /// <param name="message">消息。</param>
        /// <param name="source">来源，可空。</param>
        /// <param name="exception">异常，可空。</param>
        public void Trace(string message, string source = null, Exception exception = null)
        {
            Append(FluentLogLevel.Trace, message, source, exception);
        }

        /// <summary>追加一条 <see cref="FluentLogLevel.Debug" /> 日志。</summary>
        /// <param name="message">消息。</param>
        /// <param name="source">来源，可空。</param>
        /// <param name="exception">异常，可空。</param>
        public void Debug(string message, string source = null, Exception exception = null)
        {
            Append(FluentLogLevel.Debug, message, source, exception);
        }

        /// <summary>追加一条 <see cref="FluentLogLevel.Info" /> 日志。</summary>
        /// <param name="message">消息。</param>
        /// <param name="source">来源，可空。</param>
        /// <param name="exception">异常，可空。</param>
        public void Info(string message, string source = null, Exception exception = null)
        {
            Append(FluentLogLevel.Info, message, source, exception);
        }

        /// <summary>追加一条 <see cref="FluentLogLevel.Warn" /> 日志。</summary>
        /// <param name="message">消息。</param>
        /// <param name="source">来源，可空。</param>
        /// <param name="exception">异常，可空。</param>
        public void Warn(string message, string source = null, Exception exception = null)
        {
            Append(FluentLogLevel.Warn, message, source, exception);
        }

        /// <summary>追加一条 <see cref="FluentLogLevel.Error" /> 日志。</summary>
        /// <param name="message">消息。</param>
        /// <param name="source">来源，可空。</param>
        /// <param name="exception">异常，可空。</param>
        public void Error(string message, string source = null, Exception exception = null)
        {
            Append(FluentLogLevel.Error, message, source, exception);
        }

        /// <summary>追加一条 <see cref="FluentLogLevel.Fatal" /> 日志。</summary>
        /// <param name="message">消息。</param>
        /// <param name="source">来源，可空。</param>
        /// <param name="exception">异常，可空。</param>
        public void Fatal(string message, string source = null, Exception exception = null)
        {
            Append(FluentLogLevel.Fatal, message, source, exception);
        }

        /// <summary>按级别追加一条日志，时间戳取当前本地时间。</summary>
        /// <param name="level">级别。</param>
        /// <param name="message">消息。</param>
        /// <param name="source">来源，可空。</param>
        /// <param name="exception">异常，可空。</param>
        public void Append(FluentLogLevel level, string message, string source = null, Exception exception = null)
        {
            Append(new FluentLogEntry(level, message, source, exception, DateTime.Now));
        }

        /// <summary>
        /// 追加一条现成的条目。非 UI 线程调用会转投到 UI 线程，宿主后台刷日志不必自己 marshal；
        /// <paramref name="entry" /> 为 null 时忽略。
        /// </summary>
        /// <param name="entry">要追加的条目。</param>
        public void Append(FluentLogEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)(() => Append(entry)));
                return;
            }

            IList source = Entries as IList;
            if (source != null && !source.IsReadOnly)
            {
                bool watched = ReferenceEquals(_watched, source);
                source.Add(entry);

                // 可变集合没通知接口时不会回调，这里自己补上；有通知则等通知路径，避免双份
                if (!watched)
                {
                    AppendLocal(entry);
                }

                return;
            }

            AppendLocal(entry);
        }

        /// <summary>批量追加，一条通知处理一遍，适合启动时把历史日志整段灌进来。</summary>
        /// <param name="entries">条目序列，null 项与非条目项跳过。</param>
        public void AppendRange(IEnumerable entries)
        {
            if (entries == null)
            {
                return;
            }

            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)(() => AppendRange(entries)));
                return;
            }

            foreach (object item in entries)
            {
                FluentLogEntry entry = item as FluentLogEntry;
                if (entry != null)
                {
                    Append(entry);
                }
            }
        }

        /// <summary>
        /// 清空。绑的是宿主自己的可变集合时，集合里的条目一并清掉，否则下次重算又全回来。
        /// 裁剪计数跟着归零：状态栏上挂着「已丢弃 N 条」说的却是已经不存在的旧日志，就是假信息。
        /// </summary>
        public void Clear()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)Clear);
                return;
            }

            _trimmed = 0;
            SetValue(TrimmedCountPropertyKey, 0);

            IList source = Entries as IList;
            if (source != null && !source.IsReadOnly)
            {
                bool watched = ReferenceEquals(_watched, source);
                source.Clear();
                if (!watched)
                {
                    _all.Clear();
                    RebuildRows(false);
                }

                return;
            }

            _all.Clear();
            RebuildRows(false);
        }

        /// <summary>把可见行拼成文本（与 <see cref="ExportTo(string)" /> 的纯文本一致），复制与自检都用它。</summary>
        /// <returns>多行文本。</returns>
        public string GetVisibleText()
        {
            return BuildText(FluentLogExportFormat.PlainText);
        }

        /// <summary>选中行的文本，一行一条。</summary>
        /// <returns>多行文本；没有选中时是空串。</returns>
        public string GetSelectedText()
        {
            var builder = new StringBuilder();
            CultureInfo culture = CultureInfo.CurrentCulture;
            string format = TimestampFormat;
            foreach (int index in _selected)
            {
                if (index < 0 || index >= _rows.Count)
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(Environment.NewLine);
                }

                builder.Append(_rows[index].ToPlainText(format, culture));
            }

            return builder.ToString();
        }

        /// <summary>把选中行放进剪贴板；没有选中时什么都不做。</summary>
        public void CopySelectedToClipboard()
        {
            string text = GetSelectedText();
            if (text.Length > 0)
            {
                LogClipboard.SetText(text);
            }
        }

        /// <summary>把当前筛出来的全部行放进剪贴板。</summary>
        public void CopyVisibleToClipboard()
        {
            string text = GetVisibleText();
            if (text.Length > 0)
            {
                LogClipboard.SetText(text);
            }
        }

        /// <summary>导出当前筛出来的行，UTF-8 带签名（Excel 直接双击能认中文）。</summary>
        /// <param name="path">目标文件路径。</param>
        /// <returns>写出的行数。</returns>
        public int ExportTo(string path)
        {
            return ExportTo(path, FluentLogExportFormat.PlainText);
        }

        /// <summary>导出当前筛出来的行。</summary>
        /// <param name="path">目标文件路径。</param>
        /// <param name="format">纯文本，或带表头的 CSV（逗号与引号按 RFC 4180 转义）。</param>
        /// <returns>写出的行数。</returns>
        public int ExportTo(string path, FluentLogExportFormat format)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("导出路径不能为空。", "path");
            }

            File.WriteAllText(path, BuildText(format), new UTF8Encoding(true));
            return _rows.Count;
        }

        /// <summary>滚到最新一行。</summary>
        public void ScrollToEnd()
        {
            UpdateLayout();
            if (_scroll != null)
            {
                _scroll.ScrollToEnd();

                // 钉位回调可能还在队列里，把目标偏移一起挪到底，否则它会把刚跳到位的视口拽回去
                _holdOffset = _scroll.VerticalOffset;
            }

            if (UnreadCount != 0)
            {
                SetValue(UnreadCountPropertyKey, 0);
            }

            SyncUnread();
        }

        /// <summary>把某条日志滚进视口并选中它；条目被筛掉或不在视图里则不动。</summary>
        /// <param name="entry">目标条目。</param>
        /// <returns>是否命中。</returns>
        public bool BringEntryIntoView(FluentLogEntry entry)
        {
            if (entry == null)
            {
                return false;
            }

            int index = _rows.IndexOf(entry);
            if (index < 0)
            {
                return false;
            }

            _selected.Clear();
            _selected.Add(index);
            _anchor = index;
            _focus = index;
            PublishSelection();
            if (_scroll != null)
            {
                _scroll.ScrollToVerticalOffset(index * RowHeight);
            }

            RepaintRows();
            return true;
        }

        /// <summary>选中全部可见行。</summary>
        public void SelectAllVisible()
        {
            _selected.Clear();
            for (int i = 0; i < _rows.Count; i++)
            {
                _selected.Add(i);
            }

            _anchor = _rows.Count - 1;
            if (_anchor >= 0)
            {
                _focus = _anchor;
            }

            PublishSelection();
            RepaintRows();
        }

        /// <summary>取消全部选中。</summary>
        public void ClearSelection()
        {
            if (_selected.Count == 0)
            {
                return;
            }

            _selected.Clear();
            _anchor = -1;
            PublishSelection();
            RepaintRows();
        }

        /// <summary>回到「全部级别 + 无关键字」的默认筛选。</summary>
        public void ResetFilter()
        {
            SetCurrentValue(SearchTextProperty, string.Empty);
            SetCurrentValue(VisibleLevelsProperty, FluentLogLevels.All);
        }

        /// <summary>
        /// 拿一个把 <c>Trace</c> / <c>Debug</c> 写入转成日志条目的监听器。
        /// 用完记得从 <c>Trace.Listeners</c> 里摘掉，否则视图回收不掉。
        /// </summary>
        /// <param name="level">落到视图时用的级别。</param>
        /// <param name="source">来源列文字，留空则不显示来源。</param>
        /// <returns>可直接 <c>AddListener</c> 的监听器。</returns>
        public FluentLogTraceListener CreateTraceListener(FluentLogLevel level = FluentLogLevel.Debug, string source = null)
        {
            return new FluentLogTraceListener(this, level, source);
        }

        /// <summary>
        /// 拿一个能当 <see cref="TextWriter" /> 用的写入目标（喂 <c>Console.SetOut</c> 之类），
        /// 按换行拆条，未闭合的半行先攒着。
        /// </summary>
        /// <param name="level">落到视图时用的级别。</param>
        /// <param name="source">来源列文字。</param>
        /// <returns>写入目标；<see cref="FluentLogWriter.AutoDetectLevel" /> 可改成按行首关键字定级。</returns>
        public FluentLogWriter CreateTextWriter(FluentLogLevel level = FluentLogLevel.Info, string source = null)
        {
            return new FluentLogWriter(this, level, source);
        }

        /// <summary>模板就位：接管滚动宿主、行面与工具条。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_scroll != null)
            {
                _scroll.ScrollChanged -= OnScrollChanged;
            }

            _scroll = GetTemplateChild(PartScroll) as ScrollViewer;
            _surface = new LogRowSurface(delegate { return RowCountForPaint; }, delegate { return RowHeight; }, PaintRow);
            if (_scroll != null)
            {
                _scroll.Content = _surface;
                _scroll.ScrollChanged += OnScrollChanged;
            }

            _toolbar = GetTemplateChild(PartToolbar) as FrameworkElement;
            if (_toolbar != null)
            {
                _toolbar.Visibility = ShowToolbar ? Visibility.Visible : Visibility.Collapsed;
            }

            _levelHost = GetTemplateChild(PartLevelHost) as Panel;
            if (_levelHost != null)
            {
                for (int i = 0; i < _levelHost.Children.Count; i++)
                {
                    ToggleButton chip = _levelHost.Children[i] as ToggleButton;
                    if (chip == null)
                    {
                        continue;
                    }

                    FluentLogLevel level = ChipLevel(chip);
                    chip.Content = FluentLogLevelVisuals.Tag(level);
                    chip.ToolTip = FluentLogLevelVisuals.Name(level);
                    chip.Click += delegate { ToggleLevel(level); };
                }
            }

            _searchBox = GetTemplateChild(PartSearch) as TextBox;
            if (_searchBox != null)
            {
                _searchBox.TextChanged += OnSearchBoxChanged;
            }

            _autoToggle = GetTemplateChild(PartAutoScroll) as ToggleButton;
            if (_autoToggle != null)
            {
                _autoToggle.Content = FluentTypography.Glyph((int)SymbolRegular.ArrowSync20);
                _autoToggle.ToolTip = UiText.Get("LogFollow");
                _autoToggle.Click += delegate { IsAutoScroll = _autoToggle.IsChecked == true; };
            }

            _copyButton = GetTemplateChild(PartCopy) as ButtonBase;
            if (_copyButton != null)
            {
                _copyButton.Content = FluentTypography.Glyph((int)SymbolRegular.Copy20);
                _copyButton.ToolTip = UiText.Get("LogCopy");
                _copyButton.Click += delegate { CopyVisibleToClipboard(); };
            }

            _clearButton = GetTemplateChild(PartClear) as ButtonBase;
            if (_clearButton != null)
            {
                _clearButton.Content = FluentTypography.Glyph((int)SymbolRegular.Delete20);
                _clearButton.ToolTip = UiText.Get("LogClear");
                _clearButton.Click += delegate { Clear(); };
            }

            _unreadButton = GetTemplateChild(PartUnread) as ButtonBase;
            if (_unreadButton != null)
            {
                _unreadButton.Click += delegate { ScrollToEnd(); };
            }

            _statusText = GetTemplateChild(PartStatus) as TextBlock;

            _metricsDirty = true;
            RebuildRows(false);
            SyncToolbar();
            if (IsAutoScroll)
            {
                ScrollToEnd();
            }
        }

        /// <summary>键盘：上下移行、PageUp / PageDown 翻页、Home / End 跳两端、Ctrl+A 全选、Ctrl+C 复制、Enter 激活。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            _keyboardFocus = true;
            int count = _rows.Count;
            if (count == 0)
            {
                return;
            }

            int pageRows = Math.Max(1, (int)(ViewportHeight / Math.Max(1, RowHeight)) - 1);
            bool extend = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            if (e.Key == Key.Down)
            {
                MoveFocus(_focus + 1, extend);
            }
            else if (e.Key == Key.Up)
            {
                MoveFocus(_focus - 1, extend);
            }
            else if (e.Key == Key.Next)
            {
                MoveFocus(_focus + pageRows, extend);
            }
            else if (e.Key == Key.Prior)
            {
                MoveFocus(_focus - pageRows, extend);
            }
            else if (e.Key == Key.Home)
            {
                MoveFocus(0, extend);
            }
            else if (e.Key == Key.End)
            {
                MoveFocus(count - 1, extend);
            }
            else if (e.Key == Key.A && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                SelectAllVisible();
            }
            else if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                if (_selected.Count > 0)
                {
                    CopySelectedToClipboard();
                }
                else
                {
                    CopyVisibleToClipboard();
                }
            }
            else if (e.Key == Key.Enter)
            {
                RaiseActivated(_focus);
            }
            else
            {
                return;
            }

            e.Handled = true;
        }

        /// <summary>Tab 进来时亮自绘焦点框。</summary>
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            _keyboardFocus = true;
            RepaintRows();
        }

        /// <summary>焦点离开时收自绘焦点框。</summary>
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            _keyboardFocus = false;
            RepaintRows();
        }

        /// <summary>按下：命中行、选中、双击激活，并按住鼠标准备拖选。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);

            Focus();
            if (HandleClick(e.GetPosition(this), e.ClickCount, Keyboard.Modifiers))
            {
                e.Handled = true;
            }
        }

        /// <summary>
        /// 按下落在控件坐标 <paramref name="point"/> 上时的命中、选中与双击激活，返回是否吃掉了这次按下。
        /// <para>点击链从鼠标事件里拆出来，是因为合成的鼠标事件在测试进程内取不到控件坐标：
        /// 按坐标调用本方法，命中、单选、Ctrl 增删、Shift 连选与双击激活这条主路径才测得到。</para>
        /// </summary>
        private bool HandleClick(Point point, int clickCount, ModifierKeys modifiers)
        {
            int index = HitRow(point);
            if (index < 0)
            {
                return false;
            }

            _focus = index;
            if (clickCount == 2)
            {
                SelectSingle(index);
                PublishSelection();
                RaiseActivated(index);
                return true;
            }

            if ((modifiers & ModifierKeys.Control) != 0)
            {
                if (!_selected.Remove(index))
                {
                    _selected.Add(index);
                }

                _anchor = index;
            }
            else if ((modifiers & ModifierKeys.Shift) != 0)
            {
                SelectRange(_anchor < 0 ? index : _anchor, index);
            }
            else
            {
                SelectSingle(index);
                _anchor = index;
                CaptureMouse();
            }

            PublishSelection();
            RepaintRows();
            return true;
        }

        /// <summary>拖选：按住左键划过行时连续扩展选区，划到边缘时顺带滚动。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int index = RowAt(e);
            if (index != _hover)
            {
                _hover = index;
                UpdateTooltip(index);
                RepaintRows();
            }

            if (!IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed || index < 0)
            {
                return;
            }

            SelectRange(_anchor < 0 ? index : _anchor, index);
            PublishSelection();
            AutoScrollWhileDragging(index);
        }

        /// <summary>松开左键结束拖选。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }
        }

        /// <summary>指针移出控件时清掉悬停底色与提示。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1)
            {
                _hover = -1;
                UpdateTooltip(-1);
                RepaintRows();
            }
        }

        /// <summary>为辅助技术暴露列表语义与当前状态。</summary>
        /// <returns>日志视图的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentLogViewAutomationPeer(this);
        }

        /// <summary>模板里没有 <see cref="PartScroll" /> 时退回自绘：画视口内可见的前若干行。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                if (_scroll != null || ActualWidth <= 0 || ActualHeight <= 0)
                {
                    return;
                }

                PaintBand(drawingContext, 0, ActualHeight, ActualWidth, RowHeight);
            }
        }

        /// <summary>行面报给滚动宿主的行数；空态也占一行，好把占位字画进行内。</summary>
        internal int RowCountForPaint
        {
            get { return _rows.Count == 0 ? 1 : _rows.Count; }
        }

        /// <summary>供对等体朗读的状态文字。</summary>
        internal string StatusTextForPeer
        {
            get { return BuildStatusText(); }
        }

        /// <summary>供管道与宿主在 UI 线程上补动作。</summary>
        internal void OnUi(Action action)
        {
            if (action == null)
            {
                return;
            }

            if (Dispatcher.CheckAccess())
            {
                action();
                return;
            }

            Dispatcher.BeginInvoke(DispatcherPriority.Normal, action);
        }

        private static object CoerceAtLeastOne(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 1 ? 1 : value;
        }

        private static object CoerceRowHeight(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!FluentPainting.IsFinite(value))
            {
                return DefaultRowHeight;
            }

            if (value < 14)
            {
                return 14.0;
            }

            return value > 64 ? 64.0 : value;
        }

        private static object CoerceColumnWidth(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!FluentPainting.IsFinite(value) || value < 0)
            {
                return 0.0;
            }

            return value > 4096 ? 4096.0 : value;
        }

        private static void OnEntriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentLogView)d).ResyncFromSource();
        }

        private static void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentLogView view = (FluentLogView)d;
            view.RebuildRows(true);
            view.SyncToolbar();
        }

        private static void OnIsAutoScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentLogView view = (FluentLogView)d;
            view.SyncToolbar();
            if (view.IsAutoScroll)
            {
                view.SetValue(UnreadCountPropertyKey, 0);
                view.ScrollToEnd();
            }
        }

        private static void OnMaxEntriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentLogView)d).TrimToLimit();
        }

        private static void OnRowHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentLogView view = (FluentLogView)d;
            if (view._surface != null)
            {
                view._surface.Refresh();
            }

            view.InvalidateVisual();
        }

        private static void OnLayoutOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentLogView view = (FluentLogView)d;
            view._metricsDirty = true;
            view.RepaintRows();
        }

        private static void OnPaintOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentLogView)d).RepaintRows();
        }

        private static void OnShowToolbarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentLogView view = (FluentLogView)d;
            if (view._toolbar != null)
            {
                view._toolbar.Visibility = view.ShowToolbar ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            _metricsDirty = true;
            RepaintRows();
        }

        private void OnSearchBoxChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncingToolbar)
            {
                return;
            }

            SetCurrentValue(SearchTextProperty, _searchBox != null ? _searchBox.Text : string.Empty);
        }

        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (_surface != null)
            {
                _surface.Repaint();
            }

            if (_scroll == null)
            {
                return;
            }

            bool atBottom = _scroll.ScrollableHeight <= BottomEpsilon
                || _scroll.VerticalOffset >= _scroll.ScrollableHeight - BottomEpsilon;

            // 只有「内容没长、偏移自己往上走」才算用户主动上翻；新条目进来时 ScrollableHeight 一起变，不能据此判脱离
            if (IsAutoScroll && !atBottom && e.ExtentHeightChange == 0 && e.VerticalChange < 0)
            {
                SetCurrentValue(IsAutoScrollProperty, false);
            }
            // 内容变高时滚动宿主会顺手把偏移推到新的底部，那不算用户滚回底部，不能据此咬回跟随
            else if (!IsAutoScroll && atBottom && (e.ExtentHeightChange < 0 || (e.ExtentHeightChange == 0 && e.VerticalChange > 0)))
            {
                SetCurrentValue(IsAutoScrollProperty, true);
                SetValue(UnreadCountPropertyKey, 0);
            }
        }

        private void OnSourceChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // 自己裁剪引起的移除，走 TrimToLimit 的重建，不在这儿重复处理
            if (_trimming)
            {
                return;
            }

            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    bool inserted = false;
                    for (int i = 0; i < e.NewItems.Count; i++)
                    {
                        FluentLogEntry entry = e.NewItems[i] as FluentLogEntry;
                        if (entry == null)
                        {
                            continue;
                        }

                        int at = e.NewStartingIndex < 0 ? _all.Count : e.NewStartingIndex + i;
                        if (at >= _all.Count)
                        {
                            AppendLocal(entry);
                        }
                        else
                        {
                            _all.Insert(at, entry);
                            inserted = true;
                        }
                    }

                    if (inserted)
                    {
                        RebuildRows(true);
                    }

                    break;

                case NotifyCollectionChangedAction.Remove:
                    for (int i = 0; i < e.OldItems.Count; i++)
                    {
                        FluentLogEntry gone = e.OldItems[i] as FluentLogEntry;
                        if (gone != null)
                        {
                            _all.Remove(gone);
                        }
                    }

                    RebuildRows(true);
                    break;

                default:
                    ResyncFromSource();
                    break;
            }
        }

        private void ResyncFromSource()
        {
            if (_watched != null)
            {
                _watched.CollectionChanged -= OnSourceChanged;
                _watched = null;
            }

            _all.Clear();
            IEnumerable source = Entries;
            if (source != null)
            {
                foreach (object item in source)
                {
                    FluentLogEntry entry = item as FluentLogEntry;
                    if (entry != null)
                    {
                        _all.Add(entry);
                    }
                }

                INotifyCollectionChanged notify = source as INotifyCollectionChanged;
                if (notify != null)
                {
                    notify.CollectionChanged += OnSourceChanged;
                    _watched = notify;
                }
            }

            _trimmed = 0;
            SetValue(TrimmedCountPropertyKey, 0);
            TrimToLimit();
            RebuildRows(false);
            if (IsAutoScroll)
            {
                ScrollToEnd();
            }
        }

        private void AppendLocal(FluentLogEntry entry)
        {
            int before = _rows.Count;
            _all.Add(entry);
            if (Passes(entry))
            {
                _rows.Add(entry);
                _rowAllIndex.Add(_all.Count - 1);
            }

            TrimToLimit();
            RaiseEvent(new FluentLogEntryEventArgs(EntryAddedEvent, this, entry));

            if (_rows.Count == before)
            {
                UpdateCounts();
                return;
            }

            // 行数变了要让行面重新报高，否则滚动宿主停在旧高度上，日志再多也滚不起来
            if (_surface != null)
            {
                _surface.Refresh();
            }

            if (IsAutoScroll)
            {
                QueueFollow();
            }
            else
            {
                // 不跟随时把视口钉在追加前的位置：贴底时 WPF 的滚动宿主会自己把偏移推到新的底部，看着像没关掉跟随
                QueueHold();
                SetValue(UnreadCountPropertyKey, UnreadCount + 1);
                SyncUnread();
            }

            UpdateCounts();
        }

        private double ViewportHeight
        {
            get { return _scroll != null && _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : ActualHeight; }
        }

        private void QueueFollow()
        {
            if (_followingQueued)
            {
                return;
            }

            _followingQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)FollowToEnd);
        }

        /// <summary>关掉跟随后把视口按在当前位置：布局跑完再纠一次偏移。</summary>
        private void QueueHold()
        {
            if (_scroll == null)
            {
                return;
            }

            _holdOffset = _scroll.VerticalOffset;
            if (_holdQueued)
            {
                return;
            }

            _holdQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)HoldAtOffset);
        }

        private void HoldAtOffset()
        {
            _holdQueued = false;
            if (IsAutoScroll || _scroll == null)
            {
                return;
            }

            if (Math.Abs(_scroll.VerticalOffset - _holdOffset) > 0.5)
            {
                _scroll.ScrollToVerticalOffset(_holdOffset);
            }
        }

        private void FollowToEnd()
        {
            _followingQueued = false;
            if (!IsAutoScroll)
            {
                return;
            }

            if (_scroll != null)
            {
                _scroll.ScrollToEnd();
            }

            if (UnreadCount != 0)
            {
                SetValue(UnreadCountPropertyKey, 0);
            }

            SyncUnread();
        }

        private void TrimToLimit()
        {
            int max = MaxEntries < 1 ? 1 : MaxEntries;
            int excess = _all.Count - max;
            if (excess <= 0)
            {
                return;
            }

            var doomed = new List<FluentLogEntry>(excess);
            for (int i = 0; i < excess; i++)
            {
                doomed.Add(_all[i]);
            }

            _all.RemoveRange(0, excess);
            _trimmed += excess;

            IList source = Entries as IList;
            if (source != null && !source.IsReadOnly)
            {
                _trimming = true;
                try
                {
                    for (int i = 0; i < doomed.Count; i++)
                    {
                        source.Remove(doomed[i]);
                    }
                }
                finally
                {
                    _trimming = false;
                }
            }

            RebuildRows(true);
            SetValue(TrimmedCountPropertyKey, _trimmed);
            RaiseEvent(new FluentLogTrimmedEventArgs(EntriesTrimmedEvent, this, excess));
        }

        private bool Passes(FluentLogEntry entry)
        {
            if (entry == null)
            {
                return false;
            }

            if ((VisibleLevels & FluentLogLevelVisuals.Bit(entry.Level)) == 0)
            {
                return false;
            }

            string query = SearchText;
            if (string.IsNullOrEmpty(query))
            {
                return true;
            }

            FluentLogSearchFields fields = SearchIn;
            if ((fields & FluentLogSearchFields.Message) != 0
                && entry.Message.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return (fields & FluentLogSearchFields.Source) != 0
                && entry.Source.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RebuildRows(bool preserveSelection)
        {
            HashSet<FluentLogEntry> kept = null;
            if (preserveSelection && _selected.Count > 0)
            {
                kept = new HashSet<FluentLogEntry>();
                foreach (int index in _selected)
                {
                    if (index >= 0 && index < _rows.Count)
                    {
                        kept.Add(_rows[index]);
                    }
                }
            }

            _rows.Clear();
            _rowAllIndex.Clear();
            _selected.Clear();
            for (int i = 0; i < _all.Count; i++)
            {
                FluentLogEntry entry = _all[i];
                if (!Passes(entry))
                {
                    continue;
                }

                _rows.Add(entry);
                _rowAllIndex.Add(i);
                if (kept != null && kept.Contains(entry))
                {
                    _selected.Add(_rows.Count - 1);
                }
            }

            if (_selected.Count > 0)
            {
                _anchor = Last(_selected);
                _focus = _anchor;
            }
            else
            {
                _anchor = -1;
                _focus = _rows.Count > 0 ? Math.Max(0, Math.Min(_focus, _rows.Count - 1)) : -1;
            }

            _hover = -1;
            if (_rows.Count == 0 && UnreadCount != 0)
            {
                // 行都清光了还挂着「N 条新日志」就是个假浮标，跟着一起收
                SetValue(UnreadCountPropertyKey, 0);
                SyncUnread();
            }

            UpdateCounts();
            PublishSelection();
            if (_surface != null)
            {
                _surface.Refresh();
            }

            InvalidateVisual();
        }

        private static int Last(SortedSet<int> values)
        {
            int last = -1;
            foreach (int value in values)
            {
                last = value;
            }

            return last;
        }

        private static int First(SortedSet<int> values)
        {
            foreach (int value in values)
            {
                return value;
            }

            return -1;
        }

        private void UpdateCounts()
        {
            SetValue(VisibleCountPropertyKey, _rows.Count);
            SetValue(TotalCountPropertyKey, _all.Count);
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (_statusText != null)
            {
                _statusText.Text = BuildStatusText();
            }
        }

        private string BuildStatusText()
        {
            string text = UiText.Format("LogStatus", _rows.Count, _all.Count);
            if (_trimmed > 0)
            {
                text += " · " + UiText.Format("LogTrimmed", _trimmed);
            }

            return text;
        }

        private void SyncUnread()
        {
            if (_unreadButton == null)
            {
                return;
            }

            _unreadButton.Visibility = UnreadCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            _unreadButton.Content = UnreadCount > 0 ? UiText.Format("LogUnread", UnreadCount) : string.Empty;
        }

        private void SyncToolbar()
        {
            _syncingToolbar = true;
            try
            {
                if (_searchBox != null && _searchBox.Text != SearchText)
                {
                    _searchBox.Text = SearchText ?? string.Empty;
                }

                if (_autoToggle != null)
                {
                    _autoToggle.IsChecked = IsAutoScroll;
                }

                if (_levelHost != null)
                {
                    for (int i = 0; i < _levelHost.Children.Count; i++)
                    {
                        ToggleButton chip = _levelHost.Children[i] as ToggleButton;
                        if (chip != null)
                        {
                            chip.IsChecked = (VisibleLevels & FluentLogLevelVisuals.Bit(ChipLevel(chip))) != 0;
                        }
                    }
                }
            }
            finally
            {
                _syncingToolbar = false;
            }

            UpdateStatus();
            SyncUnread();
        }

        private void ToggleLevel(FluentLogLevel level)
        {
            FluentLogLevels bit = FluentLogLevelVisuals.Bit(level);
            FluentLogLevels next = (VisibleLevels & bit) == 0 ? VisibleLevels | bit : VisibleLevels & ~bit;
            SetCurrentValue(VisibleLevelsProperty, next);
        }

        /// <summary>级别按钮的 <c>Tag</c> 写级别序号（0 到 5），也可直接写 <see cref="FluentLogLevel" />。</summary>
        private static FluentLogLevel ChipLevel(ToggleButton chip)
        {
            object tag = chip.Tag;
            if (tag is FluentLogLevel)
            {
                return (FluentLogLevel)tag;
            }

            int index;
            if (tag != null && int.TryParse(Convert.ToString(tag, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out index)
                && index >= 0 && index <= (int)FluentLogLevel.Fatal)
            {
                return (FluentLogLevel)index;
            }

            return FluentLogLevel.Info;
        }

        private void MoveFocus(int target, bool extend)
        {
            int count = _rows.Count;
            if (count == 0)
            {
                return;
            }

            if (target < 0)
            {
                target = 0;
            }

            if (target > count - 1)
            {
                target = count - 1;
            }

            _focus = target;
            if (_anchor < 0)
            {
                _anchor = target;
            }

            if (!extend)
            {
                _selected.Clear();
                _anchor = target;
            }
            else
            {
                SelectRange(_anchor, target);
            }

            _selected.Add(target);
            PublishSelection();
            EnsureVisible(target);
            RepaintRows();
        }

        private void SelectSingle(int index)
        {
            _selected.Clear();
            _selected.Add(index);
        }

        private void SelectRange(int from, int to)
        {
            _selected.Clear();
            int low = Math.Max(0, Math.Min(from, to));
            int high = Math.Min(_rows.Count - 1, Math.Max(from, to));
            for (int i = low; i <= high; i++)
            {
                _selected.Add(i);
            }
        }

        private void AutoScrollWhileDragging(int index)
        {
            if (_scroll == null)
            {
                return;
            }

            double rowHeight = RowHeight;
            double bottom = _scroll.VerticalOffset + _scroll.ViewportHeight;
            if (index * rowHeight + rowHeight > bottom)
            {
                _scroll.ScrollToVerticalOffset(bottom + rowHeight);
            }
            else if (index * rowHeight < _scroll.VerticalOffset)
            {
                _scroll.ScrollToVerticalOffset(Math.Max(0, index * rowHeight));
            }
        }

        private void EnsureVisible(int index)
        {
            if (_scroll == null || index < 0)
            {
                return;
            }

            double rowHeight = RowHeight;
            double top = index * rowHeight;
            double bottom = top + rowHeight;
            if (top < _scroll.VerticalOffset)
            {
                _scroll.ScrollToVerticalOffset(top);
            }
            else if (bottom > _scroll.VerticalOffset + _scroll.ViewportHeight)
            {
                _scroll.ScrollToVerticalOffset(bottom - _scroll.ViewportHeight);
            }
        }

        private void PublishSelection()
        {
            int single = _selected.Count == 1 ? First(_selected) : -1;
            if (single == _publishedSingle && _selected.Count == _publishedCount)
            {
                return;
            }

            _publishedSingle = single;
            _publishedCount = _selected.Count;
            SetValue(SelectedIndexPropertyKey, single);
            SetValue(SelectedItemPropertyKey, single >= 0 && single < _rows.Count ? _rows[single] : null);
            RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
        }

        private void RaiseActivated(int index)
        {
            FluentLogEntry entry = index >= 0 && index < _rows.Count ? _rows[index] : null;
            RaiseEvent(new FluentLogEntryEventArgs(EntryActivatedEvent, this, entry));
        }

        private int RowAt(MouseEventArgs e)
        {
            return HitRow(e.GetPosition(this));
        }

        /// <summary>控件坐标落在哪一行（行面在模板里的偏移与滚动量一并换算）。</summary>
        private int HitRow(Point controlPoint)
        {
            double rowHeight = RowHeight;
            if (_rows.Count == 0 || rowHeight <= 0)
            {
                return -1;
            }

            if (_surface == null)
            {
                return RowFromY(controlPoint.Y, rowHeight);
            }

            // 行画在行面里，滚动偏移由坐标换算一并算掉，按控件坐标直接除会差一整屏
            Point local = TranslatePoint(controlPoint, _surface);
            if (local.X > _surface.ActualWidth)
            {
                return -1;
            }

            return RowFromY(local.Y, rowHeight);
        }

        private int RowFromY(double y, double rowHeight)
        {
            if (y < 0)
            {
                return -1;
            }

            int index = (int)(y / rowHeight);
            return index >= _rows.Count ? -1 : index;
        }

        private void UpdateTooltip(int index)
        {
            if (index < 0 || index >= _rows.Count)
            {
                ToolTip = null;
                return;
            }

            FluentLogEntry entry = _rows[index];
            string text = entry.TimestampText(TimestampFormat, CultureInfo.CurrentCulture) + "  [" + FluentLogLevelVisuals.Tag(entry.Level) + "]";
            if (entry.Source.Length > 0)
            {
                text += "  " + entry.Source;
            }

            text += Environment.NewLine + entry.Message;
            if (entry.Exception != null)
            {
                text += Environment.NewLine + entry.ExceptionText;
            }

            ToolTip = text;
        }

        private void RepaintRows()
        {
            if (_surface != null)
            {
                _surface.Repaint();
            }

            InvalidateVisual();
        }

        private string BuildText(FluentLogExportFormat format)
        {
            var builder = new StringBuilder();
            CultureInfo culture = CultureInfo.CurrentCulture;
            string timestamp = TimestampFormat;
            if (format == FluentLogExportFormat.Csv)
            {
                builder.Append("timestamp,level,source,message,exception").Append(Environment.NewLine);
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                if (builder.Length > 0 && !(format == FluentLogExportFormat.Csv && i == 0))
                {
                    builder.Append(Environment.NewLine);
                }

                builder.Append(format == FluentLogExportFormat.Csv
                    ? _rows[i].ToCsv(timestamp, culture)
                    : _rows[i].ToPlainText(timestamp, culture));
            }

            return builder.ToString();
        }

        private void EnsureMetrics()
        {
            double size = FontSize > 0 ? FontSize : FluentTypography.CaptionSize;
            FontFamily ui = FontFamily ?? FluentTypography.Text;
            string uiSource = ui.Source;
            if (!_metricsDirty && Math.Abs(size - _textSize) < 0.01 && _uiFamily != null && string.Equals(_uiFamily.Source, uiSource, StringComparison.Ordinal))
            {
                return;
            }

            _metricsDirty = false;
            _textSize = size;
            _uiFamily = ui;
            _monoFamily = Monospace ? FluentPainting.Mono : ui;

            CultureInfo culture = CultureInfo.CurrentCulture;
            _numberWidth = ShowRowNumbers ? Measure("888888", _monoFamily, FontWeights.Normal) + 6 : 0;
            _badgeWidth = ShowLevelBadge ? Measure("FTL", _monoFamily, FontWeights.SemiBold) + BadgePadX * 2 : 0;
            _timeWidth = ShowTimestamp
                ? Measure(new DateTime(2001, 1, 1, 23, 59, 59, 999).ToString(TimestampFormat, culture), _monoFamily, FontWeights.Normal) + 6
                : 0;
            _sourceWidth = ShowSource ? SourceColumnWidth : 0;
        }

        private double Measure(string sample, FontFamily family, FontWeight weight)
        {
            FormattedText formatted = FluentPainting.Text(sample, Brushes.Black, family, _textSize, weight, 4096, TextAlignment.Left, this);
            return Math.Ceiling(formatted.WidthIncludingTrailingWhitespace);
        }

        private void PaintBand(DrawingContext drawingContext, double top, double viewport, double width, double rowHeight)
        {
            if (rowHeight <= 0 || width <= 0)
            {
                return;
            }

            int first = Math.Max(0, (int)(top / rowHeight));
            int last = Math.Min(RowCountForPaint - 1, (int)((top + viewport) / rowHeight) + 1);
            for (int index = first; index <= last; index++)
            {
                PaintRow(drawingContext, index, new Rect(0, index * rowHeight, width, rowHeight));
            }
        }

        private void PaintRow(DrawingContext drawingContext, int index, Rect row)
        {
            EnsureMetrics();
            FluentPalette palette = ApplicationThemeManager.Palette;

            if (_rows.Count == 0)
            {
                string empty = string.IsNullOrEmpty(EmptyMessage) ? UiText.Get("LogEmpty") : EmptyMessage;
                DrawSpan(drawingContext, empty, palette.TextFillTertiaryBrush, new Rect(0, row.Y, row.Width, row.Height), _uiFamily, FontWeights.Normal, TextAlignment.Center);
                return;
            }

            if (index >= _rows.Count)
            {
                return;
            }

            FluentLogEntry entry = _rows[index];
            bool selected = _selected.Contains(index);
            var body = new Rect(row.X + 2, row.Y + 1, Math.Max(1, row.Width - 4), Math.Max(1, row.Height - 2));

            if (selected)
            {
                FluentPainting.FillRoundedRect(drawingContext, palette.SubtleFillSecondaryBrush, body, FluentMetrics.ControlSmallCornerRadius);
            }
            else if (index == _hover)
            {
                FluentPainting.FillRoundedRect(drawingContext, palette.SubtleFillTertiaryBrush, body, FluentMetrics.ControlSmallCornerRadius);
            }
            else if (AlternatingRows && (index & 1) == 1)
            {
                FluentPainting.FillRoundedRect(drawingContext, palette.ControlAltFillTertiaryBrush, body, FluentMetrics.ControlSmallCornerRadius);
            }

            double x = body.X + 4;
            if (selected)
            {
                var pill = new Rect(x, row.Y + (row.Height - 14) / 2, PillWidth, 14);
                FluentPainting.FillRoundedRect(drawingContext, palette.SystemAccentColorPrimaryBrush, pill, 1.5);
                x += PillWidth + 4;
            }

            Brush neutral = palette.TextFillSecondaryBrush;
            if (ShowRowNumbers)
            {
                int number = _trimmed + _rowAllIndex[index] + 1;
                DrawSpan(drawingContext, number.ToString(CultureInfo.InvariantCulture), neutral,
                    new Rect(x, row.Y, _numberWidth, row.Height), _monoFamily, FontWeights.Normal, TextAlignment.Right);
                x += _numberWidth + ColumnGap;
            }

            Brush ink = ColorizeMessage ? FluentLogLevelVisuals.Foreground(palette, entry.Level) : palette.TextFillPrimaryBrush;
            if (ShowTimestamp)
            {
                DrawSpan(drawingContext, entry.TimestampText(TimestampFormat, CultureInfo.CurrentCulture), neutral,
                    new Rect(x, row.Y, _timeWidth, row.Height), _monoFamily, FontWeights.Normal, TextAlignment.Left);
                x += _timeWidth + ColumnGap;
            }

            if (ShowLevelBadge)
            {
                var badge = new Rect(x, row.Y + (row.Height - 16) / 2, _badgeWidth, 16);
                FluentPainting.FillRoundedRect(drawingContext, FluentLogLevelVisuals.Badge(palette, entry.Level), badge, FluentMetrics.ControlSmallCornerRadius);
                DrawSpan(drawingContext, FluentLogLevelVisuals.Tag(entry.Level), ink, badge, _monoFamily, FontWeights.SemiBold, TextAlignment.Center);
                x += _badgeWidth + ColumnGap;
            }

            if (ShowSource && entry.Source.Length > 0)
            {
                DrawSpan(drawingContext, entry.Source, palette.TextFillTertiaryBrush,
                    new Rect(x, row.Y, _sourceWidth, row.Height), _uiFamily, FontWeights.Normal, TextAlignment.Left);
                x += _sourceWidth + ColumnGap;
            }

            FontWeight weight = entry.Level == FluentLogLevel.Fatal ? FontWeights.SemiBold : FontWeights.Normal;
            double messageWidth = Math.Max(20, body.Right - x - 4);
            DrawSpan(drawingContext, DisplayText(entry), ink, new Rect(x, row.Y, messageWidth, row.Height), _monoFamily, weight, TextAlignment.Left);

            if (_keyboardFocus && index == _focus)
            {
                FluentPainting.DrawFocusVisual(drawingContext, palette, body, FluentMetrics.ControlSmallCornerRadius);
            }
        }

        /// <summary>行内显示文本：消息为空时退回异常类型名，末尾挂一个异常标记，错误行不会看着像空行。</summary>
        private static string DisplayText(FluentLogEntry entry)
        {
            string message = entry.Message.Length > 0
                ? entry.Message
                : entry.Exception != null ? entry.Exception.GetType().Name : string.Empty;
            message = FluentLogEntry.Flatten(message);
            return entry.Exception != null ? message + "  ⟵ " + entry.Exception.GetType().Name : message;
        }

        private void DrawSpan(DrawingContext drawingContext, string text, Brush brush, Rect rect, FontFamily family, FontWeight weight, TextAlignment alignment)
        {
            if (string.IsNullOrEmpty(text) || rect.Width <= 0)
            {
                return;
            }

            FormattedText formatted = FluentPainting.Text(text, brush, family, _textSize, weight, rect.Width, alignment, this);
            drawingContext.DrawText(formatted, new Point(rect.X, rect.Y + Math.Max(0, (rect.Height - formatted.Height) / 2)));
        }
    }
}
