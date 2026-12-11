# Window

> Language: English | [简体中文](../window.md) <!--lang-->

`FluentWindow` (namespace `WpfUi.Common.Controls`) is the Fluent-styled top-level window base class: it configures the light/dark title bar, the Windows 11 system backdrop (Mica / Acrylic / Tabbed), DWM corner radius and border color in one pass, and recomputes them when the application theme or the system theme changes. Put a `FluentTitleBar` at the top of the content and set `ExtendsContentIntoTitleBar` to `true` to get a full-width custom-drawn title bar over an extended system backdrop.

Use the library's namespace URI in XAML (defined in `Properties\AssemblyInfo.cs`, covering `WpfUi.Common.Controls` / `.Theming` / `.Markup` / `.Converters`):

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

Related source files:

| Content | Path |
| --- | --- |
| Window base class | `src\WpfUi.Common\Controls\Window\FluentWindow.cs` |
| Title bar | `src\WpfUi.Common\Controls\Window\FluentTitleBar.cs` |
| Title bar button | `src\WpfUi.Common\Controls\Window\FluentCaptionButton.cs` |
| DWM effect wrapper | `src\WpfUi.Common\Interop\WindowEffects.cs` |
| Native declarations and version detection | `src\WpfUi.Common\Interop\NativeMethods.cs` |
| System theme watcher | `src\WpfUi.Common\Theming\SystemThemeWatcher.cs` |
| Enums | `src\WpfUi.Common\Theming\ApplicationTheme.cs` |
| Title bar styles | `src\WpfUi.Common\Themes\Controls\FluentTitleBar.xaml` |

## FluentWindow

The Fluent top-level window deriving from `System.Windows.Window`. The constructor does three things (see `FluentWindow()`): it calls `ApplicationThemeManager.EnsureInstalled(this)` to inject the theme dictionary as a fallback, subscribes to `ApplicationThemeManager.ThemeChanged`, and sets `Background` to the dynamic resource reference `ApplicationBackgroundBrush`. The window does not use `AllowsTransparency`; it keeps the native non-client area plus `WindowChrome`, so dragging, snapping, resizing and the shadow are all handled by the system.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| WindowBackdrop | WindowBackdropType | Mica | System backdrop effect type. `DependencyProperty.Register("WindowBackdrop", …, new PropertyMetadata(WindowBackdropType.Mica, OnWindowBackdropChanged))`; the `DefaultValueAttribute` on the member is also `Mica`. On Windows 10 the request fails and the window falls back to a solid background automatically. When the handle already exists (`IsInitialized`), a change recomputes all effects immediately. |
| CornerPreference | WindowCornerPreference | Default | Window corner preference, mapped to `DWMWA_WINDOW_CORNER_PREFERENCE` (attribute number 33). A change goes through the same path: `OnWindowBackdropChanged` → `RefreshEffects()`. |
| BackdropType | WindowBackdropType | Mica | The same-named alias carried over from the blueprint, whose window control calls this `BackdropType`; reads and writes both forward to `WindowBackdrop`, so the two always hold the same value. A plain CLR property (not a dependency property — there is no `BackdropTypeProperty`), marked `[Category("Fluent UI")]`, `[Description(...)]` and `[DefaultValue(Mica)]`; `WindowBackdrop` remains the primary usage. |
| ExtendsContentIntoTitleBar | bool | false | Extends the content into the title bar region: enabling it attaches `WindowChrome`, `FluentTitleBar` takes over title bar rendering, and only then can the system backdrop cover the whole client area. The change callback `OnExtendsContentIntoTitleBarChanged` calls `ApplyChrome()` first and then (when initialized) `RefreshEffects()`. |
| UseDarkTitleBar | bool? | null | Whether to force a dark title bar (`DWMWA_USE_IMMERSIVE_DARK_MODE`). `null` means follow the application theme, resolving to `UseDarkTitleBar ?? ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark`. |
| CaptionColor | Color? | null | Color of the system title bar area (`DWMWA_CAPTION_COLOR`, attribute number 35). `null` = system default; a color with `A == 0` = `DWMWA_COLOR_NONE`; anything else is sent as `0x00BBGGRR`. |
| BorderColor | Color? | null | Window border color (`DWMWA_BORDER_COLOR`, attribute number 34). Same value rules as above; `Colors.Transparent` means no border. |
| TitleBarHeight | double | `FluentTitleBar.DefaultHeight` (48 DIP) | Title bar height, also used as `WindowChrome.CaptionHeight`. Registered as `FrameworkPropertyMetadata(..., FrameworkPropertyMetadataOptions.AffectsMeasure, OnTitleBarHeightChanged)`; a change only re-sets `CaptionHeight` on the chrome. |
| IsBackdropApplied | bool (read-only) | false (field `_backdropApplied`) | Whether the DWM system backdrop attribute was applied successfully. `[Browsable(false)]`, excluded from the property grid. Note that it does not mean "visible to the eye": `IsBackdropVisible => _backdropApplied && ExtendsContentIntoTitleBar`. |

