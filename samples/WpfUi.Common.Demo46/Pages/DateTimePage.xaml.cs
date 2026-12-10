using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 日期时间与颜色演示页：对齐蓝本 PickerPage 的三个区块（日期/时间选择、内嵌日历、取色器），
    /// 页面末尾保留 WPF 库特有的 CalendarWithClock 与 Clock/FlipClock 扩展区块。
    /// ColorPicker 的 ColorChanged 只回显色块与 #RRGGBB；更换全局强调色改为显式按钮触发。
    /// </summary>
    public partial class DateTimePage : FluentPage
    {
        /// <summary>构造函数。</summary>
        public DateTimePage()
        {
            InitializeComponent();

            // SelectedDateTime 是 RegisterReadOnly 的依赖属性，XAML 特性赋值会在解析期抛
            // InvalidOperationException，只能用 CLR 属性 setter 初值化。
            DateTimeCombo.SelectedDateTime = new DateTime(2026, 1, 20, 15, 30, 0);
        }

        /// <summary>DatePicker 选完日期：回显「已选: yyyy-MM-dd」。</summary>
        private void OnDateSelected(object sender, EventArgs e)
        {
            if (DatePick == null || DateEchoLabel == null)
            {
                return;
            }

            DateEchoLabel.Text = "已选: " + DatePick.SelectedDate.ToString("yyyy-MM-dd", CultureInfo.CurrentCulture);
        }

        /// <summary>TimePicker 选完时间：回显「已选: X」（蓝本直接输出 TimeSpan）。</summary>
        private void OnTimeSelected(object sender, EventArgs e)
        {
            if (TimePick == null || TimeEchoLabel == null)
            {
                return;
            }

            TimeEchoLabel.Text = "已选: " + TimePick.SelectedTime.ToString();
        }

        /// <summary>内嵌日历点选日期（SelectedDate 可为空）。</summary>
        private void OnCalendarSelected(object sender, EventArgs e)
        {
            if (InlineCalendar == null || CalendarEchoLabel == null)
            {
                return;
            }

            DateTime? selected = InlineCalendar.SelectedDate;
            if (selected.HasValue)
            {
                CalendarEchoLabel.Text = "日历选中: " + selected.Value.ToString("yyyy-MM-dd", CultureInfo.CurrentCulture);
            }
            else
            {
                CalendarEchoLabel.Text = "日历选中: —";
            }
        }

        /// <summary>取色实时输出：只同步 60x60 色块与 #RRGGBB 标签，不改全局强调色。</summary>
        private void OnColorEchoChanged(object sender, EventArgs e)
        {
            if (AccentPicker == null || ColorSwatch == null || HexEchoLabel == null)
            {
                return;
            }

            Color color = AccentPicker.Color;
            ColorSwatch.Background = new SolidColorBrush(color);
            HexEchoLabel.Text = FormatHex(color);
        }

        /// <summary>显式按钮：把当前取到的颜色应用为全局强调色。</summary>
        private void OnApplyAccentClick(object sender, RoutedEventArgs e)
        {
            if (AccentPicker == null)
            {
                return;
            }

            Color color = AccentPicker.Color;
            ApplicationThemeManager.Apply(ApplicationThemeManager.CurrentTheme, color);
            FluentToast.Show("颜色", "已应用全局强调色 " + FormatHex(color), InfoBarSeverity.Success);

            // 主窗口的“深色”菜单勾选项跟着生效主题走
            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host != null)
            {
                host.SyncDarkMenuCheck();
            }
        }

        /// <summary>恢复系统默认强调色，并把取色器拉回该颜色（回显随 ColorChanged 自动跟上）。</summary>
        private void OnAccentResetClick(object sender, RoutedEventArgs e)
        {
            if (AccentPicker == null)
            {
                return;
            }

            ApplicationThemeManager.RefreshAccent();
            AccentPicker.Color = ApplicationThemeManager.AccentColor;

            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host != null)
            {
                host.SyncDarkMenuCheck();
            }
        }

        /// <summary>日历时钟组合点“确定”（SelectedDateTime 依赖属性只读注册，读 CLR 属性即可）。</summary>
        private void OnDateTimeConfirmed(object sender, EventArgs e)
        {
            if (DateTimeCombo == null || ComboEchoLabel == null)
            {
                return;
            }

            ComboEchoLabel.Text = "组合确认: " + DateTimeCombo.SelectedDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture);
        }

        /// <summary>关掉系统时间同步，手动把时钟拨到 12:00。</summary>
        private void OnClockNoonClick(object sender, RoutedEventArgs e)
        {
            if (AnalogClock == null)
            {
                return;
            }

            AnalogClock.UseSystemTime = false;
            AnalogClock.Time = DateTime.Today.Add(new TimeSpan(12, 0, 0));
        }

        /// <summary>把颜色格式化成 #RRGGBB。</summary>
        private static string FormatHex(Color color)
        {
            return "#"
                + ((int)color.R).ToString("X2", CultureInfo.InvariantCulture)
                + ((int)color.G).ToString("X2", CultureInfo.InvariantCulture)
                + ((int)color.B).ToString("X2", CultureInfo.InvariantCulture);
        }
    }
}
