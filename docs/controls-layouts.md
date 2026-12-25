# 控件 · 布局与容器

> Language: [English](en/controls-layouts.md) | 简体中文 <!--lang-->

本文档覆盖 WpfUi.Common 中卡片、容器与布局相关的十九个类型:`FluentCard`、`FluentCardAction`、`FluentCardColor`、`FluentExpander`、`FluentCardExpander`、`FluentElementGroup`、`FluentWatermark`、`FluentClientAreaBorder`、`FluentStatusStrip`(含条目类 `FluentStatusStripItem` / 排版面板 `FluentStatusStripPanel`)、`FluentSplitContainer`、`FluentFlexPanel`、`FluentRelativePanel`(含约束类 `FluentRelativePlacement`)、`FluentCirclePanel`、`FluentHoneycombPanel`、`FluentWaterfallPanel`、`FluentUniformGrid`、`FluentWrapPanel`、`FluentLayoutPanel`(面板公共基类)、`FluentArc`。全部位于命名空间 `WpfUi.Common.Controls`,构造时经 `ApplicationThemeManager.EnsureInstalled` 兜底注入主题令牌,换肤时自动重绘。属性、事件与默认值均以源码为准;默认圆角、控件高度等非颜色令牌见 `Theming/FluentMetrics.cs`(CardCornerRadius = 8、PageMargin = 12、ControlBorderThickness = 1 等)。

XAML 示例统一使用命名空间声明:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

## FluentCard

Fluent 卡片:一层圆角表面加 1px 描边,承载任意单元素内容;对应蓝本 WinForms 的容器型 `FluentCard`,WPF 版用 `ContentControl` 表达同一语义,放多个子元素时在内部自行嵌 `StackPanel` / `Grid` 等面板。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | 8(取自 FluentMetrics.CardCornerRadius) | 卡片圆角半径,变更触发重排(AffectsMeasure)。 |
| Content | object | null | 卡片内容(继承自 ContentControl);单个元素,多用子项请嵌面板。 |
| Padding | Thickness | 12(取自 FluentMetrics.PageMargin) | 内容内边距;静态构造对 PaddingProperty 覆写了元数据默认值。 |
| Background | Brush | 样式设 CardBackgroundFillDefaultBrush | 表面底色,主题令牌动态引用。 |
| BorderBrush | Brush | 样式设 CardStrokeDefaultBrush | 描边画笔。 |
| BorderThickness | Thickness | 样式设 CardBorderThickness(1) | 描边粗细。 |

### 示例

```xml
<ui:FluentCard Margin="0,0,0,12">
    <StackPanel>
        <ui:FluentLabel Text="标题" FontSize="16" />
        <ui:FluentLabel Text="说明文字" UseSecondaryColor="True" />
    </StackPanel>
</ui:FluentCard>
```

### 备注

- 样式模板为「Border(圆角 + 描边)+ ContentPresenter」,Foreground 取 TextFillPrimaryBrush,字体取 UiTextFontFamily / BodyFontSize;圆角大于 8 或需要平角时直接设 CornerRadius。
- 需要可点击语义时改用 `FluentCardAction`,需要状态色条时改用 `FluentCardColor`。
- 纯容器口径:`FluentCard` 的 `Focusable` 与 `IsTabStop` 都是 False(蓝本 `FluentCard` 派生自 `Panel`),既不占 Tab 位,也不可能因拿到键盘焦点而被套一圈焦点框——宿主不必再为「点一下面板就多出外边框」去写零 Trigger 的覆盖样式。库里同口径的还有 `FluentCardColor`、`FluentClientAreaBorder`、`FluentStatusStrip` / `FluentStatusBar`、`FluentArc`,以及 `controls-feedback.md` 的 `FluentEmptyState` / `FluentInfoBadge` / `FluentInfoBar` / `FluentProgressBar` / `FluentProgressRing` / `FluentStepBar`、`controls-collections.md` 的 `FluentTimeline` / `FluentTimelineItem`、`controls-widgets.md` 的 `FluentTransitioningContentControl`。要可点击语义就用 `FluentCardAction`;若宿主自己把容器设回 `Focusable=True`,焦点框样式也得自己给(库不再代设)。

## FluentCardAction

可点击卡片:整张卡即一个按钮,支持 `Command` 与键盘 Enter / Space,悬停与按下时表面底色递进变化。蓝本 `FluentCardAction` 直接派生自 FluentCard,WPF 版为拿到命令绑定与焦点语义改挂 `Button`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | CornerRadius | 8(取自 FluentMetrics.CardCornerRadius) | 卡片圆角,AffectsMeasure。 |
| Content | object | null | 卡片内容(继承自 Button.Content)。 |
| Command | ICommand | null | 点击执行的命令(继承自 ButtonBase)。 |
| CommandParameter | object | null | 命令参数(继承自 ButtonBase)。 |
| Padding | Thickness | 12(取自 FluentMetrics.PageMargin) | 内容内边距,静态构造覆写元数据默认值。 |
| IsEnabled | bool | true | 禁用时样式换 ControlFillDisabledBrush 底、禁用色文字(继承自 UIElement)。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| Click | 继承自 Button;点击或 Enter / Space 触发,命令随之执行。 |

### 示例

```xml
<ui:FluentCardAction Command="{Binding OpenSettingsCommand}" Margin="0,0,0,12">
    <StackPanel Orientation="Horizontal">
        <ui:FluentSymbolIcon Symbol="Settings24" Margin="0,0,10,0" />
        <ui:FluentLabel Text="打开设置" />
    </StackPanel>
</ui:FluentCardAction>
```

### 备注

- 样式默认 Cursor=Hand、HorizontalContentAlignment=Left、VerticalContentAlignment=Top,并挂库内统一焦点框(UiFocusVisual)。
- 悬停底色 CardBackgroundFillSecondaryBrush、按下 SolidBackgroundFillTertiaryBrush,均由样式触发器处理,无需代码干预。

## FluentCardColor

带左侧色条的卡片,用于在列表里标记状态;派生自 `FluentCard`,因此其全部属性(含 CornerRadius、Content、Padding)同样可用。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| AccentColor | Color | Colors.Transparent | 色条颜色;保持 Transparent 表示「未指定」,由样式回落到主题强调色(对应蓝本 Color.Empty 语义)。 |
| CornerRadius | CornerRadius | 8(继承 FluentCard) | 卡片圆角。 |
| Content | object | null(继承) | 卡片内容。 |
| Padding | Thickness | 12(继承) | 内容内边距。 |

### 示例

```xml
<ui:FluentCardColor Margin="0,0,0,8">
    <ui:FluentLabel Text="同步中……" />
</ui:FluentCardColor>

<!-- 自定义色条:AccentColor 保持 Transparent 则跟随主题强调色 -->
<ui:FluentCardColor AccentColor="#D13438" Margin="0,0,0,8">
    <ui:FluentLabel Text="同步失败,点击重试" />
</ui:FluentCardColor>
```

### 备注

