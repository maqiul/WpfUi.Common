# Controls · Dialogs and Popups

> Language: English | [简体中文](../controls-dialogs.md) <!--lang-->

This document covers the dialog and popup controls of WpfUi.Common (namespace `WpfUi.Common.Controls`): `FluentMessageBox` (Fluent-style message box), `FluentContentDialog` (in-window modal content dialog), `FluentFlyout` (anchored flyout), `FluentPopup` (borderless popup host), `FluentDropDownList` (drop-down candidate list), `FluentToast` / `FluentToastHost` (in-app notifications), and `FluentDrawer` (slide-in side panel). Every API matches the source line by line; each section notes the correspondence with the identically named control in the WinformUi blueprint. XAML examples use one namespace:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

## Shared popup conventions

- **Surface colors**: overlay surfaces in this library always sit on **opaque** tokens, never the translucent `CardBackgroundFill*` (a translucent background would show through to the desktop/window content beneath the popup — a defect already fixed within the library; see the comments on `FluentPopup` and `FluentPickerBase`). Verified against `Theming\FluentPalette.ResourceProjection.cs`, the projected key is `SolidBackgroundFillQuarternaryBrush` (light `#FFFFFF`, dark `#2C2C2C`, both opaque), and the popup shell `FluentPopup`, the drawer panel `FluentDrawer`, and the notification card `FluentToastHost` all take it as their style background; the message box `FluentMessageBoxWindow` and the content dialog `FluentContentDialog` use `SolidBackgroundFillBaseBrush`, also an opaque token (light `#F3F3F3`, dark `#202020`), for their cards; the `FluentFlyout` style names `AcrylicBackgroundFillDefaultBrush`, which in this library's palette is likewise a solid value (light `#F9F9F9`, dark `#2C2C2C`), not real acrylic transparency. Translucent tokens are only allowed on the **scrim**: `SmokeFillDefaultBrush` (`#4D000000`) is used for the content-dialog smoke cover and the drawer scrim.
- **Light-dismiss (click outside closes)**: overlays carried by a WPF `Popup` (`FluentFlyout`, `FluentPopup`) set `StaysOpen = false`, so a click outside the overlay or the host window losing focus closes them automatically; those carried by an in-window scrim (`FluentContentDialog`, `FluentDrawer`) close when the scrim is clicked. A dismissed overlay also rewinds its own open state, so an external `IsOpen` binding never reads a stale true after the layer has vanished. On a control that can be opened repeatedly, the late `Popup.Closed` of an already-discarded layer must not tear down a newly built one, and `Closed` is broadcast exactly once per dismissal — the active-close path unhooks the old callback first, and a light-dismiss followed by an extra `Close()` must not fire a second time.
- **Esc semantics**: in `FluentMessageBoxWindow` the button carrying `DialogResult.Cancel` is set `IsCancel`, Enter triggers the primary button (`IsDefault`) and Esc triggers cancel; while its scrim is up, `FluentContentDialog` hooks the host window's `PreviewKeyDown`, so Esc takes the close-button path (`Result = Close`, then `CloseButtonClick` and `Closed`) even when keyboard focus never entered the dialog; `FluentPopup` intercepts Esc in `OnKeyDown` (focus must be inside the overlay, i.e. `NoActivate = false`; with `NoActivate = true` the keystroke stays with the host, which forwards it); `FluentDrawer` hooks the host window's `PreviewKeyDown` while open, gated by `CloseOnEscape`; `FluentToastHost` is a non-focusable attention window with no Esc semantics.

## FluentMessageBox

