using System;
using System.Windows;
using System.Windows.Markup;

namespace WpfUi.Common.Markup
{
    /// <summary>
    /// 在 App.xaml 里显式合并控件样式字典：
    /// <code>&lt;ui:ControlsDictionary /&gt;</code>。
    /// 通常不需要——样式已挂在 <c>Themes/Generic.xaml</c>，控件会自动取到默认样式；
    /// 这个类型用于需要手工控制合并顺序（例如与第三方资源字典共存）的场景。
    /// </summary>
    [Localizability(LocalizationCategory.Ignore)]
    [Ambient]
    [UsableDuringInitialization(true)]
    public sealed class ControlsDictionary : ResourceDictionary
    {
        private static readonly Uri ControlsUri =
            new Uri("pack://application:,,,/WpfUi.Common;component/Themes/Controls.xaml", UriKind.Absolute);

        public ControlsDictionary()
        {
            Source = ControlsUri;
        }
    }
}
