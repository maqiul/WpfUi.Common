# 控件 · 导航

> Language: [English](en/controls-navigation.md) | 简体中文 <!--lang-->

本章覆盖 WpfUi.Common 的导航类控件：`FluentNavigationView`（含 `NavigationViewItem`、`NavigationViewItemHeader`、`NavigationViewItemSeparator`）、`FluentTabControl`（含 `FluentTabItem`）、`FluentTabView`（含 `FluentTabViewItem`）、`FluentBreadcrumbBar`（含 `FluentBreadcrumbItem`）、`FluentPage`、`FluentFrame`。全部位于命名空间 `WpfUi.Common.Controls`，XAML 前缀统一为 `xmlns:ui="http://schemas.wpfui-common/2026/xaml"`（该映射声明在 `src\WpfUi.Common\Properties\AssemblyInfo.cs`）。下文 XAML 片段都假定宿主窗体或页面根元素已声明这一前缀；`demo:` 前缀指演示工程的 clr-namespace，实际使用时换成你自己的页型命名空间。

源码位置：

| 内容 | 文件 |
| --- | --- |
| 导航视图与导航项 | `src\WpfUi.Common\Controls\Navigation\FluentNavigationView.cs` |
| 页面基类与导航帧 | `src\WpfUi.Common\Controls\Navigation\FluentPage.cs` |
| 选项卡容器与页签 | `src\WpfUi.Common\Controls\Navigation\FluentTabControl.cs` |
| 浏览器式选项卡 | `src\WpfUi.Common\Controls\Navigation\FluentTabView.cs` |
| 面包屑 | `src\WpfUi.Common\Controls\Navigation\FluentBreadcrumbBar.cs` |
| 导航样式（度量、模板） | `src\WpfUi.Common\Themes\Controls\FluentNavigation.xaml` |
| 选项卡样式 | `src\WpfUi.Common\Themes\Controls\FluentTab.xaml` |
| 面包屑样式 | `src\WpfUi.Common\Themes\Controls\FluentMisc.xaml` |

与蓝本（WinformUi）的结构差异先说明清楚：蓝本的 `FluentNavigationView` 用 `MenuItems`/`FooterMenuItems` 两个 `List<NavigationViewItem>` 自绘菜单；WPF 版改名 `Items`/`FooterItems`，且导航项本身是 `ContentControl`，可以直接写在 XAML 里。蓝本的 `FluentTabPage` 在 WPF 版不存在——页签就是 `FluentTabItem`/`FluentTabViewItem`，内容走 `ContentControl.Content`。页签集合则保留了蓝本的命名：`FluentTabControl.TabPages` 与 `FluentTabView.Pages` 都是 `Items` 本身的别名。

## FluentNavigationView

导航栏 + 内嵌 `FluentFrame` 的组合控件：点选导航项即按该项的 `TargetPageType` 换页，支持左侧展开/收起、左侧浮层与顶部横排四种摆放方式。

`FluentNavigationView` 继承 `Control`，标记了 `[ContentProperty("Items")]` 与 `[DefaultProperty("Items")]`，因此 XAML 里把导航项直接写成子元素即可，无需显式 `<ui:FluentNavigationView.Items>`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | ObservableCollection&lt;NavigationViewItemBase&gt; | 空集合（DP 元数据为 null，构造时创建） | 只读依赖属性（`ItemsPropertyKey`）。导航栏主体项，可混入 `NavigationViewItemHeader`/`NavigationViewItemSeparator` 分组。集合变化会自动重挂到模板的 `PART_ItemsHost` 并触发收养预选项逻辑。 |
| FooterItems | ObservableCollection&lt;NavigationViewItemBase&gt; | 空集合（同上） | 只读依赖属性（`FooterItemsPropertyKey`）。钉在导航栏底部的项，常放"设置"。`Top` 模式下模板把 `PART_FooterItemsHost` 折叠，底部项不显示。 |
| ItemsSource | IEnumerable | null | 数据源形式。赋值会先 `Items.Clear()`，再按顺序把其中**属于 `NavigationViewItemBase` 的元素**加入 `Items`，其他类型的元素被忽略（无模板化、无自动生成容器）。 |
| PaneDisplayMode | NavigationPaneDisplayMode | Left | 导航栏摆放方式，取值行为差异见下文专节。变化时重算几何；切到 `LeftCompact`/`LeftMinimal` 还会把 `IsPaneOpen` 置回 false。 |
| PaneWidth | double | 220 | 展开态导航栏宽度（DIP）。 |
| CompactPaneWidth | double | 48 | 收起态（仅图标）导航栏宽度（DIP）。 |
| IsPaneOpen | bool | true | 导航栏是否展开。注册为 `BindsTwoWayByDefault`，模板里的汉堡按钮（`PART_PaneToggle`）点击即取反它；`LeftMinimal` 展开时是浮层。赋 `PaneDisplayMode` 为 `LeftCompact`/`LeftMinimal` 时会被改成 false（反向不会自动置 true）。 |
| IsBackButtonVisible | bool | true | 是否显示返回按钮。为 false 时模板把 `PART_BackButton` 折叠。 |
| PaneBackground | Brush | null（样式里设为 Transparent） | 导航栏底色。`LeftMinimal` 展开成浮层时模板强制改用 `AcrylicBackgroundFillDefaultBrush` 并加右描边，否则透明底色会让页面文字从导航栏后面透出来。 |
| SelectedItem | NavigationViewItem | null | 只读依赖属性 + 公开 setter。读取当前选中项；赋值等价于 `SelectItem(value, true)`，即同时导航。标了 `[Browsable(false)]`。 |
| Frame | FluentFrame | 模板应用前为 null | 内嵌的导航帧（`PART_Frame`）。需要直接控制导航、设 `CacheSize`/`PageFactory`、订阅 `Navigated` 时用它。 |
| PaneVisualWidth | double | 220 | 只读依赖属性。导航栏此刻占据的宽度：`Top` 模式恒为 0，其余（含 `LeftMinimal` 收起后的汉堡列）为 `PaneWidth` 或 `CompactPaneWidth`。供模板绑定 `PART_Pane.Width`。 |
| ContentInset | Thickness | 220,0,0,0 | 只读依赖属性。内容区为让开导航栏所需的边距，模板用它给内容列定位；`Top` 模式为 `0,48,0,0`，`LeftMinimal` 无论展开收起恒为 `48,0,0,0`（浮层盖内容，不推挤）。 |
| IsPaneCompact | bool | false | 只读依赖属性。导航栏是否处于仅图标的收起态；导航项样式据此隐藏文字、分区标题整行让位。 |
| IsPaneOverlay | bool | false | 只读依赖属性。导航栏此刻是否以浮层方式盖在内容之上（仅 `LeftMinimal` 为 true）。 |
| IsPaneToggleOnly | bool | false | 只读依赖属性。导航栏是否只剩汉堡那一列（`LeftMinimal` 且未展开时为 true），模板据此折叠 `PaneScroll`、只留 `PART_PaneToggle`。 |
| CanGoBack | bool | false | 只读依赖属性。内嵌帧是否有可后退的历史；模板据此把返回按钮置为不可用。 |
| TopPaneHeight | const double | 48 | 顶栏模式下导航栏高度的公开常量（`FluentNavigationView.TopPaneHeight`）。 |

