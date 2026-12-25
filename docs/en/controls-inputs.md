# Controls · Input

> Language: English | [简体中文](../controls-inputs.md) <!--lang-->

This document covers the text-input, numeric-input and choice controls of WpfUi.Common (namespace `WpfUi.Common.Controls`): their properties, events and usage. Every API matches the source line by line. XAML examples use the namespace:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

## Inheritance and shared conventions

| Control | Base class | Description |
| --- | --- | --- |
| FluentTextBox | System.Windows.Controls.TextBox | Source of the shared properties used throughout this document |
| FluentMaskedTextBox | FluentTextBox | Inherits all text box properties |
| FluentNumberBox | FluentTextBox | Same as above |
| FluentAutoSuggestBox | FluentTextBox | Same as above |
| FluentSearchBar | TextBox | Registers the same shared properties independently |
| FluentPasswordBox | Control | Composite structure (shell + embedded editor) |
| FluentPinBox | FluentPasswordBox | Inherits all password box properties |
| FluentRichTextBox | RichTextBox | Stands on its own |
| FluentComboBox | ComboBox | ItemsControl/Selector family |
| FluentCheckComboBox | ItemsControl | Multi-select, does not go through Selector |
| FluentSlider | Slider | RangeBase family |
| FluentRangeSlider | Control | Custom-drawn |
| FluentTimeBar | Control | Custom-drawn |
| FluentCheckBox | CheckBox | Only the `ThreeState` alias, no new dependency properties |
| FluentRadioButton | RadioButton | No new properties |

Data-binding convention: the native WPF properties are the primary entry points; the blueprint WinformUi names `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` are kept as same-named aliases on `FluentComboBox` and `FluentCheckComboBox`, and `FluentAutoSuggestBox` keeps an `Items` alias; the remaining input controls have no aliases. The aliases exist only so blueprint code can be moved over as-is, the native names remain the primary usage. The mapping onto the blueprint:

| WinformUi | WpfUi.Common |
| --- | --- |
| DataSource | `ItemsSource` (FluentComboBox / FluentCheckComboBox / FluentAutoSuggestBox); the first two also carry a same-named `DataSource` alias, the FluentAutoSuggestBox alias is `Items` |
| DisplayMember | `DisplayMemberPath` (ItemsControl family) / `TextMemberPath` (FluentAutoSuggestBox); FluentComboBox / FluentCheckComboBox also carry a same-named `DisplayMember` alias |
| ValueMember | `SelectedValuePath` (FluentComboBox) / `ValueMemberPath` (FluentCheckComboBox); both carry a same-named `ValueMember` alias |
| DataMember | the same-named property on FluentComboBox / FluentCheckComboBox, picking a table by name when the source is a DataSet; not kept on the other controls |

The aliases share one resolution implementation, `FluentListBinding.Resolve` / `ReadValue`: `DataSource` accepts a plain `IEnumerable`, an `IListSource`, and a reflectively expanded `DataTable` / `DataSet` + `DataMember` (taking `Tables[name].DefaultView`; a table name that does not exist counts as no match and the other resolution paths are tried instead); reading a member first reflects over CLR properties and falls back to `TypeDescriptor`, so dynamic columns such as `DataRowView` resolve too. This library does not reference `System.Data`, so `DataTable` / `DataSet` are handled entirely through reflection.

## FluentTextBox

A Fluent single-line text box: derived directly from the native `TextBox`, adding placeholder text, a leading icon and a rounded shell, with colors covering the normal/hover/focus/disabled states and a 2px accent underline on focus. For multi-line input set `AcceptsReturn="True"`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | Placeholder text; shown while the text is empty, not part of the `Text` value |
| Icon | IconElement | null | Leading icon; a symbol-name string can be written directly in XAML (such as `Icon="Search24"`), coerced through `IconElement.CoerceIcon`; takes no space when null |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | Shell corner radius, taken from the metrics token by default |

It also inherits every property of the native `TextBox`: `Text`, `MaxLength`, `AcceptsReturn`, `AcceptsTab`, `IsReadOnly`, `TextAlignment`, `VerticalScrollBarVisibility`, and so on; binding `Text` is two-way by default (`UpdateSourceTrigger=LostFocus`, write `UpdateSourceTrigger=PropertyChanged` explicitly for live updates).

### Events

No custom events; use the native routed events `TextChanged`, `PreviewTextInput`, `KeyDown`, and so on.

### Examples

```xml
<ui:FluentTextBox PlaceholderText="Search" MaxLength="32" Icon="Search24" Width="240" />

<ui:FluentTextBox AcceptsReturn="True" MinHeight="96"
                  VerticalScrollBarVisibility="Auto"
                  Text="{Binding Notes, UpdateSourceTrigger=PropertyChanged}" />
```

## FluentPasswordBox

A Fluent password box. WPF's `PasswordBox` is sealed and cannot be derived from, so the control uses a "shell + embedded native editor" composite: plain text only enters and leaves through the `Password` property, masking is done by the inner control (WPF always uses dots, a custom mask character is not supported); the eye button on the right switches between plain text and mask, and both display modes share the same `Password`, so nothing is lost on a switch. The shell itself does not take focus; Tab and click focus land on whichever inner editor is currently visible.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Password | string | "" | The plain-text password; two-way binding by default, assignment refreshes the inner input box in sync |
| HasPassword | bool | false | Whether anything has been typed (read-only dependency property, for templates/triggers) |
| MaxLength | int | 0 | Maximum number of characters; 0 means unlimited, forwarded to the inner password box. Negative values and `int.MinValue` are treated as 0 (the native password box rejects negative lengths by throwing) |
| ShowRevealButton | bool | true | Whether the eye button on the right is shown |
| IsPasswordRevealed | bool | false | Whether the password is shown in plain text; only the display changes, `Password` does not; two-way binding by default |
| PlaceholderText | string | "" | Placeholder text |
| Icon | IconElement | null | Leading icon, same as FluentTextBox |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | Shell corner radius |

