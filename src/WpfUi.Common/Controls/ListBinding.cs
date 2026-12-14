using System;
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 蓝本 <c>ListBinding</c> 在 WPF 侧的替身：把 <c>DataSource</c>（普通集合 / <see cref="IListSource"/> /
    /// DataTable / DataSet 配合 <c>DataMember</c>）展平成能直接喂给 <see cref="System.Windows.Controls.ItemsControl.ItemsSource"/> 的
    /// <see cref="System.Collections.IEnumerable"/>。
    /// <para>
    /// 本库不引 System.Data 程序集，所以 DataTable / DataSet 走反射取 <c>Tables[name].DefaultView</c>；
    /// 取不到就退回普通枚举与 <see cref="IListSource"/> 两条路，都失败则给 null（等同没有数据源）。
    /// </para>
    /// </summary>
    internal static class FluentListBinding
    {
        /// <summary>按蓝本语义解析数据源；<paramref name="dataSource"/> 为 null 时返回 null。</summary>
        internal static IEnumerable Resolve(object dataSource, string dataMember)
        {
            if (dataSource == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(dataMember))
            {
                object view = ReadDefaultView(dataSource, dataMember);
                IEnumerable named = view as IEnumerable;
                if (named != null)
                {
                    return named;
                }
            }

            IEnumerable enumerable = dataSource as IEnumerable;
            if (enumerable != null)
            {
                return enumerable;
            }

            IListSource listSource = dataSource as IListSource;
            if (listSource != null)
            {
                IList inner = listSource.GetList();
                if (inner != null)
                {
                    return inner;
                }
            }

            return null;
        }

        /// <summary>
        /// 按属性路径取显示 / 取值文字：先按反射找 CLR 属性，找不到再走 <see cref="TypeDescriptor"/>，
        /// 这样 <c>DataRowView</c>（WinForms 里 DataSource 绑 DataTable 的常态）这种动态列也能取到值。
        /// </summary>
        internal static object ReadValue(object item, string path)
        {
            object current = item;
            string[] segments = (path ?? string.Empty).Split('.');
            for (int i = 0; i < segments.Length && current != null; i++)
            {
                PropertyInfo property = current.GetType().GetProperty(segments[i], BindingFlags.Instance | BindingFlags.Public);
                if (property != null && property.CanRead && property.GetIndexParameters().Length == 0)
                {
                    try
                    {
                        current = property.GetValue(current, null);
                    }
                    catch (TargetInvocationException)
                    {
                        return null;
                    }

                    continue;
                }

                PropertyDescriptor descriptor = TypeDescriptor.GetProperties(current).Find(segments[i], false);
                if (descriptor == null)
                {
                    return null;
                }

                try
                {
                    current = descriptor.GetValue(current);
                }
                catch (TargetInvocationException)
                {
                    return null;
                }
            }

            return current;
        }

        /// <summary>
        /// 摘掉容器上 WPF 为 <c>DisplayMemberPath</c> 自动挂的内部模板选择器（<c>DisplayMemberTemplateSelector</c>）。
        /// <para>
        /// <c>TextSelector</c> 一生效，容器内容就从数据对象换成了委托给的字符串，而那个选择器仍会按路径去绑这个
        /// 字符串（绑不到任何成员），结果是「内容明明有字、界面上一行空白」。所以委托接管取字时必须摘掉它；
        /// 撤掉委托后由 <c>PrepareContainerForItemOverride</c> 重新挂回，路径口径照常生效。
        /// 宿主自己设的 <see cref="ItemsControl.ItemTemplateSelector"/> 原样保留，不参与这条优先级。
        /// </para>
        /// </summary>
        internal static void ClearDisplayMemberTemplate(DependencyObject container)
        {
            if (container == null)
            {
                return;
            }

            // 只摘框架为 DisplayMemberPath 自动挂的那个内部选择器。用户自己的选择器（含 ItemTemplateSelector
            // 被 WPF 原样下发到容器的情况）留在原位，摘它等于替宿主改了模板口径。
            if (IsFrameworkPathSelector(container.ReadLocalValue(ContentPresenter.ContentTemplateSelectorProperty)))
            {
                container.ClearValue(ContentPresenter.ContentTemplateSelectorProperty);
            }

            if (IsFrameworkPathSelector(container.ReadLocalValue(ContentControl.ContentTemplateSelectorProperty)))
            {
                container.ClearValue(ContentControl.ContentTemplateSelectorProperty);
            }
        }

        /// <summary>是否为 WPF 框架内部的 DisplayMemberPath 模板选择器（<c>DisplayMemberTemplateSelector</c>）。</summary>
        private static bool IsFrameworkPathSelector(object local)
        {
            DataTemplateSelector selector = local as DataTemplateSelector;
            if (selector == null)
            {
                return false;
            }

            Type type = selector.GetType();
            return type.Assembly == typeof(ItemsControl).Assembly
                && type.Name.IndexOf("DisplayMember", StringComparison.Ordinal) >= 0;
        }

        /// <summary>DataSet.Tables[member].DefaultView 的反射读法；表名不存在时与蓝本一样当作没命中。</summary>
        private static object ReadDefaultView(object source, string dataMember)
        {
            PropertyInfo tables = source.GetType().GetProperty("Tables");
            if (tables == null)
            {
                return null;
            }

            object collection = tables.GetValue(source, null);
            if (collection == null)
            {
                return null;
            }

            PropertyInfo indexer = collection.GetType().GetProperty("Item", new Type[] { typeof(string) });
            if (indexer == null)
            {
                return null;
            }

            object table;
            try
            {
                table = indexer.GetValue(collection, new object[] { dataMember });
            }
            catch (TargetInvocationException)
            {
                // DataTableCollection 按名找不到表时抛异常，与蓝本一致地退回其它解析路径
                return null;
            }

            if (table == null)
            {
                return null;
            }

            PropertyInfo view = table.GetType().GetProperty("DefaultView");
            return view == null ? null : view.GetValue(table, null);
        }
    }
}
