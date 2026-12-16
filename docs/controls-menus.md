# 控件 · 菜单与功能区

> Language: [English](en/controls-menus.md) | 简体中文 <!--lang-->

本章覆盖 WpfUi.Common 的菜单体系与功能区：`FluentMenu`（菜单栏）、`FluentMenuItem`（菜单项）、`FluentContextMenu`（右键菜单）、`FluentToolBar`（工具条）及其条目类 `FluentToolBarButton` / `FluentToolBarToggleButton` / `FluentToolBarSplitButton` / `FluentToolBarSeparator` / `FluentToolBarLabel`、排版面板 `FluentToolBarPanel`，以及 `FluentRibbon`（选项卡式命令功能区）和它的模型类 `FluentRibbonTab` / `FluentRibbonGroup` / `FluentRibbonItem` / `FluentRibbonItemKind` / `FluentRibbonItemView`。全部位于命名空间 `WpfUi.Common.Controls`，源码在 `src\WpfUi.Common\Controls\Menu\`（`FluentMenu.cs`、`FluentToolBar.cs`）与 `src\WpfUi.Common\Controls\Ribbon\`（`FluentRibbon.cs`、`FluentRibbonModels.cs`）；外观样式在 `src\WpfUi.Common\Themes\Controls\FluentMenu.xaml`、`FluentToolBar.xaml`、`FluentRibbon.xaml`。

与蓝本 WinformUi 的对应关系：蓝本靠「保留原生 `MenuStrip` / `ContextMenuStrip` / `ToolStrip` + 替换 GDI+ 渲染层」实现 Fluent 外观；WPF 有可视树、样式与 `DynamicResource` 令牌，因此本库把渲染层下沉为样式字典，控件类只负责排版、溢出计算与容器生成。所有控件构造时都会调用 `ApplicationThemeManager.EnsureInstalled(this)`，主题切换无需任何重绘代码。

XAML 示例统一使用库的 XML 命名空间：

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

下文表格只列各类型自己声明的公开成员；未列出的行为继承自 WPF 原生基类（`Menu`、`MenuItem`、`ContextMenu`、`ItemsControl`、`Button`、`ToggleButton`、`TextBlock`、`Separator`、`Control`），名称与语义保持原生用法。默认值一栏取自源码里 `DependencyProperty.Register` 的元数据或字段初始化值；样式字典给出的尺寸（`Padding`、`MinWidth` 等）在「备注」里单独说明。C# 片段省略 `using` 行，使用时请引入 `System`、`System.Windows`、`System.Windows.Controls`、`System.Windows.Media`、`WpfUi.Common.Controls`。

---

## FluentMenu

Fluent 菜单栏：对应蓝本 `FluentMenuStrip`，在 WPF 里就是原生 `Menu` 换上 Fluent 外观——透明条身、悬停时浮出圆角淡色块，适合压在 Mica 窗体顶部。

### 属性

无自己声明的新公开属性；继承 `Menu` 的全部属性（`Items`、`ItemsPanel` 等）。静态构造函数只做一件事：把 `DefaultStyleKeyProperty` 的元数据改为 `typeof(FluentMenu)`，让派生类取到自己那条隐式样式（`FluentMenu.xaml` 里 `ui:FluentMenu` 的样式以 `BasedOn="{StaticResource {x:Type Menu}}"` 复用原生 `Menu` 的模板）。

### 事件

无自己声明的新公开事件；菜单项点击仍用继承自 `MenuItem` / `ButtonBase` 的 `Click`，用法与原生完全一致。

### 示例

```xml
<ui:FluentMenu>
    <ui:FluentMenuItem Header="文件(_F)">
        <ui:FluentMenuItem Header="新建" InputGestureText="Ctrl+N" Click="OnNew" />
        <ui:FluentMenuItem Header="打开…" InputGestureText="Ctrl+O" Click="OnOpen" />
        <ui:FluentSeparator />
        <ui:FluentMenuItem Header="状态栏" IsCheckable="True" IsChecked="True" Click="OnToggleStatusBar" />
    </ui:FluentMenuItem>
    <ui:FluentMenuItem Header="编辑(_E)">
        <ui:FluentMenuItem Header="复制" InputGestureText="Ctrl+C" Click="OnCopy">
            <ui:FluentMenuItem.Icon>
                <ui:SymbolIcon Symbol="Copy24" />
            </ui:FluentMenuItem.Icon>
        </ui:FluentMenuItem>
    </ui:FluentMenuItem>
</ui:FluentMenu>
```

```csharp
FluentMenu menu = new FluentMenu();

FluentMenuItem file = new FluentMenuItem();
file.Header = "文件(_F)";

FluentMenuItem copy = new FluentMenuItem();
copy.Header = "复制";
copy.InputGestureText = "Ctrl+C";
copy.Click += OnCopy;

