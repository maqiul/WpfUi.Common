# 窗口

> Language: [English](en/window.md) | 简体中文 <!--lang-->

`FluentWindow`(命名空间 `WpfUi.Common.Controls`)是 Fluent 风格的顶层窗口基类:自动把深浅色标题栏、Windows 11 系统背景(Mica / Acrylic / Tabbed)、DWM 圆角与描边配色一次性配齐,并跟随应用主题与系统主题变化重算。把 `FluentTitleBar` 放进内容顶部并把 `ExtendsContentIntoTitleBar` 置为 `true`,即可获得全屏宽、可延伸系统背景的自绘标题栏。

XAML 中使用库的命名空间 URI(定义于 `Properties\AssemblyInfo.cs`,覆盖 `WpfUi.Common.Controls` / `.Theming` / `.Markup` / `.Converters`):

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

相关源文件:

| 内容 | 路径 |
| --- | --- |
| 窗口基类 | `src\WpfUi.Common\Controls\Window\FluentWindow.cs` |
| 标题栏 | `src\WpfUi.Common\Controls\Window\FluentTitleBar.cs` |
| 标题栏按钮 | `src\WpfUi.Common\Controls\Window\FluentCaptionButton.cs` |
| DWM 效果封装 | `src\WpfUi.Common\Interop\WindowEffects.cs` |
| 原生声明与版本判定 | `src\WpfUi.Common\Interop\NativeMethods.cs` |
| 系统主题监听 | `src\WpfUi.Common\Theming\SystemThemeWatcher.cs` |
| 枚举 | `src\WpfUi.Common\Theming\ApplicationTheme.cs` |
| 标题栏样式 | `src\WpfUi.Common\Themes\Controls\FluentTitleBar.xaml` |

## FluentWindow

继承自 `System.Windows.Window` 的 Fluent 顶层窗口。构造函数做三件事(见 `FluentWindow()`):调用 `ApplicationThemeManager.EnsureInstalled(this)` 兜底注入主题字典、订阅 `ApplicationThemeManager.ThemeChanged`、把 `Background` 设为动态资源引用 `ApplicationBackgroundBrush`。窗口不使用 `AllowsTransparency`,而是保留原生非客户区 + `WindowChrome`,因此拖动、贴边、缩放、阴影全部由系统负责。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| WindowBackdrop | WindowBackdropType | Mica | 系统背景效果类型。`DependencyProperty.Register("WindowBackdrop", …, new PropertyMetadata(WindowBackdropType.Mica, OnWindowBackdropChanged))`;成员上的 `DefaultValueAttribute` 亦为 `Mica`。Windows 10 上申请失败,自动退回纯色背景。句柄已建立(`IsInitialized`)时修改立即重算全部效果。 |
| CornerPreference | WindowCornerPreference | Default | 窗口圆角偏好,映射到 `DWMWA_WINDOW_CORNER_PREFERENCE`(属性号 33)。改动同样走 `OnWindowBackdropChanged` → `RefreshEffects()`。 |
| BackdropType | WindowBackdropType | Mica | 蓝本命名的同名别名:蓝本那份窗口控件叫 `BackdropType`,这里读写都转接 `WindowBackdrop`,两者始终同一个值。普通 CLR 属性(不是依赖属性,没有 `BackdropTypeProperty`),带 `[Category("Fluent UI")]` 与 `[Description(...)]`、`[DefaultValue(Mica)]`;主用法仍是 `WindowBackdrop`。 |
| ExtendsContentIntoTitleBar | bool | false | 把内容延伸到标题栏区域:启用后挂 `WindowChrome`,由 `FluentTitleBar` 承担标题栏绘制,系统背景才可能铺满客户区。改动回调 `OnExtendsContentIntoTitleBarChanged` 先 `ApplyChrome()` 再(已初始化时)`RefreshEffects()`。 |
| UseDarkTitleBar | bool? | null | 是否强制深色标题栏(`DWMWA_USE_IMMERSIVE_DARK_MODE`)。`null` 表示跟随应用主题,取值为 `UseDarkTitleBar ?? ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark`。 |
| CaptionColor | Color? | null | 系统标题栏区域配色(`DWMWA_CAPTION_COLOR`,属性号 35)。`null` = 系统默认;`A == 0` 的颜色 = `DWMWA_COLOR_NONE`;其余按 `0x00BBGGRR` 下发。 |
| BorderColor | Color? | null | 窗口边框配色(`DWMWA_BORDER_COLOR`,属性号 34)。取值规则同上,`Colors.Transparent` 表示无边框。 |
| TitleBarHeight | double | `FluentTitleBar.DefaultHeight`(48 DIP) | 标题栏高度,同时用作 `WindowChrome.CaptionHeight`。注册为 `FrameworkPropertyMetadata(..., FrameworkPropertyMetadataOptions.AffectsMeasure, OnTitleBarHeightChanged)`,改动只重挂 chrome 的 `CaptionHeight`。 |
| IsBackdropApplied | bool(只读) | false(字段 `_backdropApplied`) | DWM 系统背景属性是否申请成功。`[Browsable(false)]`,不参与属性面板。注意它不等于"肉眼看得见":`IsBackdropVisible => _backdropApplied && ExtendsContentIntoTitleBar`。 |

