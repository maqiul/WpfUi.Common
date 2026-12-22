# 主题系统

> Language: [English](en/theming.md) | 简体中文 <!--lang-->

WpfUi.Common 的主题由 `WpfUi.Common.Theming.ApplicationThemeManager` 全局驱动:
一份与 WinUI 3 对齐、逐令牌抄自蓝本 WinformUi 的 Fluent 调色板(`FluentPalette`)
+ 系统强调色派生规则 + 非颜色度量(`FluentMetrics` / `FluentTypography`)。

与 WinForms 侧最大的差别在于取色通路:本库把调色板投影成 **一整本 WPF 资源字典**,
控件模板全部用 `{DynamicResource …}` 引用令牌键。换主题时字典被 **整本替换**(而不是就地改键值),
所有 DynamicResource 消费者自动重解析;只有自绘控件(`OnRender` 直接取画刷)需要额外订阅
`ThemeChanged` 主动重绘。

本文所有取值均摘自 `src/WpfUi.Common/Theming/` 与生成脚本 `tools/gen_palette.py`,颜色一律写成
`#AARRGGBB`。

## 快速接入

### 声明资源字典

在 `App.xaml` 里合并主题令牌字典与控件样式字典,这是接入本库所需的全部声明
(与仓库根 README、`samples/WpfUi.Common.Gallery/App.xaml` 一致):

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

XAML 命名空间统一为 `http://schemas.wpfui-common/2026/xaml`(`ui:` 前缀在
`Properties/AssemblyInfo.cs` 里通过 `[assembly: XmlnsPrefix]` 固定),该命名空间由
`[assembly: XmlnsDefinition]` 映射到同一程序集下的四个 CLR 命名空间:
`WpfUi.Common.Controls`、`WpfUi.Common.Theming`、`WpfUi.Common.Markup`、`WpfUi.Common.Converters`。
因此 `ThemesDictionary` / `ControlsDictionary` 的实际类型是
`WpfUi.Common.Markup.ThemesDictionary` / `WpfUi.Common.Markup.ControlsDictionary`。

两个标记对象的要点:

| 类型 | 作用 | 说明 |
| --- | --- | --- |
| `ThemesDictionary` | 装载主题令牌 | 属性 `Theme`(`Light` / `Dark` / `System`,默认 `Light`;`System` 解析为当前系统主题)。构造时即把全部令牌写进自身字典,并把自己登记为换肤位点;实现标记接口 `IThemeResourceCarrier`,便于管理器在合并字典里认出它并就地顶替(不依赖 `Source` Uri) |
| `ControlsDictionary` | 合并控件样式 | 等价于把 `Source` 指向 `pack://application:,,,/WpfUi.Common;component/Themes/Controls.xaml`。样式本身已挂在 `Themes/Generic.xaml`(它同样合并了 `Themes/Controls.xaml`),因此 **通常不需要显式声明**;仅在需要手工控制合并顺序(例如与第三方字典共存)时才写 |

`<ui:ThemesDictionary Theme="…"/>` 与运行时的 `ApplicationThemeManager.Apply(…)` 是同一套状态,
后者覆盖前者。即使两本字典都不声明,库内控件构造时也会走兜底注入
(`ApplicationThemeManager.EnsureInstalled`,把令牌并到 `Application.Resources`),
设计器宿主与自建窗口不会取不到令牌。

## 主题 API

### `ApplicationThemeManager`(静态类)

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| `CurrentTheme` | `ApplicationTheme { get; private set; }` | 用户设定的主题,可能为 `System`;初值 `Light` |
| `EffectiveTheme` | `ApplicationTheme { get; }` | 实际生效主题,取自调色板,`System` 已解析为 `Light` / `Dark` |
| `Palette` | `FluentPalette { get; }` | 当前调色板实例;每次 `Apply` 重建 |
| `AccentColor` | `Color { get; }` | 当前强调色,即 `Palette.SystemAccentColor` |
| `ThemeResources` | `ResourceDictionary { get; }` | 当前主题资源字典(令牌画刷/颜色、度量、字体),懒建单例 |
| `ThemeChanged` | `event EventHandler` | 主题或强调色变化后广播,`sender` 恒为 `null`、`EventArgs` 为空 |
| `Apply(ApplicationTheme)` | `void` | 切主题,强调色重新读系统设置 |
| `Apply(ApplicationTheme, Color)` | `void` | 切主题并指定强调色(不读系统设置) |
| `Apply(FrameworkElement)` | `void` | 把当前主题注入某个元素的资源作用域,做局部换肤;该元素会被登记进刷新列表,之后换主题自动跟随;传 `null` 直接返回 |
| `ApplySystemTheme()` | `void` | 等价 `Apply(ApplicationTheme.System)` |
| `RefreshAccent()` | `void` | 只重读系统强调色、主题不变,对应 `WM_DWMCOLORIZATIONCOLORCHANGED` |
| `RefreshSystemColors()` | `void` | 重读系统强调色与应用主题;**仅 `CurrentTheme == System` 时生效**,其它情况直接返回 |

`Apply` 的内部顺序是:重建调色板 → `Publish()`(生成新的主题字典实例并顶替所有已登记作用域里的
旧字典)→ 触发 `ThemeChanged`。登记的作用域用 `WeakReference<ResourceDictionary>` 保存,
不会阻止回收;字典已被别处合并成只读时静默忽略,控件仍能从其它作用域取到令牌。

### `ApplicationTheme` 枚举

| 成员 | 说明 |
| --- | --- |
| `Light` | 浅色 |
| `Dark` | 深色 |
| `System` | 跟随 Windows 应用主题设置(读注册表 `AppsUseLightTheme`) |

同一个源文件 `Theming/ApplicationTheme.cs` 还定义了与主题联动的窗口枚举
(`WindowBackdropType`: `None` / `Mica` / `Acrylic` / `Tabbed`;
`WindowCornerPreference`: `Default` / `DoNotRound` / `Round` / `RoundSmall`),详见 [window.md](window.md)。

### 系统变化联动

`SystemThemeWatcher.Watch(Window)` / `Unwatch(Window)` 通过 `HwndSource` 消息钩子监听
`WM_DWMCOLORIZATIONCOLORCHANGED`(→ `RefreshAccent()`,任何模式下都重派生)与
`WM_SETTINGCHANGE` / `WM_SYSCOLORCHANGE` / `WM_THEMECHANGED`(→ `RefreshSystemColors()`)。
`FluentWindow` 在 `OnSourceInitialized` 里已默认挂上,窗口关闭自动摘除;
普通 `Window` 想跟随系统在同样时机调用 `Watch` 即可。

### 典型用法

