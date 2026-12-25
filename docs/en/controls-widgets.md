# Controls · Widgets and presentation

> Language: English | [简体中文](../controls-widgets.md) <!--lang-->

This chapter covers the icon system of WpfUi.Common and fourteen presentation / widget controls: the icon system consists of the abstract base class `IconElement` with four renderers (`FluentIcon`, `SymbolIcon`, `FontIcon`, `ImageIcon`), the `SymbolExtensions` helper class, the `IconElementTypeConverter` type converter, and three markup extensions in `WpfUi.Common.Markup`; the presentation and container controls are `FluentCodeBlock`, `FluentScrollBar`, `FluentScrollViewer`, `FluentCarousel` (with `FluentCarouselItem`), `FluentTransitioningContentControl`, `FluentCoverView` (with `FluentCoverItem`), `FluentCoverFlow`, `FluentGifImage`, `FluentCompareSlider`, `FluentPreviewSlider`, `FluentRatingControl`, `FluentThumbRate`, `FluentSparkline`; the system tray control is `FluentNotifyIcon`. All of them live in the namespace `WpfUi.Common.Controls` (the markup extensions in `WpfUi.Common.Markup`); apart from `FluentSparkline` — which the blueprint has no counterpart for and is a library addition — the rest map one-to-one onto the identically named controls of the blueprint WinformUi.

The content transition control does not participate in focus either: `FluentTransitioningContentControl` has `Focusable` and `IsTabStop` set to false, so Tab lands on the controls inside the switching content (see the FluentCard notes in `controls-layouts.md` for the same rule).

XAML samples use the library XML namespace (four CLR namespaces — `WpfUi.Common.Controls`, `WpfUi.Common.Theming`, `WpfUi.Common.Markup`, `WpfUi.Common.Converters` — are mapped to it through `XmlnsDefinition` in `Properties/AssemblyInfo.cs`):

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

Style integration only requires merging `Themes/Controls.xaml` in `App.xaml` (the implicit styles for the controls of this chapter are spread across `FluentInput.xaml`, `FluentScroll.xaml`, `FluentCarousel.xaml`, `FluentMedia.xaml`, `FluentCover.xaml`, `FluentChoice.xaml`, `FluentClock.xaml`; `FluentSparkline` and `FluentCodeBlock` have no style of their own and are pure `OnRender` custom-drawn), or relying on the automatic loading of `Themes/Generic.xaml`:

```xml
<ui:ThemesDictionary Theme="Light" />
<ui:ControlsDictionary />
```

Every control in this chapter that draws in `OnRender` wraps its whole paint pass in `FluentPainting.ClipToSelf`, so ink stays inside the control's own rectangle. The wrap is not defensive noise: the blueprint's GDI+ `Graphics` is clipped to the client area by construction, which is why a half-row below the baseline or an edge-straddling handle is simply invisible in WinForms, whereas WPF keeps `ClipToBounds=false` on `FrameworkElement` and the same arithmetic paints over sibling controls. The clip is to the control box only, never to a sub-rectangle — deliberate insets and overshoot such as focus rings keep their blueprint geometry.


---

# 1. The icon system

## IconElement

The abstract base class of every icon element, derived from the WPF `Decorator`: it hosts one visual child (a glyph `TextBlock` or an `Image`), takes no part in hit testing or focus itself, and lets `Foreground` flow down from the host control through property inheritance.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Foreground | Brush | Brushes.Black (`FrameworkPropertyMetadataOptions.Inherits`) | Icon tint. Declared with `TextElement.ForegroundProperty.AddOwner` and inheritance, so in practice it picks up the text color of the host control; on change, measurement is explicitly invalidated. |

### Static members / constants

| Member | Signature | Description |
| --- | --- | --- |
| ForegroundProperty | `DependencyProperty` | Dependency property identifier of the property above. |
| CoerceIcon | `static object CoerceIcon(DependencyObject d, object baseValue)` | Normalizes any icon source into an icon element; used as the property-coercion callback of the `Icon` dependency property (registered as type `object`) of the individual controls. |
| Implicit conversions | `implicit operator IconElement(SymbolRegular)` / `implicit operator IconElement(SymbolFilled)` | Let `button.Icon = SymbolRegular.Home24` compile as-is; `Empty` converts to `null`. |
| CreateCore | `protected abstract UIElement CreateCore()` | Derived classes create the child element that actually renders. |
| Core | `protected UIElement Core` | Strongly typed view over `Decorator.Child`. |

Normalization rules of `CoerceIcon` (source `Controls/IconElement/IconElement.cs`):

| Incoming value | Result |
| --- | --- |
| `null` | `null` |
| `IconElement` | Returned unchanged |
| `SymbolRegular` | `Empty` → `null`; otherwise `new SymbolIcon(regular)` |
| `SymbolFilled` | `Empty` → `null`; otherwise `new SymbolIcon(filled)` |
| `string` | Handed to `IconElementTypeConverter.FromString` (enum member name or single-character glyph) |
| `ImageSource` | `new ImageIcon { Source = image }` |
| Any other type | `null` |

### Examples

```xml
<!-- The icon slot accepts a symbol name string directly; IconElement.CoerceIcon normalizes it -->
<ui:FluentButton Content="Send" Icon="Send24" />
```

```csharp
IconElement sendIcon = SymbolRegular.Send24;      // implicit conversion
IconElement searchIcon = new SymbolIcon(SymbolRegular.Search24);
```

### Notes

- The static constructor overrides the metadata of `FocusableProperty` and `KeyboardNavigation.IsTabStopProperty` to `false`, and the constructor sets `IsHitTestVisible` to `false`: an icon never takes part in focus, Tab navigation or hit testing, all events are left to the host control.
- The class carries `[TypeConverter(typeof(IconElementTypeConverter))]`, so any property whose CLR type is `IconElement` can be given a plain string in XAML.

## FluentIcon

An icon renderer whose property surface matches the blueprint `WinformUi.Controls.FluentIcon`: four sources (image / filled symbol / regular symbol / glyph) are written on one element and rendered by priority.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Symbol | SymbolRegular | SymbolRegular.Empty | Regular (linear) Fluent symbol. |
| FilledSymbol | SymbolFilled | SymbolFilled.Empty | Filled Fluent symbol, takes priority over `Symbol`. |
| Glyph | string | string.Empty | Glyph character from any icon font, lowest priority; the setter normalizes `null` to an empty string. |
| Source | ImageSource | null | Image source, highest priority. |
| GlyphFontFamily | FontFamily | null | Custom font family used by the glyph; when unspecified the embedded Fluent font is picked per source (symbols) or `UiSystemIconFontFamily` (custom glyphs). |

Rendering priority: `Source` > `FilledSymbol` > `Symbol` > `Glyph`; when all four are empty both the text and the image are collapsed and nothing but blank space remains.

### Constants

| Constant | Type | Value | Description |
| --- | --- | --- | --- |
| SymbolProperty / FilledSymbolProperty / GlyphProperty / SourceProperty / GlyphFontFamilyProperty | DependencyProperty | — | Dependency property identifiers of the five properties above; the change callback of the first four is `OnVisualSourceChanged`. |

### Examples

```xml
<ui:FluentIcon Symbol="WifiWarning24" Width="20" Height="20" />
<ui:FluentIcon FilledSymbol="Home24" Foreground="{DynamicResource SystemFillSuccessBrush}" />
<ui:FluentIcon Glyph="&#xE713;" GlyphFontFamily="Segoe MDL2 Assets" Width="16" Height="16" />
<ui:FluentIcon Source="/Assets/logo.png" Width="48" Height="48" />
```

```csharp
FluentIcon icon = new FluentIcon();
icon.Symbol = SymbolRegular.Search24;
icon.Width = 20d;
icon.Height = 20d;
```

### Notes

- There is no `Size` property: in WPF use `Width` / `Height` (or `FontSize`, see `FontIcon`) to control the size; `Width` / `Height` are native properties inherited from `FrameworkElement`.
- Internally a `Grid` overlays a centered `TextBlock` and an `Image` with `Stretch.Uniform`; the `Style` of both is explicitly set to `null` so host implicit styles cannot reach them.
- The glyph font size comes from the dynamic resource `DefaultIconFontSize` (`FluentTypography.DefaultIconFontSize` = 16 DIP), and the font family is pointed at `FluentSystemIconsRegular` / `FluentSystemIconsFilled` through `SetResourceReference`, so it still resolves after a theme switch (dictionary rebuild).

## SymbolIcon

Fluent System Icons symbol icon: given a `SymbolRegular` / `SymbolFilled` member it fetches the glyph and switches to the embedded font of the matching weight (no system font installation needed). Derived from `FontIcon`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Symbol | SymbolRegular | SymbolRegular.Empty | Regular symbol; mutually exclusive with `FilledSymbol`, whichever is set last wins. |
| Filled | bool | false | Whether to use the filled weight of the same family; when true the `Symbol` name is translated to the filled symbol to fetch its glyph. |
| FilledSymbol | SymbolFilled | SymbolFilled.Empty | Filled symbol (CLR property backed by the field `_filledSymbol`, not a dependency property). Assigning it is equivalent to switching the same-named regular symbol to the filled weight; it also sets `Filled` to true and replaces `Symbol` with the same-named regular member. |

Inherited from `FontIcon`: `Glyph`, `FontFamily`, `FontSize`, `FontStyle`, `FontWeight`, and from `IconElement`: `Foreground` — all usable. `Glyph` is written by the internal `ApplyGlyph` (through `SetCurrentValue`, which does not break external bindings).

### Constructors

| Signature | Description |
| --- | --- |
| `SymbolIcon()` | Empty icon, font family pointed at the embedded regular font. |
| `SymbolIcon(SymbolRegular symbol, double fontSize = 16.0, bool filled = false)` | Builds an icon from a regular symbol (optionally filled). |
| `SymbolIcon(SymbolFilled filledSymbol, double fontSize = 16.0)` | Builds an icon from a filled symbol. |

### Static members

| Member | Description |
| --- | --- |
| SymbolProperty / FilledProperty | Dependency property identifiers of the two properties. |
| `implicit operator SymbolIcon(SymbolRegular)` / `implicit operator SymbolIcon(SymbolFilled)` | Implicit conversions from the enums to the icon element. |

### Examples

```xml
<ui:SymbolIcon Symbol="Apps24" Filled="True" FontSize="20" />
<ui:SymbolIcon Symbol="Settings24" />
```

```csharp
SymbolIcon settings = new SymbolIcon(SymbolRegular.Settings24);
SymbolIcon settingsFilled = new SymbolIcon(SymbolFilled.Settings24);
```

### Notes

- The Regular and Filled enums have exactly the same member names but different code points; cross lookup goes through the internal `SymbolMapping`, which builds a name dictionary (`ToFilled` / `ToRegular`) and returns `Empty` when nothing matches — never a numeric cast.
- When no filled member of the same name exists the glyph is an empty string (the icon slot renders no visible content).

## FontIcon

