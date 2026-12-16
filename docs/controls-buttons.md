# 控件 · 按钮与基础

> Language: [English](en/controls-buttons.md) | 简体中文 <!--lang-->

本文覆盖 WpfUi.Common 中按钮家族(`FluentButton` 及其派生类)与轻量基础控件的属性、事件与用法,所有 API 均与 `WpfUi.Common.Controls` 命名空间下的源码一致,控件名与蓝本 WinformUi 的同名控件一一对应。

XAML 示例统一使用库的 XML 命名空间:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

`FluentButton`、`FluentToggleButton`、`FluentHyperlinkButton`、`FluentSplitButton`、`FluentDropDownButton`、`FluentProgressButton`、`FluentGotoTop`、`FluentButtonGroupItem`、`FluentShield`、`FluentTag` 都实现 `IAppearanceControl` 与 `IIconControl`,`ControlAppearance` 枚举固定九值:`Secondary`(默认中性填充)、`Primary`(强调色)、`Info`、`Success`、`Caution`、`Danger`、`Transparent`、`Dark`、`Light`。`Icon` 属性可直接写 `SymbolRegular` 成员名字符串(`Icon="Send24"`),也可赋 `IconElement`、`SymbolFilled` 或 `ImageSource`,由 `IconElement.CoerceIcon` 归一。

## FluentButton

Fluent 风格按钮,派生自 WPF 原生 `Button`,补齐蓝本 `FluentButton` 的九种外观、图标位与圆角;取色全部走主题令牌资源。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Appearance | ControlAppearance | Secondary | 外观语义,决定常态 / 悬停 / 按下 / 禁用整套取色 |
| Icon | IconElement(依赖属性登记为 object) | null | 文字左侧图标,可写符号名字符串;为 null 时图标位折叠 |
| CornerRadius | CornerRadius | new CornerRadius(4)(FluentMetrics.ControlCornerRadius) | 按钮圆角半径(DIP) |

继承自 `Button` 的 `Content`、`Command`、`CommandParameter`、`CommandTarget` 同样可用;样式给出的 `Padding` 为 `11,5,11,6`、`MinWidth` 32、`MinHeight` 为令牌 `ControlHeight`。

### 事件

无新增事件,使用继承的 `ButtonBase.Click`(RoutedEventHandler)与键盘 / 鼠标路由事件。

### 示例

```xml
<ui:FluentButton Content="确定" Appearance="Primary" Icon="Send24" Click="OnSend" />
```

```csharp
FluentButton sendButton = new FluentButton();
sendButton.Content = "发送";
sendButton.Appearance = ControlAppearance.Primary;
sendButton.Icon = SymbolRegular.Send24;
sendButton.Click += OnSend;
```

### 备注

- 构造函数会调用 `ApplicationThemeManager.EnsureInstalled` 并把 `AppearanceBehavior.ApplyAppearance` 置为 true,切主题时自动重取令牌,无需手动刷新。
- 未显式赋过 `Icon` 时文字不偏移:模板盯图标位的 `Visibility`,图标折叠时同时收掉 8 DIP 的间距。
- `Appearance` 变化后会调用受保护的虚方法 `OnAppearanceChanged(previous, current)`,派生控件据此同步附加取色(该类唯一公开扩展点为属性,方法为 protected)。

## FluentToggleButton

开关按钮(按下后保持选中态),派生自 WPF 原生 `ToggleButton`。对应蓝本同名控件;与蓝本不同的是它不继承 `FluentButton`,而是自带同名三项外观属性。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Appearance | ControlAppearance | Secondary | 按钮外观;`Secondary` 下选中态按强调色呈现 |
| Icon | IconElement(依赖属性登记为 object) | null | 文字左侧图标 |
| CornerRadius | CornerRadius | new CornerRadius(4) | 按钮圆角半径(DIP) |
| IsChecked | bool? | false | 继承自 `ToggleButton` 的选中状态 |

样式给出的 `Padding` 为 `11,5,11,6`、`MinWidth` 32、`MinHeight` 为 `ControlHeight`,外壳模板与普通按钮共用。

### 事件

蓝本命名的 `CheckedChanged`(`EventHandler`):`IsChecked` 属性变化后触发,派生类可覆写 `OnCheckedChanged(EventArgs)`。此外使用继承的 `Checked` / `Unchecked` / `Indeterminate`(均 RoutedEventHandler)与 `Click`。

### 示例

```xml
<ui:FluentToggleButton Content="固定到顶部" Icon="Pin24" Checked="OnPinChanged" Unchecked="OnPinChanged" />
```

