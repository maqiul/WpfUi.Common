using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 日期时间选择器：壳子里显示 <c>2026/12/17 09:30</c>，点开后浮出「月历 + 时 / 分（可选秒）列」，
    /// 底部一对确认与取消按钮。
    /// <para>
    /// 与 <see cref="FluentTimePicker"/> 一样，浮层里的一切只是暂存：点确认才写回
    /// <see cref="SelectedDateTime"/>，点取消、按 Esc 或点到外面都不改动选中值。
    /// 与 <see cref="FluentCalendarWithClock"/> 的分工：那个是展开在界面上的一体式面板，
    /// 这个是一条输入框，适合表单里紧凑地收一个日期时间。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectedDateTime")]
    [Description("日期时间选择器，浮层为月历配时分列，确认才写回。")]
    public class FluentDateTimePicker : FluentPickerBase
    {
        private const double CalendarWidth = 280;
        private const double ColumnWidth = 56;
        private const double ColumnGap = 4;
        private const double ListHeight = 236;
        private const double FooterGap = 8;
        private const double ButtonWidth = 78;
        private const double ButtonHeight = 30;
        private const double ButtonGap = 8;
        private const double GlyphSize = 16;
        private const double TextLeftIndent = 12;
        private const double GlyphRightInset = 28;

        private FluentCalendar _calendar;
        private ListBox _hourList;
        private ListBox _minuteList;
        private ListBox _secondList;
        private DateTime _draft;
        private bool _syncing;

        /// <summary>创建日期时间选择器，默认不选值（显示占位文字）。</summary>
        public FluentDateTimePicker()
        {
        }

        /// <summary>选中日期时间后触发，含确认写回、代码赋值与 <see cref="Clear"/>。</summary>
        public event EventHandler DateTimeSelected;

        /// <summary>选中的日期与时间；为空表示未选，写入时按 <see cref="MinDate"/> / <see cref="MaxDate"/> 收敛。</summary>
        [Category("Fluent UI")]
        [Description("选中的日期与时间；为空表示未选。")]
        public static readonly DependencyProperty SelectedDateTimeProperty = DependencyProperty.Register(
            "SelectedDateTime",
            typeof(DateTime?),
            typeof(FluentDateTimePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnSelectedDateTimeChanged));

        public DateTime? SelectedDateTime
        {
            get { return GetValue(SelectedDateTimeProperty) as DateTime?; }
            set { SetValue(SelectedDateTimeProperty, value); }
        }

        /// <summary>
        /// 未选值时显示的占位文字。默认随宿主 UI 文化取词：中文 <c>选择日期时间</c>、其余
        /// <c>Pick a date and time</c>，取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("未选值时的占位文字，默认随宿主 UI 文化取词。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentDateTimePicker),
            new FrameworkPropertyMetadata(UiText.Get("PickDateTime"), FrameworkPropertyMetadataOptions.AffectsRender));

        public string PlaceholderText
        {
            get { return GetValue(PlaceholderTextProperty) as string; }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        /// <summary>显示格式，默认按当前区域的「短日期 + 短时间」（标准格式串 <c>g</c>）。</summary>
        [Category("Fluent UI")]
        [Description("日期时间的显示格式，默认取当前区域的短日期加短时间。")]
        public static readonly DependencyProperty DateFormatProperty = DependencyProperty.Register(
            "DateFormat",
            typeof(string),
            typeof(FluentDateTimePicker),
            new FrameworkPropertyMetadata("g", FrameworkPropertyMetadataOptions.AffectsRender));

        public string DateFormat
        {
            get { return GetValue(DateFormatProperty) as string; }
            set { SetValue(DateFormatProperty, value); }
        }

        /// <summary>最早可选的日期时间；为空表示不设下限。</summary>
        [Category("Fluent UI")]
        [Description("最早可选的日期时间；为空表示不设下限。")]
        public static readonly DependencyProperty MinDateProperty = DependencyProperty.Register(
            "MinDate",
            typeof(DateTime?),
            typeof(FluentDateTimePicker),
            new PropertyMetadata(null, OnDateRangeChanged));

        public DateTime? MinDate
        {
            get { return GetValue(MinDateProperty) as DateTime?; }
            set { SetValue(MinDateProperty, value); }
        }

        /// <summary>最晚可选的日期时间；为空表示不设上限。与 <see cref="MinDate"/> 冲突时按上限收敛。</summary>
        [Category("Fluent UI")]
        [Description("最晚可选的日期时间；为空表示不设上限。")]
        public static readonly DependencyProperty MaxDateProperty = DependencyProperty.Register(
            "MaxDate",
            typeof(DateTime?),
            typeof(FluentDateTimePicker),
            new PropertyMetadata(null, OnDateRangeChanged));

        public DateTime? MaxDate
        {
            get { return GetValue(MaxDateProperty) as DateTime?; }
            set { SetValue(MaxDateProperty, value); }
        }

        /// <summary>是否在浮层里多给一列秒，默认不显示（写回时秒位归零）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("是否在浮层里显示秒列。")]
        public static readonly DependencyProperty ShowSecondsProperty = DependencyProperty.Register(
            "ShowSeconds",
            typeof(bool),
            typeof(FluentDateTimePicker),
            new PropertyMetadata(false));

        public bool ShowSeconds
        {
            get { return (bool)GetValue(ShowSecondsProperty); }
            set { SetValue(ShowSecondsProperty, value); }
        }

        /// <summary>分钟列的步长（如 15 表示只给 00 / 15 / 30 / 45），钳制在 1 到 60。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1)]
        [Description("分钟列的步长，钳制在 1 到 60 之间。")]
        public static readonly DependencyProperty MinuteIncrementProperty = DependencyProperty.Register(
            "MinuteIncrement",
            typeof(int),
            typeof(FluentDateTimePicker),
            new PropertyMetadata(1, null, CoerceMinuteIncrement));

        public int MinuteIncrement
        {
            get { return (int)GetValue(MinuteIncrementProperty); }
            set { SetValue(MinuteIncrementProperty, value); }
        }

        private static object CoerceMinuteIncrement(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            if (value < 1)
            {
                return 1;
            }

            return value > 60 ? 60 : value;
        }

        /// <summary>确认按钮文字，默认随宿主 UI 文化取词（中文 <c>确定</c> / 其余 <c>OK</c>）。</summary>
        [Category("Fluent UI")]
        [Description("确认按钮的文字，默认随宿主 UI 文化取词。")]
        public static readonly DependencyProperty ConfirmTextProperty = DependencyProperty.Register(
            "ConfirmText",
            typeof(string),
            typeof(FluentDateTimePicker),
            new PropertyMetadata(UiText.Confirm));

        public string ConfirmText
        {
            get { return (string)GetValue(ConfirmTextProperty); }
            set { SetValue(ConfirmTextProperty, value); }
        }

        /// <summary>取消按钮文字，默认随宿主 UI 文化取词（中文 <c>取消</c> / 其余 <c>Cancel</c>）。</summary>
        [Category("Fluent UI")]
        [Description("取消按钮的文字，默认随宿主 UI 文化取词。")]
        public static readonly DependencyProperty CancelTextProperty = DependencyProperty.Register(
            "CancelText",
            typeof(string),
            typeof(FluentDateTimePicker),
            new PropertyMetadata(UiText.Cancel));

        public string CancelText
        {
            get { return (string)GetValue(CancelTextProperty); }
            set { SetValue(CancelTextProperty, value); }
        }

        /// <summary>清空选中值，回到占位文字；本就未选时不动作。</summary>
        public void Clear()
        {
            CloseDropDown();
            if (SelectedDateTime == null)
            {
                return;
            }

            SelectedDateTime = null;
        }

        private static void OnSelectedDateTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentDateTimePicker picker = (FluentDateTimePicker)d;
            DateTime? value = e.NewValue as DateTime?;
            if (value != null)
            {
                DateTime folded = picker.ClampToRange(value.Value);
                if (folded != value.Value)
                {
                    // 越界的写入折回界内，走 SetCurrentValue 才不会把宿主的双向绑定顶掉
                    picker.SetCurrentValue(SelectedDateTimeProperty, folded);
                    return;
                }
            }

            picker.InvalidateVisual();
            EventHandler handler = picker.DateTimeSelected;
            if (handler != null)
            {
                handler(picker, EventArgs.Empty);
            }
        }

        private static void OnDateRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentDateTimePicker picker = (FluentDateTimePicker)d;
            DateTime? value = picker.SelectedDateTime;
            if (value != null && picker.ClampToRange(value.Value) != value.Value)
            {
                picker.SetCurrentValue(SelectedDateTimeProperty, picker.ClampToRange(value.Value));
            }
        }

        /// <summary>把值收敛到 <see cref="MinDate"/> / <see cref="MaxDate"/> 之内：先挪日、再夹时刻。</summary>
        private DateTime ClampToRange(DateTime value)
        {
            DateTime result = value;
            DateTime? min = MinDate;
            DateTime? max = MaxDate;

            if (min != null && result.Date < min.Value.Date)
            {
                result = WithTime(min.Value.Date, result.TimeOfDay);
            }

            if (max != null && result.Date > max.Value.Date)
            {
                result = WithTime(max.Value.Date, result.TimeOfDay);
            }

            if (min != null && result < min.Value)
            {
                result = min.Value;
            }

            if (max != null && result > max.Value)
            {
                result = max.Value;
            }

            return result;
        }

        /// <summary>某天加一个时刻，超出 <see cref="DateTime.MaxValue"/> 时收敛到其本身。</summary>
        private static DateTime WithTime(DateTime day, TimeSpan time)
        {
            TimeSpan room = DateTime.MaxValue - day;
            return day.Add(time > room ? room : time);
        }

        /// <summary>打开前把暂存值对齐到当前选中值与分钟步长。</summary>
        protected override bool PrepareDropDown()
        {
            DateTime? selected = SelectedDateTime;
            DateTime seed = selected ?? DateTime.Now;
            int increment = MinuteIncrement < 1 ? 1 : MinuteIncrement;
            int minute = seed.Minute / increment * increment;
            _draft = ClampToRange(new DateTime(seed.Year, seed.Month, seed.Day, seed.Hour, minute, ShowSeconds ? seed.Second : 0));
            return true;
        }

        protected override FrameworkElement CreateDropDownContent()
        {
            _calendar = new FluentCalendar { Width = CalendarWidth };
            _calendar.SelectedDate = _draft.Date;
            _calendar.DateSelected += OnDraftCalendarSelected;

            _hourList = CreateColumn(HourItems(), _draft.Hour);
            _minuteList = CreateColumn(MinuteItems(), MinuteIndexOf(_draft.Minute));
            _hourList.SelectionChanged += OnDraftSelectionChanged;
            _minuteList.SelectionChanged += OnDraftSelectionChanged;

            var columns = new StackPanel { Orientation = Orientation.Horizontal };
            columns.Children.Add(_hourList);
            columns.Children.Add(new FrameworkElement { Width = ColumnGap });
            columns.Children.Add(_minuteList);

            if (ShowSeconds)
            {
                _secondList = CreateColumn(SecondItems(), _draft.Second);
                _secondList.SelectionChanged += OnDraftSelectionChanged;
                columns.Children.Add(new FrameworkElement { Width = ColumnGap });
                columns.Children.Add(_secondList);
            }

            var confirm = new FluentButton
            {
                Appearance = ControlAppearance.Primary,
                Content = ConfirmText,
                Width = ButtonWidth,
                Height = ButtonHeight
            };
            confirm.Click += OnConfirmClick;

            var cancel = new FluentButton
            {
                Appearance = ControlAppearance.Secondary,
                Content = CancelText,
                Width = ButtonWidth,
                Height = ButtonHeight,
                Margin = new Thickness(ButtonGap, 0, 0, 0)
            };
            cancel.Click += OnCancelClick;

            var footer = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, FooterGap, 0, 0)
            };
            footer.Children.Add(confirm);
            footer.Children.Add(cancel);

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ColumnGap) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid.SetRow(_calendar, 0);
            Grid.SetColumn(_calendar, 0);
            Grid.SetRow(columns, 0);
            Grid.SetColumn(columns, 2);
            Grid.SetRow(footer, 1);
            Grid.SetColumnSpan(footer, 3);

            grid.Children.Add(_calendar);
            grid.Children.Add(columns);
            grid.Children.Add(footer);
            return grid;
        }

        private static ListBox CreateColumn(List<string> items, int selectedIndex)
        {
            ListBox list = CreateOptionList(ColumnWidth, ListHeight);
            list.ItemsSource = items;
            list.SelectedIndex = selectedIndex < 0 ? 0 : (selectedIndex >= items.Count ? items.Count - 1 : selectedIndex);
            list.ScrollIntoView(items[list.SelectedIndex]);
            return list;
        }

        private static List<string> HourItems()
        {
            var items = new List<string>();
            for (int h = 0; h < 24; h++)
            {
                items.Add(h.ToString("00", CultureInfo.CurrentCulture));
            }

            return items;
        }

        private List<string> MinuteItems()
        {
            int increment = MinuteIncrement < 1 ? 1 : MinuteIncrement;
            var items = new List<string>();
            for (int m = 0; m < 60; m += increment)
            {
                items.Add(m.ToString("00", CultureInfo.CurrentCulture));
            }

            return items;
        }

        private static List<string> SecondItems()
        {
            var items = new List<string>();
            for (int s = 0; s < 60; s++)
            {
                items.Add(s.ToString("00", CultureInfo.CurrentCulture));
            }

            return items;
        }

        /// <summary>当前分钟落在分钟列的哪一格（不在步长上时取下一格的下界）。</summary>
        private int MinuteIndexOf(int minute)
        {
            int increment = MinuteIncrement < 1 ? 1 : MinuteIncrement;
            int index = minute / increment;
            int last = (59 + increment) / increment - 1;
            return index > last ? last : index;
        }

        /// <summary>分钟列某一格代表的分钟数。</summary>
        private int MinuteAt(int index)
        {
            int increment = MinuteIncrement < 1 ? 1 : MinuteIncrement;
            return index * increment;
        }

        private void OnDraftCalendarSelected(object sender, EventArgs e)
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

            _draft = ClampToRange(WithTime(picked.Value.Date, _draft.TimeOfDay));
            ReflectDraft();
        }

        private void OnDraftSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing)
            {
                return;
            }

            DateTime value = _draft;
            int hour = PickedIndex(_hourList, value.Hour);
            int minute = MinuteAt(PickedIndex(_minuteList, MinuteIndexOf(value.Minute)));
            int second = ShowSeconds ? PickedIndex(_secondList, value.Second) : 0;

            _draft = ClampToRange(WithTime(value.Date, new TimeSpan(hour, minute, second)));
            ReflectDraft();
        }

        private static int PickedIndex(ListBox list, int fallback)
        {
            if (list == null || list.SelectedIndex < 0)
            {
                return fallback;
            }

            return list.SelectedIndex;
        }

        /// <summary>把暂存值回写给月历与三列，越界被夹过的部分也能立刻看出来。</summary>
        private void ReflectDraft()
        {
            _syncing = true;
            try
            {
                if (_calendar != null)
                {
                    _calendar.SelectedDate = _draft.Date;
                }

                if (_hourList != null)
                {
                    _hourList.SelectedIndex = _draft.Hour;
                }

                if (_minuteList != null)
                {
                    _minuteList.SelectedIndex = MinuteIndexOf(_draft.Minute);
                }

                if (_secondList != null)
                {
                    _secondList.SelectedIndex = _draft.Second;
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnConfirmClick(object sender, RoutedEventArgs e)
        {
            SelectedDateTime = _draft;
            CloseDropDown();
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            CloseDropDown();
        }

        /// <summary>收起时丢掉浮层里的部件引用，下次打开重建。</summary>
        protected override void OnDropDownClosed()
        {
            _calendar = null;
            _hourList = null;
            _minuteList = null;
            _secondList = null;
        }

        /// <summary>浮层按内容尺寸（月历 280 宽 + 时分列），不跟壳子等宽。</summary>
        protected override double GetDropDownWidth()
        {
            return double.NaN;
        }

        /// <summary>无约束时取 240 宽，比日期框宽、比一体面板窄。</summary>
        protected override double PreferredShellWidth
        {
            get { return 240; }
        }

        /// <summary>浮层开着时按 Esc 之外再补一条：Delete / 退格清空未选的值。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!IsDropDownOpen && SelectedDateTime != null && (e.Key == Key.Delete || e.Key == Key.Back))
            {
                Clear();
                e.Handled = true;
                return;
            }

            base.OnKeyDown(e);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                FluentPalette palette = Palette;
                double width = ActualWidth;
                double height = ActualHeight;
                if (width <= 0 || height <= 0)
                {
                    return;
                }

                DrawShellFill(drawingContext);

                DateTime? selected = SelectedDateTime;
                string text = selected != null
                    ? selected.Value.ToString(DateFormat ?? "g", CultureInfo.CurrentCulture)
                    : PlaceholderText;
                Brush textBrush = !IsEnabled
                    ? palette.TextFillDisabledBrush
                    : (selected != null ? palette.TextFillPrimaryBrush : palette.TextPlaceholderBrush);
                DrawText(drawingContext, text, textBrush, new Rect(TextLeftIndent, 0, Math.Max(1, width - TextLeftIndent - GlyphRightInset), height), TextAlignment.Left);

                Brush glyphBrush = IsEnabled ? palette.TextFillSecondaryBrush : palette.TextFillDisabledBrush;
                DrawGlyph(drawingContext, SymbolRegular.CalendarClock24, glyphBrush, GlyphSize,
                    new Rect(width - GlyphRightInset, (height - GlyphSize) / 2, GlyphSize, GlyphSize));

                DrawShellBorder(drawingContext);
                DrawShellFocus(drawingContext);
            }
        }
    }
}
