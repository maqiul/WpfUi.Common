using System.Windows;
using System.Windows.Markup;

// WPF 控件库的标准主题约定：控件样式集中在 SourceAssembly 的 Themes/Generic.xaml，
// 无 per-theme 外部资源字典（主题色由 ApplicationThemeManager 在运行时投影为资源）。
[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]

// XAML 命名空间：xmlns:ui="http://schemas.wpfui-common/2026/xaml"
[assembly: XmlnsDefinition("http://schemas.wpfui-common/2026/xaml", "WpfUi.Common.Controls")]
[assembly: XmlnsDefinition("http://schemas.wpfui-common/2026/xaml", "WpfUi.Common.Theming")]
[assembly: XmlnsDefinition("http://schemas.wpfui-common/2026/xaml", "WpfUi.Common.Markup")]
[assembly: XmlnsDefinition("http://schemas.wpfui-common/2026/xaml", "WpfUi.Common.Converters")]
[assembly: XmlnsPrefix("http://schemas.wpfui-common/2026/xaml", "ui")]
