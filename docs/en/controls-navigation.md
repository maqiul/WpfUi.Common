# Controls · Navigation

> Language: English | [简体中文](../controls-navigation.md) <!--lang-->

This chapter covers the navigation controls of WpfUi.Common: `FluentNavigationView` (with `NavigationViewItem`, `NavigationViewItemHeader`, `NavigationViewItemSeparator`), `FluentTabControl` (with `FluentTabItem`), `FluentTabView` (with `FluentTabViewItem`), `FluentBreadcrumbBar` (with `FluentBreadcrumbItem`), `FluentPage`, `FluentFrame`. All live in the namespace `WpfUi.Common.Controls`, and the XAML prefix is always `xmlns:ui="http://schemas.wpfui-common/2026/xaml"` (that mapping is declared in `src\WpfUi.Common\Properties\AssemblyInfo.cs`). Every XAML fragment below assumes the host window or page root already declares this prefix; the `demo:` prefix refers to the clr-namespace of the demo project, and in real use you substitute your own page-type namespace.

Source locations:

| Content | File |
| --- | --- |
| Navigation view and navigation items | `src\WpfUi.Common\Controls\Navigation\FluentNavigationView.cs` |
| Page base class and navigation frame | `src\WpfUi.Common\Controls\Navigation\FluentPage.cs` |
| Tab container and tabs | `src\WpfUi.Common\Controls\Navigation\FluentTabControl.cs` |
| Browser-style tabs | `src\WpfUi.Common\Controls\Navigation\FluentTabView.cs` |
| Breadcrumb | `src\WpfUi.Common\Controls\Navigation\FluentBreadcrumbBar.cs` |
| Navigation styles (metrics, templates) | `src\WpfUi.Common\Themes\Controls\FluentNavigation.xaml` |
| Tab styles | `src\WpfUi.Common\Themes\Controls\FluentTab.xaml` |
| Breadcrumb styles | `src\WpfUi.Common\Themes\Controls\FluentMisc.xaml` |

The structural differences from the blueprint (WinformUi) are stated up front: the blueprint's `FluentNavigationView` custom-draws its menu from two `List<NavigationViewItem>` collections, `MenuItems`/`FooterMenuItems`; the WPF version renames them `Items`/`FooterItems`, and navigation items are themselves `ContentControl` instances that can be written directly in XAML. The blueprint's `FluentTabPage` does not exist in the WPF version — a tab is a `FluentTabItem`/`FluentTabViewItem` and the content goes through `ContentControl.Content`. The tab collections keep the blueprint's naming: `FluentTabControl.TabPages` and `FluentTabView.Pages` are both aliases of `Items` itself.

## FluentNavigationView

A combined control of a navigation bar plus an embedded `FluentFrame`: selecting a navigation item switches pages through that item's `TargetPageType`, with four layouts — left expanded/collapsed, left overlay, and a top horizontal row.

`FluentNavigationView` inherits `Control` and is marked with `[ContentProperty("Items")]` and `[DefaultProperty("Items")]`, so in XAML navigation items are written directly as child elements with no explicit `<ui:FluentNavigationView.Items>`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | ObservableCollection&lt;NavigationViewItemBase&gt; | empty collection (DP metadata is null, created in the constructor) | Read-only dependency property (`ItemsPropertyKey`). The main items of the navigation bar; `NavigationViewItemHeader`/`NavigationViewItemSeparator` may be mixed in for grouping. Collection changes re-attach automatically to the template's `PART_ItemsHost` and trigger the adoption logic for the preselected item. |
| FooterItems | ObservableCollection&lt;NavigationViewItemBase&gt; | empty collection (same as above) | Read-only dependency property (`FooterItemsPropertyKey`). Items pinned to the bottom of the navigation bar, typically "Settings". In `Top` mode the template collapses `PART_FooterItemsHost` and the bottom items are not shown. |
| ItemsSource | IEnumerable | null | Data-source form. Assigning first calls `Items.Clear()`, then adds, in order, **only the elements that are `NavigationViewItemBase`** to `Items`; elements of other types are ignored (no templating, no automatic container generation). |
| PaneDisplayMode | NavigationPaneDisplayMode | Left | Navigation bar layout; see the dedicated section below for the behavioral differences per value. Geometry is recomputed on change, and switching to `LeftCompact`/`LeftMinimal` also resets `IsPaneOpen` to false. |
| PaneWidth | double | 220 | Expanded navigation bar width (DIP). |
| CompactPaneWidth | double | 48 | Collapsed (icon-only) navigation bar width (DIP). |
| IsPaneOpen | bool | true | Whether the navigation bar is expanded. Registered as `BindsTwoWayByDefault`; the hamburger button in the template (`PART_PaneToggle`) negates it on click; in `LeftMinimal` the expanded pane is an overlay. Assigning `PaneDisplayMode` to `LeftCompact`/`LeftMinimal` sets it to false (the reverse never sets it to true). |
| IsBackButtonVisible | bool | true | Whether the back button is shown. When false the template collapses `PART_BackButton`. |
| PaneBackground | Brush | null (set to Transparent in the style) | Navigation bar background. When `LeftMinimal` expands into an overlay the template forces `AcrylicBackgroundFillDefaultBrush` and adds a right border, because a transparent background would let page text show through behind the bar. |
| SelectedItem | NavigationViewItem | null | Read-only dependency property plus a public setter. Reads the current selected item; assigning is equivalent to `SelectItem(value, true)`, i.e. it navigates too. Marked `[Browsable(false)]`. |
| Frame | FluentFrame | null before the template is applied | The embedded navigation frame (`PART_Frame`). Use it to control navigation directly, set `CacheSize`/`PageFactory`, or subscribe to `Navigated`. |
| PaneVisualWidth | double | 220 | Read-only dependency property. The width the navigation bar currently occupies: always 0 in `Top` mode, otherwise `PaneWidth` or `CompactPaneWidth` — including the hamburger-only column a collapsed `LeftMinimal` keeps. Bound by the template to `PART_Pane.Width`. |
| ContentInset | Thickness | 220,0,0,0 | Read-only dependency property. The margin the content area needs to keep clear of the navigation bar; the template uses it to position the content column. `0,48,0,0` in `Top` mode, and always `48,0,0,0` under `LeftMinimal` (the overlay covers the content instead of pushing it). |
| IsPaneCompact | bool | false | Read-only dependency property. Whether the navigation bar is in the icon-only collapsed state; item styles hide text based on it and section headers give up the whole row. |
| IsPaneOverlay | bool | false | Read-only dependency property. Whether the navigation bar is currently covering the content as an overlay (true only for `LeftMinimal`). |
| IsPaneToggleOnly | bool | false | Read-only dependency property. Whether the bar is down to the hamburger column alone (true for `LeftMinimal` while it is not open); the template collapses `PaneScroll` on it and keeps only `PART_PaneToggle`. |
| CanGoBack | bool | false | Read-only dependency property. Whether the embedded frame has history to go back through; the template disables the back button accordingly. |
| TopPaneHeight | const double | 48 | Public constant for the navigation bar height in top-bar mode (`FluentNavigationView.TopPaneHeight`). |

