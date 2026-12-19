# 控件 · 对话框与弹出

> Language: [English](en/controls-dialogs.md) | 简体中文 <!--lang-->

本文档覆盖 WpfUi.Common(`WpfUi.Common.Controls` 命名空间)的对话框与弹出层控件:`FluentMessageBox`(Fluent 风格消息框)、`FluentContentDialog`(窗体内模态内容对话框)、`FluentFlyout`(锚定浮出层)、`FluentPopup`(无边框浮层宿主)、`FluentDropDownList`(下拉候选列表)、`FluentToast` / `FluentToastHost`(应用内通知)与 `FluentDrawer`(滑入式侧面板)。所有 API 均与源码逐条一致,与蓝本 WinformUi 同名控件的对应关系在各节说明。XAML 示例统一使用命名空间:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

## 浮层公共约定

- **表面取色**:本库浮层一律落在**不透明**令牌上,不用半透明的 `CardBackgroundFill*`(半透明底会透出浮层下方的桌面/窗口内容,属库内已修的缺陷,见 `FluentPopup` 与 `FluentPickerBase` 的注释)。经 `Theming\FluentPalette.ResourceProjection.cs` 核实,投影键名为 `SolidBackgroundFillQuarternaryBrush`(浅色 `#FFFFFF`、深色 `#2C2C2C`,均为不透明),浮层壳 `FluentPopup`、抽屉面板 `FluentDrawer`、通知卡片 `FluentToastHost` 的样式背景都取它;消息框 `FluentMessageBoxWindow` 与内容对话框 `FluentContentDialog` 的卡片用同为不透明令牌的 `SolidBackgroundFillBaseBrush`(浅色 `#F3F3F3`、深色 `#202020`);`FluentFlyout` 样式写的是 `AcrylicBackgroundFillDefaultBrush`,该令牌在本库调色板里同样是实色值(浅色 `#F9F9F9`、深色 `#2C2C2C`),并非真亚克力透底。半透明令牌只允许出现在**遮罩**上:`SmokeFillDefaultBrush`(`#4D000000`)用于内容对话框烟罩与抽屉遮罩。
- **light-dismiss(点外部即收)**:凡以 WPF `Popup` 承载的浮层(`FluentFlyout`、`FluentPopup`)统一置 `StaysOpen = false`,点浮层外部或宿主窗口失焦即自动收起;以窗口内遮罩承载的(`FluentContentDialog`、`FluentDrawer`)则点遮罩收起。
- **Esc 语义**:`FluentMessageBoxWindow` 里带 `DialogResult.Cancel` 的按钮被置 `IsCancel`,回车触发主按钮(`IsDefault`)、Esc 触发取消;`FluentContentDialog` 遮罩期间挂宿主窗口 `PreviewKeyDown` 拦 Esc(焦点在不在对话框内都收得到),记 `Result = Close` 并依次触发 `CloseButtonClick`、`Closed`;`FluentPopup` 在 `OnKeyDown` 拦 Esc(焦点需在浮层内,即 `NoActivate = false`;`NoActivate = true` 时按键留在宿主,由宿主转发);`FluentDrawer` 打开期间挂宿主窗口 `PreviewKeyDown`,受 `CloseOnEscape` 开关控制;`FluentToastHost` 为不可聚焦的提醒窗口,无 Esc 语义。

## FluentMessageBox

Fluent 消息框:静态类,弹出一个无边框、圆角、随主题换肤的**模态**窗口,头部为严重级别字形 + 标题,底部一条分隔线下右对齐排按钮,同步返回 `FluentMessageBoxResult`。与蓝本 WinformUi `FluentMessageBox.Show(IWin32Window, text, title, MessageBoxButtons, MessageBoxIcon)` 逐参对应,只是枚举换成本库的 `FluentMessageBoxButtons` / `FluentMessageBoxIcon`,返回值换成本库的 `FluentMessageBoxResult`(WPF 自带的 `MessageBoxResult` 没有 Abort / Retry / Ignore)。

### 静态方法

| 签名 | 说明 |
| --- | --- |
| `static FluentMessageBoxResult Show(string text)` | 只显示正文,无标题无图标,单个 OK 按钮。 |
| `static FluentMessageBoxResult Show(string text, string title)` | 带标题,单个 OK 按钮。 |
| `static FluentMessageBoxResult Show(string text, string title, FluentMessageBoxButtons buttons, FluentMessageBoxIcon icon)` | 不带宿主的完整版。 |
| `static FluentMessageBoxResult Show(Window owner, string text, string title, FluentMessageBoxButtons buttons, FluentMessageBoxIcon icon)` | 完整重载。`owner` 非空且已加载时以它为父级居中(`CenterOwner`);`owner` 为 null 时按屏幕居中(`CenterScreen`)。 |

### 常量

| 常量 | 值 | 说明 |
| --- | --- | --- |
| `DialogWidth` | 440 | 卡片宽度(DIP),与蓝本 440 一致。 |
| `ButtonWidth` | 110 | 按钮宽度。 |
| `ButtonHeight` | 32 | 按钮高度。 |
| `ShadowPadding` | 12 | 卡片外投影留白,防止被透明窗口边界裁掉。 |
| `FooterHeight` | 64 | 底部按钮区高度,蓝本同款。 |
| `ShadowThickness` | `Thickness(12)` | 供模板直接引用的留白。 |

