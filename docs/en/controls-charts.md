# Controls · Charts

> Language: English | [简体中文](../controls-charts.md) <!--lang-->

This chapter covers the self-drawn chart family of WpfUi.Common: `FluentLineChart`, `FluentBarChart`, `FluentScatterChart`, `FluentCandlestickChart`, `FluentBoxplotChart`, `FluentPieChart`, `FluentRadarChart`, `FluentGaugeChart`, `FluentHeatmapChart`, `FluentTreeMapChart`, `FluentSunburstChart`, `FluentFunnelChart` and `FluentSankeyChart` — thirteen controls across five layout engines (Cartesian / angular / matrix / hierarchical / flow). Everything is drawn in `OnRender` with no third-party chart dependency, and every control supports hover tooltips, legend click-to-toggle rescaling, entry animation and PNG export.

- All types live in namespace `WpfUi.Common.Controls`, assembly `WpfUi.Common`. Use the XAML prefix:

```xml
xmlns:ui="http://schemas.wpfui-common/2026/xaml"
```

- All colors come from theme tokens: the series palette, grid lines, text and tooltip chrome read the current `FluentPalette` and follow `ApplicationThemeManager` themes (`Light` / `Dark` / `System`) automatically; each control calls `ApplicationThemeManager.EnsureInstalled(this)` in its constructor and repaints on theme change with no host wiring.
- All thirteen controls derive from the abstract base `FluentChart` (which derives from `Control`); shared members are listed below. The five Cartesian controls derive further from `FluentCartesianChart`, adding the axis and zoom group.
- Charts are focusable controls (`Focusable` / `IsTabStop` are true), unlike the pure-display controls that had focus disabled in 1.3.4: these need keyboard navigation.
- Data ceilings are declared as public constants on `FluentChartLimits`: at most `MaxSeries` = 32 series per chart, `MaxPointCount` = 65536 points per series, `MaxCategoryCount` = 20000 category slots, `MaxHeatCells` = 200000 cells and `MaxTreeNodes` = 20000 hierarchy nodes. Sankey is the exception: more than `MaxSankeyNodes` = 512 nodes or `MaxSankeyLinks` = 4096 links throws — silently truncating would yield a topologically broken diagram. Ordinary over-limit data is handled as "keep the front, skip the rest" without throwing. When the plot area is shorter than `MinPlotSize` = 16 DIP only the empty state is drawn, because squeezed tick labels would collide.
- Items that yield no value, `NaN` or `±Infinity` are treated as missing: they keep their slot but are not drawn, and a line breaks there instead of dragging the whole curve off-canvas.

## FluentChart · shared base class

The skeleton shared by every chart: title, legend, tooltip, entry animation, empty state, export, keyboard and accessibility summary. Hosts rarely use it directly; the members below exist on all thirteen controls.

### Properties

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Title | string | "" | Chart title drawn at the top; empty takes no height. |
| Series | FluentChartSeriesCollection | null | The series collection (`DefaultProperty`). When multiple series are given they win; the top-level `ItemsSource` group of properties counts as a single series. |
| ItemsSource | IEnumerable | null | Data for the top-level single series: raw numbers, or objects combined with the `*Path` properties. |
| ValuePath | string | "" | Value property path for the top-level single series. |
| LabelPath | string | "" | Category-name property path for the top-level single series. |
| XValuePath | string | "" | Horizontal-value property path for the top-level single series (scatter / bubble). |
| ShowLegend | bool | true | Whether the legend is shown. |
| LegendPosition | FluentChartLegendPosition | Top | Legend placement: `Top` / `Bottom` lay out horizontally and wrap; `Left` / `Right` stack vertically. |
| EnableToolTip | bool | true | Hover tooltip. Turning it off still raises `PointHoverChanged`, it just suppresses the popup. |
| AxisTickLabelFormat | string | "{}" | Format string for tick and tooltip numbers (e.g. `0.0`, `{0:P0}`), handled by the internal `ChartFormat`. |
| EnableAnimation | bool | true | Entry animation: on first load or data change the drawing grows from zero over `AnimationDurationMs`. |
| AnimationDurationMs | int | 240 | Entry animation duration in milliseconds. |
| EmptyText | string | "" | Placeholder text for the empty state; when blank a localized built-in string is used (literal Chinese: 暂无数据, "no data"). |

### Events

