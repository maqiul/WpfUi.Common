using System.Windows.Automation.Peers;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;
using MediaColor = System.Windows.Media.Color;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 取色器：色相 × 饱和度色块、明度条、Hex 输入与预览色块，
    /// 对应 WinformUi 的 <c>FluentColorPicker</c>（<c>FluentTimeColorPickers.cs</c> 后半段）。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>FluentControlBase</c> 自绘 + GDI+ 位图缓存）：
    /// <list type="bullet">
    /// <item><description><c>Size = 260,264</c> → <see cref="PreferredWidth"/> / <see cref="PreferredHeight"/>，由 <see cref="MeasureOverride"/> 给自然尺寸。</description></item>
    /// <item><description><c>Color</c> / <c>ColorChanged</c> / <c>OnColorChanged</c> → 同名依赖属性与事件；HSV 状态拆成 <see cref="Hue"/> / <see cref="Saturation"/> / <see cref="Value"/> 三个可绑定属性（蓝本里是三个私有字段）。</description></item>
    /// <item><description><c>SpectrumRect</c> / <c>ValueRect</c> / <c>SwatchRect</c> → 同名受保护算法，矩形取值逐条照搬（四边留 8、底部预留 104、明度条 16 高、色块 32×32）。</description></item>
    /// <item><description><c>_dragMode</c>（0 空闲 / 1 色块 / 2 明度条）→ 同值常量 <see cref="DragNone"/> / <see cref="DragSpectrum"/> / <see cref="DragValue"/>，配合 WPF 的鼠标捕获。</description></item>
    /// <item><description><c>BuildSpectrum</c> 的逐列竖向渐变 → <see cref="EnsureSpectrumColumns"/>，同样是「白 → 该列纯色」的竖向 <see cref="LinearGradientBrush"/>，但用相对坐标，尺寸变化不必重算（WPF 由合成器绘制，不再需要蓝本那套位图缓存）。</description></item>
    /// <item><description>内嵌 <c>TextBox</c>（MaxLength 7、Leave / Enter 提交）→ 模板部件 <see cref="PartHexBox"/> 上的 <see cref="FluentTextBox"/>，同样只在失焦与回车时提交，非法输入回退到当前色值。</description></item>
    /// <item><description><c>HsvToRgb</c> / <c>RgbToHsv</c> → 同名公开静态方法（蓝本是 internal），算法逐行照搬。</description></item>
    /// </list>
    /// 蓝本的取色范围只有 RGB（<c>Color</c> 恒为不透明），这里额外把设入颜色的 alpha 原样保留，
    /// 拖动色块与明度条不会把它抹掉；Hex 输入仍按蓝本只读写 <c>#RRGGBB</c> 六位。
    /// 蓝本没有浮层，也没有预设色板与「最近使用」，故此处不引入 Popup，也不凭空加这两块。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 取色器：色相/饱和度色块 + 明度条 + Hex 输入 + 预览色块。")]
    public class FluentColorPicker : Control
    {
        /// <summary>蓝本的默认宽度 260。</summary>
        public const double PreferredWidth = 260;

        /// <summary>蓝本的默认高度 264。</summary>
        public const double PreferredHeight = 264;

        /// <summary>模板里 Hex 输入框的部件名，样式未提供该部件时控件仍然可以拖动取色。</summary>
        public const string PartHexBox = "PART_HexBox";

        /// <summary>没有拖动的指针状态（蓝本 <c>_dragMode = 0</c>）。</summary>
        protected const int DragNone = 0;

        /// <summary>正在色块上拖动（蓝本 <c>_dragMode = 1</c>）。</summary>
        protected const int DragSpectrum = 1;

        /// <summary>正在明度条上拖动（蓝本 <c>_dragMode = 2</c>）。</summary>
        protected const int DragValue = 2;

        // 以下度量与蓝本的矩形算法一一对应
        private const double Edge = 8;
        private const double BottomReserved = 104;
        private const double ValueBarHeight = 16;
        private const double ValueBarTopOffset = 88;
        private const double SwatchSize = 32;
        private const double SwatchTopOffset = 56;
        private const double ValueBarCornerRadius = 8;
        private const double MarkerInnerRadius = 6;
        private const double MarkerOuterRadius = 7;
        private const double ThumbRadius = 8;
        private const int SpectrumColumns = 64;
        private const double HueStep = 1;
        private const double HueStepLarge = 10;
        private const double SaturationStep = 0.01;
        private const double SaturationStepLarge = 0.05;
        private const int HexLength = 7;

        private int _dragMode;
        private bool _updatingHex;
        private bool _syncing;
        private byte _alpha = 255;
        private FluentTextBox _hexBox;
        private Brush[] _spectrumColumns;

        static FluentColorPicker()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentColorPicker), new FrameworkPropertyMetadata(typeof(FluentColorPicker)));
            CursorProperty.OverrideMetadata(typeof(FluentColorPicker), new FrameworkPropertyMetadata(Cursors.Arrow));
        }

        /// <summary>创建取色器。</summary>
        public FluentColorPicker()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            IsEnabledChanged += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>当前颜色；HSV 三项变化会按蓝本的方式回写到不透明色上，设入颜色的 alpha 会被保留。可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("当前选中的颜色。")]
        public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
            "Color",
            typeof(MediaColor),
            typeof(FluentColorPicker),
            new FrameworkPropertyMetadata(
                MediaColor.FromRgb(255, 0, 0),
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender,
                OnColorPropertyChanged));

        /// <summary>当前颜色（蓝本同名属性）。</summary>
        public MediaColor Color
        {
            get { return (MediaColor)GetValue(ColorProperty); }
            set { SetValue(ColorProperty, value); }
        }

        /// <summary>色相，0..360（蓝本的 <c>_hue</c>）。可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("色相，取值 0 到 360。")]
        public static readonly DependencyProperty HueProperty = DependencyProperty.Register(
            "Hue",
            typeof(double),
            typeof(FluentColorPicker),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender, OnHsvPropertyChanged, CoerceHue));

        /// <summary>色相。</summary>
        public double Hue
        {
            get { return (double)GetValue(HueProperty); }
            set { SetValue(HueProperty, value); }
        }

        /// <summary>饱和度，0..1（蓝本的 <c>_saturation</c>）。可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("饱和度，取值 0 到 1。")]
        public static readonly DependencyProperty SaturationProperty = DependencyProperty.Register(
            "Saturation",
            typeof(double),
            typeof(FluentColorPicker),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender, OnHsvPropertyChanged, CoerceUnitRange));

        /// <summary>饱和度。</summary>
        public double Saturation
        {
            get { return (double)GetValue(SaturationProperty); }
            set { SetValue(SaturationProperty, value); }
        }

        /// <summary>明度，0..1（蓝本的 <c>_value</c>）。可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("明度，取值 0 到 1。")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(double),
            typeof(FluentColorPicker),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender, OnHsvPropertyChanged, CoerceUnitRange));

        /// <summary>明度。</summary>
        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>颜色变化后触发，命名与蓝本 <c>ColorChanged</c> 一致。</summary>
        [Category("Fluent UI")]
        [Description("颜色变化后触发。")]
        public event EventHandler ColorChanged;

        /// <summary>触发 <see cref="ColorChanged"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnColorChanged(EventArgs e)
        {
            EventHandler handler = ColorChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>色块矩形：四边留 8，底部留出明度条与色块（蓝本 <c>SpectrumRect</c>）。</summary>
        protected Rect SpectrumRect
        {
            get { return new Rect(Edge, Edge, Math.Max(0, ActualWidth - Edge * 2), Math.Max(0, ActualHeight - BottomReserved)); }
        }

        /// <summary>明度条矩形（蓝本 <c>ValueRect</c>）。</summary>
        protected Rect ValueRect
        {
            get { return new Rect(Edge, ActualHeight - ValueBarTopOffset, Math.Max(0, ActualWidth - Edge * 2), ValueBarHeight); }
        }

        /// <summary>预览色块矩形（蓝本 <c>SwatchRect</c>）。</summary>
        protected Rect SwatchRect
        {
            get { return new Rect(Edge, ActualHeight - SwatchTopOffset, SwatchSize, SwatchSize); }
        }

        /// <summary>当前拖动态：0 空闲、1 色块、2 明度条。</summary>
        protected int DragMode
        {
            get { return _dragMode; }
        }

        /// <summary>HSV 转 RGB，算法与蓝本 <c>HsvToRgb</c> 逐行一致（结果恒为不透明）。</summary>
        /// <param name="hue">色相，任意值都会被折到 0..360。</param>
        /// <param name="saturation">饱和度，0..1。</param>
        /// <param name="value">明度，0..1。</param>
        /// <returns>不透明的 RGB 颜色。</returns>
        public static MediaColor HsvToRgb(double hue, double saturation, double value)
        {
            double h = hue % 360.0;
            if (h < 0)
            {
                h += 360.0;
            }

            double c = value * saturation;
            double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
            double m = value - c;
            double r;
            double g;
            double b;

            if (h < 60)
            {
                r = c;
                g = x;
                b = 0;
            }
            else if (h < 120)
            {
                r = x;
                g = c;
                b = 0;
            }
            else if (h < 180)
            {
                r = 0;
                g = c;
                b = x;
            }
            else if (h < 240)
            {
                r = 0;
                g = x;
                b = c;
            }
            else if (h < 300)
            {
                r = x;
                g = 0;
                b = c;
            }
            else
            {
                r = c;
                g = 0;
                b = x;
            }

            return MediaColor.FromArgb(
                255,
                (byte)Math.Round(Clamp01(r + m) * 255),
                (byte)Math.Round(Clamp01(g + m) * 255),
                (byte)Math.Round(Clamp01(b + m) * 255));
        }

        /// <summary>RGB 转 HSV，算法与蓝本 <c>RgbToHsv</c> 逐行一致（alpha 不参与）。</summary>
        /// <param name="color">源颜色。</param>
        /// <param name="hue">色相，0..360。</param>
        /// <param name="saturation">饱和度，0..1。</param>
        /// <param name="value">明度，0..1。</param>
        public static void RgbToHsv(MediaColor color, out double hue, out double saturation, out double value)
        {
            double r = color.R / 255.0;
            double g = color.G / 255.0;
            double b = color.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;

            value = max;
            saturation = max == 0 ? 0 : delta / max;
            hue = 0;

            if (delta != 0)
            {
                if (max == r)
                {
                    hue = 60 * (((g - b) / delta) % 6);
                }
                else if (max == g)
                {
                    hue = 60 * (((b - r) / delta) + 2);
                }
                else
                {
                    hue = 60 * (((r - g) / delta) + 4);
                }
            }

            if (hue < 0)
            {
                hue += 360;
            }
        }

        /// <summary>把 Hex 文本（可省略 #，六位）解析成颜色，失败返回 false。</summary>
        /// <param name="text">待解析文本。</param>
        /// <param name="color">解析出的不透明颜色。</param>
        /// <returns>是否解析成功。</returns>
        public static bool TryParseHex(string text, out MediaColor color)
        {
            color = Colors.Transparent;
            string trimmed = (text ?? string.Empty).Trim().TrimStart('#');
            if (trimmed.Length != 6)
            {
                return false;
            }

            int rgb;
            if (!int.TryParse(trimmed, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))
            {
                return false;
            }

            color = MediaColor.FromRgb((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));
            return true;
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentColorPicker</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentColorPickerAutomationPeer(this);
        }

        /// <summary>应用模板：接管 Hex 输入框，订阅回车与失焦提交（蓝本的 <c>KeyDown</c> / <c>Leave</c>）。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            FluentTextBox box = GetTemplateChild(PartHexBox) as FluentTextBox;
            if (ReferenceEquals(box, _hexBox))
            {
                UpdateHexText();
                return;
            }

            if (_hexBox != null)
            {
                _hexBox.LostKeyboardFocus -= OnHexBoxLostFocus;
                _hexBox.PreviewKeyDown -= OnHexBoxPreviewKeyDown;
            }

            _hexBox = box;
            if (_hexBox != null)
            {
                _hexBox.MaxLength = HexLength;
                _hexBox.LostKeyboardFocus += OnHexBoxLostFocus;
                _hexBox.PreviewKeyDown += OnHexBoxPreviewKeyDown;
            }

            UpdateHexText();
        }

        /// <summary>未受约束时按蓝本的 260×264 申请尺寸。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = PreferredWidth;
            double height = PreferredHeight;
            if (!double.IsNaN(availableSize.Width) && !double.IsPositiveInfinity(availableSize.Width))
            {
                width = Math.Max(0, availableSize.Width);
            }

            if (!double.IsNaN(availableSize.Height) && !double.IsPositiveInfinity(availableSize.Height))
            {
                height = Math.Max(0, availableSize.Height);
            }

            return new Size(width, height);
        }

        /// <summary>按下色块或明度条开始拖动（蓝本 <c>OnMouseDown</c>）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled)
            {
                return;
            }

            Point position = e.GetPosition(this);
            if (SpectrumRect.Contains(position))
            {
                _dragMode = DragSpectrum;
            }
            else if (ValueRect.Contains(position))
            {
                _dragMode = DragValue;
            }
            else
            {
                return;
            }

            Focus();
            CaptureMouse();
            ApplyPointer(position);
            e.Handled = true;
        }

        /// <summary>拖动中连续更新色值（蓝本 <c>OnMouseMove</c>）。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragMode == DragNone)
            {
                return;
            }

            ApplyPointer(e.GetPosition(this));
        }

        /// <summary>松手结束拖动（蓝本 <c>OnMouseUp</c>）。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (_dragMode == DragNone)
            {
                return;
            }

            _dragMode = DragNone;
            ReleaseMouseCapture();
            e.Handled = true;
        }

        /// <summary>捕获被外部抢走时一并结束拖动。</summary>
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            _dragMode = DragNone;
        }

        /// <summary>键盘微调：左右调色相、上下调饱和度、翻页调明度，按住 Shift 加大步长。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!IsEnabled)
            {
                return;
            }

            bool larger = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
            double hueStep = larger ? HueStepLarge : HueStep;
            double unitStep = larger ? SaturationStepLarge : SaturationStep;

            switch (e.Key)
            {
                case Key.Left:
                    Hue = Hue - hueStep;
                    e.Handled = true;
                    break;

                case Key.Right:
                    Hue = Hue + hueStep;
                    e.Handled = true;
                    break;

                case Key.Up:
                    Saturation = Saturation + unitStep;
                    e.Handled = true;
                    break;

                case Key.Down:
                    Saturation = Saturation - unitStep;
                    e.Handled = true;
                    break;

                case Key.PageUp:
                    Value = Value + unitStep;
                    e.Handled = true;
                    break;

                case Key.PageDown:
                    Value = Value - unitStep;
                    e.Handled = true;
                    break;

                case Key.Home:
                    Value = 0;
                    e.Handled = true;
                    break;

                case Key.End:
                    Value = 1;
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>绘制色块、指针、明度条与预览色块（对应蓝本 <c>OnPaint</c>）。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            FluentPalette palette = ApplicationThemeManager.Palette;
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                if (Background != null)
                {
                    drawingContext.DrawRoundedRectangle(
                        Background,
                        null,
                        new Rect(0, 0, ActualWidth, ActualHeight),
                        FluentMetrics.ControlCornerRadius,
                        FluentMetrics.ControlCornerRadius);
                }

                DrawSpectrum(drawingContext, palette);
                DrawValueBar(drawingContext, palette);
                DrawSwatch(drawingContext, palette);
            }
        }

        private void DrawSpectrum(DrawingContext drawingContext, FluentPalette palette)
        {
            Rect bounds = SpectrumRect;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            EnsureSpectrumColumns();
            double columnWidth = bounds.Width / SpectrumColumns;

            drawingContext.PushClip(new RectangleGeometry(bounds, FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius));
            for (int index = 0; index < SpectrumColumns; index++)
            {
                double left = bounds.X + index * columnWidth;
                double width = (index + 1 == SpectrumColumns ? bounds.Right : left + columnWidth) - left;
                drawingContext.DrawRectangle(_spectrumColumns[index], null, new Rect(left, bounds.Y, width, bounds.Height));
            }

            drawingContext.Pop();

            drawingContext.DrawRoundedRectangle(
                null,
                new Pen(palette.ControlStrokeDefaultBrush, FluentMetrics.ControlBorderThickness),
                bounds,
                FluentMetrics.ControlCornerRadius,
                FluentMetrics.ControlCornerRadius);

            // 指针：内圈浅色 + 外圈深色，落在任何色上都看得见
            Point center = new Point(
                bounds.X + Clamp01(Hue / 360.0) * bounds.Width,
                bounds.Y + (1 - Clamp01(Saturation)) * bounds.Height);
            drawingContext.DrawEllipse(null, new Pen(palette.TextFillInverseBrush, 2), center, MarkerInnerRadius, MarkerInnerRadius);
            drawingContext.DrawEllipse(null, new Pen(palette.TextFillPrimaryBrush, 1), center, MarkerOuterRadius, MarkerOuterRadius);
        }

        private void DrawValueBar(DrawingContext drawingContext, FluentPalette palette)
        {
            Rect bounds = ValueRect;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            // 两端都是 HSV 算出来的数据色：明度 0 与明度 1，不涉及主题取色
            LinearGradientBrush bar = new LinearGradientBrush();
            bar.StartPoint = new Point(0, 0);
            bar.EndPoint = new Point(1, 0);
            bar.GradientStops.Add(new GradientStop(HsvToRgb(Hue, Saturation, 0), 0));
            bar.GradientStops.Add(new GradientStop(HsvToRgb(Hue, Saturation, 1), 1));

            drawingContext.DrawRoundedRectangle(bar, null, bounds, ValueBarCornerRadius, ValueBarCornerRadius);

            double thumbX = bounds.X + Clamp01(Value) * bounds.Width;
            Rect thumb = new Rect(
                thumbX - ThumbRadius,
                bounds.Y + bounds.Height / 2 - ThumbRadius,
                ThumbRadius * 2,
                ThumbRadius * 2);
            Brush fill = IsEnabled ? palette.ControlSolidFillDefaultBrush : palette.ControlFillDisabledBrush;
            drawingContext.DrawEllipse(fill, new Pen(palette.ControlStrokeDefaultBrush, FluentMetrics.ControlBorderThickness), new Point(thumb.X + ThumbRadius, thumb.Y + ThumbRadius), ThumbRadius, ThumbRadius);
        }

        private void DrawSwatch(DrawingContext drawingContext, FluentPalette palette)
        {
            Rect bounds = SwatchRect;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            FluentPainting.FillRoundedRect(drawingContext, new SolidColorBrush(Color), bounds, FluentMetrics.ControlCornerRadius);
            drawingContext.DrawRoundedRectangle(
                null,
                new Pen(palette.ControlStrokeDefaultBrush, FluentMetrics.ControlBorderThickness),
                bounds,
                FluentMetrics.ControlCornerRadius,
                FluentMetrics.ControlCornerRadius);
        }

        /// <summary>
        /// 备出色块每一列的竖向渐变画刷（白 → 该列纯色）。
        /// 蓝本按像素列建位图缓存，这里用相对坐标渐变，一次建好、尺寸变化无需重算。
        /// </summary>
        private void EnsureSpectrumColumns()
        {
            if (_spectrumColumns != null)
            {
                return;
            }

            Brush[] columns = new Brush[SpectrumColumns];
            for (int index = 0; index < SpectrumColumns; index++)
            {
                // 列中心对齐命中算法：指针落在 x 处即取 x / 宽度 × 360
                double ratio = (index + 0.5) / SpectrumColumns;
                MediaColor pure = HsvToRgb(ratio * 360.0, 1, 1);
                LinearGradientBrush brush = new LinearGradientBrush();
                brush.StartPoint = new Point(0, 0);
                brush.EndPoint = new Point(0, 1);
                brush.GradientStops.Add(new GradientStop(HsvToRgb(ratio * 360.0, 0, 1), 0));
                brush.GradientStops.Add(new GradientStop(pure, 1));
                brush.Freeze();
                columns[index] = brush;
            }

            _spectrumColumns = columns;
        }

        private void ApplyPointer(Point position)
        {
            if (_dragMode == DragSpectrum)
            {
                Rect spectrum = SpectrumRect;
                if (spectrum.Width > 0 && spectrum.Height > 0)
                {
                    Hue = Clamp01((position.X - spectrum.X) / spectrum.Width) * 360.0;
                    Saturation = 1 - Clamp01((position.Y - spectrum.Y) / spectrum.Height);
                }
            }
            else if (_dragMode == DragValue)
            {
                Rect bar = ValueRect;
                if (bar.Width > 0)
                {
                    Value = Clamp01((position.X - bar.X) / bar.Width);
                }
            }
        }

        private static void OnColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentColorPicker)d).SyncFromColor((MediaColor)e.NewValue);
        }

        private static void OnHsvPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentColorPicker)d).SyncFromHsv();
        }

        /// <summary>颜色 → HSV：蓝本 <c>Color</c> setter 的那一串动作（换算、刷 Hex、发事件、重绘）。</summary>
        private void SyncFromColor(MediaColor color)
        {
            if (_syncing)
            {
                return;
            }

            _syncing = true;
            _alpha = color.A;
            try
            {
                double hue;
                double saturation;
                double value;
                RgbToHsv(color, out hue, out saturation, out value);
                SetCurrentValue(HueProperty, hue);
                SetCurrentValue(SaturationProperty, saturation);
                SetCurrentValue(ValueProperty, value);
            }
            finally
            {
                _syncing = false;
            }

            UpdateHexText();
            OnColorChanged(EventArgs.Empty);
        }

        /// <summary>HSV → 颜色：拖动色块或明度条走这条路（蓝本的 <c>UpdateFromSpectrum</c> / <c>UpdateFromValue</c>）。</summary>
        private void SyncFromHsv()
        {
            if (_syncing)
            {
                return;
            }

            _syncing = true;
            try
            {
                MediaColor rgb = HsvToRgb(Hue, Saturation, Value);
                SetCurrentValue(ColorProperty, MediaColor.FromArgb(_alpha, rgb.R, rgb.G, rgb.B));
            }
            finally
            {
                _syncing = false;
            }

            UpdateHexText();
            OnColorChanged(EventArgs.Empty);
        }

        private static object CoerceHue(DependencyObject d, object baseValue)
        {
            double hue = (double)baseValue;
            double wrapped = hue % 360.0;
            if (wrapped < 0)
            {
                wrapped += 360.0;
            }

            return wrapped;
        }

        private static object CoerceUnitRange(DependencyObject d, object baseValue)
        {
            return Clamp01((double)baseValue);
        }

        private static double Clamp01(double value)
        {
            if (double.IsNaN(value))
            {
                return 0;
            }

            return Math.Max(0, Math.Min(1, value));
        }

        /// <summary>把当前颜色写回 Hex 输入框（蓝本 <c>UpdateHexText</c>，含 <c>_updatingHex</c> 防抖）。</summary>
        private void UpdateHexText()
        {
            if (_hexBox == null)
            {
                return;
            }

            MediaColor color = Color;
            _updatingHex = true;
            try
            {
                _hexBox.Text = string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
            }
            finally
            {
                _updatingHex = false;
            }
        }

        /// <summary>提交 Hex 输入：合法就落色，非法回退到当前色（蓝本 <c>CommitHex</c>）。</summary>
        private void CommitHex()
        {
            if (_updatingHex || _hexBox == null)
            {
                return;
            }

            MediaColor parsed;
            if (TryParseHex(_hexBox.Text, out parsed))
            {
                Color = MediaColor.FromArgb(_alpha, parsed.R, parsed.G, parsed.B);
                return;
            }

            UpdateHexText();
        }

        private void OnHexBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            CommitHex();
        }

        private void OnHexBoxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
            {
                return;
            }

            CommitHex();
            e.Handled = true;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
