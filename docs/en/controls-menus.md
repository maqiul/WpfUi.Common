# Controls · Menus and ribbon

> Language: English | [简体中文](../controls-menus.md) <!--lang-->

This chapter covers the menu system and the ribbon of WpfUi.Common: `FluentMenu` (menu bar), `FluentMenuItem` (menu item), `FluentContextMenu` (context menu), `FluentToolBar` (tool bar) and its item classes `FluentToolBarButton` / `FluentToolBarToggleButton` / `FluentToolBarSplitButton` / `FluentToolBarSeparator` / `FluentToolBarLabel`, the layout panel `FluentToolBarPanel`, plus `FluentRibbon` (a tabbed command ribbon) and its model classes `FluentRibbonTab` / `FluentRibbonGroup` / `FluentRibbonItem` / `FluentRibbonItemKind` / `FluentRibbonItemView`. All of them live in the namespace `WpfUi.Common.Controls`, with sources under `src\WpfUi.Common\Controls\Menu\` (`FluentMenu.cs`, `FluentToolBar.cs`) and `src\WpfUi.Common\Controls\Ribbon\` (`FluentRibbon.cs`, `FluentRibbonModels.cs`); the appearance styles are in `src\WpfUi.Common\Themes\Controls\FluentMenu.xaml`, `FluentToolBar.xaml`, `FluentRibbon.xaml`.

Correspondence with the blueprint WinformUi: the blueprint gets its Fluent look by keeping the native `MenuStrip` / `ContextMenuStrip` / `ToolStrip` and replacing the GDI+ rendering layer; WPF has a visual tree, styles and `DynamicResource` tokens, so this library pushes the rendering layer down into style dictionaries and leaves the control classes responsible only for layout, overflow computation and container generation. Every control calls `ApplicationThemeManager.EnsureInstalled(this)` in its constructor, so a theme switch needs no redraw code.

XAML examples use the library's XML namespace:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

The tables below list only the public members each type declares itself; unlisted behavior is inherited from the native WPF base classes (`Menu`, `MenuItem`, `ContextMenu`, `ItemsControl`, `Button`, `ToggleButton`, `TextBlock`, `Separator`, `Control`) and keeps its native names and semantics. The Default column comes from the `DependencyProperty.Register` metadata in the source or from field initializers; sizes supplied by the style dictionaries (`Padding`, `MinWidth` and so on) are covered separately under Notes. C# snippets omit `using` lines — import `System`, `System.Windows`, `System.Windows.Controls`, `System.Windows.Media` and `WpfUi.Common.Controls` when using them.

---

## FluentMenu

A Fluent menu bar: corresponds to the blueprint `FluentMenuStrip`; in WPF it is the native `Menu` wearing the Fluent appearance — a transparent bar body, with a rounded pale block surfacing on hover, meant to sit on top of a Mica window.

### Properties

No new public properties of its own; all of `Menu`'s properties (`Items`, `ItemsPanel`, etc.) are inherited. The static constructor does one thing only: it changes the `DefaultStyleKeyProperty` metadata to `typeof(FluentMenu)` so that derived types pick up their own implicit style (in `FluentMenu.xaml` the `ui:FluentMenu` style reuses the native `Menu` template through `BasedOn="{StaticResource {x:Type Menu}}"`).

### Events

No new public events; menu item clicks still use `Click` inherited from `MenuItem` / `ButtonBase`, exactly as natively.

### Examples

```xml
<ui:FluentMenu>
    <ui:FluentMenuItem Header="File(_F)">
        <ui:FluentMenuItem Header="New" InputGestureText="Ctrl+N" Click="OnNew" />
        <ui:FluentMenuItem Header="Open…" InputGestureText="Ctrl+O" Click="OnOpen" />
        <ui:FluentSeparator />
        <ui:FluentMenuItem Header="Status bar" IsCheckable="True" IsChecked="True" Click="OnToggleStatusBar" />
    </ui:FluentMenuItem>
    <ui:FluentMenuItem Header="Edit(_E)">
        <ui:FluentMenuItem Header="Copy" InputGestureText="Ctrl+C" Click="OnCopy">
            <ui:FluentMenuItem.Icon>
                <ui:SymbolIcon Symbol="Copy24" />
            </ui:FluentMenuItem.Icon>
        </ui:FluentMenuItem>
    </ui:FluentMenuItem>
</ui:FluentMenu>
```

```csharp
FluentMenu menu = new FluentMenu();

FluentMenuItem file = new FluentMenuItem();
file.Header = "File(_F)";

FluentMenuItem copy = new FluentMenuItem();
copy.Header = "Copy";
copy.InputGestureText = "Ctrl+C";
copy.Click += OnCopy;