Declarative details: the six dependency properties `WindowBackdrop` / `CornerPreference` / `ExtendsContentIntoTitleBar` / `UseDarkTitleBar` / `CaptionColor` / `BorderColor` all carry `[Category("Fluent UI")]` (the first four also carry `[Description(...)]`), and the class has `[ToolboxItem(true)]` and `[Category("Fluent UI")]`.

### Events / methods

`FluentWindow` itself adds no public event or public method; all key behavior happens automatically in overrides and private members:

- `OnSourceInitialized` (override): calls `SystemThemeWatcher.Watch(this)` to attach the window message hook, then `RefreshEffects()` to push every window capability in one pass. This is the first point at which the `hwnd` exists; `WindowInteropHelper.Handle` is `IntPtr.Zero` before it.
- `OnClosed` (override): unsubscribes from `ApplicationThemeManager.ThemeChanged` and calls `SystemThemeWatcher.Unwatch(this)`.
- `RefreshEffects` (private, idempotent recomputation): runs `ApplyDarkTitleBar` → `ApplyCornerPreference` → `ApplyCaptionColor` → `ApplyBorderColor` → `ApplyBackdrop` (result stored in `_backdropApplied`) → `ApplyChrome` → `ApplyBackground`. Theme switches and property changes all go through here; there is no incremental patching.
- `ApplyChrome` (private): when `ExtendsContentIntoTitleBar == false` it calls `WindowChrome.SetWindowChrome(this, null)` and restores the system caption buttons to visible; when `true` it picks the glass frame thickness from `IsBackdropVisible` (visible → `-1` to cover the client area, not visible → `0.00001` to keep a sliver of the system border). If the thickness is unchanged it only updates `WindowChrome.CaptionHeight` on the existing instance, and it calls `WindowEffects.SetCaptionButtonsVisible(hwnd, false)` to remove `WS_SYSMENU` so the system caption buttons cannot overlap the custom-drawn ones into a double image.
- `ApplyBackground` (private): when the background is genuinely visible it sets `Background` to `Brushes.Transparent` (otherwise the WPF surface would cover the DWM system material); otherwise it clears the local value and re-references `ApplicationBackgroundBrush`. A user-assigned `Background` is never overwritten (`HasUserBackground()` uses `ReadLocalValue` plus type-name detection to recognize the `ResourceReferenceExpression` left by the constructor, and `_backgroundForcedTransparent` excludes the transparent brush inserted by the class itself).

### Examples

XAML (the same opening pattern as `samples\WpfUi.Common.Gallery\MainWindow.xaml`; note that `CornerPreference` defaults to `Default`, and the example writes `Round` explicitly):

