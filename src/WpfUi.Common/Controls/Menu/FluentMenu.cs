using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 菜单栏：透明条 + 悬停时淡色圆角块。对应 WinformUi 的 <c>FluentMenuStrip</c>，
    /// 在 WPF 里就是原生 <see cref="Menu"/> 换上 Fluent 外观。
    /// 原生 <see cref="Menu"/> 也注册了同一套外观，两类只是样式键不同（派生类 BasedOn 原生样式）。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 菜单栏。")]
    public class FluentMenu : Menu
    {
        static FluentMenu()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentMenu), new FrameworkPropertyMetadata(typeof(FluentMenu)));
        }

        public FluentMenu()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }
    }

    /// <summary>
    /// 菜单项：按 <see cref="MenuItem.Role"/> 分别呈现菜单栏项与下拉项，
    /// 下拉项左侧图标位用于勾选标记，右侧依次是快捷键提示与子菜单箭头。
    /// 对应 WinformUi 的 <c>ToolStripMenuItem</c>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 菜单项。")]
    public class FluentMenuItem : MenuItem
    {
        /// <summary>下拉项的行高，与 WinformUi 的条目高度对齐。</summary>
        public const double ItemHeight = 32;

        /// <summary>勾选标记的字号。</summary>
        public const double CheckGlyphSize = 12;

        static FluentMenuItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentMenuItem), new FrameworkPropertyMetadata(typeof(FluentMenuItem)));
        }

        public FluentMenuItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            MenuSeparatorStyle.Apply(element);
        }
    }

    /// <summary>
    /// 右键菜单：亚克力浮层 + 1 DIP 描边 + 8 DIP 圆角。对应 WinformUi 的
    /// <c>FluentContextMenuStrip</c>，在 WPF 里就是原生 <see cref="ContextMenu"/> 换外观。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 右键菜单。")]
    public class FluentContextMenu : ContextMenu
    {
        static FluentContextMenu()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentContextMenu), new FrameworkPropertyMetadata(typeof(FluentContextMenu)));
        }

        public FluentContextMenu()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            MenuSeparatorStyle.Apply(element);
        }
    }

    /// <summary>
    /// 菜单浮层里的分隔线样式工具。浮层内容拿不到应用级隐式样式（原生与派生的
    /// Separator 都会落回主题外观），因此容器生成时显式套上 UiMenuSeparatorStyle。
    /// </summary>
    internal static class MenuSeparatorStyle
    {
        public static void Apply(DependencyObject element)
        {
            Separator separator = element as Separator;
            if (separator == null)
            {
                return;
            }

            object style = separator.TryFindResource("UiMenuSeparatorStyle");
            if (style == null)
            {
                style = Application.Current.Resources["UiMenuSeparatorStyle"];
            }

            if (style != null)
            {
                separator.Style = (Style)style;
            }
        }
    }
}
