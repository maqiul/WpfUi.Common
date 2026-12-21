# Controls · Date, time and color

> Language: English | [简体中文](../controls-datetime.md) <!--lang-->

This chapter covers the nine date / time / color related controls in WpfUi.Common: `FluentCalendar`, `FluentCalendarDatePicker`, `FluentDatePicker`, `FluentTimePicker`, `FluentDateTimePicker`, `FluentCalendarWithClock`, `FluentColorPicker`, `FluentClock`, `FluentFlipClock`. All live in the namespace `WpfUi.Common.Controls` and the XAML prefix is always `xmlns:ui="http://schemas.wpfui-common/2026/xaml"` (equivalent to `clr-namespace:WpfUi.Common.Controls;assembly=WpfUi.Common`).

Adoption only requires merging two dictionaries in `App.xaml` (`ControlsDictionary` already contains `Themes/Controls/FluentInput.xaml`, `FluentClock.xaml`, `FluentCalendarClock.xaml`, `FluentColor.xaml`):

```xml
<ui:ThemesDictionary Theme="Light" />
<ui:ControlsDictionary />
```

Name mapping (the blueprint is the identically named WinformUi control):

| Control in this library | Blueprint control | Form |
| --- | --- | --- |
| FluentCalendar | FluentCalendar | Inline calendar panel (Day / Month / Year views) |
| FluentCalendarDatePicker | FluentCalendarDatePicker | Shell + pop-up month calendar |
| FluentDatePicker | FluentDatePicker | Day / month / year segments + pop-up candidates |
| FluentTimePicker | FluentTimePicker | Shell + pop-up hour / minute columns |
| FluentDateTimePicker | No counterpart control | Shell + pop-up month calendar with hour / minute (optional second) columns; added by this library |
| FluentCalendarWithClock | FluentCalendarWithClock | Month calendar + dial + hour/minute fields in one |
| FluentColorPicker | FluentColorPicker | Color spectrum + lightness slider + Hex input |
| FluentClock | FluentClock | Analog dial (display control) |
| FluentFlipClock | FluentFlipClock | Flip cards (display control) |

The four pick-on-click controls `FluentCalendarDatePicker`, `FluentDatePicker`, `FluentTimePicker` and `FluentDateTimePicker` all derive from the abstract base class `FluentPickerBase` (inheritance chain `FluentPickerBase` → `System.Windows.Controls.Control`); shell drawing, mouse/keyboard expansion and popup hosting all live in the base class and are documented in the final section "FluentPickerBase common behavior", so each control entry lists only the properties and events it adds. All nine controls take their colors from the theme palette and repaint immediately after `ApplicationThemeManager.Apply(...)` switches between the light and dark theme.

## FluentCalendar

A custom-drawn month calendar: month title + previous/next buttons + weekday row + a 6×7 grid of day cells, matching the blueprint `FluentCalendar`. It does not wrap WPF's own `System.Windows.Controls.Calendar`; it is a pure `OnRender`-drawn read-only display plus point-to-select control. The title is clickable and cycles through **Day → Year → Month → Day**, which is how a far-future year stays reachable.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| DisplayMonth | DateTime | `DateTime.Today` (normalized to the first day of the month by `CoerceMonth`) | The month currently displayed. Assigning any date collapses to the first of that month; a change raises `DisplayMonthChanged`. Identifier `DisplayMonthProperty`. |
| SelectedDate | DateTime? | null | The selected date; null means nothing is selected. Assigning a non-null value flips `DisplayMonth` to that date's month and raises `DateSelected`. Identifier `SelectedDateProperty`. |
| View | FluentCalendarView | `FluentCalendarView.Day` | Which grid is shown: day, month or year. Clicking the header title cycles Day → Year → Month → Day, and code may assign it directly; switching only clears the hover state and leaves `SelectedDate` alone. Identifier `ViewProperty`. |
| FirstDayOfWeek | DayOfWeek? | null | First day of the week. When null, `CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek` is used; the weekday row is ordered accordingly. Identifier `FirstDayOfWeekProperty`. |

### Enums

| Enum | Members |
| --- | --- |
| FluentCalendarView | `Day` (6×7 day grid, single arrows page one month), `Month` (4×3 month grid, single arrows page one year), `Year` (4×3 year grid, 12 years per page, single arrows page one screen). Structurally the same three modes as WPF's `Calendar.CalendarMode` and WinUI's `CalendarViewMode`. |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| DateSelected | `EventHandler` | Raised after `SelectedDate` changes (clicking a day cell in Day view, clicking an overflow day from another month, or assignment in code all count). Picking a year or a month only switches views and does not raise it. |
| DisplayMonthChanged | `EventHandler` | Raised after `DisplayMonth` changes (page buttons, the `GoTo*` methods, assignment in code, or a month flip caused by selecting a date in another month). |

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| GoToPreviousMonth | `public void GoToPreviousMonth()` | Pages one month back. |
| GoToNextMonth | `public void GoToNextMonth()` | Pages one month forward. |
| GoToPreviousYear | `public void GoToPreviousYear()` | Pages one year back, month untouched; this is exactly what the `«` double arrow in the Day-view header does. |
| GoToNextYear | `public void GoToNextYear()` | Pages one year forward, month untouched. |
| GoToToday | `public void GoToToday()` | Returns to the month containing today and resets the view to Day (`SelectedDate` is unchanged). |

### Examples

```xml
<ui:FluentCalendar SelectedDate="2026-12-10" FirstDayOfWeek="Monday" />
```

