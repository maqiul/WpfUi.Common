# 控件 · 小组件与展示

> Language: [English](en/controls-widgets.md) | 简体中文 <!--lang-->

本章覆盖 WpfUi.Common 中的图标体系与十四个展示 / 小组件：图标体系由抽象基类 `IconElement` 与四个呈现器（`FluentIcon`、`SymbolIcon`、`FontIcon`、`ImageIcon`）、`SymbolExtensions` 辅助方法、`IconElementTypeConverter` 类型转换器以及 `WpfUi.Common.Markup` 里的三个标记扩展组成；展示与容器类为 `FluentCodeBlock`、`FluentScrollBar`、`FluentScrollViewer`、`FluentCarousel`（含 `FluentCarouselItem`）、`FluentTransitioningContentControl`、`FluentCoverView`（含 `FluentCoverItem`）、`FluentCoverFlow`、`FluentGifImage`、`FluentCompareSlider`、`FluentPreviewSlider`、`FluentRatingControl`、`FluentThumbRate`、`FluentSparkline`；系统托盘为 `FluentNotifyIcon`。全部位于命名空间 `WpfUi.Common.Controls`（标记扩展位于 `WpfUi.Common.Markup`）；除 `FluentSparkline` 是蓝本没有、本库补充的控件外，其余与蓝本 WinformUi 的同名控件一一对应。

内容切换控件也不参与焦点：`FluentTransitioningContentControl` 的 `Focusable` / `IsTabStop` 均为 False，Tab 键直接落到切换内容里的控件（同口径见 `controls-layouts.md` 的 FluentCard 备注）。

XAML 示例统一使用库的 XML 命名空间（`Properties/AssemblyInfo.cs` 里以 `XmlnsDefinition` 映射了 `WpfUi.Common.Controls`、`WpfUi.Common.Theming`、`WpfUi.Common.Markup`、`WpfUi.Common.Converters` 四个 CLR 命名空间）：

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

样式接入只需在 `App.xaml` 合并 `Themes/Controls.xaml`（本章控件的隐式样式分布在 `FluentInput.xaml`、`FluentScroll.xaml`、`FluentCarousel.xaml`、`FluentMedia.xaml`、`FluentCover.xaml`、`FluentChoice.xaml`、`FluentClock.xaml`；`FluentSparkline` 与 `FluentCodeBlock` 没有独立样式，纯 `OnRender` 自绘），或直接依赖 `Themes/Generic.xaml` 的自动加载：

```xml
<ui:ThemesDictionary Theme="Light" />
<ui:ControlsDictionary />
```

本章的自绘控件（在 `OnRender` 里直接下笔的那批）整段绘制都包在 `FluentPainting.ClipToSelf` 里，落墨收在控件自身矩形内。这不是多余的保险：蓝本的 GDI+ `Graphics` 天生裁在客户区，跨底边的半行、贴边的把手在 WinForms 里根本看不见；WPF 的 `FrameworkElement` 默认 `ClipToBounds=false`，照搬同一套算术就会画到兄弟控件身上。裁剪只裁到控件框，不裁子矩形——焦点环这类有意内缩或外探的绘制仍保持蓝本几何。


---

# 一、图标体系

## IconElement

所有图标元素的抽象基类，派生自 WPF 的 `Decorator`：内部承载一个可视子元素（字形 `TextBlock` 或图像 `Image`），自身不参与命中与焦点，并让 `Foreground` 沿属性继承从宿主控件流下来。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Foreground | Brush | Brushes.Black（`FrameworkPropertyMetadataOptions.Inherits`） | 图标着色。`TextElement.ForegroundProperty.AddOwner` 且带继承，实际取自宿主控件的文字颜色；变化时显式失效测量。 |

### 静态成员 / 常量

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| ForegroundProperty | `DependencyProperty` | 上述属性的依赖属性标识。 |
| CoerceIcon | `static object CoerceIcon(DependencyObject d, object baseValue)` | 把任意图标来源归一为图标元素，供各控件 `Icon` 依赖属性（登记类型 `object`）做属性强制。 |
| 隐式转换 | `implicit operator IconElement(SymbolRegular)` / `implicit operator IconElement(SymbolFilled)` | 让 `button.Icon = SymbolRegular.Home24` 直接编译通过；`Empty` 转成 `null`。 |
| CreateCore | `protected abstract UIElement CreateCore()` | 派生类创建实际渲染的子元素。 |
| Core | `protected UIElement Core` | `Decorator.Child` 的强类型视图。 |

`CoerceIcon` 的归一规则（源码 `Controls/IconElement/IconElement.cs`）：

| 传入值 | 结果 |
| --- | --- |
| `null` | `null` |
| `IconElement` | 原样返回 |
| `SymbolRegular` | `Empty` → `null`；否则 `new SymbolIcon(regular)` |
| `SymbolFilled` | `Empty` → `null`；否则 `new SymbolIcon(filled)` |
| `string` | 交 `IconElementTypeConverter.FromString`（枚举名或单字符字形） |
| `ImageSource` | `new ImageIcon { Source = image }` |
| 其它类型 | `null` |

### 示例

```xml
<!-- 图标位可直接写符号名字符串，由 IconElement.CoerceIcon 归一 -->
<ui:FluentButton Content="发送" Icon="Send24" />
```

```csharp
IconElement sendIcon = SymbolRegular.Send24;      // 隐式转换
IconElement searchIcon = new SymbolIcon(SymbolRegular.Search24);
```

### 备注

- 静态构造函数把 `FocusableProperty` 与 `KeyboardNavigation.IsTabStopProperty` 元数据覆盖为 `false`，构造函数把 `IsHitTestVisible` 置 `false`：图标永不参与焦点、Tab 与命中，事件全部交给宿主控件。
- 类上登记 `[TypeConverter(typeof(IconElementTypeConverter))]`，因此任何以 `IconElement` 为 CLR 类型的属性都能在 XAML 里直接写字符串。

## FluentIcon

与蓝本 `WinformUi.Controls.FluentIcon` 属性面一致的图标呈现器：四种来源（图像 / 填充符号 / 线性符号 / 字形）写在同一个元素上，按优先级择一渲染。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Symbol | SymbolRegular | SymbolRegular.Empty | 线性 Fluent 符号。 |
| FilledSymbol | SymbolFilled | SymbolFilled.Empty | 填充 Fluent 符号，优先于 `Symbol`。 |
| Glyph | string | string.Empty | 任意图标字体的字形字符，优先级最低；setter 把 `null` 归一为空串。 |
| Source | ImageSource | null | 图像源，优先级最高。 |
| GlyphFontFamily | FontFamily | null | 字形使用的自定义字体族；未指定时按来源取内嵌 Fluent 字体（符号）或 `UiSystemIconFontFamily`（自定义字形）。 |

绘制优先级：`Source` > `FilledSymbol` > `Symbol` > `Glyph`；四者皆空时文本与图像都折叠，只剩空白。

### 常量

| 常量 | 类型 | 值 | 说明 |
| --- | --- | --- | --- |
| SymbolProperty / FilledSymbolProperty / GlyphProperty / SourceProperty / GlyphFontFamilyProperty | DependencyProperty | — | 上述五项的依赖属性标识，前四项的变化回调同为 `OnVisualSourceChanged`。 |

### 示例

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

### 备注

- 没有 `Size` 属性：WPF 下用 `Width` / `Height`（或 `FontSize`，见 `FontIcon`）控制大小；`Width` / `Height` 为继承自 `FrameworkElement` 的原生属性。
- 内部是 `Grid` 叠一个居中 `TextBlock` 与一个 `Stretch.Uniform` 的 `Image`，两者的 `Style` 均显式置 `null`，不受宿主隐式样式影响。
- 字形字号取自动态资源 `DefaultIconFontSize`（`FluentTypography.DefaultIconFontSize` = 16 DIP），字体族用 `SetResourceReference` 指向 `FluentSystemIconsRegular` / `FluentSystemIconsFilled`，切换主题（字典重建）后仍能解析。

## SymbolIcon

Fluent System Icons 符号图标：给定 `SymbolRegular` / `SymbolFilled` 成员，自动取字形并切换到对应字重的内嵌字体（无需系统安装字体）。派生自 `FontIcon`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Symbol | SymbolRegular | SymbolRegular.Empty | 线性符号；与 `FilledSymbol` 互斥，后设置的生效。 |
| Filled | bool | false | 是否使用同族填充字重；为真时按名称把 `Symbol` 换算成填充符号取字形。 |
| FilledSymbol | SymbolFilled | SymbolFilled.Empty | 填充符号（CLR 属性，后备字段 `_filledSymbol`，非依赖属性）。赋值等价于把同名线性符号切到填充字重，并同步把 `Filled` 置真、`Symbol` 换成同名线性成员。 |

继承 `FontIcon` 的 `Glyph`、`FontFamily`、`FontSize`、`FontStyle`、`FontWeight` 与 `IconElement` 的 `Foreground` 均可用；`Glyph` 由内部 `ApplyGlyph` 写入（`SetCurrentValue`，不破坏外部绑定）。

### 构造函数

| 签名 | 说明 |
| --- | --- |
| `SymbolIcon()` | 空图标，字体族指向内嵌常规字体。 |
| `SymbolIcon(SymbolRegular symbol, double fontSize = 16.0, bool filled = false)` | 按线性符号（可选填充）建图标。 |
| `SymbolIcon(SymbolFilled filledSymbol, double fontSize = 16.0)` | 按填充符号建图标。 |

### 静态成员

| 成员 | 说明 |
| --- | --- |
| SymbolProperty / FilledProperty | 两项依赖属性标识。 |
| `implicit operator SymbolIcon(SymbolRegular)` / `implicit operator SymbolIcon(SymbolFilled)` | 枚举到图标元素的隐式转换。 |

### 示例

```xml
<ui:SymbolIcon Symbol="Apps24" Filled="True" FontSize="20" />
<ui:SymbolIcon Symbol="Settings24" />
```

```csharp
SymbolIcon settings = new SymbolIcon(SymbolRegular.Settings24);
SymbolIcon settingsFilled = new SymbolIcon(SymbolFilled.Settings24);
```

### 备注

- Regular 与 Filled 两套枚举成员名完全同名但码位不同，互查靠 internal 的 `SymbolMapping` 按成员名建字典（`ToFilled` / `ToRegular`），找不到时返回 `Empty`，绝不做数值强转。
- 无同名填充成员时字形为空串（图标位实际不显示内容）。

## FontIcon

用字形（glyph）渲染的图标，内部只有一个居中的 `TextBlock`；字体、字号、颜色都走 WPF 属性继承，宿主控件设置 `Foreground` / `FontSize` 会自动作用到图标上。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Glyph | string | string.Empty | 要渲染的字形字符（可来自任意图标字体）。 |
| FontFamily | FontFamily | "Segoe Fluent Icons, Segoe MDL2 Assets"（`Inherits`） | 字形字体族。 |
| FontSize | double | 16.0（`Inherits`；构造函数改挂动态资源 `DefaultIconFontSize`） | 字形字号（DIP）。 |
| FontStyle | FontStyle | FontStyles.Normal（`Inherits`） | 字形样式。 |
| FontWeight | FontWeight | FontWeights.Normal（`Inherits`） | 字形字重。 |