```csharp
using System.Windows.Media;
using WpfUi.Common.Theming;

// 启动时应用一次(四选一)
ApplicationThemeManager.Apply(ApplicationTheme.Light);
ApplicationThemeManager.Apply(ApplicationTheme.Dark);
ApplicationThemeManager.Apply(ApplicationTheme.System);
ApplicationThemeManager.ApplySystemTheme();          // 等价上一行

// 自定义强调色
ApplicationThemeManager.Apply(ApplicationTheme.Dark, Color.FromRgb(0, 153, 188));

// 当前状态
ApplicationTheme requested = ApplicationThemeManager.CurrentTheme;
ApplicationTheme actual = ApplicationThemeManager.EffectiveTheme;
FluentPalette palette = ApplicationThemeManager.Palette;
Color accent = ApplicationThemeManager.AccentColor;

// 局部换肤:把令牌并进某个元素的资源字典
ApplicationThemeManager.Apply(myUserControl);

// 系统设置变化后刷新(仅跟随系统时生效)
ApplicationThemeManager.RefreshSystemColors();
ApplicationThemeManager.RefreshAccent();

// 订阅换肤,刷新自绘内容
ApplicationThemeManager.ThemeChanged += OnThemeChanged;
```

```csharp
private static void OnThemeChanged(object sender, System.EventArgs e)
{
    // 自绘控件在这里重绘
}
```

## 强调色

`AccentColor`(`WpfUi.Common.Theming`,静态类)负责读系统色与派生强调色变体:

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| `Default` | `static readonly Color` | `#FF0078D4`,注册表读不到时的回退值 |
| `GetSystemAccent()` | `public static Color` | 读 `HKCU\Software\Microsoft\Windows\DWM\AccentColor`(DWORD 为 `0xAABBGGRR`),异常/缺失回退 `Default`;Alpha 一律补 `FF` |
| `IsSystemThemeDark()` | `public static bool` | 读 `HKCU\…\CurrentVersion\Themes\Personalize` 的 `AppsUseLightTheme`,值为 `0` 即深色;读不到返回 `false` |
| `Luminance(Color)` | `public static float` | `(0.2126R + 0.7152G + 0.0722B) / 255`,返回 0..1 |
| `Blend(Color top, Color bottom)` | `public static Color` | 把带 Alpha 的 `top` 合成到不透明 `bottom` 之上,返回不透明色;`top.A == 255` 直接返回 `top`,`== 0` 返回 `bottom`。WPF 画刷自带 alpha 合成,自己叠色时才需要 |
| `Blend(Color top, Color bottom, float opacity)` | `internal static Color` | 先按 `opacity` 缩 `top` 的 Alpha 再合成(内部用于派生) |
| `FillAccent(FluentPalette, Color)` | `internal static void` | 用强调色填充调色板全部派生令牌,由 `Apply` / `RefreshAccent` 调用 |
| `IsBright(Color)` | `internal static bool` | 亮度阈值口径换算:`Luminance × 255 > 140`,等价蓝本的 `0.55f` |

`FillAccent` 的派生规则(与 WinformUi 系数一致,`Shift` = 在 HSV 上改明度,提亮时同步把饱和度降 `amount × 0.35`):

- 浅色主题:`Primary = 明度 −0.16`、`Secondary = −0.32`、`Tertiary = −0.48`;
  深色主题:`Primary = +0.18`、`Secondary = +0.34`、`Tertiary = +0.50`,
  对应 `SystemAccentColorPrimary/Secondary/Tertiary`。
- `AccentFillDefault = Secondary`;`AccentFillSecondary = Blend(Secondary, SolidBackgroundFillBase, 0.9)`;
  `AccentFillTertiary = …0.8`。
- `AccentTextFillPrimary = Secondary`、`AccentTextFillSecondary = Tertiary`、`AccentTextFillTertiary = Primary`。
- `AccentFillSelectedTextBackground = 强调色原色`(文本选区背景);`SystemFillAttention` 也被覆写为强调色。
- `TextOnAccentPrimary/Secondary/Disabled` 按 `Secondary` 亮度自动选黑或白:
  偏亮(`Luminance > 0.55`)取 `#E4000000` / `#80000000` / `#77000000`,
  偏暗取 `#FFFFFFFF` / `#B3FFFFFF` / `#A3FFFFFF`。

自定义强调色只需把颜色传进 `Apply(theme, accent)`,以上派生全部自动重算;
不传则每次 `Apply` 重新读一次系统强调色。

## 设计令牌全表

### 来源与生成

颜色令牌定义在 `Theming/FluentPalette.cs`,该文件与 `FluentPalette.ResourceProjection.cs`
**由 `tools/gen_palette.py` 从蓝本 `F:/winformUi/src/WinformUi/Theming/FluentPalette.cs` 生成**,
不要手工改数值;新增令牌应改 WinformUi 源或脚本过滤规则后重新生成:

```bash
python tools/gen_palette.py                       # 默认读蓝本源
python tools/gen_palette.py --source <FluentPalette.cs 路径> --out <输出目录>
```

生成器抓取源文件里所有 `public Color X { get; internal set; }` 声明作为令牌清单,
再按 `CreateLight()` / `CreateDark()` 方法体里的 `X = C("#AARRGGBB")` 提取取值;
两个方法里都没赋值的令牌被视作强调色派生令牌,留待运行时 `FillAccent` 写入。
脚本运行结束会打印令牌总数。

`FluentPalette` 的公开面:

- 96 个 `Color` 令牌属性(85 个静态 + 11 个强调色派生),全部 `internal set`;
- 同名 `Brush` 属性 `{Token}Brush`:按资源键缓存的冻结 `SolidColorBrush`,
  调色板实例每次 `Apply` 重建,因此缓存无需失效逻辑;
- `Theme`(`ApplicationTheme`,解析后的 Light/Dark)、`ThemeName`(`"Light"` / `"Dark"`)、
  `CreateLight()` / `CreateDark()` 工厂。

下表 Light / Dark 两列取自 `CreateLight()` / `CreateDark()` 的字面量。带 \* 的行在 `Apply` 时
会被 `FillAccent` 覆写,静态值只是兜底。

#### 全局与文本填充