| Event | Payload | Notes |
| --- | --- | --- |
| PointClicked | `FluentChartPointEventArgs` | A data point / sector / node was clicked. |
| PointHoverChanged | `FluentChartPointEventArgs` | The hover target changed (including leaving, where the indexes are -1). |
| LegendItemClicked | `FluentChartLegendEventArgs` | A legend item was clicked; set `Cancel` to veto the visibility toggle. |
| SeriesVisibilityChanged | `FluentChartSeriesEventArgs` | Raised after a series' visibility actually changed. |

`FluentChartPointEventArgs` carries `Series` / `SeriesIndex` / `PointIndex` / `ItemIndex` / `LinkIndex` / `Name` / `Label` / `Value`: each engine fills the relevant subset, unrelated indexes are -1. `FluentChartLegendEventArgs` carries `Series` / `SeriesIndex` / `NextVisible` / `Cancel`. `FluentChartSeriesEventArgs` carries `Series` / `SeriesIndex` / `Visible`.

### Methods

| Method | Notes |
| --- | --- |
| RefreshData() | Manually recompute and repaint after in-place source mutations (no collection swap, no property change). |
| SetSeriesVisible(int index, bool visible) | Set visibility by series index, for hosts wiring their own legend. |
| ToBitmap(int width, int height) | Off-screen render of the whole chart as a `RenderTargetBitmap` (drawn at animation completion). |
| SavePng(string path, int width, int height) | Off-screen render written to a PNG file. |
| GetAccessibleSummary() | Returns a one-line text summary of the chart (used for the UIA description); subclasses override it. |

### Keyboard and accessibility

After Tab focus: arrow keys move the selected point, Home / End jump to the ends, Enter / Space raise `PointClicked` for the selection, Esc closes the tooltip, Ctrl+0 resets the zoom (zoomable charts only). `GetAccessibleSummary()` emits a "title + series count + extreme point" sentence for screen readers.

### Example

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

## FluentChartSeries · series and data

A series describes where its data comes from, what it is called, how it is stroked and filled, and whether it currently participates in drawing. It is a `DependencyObject`, so every property is settable and bindable in XAML; but a series inside a collection is not on the logical tree until adopted, so `{Binding}` against the host `DataContext` is unreliable there — use `{Binding ElementName=…}` / `{StaticResource …}` for `ItemsSource`, or assign in code.

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Name | string | "" | Series name shown in legend and tooltip; blank auto-numbers as "Series N". |
| ItemsSource | IEnumerable | null | Data: raw numbers, or objects with the `*Path` properties (dotted paths supported). |
| ValuePath | string | "" | Value property path; blank means the item itself is the number. |
| LabelPath | string | "" | Category-name property path; blank falls back to the index. |
| XValuePath | string | "" | Horizontal value path for numeric x axes; blank degrades x to the index. |
| Stroke | Brush | null | Line / bar color; null takes the internal palette. |
| Fill | Brush | null | Area / sector fill; null fades from `Stroke`. |
| Dash | FluentChartDash | Solid | Line dash. With `Solid` and no explicit `Stroke`, the chart switches series 9+ to dashed automatically as the palette cycles. |
| Symbol | FluentChartSymbol | Default | Marker shape (read by line and scatter): `Default` / `Circle` / `Square` / `Triangle` / `Diamond` / `Cross` / `None`. |
| Visible | bool | true | Whether it participates in drawing; off means no scale, no hit-test, no tooltip, greyed legend entry. |
| AxisId | int | 0 | Which numeric axis: 0 = near side (left / bottom), 1 = far side (right / top); only 0 and 1 are supported. |
| StackGroup | string | "" | Named stacking group: same-group series stack on one bar / line, blank forms its own group; stacking modes only. |
| Tag | object | null | Host payload; the chart never reads it. |

Two derived series types serve dedicated controls: `FluentChartIntervalSeries` adds `OpenPath` / `HighPath` / `LowPath` / `ClosePath` / `VolumePath` (candlestick), and `FluentChartBoxSeries` adds `MinimumPath` / `FirstQuartilePath` / `MedianPath` / `ThirdQuartilePath` / `MaximumPath` / `OutlierPath` (boxplot; `OutlierPath` points to a number collection or comma-separated string). The collection type `FluentChartSeriesCollection` notifies the host chart on any series property change, so no `RefreshData()` is needed.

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

## FluentCartesianChart · Cartesian layer