### 构造函数 / 常量

| 成员 | 说明 |
| --- | --- |
| `FontIcon()` | 空字形。 |
| `FontIcon(string glyph)` | 直接给字形，`null` 归一为空串。 |
| GlyphProperty / FontFamilyProperty / FontSizeProperty / FontStyleProperty / FontWeightProperty | 五项依赖属性标识（后四项由对应 `TextElement` 属性 `AddOwner` 而来）。 |

### 示例

```xml
<ui:FontIcon Glyph="&#xE700;" FontSize="18" />
<ui:FontIcon Glyph="&#x2764;" FontFamily="Segoe UI Emoji" Foreground="{DynamicResource SystemFillCriticalBrush}" />
```

### 备注

- 内部 `TextBlock` 固定为居中、不换行、`LineStackingStrategy.BlockLineHeight`、`Focusable=false`、`Style=null`，保证图标在任意宿主里都是纯装饰。
- `OnGlyphChanged` 同步写内部 `TextBlock.Text`，因此可直接绑定 `Glyph`。

## ImageIcon

用 `ImageSource` 渲染的图标：等比（`Stretch.Uniform`）居中，支持位图与矢量图（`DrawingImage`）。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Source | ImageSource | null | 位图 / 矢量图像源。 |

### 常量

| 成员 | 说明 |
| --- | --- |
| SourceProperty | 上述属性的依赖属性标识。 |

### 示例

```xml
<ui:ImageIcon Source="/Assets/logo.png" Width="32" Height="32" />
```

```csharp
ImageIcon logo = new ImageIcon();
logo.Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png"));
```

### 备注

- 图像生命周期交给 WPF，调用方无需释放；`Image` 子元素同样 `Style = null`，不被宿主隐式样式改写。

## FluentPictureBox

带圆角裁剪与主题描边的图片：派生自原生 `Image`（源文件 `Controls/Basic/FluentPictureBox.cs`），对应蓝本同名控件（蓝本派生自 WinForms `PictureBox`）。默认 `Stretch = Uniform`，等价于蓝本的 `PictureBoxSizeMode.Zoom`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Source | ImageSource | null | 位图 / 矢量图像源（继承自 `Image`，为默认属性）。 |
| CornerRadius | int | 0 | 圆角半径（整数 DIP）。0 表示既不裁剪也不描边；负值由强制回调夹到 0，属性读回永远是合法半径。 |

继承自 `Image` / `FrameworkElement` 的成员（`Width`、`Height`、`Stretch`、`Opacity` 等）照旧可用，本控件不重复声明。

### 常量

| 成员 | 说明 |
| --- | --- |
| CornerRadiusProperty | 上述圆角属性的依赖属性标识。 |

### 示例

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

### 备注

- 裁剪几何在 `ArrangeOverride` 末尾按排版后的实际尺寸生成，因此改变 `Width` / `Height` 或父级重排会自动重新裁剪，无需手动刷新。
- 描边在 `OnRender` 里以 1px `FluentPalette.DividerStrokeDefaultBrush` 画圆角矩形（内缩 0.5px 贴合像素格），并订阅主题切换事件重画；`CornerRadius` 为 0 时不画。
- 半径超过短边一半时由 WPF 的 `RectangleGeometry` 自动等比收缩，正方形上写半径 ≥ 边长的一半即为圆形，无需自己夹取。
- 无 `ImageSource` 时它就是一个空的等尺寸占位块，不报错——与 `Image` 行为一致。

## SymbolExtensions 与两个符号枚举

`SymbolExtensions`（`Controls/IconElement/SymbolExtensions.cs`）是符号枚举与字形 / 名称之间的静态辅助类。

### 方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| GetGlyph | `static char GetGlyph(this SymbolRegular)` / `static char GetGlyph(this SymbolFilled)` | 取字形字符；码位 `<= 0` 返回 `char.MinValue`。这就是"取字形"的入口，本库没有 `ToGlyph()`。 |
| GetString | `static string GetString(this SymbolRegular)` / `static string GetString(this SymbolFilled)` | 取可直接赋给 `Text` / `Glyph` 的字符串（`char.ConvertFromUtf32`）；码位 `<= 0` 返回空串。 |
| Swap | `static SymbolFilled Swap(this SymbolRegular)` / `static SymbolRegular Swap(this SymbolFilled)` | 切换到同名另一字重；无同名成员返回 `Empty`。 |
| TryParse | `static bool TryParse(string name, out SymbolRegular symbol)` | 按名称查线性符号：大小写与下划线等非字母数字字符不敏感（内部 `Normalize` 只保留字母数字并转大写）；找不到返回 `false` 且 `symbol` 为 `Empty`。 |

### 枚举成员数

| 枚举 | 文件 | 成员数 | 说明 |
| --- | --- | --- | --- |
| SymbolRegular | `Controls/SymbolRegular.cs` | 9235 | Fluent System Icons v.1.1.316 常规字重，含首项 `Empty = 0x0`，逐行 `名称 = 0x码位`。 |
| SymbolFilled | `Controls/SymbolFilled.cs` | 9235 | 同规模的填充字重枚举，同样含 `Empty = 0x0`。 |

两套枚举的成员名完全同名（`WifiWarning24` 同时出现在两边，码位不同），差别只在字重，故字符串写法无法区分字重（见 `IconElementTypeConverter`）。

### 示例

```csharp
char glyph = SymbolRegular.Play20.GetGlyph();
string text = SymbolRegular.Play20.GetString();
SymbolFilled filled = SymbolRegular.Play20.Swap();
SymbolRegular parsed;
bool ok = SymbolExtensions.TryParse("wifi_warning_24", out parsed);
```

## IconElementTypeConverter

字符串到图标元素的归一 `TypeConverter`（sealed），已登记在 `IconElement` 上，因此 XAML 特性可直接写字符串。

### 解析规则

| 输入 | 结果 |
| --- | --- |
| 空白字符串 | `null`（无图标） |
| `SymbolRegular` 成员名（忽略大小写） | `new SymbolIcon(symbol)` |
| 单个字符 | `new FontIcon { Glyph = 该字符 }` |
| 其它字符串 | `FromString` 返回 `null`；作为 XAML 特性经 `ConvertFrom` 进入时抛 `NotSupportedException`，提示"既不是 SymbolRegular 的成员名，也不是单个字形字符" |

### 示例

```xml
<ui:FluentButton Content="播放" Icon="Play20" />
<ui:FluentButton Content="填充" Icon="{ui:SymbolIcon Play20, Filled=True}" />
```

### 备注

- 内部 `FromString` 只返回空而不抛异常：属性强制回调里抛异常会被 WPF 吞掉并留下更难懂的错误，异常只保留在 `ConvertFrom` 这条显式路径上。
- 要填充字重请用元素写法（`<ui:SymbolIcon Filled="True" />`）或代码赋 `SymbolFilled`。

## 标记扩展（WpfUi.Common.Markup）

`Markup/IconExtensions.cs` 提供三个 `MarkupExtension`，与控件同一 `ui:` 前缀可用（`AssemblyInfo.cs` 已把 `WpfUi.Common.Markup` 映射进 `http://schemas.wpfui-common/2026/xaml`）。

| 扩展 | ContentProperty | 返回类型 | 可设属性 |
| --- | --- | --- | --- |
| `SymbolIconExtension` | Symbol | SymbolIcon | `Symbol`（`SymbolRegular`）、`Filled`（bool）、`FontSize`（默认 16.0）、`Foreground`（Brush，null 时不覆盖） |
| `FontIconExtension` | Glyph | FontIcon | `Glyph`（string，null 归一空串）、`FontFamily`、`FontSize`（默认 `double.NaN`，即沿用继承值）、`Foreground` |
| `ImageIconExtension` | Source | ImageIcon | `Source`（`ImageSource`） |

三者都提供无参构造与一个把内容属性当唯一参数的构造（标记位置写法可用）。

### 示例

```xml
<ui:FluentButton Content="主页" Icon="{ui:SymbolIcon Home24}" />
<ui:FluentButton Content="主页（填充）" Icon="{ui:SymbolIcon Home24, Filled=True}" />
<ui:FluentButton Content="同步" Icon="{ui:FontIcon Glyph=&#xE895;, FontSize=18}" />
<ui:FluentButton Content="项目" Icon="{ui:ImageIcon /Assets/logo.png}" />
```

```csharp
FluentButton open = new FluentButton();
open.Icon = new SymbolIcon(SymbolRegular.Open24);
```

### 备注

- `SymbolIconExtension` 走 `new SymbolIcon(Symbol, FontSize, Filled)`，`Filled=true` 而无同名填充成员时得到空图标（与 `SymbolMapping` 的回落一致）。
- `FontIconExtension` 的 `FontSize` 默认值是 `double.NaN`，只有显式赋值才会下发到图标，否则沿用属性继承链。

---

# 二、展示与容器

## FluentCodeBlock

只读、可选中、跟随主题的代码展示块：继承 `FluentRichTextBox`，用正则给 XAML 与 C# 着色，并可一键复制源码。对应蓝本 `WinformUi` 的同名控件。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Code | string | string.Empty | 要展示的源码；赋值即重新着色。类的 `DefaultProperty`。 |
| CodeLanguage | SyntaxLanguage | SyntaxLanguage.Autodetect | 着色语言。 |
| Text | string（override） | 读写均转走 `Code` | 与代码里的 `Text` 语义一致；setter 把 `null` 归一为空串。`[Browsable(false)]`。 |

继承自 `RichTextBox` / `FluentRichTextBox` 的 `IsReadOnly`、`Document`、`FontFamily`、`FontSize`、`CornerRadius`、`PlaceholderText`、`IsTextSelectionEnabled` 等同样可用。构造函数固定把 `IsReadOnly` 置 `true`、水平与垂直滚动条设为 `Auto`、`FontFamily` 设为 `CodeFamily`、`FontSize` 设为 `13.333`。

### 枚举 / 方法

| 成员 | 说明 |
| --- | --- |
| `SyntaxLanguage` 枚举（`Controls/Input/FluentCodeBlock.cs`） | 四值：`Autodetect`（首个非空字符是 `<` 当 XAML，否则当 C#；空文本按 XAML）、`Xaml`、`CSharp`、`Plain`（不着色）。 |
| `void CopySourceToClipboard()` | 把 `Code` 放进剪贴板（`Code` 为空时什么都不做），等价于蓝本上的复制按钮。剪贴板被别的进程占着时（`CLIPBRD_E_CANT_OPEN`）按 40 毫秒退避重试 5 次，仍打不开就静默放弃——一次复制不该把宿主应用炸掉。 |
| CodeProperty / CodeLanguageProperty | 两项依赖属性标识。 |

### 示例