继承自 `Control` 的公开属性照常可用；样式预设 `Background="Transparent"`、`Focusable="False"`、`SnapsToDevicePixels="True"`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectionChanged | `event EventHandler`（参数为 `EventArgs.Empty`） | 选中项变化后触发：点击/回车空格选中导航项、设 `SelectedItem`、调 `SelectItem`、`GoBack`/`GoForward` 后的高亮回同步、`SelectItemByPageType` 只切高亮时都会触发。事件参数不带被选项，处理程序里读 `SelectedItem`；项被点击但目标页相同（`SelectItem` 内部因"与当前选中项相同"直接返回）时**不触发**。 |

本类**没有** WinUI 的 `ItemInvoked`，也没有 `NavigationViewNavigationEventArgs`/`SelectionMode`/`Header` 之类成员；导航拦截请改用 `Frame.Navigated`（见 `FluentFrame` 一节，同样不可取消）。

公开方法：

| 方法 | 说明 |
| --- | --- |
| void SelectItem(NavigationViewItemBase item, bool navigate) | 选中某项。传入 `NavigationViewItemHeader`/`Separator`（非 `NavigationViewItem`）、与当前 `SelectedItem` 相同、或该项 `IsEnabled == false` 时无任何副作用。`navigate` 为 true 且该项设了 `TargetPageType` 且帧已就位时，执行 `Frame.Navigate(TargetPageType, item.Tag)`。最后触发 `SelectionChanged`。 |
| void GoBack() / void GoForward() | 让内嵌帧前后退一步，并把高亮同步到落点页对应的导航项（按"页型 + 参数"回查）。帧为 null 时无操作。 |
| FrameworkElement Navigate(Type pageType, object parameter) | 直接导航到某页；若存在指向该页型的导航项则顺带选中它（不因此再导航）。返回页面实例，帧未就位时返回 null。 |
| void SelectItemByPageType(Type pageType) | 只把高亮切到指向 `pageType` 的项，不触发导航。等价于 `SelectItemByPageType(pageType, null)`。 |
| void SelectItemByPageType(Type pageType, object parameter) | 按页型 + 参数选高亮项：先匹配 `TargetPageType == pageType && Tag.Equals(parameter)`；找不到带该参数的项时，仅在 `parameter == null` 才退回到"第一个同类型项"。查找顺序为主 `Items` 后 `FooterItems`；命中且与当前不同才切高亮并触发 `SelectionChanged`。 |
| override void OnApplyTemplate() | 挂接汉堡/返回/遮罩与帧的 `Navigated`；XAML 里预先选中（`IsSelected="True"`）且帧还没有当前页时，此处补一次导航，保证首屏不是空白内容区。 |

模板部件（重定义模板时需保留这些名字）：`PART_Pane`(FrameworkElement)、`PART_ItemsHost`(ItemsControl)、`PART_FooterItemsHost`(ItemsControl)、`PART_Frame`(FluentFrame)、`PART_PaneToggle`(ButtonBase)、`PART_BackButton`(ButtonBase)、`PART_Scrim`(UIElement)，另外模板里还查找 `PART_FooterDivider`(FrameworkElement)——底部项为空或 `Top` 模式时那条线会被折叠，否则会凭空悬在导航栏中间。

### PaneDisplayMode 各取值的行为差异

四个成员：`Left`、`LeftCompact`、`LeftMinimal`、`Top`（枚举 `NavigationPaneDisplayMode`）。几何推导集中在 `UpdateMetrics()`，它看三件事：`PaneDisplayMode` 是否为 `Top`、是否为 `LeftMinimal`、`IsPaneOpen` 是否为 false。改 `PaneDisplayMode` 时先走 `OnPaneDisplayModeChanged`：落到 `LeftCompact`/`LeftMinimal` 会把 `IsPaneOpen` 写成 false（这两档的设计意图就是"默认收起"，否则 `IsPaneOpen` 的默认 true 会让 Minimal 出厂即浮层盖住内容、Compact 退化成 `Left` 的全宽常驻栏），随后再调 `UpdateMetrics()`。改回 `Left`/`Top` 不会反向置 true——收起还是展开由调用方决定。

| 取值 | IsPaneCompact | PaneVisualWidth | ContentInset | 是否浮层 | 视觉与交互 |
| --- | --- | --- | --- | --- | --- |
| Left | 收起（`IsPaneOpen=false`）时为 true | 展开 `PaneWidth`；收起 `CompactPaneWidth` | 左侧同宽，其余 0 | 否（顶开内容） | 标准左栏。汉堡按钮可用；收起态只留 16×16 图标、项文字隐藏、分区标题整行让位（高 0）、分隔线降到 12。 |
| LeftCompact | 同上 | 同上 | 同上 | 否 | 赋值该模式即把 `IsPaneOpen` 写成 false，所以出厂就是 48 宽的图标条；此后仍可展开，展开时把内容顶过去。除此之外代码路径与 `Left` 一致——枚举值本身不改变收起/展开的宽度算法。 |
| LeftMinimal | 收起时为 true | 收起 `CompactPaneWidth`（汉堡专列）；展开 `PaneWidth` | 恒为 `CompactPaneWidth,0,0,0`（展开的浮层不推挤内容） | 恒为 true（`IsPaneOverlay=true`） | 窄窗模式。赋值该模式把 `IsPaneOpen` 写成 false，出厂收成一条只有汉堡的窄列（`IsPaneToggleOnly=true`，模板折叠 `PaneScroll`）；宽度不能压到 0，否则汉堡连同导航项一起被 `PART_Pane` 裁掉，浮层再也唤不出来。点汉堡展开成 `PaneWidth` 浮层盖在内容之上，并显示 `PART_Scrim` 遮罩（`SmokeFillDefault`）；点遮罩把 `IsPaneOpen` 置回 false。 |
| Top | 恒为 false | 恒为 0 | `0, TopPaneHeight(48), 0, 0` | 否 | 顶部横向一行：`PART_Pane` 高 48、横向铺满，`PART_PaneToggle` 与 `PART_FooterItemsHost` 折叠，底部描边线折叠；项面板换成横向 `StackPanel`、横向滚动条自动、纵向关闭。项高 40、最小宽 72，选中指示条从左侧 3×16 变成底边居中的 16×3；分区标题高 0（不占位），分隔线变成 1×16 的竖线。 |