The intermediate base of the line / bar / scatter / candlestick / boxplot controls, owning axes, grid, dual numeric axes and dataZoom.

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| ShowGridLines | bool | true | Grid lines in the plot area. |
| ShowAxisLines | bool | true | Axis lines and ticks. |
| XAxisKind | FluentChartAxisKind | Category | x-axis kind: `Category` one slot per item; `Value` positions by number with nice steps; `Time` / `Log` are not implemented in this version and assigning them throws `ArgumentOutOfRangeException`. |
| XAxisTitle | string | "" | x-axis title. |
| YAxisTitle | string | "" | Near-side numeric axis title. |
| LeftAxisMin / LeftAxisMax | double | NaN | Manual near-side domain; NaN means auto from data. |
| RightAxisMin / RightAxisMax | double | NaN | Manual far-side domain; the far axis appears only when some series has `AxisId` = 1. |
| EnableZoom | bool | false | Master switch for dataZoom. |
| ZoomStart / ZoomEnd | double | 0 / 1 | Current zoom window as 0..1 fractions of the full domain (clamped; minimum window 0.02). |

| Method | Notes |
| --- | --- |
| ZoomTo(double start, double end) | Set the zoom window to [start, end] of the full domain. |
| ResetZoom() | Restore the full domain; no-op when `EnableZoom` is false. |

Zoom gestures (with `EnableZoom` = true): the mouse wheel zooms anchored at the cursor (×/÷1.2 per notch), holding the left button inside the plot pans, double-click resets; Ctrl+0 does the same from the keyboard. The zoom window feeds tick and label computation, and tooltips / hit-testing only cover points inside the visible range.

## FluentLineChart · line / area

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Smooth | bool | false | Smooth curves (Catmull-Rom style cubic Bézier; slight overshoot at peaks is allowed). |
| ShowArea | bool | false | Fill the area under the line. |
| AreaGradient | bool | true | Fill the area with a top-down gradient. |
| AreaOpacity | byte | 46 | Area fill opacity (0..255). |
| ShowMarker | bool | true | Data point markers. |
| MarkerRadius | double | 3 | Marker radius in DIP. |
| StrokeThickness | double | 2 | Line width. |
| StackMode | FluentChartStackMode | None | Stacking: `None` / `Value` accumulates / `Percent` normalizes each slot by the group's positive sum with the axis pinned to 0..100. |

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

## FluentBarChart · bar / column / histogram

One control covering vertical columns, horizontal bars, stacking, floating range bars and histograms.

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Orientation | FluentChartOrientation | Vertical | `Vertical` columns (category axis at the bottom) / `Horizontal` bars (category axis at the left). |
| BarGap | double | 2 | Gap between adjacent bars in a group, in DIP. |
| BarWidthRatio | double | 0.6 | Bar width as a fraction of the slot. |
| CornerRadius | double | 2 | Rounded bar caps. |
| GroupMode | FluentChartStackMode | None | Grouping: `None` side by side, `Value` stacked, `Percent` percentage-stacked (axis pinned to 0..100); combine with series `StackGroup` for grouped stacking. |
| StackTotalLabel | bool | false | Print the total above stacked bars. |
| RangeItemsSource | IEnumerable | null | Floating range bars: pair with `StartPath` / `EndPath` for each bar's endpoints. |
| StartPath / EndPath | string | "" | Property paths for the range endpoints. |
| HistogramBins | int | 0 | Histogram bin count; 0 means auto per `HistogramBinRule`. |
| HistogramBinRule | FluentChartBinRule | Auto | Auto binning: `Auto` prefers Freedman-Diaconis (Sturges when the IQR degenerates), `FreedmanDiaconis` bin width = 2×IQR / n^(1/3), `Sturges` bins = ceil(log2(n)) + 1. |
| SymbolKind | FluentChartSymbol | None | Pictorial bars: with a concrete shape the bar is built from stacked glyphs. |
| SymbolSizeRatio | double | 1 | Glyph size multiplier relative to the bar width. |

Histogram semantics: when `HistogramBins` > 0 or `HistogramBinRule` applies, the raw samples of `ItemsSource` (or the first series) are binned and counted and the category axis becomes numeric intervals; if `RangeItemsSource` is set at the same time, range bars win.

```xml
<ui:FluentBarChart Title="成绩分布" HistogramBins="12"
                   ItemsSource="{Binding Scores}" Height="260" />
```