Fluent message box: a static class that pops up a **modal** window with no border, rounded corners, and theme skinning — a header with the severity glyph plus title, and a right-aligned button row under a divider line — returning `FluentMessageBoxResult` synchronously. Maps parameter-for-parameter to the blueprint WinformUi `FluentMessageBox.Show(IWin32Window, text, title, MessageBoxButtons, MessageBoxIcon)`; only the enums become this library's `FluentMessageBoxButtons` / `FluentMessageBoxIcon`, and the return value becomes this library's `FluentMessageBoxResult` (WPF's built-in `MessageBoxResult` has no Abort / Retry / Ignore).

### Static methods

| Signature | Description |
| --- | --- |
| `static FluentMessageBoxResult Show(string text)` | Body text only, no title and no icon, a single OK button. |
| `static FluentMessageBoxResult Show(string text, string title)` | With a title, a single OK button. |
| `static FluentMessageBoxResult Show(string text, string title, FluentMessageBoxButtons buttons, FluentMessageBoxIcon icon)` | The full version without an owner. |
| `static FluentMessageBoxResult Show(Window owner, string text, string title, FluentMessageBoxButtons buttons, FluentMessageBoxIcon icon)` | The complete overload. When `owner` is non-null and loaded, the box centers on it (`CenterOwner`); a null `owner` centers on screen (`CenterScreen`). |

### Constants

| Constant | Value | Description |
| --- | --- | --- |
| `DialogWidth` | 440 | Card width (DIP), matching the blueprint's 440. |
| `ButtonWidth` | 110 | Button width. |
| `ButtonHeight` | 32 | Button height. |
| `ShadowPadding` | 12 | Card drop-shadow padding, keeping the transparent window edge from clipping it. |
| `FooterHeight` | 64 | Height of the bottom button area, same as the blueprint. |
| `ShadowThickness` | `Thickness(12)` | The same padding as a `Thickness`, for direct reference from templates. |

### Enums

`FluentMessageBoxButtons` (button sets, left→right):

| Member | Buttons | Primary button (Appearance=Primary, IsDefault) | Cancel button (IsCancel, Esc) |
| --- | --- | --- | --- |
| OK | OK | OK | — |
| OKCancel | OK, Cancel | OK | Cancel |
| YesNo | Yes, No | Yes | — |
| YesNoCancel | Yes, No, Cancel | Yes | Cancel |
| RetryCancel | Retry, Cancel | Retry | Cancel |
| AbortRetryIgnore | Abort, Retry, Ignore | Retry | — |

`FluentMessageBoxIcon` (severity icons, mapping to the symbol glyphs and colors in the style triggers):

| Member | Glyph (Symbol) | Foreground token |
| --- | --- | --- |
| None | Hidden (the entire header row collapses when the title is also empty) | — |
| Information | `Info24` | `SystemFillAttentionBrush` |
| Warning | `Warning24` | `SystemFillCautionBrush` |
| Error | `ErrorCircle24` | `SystemFillCriticalBrush` |
| Question | `QuestionCircle24` | `SystemFillAttentionBrush` |

`FluentMessageBoxResult` (return value): `None`, `OK`, `Cancel`, `Yes`, `No`, `Retry`, `Abort`, `Ignore`.

### FluentMessageBoxWindow (the window itself)

The `Window` subclass hosted inside `FluentMessageBox` (`WindowStyle.None` + `AllowsTransparency`, `ShowInTaskbar = false`, `SizeToContent.WidthAndHeight`); when button captions need localization, instantiate it directly for reuse.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | `""` | Body text (dependency property). |
| Heading | string | `""` | Title (dependency property); when empty and Severity is None, the whole header row collapses. |
| Buttons | FluentMessageBoxButtons | OK (dependency property metadata) | Button set; changes immediately rebuild the footer buttons. |
| Severity | FluentMessageBoxIcon | None (dependency property metadata) | Severity icon; `Window.Icon` is already taken, so the info bar's naming is kept. |
| Result | FluentMessageBoxResult | None | Read-only; the result of the user's click. |
| ButtonContent | `FluentMessageBoxWindow.ButtonContentProvider` delegate | null | Button-caption provider, signature `string ButtonContentProvider(string defaultText, FluentMessageBoxResult result)`; leaving it null resolves the captions through the host UI culture (literal Chinese `"确定 / 取消 / 是 / 否 / 重试 / 中止 / 忽略"` under a zh culture). The `defaultText` handed to the delegate is **always the English literal**, whatever the culture. |

| Method | Signature | Description |
| --- | --- | --- |
| ShowDialog | `FluentMessageBoxResult ShowDialog(Window owner)` | Shows modally centered on the given window; centers on screen when owner is null. |
| Close | Inherited from `Window` | Dismisses the window. |

### Examples

```csharp
FluentMessageBoxResult result = FluentMessageBox.Show(this,
    "Your changes have not been saved. Discard them?", "Delete Records",
    FluentMessageBoxButtons.YesNoCancel, FluentMessageBoxIcon.Warning);

if (result == FluentMessageBoxResult.Yes)
{
    DeleteSelected();
}

// Localized button captions: use the window directly + the ButtonContent delegate (same approach as the gallery)
FluentMessageBoxWindow dialog = new FluentMessageBoxWindow
{
    Text = "The 12 selected files will be permanently deleted and cannot be recovered.",
    Heading = "Confirm deletion",
    Buttons = FluentMessageBoxButtons.OKCancel,
    Severity = FluentMessageBoxIcon.Warning,
    ButtonContent = delegate(string text, FluentMessageBoxResult boxResult)
    {
        if (boxResult == FluentMessageBoxResult.OK)
        {
            return "Delete";
        }

        return boxResult == FluentMessageBoxResult.Cancel ? "Not now" : text;
    }
};

FluentMessageBoxResult custom = dialog.ShowDialog(this);
```

### Notes

- `Show` is a blocking modal call; the return value is the button the user clicked, and the internal window is already closed before it returns.
- Button captions default to the host UI culture (the blueprint literals OK/Cancel/Yes/No/Retry/Abort/Ignore are the `UiText` key names; see [Theming](theming.md)). Captions are resolved on every rebuild, so switching culture and changing `Buttons` or showing the box again yields the new wording. To take over the wording completely use `FluentMessageBoxWindow.ButtonContent`, whose argument is always the English literal.
- On modal close, `Window.DialogResult` is written back per `FluentMessageBoxResult` (true for OK/Yes/Retry/Ignore, false for Cancel/No/Abort, null for None), but only when shown via `ShowDialog`, to avoid the exception WPF throws when assigning it non-modally.

## FluentContentDialog

Fluent content dialog: a `ContentControl` that presses a translucent smoke cover (`SmokeFillDefaultBrush`) over the host window's client area, floats a rounded dialog panel in the center, and offers up to three footer buttons. Corresponds to the identically named blueprint class in WinformUi: still a plain control, `Show` does not block and returns no `DialogResult`, and the outcome comes through `Result` / events; the difference is that the blueprint's "click the scrim only fires `Closed`", whereas here clicking the scrim records `Result = Close` and fires both `CloseButtonClick` and `Closed`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | `""` (dependency property metadata) | Dialog title, Semibold at the secondary font size. |
| Content | object | null | Content slot inherited from `ContentControl`, placed below the title; the content area has `MinHeight = 60` in the style. |
| PrimaryButtonText | string | `""` (dependency property metadata) | Caption of the primary (accent) button; the button collapses entirely when empty. |
| SecondaryButtonText | string | `""` (dependency property metadata) | Secondary button caption; collapses when empty. |
| CloseButtonText | string | `UiText.Get("Close")`: literal Chinese `"关闭"`, `"Close"` otherwise (dependency property metadata) | Close button caption; set to an empty string to hide it. The default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md). |
| Result | FluentContentDialogResult | None | Read-only; the user's choice in the current display. |
| IsOpen | bool | — | Read-only; whether it is currently showing (determined internally by whether the scrim host exists). |

