using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 数据表格，对应蓝本的 <c>FluentDataGridView</c>（继承 <c>DataGridView</c> 只做默认值与配色）。
    /// <para>
    /// 与蓝本的映射（蓝本已经是「原生控件 + 属性刷配色」的思路，WPF 侧原样沿用，全部外观落在
    /// <c>Themes/Controls/FluentData.xaml</c> 的样式里，C# 只保留必要默认值）：
    /// <list type="bullet">
    /// <item><description><c>CellBorderStyle = SingleHorizontal</c> → <see cref="DataGrid.GridLinesVisibility"/>
    /// 默认 <see cref="DataGridGridLinesVisibility.Horizontal"/>，横线颜色取 DividerStroke 令牌。</description></item>
    /// <item><description><c>RowHeadersVisible = false</c> → <see cref="DataGrid.HeadersVisibilityProperty"/>
    /// 默认 <see cref="DataGridHeadersVisibility.Column"/>。</description></item>
    /// <item><description><c>AllowUserToAddRows / AllowUserToResizeRows = false</c> →
    /// <see cref="DataGrid.CanUserAddRowsProperty"/> / <see cref="DataGrid.CanUserResizeRowsProperty"/> 默认 False。</description></item>
    /// <item><description><c>SelectionMode = FullRowSelect</c> → <see cref="DataGrid.SelectionUnitProperty"/>
    /// 默认 <see cref="DataGridSelectionUnit.FullRow"/>；蓝本 <c>MultiSelect = false</c> →
    /// <see cref="DataGrid.SelectionMode"/>（内部即 Selector.SelectionModeProperty）默认 Single。</description></item>
    /// <item><description><c>AutoSizeColumnsMode = Fill</c> → <see cref="DataGrid.ColumnWidthProperty"/>
    /// 默认 "*"（星号列宽即填充语义）。</description></item>
    /// <item><description><c>ColumnHeadersHeight = 36</c> / <c>RowTemplate.Height = 32</c> →
    /// <see cref="DataGrid.ColumnHeaderHeightProperty"/> 36 与 <see cref="DataGrid.RowHeightProperty"/> 32。</description></item>
    /// <item><description><c>ApplyTheme</c> 的整套配色（背景 ApplicationBackground、网格线 DividerStroke、
    /// 前景 TextFillPrimary、选中行 SubtleFillSecondary、斑马行 SubtleFillTertiary、表头
    /// SolidBackgroundFillSecondary + TextFillSecondary、单元格左右留白 8）→ 全部用主题令牌 DynamicResource
    /// 表达在样式里，主题切换自动跟随，无需蓝本那样手动重刷。</description></item>
    /// <item><description>蓝本的滚动条取色钩子 → WPF 由 <c>FluentScrollBar</c> 样式接管原生滚动条，不移植。</description></item>
    /// <item><description>蓝本单元格内边距 <c>(8, 0)</c> → 单元格模板 Border 的 Padding，见样式
    /// <c>FluentDataGridCellStyle</c>。</description></item>
    /// </list>
    /// 只读态：蓝本靠 <c>ReadOnly</c> 列标志；WPF 对应列 <c>IsReadOnly</c> / 表 <c>IsReadOnly</c>，
    /// 编辑态视觉（输入底 + 强调描边）只在可编辑单元格上出现，样式触发器已区分，无需额外代码。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 数据表格；继承原生 DataGrid，仅换 Fluent 配色与默认交互参数。")]
    public class FluentDataGrid : DataGrid
    {
        static FluentDataGrid()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentDataGrid), new FrameworkPropertyMetadata(typeof(FluentDataGrid)));
            CornerRadiusProperty = FluentListBox.CornerRadiusProperty.AddOwner(typeof(FluentDataGrid));
        }

        /// <summary>创建数据表格并套用 Fluent 默认参数。</summary>
        public FluentDataGrid()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            HeadersVisibility = DataGridHeadersVisibility.Column;
            CanUserAddRows = false;
            CanUserResizeRows = false;
            SelectionUnit = DataGridSelectionUnit.FullRow;
            SelectionMode = DataGridSelectionMode.Single;
            ColumnWidth = new DataGridLength(1, DataGridLengthUnitType.Star);
            RowHeight = 32;
            ColumnHeaderHeight = 36;

            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
            };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public static readonly DependencyProperty CornerRadiusProperty;

        /// <summary>外壳圆角。</summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>主题切换后重排一次：星号列宽与行高常量在个别场景需要重新布局才能对齐表头。</summary>
        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateMeasure();
        }
    }
}