| 令牌 | Light | Dark | 用途 |
| --- | --- | --- | --- |
| `ApplicationBackground` | `#FFFAFAFA` | `#FF202020` | 窗口纯色回退背景,`FluentWindow.Background` 默认引用它 |
| `TextFillPrimary` | `#E4000000` | `#FFFFFFFF` | 正文文本 |
| `TextFillSecondary` | `#9E000000` | `#C5FFFFFF` | 次级文本、说明文字 |
| `TextFillTertiary` | `#72000000` | `#87FFFFFF` | 占位 / 弱文本、图标 |
| `TextFillDisabled` | `#5C000000` | `#5DFFFFFF` | 禁用文本 |
| `TextPlaceholder` | `#9E000000` | `#87FFFFFF` | 输入框占位符 |
| `TextFillInverse` | `#FFFFFFFF` | `#E4000000` | 反色文本(深底浮层、徽标) |
| `AccentTextFillDisabled` | `#5C000000` | `#5DFFFFFF` | 强调色链接/文本的禁用态 |
| `TextOnAccentSelectedText` | `#FFFFFFFF` | `#FFFFFFFF` | 选区文本颜色 |
| `TextOnAccentPrimary` \* | `#FFFFFFFF` | `#FF000000` | 强调色底上的主文字(按亮度自动黑/白) |
| `TextOnAccentSecondary` \* | `#B3FFFFFF` | `#80000000` | 强调色底上的次级文字 |
| `TextOnAccentDisabled` \* | `#A3FFFFFF` | `#77000000` | 强调色底上的禁用文字 |

#### 控件填充

| 令牌 | Light | Dark | 用途 |
| --- | --- | --- | --- |
| `ControlFillDefault` | `#B3FFFFFF` | `#0FFFFFFF` | 控件常态填充(Secondary 外观背景) |
| `ControlFillSecondary` | `#80F9F9F9` | `#15FFFFFF` | 控件 hover 填充 |
| `ControlFillTertiary` | `#4DF9F9F9` | `#08FFFFFF` | 控件 pressed 填充 |
| `ControlFillDisabled` | `#4DF9F9F9` | `#0BFFFFFF` | 控件禁用填充 |
| `ControlFillTransparent` | `#00FFFFFF` | `#00FFFFFF` | 透明外观(`Transparent`)的常态底 |
| `ControlFillInputActive` | `#FFFFFFFF` | `#B31E1E1E` | 输入框聚焦填充 |
| `ControlStrongFillDefault` | `#72000000` | `#8BFFFFFF` | 滚动条滑块等强对比填充 |
| `ControlStrongFillDisabled` | `#51000000` | `#3FFFFFFF` | 强对比填充的禁用态 |
| `ControlSolidFillDefault` | `#FFFFFFFF` | `#FF454545` | 不透明实心填充(复选框方块等) |
| `SubtleFillTransparent` | `#00FFFFFF` | `#00FFFFFF` | 弱填充基线(全透明) |
| `SubtleFillSecondary` | `#09000000` | `#0FFFFFFF` | 列表项 / 菜单项 hover |
| `SubtleFillTertiary` | `#06000000` | `#0AFFFFFF` | 列表项 / 菜单项 pressed |
| `SubtleFillDisabled` | `#00FFFFFF` | `#00FFFFFF` | 弱填充禁用态 |
| `ControlAltFillTransparent` | `#00FFFFFF` | `#00FFFFFF` | 交替底(全透明) |
| `ControlAltFillSecondary` | `#06000000` | `#19000000` | 交替底,如列表隔行 |
| `ControlAltFillTertiary` | `#0F000000` | `#0BFFFFFF` | 交替底加重 |
| `ControlAltFillQuarternary` | `#18000000` | `#12FFFFFF` | 交替底再加重 |
| `ControlAltFillDisabled` | `#00FFFFFF` | `#00FFFFFF` | 交替底禁用态 |
| `ControlOnImageFillDefault` | `#C9FFFFFF` | `#B31C1C1C` | 图像 / 强调色上的控件常态底 |
| `ControlOnImageFillSecondary` | `#FFF3F3F3` | `#FF1A1A1A` | 同上 hover |
| `ControlOnImageFillTertiary` | `#FFEBEBEB` | `#FF131313` | 同上 pressed |
| `ControlOnImageFillDisabled` | `#00FFFFFF` | `#FF1E1E1E` | 同上禁用 |
| `AccentFillDisabled` | `#37000000` | `#28FFFFFF` | 强调色按钮的禁用底 |

#### 描边

| 令牌 | Light | Dark | 用途 |
| --- | --- | --- | --- |
| `ControlStrokeDefault` | `#0F000000` | `#12FFFFFF` | 控件常态描边 |
| `ControlStrokeSecondary` | `#29000000` | `#18FFFFFF` | 浮起描边的底边加重色 |
| `ControlStrokeTertiary` | `#9E000000` | `#C5FFFFFF` | 最强描边;源码注释明确只用于强描边语义,不做常态边框 |
| `ControlStrokeOnAccentDefault` | `#14FFFFFF` | `#14FFFFFF` | 强调色按钮常态描边 |
| `ControlStrokeOnAccentSecondary` | `#66000000` | `#23000000` | 强调色浮起描边底边 |
| `ControlStrokeOnAccentTertiary` | `#37000000` | `#37000000` | 强调色第三档描边 |
| `ControlStrokeOnAccentDisabled` | `#0F000000` | `#33000000` | 强调色描边禁用态 |
| `ControlStrokeForStrongFillWhenOnImage` | `#59FFFFFF` | `#6B000000` | 强填充落在图像上时的描边 |
| `CardStrokeDefault` | `#0F000000` | `#19000000` | 卡片半透明描边 |
| `CardStrokeDefaultSolid` | `#FFEBEBEB` | `#FF1C1C1C` | 卡片不透明描边(与 `CardStrokeDefault` 组成立体描边) |
| `ControlStrongStrokeDefault` | `#72000000` | `#8BFFFFFF` | 强描边(滚动条轨道、单选框) |
| `ControlStrongStrokeDisabled` | `#37000000` | `#28FFFFFF` | 强描边禁用态 |
| `SurfaceStrokeDefault` | `#66757575` | `#66757575` | 窗口/表面外描边,两套主题同值 |
| `SurfaceStrokeFlyout` | `#0F000000` | `#33000000` | 浮层内沿 1px 描边 |
| `SurfaceStrokeInverse` | `#15FFFFFF` | `#0F000000` | 反色表面描边 |
| `DividerStrokeDefault` | `#0F000000` | `#15FFFFFF` | 分隔线(`FluentSeparator`) |
| `FocusStrokeOuter` | `#E4000000` | `#FFFFFFFF` | 键盘焦点外圈(2px) |
| `FocusStrokeInner` | `#B3FFFFFF` | `#B3000000` | 键盘焦点内圈(1px) |
| `KeyboardFocusBorder` | `#BE000000` | `#87FFFFFF` | 键盘焦点边框色 |

#### 卡片、层与背景

