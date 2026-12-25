# Controls · Collections and Data

> Language: English | [简体中文](../controls-collections.md) <!--lang-->

This chapter covers the thirteen controls in the `WpfUi.Common.Controls` namespace responsible for lists, trees, tables, transfer, pagination, property editing, timelines and logs: `FluentListBox`, `FluentCheckedListBox`, `FluentListView`, `FluentTreeView`, `FluentDataGrid`, `FluentGridView`, `FluentTreeGrid`, `FluentTransfer`, `FluentPagination`, `FluentPropertyGrid`, `FluentTimeline`, `FluentLogView`, `FluentConsole`, plus their companion model types (`FluentTreeNode`, `FluentGridViewItem`, `FluentTreeGridColumn` / `FluentTreeGridNode` / `FluentTreeGridRow`, `FluentPropertyGridRow`, `FluentTimelineItem` / `FluentTimelineState`, `FluentLogEntry` / `FluentLogLevel` / `FluentLogLevels` / `FluentLogSearchFields` / `FluentLogExportFormat` / `FluentLogEntryEventArgs` / `FluentLogTrimmedEventArgs` / `FluentLogTraceListener` / `FluentLogWriter`, `FluentConsoleAnsi` / `FluentConsoleLineEventArgs`). Every control calls `ApplicationThemeManager.EnsureInstalled(this)` in its constructor, takes its appearance from theme tokens, and re-skins automatically on a theme switch. The styles are spread over `Themes/Controls/FluentList.xaml` (the list family and the tree), `FluentData.xaml` (tile grid, tree grid, data grid), `FluentProperty.xaml` (property grid), `FluentMisc.xaml` (the timeline and its item) and `FluentLog.xaml` (the log view and the streaming terminal), aggregated by `Themes/Controls.xaml` and loaded by `Themes/Generic.xaml`. `FluentTransfer` neither custom-draws nor carries its own style; it is composed in code out of this library's `FluentListBox` and `FluentButton`. `FluentLogView` and `FluentConsole` are the opposite of that: neither wraps an `ItemsControl`, and both paint their rows through the internal `LogRowSurface`.

The purely presentational timeline does not participate in focus: `FluentTimeline` and its item class `FluentTimelineItem` both have `Focusable` and `IsTabStop` set to false, so Tab skips them outright (see the FluentCard notes in `controls-layouts.md` for the same rule).

All XAML uses:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

### Data-binding semantics

This library is a WPF control library. The blueprint's (WinformUi) WinForms binding entry points `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` are carried by native properties under WPF:

| Blueprint spelling | Native WPF entry point | Which controls in this chapter use the native route |
| --- | --- | --- |
| `DataSource` | `ItemsSource` (`ItemsControl.ItemsSourceProperty`) | FluentCheckedListBox / FluentListView / FluentTreeView / FluentDataGrid use the native route; FluentListBox and FluentGridView additionally keep an alias of the same name |
| `DisplayMember` | `DisplayMemberPath` + `ItemTemplate` | Same as above (FluentListBox offers an alias; FluentGridView is the exception, see its section) |
| `ValueMember` | `SelectedValuePath` (together with `SelectedValue`) | Same as above |
| `Items` with direct Add | `Items` collection entries / XAML implicit collection | All; FluentTreeView adds the same-named `RootNodes` and FluentTransfer the same-named `Items` alias |
| `DataMember` | Expanded at the binding layer (`DataView` / `Binding Source`) | FluentListBox / FluentGridView keep the same-named alias, every other control goes through the binding layer |

Checked against the source line by line, the controls in this chapter that keep blueprint-named binding aliases are: `FluentListBox` (`DataSource` / `DataMember` / `DisplayMember` / `ValueMember` / `MultiSelect` / `SelectedIndices` / `TextSelector` / `GetItemText`, inherited wholesale by the derived `FluentCheckedListBox`) and `FluentGridView` (`DataSource` / `DataMember` / `DisplayMember` / `ValueMember` / `TextSelector` / `IconSelector`); `FluentListView` offers the blueprint's shortcut multi-column entry through `DetailsView` / `Columns` / `SubItemSelector`; `FluentTreeView` adds `RootNodes` / `Rebuild()`; `FluentTransfer` maps `SourceItems` / `TargetItems` (`IList`) onto the blueprint's `Items` / `TargetItems` and additionally exposes `Items` as an alias that forwards straight to `SourceItems`. **The native spelling remains the primary usage**; the aliases exist so blueprint code can be ported as-is. Every other control goes through native `ItemsSource` / `ItemTemplate` / `DisplayMemberPath` / `SelectedValuePath` / `SelectedItem` and has no alias fields. The control that does carry the full `DataMember` set is `FluentDropDownList`, covered in another chapter.

The alias resolution logic lives in one internal helper, `FluentListBinding` (`Controls/ListBinding.cs`): `DataSource` accepts a plain `IEnumerable`, an `IListSource`, and a reflection-expanded `DataTable` / `DataSet` plus `DataMember` (reading `Tables[name].DefaultView`); when none of those paths yield a collection the source is treated as absent. Reading a value first reflects the CLR property and falls back to `TypeDescriptor`, so dynamic columns such as `DataRowView` resolve too. This library **does not reference the `System.Data` assembly**, so DataTable / DataSet are handled entirely through reflection. Note also that a `DataSet` is itself an `IEnumerable`: without a `DataMember` it enumerates **tables**, not rows, which matches the blueprint.

## FluentListBox

A Fluent list box derived from the native `ListBox`: 32 DIP item row height, a 3×16 accent indicator bar on the left of the selected row, hover and selection sharing the `SubtleFillSecondary` light fill, a card background plus card stroke for the shell, and scrolling handed to `FluentScrollViewer`. The item container is the native `ListBoxItem`; its style is supplied by the control's `ItemContainerStyle` (`FluentListBoxItemStyle`) and can be replaced wholesale.

### Properties

The class adds only two dependency properties, `CornerRadius` and `ItemHeight`, plus a set of blueprint-named binding aliases (the last rows of the table below); everything else (`Items` / `ItemsSource` / `ItemTemplate` / `ItemContainerStyle` / `DisplayMemberPath` / `SelectedValuePath` / `SelectedItem` / `SelectedItems` / `SelectedIndex` / `SelectionMode` / `ScrollViewer.CanContentScroll`, and so on) is inherited from the native `ListBox` and `ItemsControl`.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4` (`new CornerRadius(4)`) | Shell corner radius; `FluentListView` / `FluentDataGrid` / `FluentGridView` / `FluentTreeGrid` reuse the same DP through `AddOwner`. |
| ItemHeight | double | `32.0` | Height of a single item row; the item container style reads the value through `MinHeight` + `RelativeSource AncestorType={x:Type ListBox}`, and derived controls may change the default. |
| ItemsSource | IEnumerable | null (inherited) | Data-source binding entry point, equivalent to the blueprint `DataSource`; `ItemTemplate` or `DisplayMemberPath` decides the text of each row. |
| SelectionMode | SelectionMode | native default `Extended` | Use `Single` for single selection, keep `Extended` for Ctrl/Shift multi-selection, use `Multiple` for checkbox-style multi-selection. |
| DataSource | object | null (plain CLR property) | Alias for the blueprint `DataSource`: the assigned value is flattened through `FluentListBinding` and written to `ItemsSource`; the **getter returns the original object you assigned**, not the resolved collection. Accepts `IEnumerable` / `IListSource` / DataTable / DataSet (with `DataMember`). When no collection can be resolved it is treated as "no data source" (`ItemsSource` is left empty) rather than throwing the way `FluentGridView` does. `ItemsSource` is still the primary usage. |
| DataMember | string | `string.Empty` | The blueprint property of the same name: the table to use when the source is a `DataSet`, reading `Tables[name].DefaultView`; a missing table name counts as a miss, exactly as in the blueprint. Changing the name reparses the `DataSource`. |
| DisplayMember | string | `string.Empty` | Alias for the blueprint `DisplayMember`; reads and writes straight through to native `DisplayMemberPath` (the native name is still the primary usage). |
| ValueMember | string | `string.Empty` | Alias for the blueprint `ValueMember`; reads and writes straight through to native `Selector.SelectedValuePath`, paired with the native `SelectedValue`. |
| MultiSelect | bool | `[DefaultValue(false)]`, actual read follows `SelectionMode` | Alias for the blueprint `MultiSelect`, mapped onto native `SelectionMode`: writing `false` means `Single` and writing `true` means `Multiple`; reads test `SelectionMode != Single`, so the native default `Extended` also reads back `true`. |
| SelectedIndices | IEnumerable&lt;int&gt; | read-only, `[Browsable(false)]` | The blueprint property of the same name: every read **walks `Items` on the spot** and compares against `SelectedItems` to produce the index list (under WPF the selection lives in `SelectedItems` and the class keeps no second copy), so a multi-selection change is visible immediately; at most one entry in single-selection mode. |
| TextSelector | Func&lt;object, string&gt; | null, `[Browsable(false)]` | The blueprint delegate of the same name: once set, code produces the row text, written directly into the item container as it is prepared; swapping the delegate repaints already generated containers and clearing it restores the item itself as the content. Precedence matches the blueprint: an explicit `ItemTemplate` / `ItemTemplateSelector` &gt; `TextSelector` &gt; `DisplayMemberPath` &gt; `ToString()`, meaning the delegate does not take part in rendering when the user supplies a template. |

### Events

The class adds no events; selection and clicking use the native routed/CLR events:

| Event | Signature | Description |
| --- | --- | --- |
| SelectionChanged | `EventHandler<System.Windows.Controls.SelectionChangedEventArgs>` | Provided by `Selector`; fires for mouse selection, keyboard navigation and code assignment alike. The equivalent of the blueprint's `SelectedIndexChanged`. |

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| GetItemText | `string GetItemText(object item)` | The blueprint method of the same name: caption precedence `TextSelector` → the `DisplayMemberPath` (dotted path, CLR properties through reflection first with `TypeDescriptor` as fallback) → `ToString()`; a null `item` or a null result always yields an empty string. Note this method **looks only at the delegate and the path**, so even with an `ItemTemplate` attached (in which case rendering ignores the delegate) it still computes from `TextSelector`, which makes it suitable for "copy the text" style scenarios. |

### Examples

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

### Notes

- The horizontal row padding and text indentation (`Margin="12,4,8,4"`) and the indicator bar size all live in the style; to change the appearance, prefer replacing `ItemContainerStyle` or the whole `Template`. The shell template is `FluentListShellTemplate` and the item style is `FluentListBoxItemStyle`.
- Virtualization follows the native `VirtualizingStackPanel` (`ScrollViewer.CanContentScroll="True"` in the style), so only visible containers are generated for large data sets.
- Item text falls back to `ToString()` by default; to read a member use `DisplayMemberPath` (or the alias `DisplayMember`), to compute it per item use `TextSelector`, to build the row yourself use `ItemTemplate` / `ItemTemplateSelector`. The precedence of the four is in the table above: templates win, and `TextSelector` only rewrites the row content when no template of your own is present.
- When `TextSelector` and `DisplayMemberPath` are both given, the delegate wins more than the text itself: WPF attaches an internal `DisplayMemberTemplateSelector` to each container, and once the content becomes the string the delegate returned that selector keeps binding the path against that string, which yields "the content has text but the row is blank". While the delegate is active this library therefore removes that internal selector (only the framework's own type is matched; a host-set `ItemTemplateSelector` stays untouched), and dropping the delegate lets the container-prepare pass reattach it so the path keeps working. The whole list family (`FluentListBox`, the `FluentComboBox` drop-down rows, `FluentCheckComboBox`, `FluentDropDownList`, `FluentButtonGroup`) goes through the same code path.
- `DataSource` / `DataMember` are flattened by `FluentListBinding` through reflection, since this library does not reference `System.Data`; a `DataSet` without a `DataMember` enumerates tables rather than rows (as in the blueprint). Only a changed `DataSource` or `DataMember` reattaches `ItemsSource`, and assigning an equal object (`Equals`) does not reparse.
- The disabled state is handled centrally by template triggers, which switch to a `ControlFillDisabled` background and `TextFillDisabled` foreground.
- Measured baseline (.NET 8, a 420x260 window, first paint including one render pass): 50k items take 90-100 ms to show, the visual tree holds a constant 15-18 containers, and scrolling costs 13-20 ms per frame. The data controls below are all compared against this line.

## FluentCheckedListBox

A list box with check boxes: it inherits the display, selection, scrolling and binding of `FluentListBox` and adds a 17×17 Fluent check box to the left of each row (checked is an accent background with an `E73E` tick, indeterminate is a dash). Check states are stored by **index** in a state table inside the host control, so items that scroll out under virtualization and come back keep their state.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CheckOnClick | bool | `true` | Whether clicking the row also toggles the check. When `false`, clicking the row only selects, while clicking the check area within 34 DIP on the left still toggles; the space key always toggles. |
| ThreeState | bool | `false` | Whether the cycle passes through the indeterminate state: `Unchecked → Checked → Indeterminate → Unchecked`; when off, Checked goes straight back to Unchecked. Setting `Indeterminate` from code is constrained by this switch as well. |
| CheckedItems | IList | read-only snapshot, empty collection | Builds a new `List<object>` on every read and **counts only items in `CheckState.Checked`** (indeterminate is not counted, unlike the blueprint's "anything not Unchecked counts"). |
| CheckedIndices | IEnumerable&lt;int&gt; | read-only snapshot | As above, returns the indices currently in `Checked`. |
| CornerRadius / ItemHeight | CornerRadius / double | `4` / `32.0` | Inherited from `FluentListBox`; the check box and the text are vertically centered in the row. |

`FluentCheckedListBoxItem` (the item container, derived from `ListBoxItem`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CheckState | CheckState | `CheckState.Unchecked` | The row's check state; public getter, private setter, UI writes go through the host. |
| Index | int | `-1` | Item index, written by the host in `PrepareContainerForItemOverride`; public getter, internal setter. |

The `CheckState` enum (shipped by this library, WPF has no type of the same name): `Unchecked`, `Checked`, `Indeterminate`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| ItemCheck | `EventHandler<FluentItemCheckEventArgs>` | Raised **before** a check state is committed; setting `Cancel` vetoes the change (the UI falls back to the old value in the state table). |

`FluentItemCheckEventArgs`: `Index` (int, item index), `CurrentState` (CheckState, before the change), `NewValue` (CheckState, about to be written, readable and writable), `Item` (object, the corresponding data item), `Cancel` (bool, set to true to veto).

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| GetItemChecked | `bool? GetItemChecked(int index)` | `false` when unchecked, `true` when checked, `null` when indeterminate. |
| SetItemChecked | `void SetItemChecked(int index, bool value)` | Equivalent to writing the state as Checked / Unchecked. |
| GetItemCheckState | `CheckState GetItemCheckState(int index)` | Throws `ArgumentOutOfRangeException` out of range. |
| SetItemCheckState | `void SetItemCheckState(int index, CheckState value)` | Code assignment goes through the same `ItemCheck` veto path; passing `Indeterminate` while `ThreeState` is false throws `InvalidEnumArgumentException`. |
| ToggleCheck | `void ToggleCheck()` (on the container) | Advances to the next state according to `ThreeState` through the host veto path; when vetoed, the container is pulled back to the value in the state table. |

### Examples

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
list.Items.Add("Designer");
list.Items.Add("Toolbox");
list.Items.Add("Data binding");
list.Items.Add("Dark mode");
list.SetItemChecked(0, true);
list.SetItemCheckState(1, CheckState.Indeterminate);
list.ItemCheck += OnFeatureCheck;
```