file.Items.Add(copy);
menu.Items.Add(file);
```

### 备注

- 样式给条身 `Background = Transparent`、`Padding = 2,0`、`Foreground = TextFillPrimaryBrush`、`FontFamily = UiTextFontFamily`、`FontSize = BodyFontSize`，条目面板是 `StackPanel Orientation="Horizontal"`；蓝本「菜单栏本体透明、直接透出窗体背景」的效果在这里由同一条 `Background` 承担。
- 原生 `Menu` 与 `FluentMenu` 共用同一套外观，两者的区别只是样式键不同；用原生 `Menu` 也能得到同样的 Fluent 观感。
- 下拉部分自动获得 Fluent 弹出层外观（见 `FluentMenuItem` 的浮层模板片段）。
- 分隔线建议写 `ui:FluentSeparator` 或原生 `Separator`；浮层内容拿不到应用级隐式样式，控件在生成容器时会显式套上 `UiMenuSeparatorStyle`（源码里的 `MenuSeparatorStyle.Apply`）。
- 蓝本菜单的配色与绘制由 `FluentColorTable` / `FluentToolStripRenderer` 两个 GDI+ 渲染器类型承担，本库无同名类；不移植的理由与等价写法见 `FluentToolBar` 一节末尾的备注。

---

## FluentMenuItem

Fluent 菜单项：对应蓝本 `ToolStripMenuItem`，派生自 `MenuItem`，按原生 `Role` 分别套用「菜单栏项」与「下拉项」两套模板——下拉项左侧是图标 / 勾选位，右侧依次是快捷键提示与子菜单箭头。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ItemHeight（静态常量） | double | 32 | 下拉项行高（DIP），样式里作为 `MinHeight` 使用，与蓝本条目高度对齐 |
| CheckGlyphSize（静态常量） | double | 12 | 勾选标记的字号 |

无自己声明的依赖属性；`Header`、`Icon`、`InputGestureText`、`IsCheckable`、`IsChecked`、`Command`、`Role`、`Items` 等全部继承自 `MenuItem`。`Icon` 的依赖属性类型是 `object`（原生声明），因此在 XAML 里应放元素形式（如 `<ui:SymbolIcon Symbol="Copy24" />`）而不是裸写符号名字符串——字符串只会被当成文字呈现。

### 事件

无自己声明的新公开事件；使用继承的 `Click`、`Checked` / `Unchecked`、`SubmenuOpened` / `SubmenuClosed` 等。

### 示例

```xml
<ui:FluentMenuItem Header="查找替换">
    <ui:FluentMenuItem Header="查找…" InputGestureText="Ctrl+F" Click="OnFind" />
    <ui:FluentMenuItem Header="替换…" InputGestureText="Ctrl+H" Click="OnReplace" />
</ui:FluentMenuItem>

<ui:FluentMenuItem Header="只读模式" IsCheckable="True" IsChecked="{Binding IsReadOnly}" />
```

### 备注

- 下拉项模板（`UiMenuItemDropdownTemplate`）：24×24 图标位（内部图标 16×16）、文字列、`InputGestureText` 列（次级文字色，空串时折叠）、子菜单箭头（`Role = SubmenuHeader` 时可见）。勾选态用 `&#xE73E;` 系统字形替换图标位。
- 顶层项模板（`UiMenuItemTopTemplate`）没有图标位与快捷键列，`MinHeight` 归 0，悬停块紧贴文字外圈（`Margin = 1,2`）。
- 状态取色：悬停 `SubtleFillSecondary`、子菜单展开 `SubtleFillTertiary`、禁用 `TextFillDisabled`（文字、勾选标记、箭头、快捷键提示四处同步）。
- 浮层外壳 `UiMenuPopupBorder`：`AcrylicBackgroundFillDefault` 底 + `SurfaceStrokeFlyout` 1 DIP 描边 + `OverlayCornerRadius` 圆角 + 投影，`Padding = 3`、`Margin = 8`；顶层项向下展开（`Placement = Bottom`），子菜单向右展开（`Placement = Right`），均为淡入动画。
- 字符串 / 数据对象作为子项时，`PrepareContainerForItemOverride` 仍会给生成的容器补套分隔线样式，其余容器生成规则与原生 `MenuItem` 相同。

---

## FluentContextMenu

Fluent 右键菜单：对应蓝本 `FluentContextMenuStrip`，在 WPF 里就是原生 `ContextMenu` 换外观——亚克力浮层 + 1 DIP 描边 + 8 DIP 圆角。

### 属性

无自己声明的新公开属性；继承 `ContextMenu` 的全部属性（`Items`、`IsOpen`、`Placement` 等）。静态构造函数同样只改 `DefaultStyleKeyProperty`，样式以 `BasedOn="{StaticResource {x:Type ContextMenu}}"` 复用原生右键菜单模板。

### 事件

无自己声明的新公开事件；使用继承的 `Opening` / `Closed`。蓝本靠 `Opening` 重取背景色并重建圆角 Region，这里由 `DynamicResource` 令牌自动跟随主题，无需任何订阅代码。

### 示例

```xml
<Button Content="打开文件">
    <Button.ContextMenu>
        <ui:FluentContextMenu>
            <ui:FluentMenuItem Header="刷新" Click="OnRefresh" />
            <ui:FluentMenuItem Header="重命名" Click="OnRename" />
            <ui:FluentSeparator />
            <ui:FluentMenuItem Header="排序方式">
                <ui:FluentMenuItem Header="名称" Click="OnSort" />
                <ui:FluentMenuItem Header="修改日期" Click="OnSort" />
            </ui:FluentMenuItem>
            <ui:FluentSeparator />
            <ui:FluentMenuItem Header="删除" Click="OnDelete" />
        </ui:FluentContextMenu>
    </Button.ContextMenu>
</Button>
```

```csharp
FluentContextMenu contextMenu = new FluentContextMenu();

FluentMenuItem refresh = new FluentMenuItem();
refresh.Header = "刷新";
refresh.Click += OnRefresh;

contextMenu.Items.Add(refresh);
contextMenu.Items.Add(new FluentSeparator());

target.ContextMenu = contextMenu;
```

### 备注

- 本体即浮层外壳，直接套用 `UiMenuPopupBorder`（亚克力底、`SurfaceStrokeFlyoutBrush` 描边、8 DIP 圆角、投影），内部再包一层 `ScrollViewer`（`CanContentScroll = True`、纵向条隐藏）。
- 菜单项与 `FluentMenu` 共用同一份 `MenuItem` 样式，两处外观一致。
- 原生 `ContextMenu` 与 `FluentContextMenu` 都能拿到这套外观，区别只在样式键。

