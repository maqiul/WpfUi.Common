# 控件 · 日期时间与颜色

> Language: [English](en/controls-datetime.md) | 简体中文 <!--lang-->

本章覆盖 WpfUi.Common 中日期 / 时间 / 颜色相关的九个控件：`FluentCalendar`、`FluentCalendarDatePicker`、`FluentDatePicker`、`FluentTimePicker`、`FluentDateTimePicker`、`FluentCalendarWithClock`、`FluentColorPicker`、`FluentClock`、`FluentFlipClock`。全部位于命名空间 `WpfUi.Common.Controls`，XAML 前缀统一用 `xmlns:ui="http://schemas.wpfui-common/2026/xaml"`（等价于 `clr-namespace:WpfUi.Common.Controls;assembly=WpfUi.Common`）。

接入只需在 `App.xaml` 合并两本字典（`ControlsDictionary` 里已含 `Themes/Controls/FluentInput.xaml`、`FluentClock.xaml`、`FluentCalendarClock.xaml`、`FluentColor.xaml`）：

```xml
<ui:ThemesDictionary Theme="Light" />
<ui:ControlsDictionary />
```

命名对应关系（蓝本为 WinformUi 的同名控件）：

| 本库控件 | 蓝本控件 | 形态 |
| --- | --- | --- |
| FluentCalendar | FluentCalendar | 内嵌式日历面板（日 / 月 / 年三态） |
| FluentCalendarDatePicker | FluentCalendarDatePicker | 壳子 + 弹出月历 |
| FluentDatePicker | FluentDatePicker | 日 / 月 / 年分段 + 弹出候选 |
| FluentTimePicker | FluentTimePicker | 壳子 + 弹出时 / 分两列 |
| FluentDateTimePicker | 无对应控件 | 壳子 + 弹出月历配时 / 分（可选秒）列，本库补充 |
| FluentCalendarWithClock | FluentCalendarWithClock | 月历 + 表盘 + 时分字段一体 |
| FluentColorPicker | FluentColorPicker | 色块 + 明度条 + Hex 输入 |
| FluentClock | FluentClock | 模拟表盘（展示控件） |
| FluentFlipClock | FluentFlipClock | 翻页卡片（展示控件） |

四个点选式控件 `FluentCalendarDatePicker`、`FluentDatePicker`、`FluentTimePicker`、`FluentDateTimePicker` 都派生自抽象基类 `FluentPickerBase`（继承链 `FluentPickerBase` → `System.Windows.Controls.Control`），壳子绘制、鼠标键盘展开、浮层宿主三件事都在基类，本章末节「FluentPickerBase 公共行为」统一说明，各控件条目只列自己新增的属性与事件。九个控件的取色全部来自主题调色板，`ApplicationThemeManager.Apply(...)` 切换浅 / 深色后立即重绘。

## FluentCalendar

自绘月历：月份标题 + 左右翻页按钮 + 星期行 + 6×7 日期格，对应蓝本 `FluentCalendar`；没有套用 WPF 自带的 `System.Windows.Controls.Calendar`，是纯 `OnRender` 绘制的只读展示 + 点选控件。表头标题可点，在 **日 → 年 → 月 → 日** 三态之间循环，用来把远期年份够到手里。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| DisplayMonth | DateTime | `DateTime.Today`（经 `CoerceMonth` 归一到当月 1 日） | 当前显示的月份。赋任意日期自动收敛为该月 1 日；变化时触发 `DisplayMonthChanged`。标识符 `DisplayMonthProperty`。 |
| SelectedDate | DateTime? | null | 选中的日期，null 表示无选中。赋非空值时把 `DisplayMonth` 翻到该日期所在月份，并触发 `DateSelected`。标识符 `SelectedDateProperty`。 |
| View | FluentCalendarView | `FluentCalendarView.Day` | 显示档位：日网格、月份网格或年份网格。点表头标题按 日 → 年 → 月 → 日 循环，代码也可直接赋值；换档只清悬停态，不动 `SelectedDate`。标识符 `ViewProperty`。 |
| FirstDayOfWeek | DayOfWeek? | null | 每周第一天。null 时取 `CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek`；星期行按此顺序排。标识符 `FirstDayOfWeekProperty`。 |

### 枚举

| 枚举 | 成员 |
| --- | --- |
| FluentCalendarView | `Day`（6×7 日期网格，单箭头翻一月）、`Month`（4×3 月份网格，单箭头翻一年）、`Year`（4×3 年份网格、每页 12 年，单箭头翻一页）。与原生 WPF `Calendar.CalendarMode`、WinUI `CalendarViewMode` 的三态同构。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| DateSelected | `EventHandler` | `SelectedDate` 变化后触发（日态点日期格、点跨月溢出日、代码赋值都算）。年态选年、月态选月只翻档位，不触发本事件。 |
| DisplayMonthChanged | `EventHandler` | `DisplayMonth` 变化后触发（翻页按钮、`GoTo*` 方法、代码赋值、选中跨月日期引起的翻月）。 |

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| GoToPreviousMonth | `public void GoToPreviousMonth()` | 往回翻一个月。 |
| GoToNextMonth | `public void GoToNextMonth()` | 往前翻一个月。 |
| GoToPreviousYear | `public void GoToPreviousYear()` | 往回翻一年，月份不动；日态表头那对 `«` `»` 双箭头走的就是这一步。 |
| GoToNextYear | `public void GoToNextYear()` | 往前翻一年，月份不动。 |
| GoToToday | `public void GoToToday()` | 回到今天所在月份并复位成日态（不改 `SelectedDate`）。 |

