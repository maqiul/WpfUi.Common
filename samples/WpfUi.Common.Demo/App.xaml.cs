using System.Windows;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo
{
    /// <summary>
    /// 最小可运行示例的入口：这里固定使用深色主题，不跟随系统。
    /// 想要跟随系统，把 ApplySystemTheme 打开即可。
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // ApplicationThemeManager.ApplySystemTheme();
            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
        }
    }
}