要点：

- 模式切换对 `IsPaneOpen` 是**单向**的：进 `LeftCompact`/`LeftMinimal` 强制收起，回 `Left`/`Top` 保持你当前的展开状态。因此想让 `LeftMinimal` 出厂就展开需要两行——先设模式、后置 `IsPaneOpen`。XAML 里属性按书写顺序赋值，把 `IsPaneOpen="True"` 写在 `PaneDisplayMode="LeftMinimal"` 之前会被覆盖。
- `IsPaneOverlay` 只在 `LeftMinimal` 下为 true，"顶开内容 / 盖住内容"由它驱动：`Left` 与 `LeftCompact` 的导航栏始终占布局，`LeftMinimal` 展开的那一层是浮层。但 Minimal 并非零占位——`ContentInset` 始终保留 `CompactPaneWidth`，那是汉堡专列的位置。
- `IsPaneToggleOnly` 只在 `LeftMinimal` 且未展开时为 true，模板用它折叠 `PaneScroll`（连同其中的 `PART_ItemsHost`、`PART_FooterItemsHost`、`PART_FooterDivider`），只留 `PART_PaneToggle`。想自己复刻这套视觉，绑这个只读属性即可。
- `Top` 模式下 `IsPaneOpen` 仍然可读写，但不再影响宽度与边距（`UpdateMetrics` 提前返回），收起态样式也不会触发（`IsPaneCompact` 为 false）。
- 选中项与内容联动只有一条链路：`SelectItem` → `Frame.Navigate(TargetPageType, Tag)` → 帧的 `Navigated` → `UpdateBackState()` 刷新 `CanGoBack`。反向同步（页面自己调 `Frame.Navigate` 换页）不会自动改高亮，只有 `GoBack`/`GoForward`/`Navigate`/`SelectItemByPageType` 这四条公开路径会同步高亮。

### NavigationViewItem / Header / Separator

三者共同基类 `NavigationViewItemBase`（抽象，继承 `ContentControl`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Icon | 依赖属性类型 `object`，CLR 读写 `IconElement` | null | 项图标。经 `IconElement.CoerceIcon` 归一：可直接写 `SymbolRegular`/`SymbolFilled` 枚举值、符号名字符串（`Icon="Home24"`）、`ImageSource` 或现成的 `IconElement`；`SymbolRegular.Empty` 归一为 null（不显示）。 |
| TargetPageType | Type | null | 点击后导航到的页面类型；为 null 时只切换选中、不换页。 |
| Content | object（继承 `ContentControl.Content`） | null | 项文字（放任意可视内容亦可）。 |
| Tag | object（继承 `FrameworkElement.Tag`） | null | 作为导航参数传给 `Frame.Navigate(TargetPageType, Tag)`，也是 `SelectItemByPageType(pageType, parameter)` 的匹配依据。 |

`NavigationViewItem`（可选中项，`Focusable` 被覆写为 true）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsSelected | bool | false | 是否当前选中项，通常由宿主视图维护；XAML 里写 `IsSelected="True"` 会被视图在模板就位后"收养"并导航到该项。置为 true 时样式显示左侧 3×16 强调色指示条。 |

交互：左键抬起、`Enter`、`Space` 都会调用宿主视图的 `SelectItem(this, true)` 并把事件标记为已处理。构造函数：`NavigationViewItem()` 与 `NavigationViewItem(string content, IconElement icon, Type targetPageType)`。

`NavigationViewItemHeader`（分区标题，构造 `()` 与 `(string text)`）：不可选中、不可点、不进选中集合，`IsSelected`/`TargetPageType` 对它没有意义。样式预设高 34、`SemiBold`、`IsTabStop=False`，文字左边距 40（图标位 12）。收起态高 0、图标与文字都折叠；`Top` 模式高 0。

`NavigationViewItemSeparator`（分隔线，构造 `()`）：不可选中。样式高 16、线粗 1、左右各缩进 12；收起态高 12；`Top` 模式高 24 且线转为竖线 1×16、左右缩进 8。

### 示例

XAML（对应 Gallery 主窗体的真实用法）：

```xml
<ui:FluentNavigationView x:Name="NavDemo" PaneWidth="190" PaneDisplayMode="Left">
    <ui:NavigationViewItemHeader Content="浏览" />
    <ui:NavigationViewItem Content="开始"
                           Icon="Home24"
                           IsSelected="True"
                           TargetPageType="{x:Type demo:NavHomeDemoPage}" />
    <ui:NavigationViewItem Content="组件"
                           Icon="AppsList24"
                           TargetPageType="{x:Type demo:NavComponentsDemoPage}" />
    <ui:NavigationViewItemSeparator />
    <ui:NavigationViewItemHeader Content="详情（同类型不同参数）" />
    <ui:NavigationViewItem Content="详情 A" Icon="DocumentBulletList24" Tag="A"
                           TargetPageType="{x:Type demo:NavDetailDemoPage}" />
    <ui:NavigationViewItem Content="详情 B" Icon="DocumentBulletList24" Tag="B"
                           TargetPageType="{x:Type demo:NavDetailDemoPage}" />
    <ui:FluentNavigationView.FooterItems>
        <ui:NavigationViewItem Content="设置" Icon="Settings24"
                               TargetPageType="{x:Type demo:NavSettingsDemoPage}" />
    </ui:FluentNavigationView.FooterItems>
</ui:FluentNavigationView>
```

代码端切模式、控展开、读选中态：