### 示例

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

### 备注

- 父级给无限约束时建议尺寸 280×276；`Focusable = false`、`IsTabStop = false`，不参与 Tab 焦点循环。
- 背景铺 `AcrylicBackgroundFillDefaultBrush`；今天画成 `SystemAccentColorPrimary` 实心圆，选中画成同色圆角块，两者文字取 `TextOnAccentPrimaryBrush`；非本月日期用 `TextFillDisabledBrush`，点它会选中该日并翻到那个月。
- 星期行用当前区域的 `ShortestDayNames`；月份标题用当前区域的 "Y" 格式。年态标题显示该页起止年（如 `2016 - 2027`），月态标题显示年份；月名取当前区域的 `AbbreviatedMonthNames`。
- 单元格宽/高上限 44×40 DIP，容器再宽也只是把网格居中，不会拉成巨型格子。
- 三态复用同一块画布：日态 6×7、年/月态 4×3，且年/月态仍给星期行留位，切档时网格不上移，指针不会从格子滑进表头。
- 表头命中区按档位取：日态是 `«`（上一年）`‹`（上月）`›`（下月）`»`（下一年）四处加标题，月/年态只剩 `‹` `›` 两处加标题；步长分别是日态 ±1 月、月态 ±1 年、年态 ±12 年。年态页起始对齐 12 的整倍数，跨年翻页不重不漏。
- 今天 / 本月 / 本年的高亮沿用同一套强调色画法：日态是圆，年/月态同理；选中态优先于今天态。越过 `DateTime.MinValue` / `MaxValue` 的格子既不绘制也不响应命中。
- 蓝本 `FluentCalendar` 只有日态（同样只有一对翻月箭头），三态是本库为「远期日期」有意加的偏离，与 `FluentToast` 右上角堆叠同类。加之前只有翻月箭头，从 2026 走到 2130 要按 104 次；现在点标题进年态、翻 9 页、点 2130、点月、点日即可。
- 因为年/月态不广播 `DateSelected`，三个宿主（`FluentCalendarDatePicker`、`FluentDateTimePicker`、`FluentCalendarWithClock`）的既有语义不变：浮层只在选到日时收起或回写，选年选月期间浮层保持打开。

## FluentCalendarDatePicker

日期选取器（对应蓝本 `FluentCalendarDatePicker`）：自绘圆角壳子 + 右侧日历字形，点开后在下方浮层里放一整块 `FluentCalendar`，选中即回填并收起。派生自 `FluentPickerBase`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDate | DateTime? | null | 选中日期；null 时显示 `PlaceholderText`。代码赋值同样触发 `DateSelected`。标识符 `SelectedDateProperty`。 |
| PlaceholderText | string | `UiText.Get("PickDate")`：中文 `"选择日期"`、其余 `"Pick a date"` | 未选日期时的占位文字，取 `TextPlaceholderBrush` 色。标识符 `PlaceholderTextProperty`。默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」。 |
| DateFormat | string | `"d"` | 已选日期的显示格式（.NET 自定义/标准格式串），按当前区域渲染；null 时退回 `"d"`。标识符 `DateFormatProperty`。 |
| IsDropDownOpen | bool | false | 只读，继承自 `FluentPickerBase`；浮层是否展开。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| DateSelected | `EventHandler` | `SelectedDate` 变化后触发，含浮层里点选与代码赋值。 |

### 示例

```xml
<ui:FluentCalendarDatePicker Width="220" PlaceholderText="选择日期" DateFormat="yyyy-MM-dd" />
```

