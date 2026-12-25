# 控件 · 集合与数据

> Language: [English](en/controls-collections.md) | 简体中文 <!--lang-->

本章覆盖 `WpfUi.Common.Controls` 命名空间中负责“列表、树、表格、穿梭、分页、属性编辑、时间线、日志”的十三个控件：`FluentListBox`、`FluentCheckedListBox`、`FluentListView`、`FluentTreeView`、`FluentDataGrid`、`FluentGridView`、`FluentTreeGrid`、`FluentTransfer`、`FluentPagination`、`FluentPropertyGrid`、`FluentTimeline`、`FluentLogView`、`FluentConsole`，以及它们的配套模型类型（`FluentTreeNode`、`FluentGridViewItem`、`FluentTreeGridColumn` / `FluentTreeGridNode` / `FluentTreeGridRow`、`FluentPropertyGridRow`、`FluentTimelineItem` / `FluentTimelineState`、`FluentLogEntry` / `FluentLogLevel` / `FluentLogLevels` / `FluentLogSearchFields` / `FluentLogExportFormat` / `FluentLogEntryEventArgs` / `FluentLogTrimmedEventArgs` / `FluentLogTraceListener` / `FluentLogWriter`、`FluentConsoleAnsi` / `FluentConsoleLineEventArgs`）。全部控件在构造时调用 `ApplicationThemeManager.EnsureInstalled(this)`，外观取主题令牌，随主题切换自动换肤；样式分别落在 `Themes/Controls/FluentList.xaml`（列表族与树）、`FluentData.xaml`（图块网格、树形表格、数据表格）、`FluentProperty.xaml`（属性网格）、`FluentMisc.xaml`（时间线及其条目）、`FluentLog.xaml`（日志视图与流式终端），由 `Themes/Controls.xaml` 汇总、`Themes/Generic.xaml` 装载。`FluentTransfer` 不自绘也不单独落样式，它由本库的 `FluentListBox` 与 `FluentButton` 在代码里组合而成；`FluentLogView` 与 `FluentConsole` 则相反，两者都不套 `ItemsControl`，行由内部件 `LogRowSurface` 自绘。

纯展示的时间线不参与焦点：`FluentTimeline` 与条目类 `FluentTimelineItem` 的 `Focusable` / `IsTabStop` 均为 False，Tab 键会直接跳过它们（同口径见 `controls-layouts.md` 的 FluentCard 备注）。

XAML 统一使用：

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

### 数据绑定语义

本库是 WPF 控件库，蓝本（WinformUi）的 `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` 这一套 WinForms 绑定入口，在 WPF 下由原生属性承担：

| 蓝本写法 | WPF 原生入口 | 本章哪些控件用原生 |
| --- | --- | --- |
| `DataSource` | `ItemsSource`（`ItemsControl.ItemsSourceProperty`） | FluentCheckedListBox / FluentListView / FluentTreeView / FluentDataGrid 走原生；FluentListBox 与 FluentGridView 另有同名别名 |
| `DisplayMember` | `DisplayMemberPath` + `ItemTemplate` | 同上（FluentListBox 提供别名；FluentGridView 例外，见其小节） |
| `ValueMember` | `SelectedValuePath`（配 `SelectedValue`） | 同上 |
| `Items` 直接 Add | `Items` 集合项 / XAML 隐式集合 | 全部；FluentTreeView 另有 `RootNodes`、FluentTransfer 另有 `Items` 两个同名别名 |
| `DataMember` | 绑定层展开（`DataView` / `Binding Source`） | FluentListBox / FluentGridView 保留同名别名，其余控件走绑定层 |

按源码逐条核实后，本章保留蓝本同名绑定别名的有：`FluentListBox`（`DataSource` / `DataMember` / `DisplayMember` / `ValueMember` / `MultiSelect` / `SelectedIndices` / `TextSelector` / `GetItemText`，派生的 `FluentCheckedListBox` 一并继承）与 `FluentGridView`（`DataSource` / `DataMember` / `DisplayMember` / `ValueMember` / `TextSelector` / `IconSelector`）；`FluentListView` 用 `DetailsView` / `Columns` / `SubItemSelector` 提供蓝本那套多列快捷入口；`FluentTreeView` 补 `RootNodes` / `Rebuild()`；`FluentTransfer` 用 `SourceItems` / `TargetItems`（`IList`）对应蓝本的 `Items` / `TargetItems`，并把 `Items` 作为别名直接转发 `SourceItems`。**原生名仍是主用法**，别名只为蓝本代码平移。其余控件一律走原生 `ItemsSource` / `ItemTemplate` / `DisplayMemberPath` / `SelectedValuePath` / `SelectedItem`，没有别名字段。带 `DataMember` 全套装的还有另一章的 `FluentDropDownList`。

别名的解析逻辑集中在同一个内部工具 `FluentListBinding`（`Controls/ListBinding.cs`）：`DataSource` 接受普通 `IEnumerable`、`IListSource`，以及按名字展开的 `DataTable` / `DataSet` + `DataMember`（取 `Tables[name].DefaultView`），三条路都走不通就当作没有数据源；取字先按 CLR 属性反射，失败再走 `TypeDescriptor`，所以 `DataRowView` 这种动态列也能取到值。本库**不引用 `System.Data` 程序集**，DataTable / DataSet 全程靠反射。另需注意 `DataSet` 自身就是 `IEnumerable`，不给 `DataMember` 时枚举出来的是**表**而不是行，这一点与蓝本一致。

## FluentListBox

继承原生 `ListBox` 的 Fluent 列表框：条目行高 32 DIP、选中行左侧出现 3×16 强调色指示条、悬停与选中共用 `SubtleFillSecondary` 浅底，外壳为卡片底 + 卡片描边，内容交给 `FluentScrollViewer` 滚动。条目容器直接用原生 `ListBoxItem`，样式由控件的 `ItemContainerStyle`（`FluentListBoxItemStyle`）提供，可整体替换。

### 属性

本类只新增 `CornerRadius` 与 `ItemHeight` 两个依赖属性，加上一组蓝本同名的绑定别名（表末几行）；其余（`Items` / `ItemsSource` / `ItemTemplate` / `ItemContainerStyle` / `DisplayMemberPath` / `SelectedValuePath` / `SelectedItem` / `SelectedItems` / `SelectedIndex` / `SelectionMode` / `ScrollViewer.CanContentScroll` 等）全部继承自原生 `ListBox` 与 `ItemsControl`。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4`（`new CornerRadius(4)`） | 外壳圆角；`FluentListView` / `FluentDataGrid` / `FluentGridView` / `FluentTreeGrid` 用 `AddOwner` 复用同一 DP。 |
| ItemHeight | double | `32.0` | 单行条目高度；条目容器样式用 `MinHeight` + `RelativeSource AncestorType={x:Type ListBox}` 读取本值，派生控件可改默认值。 |
| ItemsSource | IEnumerable | null（继承） | 数据源绑定入口，等价蓝本 `DataSource`；`ItemTemplate` 或 `DisplayMemberPath` 决定每行文字。 |
| SelectionMode | SelectionMode | 原生默认 `Extended` | 单选用 `Single`，Ctrl/Shift 多选保留 `Extended`，方块多选可用 `Multiple`。 |
| DataSource | object | null（普通 CLR 属性） | 蓝本 `DataSource` 的别名：赋值经 `FluentListBinding` 展平后写进 `ItemsSource`；**getter 返回原始赋值对象**，不是解析结果。接受 `IEnumerable` / `IListSource` / DataTable / DataSet（配 `DataMember`）；解析不出集合时按「没有数据源」处理（置空 `ItemsSource`），不像 `FluentGridView` 那样抛异常。主用法仍是 `ItemsSource`。 |
| DataMember | string | `string.Empty` | 蓝本同名属性：数据源是 DataSet 时的表名，取 `Tables[name].DefaultView`；表名不存在时与蓝本一致当作没命中。换名会重新解析一次 `DataSource`。 |
| DisplayMember | string | `string.Empty` | 蓝本 `DisplayMember` 别名，读写直接落到原生 `DisplayMemberPath`（原生名仍是主用法）。 |
| ValueMember | string | `string.Empty` | 蓝本 `ValueMember` 别名，读写直接落到原生 `Selector.SelectedValuePath`，配合原生 `SelectedValue` 取值。 |
| MultiSelect | bool | `[DefaultValue(false)]`，实际读值随 `SelectionMode` | 蓝本 `MultiSelect` 别名，映射到原生 `SelectionMode`：写 `false` 即 `Single`、写 `true` 即 `Multiple`；读取按 `SelectionMode != Single` 判定，因此原生默认的 `Extended` 也读回 `true`。 |
| SelectedIndices | IEnumerable&lt;int&gt; | 只读，`[Browsable(false)]` | 蓝本同名属性：每次取值**现场遍历** `Items` 比对 `SelectedItems` 得出下标列表（WPF 的选中态存在 `SelectedItems` 里，本类不另存一份），多选切换后立刻读到新值；单选模式下最多一项。 |
| TextSelector | Func&lt;object, string&gt; | null，`[Browsable(false)]` | 蓝本同名取字委托：设了它即由代码给出每行文字，在生成条目容器时直接把文字写进容器内容，换委托会重刷已生成的容器，撤掉委托则回填条目本身。优先级与蓝本一致：显式 `ItemTemplate` / `ItemTemplateSelector` &gt; `TextSelector` &gt; `DisplayMemberPath` &gt; `ToString()`，即用户自带模板时本委托不参与渲染。 |

### 事件

本类未新增事件，选择与点击走原生路由/CLR 事件：

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectionChanged | `EventHandler<System.Windows.Controls.SelectionChangedEventArgs>` | `Selector` 提供；点选、键盘导航、代码赋值皆触发，蓝本 `SelectedIndexChanged` 的等价物。 |

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| GetItemText | `string GetItemText(object item)` | 蓝本同名方法：按 `TextSelector` → `DisplayMemberPath`（点分路径，先反射 CLR 属性再走 `TypeDescriptor`）→ `ToString()` 的优先级取字；`item` 为 null 或委托/路径给出 null 都回空串。注意本方法**只看委托与路径**，即使设了 `ItemTemplate`（此时渲染不走委托）它仍按 `TextSelector` 计算，适合拿来做「复制文字」之类的场合。 |

### 示例

```xml
<ui:FluentListBox ItemsSource="{Binding Items}"
                  DisplayMemberPath="Name"
                  SelectedValuePath="Id"
                  SelectionMode="Extended"
                  ItemHeight="32"
                  CornerRadius="4" />
```

```csharp
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Controls;

public sealed class ListDemoPanel : StackPanel
{
    public ListDemoPanel()
    {
        Orientation = Orientation.Vertical;

        FluentListBox basic = new FluentListBox();
        basic.Width = 240;
        basic.Height = 190;
        basic.Items.Add("Azure");
        basic.Items.Add("Bing");
        basic.Items.Add("Copilot");
        basic.Items.Add("Edge");
        basic.SelectedIndex = 0;
        basic.SelectionChanged += OnBasicSelectionChanged;

        FluentListBox bound = new FluentListBox();
        bound.Width = 240;
        bound.DisplayMemberPath = "Name";
        bound.SelectedValuePath = "Id";
        bound.ItemsSource = BuildRows();

        Children.Add(basic);
        Children.Add(bound);
    }

    private void OnBasicSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        object item = ((ListBox)sender).SelectedItem;
        Console.WriteLine(item == null ? "(none)" : item.ToString());
    }

    private static List<Row> BuildRows()
    {
        List<Row> rows = new List<Row>();
        rows.Add(new Row(1, "Surface Pro"));
        rows.Add(new Row(2, "Surface Laptop"));
        return rows;
    }

    public sealed class Row
    {
        public Row(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; private set; }

        public string Name { get; private set; }
    }
}
```

### 备注

- 行内左右留白与文本缩进（`Margin="12,4,8,4"`）、指示条尺寸都在样式里，改外观优先替换 `ItemContainerStyle` 或整块 `Template`；外壳模板为 `FluentListShellTemplate`，条目样式为 `FluentListBoxItemStyle`。
- 虚拟化沿用原生 `VirtualizingStackPanel`（样式里 `ScrollViewer.CanContentScroll="True"`），大数据量下只生成可见容器。
- 条目文字默认走 `ToString()`；要按成员取字用 `DisplayMemberPath`（或别名 `DisplayMember`），要逐条算文字用 `TextSelector`，要完全自定义用 `ItemTemplate` / `ItemTemplateSelector`。四者优先级见上表，模板优先，`TextSelector` 只在没有自带模板时改写行内容。
- `TextSelector` 与 `DisplayMemberPath` 同时给出时，委托赢的不只是取字口径：WPF 会往容器上挂一个内部的 `DisplayMemberTemplateSelector`，内容换成委托给的字符串后它仍按路径去绑这个字符串，结果是「内容明明有字、行里一片空白」。因此委托生效期间本库会摘掉那个内部选择器（只认框架自己的类型，宿主设的 `ItemTemplateSelector` 原样保留），撤掉委托时由容器重新生成流程挂回，路径口径照常生效。列表族（`FluentListBox` / `FluentComboBox` 下拉行 / `FluentCheckComboBox` / `FluentDropDownList` / `FluentButtonGroup`）走的是同一条路。
- `DataSource` / `DataMember` 走 `FluentListBinding` 反射展开，本库不引 `System.Data`；`DataSet` 不给 `DataMember` 时枚举到的是表而非行（与蓝本一致）。换 `DataSource` 或 `DataMember` 才会重挂 `ItemsSource`，同一实例（`Equals` 相等）赋值不重解析。
- 禁用态由模板触发器统一换成 `ControlFillDisabled` 底与 `TextFillDisabled` 文字色。
- 实测基线（.NET 8，420×260 窗口，首屏含一次渲染）：5 万条首屏 90–100 ms、视觉树里恒定 15–18 个容器、每帧滚动 13–20 ms。这条线也是数据族其余控件的对照口径。

## FluentCheckedListBox

带勾选框的列表框：继承 `FluentListBox` 的显示、选择、滚动与绑定，每行左侧增加一枚 17×17 的 Fluent 勾选框（勾选态为强调色底 + `E73E` 勾，不确定态为横杠）。勾选状态按**索引**存在宿主控件内部的状态表里，因此条目虚拟化滚出去再回来也不会丢。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CheckOnClick | bool | `true` | 点击整行是否同时切换勾选；为 `false` 时点行只选中，点在左侧 34 DIP 内的勾选框区域仍然切换，空格键也始终可切换。 |
| ThreeState | bool | `false` | 循环是否经过不确定态：`Unchecked → Checked → Indeterminate → Unchecked`；关闭时 Checked 直接回到 Unchecked。代码设置 `Indeterminate` 时同样受本开关约束。 |
| CheckedItems | IList | 只读快照，空集合 | 每次读取新建 `List<object>`，**仅统计 `CheckState.Checked` 的项**（不确定态不计入，与蓝本“非 Unchecked 即计入”不同）。 |
| CheckedIndices | IEnumerable&lt;int&gt; | 只读快照 | 同上，返回处于 `Checked` 的索引。 |
| CornerRadius / ItemHeight | CornerRadius / double | `4` / `32.0` | 继承 `FluentListBox`；勾选框与文字在行内垂直居中。 |

`FluentCheckedListBoxItem`（条目容器，`ListBoxItem` 派生）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CheckState | CheckState | `CheckState.Unchecked` | 行的勾选状态；公开 getter，setter 为 private，界面写入走宿主。 |
| Index | int | `-1` | 条目索引，由宿主在 `PrepareContainerForItemOverride` 写入；公开 getter，setter 为 internal。 |

`CheckState` 枚举（本库自带，WPF 无同名类型）：`Unchecked`、`Checked`、`Indeterminate`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| ItemCheck | `EventHandler<FluentItemCheckEventArgs>` | 勾选状态**提交前**触发；置 `Cancel` 可否决本次变化（界面回退到状态表里的旧值）。 |

`FluentItemCheckEventArgs`：`Index`（int，条目索引）、`CurrentState`（CheckState，变化前）、`NewValue`（CheckState，即将写入，可读可改）、`Item`（object，对应数据条目）、`Cancel`（bool，置 true 否决）。

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| GetItemChecked | `bool? GetItemChecked(int index)` | 未勾选 `false`、勾选 `true`、不确定 `null`。 |
| SetItemChecked | `void SetItemChecked(int index, bool value)` | 等价把状态写成 Checked / Unchecked。 |
| GetItemCheckState | `CheckState GetItemCheckState(int index)` | 越界抛 `ArgumentOutOfRangeException`。 |
| SetItemCheckState | `void SetItemCheckState(int index, CheckState value)` | 代码设置同样走 `ItemCheck` 否决流程；`ThreeState` 为 false 时传 `Indeterminate` 抛 `InvalidEnumArgumentException`。 |
| ToggleCheck | `void ToggleCheck()`（容器上） | 按 `ThreeState` 推进到下一态，走宿主否决流程；被否决时把容器拉回状态表值。 |

### 示例

```xml
<ui:FluentCheckedListBox x:Name="FeatureList"
                         ItemsSource="{Binding Features}"
                         DisplayMemberPath="Name"
                         CheckOnClick="True"
                         ThreeState="True" />