- 色条在模板里是一条宽 4 DIP、圆角 2、上下留 5 的竖条,先铺主题强调色底、再叠一层 AccentColor 换算的画刷,因此非 Transparent 时覆盖强调色。
- 这条 `Color` → `Brush` 的换算由公开的 `ColorToBrushConverter`(`WpfUi.Common.Converters`)承担:非 `Color` 给 `UnsetValue`、`A == 0` 给 `Brushes.Transparent`(即「未设色」,交给样式触发器回落),其余给冻结后的 `SolidColorBrush`;`ConvertBack` 反向取 `SolidColorBrush.Color`。静态共用实例可直接引用:`{x:Static ui:ColorToBrushConverter.Instance}`(`WpfUi.Common.Converters` 已映射进库的 `ui:` 命名空间),省掉在资源里逐处声明。

## FluentExpander

折叠面板:48 DIP 表头 + 可展开内容,表头箭头随展开状态旋转 180 度;对应蓝本 `FluentExpander`,往 `Content` 赋值即可(蓝本的 ContentPanel 在 WPF 里就是内容槽)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| HeaderIcon | IconElement | null | 表头左侧图标;可直接赋 `SymbolRegular` 枚举值(依赖属性经 IconElement.CoerceIcon 强制转换),空枚举不显示。对外类型声明为 object 属性包装为 IconElement。 |
| CornerRadius | CornerRadius | 8(取自 FluentMetrics.CardCornerRadius) | 整体圆角,AffectsMeasure。 |
| Header | object | null | 表头内容(继承自 Expander),支持访问键(RecognizesAccessKey)。 |
| IsExpanded | bool | false(静态构造覆写元数据) | 展开状态;赋值触发 ExpandedChanged。 |
| Content | object | null | 展开区内容(继承自 HeaderedContentControl / Expander)。 |
| ExpandDirection | ExpandDirection | Down(继承) | 原生 Expander 属性;当前库内样式按向下展开绘制。 |
| Background | Brush | 样式设 Transparent | 表面底色。 |
| BorderBrush / BorderThickness | Brush / Thickness | DividerStrokeDefaultBrush / 1 | 外框分隔线。 |

另有常量 `FluentExpander.HeaderHeight = 48`(表头最小高度,DIP)。

### 事件

| 事件 | 说明 |
| --- | --- |
| ExpandedChanged | EventHandler 常规事件;IsExpanded 属性变化(点击表头或代码赋值)时触发,语义等同蓝本同名事件。 |

### 示例

```xml
<ui:FluentExpander Header="高级选项" Margin="0,0,0,12">
    <ui:FluentExpander.HeaderIcon>
        <!-- 也可直接写 HeaderIcon="Settings24" 由强制回调转换 -->
    </ui:FluentExpander.HeaderIcon>
    <StackPanel>
        <ui:FluentCheckBox Content="启用自动同步" Margin="0,4" />
        <ui:FluentCheckBox Content="启动时恢复会话" Margin="0,4" />
    </StackPanel>
</ui:FluentExpander>
```

### 备注

- 表头为自绘 ToggleButton(Focusable=False):悬停出现 SubtleFillColorSecondary 底,右侧 Chevron 用系统字形 E70D,展开后旋转 180 度;展开区直接显隐,与蓝本一致(无展开动画)。
- 展开区内边距为样式写死的 12,4,12,12,顶部带 1px 分隔线。

## FluentCardExpander

以卡片表面呈现的折叠面板:除样式底色/描边改为卡片令牌外,行为与 `FluentExpander` 完全一致(样式 BasedOn FluentExpander,Background 设 CardBackgroundFillDefaultBrush、BorderBrush 设 CardStrokeDefaultBrush)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| (继承) | — | — | 全部属性与 FluentExpander 相同:HeaderIcon、CornerRadius(8)、Header、IsExpanded、Content 等;本类未新增依赖属性。 |

### 事件

继承 `FluentExpander.ExpandedChanged`,语义不变。

### 示例

```xml
<ui:FluentCardExpander Header="网络诊断" Margin="0,0,0,12">
    <ui:FluentLabel Text="点击展开查看各项检测结果。" UseSecondaryColor="True" />
</ui:FluentCardExpander>
```

## FluentElementGroup

元素分组面板:给每个子项分配一个等大的单元格,超出可用面积自动折行(放不下的项折叠隐藏),并支持「当前选中项」高亮;派生自 `FluentLayoutPanel`。相对蓝本的两点差异:折行基准由「控件实际宽高」改为「Measure 传入的可用面积」,可直接放进 StackPanel、Grid 等自动尺寸宿主;选中语义(SelectedIndex / IsSelected / SelectionChanged)是蓝本没有、WPF 侧补齐的能力。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CellWidth | double | 0 | 单元格宽度(DIP);0 表示取最宽子项的自然宽度(不低于 MinimumCellSize = 24);NaN 与负值按 0,正无穷与超大值夹到 MaxCellSize = 4096(强制回调)。 |
| CellHeight | double | 0 | 单元格高度(DIP);0 表示取最高子项的自然高度(同上);钳制规则同 CellWidth。 |
| Gap | double | 6(DefaultGap) | 相邻单元格之间的水平/垂直间距;NaN 与负值按 0,正无穷与超大值夹到 MaxCellSize = 4096(强制回调)。 |
| MaxRows | int | 0 | 行数上限,0 表示不限;超出容量的子项折叠隐藏。 |
| MaxColumns | int | 0 | 列数上限,0 表示按可用宽度自动决定;超出容量的子项折叠隐藏。 |
| Direction | FluentElementGroupDirection | LeftToRight | 填充方向:LeftToRight 自左向右折行,TopToBottom 自上向下折列。 |
| SelectedIndex | int | -1 | 选中项零基下标,-1 无选中;越界会被夹到有效范围;变更重绘(AffectsRender)。 |
| SelectedItem | UIElement | null | 当前选中子项;只读依赖属性(Browsable(false)),随 SelectedIndex 同步。 |
| Padding | Thickness | 6(静态构造对 FluentElementGroup 覆写为 DefaultGap) | 面板内边距(继承自 FluentLayoutPanel)。 |
| CornerRadius | CornerRadius | 0,0,0,0(继承) | 圆角大于 0 时按圆角绘制背景并裁剪子项。 |

附加属性(写在子项上):

| 附加属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ui:FluentElementGroup.IsSelected | bool | false | 标记该子项为所属分组的选中项;置真等价于把分组 SelectedIndex 指向它,反向亦同,故 XAML 可直接写。XAML 预置标记由面板在布局完成后(Dispatcher Loaded 优先级)自动收编。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectionChanged | 路由事件(Bubble,SelectionChangedEventHandler);选中项变化后触发,负载为 SelectionChangedEventArgs(added / removed 子项)。 |

另提供方法:`Select(int index)`(越界按 -1 处理)与 `ClearSelection()`。

### 示例