---

## FluentToolBar

Fluent 工具条：对应蓝本的 `FluentToolStrip`（继承原生 `ToolStrip` 的那个类）。WPF 没有 `ToolStrip` / `StatusStrip`，因此本类是 `ItemsControl` + 自绘排版面板：横向（或纵向）平铺按钮、开关按钮、拆分按钮、分隔线、文字标签，宽度不够时把放不下的条目折进右端的「…」溢出菜单。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | Orientation | Horizontal（`FrameworkPropertyMetadataOptions.AffectsMeasure`，变化回调重算分隔线方向并复位缓存） | 条目排布方向，对应蓝本 `LayoutStyle` |
| Gap | double | 4（常量 `DefaultGap`） | 条目间距（DIP）；强制回调把 NaN 与负值收成 0，正无穷与超大值夹到 `MaxGap` = 4096，下发给 `FluentToolBarPanel` |
| IsOverflowEnabled | bool | true（AffectsMeasure） | 是否允许溢出，对应蓝本 `CanOverflow`；关掉后条目一律排在条上（可能被裁切） |
| ShowItemToolTips | bool | true | 条目悬停提示总开关，对应蓝本 `ShowItemToolTips`；变化时对已生成容器重设 `ToolTipService.IsEnabled` |
| IsOverflowOpen | bool | false | 溢出菜单是否展开；模板里「…」按钮与浮层双向绑定本属性 |
| HasOverflowItems | bool | false（`RegisterReadOnly`，由排版计算写入） | 当前是否有条目被折进溢出菜单，模板据此决定「…」按钮显隐 |
| HiddenItemCount | int | 0（`RegisterReadOnly`，由排版计算写入） | 当前被隐藏的条目数量 |

公开常量：`PartItemsPanel = "PART_ItemsPanel"`、`PartOverflowButton = "PART_OverflowButton"`、`PartOverflowPopup = "PART_OverflowPopup"`、`PartOverflowHost = "PART_OverflowHost"`（模板部件名）、`DefaultGap = 4`（条目默认间距）、`MaxGap = 4096`（间距钳制上限）、`OverflowButtonSize = 28`（溢出按钮沿主轴预留尺寸）。

附加属性：

| 附加属性 | 类型 | 默认值 | 存取方法 | 说明 |
| --- | --- | --- | --- | --- |
| IsOverflowed | bool | false（`RegisterAttachedReadOnly`） | 只有 `GetIsOverflowed(DependencyObject)` | 标记某容器当前被折进溢出菜单；条目样式据此把内容拉满浮层宽度并改回横向分隔线 |
| SeparatorOrientation | Orientation | Vertical（`FrameworkPropertyMetadataOptions.Inherits`） | `GetSeparatorOrientation` / `SetSeparatorOrientation` | 工具条下发给分隔线的方向（横条 → 竖线、竖条 → 横线）；继承型属性，折进浮层的条目也拿得到 |

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| ItemClick | `RoutedEventHandler`，路由事件（`RoutingStrategy.Bubble`，`EventManager.RegisterRoutedEvent("ItemClick", …, typeof(FluentToolBar))`） | 条目被点击时触发，`RoutedEventArgs.Source` 是被点击的条目容器。控件构造时 `AddHandler(ButtonBase.ClickEvent, …)`，从事件源沿可视树回溯到本工具条的容器后统一转发 |

公开方法：`OpenOverflow()`（有溢出条目时展开浮层）、`CloseOverflow()`（收起）、`RefreshOverflow()`（清自然尺寸缓存并重新排版，条目内容变了但没触发布局时用）、`ContainerFromIndex(int)` / `IndexFromContainer(DependencyObject)` / `ItemFromContainer(DependencyObject)`（在自托管容器列表里查条目与容器，越界返回 `-1` / `null`）、`OnApplyTemplate()`（抓取模板部件后同步容器并 `InvalidateMeasure()`）。

### 示例

```xml
<ui:FluentToolBar Gap="6">
    <ui:FluentToolBarButton Content="保存" Icon="Save24" ToolTip="保存文件" Click="OnSave" />
    <ui:FluentToolBarButton Content="复制" Icon="Copy24" Click="OnCopy" />
    <ui:FluentToolBarSplitButton Content="导出" Icon="ClipboardPaste24" Click="OnExport">
        <ui:FluentToolBarSplitButton.Flyout>
            <ui:FluentMenu>
                <ui:FluentMenuItem Header="导出为 CSV" Click="OnExportCsv" />
                <ui:FluentMenuItem Header="导出为 JSON" Click="OnExportJson" />
            </ui:FluentMenu>
        </ui:FluentToolBarSplitButton.Flyout>
    </ui:FluentToolBarSplitButton>
    <ui:FluentToolBarSeparator />
    <ui:FluentToolBarToggleButton Content="只看修改项" Click="OnFilter" />
    <ui:FluentToolBarSeparator />
    <ui:FluentToolBarLabel Text="共 128 项" />
</ui:FluentToolBar>
```

```csharp
FluentToolBar toolBar = new FluentToolBar();
toolBar.Gap = 6;
toolBar.ItemClick += OnToolBarItemClick;

FluentToolBarButton save = new FluentToolBarButton();
save.Content = "保存";
save.Icon = "Save24";
save.ToolTip = "保存文件";

FluentToolBarSeparator separator = new FluentToolBarSeparator();

FluentToolBarLabel label = new FluentToolBarLabel();
label.Text = "共 128 项";

toolBar.Items.Add(save);
toolBar.Items.Add(separator);
toolBar.Items.Add(label);
```