```

```csharp
FluentCheckedListBox list = new FluentCheckedListBox();
list.Width = 260;
list.Height = 200;
list.Items.Add("设计器");
list.Items.Add("工具箱");
list.Items.Add("数据绑定");
list.Items.Add("深色模式");
list.SetItemChecked(0, true);
list.SetItemCheckState(1, CheckState.Indeterminate);
list.ItemCheck += OnFeatureCheck;
```

```csharp
private void OnFeatureCheck(object sender, FluentItemCheckEventArgs e)
{
    if (e.Index == 3)
    {
        e.Cancel = true;   // 禁止关掉深色模式
        return;
    }

    Console.WriteLine(e.Item + ": " + e.CurrentState + " -> " + e.NewValue);
}
```

### 备注

- `ItemCheck` 在状态写入前触发，读 `CheckedItems` / `CheckedIndices` 拿到的是**旧**集合；需要新状态请用 `e.NewValue`，或把汇总逻辑推迟到 `Dispatcher` 之后。
- 状态表在 `OnItemsChanged` 里与 `Items` 对齐（不足补 `Unchecked`、超出截断），索引语义与蓝本一致；用 `ItemsSource` 换整批数据时勾选状态按新索引重新计。
- 空格键切换当前行勾选（`OnPreviewKeyDown` 里吃掉事件），左键落在行内即按 `CheckOnClick` 决定；行选中仍由基类 `Selector` 机制负责，勾选与选中彼此独立。
- 条目样式 `FluentCheckedListBoxItemStyle` 与隐式 `FluentCheckedListBoxItem` 样式内容一致，容器被单独放进 XAML 时同样有外观。

## FluentListView

Fluent 列表视图：继承原生 `ListView`，挂上 `GridView` 时按列呈现（表头 30 DIP 高、说明文字号、次级文字色，列间与表头底部分隔线取 `DividerStroke`），没有 `View` 时退化成普通列表的行样式。列定义沿用原生写法（`ListView.View` + `GridView` + `GridViewColumn`），数据绑定、列宽拖拽与虚拟化都是原生能力。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4`（`AddOwner` 自 `FluentListBox`） | 外壳圆角。 |
| ItemHeight | double | `32.0` | 单行高度；本类对 DP 追加了变化回调。**未手工改过行高时**，挂上 `GridView` 自动改 30、摘掉自动回 32；一旦外部赋过值即视为用户意图，之后不再跟随 `View` 变化。 |
| View | GridView | `null`（DP 元数据覆盖为 null 并挂回调） | 列视图；赋值后自动把 `FluentGridViewHeaderStyle` 贴到 `GridView.ColumnHeaderContainerStyle`（若用户未显式设置该样式）。 |
| ItemsSource / DisplayMemberPath / ItemTemplate | 继承 | 同原生 | 列单元格用 `GridViewColumn.DisplayMemberBinding` 或 `CellTemplate` 描述。 |
| DetailsView | bool | `false`（DP） | 蓝本同名的多列开关：置 `true` 且 `Columns` 里有标题时，自动生成一个按标题建列的 `GridView` 挂到 `View`（表头 30 高，行高随之变 30，与蓝本 `DetailsView` 同尺寸）；置 `false` 或标题清空则摘掉这个自动视图。 |
| Columns | Collection&lt;string&gt; | 构造时创建的空集合 | 蓝本 `Columns`（蓝本是 `List<string>`）的落点：只放列标题，增删改即重建多列视图；属性本身只读，XAML 里用属性元素语法往里加标题即可。要绑字段、定列宽仍用原生 `GridViewColumn`。 |
| SubItemSelector | Func&lt;object, string[]&gt; | null（DP） | 蓝本同名委托：给行数据返回与 `Columns` 对齐的文字数组，自动视图的第 n 列取数组第 n 项（越界或返回 null 给空串）。留空时单元格退回条目自身文字：有 `DisplayMemberPath` 按它取，否则 `ToString()`，与蓝本一致。 |

### 事件

本类未新增事件，继承 `ListView` / `Selector` 的 `SelectionChanged` 等；表头点击排序需自行订阅 `GridViewColumnHeader` 的 `Click` 路由事件。

### 示例

```xml
<ui:FluentListView ItemsSource="{Binding Products}" Height="200">
    <ui:FluentListView.View>
        <GridView>
            <GridViewColumn Header="Name" Width="220" DisplayMemberBinding="{Binding Name}" />
            <GridViewColumn Header="Publisher" Width="160" DisplayMemberBinding="{Binding Publisher}" />
            <GridViewColumn Header="Year" Width="80" DisplayMemberBinding="{Binding Year}" />
        </GridView>
    </ui:FluentListView.View>
</ui:FluentListView>
```

```csharp
FluentListView view = new FluentListView();
view.Width = 560;
view.Height = 200;

GridView grid = new GridView();
grid.Columns.Add(new GridViewColumn { Header = "Name", Width = 220, DisplayMemberBinding = new Binding("Name") });
grid.Columns.Add(new GridViewColumn { Header = "Publisher", Width = 160, DisplayMemberBinding = new Binding("Publisher") });
view.View = grid;

List<Product> products = new List<Product>();
products.Add(new Product("Windows Terminal", "Microsoft"));
view.ItemsSource = products;
view.SelectionChanged += OnViewSelectionChanged;
```

### 备注

- 外壳模板 `FluentListViewShellTemplate` 用 `DockPanel` 把表头固定在顶部：表头所在的 `HeaderScroll` 与内容 `ListScroll` 是两个 `FluentScrollViewer`，代码在 `ListScroll.ScrollChanged` 里把横向偏移转授给表头，保证列与单元格左右对齐；`View` 为 null 时整条表头收起。
- 有 `GridView` 列时行内容走 `GridViewRowPresenter`，无列时退回 `ContentPresenter`（模板里由 `GridView.ColumnCollection` 触发器切换）。
- 表头样式命中键为 `FluentGridViewHeaderStyle`，控件通过 `TryFindResource` 查找，找不到时保持 `GridView` 默认表头，不抛异常。
- `DetailsView` + `Columns` + `SubItemSelector` 是给蓝本代码平移用的**便捷入口**，只给标题、不给 `DisplayMemberBinding`：列宽按蓝本 `ColumnWidths()` 的口径把可视宽度均分（`(ActualWidth − 8) ÷ 列数`，下限 40，控件改变尺寸时重算）。之所以必须显式给宽：单元格文字要等绑定生效才有尺寸，交给 `GridView` 自动量只会量到表头宽度，正文被截断。要列宽、排序、模板列这些真正的表格能力，仍直接写 `View = new GridView { Columns = { new GridViewColumn(...) } }`（见上方示例）。
- 摘视图时只摘自己生成的那一个（内部记下引用并按 `ReferenceEquals` 比对），手工设的 `View` 不会被 `DetailsView` 置空；但反过来说，`DetailsView` 为 `true` 期间改 `Columns` 会重建并**覆盖**当前 `View`（含手工视图），所以两套写法别混着用。
- `DetailsView = true` 但 `Columns` 为空时既不生成表头也不挂视图（蓝本 `HasHeader` 的同款条件），界面退回普通列表行样式。

## FluentTreeView

Fluent 树视图：继承原生 `TreeView`，行高 30 DIP、每层缩进 18 DIP，箭头用 Chevron 字形，选中行左侧 3×14 强调色指示条。既可以直接挂 `FluentTreeNode` 集合（构造时预设了匹配该类型的层级模板），也可以用原生 `ItemsSource` + 自定义 `HierarchicalDataTemplate`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4` | 外壳圆角。 |
| ItemHeight | double | `30.0` | 单行节点高度；`TreeViewItem` 样式经 `AncestorType={x:Type TreeView}` 绑定读取。非有限值退回 `DefaultItemHeight` = 30，有限值夹进 [`MinimumItemHeight` = 8, `MaxItemHeight` = 1024]（强制回调）。 |
| Items / ItemsSource | 继承 | — | 蓝本的 `RootNodes` 在这里就是往 `Items` / `ItemsSource` 放 `FluentTreeNode` 实例。 |
| RootNodes | ItemCollection | 同 `Items`（只读，`[Browsable(false)]`） | 蓝本 `RootNodes` 的同名别名：返回的就是 `ItemsControl.Items` **本身**，同一实例而非快照，`Items.Add` 与 `RootNodes.Add` 完全等价，蓝本的 `treeView.RootNodes.Add(node)` 可原样搬过来。原生名 `Items` 仍是主用法，XAML 隐式集合也写 `Items`。 |
| ItemTemplate | DataTemplate | 构造时预置内置层级模板 | 模板内容为「图标 + 文字」的水平 `StackPanel`，子层级绑定 `FluentTreeNode.Nodes`；用户在 XAML 或代码里另赋 `ItemTemplate` / `ItemTemplateSelector` 即覆盖。 |
| SelectedNode | FluentTreeNode | null | 类型化的选中节点，对应蓝本同名属性（`[Browsable(false)]`，不参与设计器）。读取时把 `SelectedItem` 归一为节点数据：数据绑定形态下 `SelectedItem` 直接就是 `FluentTreeNode`，往 `Items` 里塞 `TreeViewItem` 时取其 `DataContext`；选中还留在数据侧而容器没生成时，回落到该节点。**写入**会沿数据树定位该节点、把各级祖先的 `IsExpanded` 逐层展开、再把节点的 `IsSelected` 置上，因此节点在不在视口里都能选中；节点不在树里时是空操作；赋 null 取消当前选中。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| NodeExpandedChanged | `EventHandler<FluentTreeNodeEventArgs>` | 控件在 `TreeViewItem.Expanded` / `Collapsed` 路由事件上挂处理器后转发；参数 `Node` 为对应的 `FluentTreeNode`，数据不是该类型时为 null。 |
| SelectedNodeChanged | `event EventHandler`（`EventArgs.Empty`） | 选中节点变化后触发，命名对齐蓝本。挂在 `Selector.SelectedItem` 的属性变化回调上，因此点选、键盘切换、代码写 `SelectedNode` / `SelectedItem` 都会触发；按节点身份去重，选中先落数据、容器后进视口点亮不会重复通知。派生类可覆写 `OnSelectedNodeChanged(EventArgs)`。 |

选中变化既可用原生 `Selector.SelectionChanged`，也可用蓝本命名的 `SelectedNodeChanged`。

### 方法

| 方法 | 说明 |
| --- | --- |
| void SelectNode(FluentTreeNode node) | 选中指定节点：先在数据树里找到从根到该节点的路径（不在树里就空操作），再把各级祖先的 `IsExpanded` 按数据展开、把目标节点的 `IsSelected` 置上，并清掉原先记在数据侧的选中。根层虚拟化下目标可能还没有容器，选中照样成立，等它滚进视口由样式绑定点亮。传 null 取消当前选中。等价于给 `SelectedNode` 赋值。 |
| void Rebuild() | 蓝本同名方法：把数据树重新灌进条目容器——挂了 `ItemsSource` 就摘掉再挂回，否则按 `Items` 当前内容清空重填，随后补一次排版。WPF 下 `FluentTreeNode` 自带属性通知、`Nodes` 是可通知集合，**正常改数据不需要调用**；只在换绑了不支持通知的数据源、或复用同一批对象改完内容界面没跟上时兜底。调用后按**对象引用**还原原先选中的节点（走 `SelectNode`，祖先链会被展开），不会像重新赋值 `ItemsSource` 那样把选择丢掉。 |

### 示例

```xml
<ui:FluentTreeView x:Name="DocsTree" Width="300" Height="240">
    <ui:FluentTreeNode Text="Work documents" IsExpanded="True">
        <ui:FluentTreeNode Text="Quarterly report.docx" />
        <ui:FluentTreeNode Text="Budget.xlsx" />
    </ui:FluentTreeNode>
    <ui:FluentTreeNode Text="Pictures" IsExpanded="True">
        <ui:FluentTreeNode Text="Vacation 2026" />
    </ui:FluentTreeNode>
