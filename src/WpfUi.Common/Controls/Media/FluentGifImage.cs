using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 动图宿主：在圆角、可描边的表面内逐帧播放 GIF，可暂停；静态图走单帧路径。
    /// 对应 WinformUi 的 <c>FluentGifImage</c>（参考实现里的 GifImage）。
    /// <para>
    /// 蓝本 → WPF 的逐条映射（蓝本用 <c>System.Drawing</c> 的帧 API，本库是纯 WPF，禁止引用）：
    /// <list type="bullet">
    /// <item><description><c>Image</c>（<c>System.Drawing.Image</c>）→ 同名依赖属性，类型换成 <see cref="ImageSource"/>；XAML 里直接写 URI 字符串即可（由 ImageSource 类型转换器加载），PNG/JPG/BMP 等静态图天然单帧。</description></item>
    /// <item><description>帧来源：<c>Image</c> 赋为 <c>BitmapFrame</c>（自带 <c>Decoder</c>）时直接取其 <c>Frames</c>；赋为带 <c>UriSource</c> 的 <c>BitmapImage</c> 时用 <see cref="BitmapDecoder"/> 重新解码取帧。取不到多帧即按静态图处理。</description></item>
    /// <item><description><c>ImageAnimator.Animate / StopAnimate / UpdateFrames</c> + 帧回调 → <see cref="DispatcherTimer"/> 按帧推进；帧延迟读自 <see cref="BitmapMetadata"/> 的 <c>/grctlext/Delay</c>（单位 1/100 秒），缺省或非正按 GIF 惯例补 100 毫秒。</description></item>
    /// <item><description><c>Play / Pause / AutoPlay / IsPlaying / CanAnimate / FrameIndex</c> → 同名成员；<c>Play()</c> 同样会把 <c>AutoPlay</c> 置 true。语义：<c>FrameIndex</c> 仍是"赋值以来推进的帧数"，<c>CanAnimate</c> 仍是"图是否多帧"。</description></item>
    /// <item><description>新增 <see cref="FrameCount"/>（解码出的帧数）与 <see cref="FrameChanged"/>（每帧推进后的回调），对齐任务要求的帧回调语义；蓝本没有独立事件，帧通知内藏在 Invalidate 里。</description></item>
    /// <item><description><c>SizeMode</c>（<c>PictureBoxSizeMode</c>）→ 同名属性，类型换成 WPF 标准 <see cref="Stretch"/>：<c>Zoom→Uniform</c>（等比居中）、<c>StretchImage→Fill</c>（铺满拉伸）、<c>Normal→None</c>（Padding 左上角原尺寸）；蓝本的 <c>CenterImage</c> 在 <see cref="Stretch"/> 中无对应成员，取舍为用 <c>None</c> + Padding 近似，另额外支持 <see cref="Stretch.UniformToFill"/>。</description></item>
    /// <item><description>圆角裁剪 <c>SetClip(RoundedRect)</c> → <c>PushClip(RectangleGeometry)</c>；<c>DrawElevationBorder / ControlStrokeDefault</c> 描边 → <see cref="FluentPainting.DrawElevationBorder"/> 与同名令牌。</description></item>
    /// <item><description><c>TabStop=false + Selectable=false</c> → <c>Focusable=false</c>；默认 <c>Size=160x160</c> → <see cref="MeasureOverride"/> 的自然尺寸。</description></item>
    /// <item><description><c>Dispose</c> 里 <c>StopAnimate</c> → <c>Unloaded</c> 停表；帧画刷/位图由 WPF GC 管理，无需手工释放。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Image")]
    [Description("Fluent 动图控件：圆角表面内播放 GIF，可暂停、可回调。")]
    public class FluentGifImage : Control
    {
        /// <summary>无约束时申请的默认宽（蓝本默认 Size 的 160）。</summary>
        public const double PreferredWidth = 160;

        /// <summary>无约束时申请的默认高（蓝本默认 Size 的 160）。</summary>
        public const double PreferredHeight = 160;

        /// <summary>帧延迟元数据缺失或非法时的兜底时长（毫秒），GIF 惯例的最小可见节奏。</summary>
        public const int DefaultFrameDelayMs = 100;

        /// <summary>蓝本 <c>OnPaint</c> 里边框绘制用的内缩半像素，避免 1 DIP 描边被裁掉一半。</summary>
        private const double BorderInset = 0.5;

        private readonly DispatcherTimer _timer;
        private readonly List<BitmapSource> _frames = new List<BitmapSource>();
        private readonly List<int> _delaysMs = new List<int>();
        private int _frameIndex;
        private bool _playing;

        static FluentGifImage()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentGifImage), new FrameworkPropertyMetadata(typeof(FluentGifImage)));
        }

        /// <summary>创建动图宿主。</summary>
        public FluentGifImage()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;

            _timer = new DispatcherTimer();
            _timer.Tick += delegate { AdvanceFrame(); };

            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                if (AutoPlay)
                {
                    StartAnimate();
                }
            };
            Unloaded += delegate
            {
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                StopAnimate();
            };
            IsEnabledChanged += delegate { InvalidateVisual(); };
        }

        /// <summary>要显示的图片；动图格式会逐帧播放。对应蓝本的 <c>Image</c>，类型换成 <see cref="ImageSource"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("显示的图片，GIF 逐帧播放。")]
        public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
            "Image",
            typeof(ImageSource),
            typeof(FluentGifImage),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnImagePropertyChanged));

        /// <summary>显示的图片，见 <see cref="ImageProperty"/>。</summary>
        public ImageSource Image
        {
            get { return (ImageSource)GetValue(ImageProperty); }
            set { SetValue(ImageProperty, value); }
        }

        /// <summary>图片铺排方式，对应蓝本的 <c>SizeMode</c>；类型换成 <see cref="Stretch"/>（映射见类注释），默认 <c>Uniform</c> 对应蓝本的 Zoom。</summary>
        [Category("Fluent UI")]
        [DefaultValue(Stretch.Uniform)]
        [Description("图片铺排方式。")]
        public static readonly DependencyProperty SizeModeProperty = DependencyProperty.Register(
            "SizeMode",
            typeof(Stretch),
            typeof(FluentGifImage),
            new FrameworkPropertyMetadata(Stretch.Uniform, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>铺排方式，见 <see cref="SizeModeProperty"/>。</summary>
        public Stretch SizeMode
        {
            get { return (Stretch)GetValue(SizeModeProperty); }
            set { SetValue(SizeModeProperty, value); }
        }

        /// <summary>圆角半径（DIP），对应蓝本的 <c>CornerRadius</c>；0 保持直角。</summary>
        [Category("Fluent UI")]
        [DefaultValue(4)]
        [Description("圆角裁剪半径，0 为直角。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(int),
            typeof(FluentGifImage),
            new FrameworkPropertyMetadata(4, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNonNegative));

        /// <summary>圆角半径，见 <see cref="CornerRadiusProperty"/>。</summary>
        public int CornerRadius
        {
            get { return (int)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>是否绘制 Fluent 立体描边，对应蓝本的 <c>ShowBorder</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否绘制表面描边。")]
        public static readonly DependencyProperty ShowBorderProperty = DependencyProperty.Register(
            "ShowBorder",
            typeof(bool),
            typeof(FluentGifImage),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否绘制描边，见 <see cref="ShowBorderProperty"/>。</summary>
        public bool ShowBorder
        {
            get { return (bool)GetValue(ShowBorderProperty); }
            set { SetValue(ShowBorderProperty, value); }
        }

        /// <summary>赋值动图后立即开始播放，对应蓝本的 <c>AutoPlay</c>；关掉即暂停。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("赋值动图后自动播放。")]
        public static readonly DependencyProperty AutoPlayProperty = DependencyProperty.Register(
            "AutoPlay",
            typeof(bool),
            typeof(FluentGifImage),
            new PropertyMetadata(true, OnAutoPlayPropertyChanged));

        /// <summary>是否自动播放，见 <see cref="AutoPlayProperty"/>。</summary>
        public bool AutoPlay
        {
            get { return (bool)GetValue(AutoPlayProperty); }
            set { SetValue(AutoPlayProperty, value); }
        }

        /// <summary>每帧推进后触发（对应任务语义里的"帧回调"；蓝本无独立事件，帧通知内藏在重绘里）。</summary>
        [Category("Fluent UI")]
        [Description("每帧推进后触发。")]
        public event EventHandler FrameChanged;

        /// <summary>是否正在逐帧推进，对应蓝本的 <c>IsPlaying</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsPlaying
        {
            get { return _playing; }
        }

        /// <summary>当前图片是否携带多个可播放帧，对应蓝本的 <c>CanAnimate</c>（<c>ImageAnimator.CanAnimate</c> → 解码帧数 &gt; 1）。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CanAnimate
        {
            get { return _frames.Count > 1; }
        }

        /// <summary>解码出的帧数；静态图为 1，未赋图为 0。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int FrameCount
        {
            get { return _frames.Count; }
        }

        /// <summary>自图片赋值以来推进的帧数；静态图恒为 0，对应蓝本的 <c>FrameIndex</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int FrameIndex
        {
            get { return _frameIndex; }
        }

        /// <summary>开始逐帧推进（同时把 <see cref="AutoPlay"/> 置真），对应蓝本的 <c>Play</c>。</summary>
        public void Play()
        {
            SetCurrentValue(AutoPlayProperty, true);
            StartAnimate();
            InvalidateVisual();
        }

        /// <summary>冻结在当前帧，对应蓝本的 <c>Pause</c>。</summary>
        public void Pause()
        {
            StopAnimate();
            InvalidateVisual();
        }

        /// <summary>自然尺寸：无约束时给蓝本默认的 160x160。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height;
            return new Size(width, height);
        }

        /// <summary>绘制：圆角裁剪内画当前帧，按 <see cref="SizeMode"/> 铺排，再按需补立体描边。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            FluentPalette palette = ApplicationThemeManager.Palette;
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                Rect surface = new Rect(0, 0, ActualWidth, ActualHeight);
                int radius = CornerRadius;

                if (radius > 0)
                {
                    drawingContext.PushClip(new RectangleGeometry(surface, radius, radius));
                }

                ImageSource frame = CurrentFrame();
                if (frame != null)
                {
                    drawingContext.DrawImage(frame, FitBounds(surface, frame));
                }

                if (radius > 0)
                {
                    drawingContext.Pop();
                }

                if (!ShowBorder)
                {
                    return;
                }

                Rect edge = new Rect(BorderInset, BorderInset, Math.Max(0, surface.Width - 1), Math.Max(0, surface.Height - 1));
                if (radius > 0)
                {
                    FluentPainting.DrawElevationBorder(drawingContext, palette, edge, radius);
                }
                else
                {
                    drawingContext.DrawRectangle(null, new Pen(palette.ControlStrokeDefaultBrush, 1), edge);
                }
            }
        }

        /// <summary>当前该显示的一帧：动画中取帧表，否则取原图。</summary>
        private ImageSource CurrentFrame()
        {
            if (_frames.Count > 1 && _frameIndex >= 0 && _frameIndex < _frames.Count)
            {
                return _frames[_frameIndex];
            }

            return Image;
        }

        /// <summary>按 <see cref="SizeMode"/> 算摆放框（蓝本 <c>FitBounds / ZoomBounds</c> 等价，含 Padding）。</summary>
        private Rect FitBounds(Rect surface, ImageSource frame)
        {
            Thickness padding = Padding;
            double areaWidth = Math.Max(1, surface.Width - padding.Left - padding.Right);
            double areaHeight = Math.Max(1, surface.Height - padding.Top - padding.Bottom);
            double naturalWidth = NaturalWidth(frame);
            double naturalHeight = NaturalHeight(frame);

            switch (SizeMode)
            {
                case Stretch.None:
                    return new Rect(padding.Left, padding.Top, naturalWidth, naturalHeight);

                case Stretch.Fill:
                    return new Rect(padding.Left, padding.Top, Math.Max(0, areaWidth), Math.Max(0, areaHeight));

                case Stretch.UniformToFill:
                    if (naturalWidth <= 0 || naturalHeight <= 0)
                    {
                        return new Rect(padding.Left, padding.Top, areaWidth, areaHeight);
                    }

                    double fillScale = Math.Max(areaWidth / naturalWidth, areaHeight / naturalHeight);
                    double fillWidth = naturalWidth * fillScale;
                    double fillHeight = naturalHeight * fillScale;
                    return new Rect(padding.Left + (areaWidth - fillWidth) / 2, padding.Top + (areaHeight - fillHeight) / 2, fillWidth, fillHeight);

                default:
                    if (naturalWidth <= 0 || naturalHeight <= 0)
                    {
                        return new Rect(padding.Left, padding.Top, areaWidth, areaHeight);
                    }

                    double scale = Math.Min(areaWidth / naturalWidth, areaHeight / naturalHeight);
                    double width = Math.Max(1, Math.Round(naturalWidth * scale));
                    double height = Math.Max(1, Math.Round(naturalHeight * scale));
                    return new Rect(padding.Left + (areaWidth - width) / 2, padding.Top + (areaHeight - height) / 2, width, height);
            }
        }

        /// <summary>图片换源：停表、清帧表、重新解码；开了 <see cref="AutoPlay"/> 即续播（蓝本 Image setter 同款流程）。</summary>
        private static void OnImagePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGifImage gif = (FluentGifImage)d;
            if (ReferenceEquals(e.OldValue, e.NewValue))
            {
                return;
            }

            gif.StopAnimate();
            gif._frameIndex = 0;
            gif.DecodeFrames(e.NewValue as ImageSource);
            if (gif.AutoPlay)
            {
                gif.StartAnimate();
            }

            gif.InvalidateVisual();
        }

        private static void OnAutoPlayPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentGifImage gif = (FluentGifImage)d;
            if ((bool)e.NewValue)
            {
                gif.StartAnimate();
            }
            else
            {
                gif.StopAnimate();
            }
        }

        /// <summary>
        /// 解码帧表。路径一：<see cref="BitmapFrame"/> 自带 <see cref="BitmapDecoder"/>，直接复用其 Frames；
        /// 路径二：带绝对 <see cref="System.Windows.Media.Imaging.BitmapImage.UriSource"/> 的 <see cref="BitmapImage"/>，就地重新解码（非位图源/解码失败按静态图兜底）。
        /// </summary>
        private void DecodeFrames(ImageSource source)
        {
            _frames.Clear();
            _delaysMs.Clear();

            if (source == null)
            {
                return;
            }

            BitmapDecoder decoder = null;
            BitmapFrame frame = source as BitmapFrame;
            if (frame != null)
            {
                try
                {
                    decoder = frame.Decoder;
                }
                catch (NotSupportedException)
                {
                    decoder = null;
                }
            }

            if (decoder == null)
            {
                BitmapImage bitmap = source as BitmapImage;
                if (bitmap != null && bitmap.UriSource != null && bitmap.UriSource.IsAbsoluteUri && bitmap.StreamSource == null)
                {
                    decoder = TryCreateDecoder(bitmap.UriSource);
                }
            }

            if (decoder != null && decoder.Frames.Count > 1)
            {
                for (int i = 0; i < decoder.Frames.Count; i++)
                {
                    BitmapFrame entry = decoder.Frames[i];
                    _frames.Add(entry);
                    _delaysMs.Add(ReadFrameDelayMs(entry));
                }

                return;
            }

            _frames.Add(source as BitmapSource);
            _delaysMs.Add(DefaultFrameDelayMs);
        }

        /// <summary>Uri → BitmapDecoder；Uri 无法直接开流时（如 pack://）退到应用级资源流，全部失败返回 null。</summary>
        private static BitmapDecoder TryCreateDecoder(Uri uri)
        {
            try
            {
                if (uri.Scheme == Uri.UriSchemeFile)
                {
                    using (Stream stream = File.OpenRead(uri.LocalPath))
                    {
                        return BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnLoad);
                    }
                }

                return BitmapDecoder.Create(uri, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnLoad);
            }
            catch (Exception)
            {
                // 解码不了就按静态图处理，绝不让宿主因为一张坏图崩掉
                return null;
            }
        }

        /// <summary>读帧延迟：GIF 图形控制扩展块 <c>/grctlext/Delay</c>，单位 1/100 秒；缺失或 0 按惯例补默认值。</summary>
        private static int ReadFrameDelayMs(BitmapFrame frame)
        {
            try
            {
                BitmapMetadata metadata = frame.Metadata as BitmapMetadata;
                if (metadata != null && metadata.GetQuery("/grctlext/Delay") != null)
                {
                    int hundredths = Convert.ToInt32(metadata.GetQuery("/grctlext/Delay"));
                    if (hundredths > 0)
                    {
                        return hundredths * 10;
                    }
                }
            }
            catch (Exception)
            {
                // 非 GIF 元数据布局，兜底默认帧长
            }

            return DefaultFrameDelayMs;
        }

        /// <summary>开始推进帧：仅多帧图有效，表长 = 当前帧应停留的时长。</summary>
        private void StartAnimate()
        {
            if (_playing || !CanAnimate || !IsLoaded)
            {
                return;
            }

            _playing = true;
            _timer.Interval = TimeSpan.FromMilliseconds(CurrentDelayMs());
            _timer.Start();
        }

        /// <summary>停止推进帧（卸载与换源都会走到，杜绝控件销毁后仍有帧回调）。</summary>
        private void StopAnimate()
        {
            if (!_playing)
            {
                return;
            }

            _timer.Stop();
            _playing = false;
        }

        /// <summary>定时器一跳：推进帧号、按新帧重设停留时长、通知并重绘。</summary>
        private void AdvanceFrame()
        {
            if (!_playing || _frames.Count <= 1)
            {
                StopAnimate();
                return;
            }

            _frameIndex = (_frameIndex + 1) % _frames.Count;
            _timer.Interval = TimeSpan.FromMilliseconds(CurrentDelayMs());
            InvalidateVisual();

            EventHandler handler = FrameChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>当前帧应停留的毫秒数。</summary>
        private int CurrentDelayMs()
        {
            if (_frameIndex >= 0 && _frameIndex < _delaysMs.Count)
            {
                return _delaysMs[_frameIndex];
            }

            return DefaultFrameDelayMs;
        }

        /// <summary>优先取逻辑宽度（DPI 感知），退化时取像素宽。</summary>
        private static double NaturalWidth(ImageSource image)
        {
            double w = image.Width;
            return !double.IsNaN(w) && w > 0 ? w : FluentPainting.PixelWidth(image);
        }

        /// <summary>优先取逻辑高度（DPI 感知），退化时取像素高。</summary>
        private static double NaturalHeight(ImageSource image)
        {
            double h = image.Height;
            return !double.IsNaN(h) && h > 0 ? h : FluentPainting.PixelHeight(image);
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 0 ? 0 : value;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