```xml
<ui:FluentElementGroup CellWidth="96" CellHeight="72" Gap="8"
                       MaxColumns="4" SelectedIndex="0">
    <ui:FluentCard Margin="0">
        <ui:FluentLabel Text="邮件" HorizontalAlignment="Center" />
    </ui:FluentCard>
    <ui:FluentCard Margin="0">
        <ui:FluentLabel Text="日历" HorizontalAlignment="Center" />
    </ui:FluentCard>
    <ui:FluentCard ui:FluentElementGroup.IsSelected="True" Margin="0">
        <ui:FluentLabel Text="通讯录" HorizontalAlignment="Center" />
    </ui:FluentCard>
</ui:FluentElementGroup>
```

### 备注

- 选中单元格由 OnRender 叠加一圈 2 DIP 强调色描边加 AccentFillSecondary 淡底,圆角取 max(2, 格宽 × 2%);换主题自动重绘。
- 放不下的子项通过 SetCurrentValue 写 Visibility.Collapsed(不覆盖用户在 XAML 显式写下的 Visibility);被折起来的子项测量恒为 0,自动单元格尺寸沿用上一次量到的值。
- 行列判定与蓝本 OnLayout 同式:显式 MaxColumns / MaxRows 优先,否则按「(可用面积 + Gap) / (格宽 + Gap)」推算。

## FluentWatermark

水印层:把一段文字按角度旋转后平铺(或居中单枚)画在内容之下,用于标记草稿、加盖品牌;派生自 `Decorator`,被覆盖的内容直接写在标签里,整层默认 `IsHitTestVisible = false`,不抢鼠标输入。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "Watermark" | 水印文字(Localizable);空串不绘制;赋值 null 归一为空串。 |
| Angle | double | -30 | 每枚水印的旋转角度(度,顺时针为正)。 |
| WatermarkOpacity | double | 0.12 | 水印浓度,0 到 1;NaN/负值钳 0、大于 1 钳 1(强制回调)。改名是为了不遮挡 UIElement.Opacity。 |
| Tile | bool | true | 平铺开关:真按 TileWidth × TileHeight 铺满(含边缘外溢一圈),假只在正中画一枚。 |
| TileWidth | double | 200 | 平铺单元宽度(DIP);小于 16(MinimumTileSize)按 16。 |
| TileHeight | double | 140 | 平铺单元高度(DIP);同上钳制。 |
| WatermarkColor | Color | Colors.Transparent | 水印颜色;保持 Transparent 表示「未指定」,绘制时回落到主题正文次级文字色 TextFillSecondary(对应蓝本 Color.Empty)。 |
| FontSize | double | 20 | 水印字号(DIP,WPF 已内置 DPI 换算);小于 6(MinimumFontSize)按 6,固定加粗。 |
| Child | UIElement | null | 被水印覆盖的内容(继承自 Decorator);有内容时透传其测量结果。 |

常量:PreferredWidth = 360、PreferredHeight = 240(无内容时的默认尺寸,且不超宿主有限约束)。

### 示例

```xml
<ui:FluentWatermark Text="草稿" WatermarkOpacity="0.2" Margin="0,0,0,12">
    <ui:FluentCard>
        <TextBlock Text="正文内容……" Margin="16" />
    </ui:FluentCard>
</ui:FluentWatermark>
```

### 备注

- 绘制发生在 OnRender,位于子元素之下,等价蓝本「画在子控件背后」;主题切换时自动失效重绘。
- 无内容时铺满宿主给定的有限面积;有内容时按内容的 DesiredSize 定尺寸。

## FluentClientAreaBorder

自定义标题栏窗口的内容面板:宿主窗口「无边框 + 最大化」时自动按系统缩放边框厚度补一层内边距(否则内容会被顶出屏幕),并在缺少现代窗口自动描边的系统上补一条发丝窗口边框;派生自 `ContentControl`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| UseResizeFramePadding | bool | true | 是否在「无边框(WindowStyle.None 或 ResizeMode.NoResize)+ 最大化」时自动补出 SystemParameters.WindowResizeBorderThickness 厚度的内边距,AffectsMeasure。 |
| NeedsSystemBorder | bool | 构造时按系统版本自动判定(Windows 10 及以上为 false) | 是否由本控件补画 1 DIP 发丝窗口描边(SurfaceStrokeDefaultBrush,样式触发器);宿主可显式覆盖。 |
| FramePadding | Thickness | 0 | 只读(Browsable(false)):为无边框最大化窗口算出的额外内边距,其余状态为 0。 |
| EffectivePadding | Thickness | 0 | 只读:Padding 与 FramePadding 之和,模板外壳 Border 据此摆放内容。 |
| Content | object | null | 窗口客户区内容(继承自 ContentControl)。 |
| Padding | Thickness | 0(静态构造覆写元数据;归用户所有,不再被控件改写) | 用户内边距。 |

### 示例

```xml
<ui:FluentWindow>
    <DockPanel>
        <ui:FluentTitleBar DockPanel.Dock="Top" />
        <ui:FluentClientAreaBorder>
            <Grid>
                <!-- 客户区内容 -->
            </Grid>
        </ui:FluentClientAreaBorder>
    </DockPanel>
</ui:FluentWindow>
```

### 备注

- 控件通过 `Window.GetWindow` 跟踪宿主窗口,监听 StateChanged / LocationChanged,并用 DependencyPropertyDescriptor 补监听 WindowStyle / ResizeMode 变化;运行期换宿主窗口或改窗口外观后可主动调 `UpdateInsets()` 重算。
- 样式默认 Background=Transparent、内容双向 Stretch;发丝边框由样式触发器挂出,换主题自动跟上。

## FluentStatusStrip

Fluent 状态栏:贴着窗口底边的横条,左侧放状态文字、弹簧占位、右侧放进度或操作条目;WPF 没有原生 StatusStrip,本控件以 `ItemsControl` 承载 `FluentStatusStripItem`。样式提供:底色 SolidBackgroundFillSecondary、顶部 1px DividerStrokeDefault 分隔线、MinHeight 28(DefaultMinHeight)、字号 CaptionFontSize、默认 Padding 4,0,4,0、HorizontalAlignment=Stretch、VerticalAlignment=Bottom。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | ItemCollection | 空 | 条目集合(默认属性,继承自 ItemsControl);直接放字符串/普通对象时自动生成 FluentStatusStripItem 容器,文字取 ToString()。 |
| ShowItemToolTips | bool | true | 是否显示条目悬停提示;关闭时经 ToolTipService.SetIsEnabled 对所有容器生效。 |
| SizingGrip | bool | false | 右端是否显示缩放把手圆点(三个 2×2 圆点);为真时样式同时给出 SizeNESW 光标。 |
| Gap | double | 8(DefaultGap) | 条目之间的水平间距(DIP),下发给 FluentStatusStripPanel;NaN 与负值按 0,正无穷与超大值夹到 MaxGap = 4096(强制回调,FluentStatusStripPanel.Gap 同规则)。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| ItemClick | 路由事件(Bubble,RoutedEventHandler);任一子条目触发 Click 时冒泡上来,Source 即条目容器;挂一个处理器即可分发全部条目点击。 |

### 条目类 FluentStatusStripItem