### 枚举

`FluentMessageBoxButtons`(按钮组合,左→右):

| 成员 | 按钮 | 主按钮(Appearance=Primary,IsDefault) | Cancel 钮(IsCancel,Esc) |
| --- | --- | --- | --- |
| OK | OK | OK | — |
| OKCancel | OK、Cancel | OK | Cancel |
| YesNo | Yes、No | Yes | — |
| YesNoCancel | Yes、No、Cancel | Yes | Cancel |
| RetryCancel | Retry、Cancel | Retry | Cancel |
| AbortRetryIgnore | Abort、Retry、Ignore | Retry | — |

`FluentMessageBoxIcon`(级别图标,对应样式触发器里的符号字形与取色):

| 成员 | 字形(Symbol) | 前景令牌 |
| --- | --- | --- |
| None | 不显示(标题也为空时整行头部收起) | — |
| Information | `Info24` | `SystemFillAttentionBrush` |
| Warning | `Warning24` | `SystemFillCautionBrush` |
| Error | `ErrorCircle24` | `SystemFillCriticalBrush` |
| Question | `QuestionCircle24` | `SystemFillAttentionBrush` |

`FluentMessageBoxResult`(返回值):`None`、`OK`、`Cancel`、`Yes`、`No`、`Retry`、`Abort`、`Ignore`。

### FluentMessageBoxWindow(窗口本体)

`FluentMessageBox` 内部承载的 `Window` 子类(`WindowStyle.None` + `AllowsTransparency`、`ShowInTaskbar = false`、`SizeToContent.WidthAndHeight`),按钮文字需要本地化时可直接实例化它复用。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | `""` | 正文(依赖属性)。 |
| Heading | string | `""` | 标题(依赖属性);留空且 Severity 为 None 时头部整行收起。 |
| Buttons | FluentMessageBoxButtons | OK(依赖属性元数据) | 按钮组合,变化即重建底部按钮。 |
| Severity | FluentMessageBoxIcon | None(依赖属性元数据) | 级别图标;`Window.Icon` 已被占用,故沿用信息条的命名。 |
| Result | FluentMessageBoxResult | None | 只读,用户点击的结果。 |
| ButtonContent | `FluentMessageBoxWindow.ButtonContentProvider` 委托 | null | 按钮文字提供方,签名 `string ButtonContentProvider(string defaultText, FluentMessageBoxResult result)`;置空则按宿主 UI 文化取词（中文下是「确定 / 取消 / 是 / 否 / 重试 / 中止 / 忽略」）。传给委托的 `defaultText` **永远是英文原词**，不受文化影响。 |

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| ShowDialog | `FluentMessageBoxResult ShowDialog(Window owner)` | 以指定窗口为父级模态弹出;owner 为空时按屏幕居中。 |
| Close | 继承自 `Window` | 收起窗口。 |

### 示例

```csharp
FluentMessageBoxResult result = FluentMessageBox.Show(this,
    "当前修改尚未保存,确定要放弃它们吗?", "删除记录",
    FluentMessageBoxButtons.YesNoCancel, FluentMessageBoxIcon.Warning);

if (result == FluentMessageBoxResult.Yes)
{
    DeleteSelected();
}

// 本地化按钮文案:直接用窗口本体 + ButtonContent 委托(画廊同款写法)
FluentMessageBoxWindow dialog = new FluentMessageBoxWindow
{
    Text = "选中的 12 个文件将被永久删除,无法恢复。",
    Heading = "删除确认",
    Buttons = FluentMessageBoxButtons.OKCancel,
    Severity = FluentMessageBoxIcon.Warning,
    ButtonContent = delegate(string text, FluentMessageBoxResult boxResult)
    {
        if (boxResult == FluentMessageBoxResult.OK)
        {
            return "删除";
        }

        return boxResult == FluentMessageBoxResult.Cancel ? "先不删" : text;
    }
};

FluentMessageBoxResult custom = dialog.ShowDialog(this);
```

### 备注

- `Show` 是阻塞的模态调用,返回值即用户点击的按钮;内部窗口在返回前已关闭。
- 按钮文字默认按宿主 UI 文化取词（蓝本原词 OK/Cancel/Yes/No/Retry/Abort/Ignore 即 `UiText` 的键名，见 [主题系统](theming.md)）；按钮在每次重建时取词，运行期换文化后改 `Buttons` 或重新弹一次就换词。要完全接管措辞走 `FluentMessageBoxWindow.ButtonContent`，委托参数始终是英文原词。
- 模态关闭时按 `FluentMessageBoxResult` 回写 `Window.DialogResult`(OK/Yes/Retry/Ignore 为 true,Cancel/No/Abort 为 false,None 为 null),仅以 `ShowDialog` 弹出时回写,避免 WPF 在非模态下赋值抛异常。

## FluentContentDialog