</ui:FluentTreeView>
```

```csharp
FluentTreeView tree = new FluentTreeView();
tree.Width = 300;
tree.Height = 240;

FluentTreeNode work = new FluentTreeNode();
work.Text = "Work documents";
work.Icon = SymbolRegular.Folder24;
work.IsExpanded = true;
work.Nodes.Add(new FluentTreeNode { Text = "Quarterly report.docx", Icon = SymbolRegular.Document24 });

tree.Items.Add(work);
tree.NodeExpandedChanged += OnNodeExpandedChanged;
```

```csharp
private void OnNodeExpandedChanged(object sender, FluentTreeNodeEventArgs e)
{
    Console.WriteLine(e.Node == null ? "(data item)" : e.Node.Text);
}
```

### 配套类型：FluentTreeNode

`WpfUi.Common.Controls.FluentTreeNode`（`sealed`，实现 `INotifyPropertyChanged`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | 节点显示文本；赋 null 归一为空串。 |
| Icon | IconElement | null | 节点图标。`IconElement` 带 `IconElementTypeConverter`，XAML 里可直接写图标名字符串；C# 侧有 `SymbolRegular` / `SymbolFilled` 到 `IconElement` 的隐式转换。 |
| Tag | object | null | 随节点携带的业务数据。 |
| IsExpanded | bool | `false` | 展开状态；`FluentTreeViewItemStyle` 里以 `IsExpanded` 双向绑定与容器同步，改值即刷新界面并触发 `NodeExpandedChanged`。 |
| IsSelected | bool | `false` | 选中状态；同样在 `FluentTreeViewItemStyle` 里双向绑定。根层虚拟化后容器可能不存在，程序化选中只能落在这里（见 `SelectNode`），单选仍由 `TreeView` 维持——换选时旧节点的这项被写回 `false`。 |
| Nodes | ObservableCollection&lt;FluentTreeNode&gt; | 构造时创建的空集合 | 子节点；保留 setter 以便 XAML 里用隐式集合语法写树。集合变化由 `ObservableCollection` 自动反映。构造时创建的是带**成环守卫**的子类：把节点装进它自己或它的后代里会抛 `ArgumentException`（蓝本同名守卫），避免层级遍历死循环；用 setter 换成外部普通集合就没有这层防护。 |

构造函数只有一个无参版本 `FluentTreeNode()`（蓝本的 `FluentTreeNode(string, params FluentTreeNode[])` 重载未提供，请用对象初始化器 + `Nodes.Add`）。

### 备注

- 嵌套层级靠样式自引用生效：`FluentTreeViewItemStyle` 内部又设了一次 `ItemContainerStyle`，因此第二层以下同样是 Fluent 行。
- 悬停浅底只点亮光标所在那一行：模板里那条触发器写的是 `SourceName="Row"`（判定挂在标题行 Border 上）。条目模板内嵌了 `ItemsPresenter`，若把 `IsMouseOver` 挂在 `TreeViewItem` 自身，悬停子节点会把整条祖先链一起起底（WPF 的 `IsMouseOver` 对鼠标元素的所有祖先都为真）。
- 无子节点的分支由模板触发器把箭头收起（`HasItems` 为 False），点箭头只展开不选中，点其余区域选中行。
- 绑定自有数据类时用 `HierarchicalDataTemplate`，并把 `ItemsSource` 指向子集合属性；此时 `NodeExpandedChanged` 的参数 `Node` 为 null。
- 按字段取文本（`DisplayMemberPath`）要先把手上的模板置空：`tree.ItemTemplate = null; tree.DisplayMemberPath = "Name";`。构造时预置了匹配 `FluentTreeNode` 的层级模板，而原生 `ItemsControl` 认定 `DisplayMemberPath` 与 `ItemTemplate` / `ItemTemplateSelector` 互斥，直接设路径会抛异常（原生 `ListBox` 同款语义，不是本库的限制）。
- **根层做了条目虚拟化**：样式里三条一起上——`ItemsPanel` 换成 `VirtualizingStackPanel`、外壳 `CanContentScroll="True"`、以及最容易漏的 `VirtualizingPanel.IsVirtualizing="True"`（原生 `TreeView` 这条链上它不随面板继承，必须显式写死）。实测 4000 个根节点、460×380 视口：首屏 90~120 ms、只建 20 上下个容器、滚动每帧 9~16 ms；同口径原生 `TreeView` 是 2.4~3 s、4000 个容器、每帧 132 ms，本库修复前是 6.1 s。
- **选中跟着数据走**：`FluentTreeNode.IsSelected` 与容器双向绑定（与 `IsExpanded` 同一口径），因此 `SelectedNode`/`SelectNode` 对还没生成容器的节点照样有效——赋值时先写数据、并把各级祖先的 `IsExpanded` 逐层展开，等节点滚进视口自然点亮；`SelectedNodeChanged` 按节点去重，不会因「数据先中、容器后亮」报两次。滚出视口、`Rebuild`、折叠父级后选中都不丢，也不会出现第二个亮点；节点被移出树或整表重置时期望选中随即回收。
- 展开出来的**子层不在虚拟化范围内**：子容器由父 `TreeViewItem` 持有，一展开就整层实化。单层子项很多时请按需加载（展开时再填 `Nodes`），或改用 `FluentTreeGrid`（行虚拟化，1 万节点首屏 100 ms）。

## FluentDataGrid

Fluent 数据表格：继承原生 `DataGrid`，只做默认值与配色，对应蓝本的 `FluentDataGridView`。外观全部在 `Themes/Controls/FluentData.xaml` 的样式里，颜色一律用主题令牌 `DynamicResource`，主题切换自动跟随，无需蓝本那样的手动重刷。

### 属性

本类只新增 `CornerRadius`；构造时给原生属性预设了下列默认值：

| 属性 | 类型 | 构造预设值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4`（`AddOwner` 自 `FluentListBox`） | 外壳圆角。 |
| GridLinesVisibility | DataGridGridLinesVisibility | `Horizontal` | 仅水平分隔线，横线取 `DividerStroke`（对应蓝本 `CellBorderStyle = SingleHorizontal`）。 |
| HeadersVisibility | DataGridHeadersVisibility | `Column` | 隐藏行头（对应蓝本 `RowHeadersVisible = false`）。 |
| CanUserAddRows | bool | `false` | 对应蓝本同名设置。 |
| CanUserResizeRows | bool | `false` | 对应蓝本 `AllowUserToResizeRows = false`。 |
| SelectionUnit | DataGridSelectionUnit | `FullRow` | 整行选中（对应蓝本 `SelectionMode = FullRowSelect`）。 |
| SelectionMode | DataGridSelectionMode | `Single` | 对应蓝本 `MultiSelect = false`；需要多选自行改成 `Extended`。 |
| ColumnWidth | DataGridLength | `1*`（Star） | 星号列宽即蓝本 `AutoSizeColumnsMode = Fill` 的填充语义。 |
| RowHeight | double | `32` | 行高（样式里同样设了 32）。 |
| ColumnHeaderHeight | double | `36` | 表头高（样式里同样设了 36）。 |
| RowBackground / AlternatingRowBackground | Brush | 样式设定 | 行底 `ApplicationBackground`、斑马底 `SubtleFillTertiary`；斑马行是否出现取决于原生 `AlternationCount`。 |
| AutoGenerateColumns / ItemsSource / Columns / CanUserSortColumns 等 | 继承 | 同原生 | 未做任何改动，按 `DataGrid` 语义使用。 |

### 事件

本类未声明新事件，继承原生 `DataGrid` 全部事件（`SelectionChanged`、`CellEditEnding`、`BeginningEdit`、`AutoGeneratingColumn` 等）。

### 示例

```xml
<ui:FluentDataGrid ItemsSource="{Binding Orders}"
                   AutoGenerateColumns="False"
                   IsReadOnly="True"
                   Height="220">
    <ui:FluentDataGrid.Columns>
        <DataGridTextColumn Header="Product" Binding="{Binding Product}" Width="*" />
        <DataGridTextColumn Header="Category" Binding="{Binding Category}" Width="160" />
        <DataGridTextColumn Header="Price" Binding="{Binding Price}" Width="100" />
    </ui:FluentDataGrid.Columns>
</ui:FluentDataGrid>
```

```csharp
FluentDataGrid grid = new FluentDataGrid();
grid.Height = 220;
grid.AutoGenerateColumns = false;
grid.Columns.Add(new DataGridTextColumn { Header = "Product", Binding = new Binding("Product"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
grid.Columns.Add(new DataGridTextColumn { Header = "Price", Binding = new Binding("Price"), Width = 100 });
grid.ItemsSource = orders;   // orders 为业务侧的 List<T> 或 ObservableCollection<T>
```

### 备注

- 蓝本的配色对应关系：背景 `ApplicationBackground`、网格线 `DividerStroke`、前景 `TextFillPrimary`、选中行 `SubtleFillSecondary`、斑马行 `SubtleFillTertiary`、表头 `SolidBackgroundFillSecondary` + `TextFillSecondary`、单元格左右内边距 8（`FluentDataGridCellStyle` 的 Border `Padding`）。
- 样式键：外壳 `FluentDataGridShellTemplate`、列头 `FluentDataGridColumnHeaderStyle`（排序箭头 `E70E` / `E70D`）、行 `FluentDataGridRowStyle`、单元格 `FluentDataGridCellStyle` 与只读版 `FluentDataGridReadOnlyCellStyle`（`Focusable=False`）、行头 `FluentDataGridRowHeaderStyle`。
- 只读语义直接用原生 `IsReadOnly`（表级）与列/单元格 `IsReadOnly`；编辑态视觉（输入底 `ControlFillInputActive` + 2 宽强调描边）只出现在可编辑单元格上。
- 滚动条由本库 `FluentScrollBar` 样式接管，不再需要蓝本那样的窗口子类化换肤。
- 主题切换时只做一次 `InvalidateMeasure()`，用于修正星号列宽与表头对齐。
- **行虚拟化由本库样式自己补齐**：`FluentDataGrid` 的隐式样式不 `BasedOn` 原生 `DataGrid` 样式，而 `ScrollViewer.CanContentScroll` 对 `DataGrid` 的元数据默认是 `False`——少这条 setter 就退回像素滚动，一万行首屏 21 秒、每帧 1 秒。样式里已显式设 `ScrollViewer.CanContentScroll="True"`：实测 1 万行首屏 71 ms、只建 11 行、每帧 5 ms。

## FluentGridView

Fluent 图块网格：派生 `ListBox`，面板是本库自绘的 `VirtualWrapPanel`（`VirtualizingPanel` + `IScrollInfo`，蓝本用的是整表实化的 `WrapPanel`），圆角图块（默认 88×88、间距 6、圆角 6）自动换行，滚动条、滚轮与上下/左右/Home/End 键盘导航、`EnsureVisible` 全部由原生 `Selector` 机制承担。对应蓝本的 `FluentGridView`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4`（`AddOwner`） | 外壳圆角。 |
| TileSize | Size | `88,88` | 单个图块的目标尺寸；带 coercion，宽高小于 24、NaN 与无穷一律收敛到 24（蓝本同款下限）。 |
| Spacing | double | `6.0` | 图块间距；负值、NaN 与无穷收敛为 0，上限 `MaxSpacing` = 4096（再大就会把半间距外边距加成无穷，蓝本同款上限）。`VirtualWrapPanel` 沿用 `WrapPanel` 的写法：没有间距概念，实际按半间距拆到容器四周，单元推进量则是「图块宽 + 间距」。 |
| StretchTiles | bool | `true` | 是否把整行铺满；`false` 时保持 `TileSize` 宽度。列数与单元宽算法与蓝本 `ComputeGridMetrics` 一致（DIP 即逻辑像素，不乘 Scale）。 |
| TextSelector | Func&lt;object, string&gt; | null | 图块标题取字委托；优先级高于 `DisplayMember`。 |
| IconSelector | Func&lt;object, SymbolRegular&gt; | null | 图块图标委托；返回 `SymbolRegular.Empty` 时该行收起不画。 |
| DisplayMember | string | `string.Empty` | 取字属性路径（支持点分路径，内部反射读属性）。**不走原生 `DisplayMemberPath`**，以免与自定义图块模板互斥。 |
| ValueMember | string | `string.Empty` | 取值属性路径，赋值时写穿到原生 `Selector.SelectedValuePath`；`SelectedValue` 由原生 `Selector` 提供。 |
| DataSource | object | null（getter 返回**原始赋值对象**） | 蓝本 `DataSource` 别名：普通集合转交 `ItemsSource`，DataTable / DataSet 配合 `DataMember` 反射展平；赋了值却解析不出集合时按蓝本语义抛 `InvalidOperationException`（提示 WPF 下请直接用 `ItemsSource`），赋 null 等价清空数据源、不抛。`Browsable(false)`。 |
| DataMember | string | `string.Empty`（CLR 属性） | 蓝本同名属性，本类此前未移植、现已补齐：数据源是 DataSet 时的表名，取 `Tables[name].DefaultView`；换名即按新名重解析一次 `DataSource`，解析不出集合同样抛 `InvalidOperationException`。 |
| ComputedTileWidth | double | `88.0`，只读 | 当前布局下每块图块的实际宽度，由条目容器样式消费。 |
| ComputedTileHeight | double | `88.0`，只读 | 图块实际高度。 |
| ComputedTileMargin | Thickness | `3`（即 `Spacing / 2`），只读 | 图块四周外边距。 |
| ItemsSource / SelectionMode | 继承 | 同原生 | 图块容器模板里没有 `ContentPresenter`，`ItemTemplate` 不会改变图块外观；换外观请替换 `ItemContainerStyle`（键 `FluentGridViewItemStyle`）或覆写 `FluentGridViewItem.PaintTile`。 |

`TileSize` / `Spacing` / `StretchTiles` 变化会重算度量并触发重新布局；`TextSelector` / `IconSelector` / `DisplayMember` 变化会立刻重写已生成容器的文字与图标。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectedIndexChanged | `EventHandler` | 命名对齐蓝本；`SelectedIndex` 真正变化时在 `OnSelectionChanged` 里补发（`SelectionChanged` 仍照常触发）。 |
| ItemClicked | `EventHandler<FluentGridViewItemClickEventArgs>` | 左键在图块上抬起后触发；参数含 `Index`（int，下标）与 `Item`（object，数据条目）。 |

`FluentGridViewItemClickEventArgs` 公开构造函数 `(int index, object item)`，两个属性均为公开可读、私有可写。

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| GetItemText | `string GetItemText(object item)` | 取字优先级：`TextSelector` → `DisplayMember` 路径反射 → `ToString()`；null 一律回空串。 |
| GetItemSymbol | `SymbolRegular GetItemSymbol(object item)` | 仅由 `IconSelector` 决定，未设置时返回 `SymbolRegular.Empty`。 |
| RefreshItems | `void RefreshItems()` | 对应蓝本同名方法：`Items` 自有集合用 `Items.Refresh()`；挂 `ItemsSource` 时摘除再挂回（尽量保留 `SelectedIndex`）。 |

### 示例

```xml
<ui:FluentGridView ItemsSource="{Binding Apps}"
                   DisplayMember="DisplayName"
                   TileSize="96,96"
                   Spacing="8"
                   StretchTiles="True"
                   Height="240" />
