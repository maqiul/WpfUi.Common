using System;
using System.Collections;
using System.ComponentModel;
using System.Reflection;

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
