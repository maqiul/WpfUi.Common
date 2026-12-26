#if NETFRAMEWORK
using System;
using System.ComponentModel.Design;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Design
{
    /// <summary>
    /// 序列集合的属性页编辑器。只在 net4x 编译——.NET 6+ 没有 System.Design，
    /// 而 XAML 设计器本来就能直接展开 ObservableCollection，不需要这套。
    /// </summary>
    internal sealed class FluentChartSeriesCollectionEditor : CollectionEditor
    {
        public FluentChartSeriesCollectionEditor()
            : base(typeof(FluentChartSeriesCollection))
        {
        }

        protected override string GetDisplayText(object value)
        {
            FluentChartSeries series = value as FluentChartSeries;
            if (series == null)
            {
                return base.GetDisplayText(value);
            }

            return string.IsNullOrEmpty(series.Name) ? "(未命名序列)" : series.Name;
        }
    }

    /// <summary>仪表盘指示器集合编辑器。</summary>
    internal sealed class FluentGaugeIndicatorCollectionEditor : CollectionEditor
    {
        public FluentGaugeIndicatorCollectionEditor()
            : base(typeof(FluentGaugeIndicatorCollection))
        {
        }

        protected override string GetDisplayText(object value)
        {
            FluentGaugeIndicator indicator = value as FluentGaugeIndicator;
            if (indicator == null)
            {
                return base.GetDisplayText(value);
            }

            return string.IsNullOrEmpty(indicator.Name) ? "(未命名指示器)" : indicator.Name;
        }
    }

    /// <summary>仪表盘色段停靠点编辑器。</summary>
    internal sealed class FluentGaugeStopCollectionEditor : CollectionEditor
    {
        public FluentGaugeStopCollectionEditor()
            : base(typeof(FluentGaugeStopCollection))
        {
        }
    }

    /// <summary>桑基节点集合编辑器。</summary>
    internal sealed class FluentSankeyNodeCollectionEditor : CollectionEditor
    {
        public FluentSankeyNodeCollectionEditor()
            : base(typeof(FluentChartSankeyNodeCollection))
        {
        }

        protected override string GetDisplayText(object value)
        {
            FluentChartSankeyNode node = value as FluentChartSankeyNode;
            if (node == null)
            {
                return base.GetDisplayText(value);
            }

            return string.IsNullOrEmpty(node.Name) ? "(未命名节点)" : node.Name;
        }
    }

    /// <summary>桑基链路集合编辑器。</summary>
    internal sealed class FluentSankeyLinkCollectionEditor : CollectionEditor
    {
        public FluentSankeyLinkCollectionEditor()
            : base(typeof(FluentChartSankeyLinkCollection))
        {
        }

        protected override string GetDisplayText(object value)
        {
            FluentChartSankeyLink link = value as FluentChartSankeyLink;
            if (link == null)
            {
                return base.GetDisplayText(value);
            }

            return link.Source + " → " + link.Target;
        }
    }
}
#endif