```csharp
private void OnFeatureCheck(object sender, FluentItemCheckEventArgs e)
{
    if (e.Index == 3)
    {
        e.Cancel = true;   // do not allow turning dark mode off
        return;
    }

    Console.WriteLine(e.Item + ": " + e.CurrentState + " -> " + e.NewValue);
}
```

### Notes

- `ItemCheck` is raised before the state is written, so `CheckedItems` / `CheckedIndices` still return the **old** collection there; use `e.NewValue` for the new state, or postpone the aggregation until after the `Dispatcher`.
- The state table is realigned with `Items` in `OnItemsChanged` (missing entries filled with `Unchecked`, extra entries truncated), so index semantics match the blueprint; swapping the whole data set through `ItemsSource` recomputes checks against the new indices.
- The space key toggles the check of the current row (the event is consumed in `OnPreviewKeyDown`); a left click inside the row honours `CheckOnClick`; row selection stays with the base class `Selector` machinery, so checking and selecting are independent.
- The item style `FluentCheckedListBoxItemStyle` and the implicit `FluentCheckedListBoxItem` style have identical content, so a container written into XAML on its own still gets the appearance.

## FluentListView

A Fluent list view: derived from the native `ListView`, it presents columns when a `GridView` is attached (header 30 DIP tall, description font size, secondary text colour, column and header-bottom dividers from `DividerStroke`), and degrades to the plain list row style when there is no `View`. Column definitions keep the native spelling (`ListView.View` + `GridView` + `GridViewColumn`); data binding, column-width dragging and virtualization are all native capabilities.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4` (`AddOwner` from `FluentListBox`) | Shell corner radius. |
| ItemHeight | double | `32.0` | Single-row height; this class adds a change callback to the DP. **As long as the row height was never changed by hand**, attaching a `GridView` switches it to 30 and removing it switches it back to 32; once an external value has been assigned it counts as user intent and never follows `View` changes again. |
| View | GridView | `null` (DP metadata overridden to null with a callback) | Column view; after assignment `FluentGridViewHeaderStyle` is applied to `GridView.ColumnHeaderContainerStyle` automatically (unless the user set that style explicitly). |
| ItemsSource / DisplayMemberPath / ItemTemplate | inherited | same as native | Column cells are described by `GridViewColumn.DisplayMemberBinding` or `CellTemplate`. |
| DetailsView | bool | `false` (DP) | The blueprint's multi-column switch of the same name: when set to `true` and `Columns` holds titles, a `GridView` built from those titles is generated and attached to `View` automatically (header 30 tall, and the row height follows to 30, the same sizes as the blueprint's `DetailsView`); setting it back to `false`, or clearing the titles, detaches that generated view. |
| Columns | Collection&lt;string&gt; | empty collection created in the constructor | Where the blueprint's `Columns` (a `List<string>` there) lands: titles only, and adding, removing or replacing one rebuilds the multi-column view; the property itself is read-only, so XAML uses property-element syntax to add titles to it. For bindings and widths keep using native `GridViewColumn`. |
| SubItemSelector | Func&lt;object, string[]&gt; | null (DP) | The blueprint delegate of the same name: given a row it returns the array of cell texts aligned with `Columns`, and column n of the generated view takes array element n (out of range or a null array yields an empty string). Left unset the cell falls back to the item's own text: `DisplayMemberPath` when present, otherwise `ToString()`, exactly like the blueprint. |

### Events

The class adds no events; it inherits `SelectionChanged` and friends from `ListView` / `Selector`; header-click sorting requires subscribing to the `Click` routed event of `GridViewColumnHeader` yourself.

### Examples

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

### Notes

- The shell template `FluentListViewShellTemplate` docks the header to the top with a `DockPanel`: the header's `HeaderScroll` and the content's `ListScroll` are two `FluentScrollViewer` instances, and code forwards the horizontal offset to the header in `ListScroll.ScrollChanged` so columns and cells stay aligned left to right; when `View` is null the whole header collapses.
- With `GridView` columns present, row content goes through `GridViewRowPresenter`; without columns it falls back to a `ContentPresenter` (switched by a `GridView.ColumnCollection` trigger in the template).
- The header style key is `FluentGridViewHeaderStyle`; the control looks it up with `TryFindResource` and, when it is missing, keeps the `GridView` default header instead of throwing.
- `DetailsView` + `Columns` + `SubItemSelector` is a **convenience entry** for porting blueprint code: it supplies titles only, never a `DisplayMemberBinding`, and splits the visible width the way the blueprint's `ColumnWidths()` does — `(ActualWidth − 8) / column count`, floored at 40 and recomputed whenever the control is resized. The width has to be set explicitly: cell text only gets a size once the binding produces it, so letting `GridView` auto-measure yields columns as narrow as their headers and truncates the text. For real table features such as widths, sorting or template columns, keep writing `View = new GridView { Columns = { new GridViewColumn(...) } }` (see the examples above).
- Detaching only removes the view the class generated itself (it remembers the instance and compares with `ReferenceEquals`), so a `View` you set by hand is never nulled out by `DetailsView`; conversely, editing `Columns` while `DetailsView` is `true` regenerates and **overwrites** the current `View`, including a hand-written one, so the two styles should not be mixed.
- With `DetailsView = true` but no entries in `Columns`, no header is produced and no view is attached (the same condition as the blueprint's `HasHeader`); the control stays in its plain list row style.

## FluentTreeView

A Fluent tree view: derived from the native `TreeView`, with 30 DIP rows, 18 DIP of indentation per level, a Chevron glyph for the arrow and a 3×14 accent indicator bar on the left of the selected row. You can attach a collection of `FluentTreeNode` objects directly (a matching hierarchical template is preset in the constructor), or use native `ItemsSource` with your own `HierarchicalDataTemplate`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4` | Shell corner radius. |
| ItemHeight | double | `30.0` | Height of a single node row; the `TreeViewItem` style reads it through an `AncestorType={x:Type TreeView}` binding. Non-finite values fall back to `DefaultItemHeight` = 30 and finite values clamp into [`MinimumItemHeight` = 8, `MaxItemHeight` = 1024] (coercion callback). |
| Items / ItemsSource | inherited | — | The blueprint's `RootNodes` is simply putting `FluentTreeNode` instances into `Items` / `ItemsSource` here. |
| RootNodes | ItemCollection | same object as `Items` (read-only, `[Browsable(false)]`) | The same-named alias for the blueprint's `RootNodes`: it returns `ItemsControl.Items` **itself**, the very same instance rather than a snapshot, so `Items.Add` and `RootNodes.Add` are exactly equivalent and blueprint code such as `treeView.RootNodes.Add(node)` ports over unchanged. The native `Items` remains the primary spelling, and XAML implicit collections still write `Items`. |
| ItemTemplate | DataTemplate | built-in hierarchical template preset in the constructor | Template content is a horizontal `StackPanel` of "icon + text", with child levels bound to `FluentTreeNode.Nodes`; assigning another `ItemTemplate` / `ItemTemplateSelector` in XAML or code overrides it. |
| SelectedNode | FluentTreeNode | null | The typed selected node, matching the blueprint property of the same name (`[Browsable(false)]`, hidden from the designer). On read, `SelectedItem` is normalised into node data: with data binding `SelectedItem` already *is* a `FluentTreeNode`, and when a raw `TreeViewItem` was put into `Items` its `DataContext` is used. On **write** the node is located in the data tree, every ancestor’s `IsExpanded` is set on the data and the node’s own `IsSelected` is raised, so the selection lands whether or not the node is in view; it is a no-op when the node is not in the tree, and assigning null clears the selection. |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| NodeExpandedChanged | `EventHandler<FluentTreeNodeEventArgs>` | The control attaches handlers to the `TreeViewItem.Expanded` / `Collapsed` routed events and forwards them; the `Node` argument is the matching `FluentTreeNode`, or null when the data item is not of that type. |
| SelectedNodeChanged | `event EventHandler` (`EventArgs.Empty`) | Raised after the selected node changes, named to match the blueprint. It hangs off the property-changed callback of `Selector.SelectedItem`, so clicking, keyboard navigation and assigning `SelectedNode` / `SelectedItem` in code all raise it; notifications are deduplicated by node identity, so a selection that lands in the data first and only lights its container later does not fire twice. Derived classes may override `OnSelectedNodeChanged(EventArgs)`. |

Selection changes are available both through the native `Selector.SelectionChanged` and through the blueprint-named `SelectedNodeChanged`.

### Methods

| Method | Description |
| --- | --- |
| void SelectNode(FluentTreeNode node) | Selects a node: the path from the root to that node is located in the data tree first (a node that is not in the tree is a no-op), then each ancestor’s `IsExpanded` is set on the data, the target node’s `IsSelected` is raised, and the selection previously recorded on the data is cleared. Under root-level virtualization the target may not have a container yet, and the selection still holds — the row lights up when it scrolls into view through the style binding. Passing null clears the current selection. Equivalent to assigning `SelectedNode`. |
| void Rebuild() | The blueprint method of the same name: it refills the item containers from the data tree, by detaching and reattaching `ItemsSource` when one is set, or otherwise clearing `Items` and re-adding its current contents, followed by one layout pass. Under WPF `FluentTreeNode` raises property notifications and `Nodes` is a notifying collection, so **normal data edits never need this call**; it is only a fallback after rebinding a data source that does not notify, or when the same objects were mutated and the UI has not caught up. Afterwards the previously selected node is restored **by object reference** (through `SelectNode`, which expands its ancestor chain), so unlike reassigning `ItemsSource` it does not lose the selection. |

### Examples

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

### Companion type: FluentTreeNode

