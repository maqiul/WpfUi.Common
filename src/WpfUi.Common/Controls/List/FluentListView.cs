using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 列表视图。带 <see cref="GridView"/> 时按列呈现：表头 30 高、说明文字号、次级文字色，
    /// 列间与表头底部分隔线用 DividerStroke；不带 View 时退化成普通列表的行样式。
    /// 列定义沿用原生写法（<c>ListView.View</c> + <c>GridViewColumn</c>），因此数据绑定与虚拟化都是原生能力。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 列表视图；View 为 GridView 时显示表头与多列单元格。")]
    public class FluentListView : ListView
    {
        static FluentListView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentListView), new FrameworkPropertyMetadata(typeof(FluentListView)));

            CornerRadiusProperty = FluentListBox.CornerRadiusProperty.AddOwner(typeof(FluentListView));
            ItemHeightProperty = FluentListBox.ItemHeightProperty.AddOwner(typeof(FluentListView));
            ItemHeightProperty.OverrideMetadata(typeof(FluentListView), new FrameworkPropertyMetadata(32.0, OnItemHeightChanged));

            // 表头样式挂在 GridView 自己身上，View 换掉时要重新贴一次
            ViewProperty.OverrideMetadata(typeof(FluentListView), new FrameworkPropertyMetadata(null, OnViewChanged));
        }

        public FluentListView()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            _columns = new ColumnTitles(this);
        }

        public static readonly DependencyProperty CornerRadiusProperty;

        public static readonly DependencyProperty ItemHeightProperty;

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>单行条目的高度。</summary>
        [Category("Fluent UI")]
        [Description("单行条目的高度；挂上 GridView 后自动变 30。")]
        public double ItemHeight
        {
            get { return (double)GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
        }

        private readonly ColumnTitles _columns;
        private GridView _autoView;

        /// <summary>
        /// 蓝本口径的多列开关：置 <c>true</c> 且 <see cref="Columns"/> 里有标题时，自动往
        /// <see cref="System.Windows.Controls.ListView.View"/> 挂一个按标题生成的 <see cref="GridView"/>（表头 30 高、行 30 高，与蓝本 <c>DetailsView</c> 同尺寸）；
        /// 置 <c>false</c> 或标题清空则摘掉这个自动视图。单元格文字取自 <see cref="SubItemSelector"/>。
        /// <para>与原生写法的取舍：这条路是给蓝本代码平移用的便捷入口，只给标题、不给 <c>DisplayMemberBinding</c>。
        /// 要列宽、排序、模板列等真正的表格能力，仍直接设 <c>View = new GridView { Columns = { new GridViewColumn(...) } }</c>；
        /// 手工视图不会被本属性改写（只摘自己生成的那一个）。列宽按蓝本口径均分可视宽度，控件改变尺寸时重算。</para>
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("蓝本口径的多列开关；配合 Columns 与 SubItemSelector 使用。")]
        public static readonly DependencyProperty DetailsViewProperty = DependencyProperty.Register(
            "DetailsView",
            typeof(bool),
            typeof(FluentListView),
            new PropertyMetadata(false, delegate (DependencyObject d, DependencyPropertyChangedEventArgs e) { ((FluentListView)d).SyncAutoView(); }));

        public bool DetailsView
        {
            get { return (bool)GetValue(DetailsViewProperty); }
            set { SetValue(DetailsViewProperty, value); }
        }

        /// <summary>
        /// 单元格取字的委托，对应蓝本的 <c>SubItemSelector</c>：给定行数据，返回与 <see cref="Columns"/> 对齐的字符串数组。
        /// 留空时单元格退回条目自身文字（有 <see cref="ItemsControl.DisplayMemberPath"/> 按它取，否则 <c>ToString()</c>），与蓝本一致。
        /// </summary>
        [Category("Fluent UI")]
        [Description("单元格取字的委托：行数据 → 与列对齐的文字数组。")]
        public static readonly DependencyProperty SubItemSelectorProperty = DependencyProperty.Register(
            "SubItemSelector",
            typeof(Func<object, string[]>),
            typeof(FluentListView),
            new PropertyMetadata(null));

        public Func<object, string[]> SubItemSelector
        {
            get { return (Func<object, string[]>)GetValue(SubItemSelectorProperty); }
            set { SetValue(SubItemSelectorProperty, value); }
        }

        /// <summary>
        /// 列标题，对应蓝本的 <c>Columns</c>（蓝本是 <c>List&lt;string&gt;</c>，这里用可通知集合，增删即重建视图）。
        /// 只放标题；绑字段与列宽请用原生 <see cref="System.Windows.Controls.GridViewColumn"/>。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("列标题集合，增删即重建多列视图。")]
        public Collection<string> Columns
        {
            get { return _columns; }
        }

        /// <summary>按 <see cref="DetailsView"/> 与 <see cref="Columns"/> 同步自动生成的多列视图。</summary>
        private void SyncAutoView()
        {
            if (!DetailsView || _columns.Count == 0)
            {
                if (_autoView != null && ReferenceEquals(View, _autoView))
                {
                    View = null;
                }

                _autoView = null;
                return;
            }

            GridView grid = new GridView();
            for (int i = 0; i < _columns.Count; i++)
            {
                grid.Columns.Add(new GridViewColumn
                {
                    Header = _columns[i],
                    CellTemplate = CellTemplateOf(i)
                });
            }

            _autoView = grid;
            View = grid;
            ApplyColumnWidths();
        }

        /// <summary>
        /// 蓝本 <c>ColumnWidths()</c> 的等效实现：把可视宽度均分给各列（<c>(ActualWidth - 8) / 列数</c>，下限 40）。
        /// 必须显式给宽：单元格文字要等绑定生效才有尺寸，留给 GridView 自动量会得到「只有表头那么宽」的窄列，正文被截断。
        /// </summary>
        private void ApplyColumnWidths()
        {
            GridView grid = _autoView;
            if (grid == null || !ReferenceEquals(View, grid) || grid.Columns.Count == 0)
            {
                return;
            }

            double each = (ActualWidth - 8.0) / grid.Columns.Count;
            if (each <= 0.0 || double.IsNaN(each) || double.IsInfinity(each))
            {
                return;
            }

            each = Math.Max(40.0, each);
            for (int i = 0; i < grid.Columns.Count; i++)
            {
                grid.Columns[i].Width = each;
            }
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            ApplyColumnWidths();
        }

        private static readonly Dictionary<int, DataTemplate> CellTemplates = new Dictionary<int, DataTemplate>();

        /// <summary>第 <paramref name="index"/> 列的单元格模板：条目与 <see cref="SubItemSelectorProperty"/> 一起喂给转换器。</summary>
        private static DataTemplate CellTemplateOf(int index)
        {
            lock (CellTemplates)
            {
                DataTemplate template;
                if (CellTemplates.TryGetValue(index, out template))
                {
                    return template;
                }

                MultiBinding binding = new MultiBinding();
                binding.Bindings.Add(new Binding());
                binding.Bindings.Add(new Binding("SubItemSelector")
                {
                    RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(FluentListView), 1)
                });
                binding.Bindings.Add(new Binding("DisplayMemberPath")
                {
                    RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(FluentListView), 1)
                });
                binding.Converter = CellTextConverter.Instance;
                binding.ConverterParameter = index;

                FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
                text.SetBinding(TextBlock.TextProperty, binding);
                text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
                text.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 4, 0));

                template = new DataTemplate();
                template.VisualTree = text;
                CellTemplates[index] = template;
                return template;
            }
        }

        /// <summary>「行数据 + 列号 + 宿主委托」折成单元格文字；委托缺失时退回条目自身文字（与蓝本一样按 DisplayMember 取）。</summary>
        private sealed class CellTextConverter : IMultiValueConverter
        {
            public static readonly CellTextConverter Instance = new CellTextConverter();

            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
            {
                if (values == null || values.Length < 3 || values[0] == DependencyProperty.UnsetValue || values[0] == null)
                {
                    return string.Empty;
                }

                Func<object, string[]> selector = values[1] as Func<object, string[]>;
                if (selector != null)
                {
                    string[] cells = selector(values[0]);
                    int index = parameter is int ? (int)parameter : -1;
                    return cells != null && index >= 0 && index < cells.Length ? cells[index] ?? string.Empty : string.Empty;
                }

                string path = values[2] as string;
                if (string.IsNullOrEmpty(path))
                {
                    return values[0].ToString();
                }

                object member = FluentListBinding.ReadValue(values[0], path);
                return member == null ? string.Empty : member.ToString();
            }

            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }

        /// <summary>
        /// 列标题集合：变更时通知宿主重建视图。用子类而非事件外挂，是为了让 XAML 的隐式集合写法（<c>&lt;ListView.Columns&gt;</c>）照旧可用。
        /// </summary>
        private sealed class ColumnTitles : Collection<string>
        {
            private readonly FluentListView _owner;

            public ColumnTitles(FluentListView owner)
            {
                _owner = owner;
            }

            protected override void InsertItem(int index, string item)
            {
                base.InsertItem(index, item);
                _owner.SyncAutoView();
            }

            protected override void RemoveItem(int index)
            {
                base.RemoveItem(index);
                _owner.SyncAutoView();
            }

            protected override void SetItem(int index, string item)
            {
                base.SetItem(index, item);
                _owner.SyncAutoView();
            }

            protected override void ClearItems()
            {
                base.ClearItems();
                _owner.SyncAutoView();
            }
        }

        private static void OnViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentListView list = (FluentListView)d;
            GridView grid = e.NewValue as GridView;

            // 用户没显式改过行高时，多列 30 / 单列 32，与 WinformUi 的 DetailsView 一致
            double want = grid == null ? 32.0 : 30.0;
            if (!list._itemHeightPinned && list.ItemHeight != want)
            {
                list._applyingRowHeight = true;
                try
                {
                    list.SetCurrentValue(ItemHeightProperty, want);
                }
                finally
                {
                    list._applyingRowHeight = false;
                }
            }

            list.ApplyHeaderStyle(grid);
        }

        /// <summary>行高被外部赋值即视为用户意图，之后不再跟随 View 变动。</summary>
        private static void OnItemHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentListView list = (FluentListView)d;
            list._itemHeightPinned = !list._applyingRowHeight;
        }

        private bool _itemHeightPinned;
        private bool _applyingRowHeight;

        private void ApplyHeaderStyle(GridView grid)
        {
            if (grid == null || grid.ReadLocalValue(GridView.ColumnHeaderContainerStyleProperty) != DependencyProperty.UnsetValue)
            {
                return;
            }

            object style = TryFindResource("FluentGridViewHeaderStyle");
            Style headerStyle = style as Style;
            if (headerStyle != null)
            {
                grid.ColumnHeaderContainerStyle = headerStyle;
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // 模板应用时 View 可能已经在 XAML 里设好，回调早于样式装载，这里补一次
            ApplyHeaderStyle(View as GridView);
            HookHeaderScroll();
        }

        private ScrollViewer _syncedBody;
        private ScrollViewer _headerHost;

        /// <summary>表头固定在顶部，因此横向滚动时要把手工偏移转授给表头所在的滚动容器。</summary>
        private void HookHeaderScroll()
        {
            if (_syncedBody != null)
            {
                _syncedBody.ScrollChanged -= OnBodyScrollChanged;
            }

            _syncedBody = GetTemplateChild("ListScroll") as ScrollViewer;
            _headerHost = GetTemplateChild("HeaderScroll") as ScrollViewer;
            if (_syncedBody == null || _headerHost == null)
            {
                return;
            }

            _syncedBody.ScrollChanged += OnBodyScrollChanged;
        }

        private void OnBodyScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            _headerHost.ScrollToHorizontalOffset(e.HorizontalOffset);
        }
    }
}