Template parts: `PART_PasswordBox` (the embedded native PasswordBox), `PART_RevealBox` (the plain-text editor), `PART_RevealButton` (the eye button).

### Events

| Event | Signature | Description |
| --- | --- | --- |
| PasswordChanged | EventHandler | Raised after Password changes (typing, code assignment and clearing all do) |

### Examples

```xml
<ui:FluentPasswordBox PlaceholderText="Enter password" MaxLength="16"
                      Password="{Binding UserPassword}" />
```

```csharp
FluentPasswordBox box = new FluentPasswordBox();
box.ShowRevealButton = false;
box.PasswordChanged += delegate
{
    loginButton.IsEnabled = box.HasPassword;
};
box.MoveFocusToText();   // hand keyboard focus to the currently visible inner editor
box.Clear();             // clear the password
```

## FluentMaskedTextBox

A masked input box with a Fluent shell, derived from FluentTextBox. WPF has no native MaskedTextBox like WinForms, so the mask is implemented by this control itself: each mask position is validated in turn, literals are filled in automatically, and backspace steps over literals. Suited to phone numbers, dates, postcodes and other input with fixed character positions and format.

### Mask syntax

| Syntax | Meaning |
| --- | --- |
| `0` | Required digit (0-9) |
| `9` | Optional digit (a space is allowed) |
| `#` | Optional digit that also accepts `+` / `-` |
| `L` | Required letter |
| `?` | Optional letter (a space is allowed) |
| `A` | Required letter or digit |
| `a` | Optional letter or digit (a space is allowed) |
| `&` | Required non-whitespace character |
| `C` | Optional character of any kind |
| `<` / `>` | Convert the following positions to lower / upper case, letters inside literals included |
| `\x` / `|x` | Escape: treat the next character as a literal (`\9`, `|0000`) |
| `x{n}` | Repeat the previous position n times; `0{4}` is the same as `0000` |
| anything else | Shown as a literal |

Type checking is provided by `ValidatingType` + `Culture`, with the outcome raised through `TypeValidationCompleted` (same name as in the blueprint). Two deliberate differences from the blueprint: `Text` here is always the fixed-width "prompt characters + literals" form — the blueprint's `Text` changes length with `TextMaskFormat` — because only then does the caret map one-to-one onto mask positions; and the blueprint's `PasswordChar` / `UseSystemPasswordChar` rely on an echoing capability the native WPF text box does not have, so use `FluentPasswordBox` when you need a password echo.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Mask | string | "" (null normalized to an empty string) | Mask definition, such as `000-0000`, `(000) 000-0000`, `>LLLL \9` |
| PromptChar | char | '_' | Character shown in unfilled positions; letters, digits, `+`/`-` and whitespace are not allowed (the same constraint the blueprint inherits) |
| BeepOnError | bool | false | Whether a beep sounds when invalid input is rejected |
| TextMaskFormat | MaskFormat | ExcludePrompt | How MaskedText is taken: whether prompt characters/literals are included (enum values ExcludePrompt, IncludePrompt, ExcludePromptAndLiterals, IncludePromptAndLiterals) |
| CutCopyMaskFormat | MaskFormat | ExcludePromptAndLiterals | Format written to the clipboard on copy/cut; same name and default as the blueprint |
| AsciiOnly | bool | false | Accept ASCII characters only |
| SkipLiterals | bool | true | Whether input steps over literals automatically; when off, literals must be typed and a wrong one is rejected |
| InsertKeyMode | MaskInsertKeyMode | Insert | `Insert` shifts the following content one position right (the last position is pushed out); `Overwrite` replaces the current position only |
| ResetOnPrompt | bool | true | Typing the prompt character clears that mask position |
| ResetOnSpace | bool | false | Whether typing a space at a position that does not accept spaces clears it |
| AllowPromptAsInput | bool | true | Whether the prompt character is accepted as input; when off it is rejected as invalid |
| RejectInputOnFirstFailure | bool | true | With multi-character input, stop the whole batch at the first invalid character; when off, skip the bad character and keep filling |
| ValidatingType | Type | null | Type the completed value is validated against (numbers, dates, enums, Guid and anything with a TypeConverter) |
| Culture | CultureInfo | null | Culture used by the type check; falls back to `CultureInfo.CurrentCulture` |
| MaskCompleted | bool | — (computed property) | Whether every required position is filled |
| MaskFull | bool | — (computed property) | Whether both required and optional positions are all filled |
| MaskedText | string | — (computed property) | The masked content, formatted per the current TextMaskFormat |

Inherits FluentTextBox's `PlaceholderText` / `Icon` / `CornerRadius` and every property of the native `TextBox`. Read `MaskedText` for the business value rather than `Text`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| MaskInputRejected | EventHandler&lt;MaskInputRejectedEventArgs&gt; | Input was rejected at a given position; arguments carry `Position` (mask position index) and `RejectionHint` (MaskRejection: Success, InvalidCharacter, EndOfStringReached, DeadCharacter) |
| MaskChanged | EventHandler | Raised after `Mask` changes; same name as in the blueprint |
| TypeValidationCompleted | EventHandler&lt;TypeValidationEventArgs&gt; | Raised after each completed input and on focus loss when `ValidatingType` is set; arguments carry `IsValid`, `TypedObject`, `Text` and `ErrorMessage`, same name and fields as the blueprint |

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| ValidateText | `object ValidateText()` | The blueprint method of the same name: returns `null` while a required position is still unfilled, otherwise returns `MaskedText` formatted per the current `TextMaskFormat`. The boxed `object` return matches the blueprint signature so its null-check logic ports unchanged. |

