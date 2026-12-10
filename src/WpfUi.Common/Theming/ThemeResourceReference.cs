using System.Windows;

namespace WpfUi.Common.Theming
{
    /// <summary>
    /// 动态资源引用的归属判定工具。
    /// <para>
    /// WPF 的 <c>DependencyObject.GetResourceReference</c> 不是公开 API，<c>SetResourceReference</c>
    /// 之后 <c>ReadLocalValue</c> 返回的是内部的资源引用表达式而非 <see cref="DependencyProperty.UnsetValue"/>，
    /// 因此只能按类型名识别，借此区分「主题接管的颜色」与「用户显式赋的颜色」。
    /// </para>
    /// </summary>
    internal static class ThemeResourceReference
    {
        /// <summary>本地值是否由 <c>SetResourceReference</c> 产生。</summary>
        internal static bool IsResourceReference(object local)
        {
            return local != null && local.GetType().Name == "ResourceReferenceExpression";
        }

        /// <summary>
        /// 接管该属性：已经是资源引用（或从未赋值）时写入新的引用，
        /// 用户显式赋过实值则原样保留并返回 <c>false</c>。
        /// </summary>
        internal static bool TryApply(FrameworkElement element, DependencyProperty property, string resourceKey)
        {
            object local = element.ReadLocalValue(property);
            if (local != DependencyProperty.UnsetValue && !IsResourceReference(local))
            {
                return false;
            }

            element.SetResourceReference(property, resourceKey);
            return true;
        }
    }
}
