# 控件 · 图表

> Language: [English](en/controls-charts.md) | 简体中文 <!--lang-->

本篇介绍 WpfUi.Common 的自绘图表族：`FluentLineChart`、`FluentBarChart`、`FluentScatterChart`、`FluentCandlestickChart`、`FluentBoxplotChart`、`FluentPieChart`、`FluentRadarChart`、`FluentGaugeChart`、`FluentHeatmapChart`、`FluentTreeMapChart`、`FluentSunburstChart`、`FluentFunnelChart`、`FluentSankeyChart`，共十三个控件、五套布局引擎（直角坐标 / 极坐标 / 矩阵 / 层级 / 流向）。全部为 `OnRender` 自绘，不依赖任何第三方图表库，支持悬停提示、图例点选重算、入场动画与 PNG 导出。

- 所有类型位于命名空间 `WpfUi.Common.Controls`，程序集 `WpfUi.Common`。XAML 前缀统一用：

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

- 配色全部走主题令牌：序列色板、网格线、文字、提示框底色都取自当前 `FluentPalette`，随 `ApplicationThemeManager` 的主题（`Light` / `Dark` / `System`）自动切换；控件构造时调用 `ApplicationThemeManager.EnsureInstalled(this)` 自行登记，主题切换即重绘，无需宿主接线。
- 十三个控件都派生自抽象基类 `FluentChart`（继承 `Control`），共享属性 / 事件 / 方法见下节；直角坐标系的五个控件再派生自 `FluentCartesianChart`，多出轴与缩放一组属性。
- 图表是可聚焦控件（`Focusable` / `IsTabStop` 为 true），与 1.3.4 里纯展示控件关掉焦点的口径不同：它们要接键盘导航。
- 数据上限集中声明在 `FluentChartLimits`（公开常量）：单图最多 `MaxSeries` = 32 条序列、每条最多 `MaxPointCount` = 65536 点、类目轴最多 `MaxCategoryCount` = 20000 格、热力图最多 `MaxHeatCells` = 200000 格、层级图最多 `MaxTreeNodes` = 20000 节点；桑基图是例外，节点超过 `MaxSankeyNodes` = 512 或链路超过 `MaxSankeyLinks` = 4096 会直接抛异常——静默截断只会得到一张拓扑错乱的图。超限的普通数据按「取前面的、后面的不画」处理，不抛异常。绘图区短于 `MinPlotSize` = 16 DIP 时只画空态不画轴，避免刻度互相压字。
- 取不到数、`NaN`、`±Infinity` 的项一律按「缺失」处理：占住槽位但不画，折线在此断开，不会把整条线扯出画布。

## FluentChart · 公共基类

所有图表共享的骨架：标题、图例、提示框、入场动画、空态、导出、键盘与无障碍摘要。宿主一般不直接使用它，这里列出的是十三个控件都具备的成员。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 图表标题，画在顶部；留空不占高度。 |
| Series | FluentChartSeriesCollection | null | 序列集合（`DefaultProperty`）。给了多条序列就用它；`ItemsSource` 那组顶层属性视为单条序列。 |
| ItemsSource | IEnumerable | null | 顶层单序列的数据集合：直接放数字，或放对象配合各 `*Path`。 |
| ValuePath | string | "" | 顶层单序列取数值的属性路径。 |
| LabelPath | string | "" | 顶层单序列取类目名的属性路径。 |
| XValuePath | string | "" | 顶层单序列取横数值的属性路径（散点 / 气泡用）。 |
| ShowLegend | bool | true | 是否显示图例。 |
| LegendPosition | FluentChartLegendPosition | Top | 图例位置：`Top` / `Bottom` 横排放不下自动换行，`Left` / `Right` 纵排。 |
| EnableToolTip | bool | true | 悬停提示框。关掉后仍会触发 `PointHoverChanged`，只是不弹框。 |
| AxisTickLabelFormat | string | "{}" | 刻度与提示框数字的格式化串（如 `0.0`、`{0:P0}`），走内部 `ChartFormat`。 |
| EnableAnimation | bool | true | 入场动画：数据变化或首次加载时按 `AnimationDurationMs` 从 0 生长到位。 |
| AnimationDurationMs | int | 240 | 入场动画时长（毫秒）。 |
| EmptyText | string | "" | 无数据时的占位文案；留空取本地化内置串（中文「暂无数据」）。 |