`WpfUi.Common.Controls.FluentTreeNode` (`sealed`, implements `INotifyPropertyChanged`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | Node display text; assigning null is normalized to an empty string. |
| Icon | IconElement | null | Node icon. `IconElement` carries an `IconElementTypeConverter`, so an icon-name string can be written directly in XAML; on the C# side there are implicit conversions from `SymbolRegular` / `SymbolFilled` to `IconElement`. |
| Tag | object | null | Business data carried along with the node. |
| IsExpanded | bool | `false` | Expansion state; `FluentTreeViewItemStyle` synchronizes it with the container through a two-way `IsExpanded` binding, so changing the value refreshes the UI and raises `NodeExpandedChanged`. |
| IsSelected | bool | `false` | Selection state, bound two-way in the same style. With root-level virtualization the container may not exist, so programmatic selection has to be recorded here (see `SelectNode`); single selection is still enforced by `TreeView`, which writes `false` back to the previous node when the selection moves. |
| Nodes | ObservableCollection&lt;FluentTreeNode&gt; | empty collection created in the constructor | Child nodes; the setter is kept so a tree can be written in XAML with implicit-collection syntax. Collection changes propagate automatically through the `ObservableCollection`. The instance created by the constructor is a guarded subclass: putting a node into itself or into one of its descendants throws `ArgumentException` (the blueprint's same-named guard) so hierarchical walks cannot loop; assigning an ordinary external collection through the setter gives up that protection. |

There is a single parameterless constructor `FluentTreeNode()` (the blueprint's `FluentTreeNode(string, params FluentTreeNode[])` overload is not provided; use an object initializer plus `Nodes.Add`).

### Notes

- Nested levels work through style self-reference: `FluentTreeViewItemStyle` sets an `ItemContainerStyle` again inside itself, so the second level down is a Fluent row as well.
- The hover wash lights only the row under the cursor: that trigger in the template carries `SourceName="Row"` so it watches the header border. The item template embeds its own `ItemsPresenter`, and WPF reports `IsMouseOver` as true for every ancestor of the element under the mouse, so binding the trigger to the `TreeViewItem` itself would light the whole ancestor chain when a deep node is hovered.
- Branches without children have their arrow collapsed by a template trigger (`HasItems` false); clicking the arrow only expands without selecting, clicking anywhere else in the row selects it.
- When binding your own data classes, use a `HierarchicalDataTemplate` and point its `ItemsSource` at the child collection property; in that case the `Node` argument of `NodeExpandedChanged` is null.
- To caption rows by field (`DisplayMemberPath`), clear the template you are holding first: `tree.ItemTemplate = null; tree.DisplayMemberPath = "Name";`. The constructor pre-installs the hierarchical template matching `FluentTreeNode`, and the native `ItemsControl` treats `DisplayMemberPath` as mutually exclusive with `ItemTemplate` / `ItemTemplateSelector`, so setting the path directly throws (the same semantics as a native `ListBox`, not a restriction of this library).
- **The root level is virtualized**: three setters in the style make it happen — `ItemsPanel` switched to `VirtualizingStackPanel`, `CanContentScroll="True"` on the shell, and the easiest one to miss, `VirtualizingPanel.IsVirtualizing="True"` (on the native `TreeView` chain it does not follow the panel, so it has to be spelled out). Measured with 4000 root nodes in a 460×380 viewport: 90–120 ms for the first screen, around 20 containers built, 9–16 ms per scroll frame; a native `TreeView` on the same recipe takes 2.4–3 s, builds all 4000 containers and costs 132 ms per frame, and this control took 6.1 s before the fix.
- **Selection follows the data**: `FluentTreeNode.IsSelected` is bound two-way to the container (the same arrangement as `IsExpanded`), so `SelectedNode` / `SelectNode` work for nodes whose container was never generated: the assignment writes the data and expands every ancestor, and the row lights up once it scrolls into view. The selection survives scrolling away, `Rebuild` and a collapsed parent, and never leaves a second highlight; once the node leaves the tree, or the list is reset, the pending selection is dropped.
- **Expanded children are not virtualized**: child containers belong to their parent `TreeViewItem`, so opening a branch realizes that whole level. Keep such collections small by loading on expand, or use `FluentTreeGrid`, which virtualizes rows and shows 10k nodes in 100 ms.

## FluentDataGrid

A Fluent data grid: derived from the native `DataGrid`, it only sets defaults and colors, matching the blueprint's `FluentDataGridView`. The entire appearance lives in the styles of `Themes/Controls/FluentData.xaml`, and colors always reference theme tokens through `DynamicResource`, so a theme switch is followed automatically without the manual repaint the blueprint needs.

### Properties

The class adds only `CornerRadius`; the constructor presets the following values for native properties:

| Property | Type | Constructor preset | Description |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4` (`AddOwner` from `FluentListBox`) | Shell corner radius. |
| GridLinesVisibility | DataGridGridLinesVisibility | `Horizontal` | Horizontal dividers only, drawn with `DividerStroke` (matches the blueprint's `CellBorderStyle = SingleHorizontal`). |
| HeadersVisibility | DataGridHeadersVisibility | `Column` | Hides row headers (matches the blueprint's `RowHeadersVisible = false`). |
| CanUserAddRows | bool | `false` | Matches the blueprint setting of the same name. |
| CanUserResizeRows | bool | `false` | Matches the blueprint's `AllowUserToResizeRows = false`. |
| SelectionUnit | DataGridSelectionUnit | `FullRow` | Whole-row selection (matches the blueprint's `SelectionMode = FullRowSelect`). |
| SelectionMode | DataGridSelectionMode | `Single` | Matches the blueprint's `MultiSelect = false`; change it to `Extended` yourself when multi-selection is needed. |
| ColumnWidth | DataGridLength | `1*` (Star) | Star sizing gives the fill semantics of the blueprint's `AutoSizeColumnsMode = Fill`. |
| RowHeight | double | `32` | Row height (the style sets 32 as well). |
| ColumnHeaderHeight | double | `36` | Header height (the style sets 36 as well). |
| RowBackground / AlternatingRowBackground | Brush | set by the style | Row background `ApplicationBackground`, alternating background `SubtleFillTertiary`; whether alternating rows appear at all depends on native `AlternationCount`. |
| AutoGenerateColumns / ItemsSource / Columns / CanUserSortColumns and so on | inherited | same as native | Untouched, used with plain `DataGrid` semantics. |

### Events

The class declares no new events; it inherits every native `DataGrid` event (`SelectionChanged`, `CellEditEnding`, `BeginningEdit`, `AutoGeneratingColumn`, and so on).

### Examples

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
grid.ItemsSource = orders;   // orders is a business-side List<T> or ObservableCollection<T>
```

### Notes

- Color mapping against the blueprint: background `ApplicationBackground`, grid lines `DividerStroke`, foreground `TextFillPrimary`, selected row `SubtleFillSecondary`, alternating row `SubtleFillTertiary`, header `SolidBackgroundFillSecondary` + `TextFillSecondary`, 8 DIP of cell padding on the left and right (the Border `Padding` of `FluentDataGridCellStyle`).
- Style keys: shell `FluentDataGridShellTemplate`, column header `FluentDataGridColumnHeaderStyle` (sort arrows `E70E` / `E70D`), row `FluentDataGridRowStyle`, cell `FluentDataGridCellStyle` and the read-only variant `FluentDataGridReadOnlyCellStyle` (`Focusable=False`), row header `FluentDataGridRowHeaderStyle`.
- Read-only semantics come straight from native `IsReadOnly` (grid level) and the column/cell `IsReadOnly`; the editing visuals (input background `ControlFillInputActive` plus a 2-wide accent stroke) appear only on editable cells.
- Scroll bars are taken over by this library's `FluentScrollBar` styles, so the blueprint's window subclassing for re-skinning is no longer needed.
- On a theme switch the control only calls `InvalidateMeasure()` once, to correct star-sized columns and header alignment.
- **Row virtualization is re-declared by this library**: the implicit `FluentDataGrid` style does not `BasedOn` the native `DataGrid` style, and the metadata default of `ScrollViewer.CanContentScroll` for `DataGrid` is `False`. Without that setter the control silently falls back to pixel scrolling: 21 s for the first frame of 10k rows and 1 s per frame. The style now sets `ScrollViewer.CanContentScroll="True"` explicitly: measured 71 ms first paint for 10k rows, 11 realized rows, 5 ms per frame.

## FluentGridView

A Fluent tile grid: derived from `ListBox`, panelled by this library’s own `VirtualWrapPanel` (`VirtualizingPanel` + `IScrollInfo`; the blueprint used a realize-everything `WrapPanel`), rounded tiles (88×88, 6 spacing, 6 corner radius by default) that wrap automatically; scroll bars, the mouse wheel, Up/Down/Left/Right/Home/End keyboard navigation and `EnsureVisible` are all handled by the native `Selector` machinery. Matches the blueprint's `FluentGridView`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | `4` (`AddOwner`) | Shell corner radius. |
| TileSize | Size | `88,88` | Target size of a single tile; has a coercion, any width or height below 24 plus NaN and infinity are clamped up to 24 (the same floor as the blueprint). |
| Spacing | double | `6.0` | Tile spacing; negative values, NaN and infinity clamp to 0, capped at `MaxSpacing` = 4096, the blueprint’s own ceiling, beyond which the half-spacing margins would add up to infinity). `VirtualWrapPanel` keeps the `WrapPanel` convention: it has no notion of spacing, so the value is split in half and applied around each container, while a cell advances by “tile width + spacing”. |
| StretchTiles | bool | `true` | Whether tiles fill the whole row; `false` keeps the `TileSize` width. The column count and cell width algorithm matches the blueprint's `ComputeGridMetrics` (DIP is the logical pixel, not multiplied by Scale). |
| TextSelector | Func&lt;object, string&gt; | null | Delegate producing the tile caption; takes precedence over `DisplayMember`. |
| IconSelector | Func&lt;object, SymbolRegular&gt; | null | Delegate producing the tile icon; when it returns `SymbolRegular.Empty` the row is collapsed and not drawn. |
| DisplayMember | string | `string.Empty` | Property path for the caption (dotted paths supported, read through internal reflection). **Does not use native `DisplayMemberPath`**, to avoid conflicting with the custom tile template. |
| ValueMember | string | `string.Empty` | Property path for the value; assignment writes straight through to native `Selector.SelectedValuePath`; `SelectedValue` comes from the native `Selector`. |
| DataSource | object | null (the getter returns the **object you assigned**) | Alias for the blueprint `DataSource`: a plain collection is handed to `ItemsSource`, DataTable / DataSet are flattened through reflection together with `DataMember`; when a value was assigned but no collection can be resolved it throws `InvalidOperationException` the way the blueprint does (the message tells you to use `ItemsSource` directly under WPF), while assigning null simply clears the source. `Browsable(false)`. |
| DataMember | string | `string.Empty` (CLR property) | The blueprint property of the same name, which this class previously lacked and now has: the table to use when the source is a `DataSet`, reading `Tables[name].DefaultView`. Changing the name reparses the `DataSource`, and an unresolvable result throws `InvalidOperationException` as well. |
| ComputedTileWidth | double | `88.0`, read-only | Actual width of each tile under the current layout, consumed by the item container style. |
| ComputedTileHeight | double | `88.0`, read-only | Actual tile height. |
| ComputedTileMargin | Thickness | `3` (that is, `Spacing / 2`), read-only | Outer margin around each tile. |
| ItemsSource / SelectionMode | inherited | same as native | The tile container template has no `ContentPresenter`, so `ItemTemplate` does not change how a tile looks; to change the appearance replace `ItemContainerStyle` (key `FluentGridViewItemStyle`) or override `FluentGridViewItem.PaintTile`. |

Changes to `TileSize` / `Spacing` / `StretchTiles` recompute the metrics and trigger a new layout; changes to `TextSelector` / `IconSelector` / `DisplayMember` immediately rewrite the text and icon of already generated containers.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectedIndexChanged | `EventHandler` | Named to match the blueprint; raised from `OnSelectionChanged` when `SelectedIndex` actually changes (`SelectionChanged` still fires as usual). |
| ItemClicked | `EventHandler<FluentGridViewItemClickEventArgs>` | Raised after the left button is released on a tile; arguments carry `Index` (int, the position) and `Item` (object, the data item). |

`FluentGridViewItemClickEventArgs` has a public constructor `(int index, object item)`; both properties are publicly readable and privately writable.

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| GetItemText | `string GetItemText(object item)` | Caption precedence: `TextSelector` → reflection over the `DisplayMember` path → `ToString()`; null always yields an empty string. |
| GetItemSymbol | `SymbolRegular GetItemSymbol(object item)` | Determined by `IconSelector` only; returns `SymbolRegular.Empty` when unset. |
| RefreshItems | `void RefreshItems()` | Matches the blueprint method of the same name: an own `Items` collection uses `Items.Refresh()`; with an `ItemsSource` attached it is detached and reattached (keeping `SelectedIndex` where possible). |

### Examples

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

// Delegates decide the caption and the icon (call RefreshItems after an in-place change to a bound list)
grid.TextSelector = new Func<object, string>(delegate (object item)
{
    return item == null ? string.Empty : item.ToString().ToUpperInvariant();
});
grid.IconSelector = new Func<object, SymbolRegular>(delegate (object item)
{
    return SymbolRegular.Apps24;
});
```

### Companion type: FluentGridViewItem

An item container derived from `ListBoxItem`; the host writes two properties during `PrepareContainerForItemOverride` and the template renders from them:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| TileText | string | `string.Empty` | Tile caption text (`Browsable(false)`). |
| TileSymbol | SymbolRegular | `SymbolRegular.Empty` | Tile icon symbol; the template collapses the icon row for `Empty`. |

The override point `protected virtual void PaintTile(DrawingContext drawingContext, Rect bounds)` matches the blueprint's `PaintTile`: it draws nothing by default, painting happens beneath the template content and carries no item index (use `Content` to locate your data); replacing `ItemContainerStyle` is the better route for a wholesale appearance change.

### Notes

- Styles: shell `FluentGridViewShellTemplate` (item scrolling, `ScrollViewer.CanContentScroll="True"` — the panel is self-drawn and implements `IScrollInfo`, so the scroll bar counts rows of tiles instead of pixels), item `FluentGridViewItemStyle`, plus a second implicit style so containers written into XAML by hand also get one. The selected state is a 2-wide accent stroke plus a `ControlFillSecondary` background.
- **Items are virtualized now**: `VirtualWrapPanel` generates containers only inside the viewport plus one row of buffer above and below, so the container count tracks the viewport instead of the item count. Measured in a 460×380 viewport: 200/1000/2000/5000 tiles all build 20 containers, 91–117 ms for the first screen and 4.7–5.1 ms per scroll frame; with 3000 tiles in an 860×640 viewport the window stays at 66–72 containers and neither the wrap nor the last row keeps a gap. The old blueprint-style `WrapPanel` built one container per tile, so 5000 tiles meant 5000 containers.
- The panel re-reads the cell metrics from its host on every measure pass (`ComputedCellWidth` / `ComputedCellHeight` / `ComputedTileColumns`) and recomputes them against its own viewport width: the control’s actual width includes padding, border and scroll bar, and laying tiles out against it clips the last column. **If you swap in an item style with variable-sized tiles, set `ItemsPanel` back to `WrapPanel`** — the panel lays a uniform grid, so tiles of different heights overlap.
- Metrics are recomputed on `SizeChanged`, on `ItemsSource` changes, on theme switches and while the panel measures, so `ComputedTileWidth` still reads the default 88 before the first layout.
- `DataSource` now **keeps the object you assigned** (the getter no longer reads `ItemsSource` back) and gained the same-named `DataMember`; assigning something that cannot be resolved into a collection throws `InvalidOperationException`, and the message points out that WPF callers should use `ItemsSource` directly. The same-named alias on `FluentListBox` is more forgiving: an unresolvable source just leaves the list empty.
- The DataTable / DataSet flattening is shared with `FluentListBox` through `FluentListBinding`: this library does not reference `System.Data`, so everything goes through reflection, and `DisplayMember` likewise reads CLR properties by reflection first with `TypeDescriptor` as fallback, which is why dynamic `DataRowView` columns resolve too. A `DataSet` without a `DataMember` enumerates tables rather than rows (as in the blueprint).

## FluentTreeGrid

A tree-shaped multi-column grid: derived from `ListView` and rendered with `ListView` + `GridView`, matching the blueprint's `FluentTreeGrid` (header + expandable multi-column rows + whole-row selection). Column 0 is the tree column (indent + arrow + icon + text) and the rest are ordinary text columns; the flattening algorithm (depth first, expanding only `IsExpanded` subtrees, back-filling parent pointers) is a line-by-line port of the blueprint's `AppendVisible`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Columns | ObservableCollection&lt;FluentTreeGridColumn&gt; | empty collection | Column definitions (matches the blueprint `Columns`); adding or removing columns and changes to a column's `Title` / `TextAlign` trigger `Rebuild()`; a change of `Width` alone only syncs column widths in place. |
| RootNodes | ObservableCollection&lt;FluentTreeGridNode&gt; | empty collection | Root node collection (matches the blueprint `RootNodes`); adding and removing attach/detach hooks automatically and rebuild the visible rows. |
| VisibleRows | ReadOnlyCollection&lt;FluentTreeGridRow&gt; | read-only snapshot view | The currently flattened visible rows (matches the blueprint's `_visibleRows`); a new wrapper is built on every read. |
| SelectedNode | FluentTreeGridNode | null (when no row is selected) | Selected node; assignment looks the node up by reference among the visible rows and, on a hit, positions `SelectedItem` and calls `ScrollIntoView`; a miss is silently ignored. **It still returns the original node while a collapsed parent hides it** (folding is not removal — same rule as the blueprint), and the selected row is restored when the branch opens again; only taking the node out of the tree clears it. `Browsable(false)`. |
| ItemHeight | double | `30.0` | Single-row height (a constant 30 in the blueprint, here a tunable DP). |
| CornerRadius | CornerRadius | `4` (`AddOwner`) | Shell corner radius. |
| ItemsSource | IEnumerable | used internally | Points at the internal flat row collection `_rows` from the constructor; the blueprint has no counterpart, do not assign it. |
| View | GridView | produced by `Rebuild()` | A new `GridView` on every column rebuild, with `ColumnHeaderContainerStyle` set to `FluentTreeGridColumnHeaderStyle`. |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectedNodeChanged | `EventHandler` | Raised after the selected node changes (forwarded from `OnSelectionChanged`); the assignments `Rebuild()` performs internally to restore the selection are suppressed and do not re-raise it. |
| NodeExpandedChanged | `EventHandler` | Raised after a node's `IsExpanded` changes and the visible rows are rebuilt. |

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| Rebuild | `void Rebuild()` | Rebuilds the visible rows and the columns; the selection is preserved by node reference across the rebuild — a node merely hidden by a collapsed parent is kept and reselected when it reappears, and only a node that left the tree is cleared (with the change broadcast). `IsExpanded` and node-collection changes already trigger it; after an in-place change to `Cells` content you must call it yourself. |

### Examples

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

### Companion types

`FluentTreeGridColumn` (plain class, implements `INotifyPropertyChanged`, not a dependency object):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | Column title (`DefaultValue("")`); assigning null is normalized to an empty string. |
| Width | double | `0.0` | Column width (DIP); negative values clamp to 0, **0 means a fill column**, sharing "visible width − border (4) − fixed widths" evenly with the other fill columns, minimum 20 per column. |
| TextAlign | HorizontalAlignment | `HorizontalAlignment.Left` | Text alignment inside the column; `Center` / `Right` map to `TextAlignment` and apply to the column header template as well. |

Constructors: `FluentTreeGridColumn()`, `FluentTreeGridColumn(string title, double width)`.

`FluentTreeGridNode` (implements `INotifyPropertyChanged`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | Text of the first (tree) column. |
| Icon | SymbolRegular | `SymbolRegular.Empty` | Icon of the tree column; `Empty` means nothing is drawn. |
| Tag | object | null | Business data carried along with the node. |
| Cells | List&lt;string&gt; | empty list created in the constructor | Cell text for the columns after the first; column c reads `Cells[c - 1]`, column 0 falls back to `Text`, out of range yields an empty string. |
| IsExpanded | bool | `false` | Expansion state; a change rebuilds the visible rows automatically and raises `NodeExpandedChanged` (the blueprint needed a manual `Rebuild`). |
| Nodes | ObservableCollection&lt;FluentTreeGridNode&gt; | created in the constructor | Child node collection. The instance created by the constructor is a guarded subclass: putting a node into itself or into one of its descendants throws `ArgumentException` (the blueprint's same-named guard), otherwise flattening in `AppendVisible` would recurse around the cycle until the stack overflows. |

Constructors: `FluentTreeGridNode()`, `FluentTreeGridNode(string text, params FluentTreeGridNode[] children)`.

`FluentTreeGridRow` (`sealed`, one row after flattening, the `DataContext` of the row template): `Node` (`FluentTreeGridNode`), `Depth` (int, root is 0), `Text` / `Icon` / `Tag` (pass-through to the node), `IsExpanded` (read/write pass-through to the node), `HasChildren` (bool, controls arrow visibility), `IndentMargin` (`Thickness`, `6 + Depth × 18`), and the method `string GetCellText(int column)` (cell lookup rules as in the blueprint).

`FluentTreeGridChevron` (`Control`): the 14×14 custom-drawn Chevron arrow at the start of a row (expanded `E70D`, collapsed `E76C`); `Width`/`Height` metadata default to 14, `Focusable` defaults to false, cursor is Hand; with no child nodes `MeasureOverride` returns zero so it takes no space, and a left button press only toggles the owning row's `IsExpanded` and consumes the event without changing the selection.

### Notes

- Keyboard semantics follow the blueprint: Up/Down/Home/End move the selection through the native `Selector`; Right (`Key.Right`) expands the current row when it has collapsed children, Left collapses an expanded row, and neither is swallowed for a leaf or an unexpandable row.
- Styles: shell `FluentTreeGridShellTemplate` (fixed header band, opaque `SolidBackgroundFillSecondary` underneath, horizontal offset synchronized in code), row `FluentTreeGridRowItemStyle` (selection is an `AccentFillSecondary` background plus a 3-wide accent bar on the left, one `DividerStroke` at the row bottom), column header `FluentTreeGridColumnHeaderStyle` (36 tall, vertical separators between the remaining columns).
- Cell content is built entirely in code: the tree column = indent + `FluentTreeGridChevron` + `SymbolIcon` + `TextBlock`; the other columns = a `TextBlock` with a left border line, values resolved by an internal `CellTextConverter` (mapping `Node.Cells` by column number, OneWay).
- The selection survives folding: `Rebuild()` clears `SelectedNode` and raises `SelectedNodeChanged` only when the selected node **leaves the tree**. A node hidden by a collapsed parent is kept, with no broadcast (firing an empty selection here would make hosts drop their filter/detail context and never recover on re-expand); once the node reappears, `SelectedItem` is pointed back at its row.
- The header parts are named `TreeGridHeaderScroll` / `TreeGridListScroll`, and the whole table is rebuilt when a row object's `IsExpanded` changes, so change data through the `RootNodes` / `Nodes` collections and node properties, never by touching `ItemsSource` directly.
- **Rebuilds are coalesced for pure adds**: on `RootNodes` / `Nodes`, an `Add` batches the full rebuild into one pass at the end of the dispatcher turn. Firing it per insertion made N adds O(N^2) - measured 165 s for 10k root nodes, now 8 ms for the same volume. Entry points that must read rows immediately (`VisibleRows`, assigning `SelectedNode`, `FindRow`, template application) flush the pending rebuild first; **removals still rebuild synchronously** so the "selected node left the tree" broadcast is never deferred.

## FluentTransfer

A two-list transfer box: derived from `Grid`, consisting of two `FluentListBox` instances plus a middle column of `FluentButton`s, moving items back and forth between the source and the target list in batches. Unlike `FluentCheckedListBox`, which expresses the result through checks, this one expresses the result by *moving*, so the right-hand list *is* the result and reading `TargetItems` yields the final collection.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SourceItems | IList | `null` (getter falls back to a built-in empty list) | Entries of the source column (the blueprint's `Items`); the DP is marked `BindsTwoWayByDefault`. Assigning an `IsReadOnly` or fixed-length collection copies it internally into a movable `List<object>`; assigning null returns to the built-in list. |
| Items | IList | forwards to `SourceItems` | The same-named alias of the blueprint's `Items`: both reads and writes go straight to `SourceItems` (the blueprint's `Items` is the available side, while the selected side keeps the native name `TargetItems`). A plain CLR property, `[Browsable(false)]` and hidden from the designer, so it takes no part in data binding or XAML implicit collections; use `SourceItems` in those two cases. |
| TargetItems | IList | `null` (as above) | Entries of the target column; behaves like `SourceItems`. |
| SourceTitle | string | `UiText.Get("Available")`: literal Chinese `"可选项"`, `"Available"` otherwise | Source column title, with `" (count)"` appended automatically at draw time; an empty string yields no text at all (no count shown). The default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md). |
| TargetTitle | string | `UiText.Get("Selected")`: literal Chinese `"已选项"`, `"Selected"` otherwise | Target column title, with the same count suffix. Same culture-resolved default. |
| CanMultipleSelect | bool | `true` | Whether Ctrl multi-selection is allowed in both lists; `true` maps to `SelectionMode.Extended`, `false` to `Single`. Batch moves stay available when off. |
| ShowAllButtons | bool | `true` | Whether the two "move all" buttons are shown; when `false` the corresponding buttons get `Visibility` `Collapsed`. |
| SelectedSourceItems | IList | read-only snapshot | Currently selected items of the source column, in list order; empty when nothing is selected. |
| SelectedTargetItems | IList | read-only snapshot | Snapshot of the currently selected items of the target column. |

Layout constants (`public const double`): `TitleHeight = 24`, `ButtonColumnWidth = 44`, `ColumnGap = 8`, `EdgePadding = 8`, `ButtonHeight = 30`, `ButtonGap = 6`, `ListMinWidth = 60`, `PreferredWidth = 520`, `PreferredHeight = 260`. `MeasureOverride` asks for 520×260 when the available size is infinite (NaN/∞), otherwise it fills the given area.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| Transferred | `EventHandler<FluentTransferEventArgs>` | Raised after the move is committed and the outgoing column's selection is cleared; nothing is raised when no item is selected, except that "move all" fires even when the source column is empty (blueprint behavior). |

`FluentTransferEventArgs`: `Items` (`IList`, the items moved this time, in their order in the new list), `Direction` (`TransferDirection`). The `TransferDirection` enum: `Forward` (source → target), `Back` (target → source).

### Methods

| Method | Description |
| --- | --- |
| `void MoveSelected()` | Moves the selected items of the source column to the top of the target column; with nothing selected it does nothing and does not raise `Transferred`. |
| `void MoveAll()` | Appends every item of the source column, in order, to the end of the target column. |
| `void MoveSelectedBack()` | Moves the selected items of the target column to the top of the source column. |
| `void MoveAllBack()` | Appends every item of the target column, in order, to the end of the source column. |

### Examples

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

### Notes

- `SourceItems` / `TargetItems` are **live references**: the buttons add and remove entries in the very list you passed in, not a copy, so your own `List<T>` is modified by a move.
- The move algorithm is copied from the blueprint: selected items are picked out by index in **descending** order and `Insert(0, item)`-ed one by one at the head of the other side, so a batch keeps its original relative order; "move all" appends in source-column order to the end of the other side.
- Collection refresh strategy: when the data source implements `INotifyCollectionChanged` (such as `ObservableCollection<T>`) the view refreshes itself; for a plain `List<T>` an in-place add or remove is surfaced by reattaching `ItemsSource` once.
- Both sides are real `FluentListBox` instances (32 DIP row height, card shell), and their caption mechanism is the one the list family uses: an explicit `ItemTemplate` / `ItemTemplateSelector` > `TextSelector` > `DisplayMemberPath` > `ToString()`. This control, however, forwards none of those three entry points to its inner lists, and the two `FluentListBox` instances are not exposed either, so in practice rows still render through the item's `ToString()`; the item-related surface it does expose is `Items` / `SourceItems` / `TargetItems` plus the two titles. Use a standalone list-family control when rows need member- or delegate-based text or a custom appearance.
- The four middle buttons are `FluentButton`s with the `ControlAppearance.Secondary` appearance, icons `ArrowRight24`, `ArrowStepOver20`, `ArrowLeft24`, `ArrowStepBack20` in that order, `IsTabStop = false`; keyboard focus belongs to the two lists.
- Title color alternates between `TextFillPrimary` and `TextFillDisabled` with `IsEnabled` and is re-fetched automatically when the theme changes.

## FluentPagination

A page navigation bar: a custom-drawn control derived from `Control`. The whole button group is right-aligned (previous/next arrows + page buttons), collapsed into ellipses when there are more pages than fit, with an optional "first item-last item / total" summary on the left. All colors come from the theme palette (drawn in `OnRender`), and the control repaints itself on a theme switch.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| DataCount | int | `0` | Total number of paged items; coercion clamps to non-negative; a change reclamps `PageIndex` and repaints. |
| PageSize | int | `10` | Items per page; values below 1 clamp to 1; a change behaves as above. |
| PageIndex | int | `1` | Current page number, 1-based (`DefaultProperty`). An out-of-range assignment first writes the clamped value back and only raises the event in the second callback, so callers never observe an invalid page number. |
| MaxPageButtons | int | `5` | Page button cap: while the total page count is ≤ this value + 2 every page number stays flat, beyond that the list collapses into ellipses; values below 1 clamp to 1. |
| ShowSummary | bool | `true` | Whether the "first item-last item / total" text is drawn to the left of the buttons; with `DataCount` 0 it reads `0-0 / 0`. |
| PageCount | int | read-only computed property | `Math.Max(1, (DataCount + PageSize - 1) / PageSize)`, `Browsable(false)`, not serialized. |

Size constants: `PreferredWidth = 460`, `PreferredHeight = 38` (requested when the available space is infinite); button height 30, spacing 6, ellipse slot width 22, page-button slot padding 16 on each side, glyph 12.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| PageIndexChanged | `EventHandler<FluentPaginationEventArgs>` | Raised after the page number actually changes (from a click, the keyboard or a property assignment alike). |

`FluentPaginationEventArgs`: `PageIndex` (int, the page after the change, 1-based), `PageCount` (int, total pages for the current data size). The constructor is internal, so only the control can produce the arguments.

### Methods

| Method | Description |
| --- | --- |
| `void GoPrevious()` | Goes to the previous page; no effect on the first page (writes `PageIndex - 1` and lets the clamp handle it). |
| `void GoNext()` | Goes to the next page; no effect on the last page. |

The virtual method `protected virtual void OnPageIndexChanged(FluentPaginationEventArgs e)` lets derived classes intercept.

### Examples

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

### Notes

- The control only decides "which page are we on"; slicing the data is yours to do in `PageIndexChanged`.
- Collapse rules: when the total page count is ≤ `MaxPageButtons + 2`, every page number is laid out flat; otherwise the first page, an ellipse, a sliding window of `MaxPageButtons − 2` pages centered on the current one, an ellipse, and the last page. The ellipses are placeholders and are not clickable.
- The button group as a whole is right-aligned; the summary is drawn in the leftover space to its left (leaving 12 DIP before the first button) and is simply clipped rather than abbreviated when it does not fit, so with the default parameters a width of at least 560 is recommended, otherwise "1-10 / 437" is cut off.
- On the first page the previous arrow and on the last page the next arrow are grayed out and stop responding to clicks; the current page button is a solid accent block with `SemiBold` text.
- Keyboard: once focused, Left/Right step a page back or forward and Home/End jump to the first/last page; the outer focus ring is drawn only after focus was moved with the keyboard (set in `OnKeyDown`). A mouse click takes effect only when the press and the release happen on the same button.
- That self-drawn ring is the only focus frame: the constructor pins `FocusVisualStyle` to a local `null`, and a local value outranks style setters, so neither a host style nor a later theme dictionary can slip the framework's dotted adorner in. A mouse click (which calls `Focus()` internally) therefore leaves no frame behind; only Tab-in draws one.

## FluentPropertyGrid

A reflection-driven property editing grid: derived from `Control`. Assign any object to `SelectedObject` and the row table is built from `TypeDescriptor.GetProperties` — category headers (collapse triangle + count) and "name / value" two-column property rows, a toolbar on top (categorize / alphabetical toggle plus refresh), a description pane at the bottom showing "category | display name" and the `DescriptionAttribute`, with writes landing straight on the object's properties. Matches the blueprint's `FluentPropertyGrid`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedObject | object | `null` | The target instance whose public properties are listed and edited (`DefaultProperty`). Changing the object ends the edit, clears the selection and rebuilds the row table. |
| SortMode | FluentPropertyGridSortMode | `Categorized` | `Categorized` groups by `CategoryAttribute` (category names ordered, within a group ordered by display name, headers collapsible); `Alphabetical` has no groups and lays rows out flat by display name (compared with `OrdinalIgnoreCase`). |
| ShowToolbar | bool | `true` | Whether the toolbar band on top (26 tall) is shown. |
| ShowHelp | bool | `true` | Whether the description pane at the bottom (44 tall) is shown. |
| IsReadOnly | bool | `false` | Makes the whole grid read-only, layered on top of each property's own read-only state; a change ends the edit first, then refreshes the read-only state of every row. |
| SplitterPercent | int | `42` | Percentage of the control width taken by the name column, coerced into `MinSplitterPercent`(20) through `MaxSplitterPercent`(80); dragging `PART_Splitter` rewrites it live, and binding it two-way remembers the ratio. |
| LabelPixelWidth | double | read-only, initial `MinimumLabelWidth`(70) | Current pixel width of the name column = `Math.Max(70, round(ActualWidth × SplitterPercent / 100))`; the row template and the splitter align the two columns from it. |
| HelpTitle / HelpDescription | string | `string.Empty` | Read-only, for template binding: the selected property's "category \| display name" and its description text; empty when no property row is selected. |
| RowCount | int | read-only | Number of currently visible rows, category headers included. |
| SelectedProperty | string | read-only, empty string when nothing is selected | Display name (`DisplayName`) of the selected property. |
| DataContext | object | `null` | Inherited from `FrameworkElement`. This control exposes no `ItemsSource`: the row table is generated in an internal `ObservableCollection<FluentPropertyGridRow>` and handed to `PART_Items` in the template, so `SelectedObject` is the only data entry point. |

The `FluentPropertyGridSortMode` enum: `Categorized`, `Alphabetical`.

Constants (`public const`): `ToolbarHeight = 26`, `HeaderRowHeight = 24`, `PropertyRowHeight = 23`, `HelpHeight = 44`, `MinimumLabelWidth = 70`, `MinSplitterPercent = 20`, `MaxSplitterPercent = 80`; template part names `PartItems = "PART_Items"`, `PartScroll = "PART_Scroll"`, `PartSplitter = "PART_Splitter"`, `PartCategorizedButton`, `PartAlphabeticalButton`, `PartReloadButton`, `PartEditorHost = "PART_EditorHost"`. The style additionally sets `MinHeight = 120`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| PropertyChanged | `EventHandler<FluentPropertyGridValueChangedEventArgs>` | Raised after a property write succeeds (`DefaultEvent`). Shares its name with `System.ComponentModel.PropertyChanged`, so use the fully qualified name when subscribing from outside. |

`FluentPropertyGridValueChangedEventArgs`: `PropertyName` (string, the display name `DisplayName` of the property written), `OldValue` (object, the value before the write), `NewValue` (object, the value written successfully).

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| Reload | `void Reload()` | Re-reads every value from the object, keeping category collapse state and the selection (commits and ends the edit first, then rebuilds the row table). |
| ExpandAll | `void ExpandAll()` | Clears the collapsed set and rebuilds; in alphabetical mode the collapsed set is still maintained, just not visible. |
| CollapseAll | `void CollapseAll()` | Adds every current category header to the collapsed set and rebuilds. |
| SelectProperty | `bool SelectProperty(string name)` | Selects a property by display name or CLR member name (case-insensitive) and scrolls it into view; returns true when found. |

### Examples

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
    [Category("General"), DisplayName("Auto save"), Description("Save drafts at an interval.")]
    public bool AutoSave { get; set; }

    [Browsable(false)]
    public string InternalKey { get; set; }

    [Category("General"), Description("Formatting applied before saving.")]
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

### Companion type: FluentPropertyGridRow

The row model generated inside the control (`sealed`, implements `INotifyPropertyChanged`, `ToolboxItem(false)`); a row is either a category header or a property row, and it is the `DataContext` of the row `DataTemplate`:

| Member | Type | Description |
| --- | --- | --- |
| IsHeader | bool, read-only | Whether this is a category header row (a null descriptor means a header). |
| Title | string, read-only | Category name (property rows use it for the category they belong to). |
| Descriptor | PropertyDescriptor, read-only | The property descriptor; reflection-based reads and writes go through it. Null on a category header row. |
| DisplayName / CategoryName / DescriptionText | string, read-only | Taken from the descriptor's display name, category and description respectively. |
| ValueText | string | Text of the value column; `{not available}` when the read fails, `(null)` for null, "N item(s)" for an array, otherwise the invariant-culture string from the type converter. The setter is internal. |
| IsNonDefault | bool | Whether the current value deviates from the default (`ShouldSerializeValue`); when true the name is bold. |
| IsReadOnlyRow | bool | Whether this row is non-editable (the property itself is `ReadOnly`, or the whole grid is `IsReadOnly`). |
| IsSelected / IsEditing / IsExpanded | bool | Selection band, editing state (switches value text against editor visibility), category header expansion (internally the negation of the `_collapsed` set). |
| ItemCount / CountText | int / string | Number of properties in the category and the count text in the form `(3)` (the blueprint never drew the count; this library adds it). |
| ChevronGlyph | string, read-only | Collapse triangle glyph: `ChevronDown24` when expanded, `ChevronRight24` when collapsed. |

### Editors and the commit chain

- The inline editor is chosen by property type (`CreateEditor`): `bool` → `FluentCheckBox`, an enum → `FluentComboBox` (items from `Enum.GetNames`), `DateTime` → `FluentDatePicker`, `TimeSpan` → `FluentTimePicker`, numeric types (`int` / `long` / `short` / `byte` / `uint` / `ulong` / `ushort` / `sbyte` / `double` / `float` / `decimal`) → `FluentNumberBox`, any other type convertible from `string` → `FluentTextBox`; when nothing matches, no editor is produced (the row cannot be edited inline). Editor height is squeezed to `Math.Max(18, PropertyRowHeight - 2)`.
- The value is loaded into the editor first (`LoadEditor`) and only then are the commit handlers attached, so assignment is not mistaken for an edit. Commit entry points: a check or a drop-down selection commits immediately (dispatched through the `Dispatcher`), text editors commit on Enter and cancel on Esc, losing focus commits; while a drop-down or picker popup is open (`IsDropDownOpen`) losing focus does not commit.
- The write path: read the old value first, then `SetValue`; when text or number parsing fails the editor stays, the content is selected for a retry and the stroke flashes red (`SystemFillCritical`, restored after 1200 milliseconds); an exception from a setter does not crash, the old value is kept and the stroke flashes the same way, and the failure is returned so the editor stays in place. After success the row's text and bold state are refreshed, the description pane is updated and `PropertyChanged` is raised.
- Row hit semantics (`OnPreviewMouseLeftButtonDown`): a click on a toolbar button or on the splitter is handed straight back to the control; a click on a category header toggles collapse; on a property row the name/value boundary is decided by `LabelPixelWidth` — the value side opens the editor, and clicking the name side of a `bool` row toggles it directly (when the write fails, the editor opens instead so the failure is visible).
- Keyboard: Up/Down move the selection (and call `BringIntoView`), Left collapses the category of the selected row, Right expands the selected category, Enter / F2 start editing, Space collapses a category or toggles a bool, Esc cancels the edit.
- After a grouping switch or a rebuild the selection is restored by "the selected property descriptor" (the blueprint restored by row number, which drifts once categories collapse); scrolling is handled by `FluentScrollViewer`, and the two-column splitter is a `GridSplitter` overlaid on the rows.

### Notes

- The styles are collected in `Themes/Controls/FluentProperty.xaml`: toolbar icon buttons `FluentPropertyGridToolToggleStyle` / `FluentPropertyGridToolButtonStyle`, splitter `FluentPropertyGridSplitterStyle`, row template `FluentPropertyGridRowTemplate`. The glyphs of the three toolbar buttons are written by code (`AppsListDetail24`, `TextSortAscending24`, `ArrowClockwise24`) for categorize, alphabetical and refresh respectively.
- Filtering comes entirely from reflection metadata: properties marked `BrowsableAttribute(false)` (`IsBrowsable`) never enter the row table, `CategoryAttribute` decides grouping, `DisplayNameAttribute` / `DescriptionAttribute` decide the display name and the description pane text, and `ReadOnlyAttribute` disables editing on the row and grays it out.
- Disabling the control as a whole drops the shell opacity to 0.5 in the template.
- Value text and editor are mutually exclusive: while `IsEditing` is true the value text is hidden and `PART_EditorHost` is shown, and the editor is attached into that host by code.

## FluentTimeline

A vertical timeline (the blueprint `WinformUi` has no counterpart; this control is an addition of this library): approval flows, operation logs, shipment tracking — any "set of events arranged in time order". Derived from `System.Windows.Controls.ItemsControl`, with the item container being `FluentTimelineItem` from the same file (itself derived from `ContentControl`); both styles live in `Themes/Controls/FluentMisc.xaml`, a different dictionary from this chapter's list family.

### FluentTimeline properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| ColumnGap | double | 12 (`FluentTimelineItem.DefaultColumnGap`) | Horizontal gap between the node column and the content column of every item, pushed down to each item that does not set its own gap; NaN and negative values collapse to 0, values above `FluentTimelineItem.MaxColumnGap` (512) clamp to 512. Identifier `ColumnGapProperty`. |
| ShowConnector | boolean | true | Whether the vertical connector line is drawn; turning it off leaves each row with only its own node, and the same-named property is likewise pushed to each item. Identifier `ShowConnectorProperty`. |

The `ItemsControl` members inherited from the base class — `Items` / `ItemsSource` / `ItemContainerStyle` / `DisplayMemberPath` / `ItemTemplate` — work as usual. Container rule: `IsItemItsOwnContainerOverride` accepts `FluentTimelineItem` — items written directly into `Items` are used as-is, while a plain object gets wrapped into one item with the object itself placed in `Content` (in that case `Content` is not pointed back at the item, avoiding infinite logical-tree nesting). After `OnItemsChanged` the last-item marker is re-sent.

### FluentTimelineItem properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Header | string | `string.Empty` | The item's main title (e.g. "Department manager approved"), rendered with `BodyLargeFontSize` + `SemiBold`; the row collapses when the string is empty. Identifier `HeaderProperty`. |
| Label | string | `string.Empty` | A short moment or stage label drawn in small type above the title (`CaptionFontSize` + `TextFillTertiaryBrush`); the row collapses when the string is empty. Identifier `LabelProperty`. |
| Description | string | `string.Empty` | The description body, word-wrapped automatically, `TextFillSecondaryBrush`; the row collapses when the string is empty. Identifier `DescriptionProperty`. |
| Icon | object | null | The icon inside the node (a `SymbolIcon` or any visual element), carried by the library's shared icon host style; when empty the node is just a dot. Identifier `IconProperty`. |
| State | FluentTimelineState | `FluentTimelineState.Default` | The node state, which decides the colors taken; see the table below. Identifier `StateProperty` (`AffectsRender`). |
| IsLast | boolean | false | Whether this is the last item: when true the vertical line no longer continues downward. Maintained by `FluentTimeline`, normally no need to set it by hand. Identifier `IsLastProperty`. |
| ShowConnector | boolean | true | Whether a connector line is drawn below this item; the parent's switch of the same name overrides it. Identifier `ShowConnectorProperty`. |
| ColumnGap | double | 12 | The gap between the node column and the content column of this item, clamped to 0–512; takes effect when the parent has not overridden it. Identifier `ColumnGapProperty`. |
| NodeSize | double | 14 (`DefaultNodeSize`) | Diameter of the node dot (DIP), clamped to 6–`MaxNodeSize` (64); NaN falls back to the default. Identifier `NodeSizeProperty`. |
| Content | object | null | The XAML content property (`[ContentProperty("Content")]`): holds custom content such as attachments or approvers, drawn below the description (6 at the top edge); the row collapses when null. |
| Padding | Thickness | `0,0,0,16` | Inherited from `Control`: the item spacing acts only on the content column, and the connector line still passes through that gap, so widening the spacing never tears the line. |

Public constants (`FluentTimelineItem`): `DefaultNodeSize` = 14, `MaxNodeSize` = 64, `DefaultColumnGap` = 12, `MaxColumnGap` = 512.

Enum `FluentTimelineState`:

| Member | Meaning | Node colors |
| --- | --- | --- |
| Default | Neutral event | Grey dot `ControlFillTertiaryBrush` |
| Current | Step in progress | `AccentFillDefaultBrush` + a 3 DIP `AccentFillSecondaryBrush` halo |
| Done | Completed | Green dot `SystemFillSuccessBrush` |
| Failed | Failed / rejected | Red dot `SystemFillCriticalBrush` |

### Examples

```xml
<ui:FluentTimeline ColumnGap="14">
    <ui:FluentTimelineItem Label="2026-12-15 09:12"
                           Header="Request submitted"
                           Description="Zhang San submitted the Leave Request form"
                           State="Done" />
    <ui:FluentTimelineItem Label="2026-12-16 14:40"
                           Header="Department manager approved"
                           State="Done" />
    <ui:FluentTimelineItem Label="2026-12-17 09:30"
                           Header="HR review in progress"
                           State="Current">
        <ui:FluentButton Content="Expedite" Appearance="Secondary" />
    </ui:FluentTimelineItem>
    <ui:FluentTimelineItem Header="Archive" Description="Waiting for the previous step" />
</ui:FluentTimeline>

<!-- Data-driven: plain objects go into Items, fields bind through ItemContainerStyle -->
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
    Header = "Request submitted",
    Description = "Zhang San submitted the Leave Request form",
    State = FluentTimelineState.Done
});
timeline.Items.Add(new FluentTimelineItem
{
    Header = "HR review in progress",
    State = FluentTimelineState.Current,
    Icon = new SymbolIcon { Symbol = SymbolRegular.Clock24 },
    Content = new FluentButton { Content = "Expedite" }
});

