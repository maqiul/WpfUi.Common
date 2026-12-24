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
    /// 翻页时钟（split-flap）：每一位数字是一张卡片，数值变化时上半页往下折。
    /// 对应 WinformUi 的 <c>FluentFlipClock</c>。可用 <see cref="Time"/> 驱动倒计时等非系统时钟场景。
    /// <para>
    /// 绘制走 <see cref="OnRender"/>，取色来自主题调色板，构造时调用
    /// <see cref="ApplicationThemeManager.EnsureInstalled"/> 并在 <see cref="ApplicationThemeManager.ThemeChanged"/> 上重绘。
    /// </para>
    /// <para>
    /// WPF 化的取舍：蓝本的两张 WinForms <c>Timer</c> 换成 <see cref="DispatcherTimer"/>
    /// （<see cref="SystemTickMilliseconds"/> 走字、<see cref="FlipTickMilliseconds"/> 推进折页动画，
    /// 折页是逐帧自绘的几何形，没法交给 Storyboard）；蓝本的 <c>CardBackColor / CardForeColor</c>
    /// 用 <c>Color.Empty</c> 表示「跟随主题」，这里改为 WPF 习惯的 <see cref="Brush"/> 属性
    /// <see cref="CardBackground"/> / <see cref="CardForeground"/>，留空（null）即跟随主题；
    /// 蓝本按 DPI 缩放像素，这里全部用 DIP，故不再 <c>Scale()</c>。
    /// </para>
    /// <para>
    /// 计时器生命周期：两张表都只在「已加载 + 可见 + 启用」且确有内容要动时运行，
    /// <c>Unloaded</c> 时一律停表并退订主题事件，藏在画廊页后不会继续走字。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TimeChanged")]
    [DefaultProperty("Time")]
    [Description("Fluent 翻页时钟，数字卡片在上下一页折下时换字。")]
    public class FluentFlipClock : Control
    {
        /// <summary>跟随系统时钟时的走字间隔（毫秒），与蓝本一致。</summary>
        public const int SystemTickMilliseconds = 1000;

        /// <summary>推进折页动画的刷新间隔（毫秒），对应蓝本的 <c>TickInterval</c>。</summary>
        public const int FlipTickMilliseconds = 15;

        /// <summary>最多承载的数字位数（时 / 分 / 秒各两位，对应蓝本的 <c>MaximumDigits</c>）。</summary>
        public const int MaximumDigits = 8;

        /// <summary>未给定约束时申请的默认宽（对齐蓝本的 <c>Size = 320x92</c>）。</summary>
        public const double PreferredWidth = 320;

        /// <summary>未给定约束时申请的默认高（对齐蓝本的 <c>Size = 320x92</c>）。</summary>
        public const double PreferredHeight = 92;

        /// <summary>单张数字卡的最小宽高（DIP），对应蓝本的 <c>16 x 24</c> 下限。</summary>
        public const double MinimumDigitWidth = 16;

        /// <summary>单张数字卡的最小高（DIP），对应蓝本的 <c>16 x 24</c> 下限。</summary>
        public const double MinimumDigitHeight = 24;

        private static readonly TimeSpan SystemTick = TimeSpan.FromMilliseconds(SystemTickMilliseconds);
        private static readonly TimeSpan FlipTick = TimeSpan.FromMilliseconds(FlipTickMilliseconds);

        private static readonly SolidColorBrush DarkInk = Freeze(new SolidColorBrush(Color.FromRgb(24, 24, 24)));

        private readonly DispatcherTimer _systemTimer;
        private readonly DispatcherTimer _flipTimer;
        private readonly int[] _shown = new int[MaximumDigits];
        private readonly int[] _target = new int[MaximumDigits];
        private readonly double[] _progress = new double[MaximumDigits];
        private readonly DateTime[] _started = new DateTime[MaximumDigits];
        private readonly int[] _lastDigits = new int[MaximumDigits];
        private readonly SolidColorBrush _shadeBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        private bool _updatingFromClock;

        /// <summary>创建翻页时钟。</summary>
        public FluentFlipClock()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;

            for (int i = 0; i < MaximumDigits; i++)
            {
                _shown[i] = -1;
                _progress[i] = 1d;
                _lastDigits[i] = -1;
            }

            _systemTimer = new DispatcherTimer { Interval = SystemTick };
            _systemTimer.Tick += new EventHandler(OnSystemTick);
            _flipTimer = new DispatcherTimer { Interval = FlipTick };
            _flipTimer.Tick += new EventHandler(OnFlipTick);

            SyncToSystemTime();

            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                SyncToSystemTime();
                UpdateSystemTimer();
                ApplyTime();
            };
            Unloaded += delegate
            {
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                _systemTimer.Stop();
                _flipTimer.Stop();
                SettleFlip();
            };
            IsVisibleChanged += delegate { UpdateSystemTimer(); };
            IsEnabledChanged += delegate { UpdateSystemTimer(); InvalidateVisual(); };
        }

        /// <summary>卡片上的数字发生变化时触发，对应蓝本的 <c>TimeChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("显示的时间发生变化时触发。")]
        public event EventHandler TimeChanged;

        /// <summary>
        /// 卡片显示的时间。默认跟随系统时钟；由代码赋值即脱离系统时钟（蓝本语义），
        /// 计时器自己写入的值不算赋值。
        /// </summary>
        [Category("Fluent UI")]
        [Description("卡片显示的时间；赋值后不再跟随系统时钟。")]
        public static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
            "Time",
            typeof(DateTime),
            typeof(FluentFlipClock),
            new FrameworkPropertyMetadata(DateTime.Now, FrameworkPropertyMetadataOptions.AffectsRender, OnTimeChanged));

        /// <summary>卡片显示的时间，见 <see cref="TimeProperty"/>。</summary>
        public DateTime Time
        {
            get { return (DateTime)GetValue(TimeProperty); }
            set { SetValue(TimeProperty, value); }
        }

        /// <summary>卡片是否跟随 <see cref="DateTime.Now"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否跟随系统时钟。")]
        public static readonly DependencyProperty UseSystemTimeProperty = DependencyProperty.Register(
            "UseSystemTime",
            typeof(bool),
            typeof(FluentFlipClock),
            new FrameworkPropertyMetadata(true, OnUseSystemTimeChanged));

        /// <summary>是否跟随系统时钟，见 <see cref="UseSystemTimeProperty"/>。</summary>
        public bool UseSystemTime
        {
            get { return (bool)GetValue(UseSystemTimeProperty); }
            set { SetValue(UseSystemTimeProperty, value); }
        }

        /// <summary>是否显示「秒」这一对卡片；关掉后位数从六位缩到四位。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示秒位卡片。")]
        public static readonly DependencyProperty ShowSecondsProperty = DependencyProperty.Register(
            "ShowSeconds",
            typeof(bool),
            typeof(FluentFlipClock),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnDigitLayoutChanged));

        /// <summary>是否显示秒位卡片，见 <see cref="ShowSecondsProperty"/>。</summary>
        public bool ShowSeconds
        {
            get { return (bool)GetValue(ShowSecondsProperty); }
            set { SetValue(ShowSecondsProperty, value); }
        }

        /// <summary>小时位跑 00-23 还是 12-1 / 01-12；关掉后右侧补一段 AM / PM。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否使用 24 小时制。")]
        public static readonly DependencyProperty Is24HourProperty = DependencyProperty.Register(
            "Is24Hour",
            typeof(bool),
            typeof(FluentFlipClock),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnDigitLayoutChanged));

        /// <summary>是否 24 小时制，见 <see cref="Is24HourProperty"/>。</summary>
        public bool Is24Hour
        {
            get { return (bool)GetValue(Is24HourProperty); }
            set { SetValue(Is24HourProperty, value); }
        }

        /// <summary>单张数字卡的宽高（DIP），默认 46 x 66，分别不小于 16 与 24。</summary>
        [Category("Fluent UI")]
        [DefaultValue(typeof(Size), "46, 66")]
        [Description("单张数字卡的宽高（DIP）。")]
        public static readonly DependencyProperty DigitSizeProperty = DependencyProperty.Register(
            "DigitSize",
            typeof(Size),
            typeof(FluentFlipClock),
            new FrameworkPropertyMetadata(new Size(46, 66),
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                null, CoerceDigitSize));

        /// <summary>单张数字卡的宽高，见 <see cref="DigitSizeProperty"/>。</summary>
        public Size DigitSize
        {
            get { return (Size)GetValue(DigitSizeProperty); }
            set { SetValue(DigitSizeProperty, value); }
        }

        /// <summary>一页折下去耗时多少毫秒，0 表示直接换字不动画。</summary>
        [Category("Fluent UI")]
        [DefaultValue(320)]
        [Description("折页动画时长（毫秒），0 表示瞬切。")]
        public static readonly DependencyProperty FlipDurationProperty = DependencyProperty.Register(
            "FlipDuration",
            typeof(int),
            typeof(FluentFlipClock),
            new PropertyMetadata(320, OnFlipDurationChanged, CoerceNonNegative));

        /// <summary>折页动画时长（毫秒），见 <see cref="FlipDurationProperty"/>。</summary>
        public int FlipDuration
        {
            get { return (int)GetValue(FlipDurationProperty); }
            set { SetValue(FlipDurationProperty, value); }
        }

        /// <summary>
        /// 卡片表面画刷；留空（null）跟随主题的强填充令牌，
        /// 对应蓝本的 <c>CardBackColor = Color.Empty</c>，深浅色主题下都能与页面拉开对比。
        /// </summary>
        [Category("Fluent UI")]
        [Description("卡片表面画刷，null 表示跟随主题。")]
        public static readonly DependencyProperty CardBackgroundProperty = DependencyProperty.Register(
            "CardBackground",
            typeof(Brush),
            typeof(FluentFlipClock),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>卡片表面画刷，见 <see cref="CardBackgroundProperty"/>。</summary>
        public Brush CardBackground
        {
            get { return GetValue(CardBackgroundProperty) as Brush; }
            set { SetValue(CardBackgroundProperty, value); }
        }

        /// <summary>数字画刷；留空（null）跟随主题，并按卡片合成后的亮度自动选深 / 浅墨色。</summary>
        [Category("Fluent UI")]
        [Description("数字画刷，null 表示跟随主题。")]
        public static readonly DependencyProperty CardForegroundProperty = DependencyProperty.Register(
            "CardForeground",
            typeof(Brush),
            typeof(FluentFlipClock),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>数字画刷，见 <see cref="CardForegroundProperty"/>。</summary>
        public Brush CardForeground
        {
            get { return GetValue(CardForegroundProperty) as Brush; }
            set { SetValue(CardForegroundProperty, value); }
        }

        /// <summary>当前要显示的位数（时 / 分各两位，加上可选的秒），供宿主估算宽度。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int DigitCount
        {
            get { return ShowSeconds ? 6 : 4; }
        }

        /// <summary>是否正在折页。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsFlipping
        {
            get { return _flipTimer.IsEnabled; }
        }

        /// <summary>
        /// 有限约束下按约束报尺寸（卡片居中绘制，父级给小了指望不上——WPF 的控件默认不裁，
        /// 越界卡片靠 <see cref="OnRender"/> 里的自裁剪收边，绝不报无限尺寸），
        /// 无限约束下退回蓝本的默认 320x92 与内容自然宽取大者。
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size card = DigitSize;
            double width = double.IsInfinity(availableSize.Width)
                ? Math.Max(PreferredWidth, NaturalWidth())
                : Math.Max(0, availableSize.Width);
            double height = double.IsInfinity(availableSize.Height)
                ? Math.Max(PreferredHeight, card.Height)
                : Math.Max(0, availableSize.Height);
            return new Size(width, height);
        }

        /// <summary>画一叠翻页卡片、冒号分隔点，以及 12 小时制下的 AM / PM。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                int[] digits = CurrentDigits();
                Size card = DigitSize;
                double width = card.Width;
                double height = card.Height;
                double gap = 4;
                double separator = 14;
                double total = digits.Length * width + separator * (digits.Length / 2 - 1) + (digits.Length - 1) * gap;
                if (!Is24Hour)
                {
                    total += 30;
                }

                double x = Math.Max(0, (ActualWidth - total) / 2);
                double y = Math.Max(0, (ActualHeight - height) / 2);
                for (int i = 0; i < digits.Length && i < MaximumDigits; i++)
                {
                    if (i > 0 && i % 2 == 0)
                    {
                        RenderSeparator(drawingContext, x + gap / 2, y, separator - gap, height);
                        x += separator;
                    }

                    RenderCard(drawingContext, new Rect(x, y, width, height), _shown[i], _target[i], _progress[i]);
                    x += width + gap;
                }

                if (!Is24Hour)
                {
                    RenderMeridiem(drawingContext, x, y, height);
                }
            }
        }

        /// <summary>一张卡片：静态上半 + 静态下半 + 正在折动的页片 + 折痕。</summary>
        private void RenderCard(DrawingContext drawingContext, Rect card, int shown, int target, double progress)
        {
            FluentPainting.FillRoundedRect(drawingContext, CardSurfaceBrush, card, 6);

            double half = Math.Max(1, card.Height / 2);
            bool folding = progress < 1d && shown >= 0 && target >= 0;
            RenderHalf(drawingContext, card, half, folding ? target : shown, true);
            // 页片摊平之前下半一直是旧数字，提前换成新数字就会和还在收拢的页片叠成两个字号。
            RenderHalf(drawingContext, card, half, shown, false);
            if (folding)
            {
                RenderFlap(drawingContext, card, half, shown, target, progress);
            }

            Pen crease = new Pen(FoldLineBrush, 1);
            drawingContext.DrawLine(crease,
                new Point(card.Left + 1, card.Top + half),
                new Point(card.Right - 1, card.Top + half));
        }

        /// <summary>卡片静止的一半：数字按整卡排版，再裁到该半区。</summary>
        private void RenderHalf(DrawingContext drawingContext, Rect card, double half, int digit, bool upper)
        {
            if (digit < 0)
            {
                return;
            }

            Rect area = upper
                ? new Rect(card.Left, card.Top, card.Width, half)
                : new Rect(card.Left, card.Top + half, card.Width, Math.Max(0, card.Height - half));
            RenderDigit(drawingContext, card, area, digit);
        }

        /// <summary>
        /// 折页的活动部分：前半程旧上半页向折痕收拢，后半程新下半页从折痕摊开，
        /// 数字跟着页片一起被压扁，卡片才读起来是一整张塑料片而不是两截。
        /// </summary>
        private void RenderFlap(DrawingContext drawingContext, Rect card, double half, int shown, int target, double progress)
        {
            bool first = progress < 0.5d;
            double share = first ? progress * 2d : (progress - 0.5d) * 2d;
            double height = first ? 1d - share : share;
            double flapHeight = Math.Max(1, half * height);
            Rect flap = first
                ? new Rect(card.Left, card.Top + half - flapHeight, card.Width, flapHeight)
                : new Rect(card.Left, card.Top + half, card.Width, flapHeight);

            // 页片上的数字始终按「整卡」排版、裁到上半区，再绕折痕纵向压缩：前半程是旧上半页向折痕收拢
            // （正缩放），后半程是同一页翻过去盖住下半（负缩放＝绕折痕镜像）。
            // 若后半程换成下半区的数字，就会在正常数字上再叠出一个「小一号」的副本。
            double scaleY = first ? Math.Max(0.02, height) : -Math.Max(0.02, height);
            drawingContext.PushTransform(new ScaleTransform(1d, scaleY,
                card.Left + card.Width / 2, card.Top + half));
            try
            {
                RenderHalf(drawingContext, card, half, first ? shown : target, true);
            }
            finally
            {
                drawingContext.Pop();
            }

            int shade = (int)Math.Round(110 * (1d - height));
            if (shade > 0)
            {
                // 每帧都要改 alpha，所以页片阴影用一把可变的私有画刷（冻结过的改不了颜色）
                _shadeBrush.Color = Color.FromArgb((byte)shade, 0, 0, 0);
                drawingContext.DrawRectangle(_shadeBrush, null, flap);
            }
        }

        /// <summary>把一位数字居中画在 layout 上，并裁到 clip 区域（折页时就是页片本身）。</summary>
        private void RenderDigit(DrawingContext drawingContext, Rect layout, Rect clip, int digit)
        {
            drawingContext.PushClip(new RectangleGeometry(clip));
            try
            {
                Brush ink = CardInkBrush;
                FormattedText text = FluentPainting.Text(digit.ToString(CultureInfo.InvariantCulture), ink,
                    FluentTypography.Text, Math.Max(6, layout.Height * 0.62), FontWeights.Bold,
                    Math.Max(1, layout.Width), TextAlignment.Center, this);
                FluentPainting.DrawCentered(drawingContext, text,
                    new Point(layout.X + layout.Width / 2, layout.Y + layout.Height / 2));
            }
            finally
            {
                drawingContext.Pop();
            }
        }

        /// <summary>两组数字之间的冒号：上下两颗圆点。</summary>
        private void RenderSeparator(DrawingContext drawingContext, double x, double y, double width, double height)
        {
            Brush brush = IsEnabled ? CardInkBrush : Palette.TextFillDisabledBrush;
            double dot = 5;
            double centreX = x + Math.Max(0, (width - dot) / 2) + dot / 2;
            double centreY = y + height / 2;
            // 两颗点关于卡片中线对称，间距 2 DIP，读起来才是冒号而不是错位的两个洞
            drawingContext.DrawEllipse(brush, null, new Point(centreX, centreY - dot / 2 - 2), dot / 2, dot / 2);
            drawingContext.DrawEllipse(brush, null, new Point(centreX, centreY + dot / 2 + 2), dot / 2, dot / 2);
        }

        /// <summary>12 小时制下贴在卡片右侧的 AM / PM。</summary>
        private void RenderMeridiem(DrawingContext drawingContext, double x, double y, double height)
        {
            string text = Time.Hour < 12 ? "AM" : "PM";
            Brush brush = IsEnabled ? Palette.TextFillSecondaryBrush : Palette.TextFillDisabledBrush;
            FormattedText formatted = FluentPainting.Text(text, brush, FluentTypography.Text,
                FluentTypography.BodySize, FontWeights.SemiBold, 30, TextAlignment.Left, this);
            drawingContext.DrawText(formatted, new Point(x + 4, y + Math.Max(0, (height - formatted.Height) / 2)));
        }

        private double NaturalWidth()
        {
            int count = DigitCount;
            Size card = DigitSize;
            double total = count * card.Width + 14 * (count / 2 - 1) + (count - 1) * 4;
            return Is24Hour ? total : total + 30;
        }

        /// <summary>时、分、秒拆成单个数字，高位在前。</summary>
        private int[] CurrentDigits()
        {
            int hour = Is24Hour ? Time.Hour : ((Time.Hour + 11) % 12) + 1;
            int count = DigitCount;
            int[] digits = new int[count];
            digits[0] = hour / 10 % 10;
            digits[1] = hour % 10;
            digits[2] = Time.Minute / 10 % 10;
            digits[3] = Time.Minute % 10;
            if (count > 4)
            {
                digits[4] = Time.Second / 10 % 10;
                digits[5] = Time.Second % 10;
            }

            return digits;
        }

        private void OnSystemTick(object sender, EventArgs e)
        {
            if (!UseSystemTime)
            {
                return;
            }

            SyncToSystemTime();
            ApplyTime();
        }

        /// <summary>把当前时间推进卡片：变了的那几位起折，其余保持不动；位数变化则整体对齐。</summary>
        private void ApplyTime()
        {
            int[] digits = CurrentDigits();
            bool changed = false;
            bool animating = false;
            for (int i = 0; i < MaximumDigits; i++)
            {
                int next = i < digits.Length ? digits[i] : -1;
                if (next != _lastDigits[i])
                {
                    changed = true;
                    _lastDigits[i] = next;
                }

                if (next < 0 || next == _shown[i])
                {
                    continue;
                }

                if (_shown[i] < 0 || FlipDuration == 0 || !IsAvailableForAnimation)
                {
                    _shown[i] = next;
                    _progress[i] = 1d;
                    continue;
                }

                _target[i] = next;
                _progress[i] = 0d;
                _started[i] = DateTime.UtcNow;
                animating = true;
            }

            if (animating)
            {
                _flipTimer.Start();
            }

            InvalidateVisual();
            if (changed)
            {
                RaiseTimeChanged();
            }
        }

        private void OnFlipTick(object sender, EventArgs e)
        {
            bool running = false;
            for (int i = 0; i < MaximumDigits; i++)
            {
                if (_progress[i] >= 1d)
                {
                    continue;
                }

                double elapsed = (DateTime.UtcNow - _started[i]).TotalMilliseconds;
                double t = FlipDuration <= 0 ? 1d : elapsed / FlipDuration;
                if (t >= 1d)
                {
                    _shown[i] = _target[i];
                    _progress[i] = 1d;
                }
                else
                {
                    // 三次缓出，与蓝本的 1-(1-t)^3 一致：卡片是「沉」下去而不是弹回来
                    _progress[i] = 1d - Math.Pow(1d - t, 3d);
                    running = true;
                }
            }

            InvalidateVisual();
            if (!running)
            {
                _flipTimer.Stop();
            }
        }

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

        private void UpdateSystemTimer()
        {
            _systemTimer.Stop();
            if (UseSystemTime && IsLoaded && IsVisible && IsEnabled)
            {
                _systemTimer.Start();
                return;
            }

            // 推进折页的定时器一停，进度就冻结在半路：卡片会永久留着一张没摊平的页片。
            // 所以凡是要停这个定时器（离屏、禁用、隐藏）的地方，都得先把页片落定。
            _flipTimer.Stop();
            SettleFlip();
        }

        /// <summary>把所有卡片直接落到目标数字，结束未走完的折页。</summary>
        private void SettleFlip()
        {
            bool settled = false;
            for (int i = 0; i < MaximumDigits; i++)
            {
                if (_progress[i] >= 1d)
                {
                    continue;
                }

                if (_target[i] >= 0)
                {
                    _shown[i] = _target[i];
                }

                _progress[i] = 1d;
                settled = true;
            }

            if (settled)
            {
                InvalidateVisual();
            }
        }

        private void ResetShown()
        {
            for (int i = 0; i < MaximumDigits; i++)
            {
                _shown[i] = -1;
                _progress[i] = 1d;
            }
        }

        private void RaiseTimeChanged()
        {
            EventHandler handler = TimeChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>卡片底色：显式给值优先，否则取主题的强填充令牌（半透明，叠在页面上自然合成）。</summary>
        private Brush CardSurfaceBrush
        {
            get { return CardBackground ?? Palette.ControlStrongFillDefaultBrush; }
        }

        /// <summary>
        /// 数字墨色：显式给值优先；否则照蓝本的做法，把卡片底色与页面底色先合成，
        /// 亮卡片配深墨、暗卡片配 <c>TextOnAccentPrimary</c>，深浅色主题都不会糊成一片。
        /// </summary>
        private Brush CardInkBrush
        {
            get
            {
                Brush explicitInk = CardForeground;
                if (explicitInk != null)
                {
                    return IsEnabled ? explicitInk : Fade(explicitInk, 0.47);
                }

                if (!IsEnabled)
                {
                    return Palette.TextFillDisabledBrush;
                }

                Color card = AccentColor.Blend(Palette.ControlStrongFillDefault, Backdrop);
                return AccentColor.Luminance(card) * 255d > 150d
                    ? DarkInk
                    : Palette.TextOnAccentPrimaryBrush;
            }
        }

        /// <summary>折痕用的细线颜色：跟着墨色走，压到约 47% 不透明度。</summary>
        private Brush FoldLineBrush
        {
            get
            {
                Brush ink = CardInkBrush;
                SolidColorBrush solid = ink as SolidColorBrush;
                if (solid == null)
                {
                    return ink;
                }

                Color color = solid.Color;
                return new SolidColorBrush(Color.FromArgb((byte)120, color.R, color.G, color.B));
            }
        }

        /// <summary>页面底色：往上找第一个不透明实色背景，找不到用主题的应用底色。</summary>
        private Color Backdrop
        {
            get
            {
                DependencyObject current = this;
                while (current != null)
                {
                    Control control = current as Control;
                    SolidColorBrush brush = control != null ? control.Background as SolidColorBrush : null;
                    if (brush != null && brush.Color.A == 255)
                    {
                        return brush.Color;
                    }

                    current = current is Visual
                        ? VisualTreeHelper.GetParent(current)
                        : LogicalTreeHelper.GetParent(current);
                }

                return ApplicationThemeManager.Palette.ApplicationBackground;
            }
        }

        private static Brush Fade(Brush brush, double opacity)
        {
            Brush clone = brush.Clone();
            clone.Opacity = opacity;
            return clone;
        }

        /// <summary>冻结画刷：静态复用的笔刷冻结后 WPF 不必再跟踪它的属性变化。</summary>
        private static SolidColorBrush Freeze(SolidColorBrush brush)
        {
            brush.Freeze();
            return brush;
        }

        private bool IsAvailableForAnimation
        {
            get { return IsLoaded && IsVisible && IsEnabled; }
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            return Math.Max(0, (int)baseValue);
        }

        private static object CoerceDigitSize(DependencyObject d, object baseValue)
        {
            Size size = (Size)baseValue;
            return new Size(FluentPainting.FiniteAtLeast(size.Width, MinimumDigitWidth),
                FluentPainting.FiniteAtLeast(size.Height, MinimumDigitHeight));
        }

        private static void OnTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentFlipClock clock = (FluentFlipClock)d;
            if (!clock._updatingFromClock && clock.UseSystemTime)
            {
                clock.UseSystemTime = false;
            }

            if (!clock._updatingFromClock)
            {
                clock.ApplyTime();
            }
        }

        private static void OnUseSystemTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentFlipClock clock = (FluentFlipClock)d;
            if ((bool)e.NewValue)
            {
                clock.SyncToSystemTime();
            }

            clock.UpdateSystemTimer();
            clock.ApplyTime();
        }

        private static void OnDigitLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentFlipClock clock = (FluentFlipClock)d;
            clock.ResetShown();
            clock.ApplyTime();
        }

        private static void OnFlipDurationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentFlipClock clock = (FluentFlipClock)d;
            if ((int)e.NewValue == 0)
            {
                clock._flipTimer.Stop();
                clock.ResetShown();
                clock.InvalidateVisual();
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        private static FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }
    }
}