Fluent 内容对话框:`ContentControl`,在宿主窗口客户区上压一层半透明烟罩(`SmokeFillDefaultBrush`),中央浮出圆角对话框面板,底部最多三个按钮。对应蓝本 WinformUi 同名类:同样是普通控件、`Show` 不阻塞、不返回 `DialogResult`,结果通过 `Result` / 事件获取;差异在蓝本的"点遮罩只触发 `Closed`",本库点遮罩记 `Result = Close` 并同时触发 `CloseButtonClick` 与 `Closed`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | `""`(依赖属性元数据) | 对话框标题,Semibold 次级字号。 |
| Content | object | null | 继承自 `ContentControl` 的内容位,置于标题下方;样式里内容区 `MinHeight = 60`。 |
| PrimaryButtonText | string | `""`(依赖属性元数据) | 主按钮(强调色)文字;为空该按钮整块折叠。 |
| SecondaryButtonText | string | `""`(依赖属性元数据) | 次按钮文字;为空折叠。 |
| CloseButtonText | string | `UiText.Get("Close")`：中文 `"关闭"`、其余 `"Close"`(依赖属性元数据) | 关闭按钮文字;置空字符串可隐藏。默认值按宿主 UI 文化取词，时机见 [主题系统](theming.md) 的「取词时机」。 |
| Result | FluentContentDialogResult | None | 只读,本次显示的用户选择。 |
| IsOpen | bool | — | 只读,是否正在显示(内部以遮罩宿主是否存在判定)。 |

`FluentContentDialogResult` 枚举:`None`、`Primary`、`Secondary`、`Close`(关闭按钮 / 点遮罩 / Esc 都记 Close)。

常量:`MaxDialogWidth = 520`(面板最大宽度)、`FooterHeight = 64`、`DialogButtonWidth = 130`、`DialogButtonHeight = 32`。

### 事件 / 方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| PrimaryButtonClick | `event EventHandler` | 点主按钮触发,随后自动 `Close`。 |
| SecondaryButtonClick | `event EventHandler` | 点次按钮触发,随后自动 `Close`。 |
| CloseButtonClick | `event EventHandler` | 点关闭按钮、点遮罩或按 Esc 触发,随后自动 `Close`。 |
| Closed | `event EventHandler` | 对话框收起后触发。 |
| Show | `void Show(Window owner)` | 在指定窗口内浮出;立即返回不阻塞。已在显示中或 owner 为 null 时忽略。面板宽度取 `min(520, max(240, owner.ActualWidth - 48))`。 |
| Close | `void Close()` | 收起并还原窗口原本内容,触发 `Closed`;未显示时调用无副作用。 |

### 示例

```xml
<ui:FluentButton Content="提交" Click="OnShowContentDialog" />
```

```csharp
private void OnShowContentDialog(object sender, RoutedEventArgs e)
{
    StackPanel body = new StackPanel();
    body.Children.Add(new FluentLabel { Text = "将要提交的内容", UseSecondaryColor = false, FontSize = 14 });

    FluentContentDialog dialog = new FluentContentDialog
    {
        Title = "确认提交",
        Content = body,
        PrimaryButtonText = "提交",
        SecondaryButtonText = "存草稿",
        CloseButtonText = "取消"
    };

    dialog.PrimaryButtonClick += delegate { SubmitDraft(); };
    dialog.Closed += delegate { Hint.Text = "内容对话框结果:" + dialog.Result; };
    dialog.Show(this);   // 非阻塞,代码继续往下执行
}
```

### 备注

- 非模态窗口级阻塞:遮罩盖在宿主窗口内容之上(`WindowOverlayHost` 把原内容与遮罩、对话框一起重排),宿主窗口本身仍可被系统层面操作;需要真模态请用 `FluentMessageBox`。
- `Show` 后把键盘焦点送进**第一个可见按钮**(主→次→关闭;留空的那颗是 `Collapsed`,收起状态的按钮拿不到焦点),三颗都不可见时才聚焦对话框本体。`Show` 前宿主里正在打字的元素会被记下来,`Close` 时归还焦点。
- Esc 兜底挂在宿主窗口的 `PreviewKeyDown` 上:即使焦点没能进对话框(宿主窗口未激活、或点了正文区),按 Esc 仍等价于点关闭按钮。宿主窗口被关闭时对话框同步 `Close`,不会留下悬空的遮罩宿主。
- 三键点击后都自动关闭,无需在事件里再调 `Close`;要"校验失败不关闭"请自绘窗口。
- 卡片表面用不透明 `SolidBackgroundFillBaseBrush` 加 `SurfaceStrokeFlyoutBrush` 描边;遮罩是浮层规范里允许透底的例外(它本就是烟罩)。

## FluentFlyout

Fluent 浮出层:`ContentControl`,把任意内容以圆角浮窗贴在锚点控件旁,由 WPF `Popup` 承载。对应蓝本 WinformUi `FluentFlyout`(无边框弹出 Form + 自管失焦),WPF 版靠 `StaysOpen = false` 天然获得点外部自动收起,无需移植失焦逻辑。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | object | null | 继承自 `ContentControl` 的内容位。 |
| Placement | PlacementMode | Bottom(`[DefaultValue]` 声明;普通 CLR 属性,未赋值时 `ShowAt` 会把枚举零值兜底回 Bottom) | 相对锚点的弹出方向。 |
| HorizontalOffset | double | 0(`[DefaultValue(0d)]`) | 横向偏移(DIP)。 |
| VerticalOffset | double | 4(`[DefaultValue(4d)]`,普通 CLR 属性,声明值供参考) | 纵向偏移(DIP),蓝本同款留缝。 |
| IsOpen | bool | — | 只读,是否正在显示。 |