| 令牌 | Light | Dark | 用途 |
| --- | --- | --- | --- |
| `CardBackgroundFillDefault` | `#B3FFFFFF` | `#0DFFFFFF` | **半透明**卡片底,仅用于叠在页面背景上的卡片(`FluentCard` / 列表 / 轮播) |
| `CardBackgroundFillSecondary` | `#80F6F6F6` | `#08FFFFFF` | 次级卡片 / 页背景、`Info` 外观常态底 |
| `SmokeFillDefault` | `#4D000000` | `#4D000000` | 对话框 / Drawer 遮罩,两套主题同值 |
| `LayerFillDefault` | `#80FFFFFF` | `#4C3A3A3A` | 弹出层背景(半透明,蓝本同名令牌) |
| `LayerFillAlt` | `#FFFFFFFF` | `#0DFFFFFF` | 弹出层备选背景 |
| `LayerOnAcrylicFillDefault` | `#40FFFFFF` | `#09FFFFFF` | Acrylic 之上的层填充 |
| `LayerOnAccentAcrylicFillDefault` | `#40FFFFFF` | `#09FFFFFF` | 强调色 Acrylic 之上的层填充 |
| `AcrylicBackgroundFillDefault` | `#FFF9F9F9` | `#FF2C2C2C` | Acrylic 回退纯色 / 对话框底色 |
| `LayerOnMicaBaseAltFillDefault` | `#B3FFFFFF` | `#733A3A3A` | Mica Alt 上的层 |
| `LayerOnMicaBaseAltFillSecondary` | `#0A000000` | `#0FFFFFFF` | Mica Alt 上的次层 |
| `LayerOnMicaBaseAltFillTertiary` | `#FFF9F9F9` | `#FF2C2C2C` | Mica Alt 上的第三层 |
| `LayerOnMicaBaseAltFillTransparent` | `#00000000` | `#00FFFFFF` | Mica Alt 上的透明层 |
| `SolidBackgroundFillBase` | `#FFF3F3F3` | `#FF202020` | 实心基背景;强调色派生的叠色底;带遮罩对话框的壳底色 |
| `SolidBackgroundFillSecondary` | `#FFEEEEEE` | `#FF1C1C1C` | 实心次级背景 |
| `SolidBackgroundFillTertiary` | `#FFF9F9F9` | `#FF282828` | 实心三级背景 |
| `SolidBackgroundFillQuarternary` | `#FFFFFFFF` | `#FF2C2C2C` | **不透明**浮层表面底(Popup / Drawer / Toast / 下拉面板) |
| `SolidBackgroundFillBaseAlt` | `#FFDADADA` | `#FF0A0A0A` | 实心基背景备选 |

#### 语义色

| 令牌 | Light | Dark | 用途 |
| --- | --- | --- | --- |
| `SystemFillAttention` \* | `#FF0078D4` | `#FF4CC2FF` | 关注 / 信息;`Apply` 时被覆写为当前强调色 |
| `SystemFillInformational` | `#FF8A8A8A` | `#FF9D9D9D` | 中性信息图标 |
| `SystemFillSuccess` | `#FF0F7B0F` | `#FF6CCB5F` | 成功 |
| `SystemFillCaution` | `#FF9D5D00` | `#FFFCE100` | 警告 |
| `SystemFillCritical` | `#FFC42B1C` | `#FFFF99A4` | 错误 / 危险 |
| `SystemFillNeutral` | `#72000000` | `#8BFFFFFF` | 中性指示(半透明) |
| `SystemFillSolidNeutral` | `#FF8A8A8A` | `#FF9D9D9D` | 中性指示(实心) |
| `SystemFillAttentionBackground` | `#80F6F6F6` | `#08FFFFFF` | 信息条 / `Info` 外观淡背景 |
| `SystemFillSuccessBackground` | `#FFDFF6DD` | `#FF393D1B` | 成功淡背景 |
| `SystemFillCautionBackground` | `#FFFFF4CE` | `#FF433519` | 警告淡背景 |
| `SystemFillCriticalBackground` | `#FFFDE7E9` | `#FF442726` | 危险淡背景 |
| `SystemFillNeutralBackground` | `#06000000` | `#08FFFFFF` | 中性淡背景 |
| `SystemFillSolidAttentionBackground` | `#FFF7F7F7` | `#FF2E2E2E` | 信息条实心背景 |
| `SystemFillSolidNeutralBackground` | `#FFF3F3F3` | `#FF2E2E2E` | 中性实心背景 |

#### 强调色派生令牌(运行时写入)

这 11 个令牌在 `CreateLight()` / `CreateDark()` 里 **不赋值**,由 `AccentColor.FillAccent`
在每次 `Apply` / `RefreshAccent` 时计算,因此 Light / Dark 两列写的是派生公式(系数见上一章):

| 令牌 | Light | Dark | 用途 |
| --- | --- | --- | --- |
| `SystemAccentColor` | 强调色原色 | 强调色原色 | 原色引用 |
| `SystemAccentColorPrimary` | 明度 −0.16 | 明度 +0.18 | 一档变体 |
| `SystemAccentColorSecondary` | 明度 −0.32 | 明度 +0.34 | 二档变体,即 `AccentFillDefault` |
| `SystemAccentColorTertiary` | 明度 −0.48 | 明度 +0.50 | 三档变体 |
| `AccentFillDefault` | = `Secondary` | = `Secondary` | 强调色按钮常态底(对齐 WinUI `AccentFillColorDefault`) |
| `AccentFillSecondary` | `Secondary` 以 0.9 叠在 `SolidBackgroundFillBase` 上 | 同左 | 强调色按钮 hover |
| `AccentFillTertiary` | `Secondary` 以 0.8 叠在 `SolidBackgroundFillBase` 上 | 同左 | 强调色按钮 pressed |
| `AccentTextFillPrimary` | = `Secondary` | = `Secondary` | 强调色文本 |
| `AccentTextFillSecondary` | = `Tertiary` | = `Tertiary` | 次级强调色文本 |
| `AccentTextFillTertiary` | = `Primary` | = `Primary` | 三级强调色文本 |
| `AccentFillSelectedTextBackground` | 强调色原色 | 强调色原色 | 文本选区背景 |

合计 **96 个颜色令牌**(85 个静态 + 11 个强调色派生),与蓝本 WinformUi 同名同值,
只有颜色类型从 GDI 换成 `System.Windows.Media.Color`,并额外给出冻结画刷与资源投影。
其中 `LayerFillAlt`、`SurfaceStrokeInverse`、`SystemFillSolidNeutral`、`SolidBackgroundFillBaseAlt`
四个目前只在调色板里定义、样式与控件尚未引用,保留是为了令牌表与蓝本完整对齐,自绘时可直接取用。

### 资源投影:键名规则

`FluentPalette.WriteResources` 把每个令牌 **同时** 发布成两个键,命名规则是机械拼接:

- `{Token}Color` → `System.Windows.Media.Color` 值;
- `{Token}Brush` → 冻结 `SolidColorBrush` 值。

