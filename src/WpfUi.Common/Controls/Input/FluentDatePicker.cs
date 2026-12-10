using System;
using System.Collections.Generic;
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
    /// 分段日期选择器（对应 WinformUi 的 <c>FluentDatePicker</c>，即 WinUI 的 DatePicker）：
    /// 壳子里并排「日 / 月 / 年」三段，点哪段就在该段下方浮出对应候选列表。
    /// <para>候选与 WinformUi 一致：日按当月天数、月取当前区域的月名、年为当前年 ± <see cref="YearSpan"/>。
    /// 改月或改年时把日夹到目标月份的天数以内，不会出现 2 月 31 日。</para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectedDate")]
    [Description("分段日期选择器，日/月/年三段各自弹出候选。")]
    public class FluentDatePicker : FluentPickerBase
    {
        private const int DaySegment = 1;
        private const int MonthSegment = 2;
        private const int YearSegment = 3;

        private int _hoverSegment;
        private int _openSegment;

        /// <summary>创建分段日期选择器，默认选中今天。</summary>
        public FluentDatePicker()
        {
            SetValue(SelectedDateProperty, DateTime.Today);
        }

        /// <summary>选中日期后触发。</summary>
        public event EventHandler DateSelected;

        /// <summary>当前选中的日期。</summary>
        [Category("Fluent UI")]
        [Description("当前选中的日期。")]
        public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
            "SelectedDate",
            typeof(DateTime),
            typeof(FluentDatePicker),
            new FrameworkPropertyMetadata(DateTime.Today, FrameworkPropertyMetadataOptions.AffectsRender, OnSelectedDateChanged));

        public DateTime SelectedDate
        {
            get { return (DateTime)GetValue(SelectedDateProperty); }
            set { SetValue(SelectedDateProperty, value); }
        }

        private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentDatePicker picker = (FluentDatePicker)d;
            picker.InvalidateVisual();
            EventHandler handler = picker.DateSelected;
            if (handler != null)
            {
                handler(picker, EventArgs.Empty);
            }
        }

        /// <summary>年份候选的上下跨度（默认 50 年，与 WinformUi 一致）。</summary>
        [Category("Fluent UI")]
        [Description("年份候选的上下跨度。")]
        public static readonly DependencyProperty YearSpanProperty = DependencyProperty.Register(
            "YearSpan",
            typeof(int),
            typeof(FluentDatePicker),
            new PropertyMetadata(50));

        public int YearSpan
        {
            get { return (int)GetValue(YearSpanProperty); }
            set { SetValue(YearSpanProperty, value); }
        }

        private Rect SegmentRect(int segment)
        {
            double width = Math.Max(1, (ActualWidth - 1) / 3);
            return new Rect(0.5 + (segment - 1) * width, 0.5, width, Math.Max(0, ActualHeight - 1));
        }

        private int SegmentAt(Point point)
        {
            for (int i = DaySegment; i <= YearSegment; i++)
            {
                if (SegmentRect(i).Contains(point))
                {
                    return i;
                }
            }

            return 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int segment = SegmentAt(e.GetPosition(this));
            if (_hoverSegment != segment)
            {
                _hoverSegment = segment;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverSegment != 0)
            {
                _hoverSegment = 0;
                InvalidateVisual();
            }
        }

        /// <summary>按下时按落点决定打开哪一段（基类只负责壳子状态）。</summary>
        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || !IsEnabled)
            {
                return;
            }

            int segment = SegmentAt(e.GetPosition(this));
            if (segment == 0)
            {
                return;
            }

            _pendingSegment = segment;
            base.OnMouseDown(e);
            e.Handled = true;
        }

        private int _pendingSegment;

        protected override FrameworkElement CreateDropDownContent()
        {
            int segment = _openSegment;
            List<object> items;
            int selected;
            BuildSegment(segment, out items, out selected);

            ListBox list = CreateOptionList(double.NaN, Math.Min(items.Count * OptionItemHeight + 8, MaxDropDownHeight));
            list.ItemsSource = items;
            list.SelectedIndex = selected;
            list.ScrollIntoView(items[selected]);
            list.SelectionChanged += delegate
            {
                if (list.SelectedIndex < 0)
                {
                    return;
                }

                ApplySegment(segment, list.SelectedIndex);
                CloseDropDown();
            };
            return list;
        }

        private void BuildSegment(int segment, out List<object> items, out int selected)
        {
            items = new List<object>();
            DateTime date = SelectedDate;
            if (segment == DaySegment)
            {
                int days = DateTime.DaysInMonth(date.Year, date.Month);
                for (int d = 1; d <= days; d++)
                {
                    items.Add(d);
                }

                selected = date.Day - 1;
                return;
            }

            if (segment == MonthSegment)
            {
                string[] names = CultureInfo.CurrentCulture.DateTimeFormat.MonthNames;
                for (int m = 0; m < 12; m++)
                {
                    items.Add(names[m]);
                }

                selected = date.Month - 1;
                return;
            }

            int span = YearSpan < 0 ? 0 : YearSpan;
            for (int y = date.Year - span; y <= date.Year + span; y++)
            {
                items.Add(y);
            }

            selected = span;
        }

        private void ApplySegment(int segment, int index)
        {
            DateTime date = SelectedDate;
            if (segment == DaySegment)
            {
                SelectedDate = new DateTime(date.Year, date.Month, index + 1);
                return;
            }

            if (segment == MonthSegment)
            {
                int month = index + 1;
                int day = Math.Min(date.Day, DateTime.DaysInMonth(date.Year, month));
                SelectedDate = new DateTime(date.Year, month, day);
                return;
            }

            int year = date.Year - (YearSpan < 0 ? 0 : YearSpan) + index;
            int clampDay = Math.Min(date.Day, DateTime.DaysInMonth(year, date.Month));
            SelectedDate = new DateTime(year, date.Month, clampDay);
        }

        /// <summary>候选列表单项高度，与 <c>FluentSuggestionItemStyle</c> 的行高对齐。</summary>
        private const double OptionItemHeight = 34;

        private const double MaxDropDownHeight = 320;

        /// <summary>浮层对齐到当前打开的那一段，宽度取该段宽度。</summary>
        /// <summary>分段选择器比日历框宽一些，和 WinformUi 的 260×32 一致。</summary>
        protected override double PreferredShellWidth
        {
            get { return 260; }
        }

        protected override double GetDropDownWidth()
        {
            return _openSegment == 0 ? ActualWidth : SegmentRect(_openSegment).Width;
        }

        protected override double DropDownHorizontalOffset
        {
            get { return _openSegment == 0 ? 0 : SegmentRect(_openSegment).X; }
        }

        /// <summary>按下时先记住落点属于哪一段，供浮层对齐与取候选使用。</summary>
        protected override bool PrepareDropDown()
        {
            _openSegment = _pendingSegment != 0 ? _pendingSegment : DaySegment;
            _pendingSegment = 0;
            InvalidateVisual();
            return _openSegment != 0;
        }

        /// <summary>
        /// 日/月/年各是一个浮层：浮层开着时点在另一段上就该换一段，点在同一段（或段间隙）才是收起。
        /// 基类在这一步之后才关浮层，所以这里读到的 <see cref="_openSegment"/> 还是当前那段。
        /// </summary>
        protected override bool ShouldReopenDropDown(Point position)
        {
            int segment = SegmentAt(position);
            return segment != 0 && segment != _openSegment;
        }

        protected override void OnDropDownClosed()
        {
            _openSegment = 0;
            InvalidateVisual();
        }

        /// <summary>键盘打开时默认落在第一段。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_pendingSegment == 0 && (e.Key == Key.Space || e.Key == Key.Enter || e.Key == Key.F4))
            {
                _pendingSegment = DaySegment;
            }

            base.OnKeyDown(e);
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

            DrawShellFill(drawingContext);

            DateTime date = SelectedDate;
            string[] texts =
            {
                date.Day.ToString(CultureInfo.CurrentCulture),
                CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(date.Month),
                date.Year.ToString(CultureInfo.CurrentCulture)
            };

            for (int i = DaySegment; i <= YearSegment; i++)
            {
                Rect rect = SegmentRect(i);
                if (IsEnabled && _hoverSegment == i)
                {
                    Rect hover = new Rect(rect.X + 2, rect.Y + 2, Math.Max(0, rect.Width - 4), Math.Max(0, rect.Height - 4));
                    FluentPainting.FillRoundedRect(drawingContext, palette.ControlFillSecondaryBrush, hover, FluentMetrics.ControlCornerRadius);
                }

                Brush brush = IsEnabled ? palette.TextFillPrimaryBrush : palette.TextFillDisabledBrush;
                DrawText(drawingContext, texts[i - 1], brush, rect, TextAlignment.Center);

                if (i < YearSegment)
                {
                    drawingContext.DrawLine(new Pen(palette.DividerStrokeDefaultBrush, 1),
                        new Point(rect.Right, 6), new Point(rect.Right, height - 6));
                }
            }

            DrawShellBorder(drawingContext);
            DrawShellFocus(drawingContext);
        }
    }
}