```csharp
private void OnToolBarItemClick(object sender, System.Windows.RoutedEventArgs e)
{
    FluentToolBarButton button = e.Source as FluentToolBarButton;
    if (button != null)
    {
        System.Windows.MessageBox.Show("点击了：" + button.Content);
    }
}
```

### 备注

- 溢出机制（源码 `MeasureOverride` / `UpdateOverflow` / `ApplyOverflow`）：先用无限约束量出每个容器沿主轴的自然尺寸（缓存在 `_naturalSizes`）；再以 `可用主轴尺寸 − ChromeExtent()`（内边距 + 边框）为预算逐个累加，超出时先为「…」按钮扣掉 `OverflowExtent()` + `Gap`，贪心算出可见条数；最后把放不下的**容器**从 `PART_ItemsPanel` 搬进 `PART_OverflowHost`。搬动发生时按真实可用尺寸再测一次。
- 容器由控件自托管：`PART_ItemsPanel` 刻意**不标** `IsItemsHost`，模板里也没有 `ItemsPresenter`，因此 `ItemContainerGenerator` 始终停在 `NotStarted`，条目面板的 `Children` 归控件自己增删。WPF 禁止改动被用作 ItemsPanel 的面板（任何 `Children` 增删都抛异常），而原生 `ToolBar` 的搬移靠的是框架内部 API，公开 API 无法复制，所以这里走自托管。`MeasureOverride` 每轮先 `SyncContainers()` 对齐 `Items` 与容器列表（同一条目复用旧容器，避免重复测量时反复重建），再交给 `NormalizeHosting()` 摆放。
- 不折叠的三种情况：`IsOverflowEnabled = false`、可用尺寸是 `NaN` / 无限大、模板没有 `PART_OverflowHost`。此时所有容器一律留在条上（可能被裁切），避免条目被搬进空气里直接消失。
- `Items` 集合变化后先 `NormalizeHosting()` 把所有容器按索引收回条目面板（保证容器列表与可视树一致），再重算溢出；容器回收时会顺手从浮层面板摘掉，避免残留已删除条目。条目是可视元素时 `ItemsControl` 会把它挂成自己的逻辑子，入面板前必须先 `RemoveLogicalChild` 解除，否则 `Children.Add` 抛「指定的元素已经是另一个元素的逻辑子元素」。
- 内容属性就是 `ItemsControl.Items`，条目直接嵌套书写即可；字符串 / 普通对象会由 `GetContainerForItemOverride()` 自动生成 `FluentToolBarButton`（`IsItemItsOwnContainerOverride` 判定：已经是 `UIElement` 的条目原样使用，不再包一层）。查容器用控件自己的 `ContainerFromIndex(int)` / `IndexFromContainer(DependencyObject)` / `ItemFromContainer(DependencyObject)`，**不要**用 `ItemContainerGenerator`（生成器未启动，取到的是 null）。
- 样式基线：`Background = ControlFillDefaultBrush`、`BorderBrush = DividerStrokeDefaultBrush`、`BorderThickness = 0,0,0,1`（横条画底线）、`Padding = 6,3,6,3`（沿用蓝本数值）、`HorizontalAlignment = Stretch`、`VerticalAlignment = Top`。`Orientation = Vertical` 时触发器改画右边框（`0,0,1,0`）、把「…」按钮 dock 到底部、浮层改右侧展开、条身改为靠左纵向撑满。整体禁用时条身 `Opacity = 0.5`。
- 溢出浮层：`PART_OverflowButton` 是 28×28、`Focusable = False` 的 `ToggleButton`（字形 `&#xE712;`，悬停 `SubtleFillSecondary`、展开 `SubtleFillTertiary`）；`PART_OverflowPopup` 的底色必须用不透明的 `SolidBackgroundFillQuarternaryBrush`（浮层里是活的按钮，半透明底会让窗口内容透出来），`MaxHeight = 360`、纵向滚动。
- 焦点：条身本身不占 Tab 位，键盘焦点交给条目自己。
- 蓝本 `GripStyle`（抓取把手）未移植——WPF 工具条没有这个概念；蓝本 `AutoSize` / `Dock = Top` 交给宿主面板（`DockPanel` / `RowDefinition`）处理。
- 蓝本的 `ToolStripItem.ToolTipText` 直接写 WPF 的 `ToolTip`；`Enabled = false` 的置灰由条目禁用态令牌 `TextFillDisabled` 承担。
- 蓝本的 `FluentToolTip`（自绘主题提示）本库没有同名类，属**刻意不移植**：外观已由 `Themes/Controls/Common.xaml` 的隐式 `ToolTip` 样式统一提供（亚克力底 + 悬浮描边 + 圆角 + `Padding = 8,6`），而蓝本的 `InitialDelay = 400` / `ReshowDelay = 100` / `AutoPopDelay = 8000` 在 WPF 里对应**宿主元素**上的 `ToolTipService.InitialShowDelay` / `ReshowDelay` / `ShowDuration` 附加属性——`ToolTip` 派生类读不到宿主之外的这三项，样式也无法代设，再包一层只会得到空壳。需要同款节奏时在宿主上写 `ToolTipService.InitialShowDelay="400"` 即可。
- 蓝本的 `FluentColorTable`（`ProfessionalColorTable` 子类，把弹出层令牌翻成 GDI+ 配色：条身与菜单渐变全置 `Transparent`、悬停 `AccentColor.Blend(SubtleFillSecondary, AcrylicBackgroundFillDefault)`、按下转 `SubtleFillTertiary`、描边 `SurfaceStrokeFlyout`、勾选块 `SystemAccentColorPrimary`）与 `FluentToolStripRenderer`（`ToolStripProfessionalRenderer` 子类，`RoundedEdges = false` 后逐个重写 `OnRender*` 画条目背景、勾选框、分隔线）同属**刻意不移植**：两者是 WinForms 位图绘制管线的产物，职责是把「谁在悬停、谁在按下」翻译成一组 `System.Drawing.Color`。WPF 里这层职责由 `Themes/Controls/FluentMenu.xaml` 与 `FluentToolBar.xaml` 的模板触发器加 `DynamicResource` 令牌承担，深浅色切换由资源字典自身热换，没有任何需要接管的绘制回调，也没有 `Color` 类型跨框架的转换需求——留一个同名类只会得到无人调用的空壳。