因此 `TextFillPrimary` 发布为 `TextFillPrimaryColor` / `TextFillPrimaryBrush`;
`SystemAccentColor` 发布为 `SystemAccentColorColor` / `SystemAccentColorBrush`(名字里带
`Color` 的令牌也会照规则再加一次后缀)。全部 96 个令牌 = 192 个颜色/画刷键,外加三个状态键:
`ThemeName`(字符串 `"Light"` / `"Dark"`)、`IsLightTheme`、`IsDarkTheme`(`bool`,可直接当模板触发条件)。

主题字典里除调色板令牌外还有三类键:

**度量键(22 个,`FluentMetrics.Populate`)**

| 键 | 类型 | 值 |
| --- | --- | --- |
| `ControlCornerRadius` / `DefaultControlCornerRadius` | `CornerRadius` | 4 |
| `ControlSmallCornerRadius` | `CornerRadius` | 3 |
| `CardCornerRadius` | `CornerRadius` | 8 |
| `OverlayCornerRadius` / `OverlayCornerRadiusValue` | `CornerRadius` / `double` | 8 |
| `ControlBorderThickness` / `CardBorderThickness` | `Thickness` | 1 |
| `FocusBorderThickness` | `Thickness` | 2 |
| `ControlHeight` / `ControlSmallHeight` / `ControlLargeHeight` | `double` | 32 / 24 / 40 |
| `GapSmall` / `GapMedium` / `GapLarge` | `double` | 4 / 8 / 12 |
| `PageMargin` | `Thickness` | 12(四边) |
| `FastAnimationDuration` / `MediumAnimationDuration` / `SlowAnimationDuration` | `int`(毫秒) | 90 / 170 / 250 |
| `DefaultIconFontSize` | `double` | 16 |
| `DefaultFontSize` | `double` | 14 |
| `TransientDisplacementShadow` | `Thickness` | `0,0,0,0` |

**字体键(13 个,`PopulateFonts`)**:`UiTextFontFamily`、`UiDisplayFontFamily`、
`UiSystemIconFontFamily`、`FluentSystemIcons` / `FluentSystemIconsRegular`、`FluentSystemIconsFilled`,
以及 `CaptionFontSize` / `BodyFontSize` / `BodyLargeFontSize` / `SubtitleFontSize` /
`TitleFontSize` / `TitleLargeFontSize` / `DisplayFontSize`。

**派生画刷键(106 个,`PopulateCompositeBrushes`)**:由令牌组合而成,样式里直接引用。

| 键族 | 键 | 构成 |
| --- | --- | --- |
| 浮起描边 | `ControlElevationBorderBrush`、`TextControlElevationBorderBrush`、`CardElevationBorderBrush`、`ControlOnImageElevationBorderBrush` | 上轻下重的竖向渐变(`LinearGradientBrush`,绝对坐标 0→3 DIP 且轴心翻到包围盒中线,故渐变带只落在底边 3 DIP 内)。输入框描边与按钮同档 |
| 焦点框 | `FocusVisualPrimaryBrush`、`FocusVisualSecondaryBrush` | `FocusStrokeOuterBrush` / `FocusStrokeInnerBrush` |
| 强调色按钮 | `AccentButtonBackgroundBrush`、`AccentButtonBackgroundPointerOverBrush`、`AccentButtonBackgroundPressedBrush`、`AccentButtonBackgroundDisabledBrush`、`AccentButtonForegroundBrush`、`AccentButtonBorderBrush` | `AccentFillDefault/Secondary/Tertiary/Disabled`、`TextOnAccentPrimary`、`ControlStrokeOnAccentDefault` |
| 弱填充别名 | `SubtleFillColorSecondaryBrush`、`SubtleFillColorTertiaryBrush` | 与 `SubtleFillSecondaryBrush` / `SubtleFillTertiaryBrush` 同值,键名对齐 WinUI 变量 |
| 外观矩阵 | `{外观}ButtonBackgroundBrush` / `…Hover` / `…Pressed` / `…Disabled`、`{外观}ButtonForegroundBrush` / `…Hover` / `…Pressed` / `…Disabled`、`{外观}ButtonBorderBrush` | 10 个前缀 × 9 个键 = 90。前缀为 `Secondary` `Primary` `Info` `Success` `Caution` `Danger` `Transparent` `Dark` `Light` `Link`,其中 `Link` 不对应公开的 `ControlAppearance` 值,专供 `FluentHyperlinkButton` 取强调色文字;`Dark` / `Light` 是固定常量不随主题。Hover 前景与常态同值 |
| 别名 | `SecondaryButtonBorderBrush`、`PrimaryButtonBorderBrush` | 指向 `ControlElevationBorderBrush` / `ControlOnImageElevationBorderBrush` |

外观矩阵的取值由 `AppearanceBehavior` 在运行期以 `SetResourceReference` 挂到控件的
`Background` / `Foreground` / `BorderBrush` 上(悬停、按下、禁用、选中状态切换前缀/后缀),
用户显式赋过实值的属性不再覆盖。

## 界面文案取词

库内没有写死的中文界面文案：按钮默认文字、页签兜底名、模板提示都取自 `UiText`(静态类) 这张表，
按 `CultureInfo.CurrentUICulture` 的语系定词——语系是 `zh` 给简体中文，其余一律英文。
库不分发卫星程序集，也不提供强制语言的开关。

### `UiText`(静态类)

| 成员 | 返回 | 说明 |
| --- | --- | --- |
| `PreferChinese` | `bool` | 当前是否按中文取词。只看 `TwoLetterISOLanguageName` 是否为 `zh`，故 `zh-CN` / `zh-TW` / `zh-Hans` 都落在简中那一列。 |
| `Get(string key)` | `string` | 取一条文案。键名大小写不敏感；表外的键原样返回键名（宁可让宿主在界面上看见拼错的键，也不要在模板加载途中抛异常）；传 null 给空串。 |
| `Format(string key, params object[] args)` | `string` | 取带 `{0}` 占位符的文案，按 `CurrentUICulture` 填参。 |
| `Confirm` | `string` | `确定` / `OK`，等价于 `Get("Confirm")`。 |
| `Cancel` | `string` | `取消` / `Cancel`。 |
| `TabFallback(int index)` | `string` | `页签 3` / `Tab 3`。 |
| `Keys` | `IEnumerable&lt;string&gt;` | 表里的全部键。 |

### 表内键与用途

XAML 里写 `{ui:UiText 键名}`，`ui` 即命名空间 `http://schemas.wpfui-common/2026/xaml`（类型在 `WpfUi.Common.Markup`）。这条语法背后的类型是 `UiTextExtension`（`MarkupExtension` 派生，`[ContentProperty("Key")]` + `[ConstructorArgument("key")]`，`ProvideValue` 直接转调 `UiText.Get`），所以 C# 侧写 `new UiTextExtension("NewTab")` 与 XAML 里写 `{ui:UiText NewTab}` 等价；取词发生在解析时，改文化不会重跑已解析的元素。