```csharp
FluentToggleButton pinButton = new FluentToggleButton();
pinButton.Content = "固定到顶部";
pinButton.Icon = SymbolRegular.Pin24;
pinButton.Checked += OnPinChanged;
pinButton.Unchecked += OnPinChanged;

private void OnPinChanged(object sender, RoutedEventArgs e)
{
    FluentToggleButton source = (FluentToggleButton)sender;
    Topmost = source.IsChecked == true;
}
```

### 备注

- 实现 `ICheckableAppearanceControl`(该接口只暴露 `ControlAppearance Appearance` 与只读 `bool? IsChecked`)。
- 外观是"按钮"而非勾选框,适合工具栏开关场景。

## FluentHyperlinkButton

超链按钮,派生自 `FluentButton`:透明外观 + 手型光标 + 强调色文字,可选 `NavigateUri` 用系统默认方式打开地址。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| NavigateUri | string | string.Empty | 非空时点击后用系统默认方式打开该地址 |

构造函数用 `SetCurrentValue` 把 `Appearance` 置为 `Transparent`,因此 `Appearance` 仍可在 XAML 覆盖;同时设 `Cursor = Cursors.Hand`、`Padding = 8,4,8,4`。样式另给 `MinWidth` 0、`BorderThickness` 0、内容左对齐。

### 事件

无新增事件,使用继承的 `Click`。

### 示例

```xml
<ui:FluentHyperlinkButton Content="查看在线文档" NavigateUri="https://example.com/docs" />
<ui:FluentHyperlinkButton Content="打开设置页" Click="OnOpenSettings" />
```

### 备注

- 导航尽力而为:`Process.Start` 抛出的异常被吞掉,不会打断点击流程。
- 只想响应点击而不打开链接时,`NavigateUri` 留空并订阅 `Click`。

## FluentToggleSwitch

开关:40×20 胶囊轨道 + 滑动旋钮,轨道右侧文字随勾选切换。对应蓝本 `FluentToggleSwitch`,状态属性沿用 WPF 的 `IsChecked`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| OnContent | string | `UiText.Get("On")`：中文 `"开"`、其余 `"On"` | 勾选时轨道右侧显示的文字;空串时该段折叠。默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」。 |
| OffContent | string | `UiText.Get("Off")`：中文 `"关"`、其余 `"Off"` | 未勾选时轨道右侧显示的文字;空串时该段折叠。默认值同样按宿主 UI 文化取词。 |
| Content | object | null | 轨道左侧的说明文字(继承自 `ContentControl`) |
| IsChecked | bool? | false | 开关状态 |

公开常量:`FluentToggleSwitch.TrackWidth = 40`、`FluentToggleSwitch.TrackHeight = 20`。

### 事件

蓝本命名的 `CheckedChanged`(`EventHandler`):`IsChecked` 变化后触发,派生类可覆写 `OnCheckedChanged(EventArgs)`。此外使用继承的 `Checked` / `Unchecked` / `Click`。

### 示例

```xml
<ui:FluentToggleSwitch Content="开机启动" OnContent="开" OffContent="关" IsChecked="True" />
```

```csharp
FluentToggleSwitch startupSwitch = new FluentToggleSwitch();
startupSwitch.Content = "开机启动";
startupSwitch.OnContent = "开";
startupSwitch.OffContent = "关";
startupSwitch.IsChecked = true;
```

### 备注

- 轨道取色为 `ControlAltFillSecondaryBrush` / 悬停 `ControlAltFillTertiaryBrush` / 按下 `ControlAltFillQuarternaryBrush`,勾选后切 `AccentFillDefaultBrush`,全部来自主题令牌。
- 与 `FluentToggleButton` 的差别只在形态:一个是按钮壳,一个是胶囊轨道。

## FluentSplitButton

分段按钮,继承链 `FluentSplitButton → FluentFlyoutButton → FluentButton`。左半执行命令 / 触发 `Click`,右半 32 DIP 箭头区只展开浮层。对应蓝本 `FluentSplitButton`,浮层由 `ContextMenuStrip` 换成模板里的 `Popup`(`PART_Popup`)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Flyout | object | null | 点击箭头时展开的浮层内容,常放 `FluentMenu` 或面板 |
| FlyoutContentTemplate | DataTemplate | null | `Flyout` 放数据对象时使用的内容模板 |
| IsFlyoutOpen | bool | false | 浮层是否展开,默认双向绑定 |
| FlyoutPlacement | PlacementMode | PlacementMode.Bottom | 浮层相对按钮的摆放方向 |
| MaxFlyoutHeight | double | double.NaN | 浮层最大高度,NaN 表示不限、超出内部滚动 |
| FlyoutMatchesButtonWidth | bool | true | 浮层最小宽度是否跟随按钮宽度 |
| Appearance | ControlAppearance | Secondary | 继承 `FluentButton`,按钮配色 |
| Icon | IconElement(依赖属性登记为 object) | null | 继承 `FluentButton` |
| CornerRadius | CornerRadius | new CornerRadius(4) | 继承 `FluentButton` |