声明性细节:`WindowBackdrop` / `CornerPreference` / `ExtendsContentIntoTitleBar` / `UseDarkTitleBar` / `CaptionColor` / `BorderColor` 六个依赖属性都带 `[Category("Fluent UI")]`(前四个另有 `[Description(...)]`),类上有 `[ToolboxItem(true)]` 与 `[Category("Fluent UI")]`。

### 事件/方法

`FluentWindow` 自己没有新增公开事件或公开方法,关键行为都在重写与私有成员里自动完成:

- `OnSourceInitialized`(重写):先 `SystemThemeWatcher.Watch(this)` 挂窗口消息钩子,再 `RefreshEffects()` 一次性下发全部窗口能力。这是拿到 `hwnd` 的第一个时机,`WindowInteropHelper.Handle` 在此之前是 `IntPtr.Zero`。
- `OnClosed`(重写):退订 `ApplicationThemeManager.ThemeChanged`,并 `SystemThemeWatcher.Unwatch(this)`。
- `RefreshEffects`(私有,幂等重算):依次 `ApplyDarkTitleBar` → `ApplyCornerPreference` → `ApplyCaptionColor` → `ApplyBorderColor` → `ApplyBackdrop`(结果存 `_backdropApplied`)→ `ApplyChrome` → `ApplyBackground`。主题切换、属性改动都走这里,不依赖增量修补。
- `ApplyChrome`(私有):`ExtendsContentIntoTitleBar == false` 时 `WindowChrome.SetWindowChrome(this, null)` 并把系统三键恢复为可见;为 `true` 时按 `IsBackdropVisible` 取玻璃帧厚度(可见 `-1` 铺满客户区,不可见 `0.00001` 留一丝系统边框),厚度未变则只改现有 `WindowChrome.CaptionHeight`,并调用 `WindowEffects.SetCaptionButtonsVisible(hwnd, false)` 摘掉 `WS_SYSMENU`,避免系统三键与自绘按钮叠成重影。
- `ApplyBackground`(私有):背景真正可见时把 `Background` 置为 `Brushes.Transparent`(否则 WPF 表面会盖住 DWM 的系统材质),否则清掉本地值重新引用 `ApplicationBackgroundBrush`。用户显式设过 `Background` 时不覆盖(`HasUserBackground()` 通过 `ReadLocalValue` + 类型名识别构造函数留下的 `ResourceReferenceExpression`,并用 `_backgroundForcedTransparent` 标记排除自己塞进去的透明画刷)。

### 示例

