# Controls · Layout and containers

> Language: English | [简体中文](../controls-layouts.md) <!--lang-->

This document covers the nineteen card, container and layout related types in WpfUi.Common: `FluentCard`, `FluentCardAction`, `FluentCardColor`, `FluentExpander`, `FluentCardExpander`, `FluentElementGroup`, `FluentWatermark`, `FluentClientAreaBorder`, `FluentStatusStrip` (with the item class `FluentStatusStripItem` and the layout panel `FluentStatusStripPanel`), `FluentSplitContainer`, `FluentFlexPanel`, `FluentRelativePanel` (with the constraint class `FluentRelativePlacement`), `FluentCirclePanel`, `FluentHoneycombPanel`, `FluentWaterfallPanel`, `FluentUniformGrid`, `FluentWrapPanel`, `FluentLayoutPanel` (the shared panel base class), `FluentArc`. All of them live in the namespace `WpfUi.Common.Controls`; the constructor calls `ApplicationThemeManager.EnsureInstalled` as a fallback to inject theme tokens, and a theme switch redraws automatically. Properties, events and default values all follow the source; non-color tokens such as the default corner radius and control heights are defined in `Theming/FluentMetrics.cs` (CardCornerRadius = 8, PageMargin = 12, ControlBorderThickness = 1, etc.).

XAML examples use this namespace declaration:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

## FluentCard

A Fluent card: one rounded surface with a 1px stroke, hosting arbitrary single-element content; it corresponds to the container-style `FluentCard` of the WinForms blueprint, and the WPF edition expresses the same semantics with a `ContentControl` — to host several children, nest a `StackPanel` / `Grid` or another panel inside.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | 8 (from FluentMetrics.CardCornerRadius) | Card corner radius; a change triggers re-layout (AffectsMeasure). |
| Content | object | null | Card content (inherited from ContentControl); a single element — nest a panel for several items. |
| Padding | Thickness | 12 (from FluentMetrics.PageMargin) | Content inner padding; the static constructor overrides the metadata default of PaddingProperty. |
| Background | Brush | Style sets CardBackgroundFillDefaultBrush | Surface background, referenced dynamically from a theme token. |
| BorderBrush | Brush | Style sets CardStrokeDefaultBrush | Stroke brush. |
| BorderThickness | Thickness | Style sets CardBorderThickness(1) | Stroke width. |

### Examples

```xml
<ui:FluentCard Margin="0,0,0,12">
    <StackPanel>
        <ui:FluentLabel Text="Title" FontSize="16" />
        <ui:FluentLabel Text="Description text" UseSecondaryColor="True" />
    </StackPanel>
</ui:FluentCard>
```

### Notes

- The style template is a Border (corner radius + stroke) plus a ContentPresenter; Foreground uses TextFillPrimaryBrush and the font uses UiTextFontFamily / BodyFontSize. For a radius above 8, or for a square corner, set CornerRadius directly.
- Use `FluentCardAction` when clickable semantics are needed, and `FluentCardColor` when a status color bar is needed.
- Container semantics: `FluentCard` has both `Focusable` and `IsTabStop` set to false (the blueprint’s `FluentCard` derives from `Panel`), so it never takes a Tab stop and can never be handed a focus rectangle by gaining keyboard focus — a host no longer has to ship a trigger-free template just because “clicking the panel adds an outer border”. The same rule covers `FluentCardColor`, `FluentClientAreaBorder`, `FluentStatusStrip` / `FluentStatusBar` and `FluentArc` here, plus `FluentEmptyState` / `FluentInfoBadge` / `FluentInfoBar` / `FluentProgressBar` / `FluentProgressRing` / `FluentStepBar` in `controls-feedback.md`, `FluentTimeline` / `FluentTimelineItem` in `controls-collections.md`, and `FluentTransitioningContentControl` in `controls-widgets.md`. Use `FluentCardAction` when clicking is the point; if a host sets a container back to `Focusable=True`, it has to supply the focus visual itself (the library no longer does).

## FluentCardAction

A clickable card: the whole card is one button, supporting `Command` and the Enter / Space keys, with the surface background stepping through hover and pressed. The blueprint's `FluentCardAction` derives directly from FluentCard; the WPF edition derives from `Button` to obtain command binding and focus semantics.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | 8 (from FluentMetrics.CardCornerRadius) | Card corner radius, AffectsMeasure. |
| Content | object | null | Card content (inherited from Button.Content). |
| Command | ICommand | null | Command executed on click (inherited from ButtonBase). |
| CommandParameter | object | null | Command parameter (inherited from ButtonBase). |
| Padding | Thickness | 12 (from FluentMetrics.PageMargin) | Content inner padding; the static constructor overrides the metadata default. |
| IsEnabled | bool | true | When disabled the style swaps in a ControlFillDisabled background and disabled-color text (inherited from UIElement). |

### Events

| Event | Description |
| --- | --- |
| Click | Inherited from Button; raised on click or Enter / Space, which executes the command. |

### Examples

```xml
<ui:FluentCardAction Command="{Binding OpenSettingsCommand}" Margin="0,0,0,12">
    <StackPanel Orientation="Horizontal">
        <ui:FluentSymbolIcon Symbol="Settings24" Margin="0,0,10,0" />
        <ui:FluentLabel Text="Open settings" />
    </StackPanel>
</ui:FluentCardAction>
```

### Notes

- The style defaults to Cursor=Hand, HorizontalContentAlignment=Left, VerticalContentAlignment=Top, and applies the library-wide focus visual (UiFocusVisual).
- The hover background CardBackgroundFillSecondaryBrush and the pressed SolidBackgroundFillTertiaryBrush are both handled by style triggers; no code involvement is needed.

## FluentCardColor

A card with a left color bar, used to mark status inside a list; it derives from `FluentCard`, so all of that class's properties (including CornerRadius, Content, Padding) remain available.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| AccentColor | Color | Colors.Transparent | Color of the bar; keeping Transparent means "unspecified" and lets the style fall back to the theme accent color (matching the blueprint's Color.Empty semantics). |
| CornerRadius | CornerRadius | 8 (inherited from FluentCard) | Card corner radius. |
| Content | object | null (inherited) | Card content. |
| Padding | Thickness | 12 (inherited) | Content inner padding. |

### Examples

```xml
<ui:FluentCardColor Margin="0,0,0,8">
    <ui:FluentLabel Text="Syncing…" />
</ui:FluentCardColor>

<!-- Custom color bar: leaving AccentColor Transparent follows the theme accent color -->
<ui:FluentCardColor AccentColor="#D13438" Margin="0,0,0,8">
    <ui:FluentLabel Text="Sync failed, click to retry" />
</ui:FluentCardColor>
```

### Notes