状态栏里的一个信息单元,派生自 `ContentControl`;样式默认 Padding 6,2、圆角 ControlCornerRadius(4)、VerticalAlignment=Center、字号 Caption 令牌,悬停出现 SubtleFillSecondary 底,ToolTipText 为空时不挂提示。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | object | null | 条目文字或任意内容(继承自 ContentControl);支持访问键识别。 |
| Icon | IconElement | null | 前置图标,可直接赋 `SymbolRegular` 枚举(CoerceIcon 强制转换);留空不显示(此时文字左距归 0)。 |
| Appearance | ControlAppearance | ControlAppearance.Transparent | 条目配色语义,决定文字与悬停底色(经 AppearanceBehavior 应用);默认透明以贴合栏底色。 |
| IsSpring | bool | false | 弹簧占位:吃掉状态栏剩余横向宽度(对应蓝本 ToolStripItem.Spring),多个弹簧条目平分;为真时样式同时给 HorizontalAlignment=Stretch。 |
| ToolTipText | string | ""(string.Empty) | 悬停提示文字;受所属栏 ShowItemToolTips 开关约束;赋值 null 归一为空串。 |
| IsInteractive | bool | true | 是否响应点击并显示手型光标与悬停底色;关闭后即为纯信息标签(蓝本 ToolStripLabel 观感),不再抛 Click。 |

条目事件:`Click`(路由事件,Bubble)——左键抬起时抛出,冒泡到宿主栏即 ItemClick。条目默认不可获得焦点(Focusable=false、非 Tab 停靠)。

排版面板 `FluentStatusStripPanel`(由样式 ItemsPanel 使用,业务代码一般无需直接用):从左到右单行排列,先量非弹簧条目,再把剩余宽度平摊给弹簧条目;宿主未限宽时弹簧条目按自然尺寸参与。属性 Gap(double,默认 8,AffectsMeasure)。

### 示例

```xml
<DockPanel>
    <ui:FluentStatusStrip DockPanel.Dock="Bottom">
        <ui:FluentStatusStripItem Content="已连接" Icon="Cloud24"
                                  ToolTipText="与服务器连接正常" />
        <ui:FluentStatusStripItem IsSpring="True" />
        <ui:FluentStatusStripItem Content="12 项待处理" IsInteractive="False" />
        <ui:FluentStatusStripItem Content="重试" Appearance="Primary" />
    </ui:FluentStatusStrip>
    <!-- 页面主体 -->
</DockPanel>
```

## FluentStatusBar

Fluent 状态栏的「任意元素」形态(源文件 `Controls/Containers/FluentStatusStrip.cs`):底部条带、顶边一条分隔线、填主题化的次要底色,内容随投放,对应蓝本同名控件(蓝本派生自 `Panel`,内容放进 `Controls`;WPF 无 `Controls` 集合,改为 `ItemsControl`,内容放进 `Items`)。样式预设:`MinHeight` 28(`DefaultMinHeight`)、`Padding` 8,0,8,0、字号 CaptionFontSize、背景 SolidBackgroundFillSecondary、`HorizontalAlignment`=Stretch、`VerticalAlignment`=Bottom、条目面板为 `DockPanel LastChildFill=False`。

### 属性

本类未声明新的公开属性,继承 `ItemsControl` 的全部属性。唯一的公开常量是条带最小高。

| 成员 | 类型 | 值 | 说明 |
| --- | --- | --- | --- |
| DefaultMinHeight | const double | 28 | 蓝本构造里写死的 28px 条带高;这里作为 `MinHeight` 默认值,内容更高时条带会撑开(蓝本是固定 28)。 |

### 事件

本类未声明新事件,继承 `ItemsControl` 标准事件。

### 与 FluentStatusStrip 的选择

| 需求 | 推荐 |
| --- | --- |
| 条目带图标、配色语义、悬停交互、弹簧占位、统一 `ItemClick` 分发 | `FluentStatusStrip` |
| 底栏里放任意元素(按钮组、进度环、超链接、自定义控件)并自行决定左右位置 | `FluentStatusBar` |

两者都默认贴底、条带 28px、顶边 1px 分隔线,差别只在内容模型:`FluentStatusStrip` 收 `FluentStatusStripItem`(字符串会自动包装成条目),`FluentStatusBar` 收任何 `UIElement`,横向位置由条目自己的 `DockPanel.Dock` 决定。

### 示例

```xml
<ui:FluentStatusBar>
    <ui:SymbolIcon DockPanel.Dock="Left" Symbol="CloudSync24" Width="16" Height="16" Margin="0,0,6,0" />
    <ui:FluentLabel DockPanel.Dock="Left" Text="已同步到今天 09:41" />
    <ui:FluentButton DockPanel.Dock="Right" Width="72" Height="22" Content="查看" />
    <ui:FluentLabel DockPanel.Dock="Right" Text="2 个冲突" UseSecondaryColor="True" Margin="0,0,10,0" />
</ui:FluentStatusBar>
```

### 备注

- 条目面板是 `DockPanel LastChildFill=False`,所以每个元素都要显式写 `DockPanel.Dock`;都不写时依次靠左,与蓝本 `Panel` 手摆的观感一致。
- `UIElement` 条目直接进面板,不会被包一层 `ContentPresenter`;赋字符串或普通对象时才会走 `ItemsControl` 的自动包装,显示 `ToString()`。
- 分隔线由模板 `Border BorderThickness="0,1,0,0"` 承担,主题切换时随 `DividerStrokeDefaultBrush` 自动换色,自绘部分只在这一处。

## FluentSplitContainer

Fluent 分栏容器:两块面板中间夹一条可拖动的分隔条,内部按「Grid + GridSplitter」实现;支持比例设置、最小尺寸夹取,控件变窄时自动把分隔条夹回可视区。对应蓝本 `FluentSplitContainer`,SplitterIncrement(步进量)在 WPF 连续拖动模型中无对应物,未移植。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | Orientation | Vertical | 分栏方向:Vertical 分隔条竖直、左右分栏;Horizontal 上下分栏。 |
| Pane1 | object | null | 左/上面板内容(模板里是 ContentPresenter);放多个元素请自行嵌面板。 |
| Pane2 | object | null | 右/下面板内容。 |
| SplitterWidth | double | 8(DefaultSplitterWidth) | 分隔条厚度(DIP);NaN、±无穷或小于 1 一律退回默认 8(强制回调)。 |
| Pane1MinSize | double | 25(DefaultMinSize) | 第一块面板最小尺寸,夹住拖动与比例换算;负值、NaN 与无穷按 0。 |
| Pane2MinSize | double | 25 | 第二块面板最小尺寸。 |
| SplitterRatio | double | 0.5 | 分隔条位置比例(0 到 1,越界钳制);拖动会把它改写为实际位置,可绑定回读或预设。 |
| SplitterDistance | double | 0 | 只读(Browsable(false)):第一块面板当前占用的像素距离(DIP),由比例与当前尺寸算出;调整一律走 SplitterRatio 或拖动。 |