### Examples

```xml
<ui:FluentMaskedTextBox Mask="(000) 000-0000" PromptChar="_"
                        PlaceholderText="Phone" Width="200" />
```

```csharp
FluentMaskedTextBox date = new FluentMaskedTextBox();
date.Mask = "00/00/0000";
date.MaskInputRejected += delegate(object sender, MaskInputRejectedEventArgs e)
{
    errorText.Text = "Invalid input at position " + e.Position;
};
string value = date.MaskedText;   // business value per TextMaskFormat
```

```csharp
// Type validation: once complete, the masked value is converted to DateTime using the given
// culture; when it fails, read ErrorMessage
FluentMaskedTextBox birthday = new FluentMaskedTextBox
{
    Mask = "00/00/0000",
    ValidatingType = typeof(DateTime),
    Culture = CultureInfo.InvariantCulture
};
birthday.TypeValidationCompleted += delegate(object sender, TypeValidationEventArgs e)
{
    hint.Text = e.IsValid ? "Valid date: " + ((DateTime)e.TypedObject).ToString("yyyy-MM-dd") : e.ErrorMessage;
};
```

## FluentRichTextBox

A Fluent rich text box: the native `RichTextBox` engine in a Fluent rounded shell, the same 2px accent underline on focus, plus plain-text/RTF read-write, a "disable text selection" switch and automatic link detection.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | Placeholder text; shown while the content is empty |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | Shell corner radius |
| IsTextSelectionEnabled | bool | true | Setting false blocks drag selection, double-click word selection, Shift extension and Ctrl+A, while caret placement and editing still work; independent of IsReadOnly |
| DetectUrls | bool | false | Wraps `http/https/ftp://` schemes, `www.` hostnames and `mailto:` fragments found in the text as a `Hyperlink` (underline + accent colour + hand cursor); clicking it raises `LinkClicked`. Detection only changes document structure, so `Text` keeps every character; whitespace and CJK characters both end a link, and trailing punctuation such as `,.;:!?)]}` is handed back to the text. Turning the switch off only stops further detection and leaves the existing links in place, same as the `RichTextBox.DetectUrls` the blueprint forwards |
| HasText | bool | false | Whether there is content now (read-only dependency property) |
| Text | string | — (computed property) | Plain text content (rich formatting not included); assigning null is treated as an empty string; line breaks are normalized to `\n` |
| Rtf | string | — (computed property) | RTF content; get exports the current document, set replaces it wholesale |
| SelectedText | string | — (computed property) | Text of the current selection; assigning null is treated as an empty string. After assigning, the selection collapses to zero width and the caret sits after the new content — natively WPF keeps what was just written selected, the blueprint does not |
| SelectionStart | int | — (computed property) | Index of the selection start within `Text` (the caret itself when nothing is selected), corresponding to the blueprint name; assigning keeps the current `SelectionLength` but the part past the end of the text is clipped to it, the two are interlinked |
| SelectionLength | int | — (computed property) | Length of the selection (counted in `Text` characters, a paragraph separator counts as one character), corresponding to the blueprint name; assigning starts at the current `SelectionStart` and is likewise clipped to the end of the text |
| SelectedRtf | string | — (computed property) | RTF of the selection, corresponding to the blueprint name; only the selection is serialized and an empty selection returns an empty string. Assigning swaps the RTF into the selection and keeps the rest; assigning null or an empty string does nothing |

Inherits every property of the native `RichTextBox`: `IsReadOnly`, `AcceptsTab`, `Document`, font and paragraph properties, and so on; the blueprint's `AppendText` / `SelectAll` / `MaxLength` / `Focus` come straight from the native base class, and blueprint `ReadOnly` is the native `IsReadOnly`. The blueprint's pass-throughs to the WinForms control — `WordWrap` (turning wrapping off means a fixed page width plus a horizontal scrollbar, which does not fit the FlowDocument layout model), `SelectionFontValue` / `SelectionColorValue` (they carry `System.Drawing` `Font` / `Color`) and `InnerRichTextBox` (this control is the editor itself, there is no inner control) — are **deliberately not ported**.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| LinkClicked | `EventHandler<LinkClickedEventArgs>` | Raised when a link detected by `DetectUrls` is clicked, corresponding to the blueprint event of the same name; the argument only carries `LinkText` (the text as recognized, so a `www.` entry keeps no scheme). Hit detection happens in the control itself during the tunneling phase of the mouse-down, because WPF's `Hyperlink` only answers the mouse in a read-only document and the inner `TextBoxView` swallows the bubbling mouse-down — so the event arrives in both editable and read-only states, and the mouse message is not consumed, the caret still lands where you clicked. This library does not open a browser for you: `Hyperlink.NavigateUri` already holds an absolute address and the host decides how to open it. A `Hyperlink` the host put in the document does not go through here — it keeps using its own `Click` |