常量:`ContentPadding = 8`(浮层内边距,样式 `Padding` 同为 8)。

### 事件 / 方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| Closed | `event EventHandler` | 浮层收起(含点外部 light-dismiss)后触发。 |
| ShowAt | `void ShowAt(FrameworkElement anchor)` | 在锚点旁浮出;已打开、anchor 为 null 时忽略。 |
| Close | `void Close()` | 主动收起浮层。 |

### 示例

```csharp
private FluentFlyout _flyout;

private void OnShowFlyout(object sender, RoutedEventArgs e)
{
    if (_flyout == null)
    {
        StackPanel panel = new StackPanel();
        panel.Children.Add(new FluentLabel { Text = "浮出层里的任意内容", UseSecondaryColor = false, FontSize = 14 });
        panel.Children.Add(new FluentLabel { Margin = new Thickness(0, 4, 0, 0), Text = "点浮层外部会自动收起。" });
        _flyout = new FluentFlyout { Content = panel, VerticalOffset = 6 };
    }

    _flyout.ShowAt(FlyoutAnchor);
}
```

### 备注

- 样式在 `Themes\Controls\FluentDialogs.xaml`:圆角 `OverlayCornerRadius`、`SurfaceStrokeFlyoutBrush` 描边、`DropShadowEffect` 投影,背景写 `AcrylicBackgroundFillDefaultBrush`(本库为实色,见「浮层公共约定」)。
- 浮层收起后内部 `Popup` 即被释放,再次 `ShowAt` 会重建;同一实例不要并行打开两次(`IsOpen` 为 true 时重复调用直接忽略)。
- `Closed` 每次收起只广播一次:主动 `Close()` 会先摘掉旧 `Popup` 的回调再关它,light-dismiss 之后补调 `Close()` 也不会二次触发;旧浮层迟到的回调被识别并丢弃,不会把刚重建的新浮层误拆。

## FluentPopup

Fluent 无边框浮层宿主:`ContentControl`,把自身内容装进 `Popup` 贴在锚点下方(放不下自动翻到上方),是蓝本 `FluentPopupForm`(ComboBox / AutoSuggestBox / 各 picker 共用的浮窗)的 WPF 对应物。控件本体被搬进浮层内渲染,`Popup` 天然无框、不占任务栏、总浮在主窗之上,`CS_DROPSHADOW` 由样式里的 `DropShadowEffect` 替代。蓝本没有而本库新增:`IsOpen` 依赖属性(可双向绑定,替代过程式 Show/Close)与 `Placement` / `HorizontalOffset` / `VerticalOffset` 定位参数。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | object | null | 继承自 `ContentControl` 的浮层内容。 |
| IsOpen | bool | false(依赖属性元数据) | 是否正在显示;**默认双向绑定**(`BindsTwoWayByDefault`),light-dismiss 收起后回写 false;置值即开关,等价蓝本 `Show`/`Close`。 |
| NoActivate | bool | false(`[DefaultValue]`,普通 CLR 属性) | 焦点策略:false(默认)打开时把键盘焦点收进浮层,Esc 与方向键直接可用(等价蓝本激活浮窗);true 时焦点留在宿主,供"边打字边选建议"的场景(蓝本 `WM_MOUSEACTIVATE/MA_NOACTIVATE` 同款)。 |
| Placement | PlacementMode | Bottom(`[DefaultValue]` 声明) | 相对锚点的弹出方向;默认下方,放不下由 `Popup` 自动翻到上方(替代蓝本手工翻转)。 |
| HorizontalOffset | double | 0(`[DefaultValue(0.0)]`) | 横向偏移(DIP)。 |
| VerticalOffset | double | 4(`[DefaultValue(4.0)]`,声明值) | 纵向偏移(DIP),与库内各浮层一致。 |

常量:`MinimumPopupWidth = 120`——未指定宽度时浮层最小宽度(DIP),对应蓝本 `Math.Max(anchor.Width, 120)`。

### 方法

| 签名 | 说明 |
| --- | --- |
| `void ShowBelow(FrameworkElement anchor)` | 在锚点下方浮出;宽度取 `max(anchor.ActualWidth, MinimumPopupWidth)`,高度按内容自适应。 |
| `void ShowBelow(FrameworkElement anchor, double popupHeight)` | 同上并指定高度;`popupHeight` 为 NaN 或 ≤0 表示按内容自适应。 |
| `void ShowBelow(FrameworkElement anchor, double popupHeight, double popupWidth)` | 蓝本同名三参重载;`popupWidth` 为 NaN 或 ≤0 时回退锚点宽度算法。宽高都夹进主屏工作区(`SystemParameters.WorkArea`),超出部分被收回来;anchor 为 null 时忽略。 |
| `void Close()` | 收起浮层,对应蓝本 `Close()`。 |

### 事件

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| Opened | `event EventHandler` | 浮层显示后触发(对应蓝本 `Form.Shown` 时机)。 |
| Closed | `event EventHandler` | 浮层收起后触发(含 light-dismiss 与 Esc)。 |

### 示例