公开常量:`FluentFlyoutButton.ChevronHitZone = 32`(箭头热区宽度,DIP)。样式给出 `Padding = 11,5,40,6`、竖分割线(右留 32、上下各 6)与箭头字形 `&#xE70D;`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| FlyoutOpened | EventHandler | `IsFlyoutOpen` 变为 true 后触发 |
| FlyoutClosed | EventHandler | `IsFlyoutOpen` 变为 false 后触发 |

继承的 `Click` 只在主操作区触发:按在箭头热区时 `OnClick` 直接返回,`Click` 与 `Command` 都不执行(与蓝本一致)。

### 方法

| 方法 | 说明 |
| --- | --- |
| void OpenFlyout() | 展开浮层 |
| void CloseFlyout() | 收起浮层 |
| void ToggleFlyout() | 切换浮层开合 |

### 示例

```xml
<ui:FluentSplitButton Content="发送" Appearance="Primary" Icon="Send24" Click="OnSend">
    <ui:FluentSplitButton.Flyout>
        <StackPanel Margin="8">
            <ui:FluentMenuItem Header="稍后发送" />
            <ui:FluentMenuItem Header="标为重要" />
        </StackPanel>
    </ui:FluentSplitButton.Flyout>
</ui:FluentSplitButton>
```

### 备注

- 键盘:Esc 收起浮层,F4 展开 / 收起。
- 浮层已展开时,那一下点击被 `StaysOpen="False"` 的 Popup 吃掉用于收起,不会再判定箭头区。
- `Flyout` 在浮层展开期间被替换时,会先关后开一次以立刻呈现新内容。

## FluentDropDownButton

下拉按钮,同样继承 `FluentFlyoutButton`:整枚按钮都是热区,点击后展开浮层,主命令不吞。对应蓝本 `FluentDropDownButton`。

### 属性

与 `FluentSplitButton` 完全相同(`Flyout`、`FlyoutContentTemplate`、`IsFlyoutOpen`、`FlyoutPlacement`、`MaxFlyoutHeight`、`FlyoutMatchesButtonWidth` 加继承的 `Appearance` / `Icon` / `CornerRadius`),差别在样式:`Padding = 11,5,36,6`、右对齐箭头、无竖分割线。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| FlyoutOpened | EventHandler | 浮层展开后触发 |
| FlyoutClosed | EventHandler | 浮层收起后触发 |

继承的 `Click` 每次点击都会触发(先执行 `Command` / `Click`,再保证浮层展开)。

### 方法

`OpenFlyout()` / `CloseFlyout()` / `ToggleFlyout()`,同 `FluentSplitButton`。

### 示例

```xml
<ui:FluentDropDownButton Content="导出" Icon="Share24">
    <ui:FluentDropDownButton.Flyout>
        <ui:FluentMenu>
            <ui:FluentMenuItem Header="导出为 CSV" />
            <ui:FluentMenuItem Header="导出为 XLSX" />
        </ui:FluentMenu>
    </ui:FluentDropDownButton.Flyout>
</ui:FluentDropDownButton>
```

## FluentButtonGroup