```xml
<ui:FluentCodeBlock CodeLanguage="Xaml"
                    Code="&lt;ui:FluentButton Content=&quot;确定&quot; Appearance=&quot;Primary&quot; /&gt;" />
```

```csharp
FluentCodeBlock block = new FluentCodeBlock();
block.CodeLanguage = SyntaxLanguage.CSharp;
block.Code = "int answer = 42;";

FluentButton copy = new FluentButton();
copy.Content = "复制源码";
copy.Click += delegate { block.CopySourceToClipboard(); };
```

### 备注

- 着色取 VS 代码配色，明暗两套各一色（注释、字符串、关键字、标签、属性、数字），随 `ApplicationThemeManager.EffectiveTheme` 切换；画刷按颜色缓存并 `Freeze`。
- 与蓝本改选区颜色的做法不同：这里把 `Code` 当唯一存储，每次重建 `Document`，不存在"改了文本忘了重新着色"的窗口；`\r\n` 先归一为 `\n`。
- `Loaded` 订阅 `ApplicationThemeManager.ThemeChanged`、`Unloaded` 退订，主题切换自动重新着色。
- 等宽字体族按 `Fira Code` → `Cascadia Code` → `JetBrains Mono` → `Consolas` 的顺序在系统字体里探测，全部缺失时退回 `Courier New`（进程内缓存一次）。

## FluentScrollBar

Fluent 滚动条：派生自原生 `ScrollBar`。样式给 14 DIP 见方的轨道、6 DIP 粗的滑块（悬停时 8）、最短 24 DIP；`Dynamic` 为真时静止一会儿就淡出，鼠标进入或值变化再淡入，与 WinUI 的自动隐藏一致。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Dynamic | bool | false | 静止后自动淡出；鼠标进入、离开或值变化时重新出现并重新计时。 |
| Timeout | int | 1000 | 淡出前的静止时长（毫秒）；写入定时器时按 `Math.Max(1, Timeout)` 取下限。 |

继承自 `ScrollBar` / `RangeBase` 的 `Orientation`、`Value`、`Minimum`、`Maximum`、`ViewportSize` 等全部沿用原生语义。

### 常量 / 事件

| 成员 | 说明 |
| --- | --- |
| DynamicProperty / TimeoutProperty | 两项依赖属性标识。 |
| FadeDurationMs | `private const double` = 150（淡入淡出时长，不对外）。 |
| 无新增事件 | 使用继承的 `Scroll`、`ValueChanged` 等路由事件。 |

### 示例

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

### 备注

- 淡出用 `DoubleAnimation` 作用于 `OpacityProperty`（150 毫秒，`FillBehavior.HoldEnd`）；`FadeOut` 在鼠标仍停在轨道上、或滑块正在拖动时直接跳过。
- 拖动滑块时指针可能滑出轨道，此时不启动淡出计时。鼠标捕获归模板里的 `Thumb`（原生 `Track` 把捕获放在滑块上），滚动条自身的 `IsMouseCaptured` 在拖动期间仍是假，所以守卫看的是内部拖动标记（`Thumb.DragStarted` 置位、`Thumb.DragCompleted` 复位并重开计时）；`OnMouseLeave` 里保留的 `IsMouseCaptured` 判定只兜住条自身被捕获的情形。
- 样式模板部件：`PART_Track`（类型是本库的 `FluentScrollBarTrack`，见下条）、`Thumb`（最短 24 只写数轴方向：纵向 `MinHeight`、横向 `MinWidth`，跨轴不设，否则 `Min` 会压过模板里的 `Width=6` / `Height=6` 把细条撑成 24 并溢出轨道）、`LineUp` / `LineDown`（横向为 `LineLeft` / `LineRight`），箭头字形分别为 `&#xE70E;` / `&#xE70D;` 与 `&#xE76B;` / `&#xE76C;`，禁用时箭头隐藏。
- `FluentScrollBarTrack` 派生自 `Track`，只多一步：基线排完之后，按滑块的**实际**长度把它的起点沿数轴夹回 `[0, 轨道长 − 滑块长]`。原生 `Track` 用「轨道长 − 逻辑滑块长」算起点，而 `MinHeight` / `MinWidth` 要到夹最终尺寸时才生效，于是起点按未夹过的短长度算、画出来却是被最短夹长的实际长度——内容一长，滑块末端就顶出轨道、压在翻页箭头按钮上，120 高的条能量出 16 DIP 的越界（其中 4 DIP 画出滚动条自身边界）。自定义轨道让末端贴齐轨道末端、视觉上的最短 24 照旧保留，位置语义与蓝本一致（蓝本是先 `Math.Max` 夹长度、再算 `travel`）。宿主自铺模板时可直接用该类型；沿用原生 `Track` 则退回上述越界行为。
- 构造函数调用 `ApplicationThemeManager.EnsureInstalled(this)`，取色全走令牌资源。
- 本章的样式字典同时给**原生 `ScrollBar`** 注册了隐式样式（`Themes/Controls/FluentScroll.xaml` 里两份模板的 `TargetType` 写的是基类 `ScrollBar`，一套模板喂两边），所以多行 `FluentTextBox`、原生 `ListBox` / `DataGrid` 这类「控件模板内部」的滚动条也是同款细条（轨道 14、滑块 6、悬停 8），不会退回 Win32 经典箭头条。`FluentScrollBar` 按精确类型仍取自己那条样式，淡出行为不受影响。宿主想退回系统外观，在自己的 `Resources` 里覆盖一条 `TargetType="ScrollBar"` 的样式即可。

## FluentScrollViewer

Fluent 滚动查看器：派生自原生 `ScrollViewer`，默认把细滚动条浮在内容之上（不占布局宽度），关掉 `IsOverlayScrollBars` 后回到传统布局。滚动、键盘与滚轮行为全部沿用原生。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsOverlayScrollBars | bool | true | 滚动条是否浮在内容之上（模板里让内容 `Grid.RowSpan` / `ColumnSpan` 均为 2）。 |
| CornerRadius | CornerRadius | new CornerRadius(0) | 外壳 Border 的圆角。 |
| ScrollOffset | double | 0（等同只读的 `VerticalOffset`） | 蓝本命名的别名：读即 `VerticalOffset`，写即 `ScrollToVerticalOffset`（蓝本那份是 `int`，WPF 的偏移量是 `double`）。赋值自动夹到 `[0, ScrollableHeight]`，与蓝本的钳位一致。普通 CLR 属性（`[Browsable(false)]` + 隐藏序列化），不是依赖属性；主用法仍是原生名。 |

### 常量 / 事件

| 成员 | 说明 |
| --- | --- |
| IsOverlayScrollBarsProperty / CornerRadiusProperty | 两项依赖属性标识。 |
| 无新增事件 | 使用继承的 `ScrollChanged` 等。 |

### 示例

```xml
<ui:FluentScrollViewer CornerRadius="8" IsOverlayScrollBars="True">
    <StackPanel>
        <ui:FluentLabel Text="第一段" />
        <ui:FluentLabel Text="第二段" />
    </StackPanel>
</ui:FluentScrollViewer>
```

### 备注

- 样式把 `HorizontalScrollBarVisibility` 与 `VerticalScrollBarVisibility` 都设为 `Auto`、`Background` 设为 `Transparent`，模板内部使用两枚 `ui:FluentScrollBar`（`PART_VerticalScrollBar` / `PART_HorizontalScrollBar`，均 `Dynamic="True"`，单向绑定 `VerticalOffset` / `HorizontalOffset` 与 `ScrollableHeight` / `ScrollableWidth`）。
- 浮层模式（`IsOverlayScrollBars="True"`，默认）下细条画在内容之上，而淡出只把 `Opacity` 降到 0——WPF 里透明的元素照旧参与命中测试，所以条所占那 14 DIP 内的点击仍归滚动条（翻页、拖滑块），底下的内容收不到。内容紧贴右边缘就要点（自定义的窄容器、行内小按钮）时，设 `IsOverlayScrollBars="False"` 让条退回自己那一列即可。
- 构造函数调用 `ApplicationThemeManager.EnsureInstalled(this)`。
- 纵向滚动位置另有蓝本同名入口 `ScrollOffset`（`VerticalOffset` / `ScrollToVerticalOffset` 的别名）；原生名与 `ScrollChanged` 仍是主用法，横向没有对应别名。

## FluentCarousel

轮播：一次显示一页，底部圆点跳页、两侧箭头翻页，可自动播放，标题与说明直接叠在图上。对应蓝本 `FluentCarousel`。WPF 侧改成了模板控件（页面由 `PART_SlideHost` 承载，圆点与箭头是真按钮），切换动画走 `Opacity` 与 `TranslateTransform`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | FluentCarouselItemCollection | 构造时创建的集合（只读依赖属性） | 按顺序排列的各页。`ContentProperty`，XAML 里直接写子元素即可填充。 |
| ItemsSource | IEnumerable | null | 数据源形式的页面；赋值即覆盖 `Items`，其中非 `FluentCarouselItem` 的条目被忽略。 |
| SelectedIndex | int | -1 | 当前页下标，空集合为 -1，越界夹到最后一页；直接赋值是"跳页"（不动画）。类的 `DefaultProperty`。 |
| Interval | int | 4000 | 一页停留多少毫秒后自动翻下一页，下限 `MinimumInterval`（200）。 |
| TransitionDuration | int | 350 | 翻页动画耗时（毫秒），0 表示瞬间切完，负值夹到 0。 |
| Transition | FluentCarouselTransition | Slide | 翻页用滑动、淡入淡出还是直接切。 |
| ImageFit | FluentCarouselImageFit | Zoom | 图片在画框里的填充方式（`AffectsMeasure`）。 |
| AutoScroll | bool | true | 是否自动往下翻。 |
| PauseOnHover | bool | true | 指针停在幻灯片上时是否暂缓自动播放。 |
| ShowIndicators | bool | true | 是否显示底部跳页圆点。 |
| ShowArrows | bool | true | 是否显示左右箭头。 |
| ShowCaptions | bool | true | 是否在图片上叠加标题与说明。 |

### 只读属性

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| ItemCount | int | 页数（`[Browsable(false)]`）。 |
| IsAnimating | bool | 是否正处于两页之间的动画里。 |

### 枚举

| 枚举 | 成员 |
| --- | --- |
| FluentCarouselTransition | `Slide`（新页把当前页沿条带推出）、`Fade`（交叉淡入淡出）、`None`（立即切换，不动画）。 |
| FluentCarouselImageFit | `Zoom`（等比放大铺满、超出裁掉）、`Fit`（等比缩进画框、留白）、`Stretch`（直接拉伸）、`Center`（原尺寸居中）。映射到 WPF `Stretch`：Zoom→UniformToFill、Fit→Uniform、Stretch→Fill、Center→None。 |

### 常量