```csharp
using System;
using WpfUi.Common.Controls;

private void OnNavModeChanged(object sender, SelectionChangedEventArgs e)
{
    ComboBox box = (ComboBox)sender;
    this.NavDemo.PaneDisplayMode = (NavigationPaneDisplayMode)
        Enum.Parse(typeof(NavigationPaneDisplayMode), (string)box.SelectedItem);
}

private void HookNavigation()
{
    this.NavDemo.IsPaneOpen = false;          // Left 下收成 48 宽图标条；LeftCompact/LeftMinimal 在赋模式时已经自动收起
    this.NavDemo.SelectionChanged += delegate
    {
        NavigationViewItem current = this.NavDemo.SelectedItem;
        Type pageType = this.NavDemo.Frame == null ? null : this.NavDemo.Frame.CurrentPageType;
        Console.WriteLine(current.Content + " -> " + pageType.Name);
    };

    // 绕过点击直接导航，同时把高亮落到对应项
    this.NavDemo.Navigate(typeof(NavDetailDemoPage), "A-1002");

    if (this.NavDemo.CanGoBack)
    {
        this.NavDemo.GoBack();
    }
}
```

### 备注

- 度量与蓝本对齐：项高 36（外边距上下各 1，实际行占 38）、汉堡/返回按钮 40×40、图标 16 落在 x+12、文字落在 x+40、选中项指示条 3×16 强调色、展开宽 220、收起宽 48、顶栏高 48。
- 主项与底部项共用同一套选中态，同一时刻只有一个 `SelectedItem`。
- `ItemsSource` 不会替你造项：集合里必须已经是 `NavigationViewItem` 实例。
- 页面类型必须是无参可构造的 `FrameworkElement` 派生类，否则请先配 `Frame.PageFactory`（见 `FluentFrame`）。
- 想拿到"导航到了哪、怎么来的"，请订阅 `NavDemo.Frame.Navigated`；`SelectionChanged` 只告诉你高亮变了。

## FluentTabControl

直接继承 WPF 的 `TabControl` 的 Fluent 外观层：`Items`/`SelectedItem`/`SelectedIndex` 的数据语义原样保留，绑定与 `ContentTemplate` 照常可用，只统一表头与内容面板的画法和高度。要"可关闭/可加页/可拖动"请用 `FluentTabView`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| TabHeight | double | 36（`DefaultTabHeight`） | 单个表头高度。`AffectsMeasure`；带强制回调，小于 24 一律按 24 生效。变化时下发给每个 `FluentTabItem` 的只读属性 `StripHeight`，`ItemsSource` 变更后也会重跑一遍。 |
| DefaultTabHeight | const double | 36 | 默认表头高的公开常量。 |
| TabPages | ItemCollection | — | 页签集合，蓝本命名的别名：返回的就是 WPF 的 `Items` 本身（同一实例，不是快照），蓝本的 `tabControl.TabPages.Add(page)` 可直接写成 `tabControl.TabPages.Add(new FluentTabItem(...))`。`[Browsable(false)]`；主用法仍是原生 `Items`。 |

继承 `TabControl` 的常用公开属性都可用：`Items`、`ItemsSource`、`SelectedItem`、`SelectedIndex`、`DisplayMemberPath`、`ContentTemplate`、`TabStripPlacement`（样式对 `Top`/`Bottom` 都有触发器，把 `Bottom` 设为行序互换，页签本身不重画）、`Padding`、`Background`、`BorderBrush`。样式预设 `Background = SolidBackgroundFillTertiaryBrush`、`BorderBrush = CardStrokeDefaultBrush`、表头面板为 `TabPanel`（放不下自动换行）。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectedIndexChanged | `event EventHandler`（参数为 `EventArgs.Empty`） | 在 `OnSelectionChanged` 之后追发，命名对齐蓝本。点表头、代码设 `SelectedItem`/`SelectedIndex` 都会触发。 |
| SelectionChanged | `event SelectionChangedEventArgs`（继承自 `Selector`） | WPF 原生选中变化事件，带 `AddedItems`/`RemovedItems`。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| FluentTabItem AddTab(string text, object content) | 一次给足表头文字与页内容并追加到 `Items` 末尾，返回新建的页签。集合此前没有选中项（`SelectedIndex < 0`）时会自动置 0，让首页立刻可见——这正是 WPF `Selector` 的规则，蓝本的 `AddTab(text, content)` 同款行为。 |

### 示例

```xml
<ui:FluentTabControl x:Name="TabDemo" Height="150" TabStripPlacement="Top"
                     SelectionChanged="OnTabDemoChanged">
    <ui:FluentTabItem Header="常规" Icon="AppsList24">
        <ui:FluentLabel Margin="12" Text="选中的页签与内容面板底色连成一块。" />
    </ui:FluentTabItem>
    <ui:FluentTabItem Header="关于" Icon="DocumentBulletList24">
        <ui:FluentLabel Margin="12" Text="SelectedIndexChanged 在代码里同步到下方提示。" />
    </ui:FluentTabItem>
</ui:FluentTabControl>
```

```csharp
using System;
using System.Windows.Controls;
using WpfUi.Common.Controls;

private void BuildTabs()
{
    FluentTabControl tabs = new FluentTabControl();
    tabs.TabHeight = 40;
    tabs.SelectedIndexChanged += delegate
    {
        FluentTabItem current = tabs.SelectedItem as FluentTabItem;
        Console.WriteLine("当前索引：" + tabs.SelectedIndex + "　页签：" + (current == null ? "无" : (string)current.Header));
    };
    tabs.Items.Add(new FluentTabItem { Header = "常规", Content = new TextBlock { Margin = new Thickness(12) } });
    this.Content = tabs;
}
```

### 备注

- 页签容器由 `GetContainerForItemOverride` 生成为 `FluentTabItem`，因此把任意对象放进 `Items` 也能得到带图标的 Fluent 表头。
- 加页与选中的分工：直接往 `Items`/`TabPages` 里放页签不会碰选中项（空集合加完仍是 `SelectedIndex = -1`，首页不显示），只有 `AddTab(text, content)` 会在"此前没有选中项"时把索引置 0。要蓝本那种"加完即选中"的行为就走 `AddTab`，这与蓝本一致。
- 内容面板带 1px 描边与 `ControlCornerRadius` 圆角；`Items` 为空时整个内容面板折叠；控件禁用时整体不透明度 0.6。
- 表头高只影响容器 `FluentTabItem`，若你自己换模板，请把 `Height` 绑定到 `StripHeight`。