```csharp
using System;
using WpfUi.Common.Controls;

FluentCalendarDatePicker picker = new FluentCalendarDatePicker();
picker.Width = 220;
picker.PlaceholderText = "选择日期";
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

### 备注

- 无约束时尺寸 200×32（`PreferredShellWidth` / `PreferredShellHeight` 取自基类）。
- 浮层内容是 `FluentCalendar`，打开时把当前 `SelectedDate` 传进去（每次新建，档位从 `Day` 起）；日态点一格才写回并 `CloseDropDown()`，浮层里点标题、选年、选月只翻视图，浮层不收。
- 浮层宽度按内容尺寸（`GetDropDownWidth()` 返回 NaN），不跟壳子等宽。

## FluentDatePicker

分段日期选择器（对应蓝本 `FluentDatePicker`，即 WinUI 的 DatePicker）：壳子里并排「日 / 月 / 年」三段，中间用分隔线划开，点哪段就在该段下方浮出对应候选列表。派生自 `FluentPickerBase`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDate | DateTime | `DateTime.Today`（构造函数再显式写一次当前日） | 选中的日期；变化触发 `DateSelected`。标识符 `SelectedDateProperty`。 |
| YearSpan | int | 50 | 年份候选的上下跨度，候选为「当前选中年份 ± YearSpan」；负值按 0 处理。标识符 `YearSpanProperty`。 |
| IsDropDownOpen | bool | false | 只读，继承自 `FluentPickerBase`。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| DateSelected | `EventHandler` | 候选列表选定新值或代码赋新值导致日期变化时触发。 |

### 示例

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

### 备注

- 无约束时尺寸 260×32，与蓝本一致。
- 候选来源：日 = 当月 `DateTime.DaysInMonth` 天数；月 = 当前区域的 `DateTimeFormat.MonthNames`；年 = `SelectedDate.Year ± YearSpan`。
- 改月或改年时把日夹到目标月份的天数以内（1 月 31 日切到 2 月变 28/29 日），不会出现非法日期。
- 浮层对齐到当前展开的那一段（`DropDownHorizontalOffset` = 该段左缘），宽度取该段宽度，高 ≤ 320、单项高 34。
- 浮层开着时点在另一段上会自动换段重开；点同一段或段间隙则收起。键盘打开默认落在「日」段。

## FluentTimePicker

时间选择器（对应蓝本 `FluentTimePicker`）：壳子里显示 `HH:mm` + 右侧时钟字形，点开浮出「时 / 分」两列候选，底部一对确认（`Checkmark24`）与取消（`Dismiss24`）按钮。派生自 `FluentPickerBase`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedTime | TimeSpan | 构造时的 `DateTime.Now.TimeOfDay` | 选中的时间，只用到时与分；变化触发 `TimeSelected`。标识符 `SelectedTimeProperty`。 |
| IsDropDownOpen | bool | false | 只读，继承自 `FluentPickerBase`。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| TimeSelected | `EventHandler` | `SelectedTime` 变化后触发：点确认提交或代码赋值会触发，点取消、直接关掉浮层不触发。 |

### 示例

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

### 备注

- 无约束时尺寸 160×32（覆写 `PreferredShellWidth` 为 160）。
- 两列各 80 DIP、列间距 4、列表高 260，浮层宽 164，不跟壳子等宽；小时列 `00`–`23`，分钟列 `00`–`59`，均为 24 小时制。
- 与蓝本一致：两列只是暂存，点确认才写回 `SelectedTime`，秒固定归零；点取消不改任何值。
- 显示文本按 `{0:00}:{1:00}` 用当前区域格式化。

## FluentDateTimePicker

日期时间选择器（蓝本 `WinformUi` 无对应控件，属本库补充）：壳子里显示 `2026-12-17 09:30`，点开后浮出「月历 + 时 / 分（可选秒）列」，底部一对确认与取消按钮。派生自 `FluentPickerBase`，与 `FluentTimePicker` 同属「浮层只是暂存、点确认才写回」那一族；壳子由基类的 `OnRender` 自绘，主题字典里没有它的样式。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDateTime | DateTime? | null | 选中的日期与时间；null 表示未选，壳子里显示 `PlaceholderText`。写入时按 `MinDate` / `MaxDate` 收敛，变化触发 `DateTimeSelected`。标识符 `SelectedDateTimeProperty`。 |
| PlaceholderText | string | `UiText.Get("PickDateTime")`：中文 `"选择日期时间"`、其余 `"Pick a date and time"` | 未选值时的占位文字，取 `TextPlaceholderBrush` 色。标识符 `PlaceholderTextProperty`。默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」。 |
| DateFormat | string | `"g"` | 已选值的显示格式（.NET 标准 / 自定义格式串，`g` 即当前区域的「短日期 + 短时间」），按当前区域渲染；null 时退回 `"g"`。标识符 `DateFormatProperty`。 |
| MinDate | DateTime? | null | 最早可选的日期时间；null 表示不设下限。改动后把越界的选中值折回界内。标识符 `MinDateProperty`。 |
| MaxDate | DateTime? | null | 最晚可选的日期时间；null 表示不设上限。与 `MinDate` 写反时按上限收敛。标识符 `MaxDateProperty`。 |
| ShowSeconds | boolean | false | 浮层是否多给一列秒；关掉时确认写回的秒位固定归零。标识符 `ShowSecondsProperty`。 |
| MinuteIncrement | int | 1 | 分钟列的步长（如 15 表示只给 `00 / 15 / 30 / 45`），钳制在 1 到 60。标识符 `MinuteIncrementProperty`。 |
| ConfirmText | string | `UiText.Confirm`：中文 `"确定"`、其余 `"OK"` | 确认按钮文字，在打开浮层时写入按钮内容。默认值按宿主 UI 文化取词。标识符 `ConfirmTextProperty`。 |
| CancelText | string | `UiText.Cancel`：中文 `"取消"`、其余 `"Cancel"` | 取消按钮文字。默认值同样按宿主 UI 文化取词。标识符 `CancelTextProperty`。 |
| IsDropDownOpen | boolean | false | 只读，继承自 `FluentPickerBase`；浮层是否展开。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| DateTimeSelected | `EventHandler` | `SelectedDateTime` 变化后触发：点确认写回、代码赋值、`Clear()` 都算；点取消、按 Esc 或点到浮层外不触发。值越界被折回界内时同样触发（事件在折回后的赋值链上抛）。 |

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| Clear | `public void Clear()` | 收起浮层并把选中值置空、回到占位文字；本就未选时不动作（不抛事件）。 |

### 示例

```xml
<ui:FluentDateTimePicker Width="240"
                         MinDate="2026-01-01"
                         MaxDate="2026-12-31"
                         MinuteIncrement="15"
                         ShowSeconds="False" />

