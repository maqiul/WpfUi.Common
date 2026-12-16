# Controls · Buttons and Basics

> Language: English | [简体中文](../controls-buttons.md) <!--lang-->

This document covers the properties, events and usage of the button family in WpfUi.Common (`FluentButton` and its derived classes) together with the lightweight base controls. Every API matches the source under the `WpfUi.Common.Controls` namespace, and each control name maps one-to-one to the control of the same name in the blueprint WinformUi.

XAML examples all use the library's XML namespace:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

`FluentButton`, `FluentToggleButton`, `FluentHyperlinkButton`, `FluentSplitButton`, `FluentDropDownButton`, `FluentProgressButton`, `FluentGotoTop`, `FluentButtonGroupItem`, `FluentShield` and `FluentTag` all implement `IAppearanceControl` and `IIconControl`. The `ControlAppearance` enum has exactly nine values: `Secondary` (default neutral fill), `Primary` (accent color), `Info`, `Success`, `Caution`, `Danger`, `Transparent`, `Dark`, `Light`. The `Icon` property accepts a `SymbolRegular` member name as a string (`Icon="Send24"`) as well as an `IconElement`, a `SymbolFilled` or an `ImageSource`; `IconElement.CoerceIcon` normalizes all of them.

## FluentButton

A Fluent-style button derived from the native WPF `Button`, completing the blueprint `FluentButton` with nine appearances, an icon slot and corner radius; all colors come from theme token resources.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Appearance | ControlAppearance | Secondary | Appearance semantics; decides the whole normal / hover / pressed / disabled color set |
| Icon | IconElement (dependency property registered as object) | null | Icon to the left of the text; accepts a symbol name string. The icon slot collapses when null |
| CornerRadius | CornerRadius | new CornerRadius(4) (FluentMetrics.ControlCornerRadius) | Button corner radius (DIP) |

`Content`, `Command`, `CommandParameter` and `CommandTarget` inherited from `Button` work the same way; the style sets `Padding` to `11,5,11,6`, `MinWidth` to 32 and `MinHeight` to the `ControlHeight` token.

### Events

No new events. Use the inherited `ButtonBase.Click` (RoutedEventHandler) and the keyboard / mouse routed events.

### Examples

```xml
<ui:FluentButton Content="OK" Appearance="Primary" Icon="Send24" Click="OnSend" />
```

```csharp
FluentButton sendButton = new FluentButton();
sendButton.Content = "Send";
sendButton.Appearance = ControlAppearance.Primary;
sendButton.Icon = SymbolRegular.Send24;
sendButton.Click += OnSend;
```

### Notes

- The constructor calls `ApplicationThemeManager.EnsureInstalled` and sets `AppearanceBehavior.ApplyAppearance` to true, so tokens are re-read automatically on theme change with no manual refresh.
- When `Icon` was never assigned explicitly the text is not offset: the template watches the icon slot's `Visibility` and drops the 8 DIP spacing at the same time the icon collapses.
- After `Appearance` changes, the protected virtual method `OnAppearanceChanged(previous, current)` is called so derived controls can synchronize their extra colors (the only public extension point of this class is properties; methods are protected).

## FluentToggleButton

A toggle button (stays selected after being pressed), derived from the native WPF `ToggleButton`. Corresponds to the control of the same name in the blueprint; unlike the blueprint it does not inherit `FluentButton` but carries the same three appearance properties of its own.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Appearance | ControlAppearance | Secondary | Button appearance; under `Secondary` the selected state is rendered with the accent color |
| Icon | IconElement (dependency property registered as object) | null | Icon to the left of the text |
| CornerRadius | CornerRadius | new CornerRadius(4) | Button corner radius (DIP) |
| IsChecked | bool? | false | Selected state inherited from `ToggleButton` |

The style sets `Padding` to `11,5,11,6`, `MinWidth` to 32 and `MinHeight` to `ControlHeight`; the shell template is shared with the plain button.

### Events

The blueprint-named `CheckedChanged` (`EventHandler`): raised after the `IsChecked` property changes; derived classes may override `OnCheckedChanged(EventArgs)`. The inherited `Checked` / `Unchecked` / `Indeterminate` (all RoutedEventHandler) and `Click` remain available.

### Examples

```xml
<ui:FluentToggleButton Content="Pin to top" Icon="Pin24" Checked="OnPinChanged" Unchecked="OnPinChanged" />
```

