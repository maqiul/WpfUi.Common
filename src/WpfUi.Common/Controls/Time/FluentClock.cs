using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 模拟时钟表盘：指针跟随系统时钟，或跟随应用赋给 <see cref="Time"/> 的任意时刻，
    /// 表盘下方可选一行数字时间。对应 WinformUi 的 <c>FluentClock</c>（参考时钟的「表盘」半边）。
    /// <para>
    /// 绘制走 <see cref="OnRender"/>，取色全部来自主题调色板，构造时调用
    /// <see cref="ApplicationThemeManager.EnsureInstalled"/> 并在 <see cref="ApplicationThemeManager.ThemeChanged"/>
    /// 上重绘，因此切换深浅色主题时表盘会立即跟上。
    /// </para>
    /// <para>
    /// WPF 化的取舍：蓝本用 WinForms 的 <c>Timer</c>，这里换成 <see cref="DispatcherTimer"/>
    /// （与渲染同一线程，直接改依赖属性即可触发重绘）；蓝本的 <c>Size = 180x200</c> 与
    /// <c>Scale()</c> 设备缩放不再需要，DIP 即逻辑像素，尺寸改由 <see cref="MeasureOverride"/>
    /// 按父级给定的约束算出；蓝本的 <c>TabStop = false</c> 对应这里的 <see cref="UIElement.Focusable"/> = false；
    /// 蓝本的 <c>RingThickness</c> 是 int，这里按 WPF 的度量习惯改为 double。
    /// </para>
    /// <para>
    /// 计时器生命周期：<c>UseSystemTime</c> 为假、控件未加载、不可见或未启用时一律停表，
    /// 因此藏在画廊页后面或从可视树摘掉后不会继续走字；重新加载即自动恢复
    /// （主题订阅同样在 <c>Loaded</c> 挂、<c>Unloaded</c> 摘，不会泄漏）。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TimeChanged")]
    [DefaultProperty("Time")]
    [Description("Fluent 模拟时钟表盘，指针跟随系统时钟或赋值给它的时间，可选数字行。")]
    public class FluentClock : Control
    {
        /// <summary>跟随系统时钟时的走字间隔（毫秒），与蓝本的 <c>SystemTick</c> 一致。</summary>
        public const int SystemTickMilliseconds = 1000;

        /// <summary>秒针扫动时的刷新间隔（毫秒），与蓝本的 <c>SweepTick</c> 一致。</summary>
        public const int SweepTickMilliseconds = 60;

        /// <summary>未给定约束时申请的默认宽（对齐蓝本的 <c>Size = 180x200</c>）。</summary>
        public const double PreferredWidth = 180;

        /// <summary>未给定约束时申请的默认高（对齐蓝本的 <c>Size = 180x200</c>）。</summary>
        public const double PreferredHeight = 200;

        /// <summary>数字行为表盘保留的高度（DIP），对应蓝本的 <c>Scale(28)</c>。</summary>
        public const double DigitalReserved = 28;

        /// <summary>表盘的最小直径（DIP），对应蓝本的 <c>Scale(40)</c> 下限。</summary>
        public const double MinimumDiameter = 40;

        private static readonly TimeSpan SystemTick = TimeSpan.FromMilliseconds(SystemTickMilliseconds);
        private static readonly TimeSpan SweepTick = TimeSpan.FromMilliseconds(SweepTickMilliseconds);

        private readonly DispatcherTimer _timer;
        private bool _updatingFromClock;

        /// <summary>创建模拟时钟表盘。</summary>
        public FluentClock()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;

            _timer = new DispatcherTimer();
            _timer.Tick += new EventHandler(OnTick);
            SyncToSystemTime();

            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                SyncToSystemTime();
                UpdateTimer();
            };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; _timer.Stop(); };
            IsVisibleChanged += delegate { UpdateTimer(); };
            IsEnabledChanged += delegate { UpdateTimer(); InvalidateVisual(); };
        }

        /// <summary>显示的时间往前走了一格（走字或赋值）时触发，对应蓝本的 <c>TimeChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("显示的时间发生变化时触发。")]
        public event EventHandler TimeChanged;

        /// <summary>
        /// 指针所指的时间。默认跟随系统时钟；由代码赋值即脱离系统时钟（与蓝本语义一致），
        /// 计时器自己写入的值不算赋值。
        /// </summary>
        [Category("Fluent UI")]
        [Description("指针所指的时间；赋值后不再跟随系统时钟。")]
        public static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
            "Time",
            typeof(DateTime),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(DateTime.Now, FrameworkPropertyMetadataOptions.AffectsRender, OnTimeChanged));

        /// <summary>指针所指的时间，见 <see cref="TimeProperty"/>。</summary>
        public DateTime Time
        {
            get { return (DateTime)GetValue(TimeProperty); }
            set { SetValue(TimeProperty, value); }
        }

        /// <summary>指针是否跟随 <see cref="DateTime.Now"/>。为真时走字间隔按 <see cref="SweepSeconds"/> 决定。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否跟随系统时钟。")]
        public static readonly DependencyProperty UseSystemTimeProperty = DependencyProperty.Register(
            "UseSystemTime",
            typeof(bool),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnUseSystemTimeChanged));

        /// <summary>是否跟随系统时钟，见 <see cref="UseSystemTimeProperty"/>。</summary>
        public bool UseSystemTime
        {
            get { return (bool)GetValue(UseSystemTimeProperty); }
            set { SetValue(UseSystemTimeProperty, value); }
        }

        /// <summary>是否画秒针；关掉后走字也回到一秒一次。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示秒针。")]
        public static readonly DependencyProperty ShowSecondsProperty = DependencyProperty.Register(
            "ShowSeconds",
            typeof(bool),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnTimerShapeChanged));

        /// <summary>是否显示秒针，见 <see cref="ShowSecondsProperty"/>。</summary>
        public bool ShowSeconds
        {
            get { return (bool)GetValue(ShowSecondsProperty); }
            set { SetValue(ShowSecondsProperty, value); }
        }

        /// <summary>秒针是平滑扫过还是每秒跳一格；扫动时刷新间隔降到 <see cref="SweepTickMilliseconds"/> 毫秒。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("秒针是否平滑扫动而非每秒一跳。")]
        public static readonly DependencyProperty SweepSecondsProperty = DependencyProperty.Register(
            "SweepSeconds",
            typeof(bool),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnTimerShapeChanged));

        /// <summary>秒针是否扫动，见 <see cref="SweepSecondsProperty"/>。</summary>
        public bool SweepSeconds
        {
            get { return (bool)GetValue(SweepSecondsProperty); }
            set { SetValue(SweepSecondsProperty, value); }
        }

        /// <summary>是否在环内画出 12、3、6、9 四个数字。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示 12 / 3 / 6 / 9 数字。")]
        public static readonly DependencyProperty ShowNumeralsProperty = DependencyProperty.Register(
            "ShowNumerals",
            typeof(bool),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否显示四个方位数字，见 <see cref="ShowNumeralsProperty"/>。</summary>
        public bool ShowNumerals
        {
            get { return (bool)GetValue(ShowNumeralsProperty); }
            set { SetValue(ShowNumeralsProperty, value); }
        }

        /// <summary>是否在表盘下方把时间再写成一行数字。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否在表盘下方显示数字时间。")]
        public static readonly DependencyProperty ShowDigitalProperty = DependencyProperty.Register(
            "ShowDigital",
            typeof(bool),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnTimerShapeChanged));

        /// <summary>是否显示数字时间行，见 <see cref="ShowDigitalProperty"/>。</summary>
        public bool ShowDigital
        {
            get { return (bool)GetValue(ShowDigitalProperty); }
            set { SetValue(ShowDigitalProperty, value); }
        }

        /// <summary>数字行按 24 小时制（HH:mm）还是 12 小时制（hh:mm tt）书写。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("数字行是否使用 24 小时制。")]
        public static readonly DependencyProperty Is24HourProperty = DependencyProperty.Register(
            "Is24Hour",
            typeof(bool),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>数字行是否 24 小时制，见 <see cref="Is24HourProperty"/>。</summary>
        public bool Is24Hour
        {
            get { return (bool)GetValue(Is24HourProperty); }
            set { SetValue(Is24HourProperty, value); }
        }

        /// <summary>强调色外环的粗细（DIP），负值按 0 处理，0 即不画环。</summary>
        [Category("Fluent UI")]
        [DefaultValue(3.0)]
        [Description("外环粗细（DIP），0 表示不画环。")]
        public static readonly DependencyProperty RingThicknessProperty = DependencyProperty.Register(
            "RingThickness",
            typeof(double),
            typeof(FluentClock),
            new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNonNegative));

        /// <summary>外环粗细，见 <see cref="RingThicknessProperty"/>。</summary>
        public double RingThickness
        {
            get { return (double)GetValue(RingThicknessProperty); }
            set { SetValue(RingThicknessProperty, value); }
        }

        /// <summary>
        /// 表盘是个正方形，再加数字行预留的高度。父级给的是有限约束时按约束收，
        /// 无限约束（栈面板、Canvas）时退回 <see cref="PreferredWidth"/> / <see cref="PreferredHeight"/>，
        /// 绝不会把无限尺寸报回去。
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double reserved = ShowDigital ? DigitalReserved : 0;
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : Math.Max(0, availableSize.Width);
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : Math.Max(0, availableSize.Height);
            double diameter = Math.Max(MinimumDiameter, Math.Min(width, Math.Max(MinimumDiameter, height - reserved)));
            return new Size(diameter, diameter + reserved);
        }

        /// <summary>画表盘：外环、刻度、数字、指针，以及可选的数字行。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                double reserved = ShowDigital ? DigitalReserved : 0;
                double diameter = Math.Max(MinimumDiameter, Math.Min(ActualWidth, Math.Max(MinimumDiameter, ActualHeight - reserved)));
                Rect face = new Rect(
                    Math.Max(0, (ActualWidth - diameter) / 2),
                    Math.Max(0, (ActualHeight - reserved - diameter) / 2),
                    diameter,
                    diameter);

                RenderFace(drawingContext, face);
                if (ShowDigital)
                {
                    RenderDigital(drawingContext, face);
                }
            }
        }

        private void RenderFace(DrawingContext drawingContext, Rect face)
        {
            double inset = RingThickness + 6;
            Rect ring = new Rect(face.Left + inset / 2, face.Top + inset / 2, Math.Max(0, face.Width - inset), Math.Max(0, face.Height - inset));
            drawingContext.DrawEllipse(IsEnabled ? Palette.ControlAltFillSecondaryBrush : Palette.ControlAltFillDisabledBrush, null,
                new Point(ring.X + ring.Width / 2, ring.Y + ring.Height / 2), ring.Width / 2, ring.Height / 2);

            if (RingThickness > 0)
            {
                Rect stroke = new Rect(face.Left + RingThickness / 2, face.Top + RingThickness / 2,
                    Math.Max(0, face.Width - RingThickness), Math.Max(0, face.Height - RingThickness));
                drawingContext.DrawEllipse(null, new Pen(AccentInk, RingThickness),
                    new Point(stroke.X + stroke.Width / 2, stroke.Y + stroke.Height / 2), stroke.Width / 2, stroke.Height / 2);
            }

            Point centre = new Point(Math.Round(face.Left + face.Width / 2), Math.Round(face.Top + face.Height / 2));
            double radius = face.Width / 2 - RingThickness - 8;
            RenderTicks(drawingContext, centre, radius);
            if (ShowNumerals)
            {
                RenderNumerals(drawingContext, centre, radius);
            }

            RenderHands(drawingContext, centre, radius);
        }

        /// <summary>60 条刻度线，每 15 条（即四点方位）加粗并取主文字色。</summary>
        private void RenderTicks(DrawingContext drawingContext, Point centre, double radius)
        {
            Brush minor = IsEnabled ? Palette.TextFillTertiaryBrush : Palette.TextFillDisabledBrush;
            Brush major = IsEnabled ? Palette.TextFillPrimaryBrush : Palette.TextFillDisabledBrush;
            for (int i = 0; i < 60; i++)
            {
                bool quarter = i % 15 == 0;
                double angle = i * 6d * Math.PI / 180d;
                double inner = radius - (quarter ? 10 : 5);
                Point from = new Point(centre.X + Math.Sin(angle) * inner, centre.Y - Math.Cos(angle) * inner);
                Point to = new Point(centre.X + Math.Sin(angle) * radius, centre.Y - Math.Cos(angle) * radius);
                drawingContext.DrawLine(new Pen(quarter ? major : minor, quarter ? 2 : 1), from, to);
            }
        }

        /// <summary>12 / 3 / 6 / 9 四个方位数字，居中钉在刻度圈内。</summary>
        private void RenderNumerals(DrawingContext drawingContext, Point centre, double radius)
        {
            Brush ink = IsEnabled ? Palette.TextFillPrimaryBrush : Palette.TextFillDisabledBrush;
            double distance = radius - 20;
            string[] labels = { "12", "3", "6", "9" };
            for (int i = 0; i < labels.Length; i++)
            {
                double angle = i * 90d * Math.PI / 180d;
                Point anchor = new Point(centre.X + Math.Sin(angle) * distance, centre.Y - Math.Cos(angle) * distance);
                FormattedText text = FluentPainting.Text(labels[i], ink, FluentTypography.Text,
                    FluentTypography.BodySize, FontWeights.SemiBold, 32, TextAlignment.Center, this);
                FluentPainting.DrawCentered(drawingContext, text, anchor);
            }
        }

        /// <summary>时、分、秒三针加中心轴帽；秒针走强调色，且仅在 <see cref="SweepSeconds"/> 为真时带上毫秒。</summary>
        private void RenderHands(DrawingContext drawingContext, Point centre, double radius)
        {
            DateTime moment = Time;
            double seconds = moment.Second + (SweepSeconds ? moment.Millisecond / 1000d : 0d);
            double minutes = moment.Minute + seconds / 60d;
            double hours = (moment.Hour % 12) + minutes / 60d;

            Brush ink = IsEnabled ? Palette.TextFillPrimaryBrush : Palette.TextFillDisabledBrush;
            RenderHand(drawingContext, centre, hours / 12d * 360d, radius * 0.55, 5, ink);
            RenderHand(drawingContext, centre, minutes / 60d * 360d, radius * 0.8, 3.5, ink);
            if (ShowSeconds)
            {
                RenderHand(drawingContext, centre, seconds / 60d * 360d, radius * 0.9, 1.5, AccentInk);
            }

            drawingContext.DrawEllipse(ink, null, centre, 4, 4);
        }

        private void RenderHand(DrawingContext drawingContext, Point centre, double degrees, double length, double thickness, Brush brush)
        {
            double angle = degrees * Math.PI / 180d;
            Point tip = new Point(centre.X + Math.Sin(angle) * length, centre.Y - Math.Cos(angle) * length);
            // 尾巴反向拖出 16%，指针才不至于像三根图钉
            Point tail = new Point(centre.X - Math.Sin(angle) * length * 0.16, centre.Y + Math.Cos(angle) * length * 0.16);
            Pen pen = new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            drawingContext.DrawLine(pen, tail, tip);
        }

        /// <summary>表盘下方的数字行，字号取标题级，与蓝本的 <c>FluentTypography.Title</c> 对齐。</summary>
        private void RenderDigital(DrawingContext drawingContext, Rect face)
        {
            string format = Is24Hour
                ? (ShowSeconds ? "HH:mm:ss" : "HH:mm")
                : (ShowSeconds ? "hh:mm:ss tt" : "hh:mm tt");
            string text = Time.ToString(format, CultureInfo.CurrentCulture);
            Brush ink = IsEnabled ? Palette.TextFillPrimaryBrush : Palette.TextFillDisabledBrush;
            FormattedText formatted = FluentPainting.Text(text, ink, FluentTypography.Display,
                FluentTypography.TitleSize, FontWeights.Normal, Math.Max(1, ActualWidth), TextAlignment.Center, this);
            double top = Math.Round(face.Bottom) + 2 + Math.Max(0, (DigitalReserved - 2 - formatted.Height) / 2);
            FluentPainting.DrawCentered(drawingContext, formatted, new Point(ActualWidth / 2, top + formatted.Height / 2));
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!UseSystemTime)
            {
                return;
            }

            // 写入 Time 即触发 AffectsRender 与 TimeChanged，无需手工重绘
            SyncToSystemTime();
        }

        /// <summary>把显示值对齐到当前系统时间，且不当作「外部赋值」（不会关掉 <see cref="UseSystemTime"/>）。</summary>
        private void SyncToSystemTime()
        {
            if (!UseSystemTime)
            {
                return;
            }

            _updatingFromClock = true;
            try
            {
                Time = DateTime.Now;
            }
            finally
            {
                _updatingFromClock = false;
            }
        }

        /// <summary>按「跟随系统 + 已加载 + 可见 + 启用」四个条件决定走字表开停。</summary>
        private void UpdateTimer()
        {
            _timer.Stop();
            if (!UseSystemTime || !IsLoaded || !IsVisible || !IsEnabled)
            {
                return;
            }

            _timer.Interval = SweepSeconds && ShowSeconds ? SweepTick : SystemTick;
            _timer.Start();
        }

        private void RaiseTimeChanged()
        {
            EventHandler handler = TimeChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            // Math.Max 对 NaN 原样返回、正无穷照收，两者都会带进布局与绘制
            double value = (double)baseValue;
            return double.IsNaN(value) || double.IsInfinity(value) || value < 0 ? 0d : value;
        }

        private static void OnTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentClock clock = (FluentClock)d;
            if (!clock._updatingFromClock && clock.UseSystemTime)
            {
                // 蓝本语义：外部赋值即接管时钟，走字表只负责往这里灌值，自己不算赋值
                clock.UseSystemTime = false;
            }

            clock.RaiseTimeChanged();
        }

        private static void OnUseSystemTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentClock clock = (FluentClock)d;
            if ((bool)e.NewValue)
            {
                clock.SyncToSystemTime();
            }

            clock.UpdateTimer();
            clock.InvalidateVisual();
        }

        private static void OnTimerShapeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentClock clock = (FluentClock)d;
            clock.UpdateTimer();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        private Brush AccentInk
        {
            get { return IsEnabled ? Palette.AccentFillDefaultBrush : Palette.AccentFillDisabledBrush; }
        }

        private static FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }
    }
}
