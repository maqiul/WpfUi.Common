# 控件 · 进度与反馈

> Language: [English](en/controls-feedback.md) | 简体中文 <!--lang-->

本篇介绍 WpfUi.Common 中用于向用户传达状态与结果的控件：`FluentProgressBar`、`FluentProgressRing`、`FluentStepBar`、`FluentTaskbarProgress`、`FluentInfoBar`、`FluentBadge`、`FluentInfoBadge`、`FluentSnackbar`、`FluentErrorProvider`、`FluentLoadingScreen`、`FluentChatBubble`、`FluentEmptyState`、`FluentSkeleton`。

- 本篇的纯展示控件不参与焦点：`FluentEmptyState`、`FluentInfoBadge`、`FluentInfoBar`、`FluentProgressBar`、`FluentProgressRing`、`FluentStepBar` 与 `FluentCard` 同口径，`Focusable` / `IsTabStop` 均为 False（蓝本是 Panel / Label 语义）；`FluentShield` 派生自 `ButtonBase`，照常可聚焦。
- 所有类型位于命名空间 `WpfUi.Common.Controls`，程序集 `WpfUi.Common`。XAML 前缀统一用：

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

- 配色全部走主题令牌（`DynamicResource`），随 `ApplicationThemeManager` 当前主题（`Light` / `Dark` / `System`）自动切换；控件构造时都会调用 `ApplicationThemeManager.EnsureInstalled(this)` 把自己登记进主题体系，无需额外接线。
- 度量令牌来自 `WpfUi.Common.Theming.FluentMetrics`：本篇涉及的有 `ControlCornerRadius` = 4（信息条外壳）、`OverlayCornerRadius` = 8（消息条、对话框类浮层）。需要说明的是，本篇控件的**动画时长并不取自动效令牌**（`FastAnimationDuration` 90 / `MediumAnimationDuration` 170 / `SlowAnimationDuration` 250 毫秒在代码里由 `FluentToast`、`FluentCoverView` 等控件使用），而是写死在控件常量或模板里：进度环一整圈 `FluentProgressRing.RotationSeconds` = 1.5 秒（模板 `Duration="0:0:1.5"`），进度条不定态一次扫过 `FluentProgressBar.IndeterminateSeconds` = 1.2 秒。
- 样式定义分布在 `Themes/Controls/FluentProgress.xaml`（进度条、进度环）、`FluentFeedback.xaml`（信息条、徽标、信息徽标、消息条、空状态）、`FluentDialogs.xaml`（加载遮罩）。`Themes/Controls/FluentNotification.xaml` 里没有本篇控件的样式，它承载的是通知宿主 `FluentToastHost` 与抽屉 `FluentDrawer`（与消息条同属瞬时反馈，版式可互为参照）。`FluentStepBar` 在上述字典中没有样式，`FluentSkeleton` 也没有（两者与 `FluentChatBubble` 一样是 `OnRender` 自绘控件），`FluentChatBubble` 的样式在 `FluentMedia.xaml` 中只设了 `SnapsToDevicePixels`。
- 示例代码省略 `using` 行；C# 示例请引入 `System`、`System.Windows`、`System.Windows.Controls`、`WpfUi.Common.Controls`、`WpfUi.Common.Theming` 等命名空间。

## FluentProgressBar

Fluent 进度条：4 像素高的圆角轨道加强调色进度块，支持确定进度与不确定（滑块循环扫过）两种模式。类直接继承 WPF 的 `System.Windows.Controls.Primitives.RangeBase`，因此 `Minimum` / `Maximum` / `Value` 的钳制与 `ValueChanged` 都是原生行为。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0 | 进度范围下限。继承自 `RangeBase`，本控件覆写其元数据（默认 0）并挂上重绘几何的回调。 |
| Maximum | double | 100 | 进度范围上限。继承自 `RangeBase` 的默认值 1 被本控件覆写为 100，与 WinformUi 的百分比刻度对齐。 |
| Value | double | 0 | 当前进度。继承自 `RangeBase`，自动钳制到 `[Minimum, Maximum]`，变化时触发 `ValueChanged`。 |
| IsIndeterminate | bool | false | 不确定态。为 true 时忽略 `Value`，宽度为轨道 35% 的滑块从左向右循环扫过（1.2 秒一趟，`RepeatBehavior.Forever`）；改回 false 时动画停止、进度块回到按 `Value` 填充。 |
| Fraction | double | —（只读） | 当前值在 `Minimum..Maximum` 中的占比（0~1），范围非法（`Maximum <= Minimum`）时按 0 处理。标注 `[Browsable(false)]`，供绑定取值用。 |

另有三个公开常量：`TrackHeight` = 4（轨道高度，模板用 `{x:Static ui:FluentProgressBar.TrackHeight}` 引用）、`IndeterminateFraction` = 0.35、`IndeterminateSeconds` = 1.2。

### 事件

本控件没有自己声明的公开事件。数值变化用继承来的 `RangeBase.ValueChanged`（`RoutedPropertyChangedEventHandler<double>`）。

### 示例

```xml
<ui:FluentProgressBar Value="60" Minimum="0" Maximum="100" />

<ui:FluentProgressBar Width="320" Height="8"
                      IsIndeterminate="True" />

<ui:FluentProgressBar Width="320"
                      Value="{Binding DownloadPercent, Mode=TwoWay}"
                      Maximum="100" />
```

```csharp
FluentProgressBar progress = new FluentProgressBar
{
    Width = 320,
    Minimum = 0,
    Maximum = 100,
    Value = 40
};
panel.Children.Add(progress);

// 任务进度未知时切到不确定态
progress.IsIndeterminate = true;

// 拿到进度后切回确定态
progress.IsIndeterminate = false;
progress.Value = 75;

progress.ValueChanged += OnProgressValueChanged;

private void OnProgressValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    double percent = e.NewValue;
}
```

### 备注

- 显示/隐藏由布局决定，控件本身没有可见性开关；模板是 `Grid` 里两个 `Border`（`PART_Track` 轨道、`PART_Indicator` 进度块），二者高度都取 `TrackHeight` = 4 并在控件内垂直居中，圆角给到 1000 由 WPF 夹成半高胶囊。加大 `Height` 只会增加留白，不会加粗轨道；样式给的 `MinHeight` 是 8。
- 宽度不靠转换器：`OnApplyTemplate` / `ValueChanged` / `SizeChanged` 都会走内部 `RefreshGeometry()`，按占比直接给 `PART_Indicator.Width` 下发数值，因此**必须先有模板部件**才有绘制结果。
- 轨道底色 `ControlStrongStrokeDefaultBrush`，进度块 `SystemAccentColorPrimaryBrush`。禁用（`IsEnabled = false`）时整条模板 `Opacity` 降到 0.45，只显轨道与淡出的进度块。
- 不确定态的尺寸重算做了防抖：轨道宽度的起止位置变化小于 0.5 DIP 时不重启动画，避免每次布局把滑块拽回起点跳一下。

## FluentProgressRing

Fluent 进度环：用虚线数组在整圈描边上截出 270°（`ArcSweep` = 0.75）的强调色圆弧，整圈匀速旋转，表示"正在处理、进度未知"。类继承 `System.Windows.Controls.Control`，样式在 `FluentProgress.xaml`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsActive | bool | true | 是否正在转。为 true 时模板触发器启动 `PART_Ring` 的旋转 Storyboard；为 false 时停止动画，并把 `PART_Ring` 的 `Visibility` 设为 `Collapsed`（只有环本身不绘制，控件仍按原尺寸占位）。 |

无公开的数值进度属性——本控件只有不确定态。需要百分比请用 `FluentProgressBar`。

