using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 下拉按钮：整枚按钮都是热区，点击后展开浮层，对应 WinformUi 的 <c>FluentDropDownButton</c>。
    /// <para>
    /// 与 <see cref="FluentSplitButton"/> 的差别只在语义：蓝本这里是 <c>OnClick</c> 先走基类（照常触发
    /// <c>Click</c> / <c>Command</c>）再 <c>flyout.Show()</c>，不存在「吞掉主命令」的箭头区。
    /// 实现上沿用 <see cref="FluentFlyoutButton"/> 的浮层部件，仅改写按下语义。
    /// </para>
    /// <para>蓝本构造里的 <c>Padding = 12,6,36,6</c> 与箭头位置（<c>Width-26</c>）改由主题样式给出
    /// （<c>11,5,36,6</c> + 右对齐的 <c>&amp;#xE70D;</c> 字形），没有竖分割线。</para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 下拉按钮：点击整枚按钮展开浮层。")]
    public class FluentDropDownButton : FluentFlyoutButton
    {
        static FluentDropDownButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentDropDownButton), new FrameworkPropertyMetadata(typeof(FluentDropDownButton)));
        }

        /// <summary>创建下拉按钮。</summary>
        public FluentDropDownButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>整枚按钮都是热区，按下即展开（蓝本是在 Click 里展开，这里提前到按下以贴合原生按钮手感）。</summary>
        protected override bool OpensOnMouseDown(Point position)
        {
            return true;
        }

        /// <summary>主命令照常执行，随后保证浮层处于展开状态（键盘 Enter / Space 走这条路径）。</summary>
        protected override void OnClick()
        {
            base.OnClick();
            OpenFlyout();
        }
    }
}