### 事件

| 事件 | 载荷 | 说明 |
| --- | --- | --- |
| PointClicked | `FluentChartPointEventArgs` | 点击数据点 / 扇区 / 节点。 |
| PointHoverChanged | `FluentChartPointEventArgs` | 悬停目标变化（含移出，此时各下标为 -1）。 |
| LegendItemClicked | `FluentChartLegendEventArgs` | 图例项被点击；置 `Cancel` 可否决本次显隐切换。 |
| SeriesVisibilityChanged | `FluentChartSeriesEventArgs` | 序列显隐实际发生变化后触发。 |

`FluentChartPointEventArgs` 携带 `Series` / `SeriesIndex` / `PointIndex` / `ItemIndex` / `LinkIndex` / `Name` / `Label` / `Value`：不同引擎填其中相关的几项，未涉及的下标为 -1。`FluentChartLegendEventArgs` 携带 `Series` / `SeriesIndex` / `NextVisible` / `Cancel`。`FluentChartSeriesEventArgs` 携带 `Series` / `SeriesIndex` / `Visible`。

### 方法

| 方法 | 说明 |
| --- | --- |
| RefreshData() | 数据源原地改动（不换集合、不改属性）后手动让图表重算并重绘。 |
| SetSeriesVisible(int index, bool visible) | 按序列下标设置可见性，供宿主自接图例时使用。 |
| ToBitmap(int width, int height) | 离屏渲染整图，返回 `RenderTargetBitmap`（动画按完成态画）。 |
| SavePng(string path, int width, int height) | 离屏渲染并写 PNG 文件。 |
| GetAccessibleSummary() | 返回当前图表的中文文字摘要（虚线点 `UIA` 描述用），子类各自覆写。 |

### 键盘与无障碍

Tab 聚焦后：方向键（上 / 下 / 左 / 右）移动选中点，Home / End 跳到首尾，Enter / Space 对选中点触发 `PointClicked`，Esc 收起提示框，Ctrl+0 复位缩放（仅带缩放的图表）。`GetAccessibleSummary()` 输出「标题 + 序列数 + 极值点」式的一句话摘要，供屏幕阅读器读取。

### 示例

```xml
<ui:FluentLineChart Title="月度销量"
                    ItemsSource="{Binding Monthly}"
                    ValuePath="Qty" LabelPath="Month"
                    LegendPosition="Bottom" />
```

```csharp
chart.PointClicked += delegate(object s, FluentChartPointEventArgs e)
{
    Console.WriteLine(e.SeriesIndex + ":" + e.PointIndex + " = " + e.Value);
};
chart.SavePng(@"C:\temp\report.png", 1200, 600);
```

## FluentChartSeries · 序列与数据

一条序列描述「数据从哪来、叫什么、画成什么色与线型、当前是否参与绘制」。它是 `DependencyObject`，全部属性可写进 XAML 也可绑定；但集合内的序列被收养前不在逻辑树上，`{Binding}` 取宿主 `DataContext` 不可靠，绑数据源请用 `{Binding ElementName=…}` / `{StaticResource …}` 或代码赋值。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Name | string | "" | 序列名，供图例与提示框；留空按「序列 N」自动编号。 |
| ItemsSource | IEnumerable | null | 数据集合：直接放数字，或放对象配合各 `*Path` 取值（路径支持点号分段）。 |
| ValuePath | string | "" | 取数值的属性路径；为空表示数据项本身就是数字。 |
| LabelPath | string | "" | 取类目名的属性路径；为空时用序号兜底。 |
| XValuePath | string | "" | 取横数值的属性路径，供数值型 x 轴；为空时 x 退化为序号。 |
| Stroke | Brush | null | 线色 / 柱面色；为空时按内部色板取色。 |
| Fill | Brush | null | 面积 / 扇区填充色；为空时由 `Stroke` 淡出。 |
| Dash | FluentChartDash | Solid | 线型。`Solid` 且未指定 `Stroke` 时，色板循环到第 9 条序列起自动改虚线。 |
| Symbol | FluentChartSymbol | Default | 点标记形状（折线、散点读取）：`Default` / `Circle` / `Square` / `Triangle` / `Diamond` / `Cross` / `None`。 |
| Visible | bool | true | 是否参与绘制；关掉后不进刻度、不进命中、不进提示框，图例置灰。 |
| AxisId | int | 0 | 挂在哪条数值轴：0 = 近侧（左 / 下），1 = 远侧（右 / 上）；只支持 0 与 1。 |
| StackGroup | string | "" | 命名堆叠组：同组序列叠在同一根柱 / 同一条线上，空值序列自成一组；仅堆叠模式生效。 |
| Tag | object | null | 宿主自定义数据，图表不读。 |

