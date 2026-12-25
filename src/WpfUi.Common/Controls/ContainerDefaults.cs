using System;
using System.Windows;
using System.Windows.Controls;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 纯容器 / 纯展示控件的焦点口径。
    /// </summary>
    internal static class FluentContainerDefaults
    {
        /// <summary>
        /// 按蓝本的 Panel / Label 语义关掉焦点参与：不可聚焦、也不进 Tab 序。
        /// WPF 里 <see cref="Control"/> 派生的默认值是 <c>Focusable=true</c> + <c>IsTabStop=true</c>
        /// 加框架自带的一圈虚线焦点框，照搬会让只作表面用的面板变成 Tab 停靠点、
        /// 被聚焦时套一圈描边（宿主看到的就是「面板被选中加了外边框」），只能自己重写模板绕开。
        /// 焦点框不用单独关：不可聚焦就永远拿不到键盘焦点，框架没有可挂焦点框的时机；
        /// 宿主若把 <c>Focusable</c> 设回 true，需要自己给 <c>FocusVisualStyle</c>。
        /// 走元数据而不是本地值，宿主显式赋值仍然覆盖得回来。
        /// </summary>
        /// <param name="type">要按容器语义处理的控件类型，一般在它的静态构造里传 <c>typeof(自己)</c>。</param>
        internal static void Apply(Type type)
        {
            UIElement.FocusableProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(false));
            Control.IsTabStopProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(false));
        }
    }
}