分段按钮组,派生自 `ItemsControl`:若干互斥或可叠加的段画在一枚 Fluent 壳子里。对应蓝本 `FluentButtonGroup`(那边整条自绘,这里用真正的 `ItemsControl` + `FluentButtonGroupPanel`)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectionMode | FluentButtonGroupSelectionMode | Single | 点击语义;切换时清空已有选中 |
| Appearance | ControlAppearance | Primary | 选中段的配色,下发给每个段 |
| CornerRadius | CornerRadius | new CornerRadius(4) | 外壳圆角,同时只给首尾段保留外侧圆角 |
| Gap | double | 1(FluentButtonGroup.SegmentGap) | 相邻段之间的间距(DIP),负值与非有限值按 0,上限 `MaxGap` = 4096(强制回调,`FluentButtonGroupPanel.Gap` 同规则) |
| SelectedIndex | int | -1 | 焦点段下标,-1 无选中;越界自动收敛,默认双向绑定 |
| SelectedItem | object | null | 选中段对应的数据项,默认双向绑定 |
| SelectedValue | object | null | 选中段按 `ValueMemberPath` 取出的值,默认双向绑定 |
| ValueMemberPath | string | string.Empty | 取值属性路径,等价蓝本的 `ValueMember` |
| ValueMember | string | string.Empty | 蓝本同名兼容别名,底层即本控件的 `ValueMemberPath`(主用法仍是原生名)。本控件自己维护 `SelectedValue`,所以它**不映射到原生的 `SelectedValuePath`**,那是单选 `Selector` 的口径,与这里的多值选中不符 |
| TextSelector | Func&lt;object, string&gt; | null | 代码侧段文字选择器,非空时覆盖 `DisplayMemberPath` / `ItemTemplate` 的取字方式 |
| Items | ItemCollection | — | 继承 `ItemsControl.Items`;XAML 里直接写子元素,数据项会自动套上 `FluentButtonGroupItem` 段容器 |
| ItemsSource | IEnumerable | null | 继承 `ItemsControl.ItemsSource`,数据源形式的段 |
| DataSource | object | null | 蓝本同名兼容别名:set 时按蓝本语义展平后写进 `ItemsSource`,get 返回当初赋的原始对象(不是 `ItemsSource`);普通 `IEnumerable`、`IListSource`、DataTable / DataSet(配 `DataMember`)都吃,本库不引 `System.Data`,靠反射展开。主用法仍是 `ItemsSource` |
| DataMember | string | string.Empty | 蓝本同名兼容别名:数据源是 DataSet 时要用的表名,改动即按新表名重新解析一次 |
| DisplayMemberPath | string | null | 继承 `ItemsControl.DisplayMemberPath`,取段文字的属性路径 |
| DisplayMember | string | string.Empty | 蓝本同名兼容别名,底层即原生 `DisplayMemberPath`(主用法仍是原生名);优先级低于 `TextSelector` |
| ActiveIndices | IEnumerable&lt;int&gt; | — | 只读,当前选中段下标(按顺序) |
| ActiveItems | IList | — | 只读,选中段对应的数据项 |

公开常量:`ShellPadding = 3`、`SegmentGap = 1`、`MinimumSegmentWidth = 56`、`SegmentHorizontalMargin = 14`、`MaxGap = 4096`。样式给外壳 `Padding = 3`、`MinHeight = 36`、`Gap = 1`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| SelectedIndexChanged | EventHandler | `SelectedIndex` 变化后触发 |
| ItemClicked | EventHandler&lt;FluentButtonGroupItemEventArgs&gt;(路由事件,冒泡) | 点击某段或键盘回车 / 空格触发该段后冒泡;参数含 `Index`(int)与 `Item`(object) |

### 方法

| 方法 | 说明 |
| --- | --- |
| bool GetItemActive(int index) | 该段是否处于选中态,越界返回 false |
| void SetItemActive(int index, bool value) | 代码设置某段选中态;`index` 越界抛 `ArgumentOutOfRangeException` |
| void ClearActive() | 清空所有选中段(等价 `SelectedIndex = -1`) |

### 示例

```xml
<ui:FluentButtonGroup SelectedIndex="0" SelectedIndexChanged="OnAlignChanged">
    <ui:FluentButtonGroupItem Content="左对齐" />
    <ui:FluentButtonGroupItem Content="居中" />
    <ui:FluentButtonGroupItem Content="右对齐" />
</ui:FluentButtonGroup>

<ui:FluentButtonGroup x:Name="ViewGroup"
                      SelectionMode="Multiple"
                      Appearance="Primary"
                      ItemsSource="{Binding ViewModes}"
                      DisplayMemberPath="Name"
                      ValueMemberPath="Id"
                      SelectedValue="{Binding CurrentView}" />
```

```csharp
FluentButtonGroup group = new FluentButtonGroup();
group.SelectionMode = FluentButtonGroupSelectionMode.Single;
group.Appearance = ControlAppearance.Primary;
group.TextSelector = delegate(object item) { return item.ToString(); };
group.Items.Add("日");
group.Items.Add("周");
group.SelectedIndex = 0;
```

### 备注

- 未选中段固定按 `Transparent` 取色(常态透明、悬停 `SubtleFillSecondaryBrush`、按下 `SubtleFillTertiaryBrush`),选中段继承 `Appearance`;与蓝本唯一差别是 `Appearance = Secondary` 的选中段按库内规则等同强调色。
- 段容器是 `FluentButtonGroupItem`(一枚 `FluentToggleButton`),可单独使用,公开 `Select()` / `Deselect()` 与只读 `OwnerGroup`。
- 键盘:左 / 右移动焦点段,回车 / 空格切换当前焦点段。
- 排布面板 `FluentButtonGroupPanel` 按内容宽度排开,有余量按比例摊分、装不下则等分压缩。

## FluentProgressButton