---

## FluentToolBar 的条目类

工具条条目是五个真正的控件类，各自复用库里同名按钮家族的属性面（`Content`、`Icon`、`Command`、`Appearance`、`IsChecked`、`Flyout` 等），本库只改默认外观与紧凑尺寸。

### FluentToolBarButton

对应蓝本 `ToolStripButton`，派生自 `FluentButton`。构造时 `SetCurrentValue(AppearanceProperty, ControlAppearance.Transparent)`——平时与条带同色，悬停浮出 `SubtleFillSecondary` 圆角带、按下转 `SubtleFillTertiary`、禁用走 `TextFillDisabled`（由 `AppearanceBehavior` 挂令牌）。样式给 `Padding = 7,3,7,4`、`MinWidth = 28`、`MinHeight = 28`、`BorderThickness = 0`、`VerticalAlignment = Center`；折进浮层后改为拉伸铺满、内容左对齐、`MinWidth = 180`、`Padding = 9,5,9,6`。

### FluentToolBarToggleButton

对应蓝本 `ToolStripButton.CheckOnClick = true`，派生自 `FluentToggleButton`，点击后保持按下态。外观不在构造里赋值，取基类默认 `ControlAppearance.Secondary`；本库对 Secondary 的规则是「选中即等同 Primary」，于是未选中是淡底、选中是强调色块。样式尺寸与 `FluentToolBarButton` 相同（`Padding = 7,3,7,4`、`MinWidth` / `MinHeight` 28），溢出态同样拉满宽度、左对齐、`MinWidth = 180`。

```xml
<ui:FluentToolBarToggleButton Content="只看修改项" IsChecked="True" Click="OnFilter" />
```

### FluentToolBarSplitButton

对应蓝本 `ToolStripSplitButton`，派生自 `FluentSplitButton`：左半执行主命令，右半箭头弹出浮层，完整复用 `Flyout` / `FlyoutContentTemplate` / `IsFlyoutOpen` / `FlyoutPlacement` 等浮层机制。构造时同样把 `Appearance` 置为 `Transparent`。样式 `Padding = 7,3,32,4`、`MinWidth = 48`、`MinHeight = 28`——右内边距保持 32 以上，因为箭头命中区是固定的 `FluentFlyoutButton.ChevronHitZone = 32` DIP，再小主命令文字就会被箭头区吃掉。溢出态 `Padding = 9,5,34,6`。

### FluentToolBarSeparator

对应蓝本 `ToolStripSeparator`，派生自 `FluentSeparator`（即原生 `Separator`）。静态构造把 `FocusableProperty` 元数据改为 `false`。方向不在代码里算：样式把 `Orientation` 绑定到工具条下发的继承型附加属性 `FluentToolBar.SeparatorOrientation`，折进浮层后由 `IsOverflowed` 触发器统一转成横线并给 `Margin = 8,4`。因此在条目上显式写 `Orientation="Horizontal"` 仍是本地值优先，不会被工具条改写。

### FluentToolBarLabel

对应蓝本 `ToolStripLabel`，派生自 `FluentLabel`（即 `TextBlock`），用于在条上放一段说明文字。构造时设 `Margin = 6,0,6,0`、`VerticalAlignment = Center`；文字色沿用 `FluentLabel` 的 `UseSecondaryColor`（默认 `true` → `TextFillSecondaryBrush`，禁用时自动 `TextFillDisabledBrush`）。`FluentToolBar.xaml` 里没有它对应的样式条目——派生自 `TextBlock` 没有模板可换，取色全部由基类的 `SetResourceReference` 完成。

```xml
<ui:FluentToolBarLabel Text="共 128 项" UseSecondaryColor="False" />
```

---

## FluentToolBarPanel

工具条的排版面板，派生自 `Panel`：沿单行摆放条目、条目之间留 `Gap`。仅因 `FluentToolBar` 的模板需要而公开（`ToolboxItem(false)`、`Browsable(false)`、`EditorBrowsable(Never)`），业务代码一般不直接使用。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | Orientation | Horizontal（AffectsMeasure） | 排布方向，由 `FluentToolBar.Orientation` 下发 |
| Gap | double | `FluentToolBar.DefaultGap`（4，AffectsMeasure） | 条目间距（DIP）；由 `FluentToolBar.CoerceGap` 强制回调钳制（NaN 与负值→0，上限 `FluentToolBar.MaxGap` = 4096） |

测量阶段每个孩子都以无限约束量自然尺寸，主轴累加（含间距）、交叉轴取最大；排列阶段沿主轴依次摆放，交叉轴给出整块区域，由条目自己的对齐属性决定居中还是拉伸。之所以不用现成的 `StackPanel`，是因为溢出搬移需要在测量阶段拿到每个孩子的自然尺寸，独立面板便于后续扩展。

