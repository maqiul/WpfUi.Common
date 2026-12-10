namespace WpfUi.Common.Theming
{
    public enum ApplicationTheme
    {
        Light,
        Dark,
        /// <summary>跟随 Windows 应用主题设置。</summary>
        System
    }

    public enum WindowBackdropType
    {
        /// <summary>纯色应用背景，不使用系统效果。</summary>
        None,
        /// <summary>Mica（Windows 11 22H2+）。</summary>
        Mica,
        /// <summary>Acrylic（Windows 11 22H2+）。</summary>
        Acrylic,
        /// <summary>Mica Alt / Tabbed（Windows 11 22H2+）。</summary>
        Tabbed
    }

    /// <summary>窗口圆角偏好，映射到 DWMWA_WINDOW_CORNER_PREFERENCE。</summary>
    public enum WindowCornerPreference
    {
        /// <summary>由系统决定（默认跟随全局设置）。</summary>
        Default,
        /// <summary>方角。</summary>
        DoNotRound,
        /// <summary>大圆角。</summary>
        Round,
        /// <summary>小圆角（Windows 11 22H2+ 标题栏样式）。</summary>
        RoundSmall
    }
}
