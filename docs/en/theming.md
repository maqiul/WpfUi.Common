# Theme system

> Language: English | [简体中文](../theming.md) <!--lang-->

Theming in WpfUi.Common is driven globally by `WpfUi.Common.Theming.ApplicationThemeManager`:
a Fluent palette (`FluentPalette`) aligned with WinUI 3 and copied token by token from the blueprint WinformUi
+ system accent color derivation rules + non-color metrics (`FluentMetrics` / `FluentTypography`).

The biggest difference from the WinForms side is the color retrieval path: this library projects the palette into **one
complete WPF resource dictionary**, and every control template references token keys through `{DynamicResource …}`. On a
theme change the dictionary is **replaced wholesale** (the key values are not mutated in place), so all DynamicResource
consumers re-resolve automatically; only custom-drawn controls (`OnRender` pulls brushes directly) must also subscribe to `ThemeChanged` and repaint themselves.

Every value in this document is taken from `src/WpfUi.Common/Theming/` and the generator script
`tools/gen_palette.py`; colors are always written as `#AARRGGBB`.

## Quick start

### Declaring the resource dictionaries

Merge the theme token dictionary and the control style dictionary in `App.xaml`. That is the whole declaration required
to adopt this library (identical to the repository root README and `samples/WpfUi.Common.Gallery/App.xaml`):

```xml
<Application x:Class="MyApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:ui="http://schemas.wpfui-common/2026/xaml"
             StartupUri="MainWindow.xaml">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ui:ThemesDictionary Theme="Light" />
                <ui:ControlsDictionary />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

The XAML namespace is always `http://schemas.wpfui-common/2026/xaml` (the `ui:` prefix is pinned in
`Properties/AssemblyInfo.cs` through `[assembly: XmlnsPrefix]`); `[assembly: XmlnsDefinition]` maps that
namespace to four CLR namespaces inside the same assembly:
`WpfUi.Common.Controls`, `WpfUi.Common.Theming`, `WpfUi.Common.Markup`, `WpfUi.Common.Converters`.
The markup objects therefore resolve to the actual types
`WpfUi.Common.Markup.ThemesDictionary` / `WpfUi.Common.Markup.ControlsDictionary`.

The two markup objects:

| Type | Purpose | Description |
| --- | --- | --- |
| `ThemesDictionary` | Loads the theme tokens | Property `Theme` (`Light` / `Dark` / `System`, default `Light`; `System` resolves to the current system theme). The constructor writes every token into its own dictionary and registers itself as a skin-swap slot; it implements the marker interface `IThemeResourceCarrier` so the manager can recognize it inside merged dictionaries and replace it in place (no dependency on a `Source` Uri) |
| `ControlsDictionary` | Merges the control styles | Equivalent to pointing `Source` at `pack://application:,,,/WpfUi.Common;component/Themes/Controls.xaml`. The styles are already attached through `Themes/Generic.xaml` (which merges `Themes/Controls.xaml` as well), so **explicit declaration is usually unnecessary**; write it only when the merge order must be controlled manually (for instance to coexist with third-party dictionaries) |

`<ui:ThemesDictionary Theme="…"/>` and the runtime `ApplicationThemeManager.Apply(…)` describe the same state;
the latter overrides the former. Even when neither dictionary is declared, library controls fall back to
injection during construction (`ApplicationThemeManager.EnsureInstalled`, which merges the tokens into
`Application.Resources`), so designer hosts and hand-built windows never end up without tokens.

## Theme API

### `ApplicationThemeManager` (static class)

| Member | Signature | Description |
| --- | --- | --- |
| `CurrentTheme` | `ApplicationTheme { get; private set; }` | The theme requested by the user; may be `System`. Initial value `Light` |
| `EffectiveTheme` | `ApplicationTheme { get; }` | The theme actually in effect, read from the palette; `System` is already resolved to `Light` / `Dark` |
| `Palette` | `FluentPalette { get; }` | The current palette instance; rebuilt on every `Apply` |
| `AccentColor` | `Color { get; }` | The current accent color, i.e. `Palette.SystemAccentColor` |
| `ThemeResources` | `ResourceDictionary { get; }` | The current theme resource dictionary (token brushes/colors, metrics, fonts); lazily built singleton |
| `ThemeChanged` | `event EventHandler` | Broadcast after a theme or accent color change; `sender` is always `null` and `EventArgs` is empty |
| `Apply(ApplicationTheme)` | `void` | Switches theme; the accent color is re-read from system settings |
| `Apply(ApplicationTheme, Color)` | `void` | Switches theme with an explicit accent color (system settings are not read) |
| `Apply(FrameworkElement)` | `void` | Injects the current theme into one element's resource scope for localized theming; the element is added to the refresh list and follows later theme changes automatically. Passing `null` returns immediately |
| `ApplySystemTheme()` | `void` | Equivalent to `Apply(ApplicationTheme.System)` |
| `RefreshAccent()` | `void` | Re-reads only the system accent color, theme unchanged; corresponds to `WM_DWMCOLORIZATIONCOLORCHANGED` |
| `RefreshSystemColors()` | `void` | Re-reads the system accent color and the application theme; **only takes effect when `CurrentTheme == System`**, otherwise it returns immediately |

The internal order of `Apply` is: rebuild the palette → `Publish()` (create a new theme dictionary instance and replace
the old dictionary in every registered scope) → raise `ThemeChanged`. Registered scopes are held as `WeakReference<ResourceDictionary>` so they never block collection; when a dictionary has been merged read-only elsewhere the failure is ignored silently and controls still resolve tokens from other scopes.

### `ApplicationTheme` enum

| Member | Description |
| --- | --- |
| `Light` | Light |
| `Dark` | Dark |
| `System` | Follows the Windows app-theme setting (reads the `AppsUseLightTheme` registry value) |

The same source file, `Theming/ApplicationTheme.cs`, also defines the window enums tied to theming
(`WindowBackdropType`: `None` / `Mica` / `Acrylic` / `Tabbed`;
`WindowCornerPreference`: `Default` / `DoNotRound` / `Round` / `RoundSmall`), see [window.md](window.md).

### Reacting to system changes

`SystemThemeWatcher.Watch(Window)` / `Unwatch(Window)` hook the window's `HwndSource` message stream to listen for
`WM_DWMCOLORIZATIONCOLORCHANGED` (→ `RefreshAccent()`, re-derives in every mode) and
`WM_SETTINGCHANGE` / `WM_SYSCOLORCHANGE` / `WM_THEMECHANGED` (→ `RefreshSystemColors()`).
`FluentWindow` already attaches the hook by default in `OnSourceInitialized` and removes it automatically when the
window closes; a plain `Window` that wants to follow the system just calls `Watch` at the same point.

### Typical usage