Public properties inherited from `Control` remain available; the style presets `Background="Transparent"`, `Focusable="False"`, `SnapsToDevicePixels="True"`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectionChanged | `event EventHandler` (argument is `EventArgs.Empty`) | Raised after the selected item changes: clicking/Enter/Space on a navigation item, setting `SelectedItem`, calling `SelectItem`, the highlight re-sync after `GoBack`/`GoForward`, and `SelectItemByPageType` when only the highlight moves all trigger it. The event args carry no item; read `SelectedItem` in the handler. It does **not** fire when an item is clicked but the target page is the same (`SelectItem` returns early internally because it equals the current selection). |

This class has **no** WinUI `ItemInvoked`, and no `NavigationViewNavigationEventArgs`/`SelectionMode`/`Header`-style members; to intercept navigation, use `Frame.Navigated` instead (see the `FluentFrame` section — that one is also not cancelable).

Public methods:

| Method | Description |
| --- | --- |
| void SelectItem(NavigationViewItemBase item, bool navigate) | Selects an item. No side effect when passed a `NavigationViewItemHeader`/`Separator` (not a `NavigationViewItem`), when it equals the current `SelectedItem`, or when the item has `IsEnabled == false`. When `navigate` is true and the item sets `TargetPageType` and the frame is in place, `Frame.Navigate(TargetPageType, item.Tag)` runs. Raises `SelectionChanged` at the end. |
| void GoBack() / void GoForward() | Moves the embedded frame one step back or forward and syncs the highlight to the navigation item matching the landing page (looked up by "page type + parameter"). No-op when the frame is null. |
| FrameworkElement Navigate(Type pageType, object parameter) | Navigates directly to a page; if a navigation item points at that page type it is selected too (without navigating again). Returns the page instance, or null when the frame is not in place. |
| void SelectItemByPageType(Type pageType) | Moves only the highlight to the item pointing at `pageType`, without navigating. Equivalent to `SelectItemByPageType(pageType, null)`. |
| void SelectItemByPageType(Type pageType, object parameter) | Selects the highlight item by page type + parameter: it first matches `TargetPageType == pageType && Tag.Equals(parameter)`; when no item carries that parameter it falls back to "the first item of the same type" only if `parameter == null`. Search order is main `Items` then `FooterItems`; the highlight switches and `SelectionChanged` fires only on a hit that differs from the current item. |
| override void OnApplyTemplate() | Hooks the hamburger/back/scrim buttons and the frame's `Navigated`; when an item was preselected in XAML (`IsSelected="True"`) and the frame has no current page yet, navigation is performed here so the first screen is not an empty content area. |

Template parts (these names must be preserved when redefining the template): `PART_Pane` (FrameworkElement), `PART_ItemsHost` (ItemsControl), `PART_FooterItemsHost` (ItemsControl), `PART_Frame` (FluentFrame), `PART_PaneToggle` (ButtonBase), `PART_BackButton` (ButtonBase), `PART_Scrim` (UIElement); the template also looks for `PART_FooterDivider` (FrameworkElement) — that line is collapsed when the footer items are empty or in `Top` mode, otherwise it would float in the middle of the navigation bar.

### Behavior of each PaneDisplayMode value

Four members: `Left`, `LeftCompact`, `LeftMinimal`, `Top` (enum `NavigationPaneDisplayMode`). The geometry derivation lives in `UpdateMetrics()`, which looks at three things: whether `PaneDisplayMode` is `Top`, whether it is `LeftMinimal`, and whether `IsPaneOpen` is false. Changing `PaneDisplayMode` first runs `OnPaneDisplayModeChanged`: landing on `LeftCompact`/`LeftMinimal` writes `IsPaneOpen` to false (collapsing by default is the whole intent of those two values; otherwise the default `true` would make Minimal ship as an overlay covering the content and degrade Compact into the full-width permanent rail of `Left`), and only then is `UpdateMetrics()` called. Switching back to `Left`/`Top` never sets it back to true — whether to stay collapsed is the caller's decision.

| Value | IsPaneCompact | PaneVisualWidth | ContentInset | Overlay | Visual and interaction |
| --- | --- | --- | --- | --- | --- |
| Left | true when collapsed (`IsPaneOpen=false`) | `PaneWidth` when open; `CompactPaneWidth` when collapsed | same width on the left, 0 elsewhere | No (pushes content aside) | Standard left rail. The hamburger button works; the collapsed state keeps only 16×16 icons, hides item text, gives up section-header rows entirely (height 0), and drops separators to 12. |
| LeftCompact | same as above | same as above | same as above | No | Assigning this mode writes `IsPaneOpen` to false, so it ships as a 48-wide icon strip; you can still open it afterwards, and opening pushes the content aside. Apart from that the code path matches `Left` — the enum value itself does not change the open/collapsed width algorithm. |
| LeftMinimal | true when collapsed | `CompactPaneWidth` when collapsed (the hamburger column); `PaneWidth` when open | always `CompactPaneWidth,0,0,0` (the open overlay does not push the content) | always true (`IsPaneOverlay=true`) | Narrow-window mode. Assigning this mode writes `IsPaneOpen` to false, so it starts as a narrow column holding nothing but the hamburger (`IsPaneToggleOnly=true`, the template collapses `PaneScroll`). The width must not go to 0, or `PART_Pane` would clip the hamburger along with the items and the overlay could never be summoned. The hamburger opens a `PaneWidth` overlay above the content together with the `PART_Scrim` mask (`SmokeFillDefault`); clicking the mask sets `IsPaneOpen` back to false. |
| Top | always false | always 0 | `0, TopPaneHeight(48), 0, 0` | No | A single horizontal top row: `PART_Pane` is 48 high and spans the width, `PART_PaneToggle` and `PART_FooterItemsHost` are collapsed, the bottom border line is collapsed; the item panel becomes a horizontal `StackPanel` with the horizontal scroll bar automatic and the vertical one disabled. Items are 40 high with a minimum width of 72, and the selection indicator moves from a 3×16 bar on the left to a 16×3 bar centered on the bottom edge; section headers are 0 high (they take no space) and separators become 1×16 vertical lines. |

