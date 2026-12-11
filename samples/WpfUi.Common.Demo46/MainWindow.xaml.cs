using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WpfUi.Common.Controls;
using WpfUi.Common.Demo46.Pages;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo46
{
    /// <summary>
    /// 主窗口：FluentWindow + 标题栏 + 菜单 + 工具栏 + FluentNavigationView 分页 + 状态栏，
    /// 外加托盘图标。对应蓝本 WinformUi.Demo 的 MainForm，按 WPF 惯用法（XAML 为主）复刻。
    /// </summary>
    public partial class MainWindow : FluentWindow
    {
        /// <summary>托盘图标是否已成功注册（Register 内部失败时保持 false）。</summary>
        private bool _trayRegistered;

        /// <summary>「工具 · 加载遮罩」当前挂着的遮罩，非空表示遮罩显示中。</summary>
        private FluentLoadingScreen _loadingScreen;

        /// <summary>托盘图标组件：声明在 Window.Resources 里（资源区不生成 x:Name 字段，走 Resources 按键查找）。</summary>
        private FluentNotifyIcon TrayIcon
        {
            get { return (FluentNotifyIcon)Resources["TrayIcon"]; }
        }

        public MainWindow()
        {
            InitializeComponent();

            Loaded += new RoutedEventHandler(OnWindowLoaded);
            Closed += new EventHandler(OnWindowClosed);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            // 打开时先落到第一个分页
            NavView.Navigate(typeof(BasicPage), null);
            RegisterTray();
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            TrayIcon.Unregister();
            _trayRegistered = false;
        }

        // ------------------------------------------------------------ 托盘

        /// <summary>注册托盘图标（主题页与托盘菜单共用），对应蓝本的 RegisterTray。</summary>
        public void RegisterTray()
        {
            if (!_trayRegistered)
            {
                // 演示 SetIcon 收 BitmapSource：现场画一枚 32x32 的圆形位图，不依赖外部文件
                TrayIcon.SetIcon(CreateTrayBitmap());
                TrayIcon.Register();
                _trayRegistered = TrayIcon.IsRegistered;
            }

            if (_trayRegistered)
            {
                TrayIcon.ShowBalloonTip(TimeSpan.FromSeconds(3), "WpfUi.Common", "托盘图标已注册，试试右键点它。");
            }
        }

        /// <summary>注销托盘图标。</summary>
        public void UnregisterTray()
        {
            TrayIcon.Unregister();
            _trayRegistered = false;
        }

        /// <summary>弹一枚气球提示，图标走 FluentToolTipIcon.Warning。</summary>
        public void ShowTrayBalloon()
        {
            TrayIcon.ShowBalloonTip(TimeSpan.FromSeconds(3), "气球提示", "这条提示来自 FluentNotifyIcon。", FluentToolTipIcon.Warning);
        }

        /// <summary>用 DrawingVisual 画托盘位图并转成 BitmapSource。</summary>
        private static BitmapSource CreateTrayBitmap()
        {
            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                context.DrawEllipse(new SolidColorBrush(Color.FromRgb(0, 102, 180)), null, new Point(16, 16), 14, 14);
                context.DrawEllipse(new SolidColorBrush(Colors.White), null, new Point(16, 16), 6, 6);
            }

            RenderTargetBitmap bitmap = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        private void OnTrayLeftClick(object sender, EventArgs e)
        {
            FluentToast.Show("托盘", "收到左键单击。", InfoBarSeverity.Informational);
        }

        private void OnTrayShowWindow(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Show();
            Activate();
        }

        private void OnTrayBalloonClick(object sender, RoutedEventArgs e)
        {
            ShowTrayBalloon();
        }

        private void OnTrayExitClick(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // ------------------------------------------------------------ 标题栏 / 菜单

        private void OnTitleBarHelp(object sender, EventArgs e)
        {
            FluentMessageBox.Show(this,
                "顶部标题栏的问号按钮触发 HelpButtonClick 事件。",
                "标题栏帮助",
                FluentMessageBoxButtons.OK,
                FluentMessageBoxIcon.Information);
        }

        private void OnMenuChrome(object sender, RoutedEventArgs e)
        {
            ChromeDemoWindow window = new ChromeDemoWindow();
            window.Owner = this;
            window.Show();
        }

        private void OnMenuTray(object sender, RoutedEventArgs e)
        {
            RegisterTray();
        }

        /// <summary>「工具 · 加载遮罩」：盖两层遮罩 2 秒后自动收起，与蓝本菜单项一致。</summary>
        private void OnMenuLoading(object sender, RoutedEventArgs e)
        {
            if (_loadingScreen != null)
            {
                return;
            }

            _loadingScreen = FluentLoadingScreen.Show(this, "正在加载，请稍候…");

            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(2);
            timer.Tick += new EventHandler(OnLoadingTick);
            timer.Start();
        }

        /// <summary>计时到点收起遮罩。</summary>
        private void OnLoadingTick(object sender, EventArgs e)
        {
            DispatcherTimer timer = sender as DispatcherTimer;
            if (timer != null)
            {
                timer.Stop();
            }

            if (_loadingScreen != null)
            {
                _loadingScreen.HideScreen();
                _loadingScreen = null;
            }
        }

        /// <summary>「视图」菜单按 Tag 里携带的页面类型导航，与左侧导航栏保持同步。</summary>
        private void OnMenuGotoPage(object sender, RoutedEventArgs e)
        {
            MenuItem item = sender as MenuItem;
            if (item == null)
            {
                return;
            }

            Type pageType = item.Tag as Type;
            if (pageType != null)
            {
                NavView.Navigate(pageType, null);
            }
        }

        private void OnMenuDarkChecked(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
        }

        private void OnMenuDarkUnchecked(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Light);
        }

        private void OnMenuAbout(object sender, RoutedEventArgs e)
        {
            FluentMessageBox.Show(this,
                "WpfUi.Common 1.0.2\r\n.NET Framework 4.6 WPF Fluent Design 控件库演示（NuGet 包引用验证工程）。\r\n左侧导航按控件种类分页，工具栏变窄时条目自动折进溢出菜单。",
                "关于 WpfUi.Common",
                FluentMessageBoxButtons.OK,
                FluentMessageBoxIcon.Information);
        }

        /// <summary>主题页切换深浅色后回来同步菜单勾选态。</summary>
        public void SyncDarkMenuCheck()
        {
            MenuDark.IsChecked = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
        }

        /// <summary>供页面请求跳转到指定导航页。</summary>
        public void GotoPage(Type pageType)
        {
            NavView.Navigate(pageType, null);
        }

        // ------------------------------------------------------------ 工具栏 / 状态栏

        /// <summary>工具条条目点击统一走 ItemClick 路由事件，OriginalSource 即被点的条目。</summary>
        private void OnToolItemClick(object sender, RoutedEventArgs e)
        {
            ContentControl entry = e.OriginalSource as ContentControl;
            if (entry == null)
            {
                return;
            }

            StatusToolItem.Content = "工具栏:" + Convert.ToString(entry.Content);
        }

        private void OnNavSelectionChanged(object sender, EventArgs e)
        {
            NavigationViewItem item = NavView.SelectedItem;
            if (item != null)
            {
                StatusPageItem.Content = Convert.ToString(item.Content);
            }
        }

        private void OnStatusBarItemClick(object sender, RoutedEventArgs e)
        {
            FluentStatusStripItem item = e.OriginalSource as FluentStatusStripItem;
            if (item == StatusToolItem)
            {
                FluentToast.Show("状态栏", "点击了状态栏条目:" + Convert.ToString(item.Content), InfoBarSeverity.Success);
            }
        }
    }
}
