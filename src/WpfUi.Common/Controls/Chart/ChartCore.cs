using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 数值轴的取域与刻度。步长一律走「1 / 2 / 2.5 / 5 × 10ⁿ」的 nice 阶梯，
    /// 这样刻度数字永远是人心算得动的数，而不是 13.7、27.4 这种把原始域硬等分出来的碎数。
    /// </summary>
    internal sealed class ChartScale
    {
        /// <summary>轴下界（已 nice 化）。</summary>
        public double Lo;

        /// <summary>轴上界（已 nice 化）。</summary>
        public double Hi;

        /// <summary>刻度步长。</summary>
        public double Step;

        /// <summary>刻度值序列，含 <see cref="Lo"/> 与 <see cref="Hi" />。</summary>
        public double[] Ticks = new double[0];

        /// <summary>域宽，恒 &gt; 0（映射时直接作除数，不会再判零）。</summary>
        public double Span
        {
            get { return Hi - Lo; }
        }

        /// <summary>按数据域算一条 nice 轴；<paramref name="target" /> 是期望的间隔数（夹到 2..12）。</summary>
        public static ChartScale Create(double dataMin, double dataMax, int target)
        {
            return Create(dataMin, dataMax, double.NaN, double.NaN, target);
        }

        /// <summary>
        /// 按数据域算轴，并让宿主钉死的上下界生效。
        /// <para>钉死的界只向外扩、不向内缩：宿主写 0..100 而数据只有 0..37 时，刻度必须落在 0 与 100，
        /// 否则宿主拿它做横向对比的意图就被算法抹掉了。</para>
        /// </summary>
        public static ChartScale Create(double dataMin, double dataMax, double hostMin, double hostMax, int target)
        {
            int ticks = target < 2 ? 2 : (target > 12 ? 12 : target);
            double low;
            double high;
            ExpandZeroDomain(dataMin, dataMax, out low, out high);

            double step = NiceStep((high - low) / ticks);
            if (!(step > 0) || double.IsInfinity(step))
            {
                step = 1;
            }

            double lo = Math.Floor(low / step) * step;
            double hi = Math.Ceiling(high / step) * step;

            if (!double.IsNaN(hostMin))
            {
                lo = Math.Min(lo, Math.Floor(hostMin / step) * step);
            }

            if (!double.IsNaN(hostMax))
            {
                hi = Math.Max(hi, Math.Ceiling(hostMax / step) * step);
            }

            if (!(hi > lo))
            {
                hi = lo + step;
            }

            var scale = new ChartScale();
            scale.Lo = lo;
            scale.Hi = hi;
            scale.Step = step;
            scale.Ticks = BuildTicks(lo, hi, step);
            return scale;
        }

        /// <summary>钉死的两界本身就够描述数据时，按宿主给的界原样出轴（不 nice 化），只补一条均匀步长。</summary>
        public static ChartScale CreateFixed(double lo, double hi, int target)
        {
            int ticks = target < 2 ? 2 : (target > 12 ? 12 : target);
            double step = (hi - lo) / ticks;
            if (!(step > 0))
            {
                step = 1;
            }

            var scale = new ChartScale();
            scale.Lo = lo;
            scale.Hi = hi;
            scale.Step = step;
            scale.Ticks = BuildTicks(lo, hi, step);
            return scale;
        }

        /// <summary>把原始域撑开成一个能描述的区间：全平的一组数也要有非零的跨度。</summary>
        private static void ExpandZeroDomain(double dataMin, double dataMax, out double low, out double high)
        {
            if (!IsFinite(dataMin) || !IsFinite(dataMax))
            {
                low = 0;
                high = 1;
                return;
            }

            low = dataMin;
            high = dataMax;
            if (high > low)
            {
                return;
            }

            if (low == 0)
            {
                high = 1;
                return;
            }

            double pad = Math.Abs(low) * 0.5;
            if (!IsFinite(pad) || pad <= 0)
            {
                pad = 1;
            }

            low = low - pad;
            high = (dataMax == dataMin ? dataMax : high) + pad;
        }

        /// <summary>把任意步长抬到最近的 nice 阶梯值（1 / 2 / 2.5 / 5 × 10ⁿ）。</summary>
        public static double NiceStep(double raw)
        {
            if (!IsFinite(raw) || raw <= 0)
            {
                return 1;
            }

            int exponent = (int)Math.Floor(Math.Log10(raw));
            double power = Math.Pow(10, exponent);
            if (!IsFinite(power) || power <= 0)
            {
                return 1;
            }

            double fraction = raw / power;
            double chosen;
            if (fraction <= 1)
            {
                chosen = 1;
            }
            else if (fraction <= 2)
            {
                chosen = 2;
            }
            else if (fraction <= 2.5)
            {
                chosen = 2.5;
            }
            else if (fraction <= 5)
            {
                chosen = 5;
            }
            else
            {
                chosen = 10;
            }

            double step = chosen * power;
            return IsFinite(step) && step > 0 ? step : 1;
        }

        private static double[] BuildTicks(double lo, double hi, double step)
        {
            var list = new List<double>();
            int guard = 0;
            for (double v = lo; v <= hi + step * 1e-6 && guard < 512; v += step, guard++)
            {
                list.Add(Math.Abs(v) < step * 1e-9 ? 0 : v);
            }

            if (list.Count == 0 || list[list.Count - 1] < hi)
            {
                list.Add(hi);
            }

            return list.ToArray();
        }

        /// <summary>值→沿轴像素（从 <paramref name="origin" /> 起算的长度，正向为值增大方向）。</summary>
        public double Offset(double value, double origin, double length)
        {
            double t = (value - Lo) / Span;
            if (double.IsNaN(t))
            {
                return origin;
            }

            if (t < 0)
            {
                t = 0;
            }
            else if (t > 1)
            {
                t = 1;
            }

            return origin + t * length;
        }

        /// <summary>值→自轴起点向内的比例（0..1），供「从基线生长」一类的算法用。</summary>
        public double Ratio(double value)
        {
            double t = (value - Lo) / Span;
            if (double.IsNaN(t))
            {
                return 0;
            }

            return t < 0 ? 0 : (t > 1 ? 1 : t);
        }

        /// <summary>像素（自轴起点）→值，命中与十字准星用。</summary>
        public double ValueAt(double offset, double length)
        {
            if (Math.Abs(length) < 1e-9)
            {
                return Lo;
            }

            return Lo + offset / length * Span;
        }

        internal static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }

    /// <summary>
    /// 图表共用的几何与统计小工具。刻意全部做成纯函数：冒烟门禁要能对同一输入复算出逐点一致的结果。
    /// </summary>
    internal static class ChartMath
    {
        /// <summary>
        /// LTTB（Largest-Triangle-Three-Buckets）降采样：保留视觉形状最好的点，首末点必留。
        /// </summary>
        /// <param name="xs">横坐标（已换算成轴值或像素，单调即可）。</param>
        /// <param name="ys">纵坐标，与 <paramref name="xs" /> 等长；缺失点应已被剔除。</param>
        /// <param name="target">目标点数；大于等于输入长度时原样返回。</param>
        /// <returns>被保留点的下标序列。</returns>
        public static int[] Lttb(double[] xs, double[] ys, int target)
        {
            int n = ys == null ? 0 : ys.Length;
            if (n == 0)
            {
                return new int[0];
            }

            if (target >= n || target < 3)
            {
                int[] all = new int[n];
                for (int i = 0; i < n; i++)
                {
                    all[i] = i;
                }

                return all;
            }

            var picked = new List<int>(target);
            picked.Add(0);
            double bucket = (double)(n - 2) / (target - 2);
            int a = 0;
            for (int b = 0; b < target - 2; b++)
            {
                int rangeStart = (int)Math.Floor((b + 1) * bucket) + 1;
                int rangeEnd = (int)Math.Floor((b + 2) * bucket) + 1;
                if (rangeEnd > n)
                {
                    rangeEnd = n;
                }

                int nextStart = (int)Math.Floor((b + 2) * bucket) + 1;
                int nextEnd = (int)Math.Floor((b + 3) * bucket) + 1;
                if (nextEnd > n)
                {
                    nextEnd = n;
                }

                double avgX = 0;
                double avgY = 0;
                int count = nextEnd - nextStart;
                if (count <= 0)
                {
                    count = 1;
                    avgX = xs == null ? nextStart : xs[Math.Min(n - 1, Math.Max(0, nextStart))];
                    avgY = ys[Math.Min(n - 1, Math.Max(0, nextStart))];
                }
                else
                {
                    for (int i = nextStart; i < nextEnd; i++)
                    {
                        avgX += xs == null ? i : xs[i];
                        avgY += ys[i];
                    }

                    avgX /= count;
                    avgY /= count;
                }

                int best = rangeStart;
                double bestArea = -1;
                double ax = xs == null ? a : xs[a];
                double ay = ys[a];
                for (int i = rangeStart; i < rangeEnd && i < n; i++)
                {
                    double px = xs == null ? i : xs[i];
                    double py = ys[i];
                    double area = Math.Abs((ax - avgX) * (py - ay) - (ax - px) * (avgY - ay)) * 0.5;
                    if (area > bestArea)
                    {
                        bestArea = area;
                        best = i;
                    }
                }

                picked.Add(Math.Min(n - 1, best));
                a = Math.Min(n - 1, best);
            }

            picked.Add(n - 1);
            return picked.ToArray();
        }

        /// <summary>
        /// 分位数：线性插值口径（type-7），与 numpy / pandas / Excel 的默认算法一致。
        /// 跨端必须同口径，否则同一组数据两端算出的箱体边界不一样。
        /// </summary>
        /// <param name="sorted">升序排列的样本。</param>
        /// <param name="quantile">0..1。</param>
        public static double Percentile(double[] sorted, double quantile)
        {
            if (sorted == null || sorted.Length == 0)
            {
                return double.NaN;
            }

            if (sorted.Length == 1)
            {
                return sorted[0];
            }

            double q = quantile < 0 ? 0 : (quantile > 1 ? 1 : quantile);
            double position = (sorted.Length - 1) * q;
            int lo = (int)Math.Floor(position);
            int hi = (int)Math.Ceiling(position);
            if (hi >= sorted.Length)
            {
                hi = sorted.Length - 1;
            }

            return sorted[lo] + (position - lo) * (sorted[hi] - sorted[lo]);
        }

        /// <summary>圆角矩形路径；半径被夹到短边的一半，宿主给了过大的圆角也不会画出翻折的形状。</summary>
        public static Geometry RoundRect(Rect bounds, double radius)
        {
            double max = Math.Min(bounds.Width, bounds.Height) / 2;
            double r = radius <= 0 ? 0 : (radius > max ? max : radius);
            var rect = new RectangleGeometry(bounds, r, r);
            rect.Freeze();
            return rect;
        }

        /// <summary>
        /// 只圆两条「外端」边的圆角矩形：柱子靠基线的一侧保持直角，视觉上才是从基线长出来的。
        /// </summary>
        /// <param name="bounds">矩形。</param>
        /// <param name="radius">圆角半径。</param>
        /// <param name="roundTop">上端两角是否圆。</param>
        /// <param name="roundBottom">下端两角是否圆。</param>
        public static Geometry RoundRectEnds(Rect bounds, double radius, bool roundTop, bool roundBottom)
        {
            double max = Math.Min(bounds.Width, bounds.Height) / 2;
            double r = radius <= 0 ? 0 : (radius > max ? max : radius);
            if (r <= 0 || (roundTop && roundBottom))
            {
                return RoundRect(bounds, r);
            }

            var figure = new PathFigure { IsClosed = true, IsFilled = true };
            double x = bounds.Left;
            double y = bounds.Top;
            double w = bounds.Width;
            double h = bounds.Height;
            if (roundTop)
            {
                figure.StartPoint = new Point(x, y + h);
                figure.Segments.Add(new LineSegment(new Point(x, y + r), true));
                figure.Segments.Add(new ArcSegment(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(x + w - r, y), true));
                figure.Segments.Add(new ArcSegment(new Point(x + w, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(x + w, y + h), true));
            }
            else
            {
                figure.StartPoint = new Point(x, y);
                figure.Segments.Add(new LineSegment(new Point(x + w, y), true));
                figure.Segments.Add(new LineSegment(new Point(x + w, y + h - r), true));
                figure.Segments.Add(new ArcSegment(new Point(x + w - r, y + h), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(x + r, y + h), true));
                figure.Segments.Add(new ArcSegment(new Point(x, y + h - r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
            }

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            geometry.Freeze();
            return geometry;
        }

        /// <summary>点标记形状；<paramref name="radius" /> 为外接半径。</summary>
        public static Geometry Symbol(FluentChartSymbol symbol, Point center, double radius)
        {
            double r = radius <= 0 ? 1 : radius;
            switch (symbol)
            {
                case FluentChartSymbol.Square:
                    return RoundRect(new Rect(center.X - r, center.Y - r, r * 2, r * 2), 0);
                case FluentChartSymbol.Triangle:
                    return Polygon(center, r, 3, -90);
                case FluentChartSymbol.Diamond:
                    return Polygon(center, r, 4, 0);
                case FluentChartSymbol.Cross:
                case FluentChartSymbol.None:
                case FluentChartSymbol.Default:
                case FluentChartSymbol.Circle:
                default:
                    if (symbol == FluentChartSymbol.Cross)
                    {
                        var group = new GeometryGroup();
                        group.Children.Add(new LineGeometry(new Point(center.X - r, center.Y - r), new Point(center.X + r, center.Y + r)));
                        group.Children.Add(new LineGeometry(new Point(center.X - r, center.Y + r), new Point(center.X + r, center.Y - r)));
                        group.Freeze();
                        return group;
                    }

                    var ellipse = new EllipseGeometry(center, r, r);
                    ellipse.Freeze();
                    return ellipse;
            }
        }

        /// <summary>正多边形（边数 3 以上），<paramref name="startDegrees" /> 决定第一个顶点的朝向。</summary>
        public static Geometry Polygon(Point center, double radius, int sides, double startDegrees)
        {
            int n = sides < 3 ? 3 : sides;
            var figure = new PathFigure { IsClosed = true, IsFilled = true };
            var points = new PointCollection();
            for (int i = 0; i < n; i++)
            {
                double angle = (startDegrees + 360.0 * i / n) * Math.PI / 180.0;
                points.Add(new Point(center.X + Math.Cos(angle) * radius, center.Y + Math.Sin(angle) * radius));
            }

            figure.StartPoint = points[0];
            for (int i = 1; i < points.Count; i++)
            {
                figure.Segments.Add(new LineSegment(points[i], true));
            }

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            geometry.Freeze();
            return geometry;
        }

        /// <summary>扇形路径（GDI+ 那套「起点角 + 扫角」的语义，顺时针为正，WPF 角度制几何手写）。</summary>
        public static Geometry PieSlice(Point center, double outerRadius, double innerRadius, double startDegrees, double sweepDegrees)
        {
            double sweep = sweepDegrees;
            if (sweep <= 0)
            {
                return new PathGeometry();
            }

            if (sweep >= 360)
            {
                sweep = 359.99;
            }

            double end = startDegrees + sweep;
            bool large = sweep > 180;
            Point o0 = Polar(center, outerRadius, startDegrees);
            Point o1 = Polar(center, outerRadius, end);

            var figure = new PathFigure { IsClosed = innerRadius <= 0, IsFilled = true };
            if (innerRadius <= 0)
            {
                figure.StartPoint = center;
                figure.Segments.Add(new LineSegment(o0, true));
                figure.Segments.Add(new ArcSegment(o1, new Size(outerRadius, outerRadius), 0, large, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(center, true));
            }
            else
            {
                double ri = Math.Min(innerRadius, outerRadius - 0.5);
                if (ri < 0)
                {
                    ri = 0;
                }

                Point i0 = Polar(center, ri, startDegrees);
                Point i1 = Polar(center, ri, end);
                figure.StartPoint = o0;
                figure.Segments.Add(new ArcSegment(o1, new Size(outerRadius, outerRadius), 0, large, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(i1, true));
                figure.Segments.Add(new ArcSegment(i0, new Size(ri, ri), 0, large, SweepDirection.Counterclockwise, true));
            }

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            geometry.Freeze();
            return geometry;
        }

        /// <summary>极坐标点：角度制，0 度指向右、顺时针为正（与 WPF 的屏幕坐标一致）。</summary>
        public static Point Polar(Point center, double radius, double degrees)
        {
            double radians = degrees * Math.PI / 180.0;
            return new Point(center.X + Math.Cos(radians) * radius, center.Y + Math.Sin(radians) * radius);
        }

        /// <summary>把角度折到 [0,360)。</summary>
        public static double NormalizeAngle(double degrees)
        {
            double value = degrees % 360.0;
            return value < 0 ? value + 360.0 : value;
        }

        /// <summary>点是否落在给定扇环内（含角度与半径两段判定），饼图与旭日的命中都用它。</summary>
        public static bool InSlice(Point center, double innerRadius, double outerRadius, double startDegrees, double sweepDegrees, Point hit)
        {
            double dx = hit.X - center.X;
            double dy = hit.Y - center.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance > outerRadius || distance < innerRadius)
            {
                return false;
            }

            if (sweepDegrees >= 360)
            {
                return true;
            }

            double angle = NormalizeAngle(Math.Atan2(dy, dx) * 180.0 / Math.PI);
            double start = NormalizeAngle(startDegrees);
            double end = start + sweepDegrees;
            if (end <= 360)
            {
                return angle >= start && angle <= end;
            }

            return angle >= start || angle <= end - 360;
        }

        /// <summary>夹取，顺便把非有限值挡掉：宿主塞 NaN 进来时退到 <paramref name="fallback" />。</summary>
        public static double Bound(double value, double floor, double ceil, double fallback)
        {
            if (!ChartScale.IsFinite(value))
            {
                return fallback;
            }

            if (value < floor)
            {
                return floor;
            }

            return value > ceil ? ceil : value;
        }

        /// <summary>缓动：先快后慢的 cubic-out，入场动画两端共用同一条曲线。</summary>
        public static double EaseOutCubic(double t)
        {
            if (t <= 0)
            {
                return 0;
            }

            if (t >= 1)
            {
                return 1;
            }

            double inv = 1 - t;
            return 1 - inv * inv * inv;
        }
    }

    /// <summary>
    /// 图表取色。序列色板、网格、轴文字、色阶、涨跌色都从这里出，两套主题各一份取值。
    /// <para>不进 <c>FluentPalette</c>：那份令牌表由 <c>tools/gen_palette.py</c> 从蓝本源码生成，
    /// 图表色属本库特有，先在本地成表，将来蓝本补上同名令牌再回收。</para>
    /// </summary>
    internal static class ChartPalette
    {
        // 三号位由 WinUI 标准金 #B59F49 压深到 #9C8738：前者对白底对比度只有 2.58:1，过不了图表族的 3:1 门禁
        private static readonly Color[] LightSeries = Parse(new string[]
        {
            "#0067C5", "#3E8E7E", "#9C8738", "#8A6FB0", "#0099BC", "#E3008C", "#CA5010", "#498205"
        });

        private static readonly Color[] DarkSeries = Parse(new string[]
        {
            "#4CC2FF", "#6FD3C4", "#E8CE7A", "#B79BE0", "#4CC9E8", "#FF6FB5", "#F0824A", "#8FD14F"
        });

        private static readonly Color[] SequentialRamp = Parse(new string[]
        {
            "#EDF5FD", "#8FC4EE", "#2B7BDD", "#0F5EAA"
        });

        private static readonly Color[] SequentialLightRamp = Parse(new string[]
        {
            "#FFFFFF", "#CFE6FA", "#7FB7EA", "#3D8BD1"
        });

        private static readonly Color[] DivergingRamp = Parse(new string[]
        {
            "#2B7BDD", "#8FC4EE", "#F2F2F2", "#F3B18A", "#CA5010"
        });

        private static Color[] Parse(string[] hex)
        {
            var colors = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++)
            {
                colors[i] = (Color)ColorConverter.ConvertFromString(hex[i]);
            }

            return colors;
        }

        /// <summary>第 <paramref name="index" /> 条序列的默认色（0 基，循环取）。0 号跟随主题强调色。</summary>
        public static Color Series(int index, bool dark)
        {
            int i = index < 0 ? 0 : index % 8;
            if (i == 0)
            {
                Color accent = Theming.ApplicationThemeManager.Palette.AccentFillDefault;
                return ChartScale.IsFinite(accent.A) && accent.A > 0 ? accent : (dark ? LightSeries[0] : LightSeries[0]);
            }

            Color[] table = dark ? DarkSeries : LightSeries;
            return table[i];
        }

        /// <summary>序列默认线型：前 8 条实线，往后每 8 条循环一次线型，避免同色同形。</summary>
        public static FluentChartDash SeriesDash(int index)
        {
            if (index < 8)
            {
                return FluentChartDash.Solid;
            }

            switch ((index - 8) % 4)
            {
                case 1:
                    return FluentChartDash.Dot;
                case 2:
                    return FluentChartDash.DashDot;
                default:
                    return FluentChartDash.Dash;
            }
        }

        private static readonly Color MarketRed = (Color)ColorConverter.ConvertFromString("#D13438");
        private static readonly Color MarketGreen = (Color)ColorConverter.ConvertFromString("#107C41");

        /// <summary>
        /// K 线涨色：中文文化红涨，其它绿涨（宿主显式覆写前按 <c>CultureInfo.CurrentUICulture</c> 取）。
        /// </summary>
        public static bool RisingIsRed
        {
            get
            {
                string lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return string.Equals(lang, "zh", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>K 线涨色默认值。</summary>
        public static Color Rising(bool dark)
        {
            return RisingIsRed ? MarketRed : MarketGreen;
        }

        /// <summary>K 线跌色默认值。</summary>
        public static Color Falling(bool dark)
        {
            return RisingIsRed ? MarketGreen : MarketRed;
        }

        /// <summary>连续色带：按 0..1 在停靠点之间做 sRGB 分量线性插值。</summary>
        public static Color Ramp(FluentChartRamp ramp, Color[] custom, double t)
        {
            Color[] stops;
            switch (ramp)
            {
                case FluentChartRamp.Custom:
                    stops = custom != null && custom.Length >= 2 ? custom : SequentialRamp;
                    break;
                case FluentChartRamp.SequentialLight:
                    stops = SequentialLightRamp;
                    break;
                case FluentChartRamp.Diverging:
                    stops = DivergingRamp;
                    break;
                default:
                    stops = SequentialRamp;
                    break;
            }

            double u = t < 0 ? 0 : (t > 1 ? 1 : t);
            double scaled = u * (stops.Length - 1);
            int i = (int)Math.Floor(scaled);
            if (i >= stops.Length - 1)
            {
                return stops[stops.Length - 1];
            }

            double f = scaled - i;
            return Blend(stops[i], stops[i + 1], f);
        }

        /// <summary>两个颜色按 <paramref name="mix" /> 混合（0 取前者，1 取后者）。</summary>
        public static Color Blend(Color a, Color b, double mix)
        {
            double f = mix < 0 ? 0 : (mix > 1 ? 1 : mix);
            return Color.FromArgb(
                (byte)Round(a.A * (1 - f) + b.A * f),
                (byte)Round(a.R * (1 - f) + b.R * f),
                (byte)Round(a.G * (1 - f) + b.G * f),
                (byte)Round(a.B * (1 - f) + b.B * f));
        }

        private static double Round(double value)
        {
            return Math.Floor(value + 0.5);
        }

        /// <summary>按 alpha 覆写一层色。</summary>
        public static Color WithAlpha(Color color, byte alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        /// <summary>相对亮度（WCAG 2.x 口径），用于「深底白字 / 浅底黑字」的自动取色与对比度门禁。</summary>
        public static double Luminance(Color color)
        {
            return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
        }

        private static double Channel(byte value)
        {
            double s = value / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        /// <summary>两色的 WCAG 对比度（1..21）。</summary>
        public static double Contrast(Color a, Color b)
        {
            double la = Luminance(a);
            double lb = Luminance(b);
            double lighter = la > lb ? la : lb;
            double darker = la > lb ? lb : la;
            return (lighter + 0.05) / (darker + 0.05);
        }

        /// <summary>底色上该用亮字还是暗字：对比度取高的一边。</summary>
        public static Color TextOver(Color background, Color light, Color dark)
        {
            return Contrast(background, light) >= Contrast(background, dark) ? light : dark;
        }
    }

    /// <summary>
    /// 命中结果。各引擎复用同一个结构：用不到的槽位置 -1。
    /// </summary>
    internal struct ChartHit
    {
        /// <summary>命中的序列下标，-1 表示没有。</summary>
        public int SeriesIndex;

        /// <summary>命中的点下标（同槽位触发时为槽位下标），-1 表示没有。</summary>
        public int PointIndex;

        /// <summary>命中的格子序号（热力图）或扇区 / 节点序号，-1 表示没有。</summary>
        public int ItemIndex;

        /// <summary>命中的链路序号（桑基），-1 表示没有。</summary>
        public int LinkIndex;

        /// <summary>同一槽位下的多序列命中集合（tooltip 的轴触发用），可为空。</summary>
        public List<int> ColumnSeries;

        /// <summary>是否命中了任何可提示的对象。</summary>
        public bool HasTarget
        {
            get { return SeriesIndex >= 0 || ItemIndex >= 0 || LinkIndex >= 0; }
        }

        public static ChartHit None
        {
            get
            {
                var hit = new ChartHit();
                hit.SeriesIndex = -1;
                hit.PointIndex = -1;
                hit.ItemIndex = -1;
                hit.LinkIndex = -1;
                return hit;
            }
        }
    }

    /// <summary>
    /// 数字与文案格式化。刻意不做单位缩写（<c>1.2万</c> / <c>1.2M</c> 是本地化陷阱），
    /// 大数只做千分位分组。
    /// </summary>
    internal static class ChartFormat
    {
        /// <summary>
        /// 按宿主给的格式串出文本：空串或单独的 <c>{}</c> 走自适应（千分位 + 最多两位小数，整数不带小数点）；
        /// 含 <c>{0}</c> 的按 <c>string.Format</c> 展开；其余当成数字格式串（如 <c>N0</c>、<c>0.00</c>）。
        /// </summary>
        public static string Value(double value, string format)
        {
            if (!ChartScale.IsFinite(value))
            {
                return "-";
            }

            if (string.IsNullOrEmpty(format) || format == "{}")
            {
                return Auto(value);
            }

            if (format.IndexOf("{0", StringComparison.Ordinal) >= 0)
            {
                try
                {
                    return string.Format(CultureInfo.CurrentCulture, format, value);
                }
                catch (FormatException)
                {
                    return Auto(value);
                }
                catch (IndexOutOfRangeException)
                {
                    return Auto(value);
                }
            }

            try
            {
                return value.ToString(format, CultureInfo.CurrentCulture);
            }
            catch (FormatException)
            {
                return Auto(value);
            }
        }

        /// <summary>自适应数字串：绝对值越大小数位越少，千分位分组。</summary>
        public static string Auto(double value)
        {
            double abs = Math.Abs(value);
            int digits;
            if (abs >= 100)
            {
                digits = 0;
            }
            else if (abs >= 1)
            {
                digits = 2;
            }
            else if (abs >= 0.01)
            {
                digits = 3;
            }
            else if (abs == 0)
            {
                digits = 0;
            }
            else
            {
                digits = 4;
            }

            string pattern = digits == 0 ? "#,##0" : "#,##0." + new string('0', digits);
            return value.ToString(pattern, CultureInfo.CurrentCulture);
        }

        /// <summary>百分比：0..1 的比例出「12.3%」。</summary>
        public static string Percent(double ratio)
        {
            if (!ChartScale.IsFinite(ratio))
            {
                return "-";
            }

            return (ratio * 100).ToString("#,##0.##", CultureInfo.CurrentCulture) + "%";
        }
    }
}
