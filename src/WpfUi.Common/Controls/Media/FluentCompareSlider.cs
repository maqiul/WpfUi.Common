using System.Windows.Automation.Peers;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 前后对比滑块：左右两幅图被一条可拖动的分割线切开，拖动即切换可见比例。
    /// 对应 WinformUi 的 <c>FluentCompareSlider</c>（参考实现里的 CompareSlider）。
    /// <para>
    /// 蓝本 → WPF 的逐条映射（蓝本是 <c>FluentControlBase</c> 自绘，这里同为自绘 <see cref="Control"/>）：
    /// <list type="bullet">
    /// <item><description><c>BeforeImage / AfterImage</c>（<c>System.Drawing.Image</c>）→ 同名依赖属性，类型换成 <see cref="ImageSource"/>，XAML 里可直接写 URI。</description></item>
    /// <item><description><c>Value</c>（0..100 百分比）→ 同名依赖属性，钳位改由 <c>CoerceValueCallback</c> 完成，并支持双向绑定。</description></item>
    /// <item><description><c>ImageLayout</c>（<c>PictureBoxSizeMode</c>）→ 同名属性，类型换成 WPF 标准 <see cref="Stretch"/>：<c>Zoom→Uniform</c>（等比居中）、<c>StretchImage→Fill</c>（铺满拉伸）、<c>CenterImage→None</c>（原尺寸居中，本库自绘里 None 即按蓝本 CenterImage 的摆法）。</description></item>
    /// <item><description><c>CornerRadius</c>（float）→ 同名 double 依赖属性，默认值仍取 <see cref="FluentMetrics.ControlCornerRadius"/>。</description></item>
    /// <item><description><c>ValueChanged</c> / <c>OnValueChanged</c> → 同名事件与 <c>protected virtual</c> 触发器；仅当夹取后的值真的变化才触发，与蓝本一致。</description></item>
    /// <item><description><c>OnMouseDown / Move / Up</c> 的拖拽 → <c>CaptureMouse</c> 捕获，拖出手心不断线；失捕获即结束拖拽，手感对齐本库 <c>FluentRangeSlider</c>。</description></item>
    /// <item><description><c>IsInputKey + OnKeyDown</c>（←/→ ±1、Shift ±10、Home/End）→ <c>OnKeyDown</c> 同名语义；WPF 里 Down 键与 Left、Up 键与 Right 同向，方便垂直布局。</description></item>
    /// <item><description><c>Focused &amp;&amp; ShowFocusCues</c> → <c>IsKeyboardFocused</c> + 仅键盘导航后绘制（与本库滑块一致的焦点线索语义）。</description></item>
    /// <item><description>默认 <c>Size = 320x200</c> → <see cref="MeasureOverride"/> 在无约束时给同样的自然尺寸。</description></item>
    /// <item><description><c>ControlHelper.BlendOverParent</c> → 不再手工混色：调色板令牌画刷自带 alpha，交给 WPF 合成器。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged")]
    [Description("前后对比滑块：拖动分割线在两幅图之间切换可见比例。")]
    public class FluentCompareSlider : Control
    {
        /// <summary>分割线粗细（DIP），对应蓝本常量 <c>DividerWidth = 2f</c>。</summary>
        public const double DividerWidth = 2;

        /// <summary>把手直径（DIP），对应蓝本常量 <c>HandleDiameter = 30f</c>。</summary>
        public const double HandleDiameter = 30;

        /// <summary>无约束时申请的默认宽（蓝本默认 Size 的 320）。</summary>
        public const double PreferredWidth = 320;

        /// <summary>无约束时申请的默认高（蓝本默认 Size 的 200）。</summary>
        public const double PreferredHeight = 200;

        /// <summary>把手内箭头的字形框边长，对应蓝本的 <c>glyphSize = 12f</c>。</summary>
        public const double GlyphSize = 12;

        /// <summary>键盘一步走的量程（对应蓝本非 Shift 的 ±1）。</summary>
        private const double KeyboardStep = 1;

        /// <summary>按住 Shift 一步走的量程（对应蓝本的 ±10）。</summary>
        private const double KeyboardStepLarge = 10;

        private bool _dragging;

        /// <summary>焦点外框只在键盘操作后出现，鼠标点选不画（蓝本的 ShowFocusCues 语义）。</summary>
        private bool _focusWithKeyboard;

        static FluentCompareSlider()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCompareSlider), new FrameworkPropertyMetadata(typeof(FluentCompareSlider)));
        }

        /// <summary>创建前后对比滑块。</summary>
        public FluentCompareSlider()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Cursor = Cursors.SizeWE;

            IsEnabledChanged += delegate { InvalidateVisual(); };
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>分割线左侧显示的图（"之前"），对应蓝本的 <c>BeforeImage</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("分割线左侧显示的图。")]
        public static readonly DependencyProperty BeforeImageProperty = DependencyProperty.Register(
            "BeforeImage",
            typeof(ImageSource),
            typeof(FluentCompareSlider),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>分割线左侧显示的图，见 <see cref="BeforeImageProperty"/>。</summary>
        public ImageSource BeforeImage
        {
            get { return (ImageSource)GetValue(BeforeImageProperty); }
            set { SetValue(BeforeImageProperty, value); }
        }

        /// <summary>分割线右侧显示的图（"之后"），对应蓝本的 <c>AfterImage</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("分割线右侧显示的图。")]
        public static readonly DependencyProperty AfterImageProperty = DependencyProperty.Register(
            "AfterImage",
            typeof(ImageSource),
            typeof(FluentCompareSlider),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>分割线右侧显示的图，见 <see cref="AfterImageProperty"/>。</summary>
        public ImageSource AfterImage
        {
            get { return (ImageSource)GetValue(AfterImageProperty); }
            set { SetValue(AfterImageProperty, value); }
        }

        /// <summary>分割线位置，按宽度百分比计（0..100，越界自动收敛），对应蓝本的 <c>Value</c>。可双向绑定。</summary>
        [Category("Fluent UI")]
        [DefaultValue(50d)]
        [Description("分割线位置（宽度百分比 0..100）。")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(double),
            typeof(FluentCompareSlider),
            new FrameworkPropertyMetadata(50.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender, OnValueChanged, CoercePercent));

        /// <summary>分割线位置，见 <see cref="ValueProperty"/>。</summary>
        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>图片铺排方式。蓝本的 <c>PictureBoxSizeMode</c> 换成 WPF 的 <see cref="Stretch"/>（映射见类注释），默认 <c>Uniform</c> 对应蓝本的 Zoom。</summary>
        [Category("Fluent UI")]
        [DefaultValue(Stretch.Uniform)]
        [Description("图片铺排方式：Uniform 等比居中、Fill 铺满拉伸、None 原尺寸居中。")]
        public static readonly DependencyProperty ImageLayoutProperty = DependencyProperty.Register(
            "ImageLayout",
            typeof(Stretch),
            typeof(FluentCompareSlider),
            new FrameworkPropertyMetadata(Stretch.Uniform, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>图片铺排方式，见 <see cref="ImageLayoutProperty"/>。</summary>
        public Stretch ImageLayout
        {
            get { return (Stretch)GetValue(ImageLayoutProperty); }
            set { SetValue(ImageLayoutProperty, value); }
        }

        /// <summary>圆角半径（DIP），对应蓝本的 <c>CornerRadius</c>；负数按 0 处理。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentMetrics.ControlCornerRadius)]
        [Description("表面圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(double),
            typeof(FluentCompareSlider),
            new FrameworkPropertyMetadata(FluentMetrics.ControlCornerRadius, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNonNegative));

        /// <summary>圆角半径，见 <see cref="CornerRadiusProperty"/>。</summary>
        public double CornerRadius
        {
            get { return (double)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>分割线位置变化后触发，命名对齐蓝本的 <c>ValueChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("分割线位置变化后触发。")]
        public event EventHandler ValueChanged;

        /// <summary>触发 <see cref="ValueChanged"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentCompareSlider</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentCompareSliderAutomationPeer(this);
        }

        /// <summary>自然尺寸：无约束时给蓝本默认的 320x200。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height;
            return new Size(width, height);
        }

        /// <summary>按下即开始拖动，分割线立刻落到点击处（蓝本 OnMouseDown 同款）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled)
            {
                return;
            }

            _dragging = true;
            _focusWithKeyboard = false;
            SetValueFromPoint(e.GetPosition(this).X);
            Focus();
            CaptureMouse();
            e.Handled = true;
        }

        /// <summary>拖动中分割线跟随指针。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                SetValueFromPoint(e.GetPosition(this).X);
            }
        }

        /// <summary>松开结束拖拽。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            _dragging = false;
            ReleaseMouseCapture();
        }

        /// <summary>拖到一半被系统抢走捕获时不能卡在跟随状态。</summary>
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            _dragging = false;
        }

        /// <summary>键盘微调：←/→ 一步（Shift 十步），Home/End 到两端。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!IsEnabled)
            {
                return;
            }

            double step = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift ? KeyboardStepLarge : KeyboardStep;
            switch (e.Key)
            {
                case Key.Left:
                case Key.Down:
                    Value = Value - step;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;

                case Key.Right:
                case Key.Up:
                    Value = Value + step;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;

                case Key.Home:
                    Value = 0;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;

                case Key.End:
                    Value = 100;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>绘制：圆角裁切内左右各画一幅图，压一条分割线与带双箭头的圆形把手。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            FluentPalette palette = ApplicationThemeManager.Palette;
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                double width = ActualWidth;
                double height = ActualHeight;
                if (width <= 0 || height <= 0)
                {
                    return;
                }

                Rect area = new Rect(0.5, 0.5, Math.Max(0, width - 1), Math.Max(0, height - 1));
                double radius = CornerRadius;
                double divider = Value / 100d * width;

                drawingContext.PushClip(new RectangleGeometry(area, radius, radius));
                drawingContext.DrawRoundedRectangle(palette.ControlAltFillQuarternaryBrush, null, new Rect(0, 0, width, height), radius, radius);

                ImageSource before = BeforeImage;
                if (before != null)
                {
                    drawingContext.PushClip(new RectangleGeometry(new Rect(0, 0, Math.Max(0, divider), height)));
                    DrawImageFitted(drawingContext, before, area);
                    drawingContext.Pop();
                }

                ImageSource after = AfterImage;
                if (after != null)
                {
                    drawingContext.PushClip(new RectangleGeometry(new Rect(divider, 0, Math.Max(0, width - divider), height)));
                    DrawImageFitted(drawingContext, after, area);
                    drawingContext.Pop();
                }

                drawingContext.Pop();

                drawingContext.DrawLine(new Pen(palette.TextOnAccentPrimaryBrush, DividerWidth), new Point(divider, 0), new Point(divider, height));

                Rect handle = new Rect(divider - HandleDiameter / 2, (height - HandleDiameter) / 2, HandleDiameter, HandleDiameter);
                drawingContext.DrawEllipse(palette.AcrylicBackgroundFillDefaultBrush, new Pen(palette.TextOnAccentPrimaryBrush, 1), FluentPainting.Center(handle), HandleDiameter / 2, HandleDiameter / 2);

                double glyphTop = handle.Y + (handle.Height - GlyphSize) / 2;
                Rect leftGlyph = new Rect(handle.X + 3, glyphTop, GlyphSize, GlyphSize);
                Rect rightGlyph = new Rect(handle.Right - 3 - GlyphSize, glyphTop, GlyphSize, GlyphSize);
                FluentPainting.DrawGlyph(drawingContext, FluentTypography.Glyph((int)SymbolRegular.ChevronLeft24), palette.TextFillPrimaryBrush, GlyphSize * 0.6, leftGlyph, this);
                FluentPainting.DrawGlyph(drawingContext, FluentTypography.Glyph((int)SymbolRegular.ChevronRight24), palette.TextFillPrimaryBrush, GlyphSize * 0.6, rightGlyph, this);

                if (!IsEnabled)
                {
                    drawingContext.DrawRectangle(palette.ControlAltFillSecondaryBrush, null, new Rect(0, 0, width, height));
                }

                if (IsKeyboardFocused && _focusWithKeyboard)
                {
                    FluentPainting.DrawFocusVisual(drawingContext, palette, area, radius);
                }
            }
        }

        /// <summary>按 <see cref="ImageLayout"/> 把图画进 area：Uniform 等比居中、Fill 铺满、None 原尺寸居中。</summary>
        private void DrawImageFitted(DrawingContext drawingContext, ImageSource image, Rect area)
        {
            Stretch layout = ImageLayout;
            if (layout == Stretch.Fill)
            {
                drawingContext.DrawImage(image, area);
                return;
            }

            double naturalWidth = ImageWidth(image);
            double naturalHeight = ImageHeight(image);
            if (layout == Stretch.None)
            {
                Rect center = new Rect(area.X + (area.Width - naturalWidth) / 2, area.Y + (area.Height - naturalHeight) / 2, naturalWidth, naturalHeight);
                drawingContext.DrawImage(image, center);
                return;
            }

            drawingContext.DrawImage(image, FitRect(naturalWidth, naturalHeight, area));
        }

        /// <summary>等比适配（蓝本 <c>FitRect</c> 同款算法，Zoom 语义）。</summary>
        private static Rect FitRect(double imageWidth, double imageHeight, Rect area)
        {
            if (imageWidth <= 0 || imageHeight <= 0 || area.Width <= 0 || area.Height <= 0)
            {
                return Rect.Empty;
            }

            double scale = Math.Min(area.Width / imageWidth, area.Height / imageHeight);
            double width = imageWidth * scale;
            double height = imageHeight * scale;
            return new Rect(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
        }

        /// <summary>优先取逻辑宽度（DPI 感知），退化时取像素宽。</summary>
        private static double ImageWidth(ImageSource image)
        {
            double w = image.Width;
            return !double.IsNaN(w) && w > 0 ? w : FluentPainting.PixelWidth(image);
        }

        /// <summary>优先取逻辑高度（DPI 感知），退化时取像素高。</summary>
        private static double ImageHeight(ImageSource image)
        {
            double h = image.Height;
            return !double.IsNaN(h) && h > 0 ? h : FluentPainting.PixelHeight(image);
        }

        /// <summary>把点击横坐标换算成百分比位置（蓝本 <c>SetValueFromPoint</c>）。</summary>
        private void SetValueFromPoint(double x)
        {
            Value = ActualWidth <= 0 ? 0 : Math.Max(0, Math.Min(100, x * 100d / ActualWidth));
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCompareSlider)d).OnValueChanged(EventArgs.Empty);
        }

        private static object CoercePercent(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            return Math.Max(0, Math.Min(100, value));
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            // Math.Max 对 NaN 原样返回、正无穷照收，两者都会带进布局与绘制
            double value = (double)baseValue;
            return double.IsNaN(value) || double.IsInfinity(value) || value < 0 ? 0d : value;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// 预览拖动滑块：图下方一条轨道，拖动时在把手上方浮出「当前进度对应帧」的缩略图。
    /// 帧可来自 <c>FrameProvider</c> 回调，也可从一张横向排布的帧条图里按格切出（参考实现里的 PreviewSlider）。
    /// <para>
    /// 蓝本 → WPF 的逐条映射（蓝本同为自绘 <c>FluentControlBase</c>）：
    /// <list type="bullet">
    /// <item><description><c>Image</c>（<c>System.Drawing.Image</c>）→ 同名依赖属性，类型换成 <see cref="ImageSource"/>。</description></item>
    /// <item><description><c>FrameProvider</c>（<c>Func&lt;double, Image&gt;</c>）→ 同名 CLR 属性，返回类型换成 <see cref="ImageSource"/>；优先级仍高于 <c>FrameCount</c>。</description></item>
    /// <item><description>帧条切图：蓝本把每帧拷进新 <c>Bitmap</c> 并负责 Dispose → WPF 用 <see cref="CroppedBitmap"/>（引用式裁剪，零拷贝、无需释放）。</description></item>
    /// <item><description><c>FluentPopupForm + PictureBox</c>（NoActivate 无边框浮窗）→ <see cref="System.Windows.Controls.Primitives.Popup"/>，底色按库规用不透明 <c>SolidBackgroundFillQuarternaryBrush</c>，浮层不抢焦点由 Popup 天然保证。</description></item>
    /// <item><description>浮窗手动夹取屏幕工作区、上方放不下翻到下方 → Popup 的 <c>Placement=Top</c> 自动翻转 + 代码把水平偏移夹进控件宽度；蓝本按屏幕工作区夹取，这里按宿主窗口近似。</description></item>
    /// <item><description><c>ValueChanged / DragStarted / DragCompleted</c> → 同名事件，触发时序与蓝本一致（先落值、再发 DragStarted、最后弹预览）。</description></item>
    /// <item><description><c>Minimum / Maximum / Value / PreviewWidth / PreviewHeight / FrameCount</c> → 同名依赖属性；<c>PreviewWidth/Height</c> 的下限 32/24 由 Coerce 完成。</description></item>
    /// <item><description>键盘步进 (max-min)/100、Home/End → 同名语义，见 <see cref="OnKeyDown"/>。</description></item>
    /// <item><description>把手 14 / 轨道 4 / 底部条带 28 与轨道左右内缩 <c>ThumbSize/2+2</c> → 同名常量逐条照搬。</description></item>
    /// <item><description><c>Dispose</c> 里销毁浮窗 → <c>Unloaded</c> 收起 Popup（WPF 由 GC 管理，无需 Dispose）。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged")]
    [Description("预览拖动滑块：拖动时浮出当前帧缩略图。")]
    public class FluentPreviewSlider : Control
    {
        /// <summary>把手直径（DIP），对应蓝本常量 <c>ThumbSize = 14f</c>。</summary>
        public const double ThumbSize = 14;

        /// <summary>轨道粗细（DIP），对应蓝本常量 <c>TrackHeight = 4f</c>。</summary>
        public const double TrackHeight = 4;

        /// <summary>底部轨道条带高度（DIP），对应蓝本常量 <c>TrackStripHeight = 28f</c>。</summary>
        public const double TrackStripHeight = 28;

        /// <summary>无约束时申请的默认宽（蓝本默认 Size 的 320）。</summary>
        public const double PreferredWidth = 320;

        /// <summary>无约束时申请的默认高（蓝本默认 Size 的 200）。</summary>
        public const double PreferredHeight = 200;

        /// <summary>预览浮窗与把手之间的垂直间距，对应蓝本的 10。</summary>
        private const double PopupGap = 10;

        /// <summary>键盘与滚轮一步走的量程比例，与蓝本的 (max-min)/100 一致。</summary>
        private const double StepDivisor = 100d;

        private bool _dragging;
        private bool _focusWithKeyboard;
        private System.Windows.Controls.Primitives.Popup _popup;
        private System.Windows.Controls.Image _previewBox;

        static FluentPreviewSlider()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentPreviewSlider), new FrameworkPropertyMetadata(typeof(FluentPreviewSlider)));
        }

        /// <summary>创建预览拖动滑块。</summary>
        public FluentPreviewSlider()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Cursor = Cursors.Hand;

            IsEnabledChanged += delegate { InvalidateVisual(); };
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate
            {
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                HidePreview();
            };
        }

        /// <summary>主图（一般是横向帧条）。对应蓝本的 <c>Image</c>，类型换成 <see cref="ImageSource"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("主图（横向帧条或单图）。")]
        public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
            "Image",
            typeof(ImageSource),
            typeof(FluentPreviewSlider),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>主图，见 <see cref="ImageProperty"/>。</summary>
        public ImageSource Image
        {
            get { return (ImageSource)GetValue(ImageProperty); }
            set { SetValue(ImageProperty, value); }
        }

        /// <summary>量程变化（拖拽、键盘或代码赋值皆可触发），对应蓝本的 <c>ValueChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("量程变化时触发。")]
        public event EventHandler ValueChanged;

        /// <summary>开始拖动时触发，对应蓝本的 <c>DragStarted</c>。</summary>
        [Category("Fluent UI")]
        [Description("开始拖动时触发。")]
        public event EventHandler DragStarted;

        /// <summary>拖动结束（浮窗收起后）触发，对应蓝本的 <c>DragCompleted</c>。</summary>
        [Category("Fluent UI")]
        [Description("拖动结束时触发。")]
        public event EventHandler DragCompleted;

        /// <summary>
        /// 按量程取值生成预览帧的回调（优先级高于 <see cref="FrameCount"/> 帧条切图）。
        /// 蓝本类型是 <c>Func&lt;double, Image&gt;</c>，这里换成 <c>Func&lt;double, ImageSource&gt;</c>；
        /// 非依赖属性（委托不可序列化），与蓝本一样只做代码级注入。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<double, ImageSource> FrameProvider
        {
            get;
            set;
        }

        /// <summary><see cref="Image"/> 里横向排布的帧数；1 表示整图即一帧。对应蓝本的 <c>FrameCount</c>，下限 1。</summary>
        [Category("Fluent UI")]
        [DefaultValue(1)]
        [Description("帧条里横向排布的帧数。")]
        public static readonly DependencyProperty FrameCountProperty = DependencyProperty.Register(
            "FrameCount",
            typeof(int),
            typeof(FluentPreviewSlider),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceAtLeastOne));

        /// <summary>帧数，见 <see cref="FrameCountProperty"/>。</summary>
        public int FrameCount
        {
            get { return (int)GetValue(FrameCountProperty); }
            set { SetValue(FrameCountProperty, value); }
        }

        /// <summary>量程下端，对应蓝本的 <c>Minimum</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("量程下端。")]
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum",
            typeof(double),
            typeof(FluentPreviewSlider),
            new PropertyMetadata(0.0, OnRangeChanged));

        /// <summary>量程下端，见 <see cref="MinimumProperty"/>。</summary>
        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        /// <summary>量程上端，不得小于 <see cref="Minimum"/>，对应蓝本的 <c>Maximum</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(100d)]
        [Description("量程上端。")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum",
            typeof(double),
            typeof(FluentPreviewSlider),
            new PropertyMetadata(100.0, OnRangeChanged));

        /// <summary>量程上端，见 <see cref="MaximumProperty"/>。</summary>
        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        /// <summary>当前进度，夹在 <see cref="Minimum"/> 与 <see cref="Maximum"/> 之间，对应蓝本的 <c>Value</c>。可双向绑定。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("当前进度。")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(double),
            typeof(FluentPreviewSlider),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender, OnValueChanged, CoerceIntoRange));

        /// <summary>当前进度，见 <see cref="ValueProperty"/>。</summary>
        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>预览浮窗宽（DIP），对应蓝本的 <c>PreviewWidth</c>；下限 32。</summary>
        [Category("Fluent UI")]
        [DefaultValue(160)]
        [Description("预览浮窗宽度，最小 32。")]
        public static readonly DependencyProperty PreviewWidthProperty = DependencyProperty.Register(
            "PreviewWidth",
            typeof(int),
            typeof(FluentPreviewSlider),
            new PropertyMetadata(160, null, CoercePreviewWidth));

        /// <summary>预览浮窗宽，见 <see cref="PreviewWidthProperty"/>。</summary>
        public int PreviewWidth
        {
            get { return (int)GetValue(PreviewWidthProperty); }
            set { SetValue(PreviewWidthProperty, value); }
        }

        /// <summary>预览浮窗高（DIP），对应蓝本的 <c>PreviewHeight</c>；下限 24。</summary>
        [Category("Fluent UI")]
        [DefaultValue(90)]
        [Description("预览浮窗高度，最小 24。")]
        public static readonly DependencyProperty PreviewHeightProperty = DependencyProperty.Register(
            "PreviewHeight",
            typeof(int),
            typeof(FluentPreviewSlider),
            new PropertyMetadata(90, null, CoercePreviewHeight));

        /// <summary>预览浮窗高，见 <see cref="PreviewHeightProperty"/>。</summary>
        public int PreviewHeight
        {
            get { return (int)GetValue(PreviewHeightProperty); }
            set { SetValue(PreviewHeightProperty, value); }
        }

        /// <summary>触发 <see cref="ValueChanged"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>触发 <see cref="DragStarted"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnDragStarted(EventArgs e)
        {
            EventHandler handler = DragStarted;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>触发 <see cref="DragCompleted"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnDragCompleted(EventArgs e)
        {
            EventHandler handler = DragCompleted;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走区间模式，读写落在 <c>Value</c> 上。</summary>
        /// <returns>与 <c>FluentPreviewSlider</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentPreviewSliderAutomationPeer(this);
        }

        /// <summary>自然尺寸：无约束时给蓝本默认的 320x200。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height;
            return new Size(width, height);
        }

        /// <summary>按下即开始拖动并弹出预览（时序与蓝本一致：先落值、再发事件、后弹浮窗）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled)
            {
                return;
            }

            _dragging = true;
            _focusWithKeyboard = false;
            Value = XToValue(e.GetPosition(this).X);
            OnDragStarted(EventArgs.Empty);
            ShowPreview();
            Focus();
            CaptureMouse();
            e.Handled = true;
        }

        /// <summary>拖动中进度跟随指针。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Value = XToValue(e.GetPosition(this).X);
            }
        }

        /// <summary>松开收起预览并发 <see cref="DragCompleted"/>。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            EndDrag();
            ReleaseMouseCapture();
        }

        /// <summary>被抢走捕获视同松手，不能把预览卡在屏幕上。</summary>
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            EndDrag();
        }

        /// <summary>键盘微调：一步 (max-min)/100，Home/End 到两端（蓝本同款）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!IsEnabled)
            {
                return;
            }

            double step = Math.Max(0, Maximum - Minimum) / StepDivisor;
            switch (e.Key)
            {
                case Key.Left:
                case Key.Down:
                    Value = Value - step;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;

                case Key.Right:
                case Key.Up:
                    Value = Value + step;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;

                case Key.Home:
                    Value = Minimum;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;

                case Key.End:
                    Value = Maximum;
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>绘制：上部等比铺主图（留出底部条带），下部画轨道、强调色进度与前圆后环把手。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            FluentPalette palette = ApplicationThemeManager.Palette;
            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            Rect area = new Rect(0.5, 0.5, Math.Max(0, width - 1), Math.Max(0, height - 1));
            double radius = FluentMetrics.ControlCornerRadius;
            drawingContext.PushClip(new RectangleGeometry(area, radius, radius));
            drawingContext.DrawRoundedRectangle(palette.ControlAltFillQuarternaryBrush, null, new Rect(0, 0, width, height), radius, radius);

            ImageSource image = Image;
            if (image != null)
            {
                Rect content = new Rect(0, 0, width, Math.Max(0, height - TrackStripHeight));
                drawingContext.DrawImage(image, FitRect(ImageWidth(image), ImageHeight(image), content));
            }

            drawingContext.Pop();

            double centerY = height - TrackStripHeight / 2;
            double left = TrackLeft;
            double right = TrackRight;
            double thumbX = ValueToX(Value);
            bool disabled = !IsEnabled;

            Rect track = new Rect(left, centerY - TrackHeight / 2, Math.Max(0, right - left), TrackHeight);
            FluentPainting.FillRoundedRect(drawingContext,
                disabled ? palette.ControlStrongFillDisabledBrush : palette.ControlStrongFillDefaultBrush,
                track,
                TrackHeight / 2);

            double fillWidth = thumbX - left;
            if (fillWidth > 0.5)
            {
                Rect fill = new Rect(left, centerY - TrackHeight / 2, fillWidth, TrackHeight);
                FluentPainting.FillRoundedRect(drawingContext,
                    disabled ? palette.AccentFillDisabledBrush : palette.SystemAccentColorPrimaryBrush,
                    fill,
                    TrackHeight / 2);
            }

            Rect thumb = new Rect(thumbX - ThumbSize / 2, centerY - ThumbSize / 2, ThumbSize, ThumbSize);
            Brush thumbFill = disabled ? palette.ControlFillDisabledBrush : palette.ControlSolidFillDefaultBrush;
            Brush thumbStroke = disabled ? palette.AccentFillDisabledBrush : palette.SystemAccentColorPrimaryBrush;
            drawingContext.DrawEllipse(thumbFill, new Pen(thumbStroke, 2), FluentPainting.Center(thumb), ThumbSize / 2, ThumbSize / 2);

            if (IsKeyboardFocused && _focusWithKeyboard)
            {
                Rect ring = new Rect(thumb.X - 2, thumb.Y - 2, thumb.Width + 4, thumb.Height + 4);
                FluentPainting.DrawFocusVisual(drawingContext, palette, ring, ThumbSize / 2);
            }
        }

        /// <summary>轨道左端（把手半径 + 2 的余量），对应蓝本的 <c>TrackLeft</c>。</summary>
        private double TrackLeft
        {
            get { return ThumbSize / 2 + 2; }
        }

        /// <summary>轨道右端，对应蓝本的 <c>TrackRight</c>。</summary>
        private double TrackRight
        {
            get { return Math.Max(TrackLeft, ActualWidth - ThumbSize / 2 - 2); }
        }

        /// <summary>值映射到轨道横坐标（蓝本 <c>ValueToX</c> 同款）。</summary>
        private double ValueToX(double value)
        {
            double range = Maximum - Minimum;
            double fraction = range <= 0 ? 0 : (value - Minimum) / range;
            return TrackLeft + fraction * (TrackRight - TrackLeft);
        }

        /// <summary>横坐标反算量程值（蓝本 <c>XToValue</c> 同款）。</summary>
        private double XToValue(double x)
        {
            double fraction = (x - TrackLeft) / Math.Max(1, TrackRight - TrackLeft);
            fraction = Math.Max(0, Math.Min(1, fraction));
            return Minimum + fraction * (Maximum - Minimum);
        }

        /// <summary>惰性建预览浮窗：不透明浮层底 + 立体描边，内容是一张等比缩放的图。</summary>
        private void EnsurePopup()
        {
            if (_popup != null)
            {
                return;
            }

            _previewBox = new System.Windows.Controls.Image
            {
                Stretch = Stretch.Uniform
            };

            Border surface = new Border
            {
                Padding = new Thickness(2),
                Child = _previewBox
            };
            surface.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillQuarternaryBrush");
            surface.SetResourceReference(Border.BorderBrushProperty, "CardElevationBorderBrush");
            surface.SetResourceReference(Border.BorderThicknessProperty, "ControlBorderThickness");
            surface.SetResourceReference(Border.CornerRadiusProperty, "OverlayCornerRadius");

            _popup = new System.Windows.Controls.Primitives.Popup
            {
                Placement = System.Windows.Controls.Primitives.PlacementMode.Top,
                PlacementTarget = this,
                AllowsTransparency = true,
                Focusable = false,
                StaysOpen = true,
                Child = surface
            };

            // Popup 内容不在控件可视树里，挂进逻辑树才能拿到主题资源
            AddLogicalChild(_popup);
        }

        /// <summary>把当前帧塞进浮窗并摆到把手正上方（蓝本 <c>ShowPreview</c> 的 WPF 等价）。</summary>
        private void ShowPreview()
        {
            ImageSource frame = FrameAt(Value);
            if (frame == null)
            {
                return;
            }

            EnsurePopup();
            _previewBox.Source = frame;

            Border surface = (Border)_popup.Child;
            surface.Width = PreviewWidth;
            surface.Height = PreviewHeight;

            // 水平方向夹进控件自身宽度；上方空间不够时 Popup 会自动翻到下方（蓝本手工算工作区）
            double thumbX = ValueToX(Value);
            double offset = thumbX - PreviewWidth / 2;
            offset = Math.Max(0, Math.Min(Math.Max(0, ActualWidth - PreviewWidth), offset));
            _popup.HorizontalOffset = offset;
            _popup.VerticalOffset = -PopupGap;

            if (!_popup.IsOpen)
            {
                _popup.IsOpen = true;
            }
        }

        /// <summary>收起浮窗并清空预览源（浮层图不持有任何需释放的非托管资源）。</summary>
        private void HidePreview()
        {
            if (_popup != null)
            {
                _popup.IsOpen = false;
            }

            if (_previewBox != null)
            {
                _previewBox.Source = null;
            }
        }

        /// <summary>取某个进度对应的帧（蓝本 <c>FrameAt</c>）：回调优先，其次帧条切图。</summary>
        private ImageSource FrameAt(double value)
        {
            Func<double, ImageSource> provider = FrameProvider;
            if (provider != null)
            {
                return provider(value);
            }

            ImageSource image = Image;
            if (image == null)
            {
                return null;
            }

            int frameCount = FrameCount;
            if (frameCount <= 1)
            {
                return image;
            }

            double range = Maximum - Minimum;
            double fraction = range <= 0 ? 0 : (value - Minimum) / range;
            int index = Math.Max(0, Math.Min(frameCount - 1, (int)Math.Round(fraction * (frameCount - 1))));
            // CroppedBitmap 只吃 BitmapSource；矢量源没有像素网格，直接给整图
            BitmapSource bitmap = image as BitmapSource;
            if (bitmap == null)
            {
                return image;
            }

            int width = Math.Max(1, bitmap.PixelWidth / frameCount);

            // 蓝本拷贝进新 Bitmap 并 Dispose；WPF 的 CroppedBitmap 是引用式裁剪，零拷贝
            int x = index * width;
            int cropWidth = Math.Min(width, Math.Max(0, bitmap.PixelWidth - x));
            if (cropWidth <= 0 || bitmap.PixelHeight <= 0)
            {
                return null;
            }

            return new CroppedBitmap(bitmap, new Int32Rect(x, 0, cropWidth, bitmap.PixelHeight));
        }

        /// <summary>结束拖动：收浮窗、发事件。</summary>
        private void EndDrag()
        {
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            HidePreview();
            OnDragCompleted(EventArgs.Empty);
        }

        /// <summary>优先取逻辑宽度（DPI 感知），退化时取像素宽。</summary>
        private static double ImageWidth(ImageSource image)
        {
            double w = image.Width;
            return !double.IsNaN(w) && w > 0 ? w : FluentPainting.PixelWidth(image);
        }

        /// <summary>优先取逻辑高度（DPI 感知），退化时取像素高。</summary>
        private static double ImageHeight(ImageSource image)
        {
            double h = image.Height;
            return !double.IsNaN(h) && h > 0 ? h : FluentPainting.PixelHeight(image);
        }

        /// <summary>等比适配（蓝本 <c>FitRect</c> 同款算法）。</summary>
        private static Rect FitRect(double imageWidth, double imageHeight, Rect area)
        {
            if (imageWidth <= 0 || imageHeight <= 0 || area.Width <= 0 || area.Height <= 0)
            {
                return Rect.Empty;
            }

            double scale = Math.Min(area.Width / imageWidth, area.Height / imageHeight);
            double width = imageWidth * scale;
            double height = imageHeight * scale;
            return new Rect(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPreviewSlider slider = (FluentPreviewSlider)d;
            slider.OnValueChanged(EventArgs.Empty);
            if (slider._dragging)
            {
                slider.ShowPreview();
            }
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPreviewSlider slider = (FluentPreviewSlider)d;
            if (slider.Maximum < slider.Minimum)
            {
                slider.Maximum = slider.Minimum;
            }

            // 量程挪动后把当前值拉回区间（蓝本 setter 里 Value = _value 的等价）
            slider.CoerceValue(ValueProperty);
            slider.InvalidateVisual();
        }

        private static object CoerceIntoRange(DependencyObject d, object baseValue)
        {
            FluentPreviewSlider slider = (FluentPreviewSlider)d;
            double value = (double)baseValue;
            return Math.Max(slider.Minimum, Math.Min(slider.Maximum, value));
        }

        private static object CoerceAtLeastOne(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(1, value);
        }

        private static object CoercePreviewWidth(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(32, value);
        }

        private static object CoercePreviewHeight(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(24, value);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