| 键 | 中文 | English | 用在哪 |
| --- | --- | --- | --- |
| `Confirm` | 确定 | OK | `FluentCalendarWithClock.ConfirmText` 的默认值，也是模板里 `PART_Confirm` 的内容 |
| `Cancel` | 取消 | Cancel | `FluentCalendarWithClock.CancelText` 的默认值，也是模板里 `PART_Cancel` 的内容 |
| `TabFallback` | 页签 {0} | Tab {0} | `FluentTabView.AddTab` 没给标题时的页签名 |
| `GoToSlide` | 跳到这一页 | Go to this page | `FluentCarousel` 指示点的 `ToolTip` |
| `PreviousPage` | 上一页 | Previous page | `FluentCarousel` 左箭头 `PART_PreviousButton` 的 `ToolTip` |
| `NextPage` | 下一页 | Next page | `FluentCarousel` 右箭头 `PART_NextButton` 的 `ToolTip` |
| `Back` | 返回上一页 | Back | `FluentNavigationView` 的 `PART_BackButton` |
| `TogglePane` | 展开或收起导航栏 | Show or hide the navigation pane | `FluentNavigationView` 的 `PART_PaneToggle` |
| `GroupByCategory` | 按分类分组 | Group by category | `FluentPropertyGrid` 工具栏 `PART_CategorizedButton` |
| `ShowAlphabetically` | 按名称平铺 | Show alphabetically | `FluentPropertyGrid` 工具栏 `PART_AlphabeticalButton` |
| `ReloadValues` | 重新读取值 | Reload values | `FluentPropertyGrid` 工具栏 `PART_ReloadButton` |
| `NewTab` | 新建页签 | New tab | `FluentTabView` 的 `PART_AddButton` |
| `OK` | 确定 | OK | `FluentMessageBox` 的 OK 键标签（与 `Confirm` 同词，键名按蓝本原词） |
| `Yes` | 是 | Yes | `FluentMessageBox` 的 Yes 键标签 |
| `No` | 否 | No | `FluentMessageBox` 的 No 键标签 |
| `Retry` | 重试 | Retry | `FluentMessageBox` 的 Retry 键标签 |
| `Abort` | 中止 | Abort | `FluentMessageBox` 的 Abort 键标签 |
| `Ignore` | 忽略 | Ignore | `FluentMessageBox` 的 Ignore 键标签 |
| `Close` | 关闭 | Close | `FluentContentDialog.CloseButtonText` 的默认值 |
| `Loading` | 加载中... | Loading... | `FluentLoadingScreen.LoadingText` 的默认值 |
| `Search` | 搜索 | Search | `FluentSearchBar.PlaceholderText` 的默认值 |
| `Available` | 可选项 | Available | `FluentTransfer.SourceTitle` 的默认值 |
| `Selected` | 已选项 | Selected | `FluentTransfer.TargetTitle` 的默认值 |
| `On` | 开 | On | `FluentToggleSwitch.OnContent` 的默认值 |
| `Off` | 关 | Off | `FluentToggleSwitch.OffContent` 的默认值 |
| `PickDate` | 选择日期 | Pick a date | `FluentCalendarDatePicker.PlaceholderText` 的默认值 |
| `PickDateTime` | 选择日期时间 | Pick a date and time | `FluentDateTimePicker.PlaceholderText` 的默认值 |
| `LogFollow` | 跟随最新一条 | Follow the newest entry | `FluentLogView` 与 `FluentConsole` 工具条 `PART_AutoScroll` 的 `ToolTip` |
| `LogCopy` | 复制可见内容 | Copy visible text | 两个控件工具条 `PART_Copy` 的 `ToolTip` |
| `LogClear` | 清空 | Clear | 两个控件工具条 `PART_Clear` 的 `ToolTip` |
| `LogEmpty` | 暂无日志 | No log entries | `FluentLogView.EmptyMessage` 为空时的占位文字 |
| `LogStatus` | {0} / {1} 条 | {0} of {1} entries | `FluentLogView` 状态行 `PART_Status`（筛出条数 / 常驻条数） |
| `LogTrimmed` | 已丢弃 {0} 条 | {0} trimmed | `FluentLogView` 状态行后缀，仅 `TrimmedCount > 0` 时拼上 |
| `LogUnread` | {0} 条新日志 | {0} new entries | `FluentLogView` 的 `PART_Unread` 浮标文字 |
| `ConsoleStatus` | {0} 行 | {0} lines | `FluentConsole` 状态行 |
| `ConsoleTrimmed` | 已丢弃 {0} 行 | {0} lines dropped | `FluentConsole` 状态行后缀 |
| `ConsoleEmpty` | 暂无输出 | No output | `FluentConsole.EmptyMessage` 为空时的占位文字 |

`OK` 到 `PickDateTime` 这十五个键的键名就是蓝本的英文原词（大小写不敏感），`UiText.Get("Yes")` 之类的调用也能直接复用同一份措辞。最后十个键由日志视图与流式终端共用，键名按控件家族而非蓝本取（蓝本没有对应件），带 `{0}` / `{1}` 的四个键一律走 `UiText.Format`。

### 取词时机

三处都只定一次词，运行期改 `CurrentUICulture` 不会刷新已经定下的词：

| 位置 | 定词时刻 | 影响范围 |
| --- | --- | --- |
| 依赖属性的默认值 | 类型初始化，即进程内首次使用该控件 | 该类型之后新建的全部实例 |
| 库自带模板里的文案 | 该模板首次加载 | 之后实例化的每个该模板 |
| 宿主 XAML 里的 `{ui:UiText …}` | 每次解析 | 被解析的那一个元素 |

所以宿主要在**创建任何控件之前**把文化设好，常规写法是放进 `App` 的构造函数：

```csharp
System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
```

措辞不合口味就直接改属性（`ConfirmText`、`ToolTip`、`CloseButtonText`），或按 `FluentMessageBox.ButtonContent` 自己改写文案。
`FluentMessageBox` 的按钮标题（`OK` / `Cancel` / `Yes` / `No` / `Retry` / `Abort` / `Ignore`）也进了这张表，键名即蓝本原词：
不给 `ButtonContent` 时按宿主文化给词（中文下是「确定 / 取消 / 是 / 否 / 重试 / 中止 / 忽略」），
而委托参数**永远是英文原词**，不受文化影响，宿主按英文标签改写即可跨语言稳定工作。
消息框的按钮在每次重建时取词（改 `Buttons` 或重新弹一次即换词），不受「类型初始化定词」那条限制。
蓝本 `FluentCalendarWithClock` 的确认/取消按钮也是 `OK` / `Cancel`，英文宿主下本库与之同词。

## 度量与排印