```xml
<ui:FluentToolBarPanel Orientation="Horizontal" Gap="6">
    <ui:FluentToolBarButton Content="保存" />
    <ui:FluentToolBarButton Content="复制" />
</ui:FluentToolBarPanel>
```

---

## FluentRibbon

Fluent 功能区：对应蓝本 `FluentRibbon`，一行标签头压在分组的命令面板上。蓝本是 100% 自绘 + 矩形命中，这里不能依赖 `System.Windows.Controls.Ribbon`（.NET Core 起桌面包内没有 Ribbon 程序集），因此按「标签行 + 分组行 + 组内大 / 小按钮 + 分隔线」的模板结构自建，`Control` 派生 + 可视化子元素生成。

**窄宽度策略与蓝本一致：横向滚动 + 右缘 Chevron，不做溢出下拉**，本控件没有任何 `Popup` 浮层。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Tabs | FluentRibbonTabCollection | 构造时创建的空集合 | 标签页集合（含隐藏页）。`[ContentProperty("Tabs")]`，XAML 直接写子元素即可 |
| SelectedIndex | int | -1（`BindsTwoWayByDefault`） | 当前展示页在**可见标签**序列里的下标（隐藏页被跳过，不是 `Tabs` 的物理位置）；越界自动钳位（负值收到 -1，超大收到最后一页），可双向绑定 |
| SelectedTab | FluentRibbonTab | 空功能区为 null | 当前展示的标签页，只读（`[Browsable(false)]`），对应蓝本 `SelectedTab` |
| CommandHeight | double | `CommandHeightDefault` = 92，强制下限 40（AffectsMeasure） | 标签行下方命令面板的高度（DIP），与蓝本默认值与下限同规则；NaN 与无穷同样落到下限 40；改值会触发一次重排 |
| ShowScrollButtons | bool | true | 内容放不下时是否在右缘显示左右滚动 Chevron，对应蓝本 `ShowScrollButtons`；同时是滚轮横滚的开关 |
| StatusText | string | `string.Empty`（null 会被强制成空串） | 底部状态条文字；空串则整条状态条收起 |

公开常量（排版逐条对齐蓝本 `PaintTabs` / `PaintPanel` / `PaintGroup`）：`TabStripHeight = 32`、`GroupTitleHeight = 18`、`GroupPadding = 8`、`LargeTileWidth = 54`、`SmallRowHeight = 26`、`SmallIconSize = 16`、`LargeIconSize = 30`、`ChevronWidth = 20`、`SmallRows = 3`、`CommandHeightDefault = 92`、`DefaultRibbonWidth = 720`（可用宽度不受限时的收敛宽度，对应蓝本构造里的固定 720 宽）。

模板部件：`PART_TabPanel`（标签行 `StackPanel`）、`PART_GroupPanel`（命令面板 `StackPanel`）、`PART_ContentScroll`（`ScrollViewer`，横向条隐藏）、`PART_ChevronPanel`、`PART_LeftChevron` / `PART_RightChevron`（`RepeatButton`）、`PART_StatusText`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectedTabChanged | `EventHandler` | 展示页变化后触发（引发点在 `OnSelectedTabChanged`）。重排过程中的值收敛、以及重排内部改值不会额外引发 |
| ItemClicked | `EventHandler&lt;FluentRibbonItemEventArgs&gt;` | 任一命令项被激活时触发，负载 `FluentRibbonItemEventArgs.Item` 是被点的项；发生在该项自身 `Click` 之后 |

公开方法：`SelectNext(int step)`（按步长换页，两端取模回绕；当前下标为负时从 0 开始）、`SelectTab(FluentRibbonTab tab)`（选中属于本功能区且未隐藏的标签页，隐藏页或外来页不生效）。

### 示例

```xml
<ui:FluentRibbon x:Name="MainRibbon"
                 CommandHeight="92"
                 StatusText="就绪"
                 SelectedTabChanged="OnRibbonTabChanged"
                 ItemClicked="OnRibbonItemClick">
    <ui:FluentRibbonTab Text="开始">
        <ui:FluentRibbonGroup Title="剪贴板">
            <ui:FluentRibbonItem Text="粘贴" Image="{StaticResource PasteIcon}" />
            <ui:FluentRibbonItem Text="剪切" Image="{StaticResource CutIcon}" Large="False" />
            <ui:FluentRibbonItem Text="复制" Image="{StaticResource CopyIcon}" Large="False" />
            <ui:FluentRibbonItem Large="False" Kind="Separator" />
            <ui:FluentRibbonItem Text="保留格式" Image="{StaticResource FormatIcon}" Large="False" />
        </ui:FluentRibbonGroup>
        <ui:FluentRibbonGroup Title="可见性">
            <ui:FluentRibbonItem Text="审阅窗格" Kind="Toggle" Checked="True" />
            <ui:FluentRibbonItem Text="只读" Enabled="False" Description="由所有者设置" />
        </ui:FluentRibbonGroup>
    </ui:FluentRibbonTab>
    <ui:FluentRibbonTab Text="视图">
        <ui:FluentRibbonGroup Title="显示">
            <ui:FluentRibbonItem Text="标尺" Kind="Toggle" />
        </ui:FluentRibbonGroup>
    </ui:FluentRibbonTab>
</ui:FluentRibbon>
```