两个派生序列类型供专用控件使用：`FluentChartIntervalSeries` 多出 `OpenPath` / `HighPath` / `LowPath` / `ClosePath` / `VolumePath`（K 线），`FluentChartBoxSeries` 多出 `MinimumPath` / `FirstQuartilePath` / `MedianPath` / `ThirdQuartilePath` / `MaximumPath` / `OutlierPath`（箱线，`OutlierPath` 指向数字集合或逗号分隔串）。集合类型 `FluentChartSeriesCollection` 在任一序列属性变化时自动让宿主图表重算重绘，无需 `RefreshData()`。

```xml
<ui:FluentLineChart>
    <ui:FluentLineChart.Series>
        <ui:FluentChartSeriesCollection>
            <ui:FluentChartSeries Name="今年" ItemsSource="{Binding ThisYear}"
                                  ValuePath="Qty" LabelPath="Month" Dash="Dash" />
            <ui:FluentChartSeries Name="去年" ItemsSource="{Binding LastYear}"
                                  ValuePath="Qty" LabelPath="Month" />
        </ui:FluentChartSeriesCollection>
    </ui:FluentLineChart.Series>
</ui:FluentLineChart>
```

## FluentCartesianChart · 直角坐标公共层

折线 / 柱状 / 散点 / K 线 / 箱线五个控件的中间基类，负责轴、网格、双数值轴与 dataZoom。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ShowGridLines | bool | true | 绘图区网格线。 |
| ShowAxisLines | bool | true | 轴线与刻度。 |
| XAxisKind | FluentChartAxisKind | Category | x 轴类型：`Category` 一项一格；`Value` 按数值定位置、刻度走 nice 步长；`Time` / `Log` 本版本未实现，赋值抛 `ArgumentOutOfRangeException`。 |
| XAxisTitle | string | "" | x 轴标题。 |
| YAxisTitle | string | "" | 近侧数值轴标题。 |
| LeftAxisMin / LeftAxisMax | double | NaN | 近侧数值轴手动域；NaN 表示自动取数据域。 |
| RightAxisMin / RightAxisMax | double | NaN | 远侧数值轴手动域；有序列 `AxisId` = 1 时远侧轴才出现。 |
| EnableZoom | bool | false | dataZoom 总开关。 |
| ZoomStart / ZoomEnd | double | 0 / 1 | 当前缩放窗口（全量域的 0..1 比例，越界自动夹，最小窗口 0.02）。 |

| 方法 | 说明 |
| --- | --- |
| ZoomTo(double start, double end) | 把缩放窗口设到全量域的 [start, end]。 |
| ResetZoom() | 恢复全量域；`EnableZoom` 为假时无操作。 |

缩放交互（`EnableZoom` = true 时）：滚轮以光标位置为锚缩放（每格 ×/÷1.2），按住左键在绘图区内拖动平移，双击复位；键盘 Ctrl+0 同样复位。缩放窗口参与刻度与轴标签计算，提示框与命中只针对可见范围内的点。

## FluentLineChart · 折线 / 面积图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Smooth | bool | false | 平滑曲线（Catmull-Rom 式三次贝塞尔，峰谷处允许轻微过冲）。 |
| ShowArea | bool | false | 线下方画面积填充。 |
| AreaGradient | bool | true | 面积用自上而下的渐变填充。 |
| AreaOpacity | byte | 46 | 面积填充不透明度（0..255）。 |
| ShowMarker | bool | true | 数据点标记。 |
| MarkerRadius | double | 3 | 标记半径（DIP）。 |
| StrokeThickness | double | 2 | 线宽。 |
| StackMode | FluentChartStackMode | None | 叠加方式：`None` / `Value` 按值累加 / `Percent` 每槽按同组正值之和归一，数值轴钉死 0..100。 |