Other events are the native `TextChanged`, `SelectionChanged`, and so on.

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| Select | `void Select(int start, int length)` | The blueprint method of the same name: offsets use the same coordinate system as `Text` (a paragraph separator counts as one line-break character), a negative `start` or `length` throws `ArgumentOutOfRangeException`, and an out-of-range request leaves the selection untouched; it deliberately does not move the caret, because in WPF moving the caret collapses the selection to zero width. The native `RichTextBox` only offers `SelectAll`, so offset-based selection is filled in here. |
| Clear | `void Clear()` | Empties the whole document, matching the blueprint method of the same name (the native `RichTextBox` has no such method). |

### Examples

```xml
<ui:FluentRichTextBox PlaceholderText="Enter notes" MinHeight="120"
                      IsTextSelectionEnabled="False" />
```

```csharp
FluentRichTextBox editor = new FluentRichTextBox();
editor.Rtf = savedRtf;                    // restore the rich text
string plain = editor.Text;               // read the plain text
```

```csharp
editor.DetectUrls = true;                 // turning it on re-scans the whole document
editor.LinkClicked += delegate(object sender, LinkClickedEventArgs e)
{
    // like the blueprint: only raise the event, let the host open the browser
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.LinkText) { UseShellExecute = true });
};
```

## FluentNumberBox

A Fluent number box: a text box with a pair of up/down spin buttons, the value always clamped between `Minimum` and `Maximum`, displayed in the current culture format. Typing does not change the value; it commits only on Enter, on losing focus, or on a button click, and a failed commit (empty string, garbage) restores the current value.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | double | 0.0 | Current numeric value; automatically clamped into [Minimum, Maximum], NaN/infinity keep the previous value; the property is not registered with `BindsTwoWayByDefault`, so a write-back needs an explicit `Mode=TwoWay` |
| Minimum | double | double.MinValue | Smallest allowed value |
| Maximum | double | double.MaxValue | Largest allowed value |
| SmallChange | double | 1.0 | Step for the spin buttons, the Up/Down arrows and one wheel notch |
| LargeChange | double | 10.0 | Step for PageUp/PageDown |

Inherits FluentTextBox's `PlaceholderText` / `Icon` / `CornerRadius`. Template parts: `PART_SpinUp` / `PART_SpinDown` (RepeatButton).

### Events

| Event | Signature | Description |
| --- | --- | --- |
| ValueChanged | EventHandler | The numeric value changed (including changes caused by clamping) |

Method: `CommitText()` — parses the current text with `NumberStyles.Number` in the current culture and commits it, restoring the display when parsing fails.

### Examples

```xml
<ui:FluentNumberBox Value="{Binding Quantity, Mode=TwoWay}" Minimum="0" Maximum="99"
                    SmallChange="1" LargeChange="10" Width="140" />
```

```csharp
FluentNumberBox count = new FluentNumberBox();
count.Minimum = 0;
count.Maximum = 500;
count.ValueChanged += delegate
{
    totalText.Text = count.Value.ToString(CultureInfo.CurrentCulture);
};
```

## FluentSearchBar

A search box: derived directly from the native `TextBox`, with a leading magnifier and a clear button on the right once there is content. `EnterKey` mode raises `SearchInvoked` on Enter only (the default); `Suggest` mode raises it automatically after typing pauses for `SuggestDelay` milliseconds; Esc clears the content (as in the blueprint).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| PlaceholderText | string | `UiText.Get("Search")`: literal Chinese `"搜索"`, `"Search"` otherwise | Placeholder text (the default resolves through the host UI culture; see "When the language is resolved" in [theming.md](theming.md); the blueprint hardcodes "Search") |
| Icon | IconElement | null (when not set in XAML the constructor injects the Search24 magnifier) | Leading icon |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | Shell corner radius |
| ShowClearButton | bool | true | Whether the clear button on the right appears when there is content |
| SearchMode | FluentSearchMode | EnterKey | When the search fires: EnterKey on Enter/button click only, Suggest as soon as typing pauses |
| SuggestDelay | int | 300 | Milliseconds that count as a "pause" in suggest mode, automatically clamped to the floor of 50 (MinSuggestDelay) |

Constants: `ClearButtonWidth = 28` (space taken by the clear button). Inherits every property of the native `TextBox`. Template parts: `PART_ClearButton`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SearchInvoked | EventHandler&lt;FluentSearchEventArgs&gt; | The keyword is settled (Enter, the search button, or a suggest pause); arguments carry `Keyword` |
| SearchCleared | EventHandler | Content was cleared by the clear button or by Esc |

Method: `ClearText()` — clears the content, raises `SearchCleared` and cancels a pending suggestion.

### Examples

```xml
<ui:FluentSearchBar Width="260" SearchMode="Suggest" SuggestDelay="250"
                    PlaceholderText="Search contacts" />
```

```csharp
FluentSearchBar bar = new FluentSearchBar();
bar.SearchInvoked += delegate(object sender, FluentSearchEventArgs e)
{
    DoSearch(e.Keyword);
};
```

## FluentAutoSuggestBox

An auto-suggest box: reuses the FluentTextBox shell and input semantics, opening a candidate list below while you type. The list does not steal focus; ↑/↓ move the highlight, Enter confirms, Esc closes; it collapses when nothing matches or when focus is lost.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| ItemsSource | IEnumerable | null | Full candidate set, filtered live against the input (corresponds to the blueprint DataSource) |
| Items | IEnumerable | null | The blueprint's same-named `Items`, a read-write alias of `ItemsSource` (an ordinary CLR property, not a dependency property); `ItemsSource` remains the primary usage |
| TextMemberPath | string | "" | Name of the property supplying each candidate's display text; when empty `ToString()` is used (corresponds to the blueprint DisplayMember) |
| FilterMode | AutoSuggestFilterMode | Contains | Contains substring match (case-insensitive) / StartsWith prefix match |
| MaxSuggestionsOpened | int | 8 | Maximum candidates shown at once, the rest reached by scrolling the list (overall popup height capped at 280) |
| IsSuggestionOpen | bool | false | Whether the candidate list is currently open (read-only dependency property) |
| SelectedSuggestion | object | — (computed property) | The currently highlighted candidate; null when closed or when there are no candidates |
| SuggestionCount | int | — (computed property) | Number of candidates produced by the current filter |

