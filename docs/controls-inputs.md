# 控件 · 输入

> Language: [English](en/controls-inputs.md) | 简体中文 <!--lang-->

本文档覆盖 WpfUi.Common(`WpfUi.Common.Controls` 命名空间)中文本输入、数值输入与选择类控件的属性、事件和用法,所有 API 均与源码逐条一致。XAML 示例统一使用命名空间:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

## 继承关系与公共约定

| 控件 | 基类 | 说明 |
| --- | --- | --- |
| FluentTextBox | System.Windows.Controls.TextBox | 本文共享属性的源头 |
| FluentMaskedTextBox | FluentTextBox | 继承全部文本框属性 |
| FluentNumberBox | FluentTextBox | 同上 |
| FluentAutoSuggestBox | FluentTextBox | 同上 |
| FluentSearchBar | TextBox | 独立注册同名共享属性 |
| FluentPasswordBox | Control | 组合结构(外壳 + 内嵌编辑框) |
| FluentPinBox | FluentPasswordBox | 继承密码框全部属性 |
| FluentRichTextBox | RichTextBox | 自成一套 |
| FluentComboBox | ComboBox | ItemsControl/Selector 体系 |
| FluentCheckComboBox | ItemsControl | 多选,不走 Selector |
| FluentSlider | Slider | RangeBase 体系 |
| FluentRangeSlider | Control | 自绘 |
| FluentTimeBar | Control | 自绘 |
| FluentCheckBox | CheckBox | 仅 `ThreeState` 别名,无新增依赖属性 |
| FluentRadioButton | RadioButton | 无新增属性 |

数据绑定约定:绑定入口以 WPF 原生属性为准,蓝本 WinformUi 的 `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` 在 `FluentComboBox` 与 `FluentCheckComboBox` 上保留同名别名,`FluentAutoSuggestBox` 保留 `Items` 别名,其余输入控件不设别名。别名只为平移蓝本代码而存在,原生名仍是主用法。与蓝本的对应关系:

| WinformUi | WpfUi.Common |
| --- | --- |
| DataSource | `ItemsSource`(FluentComboBox / FluentCheckComboBox / FluentAutoSuggestBox);前两者另有同名 `DataSource` 别名,FluentAutoSuggestBox 的别名是 `Items` |
| DisplayMember | `DisplayMemberPath`(ItemsControl 系)/ `TextMemberPath`(FluentAutoSuggestBox);FluentComboBox / FluentCheckComboBox 另有同名 `DisplayMember` 别名 |
| ValueMember | `SelectedValuePath`(FluentComboBox)/ `ValueMemberPath`(FluentCheckComboBox);两者均有同名 `ValueMember` 别名 |
| DataMember | FluentComboBox / FluentCheckComboBox 的同名属性,数据源是 DataSet 时按表名选表;其余控件未保留 |

别名共用 `FluentListBinding.Resolve` / `ReadValue` 一套口径:`DataSource` 接受普通 `IEnumerable`、`IListSource`,以及反射展开的 `DataTable` / `DataSet` + `DataMember`(取 `Tables[name].DefaultView`,表名不存在即按没命中处理,退回其它解析路径);取字先按 CLR 属性反射、失败再走 `TypeDescriptor`,所以 `DataRowView` 这种动态列也能取到值。本库不引 `System.Data`,`DataTable` / `DataSet` 全程走反射。

## FluentTextBox

Fluent 单行文本框:直接继承原生 `TextBox`,补上占位文字、前导图标与圆角外壳,取色覆盖常态/悬停/聚焦/禁用四态,聚焦时显示 2px 强调色下划线;多行请设 `AcceptsReturn="True"`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | 占位文字;文本为空时显示,不参与 Text 取值 |
| Icon | IconElement | null | 前导图标;XAML 可直接写符号名字符串(如 `Icon="Search24"`),经 `IconElement.CoerceIcon` 强制转换;为空不占位 |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | 外壳圆角,默认取度量令牌 |

另继承原生 `TextBox` 的 `Text`、`MaxLength`、`AcceptsReturn`、`AcceptsTab`、`IsReadOnly`、`TextAlignment`、`VerticalScrollBarVisibility` 等全部属性;绑定 `Text` 默认为双向(`UpdateSourceTrigger=LostFocus`,实时刷新需显式写 `UpdateSourceTrigger=PropertyChanged`)。

### 事件

无自定义事件,使用原生 `TextChanged`、`PreviewTextInput`、`KeyDown` 等路由事件。

### 示例

```xml
<ui:FluentTextBox PlaceholderText="搜索" MaxLength="32" Icon="Search24" Width="240" />

<ui:FluentTextBox AcceptsReturn="True" MinHeight="96"
                  VerticalScrollBarVisibility="Auto"
                  Text="{Binding Notes, UpdateSourceTrigger=PropertyChanged}" />
```

## FluentPasswordBox

