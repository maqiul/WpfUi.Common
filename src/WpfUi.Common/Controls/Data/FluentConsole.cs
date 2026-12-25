using System;
using System.Collections.Generic;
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
    /// 转义序列怎么处理：<see cref="Off" /> 原样写进行里（连 <c>ESC</c> 字符一起），
    /// <see cref="Strip" /> 只剥序列不上色，<see cref="Parse" /> 剥序列并按 SGR 上色。
    /// </summary>
    public enum FluentConsoleAnsi
    {
        /// <summary>不识别转义序列，按普通字符写出来。</summary>
        Off = 0,

        /// <summary>剥掉转义序列，全部用默认前景色。</summary>
        Strip = 1,

        /// <summary>剥掉转义序列并应用 SGR 前景色。</summary>
        Parse = 2
    }

    /// <summary>
    /// 自绘流式终端：把一段文本流按换行切成行，支持 ANSI 颜色、回车覆写行、行数上限裁剪。
    /// <para>
    /// 和 <see cref="FluentLogView" /> 的分工在数据形状：日志视图吃结构化条目（级别、来源、异常），
    /// 这里只吃字符流——<c>Process</c> 的标准输出、串口回显、构建脚本的进度行。
    /// 因此没有级别筛选，也没有列布局。
    /// </para>
    /// <para>
    /// 行同样不用 <see cref="ItemsControl" /> 生成容器：文本流写 <c>\r</c> 时要就地覆写当前行，
    /// 每行一个元素反而做不到。滚动、滚轮、惯性交给模板里的 <see cref="FluentScrollViewer" />
    /// 与内部件 <see cref="LogRowSurface" />。
    /// </para>
    /// <para>
    /// 只做输出：不接受键入，也不画输入提示符——要交互终端请宿主自己接 PTY 再把回显灌进来。
    /// <see cref="FluentConsoleAnsi.Parse" /> 下支持 SGR 的 0 / 1 / 2 / 22 / 39、16 色、256 色与真彩前景；
    /// 背景色与其他属性忽略。行超宽按省略号截断，不做横向滚动，全文靠
    /// <see cref="CopyAllToClipboard" /> 与 <see cref="ExportTo(string)" /> 取走。
    /// </para>
    /// <para>蓝本 WinformUi 没有对应控件，属本库补充。</para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Text")]
    [DefaultEvent("LineActivated")]
    [TemplatePart(Name = "PART_Scroll", Type = typeof(ScrollViewer))]
    [TemplatePart(Name = "PART_Toolbar", Type = typeof(FrameworkElement))]
    [TemplatePart(Name = "PART_AutoScroll", Type = typeof(ToggleButton))]
    [TemplatePart(Name = "PART_Copy", Type = typeof(ButtonBase))]
    [TemplatePart(Name = "PART_Clear", Type = typeof(ButtonBase))]
    [TemplatePart(Name = "PART_Status", Type = typeof(TextBlock))]
    [Description("Fluent 流式终端：文本流按行自绘，支持 ANSI 颜色、回车覆写、上限裁剪与复制导出。")]
    public class FluentConsole : Control
    {
        /// <summary>滚动宿主的模板部件名。</summary>
        public const string PartScroll = "PART_Scroll";

        /// <summary>工具条容器的模板部件名。</summary>
        public const string PartToolbar = "PART_Toolbar";

        /// <summary>跟随开关的模板部件名。</summary>
        public const string PartAutoScroll = "PART_AutoScroll";

        /// <summary>复制按钮的模板部件名。</summary>
        public const string PartCopy = "PART_Copy";

        /// <summary>清空按钮的模板部件名。</summary>
        public const string PartClear = "PART_Clear";

        /// <summary>行数状态文字的模板部件名。</summary>
        public const string PartStatus = "PART_Status";

        /// <summary>默认行高（DIP）。</summary>
        public const double DefaultRowHeight = 20;

        private const char Esc = '\u001b';
        private const double PillWidth = 3;
        private const double ColumnGap = 8;
        private const double BottomEpsilon = 1.5;
        private const double CaretWidth = 7;

        private readonly List<ConsoleLine> _lines = new List<ConsoleLine>();
        private readonly SortedSet<int> _selected = new SortedSet<int>();
        private readonly StringBuilder _plain = new StringBuilder();

        private LogRowSurface _surface;
        private ScrollViewer _scroll;
        private FrameworkElement _toolbar;
        private ToggleButton _autoToggle;
        private ButtonBase _copyButton;
        private ButtonBase _clearButton;
        private TextBlock _statusText;
        private DispatcherTimer _caretTimer;

        private ConsoleLine _open;
        private SgrState _carry;
        private int _anchor = -1;
        private int _focus = -1;
        private int _hover = -1;
        private int _trimmed;
        private int _publishedCount = -1;
        private int _publishedSingle = -2;
        private bool _followingQueued;
        private bool _holdQueued;
        private double _holdOffset;
        private bool _keyboardFocus;
        private bool _caretOn = true;
        private bool _caretRunning;
        private bool _metricsDirty = true;

        private double _textSize;
        private double _numberWidth;
        private double _timeWidth;
        private FontFamily _uiFamily;
        private FontFamily _monoFamily = FluentTypography.Text;

        static FluentConsole()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentConsole), new FrameworkPropertyMetadata(typeof(FluentConsole)));
            FocusableProperty.OverrideMetadata(typeof(FluentConsole), new FrameworkPropertyMetadata(true));
        }

        /// <summary>造一个空的终端面。</summary>
        public FluentConsole()
        {
            // 焦点框自绘（PaintRow 里那圈），本地空值挡住宿主样式塞进来的 WPF 默认虚线框
            FocusVisualStyle = null;
            ApplicationThemeManager.EnsureInstalled(this);
            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                RestartCaret();
            };
            Unloaded += delegate
            {
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                StopCaret();
            };
            IsVisibleChanged += delegate { RestartCaret(); };
        }

        /// <summary>常驻行数上限，超了从最早一行开始丢。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2000)]
        [Description("行数上限，超出后先进先出裁剪。")]
        public static readonly DependencyProperty MaxLinesProperty = DependencyProperty.Register(
            "MaxLines",
            typeof(int),
            typeof(FluentConsole),
            new PropertyMetadata(2000, OnMaxLinesChanged, CoerceAtLeastOne));

        public int MaxLines
        {
            get { return (int)GetValue(MaxLinesProperty); }
            set { SetValue(MaxLinesProperty, value); }
        }

        /// <summary>是否始终跟在最新一行后面。用户往上滚会自动脱离，滚回底部重新咬住。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("自动跟随最后一行。")]
        public static readonly DependencyProperty IsAutoScrollProperty = DependencyProperty.Register(
            "IsAutoScroll",
            typeof(bool),
            typeof(FluentConsole),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsAutoScrollChanged));

        public bool IsAutoScroll
        {
            get { return (bool)GetValue(IsAutoScrollProperty); }
            set { SetValue(IsAutoScrollProperty, value); }
        }

        /// <summary>单行高度（DIP），夹在 12 到 64。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultRowHeight)]
        [Description("行高。")]
        public static readonly DependencyProperty RowHeightProperty = DependencyProperty.Register(
            "RowHeight",
            typeof(double),
            typeof(FluentConsole),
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
            typeof(FluentConsole),
            new PropertyMetadata(new CornerRadius(4)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>转义序列策略。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentConsoleAnsi.Parse)]
        [Description("怎么处理 ANSI 转义序列：原样、剥掉、剥掉并上色。")]
        public static readonly DependencyProperty AnsiRenderingProperty = DependencyProperty.Register(
            "AnsiRendering",
            typeof(FluentConsoleAnsi),
            typeof(FluentConsole),
            new PropertyMetadata(FluentConsoleAnsi.Parse, OnPaintOptionChanged));

        public FluentConsoleAnsi AnsiRendering
        {
            get { return (FluentConsoleAnsi)GetValue(AnsiRenderingProperty); }
            set { SetValue(AnsiRenderingProperty, value); }
        }

        /// <summary>用等宽字族排版（终端的列对齐靠它）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("等宽字体。")]
        public static readonly DependencyProperty MonospaceProperty = DependencyProperty.Register(
            "Monospace",
            typeof(bool),
            typeof(FluentConsole),
            new PropertyMetadata(true, OnLayoutOptionChanged));

        public bool Monospace
        {
            get { return (bool)GetValue(MonospaceProperty); }
            set { SetValue(MonospaceProperty, value); }
        }

        /// <summary>左边画一列行号（被裁掉的不占号，序号连续）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("显示行号。")]
        public static readonly DependencyProperty ShowLineNumbersProperty = DependencyProperty.Register(
            "ShowLineNumbers",
            typeof(bool),
            typeof(FluentConsole),
            new PropertyMetadata(false, OnLayoutOptionChanged));

        public bool ShowLineNumbers
        {
            get { return (bool)GetValue(ShowLineNumbersProperty); }
            set { SetValue(ShowLineNumbersProperty, value); }
        }

        /// <summary>每行前面打一个时间戳，取该行第一次被写入的时刻。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("显示行时间戳。")]
        public static readonly DependencyProperty ShowTimestampProperty = DependencyProperty.Register(
            "ShowTimestamp",
            typeof(bool),
            typeof(FluentConsole),
            new PropertyMetadata(false, OnLayoutOptionChanged));

        public bool ShowTimestamp
        {
            get { return (bool)GetValue(ShowTimestampProperty); }
            set { SetValue(ShowTimestampProperty, value); }
        }

        /// <summary>行时间戳的格式串。</summary>
        [Category("Fluent UI")]
        [DefaultValue("HH:mm:ss.fff")]
        [Localizable(false)]
        [Description("时间戳格式串。")]
        public static readonly DependencyProperty TimestampFormatProperty = DependencyProperty.Register(
            "TimestampFormat",
            typeof(string),
            typeof(FluentConsole),
            new PropertyMetadata("HH:mm:ss.fff", OnLayoutOptionChanged));

        public string TimestampFormat
        {
            get { return (string)GetValue(TimestampFormatProperty); }
            set { SetValue(TimestampFormatProperty, value); }
        }

        /// <summary>在没写完的末行末尾画光标方块；闪不闪跟系统「动画效果」开关，关掉时常亮。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示光标。")]
        public static readonly DependencyProperty ShowCaretProperty = DependencyProperty.Register(
            "ShowCaret",
            typeof(bool),
            typeof(FluentConsole),
            new PropertyMetadata(true, OnShowCaretChanged));

        public bool ShowCaret
        {
            get { return (bool)GetValue(ShowCaretProperty); }
            set { SetValue(ShowCaretProperty, value); }
        }

        /// <summary>内置工具条（跟随、复制、清空、行数）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示内置工具条。")]
        public static readonly DependencyProperty ShowToolbarProperty = DependencyProperty.Register(
            "ShowToolbar",
            typeof(bool),
            typeof(FluentConsole),
            new PropertyMetadata(true, OnShowToolbarChanged));

        public bool ShowToolbar
        {
            get { return (bool)GetValue(ShowToolbarProperty); }
            set { SetValue(ShowToolbarProperty, value); }
        }

        /// <summary>没有内容时的占位文字，留空走 <c>UiText</c> 的 <c>ConsoleEmpty</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("空态提示文字。")]
        public static readonly DependencyProperty EmptyMessageProperty = DependencyProperty.Register(
            "EmptyMessage",
            typeof(string),
            typeof(FluentConsole),
            new PropertyMetadata(string.Empty, OnPaintOptionChanged));

        public string EmptyMessage
        {
            get { return (string)GetValue(EmptyMessageProperty); }
            set { SetValue(EmptyMessageProperty, value); }
        }

        private static readonly DependencyPropertyKey LineCountPropertyKey = DependencyProperty.RegisterReadOnly(
            "LineCount", typeof(int), typeof(FluentConsole), new PropertyMetadata(0));

        /// <summary>当前行数（含还没换行的末行，不含被裁掉的）。</summary>
        public static readonly DependencyProperty LineCountProperty = LineCountPropertyKey.DependencyProperty;

        public int LineCount
        {
            get { return (int)GetValue(LineCountProperty); }
        }

        private static readonly DependencyPropertyKey TrimmedLinesPropertyKey = DependencyProperty.RegisterReadOnly(
            "TrimmedLines", typeof(int), typeof(FluentConsole), new PropertyMetadata(0));

        /// <summary>从建好到现在被上限裁掉的行数，只增不减。</summary>
        public static readonly DependencyProperty TrimmedLinesProperty = TrimmedLinesPropertyKey.DependencyProperty;

        public int TrimmedLines
        {
            get { return (int)GetValue(TrimmedLinesProperty); }
        }

        private static readonly DependencyPropertyKey SelectedLinePropertyKey = DependencyProperty.RegisterReadOnly(
            "SelectedLine", typeof(int), typeof(FluentConsole), new PropertyMetadata(-1));

        /// <summary>单选时那一行的下标；多选或没有选中是 -1。</summary>
        public static readonly DependencyProperty SelectedLineProperty = SelectedLinePropertyKey.DependencyProperty;

        public int SelectedLine
        {
            get { return (int)GetValue(SelectedLineProperty); }
        }

        private static readonly DependencyPropertyKey HasOpenLinePropertyKey = DependencyProperty.RegisterReadOnly(
            "HasOpenLine", typeof(bool), typeof(FluentConsole), new PropertyMetadata(false));

        /// <summary>末行是否还没换行（即是否有一段正在写的内容）——模板用它点亮「流还在写」的提示。</summary>
        public static readonly DependencyProperty HasOpenLineProperty = HasOpenLinePropertyKey.DependencyProperty;

        public bool HasOpenLine
        {
            get { return (bool)GetValue(HasOpenLineProperty); }
        }

        /// <summary>双击某行或在该行上按 Enter 时广播。</summary>
        public static readonly RoutedEvent LineActivatedEvent = EventManager.RegisterRoutedEvent(
            "LineActivated", RoutingStrategy.Bubble, typeof(FluentConsoleLineEventHandler), typeof(FluentConsole));

        [Category("Behavior")]
        [Description("双击某一行，或在该行上按回车。")]
        public event FluentConsoleLineEventHandler LineActivated
        {
            add { AddHandler(LineActivatedEvent, value); }
            remove { RemoveHandler(LineActivatedEvent, value); }
        }

        /// <summary>选中行集合变化后广播。</summary>
        public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
            "SelectionChanged", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(FluentConsole));

        [Category("Behavior")]
        [Description("选中行集合变化。")]
        public event RoutedEventHandler SelectionChanged
        {
            add { AddHandler(SelectionChangedEvent, value); }
            remove { RemoveHandler(SelectionChangedEvent, value); }
        }

        /// <summary>因上限裁掉行后广播，参数带这次裁掉的行数。</summary>
        public static readonly RoutedEvent LinesTrimmedEvent = EventManager.RegisterRoutedEvent(
            "LinesTrimmed", RoutingStrategy.Bubble, typeof(EventHandler<FluentLogTrimmedEventArgs>), typeof(FluentConsole));

        [Category("Behavior")]
        [Description("上限裁剪掉了最早的若干行。")]
        public event EventHandler<FluentLogTrimmedEventArgs> LinesTrimmed
        {
            add { AddHandler(LinesTrimmedEvent, value); }
            remove { RemoveHandler(LinesTrimmedEvent, value); }
        }

        /// <summary>
        /// 全部行的纯文本（转义序列已在写入时处理掉）。
        /// 赋值等价于先 <see cref="Clear" /> 再 <see cref="AppendText(string)" />，适合宿主整段塞历史输出。
        /// </summary>
        [Category("Fluent UI")]
        [Localizable(false)]
        [Description("终端全文；赋值会先清空再按文本流重填。")]
        public string Text
        {
            get { return GetText(); }
            set
            {
                Clear();
                AppendText(FluentLogLevel.Info, value);
            }
        }

        /// <summary>选中的行下标，按行序。</summary>
        public IList<int> SelectedIndexes
        {
            get { return new List<int>(_selected); }
        }

        /// <summary>取某一行的纯文本，越界返回 null。</summary>
        /// <param name="index">行下标。</param>
        /// <returns>该行文本。</returns>
        public string LineAt(int index)
        {
            return index >= 0 && index < _lines.Count ? _lines[index].Plain.ToString() : null;
        }

        /// <summary>把全部行拼成文本，行分隔用 <see cref="Environment.NewLine" />。</summary>
        /// <returns>多行文本。</returns>
        public string GetText()
        {
            _plain.Clear();
            for (int i = 0; i < _lines.Count; i++)
            {
                if (i > 0)
                {
                    _plain.Append(Environment.NewLine);
                }

                _plain.Append(_lines[i].Plain);
            }

            return _plain.ToString();
        }

        /// <summary>选中行的文本，一行一条。</summary>
        /// <returns>多行文本；没有选中时是空串。</returns>
        public string GetSelectedText()
        {
            _plain.Clear();
            foreach (int index in _selected)
            {
                if (index < 0 || index >= _lines.Count)
                {
                    continue;
                }

                if (_plain.Length > 0)
                {
                    _plain.Append(Environment.NewLine);
                }

                _plain.Append(_lines[index].Plain);
            }

            return _plain.ToString();
        }

        /// <summary>追加一段文本流：不遇换行不会另起一行，<c>\r</c> 覆写当前行。</summary>
        /// <param name="level">该段的级别，只影响没有 ANSI 颜色时的默认前景色。</param>
        /// <param name="text">文本，null 或空串忽略。</param>
        public void AppendText(FluentLogLevel level, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)(() => AppendText(level, text)));
                return;
            }

            Write(level, text);
        }

        /// <summary>按 <see cref="FluentLogLevel.Info" /> 追加一段文本流。</summary>
        /// <param name="text">文本。</param>
        public void AppendText(string text)
        {
            AppendText(FluentLogLevel.Info, text);
        }

        /// <summary>追加一行（末尾补换行，让下一次写入落到新行）。</summary>
        /// <param name="level">级别。</param>
        /// <param name="text">文本，可空。</param>
        public void WriteLine(FluentLogLevel level, string text)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)(() => WriteLine(level, text)));
                return;
            }

            if (!string.IsNullOrEmpty(text))
            {
                Write(level, text);
            }

            CloseLine(level);
        }

        /// <summary>按 <see cref="FluentLogLevel.Info" /> 追加一行。</summary>
        /// <param name="text">文本，可空。</param>
        public void WriteLine(string text)
        {
            WriteLine(FluentLogLevel.Info, text);
        }

        /// <summary>追加一行 <see cref="FluentLogLevel.Error" />：给 <c>catch</c> 里直接甩异常文本用。</summary>
        /// <param name="exception">异常，null 忽略。</param>
        public void AppendException(Exception exception)
        {
            if (exception == null)
            {
                return;
            }

            WriteLine(FluentLogLevel.Error, exception.ToString());
        }

        /// <summary>清空全部行与裁剪计数。</summary>
        public void Clear()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)Clear);
                return;
            }

            _lines.Clear();
            _open = null;
            _carry = default(SgrState);
            SetValue(HasOpenLinePropertyKey, false);
            _selected.Clear();
            _anchor = _focus = _hover = -1;
            _trimmed = 0;
            _publishedCount = -1;
            _publishedSingle = -2;
            PublishSelection();
            UpdateCounts();
            RefreshSurface();
            RestartCaret();
        }

        /// <summary>把选中的行放进剪贴板；没有选中时什么都不做。</summary>
        public void CopySelectedToClipboard()
        {
            string text = GetSelectedText();
            if (text.Length > 0)
            {
                LogClipboard.SetText(text);
            }
        }

        /// <summary>把全部行放进剪贴板。</summary>
        public void CopyAllToClipboard()
        {
            string text = GetText();
            if (text.Length > 0)
            {
                LogClipboard.SetText(text);
            }
        }

        /// <summary>导出全部行，UTF-8 带签名（Excel 直接双击能认中文）。</summary>
        /// <param name="path">目标文件路径。</param>
        /// <returns>写出的行数。</returns>
        public int ExportTo(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("导出路径不能为空。", "path");
            }

            File.WriteAllText(path, GetText(), new UTF8Encoding(true));
            return _lines.Count;
        }

        /// <summary>滚到最后一行。</summary>
        public void ScrollToEnd()
        {
            UpdateLayout();
            if (_scroll != null)
            {
                _scroll.ScrollToEnd();

                // 钉位回调可能还在队列里，把目标偏移一起挪到底，否则它会把刚跳到位的视口拽回去
                _holdOffset = _scroll.VerticalOffset;
            }
        }

        /// <summary>把某一行滚进视口并选中它。</summary>
        /// <param name="index">行下标。</param>
        /// <returns>是否命中。</returns>
        public bool BringLineIntoView(int index)
        {
            if (index < 0 || index >= _lines.Count)
            {
                return false;
            }

            _selected.Clear();
            _selected.Add(index);
            _anchor = index;
            _focus = index;
            PublishSelection();
            EnsureVisible(index);
            RepaintRows();
            return true;
        }

        /// <summary>选中全部行。</summary>
        public void SelectAllLines()
        {
            _selected.Clear();
            for (int i = 0; i < _lines.Count; i++)
            {
                _selected.Add(i);
            }

            _anchor = _lines.Count - 1;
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
            _publishedCount = -1;
            PublishSelection();
            RepaintRows();
        }

        /// <summary>
        /// 拿一个能当 <see cref="TextWriter" /> 用的写入目标（<c>Console.SetOut</c>、
        /// <c>process.StandardOutput</c> 的读取循环之类）：按换行落行，按 <c>\r</c> 覆写末行，
        /// 非 UI 线程写入会转投到终端的调度器。
        /// </summary>
        /// <param name="level">落到终端时用的级别。</param>
        /// <returns>写入目标。</returns>
        public TextWriter CreateTextWriter(FluentLogLevel level = FluentLogLevel.Info)
        {
            return new ConsoleTextWriter(this, level);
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
            _surface = new LogRowSurface(delegate { return _lines.Count == 0 ? 1 : _lines.Count; }, delegate { return RowHeight; }, PaintRow);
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

            _autoToggle = GetTemplateChild(PartAutoScroll) as ToggleButton;
            if (_autoToggle != null)
            {
                _autoToggle.Content = FluentTypography.Glyph((int)SymbolRegular.ArrowSync20);
                _autoToggle.ToolTip = UiText.Get("LogFollow");
                _autoToggle.IsChecked = IsAutoScroll;
                _autoToggle.Click += delegate { IsAutoScroll = _autoToggle.IsChecked == true; };
            }

            _copyButton = GetTemplateChild(PartCopy) as ButtonBase;
            if (_copyButton != null)
            {
                _copyButton.Content = FluentTypography.Glyph((int)SymbolRegular.Copy20);
                _copyButton.ToolTip = UiText.Get("LogCopy");
                _copyButton.Click += delegate { CopyAllToClipboard(); };
            }

            _clearButton = GetTemplateChild(PartClear) as ButtonBase;
            if (_clearButton != null)
            {
                _clearButton.Content = FluentTypography.Glyph((int)SymbolRegular.Delete20);
                _clearButton.ToolTip = UiText.Get("LogClear");
                _clearButton.Click += delegate { Clear(); };
            }

            _statusText = GetTemplateChild(PartStatus) as TextBlock;

            _metricsDirty = true;
            UpdateCounts();
            if (IsAutoScroll)
            {
                ScrollToEnd();
            }
        }

        /// <summary>键盘：上下移行、翻页、跳两端、Ctrl+A 全选、Ctrl+C 复制、Enter 激活、Esc 取消选中。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            _keyboardFocus = true;
            if (_lines.Count == 0)
            {
                if (e.Key == Key.Escape)
                {
                    ClearSelection();
                }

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
                MoveFocus(_lines.Count - 1, extend);
            }
            else if (e.Key == Key.A && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                SelectAllLines();
            }
            else if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                if (_selected.Count > 0)
                {
                    CopySelectedToClipboard();
                }
                else
                {
                    CopyAllToClipboard();
                }
            }
            else if (e.Key == Key.Enter)
            {
                RaiseActivated(_focus);
            }
            else if (e.Key == Key.Escape)
            {
                ClearSelection();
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
                _publishedCount = -1;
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

            _publishedCount = -1;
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
                RepaintRows();
            }

            if (!IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed || index < 0)
            {
                return;
            }

            SelectRange(_anchor < 0 ? index : _anchor, index);
            _publishedCount = -1;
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

        /// <summary>指针移出控件时清掉悬停底色。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1)
            {
                _hover = -1;
                RepaintRows();
            }
        }

        /// <summary>为辅助技术暴露列表语义与当前状态。</summary>
        /// <returns>终端面的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentConsoleAutomationPeer(this);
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

                double rowHeight = RowHeight;
                if (rowHeight <= 0)
                {
                    return;
                }

                int rows = _lines.Count == 0 ? 1 : _lines.Count;
                int last = Math.Min(rows - 1, (int)(ActualHeight / rowHeight));
                for (int index = 0; index <= last; index++)
                {
                    PaintRow(drawingContext, index, new Rect(0, index * rowHeight, ActualWidth, rowHeight));
                }
            }
        }

        /// <summary>供对等体朗读的状态文字。</summary>
        internal string StatusTextForPeer
        {
            get { return BuildStatusText(); }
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

            if (value < 12)
            {
                return 12.0;
            }

            return value > 64 ? 64.0 : value;
        }

        private static void OnMaxLinesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentConsole)d).TrimToLimit();
        }

        private static void OnIsAutoScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentConsole console = (FluentConsole)d;
            if (console._autoToggle != null)
            {
                console._autoToggle.IsChecked = console.IsAutoScroll;
            }

            if (console.IsAutoScroll)
            {
                console.ScrollToEnd();
            }
        }

        private static void OnRowHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentConsole console = (FluentConsole)d;
            if (console._surface != null)
            {
                console._surface.Refresh();
            }

            console.InvalidateVisual();
        }

        private static void OnLayoutOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentConsole console = (FluentConsole)d;
            console._metricsDirty = true;
            console.RepaintRows();
        }

        private static void OnPaintOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentConsole)d).RepaintRows();
        }

        private static void OnShowCaretChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentConsole console = (FluentConsole)d;
            console.RestartCaret();
            console.RepaintRows();
        }

        private static void OnShowToolbarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentConsole console = (FluentConsole)d;
            if (console._toolbar != null)
            {
                console._toolbar.Visibility = console.ShowToolbar ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            _metricsDirty = true;
            RepaintRows();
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

            // 内容变高不算用户上翻，否则每来一行都会把跟随踢掉
            if (IsAutoScroll && !atBottom && e.ExtentHeightChange == 0 && e.VerticalChange < 0)
            {
                SetCurrentValue(IsAutoScrollProperty, false);
            }
            // 内容变高时滚动宿主会顺手把偏移推到新的底部，那不算用户滚回底部，不能据此咬回跟随
            else if (!IsAutoScroll && atBottom && (e.ExtentHeightChange < 0 || (e.ExtentHeightChange == 0 && e.VerticalChange > 0)))
            {
                SetCurrentValue(IsAutoScrollProperty, true);
            }
        }

        private double ViewportHeight
        {
            get { return _scroll != null && _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : ActualHeight; }
        }

        private void Write(FluentLogLevel level, string text)
        {
            OpenLine(level);
            FluentConsoleAnsi mode = AnsiRendering;
            SgrState sgr = _carry;
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == Esc && mode != FluentConsoleAnsi.Off)
                {
                    int length;
                    string sequence = ReadEscape(text, i, out length);
                    if (mode == FluentConsoleAnsi.Parse && sequence.Length > 0)
                    {
                        sgr.Apply(sequence);
                    }

                    i += length;
                    continue;
                }

                if (c == '\n')
                {
                    _carry = sgr;
                    CloseLine(level);
                    i++;
                    continue;
                }

                if (c == '\r')
                {
                    // 终端语义里 \r 是回到行首覆写：进度条整行刷新靠它，\r\n 仍等价于换行
                    _carry = sgr;
                    if (_open == null)
                    {
                        OpenLine(level);
                    }

                    _open.Reset();
                    i++;
                    continue;
                }

                if (c == '\u0000' || c == '\u0007' || c == '\b')
                {
                    i++;
                    continue;
                }

                if (_open == null)
                {
                    // 换行后先不占行：留一行空行会让末尾的忙碌点长亮，也会让行数虚高
                    OpenLine(level);
                }

                string piece = c == '\t' ? "    " : c.ToString();
                _open.Append(piece, sgr.Foreground, level);

                if (sgr.Bold)
                {
                    _open.Bold = true;
                }

                i++;
            }

            _carry = sgr;
            QueueFollow();
            UpdateCounts();
            RefreshSurface();
            RestartCaret();
        }

        private void OpenLine(FluentLogLevel level)
        {
            if (_open != null)
            {
                return;
            }

            _open = new ConsoleLine(level);
            _open.Sgr = _carry;
            _lines.Add(_open);
            SetValue(HasOpenLinePropertyKey, true);
            TrimToLimit();
        }

        private void CloseLine(FluentLogLevel level)
        {
            OpenLine(level);
            _open.Closed = true;
            _open = null;
            SetValue(HasOpenLinePropertyKey, false);
            QueueFollow();
            UpdateCounts();
            RefreshSurface();
            RestartCaret();
        }

        /// <summary>
        /// 取一段转义序列：<paramref name="start" /> 指向 <c>ESC</c>，返回 CSI 的参数加终结符
        /// （非 SGR 或非颜色序列返回空串表示只吞不用），<paramref name="length" /> 是连 <c>ESC</c> 一起吃掉的字符数。
        /// </summary>
        private static string ReadEscape(string text, int start, out int length)
        {
            int i = start + 1;
            if (i >= text.Length)
            {
                length = 1;
                return string.Empty;
            }

            if (text[i] == '[')
            {
                int from = i + 1;
                i++;
                while (i < text.Length && (text[i] < '@' || text[i] > '~'))
                {
                    i++;
                }

                if (i >= text.Length)
                {
                    length = i - start;
                    return string.Empty;
                }

                length = i + 1 - start;
                return text[i] == 'm' && i > from ? text.Substring(from, i - from + 1) : string.Empty;
            }

            if (text[i] == ']')
            {
                // OSC：一直吃到 BEL 或 ESC \，本控件不消费其内容（窗口标题之类）
                i++;
                while (i < text.Length)
                {
                    if (text[i] == '\u0007')
                    {
                        length = i + 1 - start;
                        return string.Empty;
                    }

                    if (text[i] == Esc && i + 1 < text.Length && text[i + 1] == '\\')
                    {
                        length = i + 2 - start;
                        return string.Empty;
                    }

                    i++;
                }

                length = i - start;
                return string.Empty;
            }

            length = Math.Min(2, text.Length - start);
            return string.Empty;
        }

        private void TrimToLimit()
        {
            int max = MaxLines < 1 ? 1 : MaxLines;
            int excess = _lines.Count - max;
            if (excess <= 0)
            {
                return;
            }

            _lines.RemoveRange(0, excess);
            _trimmed += excess;

            // 行下标整体前移：选中跟着挪，挪出边界的丢掉
            var moved = new List<int>(_selected.Count);
            foreach (int index in _selected)
            {
                int next = index - excess;
                if (next >= 0)
                {
                    moved.Add(next);
                }
            }

            _selected.Clear();
            for (int i = 0; i < moved.Count; i++)
            {
                _selected.Add(moved[i]);
            }

            _anchor = Shift(_anchor, excess);
            _focus = Shift(_focus, excess);
            _hover = Shift(_hover, excess);
            _publishedCount = -1;
            _publishedSingle = -2;
            PublishSelection();
            SetValue(TrimmedLinesPropertyKey, _trimmed);
            RaiseEvent(new FluentLogTrimmedEventArgs(LinesTrimmedEvent, this, excess));
        }

        private static int Shift(int index, int by)
        {
            return index < 0 ? index : index - by;
        }

        private void QueueFollow()
        {
            if (!IsAutoScroll)
            {
                QueueHold();
                return;
            }

            if (_followingQueued)
            {
                return;
            }

            _followingQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)FollowToEnd);
        }

        /// <summary>关掉跟随后把视口按在当前位置：贴底时布局跑完 WPF 会自己把偏移推到底，得纠回来。</summary>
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
            if (IsAutoScroll && _scroll != null)
            {
                _scroll.ScrollToEnd();
            }
        }

        private void UpdateCounts()
        {
            SetValue(LineCountPropertyKey, _lines.Count);
            SetValue(TrimmedLinesPropertyKey, _trimmed);
            if (_statusText != null)
            {
                _statusText.Text = BuildStatusText();
            }
        }

        private string BuildStatusText()
        {
            string text = UiText.Format("ConsoleStatus", _lines.Count);
            if (_trimmed > 0)
            {
                text += " · " + UiText.Format("ConsoleTrimmed", _trimmed);
            }

            return text;
        }

        private void RefreshSurface()
        {
            if (_surface != null)
            {
                _surface.Refresh();
                return;
            }

            InvalidateVisual();
        }

        private void RepaintRows()
        {
            if (_surface != null)
            {
                _surface.Repaint();
            }

            InvalidateVisual();
        }

        private void RestartCaret()
        {
            if (!ShowCaret || !IsVisible || !IsLoaded || _open == null || !SystemParameters.ClientAreaAnimation)
            {
                StopCaret();
                _caretOn = true;
                return;
            }

            if (_caretTimer == null)
            {
                _caretTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(530) };
                _caretTimer.Tick += delegate
                {
                    if (_open == null)
                    {
                        StopCaret();
                        return;
                    }

                    _caretOn = !_caretOn;
                    RepaintRows();
                };
            }

            if (_caretRunning)
            {
                return;
            }

            _caretRunning = true;
            _caretOn = true;
            _caretTimer.Start();
        }

        private void StopCaret()
        {
            if (_caretTimer != null && _caretRunning)
            {
                _caretTimer.Stop();
            }

            _caretRunning = false;
        }

        private void EnsureMetrics()
        {
            double size = FontSize > 0 ? FontSize : FluentTypography.BodySize;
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

            _numberWidth = ShowLineNumbers ? Measure("888888", _monoFamily, FontWeights.Normal) + 6 : 0;
            _timeWidth = ShowTimestamp
                ? Measure(new DateTime(2001, 1, 1, 23, 59, 59, 999).ToString(TimestampFormat, CultureInfo.CurrentCulture), _monoFamily, FontWeights.Normal) + 6
                : 0;
        }

        private double Measure(string sample, FontFamily family, FontWeight weight)
        {
            FormattedText formatted = FluentPainting.Text(sample, Brushes.Black, family, _textSize, weight, 4096, TextAlignment.Left, this);
            return Math.Ceiling(formatted.WidthIncludingTrailingWhitespace);
        }

        private void PaintRow(DrawingContext drawingContext, int index, Rect row)
        {
            EnsureMetrics();
            FluentPalette palette = ApplicationThemeManager.Palette;

            if (_lines.Count == 0)
            {
                string empty = string.IsNullOrEmpty(EmptyMessage) ? UiText.Get("ConsoleEmpty") : EmptyMessage;
                DrawSpan(drawingContext, empty, palette.TextFillTertiaryBrush, new Rect(0, row.Y, row.Width, row.Height), _uiFamily, FontWeights.Normal, TextAlignment.Center);
                return;
            }

            if (index >= _lines.Count)
            {
                return;
            }

            ConsoleLine line = _lines[index];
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

            double x = body.X + 4;
            Brush neutral = palette.TextFillTertiaryBrush;
            if (ShowLineNumbers)
            {
                DrawSpan(drawingContext, (_trimmed + index + 1).ToString(CultureInfo.InvariantCulture), neutral,
                    new Rect(x, row.Y, _numberWidth, row.Height), _monoFamily, FontWeights.Normal, TextAlignment.Right);
                x += _numberWidth + ColumnGap;
            }

            if (ShowTimestamp)
            {
                DrawSpan(drawingContext, line.Stamp.ToString(TimestampFormat, CultureInfo.CurrentCulture), neutral,
                    new Rect(x, row.Y, _timeWidth, row.Height), _monoFamily, FontWeights.Normal, TextAlignment.Left);
                x += _timeWidth + ColumnGap;
            }

            if (selected)
            {
                var pill = new Rect(body.X + 1, row.Y + (row.Height - 14) / 2, PillWidth, 14);
                FluentPainting.FillRoundedRect(drawingContext, palette.SystemAccentColorPrimaryBrush, pill, 1.5);
            }

            double right = body.Right - 4;
            bool caret = ShowCaret && ReferenceEquals(line, _open) && _caretOn;
            double budget = Math.Max(8, right - x - (caret ? CaretWidth + 1 : 0));
            double drawn = PaintRuns(drawingContext, line, new Rect(x, row.Y, budget, row.Height), palette);
            if (caret)
            {
                var block = new Rect(Math.Min(right - CaretWidth, x + drawn), row.Y + (row.Height - 14) / 2, CaretWidth, 14);
                FluentPainting.FillRoundedRect(drawingContext, palette.TextFillSecondaryBrush, block, 1);
            }

            if (_keyboardFocus && index == _focus)
            {
                FluentPainting.DrawFocusVisual(drawingContext, palette, body, FluentMetrics.ControlSmallCornerRadius);
            }
        }

        /// <summary>画一行的文本段，返回实际占用宽度（光标要落在末尾）。多段超出可视区的部分靠裁剪收边。</summary>
        private double PaintRuns(DrawingContext drawingContext, ConsoleLine line, Rect area, FluentPalette palette)
        {
            List<ConsoleRun> runs = line.RunsForPaint();
            if (runs.Count == 0)
            {
                return 0;
            }

            bool dark = palette.Theme == ApplicationTheme.Dark;
            FontWeight weight = line.Bold ? FontWeights.SemiBold : FontWeights.Normal;
            if (runs.Count == 1)
            {
                ConsoleRun only = runs[0];
                FormattedText text = FluentPainting.Text(Flatten(only.Text), InkFor(palette, dark, only.Color, line.Level), _monoFamily, _textSize, weight, area.Width, TextAlignment.Left, this);
                drawingContext.DrawText(text, new Point(area.X, area.Y + Math.Max(0, (area.Height - text.Height) / 2)));
                return Math.Min(area.Width, Math.Ceiling(text.WidthIncludingTrailingWhitespace));
            }

            double x = area.X;
            drawingContext.PushClip(new RectangleGeometry(area));
            try
            {
                for (int i = 0; i < runs.Count; i++)
                {
                    ConsoleRun run = runs[i];
                    if (run.Text.Length == 0)
                    {
                        continue;
                    }

                    FormattedText text = FluentPainting.Text(Flatten(run.Text), InkFor(palette, dark, run.Color, line.Level), _monoFamily, _textSize, weight, 102400, TextAlignment.Left, this);
                    drawingContext.DrawText(text, new Point(x, area.Y + Math.Max(0, (area.Height - text.Height) / 2)));
                    x += Math.Ceiling(text.WidthIncludingTrailingWhitespace);
                    if (x > area.Right)
                    {
                        break;
                    }
                }
            }
            finally
            {
                drawingContext.Pop();
            }

            return Math.Min(area.Width, x - area.X);
        }

        private Brush InkFor(FluentPalette palette, bool dark, int argb, FluentLogLevel level)
        {
            if (argb != 0)
            {
                return ConsolePalette.Brush(argb, dark);
            }

            return level == FluentLogLevel.Info ? palette.TextFillPrimaryBrush : FluentLogLevelVisuals.Foreground(palette, level);
        }

        private static string Flatten(string text)
        {
            return text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0 || text.IndexOf('\t') >= 0 ? FluentLogEntry.Flatten(text) : text;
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

        private void PublishSelection()
        {
            int single = _selected.Count == 1 ? First(_selected) : -1;
            if (single == _publishedSingle && _selected.Count == _publishedCount)
            {
                return;
            }

            _publishedSingle = single;
            _publishedCount = _selected.Count;
            SetValue(SelectedLinePropertyKey, single);
            RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
        }

        private static int First(SortedSet<int> values)
        {
            foreach (int value in values)
            {
                return value;
            }

            return -1;
        }

        private void RaiseActivated(int index)
        {
            string text = index >= 0 && index < _lines.Count ? _lines[index].Plain.ToString() : null;
            RaiseEvent(new FluentConsoleLineEventArgs(LineActivatedEvent, this, index, text));
        }

        private void MoveFocus(int target, bool extend)
        {
            int count = _lines.Count;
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
            _publishedCount = -1;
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
            int high = Math.Min(_lines.Count - 1, Math.Max(from, to));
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

        private int RowAt(MouseEventArgs e)
        {
            return HitRow(e.GetPosition(this));
        }

        /// <summary>控件坐标落在哪一行（行面在模板里的偏移与滚动量一并换算）。</summary>
        private int HitRow(Point controlPoint)
        {
            double rowHeight = RowHeight;
            if (_lines.Count == 0 || rowHeight <= 0)
            {
                return -1;
            }

            if (_surface == null)
            {
                return RowFromY(controlPoint.Y, rowHeight);
            }

            // 行画在行面里，滚动偏移要在坐标换算里一并算掉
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
            return index >= _lines.Count ? -1 : index;
        }

        /// <summary>一行：同色文本段、纯文本镜像、级别与创建时刻。</summary>
        internal sealed class ConsoleLine
        {
            internal readonly List<ConsoleRun> Runs = new List<ConsoleRun>();
            internal readonly StringBuilder Plain = new StringBuilder();
            private StringBuilder _tail;
            private int _tailColor;
            internal readonly DateTime Stamp = DateTime.Now;
            internal FluentLogLevel Level;
            internal bool Bold;
            internal bool Closed;
            internal SgrState Sgr;

            internal ConsoleLine(FluentLogLevel level)
            {
                Level = level;
            }

            internal void Reset()
            {
                Runs.Clear();
                Plain.Clear();
                _tail = null;
                Bold = false;
            }

            /// <summary>
            /// 追加一段文本。同色文本先进 <c>_tail</c> 缓冲，换色或结清时才落成 <see cref="ConsoleRun" />：
            /// 早先是把尾巴字符串 <c>+=</c> 一下，宿主逐字符写入时每次都要重抄整段，一段 6 万字符能拖到 0.4 秒，
            /// 8 千行 × 128 字符的日志要 106 秒。
            /// </summary>
            internal void Append(string text, int color, FluentLogLevel level)
            {
                Level = level;
                Plain.Append(text);
                if (_tail != null && _tailColor != color)
                {
                    SettleTail();
                }

                if (_tail == null)
                {
                    _tail = new StringBuilder();
                    _tailColor = color;
                }

                _tail.Append(text);
            }

            /// <summary>取本轮要绘制的文本段：先把尾巴上那段还没结清的文本收进列表。</summary>
            internal List<ConsoleRun> RunsForPaint()
            {
                SettleTail();
                return Runs;
            }

            private void SettleTail()
            {
                if (_tail == null)
                {
                    return;
                }

                if (_tail.Length > 0)
                {
                    Runs.Add(new ConsoleRun { Text = _tail.ToString(), Color = _tailColor });
                }

                _tail = null;
            }
        }

        /// <summary>一段同色文本。<see cref="Color" /> 是 0xRRGGBB，0 表示跟随级别色。</summary>
        internal struct ConsoleRun
        {
            internal string Text;
            internal int Color;
        }

        /// <summary>SGR 状态的极简版：只留前景色与加粗。</summary>
        internal struct SgrState
        {
            internal int Foreground;
            internal bool Bold;

            /// <summary>吃一段 SGR 参数串（形如 <c>1;31m</c>）。</summary>
            internal void Apply(string sequence)
            {
                if (string.IsNullOrEmpty(sequence) || sequence[sequence.Length - 1] != 'm')
                {
                    return;
                }

                string[] parts = sequence.Substring(0, sequence.Length - 1).Split(';');
                for (int i = 0; i < parts.Length; i++)
                {
                    int code = Parse(parts[i]);
                    if (code == 38 || code == 48)
                    {
                        // 扩展色 38;5;n 与 38;r;g;b；背景 48 也吞参数，但不改变前景
                        int mode = i + 1 < parts.Length ? Parse(parts[i + 1]) : -1;
                        if (mode == 5 && i + 2 < parts.Length)
                        {
                            if (code == 38)
                            {
                                Foreground = ConsolePalette.Extended(Parse(parts[i + 2]));
                            }

                            i += 2;
                        }
                        else if (mode == 2 && i + 4 < parts.Length)
                        {
                            if (code == 38)
                            {
                                Foreground = ConsolePalette.Rgb(Parse(parts[i + 2]), Parse(parts[i + 3]), Parse(parts[i + 4]));
                            }

                            i += 4;
                        }

                        continue;
                    }

                    if (code == 0 || code == 2)
                    {
                        Foreground = 0;
                        Bold = false;
                    }
                    else if (code == 1)
                    {
                        Bold = true;
                    }
                    else if (code == 22 || code == 39)
                    {
                        Bold = false;
                    }
                    else if (code >= 30 && code <= 37)
                    {
                        Foreground = ConsolePalette.Base16(code - 30, false);
                    }
                    else if (code >= 90 && code <= 97)
                    {
                        Foreground = ConsolePalette.Base16(code - 90, true);
                    }
                }
            }

            private static int Parse(string value)
            {
                int parsed;
                return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : 0;
            }
        }

        /// <summary>
        /// 把终端接到 <see cref="TextWriter" /> 位子上：公开面只以 <see cref="TextWriter" /> 出现，
        /// 免得为终端再开一套管道类型。半行攒着，遇换行或 <c>Flush</c> 才落笔。
        /// </summary>
        private sealed class ConsoleTextWriter : TextWriter
        {
            private readonly WeakReference<FluentConsole> _ownerRef;
            private readonly object _gate = new object();
            private readonly StringBuilder _pending = new StringBuilder();
            private readonly FluentLogLevel _level;

            internal ConsoleTextWriter(FluentConsole owner, FluentLogLevel level)
            {
                _ownerRef = new WeakReference<FluentConsole>(owner);
                _level = level;
            }

            public override Encoding Encoding
            {
                get { return Encoding.UTF8; }
            }

            public override void Write(char value)
            {
                lock (_gate)
                {
                    _pending.Append(value);
                    if (value == '\n' || value == '\r')
                    {
                        Pump(false);
                    }
                }
            }

            public override void Write(string value)
            {
                if (string.IsNullOrEmpty(value))
                {
                    return;
                }

                lock (_gate)
                {
                    _pending.Append(value);
                    Pump(value.IndexOf('\n') >= 0 || value.IndexOf('\r') >= 0);
                }
            }

            public override void Write(char[] buffer, int index, int count)
            {
                if (buffer == null || count <= 0)
                {
                    return;
                }

                Write(new string(buffer, index, count));
            }

            public override void WriteLine(string value)
            {
                lock (_gate)
                {
                    _pending.Append(value ?? string.Empty);
                    Pump(true);
                }
            }

            public override void Flush()
            {
                lock (_gate)
                {
                    Pump(true);
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    Flush();
                }

                base.Dispose(disposing);
            }

            private void Pump(bool force)
            {
                FluentConsole owner;
                if (!_ownerRef.TryGetTarget(out owner))
                {
                    _pending.Clear();
                    return;
                }

                if (_pending.Length == 0)
                {
                    return;
                }

                string text = _pending.ToString();
                _pending.Clear();
                owner.AppendText(_level, text);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentConsole" /> 的行事件参数，服务于 <see cref="FluentConsole.LineActivated" />。
    /// </summary>
    public class FluentConsoleLineEventArgs : RoutedEventArgs
    {
        /// <summary>造事件参数。</summary>
        /// <param name="routedEvent">事件标识。</param>
        /// <param name="source">事件源。</param>
        /// <param name="lineIndex">行下标，没有可指的行时是 -1。</param>
        /// <param name="line">该行纯文本，可能为 null。</param>
        public FluentConsoleLineEventArgs(RoutedEvent routedEvent, object source, int lineIndex, string line)
            : base(routedEvent, source)
        {
            LineIndex = lineIndex;
            Line = line;
        }

        /// <summary>行下标（按当前行序，被裁掉的行不算）。</summary>
        public int LineIndex { get; private set; }

        /// <summary>该行纯文本。</summary>
        public string Line { get; private set; }
    }

    /// <summary>终端行事件的委托签名，配合 <see cref="FluentConsoleLineEventArgs" /> 使用。</summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    public delegate void FluentConsoleLineEventHandler(object sender, FluentConsoleLineEventArgs e);

    /// <summary>
    /// ANSI 前景色的换算与画刷缓存。色值取 Windows 控制台那套 16 色，
    /// 256 色按 6×6×6 立方 + 灰阶梯，真彩原样；纯黑与近白按主题压一档，
    /// 免得深色主题下 <c>ESC[0m</c> 写成纯黑看不见。
    /// </summary>
    internal static class ConsolePalette
    {
        private static readonly int[] Sixteen =
        {
            0x0C0C0C, 0xC50F1F, 0x13A10E, 0xC19C00, 0x0037DA, 0x881798, 0x3A96DD, 0xCCCCCC,
            0x767676, 0xE74856, 0x16C60C, 0xF9F1A5, 0x3B78FF, 0xB4009E, 0x61D6D6, 0xF2F2F2
        };

        private const int DarkFloor = 60;
        private const int LightCeiling = 196;

        private static readonly Dictionary<int, Brush> LightBrushes = new Dictionary<int, Brush>();
        private static readonly Dictionary<int, Brush> DarkBrushes = new Dictionary<int, Brush>();

        /// <summary>16 色表里的原色（未做主题修正）。</summary>
        internal static int Base16(int index, bool bright)
        {
            int slot = bright ? index + 8 : index;
            return slot >= 0 && slot < Sixteen.Length ? Sixteen[slot] : 0;
        }

        /// <summary>256 色：0 到 15 同 16 色表，16 到 231 是 6×6×6 立方，232 到 255 是灰阶梯。</summary>
        internal static int Extended(int index)
        {
            if (index < 0 || index > 255)
            {
                return 0;
            }

            if (index < 16)
            {
                return Base16(index, false);
            }

            if (index < 232)
            {
                int v = index - 16;
                int r = v / 36;
                int g = (v / 6) % 6;
                int b = v % 6;
                return Rgb(Level(r), Level(g), Level(b));
            }

            int gray = 8 + (index - 232) * 10;
            return Rgb(gray, gray, gray);
        }

        /// <summary>真彩打包成 0xRRGGBB（0 保留给「跟随级别色」，故全黑走 1）。</summary>
        internal static int Rgb(int red, int green, int blue)
        {
            int rgb = (Clamp(red) << 16) | (Clamp(green) << 8) | Clamp(blue);
            return rgb == 0 ? 0x010101 : rgb;
        }

        /// <summary>按主题修正亮度并取画刷（冻结后缓存，重复色值不重新分配）。</summary>
        internal static Brush Brush(int rgb, bool dark)
        {
            int corrected = Correct(rgb, dark);
            Dictionary<int, Brush> cache = dark ? DarkBrushes : LightBrushes;
            Brush brush;
            lock (cache)
            {
                if (cache.TryGetValue(corrected, out brush))
                {
                    return brush;
                }

                if (cache.Count > 4096)
                {
                    cache.Clear();
                }

                brush = new SolidColorBrush(Color.FromRgb((byte)((corrected >> 16) & 0xFF), (byte)((corrected >> 8) & 0xFF), (byte)(corrected & 0xFF)));
                brush.Freeze();
                cache[corrected] = brush;
            }

            return brush;
        }

        private static int Correct(int rgb, bool dark)
        {
            int r = (rgb >> 16) & 0xFF;
            int g = (rgb >> 8) & 0xFF;
            int b = rgb & 0xFF;
            double lum = 0.2126 * r + 0.7152 * g + 0.0722 * b;
            if (dark && lum < DarkFloor)
            {
                return Scale(rgb, lum < 1 ? DarkFloor : DarkFloor / lum);
            }

            if (!dark && lum > LightCeiling)
            {
                return Scale(rgb, LightCeiling / lum);
            }

            return rgb;
        }

        private static int Scale(int rgb, double factor)
        {
            int r = Clamp((int)Math.Round(((rgb >> 16) & 0xFF) * factor));
            int g = Clamp((int)Math.Round(((rgb >> 8) & 0xFF) * factor));
            int b = Clamp((int)Math.Round((rgb & 0xFF) * factor));
            return Rgb(r, g, b);
        }

        private static int Level(int slot)
        {
            return slot == 0 ? 0 : 55 + slot * 40;
        }

        private static int Clamp(int value)
        {
            if (value < 0)
            {
                return 0;
            }

            return value > 255 ? 255 : value;
        }
    }
}