### `FluentMetrics`(静态类)

非颜色令牌 **不随主题切换**,`double`/`int` 常量可直接在 C# 里引用,样式里也可走动态资源键
(键名见上表)。本库样式与动画时长主要按常量在代码侧取值,阴影则用样式里的
`DropShadowEffect` 就地声明,不是调色板令牌。

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `ControlCornerRadius` | 4 | 按钮 / 输入框圆角 |
| `ControlSmallCornerRadius` | 3 | 小控件圆角 |
| `CardCornerRadius` | 8 | 卡片圆角 |
| `OverlayCornerRadius` | 8 | 浮层圆角 |
| `ControlBorderThickness` | 1 | 控件描边宽度 |
| `CardBorderThickness` | 1 | 卡片描边宽度 |
| `FocusBorderThickness` | 2 | 焦点框外圈宽度 |
| `ControlHeight` | 32 | 标准控件高度 |
| `ControlSmallHeight` | 24 | 小号控件高度 |
| `ControlLargeHeight` | 40 | 大号控件高度 |
| `GapSmall` | 4 | 间距标尺:紧密相邻 |
| `GapMedium` | 8 | 间距标尺:常规 |
| `GapLarge` | 12 | 间距标尺:分组之间 |
| `PageMargin` | 12 | 页面内边距 |
| `FastAnimationDuration` | 90 | 毫秒,微反馈(按压、勾选) |
| `MediumAnimationDuration` | 170 | 毫秒,常规过渡(翻面、展开) |
| `SlowAnimationDuration` | 250 | 毫秒,大位移(轮播聚焦) |
| `IconSize` | `FluentTypography.DefaultIconFontSize`(16) | 图标默认边长 |

### `FluentTypography`(静态类)

字号是 **DIP** 原值,可直接当 WPF 的 `FontSize`(蓝本换算成磅,这里不换算)。

| 成员 | 尺寸(DIP) | 说明 |
| --- | --- | --- |
| `CaptionSize` | 12 | 说明文字 |
| `BodySize` | 14 | 正文 |
| `BodyLargeSize` | 18 | 大正文 |
| `SubtitleSize` | 20 | 小标题 |
| `TitleSize` | 28 | 标题 |
| `TitleLargeSize` | 40 | 大标题 |
| `DisplaySize` | 68 | 展示字号 |
| `DefaultIconFontSize` | 16 | 图标默认字号 |

| 成员 | 类型 | 取值 |
| --- | --- | --- |
| `TextFamily` | `const string` | `Segoe UI Variable Text, Segoe UI` |
| `DisplayFamily` | `const string` | `Segoe UI Variable Display, Segoe UI` |
| `SystemIconFamily` | `const string` | `Segoe Fluent Icons, Segoe MDL2 Assets` |
| `EmbeddedRegularIconFont` | `const string` | `Resources/Fonts/FluentSystemIcons-Regular.ttf#FluentSystemIcons-Regular` |
| `EmbeddedFilledIconFont` | `const string` | `Resources/Fonts/FluentSystemIcons-Filled.ttf#FluentSystemIcons-Filled` |
| `EmbeddedRegularIconUri` / `EmbeddedFilledIconUri` | `string` | 上面两项拼上 `pack://application:,,,/WpfUi.Common;component/` 的完整 Uri,供 XAML 或文档引用 |
| `Text` / `Display` / `SystemIcon` / `RegularIcon` / `FilledIcon` | `FontFamily` | 懒建的字体族实例,分别对应上述族名 |
| `Glyph(int codepoint)` | `string` | 码位转字形字符串;`<= 0` 返回空串 |

内嵌图标字体必须用 `new FontFamily(baseUri, 相对名)` 两段式构造,整条
`pack://…ttf#族名` 交给单参构造函数不会报错但会静默回退成方框
(源码注释已记录该坑)。`RegularIcon` 承载 `SymbolRegular` 码位,`FilledIcon` 承载 `SymbolFilled`。

### 样式字典汇总

`Themes/Controls.xaml` 把 33 本按分类拆分的样式字典合并成一本,`ControlsDictionary` 与
`Themes/Generic.xaml` 都指向它(逐个取自 `Themes/Controls.xaml` 的 `MergedDictionaries`):

| 序号 | 字典(`Themes/Controls/`) | 序号 | 字典 |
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

这些字典里的取色 **一律走动态资源**,例如 `<Setter Property="Background"
Value="{DynamicResource CardBackgroundFillDefaultBrush}" />`,所以主题字典一换就跟着变。

## 自定义控件接入主题