`FluentContentDialogResult` enum: `None`, `Primary`, `Secondary`, `Close` (the close button / clicking the scrim / Esc all record Close).

Constants: `MaxDialogWidth = 520` (maximum panel width), `FooterHeight = 64`, `DialogButtonWidth = 130`, `DialogButtonHeight = 32`.

### Events / Methods

| Member | Signature | Description |
| --- | --- | --- |
| PrimaryButtonClick | `event EventHandler` | Fires when the primary button is clicked, then `Close` runs automatically. |
| SecondaryButtonClick | `event EventHandler` | Fires when the secondary button is clicked, then `Close` runs automatically. |
| CloseButtonClick | `event EventHandler` | Fires when the close button is clicked, the scrim is clicked, or Esc is pressed, then `Close` runs automatically. |
| Closed | `event EventHandler` | Fires after the dialog collapses. |
| Show | `void Show(Window owner)` | Floats inside the given window; returns immediately without blocking. Ignored when already showing or when owner is null. Panel width is `min(520, max(240, owner.ActualWidth - 48))`. |
| Close | `void Close()` | Collapses and restores the window's original content, firing `Closed`; calling it while not shown has no side effects. |

### Examples

```xml
<ui:FluentButton Content="Submit" Click="OnShowContentDialog" />
```

```csharp
private void OnShowContentDialog(object sender, RoutedEventArgs e)
{
    StackPanel body = new StackPanel();
    body.Children.Add(new FluentLabel { Text = "Content to be submitted", UseSecondaryColor = false, FontSize = 14 });

    FluentContentDialog dialog = new FluentContentDialog
    {
        Title = "Confirm submission",
        Content = body,
        PrimaryButtonText = "Submit",
        SecondaryButtonText = "Save draft",
        CloseButtonText = "Cancel"
    };

    dialog.PrimaryButtonClick += delegate { SubmitDraft(); };
    dialog.Closed += delegate { Hint.Text = "Content dialog result: " + dialog.Result; };
    dialog.Show(this);   // Non-blocking; execution continues
}
```

### Notes

- Not a window-level modal block: the scrim sits over the host window's content (`WindowOverlayHost` re-lays the original content, the scrim, and the dialog together), while the host window itself can still be operated at the system level; use `FluentMessageBox` for true modality.
- After `Show`, keyboard focus goes to the **first visible button** (primary → secondary → close; a button left empty is `Collapsed`, and a collapsed button cannot take focus, which previously left focus in the host so the dialog never saw a keystroke). Only when no button is visible does the dialog itself take focus. The element that held focus in the host before `Show` is remembered and given focus back on `Close`.
- The Esc fallback hangs on the host window's `PreviewKeyDown`: even when focus never made it into the dialog (an inactive host window, or a click on the body), pressing Esc behaves exactly like the close button. When the host window itself closes, the dialog `Close`s along with it instead of leaving an orphaned overlay host.
- All three footer buttons close the dialog automatically; no need to call `Close` from the handlers. For "validation failed, keep it open", draw your own window.
- The card surface uses opaque `SolidBackgroundFillBaseBrush` plus a `SurfaceStrokeFlyoutBrush` stroke; the scrim is the exception where the popup conventions allow show-through (it is a smoke cover by nature).

## FluentFlyout