```

```csharp
FluentGridView grid = new FluentGridView();
grid.Height = 240;
grid.DataSource = apps;
grid.ItemClicked += OnTileClicked;
grid.SelectedIndexChanged += OnTileSelectedIndexChanged;

// 用委托决定标题与图标（绑定列表原地变化后记得 RefreshItems）
grid.TextSelector = new Func<object, string>(delegate (object item)
{
    return item == null ? string.Empty : item.ToString().ToUpperInvariant();
});
grid.IconSelector = new Func<object, SymbolRegular>(delegate (object item)
{
    return SymbolRegular.Apps24;
});
```

### 配套类型：FluentGridViewItem

`ListBoxItem` 派生的条目容器，宿主在 `PrepareContainerForItemOverride` 阶段写入两个属性，模板据此渲染：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| TileText | string | `string.Empty` | 图块标题文字（`Browsable(false)`）。 |
| TileSymbol | SymbolRegular | `SymbolRegular.Empty` | 图块图标符号；`Empty` 时模板收起图标行。 |

覆写点 `protected virtual void PaintTile(DrawingContext drawingContext, Rect bounds)` 对应蓝本的 `PaintTile`：默认什么都不画，绘制位于模板内容之下且不带条目下标（可用 `Content` 自行定位数据）；整体换外观更推荐替换 `ItemContainerStyle`。

### 备注

- 样式：外壳 `FluentGridViewShellTemplate`（条目滚动，`ScrollViewer.CanContentScroll="True"`——面板自绘且实现 `IScrollInfo`，滚动条量的是「几行图块」而不是像素高）、条目 `FluentGridViewItemStyle` 并另有一份隐式样式供手工写进 XAML 的容器使用。选中态为强调色 2 宽描边 + `ControlFillSecondary` 底。
- **条目已虚拟化**：面板 `VirtualWrapPanel` 只在视口上下各留一行缓冲地生成容器，容器数随视口大小而不是条目数增长。实测 460×380 视口：200/1000/2000/5000 个图块都只建 20 个容器，首屏 91~117 ms、滚动每帧 4.7~5.1 ms；860×640 视口放 3000 个图块时窗口稳定在 66~72 个容器，换行与末行不留缺口。旧版沿用蓝本的 `WrapPanel`，5000 个图块要建 5000 个容器。
- 面板的格子尺寸每轮排布都向宿主重读一次（`ComputedCellWidth` / `ComputedCellHeight` / `ComputedTileColumns`），并按面板自己的视口宽重算：控件实宽含内边距、边框与滚动条，照实宽铺会裁掉最后一列。**换用尺寸不定的条目样式时请把 `ItemsPanel` 改回 `WrapPanel`**——面板按统一的格子排布，条目高低不齐会互相覆盖。
- 度量在 `SizeChanged`、`ItemsSource` 变化、主题切换与面板排布时重算，因此初次布局前 `ComputedTileWidth` 为默认 88。
- `DataSource` 现在**原始持有**赋值对象（getter 不再回读 `ItemsSource`），并新增同名 `DataMember`；给了值却解析不出集合时抛 `InvalidOperationException`，消息点明 WPF 下请直接用 `ItemsSource`。`FluentListBox` 的同名别名更宽松，解析不出来只是空列表。
- DataTable / DataSet 的展平与 `FluentListBox` 共用 `FluentListBinding`：本库不引 `System.Data`，全程反射；`DisplayMember` 取字也先反射 CLR 属性、失败再走 `TypeDescriptor`，因此 `DataRowView` 这种动态列同样取得到。`DataSet` 不给 `DataMember` 时枚举到的是表而非行（与蓝本一致）。

## FluentTreeGrid

树形多列表格：继承 `ListView`，用 `ListView` + `GridView` 渲染，对应蓝本的 `FluentTreeGrid`（表头 + 可展开多列行 + 整行选中）。第 0 列为树列（缩进 + 箭头 + 图标 + 文字），其余列为普通文本列；扁平化算法（深度优先、只展开 `IsExpanded` 的子树、回填父指针）逐条照搬蓝本 `AppendVisible`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Columns | ObservableCollection&lt;FluentTreeGridColumn&gt; | 空集合 | 列定义（对应蓝本 `Columns`）；集合增删与列的 `Title` / `TextAlign` 变化触发 `Rebuild()`，仅 `Width` 变化时只原位同步列宽。 |
| RootNodes | ObservableCollection&lt;FluentTreeGridNode&gt; | 空集合 | 根节点集合（对应蓝本 `RootNodes`）；增删会自动挂/摘钩子并重建可见行。 |
| VisibleRows | ReadOnlyCollection&lt;FluentTreeGridRow&gt; | 只读快照视图 | 当前扁平化出的可见行（对应蓝本 `_visibleRows`），每次读取新建包装。 |
| SelectedNode | FluentTreeGridNode | null（无选中行时） | 选中节点；赋值会在可见行里按引用查找，命中则 `SelectedItem` 定位并 `ScrollIntoView`，未命中静默忽略。**父级折叠把它藏起来时仍返回原节点**（折叠不等于移除，蓝本同款），重新展开后选中行自动跟上；节点被摘出树才落回 null。`Browsable(false)`。 |
| ItemHeight | double | `30.0` | 单行高度（蓝本是常量 30，这里做成可调 DP）。 |
| CornerRadius | CornerRadius | `4`（`AddOwner`） | 外壳圆角。 |
| ItemsSource | IEnumerable | 内部占用 | 构造时指向扁平行集合 `_rows`，蓝本无对应物，请勿再赋值。 |
| View | GridView | 由 `Rebuild()` 生成 | 每次重建列时新建 `GridView` 并把 `ColumnHeaderContainerStyle` 设为 `FluentTreeGridColumnHeaderStyle`。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectedNodeChanged | `EventHandler` | 选中节点变化后触发（`OnSelectionChanged` 转发）；`Rebuild()` 内部为恢复选中而做的赋值会被抑制，不重复触发。 |
| NodeExpandedChanged | `EventHandler` | 节点 `IsExpanded` 变化并重建可见行后触发。 |

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| Rebuild | `void Rebuild()` | 重建可见行与列；重建前后按节点引用保留选中——原先选中的节点只是被父级折叠挡住时会被留着，重展开即还原，真正离开树才清掉并广播。`IsExpanded` 与节点集合变化已自动触发，原地改 `Cells` 内容后需要手工调用。 |

### 示例

```xml
<ui:FluentTreeGrid x:Name="Processes" Height="260" />
```

```csharp
FluentTreeGrid grid = new FluentTreeGrid();
grid.Height = 260;
grid.Columns.Add(new FluentTreeGridColumn("Name", 0));
grid.Columns.Add(new FluentTreeGridColumn("CPU", 90));
grid.Columns.Add(new FluentTreeGridColumn("Memory", 0) { TextAlign = HorizontalAlignment.Right });

FluentTreeGridNode root = new FluentTreeGridNode("System");
root.Icon = SymbolRegular.Folder24;
root.IsExpanded = true;
root.Nodes.Add(new FluentTreeGridNode("svchost") { Cells = { "3 %", "128 MB" } });
grid.RootNodes.Add(root);
grid.SelectedNodeChanged += OnProcessSelected;
```

### 配套类型

`FluentTreeGridColumn`（普通类，实现 `INotifyPropertyChanged`，非依赖对象）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | 列标题（`DefaultValue("")`），赋 null 归一为空串。 |
| Width | double | `0.0` | 列宽（DIP）；负值钳为 0，**0 表示填充列**，与其余填充列均分「可视宽 − 边框(4) − 定宽合计」，单列最小 20。 |
| TextAlign | HorizontalAlignment | `HorizontalAlignment.Left` | 列内文字对齐；`Center` / `Right` 换算为 `TextAlignment` 并同时作用于列头模板。 |

构造函数：`FluentTreeGridColumn()`、`FluentTreeGridColumn(string title, double width)`。

`FluentTreeGridNode`（实现 `INotifyPropertyChanged`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | 首列（树列）文字。 |
| Icon | SymbolRegular | `SymbolRegular.Empty` | 树列图标，`Empty` 表示不画。 |
| Tag | object | null | 随节点携带的业务数据。 |
| Cells | List&lt;string&gt; | 构造时创建的空列表 | 第一列之外的单元格文字；列 c 取 `Cells[c - 1]`，列 0 回退 `Text`，越界回空串。 |
| IsExpanded | bool | `false` | 展开状态；变化会自动重建可见行并触发 `NodeExpandedChanged`（蓝本需手工 `Rebuild`）。 |
| Nodes | ObservableCollection&lt;FluentTreeGridNode&gt; | 构造时创建 | 子节点集合；构造时创建的是带成环守卫的子类，把节点装进它自己或它的后代里会抛 `ArgumentException`（蓝本同名守卫），否则 `AppendVisible` 拉平会沿环递归到栈溢出。 |

构造函数：`FluentTreeGridNode()`、`FluentTreeGridNode(string text, params FluentTreeGridNode[] children)`。

`FluentTreeGridRow`（`sealed`，扁平化后的一行，是行模板的 `DataContext`）：`Node`（`FluentTreeGridNode`）、`Depth`（int，根为 0）、`Text` / `Icon` / `Tag`（直通节点）、`IsExpanded`（读写直通节点）、`HasChildren`（bool，控制箭头可见性）、`IndentMargin`（`Thickness`，`6 + Depth × 18`）、方法 `string GetCellText(int column)`（取列规则同蓝本）。

`FluentTreeGridChevron`（`Control`）：行首 14×14 的 Chevron 自绘箭头（展开 `E70D`、收起 `E76C`），`Width`/`Height` 元数据默认 14、`Focusable` 默认 false、光标 Hand；无子节点时 `MeasureOverride` 归零不占位，左键按下只切换所属行 `IsExpanded` 并吃掉事件，不改变选中。

### 备注

- 键盘语义对齐蓝本：上/下/Home/End 移动选中由原生 `Selector` 承担，右键（`Key.Right`）展开当前有子节点且未展开的行、左键收起已展开的行，叶子或未展开时不误消费。
- 样式：外壳 `FluentTreeGridShellTemplate`（表头带固定，底为不透明 `SolidBackgroundFillSecondary`，横向偏移由代码同步）、行 `FluentTreeGridRowItemStyle`（选中为 `AccentFillSecondary` 底 + 左侧 3 宽强调竖条，行底部一条 `DividerStroke`）、列头 `FluentTreeGridColumnHeaderStyle`（36 高、右侧列竖分隔）。
- 单元格内容完全由代码构造模板：树列 = 缩进 + `FluentTreeGridChevron` + `SymbolIcon` + `TextBlock`；其余列 = 带左边线的 `TextBlock`，取值走内部 `CellTextConverter`（把 `Node.Cells` 按列号换算，OneWay）。
- 选中随折叠保留：`Rebuild()` 只在选中节点**离开树**时清 `SelectedNode` 并广播 `SelectedNodeChanged`；父级折叠只是把它从可见行里藏起来，此时属性仍返回原节点、不广播（在这里发一次空选中会让宿主丢掉筛选/详情上下文），重展开后自动把 `SelectedItem` 指回那一行。
- 表头部件名为 `TreeGridHeaderScroll` / `TreeGridListScroll`，行对象在 `IsExpanded` 变化时整表重建，因此请通过 `RootNodes` / `Nodes` 集合与节点属性改数据，不要直接改 `ItemsSource`。
- **逐条 `Add` 合批重建**：`RootNodes` / `Nodes` 的纯新增会把整表重建合并到本轮派发末尾一次做完——逐条触发时 N 次插入走到 O(N²)，实测 1 万个根节点 165 秒，合批后同量级 8 毫秒。要立刻读到行的入口（`VisibleRows`、设置 `SelectedNode`、`FindRow`、模板应用）会先把挂着的重建补掉；**移除仍当场重建**，以保证「选中节点离开树」的广播不延后。

## FluentTransfer

双列表穿梭框：派生自 `Grid`，左右两个 `FluentListBox` + 中间一列 `FluentButton`，条目在源列表与目标列表之间成批往返。与 `FluentCheckedListBox` 的区别是：后者用勾选表达结果，前者用“移动”把结果直接沉淀为右列列表，读取 `TargetItems` 即得最终集合。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SourceItems | IList | `null`（getter 回落为内置空列表） | 源列条目（蓝本的 `Items`）；DP 标记 `BindsTwoWayByDefault`。赋 `IsReadOnly` 或定长集合时内部复制成可搬移的 `List<object>`，赋 null 回到内置列表。 |
| Items | IList | 转发 `SourceItems` | 蓝本 `Items` 的同名别名：读写都直接转给 `SourceItems`（蓝本的 `Items` 就是待选项那一侧，已选侧仍叫原生名 `TargetItems`）。普通 CLR 属性、`[Browsable(false)]` 且对设计器隐藏，因此不参与数据绑定与 XAML 隐式集合，那两种场合请用 `SourceItems`。 |
| TargetItems | IList | `null`（同上） | 目标列条目；行为与 `SourceItems` 相同。 |
| SourceTitle | string | `UiText.Get("Available")`：中文 `"可选项"`、其余 `"Available"` | 源列标题，绘制时自动追加 `" (数量)"`；为空串时整串为空（不显示计数）。默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」。 |
| TargetTitle | string | `UiText.Get("Selected")`：中文 `"已选项"`、其余 `"Selected"` | 目标列标题，同样带计数后缀。默认值同样按宿主 UI 文化取词。 |
| CanMultipleSelect | bool | `true` | 两侧列表是否允许 Ctrl 多选；`true` 映射为 `SelectionMode.Extended`，`false` 为 `Single`。关闭后批量移动仍可用。 |
| ShowAllButtons | bool | `true` | 是否显示两枚“全部移动”按钮；`false` 时对应按钮 `Visibility` 收起为 `Collapsed`。 |
| SelectedSourceItems | IList | 只读快照 | 源列当前选中项，按列表顺序；无选择时为空集合。 |
| SelectedTargetItems | IList | 只读快照 | 目标列当前选中项快照。 |

布局常量（`public const double`）：`TitleHeight = 24`、`ButtonColumnWidth = 44`、`ColumnGap = 8`、`EdgePadding = 8`、`ButtonHeight = 30`、`ButtonGap = 6`、`ListMinWidth = 60`、`PreferredWidth = 520`、`PreferredHeight = 260`。`MeasureOverride` 在可用尺寸无限（NaN/∞）时按 520×260 申请，否则铺满给定面积。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| Transferred | `EventHandler<FluentTransferEventArgs>` | 移动提交、出发列选择清空之后触发；无选中项时不触发，但“全部移动”即使源列为空也会触发（蓝本行为）。 |

`FluentTransferEventArgs`：`Items`（`IList`，本次移动的条目，按它们在新列表里的顺序给出）、`Direction`（`TransferDirection`）。`TransferDirection` 枚举：`Forward`（源 → 目标）、`Back`（目标 → 源）。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void MoveSelected()` | 把源列选中项移到目标列顶部；无选中时不做任何事也不触发 `Transferred`。 |
| `void MoveAll()` | 把源列全部项按顺序追加到目标列末尾。 |
| `void MoveSelectedBack()` | 把目标列选中项移到源列顶部。 |
| `void MoveAllBack()` | 把目标列全部项按顺序追加到源列末尾。 |