<ui:FluentDateTimePicker DateFormat="yyyy-MM-dd HH:mm" PlaceholderText="到场时间" />
```

```csharp
FluentDateTimePicker picker = new FluentDateTimePicker();
picker.Width = 240;
picker.MinuteIncrement = 15;
picker.MinDate = new DateTime(2026, 1, 1);
picker.MaxDate = new DateTime(2026, 12, 31, 18, 0, 0);
picker.DateTimeSelected += OnDateTimePicked;

picker.SelectedDateTime = new DateTime(2026, 12, 17, 9, 30, 0);   // 代码赋值也会抛事件
picker.Clear();                                                    // 回到占位文字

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

### 备注

- 无约束时尺寸 240×32（覆写 `PreferredShellWidth` 为 240，高度取基类的 `FluentMetrics.ControlHeight`）。
- 浮层宽度按内容尺寸（`GetDropDownWidth()` 返回 NaN），不跟壳子等宽：左列是 280 宽的 `FluentCalendar`，右列是时 / 分（可选秒）列表，单列宽 56、高 236、列间距 4；底部两个按钮各 78×30、彼此间距 8、与内容区隔 8。
- 右侧字形用 `SymbolRegular.CalendarClock24`（16 DIP，`TextFillSecondaryBrush`），文字左缩 12、右让出 28 给字形，超宽省略。
- 与 `FluentTimePicker` 一致：浮层里的一切只是暂存。点「确认」才写回 `SelectedDateTime`；点取消、按 Esc、点浮层外都不改动选中值。收起时丢掉浮层部件引用（`OnDropDownClosed`），下次打开按最新值重建。
- 打开前把暂存值对齐到当前选中值（未选则取 `DateTime.Now`）与分钟步长，并按 `MinDate` / `MaxDate` 收敛。在浮层里点月历或换时 / 分 / 秒，其余列立刻同步（内部 `_syncing` 标志屏蔽回环），被夹过的部分当场可见。
- 区间收敛分两步：先挪「日」（日期越界时换成边界日、保留原时刻，超出 `DateTime.MaxValue` 时压到其本身），再夹整体时刻；`MinuteIncrement` 落在两格之间的当前分钟取下一格的下界。小时列固定 `00`–`23`（24 小时制），秒列 `00`–`59`，数字按当前区域两位补零。
- 键盘：`Space` / `Enter` / `F4` 打开浮层、`Esc` 收起（继承基类）；浮层未开且已有选中值时，`Delete` 或 `Backspace` 直接清空。
- 与 `FluentCalendarWithClock` 的分工：那个是展开在界面上的一体式面板（月历 + 表盘 + 时分字段，适合编辑区），这个是一条输入框，适合表单里紧凑地收一个日期时间；两者都不依赖 `System.Windows.Controls.DatePicker`。

## FluentCalendarWithClock