公开常量：`DefaultSize` = 32（尺寸未定时用于测量的边长）、`MinStrokeThickness` = 2（描边下限）、`ArcSweep` = 0.75、`RotationSeconds` = 1.5。

### 事件

无自己声明的公开事件或方法。

### 示例

```xml
<ui:FluentProgressRing Width="48" Height="48" IsActive="True" />

<ui:FluentProgressRing Width="32" Height="32"
                       IsActive="{Binding IsBusy}" />
```

```csharp
FluentProgressRing ring = new FluentProgressRing { Width = 48, Height = 48 };
panel.Children.Add(ring);

// 工作完成后停转（环收起，控件仍按 Width / Height 占位）
ring.IsActive = false;
```

### 备注

- 样式预设 `Width` / `Height` 均为 32、`Focusable` = False；模板只有一个居中的 `Ellipse`（`PART_Ring`），描边色 `SystemAccentColorPrimaryBrush`，`StrokeDashCap` 为 Round。
- 弧的粗细随尺寸自适应：`max(2, min(ActualWidth, ActualHeight) / 10)`，随后按 `尺寸 - 粗细` 反推 `Ellipse` 的实际宽高，再换算出虚线段长度。尺寸变化通过 `SizeChanged` 重新计算。
- `IsActive = false` 只把环收掉，控件仍按 `Width` / `Height` 占位（模板触发器折叠 `PART_Ring`）——蓝本的进度环停转后尺寸同样不变，占位稳定可避免布局在忙/闲之间跳动。要连占位一起收掉，请改本控件的 `Visibility` 为 `Collapsed`。
- 禁用时模板把 `Opacity` 降到 0.45，动画仍按 `IsActive` 决定。

## FluentStepBar

Fluent 步骤条：编号圆标 + 连接线，每步带标题与可选说明行，用于向导、分页表单、流水线等"离散的当前第几步"。类继承 `Control`，绘制走 `OnRender`，取色全部来自当前调色板，主题切换时自动重绘。类上标注 `[DefaultProperty("StepIndex")]`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Steps | `ObservableCollection<string>` | 空集合 | 每步标题，按顺序填写。不是依赖属性，是构造函数持有的集合；增删改会触发 `InvalidateMeasure` + `InvalidateVisual` 自动重绘。XAML 里可用 `<ui:FluentStepBar.Steps><sys:String>…</sys:String></ui:FluentStepBar.Steps>` 追加。 |
| Descriptions | `ObservableCollection<string>` | 空集合 | 与 `Steps` 按索引对齐的第二行说明，同样自动重绘；某步缺项则该步不画说明。 |
| StepIndex | int | 0 | 当前步的零基索引。索引小于它的步骤按"已完成"绘制（圆标内换成勾形）。元数据带 `AffectsRender`。 |
| Status | `FluentStepStatus` | Progress | 当前步的标注方式，同时影响连线填充，见枚举表。元数据带 `AffectsRender`。 |
| Orientation | `FluentStepBarOrientation` | Horizontal | 排列方向；变化时同时 `InvalidateMeasure` 与重绘。 |
| ShowDescriptions | bool | true | 是否绘制说明行；为 false 时即使 `Descriptions` 有内容也不画，横向默认高度也随之减少 16。 |
| Count | int | —（只读） | 步骤数，按 `max(1, Steps.Count)` 计算，供外部做"下一步"边界判断。标注 `[Browsable(false)]`。 |

步骤集合在蓝本里是 `FluentStepCollection`（`StringCollection` 子类，构造器 `internal`，靠宿主传入的重绘委托在 `Add` / `AddRange` / 索引赋值里回写控件），本库改用 `ObservableCollection<string>`：`CollectionChanged` 覆盖同样的「改了就重绘」契约，XAML 能逐项追加，宿主也能整体替换集合实例。

公开常量：`MarkerSize` = 28（圆标直径）、`MarkerFontSize` = 11（勾形基准字号，实际取 0.75 倍）、`PreferredWidth` = 520、`PreferredHeight` = 92。

`FluentStepStatus` 枚举（定义于 `WpfUi.Common.Controls`）：

| 值 | 含义 |
| --- | --- |
| Progress | 当前步进行中：圆标为强调色实心 + 序号，连线只填充到当前步之前。 |
| Success | 整条流程成功走完：所有圆标（含当前步）按已完成绘制，连线整条填充。 |
| Error | 当前步失败：仅当前圆标换成 `SystemFillCritical` 底 + 白色序号，之前的步骤仍为已完成。 |

`FluentStepBarOrientation` 枚举：

| 值 | 含义 |
| --- | --- |
| Horizontal | 自左向右，标题居中在圆标下方，说明再往下 18 像素。 |
| Vertical | 自上而下，标题左对齐在圆标右侧。 |

### 事件

无自己声明的公开事件。控件不处理鼠标，点某个步骤不会产生跳转；需要"点第几步跳第几步"请在外部放按钮或自行命中测试后写 `StepIndex`。

### 示例

```xml
<!-- 隐式集合写法需要额外声明 xmlns:sys="clr-namespace:System;assembly=mscorlib" -->
<ui:FluentStepBar x:Name="WizardSteps"
                  Width="620" Height="92"
                  StepIndex="1"
                  Status="Progress"
                  Orientation="Horizontal"
                  ShowDescriptions="True">
    <ui:FluentStepBar.Steps>
        <sys:String>准备环境</sys:String>
        <sys:String>拉取数据</sys:String>
        <sys:String>生成报告</sys:String>
        <sys:String>交付</sys:String>
    </ui:FluentStepBar.Steps>
    <ui:FluentStepBar.Descriptions>
        <sys:String>检查依赖</sys:String>
        <sys:String>逐页抓取</sys:String>
        <sys:String>汇总图表</sys:String>
    </ui:FluentStepBar.Descriptions>
</ui:FluentStepBar>
```

```csharp
FluentStepBar steps = new FluentStepBar { StepIndex = 1 };
steps.Steps.Add("准备");
steps.Steps.Add("打包");
steps.Steps.Add("推送");
steps.Steps.Add("校验");
steps.Descriptions.Add("提交");
panel.Children.Add(steps);

// 前进：走到最后一步之后再点就宣告整条流程成功
if (steps.StepIndex >= steps.Count - 1)
{
    steps.Status = FluentStepStatus.Success;
}
else
{
    steps.Status = FluentStepStatus.Progress;
    steps.StepIndex = Math.Min(steps.Count - 1, steps.StepIndex + 1);
}

// 当前步失败：只改 Status，StepIndex 保持不动
steps.Status = FluentStepStatus.Error;

// 竖排：靠高度铺开，标题落在圆标右侧
steps.Orientation = FluentStepBarOrientation.Vertical;
steps.Width = 260;
steps.Height = 240;
```

### 配色来源

| 元素 | 主题令牌 |
| --- | --- |
| 已完成 / 进行中圆标填充 | `SystemAccentColorPrimary` |
| 圆标内序号与勾形前景 | `TextOnAccentPrimary`（出错态改为白色） |
| 出错态当前圆标填充 | `SystemFillCritical` |
| 未到达圆标底色 / 描边 | `ControlFillSecondary` / `ControlStrokeDefault` |
| 连线已过段与未到段 | `SystemAccentColorPrimary` / `DividerStrokeDefault` |
| 标题（已到达 / 未到达 / 整体禁用） | `TextFillPrimary` / `TextFillSecondary` / `TextFillDisabled` |
| 说明文字 | `TextFillSecondary` |
| 已完成圆标的勾形字形 | `SymbolRegular.Checkmark24` |

### 备注

