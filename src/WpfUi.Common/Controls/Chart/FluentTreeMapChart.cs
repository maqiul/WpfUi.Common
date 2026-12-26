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
    /// 树图：Squarify 贪心铺块，面积比 = 值比。输入顺序固定（值降序 → 名称 → 原索引），
    /// 结果与数据给的顺序无关（确定性口径，冒烟有断言）。
    /// </summary>
    [ToolboxItem(true)]
    [Description("树图。")]
    [DefaultProperty("Root")]
    public class FluentTreeMapChart : FluentChart
    {
        private readonly List<Tile> _tiles = new List<Tile>();
        private double _leafMax;

        #region 依赖属性

        /// <summary>层级树根节点。</summary>
        [Category("Data")]
        public static readonly DependencyProperty RootProperty = DependencyProperty.Register(
            "Root", typeof(FluentChartHierarchyNode), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnRootChanged));

        public FluentChartHierarchyNode Root
        {
            get { return (FluentChartHierarchyNode)GetValue(RootProperty); }
            set { SetValue(RootProperty, value); }
        }

        private static void OnRootChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentTreeMapChart)d;
            FluentChartHierarchyNode old = e.OldValue as FluentChartHierarchyNode;
            FluentChartHierarchyNode now = e.NewValue as FluentChartHierarchyNode;
            if (old != null)
            {
                chart.Unhook(old);
            }

            if (now != null)
            {
                chart.Hook(now);
            }

            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        private void Hook(FluentChartHierarchyNode node)
        {
            node.Changed += OnNodeChanged;
            foreach (FluentChartHierarchyNode child in node.Children)
            {
                Hook(child);
            }
        }

        private void Unhook(FluentChartHierarchyNode node)
        {
            node.Changed -= OnNodeChanged;
            foreach (FluentChartHierarchyNode child in node.Children)
            {
                Unhook(child);
            }
        }

        private void OnNodeChanged(object sender, EventArgs e)
        {
            InvalidateMeasure();
            InvalidateVisual();
        }

        /// <summary>块间距 DIP，夹 0..16。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2.0)]
        public static readonly DependencyProperty NodeGapProperty = DependencyProperty.Register(
            "NodeGap", typeof(double), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceGap));

        public double NodeGap
        {
            get { return (double)GetValue(NodeGapProperty); }
            set { SetValue(NodeGapProperty, value); }
        }

        private static object CoerceGap(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 16, 2);
        }

        /// <summary>块圆角 DIP。</summary>
        [Category("Fluent UI")]
        [DefaultValue(3.0)]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius", typeof(double), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceRadius));

        public double CornerRadius
        {
            get { return (double)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private static object CoerceRadius(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 24, 3);
        }

        /// <summary>铺到第几层，更深层并入父色，夹 1..4。</summary>
        [Category("Fluent UI")]
        [DefaultValue(2)]
        public static readonly DependencyProperty DepthProperty = DependencyProperty.Register(
            "Depth", typeof(int), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(2, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceDepth));

        public int Depth
        {
            get { return (int)GetValue(DepthProperty); }
            set { SetValue(DepthProperty, value); }
        }

        private static object CoerceDepth(DependencyObject d, object baseValue)
        {
            int v = (int)baseValue;
            if (v < 1)
            {
                return 1;
            }

            return v > 4 ? 4 : v;
        }

        /// <summary>叶子按值取色的色带。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartRamp.SequentialLight)]
        public static readonly DependencyProperty ColorRampProperty = DependencyProperty.Register(
            "ColorRamp", typeof(FluentChartRamp), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(FluentChartRamp.SequentialLight, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartRamp ColorRamp
        {
            get { return (FluentChartRamp)GetValue(ColorRampProperty); }
            set { SetValue(ColorRampProperty, value); }
        }

        /// <summary><see cref="FluentChartRamp.Custom" /> 停靠点。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CustomRampProperty = DependencyProperty.Register(
            "CustomRamp", typeof(Color[]), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Color[] CustomRamp
        {
            get { return (Color[])GetValue(CustomRampProperty); }
            set { SetValue(CustomRampProperty, value); }
        }

        /// <summary>叶子按值上色、父层同色相压暗。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty LeafTintProperty = DependencyProperty.Register(
            "LeafTint", typeof(bool), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool LeafTint
        {
            get { return (bool)GetValue(LeafTintProperty); }
            set { SetValue(LeafTintProperty, value); }
        }

        /// <summary>标签位置。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartTreeLabelMode.Auto)]
        public static readonly DependencyProperty LabelModeProperty = DependencyProperty.Register(
            "LabelMode", typeof(FluentChartTreeLabelMode), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(FluentChartTreeLabelMode.Auto, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartTreeLabelMode LabelMode
        {
            get { return (FluentChartTreeLabelMode)GetValue(LabelModeProperty); }
            set { SetValue(LabelModeProperty, value); }
        }

        /// <summary>&gt; 0 时顶部显示悬停 / 选中节点的路径面包屑（一期只读）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.0)]
        public static readonly DependencyProperty BreadcrumbHeightProperty = DependencyProperty.Register(
            "BreadcrumbHeight", typeof(double), typeof(FluentTreeMapChart),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnBreadcrumbChanged));

        public double BreadcrumbHeight
        {
            get { return (double)GetValue(BreadcrumbHeightProperty); }
            set { SetValue(BreadcrumbHeightProperty, value); }
        }

        private static void OnBreadcrumbChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentTreeMapChart)d;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        #endregion

        internal struct Tile
        {
            public Rect Bounds;
            public FluentChartHierarchyNode Node;
            public double Value;
            public int Depth;
            public bool HasChildren;
        }

        /// <summary>根节点存在即有内容（无 <c>Series</c> 也要画块）。</summary>
        protected internal override bool HasOwnContent
        {
            get { return Root != null && Root.Children.Count > 0; }
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return _tiles.Count - 1;
        }

        /// <summary>节点参与铺面积的值：显式值优先，否则取子孙之和。</summary>
        internal static double NodeValue(FluentChartHierarchyNode node)
        {
            if (node == null)
            {
                return 0;
            }

            if (node.Children.Count == 0)
            {
                return ChartScale.IsFinite(node.Value) && node.Value > 0 ? node.Value : 0;
            }

            if (ChartScale.IsFinite(node.Value) && node.Value > 0)
            {
                return node.Value;
            }

            double sum = 0;
            foreach (FluentChartHierarchyNode child in node.Children)
            {
                sum += NodeValue(child);
            }

            return sum;
        }

        /// <summary>铺一层块：返回子节点（按确定性顺序）在 <paramref name="rect" /> 内的矩形。</summary>
        private void Squarify(Rect rect, IList<FluentChartHierarchyNode> nodes, int depth)
        {
            var items = new List<FluentChartHierarchyNode>(nodes);
            var order = new int[items.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            Array.Sort(order, delegate (int a, int b)
            {
                int byValue = NodeValue(items[b]).CompareTo(NodeValue(items[a]));
                if (byValue != 0)
                {
                    return byValue;
                }

                int byLabel = string.CompareOrdinal(items[a].Label ?? string.Empty, items[b].Label ?? string.Empty);
                return byLabel != 0 ? byLabel : a.CompareTo(b);
            });

            var sorted = new List<FluentChartHierarchyNode>(items.Count);
            for (int i = 0; i < order.Length; i++)
            {
                sorted.Add(items[order[i]]);
            }

            items = sorted;

            double total = 0;
            var positive = new List<FluentChartHierarchyNode>();
            for (int i = 0; i < items.Count; i++)
            {
                double value = NodeValue(items[i]);
                if (value > 0)
                {
                    positive.Add(items[i]);
                    total += value;
                }
            }

            items = positive;

            if (total <= 0 || rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            double scale = rect.Width * rect.Height / total;
            int index = 0;
            Rect free = rect;
            double gap = Math.Min(NodeGap, Math.Min(free.Width, free.Height) / 8);
            while (index < items.Count)
            {
                bool horizontal = free.Width >= free.Height;
                double side = horizontal ? free.Height : free.Width;
                var row = new List<double>();
                double rowSum = 0;
                double worst = double.MaxValue;
                while (index < items.Count)
                {
                    double area = NodeValue(items[index]) * scale;
                    if (area <= 0)
                    {
                        index++;
                        continue;
                    }

                    double candidate = WorstAspect(row, area, side);
                    if (row.Count > 0 && candidate > worst)
                    {
                        break;
                    }

                    row.Add(area);
                    rowSum += area;
                    worst = candidate;
                    index++;
                }

                if (row.Count == 0)
                {
                    break;
                }

                double band = rowSum / side;
                double cursor = horizontal ? free.Top : free.Left;
                int nodeIndex = index - row.Count;
                for (int i = 0; i < row.Count; i++)
                {
                    double length = row[i] / band;
                    var bounds = horizontal
                        ? new Rect(free.Left + gap / 2, cursor + gap / 2, Math.Max(0, band - gap), Math.Max(0, length - gap))
                        : new Rect(cursor + gap / 2, free.Top + gap / 2, Math.Max(0, length - gap), Math.Max(0, band - gap));
                    cursor += length;
                    FluentChartHierarchyNode node = items[nodeIndex + i];
                    var tile = new Tile();
                    tile.Bounds = bounds;
                    tile.Node = node;
                    tile.Value = NodeValue(node);
                    tile.Depth = depth;
                    tile.HasChildren = node.Children.Count > 0;
                    _tiles.Add(tile);
                    if (depth < Depth && node.Children.Count > 0)
                    {
                        Squarify(bounds, node.Children, depth + 1);
                    }
                }

                if (horizontal)
                {
                    free = new Rect(free.Left + band, free.Top, Math.Max(0, free.Width - band), free.Height);
                }
                else
                {
                    free = new Rect(free.Left, free.Top + band, free.Width, Math.Max(0, free.Height - band));
                }
            }
        }

        /// <summary>把候选面积并入本行后的最差宽高比（越小越好）。</summary>
        private static double WorstAspect(List<double> row, double candidate, double side)
        {
            double sum = candidate;
            double min = candidate;
            double max = candidate;
            for (int i = 0; i < row.Count; i++)
            {
                sum += row[i];
                if (row[i] < min)
                {
                    min = row[i];
                }

                if (row[i] > max)
                {
                    max = row[i];
                }
            }

            if (side <= 0 || sum <= 0 || min <= 0)
            {
                return double.MaxValue;
            }

            double band = sum / side;
            double bandSquare = band * band;
            return Math.Max(max / bandSquare, bandSquare / min);
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            _tiles.Clear();
            FluentChartHierarchyNode root = Root;
            if (root == null)
            {
                return;
            }

            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            Rect plot = frame.Plot;
            Squarify(plot, root.Children, 1);
            if (_tiles.Count == 0)
            {
                return;
            }

            _leafMax = 0;
            for (int i = 0; i < _tiles.Count; i++)
            {
                if (!_tiles[i].HasChildren && _tiles[i].Value > _leafMax)
                {
                    _leafMax = _tiles[i].Value;
                }
            }

            if (_leafMax <= 0)
            {
                _leafMax = 1;
            }

            ChartHit hover = HoverHit;
            int selected = SelectedPoint;
            var center = new Point(plot.Left + plot.Width / 2, plot.Top + plot.Height / 2);
            double shrink = Math.Sqrt(progress);
            for (int i = 0; i < _tiles.Count; i++)
            {
                Tile tile = _tiles[i];
                Rect bounds = tile.Bounds;
                if (shrink < 0.999)
                {
                    double w = bounds.Width * shrink;
                    double h = bounds.Height * shrink;
                    bounds = new Rect(center.X + (bounds.Left - center.X) * shrink,
                        center.Y + (bounds.Top - center.Y) * shrink, w, h);
                }

                Color fill = TileColor(tile, palette);
                bool active = hover.ItemIndex == i || selected == i;
                var geo = new RectangleGeometry(bounds, Math.Min(CornerRadius, Math.Min(bounds.Width, bounds.Height) / 2),
                    Math.Min(CornerRadius, Math.Min(bounds.Width, bounds.Height) / 2));
                drawingContext.DrawGeometry(ChartDrawing.Brush(ChartPalette.WithAlpha(fill, active ? (byte)255 : (byte)235)),
                    active ? ChartDrawing.Pen(palette.TextFillPrimary, 1.5, FluentChartDash.Solid) : null, geo);
                DrawTileLabel(drawingContext, palette, tile, bounds, fill);
            }

            if (BreadcrumbHeight > 0)
            {
                DrawBreadcrumb(drawingContext, palette, frame, hover, selected);
            }
        }

        private Color TileColor(Tile tile, FluentPalette palette)
        {
            if (tile.Node != null && tile.Node.Fill is SolidColorBrush)
            {
                return ((SolidColorBrush)tile.Node.Fill).Color;
            }

            double t = _leafMax > 0 ? tile.Value / _leafMax : 0;
            Color baseColor = ChartPalette.Ramp(ColorRamp, CustomRamp, t);
            if (tile.HasChildren && LeafTint)
            {
                // 父层同色相压暗：与主题底色混合，深浅两套都能看出层级
                return ChartPalette.Blend(baseColor, IsDark ? palette.CardBackgroundFillDefault : Color.FromRgb(0, 0, 0), 0.35);
            }

            return baseColor;
        }

        private void DrawTileLabel(DrawingContext dc, FluentPalette palette, Tile tile, Rect bounds, Color fill)
        {
            FluentChartTreeLabelMode mode = LabelMode;
            if (mode == FluentChartTreeLabelMode.None || tile.Node == null)
            {
                return;
            }

            string text = string.IsNullOrEmpty(tile.Node.Label)
                ? UiText.Format("ChartSeriesFallback", _tiles.IndexOf(tile) + 1)
                : tile.Node.Label;
            bool fits = bounds.Width >= 48 && bounds.Height >= 24;
            if (mode == FluentChartTreeLabelMode.Auto && !fits)
            {
                return;
            }

            // Auto 放得下走「块内」，只有显式 Outside 才挂块上方——否则标签会压到上一块
            if (mode == FluentChartTreeLabelMode.Outside)
            {
                var ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal,
                    palette.TextFillSecondary, 160, TextAlignment.Left);
                dc.DrawText(ft, new Point(bounds.Left, Math.Max(0, bounds.Top - ft.Height - 1)));
                return;
            }

            FormattedText inside = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal,
                FluentHeatmapChart.CellTextColor(fill, palette), Math.Max(0, bounds.Width - 8), TextAlignment.Left);
            dc.DrawText(inside, new Point(bounds.Left + 4, bounds.Top + Math.Max(2, bounds.Height / 2 - inside.Height / 2)));
        }

        private void DrawBreadcrumb(DrawingContext dc, FluentPalette palette, ChartFrame frame, ChartHit hover, int selected)
        {
            int index = hover.ItemIndex >= 0 ? hover.ItemIndex : selected;
            if (index < 0 || index >= _tiles.Count)
            {
                return;
            }

            string path = NodePath(_tiles[index].Node);
            double top = frame.Bounds.Top + 2;
            FormattedText ft = ChartDrawing.Text(this, path, FluentTypography.CaptionSize, FontWeights.Normal,
                palette.TextFillSecondary, Math.Max(40, frame.Bounds.Width - 16), TextAlignment.Left);
            dc.DrawText(ft, new Point(frame.Bounds.Left + 8, top + Math.Max(0, (BreadcrumbHeight - ft.Height) / 2)));
        }

        internal static string NodePath(FluentChartHierarchyNode node)
        {
            var parts = new List<string>();
            FluentChartHierarchyNode walk = node;
            while (walk != null)
            {
                parts.Insert(0, string.IsNullOrEmpty(walk.Label) ? "-" : walk.Label);
                walk = walk.Parent;
            }

            return string.Join(" / ", parts.ToArray());
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            int best = -1;
            int bestDepth = int.MaxValue;
            for (int i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i].Bounds.Contains(dip) && _tiles[i].Depth < bestDepth)
                {
                    // 同一点可能同时落在父块与子块里，取最浅层的父块作为该点目标
                    best = i;
                    bestDepth = _tiles[i].Depth;
                }
            }

            if (best < 0)
            {
                return ChartHit.None;
            }

            var hit = ChartHit.None;
            hit.ItemIndex = best;
            return hit;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            if (hit.ItemIndex < 0 || hit.ItemIndex >= _tiles.Count)
            {
                return null;
            }

            Tile tile = _tiles[hit.ItemIndex];
            var rows = new List<ChartTipRow>();
            rows.Add(new ChartTipRow(NodePath(tile.Node)));
            rows.Add(new ChartTipRow(ChartFormat.Value(tile.Value, AxisTickLabelFormat),
                ChartDrawing.Brush(TileColor(tile, ApplicationThemeManager.Palette))));
            return rows;
        }

        public override string GetAccessibleSummary()
        {
            if (!HasOwnContent)
            {
                return UiText.Get("ChartEmpty");
            }

            int leaves = 0;
            double total = 0;
            for (int i = 0; i < _tiles.Count; i++)
            {
                if (!_tiles[i].HasChildren)
                {
                    leaves++;
                }

                if (_tiles[i].Depth == 1)
                {
                    total += _tiles[i].Value;
                }
            }

            var ci = CultureInfo.InvariantCulture;
            return leaves.ToString(ci) + " " + UiText.Get("ChartTotal") + " " + ChartFormat.Value(total, AxisTickLabelFormat)
                + " / depth " + Depth.ToString(ci);
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                var ci = CultureInfo.InvariantCulture;
                return base.DebugLayoutInfo + " tiles=" + _tiles.Count.ToString(ci) + " depth=" + Depth.ToString(ci)
                    + " gap=" + NodeGap.ToString("0.#", ci);
            }
        }
    }
}