file.Items.Add(copy);
menu.Items.Add(file);
```

### Notes

- The style gives the bar body `Background = Transparent`, `Padding = 2,0`, `Foreground = TextFillPrimaryBrush`, `FontFamily = UiTextFontFamily` and `FontSize = BodyFontSize`, with the item panel a `StackPanel Orientation="Horizontal"`; the blueprint's "menu bar body is transparent and lets the window background show through" is carried here by that same `Background`.
- The native `Menu` and `FluentMenu` share the same appearance set; the only difference is the style key, and a native `Menu` gets the same Fluent look.
- The drop-down part automatically gets the Fluent popup appearance (see the popup template fragment under `FluentMenuItem`).
- Prefer `ui:FluentSeparator` or the native `Separator` for separators; popup content cannot reach application-level implicit styles, so the control explicitly applies `UiMenuSeparatorStyle` while generating containers (`MenuSeparatorStyle.Apply` in the source).
- The blueprint paints its menus through the two GDI+ renderer types `FluentColorTable` / `FluentToolStripRenderer`; there is no class of the same name here, and the reason and the equivalent approach are at the end of the notes in the `FluentToolBar` section.

---

## FluentMenuItem

A Fluent menu item: corresponds to the blueprint `ToolStripMenuItem`, derives from `MenuItem`, and applies the menu-bar-item and dropdown-item templates according to the native `Role` — a dropdown item has the icon / check slot on its left, then the shortcut-text hint and the submenu arrow on its right.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| ItemHeight (static constant) | double | 32 | Dropdown item row height (DIP), used as `MinHeight` in the style to line up with the blueprint item height |
| CheckGlyphSize (static constant) | double | 12 | Font size of the check mark |

There are no dependency properties of its own; `Header`, `Icon`, `InputGestureText`, `IsCheckable`, `IsChecked`, `Command`, `Role`, `Items` and the rest are all inherited from `MenuItem`. The `Icon` dependency property is typed `object` (the native declaration), so in XAML pass an element form (such as `<ui:SymbolIcon Symbol="Copy24" />`) rather than a bare symbol-name string — a string is rendered as plain text.

### Events

No new public events; use the inherited `Click`, `Checked` / `Unchecked`, `SubmenuOpened` / `SubmenuClosed` and so on.

### Examples

```xml
<ui:FluentMenuItem Header="Find and replace">
    <ui:FluentMenuItem Header="Find…" InputGestureText="Ctrl+F" Click="OnFind" />
    <ui:FluentMenuItem Header="Replace…" InputGestureText="Ctrl+H" Click="OnReplace" />
</ui:FluentMenuItem>

<ui:FluentMenuItem Header="Read-only mode" IsCheckable="True" IsChecked="{Binding IsReadOnly}" />
```

### Notes

- The dropdown item template (`UiMenuItemDropdownTemplate`): a 24×24 icon slot (16×16 inner icon), a text column, an `InputGestureText` column (secondary text color, collapsed for an empty string), and the submenu arrow (visible when `Role = SubmenuHeader`). A checked item replaces the icon slot with the `&#xE73E;` system glyph.
- The top-level item template (`UiMenuItemTopTemplate`) has no icon slot and no shortcut column, its `MinHeight` is 0, and the hover block hugs the text closely (`Margin = 1,2`).
- State colors: hover `SubtleFillSecondary`, submenu open `SubtleFillTertiary`, disabled `TextFillDisabled` (kept in sync across the text, check mark, arrow and shortcut hint).
- The popup shell `UiMenuPopupBorder`: an `AcrylicBackgroundFillDefault` fill + a `SurfaceStrokeFlyout` 1 DIP stroke + `OverlayCornerRadius` + a drop shadow, with `Padding = 3` and `Margin = 8`; top-level items open downward (`Placement = Bottom`) and submenus to the right (`Placement = Right`), both with a fade-in animation.
- When children are strings or data objects, `PrepareContainerForItemOverride` still applies the separator style to the generated container; the remaining container generation rules match the native `MenuItem`.

---

## FluentContextMenu

A Fluent context menu: corresponds to the blueprint `FluentContextMenuStrip`; in WPF it is the native `ContextMenu` restyled — acrylic popup + 1 DIP stroke + 8 DIP corner radius.

### Properties

No new public properties of its own; all of `ContextMenu`'s properties (`Items`, `IsOpen`, `Placement`, etc.) are inherited. The static constructor likewise only changes `DefaultStyleKeyProperty`, and the style reuses the native context menu template through `BasedOn="{StaticResource {x:Type ContextMenu}}"`.

### Events

No new public events; use the inherited `Opening` / `Closed`. The blueprint re-fetches the background color and rebuilds its rounded Region in `Opening`; here the `DynamicResource` tokens follow the theme automatically and no subscription code is needed.

### Examples

```xml
<Button Content="Open file">
    <Button.ContextMenu>
        <ui:FluentContextMenu>
            <ui:FluentMenuItem Header="Refresh" Click="OnRefresh" />
            <ui:FluentMenuItem Header="Rename" Click="OnRename" />
            <ui:FluentSeparator />
            <ui:FluentMenuItem Header="Sort by">
                <ui:FluentMenuItem Header="Name" Click="OnSort" />
                <ui:FluentMenuItem Header="Date modified" Click="OnSort" />
            </ui:FluentMenuItem>
            <ui:FluentSeparator />
            <ui:FluentMenuItem Header="Delete" Click="OnDelete" />
        </ui:FluentContextMenu>
    </Button.ContextMenu>
</Button>
```

```csharp
FluentContextMenu contextMenu = new FluentContextMenu();

FluentMenuItem refresh = new FluentMenuItem();
refresh.Header = "Refresh";
refresh.Click += OnRefresh;

contextMenu.Items.Add(refresh);
contextMenu.Items.Add(new FluentSeparator());

target.ContextMenu = contextMenu;
```

### Notes

- The control body is the popup shell, applying `UiMenuPopupBorder` directly (acrylic fill, flyout stroke, 8 DIP corner radius, drop shadow), with an inner `ScrollViewer` (`CanContentScroll = True`, vertical bar hidden).
- Menu items share the one `MenuItem` style with `FluentMenu`, so both look identical.
- Both the native `ContextMenu` and `FluentContextMenu` get this appearance set; only the style key differs.

---

