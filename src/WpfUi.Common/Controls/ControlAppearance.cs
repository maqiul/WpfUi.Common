namespace WpfUi.Common.Controls
{
    /// <summary>按钮等控件的外观语义，取值与 WinformUi 完全一致。</summary>
    public enum ControlAppearance
    {
        /// <summary>次要按钮：默认外观，跟随主题的中性填充。</summary>
        Secondary,
        /// <summary>主要按钮：强调色填充。</summary>
        Primary,
        /// <summary>信息：蓝色系。</summary>
        Info,
        /// <summary>成功：绿色系。</summary>
        Success,
        /// <summary>注意：黄色系。</summary>
        Caution,
        /// <summary>危险 / 删除：红色系。</summary>
        Danger,
        /// <summary>透明背景，仅内容可见。</summary>
        Transparent,
        /// <summary>固定深色填充（不随主题变化）。</summary>
        Dark,
        /// <summary>固定浅色填充（不随主题变化）。</summary>
        Light
    }
}