// The control maintains the last-item marker itself: append a new item at runtime and the previous item's vertical line reconnects automatically
timeline.Items.Add(new FluentTimelineItem { Header = "Archive" });
panel.Children.Add(timeline);
```

### Notes

- The item template is a three-column `Grid`: the node column (width = `NodeSize`), a spacer column (a placeholder element with width = `ColumnGap`) and the content column (`*`). The node column is further split into two rows: the first row holds the node capsule, the second the connector line (2 DIP wide, 2 at the top edge so it separates slightly from the node, `DividerStrokeDefaultBrush`, vertically stretched).
- The connector line runs to the item's bottom edge, so the segments of adjacent items meet head-to-tail with no gap in between; the segment collapses when `IsLast` or `ShowConnector = false`.
- The parent push only overrides items "the host did not set by hand": the test is that the property has no local value, or its current value exactly equals the value pushed in the previous round (accounted by the internal fields `PushedGap` / `PushedConnector`, not part of the public API). So a `ColumnGap` / `ShowConnector` explicitly written on the item is kept, while a second change of the parent's switch still propagates.
- The node is a capsule with `CornerRadius="1000"` (which WPF clamps into a perfect circle), and `Icon` is carried by the library's shared icon host style, so a `SymbolIcon`, an image or any visual element all work.
- Colors and font sizes all come from theme tokens (`DynamicResource`): the body text defaults to `BodyFontSize` + `TextFillPrimaryBrush`, the title uses `BodyLargeFontSize`, the moment label uses `CaptionFontSize`; switching light / dark themes takes effect immediately.
- Items have `Focusable = false` and `HorizontalContentAlignment = Left`, `FluentTimeline` itself does not take focus either, the `ItemsPanel` is a vertical `StackPanel` and the whole block expands to its natural content height — with many items in a limited area, wrap it in a `FluentScrollViewer` yourself.
- Disabling a single item drops the whole block to 45% opacity (a template trigger), and the connector line fades along with it.
- Division of labour with `FluentStepBar`: the step bar stresses "how many steps in total, which step are we on", with a fixed sequence and usually no timestamps; the timeline stresses "when each step happened, who did it and what the outcome was", with irregular counts and intervals.

## FluentLogView

A structured log view (the blueprint `WinformUi` has no equivalent, so this is an addition): one `FluentLogEntry` per row, with a fixed column order of "row number (optional) + timestamp + level capsule + source + message", plus level filter chips, keyword search, follow-the-bottom, an unread chip, trimming at the retention limit, copy and export. Source: `Controls/Data/FluentLogView.cs` (with `FluentLogEntry.cs` / `FluentLogSurface.cs` / `FluentLogPipeline.cs` alongside), styles in `Themes/Controls/FluentLog.xaml`, marked `[ToolboxItem(true)]`, `[DefaultProperty("Entries")]`, `[DefaultEvent("EntryActivated")]`.

**It does not derive from `ItemsControl`**: `FluentLogView : System.Windows.Controls.Control`, and the row surface is the internal `LogRowSurface` (a `FrameworkElement` that paints only the rows inside the viewport band) placed in the content slot of a `FluentScrollViewer`. A log control normally keeps thousands to hundreds of thousands of entries resident, and building one element per row would push all of that memory and virtualization cost onto WPF, while a row only needs "equal height + four text spans". Row numbers, hover, selection, drag-selection and keyboard navigation are therefore all painted and managed by the control itself. Eight public types: `FluentLogView`, `FluentLogEntry`, `FluentLogLevel`, `FluentLogLevels`, `FluentLogSearchFields`, `FluentLogExportFormat`, `FluentLogEntryEventArgs` / `FluentLogEntryEventHandler`, `FluentLogTrimmedEventArgs`, plus the two pipelines `FluentLogTraceListener` and `FluentLogWriter`.

### FluentLogView properties

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Entries | IEnumerable | null | Entry source (a sequence of `FluentLogEntry`). Assigning a one-shot snapshot recomputes the whole table; binding a mutable collection also subscribes to `INotifyCollectionChanged`, so entries the host adds show up on their own. Identifier `EntriesProperty`. |
| VisibleLevels | FluentLogLevels | `FluentLogLevels.All` | Level filter bit mask, two-way with the toolbar chips: change it in code and the chips light up or dim, click a chip and it follows. Identifier `VisibleLevelsProperty`. |
| SearchText | string | `string.Empty` | Search keyword, case-insensitive; an empty string means no filtering. Identifier `SearchTextProperty`. |
| SearchIn | FluentLogSearchFields | `FluentLogSearchFields.All` | Which fields the keyword matches (message / source / both). Identifier `SearchInProperty`. |
| IsAutoScroll | boolean | true | Whether to follow the newest entry. **Two-way binding is on by default**: the control sets it to `false` when the reader scrolls up, and back to `true` when the viewport returns to the bottom or the unread chip is clicked. Identifier `IsAutoScrollProperty`. |
| MaxEntries | int | 5000 | Resident entry cap; overflow is trimmed from the oldest end. 0 and negatives are coerced to 1. Identifier `MaxEntriesProperty`. |
| RowHeight | double | 24 (`FluentLogView.DefaultRowHeight`) | Row height in DIP, clamped to 14-64; NaN and infinities fall back to the default. Equal height is what makes virtualization possible, so do not expect per-row sizing. Identifier `RowHeightProperty`. |
| CornerRadius | CornerRadius | 4 (`new CornerRadius(4)`) | The control's own corner value, consumed by the template when it paints background and border. Identifier `CornerRadiusProperty`. |
| ShowLevelBadge | boolean | true | Whether to paint the level capsule (TRC / DBG / INF / WRN / ERR / FTL). Identifier `ShowLevelBadgeProperty`. |
| ShowTimestamp | boolean | true | Whether to paint the timestamp column. Identifier `ShowTimestampProperty`. |
| TimestampFormat | string | `"HH:mm:ss.fff"` | Timestamp format string, rendered with `CultureInfo.CurrentCulture`; an empty format falls back to this default. Identifier `TimestampFormatProperty`. |
| ShowSource | boolean | true | Whether to paint the source column (an entry with an empty `Source` leaves no hole). Identifier `ShowSourceProperty`. |
| SourceColumnWidth | double | 120 | Source column width in DIP, clamped to 0-4096; non-finite values and negatives collapse to 0. Identifier `SourceColumnWidthProperty`. |
| ShowRowNumbers | boolean | false | Whether to paint row numbers. Numbers count "trimmed entries + resident index", so they stay aligned with the real log sequence after trimming. Identifier `ShowRowNumbersProperty`. |
| Monospace | boolean | true | Message column uses the monospaced family (`FluentPainting.Mono`); row numbers and timestamps are monospaced regardless. Identifier `MonospaceProperty`. |
| ColorizeMessage | boolean | true | Colour the message body by level (off means a uniform `TextFillPrimaryBrush` and only the capsule keeps its colour). Identifier `ColorizeMessageProperty`. |
| AlternatingRows | boolean | false | Alternating faint band in `ControlAltFillTertiaryBrush`. Off by default: level coloring already separates rows. Identifier `AlternatingRowsProperty`. |
| ShowToolbar | boolean | true | Whether the toolbar is visible (chips + search + follow / copy / clear + status line). Ignored when the template has no `PART_Toolbar`. Identifier `ShowToolbarProperty`. |
| EmptyMessage | string | `string.Empty` | Placeholder text, defaulting to the `UiText` key `LogEmpty` (`暂无日志` / `No log entries`). <!--lang--> Identifier `EmptyMessageProperty`. |

### Read-only state

| Property | Type | Notes |
| --- | --- | --- |
| VisibleCount | int | Rows currently passing the filter (`VisibleCountProperty`, read-only dependency property). |
| TotalCount | int | Resident entry total, unaffected by filtering (`TotalCountProperty`). |
| UnreadCount | int | Entries that arrived after the viewport left the bottom (`UnreadCountProperty`); reset by the unread chip or `ScrollToEnd()`. |
| TrimmedCount | int | Cumulative entries dropped because of `MaxEntries` (`TrimmedCountProperty`). |
| SelectedIndex | int | Row index of the single selection (display order), -1 for multi-select or nothing (`SelectedIndexProperty`). |
| SelectedItem | FluentLogEntry | The entry behind `SelectedIndex` (`SelectedItemProperty`). |
| SelectedIndexes | IList&lt;int&gt; | A copy of the selected row indices (visible order); a new list each call, mutating it does not affect the control. |
| VisibleEntries | IList&lt;FluentLogEntry&gt; | Reference list of the currently displayed entries, in painted order. |
| SelectedEntries | IList&lt;FluentLogEntry&gt; | The selected entries. |

### Enums

`FluentLogLevel` — the ordinals match the default level names of Serilog / NLog; this library depends on no logging framework and borrows the semantics only for coloring and labels:

| Member | Capsule / export tag | Text colour | Capsule background |
| --- | --- | --- | --- |
| Trace | TRC | `TextFillDisabledBrush` | `SubtleFillTertiaryBrush` |
| Debug | DBG | `TextFillTertiaryBrush` | `SubtleFillTertiaryBrush` |
| Info | INF | `SystemAccentColorPrimaryBrush` | `SystemFillAttentionBackgroundBrush` |
| Warn | WRN | `SystemFillCautionBrush` | `SystemFillCautionBackgroundBrush` |
| Error | ERR | `SystemFillCriticalBrush` | `SystemFillCriticalBackgroundBrush` |
| Fatal | FTL | `SystemFillCriticalBrush` + semi-bold weight | `SystemFillCriticalBackgroundBrush` |

`FluentLogLevels` (`[Flags]`, bit value = `1 << (int)FluentLogLevel`):

| Member | Value | Use |
| --- | --- | --- |
| None | 0 | Hide everything (the status line reads `0 of N entries`; handy to freeze the screen) |
| Trace / Debug / Info / Warn / Error / Fatal | 1 / 2 / 4 / 8 / 16 / 32 | Single-level switches, one per chip |
| DebugAndUp | Debug \| Info \| Warn \| Error \| Fatal | Day-to-day development |
| InfoAndUp | Info \| Warn \| Error \| Fatal | Typical production default |
| WarnAndUp | Warn \| Error \| Fatal | Only suspicious traffic |
| ErrorsOnly | Error \| Fatal | Only failures |
| All | all six bits | The default |

`FluentLogSearchFields` (`[Flags]`): `Message` = 1, `Source` = 2, `All` = 3 — decides whether the keyword hits the message body, the source name, or both.

`FluentLogExportFormat`: `PlainText` (one `HH:mm:ss.fff [INFO] source: message` line per entry, with the exception type appended as `⟵ TypeName` and its full text on a following line) and `Csv` (header `timestamp,level,source,message,exception`, commas and quotes escaped per RFC 4180).

### FluentLogEntry

An immutable entry (`sealed`) with three constructors: `(level, message)`, `(level, message, source)` and `(level, message, source, exception, timestamp)` — the last one is for hosts that supply their own timestamps, such as replaying history from a file.

| Property | Type | Notes |
| --- | --- | --- |
| Level | FluentLogLevel | The level. |
| Message | string | Message body, never null (empty string when no text was given). |
| Source | string | Source, never null (empty string when absent). |
| Exception | Exception | Associated exception, null when there is none; the row shows only the type name, the full text lives in the hover tooltip and exports. |
| ExceptionText | string | `ToString()` of the exception; empty string when there is none. |
| Timestamp | DateTime | Entry timestamp (local time unless the host passed another value). |

Methods: `TimestampText(string format)` / `TimestampText(string format, CultureInfo culture)` for timestamp text; `ToString()` returns the same `HH:mm:ss.fff [INFO] source: message` line as a plain-text export. Newlines, carriage returns and tabs inside the message are flattened to spaces before painting and exporting, so one stack trace never breaks the row grid.

### Methods

| Method | Notes |
| --- | --- |
| `Trace / Debug / Info / Warn / Error / Fatal(string message, string source = null, Exception exception = null)` | Shortcuts for the six levels, timestamped with the current local time. |
| `Append(FluentLogLevel level, string message, string source = null, Exception exception = null)` | Shortcut with an explicit level. |
| `Append(FluentLogEntry entry)` | Appends a ready entry. Calls from non-UI threads are marshalled onto the UI thread, so background producers need no dispatcher dance; a null `entry` is ignored. |
| `AppendRange(IEnumerable entries)` | Bulk append with a single recompute, meant for loading history at startup. |
| `Clear()` | Empties the view. When `Entries` is the host's own mutable collection, its items are removed too (otherwise the next recompute brings them all back). |
| `CountFor(FluentLogLevel level)` | How many resident entries have that level (independent of filtering). |
| `EntryAt(int rowIndex)` | The entry on a row, null when out of range; index is display order. |
| `GetVisibleText()` / `GetSelectedText()` | Multi-line text of the visible / selected rows, identical to the plain-text export. |
| `CopySelectedToClipboard()` / `CopyVisibleToClipboard()` | Copy the selection / every row passing the filter; the former does nothing with no selection. |
| `ExportTo(string path)` / `ExportTo(string path, FluentLogExportFormat format)` | Writes the filtered rows (UTF-8 with signature so Excel reads CJK on double-click), returns the row count. |
| `ScrollToEnd()` | Scrolls to the newest row, clears `UnreadCount`, hides the chip and re-engages following. |
| `BringEntryIntoView(FluentLogEntry entry)` | Scrolls an entry into view and selects it; does nothing when the entry is filtered out or absent, returns whether it hit. |
| `SelectAllVisible()` / `ClearSelection()` | Select every visible row / drop the selection. |
| `ResetFilter()` | Back to "all levels + no keyword". |
| `CreateTraceListener(FluentLogLevel level = Debug, string source = null)` | Gets a listener that turns `Trace` / `Debug` writes into entries (see below). |
| `CreateTextWriter(FluentLogLevel level = Info, string source = null)` | Gets a `TextWriter` sink (see below). |

### Events

| Event | Delegate | When it fires |
| --- | --- | --- |
| `SelectionChanged` | `RoutedEventHandler` | The selection changed (raised repeatedly while dragging, de-duplicated by what was published). |
| `EntryAdded` | `FluentLogEntryEventHandler` | An entry entered the view, including filtered-out ones. |
| `EntryActivated` | `FluentLogEntryEventHandler` | Double-click on a row or Enter on the focused row; both this and `EntryAdded` carry `FluentLogEntryEventArgs`, whose `Entry` is null when there is nothing to point at. |
| `EntriesTrimmed` | `EventHandler<FluentLogTrimmedEventArgs>` | Old entries were dropped at the retention limit; `TrimmedCount` is this batch, the running total is the property. |

### Feeding data in

Three layers, none of them pulling an external package (the library deliberately avoids a `Microsoft.Extensions.Logging` bridge, which would pollute the dependency tree of all seven TFMs):

1. **Direct calls and collection binding.** Write `log.Info("startup complete", "Boot")` in code, or hand the host's own `ObservableCollection<FluentLogEntry>` to `Entries` — additions appear and removals disappear on their own. `Append` is cross-thread safe (it marshals internally).

2. **`FluentLogTraceListener : System.Diagnostics.TraceListener`.** Build `new FluentLogTraceListener(view, FluentLogLevel.Debug, "Trace")`, put it in `Trace.Listeners`, and every `Trace.WriteLine("...")` becomes an entry. **The view is held weakly**: once the control is collected the listener stops producing (`IsAttached` turns `false`), so forgetting to remove it never pins a closed window in memory — removing it is still good hygiene. With `AutoDetectLevel = true` the leading keyword is used to re-decide the level and is stripped from the body: bracketed tags such as `[INFO]` / `[WARN]` first, then a bare word followed by `:` / `-` / `|` / a space (`ERROR: connection lost`). The keyword table is case-insensitive: `TRACE` / `VRB` / `VERBOSE`, `DBG` / `DEBUG` / `DIAG`, `INF` / `INFO` / `INFORMATION` / `NOTICE`, `WRN` / `WARN` / `WARNING`, `ERR` / `ERROR` / `EXCEPTION`, `FTL` / `FATAL` / `CRIT` / `CRITICAL`. A `Write` without a newline is buffered until `WriteLine` / `Flush` / `Dispose`, and newlines already inside a chunk split it into several entries.

3. **`FluentLogWriter : System.IO.TextWriter`.** `Console.SetOut(view.CreateTextWriter(FluentLogLevel.Info, "Console"))` streams `Console.Write` output into the view, with the same newline splitting, weak view reference (`IsAttached`) and automatic marshalling. Unlike the listener, its `Level`, `Source` and `AutoDetectLevel` are writable properties, so the level and source text can change at runtime; `Encoding` reports `UTF8` and `FormatProvider` the current culture only to satisfy the `TextWriter` contract, since the sink merely buffers text in memory.

### Examples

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
// 1. write directly
LogView.Info("connected to server", "Net");
LogView.Warn("certificate expires in 30 days", "Net");
LogView.Error("submit order failed", "Order", new ApplicationException("out of stock"));

// 2. bind the host's own collection
var buffer = new ObservableCollection<FluentLogEntry>();
LogView.Entries = buffer;
buffer.Add(new FluentLogEntry(FluentLogLevel.Debug, "queue length " + queue.Count, "SyncJob"));

// 3. take over Trace and Console.Out
var trace = LogView.CreateTraceListener(FluentLogLevel.Debug, "Trace");
trace.AutoDetectLevel = true;
System.Diagnostics.Trace.Listeners.Add(trace);
Console.SetOut(LogView.CreateTextWriter(FluentLogLevel.Info, "Console"));

// 4. read data out instead of pixels
string text = LogView.GetVisibleText();
int rows = LogView.ExportTo(@"D:\temp\run.csv", FluentLogExportFormat.Csv);
LogView.ResetFilter();
```