```xml
<ui:FluentButton x:Name="AnchorButton" Content="选择项" Click="OnPickBelow" />

<ui:FluentPopup x:Name="PickPopup" Width="240">
    <ui:FluentDropDownList x:Name="PickList" Height="224"
                          ItemClicked="OnPickListClicked" />
</ui:FluentPopup>
```

```csharp
private void OnPickBelow(object sender, RoutedEventArgs e)
{
    PickPopup.ShowBelow(AnchorButton, 232.0, 260.0);
}

private void OnPickListClicked(object sender, EventArgs e)
{
    PickPopup.Close();
}
```

### 备注

- 样式在 `Themes\Controls\FluentOverlay.xaml`:外壳 Border 背景取不透明 `SolidBackgroundFillQuarternaryBrush`,描边 `CardElevationBorderBrush` + `OverlayCornerRadius`,投影 `DropShadowEffect`(BlurRadius 18 / ShadowDepth 4 / Opacity 0.22)——库内浮层统一立体描边,观感与各 picker 一致。
- light-dismiss:`Popup.StaysOpen = false`,点浮层外部或宿主失焦即收起并把 `IsOpen` 回写 false;Esc 在 `OnKeyDown` 收起,但焦点必须在浮层内(`NoActivate = false`)才收得到。
- XAML 里内联书写的 `FluentPopup` 已有逻辑父级,打开前控件会把自己从父级(Panel / 内容位 / ItemsControl / 视觉树装饰器)摘下交给 `Popup` 托管,避免"已是其它元素的逻辑子元素"异常。
- 主题切换时外壳画刷走 DynamicResource 自动刷新,控件仅兜底 `InvalidateVisual`。

## FluentDropDownList

Fluent 下拉列表:派生自 `ListBox` 的可绑定候选列表,行高 32、悬停淡底、选中左侧 3×16 强调色指示条,配合 `FluentPopup` 使用(蓝本把它塞在 `FluentPopupForm` 里)。蓝本自绘维护的 `Items/DataSource/DisplayMember/ValueMember/SelectedValue`、滚动、↑/↓/Home/End 导航在 WPF 全部由原生 `Selector` 体系承担;蓝本名保留为兼容别名,原生名是主用法。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ItemsSource | `IEnumerable` | null | 原生绑定入口(主用法);蓝本 `DataSource` 的原生对应。 |
| SelectedItem / SelectedIndex / SelectedValue | object / int / object | — | 原生 `Selector` 能力;`SelectedValue` 在取值路径为空时返回条目本身,置 null 清空选中(蓝本语义)。 |
| DisplayMemberPath | string | `""` | 原生显示成员路径(主用法)。 |
| SelectedValuePath | string | `""` | 原生取值成员路径(主用法)。 |
| ItemHeight | double | 32.0(依赖属性元数据,影响测量) | 单行条目高度(DIP);条目样式按祖先绑定读取。蓝本为只读常量,此处放宽可调。 |
| TextSelector | `Func<object, string>` | null(依赖属性元数据) | 代码侧文字选择器;取字优先级 TextSelector > DisplayMember > `ToString()`(蓝本同款)。 |
| DataSource | object | null | 蓝本兼容别名:普通集合转交 ItemsSource;DataTable / DataSet(配 DataMember)经 `IListSource` / 反射取 `DefaultView` 展平。 |
| DataMember | string | `""` | 蓝本兼容别名:数据源为 DataSet 时选表。 |
| DisplayMember | string | `""` | 蓝本兼容别名,底层即 `DisplayMemberPath`。 |
| ValueMember | string | `""` | 蓝本兼容别名,底层即 `SelectedValuePath`。 |

### 事件 / 方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| ItemClicked | `event EventHandler` | 条目上抬起左键、或在焦点条目上按 Enter 时触发(蓝本同名)。 |
| SelectedIndexChanged | `event EventHandler` | 选中下标变化后触发,由原生 `SelectionChanged` 转发(蓝本同名)。 |
| GetItemText | `string GetItemText(object item)` | 按 TextSelector > DisplayMemberPath > ToString 的优先级取条目显示文字(蓝本 GetItemText 语义)。 |
| OnItemClicked / OnSelectedIndexChanged | `protected virtual void(EventArgs e)` | 触发器虚方法,蓝本同名可覆写。 |

条目容器为 `FluentDropDownListItem`(派生 `ListBoxItem`),手写 XAML 条目时原样使用。

### 示例

```xml
<ui:FluentPopup x:Name="ListPopup" Width="240">
    <ui:FluentDropDownList x:Name="CityList" Height="224"
                           DisplayMember="Name" ValueMember="Code"
                           ItemClicked="OnCityPicked" />
</ui:FluentPopup>
```

```csharp
private void OnOpenList(object sender, RoutedEventArgs e)
{
    CityList.DataSource = AppSettings.Cities;
    ListPopup.ShowBelow((FrameworkElement)sender);
}

private void OnCityPicked(object sender, EventArgs e)
{
    object code = CityList.SelectedValue;
    ListPopup.Close();
}
```

### 备注