- `Steps` 为空时 `OnRender` 直接返回，整个控件不绘制任何东西（连空线也没有）；步数按 `max(1, Steps.Count)` 计算以免除零。
- `StepIndex` **不做上限钳制**，绘制时按 `index < StepIndex` 判定已完成：赋一个超过最后一步的值，会把所有圆标都画成已完成且没有"当前步"。想表达"全部完成"请用"停在最后一步 + `Status = Success`"。
- 横向布局把可用宽度均分：第一个圆标落在 `ActualWidth / (步数 × 2)`，其余按 `(ActualWidth - 首点 × 2) / (步数 - 1)` 排开，每步标题区最小 60 像素。步数多或标题长时会互相挤压，此时应加大 `Width` 或改 `Vertical`。竖向同理按 `ActualHeight` 均分。
- `MeasureOverride` 只在父级给出无限可用尺寸时套用申请值：横向无限宽取 `max(520, 步数 × 96)`，纵向无限宽取 200；无限高时横向取 92（关说明行则 76），纵向取 `max(140, 步数 × 60)`。把控件放进 `StackPanel` 之类无限空间的容器时请显式给 `Width` / `Height`。
- 连线粗细 2 像素，说明行高 16 像素、标题行高 18 像素。
- `IsEnabled = false` 只把文字换成禁用色、未到达圆标变暗，已完成与进行中的圆标仍是强调色；订阅了 `IsEnabledChanged` 会自动重绘。
- 蓝本需把半透明色先与底色混合（GDI+ 不支持 alpha 合成），WPF 版直接交给合成器，颜色更贴近 WinUI 原值。

## FluentTaskbarProgress

非可视化组件（继承 `System.ComponentModel.Component`）：在 `Window` 对应的**任务栏按钮**上显示不定、确定、暂停或错误进度，底层是 shell 的 `ITaskbarList3`。它不是附加属性也不是静态 API——把实例的 `Window` 属性指向目标窗口即可，属性改动实时生效。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Window | `System.Windows.Window` | null | 显示进度的窗口。赋值时订阅 `SourceInitialized` 与 `Closed`：句柄尚未创建（`WindowInteropHelper.Handle` 为 `IntPtr.Zero`）时本次跳过，等 `SourceInitialized` 后自动补画；换绑或置 null 会先把旧窗口按钮上的进度清成 `None`。 |
| State | `TaskbarProgressState` | None | 任务栏进度状态，见枚举表。 |
| Value | int | 0 | 已完成量，配合 `Total`；负值在赋值时收敛为 0，写壳层时再按 `Total` 截断。 |
| Total | int | 100 | 进度总量；非正值归一化为 100。 |
| IsSupported（静态只读） | bool | — | 当前系统是否提供任务栏进度接口（Windows 7 及以上为 true）。 |

`TaskbarProgressState` 枚举（定义于 `WpfUi.Common.Controls`，数值与壳层 `TBPFLAG` 完全一致，可直接透传）：

| 值 | 数值 | 外观 |
| --- | --- | --- |
| None | 0 | 不显示进度。 |
| Indeterminate | 1 | 来回滚动的不确定动画。 |
| Normal | 2 | 系统强调色的确定进度条。 |
| Error | 4 | 红色的确定进度条。 |
| Paused | 8 | 琥珀色的确定进度条。 |

### 事件

无公开事件。

### 方法

| 方法 | 说明 |
| --- | --- |
| `FluentTaskbarProgress()` | 独立实例，自行设置 `Window`。 |
| `FluentTaskbarProgress(IContainer container)` | 构造并 `container.Add(this)`，供设计器组件托盘接管释放。 |
| `void Apply()` | 用当前 `State` / `Value` / `Total` 对已绑定窗口重下发一次，句柄重建后可手动调用。 |
| `void Reset()` | 把 `State` 复位为 `None` 并清掉任务栏按钮上的进度。 |
| `void Dispose()` | 继承自 `Component`；只解除窗口事件订阅，不释放壳层对象。 |

### 示例

组件不是 `FrameworkElement`，不能直接放进可视树；在代码里持有即可。

```csharp
private readonly FluentTaskbarProgress _taskbar = new FluentTaskbarProgress();

private void OnLoaded(object sender, RoutedEventArgs e)
{
    _taskbar.Window = this;
    _taskbar.Total = 100;
    _taskbar.State = TaskbarProgressState.Normal;
}

private void OnTick(object sender, EventArgs e)
{
    if (!_taskbar.IsSupported)
    {
        return;
    }

    _taskbar.Value = _taskbar.Value + 7;      // 任务栏按钮实时填充
}

private void OnFailed(object sender, EventArgs e)
{
    _taskbar.State = TaskbarProgressState.Error;
    _taskbar.Value = _taskbar.Total;          // 红色满条提示失败
}

private void OnSucceeded(object sender, EventArgs e)
{
    _taskbar.Reset();                          // 成功后清除
}

// 耗时不明的阶段用不确定动画
_taskbar.State = TaskbarProgressState.Indeterminate;
```

### 备注

- `Value` 只在 `Normal` / `Error` / `Paused` 三种确定状态下写回壳层；`Indeterminate` 与 `None` 只设状态、不写数值，免得壳层把滚动动画当数值条。
- 属性可从任意线程设置：内部 `ApplyCore` 会用 `window.Dispatcher.BeginInvoke` 把写壳层的动作编组回 UI 线程，不会在工作线程另建 `ITaskbarList3`。
- `ITaskbarList3` 对象按 UI 线程（`[ThreadStatic]`）缓存且常驻不释放——提前释放会让任务栏按钮丢掉正在显示的进度条。
- 系统不支持、组策略禁用或接口调用失败时全部静默忽略，不抛异常；可先用 `IsSupported` 判断。
- 多窗口应用请各自建一个实例并把 `Window` 指向自己的顶层窗口；窗口 `Closed` 时组件自动把状态复位为 `None` 并解除订阅。
- 与 `FluentProgressBar` 无关，本组件不参与任何 WPF 布局与绘制。

## FluentInfoBar

Fluent 信息条：按严重级别着色的横幅，含圆形图标、加粗标题、正文与可选关闭按钮。类继承 `Control` 并实现 `IIconControl`，样式在 `FluentFeedback.xaml`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Severity | `InfoBarSeverity` | Informational | 严重级别，决定底色、图标圆底色与图标字形；变化时会自动重算图标与图标前景。 |
| Title | string | "" | 加粗标题（`BodyLargeFontSize` + SemiBold）。留空时模板把标题行折叠，只留正文一行。 |
| Message | string | "" | 正文。留空时同样折叠该行。二者都有时分两行，均自动换行（`TextWrapping="Wrap"`）。 |
| IsClosable | bool | true | 是否显示右侧关闭按钮（`PART_CloseButton`，24×24 的 `FluentButton`，图标 `Dismiss16`）。为 false 时模板把按钮折叠。 |
| Icon | `IconElement` | null | 自定义图标。留空时按 `Severity` 自动填一个 12 像素的 `SymbolIcon`；一旦显式赋值就不再被自动覆盖。 |
| SeverityIconForeground | `Brush` | `Brushes.White` | 图标圆上的字形颜色，由代码在 `Severity` 或主题变化时重算：浅色主题下的 Warning 用近黑（`#E4000000`），其余为白色。标注 `[Browsable(false)]`，模板通过 `TextElement.Foreground` 注入图标。 |

公开常量 `CloseButtonSize` = 24。

`InfoBarSeverity` 枚举（定义于 `WpfUi.Common.Controls`，取值与 WinformUi 的 `InfoBarSeverity` 一致）：