```xml
<ui:FluentLineChart Title="趋势" Smooth="True" ShowArea="True" Height="260">
    <ui:FluentLineChart.Series>
        <ui:FluentChartSeriesCollection>
            <ui:FluentChartSeries Name="A" ItemsSource="{Binding SeriesA}" />
            <ui:FluentChartSeries Name="B" ItemsSource="{Binding SeriesB}" AxisId="1" />
        </ui:FluentChartSeriesCollection>
    </ui:FluentLineChart.Series>
</ui:FluentLineChart>
```

## FluentBarChart · 柱状 / 条形 / 直方图

同一控件覆盖竖向柱、横向条、堆叠、浮动区间柱与直方图。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | FluentChartOrientation | Vertical | `Vertical` 竖向柱（类目轴在下）/ `Horizontal` 横向条（类目轴在左）。 |
| BarGap | double | 2 | 同组相邻柱的间隙（DIP）。 |
| BarWidthRatio | double | 0.6 | 柱宽占槽宽比例。 |
| CornerRadius | double | 2 | 柱头圆角。 |
| GroupMode | FluentChartStackMode | None | 多序列分组：`None` 并排、`Value` 堆叠、`Percent` 百分比堆叠（数值轴钉死 0..100）；配合序列 `StackGroup` 分组堆叠。 |
| StackTotalLabel | bool | false | 堆叠柱顶端标合计。 |
| RangeItemsSource | IEnumerable | null | 浮动区间柱数据：配 `StartPath` / `EndPath` 取每根柱的起止值。 |
| StartPath / EndPath | string | "" | 区间起止的属性路径。 |
| HistogramBins | int | 0 | 直方图箱数；0 表示按 `HistogramBinRule` 自动。 |
| HistogramBinRule | FluentChartBinRule | Auto | 自动分箱：`Auto` 优先 Freedman-Diaconis（IQR 退化时用 Sturges）、`FreedmanDiaconis` 箱宽 = 2×IQR / n^(1/3)、`Sturges` 箱数 = ceil(log2(n)) + 1。 |
| SymbolKind | FluentChartSymbol | None | 象形柱标记：设为具体形状后柱体由标记堆叠成。 |
| SymbolSizeRatio | double | 1 | 象形标记相对柱宽的尺寸倍率。 |

直方图口径：`HistogramBins` > 0 或 `HistogramBinRule` 生效时，`ItemsSource`（或首条序列）的原始样本被分箱计数，类目轴变成数值区间；同时给了 `RangeItemsSource` 时区间柱优先。

```xml
<ui:FluentBarChart Title="成绩分布" HistogramBins="12"
                   ItemsSource="{Binding Scores}" Height="260" />
```

## FluentScatterChart · 散点 / 气泡图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SymbolKind | FluentChartSymbol | Circle | 点形状。 |
| PointOpacity | byte | 200 | 点不透明度。 |
| SizeValuePath | string | "" | 气泡尺寸取值路径；为空时全部等大（退化为散点）。 |
| MinBubbleRadius | double | 3 | 最小气泡半径。 |
| MaxBubbleRadius | double | 24 | 最大气泡半径。 |
| ShowTrendLine | bool | false | 趋势线，逐条可见序列各画一条。 |
| TrendLineMode | FluentChartTrendMode | Linear | `Linear` 最小二乘回归 / `MovingAverage` 滑动均线（窗口取点数一成，夹 3..21）。 |

散点的 x 来自序列 `XValuePath`（数值轴定位），y 来自 `ValuePath`；只给 `ItemsSource` 数字时 x 退化为序号。

```xml
<ui:FluentScatterChart Title="相关性" ShowTrendLine="True"
                       ItemsSource="{Binding Points}"
                       XValuePath="Height" ValuePath="Weight"
                       SizeValuePath="Age" Height="300" />
```

## FluentCandlestickChart · K 线图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IntervalSeries | FluentChartIntervalSeries | null | 带开 / 高 / 低 / 收路径的序列；为空时退化为普通数值序列。 |
| RisingColor / FallingColor | Color | 透明 | 涨 / 跌颜色；默认透明表示按 UI 文化取——中文文化红涨绿跌，其它文化绿涨红跌。 |
| HollowRising | bool | true | 阳线空心、阴线实心。 |
| WickThickness | double | 1 | 影线粗细。 |
| BodyWidthRatio | double | 0.7 | 实体宽度占槽宽比例。 |
| PeriodAggregation | FluentChartCandlePeriod | None | 聚合口径：`None` 逐条 / `Week` 自然周（周一起始）/ `Month` 自然月。 |
| ShowVolume | bool | false | 底部成交量副图。 |
| VolumeHeightRatio | double | 0.22 | 副图高度占绘图区比例。 |
| VolumeGap | double | 6 | 主图与副图间隙（DIP）。 |
| ShowCrosshair | bool | true | 十字准线跟随悬停。 |
| CrosshairLabel | bool | true | 准线两端标出对应轴值。 |