### 示例

```xml
<ui:FluentTransfer x:Name="FontPicker"
                   SourceTitle="Available fonts"
                   TargetTitle="Installed"
                   CanMultipleSelect="True"
                   ShowAllButtons="True"
                   Height="260" />
```

```csharp
FluentTransfer transfer = new FluentTransfer();
transfer.Height = 260;

List<string> available = new List<string>();
available.Add("Segoe UI");
available.Add("Arial");
available.Add("Consolas");
transfer.SourceItems = available;

List<string> installed = new List<string>();
installed.Add("Microsoft YaHei");
transfer.TargetItems = installed;

transfer.Transferred += OnFontsTransferred;
transfer.MoveSelected();
```

```csharp
private void OnFontsTransferred(object sender, FluentTransferEventArgs e)
{
    string side = e.Direction == TransferDirection.Forward ? "right" : "left";
    Console.WriteLine(e.Items.Count + " item(s) moved " + side);
}
```

### 备注

- `SourceItems` / `TargetItems` 是**活引用**：按钮的增删直接落在你传入的列表上，不是拷贝；移动后你的 `List<T>` 自身就被改了。
- 移动算法照搬蓝本：移动选中项时按下标**降序**摘取、逐个 `Insert(0, item)` 到对侧首位，因此一批移动后仍保持原有相对顺序；“全部移动”则按源列顺序追加到对侧末尾。
- 集合刷新策略：数据源实现 `INotifyCollectionChanged`（如 `ObservableCollection<T>`）时交给视图自行刷新，普通 `List<T>` 则通过重挂一次 `ItemsSource` 反映原地增删。
- 两侧列表是真实的 `FluentListBox`（32 DIP 行高、卡片外壳），行文字机制与列表族一致：显式 `ItemTemplate` / `ItemTemplateSelector` > `TextSelector` > `DisplayMemberPath` > `ToString()`。但本控件没有把这三个入口转发给内部列表，两个 `FluentListBox` 也不对外暴露，所以实际效果仍是按条目的 `ToString()` 取字；对外暴露的条目相关入口只有 `Items` / `SourceItems` / `TargetItems` 与两侧标题。需要按成员或委托取字、自定义每行外观时，请换用独立的列表族控件。
- 中间四枚按钮为 `ControlAppearance.Secondary` 外观的 `FluentButton`，图标依次是 `ArrowRight24`、`ArrowStepOver20`、`ArrowLeft24`、`ArrowStepBack20`，`IsTabStop = false`，键盘焦点由两个列表承担。
- 标题取色随 `IsEnabled` 在 `TextFillPrimary` / `TextFillDisabled` 间切换，主题变化时自动重取。

## FluentPagination

页码导航条：派生自 `Control` 的自绘控件，整组按钮右对齐（上一页/下一页箭头 + 页码按钮），页数超出时折成省略号，左侧可选「首项-末项 / 总数」摘要。取色全部来自主题调色板（`OnRender` 绘制），主题切换时自动重绘。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| DataCount | int | `0` | 被分页的条目总数；coercion 钳为非负；变化会重新钳位 `PageIndex` 并重绘。 |
| PageSize | int | `10` | 每页条目数；小于 1 钳为 1；变化同上。 |
| PageIndex | int | `1` | 当前页码，从 1 起（`DefaultProperty`）。赋值超范围时先回写夹好的值、第二次回调才发事件，因此调用方只会看到合法页码。 |
| MaxPageButtons | int | `5` | 页码按钮数量上限：总页数 ≤ 本值 + 2 时全部平铺，超过才折成省略号；小于 1 钳为 1。 |
| ShowSummary | bool | `true` | 是否在按钮左侧画「首项-末项 / 总数」；`DataCount` 为 0 时显示 `0-0 / 0`。 |
| PageCount | int | 只读计算属性 | `Math.Max(1, (DataCount + PageSize - 1) / PageSize)`，`Browsable(false)`、不序列化。 |

尺寸常量：`PreferredWidth = 460`、`PreferredHeight = 38`（可用空间无限时按此申请）；按钮高 30、间距 6、省略号槽宽 22、页码槽左右内边距 16、字形 12。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| PageIndexChanged | `EventHandler<FluentPaginationEventArgs>` | 页码真正变化后触发（点击、键盘或属性赋值均可）。 |

`FluentPaginationEventArgs`：`PageIndex`（int，切换后的页码，从 1 起）、`PageCount`（int，当前数据量对应的总页数）。构造函数为 internal，只能由控件产生。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void GoPrevious()` | 翻到上一页，已在首页时无效果（写 `PageIndex - 1` 后由钳位兜住）。 |
| `void GoNext()` | 翻到下一页，已在末页时无效果。 |

虚方法 `protected virtual void OnPageIndexChanged(FluentPaginationEventArgs e)` 供派生类拦截。

### 示例

```xml
<StackPanel Orientation="Horizontal">
    <ui:FluentDataGrid x:Name="RowsGrid" Height="320" Width="620" />
    <ui:FluentPagination DataCount="{Binding TotalCount}"
                         PageSize="20"
                         PageIndex="{Binding CurrentPage, Mode=TwoWay}"
                         ShowSummary="True"
                         MaxPageButtons="7"
                         Width="460"
                         Height="38" />
</StackPanel>
```

```csharp
FluentPagination pager = new FluentPagination();
pager.Width = 560;
pager.DataCount = 437;
pager.PageSize = 10;
pager.PageIndexChanged += OnPagerPageIndexChanged;

FluentPagination compact = new FluentPagination();
compact.Width = 300;
compact.ShowSummary = false;
compact.MaxPageButtons = 3;
compact.DataCount = 260;
compact.GoNext();
```

```csharp
private void OnPagerPageIndexChanged(object sender, FluentPaginationEventArgs e)
{
    FluentPagination pager = (FluentPagination)sender;
    int first = (e.PageIndex - 1) * pager.PageSize;
    Console.WriteLine("page " + e.PageIndex + " of " + e.PageCount);
    LoadRows(first, pager.PageSize);
}
```

### 备注

- 控件只决定“当前在第几页”，数据切片要自己在 `PageIndexChanged` 里完成。
- 折叠规则：总页数 ≤ `MaxPageButtons + 2` 时全部页码直接铺开；否则显示第 1 页、省略号、以当前页为中心的 `MaxPageButtons − 2` 滑动窗口、省略号、末页。省略号是占位符，不可点击。
- 按钮组整体右对齐；摘要画在按钮组左侧剩余空间里（与第一颗按钮留 12 DIP），放不下时直接裁切而非省略号，因此默认参数下建议宽度不小于 560，否则「1-10 / 437」会被截断。
- 首页时上一页箭头、末页时下一页箭头自动置灰且不响应点击；当前页按钮为强调色实心块 + `SemiBold` 文本。
- 键盘：获得焦点后 Left/Right 翻上/下一页，Home/End 跳首/末页；只有用键盘移动焦点后（`OnKeyDown` 置位）才绘制外围焦点环。鼠标点击要求在同一颗按钮上按下并抬起才生效。
- 焦点框只有自绘这一圈：构造时把 `FocusVisualStyle` 写成本地 `null`，本地值优先级高于样式触发器，因此宿主样式或后续主题样式都塞不进框架默认的虚线 adorner——鼠标点选（内部会 `Focus()`）之后不会留下任何边框，Tab 进来才有一圈。

## FluentPropertyGrid

反射驱动的属性编辑网格：派生自 `Control`，把任意对象挂到 `SelectedObject` 后即按 `TypeDescriptor.GetProperties` 生成行表——分类头（折叠三角 + 计数）与「名 / 值」两列属性行，顶部工具条（分组 / 平铺切换 + 刷新），底部说明区显示「分类 | 显示名」与 `DescriptionAttribute`，写回直接落在对象属性上。对应蓝本的 `FluentPropertyGrid`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedObject | object | `null` | 被列出并编辑公开属性的目标实例（`DefaultProperty`）。换对象会取消编辑、清空选中并重建行表。 |
| SortMode | FluentPropertyGridSortMode | `Categorized` | `Categorized` 按 `CategoryAttribute` 分组（分类名有序、组内按显示名排序，分类头可折叠）；`Alphabetical` 不分组、按显示名平铺（`OrdinalIgnoreCase` 比较）。 |
| ShowToolbar | bool | `true` | 是否显示顶部工具条带（高 26）。 |
| ShowHelp | bool | `true` | 是否显示底部说明区（高 44）。 |
| IsReadOnly | bool | `false` | 整表只读，叠加在每个属性自身的只读状态之上；变化时先取消编辑再刷新各行只读态。 |
| SplitterPercent | int | `42` | 名字列占控件宽度的百分比，coercion 钳在 `MinSplitterPercent`(20) 到 `MaxSplitterPercent`(80) 之间；拖动 `PART_Splitter` 会实时改写它，可双向绑定记住比例。 |
| LabelPixelWidth | double | 只读，初值 `MinimumLabelWidth`(70) | 名字列当前像素宽 = `Math.Max(70, round(ActualWidth × SplitterPercent / 100))`，行模板与分隔条据此对齐两列。 |
| HelpTitle / HelpDescription | string | `string.Empty` | 只读，供模板绑定：选中属性的「分类 \| 显示名」与描述文字；未选中属性行时为空。 |
| RowCount | int | 只读 | 当前可见行数（含分类头行）。 |
| SelectedProperty | string | 只读，未选中为空串 | 选中属性的显示名（`DisplayName`）。 |
| DataContext | object | `null` | 继承自 `FrameworkElement`。本控件不暴露 `ItemsSource`：行表由内部 `ObservableCollection<FluentPropertyGridRow>` 生成并交给模板里的 `PART_Items`，`SelectedObject` 是唯一数据入口。 |

枚举 `FluentPropertyGridSortMode`：`Categorized`、`Alphabetical`。

常量（`public const`）：`ToolbarHeight = 26`、`HeaderRowHeight = 24`、`PropertyRowHeight = 23`、`HelpHeight = 44`、`MinimumLabelWidth = 70`、`MinSplitterPercent = 20`、`MaxSplitterPercent = 80`；模板部件名 `PartItems = "PART_Items"`、`PartScroll = "PART_Scroll"`、`PartSplitter = "PART_Splitter"`、`PartCategorizedButton`、`PartAlphabeticalButton`、`PartReloadButton`、`PartEditorHost = "PART_EditorHost"`。样式另设 `MinHeight = 120`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| PropertyChanged | `EventHandler<FluentPropertyGridValueChangedEventArgs>` | 某个属性被成功写入后触发（`DefaultEvent`）。与 `System.ComponentModel.PropertyChanged` 同名，外部订阅时注意全限定。 |

`FluentPropertyGridValueChangedEventArgs`：`PropertyName`（string，被写入属性的显示名 `DisplayName`）、`OldValue`（object，写入前的旧值）、`NewValue`（object，写入成功的新值）。

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| Reload | `void Reload()` | 从对象重新读取全部值，保留分组折叠与选中（先提交并结束编辑，再重建行表）。 |
| ExpandAll | `void ExpandAll()` | 清空折叠集合并重建；平铺模式下折叠集合照旧维护但不可见。 |
| CollapseAll | `void CollapseAll()` | 把当前所有分类头加入折叠集合并重建。 |
| SelectProperty | `bool SelectProperty(string name)` | 按显示名或 CLR 成员名（大小写不敏感）选中一个属性并滚动到可见；找到返回 true。 |

### 示例

```xml
<ui:FluentPropertyGrid SelectedObject="{Binding Options}"
                       SortMode="Categorized"
                       ShowToolbar="True"
                       ShowHelp="True"
                       IsReadOnly="False"
                       SplitterPercent="{Binding LabelRatio, Mode=TwoWay}"
                       MinHeight="320" />
```

```csharp
public sealed class EditorOptions
{
    [Category("General"), DisplayName("Auto save"), Description("按间隔自动保存草稿。")]
    public bool AutoSave { get; set; }

    [Browsable(false)]
    public string InternalKey { get; set; }

    [Category("General"), Description("保存前的格式化方式。")]
    public FormatKind Format { get; set; }

    [ReadOnly(true), Category("Advanced")]
    public string ProductName { get; set; }
}
```

```csharp
FluentPropertyGrid grid = new FluentPropertyGrid();
grid.SelectedObject = new EditorOptions();
grid.SortMode = FluentPropertyGridSortMode.Categorized;
grid.PropertyChanged += OnGridPropertyChanged;