```csharp
FluentToggleButton pinButton = new FluentToggleButton();
pinButton.Content = "Pin to top";
pinButton.Icon = SymbolRegular.Pin24;
pinButton.Checked += OnPinChanged;
pinButton.Unchecked += OnPinChanged;

private void OnPinChanged(object sender, RoutedEventArgs e)
{
    FluentToggleButton source = (FluentToggleButton)sender;
    Topmost = source.IsChecked == true;
}
```

### Notes

- Implements `ICheckableAppearanceControl` (the interface exposes only `ControlAppearance Appearance` and read-only `bool? IsChecked`).
- The appearance is a "button", not a check box; it suits toolbar switch scenarios.

## FluentHyperlinkButton

A hyperlink button derived from `FluentButton`: transparent appearance + hand cursor + accent-colored text, with an optional `NavigateUri` that opens the address using the system default handler.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| NavigateUri | string | string.Empty | When non-empty, the address is opened with the system default handler after a click |

The constructor uses `SetCurrentValue` to set `Appearance` to `Transparent`, so `Appearance` can still be overridden in XAML; it also sets `Cursor = Cursors.Hand` and `Padding = 8,4,8,4`. The style additionally gives `MinWidth` 0, `BorderThickness` 0 and left-aligned content.

### Events

No new events. Use the inherited `Click`.

### Examples

```xml
<ui:FluentHyperlinkButton Content="View online docs" NavigateUri="https://example.com/docs" />
<ui:FluentHyperlinkButton Content="Open settings page" Click="OnOpenSettings" />
```

### Notes

- Navigation is best effort: exceptions thrown by `Process.Start` are swallowed and never interrupt the click flow.
- To only react to the click without opening a link, leave `NavigateUri` empty and subscribe to `Click`.

## FluentToggleSwitch

A toggle switch: a 40×20 pill track plus a sliding knob, with the text to the right of the track changing with the checked state. Corresponds to the blueprint `FluentToggleSwitch`; the state property keeps WPF's `IsChecked`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| OnContent | string | `UiText.Get("On")`: literal Chinese `"开"`, `"On"` otherwise | Text shown to the right of the track when checked; the segment collapses when empty. The default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md). |
| OffContent | string | `UiText.Get("Off")`: literal Chinese `"关"`, `"Off"` otherwise | Text shown to the right of the track when unchecked; the segment collapses when empty. Same culture-resolved default. |
| Content | object | null | Label text to the left of the track (inherited from `ContentControl`) |
| IsChecked | bool? | false | Switch state |

Public constants: `FluentToggleSwitch.TrackWidth = 40`, `FluentToggleSwitch.TrackHeight = 20`.

### Events

The blueprint-named `CheckedChanged` (`EventHandler`): raised after `IsChecked` changes; derived classes may override `OnCheckedChanged(EventArgs)`. The inherited `Checked` / `Unchecked` / `Click` remain available.

### Examples

```xml
<ui:FluentToggleSwitch Content="Start on boot" OnContent="On" OffContent="Off" IsChecked="True" />
```

```csharp
FluentToggleSwitch startupSwitch = new FluentToggleSwitch();
startupSwitch.Content = "Start on boot";
startupSwitch.OnContent = "On";
startupSwitch.OffContent = "Off";
startupSwitch.IsChecked = true;
```

### Notes

- Track colors are `ControlAltFillSecondaryBrush` / hover `ControlAltFillTertiaryBrush` / pressed `ControlAltFillQuarternaryBrush`, switching to `AccentFillDefaultBrush` once checked; all come from theme tokens.
- The only difference from `FluentToggleButton` is the shape: one is a button shell, the other a pill track.

## FluentSplitButton

A split button with the inheritance chain `FluentSplitButton → FluentFlyoutButton → FluentButton`. The left half executes the command / raises `Click`; the right half is a 32 DIP arrow zone that only opens the overlay surface. Corresponds to the blueprint `FluentSplitButton`; the overlay changes from a `ContextMenuStrip` to a `Popup` in the template (`PART_Popup`).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Flyout | object | null | Content of the overlay opened by the arrow; usually a `FluentMenu` or a panel |
| FlyoutContentTemplate | DataTemplate | null | Content template used when `Flyout` holds a data object |
| IsFlyoutOpen | bool | false | Whether the overlay is open; two-way binding by default |
| FlyoutPlacement | PlacementMode | PlacementMode.Bottom | Placement of the overlay relative to the button |
| MaxFlyoutHeight | double | double.NaN | Maximum overlay height; NaN means unlimited, overflow scrolls internally |
| FlyoutMatchesButtonWidth | bool | true | Whether the overlay's minimum width follows the button width |
| Appearance | ControlAppearance | Secondary | Inherited from `FluentButton`; button colors |
| Icon | IconElement (dependency property registered as object) | null | Inherited from `FluentButton` |
| CornerRadius | CornerRadius | new CornerRadius(4) | Inherited from `FluentButton` |