```csharp
candle.IntervalSeries = new FluentChartIntervalSeries
{
    Name = "日线",
    ItemsSource = bars,               // 每项含 Date/Open/High/Low/Close/Volume
    LabelPath = "Date", OpenPath = "Open", HighPath = "High",
    LowPath = "Low", ClosePath = "Close", VolumePath = "Volume"
};
candle.ShowVolume = true;
candle.PeriodAggregation = FluentChartCandlePeriod.Week;
```

## FluentBoxplotChart · 箱线图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| BoxSeries | FluentChartBoxSeries | null | 五数概括序列；任一路径留空时，该箱改由 `ItemsSource` 原始样本算出（混合口径：给了路径的用路径，没给的现算）。 |
| QuartileMethod | FluentChartQuartileMethod | Inclusive | `Inclusive` 线性插值（type-7，与 numpy 默认一致）/ `Exclusive` Tukey 合页。 |
| WhiskerRatio | double | 1.5 | 须线长度 = IQR 的倍数。 |
| ShowOutliers | bool | true | 画离群点。 |
| OutlierRadius | double | 2.5 | 离群点半径。 |
| MeanMarker | bool | false | 均值标记。 |
| BoxWidthRatio | double | 0.6 | 箱体宽占槽宽比例。 |
| CapWidthRatio | double | 0.5 | 帽线宽相对箱体。 |

```xml
<ui:FluentBoxplotChart Title="班组对比" Height="280">
    <ui:FluentBoxplotChart.BoxSeries>
        <ui:FluentChartBoxSeries Name="样本" ItemsSource="{Binding Samples}"
                                 LabelPath="Team" OutlierPath="Outliers" />
    </ui:FluentBoxplotChart.BoxSeries>
</ui:FluentBoxplotChart>
```

## FluentPieChart · 饼图 / 环形图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| InnerRadiusRatio | double | 0 | 内孔半径比例（0 实心饼，>0 环形）。 |
| StartAngle | double | -90 | 起始角（度，12 点方向起算）。 |
| SectorGapDegrees | double | 0 | 扇区间隙角。 |
| ExplodeRatio | double | 0 | 选中扇区外移比例。 |
| SectorSizing | FluentChartSectorSizing | EqualAngle | `EqualAngle` 常规饼 / `ValueAngle` 玫瑰（角度按值、半径另按值）/ `ValueRadius` 玫瑰（等分角度、半径按值）。 |
| LabelStyle | FluentChartLabelStyle | Outside | 扇区标签：`Outside` 外侧带引线 / `Inside` 内侧（空间不足自动退化）/ `None`。 |
| ShowPercentLabel | bool | true | 标签显示百分比。 |
| ShowValueLabel | bool | false | 标签显示原始值。 |
| CenterText | string | "" | 环心标题（仅环形有意义）。 |
| CenterValue | string | "" | 环心数值行。 |
| TotalValue | double | —（只读） | 可见扇区的值合计。 |

```xml
<ui:FluentPieChart Title="品类占比" InnerRadiusRatio="0.6"
                   CenterText="合计" CenterValue="128"
                   ItemsSource="{Binding Categories}"
                   ValuePath="Share" LabelPath="Name" Height="280" />
```

## FluentRadarChart · 雷达图

维度轴由 `Indicators` 定义，数据多边形由 `Series` 提供，两者按顺序对齐。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Indicators | FluentRadarIndicatorCollection | null | 维度轴：每项 `Name` / `Minimum` / `Maximum`（NaN 表示并入共享域）。 |
| SharedScale | bool | true | 所有轴共用一套数值域；为 false 时每轴按各自 `Minimum` / `Maximum` 归一。 |
| GridLevels | int | 5 | 网格环层数。 |
| Shape | FluentChartRadarShape | Polygon | `Polygon` 折线多边形 / `Circle` 光滑圆。 |
| ShowAreaFill | bool | true | 多边形面积填充。 |
| AreaOpacity | byte | 60 | 填充不透明度。 |
| ShowMarker | bool | true | 顶点标记。 |
| MarkerRadius | double | 3 | 顶点标记半径。 |