模板部件:`PART_Root`(Grid)、`PART_Pane1` / `PART_Pane2`(FrameworkElement)、`PART_Splitter`(GridSplitter)。

### 事件

| 事件 | 说明 |
| --- | --- |
| SplitterMoving | 路由事件(Bubble);拖动分隔条过程中每次 DragDelta 触发。 |
| SplitterMoved | 路由事件(Bubble);拖动结束后触发,随后 SplitterRatio 已同步为实际比例。 |

另提供方法 `SetSplitterRatio(double ratio)`:按蓝本语义设置分栏比例,NaN 或越界(0..1 之外)抛 `ArgumentOutOfRangeException`;尺寸未就绪时挂起,布局回来后自动生效。

### 示例

```xml
<ui:FluentSplitContainer SplitterRatio="0.35" Margin="0,0,0,12">
    <ui:FluentSplitContainer.Pane1>
        <ui:FluentCard>
            <ui:FluentLabel Text="目录" />
        </ui:FluentCard>
    </ui:FluentSplitContainer.Pane1>
    <ui:FluentSplitContainer.Pane2>
        <ui:FluentCard>
            <ui:FluentLabel Text="正文" />
        </ui:FluentCard>
    </ui:FluentSplitContainer.Pane2>
</ui:FluentSplitContainer>
```

```csharp
// using System.Windows.Controls; using WpfUi.Common.Controls;
FluentSplitContainer split = new FluentSplitContainer();
split.Orientation = Orientation.Horizontal;
split.SplitterMoved += delegate
{
    double ratio = split.SplitterRatio;
    double distance = split.SplitterDistance;
};
split.SetSplitterRatio(0.4);
```

### 备注

- 分隔条外观(中性底 + 中线 + 三粒圆点)由样式绘制,悬停加亮、禁用透明,方向随宿主 Orientation 切换;ShowsPreview=False。
- 测量行为:有限面积内铺满;宿主未给约束时按内容的自然尺寸申请,回报的期望尺寸恒为有限值。

## FluentFlexPanel

Flexbox 面板:子项沿一条主轴流动、必要时折行,剩余空间按规则而非坐标分配;对应蓝本 `FluentFlexPanel`,适合工具栏、芯片行、卡片头这类「宽度由内容决定」的场合。派生自 `FluentLayoutPanel`,Padding / CornerRadius / Background 均继承可用。相对 WPF 原生 StackPanel / WrapPanel 的差异:支持主轴双向(RowReverse / ColumnReverse)、六种剩余空间分配方式、交叉轴对齐,并以附加属性实现 CSS 的 flex-grow / flex-basis(原生面板均无对应物)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Direction | FluentFlexDirection | Row | 主轴方向:Row 左→右、Column 上→下、RowReverse 右→左、ColumnReverse 下→上(反向是顺序反转,文字镜像请另用 FlowDirection)。 |
| Wrap | bool | false | 主轴用完时是否起第二行(蓝本同款默认单行)。 |
| JustifyContent | FluentFlexJustify | Start | 主轴剩余空间分配:Start / Center / End / SpaceBetween / SpaceAround / SpaceEvenly。 |
| AlignItems | FluentFlexAlign | Stretch | 交叉轴对齐:Start / Center / End / Stretch(Stretch 把整行厚度交给子项,由子项自身 Alignment 决定撑满与否)。 |
| Spacing | double | 6(DefaultSpacing) | 子项之间及折行后行与行之间的空隙(DIP);NaN/负值/正无穷一律按 0(强制回调)。 |
| Padding | Thickness | 0(继承 FluentLayoutPanel) | 内容区内缩。 |
| CornerRadius | CornerRadius | 0,0,0,0(继承) | 圆角大于 0 时按圆角绘制背景并裁剪子项。 |

附加属性(写在子项上):

| 附加属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ui:FluentFlexPanel.ItemGrow | double | 0 | 子项分主轴剩余空间的权重(对应 CSS flex-grow);大于 0 时该行先按权重吃满剩余空间,剩余空隙才交给 JustifyContent;同一行权重之和小于 1 时按「权重 × 剩余」直接给,不做归一化;负值排版时按 0。 |
| ui:FluentFlexPanel.ItemBasis | double | NaN | 子项主轴基准尺寸(对应 CSS flex-basis);NaN 表示自动取量出来的尺寸,给有限值则以它为主轴尺寸。 |

交叉轴的单子项例外直接用 WPF 自身的 HorizontalAlignment / VerticalAlignment,面板不再造 align-self。

### 测量行为

- 折行时按可用长度量子项(换行文本能量出真实高度);不折行且主轴无约束时放开主轴取自然尺寸——因此永不回报无穷大期望尺寸,可直接放进自动尺寸宿主。
- Arrange 阶段复用 Measure 量到的子项尺寸,不做二次测量;子项附加属性变化会自动让所属面板失效度量。
- 主轴无约束时,反向排列(RowReverse 等)以「内容实际长度」为镜像基准,在自适应宿主里同样成立。

### 示例

```xml
<ui:FluentFlexPanel Spacing="8" AlignItems="Center" Margin="0,0,0,12">
    <ui:FluentTextBox ui:FluentFlexPanel.ItemGrow="1"
                      ui:FluentFlexPanel.ItemBasis="160" />
    <ui:FluentButton Content="搜索" />
    <ui:FluentButton Content="清除" Appearance="Secondary" />
</ui:FluentFlexPanel>
```

## FluentRelativePanel

锚定式相对布局面板:每个子项说明自己的四条边归属哪里(贴面板、贴兄弟项、或钉在两个兄弟项之间)而不是一对坐标;对应蓝本 `FluentRelativePanel` + `FluentRelativePlacement`,XAML 用法接近 UWP 的 RelativePanel 但采用本库自己的附加属性名。派生自 `FluentLayoutPanel`。子项自己的 Margin 即它与参照之间的间隙(不另设 gap 属性);Padding 蓝本默认 8、这里默认 0 以便嵌进卡片。

### 附加属性(写在子项上)

| 附加属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ui:FluentRelativePanel.LeftOf | UIElement | null | 子项位于参照子项左侧(右边贴参照的左边)。 |
| ui:FluentRelativePanel.RightOf | UIElement | null | 子项位于参照子项右侧(左边贴参照的右边)。 |
| ui:FluentRelativePanel.Above | UIElement | null | 子项位于参照子项上方(下边贴参照的上边)。 |
| ui:FluentRelativePanel.Below | UIElement | null | 子项位于参照子项下方(上边贴参照的下边)。 |
| ui:FluentRelativePanel.AlignLeftWith | UIElement | null | 与参照子项共享左边。 |
| ui:FluentRelativePanel.AlignRightWith | UIElement | null | 与参照子项共享右边。 |
| ui:FluentRelativePanel.AlignTopWith | UIElement | null | 与参照子项共享上边。 |
| ui:FluentRelativePanel.AlignBottomWith | UIElement | null | 与参照子项共享下边。 |
| ui:FluentRelativePanel.CenterHorizontal | bool | false | 水平方向在面板内容区内居中。 |
| ui:FluentRelativePanel.CenterVertical | bool | false | 垂直方向在面板内容区内居中。 |
| ui:FluentRelativePanel.ChildPlacement | FluentRelativePlacement | null | 整份边约束对象(属性元素语法书写);与快捷附加属性同时出现时以它为准(整份覆盖)。 |

