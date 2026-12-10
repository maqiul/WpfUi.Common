using System;
using System.Windows;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo
{
    /// <summary>
    /// 最小示例：一个计数卡片加一组主题开关，用来说明接入这套库需要写哪些代码（答案是：几乎不需要）。
    /// </summary>
    public partial class MainWindow : Controls.FluentWindow
    {
        private int _count;

        public MainWindow()
        {
            InitializeComponent();
            FollowToggle.IsChecked = ApplicationThemeManager.CurrentTheme == ApplicationTheme.System;
        }

        private void OnAddClick(object sender, RoutedEventArgs e)
        {
            _count++;
            CountLabel.Text = "已点击 " + _count + " 次";
        }

        private void OnResetClick(object sender, RoutedEventArgs e)
        {
            _count = 0;
            CountLabel.Text = "已点击 0 次";
        }

        private void OnLightClick(object sender, RoutedEventArgs e)
        {
            FollowToggle.IsChecked = false;
            ApplicationThemeManager.Apply(ApplicationTheme.Light);
        }

        private void OnDarkClick(object sender, RoutedEventArgs e)
        {
            FollowToggle.IsChecked = false;
            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
        }

        private void OnFollowSystemChecked(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.ApplySystemTheme();
        }

        private void OnFollowSystemUnchecked(object sender, RoutedEventArgs e)
        {
            // 取消跟随后停在当前生效的主题上，避免界面在点击瞬间跳色
            ApplicationThemeManager.Apply(ApplicationThemeManager.EffectiveTheme);
        }
    }
}