```csharp
using System.Windows.Media;
using WpfUi.Common.Theming;

// Apply once at startup (pick one)
ApplicationThemeManager.Apply(ApplicationTheme.Light);
ApplicationThemeManager.Apply(ApplicationTheme.Dark);
ApplicationThemeManager.Apply(ApplicationTheme.System);
ApplicationThemeManager.ApplySystemTheme();          // same as the line above

// Custom accent color
ApplicationThemeManager.Apply(ApplicationTheme.Dark, Color.FromRgb(0, 153, 188));

// Current state
ApplicationTheme requested = ApplicationThemeManager.CurrentTheme;
ApplicationTheme actual = ApplicationThemeManager.EffectiveTheme;
FluentPalette palette = ApplicationThemeManager.Palette;
Color accent = ApplicationThemeManager.AccentColor;

// Localized theming: merge the tokens into one element's resource dictionary
ApplicationThemeManager.Apply(myUserControl);

// Refresh after a system settings change (only effective while following the system)
ApplicationThemeManager.RefreshSystemColors();
ApplicationThemeManager.RefreshAccent();

// Subscribe to theme changes to repaint custom-drawn content
ApplicationThemeManager.ThemeChanged += OnThemeChanged;
```

```csharp
private static void OnThemeChanged(object sender, System.EventArgs e)
{
    // Custom-drawn controls repaint here
}
```

## Accent color

`AccentColor` (`WpfUi.Common.Theming`, static class) reads the system color and derives the accent variants:

| Member | Signature | Description |
| --- | --- | --- |
| `Default` | `static readonly Color` | `#FF0078D4`, the fallback used when the registry cannot be read |
| `GetSystemAccent()` | `public static Color` | Reads `HKCU\Software\Microsoft\Windows\DWM\AccentColor` (the DWORD is `0xAABBGGRR`); falls back to `Default` on exceptions or a missing value. Alpha is always forced to `FF` |
| `IsSystemThemeDark()` | `public static bool` | Reads `AppsUseLightTheme` under `HKCU\…\CurrentVersion\Themes\Personalize`; a value of `0` means dark. Returns `false` when unreadable |
| `Luminance(Color)` | `public static float` | `(0.2126R + 0.7152G + 0.0722B) / 255`, returns 0..1 |
| `Blend(Color top, Color bottom)` | `public static Color` | Composites the alpha-bearing `top` over the opaque `bottom` and returns an opaque color; returns `top` directly when `top.A == 255` and `bottom` when `== 0`. WPF brushes composite alpha themselves, so this is only needed for manual layering |
| `Blend(Color top, Color bottom, float opacity)` | `internal static Color` | Scales `top`'s alpha by `opacity` first, then composites (used internally by the derivation) |
| `FillAccent(FluentPalette, Color)` | `internal static void` | Fills every derived accent token in the palette from the accent color; called by `Apply` / `RefreshAccent` |
| `IsBright(Color)` | `internal static bool` | Threshold restated on the same basis: `Luminance × 255 > 140`, equivalent to the blueprint's `0.55f` |

Derivation rules of `FillAccent` (coefficients match WinformUi; `Shift` changes lightness in HSV, and brightening also lowers saturation by `amount × 0.35`):

- Light theme: `Primary = lightness −0.16`, `Secondary = −0.32`, `Tertiary = −0.48`;
  dark theme: `Primary = +0.18`, `Secondary = +0.34`, `Tertiary = +0.50`,
  matching `SystemAccentColorPrimary/Secondary/Tertiary`.
- `AccentFillDefault = Secondary`; `AccentFillSecondary = Blend(Secondary, SolidBackgroundFillBase, 0.9)`;
  `AccentFillTertiary = …0.8`.
- `AccentTextFillPrimary = Secondary`, `AccentTextFillSecondary = Tertiary`, `AccentTextFillTertiary = Primary`.
- `AccentFillSelectedTextBackground = the accent color itself` (text selection background); `SystemFillAttention` is also overwritten with the accent color.
- `TextOnAccentPrimary/Secondary/Disabled` pick black or white automatically based on the lightness of `Secondary`:
  when bright (`Luminance > 0.55`) → `#E4000000` / `#80000000` / `#77000000`,
  when dark → `#FFFFFFFF` / `#B3FFFFFF` / `#A3FFFFFF`.

A custom accent color only has to be passed into `Apply(theme, accent)`; all derivations above are recomputed
automatically. When no color is passed, the system accent color is re-read on every `Apply`.

## Design token reference

### Source and generation

The color tokens are defined in `Theming/FluentPalette.cs`; that file and `FluentPalette.ResourceProjection.cs` **are
generated by `tools/gen_palette.py` from the blueprint source
`F:/winformUi/src/WinformUi/Theming/FluentPalette.cs`**. Never edit the values by hand; to add a token, change the
WinformUi source or the script's filter rules and regenerate:

```bash
python tools/gen_palette.py                       # reads the blueprint source by default
python tools/gen_palette.py --source <path to FluentPalette.cs> --out <output directory>
```

The generator collects every `public Color X { get; internal set; }` declaration in the source file as the token
list, then extracts values from the `X = C("#AARRGGBB")` assignments inside the `CreateLight()` / `CreateDark()`
method bodies; tokens that receive no assignment in either method are treated as accent-derived and left for
`FillAccent` at runtime. The script prints the total token count when it finishes.

The public surface of `FluentPalette`:

- 96 `Color` token properties (85 static + 11 accent-derived), all with `internal set`;
- A matching `Brush` property per token, `{Token}Brush`: a frozen `SolidColorBrush` cached by resource key.
  The palette instance is rebuilt on every `Apply`, so the cache needs no invalidation logic;
- `Theme` (`ApplicationTheme`, the resolved Light/Dark), `ThemeName` (`"Light"` / `"Dark"`),
  and the `CreateLight()` / `CreateDark()` factories.

The Light / Dark columns below come from the literals in `CreateLight()` / `CreateDark()`. Rows marked with \* are
overwritten by `FillAccent` during `Apply`; the static values are only a fallback.

#### Global and text fills

| Token | Light | Dark | Purpose |
| --- | --- | --- | --- |
| `ApplicationBackground` | `#FFFAFAFA` | `#FF202020` | Solid-color fallback background for the window; referenced by default from `FluentWindow.Background` |
| `TextFillPrimary` | `#E4000000` | `#FFFFFFFF` | Body text |
| `TextFillSecondary` | `#9E000000` | `#C5FFFFFF` | Secondary text, helper text |
| `TextFillTertiary` | `#72000000` | `#87FFFFFF` | Placeholder / weak text, icons |
| `TextFillDisabled` | `#5C000000` | `#5DFFFFFF` | Disabled text |
| `TextPlaceholder` | `#9E000000` | `#87FFFFFF` | Input placeholder text |
| `TextFillInverse` | `#FFFFFFFF` | `#E4000000` | Inverted text (dark overlay surfaces, badges) |
| `AccentTextFillDisabled` | `#5C000000` | `#5DFFFFFF` | Disabled state of accent-colored links/text |
| `TextOnAccentSelectedText` | `#FFFFFFFF` | `#FFFFFFFF` | Selection text color |
| `TextOnAccentPrimary` \* | `#FFFFFFFF` | `#FF000000` | Primary text on an accent background (black or white by lightness) |
| `TextOnAccentSecondary` \* | `#B3FFFFFF` | `#80000000` | Secondary text on an accent background |
| `TextOnAccentDisabled` \* | `#A3FFFFFF` | `#77000000` | Disabled text on an accent background |