注意:类文档注释里提到的 `AlignRightWithPanel` 等「贴面板」快捷附加属性在源码中并不存在,贴面板效果请用 ChildPlacement 的 DockWidth / PinRight 等方法或对应锚点。

代码路径还提供 `GetPlacement(UIElement child)`(取/建该子项的约束对象,链式修改)、`SetPlacement(child, placement)`(替换约束,null 等效清除)、`ClearPlacement(child)`;child 为 null 时前两者抛 `ArgumentNullException`。

### 约束类 FluentRelativePlacement

一个子项的四条边约束,sealed 的 `DependencyObject`,每条约束都是依赖属性,改了值面板自动重排。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Target | UIElement | null | 所有 Target 锚点默认指向的兄弟项,边级参照为空时的兜底。 |
| Left | FluentRelativeAnchor | PanelStart | 左边归属。 |
| Right | FluentRelativeAnchor | None | 右边归属。 |
| Top | FluentRelativeAnchor | PanelStart | 上边归属。 |
| Bottom | FluentRelativeAnchor | None | 下边归属。 |
| LeftTarget / RightTarget / TopTarget / BottomTarget | UIElement | null | 边级专属参照,优先于 Target;用于把子项夹在两个兄弟项之间。 |
| StretchesHorizontally / StretchesVertically | bool | 计算值 | 只读:该轴两端是否被钉住(被拉开填满而非保持自身尺寸)。 |

锚点枚举 `FluentRelativeAnchor`:None(不约束)、PanelStart(面板近端:水平为左、垂直为上)、PanelEnd(面板远端:右/下)、TargetStart(参照近端)、TargetEnd(参照远端)、Center(参照中线,无参照时取面板中线)。

快捷方法(均返回自身便于链式):`RightOf / LeftOf / Below / Above(neighbor)`、`AlignLeftWith / AlignTopWith / AlignRightWith / AlignBottomWith(neighbor)`、`CenterOn(neighbor,可传 null)`、`PinRight()`、`PinBottom()`、`DockWidth()`、`DockHeight()`、`Fill()`、`FillsFrom(start)`、`BetweenHorizontal(start, end)`、`BetweenVertical(above, below)`。

### 测量行为

- 逐子项求解两条轴:钉同一轴两端 → 子项被拉开填满;只钉一端 → 贴住该端并保持自身尺寸;两端都不钉 → 落在面板近端加自身外边距;中线锚点 → 保持自身尺寸居中。
- 参照了兄弟项的子项要等那个兄弟项先摆好,一轮解不完再来一轮;成环或参照已离开的子项时把未解出的子项钉在内容区原点兜底。
- 面板无约束(宿主不限量)时,钉到面板远端的边与中线锚点退化为「不约束」,期望尺寸回报子项包围盒(有限值),不会把无穷大报给宿主;Arrange 阶段按最终尺寸再解一次,钉远端的边这时才真正吃满。
- 求解以「视觉边框」为锚点存参照框,子项外边距计入排版框——兄弟项按看得见的那条边对齐。

### 示例

```xml
<ui:FluentRelativePanel Height="120" Margin="0,0,0,12">
    <ui:FluentButton x:Name="okButton" Content="确定"
                     ui:FluentRelativePanel.RightOf="{x:Reference cancelButton}"
                     ui:FluentRelativePanel.Below="{x:Reference titleLabel}" />
    <ui:FluentButton x:Name="cancelButton" Content="取消"
                     ui:FluentRelativePanel.RightOf="{x:Reference inputBox}"
                     ui:FluentRelativePanel.Below="{x:Reference titleLabel}" />
    <ui:FluentTextBox x:Name="inputBox"
                      ui:FluentRelativePanel.Below="{x:Reference titleLabel}">
        <ui:FluentRelativePanel.ChildPlacement>
            <ui:FluentRelativePlacement Left="PanelStart" Right="TargetEnd"
                                        Target="{x:Reference okButton}" Top="None"
                                        Bottom="TargetStart" BottomTarget="{x:Reference okButton}" />
        </ui:FluentRelativePanel.ChildPlacement>
    </ui:FluentTextBox>
    <ui:FluentLabel x:Name="titleLabel" Text="名称:"
                    ui:FluentRelativePanel.CenterHorizontal="True" />
</ui:FluentRelativePanel>
```

上面第一个文本框示范了 ChildPlacement 的「整份覆盖」写法(此时快捷附加属性不再参与);仅用快捷属性的常规写法如下:

```xml
<ui:FluentRelativePanel Margin="0,0,0,12">
    <ui:FluentButton x:Name="save" Content="保存" Margin="0,0,8,0"
                     ui:FluentRelativePanel.AlignRightWith="{x:Reference close}" />
    <ui:FluentButton x:Name="close" Content="关闭"
                     ui:FluentRelativePanel.CenterVertical="True" />
    <ui:FluentTextBox ui:FluentRelativePanel.LeftOf="{x:Reference save}"
                      ui:FluentRelativePanel.CenterVertical="True" />
</ui:FluentRelativePanel>
```

## FluentCirclePanel

环形面板:把子项排到一个圆周上,子项保持自身尺寸,面板只决定它在环上的落点(极坐标定位);对应蓝本 `FluentCirclePanel`,适合拨号盘、工具环、围绕中心的头像。派生自 `FluentLayoutPanel`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Radius | double | 0 | 环径(DIP);0 表示按面板短边收一半再让出半个最大子项自动收环;无约束时退化成一个子项半径;NaN/负值/正无穷一律按 0(强制回调)。 |
| StartAngle | double | -90 | 第一个子项的角度(度,自右侧 3 点钟方向顺时针为正);默认 -90 即从正上方开始。 |
| AngleStep | double | 0 | 相邻子项之间的角度(度);0 表示按子项数均分整圈(子项数为 1 时角度步长为 0);NaN/负值/正无穷一律按 0(强制回调)。 |
| ItemSize | Size | 0,0 | 强制赋予每个子项的尺寸;两个分量都大于 0 才生效,否则子项保持自身尺寸(含外边距);NaN/负分量钳 0。 |
| Center | Point | 计算值 | 只读(Browsable(false)):环心坐标(内容区中心);布局未发生时退化为内容区原点。 |
| Padding / CornerRadius / Background | — | 0 / 0 / null | 继承自 FluentLayoutPanel / Panel,同基类语义。 |

### 示例

```xml
<ui:FluentCirclePanel Width="220" Height="220" Radius="86">
    <ui:FluentIconButton Icon="Add24" />
    <ui:FluentIconButton Icon="Edit24" />
    <ui:FluentIconButton Icon="Delete24" />
    <ui:FluentIconButton Icon="Refresh24" />
    <ui:FluentIconButton Icon="Settings24" />
</ui:FluentCirclePanel>
```

