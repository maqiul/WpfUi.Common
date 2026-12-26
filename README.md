# WpfUi.Common

> Language: [English](README.en.md) | 简体中文 <!--lang-->

[![CI](https://github.com/maqiul/WpfUi.Common/actions/workflows/ci.yml/badge.svg)](https://github.com/maqiul/WpfUi.Common/actions/workflows/ci.yml)

把 Fluent Design（Windows 11 / WinUI 3 风格）完整带进 WPF 的控件库。
纯 C# + XAML 实现，不依赖第三方 UI 框架，图标字体内嵌，开箱即用。

控件目录、交互语义与设计令牌全部对齐同一作者的 WinForms 库
[WinformUi](https://github.com/maqiul/WinformUi)，因此两套 UI 可以共用一份设计规范与手册结构；
WPF 侧另按原生习惯做了必要的映射（例如自绘控件改为 `Control` + 样式模板、绑定沿用 WPF 原生语义）。

- 浅色 / 深色 / 跟随系统三种主题，全局一键切换，所有控件自动换肤
- 读取 Windows 系统强调色，也可自定义强调色；令牌表由脚本从 WinformUi 同款调色板生成
- `FluentWindow` 自带 Mica / Acrylic / Tabbed 系统背景、DWM 圆角、自定义标题栏与内容延伸到标题栏
- 内嵌 Fluent System Icons 图标字体（`SymbolRegular` / `SymbolFilled` 各 9000+ 枚枚举）
- 矢量渲染天然高 DPI 清晰；度量、圆角、动画时长统一走 `FluentMetrics`
- 列表 / 下拉 / 树等控件支持 WPF 原生数据绑定（`ItemsSource` + `DisplayMemberPath` / `SelectedValuePath`），
  并对齐蓝本的 `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` 兼容写法
- 属性网格按 `Fluent UI` / `Behavior` / `Data` 分类，集合类属性提供集合编辑器智能标记，
  工具箱与 IntelliSense 体验与原生控件同款
- 附带 Gallery 演示程序，覆盖全部控件与两种主题；另有一套无界面冒烟自检

## 文档索引

完整参考手册在 [docs/](docs/)（随 NuGet 包一并分发）。每个控件含属性表（类型 / 默认值 / 说明）、
事件、可编译示例与使用备注。

| 文档 | 内容 | 英文 |
| --- | --- | --- |
| [控件·按钮与基础](docs/controls-buttons.md) | Button / HyperlinkButton / ToggleButton / ToggleSwitch / SplitButton / DropDownButton / ButtonGroup / ProgressButton / Label / Separator / Shield / GotoTop / Anchor / Tag | [English](docs/en/controls-buttons.md) |
| [控件·输入](docs/controls-inputs.md) | TextBox / PasswordBox / MaskedTextBox / RichTextBox / NumberBox / SearchBar / AutoSuggestBox / ComboBox / CheckComboBox / PinBox / Slider / RangeSlider / TimeBar / CheckBox / RadioButton | [English](docs/en/controls-inputs.md) |
| [控件·日期时间与颜色](docs/controls-datetime.md) | Calendar / CalendarDatePicker / DatePicker / TimePicker / DateTimePicker / CalendarWithClock / ColorPicker / Clock / FlipClock | [English](docs/en/controls-datetime.md) |
| [控件·集合与数据](docs/controls-collections.md) | ListBox / CheckedListBox / ListView / TreeView / DataGrid / GridView / TreeGrid / Transfer / Pagination / PropertyGrid / Timeline / LogView / Console | [English](docs/en/controls-collections.md) |
| [控件·导航](docs/controls-navigation.md) | NavigationView / TabControl / TabView / BreadcrumbBar / Page / Frame | [English](docs/en/controls-navigation.md) |
| [控件·布局与容器](docs/controls-layouts.md) | Card / CardAction / CardColor / CardExpander / Expander / ElementGroup / Watermark / ClientAreaBorder / StatusBar / StatusStrip / SplitContainer / FlexPanel / RelativePanel / CirclePanel / HoneycombPanel / WaterfallPanel / UniformGrid / WrapPanel / Arc | [English](docs/en/controls-layouts.md) |
| [控件·进度与反馈](docs/controls-feedback.md) | ProgressBar / ProgressRing / StepBar / InfoBar / Badge / InfoBadge / Snackbar / Shield / ErrorProvider / LoadingScreen / TaskbarProgress / ChatBubble / EmptyState / Skeleton | [English](docs/en/controls-feedback.md) |
| [控件·对话框与弹出](docs/controls-dialogs.md) | MessageBox / ContentDialog / Flyout / Popup / DropDownList / Toast / Drawer / WindowOverlayHost | [English](docs/en/controls-dialogs.md) |
| [控件·菜单与功能区](docs/controls-menus.md) | Menu / ContextMenu / MenuItem / ToolBar / Ribbon | [English](docs/en/controls-menus.md) |
| [控件·小组件与展示](docs/controls-widgets.md) | Icon / SymbolIcon / FontIcon / ImageIcon / PictureBox / CodeBlock / ScrollBar / ScrollViewer / Carousel / TransitioningContentControl / CoverView / CoverFlow / GifImage / CompareSlider / PreviewSlider / NotifyIcon / RatingControl / ThumbRate / Sparkline | [English](docs/en/controls-widgets.md) |
| [控件·图表](docs/controls-charts.md) | FluentChart 基类 / Line / Bar / Scatter / Candlestick / Boxplot / Pie / Radar / Gauge / Heatmap / TreeMap / Sunburst / Funnel / Sankey | [English](docs/en/controls-charts.md) |
| [窗口](docs/window.md) | FluentWindow、标题栏、Mica / Acrylic / Tabbed 背景与回退、DWM 圆角与描边 | [English](docs/en/window.md) |
| [主题系统](docs/theming.md) | 主题 API、完整设计令牌表、强调色派生、字体排印、自定义控件接入 | [English](docs/en/theming.md) |

## 支持平台

| 目标框架 | 说明 |
| --- | --- |
| `net46` | .NET Framework 4.6 / 4.6.1 / 4.6.2 |
| `net472` | .NET Framework 4.7.2 及以上（4.7.x / 4.8.x 取此资产，文字度量走 DPI 感知重载） |
| `net6.0-windows` | .NET 6 |
| `net8.0-windows` | .NET 8 |
| `net9.0-windows` | .NET 9 |
| `net10.0-windows` | .NET 10 |
| `net11.0-windows` | .NET 11 |

七个目标框架各自跑过同一套冒烟自检，NuGet 按「取不超过宿主框架的最高资产」挑选。

操作系统：Windows 10 及以上可正常运行。Mica / Acrylic / Tabbed 系统背景为可选项
（`WindowBackdrop`，需要 Windows 11 22H2+），低版本自动回退纯色背景且不抛异常。

## 快速开始

### 安装

```bash
dotnet add package WpfUi.Common
```

### 声明资源字典

在 `App.xaml` 里合并主题令牌字典与控件样式字典——这是接入本库所需的全部声明：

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

XAML 命名空间统一为 `http://schemas.wpfui-common/2026/xaml`，等价于
`clr-namespace:WpfUi.Common.Controls;assembly=WpfUi.Common`。

### 写第一个界面

```xml
<ui:FluentWindow x:Class="MyApp.MainWindow"
                 xmlns:ui="http://schemas.wpfui-common/2026/xaml"
                 Title="示例"
                 Width="800" Height="600"
                 WindowBackdrop="Mica"
                 ExtendsContentIntoTitleBar="True">
    <StackPanel Margin="24">
        <ui:FluentLabel Text="欢迎使用 WpfUi.Common" FontSize="20" UseSecondaryColor="False" />
        <ui:FluentTextBox x:Name="Input" Margin="0,12,0,0" PlaceholderText="输入点什么" />
        <ui:FluentButton x:Name="Action"
                         Margin="0,12,0,0"
                         HorizontalAlignment="Left"
                         Appearance="Primary"
                         Content="确定"
                         Icon="Send24"
                         Click="OnAction" />
    </StackPanel>
</ui:FluentWindow>
```

### 切换主题

```csharp
using WpfUi.Common.Theming;

ApplicationThemeManager.Apply(ApplicationTheme.Dark);
```

主题与图标的完整能力见下面 [主题系统](#主题系统) 与 [图标](#图标) 两节。

## 主题系统

主题状态是全局唯一的，`App.xaml` 里的 `ThemesDictionary Theme="..."` 与
`ApplicationThemeManager.Apply(...)` 写的是同一份状态，后者在运行时覆盖前者；
切换后所有控件（含自绘控件）立即跟上，不需要重建窗口。

```csharp
using WpfUi.Common.Theming;

// 浅色 / 深色（所有已创建控件自动换肤）
ApplicationThemeManager.Apply(ApplicationTheme.Dark);

// 自定义强调色
ApplicationThemeManager.Apply(ApplicationTheme.Light, Color.FromRgb(0, 120, 212));

// 跟随系统：首次解析系统设置，之后由 SystemEvents 自动跟上
ApplicationThemeManager.ApplySystemTheme();

// 系统外观被改但事件没到时手动重读一次
ApplicationThemeManager.RefreshSystemColors();

// 只给某个局部作用域换肤（令牌并进该元素的资源字典）
ApplicationThemeManager.Apply(myUserControl);

// 订阅换肤通知，刷新自绘内容
ApplicationThemeManager.ThemeChanged += (s, e) => myControl.InvalidateVisual();

// 读取当前调色板（Fluent 设计令牌）
Color fill = ApplicationThemeManager.Palette.ControlFillDefault;
Brush text = ApplicationThemeManager.Palette.TextFillPrimaryBrush;
```

`FluentPalette` 提供与 WinUI 对齐的设计令牌：文本填充、控件填充、描边、卡片 / 层、
强调色变体、系统状态色，配套还有 `FluentMetrics`（圆角 / 高度 / 动画时长）与
`FluentTypography`（字号与字体族）。完整令牌表见
[docs/theming.md](docs/theming.md)。

自定义控件接入主题的写法与库内控件一致：构造函数里 `ApplicationThemeManager.EnsureInstalled(this)`，
`Loaded` / `Unloaded` 里订阅退订 `ThemeChanged` 并在回调中 `InvalidateVisual()`，
取色一律走 `DynamicResource ...Brush` 或 `ApplicationThemeManager.Palette`。

## 控件总览

| 分类 | 控件 |
| --- | --- |
| 按钮与基础 | `FluentButton` `FluentHyperlinkButton` `FluentToggleButton` `FluentToggleSwitch` `FluentSplitButton` `FluentDropDownButton` `FluentButtonGroup` `FluentProgressButton` `FluentLabel` `FluentSeparator` `FluentShield` `FluentGotoTop` `FluentAnchor` `FluentPictureBox` `FluentTag` `FluentTagContainer` |
| 输入 | `FluentTextBox` `FluentPasswordBox` `FluentMaskedTextBox` `FluentRichTextBox` `FluentNumberBox` `FluentSearchBar` `FluentAutoSuggestBox` `FluentComboBox` `FluentCheckComboBox` `FluentPinBox` `FluentSlider` `FluentRangeSlider` `FluentTimeBar` `FluentCheckBox` `FluentRadioButton` |
| 日期时间与颜色 | `FluentCalendar` `FluentCalendarDatePicker` `FluentDatePicker` `FluentTimePicker` `FluentCalendarWithClock` `FluentColorPicker` `FluentClock` `FluentFlipClock` |
| 集合与数据 | `FluentListBox` `FluentCheckedListBox` `FluentListView` `FluentTreeView` `FluentDataGrid` `FluentGridView` `FluentTreeGrid` `FluentTransfer` `FluentPagination` `FluentPropertyGrid` `FluentLogView` `FluentConsole` |
| 导航 | `FluentNavigationView` `FluentTabControl` `FluentTabView` `FluentBreadcrumbBar` `FluentPage` `FluentFrame` |
| 布局与容器 | `FluentCard` `FluentCardAction` `FluentCardColor` `FluentCardExpander` `FluentExpander` `FluentElementGroup` `FluentWatermark` `FluentClientAreaBorder` `FluentStatusBar` `FluentStatusStrip` `FluentSplitContainer` `FluentFlexPanel` `FluentRelativePanel` `FluentCirclePanel` `FluentHoneycombPanel` `FluentWaterfallPanel` `FluentUniformGrid` `FluentWrapPanel` `FluentArc` |
| 进度与反馈 | `FluentProgressBar` `FluentProgressRing` `FluentStepBar` `FluentInfoBar` `FluentBadge` `FluentInfoBadge` `FluentSnackbar` `FluentErrorProvider` `FluentLoadingScreen` `FluentTaskbarProgress` `FluentChatBubble` |
| 对话框与弹出 | `FluentMessageBox` `FluentContentDialog` `FluentFlyout` `FluentPopup` `FluentDropDownList` `FluentToast` `FluentDrawer` |
| 菜单与功能区 | `FluentMenu` `FluentContextMenu` `FluentMenuItem` `FluentToolBar` `FluentRibbon` |
| 小组件与展示 | `FluentIcon` `SymbolIcon` `FontIcon` `ImageIcon` `FluentCodeBlock` `FluentScrollBar` `FluentScrollViewer` `FluentCarousel` `FluentTransitioningContentControl` `FluentCoverView` `FluentCoverFlow` `FluentGifImage` `FluentCompareSlider` `FluentPreviewSlider` `FluentNotifyIcon` `FluentRatingControl` `FluentThumbRate` |
| 窗口 | `FluentWindow` `FluentTitleBar` `FluentCaptionButton` |

外观统一由 `ControlAppearance`（`Secondary` / `Primary` / `Info` / `Success` / `Caution` / `Danger` / `Transparent` / `Dark` / `Light` 九值）与
`IAppearanceControl` / `IIconControl` 接口驱动，自研控件实现同名接口即可复用整套取色逻辑。

输入类控件统一提供圆角外壳、`PlaceholderText` 与左侧 `Icon`；列表 / 下拉 / 树沿用 WPF 原生
`ItemsSource` 绑定，同时保留蓝本的 `DataSource` / `DisplayMember` / `ValueMember` 写法。

## 图标

Fluent System Icons 字体已内嵌进程序集，随包分发，无需安装字体文件。
`SymbolRegular` / `SymbolFilled` 两枚枚举成员同名同序，可互相换算：

```xml
<ui:SymbolIcon Symbol="WifiWarning24" Width="20" Height="20" />
<ui:FluentIcon Symbol="Delete24" FilledSymbol="Delete24" Width="20" Height="20" />
<ui:FluentButton Content="删除" Icon="Delete24" Appearance="Danger" />
```

```csharp
using WpfUi.Common.Controls;

SymbolIcon icon = new SymbolIcon { Symbol = SymbolRegular.Play24 };
char glyph = SymbolRegular.Play24.GetGlyph();     // 字形字符（SymbolExtensions 扩展方法）
string name = SymbolRegular.Play24.GetString();   // 枚举名
SymbolFilled filled = SymbolRegular.Play24.Swap();// 同族填充符号
```

自绘内容里直接画符号用 `FluentPainting.DrawGlyph` 与内嵌字体族
`FluentTypography.RegularIcon` / `FluentTypography.FilledIcon`；位图与矢量图走
`ImageIcon`（图标位）或 `FluentPictureBox`（独立图片，带圆角裁剪与描边）。

## 运行 Gallery

```bash
dotnet run --project samples/WpfUi.Common.Gallery -c Release
```

Gallery 用左侧 `FluentNavigationView` 串起全部控件分类，右上角可切浅 / 深 / 跟随系统与背景材质，
每页都同时接受两种主题的目视验证。另有两套示例：

| 工程 | 说明 |
| --- | --- |
| `samples/WpfUi.Common.Gallery` | 控件总览（项目引用，`net8.0-windows`） |
| `samples/WpfUi.Common.Demo` | 最小接入示例：一个窗口把常用控件铺一遍（项目引用） |
| `samples/WpfUi.Common.Demo46` | 仿蓝本 .NET Framework 4.6 演示的分页示例，同时验收 NuGet 包本体 |

## 目录结构

```
src/WpfUi.Common/          库本体
  Controls/<分类>/          控件实现（一个分类一个目录，命名空间统一 WpfUi.Common.Controls）
  Themes/Controls/*.xaml    每个分类一份样式字典，由 Themes/Controls.xaml 汇总
  Theming/                  主题管理器、调色板、度量、排印、绘制辅助、窗口效果
  Markup/                   ThemesDictionary / ControlsDictionary / 图标标记扩展
  Interop/                  DWM、任务栏、Shell 等 Win32 互操作
  Resources/Fonts/          内嵌的 Fluent System Icons 字体
samples/WpfUi.Common.Gallery   控件总览演示程序（含浅/深两套主题）
samples/WpfUi.Common.Demo      最小接入示例（项目引用）
samples/WpfUi.Common.Demo46    net46 完整示例，同时充当包本体验收工程（NuGet 包引用）
tests/WpfUi.Common.Smoke       无界面冒烟自检（STA 线程实例化 + 像素断言）
docs/                        中文参考手册（docs/en/ 为等结构英文镜像）
tools/                       调色板与图标枚举生成脚本
```

## 从源码构建

```bash
dotnet build WpfUi.Common.slnx -c Release
dotnet run --project tests/WpfUi.Common.Smoke      # 冒烟自检，退出码非 0 即失败
dotnet run --project samples/WpfUi.Common.Gallery   # 控件总览
```

`samples/WpfUi.Common.Demo46` 在总解决方案 `WpfUi.Common.slnx` 里用 `PackageReference` 引**已发布到
nuget.org 的 `WpfUi.Common`**（不是项目引用），它的 `nuget.config` 只留 `nuget.org` 一个源，所以这个示例
本身就是「从公共源还原回来的包能不能用」的验收：

```bash
dotnet build samples/WpfUi.Common.Demo46 -c Release
```

干净克隆不必先 `dotnet pack`。改库期间想让示例直接吃本地构建，临时加一条源即可
（`<add key="local" value="../../src/WpfUi.Common/bin/Release" />`），别提交；
或删除 `~/.nuget/packages/wpfui.common` 后 `dotnet pack` + 重建，让全局缓存装的是本地产物。

多目标构建需要对应版本的 .NET SDK（`net46` / `net472` 需要 .NET Framework 参考程序集，
`Microsoft.NETFramework.ReferenceAssemblies` 已在工程里按条件引用）。

## 质量门禁

`.github/workflows/ci.yml` 在每次 push / PR 上跑三组：

- **手册门禁**（`ubuntu-latest`）：`python _test/verify-en-docs.py` 校验 `docs/en` 与中文版结构 1:1
  （标题数、表格行数、代码围栏数，并扫英文正文残留中文），`python _test/lang-nav.py --check` 校验
  每篇的双向语言行就位。
- **冒烟**（`windows-latest` × 七个目标框架并行）：`-warnaserror` 构建后逐 TFM 跑
  `tests/WpfUi.Common.Smoke`，退出码非 0 即失败，日志作为构件留存。冒烟里含一组按像素取样的自绘检查：
  把每个 `OnRender` 控件摆进没有底色的画布、渲染整块父级，再数控件框外的落墨——清单里 29 个取样点
  必须全为 0；另配一个故意越界 30 DIP 的反向对照，证明取样器确实看得见越界。
- **示例与打包**：Gallery 与 Demo 零警告构建，`dotnet pack` 后由 `python tools/check-package.py`
  核对包体——七个 `lib/` 目录各含 dll 与 XML 文档、中英手册 12 + 13 篇齐、版本号与
  `releaseNotes` 开头一致（1.0.0 那次包内漏了英文镜像，这条从此固化成门禁）。

CI 不构建总解决方案 `WpfUi.Common.slnx`：`samples/WpfUi.Common.Demo46` 引的是**已发布**的包，
版本号刚升而包还没推上 nuget.org 的那段时间必然 `NU1102`，那是发包中间态而非代码问题；
Demo46 的线上还原验证在包发布后单独做。

## 版本说明

### 1.4.0

- 图表族首发：13 个图表控件、5 套布局引擎，一次交付——笛卡尔系（Line / Bar / Scatter / Candlestick / Boxplot）、极坐标系（Pie / Radar / Gauge）、矩阵（Heatmap）、层级（TreeMap / Sunburst）、流向（Funnel / Sankey），与跨端契约 `chart-plan` 对齐，供 WPF 与 WinFormsUI 两端同口径实现。全部继承 `FluentChart` 基类：调色板随主题切换、tooltip 悬停、图例点击隐藏并自动重算标度、入场动画、空数据占位与本地化文案。
- 笛卡尔系交互四件套：tooltip、图例联动、动画之外，另有 dataZoom——滚轮以光标为锚 ×/÷1.2 缩放、拖拽平移、双击与 Ctrl+0 复位，缩放跨度有下限护栏；键盘方向键逐点移动、Home/End 跳端点、Enter/Space 选中、Esc 取消，每个图表都提供 `GetAccessibleSummary()` 无障碍摘要。
- 容量护栏 `FluentChartLimits` 统一收口：系列 32、单系列点 65536、类目 20000、热力格 20 万、层级节点 2 万、桑基节点 512 / 链路 4096，超限抛异常而非静默截断；桑基先做环检测，有环即抛。时间轴与对数轴口径本期显式未实现，传入即抛 `NotSupportedException`，手册写明。
- 视觉修复轮（对照截图逐项核验）：树图 Auto 标签不再挂到上一块头上、漏斗最宽层的层名按侧栏收口不再裁出控件外、饼环外标签按左右侧锚定不再压环、仪表指示环默认带宽从 0.75 放宽到 0.6 不再挤成细条。图表冒烟 73 项像素与几何断言全绿，七个目标框架 `-warnaserror` 零警告。
- 中英手册 `docs/controls-charts.md` / `docs/en/controls-charts.md` 逐控件属性表 + 示例 + 选型速查；Gallery 与 Demo46 新增图表页可直接对照。

### 1.3.4

- 大数据量渲染审计轮：列表族八处修复 + 一处容器焦点修复，公开 API 只多出 `FluentTreeNode.IsSelected` 一个成员，其余全是样式 setter 与内部实现，宿主无需改代码。三处数据修复同一个根因——本库的隐式样式不 `BasedOn` 原生样式，原生那条虚拟化 setter 就静默丢了：`ScrollViewer.CanContentScroll` 对非 `ItemsControl` 的元数据默认是 `False`，`FluentDataGrid` 因此退回像素滚动，1 万行首屏 21.5 秒、每帧约 1 秒，补回 setter 后是 71 毫秒 / 11 个行容器 / 每帧 5 毫秒。`ComboBox` 与 `ItemsControl` 的原生 `ItemsPanel` 是普通 `StackPanel`（`ListBox` 系才是虚拟面板），下拉浮层因此两条都要补，`FluentComboBox` 展开 1 万条从 11.1 秒降到 26 毫秒、浮层只有 12 个条目容器；多选下拉的勾选态存在控件侧、容器 `Prepare` 时按数据回读，滚出再滚回不丢勾。
- `FluentGridView` 的面板由蓝本同款 `WrapPanel` 换成库内新增的自绘 `VirtualWrapPanel`（`internal`，`VirtualizingPanel` + `IScrollInfo`），只生成视口加上下各一行缓冲的容器：460×380 视口下 200 / 1000 / 2000 / 5000 个图块都恒定 20 个容器、首屏 91~117 毫秒、每帧 4.7~5.1 毫秒，860×640 放 3000 个图块稳定在 66~72 个容器。自绘虚拟面板的四个框架坑在实现里一并处理：`IScrollInfo` 没有视口回调 setter（只能从 measure 约束推）、面板首轮 measure 时 `ItemContainerGenerator` 还是 null（要问 `ItemsControl.GetItemsOwner`）、刚 `PrepareItemContainer` 的容器拿到的是套样式前的 `DesiredSize`、宿主 `ActualWidth` 含内边距/边框/滚动条——所以格子度量每轮向宿主重读并按面板自己的视口宽重算。
- `FluentTreeView` 三条开关一起上，最后一条最容易漏：`VirtualizingPanel.IsVirtualizing` 在 TreeView 这条链上不随面板继承，必须显式写死。实测 4000 个根节点首屏 90~120 毫秒、只建 20 上下个容器、每帧 9~16 毫秒；同口径原生 `TreeView` 是 2.4~3 秒 / 4000 容器 / 132 毫秒，本库修复前 6.1 秒。根层虚拟化后未展开的节点没有容器，所以选中搬到数据侧——新增公开的 `FluentTreeNode.IsSelected` 与容器样式双向绑定，`SelectNode` 先写数据再逐层展开祖先，节点在不在视口里都能选中、滚进视口自然点亮，`SelectedNodeChanged` 按节点身份去重，不会出现「数据先中、容器后亮」报两次。展开出来的子层由父容器持有、不在虚拟化范围内，手册连同两条出路（按需加载、改用 `FluentTreeGrid`）一起写明。
- 两处自绘面不再「首屏画全量 / 续写重抄整段」：排布完成前滚动宿主拿不到视口（`ViewportHeight` 与 `ActualHeight` 都是 0），原先按面自身高度（行高 × 行数）兜底等于把整份日志重画一遍，1 万条首屏 6.7 秒；现在未知那一帧只画一行占位并挂一次 `Loaded` 优先级补画，同一口径 89 毫秒。控制台的行尾巴改成 `StringBuilder` 缓冲、换色或落行才结清成文本段，早先逐段 `+=` 让宿主按字符流式写入时每次重抄整段，5000 段 × 200 字符要 106 秒，现在 23 毫秒。
- `FluentTreeGrid` 的 `RootNodes` / `Nodes` 纯新增改成合批到本轮派发末尾：逐条 `Add` 各自触发整表重建会走到 O(N²)，1 万个根节点实测 165 秒，合批后同量级 8 毫秒。`VisibleRows`、设置 `SelectedNode`、`FindRow`、模板应用这些要立刻读到行的入口会先把挂着的重建补掉，语义对宿主不变；**移除仍当场重建**，保证「选中节点离开树」的广播不延后。
- 容器焦点修复：WPF 把 `Control` 的 `Focusable` 元数据默认值改成了 `true`，于是只作表面用的面板也占 Tab 位、`Focus()` 还能成功，宿主若挂了强调色 `FocusVisualStyle` 就表现成「点一下面板套一圈环」——有宿主为此自己重写了零 Trigger 的卡片样式。库的卡片模板本身是清白的（Trigger 数为 0），焦点框令牌也永远不是强调色。新增内部 `FluentContainerDefaults.Apply` 覆盖 `Focusable` + `IsTabStop` 两条元数据（宿主显式赋值仍覆盖得回来），按蓝本 `Panel` / `Label` 语义关掉 13 个纯展示类型：`FluentCard`（`FluentCardColor` 继承）、`FluentClientAreaBorder`、`FluentStatusStrip` / `FluentStatusBar`、`FluentEmptyState`、`FluentInfoBadge`、`FluentInfoBar`、`FluentTimeline` + `FluentTimelineItem`、`FluentProgressBar` / `FluentProgressRing`、`FluentStepBar`、`FluentTransitioningContentControl`、`FluentArc`。可点击的 `FluentCardAction` 与 `FluentShield` 保留按钮焦点语义与库内焦点框；宿主把 `Focusable` 设回 `true` 时要自备 `FocusVisualStyle`，中英手册都写了。
- 冒烟 222 → 232 项：「大数据：」九项用容器数与语义断言（读时对齐、移除当场生效）加上至少十倍余量的耗时上界，刻意不用 n 对 2n 的计时比，那在忙碌的 CI 机器上会翻；容器焦点项逐个断 15 个实例 `Focus()` 失败、`MoveFocus` 真的跳过夹在两个按钮之间的卡片、可点击卡片仍可聚焦且保留库内焦点框。七个目标框架全绿，`-warnaserror` 零警告。
- 中英手册同步：`controls-collections.md` 补 DataGrid / TreeGrid / GridView / TreeView / LogView / Console 的口径与实测数字，`controls-inputs.md` 补 ComboBox 与 CheckComboBox 两段备注，`controls-layouts.md` / `controls-feedback.md` / `controls-widgets.md` 写容器焦点约定与名单。

### 1.3.3

- 自绘审计轮：库里 22 个自绘控件的整段 `OnRender` 都补上了「裁进自身矩形」。蓝本走 GDI+ `Graphics`，
  天生裁在客户区里；WPF 的 `Control` 默认 `ClipToBounds=false`，照搬同一套绘制算术后，跨边界的半行、
  最后一行外的半块、贴边的把手不是消失，而是画到了兄弟控件身上。实测外溢最多的是骨架屏高光 4422 px、
  翻页钟 2360 px、水印 2811 px、封面流 1291 px。
- 新增内部工具 `FluentPainting.ClipToSelf`：按控件 `ActualWidth` / `ActualHeight` 压一层 `PushClip`，
  返回一个 `using` 令牌（`DrawingContext.Pop` 只能配对调用，包成令牌免得中途 `return` 漏弹）。
  它是 `internal`，公开 API 面没变，宿主无需改任何代码。
- 裁剪只裁到控件框，绝不裁到子矩形：分页条的焦点环、区间滑块与时间条贴边的把手、颜色样本条这些
  「有意越出子矩形」的绘制仍保持蓝本几何；本来就靠布局或自带裁剪收边的 `FluentPictureBox` /
  `FluentRatingControl` / `FluentArc` / 布局面板系列不动，但一并纳入同一道像素门禁。
- 修掉一处真实蓝本漂移：`FluentSparkline` 在 `HighlightLast`（默认开）时按「半线宽 + 半径增量」留内缩，
  比蓝本的「整半径」少了半个线宽，末点圆环被切在框边上；现按蓝本同款 `线宽 × 圆点半径比` 取留白。
  副作用是笔画粗到圆半径盖过控件高时，排版框被整块挤到框外、画面留白——这与蓝本同算术（`Graphics`
  同样裁掉），不再外溢。
- `FluentScrollBar` 补一处状态泄漏：拖到一半控件被拆树（关页签、收浮层）时，模板里 `Thumb` 的
  `DragCompleted` 未必还能冒泡上来，`_dragging` 一直挂着就再也淡不出去。现在 `Unloaded` 里一并清掉；
  正常丢捕获不受影响——`Thumb` 自己在 `LostMouseCapture` 的类处理器里会补发 `DragCompleted`。
- 冒烟 218 → 222 项：新增「29 个自绘控件框外零落墨」的批量像素取样（无底色画布 + 渲染整块父级 +
  框内落墨反空过）与一个故意越界 30 DIP 的反向对照。变异验证：把裁剪换成巨幅矩形后，门禁立刻点名
  封面流 1291 / 迷你柱状 48 / 骨架屏 4422 / 水印 2811 / 分页条 916 / 对比滑块 494 / 表盘时钟 193 /
  翻页钟 2360 / 颜色选择 6 px。七个目标框架全绿，`-warnaserror` 零警告。
- 中英手册各补一节裁剪约定；`FluentFlipClock` 里「父级给小了自然裁掉」这条错误假设的注释一并更正。

### 1.3.2

- 接着 1.3.1 把滚动条的另一半修完：那次把「最短 24」挪到了数轴，跨轴不再被撑粗，但**沿轴方向仍会顶出轨道**。
  原生 `Track` 算滑块起点用的是「轨道长 − 逻辑滑块长」·比例，而 `MinHeight` / `MinWidth` 要到夹最终尺寸时才生效——
  起点按没夹过的短滑块算，画出来却是被最短夹长的实际长度。内容一长，滑块末端就压在翻页箭头按钮上，
  120 高的条实测越界 16 DIP（其中 4 DIP 画出滚动条自身边界）。
- 新增 `FluentScrollBarTrack`（派生自 `Track`，模板部件所以是公开类型）：基线排完之后按滑块**实际**长度
  把起点沿数轴夹回 `[0, 轨道长 − 实际长]`。末端贴齐轨道、最短 24 照旧保留，位置语义与蓝本
  `FluentNcScrollBar` 一致（先 `Math.Max` 夹长度、再算 `travel`）。两份模板的 `PART_Track` 已换成该类型，
  宿主自铺模板时可直接用；沿用原生 `Track` 则退回上述越界行为。
- 顺带修掉淡出守卫：`FluentScrollBar` 原判 `IsMouseCaptured` 来决定「拖动期间不淡出」，而原生 `Track`
  把鼠标捕获放在模板里的 `Thumb` 上，条自身在拖动期间从未捕获——指针一滑出轨道就照样淡出。
  现在改为在构造函数登记 `Thumb.DragStarted` / `DragCompleted` 维护拖动标记（事件从模板冒泡上来，
  与模板何时应用无关）。
- 复查中还量到一处**刻意不改**的行为：浮层模式（`IsOverlayScrollBars="True"`，默认）下淡出只把 `Opacity`
  降到 0，而 WPF 里透明元素照旧参与命中测试，所以条所占那 14 DIP 内的点击仍归滚动条。这是 WPF 语义、
  不是缺陷，中英手册各补一条并给出 `IsOverlayScrollBars="False"` 的兜法。
- 冒烟 216 → 218 项：新增数轴几何与拖动不淡出两例，并都做过变异验证（把夹取提前返回、把拖动判定摘掉，
  两例分别报「112 vs 轨道 96」与「拖动期间不启动淡出」）；几何例必须用真 Show 的宿主量
  `TranslatePoint` + `RenderSize`，未渲染的宿主里 `RenderSize` 是 0，断言会空过。
  七个目标框架全绿，`-warnaserror` 零警告。

### 1.3.1

- 滚动条滑块的最短长度此前两个方向都设：`FluentScrollBarThumbStyle` 同时写了 `MinWidth=24` 与 `MinHeight=24`
  （本意是「沿滚动轴最短 24」），而两份模板只在跨轴钉了 `Width=6` / `Height=6`——WPF 里 Min 压过显式尺寸，
  于是纵向滑块实测 24 宽，比 14 DIP 的轨道还厚，宿主不裁剪时就压在旁边的单元格和表头上；横向同理被撑到 24 高。
- 修法是把「最短 24」放回数轴：样式里两条 Min 全删，纵向模板写 `MinHeight=24`、横向模板写 `MinWidth=24`，
  跨轴不设限。条回到 6 DIP，悬停 8 与轨道 14 都不变。
- 本章字典还给原生 `ScrollBar` 注册了隐式样式，所以多行 `FluentTextBox`、原生 `ListBox` / `DataGrid`
  这些「控件模板内部」的滚动条同样中招，也由这一处改动一并修好。
- 中英手册 `controls-widgets.md` 的模板部件条目同步改写（原来写的是「`MinWidth` / `MinHeight` 均 24」，
  照抄了缺陷）。冒烟 215 → 216 项：新用例读的是 `MinWidth` / `MinHeight` 有效值与按轨道约束量出的
  `DesiredSize`，而不是模板上的 `Width`——正是这一点让旧缺陷一路绿灯；负对照下它会报「期望 0，实到 24」。
  七个目标框架全绿，`-warnaserror` 零警告。

### 1.3.0

- 新增两个日志控件，均为纯自绘：`FluentLogView`（结构化日志）与 `FluentConsole`（流式终端）。
  两者都直接派生自 `Control`，既不套 `ItemsControl` 也不从 `FluentListBox` 继承——行由内部 `LogRowSurface`
  按视口绘制，命中与选择自己算坐标，所以一万条日志实际只画屏幕上那几十行。
- `FluentLogView` 的一条记录是一个 `FluentLogEntry`（时间戳 / 级别 / 来源 / 消息 / 异常）：六个 `FluentLogLevel`
  各自配色并配 `TRC` `DBG` `INF` `WRN` `ERR` `FTL` 胶囊，`Fatal` 半粗；工具栏带级别芯片筛选（`VisibleLevels`）、
  搜索框（`SearchText` + `SearchIn`）、跟随开关、复制、清空与状态栏；`MaxEntries` 从表头裁并计数到 `TrimmedCount`，
  滚离底部时挂未读浮标；支持多选、`Ctrl+C` 复制、`ExportTo` 出纯文本或 CSV，行悬停给含异常全文的完整 tooltip。
- `FluentConsole` 收的是文本流：`AppendText` 不带换行就续在同一行，`\r` 覆写末行（进度条那种写法），
  ANSI SGR 子集着色（`AnsiRendering` 分 `Off` / `Strip` / `Parse` 三档）、光标块闪烁（系统关掉动画时常亮）、
  行号与时间戳、`MaxLines` 按行裁到 `TrimmedLines`，另有 `GetText` / `GetSelectedText` / `CopyAllToClipboard` / `ExportTo`。
- 数据接入分三层且零外部依赖：公开 API + `Entries` 集合绑定（宿主自己的可变集合会跟着写回）+ 事件
  （`EntryAdded` / `EntryActivated` / `EntriesTrimmed` / `SelectionChanged`）；`FluentLogTraceListener : TraceListener`
  弱引用挂进 `Trace` / `Debug` 输出并按关键字判级；`FluentLogWriter : TextWriter` 可直接 `Console.SetOut`，也认 `[INFO]` 这类前缀。
  刻意不做 `Microsoft.Extensions.Logging` 桥接——那会给七个目标框架引入外部包。
- 主题与本地化：新增第 33 本样式字典 `Themes/Controls/FluentLog.xaml`，取色一律走调色板令牌
  （`SystemFillCaution*` / `SystemFillCritical*` / `TextFill*` / `SystemAccentColorPrimary*`）；取词表 `UiText` 由 27 键扩到 37 键
  （`LogFollow` / `LogCopy` / `LogClear` / `LogEmpty` / `LogStatus` / `LogTrimmed` / `LogUnread` / `ConsoleStatus` /
  `ConsoleTrimmed` / `ConsoleEmpty`）；两个控件各配自动化同伴（控件类型 `List`，状态串报「可见 / 总数」）。
- 蓝本 `WinformUi` 没有对应件，属本库有意新增，中英手册都按偏离写明；Gallery 补了日志与终端两块演示，
  Demo46 数据页第九张卡片演示灌日志、写入器灌文本、导出 CSV、进度覆写与 ANSI 色板。
- 冒烟 202 → 215 项：新增行面绘制与坐标命中、级别筛选与搜索、裁头计数与状态栏、跟随与未读浮标、
  回车覆写末行、SGR 解析、`TraceListener` 与 `TextWriter` 判级等断言，七个目标框架全绿，`-warnaserror` 零警告。

### 1.2.3

- `FluentCalendar` 补上够得着远期日期的年份导航：此前表头只有一对翻月箭头，标题是纯绘制文字，
  从 2026 走到 2130 要按 104 次下箭头，合同到期日这类字段在界面上根本填不出来。
- 新增公开枚举 `FluentCalendarView`（`Day` / `Month` / `Year`）与依赖属性 `View`（默认 `Day`）：日态仍是 6×7 日期网格，
  年态是 4×3、每页 12 年，月态是 4×3 月份网格。点表头标题按 **日 → 年 → 月 → 日** 循环，与原生 WPF
  `Calendar.CalendarMode`、WinUI `CalendarViewMode` 的三态同构。
- 单箭头的步长按档位取：日态 ±1 月、月态 ±1 年、年态 ±12 年；日态两侧再各配一对双箭头 `«` `»`（±1 年），
  并公开同名方法 `GoToPreviousYear()` / `GoToNextYear()`。`GoToToday()` 除回到当月外现在也复位成日态。
- 三态共用一块画布：年/月态仍给星期行留位，切档时网格不上移，指针不会从格子滑进表头；年态页起始对齐 12 的整倍数，
  翻页不重不漏；今天 / 本月 / 本年沿用同一套强调色画法（选中优先于今天）；越过 `DateTime` 量程的格子既不绘制也不响应命中。
- 选年、选月**不**广播 `DateSelected`，只有日态点格子才算选完：三个宿主（`FluentCalendarDatePicker`、`FluentDateTimePicker`、
  `FluentCalendarWithClock`）语义完全不变，浮层在选年选月期间保持打开，选到日才收起或回写。
- 三态是本库超出蓝本之处（蓝本 `FluentCalendar` 只有日态与一对翻月箭头），中英手册都按有意偏离写明；
  Gallery 补了切档说明、一颗直接进年视图的按钮，Demo46 内嵌日历的副标题同步。
- 冒烟 197 → 202 项：新增标题命中区与三态循环、各档箭头步长、双箭头与 `GoTo*Year` 同一步、年态 12 格不溢出 280×276、
  选年选月不广播 `DateSelected`、日历框浮层选到日才收起等断言，七个目标框架全绿，`-warnaserror` 零警告。

### 1.2.2

- 蓝本复查的第二轮，只修不扩：这一轮挑的是浮层族、树/表族、瞬时反馈族，按「模板与注释承诺过什么」和「蓝本 12-15 之后又改了什么」两条线逐条核。
- 修 `FluentLoadingScreen.Show(owner, text)` 叠层：同一窗口二次 `Show` 会再包一层遮罩，而 `HideScreen()` 只揭自己那一层，
  宿主内容永久压在剩下的遮罩下取不回来。现在按蓝本 `FluentDialogs` 的做法复用那一层，只把文字改成最后一次请求的值并返回同一实例。
- 修 `FluentContentDialog` 的按键与焦点：留空的按钮是 `Collapsed`，而收起状态的元素在 WPF 里拿不到焦点，
  于是「焦点送进主按钮」把键盘留在了宿主，对话框自己的 `OnKeyDown` 永远收不到 Esc——本库文档承诺的 Esc 根本没实现。
  现在焦点给第一颗**可见**按钮（主→次→关闭），Esc 兜底挂在宿主窗口的 `PreviewKeyDown`，宿主窗口关闭时对话框同步收起，
  `Show` 前宿主里打字的元素在 `Close` 时归还焦点。
- 修 `FluentTreeView` 的悬停起底：条目模板里嵌着 `ItemsPresenter`，而 WPF 对鼠标元素的所有祖先都报 `IsMouseOver = true`，
  触发器挂在 `TreeViewItem` 自身会让悬停深层节点时整条祖先链一起亮。改成 `SourceName="Row"` 只判标题行，与蓝本按 `_hoverIndex`
  只点亮光标那一行一致。
- 修 `FluentTreeGrid` 的选中随折叠丢失：`Rebuild()` 以前把「被父级折叠挡住」当成「选中没了」，清掉 `SelectedNode` 还广播一次空选中，
  宿主在事件里丢掉的筛选/详情上下文重展开也回不来。现在按蓝本 `Rebuild` 的判定：只有节点真离开树才清并广播，折叠期间保留、重展开自动指回那一行。
- 补成环守卫：`FluentTreeNode.Nodes` 与 `FluentTreeGridNode.Nodes` 现在构造时创建带守卫的集合子类，把节点装进自己或自己的后代直接抛
  `ArgumentException`（蓝本 12-15 轮同名 `Guard`）。此前脏数据会让拉平递归沿环走下去，栈溢出直接带走进程。
- 修 `FluentSnackbar` 的贴底位置：偏移是算出来的，蓝本靠 `Anchor=Bottom` 天然跟随，而本库只听了自身 `SizeChanged`——
  显示期间宿主窗口改大小，消息条就留在旧位置。现在宿主窗口的尺寸变化同样重算，且处理器在建/拆浮层时对称挂摘，反复弹出不堆处理器。
- 修 `FluentCheckComboBox` 的广播口径并补 `RefreshItems()`：`SelectAll()` / `ClearSelection()` 在状态没变时不再重画容器、不再发
  `CheckedItemsChanged`（宿主多半在事件里重画整页）；条目从列表里被剪掉时现在会广播，此前监听方一直按旧集合筛选；
  新增蓝本同名的 `RefreshItems()` 用于条目来自不通知的数据源时重读，重读换绑会先经过一次「集合清空」，剪除被按住到重读完成后按最终内容执行，
  不会把仍在新列表里的勾选一起丢掉。
- 跟上蓝本 1.8.1 的 `FluentInfoBadge`：圆点从 16×16 改为 10×10（新增同名常量 `DotSize`），数字胶囊的内缩从 10 改 8、宽度改为按本控件实际生效字体
  **实测**（量不了才退回每位 7 的估算），此前按位数估算会把三位数裁进胶囊外。
- 修 `FluentPopup.ShowBelow(anchor, height, width)` 不夹尺寸：WPF 的 `Popup` 放不下只会换边，不会把超出工作区的宽高收回来，
  比工作区还高的浮层两头都够不着。现在宽高都夹进 `SystemParameters.WorkArea`（多屏取主屏，与本库浮层既有口径一致），顺带挡住锚点宽度为 NaN 的情况。
- 修 `FluentFlyout` 的收尾：主动 `Close()` 先摘旧 `Popup` 的回调再关它，light-dismiss 之后补一次 `Close()` 不再二次广播 `Closed`；
  旧浮层迟到的回调被识别并丢弃，不会把刚重建的新浮层误拆。
- 修 `FluentNotifyIcon` 换图标的顺序：先销毁旧 HICON 再装新的，托盘会短暂持着已释放的句柄（图标闪空或画花）。现在先造先装、旧的后销毁。
- 修 `FluentTabView` 拖拽换序的两处收尾：拖的正是选中页签时，`RemoveAt` 会让 `Selector` 丢掉选中、内容区一片空白，现在插入后按对象引用把
  `SelectedItem` 还原（蓝本 `MoveTab` 同款）；捕获被别处抢走（切窗、系统弹窗）时抬起事件根本送不到，拖拽状态会留在原地，
  下一次随手横扫表头就按旧索引误换序——现在补 `LostMouseCapture` 与「按键已松」两条兜底收尾（蓝本 `OnCaptureLost` 同一段）。
- 冒烟 194 → 197 项：新增遮罩复用、对话框按键兜底与可见按钮取焦、成环守卫、多选下拉广播口径、浮层尺寸夹取、light-dismiss 单次回调、
  悬停触发器限定行、消息条跟随宿主尺寸等断言，七个目标框架全绿，`-warnaserror` 零警告。中英手册同步。

### 1.2.1

- 修 `FluentToast` 卡片没垫底：宿主窗是全透明分层窗，模板里 `Surface` 却从没设过 Background，只有严重级那层色在铺。
  Success / Warning / Error 用的是不透明粉彩色板，看着正常；`Informational` 亮色只有 50%、暗色只有 3% 不透明度，
  又恰好是 `FluentToast.Show(标题, 正文)` 的默认级别——于是最普通的一条通知只剩图标、描边和文字浮在桌面上。
  `Surface` 现在铺 `SolidBackgroundFillQuarternaryBrush`，正是蓝本 `BlendOverParent` 对顶层窗回落的那层底，模板与它自己的注释终于一致。
- 跟上蓝本 2026-12-15 自我检测轮的三处改动：悬停改为冻结倒计时（同名 `_deadline` / `_remaining`），移开按**剩余**时间续计，
  反复擦过卡片不再把它永久留在屏上（剩余被算成非正数时按蓝本兜底退回原时长）；一组排到越过锚定矩形底边时收起最旧一条，
  而不是停到屏外继续占位、继续计时（并挡住移除引起的重入），最新那条永远保位；`OwnerWindow` 只在确实给了锚定窗口时才摘
  `Topmost`，只设模式不给窗口就退回屏幕角并保留置顶。
- 另三处小修：`Title` 与 `Message` 同路重算单 / 双行版式；不经 `FluentToast.Show` 直接用宿主窗时，模板一应用就算好图标字形色，
  不再留一个隐形字形；锚定窗口在建句柄之前就关闭时，那个临时处理器也一并退订。
- 排布角**保持右上角**：蓝本同一轮把未锚定的一叠挪去了右下角，但本库自加的锚定模式按窗口右上角排布，两处共用一个角才讲得通；
  中英手册都按「刻意偏离」写明，不再把它说成蓝本行为。
- 冒烟 191 → 194 项：新增卡片表面不透明断言、剩余时间续计与「退场已开始就改不写回来」断言、短锚定窗口下的最旧让位断言，
  七个目标框架全绿，`-warnaserror` 零警告。

### 1.2.0

- 一轮控件扩充：新增五个蓝本没有、日常界面又绕不开的控件，全部零第三方依赖。
- `FluentDateTimePicker`（日期时间与颜色篇第九个）：一条输入框收日期加时间，浮层是「月历 + 时 / 分（可选秒）列 + 确认 / 取消」，
  与 `FluentTimePicker` 同族——浮层里只是暂存，点确认才写回 `SelectedDateTime`。`MinDate` / `MaxDate` 先挪日再夹时刻，
  `MinuteIncrement` 把分钟列切成 00 / 15 / 30 / 45 这类步长，未开秒列时写回秒位归零，浮层收起后部件引用全部丢弃、下次按最新值重建；
  浮层未开且有值时 `Delete` / `Backspace` 直接清空。派生自 `FluentPickerBase`，无约束时 240×32。
- `FluentTimeline` / `FluentTimelineItem` / `FluentTimelineState`（集合与数据篇第十一个）：竖向时间线，用于审批流、操作日志、轨迹。
  竖线画在条目自己的格子里并铺到条目底边，相邻条目首尾相接；条目间距是内容列的下内边距，拉开也不会扯断线。
  四态取色（中性 / 进行中带光环 / 完成绿 / 失败红）；普通对象塞进 `Items` 会自动包成条目，字段用 `ItemContainerStyle` 绑。
  父级下发 `ColumnGap` / `ShowConnector` 时只覆盖宿主没手写的条目——按「当前值等于上一轮推下去的值」判定，二次改开关仍能传下去。
- `FluentSparkline` / `FluentSparklineKind`（小组件与展示篇第十四个）：迷你走势图，`Line` / `Area` / `Column` 三种画法，
  `ItemsSource` 直接放数字或配 `ValuePath` 取字段；脏值（非数字、null、NaN、±无穷）逐项跳过而不是把折线扯断，`Minimum` / `Maximum`
  钉死纵轴以便同列多行横向比高低，`AutoTrendColor` 按首末差自动涨绿跌红。刻意不做坐标轴、图例与提示气泡——那与「塞进单元格」的定位冲突。
- `FluentEmptyState`（进度与反馈篇）：字形或位图 + 标题 + 说明 + `Content` 操作区，任一段为空对应整行收起，只给标题也能用；
  默认居中、不占 Tab 焦点，禁用整块降到 45% 不透明度。
- `FluentSkeleton`（进度与反馈篇）：骨架屏占位，`Lines`（头像 + 若干行）/ `Block` / `Circle` 三形状，一道横扫高光共享同一波峰
  （画刷走绝对坐标映射）。动画只在「`Animate` + `IsVisible` + `IsLoaded`」齐备时运行，`Unloaded` 立即停表复位；
  系统关掉「显示动画」时构造即静止，只剩灰块（CI runner 正是这种会话，所以冒烟里那条要自己按下 `Animate` 才测得到三门控）。
- 取词表 `UiText` 新增 `PickDateTime`（26 → 27 键），日期时间框的占位文字与确认 / 取消按钮都随宿主 UI 文化取词；
  手册的键表同步补齐中英两份。
- 设计器与演示：五个控件都带 `[ToolboxItem(true)]` + `Category("Fluent UI")` + `Description` 智能标记，属性面板与 IntelliSense 观感同既有控件一致；
  Gallery 新增对应演示（时间线的动态增删与节点尺寸、骨架屏与空状态互切、四条对齐纵轴的迷你走势图、两个日期时间选择器）。
- 手册覆盖面重扫：反射导出的公开类型 **268 个全部在中英两份手册里有名**（259 → 268，新增的九个类型逐一入册），
  中英镜像结构 1:1 校验（行 / 标题 / 围栏 / 表格行，12 组）与 26 文件语言行门禁全绿；`dotnet pack` 后包体核对同样通过
  （7 个 lib 目录、中文手册 12 篇、英文手册 13 篇、更新说明以版本号开头）。
- 冒烟自检 185 → **191 项**，七个目标框架全绿、`-warnaserror` 零警告。过程中定位到的是冒烟框架自身的取样陷阱而非控件缺陷：
  `RenderTargetBitmap.Render(element)` 按**父级坐标**取内容，宿主窗口里居中的小控件会整块落在位图外（看起来像「没画」），
  需要按自身坐标取样的控件进宿主前必须设 `HorizontalAlignment=Left` / `VerticalAlignment=Top`；`RenderPixels` 的文档注释已写明这条。
  另外淡色占位色（浅色 `SubtleFillTertiary` = `#06000000`）在通用「alpha > 8 算有墨」阈值下必然数到 0，故新增 `InkCountAtLeast` / `MaxAlpha` 两个取样助手。

### 1.1.0

- 一轮加固版，目标是「脏值灌不进、事件不漏、焦点能重绘」：用反射把每个公开依赖属性逐个喂 NaN / 负值 / 正无穷 / 类型极值，
  再配五路读码审计逐条核实，只修可证的缺陷。
- **钳制自身才是崩溃源**：布局面板的强制回调写 `return 0;` 装箱成 `Int32`，属性系统按 `double` 复核后直接抛
  「“0”不是属性“RowSpacing”的有效值」——XAML 里写一个负数不是被钳制而是炸宿主。该回调挂在 `FluentLayoutPanel` 基类上，
  八个 double 属性、八个派生面板一起中招。同批扫出的另外两类问题:既有钳制里 `Math.Max` / `Math.Min` 对 NaN 与正无穷原样放行,
  以及一批属性压根没有钳制。
- 新增钳制与上限：`FluentLayoutPanel.Padding`（此前完全不钳，分量直接加进期望尺寸）→ `MaxPadding = 4096`；
  `FluentElementGroup` 的 CellWidth / CellHeight / Gap（会量出 NaN / 无穷并在 Arrange 抛异常）→ `MaxCellSize = 4096`；
  `FluentWaterfallPanel.Columns = int.MaxValue` 原本是 `OutOfMemoryException`（每轨道一个数组）→ `MaxColumns = 1024`；
  `FluentTreeView.ItemHeight`（此前无钳制）夹进 [8, 1024]、非有限值退回 30；状态栏 / 标签容器 / 工具栏的 Gap 补齐
  `MaxGap = 4096`（对齐 `FluentButtonGroup` 既有约定），`FluentGridView.Spacing` 补 `MaxSpacing = 4096`。
- 全库把 `Math.Max` / `Math.Min` 挡不住的 NaN 与正无穷统一收口（新增 `FluentPainting.IsFinite` / `FiniteAtLeast`）；
  `FluentRangeSlider` 与 `FluentTimeBar` 的自校正一律改走 `SetCurrentValue`，不再把宿主的 `Mode=TwoWay` 绑定顶掉，
  量程被 NaN / 无穷占住时直接回滚原值。
- 交互与泄漏：`FluentCoverView` / `FluentPickerBase` 的自绘焦点环补键盘聚焦重绘（Tab 进出此前不刷新）；
  `FluentCoverFlow` 在捕获被切窗口或系统弹窗抢走时按松手吸附，不再停在半格；`FluentCarousel` 只认指示器宿主里
  长出来的按钮，幻灯片内容里的 Button 不再被当成圆点吞掉；`FluentPropertyGrid` 把已开编辑器内的二次点击交还给
  编辑器放光标；`FluentPagination` 在没有鼠标捕获时也能清掉按压态；`FluentTitleBar` 重复套模板不再往标题栏宿手上
  叠 `Loaded`；`FluentTreeGrid` 对移除的列与 `Reset`（不带 OldItems）清扫钩子，被丢弃的节点不再反过来拖整表重建；
  `FluentScrollBar` 的淡出计时表离树即停；`ApplicationThemeManager` 与 `SystemThemeWatcher` 的静态表每次登记先清
  失效条目，不再只增不减。
- 手册同步：脏值口径、新增公开常量与 `FluentTreeView` 的 `DisplayMemberPath` / `ItemTemplate` 互斥（需先置空模板）
  逐条写进中英双份；冒烟自检 170 → **185 项**，新增 15 项（含 5 组脏值回归），net46 起七个目标框架全绿，
  `-warnaserror` 零警告。

### 1.0.9

- 纯文档版本，行为零改动。手册是打进 nupkg 的，所以这轮补的条目必须走一次发版才能到消费者手上。
- 补上四个「类型存在、手册从没提过」的公开类型：`ColorToBrushConverter`（换算口径 + `{x:Static ui:ColorToBrushConverter.Instance}` 直接复用）、
  `UiTextExtension`（`{ui:UiText 键名}` 背后的类型与 `Key` 内容属性）、`FluentTimeBarEdge`（蓝本同名的 public 枚举，但控件没有给它任何对外入口）、
  `FluentShieldSegmentCornerRadiusConverter`（分段圆角的模板支撑件，已标 `[Browsable(false)]` + `[EditorBrowsable(Never)]`，业务代码别直接用）。
- 公开类型覆盖面重新扫过：**259 个全部在手册里有名**，中英镜像结构 1:1 校验（行/标题/围栏/表格行）与 26 文件语言行门禁全绿。

### 1.0.8

- `FluentPagination` 的焦点框收口：分页条没有自己的样式，`FocusVisualStyle` 一直是未设置状态，
  宿主样式或主题字典照样能把框架默认的虚线框套到整条分页栏外面，鼠标点一下页码就留下一圈。
  现在构造期写死一个本地 `null`——本地值优先级高于样式触发器，这条路彻底封死。
- 自绘焦点环的行为不变，仍只在键盘聚焦时出现（对齐蓝本的 `Focused && ShowFocusCues`）：鼠标点选页码
  之后什么都不留，Tab 进来才有一圈；Left/Right/Home/End 与鼠标翻页语义原样。
- 应用侧此前为绕开这个现象加的 `Focusable="False"` / `IsTabStop="False"` / `FocusVisualStyle="{x:Null}"`
  可以整组删掉，键盘方向键翻页随之恢复。
- 冒烟自检新增 1 项共 170 项——用一条带 `FocusVisualStyle` setter 的对抗样式证明本地值压得住、聚焦后
  adorner 为 0、只有真按键之后按钮上方才多出环的落墨；七个目标框架逐个运行全绿，中英手册结构 1:1 校验通过。

### 1.0.7

- 修掉一个真渲染缺陷：`TextSelector` 与 `DisplayMemberPath` 同时设置时行里一片空白。WPF 一设 `DisplayMemberPath`，
  就把框架内部的模板选择器**局部**挂到每个生成的容器上，且 `ContentControl.ContentTemplateSelector` 与附加的
  `ContentPresenter.ContentTemplateSelector` 两处都挂；库把 `Content` 覆盖成委托返回的字符串后，那个模板仍拿路径
  去绑字符串——文字明明在 `Content` 里，屏幕上什么都没有。
- 库现在只摘这个内部选择器（按「框架程序集 + 类型名含 `DisplayMember`」判定），宿主自己给的
  `ItemTemplateSelector` 原样保留；撤掉委托时重跑容器准备流程，`DisplayMemberPath` 的渲染自动接回。
  覆盖共用同一条取字路径的整个列表族：`FluentListBox` / `FluentComboBox` / `FluentButtonGroup` /
  `FluentCheckComboBox` / `FluentDropDownList`。
- Gallery 控件总览补上此前欠的两个演示：**取字委托**卡让同一批数据同时带 `DisplayMemberPath` 与委托，
  现场开关看谁盖住谁；**多列视图**卡演示 `FluentListView.DetailsView` + `Columns` + `SubItemSelector`，
  可摘掉自动视图退回单列，也可加一列看列宽重新均分。
- 冒烟自检新增 1 项共 169 项——断言取的是容器里真正渲染出的文字，不只是 `Content`；七个目标框架逐个运行全绿，
  中英手册结构 1:1 校验通过。

### 1.0.6

- `FluentToast` 支持**锚定到应用窗口**：新增枚举 `ToastAnchor`（`WorkArea` / `OwnerWindow`）、数据类属性
  `Owner` / `Anchor` / `OwnerTopInset`，静态 `Show` 把 `owner` 做成可选尾参
  （`Show(title, message, severity, duration, owner)`，`Show(t, m, severity, owner: w)` 这类具名写法直接可用）。
  1.0.5 的四参重载为二进制兼容原样保留（标了 `[EditorBrowsable(Never)]`），按旧签名编译过的程序集无需重编。
- 锚定模式下通知按 owner 的右上角排布，并随它移动 / 缩放 / 最大化 / 还原 / 跨屏实时重排；同一窗口的多条
  自上而下堆 12 DIP，不同窗口各成一叠互不影响。`Window.Owner` 建立从属关系，`Topmost` 摘掉——
  从属关系已保证压在 owner 之上，置顶反而会盖住无关应用。owner 最小化时通知随之隐藏，恢复后回到原位。
- 排布全程只用 DIP 窗口坐标，不做 `PointToScreen` 换算；唯一例外是最大化——WPF 报的窗口矩形含越出工作区的
  那圈外框，改用 DWM 实际绘制的外框（`DWMWA_EXTENDED_FRAME_BOUNDS`）换算，通知才贴得到真正的屏幕边。
  owner 是延伸标题栏的 `FluentWindow` 时整叠自动下移 `TitleBarHeight`（默认 48 DIP）让开标题栏，
  `OwnerTopInset` 给显式值可覆盖。
- 跟随订阅按窗口引用计数共用一组，最后一条通知收起时对称退订，不留事件泄漏；owner 关闭即收起它名下整叠。
- 不传 owner（或 `Anchor = WorkArea`）时行为与 1.0.5 完全一致：屏幕工作区角 + 全局置顶。
- 冒烟自检新增 4 项共 168 项，七个目标框架逐个运行全绿；中英手册结构 1:1 校验通过。

### 1.0.5

- `FluentMaskedTextBox` 补齐蓝本的掩码语法：`#` 是可空数字位、`{n}` 重复上一个原子、`|` 转义其余字符、
  `<` / `>` 的大小写切换连字面量一起转；新增开关 `SkipLiterals` / `InsertKeyMode`（新枚举 `MaskInsertKeyMode`）/
  `ResetOnPrompt` / `ResetOnSpace` / `AllowPromptAsInput` / `RejectInputOnFirstFailure` / `CutCopyMaskFormat` /
  `ValidatingType` / `Culture`，事件 `MaskChanged` / `TypeValidationCompleted`。
- 掩码有三处默认值有意变了：`BeepOnError` 由 true 改 false、新增的 `RejectInputOnFirstFailure` 默认 true、
  `InsertKeyMode` 默认 Insert（打满后再插入是右移而不是拒收）。
- `FluentRichTextBox` 新增 `DetectUrls` 与 `LinkClicked`：网址识别成真正的 `Hyperlink`
  （下划线 + 强调色 + 手型光标），`Text` 的纯文本口径一字不动。
- 取词表由 12 键扩到 26 键：消息框按钮、内容对话框关闭键、加载提示、穿梭框两侧标题、开关开 / 关、
  搜索框与日期选取占位都随宿主 UI 文化定词——**1.0.4 那条「消息框按钮标题有意不进表」自此作废**。
  `FluentMessageBox.ButtonContent` 委托收到的仍一律是英文原词，不受文化影响。
- 蓝本四个 WinForms 专属类型（`FluentColorTable` / `FluentToolStripRenderer` / `FluentStepCollection` /
  `FluentControlBase` 与 `FluentVisualState`）的不移植理由与 WPF 等价写法写进手册对应章节。
- 冒烟自检新增 6 项共 164 项，七个目标框架逐个运行全绿；中英手册结构 1:1 校验通过。

### 1.0.4

- 库内界面文案不再写死中文：新增 `WpfUi.Common.Markup.UiText` 取词表与 `{ui:UiText 键名}` 标记扩展，
  按 `CultureInfo.CurrentUICulture` 的语系定词——`zh` 取简体中文，其余一律英文。
  库不分发卫星程序集，也不提供强制语言的入口。
- 覆盖 13 处可见文案：`FluentCalendarWithClock` 的 `ConfirmText` / `CancelText` 默认值、
  `FluentTabView.AddTab` 没给标题时的兜底页签名，以及轮播、导航视图、属性面板、页签四组模板里的
  按钮文字与 `ToolTip`（上一页 / 下一页 / 返回 / 收起导航栏 / 按分类分组 / 新建页签 等）。
- 定词时机已写进手册：依赖属性的默认值在类型初始化（进程内首次使用该控件）时定词，
  库自带模板里的文案在该模板首次加载时定词，两者都不随运行期改文化刷新——
  所以宿主要在**创建任何控件之前**设好文化，常规写法是放进 `App` 的构造函数。
- `FluentMessageBox` 的按钮标题（`OK` / `Cancel` / `Yes` / `No` / `Retry` / `Abort` / `Ignore`）
  有意不进这张表，与蓝本同字面。
- 手册新增「界面文案取词」一节（中英同步），冒烟自检新增 2 项共 158 项，七个目标框架逐个运行全绿。

### 1.0.3

- `FluentNavigationView` 切到 `LeftCompact` / `LeftMinimal` 时把 `IsPaneOpen` 落回 false：
  这两档的设计意图就是「默认收起」，而 `IsPaneOpen` 默认为真且几何只看它，
  原先 Minimal 出厂即浮层 + 遮罩压住内容、Compact 直接退化成 `Left` 的全宽常驻栏。
  改写是单向的：切回 `Left` / `Top` 不会反向置 true，调用方手动收起的选择不会被覆盖。
- 修掉 `LeftMinimal` 收起后浮层再也唤不出来：原先收起把导航栏宽度算成 0，
  而汉堡按钮就住在带 `ClipToBounds` 的 `PART_Pane` 里，按钮连同导航项一起被裁掉
  （旧版出厂展开所以没暴露）。现在收起态保留一条 `CompactPaneWidth` 宽的「汉堡专列」，
  新增只读属性 `IsPaneToggleOnly` 供模板折叠项列表；`ContentInset` 在 Minimal 下恒为该宽度，
  展开与收起之间内容位置不再跳动。
- 文案纠偏（行为未变）：`FluentProgressRing.IsActive=false` 停转后仍按 `Width` / `Height` 占位，
  这与蓝本一致（蓝本停转只跳过绘制、不改尺寸），但源码注释、设计器 `Description`
  与手册原先都写成了「整块隐藏 / 不再占布局空间」，现已按事实改写。
- `FluentCodeBlock.CopySourceToClipboard` 不再因为剪贴板被别的进程占着就抛
  `COMException：OpenClipboard 失败`（0x800401D0，`CLIPBRD_E_CANT_OPEN`）：按 40 毫秒退避重试 5 次，
  始终打不开就静默放弃。用户点一下复制不该把宿主应用炸掉。
- 冒烟自检新增导航模式切换一项，共 156 项，七个目标框架逐个运行全绿。

### 1.0.2

- 目标框架从四个扩到七个：新增 `net472` / `net9.0-windows` / `net11.0-windows`。
  `net472` 单列一份资产，让 4.7.2 及以上的 .NET Framework 宿主取到 DPI 感知的 `FormattedText` 重载
  （`net46` 那份仍走无 `pixelsPerDip` 的构造，4.6.x 宿主不会加载到用不了的资产）。
- 修正 .NET Framework 上「系统版本被应用清单压低」导致整窗效果退回经典外观：
  内部版本号原先读 `Environment.OSVersion`，该值在 .NET Framework 上走 `GetVersionEx`，
  受宿主清单 `supportedOS` 兼容性声明限制——没声明 Win10/11 的程序永远读到 6.2.9200，
  于是 Mica / Tabbed 背景、DWM 圆角、深色标题栏被误判为「系统不支持」而静默回退纯色。
  改走不经垫片的 `ntdll!RtlGetVersion`（取不到才回落 `Environment.OSVersion`）并按进程缓存，
  宿主不再需要为此加清单声明。
- `ControlsDictionary` 改用相对组件 Uri：原先的 `pack://application:,,,/…` 绝对 Uri 写在静态初始值里，
  带 `beforefieldinit` 语义，可能被 CLR 提前到 WPF 注册 `pack` 协议之前执行，
  抛 `UriFormatException：指定的端口无效` 并把该类型永久打成 `TypeInitializationException`。
- 冒烟自检在七个目标框架上逐个运行，均为 155 项通过。

### 1.0.1

- 手册补齐英文镜像：`docs/en/` 全部 12 篇 + `README.en.md`，中英双向跳转，随包分发
  （1.0.0 的包内只有中文，英文版从本版本起才对 NuGet 使用者可见）。
- 新增 `FluentPictureBox`（圆角裁剪 + 主题描边的图片）与 `FluentStatusBar`
  （任意元素底栏，与既有的 `FluentStatusStrip` 并列，按蓝本分工）。
- 修正 4 处手册与实现不符：`ControlAppearance` 成员表多写了不存在的 `Default`、
  `LeftMinimal` 导航模式的 `IsPaneOpen` 默认为真、`FluentProgressRing` 停用后仍占位、
  功能区 `SelectTab` 的作用范围。
- 按蓝本补齐成员级 API：开关族（`FluentToggleButton` / `FluentCheckBox` / `FluentRadioButton` / `FluentToggleSwitch`）的
  `CheckedChanged` 与三态 `CheckStateChanged`、`FluentTabControl.AddTab(text, content)` 与 `FluentTabItem(text, content)`、
  `FluentTreeView.SelectedNode` / `SelectedNodeChanged` / `SelectNode`（可写，赋值会展开祖先链）。
- 修正 `FluentProgressButton` 的非正总量：从回落到 100 改为按蓝本回落到 1，手册同步更新。
- 数据源口径收口到一处：新增内部 `FluentListBinding`，`DataSource` / `DataMember` 一律按蓝本语义展平
  （普通集合、`IListSource`、反射取 `DataTable` / `DataSet` 的 `Tables[name].DefaultView`——本库不引 `System.Data`），
  取字先按 CLR 属性反射、失败再走 `TypeDescriptor`，因此 `DataRowView` 的动态列也能取到值。
  `FluentListBox` / `FluentComboBox` / `FluentCheckComboBox` / `FluentButtonGroup` / `FluentGridView` / `FluentDropDownList` 共用这一套。
- 再补一批蓝本成员别名，让蓝本代码能原样平移：`FluentComboBox` 的 `DroppedDown` / `SelectedText` / `OpenDropDown()` / `CloseDropDown()`、
  `FluentListBox` 的 `SelectedIndices` / `MultiSelect`、`FluentTreeView` 的 `RootNodes` / `Rebuild()`、
  `FluentTabControl.TabPages`、`FluentTabView` 的 `Pages` / `AddPage()` / `SelectedPage`、`FluentTagContainer.Tags`、
  `FluentMaskedTextBox.ValidateText()`、`FluentRichTextBox` 的 `Select()` / `Clear()` / `SelectionStart` / `SelectionLength` / `SelectedRtf`、
  `FluentAutoSuggestBox.Items`、`FluentScrollViewer.ScrollOffset`、`FluentWindow.BackdropType`、`FluentTransfer.Items`、
  `FluentPinBox.Text` / `FluentTag.Text` / `FluentShield.Text` / `FluentCheckBox.ThreeState`。
- 补齐蓝本的逐条取字入口：`FluentListBox` / `FluentComboBox` 的 `TextSelector`（下拉框的选择框与下拉行同一口径），
  以及 `FluentListView` 的 `DetailsView` / `Columns` / `SubItemSelector` 便捷多列（只给列标题与取字委托，内部自动生成 `GridView`，
  列宽按蓝本 `ColumnWidths()` 均分可视宽度、随控件改尺寸重算）。
- 反射比对蓝本的成员缺口收敛到 16 个类，且全是 WinForms 专属管道（`GetPreferredSize` / `SizeToContent` / `AutoSize` /
  `CheckState` 枚举 / `System.Drawing.Image` / `ContentPanel` / 卡片配色 / `MenuItems` 与 `FooterMenuItems` /
  MaskedTextBox 透传项 / RichTextBox 附加项 / `TaskbarProgress.Form` 等），逐条记在手册各章的差异说明里。
  蓝本的 `FluentToolTip` 属**刻意不移植**：外观已由隐式 `ToolTip` 样式统一提供，三段延迟在 WPF 是宿主元素上的
  `ToolTipService` 附加属性，子类读不到也不该由样式代设，详见「菜单与功能区」一章。
- 滚动条换肤补漏：`Themes/Controls/FluentScroll.xaml` 的两份模板把 `TargetType` 放开到基类 `ScrollBar` 并注册了原生滚动条的隐式样式，
  多行 `FluentTextBox`、原生 `ListBox` / `DataGrid` 模板内部的滚动条从此也是同款细条，不再退回 Win32 经典箭头条
  （此前只能在宿主自己的 `Resources` 里局部覆盖）。
- 冒烟自检扩到 155 项。

### 1.0.0

- 首个正式版：按 WinformUi 蓝本逐控件对齐，覆盖按钮 / 输入 / 日期时间颜色 / 集合数据 /
  导航容器 / 进度反馈 / 对话框弹出 / 菜单功能区 / 小组件展示 / 窗口十类共 116 个公开控件类型。
- 主题系统（浅 / 深 / 跟随系统 + 自定义强调色 + 局部作用域换肤）、内嵌 Fluent System Icons 字体
  与生成的 `SymbolRegular` / `SymbolFilled` 枚举、`FluentWindow` 的 Mica / Acrylic / Tabbed 背景与
  DWM 圆角、属性网格与工具箱的设计器体验。
- 四个目标框架：`net46` / `net6.0-windows` / `net8.0-windows` / `net10.0-windows`。

## 使用建议

- **DPI**：WPF 默认按系统 DPI 缩放，`PerMonitorV2` 需要自己在应用清单与 `app.config` 里声明，
  可直接抄 [samples/WpfUi.Common.Gallery/app.manifest](samples/WpfUi.Common.Gallery/app.manifest)。
  本库度量都是 DIP，矢量绘制天然清晰，高 DPI 下不会出现位图拉伸。
- **接入顺序**：`App.xaml` 必须先合并 `ThemesDictionary` 与 `ControlsDictionary`，否则控件拿不到
  隐式样式，呈现为「裸」的原生外观；想按元素作用域换肤就用 `ApplicationThemeManager.Apply(element)`。
- **设计器**：控件都标注了 `ToolboxItem` / `Category` / `Description` / 默认属性与事件说明，
  可拖进 VS 工具箱；集合类属性提供集合编辑器智能标记，属性窗口按 `Fluent UI` / `Behavior` / `Data` 分类。
- **混用原生控件**：原生 WPF 控件放进 `FluentWindow` 不会自动换肤（主题令牌只作用在本库样式上），
  需要一致观感时换用同名本库控件，或自行把令牌 `DynamicResource` 引过去。
- **自绘控件**：需要跟随主题时按 [主题系统](#主题系统) 末尾的写法接入，取色一律走调色板而不是硬编码。
- **对话框与托盘**：`FluentMessageBox` / `FluentContentDialog` 走 WPF 的窗口 / 浮层模型，
  `FluentNotifyIcon` 自己管理 Shell 图标生命周期，务必在退出前 `Dispose`（`using` 或 `Window.Closed`）。
- **`net46` 限制**：只剩文字度量一项——`net46` 资产用不带 `pixelsPerDip` 的 `FormattedText` 构造，
  宿主是 4.7.2 及以上时会取到 `net472` 资产，此项自动消失。窗口效果（Mica / Acrylic / Tabbed、圆角、
  深色标题栏）只看操作系统版本，与目标框架无关：1.0.2 起 .NET Framework 宿主无需为它声明 `supportedOS`，
  系统 API 缺失时按纯色回退且不抛异常。

## 许可

MIT，见 [LICENSE](LICENSE)。内嵌字体与参考实现的来源与授权见
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
