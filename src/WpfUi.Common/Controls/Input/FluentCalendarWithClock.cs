using System.Windows.Automation.Peers;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 日期时间一体选择器：左边一整块月历，右边表盘加时/分字段与确认/取消，对应 WinformUi 的
    /// <c>FluentCalendarWithClock</c>（蓝本把两块合成一个自绘面板）。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>Panel</c> 自绘 42 个日格 + 两个绘制式时分字段）：
    /// <list type="bullet">
    /// <item><description>蓝本自绘的月历（表头、周标题、42 格、上下月箭头、今天按钮）→ 直接复用本库
    /// <see cref="FluentCalendar"/>，样式与选中带和其它日历完全一致，也免去重复实现命中测试。</description></item>
    /// <item><description>蓝本 <c>PaintTime</c> 画的两个时分字段（左右各一对上下箭头、当前字段描一圈强调色）
    /// → 模板里的 <c>PART_HourField</c> / <c>PART_MinuteField</c> 加四个 <see cref="RepeatButton"/>，
    /// 两位补零的文本由只读属性 <see cref="HourText"/> / <see cref="MinuteText"/> 给出，焦点态由
    /// <see cref="ActiveField"/> 驱动触发器，与蓝本的 <c>_activeField</c> 同一取值（0 无 / 1 时 / 2 分）。</description></item>
    /// <item><description>蓝本 <c>_clock</c>（<c>FluentClock</c>，关掉数字与秒针、不跟系统时间）→ 同名
    /// <see cref="FluentClock"/>；本库表盘同样是只读显示，所以时间只能由字段/滚轮/键盘写进来，
    /// 与蓝本一致（蓝本的点针写值在 WPF 版表盘里没有对应交互）。</description></item>
    /// <item><description><c>MinDate</c> / <c>MaxDate</c>（默认 1900-01-01 与 2100-12-31）与
    /// <c>Clamp</c> / <c>FoldSelection</c> / <c>StepMonth</c> / <c>StepTime</c> 的钳位算法逐条照搬：
    /// 越界日期收敛、换月时整月都在界外就不动、跨日进位同时挪动选中日。</description></item>
    /// <item><description><c>SelectedDateTime</c> / <c>VisibleMonth</c> / <c>SelectTimeOnConfirm</c> /
    /// <c>ConfirmText</c> / <c>CancelText</c> 与 <c>PreviousMonth</c> / <c>NextMonth</c> /
    /// <c>SelectToday</c> / <c>AddHours</c> / <c>AddMinutes</c> 及三个事件名全部保留。</description></item>
    /// <item><description>蓝本 <c>TabStop = false</c> 但点上去能吃方向键 → <see cref="UIElement.Focusable"/>
    /// 保持 true、<see cref="Control.IsTabStop"/> 置 false，点字段或日历时手动夺焦点。</description></item>
    /// <item><description>差异一处：蓝本会把界外日格画灰，本库 <see cref="FluentCalendar"/> 没有最小/最大日，
    /// 界外日仍可点，点完由本控件收敛到边界；需要严格禁点的场景请配 <c>MinDate</c>/<c>MaxDate</c> 后自行
    /// 限制可见月。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedDateTimeChanged")]
    [DefaultProperty("SelectedDateTime")]
    [Description("Fluent 日期时间一体选择器：月历 + 表盘 + 时分字段，可选确认/取消。")]
    [TemplatePart(Name = FluentCalendarWithClock.PartCalendar, Type = typeof(FluentCalendar))]
    [TemplatePart(Name = FluentCalendarWithClock.PartClock, Type = typeof(FluentClock))]
    [TemplatePart(Name = FluentCalendarWithClock.PartHourField, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = FluentCalendarWithClock.PartMinuteField, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = FluentCalendarWithClock.PartHourUp, Type = typeof(RepeatButton))]
    [TemplatePart(Name = FluentCalendarWithClock.PartHourDown, Type = typeof(RepeatButton))]
    [TemplatePart(Name = FluentCalendarWithClock.PartMinuteUp, Type = typeof(RepeatButton))]
    [TemplatePart(Name = FluentCalendarWithClock.PartMinuteDown, Type = typeof(RepeatButton))]
    [TemplatePart(Name = FluentCalendarWithClock.PartConfirm, Type = typeof(FluentButton))]
    [TemplatePart(Name = FluentCalendarWithClock.PartCancel, Type = typeof(FluentButton))]
    public class FluentCalendarWithClock : Control
    {
        /// <summary>月历部件名，对应蓝本自绘的日格区。</summary>
        public const string PartCalendar = "PART_Calendar";

        /// <summary>表盘部件名，对应蓝本的 <c>_clock</c>。</summary>
        public const string PartClock = "PART_Clock";

        /// <summary>时字段容器部件名，对应蓝本的 <c>_hourBox</c>。</summary>
        public const string PartHourField = "PART_HourField";

        /// <summary>分字段容器部件名，对应蓝本的 <c>_minuteBox</c>。</summary>
        public const string PartMinuteField = "PART_MinuteField";

        /// <summary>时字段上箭头部件名，对应蓝本的 <c>_hourUp</c>。</summary>
        public const string PartHourUp = "PART_HourUp";

        /// <summary>时字段下箭头部件名，对应蓝本的 <c>_hourDown</c>。</summary>
        public const string PartHourDown = "PART_HourDown";

        /// <summary>分字段上箭头部件名，对应蓝本的 <c>_minuteUp</c>。</summary>
        public const string PartMinuteUp = "PART_MinuteUp";

        /// <summary>分字段下箭头部件名，对应蓝本的 <c>_minuteDown</c>。</summary>
        public const string PartMinuteDown = "PART_MinuteDown";

        /// <summary>确认按钮部件名，对应蓝本的 <c>_ok</c>。</summary>
        public const string PartConfirm = "PART_Confirm";

        /// <summary>取消按钮部件名，对应蓝本的 <c>_cancel</c>。</summary>
        public const string PartCancel = "PART_Cancel";

        /// <summary>蓝本默认尺寸 <c>Size = 460,320</c>：建议宽。</summary>
        public const double PreferredWidth = 460;

        /// <summary>蓝本默认尺寸 <c>Size = 460,320</c>：建议高。</summary>
        public const double PreferredHeight = 320;

        /// <summary>蓝本 <c>MinimumSize = 320,240</c>：可压缩到的最小尺寸。</summary>
        public static readonly Size PreferredMinimumSize = new Size(320, 240);

        private static readonly DateTime DefaultMinDate = new DateTime(1900, 1, 1);
        private static readonly DateTime DefaultMaxDate = new DateTime(2100, 12, 31);

        private FluentCalendar _calendar;
        private FluentClock _clock;
        private FluentButton _confirm;
        private FluentButton _cancel;
        private FrameworkElement _hourField;
        private FrameworkElement _minuteField;
        private RoutedEventHandler _hourUpHandler;
        private RoutedEventHandler _hourDownHandler;
        private RoutedEventHandler _minuteUpHandler;
        private RoutedEventHandler _minuteDownHandler;
        private RoutedEventHandler _confirmHandler;
        private RoutedEventHandler _cancelHandler;
        private MouseButtonEventHandler _fieldClickHandler;
        private MouseWheelEventHandler _fieldWheelHandler;
        private bool _syncing;

        static FluentCalendarWithClock()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCalendarWithClock), new FrameworkPropertyMetadata(typeof(FluentCalendarWithClock)));
        }

        /// <summary>创建日期时间一体选择器。</summary>
        public FluentCalendarWithClock()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            // 蓝本的 TabStop = false：能拿焦点吃键盘，但不占 Tab 序
            Focusable = true;
            IsTabStop = false;
            MinWidth = PreferredMinimumSize.Width;
            MinHeight = PreferredMinimumSize.Height;

            SetValue(SelectedDateTimePropertyKey, DateTime.Today);
            SetValue(VisibleMonthPropertyKey, new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
            SetValue(HourTextPropertyKey, DateTime.Today.Hour.ToString("00", CultureInfo.InvariantCulture));
            SetValue(MinuteTextPropertyKey, DateTime.Today.Minute.ToString("00", CultureInfo.InvariantCulture));

            Loaded += delegate { SyncParts(); };
        }

        /// <summary>选中的日期或时间发生变化时触发，对应蓝本的 <c>SelectedDateTimeChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("选中的日期或时间发生变化后触发。")]
        public event EventHandler SelectedDateTimeChanged;

        /// <summary>按下确认按钮时触发，对应蓝本的 <c>Confirmed</c>。</summary>
        [Category("Fluent UI")]
        [Description("确认按钮被按下时触发。")]
        public event EventHandler Confirmed;

        /// <summary>按下取消按钮时触发，对应蓝本的 <c>Cancelled</c>。</summary>
        [Category("Fluent UI")]
        [Description("取消按钮被按下时触发。")]
        public event EventHandler Cancelled;

        /// <summary>选中的日期与时间；写入时按 <see cref="MinDate"/> / <see cref="MaxDate"/> 收敛，可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("选中的日期与时间，写入时自动夹到最小/最大日之内。")]
        public static readonly DependencyPropertyKey SelectedDateTimePropertyKey = DependencyProperty.RegisterReadOnly(
            "SelectedDateTime",
            typeof(DateTime),
            typeof(FluentCalendarWithClock),
            new FrameworkPropertyMetadata(DateTime.Today, OnSelectedDateTimeChanged));

        /// <summary><see cref="SelectedDateTime"/> 的依赖属性标识符。</summary>
        public static readonly DependencyProperty SelectedDateTimeProperty = SelectedDateTimePropertyKey.DependencyProperty;

        /// <summary>选中的日期与时间。</summary>
        public DateTime SelectedDateTime
        {
            get { return (DateTime)GetValue(SelectedDateTimeProperty); }
            set { SetSelectedDateTime(value); }
        }

        /// <summary>最早可选日，默认 1900-01-01，对应蓝本的 <c>MinDate</c>。</summary>
        [Category("Fluent UI")]
        [Description("最早可选的日期。")]
        public static readonly DependencyProperty MinDateProperty = DependencyProperty.Register(
            "MinDate",
            typeof(DateTime),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata(DefaultMinDate, OnDateRangeChanged));

        /// <summary>最早可选日。</summary>
        public DateTime MinDate
        {
            get { return (DateTime)GetValue(MinDateProperty); }
            set { SetValue(MinDateProperty, value); }
        }

        /// <summary>最晚可选日，默认 2100-12-31，对应蓝本的 <c>MaxDate</c>。</summary>
        [Category("Fluent UI")]
        [Description("最晚可选的日期。")]
        public static readonly DependencyProperty MaxDateProperty = DependencyProperty.Register(
            "MaxDate",
            typeof(DateTime),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata(DefaultMaxDate, OnDateRangeChanged));

        /// <summary>最晚可选日。</summary>
        public DateTime MaxDate
        {
            get { return (DateTime)GetValue(MaxDateProperty); }
            set { SetValue(MaxDateProperty, value); }
        }

        /// <summary>是否显示表盘与时分字段，对应蓝本的 <c>ShowClock</c>；关掉只剩月历。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否在月历旁显示表盘与时分字段。")]
        public static readonly DependencyProperty ShowClockProperty = DependencyProperty.Register(
            "ShowClock",
            typeof(bool),
            typeof(FluentCalendarWithClock),
            new FrameworkPropertyMetadata(true, OnShowClockChanged));

        /// <summary>是否显示表盘与时分字段。</summary>
        public bool ShowClock
        {
            get { return (bool)GetValue(ShowClockProperty); }
            set { SetValue(ShowClockProperty, value); }
        }

        /// <summary>是否显示确认/取消一行，对应蓝本的 <c>ShowConfirmButtons</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示确认与取消按钮。")]
        public static readonly DependencyProperty ShowConfirmButtonsProperty = DependencyProperty.Register(
            "ShowConfirmButtons",
            typeof(bool),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata(true, OnShowConfirmButtonsChanged));

        /// <summary>是否显示确认/取消按钮。</summary>
        public bool ShowConfirmButtons
        {
            get { return (bool)GetValue(ShowConfirmButtonsProperty); }
            set { SetValue(ShowConfirmButtonsProperty, value); }
        }

        /// <summary>表盘是否跟随选中的时间而非系统时钟，对应蓝本的 <c>SelectTimeOnConfirm</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("表盘指针是否指向选中的时间；为 false 时指针走系统时钟。")]
        public static readonly DependencyProperty SelectTimeOnConfirmProperty = DependencyProperty.Register(
            "SelectTimeOnConfirm",
            typeof(bool),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata(true, OnSelectTimeOnConfirmChanged));

        /// <summary>表盘是否跟随选中的时间。</summary>
        public bool SelectTimeOnConfirm
        {
            get { return (bool)GetValue(SelectTimeOnConfirmProperty); }
            set { SetValue(SelectTimeOnConfirmProperty, value); }
        }

        /// <summary>
        /// 确认按钮文字，对应蓝本的 <c>ConfirmText</c>。默认随宿主 UI 文化取词：
        /// 中文 <c>确定</c>、其余 <c>OK</c>（蓝本固定写 <c>OK</c>），取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("确认按钮的文字，默认随宿主 UI 文化取词（中文「确定」/其余「OK」）。")]
        public static readonly DependencyProperty ConfirmTextProperty = DependencyProperty.Register(
            "ConfirmText",
            typeof(string),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata(UiText.Confirm, OnConfirmTextChanged));

        /// <summary>确认按钮文字。</summary>
        public string ConfirmText
        {
            get { return (string)GetValue(ConfirmTextProperty); }
            set { SetValue(ConfirmTextProperty, value); }
        }

        /// <summary>
        /// 取消按钮文字，对应蓝本的 <c>CancelText</c>。默认随宿主 UI 文化取词：
        /// 中文 <c>取消</c>、其余 <c>Cancel</c>（蓝本固定写 <c>Cancel</c>），取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("取消按钮的文字，默认随宿主 UI 文化取词（中文「取消」/其余「Cancel」）。")]
        public static readonly DependencyProperty CancelTextProperty = DependencyProperty.Register(
            "CancelText",
            typeof(string),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata(UiText.Cancel, OnCancelTextChanged));

        /// <summary>取消按钮文字。</summary>
        public string CancelText
        {
            get { return (string)GetValue(CancelTextProperty); }
            set { SetValue(CancelTextProperty, value); }
        }

        /// <summary>当前高亮的字段：0 无、1 时、2 分，对应蓝本的 <c>_activeField</c>。</summary>
        [Category("Fluent UI")]
        [Browsable(false)]
        [Description("当前高亮的时分字段。")]
        public static readonly DependencyProperty ActiveFieldProperty = DependencyProperty.Register(
            "ActiveField",
            typeof(int),
            typeof(FluentCalendarWithClock),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>当前高亮的字段。</summary>
        public int ActiveField
        {
            get { return (int)GetValue(ActiveFieldProperty); }
            set { SetValue(ActiveFieldProperty, value); }
        }

        /// <summary>月历正在显示的月份（每月 1 日），对应蓝本只读的 <c>VisibleMonth</c>。</summary>
        [Browsable(false)]
        public static readonly DependencyPropertyKey VisibleMonthPropertyKey = DependencyProperty.RegisterReadOnly(
            "VisibleMonth",
            typeof(DateTime),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata(DateTime.Today));

        /// <summary><see cref="VisibleMonth"/> 的依赖属性标识符。</summary>
        public static readonly DependencyProperty VisibleMonthProperty = VisibleMonthPropertyKey.DependencyProperty;

        /// <summary>月历正在显示的月份。</summary>
        public DateTime VisibleMonth
        {
            get { return (DateTime)GetValue(VisibleMonthProperty); }
        }

        /// <summary>时字段的显示文本（两位补零），对应蓝本 <c>_hour.ToString("00")</c>。</summary>
        [Browsable(false)]
        public static readonly DependencyPropertyKey HourTextPropertyKey = DependencyProperty.RegisterReadOnly(
            "HourText",
            typeof(string),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata("00"));

        /// <summary><see cref="HourText"/> 的依赖属性标识符。</summary>
        public static readonly DependencyProperty HourTextProperty = HourTextPropertyKey.DependencyProperty;

        /// <summary>时字段显示文本。</summary>
        public string HourText
        {
            get { return (string)GetValue(HourTextProperty); }
        }

        /// <summary>分字段的显示文本（两位补零），对应蓝本 <c>_minute.ToString("00")</c>。</summary>
        [Browsable(false)]
        public static readonly DependencyPropertyKey MinuteTextPropertyKey = DependencyProperty.RegisterReadOnly(
            "MinuteText",
            typeof(string),
            typeof(FluentCalendarWithClock),
            new PropertyMetadata("00"));

        /// <summary><see cref="MinuteText"/> 的依赖属性标识符。</summary>
        public static readonly DependencyProperty MinuteTextProperty = MinuteTextPropertyKey.DependencyProperty;

        /// <summary>分字段显示文本。</summary>
        public string MinuteText
        {
            get { return (string)GetValue(MinuteTextProperty); }
        }

        /// <summary>月历，模板未应用时为 null。</summary>
        protected FluentCalendar CalendarPart
        {
            get { return _calendar; }
        }

        /// <summary>表盘，模板未应用时为 null。</summary>
        protected FluentClock ClockPart
        {
            get { return _clock; }
        }

        /// <summary>往回翻一个月，整月都在界外时不动，对应蓝本的 <c>PreviousMonth</c>。</summary>
        public void PreviousMonth()
        {
            StepMonth(-1);
        }

        /// <summary>往前翻一个月，整月都在界外时不动，对应蓝本的 <c>NextMonth</c>。</summary>
        public void NextMonth()
        {
            StepMonth(1);
        }

        /// <summary>跳到当前月并选中今天，时间部分保留，对应蓝本的 <c>SelectToday</c>。</summary>
        public void SelectToday()
        {
            SelectedDateTime = DateTime.Today.Add(SelectedDateTime.TimeOfDay);
        }

        /// <summary>加减小时，跨到前一天/后一天时同步挪动选中日，对应蓝本的 <c>AddHours</c>。</summary>
        /// <param name="hours">小时增量，可为负。</param>
        public void AddHours(int hours)
        {
            if (hours != 0)
            {
                StepTime(TimeSpan.FromHours(hours));
            }
        }

        /// <summary>加减分钟，跨小时与跨日依次进位，对应蓝本的 <c>AddMinutes</c>。</summary>
        /// <param name="minutes">分钟增量，可为负。</param>
        public void AddMinutes(int minutes)
        {
            if (minutes != 0)
            {
                StepTime(TimeSpan.FromMinutes(minutes));
            }
        }

        /// <summary>触发 <see cref="SelectedDateTimeChanged"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnSelectedDateTimeChangedEvent(EventArgs e)
        {
            EventHandler handler = SelectedDateTimeChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>触发 <see cref="Confirmed"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnConfirmed(EventArgs e)
        {
            EventHandler handler = Confirmed;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>触发 <see cref="Cancelled"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnCancelled(EventArgs e)
        {
            EventHandler handler = Cancelled;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentCalendarWithClock</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentCalendarWithClockAutomationPeer(this);
        }

        /// <summary>取模板部件、接好事件，并把当前值推给子控件。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            DetachParts();

            _calendar = GetTemplateChild(PartCalendar) as FluentCalendar;
            _clock = GetTemplateChild(PartClock) as FluentClock;
            _hourField = GetTemplateChild(PartHourField) as FrameworkElement;
            _minuteField = GetTemplateChild(PartMinuteField) as FrameworkElement;
            _confirm = GetTemplateChild(PartConfirm) as FluentButton;
            _cancel = GetTemplateChild(PartCancel) as FluentButton;

            if (_calendar != null)
            {
                _calendar.DateSelected += OnCalendarDateSelected;
                _calendar.DisplayMonthChanged += OnCalendarDisplayMonthChanged;
            }

            _hourUpHandler = delegate { ActiveField = 1; AddHours(1); };
            _hourDownHandler = delegate { ActiveField = 1; AddHours(-1); };
            _minuteUpHandler = delegate { ActiveField = 2; AddMinutes(1); };
            _minuteDownHandler = delegate { ActiveField = 2; AddMinutes(-1); };
            _confirmHandler = delegate { OnConfirmed(EventArgs.Empty); };
            _cancelHandler = delegate { OnCancelled(EventArgs.Empty); };

            HookClick(PartHourUp, _hourUpHandler);
            HookClick(PartHourDown, _hourDownHandler);
            HookClick(PartMinuteUp, _minuteUpHandler);
            HookClick(PartMinuteDown, _minuteDownHandler);
            HookClick(PartConfirm, _confirmHandler);
            HookClick(PartCancel, _cancelHandler);

            _fieldClickHandler = OnFieldMouseDown;
            _fieldWheelHandler = OnFieldMouseWheel;

            if (_hourField != null)
            {
                _hourField.MouseLeftButtonDown += _fieldClickHandler;
                _hourField.AddHandler(Mouse.MouseWheelEvent, _fieldWheelHandler);
            }

            if (_minuteField != null)
            {
                _minuteField.MouseLeftButtonDown += _fieldClickHandler;
                _minuteField.AddHandler(Mouse.MouseWheelEvent, _fieldWheelHandler);
            }

            SyncParts();
        }

        /// <summary>键盘：左右翻月、上下按当前字段步进、回车确认，与蓝本 <c>OnKeyDown</c> 一致。</summary>
        /// <param name="e">按键事件参数。</param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.Key)
            {
                case Key.Left:
                    PreviousMonth();
                    e.Handled = true;
                    break;

                case Key.Right:
                    NextMonth();
                    e.Handled = true;
                    break;

                case Key.Up:
                    AddHours(ActiveField == 2 ? 0 : 1);
                    AddMinutes(ActiveField == 2 ? 1 : 0);
                    e.Handled = true;
                    break;

                case Key.Down:
                    AddHours(ActiveField == 2 ? 0 : -1);
                    AddMinutes(ActiveField == 2 ? -1 : 0);
                    e.Handled = true;
                    break;

                case Key.Enter:
                    OnConfirmed(EventArgs.Empty);
                    e.Handled = true;
                    break;
            }
        }

        private void HookClick(string partName, RoutedEventHandler handler)
        {
            ButtonBase button = GetTemplateChild(partName) as ButtonBase;
            if (button != null)
            {
                button.Click += handler;
            }
        }

        private void DetachParts()
        {
            if (_calendar != null)
            {
                _calendar.DateSelected -= OnCalendarDateSelected;
                _calendar.DisplayMonthChanged -= OnCalendarDisplayMonthChanged;
            }

            if (_hourField != null && _fieldClickHandler != null)
            {
                _hourField.MouseLeftButtonDown -= _fieldClickHandler;
                _hourField.RemoveHandler(Mouse.MouseWheelEvent, _fieldWheelHandler);
            }

            if (_minuteField != null && _fieldClickHandler != null)
            {
                _minuteField.MouseLeftButtonDown -= _fieldClickHandler;
                _minuteField.RemoveHandler(Mouse.MouseWheelEvent, _fieldWheelHandler);
            }

            _confirm = null;
            _cancel = null;
        }

        /// <summary>把当前状态推进模板部件：月历的选中日与可见月、表盘的开关与时间、两个按钮的文字与显隐。</summary>
        private void SyncParts()
        {
            if (_calendar != null)
            {
                _syncing = true;
                try
                {
                    DateTime selected = SelectedDateTime;
                    _calendar.SelectedDate = selected.Date;
                    _calendar.DisplayMonth = VisibleMonth;
                }
                finally
                {
                    _syncing = false;
                }
            }

            if (_clock != null)
            {
                _clock.ShowDigital = false;
                _clock.ShowSeconds = false;
                _clock.UseSystemTime = !SelectTimeOnConfirm;
                _clock.Time = SelectedDateTime;
            }

            if (_confirm != null)
            {
                _confirm.Content = ConfirmText;
                _confirm.Visibility = ShowConfirmButtons ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_cancel != null)
            {
                _cancel.Content = CancelText;
                _cancel.Visibility = ShowConfirmButtons ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void SetSelectedDateTime(DateTime value)
        {
            DateTime clamped = Clamp(value);
            DateTime current = SelectedDateTime;
            if (clamped == current)
            {
                SetValue(SelectedDateTimePropertyKey, clamped);
                SyncTexts();
                return;
            }

            SetValue(SelectedDateTimePropertyKey, clamped);
        }

        private static void OnSelectedDateTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarWithClock control = (FluentCalendarWithClock)d;
            control.OnSelectionChanged();
        }

        /// <summary>选中值落定后刷新月份、文本与子控件，并抛事件（蓝本 setter 尾部的同一串动作）。</summary>
        private void OnSelectionChanged()
        {
            DateTime selected = SelectedDateTime;
            DateTime month = new DateTime(selected.Year, selected.Month, 1);
            if (month != VisibleMonth)
            {
                SetValue(VisibleMonthPropertyKey, month);
            }

            SyncTexts();
            SyncParts();
            OnSelectedDateTimeChangedEvent(EventArgs.Empty);
        }

        private void SyncTexts()
        {
            DateTime selected = SelectedDateTime;
            string hour = selected.Hour.ToString("00", CultureInfo.InvariantCulture);
            string minute = selected.Minute.ToString("00", CultureInfo.InvariantCulture);
            if (hour != HourText)
            {
                SetValue(HourTextPropertyKey, hour);
            }

            if (minute != MinuteText)
            {
                SetValue(MinuteTextPropertyKey, minute);
            }
        }

        private static void OnDateRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarWithClock control = (FluentCalendarWithClock)d;
            DateTime selected = control.SelectedDateTime;
            DateTime clamped = control.Clamp(selected);
            if (clamped != selected)
            {
                // 蓝本的 FoldSelection：边界一动，选中日折回界内并抛一次变化
                control.SetValue(SelectedDateTimePropertyKey, clamped);
                control.OnSelectionChanged();
            }
        }

        private static void OnShowClockChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarWithClock control = (FluentCalendarWithClock)d;
            if (!control.ShowClock && control.ActiveField != 0)
            {
                control.ActiveField = 0;
            }

            control.InvalidateMeasure();
        }

        private static void OnShowConfirmButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarWithClock control = (FluentCalendarWithClock)d;
            control.SyncParts();
        }

        private static void OnSelectTimeOnConfirmChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarWithClock control = (FluentCalendarWithClock)d;
            if (control._clock != null)
            {
                control._clock.UseSystemTime = !control.SelectTimeOnConfirm;
                control.SyncParts();
            }
        }

        private static void OnConfirmTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarWithClock control = (FluentCalendarWithClock)d;
            if (control._confirm != null)
            {
                control._confirm.Content = (string)e.NewValue;
            }
        }

        private static void OnCancelTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarWithClock control = (FluentCalendarWithClock)d;
            if (control._cancel != null)
            {
                control._cancel.Content = (string)e.NewValue;
            }
        }

        /// <summary>蓝本的 <c>Clamp</c>：只夹日期部分，时间部分原样保留。</summary>
        private DateTime Clamp(DateTime value)
        {
            DateTime date = value.Date;
            DateTime min = MinDate.Date;
            DateTime max = MaxDate.Date;
            if (date < min)
            {
                return min.Add(value.TimeOfDay);
            }

            if (date > max)
            {
                return max.Add(value.TimeOfDay);
            }

            return value;
        }

        /// <summary>蓝本的 <c>StepMonth</c>：目标月整月在界外就不动。</summary>
        private void StepMonth(int months)
        {
            DateTime first = VisibleMonth;
            DateTime target = first.AddMonths(months);
            if (target.AddMonths(1).AddDays(-1).Date < MinDate.Date || target.Date > MaxDate.Date)
            {
                return;
            }

            if (_calendar != null)
            {
                _syncing = true;
                try
                {
                    _calendar.DisplayMonth = target;
                }
                finally
                {
                    _syncing = false;
                }
            }

            SetValue(VisibleMonthPropertyKey, target);
        }

        /// <summary>蓝本的 <c>StepTime</c>：时间进位跨日时同步挪选中日与可见月。</summary>
        private void StepTime(TimeSpan delta)
        {
            DateTime target = SelectedDateTime + delta;
            DateTime day = target.Date;
            DateTime min = MinDate.Date;
            DateTime max = MaxDate.Date;
            if (day < min)
            {
                day = min;
                target = day.Add(target.TimeOfDay);
            }
            else if (day > max)
            {
                day = max;
                target = day.Add(target.TimeOfDay);
            }

            SelectedDateTime = target;
        }

        private void OnCalendarDateSelected(object sender, EventArgs e)
        {
            if (_syncing || _calendar == null)
            {
                return;
            }

            DateTime? picked = _calendar.SelectedDate;
            if (picked == null)
            {
                return;
            }

            DateTime selected = SelectedDateTime;
            SelectedDateTime = picked.Value.Date.Add(selected.TimeOfDay);
            Keyboard.Focus(this);
        }

        private void OnCalendarDisplayMonthChanged(object sender, EventArgs e)
        {
            if (_syncing || _calendar == null)
            {
                return;
            }

            DateTime shown = new DateTime(_calendar.DisplayMonth.Year, _calendar.DisplayMonth.Month, 1);
            DateTime min = new DateTime(MinDate.Year, MinDate.Month, 1);
            DateTime max = new DateTime(MaxDate.Year, MaxDate.Month, 1);
            if (shown < min || shown > max)
            {
                DateTime back = shown < min ? min : max;
                _syncing = true;
                try
                {
                    _calendar.DisplayMonth = back;
                }
                finally
                {
                    _syncing = false;
                }

                shown = back;
            }

            if (shown != VisibleMonth)
            {
                SetValue(VisibleMonthPropertyKey, shown);
            }
        }

        private void OnFieldMouseDown(object sender, MouseButtonEventArgs e)
        {
            ActiveField = ReferenceEquals(sender, _minuteField) ? 2 : 1;
            Keyboard.Focus(this);
            e.Handled = true;
        }

        private void OnFieldMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (!ShowClock)
            {
                return;
            }

            int step = e.Delta >= 0 ? 1 : -1;
            if (ReferenceEquals(sender, _minuteField))
            {
                ActiveField = 2;
                AddMinutes(step);
            }
            else
            {
                ActiveField = 1;
                AddHours(step);
            }

            Keyboard.Focus(this);
            e.Handled = true;
        }
    }
}