```xml
<ui:FluentWindow x:Class="WpfUi.Common.Gallery.MainWindow"
                 xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                 xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                 xmlns:ui="http://schemas.wpfui-common/2026/xaml"
                 Title="Sample"
                 Width="1040" Height="720"
                 WindowBackdrop="Mica"
                 CornerPreference="Round"
                 ExtendsContentIntoTitleBar="True">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="*" />
        </Grid.RowDefinitions>

        <ui:FluentTitleBar Grid.Row="0" Title="Sample" />

        <ui:FluentScrollViewer Grid.Row="1">
            <StackPanel />
        </ui:FluentScrollViewer>
    </Grid>
</ui:FluentWindow>
```

The theme declaration at the entry point (`samples\WpfUi.Common.Gallery\App.xaml`):

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ui:ThemesDictionary Theme="Light" />
            <ui:ControlsDictionary />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

Switching backdrop/corner preference in code and reporting whether it really took effect:

```csharp
using System;
using WpfUi.Common.Controls;
using WpfUi.Common.Theming;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
        WindowBackdrop = WindowBackdropType.Mica;
        CornerPreference = WindowCornerPreference.Round;
        ExtendsContentIntoTitleBar = true;
    }

    private void ToggleBackdrop()
    {
        if (WindowBackdrop == WindowBackdropType.Mica)
        {
            WindowBackdrop = WindowBackdropType.Acrylic;
        }
        else
        {
            WindowBackdrop = WindowBackdropType.Mica;
        }

        // Under the dark theme push the title bar color explicitly to DWM, otherwise the system light bar remains
        UseDarkTitleBar = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;

        string state = IsBackdropApplied
            ? WindowBackdrop.ToString()
            : "Solid fallback (system backdrop unavailable)";
        TitleBar.Title = string.Format("Sample - {0}", state);
    }
}
```

### Notes

- **Mica is only visible when the title bar is extended**: `IsBackdropVisible` requires both a successful attribute request and `ExtendsContentIntoTitleBar == true`. Without extending, WPF covers the system backdrop with its own surface and the library treats the window as solid-backgrounded (the glass frame keeps `0.00001` thickness so the system still draws the border). To verify the effect, both must be set.
- **Do not change `Background` by hand to go with the backdrop**: when the title bar is extended and the backdrop is in effect, the base class sets `Background` to transparent itself; if you write `Background` explicitly in XAML the base class respects your value and no longer forces transparency, which blocks the system material. For a solid look set `WindowBackdrop="None"` instead.
- **Timing of property changes does not matter, but they take effect immediately only after initialization**: the change callbacks of all six effect properties test `IsInitialized` first and do nothing when it is `false` (construction time, XAML parse time), waiting for `RefreshEffects()` in `OnSourceInitialized` to apply everything at once; `RefreshEffects` returns immediately when `hwnd` is `IntPtr.Zero`.
- **Theme following runs over two channels**: in-application `ApplicationThemeManager.Apply(...)` raises `ThemeChanged` → `OnManagerThemeChanged` → `RefreshEffects()`; when the user changes light/dark or the accent color in Windows settings, the `HwndSource` hook of `SystemThemeWatcher` picks it up (see "System backdrop and fallback on older versions").
- **No longer depends on the host manifest's `supportedOS`**: version detection calls `ntdll!RtlGetVersion`, which bypasses the `GetVersionEx` compatibility shim and reports the real build number. Before 1.0.2 it read `Environment.OSVersion.Version.Build`, so a host without an `app.manifest` declaring Windows 10/11 always reported 6.2.9200 and the backdrop and corner radius were misjudged as unsupported and fell back to a solid color (the samples got around this with their three `supportedOS` GUIDs). A library host now needs no manifest for this; the samples keep `app.manifest` only for `PerMonitorV2` DPI awareness.
- **`TitleBarHeight` must match the title bar height**: it only drives `WindowChrome.CaptionHeight` (the hit band); the height of `FluentTitleBar` itself comes from the style/`Height`. When the two disagree the click band is offset; the style default for both is 48.