- 样式在 `Themes\Controls\FluentOverlay.xaml`:列表本体透明无边框(设计上进 `FluentPopup`,表面已不透明);条目行矩形 Margin 4,2、圆角取 `ControlCornerRadius`,悬停底 `SubtleFillSecondaryBrush`、选中底 `AccentFillTertiaryBrush`(强调色派生淡底,等效蓝本 AccentColor 与 SubtleFillSecondary 的 GDI+ 混合),选中指示条 3×16、圆角 1.5、`SystemAccentColorPrimaryBrush`,文字左缘内缩 16、禁用时 `TextFillDisabledBrush`。
- 滚动、键盘导航、虚拟化沿用原生 `ListBox`(内部滚轮走 `FluentScrollViewer`),无需移植蓝本的 `_scrollOffset` / `EnsureVisible`。

## FluentToast(含 FluentToastHost)

应用内 Fluent 通知:`FluentToast` 是纯数据类(标题 / 正文 / 级别 / 时长),`Show()` 弹出一张右上角滑入的无边框卡片并返回承载它的 `FluentToastHost : Window`;多条自动按 12 DIP 间距自上而下堆叠,一组排到放不下时收起最旧一条(最新那条永远保位),悬停暂停计时、移开后按剩余时间续计,到时淡出关闭。对应蓝本同名 `FluentToast`(纯数据类 + `Show()`)与内部 `FluentToastHost : Form`、`FluentToastManager`,静态重载签名一致。排布原点有两种(见 `ToastAnchor`):默认钉在**主屏工作区**右上角,也可锚定到某个**应用窗口**右上角并跟随它移动 / 缩放 / 最大化 / 跨屏——锚定按窗口分组,各窗各成一叠。蓝本后来把未锚定的一叠挪成「新条钉右下角、整叠向上生长」,本库刻意保持右上角,让两种排布共用同一个角。

### ToastAnchor

| 成员 | 说明 |
| --- | --- |
| `WorkArea` | 按 `SystemParameters.WorkArea`(主屏工作区)右上角排布。1.0.5 及以前的唯一行为,也是不传 `owner` 时的默认值;蓝本现已改成右下角起向上生长,本库保持右上角。 |
| `OwnerWindow` | 按 `Window.Owner` 的右上角排布,随其移动 / 缩放 / 最大化 / 跨屏实时重排。该模式下宿主不再全局置顶(`Topmost = false`):从属关系已保证它压在 owner 之上,置顶反而会盖住无关应用。没给出锚定窗口时退回 `WorkArea` 排布,置顶也照样留着。 |

### FluentToast 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | null | 标题(粗体行);与正文同时给出时各占一行。 |
| Message | string | null | 正文。 |
| Severity | InfoBarSeverity | Informational | 严重级别,决定图标、圆底与卡片淡背景;枚举成员 `Informational` / `Success` / `Warning` / `Error`(定义见 FluentInfoBar)。 |
| Duration | TimeSpan | 4 秒 | 自动消失前的停留时长;下限 500ms,悬停期间暂停。 |
| Owner | Window | null | 锚定宿主:给定时通知挂在该窗口之上,并随它移动 / 缩放 / 最小化恢复。`Anchor = OwnerWindow` 时排布原点取它的右上角;`Anchor = WorkArea` 时只借它做 z-order 与最小化联动,位置仍是屏幕角。 |
| Anchor | ToastAnchor | WorkArea | 排布原点模式,默认与旧版本一致。 |
| OwnerTopInset | double | `double.NaN`(自动) | 锚定窗口时整叠通知额外下移的 DIP 数,用来避开自定义标题栏。自动时:owner 是延伸标题栏的 `FluentWindow` 则取它的 `TitleBarHeight`(默认 48),否则取 0。 |

### FluentToast 静态方法 / 实例方法

| 签名 | 说明 |
| --- | --- |
| `static FluentToastHost Show(string title, string message, InfoBarSeverity severity = InfoBarSeverity.Informational, TimeSpan? duration = null, Window owner = null)` | 一步显示一条通知,返回宿主窗口。`owner` 给定时按它的右上角排布、跟随其变化、`Topmost` 摘掉;传 null 即屏幕工作区角。全为可选尾参,`Show(t, m, severity, owner: w)` 这类具名写法直接可用。 |
| `static FluentToastHost Show(string title, string message, InfoBarSeverity severity, TimeSpan? duration)` | 1.0.5 及以前的四参重载,为二进制兼容原样保留(标了 `[EditorBrowsable(Never)]`,IDE 不再提示),内部转调上面的重载。按旧签名编译过的程序集无需重编;新代码不必再写这个形式。 |
| `FluentToastHost Show()` | 显示这条通知,返回承载它的宿主窗口供高级处理。 |

### FluentToastHost

无边框顶层 `Window`(`WindowStyle.None` + `AllowsTransparency`、`ShowInTaskbar = false`、`ShowActivated = false` + `Focusable = false` 不抢激活、`Topmost = true`),对应蓝本 `ShowWithoutActivation`。`Topmost` 只在 `Anchor = WorkArea` 时保留:改成 `OwnerWindow` 会立刻摘掉置顶(见 `ToastAnchor`)。

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | — | 直接沿用 `Window.Title`(无边框且不进任务栏,无副作用),不再另注册同名依赖属性。 |
| Message | string | `""`(依赖属性元数据) | 正文。 |
| Severity | InfoBarSeverity | Informational(依赖属性元数据) | 严重级别,驱动模板取色触发器。 |
| Anchor | ToastAnchor | WorkArea(依赖属性元数据) | 排布原点模式。变更时同步置顶、补/撤窗口跟随订阅并重排。锚定窗口取自 `Window.Owner`(或 `FluentToast.Owner`),没有锚定窗口时仍按屏幕工作区角排布。 |
| OwnerTopInset | double | `double.NaN`(自动,依赖属性元数据) | 锚定窗口时整叠额外下移的 DIP 数,只在 `OwnerWindow` 下生效;`NaN` 表示自动让开 `FluentWindow` 的自定义标题栏。变更即重排。 |
| Dismiss | 方法 | — | `void Dismiss()` 立即开始淡出收起(蓝本内部同名方法公开化)。 |