### 备注

- 落点算法:子项中心 = 环心 + (Radius × cos/sin(StartAngle + AngleStep × i)),子项以其中心对齐环上点。
- 与蓝本的差异:蓝本从不回报包围盒,本面板回报「环径 × 2 + 最大子项」的有限期望尺寸,有限约束下再收敛到约束值,放进 StackPanel 等宿主不会失控。

## FluentHoneycombPanel

蜂窝面板:子项像蜡巢那样互相咬合地排进六边形格子,这是普通网格做不到的;对应蓝本 `FluentHoneycombPanel`。派生自 `FluentLayoutPanel`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Columns | int | 0 | 横向列数;0 表示按可用宽度能塞几个算几个(宽度无约束时按 √子项数取整);负值钳 0。 |
| Rows | int | 0 | 纵向行数;0 表示按可用高度自动;只给 Rows 不给 Columns 时列数按 ceil(子项数 / Rows) 反推。 |
| CellSize | Size | 0,0 | 单元尺寸;为空(长边未给)时取最大子项(下限 24);只给一条边时另一条按 FlatRatio(≈0.866 = √3/2)推算,比例不合即单纯拉伸格子。 |
| Gap | double | 4(FluentLayoutPanel.DefaultCellGap) | 相邻单元之间保留的空隙(DIP);NaN/负值/正无穷一律按 0(强制回调)。 |
| Orientation | FluentHoneycombOrientation | Horizontal | 错位方向:Horizontal 按列排布、平顶六边形、隔列下沉半格;Vertical 按行排布、尖顶六边形、隔行内缩半格。 |
| ClipChildren | bool | false | 是否把每个子项裁成本格六边形(UIElement.Clip 几何裁剪,对应蓝本 Control.Region);关闭时子项保持方形。 |
| Padding / CornerRadius / Background | — | 0 / 0 / null | 继承自 FluentLayoutPanel / Panel。 |

### 示例

```xml
<ui:FluentHoneycombPanel Width="360" Height="240"
                         CellSize="88,76" ClipChildren="True">
    <Image Source="Assets/a.png" Stretch="UniformToFill" />
    <Image Source="Assets/b.png" Stretch="UniformToFill" />
    <Image Source="Assets/c.png" Stretch="UniformToFill" />
    <Image Source="Assets/d.png" Stretch="UniformToFill" />
    <Image Source="Assets/e.png" Stretch="UniformToFill" />
    <Image Source="Assets/f.png" Stretch="UniformToFill" />
</ui:FluentHoneycombPanel>
```

### 备注

- 排布规则:沿咬合轴填满一整列(Horizontal)或整行(Vertical)再换轨,超出请求行列时蜂巢继续往下长;测量回报铺完的有限包围盒,滚动请外层套 FluentScrollViewer。
- 裁剪几何围绕子项自身原点绘制、只与格子尺寸有关,格子尺寸不变即复用;关掉 ClipChildren 或子项离开 Children 时自动摘掉裁剪。

## FluentWaterfallPanel

瀑布(masonry)面板:子项保持各自的高度,永远落到最短的那一条轨道上,高矮不齐的卡片流也能铺得没有空洞;对应蓝本 `FluentWaterfallPanel`,派生自 `FluentLayoutPanel`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Columns | int | 2 | 并行铺排的轨道数(Vertical 为列、Horizontal 为行);小于 1 钳到 1,超过 MaxColumns = 1024 钳到上限(强制回调,免得按轨道数分配的数组撑爆内存)。 |
| Gap | double | 6(DefaultSpacing) | 相邻子项与相邻轨道之间的空隙(DIP);NaN/负值/正无穷一律按 0(强制回调)。 |
| Orientation | FluentWaterfallOrientation | Vertical | 生长方向:Vertical 固定列数往下长,Horizontal 固定行数往右长。 |
| Padding / CornerRadius / Background | — | 0 / 0 / null | 继承自 FluentLayoutPanel / Panel。 |

### 示例

```xml
<ui:FluentScrollViewer VerticalScrollBarVisibility="Auto" Height="480">
    <ui:FluentWaterfallPanel Columns="3" Gap="12">
        <ui:FluentCard Margin="0" />
        <ui:FluentCard Margin="0" />
        <ui:FluentCard Margin="0" />
        <ui:FluentCard Margin="0" />
    </ui:FluentWaterfallPanel>
</ui:FluentScrollViewer>
```

### 测量行为

- 沿生长方向的期望尺寸允许大于外来约束(这正是滚动的来源),垂直方向收进约束之内——因此必须放进 FluentScrollViewer 并打开对应方向的滚动条,这是与蓝本(AutoScrollMinSize)最大的用法差异。
- 垂直模式以轨道宽度为约束量子项高度(换行文字才能得到真实高度),交叉方向一律铺满整条轨道,子项想窄自己设对齐;轨道厚度按「(跨度 − 空隙) / 轨道数」算,宿主不给约束时回落到子项报出的最大交叉尺寸。
- Arrange 时轨道厚度相对上次测量变化超过 0.5 DIP 才重量子项长度,避免无谓重测。

## FluentUniformGrid

等分单元格面板:子项按固定的「行 × 列」铺成同样大小的格子;对应蓝本 `FluentUniformGrid`,派生自 `FluentLayoutPanel`。相对 WPF 原生 `UniformGrid` 的差异:

- 新增 `Gap` 格子间距(原生一格不留)、`Padding` 内边距与 `CornerRadius` 圆角表面(原生两者都没有)。
- `HideOverflowCells`:格子数超出行×列时把多出来的子项折叠(蓝本 Controls[i].Visible = false),原生面板会继续追加一行把内容挤扁。
- 行列推导沿用蓝本规则,与原生不同:`Columns` 默认为 1(原生为 0 = 自动),「只设 Rows」与「两者都留默认」的推法都跟原生不一样。
- 原生的 FirstColumn / FirstRow 起始偏移蓝本没有,本面板也不提供。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Rows | int | 0 | 行数;0 表示由 Columns 与子项数自动推导;负值钳 0。 |
| Columns | int | 1 | 列数,至少 1(强制回调)。 |
| Gap | double | 6(DefaultSpacing) | 格子之间的水平/垂直空隙(DIP);NaN/负值/正无穷一律按 0,有限大值原样保留(强制回调)。 |
| HideOverflowCells | bool | true | 超出行×列的子项是否折叠;关闭则继续追加格子。折叠只动本面板折起来的项,不覆盖用户自设的 Collapsed。 |
| Padding / CornerRadius / Background | — | 0 / 0 / null | 继承自 FluentLayoutPanel / Panel。 |

### 示例

```xml
<ui:FluentUniformGrid Rows="2" Columns="3" Gap="8" Margin="0,0,0,12">
    <ui:FluentCard><ui:FluentLabel Text="一" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="二" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="三" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="四" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="五" /></ui:FluentCard>
    <ui:FluentCard><ui:FluentLabel Text="六" /></ui:FluentCard>
</ui:FluentUniformGrid>
```