## FluentTabItem

`FluentTabControl` 的页签（继承 `TabItem`），也是 `FluentTabView` 页签的基类。除了无参构造，另有 `FluentTabItem(string text, object content)`，一次给足表头与内容，对应蓝本的 `FluentTabPage(text, content)`。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Icon | 依赖属性类型 `object`，CLR 读写 `IconElement` | null | 表头左侧图标，写法与导航项的 `Icon` 相同（枚举 / 符号名字符串 / `ImageSource` / `IconElement`）；空则不显示。样式给的是 16×16 位、右距 8。 |
| IsClosable | bool | false | 表头是否画关闭按钮（样式里 `PART_CloseButton` 的可见性触发器）。`FluentTabView` 会按容器策略下发；显式在 XAML 写过该属性的页签不受策略影响。 |
| StripHeight | double | 36 | 只读依赖属性。当前表头行高，由所属 `FluentTabControl` 统一下发，模板用它作 `Height`。 |

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| CloseRequested | 路由事件（`RoutingStrategy.Bubble`，`RoutedEventHandler`），CLR 包装 `event RoutedEventHandler CloseRequested` | 表头内的关闭按钮被按下时冒泡；`FluentTabView` 在构造里统一 `AddHandler` 接住并决定是否真的关掉。单独用 `FluentTabControl` 时需自行处理（不会自动移除页签）。 |

受保护虚方法 `OnIsClosableValueChanged()` 在 `IsClosable` 属性变化时调用，派生类据此区分"用户赋值"与"容器策略下发"。继承 `TabItem` 的 `Header`、`Content`、`IsSelected` 等属性原样可用。

## FluentTabView

浏览器式选项卡：继承 `FluentTabControl`，加上"页签可关闭 + 表头区加号 + 按住表头拖动换序"，表头放不下时由 `TabPanel` 自动换行堆叠。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CanAddTabs | bool | true | 是否显示右上角加号（`PART_AddButton`）并允许新增。样式在 false 时折叠按钮；`AffectsMeasure`。 |
| CanReorderTabs | bool | true | 是否允许按住表头左右拖动换序。 |
| CanCloseTabs | bool | true | 页签默认关闭策略。变化时把值下发给每个**没有被用户显式设过** `IsClosable` 的 `FluentTabViewItem`；`Items` 变化后也会重跑一遍（XAML 页签是整批进集合的）。 |
| SelectedTab | FluentTabViewItem | 无选中时为 null | 普通 CLR 属性（`[Browsable(false)]`），读写都转接到 `SelectedItem`。 |
| SelectedPage | FluentTabViewItem | 无选中时为 null | 蓝本命名的别名（蓝本管页签叫 `FluentTabViewPage`），读写都转接 `SelectedTab`，两者始终是同一个页签；可写，赋 null 即清空选中。`[Browsable(false)]`；主用法仍是 `SelectedTab`/`SelectedItem`。 |
| Pages | ItemCollection | — | 页签集合，蓝本命名的别名：返回的就是 `Items` 本身，可直接枚举与增删。`[Browsable(false)]`；主用法仍是原生 `Items`。 |

继承 `TabHeight`（同样默认 36、下限 24）与 `TabControl` 的全套属性；样式预设 `Background=Transparent`、`BorderBrush=DividerStrokeDefaultBrush`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| TabAdding | `event EventHandler<TabViewTabAddingEventArgs>` | 即将新增页签时触发（点加号或调 `AddTab`）。处理程序可换掉 `args.Tab`（塞自己的页签）或置 `args.Cancel = true` 取消本次新增。派生类可覆写 `OnTabAdding`。 |
| TabClosing | `event EventHandler<TabViewTabClosingEventArgs>` | 即将关闭页签时触发（点页签上的关闭按钮或调 `CloseTab`/`CloseSelectedTab`）。置 `args.Cancel = true` 可留下页签。派生类可覆写 `OnTabClosing`。 |
| SelectedIndexChanged / SelectionChanged | 见 `FluentTabControl` | 页签增删导致的选中变化同样会触发。 |

事件参数：

| 类型 | 成员 | 说明 |
| --- | --- | --- |
| TabViewTabAddingEventArgs : CancelEventArgs | Tab（`FluentTabViewItem`，可读可改）、Page（蓝本命名的别名，与 `Tab` 同一个对象，同样可读可改）、Cancel（继承） | `AddTab(null, title)` 时 `Tab` 初值为 null，视图会自建一个并把标题设为 `title`（`title` 为 null 时用 `UiText.TabFallback(Items.Count + 1)` 按宿主 UI 文化取兜底名）。 |
| TabViewTabClosingEventArgs : CancelEventArgs | Tab（`FluentTabViewItem`，只读）、Page（蓝本命名的别名，只读，与 `Tab` 同一个对象）、Cancel（继承） | 即将关闭的页签。 |

公开方法：

| 方法 | 说明 |
| --- | --- |
| FluentTabViewItem AddTab() | 等价于点加号，即 `AddTab(null, null)`。 |
| FluentTabViewItem AddTab(FluentTabViewItem tab, string title) | 先抛 `TabAdding`；被取消返回 null。未指定页签则新建，标题取 `title`，缺省用随宿主 UI 文化取词的兜底名（中文「页签 N」/其余 "Tab N"，见 `UiText.TabFallback`）；指定了页签且 `title` 非空则改写其 `Title`。新页签若未被显式设过 `IsClosable`，套用当前 `CanCloseTabs`。加入后立刻选中，返回实际加入的页签。 |
| bool CloseTab(FluentTabViewItem tab) | 走 `TabClosing` 后从 `Items` 移除。tab 为 null、不属于本视图、或被取消时返回 false。 |
| bool CloseSelectedTab() | 关掉 `SelectedTab`。 |
| void AddPage(FluentTabViewItem page) | 蓝本的 `AddPage(page)`：等价于 `AddPage(page, null)`。 |
| void AddPage(FluentTabViewItem page, string title) | 蓝本命名的登记入口，**不抛 `TabAdding`**（`AddTab` 才会抛）：`page` 为 null 或已在 `Items` 里时不重复登记；`title` 非空改写其 `Title`，传 null 保留页签自己的。未被显式设过 `IsClosable` 时套用当前 `CanCloseTabs`。此前没有选中项时新页签会被选中（首个页自动选中的蓝本行为），已有选中项则不去抢。 |

