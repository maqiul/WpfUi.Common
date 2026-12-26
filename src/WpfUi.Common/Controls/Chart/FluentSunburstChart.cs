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
    /// 旭日图：根节点的子层起圈，父扇角 = 子扇角之和（<see cref="FluentChartSunburstAngleRule.ByValue" /> 口径，
    /// <see cref="FluentChartSunburstAngleRule.EqualSlices" /> 下同层等分但仍守恒）。
    /// 动画是总扫角 × t，任一时刻守恒式都成立。
    /// </summary>
    [ToolboxItem(true)]
    [Description("旭日图。")]
    [DefaultProperty("Root")]
    public class FluentSunburstChart : FluentChart
    {
        private readonly List<SunSector> _sectors = new List<SunSector>();
        private Point _center;
        private double _outerRadius;
        private double _innerRadius;
        private double _ringWidth;
        private int _ringCount;

        #region 依赖属性

        /// <summary>层级树根节点（根本身不落扇区，第一环是根的子节点）。</summary>
        [Category("Data")]
        public static readonly DependencyProperty RootProperty = DependencyProperty.Register(
            "Root", typeof(FluentChartHierarchyNode), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnRootChanged));

        public FluentChartHierarchyNode Root
        {
            get { return (FluentChartHierarchyNode)GetValue(RootProperty); }
            set { SetValue(RootProperty, value); }
        }

        private static void OnRootChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentSunburstChart)d;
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

        /// <summary>中心空洞半径占外半径的比例，夹 0..0.9。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0.15)]
        public static readonly DependencyProperty InnerRadiusRatioProperty = DependencyProperty.Register(
            "InnerRadiusRatio", typeof(double), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(0.15, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceInner));

        public double InnerRadiusRatio
        {
            get { return (double)GetValue(InnerRadiusRatioProperty); }
            set { SetValue(InnerRadiusRatioProperty, value); }
        }

        private static object CoerceInner(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 0.9, 0.15);
        }

        /// <summary>环宽占外半径的比例；留空（NaN）按层数自动均分。层数装不下时同样自动均分。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty RingWidthRatioProperty = DependencyProperty.Register(
            "RingWidthRatio", typeof(double), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceRing));

        public double RingWidthRatio
        {
            get { return (double)GetValue(RingWidthRatioProperty); }
            set { SetValue(RingWidthRatioProperty, value); }
        }

        private static object CoerceRing(DependencyObject d, object baseValue)
        {
            double v = (double)baseValue;
            return ChartScale.IsFinite(v) ? ChartMath.Bound(v, 0.02, 0.5, 0.2) : double.NaN;
        }

        /// <summary>起始角（度，顺时针，-90 即正上方）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(-90.0)]
        public static readonly DependencyProperty StartAngleProperty = DependencyProperty.Register(
            "StartAngle", typeof(double), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(-90.0, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public double StartAngle
        {
            get { return (double)GetValue(StartAngleProperty); }
            set { SetValue(StartAngleProperty, value); }
        }

        /// <summary>子扇角分配口径。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSunburstAngleRule.ByValue)]
        public static readonly DependencyProperty AngleRuleProperty = DependencyProperty.Register(
            "AngleRule", typeof(FluentChartSunburstAngleRule), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(FluentChartSunburstAngleRule.ByValue, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public FluentChartSunburstAngleRule AngleRule
        {
            get { return (FluentChartSunburstAngleRule)GetValue(AngleRuleProperty); }
            set { SetValue(AngleRuleProperty, value); }
        }

        /// <summary>是否在扇区上写节点名。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowLabelProperty = DependencyProperty.Register(
            "ShowLabel", typeof(bool), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public bool ShowLabel
        {
            get { return (bool)GetValue(ShowLabelProperty); }
            set { SetValue(ShowLabelProperty, value); }
        }

        /// <summary>标签走向。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartSunburstLabelMode.Auto)]
        public static readonly DependencyProperty LabelModeProperty = DependencyProperty.Register(
            "LabelMode", typeof(FluentChartSunburstLabelMode), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(FluentChartSunburstLabelMode.Auto, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public FluentChartSunburstLabelMode LabelMode
        {
            get { return (FluentChartSunburstLabelMode)GetValue(LabelModeProperty); }
            set { SetValue(LabelModeProperty, value); }
        }

        /// <summary>悬停时把非祖先 / 后代链的扇区压到 35% 不透明度。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty FocusOnHoverProperty = DependencyProperty.Register(
            "FocusOnHover", typeof(bool), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public bool FocusOnHover
        {
            get { return (bool)GetValue(FocusOnHoverProperty); }
            set { SetValue(FocusOnHoverProperty, value); }
        }

        /// <summary>中心文字；留空时悬停显示命中节点名。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty CenterTextProperty = DependencyProperty.Register(
            "CenterText", typeof(string), typeof(FluentSunburstChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutChanged));

        public string CenterText
        {
            get { return (string)GetValue(CenterTextProperty); }
            set { SetValue(CenterTextProperty, value); }
        }

        private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (FluentSunburstChart)d;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        #endregion

        internal struct SunSector
        {
            public FluentChartHierarchyNode Node;
            public string Name;
            public double Value;
            public int Level;
            public int Branch;
            public double A0;
            public double Sweep;
            public double R0;
            public double R1;
            public double PercentOfParent;
        }

        /// <summary>不靠 Series：内容看有没有可铺的子层。</summary>
        protected internal override bool HasOwnContent
        {
            get { return Root != null && Root.Children.Count > 0; }
        }

        private static int TreeDepth(FluentChartHierarchyNode node, int level)
        {
            int max = level;
            foreach (FluentChartHierarchyNode child in node.Children)
            {
                int d = TreeDepth(child, level + 1);
                if (d > max)
                {
                    max = d;
                }
            }

            return max;
        }

        private void BuildSectors(double progress)
        {
            _sectors.Clear();
            FluentChartHierarchyNode root = Root;
            if (root == null || root.Children.Count == 0)
            {
                return;
            }

            int depth = Math.Min(12, TreeDepth(root, 0));
            if (depth < 1)
            {
                return;
            }

            _ringCount = depth;
            double available = _outerRadius - _innerRadius;
            double ring = available / depth;
            double ratio = RingWidthRatio;
            if (ChartScale.IsFinite(ratio))
            {
                ring = Math.Min(ratio * _outerRadius, available / depth);
            }

            _ringWidth = ring;
            double total = 360.0 * progress;
            AddChildren(root, StartAngle, total, 0, -1);
        }

        private void AddChildren(FluentChartHierarchyNode parent, double a0, double sweep, int level, int branch)
        {
            if (level >= _ringCount || sweep <= 0)
            {
                return;
            }

            var kids = new List<FluentChartHierarchyNode>();
            double sum = 0;
            foreach (FluentChartHierarchyNode child in parent.Children)
            {
                kids.Add(child);
                double v = FluentTreeMapChart.NodeValue(child);
                if (v > 0 && ChartScale.IsFinite(v))
                {
                    sum += v;
                }
            }

            if (kids.Count == 0)
            {
                return;
            }

            double cursor = a0;
            for (int i = 0; i < kids.Count; i++)
            {
                FluentChartHierarchyNode node = kids[i];
                double childSweep;
                if (AngleRule == FluentChartSunburstAngleRule.EqualSlices)
                {
                    childSweep = sweep / kids.Count;
                }
                else
                {
                    double v = FluentTreeMapChart.NodeValue(node);
                    v = v > 0 && ChartScale.IsFinite(v) ? v : 0;
                    childSweep = sum > 0 ? sweep * v / sum : sweep / kids.Count;
                }

                int childBranch = level == 0 ? i : branch;
                double r0 = _innerRadius + level * _ringWidth;
                double r1 = _innerRadius + (level + 1) * _ringWidth;
                var sector = new SunSector();
                sector.Node = node;
                sector.Name = string.IsNullOrEmpty(node.Label)
                    ? UiText.Format("ChartSeriesFallback", i + 1)
                    : node.Label;
                sector.Value = FluentTreeMapChart.NodeValue(node);
                sector.Level = level;
                sector.Branch = childBranch;
                sector.A0 = cursor;
                sector.Sweep = childSweep;
                sector.R0 = r0;
                sector.R1 = r1;
                sector.PercentOfParent = sweep > 0 ? childSweep / sweep * 100 : 100;
                _sectors.Add(sector);
                cursor += childSweep;

                AddChildren(node, sector.A0, childSweep, level + 1, childBranch);
            }
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            Rect plot = frame.Plot;
            _outerRadius = Math.Max(4, Math.Min(plot.Width, plot.Height) / 2);
            _center = new Point(plot.Left + plot.Width / 2, plot.Top + plot.Height / 2);
            _innerRadius = _outerRadius * ChartMath.Bound(InnerRadiusRatio, 0, 0.9, 0.15);
            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            BuildSectors(progress);
            if (_sectors.Count == 0)
            {
                return;
            }

            int hovered = HoverHit.ItemIndex;
            List<int> chain = FocusOnHover && hovered >= 0 ? AncestorChain(_sectors, hovered) : null;

            for (int i = 0; i < _sectors.Count; i++)
            {
                SunSector sector = _sectors[i];
                if (sector.Sweep <= 0.01)
                {
                    continue;
                }

                Color baseColor;
                if (sector.Node != null && sector.Node.Fill != null)
                {
                    drawingContext.DrawGeometry(sector.Node.Fill, null, Annulus(sector, 0));
                    baseColor = Colors.Gray;
                }
                else
                {
                    Color branch = ChartPalette.Series(sector.Branch, IsDark);
                    Color mixTo = IsDark ? Color.FromRgb(30, 30, 30) : Colors.White;
                    baseColor = ChartPalette.Blend(branch, mixTo, Math.Min(0.6, sector.Level * 0.14));
                }

                byte alpha = 235;
                if (chain != null)
                {
                    alpha = chain.IndexOf(i) >= 0 ? (i == hovered ? (byte)255 : (byte)235) : (byte)90;
                }
                else if (i == hovered)
                {
                    alpha = 255;
                }

                Geometry geo = Annulus(sector, 1);
                drawingContext.DrawGeometry(ChartDrawing.Brush(ChartPalette.WithAlpha(baseColor, alpha)),
                    ChartDrawing.Pen(palette.DividerStrokeDefault, 0.6, FluentChartDash.Solid), geo);

                if (ShowLabel && LabelMode != FluentChartSunburstLabelMode.None)
                {
                    DrawLabel(drawingContext, palette, sector, baseColor, alpha);
                }
            }

            DrawCenterText(drawingContext, palette, hovered);
        }

        /// <summary>扇区几何。<paramref name="inset" /> 为 1 时留 0.4 DIP 缝，为 0 时贴边（自绘色块用）。</summary>
        private Geometry Annulus(SunSector sector, int inset)
        {
            double r0 = sector.R0 + inset * 0.4;
            double r1 = Math.Max(r0, sector.R1 - inset * 0.4);
            double sweep = Math.Min(359.999, sector.Sweep);
            double start = sector.A0 * Math.PI / 180;
            double end = (sector.A0 + sweep) * Math.PI / 180;
            var p1 = new Point(_center.X + Math.Cos(start) * r1, _center.Y + Math.Sin(start) * r1);
            var p2 = new Point(_center.X + Math.Cos(end) * r1, _center.Y + Math.Sin(end) * r1);
            bool large = sweep > 180;
            var fig = new PathFigure { StartPoint = p1, IsClosed = true };
            fig.Segments.Add(new ArcSegment(p2, new Size(r1, r1), 0, large, SweepDirection.Clockwise, true));
            var q1 = new Point(_center.X + Math.Cos(end) * r0, _center.Y + Math.Sin(end) * r0);
            var q0 = new Point(_center.X + Math.Cos(start) * r0, _center.Y + Math.Sin(start) * r0);
            fig.Segments.Add(new LineSegment(q1, true));
            if (r0 > 0.5)
            {
                fig.Segments.Add(new ArcSegment(q0, new Size(r0, r0), 0, large, SweepDirection.Counterclockwise, true));
            }
            else
            {
                fig.Segments.Add(new LineSegment(_center, true));
            }

            fig.Segments.Add(new LineSegment(p1, false));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return geo;
        }

        private void DrawLabel(DrawingContext dc, FluentPalette palette, SunSector sector, Color baseColor, byte alpha)
        {
            if (sector.Sweep < 12 || sector.R1 - sector.R0 < 14)
            {
                return;
            }

            double midR = (sector.R0 + sector.R1) / 2;
            double midA = (sector.A0 + sector.Sweep / 2) * Math.PI / 180;
            var anchor = new Point(_center.X + Math.Cos(midA) * midR, _center.Y + Math.Sin(midA) * midR);
            double arcLen = sector.Sweep * Math.PI / 180 * midR;
            Color text = alpha < 200 ? palette.TextFillSecondary : FluentHeatmapChart.CellTextColor(baseColor, palette);
            FormattedText ft = ChartDrawing.Text(this, sector.Name, FluentTypography.CaptionSize, FontWeights.Normal, text, arcLen);

            bool tangential = (LabelMode == FluentChartSunburstLabelMode.Auto && ft.Width <= arcLen - 4)
                || LabelMode == FluentChartSunburstLabelMode.Tangential;
            bool radial = !tangential && (LabelMode == FluentChartSunburstLabelMode.Auto
                ? ft.Height <= sector.R1 - sector.R0 - 4
                : LabelMode == FluentChartSunburstLabelMode.Radial);
            if (!tangential && !radial)
            {
                return;
            }

            double midDeg = sector.A0 + sector.Sweep / 2;
            double angle = (LabelMode == FluentChartSunburstLabelMode.Radial ? midDeg : midDeg + 90) % 360;
            if (angle < 0)
            {
                angle += 360;
            }

            if (angle > 90 && angle < 270)
            {
                angle += 180;
            }

            dc.PushTransform(new RotateTransform(angle, anchor.X, anchor.Y));
            dc.DrawText(ft, new Point(anchor.X - ft.Width / 2, anchor.Y - ft.Height / 2));
            dc.Pop();
        }

        private void DrawCenterText(DrawingContext dc, FluentPalette palette, int hovered)
        {
            string text = CenterText;
            if (string.IsNullOrEmpty(text) && hovered >= 0 && hovered < _sectors.Count && FocusOnHover)
            {
                text = _sectors[hovered].Name;
            }

            if (string.IsNullOrEmpty(text) && Root != null && !string.IsNullOrEmpty(Root.Label))
            {
                text = Root.Label;
            }

            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            // 中心洞随层级变多而收窄：先按洞宽逐级缩字号，最小号单行仍放不下就拆两行，都放不下才省略号
            double budget = Math.Max(20, _innerRadius * 1.7);
            double[] sizes = { FluentTypography.BodySize, FluentTypography.CaptionSize, 9 };
            foreach (double candidate in sizes)
            {
                FormattedText probe = ChartDrawing.Text(this, text, candidate, FontWeights.SemiBold,
                    palette.TextFillPrimary, 100000);
                if (probe.WidthIncludingTrailingWhitespace <= budget)
                {
                    dc.DrawText(probe, new Point(_center.X - probe.Width / 2, _center.Y - probe.Height / 2));
                    return;
                }
            }

            double smallest = sizes[sizes.Length - 1];
            if (text.Length >= 2)
            {
                int cut = text.Length / 2;
                FormattedText top = ChartDrawing.Text(this, text.Substring(0, cut), smallest,
                    FontWeights.SemiBold, palette.TextFillPrimary, 100000);
                FormattedText bottom = ChartDrawing.Text(this, text.Substring(cut), smallest,
                    FontWeights.SemiBold, palette.TextFillPrimary, 100000);
                if (Math.Max(top.Width, bottom.Width) <= budget)
                {
                    double lineH = Math.Max(top.Height, bottom.Height);
                    dc.DrawText(top, new Point(_center.X - top.Width / 2, _center.Y - lineH));
                    dc.DrawText(bottom, new Point(_center.X - bottom.Width / 2, _center.Y));
                    return;
                }
            }

            FormattedText ft = ChartDrawing.Text(this, text, smallest, FontWeights.SemiBold,
                palette.TextFillPrimary, budget);
            dc.DrawText(ft, new Point(_center.X - ft.Width / 2, _center.Y - ft.Height / 2));
        }

        /// <summary>悬停扇区的祖先 + 后代链（含自身），FocusOnHover 用它决定谁不淡出。</summary>
        internal static List<int> AncestorChain(IList<SunSector> sectors, int index)
        {
            var chain = new List<int>();
            SunSector self = sectors[index];
            for (int i = 0; i < sectors.Count; i++)
            {
                SunSector other = sectors[i];
                if (other.Level > self.Level)
                {
                    continue;
                }

                if (other.Level == self.Level)
                {
                    if (i == index)
                    {
                        chain.Add(i);
                    }

                    continue;
                }

                if (other.A0 <= self.A0 + 0.001 && other.A0 + other.Sweep >= self.A0 + self.Sweep - 0.001)
                {
                    chain.Add(i);
                }
            }

            for (int i = 0; i < sectors.Count; i++)
            {
                SunSector other = sectors[i];
                if (other.Level <= self.Level)
                {
                    continue;
                }

                if (IsIn(other.Node, self.Node))
                {
                    chain.Add(i);
                }
            }

            return chain;
        }

        private static bool IsIn(FluentChartHierarchyNode node, FluentChartHierarchyNode ancestor)
        {
            for (FluentChartHierarchyNode p = node.Parent; p != null; p = p.Parent)
            {
                if (ReferenceEquals(p, ancestor))
                {
                    return true;
                }
            }

            return false;
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            double dx = dip.X - _center.X;
            double dy = dip.Y - _center.Y;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r < _innerRadius || r > _outerRadius)
            {
                return ChartHit.None;
            }

            int level = Math.Min(_ringCount - 1, (int)((r - _innerRadius) / Math.Max(0.5, _ringWidth)));
            double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
            double rel = angle - StartAngle;
            while (rel < 0)
            {
                rel += 360;
            }

            while (rel >= 360)
            {
                rel -= 360;
            }

            for (int i = 0; i < _sectors.Count; i++)
            {
                SunSector sector = _sectors[i];
                if (sector.Level != level || sector.Sweep <= 0.01)
                {
                    continue;
                }

                double a0 = sector.A0 - StartAngle;
                a0 = ((a0 % 360) + 360) % 360;
                if (rel >= a0 && rel < a0 + sector.Sweep)
                {
                    var hit = ChartHit.None;
                    hit.ItemIndex = i;
                    return hit;
                }
            }

            return ChartHit.None;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            if (hit.ItemIndex < 0 || hit.ItemIndex >= _sectors.Count)
            {
                return null;
            }

            SunSector sector = _sectors[hit.ItemIndex];
            var rows = new List<ChartTipRow>();
            var ci = CultureInfo.CurrentCulture;
            string percent = sector.PercentOfParent.ToString("0.#", ci) + "%";
            Color color = sector.Node != null && sector.Node.Fill != null
                ? (sector.Node.Fill is SolidColorBrush ? ((SolidColorBrush)sector.Node.Fill).Color : Colors.Gray)
                : ChartPalette.Series(sector.Branch, IsDark);
            rows.Add(new ChartTipRow(sector.Name + " = " + ChartFormat.Value(sector.Value, AxisTickLabelFormat)
                + " (" + UiText.Format("ChartOfParent", percent) + ")", ChartDrawing.Brush(color)));
            return rows;
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return _sectors.Count - 1;
        }

        public override string GetAccessibleSummary()
        {
            if (_sectors.Count == 0)
            {
                return UiText.Get("ChartEmpty");
            }

            int leaves = 0;
            double total = 0;
            for (int i = 0; i < _sectors.Count; i++)
            {
                if (_sectors[i].Level == _ringCount - 1)
                {
                    leaves++;
                }

                if (_sectors[i].Level == 0 && ChartScale.IsFinite(_sectors[i].Value))
                {
                    total += _sectors[i].Value;
                }
            }

            return UiText.Format("ChartSunSummary", _ringCount, _sectors.Count, leaves,
                ChartFormat.Value(total, AxisTickLabelFormat));
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                var ci = CultureInfo.InvariantCulture;
                return base.DebugLayoutInfo + " sun=" + _ringCount.ToString(ci) + "x" + _sectors.Count.ToString(ci)
                    + " " + AngleRule + " inner=" + _innerRadius.ToString("0.#", ci);
            }
        }
    }
}