## FluentTitleBar

`public class FluentTitleBar : Control`, a full-width title bar: icon + leading content + title + trailing content + help button and the system caption buttons. The class carries `[ToolboxItem(true)]`, `[Category("Fluent UI")]`, `[TemplatePart(Name = "PART_CaptionButtons", Type = typeof(Panel))]`. The static constructor points `DefaultStyleKeyProperty` at its own type and sets the default height through `HeightProperty.OverrideMetadata(typeof(FluentTitleBar), new FrameworkPropertyMetadata(DefaultHeight))`, where the constant `DefaultHeight = 48` (DIP, matching WinformUi's 48). The constructor likewise calls `ApplicationThemeManager.EnsureInstalled(this)` and references `TextFillPrimaryBrush` for `Foreground`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | Title text. When left empty the host window's `Window.Title` is used (`OnTitleChanged` falls back when the value is explicitly cleared; `OnApplyTemplate`/`UpdateTitleFromWindow` fill it with `SetCurrentValue`). In the style the title `TextBlock` is collapsed when `Title` is an empty string. |
| Icon | dependency property type `object`, CLR wrapper `IconElement` | null | Title bar icon; registered with the validation callback `IconElement.CoerceIcon`, so a `Symbol` enum value or a string can be assigned directly. When `null` the style collapses `IconPresenter` (the "takes the owning window's `Window.Icon`" wording in the comment states intent only; the code performs no such fallback, so assign it explicitly). |
| ShowHelpButton | bool | false | Whether to show the help button (`CaptionAction.Help`) at the far left. Change callback `OnShowHelpButtonChanged` → `SyncCaptionButtons()`. |
| LeadingContent | UIElement | — (no `PropertyMetadata` at registration, i.e. `null`) | Custom content left of the title, e.g. a back button or breadcrumbs. Template host `PART_LeadingContent`. |
| TrailingContent | UIElement | — (same as above) | Custom content left of the system buttons, e.g. search or settings. Template host `PART_TrailingContent`. |
| DefaultHeight | const double | 48 | Standard title bar height, also the default value of `FluentWindow.TitleBarHeight`. |
| ButtonWidth | const double | 46 | Width of a single title bar button, matching WinformUi's 46. |

### Events

| Event | Delegate | Description |
| --- | --- | --- |
| HelpButtonClick | `EventHandler` | Raised by the internal `RaiseHelpButtonClick()` when the help button is clicked (invoked from the button in the style/template); arguments are `EventArgs.Empty`. |

### Behavior

- `OnMouseLeftButtonDown`: a left double-click on empty area toggles between `WindowState.Maximized` and `Normal` and marks the event `Handled`; windows with `ResizeMode.NoResize` do not respond.
- `OnApplyTemplate`: captures the `PART_CaptionButtons` panel and syncs the buttons once on `Loaded`; then calls `UpdateTitleFromWindow()`.
- `SyncCaptionButtons` (private): decides the button set from the host window's `ResizeMode`, using the same rules as the native WPF title bar — `CanMinimize`/`CanResize`/`CanResizeWithGrip` show minimize, only `CanResize`/`CanResizeWithGrip` show maximize, close is always present; `NoResize` keeps only close. It runs in `Loaded` rather than the constructor because only then can `Window.GetWindow` reach the host window.
- Each button is produced by `CreateButton` as a `FluentCaptionButton` (`Width = ButtonWidth`, `Height = 32`) and calls `Link(Window.GetWindow(button))` in its own `Loaded` to subscribe to the window state.

### Examples

```xml
<ui:FluentWindow WindowBackdrop="Mica" ExtendsContentIntoTitleBar="True" Title="Sample">
    <ui:FluentTitleBar x:Name="TitleBar" ShowHelpButton="True" HelpButtonClick="OnHelpClick">
        <ui:FluentTitleBar.LeadingContent>
            <ui:SymbolIcon Symbol="Fluent24" VerticalAlignment="Center" />
        </ui:FluentTitleBar.LeadingContent>
        <ui:FluentTitleBar.TrailingContent>
            <ui:FluentToggleButton Content="Dark" Icon="WeatherMoon20"
                                   Checked="OnThemeToggle" Unchecked="OnThemeToggle" />
        </ui:FluentTitleBar.TrailingContent>
    </ui:FluentTitleBar>
</ui:FluentWindow>
```

## FluentCaptionButton and title bar buttons

`public class FluentCaptionButton : Button`, custom-drawn appearance with system behavior. `[ToolboxItem(false)]` (kept out of the toolbox; `FluentTitleBar` generates the buttons dynamically). The static constructor likewise overrides `DefaultStyleKeyProperty`.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Action | CaptionAction | CaptionAction.Minimize | The button's role, deciding icon and click behavior; the change callback refreshes the glyph. |
| IconGlyph | string | `GlyphFor(CaptionAction.Minimize)`, i.e. code point `E921` | The font code point actually drawn. The maximize button rewrites itself between `E922` and `E923` with the window state (using `SetCurrentValue`, so external bindings are not broken). |

Click behavior (`OnClick`, taking `Window.GetWindow(this)` and returning immediately when no window is found):

| Action | Code point | Behavior |
| --- | --- | --- |
| Minimize | `E921` | `WindowState = Minimized` |
| Maximize | `E922` (shows `E923` once maximized) | Toggles between `Maximized` and `Normal` |
| Restore | `E923` | `WindowState = Normal` |
| Close | `E8BB` | `Close()` |
| Help | `E897` | Does not change the window state, only raises `Click` (translated by the title bar into `HelpButtonClick`) |

`CaptionAction` enum members and order: `Minimize`, `Maximize`, `Restore`, `Close`, `Help`.

Style highlights (`Themes\Controls\FluentTitleBar.xaml`): the button family uses the static resource `CaptionGlyphFontFamily`, i.e. `Segoe Fluent Icons, Segoe MDL2 Assets` (falling back to the latter when Win10 lacks the former); `Width=46`, `Height=32`, `FontSize=10` (the `Close` trigger changes it to 11), `Focusable=False`; the normal background is transparent, hover uses `SubtleFillColorSecondaryBrush`, pressed uses `SubtleFillColorTertiaryBrush`, and `Close` switches hover/pressed to `SystemFillCriticalBackgroundBrush` with the glyph set to white / `TextOnAccentDisabledBrush`. The title bar body style: `Background=Transparent`, `Foreground=TextFillPrimaryBrush`, `Height=48`, a five-column grid starting with `Margin="12,0,0,0"` (icon / leading content / title / trailing content / system buttons), with `PART_CaptionButtons` vertically centered.

## System backdrop and fallback on older versions

Detection and application both live in `WpfUi.Common.Interop`; `WindowEffects.ApplyBackdrop` returns a `bool` (whether the request succeeded) and `FluentWindow` stores it in `_backdropApplied`:

1. `hwnd == IntPtr.Zero` → return `false`.
2. `WindowBackdropType.None` → call `RemoveBackdrop(hwnd)` first (setting `DWMWA_SYSTEMBACKDROP_TYPE` back to `DWMSBT_NONE` when the system supports it), return `false`.
3. When `NativeMethods.IsSystemBackdropSupported()` (build ≥ 22621) is true → send the mapped value through `DWMWA_SYSTEMBACKDROP_TYPE` (38); `DwmSetWindowAttribute` returning 0 means success. The comment stresses not touching the deprecated `DWMWA_MICA_EFFECT` afterwards, or the two overwrite each other.
4. When the previous step is unavailable or fails, only `Mica` has a fallback: the boolean `DWMWA_MICA_EFFECT` (102, Windows 11 21H2) is set to 1 and only a 0 return counts as effective.
5. `Acrylic` / `Tabbed` have no equivalent capability on systems without `SYSTEMBACKDROP_TYPE` and return `false` directly.

Backdrop value mapping: `None → DWMSBT_NONE(1)`, `Mica → DWMSBT_MAINWINDOW(2)`, `Acrylic → DWMSBT_TRANSIENTWINDOW(3)`, `Tabbed → DWMSBT_TABBEDWINDOW(4)`, anything else (unlisted member) `→ DWMSBT_AUTO(0)`.

Actual results per operating system:

| System | Mica | Acrylic | Tabbed |
| --- | --- | --- | --- |
| Windows 11 22H2 and newer (build ≥ 22621) | Attribute 38 effective | Attribute 38 effective | Attribute 38 effective |
| Windows 11 21H2 (build 22000 ~ 22620) | Falls back to attribute 102, usually effective | `false` | `false` |
| Windows 10 (build < 22000) | `false` | `false` | `false` |
| Non-Windows / build number unavailable | `false` (see below) | `false` | `false` |

Exception protection: `DwmSetWindowAttribute` is declared as `[DllImport("dwmapi.dll", PreserveSig = true)]`, so it returns an HRESULT integer instead of throwing; every call site ignores non-zero return values, which means unsupported attributes/systems merely show as "no effect". The version check `TryGetWindowsBuild` has its own `try/catch`; on failure it zeroes `build` and returns `false`, which degrades every system backdrop and corner radius capability to "unsupported" at once. The overall result is the "silent degradation on unsupported OS versions" the library promises externally: `IsBackdropApplied` is `false`, `ApplyBackground` takes the solid branch and references `ApplicationBackgroundBrush`, and nothing else is affected.

The dark title bar has no version threshold; every `RefreshEffects` sends `DWMWA_USE_IMMERSIVE_DARK_MODE` (20), and on failure retries the older number 19 (`DWMWA_USE_IMMERSIVE_DARK_MODE_OLD`, Windows 10 2004 ~ 21H1). If both fail the window simply keeps the system look, with no error.

### SystemThemeWatcher

`public static class SystemThemeWatcher`, listening for system changes by attaching a message hook to the window's `HwndSource`, with no dependency on `Microsoft.Win32.SystemEvents` (which needs an extra assembly on .NET 6+). `FluentWindow` already calls `Watch` by default in `OnSourceInitialized`; a plain `Window` that wants to follow the system can call it at the same point.

| Member | Description |
| --- | --- |
| Watch(Window) | Attaches the hook; returns immediately when `window` is null, the handle is not yet created, the window is already registered, or no `HwndSource` is available. Also subscribes to that window's `Closed` to detach automatically. |
| Unwatch(Window) | Matches entries from the end backwards and removes one; `RemoveHook` is wrapped in `try/catch (ObjectDisposedException)` and failures on an already destroyed window are ignored silently. |

Message handling:

| Message | Number | Action |
| --- | --- | --- |
| WM_DWMCOLORIZATIONCOLORCHANGED | 0x0320 | `ApplicationThemeManager.RefreshAccent()`: re-reads only the system accent color (unrelated to light/dark; re-derivation is correct in every mode). |
| WM_SETTINGCHANGE | 0x0312 | `ApplicationThemeManager.RefreshSystemColors()`. |
| WM_SYSCOLORCHANGE | 0x0015 | Same as above. |
| WM_THEMECHANGED | 0x0131 | Same as above. |

`RefreshSystemColors()` returns immediately when `CurrentTheme != ApplicationTheme.System`, so applications that explicitly lock Light/Dark are unaffected by system switches. When following the system, the palette is rebuilt, the theme dictionary replaced and `ThemeChanged` broadcast; `FluentWindow` recomputes the title bar light/dark on receipt, and the control tree repaints automatically because every style uses `DynamicResource` tokens.

## DWM corner radius, border and title bar helper API

`WpfUi.Common.Interop.WindowEffects` is a `public static class` usable with any `IntPtr hwnd` (custom-drawn windows, dialogs, host windows can all reuse it). Every method returns immediately when `hwnd == IntPtr.Zero`, and underlying call failures are ignored silently.

| Method | Description |
| --- | --- |
| ApplyDarkTitleBar(IntPtr, bool) | Immersive dark title bar; tries number 20 first, then 19 on failure. |
| ApplyBackdrop(IntPtr, WindowBackdropType) | Applies the system backdrop and returns whether the request truly succeeded (fallback chain in the previous section). |
| RemoveBackdrop(IntPtr) | Resets the backdrop to `DWMSBT_NONE`, only when `IsSystemBackdropSupported()` is true. |
| ApplyCornerPreference(IntPtr, WindowCornerPreference) | Threshold `IsRoundedCornerSupported()` (build ≥ 17763; skipped outright when unmet), then sends `DWMWA_WINDOW_CORNER_PREFERENCE` (33). Mapping: `DoNotRound → DWMWCP_DONOTROUND(1)`, `Round → DWMWCP_ROUND(2)`, `RoundSmall → DWMWCP_ROUNDSMALL(3)`, everything else including `Default → DWMWCP_DEFAULT(0)`. |
| ApplyBorderColor(IntPtr, Color?) | `DWMWA_BORDER_COLOR` (34). `null → DWMWA_COLOR_DEFAULT(0xFFFFFFFF)`, `A == 0 → DWMWA_COLOR_NONE(0xFFFFFFFE)`, otherwise the color value is passed as `0x00BBGGRR`. |
| ApplyCaptionColor(IntPtr, Color?) | `DWMWA_CAPTION_COLOR` (35), same value rules as above. With a custom title bar this is usually made transparent so Mica shows through. |
| ApplyTitleBarTextColor(IntPtr, Color?) | `DWMWA_TEXT_COLOR` (36). `null` restores the system default; there is no `COLOR_NONE` branch and `A` plays no part in the decision. `FluentWindow` exposes no matching property. |
| SetCaptionButtonsVisible(IntPtr, bool) | Adds or removes the `WS_SYSMENU` bit in `GWL_STYLE` to control whether DWM draws the native caption buttons; does nothing when the state already matches, otherwise calls `SetWindowLong` and then `SetWindowPos` with `SWP_NOSIZE \| SWP_NOMOVE \| SWP_NOZORDER \| SWP_NOACTIVATE` so only the non-client appearance is recalculated. `FluentWindow.ApplyChrome` uses it to hide/restore the system caption buttons. |
| AreCaptionButtonsVisible(IntPtr) | Reads back the current `WS_SYSMENU` state for self-checks and troubleshooting. |

`NativeMethods.GetWindowStyle` / `SetWindowStyle` dispatch by `IntPtr.Size` to the 64-bit `GetWindowLongPtr64` and the 32-bit `GetWindowLong32` (the comment explains: on 64-bit only the Ptr variant is a real export, and 32-bit has no Ptr export); the style value itself is 32-bit.

`WindowCornerPreference` enum members: `Default` (system decides, following the global setting by default), `DoNotRound` (square corners), `Round` (large corner radius), `RoundSmall` (small corner radius, the Windows 11 22H2+ title bar style). Note that the corner radius threshold (17763) is lower than the backdrop threshold (22621), so on Windows 10 1809 ~ Windows 11 21H2 a combination of "corner request issued but ineffective + solid background" can appear; attribute number 33 itself only exists from Windows 11 on, and the library follows the 17763 threshold stated in the comment, ignoring failures silently.

## Enums

`WindowBackdropType`, `WindowCornerPreference` and `ApplicationTheme` are all defined in `src\WpfUi.Common\Theming\ApplicationTheme.cs` (namespace `WpfUi.Common.Theming`, already mapped into the same XAML prefix by `XmlnsDefinition`).

`WindowBackdropType`:

| Value | Order | Effect | System requirement |
| --- | --- | --- | --- |
| None | 0 | No system effect, solid application background | None |
| Mica | 1 | Mica: soft material sampled from the desktop wallpaper | Windows 11 22H2 (build 22621)+; 21H2 uses the boolean fallback |
| Acrylic | 2 | Acrylic: semi-transparent blurred material | Windows 11 22H2 (build 22621)+, no fallback |
| Tabbed | 3 | Mica Alt / Tabbed: a Mica variant that also tints the title bar region | Windows 11 22H2 (build 22621)+, no fallback |

`WindowCornerPreference`: `Default` = 0, `DoNotRound` = 1, `Round` = 2, `RoundSmall` = 3.

`ApplicationTheme`: `Light` = 0, `Dark` = 1, `System` = 2 (follows the Windows app-theme setting). Externally used together with `ApplicationThemeManager.CurrentTheme` (initially `Light`), `EffectiveTheme` (the theme actually in effect; `System` resolves to Light/Dark), `Apply(ApplicationTheme)`, `Apply(ApplicationTheme, Color)`, `ApplySystemTheme()`, the `ThemeChanged` event and `ui:ThemesDictionary Theme="…"`. The `ThemesDictionary` instance written by the user in `App.xaml` is treated by the manager as a "theme carrier" (`IThemeResourceCarrier`) and replaced in place with the current theme dictionary, so the declarative and the imperative entry points can be mixed freely.

`CaptionAction` (defined in `Controls\Window\FluentCaptionButton.cs`, namespace `WpfUi.Common.Controls`): `Minimize` = 0, `Maximize` = 1, `Restore` = 2, `Close` = 3, `Help` = 4.

## Notes (known caveats)

- **The title bar hit band swallows clicks**: once `ExtendsContentIntoTitleBar` is enabled, `WindowChrome.CaptionHeight = TitleBarHeight`, and that band is handled as the system title bar, so custom-drawn controls inside it receive no mouse input. The current source still behaves this way: the style marks `shell:WindowChrome.IsHitTestVisibleInChrome="True"` explicitly in only three places, `PART_LeadingContent`, `PART_TrailingContent` and `PART_CaptionButtons`. Interactive controls must be declared in the leading/trailing slots of `FluentTitleBar` (or use a custom template that adds the attached property to the relevant subtree); do not rely on absolute positioning to sit on top of the title bar.
- Dragging and double-click maximize are handled by the window's `WindowChrome`; `FluentTitleBar` only adds double-click-to-maximize in `OnMouseLeftButtonDown`. The button area is already excluded from hit testing, so a double-click on a button is not treated as "double-click on the title bar".
- Hiding the system caption buttons works by removing `WS_SYSMENU`, which means that while the title bar is extended **the system context menu / Alt+F4 and other system-menu based entries are no longer provided by DWM** and must be handled in code; setting `ExtendsContentIntoTitleBar` back to `false` makes `ApplyChrome` restore that bit.
- `IsBackdropApplied` only reflects the outcome of the DWM attribute request, not visibility; to judge "whether the material really sits under the window", also look at `ExtendsContentIntoTitleBar`, or simply set `WindowBackdrop` and observe the result.
- The `ui` prefix inside styles uses `clr-namespace` rather than the `XmlnsDefinition` URI: the theme dictionaries live in this assembly, and at compile time `MarkupCompilePass1` cannot read an `XmlnsDefinition` that has not been produced yet, which yields MC3066. Keep using `clr-namespace` when editing theme dictionaries.
- This library does not implement the custom title bar through `AllowsTransparency`; `FluentWindow` keeps the native window style throughout. If you additionally set `AllowsTransparency="True"`, neither the system backdrop material nor the non-client behavior is guaranteed by this code anymore.
