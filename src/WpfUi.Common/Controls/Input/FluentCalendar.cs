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
    /// 自绘月历（对应 WinformUi 的 <c>FluentCalendar</c>）：月份标题 + 左右翻页 + 星期行 + 6×7 日期格。
    /// <para>
    /// 没有套用 WPF 自带的 <see cref="System.Windows.Controls.Calendar"/>：后者要连 <c>CalendarItem</c> / <c>CalendarButton</c> /
    /// <c>CalendarDayButton</c> 三套模板一起换，还要拆掉它自带的年/月决策视图；而 WinformUi 的月历只有
    /// 一个网格，自绘反而更短也更可控。取色全部来自主题调色板，切主题即时重绘。
    /// </para>
    /// <para>今天画成强调色实心圆，选中画成强调色圆角块，跨月日期灰色可见、点它会翻到那个月。</para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectedDate")]
    [Description("Fluent 月历控件，6×7 日期网格，支持翻页与选中。")]
    public class FluentCalendar : Control
    {
        private const double Pad = 8;
        private const double HeaderHeight = 36;
        private const double WeekdayHeight = 24;
        private const int GridRows = 6;
        private const double CellButtonSize = 28;

        /// <summary>无约束时的建议尺寸：单元格正好 30 DIP，与 WinformUi 的月历观感一致。</summary>
        private const double PreferredWidth = 280;

        private const double PreferredHeight = 276;

        private static readonly int PrevGlyph = (int)SymbolRegular.ChevronLeft24;
        private static readonly int NextGlyph = (int)SymbolRegular.ChevronRight24;

        private int _hoverDay;
        private int _hoverHeader;

        /// <summary>创建月历，定位到本月。</summary>
        public FluentCalendar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;
            IsTabStop = false;
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>选中某个日期后触发。</summary>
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

        private FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }

        /// <summary>单元格宽度上限：容器再宽也只长到这里，多出来的宽度用来居中，免得拉成巨型格子。</summary>
        private const double MaxCellWidth = 44;

        private const double MaxCellHeight = 40;

        private double CellWidth
        {
            get { return Math.Max(1, Math.Min(MaxCellWidth, (ActualWidth - Pad * 2) / 7)); }
        }

        private double CellHeight
        {
            get { return Math.Max(1, Math.Min(MaxCellHeight, GridAreaHeight / GridRows)); }
        }

        private double GridAreaHeight
        {
            get { return Math.Max(1, ActualHeight - Pad * 2 - HeaderHeight - WeekdayHeight); }
        }

        private double GridLeft
        {
            get { return Pad + Math.Max(0, (ActualWidth - Pad * 2 - CellWidth * 7) / 2); }
        }

        private double GridTop
        {
            get { return Pad + HeaderHeight + WeekdayHeight + Math.Max(0, (GridAreaHeight - CellHeight * GridRows) / 2); }
        }

        private Rect PrevRect
        {
            get { return new Rect(ActualWidth - Pad - 60, Pad + (HeaderHeight - CellButtonSize) / 2, CellButtonSize, CellButtonSize); }
        }

        private Rect NextRect
        {
            get { return new Rect(ActualWidth - Pad - 28, Pad + (HeaderHeight - CellButtonSize) / 2, CellButtonSize, CellButtonSize); }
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
            int row = index / 7;
            int column = index % 7;
            return new Rect(GridLeft + column * CellWidth, GridTop + row * CellHeight, CellWidth, CellHeight);
        }

        private int CellIndexAt(Point point)
        {
            if (point.Y < GridTop || point.Y > GridTop + GridRows * CellHeight)
            {
                return -1;
            }

            int column = (int)((point.X - GridLeft) / CellWidth);
            int row = (int)((point.Y - GridTop) / CellHeight);
            if (column < 0 || column > 6 || row < 0 || row >= GridRows)
            {
                return -1;
            }

            return row * 7 + column;
        }

        private int HoverDayAt(Point point)
        {
            int index = CellIndexAt(point);
            if (index < 0)
            {
                return 0;
            }

            DateTime date = GridStart.AddDays(index);
            return date.Month == DisplayMonth.Month ? date.Day : 0;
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
            int header = PrevRect.Contains(point) ? 1 : (NextRect.Contains(point) ? 2 : 0);
            int day = HoverDayAt(point);
            if (_hoverHeader != header || _hoverDay != day)
            {
                _hoverHeader = header;
                _hoverDay = day;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverHeader != 0 || _hoverDay != 0)
            {
                _hoverHeader = 0;
                _hoverDay = 0;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            Point point = e.GetPosition(this);
            if (PrevRect.Contains(point))
            {
                SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(-1));
                return;
            }

            if (NextRect.Contains(point))
            {
                SetCurrentValue(DisplayMonthProperty, DisplayMonth.AddMonths(1));
                return;
            }

            int index = CellIndexAt(point);
            if (index >= 0)
            {
                SetCurrentValue(SelectedDateProperty, GridStart.AddDays(index).Date);
                e.Handled = true;
            }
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

        /// <summary>回到今天所在的月份。</summary>
        public void GoToToday()
        {
            SetCurrentValue(DisplayMonthProperty, DateTime.Today);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            FluentPalette palette = Palette;
            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            drawingContext.DrawRectangle(palette.AcrylicBackgroundFillDefaultBrush, null, new Rect(0, 0, width, height));

            // 月份标题 + 翻页按钮
            DrawText(drawingContext,
                DisplayMonth.ToString("Y", CultureInfo.CurrentCulture),
                palette.TextFillPrimaryBrush,
                new Rect(Pad + 4, Pad, Math.Max(1, width - 8 - 64), HeaderHeight),
                FluentTypography.BodySize,
                FontWeights.SemiBold,
                TextAlignment.Left);
            DrawHeaderButton(drawingContext, PrevRect, PrevGlyph, _hoverHeader == 1);
            DrawHeaderButton(drawingContext, NextRect, NextGlyph, _hoverHeader == 2);

            // 星期行
            string[] shortNames = CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames;
            int first = (int)EffectiveFirstDayOfWeek;
            for (int i = 0; i < 7; i++)
            {
                string name = shortNames[(first + i) % 7];
                var rect = new Rect(GridLeft + i * CellWidth, Pad + HeaderHeight, CellWidth, WeekdayHeight);
                DrawText(drawingContext, name, palette.TextFillSecondaryBrush, rect, FluentTypography.BodySize, FontWeights.Normal, TextAlignment.Center);
            }

            // 日期网格
            DateTime today = DateTime.Today;
            DateTime gridStart = GridStart;
            DateTime? selected = SelectedDate;
            for (int i = 0; i < GridRows * 7; i++)
            {
                DateTime date = gridStart.AddDays(i);
                Rect cell = CellRect(i);
                Rect inner = new Rect(cell.X + 3, cell.Y + 2, Math.Max(0, cell.Width - 6), Math.Max(0, cell.Height - 4));
                bool inMonth = date.Month == DisplayMonth.Month;
                bool isToday = date == today;
                bool isSelected = selected.HasValue && date == selected.Value.Date;
                bool isHover = inMonth && date.Day == _hoverDay;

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

                DrawText(drawingContext, date.Day.ToString(CultureInfo.CurrentCulture), textBrush, cell,
                    FluentTypography.BodySize, isSelected ? FontWeights.SemiBold : FontWeights.Normal, TextAlignment.Center);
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