Fluent 密码框。WPF 的 `PasswordBox` 是密封类无法继承,因此采用「外壳 + 内嵌原生编辑框」的组合结构:明文只通过 `Password` 属性进出,掩码显示由内部控件负责(WPF 固定用圆点,不支持自定义掩码字符);右侧眼睛按钮切换明文/掩码,两种显示模式共用同一个 `Password`,切换不丢内容。外壳本身不吃焦点,Tab 与点击焦点落在当前可见的内部编辑框上。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Password | string | "" | 明文密码;默认双向绑定,赋值同步刷新内部输入框 |
| HasPassword | bool | false | 当前是否已输入内容(只读依赖属性,供模板/触发器用) |
| MaxLength | int | 0 | 最大可输入字符数;0 表示不限制,转发给内部密码框。负数与 `int.MinValue` 一律按 0 处理(原生密码框不接受负长度,会直接抛异常) |
| ShowRevealButton | bool | true | 是否显示右侧眼睛按钮 |
| IsPasswordRevealed | bool | false | 是否明文显示;只换显示方式,Password 不变;默认双向绑定 |
| PlaceholderText | string | "" | 占位文字 |
| Icon | IconElement | null | 前导图标,同 FluentTextBox |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | 外壳圆角 |

模板部件:`PART_PasswordBox`(内嵌原生 PasswordBox)、`PART_RevealBox`(明文编辑框)、`PART_RevealButton`(眼睛按钮)。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| PasswordChanged | EventHandler | Password 变化后触发(键入、代码赋值、清空都会) |

### 示例

```xml
<ui:FluentPasswordBox PlaceholderText="输入密码" MaxLength="16"
                      Password="{Binding UserPassword}" />
```

```csharp
FluentPasswordBox box = new FluentPasswordBox();
box.ShowRevealButton = false;
box.PasswordChanged += delegate
{
    loginButton.IsEnabled = box.HasPassword;
};
box.MoveFocusToText();   // 把键盘焦点交给当前可见的内部编辑框
box.Clear();             // 清空密码
```

## FluentMaskedTextBox

带 Fluent 外壳的掩码输入框,继承 FluentTextBox。WPF 没有 WinForms 的原生 MaskedTextBox,掩码由本控件自行实现:按掩码位逐个校验、字面量自动占位、退格跳过字面量。适合电话、日期、邮编等字符位置和格式固定的输入。

### 掩码语法

| 写法 | 含义 |
| --- | --- |
| `0` | 必填数字(0-9) |
| `9` | 可选数字(允许空格) |
| `#` | 可选数字,且允许 `+` / `-` |
| `L` | 必填字母 |
| `?` | 可选字母(允许空格) |
| `A` | 必填字母或数字 |
| `a` | 可选字母或数字(允许空格) |
| `&` | 必填任意非空白字符 |
| `C` | 可选任意字符 |
| `<` / `>` | 把其后的位转成小写 / 大写,连字面量里的字母一起转 |
| `\x` / `|x` | 转义:把下一个字符当字面量(如 `\9`、`|0000`) |
| `x{n}` | 把前一位重复 n 次,`0{4}` 等价于 `0000` |
| 其余字符 | 按字面量显示 |

类型校验由 `ValidatingType` + `Culture` 提供,结果走 `TypeValidationCompleted` 事件(与蓝本同名)。两处刻意与蓝本不同:`Text` 始终是「提示字符 + 字面量」的定宽形态(蓝本的 `Text` 会随 `TextMaskFormat` 变长短),光标才能与掩码位一一对应;蓝本的 `PasswordChar` / `UseSystemPasswordChar` 依赖原生文本框的回显能力,WPF 文本框没有,需要密码回显请用 `FluentPasswordBox`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Mask | string | ""(null 规范化为空串) | 掩码定义,如 `000-0000`、`(000) 000-0000`、`>LLLL \9` |
| PromptChar | char | '_' | 未填写位置的提示字符;字母、数字、正负号与空白不能用(与蓝本同源约束) |
| BeepOnError | bool | false | 拒绝非法输入时是否响铃 |
| TextMaskFormat | MaskFormat | ExcludePrompt | MaskedText 的取法:是否含提示字符/字面量(枚举 ExcludePrompt、IncludePrompt、ExcludePromptAndLiterals、IncludePromptAndLiterals) |
| CutCopyMaskFormat | MaskFormat | ExcludePromptAndLiterals | 复制/剪切写入剪贴板的口径,蓝本同名同默认值 |
| AsciiOnly | bool | false | 只接受 ASCII 字符 |
| SkipLiterals | bool | true | 输入时是否自动跳过字面量;关掉后字面量也要照着敲,敲错即拒绝 |
| InsertKeyMode | MaskInsertKeyMode | Insert | `Insert` 把后面的内容后移一格(末位被挤掉),`Overwrite` 只顶掉当前位 |
| ResetOnPrompt | bool | true | 敲入提示字符时清空该掩码位 |
| ResetOnSpace | bool | false | 该位不接受空格时,敲空格是否等价于清空 |
| AllowPromptAsInput | bool | true | 提示字符能否作为输入被接受;关掉后按非法拒绝 |
| RejectInputOnFirstFailure | bool | true | 一次输入多个字符时,撞到第一个非法字符就整串不再往下走;关掉则跳过非法字符继续填 |
| ValidatingType | Type | null | 填齐后要校验成的类型(数值、日期、枚举、Guid 及任何有 TypeConverter 的类型) |
| Culture | CultureInfo | null | 类型校验用的区域设置,为空用 `CultureInfo.CurrentCulture` |
| MaskCompleted | bool | —(计算属性) | 所有必填位是否已填完 |
| MaskFull | bool | —(计算属性) | 必填位与可选位是否全部填写 |
| MaskedText | string | —(计算属性) | 按当前 TextMaskFormat 取掩码内容 |