常量:`CardWidth = 340`、`CardHeightFull = 74`(标题+正文双行)、`CardHeightCompact = 50`(单行)、`MinAutoDismissMs = 500`、`ScreenMargin = 12`(与屏幕边缘及相邻卡片间距)。

### 示例

```csharp
FluentToastHost host = FluentToast.Show("已同步完成", "3 个文件已上传到云端。",
    InfoBarSeverity.Success, TimeSpan.FromSeconds(6));

// 也可以提前主动收起
host.Dismiss();

// 纯数据类用法
FluentToast toast = new FluentToast
{
    Title = "连接中断",
    Message = "将在 5 秒后自动重连。",
    Severity = InfoBarSeverity.Warning
};

toast.Show();

// 锚定到当前窗口:跟随移动 / 缩放 / 最大化,同窗堆叠一叠,不遮挡无关应用
FluentToast.Show("打印完成", "任务清单已出纸。",
    InfoBarSeverity.Success, TimeSpan.FromSeconds(6), this);

// 数据类同款写法,并可自行指定让开标题栏的距离
FluentToast pinned = new FluentToast
{
    Title = "磁盘空间不足",
    Message = "导出前请清理缓存目录。",
    Severity = InfoBarSeverity.Warning,
    Owner = ownerWindow,
    Anchor = ToastAnchor.OwnerWindow,
    OwnerTopInset = 56
};

pinned.Show();
```

### 备注

- 卡片视觉在 `Themes\Controls\FluentNotification.xaml`:表面底色取不透明 `SolidBackgroundFillQuarternaryBrush`,严重级别半透明背景(`SystemFillSuccessBackgroundBrush` / `SystemFillCautionBackgroundBrush` / `SystemFillCriticalBackgroundBrush`,信息级 `SystemFillAttentionBackgroundBrush`)叠在其上,等效蓝本 BlendOverParent 且不透出窗口下方内容;描边 `CardStrokeDefaultSolidBrush`、圆角 `CardCornerRadius`;24 圆底严重级图标(字形恒用反色文字令牌,仅浅色主题 Warning 改用 `TextFillPrimaryBrush`,与蓝本特例一致)、右侧 22×22 关闭钮(`PART_Dismiss`,悬停 `SubtleFillSecondaryBrush`)。
- 淡入约 `FluentMetrics.MediumAnimationDuration`、淡出约 `SlowAnimationDuration`(`DoubleAnimation` 替代蓝本逐帧定时器)。
- 悬停只**暂停**倒计时并冻结剩余毫秒(蓝本同名 `_deadline` / `_remaining`),移开按剩余时间续计;反复擦过卡片不会把它永久留在屏上。退场一旦开始,再悬停也改不写回来。
- 内部静态 `FluentToastManager` 按锚点分组排布:未锚定的按「`SystemParameters.WorkArea` 右上角、自上而下 12 DIP 间距」;锚定的以该窗口右上角为原点各成一叠(同一窗口的多条互相堆叠,不同窗口互不影响)。一组排到超出底界时收起最旧一条而不是停到屏外继续计时(新来的那条永远保位)。应用主窗口关闭或调度器开始关闭时立刻收起全部在屏通知,避免残留窗口拖住进程退出。
- 锚定全程只用 DIP 窗口坐标,不做 `PointToScreen` 物理像素换算:WPF 的 `Window.Left/Top` 与 `SystemParameters.WorkArea` 同为设备无关坐标,多屏 / 非 100% DPI 下天然一致。唯一的例外是**最大化**——此时 WPF 报的窗口矩形含越出工作区的那圈外框(`Left/Top` 常为负),改用 DWM 实际绘制的外框(`DwmGetWindowAttribute` + `DWMWA_EXTENDED_FRAME_BOUNDS`,再经 `CompositionTarget.TransformFromDevice` 换回 DIP),通知才贴得到真正的屏幕边而不越界。
- 锚定窗口尚未建立 HWND 时(如窗口还没 `Show()`),从属关系挂 `SourceInitialized` 补建,本轮先按屏幕角排布,等它显示或移动后自会重排;owner 是 `FluentWindow` 且 `ExtendsContentIntoTitleBar = true` 时整叠自动下移 `TitleBarHeight`(默认 48 DIP)让开自定义标题栏,`OwnerTopInset` 给显式值可覆盖。
- 跟随订阅按窗口引用计数共用一组(`LocationChanged` / `SizeChanged` / `StateChanged` 触发重排,`Closed` 收起整叠),同窗口最后一条通知收起时对称退订,不留事件泄漏。owner 最小化时从属窗口随之隐藏(WPF 原生行为),恢复后自动回到原位。