既是按钮又是进度条,派生自 `FluentButton`:进度态在圆角外壳底部画一条进度带并屏蔽点击。对应蓝本 `FluentProgressButton`,外壳复用同一模板,进度带落在预留的 `PART_Progress` 上。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsProgressing | bool | false | 是否处于进度态,为真时 `Click` 与 `Command` 不执行 |
| ProgressStyle | FluentProgressStyle | FluentProgressStyle.Continuous | Continuous 按比例填充,Cyclic 循环滑过 |
| ProgressValue | double | 0.0 | 当前进度值,自动夹取到 `0..ProgressMaximum`;NaN 与无穷退回上一值(回退走 `SetCurrentValue`,双向绑定不断) |
| ProgressMaximum | double | 100.0 | 进度总量,非正值与非有限值一律回写为 1(与蓝本一致:总量最小为 1,任何正值即满格) |
| ProgressThickness | double | 3(FluentProgressButton.DefaultProgressThickness) | 进度带粗细,下限 1 |
| Fraction | double | — | 只读,当前占比 0~1,总量非法时按 0 |

继承 `FluentButton` 的 `Appearance`、`Icon`、`CornerRadius`。公开常量:`CyclicFraction = 0.34`、`CyclicSeconds = 2.68`、`DefaultProgressThickness = 3`。

### 事件

无新增事件;进度态下继承的 `Click` 被屏蔽。

### 方法

| 方法 | 说明 |
| --- | --- |
| void StartProgress() | 进入进度态并把 `ProgressValue` 清零 |
| void StopProgress() | 退出进度态并把 `ProgressValue` 清零 |
| void Increment(double value) | 在当前进度上累加,超出总量按总量截断 |

### 示例

```xml
<ui:FluentProgressButton x:Name="UploadButton"
                         Content="上传"
                         Appearance="Primary"
                         Icon="CloudArrowUp24"
                         ProgressStyle="Continuous"
                         ProgressMaximum="100"
                         Click="OnUploadClick" />
```

```csharp
private void OnUploadClick(object sender, RoutedEventArgs e)
{
    UploadButton.StartProgress();
    UploadButton.Increment(25);
    UploadButton.StopProgress();
}
```

### 备注

- `Continuous` 态只要 `ProgressValue > 0` 就画进度带,不必先进入进度态(蓝本同款语义)。
- 进度带取色随外观:Primary 用 `TextOnAccentPrimaryBrush`,其余用 `SystemAccentColorPrimaryBrush`。
- `Cyclic` 无数值可依,未进入进度态时动画彻底停止。

## FluentLabel

文本标签,派生自 `TextBlock` 以保留 `Text` 属性名。对应蓝本 `FluentLabel`:默认取次级文字色,禁用时自动转灰。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| UseSecondaryColor | bool | true | true 取次级文字色,false 取主文字色;禁用时始终取禁用文字色 |

继承 `TextBlock` 的 `Text`、`TextWrapping`、`FontSize` 等。构造函数把 `FontFamily` / `FontSize` 引用登记为 `UiTextFontFamily` / `BodyFontSize`。

### 事件

无新增事件。

### 示例

```xml
<ui:FluentLabel Text="收件箱" UseSecondaryColor="False" FontSize="16" />
<ui:FluentLabel Text="次要说明文字,禁用后自动转灰。" TextWrapping="Wrap" />
```

### 备注

- 前景色按 `TextFillPrimaryBrush` / `TextFillSecondaryBrush` / `TextFillDisabledBrush` 三个令牌切换;手工赋过 `Foreground` 就交还控制权,与按钮的"显式赋值优先"一致。

## FluentSeparator

分隔线,派生自 WPF 原生 `Separator`,给出可独立使用的横线与竖线(原生 `Separator` 只在菜单 / 工具条有外观)。对应蓝本 `FluentSeparator`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | Orientation | Orientation.Horizontal | 线条方向;垂直时控件宽 1、`MinHeight` 20 |
| Background | Brush | 样式给出 `DividerStrokeDefaultBrush` | 线身颜色 |

静态构造把 `Focusable` 元数据改为 false,分隔线不进入 Tab 顺序。

### 事件

无事件。

### 示例

```xml
<ui:FluentSeparator Margin="0,12" />

<ui:FluentToolBar>
    <ui:FluentButton Content="复制" Icon="Copy24" />
    <ui:FluentSeparator Orientation="Vertical" Margin="6,4" />
    <ui:FluentButton Content="删除" Icon="Delete24" />
</ui:FluentToolBar>
```

### 备注

- 线画在模板中央,控件本身可以留出布局空间;水平时高度 1、垂直时宽度 1,均由样式触发器给出。

## FluentShield