## FluentToolBar

A Fluent tool bar: corresponds to the blueprint's `FluentToolStrip` (the class deriving from the native `ToolStrip`). WPF has no `ToolStrip` / `StatusStrip`, so this class is an `ItemsControl` plus a custom-drawn layout panel: buttons, toggle buttons, split buttons, separators and text labels tiled horizontally (or vertically), with items that no longer fit folded into the "…" overflow menu at the right end when the width runs short.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Orientation | Orientation | Horizontal (`FrameworkPropertyMetadataOptions.AffectsMeasure`; the change callback recomputes the separator direction and resets the cache) | Item layout direction, matching the blueprint's `LayoutStyle` |
| Gap | double | 4 (constant `DefaultGap`) | Item spacing (DIP); a coercion callback turns NaN and negative values into 0 and clamps positive infinity and oversized values to `MaxGap` = 4096, and it is handed down to `FluentToolBarPanel` |
| IsOverflowEnabled | bool | true (AffectsMeasure) | Whether overflow is allowed, matching the blueprint's `CanOverflow`; when off every item stays on the bar (possibly clipped) |
| ShowItemToolTips | bool | true | Master switch for item tooltips, matching the blueprint's `ShowItemToolTips`; on change it resets `ToolTipService.IsEnabled` for already generated containers |
| IsOverflowOpen | bool | false | Whether the overflow menu is expanded; the "…" button and the popup in the template bind two-way to this property |
| HasOverflowItems | bool | false (`RegisterReadOnly`, written by the layout pass) | Whether items are currently folded into the overflow menu; the template uses it to show or hide the "…" button |
| HiddenItemCount | int | 0 (`RegisterReadOnly`, written by the layout pass) | Number of currently hidden items |

Public constants: `PartItemsPanel = "PART_ItemsPanel"`, `PartOverflowButton = "PART_OverflowButton"`, `PartOverflowPopup = "PART_OverflowPopup"`, `PartOverflowHost = "PART_OverflowHost"` (template part names), `DefaultGap = 4` (default item spacing), `MaxGap = 4096` (the spacing clamp cap), `OverflowButtonSize = 28` (the size reserved along the main axis for the overflow button).

Attached properties:

| Attached property | Type | Default | Accessors | Description |
| --- | --- | --- | --- | --- |
| IsOverflowed | bool | false (`RegisterAttachedReadOnly`) | only `GetIsOverflowed(DependencyObject)` | Marks a container as currently folded into the overflow menu; the item style uses it to stretch content across the popup width and switch separators back to horizontal |
| SeparatorOrientation | Orientation | Vertical (`FrameworkPropertyMetadataOptions.Inherits`) | `GetSeparatorOrientation` / `SetSeparatorOrientation` | The direction the bar hands down to separators (horizontal bar → vertical line, vertical bar → horizontal line); an inheriting property, so items folded into the popup see it too |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| ItemClick | `RoutedEventHandler`, routed event (`RoutingStrategy.Bubble`, `EventManager.RegisterRoutedEvent("ItemClick", …, typeof(FluentToolBar))`) | Raised when an item is clicked; `RoutedEventArgs.Source` is the clicked item container. The control calls `AddHandler(ButtonBase.ClickEvent, …)` in its constructor, walks up the visual tree from the event source to this bar's container, and re-raises it from one place |

Public methods: `OpenOverflow()` (opens the popup when there are overflow items), `CloseOverflow()` (closes it), `RefreshOverflow()` (clears the natural-size cache and re-runs layout — for when item content changed without triggering layout), `ContainerFromIndex(int)` / `IndexFromContainer(DependencyObject)` / `ItemFromContainer(DependencyObject)` (look up items and containers in the self-hosted container list; out of range returns `-1` / `null`), `OnApplyTemplate()` (grabs the template parts, then syncs containers and calls `InvalidateMeasure()`).

### Examples

```xml
<ui:FluentToolBar Gap="6">
    <ui:FluentToolBarButton Content="Save" Icon="Save24" ToolTip="Save the file" Click="OnSave" />
    <ui:FluentToolBarButton Content="Copy" Icon="Copy24" Click="OnCopy" />
    <ui:FluentToolBarSplitButton Content="Export" Icon="ClipboardPaste24" Click="OnExport">
        <ui:FluentToolBarSplitButton.Flyout>
            <ui:FluentMenu>
                <ui:FluentMenuItem Header="Export as CSV" Click="OnExportCsv" />
                <ui:FluentMenuItem Header="Export as JSON" Click="OnExportJson" />
            </ui:FluentMenu>
        </ui:FluentToolBarSplitButton.Flyout>
    </ui:FluentToolBarSplitButton>
    <ui:FluentToolBarSeparator />
    <ui:FluentToolBarToggleButton Content="Show modified only" Click="OnFilter" />
    <ui:FluentToolBarSeparator />
    <ui:FluentToolBarLabel Text="128 items total" />
</ui:FluentToolBar>
```

```csharp
FluentToolBar toolBar = new FluentToolBar();
toolBar.Gap = 6;
toolBar.ItemClick += OnToolBarItemClick;

FluentToolBarButton save = new FluentToolBarButton();
save.Content = "Save";
save.Icon = "Save24";
save.ToolTip = "Save the file";

FluentToolBarSeparator separator = new FluentToolBarSeparator();

FluentToolBarLabel label = new FluentToolBarLabel();
label.Text = "128 items total";

toolBar.Items.Add(save);
toolBar.Items.Add(separator);
toolBar.Items.Add(label);
```

