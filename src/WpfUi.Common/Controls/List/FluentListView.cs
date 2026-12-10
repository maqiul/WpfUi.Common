using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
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