Public constant: `FluentFlyoutButton.ChevronHitZone = 32` (arrow hit-zone width, DIP). The style sets `Padding = 11,5,40,6`, a vertical divider (32 reserved on the right, 6 top and bottom) and the arrow glyph `&#xE70D;`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| FlyoutOpened | EventHandler | Raised after `IsFlyoutOpen` becomes true |
| FlyoutClosed | EventHandler | Raised after `IsFlyoutOpen` becomes false |

The inherited `Click` fires only in the primary action zone: when the press lands in the arrow hit zone `OnClick` returns immediately and neither `Click` nor `Command` runs (same as the blueprint).

### Methods

| Method | Description |
| --- | --- |
| void OpenFlyout() | Opens the overlay |
| void CloseFlyout() | Closes the overlay |
| void ToggleFlyout() | Toggles the overlay |

### Examples

```xml
<ui:FluentSplitButton Content="Send" Appearance="Primary" Icon="Send24" Click="OnSend">
    <ui:FluentSplitButton.Flyout>
        <StackPanel Margin="8">
            <ui:FluentMenuItem Header="Send later" />
            <ui:FluentMenuItem Header="Mark important" />
        </StackPanel>
    </ui:FluentSplitButton.Flyout>
</ui:FluentSplitButton>
```

### Notes

- Keyboard: Esc closes the overlay, F4 opens / closes it.
- When the overlay is already open, that click is consumed by the `StaysOpen="False"` popup to close it, so the arrow zone is not evaluated again.
- If `Flyout` is replaced while the overlay is open, the overlay closes and reopens once so the new content appears immediately.

## FluentDropDownButton

A drop-down button that also inherits `FluentFlyoutButton`: the whole button is one hit zone, a click opens the overlay, and the primary command is not swallowed. Corresponds to the blueprint `FluentDropDownButton`.

### Properties

Identical to `FluentSplitButton` (`Flyout`, `FlyoutContentTemplate`, `IsFlyoutOpen`, `FlyoutPlacement`, `MaxFlyoutHeight`, `FlyoutMatchesButtonWidth` plus the inherited `Appearance` / `Icon` / `CornerRadius`); the difference is in the style: `Padding = 11,5,36,6`, a right-aligned arrow, no vertical divider.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| FlyoutOpened | EventHandler | Raised after the overlay opens |
| FlyoutClosed | EventHandler | Raised after the overlay closes |

The inherited `Click` fires on every click (`Command` / `Click` run first, then the overlay is guaranteed open).

### Methods

`OpenFlyout()` / `CloseFlyout()` / `ToggleFlyout()`, same as `FluentSplitButton`.

### Examples

```xml
<ui:FluentDropDownButton Content="Export" Icon="Share24">
    <ui:FluentDropDownButton.Flyout>
        <ui:FluentMenu>
            <ui:FluentMenuItem Header="Export as CSV" />
            <ui:FluentMenuItem Header="Export as XLSX" />
        </ui:FluentMenu>
    </ui:FluentDropDownButton.Flyout>
</ui:FluentDropDownButton>
```

## FluentButtonGroup