| 常量 | 类型 | 值 | 说明 |
| --- | --- | --- | --- |
| PartSlideHost | string | "PART_SlideHost" | 幻灯片 `ItemsControl` 模板部件名。 |
| PartIndicatorHost | string | "PART_IndicatorHost" | 跳页圆点 `ItemsControl` 模板部件名。 |
| PartPreviousButton | string | "PART_PreviousButton" | 上一页按钮部件名。 |
| PartNextButton | string | "PART_NextButton" | 下一页按钮部件名。 |
| ArrowSize | double | 32 | 箭头按钮边长（DIP）。 |
| DotSize | double | 7 | 跳页圆点直径（DIP）。 |
| DotGap | double | 6 | 圆点间距（DIP）。 |
| DotHitSize | double | 13（DotSize + DotGap） | 圆点命中宽。 |
| CaptionBand | double | 62 | 标题 / 说明底带高度（DIP）。 |
| MinimumInterval | int | 200 | 自动播放最短间隔（毫秒）。 |
| PreferredWidth | double | 560 | 无约束时的默认宽。 |
| PreferredHeight | double | 260 | 无约束时的默认高。 |
| ItemsPropertyKey | DependencyPropertyKey | — | `Items` 的只读标识。 |

### 事件

| 事件 | 委托 | 说明 |
| --- | --- | --- |
| SelectedIndexChanged | EventHandler | 正在显示的页发生变化时触发（`DefaultEvent`）。 |
| ItemClicked | MouseButtonEventHandler | 点击幻灯片本体时触发，坐标用 `e.GetPosition(carousel)` 取。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| `void Next()` | 翻到下一页，到底后回到第一页（带动画）。 |
| `void Previous()` | 翻到上一页，到顶后回到最后一页（带动画）。 |
| `void Select(int index)` | 带动画跳到某一页，越界按 `SelectedIndex` 规则夹取。 |
| `FluentCarouselItem AddItem(FluentCarouselItem item)` | 加入一页并返回该页；`null` 抛 `ArgumentNullException`。 |
| `FluentCarouselItem AddItem(ImageSource image, string title)` | 以图片和标题新建一页并加入。 |
| `FluentCarouselItem AddItem(ImageSource image, string title, string description)` | 以图片、标题和说明新建一页并加入。 |
| `void RemoveItem(FluentCarouselItem item)` | 摘掉一页；不在集合里时什么都不做。 |
| `void ClearItems()` | 清空所有页。 |

### 示例

```xml
<ui:FluentCarousel Interval="5000" Transition="Fade" ItemClicked="OnSlideClicked">
    <ui:FluentCarouselItem Image="/Assets/banner1.png" Title="第一步" Description="安装并引用 WpfUi.Common" />
    <ui:FluentCarouselItem Image="/Assets/banner2.png" Title="第二步" Description="合并主题字典" />
    <ui:FluentCarouselItem Image="/Assets/banner3.png" Title="第三步" Description="替换控件前缀" />
</ui:FluentCarousel>
```

```csharp
FluentCarousel carousel = new FluentCarousel();
carousel.AddItem(new BitmapImage(new Uri("pack://application:,,,/Assets/banner1.png")), "第一步");
carousel.Select(0);
carousel.Next();
```

### 备注

- 自动播放表只在"已加载 + 可见 + 启用 + 至少两页 + AutoScroll"且（未悬停或关了 `PauseOnHover`）且不在切换动画中时运行；`Unloaded` 立即停表，藏在画廊页后不会继续轮播。
- `MeasureOverride` 在无限约束下退回 560×260，绝不报无限尺寸。
- 样式（`Themes/Controls/FluentCarousel.xaml`）给 `Background = CardBackgroundFillDefaultBrush`、`MinHeight = 80`、`Focusable = True` 与 `UiFocusVisual` 焦点框；箭头字形为 `&#xF2AB;` / `&#xF2B1;`。
- 模板配套的两个转换器为 public：`FluentCarouselIndexEqualsConverter`（`IMultiValueConverter`，判断圆点是否为当前页）与 `FluentCarouselImageFitConverter`（`IValueConverter`，把 `FluentCarouselImageFit` 换算成 `Stretch`）。
- `FluentCarouselItemCollection` 派生自 `ObservableCollection<FluentCarouselItem>` 并实现 `IAddChild`：XAML 子元素必须是 `FluentCarouselItem`，文本子元素抛 `InvalidOperationException`；还提供 `int Add(ImageSource image, string title)` 重载。

## FluentCarouselItem

`FluentCarousel` 的一页：一张图，图上可叠标题与说明。sealed，派生自 `DependencyObject`（蓝本是普通对象，这里做成依赖属性以便模板绑定即时反映运行期改动）。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | ImageSource | null | 页面图片；留空则该页只剩底色。 |
| Title | string | string.Empty | 叠在图片上的主标题。 |
| Description | string | string.Empty | 标题下方那行更安静的说明。 |
| Tag | object | null | 随页面携带的应用数据。 |
| HasCaption | bool | — | 只读依赖属性（`RegisterReadOnly`）：标题或说明非空即为真，供模板决定是否铺底带。 |

### 构造函数 / 方法

| 成员 | 说明 |
| --- | --- |
| `FluentCarouselItem()` | 空白一页。 |
| `FluentCarouselItem(ImageSource image, string title)` | 图片 + 标题。 |
| `FluentCarouselItem(ImageSource image, string title, string description)` | 图片 + 标题 + 说明。 |
| `override string ToString()` | 返回 `Title`。 |

## FluentTransitioningContentControl

单页内容宿主：换页时不硬切，而是播一段动画。派生自 `ContentControl`，蓝本的 `Show(Control)` 退化为 `Content` 赋值（另保留同名方法外壳），动画由 `Storyboard` 作用于模板里的 `PART_ContentPresenter`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Transition | FluentContentTransition | Fade | 换页时播放哪种动画。 |
| Duration | int | 260（`DefaultDuration`） | 换页动画时长（毫秒），0 表示直接切页；负值夹到 0（`MinimumDuration`）。 |
| IsTransitioning | bool | false | 只读依赖属性（`RegisterReadOnly`）：是否有一段换页动画正在播放。 |
| Content | object（继承） | null | 要显示的那一页；`DefaultProperty`。 |

### 枚举

`FluentContentTransition` 六值：`None`（不动画）、`Fade`（新页淡入、旧页淡出）、`SlideLeft`（页面向左行进，新页自右侧入场）、`SlideRight`（新页自左侧入场）、`SlideUp`（新页自下方入场）、`SlideDown`（新页自上方入场）。

### 事件

| 事件 | 委托 | 说明 |
| --- | --- | --- |
| TransitionStarted | EventHandler | 一次换页动画开始播放时触发。 |
| TransitionCompleted | EventHandler | 换页动画播完（或被直接收尾）时触发。 |

### 常量 / 方法

| 成员 | 值 / 说明 |
| --- | --- |
| PartContentPresenter | `"PART_ContentPresenter"`（public const string） |
| DefaultDuration | `public const int` = 260 |
| MinimumDuration | `public const int` = 0 |
| `void Show(object page)` | 蓝本 `Show(Control page)` 的等价外壳，内部就是 `Content = page`。 |
| IsTransitioningPropertyKey / IsTransitioningProperty | 只读依赖属性标识。 |

### 示例

```xml
<ui:FluentTransitioningContentControl x:Name="PageHost" Transition="SlideUp" Duration="260"
                                      TransitionCompleted="OnPageShown" />
```

```csharp
PageHost.Show(new FluentLabel { Text = "第二页" });
```

### 备注

- 只有模板已就位、已加载且可见、`Duration > 0` 且 `Transition != None` 时才播动画，否则直接补发 `TransitionCompleted`。
- 连续换页用 `HandoffBehavior.Compose`，新动画从旧动画的当前值接着走，页面不会先弹回原点；`SizeChanged` 与 `Unloaded` 会立即收尾动画，不留半透明内容。
- 淡入位移按入场时的边长计算（以控件宽 / 高为单位），旧页不再"同时"参与动画，这与 wpfui / WinUI 的 `TransitioningContentControl` 一致。
- 该类覆盖了 `DefaultStyleKey`，隐式样式在 `Themes/Controls/FluentClock.xaml` 中提供；若模板取不到（`PART_ContentPresenter` 为空）换页会退化成硬切。

## FluentCoverView

封面墙：等大的封面块按行排布、下方带标题行，聚焦块套强调色描边，行装不下时滚轮滚动。对应蓝本 `FluentCoverView`，与蓝本同为 `OnRender` 自绘（保留手算网格矩形表）。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | 构造时创建的集合（只读依赖属性） | 按顺序排列的封面块。`ContentProperty`，可在 XAML 里直接写子元素。 |
| SelectedIndex | int | -1 | 套强调色框的块下标；空集合或负值收敛为 -1，越界夹到最后一块。`DefaultProperty`。 |
| ItemSize | Size | new Size(140, 116) | 单个块的尺寸（含标题行），两轴下限 `MinimumItemSize`，非有限分量一并落到下限。 |
| Gap | int | 8 | 块间距（横纵同值），负值夹到 0。 |
| Columns | int | 0 | 每行块数，0 表示按宽度尽量排满，负值夹到 0。 |
| ShowDescription | bool | true | 是否在标题下方再画一行说明。 |

### 只读属性

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| ItemCount | int | 块数。 |
| SelectedItem | FluentCoverItem | 聚焦的块，空画廊为 null。 |
| RowCount | int | 当前宽度下需要的行数。 |

### 常量

| 常量 | 类型 | 值 | 说明 |
| --- | --- | --- | --- |
| CaptionHeight | double | 40 | 块底部标题区高度（DIP）；蓝本为 34，本库标题下多一行说明，34 会切掉下沿，故取 40。 |
| ScrollBarWidth | double | 6 | 自绘滚动条宽（DIP）。 |
| ScrollBarMinimumThumb | double | 28 | 滚动条滑块最短长度（DIP）。 |
| MinimumItemSize | double | 24 | 块尺寸下限（DIP）。 |
| PreferredWidth | double | 480 | 无约束时的默认宽。 |
| PreferredHeight | double | 320 | 无约束时的默认高。 |

### 事件

| 事件 | 委托 | 说明 |
| --- | --- | --- |
| SelectedIndexChanged | EventHandler | 聚焦的块发生变化时触发（`DefaultEvent`）。 |
| ItemClicked | EventHandler | 点击某块后触发（该块此时已聚焦）。 |

### 示例

```xml
<ui:FluentCoverView Columns="4" Gap="10" ItemSize="160,128" SelectedIndexChanged="OnCoverPicked">
    <ui:FluentCoverItem Image="/Assets/cover1.png" Label="封面一" Description="2026-01-01" />
    <ui:FluentCoverItem Image="/Assets/cover2.png" Label="封面二" Description="2026-02-01" />
</ui:FluentCoverView>
```

```csharp
FluentCoverView wall = new FluentCoverView();
wall.Items.Add(new BitmapImage(new Uri("pack://application:,,,/Assets/cover3.png")), "封面三");
wall.SelectedIndex = 0;
```

### 备注

