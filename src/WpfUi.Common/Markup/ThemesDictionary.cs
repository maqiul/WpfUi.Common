using System;
using System.Windows;
using System.Windows.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Markup
{
    /// <summary>
    /// 在 App.xaml 里声明式加载主题令牌：
    /// <code>&lt;ui:ThemesDictionary Theme="Dark" /&gt;</code>。
    /// 等价于在启动时调用 <see cref="ApplicationThemeManager.Apply(ApplicationTheme)"/>，
    /// 二者可任选其一（也可都不用，只要调用过 Apply 即可）。
    /// </summary>
    [Localizability(LocalizationCategory.Ignore)]
    [Ambient]
    [UsableDuringInitialization(true)]
    public sealed class ThemesDictionary : ResourceDictionary, IThemeResourceCarrier
    {
        public ThemesDictionary()
            : this(ApplicationTheme.Light)
        {
        }

        public ThemesDictionary(ApplicationTheme theme)
        {
            Theme = theme;
        }

        /// <summary>要加载的主题。System 会解析为当前系统主题。</summary>
        public ApplicationTheme Theme { get; set; }

        internal void Load(ApplicationTheme theme)
        {
            Theme = theme;
            ApplicationThemeManager.ApplyFromCarrier(this, theme);
        }
    }
}
