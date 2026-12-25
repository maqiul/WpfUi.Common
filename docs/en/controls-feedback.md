# Controls · Progress and Feedback

> Language: English | [简体中文](../controls-feedback.md) <!--lang-->

This document covers the WpfUi.Common controls that communicate status and results to the user: `FluentProgressBar`, `FluentProgressRing`, `FluentStepBar`, `FluentTaskbarProgress`, `FluentInfoBar`, `FluentBadge`, `FluentInfoBadge`, `FluentSnackbar`, `FluentErrorProvider`, `FluentLoadingScreen`, `FluentChatBubble`, `FluentEmptyState`, `FluentSkeleton`.

- The purely presentational controls in this chapter do not participate in focus: `FluentEmptyState`, `FluentInfoBadge`, `FluentInfoBar`, `FluentProgressBar`, `FluentProgressRing` and `FluentStepBar` follow the same rule as `FluentCard`, with `Focusable` and `IsTabStop` both false (the blueprint treats them as panels / labels); `FluentShield` derives from `ButtonBase` and stays focusable.
- All types live in the namespace `WpfUi.Common.Controls`, assembly `WpfUi.Common`. Use a single XAML prefix:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

- All colors go through theme tokens (`DynamicResource`) and switch automatically with the current `ApplicationThemeManager` theme (`Light` / `Dark` / `System`); every control constructor calls `ApplicationThemeManager.EnsureInstalled(this)` to register itself with the theme system, so no extra wiring is needed.
- Metrics tokens come from `WpfUi.Common.Theming.FluentMetrics`; those relevant here are `ControlCornerRadius` = 4 (info bar shell) and `OverlayCornerRadius` = 8 (snackbars, dialog-like popup surfaces). Note that the **animation durations of the controls in this document do not come from the animation tokens** (`FastAnimationDuration` 90 / `MediumAnimationDuration` 170 / `SlowAnimationDuration` 250 ms are used in code by `FluentToast`, `FluentCoverView`, and similar controls); they are hard-coded in control constants or templates: one full ring rotation is `FluentProgressRing.RotationSeconds` = 1.5 s (template `Duration="0:0:1.5"`), one indeterminate sweep of the progress bar is `FluentProgressBar.IndeterminateSeconds` = 1.2 s.
- Styles are spread across `Themes/Controls/FluentProgress.xaml` (progress bar, progress ring), `FluentFeedback.xaml` (info bar, badge, info badge, snackbar, empty state), and `FluentDialogs.xaml` (loading overlay). `Themes/Controls/FluentNotification.xaml` holds no styles for the controls here; it carries the notification host `FluentToastHost` and the drawer `FluentDrawer` (transient feedback like the snackbar, so their layouts can serve as mutual references). `FluentStepBar` has no style in those dictionaries, and neither does `FluentSkeleton` (both, like `FluentChatBubble`, are `OnRender` custom-drawn controls); the `FluentChatBubble` style in `FluentMedia.xaml` only sets `SnapsToDevicePixels`.
- Examples omit `using` lines; in C# samples, import `System`, `System.Windows`, `System.Windows.Controls`, `WpfUi.Common.Controls`, `WpfUi.Common.Theming`, and related namespaces.

## FluentProgressBar

Fluent progress bar: a rounded 4-pixel track with an accent-colored progress block, supporting determinate progress and an indeterminate mode (a slider loops sweeping across). The class derives directly from WPF's `System.Windows.Controls.Primitives.RangeBase`, so the clamping of `Minimum` / `Maximum` / `Value` and `ValueChanged` are all native behavior.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0 | Lower bound of the progress range. Inherited from `RangeBase`; this control overrides its metadata (default 0) and attaches the geometry-refresh callback. |
| Maximum | double | 100 | Upper bound of the progress range. The `RangeBase` default of 1 is overridden to 100 by this control, aligning with the percentage scale of WinformUi. |
| Value | double | 0 | Current progress. Inherited from `RangeBase`, automatically clamped to `[Minimum, Maximum]`, raises `ValueChanged` on change. |
| IsIndeterminate | bool | false | Indeterminate mode. When true, `Value` is ignored and a slider 35% of the track width loops from left to right (1.2 s per pass, `RepeatBehavior.Forever`); setting it back to false stops the animation and the progress block returns to the fill implied by `Value`. |
| Fraction | double | — (read-only) | Share of the current value within `Minimum..Maximum` (0~1); treated as 0 when the range is invalid (`Maximum <= Minimum`). Marked `[Browsable(false)]`, intended for bindings. |

There are also three public constants: `TrackHeight` = 4 (track height, referenced in the template as `{x:Static ui:FluentProgressBar.TrackHeight}`), `IndeterminateFraction` = 0.35, `IndeterminateSeconds` = 1.2.

### Events

This control declares no public events of its own. For value changes use the inherited `RangeBase.ValueChanged` (`RoutedPropertyChangedEventHandler<double>`).

### Examples

```xml
<ui:FluentProgressBar Value="60" Minimum="0" Maximum="100" />

<ui:FluentProgressBar Width="320" Height="8"
                      IsIndeterminate="True" />

<ui:FluentProgressBar Width="320"
                      Value="{Binding DownloadPercent, Mode=TwoWay}"
                      Maximum="100" />
```

```csharp
FluentProgressBar progress = new FluentProgressBar
{
    Width = 320,
    Minimum = 0,
    Maximum = 100,
    Value = 40
};
panel.Children.Add(progress);

// Switch to indeterminate mode while the task progress is unknown
progress.IsIndeterminate = true;

// Switch back to determinate once progress is known
progress.IsIndeterminate = false;
progress.Value = 75;

progress.ValueChanged += OnProgressValueChanged;

private void OnProgressValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    double percent = e.NewValue;
}
```

### Notes

- Show/hide is decided by layout; the control has no visibility switch of its own. The template is two `Border`s in a `Grid` (`PART_Track` for the track, `PART_Indicator` for the progress block); both take `TrackHeight` = 4 and are vertically centered within the control, with the corner radius set to 1000 so WPF clamps it into a half-height capsule. Increasing `Height` only adds whitespace, it does not thicken the track; the style's `MinHeight` is 8.
- Width does not rely on a converter: `OnApplyTemplate` / `ValueChanged` / `SizeChanged` all call the internal `RefreshGeometry()`, which assigns `PART_Indicator.Width` directly from the fraction, so **the template parts must exist** before anything is drawn.
- Track background is `ControlStrongStrokeDefaultBrush`, progress block is `SystemAccentColorPrimaryBrush`. When disabled (`IsEnabled = false`) the whole template drops to `Opacity` 0.45, leaving only the track and a faded progress block.
- Size recomputation in indeterminate mode is debounced: the animation is not restarted when the start/end positions derived from the track width change by less than 0.5 DIP, keeping every layout pass from yanking the slider back to the start for a visible jump.

## FluentProgressRing

Fluent progress ring: a dash array cuts a 270° (`ArcSweep` = 0.75) accent-colored arc out of a full-circumference stroke, and the whole ring rotates at constant speed, signaling "working, progress unknown". The class derives from `System.Windows.Controls.Control`; the style lives in `FluentProgress.xaml`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsActive | bool | true | Whether the ring is spinning. When true, a template trigger starts the rotation Storyboard on `PART_Ring`; when false, the animation stops and `PART_Ring`'s `Visibility` is set to `Collapsed` (only the ring itself stops drawing; the control still occupies its original layout space). |

There is no public numeric progress property — this control is indeterminate-only. Use `FluentProgressBar` for percentages.