日期时间一体选择器（对应蓝本 `FluentCalendarWithClock`）：左一整块 `FluentCalendar`，右列是 `FluentClock` 表盘 + 时/分两个步进字段 + 可选的确认/取消按钮。模板化控件（`DefaultStyleKey` 指向自身，样式在 `Themes/Controls/FluentCalendarClock.xaml`），不派生自 `FluentPickerBase`，没有浮层。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDateTime | DateTime | `DateTime.Today`（构造时写入） | 选中的日期与时间。写入时按 `MinDate` / `MaxDate` 只夹日期部分、时间原样保留；变化触发 `SelectedDateTimeChanged`。依赖属性以 `RegisterReadOnly` 注册（`SelectedDateTimePropertyKey` / `SelectedDateTimeProperty`），代码走 CLR 属性赋值，XAML 与绑定按单向输出使用。 |
| MinDate | DateTime | 1900-01-01 | 最早可选日；改动后把越界的选中值折回界内并补抛一次变化。标识符 `MinDateProperty`。 |
| MaxDate | DateTime | 2100-12-31 | 最晚可选日；语义同 `MinDate`。标识符 `MaxDateProperty`。 |
| ShowClock | bool | true | 是否显示右列（表盘 + 时分字段）；关闭后只剩月历，列间距同时收到 0。 |
| ShowConfirmButtons | bool | true | 是否显示确认 / 取消一行按钮。 |
| SelectTimeOnConfirm | bool | true | 表盘指针是否指向选中时间。true → 内部 `FluentClock.UseSystemTime = false`；false → 表盘回落走系统时钟，仅展示，不写回 `SelectedDateTime`。 |
| ConfirmText | string | `UiText.Confirm`：中文 `"确定"`、其余 `"OK"` | 确认按钮文字，写入模板部件 `PART_Confirm` 的内容。默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」。 |
| CancelText | string | `UiText.Cancel`：中文 `"取消"`、其余 `"Cancel"` | 取消按钮文字，写入模板部件 `PART_Cancel` 的内容。默认值同样按宿主 UI 文化取词。 |
| ActiveField | int | 0 | 当前高亮的字段：0 无、1 时、2 分（对应蓝本 `_activeField`）。点字段、点箭头、滚轮都会置位，样式触发器据此画强调色描边。 |
| VisibleMonth | DateTime | `DateTime.Today`（构造时写入当月 1 日） | 只读依赖属性（`VisibleMonthPropertyKey`），当前显示的月份；属性面板隐藏。 |
| HourText | string | `"00"` | 只读，时字段的两位补零显示文本（不变区域）。 |
| MinuteText | string | `"00"` | 只读，分字段的两位补零显示文本（不变区域）。 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectedDateTimeChanged | `EventHandler` | 选中日期或时间发生变化后触发（默认事件，`DefaultEvent` 亦指向它）。 |
| Confirmed | `EventHandler` | 按下确认按钮或按回车时触发。 |
| Cancelled | `EventHandler` | 按下取消按钮时触发。 |

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| PreviousMonth | `public void PreviousMonth()` | 往回翻一月；目标整月都落在 MinDate / MaxDate 界外时不动。 |
| NextMonth | `public void NextMonth()` | 往前翻一月；钳位规则同上。 |
| SelectToday | `public void SelectToday()` | 跳到今天并保留当前时间部分。 |
| AddHours | `public void AddHours(int hours)` | 加减小时，跨日时同步挪选中日（增量 0 时直接返回）。 |
| AddMinutes | `public void AddMinutes(int minutes)` | 加减分钟，跨小时与跨日依次进位。 |
| OnApplyTemplate | `public override void OnApplyTemplate()` | 取模板部件并接事件；自定义模板后需保证仍被调用。 |

模板部件常量（均为 `public const string`）：`PartCalendar` = `PART_Calendar`、`PartClock` = `PART_Clock`、`PartHourField` = `PART_HourField`、`PartMinuteField` = `PART_MinuteField`、`PartHourUp` / `PartHourDown` / `PartMinuteUp` / `PartMinuteDown`、`PartConfirm` = `PART_Confirm`、`PartCancel` = `PART_Cancel`。尺寸常量：`PreferredWidth` = 460、`PreferredHeight` = 320、`PreferredMinimumSize` = 320×240（构造函数同时写入 `MinWidth` / `MinHeight`）。

### 示例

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

### 备注

- 键盘：左 / 右 = 翻月，上 / 下 = 按当前 `ActiveField` 步进时或分，回车 = 触发 `Confirmed`。`Focusable = true` 但 `IsTabStop = false`，不占 Tab 序；点日历或字段时控件手动夺焦点。
- 内部把月历的选中日与可见月、表盘的显隐开关与时间、按钮文字统一由 `SyncParts()` 推进模板部件，并用 `_syncing` 标志屏蔽回环。
- 蓝本会把界外日格画灰，本库 `FluentCalendar` 没有最小/最大日概念，界外日仍可点，点完由本控件收敛到边界；需要严格禁点请配合 `MinDate` / `MaxDate` 自行限制可见月。
- 禁用态由样式触发器整块降到 50% 不透明度。

## FluentColorPicker

取色器（对应蓝本 `FluentColorPicker`）：色相 × 饱和度色块、明度条、Hex 输入框与预览色块，鼠标拖动 + 键盘微调。模板化控件（样式在 `Themes/Controls/FluentColor.xaml`），无浮层、无预设色板与「最近使用」（蓝本亦无）。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Color | System.Windows.Media.Color | `#FFFF0000`（即 255,0,0） | 当前颜色，双向绑定默认（`BindsTwoWayByDefault`）。设入颜色的 alpha 被保留，拖动色块/明度条只改 RGB。变化时回写 HSV 三项并触发 `ColorChanged`。标识符 `ColorProperty`。 |
| Hue | double | 0 | 色相 0..360，双向绑定默认；赋值按取模折回区间。与 `Color` 双向同步。标识符 `HueProperty`。 |
| Saturation | double | 1 | 饱和度 0..1，双向绑定默认，超出自动夹取。标识符 `SaturationProperty`。 |
| Value | double | 1 | 明度 0..1，双向绑定默认，超出自动夹取。标识符 `ValueProperty`。 |