Key points:

- The mode switch touches `IsPaneOpen` in **one direction** only: entering `LeftCompact`/`LeftMinimal` forces it collapsed, returning to `Left`/`Top` keeps whatever state you have. So starting `LeftMinimal` in the open state takes two statements — set the mode first, then `IsPaneOpen`. XAML assigns attributes in document order, so `IsPaneOpen="True"` written before `PaneDisplayMode="LeftMinimal"` gets overwritten.
- `IsPaneOverlay` is true only under `LeftMinimal`, and it drives the "pushes content aside / covers content" distinction: the `Left` and `LeftCompact` bars always hold layout space, whereas the layer `LeftMinimal` opens is an overlay. Minimal is not zero-footprint though — `ContentInset` keeps `CompactPaneWidth` reserved for the hamburger column.
- `IsPaneToggleOnly` is true only under `LeftMinimal` while it is closed, and the template uses it to collapse `PaneScroll` (with `PART_ItemsHost`, `PART_FooterItemsHost` and `PART_FooterDivider` inside), leaving `PART_PaneToggle` alone. Bind that read-only property to reproduce the same look in a custom template.
- In `Top` mode `IsPaneOpen` is still readable and writable but no longer affects width or insets (`UpdateMetrics` returns early), and the collapsed-state styles never trigger (`IsPaneCompact` is false).
- There is exactly one chain linking selection to content: `SelectItem` → `Frame.Navigate(TargetPageType, Tag)` → the frame's `Navigated` → `UpdateBackState()` refreshing `CanGoBack`. Reverse sync (a page calling `Frame.Navigate` itself) does not change the highlight automatically; only the four public paths `GoBack`/`GoForward`/`Navigate`/`SelectItemByPageType` synchronize it.

### NavigationViewItem / Header / Separator