盾牌徽标:两段式状态横幅,左段 `Subject` 说明报的是什么、右段 `Status` 给结论,右段配色由 `Appearance` 决定。派生自 `ButtonBase`,因此可点击(蓝本是不可交互的自绘标签)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Subject | string | "build" | 左段文字:被报告的对象 |
| Status | string | "passing" | 右段文字:结论,也是 `DefaultProperty` |
| Text | string | 同 `Status` | 蓝本同名兼容别名:蓝本明确把它写成 `Status` 的别名(蓝本继承自控件基类的 `Text`),读写都转接 `Status`,即右段结论文字。带 `[Browsable(false)]` + `DesignerSerializationVisibility.Hidden`,不进属性面板;主用法仍是 `Status` |
| Icon | IconElement(依赖属性登记为 object) | null | 画在最左的图标;蓝本默认带盾牌字形,这里默认留空 |
| Appearance | ControlAppearance | Success | 右段配色:Danger 严重、Caution 注意、Success 成功、Primary / Secondary 强调、Info 信息,其余中性强填充 |
| CornerRadius | double | 4(FluentMetrics.ControlCornerRadius) | 整枚胶囊圆角,模板按左右各圆一半 |

继承 `ButtonBase` 的 `Command`、`CommandParameter`、`Background`(样式给 `SubtleFillSecondaryBrush`)、`Padding`(样式给 `8,0`)。

### 事件

无新增事件,使用继承的 `ButtonBase.Click`。

### 示例

```xml
<ui:FluentShield Subject="build" Status="passing" Appearance="Success" />
<ui:FluentShield Subject="coverage" Status="86%" Appearance="Info" Icon="Shield24" />
```

```csharp
FluentShield shield = new FluentShield();
shield.Subject = "build";
shield.Status = "failing";
shield.Appearance = ControlAppearance.Danger;
shield.Click += OnShieldClick;
```

### 备注

- `ButtonBase.Content` 在本控件模板里不渲染,结论文字一律写 `Status`。
- 悬停 / 按下用一条盖住整枚胶囊的半透明遮罩,深浅主题都可见。
- `FluentShieldSegmentCornerRadiusConverter` 把 `CornerRadius` 拆成分段圆角(参数 `Left` 只圆左两角、`Right` 只圆右两角、缺省四角全圆),公开只因为 XAML 模板要实例化它;类型上已标 `[Browsable(false)]` + `[EditorBrowsable(Never)]`,属框架内部支撑件,不要在业务代码里直接使用。

## FluentGotoTop

滚动跳转按钮,派生自 `FluentButton`:每次点击按 `Step` 的距离把目标 `ScrollViewer` 平滑挪动一段。对应蓝本 `FluentGotoTop`(那边用 WinForms `Timer` 推 `AutoScrollPosition` / 滚轮消息)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Target | ScrollViewer | null | 要滚动的目标;留空按"标记容器 → 祖先容器"自动查找 |
| Step | double | 96(FluentGotoTop.DefaultStep) | 单次滚动距离(DIP),小于 1 按 1 |
| Duration | int | 220(FluentGotoTop.DefaultDuration) | 滑行时长(毫秒),0 表示一次跳到位,负值按 0 |
| Direction | FluentGotoTopDirection | FluentGotoTopDirection.Up | 滚动方向;内置箭头图标会随方向换字形 |
| IsScrolling | bool | false | 只读,是否有一次滑行正在跑 |
| Appearance | ControlAppearance | Secondary | 继承 `FluentButton`;本类不改写 `DefaultStyleKey`,直接沿用按钮样式 |
| Icon | IconElement | SymbolRegular.ArrowUp24 | 继承 `FluentButton`,构造时用 `SetCurrentValue` 置默认向上箭头 |
| CornerRadius | CornerRadius | new CornerRadius(4) | 继承 `FluentButton` |

附加属性:`FluentGotoTop.IsGotoTopTarget`(bool,默认 false),标在 `ScrollViewer` 上把它指定为默认滚动目标,读写用静态方法 `GetIsGotoTopTarget` / `SetIsGotoTopTarget`。公开常量:`DefaultStep = 96`、`DefaultDuration = 220`、`TickInterval = 15`。

### 事件

无新增事件,使用继承的 `Click`(点击即滚动一次)。

### 方法

| 方法 | 说明 |
| --- | --- |
| void PerformGoto() | 按 `Step` 与 `Direction` 滚动一次;找不到目标容器时什么都不做 |
| static bool GetIsGotoTopTarget(DependencyObject) | 读取元素上的目标标记 |
| static void SetIsGotoTopTarget(DependencyObject, bool) | 写入元素上的目标标记 |

### 示例