if (!grid.SelectProperty("Auto save"))
{
    Console.WriteLine("property not found");
}
```

```csharp
private void OnGridPropertyChanged(object sender, FluentPropertyGridValueChangedEventArgs e)
{
    Console.WriteLine(e.PropertyName + ": " + e.OldValue + " -> " + e.NewValue);
}
```

### 配套类型：FluentPropertyGridRow

控件内部生成的行模型（`sealed`，实现 `INotifyPropertyChanged`，`ToolboxItem(false)`），一行要么是分类头要么是属性行，是行 `DataTemplate` 的 `DataContext`：

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| IsHeader | bool，只读 | 是否分类头行（描述符为 null 即为头）。 |
| Title | string，只读 | 分类名（属性行用作所属分类）。 |
| Descriptor | PropertyDescriptor，只读 | 属性描述符，反射读写都走它；分类头行为 null。 |
| DisplayName / CategoryName / DescriptionText | string，只读 | 分别取自描述符的显示名、分类、说明。 |
| ValueText | string | 值列文字；读取失败为 `{not available}`、null 为 `(null)`、数组为「N item(s)」、其余走类型转换器的不变文化字符串。setter 为 internal。 |
| IsNonDefault | bool | 当前值是否偏离默认（`ShouldSerializeValue`），命中时名字加粗。 |
| IsReadOnlyRow | bool | 本行是否不可编辑（属性自身 `ReadOnly` 或整表 `IsReadOnly`）。 |
| IsSelected / IsEditing / IsExpanded | bool | 选中带、编辑态（切换值文字与编辑器可见性）、分类头展开态（内部为 `_collapsed` 集合取反）。 |
| ItemCount / CountText | int / string | 分类内属性条数与形如 `(3)` 的计数文字（蓝本未画计数，本库补齐）。 |
| ChevronGlyph | string，只读 | 折叠三角字形：展开 `ChevronDown24`、收起 `ChevronRight24`。 |

### 编辑器与提交链

- 行内编辑器按属性类型自动选择（`CreateEditor`）：`bool` → `FluentCheckBox`、枚举 → `FluentComboBox`（项为 `Enum.GetNames`）、`DateTime` → `FluentDatePicker`、`TimeSpan` → `FluentTimePicker`、数值类型（`int` / `long` / `short` / `byte` / `uint` / `ulong` / `ushort` / `sbyte` / `double` / `float` / `decimal`）→ `FluentNumberBox`、其余可用 `string` 转换的类型 → `FluentTextBox`；都不匹配时不产生编辑器（该行不可内联编辑）。编辑器高度压到 `Math.Max(18, PropertyRowHeight - 2)`。
- 值先灌进编辑器（`LoadEditor`）再挂提交事件，避免赋值被当成一次编辑。提交入口：勾选/下拉选择即提交（走 `Dispatcher` 派发），文本类 Enter 提交、Esc 取消，失焦提交；下拉或选取器浮层展开中（`IsDropDownOpen`）失焦不提交。
- 写值链路：先取旧值再 `SetValue`；文本或数值解析失败时保留编辑器、全选重试并闪红描边（`SystemFillCritical`，1200 毫秒后还原）；setter 抛异常不崩溃、保留旧值并同样闪红，返回失败让编辑器留在原地。成功后刷新该行文字与加粗态、更新说明区并抛 `PropertyChanged`。
- 行命中语义（`OnPreviewMouseLeftButtonDown`）：点到工具条按钮或分隔条直接交回控件；分类头行点击切换折叠；属性行按 `LabelPixelWidth` 判定名/值列，值列开编辑器，名字列点 `bool` 行则直接取反（写入失败时改为打开编辑器以便给出可见反馈）。
- 键盘：Up/Down 移动选中（并 `BringIntoView`）、Left 折叠所选行所属分类、Right 展开所选分类、Enter / F2 进入编辑、Space 折叠分类或取反 bool、Esc 取消编辑。
- 分组切换或重建后按“选中的属性描述符”恢复选中（蓝本按行号恢复，分组折叠后行号会漂移）；滚动由 `FluentScrollViewer` 承担，两列分隔条是覆盖在行上的 `GridSplitter`。

### 备注

- 样式集中在 `Themes/Controls/FluentProperty.xaml`：工具条图标按钮 `FluentPropertyGridToolToggleStyle` / `FluentPropertyGridToolButtonStyle`、分隔条 `FluentPropertyGridSplitterStyle`、行模板 `FluentPropertyGridRowTemplate`。三枚工具按钮的字形由代码写入（`AppsListDetail24`、`TextSortAscending24`、`ArrowClockwise24`），分别对应分组、平铺与刷新。
- 过滤规则完全来自反射元数据：`BrowsableAttribute(false)`（`IsBrowsable`）的属性不进入行表，`CategoryAttribute` 决定分组，`DisplayNameAttribute` / `DescriptionAttribute` 决定显示名与说明区文字，`ReadOnlyAttribute` 决定该行禁编辑并置灰。
- 禁用整块控件时模板把外壳透明度降到 0.5。
- 值列文字与编辑器互斥：`IsEditing` 为真时隐藏值文字、显示 `PART_EditorHost`，编辑器由代码挂进该宿主。

## FluentTimeline

竖向时间线（蓝本 `WinformUi` 无对应控件，属本库补充）：审批流、操作日志、物流轨迹这类「按时间排列的若干事件」。派生自 `System.Windows.Controls.ItemsControl`，条目容器是同文件的 `FluentTimelineItem`（派生 `ContentControl`）；两者样式都在 `Themes/Controls/FluentMisc.xaml`，与本章列表族分属不同字典。

### FluentTimeline 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ColumnGap | double | 12（`FluentTimelineItem.DefaultColumnGap`） | 所有条目的节点列与内容列横向间距，逐条下发给未自定间距的条目；NaN 与负数收 0，超过 `FluentTimelineItem.MaxColumnGap`（512）夹到 512。标识符 `ColumnGapProperty`。 |
| ShowConnector | boolean | true | 是否画竖向连接线；关掉后每条只剩自己的节点，同样逐条下发同名属性。标识符 `ShowConnectorProperty`。 |

继承自 `ItemsControl` 的 `Items` / `ItemsSource` / `ItemContainerStyle` / `DisplayMemberPath` / `ItemTemplate` 照常可用。容器规则：`IsItemItsOwnContainerOverride` 认 `FluentTimelineItem`——直接把条目写进 `Items` 就原样使用，塞普通对象则被包成一条、对象本身进 `Content`（此时不会把 `Content` 指回条目自己，避免逻辑树无限嵌套）。`OnItemsChanged` 后重发末尾标记。

### FluentTimelineItem 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Header | string | `string.Empty` | 条目的主标题（如「部门经理审批通过」），取 `BodyLargeFontSize` + `SemiBold`；空串时该行收起。标识符 `HeaderProperty`。 |
| Label | string | `string.Empty` | 时刻或阶段短标签，小字画在标题上方（`CaptionFontSize` + `TextFillTertiaryBrush`）；空串时该行收起。标识符 `LabelProperty`。 |
| Description | string | `string.Empty` | 说明正文，自动换行，`TextFillSecondaryBrush`；空串时该行收起。标识符 `DescriptionProperty`。 |
| Icon | object | null | 节点里的图标（`SymbolIcon` 或任意可视元素），走统一的图标宿主样式；为空时节点只是圆点。标识符 `IconProperty`。 |
| State | FluentTimelineState | `FluentTimelineState.Default` | 节点状态，决定取色，见下表。标识符 `StateProperty`（`AffectsRender`）。 |
| IsLast | boolean | false | 是否为最后一条：为真时不再往下画竖线。由 `FluentTimeline` 维护，一般无需手写。标识符 `IsLastProperty`。 |
| ShowConnector | boolean | true | 本条目下方是否画连接线；父级的同名开关会下发覆盖它。标识符 `ShowConnectorProperty`。 |
| ColumnGap | double | 12 | 本条目的节点列与内容列间距，钳制在 0 到 512；父级未覆盖时生效。标识符 `ColumnGapProperty`。 |
| NodeSize | double | 14（`DefaultNodeSize`） | 节点圆点直径（DIP），钳制在 6 到 `MaxNodeSize`（64）；NaN 退回默认值。标识符 `NodeSizeProperty`。 |
| Content | object | null | XAML 内容属性（`[ContentProperty("Content")]`）：放附件、审批人等自定义内容，画在说明下方（上缘 6）；为 null 时该行收起。 |
| Padding | Thickness | `0,0,0,16` | 继承自 `Control`：条目间距只作用在内容列上，连接线照样穿过这段空隙，所以拉开间距不会把线扯断。 |

公开常量（`FluentTimelineItem`）：`DefaultNodeSize` = 14、`MaxNodeSize` = 64、`DefaultColumnGap` = 12、`MaxColumnGap` = 512。

枚举 `FluentTimelineState`：

| 成员 | 含义 | 节点取色 |
| --- | --- | --- |
| Default | 中性事件 | `ControlFillTertiaryBrush` 灰点 |
| Current | 进行中的一步 | `AccentFillDefaultBrush` + 3 DIP `AccentFillSecondaryBrush` 光环 |
| Done | 已完成 | `SystemFillSuccessBrush` 绿点 |
| Failed | 失败 / 被驳回 | `SystemFillCriticalBrush` 红点 |

### 示例

```xml
<ui:FluentTimeline ColumnGap="14">
    <ui:FluentTimelineItem Label="2026-12-15 09:12"
                           Header="提交申请"
                           Description="张三 在「请假申请」表单提交"
                           State="Done" />
    <ui:FluentTimelineItem Label="2026-12-16 14:40"
                           Header="部门经理审批通过"
                           State="Done" />
    <ui:FluentTimelineItem Label="2026-12-17 09:30"
                           Header="人事复核中"
                           State="Current">
        <ui:FluentButton Content="催办" Appearance="Secondary" />
    </ui:FluentTimelineItem>
    <ui:FluentTimelineItem Header="归档" Description="等待上一步完成" />
</ui:FluentTimeline>

<!-- 数据驱动：普通对象塞进 Items，字段用 ItemContainerStyle 绑 -->
<ui:FluentTimeline ItemsSource="{Binding Trace}" ShowConnector="True">
    <ui:FluentTimeline.ItemContainerStyle>
        <Style TargetType="{x:Type ui:FluentTimelineItem}">
            <Setter Property="Label" Value="{Binding OccurredAt, StringFormat=HH:mm}" />
            <Setter Property="Header" Value="{Binding NodeName}" />
            <Setter Property="Description" Value="{Binding Comment}" />
            <Setter Property="State" Value="{Binding State}" />
        </Style>
    </ui:FluentTimeline.ItemContainerStyle>
</ui:FluentTimeline>
```

```csharp
var timeline = new FluentTimeline { ColumnGap = 14 };
timeline.Items.Add(new FluentTimelineItem
{
    Label = "2026-12-15 09:12",
    Header = "提交申请",
    Description = "张三 在「请假申请」表单提交",
    State = FluentTimelineState.Done
});
timeline.Items.Add(new FluentTimelineItem
{
    Header = "人事复核中",
    State = FluentTimelineState.Current,
    Icon = new SymbolIcon { Symbol = SymbolRegular.Clock24 },
    Content = new FluentButton { Content = "催办" }
});