Common abstract base class `NavigationViewItemBase` for all three (inherits `ContentControl`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Icon | dependency property type `object`, CLR reads/writes `IconElement` | null | Item icon. Normalized through `IconElement.CoerceIcon`: write a `SymbolRegular`/`SymbolFilled` enum value, a symbol name string (`Icon="Home24"`), an `ImageSource`, or a ready-made `IconElement`; `SymbolRegular.Empty` normalizes to null (nothing shown). |
| TargetPageType | Type | null | Page type navigated to on click; when null only the selection toggles and no page switch happens. |
| Content | object (inherits `ContentControl.Content`) | null | Item text (any visual content works too). |
| Tag | object (inherits `FrameworkElement.Tag`) | null | Passed as the navigation parameter to `Frame.Navigate(TargetPageType, Tag)`, and is also what `SelectItemByPageType(pageType, parameter)` matches on. |

`NavigationViewItem` (a selectable item, `Focusable` overridden to true):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsSelected | bool | false | Whether this is the current selected item; normally maintained by the host view. An `IsSelected="True"` written in XAML is "adopted" by the view once the template is in place and navigates to that item. When true the style shows a 3×16 accent-colored indicator bar on the left. |

Interaction: left-button release, `Enter` and `Space` all call the host view's `SelectItem(this, true)` and mark the event handled. Constructors: `NavigationViewItem()` and `NavigationViewItem(string content, IconElement icon, Type targetPageType)`.

`NavigationViewItemHeader` (section header, constructors `()` and `(string text)`): not selectable, not clickable, never enters the selection set; `IsSelected`/`TargetPageType` are meaningless for it. The style presets height 34, `SemiBold`, `IsTabStop=False`, with 40 of left padding on the text (icon slot at 12). Collapsed state: height 0 with both icon and text collapsed; `Top` mode: height 0.

`NavigationViewItemSeparator` (separator, constructor `()`): not selectable. The style gives height 16, line thickness 1, and 12 of inset on both sides; collapsed state height 12; `Top` mode height 24 with the line turned into a 1×16 vertical rule inset 8 on both sides.

### Examples

XAML (matching real usage in the Gallery main window):

```xml
<ui:FluentNavigationView x:Name="NavDemo" PaneWidth="190" PaneDisplayMode="Left">
    <ui:NavigationViewItemHeader Content="Browse" />
    <ui:NavigationViewItem Content="Start"
                           Icon="Home24"
                           IsSelected="True"
                           TargetPageType="{x:Type demo:NavHomeDemoPage}" />
    <ui:NavigationViewItem Content="Components"
                           Icon="AppsList24"
                           TargetPageType="{x:Type demo:NavComponentsDemoPage}" />
    <ui:NavigationViewItemSeparator />
    <ui:NavigationViewItemHeader Content="Details (same type, different parameter)" />
    <ui:NavigationViewItem Content="Detail A" Icon="DocumentBulletList24" Tag="A"
                           TargetPageType="{x:Type demo:NavDetailDemoPage}" />
    <ui:NavigationViewItem Content="Detail B" Icon="DocumentBulletList24" Tag="B"
                           TargetPageType="{x:Type demo:NavDetailDemoPage}" />
    <ui:FluentNavigationView.FooterItems>
        <ui:NavigationViewItem Content="Settings" Icon="Settings24"
                               TargetPageType="{x:Type demo:NavSettingsDemoPage}" />
    </ui:FluentNavigationView.FooterItems>
</ui:FluentNavigationView>
```

Switching mode, controlling expansion and reading selection from code:

```csharp
using System;
using WpfUi.Common.Controls;

private void OnNavModeChanged(object sender, SelectionChangedEventArgs e)
{
    ComboBox box = (ComboBox)sender;
    this.NavDemo.PaneDisplayMode = (NavigationPaneDisplayMode)
        Enum.Parse(typeof(NavigationPaneDisplayMode), (string)box.SelectedItem);
}

private void HookNavigation()
{
    this.NavDemo.IsPaneOpen = false;          // Under Left this collapses to a 48-wide icon strip; LeftCompact/LeftMinimal already collapsed it when the mode was assigned
    this.NavDemo.SelectionChanged += delegate
    {
        NavigationViewItem current = this.NavDemo.SelectedItem;
        Type pageType = this.NavDemo.Frame == null ? null : this.NavDemo.Frame.CurrentPageType;
        Console.WriteLine(current.Content + " -> " + pageType.Name);
    };

    // Navigate directly without a click, and move the highlight to the matching item
    this.NavDemo.Navigate(typeof(NavDetailDemoPage), "A-1002");

    if (this.NavDemo.CanGoBack)
    {
        this.NavDemo.GoBack();
    }
}
```

### Notes

- Metrics match the blueprint: item height 36 (1 margin top and bottom, so a row occupies 38), hamburger/back buttons 40×40, a 16 icon at x+12, text at x+40, selected-item indicator 3×16 in the accent color, expanded width 220, collapsed width 48, top bar height 48.
- Main items and footer items share one selection state; there is only one `SelectedItem` at a time.
- `ItemsSource` does not create items for you: the collection must already hold `NavigationViewItem` instances.
- Page types must be `FrameworkElement`-derived classes with a parameterless constructor; otherwise configure `Frame.PageFactory` first (see `FluentFrame`).
- To learn "where navigation went and how it got there", subscribe to `NavDemo.Frame.Navigated`; `SelectionChanged` only tells you the highlight changed.

## FluentTabControl

A Fluent appearance layer directly over WPF's `TabControl`: the data semantics of `Items`/`SelectedItem`/`SelectedIndex` are kept as-is, bindings and `ContentTemplate` work normally, and only the rendering and height of the header strip and content panel are unified. For "closable / addable / draggable" tabs use `FluentTabView`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| TabHeight | double | 36 (`DefaultTabHeight`) | Height of a single header. `AffectsMeasure`; carries a forced callback so anything below 24 takes effect as 24. On change it is pushed down to each `FluentTabItem`'s read-only property `StripHeight`, and it runs again after an `ItemsSource` change. |
| DefaultTabHeight | const double | 36 | Public constant for the default header height. |
| TabPages | ItemCollection | — | The tab collection, named after the blueprint: what is returned is WPF's own `Items` (the very same instance, not a snapshot), so the blueprint's `tabControl.TabPages.Add(page)` translates directly to `tabControl.TabPages.Add(new FluentTabItem(...))`. `[Browsable(false)]`; the native `Items` remains the primary usage. |

All the commonly used public properties inherited from `TabControl` are available: `Items`, `ItemsSource`, `SelectedItem`, `SelectedIndex`, `DisplayMemberPath`, `ContentTemplate`, `TabStripPlacement` (the style has triggers for both `Top` and `Bottom`, implementing `Bottom` by swapping row order — the tab itself is not redrawn), `Padding`, `Background`, `BorderBrush`. The style presets `Background = SolidBackgroundFillTertiaryBrush`, `BorderBrush = CardStrokeDefaultBrush`, and a `TabPanel` header panel (wraps automatically when it does not fit).

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectedIndexChanged | `event EventHandler` (argument is `EventArgs.Empty`) | Raised after `OnSelectionChanged`, named to match the blueprint. Fires for header clicks and for setting `SelectedItem`/`SelectedIndex` from code. |
| SelectionChanged | `event SelectionChangedEventArgs` (inherited from `Selector`) | WPF's native selection-changed event, carrying `AddedItems`/`RemovedItems`. |

### Methods

| Method | Description |
| --- | --- |
| FluentTabItem AddTab(string text, object content) | Supplies the header text and the page content in one call and appends the new tab to the end of `Items`, returning it. When the collection had no selection (`SelectedIndex < 0`) the index is set to 0 so the first page is visible immediately — WPF's own `Selector` rule, and the behaviour of the blueprint's `AddTab(text, content)`. |

### Examples

```xml
<ui:FluentTabControl x:Name="TabDemo" Height="150" TabStripPlacement="Top"
                     SelectionChanged="OnTabDemoChanged">
    <ui:FluentTabItem Header="General" Icon="AppsList24">
        <ui:FluentLabel Margin="12" Text="The selected tab and the content panel share one background." />
    </ui:FluentTabItem>
    <ui:FluentTabItem Header="About" Icon="DocumentBulletList24">
        <ui:FluentLabel Margin="12" Text="SelectedIndexChanged is mirrored to the hint below in code." />
    </ui:FluentTabItem>
</ui:FluentTabControl>
```

```csharp
using System;
using System.Windows.Controls;
using WpfUi.Common.Controls;

private void BuildTabs()
{
    FluentTabControl tabs = new FluentTabControl();
    tabs.TabHeight = 40;
    tabs.SelectedIndexChanged += delegate
    {
        FluentTabItem current = tabs.SelectedItem as FluentTabItem;
        Console.WriteLine("Current index: " + tabs.SelectedIndex + "  Tab: " + (current == null ? "none" : (string)current.Header));
    };
    tabs.Items.Add(new FluentTabItem { Header = "General", Content = new TextBlock { Margin = new Thickness(12) } });
    this.Content = tabs;
}
```

### Notes

- Tab containers are produced by `GetContainerForItemOverride` as `FluentTabItem`, so any object placed in `Items` still gets an icon-bearing Fluent header.
- Adding a page versus selecting it: putting a tab straight into `Items`/`TabPages` never touches the selection (an empty control still reads `SelectedIndex = -1` after the add, so the first page stays hidden); only `AddTab(text, content)` sets the index to 0 when there was no selection. Use `AddTab` for the blueprint's "selected as soon as it is added" behaviour, which is what it does.
- The content panel has a 1px border and `ControlCornerRadius` rounding; the whole content panel collapses when `Items` is empty; when the control is disabled overall opacity is 0.6.
- Header height affects only the container `FluentTabItem`; if you replace the template yourself, bind `Height` to `StripHeight`.

## FluentTabItem

The tab of `FluentTabControl` (inherits `TabItem`), and also the base class for `FluentTabView` tabs. Besides the parameterless constructor there is `FluentTabItem(string text, object content)`, which supplies header and content in one call, matching the blueprint's `FluentTabPage(text, content)`.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Icon | dependency property type `object`, CLR reads/writes `IconElement` | null | Icon on the left of the header, written the same way as the navigation item's `Icon` (enum / symbol name string / `ImageSource` / `IconElement`); nothing is shown when empty. The style provides a 16×16 slot with 8 of right margin. |
| IsClosable | bool | false | Whether the header draws a close button (a visibility trigger on `PART_CloseButton` in the style). `FluentTabView` pushes this down per container policy; tabs whose property was explicitly written in XAML are unaffected by the policy. |
| StripHeight | double | 36 | Read-only dependency property. The current header row height, pushed down uniformly by the owning `FluentTabControl`; the template uses it as `Height`. |

| Event | Signature | Description |
| --- | --- | --- |
| CloseRequested | routed event (`RoutingStrategy.Bubble`, `RoutedEventHandler`), CLR wrapper `event RoutedEventHandler CloseRequested` | Bubbles when the close button inside the header is pressed; `FluentTabView` `AddHandler`s it once in its constructor and decides whether to actually close. When using `FluentTabControl` alone you must handle it yourself (the tab is not removed automatically). |

The protected virtual method `OnIsClosableValueChanged()` is called when the `IsClosable` property changes, letting derived classes tell "a user assignment" apart from "a container-policy push". Properties inherited from `TabItem` such as `Header`, `Content`, `IsSelected` work unchanged.

## FluentTabView

Browser-style tabs: inherits `FluentTabControl` and adds "closable tabs + a plus button in the header area + drag a header to reorder". When the headers do not fit, `TabPanel` wraps them into stacked rows automatically.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CanAddTabs | bool | true | Whether the plus button in the top-right (`PART_AddButton`) is shown and adding is allowed. The style collapses the button when false; `AffectsMeasure`. |
| CanReorderTabs | bool | true | Whether holding a header and dragging left/right reorders tabs. |
| CanCloseTabs | bool | true | Default closability policy for tabs. On change the value is pushed to every `FluentTabViewItem` whose `IsClosable` **was never explicitly set by the user**; it also runs again after `Items` changes (XAML tabs enter the collection as a batch). |
| SelectedTab | FluentTabViewItem | null when nothing is selected | Plain CLR property (`[Browsable(false)]`); reads and writes forward to `SelectedItem`. |
| SelectedPage | FluentTabViewItem | null when nothing is selected | Named after the blueprint (which calls a page `FluentTabViewPage`): reads and writes forward to `SelectedTab`, so the two are always the same tab. Writable, and assigning null clears the selection. `[Browsable(false)]`; `SelectedTab`/`SelectedItem` remain the primary usage. |
| Pages | ItemCollection | — | The page collection, named after the blueprint: what is returned is `Items` itself, so it can be enumerated and edited directly. `[Browsable(false)]`; the native `Items` remains the primary usage. |

Inherits `TabHeight` (also default 36, lower bound 24) and the full set of `TabControl` properties; the style presets `Background=Transparent`, `BorderBrush=DividerStrokeDefaultBrush`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| TabAdding | `event EventHandler<TabViewTabAddingEventArgs>` | Raised just before a tab is added (clicking the plus button or calling `AddTab`). Handlers may replace `args.Tab` (supplying their own tab) or set `args.Cancel = true` to abort the add. Derived classes may override `OnTabAdding`. |
| TabClosing | `event EventHandler<TabViewTabClosingEventArgs>` | Raised just before a tab closes (the tab's close button, or `CloseTab`/`CloseSelectedTab`). Setting `args.Cancel = true` keeps the tab. Derived classes may override `OnTabClosing`. |
| SelectedIndexChanged / SelectionChanged | see `FluentTabControl` | Selection changes caused by adding or removing tabs trigger these too. |

Event arguments:

| Type | Member | Description |
| --- | --- | --- |
| TabViewTabAddingEventArgs : CancelEventArgs | Tab (`FluentTabViewItem`, read/write), Page (blueprint-named alias, the very same object as `Tab`, also read/write), Cancel (inherited) | With `AddTab(null, title)` the initial `Tab` is null and the view creates one, setting its title to `title` (when `title` is null, `UiText.TabFallback(Items.Count + 1)` supplies the name in the host UI language). |
| TabViewTabClosingEventArgs : CancelEventArgs | Tab (`FluentTabViewItem`, read-only), Page (blueprint-named alias, read-only, the very same object as `Tab`), Cancel (inherited) | The tab about to close. |

Public methods:

| Method | Description |
| --- | --- |
| FluentTabViewItem AddTab() | Equivalent to clicking the plus button, i.e. `AddTab(null, null)`. |
| FluentTabViewItem AddTab(FluentTabViewItem tab, string title) | Raises `TabAdding` first; returns null when cancelled. Creates a new tab when none is given, taking the title from `title` or, when that is null, a fallback name picked from the host UI culture via `UiText.TabFallback` ("Tab N" under an English culture, the Chinese equivalent otherwise); when a tab is given and `title` is non-empty its `Title` is rewritten. A new tab that was not explicitly assigned `IsClosable` inherits the current `CanCloseTabs`. It is selected immediately after being added, and the tab actually added is returned. |
| bool CloseTab(FluentTabViewItem tab) | Removes from `Items` after going through `TabClosing`. Returns false when tab is null, does not belong to this view, or the close is cancelled. |
| bool CloseSelectedTab() | Closes `SelectedTab`. |
| void AddPage(FluentTabViewItem page) | The blueprint's `AddPage(page)`: equivalent to `AddPage(page, null)`. |
| void AddPage(FluentTabViewItem page, string title) | The registration entry point named after the blueprint; it **does not raise `TabAdding`** (only `AddTab` does). Nothing is registered twice when `page` is null or already in `Items`; a non-empty `title` rewrites its `Title` while null keeps the tab's own. A tab that was not explicitly assigned `IsClosable` inherits the current `CanCloseTabs`. When nothing was selected the new tab becomes selected (the blueprint's "first page is selected automatically"); an existing selection is never taken over. |

### Examples

```xml
<ui:FluentTabView x:Name="TabViewDemo" Height="180"
                  CanAddTabs="True" CanCloseTabs="True" CanReorderTabs="True">
    <ui:FluentTabViewItem Title="Home" Icon="Home24">
        <ui:FluentLabel Margin="12" Text="Drag a header left or right to reorder; click the close button to close this page." />
    </ui:FluentTabViewItem>
    <ui:FluentTabViewItem Title="Document.docx" Icon="DocumentBulletList24">
        <ui:FluentLabel Margin="12" Text="The title comes from the Title property; content is still a plain Content." />
    </ui:FluentTabViewItem>
    <ui:FluentTabViewItem Title="Pinned page" Icon="AppsList24" IsClosable="False">
        <ui:FluentLabel Margin="12" Text="This page sets IsClosable=False explicitly, so the container policy does not apply." />
    </ui:FluentTabViewItem>
</ui:FluentTabView>
```

```csharp
using System;
using System.Collections.Generic;
using System.Windows.Threading;
using WpfUi.Common.Controls;

// Tabs with unsaved content, maintained by the editing logic
private readonly List<FluentTabViewItem> _dirtyTabs = new List<FluentTabViewItem>();

private void HookTabView()
{
    this.TabViewDemo.TabClosing += delegate(object sender, TabViewTabClosingEventArgs e)
    {
        if (this._dirtyTabs.Contains(e.Tab))
        {
            e.Cancel = true;   // Do not close while there is unsaved content
            return;
        }

        // The collection only changes after the close; defer the stats refresh to Background priority
        this.TabViewDemo.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdateTabViewHint));
    };

    FluentTabViewItem added = this.TabViewDemo.AddTab(null, "New document.txt");
    Console.WriteLine(added == null ? "Add cancelled" : added.Title);
}

private void UpdateTabViewHint()
{
    FluentTabViewItem current = this.TabViewDemo.SelectedTab;
    this.TabViewHint.Text = "Tab count: " + this.TabViewDemo.Items.Count
        + "  Current: " + (current == null ? "(none)" : current.Title);
}
```

### Notes

- Preconditions for drag reorder: `CanReorderTabs` is true, the left button is held, and **`ItemsSource` binding is not in use** (when `ItemsSource != null` dragging is simply not taken over, to avoid mutating a read-only view). A press plus more than 4 DIP of movement counts as a drag; the drop position inserts at the index of the tab under the pointer.
- Reordering keeps the selection **by object reference**: when the dragged tab is the selected one, `RemoveAt` makes the `Selector` drop the selection and the content area goes blank, so `SelectedItem` is restored by reference after the insert (same rule as the blueprint's `MoveTab`).
- Drag state has three teardown paths: a normal release, the mouse capture being taken by something else (`LostMouseCapture`, which is exactly what the blueprint's `OnCaptureLost` covers), and a move event that already reports the button released. Every one of them must reset `_isDraggingTab` / `_dragIndex`, otherwise a stale index makes the next casual sweep across the header reorder tabs by accident.
- Tab appearance differs from a plain tab: the browser-style look uses `ControlFillDefault` as the selected background, a 2px accent bar on top (inset 8 on both sides), and 8 rounding on the top corners; the content area draws only a hairline and rounds the two bottom corners by 4.
- `Title` takes priority as the heading: in the style, when `Header` is null `TitleSite` (a `TextBlock` with `TextTrimming=CharacterEllipsis`) is shown; setting `Header` switches rendering to `HeaderSite` displaying `Header`.
- The "explicit" test for `IsClosable` includes the case "written in XAML but equal to the default value" — the implementation reads the local-value snapshot, so `IsClosable="False"` always takes effect.

## FluentTabViewItem

The tab of `FluentTabView`, inheriting `FluentTabItem` (so `Icon`, `IsClosable`, `StripHeight`, `CloseRequested` are all available).

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | string.Empty | Tab title, corresponding to each page's `Text` in the blueprint's page collection. `AffectsMeasure`. When set together with `Header`, the header shows `Header` (see the trigger rule above). |

`ContentControl.Content` is still the page content. Internally there is also a check for whether `IsClosable` "was explicitly set by the user", used to make the container policy skip that tab (not public API).

## FluentBreadcrumbBar

A breadcrumb bar: inherits `ItemsControl` and presents a hierarchy path as "items + right-pointing chevron separators", with the last item being the current page. Clicking a non-final item raises `ItemClicked`; the control performs no navigation itself.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | ItemCollection (inherits `ItemsControl`) | empty collection | The path segments. Strings display directly; other objects display via `ToString()`; a `FluentBreadcrumbItem` is used as the container as-is with no extra wrapping. |
| ItemsSource | IEnumerable (inherits `ItemsControl`) | null | Use this when binding a data source; note that you should then change the data source rather than call `SetPath`. |

This class declares no new dependency properties. Style presets: `Background=Transparent`, `MinHeight=ControlSmallHeight`, `Focusable=False`, horizontal `StackPanel` panel.

Public method: `void SetPath(params string[] items)` — clears `Items` and rebuilds the path wholesale (corresponds to the blueprint's `SetPath`); passing null is equivalent to clearing.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| ItemClicked | routed event `ItemClickedEvent` (`RoutingStrategy.Bubble`, `EventHandler<FluentBreadcrumbItemEventArgs>`), CLR wrapper `event EventHandler<FluentBreadcrumbItemEventArgs>` | Raised when a **non-final** item is clicked. The bubbling strategy lets you attach a single handler at window level. |

`FluentBreadcrumbItemEventArgs` (inherits `RoutedEventArgs`, constructible only from inside the control):

| Member | Type | Description |
| --- | --- | --- |
| Index | int | Index of the clicked item in the path (0-based). When the container has not been generated and the index cannot be resolved, the event is **not** raised. |
| Item | object | The `Content` of that item's container (i.e. the original data item; for a string path it is the item's text). |

### FluentBreadcrumbItem

The automatically generated item container (you may also place it in `Items` by hand), inheriting `ButtonBase`.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsCurrentPage | bool | false | Whether this is the final item in the path (the current page). The dependency property is public (template triggers need it) but the CLR setter is `internal`, so it is read-only from outside and maintained by the parent bar. When true the item is not clickable (`ItemClicked` does not fire), leaves the Tab order (`Focusable=false`, `IsTabStop=false`), hides its separator, drops the hand cursor and hover background, and switches weight to `SemiBold`. |

`Content`, `Click`, `IsEnabled` and the rest inherited from `ButtonBase`/`ContentControl` work as usual; the style gives `Padding=6,2`, `Cursor=Hand`, hover `SubtleFillSecondary`, pressed `SubtleFillTertiary`, and uses `ChevronRight24` for the separator (glyph `F2B1`, size 12, `TextFillSecondary`).

### Examples

```xml
<ui:FluentBreadcrumbBar x:Name="CrumbDemo" ItemClicked="OnCrumbClicked" />
```

```csharp
using System;
using WpfUi.Common.Controls;

private readonly string[] _crumbFull = new string[] { "Home", "Documents", "Projects", "WpfUi.Common" };

private void ShowPath()
{
    this.CrumbDemo.SetPath(_crumbFull);
}

private void OnCrumbClicked(object sender, FluentBreadcrumbItemEventArgs e)
{
    // The control does not navigate for you: truncate the path by index and handle the rest yourself (e.g. switch pages too)
    string[] truncated = new string[e.Index + 1];
    Array.Copy(_crumbFull, truncated, e.Index + 1);
    this.CrumbDemo.SetPath(truncated);
    this.CrumbHint.Text = "Back to: " + e.Item;
}
```

### Notes

- Timing of the "current page" mark: changes to `Items` defer the pass to `DispatcherPriority.Loaded` (collection changes precede container generation), with one extra pass when the template is applied and when generator state changes, so the first frame is already correct.
- Clicking the final item does not raise `ItemClicked`; this differs from the blueprint, where the final item's click triggers the event as well.
- When there are more items than fit on one row the horizontal `StackPanel` simply overflows (no wrapping, no collapsing); in a narrow window wrap it in a `FluentScrollViewer` or cap the item count yourself.

## FluentPage

Base class for navigable pages (inherits `UserControl`, implements `INavigationAware`): brings its own Fluent layer surface background and page padding, and declares how it is cached in a navigation frame. To make a business page navigable by `FluentFrame`, simply change the XAML root element to `<ui:FluentPage>`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| NavigationCacheMode | NavigationCacheMode | NavigationCacheMode.Enabled | This page's caching policy in the host `FluentFrame`; see the enum below. |

Constructor presets: `Padding = new Thickness(24, 16, 24, 24)`, and the background bound as a resource reference to `LayerFillDefaultBrush` (recolors automatically with the theme). Everything else is inherited from `UserControl`. The class is marked `ToolboxItem(false)`: a page is a navigation target, not something you drop onto a designer.

### Events

This class declares no new events and inherits all the standard `UserControl` events. Page lifecycle comes from overriding the virtual methods:

| Protected virtual method | Description |
| --- | --- |
| `protected virtual void OnNavigatedTo(NavigationEventArgs e)` | Called after the page becomes the current page (including forward, back, and refreshing back onto this page). |
| `protected virtual void OnNavigatedFrom(NavigationEventArgs e)` | Called just before the page stops being the current page. |

`INavigationAware` is an explicit implementation on `FluentPage` (forwarding to the two virtual methods above), so derived classes only override the `protected virtual` versions. To add lifecycle to any `FrameworkElement` that is not a `FluentPage`, implement the `INavigationAware` interface yourself (the same two methods); `FluentFrame` probes with `as INavigationAware`.

### NavigationCacheMode

| Value | Description |
| --- | --- |
| Disabled | Not cached. On leave the page is removed from `FluentFrame.Children` and reconstructed on re-entry. |
| Enabled | Participates in caching, bounded by the `FluentFrame.CacheSize` limit (default). When over the limit the earliest added entry is evicted first (FIFO; a cache hit moves the entry to the tail of the queue). |
| Required | Must be cached: not counted against capacity and never evicted. |

### NavigationMode and NavigationEventArgs

`NavigationMode` identifies how this arrival happened: `New` (a fresh navigation), `Back` (back), `Forward` (forward), `Refresh` (navigating again to the same "type + parameter", which only resets the lifecycle and adds no history entry).

`NavigationEventArgs` (sealed, inherits `EventArgs`, constructor is `internal`):

| Property | Type | Description |
| --- | --- | --- |
| PageType | Type | Target page type. |
| Parameter | object | Navigation parameter; the same type with a different parameter counts as a different page instance. |
| Mode | NavigationMode | How the page was reached. |
| CacheMode | NavigationCacheMode | The cache mode in effect for the target page at that moment. |

### Examples

```xml
<ui:FluentPage x:Class="Demo.DetailPage"
               xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
               xmlns:ui="http://schemas.wpfui-common/2026/xaml">
    <StackPanel>
        <ui:FluentLabel Text="Details" FontSize="20" UseSecondaryColor="False" />
        <ui:FluentLabel x:Name="ParamLabel" Margin="0,12,0,0" />
    </StackPanel>
</ui:FluentPage>
```

```csharp
using System;
using WpfUi.Common.Controls;

namespace Demo
{
    // Instances with the same parameter are reused; different parameters cache independently
    public partial class DetailPage : FluentPage
    {
        public DetailPage()
        {
            InitializeComponent();
            NavigationCacheMode = NavigationCacheMode.Enabled;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            this.ParamLabel.Text = "Parameter: " + e.Parameter + "  Mode: " + e.Mode;
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            // Pause animations and commit edits before leaving
        }
    }
}
```

## FluentFrame

A navigation host with history and parameter-keyed caching (inherits `Grid`): caches instances by "page type + navigation parameter" and stacks them in the same position, switching visibility to display one. WPF's own `Frame` is deliberately not reused — it attaches history to an application-level journal and cannot distinguish instances of one type by parameter; pages that hit this cache therefore keep their bindings and input-focus state.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CurrentPage | FrameworkElement | null | Read-only (`private set`); the page instance currently displayed. |
| CurrentPageType | Type | null | Read-only; the current page type (null with no navigation record). |
| CurrentParameter | object | null | Read-only; the navigation parameter used to reach the current page. |
| CurrentCacheMode | NavigationCacheMode | the enum default Disabled before any navigation | Read-only; the cache mode in effect for the current page; anything that is not a `FluentPage` is treated as `Enabled`. |
| CanGoBack | bool | false | Read-only; back is available when the history index is greater than 0. |
| CanGoForward | bool | false | Read-only; forward is available when the history index sits before the last entry. |
| CacheSize | int | 10 | Limit on the number of `Enabled` pages; a negative value is treated as 0 (no exception), and 0 keeps only the current page. Assigning triggers a cache trim immediately. `Required` pages are not counted. |
| PageFactory | Func&lt;Type, object, FrameworkElement&gt; | null | Page factory replacing the default reflective parameterless construction. Arguments are the page type and the navigation parameter; returning null throws `InvalidOperationException`. |

All of the above are plain CLR properties (not dependency properties); `RowDefinitions`/`Children` and the rest inherited from `Grid` work as usual, but page instances are docked by this control itself — do not put pages into `Children` by hand.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| Navigated | `event EventHandler`, the actual argument is always a `NavigationEventArgs` | Raised after every completed navigation, including `Navigate`, `GoBack`, `GoForward` and the in-place refresh for the same "type + parameter". Callback order: `OnNavigatedFrom` on the old page, then `OnNavigatedTo` on the new page, then this event. |

Public methods:

| Method | Description |
| --- | --- |
| FrameworkElement Navigate(Type pageType) | Navigates to the given page type with an empty parameter (the type must be assignable to `FrameworkElement`); returns the page instance. |
| FrameworkElement Navigate(Type pageType, object parameter) | Navigates with a parameter. `parameter` participates in both the cache key and the history entry, so one type with different parameters yields different instances; read it back through `e.Parameter` in `OnNavigatedTo`. |
| TPage Navigate&lt;TPage&gt;() where TPage : FrameworkElement | Generic navigation returning a strongly typed page. |
| TPage Navigate&lt;TPage&gt;(object parameter) where TPage : FrameworkElement | Generic navigation with a parameter. |
| void GoBack() / void GoForward() | One step back or forward through history, with `Mode` `Back`/`Forward` respectively; returns immediately when going is not possible, without throwing. |
| void ClearNavigation() | Clears history, cache and the current page (all cached pages and the current one are removed from `Children`). |

When `pageType` is null or not a `FrameworkElement`-derived type, an `ArgumentException` is thrown (parameter name `pageType`).

### Examples

```csharp
using System;
using WpfUi.Common.Controls;

// A page that needs constructor arguments and has no public parameterless constructor
public class OrderPage : FluentPage
{
    public OrderPage(string orderId)
    {
        this.OrderId = orderId;
    }

    public string OrderId { get; private set; }
}

private void BuildFrame()
{
    FluentFrame frame = new FluentFrame();
    frame.CacheSize = 6;

    // Pages missing a parameterless constructor go to the factory; the rest fall back to default reflective construction
    frame.PageFactory = delegate(Type pageType, object parameter)
    {
        if (pageType == typeof(OrderPage))
        {
            return new OrderPage((string)parameter);
        }

        return Activator.CreateInstance(pageType) as FrameworkElement;
    };

    frame.Navigated += delegate(object sender, EventArgs e)
    {
        NavigationEventArgs args = (NavigationEventArgs)e;
        Console.WriteLine(args.PageType.Name + " [" + args.Mode + "] " + args.Parameter);
    };

    frame.Navigate<HomePage>();
    frame.Navigate(typeof(OrderPage), "A-1001");
    frame.Navigate(typeof(OrderPage), "A-1002");   // Separate instances, never overwriting each other

    if (frame.CanGoBack)
    {
        frame.GoBack();
    }

    if (frame.CanGoForward)
    {
        frame.GoForward();
    }
}
```

### Notes

- Both the cache key and the history entry are "page type + parameter", so one type with different parameters is never mistaken for the same page and reused.
- Navigating to a new page from the current position truncates the forward history after it (like a browser); navigating again to a "type + parameter" identical to the current page triggers only one `Mode = Refresh` callback and adds no history entry.
- On leaving a page, a `Disabled` page (and an `Enabled` page when `CacheSize = 0`) is only removed from `Children`; it is **not** `Dispose`d. This differs from the blueprint (WinForms required `Dispose`). WPF elements are handled by garbage collection, so if a page subscribes to external static events, unsubscribe in `OnNavigatedFrom` yourself.
- During cache trimming, the current page, the target page and `Required` pages are never evicted; eviction starts from the earliest added entry.
- Theming: the constructors of `FluentTabControl`/`FluentTabView`/`FluentBreadcrumbItem` call `ApplicationThemeManager.EnsureInstalled(this)`; all navigation-view and frame colors go through `DynamicResource` and follow the theme automatically.

## API cross-check notes

This chapter was verified against the source line by line. The following members are close to blueprint/WinUI naming but **do not exist** in this library, so do not copy them into code:

- `FluentNavigationView` has no `ItemInvoked`, `SelectionChangeCompleted`, `Header`, `IsBackButtonEnabled`, `MenuItemTemplate`; `SelectionChanged`'s argument is an empty `EventArgs`.
- There are no event-argument types like `NavigationViewItemInvokedEventArgs`/`NavigationViewSelectionChangedEventArgs`; the only navigation context is `NavigationEventArgs` (from `FluentFrame.Navigated`).
- `PaneDisplayMode` has only the four members `Left`/`LeftCompact`/`LeftMinimal`/`Top`, no `Right`, and no `Auto` that switches modes by window width the way WinUI does — when to switch is the caller's decision, and the section above documents how switching interacts with `IsPaneOpen`.
- The blueprint's `MenuItems`/`FooterMenuItems` are called `Items`/`FooterItems` in the WPF version, and the collection element type is `NavigationViewItemBase`.
- Assigning a negative value to `FluentFrame.CacheSize` does not throw (it is treated as 0); the blueprint's `ArgumentOutOfRangeException` behavior was not kept; the base-class requirement of `Navigate`'s page is `FrameworkElement` rather than `Control`.
- `FluentBreadcrumbBar` has no plain `ItemClicked(object, int)`-style event, only the routed event; clicking the final item triggers nothing.