```csharp
ImageSource pasteImage = new BitmapImage(new Uri("pack://application:,,,/Assets/paste.png"));
ImageSource cutImage = new BitmapImage(new Uri("pack://application:,,,/Assets/cut.png"));

FluentRibbon ribbon = new FluentRibbon();
ribbon.CommandHeight = 92;
ribbon.StatusText = "就绪";
ribbon.ItemClicked += OnRibbonItemClick;
ribbon.SelectedTabChanged += OnRibbonTabChanged;

FluentRibbonTab home = ribbon.Tabs.Add("开始");
FluentRibbonGroup clipboard = home.AddGroup("剪贴板");

clipboard.Add("粘贴", pasteImage);
clipboard.AddSmall("剪切", cutImage);
clipboard.AddSeparator();

FluentRibbonItem review = clipboard.AddSmall("审阅窗格", null);
review.Kind = FluentRibbonItemKind.Toggle;
review.Description = "打开审阅窗格";
review.Click += OnReviewItemClick;

ribbon.SelectTab(home);
```

图片路径请换成你项目里的实际资源；`Image` 为 null 时模板会画占位框，不影响布局。

### 备注

- 大磁贴与小命令行的布局判定（源码 `BuildGroup`）：逐个遍历 `group.Items`，`item.Large == true` 的先把攒下的小命令冲成一列、再直接加一枚大磁贴视图；`Large == false` 的进 `smallRun`，攒满 `SmallRows`（3）行即 flush 成一列三行的叠放列（列宽走 `SharedSizeGroup = "UiRibbonSmallColumn"` 共享，行高 `Star` 均分，视图 `MinHeight = SmallRowHeight`）。遇到 `Kind == Separator` 先 flush 再插一条 8 DIP 宽、内含 1 DIP 竖发丝线（上下各收 8）的分隔单元。可见分组之间再加一根组间发丝线（`ControlStrokeTertiary`，上收 6、下收 `GroupTitleHeight`）。
- 命令区高度按 `CommandHeight` 烘焙：`area = Math.Max(24, CommandHeight - GroupTitleHeight)`，容器高度 `Math.Max(24, area - 4)`，因此改 `CommandHeight` 必须重排一次（源码在属性回调里直接走 `OnItemsChanged`）。
- 视图容器：`FluentRibbon` 在重排时按可见标签逐枚生成 `FluentRibbonTabHeader`（标签头）与 `FluentRibbonItemView`（命令项），两者的 `Image` 属性类型为 `ImageSource`（蓝本的 `System.Drawing.Image` 在此映射，属性名不变）。命令项样式里 `Focusable = False`，键盘焦点落在功能区本体上（走 `OnKeyDown` 的键表）；重排代码另外保留了一条「焦点若落在某命令项上，重建后送回同一项的新视图」的恢复路径。
- 横向滚动：`OnMouseWheel` 在 `ShowScrollButtons` 为真且 `ScrollableWidth > 0` 时按方向滚一步，步长 `Math.Max(120, 视口宽度 / 2)`，与蓝本 `Scroll` 一致；Chevron 按钮走同一段 `ScrollBy`。`UpdateChevrons` 在内容溢出时才显示 Chevron 组，并按 `HorizontalOffset` 分别控制左右两枚的可用态。切换标签页会把横向偏移归零。
- 键盘：`Left` / `Right` 用 `SelectNext(∓1)` 换页，`Home` 到第一页、`End` 到最后一页；按下左键会 `Focus()`（对应蓝本 `OnMouseDown` 里的 `Focus()`）。蓝本没有 Ctrl+Tab，这里也不加。
- 激活链路（`ActivateItem`）：功能区禁用、项为空、`item.Enabled == false`、`Kind == Separator` 一律吞掉；`Kind == Toggle` 先翻转 `Checked` 并立即同步到现存视图（不等下一轮重排），然后触发项自身 `Click`，最后引发功能区 `ItemClicked`。
- 模型或集合的任何变更都汇到内部 `OnItemsChanged`，合并到 `DispatcherPriority.Loaded` 只重排一次；模板未就位时保留脏标记，等 `OnApplyTemplate` 补跑。
- 外观令牌：标签行下缘与状态条上缘各一根 `ControlStrokeTertiary` 发丝线，命令面板打底 `LayerFillDefault`，状态条高 20；选中标签为 `SubtleFillSecondary` 底 + 强调色文字 + `SemiBold` + 底部 3 DIP 圆角指示条；命令项取色优先级为 禁用（`ControlFillDisabled` + `TextFillDisabled`）> 按下（`ControlFillTertiary`）> 悬停（`ControlFillSecondary`）> 合闸（`AccentFillSecondary`，小命令行再描一圈 `AccentFillDefault`）。整体禁用时 `Opacity = 0.6`。
- `MeasureOverride` 在可用宽度无限时把宽度收敛到 `DefaultRibbonWidth`（720），避免命令内容把宿主撑爆。

---

## FluentRibbon 的模型类型

功能区不用可视树声明内容，而是用一组普通对象（非控件）描述「页 → 组 → 命令项」，由 `FluentRibbon` 在重排时生成可视化容器。装配顺序是 `Tabs` → 每个 `FluentRibbonTab.Groups` → 每个 `FluentRibbonGroup.Items`；三层都带 `[ContentProperty]`（`Tabs` / `Groups` / `Items`），因此 XAML 可以逐层嵌套，集合的便捷方法（`Add` / `AddSmall` / `AddSeparator` / `AddGroup`）与蓝本同名。