### Notes

- **Template parts** (public constants `PartScroll` / `PartToolbar` / `PartLevelHost` / `PartSearch` / `PartAutoScroll` / `PartCopy` / `PartClear` / `PartStatus` / `PartUnread`, whose values are `PART_Scroll` and so on): a custom template only has to name its parts that way and `OnApplyTemplate` picks them up. `ToggleButton` children of `PART_LevelHost` get their text and behaviour from code, reading either a level name or a 0-5 ordinal from `Tag` (`FluentLogLevelVisuals.Tag` / `Name`), so a host can lay out six chips or only three. `PART_Unread` is the "N new entries" jump button and collapses itself when `UnreadCount` is 0.
- **Following and unread**: while `IsAutoScroll` is true the viewport is pushed to the bottom at render priority after new rows arrive (a burst queues once). After following is switched off the control pins the viewport to the offset it had at that moment — WPF's scrolling host pushes the offset to the new bottom on its own when the content grows from a bottom-anchored state, and without the correction it looks like following never turned off. Every row beyond the pin counts towards `UnreadCount`.
- **Detecting that the reader left**: inside `ScrollChanged` only "the content did not grow (`ExtentHeightChange == 0`) and the offset moved up" counts as a deliberate scroll-up; content shrinking, or an offset that moved down on its own, counts as returning to the bottom. New entries change `ScrollableHeight` at the same time, so that alone can neither detach nor re-attach following.
- **Keyboard and mouse**: Up / Down move the row, PageUp / PageDown page by viewport rows (one row of overlap), Home / End jump to the ends, Shift with any of those extends the selection, Ctrl+A selects all visible rows, Ctrl+C copies (the selection when there is one, otherwise everything visible), Enter activates the focused row, double-click selects and activates, and pressing on empty space hits no row. The left button captures the mouse on press and extends the selection continuously as it travels, scrolling when it reaches the top or bottom edge.
- **Hover tooltip**: the control's `ToolTip` is rewritten for the hovered row as "timestamp [level] source + full message + full exception", so a message truncated with an ellipsis can still be read in full.
- **Painting**: the surface computes the first and last row from the viewport band and paints only that; row backgrounds (selected / hover / alternating) are rounded blocks from `FluentPainting.FillRoundedRect`, and each column is a `FormattedText` centred vertically. A selected row gets a 3 DIP accent bar at its left edge, and the keyboard-focused row gets the library's shared self-drawn focus ring (`FocusVisualStyle = null` suppresses WPF's default dashed rectangle).
- **Performance**: the entry list and the "display row -> resident index" map are maintained separately, so a filter change only recomputes the map. `MaxEntries` trims from the oldest end and `TrimmedCount` only grows (`Clear()` resets it). Keep `RowHeight` between 24 (the default) and 32; below that the four columns start to crowd.
- **Automation**: `FluentLogViewAutomationPeer` reports `AutomationControlType.List` (rows are painted, so there is no per-row element to expose), `ItemStatus` carries "x of y entries" and `HelpText` the status line.
- **Theming**: every colour comes from the dynamic tokens of `ApplicationThemeManager.Palette` (levels from `SystemFill*`, neutral text from `TextFill*`, selection from `SubtleFillSecondary`). The constructor calls `ApplicationThemeManager.EnsureInstalled(this)` and subscribes to `ThemeChanged`, so light and dark switches repaint immediately without rebuilding the control.
- **Division of labour with `FluentConsole`**: this view handles structured entries (level, source, exception, filterable, exportable); the console only handles character flow and ANSI colours, with no level filter and no row parts.
- **The first frame only paints the viewport band**: before layout the scroll host has no constraint yet (`ViewportHeight` and `ActualHeight` are both 0). Falling back to the surface height (row height x row count) then repaints the entire log - measured 6.7 s for the first frame of 10k entries. That frame now paints a single placeholder row and schedules one repaint at `Loaded` priority; the same case measures 89 ms.

