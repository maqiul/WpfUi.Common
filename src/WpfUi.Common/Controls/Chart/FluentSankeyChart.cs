using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 桑基图：最长入路径分层（先环检测，有环抛 <see cref="InvalidOperationException" />，不静默截断），
    /// 链路带用三次贝塞尔（控制点在主轴中点），两端带宽各按所在层的比例尺折算——源端叠宽 = 源节点出量、
    /// 目端叠宽 = 目节点入量，进出守恒可被冒烟逐条核验。动画为链路带从源端向目标推进。
    /// </summary>
    [ToolboxItem(true)]
    [Description("桑基图。")]
    [DefaultProperty("Nodes")]
    public class FluentSankeyChart : FluentChart
    {
        private readonly List<SankeyNode> _nodes = new List<SankeyNode>();
        private readonly List<SankeyLink> _links = new List<SankeyLink>();
        private int _layerCount;
        private double _totalFlow;

        #region 依赖属性

        /// <summary>节点集合。</summary>
        [Category("Data")]
        public static readonly DependencyProperty NodesProperty = DependencyProperty.Register(
            "Nodes", typeof(FluentChartSankeyNodeCollection), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnNodesChanged));

#if NETFRAMEWORK
        [System.ComponentModel.Editor(typeof(WpfUi.Common.Design.FluentSankeyNodeCollectionEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public FluentChartSankeyNodeCollection Nodes
        {
            get { return EnsureNodes(); }
            set { SetValue(NodesProperty, value); }
        }

        private static void OnNodesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentSankeyChart)d;
            FluentChartSankeyNodeCollection old = e.OldValue as FluentChartSankeyNodeCollection;
            FluentChartSankeyNodeCollection now = e.NewValue as FluentChartSankeyNodeCollection;
            if (old != null)
            {
                old.Changed -= chart.OnCollectionChanged;
            }

            if (now != null)
            {
                now.Changed += chart.OnCollectionChanged;
            }

            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        /// <summary>链路集合；Source/Target 写节点名或序号，From/To 写节点对象（对象优先）。</summary>
        [Category("Data")]
        public static readonly DependencyProperty LinksProperty = DependencyProperty.Register(
            "Links", typeof(FluentChartSankeyLinkCollection), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnLinksChanged));

#if NETFRAMEWORK
        [System.ComponentModel.Editor(typeof(WpfUi.Common.Design.FluentSankeyLinkCollectionEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public FluentChartSankeyLinkCollection Links
        {
            get { return EnsureLinks(); }
            set { SetValue(LinksProperty, value); }
        }

        private static void OnLinksChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentSankeyChart)d;
            FluentChartSankeyLinkCollection old = e.OldValue as FluentChartSankeyLinkCollection;
            FluentChartSankeyLinkCollection now = e.NewValue as FluentChartSankeyLinkCollection;
            if (old != null)
            {
                old.Changed -= chart.OnCollectionChanged;
            }

            if (now != null)
            {
                now.Changed += chart.OnCollectionChanged;
            }

            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        private void OnCollectionChanged(object sender, EventArgs e)
        {
            InvalidateMeasure();
            InvalidateVisual();
        }

        /// <summary>节点沿主轴的厚度 DIP，夹 4..48。</summary>
        [Category("Fluent UI")]
        [DefaultValue(12.0)]
        public static readonly DependencyProperty NodeWidthProperty = DependencyProperty.Register(
            "NodeWidth", typeof(double), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNodeWidth));

        public double NodeWidth
        {
            get { return (double)GetValue(NodeWidthProperty); }
            set { SetValue(NodeWidthProperty, value); }
        }

        private static object CoerceNodeWidth(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 4, 48, 12);
        }

        /// <summary>同层节点间距 DIP，夹 0..48。</summary>
        [Category("Fluent UI")]
        [DefaultValue(8.0)]
        public static readonly DependencyProperty NodeGapProperty = DependencyProperty.Register(
            "NodeGap", typeof(double), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNodeGap));

        public double NodeGap
        {
            get { return (double)GetValue(NodeGapProperty); }
            set { SetValue(NodeGapProperty, value); }
        }

        private static object CoerceNodeGap(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 48, 8);
        }

        /// <summary>链路带不透明度 0..255，默认 110，交叉叠加不过曝。</summary>
        [Category("Fluent UI")]
        [DefaultValue((byte)110)]
        public static readonly DependencyProperty LinkOpacityProperty = DependencyProperty.Register(
            "LinkOpacity", typeof(byte), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata((byte)110, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public byte LinkOpacity
        {
            get { return (byte)GetValue(LinkOpacityProperty); }
            set { SetValue(LinkOpacityProperty, value); }
        }

        /// <summary>流向。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSankeyOrient.LeftToRight)]
        public static readonly DependencyProperty OrientProperty = DependencyProperty.Register(
            "Orient", typeof(FluentChartSankeyOrient), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata(FluentChartSankeyOrient.LeftToRight, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public FluentChartSankeyOrient Orient
        {
            get { return (FluentChartSankeyOrient)GetValue(OrientProperty); }
            set { SetValue(OrientProperty, value); }
        }

        /// <summary>同层节点排序口径。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSankeySort.Auto)]
        public static readonly DependencyProperty NodeSortProperty = DependencyProperty.Register(
            "NodeSort", typeof(FluentChartSankeySort), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata(FluentChartSankeySort.Auto, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public FluentChartSankeySort NodeSort
        {
            get { return (FluentChartSankeySort)GetValue(NodeSortProperty); }
            set { SetValue(NodeSortProperty, value); }
        }

        /// <summary>是否在节点旁标进出量。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowValuesProperty = DependencyProperty.Register(
            "ShowValues", typeof(bool), typeof(FluentSankeyChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public bool ShowValues
        {
            get { return (bool)GetValue(ShowValuesProperty); }
            set { SetValue(ShowValuesProperty, value); }
        }

        private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentSankeyChart)d;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        #endregion

        internal sealed class SankeyNode
        {
            public FluentChartSankeyNode Src;
            public string Name;
            public double Inflow;
            public double Outflow;
            public int Layer;
            public int Order;
            public double Main0;
            public double Main1;
            public double Cross0;
            public double Cross1;
            public Color ColorValue;

            public double Throughput
            {
                get { return Math.Max(Inflow, Outflow); }
            }
        }

        internal sealed class SankeyLink
        {
            public int From;
            public int To;
            public double Value;
            public double SourceCross0;
            public double SourceCross1;
            public double TargetCross0;
            public double TargetCross1;
            public Color ColorFrom;
            public Color ColorTo;
        }

        protected internal override bool HasOwnContent
        {
            get
            {
                FluentChartSankeyNodeCollection nodes = (FluentChartSankeyNodeCollection)GetValue(NodesProperty);
                if (nodes != null && nodes.Count > 0)
                {
                    return true;
                }

                FluentChartSankeyLinkCollection links = (FluentChartSankeyLinkCollection)GetValue(LinksProperty);
                return links != null && links.Count > 0;
            }
        }

        private FluentChartSankeyNodeCollection EnsureNodes()
        {
            FluentChartSankeyNodeCollection nodes = (FluentChartSankeyNodeCollection)GetValue(NodesProperty);
            if (nodes == null)
            {
                nodes = new FluentChartSankeyNodeCollection();
                SetValue(NodesProperty, nodes);
            }

            return nodes;
        }

        private FluentChartSankeyLinkCollection EnsureLinks()
        {
            FluentChartSankeyLinkCollection links = (FluentChartSankeyLinkCollection)GetValue(LinksProperty);
            if (links == null)
            {
                links = new FluentChartSankeyLinkCollection();
                SetValue(LinksProperty, links);
            }

            return links;
        }

        /// <summary>
        /// 解图：对接节点、剔除非法链路、环检测、最长路径分层。
        /// 链路引用了不存在的名字时按名字补建节点（与 ECharts 一致，避免静默丢流量）。
        /// </summary>
        internal void ResolveGraph()
        {
            _nodes.Clear();
            _links.Clear();
            _layerCount = 0;
            _totalFlow = 0;

            FluentChartSankeyNodeCollection nodeSrc = EnsureNodes();
            var byName = new Dictionary<string, SankeyNode>(StringComparer.Ordinal);
            for (int i = 0; i < nodeSrc.Count; i++)
            {
                AddNode(nodeSrc[i], i, byName);
            }

            if (_nodes.Count > FluentChartLimits.MaxSankeyNodes)
            {
                throw new InvalidOperationException("桑基图节点数超过上限 " + FluentChartLimits.MaxSankeyNodes + "。");
            }

            FluentChartSankeyLinkCollection linkSrc = EnsureLinks();
            if (linkSrc.Count > FluentChartLimits.MaxSankeyLinks)
            {
                throw new InvalidOperationException("桑基图链路数超过上限 " + FluentChartLimits.MaxSankeyLinks + "。");
            }

            for (int i = 0; i < linkSrc.Count; i++)
            {
                FluentChartSankeyLink src = linkSrc[i];
                if (src == null)
                {
                    continue;
                }

                double v = src.Value;
                if (!ChartScale.IsFinite(v) || v <= 0)
                {
                    continue;
                }

                SankeyNode from = ResolveEndpoint(src.From, src.Source, byName);
                SankeyNode to = ResolveEndpoint(src.To, src.Target, byName);
                if (from == null || to == null || ReferenceEquals(from, to))
                {
                    continue;
                }

                var link = new SankeyLink();
                link.From = IndexOf(from);
                link.To = IndexOf(to);
                link.Value = v;
                from.Outflow += v;
                to.Inflow += v;
                _links.Add(link);
            }

            if (_nodes.Count == 0)
            {
                return;
            }

            DetectCyclesAndLayer();

            for (int i = 0; i < _links.Count; i++)
            {
                if (_nodes[_links[i].From].Layer == 0)
                {
                    _totalFlow += _links[i].Value;
                }
            }
        }

        private int IndexOf(SankeyNode node)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (ReferenceEquals(_nodes[i], node))
                {
                    return i;
                }
            }

            return -1;
        }

        private void AddNode(FluentChartSankeyNode src, int order, Dictionary<string, SankeyNode> byName)
        {
            var node = new SankeyNode();
            node.Src = src;
            node.Name = src != null && !string.IsNullOrEmpty(src.Name) ? src.Name : UiText.Format("ChartSankeyNodeFallback", order + 1);
            node.Order = order;
            SolidColorBrush brush = src != null ? src.Fill as SolidColorBrush : null;
            node.ColorValue = brush != null ? brush.Color : ChartPalette.Series(order, IsDark);
            if (!byName.ContainsKey(node.Name))
            {
                byName[node.Name] = node;
            }

            _nodes.Add(node);
        }

        private SankeyNode ResolveEndpoint(FluentChartSankeyNode obj, string text, Dictionary<string, SankeyNode> byName)
        {
            if (obj != null)
            {
                for (int i = 0; i < _nodes.Count; i++)
                {
                    if (ReferenceEquals(_nodes[i].Src, obj))
                    {
                        return _nodes[i];
                    }
                }

                AddNode(obj, _nodes.Count, byName);
                return _nodes[_nodes.Count - 1];
            }

            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            SankeyNode named;
            if (byName.TryGetValue(text, out named))
            {
                return named;
            }

            int index;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out index)
                && index >= 0 && index < _nodes.Count)
            {
                return _nodes[index];
            }

            var created = new FluentChartSankeyNode { Name = text };
            AddNode(created, _nodes.Count, byName);
            return _nodes[_nodes.Count - 1];
        }

        /// <summary>DFS 三色环检测 + Kahn 拓扑序最长路径分层。有环直接抛。</summary>
        private void DetectCyclesAndLayer()
        {
            var outgoing = new List<int>[_nodes.Count];
            for (int i = 0; i < _nodes.Count; i++)
            {
                outgoing[i] = new List<int>();
            }

            for (int i = 0; i < _links.Count; i++)
            {
                outgoing[_links[i].From].Add(_links[i].To);
            }

            var color = new byte[_nodes.Count];
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (color[i] == 0)
                {
                    Visit(i, outgoing, color);
                }
            }

            List<int> order = TopoOrder(outgoing);
            var back = new List<int>[_nodes.Count];
            for (int i = 0; i < back.Length; i++)
            {
                back[i] = new List<int>();
            }

            for (int i = 0; i < _links.Count; i++)
            {
                back[_links[i].To].Add(_links[i].From);
            }

            var layer = new int[_nodes.Count];
            int max = 0;
            for (int i = 0; i < order.Count; i++)
            {
                int v = order[i];
                int best = 0;
                for (int j = 0; j < back[v].Count; j++)
                {
                    if (layer[back[v][j]] + 1 > best)
                    {
                        best = layer[back[v][j]] + 1;
                    }
                }

                layer[v] = best;
                if (best > max)
                {
                    max = best;
                }
            }

            for (int i = 0; i < _nodes.Count; i++)
            {
                _nodes[i].Layer = layer[i];
            }

            _layerCount = max + 1;
        }

        private void Visit(int v, List<int>[] outgoing, byte[] color)
        {
            color[v] = 1;
            foreach (int w in outgoing[v])
            {
                if (color[w] == 1)
                {
                    throw new InvalidOperationException("桑基图存在环（节点 " + _nodes[v].Name + " → " + _nodes[w].Name + "），无法分层。");
                }

                if (color[w] == 0)
                {
                    Visit(w, outgoing, color);
                }
            }

            color[v] = 2;
        }

        /// <summary>Kahn 拓扑序；图此时已确认无环。</summary>
        private static List<int> TopoOrder(List<int>[] outgoing)
        {
            var indeg = new int[outgoing.Length];
            for (int v = 0; v < outgoing.Length; v++)
            {
                for (int i = 0; i < outgoing[v].Count; i++)
                {
                    indeg[outgoing[v][i]]++;
                }
            }

            var queue = new List<int>();
            for (int v = 0; v < indeg.Length; v++)
            {
                if (indeg[v] == 0)
                {
                    queue.Add(v);
                }
            }

            var order = new List<int>(outgoing.Length);
            int head = 0;
            while (head < queue.Count)
            {
                int v = queue[head++];
                order.Add(v);
                for (int i = 0; i < outgoing[v].Count; i++)
                {
                    int w = outgoing[v][i];
                    indeg[w]--;
                    if (indeg[w] == 0)
                    {
                        queue.Add(w);
                    }
                }
            }

            return order;
        }

        /// <summary>分层几何：主轴按层定位，交叉轴按层流量比例铺带，再给每条链路在节点两侧排叠带。</summary>
        private void Layout(Rect plot, double progress)
        {
            bool horizontal = Orient == FluentChartSankeyOrient.LeftToRight;
            double mainLen = horizontal ? plot.Width : plot.Height;
            double crossLen = horizontal ? plot.Height : plot.Width;
            double node = NodeWidth;
            double gap = Math.Min(NodeGap, crossLen / Math.Max(1, _nodes.Count) / 2);
            double mainBase = horizontal ? plot.Left : plot.Top;
            double crossBase = horizontal ? plot.Top : plot.Left;

            int layers = Math.Max(1, _layerCount);
            double layerStep = layers > 1 ? (mainLen - node) / (layers - 1) : 0;

            for (int k = 0; k < layers; k++)
            {
                var band = new List<SankeyNode>();
                for (int i = 0; i < _nodes.Count; i++)
                {
                    if (_nodes[i].Layer == k)
                    {
                        band.Add(_nodes[i]);
                    }
                }

                if (band.Count == 0)
                {
                    continue;
                }

                if (NodeSort == FluentChartSankeySort.Auto)
                {
                    band.Sort(delegate (SankeyNode a, SankeyNode b)
                    {
                        int c = b.Throughput.CompareTo(a.Throughput);
                        return c != 0 ? c : a.Order.CompareTo(b.Order);
                    });
                }
                else if (NodeSort == FluentChartSankeySort.Value)
                {
                    band.Sort(delegate (SankeyNode a, SankeyNode b)
                    {
                        int c = a.Throughput.CompareTo(b.Throughput);
                        return c != 0 ? c : a.Order.CompareTo(b.Order);
                    });
                }

                double total = 0;
                for (int i = 0; i < band.Count; i++)
                {
                    total += band[i].Throughput;
                }

                double span = Math.Max(4, crossLen - gap * (band.Count - 1));
                double scale = total > 0 ? span / total : 0;
                double cursor = crossBase;
                for (int i = 0; i < band.Count; i++)
                {
                    SankeyNode nd = band[i];
                    nd.Main0 = mainBase + k * layerStep;
                    nd.Main1 = nd.Main0 + node;
                    double h = Math.Max(1, nd.Throughput * scale) * Math.Max(0.02, progress);
                    nd.Cross0 = cursor;
                    nd.Cross1 = cursor + h;
                    cursor += h + gap;
                }
            }

            for (int i = 0; i < _nodes.Count; i++)
            {
                var outs = new List<SankeyLink>();
                var ins = new List<SankeyLink>();
                for (int j = 0; j < _links.Count; j++)
                {
                    if (_links[j].From == i)
                    {
                        outs.Add(_links[j]);
                    }

                    if (_links[j].To == i)
                    {
                        ins.Add(_links[j]);
                    }
                }

                outs.Sort(delegate (SankeyLink a, SankeyLink b)
                {
                    return _nodes[a.To].Cross0.CompareTo(_nodes[b.To].Cross0);
                });
                ins.Sort(delegate (SankeyLink a, SankeyLink b)
                {
                    return _nodes[a.From].Cross0.CompareTo(_nodes[b.From].Cross0);
                });

                SankeyNode nd = _nodes[i];
                double stackScale = nd.Throughput > 0 ? (nd.Cross1 - nd.Cross0) / nd.Throughput : 0;
                double cursor = nd.Cross0;
                for (int j = 0; j < outs.Count; j++)
                {
                    double w = outs[j].Value * stackScale;
                    outs[j].SourceCross0 = cursor;
                    outs[j].SourceCross1 = cursor + w;
                    cursor += w;
                }

                cursor = nd.Cross0;
                for (int j = 0; j < ins.Count; j++)
                {
                    double w = ins[j].Value * stackScale;
                    ins[j].TargetCross0 = cursor;
                    ins[j].TargetCross1 = cursor + w;
                    cursor += w;
                }
            }
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            ResolveGraph();
            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            if (_nodes.Count == 0)
            {
                return;
            }

            Layout(frame.Plot, progress);
            bool horizontal = Orient == FluentChartSankeyOrient.LeftToRight;

            for (int i = 0; i < _links.Count; i++)
            {
                SankeyLink link = _links[i];
                link.ColorFrom = _nodes[link.From].ColorValue;
                link.ColorTo = _nodes[link.To].ColorValue;
                double x0 = _nodes[link.From].Main1;
                double x1 = _nodes[link.To].Main0;
                Geometry geo = Ribbon(horizontal, x0, x1,
                    link.SourceCross0, link.SourceCross1,
                    link.TargetCross0, link.TargetCross1, progress);
                if (geo == null)
                {
                    continue;
                }

                byte alpha = LinkOpacity;
                if (HoverHit.LinkIndex == i)
                {
                    alpha = (byte)Math.Min(255, alpha + 70);
                }

                var brush = new LinearGradientBrush(
                    ChartPalette.WithAlpha(link.ColorFrom, alpha),
                    ChartPalette.WithAlpha(link.ColorTo, alpha), 0);
                if (horizontal)
                {
                    brush.StartPoint = new Point(0, 0);
                    brush.EndPoint = new Point(1, 0);
                }
                else
                {
                    brush.StartPoint = new Point(0, 0);
                    brush.EndPoint = new Point(0, 1);
                }

                drawingContext.DrawGeometry(brush, null, geo);
            }

            ChartHit hover = HoverHit;
            for (int i = 0; i < _nodes.Count; i++)
            {
                SankeyNode nd = _nodes[i];
                double rx = horizontal ? nd.Main0 : nd.Cross0;
                double ry = horizontal ? nd.Cross0 : nd.Main0;
                double rw = horizontal ? nd.Main1 - nd.Main0 : nd.Cross1 - nd.Cross0;
                double rh = horizontal ? nd.Cross1 - nd.Cross0 : nd.Main1 - nd.Main0;
                var rect = new Rect(rx, ry, rw, rh);
                Color fill = hover.ItemIndex == i ? ChartPalette.WithAlpha(nd.ColorValue, 255) : nd.ColorValue;
                drawingContext.DrawRectangle(ChartDrawing.Brush(fill),
                    ChartDrawing.Pen(palette.DividerStrokeDefault, 0.6, FluentChartDash.Solid), rect);

                string label = nd.Src != null && !string.IsNullOrEmpty(nd.Src.Label) ? nd.Src.Label : nd.Name;
                bool lastLayer = nd.Layer == _layerCount - 1;
                double lx;
                double ly;
                double vOffset = 13;
                if (horizontal)
                {
                    double lw = TextWidth(label);
                    lx = lastLayer ? rect.Left - 4 - lw : rect.Right + 4;
                    ly = rect.Top + rect.Height / 2 - (ShowValues ? vOffset : 6);
                }
                else
                {
                    lx = rect.Left + rect.Width / 2 - TextWidth(label) / 2;
                    ly = lastLayer ? rect.Top - 14 - (ShowValues ? 12 : 0) : rect.Bottom + 2;
                }

                drawingContext.DrawText(ChartDrawing.Text(this, label, FluentTypography.CaptionSize, FontWeights.Normal,
                    palette.TextFillPrimary, 9999), new Point(lx, ly));

                if (ShowValues)
                {
                    var ci = CultureInfo.CurrentCulture;
                    string io = UiText.Format("ChartSankeyIn", nd.Inflow.ToString("0.##", ci)) + " / "
                        + UiText.Format("ChartSankeyOut", nd.Outflow.ToString("0.##", ci));
                    double vx;
                    if (horizontal)
                    {
                        double lw = TextWidth(io);
                        vx = lastLayer ? rect.Left - 4 - lw : rect.Right + 4;
                    }
                    else
                    {
                        vx = rect.Left + rect.Width / 2 - TextWidth(io) / 2;
                    }

                    drawingContext.DrawText(ChartDrawing.Text(this, io, FluentTypography.CaptionSize, FontWeights.Normal,
                        palette.TextFillSecondary, 9999), new Point(vx, ly + vOffset));
                }
            }
        }

        private double TextWidth(string text)
        {
            return ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal, Colors.Black, 9999).Width;
        }

        /// <summary>
        /// 链路带几何（主轴 / 交叉轴坐标，渲染前按 <see cref="Orient" /> 交换）：
        /// 上下两条三次曲线共用同一组主轴控制点 (x0, xm, xm, x1)，用 de Casteljau 取 [0, t] 段实现「从源端推进」。
        /// </summary>
        internal static Geometry Ribbon(bool horizontal, double x0, double x1, double s0a, double s0b, double s1a, double s1b, double progress)
        {
            double len = x1 - x0;
            if (len < 0.5 || progress <= 0.005)
            {
                return null;
            }

            double t = ChartMath.Bound(progress, 0.02, 1, 1);
            double xm = (x0 + x1) / 2;

            // 上下边界共用同一条主轴 x 曲线（P1=P2=xm），de Casteljau 取 [0, t] 段
            double a1 = Bez(x0, xm, xm, x1, t);
            double c1x = Lerp(x0, xm, t);
            double c2x = Lerp(c1x, xm, t);

            double aTop = Bez(s0a, s0a, s1a, s1a, t);
            double c1Top = s0a;
            double c2Top = Lerp(Lerp(s0a, s0a, t), Lerp(s0a, s1a, t), t);

            double aBot = Bez(s0b, s0b, s1b, s1b, t);
            double c1Bot = s0b;
            double c2Bot = Lerp(Lerp(s0b, s0b, t), Lerp(s0b, s1b, t), t);

            var fig = new PathFigure { IsClosed = true };
            fig.StartPoint = Map(horizontal, x0, s0a);
            fig.Segments.Add(new BezierSegment(Map(horizontal, c1x, c1Top), Map(horizontal, c2x, c2Top), Map(horizontal, a1, aTop), true));
            fig.Segments.Add(new LineSegment(Map(horizontal, a1, aBot), true));
            fig.Segments.Add(new BezierSegment(Map(horizontal, c2x, c2Bot), Map(horizontal, c1x, c1Bot), Map(horizontal, x0, s0b), true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return geo;
        }

        private static Point Map(bool horizontal, double main, double cross)
        {
            return horizontal ? new Point(main, cross) : new Point(cross, main);
        }

        private static double Lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }

        private static double Bez(double a, double b, double c, double d, double t)
        {
            double mt = 1 - t;
            return mt * mt * mt * a + 3 * mt * mt * t * b + 3 * mt * t * t * c + t * t * t * d;
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            bool horizontal = Orient == FluentChartSankeyOrient.LeftToRight;
            double main = horizontal ? dip.X : dip.Y;
            double cross = horizontal ? dip.Y : dip.X;
            for (int i = 0; i < _nodes.Count; i++)
            {
                SankeyNode nd = _nodes[i];
                if (main >= nd.Main0 && main <= nd.Main1 && cross >= nd.Cross0 && cross <= nd.Cross1)
                {
                    var hit = ChartHit.None;
                    hit.ItemIndex = i;
                    return hit;
                }
            }

            for (int i = 0; i < _links.Count; i++)
            {
                SankeyLink link = _links[i];
                double x0 = _nodes[link.From].Main1;
                double x1 = _nodes[link.To].Main0;
                if (main <= x0 || main >= x1)
                {
                    continue;
                }

                double t = SolveT(x0, x1, main);
                double top = Bez(link.SourceCross0, link.SourceCross0, link.TargetCross0, link.TargetCross0, t);
                double bottom = Bez(link.SourceCross1, link.SourceCross1, link.TargetCross1, link.TargetCross1, t);
                if (cross >= top - 0.5 && cross <= bottom + 0.5)
                {
                    var hit = ChartHit.None;
                    hit.LinkIndex = i;
                    return hit;
                }
            }

            return ChartHit.None;
        }

        private static double SolveT(double x0, double x1, double x)
        {
            double xm = (x0 + x1) / 2;
            double lo = 0;
            double hi = 1;
            for (int i = 0; i < 24; i++)
            {
                double mid = (lo + hi) / 2;
                if (Bez(x0, xm, xm, x1, mid) < x)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }

            return (lo + hi) / 2;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            var rows = new List<ChartTipRow>();
            var ci = CultureInfo.CurrentCulture;
            if (hit.ItemIndex >= 0 && hit.ItemIndex < _nodes.Count)
            {
                SankeyNode nd = _nodes[hit.ItemIndex];
                rows.Add(new ChartTipRow(nd.Name, ChartDrawing.Brush(nd.ColorValue)));
                rows.Add(new ChartTipRow(UiText.Format("ChartSankeyIn", nd.Inflow.ToString("0.##", ci))
                    + " / " + UiText.Format("ChartSankeyOut", nd.Outflow.ToString("0.##", ci))));
                return rows;
            }

            if (hit.LinkIndex >= 0 && hit.LinkIndex < _links.Count)
            {
                SankeyLink link = _links[hit.LinkIndex];
                SankeyNode from = _nodes[link.From];
                SankeyNode to = _nodes[link.To];
                string pct = (from.Outflow > 0 ? link.Value / from.Outflow * 100 : 0).ToString("0.#", ci) + "%";
                rows.Add(new ChartTipRow(from.Name + " → " + to.Name + " = "
                    + ChartFormat.Value(link.Value, AxisTickLabelFormat)
                    + " (" + UiText.Format("ChartOfSource", pct) + ")", ChartDrawing.Brush(link.ColorFrom)));
                return rows;
            }

            return null;
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return _nodes.Count - 1;
        }

        public override string GetAccessibleSummary()
        {
            if (_nodes.Count == 0)
            {
                return UiText.Get("ChartEmpty");
            }

            return UiText.Format("ChartSankeySummary", _nodes.Count, _links.Count,
                ChartFormat.Value(_totalFlow, AxisTickLabelFormat));
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                var ci = CultureInfo.InvariantCulture;
                return base.DebugLayoutInfo + " sankey=" + _layerCount.ToString(ci) + "L/"
                    + _nodes.Count.ToString(ci) + "N/" + _links.Count.ToString(ci) + " " + Orient;
            }
        }
    }
}