Inherits FluentTextBox's `PlaceholderText` / `Icon` / `CornerRadius`. This control is not an ItemsControl, so there is no `DisplayMemberPath`; the chosen item is not written into the binding automatically — subscribe to `SuggestionChosen` and read `SelectedSuggestion`.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SuggestionChosen | EventHandler | Raised after a candidate is chosen and filled back in (typed input does not raise it) |

### Examples

```xml
<ui:FluentAutoSuggestBox ItemsSource="{Binding CityNames}"
                         FilterMode="StartsWith" MaxSuggestionsOpened="6"
                         PlaceholderText="City" />
```

```csharp
FluentAutoSuggestBox suggest = new FluentAutoSuggestBox();
suggest.ItemsSource = contacts;
suggest.TextMemberPath = "Name";
suggest.SuggestionChosen += delegate
{
    object picked = suggest.SelectedSuggestion;
};
```

## FluentComboBox

A Fluent drop-down: derived directly from the native `ComboBox`, with the same shell as the text box (four-state colors + focus underline) plus placeholder text — shown when nothing is selected (`SelectedIndex = -1`).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | Placeholder text shown while nothing is selected |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | Corner radius of the drop-down |
| DataSource | object | null | Blueprint compatibility alias: on set the source is flattened through `FluentListBinding.Resolve` and written to `ItemsSource`; the getter returns the original object that was assigned (not `ItemsSource`). Accepts plain collections, `IListSource`, DataTable / DataSet (with `DataMember`); `ItemsSource` remains the primary usage. |
| DataMember | string | "" (null normalized to an empty string) | Blueprint compatibility alias: the table name to use when the data source is a DataSet; changing it resolves the source again. |
| DisplayMember | string | "" | Blueprint compatibility alias, backed by the native `DisplayMemberPath` (the native name stays the primary usage). |
| ValueMember | string | "" | Blueprint compatibility alias, backed by the native `SelectedValuePath`, which decides the member `SelectedValue` reads. |
| TextSelector | Func&lt;object, string&gt; | null | Per-item display-text delegate (an ordinary CLR property, not a dependency property, so it is awkward to write in XAML). Resolution order: an explicit `ItemTemplate` / `ItemTemplateSelector` > `TextSelector` > `DisplayMemberPath` > `ToString()`; the drop-down rows and the selection box share this one order, and swapping the delegate re-renders the generated rows and makes the selection box re-select its template. |
| DroppedDown | bool | — (read-only) | The blueprint's read-only property of the same name, equivalent to `IsDropDownOpen`. Open and close in code with `OpenDropDown()` / `CloseDropDown()`; for two-way binding use the native `IsDropDownOpen`. |
| SelectedText | string | — (read-only) | The display text of the selected item, computed with that same resolution order; an empty string when nothing is selected. Note this is not the text of a selection range, unlike WinForms' `TextBox.SelectedText`. |

Inherits the full binding capability of `Selector` / `ItemsControl`: `ItemsSource` (corresponds to the blueprint DataSource), `DisplayMemberPath` (corresponds to DisplayMember), `SelectedValuePath` (corresponds to ValueMember), `SelectedItem` / `SelectedValue` / `SelectedIndex` (two-way binding by default), `ItemTemplate`, `IsEditable` (editable mode, template part `PART_EditableTextBox`), `IsDropDownOpen`. The same-named blueprint aliases `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` are listed above; flattening and text resolution follow the data-binding convention at the top of this document. Drop-down item containers are switched to `FluentComboBoxItem` automatically.

### Events

No custom events; use the native `SelectionChanged`, `DropDownOpened`, `DropDownClosed`.

### Methods

| Method | Signature | Description |
| --- | --- | --- |
| OpenDropDown | `void OpenDropDown()` | Opens the drop-down, the blueprint method of the same name; sets the native `IsDropDownOpen` to true. |
| CloseDropDown | `void CloseDropDown()` | Closes the drop-down, the blueprint method of the same name; sets `IsDropDownOpen` to false. |

### Examples

```xml
<ui:FluentComboBox ItemsSource="{Binding Provinces}"
                   DisplayMemberPath="Name" SelectedValuePath="Code"
                   SelectedValue="{Binding SelectedProvinceCode}"
                   PlaceholderText="Select a province" Width="200" />
```

### Notes

- **The drop-down realizes only the items inside the viewport**: the native ComboBox `ItemsPanel` is a `StackPanel`, and the metadata default of `ScrollViewer.CanContentScroll` is `False` for elements that are not `ItemsControl` derivatives. Both gaps are closed in this library style: the popup `FluentScrollViewer` sets `CanContentScroll="True"` and `ItemsPanel` becomes a `VirtualizingStackPanel`. Measured, opening 10k items went from 11.1 s to 26 ms with 12 item containers realized. Recycling does not disturb the selection box text: `ApplyTextToContainers` skips indices with no container and `PrepareContainerForItemOverride` writes the text when the container is realized.


## FluentCheckComboBox