An icon rendered from a glyph; internally a single centered `TextBlock`. Font, size and color all travel through WPF property inheritance, so a host control setting `Foreground` / `FontSize` affects the icon automatically.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Glyph | string | string.Empty | Glyph character to render (may come from any icon font). |
| FontFamily | FontFamily | "Segoe Fluent Icons, Segoe MDL2 Assets" (`Inherits`) | Font family of the glyph. |
| FontSize | double | 16.0 (`Inherits`; the constructor re-points it at the dynamic resource `DefaultIconFontSize`) | Glyph font size (DIP). |
| FontStyle | FontStyle | FontStyles.Normal (`Inherits`) | Glyph style. |
| FontWeight | FontWeight | FontWeights.Normal (`Inherits`) | Glyph weight. |

### Constructors / constants

| Member | Description |
| --- | --- |
| `FontIcon()` | Empty glyph. |
| `FontIcon(string glyph)` | Glyph given directly; `null` normalized to an empty string. |
| GlyphProperty / FontFamilyProperty / FontSizeProperty / FontStyleProperty / FontWeightProperty | Dependency property identifiers of the five properties (the last four obtained via `AddOwner` from the matching `TextElement` properties). |

### Examples

```xml
<ui:FontIcon Glyph="&#xE700;" FontSize="18" />
<ui:FontIcon Glyph="&#x2764;" FontFamily="Segoe UI Emoji" Foreground="{DynamicResource SystemFillCriticalBrush}" />
```

### Notes

- The inner `TextBlock` is fixed to centered, no wrapping, `LineStackingStrategy.BlockLineHeight`, `Focusable=false`, `Style=null`, so the icon stays pure decoration inside any host.
- `OnGlyphChanged` mirrors the value into the inner `TextBlock.Text`, so `Glyph` can be bound directly.

## ImageIcon

An icon rendered from an `ImageSource`: scaled uniformly (`Stretch.Uniform`) and centered, supporting bitmaps and vectors (`DrawingImage`).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Source | ImageSource | null | Bitmap / vector image source. |

### Constants

| Member | Description |
| --- | --- |
| SourceProperty | Dependency property identifier of the property above. |

### Examples

```xml
<ui:ImageIcon Source="/Assets/logo.png" Width="32" Height="32" />
```

```csharp
ImageIcon logo = new ImageIcon();
logo.Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png"));
```

### Notes

- The image lifecycle belongs to WPF, callers do not release anything; the `Image` child is likewise given `Style = null` so host implicit styles cannot rewrite it.

## FluentPictureBox

An image with rounded clipping and a themed stroke: derived from the stock `Image` (source file `Controls/Basic/FluentPictureBox.cs`), mirroring the blueprint control of the same name (which derives from the WinForms `PictureBox`). `Stretch` defaults to `Uniform`, equivalent to the blueprint's `PictureBoxSizeMode.Zoom`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Source | ImageSource | null | Bitmap / vector image source (inherited from `Image`, and the default property). |
| CornerRadius | int | 0 | Corner radius in whole DIP. 0 means neither clipped nor stroked; negative values are clamped to 0 by a coercion callback, so reads always return a legal radius. |

Members inherited from `Image` / `FrameworkElement` (`Width`, `Height`, `Stretch`, `Opacity` and so on) keep working; this control does not redeclare them.

### Constants

| Member | Description |
| --- | --- |
| CornerRadiusProperty | Dependency property identifier of the corner radius property above. |

### Examples

```xml
<ui:FluentPictureBox Source="{StaticResource CoverImage}"
                     Width="110" Height="66"
                     CornerRadius="12" />
<ui:FluentPictureBox Source="{StaticResource Avatar}"
                     Width="66" Height="66"
                     CornerRadius="33" />
```

```csharp
FluentPictureBox box = new FluentPictureBox();
box.Source = new BitmapImage(new Uri("pack://application:,,,/Assets/cover.png"));
box.CornerRadius = 12;
```

### Notes

- The clip geometry is produced at the end of `ArrangeOverride` from the arranged size, so changing `Width` / `Height` or having the parent re-arrange re-clips automatically with no manual refresh.
- The stroke is drawn in `OnRender` as a rounded rectangle with the 1px `FluentPalette.DividerStrokeDefaultBrush` (inset by 0.5px to sit on the pixel grid) and is repainted when the theme changes; nothing is drawn when `CornerRadius` is 0.
- When the radius exceeds half of the short side, WPF's `RectangleGeometry` scales the radii down proportionally, so on a square any radius of at least half the edge yields a circle - no clamping needed in user code.
- With no `ImageSource` it is an empty placeholder of the declared size and does not throw, matching `Image`.

## SymbolExtensions and the two symbol enums

`SymbolExtensions` (`Controls/IconElement/SymbolExtensions.cs`) is the static helper between the symbol enums and their glyphs / names.

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| GetGlyph | `static char GetGlyph(this SymbolRegular)` / `static char GetGlyph(this SymbolFilled)` | Gets the glyph character; code points `<= 0` return `char.MinValue`. This is the entry point for "get the glyph", the library has no `ToGlyph()`. |
| GetString | `static string GetString(this SymbolRegular)` / `static string GetString(this SymbolFilled)` | Gets a string directly assignable to `Text` / `Glyph` (`char.ConvertFromUtf32`); code points `<= 0` return an empty string. |
| Swap | `static SymbolFilled Swap(this SymbolRegular)` / `static SymbolRegular Swap(this SymbolFilled)` | Switches to the other weight of the same name; returns `Empty` when no member of the same name exists. |
| TryParse | `static bool TryParse(string name, out SymbolRegular symbol)` | Looks up a regular symbol by name: insensitive to case and to non-alphanumeric characters such as underscores (the internal `Normalize` keeps alphanumerics only and uppercases them); returns `false` with `symbol` set to `Empty` when nothing matches. |

### Enum member counts

| Enum | File | Member count | Description |
| --- | --- | --- | --- |
| SymbolRegular | `Controls/SymbolRegular.cs` | 9235 | Fluent System Icons v.1.1.316 regular weight, including the leading `Empty = 0x0`, one `name = 0xcodepoint` per line. |
| SymbolFilled | `Controls/SymbolFilled.cs` | 9235 | Filled-weight enum of the same size, also containing `Empty = 0x0`. |

The two enums share every member name (`WifiWarning24` exists on both sides, with different code points); they differ only in weight, which is why a string form cannot express the weight (see `IconElementTypeConverter`).

### Examples

```csharp
char glyph = SymbolRegular.Play20.GetGlyph();
string text = SymbolRegular.Play20.GetString();
SymbolFilled filled = SymbolRegular.Play20.Swap();
SymbolRegular parsed;
bool ok = SymbolExtensions.TryParse("wifi_warning_24", out parsed);
```

## IconElementTypeConverter

A sealed `TypeConverter` normalizing strings into icon elements, registered on `IconElement`, so XAML attributes may be written as plain strings.

### Parsing rules

| Input | Result |
| --- | --- |
| Blank string | `null` (no icon) |
| `SymbolRegular` member name (case insensitive) | `new SymbolIcon(symbol)` |
| A single character | `new FontIcon { Glyph = that character }` |
| Any other string | `FromString` returns `null`; when reached as a XAML attribute through `ConvertFrom` a `NotSupportedException` is thrown, saying the value is "neither a member name of SymbolRegular nor a single glyph character" |

### Examples

```xml
<ui:FluentButton Content="Play" Icon="Play20" />
<ui:FluentButton Content="Filled" Icon="{ui:SymbolIcon Play20, Filled=True}" />
```

### Notes

- The internal `FromString` returns null instead of throwing: exceptions raised inside a property-coercion callback are swallowed by WPF and leave a far more confusing error, so the exception is kept on the explicit `ConvertFrom` path only.
- For the filled weight use the element form (`<ui:SymbolIcon Filled="True" />`) or assign a `SymbolFilled` in code.

## Markup extensions (WpfUi.Common.Markup)

`Markup/IconExtensions.cs` provides three `MarkupExtension` classes usable under the same `ui:` prefix as the controls (`AssemblyInfo.cs` maps `WpfUi.Common.Markup` into `http://schemas.wpfui-common/2026/xaml`).

| Extension | ContentProperty | Return type | Settable properties |
| --- | --- | --- | --- |
| `SymbolIconExtension` | Symbol | SymbolIcon | `Symbol` (`SymbolRegular`), `Filled` (bool), `FontSize` (default 16.0), `Foreground` (Brush, not overridden when null) |
| `FontIconExtension` | Glyph | FontIcon | `Glyph` (string, null normalized to empty), `FontFamily`, `FontSize` (default `double.NaN`, i.e. keep the inherited value), `Foreground` |
| `ImageIconExtension` | Source | ImageIcon | `Source` (`ImageSource`) |

All three offer a parameterless constructor plus one constructor taking the content property as its only argument (so positional markup notation works).

### Examples

```xml
<ui:FluentButton Content="Home" Icon="{ui:SymbolIcon Home24}" />
<ui:FluentButton Content="Home (filled)" Icon="{ui:SymbolIcon Home24, Filled=True}" />
<ui:FluentButton Content="Sync" Icon="{ui:FontIcon Glyph=&#xE895;, FontSize=18}" />
<ui:FluentButton Content="Project" Icon="{ui:ImageIcon /Assets/logo.png}" />
```

```csharp
FluentButton open = new FluentButton();
open.Icon = new SymbolIcon(SymbolRegular.Open24);
```

### Notes

- `SymbolIconExtension` calls `new SymbolIcon(Symbol, FontSize, Filled)`; with `Filled=true` but no filled member of the same name the result is an empty icon (consistent with the `SymbolMapping` fallback).
- The `FontSize` default of `FontIconExtension` is `double.NaN`, so the value is pushed to the icon only when assigned explicitly, otherwise the property-inheritance chain applies.

---

# 2. Presentation and containers

## FluentCodeBlock

A read-only, selectable, theme-following code display block: derived from `FluentRichTextBox`, it colorizes XAML and C# with regular expressions and can copy the source with one click. Matches the identically named control of the blueprint `WinformUi`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Code | string | string.Empty | The source to display; assigning re-highlights it. The `DefaultProperty` of the class. |
| CodeLanguage | SyntaxLanguage | SyntaxLanguage.Autodetect | Language used for highlighting. |
| Text | string (override) | Reads and writes are routed to `Code` | Keeps the same meaning as `Text` on the blueprint; the setter normalizes `null` to an empty string. `[Browsable(false)]`. |

Inherited from `RichTextBox` / `FluentRichTextBox`: `IsReadOnly`, `Document`, `FontFamily`, `FontSize`, `CornerRadius`, `PlaceholderText`, `IsTextSelectionEnabled` and friends remain usable. The constructor forces `IsReadOnly` to `true`, sets both scroll bars to `Auto`, `FontFamily` to `CodeFamily` and `FontSize` to `13.333`.

### Enums / methods