## FluentScatterChart · scatter / bubble

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| SymbolKind | FluentChartSymbol | Circle | Point shape. |
| PointOpacity | byte | 200 | Point opacity. |
| SizeValuePath | string | "" | Bubble size path; blank means uniform dots (a plain scatter). |
| MinBubbleRadius | double | 3 | Smallest bubble radius. |
| MaxBubbleRadius | double | 24 | Largest bubble radius. |
| ShowTrendLine | bool | false | Trend lines, one per visible series. |
| TrendLineMode | FluentChartTrendMode | Linear | `Linear` least-squares regression / `MovingAverage` rolling mean (window = a tenth of the point count, clamped 3..21). |

Scatter x comes from the series `XValuePath` (numeric axis placement) and y from `ValuePath`; with only raw numbers in `ItemsSource`, x degrades to the index.

```xml
<ui:FluentScatterChart Title="相关性" ShowTrendLine="True"
                       ItemsSource="{Binding Points}"
                       XValuePath="Height" ValuePath="Weight"
                       SizeValuePath="Age" Height="300" />
```

## FluentCandlestickChart · candlestick

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| IntervalSeries | FluentChartIntervalSeries | null | Series carrying open/high/low/close paths; null degrades to a plain value series. |
| RisingColor / FallingColor | Color | transparent | Up / down colors; the transparent default resolves by UI culture — Chinese culture paints rises red and falls green, other cultures the reverse. |
| HollowRising | bool | true | Hollow up-candles, solid down-candles. |
| WickThickness | double | 1 | Wick stroke width. |
| BodyWidthRatio | double | 0.7 | Body width as a fraction of the slot. |
| PeriodAggregation | FluentChartCandlePeriod | None | Aggregation: `None` per bar / `Week` calendar weeks (Monday start) / `Month` calendar months. |
| ShowVolume | bool | false | Volume sub-pane at the bottom. |
| VolumeHeightRatio | double | 0.22 | Sub-pane height as a fraction of the plot. |
| VolumeGap | double | 6 | Gap between main and sub pane, in DIP. |
| ShowCrosshair | bool | true | Crosshair follows the hover. |
| CrosshairLabel | bool | true | Label the crosshair ends with the corresponding axis values. |

```csharp
candle.IntervalSeries = new FluentChartIntervalSeries
{
    Name = "日线",
    ItemsSource = bars,               // each item has Date/Open/High/Low/Close/Volume
    LabelPath = "Date", OpenPath = "Open", HighPath = "High",
    LowPath = "Low", ClosePath = "Close", VolumePath = "Volume"
};
candle.ShowVolume = true;
candle.PeriodAggregation = FluentChartCandlePeriod.Week;
```

## FluentBoxplotChart · boxplot

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| BoxSeries | FluentChartBoxSeries | null | Five-number-summary series; any blank path makes that box compute from the raw `ItemsSource` samples instead (mixed mode: given paths win, missing ones are computed). |
| QuartileMethod | FluentChartQuartileMethod | Inclusive | `Inclusive` linear interpolation (type-7, same as the numpy default) / `Exclusive` Tukey hinges. |
| WhiskerRatio | double | 1.5 | Whisker length as a multiple of the IQR. |
| ShowOutliers | bool | true | Draw outlier points. |
| OutlierRadius | double | 2.5 | Outlier point radius. |
| MeanMarker | bool | false | Draw the mean marker. |
| BoxWidthRatio | double | 0.6 | Box width as a fraction of the slot. |
| CapWidthRatio | double | 0.5 | Cap width relative to the box. |

```xml
<ui:FluentBoxplotChart Title="班组对比" Height="280">
    <ui:FluentBoxplotChart.BoxSeries>
        <ui:FluentChartBoxSeries Name="样本" ItemsSource="{Binding Samples}"
                                 LabelPath="Team" OutlierPath="Outliers" />
    </ui:FluentBoxplotChart.BoxSeries>
</ui:FluentBoxplotChart>
```