### 示例

```xml
<ui:FluentTabView x:Name="TabViewDemo" Height="180"
                  CanAddTabs="True" CanCloseTabs="True" CanReorderTabs="True">
    <ui:FluentTabViewItem Title="首页" Icon="Home24">
        <ui:FluentLabel Margin="12" Text="按住表头左右拖动即可换序；点关闭按钮关掉该页。" />
    </ui:FluentTabViewItem>
    <ui:FluentTabViewItem Title="文档.docx" Icon="DocumentBulletList24">
        <ui:FluentLabel Margin="12" Text="标题走 Title 属性，内容仍是普通的 Content。" />
    </ui:FluentTabViewItem>
    <ui:FluentTabViewItem Title="固定页" Icon="AppsList24" IsClosable="False">
        <ui:FluentLabel Margin="12" Text="这一页显式设了 IsClosable=False，不受容器策略影响。" />
    </ui:FluentTabViewItem>
</ui:FluentTabView>
```

```csharp
using System;
using System.Collections.Generic;
using System.Windows.Threading;
using WpfUi.Common.Controls;

// 有未保存内容的页签集合，由编辑逻辑维护
private readonly List<FluentTabViewItem> _dirtyTabs = new List<FluentTabViewItem>();

private void HookTabView()
{
    this.TabViewDemo.TabClosing += delegate(object sender, TabViewTabClosingEventArgs e)
    {
        if (this._dirtyTabs.Contains(e.Tab))
        {
            e.Cancel = true;   // 有未保存内容就别关
            return;
        }

        // 关闭后集合才变，压到 Background 优先级再刷统计
        this.TabViewDemo.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdateTabViewHint));
    };

    FluentTabViewItem added = this.TabViewDemo.AddTab(null, "新文档.txt");
    Console.WriteLine(added == null ? "新增被取消" : added.Title);
}

private void UpdateTabViewHint()
{
    FluentTabViewItem current = this.TabViewDemo.SelectedTab;
    this.TabViewHint.Text = "页签数：" + this.TabViewDemo.Items.Count
        + "　当前：" + (current == null ? "（无）" : current.Title);
}
```

### 备注

- 拖动换序的前置条件：`CanReorderTabs` 为 true、按左键、且**没有使用 `ItemsSource` 绑定**（`ItemsSource != null` 时直接不接管拖动，避免改动只读视图）。按下点与移动量超过 4 DIP 才算拖动，落点按命中到的页签索引插入。
- 换序按**对象引用**保住选中：拖的正是当前页签时，`RemoveAt` 会让 `Selector` 丢掉选中、内容区一片空白，所以插入后按引用把 `SelectedItem` 还原回去（蓝本 `MoveTab` 同款）。
- 拖拽状态有三条收尾路径：正常抬起、鼠标捕获被别处抢走（`LostMouseCapture`，蓝本 `OnCaptureLost` 兜的就是这一段）、以及移动事件里读到按键已松开。任何一条都必须复位 `_isDraggingTab` / `_dragIndex`，否则残留的旧索引会让下一次随手横扫表头误换序。
- 页签外观与普通选项卡不同：浏览器式样式用 `ControlFillDefault` 作选中底色、顶部 2px 强调条（左右各缩进 8）、上圆角 8；内容区只描一根发丝线、下方两角圆角 4。
- 标题优先 `Title`：样式里 `Header` 为 null 时显示 `TitleSite`（`TextBlock`，`TextTrimming=CharacterEllipsis`），设了 `Header` 则改用 `HeaderSite` 呈现 `Header`。
- `IsClosable` 的"显式"判定包含"在 XAML 里写了但等于默认值"这种情况——实现会读本地值快照，因此 `IsClosable="False"` 一定生效。

## FluentTabViewItem

`FluentTabView` 的页签，继承 `FluentTabItem`（因此 `Icon`、`IsClosable`、`StripHeight`、`CloseRequested` 全部可用）。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | string.Empty | 页签标题，对应蓝本页面集合里每页的 `Text`。`AffectsMeasure`。与 `Header` 同时设置时表头显示 `Header`（见上文触发器规则）。 |

`ContentControl.Content` 仍是页内容。内部另有一个"是否被用户显式设过 `IsClosable`"的判定，用于让容器策略跳过该页签（不是公开 API）。

## FluentBreadcrumbBar

面包屑栏：继承 `ItemsControl`，以"条目 + 右向尖角分隔符"呈现层级路径，末项即当前页。点击非末项触发 `ItemClicked`，控件本身不做任何导航。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | ItemCollection（继承 `ItemsControl`） | 空集合 | 路径各段。放字符串直接显示；放其他对象按 `ToString()` 显示；放 `FluentBreadcrumbItem` 则原样作容器、不再包一层。 |
| ItemsSource | IEnumerable（继承自 `ItemsControl`） | null | 绑定数据源时用它；注意此时请改数据源而不是调 `SetPath`。 |

本类未声明新的依赖属性。样式预设：`Background=Transparent`、`MinHeight=ControlSmallHeight`、`Focusable=False`、横向 `StackPanel` 面板。

公开方法：`void SetPath(params string[] items)` —— 清空 `Items` 后整体重建路径（对应蓝本的 `SetPath`）；传 null 等价于清空。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| ItemClicked | 路由事件 `ItemClickedEvent`（`RoutingStrategy.Bubble`，`EventHandler<FluentBreadcrumbItemEventArgs>`），CLR 包装 `event EventHandler<FluentBreadcrumbItemEventArgs>` | 点击**非末项**条目时触发。冒泡策略允许在窗口层统一挂一个处理程序。 |

`FluentBreadcrumbItemEventArgs`（继承 `RoutedEventArgs`，只能由控件内部构造）：

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| Index | int | 被点条目在路径中的下标（0 起）。容器未生成导致取不到索引时**不会**触发事件。 |
| Item | object | 该条目容器的 `Content`（即原始数据项；字符串路径时就是该项文字）。 |

### FluentBreadcrumbItem