### 备注

- 行列推导逐条照搬蓝本 OnLayout:只给列就补行,只给行就补列,两者都是默认值(Rows=0 / Columns=1)时按「一行一项」铺开。
- 格子尺寸在 Measure 用可用面积整除、在 Arrange 用最终尺寸整除;宿主完全不给约束时退回 Measure 量到的最大子项尺寸,绝不把无穷大塞给子项。放进 StackPanel 等无限轴宿主时期望尺寸回落「最大子项 × 行列数」,不会报无穷大。

## FluentWrapPanel

Fluent 换行面板:从左到右排成一行、放不下折到下一行;对应蓝本 `FluentWrapPanel`,派生自 `FluentLayoutPanel`。相对 WPF 原生 `WrapPanel` 的差异(原生用法如同名 Orientation、按内容自然尺寸折行均保留):

- `ItemSpacing` / `RowSpacing`:项间与行间空隙。原生 WrapPanel 只能靠给每个子项加 Margin 凑间距,且最后一项的右边距会算进宽度;本面板的空隙只加在两项之间,行尾不留。
- `UniformCells`:把所有项折成同一尺寸(取最大子项)再排布,原生没有这个开关。
- 继承 `Padding` 与 `CornerRadius`:原生面板既不吃内边距也不能画圆角。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | Orientation | Horizontal | 排列方向:水平逐行折行,垂直逐列折列;语义与原生 WrapPanel.Orientation 一致(注意这是本面板自己的属性,与原生同名属性互不相干)。 |
| ItemSpacing | double | 6(DefaultSpacing) | 同一行(垂直排列时同一列)内两邻项之间的空隙(DIP);NaN/负值/正无穷一律按 0(强制回调)。 |
| RowSpacing | double | 6 | 相邻两行(垂直排列时两列)之间的空隙;钳制同 ItemSpacing。 |
| UniformCells | bool | false | 是否把所有项折成同一尺寸再排布;关闭时每项按自己的尺寸占位,与原生一致。 |
| Padding / CornerRadius / Background | — | 0 / 0 / null | 继承自 FluentLayoutPanel / Panel。 |

### 示例

```xml
<ui:FluentWrapPanel ItemSpacing="8" RowSpacing="8" Margin="0,0,0,12">
    <ui:FluentButton Content="标签一" />
    <ui:FluentButton Content="标签二" />
    <ui:FluentButton Content="标签三" />
    <ui:FluentButton Content="标签四" />
</ui:FluentWrapPanel>
```

### 备注

- 单一项超过行宽时独占一行并允许溢出(与原生一致);DesiredSize 为 0 的折叠子项既不占位也不产生间距。
- 蓝本的 FlowDirection 反向排列在 WPF 里改设 FrameworkElement.FlowDirection(布局系统自动镜像整棵子树);AutoScroll 无对应物,请外层套 FluentScrollViewer;底色默认透明以透出宿主表面,需要底色时赋令牌画刷(如 Background="{DynamicResource SolidBackgroundFillBaseBrush}")。

## FluentLayoutPanel

Fluent 布局面板的公共基类(抽象,`ToolboxItem(false)`,不可实例化):`FluentWrapPanel`、`FluentUniformGrid`、`FluentElementGroup`、`FluentFlexPanel`、`FluentRelativePanel`、`FluentCirclePanel`、`FluentHoneycombPanel`、`FluentWaterfallPanel` 均直接或间接派生自它。它把蓝本每个面板都要重复的三件事收在一层:Padding(WPF 的 Panel 没有这个属性,这里补同名依赖属性)、CornerRadius 圆角表面(圆角大于 0 时接管背景绘制并把子项裁到圆角轮廓内)、主题跟随(换肤时自动重绘)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Padding | Thickness | 0,0,0,0(注意:FluentElementGroup 覆写元数据默认值为 6) | 内容区内缩距离(DIP),语义等同 WinForms Control.Padding,AffectsMeasure;分量 NaN 与负值按 0,超上限夹到 MaxPadding = 4096(强制回调)。 |
| CornerRadius | CornerRadius | 0,0,0,0 | 表面圆角;为 0 时背景交给 Panel.Background 直接铺满,大于 0 时按四角最小值(收敛到短边一半)画圆角背景并裁剪子项,AffectsRender。 |
| Background | Brush | null(继承 Panel) | 面板底色。 |
| Children | UIElementCollection | 空 | 子项集合(继承自 Panel)。 |

常量:DefaultSpacing = 6(蓝本各面板默认项间距)、DefaultCellGap = 4(蜂窝面板默认单元间距)、MaxPadding = 4096(单侧内缩距离上限)。

### 与蓝本的统一取舍

- 蓝本的 AutoScroll / AutoScrollMinSize 一律换成「回报有限期望尺寸 + 外层套 FluentScrollViewer」。
- 蓝本的 RightToLeft / FlowDirection 一律映射到 WPF 的 FrameworkElement.FlowDirection。
- 间距类属性有脏值钳制(面板内建的 Coerce 回调):NaN、负数、正无穷一律收成 0,保证 XAML 写错或绑定给出脏值时面板依旧能量出有限尺寸。

## FluentArc

圆弧:在自身范围内画一段带圆头的圆环弧,常用于仪表盘、环形进度底与装饰;对应蓝本定义在 FluentMisc.cs 的 `FluentArc`(GDI+ DrawArc 自绘),WPF 版派生自 `Control`,角度约定与 GDI+ 保持一致——0 度指向 3 点钟方向,顺时针为正。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| StartAngle | double | 0 | 起始角度(度),0 度指向 3 点钟方向,顺时针为正。 |
| EndAngle | double | 270 | 终止角度(度);等于起始角度(扫过不足 0.01 度)时不绘制。 |
| Thickness | double | 4 | 弧线线宽(DIP);NaN 或小于 0.5(MinimumThickness)按 0.5(强制回调);同时决定环形外接矩形内缩。 |
| ArcColor | Color | Colors.Transparent | 弧线颜色;保持 Transparent 表示「未指定」,绘制时回落到主题强调色 SystemAccentColorPrimary(对应蓝本 Color.Empty)。 |
| Width / Height | double | NaN(未限时按 DefaultSize = 48 申请) | 继承自 FrameworkElement;宿主给有限约束时按约束铺放。 |

### 示例

```xml
<StackPanel Orientation="Horizontal">
    <ui:FluentArc Width="64" Height="64" Thickness="6" />
    <ui:FluentArc Width="64" Height="64" Thickness="6"
                  StartAngle="0" EndAngle="135" ArcColor="#FFB900"
                  Margin="16,0,0,0" />
</StackPanel>
```

### 备注

- 两端圆头(Pen 的 StartLineCap / EndLineCap 均为 Round);扫过大于 180 度自动取大弧,方向随 sweep 正负。
- 扫过 360 度及以上时退化为整圈圆环(直接画椭圆,规避整弧起终点重合的退化)。
- 颜色保持 Transparent 时随主题强调色走,换主题自动重绘;固定尺寸缺省为蓝本同款 48×48。