## FluentGaugeChart · 仪表盘

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Indicators | FluentGaugeIndicatorCollection | null | 指针：每项 `Name` / `Value` / `Minimum` / `Maximum` / `Color`（透明取序列色）/ `RadiusRatio`（仅 `Arc` 模式读取，NaN 按序号逐环收窄，有效值夹 0.05..1）。 |
| PointerType | FluentChartPointerType | Needle | `Needle` 指针 / `Arc` 进度环 / `None` 不画。 |
| StartAngle / EndAngle | double | -210 / 30 | 扫角范围（度）。 |
| SplitCount | int | 10 | 刻度分段数。 |
| ShowTicks | bool | true | 刻度线。 |
| ShowSplitLines | bool | true | 分段分隔线。 |
| ShowAxisLabel | bool | true | 轴数值标签。 |
| ShowValueText | bool | true | 中央数值文字。 |
| ValueTextFormat | string | "" | 中央数值格式化串。 |
| AxisBandRatio | double | 0.16 | 色带厚度占半径比例。 |
| AxisBandInnerRatio | double | 0.75 | 色带内缘半径比例。 |
| ColorStops | FluentGaugeStopCollection | null | 轴带分段着色：每项 `Offset`（0..1）+ `Color`。 |

```xml
<ui:FluentGaugeChart Title="负载" Height="240">
    <ui:FluentGaugeChart.Indicators>
        <ui:FluentGaugeIndicatorCollection>
            <ui:FluentGaugeIndicator Name="CPU" Value="63.5" Minimum="0" Maximum="100" />
        </ui:FluentGaugeIndicatorCollection>
    </ui:FluentGaugeChart.Indicators>
    <ui:FluentGaugeChart.ColorStops>
        <ui:FluentGaugeStopCollection>
            <ui:FluentGaugeStop Offset="0" Color="#4CAF50" />
            <ui:FluentGaugeStop Offset="0.7" Color="#FFC107" />
            <ui:FluentGaugeStop Offset="0.9" Color="#F44336" />
        </ui:FluentGaugeStopCollection>
    </ui:FluentGaugeChart.ColorStops>
</ui:FluentGaugeChart>
```

## FluentHeatmapChart · 热力图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Cells | object | null | 格子数据：`double[][]`（允许锯齿）或 `IEnumerable<FluentChartHeatCell>`；`NaN` 不参与取色域。 |
| Rows / Columns | IList | null | 行 / 列标签；为空时用序号。 |
| Ramp | FluentChartRamp | Sequential | 色带：`Sequential` 单向 / `SequentialLight` 浅底（格内写字用）/ `Diverging` 双向（中点中性）/ `Custom` 用 `CustomRamp`。 |
| CustomRamp | Color[] | null | 自定义色带停靠点（`Ramp` = `Custom` 时生效）。 |
| VisualMin / VisualMax | double | NaN | 取色域手动值；NaN 自动取数据 min/max。 |
| NaNColor | Color | 透明 | 缺数格底色；透明表示取主题 `SubtleFillTertiary`。 |
| CellGap | double | 1 | 格间隙（DIP）。 |
| ShowVisualBar | bool | true | 右侧连续色标条。 |
| ShowCellValues | bool | false | 格内写数值。 |
| CellValueFormat | string | "" | 格内数值格式化串。 |

`FluentChartHeatCell` 是普通类：`Row` / `Column` / `Value`，带 `ctor(int row, int column, double value)`。行列数由数据自动撑开，负下标夹到 0。

## FluentTreeMapChart · 树图（矩形树图）

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | 层级树根；节点带 `Label` / `Value` / `Fill` / `Children`。 |
| Depth | int | 2 | 平铺展示的层数；Squarify 贪心铺块，面积比 = 值比，输入顺序固定（值降序 → 名称 → 原索引）。 |
| NodeGap | double | 2 | 块间隙（DIP）。 |
| CornerRadius | double | 3 | 块圆角。 |
| LabelMode | FluentChartTreeLabelMode | Auto | `Auto` 块够大（≥48×24 DIP）写内部否则不写 / `Inside` 一律块内（溢出裁掉）/ `Outside` 左上角外侧 / `None`。 |
| ColorRamp | FluentChartRamp | SequentialLight | 按值着色的色带口径。 |
| CustomRamp | Color[] | null | 自定义色带。 |
| LeafTint | bool | true | 叶子块按父组色加深，保留分组色相。 |
| BreadcrumbHeight | double | 0 | >0 时顶部让出该高度画面包屑路径。 |

