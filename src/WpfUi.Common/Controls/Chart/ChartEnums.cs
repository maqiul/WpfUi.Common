using System.ComponentModel;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 图表坐标轴的类型。
    /// </summary>
    public enum FluentChartAxisKind
    {
        /// <summary>类目轴：一项一格，格宽相等，标签取数据项本身或 <c>LabelPath</c>。</summary>
        Category,

        /// <summary>数值轴：按数值定位置，刻度走 nice 步长。</summary>
        Value,

        /// <summary>时间轴——本版本未实现，赋值会抛 <see cref="System.ArgumentOutOfRangeException" />。</summary>
        Time,

        /// <summary>对数轴——本版本未实现，赋值会抛 <see cref="System.ArgumentOutOfRangeException" />。</summary>
        Log
    }

    /// <summary>
    /// 数值轴在绘图区的哪一侧。
    /// </summary>
    public enum FluentChartAxisPosition
    {
        /// <summary>靠近起点的一侧：纵轴为左、横轴为下。</summary>
        Near,

        /// <summary>远离起点的一侧：纵轴为右、横轴为上。</summary>
        Far
    }

    /// <summary>
    /// 图例位置。
    /// </summary>
    public enum FluentChartLegendPosition
    {
        /// <summary>绘图区上方，横向排列，放不下自动换行。</summary>
        Top,

        /// <summary>绘图区下方。</summary>
        Bottom,

        /// <summary>绘图区左侧，纵向排列。</summary>
        Left,

        /// <summary>绘图区右侧，纵向排列。</summary>
        Right
    }

    /// <summary>
    /// 多序列的叠加方式。
    /// </summary>
    public enum FluentChartStackMode
    {
        /// <summary>不叠加，各画各的。</summary>
        None,

        /// <summary>按值累加：后一条画在前一条之上。</summary>
        Value,

        /// <summary>按百分比归一：每个槽位归一到 0..100。</summary>
        Percent
    }

    /// <summary>
    /// 柱状与条形的朝向。
    /// </summary>
    public enum FluentChartOrientation
    {
        /// <summary>竖向柱子，类目轴在下方。</summary>
        Vertical,

        /// <summary>横向条形，类目轴在左方。</summary>
        Horizontal
    }

    /// <summary>
    /// 数据点标记的形状（散点、折线标记、象形柱共用）。
    /// </summary>
    public enum FluentChartSymbol
    {
        /// <summary>由控件决定（折线用圆点，散点用圆点）。</summary>
        Default,

        /// <summary>圆。</summary>
        Circle,

        /// <summary>方块。</summary>
        Square,

        /// <summary>三角。</summary>
        Triangle,

        /// <summary>菱形。</summary>
        Diamond,

        /// <summary>叉。</summary>
        Cross,

        /// <summary>不画。</summary>
        None
    }

    /// <summary>
    /// 序列线型。序列色循环到第 9 条起自动改用虚线，避免同色同形分不清。
    /// </summary>
    public enum FluentChartDash
    {
        /// <summary>实线（默认）。</summary>
        Solid,

        /// <summary>短划。</summary>
        Dash,

        /// <summary>点线。</summary>
        Dot,

        /// <summary>点划。</summary>
        DashDot
    }

    /// <summary>
    /// 散点趋势线类型。
    /// </summary>
    public enum FluentChartTrendMode
    {
        /// <summary>最小二乘线性回归。</summary>
        Linear,

        /// <summary>滑动均线：窗口取点数的一成，夹 3..21。</summary>
        MovingAverage
    }

    /// <summary>
    /// K 线周期聚合口径。
    /// </summary>
    public enum FluentChartCandlePeriod
    {
        /// <summary>不聚合，逐条画。</summary>
        None,

        /// <summary>按自然周聚合（周一为一周之始）。</summary>
        Week,

        /// <summary>按自然月聚合。</summary>
        Month
    }

    /// <summary>
    /// 直方图自动分箱的箱数规则。
    /// </summary>
    public enum FluentChartBinRule
    {
        /// <summary>优先 Freedman-Diaconis，IQR 退化时用 Sturges。</summary>
        Auto,

        /// <summary>Freedman-Diaconis：箱宽 = 2×IQR / n^(1/3)。</summary>
        FreedmanDiaconis,

        /// <summary>Sturges：箱数 = ceil(log2(n)) + 1。</summary>
        Sturges
    }

    /// <summary>
    /// 连续色阶的内置色带。
    /// </summary>
    public enum FluentChartRamp
    {
        /// <summary>单向前进（低→高），色相跨度大，适合热力图。</summary>
        Sequential,

        /// <summary>浅底单向，格子内还要写数字时用这套，文字对比更稳。</summary>
        SequentialLight,

        /// <summary>双向（低—中—高），中点固定一个中性色，适合有正负的量。</summary>
        Diverging,

        /// <summary>用 <c>CustomRamp</c> 给的停靠点。</summary>
        Custom
    }

    /// <summary>
    /// 箱线四分位口径。
    /// </summary>
    public enum FluentChartQuartileMethod
    {
        /// <summary>线性插值（type-7，与 numpy / pandas 默认一致）。</summary>
        Inclusive,

        /// <summary>Tukey 合页：奇数个数时中位数不进上下半区。</summary>
        Exclusive
    }

    /// <summary>
    /// 饼 / 环形的扇区尺寸口径。
    /// </summary>
    public enum FluentChartSectorSizing
    {
        /// <summary>角度按值分配、半径一律（常规饼）。</summary>
        EqualAngle,

        /// <summary>南丁格尔玫瑰（角度版）：角度按值分配，半径另按值伸缩。</summary>
        ValueAngle,

        /// <summary>玫瑰（半径版）：各扇区等分角度，半径按值伸缩。</summary>
        ValueRadius
    }

    /// <summary>
    /// 扇区标签位置。
    /// </summary>
    public enum FluentChartLabelStyle
    {
        /// <summary>扇区外侧，带引线。</summary>
        Outside,

        /// <summary>扇区内侧（空间不足时自动退化）。</summary>
        Inside,

        /// <summary>不画。</summary>
        None
    }

    /// <summary>
    /// 雷达图网格形状。
    /// </summary>
    public enum FluentChartRadarShape
    {
        /// <summary>折线多边形。</summary>
        Polygon,

        /// <summary>光滑圆。</summary>
        Circle
    }

    /// <summary>
    /// 仪表盘指针类型。
    /// </summary>
    public enum FluentChartPointerType
    {
        /// <summary>指针。</summary>
        Needle,

        /// <summary>进度环。</summary>
        Arc,

        /// <summary>不画指针。</summary>
        None
    }

    /// <summary>
    /// 漏斗层排序方式。
    /// </summary>
    public enum FluentChartFunnelSort
    {
        /// <summary>按值降序（默认）。</summary>
        Descending,

        /// <summary>按值升序。</summary>
        Ascending,

        /// <summary>保持数据顺序（转化率漏斗常用）。</summary>
        None
    }

    /// <summary>
    /// 漏斗层形状。
    /// </summary>
    public enum FluentChartFunnelShape
    {
        /// <summary>梯形。</summary>
        Trapezoid,

        /// <summary>矩形。</summary>
        Rectangle
    }

    /// <summary>
    /// 树图标签位置。
    /// </summary>
    public enum FluentChartTreeLabelMode
    {
        /// <summary>块够大写在内部，否则不写（面积小于 48×24 DIP 即跳过）。</summary>
        Auto,

        /// <summary>一律写在块内（溢出裁掉）。</summary>
        Inside,

        /// <summary>写在块左上角外侧。</summary>
        Outside,

        /// <summary>不写。</summary>
        None
    }

    /// <summary>
    /// 旭日图子节点分配父扇角的方式。
    /// </summary>
    public enum FluentChartSunburstAngleRule
    {
        /// <summary>按值比例：父扇角 = 子扇角之和（跨层守恒）。</summary>
        ByValue,

        /// <summary>等分：同层兄弟各占父扇角的 1/n，与值无关。</summary>
        EqualSlices
    }

    /// <summary>
    /// 桑基图流向。
    /// </summary>
    public enum FluentChartSankeyOrient
    {
        /// <summary>从左到右，层按列排。</summary>
        LeftToRight,

        /// <summary>从上到下，层按行排。</summary>
        TopToBottom
    }

    /// <summary>
    /// 桑基图同层节点排序口径。
    /// </summary>
    public enum FluentChartSankeySort
    {
        /// <summary>按节点吞吐（进 / 出取大者）降序，减少链路交叉（默认）。</summary>
        Auto,

        /// <summary>按吞吐升序。</summary>
        Value,

        /// <summary>保持添加顺序。</summary>
        None
    }

    /// <summary>
    /// 旭日图标签走向。
    /// </summary>
    public enum FluentChartSunburstLabelMode
    {
        /// <summary>弧长放得下就沿切线写，环宽够窄就沿半径写，否则不写。</summary>
        Auto,

        /// <summary>沿半径方向。</summary>
        Radial,

        /// <summary>沿切线方向。</summary>
        Tangential,

        /// <summary>不写。</summary>
        None
    }
}
