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
        /// <summary>
        /// 组件资源的相对写法。<c>pack://application:,,,/</c> 这种绝对写法在 .NET Framework 上要求
        /// <c>pack</c> 协议已注册（由 WPF 的 <c>Application</c> 初始化触发），而本字段是静态初始值，
        /// 带 <c>beforefieldinit</c> 语义、可能被 CLR 提前到 <c>new Application()</c> 之前执行，
        /// 于是抛 <c>UriFormatException：指定的端口无效</c>（把 <c>application:,,,</c> 当成了主机+端口）。
        /// 相对写法不依赖协议注册，两种宿主（.NET Framework / .NET 6+）都能解析到同一份组件资源。
        /// </summary>
        private static readonly Uri ControlsUri =
            new Uri("/WpfUi.Common;component/Themes/Controls.xaml", UriKind.Relative);

        public ControlsDictionary()
        {
            Source = ControlsUri;
        }
    }
}