继承 FluentTextBox 的 `PlaceholderText` / `Icon` / `CornerRadius` 与原生 `TextBox` 全部属性。业务取值请读 `MaskedText`,不要读 `Text`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| MaskInputRejected | EventHandler&lt;MaskInputRejectedEventArgs&gt; | 输入被某一位拒绝;参数含 `Position`(掩码位下标)与 `RejectionHint`(MaskRejection:Success、InvalidCharacter、EndOfStringReached、DeadCharacter) |
| MaskChanged | EventHandler | `Mask` 变更后派发,蓝本同名 |
| TypeValidationCompleted | EventHandler&lt;TypeValidationEventArgs&gt; | 设了 `ValidatingType` 时,每次输入完成与焦点离开各派发一次;参数含 `IsValid`、`TypedObject`、`Text`、`ErrorMessage`,蓝本同名同字段 |

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| ValidateText | `object ValidateText()` | 蓝本同名方法:必填位没填齐返回 `null`,填齐则按当前 `TextMaskFormat` 返回 `MaskedText`。返回装箱的 `object` 以对齐蓝本签名,蓝本里那套判空逻辑可原样搬。 |

### 示例

```xml
<ui:FluentMaskedTextBox Mask="(000) 000-0000" PromptChar="_"
                        PlaceholderText="电话" Width="200" />
```

```csharp
FluentMaskedTextBox date = new FluentMaskedTextBox();
date.Mask = "00/00/0000";
date.MaskInputRejected += delegate(object sender, MaskInputRejectedEventArgs e)
{
    errorText.Text = "位置 " + e.Position + " 输入不合法";
};
string value = date.MaskedText;   // 按 TextMaskFormat 取业务值
```

```csharp
// 类型校验:填齐后按区域把掩码值转成 DateTime,转不过就取 ErrorMessage
FluentMaskedTextBox birthday = new FluentMaskedTextBox
{
    Mask = "00/00/0000",
    ValidatingType = typeof(DateTime),
    Culture = CultureInfo.InvariantCulture
};
birthday.TypeValidationCompleted += delegate(object sender, TypeValidationEventArgs e)
{
    hint.Text = e.IsValid ? "日期合法: " + ((DateTime)e.TypedObject).ToString("yyyy-MM-dd") : e.ErrorMessage;
};
```

## FluentRichTextBox

Fluent 富文本框:原生 `RichTextBox` 引擎换上 Fluent 圆角外壳,聚焦时同样显示 2px 强调色下划线,额外提供纯文本/RTF 读写、「禁止框选」开关与链接自动识别。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | 占位文字;内容为空时显示 |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | 外壳圆角 |
| IsTextSelectionEnabled | bool | true | 置 false 拦下拖拽、双击取词、Shift 扩展、Ctrl+A,但光标定位与编辑不受影响;与 IsReadOnly 相互独立 |
| DetectUrls | bool | false | 自动把正文里的 `http/https/ftp://` 协议头、`www.` 主机名与 `mailto:` 片段包成 `Hyperlink`(下划线 + 强调色 + 手型光标),点上去触发 `LinkClicked`;识别只改文档结构,`Text` 的纯文本一字不动;空白和中日韩文字都算链接边界,句末的 `,.;:!?)]}` 一类标点会摘回正文;关掉开关只停止后续识别,已生成的链接留在文档里(与蓝本转发的 `RichTextBox.DetectUrls` 同口径) |
| HasText | bool | false | 当前是否已有内容(只读依赖属性) |
| Text | string | —(计算属性) | 纯文本内容(不含富文本样式),赋 null 按空串处理;换行统一为 `\n` |
| Rtf | string | —(计算属性) | RTF 内容;get 导出当前文档,整体替换 |
| SelectedText | string | —(计算属性) | 当前选区文本;赋 null 按空串处理。赋值后选区收成零宽、光标停在新内容之后——WPF 原生会把刚写进去的内容留着选中,蓝本不会 |
| SelectionStart | int | —(计算属性) | 选区起点在 `Text` 里的下标(无选区时即插入点),对应蓝本同名;赋值保留当前 `SelectionLength`,但超出文末的部分按文末截断,与 `SelectionLength` 互相关联 |
| SelectionLength | int | —(计算属性) | 选区长度(按 `Text` 的字符数,段落分隔算一个字符),对应蓝本同名;赋值以当前 `SelectionStart` 为起点,同样按文末截断 |
| SelectedRtf | string | —(计算属性) | 选区内容的 RTF,对应蓝本同名;只序列化选区,无选区返回空串。赋值把 RTF 换进选区、其余内容保留,赋 null / 空串不做任何事 |

继承原生 `RichTextBox` 的 `IsReadOnly`、`AcceptsTab`、`Document`、字体段落等全部属性;蓝本的 `AppendText` / `SelectAll` / `MaxLength` / `Focus` 由原生基类直接提供,`ReadOnly` 即原生 `IsReadOnly`。蓝本转发原生 WinForms 控件的 `WordWrap`(关掉换行需固定页宽并放开横向滚动条,与 FlowDocument 的排版模型不合)、`SelectionFontValue` / `SelectionColorValue`(取的是 `System.Drawing` 的 `Font` / `Color`)与 `InnerRichTextBox`(本库控件自身就是编辑器,没有内层控件)属**有意不移植**。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| LinkClicked | `EventHandler<LinkClickedEventArgs>` | 点中 `DetectUrls` 识别出的链接时触发,对应蓝本同名事件;参数只有 `LinkText`(识别时的原文,`www.` 开头的不补协议头)。命中判定由控件在按下的隧道阶段自己做——WPF 的 `Hyperlink` 只在只读文档里响应鼠标,内部 `TextBoxView` 又会吃掉冒泡阶段的按下事件——所以可编辑与只读两种状态都收得到,且不吃鼠标消息,光标照常落到点处。本库不代开浏览器,`Hyperlink.NavigateUri` 已备好绝对地址,由宿主决定怎么打开;宿主自己写进文档的 `Hyperlink` 不走这里,仍由它自己的 `Click` 负责 |