自动生成（也可手工放进 `Items`）的条目容器，继承 `ButtonBase`。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsCurrentPage | bool | false | 是否为路径末项（当前页）。依赖属性是公开的（模板触发器要用），但 CLR setter 为 `internal`，外部只读；由父栏维护。为 true 时不可点（不触发 `ItemClicked`）、不进 Tab 顺序（`Focusable=false`、`IsTabStop=false`）、隐藏分隔符、去手型与悬停底色、字重转 `SemiBold`。 |

继承 `ButtonBase`/`ContentControl` 的 `Content`、`Click`、`IsEnabled` 等照常可用；样式给 `Padding=6,2`、`Cursor=Hand`，悬停 `SubtleFillSecondary`、按下 `SubtleFillTertiary`，分隔符用 `ChevronRight24`（字形 `F2B1`、12 号、`TextFillSecondary`）。

### 示例

```xml
<ui:FluentBreadcrumbBar x:Name="CrumbDemo" ItemClicked="OnCrumbClicked" />
```

```csharp
using System;
using WpfUi.Common.Controls;

private readonly string[] _crumbFull = new string[] { "Home", "Documents", "Projects", "WpfUi.Common" };

private void ShowPath()
{
    this.CrumbDemo.SetPath(_crumbFull);
}

private void OnCrumbClicked(object sender, FluentBreadcrumbItemEventArgs e)
{
    // 控件不替你导航：按索引截断路径后自行处理（例如同时换页）
    string[] truncated = new string[e.Index + 1];
    Array.Copy(_crumbFull, truncated, e.Index + 1);
    this.CrumbDemo.SetPath(truncated);
    this.CrumbHint.Text = "已回到：" + e.Item;
}
```

### 备注

- 「当前页」标记的时机：`Items` 变化时压到 `DispatcherPriority.Loaded` 重排（集合变化早于容器生成），模板就位与生成器状态变化时各补一次，因此首帧即正确。
- 点末项不会触发 `ItemClicked`；这与蓝本「末项点击同样触发事件」的行为不同。
- 条目多到一行放不下时由横向 `StackPanel` 直接溢出（无换行/折叠），窄窗请用 `FluentScrollViewer` 包一层或自行控制项数。

## FluentPage

可导航页面的基类（继承 `UserControl`，实现 `INavigationAware`）：自带 Fluent 层表面底色与页面留白，并声明自己在导航帧中的缓存方式。业务页直接把 XAML 根元素换成 `<ui:FluentPage>` 即可被 `FluentFrame` 导航。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| NavigationCacheMode | NavigationCacheMode | NavigationCacheMode.Enabled | 本页在宿主 `FluentFrame` 中的缓存策略，见下文枚举。 |

构造函数预设：`Padding = new Thickness(24, 16, 24, 24)`、背景按资源引用绑定到 `LayerFillDefaultBrush`（随主题切换自动换色）。其余继承 `UserControl` 的全部属性。类上标注 `ToolboxItem(false)`：页面是导航目标，不单独拖到设计器上。

### 事件

本类未声明新事件，继承 `UserControl` 的全部标准事件。页面生命周期靠重写虚方法获得：

| 受保护虚方法 | 说明 |
| --- | --- |
| `protected virtual void OnNavigatedTo(NavigationEventArgs e)` | 页面成为当前页之后调用（含前进/后退/原地刷新回到本页）。 |
| `protected virtual void OnNavigatedFrom(NavigationEventArgs e)` | 页面即将不再是当前页之前调用。 |

`INavigationAware` 在 `FluentPage` 上是显式实现（转调上面两个虚方法），派生类只需重写 `protected virtual` 版本。要给非 `FluentPage` 的任意 `FrameworkElement` 加生命周期，自行实现接口 `INavigationAware`（两个方法同上）即可，`FluentFrame` 通过 `as INavigationAware` 探测。

### NavigationCacheMode

| 值 | 说明 |
| --- | --- |
| Disabled | 不缓存。离开时页面被从 `FluentFrame.Children` 移除，再次进入重新构造。 |
| Enabled | 参与缓存，受 `FluentFrame.CacheSize` 上限约束（默认）。超限时按加入顺序最早的先淘汰（先进先出，命中缓存时会把条目挪到队尾）。 |
| Required | 必须缓存：不计容量、永不淘汰。 |

### NavigationMode 与 NavigationEventArgs

`NavigationMode` 标识本次到达方式：`New`（全新导航）、`Back`（后退）、`Forward`（前进）、`Refresh`（对同一"类型 + 参数"重复导航，仅复位生命周期，历史不新增条目）。

`NavigationEventArgs`（sealed，继承 `EventArgs`，构造器为 `internal`）：

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| PageType | Type | 目标页面类型。 |
| Parameter | object | 导航参数；同一类型带不同参数视为不同页面实例。 |
| Mode | NavigationMode | 来路。 |
| CacheMode | NavigationCacheMode | 目标页此刻生效的缓存模式。 |

### 示例

```xml
<ui:FluentPage x:Class="Demo.DetailPage"
               xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
               xmlns:ui="http://schemas.wpfui-common/2026/xaml">
    <StackPanel>
        <ui:FluentLabel Text="详情" FontSize="20" UseSecondaryColor="False" />
        <ui:FluentLabel x:Name="ParamLabel" Margin="0,12,0,0" />
    </StackPanel>
</ui:FluentPage>
```

```csharp
using System;
using WpfUi.Common.Controls;

namespace Demo
{
    // 参数相同的实例复用，不同参数各自独立缓存
    public partial class DetailPage : FluentPage
    {
        public DetailPage()
        {
            InitializeComponent();
            NavigationCacheMode = NavigationCacheMode.Enabled;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            this.ParamLabel.Text = "参数：" + e.Parameter + "　模式：" + e.Mode;
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            // 离开前暂停动画、提交编辑
        }
    }
}
```

## FluentFrame