#### Control fills

| Token | Light | Dark | Purpose |
| --- | --- | --- | --- |
| `ControlFillDefault` | `#B3FFFFFF` | `#0FFFFFFF` | Normal-state control fill (Secondary appearance background) |
| `ControlFillSecondary` | `#80F9F9F9` | `#15FFFFFF` | Control hover fill |
| `ControlFillTertiary` | `#4DF9F9F9` | `#08FFFFFF` | Control pressed fill |
| `ControlFillDisabled` | `#4DF9F9F9` | `#0BFFFFFF` | Control disabled fill |
| `ControlFillTransparent` | `#00FFFFFF` | `#00FFFFFF` | Normal base for the `Transparent` appearance |
| `ControlFillInputActive` | `#FFFFFFFF` | `#B31E1E1E` | Focused input fill |
| `ControlStrongFillDefault` | `#72000000` | `#8BFFFFFF` | High-contrast fill such as the scroll bar thumb |
| `ControlStrongFillDisabled` | `#51000000` | `#3FFFFFFF` | Disabled state of the high-contrast fill |
| `ControlSolidFillDefault` | `#FFFFFFFF` | `#FF454545` | Opaque solid fill (check box squares and similar) |
| `SubtleFillTransparent` | `#00FFFFFF` | `#00FFFFFF` | Subtle fill baseline (fully transparent) |
| `SubtleFillSecondary` | `#09000000` | `#0FFFFFFF` | List item / menu item hover |
| `SubtleFillTertiary` | `#06000000` | `#0AFFFFFF` | List item / menu item pressed |
| `SubtleFillDisabled` | `#00FFFFFF` | `#00FFFFFF` | Disabled subtle fill |
| `ControlAltFillTransparent` | `#00FFFFFF` | `#00FFFFFF` | Alternate fill (fully transparent) |
| `ControlAltFillSecondary` | `#06000000` | `#19000000` | Alternate fill, e.g. list striping |
| `ControlAltFillTertiary` | `#0F000000` | `#0BFFFFFF` | Stronger alternate fill |
| `ControlAltFillQuarternary` | `#18000000` | `#12FFFFFF` | Stronger alternate fill again |
| `ControlAltFillDisabled` | `#00FFFFFF` | `#00FFFFFF` | Disabled alternate fill |
| `ControlOnImageFillDefault` | `#C9FFFFFF` | `#B31C1C1C` | Normal fill for controls over images / accent colors |
| `ControlOnImageFillSecondary` | `#FFF3F3F3` | `#FF1A1A1A` | Hover fill of the same family |
| `ControlOnImageFillTertiary` | `#FFEBEBEB` | `#FF131313` | Pressed fill of the same family |
| `ControlOnImageFillDisabled` | `#00FFFFFF` | `#FF1E1E1E` | Disabled state of the same family |
| `AccentFillDisabled` | `#37000000` | `#28FFFFFF` | Disabled background of accent buttons |

#### Strokes

| Token | Light | Dark | Purpose |
| --- | --- | --- | --- |
| `ControlStrokeDefault` | `#0F000000` | `#12FFFFFF` | Normal control stroke |
| `ControlStrokeSecondary` | `#29000000` | `#18FFFFFF` | Darkened bottom edge of an elevated stroke |
| `ControlStrokeTertiary` | `#9E000000` | `#C5FFFFFF` | Strongest stroke; the source comment restricts it to strong-stroke semantics, never as a normal border |
| `ControlStrokeOnAccentDefault` | `#14FFFFFF` | `#14FFFFFF` | Normal stroke of accent buttons |
| `ControlStrokeOnAccentSecondary` | `#66000000` | `#23000000` | Bottom edge of the elevated accent stroke |
| `ControlStrokeOnAccentTertiary` | `#37000000` | `#37000000` | Third-level accent stroke |
| `ControlStrokeOnAccentDisabled` | `#0F000000` | `#33000000` | Disabled accent stroke |
| `ControlStrokeForStrongFillWhenOnImage` | `#59FFFFFF` | `#6B000000` | Stroke when a strong fill sits on an image |
| `CardStrokeDefault` | `#0F000000` | `#19000000` | Semi-transparent card stroke |
| `CardStrokeDefaultSolid` | `#FFEBEBEB` | `#FF1C1C1C` | Opaque card stroke (pairs with `CardStrokeDefault` to form the dimensional stroke) |
| `ControlStrongStrokeDefault` | `#72000000` | `#8BFFFFFF` | Strong stroke (scroll bar track, radio button) |
| `ControlStrongStrokeDisabled` | `#37000000` | `#28FFFFFF` | Disabled strong stroke |
| `SurfaceStrokeDefault` | `#66757575` | `#66757575` | Outer stroke of the window/surface, same value in both themes |
| `SurfaceStrokeFlyout` | `#0F000000` | `#33000000` | 1px inner stroke of an overlay surface |
| `SurfaceStrokeInverse` | `#15FFFFFF` | `#0F000000` | Inverted surface stroke |
| `DividerStrokeDefault` | `#0F000000` | `#15FFFFFF` | Divider line (`FluentSeparator`) |
| `FocusStrokeOuter` | `#E4000000` | `#FFFFFFFF` | Outer ring of keyboard focus (2px) |
| `FocusStrokeInner` | `#B3FFFFFF` | `#B3000000` | Inner ring of keyboard focus (1px) |
| `KeyboardFocusBorder` | `#BE000000` | `#87FFFFFF` | Keyboard focus border color |

#### Cards, layers and background

| Token | Light | Dark | Purpose |
| --- | --- | --- | --- |
| `CardBackgroundFillDefault` | `#B3FFFFFF` | `#0DFFFFFF` | **Semi-transparent** card fill, for cards layered over the page background only (`FluentCard` / lists / carousel) |
| `CardBackgroundFillSecondary` | `#80F6F6F6` | `#08FFFFFF` | Secondary card / page background, normal fill of the `Info` appearance |
| `SmokeFillDefault` | `#4D000000` | `#4D000000` | Dialog / Drawer scrim, same value in both themes |
| `LayerFillDefault` | `#80FFFFFF` | `#4C3A3A3A` | Popup background (semi-transparent, same-named blueprint token) |
| `LayerFillAlt` | `#FFFFFFFF` | `#0DFFFFFF` | Alternate popup background |
| `LayerOnAcrylicFillDefault` | `#40FFFFFF` | `#09FFFFFF` | Layer fill over Acrylic |
| `LayerOnAccentAcrylicFillDefault` | `#40FFFFFF` | `#09FFFFFF` | Layer fill over accent Acrylic |
| `AcrylicBackgroundFillDefault` | `#FFF9F9F9` | `#FF2C2C2C` | Acrylic solid-color fallback / dialog background |
| `LayerOnMicaBaseAltFillDefault` | `#B3FFFFFF` | `#733A3A3A` | Layer over Mica Alt |
| `LayerOnMicaBaseAltFillSecondary` | `#0A000000` | `#0FFFFFFF` | Secondary layer over Mica Alt |
| `LayerOnMicaBaseAltFillTertiary` | `#FFF9F9F9` | `#FF2C2C2C` | Third layer over Mica Alt |
| `LayerOnMicaBaseAltFillTransparent` | `#00000000` | `#00FFFFFF` | Transparent layer over Mica Alt |
| `SolidBackgroundFillBase` | `#FFF3F3F3` | `#FF202020` | Solid base background; the compositing base for accent derivation; the shell color of scrim-backed dialogs |
| `SolidBackgroundFillSecondary` | `#FFEEEEEE` | `#FF1C1C1C` | Solid secondary background |
| `SolidBackgroundFillTertiary` | `#FFF9F9F9` | `#FF282828` | Solid tertiary background |
| `SolidBackgroundFillQuarternary` | `#FFFFFFFF` | `#FF2C2C2C` | **Opaque** overlay surface fill (Popup / Drawer / Toast / drop-down panel) |
| `SolidBackgroundFillBaseAlt` | `#FFDADADA` | `#FF0A0A0A` | Alternate solid base background |