其余使用原生 `TextChanged`、`SelectionChanged` 等。

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| Select | `void Select(int start, int length)` | 蓝本同名方法:下标口径与 `Text` 一致(段落分隔算一个换行字符),`start` / `length` 为负抛 `ArgumentOutOfRangeException`,越界则不改选区;不会顺带挪光标——WPF 里移动光标会把选区收成零宽。原生 `RichTextBox` 只有 `SelectAll`,按偏移的选区在此补齐。 |
| Clear | `void Clear()` | 清空整个文档,对齐蓝本同名方法(原生 `RichTextBox` 没有这个方法)。 |

### 示例

```xml
<ui:FluentRichTextBox PlaceholderText="输入备注" MinHeight="120"
                      IsTextSelectionEnabled="False" />
```

```csharp
FluentRichTextBox editor = new FluentRichTextBox();
editor.Rtf = savedRtf;                    // 恢复富文本
string plain = editor.Text;               // 读纯文本
```

```csharp
editor.DetectUrls = true;                 // 开启后整篇补识别
editor.LinkClicked += delegate(object sender, LinkClickedEventArgs e)
{
    // 与蓝本一样只抛事件,浏览器交给宿主自己开
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.LinkText) { UseShellExecute = true });
};
```

## FluentNumberBox

Fluent 数字框:文本框加一组上下微调按钮,值始终夹在 `Minimum` / `Maximum` 之间,按当前区域格式显示。输入过程中不改值,只在回车、失焦或点按钮时提交;提交失败(空串、乱码)还原成当前值。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | double | 0.0 | 当前数值;自动钳位到 [Minimum, Maximum],NaN/无穷保持原值;注册时未开 `BindsTwoWayByDefault`,回写要显式 `Mode=TwoWay` |
| Minimum | double | double.MinValue | 允许的最小值 |
| Maximum | double | double.MaxValue | 允许的最大值 |
| SmallChange | double | 1.0 | 微调按钮、上下方向键、滚轮一格的步进量 |
| LargeChange | double | 10.0 | PageUp/PageDown 的步进量 |

继承 FluentTextBox 的 `PlaceholderText` / `Icon` / `CornerRadius`。模板部件:`PART_SpinUp` / `PART_SpinDown`(RepeatButton)。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| ValueChanged | EventHandler | 数值变化(含钳位后的变化) |

方法:`CommitText()` —— 把当前文本按 `NumberStyles.Number` + 当前区域解析并提交,无法解析时还原显示。

### 示例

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

搜索框:直接继承原生 `TextBox`,前导放大镜 + 有内容时右侧出现清除按钮。`EnterKey` 模式只在回车时发 `SearchInvoked`(默认),`Suggest` 模式在输入停顿 `SuggestDelay` 毫秒后自动发一次;Esc 清空内容(与蓝本一致)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| PlaceholderText | string | `UiText.Get("Search")`：中文 `"搜索"`、其余 `"Search"` | 占位文字(默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」；蓝本固定写 "Search") |
| Icon | IconElement | null(XAML 未显式设置时构造函数注入 Search24 放大镜) | 前导图标 |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | 外壳圆角 |
| ShowClearButton | bool | true | 有内容时是否显示右侧清除按钮 |
| SearchMode | FluentSearchMode | EnterKey | 触发时机:EnterKey 仅回车/点按钮,Suggest 输入停顿即发 |
| SuggestDelay | int | 300 | 建议模式判定「停顿」的毫秒数,自动钳到下限 50(MinSuggestDelay) |

常量:`ClearButtonWidth = 28`(清除按钮占位宽)。继承原生 `TextBox` 全部属性。模板部件:`PART_ClearButton`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SearchInvoked | EventHandler&lt;FluentSearchEventArgs&gt; | 关键词确定(回车、点搜索按钮或建议停顿);参数含 `Keyword` |
| SearchCleared | EventHandler | 内容被清除按钮或 Esc 清空 |

方法:`ClearText()` —— 清空内容、发出 `SearchCleared` 并取消待发的建议。

### 示例

```xml
<ui:FluentSearchBar Width="260" SearchMode="Suggest" SuggestDelay="250"
                    PlaceholderText="搜索联系人" />
```

```csharp
FluentSearchBar bar = new FluentSearchBar();
bar.SearchInvoked += delegate(object sender, FluentSearchEventArgs e)
{
    DoSearch(e.Keyword);
};
```

## FluentAutoSuggestBox

自动建议框:继承 FluentTextBox 的外壳与输入语义,边打字边在下方弹出候选列表。列表不抢焦点,↑/↓ 移动高亮、Enter 确认、Esc 关闭;无匹配或失去焦点即收起。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ItemsSource | IEnumerable | null | 候选项全集,按输入内容实时过滤(对应蓝本 DataSource) |
| Items | IEnumerable | null | 蓝本同名 `Items`,即 `ItemsSource` 的读写别名(普通 CLR 属性,非依赖属性);主用法仍是 `ItemsSource` |
| TextMemberPath | string | "" | 取候选项显示文本的属性名;留空用 ToString()(对应蓝本 DisplayMember) |
| FilterMode | AutoSuggestFilterMode | Contains | Contains 包含匹配(不区分大小写)/ StartsWith 前缀匹配 |
| MaxSuggestionsOpened | int | 8 | 一次最多展示的候选条数,超出靠列表滚动(弹层总高上限 280) |
| IsSuggestionOpen | bool | false | 候选列表当前是否展开(只读依赖属性) |
| SelectedSuggestion | object | —(计算属性) | 当前高亮的候选项;未展开或无候选时为 null |
| SuggestionCount | int | —(计算属性) | 当前过滤出的候选条数 |