带历史记录与参数缓存的导航宿主（继承 `Grid`）：按"页面类型 + 导航参数"缓存实例并叠在同一位置靠可见性切换显示。刻意不复用 WPF 的 `Frame`——后者把历史挂到应用级 journal，也无法为同一类型按参数区分实例；这里缓存命中的页面因此保有绑定与输入焦点状态。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CurrentPage | FrameworkElement | null | 只读（`private set`），当前显示的页面实例。 |
| CurrentPageType | Type | null | 只读，当前页类型（无导航记录时 null）。 |
| CurrentParameter | object | null | 只读，到达当前页时使用的导航参数。 |
| CurrentCacheMode | NavigationCacheMode | 未导航前为枚举默认值 Disabled | 只读，当前页生效的缓存模式；非 `FluentPage` 一律按 `Enabled` 处理。 |
| CanGoBack | bool | false | 只读，历史索引 > 0 时可后退。 |
| CanGoForward | bool | false | 只读，历史索引落在末条之前时可前进。 |
| CacheSize | int | 10 | `Enabled` 页的数量上限；赋负值按 0 处理（不抛异常），设 0 等同只保留当前页。赋值即触发一次缓存修剪。`Required` 页不计入。 |
| PageFactory | Func&lt;Type, object, FrameworkElement&gt; | null | 页面工厂，替代默认的无参反射构造。参数为页面类型与导航参数；返回 null 抛 `InvalidOperationException`。 |

以上均为普通 CLR 属性（非依赖属性）；继承 `Grid` 的 `RowDefinitions`/`Children` 等照常可用，但页面实例由本控件自行停靠，请勿手工往 `Children` 里塞页面。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| Navigated | `event EventHandler`，实参始终为 `NavigationEventArgs` | 每次导航完成后触发，含 `Navigate`、`GoBack`、`GoForward` 与同"类型+参数"的原地刷新。回调顺序是：先对旧页 `OnNavigatedFrom`、再对新页 `OnNavigatedTo`、最后抛本事件。 |

公开方法：

| 方法 | 说明 |
| --- | --- |
| FrameworkElement Navigate(Type pageType) | 以空参数导航到指定页型（必须可赋给 `FrameworkElement`），返回页面实例。 |
| FrameworkElement Navigate(Type pageType, object parameter) | 带参数导航。`parameter` 参与缓存键与历史条目，同类型不同参数得到不同实例；`e.Parameter` 在 `OnNavigatedTo` 里读回。 |
| TPage Navigate&lt;TPage&gt;() where TPage : FrameworkElement | 泛型版导航，返回强类型页面。 |
| TPage Navigate&lt;TPage&gt;(object parameter) where TPage : FrameworkElement | 泛型带参导航。 |
| void GoBack() / void GoForward() | 历史前后退一步，`Mode` 分别为 `Back`/`Forward`；不可退/不可进时直接返回，不抛异常。 |
| void ClearNavigation() | 清空历史、缓存与当前页（所有缓存页与当前页都从 `Children` 移除）。 |

`pageType` 为 null 或不是 `FrameworkElement` 派生类型时抛 `ArgumentException`（参数名 `pageType`）。

### 示例

```csharp
using System;
using WpfUi.Common.Controls;

// 需要向构造函数传参、没有公共无参构造的页面
public class OrderPage : FluentPage
{
    public OrderPage(string orderId)
    {
        this.OrderId = orderId;
    }

    public string OrderId { get; private set; }
}

private void BuildFrame()
{
    FluentFrame frame = new FluentFrame();
    frame.CacheSize = 6;

    // 无参构造缺失的页面交给工厂创建，其余回落默认反射构造
    frame.PageFactory = delegate(Type pageType, object parameter)
    {
        if (pageType == typeof(OrderPage))
        {
            return new OrderPage((string)parameter);
        }

        return Activator.CreateInstance(pageType) as FrameworkElement;
    };

    frame.Navigated += delegate(object sender, EventArgs e)
    {
        NavigationEventArgs args = (NavigationEventArgs)e;
        Console.WriteLine(args.PageType.Name + " [" + args.Mode + "] " + args.Parameter);
    };

    frame.Navigate<HomePage>();
    frame.Navigate(typeof(OrderPage), "A-1001");
    frame.Navigate(typeof(OrderPage), "A-1002");   // 独立实例，互不覆盖

    if (frame.CanGoBack)
    {
        frame.GoBack();
    }

    if (frame.CanGoForward)
    {
        frame.GoForward();
    }
}
```

### 备注

- 缓存键与历史条目都是"页面类型 + 参数"，所以同一类型不同参数不会被误当作同一页复用。
- 在同一位置导航到新页会截断其后的前进历史（与浏览器一致）；对"当前页完全相同的类型+参数"重复导航只触发一次 `Mode = Refresh` 回调，不新增历史。
- 离开页面时，`Disabled` 页（以及 `CacheSize = 0` 时的 `Enabled` 页）只是从 `Children` 移除，**不会**被 `Dispose`；这与蓝本（WinForms 需 `Dispose`）不同。WPF 元素由垃圾回收接管，若页面订阅了外部静态事件请自行在 `OnNavigatedFrom` 里退订。
- 修剪缓存时，当前页与目标页、`Required` 页永不淘汰；淘汰按加入顺序从最早开始。
- 主题相关：`FluentTabControl`/`FluentTabView`/`FluentBreadcrumbItem` 构造时会调用 `ApplicationThemeManager.EnsureInstalled(this)`；导航视图与帧的配色全部走 `DynamicResource`，随主题自动切换。

## 可用 API 核对说明

本章逐条对照源码，以下是与蓝本/WinUI 命名相近但**本库并不存在**的成员，写代码时不要照抄：

- `FluentNavigationView` 无 `ItemInvoked`、`SelectionChangeCompleted`、`Header`、`IsBackButtonEnabled`、`MenuItemTemplate`；`SelectionChanged` 的参数是空的 `EventArgs`。
- 无 `NavigationViewItemInvokedEventArgs`/`NavigationViewSelectionChangedEventArgs` 一类的事件参数类型，导航上下文只有 `NavigationEventArgs`（来自 `FluentFrame.Navigated`）。
- `PaneDisplayMode` 只有 `Left`/`LeftCompact`/`LeftMinimal`/`Top` 四个成员，无 `Right`，也没有 WinUI 里按窗口宽度自动切档的 `Auto`——切档时机由调用方决定，切档后 `IsPaneOpen` 的联动见上文专节。
- 蓝本的 `MenuItems`/`FooterMenuItems` 在 WPF 版叫 `Items`/`FooterItems`，且集合元素类型是 `NavigationViewItemBase`。
- `FluentFrame.CacheSize` 赋负值不抛异常（按 0 处理），蓝本的 `ArgumentOutOfRangeException` 行为未保留；`Navigate` 的页面基类要求是 `FrameworkElement` 而非 `Control`。
- `FluentBreadcrumbBar` 无 `ItemClicked(object, int)` 形式的普通事件，只有路由事件；末项点击不触发。