#### Semantic colors

| Token | Light | Dark | Purpose |
| --- | --- | --- | --- |
| `SystemFillAttention` \* | `#FF0078D4` | `#FF4CC2FF` | Attention / information; overwritten with the current accent color during `Apply` |
| `SystemFillInformational` | `#FF8A8A8A` | `#FF9D9D9D` | Neutral info icon |
| `SystemFillSuccess` | `#FF0F7B0F` | `#FF6CCB5F` | Success |
| `SystemFillCaution` | `#FF9D5D00` | `#FFFCE100` | Warning |
| `SystemFillCritical` | `#FFC42B1C` | `#FFFF99A4` | Error / danger |
| `SystemFillNeutral` | `#72000000` | `#8BFFFFFF` | Neutral indicator (semi-transparent) |
| `SystemFillSolidNeutral` | `#FF8A8A8A` | `#FF9D9D9D` | Neutral indicator (solid) |
| `SystemFillAttentionBackground` | `#80F6F6F6` | `#08FFFFFF` | Info bar / light background of the `Info` appearance |
| `SystemFillSuccessBackground` | `#FFDFF6DD` | `#FF393D1B` | Light success background |
| `SystemFillCautionBackground` | `#FFFFF4CE` | `#FF433519` | Light warning background |
| `SystemFillCriticalBackground` | `#FFFDE7E9` | `#FF442726` | Light danger background |
| `SystemFillNeutralBackground` | `#06000000` | `#08FFFFFF` | Light neutral background |
| `SystemFillSolidAttentionBackground` | `#FFF7F7F7` | `#FF2E2E2E` | Solid info bar background |
| `SystemFillSolidNeutralBackground` | `#FFF3F3F3` | `#FF2E2E2E` | Solid neutral background |

#### Accent-derived tokens (written at runtime)

These 11 tokens receive **no assignment** in `CreateLight()` / `CreateDark()`; `AccentColor.FillAccent` computes
them on every `Apply` / `RefreshAccent`, so the Light / Dark columns below state the derivation formula
(coefficients in the previous chapter):

| Token | Light | Dark | Purpose |
| --- | --- | --- | --- |
| `SystemAccentColor` | Accent color as-is | Accent color as-is | Reference to the raw color |
| `SystemAccentColorPrimary` | Lightness −0.16 | Lightness +0.18 | First-level variant |
| `SystemAccentColorSecondary` | Lightness −0.32 | Lightness +0.34 | Second-level variant, i.e. `AccentFillDefault` |
| `SystemAccentColorTertiary` | Lightness −0.48 | Lightness +0.50 | Third-level variant |
| `AccentFillDefault` | = `Secondary` | = `Secondary` | Normal background of accent buttons (aligned with WinUI `AccentFillColorDefault`) |
| `AccentFillSecondary` | `Secondary` composited at 0.9 over `SolidBackgroundFillBase` | Same as left | Hover of accent buttons |
| `AccentFillTertiary` | `Secondary` composited at 0.8 over `SolidBackgroundFillBase` | Same as left | Pressed state of accent buttons |
| `AccentTextFillPrimary` | = `Secondary` | = `Secondary` | Accent-colored text |
| `AccentTextFillSecondary` | = `Tertiary` | = `Tertiary` | Secondary accent-colored text |
| `AccentTextFillTertiary` | = `Primary` | = `Primary` | Tertiary accent-colored text |
| `AccentFillSelectedTextBackground` | Accent color as-is | Accent color as-is | Text selection background |

That is **96 color tokens** in total (85 static + 11 accent-derived), matching the blueprint WinformUi by name and
value; only the color type moved from GDI to `System.Windows.Media.Color`, and frozen brushes plus the resource
projection were added. Of these, `LayerFillAlt`, `SurfaceStrokeInverse`, `SystemFillSolidNeutral` and
`SolidBackgroundFillBaseAlt` are currently defined in the palette but not referenced by any style or control; they
are kept so the token table stays fully aligned with the blueprint, and custom drawing can consume them directly.

### Resource projection: key naming

`FluentPalette.WriteResources` publishes every token under **two** keys at once, by mechanical concatenation:

- `{Token}Color` → a `System.Windows.Media.Color` value;
- `{Token}Brush` → a frozen `SolidColorBrush` value.

So `TextFillPrimary` is published as `TextFillPrimaryColor` / `TextFillPrimaryBrush`; `SystemAccentColor` becomes
`SystemAccentColorColor` / `SystemAccentColorBrush` (tokens whose name already ends in `Color` still get the suffix
appended). All 96 tokens = 192 color/brush keys, plus three state keys: `ThemeName` (the string `"Light"` / `"Dark"`),
`IsLightTheme` and `IsDarkTheme` (`bool`, usable directly as a template trigger condition).

Besides palette tokens the theme dictionary holds three further kinds of keys:

**Metric keys (22, `FluentMetrics.Populate`)**

| Key | Type | Value |
| --- | --- | --- |
| `ControlCornerRadius` / `DefaultControlCornerRadius` | `CornerRadius` | 4 |
| `ControlSmallCornerRadius` | `CornerRadius` | 3 |
| `CardCornerRadius` | `CornerRadius` | 8 |
| `OverlayCornerRadius` / `OverlayCornerRadiusValue` | `CornerRadius` / `double` | 8 |
| `ControlBorderThickness` / `CardBorderThickness` | `Thickness` | 1 |
| `FocusBorderThickness` | `Thickness` | 2 |
| `ControlHeight` / `ControlSmallHeight` / `ControlLargeHeight` | `double` | 32 / 24 / 40 |
| `GapSmall` / `GapMedium` / `GapLarge` | `double` | 4 / 8 / 12 |
| `PageMargin` | `Thickness` | 12 (all four sides) |
| `FastAnimationDuration` / `MediumAnimationDuration` / `SlowAnimationDuration` | `int` (milliseconds) | 90 / 170 / 250 |
| `DefaultIconFontSize` | `double` | 16 |
| `DefaultFontSize` | `double` | 14 |
| `TransientDisplacementShadow` | `Thickness` | `0,0,0,0` |