## FluentDrawer

滑入式侧面板:`ContentControl`,从其所在容器(或经 `ShowIn` 注入的宿主窗口)的某条边滑入,带 `CubicEase` 缓出动画,可选半透明遮罩,点遮罩 / Esc 关闭。对应蓝本 WinformUi `FluentDrawer : Panel`(铺满 Parent 的自绘面板),本库改为遮罩 + 滑层在自身模板内同层渲染;开合属性、事件、方法全部同名,中途反向开合沿用蓝本"从当前进度续跑"语义(剩余时长按蓝本 `Spent()` 同一反函数 `duration × (1-q)^(1/3)` 折算)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | object | null | 继承自 `ContentControl` 的面板内容。 |
| Placement | FluentDrawerPlacement | Left(依赖属性元数据) | 滑入所来自的边;枚举成员 `Left` / `Right` / `Top` / `Bottom`(与蓝本同名同序)。 |
| PanelWidth | double | 280(依赖属性元数据) | 面板厚度(DIP),强制钳位下限 24;蓝本为设备像素,WPF 用逻辑像素。 |
| Duration | int | 240(依赖属性元数据,钳位 ≥0) | 滑动时长(毫秒);0 表示瞬开瞬关(蓝本同款)。 |
| ShowScrim | bool | true(依赖属性元数据) | 是否压暗面板背后内容并允许点遮罩关闭。 |
| ScrimOpacity | double | 0.55(依赖属性元数据,钳位 0..1) | 遮罩强度;0.55 即本库标准烟罩,`SmokeFillDefaultBrush` 按进度与强度折算不透明度,更大只封顶不加深。 |
| CloseOnScrimClick | bool | true(依赖属性元数据) | 点遮罩是否关闭(仅在完全展开后生效)。 |
| CloseOnEscape | bool | true(依赖属性元数据) | 按 Esc 是否关闭。 |
| IsOpen | bool | false | 只读,面板是否已完全打开。 |
| IsAnimating | bool | false | 只读,是否正在滑动。 |

常量:`DefaultPanelWidth = 280`、`MinPanelWidth = 24`、`DefaultDurationMs = 240`、`DefaultScrimOpacity = 0.55`。

### 事件 / 方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| Opening | `event CancelEventHandler` | 滑入开始前触发;置 `Cancel = true` 可阻止打开(蓝本同名)。 |
| Closing | `event CancelEventHandler` | 滑出开始前触发,仅面板已完全打开时派发;置 `Cancel` 可保持打开。 |
| Opened | `event EventHandler` | 完全打开后触发。 |
| Closed | `event EventHandler` | 完全收起后触发。 |
| Open | `void Open()` | 滑入;未挂进任何容器(Parent 为 null)时不做任何事。 |
| Close | `void Close()` | 滑出;滑入途中调用则原地反向,滑出途中调用不做任何事。 |
| Toggle | `void Toggle()` | 开着就关,关着就开(蓝本同名)。 |
| ShowIn | `void ShowIn(Window owner)` | 借 `WindowOverlayHost` 挂到宿主窗口之上并滑入,等价蓝本"铺满 Parent"的零摆放用法;owner 为 null 或已挂载时忽略。 |

### 示例

```xml
<Grid>
    <!-- 抽屉与要覆盖的内容放在同一布局区域即可 -->
    <ui:FluentButton Content="打开设置面板" HorizontalAlignment="Left"
                     Click="OnToggleDrawer" />

    <ui:FluentDrawer x:Name="SettingsDrawer" Placement="Right" PanelWidth="320">
        <StackPanel Margin="16">
            <ui:FluentLabel Text="设置" UseSecondaryColor="False" FontSize="16" />
        </StackPanel>
    </ui:FluentDrawer>
</Grid>
```

```csharp
private void OnToggleDrawer(object sender, RoutedEventArgs e)
{
    SettingsDrawer.Toggle();
}

// 零摆放:直接盖到某个宿主窗口上
private void OnShowInMainWindow(object sender, RoutedEventArgs e)
{
    FluentDrawer drawer = new FluentDrawer
    {
        Placement = FluentDrawerPlacement.Bottom,
        PanelWidth = 200,
        Content = new FluentLabel { Text = "从底部滑入" }
    };

    drawer.ShowIn(Application.MainWindow);
}
```

### 备注

- 样式在 `Themes\Controls\FluentNotification.xaml`(与通知同字典):面板表面取不透明 `SolidBackgroundFillQuarternaryBrush`——蓝本这里用的 `LayerFillDefault` 是半透明,本库改为不透明以免透出下层内容;1px 内沿描边 `SurfaceStrokeFlyoutBrush` 的朝向按 `Placement` 由模板触发器换边;遮罩 `PART_Scrim` 用 `SmokeFillDefaultBrush`,是"浮层表面不透明"规则的唯一例外(遮罩本就要求透底)。
- Esc 拦截方式:打开期间挂宿主窗口 `PreviewKeyDown`,等价蓝本在父级链上 `ProcessCmdKey`;退场 / 卸载时摘除。父容器尺寸变化无需重算,由 WPF 布局自动完成。
- 收起态整个控件 `Visibility.Collapsed`,不占布局。