XAML(与 `samples\WpfUi.Common.Gallery\MainWindow.xaml` 首部同款写法,注意 `CornerPreference` 默认即 `Default`,示例里显式写成 `Round`):

```xml
<ui:FluentWindow x:Class="WpfUi.Common.Gallery.MainWindow"
                 xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                 xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                 xmlns:ui="http://schemas.wpfui-common/2026/xaml"
                 Title="示例"
                 Width="1040" Height="720"
                 WindowBackdrop="Mica"
                 CornerPreference="Round"
                 ExtendsContentIntoTitleBar="True">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="*" />
        </Grid.RowDefinitions>

        <ui:FluentTitleBar Grid.Row="0" Title="示例" />

        <ui:FluentScrollViewer Grid.Row="1">
            <StackPanel />
        </ui:FluentScrollViewer>
    </Grid>
</ui:FluentWindow>
```

入口处的主题声明(`samples\WpfUi.Common.Gallery\App.xaml`):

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

代码里切换背景/圆角并回报是否真的生效:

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

        // 深色主题下把标题栏取色显式下发给 DWM,否则仍是系统默认亮条
        UseDarkTitleBar = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;

        string state = IsBackdropApplied
            ? WindowBackdrop.ToString()
            : "纯色回退(系统背景不可用)";
        TitleBar.Title = string.Format("示例 - {0}", state);
    }
}
```

### 备注

- **Mica 只在"延伸标题栏"时看得见**:`IsBackdropVisible` 同时要求属性申请成功和 `ExtendsContentIntoTitleBar == true`。不延伸时 WPF 会用自己的表面盖住系统背景,库按纯色背景处理(玻璃帧留 `0.00001` 厚度让系统继续画边框)。想验收效果,两件事都要设。
- **不要手动改 `Background` 来配合背景**:延伸标题栏 + 背景生效时基类自己把 `Background` 置为透明;若你在 XAML 里显式写了 `Background`,基类会尊重你的值而不再置透明,系统材质就会被挡住。要纯色外观请设 `WindowBackdrop="None"`。
- **属性改动时机无所谓但只在初始化后立刻生效**:六个效果属性的变更回调都先判 `IsInitialized`,为 `false` 时(构造期、XAML 解析期)不做任何事,等 `OnSourceInitialized` 里的 `RefreshEffects()` 统一应用;`hwnd` 为 `IntPtr.Zero` 时 `RefreshEffects` 直接返回。
- **主题跟随是双通道**:应用内 `ApplicationThemeManager.Apply(...)` 触发 `ThemeChanged` → `OnManagerThemeChanged` → `RefreshEffects()`;用户在 Windows 设置里改深浅色/强调色由 `SystemThemeWatcher` 的 `HwndSource` 钩子接住(见「系统背景与低版本回退」)。
- **不再依赖宿主清单的 `supportedOS`**:版本判定走 `ntdll!RtlGetVersion`,它不经 `GetVersionEx` 的兼容性垫片,拿到的就是真实内部版本号。1.0.2 之前读的是 `Environment.OSVersion.Version.Build`,宿主没带声明 Win10/11 的 `app.manifest` 时永远得到 6.2.9200,背景与圆角因此被误判成系统不支持而退回纯色(示例工程当时正是靠清单里三条 `supportedOS` GUID 绕开)。现在类库宿主不必为此加清单,示例工程保留 `app.manifest` 只为了 `PerMonitorV2` DPI 感知。
- **`TitleBarHeight` 要与标题栏高度一致**:它只驱动 `WindowChrome.CaptionHeight`(命中带),`FluentTitleBar` 自身高度由样式/`Height` 决定。两者不一致时点击带会偏移;样式默认值都是 48。

## FluentTitleBar

`public class FluentTitleBar : Control`,全屏宽标题栏:图标 + 前置内容 + 标题 + 后置内容 + 帮助键与系统三键。类上有 `[ToolboxItem(true)]`、`[Category("Fluent UI")]`、`[TemplatePart(Name = "PART_CaptionButtons", Type = typeof(Panel))]`。静态构造函数把 `DefaultStyleKeyProperty` 指向自身类型,并用 `HeightProperty.OverrideMetadata(typeof(FluentTitleBar), new FrameworkPropertyMetadata(DefaultHeight))` 把默认高度设为常量 `DefaultHeight = 48`(DIP,与 WinformUi 的 48 对齐)。构造函数同样调用 `ApplicationThemeManager.EnsureInstalled(this)`,并把 `Foreground` 引用为 `TextFillPrimaryBrush`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | 标题文字。留空则取宿主窗口的 `Window.Title`(`OnTitleChanged` 在显式清空时回落,`OnApplyTemplate`/`UpdateTitleFromWindow` 用 `SetCurrentValue` 填入)。样式里 `Title` 为空串时标题 `TextBlock` 折叠。 |
| Icon | 依赖属性类型 `object`,CLR 包装为 `IconElement` | null | 标题栏图标;注册时带强制（coerce）回调 `IconElement.CoerceIcon`,因此可直接赋 `Symbol` 枚举或字符串。为 `null` 时样式将 `IconPresenter` 折叠(注释中"取所属窗口的 `Window.Icon`"是意图说明,代码里未做该回落,请直接显式赋值)。 |
| ShowHelpButton | bool | false | 是否在最左侧显示帮助键(`CaptionAction.Help`)。变更回调 `OnShowHelpButtonChanged` → `SyncCaptionButtons()`。 |
| LeadingContent | UIElement | —(注册时未给 `PropertyMetadata`,即 `null`) | 标题左侧自定义内容,返回按钮、面包屑等。模板宿主 `PART_LeadingContent`。 |
| TrailingContent | UIElement | —(同上) | 系统按钮左侧自定义内容,搜索、设置等。模板宿主 `PART_TrailingContent`。 |
| DefaultHeight | const double | 48 | 标准标题栏高度,同时是 `FluentWindow.TitleBarHeight` 的默认值。 |
| ButtonWidth | const double | 46 | 单个标题栏按钮宽度,对齐 WinformUi 的 46。 |

### 事件

| 事件 | 委托 | 说明 |
| --- | --- | --- |
| HelpButtonClick | `EventHandler` | 点击帮助按钮时由内部 `RaiseHelpButtonClick()` 触发(样式/模板内按钮调用),参数为 `EventArgs.Empty`。 |

### 行为

- `OnMouseLeftButtonDown`:左键双击空白区在 `WindowState.Maximized` 与 `Normal` 之间切换,并把事件标记 `Handled`;`ResizeMode.NoResize` 的窗口不响应。
- `OnApplyTemplate`:抓取 `PART_CaptionButtons` 面板,`Loaded` 时同步一次按钮;随后 `UpdateTitleFromWindow()`。
- `SyncCaptionButtons`(私有):按宿主窗口 `ResizeMode` 决定按钮集合,规则与 WPF 原生标题栏一致 —— `CanMinimize`/`CanResize`/`CanResizeWithGrip` 显示最小化,只有 `CanResize`/`CanResizeWithGrip` 显示最大化,关闭键恒有;`NoResize` 只剩关闭。放在 `Loaded` 而非构造期,因为此时才能通过 `Window.GetWindow` 拿到宿主窗口。
- 每个按钮由 `CreateButton` 生成为 `FluentCaptionButton`(`Width = ButtonWidth`、`Height = 32`),并在自身 `Loaded` 时 `Link(Window.GetWindow(button))` 以订阅窗口状态。

### 示例

```xml
<ui:FluentWindow WindowBackdrop="Mica" ExtendsContentIntoTitleBar="True" Title="示例">
    <ui:FluentTitleBar x:Name="TitleBar" ShowHelpButton="True" HelpButtonClick="OnHelpClick">
        <ui:FluentTitleBar.LeadingContent>
            <ui:SymbolIcon Symbol="Fluent24" VerticalAlignment="Center" />
        </ui:FluentTitleBar.LeadingContent>
        <ui:FluentTitleBar.TrailingContent>
            <ui:FluentToggleButton Content="深色" Icon="WeatherMoon20"
                                   Checked="OnThemeToggle" Unchecked="OnThemeToggle" />
        </ui:FluentTitleBar.TrailingContent>
    </ui:FluentTitleBar>
