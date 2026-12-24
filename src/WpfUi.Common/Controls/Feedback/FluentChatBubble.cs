using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>气泡处在对话的哪一侧，对应 WinformUi 的 <c>FluentChatPlacement</c>。</summary>
    public enum FluentChatPlacement
    {
        /// <summary>对方：头像在左，中性底色气泡。</summary>
        Left,

        /// <summary>本人：头像在右，强调色底色气泡。</summary>
        Right
    }

    /// <summary>
    /// 聊天气泡：头像圆盘 + 角部压平的气泡（可带指向头像的小尾巴）+ 可选标题行、图片与自动换行正文。
    /// 对应 WinformUi 的 <c>FluentChatBubble</c>（参考实现里的 ChatBox）。
    /// <para>
    /// 蓝本 → WPF 的逐条映射（蓝本是 <c>FluentControlBase</c> 自绘 + <c>AutoSize</c>，这里同为自绘 <see cref="Control"/>）：
    /// <list type="bullet">
    /// <item><description><c>Header / Image / Placement / ShowAvatar / AvatarGlyph / ShowTail / UseAccent / MaxContentWidth / Text</c> → 同名依赖属性；<c>Image</c> 类型由 <c>System.Drawing.Image</c> 换成 <see cref="ImageSource"/>，<c>MaxContentWidth</c> 由 int 换成 double（DIP）。</description></item>
    /// <item><description><c>SizeToContent() / GetPreferredSize / PreferredSize</c>（手工改 <c>Size</c>）→ <see cref="SizeToContent"/> 调 <c>InvalidateMeasure</c>，自然尺寸统一由 <see cref="MeasureOverride"/> 给出；AutoSize 由布局系统天然承担。</description></item>
    /// <item><description><c>Scale()</c>（DPI 换算）→ WPF 全程 DIP，无需换算；蓝本里的整数像素尺寸在本实现里为浮点。</description></item>
    /// <item><description><c>TextRenderer.MeasureText(WordBreak)</c> → <see cref="FormattedText"/> 设 <c>MaxTextWidth</c> 自动按词换行，测量与绘制共用同一对象。</description></item>
    /// <item><description><c>GraphicsPath</c>（四角不同半径 + AddPolygon 尾巴）→ <see cref="PathGeometry"/>，尾角半径同样压平（<c>radius * 0.35</c>，下限 1）。</description></item>
    /// <item><description><c>ControlHelper.GetFill(Primary)</c> 的强调底 → <c>SystemAccentColorPrimaryBrush</c>；中性底 <c>ControlFillDefault</c> 与非强调侧的 <c>CardStrokeDefaultSolid</c> 描边 → 同名令牌画刷（半透明交给 WPF 合成，替代 BlendOverParent）。</description></item>
    /// <item><description>头像圆盘 <c>AccentColor.Blend(FromArgb(accent?190:96, AccentFillDefault), back)</c> → 直接用带该 alpha 的 <c>AccentFillDefault</c> 令牌色画刷，由合成器叠在真实背景上，效果一致且随主题刷新。</description></item>
    /// <item><description>禁用态：蓝本把底色洗淡、文字走 Disabled 令牌 → 底色换 <c>ControlFillDisabled / AccentFillDisabled</c>，文字换 <c>TextFillDisabled / TextOnAccentDisabled</c>。</description></item>
    /// <item><description><c>TabStop = false</c> → <c>Focusable = false</c>。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Text")]
    [Description("Fluent 聊天气泡，带头像、标题行、图片与自动换行正文。")]
    public class FluentChatBubble : Control
    {
        /// <summary>头像圆盘边长（DIP），对应蓝本常量 <c>AvatarBox = 32</c>。</summary>
        public const double AvatarBox = 32;

        /// <summary>头像与气泡的间距，对应蓝本的 <c>AvatarGap = 8</c>。</summary>
        public const double AvatarGap = 8;

        /// <summary>气泡内边距，对应蓝本的 <c>BubblePadding = 10</c>。</summary>
        public const double BubblePadding = 10;

        /// <summary>气泡圆角半径，对应蓝本的 <c>Radius = 8</c>。</summary>
        public const double Radius = 8;

        /// <summary>尾巴向外伸出的宽度，对应蓝本的 <c>TailWidth = 7</c>。</summary>
        public const double TailWidth = 7;

        /// <summary>尾巴沿气泡边缘占用的高度，对应蓝本的 <c>TailHeight = 12</c>。</summary>
        public const double TailHeight = 12;

        /// <summary>标题行与下方内容的间隙，对应蓝本的 <c>HeaderGap = 3</c>。</summary>
        public const double HeaderGap = 3;

        /// <summary>图片与正文的间隙，对应蓝本的 <c>ImageGap = 6</c>。</summary>
        public const double ImageGap = 6;

        /// <summary>正文默认最大宽度（DIP），对应蓝本的 <c>320</c>。</summary>
        public const double DefaultMaxContentWidth = 320;

        /// <summary>正文最大宽度的下限，对应蓝本的 <c>Math.Max(80, value)</c>。</summary>
        public const double MinimumMaxContentWidth = 80;

        /// <summary>尾巴角压平后的半径系数，对应蓝本的 <c>radius * 0.35f</c>。</summary>
        private const float FlatCornerFactor = 0.35f;

        static FluentChatBubble()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentChatBubble), new FrameworkPropertyMetadata(typeof(FluentChatBubble)));
        }

        /// <summary>创建聊天气泡。</summary>
        public FluentChatBubble()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;
            SetCurrentValue(TextProperty, "Message");

            IsEnabledChanged += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>气泡正文上方的小号标题（一般是显示名），对应蓝本的 <c>Header</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("气泡上方的标题文字。")]
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
            "Header",
            typeof(string),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>标题文字，见 <see cref="HeaderProperty"/>。</summary>
        public string Header
        {
            get { return (string)GetValue(HeaderProperty); }
            set { SetValue(HeaderProperty, value); }
        }

        /// <summary>画在气泡内正文上方的图片，对应蓝本的 <c>Image</c>（类型换成 <see cref="ImageSource"/>）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(null)]
        [Description("气泡内的图片。")]
        public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
            "Image",
            typeof(ImageSource),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>气泡内图片，见 <see cref="ImageProperty"/>。</summary>
        public ImageSource Image
        {
            get { return (ImageSource)GetValue(ImageProperty); }
            set { SetValue(ImageProperty, value); }
        }

        /// <summary>气泡所处的一侧，决定头像位置与底色倾向，对应蓝本的 <c>Placement</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentChatPlacement.Left)]
        [Description("气泡所在侧：Left 对方、Right 本人。")]
        public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
            "Placement",
            typeof(FluentChatPlacement),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(FluentChatPlacement.Left, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>所在侧，见 <see cref="PlacementProperty"/>。</summary>
        public FluentChatPlacement Placement
        {
            get { return (FluentChatPlacement)GetValue(PlacementProperty); }
            set { SetValue(PlacementProperty, value); }
        }

        /// <summary>是否绘制头像圆盘，对应蓝本的 <c>ShowAvatar</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示头像圆盘。")]
        public static readonly DependencyProperty ShowAvatarProperty = DependencyProperty.Register(
            "ShowAvatar",
            typeof(bool),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否显示头像，见 <see cref="ShowAvatarProperty"/>。</summary>
        public bool ShowAvatar
        {
            get { return (bool)GetValue(ShowAvatarProperty); }
            set { SetValue(ShowAvatarProperty, value); }
        }

        /// <summary>头像圆盘中心的图标字形，对应蓝本的 <c>AvatarGlyph</c>；<see cref="SymbolRegular.Empty"/> 时只画圆盘。</summary>
        [Category("Fluent UI")]
        [DefaultValue(SymbolRegular.Person24)]
        [Description("头像圆盘内的图标。")]
        public static readonly DependencyProperty AvatarGlyphProperty = DependencyProperty.Register(
            "AvatarGlyph",
            typeof(SymbolRegular),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(SymbolRegular.Person24, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>头像字形，见 <see cref="AvatarGlyphProperty"/>。</summary>
        public SymbolRegular AvatarGlyph
        {
            get { return (SymbolRegular)GetValue(AvatarGlyphProperty); }
            set { SetValue(AvatarGlyphProperty, value); }
        }

        /// <summary>是否在朝头像的一角画出指向尾巴，对应蓝本的 <c>ShowTail</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("是否绘制指向头像的尾巴。")]
        public static readonly DependencyProperty ShowTailProperty = DependencyProperty.Register(
            "ShowTail",
            typeof(bool),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否绘制尾巴，见 <see cref="ShowTailProperty"/>。</summary>
        public bool ShowTail
        {
            get { return (bool)GetValue(ShowTailProperty); }
            set { SetValue(ShowTailProperty, value); }
        }

        /// <summary>本人一侧是否改用强调色底（关掉后与对方一样用中性底），对应蓝本的 <c>UseAccent</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("本人一侧是否使用强调色底。")]
        public static readonly DependencyProperty UseAccentProperty = DependencyProperty.Register(
            "UseAccent",
            typeof(bool),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>是否用强调色底，见 <see cref="UseAccentProperty"/>。</summary>
        public bool UseAccent
        {
            get { return (bool)GetValue(UseAccentProperty); }
            set { SetValue(UseAccentProperty, value); }
        }

        /// <summary>正文换行前的最大宽度（DIP），对应蓝本的 <c>MaxContentWidth</c>；低于 80 的赋值收敛到 80。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultMaxContentWidth)]
        [Description("正文最大宽度，超出自动换行。")]
        public static readonly DependencyProperty MaxContentWidthProperty = DependencyProperty.Register(
            "MaxContentWidth",
            typeof(double),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata(DefaultMaxContentWidth, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceMaxContentWidth));

        /// <summary>正文最大宽度，见 <see cref="MaxContentWidthProperty"/>。</summary>
        public double MaxContentWidth
        {
            get { return (double)GetValue(MaxContentWidthProperty); }
            set { SetValue(MaxContentWidthProperty, value); }
        }

        /// <summary>气泡正文，对应蓝本覆写的 <c>Control.Text</c>；WPF 的 <see cref="Control"/> 没有 Text，这里同名新建。</summary>
        [Category("Fluent UI")]
        [DefaultValue("Message")]
        [Description("气泡正文。")]
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(FluentChatBubble),
            new FrameworkPropertyMetadata("Message", FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>气泡正文，见 <see cref="TextProperty"/>。</summary>
        public string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        /// <summary>
        /// 请求按内容重新测量。蓝本的 <c>SizeToContent()</c> 是直接改 <c>Size</c>，
        /// WPF 里等价的自绘映射是标脏度量、由 <see cref="MeasureOverride"/> 重算。
        /// </summary>
        public void SizeToContent()
        {
            InvalidateMeasure();
        }

        /// <summary>自然尺寸 = 蓝本 <c>MeasureCore / GetPreferredSize</c> 的结果（头像 + 气泡的总包围盒）。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            BubbleLayout layout = BuildLayout();
            return layout.Total;
        }

        /// <summary>绘制：头像圆盘 → 气泡（底 + 尾巴，中性侧再描边）→ 标题 / 正文 / 图片。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                BubbleLayout layout = BuildLayout();
                if (layout.Bubble.Width <= 0 || layout.Bubble.Height <= 0)
                {
                    return;
                }

                FluentPalette palette = ApplicationThemeManager.Palette;
                bool mine = Placement == FluentChatPlacement.Right;
                bool accent = mine && UseAccent;
                bool disabled = !IsEnabled;

                Brush fill = accent
                    ? (disabled ? palette.AccentFillDisabledBrush : palette.SystemAccentColorPrimaryBrush)
                    : (disabled ? palette.ControlFillDisabledBrush : palette.ControlFillDefaultBrush);
                Brush textBrush = accent
                    ? (disabled ? palette.TextOnAccentDisabledBrush : palette.TextOnAccentPrimaryBrush)
                    : (disabled ? palette.TextFillDisabledBrush : palette.TextFillPrimaryBrush);
                Brush headerBrush = disabled
                    ? textBrush
                    : (accent ? palette.TextOnAccentSecondaryBrush : palette.TextFillSecondaryBrush);

                if (ShowAvatar)
                {
                    DrawAvatar(drawingContext, palette, layout.AvatarRect, accent);
                }

                double radius = Radius;
                double flat = Math.Max(1, radius * FlatCornerFactor);
                double bottomLeft = mine ? radius : flat;
                double bottomRight = mine ? flat : radius;

                Geometry body = BuildBubbleGeometry(layout.Bubble, radius, radius, bottomRight, bottomLeft, layout.Tail);
                drawingContext.DrawGeometry(fill, null, body);

                if (!accent)
                {
                    Rect edge = new Rect(
                        layout.Bubble.X + 0.5,
                        layout.Bubble.Y + 0.5,
                        Math.Max(1, layout.Bubble.Width - 1),
                        Math.Max(1, layout.Bubble.Height - 1));
                    Geometry outline = BuildBubbleGeometry(edge, radius, radius, bottomRight, bottomLeft, null);
                    drawingContext.DrawGeometry(null, new Pen(palette.CardStrokeDefaultSolidBrush, 1), outline);
                }

                if (layout.Header != null)
                {
                    drawingContext.DrawText(layout.Header, new Point(layout.HeaderRect.X, layout.HeaderRect.Y));
                }

                if (layout.Content != null)
                {
                    drawingContext.DrawText(layout.Content, new Point(layout.ContentRect.X, layout.ContentRect.Y));
                }

                ImageSource image = Image;
                if (image != null && layout.ImageRect.Width > 0 && layout.ImageRect.Height > 0)
                {
                    drawingContext.DrawImage(image, layout.ImageRect);
                }
            }
        }

        /// <summary>布局计算结果（对应蓝本的私有 <c>BubbleLayout</c> 结构，文字直接带上测量好的 <see cref="FormattedText"/>）。</summary>
        private struct BubbleLayout
        {
            /// <summary>控件自然尺寸。</summary>
            public Size Total;

            /// <summary>气泡矩形。</summary>
            public Rect Bubble;

            /// <summary>头像圆盘矩形（不画头像时为空矩形）。</summary>
            public Rect AvatarRect;

            /// <summary>尾巴三角形（不画尾巴时为 null）。</summary>
            public Point[] Tail;

            /// <summary>标题排版框。</summary>
            public Rect HeaderRect;

            /// <summary>标题文字（无标题时为 null）。</summary>
            public FormattedText Header;

            /// <summary>图片摆放框。</summary>
            public Rect ImageRect;

            /// <summary>正文排版框。</summary>
            public Rect ContentRect;

            /// <summary>正文文字（无正文时为 null）。</summary>
            public FormattedText Content;
        }

        /// <summary>
        /// 复刻蓝本 <c>BuildLayout</c> 的几何：图片先按最大宽等比收、超高再按高反推宽；
        /// 正文按词换行测量；尾巴与头像决定左右内缩（本人侧头像在右）。
        /// </summary>
        private BubbleLayout BuildLayout()
        {
            double pad = BubblePadding;
            double contentMax = Math.Max(1, MaxContentWidth);

            double imageWidth = 0;
            double imageHeight = 0;
            ImageSource image = Image;
            if (image != null)
            {
                double naturalWidth = NaturalWidth(image);
                double naturalHeight = NaturalHeight(image);
                if (naturalWidth > 0 && naturalHeight > 0)
                {
                    imageWidth = Math.Min(contentMax, naturalWidth);
                    imageHeight = Math.Round(naturalHeight * imageWidth / naturalWidth);
                    if (imageHeight < 1)
                    {
                        imageHeight = 1;
                    }

                    if (imageHeight > contentMax)
                    {
                        imageHeight = contentMax;
                        imageWidth = Math.Round(naturalWidth * imageHeight / naturalHeight);
                        if (imageWidth < 1)
                        {
                            imageWidth = 1;
                        }
                    }
                }
            }

            FluentPalette palette = ApplicationThemeManager.Palette;
            FormattedText content = null;
            double textWidth = 0;
            double textHeight = 0;
            string text = Text;
            if (!string.IsNullOrEmpty(text))
            {
                content = CreateWrappedText(text, FluentTypography.BodySize, palette.TextFillPrimaryBrush, contentMax);
                textWidth = Math.Min(contentMax, content.Width);
                textHeight = content.Height;
            }

            double inner = Math.Max(Math.Max(imageWidth, textWidth), 1);
            double bubbleWidth = inner + pad * 2;

            FormattedText header = null;
            double headerTextHeight = 0;
            double headerHeight = 0;
            string headerText = Header;
            if (!string.IsNullOrEmpty(headerText))
            {
                header = CreateWrappedText(headerText, FluentTypography.CaptionSize, palette.TextFillSecondaryBrush, contentMax);
                headerTextHeight = header.Height;
                headerHeight = headerTextHeight + HeaderGap;
            }

            double bubbleHeight = pad * 2 + headerHeight;
            if (imageHeight > 0)
            {
                bubbleHeight += imageHeight + (textHeight > 0 ? ImageGap : 0);
            }

            bubbleHeight += textHeight;

            double tail = ShowTail ? TailWidth : 0;
            double avatarBox = ShowAvatar ? AvatarBox : 0;
            double avatarGap = ShowAvatar ? AvatarGap : 0;
            bool mine = Placement == FluentChatPlacement.Right;

            double leftInset = mine ? tail : Math.Max(tail, avatarBox + avatarGap);
            double rightInset = mine ? Math.Max(tail, avatarBox + avatarGap) : 0;
            double totalWidth = leftInset + bubbleWidth + rightInset;

            BubbleLayout layout = new BubbleLayout();
            layout.Total = new Size(totalWidth, Math.Max(bubbleHeight, avatarBox));
            layout.Bubble = new Rect(leftInset, 0, bubbleWidth, bubbleHeight);
            layout.AvatarRect = avatarBox > 0
                ? new Rect(mine ? leftInset + bubbleWidth + avatarGap : leftInset - avatarBox - avatarGap, 0, avatarBox, avatarBox)
                : new Rect();

            double cursor = pad;
            if (header != null)
            {
                layout.Header = header;
                layout.HeaderRect = new Rect(leftInset + pad, cursor, inner, headerTextHeight);
                cursor += headerHeight;
            }

            if (imageHeight > 0)
            {
                layout.ImageRect = new Rect(leftInset + pad, cursor, imageWidth, imageHeight);
                cursor += imageHeight + (textHeight > 0 ? ImageGap : 0);
            }

            if (content != null)
            {
                layout.Content = content;
                layout.ContentRect = new Rect(leftInset + pad, cursor, inner, textHeight);
            }

            if (ShowTail)
            {
                layout.Tail = TailPoints(layout.Bubble, mine);
            }

            return layout;
        }

        /// <summary>尾巴三角形顶点（蓝本 <c>TailPoints</c> 同款：贴气泡底缘，尖端朝头像一侧外探）。</summary>
        private static Point[] TailPoints(Rect bubble, bool mine)
        {
            double yBase = Math.Max(bubble.Top, bubble.Bottom - 1);
            if (mine)
            {
                return new[]
                {
                    new Point(bubble.Right + TailWidth, yBase - TailHeight * 0.2),
                    new Point(bubble.Right - 1, yBase - TailHeight),
                    new Point(bubble.Right - 1, yBase)
                };
            }

            return new[]
            {
                new Point(bubble.X - TailWidth, yBase - TailHeight * 0.2),
                new Point(bubble.X + 1, yBase - TailHeight),
                new Point(bubble.X + 1, yBase)
            };
        }

        /// <summary>
        /// 四角可不同半径的圆角矩形路径（蓝本 <c>AddBubble</c> 的 PathGeometry 等价），
        /// 尾角压平让尾巴根部顺滑衔接；传入 <paramref name="tail"/> 时把三角并入同一 Fill 几何。
        /// </summary>
        private static Geometry BuildBubbleGeometry(Rect r, double topLeft, double topRight, double bottomRight, double bottomLeft, Point[] tail)
        {
            double tl = Math.Max(0.01, topLeft);
            double tr = Math.Max(0.01, topRight);
            double br = Math.Max(0.01, bottomRight);
            double bl = Math.Max(0.01, bottomLeft);

            PathFigure body = new PathFigure { StartPoint = new Point(r.X + tl, r.Y), IsClosed = true };
            body.Segments.Add(new LineSegment(new Point(r.Right - tr, r.Y), true));
            body.Segments.Add(new ArcSegment(new Point(r.Right, r.Y + tr), new Size(tr, tr), 0, false, SweepDirection.Clockwise, true));
            body.Segments.Add(new LineSegment(new Point(r.Right, r.Bottom - br), true));
            body.Segments.Add(new ArcSegment(new Point(r.Right - br, r.Bottom), new Size(br, br), 0, false, SweepDirection.Clockwise, true));
            body.Segments.Add(new LineSegment(new Point(r.X + bl, r.Bottom), true));
            body.Segments.Add(new ArcSegment(new Point(r.X, r.Bottom - bl), new Size(bl, bl), 0, false, SweepDirection.Clockwise, true));
            body.Segments.Add(new LineSegment(new Point(r.X, r.Y + tl), true));
            body.Segments.Add(new ArcSegment(new Point(r.X + tl, r.Y), new Size(tl, tl), 0, false, SweepDirection.Clockwise, true));

            PathGeometry geometry = new PathGeometry();
            geometry.Figures.Add(body);

            if (tail != null && tail.Length == 3)
            {
                PathFigure tailFigure = new PathFigure { StartPoint = tail[0], IsClosed = true };
                tailFigure.Segments.Add(new LineSegment(tail[1], true));
                tailFigure.Segments.Add(new LineSegment(tail[2], true));
                geometry.Figures.Add(tailFigure);
            }

            geometry.Freeze();
            return geometry;
        }

        /// <summary>画头像圆盘：半透明强调色底 + 居中字形（蓝本 <c>PaintAvatar</c>）。</summary>
        private void DrawAvatar(DrawingContext drawingContext, FluentPalette palette, Rect disc, bool accent)
        {
            if (disc.Width <= 0)
            {
                return;
            }

            Color accentColor = palette.AccentFillDefault;
            byte alpha = (byte)(accent ? 190 : 96);
            SolidColorBrush discBrush = new SolidColorBrush(Color.FromArgb(alpha, accentColor.R, accentColor.G, accentColor.B));
            discBrush.Freeze();
            drawingContext.DrawEllipse(discBrush, null, FluentPainting.Center(disc), disc.Width / 2, disc.Height / 2);

            if (AvatarGlyph == SymbolRegular.Empty)
            {
                return;
            }

            double box = disc.Width * 0.62;
            Rect glyphRect = new Rect(disc.X + (disc.Width - box) / 2, disc.Y + (disc.Height - box) / 2, box, box);
            Brush glyphBrush = IsEnabled ? palette.AccentTextFillPrimaryBrush : palette.TextFillDisabledBrush;
            FluentPainting.DrawGlyph(drawingContext, FluentTypography.Glyph((int)AvatarGlyph), glyphBrush, box * 0.7, glyphRect, this);
        }

        /// <summary>造一段按词换行、限宽不限行数的文字（蓝本 <c>TextRenderer.WordBreak</c> 测量的等价）。</summary>
        private FormattedText CreateWrappedText(string text, double size, Brush brush, double maxWidth)
        {
            Typeface typeface = new Typeface(FluentTypography.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
#if NET46
            // net46 的 FormattedText 还没有 pixelsPerDip 重载（同 FluentPainting 的处理）
            FormattedText formatted = new FormattedText(text ?? string.Empty, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, brush);
#else
            FormattedText formatted = new FormattedText(text ?? string.Empty, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, brush, FluentPainting.PixelsPerDip(this));
#endif
            formatted.MaxTextWidth = FluentPainting.ClampParagraphWidth(maxWidth);
            return formatted;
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

        private static object CoerceMaxContentWidth(DependencyObject d, object baseValue)
        {
            // Math.Max 对 NaN 原样返回，NaN 会被量成 DesiredSize 直接抛「布局测量覆盖不应返回 NaN」
            double value = (double)baseValue;
            return FluentPainting.FiniteAtLeast(value, MinimumMaxContentWidth);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }
    }
}