继承 FluentTextBox 的 `PlaceholderText` / `Icon` / `CornerRadius`。本控件不是 ItemsControl,没有 `DisplayMemberPath`;选中项不自动落入绑定,请订阅 `SuggestionChosen` 后读 `SelectedSuggestion`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SuggestionChosen | EventHandler | 选中某个候选项并完成回填后触发(手动输入不触发) |

### 示例

```xml
<ui:FluentAutoSuggestBox ItemsSource="{Binding CityNames}"
                         FilterMode="StartsWith" MaxSuggestionsOpened="6"
                         PlaceholderText="城市" />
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

Fluent 下拉框:直接继承原生 `ComboBox`,外壳与文本框同款(四态取色 + 聚焦下划线),额外提供占位文字——未选中任何项(`SelectedIndex = -1`)时显示。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | 未选中任何项时显示的占位文字 |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | 下拉框圆角 |
| DataSource | object | null | 蓝本同名兼容别名:set 时经 `FluentListBinding.Resolve` 展平后写进 `ItemsSource`,get 返回当初赋的原始对象(不是 `ItemsSource`)。普通集合、`IListSource`、DataTable / DataSet(配 `DataMember`)都吃;主用法仍是 `ItemsSource`。 |
| DataMember | string | ""(null 规范化为空串) | 蓝本同名兼容别名:数据源是 DataSet 时要用的表名,改动即按新表名重新解析一次。 |
| DisplayMember | string | "" | 蓝本同名兼容别名,底层即原生 `DisplayMemberPath`(主用法仍是原生名)。 |
| ValueMember | string | "" | 蓝本同名兼容别名,底层即原生 `SelectedValuePath`,决定 `SelectedValue` 从哪个成员取值。 |
| TextSelector | Func&lt;object, string&gt; | null | 逐条算显示文字的委托(普通 CLR 属性,非依赖属性,XAML 里不便直接写)。取字优先级:显式 `ItemTemplate` / `ItemTemplateSelector` > `TextSelector` > `DisplayMemberPath` > `ToString()`;下拉行与选择框走同一口径,换委托会重刷已生成的行并让选择框重选一次模板。 |
| DroppedDown | bool | —(只读) | 蓝本同名只读属性,等价于 `IsDropDownOpen`。代码展开 / 收起用 `OpenDropDown()` / `CloseDropDown()`,需要双向绑定时用原生 `IsDropDownOpen`。 |
| SelectedText | string | —(只读) | 选中条目的显示文字,按上面同一口径算;未选中为空串。注意不是「选区文字」,与 WinForms `TextBox.SelectedText` 含义不同。 |

继承 `Selector` / `ItemsControl` 的完整绑定能力:`ItemsSource`(对应蓝本 DataSource)、`DisplayMemberPath`(对应 DisplayMember)、`SelectedValuePath`(对应 ValueMember)、`SelectedItem` / `SelectedValue` / `SelectedIndex`(默认双向绑定)、`ItemTemplate`、`IsEditable`(可编辑模式,模板部件 `PART_EditableTextBox`)、`IsDropDownOpen`。蓝本同名别名 `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` 见上表,展平与取字口径见开头的数据绑定约定。下拉项容器自动换成 `FluentComboBoxItem`。

### 事件

无自定义事件,使用原生 `SelectionChanged`、`DropDownOpened`、`DropDownClosed`。

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| OpenDropDown | `void OpenDropDown()` | 展开下拉,等价蓝本同名方法;即把原生 `IsDropDownOpen` 置 true。 |
| CloseDropDown | `void CloseDropDown()` | 收起下拉,等价蓝本同名方法;即把 `IsDropDownOpen` 置 false。 |

### 示例

```xml
<ui:FluentComboBox ItemsSource="{Binding Provinces}"
                   DisplayMemberPath="Name" SelectedValuePath="Code"
                   SelectedValue="{Binding SelectedProvinceCode}"
                   PlaceholderText="请选择省份" Width="200" />