```csharp
using System;
using WpfUi.Common.Controls;

FluentCalendar calendar = new FluentCalendar();
calendar.SelectedDate = new DateTime(2026, 12, 10);
calendar.DateSelected += OnCalendarDateSelected;
calendar.DisplayMonthChanged += OnCalendarDisplayMonthChanged;

private void OnCalendarDateSelected(object sender, EventArgs e)
{
    FluentCalendar source = (FluentCalendar)sender;
    DateTime? picked = source.SelectedDate;
    if (picked.HasValue)
    {
        Console.WriteLine(picked.Value.ToString("d"));
    }
}

private void OnCalendarDisplayMonthChanged(object sender, EventArgs e)
{
    FluentCalendar source = (FluentCalendar)sender;
    Console.WriteLine(source.DisplayMonth.ToString("Y"));
}
```

### Notes

- With an infinite constraint from the parent the desired size is 280×276; `Focusable = false` and `IsTabStop = false`, so the control stays out of the Tab focus cycle.
- The background fills with `AcrylicBackgroundFillDefaultBrush`; today is drawn as a solid circle in `SystemAccentColorPrimary`, the selection as a rounded block in the same color, and both use `TextOnAccentPrimaryBrush` for their text; dates outside the current month use `TextFillDisabledBrush` and clicking one selects that day and pages to its month.
- The weekday row uses the current culture's `ShortestDayNames`; the month title uses the current culture's "Y" format. The Year view titles the page range (e.g. `2016 - 2027`) and the Month view titles the year; month names come from the current culture's `AbbreviatedMonthNames`.
- Cell width/height are capped at 44×40 DIP; a wider container only centers the grid instead of stretching the cells into giant blocks.
- All three views share one canvas: Day is 6×7, Year and Month are 4×3, and the compact views still reserve the weekday row so the grid does not move up when the view changes — the pointer never slides from a cell into the header.
- Header hit zones depend on the view: Day offers `«` (previous year) `‹` (previous month) `›` (next month) `»` (next year) plus the title, while Month and Year keep only `‹` `›` plus the title. Steps are ±1 month in Day, ±1 year in Month, ±12 years in Year. A Year page starts on a multiple of 12, so paging neither repeats nor skips a year.
- Today / this month / this year reuse the same accent painting: a circle in Day view, likewise in the compact views, with the selection taking priority over today. Cells whose year would fall outside `DateTime.MinValue` / `MaxValue` are neither drawn nor hit-tested.
- The blueprint `FluentCalendar` only has the Day view (and only that one pair of month arrows); the three views are a deliberate addition in this library for far-future dates, in the same family as the top-right `FluentToast` stacking. Without them, going from 2026 to 2130 meant 104 arrow presses; now it is: click the title, page 9 times, click 2130, click the month, click the day.
- Because the Year and Month views never raise `DateSelected`, the three hosts (`FluentCalendarDatePicker`, `FluentDateTimePicker`, `FluentCalendarWithClock`) keep their existing semantics: the dropdown closes or writes back only once a day is picked, and stays open while a year or month is chosen.

## FluentCalendarDatePicker

Date picker (matching the blueprint `FluentCalendarDatePicker`): a custom-drawn rounded shell plus a calendar glyph on the right; clicking opens a full `FluentCalendar` in the popup below, and a selection writes the value back and closes it. Derives from `FluentPickerBase`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedDate | DateTime? | null | The selected date; `PlaceholderText` is shown when null. Assignment in code also raises `DateSelected`. Identifier `SelectedDateProperty`. |
| PlaceholderText | string | `UiText.Get("PickDate")`: literal Chinese `"选择日期"`, `"Pick a date"` otherwise | Placeholder shown while nothing is selected, drawn with `TextPlaceholderBrush`. Identifier `PlaceholderTextProperty`. The default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md). |
| DateFormat | string | `"d"` | Display format for the selected date (.NET custom/standard format string), rendered with the current culture; falls back to `"d"` when null. Identifier `DateFormatProperty`. |
| IsDropDownOpen | bool | false | Read-only, inherited from `FluentPickerBase`; whether the popup is open. |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| DateSelected | `EventHandler` | Raised after `SelectedDate` changes, including picks inside the popup and assignment in code. |

### Examples

```xml
<ui:FluentCalendarDatePicker Width="220" PlaceholderText="Pick a date" DateFormat="yyyy-MM-dd" />
```

```csharp
using System;
using WpfUi.Common.Controls;

FluentCalendarDatePicker picker = new FluentCalendarDatePicker();
picker.Width = 220;
picker.PlaceholderText = "Pick a date";
picker.DateSelected += OnPickerDateSelected;

private void OnPickerDateSelected(object sender, EventArgs e)
{
    FluentCalendarDatePicker source = (FluentCalendarDatePicker)sender;
    DateTime? selected = source.SelectedDate;
    if (selected.HasValue)
    {
        Console.WriteLine(selected.Value.ToString("D"));
    }
}
```

### Notes

- Size is 200×32 without constraints (`PreferredShellWidth` / `PreferredShellHeight` come from the base class).
- The popup content is a `FluentCalendar`; the current `SelectedDate` is passed in when it opens (a fresh instance each time, so the view starts at `Day`). Only a Day-view cell click writes the value straight back and calls `CloseDropDown()` — clicking the title, a year or a month inside the popup only switches views and leaves it open.
- The popup width follows the content size (`GetDropDownWidth()` returns NaN); it does not match the shell width.

## FluentDatePicker

Segmented date picker (matching the blueprint `FluentDatePicker`, i.e. the WinUI DatePicker): the shell shows three side-by-side segments "day / month / year" separated by divider lines, and clicking a segment pops the corresponding candidate list below that segment. Derives from `FluentPickerBase`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedDate | DateTime | `DateTime.Today` (the constructor writes the current day again explicitly) | The selected date; a change raises `DateSelected`. Identifier `SelectedDateProperty`. |
| YearSpan | int | 50 | Up/down span of the year candidates, which are "the currently selected year ± YearSpan"; negative values are treated as 0. Identifier `YearSpanProperty`. |
| IsDropDownOpen | bool | false | Read-only, inherited from `FluentPickerBase`. |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| DateSelected | `EventHandler` | Raised when the date changes because a candidate list picked a new value or code assigned a new one. |