**Font keys (13, `PopulateFonts`)**: `UiTextFontFamily`, `UiDisplayFontFamily`,
`UiSystemIconFontFamily`, `FluentSystemIcons` / `FluentSystemIconsRegular`, `FluentSystemIconsFilled`,
plus `CaptionFontSize` / `BodyFontSize` / `BodyLargeFontSize` / `SubtitleFontSize` /
`TitleFontSize` / `TitleLargeFontSize` / `DisplayFontSize`.

**Composite brush keys (106, `PopulateCompositeBrushes`)**: built by combining tokens, referenced directly in styles.

| Key family | Key | Composition |
| --- | --- | --- |
| Elevated border | `ControlElevationBorderBrush`, `TextControlElevationBorderBrush`, `CardElevationBorderBrush`, `ControlOnImageElevationBorderBrush` | Vertical gradient, light on top and heavy at the bottom (`LinearGradientBrush`, absolute coordinates 0→3 DIP with the axis pivoted to the bounding-box centerline, so the gradient band lands only within the bottom 3 DIP). Input fields use the same stroke tier as buttons |
| Focus rect | `FocusVisualPrimaryBrush`, `FocusVisualSecondaryBrush` | `FocusStrokeOuterBrush` / `FocusStrokeInnerBrush` |
| Accent button | `AccentButtonBackgroundBrush`, `AccentButtonBackgroundPointerOverBrush`, `AccentButtonBackgroundPressedBrush`, `AccentButtonBackgroundDisabledBrush`, `AccentButtonForegroundBrush`, `AccentButtonBorderBrush` | `AccentFillDefault/Secondary/Tertiary/Disabled`, `TextOnAccentPrimary`, `ControlStrokeOnAccentDefault` |
| Subtle fill aliases | `SubtleFillColorSecondaryBrush`, `SubtleFillColorTertiaryBrush` | Same values as `SubtleFillSecondaryBrush` / `SubtleFillTertiaryBrush`; the key names match the WinUI variables |
| Appearance matrix | `{appearance}ButtonBackgroundBrush` / `…Hover` / `…Pressed` / `…Disabled`, `{appearance}ButtonForegroundBrush` / `…Hover` / `…Pressed` / `…Disabled`, `{appearance}ButtonBorderBrush` | 10 prefixes × 9 keys = 90. Prefixes are `Secondary` `Primary` `Info` `Success` `Caution` `Danger` `Transparent` `Dark` `Light` `Link`; `Link` has no public `ControlAppearance` value and exists so `FluentHyperlinkButton` can take accent-colored text; `Dark` / `Light` are fixed constants that do not follow the theme. The hover foreground equals the normal one |
| Aliases | `SecondaryButtonBorderBrush`, `PrimaryButtonBorderBrush` | Point to `ControlElevationBorderBrush` / `ControlOnImageElevationBorderBrush` |

The appearance matrix values are attached at runtime by `AppearanceBehavior` through `SetResourceReference` on the
control's `Background` / `Foreground` / `BorderBrush` (switching prefix/suffix on hover, pressed, disabled and
selected state changes); properties the user explicitly set to a concrete value are no longer overwritten.

## Interface text

No control caption in the library is hardcoded Chinese: default button text, the fallback tab title and
template tooltips all come from the `UiText` (static class) table, resolved by the language of
`CultureInfo.CurrentUICulture` — the `zh` language takes the Simplified Chinese column, everything else English.
The library ships no satellite assemblies and exposes no switch to force a language.

### `UiText` (static class)

| Member | Returns | Notes |
| --- | --- | --- |
| `PreferChinese` | `bool` | Whether the Chinese column is in effect. Looks only at whether `TwoLetterISOLanguageName` is `zh`, so `zh-CN` / `zh-TW` / `zh-Hans` all land on Simplified Chinese. |
| `Get(string key)` | `string` | Reads one entry. Key lookup ignores case; a key absent from the table is returned verbatim (better to show a misspelled key in the UI than to throw while a template loads); null yields an empty string. |
| `Format(string key, params object[] args)` | `string` | Reads an entry containing `{0}` and formats it with `CurrentUICulture`. |
| `Confirm` | `string` | literal Chinese `确定` / `OK`, equivalent to `Get("Confirm")`. |
| `Cancel` | `string` | literal Chinese `取消` / `Cancel`. |
| `TabFallback(int index)` | `string` | literal Chinese `页签 3` / `Tab 3`. |
| `Keys` | `IEnumerable&lt;string&gt;` | Every key in the table. |

### Keys and where they are used

In XAML write `{ui:UiText key}`, where `ui` is the namespace `http://schemas.wpfui-common/2026/xaml` (the type lives in `WpfUi.Common.Markup`). The type behind that syntax is `UiTextExtension` (derived from `MarkupExtension`, with `[ContentProperty("Key")]` and `[ConstructorArgument("key")]`; `ProvideValue` simply calls `UiText.Get`), so `new UiTextExtension("NewTab")` in C# and `{ui:UiText NewTab}` in XAML are equivalent. Lookup happens while parsing, and changing the culture does not re-run elements that were already parsed.