```csharp
private void OnToolBarItemClick(object sender, System.Windows.RoutedEventArgs e)
{
    FluentToolBarButton button = e.Source as FluentToolBarButton;
    if (button != null)
    {
        System.Windows.MessageBox.Show("Clicked: " + button.Content);
    }
}
```

### Notes

- The overflow mechanism (source `MeasureOverride` / `UpdateOverflow` / `ApplyOverflow`): each container is first measured along the main axis under infinite constraints to get its natural size (cached in `_naturalSizes`); then, with `available main-axis size − ChromeExtent()` (padding + border) as the budget, items are accumulated one by one, and once the budget is exceeded `OverflowExtent()` + `Gap` are deducted for the "…" button so the visible count is computed greedily; finally the **containers** that do not fit are moved from `PART_ItemsPanel` into `PART_OverflowHost`. When a move happens, everything is measured again against the real available size.
- Containers are self-hosted by the control: `PART_ItemsPanel` deliberately does **not** set `IsItemsHost` and the template has no `ItemsPresenter`, so `ItemContainerGenerator` stays at `NotStarted` and the item panel's `Children` are added and removed by the control itself. WPF forbids modifying a panel used as an ItemsPanel (any `Children` change throws), and the native `ToolBar` moves items through framework-internal APIs that the public API cannot replicate, hence the self-hosting. Each `MeasureOverride` pass first calls `SyncContainers()` to align `Items` with the container list (the same item reuses its old container instead of being rebuilt on every re-measure), then hands the result to `NormalizeHosting()` for placement.
- The three cases that never fold: `IsOverflowEnabled = false`, an available size of `NaN` / infinity, or a template without `PART_OverflowHost`. All containers then stay on the bar (possibly clipped), so items are not moved into a nonexistent host and simply disappear.
- After the `Items` collection changes, `NormalizeHosting()` first pulls every container back into the item panel by index (keeping the container list consistent with the visual tree) before overflow is recomputed; reclaimed containers are also detached from the popup panel so deleted items leave nothing behind. When an item is a visual element, `ItemsControl` adopts it as its own logical child, so `RemoveLogicalChild` must be called before it enters the panel, otherwise `Children.Add` throws "the specified element is already a logical child of another element".
- The content property is `ItemsControl.Items`, so items are written nested directly; strings / plain objects get a `FluentToolBarButton` from `GetContainerForItemOverride()` (`IsItemItsOwnContainerOverride` decides: an item that is already a `UIElement` is used as is, without an extra wrapper). Look containers up through the control's own `ContainerFromIndex(int)` / `IndexFromContainer(DependencyObject)` / `ItemFromContainer(DependencyObject)` and **do not** use `ItemContainerGenerator` (the generator never starts, so it returns null).
- Style baseline: `Background = ControlFillDefaultBrush`, `BorderBrush = DividerStrokeDefaultBrush`, `BorderThickness = 0,0,0,1` (bottom rule on a horizontal bar), `Padding = 6,3,6,3` (keeping the blueprint's values), `HorizontalAlignment = Stretch`, `VerticalAlignment = Top`. With `Orientation = Vertical` a trigger draws the right border instead (`0,0,1,0`), docks the "…" button to the bottom, opens the popup to the right and stretches the bar vertically from the left. When the whole control is disabled the bar body gets `Opacity = 0.5`.
- The overflow popup: `PART_OverflowButton` is a 28×28 `ToggleButton` with `Focusable = False` (glyph `&#xE712;`, `SubtleFillSecondary` on hover, `SubtleFillTertiary` while open); the fill of `PART_OverflowPopup` must be the opaque `SolidBackgroundFillQuarternaryBrush` (the popup holds live buttons and a translucent background would let window content show through), with `MaxHeight = 360` and vertical scrolling.
- Focus: the bar body is not a tab stop; keyboard focus belongs to the items themselves.
- The blueprint's `GripStyle` (drag handle) was not ported — a WPF tool bar has no such concept; the blueprint's `AutoSize` / `Dock = Top` are left to the host panel (`DockPanel` / `RowDefinition`).
- The blueprint's `ToolStripItem.ToolTipText` is written directly as WPF's `ToolTip`; graying out `Enabled = false` is handled by the item disabled-state token `TextFillDisabled`.
- The blueprint's `FluentToolTip` (an owner-drawn themed tooltip) deliberately has no counterpart class here: the look already comes from the implicit `ToolTip` style in `Themes/Controls/Common.xaml` (acrylic fill + flyout stroke + corner radius + `Padding = 8,6`), while the blueprint's `InitialDelay = 400` / `ReshowDelay = 100` / `AutoPopDelay = 8000` map to the `ToolTipService.InitialShowDelay` / `ReshowDelay` / `ShowDuration` attached properties on the **owning element** — a `ToolTip` subclass cannot read those three values from outside its owner and a style cannot set them, so another wrapper class would only be an empty shell. For the same rhythm, write `ToolTipService.InitialShowDelay="400"` on the owner.
- The blueprint's `FluentColorTable` (a `ProfessionalColorTable` subclass that turns the flyout tokens into GDI+ colors: strip and menu gradients forced `Transparent`, hover `AccentColor.Blend(SubtleFillSecondary, AcrylicBackgroundFillDefault)`, pressed switching to `SubtleFillTertiary`, border `SurfaceStrokeFlyout`, check block `SystemAccentColorPrimary`) and `FluentToolStripRenderer` (a `ToolStripProfessionalRenderer` subclass that sets `RoundedEdges = false` and overrides the `OnRender*` methods one by one to draw item backgrounds, check boxes and separators) are both **deliberately not ported**: they belong to the WinForms bitmap painting pipeline, whose job is to translate "which item is hovered, which is pressed" into a set of `System.Drawing.Color` values. In WPF that responsibility sits with the template triggers plus `DynamicResource` tokens in `Themes/Controls/FluentMenu.xaml` and `FluentToolBar.xaml`; the light and dark switch is handled by the resource dictionaries themselves, there is no painting callback left to intercept, and there is no cross-framework `Color` conversion to perform — a class of the same name would only be an empty shell nobody calls.

---

## FluentToolBar item classes

The tool bar items are five real control classes, each reusing the property surface of the same-named button family in the library (`Content`, `Icon`, `Command`, `Appearance`, `IsChecked`, `Flyout` and so on); this library only changes the default appearance and the compact metrics.

### FluentToolBarButton

Corresponds to the blueprint's `ToolStripButton` and derives from `FluentButton`. The constructor calls `SetCurrentValue(AppearanceProperty, ControlAppearance.Transparent)` — normally the same color as the bar, with a rounded `SubtleFillSecondary` band surfacing on hover, `SubtleFillTertiary` when pressed and `TextFillDisabled` when disabled (tokens applied by `AppearanceBehavior`). The style sets `Padding = 7,3,7,4`, `MinWidth = 28`, `MinHeight = 28`, `BorderThickness = 0`, `VerticalAlignment = Center`; once folded into the popup the item stretches to fill, aligns its content left, and gets `MinWidth = 180` and `Padding = 9,5,9,6`.

### FluentToolBarToggleButton

Corresponds to the blueprint's `ToolStripButton.CheckOnClick = true`, derives from `FluentToggleButton`, and stays pressed after a click. The appearance is not assigned in the constructor, so the base class default `ControlAppearance.Secondary` applies; this library's rule for Secondary is "selected equals Primary", which yields a pale fill when unselected and an accent block when selected. The style metrics are the same as `FluentToolBarButton` (`Padding = 7,3,7,4`, `MinWidth` / `MinHeight` 28), and the overflow state likewise stretches full width, aligns left and sets `MinWidth = 180`.

```xml
<ui:FluentToolBarToggleButton Content="Show modified only" IsChecked="True" Click="OnFilter" />
```

### FluentToolBarSplitButton

Corresponds to the blueprint's `ToolStripSplitButton` and derives from `FluentSplitButton`: the left half runs the main command, the right half's arrow opens the flyout, fully reusing the `Flyout` / `FlyoutContentTemplate` / `IsFlyoutOpen` / `FlyoutPlacement` popup machinery. The constructor likewise sets `Appearance` to `Transparent`. The style gives `Padding = 7,3,32,4`, `MinWidth = 48`, `MinHeight = 28` — the right padding stays at 32 or more because the arrow hit zone is the fixed `FluentFlyoutButton.ChevronHitZone = 32` DIP, and anything smaller lets the arrow area eat the main command's text. Overflow state: `Padding = 9,5,34,6`.

### FluentToolBarSeparator

Corresponds to the blueprint's `ToolStripSeparator` and derives from `FluentSeparator` (that is, the native `Separator`). The static constructor changes the `FocusableProperty` metadata to `false`. The direction is not computed in code: the style binds `Orientation` to the inheriting attached property `FluentToolBar.SeparatorOrientation` handed down by the bar, and once folded into the popup the `IsOverflowed` trigger turns it into a horizontal line with `Margin = 8,4`. Writing `Orientation="Horizontal"` explicitly on an item is therefore still a local value and is not rewritten by the bar.

### FluentToolBarLabel

Corresponds to the blueprint's `ToolStripLabel` and derives from `FluentLabel` (that is, `TextBlock`), for a piece of explanatory text on the bar. The constructor sets `Margin = 6,0,6,0` and `VerticalAlignment = Center`; the text color follows `FluentLabel`'s `UseSecondaryColor` (default `true` → `TextFillSecondaryBrush`, automatically `TextFillDisabledBrush` when disabled). `FluentToolBar.xaml` has no style entry for it — deriving from `TextBlock` means there is no template to swap, and all coloring happens through the base class's `SetResourceReference`.

```xml
<ui:FluentToolBarLabel Text="128 items total" UseSecondaryColor="False" />
```

---

## FluentToolBarPanel

The tool bar's layout panel, derived from `Panel`: items are placed along a single line with `Gap` between them. It is public only because the `FluentToolBar` template needs it (`ToolboxItem(false)`, `Browsable(false)`, `EditorBrowsable(Never)`); application code normally does not use it directly.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Orientation | Orientation | Horizontal (AffectsMeasure) | Layout direction, handed down from `FluentToolBar.Orientation` |
| Gap | double | `FluentToolBar.DefaultGap` (4, AffectsMeasure) | Item spacing (DIP); clamped by the `FluentToolBar.CoerceGap` coercion callback (NaN and negative values to 0, capped at `FluentToolBar.MaxGap` = 4096) |

During Measure every child is measured under infinite constraints to get its natural size: the main axis accumulates (gaps included) and the cross axis takes the maximum. Arrange places children one after another along the main axis and hands each the full cross-axis extent, letting the item's own alignment decide whether it centers or stretches. A ready-made `StackPanel` is not used because the overflow move needs each child's natural size during Measure, and a dedicated panel is easier to extend later.

```xml
<ui:FluentToolBarPanel Orientation="Horizontal" Gap="6">
    <ui:FluentToolBarButton Content="Save" />
    <ui:FluentToolBarButton Content="Copy" />
</ui:FluentToolBarPanel>
```

---

## FluentRibbon

A Fluent ribbon: corresponds to the blueprint `FluentRibbon`, a row of tab headers above a grouped command panel. The blueprint is 100% custom-drawn with rectangle hit testing; here `System.Windows.Controls.Ribbon` cannot be relied on (the .NET Core desktop pack ships no Ribbon assembly), so the control is built from scratch around a template of tab row + group row + large / small buttons inside groups + separators, deriving from `Control` with visual child generation.

**The narrow-width strategy matches the blueprint: horizontal scrolling plus right-edge chevrons, no overflow drop-down**; this control has no `Popup` overlay of any kind.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Tabs | FluentRibbonTabCollection | empty collection created in the constructor | Collection of tab pages (hidden ones included). `[ContentProperty("Tabs")]`, so children are written directly in XAML |
| SelectedIndex | int | -1 (`BindsTwoWayByDefault`) | Index of the displayed page within the **visible tab** sequence (hidden pages are skipped, so it is not the physical position in `Tabs`); out-of-range values are clamped automatically (negative converges to -1, too large to the last page); bindable two-way |
| SelectedTab | FluentRibbonTab | null for an empty ribbon | The currently displayed tab page, read-only (`[Browsable(false)]`), matching the blueprint's `SelectedTab` |
| CommandHeight | double | `CommandHeightDefault` = 92, coerced to a floor of 40 (AffectsMeasure) | Height of the command panel below the tab row (DIP), with the blueprint's default and floor; NaN and infinity land on the same floor; changing it triggers one re-layout |
| ShowScrollButtons | bool | true | Whether left / right scroll chevrons appear at the right edge when content does not fit, matching the blueprint's `ShowScrollButtons`; also the switch for mouse-wheel horizontal scrolling |
| StatusText | string | `string.Empty` (null is coerced to an empty string) | Text of the bottom status bar; an empty string collapses the whole bar |

Public constants (layout aligned point by point with the blueprint's `PaintTabs` / `PaintPanel` / `PaintGroup`): `TabStripHeight = 32`, `GroupTitleHeight = 18`, `GroupPadding = 8`, `LargeTileWidth = 54`, `SmallRowHeight = 26`, `SmallIconSize = 16`, `LargeIconSize = 30`, `ChevronWidth = 20`, `SmallRows = 3`, `CommandHeightDefault = 92`, `DefaultRibbonWidth = 720` (the converged width when the available width is unlimited, matching the fixed 720 width in the blueprint constructor).

Template parts: `PART_TabPanel` (tab row `StackPanel`), `PART_GroupPanel` (command panel `StackPanel`), `PART_ContentScroll` (`ScrollViewer`, horizontal bar hidden), `PART_ChevronPanel`, `PART_LeftChevron` / `PART_RightChevron` (`RepeatButton`), `PART_StatusText`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectedTabChanged | `EventHandler` | Raised after the displayed page changes (raised from `OnSelectedTabChanged`). Value convergence during re-layout and internal writes inside re-layout do not raise it additionally |
| ItemClicked | `EventHandler&lt;FluentRibbonItemEventArgs&gt;` | Raised when any command item is activated; the payload `FluentRibbonItemEventArgs.Item` is the item clicked; it happens after that item's own `Click` |

Public methods: `SelectNext(int step)` (pages by the given step, wrapping modulo at both ends; starts from 0 when the current index is negative), `SelectTab(FluentRibbonTab tab)` (selects a tab belonging to this ribbon that is not hidden; a hidden or foreign tab has no effect).

### Examples

```xml
<ui:FluentRibbon x:Name="MainRibbon"
                 CommandHeight="92"
                 StatusText="Ready"
                 SelectedTabChanged="OnRibbonTabChanged"
                 ItemClicked="OnRibbonItemClick">
    <ui:FluentRibbonTab Text="Home">
        <ui:FluentRibbonGroup Title="Clipboard">
            <ui:FluentRibbonItem Text="Paste" Image="{StaticResource PasteIcon}" />
            <ui:FluentRibbonItem Text="Cut" Image="{StaticResource CutIcon}" Large="False" />
            <ui:FluentRibbonItem Text="Copy" Image="{StaticResource CopyIcon}" Large="False" />
            <ui:FluentRibbonItem Large="False" Kind="Separator" />
            <ui:FluentRibbonItem Text="Keep Formatting" Image="{StaticResource FormatIcon}" Large="False" />
        </ui:FluentRibbonGroup>
        <ui:FluentRibbonGroup Title="Visibility">
            <ui:FluentRibbonItem Text="Review Pane" Kind="Toggle" Checked="True" />
            <ui:FluentRibbonItem Text="Read only" Enabled="False" Description="Set by the owner" />
        </ui:FluentRibbonGroup>
    </ui:FluentRibbonTab>
    <ui:FluentRibbonTab Text="View">
        <ui:FluentRibbonGroup Title="Show">
            <ui:FluentRibbonItem Text="Ruler" Kind="Toggle" />
        </ui:FluentRibbonGroup>
    </ui:FluentRibbonTab>
</ui:FluentRibbon>
```

```csharp
ImageSource pasteImage = new BitmapImage(new Uri("pack://application:,,,/Assets/paste.png"));
ImageSource cutImage = new BitmapImage(new Uri("pack://application:,,,/Assets/cut.png"));

FluentRibbon ribbon = new FluentRibbon();
ribbon.CommandHeight = 92;
ribbon.StatusText = "Ready";
ribbon.ItemClicked += OnRibbonItemClick;
ribbon.SelectedTabChanged += OnRibbonTabChanged;

FluentRibbonTab home = ribbon.Tabs.Add("Home");
FluentRibbonGroup clipboard = home.AddGroup("Clipboard");

clipboard.Add("Paste", pasteImage);
clipboard.AddSmall("Cut", cutImage);
clipboard.AddSeparator();

FluentRibbonItem review = clipboard.AddSmall("Review Pane", null);
review.Kind = FluentRibbonItemKind.Toggle;
review.Description = "Open the review pane";
review.Click += OnReviewItemClick;

ribbon.SelectTab(home);
```

Replace the image paths with real resources from your project; when `Image` is null the template draws a placeholder box, which does not affect layout.

### Notes

- Layout resolution for large tiles and small command rows (source `BuildGroup`): `group.Items` is walked one by one; when `item.Large == true` the accumulated small commands are flushed into a column first, then a large tile view is added directly; items with `Large == false` go into `smallRun`, and once `SmallRows` (3) rows accumulate they are flushed into a stacked column of three rows (column width shared through `SharedSizeGroup = "UiRibbonSmallColumn"`, row heights split evenly with `Star`, view `MinHeight = SmallRowHeight`). On `Kind == Separator` the run is flushed first and an 8 DIP wide separator unit containing a 1 DIP vertical hairline (inset 8 top and bottom) is inserted. A further inter-group hairline (`ControlStrokeTertiary`, inset 6 on top and `GroupTitleHeight` at the bottom) is added between visible groups.
- The command area height is baked from `CommandHeight`: `area = Math.Max(24, CommandHeight - GroupTitleHeight)` and container height `Math.Max(24, area - 4)`, so changing `CommandHeight` must re-run layout (the property callback goes straight to `OnItemsChanged` in the source).
- View containers: during re-layout `FluentRibbon` generates one `FluentRibbonTabHeader` (tab header) per visible tab together with the `FluentRibbonItemView` (command item) views; the `Image` property of both is typed `ImageSource` (mapping the blueprint's `System.Drawing.Image`, property name unchanged). The command item style sets `Focusable = False`, so keyboard focus stays on the ribbon itself (handled by the key table in `OnKeyDown`); the re-layout code also keeps a restore path that returns focus to the new view of the same item when focus was on a command item before the rebuild.
- Horizontal scrolling: when `ShowScrollButtons` is true and `ScrollableWidth > 0`, `OnMouseWheel` scrolls one step in the wheel direction with a step of `Math.Max(120, viewport width / 2)`, matching the blueprint's `Scroll`; the chevron buttons run through the same `ScrollBy`. `UpdateChevrons` shows the chevron group only when content overflows and enables the two buttons separately according to `HorizontalOffset`. Switching tabs resets the horizontal offset to zero.
- Keyboard: `Left` / `Right` page through with `SelectNext(∓1)`, `Home` goes to the first page and `End` to the last; pressing the left button calls `Focus()` (matching the `Focus()` in the blueprint's `OnMouseDown`). The blueprint has no Ctrl+Tab and none is added here.
- Activation chain (`ActivateItem`): a disabled ribbon, a null item, `item.Enabled == false` and `Kind == Separator` are all swallowed; `Kind == Toggle` flips `Checked` first and syncs it to the existing views immediately (without waiting for the next re-layout), then raises the item's own `Click`, and finally raises the ribbon's `ItemClicked`.
- Every model or collection change funnels into the internal `OnItemsChanged`, coalesced at `DispatcherPriority.Loaded` so re-layout runs once; while the template is not in place the dirty flag is kept and `OnApplyTemplate` completes the run.
- Appearance tokens: one `ControlStrokeTertiary` hairline along the bottom edge of the tab row and the top edge of the status bar, `LayerFillDefault` under the command panel, status bar height 20; the selected tab gets a `SubtleFillSecondary` fill + accent-colored text + `SemiBold` + a 3 DIP rounded indicator strip at the bottom; command item coloring runs disabled (`ControlFillDisabled` + `TextFillDisabled`) > pressed (`ControlFillTertiary`) > hover (`ControlFillSecondary`) > engaged (`AccentFillSecondary`, with small rows additionally outlined in `AccentFillDefault`). When the whole control is disabled `Opacity = 0.6`.
- `MeasureOverride` converges the width to `DefaultRibbonWidth` (720) when the available width is infinite, keeping command content from blowing the host apart.

---

## FluentRibbon model types

The ribbon does not declare content through the visual tree; a set of plain objects (not controls) describes pages → groups → command items, and `FluentRibbon` generates the visual containers during re-layout. The assembly order is `Tabs` → each `FluentRibbonTab.Groups` → each `FluentRibbonGroup.Items`; all three levels carry `[ContentProperty]` (`Tabs` / `Groups` / `Items`), so XAML can nest them level by level, and the collection convenience methods (`Add` / `AddSmall` / `AddSeparator` / `AddGroup`) keep the blueprint's names.

### FluentRibbonTab

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | `string.Empty` (the setter normalizes null to an empty string) | Tab header text; assigning triggers re-layout |
| Image | ImageSource | null | Icon left of the tab header (type mapping of the blueprint's `System.Drawing.Image`) |
| Visible | bool | true | Whether the tab header takes part in layout; hidden pages are skipped by the `SelectedIndex` sequence |
| IsSelected | bool | false | Whether this is the displayed page; reading is public, writing is an `internal set` reserved for `FluentRibbon` |
| Groups | FluentRibbonGroupCollection | empty collection created in the constructor | This page's group list, the content property |
| AddGroup(string title) | returns FluentRibbonGroup | — | Appends a group with the given title and returns it |

Constructors: `FluentRibbonTab()` (for XAML) and `FluentRibbonTab(string text)`.

### FluentRibbonGroup

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | Group title drawn below the command block; assigning triggers re-layout |
| Visible | bool | true | Whether the group takes part in layout |
| Items | FluentRibbonItemCollection | empty collection created in the constructor | This group's command items, the content property |

Constructors: `FluentRibbonGroup()` and `FluentRibbonGroup(string title)`. Members of `FluentRibbonItemCollection`: `Count`, an indexer (writing null stores a newly created empty item), `Add(FluentRibbonItem)` (returns the index), `Add(string, ImageSource)` (large tile, returns the new item), `AddSmall(string, ImageSource)` (small command row, returns the new item), `AddSeparator()` (returns the separator item, with `Kind = Separator`, `Large = false` and no text), `Insert(int, FluentRibbonItem)`, `Remove`, `RemoveAt`, `Clear`, `Contains`, `IndexOf`, `GetEnumerator`. After any add, remove or change, `OwnerGroup` is back-filled uniformly and re-layout is reported up the Item → Group → Ribbon chain.

### FluentRibbonItem

A command item is a plain object rather than a control; it reaches the screen through the `FluentRibbonItemView` generated by `FluentRibbon`.

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | Title text (below the icon on a large item, right of it on a small one); assigning triggers re-layout |
| Image | ImageSource | null | Command icon; when null the template draws a placeholder box |
| Large | bool | true | Large tile (taking height) or one row inside a stacked column; layout resolution keys off exactly this member |
| Kind | FluentRibbonItemKind | Button | Command kind |
| Enabled | bool | true | Grays the item out and swallows clicks |
| Checked | bool | false | Engaged state, meaningful only for `Toggle` |
| Description | string | `string.Empty` | Hover tooltip text; the setter does not trigger re-layout (as in the blueprint) |
| Tag | object | null | Arbitrarily carried data; the setter does not trigger re-layout |
| Click | `EventHandler` | — | Raised when the command item is activated (before the ribbon's `ItemClicked`) |
| OnClick(EventArgs) | `protected internal virtual` | — | Raises `Click`, same name and signature as the blueprint |

Constructors: `FluentRibbonItem()` (for XAML) and `FluentRibbonItem(string text, ImageSource image, bool large)`.

### FluentRibbonItemKind

| Member | Description |
| --- | --- |
| Button | A plain button command |
| Toggle | A command that stays selected (engaged) after being pressed; the selected state uses an accent background |
| Separator | A thin separator line; it claims no title (text) width |

### FluentRibbonItemView

The visual container of a command item, derived from `ToggleButton` and generated automatically by `FluentRibbon` (`ToolboxItem(false)`). The toggle state reuses the `ToggleButton.IsChecked` state machine, and `OnToggle()` is left empty — engagement is always written back to the data layer by `ActivateItem` and then synced over, keeping WPF's default self-toggle from fighting `FluentRibbonItem.Checked`.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | Command title |
| Image | ImageSource | null | Command icon; when empty a different placeholder is drawn for the large and small layouts (a 1.4 stroke rounded box on the tile, a filled rounded dot on the small row) |
| Kind | FluentRibbonItemKind | Button | Command kind; decides whether the engaged background and the small-row outline apply |
| IsLarge | bool | true | Layout resolution: `true` uses "icon above, text below" (icon 30, minimum width `LargeTileWidth` 54), `false` uses "icon left, text right" (icon 16, `MinWidth` reset to 0, width decided by the shared column) |

### FluentRibbonTabHeader

The visual container of a tab header, derived from `Button` and generated one per visible tab by `FluentRibbon`.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsActive | bool | false | Whether this is the displayed page (accent-colored text + `SemiBold` + a `SubtleFillSecondary` fill + a 3 DIP indicator strip at the bottom) |
| Image | ImageSource | null | Icon left of the tab header; the icon slot collapses when null |

Style baseline: `MinWidth = 44`, `Height = TabStripHeight` (32), `Padding = 12,0`, a transparent fill in the normal state, `SubtleFillTertiary` on hover.

### FluentRibbonTabCollection / FluentRibbonGroupCollection

The two collections have identical type members: `Count`, an indexer, `Add(element)` (returns the index), `Add(string)` (`Tabs.Add(text)` creates a tab page, `Groups.Add(title)` creates a group, both returning the new element), `Insert(int, element)`, `Remove(element)`, `RemoveAt(int)`, `Clear()`, `Contains(element)`, `IndexOf(element)` (-1 when absent), `GetEnumerator()`. Writing `null` through the indexer stores a newly created empty element. Every add, remove or change runs the internal `Bind`: the `Tabs` collection fills in each page's `OwnerRibbon`, each group's `OwnerRibbon` and each item's `OwnerGroup` in one pass before notifying the ribbon to re-layout; the `Groups` collection takes each group's `OwnerRibbon` from the owning page's `OwnerRibbon` (null while the page has not been added to `Tabs`) and then back-fills `OwnerGroup` on the items inside the group. In other words, building the whole tree first and calling `Tabs.Add(tab)` once yields the same ownership chain as adding level by level.