| Member | Description |
| --- | --- |
| `SyntaxLanguage` enum (`Controls/Input/FluentCodeBlock.cs`) | Four values: `Autodetect` (first non-whitespace character `<` means XAML, otherwise C#; empty text is treated as XAML), `Xaml`, `CSharp`, `Plain` (no highlighting). |
| `void CopySourceToClipboard()` | Puts `Code` on the clipboard (does nothing when `Code` is empty), equivalent to the copy button on the blueprint. When another process holds the clipboard (`CLIPBRD_E_CANT_OPEN`) it retries 5 times with a 40 ms backoff and then gives up silently — one copy click must not take the host application down. |
| CodeProperty / CodeLanguageProperty | Dependency property identifiers of the two properties. |

### Examples

```xml
<ui:FluentCodeBlock CodeLanguage="Xaml"
                    Code="&lt;ui:FluentButton Content=&quot;OK&quot; Appearance=&quot;Primary&quot; /&gt;" />
```

```csharp
FluentCodeBlock block = new FluentCodeBlock();
block.CodeLanguage = SyntaxLanguage.CSharp;
block.Code = "int answer = 42;";

FluentButton copy = new FluentButton();
copy.Content = "Copy source";
copy.Click += delegate { block.CopySourceToClipboard(); };
```

### Notes

- Highlighting uses the VS code palette, one color per role for each of the light and dark themes (comments, strings, keywords, tags, attributes, numbers), switching with `ApplicationThemeManager.EffectiveTheme`; brushes are cached per color and `Freeze`d.
- Different from the blueprint, which repaints the RichTextBox selection: here `Code` is the single store and `Document` is rebuilt each time, so there is no window in which text changed but highlighting did not; `\r\n` is normalized to `\n` first.
- `Loaded` subscribes to `ApplicationThemeManager.ThemeChanged` and `Unloaded` unsubscribes, so a theme switch re-highlights automatically.
- The monospaced font family is probed against installed fonts in the order `Fira Code` → `Cascadia Code` → `JetBrains Mono` → `Consolas`, falling back to `Courier New` when none exist (cached once per process).

## FluentScrollBar

Fluent scroll bar: derived from the native `ScrollBar`. The style gives a 14 DIP square track and a 6 DIP thick thumb (8 on hover) with a 24 DIP minimum; when `Dynamic` is true it fades out after a while at rest and fades back in on mouse enter or value change, matching the WinUI auto-hide behavior.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Dynamic | bool | false | Fades out automatically once at rest; reappears and restarts the timer on mouse enter, leave or value change. |
| Timeout | int | 1000 | Idle duration (ms) before fading out; the value handed to the timer is clamped with `Math.Max(1, Timeout)`. |

Inherited from `ScrollBar` / `RangeBase`: `Orientation`, `Value`, `Minimum`, `Maximum`, `ViewportSize` and the rest keep their native semantics.

### Constants / events

| Member | Description |
| --- | --- |
| DynamicProperty / TimeoutProperty | Dependency property identifiers of the two properties. |
| FadeDurationMs | `private const double` = 150 (fade in/out duration, not public). |
| No new events | Uses the inherited routed events `Scroll`, `ValueChanged` and so on. |

### Examples

```xml
<ui:FluentScrollBar Orientation="Vertical"
                    Minimum="0" Maximum="100" Value="25"
                    ViewportSize="40"
                    Dynamic="True" Timeout="1200"
                    ValueChanged="OnBarScrolled" />
```

```csharp
FluentScrollBar bar = new FluentScrollBar();
bar.Orientation = System.Windows.Controls.Orientation.Vertical;
bar.Dynamic = true;
bar.Timeout = 1200;
```

### Notes

- The fade-out is a `DoubleAnimation` over `OpacityProperty` (150 ms, `FillBehavior.HoldEnd`); `FadeOut` is skipped outright while the pointer is still on the track or while the thumb is being dragged.
- While dragging the thumb the pointer may leave the track, so the fade timer is not started. Mouse capture belongs to the `Thumb` inside the template (the native `Track` puts the capture on the thumb), which means the scrollbar's own `IsMouseCaptured` stays false during a drag — so the guard reads an internal dragging flag instead (set on `Thumb.DragStarted`, cleared on `Thumb.DragCompleted`, which also restarts the timer). The `IsMouseCaptured` check kept in `OnMouseLeave` only covers the case where the bar itself holds the capture.
- Template parts of the style: `PART_Track` (typed as this library's `FluentScrollBarTrack`, see the next bullet), `Thumb` (the 24 minimum is only set along the scrolling axis — `MinHeight` vertically, `MinWidth` horizontally, and nothing on the cross axis, because a cross-axis minimum would override the template's `Width=6` / `Height=6` and fatten the thin bar to 24 outside its track), `LineUp` / `LineDown` (`LineLeft` / `LineRight` horizontally), with arrow glyphs `&#xE70E;` / `&#xE70D;` and `&#xE76B;` / `&#xE76C;` respectively; arrows are hidden when disabled.
- `FluentScrollBarTrack` derives from `Track` and adds one step: after the baseline arrangement it clamps the thumb's start position back into `[0, track length − thumb length]` along the axis, using the thumb's **actual** length. The native `Track` computes that start from `track length − logical thumb length`, while `MinHeight` / `MinWidth` only take effect when the final size is clamped — so the position is computed from the unclamped short thumb and the rendered thumb is the minimum-length one. As soon as the content gets long the thumb pushes past the end of the track onto the page arrow buttons; a 120 DIP bar measures a 16 DIP overflow (4 DIP of it outside the scrollbar itself). The custom track keeps the thumb flush with the end of the track and still shows the 24 minimum, which matches the blueprint's order of operations (clamping the length with `Math.Max` first, then computing `travel`). Hosts writing their own template can use this type directly; staying on the native `Track` restores the overflow behaviour.
- The constructor calls `ApplicationThemeManager.EnsureInstalled(this)`; all colors come from token resources.
- The same dictionary also registers an implicit style for the **native `ScrollBar`** (both templates in `Themes/Controls/FluentScroll.xaml` declare the base class `ScrollBar` as their `TargetType`, so one template serves both), which means the bars inside control templates — a multiline `FluentTextBox`, a native `ListBox` / `DataGrid` — get the same thin design (14 track, 6 thumb, 8 on hover) instead of falling back to the classic Win32 arrow bar. `FluentScrollBar` still resolves its own exact-type style, so the fade-out behaviour is untouched. A host that wants the system look back only has to override the `TargetType="ScrollBar"` style in its own `Resources`.

## FluentScrollViewer

Fluent scroll viewer: derived from the native `ScrollViewer`, by default floating thin scroll bars over the content (taking no layout width); setting `IsOverlayScrollBars` to false returns to the classic layout. Scrolling, keyboard and mouse-wheel behavior all stay native.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsOverlayScrollBars | bool | true | Whether the scroll bars float over the content (the template gives the content `Grid.RowSpan` / `ColumnSpan` of 2). |
| CornerRadius | CornerRadius | new CornerRadius(0) | Corner radius of the outer Border. |
| ScrollOffset | double | 0 (same as the read-only `VerticalOffset`) | Named after the blueprint: reading returns `VerticalOffset` and writing calls `ScrollToVerticalOffset` (the blueprint value is an `int`, a WPF offset is a `double`). Assignments are clamped to `[0, ScrollableHeight]`, matching the blueprint's clamping. A plain CLR property (`[Browsable(false)]` plus hidden serialization), not a dependency property; the native names remain the primary usage. |

### Constants / events

| Member | Description |
| --- | --- |
| IsOverlayScrollBarsProperty / CornerRadiusProperty | Dependency property identifiers of the two properties. |
| No new events | Uses the inherited `ScrollChanged` and friends. |

### Examples

```xml
<ui:FluentScrollViewer CornerRadius="8" IsOverlayScrollBars="True">
    <StackPanel>
        <ui:FluentLabel Text="First paragraph" />
        <ui:FluentLabel Text="Second paragraph" />
    </StackPanel>
</ui:FluentScrollViewer>
```

### Notes

- The style sets both `HorizontalScrollBarVisibility` and `VerticalScrollBarVisibility` to `Auto` and `Background` to `Transparent`; the template hosts two `ui:FluentScrollBar` instances (`PART_VerticalScrollBar` / `PART_HorizontalScrollBar`, both with `Dynamic="True"`, one-way bound to `VerticalOffset` / `HorizontalOffset` and `ScrollableHeight` / `ScrollableWidth`).
- In overlay mode (`IsOverlayScrollBars="True"`, the default) the thin bar is drawn on top of the content, and fading only drops `Opacity` to 0 — transparent elements still take part in WPF's hit test, so clicks inside the 14 DIP the bar occupies go to the scrollbar (paging, dragging the thumb) and never reach the content underneath. When content has click targets right up against the edge (narrow custom containers, small inline buttons), set `IsOverlayScrollBars="False"` to move the bar back into its own column.
- The constructor calls `ApplicationThemeManager.EnsureInstalled(this)`.
- The vertical scroll position also has the blueprint-named entry point `ScrollOffset` (an alias over `VerticalOffset` / `ScrollToVerticalOffset`); the native names and `ScrollChanged` remain the primary usage, and there is no counterpart alias for the horizontal offset.

## FluentCarousel

A carousel: one page visible at a time, dots at the bottom jump between pages, side arrows step through, autoplay is available, and the title and description are overlaid directly on the image. Matches the blueprint `FluentCarousel`. On the WPF side it became a templated control (pages are hosted by `PART_SlideHost`, dots and arrows are real buttons), with transitions animated through `Opacity` and `TranslateTransform`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | FluentCarouselItemCollection | Collection created in the constructor (read-only dependency property) | The pages in order. `ContentProperty`, so XAML child elements populate it directly. |
| ItemsSource | IEnumerable | null | Pages as a data source; assigning overwrites `Items`, and entries that are not `FluentCarouselItem` are ignored. |
| SelectedIndex | int | -1 | Index of the visible page, -1 for an empty collection, out-of-range values clamp to the last page; direct assignment is a "jump" (no animation). The `DefaultProperty` of the class. |
| Interval | int | 4000 | Milliseconds a page stays up before the next one is shown automatically, floored at `MinimumInterval` (200). |
| TransitionDuration | int | 350 | Transition duration in milliseconds, 0 means an instant swap, negatives clamp to 0. |
| Transition | FluentCarouselTransition | Slide | Whether a page change slides, cross-fades or switches directly. |
| ImageFit | FluentCarouselImageFit | Zoom | How the image fills its frame (`AffectsMeasure`). |
| AutoScroll | bool | true | Whether to keep advancing automatically. |
| PauseOnHover | bool | true | Whether the pointer resting on a slide suspends autoplay. |
| ShowIndicators | bool | true | Whether the jump dots at the bottom are shown. |
| ShowArrows | bool | true | Whether the left and right arrows are shown. |
| ShowCaptions | bool | true | Whether title and description are overlaid on the image. |

### Read-only properties

| Property | Type | Description |
| --- | --- | --- |
| ItemCount | int | Number of pages (`[Browsable(false)]`). |
| IsAnimating | bool | Whether a between-pages animation is currently running. |

### Enums

| Enum | Members |
| --- | --- |
| FluentCarouselTransition | `Slide` (the new page pushes the current one along the strip), `Fade` (cross-fade), `None` (switch immediately, no animation). |
| FluentCarouselImageFit | `Zoom` (scale uniformly to cover, overflow clipped), `Fit` (scale uniformly into the frame, letterboxed), `Stretch` (stretched directly), `Center` (native size, centered). Mapped to WPF `Stretch`: Zoom→UniformToFill, Fit→Uniform, Stretch→Fill, Center→None. |

### Constants

| Constant | Type | Value | Description |
| --- | --- | --- | --- |
| PartSlideHost | string | "PART_SlideHost" | Template part name of the slide `ItemsControl`. |
| PartIndicatorHost | string | "PART_IndicatorHost" | Template part name of the dot `ItemsControl`. |
| PartPreviousButton | string | "PART_PreviousButton" | Template part name of the previous-page button. |
| PartNextButton | string | "PART_NextButton" | Template part name of the next-page button. |
| ArrowSize | double | 32 | Side length of the arrow buttons (DIP). |
| DotSize | double | 7 | Diameter of a jump dot (DIP). |
| DotGap | double | 6 | Spacing between dots (DIP). |
| DotHitSize | double | 13 (DotSize + DotGap) | Hit width of a dot. |
| CaptionBand | double | 62 | Height of the title / description band (DIP). |
| MinimumInterval | int | 200 | Shortest autoplay interval (ms). |
| PreferredWidth | double | 560 | Default width when unconstrained. |
| PreferredHeight | double | 260 | Default height when unconstrained. |
| ItemsPropertyKey | DependencyPropertyKey | — | Read-only identifier of `Items`. |

### Events

| Event | Delegate | Description |
| --- | --- | --- |
| SelectedIndexChanged | EventHandler | Raised when the visible page changes (`DefaultEvent`). |
| ItemClicked | MouseButtonEventHandler | Raised when the slide body is clicked; coordinates come from `e.GetPosition(carousel)`. |

### Methods

| Method | Description |
| --- | --- |
| `void Next()` | Moves to the next page, wrapping to the first (animated). |
| `void Previous()` | Moves to the previous page, wrapping to the last (animated). |
| `void Select(int index)` | Jumps to a page with animation; out-of-range indexes clamp per the `SelectedIndex` rule. |
| `FluentCarouselItem AddItem(FluentCarouselItem item)` | Appends a page and returns it; `null` throws `ArgumentNullException`. |
| `FluentCarouselItem AddItem(ImageSource image, string title)` | Creates a page from an image and a title and appends it. |
| `FluentCarouselItem AddItem(ImageSource image, string title, string description)` | Creates a page from an image, title and description and appends it. |
| `void RemoveItem(FluentCarouselItem item)` | Removes a page; does nothing when it is not in the collection. |
| `void ClearItems()` | Removes every page. |

### Examples

```xml
<ui:FluentCarousel Interval="5000" Transition="Fade" ItemClicked="OnSlideClicked">
    <ui:FluentCarouselItem Image="/Assets/banner1.png" Title="Step 1" Description="Install and reference WpfUi.Common" />
    <ui:FluentCarouselItem Image="/Assets/banner2.png" Title="Step 2" Description="Merge the theme dictionaries" />
    <ui:FluentCarouselItem Image="/Assets/banner3.png" Title="Step 3" Description="Swap the control prefix" />
</ui:FluentCarousel>
```

```csharp
FluentCarousel carousel = new FluentCarousel();
carousel.AddItem(new BitmapImage(new Uri("pack://application:,,,/Assets/banner1.png")), "Step 1");
carousel.Select(0);
carousel.Next();
```

### Notes

- The autoplay timer runs only when "loaded + visible + enabled + at least two pages + AutoScroll", the pointer is not hovering or `PauseOnHover` is off, and no transition is in flight; `Unloaded` stops it immediately, so a carousel hidden behind another gallery page does not keep rotating.
- `MeasureOverride` falls back to 560×260 under infinite constraints and never reports infinite size.
- The style (`Themes/Controls/FluentCarousel.xaml`) sets `Background = CardBackgroundFillDefaultBrush`, `MinHeight = 80`, `Focusable = True` and the `UiFocusVisual` focus ring; the arrow glyphs are `&#xF2AB;` / `&#xF2B1;`.
- The two converters used by the template are public: `FluentCarouselIndexEqualsConverter` (`IMultiValueConverter`, decides whether a dot is the current page) and `FluentCarouselImageFitConverter` (`IValueConverter`, turns a `FluentCarouselImageFit` into a `Stretch`).
- `FluentCarouselItemCollection` derives from `ObservableCollection<FluentCarouselItem>` and implements `IAddChild`: XAML children must be `FluentCarouselItem`, text children throw `InvalidOperationException`; it also offers an `int Add(ImageSource image, string title)` overload.

## FluentCarouselItem

One page of a `FluentCarousel`: an image, optionally with a title and description overlaid. Sealed, derived from `DependencyObject` (the blueprint used a plain object; here the values are dependency properties so template bindings reflect runtime changes immediately).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Image | ImageSource | null | Page image; left empty the page is only a background. |
| Title | string | string.Empty | Main title overlaid on the image. |
| Description | string | string.Empty | The quieter line below the title. |
| Tag | object | null | Application data carried with the page. |
| HasCaption | bool | — | Read-only dependency property (`RegisterReadOnly`): true when the title or description is non-empty; the template uses it to decide whether to paint the band. |

### Constructors / methods

| Member | Description |
| --- | --- |
| `FluentCarouselItem()` | A blank page. |
| `FluentCarouselItem(ImageSource image, string title)` | Image + title. |
| `FluentCarouselItem(ImageSource image, string title, string description)` | Image + title + description. |
| `override string ToString()` | Returns `Title`. |

## FluentTransitioningContentControl

Single-page content host: swapping pages plays an animation instead of a hard cut. Derived from `ContentControl`; the blueprint's `Show(Control)` degrades to a `Content` assignment (the same-named method shell is kept), and the animation is a `Storyboard` applied to `PART_ContentPresenter` in the template.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Transition | FluentContentTransition | Fade | Which animation plays on a page change. |
| Duration | int | 260 (`DefaultDuration`) | Page-change animation length in milliseconds, 0 means switching directly; negatives clamp to 0 (`MinimumDuration`). |
| IsTransitioning | bool | false | Read-only dependency property (`RegisterReadOnly`): whether a page-change animation is playing. |
| Content | object (inherited) | null | The page to show; `DefaultProperty`. |

### Enum

`FluentContentTransition`, six values: `None` (no animation), `Fade` (new page fades in, old fades out), `SlideLeft` (pages travel left, the new one enters from the right), `SlideRight` (the new page enters from the left), `SlideUp` (the new page enters from below), `SlideDown` (the new page enters from above).

### Events

| Event | Delegate | Description |
| --- | --- | --- |
| TransitionStarted | EventHandler | Raised when a page-change animation starts playing. |
| TransitionCompleted | EventHandler | Raised when it finishes (or is completed abruptly). |

### Constants / methods

| Member | Value / Description |
| --- | --- |
| PartContentPresenter | `"PART_ContentPresenter"` (public const string) |
| DefaultDuration | `public const int` = 260 |
| MinimumDuration | `public const int` = 0 |
| `void Show(object page)` | Equivalent shell for the blueprint's `Show(Control page)`, internally just `Content = page`. |
| IsTransitioningPropertyKey / IsTransitioningProperty | Read-only dependency property identifiers. |

### Examples

```xml
<ui:FluentTransitioningContentControl x:Name="PageHost" Transition="SlideUp" Duration="260"
                                      TransitionCompleted="OnPageShown" />
```

```csharp
PageHost.Show(new FluentLabel { Text = "Page two" });
```

### Notes

- The animation plays only when the template is in place, the control is loaded and visible, `Duration > 0` and `Transition != None`; otherwise `TransitionCompleted` is raised immediately.
- Consecutive page changes use `HandoffBehavior.Compose`, so the new animation continues from the current value of the old one and the page does not snap back first; `SizeChanged` and `Unloaded` finish the animation immediately, leaving no half-transparent content behind.
- The fade-in offset is computed from the dimensions at entry (in units of the control's width / height), and the outgoing page no longer participates in the animation at the same time, matching the `TransitioningContentControl` of wpfui / WinUI.
- The class overrides `DefaultStyleKey`; the implicit style lives in `Themes/Controls/FluentClock.xaml`. If the template cannot be found (`PART_ContentPresenter` missing) page changes degrade to a hard cut.

## FluentCoverView

Cover wall: equal-sized cover tiles laid out in rows with a caption line beneath each, the focused tile outlined in the accent color, and the wheel scrolling when the rows do not fit. Matches the blueprint `FluentCoverView` and, like it, is custom-drawn in `OnRender` (the hand-computed grid rectangle table is preserved).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | Collection created in the constructor (read-only dependency property) | The cover tiles in order. `ContentProperty`, children may be written directly in XAML. |
| SelectedIndex | int | -1 | Index of the tile carrying the accent outline; an empty collection or a negative value collapses to -1, out-of-range values clamp to the last tile. `DefaultProperty`. |
| ItemSize | Size | new Size(140, 116) | Size of a single tile (caption row included), both axes floored at `MinimumItemSize`; non-finite components fall to the same floor. |
| Gap | int | 8 | Spacing between tiles (same on both axes), negatives clamp to 0. |
| Columns | int | 0 | Tiles per row, 0 means as many as the width allows, negatives clamp to 0. |
| ShowDescription | bool | true | Whether a second description line is painted below the title. |

### Read-only properties

| Property | Type | Description |
| --- | --- | --- |
| ItemCount | int | Number of tiles. |
| SelectedItem | FluentCoverItem | The focused tile, null for an empty gallery. |
| RowCount | int | Number of rows needed at the current width. |

### Constants

| Constant | Type | Value | Description |
| --- | --- | --- | --- |
| CaptionHeight | double | 40 | Height of the caption area at the bottom of a tile (DIP); the blueprint uses 34, but this library adds a description line under the caption and 34 clips it, so 40 is used. |
| ScrollBarWidth | double | 6 | Width of the custom-drawn scroll bar (DIP). |
| ScrollBarMinimumThumb | double | 28 | Shortest thumb length of that scroll bar (DIP). |
| MinimumItemSize | double | 24 | Lower bound of the tile size (DIP). |
| PreferredWidth | double | 480 | Default width when unconstrained. |
| PreferredHeight | double | 320 | Default height when unconstrained. |

### Events

| Event | Delegate | Description |
| --- | --- | --- |
| SelectedIndexChanged | EventHandler | Raised when the focused tile changes (`DefaultEvent`). |
| ItemClicked | EventHandler | Raised after a tile is clicked (it is focused by then). |

### Examples

```xml
<ui:FluentCoverView Columns="4" Gap="10" ItemSize="160,128" SelectedIndexChanged="OnCoverPicked">
    <ui:FluentCoverItem Image="/Assets/cover1.png" Label="Cover one" Description="2026-01-01" />
    <ui:FluentCoverItem Image="/Assets/cover2.png" Label="Cover two" Description="2026-02-01" />
</ui:FluentCoverView>
```

```csharp
FluentCoverView wall = new FluentCoverView();
wall.Items.Add(new BitmapImage(new Uri("pack://application:,,,/Assets/cover3.png")), "Cover three");
wall.SelectedIndex = 0;
```

### Notes

- Overridable points (`protected virtual`): `ColumnCount()`, `Arrange()`, `EnsureVisible(int)`, `HitTest(Point)`, `PaintTile(...)`, `PaintCaption(...)`, `DrawCovered(...)`, `PaintScrollBar(...)`, `OnSelectedIndexChanged(EventArgs)`, `OnItemClicked(EventArgs)`.
- The post-selection `EnsureVisible` became a scroll animation of `FluentMetrics.MediumAnimationDuration` (170 ms) instead of the blueprint's instant jump; wheel scrolling stays a per-row jump (one step = `ItemSize.Height + Gap`).
- Keyboard: left / right ±1, up / down ±column count, Home / End to either end; the focus ring is custom-drawn 1 DIP inside the selected tile only after keyboard navigation, and the style's `FocusVisualStyle` is left empty to avoid double frames.
- Hover switches to the hand cursor and a one-step-heavier `ControlAltFillQuarternaryBrush` plate; when no `Background` was assigned the parent's backdrop shows through, otherwise a rounded plate is painted using `FluentMetrics.CardCornerRadius`.
- The style (`Themes/Controls/FluentCover.xaml`) sets `MinWidth` 140, `MinHeight` 100, `Focusable = True` and the body text token font.

## FluentCoverItem and FluentCoverItemCollection

A single cover tile shared by `FluentCoverFlow` and `FluentCoverView`, matching the blueprint `FluentCoverItem`. Sealed, derived from `DependencyObject`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Image | ImageSource | null | Cover image; left empty only the plate remains. |
| Label | string | string.Empty | The title line below the tile; assigning null normalizes to an empty string. |
| Description | string | string.Empty | Second description line (used by the cover wall, ignored by the cover flow); assigning null normalizes to an empty string. |
| Tag | object | null | Application data carried with the tile. |

Constructors: `FluentCoverItem()`, `FluentCoverItem(ImageSource image, string label)`, `FluentCoverItem(ImageSource image, string label, string description)`; `ToString()` returns `Label`.

### FluentCoverItemCollection

Derived from `ObservableCollection<FluentCoverItem>` and implementing `IAddChild`, shared by the two cover controls.

| Member | Description |
| --- | --- |
| `int Add(ImageSource image, string label)` | Appends a tile from an image and a title, returns the new index. |
| `IAddChild.AddChild(object)` | Accepts `FluentCoverItem` only, otherwise throws `ArgumentException`. |
| `IAddChild.AddText(string)` | Always throws `InvalidOperationException` (text children unsupported). |
| `InsertItem` / `SetItem` | Reject `null` (throwing `ArgumentNullException`), then notify the host. |
| `RemoveItem` / `ClearItems` | Notify the host afterwards. |

After a structural change the collection calls `owner.InvalidateVisual()` first, then lets the host clamp the selection through the internal interface `IFluentCoverOwner.CoverItemsChanged()` (same semantics as the blueprint).

## FluentCoverFlow

Cover flow: a horizontal strip, the focused tile full-size and centered, neighbors shrinking, dimming and "tilting" outwards by distance. Arrow keys, wheel, clicking a neighbor and dragging the strip all change the page. Matches the blueprint `FluentCoverFlow`, likewise custom-drawn in `OnRender`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | Collection created in the constructor (read-only dependency property) | The tile collection. `ContentProperty`. |
| SelectedIndex | int | -1 | Index of the centered tile; an empty collection or a negative value collapses to -1, out-of-range values clamp to the last tile; assignment animates. `DefaultProperty`. |
| ItemSize | Size | new Size(150, 112) | Size of the focused tile (neighbors scale from it), both axes floored at `MinimumItemSize`. |
| Overlap | int | 55 | How far neighbors advance toward the center, as a percentage of tile width, clamped to 6..100. |
| NeighbourScale | int | 72 | Size of an adjacent tile relative to the focused one, as a percentage, clamped to `MinimumNeighbourScale`(40)..100. |
| Perspective | int | 40 | How strongly neighbors tilt outwards (percentage of tile height), clamped to 0..`MaximumPerspective`(100). |
| ShowLabels | bool | true | Whether titles are painted below the tiles. |
| TransitionDuration | int | FluentMetrics.SlowAnimationDuration (250) | Focus animation length in milliseconds, 0 means an instant switch, negatives clamp to 0. |

### Constants

| Constant | Type | Value | Description |
| --- | --- | --- | --- |
| VisibleRankCount | int | 5 | Number of neighbor ranks drawn on each side of the center. |
| MinimumNeighbourScale | int | 40 | Lower bound of the neighbor scale. |
| MaximumPerspective | int | 100 | Upper bound of the perspective amount. |
| MinimumItemSize | double | 8 | Lower bound of the tile size (DIP). |
| LabelBand | double | 22 | Reserved height of the title band (DIP). |
| DragThreshold | double | 6 | Movement needed to enter drag mode (DIP). |
| PreferredWidth | double | 520 | Default width when unconstrained. |
| PreferredHeight | double | 220 | Default height when unconstrained. |

### Read-only properties / events / methods

| Member | Description |
| --- | --- |
| ItemCount (int) | Number of tiles. |
| SelectedItem (FluentCoverItem) | The focused tile, null for an empty collection. |
| SelectedIndexChanged (EventHandler) | Raised when the focused tile changes (`DefaultEvent`). |
| ItemClicked (EventHandler) | Raised after a tile is clicked (not dragged). |
| `void SelectNext()` / `void SelectPrevious()` | Moves one tile forward / backward (animated). |

### Examples

```xml
<ui:FluentCoverFlow x:Name="Gallery" Overlap="60" NeighbourScale="70" Perspective="45"
                    ItemSize="180,120" ItemClicked="OnGalleryPick" />
```

```csharp
Gallery.Items.Add(new BitmapImage(new Uri("pack://application:,,,/Assets/cover1.png")), "Cover one");
Gallery.SelectedIndex = 1;
Gallery.SelectNext();
```

### Notes

- The geometric semantics are copied one by one from the blueprint: distance falloff `pow(NeighbourScale/100, |d|)`, step `round(ItemSize.Width * Overlap/100 * scale)`, opacity `255/(1+|d|*0.9)`, focus test `|d| < 0.5`, and only the ±5 ranks around the center are drawn.
- The offset animation is a `DoubleAnimation` on the private dependency property `Offset` plus `CubicEase(EaseOut)` (the blueprint's cubic ease-out formula), timed by `TransitionDuration`.
- Mouse down calls `CaptureMouse` explicitly (the blueprint relied on WinForms' implicit capture); past `DragThreshold` the release snaps to the nearest index, otherwise a hit selects and raises `ItemClicked`; wheel `Delta < 0` means the next tile.
- Keyboard handles left / right / Home / End only (same as the blueprint); the blueprint draws no focus box and neither does this control, and `FocusVisualStyle` is left empty in the style.
- The style (`Themes/Controls/FluentCover.xaml`) sets `MinWidth` 120, `MinHeight` 80, `Foreground = TextFillPrimaryBrush` and the body text font tokens.

## FluentGifImage

Animated image host: plays a GIF frame by frame inside a rounded, optionally bordered surface, and can pause on a frame; static images take the single-frame path and degrade to a rounded, bordered image surface. Matches the blueprint `FluentGifImage`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Image | ImageSource | null | The image to show, animated frame by frame. `DefaultProperty`; assigning a new image stops the timer and clears the frame table before re-decoding, and playback starts immediately when `AutoPlay` is true. |
| SizeMode | Stretch | Stretch.Uniform | Layout mode (the blueprint's `SizeMode`): `Uniform` scales uniformly and centers, `Fill` stretches to cover, `None` places the native size honoring Padding, `UniformToFill` is also supported. |
| CornerRadius | int | 4 | Corner radius (DIP), negatives clamp to 0, 0 keeps square corners. |
| ShowBorder | bool | true | Whether the Fluent elevation border is drawn. |
| Padding | Thickness | new Thickness(0) | Inner padding (DIP), part of the layout math; it reuses the dependency property of the same name that WPF's `Control` already provides, this control registers no extra one. |
| AutoPlay | bool | true | Plays as soon as an image is assigned; setting false stops the timer immediately, setting true starts immediately. |

### Read-only properties

| Property | Type | Description |
| --- | --- | --- |
| IsPlaying | bool | Whether frames are advancing. |
| CanAnimate | bool | Whether the current image carries multiple playable frames (decoded frame count > 1). |
| FrameCount | int | Number of decoded frames; 1 for a static image, 0 when no image was assigned. |
| FrameIndex | int | Number of frames advanced since the image was assigned; always 0 for a static image. |

### Constants / events / methods

| Member | Description |
| --- | --- |
| PreferredWidth / PreferredHeight | `public const double` = 160 / 160 (natural size when unconstrained). |
| DefaultFrameDelayMs | `public const int` = 100 (fallback frame delay in ms when the metadata is missing or invalid). |
| ImageProperty / SizeModeProperty / CornerRadiusProperty / ShowBorderProperty / AutoPlayProperty | Dependency property identifiers of the five properties (`Padding` reuses the one inherited from `Control` and is not declared here). |
| FrameChanged (EventHandler) | Raised after each frame advance (the blueprint has no dedicated event, frame notification is hidden inside the repaint). |
| `void Play()` | Starts advancing frames; also sets `AutoPlay` back to true, effective for multi-frame images only. |
| `void Pause()` | Freezes on the current frame; a later `Play()` continues from it without rewinding. |

### Examples

```xml
<ui:FluentGifImage Image="/Assets/loading.gif" Width="160" Height="160"
                   CornerRadius="8" ShowBorder="True" AutoPlay="True"
                   FrameChanged="OnFrameAdvanced" />
```

```csharp
FluentGifImage gif = new FluentGifImage();
gif.SizeMode = Stretch.Uniform;
gif.Image = new BitmapImage(new Uri("pack://application:,,,/Assets/loading.gif"));
gif.Pause();
```

### Notes

- Frame sources: when `Image` is a `BitmapFrame` its `Frames` are taken directly; when it is a `BitmapImage` with a `UriSource`, a `BitmapDecoder` re-decodes it to obtain the frames; if no multiple frames are found the image is treated as static.
- Frame advance uses a `DispatcherTimer`; the frame delay is read from `/grctlext/Delay` in `BitmapMetadata` (unit: 1/100 s), defaulting to 100 ms when missing or non-positive.
- Corner clipping goes through `PushClip(RectangleGeometry)` and the border through `FluentPainting.DrawElevationBorder`; all colors come from `ApplicationThemeManager.Palette` tokens, so a theme switch repaints automatically.
- The constructor sets `Focusable = false` (the blueprint's `TabStop = false`) and `Unloaded` stops the timer, so no frame callback can outlive the control; bitmaps are managed by the WPF GC and need no manual release.
- The style (`Themes/Controls/FluentMedia.xaml`) only sets `MinWidth` / `MinHeight` 16 and `SnapsToDevicePixels`, without a template.

## FluentCompareSlider

Before/after comparison slider: dragging the divider changes the visible ratio between two images. Matches the blueprint `FluentCompareSlider` and, like it, is a custom-drawn `Control`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| BeforeImage | ImageSource | null | Image shown left of the divider ("before"). |
| AfterImage | ImageSource | null | Image shown right of the divider ("after"). |
| Value | double | 50.0 | Divider position as a percentage of the width (0..100, out-of-range clamped), `BindsTwoWayByDefault`. |
| ImageLayout | Stretch | Stretch.Uniform | Layout mode of both images (equivalent of the blueprint's `PictureBoxSizeMode.Zoom`). |
| CornerRadius | double | FluentMetrics.ControlCornerRadius (4) | Image corner radius, negatives clamp to 0. |

### Constants / events

| Member | Description |
| --- | --- |
| DividerWidth | `public const double` = 2 (divider thickness, DIP). |
| HandleDiameter | `public const double` = 30 (handle diameter, DIP). |
| PreferredWidth / PreferredHeight | `public const double` = 320 / 200 (natural size when unconstrained). |
| GlyphSize | `public const double` = 12 (side of the arrow glyph box inside the handle). |
| ValueChanged (EventHandler) | Raised after the value changes (`DefaultEvent`), and only when the clamped value really changed. |

### Examples

```xml
<ui:FluentCompareSlider BeforeImage="/Assets/before.jpg" AfterImage="/Assets/after.jpg"
                        Value="{Binding ComparePercent}" ImageLayout="UniformToFill"
                        ValueChanged="OnCompareChanged" />
```

```csharp
FluentCompareSlider compare = new FluentCompareSlider();
compare.BeforeImage = new BitmapImage(new Uri("pack://application:,,,/Assets/before.jpg"));
compare.AfterImage = new BitmapImage(new Uri("pack://application:,,,/Assets/after.jpg"));
compare.Value = 35d;
```

### Notes

- Dragging uses `CaptureMouse`, so the pointer leaving the handle does not break the drag and losing capture ends it; `Cursor` is `SizeWE`.
- Keyboard: left / right arrow ±1 per step, Shift held ±10, Home / End to 0 / 100; in WPF Down shares the direction with Left and Up with Right, which suits vertical layouts.
- The outer focus frame appears only after keyboard interaction (`IsKeyboardFocused` plus the keyboard-navigation marker), not on mouse clicks.
- Semi-transparent token brushes are drawn directly, with no manual `BlendOverParent` left; compositing is left to the WPF compositor.
- The style (`Themes/Controls/FluentMedia.xaml`) sets `MinWidth` 120, `MinHeight` 80 and `UiFocusVisual`.

## FluentPreviewSlider

Preview drag slider: while dragging, a thumbnail of the current frame floats above the handle, suited to video scrubbing, timelines and other "drag to peek at the frame" scenarios. Matches the blueprint `FluentPreviewSlider`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Image | ImageSource | null | Main image (typically a horizontal filmstrip of frames). |
| FrameCount | int | 1 | Number of frames laid out horizontally inside `Image`, 1 meaning the whole picture is one frame; lower bound 1. |
| Minimum | double | 0.0 | Lower end of the range. |
| Maximum | double | 100.0 | Upper end of the range. |
| Value | double | 0.0 | Current progress, clamped to `Minimum`..`Maximum`, `BindsTwoWayByDefault`. |
| PreviewWidth | int | 160 | Width of the preview popup (DIP), lower bound 32. |
| PreviewHeight | int | 90 | Height of the preview popup (DIP), lower bound 24. |
| FrameProvider | `Func<double, ImageSource>` | null (not set until assigned) | Callback producing the preview frame from a range value, taking priority over slicing the `FrameCount` filmstrip. Not a dependency property (delegates are not serializable), code-level injection only, `[Browsable(false)]`. |

### Constants / events

| Member | Description |
| --- | --- |
| ThumbSize | `public const double` = 14 (thumb diameter, DIP). |
| TrackHeight | `public const double` = 4 (track thickness, DIP). |
| TrackStripHeight | `public const double` = 28 (height of the track strip at the bottom, DIP). |
| PreferredWidth / PreferredHeight | `public const double` = 320 / 200 (natural size when unconstrained). |
| ValueChanged (EventHandler) | Raised on a range change (drag, keyboard or code assignment all trigger it), `DefaultEvent`. |
| DragStarted (EventHandler) | Raised when a drag begins. |
| DragCompleted (EventHandler) | Raised when the drag ends (after the popup has closed). |

### Examples

```xml
<ui:FluentPreviewSlider Image="/Assets/strip.png" FrameCount="24"
                        Minimum="0" Maximum="100" Value="{Binding Playhead}"
                        PreviewWidth="200" PreviewHeight="112"
                        DragCompleted="OnSeekFinished" />
```

```csharp
FluentPreviewSlider slider = new FluentPreviewSlider();
slider.FrameProvider = delegate(double value) { return LoadFrame(value); };
```

### Notes

- The event order matches the blueprint: the value lands first, then `DragStarted`, then the preview pops.
- Filmstrip slicing uses `CroppedBitmap` (referential crop, zero-copy, nothing to release); the preview surface is a `Popup` (`Placement = Top` with automatic flip) on an opaque `SolidBackgroundFillQuarternaryBrush` that does not steal focus.
- Keyboard and wheel steps cover `(Maximum - Minimum) / 100`, Home / End go to either end; `Cursor` is `Hand`.
- `Unloaded` only closes the popup; the blueprint's `Dispose` path that destroys the floating window is taken over by the GC in WPF.
- The style (`Themes/Controls/FluentMedia.xaml`) sets `MinWidth` 120, `MinHeight` 80 and `UiFocusVisual`.

## FluentRatingControl

Star rating: a custom-drawn five-point star strip with mouse, keyboard and read-only support. Matches the blueprint `FluentRatingControl`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | int | 0 | Current score, clamped to 0..`Maximum`, `BindsTwoWayByDefault`. |
| Maximum | int | 5 | Total number of stars, minimum 1; lowering it converges the score accordingly. |
| ReadOnly | bool | false | Read-only mode: mouse / keyboard cannot change the score and the cursor returns to the arrow. |

### Constants / events / methods

| Member | Description |
| --- | --- |
| StarCellSize | `public const double` = 28 (side of one star's square cell, DIP). |
| StarInset | `public const double` = 4 (inset left between stars, DIP). |
| StarStrokeThickness | `public const double` = 1.4 (stroke thickness of an unselected star). |
| ValueProperty / MaximumProperty / ReadOnlyProperty | Dependency property identifiers of the three properties. |
| ValueChanged (EventHandler) | Raised after the score changes. |
| `void Reset()` | Clears the score to zero. |
| `static Geometry CreateStarGeometry(Rect bounds)` | Builds the ten-point polygon star (outer radius = half the short side, inner radius = 0.45×, first vertex pointing up), the same geometry as the blueprint's `StarPath`. |
| `protected virtual void OnValueChanged(EventArgs e)` | Event raiser, overridable by subclasses. |

### Examples

```xml
<ui:FluentRatingControl Value="{Binding Score}" Maximum="5" ValueChanged="OnScoreChanged" />
<ui:FluentRatingControl Value="4" ReadOnly="True" />
```

```csharp
FluentRatingControl rating = new FluentRatingControl();
rating.Maximum = 5;
rating.Value = 3;
```

### Notes

- The natural size is `StarCellSize × Maximum + StarInset` (height 28); when the parent limits the width the stars shrink themselves by `Math.Min(Height - 4, (Width - 4) / Maximum)`.
- Which star is under the pointer on hover / click comes from integer division of the coordinate; the score is committed on mouse down (the blueprint used MouseUp, Down feels closer to WPF here).
- Keyboard: left / down decrement, right / up increment, Home sets the first star, End fills all stars, Esc clears; everything short-circuits when `ReadOnly`.
- Selected stars are filled with `SystemAccentColorPrimaryBrush`, unselected ones stroked with `ControlStrongStrokeDefaultBrush`, and the matching weakened tokens are used when disabled.
- The style (`Themes/Controls/FluentChoice.xaml`) sets `MinWidth` 60, `MinHeight` 28, `UiFocusVisual`, and a hand cursor when `ReadOnly = False`.

## FluentThumbRate

Like / dislike: a pair of side-by-side thumb icons, clicking the same one again returns to unselected. Matches the blueprint `FluentThumbRate`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | int | 0 | Rating: 1 = like, -1 = dislike, 0 = unselected; out-of-range clamps to -1..1, `BindsTwoWayByDefault`. |

### Constants / events / methods

| Member | Description |
| --- | --- |
| ItemHitWidth | `public const double` = 32 (hit width of one thumb, DIP). |
| ItemHeight | `public const double` = 28 (hit height of one thumb, DIP). |
| GlyphFontSize | `public const double` = 12 (thumb glyph font size). |
| ValueProperty | Dependency property identifier. |
| ValueChanged (EventHandler) | Raised after the rating changes. |
| `void Reset()` | Clears the current rating (to 0). |
| `protected virtual void OnValueChanged(EventArgs e)` | Event raiser. |
| `protected Rect LikeRect` / `protected Rect DislikeRect` | Hit rectangles of like / dislike (starting at `(0, (H-28)/2)` and `(W-32, (H-28)/2)` respectively, each 32×28). |
| `protected int HoverValue` | Hover preview: 1 on the like cell, 2 on the dislike cell, 0 outside both. |

### Examples

```xml
<ui:FluentThumbRate Value="{Binding Rating}" ValueChanged="OnRate" />
```

```csharp
FluentThumbRate rate = new FluentThumbRate();
rate.Value = 1;
rate.Reset();
```

### Notes

- Glyphs come from `SymbolRegular.ThumbLike24` (0xF820) and `SymbolRegular.ThumbDislike24` (0xF81E) at font size 12, item for item as on the blueprint; selection uses the accent `SystemAccentColorPrimaryBrush`, unselected `TextFillSecondaryBrush`, disabled `TextFillDisabledBrush`.
- The natural size is two 32×28 cells (72 wide, 32 high), matching the blueprint default `Size = 72,32`; the style sets `MinWidth` 72, `MinHeight` 32, a hand cursor and `UiFocusVisual`.
- On hover / selection a rounded `SubtleFillSecondaryBrush` pill is painted behind that cell; when the parent limits the width the hit areas converge with it.
- Keyboard: left / up switch to like, right / down to dislike, Esc clears immediately; clicking the same thumb again cancels, as on the blueprint.

## FluentSparkline

Mini trend chart (the blueprint `WinformUi` has no counterpart control, this is a library addition): draws a series of numbers as a line / area / column strip, meant to be squeezed into table cells, card corners and other places where a full chart would not fit — it only expresses "which way this data is heading". A custom-drawn `OnRender` control deriving directly from `Control`; `Themes/Controls/*.xaml` holds no style for it (not even an implicit one, colors are resolved from the palette in code).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Kind | FluentSparklineKind | `FluentSparklineKind.Line` | How to draw: `Line` a single polyline (least space, reads the direction), `Area` the polyline filled down to the plot-area bottom edge (reads magnitude), `Column` one bar per point (reads discrete comparison). Identifier `KindProperty`. |
| ItemsSource | IEnumerable | null | The numeric series: put plain numbers (`double` / `int` / `decimal` …) directly in the collection, or for object items pair it with `ValuePath` pointing at the numeric property. When the collection implements `INotifyCollectionChanged` additions / removals redraw automatically. Identifier `ItemsSourceProperty`. |
| ValuePath | string | `string.Empty` | Property path reading the numeric value from each data item, dot-separated segments supported; empty means the data item itself is a number. Identifier `ValuePathProperty`. |
| Minimum | double | NaN | Lower bound of the value axis: keep NaN to auto-fit the data; ±infinity is always treated as unset (collapsed back to NaN), finite values kept as-is. Pin it when several rows in one column must be compared side by side. Identifier `MinimumProperty`. |
| Maximum | double | NaN | Upper bound of the value axis, with the same semantics and clamping as `Minimum`. Identifier `MaximumProperty`. |
| StrokeBrush | Brush | null | The line color and the column fill; when empty the trend color is used (see Notes). Identifier `StrokeBrushProperty`. |
| FillBrush | Brush | null | The fill of the area kind; when empty a layer faded from the line color (alpha 46). Identifier `FillBrushProperty`. |
| AutoTrendColor | boolean | false | Auto color by the first-to-last difference: up → `SystemFillSuccessBrush`, down → `SystemFillCriticalBrush`, flat → `AccentFillDefaultBrush`; only participates in color resolution when `StrokeBrush` is empty. Identifier `AutoTrendColorProperty`. |
| StrokeThickness | double | 2 | Line width (DIP): NaN falls back to 2, clamped to 0.5..`MaxStrokeThickness` (24). Under the `Column` kind no line is drawn, it only affects the end-marker size and the plot-area inset. Identifier `StrokeThicknessProperty`. |
| ColumnGap | double | 2 | Gap between columns under the `Column` kind: NaN falls back to 2, clamped to 0..64. Identifier `ColumnGapProperty`. |
| CornerRadius | double | 1.5 | Column corner radius: NaN falls back to 1.5, clamped to 0..16, further compressed at draw time to at most half the column width. Identifier `CornerRadiusProperty`. |
| HighlightLast | boolean | true | Whether to paint an accent dot at the last point (radius = line width × 1.6) pointing at "now"; when on, extra inset is reserved by the marker radius. The `Column` kind draws no end marker. Identifier `HighlightLastProperty`. |

Public constants: `MaxPointCount` = 4096 (the per-draw point cap, only the leading points are taken beyond it), `MaxStrokeThickness` = 24. Enum `FluentSparklineKind`: `Line` / `Area` / `Column`. The default property is `ItemsSource` (`[DefaultProperty("ItemsSource")]`).

### Examples

```xml
<!-- Object series: take only the Cpu field of each item in Metrics -->
<ui:FluentSparkline Width="140"
                    Height="36"
                    ItemsSource="{Binding Metrics}"
                    ValuePath="Cpu"
                    Kind="Column"
                    ColumnGap="1" />

<!-- Three rows of one column compared side by side: pin the axis to 0..100, colors follow the trend -->
<ui:FluentSparkline ItemsSource="{Binding Load}"
                    Kind="Area"
                    Minimum="0"
                    Maximum="100"
                    AutoTrendColor="True" />

<!-- Plain polyline, custom color and thickness -->
<ui:FluentSparkline Width="180" Height="40"
                    ItemsSource="{Binding Temperature}"
                    StrokeBrush="{DynamicResource SystemFillCautionBrush}"
                    StrokeThickness="1.5"
                    HighlightLast="False" />
```

```csharp
// Put plain numbers directly
var spark = new FluentSparkline
{
    Kind = FluentSparklineKind.Area,
    ItemsSource = new double[] { 12, 18, 9, 24, 31, 22, 28 },
    Width = 160,
    Height = 40
};
panel.Children.Add(spark);

// Put objects: point at the numeric property
spark.ItemsSource = readings;          // elements are Reading { Value }
spark.ValuePath = "Value";

// Collection changes repaint automatically (ObservableCollection and other INotifyCollectionChanged sources)
var live = new ObservableCollection<int> { 3, 5, 4, 8 };
spark.ItemsSource = live;
spark.AutoTrendColor = true;
live.Add(11);                          // immediately one more point, recolored by the first / last difference
```

### Notes

- Reading tolerance: each item is read first via CLR property reflection, then through `TypeDescriptor` (the same `FluentListBinding` read entry used by this chapter's list family); items that fail to convert to a number, `null`, NaN / ±infinity are skipped and the remaining points connect as usual — the polyline is neither torn apart nor marked with gaps.
- Axis fitting: explicit `Minimum` / `Maximum` win, otherwise the actual data range is used. When the two bounds coincide (an all-flat series, or the host swapped them) one unit opens up centered on the midline — ±1 when the midline is 0 — so the division never collapses to zero, and constant series still draw a horizontal line.
- The `Column` kind draws from the 0 line: when 0 lies inside the axis range positives go up and negatives down; when the whole range sits above (below) 0 the baseline degrades to the plot-area bottom (top) edge. Column width = (available width - total gaps) / point count, floor 1 DIP; negative gaps from overflow clamp to 0.
- The plot area insets on all four sides by "half the line width + the end-marker radius"; the polyline uses a frozen `Pen` with round caps and joins, and both line and area geometries are `Freeze`d before reaching the drawing layer; a single data point sits at the horizontal center of the plot area.
- The suggested size under no constraint is 160×40; when the parent gives finite constraints it draws exactly to them, so a cell template only needs `Width` / `Height`. The static constructor overrides the `Focusable` metadata to false, keeping it out of the Tab order.
- Theme switches trigger a repaint via a `Loaded` / `Unloaded` subscription to `ApplicationThemeManager.ThemeChanged`; when `StrokeBrush` / `FillBrush` are left empty the colors always come from the current palette tokens. Note that the disabled state only triggers one repaint — the drawing itself does not switch colors on `IsEnabled`; fade it yourself via `Opacity` or wrap it in a disabled style.
- The library deliberately omits axes, gridlines, legends and tooltips: they would drag in a whole body of font-measurement and hit-testing state that conflicts with the "squeeze it into a cell" positioning. Use a chart library for full charts; this control only expresses the direction.

---

# 3. System tray

## FluentNotifyIcon

Fluent system tray (notification area) icon component: tooltip, icon, themed context menu, balloon tips and per-button mouse events. Matches `FluentNotifyIcon` of the blueprint `WinformUi`.

It derives from `System.ComponentModel.Component` (not `FrameworkElement`), so **it cannot enter the visual tree**: in XAML it may only be declared as an element / property element — inside `<Window.Resources>` (carrying `x:Name` in addition to `x:Key`), or in a field / property element of a custom `Application` derived class — then picked up and registered from code.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| TooltipText | string | string.Empty (field initializer) | Text shown while the pointer rests on the icon; assigning null normalizes to an empty string, and the write to the shell truncates to `TooltipMaxLength` (63). When already registered the setter issues a `NIM_MODIFY` immediately. |
| Icon | ImageSource | null (field initializer) | Tray icon. The blueprint used `System.Drawing.Icon`; here it is the WPF-native `ImageSource` (bitmaps and `DrawingImage` both work), internally pixels are read at the system icon size and the HICON is built by the control itself. Changing the icon installs the new handle and pushes it with `NIM_MODIFY` before the previous one is destroyed; destroying first would leave the tray holding a dead HICON for a moment (blank or corrupted icon). |
| Menu | FluentContextMenu | null (field initializer) | Menu popped on right click; nothing pops when it is null or `MenuOnRightClick` is false, only the `RightClick` event fires. |
| FocusOnLeftClick | bool | true (field initializer) | Restores and activates the first visible window of the application on left click. |
| MenuOnRightClick | bool | true (field initializer) | Whether `Menu` is popped on right click. |
| BalloonTimeout | TimeSpan | TimeSpan.FromSeconds(3) | How long the balloon tip stays. The shell ignores `uTimeout` under version 4, so this library adds a timer that withdraws the balloon once the timeout elapses. |
| Visible | bool | Follows the registration state (initially false) | Shows / hides the tray icon, equivalent to `Register()` / `Unregister()`. |
| IsRegistered | bool | — | Read-only: whether the icon is currently registered in the notification area. |

The icon has three intake paths (an `ImageSource` rather than a `Uri` property; a URI string written in XAML is loaded into a `BitmapImage` by the `ImageSource` type converter): assign any `ImageSource` to `Icon`, `SetIcon(BitmapSource)`, `SetIconFromIco(byte[])`.

### Constants

| Constant | Type | Value | Description |
| --- | --- | --- | --- |
| TooltipMaxLength | int | 63 | Effective characters `szTip` can hold (64 WCHAR minus the terminating 0). |
| BalloonTextMaxLength | int | 255 | Effective characters `szInfo` can hold (256 WCHAR minus the terminating 0). |
| BalloonTitleMaxLength | int | 63 | Effective characters `szInfoTitle` can hold (64 WCHAR minus the terminating 0). |

### Events

| Event | Delegate | Description |
| --- | --- | --- |
| LeftClick | RoutedNotifyIconEventHandler | Left single click (`DefaultEvent`). |
| LeftDoubleClick | RoutedNotifyIconEventHandler | Left double click. |
| RightClick | RoutedNotifyIconEventHandler | Right single click (raised while `Menu` is popped). |
| RightDoubleClick | RoutedNotifyIconEventHandler | Right double click. |
| MiddleClick | RoutedNotifyIconEventHandler | Middle single click. |
| MiddleDoubleClick | RoutedNotifyIconEventHandler | Middle double click. |
| BalloonTipShown | EventHandler | Raised after the balloon tip appears. |
| BalloonTipClosed | EventHandler | Raised after the balloon tip closes (dismissed by the user or timed out). |
| BalloonTipClicked | EventHandler | Raised when the user clicks the balloon tip. |

`RoutedNotifyIconEventHandler` is a delegate published by this library: `delegate void RoutedNotifyIconEventHandler(object sender, EventArgs e)` (named as on the blueprint, the argument is always `EventArgs.Empty`).

### Methods

| Method | Description |
| --- | --- |
| `void Register()` | Registers the icon in the notification area; repeated calls are idempotent (an update while already registered). |
| `void Unregister()` | Removes the icon from the notification area; `Register()` can be called again afterwards. |
| `void ShowBalloonTip(TimeSpan timeout)` | Shows a balloon titled with the current `TooltipText` only. |
| `void ShowBalloonTip(TimeSpan timeout, string title, string message, FluentToolTipIcon icon = FluentToolTipIcon.Info)` | Shows a balloon with title, body and icon; title / body are truncated to 63 / 255 characters respectively. |
| `void SetIcon(BitmapSource bitmap)` | Sets the icon from a bitmap (null clears it), the counterpart of the blueprint's `SetIcon(Bitmap)`. |
| `void SetIconFromIco(byte[] icoBytes)` | Feeds raw .ico bytes into `CreateIconFromResourceEx`; null or an empty array clears the icon. |
| `protected override void Dispose(bool disposing)` | Unregisters the tray icon and releases the HICON and the message window (`Component` lifetime). |

### FluentToolTipIcon

Balloon icon enum (`Controls/System/FluentNotifyIcon.cs`), values aligned with `NIIF_*` one by one (the blueprint used the WinForms `ToolTipIcon`, which this library cannot reference):

| Member | Value | Corresponding bit |
| --- | --- | --- |
| None | 0 | NIIF_NONE |
| Info | 1 | NIIF_INFO |
| Warning | 2 | NIIF_WARNING |
| Error | 3 | NIIF_ERROR |

### Examples

XAML declaration (a tray icon is not a visual element, so it hangs in `Window.Resources`, with `Icon` written as a URI string):

```xml
<Window.Resources>
    <ui:FluentNotifyIcon x:Name="Tray" TooltipText="WpfUi.Common sample" Icon="/Assets/app.ico"
                         FocusOnLeftClick="True" MenuOnRightClick="True">
        <ui:FluentNotifyIcon.Menu>
            <ui:FluentContextMenu>
                <ui:FluentMenuItem Header="Show main window" Click="OnTrayShow" />
                <Separator />
                <ui:FluentMenuItem Header="Check for updates" Click="OnTrayUpdate" />
                <ui:FluentMenuItem Header="Exit" Click="OnTrayExit" />
            </ui:FluentContextMenu>
        </ui:FluentNotifyIcon.Menu>
    </ui:FluentNotifyIcon>
</Window.Resources>
```

Code-side registration and events (the menu item model is the native `MenuItem` family: `Header` / `Icon` / `Click` / `Command` / `IsChecked`; `FluentMenuItem` and `FluentContextMenu` only swap in the Fluent appearance):

```csharp
public MainWindow()
{
    this.InitializeComponent();
    this.Loaded += this.OnWindowLoaded;
}

private void OnWindowLoaded(object sender, RoutedEventArgs e)
{
    this.Tray.LeftClick += this.OnTrayLeftClick;
    this.Tray.RightClick += this.OnTrayRightClick;
    this.Tray.BalloonTipClicked += this.OnBalloonClicked;
    this.Tray.Register();

    this.Tray.ShowBalloonTip(TimeSpan.FromSeconds(5), "Minimized to the tray",
        "Click the balloon to return to the main window.", FluentToolTipIcon.Info);
}

private void OnTrayLeftClick(object sender, EventArgs e)
{
    this.WindowState = WindowState.Normal;
    this.Activate();
}

private void OnTrayRightClick(object sender, EventArgs e)
{
    this.Tray.TooltipText = "Right-click popped the menu";
}

private void OnBalloonClicked(object sender, EventArgs e)
{
    FluentMessageBox.Show("The balloon tip was clicked.", "WpfUi.Common");
}

private void OnTrayExit(object sender, RoutedEventArgs e)
{
    this.Tray.Dispose();
    Application.Current.Shutdown();
}
```
Pure code usage (no XAML involved):

```csharp
FluentNotifyIcon tray = new FluentNotifyIcon();
tray.TooltipText = "WpfUi.Common";
tray.Icon = new BitmapImage(new Uri("pack://application:,,,/Assets/app.ico"));
tray.Menu = new FluentContextMenu();
tray.Register();
```

### Notes: avoiding the WinForms dependency

The blueprint `WinformUi.FluentNotifyIcon` wrapped `System.Windows.Forms.NotifyIcon` wholesale, whereas this library is pure WPF (`WpfUi.Common.csproj` enables WPF only, referencing neither WinForms nor `System.Drawing`; on .NET 6+ `System.Drawing.Common` is already a separate Windows-only package). The source makes these choices:

- **Tray add / remove / modify**: `shell32!Shell_NotifyIconW` is called directly, with the P/Invoke declarations, structs and the `NIM_*` / `NIF_*` / `NIIF_*` / `NIN_*` constants all written by hand in one internal class (`Interop/ShellNotifyIcon.cs`, organized like `NativeMethods`, without pulling in a generator dependency such as CsWin32).
- **NOTIFYICONDATAW layout**: strictly per `shellapi.h` — Unicode character set, default packing, `szTip` 64 WCHAR, `szInfo` 256 WCHAR, `szInfoTitle` 64 WCHAR, and `cbSize` always assigned at runtime via `Marshal.SizeOf` (hard-coded sizes are wrong on x64, and misaligned fields surface as "the icon does not show" rather than an error); the `uTimeout` / `uVersion` union is carried by a single `int` field `uTimeoutOrVersion`.
- **HICON source**: no longer handed over by `System.Drawing.Icon.Handle`, it is built here. Path one: `ImageSource` → flatten through `DrawingVisual` + `RenderTargetBitmap` into a 32bpp bitmap at the system large-icon size → `CopyPixels` → un-premultiply → `CreateDIBSection` for the color plane (negative `biHeight` = top-down, matching the `CopyPixels` row order) and a 1bpp mask plane (set to 1 where α is 0) → `CreateIconIndirect`, with both DIBs deleted through `DeleteObject` as soon as they are used. Path two: the .ico byte stream is parsed for its `ICONDIR`, the frame closest to the system icon size is picked and handed to `CreateIconFromResourceEx`, and an unrecognized PNG frame automatically falls back to path one. The target edge length comes from `GetSystemMetrics(SM_CXICON / SM_CYICON)`, defaulting to 32 when unavailable.
- **Message reception**: `HwndSource` + `HwndSourceParameters` create a message window parented to `HWND_MESSAGE` with size 0×0 (never shown, never in the Z order), `AddHook` receives the `WM_APP + 0x3FF0` callback, and the low 16 bits of `lParam` are translated into the mouse / `NIN_*` messages behind the events above. Where an environment cannot produce a message window, the code falls back to a top-level invisible window with style 0.
- **Callback thread**: the `HwndSource` callback is dispatched on the thread that created it, so `Register()` should be called on the UI thread; before popping the menu the code switches back to the menu's own `Dispatcher`.
- **Foreground rights for the menu**: the tray message window has no foreground privilege, so `SetForegroundWindow` is called on the real business window first, otherwise the popup surface cannot close when clicking elsewhere; when no business window is found the code falls back to the message window handle.
- **Double-click compatibility**: registration attempts `NIM_SETVERSION` for version 4 (the shell then reports `*DBLCLK` and `NIN_*` directly); when that fails on an old shell or without a comctl32 v6 manifest, the library decides double clicks itself using `GetDoubleClickTime` (a third consecutive click no longer reports another double click).
- **Balloon timeout**: under version 4 the shell ignores `uTimeout`, so an extra `DispatcherTimer` writes an empty `szInfo` once the timeout elapses to withdraw the balloon actively.
- **Lifetime**: the constructor hooks `AppDomain.CurrentDomain.ProcessExit` and the first `Register()` hooks `Application.Exit` (at construction `Application.Current` may not exist yet); the exit paths send `NIM_DELETE` first to avoid leftover "ghost icons" in explorer, a `TaskbarCreated` broadcast (explorer crash / restart) rebuilds the registration automatically, and `Dispose(bool)` deletes the icon, unhooks, destroys the message window and releases the HICON.

---

# 4. Naming and blueprint mapping cheat sheet

| WpfUi.Common | WinformUi blueprint | Key differences |
| --- | --- | --- |
| IconElement / FluentIcon / SymbolIcon / FontIcon / ImageIcon | FluentIcon | The blueprint packs four sources into one control; here they become a base class plus four renderers, with `FluentIcon` keeping the same name and the four sources. |
| SymbolExtensions.GetGlyph / GetString | Same-named extensions | This library has no `ToGlyph()`; use `GetGlyph()` for the character and `GetString()` for the string. |
| SymbolRegular / SymbolFilled (9235 members each) | Same-named enums | The same Fluent System Icons v.1.1.316 code point table, with the TTFs embedded and shipped in the package. |
| FluentCodeBlock | FluentCodeBlock | The blueprint recolors the RichTextBox selection; here the document is rebuilt from `Code` as the single store. |
| FluentScrollBar / FluentScrollViewer | FluentScrollBar / panel scrolling | The blueprint custom-draws a thin bar; here `Dynamic` + `DispatcherTimer` + an `Opacity` animation give the equivalent. The blueprint's `ScrollOffset` is kept on `FluentScrollViewer` under the same name (forwarding to the native `VerticalOffset` / `ScrollToVerticalOffset`, with the type widened from `int` to `double`). |
| FluentCarousel / FluentCarouselItem | FluentCarousel / CarouselItem | The blueprint custom-draws the hit areas; here it is a templated control with real dot buttons, so Tab / hover / accessibility come for free. |
| FluentTransitioningContentControl | FluentTransitioningContentControl | The blueprint is a `Panel` plus bitmap snapshots; here `ContentControl` + `Storyboard`, and the outgoing page no longer animates at the same time. |
| FluentCoverView / FluentCoverFlow / FluentCoverItem | Same-named controls | Rectangle table, falloff and clamping algorithms copied item by item; GDI+ clipping / color matrices replaced by `PushClip` / `PushOpacity` / `MatrixTransform`. |
| FluentGifImage | FluentGifImage | `ImageAnimator` replaced by `DispatcherTimer` + `BitmapDecoder` frame extraction, adding `FrameCount` / `FrameChanged`. |
| FluentCompareSlider / FluentPreviewSlider | Same-named controls | `PictureBoxSizeMode` replaced by `Stretch`; the floating `FluentPopupForm` replaced by `Popup`. |
| FluentRatingControl / FluentThumbRate | Same-named controls | Fully custom-drawn in `OnRender`; the WPF side adds keyboard operation (the blueprint had mouse only). |
| FluentSparkline | No counterpart control | The blueprint has no mini trend chart, this is a library addition: `Line` / `Area` / `Column` kinds, `ValuePath` reading, pinned `Minimum` / `Maximum` for side-by-side comparison; deliberately no axes, legend or tooltips. |
| FluentNotifyIcon + Interop.ShellNotifyIcon | FluentNotifyIcon (wraps WinForms `NotifyIcon`) | No WinForms / System.Drawing reference: `Shell_NotifyIconW` directly, a self-built HICON, and an `HwndSource` message window. |

# 5. APIs in this chapter that could not be verified

- None. Every property, event, constant, enum member count and default value in this chapter was taken from the source item by item; the following differ from the usual guesses and are written as the source actually has them:
  - `IconElement` / `FluentIcon` have no `Size` property (use `Width` / `Height` in WPF), and `SymbolExtensions` has no `ToGlyph()` (it is `GetGlyph()` / `GetString()`).
  - The members `WifiError24` do not exist in `SymbolRegular` or `SymbolFilled` (the closest are `WifiWarning24`, `WifiOff24`); the examples use real member names.
  - `System.Windows.Application` has no `TrayIcon`-style collection property, so `FluentNotifyIcon` can only be declared as a `Component` (see the examples above).
  - `FluentCodeBlock` has no implicit style of its own in `Themes/Controls/*.xaml`; its appearance comes entirely from the `FluentRichTextBox` style. That is the current state of the source, not an omission.
  - `SymbolIcon.FilledSymbol` and `FluentPreviewSlider.FrameProvider` are not dependency properties (a backing field and an auto property respectively), so binding / animation is not supported.
  - `FluentCarousel`'s `DefaultIntervalValue` / `DefaultTransitionDurationValue` are `private const`; the public side only sees the metadata defaults of `Interval` / `TransitionDuration` (4000 / 350).
  - `FluentScrollBar`'s fade duration `FadeDurationMs` (150 ms), `FluentCoverFlow`'s `OffsetProperty` and `FluentCoverView`'s `ScrollOffsetProperty` are all private members, not configurable from outside; this chapter only mentions their values in the notes.
  - `FluentTransitioningContentControl`'s slide displacement paths `SlideXPath` / `SlideYPath` are private constants, and the template must provide a `PART_ContentPresenter` carrying a `TranslateTransform` (when it cannot be obtained the control adds a `TranslateTransform` of its own and attaches the animation to the control itself).