A multi-select drop-down: a Fluent input shell with an arrow that opens a list of checkable items, the checked ones summarized inside the shell behind a separator. Derived from `ItemsControl` (multi-selection has no "single selected item" semantics, so Selector is not used); the checked set is stored per item object, so inserting or removing in the middle cannot shift it, and swapping the data source drops items no longer in the list automatically and raises `CheckedItemsChanged`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsDropDownOpen | bool | false | Whether the drop-down is open; two-way binding by default |
| DroppedDown | bool | — (computed property) | The blueprint's read-only property of the same name, equivalent to IsDropDownOpen |
| Separator | string | ", " | Separator between entries in the shell's summary text |
| PlaceholderText | string | "" | Placeholder text shown when nothing is checked |
| MaxDropDownHeight | double | 320 | Maximum height of the drop-down overlay (DIP), floor 32, content scrolls beyond it |
| MaxSelectedItemsDisplay | int | 0 | How many items are listed at most inside the shell, the rest folded into "+N"; 0 lists them all |
| KeepDropDownOpen | bool | true | Whether the drop-down stays open after a check |
| ValueMemberPath | string | "" | Property path for the values of checked items, equivalent to the blueprint ValueMember |
| TextSelector | Func&lt;object, string&gt; | null | Code-side text selector, takes precedence over DisplayMemberPath |
| DataSource | object | null (the getter returns the original object) | Blueprint compatibility alias: on set the source is flattened through `FluentListBinding.Resolve` and written to `ItemsSource`; the getter returns the object that was assigned. Accepts plain collections, `IListSource`, DataTable / DataSet (with `DataMember`); `ItemsSource` remains the primary usage |
| DataMember | string | "" (null normalized to an empty string) | Blueprint compatibility alias: the table name to use when the data source is a DataSet; changing it resolves the source again |
| DisplayMember | string | "" | Blueprint compatibility alias, backed by the native `DisplayMemberPath` (its text resolution ranks below `TextSelector`) |
| ValueMember | string | "" | Blueprint compatibility alias, backed by this control's own `ValueMemberPath` rather than the native `SelectedValuePath` — checking is multi-valued, so there is no single selected item to speak of |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | Shell corner radius |
| SummaryText | string | "" | Summary text inside the shell (read-only dependency property) |
| CheckedItems / CheckedValues / CheckedIndices | IList / IList / IEnumerable&lt;int&gt; | — (computed properties) | Snapshot of the currently checked items / their values on ValueMemberPath (the item itself when no path is set) / their indices |

Binding usage: `ItemsSource` + `DisplayMemberPath` / `ItemTemplate` (inherited from ItemsControl) + `ValueMemberPath`; the blueprint's `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` map onto exactly this through the same-named aliases (see the property table), where `ValueMember` lands on `ValueMemberPath`, and the native names remain the primary usage. Flattening and text resolution follow the data-binding convention at the top of this document. The item container is `FluentCheckComboBoxItem` (derived from `FluentCheckedListBoxItem`); template parts: `PART_Popup`.

Methods: `GetItemChecked(index)`, `SetItemChecked(index, value)` (goes through the ItemCheck veto path), `SelectAll()`, `ClearSelection()` (neither goes through the veto), `RefreshItems()` (re-reads the items when they come from a source without change notifications — a plain `List` / array, or one mutated elsewhere — aligning the UI and the checked set with the current content and pruning checked entries that are no longer in the list), `OpenDropDown()` (ignored when disabled or the list is empty), `CloseDropDown()`, `GetItemText(item)`.

`SelectAll()` / `ClearSelection()` and per-item checking all follow one rule: **nothing happens when nothing changed** — calling `SelectAll()` when everything is already checked neither repaints the containers nor raises `CheckedItemsChanged`. While `RefreshItems()` rebinds the data source the collection first passes through a "cleared" state; pruning is held off during that window and runs once against the final content, so a refresh never discards checks that are still valid.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| CheckedItemsChanged | EventHandler | Raised after the checked set changes (DefaultEvent) |
| DropDownOpened | EventHandler | Raised after the drop-down opens |
| DropDownClosed | EventHandler | Raised after the drop-down closes |
| ItemCheck | EventHandler&lt;FluentItemCheckEventArgs&gt; | Raised before a single item is checked; setting `Cancel` vetoes it, or override `NewValue` (not in the blueprint, added here) |

### Examples

```xml
<ui:FluentCheckComboBox ItemsSource="{Binding Tags}"
                        DisplayMemberPath="Name" ValueMemberPath="Id"
                        PlaceholderText="Select tags" Separator=", "
                        MaxSelectedItemsDisplay="3" Width="260" />
```

```csharp
FluentCheckComboBox picker = new FluentCheckComboBox();
picker.SetItemChecked(0, true);
IList chosen = picker.CheckedValues;
picker.ItemCheck += delegate(object sender, FluentItemCheckEventArgs e)
{
    e.Cancel = !CanToggle(e.Index);
};
```

### Notes

- **Checked state survives container recycling**: checks live in the control-side `_checked` list and each container reads its state back from data in `PrepareContainerForItemOverride`, so switching the drop-down to a `VirtualizingStackPanel` and setting `CanContentScroll="True"` on the popup `FluentScrollViewer` keeps item 7000 of 10k checked after it scrolls out and back. The default `ItemsControl` panel is a `StackPanel`; without the change the popup realizes every container at once (measured 7.6 s to open).


## FluentPinBox