## FluentConsole

A streaming terminal surface (no blueprint equivalent, another addition): one plain-text segment per line, with ANSI/SGR colours, `\r` in-place overwriting, trimming at the retention limit and copy/export. Source: `Controls/Data/FluentConsole.cs`, styles in the same `Themes/Controls/FluentLog.xaml`, marked `[ToolboxItem(true)]`, `[DefaultProperty("Text")]`, `[DefaultEvent("LineActivated")]`. It is **self-drawn** exactly like `FluentLogView` (same internal `LogRowSurface` inside a `FluentScrollViewer`), with no `ItemsControl` and no row containers: writing `\r` must rewrite the current row in place, which one-element-per-row cannot express. There is no level filter, no search box and no unread chip.

### FluentConsole properties

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| MaxLines | int | 2000 | Line cap; overflow is trimmed from the oldest end. 0 and negatives are coerced to 1. Identifier `MaxLinesProperty`. |
| IsAutoScroll | boolean | true | Whether to follow the last line, two-way by default; the semantics are identical to the log view (scrolling up turns it off, returning to the bottom turns it back on). Identifier `IsAutoScrollProperty`. |
| RowHeight | double | 20 (`FluentConsole.DefaultRowHeight`) | Row height in DIP, clamped to 12-64; non-finite values fall back to the default. Identifier `RowHeightProperty`. |
| CornerRadius | CornerRadius | 4 (`new CornerRadius(4)`) | The control's own corner value, consumed by the template when it paints background and border. Identifier `CornerRadiusProperty`. |
| AnsiRendering | FluentConsoleAnsi | `FluentConsoleAnsi.Parse` | How escape sequences are treated, see the table below. Identifier `AnsiRenderingProperty`. |
| Monospace | boolean | true | Monospaced layout (terminal alignment depends on it). Identifier `MonospaceProperty`. |
| ShowLineNumbers | boolean | false | Line-number column (includes trimmed lines, so it stays aligned with the real output sequence). Identifier `ShowLineNumbersProperty`. |
| ShowTimestamp | boolean | false | Prefix each line with a timestamp, taken from the moment the line was first written. Identifier `ShowTimestampProperty`. |
| TimestampFormat | string | `"HH:mm:ss.fff"` | Timestamp format string. Identifier `TimestampFormatProperty`. |
| ShowCaret | boolean | true | While the last line is still open, a caret block follows its text; it stops blinking (solid) when `SystemParameters.ClientAreaAnimation` is off. Identifier `ShowCaretProperty`. |
| ShowToolbar | boolean | true | Whether the toolbar is visible (follow / copy / clear + status line). Identifier `ShowToolbarProperty`. |
| EmptyMessage | string | `string.Empty` | Placeholder text, defaulting to the `UiText` key `ConsoleEmpty` (`暂无输出` / `No output`). <!--lang--> Identifier `EmptyMessageProperty`. |
| Text | string | mostly read-only | The plain text of every line (escape sequences were already handled on write). **Assigning is `Clear()` followed by `AppendText`**, which is the convenient way to load a whole historical transcript. |