控件继承 `Control` 的 `Background`：非空时按 `ControlCornerRadius`（4 DIP）圆角铺一层底；默认样式不预设背景，需要卡片底时自行设成主题画刷令牌。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| ColorChanged | `EventHandler` | `Color` 或 HSV 三项任一路径落定后触发（拖动、键盘、Hex 提交、代码赋值都会）。 |

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| HsvToRgb | `public static Color HsvToRgb(double hue, double saturation, double value)` | HSV → 不透明 RGB；色相取模折到 0..360，饱和度/明度夹到 0..1。 |
| RgbToHsv | `public static void RgbToHsv(Color color, out double hue, out double saturation, out double value)` | RGB → HSV；alpha 不参与换算。 |
| TryParseHex | `public static bool TryParseHex(string text, out Color color)` | 解析 Hex 文本（可省 `#`，必须六位），失败返回 false。 |
| OnApplyTemplate | `public override void OnApplyTemplate()` | 接管 `PART_HexBox`（`FluentTextBox`），置 `MaxLength = 7` 并订阅回车/失焦提交。 |

受保护成员（自定义样式或派生时可读）：`SpectrumRect` / `ValueRect` / `SwatchRect` 三个命中矩形、`DragMode`（0 空闲、1 色块、2 明度条）、常量 `DragNone` / `DragSpectrum` / `DragValue`，并可覆写 `OnColorChanged(EventArgs)`。公开常量：`PreferredWidth` = 260、`PreferredHeight` = 264、`PartHexBox` = `PART_HexBox`。

### 示例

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

// 反向：从 HSV 组色写回
Color mixed = FluentColorPicker.HsvToRgb(210.0, 0.85, 0.74);
picker.Color = mixed;
```

### 备注

- 无约束时建议尺寸 260×264；样式给 `MinWidth` / `MinHeight` = 160，保证底部 104 的明度条 + 色块 + Hex 输入不被压掉。
- 几何取值与蓝本一致：四边留 8，底部预留 104，明度条高 16、距底 88，预览色块 32×32、距底 56，色块由 64 列「白 → 该列纯色」竖向渐变拼成（相对坐标，尺寸变化不必重算）。
- Hex 输入只在失焦与回车时提交；文本非法（长度不是六位）时回退为当前色，不抛错。提交写入的仍是 `#RRGGBB` 六位，原 alpha 保留。
- 键盘微调：左 / 右调色相（步长 1，按住 Shift 为 10），上 / 下调饱和度、PageUp / PageDown 调明度（步长 0.01，Shift 为 0.05），Home / End 把明度置 0 / 1。
- 色块指针是内圈浅（`TextFillInverseBrush`）、外圈深（`TextFillPrimaryBrush`）的双环，落在任何颜色上都可见；禁用态只把明度条滑块换成 `ControlFillDisabledBrush`，其余元素颜色不变。

## FluentClock

模拟表盘时钟（对应蓝本 `FluentClock`）：强调色外环、60 条刻度、12/3/6/9 四个方位数字、时分秒三针与可选数字行。展示控件而非输入控件，不响应鼠标与键盘；需要用户选时间请用 `FluentTimePicker` 或 `FluentCalendarWithClock`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Time | DateTime | 构造时的 `DateTime.Now` | 指针所指时间。外部赋值会把 `UseSystemTime` 置 false（脱离系统时钟），计时器自己写入的值不算赋值；变化触发 `TimeChanged`。标识符 `TimeProperty`。 |
| UseSystemTime | bool | true | 是否跟随 `DateTime.Now`；置 true 立即对齐当前系统时间并按下述间隔重启走字表。 |
| ShowSeconds | bool | true | 是否画秒针（强调色）；关掉后走字间隔回到 1000ms。 |
| SweepSeconds | bool | false | 秒针平滑扫动还是每秒一跳；为 true 且 `ShowSeconds` 为 true 时间隔降到 60ms，绘制用到毫秒部分。 |
| ShowNumerals | bool | true | 环内是否画 12、3、6、9 四个数字。 |
| ShowDigital | bool | true | 表盘下方是否再写一行数字时间；开启时底部预留 28 DIP（影响测量）。 |
| Is24Hour | bool | true | 数字行制式：true 为 `HH:mm:ss` / `HH:mm`，false 为 `hh:mm:ss tt` / `hh:mm tt`；不影响指针角度。 |
| RingThickness | double | 3.0 | 强调色外环粗细（DIP）；负值夹为 0，0 即不画环。 |

公开常量：`SystemTickMilliseconds` = 1000、`SweepTickMilliseconds` = 60、`PreferredWidth` = 180、`PreferredHeight` = 200、`DigitalReserved` = 28、`MinimumDiameter` = 40。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| TimeChanged | `EventHandler` | 显示时间往前走一格或被判赋值时触发（`DefaultEvent`）。 |