// 末条标记由控件自己维护：运行时追加新条目，上一条的竖线会自动接上
timeline.Items.Add(new FluentTimelineItem { Header = "归档" });
panel.Children.Add(timeline);
```

### 备注

- 条目模板是三列 `Grid`：节点列（宽 = `NodeSize`）+ 间距列（宽 = `ColumnGap` 的占位元素）+ 内容列（`*`）。节点列内部再分两行，第一行节点胶囊、第二行连接线（宽 2 DIP、上缘 2 与节点略微脱开、`DividerStrokeDefaultBrush`、垂直拉伸）。
- 连接线铺到条目底边，因此相邻条目的线段首尾相接、中间不断；`IsLast` 或 `ShowConnector = false` 时该段收起。
- 父级下发只覆盖「宿主没手写」的条目：判据是属性上没有本地值，或当前值正好等于上一轮推下去的值（内部字段 `PushedGap` / `PushedConnector` 记账，不进公开 API）。所以条目上显式写的 `ColumnGap` / `ShowConnector` 会保留，而父级第二次改开关仍能传下去。
- 节点是 `CornerRadius="1000"` 的胶囊（由 WPF 夹成正圆），`Icon` 用库内统一的图标宿主样式承载，因此 `SymbolIcon`、图片、任意可视元素都能放。
- 取色与字号全部来自主题令牌（`DynamicResource`）：正文默认 `BodyFontSize` + `TextFillPrimaryBrush`，标题 `BodyLargeFontSize`，时刻 `CaptionFontSize`；切浅 / 深色立即生效。
- 条目 `Focusable = false`、`HorizontalContentAlignment = Left`，`FluentTimeline` 本身也不取焦点，`ItemsPanel` 是竖向 `StackPanel`，整块按内容自然高度撑开——条目多、区域有限时请自己套 `FluentScrollViewer`。
- 禁用单个条目时整块降到 45% 不透明度（模板触发器），连接线一并变淡。
- 与 `FluentStepBar` 的分工：步骤条强调「共几步、走到第几步」，序列固定且通常不带时间；时间线强调「每步何时发生、谁做的、结论如何」，条数与间隔都不规则。

## FluentLogView

结构化日志视图（蓝本 `WinformUi` 无对应控件，属本库补充）：一行一条 `FluentLogEntry`，列顺序固定为「行号（可选）+ 时间戳 + 级别胶囊 + 来源 + 消息」，配级别筛选芯片、关键字搜索、跟随底部、未读浮标、超限裁剪、复制与导出。源码 `Controls/Data/FluentLogView.cs`（配套的 `FluentLogEntry.cs` / `FluentLogSurface.cs` / `FluentLogPipeline.cs` 同目录），样式在 `Themes/Controls/FluentLog.xaml`，`[ToolboxItem(true)]`、`[DefaultProperty("Entries")]`、`[DefaultEvent("EntryActivated")]`。

**它不派生 `ItemsControl`**：`FluentLogView : System.Windows.Controls.Control`，行面是内部件 `LogRowSurface`（`FrameworkElement` 派生，只画视口带内的那几十行），塞在 `FluentScrollViewer` 的内容位上。日志控件的常态是几千到几十万条常驻，逐条建元素单元会把内存与虚拟化成本全压在 WPF 上，而行本身只需要「等高 + 四段文本」，因此行号、悬停、选中、拖选、键盘导航全部由控件自绘自管。公开类型共 8 个：`FluentLogView`、`FluentLogEntry`、`FluentLogLevel`、`FluentLogLevels`、`FluentLogSearchFields`、`FluentLogExportFormat`、`FluentLogEntryEventArgs` / `FluentLogEntryEventHandler`、`FluentLogTrimmedEventArgs`，加上两个数据管道 `FluentLogTraceListener` 与 `FluentLogWriter`。

### FluentLogView 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Entries | IEnumerable | null | 条目来源（`FluentLogEntry` 序列）。赋一次性快照就整表重算；绑可变集合同时订 `INotifyCollectionChanged`，宿主往集合里加条目会自动上屏。标识符 `EntriesProperty`。 |
| VisibleLevels | FluentLogLevels | `FluentLogLevels.All` | 级别筛选位掩码，与工具条芯片互为双向：代码改它，芯片跟着亮灭；点芯片，它也跟着变。标识符 `VisibleLevelsProperty`。 |
| SearchText | string | `string.Empty` | 搜索关键字，忽略大小写；空串等于不过滤。标识符 `SearchTextProperty`。 |
| SearchIn | FluentLogSearchFields | `FluentLogSearchFields.All` | 关键字匹配哪些字段（消息 / 来源 / 两者）。标识符 `SearchInProperty`。 |
| IsAutoScroll | boolean | true | 是否跟随最新一条。**双向绑定默认开启**：用户向上翻阅时控件自己把它置 `false`，滚回底部或点未读浮标时又置回 `true`。标识符 `IsAutoScrollProperty`。 |
| MaxEntries | int | 5000 | 常驻条目上限，超出从最旧一头裁剪；0 与负数强制为 1。标识符 `MaxEntriesProperty`。 |
| RowHeight | double | 24（`FluentLogView.DefaultRowHeight`） | 行高（DIP），钳制在 14 到 64；NaN / 无穷退回默认值。等高是虚拟化的前提，别指望单行自适应。标识符 `RowHeightProperty`。 |
| CornerRadius | CornerRadius | 4（`new CornerRadius(4)`） | 控件自身的圆角裁切值，交给模板画背景与描边。标识符 `CornerRadiusProperty`。 |
| ShowLevelBadge | boolean | true | 是否画级别胶囊（TRC / DBG / INF / WRN / ERR / FTL）。标识符 `ShowLevelBadgeProperty`。 |
| ShowTimestamp | boolean | true | 是否画时间戳列。标识符 `ShowTimestampProperty`。 |
| TimestampFormat | string | `"HH:mm:ss.fff"` | 时间戳格式串，按 `CultureInfo.CurrentCulture` 出文；空串回落到这个默认值。标识符 `TimestampFormatProperty`。 |
| ShowSource | boolean | true | 是否画来源列（条目 `Source` 为空串时该行不留空洞）。标识符 `ShowSourceProperty`。 |
| SourceColumnWidth | double | 120 | 来源列宽（DIP），钳制在 0 到 4096；非有限值与负数收 0。标识符 `SourceColumnWidthProperty`。 |
| ShowRowNumbers | boolean | false | 是否画行号。行号按「已裁剪条数 + 常驻序号」计，裁剪之后仍与真实日志序号对齐。标识符 `ShowRowNumbersProperty`。 |
| Monospace | boolean | true | 消息列用等宽字体（`FluentPainting.Mono`）；行号与时间戳本来就走等宽。标识符 `MonospaceProperty`。 |
| ColorizeMessage | boolean | true | 消息正文按级别着色（关掉则统一 `TextFillPrimaryBrush`，只有胶囊保留颜色）。标识符 `ColorizeMessageProperty`。 |
| AlternatingRows | boolean | false | 隔行淡底 `ControlAltFillTertiaryBrush`。默认不开：级别着色已经足够分行。标识符 `AlternatingRowsProperty`。 |
| ShowToolbar | boolean | true | 是否显示工具条（芯片 + 搜索 + 跟随 / 复制 / 清空 + 状态串）。模板没挂 `PART_Toolbar` 时这项无效。标识符 `ShowToolbarProperty`。 |
| EmptyMessage | string | `string.Empty` | 空态提示文字，缺省取 `UiText` 键 `LogEmpty`（`暂无日志` / `No log entries`）。标识符 `EmptyMessageProperty`。 |

### 只读状态

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| VisibleCount | int | 当前筛出的行数（`VisibleCountProperty`，只读依赖属性）。 |
| TotalCount | int | 常驻条目总数，不受筛选影响（`TotalCountProperty`）。 |
| UnreadCount | int | 视口离开底部之后新到的条数（`UnreadCountProperty`）；点未读浮标或 `ScrollToEnd()` 归零。 |
| TrimmedCount | int | 因超出 `MaxEntries` 被丢弃的累计条数（`TrimmedCountProperty`）。 |
| SelectedIndex | int | 单选时那一行的下标（按显示行计），多选或没选是 -1（`SelectedIndexProperty`）。 |
| SelectedItem | FluentLogEntry | `SelectedIndex` 对应的条目（`SelectedItemProperty`）。 |
| SelectedIndexes | IList&lt;int&gt; | 当前选中的行下标副本（可见行序），每次取都是新列表，改它不影响控件。 |
| VisibleEntries | IList&lt;FluentLogEntry&gt; | 当前显示条目的引用列表，与绘制行序一致。 |
| SelectedEntries | IList&lt;FluentLogEntry&gt; | 选中的条目列表。 |

### 枚举

`FluentLogLevel`——级别序号与 Serilog / NLog 的默认级别名对齐，本库不依赖任何日志框架，只借语义做取色与标签映射：

| 成员 | 胶囊 / 导出短标 | 文字取色 | 胶囊底色 |
| --- | --- | --- | --- |
| Trace | TRC | `TextFillDisabledBrush` | `SubtleFillTertiaryBrush` |
| Debug | DBG | `TextFillTertiaryBrush` | `SubtleFillTertiaryBrush` |
| Info | INF | `SystemAccentColorPrimaryBrush` | `SystemFillAttentionBackgroundBrush` |
| Warn | WRN | `SystemFillCautionBrush` | `SystemFillCautionBackgroundBrush` |
| Error | ERR | `SystemFillCriticalBrush` | `SystemFillCriticalBackgroundBrush` |
| Fatal | FTL | `SystemFillCriticalBrush` + 半粗字重 | `SystemFillCriticalBackgroundBrush` |

`FluentLogLevels`（`[Flags]`，位值 = `1 << (int)FluentLogLevel`）：

| 成员 | 值 | 用途 |
| --- | --- | --- |
| None | 0 | 全隐（状态条会显示 `0 / N 条`，用于暂停刷屏） |
| Trace / Debug / Info / Warn / Error / Fatal | 1 / 2 / 4 / 8 / 16 / 32 | 单级开关，对应六枚芯片 |
| DebugAndUp | Debug \| Info \| Warn \| Error \| Fatal | 日常开发档 |
| InfoAndUp | Info \| Warn \| Error \| Fatal | 生产默认档 |
| WarnAndUp | Warn \| Error \| Fatal | 只看可疑 |
| ErrorsOnly | Error \| Fatal | 只看错 |
| All | 全部六位 | 默认值 |

`FluentLogSearchFields`（`[Flags]`）：`Message` = 1、`Source` = 2、`All` = 3——决定关键字命中消息正文、来源名还是两者。

`FluentLogExportFormat`：`PlainText`（一行一条 `HH:mm:ss.fff [INFO] 来源: 消息`，异常类型挂在行尾 `⟵ 类型名`、全文另起一行）与 `Csv`（表头 `timestamp,level,source,message,exception`，逗号与引号按 RFC 4180 转义）。

### FluentLogEntry

不可变条目（`sealed`），三个构造函数：`(level, message)`、`(level, message, source)`、`(level, message, source, exception, timestamp)`——最后那个留给宿主自己灌时间戳（比如从文件重读历史日志）。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| Level | FluentLogLevel | 级别。 |
| Message | string | 消息正文，恒非 null（缺文本时是空串）。 |
| Source | string | 来源，恒非 null（缺来源时是空串）。 |
| Exception | Exception | 关联异常，没有则 null；行内只显示类型名，全文在悬停提示与导出里。 |
| ExceptionText | string | 异常的 `ToString()`；无异常时是空串。 |
| Timestamp | DateTime | 条目时间戳（本地时间，除非宿主传入别的值）。 |

方法：`TimestampText(string format)` / `TimestampText(string format, CultureInfo culture)` 取时间戳文本；`ToString()` 给出与纯文本导出一致的 `HH:mm:ss.fff [INFO] 来源: 消息`。消息里的换行、回车、制表符在绘制与导出前统一压成空格，一行不会被一条堆栈撑破。

### 方法

| 方法 | 说明 |
| --- | --- |
| `Trace / Debug / Info / Warn / Error / Fatal(string message, string source = null, Exception exception = null)` | 六个级别的快捷追加，时间戳取当前本地时间。 |
| `Append(FluentLogLevel level, string message, string source = null, Exception exception = null)` | 带级别的快捷追加。 |
| `Append(FluentLogEntry entry)` | 追加现成条目。非 UI 线程调用会自动转投 UI 线程，后台刷日志不必自己 marshal；`entry` 为 null 忽略。 |
| `AppendRange(IEnumerable entries)` | 批量追加，一次重算，适合启动时整段灌历史日志。 |
| `Clear()` | 清空。`Entries` 绑的是宿主自己的可变集合时，集合里的条目一并清掉（否则下次重算又全回来）。 |
| `CountFor(FluentLogLevel level)` | 常驻条目里某级别的条数（不受筛选影响）。 |
| `EntryAt(int rowIndex)` | 取某一行的条目，越界返回 null；下标按显示行。 |
| `GetVisibleText()` / `GetSelectedText()` | 可见行 / 选中行拼成的多行文本，与 `ExportTo` 的纯文本同口径。 |
| `CopySelectedToClipboard()` / `CopyVisibleToClipboard()` | 复制选中行 / 当前筛出的全部行；没选中时前者什么都不做。 |
| `ExportTo(string path)` / `ExportTo(string path, FluentLogExportFormat format)` | 导出当前筛出的行（UTF-8 带签名，Excel 双击能认中文），返回写出行数。 |
| `ScrollToEnd()` | 滚到最新一行，顺带清 `UnreadCount` 并收起浮标，接回跟随。 |
| `BringEntryIntoView(FluentLogEntry entry)` | 把某条日志滚进视口并选中；条目被筛掉或不在视图内则不动，返回是否命中。 |
| `SelectAllVisible()` / `ClearSelection()` | 全选可见行 / 取消全部选中。 |
| `ResetFilter()` | 回到「全部级别 + 无关键字」。 |
| `CreateTraceListener(FluentLogLevel level = Debug, string source = null)` | 拿一个把 `Trace` / `Debug` 写入转成条目的监听器（见下）。 |
| `CreateTextWriter(FluentLogLevel level = Info, string source = null)` | 拿一个能当 `TextWriter` 用的写入目标（见下）。 |

### 事件

| 事件 | 委托 | 触发时机 |
| --- | --- | --- |
| `SelectionChanged` | `RoutedEventHandler` | 选中集合变化（拖选过程中连续触发，按发布去重）。 |
| `EntryAdded` | `FluentLogEntryEventHandler` | 一条日志进视图（含被筛掉的）。 |
| `EntryActivated` | `FluentLogEntryEventHandler` | 双击某行或焦点行按回车；`EntryAdded` 与 `EntryActivated` 都用 `FluentLogEntryEventArgs`，`Entry` 为 null 表示没有可指对象。 |
| `EntriesTrimmed` | `EventHandler<FluentLogTrimmedEventArgs>` | 超限裁剪掉旧日志；`TrimmedCount` 是本次移除数，累计值看 `TrimmedCount` 属性。 |

### 数据接入

三层，全部零外部依赖（本库不引 `Microsoft.Extensions.Logging`，避免为了桥接污染 7 个 TFM 的依赖树）：

一、**直接调用与集合绑定**。代码里写 `log.Info("启动完成", "Boot")`；或把宿主自己的 `ObservableCollection<FluentLogEntry>` 交给 `Entries`，之后加条目自动上屏、删条目自动消失。`Append` 跨线程安全（内部转投调度器）。

二、**`FluentLogTraceListener : System.Diagnostics.TraceListener`**。构造 `new FluentLogTraceListener(view, FluentLogLevel.Debug, "Trace")` 塞进 `Trace.Listeners`，之后 `Trace.WriteLine("...")` 直接成条目。**用弱引用持视图**：控件被回收后监听器不再产出（`IsAttached` 变 `false`），忘了摘也不会把已关闭的窗口钉在内存上——但仍建议用完摘掉。`AutoDetectLevel = true` 时按行首关键字改判级别并把它从正文剥掉：先认 `[INFO]` / `[WARN]` 这种方括号标签，再认裸单词后跟 `:` / `-` / `|` / 空格的分隔形式（`ERROR: 连接超时`）。关键字表大小写不敏感：`TRACE` / `VRB` / `VERBOSE`、`DBG` / `DEBUG` / `DIAG`、`INF` / `INFO` / `INFORMATION` / `NOTICE`、`WRN` / `WARN` / `WARNING`、`ERR` / `ERROR` / `EXCEPTION`、`FTL` / `FATAL` / `CRIT` / `CRITICAL`。没有换行的 `Write` 先攒着，`WriteLine` / `Flush` / `Dispose` 才成条；一批文本里已含的换行会逐行拆成多条。

三、**`FluentLogWriter : System.IO.TextWriter`**。`Console.SetOut(view.CreateTextWriter(FluentLogLevel.Info, "Console"))` 即可把 `Console.Write` 的输人流式灌进视图，同样按换行拆条、弱引用持视图（`IsAttached`）、跨线程自动转投。与监听器不同的是它的 `Level` / `Source` / `AutoDetectLevel` 都是可写属性，运行中可改判级别与来源列文字；`Encoding` 报 `UTF8`、`FormatProvider` 报当前文化，只为满足 `TextWriter` 契约，本写入目标只在内存里攒文本。

### 示例

```xml
<ui:FluentLogView x:Name="LogView"
                  Height="360"
                  MaxEntries="20000"
                  VisibleLevels="InfoAndUp"
                  ShowRowNumbers="True"
                  AlternatingRows="True"
                  EntryActivated="OnLogEntryActivated" />
```

```csharp
// 一、直接写
LogView.Info("已连接服务器", "Net");
LogView.Warn("证书 30 天后到期", "Net");
LogView.Error("提交订单失败", "Order", new ApplicationException("库存不足"));

// 二、绑宿主自己的集合
var buffer = new ObservableCollection<FluentLogEntry>();
LogView.Entries = buffer;
buffer.Add(new FluentLogEntry(FluentLogLevel.Debug, "队列长度 " + queue.Count, "SyncJob"));

// 三、接管 Trace 与 Console.Out
var trace = LogView.CreateTraceListener(FluentLogLevel.Debug, "Trace");
trace.AutoDetectLevel = true;
System.Diagnostics.Trace.Listeners.Add(trace);
Console.SetOut(LogView.CreateTextWriter(FluentLogLevel.Info, "Console"));