Public constants: `DefaultSize` = 32 (edge length used for measurement when the size is unspecified), `MinStrokeThickness` = 2 (stroke lower bound), `ArcSweep` = 0.75, `RotationSeconds` = 1.5.

### Events

No public events or methods of its own.

### Examples

```xml
<ui:FluentProgressRing Width="48" Height="48" IsActive="True" />

<ui:FluentProgressRing Width="32" Height="32"
                       IsActive="{Binding IsBusy}" />
```

```csharp
FluentProgressRing ring = new FluentProgressRing { Width = 48, Height = 48 };
panel.Children.Add(ring);

// Stop the ring when the work finishes (the ring collapses; the control still reserves its Width / Height)
ring.IsActive = false;
```

### Notes

- The style presets `Width` / `Height` to 32 and `Focusable` = False; the template is a single centered `Ellipse` (`PART_Ring`) with stroke `SystemAccentColorPrimaryBrush` and `StrokeDashCap` Round.
- Stroke thickness adapts to the size: `max(2, min(ActualWidth, ActualHeight) / 10)`; the `Ellipse`'s actual width/height are then derived from `size - thickness`, which yields the dash length. Size changes are recomputed via `SizeChanged`.
- `IsActive = false` only removes the ring; the control still reserves its `Width` / `Height` (the template trigger collapses `PART_Ring`) — the blueprint's ring keeps its size once stopped too, and a stable footprint stops the layout from jumping between busy and idle. To drop the reserved space as well, set this control's own `Visibility` to `Collapsed`.
- When disabled the template drops `Opacity` to 0.45; the animation still follows `IsActive`.

## FluentStepBar

Fluent step bar: numbered round markers plus connector lines, each step with a title and an optional description line, for wizards, paged forms, pipelines — anything with "discrete step N of M". The class derives from `Control`, draws in `OnRender`, takes all colors from the current palette, and repaints automatically on theme changes. The class is marked `[DefaultProperty("StepIndex")]`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Steps | `ObservableCollection<string>` | empty collection | Step titles, in order. Not a dependency property; the constructor holds the collection. Adds/removals/edits trigger `InvalidateMeasure` + `InvalidateVisual` to repaint. In XAML, append via `<ui:FluentStepBar.Steps><sys:String>…</sys:String></ui:FluentStepBar.Steps>`. |
| Descriptions | `ObservableCollection<string>` | empty collection | Second-line descriptions aligned with `Steps` by index, with the same automatic repaint; a step without an entry draws no description. |
| StepIndex | int | 0 | Zero-based index of the current step. Steps with a lower index draw as "completed" (the marker swaps to a check glyph). Metadata carries `AffectsRender`. |
| Status | `FluentStepStatus` | Progress | Annotation mode for the current step, also affecting the connector fill; see the enum table. Metadata carries `AffectsRender`. |
| Orientation | `FluentStepBarOrientation` | Horizontal | Layout direction; changes trigger both `InvalidateMeasure` and repaint. |
| ShowDescriptions | bool | true | Whether to draw description lines; when false nothing is drawn even if `Descriptions` has content, and the default horizontal height shrinks by 16. |
| Count | int | — (read-only) | Step count, computed as `max(1, Steps.Count)`, for external "next step" bounds checks. Marked `[Browsable(false)]`. |