- In the template the bar is a vertical strip 4 DIP wide, corner radius 2, with 5 DIP left above and below. The theme accent color is painted first and a brush derived from AccentColor is layered over it, so a non-Transparent AccentColor overrides the accent.
- That `Color` → `Brush` conversion is done by the public `ColorToBrushConverter` (`WpfUi.Common.Converters`): a non-`Color` value yields `UnsetValue`, `A == 0` yields `Brushes.Transparent` (meaning "no color set", so style triggers take over), anything else yields a frozen `SolidColorBrush`, and `ConvertBack` reads `SolidColorBrush.Color` in reverse. Reuse the shared static instance through `{x:Static ui:ColorToBrushConverter.Instance}` (`WpfUi.Common.Converters` is mapped into the library's `ui:` namespace) instead of declaring it in resources again.

## FluentExpander

An expander: a 48 DIP header plus collapsible content, with the header arrow rotating 180 degrees with the expanded state; it corresponds to the blueprint `FluentExpander`, and assigning `Content` fills it (the blueprint's ContentPanel is simply the content slot in WPF).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| HeaderIcon | IconElement | null | Icon on the left of the header; a `SymbolRegular` enum value can be assigned directly (the dependency property coerces it through IconElement.CoerceIcon), and an empty enum renders nothing. The publicly declared type is object; the property wraps it as an IconElement. |
| CornerRadius | CornerRadius | 8 (from FluentMetrics.CardCornerRadius) | Overall corner radius, AffectsMeasure. |
| Header | object | null | Header content (inherited from Expander); supports access keys (RecognizesAccessKey). |
| IsExpanded | bool | false (metadata overridden in the static constructor) | Expanded state; assigning it raises ExpandedChanged. |
| Content | object | null | Content of the expanded area (inherited from HeaderedContentControl / Expander). |
| ExpandDirection | ExpandDirection | Down (inherited) | Native Expander property; the current in-library style draws a downward expansion. |
| Background | Brush | Style sets Transparent | Surface background. |
| BorderBrush / BorderThickness | Brush / Thickness | DividerStrokeDefaultBrush / 1 | Outer divider border. |

There is also the constant `FluentExpander.HeaderHeight = 48` (minimum header height, DIP).

### Events

| Event | Description |
| --- | --- |
| ExpandedChanged | Plain EventHandler event; raised when the IsExpanded property changes (header click or code assignment), semantically equal to the same-named blueprint event. |

### Examples

```xml
<ui:FluentExpander Header="Advanced options" Margin="0,0,0,12">
    <ui:FluentExpander.HeaderIcon>
        <!-- You can also write HeaderIcon="Settings24" and let the coercion callback convert it -->
    </ui:FluentExpander.HeaderIcon>
    <StackPanel>
        <ui:FluentCheckBox Content="Enable automatic sync" Margin="0,4" />
        <ui:FluentCheckBox Content="Restore session on startup" Margin="0,4" />
    </StackPanel>
</ui:FluentExpander>
```

### Notes

- The header is a custom-drawn ToggleButton (Focusable=False): hover shows a SubtleFillColorSecondary background, the chevron on the right uses the system glyph E70D and rotates 180 degrees once expanded; the expanded area simply shows or hides, matching the blueprint (no expand animation).
- The expanded area's inner padding is hard-coded in the style as 12,4,12,12, with a 1px divider along the top.

## FluentCardExpander

An expander presented on a card surface: apart from the style background and stroke switching to card tokens, behavior is identical to `FluentExpander` (the style is BasedOn FluentExpander, with Background set to CardBackgroundFillDefaultBrush and BorderBrush to CardStrokeDefaultBrush).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| (inherited) | — | — | Every property is the same as FluentExpander: HeaderIcon, CornerRadius(8), Header, IsExpanded, Content and so on; this class declares no new dependency property. |

### Events

Inherits `FluentExpander.ExpandedChanged`; semantics unchanged.

### Examples

```xml
<ui:FluentCardExpander Header="Network diagnostics" Margin="0,0,0,12">
    <ui:FluentLabel Text="Click to expand and view each check result." UseSecondaryColor="True" />
</ui:FluentCardExpander>
```

## FluentElementGroup

An element group panel: it gives every child an equal-sized cell, wraps automatically once the available area is exceeded (children that do not fit are collapsed and hidden), and supports highlighting the current selection; it derives from `FluentLayoutPanel`. Two differences from the blueprint: the wrapping basis changes from the control's actual width/height to the available area passed into Measure, so the panel can be placed straight into auto-sizing hosts such as StackPanel and Grid; and the selection semantics (SelectedIndex / IsSelected / SelectionChanged) are a capability added on the WPF side that the blueprint does not have.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CellWidth | double | 0 | Cell width (DIP); 0 takes the natural width of the widest child (never below MinimumCellSize = 24); NaN and negative values become 0, positive infinity and oversized values clamp to MaxCellSize = 4096 (coercion callback). |
| CellHeight | double | 0 | Cell height (DIP); 0 takes the natural height of the tallest child (same rule); clamped exactly like CellWidth. |
| Gap | double | 6 (DefaultGap) | Horizontal/vertical spacing between adjacent cells; NaN and negative values become 0, positive infinity and oversized values clamp to MaxCellSize = 4096 (coercion callback). |
| MaxRows | int | 0 | Maximum row count, 0 means unlimited; children beyond capacity are collapsed and hidden. |
| MaxColumns | int | 0 | Maximum column count, 0 decides automatically from the available width; children beyond capacity are collapsed and hidden. |
| Direction | FluentElementGroupDirection | LeftToRight | Fill direction: LeftToRight wraps left to right, TopToBottom folds columns top to bottom. |
| SelectedIndex | int | -1 | Zero-based index of the selected item, -1 for none; out-of-range values are clamped to the valid range; a change redraws (AffectsRender). |
| SelectedItem | UIElement | null | The currently selected child; read-only dependency property (Browsable(false)), kept in sync with SelectedIndex. |
| Padding | Thickness | 6 (the static constructor overrides the metadata default to DefaultGap for FluentElementGroup) | Panel inner padding (inherited from FluentLayoutPanel). |
| CornerRadius | CornerRadius | 0,0,0,0 (inherited) | When the radius is greater than 0 the background is drawn rounded and children are clipped to it. |

Attached properties (written on child items):

| Attached property | Type | Default | Description |
| --- | --- | --- | --- |
| ui:FluentElementGroup.IsSelected | bool | false | Marks this child as the selected item of its group; setting it to true is equivalent to pointing the group's SelectedIndex at it, and vice versa, so it can be written directly in XAML. A marker preset in XAML is adopted by the panel after layout completes (Dispatcher Loaded priority). |

### Events

| Event | Description |
| --- | --- |
| SelectionChanged | Routed event (Bubble, SelectionChangedEventHandler); raised after the selection changes, carrying SelectionChangedEventArgs (added / removed children). |

Also provides the methods `Select(int index)` (an out-of-range index is treated as -1) and `ClearSelection()`.

### Examples

```xml
<ui:FluentElementGroup CellWidth="96" CellHeight="72" Gap="8"
                       MaxColumns="4" SelectedIndex="0">
    <ui:FluentCard Margin="0">
        <ui:FluentLabel Text="Mail" HorizontalAlignment="Center" />
    </ui:FluentCard>
    <ui:FluentCard Margin="0">
        <ui:FluentLabel Text="Calendar" HorizontalAlignment="Center" />
    </ui:FluentCard>
    <ui:FluentCard ui:FluentElementGroup.IsSelected="True" Margin="0">
        <ui:FluentLabel Text="Contacts" HorizontalAlignment="Center" />
    </ui:FluentCard>
</ui:FluentElementGroup>
```

### Notes

- The selected cell is painted by OnRender as an extra 2 DIP accent-colored outline over a light AccentFillSecondary fill, with a corner radius of max(2, cell width × 2%); a theme change redraws automatically.
- Children that do not fit get Visibility.Collapsed written through SetCurrentValue (so a Visibility explicitly set in XAML is not overridden); a folded-away child always measures to 0, and automatic cell sizing reuses the last measured value.
- Row and column resolution uses the same formula as the blueprint's OnLayout: explicit MaxColumns / MaxRows take priority, otherwise the count is derived from (available area + Gap) / (cell width + Gap).

## FluentWatermark

A watermark layer: it rotates a piece of text by an angle and tiles it (or draws a single centered copy) beneath the content, used to mark drafts or stamp branding; it derives from `Decorator`, the covered content is written directly inside the tag, and the whole layer defaults to `IsHitTestVisible = false` so it never steals mouse input.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "Watermark" | Watermark text (Localizable); an empty string draws nothing; assigning null normalizes to an empty string. |
| Angle | double | -30 | Rotation of each watermark copy, in degrees, clockwise positive. |
| WatermarkOpacity | double | 0.12 | Watermark strength, 0 to 1; NaN and negative values clamp to 0 and values above 1 clamp to 1 (coercion callback). Renamed so it does not shadow UIElement.Opacity. |
| Tile | bool | true | Tiling switch: true fills the area with TileWidth × TileHeight cells (including one overflowing ring past the edges), false draws a single copy dead center. |
| TileWidth | double | 200 | Tile cell width (DIP); below 16 (MinimumTileSize) is treated as 16. |
| TileHeight | double | 140 | Tile cell height (DIP); clamped the same way. |
| WatermarkColor | Color | Colors.Transparent | Watermark color; keeping Transparent means "unspecified" and falls back to the theme's secondary body text color TextFillSecondary when drawing (matching the blueprint's Color.Empty). |
| FontSize | double | 20 | Watermark font size (DIP; WPF performs the DPI conversion internally); below 6 (MinimumFontSize) is treated as 6, always bold. |
| Child | UIElement | null | The content covered by the watermark (inherited from Decorator); when present its measured result is passed through. |

Constants: PreferredWidth = 360, PreferredHeight = 240 (the default size when there is no content, never exceeding a finite host constraint).

### Examples

```xml
<ui:FluentWatermark Text="Draft" WatermarkOpacity="0.2" Margin="0,0,0,12">
    <ui:FluentCard>
        <TextBlock Text="Body content…" Margin="16" />
    </ui:FluentCard>
</ui:FluentWatermark>
```

### Notes

- Drawing happens in OnRender, below the child element, equivalent to the blueprint's "painted behind the child control"; the layer invalidates and redraws on a theme switch.
- With no content it fills the finite area given by the host; with content it sizes to the content's DesiredSize.

## FluentClientAreaBorder

The content panel of a custom title bar window: when the host window is borderless and maximized it automatically adds inner padding equal to the system resize border thickness (otherwise content is pushed off screen), and on systems that lack a modern automatic window border it paints a hairline window border; it derives from `ContentControl`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| UseResizeFramePadding | bool | true | Whether to add inner padding of SystemParameters.WindowResizeBorderThickness automatically when the window is borderless (WindowStyle.None or ResizeMode.NoResize) and maximized; AffectsMeasure. |
| NeedsSystemBorder | bool | Decided from the OS version at construction (false on Windows 10 and later) | Whether this control paints the 1 DIP hairline window stroke (SurfaceStrokeDefaultBrush, style trigger); the host can override it explicitly. |
| FramePadding | Thickness | 0 | Read-only (Browsable(false)): the extra padding computed for a borderless maximized window; 0 in every other state. |
| EffectivePadding | Thickness | 0 | Read-only: the sum of Padding and FramePadding; the shell Border in the template places content accordingly. |
| Content | object | null | Window client-area content (inherited from ContentControl). |
| Padding | Thickness | 0 (metadata overridden in the static constructor; owned by the user and no longer rewritten by the control) | User padding. |

### Examples

```xml
<ui:FluentWindow>
    <DockPanel>
        <ui:FluentTitleBar DockPanel.Dock="Top" />
        <ui:FluentClientAreaBorder>
            <Grid>
                <!-- Client area content -->
            </Grid>
        </ui:FluentClientAreaBorder>
    </DockPanel>
</ui:FluentWindow>
```

### Notes

- The control tracks its host window through `Window.GetWindow`, listens to StateChanged / LocationChanged, and adds DependencyPropertyDescriptor listeners for WindowStyle / ResizeMode changes; after the host window or window chrome changes at run time, call `UpdateInsets()` to recompute.
- The style defaults to Background=Transparent with content stretched in both directions; the hairline border comes from a style trigger and follows a theme change automatically.

## FluentStatusStrip

A Fluent status bar: a strip along the bottom edge of the window, with status text on the left, a spring spacer, and progress or action items on the right; WPF has no native StatusStrip, so this control uses an `ItemsControl` hosting `FluentStatusStripItem`. The style provides: background SolidBackgroundFillSecondary, a top 1px DividerStrokeDefault divider, MinHeight 28 (DefaultMinHeight), CaptionFontSize, default Padding 4,0,4,0, HorizontalAlignment=Stretch, VerticalAlignment=Bottom.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | ItemCollection | empty | Item collection (content property, inherited from ItemsControl); a plain string or object gets an automatically generated FluentStatusStripItem container whose text comes from ToString(). |
| ShowItemToolTips | bool | true | Whether item tooltips are shown; when off it takes effect on every container through ToolTipService.SetIsEnabled. |
| SizingGrip | bool | false | Whether the right end shows the sizing grip dots (three 2×2 dots); when true the style also sets a SizeNESW cursor. |
| Gap | double | 8 (DefaultGap) | Horizontal spacing between items (DIP), passed down to FluentStatusStripPanel; NaN and negative values become 0, positive infinity and oversized values clamp to MaxGap = 4096 (coercion callback; `FluentStatusStripPanel.Gap` follows the same rule). |

### Events

| Event | Description |
| --- | --- |
| ItemClick | Routed event (Bubble, RoutedEventHandler); bubbles up when any child item raises Click, with Source being the item container; one handler dispatches clicks from every item. |

### Item class FluentStatusStripItem

One information unit inside the status bar, derived from `ContentControl`; the style defaults to Padding 6,2, corner radius ControlCornerRadius(4), VerticalAlignment=Center, the Caption font token, a SubtleFillSecondary background on hover, and no tooltip at all when ToolTipText is empty.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | object | null | Item text or arbitrary content (inherited from ContentControl); access keys are recognized. |
| Icon | IconElement | null | Leading icon; a `SymbolRegular` enum value can be assigned directly (coerced by CoerceIcon); left empty it renders nothing (and the text's left offset becomes 0). |
| Appearance | ControlAppearance | ControlAppearance.Transparent | Color semantics of the item, driving the text and hover background (applied through AppearanceBehavior); transparent by default so it blends with the bar. |
| IsSpring | bool | false | Spring spacer: consumes the remaining horizontal width of the bar (matching the blueprint's ToolStripItem.Spring); several springs split the leftover equally; when true the style also sets HorizontalAlignment=Stretch. |
| ToolTipText | string | "" (string.Empty) | Tooltip text; subject to the owning bar's ShowItemToolTips switch; assigning null normalizes to an empty string. |
| IsInteractive | bool | true | Whether the item responds to clicks and shows a hand cursor and hover background; when off it is a plain informational label (the blueprint's ToolStripLabel look) and no longer raises Click. |

Item event: `Click` (routed event, Bubble) — raised on left-button release, and it bubbles to the host bar as ItemClick. Items cannot take focus by default (Focusable=false, not a tab stop).

The layout panel `FluentStatusStripPanel` (used by the style's ItemsPanel; application code rarely needs it directly): a single row laid out left to right — non-spring items are measured first, then the leftover width is split evenly among the spring items; when the host imposes no width limit, spring items participate at their natural size. Property: Gap (double, default 8, AffectsMeasure).

### Examples

```xml
<DockPanel>
    <ui:FluentStatusStrip DockPanel.Dock="Bottom">
        <ui:FluentStatusStripItem Content="Connected" Icon="Cloud24"
                                  ToolTipText="Connected to the server" />
        <ui:FluentStatusStripItem IsSpring="True" />
        <ui:FluentStatusStripItem Content="12 items pending" IsInteractive="False" />
        <ui:FluentStatusStripItem Content="Retry" Appearance="Primary" />
    </ui:FluentStatusStrip>
    <!-- Page body -->
</DockPanel>
```

## FluentStatusBar

The free-form flavour of the Fluent status bar (source file `Controls/Containers/FluentStatusStrip.cs`): a bottom strip with one divider line on its top edge over the themed secondary background, mirroring the blueprint control of the same name (the blueprint derives from `Panel` and puts content into `Controls`; WPF has no `Controls` collection, so this is an `ItemsControl` and content goes into `Items`). Style presets: `MinHeight` 28 (`DefaultMinHeight`), `Padding` 8,0,8,0, `CaptionFontSize`, `SolidBackgroundFillSecondary` background, `HorizontalAlignment`=Stretch, `VerticalAlignment`=Bottom, items panel `DockPanel LastChildFill=False`.

### Properties

This class declares no new public property; everything is inherited from `ItemsControl`. The only public constant is the strip height.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| DefaultMinHeight | const double | 28 | The 28px strip height hard-coded in the blueprint constructor. Here it seeds `MinHeight`, so a taller item grows the strip instead of being clipped (the blueprint pins the height). |

### Events

This class declares no new event; `ItemsControl` events apply.

### Choosing between FluentStatusBar and FluentStatusStrip

| Need | Recommended |
| --- | --- |
| Items with icons, colour semantics, hover interaction, spring spacing, one shared `ItemClick` handler | `FluentStatusStrip` |
| Arbitrary elements in the bottom strip (button groups, progress rings, hyperlinks, custom controls) with left/right placement decided per element | `FluentStatusBar` |

Both sit at the bottom, are 28px tall and draw a 1px top divider; they differ only in the content model: `FluentStatusStrip` takes `FluentStatusStripItem` objects (strings get wrapped automatically), while `FluentStatusBar` takes any `UIElement` whose horizontal position comes from its own `DockPanel.Dock`.

### Examples

```xml
<ui:FluentStatusBar>
    <ui:SymbolIcon DockPanel.Dock="Left" Symbol="CloudSync24" Width="16" Height="16" Margin="0,0,6,0" />
    <ui:FluentLabel DockPanel.Dock="Left" Text="Synced at 09:41 today" />
    <ui:FluentButton DockPanel.Dock="Right" Width="72" Height="22" Content="Details" />
    <ui:FluentLabel DockPanel.Dock="Right" Text="2 conflicts" UseSecondaryColor="True" Margin="0,0,10,0" />
</ui:FluentStatusBar>
```

### Notes

- The items panel is `DockPanel LastChildFill=False`, so every element should state its own `DockPanel.Dock`; with none set the items queue up from the left, which is what hand-placing children on the blueprint `Panel` looks like.
- `UIElement` items enter the panel directly and are not wrapped in a `ContentPresenter`; strings and plain objects do go through the `ItemsControl` wrapping and display `ToString()`.
- The divider comes from the template `Border BorderThickness="0,1,0,0"`, so it follows `DividerStrokeDefaultBrush` when the theme changes; that border is the only themed stroke in this control.

## FluentSplitContainer

A Fluent split container: two panels separated by a draggable splitter, implemented internally as a Grid plus a GridSplitter; it supports ratio settings and minimum-size clamping, and when the control narrows it clamps the splitter back into the visible area. It corresponds to the blueprint `FluentSplitContainer`; SplitterIncrement has no counterpart in WPF's continuous drag model and was not ported.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Orientation | Orientation | Vertical | Split direction: Vertical puts the splitter upright and splits left/right; Horizontal splits top/bottom. |
| Pane1 | object | null | Content of the left/top panel (a ContentPresenter in the template); nest your own panel for multiple elements. |
| Pane2 | object | null | Content of the right/bottom panel. |
| SplitterWidth | double | 8 (DefaultSplitterWidth) | Splitter thickness (DIP); NaN, ±infinity or below 1 all fall back to the default 8 (coercion callback). |
| Pane1MinSize | double | 25 (DefaultMinSize) | Minimum size of the first panel, clamping both dragging and ratio conversion; negative values, NaN and infinity are treated as 0. |
| Pane2MinSize | double | 25 | Minimum size of the second panel. |
| SplitterRatio | double | 0.5 | Splitter position ratio (0 to 1, out-of-range values clamped); dragging rewrites it to the actual position, so it can be bound for read-back or preset. |
| SplitterDistance | double | 0 | Read-only (Browsable(false)): the distance (DIP) currently used by the first panel, computed from the ratio and the current size; adjustments always go through SplitterRatio or dragging. |

Template parts: `PART_Root` (Grid), `PART_Pane1` / `PART_Pane2` (FrameworkElement), `PART_Splitter` (GridSplitter).

### Events

| Event | Description |
| --- | --- |
| SplitterMoving | Routed event (Bubble); raised on every DragDelta while the splitter is dragged. |
| SplitterMoved | Routed event (Bubble); raised once the drag ends, after which SplitterRatio is synchronized to the actual ratio. |

Also provides the method `SetSplitterRatio(double ratio)`: sets the split ratio with blueprint semantics; NaN or a value outside 0..1 throws `ArgumentOutOfRangeException`. When the size is not ready yet the request is deferred and applied automatically once layout returns.

### Examples

```xml
<ui:FluentSplitContainer SplitterRatio="0.35" Margin="0,0,0,12">
    <ui:FluentSplitContainer.Pane1>
        <ui:FluentCard>
            <ui:FluentLabel Text="Contents" />
        </ui:FluentCard>
    </ui:FluentSplitContainer.Pane1>
    <ui:FluentSplitContainer.Pane2>
        <ui:FluentCard>
            <ui:FluentLabel Text="Body" />
        </ui:FluentCard>
    </ui:FluentSplitContainer.Pane2>
</ui:FluentSplitContainer>
```

```csharp
// using System.Windows.Controls; using WpfUi.Common.Controls;
FluentSplitContainer split = new FluentSplitContainer();
split.Orientation = Orientation.Horizontal;
split.SplitterMoved += delegate
{
    double ratio = split.SplitterRatio;
    double distance = split.SplitterDistance;
};
split.SetSplitterRatio(0.4);
```

### Notes

- The splitter's appearance (neutral background + center line + three dots) is drawn by the style, brightening on hover and going transparent when disabled, with its direction following the host's Orientation; ShowsPreview=False.
- Measurement behavior: it fills the given finite area; when the host supplies no constraint it requests the content's natural size, and the reported desired size is always finite.

## FluentFlexPanel

A Flexbox panel: children flow along one main axis and wrap when needed, with leftover space distributed by rules rather than coordinates; it corresponds to the blueprint `FluentFlexPanel` and suits tool bars, chip rows and card headers — situations where the width is driven by content. It derives from `FluentLayoutPanel`, so Padding / CornerRadius / Background are all inherited. Differences from the native WPF StackPanel / WrapPanel: a bidirectional main axis (RowReverse / ColumnReverse), six ways of distributing leftover space, cross-axis alignment, and CSS flex-grow / flex-basis expressed as attached properties (the native panels have no equivalent of any of these).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Direction | FluentFlexDirection | Row | Main axis direction: Row left→right, Column top→bottom, RowReverse right→left, ColumnReverse bottom→top (reversal only changes the order; use FlowDirection for mirrored text). |
| Wrap | bool | false | Whether a second row starts once the main axis is full (the blueprint defaults to a single row as well). |
| JustifyContent | FluentFlexJustify | Start | Main-axis leftover distribution: Start / Center / End / SpaceBetween / SpaceAround / SpaceEvenly. |
| AlignItems | FluentFlexAlign | Stretch | Cross-axis alignment: Start / Center / End / Stretch (Stretch hands the row's full thickness to the child, which decides whether to fill through its own Alignment). |
| Spacing | double | 6 (DefaultSpacing) | Gaps between children and between wrapped rows (DIP); NaN, negative values and positive infinity all become 0 (coercion callback). |
| Padding | Thickness | 0 (inherited from FluentLayoutPanel) | Inset of the content area. |
| CornerRadius | CornerRadius | 0,0,0,0 (inherited) | When the radius is greater than 0 the background is drawn rounded and children are clipped to it. |

Attached properties (written on child items):

| Attached property | Type | Default | Description |
| --- | --- | --- | --- |
| ui:FluentFlexPanel.ItemGrow | double | 0 | Weight with which the child claims leftover main-axis space (CSS flex-grow); above 0 the row first fills the leftover space by weight and only then does JustifyContent distribute what remains. When the weights in a row sum to less than 1 the child receives weight × leftover directly, with no normalization; a negative value is treated as 0 during layout. |
| ui:FluentFlexPanel.ItemBasis | double | NaN | The child's main-axis base size (CSS flex-basis); NaN means use the measured size, a finite value becomes the main-axis size. |

A per-child cross-axis exception uses WPF's own HorizontalAlignment / VerticalAlignment; the panel does not re-invent align-self.

### Measurement behavior

- When wrapping, children are measured against the available length (so wrapping text yields its real height); without wrapping and with an unconstrained main axis the axis is released to take natural sizes — therefore the desired size is never infinite and the panel can be placed directly in an auto-sizing host.
- The Arrange pass reuses the child sizes measured in Measure without measuring twice; a change to a child's attached property automatically invalidates the measure of its panel.
- With an unconstrained main axis, reverse order (RowReverse and friends) mirrors around the content's actual length, which also holds inside an auto-sizing host.

### Examples

```xml
<ui:FluentFlexPanel Spacing="8" AlignItems="Center" Margin="0,0,0,12">
    <ui:FluentTextBox ui:FluentFlexPanel.ItemGrow="1"
                      ui:FluentFlexPanel.ItemBasis="160" />
    <ui:FluentButton Content="Search" />
    <ui:FluentButton Content="Clear" Appearance="Secondary" />
</ui:FluentFlexPanel>
```

## FluentRelativePanel

An anchor-based relative layout panel: each child states where its four edges belong (against the panel, against a sibling, or pinned between two siblings) instead of a pair of coordinates; it corresponds to the blueprint `FluentRelativePanel` + `FluentRelativePlacement`, and the XAML reads like UWP's RelativePanel but uses this library's own attached property names. It derives from `FluentLayoutPanel`. A child's own Margin is the gap between it and its reference (there is no separate gap property); the blueprint defaults Padding to 8, here it defaults to 0 so the panel nests cleanly inside a card.

### Attached properties (written on child items)

| Attached property | Type | Default | Description |
| --- | --- | --- | --- |
| ui:FluentRelativePanel.LeftOf | UIElement | null | The child sits to the left of the referenced child (its right edge against the reference's left edge). |
| ui:FluentRelativePanel.RightOf | UIElement | null | The child sits to the right of the referenced child (its left edge against the reference's right edge). |
| ui:FluentRelativePanel.Above | UIElement | null | The child sits above the referenced child (its bottom edge against the reference's top edge). |
| ui:FluentRelativePanel.Below | UIElement | null | The child sits below the referenced child (its top edge against the reference's bottom edge). |
| ui:FluentRelativePanel.AlignLeftWith | UIElement | null | Shares its left edge with the referenced child. |
| ui:FluentRelativePanel.AlignRightWith | UIElement | null | Shares its right edge with the referenced child. |
| ui:FluentRelativePanel.AlignTopWith | UIElement | null | Shares its top edge with the referenced child. |
| ui:FluentRelativePanel.AlignBottomWith | UIElement | null | Shares its bottom edge with the referenced child. |
| ui:FluentRelativePanel.CenterHorizontal | bool | false | Centers the child horizontally within the panel's content area. |
| ui:FluentRelativePanel.CenterVertical | bool | false | Centers the child vertically within the panel's content area. |
| ui:FluentRelativePanel.ChildPlacement | FluentRelativePlacement | null | The whole edge-constraint object (written with property-element syntax); when it appears together with the shortcut attached properties it wins (the whole object overrides). |

Note: the "against the panel" shortcut attached properties such as `AlignRightWithPanel` mentioned in the class doc comments do not exist in the source; for that effect use ChildPlacement's DockWidth / PinRight helpers or the corresponding anchors.

The code path also offers `GetPlacement(UIElement child)` (fetch or create the child's constraint object for chained edits), `SetPlacement(child, placement)` (replace the constraints, null is equivalent to clearing them) and `ClearPlacement(child)`; the first two throw `ArgumentNullException` when child is null.

### Constraint class FluentRelativePlacement

The four edge constraints of one child: a sealed `DependencyObject` in which every constraint is a dependency property, so changing a value re-lays out the panel automatically.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Target | UIElement | null | The sibling that all Target anchors point to by default; the fallback when an edge-level reference is empty. |
| Left | FluentRelativeAnchor | PanelStart | Left edge constraint. |
| Right | FluentRelativeAnchor | None | Right edge constraint. |
| Top | FluentRelativeAnchor | PanelStart | Top edge constraint. |
| Bottom | FluentRelativeAnchor | None | Bottom edge constraint. |
| LeftTarget / RightTarget / TopTarget / BottomTarget | UIElement | null | Edge-specific references, taking priority over Target; used to pin a child between two siblings. |
| StretchesHorizontally / StretchesVertically | bool | computed | Read-only: whether both ends of that axis are pinned (pulled to fill rather than keeping its own size). |

The anchor enum `FluentRelativeAnchor`: None (unconstrained), PanelStart (the panel's near side: left horizontally, top vertically), PanelEnd (the far side: right/bottom), TargetStart (the reference's near side), TargetEnd (the reference's far side), Center (the reference's midline, or the panel midline when there is no reference).

Shortcut methods (each returns itself for chaining): `RightOf / LeftOf / Below / Above(neighbor)`, `AlignLeftWith / AlignTopWith / AlignRightWith / AlignBottomWith(neighbor)`, `CenterOn(neighbor, may be null)`, `PinRight()`, `PinBottom()`, `DockWidth()`, `DockHeight()`, `Fill()`, `FillsFrom(start)`, `BetweenHorizontal(start, end)`, `BetweenVertical(above, below)`.

### Measurement behavior

- Both axes are solved per child: both ends of an axis pinned → the child is pulled to fill; one end pinned → it sits against that end at its own size; neither end pinned → it lands at the panel's near side plus its own margin; a midline anchor → centered at its own size.
- A child that references a sibling waits for that sibling to be arranged first, and a round that does not resolve everything is repeated; on a cycle, or when the reference is a child that has left the panel, unresolved children fall back to the content-area origin.
- When the panel itself is unconstrained (the host sets no limit), edges pinned to the panel's far side and midline anchors degrade to "unconstrained"; the desired size reports the children's bounding box (a finite value) instead of handing infinity to the host, and Arrange solves once more against the final size, at which point far-pinned edges really do stretch.
- Solving anchors on the visual border and stores the reference box that way, with the child's margin folded into its layout box — siblings align to the edge you actually see.

### Examples

```xml
<ui:FluentRelativePanel Height="120" Margin="0,0,0,12">
    <ui:FluentButton x:Name="okButton" Content="OK"
                     ui:FluentRelativePanel.RightOf="{x:Reference cancelButton}"
                     ui:FluentRelativePanel.Below="{x:Reference titleLabel}" />
    <ui:FluentButton x:Name="cancelButton" Content="Cancel"
                     ui:FluentRelativePanel.RightOf="{x:Reference inputBox}"
                     ui:FluentRelativePanel.Below="{x:Reference titleLabel}" />
    <ui:FluentTextBox x:Name="inputBox"
                      ui:FluentRelativePanel.Below="{x:Reference titleLabel}">
        <ui:FluentRelativePanel.ChildPlacement>
            <ui:FluentRelativePlacement Left="PanelStart" Right="TargetEnd"
                                        Target="{x:Reference okButton}" Top="None"
                                        Bottom="TargetStart" BottomTarget="{x:Reference okButton}" />
        </ui:FluentRelativePanel.ChildPlacement>
    </ui:FluentTextBox>
    <ui:FluentLabel x:Name="titleLabel" Text="Name:"
                    ui:FluentRelativePanel.CenterHorizontal="True" />
</ui:FluentRelativePanel>
```

The text box above demonstrates ChildPlacement's whole-object override (the shortcut attached properties no longer apply); the usual shortcut-only form looks like this:

```xml
<ui:FluentRelativePanel Margin="0,0,0,12">
    <ui:FluentButton x:Name="save" Content="Save" Margin="0,0,8,0"
                     ui:FluentRelativePanel.AlignRightWith="{x:Reference close}" />
    <ui:FluentButton x:Name="close" Content="Close"
                     ui:FluentRelativePanel.CenterVertical="True" />
    <ui:FluentTextBox ui:FluentRelativePanel.LeftOf="{x:Reference save}"
                      ui:FluentRelativePanel.CenterVertical="True" />
</ui:FluentRelativePanel>
```

## FluentCirclePanel

A circular panel: it arranges children around a circle, with each child keeping its own size while the panel only decides where on the ring it lands (polar placement); it corresponds to the blueprint `FluentCirclePanel` and suits dial pads, tool rings and avatars arranged around a center. It derives from `FluentLayoutPanel`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Radius | double | 0 | Ring radius (DIP); 0 derives the ring by taking half the panel's short side and yielding half of the largest child. With no constraint it degrades to one child radius; NaN, negative values and positive infinity all become 0 (coercion callback). |
| StartAngle | double | -90 | Angle of the first child, in degrees, clockwise positive from the 3 o'clock direction; the default -90 starts straight above. |
| AngleStep | double | 0 | Angle between adjacent children, in degrees; 0 divides the whole circle evenly among the children (with a single child the step is 0); NaN, negative values and positive infinity all become 0 (coercion callback). |
| ItemSize | Size | 0,0 | Size forced on every child; it only applies when both components are above 0, otherwise children keep their own size (margins included); NaN and negative components clamp to 0. |
| Center | Point | computed | Read-only (Browsable(false)): the ring center (the content-area center); degrades to the content-area origin before layout has run. |
| Padding / CornerRadius / Background | — | 0 / 0 / null | Inherited from FluentLayoutPanel / Panel, with the base-class semantics. |

### Examples

```xml
<ui:FluentCirclePanel Width="220" Height="220" Radius="86">
    <ui:FluentIconButton Icon="Add24" />
    <ui:FluentIconButton Icon="Edit24" />
    <ui:FluentIconButton Icon="Delete24" />
    <ui:FluentIconButton Icon="Refresh24" />
    <ui:FluentIconButton Icon="Settings24" />
</ui:FluentCirclePanel>
```

### Notes

- Placement algorithm: child center = ring center + (Radius × cos/sin(StartAngle + AngleStep × i)), with the child aligned to the point on the ring by its center.
- Difference from the blueprint: the blueprint never reports a bounding box, while this panel reports a finite desired size of ring radius × 2 + the largest child, converging to the constraint under a finite one, so it does not run away inside a StackPanel or another host.

## FluentHoneycombPanel

A honeycomb panel: children interlock like a beeswax nest inside hexagonal cells, which a plain grid cannot achieve; it corresponds to the blueprint `FluentHoneycombPanel` and derives from `FluentLayoutPanel`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Columns | int | 0 | Number of horizontal columns; 0 fits as many as the available width allows (with unlimited width, the integer part of √child count); negative values clamp to 0. |
| Rows | int | 0 | Number of vertical rows; 0 derives automatically from the available height; with Rows but no Columns the column count is back-computed as ceil(items / Rows). |
| CellSize | Size | 0,0 | Cell size; when empty (no long side given) it takes the largest child (floor 24); when only one side is given the other is derived from FlatRatio (≈0.866 = √3/2), and a mismatched ratio simply stretches the cell. |
| Gap | double | 4 (FluentLayoutPanel.DefaultCellGap) | Gap kept between adjacent cells (DIP); NaN, negative values and positive infinity all become 0 (coercion callback). |
| Orientation | FluentHoneycombOrientation | Horizontal | Stagger direction: Horizontal lays out by column with flat-top hexagons and every other column dropped half a cell; Vertical lays out by row with pointy-top hexagons and every other row inset half a cell. |
| ClipChildren | bool | false | Whether each child is clipped to its own hexagonal cell (UIElement.Clip geometry clipping, matching the blueprint's Control.Region); when off children stay rectangular. |
| Padding / CornerRadius / Background | — | 0 / 0 / null | Inherited from FluentLayoutPanel / Panel. |

### Examples

```xml
<ui:FluentHoneycombPanel Width="360" Height="240"
                         CellSize="88,76" ClipChildren="True">
    <Image Source="Assets/a.png" Stretch="UniformToFill" />
    <Image Source="Assets/b.png" Stretch="UniformToFill" />
    <Image Source="Assets/c.png" Stretch="UniformToFill" />
    <Image Source="Assets/d.png" Stretch="UniformToFill" />
    <Image Source="Assets/e.png" Stretch="UniformToFill" />
    <Image Source="Assets/f.png" Stretch="UniformToFill" />
</ui:FluentHoneycombPanel>
```

### Notes

- Layout rule: the meshing axis is filled one whole column (Horizontal) or row (Vertical) before switching tracks, and past the requested rows/columns the honeycomb simply keeps growing; Measure reports the finite bounding box of the laid-out cells — wrap a FluentScrollViewer outside for scrolling.
- The clipping geometry is drawn around the child's own origin and depends only on the cell size, so it is reused whenever the cell size is unchanged; turning ClipChildren off, or the child leaving Children, drops the clip automatically.

## FluentWaterfallPanel

A waterfall (masonry) panel: children keep their own heights and always land on the shortest track, so a flow of unevenly tall cards still packs without holes; it corresponds to the blueprint `FluentWaterfallPanel` and derives from `FluentLayoutPanel`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Columns | int | 2 | Number of parallel tracks (columns when Vertical, rows when Horizontal); below 1 clamps to 1 and above MaxColumns = 1024 clamps to that cap (coercion callback, so the per-track arrays cannot exhaust memory). |
| Gap | double | 6 (DefaultSpacing) | Gap between adjacent children and between adjacent tracks (DIP); NaN, negative values and positive infinity all become 0 (coercion callback). |
| Orientation | FluentWaterfallOrientation | Vertical | Growth direction: Vertical fixes the column count and grows downward, Horizontal fixes the row count and grows rightward. |
| Padding / CornerRadius / Background | — | 0 / 0 / null | Inherited from FluentLayoutPanel / Panel. |

### Examples

```xml
<ui:FluentScrollViewer VerticalScrollBarVisibility="Auto" Height="480">
    <ui:FluentWaterfallPanel Columns="3" Gap="12">
        <ui:FluentCard Margin="0" />
        <ui:FluentCard Margin="0" />
        <ui:FluentCard Margin="0" />
        <ui:FluentCard Margin="0" />
    </ui:FluentWaterfallPanel>
</ui:FluentScrollViewer>
```

### Measurement behavior

- Along the growth axis the desired size may exceed the incoming constraint (this is exactly what produces scrolling); across it the panel stays inside the constraint — therefore the panel must be placed inside a FluentScrollViewer with the scroll bar of that direction enabled, the biggest usage difference from the blueprint (AutoScrollMinSize).
- In vertical mode children are measured for height against the track width (so wrapping text yields its real height); across the track every child fills it, and a narrower child sets its own alignment. Track thickness is (span − gaps) / track count, falling back to the largest cross size reported by the children when the host gives no constraint.
- During Arrange, child lengths are re-measured only when the track thickness moved more than 0.5 DIP since the last measure, avoiding pointless re-measurement.

## FluentUniformGrid

A uniform cell panel: children fill equally sized cells in a fixed row × column arrangement; it corresponds to the blueprint `FluentUniformGrid` and derives from `FluentLayoutPanel`. Differences from the native WPF `UniformGrid`:

- Adds `Gap` between cells (the native panel leaves none), `Padding`, and a rounded `CornerRadius` surface (neither of the last two exists natively).
- `HideOverflowCells`: children beyond rows × columns are collapsed (the blueprint's Controls[i].Visible = false), while the native panel appends another row and squashes the content.
- Row/column derivation follows the blueprint rule rather than the native one: `Columns` defaults to 1 (native 0 = automatic), and the logic for "only Rows set" as well as for "both left at their defaults" differs from native.
- The native FirstColumn / FirstRow start offsets do not exist in the blueprint, and this panel does not offer them either.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Rows | int | 0 | Row count; 0 derives it from Columns and the child count; negative values clamp to 0. |
| Columns | int | 1 | Column count, at least 1 (coercion callback). |
| Gap | double | 6 (DefaultSpacing) | Horizontal/vertical gap between cells (DIP); NaN, negative values and positive infinity all become 0, while a finite large value is preserved (coercion callback). |
| HideOverflowCells | bool | true | Whether children beyond rows × columns are collapsed; when off extra cells keep being added. Collapsing only touches the items folded away by this panel and never overrides a user-set Collapsed. |
| Padding / CornerRadius / Background | — | 0 / 0 / null | Inherited from FluentLayoutPanel / Panel. |

### Examples

```xml
<ui:FluentUniformGrid Rows="2" Columns="3" Gap="8" Margin="0,0,0,12">
    <ui:FluentCard><ui:FluentLabel Text="One" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="Two" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="Three" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="Four" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="Five" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="Six" /></ui:FluentCard>
</ui:FluentUniformGrid>
```

### Notes

- Row/column derivation follows the blueprint's OnLayout point by point: columns given → rows are derived, rows given → columns are derived, and with both left at their defaults (Rows=0 / Columns=1) every item gets a row of its own.
- Cell size is the available area divided evenly in Measure and the final size divided evenly in Arrange; with no host constraint at all it falls back to the largest child size measured in Measure, never handing infinity to a child. Inside an infinite-axis host such as StackPanel the desired size falls back to largest child × rows × columns, never infinity.

## FluentWrapPanel

A Fluent wrap panel: items lay out left to right in one row and wrap to the next when it is full; it corresponds to the blueprint `FluentWrapPanel` and derives from `FluentLayoutPanel`. Differences from the native WPF `WrapPanel` (native behaviors such as the identically named Orientation and wrapping at natural content size are preserved):

- `ItemSpacing` / `RowSpacing`: gaps between items and between rows. The native WrapPanel can only fake spacing by putting a Margin on every child, and the last item's right margin counts toward the width; this panel adds a gap only between two items and leaves none at the end of a row.
- `UniformCells`: normalizes every item to a single size (the largest child) before laying out; there is no such switch natively.
- Inherits `Padding` and `CornerRadius`: the native panel neither honors inner padding nor draws a rounded corner.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Orientation | Orientation | Horizontal | Layout direction: wrapping row by row horizontally, column by column vertically; semantics match the native WrapPanel.Orientation (note this is the panel's own property, unrelated to the identically named native one). |
| ItemSpacing | double | 6 (DefaultSpacing) | Gap between two neighbouring items within the same row (or same column when vertical) (DIP); NaN, negative values and positive infinity all become 0 (coercion callback). |
| RowSpacing | double | 6 | Gap between adjacent rows (columns when vertical); clamped exactly like ItemSpacing. |
| UniformCells | bool | false | Whether all items are normalized to one size before layout; when off each item occupies its own size, exactly as natively. |
| Padding / CornerRadius / Background | — | 0 / 0 / null | Inherited from FluentLayoutPanel / Panel. |

### Examples

```xml
<ui:FluentWrapPanel ItemSpacing="8" RowSpacing="8" Margin="0,0,0,12">
    <ui:FluentButton Content="Tag 1" />
    <ui:FluentButton Content="Tag 2" />
    <ui:FluentButton Content="Tag 3" />
    <ui:FluentButton Content="Tag 4" />
</ui:FluentWrapPanel>
```

### Notes

- A single item wider than the row takes the row alone and is allowed to overflow (as natively); a collapsed child whose DesiredSize is 0 neither occupies space nor produces spacing.
- The blueprint's FlowDirection reverse layout becomes FrameworkElement.FlowDirection in WPF (the layout system mirrors the whole subtree); AutoScroll has no counterpart — wrap a FluentScrollViewer outside; the background is transparent by default so the host surface shows through, and you assign a token brush (e.g. Background="{DynamicResource SolidBackgroundFillBaseBrush}") when a fill is wanted.

## FluentLayoutPanel

The common base class of the Fluent layout panels (abstract, `ToolboxItem(false)`, not instantiable): `FluentWrapPanel`, `FluentUniformGrid`, `FluentElementGroup`, `FluentFlexPanel`, `FluentRelativePanel`, `FluentCirclePanel`, `FluentHoneycombPanel` and `FluentWaterfallPanel` all derive from it directly or indirectly. It gathers, in one layer, the three things every blueprint panel repeats: Padding (WPF's Panel has no such property, so a dependency property of the same name is added here), the CornerRadius rounded surface (above 0 the base class takes over background painting and clips children to the rounded outline), and theme following (automatic redraw on a theme switch).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Padding | Thickness | 0,0,0,0 (note: FluentElementGroup overrides the metadata default to 6) | Inset of the content area (DIP), semantically equal to WinForms Control.Padding; AffectsMeasure; per component NaN and negative values become 0 and anything larger clamps to MaxPadding = 4096 (coercion callback). |
| CornerRadius | CornerRadius | 0,0,0,0 | Surface corner radius; at 0 the background is left to Panel.Background as a plain fill, above 0 a rounded background is drawn from the smallest of the four corners (converged to half the short side) and children are clipped; AffectsRender. |
| Background | Brush | null (inherited from Panel) | Panel background. |
| Children | UIElementCollection | empty | Child collection (inherited from Panel). |

Constants: DefaultSpacing = 6 (the blueprint panels' default item spacing), DefaultCellGap = 4 (the honeycomb panel's default cell gap), MaxPadding = 4096 (the cap for one padding side).

### Consistent trade-offs against the blueprint

- The blueprint's AutoScroll / AutoScrollMinSize are uniformly replaced by reporting a finite desired size plus wrapping a FluentScrollViewer outside.
- The blueprint's RightToLeft / FlowDirection map to WPF's FrameworkElement.FlowDirection.
- Spacing-style properties clamp dirty values through built-in Coerce callbacks: NaN, negatives and positive infinity all collapse to 0, so the panel still measures a finite size when XAML is wrong or a binding supplies a dirty value.

## FluentArc

An arc: it draws a round-capped ring segment within its own bounds, commonly used for gauges, ring-progress tracks and decoration; it corresponds to the blueprint `FluentArc` defined in FluentMisc.cs (custom-drawn with GDI+ DrawArc), and the WPF version derives from `Control` while keeping the GDI+ angle convention — 0 degrees points at 3 o'clock and clockwise is positive.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| StartAngle | double | 0 | Start angle (degrees); 0 points at 3 o'clock, clockwise positive. |
| EndAngle | double | 270 | End angle (degrees); equal to the start angle (a sweep under 0.01 degrees) draws nothing. |
| Thickness | double | 4 | Arc stroke width (DIP); NaN or below 0.5 (MinimumThickness) is treated as 0.5 (coercion callback); it also determines how far the ring's outer rectangle is inset. |
| ArcColor | Color | Colors.Transparent | Arc color; keeping Transparent means "unspecified" and falls back to the theme accent color SystemAccentColorPrimary when drawing (matching the blueprint's Color.Empty). |
| Width / Height | double | NaN (requests DefaultSize = 48 when unlimited) | Inherited from FrameworkElement; laid out to the constraint when the host gives a finite one. |

### Examples

```xml
<StackPanel Orientation="Horizontal">
    <ui:FluentArc Width="64" Height="64" Thickness="6" />
    <ui:FluentArc Width="64" Height="64" Thickness="6"
                  StartAngle="0" EndAngle="135" ArcColor="#FFB900"
                  Margin="16,0,0,0" />
</StackPanel>
```

### Notes

- Both ends are round (the Pen's StartLineCap / EndLineCap are both Round); a sweep above 180 degrees automatically takes the larger arc, and the direction follows the sign of the sweep.
- A sweep of 360 degrees or more degrades into a full ring (an ellipse is drawn directly, avoiding the degenerate case where the arc's start and end coincide).
- While the color stays Transparent it follows the theme accent color and redraws automatically on a theme change; the default fixed size is the blueprint's 48×48.