// 四、取数据而不是取像素
string text = LogView.GetVisibleText();
int rows = LogView.ExportTo(@"D:\temp\run.csv", FluentLogExportFormat.Csv);
LogView.ResetFilter();
```

### 备注

- **模板部件**（公开常量 `PartScroll` / `PartToolbar` / `PartLevelHost` / `PartSearch` / `PartAutoScroll` / `PartCopy` / `PartClear` / `PartStatus` / `PartUnread`，值分别是 `PART_Scroll` 等）：换模板时按这些名字挂件即可，控件在 `OnApplyTemplate` 里接管。`PART_LevelHost` 里的 `ToggleButton` 由代码补文字与行为，认 `Tag` 里的级别名或 0 到 5 的序号（`FluentLogLevelVisuals.Tag` / `Name`），因此宿主可以自己排六枚芯片或只放三枚。`PART_Unread` 是「N 条新日志」跳转按钮，`UnreadCount` 为 0 时自动收起。
- **跟随与未读**：`IsAutoScroll` 为真时新行进来后在渲染优先级上把视口推到底（多条连续到达只排一次队）。关掉跟随后，控件把视口钉在关闭那一刻的偏移上——WPF 的滚动宿主在内容变高且原本贴底时会自动把偏移推到新的底部，不纠回来就看着像没关掉。钉位之外的新行一律计入 `UnreadCount`。
- **脱离跟随的判据**：`ScrollChanged` 里只认「内容没长（`ExtentHeightChange == 0`）且偏移往上走」为用户主动上翻；内容收缩或偏移主动往下走才算滚回底部。新条目进来时 `ScrollableHeight` 一起变，不能据此判脱离或咬回。
- **交互键位**：↑ / ↓ 移行，PageUp / PageDown 按视口行数翻页（留一行重叠），Home / End 跳两端，Shift + 上述键扩展选区，Ctrl+A 全选可见，Ctrl+C 复制（有选中复制选中，否则复制可见），Enter 激活焦点行，双击某行选中并激活，空白处按下不命中任何行。鼠标左键按下即捕获，划过行连续扩展选区，划到上下边缘顺带滚动。
- **悬停提示**：整块控件的 `ToolTip` 随悬停行改写为「时间戳 [级别] 来源 + 消息全文 + 异常全文」，因此超长消息被省略号截断也能看全。
- **绘制口径**：行面按视口带算首末行，只画看得见的部分；行背景（选中 / 悬停 / 隔行）是 `FluentPainting.FillRoundedRect` 的圆角块，列文字用 `FormattedText` 垂直居中。选中行行首多一枚 3 DIP 强调色竖条，键盘焦点行画库内统一的自绘焦点框（`FocusVisualStyle = null` 挡掉 WPF 默认虚线框）。
- **性能**：条目数组与「显示行 → 常驻序号」映射分开维护，筛选变化只重算映射；`MaxEntries` 裁剪从最旧一头走，`TrimmedCount` 只增不减（`Clear()` 归零）。等高手册里建议 24（默认）到 32 之间，再小四列文字会挤。
- **自动化**：`FluentLogViewAutomationPeer` 声明 `AutomationControlType.List`（行是自绘的，没有逐行元素可暴露），`ItemStatus` 报「筛出 x / 常驻 y」，`HelpText` 报状态行文字。
- **主题**：全部取色来自 `ApplicationThemeManager.Palette` 的动态令牌（级别色走 `SystemFill*`，中性文字走 `TextFill*`，选中走 `SubtleFillSecondary`），构造里 `ApplicationThemeManager.EnsureInstalled(this)` 并订 `ThemeChanged`，切浅 / 深色立即重绘，无需重建控件。
- **与 `FluentConsole` 的分工**：日志视图管结构化条目（级别、来源、异常、可筛选可导出）；终端只管字符流与 ANSI 着色，没有级别筛选也没有行部件。
- **首屏只画视口带**：排布完成之前滚动宿主还没拿到约束（`ViewportHeight` 与 `ActualHeight` 都是 0）。此时若按面自身高度（行高 × 行数）兜底，等于把整份日志重画一遍——实测 1 万条首屏 6.7 秒。未知的那一帧只画一行占位，并挂一次 `Loaded` 优先级重画，修好同一口径是 89 ms。

## FluentConsole

流式终端面（蓝本无对应控件，属本库补充）：一行一段纯文本，支持 ANSI/SGR 着色、`\r` 回车覆写、超限裁剪与复制导出。源码 `Controls/Data/FluentConsole.cs`，样式同在 `Themes/Controls/FluentLog.xaml`，`[ToolboxItem(true)]`、`[DefaultProperty("Text")]`、`[DefaultEvent("LineActivated")]`。与 `FluentLogView` 同口径**自绘**（内部件同样是 `LogRowSurface` + `FluentScrollViewer`），不用 `ItemsControl`、不做行部件：写 `\r` 时要就地覆写当前行，每行一个元素反而做不到。它没有级别筛选、没有搜索框、也没有未读浮标。

### FluentConsole 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| MaxLines | int | 2000 | 行数上限，超出从最旧一头裁剪；0 与负数强制为 1。标识符 `MaxLinesProperty`。 |
| IsAutoScroll | boolean | true | 是否跟随末行，双向绑定默认开启；语义与日志视图完全一致（用户上翻自动关，滚回底部自动开）。标识符 `IsAutoScrollProperty`。 |
| RowHeight | double | 20（`FluentConsole.DefaultRowHeight`） | 行高（DIP），钳制在 12 到 64；非有限值退回默认。标识符 `RowHeightProperty`。 |
| CornerRadius | CornerRadius | 4（`new CornerRadius(4)`） | 控件自身的圆角裁切值，交给模板画背景与描边。标识符 `CornerRadiusProperty`。 |
| AnsiRendering | FluentConsoleAnsi | `FluentConsoleAnsi.Parse` | 转义序列怎么处理，见下表。标识符 `AnsiRenderingProperty`。 |
| Monospace | boolean | true | 等宽排版（终端行对齐靠它）。标识符 `MonospaceProperty`。 |
| ShowLineNumbers | boolean | false | 行号列（含已裁剪行，与真实输出序号对齐）。标识符 `ShowLineNumbersProperty`。 |
| ShowTimestamp | boolean | false | 每行前加一次时间戳，取该行第一次被写入的时刻。标识符 `ShowTimestampProperty`。 |
| TimestampFormat | string | `"HH:mm:ss.fff"` | 时间戳格式串。标识符 `TimestampFormatProperty`。 |
| ShowCaret | boolean | true | 末行没写完时，行尾跟一块光标方框；`SystemParameters.ClientAreaAnimation` 关掉动画时不闪（常亮）。标识符 `ShowCaretProperty`。 |
| ShowToolbar | boolean | true | 是否显示工具条（跟随 / 复制 / 清空 + 状态串）。标识符 `ShowToolbarProperty`。 |
| EmptyMessage | string | `string.Empty` | 空态提示，缺省取 `UiText` 键 `ConsoleEmpty`（`暂无输出` / `No output`）。标识符 `EmptyMessageProperty`。 |
| Text | string | 只读为主 | 全部行的纯文本（转义序列已在写入时处理掉）。**赋值等价于先 `Clear()` 再 `AppendText`**，适合整段塞历史输出。 |

### 只读状态

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| LineCount | int | 当前行数（含没闭合的末行）（`LineCountProperty`）。 |
| TrimmedLines | int | 因超出 `MaxLines` 被丢弃的累计行数（`TrimmedLinesProperty`）。 |
| SelectedLine | int | 单选时那一行的下标；多选或没选是 -1（`SelectedLineProperty`）。 |
| HasOpenLine | boolean | 末行是否还没闭合（即还有一段等着被续写），驱动光标显示（`HasOpenLineProperty`）。 |
| SelectedIndexes | IList&lt;int&gt; | 选中的行下标副本。 |

### FluentConsoleAnsi

| 成员 | 值 | 行为 |
| --- | --- | --- |
| Off | 0 | 完全不认转义序列：`ESC` 与随后的字符原样进文本行（画出来是控制码本尊，通常是一串乱码或占位字形）。留给确实在打印控制码的场合。 |
| Strip | 1 | 只吃转义序列不上色，正文完整保留。接 `git` / `dotnet` 这类输出但不想要颜色时用它。 |
| Parse | 2 | 吃序列并应用 SGR 前景色与加粗（默认）。 |

SGR 支持面刻意精简（只管前景与加粗）：`0` / `2` 重置、`1` 加粗、`22` / `39` 取消、`30`–`37` 基础 16 色、`90`–`97` 亮色、`38;5;n` 256 色、`38;2;r;g;b` 真彩；`48`（背景）连同参数被吞掉但不改变外观；非 `m` 终结的 CSI 序列一律吞掉不用。16 色与 256 色在明暗主题下各有一套映射，真彩色保持不变。

### 方法

| 方法 | 说明 |
| --- | --- |
| `AppendText(FluentLogLevel level, string text)` / `AppendText(string text)` | 追加一段文本流：不遇换行不会另起一行，`\r` 覆写当前行。`level` 只影响没有 ANSI 颜色时的默认前景色（第二个重载按 `Info`）。 |
| `WriteLine(FluentLogLevel level, string text)` / `WriteLine(string text)` | 追加一行（末尾补换行，让下一次写入落到新行）。 |
| `AppendException(Exception exception)` | 追加一行 `Error`：给 `catch` 里直接甩异常文本用。 |
| `LineAt(int index)` | 取某一行的纯文本，越界返回 null。 |
| `GetText()` / `GetSelectedText()` | 全部行 / 选中行拼成的多行文本（行分隔用 `Environment.NewLine`）。 |
| `CopySelectedToClipboard()` / `CopyAllToClipboard()` | 复制选中行 / 全部行。 |
| `ExportTo(string path)` | 导出全部行（UTF-8 带签名），返回写出行数。 |
| `Clear()` | 清空全部行与裁剪计数。 |
| `ScrollToEnd()` / `BringLineIntoView(int index)` | 滚到末行 / 把某行滚进视口并选中。 |
| `SelectAllLines()` / `ClearSelection()` | 全选 / 取消选中。 |
| `CreateTextWriter(FluentLogLevel level = Info)` | 拿一个 `TextWriter` 写入目标：`Console.SetOut(...)` 或读 `process.StandardOutput` 的循环里直接用，按换行落行、按 `\r` 覆写末行，非 UI 线程写入自动转投。 |

### 事件

| 事件 | 委托 | 触发时机 |
| --- | --- | --- |
| `LineActivated` | `FluentConsoleLineEventHandler` | 双击某行或焦点行按回车；参数 `FluentConsoleLineEventArgs` 带 `LineIndex` 与 `Line`（该行纯文本）。 |
| `SelectionChanged` | `RoutedEventHandler` | 选中集合变化。 |
| `LinesTrimmed` | `EventHandler<FluentLogTrimmedEventArgs>` | 超限裁剪掉旧行。 |

### 示例

```xml
<ui:FluentConsole x:Name="Term"
                  Height="280"
                  MaxLines="5000"
                  ShowLineNumbers="True"
                  AnsiRendering="Parse"
                  LineActivated="OnTermLineActivated" />
```

```csharp
// 一、自己写
Term.WriteLine("构建开始");
Term.WriteLine(FluentLogLevel.Warn, "\x1b[33m注意\x1b[0m：跳过 3 个测试");
Term.AppendException(new InvalidOperationException("端口被占用"));

// 二、进度条：\r 就地覆写同一行，不留幻影空行
for (int i = 0; i <= 100; i += 10)
{
    Term.AppendText($"\r进度 {i,3}% [{new string('#', i / 10).PadRight(10)}]");
}
Term.WriteLine(string.Empty);

// 三、接子进程输出
var psi = new ProcessStartInfo("dotnet", "build -c Release") { RedirectStandardOutput = true, UseShellExecute = false };
var proc = Process.Start(psi);
proc.OutputDataReceived += (s, e) => Term.WriteLine(e.Data);
proc.BeginOutputReadLine();
proc.WaitForExit();
Term.WriteLine(FluentLogLevel.Info, $"[proc] 进程结束，退出码 {proc.ExitCode}");

// 四、整段历史输出（赋值即先清空再重灌）
Term.Text = File.ReadAllText(@"D:\temp\last-run.log");
```

### 备注

- **模板部件**：公开常量 `PartScroll` / `PartToolbar` / `PartAutoScroll` / `PartCopy` / `PartClear` / `PartStatus`（值 `PART_Scroll` 等）。没有 `PART_LevelHost` / `PART_Search` / `PART_Unread`——终端不做筛选、搜索与未读。
- **换行与覆写语义**：`\n` 闭合当前行；`CloseLine` 是惰性的，只有真有内容才落一行，所以末尾不会挂一条空行让光标常亮、行数虚高。`\r` 把当前行清空后就地重写（`\r\n` 仍等价于换行）。`\t` 展开成 4 个空格；`\0`、`\a`、`\b` 直接丢弃。一行内的换行符先压成空格再绘制：整行同色时按剩余宽度加省略号截断，分了好几段颜色时改成按宽度裁剪（可能切在字形中间），因为省略号只能挂在整段末尾。
- **状态行**：`PART_Status` 文字来自 `UiText` 键 `ConsoleStatus`（`{0} 行` / `{0} lines`），有裁剪时再拼一段 `ConsoleTrimmed`（`已丢弃 {0} 行`）。工具条三个按钮的提示复用 `LogFollow` / `LogCopy` / `LogClear` 三个键。
- **交互键位与日志视图一致**：↑ / ↓ / PageUp / PageDown / Home / End 移焦点（Shift 扩展选区）、Ctrl+A 全选、Ctrl+C 复制、Enter 激活、Esc 取消选中，鼠标拖选与边缘自动滚动同款。
- **光标**：只有「末行未闭合」且 `ShowCaret` 为真时画，宽 7 DIP、高 14 DIP，按 530ms 闪烁；`SystemParameters.ClientAreaAnimation` 为假（系统关掉动画）时常亮不闪。
- **自动化**：`FluentConsoleAutomationPeer` 声明 `AutomationControlType.List`，`ItemStatus` 报行数，`HelpText` 报状态行。
- **与日志视图共用内部件**：`LogRowSurface`、`FluentLogTrimmedEventArgs` 与级别取色表都是共用的，因此两者的滚动、跟随、钉位、虚拟化行为完全同步；换肤与字号继承 `Control` 的 `FontFamily` / `FontSize`（终端默认走 `FluentTypography.BodySize`）。
- **续写同一行是线性的**：同色文本先进 `ConsoleLine` 的尾巴缓冲，换色或落行才结清成 `ConsoleRun`；先前是逐段把尾巴字符串 `+=` 一下，宿主按字符流式写入时每次重抄整段，实测 5000 段 × 200 字符要 106 秒，现在 23 ms。
