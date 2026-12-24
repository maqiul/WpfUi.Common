using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentCalendar"/> 的显示档位：日网格、月份网格、年份网格。
    /// <para>
    /// 与原生 WPF <c>Calendar.CalendarMode</c> 及 WinUI <c>CalendarViewMode</c> 的三态同构。蓝本
    /// <c>FluentCalendar</c> 只有 <see cref="FluentCalendarView.Day"/> 一档（同样只有一对翻月箭头），
    /// 另两档是本库为「远期日期」场景自加的能力，属有意偏离，不是蓝本行为。
    /// </para>
    /// </summary>
    public enum FluentCalendarView
    {
        /// <summary>6×7 日期网格，左右箭头翻一月。</summary>
        Day,

        /// <summary>4×3 月份网格，左右箭头翻一年。</summary>
        Month,

        /// <summary>4×3 年份网格（每页 12 年），左右箭头翻一页。</summary>
        Year
    }

    /// <summary>
    /// 自绘日历（对应 WinformUi 的 <c>FluentCalendar</c>）：可点标题在日 / 年 / 月三态之间循环，
    /// 日态是月份标题 + 翻页 + 星期行 + 6×7 日期格。
    /// <para>
    /// 没有套用 WPF 自带的 <see cref="System.Windows.Controls.Calendar"/>：后者要连 <c>CalendarItem</c> / <c>CalendarButton</c> /
    /// <c>CalendarDayButton</c> 三套模板一起换，还要拆掉它自带的年/月决策视图；而 WinformUi 的月历只有
    /// 一个网格，自绘反而更短也更可控。取色全部来自主题调色板，切主题即时重绘。
    /// </para>
    /// <para>今天画成强调色实心圆，选中画成强调色圆角块，跨月日期灰色可见、点它会翻到那个月。</para>
    /// <para>
    /// 年 / 月两态是为了让远期日期够得着：只有翻月箭头时，从 2026 走到 2130 要按 104 次下箭头。
    /// 现在点标题进年态、每页 12 年，九次翻页即可抵达。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectedDate")]
    [Description("Fluent 日历控件，日 / 月 / 年三态网格，支持翻月翻年与选中。")]
    public class FluentCalendar : Control
    {
        private const double Pad = 8;
        private const double HeaderHeight = 36;
        private const double WeekdayHeight = 24;
        private const int GridRows = 6;
        private const int CompactRows = 3;
        private const int CompactColumns = 4;
        private const double CellButtonSize = 28;

        /// <summary>年态每页年份数，正好铺满 4×3。</summary>
        private const int YearPageSize = 12;

        /// <summary>无约束时的建议尺寸：单元格正好 30 DIP，与 WinformUi 的月历观感一致。</summary>
        private const double PreferredWidth = 280;

        private const double PreferredHeight = 276;

        private static readonly int PrevGlyph = (int)SymbolRegular.ChevronLeft24;
        private static readonly int NextGlyph = (int)SymbolRegular.ChevronRight24;
        private static readonly int PrevYearGlyph = (int)SymbolRegular.ChevronDoubleLeft20;
        private static readonly int NextYearGlyph = (int)SymbolRegular.ChevronDoubleRight20;

        private int _hoverCell = -1;
        private int _hoverHeader;

        /// <summary>创建日历，定位到本月、日态。</summary>
        public FluentCalendar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;
            IsTabStop = false;
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>选中某个日期后触发。年态、月态只翻视图，不会触发本事件。</summary>
        public event EventHandler DateSelected;

        /// <summary>显示的月份变化后触发。</summary>
        public event EventHandler DisplayMonthChanged;

        /// <summary>当前显示的月份，始终归一到当月 1 号。</summary>
        [Category("Fluent UI")]
        [Description("当前显示的月份。")]
        public static readonly DependencyProperty DisplayMonthProperty = DependencyProperty.Register(
            "DisplayMonth",
            typeof(DateTime),
            typeof(FluentCalendar),
            new FrameworkPropertyMetadata(DateTime.Today, FrameworkPropertyMetadataOptions.AffectsMeasure, OnDisplayMonthChanged, CoerceMonth));

        public DateTime DisplayMonth
        {
            get { return (DateTime)GetValue(DisplayMonthProperty); }
            set { SetValue(DisplayMonthProperty, value); }
        }

        private static object CoerceMonth(DependencyObject d, object baseValue)
        {
            DateTime value = (DateTime)baseValue;
            if (value.Day == 1)
            {
                return value;
            }

            return new DateTime(value.Year, value.Month, 1);
        }

        private static void OnDisplayMonthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendar calendar = (FluentCalendar)d;
            calendar.InvalidateVisual();
            EventHandler handler = calendar.DisplayMonthChanged;
            if (handler != null)
            {
                handler(calendar, EventArgs.Empty);
            }
        }

        /// <summary>选中的日期；为空表示无选中。</summary>
        [Category("Fluent UI")]
        [Description("选中的日期。")]
        public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
            "SelectedDate",
            typeof(DateTime?),
            typeof(FluentCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnSelectedDateChanged));

        public DateTime? SelectedDate
        {
            get { return GetValue(SelectedDateProperty) as DateTime?; }
            set { SetValue(SelectedDateProperty, value); }
        }

        private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendar calendar = (FluentCalendar)d;
            DateTime? value = e.NewValue as DateTime?;
            if (value.HasValue)
            {
                // 选中跨月日期时把视图翻过去，否则选完看不见
                calendar.SetCurrentValue(DisplayMonthProperty, value.Value.Date);
            }

            EventHandler handler = calendar.DateSelected;
            if (handler != null)
            {
                handler(calendar, EventArgs.Empty);
            }
        }

        /// <summary>显示档位。点表头标题按 日 → 年 → 月 → 日 循环。</summary>
        [Category("Fluent UI")]
        [Description("显示档位：日网格、月份网格或年份网格。")]
        public static readonly DependencyProperty ViewProperty = DependencyProperty.Register(
            "View",
            typeof(FluentCalendarView),
            typeof(FluentCalendar),
            new FrameworkPropertyMetadata(FluentCalendarView.Day, FrameworkPropertyMetadataOptions.AffectsRender, OnViewChanged));

        public FluentCalendarView View
        {
            get { return (FluentCalendarView)GetValue(ViewProperty); }
            set { SetValue(ViewProperty, value); }
        }

        private static void OnViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 换档后旧格子的悬停索引没有意义，留着会给新档的第一格画上底色
            ((FluentCalendar)d)._hoverCell = -1;
        }

        private FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }

        /// <summary>单元格宽度上限：容器再宽也只长到这里，多出来的宽度用来居中，免得拉成巨型格子。</summary>
        private const double MaxCellWidth = 44;

        private const double MaxCellHeight = 40;

        private bool IsDayView
        {
            get { return View == FluentCalendarView.Day; }
        }

        private int GridColumns
        {
            get { return IsDayView ? 7 : CompactColumns; }
        }

        private int GridRowCount
        {
            get { return IsDayView ? GridRows : CompactRows; }
        }

        private int CellCount
        {
            get { return GridColumns * GridRowCount; }
        }

        private double CellWidth
        {
            get { return Math.Max(1, Math.Min(MaxCellWidth, (ActualWidth - Pad * 2) / GridColumns)); }
        }

        private double CellHeight
        {
            get { return Math.Max(1, Math.Min(MaxCellHeight, GridAreaHeight / GridRowCount)); }
        }

        private double GridAreaHeight
        {
            get { return Math.Max(1, ActualHeight - Pad * 2 - HeaderHeight - WeekdayHeight); }
        }

        private double GridLeft
        {
            get { return Pad + Math.Max(0, (ActualWidth - Pad * 2 - CellWidth * GridColumns) / 2); }
        }

        // 年 / 月态不画星期行，但仍给那一行留位：切档时网格不上移，指针不会从格子滑到表头
        private double GridTop
        {
            get { return Pad + HeaderHeight + WeekdayHeight + Math.Max(0, (GridAreaHeight - CellHeight * GridRowCount) / 2); }
        }

        private Rect PrevRect
        {
            get { return ArrowRect(ActualWidth - Pad - (IsDayView ? 92 : 60)); }
        }

        private Rect NextRect
        {
            get { return ArrowRect(ActualWidth - Pad - (IsDayView ? 60 : 28)); }
        }

        private Rect PrevYearRect
        {
            get { return IsDayView ? ArrowRect(ActualWidth - Pad - 124) : Rect.Empty; }
        }

        private Rect NextYearRect
        {
            get { return IsDayView ? ArrowRect(ActualWidth - Pad - 28) : Rect.Empty; }
        }

        private static Rect ArrowRect(double left)
        {
            return new Rect(left, Pad + (HeaderHeight - CellButtonSize) / 2, CellButtonSize, CellButtonSize);
        }

        private Rect TitleRect
        {
            get
            {
                double left = Pad + 4;
                double right = ActualWidth - Pad - (IsDayView ? 124 : 60) - 4;
                return new Rect(left, Pad, Math.Max(1, right - left), HeaderHeight);
            }
        }

        /// <summary>年态这一页的第一年，对齐到 12 的整倍数，保证跨年翻页不重不漏。</summary>
        private int YearPageStart
        {
            get { return DisplayMonth.Year - ((DisplayMonth.Year % YearPageSize) + YearPageSize) % YearPageSize; }
        }

        /// <summary>网格起始日：本月 1 号往前退到本周第一天。</summary>
        private DateTime GridStart
        {
            get
            {
                DateTime month = DisplayMonth;
                int offset = ((int)month.DayOfWeek - (int)EffectiveFirstDayOfWeek + 7) % 7;
                return month.AddDays(-offset);
            }
        }

        /// <summary>每周第一天，默认取当前区域设置。</summary>
        [Category("Fluent UI")]
        [Description("每周第一天，默认跟随区域设置。")]
        public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
            "FirstDayOfWeek",
            typeof(DayOfWeek?),
            typeof(FluentCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public DayOfWeek? FirstDayOfWeek
        {
            get { return GetValue(FirstDayOfWeekProperty) as DayOfWeek?; }
            set { SetValue(FirstDayOfWeekProperty, value); }
        }

        private DayOfWeek EffectiveFirstDayOfWeek
        {
            get
            {
                DayOfWeek? configured = FirstDayOfWeek;
                return configured ?? CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            }
        }

        private Rect CellRect(int index)
        {
            int row = index / GridColumns;
            int column = index % GridColumns;
            return new Rect(GridLeft + column * CellWidth, GridTop + row * CellHeight, CellWidth, CellHeight);
        }

        private int CellIndexAt(Point point)
        {
            if (point.Y < GridTop || point.Y > GridTop + GridRowCount * CellHeight)
            {
                return -1;
            }

            int column = (int)((point.X - GridLeft) / CellWidth);
            int row = (int)((point.Y - GridTop) / CellHeight);
            if (column < 0 || column >= GridColumns || row < 0 || row >= GridRowCount)
            {
                return -1;
            }

            int index = row * GridColumns + column;
            return index < CellCount && IsCellVisible(index) ? index : -1;
        }

        private bool IsCellVisible(int index)
        {
            int year = CellYear(index);
            return year >= DateTime.MinValue.Year && year <= DateTime.MaxValue.Year;
        }

        /// <summary>该格代表的年份；越过 <c>DateTime</c> 能表达的边界时给 0，命中与绘制都按此跳过。</summary>
        private int CellYear(int index)
        {
            FluentCalendarView view = View;
            if (view == FluentCalendarView.Day)
            {
                DateTime start = GridStart;
                return index > (DateTime.MaxValue - start).Days ? 0 : start.AddDays(index).Year;
            }

            if (view == FluentCalendarView.Month)
            {
                return DisplayMonth.Year;
            }

            return YearPageStart + index;
        }

        private int HoverCellAt(Point point)
        {
            int index = CellIndexAt(point);
            if (index < 0)
            {
                return -1;
            }

            if (IsDayView)
            {
                // 跨月日格保持「可见但不给悬停反馈」，与蓝本一致
                return GridStart.AddDays(index).Month == DisplayMonth.Month ? index : -1;
            }

            return index;
        }

        private int HeaderHitAt(Point point)
        {
            if (PrevRect.Contains(point))
            {
                return 1;
            }

            if (NextRect.Contains(point))
            {
                return 2;
            }

            if (TitleRect.Contains(point))
            {
                return 3;
            }

            if (PrevYearRect.Contains(point))
            {
                return 4;
            }

            return NextYearRect.Contains(point) ? 5 : 0;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height;
            return new Size(width, height);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point point = e.GetPosition(this);
            int header = HeaderHitAt(point);
            int cell = HoverCellAt(point);
            if (_hoverHeader != header || _hoverCell != cell)
            {
                _hoverHeader = header;
                _hoverCell = cell;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverHeader != 0 || _hoverCell >= 0)
            {
                _hoverHeader = 0;
                _hoverCell = -1;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            e.Handled = HandleClick(e.GetPosition(this));
        }

        /// <summary>
        /// 按表头命中区、再按网格的顺序消化一次点击，返回该点是否落在需要拦下的区域（箭头不拦，留给宿主照常收到冒泡）。
        /// </summary>
        private bool HandleClick(Point point)
        {
            if (PrevYearRect.Contains(point))
            {
                GoToPreviousYear();
                return false;
            }

            if (NextYearRect.Contains(point))
            {
                GoToNextYear();
                return false;
            }

            if (PrevRect.Contains(point))
            {
                Step(-1);
                return false;
            }

            if (NextRect.Contains(point))
            {
                Step(1);
                return false;
            }

            if (TitleRect.Contains(point))
            {
                SetCurrentValue(ViewProperty, NextView());
                return true;
            }

            int index = CellIndexAt(point);
            if (index < 0)
            {
                return false;
            }

            switch (View)
            {
                case FluentCalendarView.Year:
                    SetYear(YearPageStart + index);
                    SetCurrentValue(ViewProperty, FluentCalendarView.Month);
                    break;

                case FluentCalendarView.Month:
                    SetMonth(index + 1);
                    SetCurrentValue(ViewProperty, FluentCalendarView.Day);
                    break;

                default:
                    SetCurrentValue(SelectedDateProperty, GridStart.AddDays(index).Date);
                    return true;
            }

            return false;
        }

        /// <summary>点标题后的下一档：日 → 年 → 月 → 日。</summary>
        private FluentCalendarView NextView()
        {
            switch (View)
            {
                case FluentCalendarView.Day:
                    return FluentCalendarView.Year;

                case FluentCalendarView.Year:
                    return FluentCalendarView.Month;

                default:
                    return FluentCalendarView.Day;
            }
        }

        /// <summary>表头左右箭头的步长按档位取：日态翻月、月态翻年、年态翻一页。</summary>
        private void Step(int direction)
        {
            switch (View)
            {
                case FluentCalendarView.Year:
                    AddYears(direction * YearPageSize);
                    break;

                case FluentCalendarView.Month:
                    AddYears(direction);
                    break;

                default:
                    SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(direction));
                    break;
            }
        }

        private void AddYears(int delta)
        {
            int year = DisplayMonth.Year + delta;
            if (year < DateTime.MinValue.Year || year > DateTime.MaxValue.Year)
            {
                return;
            }

            SetCurrentValue(DisplayMonthProperty, new DateTime(year, DisplayMonth.Month, 1));
        }

        private void SetYear(int year)
        {
            if (year < DateTime.MinValue.Year || year > DateTime.MaxValue.Year)
            {
                return;
            }

            // 保留当前月份，选完年直接进月态时月份列还停在原位
            SetCurrentValue(DisplayMonthProperty, new DateTime(year, DisplayMonth.Month, 1));
        }

        private void SetMonth(int month)
        {
            SetCurrentValue(DisplayMonthProperty, new DateTime(DisplayMonth.Year, month, 1));
        }

        /// <summary>上翻一月。</summary>
        public void GoToPreviousMonth()
        {
            SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(-1));
        }

        /// <summary>下翻一月。</summary>
        public void GoToNextMonth()
        {
            SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(1));
        }

        /// <summary>上翻一年：日态与月态的表头按钮走的就是这一步。</summary>
        public void GoToPreviousYear()
        {
            AddYears(-1);
        }

        /// <summary>下翻一年。</summary>
        public void GoToNextYear()
        {
            AddYears(1);
        }

        /// <summary>回到今天所在的月份与日态。</summary>
        public void GoToToday()
        {
            SetCurrentValue(ViewProperty, FluentCalendarView.Day);
            SetCurrentValue(DisplayMonthProperty, DateTime.Today);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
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

                drawingContext.DrawRectangle(palette.AcrylicBackgroundFillDefaultBrush, null, new Rect(0, 0, width, height));

                DrawHeader(drawingContext, palette);

                if (IsDayView)
                {
                    DrawWeekdays(drawingContext, palette);
                }

                DateTime today = DateTime.Today;
                DateTime? selected = SelectedDate;
                for (int i = 0; i < CellCount; i++)
                {
                    if (!IsCellVisible(i))
                    {
                        continue;
                    }

                    Rect cell = CellRect(i);
                    Rect inner = new Rect(cell.X + 3, cell.Y + 2, Math.Max(0, cell.Width - 6), Math.Max(0, cell.Height - 4));
                    bool inMonth = IsCellInMonth(i);
                    bool isToday = IsCellToday(i, today);
                    bool isSelected = IsCellSelected(i, selected);
                    bool isHover = i == _hoverCell;

                    if (isSelected)
                    {
                        FluentPainting.FillRoundedRect(drawingContext, palette.SystemAccentColorPrimaryBrush, inner, FluentMetrics.ControlCornerRadius);
                    }
                    else if (isToday)
                    {
                        double diameter = Math.Min(inner.Width, inner.Height);
                        drawingContext.DrawEllipse(palette.SystemAccentColorPrimaryBrush, null,
                            new Point(inner.X + inner.Width / 2, inner.Y + inner.Height / 2), diameter / 2, diameter / 2);
                    }
                    else if (isHover)
                    {
                        FluentPainting.FillRoundedRect(drawingContext, palette.SubtleFillSecondaryBrush, inner, FluentMetrics.ControlCornerRadius);
                    }

                    Brush textBrush;
                    if (isSelected || isToday)
                    {
                        textBrush = palette.TextOnAccentPrimaryBrush;
                    }
                    else if (!inMonth)
                    {
                        textBrush = palette.TextFillDisabledBrush;
                    }
                    else
                    {
                        textBrush = palette.TextFillPrimaryBrush;
                    }

                    DrawText(drawingContext, CellLabel(i), textBrush, cell,
                        FluentTypography.BodySize, isSelected ? FontWeights.SemiBold : FontWeights.Normal, TextAlignment.Center);
                }
            }
        }

        private void DrawHeader(DrawingContext drawingContext, FluentPalette palette)
        {
            if (_hoverHeader == 3)
            {
                FluentPainting.FillRoundedRect(drawingContext, palette.SubtleFillSecondaryBrush,
                    new Rect(TitleRect.X - 2, TitleRect.Y + (TitleRect.Height - CellButtonSize) / 2, TitleRect.Width + 4, CellButtonSize),
                    FluentMetrics.ControlCornerRadius);
            }

            DrawText(drawingContext, TitleText(), palette.TextFillPrimaryBrush, TitleRect,
                FluentTypography.BodySize, FontWeights.SemiBold, TextAlignment.Left);

            if (IsDayView)
            {
                DrawHeaderButton(drawingContext, PrevYearRect, PrevYearGlyph, _hoverHeader == 4);
            }

            DrawHeaderButton(drawingContext, PrevRect, PrevGlyph, _hoverHeader == 1);
            DrawHeaderButton(drawingContext, NextRect, NextGlyph, _hoverHeader == 2);

            if (IsDayView)
            {
                DrawHeaderButton(drawingContext, NextYearRect, NextYearGlyph, _hoverHeader == 5);
            }
        }

        private string TitleText()
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            switch (View)
            {
                case FluentCalendarView.Year:
                    return YearPageStart.ToString(culture) + " - " + (YearPageStart + YearPageSize - 1).ToString(culture);

                case FluentCalendarView.Month:
                    return DisplayMonth.Year.ToString(culture);

                default:
                    return DisplayMonth.ToString("Y", culture);
            }
        }

        private void DrawWeekdays(DrawingContext drawingContext, FluentPalette palette)
        {
            string[] shortNames = CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames;
            int first = (int)EffectiveFirstDayOfWeek;
            for (int i = 0; i < 7; i++)
            {
                string name = shortNames[(first + i) % 7];
                var rect = new Rect(GridLeft + i * CellWidth, Pad + HeaderHeight, CellWidth, WeekdayHeight);
                DrawText(drawingContext, name, palette.TextFillSecondaryBrush, rect, FluentTypography.BodySize, FontWeights.Normal, TextAlignment.Center);
            }
        }

        private string CellLabel(int index)
        {
            switch (View)
            {
                case FluentCalendarView.Year:
                    return (YearPageStart + index).ToString(CultureInfo.CurrentCulture);

                case FluentCalendarView.Month:
                    return CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedMonthNames[index];

                default:
                    return GridStart.AddDays(index).Day.ToString(CultureInfo.CurrentCulture);
            }
        }

        private bool IsCellInMonth(int index)
        {
            if (View != FluentCalendarView.Day)
            {
                return true;
            }

            return GridStart.AddDays(index).Month == DisplayMonth.Month;
        }

        private bool IsCellToday(int index, DateTime today)
        {
            switch (View)
            {
                case FluentCalendarView.Year:
                    return YearPageStart + index == today.Year;

                case FluentCalendarView.Month:
                    return DisplayMonth.Year == today.Year && index + 1 == today.Month;

                default:
                    return GridStart.AddDays(index).Date == today;
            }
        }

        private bool IsCellSelected(int index, DateTime? selected)
        {
            if (!selected.HasValue)
            {
                return false;
            }

            switch (View)
            {
                case FluentCalendarView.Year:
                    return YearPageStart + index == selected.Value.Year;

                case FluentCalendarView.Month:
                    return DisplayMonth.Year == selected.Value.Year && index + 1 == selected.Value.Month;

                default:
                    return GridStart.AddDays(index).Date == selected.Value.Date;
            }
        }

        private void DrawHeaderButton(DrawingContext drawingContext, Rect rect, int glyph, bool hovered)
        {
            if (hovered)
            {
                FluentPainting.FillRoundedRect(drawingContext, Palette.SubtleFillSecondaryBrush, rect, FluentMetrics.ControlCornerRadius);
            }

            FluentPainting.DrawGlyph(drawingContext, FluentTypography.Glyph(glyph), Palette.TextFillPrimaryBrush,
                FluentTypography.BodySize, rect, this);
        }

        private void DrawText(DrawingContext drawingContext, string text, Brush brush, Rect rect, double size, FontWeight weight, TextAlignment alignment)
        {
            FormattedText formatted = FluentPainting.Text(text, brush, FluentTypography.Text, size, weight, rect.Width, alignment, this);
            drawingContext.DrawText(formatted, new Point(rect.X, rect.Y + Math.Max(0, (rect.Height - formatted.Height) / 2)));
        }
    }
}