A segmented button group derived from `ItemsControl`: several mutually exclusive or stackable segments drawn inside one Fluent shell. Corresponds to the blueprint `FluentButtonGroup` (which custom-draws the whole strip; here a real `ItemsControl` + `FluentButtonGroupPanel` is used).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectionMode | FluentButtonGroupSelectionMode | Single | Click semantics; existing selection is cleared on change |
| Appearance | ControlAppearance | Primary | Color of the selected segment, pushed down to every segment |
| CornerRadius | CornerRadius | new CornerRadius(4) | Shell corner radius; only the first and last segment keep their outer corners |
| Gap | double | 1 (FluentButtonGroup.SegmentGap) | Spacing between adjacent segments (DIP); negative and non-finite values are treated as 0, capped at `MaxGap` = 4096 (coercion callback; `FluentButtonGroupPanel.Gap` follows the same rule) |
| SelectedIndex | int | -1 | Index of the focused segment, -1 for none; out-of-range values are clamped, two-way binding by default |
| SelectedItem | object | null | Data item of the selected segment, two-way binding by default |
| SelectedValue | object | null | Value of the selected segment taken through `ValueMemberPath`, two-way binding by default |
| ValueMemberPath | string | string.Empty | Value property path, equivalent to the blueprint's `ValueMember` |
| ValueMember | string | string.Empty | Blueprint compatibility alias, backed by this control's own `ValueMemberPath` (the native name stays the primary usage). The control maintains `SelectedValue` itself, so this **does not map to the native `SelectedValuePath`**, which is the single-selection `Selector` convention and does not fit the multi-valued selection used here |
| TextSelector | Func&lt;object, string&gt; | null | Code-side segment text selector; when non-null it overrides how text is read from `DisplayMemberPath` / `ItemTemplate` |
| Items | ItemCollection | — | Inherited from `ItemsControl.Items`; write child elements directly in XAML and data items are automatically wrapped in a `FluentButtonGroupItem` segment container |
| ItemsSource | IEnumerable | null | Inherited from `ItemsControl.ItemsSource`; segments from a data source |
| DataSource | object | null | Blueprint compatibility alias: on set the source is flattened with the blueprint's rules and written into `ItemsSource`; on get it returns the object originally assigned (not `ItemsSource`). Accepts a plain `IEnumerable`, an `IListSource`, and DataTable / DataSet (with `DataMember`); this library does not reference `System.Data`, so those are expanded through reflection. `ItemsSource` stays the primary usage |
| DataMember | string | string.Empty | Blueprint compatibility alias: the table name to use when the data source is a DataSet; a change re-resolves the source under the new name |
| DisplayMemberPath | string | null | Inherited from `ItemsControl.DisplayMemberPath`; property path for the segment text |
| DisplayMember | string | string.Empty | Blueprint compatibility alias, backed by the native `DisplayMemberPath` (the native name stays the primary usage); lower priority than `TextSelector` |
| ActiveIndices | IEnumerable&lt;int&gt; | — | Read-only; indexes of the currently selected segments (in order) |
| ActiveItems | IList | — | Read-only; data items of the selected segments |

Public constants: `ShellPadding = 3`, `SegmentGap = 1`, `MinimumSegmentWidth = 56`, `SegmentHorizontalMargin = 14`, `MaxGap = 4096`. The style gives the shell `Padding = 3`, `MinHeight = 36`, `Gap = 1`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectedIndexChanged | EventHandler | Raised after `SelectedIndex` changes |
| ItemClicked | EventHandler&lt;FluentButtonGroupItemEventArgs&gt; (routed event, bubbling) | Bubbles after a segment is clicked or triggered by keyboard Enter / Space; arguments carry `Index` (int) and `Item` (object) |

### Methods

| Method | Description |
| --- | --- |
| bool GetItemActive(int index) | Whether that segment is selected; returns false for out-of-range indexes |
| void SetItemActive(int index, bool value) | Sets a segment's selected state from code; throws `ArgumentOutOfRangeException` when `index` is out of range |
| void ClearActive() | Clears all selected segments (equivalent to `SelectedIndex = -1`) |

### Examples

```xml
<ui:FluentButtonGroup SelectedIndex="0" SelectedIndexChanged="OnAlignChanged">
    <ui:FluentButtonGroupItem Content="Align left" />
    <ui:FluentButtonGroupItem Content="Center" />
    <ui:FluentButtonGroupItem Content="Align right" />
</ui:FluentButtonGroup>

<ui:FluentButtonGroup x:Name="ViewGroup"
                      SelectionMode="Multiple"
                      Appearance="Primary"
                      ItemsSource="{Binding ViewModes}"
                      DisplayMemberPath="Name"
                      ValueMemberPath="Id"
                      SelectedValue="{Binding CurrentView}" />
```

```csharp
FluentButtonGroup group = new FluentButtonGroup();
group.SelectionMode = FluentButtonGroupSelectionMode.Single;
group.Appearance = ControlAppearance.Primary;
group.TextSelector = delegate(object item) { return item.ToString(); };
group.Items.Add("Day");
group.Items.Add("Week");
group.SelectedIndex = 0;
```

### Notes

- Unselected segments always resolve colors as `Transparent` (transparent normal state, hover `SubtleFillSecondaryBrush`, pressed `SubtleFillTertiaryBrush`); selected segments inherit `Appearance`. The only difference from the blueprint is that a selected segment with `Appearance = Secondary` is treated as the accent color by the library's own rule.
- The segment container is `FluentButtonGroupItem` (a `FluentToggleButton`) and can be used on its own, exposing `Select()` / `Deselect()` and read-only `OwnerGroup`.
- Keyboard: Left / Right move the focused segment, Enter / Space toggle the currently focused segment.
- The layout panel `FluentButtonGroupPanel` lays segments out by content width, distributes spare space proportionally, and compresses equally when there is not enough room.

## FluentProgressButton