### Examples

```xml
<ui:FluentDatePicker SelectedDate="2026-12-10" YearSpan="20" />
```

```csharp
using System;
using WpfUi.Common.Controls;

FluentDatePicker datePicker = new FluentDatePicker();
datePicker.SelectedDate = new DateTime(2026, 11, 1);
datePicker.YearSpan = 100;
datePicker.DateSelected += OnDatePickerDateSelected;

private void OnDatePickerDateSelected(object sender, EventArgs e)
{
    FluentDatePicker source = (FluentDatePicker)sender;
    Console.WriteLine(source.SelectedDate.ToString("d"));
}
```

### Notes

- Size is 260×32 without constraints, matching the blueprint.
- Candidate sources: day = `DateTime.DaysInMonth` for the current month; month = the current culture's `DateTimeFormat.MonthNames`; year = `SelectedDate.Year ± YearSpan`.
- Changing month or year clamps the day to the target month's day count (January 31 switched to February becomes the 28th/29th), so an invalid date never appears.
- The popup aligns to the currently expanded segment (`DropDownHorizontalOffset` = that segment's left edge); its width is that segment's width, height ≤ 320, item height 34.
- Clicking another segment while the popup is open switches segments and reopens it; clicking the same segment or a gap closes it. Opening from the keyboard lands on the "day" segment by default.

## FluentTimePicker

Time picker (matching the blueprint `FluentTimePicker`): the shell shows `HH:mm` plus a clock glyph on the right, and clicking pops two candidate columns "hour / minute" with a confirm (`Checkmark24`) and a cancel (`Dismiss24`) button at the bottom. Derives from `FluentPickerBase`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedTime | TimeSpan | `DateTime.Now.TimeOfDay` at construction | The selected time, using only the hour and minute; a change raises `TimeSelected`. Identifier `SelectedTimeProperty`. |
| IsDropDownOpen | bool | false | Read-only, inherited from `FluentPickerBase`. |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| TimeSelected | `EventHandler` | Raised after `SelectedTime` changes: committing with the confirm button or assigning in code triggers it, clicking cancel or closing the popup directly does not. |

### Examples

```xml
<ui:FluentTimePicker Width="160" SelectedTime="09:30:00" />
```

```csharp
using System;
using System.Globalization;
using WpfUi.Common.Controls;

FluentTimePicker timePicker = new FluentTimePicker();
timePicker.Width = 160;
timePicker.SelectedTime = new TimeSpan(9, 30, 0);
timePicker.TimeSelected += OnTimePickerTimeSelected;

private void OnTimePickerTimeSelected(object sender, EventArgs e)
{
    FluentTimePicker source = (FluentTimePicker)sender;
    TimeSpan time = source.SelectedTime;
    Console.WriteLine(string.Format(CultureInfo.CurrentCulture, "{0:00}:{1:00}", time.Hours, time.Minutes));
}
```

### Notes

- Size is 160×32 without constraints (`PreferredShellWidth` is overridden to 160).
- The two columns are 80 DIP each, column gap 4, list height 260; the popup is 164 wide and does not follow the shell width. The hour column runs `00`–`23` and the minute column `00`–`59`, both 24-hour.
- As in the blueprint: the two columns only stage a value, and `SelectedTime` is written back when confirm is clicked; seconds are always reset to zero. Clicking cancel changes nothing.
- Display text is formatted with the current culture using `{0:00}:{1:00}`.

## FluentDateTimePicker

Date and time picker (the blueprint `WinformUi` has no counterpart control; this one is added by this library): the shell shows `2026-12-17 09:30`, and clicking pops out a "month calendar + hour / minute (optional second) columns" panel with a confirm and a cancel button at the bottom. Derives from `FluentPickerBase` and belongs, like `FluentTimePicker`, to the "the popup only stages a value, confirm writes it back" family; the shell is self-drawn by the base class `OnRender`, so the theme dictionaries hold no style for it.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedDateTime | DateTime? | null | The selected date and time; null means nothing is selected and the shell shows `PlaceholderText`. On write the value is converged by `MinDate` / `MaxDate`, and a change raises `DateTimeSelected`. Identifier `SelectedDateTimeProperty`. |
| PlaceholderText | string | `UiText.Get("PickDateTime")`: literal Chinese `"选择日期时间"`, `"Pick a date and time"` otherwise | Placeholder shown while nothing is selected, drawn with `TextPlaceholderBrush`. Identifier `PlaceholderTextProperty`. The default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md). |
| DateFormat | string | `"g"` | Display format for the selected value (.NET standard / custom format string; `g` is the current culture's "short date + short time"), rendered with the current culture; falls back to `"g"` when null. Identifier `DateFormatProperty`. |
| MinDate | DateTime? | null | Earliest selectable date and time; null means no lower bound. A change folds an out-of-range selection back inside the bounds. Identifier `MinDateProperty`. |
| MaxDate | DateTime? | null | Latest selectable date and time; null means no upper bound. When written together with `MinDate` in reversed order, values converge to the upper bound. Identifier `MaxDateProperty`. |
| ShowSeconds | bool | false | Whether the popup gets an extra seconds column; when off, the seconds written back on confirm are always reset to zero. Identifier `ShowSecondsProperty`. |
| MinuteIncrement | int | 1 | Step of the minute column (e.g. 15 offers only `00 / 15 / 30 / 45`), clamped to 1–60. Identifier `MinuteIncrementProperty`. |
| ConfirmText | string | `UiText.Confirm`: literal Chinese `"确定"`, `"OK"` otherwise | Confirm button text, written into the button content when the popup opens. The default resolves through the host UI culture. Identifier `ConfirmTextProperty`. |
| CancelText | string | `UiText.Cancel`: literal Chinese `"取消"`, `"Cancel"` otherwise | Cancel button text. The default also resolves through the host UI culture. Identifier `CancelTextProperty`. |
| IsDropDownOpen | bool | false | Read-only, inherited from `FluentPickerBase`; whether the popup is open. |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| DateTimeSelected | `EventHandler` | Raised after `SelectedDateTime` changes: committing with the confirm button, assignment in code and `Clear()` all count; clicking cancel, pressing Esc or clicking outside the popup does not. Also fires when an out-of-range value is folded back inside the bounds (the event is raised on the post-fold assignment chain). |

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| Clear | `public void Clear()` | Collapses the popup, nulls the selected value and returns to the placeholder text; does nothing (and raises no event) when nothing was selected. |

### Examples

```xml
<ui:FluentDateTimePicker Width="240"
                         MinDate="2026-01-01"
                         MaxDate="2026-12-31"
                         MinuteIncrement="15"
                         ShowSeconds="False" />

<ui:FluentDateTimePicker DateFormat="yyyy-MM-dd HH:mm" PlaceholderText="Arrival time" />
```

```csharp
FluentDateTimePicker picker = new FluentDateTimePicker();
picker.Width = 240;
picker.MinuteIncrement = 15;
picker.MinDate = new DateTime(2026, 1, 1);
picker.MaxDate = new DateTime(2026, 12, 31, 18, 0, 0);
picker.DateTimeSelected += OnDateTimePicked;

picker.SelectedDateTime = new DateTime(2026, 12, 17, 9, 30, 0);   // Assigning in code raises the event too
picker.Clear();                                                    // Back to the placeholder text

private void OnDateTimePicked(object sender, EventArgs e)
{
    FluentDateTimePicker source = (FluentDateTimePicker)sender;
    DateTime? picked = source.SelectedDateTime;
    if (picked.HasValue)
    {
        Console.WriteLine(picked.Value.ToString("g"));
    }
}
```

### Notes

- Size is 240×32 without constraints (`PreferredShellWidth` is overridden to 240 and the height takes the base class's `FluentMetrics.ControlHeight`).
- The popup width follows the content size (`GetDropDownWidth()` returns NaN); it does not match the shell width: the left column is a 280-wide `FluentCalendar`, the right column holds the hour / minute (optional second) lists with each column 56 wide and 236 tall and a 4 column gap; the two buttons at the bottom are 78×30 each, 8 apart from each other and 8 from the content area.
- The right-hand glyph is `SymbolRegular.CalendarClock24` (16 DIP, `TextFillSecondaryBrush`); text is indented 12 from the left and gives up 28 on the right for the glyph, with an ellipsis when it overflows.
- As with `FluentTimePicker`: everything inside the popup only stages a value. `SelectedDateTime` is written back when "Confirm" is clicked; clicking cancel, pressing Esc or clicking outside the popup leave the selection untouched. On close the popup part references are dropped (`OnDropDownClosed`) and the next open rebuilds from the latest value.
- Before opening, the staged values are aligned to the current selection (`DateTime.Now` when nothing is selected) and to the minute step, then converged by `MinDate` / `MaxDate`. Picking a day in the month calendar or changing hour / minute / second inside the popup immediately synchronizes the other columns (an internal `_syncing` flag blocks the feedback loop), and any clamped part is visible right away.
- Interval convergence happens in two steps: first the "day" moves (an out-of-range date is replaced by the boundary day with the original time-of-day kept, and anything past `DateTime.MaxValue` is pressed onto it), then the overall time-of-day is clamped; a current minute that falls between two `MinuteIncrement` ticks takes the lower bound of the next tick. The hour column is fixed `00`–`23` (24-hour) and the seconds column `00`–`59`, with digits zero-padded to two places in the current culture.
- Keyboard: `Space` / `Enter` / `F4` open the popup and `Esc` closes it (inherited from the base class); with the popup closed and a value selected, `Delete` or `Backspace` clears it directly.
- Division of labor with `FluentCalendarWithClock`: that one is an all-in-one panel expanded in the UI (month calendar + dial + hour/minute fields, suited to an editing area), while this one is a single input line suited to compactly collecting a date and time in a form; neither depends on `System.Windows.Controls.DatePicker`.

## FluentCalendarWithClock

Combined date and time picker (matching the blueprint `FluentCalendarWithClock`): a full `FluentCalendar` on the left, and a right column with a `FluentClock` dial, hour/minute stepper fields and optional confirm/cancel buttons. Templated control (`DefaultStyleKey` points at its own type, style in `Themes/Controls/FluentCalendarClock.xaml`); it does not derive from `FluentPickerBase` and has no popup.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedDateTime | DateTime | `DateTime.Today` (written in the constructor) | The selected date and time. On write, `MinDate` / `MaxDate` clamp the date part only and the time part is kept as-is; a change raises `SelectedDateTimeChanged`. The dependency property is registered with `RegisterReadOnly` (`SelectedDateTimePropertyKey` / `SelectedDateTimeProperty`); code assigns through the CLR property, while XAML and bindings use it as one-way output. |
| MinDate | DateTime | 1900-01-01 | Earliest selectable day; a change folds an out-of-range selection back inside the bounds and raises one extra change notification. Identifier `MinDateProperty`. |
| MaxDate | DateTime | 2100-12-31 | Latest selectable day; same semantics as `MinDate`. Identifier `MaxDateProperty`. |
| ShowClock | bool | true | Whether the right column (dial + hour/minute fields) is shown; turning it off leaves only the month calendar and the column gap also collapses to 0. |
| ShowConfirmButtons | bool | true | Whether the confirm / cancel button row is shown. |
| SelectTimeOnConfirm | bool | true | Whether the dial hands point at the selected time. true → the inner `FluentClock.UseSystemTime = false`; false → the dial falls back to the system clock, display only, with no write-back to `SelectedDateTime`. |
| ConfirmText | string | `UiText.Confirm`: literal Chinese `"确定"`, `"OK"` otherwise | Confirm button text, written into the template part `PART_Confirm`. The default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md). |
| CancelText | string | `UiText.Cancel`: literal Chinese `"取消"`, `"Cancel"` otherwise | Cancel button text, written into the template part `PART_Cancel`. Same culture-resolved default. |
| ActiveField | int | 0 | The currently highlighted field: 0 none, 1 hour, 2 minute (the blueprint's `_activeField`). Clicking a field, clicking an arrow or using the mouse wheel all set it, and style triggers draw the accent-colored border from it. |
| VisibleMonth | DateTime | `DateTime.Today` (the constructor writes the first day of the current month) | Read-only dependency property (`VisibleMonthPropertyKey`), the month currently displayed; hidden from the property grid. |
| HourText | string | `"00"` | Read-only, the zero-padded two-digit display text of the hour field (invariant culture). |
| MinuteText | string | `"00"` | Read-only, the zero-padded two-digit display text of the minute field (invariant culture). |

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectedDateTimeChanged | `EventHandler` | Raised after the selected date or time changes (also the default event; `DefaultEvent` points here). |
| Confirmed | `EventHandler` | Raised when the confirm button is pressed or Enter is pressed. |
| Cancelled | `EventHandler` | Raised when the cancel button is pressed. |

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| PreviousMonth | `public void PreviousMonth()` | Pages one month back; does nothing when the whole target month falls outside MinDate / MaxDate. |
| NextMonth | `public void NextMonth()` | Pages one month forward; same clamping rules. |
| SelectToday | `public void SelectToday()` | Jumps to today and keeps the current time part. |
| AddHours | `public void AddHours(int hours)` | Adds or subtracts hours, moving the selected day along when the change crosses midnight (returns immediately for a zero increment). |
| AddMinutes | `public void AddMinutes(int minutes)` | Adds or subtracts minutes, carrying into hours and then days as needed. |
| OnApplyTemplate | `public override void OnApplyTemplate()` | Retrieves the template parts and wires their events; custom templates must keep it being called. |

Template part constants (all `public const string`): `PartCalendar` = `PART_Calendar`, `PartClock` = `PART_Clock`, `PartHourField` = `PART_HourField`, `PartMinuteField` = `PART_MinuteField`, `PartHourUp` / `PartHourDown` / `PartMinuteUp` / `PartMinuteDown`, `PartConfirm` = `PART_Confirm`, `PartCancel` = `PART_Cancel`. Size constants: `PreferredWidth` = 460, `PreferredHeight` = 320, `PreferredMinimumSize` = 320×240 (the constructor also writes `MinWidth` / `MinHeight`).

### Examples

```xml
<ui:FluentCalendarWithClock MinDate="2026-01-01" MaxDate="2026-12-31" ShowConfirmButtons="True" />
```

```csharp
using System;
using WpfUi.Common.Controls;

FluentCalendarWithClock panel = new FluentCalendarWithClock();
panel.MinDate = new DateTime(2026, 1, 1);
panel.MaxDate = new DateTime(2026, 12, 31);
panel.SelectedDateTime = new DateTime(2026, 12, 10, 9, 30, 0);
panel.SelectedDateTimeChanged += OnPanelChanged;
panel.Confirmed += OnPanelConfirmed;
panel.Cancelled += OnPanelCancelled;

private void OnPanelChanged(object sender, EventArgs e)
{
    FluentCalendarWithClock source = (FluentCalendarWithClock)sender;
    Console.WriteLine(source.SelectedDateTime.ToString("G"));
    Console.WriteLine(source.HourText + ":" + source.MinuteText);
}

private void OnPanelConfirmed(object sender, EventArgs e)
{
    FluentCalendarWithClock source = (FluentCalendarWithClock)sender;
    Console.WriteLine("confirmed: " + source.SelectedDateTime.ToString("G"));
}

private void OnPanelCancelled(object sender, EventArgs e)
{
    Console.WriteLine("cancelled");
}
```

### Notes

- Keyboard: Left / Right = page the month, Up / Down = step the hour or minute of the current `ActiveField`, Enter = raise `Confirmed`. `Focusable = true` but `IsTabStop = false`, so it takes no Tab slot; clicking the calendar or a field makes the control grab focus manually.
- Internally `SyncParts()` pushes the calendar's selected day and visible month, the dial's visibility switch and time, and the button texts into the template parts, using the `_syncing` flag to block feedback loops.
- The blueprint greys out day cells outside the range; this library's `FluentCalendar` has no minimum/maximum day concept, so out-of-range days remain clickable and this control converges the value to the boundary afterwards. For strict click blocking, combine `MinDate` / `MaxDate` with your own limits on the visible month.
- The disabled state drops the whole block to 50% opacity through a style trigger.

## FluentColorPicker

Color picker (matching the blueprint `FluentColorPicker`): a hue × saturation spectrum, a lightness slider, a Hex input box and a preview swatch, driven by mouse dragging plus keyboard fine-tuning. Templated control (style in `Themes/Controls/FluentColor.xaml`), with no popup, no preset palette and no "recent colors" (the blueprint has none either).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Color | System.Windows.Media.Color | `#FFFF0000` (that is 255,0,0) | The current color, two-way binding by default (`BindsTwoWayByDefault`). The alpha of an incoming color is preserved; dragging the spectrum or the lightness slider changes only RGB. A change writes the three HSV values back and raises `ColorChanged`. Identifier `ColorProperty`. |
| Hue | double | 0 | Hue 0..360, two-way binding by default; assignment wraps back into range by modulo. Kept in two-way sync with `Color`. Identifier `HueProperty`. |
| Saturation | double | 1 | Saturation 0..1, two-way binding by default, clamped automatically when out of range. Identifier `SaturationProperty`. |
| Value | double | 1 | Lightness 0..1, two-way binding by default, clamped automatically when out of range. Identifier `ValueProperty`. |

The control inherits `Control`'s `Background`: when non-empty it paints a rounded layer using `ControlCornerRadius` (4 DIP); the default style sets no background, so set a theme brush token yourself when a card background is wanted.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| ColorChanged | `EventHandler` | Raised once any path settles `Color` or the three HSV values (dragging, keyboard, Hex commit, assignment in code all count). |

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| HsvToRgb | `public static Color HsvToRgb(double hue, double saturation, double value)` | HSV → opaque RGB; the hue wraps into 0..360 by modulo and saturation/lightness are clamped to 0..1. |
| RgbToHsv | `public static void RgbToHsv(Color color, out double hue, out double saturation, out double value)` | RGB → HSV; alpha takes no part in the conversion. |
| TryParseHex | `public static bool TryParseHex(string text, out Color color)` | Parses Hex text (the `#` may be omitted, six digits required) and returns false on failure. |
| OnApplyTemplate | `public override void OnApplyTemplate()` | Takes over `PART_HexBox` (a `FluentTextBox`), sets `MaxLength = 7` and subscribes to Enter/loss-of-focus commits. |

Protected members (readable when customizing the style or deriving): the three hit rectangles `SpectrumRect` / `ValueRect` / `SwatchRect`, `DragMode` (0 idle, 1 spectrum, 2 lightness slider), the constants `DragNone` / `DragSpectrum` / `DragValue`, plus an overridable `OnColorChanged(EventArgs)`. Public constants: `PreferredWidth` = 260, `PreferredHeight` = 264, `PartHexBox` = `PART_HexBox`.

### Examples

```xml
<ui:FluentColorPicker Color="#0099BC" />
```

```csharp
using System;
using System.Windows.Media;
using WpfUi.Common.Controls;

FluentColorPicker picker = new FluentColorPicker();
picker.ColorChanged += OnPickerColorChanged;

private void OnPickerColorChanged(object sender, EventArgs e)
{
    FluentColorPicker source = (FluentColorPicker)sender;
    Color current = source.Color;
    Console.WriteLine(current.ToString());
    Console.WriteLine(source.Hue.ToString() + " / " + source.Saturation.ToString() + " / " + source.Value.ToString());
}

// The other direction: build a color from HSV and write it back
Color mixed = FluentColorPicker.HsvToRgb(210.0, 0.85, 0.74);
picker.Color = mixed;
```

### Notes

- Desired size without constraints is 260×264; the style sets `MinWidth` / `MinHeight` = 160 so the bottom 104 (lightness slider + spectrum + Hex input) is never squeezed out.
- Geometry values match the blueprint: 8 on all four sides, 104 reserved at the bottom, lightness slider 16 high and 88 from the bottom, preview swatch 32×32 at 56 from the bottom; the spectrum is built from 64 columns of a vertical "white → the column's pure color" gradient (relative coordinates, so a size change needs no recomputation).
- The Hex input commits only on loss of focus and Enter; invalid text (length not six digits) falls back to the current color without throwing. A committed write is still six digits as `#RRGGBB`, and the original alpha is preserved.
- Keyboard fine-tuning: Left / Right adjust hue (step 1, 10 with Shift held), Up / Down adjust saturation, PageUp / PageDown adjust lightness (step 0.01, 0.05 with Shift), Home / End set lightness to 0 / 1.
- The spectrum pointer is a double ring, light inside (`TextFillInverseBrush`) and dark outside (`TextFillPrimaryBrush`), so it is visible on any color; the disabled state only swaps the lightness slider thumb to `ControlFillDisabledBrush`, leaving the other elements' colors unchanged.

## FluentClock

Analog dial clock (matching the blueprint `FluentClock`): an accent-colored outer ring, 60 tick marks, the four 12/3/6/9 numerals, hour/minute/second hands and an optional digital line. A display control rather than an input control; it responds to neither mouse nor keyboard. For user time selection use `FluentTimePicker` or `FluentCalendarWithClock`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Time | DateTime | `DateTime.Now` at construction | The time the hands point at. An external assignment also sets `UseSystemTime` to false (detaching from the system clock); values written by the timer itself do not count as an assignment; a change raises `TimeChanged`. Identifier `TimeProperty`. |
| UseSystemTime | bool | true | Whether to follow `DateTime.Now`; setting it true aligns to the current system time immediately and restarts the ticker at the intervals described below. |
| ShowSeconds | bool | true | Whether the second hand (accent-colored) is drawn; turning it off returns the tick interval to 1000ms. |
| SweepSeconds | bool | false | Whether the second hand sweeps smoothly or jumps once per second; when true and `ShowSeconds` is true the interval drops to 60ms and drawing uses the millisecond part. |
| ShowNumerals | bool | true | Whether the numerals 12, 3, 6, 9 are drawn inside the ring. |
| ShowDigital | bool | true | Whether an extra digital time line is drawn below the dial; when enabled 28 DIP are reserved at the bottom (affects measurement). |
| Is24Hour | bool | true | Format of the digital line: true gives `HH:mm:ss` / `HH:mm`, false gives `hh:mm:ss tt` / `hh:mm tt`; hand angles are unaffected. |
| RingThickness | double | 3.0 | Thickness of the accent-colored outer ring (DIP); negative values clamp to 0, and 0 draws no ring. |

Public constants: `SystemTickMilliseconds` = 1000, `SweepTickMilliseconds` = 60, `PreferredWidth` = 180, `PreferredHeight` = 200, `DigitalReserved` = 28, `MinimumDiameter` = 40.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| TimeChanged | `EventHandler` | Raised when the displayed time advances one step or is judged to have been assigned (`DefaultEvent`). |

### Examples

```xml
<ui:FluentClock Width="200" Height="220" ShowDigital="False" RingThickness="0" />
```

```csharp
using System;
using WpfUi.Common.Controls;

FluentClock clock = new FluentClock();
clock.Width = 200;
clock.Height = 220;
clock.TimeChanged += OnClockTimeChanged;

// Take over the time source: assigning detaches from the system clock, which suits countdowns and demos
clock.Time = new DateTime(2026, 12, 10, 15, 4, 30);

// Resume following the system clock and switch to a sweeping second hand
clock.UseSystemTime = true;
clock.SweepSeconds = true;

private void OnClockTimeChanged(object sender, EventArgs e)
{
    FluentClock source = (FluentClock)sender;
    Console.WriteLine(source.Time.ToString("T"));
}
```

### Notes

- The blueprint's WinForms `Timer` becomes a `DispatcherTimer`; `Focusable = false`, so there is no Tab focus.
- The ticker runs only when all four conditions hold: `UseSystemTime` is true + loaded + visible + enabled; `Unloaded` stops the timer and unsubscribes from the theme event.
- The dial is square (diameter = the shorter available side, floor 40 DIP) and is centered within the control; the digital line is drawn horizontally centered below the dial at the title font size.
- The hour and minute hands advance continuously with the seconds rather than jumping per whole minute; each hand tail trails about 16% of the hand length in the opposite direction, and both ends are rounded.
- The dial face takes `ControlAltFillSecondaryBrush` (disabled → `ControlAltFillDisabledBrush`), the ticks take `TextFillTertiaryBrush`, the quarter ticks with the numerals and the hour/minute hands take `TextFillPrimaryBrush`, and the second hand and outer ring take `AccentFillDefaultBrush`; when disabled those text colors all become `TextFillDisabledBrush`, and the second hand and outer ring become `AccentFillDisabledBrush`.

## FluentFlipClock

Flip clock (matching the blueprint `FluentFlipClock`): one card per digit, and when a value changes the upper half folds down along the crease (split-flap). Also a display control; taking over `Time` can drive a countdown or any data source.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Time | DateTime | `DateTime.Now` at construction | The time shown on the cards. An external assignment sets `UseSystemTime` to false and advances the cards immediately; writes by the timer itself do not count. Identifier `TimeProperty`. |
| UseSystemTime | bool | true | Whether the cards follow `DateTime.Now`, once per second; setting it true aligns to the system time immediately. |
| ShowSeconds | bool | true | Whether the second cards are shown: on gives 6 cards, off gives 4 (affects measurement). |
| Is24Hour | bool | true | Whether the hour card runs 00–23 or a 12-hour cycle (01–12, with an extra AM / PM column drawn to the right; affects measurement). |
| DigitSize | Size | 46×66 | Width and height of a single digit card (DIP); on assignment width is clamped to at least 16 and height to at least 24. |
| FlipDuration | int | 320 | Milliseconds for one page to fold down; 0 means the digit swaps with no animation, and negative values clamp to 0. |
| CardBackground | Brush | null | Card surface brush; null follows the theme's `ControlStrongFillDefaultBrush` (the blueprint's equivalent of `Color.Empty`). |
| CardForeground | Brush | null | Digit brush; when null, the dark ink color / `TextOnAccentPrimaryBrush` is picked automatically from the composited card brightness. |

Read-only CLR properties: `DigitCount` (= `ShowSeconds` ? 6 : 4), `IsFlipping` (whether a fold animation is in progress). Public constants: `SystemTickMilliseconds` = 1000, `FlipTickMilliseconds` = 15, `MaximumDigits` = 8, `PreferredWidth` = 320, `PreferredHeight` = 92, `MinimumDigitWidth` = 16, `MinimumDigitHeight` = 24.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| TimeChanged | `EventHandler` | Raised when the digits shown on the cards change as a combination, without waiting for the animation to finish; it does not fire when all six digits stay the same (for example only milliseconds changed). |

### Examples

```xml
<ui:FluentFlipClock Width="340" Height="100" ShowSeconds="False" FlipDuration="200" />
```

```csharp
using System;
using System.Windows;
using System.Windows.Threading;
using WpfUi.Common.Controls;

FluentFlipClock flip = new FluentFlipClock();
flip.Width = 340;
flip.Height = 100;
flip.ShowSeconds = false;
flip.DigitSize = new Size(56, 80);
flip.TimeChanged += OnFlipTimeChanged;

// Externally driven 10-minute countdown: take over the time source first, then advance it yourself
flip.UseSystemTime = false;
flip.Time = DateTime.Now.AddMinutes(10);

DispatcherTimer ticker = new DispatcherTimer();
ticker.Interval = TimeSpan.FromSeconds(1);
ticker.Tick += delegate
{
    if (flip.Time > DateTime.Now)
    {
        flip.Time = flip.Time.AddSeconds(-1);
        return;
    }

    ticker.Stop();
};
ticker.Start();

private void OnFlipTimeChanged(object sender, EventArgs e)
{
    FluentFlipClock source = (FluentFlipClock)sender;
    Console.WriteLine(source.Time.ToString("HH:mm:ss"));
}
```

### Notes

- Without constraints the desired size takes the larger of 320×92 and the content's natural width (the sum of `DigitSize`, the 14-wide separator column, the 4-wide card gap and the 30-wide AM/PM column); the card row as a whole is centered both horizontally and vertically in the control, and both ends are clipped when the control is narrower than the content.
- `Focusable = false`; mouse and keyboard are not handled.
- Two `DispatcherTimer` instances: the ticker at 1000ms (runs only with `UseSystemTime` + loaded + visible + enabled) and the animation timer at 15ms (starts only while a card is folding and stops on its own once everything has settled).
- Fold progress advances with a cubic ease-out `1 - (1 - t)^3`; setting `FlipDuration` to 0 mid-animation stops the timer and lets the whole row settle at once.
- Each digit card tracks its own digit and progress: within a pair only the digit that changed folds, the other stays put; changing `ShowSeconds` or `Is24Hour` resets the internal digit cache, so the next frame settles directly with the new layout instead of playing an animation.
- A card consists of a static upper half, a static lower half, the active leaf and a crease line; the leaf gains a shadow with the fold progress. The crease line uses the ink color at about 47% opacity, and the digits lose opacity in the same way when disabled.
- In the 12-hour format AM / PM is decided by the underlying `Time.Hour < 12`, independent of the digits shown on the cards; midnight reads as 12 on the cards.

## FluentPickerBase common behavior

For all of `FluentCalendarDatePicker`, `FluentDatePicker`, `FluentTimePicker` and `FluentDateTimePicker` the shell and the popup come from the abstract base class `WpfUi.Common.Controls.FluentPickerBase` (deriving from `System.Windows.Controls.Control`, `[ToolboxItem(false)]`).

### Public properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsDropDownOpen | bool | false | Read-only; whether the popup is open. |

The general properties inherited from `Control` (`Width` / `Height` / `Margin` / `IsEnabled` / `Foreground` and so on) work as usual; the base class static constructor overrides the `Cursor` metadata to `Cursors.Arrow`, the constructor references the `UiTextFontFamily` / `BodyFontSize` tokens for `FontFamily` / `FontSize` respectively, and attaches/unattaches `ApplicationThemeManager.ThemeChanged` on `Loaded` / `Unloaded`.

### Shell drawing (protected)

| Member | Description |
| --- | --- |
| `DrawShellFill` | Three fill tiers: disabled → `ControlFillDisabledBrush`, hover or popup open → `ControlFillSecondaryBrush`, normal → `ControlFillDefaultBrush`, with corner radius `ControlCornerRadius` (4 DIP). |
| `DrawShellBorder` | The dimensional stroke `FluentPainting.DrawElevationBorder`, width `ControlBorderThickness` (1 DIP). |
| `DrawShellFocus` | When the control has keyboard focus (and the popup is closed) a `FluentPainting.DrawFocusVisual` focus rect is added outside the shell; mouse clicks draw nothing. |
| `DrawText` / `DrawGlyph` | Draws vertically centered text inside a rectangle (truncated with an ellipsis when too wide, optional weight) / draws an embedded icon glyph. |
| `Palette` / `ShellRect` / `IsPointerOver` | The current palette, the shell bounding box (inset by half a pixel so the 1-pixel stroke lands on a pixel boundary), and whether the pointer hovers. |
| `PreferredShellWidth` / `PreferredShellHeight` | The preferred size under infinite constraints, defaulting to 200 × `FluentMetrics.ControlHeight` (32); `FluentDatePicker` overrides it to 260, `FluentTimePicker` to 160 and `FluentDateTimePicker` to 240. |

### Overlay (Popup) behavior

| Item | Value | Description |
| --- | --- | --- |
| Host | `System.Windows.Controls.Primitives.Popup` | `Placement = Bottom`, `VerticalOffset = 4`, `StaysOpen = false`, `AllowsTransparency = true`, `Focusable = false`; clicking anywhere outside the popup closes it. |
| Surface | One `Border` layer | Background `SolidBackgroundFillQuarternaryBrush` (the opaque token, light `#FFFFFF` / dark `#2C2C2C`; the spelling in the source file really is Quarternary); border `CardElevationBorderBrush`, width `ControlBorderThickness`, corner radius `OverlayCornerRadius` (8 DIP), `SnapsToDevicePixels = true`. A semi-transparent card background would let the page content below show through, so every popup in the library uses this opaque token. |
| Inner padding | `DropDownPadding`, default `Thickness(4)` | Same 4px inner padding as the blueprint popup. |
| Width | `Math.Max(ActualWidth, GetDropDownWidth())` | `GetDropDownWidth()` returns the control width by default; `FluentCalendarDatePicker` and `FluentDateTimePicker` return NaN (size to content) and `FluentTimePicker` returns 164. |
| Horizontal offset | `DropDownHorizontalOffset`, default 0 | `FluentDatePicker` uses it to align with the currently expanded segment. |
| Opening | Left mouse button pressed and released in place / `Space` / `Enter` / `F4` | Pressing then dragging outside the control before releasing does not count as opening. |
| Closing | `Escape`, clicking the same segment/shell again, clicking outside the popup | When the popup is already open and the control is clicked again: it collapses in place first, so the Popup's asynchronous close cannot bounce this click back open. |
| State | `CloseDropDown()` clears the state in place | `Popup.Closed` is not raised until the message pump finishes, so reading `IsDropDownOpen` right after picking an item needs this synchronous semantics. |

Extension points for derived types: `CreateDropDownContent()` (abstract, returning null means the popup does not open this time), `GetDropDownWidth()`, `DropDownHorizontalOffset`, `DropDownPadding`, `PrepareDropDown()`, `ShouldReopenDropDown(Point)`, `OnDropDownClosed()`, `OpenDropDownCore()` / `CloseDropDown()`, plus `CreateOptionList(double itemWidth, double height)` — which builds a single-column `ListBox` whose item style references `FluentSuggestionItemStyle`, giving the same look as the auto-suggest box.