| Key | Chinese | English | Used by |
| --- | --- | --- | --- |
| `Confirm` | 确定 | OK | The `FluentCalendarWithClock.ConfirmText` default, and the content of `PART_Confirm` in the template | <!--lang-->
| `Cancel` | 取消 | Cancel | The `FluentCalendarWithClock.CancelText` default, and the content of `PART_Cancel` in the template | <!--lang-->
| `TabFallback` | 页签 {0} | Tab {0} | The tab title `FluentTabView.AddTab` falls back to when no title is given | <!--lang-->
| `GoToSlide` | 跳到这一页 | Go to this page | The `ToolTip` of a `FluentCarousel` indicator dot | <!--lang-->
| `PreviousPage` | 上一页 | Previous page | The `ToolTip` of the `FluentCarousel` left arrow `PART_PreviousButton` | <!--lang-->
| `NextPage` | 下一页 | Next page | The `ToolTip` of the `FluentCarousel` right arrow `PART_NextButton` | <!--lang-->
| `Back` | 返回上一页 | Back | The `PART_BackButton` of `FluentNavigationView` | <!--lang-->
| `TogglePane` | 展开或收起导航栏 | Show or hide the navigation pane | The `PART_PaneToggle` of `FluentNavigationView` | <!--lang-->
| `GroupByCategory` | 按分类分组 | Group by category | The `PART_CategorizedButton` in the `FluentPropertyGrid` toolbar | <!--lang-->
| `ShowAlphabetically` | 按名称平铺 | Show alphabetically | The `PART_AlphabeticalButton` in the `FluentPropertyGrid` toolbar | <!--lang-->
| `ReloadValues` | 重新读取值 | Reload values | The `PART_ReloadButton` in the `FluentPropertyGrid` toolbar | <!--lang-->
| `NewTab` | 新建页签 | New tab | The `PART_AddButton` of `FluentTabView` | <!--lang-->
| `OK` | 确定 | OK | The OK button label of `FluentMessageBox` (same wording as `Confirm`; the key is the blueprint literal) | <!--lang-->
| `Yes` | 是 | Yes | The Yes button label of `FluentMessageBox` | <!--lang-->
| `No` | 否 | No | The No button label of `FluentMessageBox` | <!--lang-->
| `Retry` | 重试 | Retry | The Retry button label of `FluentMessageBox` | <!--lang-->
| `Abort` | 中止 | Abort | The Abort button label of `FluentMessageBox` | <!--lang-->
| `Ignore` | 忽略 | Ignore | The Ignore button label of `FluentMessageBox` | <!--lang-->
| `Close` | 关闭 | Close | The `FluentContentDialog.CloseButtonText` default | <!--lang-->
| `Loading` | 加载中... | Loading... | The `FluentLoadingScreen.LoadingText` default | <!--lang-->
| `Search` | 搜索 | Search | The `FluentSearchBar.PlaceholderText` default | <!--lang-->
| `Available` | 可选项 | Available | The `FluentTransfer.SourceTitle` default | <!--lang-->
| `Selected` | 已选项 | Selected | The `FluentTransfer.TargetTitle` default | <!--lang-->
| `On` | 开 | On | The `FluentToggleSwitch.OnContent` default | <!--lang-->
| `Off` | 关 | Off | The `FluentToggleSwitch.OffContent` default | <!--lang-->
| `PickDate` | 选择日期 | Pick a date | The `FluentCalendarDatePicker.PlaceholderText` default | <!--lang-->
| `PickDateTime` | 选择日期时间 | Pick a date and time | The `FluentDateTimePicker.PlaceholderText` default | <!--lang-->
| `LogFollow` | 跟随最新一条 | Follow the newest entry | The `PART_AutoScroll` tooltip in `FluentLogView` and `FluentConsole` | <!--lang-->
| `LogCopy` | 复制可见内容 | Copy visible text | The `PART_Copy` tooltip in both controls | <!--lang-->
| `LogClear` | 清空 | Clear | The `PART_Clear` tooltip in both controls | <!--lang-->
| `LogEmpty` | 暂无日志 | No log entries | The `FluentLogView` placeholder when `EmptyMessage` is empty | <!--lang-->
| `LogStatus` | {0} / {1} 条 | {0} of {1} entries | The `FluentLogView` status line (`PART_Status`: visible / resident) | <!--lang-->
| `LogTrimmed` | 已丢弃 {0} 条 | {0} trimmed | Suffix on the `FluentLogView` status line, only when `TrimmedCount > 0` | <!--lang-->
| `LogUnread` | {0} 条新日志 | {0} new entries | The `PART_Unread` chip text of `FluentLogView` | <!--lang-->
| `ConsoleStatus` | {0} 行 | {0} lines | The `FluentConsole` status line | <!--lang-->
| `ConsoleTrimmed` | 已丢弃 {0} 行 | {0} lines dropped | Suffix on the `FluentConsole` status line | <!--lang-->
| `ConsoleEmpty` | 暂无输出 | No output | The `FluentConsole` placeholder when `EmptyMessage` is empty | <!--lang-->

The fifteen keys from `OK` to `PickDateTime` are named after the blueprint's own English caption (case-insensitive), so a call such as
`UiText.Get("Yes")` reuses exactly the same wording as the control does. The last ten keys are shared by the log view and the streaming
terminal; they are named after the control family rather than the blueprint (which has no equivalent), and the four with `{0}` / `{1}`
placeholders are always resolved through `UiText.Format`.

### When the language is resolved

Each of the three places resolves text once; changing `CurrentUICulture` later does not refresh what was already read:

| Location | Resolved at | Scope |
| --- | --- | --- |
| Dependency property defaults | Type initialization, i.e. first use of that control in the process | Every instance created afterwards of that type |
| Text inside library templates | First load of that template | Every later instantiation of that template |
| `{ui:UiText …}` in the host's own XAML | Every parse | The single element being parsed |

So the host must set the culture **before creating any control**; the usual place is the `App` constructor:

```csharp
System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
```

To use different wording, set the property (`ConfirmText`, `ToolTip`, `CloseButtonText`) or rewrite captions through
`FluentMessageBox.ButtonContent`. The `FluentMessageBox` captions (`OK` / `Cancel` / `Yes` / `No` / `Retry` /
`Abort` / `Ignore`) are in the table too, keyed by the blueprint literal: with no `ButtonContent` the buttons follow
**always the English literal**, so a host that rewrites by English label keeps working in every language.
A message box resolves its captions each time it rebuilds the buttons (changing `Buttons` or showing it again picks up
the new culture), so it is not bound by the type-initialization rule above. The blueprint's own
`FluentCalendarWithClock` buttons read `OK` / `Cancel`, which is what this library shows under an English culture.

## Metrics and typography

### `FluentMetrics` (static class)

Non-color tokens **do not change with the theme**; the `double`/`int` constants can be referenced directly from C#,
and styles can also go through the dynamic resource keys (key names in the table above). Styles and animation
durations in this library mostly read the constants from code; shadows are declared in place as a
`DropShadowEffect` in styles and are not palette tokens.

| Member | Value | Description |
| --- | --- | --- |
| `ControlCornerRadius` | 4 | Button / input corner radius |
| `ControlSmallCornerRadius` | 3 | Small control corner radius |
| `CardCornerRadius` | 8 | Card corner radius |
| `OverlayCornerRadius` | 8 | Overlay corner radius |
| `ControlBorderThickness` | 1 | Control stroke width |
| `CardBorderThickness` | 1 | Card stroke width |
| `FocusBorderThickness` | 2 | Focus rect outer ring width |
| `ControlHeight` | 32 | Standard control height |
| `ControlSmallHeight` | 24 | Small control height |
| `ControlLargeHeight` | 40 | Large control height |
| `GapSmall` | 4 | Spacing scale: tight adjacency |
| `GapMedium` | 8 | Spacing scale: regular |
| `GapLarge` | 12 | Spacing scale: between groups |
| `PageMargin` | 12 | Page inner padding |
| `FastAnimationDuration` | 90 | Milliseconds, micro feedback (press, check) |
| `MediumAnimationDuration` | 170 | Milliseconds, regular transitions (flip, expand) |
| `SlowAnimationDuration` | 250 | Milliseconds, large displacements (carousel focus) |
| `IconSize` | `FluentTypography.DefaultIconFontSize` (16) | Default icon edge length |

### `FluentTypography` (static class)

Font sizes are raw **DIP** values and can be used directly as the WPF `FontSize` (the blueprint converts to points,
this library does not).