</ui:FluentWindow>
```

## FluentCaptionButton 与标题栏按钮

`public class FluentCaptionButton : Button`,自绘外观、系统行为。`[ToolboxItem(false)]`(不进工具箱,由 `FluentTitleBar` 动态生成)。静态构造函数同样重写 `DefaultStyleKeyProperty`。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Action | CaptionAction | CaptionAction.Minimize | 按钮职责,决定图标与点击行为;变更回调刷新字形。 |
| IconGlyph | string | `GlyphFor(CaptionAction.Minimize)`,即码位 `E921` | 实际绘制用的字体码位。最大化按钮会随窗口状态在 `E922`/`E923` 之间自动改写(用 `SetCurrentValue`,不破坏外部绑定)。 |

点击行为(`OnClick`,取 `Window.GetWindow(this)`,拿不到窗口直接返回):

| Action | 码位 | 行为 |
| --- | --- | --- |
| Minimize | `E921` | `WindowState = Minimized` |
| Maximize | `E922`(最大化后显示 `E923`) | 在 `Maximized` 与 `Normal` 之间切换 |
| Restore | `E923` | `WindowState = Normal` |
| Close | `E8BB` | `Close()` |
| Help | `E897` | 不改变窗口状态,仅触发 `Click`(由标题栏转成 `HelpButtonClick`) |

`CaptionAction` 枚举成员及顺序:`Minimize`、`Maximize`、`Restore`、`Close`、`Help`。

样式要点(`Themes\Controls\FluentTitleBar.xaml`):按钮族字体取静态资源 `CaptionGlyphFontFamily`,即 `Segoe Fluent Icons, Segoe MDL2 Assets`(Win10 缺前者时回落后者);`Width=46`、`Height=32`、`FontSize=10`(`Close` 触发器改为 11)、`Focusable=False`;常态背景透明,悬停用 `SubtleFillColorSecondaryBrush`,按下用 `SubtleFillColorTertiaryBrush`,`Close` 悬停/按下改用 `SystemFillCriticalBackgroundBrush` 并把字形置白/`TextOnAccentDisabledBrush`。标题栏本体样式:`Background=Transparent`、`Foreground=TextFillPrimaryBrush`、`Height=48`,左起 `Margin="12,0,0,0"` 的五列网格(图标 / 前置内容 / 标题 / 后置内容 / 系统按钮),`PART_CaptionButtons` 垂直居中。

## 系统背景与低版本回退

判定与下发都在 `WpfUi.Common.Interop` 内,`WindowEffects.ApplyBackdrop` 返回 `bool`(是否申请成功),`FluentWindow` 存进 `_backdropApplied`:

1. `hwnd == IntPtr.Zero` → 返回 `false`。
2. `WindowBackdropType.None` → 先 `RemoveBackdrop(hwnd)`(系统支持时把 `DWMWA_SYSTEMBACKDROP_TYPE` 设回 `DWMSBT_NONE`),返回 `false`。
3. `NativeMethods.IsSystemBackdropSupported()`(build ≥ 22621)为真 → 用 `DWMWA_SYSTEMBACKDROP_TYPE`(38)下发映射值,`DwmSetWindowAttribute` 返回 0 即成功。注释强调成功后不要再碰已弃用的 `DWMWA_MICA_EFFECT`,否则互相覆盖。
4. 上一步不可用或失败时,仅 `Mica` 有回退:布尔型 `DWMWA_MICA_EFFECT`(102,Windows 11 21H2)设 1,返回 0 才算生效。
5. `Acrylic` / `Tabbed` 在无 `SYSTEMBACKDROP_TYPE` 的系统上无对应能力,直接返回 `false`。

背景值映射:`None → DWMSBT_NONE(1)`、`Mica → DWMSBT_MAINWINDOW(2)`、`Acrylic → DWMSBT_TRANSIENTWINDOW(3)`、`Tabbed → DWMSBT_TABBEDWINDOW(4)`、其他(未列成员)`→ DWMSBT_AUTO(0)`。

按系统的实际结果:

| 系统 | Mica | Acrylic | Tabbed |
| --- | --- | --- | --- |
| Windows 11 22H2 及更新(build ≥ 22621) | 属性 38 生效 | 属性 38 生效 | 属性 38 生效 |
| Windows 11 21H2(build 22000 ~ 22620) | 回退属性 102,通常生效 | `false` | `false` |
| Windows 10(build < 22000) | `false` | `false` | `false` |
| 非 Windows / 取不到内部版本号 | `false`(见下) | `false` | `false` |

异常保护:`DwmSetWindowAttribute` 以 `[DllImport("dwmapi.dll", PreserveSig = true)]` 声明,返回 HRESULT 整数而不抛异常;调用点一律忽略非 0 返回值,因此不支持的属性/系统只表现为"没效果"。版本判定 `TryGetWindowsBuild` 自身带 `try/catch`,失败时把 `build` 归 0 并返回 `false`,即所有系统背景与圆角能力一并降级为"不支持"。整体效果就是库对外承诺的"在不支持的系统版本上静默降级":`IsBackdropApplied` 为 `false`,`ApplyBackground` 走纯色分支引用 `ApplicationBackgroundBrush`,其余功能不受影响。

深色标题栏没有版本门槛,每次 `RefreshEffects` 都下发 `DWMWA_USE_IMMERSIVE_DARK_MODE`(20),失败再试旧编号 19(`DWMWA_USE_IMMERSIVE_DARK_MODE_OLD`,Windows 10 2004 ~ 21H1);两个都失败也只是保持系统外观,不报错。

### SystemThemeWatcher

`public static class SystemThemeWatcher`,通过给窗口 `HwndSource` 挂消息钩子监听系统变化,不依赖 `Microsoft.Win32.SystemEvents`(.NET 6+ 需额外程序集)。`FluentWindow` 在 `OnSourceInitialized` 已默认调用 `Watch`;普通 `Window` 若也想跟随系统,可在同一时机调用。

| 成员 | 说明 |
| --- | --- |
| Watch(Window) | 挂钩子;`window` 为 null、句柄未建立、已登记或取不到 `HwndSource` 时直接返回。同时订阅该窗口 `Closed` 自动摘钩。 |
| Unwatch(Window) | 从后往前匹配并移除条目,`RemoveHook` 包在 `try/catch (ObjectDisposedException)` 中,窗口已销毁时静默忽略。 |

消息处理:

| 消息 | 编号 | 动作 |
| --- | --- | --- |
| WM_DWMCOLORIZATIONCOLORCHANGED | 0x0320 | `ApplicationThemeManager.RefreshAccent()`:只重读系统强调色(与深浅色无关,任何模式下都应重新派生)。 |
| WM_SETTINGCHANGE | 0x0312 | `ApplicationThemeManager.RefreshSystemColors()`。 |
| WM_SYSCOLORCHANGE | 0x0015 | 同上。 |
| WM_THEMECHANGED | 0x0131 | 同上。 |

`RefreshSystemColors()` 在 `CurrentTheme != ApplicationTheme.System` 时直接返回,即显式锁定 Light/Dark 的应用不会被系统切换影响;跟随系统时重建调色板、替换主题字典并广播 `ThemeChanged`,`FluentWindow` 收到后重算标题栏深浅色,控件树因样式全用 `DynamicResource` 令牌而自动重绘。

## DWM 圆角、描边与标题栏辅助 API

`WpfUi.Common.Interop.WindowEffects` 是 `public static class`,对任意 `IntPtr hwnd` 可用(自绘窗口、对话框、宿主窗口皆可复用)。全部方法在 `hwnd == IntPtr.Zero` 时直接返回,底层调用失败静默忽略。

| 方法 | 说明 |
| --- | --- |
| ApplyDarkTitleBar(IntPtr, bool) | 沉浸式深色标题栏;先试编号 20,失败再试 19。 |
| ApplyBackdrop(IntPtr, WindowBackdropType) | 应用系统背景,返回是否真正申请成功(回退链见上一节)。 |
| RemoveBackdrop(IntPtr) | 仅在 `IsSystemBackdropSupported()` 为真时把背景设回 `DWMSBT_NONE`。 |
| ApplyCornerPreference(IntPtr, WindowCornerPreference) | 门槛 `IsRoundedCornerSupported()`(build ≥ 17763,不满足直接跳过),满足时下发 `DWMWA_WINDOW_CORNER_PREFERENCE`(33)。映射:`DoNotRound → DWMWCP_DONOTROUND(1)`、`Round → DWMWCP_ROUND(2)`、`RoundSmall → DWMWCP_ROUNDSMALL(3)`、其余含 `Default → DWMWCP_DEFAULT(0)`。 |
| ApplyBorderColor(IntPtr, Color?) | `DWMWA_BORDER_COLOR`(34)。`null → DWMWA_COLOR_DEFAULT(0xFFFFFFFF)`,`A == 0 → DWMWA_COLOR_NONE(0xFFFFFFFE)`,否则按 `0x00BBGGRR` 传色值。 |
| ApplyCaptionColor(IntPtr, Color?) | `DWMWA_CAPTION_COLOR`(35),取值规则同上。自定义标题栏时通常染成透明让 Mica 透出。 |
| ApplyTitleBarTextColor(IntPtr, Color?) | `DWMWA_TEXT_COLOR`(36)。`null` 恢复系统默认;无 `COLOR_NONE` 分支,`A` 不参与判断。`FluentWindow` 未暴露对应属性。 |
| SetCaptionButtonsVisible(IntPtr, bool) | 增删 `GWL_STYLE` 的 `WS_SYSMENU` 位来控制 DWM 是否绘制原生三键;状态已一致则不动,否则 `SetWindowLong` 后以 `SWP_NOSIZE \| SWP_NOMOVE \| SWP_NOZORDER \| SWP_NOACTIVATE` 调 `SetWindowPos` 只重算非客户区外观。`FluentWindow.ApplyChrome` 用它隐藏/恢复系统三键。 |
| AreCaptionButtonsVisible(IntPtr) | 读回 `WS_SYSMENU` 当前状态,供自检与排障。 |

`NativeMethods.GetWindowStyle` / `SetWindowStyle` 按 `IntPtr.Size` 分派 64 位 `GetWindowLongPtr64` 与 32 位 `GetWindowLong32`(注释说明:64 位上只有 Ptr 版是真导出、32 位没有 Ptr 导出),样式本身取 32 位值。

`WindowCornerPreference` 枚举成员:`Default`(系统决定,默认跟随全局设置)、`DoNotRound`(方角)、`Round`(大圆角)、`RoundSmall`(小圆角,Windows 11 22H2+ 标题栏样式)。注意圆角门槛(17763)低于背景效果门槛(22621),因此在 Windows 10 1809 ~ Windows 11 21H2 上可能出现"圆角请求已发出但未生效 + 纯色背景"的组合;属性号 33 本身是 Windows 11 起才有的,库选择按注释的 17763 门槛放行,失败静默。

## 枚举

`WindowBackdropType`、`WindowCornerPreference`、`ApplicationTheme` 均定义在 `src\WpfUi.Common\Theming\ApplicationTheme.cs`(命名空间 `WpfUi.Common.Theming`,已由 `XmlnsDefinition` 映射进同一个 XAML 前缀)。

`WindowBackdropType`:

| 值 | 顺序 | 效果 | 系统要求 |
| --- | --- | --- | --- |
| None | 0 | 无系统效果,纯色应用背景 | 无 |
| Mica | 1 | 云母:采样桌面壁纸的柔和材质 | Windows 11 22H2(build 22621)+;21H2 走布尔型回退 |
| Acrylic | 2 | 亚克力:半透明模糊材质 | Windows 11 22H2(build 22621)+,无回退 |
| Tabbed | 3 | Mica Alt / Tabbed:标题栏区域也着色的云母变体 | Windows 11 22H2(build 22621)+,无回退 |

`WindowCornerPreference`:`Default` = 0、`DoNotRound` = 1、`Round` = 2、`RoundSmall` = 3。

`ApplicationTheme`:`Light` = 0、`Dark` = 1、`System` = 2(跟随 Windows 应用主题设置)。对外配合 `ApplicationThemeManager.CurrentTheme`(初始 `Light`)、`EffectiveTheme`(实际生效主题,`System` 会解析为 Light/Dark)、`Apply(ApplicationTheme)`、`Apply(ApplicationTheme, Color)`、`ApplySystemTheme()`、`ThemeChanged` 事件与 `ui:ThemesDictionary Theme="…"`。用户写在 `App.xaml` 里的 `ThemesDictionary` 实例会被管理器当作"主题承载位点"(`IThemeResourceCarrier`)就地顶替为当前主题字典,因此声明式与命令式两种入口可以混用。

`CaptionAction`(定义在 `Controls\Window\FluentCaptionButton.cs`,命名空间 `WpfUi.Common.Controls`):`Minimize` = 0、`Maximize` = 1、`Restore` = 2、`Close` = 3、`Help` = 4。

## 备注(已知注意事项)

- **标题栏命中带会吃掉点击**:启用 `ExtendsContentIntoTitleBar` 后 `WindowChrome.CaptionHeight = TitleBarHeight`,这条带子按系统标题栏处理,落在其内的自绘控件收不到鼠标。当前源码仍然如此:样式只在 `PART_LeadingContent`、`PART_TrailingContent`、`PART_CaptionButtons` 三处显式标注 `shell:WindowChrome.IsHitTestVisibleInChrome="True"`。交互控件必须声明进 `FluentTitleBar` 的前置/后置插槽(或自建模板并对相应子树加该附加属性),不要靠绝对定位压在标题栏上。
- 拖动与双击最大化由窗口的 `WindowChrome` 负责,`FluentTitleBar` 只在 `OnMouseLeftButtonDown` 里额外处理双击切最大化;按钮区已排除在命中测试之外,所以按钮上的双击不会被当成"双击标题栏"。
- 隐藏系统三键靠摘 `WS_SYSMENU`:这意味着延伸标题栏时**系统右键菜单/Alt+F4 等基于系统菜单的入口不再由 DWM 提供**,需要请在代码里自行处理;`ExtendsContentIntoTitleBar` 改回 `false` 时 `ApplyChrome` 会把这一位补回去。
- `IsBackdropApplied` 只反映 DWM 属性申请结果,与能否看见无关;要判断"材质是否真的铺在窗口下",请同时看 `ExtendsContentIntoTitleBar`,或直接用 `WindowBackdrop` + 观察效果。
- 样式内的 `ui` 前缀用 `clr-namespace` 而不是 `XmlnsDefinition` 的 URI:主题字典在本程序集里,编译期 `MarkupCompilePass1` 读不到尚未产出的 `XmlnsDefinition`,会报 MC3066。改主题字典时请沿用。
- 本库不通过 `AllowsTransparency` 实现自定义标题栏,`FluentWindow` 全程保留原生窗口样式;若你另外设置了 `AllowsTransparency="True"`,系统背景材质与非客户区行为都不再由这套代码保证。