| 值 | 底色 / 图标圆令牌 | 自动图标字形 |
| --- | --- | --- |
| Informational | `SystemFillAttentionBackground` / `SystemFillAttention` | `SymbolRegular.Info16` |
| Success | `SystemFillSuccessBackground` / `SystemFillSuccess` | `SymbolRegular.Checkmark16` |
| Warning | `SystemFillCautionBackground` / `SystemFillCaution` | `SymbolRegular.Warning16` |
| Error | `SystemFillCriticalBackground` / `SystemFillCritical` | `SymbolRegular.Dismiss16` |

### 事件

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| CloseButtonClick | `event EventHandler` | 点击关闭按钮时最先触发。 |
| Closed | `event EventHandler` | 收起动作完成后触发：内部先把控件 `Visibility` 置为 `Collapsed`（用 `SetCurrentValue`，不破坏样式绑定），再触发本事件。 |

### 示例

```xml
<ui:FluentInfoBar Severity="Warning"
                  Title="磁盘空间不足"
                  Message="剩余空间低于 10%，建议清理临时文件。"
                  IsClosable="True" />

<ui:FluentInfoBar Severity="Error"
                  Title="上传失败"
                  Message="连接被远端关闭。"
                  Icon="ErrorCircle24" />

<ui:FluentInfoBar Title="自定义图标"
                  Message="图标可以换成任意 IconElement。">
    <ui:FluentInfoBar.Icon>
        <ui:SymbolIcon Symbol="Cloud24" FontSize="12" />
    </ui:FluentInfoBar.Icon>
</ui:FluentInfoBar>
```

```csharp
FluentInfoBar bar = new FluentInfoBar
{
    Severity = InfoBarSeverity.Warning,
    Title = "磁盘空间不足",
    Message = "剩余空间低于 10%，建议清理临时文件。",
    IsClosable = true
};
bar.CloseButtonClick += OnInfoBarCloseButtonClick;
bar.Closed += OnInfoBarClosed;
panel.Children.Add(bar);

private void OnInfoBarClosed(object sender, EventArgs e)
{
    // 控件此时 Visibility 已为 Collapsed，仍在父容器里
}
```

### 备注

- 关闭按钮只把 `Visibility` 设为 `Collapsed`，不从父容器移除、也不 `Dispose`；需要彻底移除请在 `Closed` 里自行处理。程序化收起也可直接改 `Visibility`，但那不会触发上面两个事件。
- 样式：`MinHeight` 52、`Padding` 16,12、外壳 `CornerRadius` 取 `ControlCornerRadius`（4）、1 像素 `CardStrokeDefault` 描边；图标圆固定 24×24（`CornerRadius` 12）顶部对齐，关闭按钮同样顶部对齐。整块禁用时模板 `Opacity` 降到 0.45。
- 布局是四列：图标列、12 像素间隙、文字列（`*`，垂直居中）、关闭按钮列；标题或正文任一为空时对应行折叠。
- 主题切换时（`ApplicationThemeManager.ThemeChanged`，控件 `Loaded` 期间订阅）只重算 `SeverityIconForeground`，底色由 `DynamicResource` 自行刷新。
- 显式设置过 `Icon` 后，再改 `Severity` 不会替换图标，只换配色；把 `Icon` 重新设回 `null` 也不会恢复自动图标（内部已记为"显式赋值"），需要手动赋一个 `SymbolIcon`。

## FluentBadge

Fluent 徽标：胶囊底加一小段文字，用于 "New"、"Beta" 之类的短标签。类继承 `ContentControl` 并实现 `IAppearanceControl`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | object | "1" | 胶囊内显示的文本（继承自 `ContentControl` 的 `Content`）。构造函数用 `SetCurrentValue` 预置为字符串 `"1"`。 |
| Appearance | `ControlAppearance` | Primary | 外观变体，决定胶囊底色与文字色；变化时调用 `AppearanceBehavior.Refresh` 重新登记主题资源引用。 |

`ControlAppearance` 可选值（定义于 `WpfUi.Common.Controls`）：`Secondary`、`Primary`、`Info`、`Success`、`Caution`、`Danger`、`Transparent`、`Dark`、`Light`。

### 事件

无自己声明的公开事件。

### 示例

```xml
<StackPanel Orientation="Horizontal">
    <ui:FluentBadge Content="New" Margin="0,0,8,0" />
    <ui:FluentBadge Content="Preview" Appearance="Info" Margin="0,0,8,0" />
    <ui:FluentBadge Content="Beta" Appearance="Caution" Margin="0,0,8,0" />
    <ui:FluentBadge Content="Deprecated" Appearance="Danger" />
</StackPanel>
```

```csharp
FluentBadge badge = new FluentBadge
{
    Content = "Beta",
    Appearance = ControlAppearance.Caution,
    Width = 56
};
row.Children.Add(badge);
```

### 备注

- 样式（`FluentFeedback.xaml`）设 `MinWidth` 24、`Height` 18、`Padding` 6,0、`FontSize` 取 `CaptionFontSize`、`Focusable` False，并在附加属性 `theming:AppearanceBehavior.ApplyAppearance` 上置 True——底色/文字全部复用按钮的外观令牌。
- 外壳 `CornerRadius` 给到 1000，WPF 自动夹到高度一半，任何高度都是标准胶囊。
- 内容变长时控件不会自己撑宽（`ContentControl` 的自动测量仍生效，但样式固定了 `Height`），需要更宽请显式设 `Width` 或 `Padding`。

## FluentInfoBadge

Fluent 信息徽标：`Value` ≤ 0 时是 10×10 的严重级别圆点，`Value` > 0 时自动加宽成数字胶囊，常用作导航项角标。类继承 `Control`，与 `FluentBadge` 同文件定义，样式在 `FluentFeedback.xaml`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | int | 0 | 显示的数字。≤ 0 只画圆点；正数画数字并按实测文字宽加宽胶囊。元数据带 `AffectsMeasure`（回调里同时更新 `IsDot`）。 |
| Severity | `InfoBadgeSeverity` | Attention | 严重级别，决定底色，见枚举表。 |
| IsDot | bool | true | `Value` 是否 ≤ 0 的派生状态，模板据此在圆点与数字胶囊之间切换。标注 `[Browsable(false)]`，CLR 包装器只有 getter。 |

公开常量：`BadgeHeight` = 16（数字胶囊高度）、`DotSize` = 10（圆点直径）、`MinNumericWidth` = 18、`NumericPadding` = 8（左右内边距之和）、`DigitWidth` = 7（量不了文字时的每字估算宽）。

`InfoBadgeSeverity` 枚举（定义于 `WpfUi.Common.Controls`，底色令牌）：

| 值 | 含义 / 底色令牌 |
| --- | --- |
| Attention | 注意力（默认）· `SystemFillAttention` |
| Informational | 信息 · `SystemFillInformational` |
| Success | 成功 · `SystemFillSuccess` |
| Caution | 注意 · `SystemFillCaution` |
| Critical | 严重 · `SystemFillCritical` |

### 事件

无自己声明的公开事件或方法。

### 示例

```xml
<!-- 未读小红点 -->
<ui:FluentInfoBadge />

<!-- 数字角标 -->
<ui:FluentInfoBadge Value="12" Severity="Critical" />

<!-- 成功状态数字 -->
<ui:FluentInfoBadge Value="8" Severity="Success" />

<ui:FluentInfoBadge Value="{Binding UnreadCount}" Severity="Attention" />
```

```csharp
FluentInfoBadge dot = new FluentInfoBadge();
FluentInfoBadge count = new FluentInfoBadge { Value = 12, Severity = InfoBadgeSeverity.Critical };
FluentInfoBadge done = new FluentInfoBadge { Value = 8, Severity = InfoBadgeSeverity.Success };
```