```xml
<Grid>
    <ScrollViewer x:Name="ContentScroller"
                  ui:FluentGotoTop.IsGotoTopTarget="True"
                  VerticalScrollBarVisibility="Auto" />
    <ui:FluentGotoTop Direction="Up"
                      Step="96"
                      Duration="220"
                      HorizontalAlignment="Right"
                      VerticalAlignment="Bottom"
                      Margin="16" />
</Grid>
```

```csharp
FluentGotoTop gotoTop = new FluentGotoTop();
gotoTop.Target = ContentScroller;
gotoTop.Direction = FluentGotoTopDirection.Down;
gotoTop.PerformGoto();
```

### 备注

- 目标解析顺序:显式 `Target` → 向上遇到的带标记 `ScrollViewer` → 全树第一个带标记的 `ScrollViewer`(遍历上限 512 个节点)→ 最近的祖先 `ScrollViewer`。
- 滑行按 15 毫秒节拍的三次缓出曲线推进,改写 `ScrollViewer.ScrollToVerticalOffset`;控件 `Unloaded` 时自动停表。

## FluentAnchor

锚定容器,派生自 `Decorator`:把唯一子元素按"可用面积的相对坐标"摆放,(0,0) 左上、(1,1) 右下。对应蓝本 `FluentAnchor`(那边是只认第一个子控件的 `Panel`)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| RelativePosition | Point | new Point(0.5, 0.5) | 子元素相对坐标,两个分量各取 0~1,越界值夹取 |
| Child | UIElement | null | 继承 `Decorator` 的唯一子元素 |

### 事件

无事件、无公开方法(布局由 `MeasureOverride` / `ArrangeOverride` 完成)。

### 示例

```xml
<ui:FluentAnchor RelativePosition="1, 1" Margin="16">
    <ui:FluentGotoTop Direction="Up" />
</ui:FluentAnchor>
```

### 备注

- 子元素按不受限尺寸测量,本控件在有限面积内铺满、未受限时退化为子元素自然尺寸;越出左上角的部分夹回 0。

## FluentTag

标签芯片,派生自 `ContentControl`:一枚圆角小胶囊,`Content` 即文字,可带前置图标与右侧「×」移除按钮。对应蓝本 `FluentTag`(那边是 owner-draw,宽度靠 `SizeToContent` 手算)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | object | null | 芯片文字或任意内容 |
| Text | string | ""(内容非字符串时取其 `ToString()`) | 蓝本同名兼容别名:按字符串读写 `Content` 的别名。`Content` 为 null 给空串,非字符串内容走 `ToString()`;赋值直接写回 `Content`(用 `SetCurrentValue`,不破坏外部绑定)。放图像源一类富内容仍用原生 `Content`,主用法也是 `Content` |
| Icon | IconElement | null | 前置图标,可写符号名字符串 |
| Appearance | ControlAppearance | Secondary | 配色外观,走库统一的外观令牌矩阵 |
| CanRemove | bool | true | 是否显示「×」并允许按钮 / Delete 键移除 |
| CornerRadius | double | 4(FluentMetrics.ControlCornerRadius) | 圆角半径,负值按 0 |
| SurfaceCornerRadius | CornerRadius | new CornerRadius(4) | 只读、`[Browsable(false)]`,供模板绑定的圆角结构体 |
| IsPressed | bool | false | 只读、`[Browsable(false)]`,主体是否被按住 |

公开常量:`PartRemoveButton = "PART_RemoveButton"`、`TagHeight = 26`、`RemoveButtonWidth = 18`、`IconSpacing = 4`。样式给 `MinHeight` 26、`Padding = 8,0,2,0`、手型光标。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| TagClicked | EventHandler | 点击芯片主体(「×」之外)后触发;`DefaultEvent` |
| Removing | EventHandler&lt;FluentTagCancelEventArgs&gt; | 移除前触发;参数含 `Tag`,置 `Cancel` 可取消本次移除 |
| Removed | EventHandler | 芯片已从宿主上摘除后触发 |

### 方法

| 方法 | 说明 |
| --- | --- |
| void RequestRemove() | 抛 `Removing`,未取消就把自己从宿主摘掉并抛 `Removed` |

### 示例

```xml
<ui:FluentTag Content="已归档" Icon="Tag24" Appearance="Info" TagClicked="OnTagClicked" />
<ui:FluentTag Content="只读标签" CanRemove="False" />
```

```csharp
FluentTag tag = new FluentTag();
tag.Content = "急件";
tag.Appearance = ControlAppearance.Caution;
tag.Icon = SymbolRegular.Warning24;
tag.Removing += OnTagRemoving;

private void OnTagRemoving(object sender, FluentTagCancelEventArgs e)
{
    e.Cancel = e.Tag == LockedTag;
}
```