Fluent flyout: a `ContentControl` that attaches arbitrary content as a rounded popup next to an anchor control, carried by a WPF `Popup`. Corresponds to the blueprint WinformUi `FluentFlyout` (borderless popup Form + self-managed focus loss); the WPF version gets click-outside dismissal naturally from `StaysOpen = false`, so no focus-loss logic needs porting.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | object | null | Content slot inherited from `ContentControl`. |
| Placement | PlacementMode | Bottom (declared via `[DefaultValue]`; a plain CLR property — when unset, `ShowAt` falls back from the enum's zero value to Bottom) | Popup direction relative to the anchor. |
| HorizontalOffset | double | 0 (`[DefaultValue(0d)]`) | Horizontal offset (DIP). |
| VerticalOffset | double | 4 (`[DefaultValue(4d)]`, plain CLR property; the declared value is for reference) | Vertical offset (DIP), the same gap as the blueprint. |
| IsOpen | bool | — | Read-only; whether it is currently showing. |

Constants: `ContentPadding = 8` (inner padding of the overlay; the style's `Padding` is 8 as well).

### Events / Methods

| Member | Signature | Description |
| --- | --- | --- |
| Closed | `event EventHandler` | Fires after the flyout collapses (including light-dismiss clicks outside). |
| ShowAt | `void ShowAt(FrameworkElement anchor)` | Floats next to the anchor; ignored when already open or when anchor is null. |
| Close | `void Close()` | Dismisses the flyout explicitly. |

### Examples

```csharp
private FluentFlyout _flyout;

private void OnShowFlyout(object sender, RoutedEventArgs e)
{
    if (_flyout == null)
    {
        StackPanel panel = new StackPanel();
        panel.Children.Add(new FluentLabel { Text = "Any content inside the flyout", UseSecondaryColor = false, FontSize = 14 });
        panel.Children.Add(new FluentLabel { Margin = new Thickness(0, 4, 0, 0), Text = "Clicking outside closes it automatically." });
        _flyout = new FluentFlyout { Content = panel, VerticalOffset = 6 };
    }

    _flyout.ShowAt(FlyoutAnchor);
}
```

### Notes

- The style lives in `Themes\Controls\FluentDialogs.xaml`: corner radius `OverlayCornerRadius`, a `SurfaceStrokeFlyoutBrush` stroke, a `DropShadowEffect`, and a background naming `AcrylicBackgroundFillDefaultBrush` (solid in this library; see "Shared popup conventions").
- Once the flyout collapses, the internal `Popup` is released, and the next `ShowAt` rebuilds it; opening the same instance twice in parallel is ignored (`ShowAt` returns while `IsOpen` is true).
- `Closed` fires once per dismissal: the active `Close()` unhooks the old `Popup`'s callback before closing it, so a light-dismiss followed by an extra `Close()` — or a late callback from an already-discarded layer — never produces a second broadcast or tears down a freshly rebuilt overlay.

## FluentPopup

Fluent borderless popup host: a `ContentControl` that packs its own content into a `Popup` attached below the anchor (flipping above automatically when there is no room) — the WPF counterpart of the blueprint's `FluentPopupForm` (the borderless popup shared by ComboBox / AutoSuggestBox / the pickers). The control itself is moved inside the overlay and rendered there; a `Popup` is inherently borderless, stays off the taskbar, and always floats above the main window, and `CS_DROPSHADOW` is replaced by the `DropShadowEffect` in the style. New in this library (absent from the blueprint): the `IsOpen` dependency property (bindable two-way, replacing imperative Show/Close) and the `Placement` / `HorizontalOffset` / `VerticalOffset` positioning parameters.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | object | null | Overlay content inherited from `ContentControl`. |
| IsOpen | bool | false (dependency property metadata) | Whether it is showing; **two-way binding by default** (`BindsTwoWayByDefault`), written back to false after a light-dismiss close; setting it opens or closes, equivalent to the blueprint's `Show`/`Close`. |
| NoActivate | bool | false (`[DefaultValue]`, plain CLR property) | Focus policy: false (default) pulls keyboard focus into the overlay when opened, so Esc and arrow keys work directly (equivalent to the blueprint activating the popup form); true leaves focus with the host, for "type while picking a suggestion" scenarios (the blueprint's `WM_MOUSEACTIVATE/MA_NOACTIVATE` equivalent). |
| Placement | PlacementMode | Bottom (declared via `[DefaultValue]`) | Popup direction relative to the anchor; below by default, and the `Popup` flips above automatically when there is no room (replacing the blueprint's manual flip). |
| HorizontalOffset | double | 0 (`[DefaultValue(0.0)]`) | Horizontal offset (DIP). |
| VerticalOffset | double | 4 (`[DefaultValue(4.0)]`, declared value) | Vertical offset (DIP), consistent with the overlays across the library. |

Constants: `MinimumPopupWidth = 120` — the overlay's minimum width (DIP) when no width is specified, matching the blueprint's `Math.Max(anchor.Width, 120)`.

### Methods

| Signature | Description |
| --- | --- |
| `void ShowBelow(FrameworkElement anchor)` | Floats below the anchor; width is `max(anchor.ActualWidth, MinimumPopupWidth)`, height adapts to content. |
| `void ShowBelow(FrameworkElement anchor, double popupHeight)` | As above with an explicit height; a `popupHeight` of NaN or ≤0 means adapt to content. |
| `void ShowBelow(FrameworkElement anchor, double popupHeight, double popupWidth)` | The blueprint's same-named three-parameter overload; a NaN or ≤0 `popupWidth` falls back to the anchor-width algorithm. Both dimensions are clamped into the primary screen's working area (`SystemParameters.WorkArea`) — WPF's `Popup` only flips sides, it never shrinks an oversized layer. Ignored when anchor is null. |
| `void Close()` | Collapses the overlay, matching the blueprint `Close()`. |

### Events

| Member | Signature | Description |
| --- | --- | --- |
| Opened | `event EventHandler` | Fires after the overlay shows (corresponding to the blueprint's `Form.Shown` timing). |
| Closed | `event EventHandler` | Fires after the overlay collapses (including light-dismiss and Esc). |

### Examples

```xml
<ui:FluentButton x:Name="AnchorButton" Content="Choose item" Click="OnPickBelow" />

<ui:FluentPopup x:Name="PickPopup" Width="240">
    <ui:FluentDropDownList x:Name="PickList" Height="224"
                          ItemClicked="OnPickListClicked" />
</ui:FluentPopup>
```

```csharp
private void OnPickBelow(object sender, RoutedEventArgs e)
{
    PickPopup.ShowBelow(AnchorButton, 232.0, 260.0);
}

private void OnPickListClicked(object sender, EventArgs e)
{
    PickPopup.Close();
}
```

### Notes

- The style lives in `Themes\Controls\FluentOverlay.xaml`: the shell Border takes opaque `SolidBackgroundFillQuarternaryBrush`, a `CardElevationBorderBrush` stroke + `OverlayCornerRadius`, and a `DropShadowEffect` (BlurRadius 18 / ShadowDepth 4 / Opacity 0.22) — overlays across the library share this elevation stroke, so the look matches the pickers.
- Light-dismiss: `Popup.StaysOpen = false`; clicking outside the overlay or the host losing focus collapses it and writes `IsOpen` back to false. Esc closes it in `OnKeyDown`, but focus must be inside the overlay (`NoActivate = false`) for the key to arrive.
- An inline `FluentPopup` written in XAML already has a logical parent; before opening, the control detaches itself from that parent (Panel / content slot / ItemsControl / visual-tree decorator) and hands itself to the `Popup`, avoiding the "already the logical child of another element" exception.
- On theme changes the shell brushes refresh automatically through DynamicResource; the control only falls back to `InvalidateVisual`.

## FluentDropDownList

Fluent drop-down list: a bindable candidate list derived from `ListBox`, with 32-pixel rows, a subtle hover background, and a 3×16 accent indicator on the left of the selected row; used together with `FluentPopup` (the blueprint embedded it inside `FluentPopupForm`). Everything the blueprint custom-drew — `Items/DataSource/DisplayMember/ValueMember/SelectedValue`, scrolling, ↑/↓/Home/End navigation — is handled by the native `Selector` machinery in WPF; the blueprint names are kept as compatibility aliases, with the native names as the primary usage.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| ItemsSource | `IEnumerable` | null | Native binding entry point (primary usage); the native counterpart of the blueprint's `DataSource`. |
| SelectedItem / SelectedIndex / SelectedValue | object / int / object | — | Native `Selector` capabilities; `SelectedValue` returns the item itself when the value path is empty, and setting it to null clears the selection (blueprint semantics). |
| DisplayMemberPath | string | `""` | Native display-member path (primary usage). |
| SelectedValuePath | string | `""` | Native value-member path (primary usage). |
| ItemHeight | double | 32.0 (dependency property metadata; affects measure) | Row height per item (DIP); the item style reads it via an ancestor binding. The blueprint has a read-only constant; here it is relaxed to adjustable. |
| TextSelector | `Func<object, string>` | null (dependency property metadata) | Code-side text selector; text resolution order is TextSelector > DisplayMember > `ToString()` (as in the blueprint). |
| DataSource | object | null | Blueprint compatibility alias: plain collections are forwarded to ItemsSource; DataTable / DataSet (with DataMember) go through `IListSource` / reflection to get `DefaultView` flattened. |
| DataMember | string | `""` | Blueprint compatibility alias: selects a table when the data source is a DataSet. |
| DisplayMember | string | `""` | Blueprint compatibility alias, backed by `DisplayMemberPath`. |
| ValueMember | string | `""` | Blueprint compatibility alias, backed by `SelectedValuePath`. |

### Events / Methods

| Member | Signature | Description |
| --- | --- | --- |
| ItemClicked | `event EventHandler` | Fires when the left button is released on an item, or Enter is pressed on the focused item (same name as the blueprint). |
| SelectedIndexChanged | `event EventHandler` | Fires after the selected index changes, forwarded from the native `SelectionChanged` (same name as the blueprint). |
| GetItemText | `string GetItemText(object item)` | Resolves the item's display text with the priority TextSelector > DisplayMemberPath > ToString (the blueprint's GetItemText semantics). |
| OnItemClicked / OnSelectedIndexChanged | `protected virtual void(EventArgs e)` | Raising virtual methods, overridable under the blueprint's names. |

The item container is `FluentDropDownListItem` (derived from `ListBoxItem`); use it as-is when writing item XAML by hand.

### Examples

```xml
<ui:FluentPopup x:Name="ListPopup" Width="240">
    <ui:FluentDropDownList x:Name="CityList" Height="224"
                           DisplayMember="Name" ValueMember="Code"
                           ItemClicked="OnCityPicked" />
</ui:FluentPopup>
```

```csharp
private void OnOpenList(object sender, RoutedEventArgs e)
{
    CityList.DataSource = AppSettings.Cities;
    ListPopup.ShowBelow((FrameworkElement)sender);
}

private void OnCityPicked(object sender, EventArgs e)
{
    object code = CityList.SelectedValue;
    ListPopup.Close();
}
```

### Notes

- The style lives in `Themes\Controls\FluentOverlay.xaml`: the list body is transparent and borderless (by design it goes inside a `FluentPopup`, whose surface is already opaque); the item row rectangle uses Margin 4,2 and a corner radius from `ControlCornerRadius`, hover background `SubtleFillSecondaryBrush`, selected background `AccentFillTertiaryBrush` (a subtle tint derived from the accent color, equivalent to the blueprint's GDI+ blend of AccentColor with SubtleFillSecondary), a 3×16 selection indicator with corner radius 1.5 in `SystemAccentColorPrimaryBrush`, text inset 16 from the left edge, and `TextFillDisabledBrush` when disabled.
- Scrolling, keyboard navigation, and virtualization follow the native `ListBox` (internal wheel scrolling goes through `FluentScrollViewer`); no porting of the blueprint's `_scrollOffset` / `EnsureVisible` is needed.

## FluentToast (incl. FluentToastHost)

In-app Fluent notifications: `FluentToast` is a plain data class (title / body / severity / duration); `Show()` pops up a borderless card sliding in at the top-right and returns the `FluentToastHost : Window` that carries it. Multiple toasts stack top-to-bottom with a 12 DIP gap, the oldest card is dismissed when a group no longer fits (the newest always keeps its slot), hovering pauses the timer and leaving resumes with the **remaining** time, and each card fades out when its time is up. Corresponds to the blueprint's identically named `FluentToast` (data class + `Show()`) with its internal `FluentToastHost : Form` and `FluentToastManager`; the static overload signatures match. There are two layout origins (see `ToastAnchor`): pinned to the top-right of the **primary screen work area** by default, or anchored to the top-right of an **application window**, following it as it moves / resizes / maximizes / crosses screens — anchored toasts group per window, each window keeping its own stack. The blueprint later moved the unanchored stack to "newest pinned to the bottom-right corner, growing upward"; this library deliberately keeps the top-right so both origins share one corner.

### ToastAnchor

| Member | Description |
| --- | --- |
| `WorkArea` | Lays out against the top-right of `SystemParameters.WorkArea` (primary screen work area). This was the only behavior up to 1.0.5, and it is the default when no `owner` is passed; the blueprint has since switched to growing upward from the bottom-right, while this library keeps the top-right. |
| `OwnerWindow` | Lays out against the top-right of `Window.Owner`, re-laying out live as it moves / resizes / maximizes / crosses screens. In this mode the host window is no longer globally topmost (`Topmost = false`): the ownership relation already keeps it above its owner, and topmost would instead cover unrelated apps. With no anchor window supplied it falls back to `WorkArea` layout and keeps `Topmost`. |

### FluentToast Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | null | Title (bold line); when given together with the body, each takes one line. |
| Message | string | null | Body text. |
| Severity | InfoBarSeverity | Informational | Severity, deciding the icon, its round background, and the card's tinted background; enum members `Informational` / `Success` / `Warning` / `Error` (defined with FluentInfoBar). |
| Duration | TimeSpan | 4 seconds | Time on screen before auto-dismiss; 500ms lower bound, paused while hovered. |
| Owner | Window | null | Anchor host: when set, the notification sits above that window and follows it through move / resize / minimize-restore. With `Anchor = OwnerWindow` the layout origin is its top-right; with `Anchor = WorkArea` it only lends the z-order and minimize linkage, and the position stays at the screen corner. |
| Anchor | ToastAnchor | WorkArea | Layout origin mode, defaulting to the pre-existing behavior. |
| OwnerTopInset | double | `double.NaN` (auto) | Extra downward shift in DIP for the whole anchored stack, used to clear a custom title bar. Auto means: the owner's `TitleBarHeight` (48 by default) when it is a `FluentWindow` with the title bar extended, otherwise 0. |

### FluentToast static methods / instance methods

| Signature | Description |
| --- | --- |
| `static FluentToastHost Show(string title, string message, InfoBarSeverity severity = InfoBarSeverity.Informational, TimeSpan? duration = null, Window owner = null)` | Shows one notification in one call, returning the host window. When `owner` is set the notification lays out against its top-right, follows its changes, and drops `Topmost`; null falls back to the screen work-area corner. All trailing parameters are optional, so named forms like `Show(t, m, severity, owner: w)` bind directly. |
| `static FluentToastHost Show(string title, string message, InfoBarSeverity severity, TimeSpan? duration)` | The four-parameter overload from 1.0.5 and earlier, kept unchanged for binary compatibility (marked `[EditorBrowsable(Never)]`, so IDEs stop suggesting it) and forwarding to the overload above. Assemblies compiled against the old signature need no rebuild; new code should not write this form. |
| `FluentToastHost Show()` | Shows this notification, returning the host window that carries it for advanced handling. |

### FluentToastHost

A borderless top-level `Window` (`WindowStyle.None` + `AllowsTransparency`, `ShowInTaskbar = false`, `ShowActivated = false` + `Focusable = false` to avoid stealing activation, `Topmost = true`), corresponding to the blueprint's `ShowWithoutActivation`. `Topmost` only survives while `Anchor = WorkArea`: switching to `OwnerWindow` drops it immediately (see `ToastAnchor`).

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | — | Reuses `Window.Title` directly (no border, off the taskbar, so no side effects); no same-named dependency property is registered separately. |
| Message | string | `""` (dependency property metadata) | Body text. |
| Severity | InfoBarSeverity | Informational (dependency property metadata) | Severity, driving the template's color triggers. |
| Anchor | ToastAnchor | WorkArea (dependency property metadata) | Layout origin mode. Changing it syncs topmost, adds or drops the window-follow subscription, and re-lays out. The anchor window comes from `Window.Owner` (or `FluentToast.Owner`); without one it still lays out against the screen work-area corner. |
| OwnerTopInset | double | `double.NaN` (auto, dependency property metadata) | Extra downward shift in DIP for the whole anchored stack, only in effect under `OwnerWindow`; `NaN` means automatically clearing the `FluentWindow` custom title bar. Changing it re-lays out. |
| Dismiss | method | — | `void Dismiss()` starts the fade-out collapse immediately (the blueprint's internal same-named method, made public). |

Constants: `CardWidth = 340`, `CardHeightFull = 74` (two lines: title + body), `CardHeightCompact = 50` (single line), `MinAutoDismissMs = 500`, `ScreenMargin = 12` (gap from the screen edge and between adjacent cards).

### Examples

```csharp
FluentToastHost host = FluentToast.Show("Sync complete", "3 files uploaded to the cloud.",
    InfoBarSeverity.Success, TimeSpan.FromSeconds(6));

// You can also dismiss it proactively beforehand
host.Dismiss();

// Plain data class usage
FluentToast toast = new FluentToast
{
    Title = "Connection lost",
    Message = "Reconnecting automatically in 5 seconds.",
    Severity = InfoBarSeverity.Warning
};

toast.Show();

// Anchored to the current window: follows move / resize / maximize, stacks as its own group, never covers unrelated apps
FluentToast.Show("Print finished", "The task list came out of the printer.",
    InfoBarSeverity.Success, TimeSpan.FromSeconds(6), this);

// Same through the data class, with an explicit distance to clear the title bar
FluentToast pinned = new FluentToast
{
    Title = "Low disk space",
    Message = "Clear the cache folder before exporting.",
    Severity = InfoBarSeverity.Warning,
    Owner = ownerWindow,
    Anchor = ToastAnchor.OwnerWindow,
    OwnerTopInset = 56
};

pinned.Show();
```

### Notes

- The card visuals live in `Themes\Controls\FluentNotification.xaml`: the surface background takes opaque `SolidBackgroundFillQuarternaryBrush`, with the severity's translucent background (`SystemFillSuccessBackgroundBrush` / `SystemFillCautionBackgroundBrush` / `SystemFillCriticalBackgroundBrush`, `SystemFillAttentionBackgroundBrush` for the informational level) layered on top, equivalent to the blueprint's BlendOverParent while showing nothing through to below the window; stroke `CardStrokeDefaultSolidBrush`, corner radius `CardCornerRadius`; a 24-pixel round severity icon (the glyph always uses the inverse text token, except light-theme Warning which switches to `TextFillPrimaryBrush`, matching the blueprint's special case), and a 22×22 close button on the right (`PART_Dismiss`, `SubtleFillSecondaryBrush` on hover).
- Fade-in lasts about `FluentMetrics.MediumAnimationDuration` and fade-out about `SlowAnimationDuration` (`DoubleAnimation` replacing the blueprint's frame-by-frame timer).
- Hovering only **pauses** the countdown and freezes the remaining milliseconds (the blueprint's `_deadline` / `_remaining` under the same names); leaving resumes with what is left, so brushing past a card repeatedly never pins it to the screen forever. Once the exit has started, hovering again cannot write it back.
- The internal static `FluentToastManager` groups by anchor: unanchored toasts lay out against the top-right of `SystemParameters.WorkArea`, 12 DIP apart top-to-bottom, while anchored ones use that window's top-right as the origin and form their own stack (several toasts on the same window stack against each other, different windows never interfere). When a group would run past the bottom edge, the oldest card is dismissed instead of parking off screen and keep timing (the newest one always keeps its slot). When the application's main window closes or the dispatcher begins shutting down, all on-screen notifications are dismissed immediately, so leftover windows never hold the process open.
- Anchoring works entirely in DIP window coordinates with no `PointToScreen` conversion: WPF's `Window.Left/Top` and `SystemParameters.WorkArea` are both device-independent, so multi-monitor and non-100% DPI stay consistent for free. The one exception is the **maximized** state — there the rect WPF reports for the window includes the frame that overflows the work area (`Left/Top` often negative), so the manager substitutes the frame DWM actually paints (`DwmGetWindowAttribute` with `DWMWA_EXTENDED_FRAME_BOUNDS`, converted back to DIP through `CompositionTarget.TransformFromDevice`), which is what keeps the toasts on the real screen edge without leaving it.
- When the anchor window has no HWND yet (for instance it has not been `Show()`n), the ownership relation is deferred through `SourceInitialized`, and that round lays the card out against the screen corner; it re-lays out once the window appears or moves. When the owner is a `FluentWindow` with `ExtendsContentIntoTitleBar = true`, the whole stack automatically shifts down by its `TitleBarHeight` (48 DIP by default) to clear the custom title bar, and an explicit `OwnerTopInset` overrides that.
- Follow subscriptions are shared per window with a reference count (one set of handlers for `LocationChanged` / `SizeChanged` / `StateChanged` driving re-layout, plus `Closed` collapsing the group), unsubscribed symmetrically when the last notification on that window goes away, so no event leaks remain. Minimizing the owner hides its owned windows natively in WPF, and they return to their place when it is restored.

## FluentDrawer

Slide-in side panel: a `ContentControl` that slides in from one edge of its container (or of the host window injected via `ShowIn`), with a `CubicEase` ease-out animation, an optional translucent scrim, and close on scrim click / Esc. Corresponds to the blueprint WinformUi `FluentDrawer : Panel` (a custom-drawn panel filling its Parent); this library renders the scrim and sliding layer together inside the control's own template layer. The open/close properties, events, and methods all keep the blueprint names, and reversing mid-animation follows the blueprint's "resume from the current progress" semantics (remaining time computed with the blueprint's `Spent()` inverse function `duration × (1-q)^(1/3)`).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | object | null | Panel content inherited from `ContentControl`. |
| Placement | FluentDrawerPlacement | Left (dependency property metadata) | The edge the panel slides in from; enum members `Left` / `Right` / `Top` / `Bottom` (same names and order as the blueprint). |
| PanelWidth | double | 280 (dependency property metadata) | Panel thickness (DIP), hard-clamped to a minimum of 24; the blueprint used device pixels, WPF uses logical pixels. |
| Duration | int | 240 (dependency property metadata, clamped ≥0) | Slide duration in milliseconds; 0 means instant open/close (as in the blueprint). |
| ShowScrim | bool | true (dependency property metadata) | Whether to dim the content behind the panel and allow closing via scrim click. |
| ScrimOpacity | double | 0.55 (dependency property metadata, clamped 0..1) | Scrim strength; 0.55 is this library's standard smoke cover — `SmokeFillDefaultBrush` converts progress and strength into opacity, and larger values only cap, never deepen. |
| CloseOnScrimClick | bool | true (dependency property metadata) | Whether clicking the scrim closes (effective only after full expansion). |
| CloseOnEscape | bool | true (dependency property metadata) | Whether pressing Esc closes. |
| IsOpen | bool | false | Read-only; whether the panel is fully open. |
| IsAnimating | bool | false | Read-only; whether a slide is in progress. |

Constants: `DefaultPanelWidth = 280`, `MinPanelWidth = 24`, `DefaultDurationMs = 240`, `DefaultScrimOpacity = 0.55`.

### Events / Methods

| Member | Signature | Description |
| --- | --- | --- |
| Opening | `event CancelEventHandler` | Fires before the slide-in begins; setting `Cancel = true` blocks the open (same name as the blueprint). |
| Closing | `event CancelEventHandler` | Fires before the slide-out begins, raised only when the panel is fully open; setting `Cancel` keeps it open. |
| Opened | `event EventHandler` | Fires after full expansion. |
| Closed | `event EventHandler` | Fires after full collapse. |
| Open | `void Open()` | Slides in; does nothing when not attached to any container (Parent is null). |
| Close | `void Close()` | Slides out; called mid slide-in it reverses in place, called mid slide-out it does nothing. |
| Toggle | `void Toggle()` | Closes when open, opens when closed (same name as the blueprint). |
| ShowIn | `void ShowIn(Window owner)` | Mounts over the host window via `WindowOverlayHost` and slides in, equivalent to the blueprint's zero-setup "fill the Parent" usage; ignored when owner is null or already mounted. |

### Examples

```xml
<Grid>
    <!-- Put the drawer and the content it covers in the same layout area -->
    <ui:FluentButton Content="Open settings panel" HorizontalAlignment="Left"
                     Click="OnToggleDrawer" />

    <ui:FluentDrawer x:Name="SettingsDrawer" Placement="Right" PanelWidth="320">
        <StackPanel Margin="16">
            <ui:FluentLabel Text="Settings" UseSecondaryColor="False" FontSize="16" />
        </StackPanel>
    </ui:FluentDrawer>
</Grid>
```

```csharp
private void OnToggleDrawer(object sender, RoutedEventArgs e)
{
    SettingsDrawer.Toggle();
}

// Zero setup: cover a host window directly
private void OnShowInMainWindow(object sender, RoutedEventArgs e)
{
    FluentDrawer drawer = new FluentDrawer
    {
        Placement = FluentDrawerPlacement.Bottom,
        PanelWidth = 200,
        Content = new FluentLabel { Text = "Slides in from the bottom" }
    };

    drawer.ShowIn(Application.MainWindow);
}
```

### Notes

- The style lives in `Themes\Controls\FluentNotification.xaml` (the same dictionary as notifications): the panel surface takes opaque `SolidBackgroundFillQuarternaryBrush` — the blueprint used the translucent `LayerFillDefault` here, and this library switched to opaque to avoid showing content through; the 1px inner-edge `SurfaceStrokeFlyoutBrush` orientation follows `Placement`, swapped per side by template triggers; the scrim `PART_Scrim` uses `SmokeFillDefaultBrush`, the single exception to the "opaque popup surfaces" rule (a scrim is meant to show through).
- Esc interception: while open the control hooks the host window's `PreviewKeyDown`, equivalent to the blueprint's `ProcessCmdKey` up the parent chain; the hook is removed on exit / unload. Parent container size changes need no recomputation; WPF layout handles them.
- In the closed state the whole control is `Visibility.Collapsed` and takes no layout space.
