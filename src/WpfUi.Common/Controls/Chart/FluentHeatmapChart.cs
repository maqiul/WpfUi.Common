using System;
using System.Collections;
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
    /// 热力图：行列类目 × 连续色阶。格子数据支持二维锯齿数组（下标即行列）与稀疏
    /// <see cref="FluentChartHeatCell" /> 集合两种写法；<c>NaN</c> 不参与取色域。
    /// </summary>
    [ToolboxItem(true)]
    [Description("热力图。")]
    [DefaultProperty("Cells")]
    public class FluentHeatmapChart : FluentChart
    {
        private double[,] _grid = new double[0, 0];
        private object _gridSource;
        private int _gridRows;
        private int _gridCols;
        private double _visualLo;
        private double _visualHi;
        private readonly List<HeatRect> _rects = new List<HeatRect>();
        private Rect _plotRect;

        #region 依赖属性

        /// <summary>行类目名；空则按格子数据自动编号。</summary>
        [Category("Data")]
        public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
            "Rows", typeof(IList), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnSourceChanged));

        public IList Rows
        {
            get { return (IList)GetValue(RowsProperty); }
            set { SetValue(RowsProperty, value); }
        }

        /// <summary>列类目名；空则按格子数据自动编号。</summary>
        [Category("Data")]
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
            "Columns", typeof(IList), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnSourceChanged));

        public IList Columns
        {
            get { return (IList)GetValue(ColumnsProperty); }
            set { SetValue(ColumnsProperty, value); }
        }

        /// <summary>格子数据：<c>double[][]</c>（允许锯齿）或 <c>IEnumerable&lt;FluentChartHeatCell&gt;</c>。</summary>
        [Category("Data")]
        public static readonly DependencyProperty CellsProperty = DependencyProperty.Register(
            "Cells", typeof(object), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnSourceChanged));

        public object Cells
        {
            get { return GetValue(CellsProperty); }
            set { SetValue(CellsProperty, value); }
        }

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentHeatmapChart chart = (FluentHeatmapChart)d;
            chart._gridSource = null;
            chart.InvalidateMeasure();
            chart.InvalidateVisual();
        }

        /// <summary>色阶下界；<see cref="double.NaN" /> 取数据实际域。</summary>
        [Category("Fluent UI")]
        [DefaultValue(double.NaN)]
        public static readonly DependencyProperty VisualMinProperty = DependencyProperty.Register(
            "VisualMin", typeof(double), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

        public double VisualMin
        {
            get { return (double)GetValue(VisualMinProperty); }
            set { SetValue(VisualMinProperty, value); }
        }

        /// <summary>色阶上界；<see cref="double.NaN" /> 取数据实际域。</summary>
        [Category("Fluent UI")]
        [DefaultValue(double.NaN)]
        public static readonly DependencyProperty VisualMaxProperty = DependencyProperty.Register(
            "VisualMax", typeof(double), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

        public double VisualMax
        {
            get { return (double)GetValue(VisualMaxProperty); }
            set { SetValue(VisualMaxProperty, value); }
        }

        /// <summary>内置色带。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChartRamp.Sequential)]
        public static readonly DependencyProperty RampProperty = DependencyProperty.Register(
            "Ramp", typeof(FluentChartRamp), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(FluentChartRamp.Sequential, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentChartRamp Ramp
        {
            get { return (FluentChartRamp)GetValue(RampProperty); }
            set { SetValue(RampProperty, value); }
        }

        /// <summary><see cref="FluentChartRamp.Custom" /> 的停靠点，按等距线性插值。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CustomRampProperty = DependencyProperty.Register(
            "CustomRamp", typeof(Color[]), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Color[] CustomRamp
        {
            get { return (Color[])GetValue(CustomRampProperty); }
            set { SetValue(CustomRampProperty, value); }
        }

        /// <summary>缺失格底色；<see cref="Colors.Transparent" /> 取主题 <c>SubtleFillTertiary</c>。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty NaNColorProperty = DependencyProperty.Register(
            "NaNColor", typeof(Color), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(Colors.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

        public Color NaNColor
        {
            get { return (Color)GetValue(NaNColorProperty); }
            set { SetValue(NaNColorProperty, value); }
        }

        /// <summary>是否在格内写数值。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty ShowCellValuesProperty = DependencyProperty.Register(
            "ShowCellValues", typeof(bool), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowCellValues
        {
            get { return (bool)GetValue(ShowCellValuesProperty); }
            set { SetValue(ShowCellValuesProperty, value); }
        }

        /// <summary>格内数值格式（<see cref="ChartFormat" /> 口径）。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty CellValueFormatProperty = DependencyProperty.Register(
            "CellValueFormat", typeof(string), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public string CellValueFormat
        {
            get { return (string)GetValue(CellValueFormatProperty); }
            set { SetValue(CellValueFormatProperty, value); }
        }

        /// <summary>格间隙 DIP，夹 0..8。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1.0)]
        public static readonly DependencyProperty CellGapProperty = DependencyProperty.Register(
            "CellGap", typeof(double), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceGap));

        public double CellGap
        {
            get { return (double)GetValue(CellGapProperty); }
            set { SetValue(CellGapProperty, value); }
        }

        private static object CoerceGap(DependencyObject d, object baseValue)
        {
            return ChartMath.Bound((double)baseValue, 0, 8, 1);
        }

        /// <summary>是否画右侧连续色阶条。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty ShowVisualBarProperty = DependencyProperty.Register(
            "ShowVisualBar", typeof(bool), typeof(FluentHeatmapChart),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowVisualBar
        {
            get { return (bool)GetValue(ShowVisualBarProperty); }
            set { SetValue(ShowVisualBarProperty, value); }
        }

        #endregion

        internal struct HeatRect
        {
            public Rect Bounds;
            public int Row;
            public int Column;
            public double Value;
        }

        /// <summary>有有限值才进绘制，否则走基类空态文案。</summary>
        protected internal override bool HasOwnContent
        {
            get { return EnsureGrid(); }
        }

        /// <summary>网格语义在 WPF 枚举里最接近 Table（契约的 Chart 类型 WPF 未暴露）。</summary>
        protected internal override System.Windows.Automation.Peers.AutomationControlType ChartAutomationControlType
        {
            get { return System.Windows.Automation.Peers.AutomationControlType.Table; }
        }

        private bool EnsureGrid()
        {
            object source = Cells;
            if (!ReferenceEquals(source, _gridSource))
            {
                _gridSource = source;
                BuildGrid(source);
            }

            for (int r = 0; r < _gridRows; r++)
            {
                for (int c = 0; c < _gridCols; c++)
                {
                    if (ChartScale.IsFinite(_grid[r, c]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void BuildGrid(object source)
        {
            _grid = new double[0, 0];
            _gridRows = 0;
            _gridCols = 0;
            if (source == null)
            {
                return;
            }

            double[][] matrix = source as double[][];
            if (matrix != null)
            {
                int rows = matrix.Length;
                int cols = 0;
                for (int i = 0; i < rows; i++)
                {
                    if (matrix[i] != null && matrix[i].Length > cols)
                    {
                        cols = matrix[i].Length;
                    }
                }

                Allocate(rows, cols);
                for (int r = 0; r < rows; r++)
                {
                    double[] line = matrix[r];
                    if (line == null)
                    {
                        continue;
                    }

                    for (int c = 0; c < line.Length && c < cols; c++)
                    {
                        _grid[r, c] = line[c];
                    }
                }

                ApplyVisualDomain();
                return;
            }

            var cells = source as IEnumerable;
            if (cells == null)
            {
                return;
            }

            int maxRow = -1;
            int maxCol = -1;
            var pending = new List<int[]>();
            var values = new List<double>();
            foreach (object item in cells)
            {
                FluentChartHeatCell cell = item as FluentChartHeatCell;
                if (cell == null)
                {
                    continue;
                }

                int row = cell.Row < 0 ? 0 : cell.Row;
                int col = cell.Column < 0 ? 0 : cell.Column;
                if (row > FluentChartLimits.MaxCategoryCount - 1)
                {
                    row = FluentChartLimits.MaxCategoryCount - 1;
                }

                if (col > FluentChartLimits.MaxCategoryCount - 1)
                {
                    col = FluentChartLimits.MaxCategoryCount - 1;
                }

                pending.Add(new int[] { row, col });
                values.Add(cell.Value);
                if (row > maxRow)
                {
                    maxRow = row;
                }

                if (col > maxCol)
                {
                    maxCol = col;
                }
            }

            Allocate(maxRow + 1, maxCol + 1);
            for (int i = 0; i < pending.Count; i++)
            {
                _grid[pending[i][0], pending[i][1]] = values[i];
            }

            ApplyVisualDomain();
        }

        private void Allocate(int rows, int cols)
        {
            if (rows < 0)
            {
                rows = 0;
            }

            if (cols < 0)
            {
                cols = 0;
            }

            if (rows > FluentChartLimits.MaxCategoryCount)
            {
                rows = FluentChartLimits.MaxCategoryCount;
            }

            if (cols > FluentChartLimits.MaxCategoryCount)
            {
                cols = FluentChartLimits.MaxCategoryCount;
            }

            _gridRows = rows;
            _gridCols = cols;
            _grid = new double[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    _grid[r, c] = double.NaN;
                }
            }
        }

        /// <summary>色阶域：宿主钉死优先，否则取有限值的实际极值；无值时退 0..1。</summary>
        private void ApplyVisualDomain()
        {
            double lo = double.NaN;
            double hi = double.NaN;
            for (int r = 0; r < _gridRows; r++)
            {
                for (int c = 0; c < _gridCols; c++)
                {
                    double v = _grid[r, c];
                    if (!ChartScale.IsFinite(v))
                    {
                        continue;
                    }

                    if (!ChartScale.IsFinite(lo) || v < lo)
                    {
                        lo = v;
                    }

                    if (!ChartScale.IsFinite(hi) || v > hi)
                    {
                        hi = v;
                    }
                }
            }

            _visualLo = ChartScale.IsFinite(VisualMin) ? VisualMin : (ChartScale.IsFinite(lo) ? lo : 0);
            _visualHi = ChartScale.IsFinite(VisualMax) ? VisualMax : (ChartScale.IsFinite(hi) ? hi : 1);
            if (_visualHi <= _visualLo)
            {
                _visualHi = _visualLo + 1;
            }
        }

        internal string CategoryLabel(int rowIndex, int columnIndex)
        {
            return RowName(rowIndex) + " · " + ColumnName(columnIndex);
        }

        internal string RowName(int index)
        {
            IList rows = Rows;
            if (rows != null && index >= 0 && index < rows.Count && rows[index] != null)
            {
                string text = Convert.ToString(rows[index], CultureInfo.InvariantCulture);
                if (!string.IsNullOrEmpty(text))
                {
                    return text;
                }
            }

            return UiText.Format("ChartRowFallback", index + 1);
        }

        internal string ColumnName(int index)
        {
            IList cols = Columns;
            if (cols != null && index >= 0 && index < cols.Count && cols[index] != null)
            {
                string text = Convert.ToString(cols[index], CultureInfo.InvariantCulture);
                if (!string.IsNullOrEmpty(text))
                {
                    return text;
                }
            }

            return UiText.Format("ChartColumnFallback", index + 1);
        }

        /// <summary>值到色阶位置 0..1；缺失返回 <c>null</c>。</summary>
        internal double? RampPosition(double value)
        {
            if (!ChartScale.IsFinite(value))
            {
                return null;
            }

            double t = (value - _visualLo) / (_visualHi - _visualLo);
            return ChartMath.Bound(t, 0, 1, 0);
        }

        /// <summary>格内文字色：底色相对亮度低于阈值取主文色，否则取反色。</summary>
        internal static Color CellTextColor(Color background, FluentPalette palette)
        {
            double luma = 0.2126 * background.R + 0.7152 * background.G + 0.0722 * background.B;
            return luma < 140 ? palette.TextFillPrimary : palette.TextFillInverse;
        }

        internal override void OnRenderChart(DrawingContext drawingContext, FluentPalette palette, ChartFrame frame)
        {
            EnsureGrid();
            _rects.Clear();
            _plotRect = frame.Plot;
            double progress = ChartMath.Bound(frame.Progress, 0.001, 1, 1);
            int rows = AxisRows();
            int cols = AxisColumns();
            if (rows == 0 || cols == 0)
            {
                return;
            }

            double gap = CellGap;
            double cellW = (frame.Plot.Width - gap * (cols + 1)) / cols;
            double cellH = (frame.Plot.Height - gap * (rows + 1)) / rows;
            if (cellW < 0.5 || cellH < 0.5)
            {
                return;
            }

            Color empty = NaNColor.A > 0 ? NaNColor : palette.SubtleFillTertiary;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    double v = r < _gridRows && c < _gridCols ? _grid[r, c] : double.NaN;
                    var bounds = new Rect(
                        frame.Plot.Left + gap + c * (cellW + gap),
                        frame.Plot.Top + gap + r * (cellH + gap),
                        cellW,
                        cellH);
                    var rect = new HeatRect();
                    rect.Bounds = bounds;
                    rect.Row = r;
                    rect.Column = c;
                    rect.Value = v;
                    _rects.Add(rect);

                    double? t = RampPosition(v);
                    Color fill;
                    if (t == null)
                    {
                        fill = empty;
                    }
                    else
                    {
                        fill = ChartPalette.Ramp(Ramp, CustomRamp, t.Value * progress);
                    }

                    drawingContext.DrawRectangle(ChartDrawing.Brush(fill), null, bounds);
                    if (!ShowCellValues || t == null || cellW < 22 || cellH < 12)
                    {
                        continue;
                    }

                    FormattedText ft = ChartDrawing.Text(this, ChartFormat.Value(v, CellValueFormat), FluentTypography.CaptionSize,
                        FontWeights.Normal, CellTextColor(fill, palette), cellW - 2);
                    drawingContext.DrawText(ft, new Point(bounds.Left + (bounds.Width - ft.Width) / 2, bounds.Top + (bounds.Height - ft.Height) / 2));
                }
            }

            DrawAxisLabels(drawingContext, palette, frame, rows, cols, cellW, cellH, gap);
            if (ShowVisualBar)
            {
                DrawVisualBar(drawingContext, palette, frame, progress);
            }
        }

        private int AxisRows()
        {
            int rows = _gridRows;
            IList labels = Rows;
            if (labels != null && labels.Count > rows)
            {
                rows = Math.Min(labels.Count, FluentChartLimits.MaxCategoryCount);
            }

            return rows;
        }

        private int AxisColumns()
        {
            int cols = _gridCols;
            IList labels = Columns;
            if (labels != null && labels.Count > cols)
            {
                cols = Math.Min(labels.Count, FluentChartLimits.MaxCategoryCount);
            }

            return cols;
        }

        private void DrawAxisLabels(DrawingContext dc, FluentPalette palette, ChartFrame frame, int rows, int cols,
            double cellW, double cellH, double gap)
        {
            for (int r = 0; r < rows; r++)
            {
                string text = RowName(r);
                FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal,
                    palette.TextFillSecondary, _rowLabelWidth, TextAlignment.Right);
                double y = frame.Plot.Top + gap + r * (cellH + gap) + cellH / 2 - ft.Height / 2;
                dc.DrawText(ft, new Point(frame.Plot.Left - _rowLabelWidth - 6, y));
            }

            for (int c = 0; c < cols; c++)
            {
                string text = ColumnName(c);
                FormattedText ft = ChartDrawing.Text(this, text, FluentTypography.CaptionSize, FontWeights.Normal,
                    palette.TextFillSecondary, Math.Max(cellW + gap, 10));
                double x = frame.Plot.Left + gap + c * (cellW + gap) + cellW / 2 - ft.Width / 2;
                dc.DrawText(ft, new Point(x, frame.Plot.Top - ft.Height - 4));
            }
        }

        private void DrawVisualBar(DrawingContext dc, FluentPalette palette, ChartFrame frame, double progress)
        {
            double barWidth = 12;
            double x = frame.Bounds.Right - _barWidth - 2;
            double top = frame.Plot.Top;
            double height = Math.Max(20, frame.Plot.Height);
            var bounds = new Rect(x, top, barWidth, height);
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 1),
                EndPoint = new Point(0, 0)
            };

            for (int i = 0; i <= 10; i++)
            {
                double t = i / 10.0;
                brush.GradientStops.Add(new GradientStop(ChartPalette.Ramp(Ramp, CustomRamp, t * progress), t));
            }

            brush.Freeze();
            dc.DrawRectangle(brush, ChartDrawing.Pen(palette.DividerStrokeDefault, 1, FluentChartDash.Solid), bounds);
            for (int i = 0; i < 5; i++)
            {
                double t = i / 4.0;
                double value = _visualLo + (_visualHi - _visualLo) * t;
                FormattedText ft = ChartDrawing.Text(this, ChartFormat.Value(value, AxisTickLabelFormat), FluentTypography.CaptionSize,
                    FontWeights.Normal, palette.TextFillTertiary, 60, TextAlignment.Left);
                double y = top + height * (1 - t) - ft.Height / 2;
                dc.DrawText(ft, new Point(x + barWidth + 4, y));
            }
        }

        private double _rowLabelWidth;
        private double _barWidth;

        internal override Rect OnMeasurePlot(Rect box, List<ChartData> data, int visibleCount, ChartFrame frame, out string insetInfo)
        {
            EnsureGrid();
            var ci = CultureInfo.InvariantCulture;
            double maxRow = 24;
            IList rows = Rows;
            int rowCount = Math.Min(rows != null ? rows.Count : _gridRows, 40);
            for (int i = 0; i < rowCount; i++)
            {
                FormattedText ft = ChartDrawing.Text(this, RowName(i), FluentTypography.CaptionSize, FontWeights.Normal,
                    Colors.Black, 200, TextAlignment.Right);
                if (ft.Width > maxRow)
                {
                    maxRow = ft.Width;
                }
            }

            _rowLabelWidth = Math.Min(maxRow, Math.Max(40, box.Width * 0.3));
            _barWidth = ShowVisualBar ? 78 : 0;
            double left = box.Left + _rowLabelWidth + 8;
            double right = box.Right - _barWidth;
            double top = box.Top + FluentTypography.CaptionSize + 8;
            double bottom = box.Bottom;
            var plot = new Rect(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
            insetInfo = "heat rows=" + rowCount.ToString(ci) + " label=" + _rowLabelWidth.ToString("0.#", ci)
                + " bar=" + _barWidth.ToString("0.#", ci);
            return plot;
        }

        internal override ChartHit OnHitTest(Point dip)
        {
            for (int i = 0; i < _rects.Count; i++)
            {
                if (_rects[i].Bounds.Contains(dip))
                {
                    var hit = ChartHit.None;
                    hit.ItemIndex = i;
                    hit.PointIndex = _rects[i].Column;
                    return hit;
                }
            }

            return ChartHit.None;
        }

        internal override List<ChartTipRow> OnBuildTipRows(ChartHit hit)
        {
            if (hit.ItemIndex < 0 || hit.ItemIndex >= _rects.Count)
            {
                return null;
            }

            HeatRect rect = _rects[hit.ItemIndex];
            var rows = new List<ChartTipRow>();
            rows.Add(new ChartTipRow(CategoryLabel(rect.Row, rect.Column)));
            double? t = RampPosition(rect.Value);
            Color swatch = t == null ? (NaNColor.A > 0 ? NaNColor : Colors.Transparent) : ChartPalette.Ramp(Ramp, CustomRamp, t.Value);
            rows.Add(new ChartTipRow(ChartFormat.Value(rect.Value, CellValueFormat), ChartDrawing.Brush(swatch)));
            return rows;
        }

        internal override int MaxSelectableIndex(ChartData first)
        {
            return _rects.Count - 1;
        }

        public override string GetAccessibleSummary()
        {
            EnsureGrid();
            int finite = 0;
            double sum = 0;
            for (int r = 0; r < _gridRows; r++)
            {
                for (int c = 0; c < _gridCols; c++)
                {
                    if (ChartScale.IsFinite(_grid[r, c]))
                    {
                        finite++;
                        sum += _grid[r, c];
                    }
                }
            }

            if (finite == 0)
            {
                return UiText.Get("ChartEmpty");
            }

            return UiText.Format("ChartHeatSummary", _gridRows, _gridCols,
                ChartFormat.Value(_visualLo, AxisTickLabelFormat), ChartFormat.Value(_visualHi, AxisTickLabelFormat),
                ChartFormat.Value(sum / finite, AxisTickLabelFormat));
        }

        internal override string DebugLayoutInfo
        {
            get
            {
                var ci = CultureInfo.InvariantCulture;
                return base.DebugLayoutInfo + " heat=" + _gridRows.ToString(ci) + "x" + _gridCols.ToString(ci)
                    + " rects=" + _rects.Count.ToString(ci)
                    + " v=" + _visualLo.ToString("0.###", ci) + ".." + _visualHi.ToString("0.###", ci);
            }
        }
    }
}