`FluentChartHierarchyNode` 是 `DependencyObject`：`Label` / `Value`（NaN 表示由子节点求和）/ `Fill` / `Children`（`FluentChartHierarchyNodeCollection`，自动维护 `Parent`）。

```xml
<ui:FluentTreeMapChart Title="营收构成" Depth="3" BreadcrumbHeight="24"
                       Height="320" x:Name="Tree" />
```

## FluentSunburstChart · 旭日图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | 层级树根，同树图。 |
| AngleRule | FluentChartSunburstAngleRule | ByValue | `ByValue` 父扇角 = 子扇角之和（跨层守恒）/ `EqualSlices` 同层兄弟等分父扇角。 |
| StartAngle | double | -90 | 起始角（度）。 |
| InnerRadiusRatio | double | 0.15 | 中心洞半径比例。 |
| RingWidthRatio | double | NaN | 每环宽度比例；NaN 按层数均分。 |
| LabelMode | FluentChartSunburstLabelMode | Auto | `Auto` 弧长放得下沿切线写、环窄沿半径写、否则不写 / `Radial` / `Tangential` / `None`。 |
| ShowLabel | bool | true | 标签总开关。 |
| FocusOnHover | bool | true | 悬停时点亮所在扇区到圆心的整条路径。 |
| CenterText | string | "" | 中心洞文字：放不下先缩字号，再拆两行，仍放不下才省略号。 |

## FluentFunnelChart · 漏斗图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SortOrder | FluentChartFunnelSort | Descending | `Descending` / `Ascending` / `None` 保持数据顺序（转化率漏斗常用）。 |
| Shape | FluentChartFunnelShape | Trapezoid | `Trapezoid` 梯形 / `Rectangle` 矩形。 |
| MaxSize | double | 100 | 最宽层占绘图区宽度的百分比。 |
| MinSize | double | 10 | 最窄层的最小宽度百分比（防止 0 宽看不见）。 |
| LayerGap | double | 2 | 层间隙（DIP）。 |
| ShowLabel | bool | true | 层名标签：画在带缘外侧，窄层用引线拉出。 |
| ShowPercent | bool | true | 右侧百分比：相对上一层的转化率。 |

## FluentSankeyChart · 桑基图

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Nodes | FluentChartSankeyNodeCollection | null | 节点：`Name` / `Label` / `Fill`。 |
| Links | FluentChartSankeyLinkCollection | null | 链路：`From` / `To` 直接指节点对象，或 `Source` / `Target` 按节点 `Name` 匹配；`Value` 为流量。 |
| Orient | FluentChartSankeyOrient | LeftToRight | 流向：按列分层 / 按行分层。 |
| NodeSort | FluentChartSankeySort | Auto | 同层排序：`Auto` 按吞吐（进 / 出取大者）降序减少交叉 / `Value` 升序 / `None` 保持添加顺序。 |
| NodeWidth | double | 12 | 节点条宽度（DIP）。 |
| NodeGap | double | 8 | 同层节点间隙。 |
| LinkOpacity | byte | 110 | 链路不透明度。 |
| ShowValues | bool | true | 节点标签旁显示吞吐数值。 |

分层按拓扑最长路计算；存在环时链路按断环顺序降级绘制（提示框仍可见）。节点 / 链路超上限抛异常而非截断。

## 选型速查

| 需求 | 控件 |
| --- | --- |
| 趋势随时间 / 类目变化 | FluentLineChart |
| 分类对比、区间、分布 | FluentBarChart |
| 两变量相关、三维气泡 | FluentScatterChart |
| 行情 OHLC | FluentCandlestickChart |
| 样本分布与离群 | FluentBoxplotChart |
| 构成占比 | FluentPieChart |
| 多维能力画像 | FluentRadarChart |
| 单值进度 / 多指针 | FluentGaugeChart |
| 二维密度矩阵 | FluentHeatmapChart |
| 层级面积构成 | FluentTreeMapChart |
| 层级环状构成 | FluentSunburstChart |
| 转化流失 | FluentFunnelChart |
| 流量去向 | FluentSankeyChart |