## FluentPieChart · pie / donut

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| InnerRadiusRatio | double | 0 | Inner hole radius ratio (0 solid pie, >0 donut). |
| StartAngle | double | -90 | Start angle in degrees (12 o'clock reference). |
| SectorGapDegrees | double | 0 | Gap angle between sectors. |
| ExplodeRatio | double | 0 | How far the selected sector pops out. |
| SectorSizing | FluentChartSectorSizing | EqualAngle | `EqualAngle` ordinary pie / `ValueAngle` Nightingale rose (angle by value, radius also by value) / `ValueRadius` rose (equal angles, radius by value). |
| LabelStyle | FluentChartLabelStyle | Outside | Sector labels: `Outside` with leader lines / `Inside` (degrades automatically when space runs out) / `None`. |
| ShowPercentLabel | bool | true | Show percentages in labels. |
| ShowValueLabel | bool | false | Show raw values in labels. |
| CenterText | string | "" | Center title (only meaningful for donuts). |
| CenterValue | string | "" | Center value line. |
| TotalValue | double | — (read-only) | Sum of the visible sectors. |

```xml
<ui:FluentPieChart Title="品类占比" InnerRadiusRatio="0.6"
                   CenterText="合计" CenterValue="128"
                   ItemsSource="{Binding Categories}"
                   ValuePath="Share" LabelPath="Name" Height="280" />
```

## FluentRadarChart · radar

The dimension axes are defined by `Indicators`, the data polygons by `Series`, matched in order.

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Indicators | FluentRadarIndicatorCollection | null | Dimension axes: each item has `Name` / `Minimum` / `Maximum` (NaN merges into the shared domain). |
| SharedScale | bool | true | All axes share one numeric domain; false normalizes each axis by its own `Minimum` / `Maximum`. |
| GridLevels | int | 5 | Number of grid rings. |
| Shape | FluentChartRadarShape | Polygon | `Polygon` straight-edged / `Circle` smooth. |
| ShowAreaFill | bool | true | Fill the polygon area. |
| AreaOpacity | byte | 60 | Fill opacity. |
| ShowMarker | bool | true | Vertex markers. |
| MarkerRadius | double | 3 | Vertex marker radius. |

## FluentGaugeChart · gauge

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Indicators | FluentGaugeIndicatorCollection | null | Pointers: each item has `Name` / `Value` / `Minimum` / `Maximum` / `Color` (transparent takes the series color) / `RadiusRatio` (read in `Arc` mode only; NaN shrinks ring by ring per index, finite values clamp to 0.05..1). |
| PointerType | FluentChartPointerType | Needle | `Needle` pointer / `Arc` progress ring / `None`. |
| StartAngle / EndAngle | double | -210 / 30 | Sweep range in degrees. |
| SplitCount | int | 10 | Number of scale splits. |
| ShowTicks | bool | true | Tick marks. |
| ShowSplitLines | bool | true | Split divider lines. |
| ShowAxisLabel | bool | true | Axis value labels. |
| ShowValueText | bool | true | Center value text. |
| ValueTextFormat | string | "" | Format string for the center value. |
| AxisBandRatio | double | 0.16 | Band thickness as a fraction of the radius. |
| AxisBandInnerRatio | double | 0.75 | Band inner radius ratio. |
| ColorStops | FluentGaugeStopCollection | null | Band segmentation: each stop has `Offset` (0..1) + `Color`. |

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

## FluentHeatmapChart · heatmap

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Cells | object | null | Cell data: `double[][]` (jagged allowed) or `IEnumerable<FluentChartHeatCell>`; `NaN` cells stay out of the color domain. |
| Rows / Columns | IList | null | Row / column labels; indexes when null. |
| Ramp | FluentChartRamp | Sequential | Color ramp: `Sequential` one-way / `SequentialLight` light-based (use when writing numbers in cells) / `Diverging` two-way with a neutral midpoint / `Custom` uses `CustomRamp`. |
| CustomRamp | Color[] | null | Custom ramp stops (effective when `Ramp` = `Custom`). |
| VisualMin / VisualMax | double | NaN | Manual color domain; NaN auto-fits the data min/max. |
| NaNColor | Color | transparent | Missing-cell background; transparent takes the theme's `SubtleFillTertiary`. |
| CellGap | double | 1 | Gap between cells in DIP. |
| ShowVisualBar | bool | true | Continuous color legend bar on the right. |
| ShowCellValues | bool | false | Write values inside cells. |
| CellValueFormat | string | "" | Format string for in-cell values. |

`FluentChartHeatCell` is a plain class with `Row` / `Column` / `Value` and a `ctor(int row, int column, double value)`. Row and column counts grow to fit the data; negative indexes clamp to 0.

## FluentTreeMapChart · treemap

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | Hierarchy root; nodes carry `Label` / `Value` / `Fill` / `Children`. |
| Depth | int | 2 | Levels laid out flat; the Squarify greedy packing keeps area ratio = value ratio with a fixed input order (value desc → name → original index). |
| NodeGap | double | 2 | Gap between tiles in DIP. |
| CornerRadius | double | 3 | Tile corner radius. |
| LabelMode | FluentChartTreeLabelMode | Auto | `Auto` writes inside when the tile is big enough (≥48×24 DIP) and skips otherwise / `Inside` always inside (clipped on overflow) / `Outside` above-left of the tile / `None`. |
| ColorRamp | FluentChartRamp | SequentialLight | Ramp used for value-based coloring. |
| CustomRamp | Color[] | null | Custom ramp. |
| LeafTint | bool | true | Leaf tiles deepen the parent group's hue, preserving group identity. |
| BreadcrumbHeight | double | 0 | When >0 the top reserves that height for the breadcrumb path. |

`FluentChartHierarchyNode` is a `DependencyObject`: `Label` / `Value` (NaN means "sum of children") / `Fill` / `Children` (`FluentChartHierarchyNodeCollection`, which maintains `Parent` automatically).

```xml
<ui:FluentTreeMapChart Title="营收构成" Depth="3" BreadcrumbHeight="24"
                       Height="320" x:Name="Tree" />
```

## FluentSunburstChart · sunburst

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | Hierarchy root, same as the treemap. |
| AngleRule | FluentChartSunburstAngleRule | ByValue | `ByValue` parent angle = sum of children (conserved across levels) / `EqualSlices` siblings split the parent angle evenly regardless of value. |
| StartAngle | double | -90 | Start angle in degrees. |
| InnerRadiusRatio | double | 0.15 | Center hole radius ratio. |
| RingWidthRatio | double | NaN | Per-ring width ratio; NaN divides the remaining radius evenly by depth. |
| LabelMode | FluentChartSunburstLabelMode | Auto | `Auto` tangential when the arc fits, radial when the ring is narrow, otherwise skipped / `Radial` / `Tangential` / `None`. |
| ShowLabel | bool | true | Master label switch. |
| FocusOnHover | bool | true | Hover lights up the whole sector-to-center path. |
| CenterText | string | "" | Center hole text: shrink the font first, then split into two lines, ellipsize only as a last resort. |

## FluentFunnelChart · funnel

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| SortOrder | FluentChartFunnelSort | Descending | `Descending` / `Ascending` / `None` keeps data order (typical for conversion funnels). |
| Shape | FluentChartFunnelShape | Trapezoid | `Trapezoid` / `Rectangle`. |
| MaxSize | double | 100 | Widest layer as a percentage of the plot width. |
| MinSize | double | 10 | Minimum width percentage for the narrowest layer (keeps tiny layers visible). |
| LayerGap | double | 2 | Gap between layers in DIP. |
| ShowLabel | bool | true | Layer names outside the band edge, with leader lines for narrow layers. |
| ShowPercent | bool | true | Right-side percentage: conversion relative to the previous layer. |

## FluentSankeyChart · sankey

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Nodes | FluentChartSankeyNodeCollection | null | Nodes: `Name` / `Label` / `Fill`. |
| Links | FluentChartSankeyLinkCollection | null | Links: `From` / `To` reference node objects directly, or `Source` / `Target` match node `Name`s; `Value` is the flow. |
| Orient | FluentChartSankeyOrient | LeftToRight | Flow direction: layers as columns / layers as rows. |
| NodeSort | FluentChartSankeySort | Auto | Same-layer order: `Auto` sorts by throughput (max of in/out) descending to reduce crossings / `Value` ascending / `None` keeps insertion order. |
| NodeWidth | double | 12 | Node bar width in DIP. |
| NodeGap | double | 8 | Gap between same-layer nodes. |
| LinkOpacity | byte | 110 | Link opacity. |
| ShowValues | bool | true | Show the throughput number beside node labels. |

Layers follow the longest topological path; cycles degrade to a broken-order layout (tooltips still work). Exceeding the node / link ceilings throws instead of truncating.

## Quick chooser

| Need | Control |
| --- | --- |
| Trend over time / category | FluentLineChart |
| Category comparison, ranges, distribution | FluentBarChart |
| Two-variable correlation, 3-D bubbles | FluentScatterChart |
| OHLC market data | FluentCandlestickChart |
| Sample spread and outliers | FluentBoxplotChart |
| Composition share | FluentPieChart |
| Multi-dimensional profile | FluentRadarChart |
| Single-value progress / multi-pointer | FluentGaugeChart |
| 2-D density matrix | FluentHeatmapChart |
| Hierarchical area composition | FluentTreeMapChart |
| Hierarchical ring composition | FluentSunburstChart |
| Conversion drop-off | FluentFunnelChart |
| Flow distribution | FluentSankeyChart |