Both a button and a progress bar, derived from `FluentButton`: in the progressing state a progress band is drawn along the bottom of the rounded shell and clicks are blocked. Corresponds to the blueprint `FluentProgressButton`; the shell reuses the same template and the progress band lands on the reserved `PART_Progress`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsProgressing | bool | false | Whether the control is in the progressing state; when true, `Click` and `Command` do not run |
| ProgressStyle | FluentProgressStyle | FluentProgressStyle.Continuous | Continuous fills proportionally, Cyclic slides across in a loop |
| ProgressValue | double | 0.0 | Current progress value, automatically clamped to `0..ProgressMaximum`; NaN and infinity revert to the previous value (rollback uses `SetCurrentValue`, so a two-way binding survives) |
| ProgressMaximum | double | 100.0 | Total progress; non-positive and non-finite values are written back as 1 (matching the blueprint: the total bottoms out at 1, so any positive value fills the bar) |
| ProgressThickness | double | 3 (FluentProgressButton.DefaultProgressThickness) | Progress band thickness, lower bound 1 |
| Fraction | double | — | Read-only; current ratio 0~1, treated as 0 when the total is invalid |

Inherits `Appearance`, `Icon` and `CornerRadius` from `FluentButton`. Public constants: `CyclicFraction = 0.34`, `CyclicSeconds = 2.68`, `DefaultProgressThickness = 3`.

### Events

No new events; the inherited `Click` is blocked in the progressing state.

### Methods

| Method | Description |
| --- | --- |
| void StartProgress() | Enters the progressing state and resets `ProgressValue` to 0 |
| void StopProgress() | Leaves the progressing state and resets `ProgressValue` to 0 |
| void Increment(double value) | Adds to the current progress, truncated at the total when exceeded |

### Examples

```xml
<ui:FluentProgressButton x:Name="UploadButton"
                         Content="Upload"
                         Appearance="Primary"
                         Icon="CloudArrowUp24"
                         ProgressStyle="Continuous"
                         ProgressMaximum="100"
                         Click="OnUploadClick" />
```

```csharp
private void OnUploadClick(object sender, RoutedEventArgs e)
{
    UploadButton.StartProgress();
    UploadButton.Increment(25);
    UploadButton.StopProgress();
}
```

### Notes

- In the `Continuous` state the progress band is drawn as soon as `ProgressValue > 0`; the progressing state is not required first (same semantics as the blueprint).
- Progress band colors follow the appearance: Primary uses `TextOnAccentPrimaryBrush`, the rest use `SystemAccentColorPrimaryBrush`.
- `Cyclic` has no value to rely on; the animation stops completely when the control is not in the progressing state.

## FluentLabel

A text label derived from `TextBlock` to keep the `Text` property name. Corresponds to the blueprint `FluentLabel`: uses the secondary text color by default and turns gray automatically when disabled.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| UseSecondaryColor | bool | true | true uses the secondary text color, false the primary one; always the disabled text color when disabled |

Inherits `Text`, `TextWrapping`, `FontSize` and more from `TextBlock`. The constructor registers the `FontFamily` / `FontSize` references as `UiTextFontFamily` / `BodyFontSize`.

### Events

No new events.

### Examples

```xml
<ui:FluentLabel Text="Inbox" UseSecondaryColor="False" FontSize="16" />
<ui:FluentLabel Text="Secondary description text; turns gray automatically when disabled." TextWrapping="Wrap" />
```

### Notes

- The foreground switches between the three tokens `TextFillPrimaryBrush` / `TextFillSecondaryBrush` / `TextFillDisabledBrush`; assigning `Foreground` manually hands control back, consistent with the buttons' "explicit assignment wins" rule.

## FluentSeparator

A separator line derived from the native WPF `Separator`, providing a usable standalone horizontal and vertical line (the native `Separator` only has an appearance inside menus / toolbars). Corresponds to the blueprint `FluentSeparator`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Orientation | Orientation | Orientation.Horizontal | Line direction; when vertical the control is 1 wide with `MinHeight` 20 |
| Background | Brush | Style provides `DividerStrokeDefaultBrush` | Line color |

The static constructor changes the `Focusable` metadata to false, so separators do not enter the Tab order.

### Events

No events.

### Examples

```xml
<ui:FluentSeparator Margin="0,12" />

<ui:FluentToolBar>
    <ui:FluentButton Content="Copy" Icon="Copy24" />
    <ui:FluentSeparator Orientation="Vertical" Margin="6,4" />
    <ui:FluentButton Content="Delete" Icon="Delete24" />
</ui:FluentToolBar>
```

### Notes

- The line is drawn in the center of the template, so the control itself can leave layout space; height 1 when horizontal and width 1 when vertical, both driven by style triggers.