The blueprint keeps its step list in `FluentStepCollection` (a `StringCollection` subclass with an `internal` constructor that takes the owner's repaint callback and calls it from `Add` / `AddRange` / index assignment); this library uses `ObservableCollection<string>` instead: `CollectionChanged` covers the same "edit it and it repaints" contract, XAML can append entries one at a time, and a host can replace the whole collection instance.

Public constants: `MarkerSize` = 28 (marker diameter), `MarkerFontSize` = 11 (base font size for the check glyph, actually used at 0.75×), `PreferredWidth` = 520, `PreferredHeight` = 92.

`FluentStepStatus` enum (defined in `WpfUi.Common.Controls`):

| Value | Meaning |
| --- | --- |
| Progress | Current step in progress: solid accent marker with the step number, connectors filled only up to before the current step. |
| Success | The whole flow completed: all markers (including the current step) draw as completed, connectors fully filled. |
| Error | Current step failed: only the current marker switches to a `SystemFillCritical` fill with a white number; earlier steps remain completed. |

`FluentStepBarOrientation` enum:

| Value | Meaning |
| --- | --- |
| Horizontal | Left to right, title centered below the marker, description 18 pixels further down. |
| Vertical | Top to bottom, title left-aligned to the right of the marker. |

### Events

No public events of its own. The control does not handle the mouse; clicking a step produces no navigation. For "click step N, jump to step N", place buttons externally or run your own hit test and then write `StepIndex`.

### Examples

```xml
<!-- The implicit collection syntax needs an extra xmlns:sys="clr-namespace:System;assembly=mscorlib" declaration -->
<ui:FluentStepBar x:Name="WizardSteps"
                  Width="620" Height="92"
                  StepIndex="1"
                  Status="Progress"
                  Orientation="Horizontal"
                  ShowDescriptions="True">
    <ui:FluentStepBar.Steps>
        <sys:String>Prepare environment</sys:String>
        <sys:String>Pull data</sys:String>
        <sys:String>Build report</sys:String>
        <sys:String>Deliver</sys:String>
    </ui:FluentStepBar.Steps>
    <ui:FluentStepBar.Descriptions>
        <sys:String>Check dependencies</sys:String>
        <sys:String>Scrape page by page</sys:String>
        <sys:String>Aggregate charts</sys:String>
    </ui:FluentStepBar.Descriptions>
</ui:FluentStepBar>
```

```csharp
FluentStepBar steps = new FluentStepBar { StepIndex = 1 };
steps.Steps.Add("Prepare");
steps.Steps.Add("Package");
steps.Steps.Add("Push");
steps.Steps.Add("Verify");
steps.Descriptions.Add("Commit");
panel.Children.Add(steps);

// Advance: pressing next past the last step declares the whole flow successful
if (steps.StepIndex >= steps.Count - 1)
{
    steps.Status = FluentStepStatus.Success;
}
else
{
    steps.Status = FluentStepStatus.Progress;
    steps.StepIndex = Math.Min(steps.Count - 1, steps.StepIndex + 1);
}

// Current step failed: change only Status, keep StepIndex in place
steps.Status = FluentStepStatus.Error;

// Vertical: spread over height, titles land to the right of the markers
steps.Orientation = FluentStepBarOrientation.Vertical;
steps.Width = 260;
steps.Height = 240;
```

### Color sources

| Element | Theme token |
| --- | --- |
| Completed / in-progress marker fill | `SystemAccentColorPrimary` |
| Marker number and check-glyph foreground | `TextOnAccentPrimary` (white in the error state) |
| Error-state current marker fill | `SystemFillCritical` |
| Unreached marker background / stroke | `ControlFillSecondary` / `ControlStrokeDefault` |
| Connector passed / unreached segments | `SystemAccentColorPrimary` / `DividerStrokeDefault` |
| Title (reached / unreached / control disabled) | `TextFillPrimary` / `TextFillSecondary` / `TextFillDisabled` |
| Description text | `TextFillSecondary` |
| Checkmark glyph of completed markers | `SymbolRegular.Checkmark24` |

### Notes

- When `Steps` is empty, `OnRender` returns immediately and the control draws nothing (not even empty lines); the step count is computed as `max(1, Steps.Count)` to avoid division by zero.
- `StepIndex` **is not clamped at the top**; drawing marks a step completed when `index < StepIndex`: assigning a value past the last step draws every marker as completed with no "current step". To express "all done", use "stay on the last step + `Status = Success`".
- The horizontal layout splits the available width evenly: the first marker lands at `ActualWidth / (steps × 2)`, the rest are spaced by `(ActualWidth - first × 2) / (steps - 1)`, with a 60-pixel minimum per step title area. Many steps or long titles squeeze each other; increase `Width` or switch to `Vertical`. The vertical layout splits `ActualHeight` the same way.
- `MeasureOverride` applies the requested sizes only when the parent offers infinite available size: with infinite width, horizontal takes `max(520, steps × 96)` and vertical takes 200; with infinite height, horizontal takes 92 (76 with descriptions off) and vertical takes `max(140, steps × 60)`. When placing the control in an infinite-space container such as a `StackPanel`, set `Width` / `Height` explicitly.
- Connector thickness is 2 pixels, the description line height is 16 pixels, the title line height is 18 pixels.
- `IsEnabled = false` only switches text to the disabled color and dims unreached markers; completed and in-progress markers stay accent-colored. `IsEnabledChanged` is subscribed and repaints automatically.
- The blueprint had to pre-blend translucent colors with the background (GDI+ has no alpha compositing); the WPF version hands them straight to the compositor, so colors land closer to the original WinUI values.

## FluentTaskbarProgress

Non-visual component (derives from `System.ComponentModel.Component`): shows indeterminate, determinate, paused, or error progress on the **taskbar button** of a `Window`, backed by the shell's `ITaskbarList3`. It is neither an attached property nor a static API — point the instance's `Window` property at the target window; property changes take effect immediately.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Window | `System.Windows.Window` | null | The window showing progress. Assigning subscribes to `SourceInitialized` and `Closed`: while the handle does not exist yet (`WindowInteropHelper.Handle` is `IntPtr.Zero`) the pass is skipped and applied automatically after `SourceInitialized`; rebinding or setting null first clears the old window's button progress to `None`. |
| State | `TaskbarProgressState` | None | Taskbar progress state; see the enum table. |
| Value | int | 0 | Completed amount, paired with `Total`; negative values are clamped to 0 on assignment, then truncated against `Total` when written to the shell. |
| Total | int | 100 | Total progress amount; non-positive values are normalized to 100. |
| IsSupported (static readonly) | bool | — | Whether the current system provides the taskbar progress interface (true on Windows 7 and later). |

`TaskbarProgressState` enum (defined in `WpfUi.Common.Controls`; the numeric values match the shell `TBPFLAG` exactly and pass through directly):

| Value | Number | Appearance |
| --- | --- | --- |
| None | 0 | No progress shown. |
| Indeterminate | 1 | Back-and-forth rolling indeterminate animation. |
| Normal | 2 | Determinate progress bar in the system accent color. |
| Error | 4 | Red determinate progress bar. |
| Paused | 8 | Amber determinate progress bar. |

### Events

No public events.

### Methods

| Method | Description |
| --- | --- |
| `FluentTaskbarProgress()` | Standalone instance; set `Window` yourself. |
| `FluentTaskbarProgress(IContainer container)` | Constructs and calls `container.Add(this)`, letting the designer component tray manage disposal. |
| `void Apply()` | Re-pushes the current `State` / `Value` / `Total` to the bound window; call manually after the handle is rebuilt. |
| `void Reset()` | Resets `State` to `None` and clears the progress on the taskbar button. |
| `void Dispose()` | Inherited from `Component`; only unsubscribes from the window's events, does not release the shell object. |

### Examples

The component is not a `FrameworkElement` and cannot be placed in the visual tree; hold it in code.

```csharp
private readonly FluentTaskbarProgress _taskbar = new FluentTaskbarProgress();

private void OnLoaded(object sender, RoutedEventArgs e)
{
    _taskbar.Window = this;
    _taskbar.Total = 100;
    _taskbar.State = TaskbarProgressState.Normal;
}

private void OnTick(object sender, EventArgs e)
{
    if (!_taskbar.IsSupported)
    {
        return;
    }

    _taskbar.Value = _taskbar.Value + 7;      // The taskbar button fills in real time
}

private void OnFailed(object sender, EventArgs e)
{
    _taskbar.State = TaskbarProgressState.Error;
    _taskbar.Value = _taskbar.Total;          // Red full bar signals failure
}

private void OnSucceeded(object sender, EventArgs e)
{
    _taskbar.Reset();                          // Clear after success
}

// Use the indeterminate animation for phases of unknown duration
_taskbar.State = TaskbarProgressState.Indeterminate;
```

### Notes

- `Value` is written back to the shell only in the three determinate states `Normal` / `Error` / `Paused`; `Indeterminate` and `None` set only the state and never a value, so the shell does not treat the rolling animation as a value bar.
- Properties can be set from any thread: the internal `ApplyCore` marshals the shell write back to the UI thread via `window.Dispatcher.BeginInvoke`; no second `ITaskbarList3` is built on worker threads.
- The `ITaskbarList3` object is cached per UI thread (`[ThreadStatic]`) and kept alive — releasing it early would make the taskbar button lose the progress bar currently shown.
- When the system is unsupported, a group policy disables it, or an interface call fails, everything is silently ignored and no exception is thrown; check `IsSupported` first.
- In multi-window applications, create one instance per window and point `Window` at your own top-level window; when the window `Closed` fires, the component resets the state to `None` and unsubscribes automatically.
- Unrelated to `FluentProgressBar`; this component takes part in no WPF layout or rendering.

## FluentInfoBar

Fluent info bar: a severity-colored banner with a circular icon, a bold title, body text, and an optional close button. The class derives from `Control` and implements `IIconControl`; the style lives in `FluentFeedback.xaml`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Severity | `InfoBarSeverity` | Informational | Severity level, deciding the background, the icon-circle fill, and the icon glyph; changes automatically recompute the icon and its foreground. |
| Title | string | "" | Bold title (`BodyLargeFontSize` + SemiBold). When empty, the template collapses the title row, leaving only the body line. |
| Message | string | "" | Body text. When empty, that row collapses as well. With both set, two lines render, both wrapping automatically (`TextWrapping="Wrap"`). |
| IsClosable | bool | true | Whether the close button on the right shows (`PART_CloseButton`, a 24×24 `FluentButton`, icon `Dismiss16`). When false, the template collapses the button. |
| Icon | `IconElement` | null | Custom icon. When empty, a 12-pixel `SymbolIcon` is filled automatically per `Severity`; once explicitly assigned, it is never overwritten by the automatic logic again. |
| SeverityIconForeground | `Brush` | `Brushes.White` | Glyph color on the icon circle, recomputed by code when `Severity` or the theme changes: in the light theme, Warning uses near-black (`#E4000000`), everything else is white. Marked `[Browsable(false)]`; the template injects it into the icon via `TextElement.Foreground`. |

Public constant `CloseButtonSize` = 24.

`InfoBarSeverity` enum (defined in `WpfUi.Common.Controls`; the members match WinformUi's `InfoBarSeverity`):

| Value | Background / icon-circle token | Automatic icon glyph |
| --- | --- | --- |
| Informational | `SystemFillAttentionBackground` / `SystemFillAttention` | `SymbolRegular.Info16` |
| Success | `SystemFillSuccessBackground` / `SystemFillSuccess` | `SymbolRegular.Checkmark16` |
| Warning | `SystemFillCautionBackground` / `SystemFillCaution` | `SymbolRegular.Warning16` |
| Error | `SystemFillCriticalBackground` / `SystemFillCritical` | `SymbolRegular.Dismiss16` |

### Events

| Member | Signature | Description |
| --- | --- | --- |
| CloseButtonClick | `event EventHandler` | Fires first when the close button is clicked. |
| Closed | `event EventHandler` | Fires after the dismissal completes: internally the control's `Visibility` is set to `Collapsed` first (via `SetCurrentValue`, preserving style bindings), then this event fires. |

### Examples

```xml
<ui:FluentInfoBar Severity="Warning"
                  Title="Low disk space"
                  Message="Less than 10% space remaining; consider cleaning temporary files."
                  IsClosable="True" />

<ui:FluentInfoBar Severity="Error"
                  Title="Upload failed"
                  Message="The connection was closed by the remote host."
                  Icon="ErrorCircle24" />

<ui:FluentInfoBar Title="Custom icon"
                  Message="The icon can be any IconElement.">
    <ui:FluentInfoBar.Icon>
        <ui:SymbolIcon Symbol="Cloud24" FontSize="12" />
    </ui:FluentInfoBar.Icon>
</ui:FluentInfoBar>
```

```csharp
FluentInfoBar bar = new FluentInfoBar
{
    Severity = InfoBarSeverity.Warning,
    Title = "Low disk space",
    Message = "Less than 10% space remaining; consider cleaning temporary files.",
    IsClosable = true
};
bar.CloseButtonClick += OnInfoBarCloseButtonClick;
bar.Closed += OnInfoBarClosed;
panel.Children.Add(bar);

private void OnInfoBarClosed(object sender, EventArgs e)
{
    // Visibility is already Collapsed here; the control is still in its parent
}
```

### Notes

- The close button only sets `Visibility` to `Collapsed`; it does not remove the control from its parent and does not `Dispose`. For full removal, handle it yourself in `Closed`. Programmatic dismissal can also set `Visibility` directly, but that triggers neither event above.
- Style: `MinHeight` 52, `Padding` 16,12, shell `CornerRadius` from `ControlCornerRadius` (4), a 1-pixel `CardStrokeDefault` stroke; the icon circle is fixed at 24×24 (`CornerRadius` 12) top-aligned, and the close button is top-aligned the same way. With the whole control disabled, the template `Opacity` drops to 0.45.
- The layout is four columns: icon, a 12-pixel gap, the text column (`*`, vertically centered), and the close-button column; when the title or body is empty, the corresponding row collapses.
- On theme change (`ApplicationThemeManager.ThemeChanged`, subscribed while the control is `Loaded`) only `SeverityIconForeground` is recomputed; the backgrounds refresh themselves through `DynamicResource`.
- After `Icon` has been set explicitly, later `Severity` changes only swap colors, not the icon; setting `Icon` back to `null` does not restore the automatic icon either (it is already recorded internally as "explicitly assigned") — assign a `SymbolIcon` manually.

## FluentBadge

Fluent badge: a capsule background with a short bit of text, for labels like "New" or "Beta". The class derives from `ContentControl` and implements `IAppearanceControl`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | object | "1" | Text shown inside the capsule (inherited `Content` from `ContentControl`). The constructor presets it to the string `"1"` via `SetCurrentValue`. |
| Appearance | `ControlAppearance` | Primary | Appearance variant, deciding the capsule background and text color; on change `AppearanceBehavior.Refresh` is called to re-register the theme resource references. |

`ControlAppearance` values (defined in `WpfUi.Common.Controls`): `Secondary`, `Primary`, `Info`, `Success`, `Caution`, `Danger`, `Transparent`, `Dark`, `Light`.

### Events

No public events of its own.

### Examples

```xml
<StackPanel Orientation="Horizontal">
    <ui:FluentBadge Content="New" Margin="0,0,8,0" />
    <ui:FluentBadge Content="Preview" Appearance="Info" Margin="0,0,8,0" />
    <ui:FluentBadge Content="Beta" Appearance="Caution" Margin="0,0,8,0" />
    <ui:FluentBadge Content="Deprecated" Appearance="Danger" />
</StackPanel>
```

```csharp
FluentBadge badge = new FluentBadge
{
    Content = "Beta",
    Appearance = ControlAppearance.Caution,
    Width = 56
};
row.Children.Add(badge);
```

### Notes

- The style (`FluentFeedback.xaml`) sets `MinWidth` 24, `Height` 18, `Padding` 6,0, `FontSize` from `CaptionFontSize`, `Focusable` False, and sets the attached property `theming:AppearanceBehavior.ApplyAppearance` to True — the backgrounds and text colors all reuse the button appearance tokens.
- The shell `CornerRadius` is set to 1000; WPF clamps it to half the height, so any height renders as a standard capsule.
- The control does not widen itself as the content grows (`ContentControl`'s automatic measurement still applies, but the style fixes `Height`); set `Width` or `Padding` explicitly for more room.

## FluentInfoBadge

Fluent info badge: a 10×10 severity-colored dot when `Value` ≤ 0, automatically widened into a numeric capsule when `Value` > 0; commonly used as a corner mark on navigation items. The class derives from `Control`, is defined in the same file as `FluentBadge`, and its style lives in `FluentFeedback.xaml`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | int | 0 | The number shown. ≤ 0 draws only the dot; a positive number draws digits and widens the capsule by the measured text width. Metadata carries `AffectsMeasure` (the callback also updates `IsDot`). |
| Severity | `InfoBadgeSeverity` | Attention | Severity level, deciding the fill color; see the enum table. |
| IsDot | bool | true | Derived state of whether `Value` ≤ 0; the template switches between the dot and the numeric capsule based on it. Marked `[Browsable(false)]`; the CLR wrapper is getter-only. |

Public constants: `BadgeHeight` = 16 (dot diameter and capsule height), `MinNumericWidth` = 18, `NumericPadding` = 10 (combined left+right padding), `DigitWidth` = 7.

`InfoBadgeSeverity` enum (defined in `WpfUi.Common.Controls`, with fill tokens):

| Value | Meaning / fill token |
| --- | --- |
| Attention | Attention (default) · `SystemFillAttention` |
| Informational | Informational · `SystemFillInformational` |
| Success | Success · `SystemFillSuccess` |
| Caution | Caution · `SystemFillCaution` |
| Critical | Critical · `SystemFillCritical` |

### Events

No public events or methods of its own.

### Examples

```xml
<!-- Unread dot -->
<ui:FluentInfoBadge />

<!-- Numeric badge -->
<ui:FluentInfoBadge Value="12" Severity="Critical" />

<!-- Success-status count -->
<ui:FluentInfoBadge Value="8" Severity="Success" />

<ui:FluentInfoBadge Value="{Binding UnreadCount}" Severity="Attention" />
```

```csharp
FluentInfoBadge dot = new FluentInfoBadge();
FluentInfoBadge count = new FluentInfoBadge { Value = 12, Severity = InfoBadgeSeverity.Critical };
FluentInfoBadge done = new FluentInfoBadge { Value = 8, Severity = InfoBadgeSeverity.Success };
```

### Notes

- Sizes come from `MeasureOverride`: the dot is a fixed 10×10 (set to 10 from blueprint 1.8.1 onward); the numeric capsule is 16 tall and `max(18, 8 + measured digit width)` wide — the width is measured with the font this control actually renders in, and only falls back to the `DigitWidth` = 7 per-character estimate when measurement is impossible. Do not pin `Width` / `Height` manually.
- The number is drawn centered in a `TextBlock`, `FontSize` 11, SemiBold, foreground `TextFillInverseBrush`; `Value` is an int, so the template must go through `Binding` (`TemplateBinding` performs no type conversion), and bindings on `Value` therefore work normally.
- The dot state collapses the numeric text via an `IsDot` trigger, rather than displaying `Value` as "0".
- When disabled the template `Opacity` drops to 0.45; the control sets `Focusable` = False and stays out of the Tab order.

## FluentSnackbar

Fluent snackbar: a transient notice docked at the bottom-center of a window, optionally with one action button, hiding itself after a timeout. The class derives from `Control`; in the WPF version the overlay surface is carried by an internal `Popup` (the style in `FluentFeedback.xaml` only draws the surface) instead of inserting child controls into the host window's tree.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | "" | Bold title. When empty, the template collapses that row. |
| Message | string | "" | Body text (secondary text color). When empty, that row collapses. |
| ActionText | string | "" | Text of the action button on the right (`PART_ActionButton`); when empty, the button collapses and stays hidden. Changes trigger `InvalidateMeasure`. |
| Timeout | int | 4000 | Auto-hide delay in milliseconds. **Not a dependency property**; reads and writes the internal `DispatcherTimer.Interval`, and assignment is clamped to at least `MinTimeout` = 500. |
| IsOpen | bool | — (read-only) | Whether it is currently showing: `Popup.IsOpen` when the popup exists, otherwise `Visibility == Visible`. Marked `[Browsable(false)]`. |

Public constants: `DefaultWidth` = 420, `DefaultHeight` = 56, `BottomGap` = 16 (gap from the window's bottom edge), `MinTimeout` = 500.

### Events

| Member | Signature | Description |
| --- | --- | --- |
| ActionClick | `event EventHandler` | Fires when the action button is clicked; as in the blueprint, it does **not** hide the snackbar automatically. |
| Hidden | `event EventHandler` | Fires after hiding, covering both the `Timeout` expiry and a manual `HideSnackbar()`. |

### Methods

| Method | Description |
| --- | --- |
| `void ShowSnackbar()` | Show in place: opens the `Popup` if one exists, otherwise sets `Visibility` to `Visible`, and restarts the timer. |
| `void ShowSnackbar(Window owner)` | Floats centered at the bottom of the given window (lazily builds the `Popup` and sets itself as `Child`); a null `owner` behaves like the parameterless overload. |
| `void HideSnackbar()` | Stops the timer, closes the popup, sets `Visibility` to `Collapsed`, and raises `Hidden`. |
| `static FluentSnackbar Show(Window owner, string title, string message, string actionText = null)` | One-line popup: creates an instance, floats it at the window bottom, tears down the popup after `Hidden`, and returns the instance. |

### Examples

```xml
<!-- Already in the layout; the style starts Collapsed and code controls visibility -->
<ui:FluentSnackbar x:Name="SaveNotice"
                   Title="Sync complete"
                   Message="128 files synchronized."
                   ActionText="View"
                   Timeout="6000" />
```

```csharp
// One-line popup (recommended): bottom-center, auto-dismisses after 4 seconds by default
FluentSnackbar bar = FluentSnackbar.Show(this, "Message sent", "Your message has been delivered.", "Undo");
bar.ActionClick += OnUndoClick;

private void OnUndoClick(object sender, EventArgs e)
{
    UndoLastChange();
    bar.HideSnackbar();     // Clicking the button does not collapse it; call this yourself
}

// Use the parameterless overload when the control is already in the layout
SaveNotice.ShowSnackbar();
```

### Notes

- The show/hide mechanism has two modes: placed in the layout, it only toggles the control's own `Visibility` (the style starts `Collapsed`); when `ShowSnackbar(Window)` or the static `Show` is called, an internal `Popup` is built (`Placement="Relative"`, `AllowsTransparency=true`, `StaysOpen=true`, not focusable) with `Child` set to itself — the control is then "moved" from the layout into the popup, and its position is recomputed whenever this control or the host window raises `SizeChanged` (and on every `Opened`) against the host window's current size: horizontally centered at `max(0, (window width - own width) / 2)`, vertically at `max(0, window height - own height - 16)`.
- Rebinding to a new window closes and discards the old `Popup` before rebuilding it; instances from the static `Show` tear down the popup after `Hidden` (`Child` set to null). The control itself is not `Dispose`d and can be reused. The handlers that recompute the position are attached when the popup is built and removed when it is torn down (including the host window's `SizeChanged`), so repeated popups never pile handlers onto the host.
- The style presets `Width` 420, `MinHeight` 56, `Padding` 16,12, background `AcrylicBackgroundFillDefault`, stroke `SurfaceStrokeFlyout`, corner radius from `OverlayCornerRadius` (8). Title and body both truncate with an ellipsis instead of wrapping.
- The action button is a transparent native `Button`: hover `SubtleFillSecondary`, pressed `SubtleFillTertiary`, text color `AccentTextFillPrimary`.
- The constructor sets `Focusable = false`, so showing the snackbar steals no focus.

## FluentErrorProvider

Fluent validation-error component: derives from `Component`, is not a visual control, and is **not an attached-property provider** either. For each associated `FrameworkElement` it attaches an `Adorner`: a 1-pixel critical-color outline around the control's bounds plus a theme-following symbol glyph at the top-right corner, while writing the message into the control's `ToolTip`. It only displays errors — it performs no validation and blocks no saves or clicks.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IconSymbol | `SymbolRegular` | ErrorCircle24 | Error icon glyph; changes refresh the icons of all attached adornments. |
| IconSize | double | 16 (`DefaultIconSize`) | Icon font size (DIP). |
| IconPadding | double | 2 (`DefaultIconPadding`) | Gap between the icon and the control's top-right corner; negative values throw `ArgumentOutOfRangeException`. |
| BlinkStyle | `FluentErrorBlinkStyle` | BlinkIfDifferentError | Blink policy; see the enum table. Assignment resets the visible state and the blink count. |
| ErrorCount | int | — (read-only) | Number of controls currently carrying an error. Marked `[Browsable(false)]`. |

`FluentErrorBlinkStyle` enum (counterpart of WinForms' `ErrorBlinkStyle`):

| Value | Behavior |
| --- | --- |
| NeverBlink | The icon is always shown; the timer never starts. |
| AlwaysBlink | While any error exists, blinking continues with a 500 ms beat (`BlinkIntervalMs`). |
| BlinkIfDifferentError | Default. When the message of an existing error changes, blink for `BlinkTickCount` = 4 beats, then return to steady display; setting an error for the first time does not blink. |

### Events

| Member | Signature | Description |
| --- | --- | --- |
| ErrorChanged | `event EventHandler<FluentErrorChangedEventArgs>` | Fires after a control's error is actually added, modified, or cleared. `FluentErrorChangedEventArgs.Element` (read-only, `FrameworkElement`) identifies the control. |

The event semantics deserve attention:

- Setting a non-empty message for the first time, changing message A to B, and clearing an existing message all fire it; repeatedly setting the same message, or clearing a control that never had an error, do not.
- `ClearErrors()` fires once per control; nothing fires when no errors existed.
- Disposing the `FluentErrorProvider` removes all displays without firing this event; the constructor subscribes to `ApplicationThemeManager.ThemeChanged` and `Dispose` unsubscribes.

### Methods

| Method | Description |
| --- | --- |
| `void SetError(FrameworkElement element, string message)` | Sets or clears the error on a control. `null` and empty strings both count as clearing (a whitespace-only string remains a valid message). A null `element` throws `ArgumentNullException`; calls after disposal throw `ObjectDisposedException`. |
| `string GetError(FrameworkElement element)` | Returns the current message, or `null` when nothing is recorded; a null `element` throws `ArgumentNullException`. |
| `void ClearError(FrameworkElement element)` | Equivalent to `SetError(element, null)`. |
| `void ClearErrors()` | Clears all records. |
| `void Dispose()` | Inherited from `Component`: stops the timer, unsubscribes from theme and control events, removes all adornments, and restores the hijacked `ToolTip`s. |

### Examples

The component is not a `FrameworkElement` and never enters the visual tree, so the examples focus on holding the instance in C# (keep it in a window field and release it in `Dispose(bool)`).

```csharp
private readonly FluentErrorProvider _errors = new FluentErrorProvider();

private void OnValidate(object sender, RoutedEventArgs e)
{
    _errors.SetError(NameBox, string.IsNullOrWhiteSpace(NameBox.Text) ? "User name is required" : null);
    _errors.SetError(PasswordBox, PasswordBox.Text.Length < 6 ? "At least 6 characters" : null);

    int count = _errors.ErrorCount;
    Hint.Text = count == 0 ? "All checks passed" : "There are " + count + " errors; hover a red-outlined control to read the message.";
}

private void OnClear(object sender, RoutedEventArgs e)
{
    _errors.ClearErrors();
}

_errors.ErrorChanged += OnErrorChanged;

private void OnErrorChanged(object sender, FluentErrorChangedEventArgs e)
{
    FrameworkElement target = e.Element;
    string message = _errors.GetError(target);
}
```

```csharp
// Change the icon and the blink policy
_errors.IconSymbol = SymbolRegular.Warning24;
_errors.IconSize = 14;
_errors.IconPadding = 4;
_errors.BlinkStyle = FluentErrorBlinkStyle.AlwaysBlink;
```

### Display mechanics and common pitfalls

- Drawing relies on adornments: the internal `ErrorAdorner : Adorner` paints a 1-pixel rectangle in `OnRender` with `SystemFillCriticalBrush`; the icon is a `SymbolIcon` inside the adornment (foreground taken as a resource reference to `SystemFillCriticalBrush`), positioned at the top-right with `x = width - icon width - IconPadding`, `y = IconPadding`. The adornment as a whole is `IsHitTestVisible = false` and never blocks interaction.
- Adornments attach to the layer returned by `AdornerLayer.GetAdornerLayer(element)`. If the target control is not yet in a visual tree with an `AdornerLayer` (for example, not `Loaded` yet), this attach attempt fails; the component relies on the control's `Loaded` event to retry. It detaches on `Unloaded` and reattaches on the next `Loaded`; the records are never lost.
- `ToolTip` gets hijacked: setting an error writes the message; on clearing, a control that had its own local `ToolTip` (detected via `ReadLocalValue`) gets its original value restored, otherwise `ClearValue` is called. Do not rely on two tooltip sources for the same control.
- One message per control: a second `SetError` replaces the old text; merge multiple errors into a single string in business code.
- The red outline is drawn at the edge of the control's **rendered bounds** (inset by 0.5 pixels); the icon may overlap a clear button or password-reveal button on the right — reserve `IconPadding` or layout space yourself; increasing `IconPadding` only shifts the offset, it does not change the control's layout.
- The component must be disposed explicitly (as a window field released in `Dispose(bool)`, or handed to an `IContainer`); otherwise the subscribed `ThemeChanged` keeps the instance alive indefinitely.
- Unrelated to native `System.Windows.Controls.Validation` / `Validation.ErrorTemplate`: this component never reads validation results — call `SetError` yourself.

## FluentLoadingScreen

Fluent loading overlay: covers the host window entirely; at its center sit a 48-pixel progress ring and a line of text. The class derives from `Control`, is marked `[ToolboxItem(false)]` (kept out of the toolbox), and its style lives in `FluentDialogs.xaml`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| LoadingText | string | `UiText.Get("Loading")`: literal Chinese `"加载中..."`, `"Loading..."` otherwise | Prompt text centered below the progress ring (`BodyLargeFontSize`). The default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md). The static `Show(owner, text)` still turns null into an empty string and does not go through the table. |
| IsShowing | bool | — (read-only) | Whether it is currently mounted on a host window, i.e. whether the internal mounter is alive. Marked `[Browsable(false)]`. |

Public constant `RingSize` = 48; the `FluentProgressRing` in the template uses it as its `Width` / `Height`.

### Events

No public events.

### Methods

| Method | Description |
| --- | --- |
| `FluentLoadingScreen ShowOn(Window owner)` | Covers the given window and returns itself. Returns immediately without a second mount when `owner` is null or it is already showing. |
| `void HideScreen()` | Removes the overlay and restores the window's original content; returns immediately when not mounted. |
| `static FluentLoadingScreen Show(Window owner, string text)` | Creates an instance, sets `LoadingText` (null normalized to an empty string), and calls `ShowOn(owner)`. |

### Examples

```xml
<!-- Placed directly in the layout, it only draws the mask in place (filling its Grid cell); use ShowOn / Show for whole-window coverage -->
<ui:FluentLoadingScreen Grid.Row="0" Grid.RowSpan="2"
                        LoadingText="Exporting report…" />
```

```csharp
FluentLoadingScreen screen = FluentLoadingScreen.Show(this, "Loading data…");

// Loading finished (both success and failure branches must reach this)
screen.HideScreen();
```

```csharp
FluentLoadingScreen screen = new FluentLoadingScreen { LoadingText = "Exporting report…" };
screen.ShowOn(this);

DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
timer.Tick += delegate
{
    timer.Stop();
    screen.HideScreen();
};
timer.Start();
```

### Notes

- How it integrates with the window host: internally it uses `WindowOverlayHost` (`Controls/Dialog/WindowOverlayHost.cs`) to rewrap the window's `Content` into a `Grid` layer — the original content is inserted at layer 0 and the overlay stacks on top; `Detach` restores `Window.Content` to the original object as-is. `AdornerLayer` is not used because WPF custom window templates contain no `AdornerDecorator`, so no adorner layer is reachable. If the original content is not a `UIElement` (e.g. a string), a `ContentControl` is inserted first before entering the `Grid`.
- The overlay therefore covers **inside the window**: it is not a full-screen topmost window and does not intercept other windows. It covers the host content and takes over interaction, so `HideScreen()` must be called when loading ends.
- Style: background `SolidBackgroundFillBaseBrush` (opaque), `IsTabStop` False, `Focusable = false` in the constructor; the content is a centered `StackPanel` (`PART_Ring` progress ring + `LoadingText` text, 12 apart). The ring's `IsActive` defaults to true, so the overlay starts spinning the moment it mounts.
- Re-calling `ShowOn` with the same instance on a different window does not move it automatically: when `IsShowing` is true it returns immediately — call `HideScreen()` first.
- The static `Show` can be called repeatedly for the same window (it reuses that layer and only updates the text), so application code does not have to remember the overlay instance. If you bypass it and stack two layers with `new` + `ShowOn`, `HideScreen()` only removes its own layer and the window content stays trapped under the remaining overlay.

## FluentChatBubble

Fluent chat bubble: an avatar disc plus a bubble with flattened corners (optionally a small tail pointing at the avatar), with a header line, an image, and word-wrapped body text. The class derives from `Control`, is custom-drawn via `OnRender`, and takes all its sizes from `MeasureOverride`; the class is marked `[DefaultProperty("Text")]`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "Message" | Bubble body text. WPF's `Control` has no `Text`, so a same-named property is introduced here; metadata carries `AffectsMeasure \| AffectsRender`. |
| Header | string | "" | Small header above the body (usually the display name, `CaptionFontSize`), with `AffectsMeasure \| AffectsRender`. |
| Image | `ImageSource` | null | Image drawn above the body (the blueprint's `System.Drawing.Image` becomes `ImageSource`), scaled down proportionally to fit `MaxContentWidth`. |
| Placement | `FluentChatPlacement` | Left | Which side the bubble sits on: `Left` for the other party (avatar left, neutral background), `Right` for yourself (avatar right, accent background). |
| ShowAvatar | bool | true | Whether to draw the 32-pixel avatar disc. |
| AvatarGlyph | `SymbolRegular` | Person24 | Glyph at the center of the avatar disc; with `SymbolRegular.Empty` only the disc is drawn. |
| ShowTail | bool | false | Whether to draw a pointing tail toward the avatar side (7 wide, 12 along the edge). |
| UseAccent | bool | true | Whether the self side switches to an accent background; when off, the neutral background plus a `CardStrokeDefaultSolid` stroke is used, like the other party's side. |
| MaxContentWidth | double | 320 (`DefaultMaxContentWidth`) | Maximum body width before wrapping (DIP), with `AffectsMeasure`; assignments below 80 are coerced up to 80 (`MinimumMaxContentWidth`) by the coercion callback, and so are NaN and infinity — letting them through `Math.Max` makes the control measure a NaN `DesiredSize` and throw on the spot. |

Public constants (DIP, matching the blueprint's same-named values): `AvatarBox` = 32, `AvatarGap` = 8, `BubblePadding` = 10, `Radius` = 8, `TailWidth` = 7, `TailHeight` = 12, `HeaderGap` = 3, `ImageGap` = 6.

`FluentChatPlacement` enum:

| Value | Meaning |
| --- | --- |
| Left | Other party: avatar on the left, neutral-colored bubble. |
| Right | Self: avatar on the right, accent-colored bubble. |

### Events

No public events of its own.

### Examples

```xml
<ui:FluentChatBubble Text="Today's data has finished syncing."
                     Header="Alex"
                     Placement="Left" />

<ui:FluentChatBubble Text="Got it, I've pushed my side too."
                     Placement="Right"
                     ShowTail="True"
                     UseAccent="True"
                     MaxContentWidth="280" />

<ui:FluentChatBubble Header="Screenshot"
                     Placement="Right"
                     ShowAvatar="False">
    <ui:FluentChatBubble.Image>
        <BitmapImage UriSource="/Assets/snapshot.png" />
    </ui:FluentChatBubble.Image>
</ui:FluentChatBubble>
```

```csharp
FluentChatBubble mine = new FluentChatBubble
{
    Text = "This one is from me; long text wraps by word automatically.",
    Header = "Me",
    Placement = FluentChatPlacement.Right,
    ShowTail = true,
    MaxContentWidth = 280
};
panel.Children.Add(mine);

BitmapImage photo = new BitmapImage(new Uri("pack://application:,,,/Assets/snapshot.png"));
FluentChatBubble withImage = new FluentChatBubble { Text = "Look at this", Image = photo };

// The blueprint's SizeToContent() equals invalidating the measure in WPF; MeasureOverride recomputes it
mine.SizeToContent();
```

### Notes

- Sizes follow the content naturally: natural width = left inset + bubble width + right inset (the avatar side reserves 32 + 8, the tail side reserves 7), natural height = `max(bubble height, 32)`. Bubble height = 10 padding top and bottom + header height (including the 3 gap) + image height (including the 6 gap) + body height; the body is measured word-wrapped via `FormattedText.MaxTextWidth`, and measurement and drawing share the same object.
- The four corners differ: the bottom corner facing the avatar is flattened to `max(1, 8 × 0.35)` so the tail root joins smoothly; the tail is a triangle merged into the same fill geometry, leaving no seam in the stroke. Neutral backgrounds (the other party's side / `UseAccent` off) additionally draw a 1-pixel `CardStrokeDefaultSolid` stroke.
- The avatar disc uses alpha-bearing `AccentFillDefault` (190 on the self side, 96 on the other side) handed directly to the WPF compositor (the blueprint had to pre-blend with the background); the inner glyph takes `AccentTextFillPrimary`, with a font size of 0.7 × (0.62 × the disc edge length).
- Text and background colors follow the disabled state: with `IsEnabled = false` the background switches to `ControlFillDisabled` / `AccentFillDisabled` and the text to `TextFillDisabled` / `TextOnAccentDisabled`; the control subscribes to `IsEnabledChanged` and repaints automatically.
- Theme changes are handled by subscribing to `ApplicationThemeManager.ThemeChanged` during `Loaded` / `Unloaded` to trigger `InvalidateVisual`; the constructor sets `Focusable = false` (the blueprint's `TabStop = false`).
- Images prefer the logical size (DPI-aware `ImageSource.Width` / `Height`) and fall back to pixel size only when unavailable; when `Image` is null or its size is 0, the row contributes no height.
- To left-align a series of messages, place them in a `StackPanel` and control the landing side with `HorizontalAlignment`; the control itself only requests its natural size and never stretches to the available width.

## FluentEmptyState

Empty-state placeholder (the `WinformUi` blueprint has no counterpart; this is a library addition): a graphic plus a title, a description, and a row of actions, used in lists, tables, and search results to replace a blank area when there is no data. The class derives from `System.Windows.Controls.ContentControl` and `Content` is the action row; the style lives in `Themes/Controls/FluentFeedback.xaml`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | Title, for example "No tickets yet"; the whole title block collapses when the string is empty. Identifier `TitleProperty`. |
| Description | string | `string.Empty` | Description body; wraps automatically when too wide, and the row collapses when the string is empty. Identifier `DescriptionProperty`. |
| Glyph | SymbolRegular | `SymbolRegular.Box24` | Built-in glyph drawn in the graphic slot (an empty box), colored from `TextFillSecondaryBrush`. Identifier `GlyphProperty`. |
| GlyphSize | double | 48 | Edge length shared by the glyph and the image (DIP): NaN falls back to 48, values below 1 clamp to 1, values above `MaxGlyphSize` (512) clamp to 512. Identifier `GlyphSizeProperty`. |
| ImageSource | ImageSource | null | A bitmap that takes over from the glyph: when non-null only the image shows (scaled proportionally, with height and maximum width both taking `GlyphSize`) and the glyph is not layered on top. Identifier `ImageSourceProperty`. |
| TextMaxWidth | double | 320 | Maximum width the title and description may occupy; text beyond it wraps. NaN falls back to 320, clamped between 1 and `MaxTextWidth` (4096). Identifier `TextMaxWidthProperty`. |
| Content | object | null | The XAML content property (`[ContentProperty("Content")]`), inherited from `ContentControl` with no new identifier: put the action buttons inside; the action row collapses when null. |

Public constants: `MaxGlyphSize` = 512, `MaxTextWidth` = 4096. The default property is `Title` (`[DefaultProperty("Title")]`).

### Examples

```xml
<ui:FluentEmptyState Title="No tickets yet"
                    Description="Create one and it will show up here."
                    Glyph="Box24"
                    GlyphSize="64">
    <ui:FluentButton Content="New ticket" Appearance="Primary" />
</ui:FluentEmptyState>

<ui:FluentEmptyState Title="No matching search results"
                     Description="Try a different keyword, or widen the date range."
                     TextMaxWidth="420"
                     ImageSource="/Assets/empty-search.png" />
```

```csharp
FluentEmptyState empty = new FluentEmptyState
{
    Title = "No tickets yet",
    Description = "Create one and it will show up here.",
    Glyph = SymbolRegular.Add24,
    GlyphSize = 64
};
empty.Content = new FluentButton { Content = "New ticket", Appearance = ControlAppearance.Primary };
panel.Children.Add(empty);

// Collapse the whole block once the data arrives; to change only the copy, set empty strings so the corresponding rows disappear
empty.Visibility = Visibility.Collapsed;
empty.Title = string.Empty;
```

### Notes

- The default style sets `HorizontalAlignment` / `VerticalAlignment` = `Center`, `Focusable = false`, `IsTabStop = false`, so dropping it into any container centers it — no need to wrap it in another `Grid`.
- The layout gaps are fixed (DIP): 14 below the graphic block, 6 above the description row, 16 above the action row. An empty segment only collapses its own row; it does not adjust the remaining spacing along with it.
- Glyph versus image visibility is driven by the single check "is `ImageSource` null". The glyph's "collapsed by default" is written in the keyed style `UiEmptyStateGlyphStyle` rather than as a local value — template triggers outrank style setters, which is what lets the trigger flip it back to visible when there is no image; setting a local value directly would suppress the trigger.
- The title takes `BodyLargeFontSize` + `SemiBold` + the control `Foreground` (default `TextFillPrimaryBrush`), the description the default `BodyFontSize` + `TextFillSecondaryBrush`; the font sizes and families come from theme tokens, and light / dark switches refresh in place through `DynamicResource`.
- The disabled state is a template trigger dropping the whole block to 45% opacity, instead of recoloring each text segment.
- The graphic slot is never hidden even when all three text segments are empty: when you need "the entire empty state gone", change `Visibility`, or swap it for a `FluentSkeleton`.

## FluentSkeleton

Skeleton-screen placeholder (no blueprint counterpart; a library addition): it draws a grey silhouette shaped like the target area with a highlight band sweeping across, holding the layout in place before the data arrives — better than a spinning progress ring at conveying "what will appear here". An `OnRender` custom-drawn control deriving directly from `Control`; the theme dictionaries hold no style for it (colors are resolved through the palette in code).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Shape | FluentSkeletonShape | `FluentSkeletonShape.Lines` | Placeholder shape: `Lines` = an avatar circle + several rows, `Block` = one solid rounded rectangle, `Circle` = a perfect circle. Affects measure. Identifier `ShapeProperty`. |
| Lines | int | 3 | Number of rows under the `Lines` shape, clamped between 1 and `MaxLines` (64). Identifier `LinesProperty`. |
| RowHeight | double | 14 | Thickness of each row (DIP): NaN falls back to 14, clamped between 4 and `MaxLength` (512). Identifier `RowHeightProperty`. |
| RowGap | double | 10 | Gap between rows, which doubles as the horizontal gap between the avatar and the text column (the horizontal gap falls back to 4 when this is 0): NaN falls back to 10, clamped between 0 and 512. Identifier `RowGapProperty`. |
| CornerRadius | double | 4 | Corner radius of the rows and the block: NaN falls back to 4, clamped between 0 and 512; while drawing rows it is additionally capped at half the row height. Identifier `CornerRadiusProperty`. |
| ShowAvatar | bool | true | Whether to draw the left-side avatar circle under the `Lines` shape (turning it off lets the text column span the full width). Identifier `ShowAvatarProperty`. |
| AvatarSize | double | 40 | Avatar circle diameter: NaN falls back to 40, clamped between 8 and 512; shrunk further to the control's actual height at draw time. Identifier `AvatarSizeProperty`. |
| Animate | bool | true | Whether to sweep the highlight; when off only a static grey block remains. Constructed as false from the start when the system "show animations" setting (`SystemParameters.ClientAreaAnimation`) is off. Identifier `AnimateProperty`. |
| ShimmerPhase | double | 0 (read-only) | Current highlight position (0 outside the left edge, 1 outside the right), driven by an internal `DoubleAnimation` for custom drawing to read. Registered with plain `Register` plus a read-only CLR wrapper: a read-only dependency property carries the `IsAnimationProhibited` flag, so `BeginAnimation` would throw "not dynamic" outright. Identifier `ShimmerPhaseProperty`. |

Enum `FluentSkeletonShape`: `Lines` / `Block` / `Circle`. Public constants: `ShimmerSeconds` = 1.6 (one sweep's duration, in seconds), `MaxLines` = 64, `MaxLength` = 512. The default property is `Shape`.

### Examples

```xml
<!-- A list item that has not arrived yet: avatar + three rows -->
<ui:FluentSkeleton Width="260" Height="64" Shape="Lines" Lines="3" />

<!-- A card -->
<ui:FluentSkeleton Margin="12" Height="140" Shape="Block" CornerRadius="8" />

<!-- An avatar slot, static -->
<ui:FluentSkeleton Width="40" Height="40" Shape="Circle" Animate="False" />
```

```csharp
var rows = new FluentSkeleton
{
    Shape = FluentSkeletonShape.Lines,
    Lines = 4,
    RowHeight = 12,
    RowGap = 8,
    ShowAvatar = true,
    AvatarSize = 36
};
panel.Children.Add(rows);

rows.Visibility = Visibility.Collapsed;   // Data arrived: collapse, and the animation stops with it
```

### Notes

- Suggested sizes when unconstrained: `Lines` takes 240 wide × the rows' natural stacked height (whichever is larger against the avatar diameter), `Block` and `Circle` take 120×120; when the parent supplies finite constraints it draws to the constraint directly, as the control only requests its natural size.
- The `Lines` rows are vertically centered as a group, and the last row shrinks to 2/3 of the text track width (when there is more than one row), reading like a paragraph left unfinished. `Circle` takes the shorter of width and height as its diameter and centers itself in the control, so a non-square container yields an inscribed circle rather than an ellipse.
- The placeholder fill takes `SubtleFillTertiaryBrush`, the disabled state `SubtleFillDisabledBrush`. Note that under the light palette `SubtleFillTertiary` is `#06000000` (alpha of only 6), fainter than most dividers in the theme: for pixel-level checks the threshold must be derived from that color's own alpha, since a generic "alpha > 8 counts as ink" will always count 0.
- The highlight band is tinted with `TextFillSecondary`, with the peak alpha capped at 90, and the brush's `BrushMappingMode.Absolute` makes several placeholders on screen share the same wave crest (it looks like one skeleton being swept, not each blinking on its own); the animation runs with `RepeatBehavior.Forever`, 1.6 s per pass.
- The animation runs only while all three conditions hold (`Animate` + `IsVisible` + `IsLoaded`); `Unloaded` stops the clock immediately and resets the phase, and `IsVisibleChanged` re-syncs it, so collapsing / expanding alone controls it — no manual start and stop needed.
- The static constructor overrides the `Focusable` metadata to false, so it never takes a Tab stop; the theme-change subscription lives on `Loaded` / `Unloaded` and is unsubscribed promptly, never accumulating in the background.
- Division of labour with `FluentLoadingScreen`: the skeleton suits local regions where "the content shape is known and only the data is pending"; for whole-page blocking waits keep using the overlay or a progress ring.