### Read-only state

| Property | Type | Notes |
| --- | --- | --- |
| LineCount | int | Current line count, including the unclosed last line (`LineCountProperty`). |
| TrimmedLines | int | Cumulative lines dropped because of `MaxLines` (`TrimmedLinesProperty`). |
| SelectedLine | int | Line index when exactly one line is selected; -1 for multi-select or nothing (`SelectedLineProperty`). |
| HasOpenLine | boolean | Whether the last line is still open (a segment waiting to be continued), which drives the caret (`HasOpenLineProperty`). |
| SelectedIndexes | IList&lt;int&gt; | A copy of the selected line indices. |

### FluentConsoleAnsi

| Member | Value | Behaviour |
| --- | --- | --- |
| Off | 0 | Escape sequences are not recognised at all: the `ESC` byte and what follows go into the text verbatim (so the control codes themselves get painted). For output that really prints control codes. |
| Strip | 1 | Sequences are swallowed without colouring anything, text stays complete. Use it for `git` / `dotnet` output when you want the words but not the colours. |
| Parse | 2 | Sequences are consumed and SGR foreground plus bold are applied (the default). |

The SGR support surface is deliberately small (foreground and bold only): `0` / `2` reset, `1` bold, `22` / `39` cancel, `30`-`37` base 16 colours, `90`-`97` bright colours, `38;5;n` 256-colour, `38;2;r;g;b` true colour; `48` (background) has its parameters consumed but changes nothing; any CSI sequence not terminated by `m` is consumed and ignored. The 16 and 256 palettes each have a light and a dark mapping, while true colours pass through unchanged.