### 备注

- 尺寸由 `MeasureOverride` 给出：圆点固定 10×10（蓝本 1.8.1 起定为 10）；数字胶囊高 16、宽 `max(18, 8 + 数字实测宽)`，宽度按本控件实际生效的字体量取，量不了时才退回每位 `DigitWidth` = 7 的估算。不要手动固定 `Width` / `Height`。
- 数字用 `TextBlock` 居中绘制，`FontSize` 11、SemiBold、前景 `TextFillInverseBrush`；`Value` 是 int，模板里必须走 `Binding`（`TemplateBinding` 不做类型转换），因此对 `Value` 的绑定可正常生效。
- 圆点态由 `IsDot` 触发器把数字文本折叠，而不是把 `Value` 显示成 "0"。
- 禁用时模板 `Opacity` 降到 0.45；控件 `Focusable` = False，不进 Tab 顺序。

## FluentSnackbar

Fluent 消息条：贴在窗口底部居中的临时通知，可带一个操作按钮，超时自动隐藏。类继承 `Control`；WPF 版浮层改由内部 `Popup` 承载（`FluentFeedback.xaml` 中的样式只画表面），不再往宿主窗口的控件树里塞子控件。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 加粗标题。留空时模板折叠该行。 |
| Message | string | "" | 正文（次级文字色）。留空时折叠该行。 |
| ActionText | string | "" | 右侧操作按钮文字（`PART_ActionButton`）；留空则按钮折叠、不显示。变化时 `InvalidateMeasure`。 |
| Timeout | int | 4000 | 自动隐藏延时（毫秒）。**不是依赖属性**，读写的是内部 `DispatcherTimer.Interval`，赋值时钳制为不小于 `MinTimeout` = 500。 |
| IsOpen | bool | —（只读） | 是否正在显示：有浮层时取 `Popup.IsOpen`，否则取 `Visibility == Visible`。标注 `[Browsable(false)]`。 |

公开常量：`DefaultWidth` = 420、`DefaultHeight` = 56、`BottomGap` = 16（距窗口底边间隙）、`MinTimeout` = 500。

### 事件

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| ActionClick | `event EventHandler` | 点击操作按钮时触发；与蓝本一致，**不会**自动隐藏消息条。 |
| Hidden | `event EventHandler` | 隐藏后触发（含 `Timeout` 到期自动隐藏与手动 `HideSnackbar()`）。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| `void ShowSnackbar()` | 就地显示：已有浮层则打开 `Popup`，否则把 `Visibility` 设为 `Visible`，并重启计时。 |
| `void ShowSnackbar(Window owner)` | 在指定窗口底部居中浮出（惰性建 `Popup` 并把自身挂为 `Child`）；`owner` 为 null 时等价于无参重载。 |
| `void HideSnackbar()` | 停计时、关浮层、`Visibility` 置 `Collapsed` 并触发 `Hidden`。 |
| `static FluentSnackbar Show(Window owner, string title, string message, string actionText = null)` | 一行弹出：新建实例、在窗口底部浮出，`Hidden` 后自动拆掉浮层，返回实例。 |

### 示例

```xml
<!-- 已经在布局里，样式初始为 Collapsed，由代码控制显隐 -->
<ui:FluentSnackbar x:Name="SaveNotice"
                   Title="同步完成"
                   Message="共同步 128 个文件。"
                   ActionText="查看"
                   Timeout="6000" />
```

```csharp
// 一行弹出（推荐）：底部居中，默认 4 秒后自动消失
FluentSnackbar bar = FluentSnackbar.Show(this, "消息已发送", "你的消息已送达。", "撤销");
bar.ActionClick += OnUndoClick;

private void OnUndoClick(object sender, EventArgs e)
{
    UndoLastChange();
    bar.HideSnackbar();     // 点按钮不会自动收起，需要自己调
}

// 已在布局里时用无参重载
SaveNotice.ShowSnackbar();
```

### 备注

- 显示/隐藏机制有两态：放进布局时只切控件自身 `Visibility`（样式初始 `Collapsed`）；调用 `ShowSnackbar(Window)` 或静态 `Show` 时内部建一个 `Popup`（`Placement="Relative"`、`AllowsTransparency=true`、`StaysOpen=true`、不可聚焦），并把 `Child` 设为自身——此时控件从布局里"搬"进浮层，位置在本控件与宿主窗口任一方 `SizeChanged`（以及每次 `Opened`）时按宿主窗口当前尺寸重算：水平居中 `max(0, (窗口宽 - 自身宽) / 2)`、垂直 `max(0, 窗口高 - 自身高 - 16)`。
- 换绑新窗口时先关闭并丢弃旧 `Popup` 再重建；静态 `Show` 的实例在 `Hidden` 后拆掉浮层（`Child` 置 null），控件本身不 `Dispose`，可继续复用。尺寸重算的处理器在建浮层时挂、拆浮层时摘（含宿主窗口那一份），反复弹出不会把宿主窗口的 `SizeChanged` 堆满。
- 样式预设 `Width` 420、`MinHeight` 56、`Padding` 16,12，底色 `AcrylicBackgroundFillDefault`、描边 `SurfaceStrokeFlyout`、圆角取 `OverlayCornerRadius`（8）。标题与正文都用省略号截断，不换行。
- 操作按钮是透明的原生 `Button`：悬停 `SubtleFillSecondary`、按下 `SubtleFillTertiary`，文字色 `AccentTextFillPrimary`。
- 构造时设 `Focusable = false`，弹出不会抢焦点。

## FluentErrorProvider

Fluent 验证错误组件：继承 `Component`，不是可视控件，也**不是附加属性提供程序**。它对每个关联的 `FrameworkElement` 挂一个 `Adorner`（装饰器）：控件外框一圈 1 像素严重色描边 + 右上角一个跟随主题的符号图标，同时把文案写进控件的 `ToolTip`。它只显示错误，不做校验、不阻止保存或点击。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IconSymbol | `SymbolRegular` | ErrorCircle24 | 错误图标字形；变化时刷新所有已挂装饰器的图标。 |
| IconSize | double | 16（`DefaultIconSize`） | 图标字号（DIP）。 |
| IconPadding | double | 2（`DefaultIconPadding`） | 图标与控件右上角的间隙；负值抛 `ArgumentOutOfRangeException`。 |
| BlinkStyle | `FluentErrorBlinkStyle` | BlinkIfDifferentError | 闪烁策略，见枚举表；赋值会重置可见状态与闪烁计数。 |
| ErrorCount | int | —（只读） | 当前挂了错误的控件数。标注 `[Browsable(false)]`。 |

`FluentErrorBlinkStyle` 枚举（对应 WinForms 的 `ErrorBlinkStyle`）：

| 值 | 行为 |
| --- | --- |
| NeverBlink | 图标始终显示，不启动定时器。 |
| AlwaysBlink | 只要存在错误就持续闪烁，节拍 500 毫秒（`BlinkIntervalMs`）。 |
| BlinkIfDifferentError | 默认值。已有错误的文案变化时闪 `BlinkTickCount` = 4 个节拍后恢复常显；首次设置错误不闪。 |

### 事件

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| ErrorChanged | `event EventHandler<FluentErrorChangedEventArgs>` | 某个控件的错误实际新增、修改或清除后触发。`FluentErrorChangedEventArgs.Element`（只读，`FrameworkElement`）指出是哪个控件。 |

事件语义需要注意：