```

### 备注

- **下拉只建视口内的条目**：`ComboBox` 的原生 `ItemsPanel` 是 `StackPanel`，而 `ScrollViewer.CanContentScroll` 对非 `ItemsControl` 元素的元数据默认是 `False`——两处都得在本库样式里补上：浮层的 `FluentScrollViewer` 设 `CanContentScroll="True"`，`ItemsPanel` 换成 `VirtualizingStackPanel`。实测 1 万条展开从 11.1 秒降到 26 ms，浮层里只有 12 个条目容器。条目回收不影响选择框文字：`ApplyTextToContainers` 对拿不到容器的下标直接跳过，`PrepareContainerForItemOverride` 在实化时补写。


## FluentCheckComboBox

多选下拉框:一枚 Fluent 输入壳 + 箭头,展开后是可勾选的条目列表,勾选项按分隔符汇总在壳内。派生自 `ItemsControl`(多选没有「唯一选中项」语义,不走 Selector),勾选集合按条目对象保存,中间插入/删除不会串位,换数据源时自动丢弃已不在列表里的项并广播 `CheckedItemsChanged`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsDropDownOpen | bool | false | 下拉是否展开;默认双向绑定 |
| DroppedDown | bool | —(计算属性) | 蓝本同名只读属性,等价于 IsDropDownOpen |
| Separator | string | ", " | 壳内汇总文字的分隔符 |
| PlaceholderText | string | "" | 一项都没勾时显示的占位文字 |
| MaxDropDownHeight | double | 320 | 下拉浮层最大高度(DIP),下限 32,超出内部滚动 |
| MaxSelectedItemsDisplay | int | 0 | 壳内最多列出几项,超出折叠成「+N」;0 表示全列 |
| KeepDropDownOpen | bool | true | 勾选后是否保持下拉展开 |
| ValueMemberPath | string | "" | 勾选项取值的属性路径,等价蓝本 ValueMember |
| TextSelector | Func&lt;object, string&gt; | null | 代码侧文字选择器,优先级高于 DisplayMemberPath |
| DataSource | object | null(返回原始对象) | 蓝本同名兼容别名:set 时经 `FluentListBinding.Resolve` 展平后写进 `ItemsSource`,get 返回当初赋的原始对象。普通集合、`IListSource`、DataTable / DataSet(配 `DataMember`)都吃;主用法仍是 `ItemsSource` |
| DataMember | string | ""(null 规范化为空串) | 蓝本同名兼容别名:数据源是 DataSet 时要用的表名,改动即按新表名重新解析一次 |
| DisplayMember | string | "" | 蓝本同名兼容别名,底层即原生 `DisplayMemberPath`(取字优先级低于 `TextSelector`) |
| ValueMember | string | "" | 蓝本同名兼容别名,底层即本控件自己的 `ValueMemberPath` 而非原生 `SelectedValuePath`——勾选是多值的,没有「唯一选中项」可言 |
| CornerRadius | CornerRadius | ControlCornerRadius(4) | 外壳圆角 |
| SummaryText | string | "" | 壳内汇总文字(只读依赖属性) |
| CheckedItems / CheckedValues / CheckedIndices | IList / IList / IEnumerable&lt;int&gt; | —(计算属性) | 当前勾选项快照 / 其在 ValueMemberPath 上的取值(未设路径即条目本身) / 下标 |

绑定用法:`ItemsSource` + `DisplayMemberPath` / `ItemTemplate`(继承自 ItemsControl)+ `ValueMemberPath`;蓝本 `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` 四个同名别名即按此映射(见属性表),其中 `ValueMember` 落在 `ValueMemberPath`,原生名仍是主用法。展平与取字口径见开头的数据绑定约定。条目容器为 `FluentCheckComboBoxItem`(继承 `FluentCheckedListBoxItem`);模板部件:`PART_Popup`。

方法:`GetItemChecked(index)`、`SetItemChecked(index, value)`(走 ItemCheck 否决流程)、`SelectAll()`、`ClearSelection()`(均不走否决)、`RefreshItems()`(条目来自普通 `List` / 数组等不通知的数据源、或在别处被改过时,重读一遍把界面与勾选对齐当前内容,并剪掉已不在列表里的勾选项)、`OpenDropDown()`(禁用或空列表时忽略)、`CloseDropDown()`、`GetItemText(item)`。

`SelectAll()` / `ClearSelection()` 与逐项勾选都遵循同一条口径:**状态没变就什么都不做**——已经是全选时再 `SelectAll()` 不重画容器、不广播 `CheckedItemsChanged`;`RefreshItems()` 期间换绑数据源会先经过一次「集合清空」,控件把这期间的剪除按住,只在重读完成后按最终内容剪掉真正过期的勾选项并发一次事件,不会因为重读把仍在新列表里的勾选一起丢掉。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| CheckedItemsChanged | EventHandler | 勾选集合变化后触发(DefaultEvent) |
| DropDownOpened | EventHandler | 下拉展开后触发 |
| DropDownClosed | EventHandler | 下拉收起后触发 |
| ItemCheck | EventHandler&lt;FluentItemCheckEventArgs&gt; | 单项勾选前触发;置 `Cancel` 可否决,或改判 `NewValue`(蓝本没有,新增) |

### 示例

```xml
<ui:FluentCheckComboBox ItemsSource="{Binding Tags}"
                        DisplayMemberPath="Name" ValueMemberPath="Id"
                        PlaceholderText="选择标签" Separator=", "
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

### 备注

- **勾选态不随容器回收丢失**：勾存在控件侧的 `_checked` 列表里，容器在 `PrepareContainerForItemOverride` 时按数据回读状态，因此下拉换成 `VirtualizingStackPanel`、浮层 `FluentScrollViewer` 开 `CanContentScroll="True"` 之后，滚出再滚回 1 万条里的第 7000 项仍然是勾上的。`ItemsControl` 的默认面板是 `StackPanel`，不改这里浮层会一次性生成全部容器（实测展开 7.6 秒）。


## FluentPinBox