### FluentRibbonTab

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | `string.Empty`（setter 把 null 归一为空串） | 标签头文字；赋值触发重排 |
| Image | ImageSource | null | 标签头左侧图标（蓝本 `System.Drawing.Image` 的类型映射） |
| Visible | bool | true | 标签头是否参与排布；隐藏页被 `SelectedIndex` 序列跳过 |
| IsSelected | bool | false | 是否当前展示页；读取公开，写入是 `internal set`，留给 `FluentRibbon` |
| Groups | FluentRibbonGroupCollection | 构造时创建的空集合 | 本页的分组列表，内容属性 |
| AddGroup(string title) | 返回 FluentRibbonGroup | — | 按标题追加分组并返回它 |

构造：`FluentRibbonTab()`（XAML 用）与 `FluentRibbonTab(string text)`。

### FluentRibbonGroup

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | 画在命令块下方的组标题；赋值触发重排 |
| Visible | bool | true | 分组是否参与排布 |
| Items | FluentRibbonItemCollection | 构造时创建的空集合 | 本组命令项，内容属性 |

构造：`FluentRibbonGroup()` 与 `FluentRibbonGroup(string title)`。`FluentRibbonItemCollection` 的成员：`Count`、索引器（写入 null 会换成新建空项）、`Add(FluentRibbonItem)`（返回下标）、`Add(string, ImageSource)`（大磁贴，返回新项）、`AddSmall(string, ImageSource)`（小命令行，返回新项）、`AddSeparator()`（返回分隔项，`Kind = Separator`、`Large = false`、无文字）、`Insert(int, FluentRibbonItem)`、`Remove`、`RemoveAt`、`Clear`、`Contains`、`IndexOf`、`GetEnumerator`。增删改后会统一回填 `OwnerGroup` 并沿 Item → Group → Ribbon 链路上报重排。

### FluentRibbonItem

命令项是普通对象而非控件，上屏由 `FluentRibbon` 生成 `FluentRibbonItemView` 完成。

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | 标题文字（大项在图标下方、小项在图标右侧）；赋值触发重排 |
| Image | ImageSource | null | 命令图标；为 null 时模板画占位框 |
| Large | bool | true | 大磁贴（占高）还是叠放列里的一行；布局判定用的就是这个成员 |
| Kind | FluentRibbonItemKind | Button | 命令种类 |
| Enabled | bool | true | 置灰并吞掉点击 |
| Checked | bool | false | 合闸状态，仅对 `Toggle` 有意义 |
| Description | string | `string.Empty` | 悬停工具提示文字；setter 不触发重排（与蓝本一致） |
| Tag | object | null | 自由携带的数据；setter 不触发重排 |
| Click | `EventHandler` | — | 命令项被激活时触发（先于功能区 `ItemClicked`） |
| OnClick(EventArgs) | `protected internal virtual` | — | 引发 `Click`，与蓝本同名同签名 |

构造：`FluentRibbonItem()`（XAML 用）与 `FluentRibbonItem(string text, ImageSource image, bool large)`。

### FluentRibbonItemKind

| 成员 | 说明 |
| --- | --- |
| Button | 普通按钮命令 |
| Toggle | 按下后保持选中（合闸）的命令，选中态用强调色底 |
| Separator | 细分隔线，不占标题（文字）宽度 |

### FluentRibbonItemView

命令项的可视化容器，派生自 `ToggleButton`，由 `FluentRibbon` 自动生成（`ToolboxItem(false)`）。开关态直接复用 `ToggleButton.IsChecked` 状态机，`OnToggle()` 被空置——合闸一律由 `ActivateItem` 写回数据层再同步过来，避免 WPF 默认自翻与 `FluentRibbonItem.Checked` 打架。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | `string.Empty` | 命令标题 |
| Image | ImageSource | null | 命令图标；为空时按大 / 小两种布局各画一种占位（大磁贴是 1.4 描边圆角框，小行是实心圆角点） |
| Kind | FluentRibbonItemKind | Button | 命令种类，决定合闸底色与小行描边是否生效 |
| IsLarge | bool | true | 布局判定：`true` 走「图标在上、文字在下」（图标 30，最小宽 `LargeTileWidth` 54），`false` 走「图标在左、文字在右」（图标 16，`MinWidth` 归 0，宽度由共享列决定） |

### FluentRibbonTabHeader

标签头的可视化容器，派生自 `Button`，由 `FluentRibbon` 按可见标签逐枚生成。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsActive | bool | false | 是否为当前展示页（强调色文字 + `SemiBold` + `SubtleFillSecondary` 底 + 底部 3 DIP 指示条） |
| Image | ImageSource | null | 标签头左侧图标；为 null 时图标位折叠 |

样式基线：`MinWidth = 44`、`Height = TabStripHeight`（32）、`Padding = 12,0`、常态透明底、悬停 `SubtleFillTertiary`。

### FluentRibbonTabCollection / FluentRibbonGroupCollection

两个集合的类型成员同名同构：`Count`、索引器、`Add(元素)`（返回下标）、`Add(string)`（`Tabs.Add(text)` 建标签页、`Groups.Add(title)` 建分组，均返回新元素）、`Insert(int, 元素)`、`Remove(元素)`、`RemoveAt(int)`、`Clear()`、`Contains(元素)`、`IndexOf(元素)`（不存在返回 -1）、`GetEnumerator()`。索引器写入 `null` 时会换成新建的空元素。每次增删改都会走内部 `Bind`：`Tabs` 集合把每页的 `OwnerRibbon`、每组的 `OwnerRibbon`、每项的 `OwnerGroup` 一次补齐后再通知功能区重排；`Groups` 集合把每组的 `OwnerRibbon` 取宿主页的 `OwnerRibbon`（页尚未加入 `Tabs` 时为 null），再回填组内各项的 `OwnerGroup`。也就是说，先建好整棵树再一次性 `Tabs.Add(tab)` 与逐层增量添加，最终归属链一致。
