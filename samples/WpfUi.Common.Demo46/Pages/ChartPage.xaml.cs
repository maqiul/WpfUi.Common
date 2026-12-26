using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 图表族演示页：按五套引擎分区（笛卡尔 / 角向 / 矩阵 / 层级 / 流向），
    /// 数据全部用匿名对象 + ValuePath/LabelPath 绑定，贴近真实宿主用法；
    /// 交互区演示 dataZoom 滑杆、最后可见序列的图例否决（Cancel）与 SavePng 导出。
    /// </summary>
    public partial class ChartPage : FluentPage
    {
        private static readonly string[] Months = { "1月", "2月", "3月", "4月", "5月", "6月", "7月", "8月", "9月", "10月", "11月", "12月" };

        public ChartPage()
        {
            InitializeComponent();
            BuildLine();
            BuildBar();
            BuildScatter();
            BuildCandle();
            BuildBox();
            BuildPie();
            BuildRadar();
            BuildGauge();
            BuildHeat();
            BuildTree();
            BuildFlow();
            BuildInteractions();
        }

        private static List<object> SeriesColumn(string[] labels, double[] values)
        {
            return labels.Select((label, i) => (object)new { Label = label, Value = values[i] }).ToList();
        }

        private void BuildLine()
        {
            double[] shopA = { 12, 18, 15, 22, 28, 25, 31, 36, 30, 34, 41, 45 };
            double[] shopB = { 8, 11, 14, 13, 19, 24, 22, 26, 29, 33, 30, 35 };
            LineMain.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "旗舰店甲",
                    ItemsSource = SeriesColumn(Months, shopA),
                    ValuePath = "Value",
                    LabelPath = "Label"
                },
                new FluentChartSeries
                {
                    Name = "旗舰店乙",
                    ItemsSource = SeriesColumn(Months, shopB),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };
            LineMain.Smooth = true;
            LineMain.ShowArea = true;
            LineMain.AreaGradient = true;
            LineMain.YAxisTitle = "营收（万元）";
            LineMain.XAxisTitle = "月份";

            // 堆叠：两条序列同轴累加
            LineStack.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "线上",
                    StackGroup = "渠道",
                    ItemsSource = SeriesColumn(Months.Take(8).ToArray(), new double[] { 6, 8, 7, 10, 12, 11, 14, 16 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                },
                new FluentChartSeries
                {
                    Name = "线下",
                    StackGroup = "渠道",
                    ItemsSource = SeriesColumn(Months.Take(8).ToArray(), new double[] { 4, 5, 3, 6, 7, 8, 6, 9 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };
            LineStack.StackMode = FluentChartStackMode.Value;
            LineStack.ShowArea = true;
            LineStack.ShowMarker = true;
        }

        private void BuildBar()
        {
            string[] groups = { "华东", "华南", "华北", "西南" };
            BarGroup.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "一季度",
                    ItemsSource = SeriesColumn(groups, new double[] { 42, 33, 28, 17 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                },
                new FluentChartSeries
                {
                    Name = "二季度",
                    ItemsSource = SeriesColumn(groups, new double[] { 38, 41, 24, 22 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };
            BarGroup.YAxisTitle = "销量";

            string[] channels = { "搜索", "信息流", "私域", "线下", "联盟" };
            BarHStack.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "曝光",
                    StackGroup = "漏斗",
                    ItemsSource = SeriesColumn(channels, new double[] { 120, 200, 60, 90, 45 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                },
                new FluentChartSeries
                {
                    Name = "点击",
                    StackGroup = "漏斗",
                    ItemsSource = SeriesColumn(channels, new double[] { 34, 55, 26, 18, 12 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                },
                new FluentChartSeries
                {
                    Name = "转化",
                    StackGroup = "漏斗",
                    ItemsSource = SeriesColumn(channels, new double[] { 9, 14, 11, 6, 3 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };
            BarHStack.StackTotalLabel = true;
            BarHStack.AxisTickLabelFormat = "0";

            // 直方图：连续样本按图表级 ItemsSource 喂，控件自动分箱
            var rnd = new Random(20261225);
            var samples = new List<object>();
            for (int i = 0; i < 240; i++)
            {
                double v = 65 + rnd.NextGaussian(0, 14);
                samples.Add(new { Value = Math.Max(0, v) });
            }

            BarHistogram.ItemsSource = samples;
            BarHistogram.ValuePath = "Value";
            BarHistogram.HistogramBins = 10;
            BarHistogram.ShowLegend = false;
        }

        private void BuildScatter()
        {
            var rnd = new Random(7);
            var points = new List<object>();
            for (int i = 0; i < 46; i++)
            {
                double x = 1 + rnd.NextDouble() * 9;
                points.Add(new
                {
                    Label = "样本" + (i + 1).ToString(CultureInfo.CurrentCulture),
                    X = x,
                    Value = 12 + x * 7.5 + (rnd.NextDouble() - 0.5) * 16,
                    Size = 2 + rnd.NextDouble() * 9
                });
            }

            Scatter.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "投放点",
                    ItemsSource = points,
                    ValuePath = "Value",
                    XValuePath = "X",
                    LabelPath = "Label"
                }
            };
            Scatter.SizeValuePath = "Size";
            Scatter.ShowTrendLine = true;
            Scatter.XAxisTitle = "投放费用（万元）";
            Scatter.YAxisTitle = "回报（万元）";
        }

        private void BuildCandle()
        {
            var rnd = new Random(31);
            var bars = new List<object>();
            double open = 42.5;
            var day = new DateTime(2026, 10, 8);
            for (int i = 0; i < 30; i++)
            {
                while (day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday)
                {
                    day = day.AddDays(1);
                }

                double close = open + (rnd.NextDouble() - 0.48) * 3.2;
                double high = Math.Max(open, close) + rnd.NextDouble() * 1.1;
                double low = Math.Min(open, close) - rnd.NextDouble() * 1.1;
                bars.Add(new
                {
                    Label = day.ToString("MM-dd", CultureInfo.InvariantCulture),
                    Open = open,
                    High = high,
                    Low = low,
                    Close = close,
                    Volume = 80 + rnd.NextDouble() * 220
                });
                open = close;
                day = day.AddDays(1);
            }

            Candle.IntervalSeries = new FluentChartIntervalSeries
            {
                Name = "示例股份",
                ItemsSource = bars,
                LabelPath = "Label",
                OpenPath = "Open",
                HighPath = "High",
                LowPath = "Low",
                ClosePath = "Close",
                VolumePath = "Volume"
            };
            Candle.ShowLegend = false;
        }

        private void BuildBox()
        {
            var boxItems = new List<object>
            {
                new
                {
                    Label = "产线一",
                    Minimum = 12.0,
                    Q1 = 18.0,
                    Median = 23.0,
                    Q3 = 29.0,
                    Maximum = 36.0,
                    Outliers = new double[] { 42.5 }
                },
                new
                {
                    Label = "产线二",
                    Minimum = 8.0,
                    Q1 = 15.0,
                    Median = 20.5,
                    Q3 = 26.0,
                    Maximum = 33.0,
                    Outliers = new double[0]
                }
            };

            // 第三条直接喂原始样本，分位数由控件按 Tukey 法现算
            var rnd = new Random(99);
            var samples = new List<double>();
            for (int i = 0; i < 40; i++)
            {
                samples.Add(16 + rnd.NextGaussian(0, 5));
            }

            boxItems.Add(new { Label = "产线三", Samples = samples });

            Box.BoxSeries = new FluentChartBoxSeries
            {
                Name = "公差分布",
                ItemsSource = boxItems,
                LabelPath = "Label",
                MinimumPath = "Minimum",
                FirstQuartilePath = "Q1",
                MedianPath = "Median",
                ThirdQuartilePath = "Q3",
                MaximumPath = "Maximum",
                OutlierPath = "Outliers",
                ValuePath = "Samples"
            };
            Box.MeanMarker = true;
            Box.ShowLegend = false;
        }

        private void BuildPie()
        {
            string[] kinds = { "数码", "服饰", "食品", "家居", "其他" };
            double[] share = { 38, 26, 18, 12, 6 };
            Pie.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "品类占比",
                    ItemsSource = SeriesColumn(kinds, share),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };

            double[] rose = { 30, 44, 16, 25 };
            Donut.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "大区营收",
                    ItemsSource = SeriesColumn(new[] { "一区", "二区", "三区", "四区" }, rose),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };
            Donut.CenterValue = rose.Sum().ToString("0", CultureInfo.CurrentCulture);
        }

        private void BuildRadar()
        {
            string[] names = { "性能", "易用", "生态", "稳定", "成本", "安全" };
            double[] maxs = { 100, 100, 100, 100, 100, 120 };
            var indicators = new FluentRadarIndicatorCollection();
            for (int i = 0; i < names.Length; i++)
            {
                indicators.Add(new FluentRadarIndicator { Name = names[i], Minimum = 0, Maximum = maxs[i] });
            }

            Radar.Indicators = indicators;

            Radar.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries { Name = "方案A", ItemsSource = new List<double> { 82, 66, 90, 74, 55, 88 } },
                new FluentChartSeries { Name = "方案B", ItemsSource = new List<double> { 70, 88, 62, 92, 84, 60 } }
            };
            Radar.SharedScale = false;
            Radar.ShowMarker = true;
        }

        private void BuildGauge()
        {
            Gauge.ColorStops = new FluentGaugeStopCollection
            {
                new FluentGaugeStop { Offset = 0, Color = System.Windows.Media.Color.FromRgb(0x2B, 0x7B, 0xDD) },
                new FluentGaugeStop { Offset = 0.7, Color = System.Windows.Media.Color.FromRgb(0x8F, 0xC4, 0xEE) },
                new FluentGaugeStop { Offset = 1, Color = System.Windows.Media.Color.FromRgb(0xCA, 0x50, 0x10) }
            };
            Gauge.Indicators = new FluentGaugeIndicatorCollection
            {
                new FluentGaugeIndicator { Name = "负载", Value = 63.5, Minimum = 0, Maximum = 100 },
                new FluentGaugeIndicator { Name = "阈值", Value = 85, Minimum = 0, Maximum = 100, RadiusRatio = 0.72 }
            };
            Gauge.SplitCount = 5;
        }

        private void BuildHeat()
        {
            string[] rows = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            var rnd = new Random(5);
            var rowList = new List<string>(rows);
            var colList = new List<string>();
            for (int c = 0; c < 12; c++)
            {
                colList.Add((c * 2).ToString("00", CultureInfo.CurrentCulture) + ":00");
            }

            Heat.Rows = rowList;
            Heat.Columns = colList;

            var cells = new List<FluentChartHeatCell>();
            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < 12; c++)
                {
                    double baseValue = (r >= 5 ? 30 : 60) * (c >= 4 && c <= 9 ? 1.6 : 0.5);
                    cells.Add(new FluentChartHeatCell(
                        r,
                        c,
                        Math.Round(baseValue + rnd.NextDouble() * 40, 0)));
                }
            }

            Heat.Cells = cells;
            Heat.CellValueFormat = "0";
            Heat.ShowLegend = false;
        }

        private void BuildTree()
        {
            var root = new FluentChartHierarchyNode { Label = "集团" };
            string[][] branch =
            {
                new[] { "云业务", "IaaS", "PaaS", "SaaS" },
                new[] { "消费业务", "电商", "出行" },
                new[] { "金融业务", "支付", "理财" }
            };
            double[][] leafValues =
            {
                new double[] { 46, 32, 24 },
                new double[] { 58, 27 },
                new double[] { 35, 21 }
            };
            for (int b = 0; b < branch.Length; b++)
            {
                var top = new FluentChartHierarchyNode { Label = branch[b][0] };
                for (int l = 1; l < branch[b].Length; l++)
                {
                    top.Children.Add(new FluentChartHierarchyNode { Label = branch[b][l], Value = leafValues[b][l - 1] });
                }

                root.Children.Add(top);
            }

            // 云业务再加一层，演示深度着色与下钻面包屑
            var iaas = (FluentChartHierarchyNode)FindNode(root, "IaaS");
            if (iaas != null)
            {
                iaas.Children.Add(new FluentChartHierarchyNode { Label = "计算", Value = 22 });
                iaas.Children.Add(new FluentChartHierarchyNode { Label = "存储", Value = 14 });
                iaas.Children.Add(new FluentChartHierarchyNode { Label = "网络", Value = 10 });
            }

            Tree.Root = root;
            Sun.Root = CloneTree(root);
        }

        private static object FindNode(FluentChartHierarchyNode root, string label)
        {
            foreach (FluentChartHierarchyNode child in root.Children)
            {
                if (string.Equals(child.Label, label, StringComparison.Ordinal))
                {
                    return child;
                }

                object found = FindNode(child, label);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static FluentChartHierarchyNode CloneTree(FluentChartHierarchyNode node)
        {
            var copy = new FluentChartHierarchyNode { Label = node.Label, Value = node.Value };
            foreach (FluentChartHierarchyNode child in node.Children)
            {
                copy.Children.Add(CloneTree(child));
            }

            return copy;
        }

        private void BuildFlow()
        {
            Funnel.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "转化",
                    StackGroup = "漏斗",
                    ItemsSource = SeriesColumn(
                        new[] { "曝光", "点击", "加购", "下单", "支付" },
                        new double[] { 100000, 32000, 12500, 6400, 5100 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };

            Sankey.Nodes.Add(new FluentChartSankeyNode { Name = "自然搜索" });
            Sankey.Nodes.Add(new FluentChartSankeyNode { Name = "广告投放" });
            Sankey.Nodes.Add(new FluentChartSankeyNode { Name = "社媒" });
            Sankey.Nodes.Add(new FluentChartSankeyNode { Name = "落地页" });
            Sankey.Nodes.Add(new FluentChartSankeyNode { Name = "注册" });
            Sankey.Nodes.Add(new FluentChartSankeyNode { Name = "流失" });
            Sankey.Links.Add(new FluentChartSankeyLink { Source = "自然搜索", Target = "落地页", Value = 420 });
            Sankey.Links.Add(new FluentChartSankeyLink { Source = "广告投放", Target = "落地页", Value = 660 });
            Sankey.Links.Add(new FluentChartSankeyLink { Source = "社媒", Target = "落地页", Value = 180 });
            Sankey.Links.Add(new FluentChartSankeyLink { Source = "落地页", Target = "注册", Value = 700 });
            Sankey.Links.Add(new FluentChartSankeyLink { Source = "落地页", Target = "流失", Value = 560 });
        }

        private void BuildInteractions()
        {
            var hours = new List<string>();
            for (int i = 0; i < 24; i++)
            {
                hours.Add(i.ToString("00", CultureInfo.CurrentCulture) + ":00");
            }

            var rnd = new Random(2026);
            double[] inbound = hours.Select((h, i) => 40 + 18 * Math.Sin(i / 3.4) + rnd.NextDouble() * 14).ToArray();
            double[] outbound = hours.Select((h, i) => 30 + 14 * Math.Cos(i / 4.1) + rnd.NextDouble() * 12).ToArray();
            ZoomChart.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries { Name = "进站", ItemsSource = SeriesColumn(hours.ToArray(), inbound), ValuePath = "Value", LabelPath = "Label" },
                new FluentChartSeries { Name = "出站", ItemsSource = SeriesColumn(hours.ToArray(), outbound), ValuePath = "Value", LabelPath = "Label" }
            };

            // 演示 LegendItemClicked 否决：不许把最后一条可见序列关掉
            ZoomChart.LegendItemClicked += delegate(object sender, FluentChartLegendEventArgs e)
            {
                int visible = ZoomChart.Series.Count(item => item.Visible);
                if (!e.NextVisible && visible <= 1)
                {
                    e.Cancel = true;
                    ChartEchoLabel.Text = "已否决：至少保留一条可见序列";
                }
            };
        }

        private void OnZoomStartChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (ZoomChart == null)
            {
                return;
            }

            ZoomChart.ZoomStart = e.NewValue / 100.0;
        }

        private void OnZoomEndChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (ZoomChart == null)
            {
                return;
            }

            ZoomChart.ZoomEnd = e.NewValue / 100.0;
        }

        private void OnIsolateClick(object sender, System.Windows.RoutedEventArgs e)
        {
            ZoomChart.SetSeriesVisible(0, true);
            ZoomChart.SetSeriesVisible(1, false);
            ChartEchoLabel.Text = "仅显示「进站」——轴域已按单序列重算";
        }

        private void OnRestoreSeriesClick(object sender, System.Windows.RoutedEventArgs e)
        {
            ZoomChart.SetSeriesVisible(0, true);
            ZoomChart.SetSeriesVisible(1, true);
            ChartEchoLabel.Text = "序列已全部恢复";
        }

        private void OnExportPngClick(object sender, System.Windows.RoutedEventArgs e)
        {
            string path = Path.Combine(Path.GetTempPath(), "wpfui-chart-line.png");
            LineMain.SavePng(path, 900, 360);
            ChartEchoLabel.Text = "已导出：" + path;
        }
    }

    internal static class DemoRandomExtensions
    {
        /// <summary>Box–Muller 正态样本，图表演示数据用。</summary>
        public static double NextGaussian(this Random random, double mean, double stdDev)
        {
            double u1 = 1.0 - random.NextDouble();
            double u2 = 1.0 - random.NextDouble();
            double normal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
            return mean + stdDev * normal;
        }
    }
}