A PIN / verification-code box: derived from FluentPasswordBox, masked on focus loss and shown in plain text while the caret is inside, with an eye button on the right that can "pin" the plain text. Masking rule: `Masked = IsPassword && !(IsPinned || (RevealOnFocus && has focus))`, written inverted into the base class's `IsPasswordRevealed`, which the template uses to switch the two editors. The lock glyph follows the masked state and alternates between LockClosed24 / LockOpen24 on its own; once `Icon` is set explicitly in XAML it stops changing.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsPassword | bool | true | Whether the content is masked on focus loss; false turns it into a plain text box (corresponds to the blueprint IsPassword) |
| RevealOnFocus | bool | true | Whether plain text is shown temporarily while focused |
| IsPinned | bool | false | Whether the eye button "pins" the plain text so it stays visible after focus loss; two-way binding by default (read-only in the blueprint, bindable here) |
| IsMasked | bool | — (computed property) | Whether the box is currently masked |
| Text | string | "" | The code that has been typed, named after the `Text` the blueprint overrides (in WinForms the code is simply the control text); backed by `FluentPasswordBox.Password`, masking does not affect the value and assigning null is treated as an empty string. An ordinary CLR property, not a dependency property; `Password` remains the primary usage |

Inherits every property of FluentPasswordBox: `Password`, `MaxLength`, `PlaceholderText`, `Icon`, `CornerRadius`, `ShowRevealButton`, `IsPasswordRevealed`, and so on. Method: `TogglePinned()` — equivalent to clicking the eye button.

### Events

Reuses the base class `PasswordChanged` (EventHandler); the masked state itself has no dedicated event, so watch `IsPinned` / `IsMasked` or bind `IsPasswordRevealed` instead.

### Examples

```xml
<ui:FluentPinBox Password="{Binding PinCode}" MaxLength="6"
                 RevealOnFocus="True" Width="220" />
```

## FluentSlider

A Fluent slider: a 4 DIP track plus a 20 DIP composite handle (a solid outer ring around an accent dot that narrows while pressed). Derived directly from the native `Slider`, so arrow keys, Home/End, PageUp/PageDown, tick marks, RTL and accessibility are all native; this class only adjusts the default range, step and wheel behavior to match the blueprint.

### Properties

Native `RangeBase` / `Slider` defaults are adjusted through metadata override, with no new dependency properties:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0.0 | Lower bound of the range (overrides the native default) |
| Maximum | double | 100.0 | Upper bound of the range (overrides the native default) |
| Value | double | — (native) | Current value; two-way binding by default |
| SmallChange | double | 1.0 | Initial value 1; while never set explicitly it follows the range as (Maximum-Minimum)/100, and stops following once set explicitly |
| TickPlacement | TickPlacement | BottomRight | Default tick placement (overrides the native None) |
| TickFrequency | double | 0.0 | Overrides the native 0.1 so a slider without an explicit interval does not sprout ticks; ticks are drawn only above 0 |
| IsMoveToPointEnabled | bool | true | Pressing the track moves the value to the click point (overrides the native False) |

Constants: `ThumbSize = 20`, `TrackHeight = 4`, `PreferredWidth = 200`, `PreferredHeight = 32`. Also inherits native properties such as `Orientation` and `TickBarPlacement`.

### Events

No custom events; use the native `ValueChanged` (RoutedPropertyChangedEventHandler&lt;double&gt;), `ThumbDragStarted` / `ThumbDragCompleted`. One wheel notch moves 3 small steps (=(Maximum-Minimum)/100×3), matching the blueprint.

### Examples

```xml
<ui:FluentSlider Minimum="0" Maximum="100" Value="{Binding Volume}"
                 TickFrequency="10" Width="240" />
```

## FluentRangeSlider

A two-handle range selector (custom-drawn `Control`): the track between the handles is tinted with the accent color, which is the selected range. Dragging, the wheel and keyboard stepping are supported, all colors come from the theme palette, and a theme switch triggers a repaint.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0.0 | Value at the left end of the track; lowering it pushes Maximum up as well (done with `SetCurrentValue`, so a host two-way binding survives). NaN and infinity revert to the previous value |
| Maximum | double | 100.0 | Value at the right end of the track, may not be below Minimum (pressed back down to Minimum automatically). NaN and infinity revert to the previous value |
| LowerValue | double | 25.0 | Range start, clamped between Minimum and UpperValue (DefaultProperty); clamping and dirty-value rollback both use `SetCurrentValue`, so the host binding stays attached. NaN reverts to the previous value |
| UpperValue | double | 75.0 | Range end, clamped between LowerValue and Maximum; same as `LowerValue`, non-finite values revert to the previous one |
| TickFrequency | double | 0.0 | Spacing between tick marks; 0 draws no ticks, and negative values, NaN and positive infinity all clamp to 0 |
| ActiveThumb | int | 1 | Which handle the arrow keys and wheel move: 1 the first one, 2 the second; pressing a handle or clicking the track selects the nearest one automatically |
| Range | double | — (computed property) | Width of the range (UpperValue - LowerValue) |

Constants: `ThumbSize = 20`, `TrackHeight = 4`, `PreferredWidth = 220`, `PreferredHeight = 32`. Method: `Select(lower, upper)` sets both ends in one call. Keyboard: an arrow key steps (Maximum-Minimum)/100, Home/End jump to the endpoints, the wheel steps 3 times that, Tab switches the active handle (Shift+Tab is left for moving focus out).

### Events

| Event | Signature | Description |
| --- | --- | --- |
| ValueChanged | EventHandler | Any value changed (dragging, wheel, keyboard or code assignment all raise it) |

### Examples