## FluentShield

A shield badge: a two-segment status banner where the left `Subject` says what is being reported and the right `Status` gives the verdict, with the right segment's colors determined by `Appearance`. Derived from `ButtonBase`, so it is clickable (the blueprint is a non-interactive custom-drawn label).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Subject | string | "build" | Left segment text: the object being reported |
| Status | string | "passing" | Right segment text: the verdict, also the `DefaultProperty` |
| Text | string | same as `Status` | Blueprint compatibility alias: the blueprint itself documents it as an alias of `Status` (inherited `Text` from the control base class), so reads and writes forward to `Status`, i.e. the right-segment verdict text. Marked `[Browsable(false)]` plus `DesignerSerializationVisibility.Hidden`, so it stays out of the property grid; `Status` remains the primary usage |
| Icon | IconElement (dependency property registered as object) | null | Icon drawn at the far left; the blueprint ships a shield glyph by default, here the default is empty |
| Appearance | ControlAppearance | Success | Right segment colors: Danger severe, Caution warning, Success good, Primary / Secondary accent, Info informational, the rest neutral fill |
| CornerRadius | double | 4 (FluentMetrics.ControlCornerRadius) | Corner radius of the whole pill; the template rounds each side by half |

Inherits `Command`, `CommandParameter`, `Background` (style provides `SubtleFillSecondaryBrush`) and `Padding` (style provides `8,0`) from `ButtonBase`.

### Events

No new events. Use the inherited `ButtonBase.Click`.

### Examples

```xml
<ui:FluentShield Subject="build" Status="passing" Appearance="Success" />
<ui:FluentShield Subject="coverage" Status="86%" Appearance="Info" Icon="Shield24" />
```

```csharp
FluentShield shield = new FluentShield();
shield.Subject = "build";
shield.Status = "failing";
shield.Appearance = ControlAppearance.Danger;
shield.Click += OnShieldClick;
```

### Notes

- `ButtonBase.Content` is not rendered by this control's template; always write the verdict text in `Status`.
- Hover / press use a translucent overlay covering the whole pill, visible in both light and dark themes.
- `FluentShieldSegmentCornerRadiusConverter` turns `CornerRadius` into segmented radii (parameter `Left` rounds only the two left corners, `Right` only the two right ones, and with no parameter all four are rounded). It is public only because the XAML template instantiates it; the type carries `[Browsable(false)]` plus `[EditorBrowsable(Never)]`, so treat it as framework-internal plumbing rather than something to call from application code.

## FluentGotoTop

A scroll-jump button derived from `FluentButton`: each click smoothly moves the target `ScrollViewer` by `Step`. Corresponds to the blueprint `FluentGotoTop` (which drives `AutoScrollPosition` / wheel messages with a WinForms `Timer`).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Target | ScrollViewer | null | The scroll target; when empty, resolution falls back from "marked container → ancestor container" |
| Step | double | 96 (FluentGotoTop.DefaultStep) | Single scroll distance (DIP); values below 1 are treated as 1 |
| Duration | int | 220 (FluentGotoTop.DefaultDuration) | Glide duration in milliseconds; 0 jumps in one step, negative values are treated as 0 |
| Direction | FluentGotoTopDirection | FluentGotoTopDirection.Up | Scroll direction; the built-in arrow glyph changes with the direction |
| IsScrolling | bool | false | Read-only; whether a glide is currently running |
| Appearance | ControlAppearance | Secondary | Inherited from `FluentButton`; this class does not override `DefaultStyleKey` and reuses the button style directly |
| Icon | IconElement | SymbolRegular.ArrowUp24 | Inherited from `FluentButton`; the constructor uses `SetCurrentValue` to set a default up arrow |
| CornerRadius | CornerRadius | new CornerRadius(4) | Inherited from `FluentButton` |

Attached property: `FluentGotoTop.IsGotoTopTarget` (bool, default false), set on a `ScrollViewer` to designate it as the default scroll target; read and write through the static methods `GetIsGotoTopTarget` / `SetIsGotoTopTarget`. Public constants: `DefaultStep = 96`, `DefaultDuration = 220`, `TickInterval = 15`.

### Events

No new events. Use the inherited `Click` (a click performs one scroll).

### Methods

| Method | Description |
| --- | --- |
| void PerformGoto() | Scrolls once according to `Step` and `Direction`; does nothing when no target container is found |
| static bool GetIsGotoTopTarget(DependencyObject) | Reads the target mark on an element |
| static void SetIsGotoTopTarget(DependencyObject, bool) | Writes the target mark on an element |

### Examples