- 可覆写点（`protected virtual`）：`ColumnCount()`、`Arrange()`、`EnsureVisible(int)`、`HitTest(Point)`、`PaintTile(...)`、`PaintCaption(...)`、`DrawCovered(...)`、`PaintScrollBar(...)`、`OnSelectedIndexChanged(EventArgs)`、`OnItemClicked(EventArgs)`。
- 点选后的 `EnsureVisible` 由蓝本的瞬移改为时长 `FluentMetrics.MediumAnimationDuration`（170 毫秒）的滚动动画；滚轮保持逐行瞬移（一步 = `ItemSize.Height + Gap`）。
- 键盘：左 / 右 ±1，上 / 下 ±列数，Home / End 到两端；焦点环仅在键盘导航后自绘在选中块内缩 1 DIP 处，样式的 `FocusVisualStyle` 置空以免两层框。
- 悬停换手型光标并换更重一档的 `ControlAltFillQuarternaryBrush` 底板；未赋 `Background` 时透出父级底色，设了则按 `FluentMetrics.CardCornerRadius` 铺圆角。
- 样式（`Themes/Controls/FluentCover.xaml`）给 `MinWidth` 140、`MinHeight` 100、`Focusable = True` 与正文令牌字体。

## FluentCoverItem 与 FluentCoverItemCollection

`FluentCoverFlow` 与 `FluentCoverView` 共用的一枚封面块，对应蓝本 `FluentCoverItem`。sealed，派生自 `DependencyObject`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | ImageSource | null | 封面图；留空则只剩底板。 |
| Label | string | string.Empty | 块下方的一行标题；赋 null 归一为空串。 |
| Description | string | string.Empty | 第二行说明（封面墙用，封面流忽略）；赋 null 归一为空串。 |
| Tag | object | null | 随块携带的应用数据。 |

构造函数：`FluentCoverItem()`、`FluentCoverItem(ImageSource image, string label)`、`FluentCoverItem(ImageSource image, string label, string description)`；`ToString()` 返回 `Label`。

### FluentCoverItemCollection

派生自 `ObservableCollection<FluentCoverItem>` 并实现 `IAddChild`，供两个封面控件共用。

| 成员 | 说明 |
| --- | --- |
| `int Add(ImageSource image, string label)` | 由一张图片和标题追加一块，返回新块下标。 |
| `IAddChild.AddChild(object)` | 只接受 `FluentCoverItem`，否则抛 `ArgumentException`。 |
| `IAddChild.AddText(string)` | 一律抛 `InvalidOperationException`（不支持文本子元素）。 |
| `InsertItem` / `SetItem` | 拒绝 `null`（抛 `ArgumentNullException`），随后回调宿主。 |
| `RemoveItem` / `ClearItems` | 随后回调宿主。 |

结构变化后先 `owner.InvalidateVisual()`，再经 internal 接口 `IFluentCoverOwner.CoverItemsChanged()` 让宿主夹回选区（语义与蓝本一致）。

## FluentCoverFlow

封面流：横向一条带，聚焦块满尺寸居中，邻块按距离逐层缩小、变暗并向外"倾斜"。方向键、滚轮、点击邻块、拖拽条带都能翻页。对应蓝本 `FluentCoverFlow`，同为 `OnRender` 自绘。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | 构造时创建的集合（只读依赖属性） | 封面块集合。`ContentProperty`。 |
| SelectedIndex | int | -1 | 居中的那块下标；空集合或负值收敛为 -1，越界夹到最后一块；赋值带动画。`DefaultProperty`。 |
| ItemSize | Size | new Size(150, 112) | 聚焦块尺寸（邻块由此缩放），两轴下限 `MinimumItemSize`。 |
| Overlap | int | 55 | 邻块向中心推进的距离占块宽的百分比，夹到 6..100。 |
| NeighbourScale | int | 72 | 紧邻块相对聚焦块的尺寸百分比，夹到 `MinimumNeighbourScale`(40)..100。 |
| Perspective | int | 40 | 邻块向外倾斜的程度（占块高百分比），夹到 0..`MaximumPerspective`(100)。 |
| ShowLabels | bool | true | 是否在块下方画标题。 |
| TransitionDuration | int | FluentMetrics.SlowAnimationDuration（250） | 聚焦动画时长（毫秒），0 表示瞬切，负值夹到 0。 |

### 常量

| 常量 | 类型 | 值 | 说明 |
| --- | --- | --- | --- |
| VisibleRankCount | int | 5 | 中心两侧各画的邻块阶数。 |
| MinimumNeighbourScale | int | 40 | 邻块缩放率下限。 |
| MaximumPerspective | int | 100 | 透视度上限。 |
| MinimumItemSize | double | 8 | 块尺寸下限（DIP）。 |
| LabelBand | double | 22 | 标题带预留高度（DIP）。 |
| DragThreshold | double | 6 | 进入拖拽所需的移动距离（DIP）。 |
| PreferredWidth | double | 520 | 无约束时的默认宽。 |
| PreferredHeight | double | 220 | 无约束时的默认高。 |

### 只读属性 / 事件 / 方法

| 成员 | 说明 |
| --- | --- |
| ItemCount（int） | 块数。 |
| SelectedItem（FluentCoverItem） | 聚焦的块，空集合为 null。 |
| SelectedIndexChanged（EventHandler） | 聚焦块变化时触发（`DefaultEvent`）。 |
| ItemClicked（EventHandler） | 点击某块（非拖拽）后触发。 |
| `void SelectNext()` / `void SelectPrevious()` | 向后 / 向前翻一块（带动画）。 |

### 示例

```xml
<ui:FluentCoverFlow x:Name="Gallery" Overlap="60" NeighbourScale="70" Perspective="45"
                    ItemSize="180,120" ItemClicked="OnGalleryPick" />
```

```csharp
Gallery.Items.Add(new BitmapImage(new Uri("pack://application:,,,/Assets/cover1.png")), "封面一");
Gallery.SelectedIndex = 1;
Gallery.SelectNext();
```

### 备注

- 几何语义逐条照搬蓝本：距离衰减 `pow(NeighbourScale/100, |d|)`、步进 `round(ItemSize.Width * Overlap/100 * scale)`、透明度 `255/(1+|d|*0.9)`、聚焦判定 `|d| < 0.5`、只画中心 ±5 阶。
- 偏移动画是私有依赖属性 `Offset` 上的 `DoubleAnimation` + `CubicEase(EaseOut)`（即蓝本的三次缓出公式），时长走 `TransitionDuration`。
- 鼠标按下显式 `CaptureMouse`（蓝本靠 WinForms 隐式捕获），拖拽超过 `DragThreshold` 后松手做取整吸附，否则命中即选中并抛 `ItemClicked`；滚轮 `Delta < 0` 表示下一块。
- 键盘只处理左 / 右 / Home / End（蓝本同款）；蓝本未画焦点框，这里同样不自绘，样式里 `FocusVisualStyle` 置空。
- 样式（`Themes/Controls/FluentCover.xaml`）给 `MinWidth` 120、`MinHeight` 80、`Foreground = TextFillPrimaryBrush` 与正文字体令牌。

## FluentGifImage

动图宿主：在圆角、可描边的表面内逐帧播放 GIF，可暂停在某一帧；静态图走单帧路径，退化成一个带圆角描边的图片面。对应蓝本 `FluentGifImage`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | ImageSource | null | 要显示的图片，动图逐帧播放。`DefaultProperty`；赋新图先停表清帧表再重新解码，`AutoPlay` 为真时立即开播。 |
| SizeMode | Stretch | Stretch.Uniform | 铺排方式（对应蓝本的 `SizeMode`）：`Uniform` 等比居中、`Fill` 铺满拉伸、`None` 原尺寸按 Padding 摆放，另支持 `UniformToFill`。 |
| CornerRadius | int | 4 | 圆角半径（DIP），负值夹到 0，0 保持直角。 |
| ShowBorder | bool | true | 是否绘制 Fluent 立体描边。 |
| Padding | Thickness | new Thickness(0) | 内边距（DIP），参与铺排计算；沿用 WPF `Control` 自带的同名依赖属性，本控件不另行注册。 |
| AutoPlay | bool | true | 赋图即播；置 false 立即停表，置 true 立即开播。 |

### 只读属性

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| IsPlaying | bool | 是否正在逐帧推进。 |
| CanAnimate | bool | 当前图片是否携带多个可播放帧（解码帧数 > 1）。 |
| FrameCount | int | 解码出的帧数；静态图为 1，未赋图为 0。 |
| FrameIndex | int | 自图片赋值以来推进的帧数；静态图恒为 0。 |

### 常量 / 事件 / 方法

| 成员 | 说明 |
| --- | --- |
| PreferredWidth / PreferredHeight | `public const double` = 160 / 160（无约束时的自然尺寸）。 |
| DefaultFrameDelayMs | `public const int` = 100（帧延迟元数据缺失或非法时的兜底时长，毫秒）。 |
| ImageProperty / SizeModeProperty / CornerRadiusProperty / ShowBorderProperty / AutoPlayProperty | 五项依赖属性标识（`Padding` 沿用 `Control` 自带项，不在此列）。 |
| FrameChanged（EventHandler） | 每帧推进后触发（蓝本无独立事件，帧通知内藏在重绘里）。 |
| `void Play()` | 开始逐帧推进；会把 `AutoPlay` 一并置回 true，仅多帧图有效。 |
| `void Pause()` | 冻结在当前帧；再次 `Play()` 从当前帧继续，不回头。 |

### 示例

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

### 备注

- 帧来源：`Image` 赋为 `BitmapFrame` 时直接取其 `Frames`；赋为带 `UriSource` 的 `BitmapImage` 时用 `BitmapDecoder` 重新解码取帧；取不到多帧即按静态图处理。
- 帧推进用 `DispatcherTimer`，帧延迟读自 `BitmapMetadata` 的 `/grctlext/Delay`（单位 1/100 秒），缺省或非正按 100 毫秒补。
- 圆角裁剪走 `PushClip(RectangleGeometry)`，描边走 `FluentPainting.DrawElevationBorder`；取色全部走 `ApplicationThemeManager.Palette` 令牌，切主题自动重绘。
- 构造里 `Focusable = false`（对应蓝本的 `TabStop = false`），`Unloaded` 停表，杜绝控件销毁后仍有帧回调；位图由 WPF GC 管理，无需手工释放。
- 样式（`Themes/Controls/FluentMedia.xaml`）只给 `MinWidth` / `MinHeight` 16 与 `SnapsToDevicePixels`，不铺模板。

## FluentCompareSlider

前后对比滑块：拖动分割线在两幅图之间切换可见比例。对应蓝本 `FluentCompareSlider`，与蓝本同为自绘 `Control`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| BeforeImage | ImageSource | null | 分割线左侧显示的图（"之前"）。 |
| AfterImage | ImageSource | null | 分割线右侧显示的图（"之后"）。 |
| Value | double | 50.0 | 分割线位置，按宽度百分比计（0..100，越界夹取），`BindsTwoWayByDefault`。 |
| ImageLayout | Stretch | Stretch.Uniform | 两图的铺排方式（蓝本 `PictureBoxSizeMode.Zoom` 的等价）。 |
| CornerRadius | double | FluentMetrics.ControlCornerRadius（4） | 画面圆角，负值夹到 0。 |

