using System;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo46
{
    /// <summary>
    /// 窗口效果演示窗：即时切换 WindowBackdrop（None / Mica / Acrylic / Tabbed）、
    /// CornerPreference（Default / DoNotRound / Round / RoundSmall）与
    /// ExtendsContentIntoTitleBar / UseDarkTitleBar，对应蓝本的 ChromeDemoForm。
    /// </summary>
    public partial class ChromeDemoWindow : FluentWindow
    {
        public ChromeDemoWindow()
        {
            InitializeComponent();
        }

        /// <summary>Tag 携带 WindowBackdropType 成员名，逐字对齐枚举。</summary>
        private void OnBackdropClick(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null)
            {
                return;
            }

            WindowBackdropType backdrop = (WindowBackdropType)Enum.Parse(typeof(WindowBackdropType), Convert.ToString(button.Tag));
            WindowBackdrop = backdrop;
            UpdateStateLabel();
            FluentToast.Show("系统背景", "WindowBackdrop 已切换为 " + backdrop.ToString() + "。", InfoBarSeverity.Informational);
        }

        /// <summary>Tag 携带 WindowCornerPreference 成员名。</summary>
        private void OnCornerClick(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null)
            {
                return;
            }

            WindowCornerPreference corner = (WindowCornerPreference)Enum.Parse(typeof(WindowCornerPreference), Convert.ToString(button.Tag));
            CornerPreference = corner;
            UpdateStateLabel();
        }

        private void OnExtendChecked(object sender, RoutedEventArgs e)
        {
            ExtendsContentIntoTitleBar = true;
        }

        private void OnExtendUnchecked(object sender, RoutedEventArgs e)
        {
            ExtendsContentIntoTitleBar = false;
        }

        private void OnDarkTitleChecked(object sender, RoutedEventArgs e)
        {
            UseDarkTitleBar = true;
        }

        private void OnDarkTitleUnchecked(object sender, RoutedEventArgs e)
        {
            // null 表示跟随当前应用主题
            UseDarkTitleBar = null;
        }

        private void OnHelpClick(object sender, EventArgs e)
        {
            FluentToast.Show("帮助", "真实应用里这里会打开窗口效果文档。", InfoBarSeverity.Informational);
        }

        private void UpdateStateLabel()
        {
            BackdropStateLabel.Text = WindowBackdrop.ToString() + " · " + CornerPreference.ToString();
        }
    }
}