```xml
<Grid>
    <ScrollViewer x:Name="ContentScroller"
                  ui:FluentGotoTop.IsGotoTopTarget="True"
                  VerticalScrollBarVisibility="Auto" />
    <ui:FluentGotoTop Direction="Up"
                      Step="96"
                      Duration="220"
                      HorizontalAlignment="Right"
                      VerticalAlignment="Bottom"
                      Margin="16" />
</Grid>
```

```csharp
FluentGotoTop gotoTop = new FluentGotoTop();
gotoTop.Target = ContentScroller;
gotoTop.Direction = FluentGotoTopDirection.Down;
gotoTop.PerformGoto();
```

### Notes

- Target resolution order: explicit `Target` → the nearest marked `ScrollViewer` walking upward → the first marked `ScrollViewer` in the whole tree (traversal capped at 512 nodes) → the nearest ancestor `ScrollViewer`.
- The glide advances on a 15 ms tick with a cubic ease-out curve and writes `ScrollViewer.ScrollToVerticalOffset`; the animation stops automatically when the control is `Unloaded`.

## FluentAnchor

An anchored container derived from `Decorator`: positions its single child by "relative coordinates of the available area", with (0,0) at the top-left and (1,1) at the bottom-right. Corresponds to the blueprint `FluentAnchor` (which is a `Panel` that only honors the first child control).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| RelativePosition | Point | new Point(0.5, 0.5) | Relative coordinates of the child; both components take 0~1 and out-of-range values are clamped |
| Child | UIElement | null | The single child element inherited from `Decorator` |

### Events

No events and no public methods (layout is done by `MeasureOverride` / `ArrangeOverride`).

### Examples

```xml
<ui:FluentAnchor RelativePosition="1, 1" Margin="16">
    <ui:FluentGotoTop Direction="Up" />
</ui:FluentAnchor>
```

### Notes

- The child is measured with unconstrained size; this control fills the finite area it is given and degrades to the child's natural size when unconstrained; anything overflowing the top-left corner is clamped back to 0.

## FluentTag

A tag chip derived from `ContentControl`: a small rounded pill whose `Content` is the text, optionally with a leading icon and a trailing "×" remove button. Corresponds to the blueprint `FluentTag` (which is owner-draw and computes width manually through `SizeToContent`).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | object | null | Chip text or arbitrary content |
| Text | string | "" (a non-string content is read through its `ToString()`) | Blueprint compatibility alias: reads and writes `Content` as a string. Returns the empty string when `Content` is null and falls back to `ToString()` for non-string content; assignment writes straight back to `Content` (through `SetCurrentValue`, so external bindings survive). Rich content such as an image source still goes through the native `Content`, which remains the primary usage |
| Icon | IconElement | null | Leading icon; accepts a symbol name string |
| Appearance | ControlAppearance | Secondary | Color appearance, going through the library's shared appearance token matrix |
| CanRemove | bool | true | Whether to show "×" and allow removal by button / Delete key |
| CornerRadius | double | 4 (FluentMetrics.ControlCornerRadius) | Corner radius; negative values are treated as 0 |
| SurfaceCornerRadius | CornerRadius | new CornerRadius(4) | Read-only, `[Browsable(false)]`; the corner-radius structure for template bindings |
| IsPressed | bool | false | Read-only, `[Browsable(false)]`; whether the body is being held down |

Public constants: `PartRemoveButton = "PART_RemoveButton"`, `TagHeight = 26`, `RemoveButtonWidth = 18`, `IconSpacing = 4`. The style sets `MinHeight` 26, `Padding = 8,0,2,0` and a hand cursor.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| TagClicked | EventHandler | Raised after the chip body (outside "×") is clicked; `DefaultEvent` |
| Removing | EventHandler&lt;FluentTagCancelEventArgs&gt; | Raised before removal; arguments carry `Tag`, and setting `Cancel` aborts the removal |
| Removed | EventHandler | Raised after the chip has been detached from its host |

### Methods

| Method | Description |
| --- | --- |
| void RequestRemove() | Raises `Removing`; if not cancelled it detaches itself from the host and raises `Removed` |

### Examples

```xml
<ui:FluentTag Content="Archived" Icon="Tag24" Appearance="Info" TagClicked="OnTagClicked" />
<ui:FluentTag Content="Read-only tag" CanRemove="False" />
```

```csharp
FluentTag tag = new FluentTag();
tag.Content = "Urgent";
tag.Appearance = ControlAppearance.Caution;
tag.Icon = SymbolRegular.Warning24;
tag.Removing += OnTagRemoving;

private void OnTagRemoving(object sender, FluentTagCancelEventArgs e)
{
    e.Cancel = e.Tag == LockedTag;
}
```