- 首次设非空文案、把文案 A 改成 B、清空已有文案都触发；重复设同一文案、对从未报错的控件调用清除都不触发。
- `ClearErrors()` 按控件逐条触发；本无错误时不触发。
- 释放 `FluentErrorProvider` 会移除全部显示但不触发本事件；构造函数把 `ApplicationThemeManager.ThemeChanged` 挂上，`Dispose` 时解除。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void SetError(FrameworkElement element, string message)` | 设置或清除某控件的错误。`null` 与空字符串都视为清除（纯空白字符串仍是有效文案）。`element` 为 null 抛 `ArgumentNullException`；已释放后调用抛 `ObjectDisposedException`。 |
| `string GetError(FrameworkElement element)` | 取回当前文案，无记录返回 `null`；`element` 为 null 抛 `ArgumentNullException`。 |
| `void ClearError(FrameworkElement element)` | 等价于 `SetError(element, null)`。 |
| `void ClearErrors()` | 清除全部记录。 |
| `void Dispose()` | 继承自 `Component`：停定时器、解除主题与控件事件订阅、移除所有装饰器并还原被接管的 `ToolTip`。 |

### 示例

组件不是 `FrameworkElement`，不进可视树，示例以 C# 持有实例为主（放在窗体字段并在 `Dispose(bool)` 中释放）。

```csharp
private readonly FluentErrorProvider _errors = new FluentErrorProvider();

private void OnValidate(object sender, RoutedEventArgs e)
{
    _errors.SetError(NameBox, string.IsNullOrWhiteSpace(NameBox.Text) ? "用户名不能为空" : null);
    _errors.SetError(PasswordBox, PasswordBox.Text.Length < 6 ? "至少 6 位" : null);

    int count = _errors.ErrorCount;
    Hint.Text = count == 0 ? "全部通过" : "有 " + count + " 处错误，鼠标停在红框控件上可以看到文案。";
}

private void OnClear(object sender, RoutedEventArgs e)
{
    _errors.ClearErrors();
}

_errors.ErrorChanged += OnErrorChanged;

private void OnErrorChanged(object sender, FluentErrorChangedEventArgs e)
{
    FrameworkElement target = e.Element;
    string message = _errors.GetError(target);
}
```

```csharp
// 换图标与闪烁策略
_errors.IconSymbol = SymbolRegular.Warning24;
_errors.IconSize = 14;
_errors.IconPadding = 4;
_errors.BlinkStyle = FluentErrorBlinkStyle.AlwaysBlink;
```

### 显示机制与常见坑

- 绘制靠装饰器：内部 `ErrorAdorner : Adorner`，边框在 `OnRender` 里用 `SystemFillCriticalBrush` 画 1 像素矩形，图标是装饰器里的 `SymbolIcon`（前景按资源引用取 `SystemFillCriticalBrush`），摆放位置为右上角 `x = 宽 - 图标宽 - IconPadding`、`y = IconPadding`，装饰器整体 `IsHitTestVisible = false`，不挡交互。
- 装饰器挂在 `AdornerLayer.GetAdornerLayer(element)` 返回的层上。若目标控件尚未进入带 `AdornerLayer` 的可视树（例如还没 `Loaded`），本次挂接会失败，组件依赖控件的 `Loaded` 事件补挂；`Unloaded` 时摘除、重新 `Loaded` 后再挂回，记录不会丢。
- `ToolTip` 会被接管：设错时写入文案，清除时若控件原本设过 `ToolTip`（用 `ReadLocalValue` 判断本地值）就还原原值，否则 `ClearValue`。同一控件不要同时依赖两套提示文案。
- 一个控件只保留一条消息：再次 `SetError` 会替换旧文案；多条错误请在业务层合并成一个字符串。
- 红框画在控件**渲染范围边缘**（内缩 0.5 像素），图标与右侧的清除按钮、密码显示按钮可能重叠，需要自己预留 `IconPadding` 或布局空间——加 `IconPadding` 只调偏移，不改控件布局。
- 组件必须显式释放（作为窗体字段在 `Dispose(bool)` 中释放，或交给 `IContainer`），否则订阅的 `ThemeChanged` 会随实例常驻。
- 与原生 `System.Windows.Controls.Validation` / `Validation.ErrorTemplate` 无关：本组件不读校验结果，需要自己调用 `SetError`。

## FluentLoadingScreen

Fluent 加载遮罩：整块盖住宿主窗口，中间是 48 像素进度环加一行说明文字。类继承 `Control`，标注 `[ToolboxItem(false)]`（不进工具箱），样式在 `FluentDialogs.xaml`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| LoadingText | string | `UiText.Get("Loading")`：中文 `"加载中..."`、其余 `"Loading..."` | 进度环下方居中的提示文字（`BodyLargeFontSize`）。默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」；静态 `Show(owner, text)` 传 null 仍是空串，不走取词。 |
| IsShowing | bool | —（只读） | 是否已贴在宿主窗口上，即内部挂载器是否存活。标注 `[Browsable(false)]`。 |

公开常量 `RingSize` = 48，模板中的 `FluentProgressRing` 用它作为 `Width` / `Height`。

### 事件

无公开事件。

### 方法

| 方法 | 说明 |
| --- | --- |
| `FluentLoadingScreen ShowOn(Window owner)` | 盖到指定窗口上并返回自身。`owner` 为 null 或已经在显示时直接返回、不做二次挂载。 |
| `void HideScreen()` | 移除遮罩并还原窗口原本的内容；未挂载时直接返回。 |
| `static FluentLoadingScreen Show(Window owner, string text)` | 新建实例、设 `LoadingText`（null 归一为空串）并 `ShowOn(owner)`；该窗口已有遮罩在显示时**复用那一层**，只把文字改成最后一次请求的值并返回同一个实例。 |

### 示例

```xml
<!-- 直接写进布局只在原位绘制遮罩（铺满它所在的 Grid 单元格），整窗覆盖请用 ShowOn / Show -->
<ui:FluentLoadingScreen Grid.Row="0" Grid.RowSpan="2"
                        LoadingText="正在导出报表…" />
```

```csharp
FluentLoadingScreen screen = FluentLoadingScreen.Show(this, "正在加载数据…");

// 加载结束（成功或失败分支都要走到）
screen.HideScreen();
```

```csharp
FluentLoadingScreen screen = new FluentLoadingScreen { LoadingText = "正在导出报表…" };
screen.ShowOn(this);

DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
timer.Tick += delegate
{
    timer.Stop();
    screen.HideScreen();
};
timer.Start();
```

### 备注

- 与窗口宿主的配合方式：内部用 `WindowOverlayHost`（`Controls/Dialog/WindowOverlayHost.cs`）把窗口的 `Content` 换包成一层 `Grid`——原内容插到第 0 层、遮罩叠在上面；`Detach` 时把 `Window.Content` 原样还原成最初的对象。之所以不用 `AdornerLayer`，是因为 WPF 自定义窗口模板里没有 `AdornerDecorator`，取不到装饰器层。若原内容不是 `UIElement`（例如字符串），会先垫一层 `ContentControl` 再进 `Grid`。
- 因此遮罩是**窗口内**覆盖，不是全屏置顶窗口，也不拦截其他窗口。它会盖住宿主内容并接管交互，加载结束后必须调用 `HideScreen()`。
- 样式：底色 `SolidBackgroundFillBaseBrush`（不透明），`IsTabStop` False、构造时 `Focusable = false`；内容是一个居中的 `StackPanel`（`PART_Ring` 进度环 + `LoadingText` 文字，间距 12）。环的 `IsActive` 默认 true，所以遮罩一挂上就在转。
- 同一实例重复 `ShowOn` 不同窗口不会自动搬迁：`IsShowing` 为 true 时直接返回，需先 `HideScreen()`。
- 静态 `Show` 可以在同一窗口上反复调用（复用那一层、只更新文字），业务代码因此不必自己记住遮罩实例。绕开它用 `new` + `ShowOn` 叠两层时，`HideScreen()` 只揭掉自己那一层，宿主内容会一直压在剩下的遮罩下取不回来。

## FluentChatBubble

Fluent 聊天气泡：头像圆盘 + 角部压平的气泡（可选指向头像的小尾巴）+ 标题行、图片与自动换行正文。类继承 `Control`，走 `OnRender` 自绘，尺寸全部出自 `MeasureOverride`；类上标注 `[DefaultProperty("Text")]`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "Message" | 气泡正文。WPF 的 `Control` 没有 `Text`，这里同名新建；元数据带 `AffectsMeasure \| AffectsRender`。 |
| Header | string | "" | 正文上方的小号标题（一般是显示名，`CaptionFontSize`），带 `AffectsMeasure \| AffectsRender`。 |
| Image | `ImageSource` | null | 画在正文上方的图片（蓝本的 `System.Drawing.Image` 换成 `ImageSource`），按 `MaxContentWidth` 等比收缩。 |
| Placement | `FluentChatPlacement` | Left | 气泡所在侧：`Left` 对方（头像在左、中性底），`Right` 本人（头像在右、强调色底）。 |
| ShowAvatar | bool | true | 是否绘制 32 像素头像圆盘。 |
| AvatarGlyph | `SymbolRegular` | Person24 | 头像圆盘中心的字形；`SymbolRegular.Empty` 时只画圆盘。 |
| ShowTail | bool | false | 是否朝头像一侧画出指向尾巴（宽 7、占边 12）。 |
| UseAccent | bool | true | 本人一侧是否改用强调色底；关掉后与对方一样用中性底加 `CardStrokeDefaultSolid` 描边。 |
| MaxContentWidth | double | 320（`DefaultMaxContentWidth`） | 正文换行前的最大宽度（DIP），带 `AffectsMeasure`；低于 80 的赋值由 coercion 收敛到 80（`MinimumMaxContentWidth`），NaN 与无穷同样落到 80——放进 `Math.Max` 会让控件量出 NaN 的 `DesiredSize` 并当场抛异常。 |

公开常量（DIP，对应蓝本同名值）：`AvatarBox` = 32、`AvatarGap` = 8、`BubblePadding` = 10、`Radius` = 8、`TailWidth` = 7、`TailHeight` = 12、`HeaderGap` = 3、`ImageGap` = 6。

`FluentChatPlacement` 枚举：

| 值 | 含义 |
| --- | --- |
| Left | 对方：头像在左，中性底色气泡。 |
| Right | 本人：头像在右，强调色底色气泡。 |

### 事件

无自己声明的公开事件。

### 示例

```xml
<ui:FluentChatBubble Text="今天的数据已经同步完了。"
                     Header="小林"
                     Placement="Left" />

<ui:FluentChatBubble Text="收到，我这边也推上去了。"
                     Placement="Right"
                     ShowTail="True"
                     UseAccent="True"
                     MaxContentWidth="280" />

<ui:FluentChatBubble Header="截图"
                     Placement="Right"
                     ShowAvatar="False">
    <ui:FluentChatBubble.Image>
        <BitmapImage UriSource="/Assets/snapshot.png" />
    </ui:FluentChatBubble.Image>
</ui:FluentChatBubble>
```

```csharp
FluentChatBubble mine = new FluentChatBubble
{
    Text = "这条是我发的，长文本会自动按词换行。",
    Header = "我",
    Placement = FluentChatPlacement.Right,
    ShowTail = true,
    MaxContentWidth = 280
};
panel.Children.Add(mine);

BitmapImage photo = new BitmapImage(new Uri("pack://application:,,,/Assets/snapshot.png"));
FluentChatBubble withImage = new FluentChatBubble { Text = "看图", Image = photo };

// 蓝本的 SizeToContent() 在 WPF 里等价于标脏度量，由 MeasureOverride 重算
mine.SizeToContent();
```

### 备注

- 尺寸由内容自然决定：自然宽 = 左内缩 + 气泡宽 + 右内缩（头像侧预留 32 + 8，尾巴侧预留 7），自然高 = `max(气泡高, 32)`。气泡高 = 上下各 10 内边距 + 标题高（含 3 间隙）+ 图片高（含 6 间隙）+ 正文高，正文用 `FormattedText.MaxTextWidth` 按词换行测量，测量与绘制共用同一对象。
- 圆角四角不同：朝头像的下角落被压平为 `max(1, 8 × 0.35)`，让尾巴根部顺滑衔接；尾巴是并入同一填充几何的三角形，不会在描边上留缝。中性底（对方侧 / 关掉 `UseAccent`）额外画 1 像素 `CardStrokeDefaultSolid` 描边。
- 头像圆盘用带 alpha 的 `AccentFillDefault`（本人侧 190、对方侧 96）直接交给 WPF 合成（蓝本要先与底色混合），内部字形取 `AccentTextFillPrimary`，字号为圆盘边长 0.62 的 0.7 倍。
- 文字/底色随禁用态切换：`IsEnabled = false` 时底色改 `ControlFillDisabled` / `AccentFillDisabled`，文字改 `TextFillDisabled` / `TextOnAccentDisabled`；控件订阅了 `IsEnabledChanged` 自动重绘。
- 主题切换通过 `Loaded` / `Unloaded` 订阅 `ApplicationThemeManager.ThemeChanged` 触发 `InvalidateVisual`；构造时设 `Focusable = false`（对应蓝本的 `TabStop = false`）。
- 图片优先用逻辑尺寸（DPI 感知的 `ImageSource.Width` / `Height`），取不到才退化为像素尺寸；`Image` 为 null 或尺寸为 0 时该行不占高度。
- 想让多条消息左对齐排列，请把它放进 `StackPanel` 并用 `HorizontalAlignment` 控制落点；控件自身只申请自然尺寸，不会撑满可用宽度。

## FluentEmptyState

空状态占位（蓝本 `WinformUi` 无对应控件，属本库补充）：一块图形 + 标题 + 说明 + 一行操作，用在列表、表格、搜索结果没有数据时替掉一片空白。继承 `System.Windows.Controls.ContentControl`，`Content` 就是操作区；样式在 `Themes/Controls/FluentFeedback.xaml`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | `string.Empty` | 标题，例如「还没有工单」；空串时标题行整块收起。标识符 `TitleProperty`。 |
| Description | string | `string.Empty` | 说明正文，超宽自动换行；空串时该行收起。标识符 `DescriptionProperty`。 |
| Glyph | SymbolRegular | `SymbolRegular.Box24` | 图形位用的内置字形（一个空箱子），颜色取 `TextFillSecondaryBrush`。标识符 `GlyphProperty`。 |
| GlyphSize | double | 48 | 字形与图片共用的边长（DIP）：NaN 退回 48，小于 1 夹到 1，大于 `MaxGlyphSize`（512）夹到 512。标识符 `GlyphSizeProperty`。 |
| ImageSource | ImageSource | null | 用一张位图顶掉字形：非空时只显示图片（等比缩放，高与最大宽都取 `GlyphSize`），字形不叠画。标识符 `ImageSourceProperty`。 |
| TextMaxWidth | double | 320 | 标题与说明可占的最大宽度，超出换行；NaN 退回 320，钳制在 1 到 `MaxTextWidth`（4096）。标识符 `TextMaxWidthProperty`。 |
| Content | object | null | XAML 内容属性（`[ContentProperty("Content")]`），继承自 `ContentControl`、无新增标识符：往里放操作按钮；为 null 时操作行收起。 |

公开常量：`MaxGlyphSize` = 512、`MaxTextWidth` = 4096。默认属性为 `Title`（`[DefaultProperty("Title")]`）。

### 示例

```xml
<ui:FluentEmptyState Title="还没有工单"
                    Description="新建一条工单后会显示在这里。"
                    Glyph="Box24"
                    GlyphSize="64">
    <ui:FluentButton Content="新建工单" Appearance="Primary" />