| Member | Size (DIP) | Description |
| --- | --- | --- |
| `CaptionSize` | 12 | Caption text |
| `BodySize` | 14 | Body text |
| `BodyLargeSize` | 18 | Large body text |
| `SubtitleSize` | 20 | Subtitle |
| `TitleSize` | 28 | Title |
| `TitleLargeSize` | 40 | Large title |
| `DisplaySize` | 68 | Display text |
| `DefaultIconFontSize` | 16 | Default icon font size |

| Member | Type | Value |
| --- | --- | --- |
| `TextFamily` | `const string` | `Segoe UI Variable Text, Segoe UI` |
| `DisplayFamily` | `const string` | `Segoe UI Variable Display, Segoe UI` |
| `SystemIconFamily` | `const string` | `Segoe Fluent Icons, Segoe MDL2 Assets` |
| `EmbeddedRegularIconFont` | `const string` | `Resources/Fonts/FluentSystemIcons-Regular.ttf#FluentSystemIcons-Regular` |
| `EmbeddedFilledIconFont` | `const string` | `Resources/Fonts/FluentSystemIcons-Filled.ttf#FluentSystemIcons-Filled` |
| `EmbeddedRegularIconUri` / `EmbeddedFilledIconUri` | `string` | The two entries above prefixed with `pack://application:,,,/WpfUi.Common;component/`, giving the full Uri for XAML or documentation references |
| `Text` / `Display` / `SystemIcon` / `RegularIcon` / `FilledIcon` | `FontFamily` | Lazily created font family instances, one per family name above |
| `Glyph(int codepoint)` | `string` | Converts a code point into a glyph string; returns an empty string for `<= 0` |

Embedded icon fonts must be built with the two-argument `new FontFamily(baseUri, relativeName)` constructor; handing the
whole `pack://…ttf#familyName` string to the single-argument constructor does not throw but silently falls back to boxes
(the source comment records this pitfall). `RegularIcon` carries the `SymbolRegular` code points and `FilledIcon` carries `SymbolFilled`.

### Style dictionary summary

`Themes/Controls.xaml` merges 33 category-split style dictionaries into one; both `ControlsDictionary` and
`Themes/Generic.xaml` point at it (the list is taken directly from the `MergedDictionaries` of `Themes/Controls.xaml`):

| # | Dictionary (`Themes/Controls/`) | # | Dictionary |
| --- | --- | --- | --- |
| 1 | `Common.xaml` | 16 | `FluentTab.xaml` |
| 2 | `FluentButton.xaml` | 17 | `FluentMisc.xaml` |
| 3 | `FluentTitleBar.xaml` | 18 | `FluentTag.xaml` |
| 4 | `FluentCard.xaml` | 19 | `FluentContainers.xaml` |
| 5 | `FluentBasic.xaml` | 20 | `FluentChoice.xaml` |
| 6 | `FluentCheck.xaml` | 21 | `FluentClock.xaml` |
| 7 | `FluentInput.xaml` | 22 | `FluentCarousel.xaml` |
| 8 | `FluentSlider.xaml` | 23 | `FluentCalendarClock.xaml` |
| 9 | `FluentList.xaml` | 24 | `FluentOverlay.xaml` |
| 10 | `FluentMenu.xaml` | 25 | `FluentNotification.xaml` |
| 11 | `FluentScroll.xaml` | 26 | `FluentMedia.xaml` |
| 12 | `FluentFeedback.xaml` | 27 | `FluentCover.xaml` |
| 13 | `FluentProgress.xaml` | 28 | `FluentColor.xaml` |
| 14 | `FluentDialogs.xaml` | 29 | `FluentRibbon.xaml` |
| 15 | `FluentNavigation.xaml` | 30 | `FluentProperty.xaml` |
| 31 | `FluentData.xaml` | 32 | `FluentToolBar.xaml` |
| 33 | `FluentLog.xaml` |  |  |

Color retrieval in these dictionaries **always goes through dynamic resources**, e.g. `<Setter Property="Background"
Value="{DynamicResource CardBackgroundFillDefaultBrush}" />`, so replacing the theme dictionary changes them with it.

## Integrating custom controls with the theme

Custom-drawn controls inside the library (the ones deriving from `Control` and overriding `OnRender` directly, such
as `FluentPagination`, `FluentClock`, `FluentCoverFlow`) all follow four rules. The first snippet is the
**in-library pattern** — `ApplicationThemeManager.EnsureInstalled` and `Theming.FluentPainting` used there are
`internal` and available only inside the `WpfUi.Common` assembly:

```csharp
using System;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    public class MyGauge : System.Windows.Controls.Control
    {
        static MyGauge()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(MyGauge),
                new FrameworkPropertyMetadata(typeof(MyGauge)));
        }

        public MyGauge()
        {
            // 1. Tokens in place: the in-library convention is a fallback theme-dictionary injection in the constructor
            ApplicationThemeManager.EnsureInstalled(this);

            // 2. Repaint after a theme swap; attach on Loaded, detach on Unloaded so the static event cannot retain the control
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };

            // 3. Typography parameters also go through dynamic resources so the theme switch applies to them
            this.SetResourceReference(Control.FontFamilyProperty, "UiTextFontFamily");
            this.SetResourceReference(Control.FontSizeProperty, "BodyFontSize");
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            // 4. Take colors from the palette only, never hard-coded ones
            FluentPalette palette = ApplicationThemeManager.Palette;
            Rect bounds = new Rect(0.0, 0.0, ActualWidth, ActualHeight);
            double radius = FluentMetrics.ControlCornerRadius;
            FluentPainting.FillRoundedRect(drawingContext, palette.ControlFillDefaultBrush, bounds, radius);
            FluentPainting.DrawElevationBorder(drawingContext, palette, bounds, radius);

            Brush text = IsEnabled ? palette.TextFillPrimaryBrush : palette.TextFillDisabledBrush;
            FormattedText label = FluentPainting.Text("Value", text, FluentTypography.Text,
                FluentTypography.BodySize, FontWeights.Normal, bounds.Width, TextAlignment.Center, this);
            FluentPainting.DrawCentered(drawingContext, label,
                new Point(bounds.X + bounds.Width / 2.0, bounds.Y + bounds.Height / 2.0));
        }
    }
}
```

Key points of the pattern:

1. **Tokens in place**. Library controls call `ApplicationThemeManager.EnsureInstalled(this)` in their constructor
   — that method is `internal` and visible only to this assembly; its job is to merge the theme dictionary into
   `Application.Resources` as a fallback when no App.xaml exists (degrading to element-level injection when there is
   no `Application` instance). Controls outside the library do not need it: merging `ThemesDictionary` in App.xaml is
   enough, or call the public `ApplicationThemeManager.Apply(element)` once for localized injection. Both register the
   scope in the refresh list, so theme switches propagate automatically and repeated calls do not accumulate
   dictionaries.
2. **Subscribe to theme changes**. `ThemeChanged` is a static event and `sender` is always `null`. Anything dynamic
   resources cannot cover (brushes cached in code, direct color retrieval in `OnRender`) must call
   `InvalidateVisual()` or re-establish its references in the callback. Attaching on `Loaded` and detaching on
   `Unloaded` (or `OnClosed`) prevents the static event from retaining a control after it leaves the tree;
   in-library code such as `FluentLayoutPanel` uses an `_themeHooked` flag to avoid double attachment.