### Notes

- Detachment order: nearest `FluentTagContainer` → the hosting `ItemsControl` → the direct visual parent panel → a `ContentControl` whose content is the chip itself.
- The pressed state layers a `ControlAltFillQuarternaryBrush` mask over the surface; the Delete / Backspace keys detach the current chip directly when `CanRemove` is true.
- Container-level policy only overrides chips that have not set `CanRemove` themselves.

## FluentTagContainer

A tag container derived from `Control`: hosts several `FluentTag` chips and wraps them by available width, with an optional row limit; the overflow collapses into a trailing "+N" overflow chip. Corresponds to the blueprint `FluentTagContainer` (which inherits `Panel` and lays out manually in `OnLayout`).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | ObservableCollection&lt;FluentTag&gt; | empty collection | Read-only dependency property that is also the `ContentProperty`; write child elements directly in XAML |
| Tags | ReadOnlyCollection&lt;FluentTag&gt; | — | Blueprint compatibility alias: a read-only view over `Items` (the blueprint exposes a `ReadOnlyCollection` too). A fresh wrapper is produced on each access and its contents always track `Items`; adding and removing still go through `AddTag` / `RemoveTag` / `ClearTags` or by editing `Items` directly, which is what lets the container re-wrap and raise `TagAdded` / `TagRemoved`. `Items` stays the primary usage |
| ItemsSource | IEnumerable | null | Chips from a data source; assigning overwrites `Items` |
| Gap | double | 6 (FluentTagContainer.DefaultGap) | Horizontal / vertical spacing between chips; non-finite and negative values are treated as 0, capped at `MaxGap` = 4096 (coercion callback; `FluentTagPanel.Gap` follows the same rule) |
| MaxRows | int | 0 | Row limit; 0 shows everything, negative values are treated as 0 |
| CanRemoveTags | bool | true | Container-level removal policy, pushed only to chips that have not set `CanRemove` themselves |
| IsOverflowExpanded | bool | false | Whether the overflow chip is expanded; when expanded all chips are visible and "+N" becomes "-N" |
| LayoutItems | ObservableCollection&lt;FluentTag&gt; | — | Read-only, `[Browsable(false)]`; the collection actually participating in wrapping |
| OverflowTag | FluentTag | chip with content "+1" | Read-only, `[Browsable(false)]`; the overflow chip used internally by the container |
| HiddenCount | int | 0 | Read-only, `[Browsable(false)]`; how many chips are currently collapsed |

Public constants: `PartHost = "PART_Host"`, `DefaultGap = 6`, `MaxGap = 4096`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| TagAdded | EventHandler&lt;FluentTagEventArgs&gt; | Raised after a chip joins the container; arguments carry `Tag` |
| TagRemoved | EventHandler&lt;FluentTagEventArgs&gt; | Raised after a chip leaves the container; `DefaultEvent` |
| OverflowClicked | EventHandler | Raised when the "+N" overflow chip is clicked; the container then toggles expand / collapse on its own |

### Methods

| Method | Description |
| --- | --- |
| FluentTag AddTag(FluentTag tag) | Adds a chip and returns it; throws `ArgumentNullException` when `tag` is null |
| FluentTag AddTag(string text) | Creates a chip from a text string, adds it and returns the new chip |
| void RemoveTag(FluentTag tag) | Detaches a chip: raises the container's `TagRemoved` first, then the chip's `Removed` |
| void ClearTags() | Clears all chips (the overflow chip is unaffected) |

### Examples

```xml
<ui:FluentTagContainer MaxRows="2" Gap="6" TagRemoved="OnTagRemoved">
    <ui:FluentTag Content="WPF" />
    <ui:FluentTag Content="Fluent" Appearance="Primary" />
    <ui:FluentTag Content="Read-only" CanRemove="False" />
</ui:FluentTagContainer>
```

```csharp
FluentTagContainer container = new FluentTagContainer();
container.MaxRows = 1;
container.CanRemoveTags = false;
container.AddTag("Tag one");
container.AddTag("Tag two");
```

### Notes

- Wrapping is handled by `FluentTagPanel`, whose `Gap` / `MaxRows` / `IsExpanded` / `OverflowElement` properties are pushed down through the container template bindings; application code normally does not instantiate it directly.
- The overflow chip is itself a `FluentTag` (`CanRemove = false`) and is not part of the public collections.
- The blueprint's `DataMember` / `GetPreferredSize` were not ported: the data source is resolved by the WPF binding layer and sizing is left to the template's natural measurement.