库内自绘控件(继承 `Control` 直接 `OnRender` 的那批,如 `FluentPagination`、`FluentClock`、
`FluentCoverFlow`)统一遵循四条规范。下面第一段是 **库内写法**——用到的
`ApplicationThemeManager.EnsureInstalled` 与 `Theming.FluentPainting` 都是 `internal`,
只在 `WpfUi.Common` 程序集内可用:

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
            // 1. 令牌就位:库内约定在构造函数里兜底注入主题字典
            ApplicationThemeManager.EnsureInstalled(this);

            // 2. 换肤后重绘;Loaded 挂、Unloaded 摘,避免被静态事件长期持有
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };

            // 3. 排版参数也走动态资源,切主题才跟着换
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

            // 4. 取色只从调色板拿,不写死颜色
            FluentPalette palette = ApplicationThemeManager.Palette;
            Rect bounds = new Rect(0.0, 0.0, ActualWidth, ActualHeight);
            double radius = FluentMetrics.ControlCornerRadius;
            FluentPainting.FillRoundedRect(drawingContext, palette.ControlFillDefaultBrush, bounds, radius);
            FluentPainting.DrawElevationBorder(drawingContext, palette, bounds, radius);

            Brush text = IsEnabled ? palette.TextFillPrimaryBrush : palette.TextFillDisabledBrush;
            FormattedText label = FluentPainting.Text("值", text, FluentTypography.Text,
                FluentTypography.BodySize, FontWeights.Normal, bounds.Width, TextAlignment.Center, this);
            FluentPainting.DrawCentered(drawingContext, label,
                new Point(bounds.X + bounds.Width / 2.0, bounds.Y + bounds.Height / 2.0));
        }
    }
}
```

规范要点:

1. **令牌就位**。库内控件在构造函数里调用 `ApplicationThemeManager.EnsureInstalled(this)`
   ——该方法是 `internal`,只对本程序集可见,作用是没写 App.xaml 时把主题字典兜底合并到
   `Application.Resources`(没有 `Application` 实例时退化为元素级注入)。库外控件不需要它,
   只要 App.xaml 合并了 `ThemesDictionary`,或按需调用一次公开的
   `ApplicationThemeManager.Apply(element)` 做局部注入即可;两者都会把作用域登记进刷新列表,
   换主题自动跟上,重复调用不累积字典。
2. **订阅换肤**。`ThemeChanged` 是静态事件,`sender` 恒为 `null`。动态资源覆盖不到的东西
   (代码里缓存的画刷、`OnRender` 的直接取色)必须在回调里 `InvalidateVisual()` 或重设引用。
   挂在 `Loaded`、摘在 `Unloaded`(或 `OnClosed`)可避免控件离树后被静态事件长期持有,
   库内 `FluentLayoutPanel` 等即用 `_themeHooked` 标志防重复挂接。
3. **取色走 `Palette`**。代码侧读 `ApplicationThemeManager.Palette` 的 `Color` / `Brush` 属性,
   别写死十六进制;需要叠色时调 `AccentColor.Blend(top, bottom)`,WPF 画刷本身带 alpha 合成,
   多数场景不必再预混。库内绘制辅助在 `Theming.FluentPainting`(`internal`):
   `PixelsPerDip`、`Text`、`DrawCentered`、`FillRoundedRect`、`DrawFocusVisual`、
   `DrawElevationBorder`、`ControlElevationBorder`、`ElevationBorder`、`DrawGlyph`,
   库外自绘用 WPF 原生 `DrawingContext` 与 `FormattedText` 即可。
4. **XAML 侧走 `DynamicResource`**,并且按语义选对键:文本 `TextFill*Brush`、控件底
   `ControlFill*Brush`、描边优先用组合键 `ControlElevationBorderBrush` 而非单色 `ControlStrokeDefaultBrush`。
   想让某个属性跟随外观矩阵,用 `AppearanceBehavior.SetApplyAppearance(control, true)`
   或在样式里直接引用 `{外观}Button*Brush` 键。

库外扩展自绘控件只用公开 API 就能做到同样效果:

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
        // 令牌已在 App.xaml 的 ThemesDictionary 里;需要局部注入时改调 Apply(this)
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

### 蓝本的 FluentControlBase 与 FluentVisualState

蓝本的 `FluentControlBase`（继承 `Control` 的自绘基类）与 `FluentVisualState` 枚举（`Normal` / `Hover` / `Pressed` / `Disabled`）本库没有同名类，属**刻意不移植**：WinForms 的 `Control` 是一块画布，主题、状态、DPI、双缓冲全得自己维护；WPF 的 `Control` 只是模板的宿主，照搬只会得到一层转发代码。

| 蓝本职责 | 蓝本做法 | 本库对应 |
| --- | --- | --- |
| 主题跟随 | 构造期建 `ThemeSubscription`，回调里 `Invalidate()` | `ApplicationThemeManager.EnsureInstalled(this)` 加样式里的 `DynamicResource` 令牌；只有 `OnRender` 自绘才需要自己订阅 `ThemeChanged`（见上文示例） |
| 状态跟踪 | `OnMouseEnter` / `Leave` / `Down` / `Up` 维护 `IsHovered` / `IsPressed`，再汇总成 `VisualState` 枚举供绘制分支取色 | 模板触发器直接读 `IsMouseOver` / `IsPressed` / `IsEnabled`；自绘控件也在 `OnRender` 里读同样三个属性，不必先归一成一个枚举 |
| DPI 缩放 | `Scale(int)` / `ScaleF(float)` 把 96 DPI 设计值乘上控件的运行时 DPI | WPF 全程使用设备无关单位，布局与绘制自动随 DPI 缩放，无需手工换算 |
| 背景与闪烁 | `SetStyle(UserPaint \| OptimizedDoubleBuffer \| ResizeRedraw \| SupportsTransparentBackColor, true)`，`OnPaintBackground` 转调 `ControlHelper.PaintFullBackground` | 由可视化树与合成器承担：透明与圆角交给 `Border` 和模板，双缓冲不必声明 |
| 默认字体 | 构造里 `Font = FluentTypography.Body` | 隐式样式的 `FontFamily = UiTextFontFamily` / `FontSize = BodyFontSize` |

库内自绘控件（`FluentStepBar`、`FluentArc`、`FluentChatBubble` 等）因此直接继承 `Control` 并在 `OnRender` 里取调色板，公共部分抽成 `FluentPainting` / `FluentTypography` 这类静态辅助而非基类。

### 浮层表面的硬性约束

浮层(Popup、下拉面板、Drawer、Toast、预览气泡)的表面底色 **必须用不透明的
`SolidBackgroundFillQuarternaryBrush`,不得用半透明的 `CardBackgroundFillDefaultBrush`**:

| 键 | Light | Dark | 是否透明 | 允许用途 |
| --- | --- | --- | --- | --- |
| `SolidBackgroundFillQuarternaryBrush` | `#FFFFFFFF` | `#FF2C2C2C` | 完全不透明 | 所有浮层表面(本库标准做法) |
| `CardBackgroundFillDefaultBrush` | `#B3FFFFFF`(约 70%) | `#0DFFFFFF`(约 5%) | 半透明 | 只用于叠在页面内容之上的卡片、列表项、轮播等 |

原因:`CardBackgroundFillDefault` 是按「叠在窗口背景上」设计的半透明令牌,浮层窗口本身没有
背后的页面可供叠色,直接拿来当 Popup 底色会透出窗口下方(甚至桌面)的内容——这是库内已修过的缺陷,
`FluentPopup`、`FluentPickerBase`、`FluentAutoSuggestBox`、`FluentCompareSlider`、`FluentDrawer`、
`FluentToast`、`FluentRibbon` 的注释里都留了这条约束。带遮罩的对话框壳子同样用不透明底:
`FluentContentDialog` / `FluentMessageBoxWindow` / `FluentLoadingScreen` 取
`SolidBackgroundFillBaseBrush`,`FluentFlyout` 取 `AcrylicBackgroundFillDefaultBrush`
(浅 `#F9F9F9`、深 `#2C2C2C`,两套主题都是实心色)。半透明语义要保留时,
正确做法是「不透明底色 + 在其上叠半透明令牌」,而不是把半透明令牌直接当底色。

浮层外壳的成套写法(取自 `FluentPickerBase` / `FluentAutoSuggestBox`):

```csharp
Border surface = new Border();
surface.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillQuarternaryBrush");
surface.SetResourceReference(Border.BorderBrushProperty, "CardElevationBorderBrush");
surface.SetResourceReference(Border.BorderThicknessProperty, "ControlBorderThickness");
surface.SetResourceReference(Border.CornerRadiusProperty, "OverlayCornerRadius");
```

## 相关文档

- [window.md](window.md):`FluentWindow` 的 Mica / Acrylic / Tabbed 背景与 DWM 圆角、标题栏深色模式联动。
- [controls-buttons.md](controls-buttons.md):`ControlAppearance` 与外观矩阵键的对应关系。
