using System;
using System.Windows;
using System.Windows.Automation.Peers;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 点击 / 悬停数据对象时的事件参数。四类坐标都带上：笛卡尔族填 <see cref="PointIndex" />，
    /// 饼 / 热力 / 层级族填 <see cref="ItemIndex" />，桑基填 <see cref="LinkIndex" />；
    /// 未命中任何对象时全部为 <c>-1</c> 且 <see cref="Value" /> 为 <see cref="double.NaN" />。
    /// </summary>
    public sealed class FluentChartPointEventArgs : EventArgs
    {
        /// <summary>序列在 <c>Series</c> 集合里的下标；-1 表示无目标。</summary>
        public int SeriesIndex { get; internal set; } = -1;

        /// <summary>数据点在本序列里的下标；-1 表示该族不按点寻址。</summary>
        public int PointIndex { get; internal set; } = -1;

        /// <summary>条目下标（扇区、格子、节点、桑基节点）；-1 表示无目标。</summary>
        public int ItemIndex { get; internal set; } = -1;

        /// <summary>桑基链路下标；-1 表示不涉及链路。</summary>
        public int LinkIndex { get; internal set; } = -1;

        /// <summary>命中的序列对象；无目标时为 <c>null</c>。</summary>
        public FluentChartSeries Series { get; internal set; }

        /// <summary>序列显示名。</summary>
        public string Name { get; internal set; }

        /// <summary>命中点的数值；缺失或非数值目标为 <see cref="double.NaN" />。</summary>
        public double Value { get; internal set; } = double.NaN;

        /// <summary>命中点的类目名。</summary>
        public string Label { get; internal set; }
    }

    /// <summary>
    /// 图例项被点击时的事件参数。默认行为是切换该序列可见性；把 <see cref="Cancel" /> 置真
    /// 可以接管这次点击（例如做「单选隔离」）。
    /// </summary>
    public sealed class FluentChartLegendEventArgs : EventArgs
    {
        internal FluentChartLegendEventArgs(FluentChartSeries series, int index, bool nextVisible)
        {
            Series = series;
            SeriesIndex = index;
            NextVisible = nextVisible;
        }

        /// <summary>被点击的序列。</summary>
        public FluentChartSeries Series { get; private set; }

        /// <summary>序列下标。</summary>
        public int SeriesIndex { get; private set; }

        /// <summary>若不取消，控件将把可见性设成的目标值。</summary>
        public bool NextVisible { get; set; }

        /// <summary>置真则不改可见性（事件仍视为已处理）。</summary>
        public bool Cancel { get; set; }
    }

    /// <summary>
    /// 序列可见性变化后的通知参数（点击图例或宿主直接写 <c>Visible</c> 都会触发）。
    /// </summary>
    public sealed class FluentChartSeriesEventArgs : EventArgs
    {
        /// <summary>变化的序列。</summary>
        public FluentChartSeries Series { get; internal set; }

        /// <summary>序列下标。</summary>
        public int SeriesIndex { get; internal set; }

        /// <summary>变化后的可见性。</summary>
        public bool Visible { get; internal set; }
    }

    /// <summary>
    /// 图表的自动化对等体：自绘内容在辅助功能树里本不可见，这里以 <c>Custom</c> 类型
    /// 名义上挂标题、把文字摘要放进帮助文本，读屏至少能播报「几条序列、极值在哪」。
    /// </summary>
    internal sealed class FluentChartAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentChart _owner;

        internal FluentChartAutomationPeer(FluentChart owner)
            : base(owner)
        {
            _owner = owner;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return _owner.ChartAutomationControlType;
        }

        protected override string GetClassNameCore()
        {
            return _owner.GetType().Name;
        }

        protected override string GetNameCore()
        {
            string title = _owner.Title;
            return string.IsNullOrEmpty(title) ? base.GetNameCore() : title;
        }

        protected override string GetHelpTextCore()
        {
            return _owner.GetAccessibleSummary();
        }
    }
}