### Methods

| Method | Notes |
| --- | --- |
| `AppendText(FluentLogLevel level, string text)` / `AppendText(string text)` | Appends a text stream: no newline means no new line, and `\r` overwrites the current one. `level` only affects the default foreground when the text carries no ANSI colour (the second overload uses `Info`). |
| `WriteLine(FluentLogLevel level, string text)` / `WriteLine(string text)` | Appends one line (the trailing newline sends the next write to a fresh line). |
| `AppendException(Exception exception)` | Appends one `Error` line, for throwing an exception straight out of a `catch`. |
| `LineAt(int index)` | Plain text of a line, null when out of range. |
| `GetText()` / `GetSelectedText()` | Multi-line text of all / selected lines (joined with `Environment.NewLine`). |
| `CopySelectedToClipboard()` / `CopyAllToClipboard()` | Copy the selection / every line. |
| `ExportTo(string path)` | Writes every line (UTF-8 with signature), returns the row count. |
| `Clear()` | Drops all lines and the trim counter. |
| `ScrollToEnd()` / `BringLineIntoView(int index)` | Scroll to the last line / scroll a line into view and select it. |
| `SelectAllLines()` / `ClearSelection()` | Select all / drop the selection. |
| `CreateTextWriter(FluentLogLevel level = Info)` | Gets a `TextWriter` sink: use it for `Console.SetOut(...)` or inside a `process.StandardOutput` read loop; it breaks lines on newlines, overwrites the last line on `\r`, and marshals writes from other threads. |

### Events

| Event | Delegate | When it fires |
| --- | --- | --- |
| `LineActivated` | `FluentConsoleLineEventHandler` | Double-click on a line or Enter on the focused line; `FluentConsoleLineEventArgs` carries `LineIndex` and `Line` (plain text). |
| `SelectionChanged` | `RoutedEventHandler` | The selection changed. |
| `LinesTrimmed` | `EventHandler<FluentLogTrimmedEventArgs>` | Old lines were dropped at the retention limit. |

### Examples

```xml
<ui:FluentConsole x:Name="Term"
                  Height="280"
                  MaxLines="5000"
                  ShowLineNumbers="True"
                  AnsiRendering="Parse"
                  LineActivated="OnTermLineActivated" />
```

```csharp
// 1. write it yourself
Term.WriteLine("build started");
Term.WriteLine(FluentLogLevel.Warn, "\x1b[33mwarning\x1b[0m: 3 tests skipped");
Term.AppendException(new InvalidOperationException("port already in use"));

// 2. a progress bar: \r rewrites the same line, no phantom blanks left behind
for (int i = 0; i <= 100; i += 10)
{
    Term.AppendText($"\rprogress {i,3}% [{new string('#', i / 10).PadRight(10)}]");
}
Term.WriteLine(string.Empty);

// 3. stream a child process
var psi = new ProcessStartInfo("dotnet", "build -c Release") { RedirectStandardOutput = true, UseShellExecute = false };
var proc = Process.Start(psi);
proc.OutputDataReceived += (s, e) => Term.WriteLine(e.Data);
proc.BeginOutputReadLine();
proc.WaitForExit();
Term.WriteLine(FluentLogLevel.Info, $"[proc] exited with code {proc.ExitCode}");

// 4. load a whole transcript (assigning clears first)
Term.Text = File.ReadAllText(@"D:\temp\last-run.log");
```

### Notes

- **Template parts**: public constants `PartScroll` / `PartToolbar` / `PartAutoScroll` / `PartCopy` / `PartClear` / `PartStatus` (values `PART_Scroll` and so on). There is no `PART_LevelHost`, `PART_Search` or `PART_Unread` — the terminal does not filter, search or track unread output.
- **Newline and overwrite semantics**: `\n` closes the current line; `CloseLine` is lazy, a line only lands when it really has content, so the tail never keeps an empty line that pins the caret on and inflates the count. `\r` clears the current line and rewrites it in place (`\r\n` still means a newline). `\t` expands to four spaces, and `\0`, `\a`, `\b` are dropped. Newlines inside a line are flattened to spaces before painting: a single-colour line is truncated with an ellipsis at the remaining width, while a line split into several coloured runs is clipped instead (possibly mid-glyph), because an ellipsis can only be attached to the end of one formatted block.
- **Status line**: `PART_Status` reads the `UiText` key `ConsoleStatus` (`{0} lines`), with a `ConsoleTrimmed` suffix (`{0} lines dropped`) once trimming happened. The three toolbar buttons reuse the `LogFollow` / `LogCopy` / `LogClear` keys.
- **Keys match the log view**: Up / Down / PageUp / PageDown / Home / End move the focus (Shift extends the selection), Ctrl+A selects all, Ctrl+C copies, Enter activates, Esc drops the selection, and drag-selection plus edge auto-scroll behave the same.
- **Caret**: painted only when the last line is open and `ShowCaret` is true; 7 DIP wide, 14 DIP tall, blinking every 530 ms, solid when `SystemParameters.ClientAreaAnimation` is false (animations disabled system-wide).
- **Automation**: `FluentConsoleAutomationPeer` reports `AutomationControlType.List`, `ItemStatus` the line count and `HelpText` the status line.
- **Internal pieces shared with the log view**: `LogRowSurface`, `FluentLogTrimmedEventArgs` and the level colour table are common to both, which is why scrolling, following, pinning and virtualization behave identically. Font and colour inheritance come from `Control.FontFamily` / `FontSize` (the terminal defaults to `FluentTypography.BodySize`).
- **Streaming into one line stays linear**: same-color text goes into a tail buffer on `ConsoleLine` and only settles into a `ConsoleRun` when the color changes or the line closes. It used to `+=` the tail string per chunk, so a host writing character by character recopied the whole run each time - measured 106 s for 5000 chunks of 200 characters, now 23 ms.