### 常量 / 事件

| 成员 | 说明 |
| --- | --- |
| DividerWidth | `public const double` = 2（分割线粗细，DIP）。 |
| HandleDiameter | `public const double` = 30（把手直径，DIP）。 |
| PreferredWidth / PreferredHeight | `public const double` = 320 / 200（无约束时的自然尺寸）。 |
| GlyphSize | `public const double` = 12（把手内箭头的字形框边长）。 |
| ValueChanged（EventHandler） | 值变化后触发（`DefaultEvent`），仅当夹取后的值真的变化才触发。 |

### 示例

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

### 备注

- 拖拽用 `CaptureMouse`，指针拖出手心不断线，失捕获即结束；`Cursor` 为 `SizeWE`。
- 键盘：左 / 右方向键一步 ±1，按住 Shift ±10，Home / End 到 0 / 100；WPF 里 Down 与 Left、Up 与 Right 同向，方便垂直布局。
- 焦点外框只在键盘操作后出现（`IsKeyboardFocused` + 键盘导航标记），鼠标点选不画。
- 半透明令牌画刷直接上屏，不再手工 `BlendOverParent`，交给 WPF 合成器。
- 样式（`Themes/Controls/FluentMedia.xaml`）给 `MinWidth` 120、`MinHeight` 80 与 `UiFocusVisual`。

## FluentPreviewSlider

预览拖动滑块：拖动时在把手上方浮出当前帧缩略图，适合视频进度、时间轴一类的"拖动看帧"场景。对应蓝本 `FluentPreviewSlider`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | ImageSource | null | 主图（一般是横向帧条）。 |
| FrameCount | int | 1 | `Image` 里横向排布的帧数，1 表示整图即一帧；下限 1。 |
| Minimum | double | 0.0 | 量程下端。 |
| Maximum | double | 100.0 | 量程上端。 |
| Value | double | 0.0 | 当前进度，夹到 `Minimum`..`Maximum`，`BindsTwoWayByDefault`。 |
| PreviewWidth | int | 160 | 预览浮窗宽（DIP），下限 32。 |
| PreviewHeight | int | 90 | 预览浮窗高（DIP），下限 24。 |
| FrameProvider | `Func<double, ImageSource>` | null（未赋值即未设置） | 按量程取值生成预览帧的回调，优先级高于 `FrameCount` 帧条切图。非依赖属性（委托不可序列化），只做代码级注入，`[Browsable(false)]`。 |

### 常量 / 事件

| 成员 | 说明 |
| --- | --- |
| ThumbSize | `public const double` = 14（把手直径，DIP）。 |
| TrackHeight | `public const double` = 4（轨道粗细，DIP）。 |
| TrackStripHeight | `public const double` = 28（底部轨道条带高度，DIP）。 |
| PreferredWidth / PreferredHeight | `public const double` = 320 / 200（无约束时的自然尺寸）。 |
| ValueChanged（EventHandler） | 量程变化（拖拽、键盘或代码赋值皆可触发），`DefaultEvent`。 |
| DragStarted（EventHandler） | 开始拖动时触发。 |
| DragCompleted（EventHandler） | 拖动结束（浮窗收起后）触发。 |

### 示例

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

### 备注

- 触发时序与蓝本一致：先落值、再发 `DragStarted`、最后弹预览。
- 帧条切图用 `CroppedBitmap`（引用式裁剪，零拷贝、无需释放）；预览浮窗是 `Popup`（`Placement = Top` 自动翻转），底色取不透明的 `SolidBackgroundFillQuarternaryBrush`，不抢焦点。
- 键盘与滚轮一步走的量程为 `(Maximum - Minimum) / 100`，Home / End 到两端；`Cursor` 为 `Hand`。
- `Unloaded` 只收起 Popup，蓝本 `Dispose` 里销毁浮窗的路径在 WPF 由 GC 接管。
- 样式（`Themes/Controls/FluentMedia.xaml`）给 `MinWidth` 120、`MinHeight` 80 与 `UiFocusVisual`。

## FluentRatingControl

星级评分：自绘的五角星条，支持鼠标、键盘与只读模式。对应蓝本 `FluentRatingControl`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | int | 0 | 当前分值，钳到 0..`Maximum`，`BindsTwoWayByDefault`。 |
| Maximum | int | 5 | 星星总数，最小 1；改小时分值同步收敛。 |
| ReadOnly | bool | false | 只读模式：不接受鼠标 / 键盘改分，光标回到箭头。 |

### 常量 / 事件 / 方法

| 成员 | 说明 |
| --- | --- |
| StarCellSize | `public const double` = 28（单颗星的方形格子边长，DIP）。 |
| StarInset | `public const double` = 4（星与星之间留出的余量，DIP）。 |
| StarStrokeThickness | `public const double` = 1.4（未选中星星的描边粗细）。 |
| ValueProperty / MaximumProperty / ReadOnlyProperty | 三项依赖属性标识。 |
| ValueChanged（EventHandler） | 分值变化后触发。 |
| `void Reset()` | 把分值清零。 |
| `static Geometry CreateStarGeometry(Rect bounds)` | 生成十点多边形星形（外半径 = 短边一半，内半径 = 0.45 倍，首顶点朝上），与蓝本 `StarPath` 同一套几何。 |
| `protected virtual void OnValueChanged(EventArgs e)` | 事件触发点，供子类拦截。 |

### 示例

```xml
<ui:FluentRatingControl Value="{Binding Score}" Maximum="5" ValueChanged="OnScoreChanged" />
<ui:FluentRatingControl Value="4" ReadOnly="True" />
```

```csharp
FluentRatingControl rating = new FluentRatingControl();
rating.Maximum = 5;
rating.Value = 3;
```

### 备注

- 自然尺寸为 `StarCellSize × Maximum + StarInset`（高 28）；父级限宽时星形按 `Math.Min(Height - 4, (Width - 4) / Maximum)` 自行收敛。
- 悬停 / 点击命中第几颗星由坐标整除算出；按下即定分（蓝本用 MouseUp，这里用 Down 更贴 WPF 手感）。
- 键盘：左 / 下减一分，右 / 上加一分，Home 置首星、End 满星、Esc 清零；`ReadOnly` 时全部短路。
- 已选星填 `SystemAccentColorPrimaryBrush`，未选星描 `ControlStrongStrokeDefaultBrush`，禁用时换对应弱化令牌。
- 样式（`Themes/Controls/FluentChoice.xaml`）给 `MinWidth` 60、`MinHeight` 28、`UiFocusVisual`，并在 `ReadOnly = False` 时把光标设为手型。

## FluentThumbRate

点赞 / 点踩：一对并排的拇指图标，再点同一枚回到未选。对应蓝本 `FluentThumbRate`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | int | 0 | 评分：1 = 赞，-1 = 踩，0 = 未选；越界夹到 -1..1，`BindsTwoWayByDefault`。 |

### 常量 / 事件 / 方法

| 成员 | 说明 |
| --- | --- |
| ItemHitWidth | `public const double` = 32（单枚拇指热区宽，DIP）。 |
| ItemHeight | `public const double` = 28（单枚拇指热区高，DIP）。 |
| GlyphFontSize | `public const double` = 12（拇指字形字号）。 |
| ValueProperty | 依赖属性标识。 |
| ValueChanged（EventHandler） | 评分变化后触发。 |
| `void Reset()` | 取消当前评价（置 0）。 |
| `protected virtual void OnValueChanged(EventArgs e)` | 事件触发点。 |
| `protected Rect LikeRect` / `protected Rect DislikeRect` | 赞 / 踩热区矩形（分别为 `(0, (H-28)/2)` 与 `(W-32, (H-28)/2)` 起、32×28）。 |
| `protected int HoverValue` | 悬停预览：1 落在赞、2 落在踩、0 不在任何格上。 |

### 示例

```xml
<ui:FluentThumbRate Value="{Binding Rating}" ValueChanged="OnRate" />
```

```csharp
FluentThumbRate rate = new FluentThumbRate();
rate.Value = 1;
rate.Reset();
```

### 备注

- 字形取 `SymbolRegular.ThumbLike24`（0xF820）与 `SymbolRegular.ThumbDislike24`（0xF81E），字号 12，与蓝本逐条一致；选中走强调色 `SystemAccentColorPrimaryBrush`，未选走 `TextFillSecondaryBrush`，禁用走 `TextFillDisabledBrush`。
- 自然尺寸为两枚 32×28 的格子（总宽 72、高 32），与蓝本默认 `Size = 72,32` 一致；样式给 `MinWidth` 72、`MinHeight` 32、手型光标与 `UiFocusVisual`。
- 悬停 / 选中时在该格铺一枚 `SubtleFillSecondaryBrush` 圆角胶囊；父级限宽时热区随之收敛。
- 键盘：左 / 上切赞，右 / 下切踩，Esc 直接清零；再点同一枚取消，与蓝本一致。

## FluentSparkline

迷你走势图（蓝本 `WinformUi` 无对应控件，属本库补充）：把一串数值画成折线 / 面积 / 柱状，用来塞进表格单元格、卡片角落这类放不下一张完整图表的地方——只表达「这段数据在往哪走」。`OnRender` 自绘控件，直接继承 `Control`，`Themes/Controls/*.xaml` 里没有它的样式（连隐式样式都没有，取色在代码里走调色板）。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Kind | FluentSparklineKind | `FluentSparklineKind.Line` | 画法：`Line` 一条折线（最省地方，读走向）、`Area` 折线下方填到绘图区底边（读量级）、`Column` 逐点一根柱子（读离散对比）。标识符 `KindProperty`。 |
| ItemsSource | IEnumerable | null | 数值序列：集合里直接放数字（`double` / `int` / `decimal` …）即可，放对象时配 `ValuePath` 指到数值属性。集合实现 `INotifyCollectionChanged` 时增删自动重绘。标识符 `ItemsSourceProperty`。 |
| ValuePath | string | `string.Empty` | 从每个数据项取数值的属性路径，支持点号分段；为空表示数据项本身就是数字。标识符 `ValuePathProperty`。 |
| Minimum | double | NaN | 纵轴下界：保持 NaN 按数据自动取值；±无穷一律当作未设置（收回 NaN），有限值原样保留。同一列里几行要比高低时钉死它。标识符 `MinimumProperty`。 |
| Maximum | double | NaN | 纵轴上界，语义与钳制同 `Minimum`。标识符 `MaximumProperty`。 |
| StrokeBrush | Brush | null | 折线颜色与柱子填充色；为空时用走势色（见备注）。标识符 `StrokeBrushProperty`。 |
| FillBrush | Brush | null | 面积画法的填充；为空时由线色淡出一层（alpha 46）。标识符 `FillBrushProperty`。 |
| AutoTrendColor | boolean | false | 按首末之差自动上色：涨 → `SystemFillSuccessBrush`、跌 → `SystemFillCriticalBrush`、平 → `AccentFillDefaultBrush`；只在 `StrokeBrush` 为空时参与取色。标识符 `AutoTrendColorProperty`。 |
| StrokeThickness | double | 2 | 线宽（DIP）：NaN 退回 2，钳制在 0.5 到 `MaxStrokeThickness`（24）。`Column` 画法下不画线，只影响末点标记大小与绘图区内缩。标识符 `StrokeThicknessProperty`。 |
| ColumnGap | double | 2 | `Column` 画法下柱与柱的间距：NaN 退回 2，钳制在 0 到 64。标识符 `ColumnGapProperty`。 |
| CornerRadius | double | 1.5 | 柱子的圆角半径：NaN 退回 1.5，钳制在 0 到 16，绘制时再压到不超过柱宽的一半。标识符 `CornerRadiusProperty`。 |
| HighlightLast | boolean | true | 是否在末点画一个强调圆点（半径 = 线宽 × 1.6）指向「现在」；开启时额外按标记半径留内缩。`Column` 画法不画末点标记。标识符 `HighlightLastProperty`。 |

