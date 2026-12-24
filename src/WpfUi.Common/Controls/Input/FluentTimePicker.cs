using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 时间选择器（对应 WinformUi 的 <c>FluentTimePicker</c>）：壳子里显示 <c>00:00</c>，
    /// 点开浮出「时 / 分」两列候选，底部一对确认与取消按钮。
    /// <para>与 WinformUi 一样，两列只是暂存：点确认才写回 <see cref="SelectedTime"/>，点取消什么都不改。</para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectedTime")]
    [Description("时间选择器，时/分两列候选配确认与取消。")]
    public class FluentTimePicker : FluentPickerBase
    {
        private const double ColumnWidth = 80;
        private const double ColumnGap = 4;
        private const double ListHeight = 260;
        private const double ButtonHeight = 30;
        private const double ButtonGap = 6;
        private const double GlyphSize = 16;
        private const double TextLeftIndent = 12;
        private const double GlyphRightInset = 28;

        /// <summary>创建时间选择器，默认停在当前时刻。</summary>
        public FluentTimePicker()
        {
            SetValue(SelectedTimeProperty, DateTime.Now.TimeOfDay);
        }

        /// <summary>选中时间后触发。</summary>
        public event EventHandler TimeSelected;

        /// <summary>当前选中的时间（只用到时与分）。</summary>
        [Category("Fluent UI")]
        [Description("当前选中的时间。")]
        public static readonly DependencyProperty SelectedTimeProperty = DependencyProperty.Register(
            "SelectedTime",
            typeof(TimeSpan),
            typeof(FluentTimePicker),
            new FrameworkPropertyMetadata(DateTime.Now.TimeOfDay, FrameworkPropertyMetadataOptions.AffectsRender, OnSelectedTimeChanged));

        public TimeSpan SelectedTime
        {
            get { return (TimeSpan)GetValue(SelectedTimeProperty); }
            set { SetValue(SelectedTimeProperty, value); }
        }

        private static void OnSelectedTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTimePicker picker = (FluentTimePicker)d;
            EventHandler handler = picker.TimeSelected;
            if (handler != null)
            {
                handler(picker, EventArgs.Empty);
            }
        }

        protected override FrameworkElement CreateDropDownContent()
        {
            TimeSpan time = SelectedTime;

            var hours = new System.Collections.Generic.List<object>();
            for (int h = 0; h < 24; h++)
            {
                hours.Add(h.ToString("00", CultureInfo.CurrentCulture));
            }

            var minutes = new System.Collections.Generic.List<object>();
            for (int m = 0; m < 60; m++)
            {
                minutes.Add(m.ToString("00", CultureInfo.CurrentCulture));
            }

            ListBox hourList = CreateOptionList(ColumnWidth, ListHeight);
            hourList.ItemsSource = hours;
            hourList.SelectedIndex = Clamp(time.Hours, 23);
            hourList.ScrollIntoView(hourList.SelectedItem);

            ListBox minuteList = CreateOptionList(ColumnWidth, ListHeight);
            minuteList.ItemsSource = minutes;
            minuteList.SelectedIndex = Clamp(time.Minutes, 59);
            minuteList.ScrollIntoView(minuteList.SelectedItem);

            var accept = new FluentButton
            {
                Appearance = ControlAppearance.Primary,
                Icon = new SymbolIcon(SymbolRegular.Checkmark24),
                Height = ButtonHeight,
                Margin = new Thickness(0, ButtonGap, 0, 0)
            };
            var cancel = new FluentButton
            {
                Icon = new SymbolIcon(SymbolRegular.Dismiss24),
                Height = ButtonHeight,
                Margin = new Thickness(ColumnGap, ButtonGap, 0, 0)
            };

            accept.Click += delegate
            {
                SelectedTime = new TimeSpan(
                    hourList.SelectedIndex < 0 ? time.Hours : hourList.SelectedIndex,
                    minuteList.SelectedIndex < 0 ? time.Minutes : minuteList.SelectedIndex,
                    0);
                CloseDropDown();
            };
            cancel.Click += delegate { CloseDropDown(); };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ColumnWidth) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ColumnGap) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ColumnWidth) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(ListHeight) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid.SetColumn(hourList, 0);
            Grid.SetColumn(minuteList, 2);
            Grid.SetRow(accept, 1);
            Grid.SetColumn(accept, 0);
            Grid.SetRow(cancel, 1);
            Grid.SetColumn(cancel, 2);
            grid.Children.Add(hourList);
            grid.Children.Add(minuteList);
            grid.Children.Add(accept);
            grid.Children.Add(cancel);
            return grid;
        }

        private static int Clamp(int value, int maximum)
        {
            return value < 0 ? 0 : (value > maximum ? maximum : value);
        }

        /// <summary>无约束时取 WinformUi 的默认宽度 160。</summary>
        protected override double PreferredShellWidth
        {
            get { return 160; }
        }

        /// <summary>浮层宽 172（两列 80 + 间隙 + 左右内边距），不跟壳子等宽。</summary>
        protected override double GetDropDownWidth()
        {
            return ColumnWidth * 2 + ColumnGap;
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

                TimeSpan time = SelectedTime;
                string text = string.Format(CultureInfo.CurrentCulture, "{0:00}:{1:00}", time.Hours, time.Minutes);
                Brush textBrush = IsEnabled ? palette.TextFillPrimaryBrush : palette.TextFillDisabledBrush;
                DrawText(drawingContext, text, textBrush, new Rect(TextLeftIndent, 0, Math.Max(1, width - TextLeftIndent - GlyphRightInset), height), TextAlignment.Left);

                Brush glyphBrush = IsEnabled ? palette.TextFillSecondaryBrush : palette.TextFillDisabledBrush;
                DrawGlyph(drawingContext, SymbolRegular.Clock24, glyphBrush, GlyphSize,
                    new Rect(width - GlyphRightInset, (height - GlyphSize) / 2, GlyphSize, GlyphSize));

                DrawShellBorder(drawingContext);
                DrawShellFocus(drawingContext);
            }
        }
    }
}
