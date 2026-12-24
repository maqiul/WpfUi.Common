using System;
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
    /// 日期选取器（对应 WinformUi 的 <c>FluentCalendarDatePicker</c>）：一个只读壳子，
    /// 点开在下方浮出 <see cref="FluentCalendar"/>，选中即回填并收起。
    /// <para>壳子填充按 常态 / 悬停或展开 / 禁用 三档，右侧一个日历字形，与 WinformUi 同款。</para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectedDate")]
    [Description("日期选取器，点击浮出月历选择日期。")]
    public class FluentCalendarDatePicker : FluentPickerBase
    {
        private const double GlyphSize = 16;
        private const double TextLeftIndent = 12;
        private const double GlyphRightInset = 28;

        /// <summary>创建日期选取器，占位文字与 WinformUi 默认值一致。</summary>
        public FluentCalendarDatePicker()
        {
        }

        /// <summary>选中日期后触发。</summary>
        public event EventHandler DateSelected;

        /// <summary>选中的日期；为空表示未选。</summary>
        [Category("Fluent UI")]
        [Description("选中的日期。")]
        public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
            "SelectedDate",
            typeof(DateTime?),
            typeof(FluentCalendarDatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnSelectedDateChanged));

        public DateTime? SelectedDate
        {
            get { return GetValue(SelectedDateProperty) as DateTime?; }
            set { SetValue(SelectedDateProperty, value); }
        }

        private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCalendarDatePicker picker = (FluentCalendarDatePicker)d;
            EventHandler handler = picker.DateSelected;
            if (handler != null)
            {
                handler(picker, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 未选日期时显示的占位文字。默认随宿主 UI 文化取词：中文 <c>选择日期</c>、其余 <c>Pick a date</c>
        /// （蓝本固定写 <c>Pick a date</c>），取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("未选日期时的占位文字，默认随宿主 UI 文化取词（中文「选择日期」/其余「Pick a date」）。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentCalendarDatePicker),
            new FrameworkPropertyMetadata(UiText.Get("PickDate"), FrameworkPropertyMetadataOptions.AffectsRender));

        public string PlaceholderText
        {
            get { return GetValue(PlaceholderTextProperty) as string; }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        /// <summary>日期显示格式，默认按当前区域的短日期样式。</summary>
        [Category("Fluent UI")]
        [Description("日期显示格式，默认取当前区域的短日期。")]
        public static readonly DependencyProperty DateFormatProperty = DependencyProperty.Register(
            "DateFormat",
            typeof(string),
            typeof(FluentCalendarDatePicker),
            new FrameworkPropertyMetadata("d", FrameworkPropertyMetadataOptions.AffectsRender));

        public string DateFormat
        {
            get { return GetValue(DateFormatProperty) as string; }
            set { SetValue(DateFormatProperty, value); }
        }

        protected override FrameworkElement CreateDropDownContent()
        {
            var calendar = new FluentCalendar { SelectedDate = SelectedDate };
            calendar.DateSelected += delegate
            {
                SelectedDate = calendar.SelectedDate;
                CloseDropDown();
            };
            return calendar;
        }

        /// <summary>浮层按内容尺寸（月历 280 宽），不跟壳子等宽。</summary>
        protected override double GetDropDownWidth()
        {
            return double.NaN;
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

                bool hasDate = SelectedDate.HasValue;
                string text = hasDate
                    ? SelectedDate.Value.ToString(DateFormat ?? "d", CultureInfo.CurrentCulture)
                    : PlaceholderText;
                Brush textBrush = !IsEnabled
                    ? palette.TextFillDisabledBrush
                    : (hasDate ? palette.TextFillPrimaryBrush : palette.TextPlaceholderBrush);
                DrawText(drawingContext, text, textBrush, new Rect(TextLeftIndent, 0, Math.Max(1, width - TextLeftIndent - GlyphRightInset), height), TextAlignment.Left);

                Brush glyphBrush = IsEnabled ? palette.TextFillSecondaryBrush : palette.TextFillDisabledBrush;
                DrawGlyph(drawingContext, SymbolRegular.CalendarLtr24, glyphBrush, GlyphSize,
                    new Rect(width - GlyphRightInset, (height - GlyphSize) / 2, GlyphSize, GlyphSize));

                DrawShellBorder(drawingContext);
                DrawShellFocus(drawingContext);
            }
        }
    }
}
