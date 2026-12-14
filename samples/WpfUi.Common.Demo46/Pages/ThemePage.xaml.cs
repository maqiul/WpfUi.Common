using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Controls;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 设置页（对应蓝本 SettingsPage）：外观深浅色开关与主窗口「深色模式」菜单双向同步、
    /// 系统入口（托盘注册 / 标题栏演示窗）、关于信息；
    /// 库内特有的三态主题切换、强调色说明、FluentWindow 窗口效果与界面文案取词排在蓝本区块之后。
    /// </summary>
    public partial class ThemePage : FluentPage
    {
        /// <summary>深浅色同步中的标记：程序化改开关或菜单时置位，防止两侧处理器互相回环。</summary>
        private bool _syncingDark;

        /// <summary>构造函数：初始化回显并把开关对齐到当前生效主题。</summary>
        public ThemePage()
        {
            InitializeComponent();

            // 页面被导航缓存后每次装载都对齐一次菜单侧的深浅色状态（Loaded 在构造函数里挂，避免 XAML 解析期事件）
            Loaded += new RoutedEventHandler(OnPageLoaded);

            SyncToggleFromTheme();
            UpdateThemeEcho();
            UpdateAccentEcho();
            UpdateCultureEcho();
        }

        // ------------------------------------------------------------ 一、外观

        /// <summary>页面装载完成：菜单侧可能已经改过主题，这里把开关拉齐。</summary>
        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            SyncToggleFromTheme();
            UpdateThemeEcho();
        }

        /// <summary>开关勾选：把深浅色交给主窗口菜单项处理（蓝本的 owner.SetDark 等价物）。</summary>
        private void OnDarkChecked(object sender, RoutedEventArgs e)
        {
            ApplyDark(true);
        }

        /// <summary>开关取消：同上，取浅色。</summary>
        private void OnDarkUnchecked(object sender, RoutedEventArgs e)
        {
            ApplyDark(false);
        }

        /// <summary>
        /// 把开关状态写回主窗口的「深色模式」菜单项：MenuItem.IsChecked 赋同值不会触发事件，
        /// 加上显式的差异判断，被同步一侧的处理器天然拿到「状态已一致就什么都不做」的语义。
        /// </summary>
        private void ApplyDark(bool dark)
        {
            if (DarkToggle == null || _syncingDark)
            {
                return;
            }

            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host == null)
            {
                ApplicationThemeManager.Apply(dark ? ApplicationTheme.Dark : ApplicationTheme.Light);
            }
            else if (host.MenuDark.IsChecked != dark)
            {
                host.MenuDark.IsChecked = dark;
            }

            UpdateThemeEcho();
        }

        /// <summary>按当前生效主题刷新开关（同步期间不回写菜单，避免回环）。</summary>
        private void SyncToggleFromTheme()
        {
            if (DarkToggle == null)
            {
                return;
            }

            _syncingDark = true;
            DarkToggle.IsChecked = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
            _syncingDark = false;
        }

        // ------------------------------------------------------------ 二、系统入口

        /// <summary>注册托盘图标（主窗口的 RegisterTray 已改为公开，供各页调用）。</summary>
        private void OnTrayRegister(object sender, RoutedEventArgs e)
        {
            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host == null || TrayEchoLabel == null)
            {
                return;
            }

            host.RegisterTray();
            TrayEchoLabel.Text = "托盘:已注册，右键可见菜单";
        }

        /// <summary>注销托盘图标。</summary>
        private void OnTrayUnregister(object sender, RoutedEventArgs e)
        {
            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host == null || TrayEchoLabel == null)
            {
                return;
            }

            host.UnregisterTray();
            TrayEchoLabel.Text = "托盘:已注销";
        }

        /// <summary>弹一条气球提示。</summary>
        private void OnTrayBalloon(object sender, RoutedEventArgs e)
        {
            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host == null || TrayEchoLabel == null)
            {
                return;
            }

            host.ShowTrayBalloon();
            TrayEchoLabel.Text = "托盘:气球提示已发出";
        }

        /// <summary>打开标题栏演示窗（非模态，挂在主窗之下）。</summary>
        private void OnOpenChrome(object sender, RoutedEventArgs e)
        {
            ChromeDemoWindow window = new ChromeDemoWindow();
            window.Owner = Window.GetWindow(this);
            window.Show();
        }

        // ------------------------------------------------------------ 库内特有：三态主题与强调色

        /// <summary>切浅色主题。</summary>
        private void OnThemeLight(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Light);
            AfterThemeChanged();
        }

        /// <summary>切深色主题。</summary>
        private void OnThemeDark(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
            AfterThemeChanged();
        }

        /// <summary>跟随系统深浅设置。</summary>
        private void OnThemeSystem(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.ApplySystemTheme();
            AfterThemeChanged();
        }

        /// <summary>主题切换后的统一回显与主窗口菜单、本页开关同步。</summary>
        private void AfterThemeChanged()
        {
            UpdateThemeEcho();
            UpdateAccentEcho();

            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host != null)
            {
                host.SyncDarkMenuCheck();
            }

            SyncToggleFromTheme();
        }

        /// <summary>回显当前生效主题。</summary>
        private void UpdateThemeEcho()
        {
            if (ThemeEchoLabel == null)
            {
                return;
            }

            ThemeEchoLabel.Text = "当前:" + ApplicationThemeManager.EffectiveTheme + "（意图 " + ApplicationThemeManager.CurrentTheme + "）";
        }

        /// <summary>回显当前强调色。</summary>
        private void UpdateAccentEcho()
        {
            if (AccentEchoLabel == null)
            {
                return;
            }

            Color color = ApplicationThemeManager.AccentColor;
            AccentEchoLabel.Text = "当前强调色:#"
                + ((int)color.R).ToString("X2", CultureInfo.InvariantCulture)
                + ((int)color.G).ToString("X2", CultureInfo.InvariantCulture)
                + ((int)color.B).ToString("X2", CultureInfo.InvariantCulture);
        }

        /// <summary>跳转日期时间页体验 ColorPicker 取色。</summary>
        private void OnGotoDateTime(object sender, RoutedEventArgs e)
        {
            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host != null)
            {
                host.GotoPage(typeof(DateTimePage));
            }
        }

        // ------------------------------------------------------------ 库内特有：界面文案取词

        /// <summary>把线程 UI 文化切到简体中文并刷新回显。</summary>
        private void OnCultureChinese(object sender, RoutedEventArgs e)
        {
            ApplyUiCulture("zh-CN");
        }

        /// <summary>把线程 UI 文化切到英文并刷新回显。</summary>
        private void OnCultureEnglish(object sender, RoutedEventArgs e)
        {
            ApplyUiCulture("en-US");
        }

        /// <summary>
        /// 改线程的 UI 文化：取词表下一次取词就走新语言。已经定词的依赖属性默认值与库模板文案不受影响，
        /// 这正是「运行期换语言要由宿主改写属性或重建控件」那条口径的来处，所以本演示不承诺界面全自动跟随。
        /// </summary>
        private void ApplyUiCulture(string name)
        {
            Thread.CurrentThread.CurrentUICulture = new CultureInfo(name);
            UpdateCultureEcho();
        }

        /// <summary>宿主侧的运行期换语言：把取词结果直接写进属性，绕开「默认值在类型初始化定词」的限制。</summary>
        private void OnApplyUiText(object sender, RoutedEventArgs e)
        {
            if (CultureCalendar == null)
            {
                return;
            }

            CultureCalendar.ConfirmText = UiText.Confirm;
            CultureCalendar.CancelText = UiText.Cancel;
            CultureToggle.OnContent = UiText.Get("On");
            CultureToggle.OffContent = UiText.Get("Off");
            CultureSearch.PlaceholderText = UiText.Get("Search");
            CultureDatePicker.PlaceholderText = UiText.Get("PickDate");
            UpdateCultureEcho();
        }

        /// <summary>
        /// 不传标题调 <c>AddTab</c>：兜底名现场取词（见 <c>UiText.TabFallback</c>），
        /// 因此切完文化再点，新页签标题立刻是另一种语言。
        /// </summary>
        private void OnAddCultureTab(object sender, RoutedEventArgs e)
        {
            if (CultureTabView == null)
            {
                return;
            }

            FluentTabViewItem added = CultureTabView.AddTab();
            if (added != null)
            {
                added.Content = new FluentLabel
                {
                    Text = "标题来自 UiText.TabFallback：「" + added.Title + "」",
                    UseSecondaryColor = true,
                    Margin = new Thickness(12)
                };
            }

            UpdateCultureEcho();
        }

        /// <summary>回显当前 UI 文化与几处取词入口的实时结果。</summary>
        private void UpdateCultureEcho()
        {
            if (CultureEchoLabel == null)
            {
                return;
            }

            CultureEchoLabel.Text = "当前 UI 文化:" + CultureInfo.CurrentUICulture.Name
                + " ｜ UiText.Confirm=" + UiText.Confirm
                + " ｜ UiText.TabFallback(3)=" + UiText.TabFallback(3)
                + " ｜ UiText.Get(\"Close\")=" + UiText.Get("Close")
                + " ｜ UiText.Get(\"Search\")=" + UiText.Get("Search")
                + " ｜ UiText.Get(\"On\")=" + UiText.Get("On")
                + " ｜ UiText.Get(\"PickDate\")=" + UiText.Get("PickDate");
        }
    }
}