### 示例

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

// 接管时间源：赋值即脱离系统时钟，适合倒计时与演示
clock.Time = new DateTime(2026, 12, 10, 15, 4, 30);

// 恢复跟随系统时钟并改用平滑秒针
clock.UseSystemTime = true;
clock.SweepSeconds = true;

private void OnClockTimeChanged(object sender, EventArgs e)
{
    FluentClock source = (FluentClock)sender;
    Console.WriteLine(source.Time.ToString("T"));
}
```

### 备注

- 蓝本的 WinForms `Timer` 换成 `DispatcherTimer`；`Focusable = false`，无 Tab 焦点。
- 走字表只在「`UseSystemTime` 为真 + 已加载 + 可见 + 启用」四条件齐备时运行，`Unloaded` 停表并退订主题事件。
- 表盘为正方形（直径 = 可用短边，下限 40 DIP），在控件内居中；数字行以标题字号水平居中画在表盘下方。
- 时针与分针按秒连续推进，不是整分跳变；针尾反向拖出约 16% 针长，两端圆头。
- 表盘面取 `ControlAltFillSecondaryBrush`（禁用取 `ControlAltFillDisabledBrush`），刻度取 `TextFillTertiaryBrush`、四分位刻度与数字、时分针取 `TextFillPrimaryBrush`，秒针与外环取 `AccentFillDefaultBrush`；禁用态下这几处文字色统一换成 `TextFillDisabledBrush`，秒针与外环换成 `AccentFillDisabledBrush`。

## FluentFlipClock

翻页时钟（对应蓝本 `FluentFlipClock`）：每位数字一张卡片，数值变化时上半页沿折痕向下折落（split-flap）。同为展示控件；接管 `Time` 后可驱动倒计时或任意数据源。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Time | DateTime | 构造时的 `DateTime.Now` | 卡片显示的时间。外部赋值会把 `UseSystemTime` 置 false 并立刻推进卡片；计时器自身写入不算赋值。标识符 `TimeProperty`。 |
| UseSystemTime | bool | true | 卡片是否跟随 `DateTime.Now`，每秒一次；置 true 立即对齐系统时间。 |
| ShowSeconds | bool | true | 是否显示秒位卡片：开为 6 张、关为 4 张（影响测量）。 |
| Is24Hour | bool | true | 小时卡跑 00–23 还是 12 小时制（01–12，右侧再画 AM / PM，影响测量）。 |
| DigitSize | Size | 46×66 | 单张数字卡宽高（DIP）；赋值时宽不小于 16、高不小于 24。 |
| FlipDuration | int | 320 | 一页折下耗时（毫秒）；0 表示直接换字不动画，负值夹为 0。 |
| CardBackground | Brush | null | 卡片表面画刷；null 跟随主题的 `ControlStrongFillDefaultBrush`（对应蓝本的 `Color.Empty`）。 |
| CardForeground | Brush | null | 数字画刷；null 时按合成后的卡片亮度自动选深墨 / `TextOnAccentPrimaryBrush`。 |

只读 CLR 属性：`DigitCount`（= `ShowSeconds` ? 6 : 4）、`IsFlipping`（折页动画是否进行中）。公开常量：`SystemTickMilliseconds` = 1000、`FlipTickMilliseconds` = 15、`MaximumDigits` = 8、`PreferredWidth` = 320、`PreferredHeight` = 92、`MinimumDigitWidth` = 16、`MinimumDigitHeight` = 24。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| TimeChanged | `EventHandler` | 卡片上的数字组合发生变化时触发，不等动画结束；六位数字全没变（例如只改毫秒）不触发。 |

### 示例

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

// 外部驱动 10 分钟倒计时：先接管时间源，再自行推进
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

### 备注

- 无约束时建议尺寸取 320×92 与内容自然宽（`DigitSize`、分隔列 14、卡片间隙 4、AM/PM 列 30 之和）的较大者；卡片行整体在控件内水平垂直居中，控件窄于内容时两端被裁切。
- `Focusable = false`，不响应鼠标与键盘。
- 两张 `DispatcherTimer`：走字表 1000ms（仅在 `UseSystemTime` + 已加载 + 可见 + 启用时运行），动画表 15ms（只在有卡片正在折时启动，全部落定自动停止）。
- 折叠进度按三次缓出 `1 - (1 - t)^3` 推进；动画中途把 `FlipDuration` 改成 0 会停表并整行直接落定。
- 每位卡片独立跟踪数字与进度：同一对里只有变化的那一位会折，另一位不动；改 `ShowSeconds` 或 `Is24Hour` 会重置内部数字缓存，下一帧按新布局直接落定，不播动画。
- 卡片由静态上半、静态下半、活动页片与一条折痕线组成，页片随折叠程度叠加阴影；折痕线取墨色约 47% 不透明度，禁用态下数字同样降透明度。
- 12 小时制下 AM / PM 由底层 `Time.Hour < 12` 决定，与卡片上显示的数字无关；午夜在卡片上显示为 12。

## FluentPickerBase 公共行为

`FluentCalendarDatePicker`、`FluentDatePicker`、`FluentTimePicker`、`FluentDateTimePicker` 四者的壳子与浮层都来自抽象基类 `WpfUi.Common.Controls.FluentPickerBase`（继承 `System.Windows.Controls.Control`，`[ToolboxItem(false)]`）。

### 公共属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsDropDownOpen | bool | false | 只读；浮层是否展开。 |

继承 `Control` 后可用的通用属性（`Width` / `Height` / `Margin` / `IsEnabled` / `Foreground` 等）照常可用；基类静态构造把 `Cursor` 元数据覆盖为 `Cursors.Arrow`，构造函数把 `FontFamily` / `FontSize` 分别引用到 `UiTextFontFamily` / `BodyFontSize` 令牌，并在 `Loaded` / `Unloaded` 上挂退 `ApplicationThemeManager.ThemeChanged`。

### 壳子绘制（受保护）

| 成员 | 说明 |
| --- | --- |
| `DrawShellFill` | 三档填充：禁用 → `ControlFillDisabledBrush`，悬停或浮层展开 → `ControlFillSecondaryBrush`，常态 → `ControlFillDefaultBrush`，圆角 `ControlCornerRadius`（4 DIP）。 |
| `DrawShellBorder` | 立体描边 `FluentPainting.DrawElevationBorder`，宽 `ControlBorderThickness`（1 DIP）。 |
| `DrawShellFocus` | 键盘聚焦（且浮层未开）时壳子外圈补一层 `FluentPainting.DrawFocusVisual` 焦点框；鼠标点击不画。 |
| `DrawText` / `DrawGlyph` | 矩形内垂直居中画文字（超宽省略，可选字重）/ 画内嵌图标字形。 |
| `Palette` / `ShellRect` / `IsPointerOver` | 当前调色板、壳子包围盒（内缩半像素让 1 像素描边压在像素边界上）、指针是否悬停。 |
| `PreferredShellWidth` / `PreferredShellHeight` | 无限约束下的首选尺寸，默认 200 × `FluentMetrics.ControlHeight`（32）；`FluentDatePicker` 覆写为 260、`FluentTimePicker` 为 160、`FluentDateTimePicker` 为 240。 |

### 浮层（Popup）行为

| 项 | 取值 | 说明 |
| --- | --- | --- |
| 承载 | `System.Windows.Controls.Primitives.Popup` | `Placement = Bottom`、`VerticalOffset = 4`、`StaysOpen = false`、`AllowsTransparency = true`、`Focusable = false`；点浮层外任意处自动关闭。 |
| 表面 | 一层 `Border` | 背景 `SolidBackgroundFillQuarternaryBrush`（浅 `#FFFFFF`、深 `#2C2C2C` 的不透明令牌，源文件拼写即为 Quarternary）；描边 `CardElevationBorderBrush`、宽 `ControlBorderThickness`、圆角 `OverlayCornerRadius`（8 DIP）、`SnapsToDevicePixels = true`。半透明卡底会透出下面的页面内容，库内浮层统一改用这枚不透明令牌。 |
| 内边距 | `DropDownPadding`，默认 `Thickness(4)` | 与蓝本弹层 4px 内边距一致。 |
| 宽度 | `Math.Max(ActualWidth, GetDropDownWidth())` | `GetDropDownWidth()` 默认返回控件宽；`FluentCalendarDatePicker` 与 `FluentDateTimePicker` 返回 NaN（按内容），`FluentTimePicker` 返回 164。 |
| 水平偏移 | `DropDownHorizontalOffset`，默认 0 | `FluentDatePicker` 用它对齐到当前展开的那一段。 |
| 打开 | 鼠标左键按下后在原处松手 / `Space` / `Enter` / `F4` | 按住后拖出控件再松手不算点开。 |
| 关闭 | `Escape`、再次点击同一段/壳子、点浮层外 | 浮层已开时又点控件：先就地收起，避免 Popup 的异步关闭把这次点击又弹回来。 |
| 状态 | `CloseDropDown()` 就地清状态 | `Popup.Closed` 要等消息泵走完才发，选完条目立刻读 `IsDropDownOpen` 需要这个同步语义。 |

派生扩展点：`CreateDropDownContent()`（抽象，返回 null 表示本次不打开）、`GetDropDownWidth()`、`DropDownHorizontalOffset`、`DropDownPadding`、`PrepareDropDown()`、`ShouldReopenDropDown(Point)`、`OnDropDownClosed()`、`OpenDropDownCore()` / `CloseDropDown()`，以及 `CreateOptionList(double itemWidth, double height)` —— 造一个条目样式引用 `FluentSuggestionItemStyle` 的单列 `ListBox`，与自动建议框同款观感。
