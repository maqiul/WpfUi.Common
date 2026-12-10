using System.Windows;

namespace WpfUi.Common.Gallery
{
    /// <summary>控件总览示例的入口：演示推荐的启动方式（跟随系统 + 启动即浅色）。</summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 系统切换深浅色时自动换肤；只想要固定主题就删掉这一行
            Theming.ApplicationThemeManager.ApplySystemTheme();
        }
    }
}