公开常量：`MaxPointCount` = 4096（一次绘制的点数上限，超出只取前面的点）、`MaxStrokeThickness` = 24。枚举 `FluentSparklineKind`：`Line` / `Area` / `Column`。默认属性为 `ItemsSource`（`[DefaultProperty("ItemsSource")]`）。

### 示例

```xml
<!-- 对象序列：只取 Metrics 里每项的 Cpu 字段 -->
<ui:FluentSparkline Width="140"
                    Height="36"
                    ItemsSource="{Binding Metrics}"
                    ValuePath="Cpu"
                    Kind="Column"
                    ColumnGap="1" />

<!-- 同一列三行横向比较：把纵轴钉死在 0..100，配色按涨跌自动 -->
<ui:FluentSparkline ItemsSource="{Binding Load}"
                    Kind="Area"
                    Minimum="0"
                    Maximum="100"
                    AutoTrendColor="True" />

<!-- 纯折线、自定义颜色与线宽 -->
<ui:FluentSparkline Width="180" Height="40"
                    ItemsSource="{Binding Temperature}"
                    StrokeBrush="{DynamicResource SystemFillCautionBrush}"
                    StrokeThickness="1.5"
                    HighlightLast="False" />
```

```csharp
// 直接放数字
var spark = new FluentSparkline
{
    Kind = FluentSparklineKind.Area,
    ItemsSource = new double[] { 12, 18, 9, 24, 31, 22, 28 },
    Width = 160,
    Height = 40
};
panel.Children.Add(spark);

// 放对象：指到数值属性
spark.ItemsSource = readings;          // 元素是 Reading { Value }
spark.ValuePath = "Value";

// 集合变动自动重画（ObservableCollection 等实现 INotifyCollectionChanged 的源）
var live = new ObservableCollection<int> { 3, 5, 4, 8 };
spark.ItemsSource = live;
spark.AutoTrendColor = true;
live.Add(11);                          // 立刻多一个点，并按首末差重色
```

### 备注

- 取数容错：逐项先按 CLR 属性反射、失败再走 `TypeDescriptor`（与本章列表族同一套 `FluentListBinding` 读值入口），转不成数值、`null`、NaN / ±无穷的项一律跳过，剩下的点照常连线，不会把折线扯断也没有断点标记。
- 纵轴定界：显式 `Minimum` / `Maximum` 优先，其余取数据实际范围。上下界重合时（全平的一组数，或宿主把上下界写反）以中线为轴撑开一格，中线为 0 则按 ±1，避免除法塌成零——所以常量序列也能画出水平线。
- `Column` 画法按 0 线起画：0 落在纵轴区间内时正数向上、负数向下；区间整体在 0 以上（以下）时基线退化为绘图区底边（顶边）。柱宽 = `(可用宽 - 间隙总和) / 点数`，下限 1 DIP，超出可用宽时负间隙收 0。
- 绘图区按「半线宽 + 末点标记半径」四边内缩，折线用圆头端点与圆角连接的冻结 `Pen`，线与面积几何都 `Freeze` 后交给绘制层；单个数据点落在绘图区水平中心。
- 无约束时建议尺寸 160×40；父级给有限约束时完全按约束绘制，因此放进单元格模板只需给 `Width` / `Height`。静态构造把 `Focusable` 元数据覆写为 false，不参与 Tab 序。
- 主题切换通过 `Loaded` / `Unloaded` 订阅 `ApplicationThemeManager.ThemeChanged` 触发重绘；`StrokeBrush` / `FillBrush` 留空时取色始终来自当前调色板令牌。注意禁用态只是触发一次重绘，绘制本身不按 `IsEnabled` 换色——需要变淡请自行设 `Opacity` 或包一层禁用样式。
- 本库刻意不做坐标轴、网格线、图例与提示气泡：这些会引入字体测量与命中测试的一大套状态，和「塞进单元格」的定位冲突。需要完整图表请另用图表库，本控件只负责表达走向。

---

# 三、系统托盘

## FluentNotifyIcon

Fluent 系统托盘（通知区域）图标组件：tooltip、图标、主题化右键菜单、气球提示与逐键鼠标事件。对应蓝本 `WinformUi` 的 `FluentNotifyIcon`。

它派生自 `System.ComponentModel.Component`（不是 `FrameworkElement`），因此**不能放进可视树**：XAML 里只能作为元素 / 属性元素声明——写在 `<Window.Resources>` 里（`x:Key` 之外还会带上 `x:Name`），或写在自定义 `Application` 派生类的字段 / 属性元素里，然后在代码中取用并注册。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| TooltipText | string | string.Empty（字段初值） | 指针停在图标上时显示的文本；赋 null 归一为空串，写入 shell 时截断到 `TooltipMaxLength`（63）。已注册时 setter 立即做一次 `NIM_MODIFY`。 |
| Icon | ImageSource | null（字段初值） | 托盘图标。蓝本是 `System.Drawing.Icon`，这里换成 WPF 原生的 `ImageSource`（位图、`DrawingImage` 皆可），内部按系统图标尺寸取像素自己造 HICON。换图时先造新句柄、`NIM_MODIFY` 装上，再销毁旧句柄——反过来会让托盘短暂持着已销毁的 HICON（图标闪空或画花）。 |
| Menu | FluentContextMenu | null（字段初值） | 右键弹出的菜单；为 null 或 `MenuOnRightClick` 为假时不弹出，只发 `RightClick` 事件。 |
| FocusOnLeftClick | bool | true（字段初值） | 左键单击时还原并激活应用的第一个可见窗口。 |
| MenuOnRightClick | bool | true（字段初值） | 右键时是否弹出 `Menu`。 |
| BalloonTimeout | TimeSpan | TimeSpan.FromSeconds(3) | 气球提示的停留时长。shell 在版本 4 下会忽略 `uTimeout`，因此本库另用定时器在到点后主动撤掉气球。 |
| Visible | bool | 跟随注册状态（初始 false） | 显示 / 隐藏托盘图标，等价于 `Register()` / `Unregister()`。 |
| IsRegistered | bool | — | 只读：图标当前是否已注册进通知区域。 |

图标来源共三条路（`ImageSource` 而非 `Uri` 属性；XAML 里写 URI 字符串由 `ImageSource` 的类型转换器加载成 `BitmapImage`）：`Icon` 赋任意 `ImageSource`、`SetIcon(BitmapSource)`、`SetIconFromIco(byte[])`。

### 常量

| 常量 | 类型 | 值 | 说明 |
| --- | --- | --- | --- |
| TooltipMaxLength | int | 63 | `szTip` 可容纳的有效字符数（64 个 WCHAR 去掉结尾 0）。 |
| BalloonTextMaxLength | int | 255 | `szInfo` 可容纳的有效字符数（256 个 WCHAR 去掉结尾 0）。 |
| BalloonTitleMaxLength | int | 63 | `szInfoTitle` 可容纳的有效字符数（64 个 WCHAR 去掉结尾 0）。 |

### 事件

| 事件 | 委托 | 说明 |
| --- | --- | --- |
| LeftClick | RoutedNotifyIconEventHandler | 左键单击（`DefaultEvent`）。 |
| LeftDoubleClick | RoutedNotifyIconEventHandler | 左键双击。 |
| RightClick | RoutedNotifyIconEventHandler | 右键单击（弹出 `Menu` 的同时触发）。 |
| RightDoubleClick | RoutedNotifyIconEventHandler | 右键双击。 |
| MiddleClick | RoutedNotifyIconEventHandler | 中键单击。 |
| MiddleDoubleClick | RoutedNotifyIconEventHandler | 中键双击。 |
| BalloonTipShown | EventHandler | 气球提示出现后触发。 |
| BalloonTipClosed | EventHandler | 气球提示关闭（用户关掉或超时）后触发。 |
| BalloonTipClicked | EventHandler | 用户点击气球提示后触发。 |

`RoutedNotifyIconEventHandler` 是本库公开的委托：`delegate void RoutedNotifyIconEventHandler(object sender, EventArgs e)`（命名与蓝本一致，实参恒为 `EventArgs.Empty`）。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void Register()` | 把图标注册进通知区域；重复调用是幂等的（已注册时改为更新）。 |
| `void Unregister()` | 从通知区域移除图标，移除后可再次 `Register()`。 |
| `void ShowBalloonTip(TimeSpan timeout)` | 只显示一个以当前 `TooltipText` 为标题的气球。 |
| `void ShowBalloonTip(TimeSpan timeout, string title, string message, FluentToolTipIcon icon = FluentToolTipIcon.Info)` | 显示带标题、正文与图标的气球；标题 / 正文分别截断到 63 / 255 字符。 |
| `void SetIcon(BitmapSource bitmap)` | 由位图设图标（传 null 表示清除），对应蓝本的 `SetIcon(Bitmap)`。 |
| `void SetIconFromIco(byte[] icoBytes)` | 直接吃 .ico 字节流走 `CreateIconFromResourceEx`；传 null 或空数组表示清除图标。 |
| `protected override void Dispose(bool disposing)` | 注销托盘图标、释放 HICON 与消息窗口（`Component` 生命周期）。 |

### FluentToolTipIcon

气球图标枚举（`Controls/System/FluentNotifyIcon.cs`），数值与 `NIIF_*` 逐一对齐（蓝本用的是 WinForms 的 `ToolTipIcon`，本库不能引 WinForms）：

| 成员 | 值 | 对应位 |
| --- | --- | --- |
| None | 0 | NIIF_NONE |
| Info | 1 | NIIF_INFO |
| Warning | 2 | NIIF_WARNING |
| Error | 3 | NIIF_ERROR |

### 示例

XAML 声明（托盘图标不是可视元素，挂在 `Window.Resources` 里，`Icon` 直接写 URI 字符串）：

```xml
<Window.Resources>
    <ui:FluentNotifyIcon x:Name="Tray" TooltipText="WpfUi.Common 示例" Icon="/Assets/app.ico"
                         FocusOnLeftClick="True" MenuOnRightClick="True">
        <ui:FluentNotifyIcon.Menu>
            <ui:FluentContextMenu>
                <ui:FluentMenuItem Header="显示主窗口" Click="OnTrayShow" />
                <Separator />
                <ui:FluentMenuItem Header="检查更新" Click="OnTrayUpdate" />
                <ui:FluentMenuItem Header="退出" Click="OnTrayExit" />
            </ui:FluentContextMenu>
        </ui:FluentNotifyIcon.Menu>
    </ui:FluentNotifyIcon>