PIN / 验证码输入框:继承 FluentPasswordBox,失焦时打码、光标进入即明文,右侧眼睛按钮可把明文「钉住」。打码策略:`Masked = IsPassword && !(IsPinned || (RevealOnFocus && 有焦点))`,取反写进基类的 `IsPasswordRevealed`,模板据此切换两个编辑框。锁形图标随打码状态在 LockClosed24 / LockOpen24 之间自动切换;在 XAML 里显式设过 `Icon` 后不再自动改。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsPassword | bool | true | 失焦时是否打码;置 false 即变成普通明文输入框(对应蓝本 IsPassword) |
| RevealOnFocus | bool | true | 获得焦点时是否临时显示明文 |
| IsPinned | bool | false | 眼睛按钮是否把明文「钉住」,失焦后仍明文;默认双向绑定(蓝本为只读,这里做成可绑定) |
| IsMasked | bool | —(计算属性) | 当前是否处于打码状态 |
| Text | string | "" | 已输入的码值,命名对齐蓝本重写的 `Text`(WinForms 里码值就是控件文本);底层即 `FluentPasswordBox.Password`,打码与否不影响取值,赋 null 按空串处理。普通 CLR 属性,非依赖属性;主用法仍是 `Password` |

继承 FluentPasswordBox 的 `Password`、`MaxLength`、`PlaceholderText`、`Icon`、`CornerRadius`、`ShowRevealButton`、`IsPasswordRevealed` 等全部属性。方法:`TogglePinned()` —— 等价于点一下眼睛按钮。

### 事件

沿用基类 `PasswordChanged`(EventHandler);打码状态本身无独立事件,可监听 `IsPinned` / `IsMasked` 或改绑 `IsPasswordRevealed`。

### 示例

```xml
<ui:FluentPinBox Password="{Binding PinCode}" MaxLength="6"
                 RevealOnFocus="True" Width="220" />
```

## FluentSlider

Fluent 滑块:4 DIP 轨道 + 20 DIP 复合手柄(实心外圈套强调色内点,按下时内点收窄)。直接继承原生 `Slider`,方向键/Home/End/PageUp/PageDown、刻度线、RTL 与无障碍都由原生实现,本类只把默认量程、步长和滚轮行为调成蓝本的样子。

### 属性

通过元数据覆写调整了原生 `RangeBase` / `Slider` 属性的默认值,无新增依赖属性:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0.0 | 量程下限(覆写原生默认) |
| Maximum | double | 100.0 | 量程上限(覆写原生默认) |
| Value | double | —(原生) | 当前值;双向绑定默认 |
| SmallChange | double | 1.0 | 初值 1;未显式设过时随量程自动取 (Maximum-Minimum)/100,显式设过即停止跟随 |
| TickPlacement | TickPlacement | BottomRight | 默认刻度摆位(覆写原生 None) |
| TickFrequency | double | 0.0 | 覆写原生 0.1,避免未设间隔的滑块凭空冒出刻度;大于 0 才画刻度 |
| IsMoveToPointEnabled | bool | true | 按下轨道即把值落到点击处(覆写原生 False) |

常量:`ThumbSize = 20`、`TrackHeight = 4`、`PreferredWidth = 200`、`PreferredHeight = 32`。另继承 `Orientation`、`TickBarPlacement` 等原生属性。

### 事件

无自定义事件,使用原生 `ValueChanged`(RoutedPropertyChangedEventHandler&lt;double&gt;)、`ThumbDragStarted` / `ThumbDragCompleted`。滚轮一格走 3 个小步(=(Maximum-Minimum)/100×3),与蓝本一致。

### 示例

```xml
<ui:FluentSlider Minimum="0" Maximum="100" Value="{Binding Volume}"
                 TickFrequency="10" Width="240" />
```

## FluentRangeSlider

双滑块区间选择器(自绘 `Control`):两个手柄之间的轨道染成强调色,即选中的区间。支持拖拽、滚轮与键盘微调,取色全部来自主题调色板,切主题自动重绘。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0.0 | 轨道左端对应的值;改小时会顶起 Maximum(顶起走 `SetCurrentValue`,宿主的双向绑定不断)。NaN 与无穷退回上一值 |
| Maximum | double | 100.0 | 轨道右端对应的值,不得小于 Minimum(低于起点时自动压回 Minimum)。NaN 与无穷退回上一值 |
| LowerValue | double | 25.0 | 区间起点,夹在 Minimum 与 UpperValue 之间(DefaultProperty);夹取与脏值回退都用 `SetCurrentValue`,NaN / 无穷退回上一值 |
| UpperValue | double | 75.0 | 区间终点,夹在 LowerValue 与 Maximum 之间;同 `LowerValue`,非有限值退回上一值 |
| TickFrequency | double | 0.0 | 刻度线间隔;0 不画刻度,负数、NaN 与正无穷一律钳到 0 |
| ActiveThumb | int | 1 | 方向键与滚轮当前挪动哪个手柄:1 前一个、2 后一个;按下手柄或点轨道自动落到最近的那个 |
| Range | double | —(计算属性) | 区间宽度(UpperValue - LowerValue) |

常量:`ThumbSize = 20`、`TrackHeight = 4`、`PreferredWidth = 220`、`PreferredHeight = 32`。方法:`Select(lower, upper)` 一次设好两端。键盘:方向键一步 (Maximum-Minimum)/100,Home/End 到端点,滚轮一步走 3 倍,Tab 切换活动手柄(Shift+Tab 留给焦点移出)。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| ValueChanged | EventHandler | 任一数值变化(拖拽、滚轮、键盘或代码赋值皆可触发) |

### 示例

```xml
<ui:FluentRangeSlider Minimum="0" Maximum="100"
                      LowerValue="{Binding PriceMin, Mode=TwoWay}"
                      UpperValue="{Binding PriceMax, Mode=TwoWay}"
                      TickFrequency="10" Width="260" />
```

