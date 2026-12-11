using System;
using System.Windows.Media;

namespace WpfUi.Common.Theming
{
    /// <summary>
    /// Fluent 字体排印标尺（尺寸为 DIP，可直接用作 WPF 的 <c>FontSize</c>），
    /// 以及内嵌 / 系统图标字体的族名与 pack Uri。字号与 WinformUi 的
    /// <c>FluentTypography</c> 同源（那边换算成磅，这里保留 DIP 原值）。
    /// </summary>
    public static class FluentTypography
    {
        /// <summary>正文字体。WPF 原生支持逗号分隔的字体回退链，无需运行时探测。</summary>
        public const string TextFamily = "Segoe UI Variable Text, Segoe UI";

        /// <summary>标题字体。</summary>
        public const string DisplayFamily = "Segoe UI Variable Display, Segoe UI";

        /// <summary>系统图标字体（Windows 11 起自带，Win10 回退到 MDL2）。</summary>
        public const string SystemIconFamily = "Segoe Fluent Icons, Segoe MDL2 Assets";

        /// <summary>
        /// 内嵌字体所在目录的组件资源基址。
        /// <para>
        /// WPF 解析组件字体只认 <c>new FontFamily(baseUri, 相对名)</c> 的两段式写法：
        /// 把整条 <c>pack://…ttf#族名</c> 字符串交给单参构造函数不会报错，而是静默回退到默认字体，
        /// 于是所有符号图标变成方框（XAML 里声明同一条 Uri 反而是对的，因为标记转换器走了两段式）。
        /// </para>
        /// <para>
        /// 基址按首次取用时再构造，不放在静态初始值里：<c>pack</c> 协议在 .NET Framework 上要等 WPF
        /// 初始化才注册，而静态初始值带 <c>beforefieldinit</c> 语义可能提前执行，会抛
        /// <c>UriFormatException：指定的端口无效</c>。取用点都在控件渲染期，那时协议必然已注册。
        /// </para>
        /// </summary>
        private static Uri _componentFontBase;

        private static Uri ComponentFontBase
        {
            get { return _componentFontBase ?? (_componentFontBase = new Uri("pack://application:,,,/WpfUi.Common;component/", UriKind.Absolute)); }
        }

        /// <summary>内嵌 Fluent System Icons 常规字重相对基址的字体名（含文件名与族名）。</summary>
        public const string EmbeddedRegularIconFont = "Resources/Fonts/FluentSystemIcons-Regular.ttf#FluentSystemIcons-Regular";

        /// <summary>内嵌 Fluent System Icons 填充字重相对基址的字体名。</summary>
        public const string EmbeddedFilledIconFont = "Resources/Fonts/FluentSystemIcons-Filled.ttf#FluentSystemIcons-Filled";

        /// <summary>内嵌常规字体的完整 pack Uri，供 XAML 或文档引用。</summary>
        public static string EmbeddedRegularIconUri => ComponentFontBase + EmbeddedRegularIconFont;

        /// <summary>内嵌填充字体的完整 pack Uri，供 XAML 或文档引用。</summary>
        public static string EmbeddedFilledIconUri => ComponentFontBase + EmbeddedFilledIconFont;

        public const double CaptionSize = 12;
        public const double BodySize = 14;
        public const double BodyLargeSize = 18;
        public const double SubtitleSize = 20;
        public const double TitleSize = 28;
        public const double TitleLargeSize = 40;
        public const double DisplaySize = 68;

        /// <summary>图标默认字号（DIP），与控件内图标尺寸约定一致。</summary>
        public const double DefaultIconFontSize = 16;

        private static FontFamily _text;
        private static FontFamily _display;
        private static FontFamily _systemIcon;
        private static FontFamily _regularIcon;
        private static FontFamily _filledIcon;

        public static FontFamily Text => _text ?? (_text = new FontFamily(TextFamily));

        public static FontFamily Display => _display ?? (_display = new FontFamily(DisplayFamily));

        /// <summary>系统 Segoe Fluent / MDL2 图标字体。</summary>
        public static FontFamily SystemIcon => _systemIcon ?? (_systemIcon = new FontFamily(SystemIconFamily));

        /// <summary>内嵌的 Fluent System Icons 常规字重（<c>SymbolRegular</c> 码位）。</summary>
        public static FontFamily RegularIcon => _regularIcon ?? (_regularIcon = CreateEmbedded(EmbeddedRegularIconFont));

        /// <summary>内嵌的 Fluent System Icons 填充字重（<c>SymbolFilled</c> 码位）。</summary>
        public static FontFamily FilledIcon => _filledIcon ?? (_filledIcon = CreateEmbedded(EmbeddedFilledIconFont));

        private static FontFamily CreateEmbedded(string fontNameRelativeToBase)
        {
            return new FontFamily(ComponentFontBase, fontNameRelativeToBase);
        }

        /// <summary>把码位转换为可绘制的字形字符串（代理项安全，图标均在 BMP 内）。</summary>
        public static string Glyph(int codepoint)
        {
            return codepoint <= 0 ? string.Empty : char.ConvertFromUtf32(codepoint);
        }
    }
}