### 备注

- 摘除顺序:最近的 `FluentTagContainer` → 承载它的 `ItemsControl` → 直接视觉父面板 → 内容为自身的 `ContentControl`。
- 按下态在表面叠一层 `ControlAltFillQuarternaryBrush` 蒙版;键盘 Delete / Backspace 在 `CanRemove` 为 true 时直接摘掉当前芯片。
- 容器级策略只会覆盖没有自己设过 `CanRemove` 的芯片。

## FluentTagContainer

标签容器,派生自 `Control`:承载若干 `FluentTag` 并按可用宽度自动换行,可设行数上限,超出部分折成末尾的「+N」溢出芯片。对应蓝本 `FluentTagContainer`(那边直接继承 `Panel` 在 `OnLayout` 里手排)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | ObservableCollection&lt;FluentTag&gt; | 空集合 | 只读依赖属性,同时是 `ContentProperty`,XAML 里直接写子元素 |
| Tags | ReadOnlyCollection&lt;FluentTag&gt; | — | 蓝本同名兼容别名:`Items` 的只读视图(蓝本同样是 `ReadOnlyCollection`)。每次取用现包一层包装,内容始终跟 `Items` 同步;增删仍走 `AddTag` / `RemoveTag` / `ClearTags` 或直接改 `Items`,这样容器才来得及重排并抛 `TagAdded` / `TagRemoved`。主用法仍是 `Items` |
| ItemsSource | IEnumerable | null | 数据源形式的芯片,赋值即覆盖 `Items` |
| Gap | double | 6(FluentTagContainer.DefaultGap) | 芯片之间的水平 / 垂直间距,非有限值与负值按 0,上限 `MaxGap` = 4096(强制回调,`FluentTagPanel.Gap` 同规则) |
| MaxRows | int | 0 | 行数上限,0 表示全部显示;负值按 0 |
| CanRemoveTags | bool | true | 容器级移除策略,只下发给未自设 `CanRemove` 的芯片 |
| IsOverflowExpanded | bool | false | 溢出芯片是否处于展开态;展开时全部芯片可见,「+N」变「-N」 |
| LayoutItems | ObservableCollection&lt;FluentTag&gt; | — | 只读、`[Browsable(false)]`,实际参与换行的集合 |
| OverflowTag | FluentTag | 内容为 "+1" 的芯片 | 只读、`[Browsable(false)]`,容器自用的溢出芯片 |
| HiddenCount | int | 0 | 只读、`[Browsable(false)]`,当前被折起来的数量 |

公开常量:`PartHost = "PART_Host"`、`DefaultGap = 6`、`MaxGap = 4096`。

### 事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| TagAdded | EventHandler&lt;FluentTagEventArgs&gt; | 芯片加入容器后触发;参数含 `Tag` |
| TagRemoved | EventHandler&lt;FluentTagEventArgs&gt; | 芯片离开容器后触发,`DefaultEvent` |
| OverflowClicked | EventHandler | 点击「+N」溢出芯片时触发,容器随后自行切换展开 / 收回 |

### 方法

| 方法 | 说明 |
| --- | --- |
| FluentTag AddTag(FluentTag tag) | 加入一枚芯片并返回它;`tag` 为 null 抛 `ArgumentNullException` |
| FluentTag AddTag(string text) | 以一段文字新建芯片并加入,返回新芯片 |
| void RemoveTag(FluentTag tag) | 摘掉一枚芯片:先抛容器 `TagRemoved`,再抛芯片 `Removed` |
| void ClearTags() | 清空全部芯片(溢出芯片不受影响) |

### 示例

```xml
<ui:FluentTagContainer MaxRows="2" Gap="6" TagRemoved="OnTagRemoved">
    <ui:FluentTag Content="WPF" />
    <ui:FluentTag Content="Fluent" Appearance="Primary" />
    <ui:FluentTag Content="只读" CanRemove="False" />
</ui:FluentTagContainer>
```

```csharp
FluentTagContainer container = new FluentTagContainer();
container.MaxRows = 1;
container.CanRemoveTags = false;
container.AddTag("标签一");
container.AddTag("标签二");
```

### 备注

- 换行由 `FluentTagPanel` 承担,其 `Gap` / `MaxRows` / `IsExpanded` / `OverflowElement` 四个属性由容器模板绑定下发,业务代码一般不直接实例化。
- 溢出芯片本身就是一枚 `FluentTag`(`CanRemove = false`),不进对外集合。
- 蓝本的 `DataMember` / `GetPreferredSize` 未移植:数据源由 WPF 绑定层解析,尺寸交给模板的自然测量。