3. **Take colors from `Palette`**. On the code side read `Color` / `Brush` properties of
   `ApplicationThemeManager.Palette` instead of hard-coding hex values; for compositing call
   `AccentColor.Blend(top, bottom)` — WPF brushes composite alpha themselves, so most scenarios need no pre-blending.
   In-library drawing helpers live in `Theming.FluentPainting` (`internal`):
   `PixelsPerDip`, `Text`, `DrawCentered`, `FillRoundedRect`, `DrawFocusVisual`,
   `DrawElevationBorder`, `ControlElevationBorder`, `ElevationBorder`, `DrawGlyph`;
   custom drawing outside the library can use the native WPF `DrawingContext` and `FormattedText`.
4. **Use `DynamicResource` on the XAML side**, and pick the semantically correct key: text uses `TextFill*Brush`,
   control backgrounds use `ControlFill*Brush`, and for strokes prefer the composite key
   `ControlElevationBorderBrush` over the single-color `ControlStrokeDefaultBrush`.
   To make a property follow the appearance matrix, use `AppearanceBehavior.SetApplyAppearance(control, true)`
   or reference the `{appearance}Button*Brush` keys directly in a style.

A control extending the library with custom drawing reaches the same result using only public API:

```csharp
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

public class MyGauge : Control
{
    public MyGauge()
    {
        // Tokens already live in the ThemesDictionary of App.xaml; call Apply(this) instead when local injection is needed
        Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
        Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        this.SetResourceReference(Control.FontFamilyProperty, "UiTextFontFamily");
        this.SetResourceReference(Control.FontSizeProperty, "BodyFontSize");
    }

    private void OnThemeChanged(object sender, EventArgs e)
    {
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        FluentPalette palette = ApplicationThemeManager.Palette;
        Rect bounds = new Rect(0.0, 0.0, ActualWidth, ActualHeight);
        drawingContext.DrawRoundedRectangle(palette.ControlFillDefaultBrush,
            new Pen(palette.ControlStrokeDefaultBrush, FluentMetrics.ControlBorderThickness),
            bounds, FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius);
    }
}
```

### The blueprint's FluentControlBase and FluentVisualState

The blueprint's `FluentControlBase` (an owner-drawn base class over `Control`) and the `FluentVisualState` enum (`Normal` / `Hover` / `Pressed` / `Disabled`) have no class of the same name here, which is **deliberate**: a WinForms `Control` is a canvas where theming, state, DPI and double buffering all have to be maintained by hand, while a WPF `Control` is only a template host, so copying that base class would leave a layer of forwarding code.

| Blueprint responsibility | How the blueprint does it | Equivalent here |
| --- | --- | --- |
| Following the theme | Builds a `ThemeSubscription` in the constructor and calls `Invalidate()` from the callback | `ApplicationThemeManager.EnsureInstalled(this)` plus the `DynamicResource` tokens in the styles; only `OnRender`-drawn controls subscribe to `ThemeChanged` themselves (see the sample above) |
| Tracking state | `OnMouseEnter` / `Leave` / `Down` / `Up` maintain `IsHovered` / `IsPressed`, then fold them into a `VisualState` enum that the paint code branches on | Template triggers read `IsMouseOver` / `IsPressed` / `IsEnabled` directly; owner-drawn controls read the same three properties in `OnRender` instead of normalizing them into an enum first |
| DPI scaling | `Scale(int)` / `ScaleF(float)` multiply the 96 DPI design values by the control's runtime DPI | WPF works in device-independent units throughout, so layout and drawing scale on their own and no manual conversion is needed |
| Background and flicker | `SetStyle(UserPaint \| OptimizedDoubleBuffer \| ResizeRedraw \| SupportsTransparentBackColor, true)`, with `OnPaintBackground` delegating to `ControlHelper.PaintFullBackground` | Handled by the visual tree and the compositor: transparency and corner radius go to `Border` and the template, and double buffering needs no declaration |
| Default font | `Font = FluentTypography.Body` in the constructor | `FontFamily = UiTextFontFamily` / `FontSize = BodyFontSize` in the implicit style |

The owner-drawn controls in this library (`FluentStepBar`, `FluentArc`, `FluentChatBubble` and so on) therefore derive straight from `Control` and read the palette in `OnRender`, with the shared parts exposed as static helpers such as `FluentPainting` / `FluentTypography` rather than a base class.

### Hard constraints for overlay surfaces

The surface fill of overlays (Popup, drop-down panels, Drawer, Toast, preview bubbles) **must use the opaque
`SolidBackgroundFillQuarternaryBrush`, never the semi-transparent `CardBackgroundFillDefaultBrush`**:

| Key | Light | Dark | Transparent? | Allowed use |
| --- | --- | --- | --- | --- |
| `SolidBackgroundFillQuarternaryBrush` | `#FFFFFFFF` | `#FF2C2C2C` | Fully opaque | All overlay surfaces (the standard practice in this library) |
| `CardBackgroundFillDefaultBrush` | `#B3FFFFFF` (about 70%) | `#0DFFFFFF` (about 5%) | Semi-transparent | Only for cards, list items, carousel pages and similar layered over page content |

Reason: `CardBackgroundFillDefault` is a semi-transparent token designed to sit "over the window background". An
overlay window has no page content behind it to composite against, so using it as a Popup background lets the
content under the window (or even the desktop) show through — a defect already fixed inside the library, and the
constraint is recorded in the comments of `FluentPopup`, `FluentPickerBase`, `FluentAutoSuggestBox`,
`FluentCompareSlider`, `FluentDrawer`, `FluentToast` and `FluentRibbon`. Scrim-backed dialog shells use an opaque
base as well: `FluentContentDialog` / `FluentMessageBoxWindow` / `FluentLoadingScreen` take
`SolidBackgroundFillBaseBrush` and `FluentFlyout` takes `AcrylicBackgroundFillDefaultBrush`
(light `#F9F9F9`, dark `#2C2C2C`; both themes give solid colors). When the semi-transparent look must be preserved,
the correct approach is "opaque base color + semi-transparent tokens layered on top", not using a semi-transparent
token as the base.

The complete overlay shell pattern (taken from `FluentPickerBase` / `FluentAutoSuggestBox`):

```csharp
Border surface = new Border();
surface.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillQuarternaryBrush");
surface.SetResourceReference(Border.BorderBrushProperty, "CardElevationBorderBrush");
surface.SetResourceReference(Border.BorderThicknessProperty, "ControlBorderThickness");
surface.SetResourceReference(Border.CornerRadiusProperty, "OverlayCornerRadius");
```

## Related documents

- [window.md](window.md): the Mica / Acrylic / Tabbed backgrounds of `FluentWindow`, DWM corner radius and dark-mode title bar coordination.
- [controls-buttons.md](controls-buttons.md): the mapping between `ControlAppearance` and the appearance matrix keys.
