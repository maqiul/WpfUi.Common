namespace WpfUi.Common.Controls
{
    /// <summary>支持 <see cref="ControlAppearance"/> 九种外观的控件。</summary>
    public interface IAppearanceControl
    {
        ControlAppearance Appearance { get; set; }
    }

    /// <summary>宿主一个 Fluent 图标的控件。</summary>
    public interface IIconControl
    {
        IconElement Icon { get; set; }
    }

    /// <summary>可选中、且选中后按强调色呈现的外观控件。</summary>
    public interface ICheckableAppearanceControl : IAppearanceControl
    {
        bool? IsChecked { get; }
    }
}