</ui:FluentEmptyState>

<ui:FluentEmptyState Title="没有匹配的搜索结果"
                     Description="换个关键词，或放宽日期范围再试一次。"
                     TextMaxWidth="420"
                     ImageSource="/Assets/empty-search.png" />
```

```csharp
FluentEmptyState empty = new FluentEmptyState
{
    Title = "还没有工单",
    Description = "新建一条工单后会显示在这里。",
    Glyph = SymbolRegular.Add24,
    GlyphSize = 64
};
empty.Content = new FluentButton { Content = "新建工单", Appearance = ControlAppearance.Primary };
panel.Children.Add(empty);

// 数据到达后整块收起；只想改文案时置空串即可让对应行消失
empty.Visibility = Visibility.Collapsed;
empty.Title = string.Empty;
```

### 备注

- 默认样式给 `HorizontalAlignment` / `VerticalAlignment` = `Center`、`Focusable = false`、`IsTabStop = false`，丢进任意容器都居中显示，不必再包一层 `Grid`。
- 版式间隙固定（DIP）：图形块下缘 14、说明行上缘 6、操作行上缘 16。三段文字任一为空只是该行收起，不会连带调整其余间距。
- 字形与图片的显隐由「`ImageSource` 是否为 null」这一个判定驱动。字形那份的「默认收起」写在 keyed 样式 `UiEmptyStateGlyphStyle` 里而不是局部值——模板触发器的优先级高于样式 Setter，才能在没有图片时把它翻回可见；直接写局部值会压住触发器。
- 标题取 `BodyLargeFontSize` + `SemiBold` + 控件 `Foreground`（默认 `TextFillPrimaryBrush`），说明取默认 `BodyFontSize` + `TextFillSecondaryBrush`；字号字族来自主题令牌，切浅 / 深色由 `DynamicResource` 就地刷新。
- 禁用态由模板触发器把整块降到 45% 不透明度，不逐段改文字色。
- 图形位不会因为三段文字都空而隐藏：需要「整块空状态都不出现」时请改 `Visibility`，或把它换成 `FluentSkeleton`。

## FluentSkeleton

骨架屏占位（蓝本无对应控件，属本库补充）：按目标区域的形状画一块灰色轮廓，上面扫一道高光，在数据到达前先把版式撑住——比转圈的进度环更能说明「这里将出现什么」。`OnRender` 自绘控件，直接继承 `Control`，主题字典里没有它的样式（取色在代码里走调色板）。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Shape | FluentSkeletonShape | `FluentSkeletonShape.Lines` | 占位形状：`Lines` = 头像圆 + 若干行、`Block` = 一整块圆角矩形、`Circle` = 正圆。影响测量。标识符 `ShapeProperty`。 |
| Lines | int | 3 | `Lines` 形状下的行数，钳制在 1 到 `MaxLines`（64）。标识符 `LinesProperty`。 |
| RowHeight | double | 14 | 每行厚度（DIP）：NaN 退回 14，钳制在 4 到 `MaxLength`（512）。标识符 `RowHeightProperty`。 |
| RowGap | double | 10 | 行间距，同时是头像与文字列的横向间隙（为 0 时横向间隙按 4 兜底）：NaN 退回 10，钳制在 0 到 512。标识符 `RowGapProperty`。 |
| CornerRadius | double | 4 | 行与方块的圆角半径：NaN 退回 4，钳制在 0 到 512；画行时还会压到不超过行高的一半。标识符 `CornerRadiusProperty`。 |
| ShowAvatar | boolean | true | `Lines` 形状下是否画左侧头像圆（关掉后文字列占满宽度）。标识符 `ShowAvatarProperty`。 |
| AvatarSize | double | 40 | 头像圆直径：NaN 退回 40，钳制在 8 到 512；绘制时再按控件实际高度收小。标识符 `AvatarSizeProperty`。 |
| Animate | boolean | true | 是否扫高光；关掉后只剩静态灰块。系统「显示动画」设置（`SystemParameters.ClientAreaAnimation`）关掉时构造即置 false。标识符 `AnimateProperty`。 |
| ShimmerPhase | double | 0（只读） | 高光当前位置（0 在左外侧、1 在右外侧），由内部 `DoubleAnimation` 驱动，供自定义绘制读取。以普通 `Register` 注册 + 只读 CLR 包装：只读依赖属性带 `IsAnimationProhibited` 标记，`BeginAnimation` 会直接抛「不是可动态的」。标识符 `ShimmerPhaseProperty`。 |

枚举 `FluentSkeletonShape`：`Lines` / `Block` / `Circle`。公开常量：`ShimmerSeconds` = 1.6（一次扫过耗时，秒）、`MaxLines` = 64、`MaxLength` = 512。默认属性为 `Shape`。

### 示例

```xml
<!-- 一条列表项还没到：头像 + 三行 -->
<ui:FluentSkeleton Width="260" Height="64" Shape="Lines" Lines="3" />

<!-- 一张卡片 -->
<ui:FluentSkeleton Margin="12" Height="140" Shape="Block" CornerRadius="8" />

<!-- 一个头像位，不动 -->
<ui:FluentSkeleton Width="40" Height="40" Shape="Circle" Animate="False" />
```

```csharp
var rows = new FluentSkeleton
{
    Shape = FluentSkeletonShape.Lines,
    Lines = 4,
    RowHeight = 12,
    RowGap = 8,
    ShowAvatar = true,
    AvatarSize = 36
};
panel.Children.Add(rows);

rows.Visibility = Visibility.Collapsed;   // 数据到达：收起，动画随之停
```

### 备注

- 无约束时的建议尺寸：`Lines` 取 240 宽 × 行堆叠自然高（与头像直径取大者），`Block` 与 `Circle` 取 120×120；父级给有限约束时直接按约束画，控件只申请自然尺寸。
- `Lines` 的行整体垂直居中，末行收成文字轨道宽度的 2/3（行数大于 1 时），读起来像一段没写完的正文。`Circle` 取宽高短边作直径、在控件内居中，所以非正方形容器里是内切圆而不是椭圆。
- 占位底取 `SubtleFillTertiaryBrush`，禁用态取 `SubtleFillDisabledBrush`。注意浅色调色板下 `SubtleFillTertiary` 是 `#06000000`（alpha 仅 6），比主题里多数分隔线更淡：做像素级校验时阈值要按该色自身的 alpha 起数，通用的「alpha > 8 算有墨」必然数到 0。
- 高光带以 `TextFillSecondary` 着色，峰值 alpha 上限 90，画刷 `BrushMappingMode.Absolute` 使同屏多个占位块共享同一道波峰（像一张骨架被扫过，而不是各闪各的）；动画 `RepeatBehavior.Forever`，1.6 秒一趟。
- 动画只在「`Animate` + `IsVisible` + `IsLoaded`」三条件齐备时运行，`Unloaded` 立即停表并把相位复位；`IsVisibleChanged` 会重新同步，所以收起 / 展开就能控制它，不需要手工启停。
- 静态构造把 `Focusable` 元数据覆写为 false，不占 Tab 序；主题切换订阅在 `Loaded` / `Unloaded` 上，退订及时，不会在后台累积。
- 与 `FluentLoadingScreen` 的分工：骨架屏适合「内容形状已知、只等数据」的局部区域，整页阻塞式的等待仍用遮罩或进度环。