```xml
<ui:FluentRangeSlider Minimum="0" Maximum="100"
                      LowerValue="{Binding PriceMin, Mode=TwoWay}"
                      UpperValue="{Binding PriceMax, Mode=TwoWay}"
                      TickFrequency="10" Width="260" />
```

## FluentTimeBar

A horizontal time ruler (custom-drawn `Control`) with a draggable, resizable selection in the middle, for circling out a slice of a whole span (corresponds to the blueprint FluentTimeBar, i.e. the TimeBar from the WinUI reference sample). Labels are formatted as "total hours:minutes", and the end of a one-day ruler reads 24:00.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0.0 | Value at the left end of the ruler; NaN and infinity revert to the previous value |
| Maximum | double | 24.0 | Value at the right end of the ruler, must be greater than Minimum (otherwise raised to Minimum+1 automatically); NaN and infinity revert to the previous value |
| SelectionStart | double | 6.0 | Selection start, clamped into the range first and then aligned to Step (rounding can overshoot, so it is clamped on both sides); write-back uses `SetCurrentValue` so a two-way binding is not detached. NaN reverts to the previous value (DefaultProperty) |
| SelectionEnd | double | 12.0 | Selection end, same rules as `SelectionStart`; with `Maximum=23.75` and `Step=0.5`, shifting to the far end stops at 23.75 rather than 24. NaN reverts to the previous value |
| TickInterval | double | 3.0 | Span between adjacent tick marks; 0 hides ticks, and negative values, NaN and positive infinity all clamp to 0 |
| ShowLabels | bool | true | Whether each tick is labeled with its value underneath |
| Step | double | 0.25 | Smallest granularity a selection edge can land on; anything below 0.0001, plus NaN and infinity, is raised to 0.0001 (`Math.Max` passes NaN through, hence the `!(Step >= 0.0001)` test) |
| ReadOnly | bool | false | Read-only: the selection may only be changed by code, mouse and keyboard are disabled |
| SelectionRange | double | — (computed property) | Length of the selection (SelectionEnd - SelectionStart) |

Constants: `TrackHeight = 6`, `HandleSize = 16`, `PreferredWidth = 420`, `PreferredHeight = 56`. Methods: `ShiftSelection(delta)` moves the whole span (length unchanged), `Select(start, end)` sets the selection in one call. Keyboard: an arrow key steps `Step` (Shift multiplies it by 4), Home/End jump to the endpoints, Tab switches the active edge. The active edge is stored as a `FluentTimeBarEdge` (`Start` / `End`); the enum name and members match the blueprint's public enum of the same name, but it remains internal state and no public property or method takes or returns it.

### Events

| Event | Signature | Description |
| --- | --- | --- |
| SelectionChanged | EventHandler | The selection changed (dragging, keyboard or code assignment all raise it) |

### Examples

```xml
<ui:FluentTimeBar Minimum="0" Maximum="24" TickInterval="3"
                  SelectionStart="9" SelectionEnd="17.5"
                  Step="0.5" Width="480" />
```

## FluentCheckBox

A Fluent check box: derived directly from the native `CheckBox`, a 20 DIP rounded square that draws a tick when checked and a dash in the third state.

### Properties

No new dependency properties; `ThreeState` is the blueprint compatibility alias that reads and writes the same switch as the native `IsThreeState` (false by default) — an ordinary CLR property, not a dependency property, and the native name stays the primary usage. Use the native `IsChecked` (`bool?`, two-way binding by default), `Content`, `IsEnabled`, and so on; the blueprint expresses the three states with a `CheckState` enum while WPF represents them all through the `bool?` of `IsChecked`; the constant `BoxSize = 20` is the side length of the box.

### Events

`CheckedChanged` and `CheckStateChanged` (both `EventHandler`), named to match the blueprint: raised together whenever `IsChecked` changes (the blueprint throws them from the `CheckState` setter; on the WPF side the convergence point is the property-changed callback), including entering or leaving the indeterminate state. Derived classes may override `OnCheckedChanged` / `OnCheckStateChanged`. The native `Checked` / `Unchecked` routed events and the `Command` command remain available.

### Examples

```xml
<ui:FluentCheckBox Content="Accept the user agreement" IsChecked="{Binding Agreed}" />

<ui:FluentCheckBox Content="Select all" IsThreeState="True"
                   IsChecked="{Binding AllSelected}" />
```

## FluentRadioButton

A Fluent radio button: derived directly from the native `RadioButton`, a 20 DIP circular frame plus a solid dot (which narrows while pressed). Grouping follows the WPF rules: exclusive within the same parent container, and across containers use `GroupName` to group explicitly.

### Properties

No new dependency properties. Use the native `IsChecked` (two-way binding by default), `GroupName`, `Content`, and so on; the constant `CircleSize = 20` is the diameter of the outer frame.

### Events

`CheckedChanged` (`EventHandler`), named to match the blueprint: raised after `IsChecked` changes; derived classes may override `OnCheckedChanged(EventArgs)`. The native `Checked` / `Unchecked` routed events and the `Command` command remain available.

### Examples

```xml
<StackPanel>
    <!-- Mutually exclusive inside the same parent container -->
    <ui:FluentRadioButton Content="By day" IsChecked="True" />
    <ui:FluentRadioButton Content="By week" />
</StackPanel>

<StackPanel>
    <!-- Across containers, group explicitly with GroupName -->
    <ui:FluentRadioButton Content="Sound" GroupName="notify" IsChecked="{Binding Sound, Mode=TwoWay}" />
</StackPanel>
<StackPanel>
    <ui:FluentRadioButton Content="Popup" GroupName="notify" />
</StackPanel>
```