## FluentTimeBar

横向时间刻度尺(自绘 `Control`),中间是可拖拽、可缩放的选区,用来在一整段区间里圈出一小截(对应蓝本 FluentTimeBar,即 WinUI 参考示例的 TimeBar)。标签按「总小时:分钟」格式化,一天刻度尺的末尾读作 24:00。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0.0 | 刻度尺左端对应的值;NaN 与无穷退回上一值 |
| Maximum | double | 24.0 | 刻度尺右端对应的值,必须大于 Minimum(否则自动抬到 Minimum+1);NaN 与无穷退回上一值 |
| SelectionStart | double | 6.0 | 选区起点,先夹进区间再按 Step 对齐(取整可能越界,故夹取在两侧都做);回写走 `SetCurrentValue`,双向绑定不被顶掉。NaN 退回上一值(DefaultProperty) |
| SelectionEnd | double | 12.0 | 选区终点,规则同 `SelectionStart`;如 `Maximum=23.75` + `Step=0.5` 平移到尽头时末点停在 23.75 而不是 24。NaN 退回上一值 |
| TickInterval | double | 3.0 | 相邻刻度线之间的跨度;0 隐藏刻度,负数、NaN 与正无穷一律钳到 0 |
| ShowLabels | bool | true | 是否在每条刻度下方标出数值 |
| Step | double | 0.25 | 选区边能落到的最小粒度;小于 0.0001、NaN 与无穷一律抬到 0.0001(`Math.Max` 对 NaN 原样放行,故判定写成 `!(Step >= 0.0001)`) |
| ReadOnly | bool | false | 只读:选区只能由代码修改,鼠标与键盘失效 |
| SelectionRange | double | —(计算属性) | 选区跨度(SelectionEnd - SelectionStart) |

常量:`TrackHeight = 6`、`HandleSize = 16`、`PreferredWidth = 420`、`PreferredHeight = 56`。方法:`ShiftSelection(delta)` 整段平移(长度不变)、`Select(start, end)` 一次设好选区。键盘:方向键一步 `Step`(Shift 加速 4 倍),Home/End 到端点,Tab 切换活动边。活动边记在 `FluentTimeBarEdge`(`Start` / `End`)里,枚举名与成员对齐蓝本同名的 public 枚举,但它只是控件内部状态,没有任何公开属性或方法拿它当参数或返回值。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectionChanged | EventHandler | 选区发生变化(拖拽、键盘或代码赋值皆可触发) |

### 示例

```xml
<ui:FluentTimeBar Minimum="0" Maximum="24" TickInterval="3"
                  SelectionStart="9" SelectionEnd="17.5"
                  Step="0.5" Width="480" />
```

## FluentCheckBox

Fluent 复选框:直接继承原生 `CheckBox`,20 DIP 圆角方框,勾选画对勾、三态画横杠。

### 属性

无新增依赖属性;`ThreeState` 是蓝本同名兼容别名,读写原生 `IsThreeState`(默认 false)同一个开关(普通 CLR 属性,非依赖属性),主用法仍是原生名。使用原生 `IsChecked`(`bool?`,默认双向绑定)、`Content`、`IsEnabled` 等;三态值蓝本用 `CheckState` 枚举,WPF 侧统一由 `IsChecked` 的 `bool?` 表达;常量 `BoxSize = 20` 为方框边长。

### 事件

`CheckedChanged` 与 `CheckStateChanged`(均 `EventHandler`),命名对齐蓝本:`IsChecked` 变化时成对触发(蓝本在 `CheckState` 的赋值处一起抛,WPF 侧的汇聚点是属性变化回调),进入或离开不确定态同样触发;派生类可覆写 `OnCheckedChanged` / `OnCheckStateChanged`。此外使用原生 `Checked` / `Unchecked` 路由事件与命令 `Command`。

### 示例

```xml
<ui:FluentCheckBox Content="同意用户协议" IsChecked="{Binding Agreed}" />

<ui:FluentCheckBox Content="全选" IsThreeState="True"
                   IsChecked="{Binding AllSelected}" />
```

## FluentRadioButton

Fluent 单选按钮:直接继承原生 `RadioButton`,20 DIP 圆形外框 + 实心圆点(按下时收窄)。分组沿用 WPF 规则:同一父容器内互斥,跨容器时用 `GroupName` 显式归组。

### 属性

无新增依赖属性。使用原生 `IsChecked`(默认双向绑定)、`GroupName`、`Content` 等;常量 `CircleSize = 20` 为外框直径。

### 事件

`CheckedChanged`(`EventHandler`),命名对齐蓝本:`IsChecked` 变化后触发;派生类可覆写 `OnCheckedChanged(EventArgs)`。此外使用原生 `Checked` / `Unchecked` 路由事件与命令 `Command`。

### 示例

```xml
<StackPanel>
    <!-- 同一父容器内自动互斥 -->
    <ui:FluentRadioButton Content="按天" IsChecked="True" />
    <ui:FluentRadioButton Content="按周" />
</StackPanel>

<StackPanel>
    <!-- 跨容器时用 GroupName 显式归组 -->
    <ui:FluentRadioButton Content="声音" GroupName="notify" IsChecked="{Binding Sound, Mode=TwoWay}" />
</StackPanel>
<StackPanel>
    <ui:FluentRadioButton Content="弹窗" GroupName="notify" />
</StackPanel>
```