</Window.Resources>
```

代码侧注册与事件（菜单项模型就是原生 `MenuItem` 一族：`Header` / `Icon` / `Click` / `Command` / `IsChecked`，`FluentMenuItem` 与 `FluentContextMenu` 只是换上 Fluent 外观）：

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

    this.Tray.ShowBalloonTip(TimeSpan.FromSeconds(5), "已最小化到托盘",
        "点击气球返回主窗口。", FluentToolTipIcon.Info);
}

private void OnTrayLeftClick(object sender, EventArgs e)
{
    this.WindowState = WindowState.Normal;
    this.Activate();
}

private void OnTrayRightClick(object sender, EventArgs e)
{
    this.Tray.TooltipText = "右键已弹出菜单";
}

private void OnBalloonClicked(object sender, EventArgs e)
{
    FluentMessageBox.Show("气球提示被点击。", "WpfUi.Common");
}

private void OnTrayExit(object sender, RoutedEventArgs e)
{
    this.Tray.Dispose();
    Application.Current.Shutdown();
}
```
纯代码用法（不依赖 XAML）：

```csharp
FluentNotifyIcon tray = new FluentNotifyIcon();
tray.TooltipText = "WpfUi.Common";
tray.Icon = new BitmapImage(new Uri("pack://application:,,,/Assets/app.ico"));
tray.Menu = new FluentContextMenu();
tray.Register();
```

### 备注：如何规避 WinForms 依赖

蓝本 `WinformUi.FluentNotifyIcon` 整包了一层 `System.Windows.Forms.NotifyIcon`，而本库是纯 WPF（`WpfUi.Common.csproj` 只开 WPF，不引 WinForms 也不引 `System.Drawing`；.NET 6+ 上 `System.Drawing.Common` 已是 Windows-only 的独立包）。源码里的取舍如下：

- **托盘增删改**：直接调 `shell32!Shell_NotifyIconW`，P/Invoke、结构体与 `NIM_*` / `NIF_*` / `NIIF_*` / `NIN_*` 常量全部手写在一个 internal 类里（`Interop/ShellNotifyIcon.cs`，与 `NativeMethods` 同一组织方式，不引入 CsWin32 一类的生成器依赖）。
- **NOTIFYICONDATAW 布局**：严格按 `shellapi.h`——Unicode 字符集、默认打包，`szTip` 64 WCHAR、`szInfo` 256 WCHAR、`szInfoTitle` 64 WCHAR，`cbSize` 一律用 `Marshal.SizeOf` 在运行时赋值（硬编码尺寸在 x64 上是错的，字段错位表现为"图标不显示"而不是报错）；`uTimeout` 与 `uVersion` 的 union 用同一个 `int` 字段 `uTimeoutOrVersion` 承载。
- **HICON 来源**：不再由 `System.Drawing.Icon.Handle` 提供，而是自己造。路径一：`ImageSource` → `DrawingVisual` + `RenderTargetBitmap` 拉平成系统大图标尺寸的 32bpp 位图 → `CopyPixels` → 反预乘 → `CreateDIBSection` 生成颜色面（负 `biHeight` = 自顶向下，行序与 `CopyPixels` 一致）与 1bpp 掩码面（α 为 0 处置 1）→ `CreateIconIndirect`，两幅 DIB 用完立刻 `DeleteObject`。路径二：.ico 字节流自行解析 `ICONDIR` 挑最接近系统图标尺寸的一帧交给 `CreateIconFromResourceEx`，遇到不认的 PNG 帧自动回退到路径一。目标边长取 `GetSystemMetrics(SM_CXICON / SM_CYICON)`，取不到时用 32。
- **消息接收**：用 `HwndSource` + `HwndSourceParameters` 造一个父窗口为 `HWND_MESSAGE`、尺寸 0×0 的消息窗口（不显示、不进 Z 序），`AddHook` 收 `WM_APP + 0x3FF0` 回调，再按 `lParam` 低 16 位的鼠标 / `NIN_*` 消息号翻译成上述事件。个别环境建不出消息窗口时退化为 0 样式的顶层隐形窗口。
- **回调线程**：`HwndSource` 的回调在创建它的线程上派发，因此 `Register()` 应当在 UI 线程调用；弹菜单前会切回菜单自己的 `Dispatcher`。
- **菜单前台权限**：托盘消息窗口没有前台权限，弹菜单前先 `SetForegroundWindow` 真正的业务窗口，浮层才能在点击别处时正常关闭；找不到业务窗口时退回消息窗口句柄。
- **双击兼容**：注册时尝试 `NIM_SETVERSION` 请求版本 4（shell 会直接回传 `*DBLCLK` 与 `NIN_*`）；老 shell 或缺 comctl32 v6 清单时失败，则由本库按 `GetDoubleClickTime` 自己判定双击（三连点不再重复报双击）。
- **气球超时**：版本 4 下 shell 忽略 `uTimeout`，因此额外用 `DispatcherTimer` 在到点后写空 `szInfo` 主动撤走气球。
- **生命周期**：构造时挂 `AppDomain.CurrentDomain.ProcessExit`、首次 `Register()` 时挂 `Application.Exit`（构造时 `Application.Current` 可能还没建好），退出路径上先发 `NIM_DELETE` 避免 explorer 里残留"幽灵图标"；收到 `TaskbarCreated` 广播（explorer 崩溃 / 重启）时自动重建注册；`Dispose(bool)` 里删图标、摘钩子、销毁消息窗口、释放 HICON。

---

# 四、命名与蓝本对应速查

| WpfUi.Common | WinformUi 蓝本 | 差异要点 |
| --- | --- | --- |
| IconElement / FluentIcon / SymbolIcon / FontIcon / ImageIcon | FluentIcon | 蓝本单控件四来源；这里拆成基类 + 四个呈现器，`FluentIcon` 保留同名四来源。 |
| SymbolExtensions.GetGlyph / GetString | 同名扩展 | 本库没有 `ToGlyph()`；取字符走 `GetGlyph()`，取字符串走 `GetString()`。 |
| SymbolRegular / SymbolFilled（各 9235 员） | 同名枚举 | 同一份 Fluent System Icons v.1.1.316 码位表，内嵌 TTF 随包发布。 |
| FluentCodeBlock | FluentCodeBlock | 蓝本改 RichTextBox 选区颜色；这里以 `Code` 为唯一存储重建文档着色。 |
| FluentScrollBar / FluentScrollViewer | FluentScrollBar / 面板滚动 | 蓝本自绘细长条；这里 `Dynamic` + `DispatcherTimer` + `Opacity` 动画等价。蓝本的 `ScrollOffset` 在 `FluentScrollViewer` 上保留为同名别名（转接原生 `VerticalOffset` / `ScrollToVerticalOffset`，类型由 `int` 变 `double`）。 |
| FluentCarousel / FluentCarouselItem | FluentCarousel / CarouselItem | 蓝本全自绘热区；这里改成模板控件，圆点是真按钮，Tab / 悬停 / 可访问性白拿。 |
| FluentTransitioningContentControl | FluentTransitioningContentControl | 蓝本是 `Panel` + 位图快照；这里 `ContentControl` + `Storyboard`，旧页不再同时参与动画。 |
| FluentCoverView / FluentCoverFlow / FluentCoverItem | 同名控件 | 逐条照搬矩形表、衰减与钳位算法；GDI+ 剪切 / 调色矩阵换成 `PushClip` / `PushOpacity` / `MatrixTransform`。 |
| FluentGifImage | FluentGifImage | `ImageAnimator` 换成 `DispatcherTimer` + `BitmapDecoder` 取帧，新增 `FrameCount` / `FrameChanged`。 |
| FluentCompareSlider / FluentPreviewSlider | 同名控件 | `PictureBoxSizeMode` 换成 `Stretch`；浮窗 `FluentPopupForm` 换成 `Popup`。 |
| FluentRatingControl / FluentThumbRate | 同名控件 | 全 `OnRender` 自绘；WPF 侧补齐键盘操作（蓝本只有鼠标）。 |
| FluentSparkline | 无对应控件 | 蓝本没有迷你走势图，本库补充：`Line` / `Area` / `Column` 三种画法、`ValuePath` 取数、`Minimum` / `Maximum` 钉轴做横向比较；刻意不含坐标轴、图例与提示气泡。 |
| FluentNotifyIcon + Interop.ShellNotifyIcon | FluentNotifyIcon（包 WinForms `NotifyIcon`） | 不引 WinForms / System.Drawing，直接走 `Shell_NotifyIconW` + 自造 HICON + `HwndSource` 消息窗口。 |

# 五、本章未能核实的 API

- 无。本章所有属性、事件、常量、枚举成员数与默认值均逐条取自源码；以下几处与常见猜测不同，已按源码实际写：
  - `IconElement` / `FluentIcon` 没有 `Size` 属性（WPF 下用 `Width` / `Height`），`SymbolExtensions` 没有 `ToGlyph()`（实为 `GetGlyph()` / `GetString()`）。
  - `SymbolRegular` 与 `SymbolFilled` 中不存在 `WifiError24` 成员（最接近的是 `WifiWarning24`、`WifiOff24`），示例已改用真实成员名。
  - `System.Windows.Application` 没有 `TrayIcon` 一类的集合属性，`FluentNotifyIcon` 只能按 `Component` 方式声明（见上文示例）。
  - `FluentCodeBlock` 在 `Themes/Controls/*.xaml` 中没有独立隐式样式，外观完全继承 `FluentRichTextBox` 的样式；这是源码现状，不是遗漏。
  - `SymbolIcon.FilledSymbol` 与 `FluentPreviewSlider.FrameProvider` 不是依赖属性（分别为后备字段与自动属性），绑定 / 动画不支持。
  - `FluentCarousel` 的 `DefaultIntervalValue` / `DefaultTransitionDurationValue` 是 `private const`，公开侧只能看到 `Interval` / `TransitionDuration` 的元数据默认值（4000 / 350）。
  - `FluentScrollBar` 的淡出时长 `FadeDurationMs`（150 毫秒）、`FluentCoverFlow` 的 `OffsetProperty`、`FluentCoverView` 的 `ScrollOffsetProperty` 均为私有成员，对外不可配置，本章只在备注里说明其数值。
  - `FluentTransitioningContentControl` 的滑动位移路径 `SlideXPath` / `SlideYPath` 为私有常量，模板必须提供带 `TranslateTransform` 的 `PART_ContentPresenter`（控件在拿不到时会补一块 `TranslateTransform`，并把动画挂到控件自身）。
