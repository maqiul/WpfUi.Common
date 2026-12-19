using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 加载遮罩：整块盖住宿主窗口，中间是进度环加一行说明文字。
    /// 对应 WinformUi 的 <c>FluentLoadingScreen</c>。
    /// </summary>
    [ToolboxItem(false)]
    public class FluentLoadingScreen : Control
    {
        /// <summary>进度环边长（WinformUi 同款 48）。</summary>
        public const double RingSize = 48;

        private WindowOverlayHost _host;
        private Window _owner;

        static FluentLoadingScreen()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentLoadingScreen), new FrameworkPropertyMetadata(typeof(FluentLoadingScreen)));
        }

        /// <summary>构造加载遮罩。</summary>
        public FluentLoadingScreen()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;
        }

        /// <summary>
        /// 提示文字。默认随宿主 UI 文化取词：中文 <c>加载中...</c>、其余 <c>Loading...</c>
        /// （蓝本固定写 <c>Loading...</c>），取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("提示文字，默认随宿主 UI 文化取词（中文「加载中...」/其余「Loading...」）。")]
        public static readonly DependencyProperty LoadingTextProperty = DependencyProperty.Register(
            "LoadingText",
            typeof(string),
            typeof(FluentLoadingScreen),
            new PropertyMetadata(UiText.Get("Loading")));

        public string LoadingText
        {
            get { return (string)GetValue(LoadingTextProperty); }
            set { SetValue(LoadingTextProperty, value); }
        }

        /// <summary>是否已贴在宿主窗口上。</summary>
        [Browsable(false)]
        public bool IsShowing
        {
            get { return _host != null; }
        }

        /// <summary>盖到指定窗口上。</summary>
        public FluentLoadingScreen ShowOn(Window owner)
        {
            if (owner == null || _host != null)
            {
                return this;
            }

            _host = new WindowOverlayHost(owner);
            _host.Attach(this);
            _owner = owner;
            return this;
        }

        /// <summary>移除遮罩并还原窗口内容。</summary>
        public void HideScreen()
        {
            if (_host == null)
            {
                return;
            }

            _host.Detach();
            _host = null;
            _owner = null;
        }

        /// <summary>
        /// 在窗口上盖一层加载遮罩，用法与 WinformUi 的静态 Show 一致。
        /// 同一窗口的第二次请求算作同一次等待：只改文字并提到最前，不再叠第二层——
        /// 遮罩是把窗口原内容包一层 Grid 再叠上去的，叠两层后调用方只拿得到最外那层，
        /// 收起它里面那层仍整窗盖死、谁也没法揭（蓝本 <c>FluentLoadingScreen.Show</c> 同款判定）。
        /// </summary>
        public static FluentLoadingScreen Show(Window owner, string text)
        {
            if (owner == null)
            {
                return new FluentLoadingScreen { LoadingText = text ?? string.Empty };
            }

            FluentLoadingScreen shown = FindShowing(owner);
            if (shown != null)
            {
                shown.SetCurrentValue(LoadingTextProperty, text ?? string.Empty);
                return shown;
            }

            var screen = new FluentLoadingScreen { LoadingText = text ?? string.Empty };
            return screen.ShowOn(owner);
        }

        /// <summary>取该窗口上已生效的遮罩：挂载后窗口内容是我们的包装 Grid，遮罩就排在它的子元素里。</summary>
        private static FluentLoadingScreen FindShowing(Window owner)
        {
            Panel root = owner.Content as Panel;
            if (root == null)
            {
                return owner.Content as FluentLoadingScreen;
            }

            foreach (UIElement child in root.Children)
            {
                FluentLoadingScreen screen = child as FluentLoadingScreen;
                if (screen != null && screen.IsShowing && ReferenceEquals(screen._owner, owner))
                {
                    return screen;
                }
            }

            return null;
        }
    }
}
