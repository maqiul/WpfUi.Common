using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 状态栏条目：状态栏里的一个信息单元，可带前置图标、可占满剩余宽度、可点击。
    /// 对应 WinformUi 的 <c>FluentStatusStrip</c> 里挂的原生 <c>ToolStripItem</c>
    /// （标签 / 按钮 / 弹簧三类语义合并成本类型）。
    /// <para>
    /// 属性映射：<c>Text</c> → <see cref="ContentControl.Content"/>（字符串直接写，数据项走 <c>ContentTemplate</c>）；
    /// <c>ToolStripItem.Spring</c> → <see cref="IsSpring"/>；<c>ToolTipText</c> → <see cref="ToolTipText"/>
    /// （受所属栏 <see cref="FluentStatusStrip.ShowItemToolTips"/> 开关约束）；
    /// <c>ToolStripButton.Click</c> → <see cref="ClickEvent"/>；<c>ForeColor / BackColor</c> 不再逐条刷色，
    /// 统一交给 <see cref="Appearance"/> 走库内外观令牌矩阵（蓝本把所有条目一律刷成栏底色）。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("Click")]
    [Description("Fluent 状态栏条目，支持图标、弹簧占位与点击。")]
    public class FluentStatusStripItem : ContentControl, IAppearanceControl, IIconControl
    {
        /// <summary>条目被点击时触发，冒泡到 <see cref="FluentStatusStrip"/> 即其 <see cref="FluentStatusStrip.ItemClickEvent"/>。</summary>
        public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
            "Click",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(FluentStatusStripItem));

        /// <summary><see cref="ClickEvent"/> 的 CLR 包装。</summary>
        [Category("Fluent UI")]
        [Description("点击条目时触发。")]
        public event RoutedEventHandler Click
        {
            add { AddHandler(ClickEvent, value); }
            remove { RemoveHandler(ClickEvent, value); }
        }

        static FluentStatusStripItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentStatusStripItem), new FrameworkPropertyMetadata(typeof(FluentStatusStripItem)));
            FocusableProperty.OverrideMetadata(typeof(FluentStatusStripItem), new FrameworkPropertyMetadata(false));
            KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(FluentStatusStripItem), new FrameworkPropertyMetadata(false));
        }

        /// <summary>创建状态栏条目。</summary>
        public FluentStatusStripItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            AppearanceBehavior.SetApplyAppearance(this, true);
        }

        /// <summary>前置图标，可直接赋值 <c>SymbolRegular</c> 枚举；留空则不显示。</summary>
        [Category("Fluent UI")]
        [Description("条目前置图标，可直接赋值 SymbolRegular 枚举。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentStatusStripItem),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        /// <summary>条目前置图标，见 <see cref="IconProperty"/>。</summary>
        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>条目配色语义，决定文字与悬停底色；默认 <see cref="ControlAppearance.Transparent"/>（状态栏条目平时不应有底色）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(ControlAppearance.Transparent)]
        [Description("条目配色外观，默认透明以贴合状态栏底色。")]
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
            "Appearance",
            typeof(ControlAppearance),
            typeof(FluentStatusStripItem),
            new PropertyMetadata(ControlAppearance.Transparent, OnAppearanceChanged));

        /// <summary>条目配色外观，见 <see cref="AppearanceProperty"/>。</summary>
        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        /// <summary>
        /// 弹簧占位：为真时该条目吃掉状态栏里剩余的横向空间（对应 <c>ToolStripItem.Spring</c>），
        /// 多个弹簧条目平分剩余宽度。蓝本的「右对齐」在 WPF 里即「左组 + 一个弹簧 + 右组」。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("占满剩余宽度，用于把后续条目推到右端。")]
        public static readonly DependencyProperty IsSpringProperty = DependencyProperty.Register(
            "IsSpring",
            typeof(bool),
            typeof(FluentStatusStripItem),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否占满剩余宽度，见 <see cref="IsSpringProperty"/>。</summary>
        public bool IsSpring
        {
            get { return (bool)GetValue(IsSpringProperty); }
            set { SetValue(IsSpringProperty, value); }
        }

        /// <summary>悬停提示文字；所属栏关掉 <see cref="FluentStatusStrip.ShowItemToolTips"/> 时不显示。</summary>
        [Category("Fluent UI")]
        [Description("悬停提示文字。")]
        public static readonly DependencyProperty ToolTipTextProperty = DependencyProperty.Register(
            "ToolTipText",
            typeof(string),
            typeof(FluentStatusStripItem),
            new PropertyMetadata(string.Empty));

        /// <summary>悬停提示文字，见 <see cref="ToolTipTextProperty"/>。</summary>
        public string ToolTipText
        {
            get { return (string)GetValue(ToolTipTextProperty); }
            set { SetValue(ToolTipTextProperty, value ?? string.Empty); }
        }

        /// <summary>条目是否响应点击并给出悬停底色；关掉后即为纯信息标签（蓝本 <c>ToolStripLabel</c> 的观感）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否响应点击并显示悬停底色。")]
        public static readonly DependencyProperty IsInteractiveProperty = DependencyProperty.Register(
            "IsInteractive",
            typeof(bool),
            typeof(FluentStatusStripItem),
            new PropertyMetadata(true));

        /// <summary>是否响应点击，见 <see cref="IsInteractiveProperty"/>。</summary>
        public bool IsInteractive
        {
            get { return (bool)GetValue(IsInteractiveProperty); }
            set { SetValue(IsInteractiveProperty, value); }
        }

        /// <summary>左键抬起时抛出 <see cref="ClickEvent"/>（仅 <see cref="IsInteractive"/> 为真）。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (IsInteractive)
            {
                RaiseEvent(new RoutedEventArgs(ClickEvent, this));
            }
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            AppearanceBehavior.Refresh((Control)d);
        }
    }

    /// <summary>
    /// Fluent 状态栏：贴着窗口底边的横条，左侧放状态文字、弹簧占位、右侧放进度或操作条目。
    /// 对应 WinformUi 的 <c>FluentStatusStrip</c>（那边直接继承原生 <c>StatusStrip</c> 并换成
    /// <c>FluentToolStripRenderer</c> 自绘底色与顶部分隔线）。
    /// <para>
    /// WPF 里没有 <c>StatusStrip</c>，这里改为 <see cref="ItemsControl"/> 承载
    /// <see cref="FluentStatusStripItem"/> 条目：
    /// <list type="bullet">
    /// <item>蓝本的 <c>Dock = Bottom</c> 由宿主自行写 <c>VerticalAlignment="Bottom"</c> 或放进
    /// <c>DockPanel</c>（<c>DockPanel.Dock="Bottom"</c>），样式里已给 <c>HorizontalAlignment=Stretch</c>；</item>
    /// <item>蓝本的固定 <c>Height = 24 / 28</c> 转为样式里的 <c>MinHeight</c>，条目变高时状态栏自然长高；</item>
    /// <item>蓝本的 <c>FluentTypography.Caption</c> 转为 <c>FontSize = CaptionFontSize</c> 令牌；</item>
    /// <item>渲染器的「填 <c>SolidBackgroundFillSecondary</c> + 顶边画 <c>DividerStrokeDefault</c>」
    /// 落到样式的 <c>Background</c> 与一条顶部 <c>Border</c>，主题切换由 DynamicResource 自动跟上；</item>
    /// <item><c>GripStyle.Hidden / SizingGrip</c> 保留为 <see cref="SizingGrip"/>，默认关；
    /// <c>ShowItemToolTips</c> 保留为同名属性，映射到条目的 <see cref="ToolTipService"/>；</item>
    /// <item>条目上色由 <see cref="FluentStatusStripItem"/> 自己负责，蓝本
    /// <c>OnItemAdded</c> 里逐项刷 <c>BackColor / ForeColor</c> 的动作因此不需要移植。</item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Items")]
    [Description("Fluent 状态栏：底部信息条，条目支持图标、外观语义、弹簧占位与点击。")]
    public class FluentStatusStrip : ItemsControl
    {
        /// <summary>状态栏默认最小高度（DIP），与 WinformUi 的 <c>Height = 28</c> 对齐。</summary>
        public const double DefaultMinHeight = 28;

        /// <summary>条目之间的默认间距（DIP）。</summary>
        public const double DefaultGap = 8;

        static FluentStatusStrip()
        {
            FluentContainerDefaults.Apply(typeof(FluentStatusStrip));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentStatusStrip), new FrameworkPropertyMetadata(typeof(FluentStatusStrip)));
        }

        /// <summary>创建状态栏。</summary>
        public FluentStatusStrip()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>条目被点击时冒泡上来，负载是条目容器本身（对应蓝本给 <c>ToolStripItem.Click</c> 挂处理器）。</summary>
        public static readonly RoutedEvent ItemClickEvent = EventManager.RegisterRoutedEvent(
            "ItemClick",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(FluentStatusStrip));

        /// <summary><see cref="ItemClickEvent"/> 的 CLR 包装。</summary>
        [Category("Fluent UI")]
        [Description("状态栏条目被点击时触发。")]
        public event RoutedEventHandler ItemClick
        {
            add { AddHandler(ItemClickEvent, value); }
            remove { RemoveHandler(ItemClickEvent, value); }
        }

        /// <summary>是否显示条目的悬停提示，对应蓝本的 <c>ShowItemToolTips</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示条目的悬停提示。")]
        public static readonly DependencyProperty ShowItemToolTipsProperty = DependencyProperty.Register(
            "ShowItemToolTips",
            typeof(bool),
            typeof(FluentStatusStrip),
            new PropertyMetadata(true, OnShowItemToolTipsChanged));

        /// <summary>条目悬停提示开关，见 <see cref="ShowItemToolTipsProperty"/>。</summary>
        public bool ShowItemToolTips
        {
            get { return (bool)GetValue(ShowItemToolTipsProperty); }
            set { SetValue(ShowItemToolTipsProperty, value); }
        }

        /// <summary>是否在右端画缩放把手圆点，对应蓝本的 <c>SizingGrip</c>；蓝本默认关闭，这里同样默认关闭。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("右端是否显示缩放把手圆点。")]
        public static readonly DependencyProperty SizingGripProperty = DependencyProperty.Register(
            "SizingGrip",
            typeof(bool),
            typeof(FluentStatusStrip),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>右端缩放把手圆点开关，见 <see cref="SizingGripProperty"/>。</summary>
        public bool SizingGrip
        {
            get { return (bool)GetValue(SizingGripProperty); }
            set { SetValue(SizingGripProperty, value); }
        }

        /// <summary>条目之间的水平间距（DIP），下发给 <see cref="FluentStatusStripPanel"/>；负值与非有限值按 0 处理，上限 <see cref="MaxGap"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultGap)]
        [Description("条目之间的水平间距。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentStatusStrip),
            new FrameworkPropertyMetadata(DefaultGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceGap));

        /// <summary>缝隙上限（DIP）：只为挡住 <see cref="double.MaxValue"/> 这类一加就溢出的灌入值。</summary>
        public const double MaxGap = 4096;

        /// <summary>缝隙的强制回调：负值与 NaN 收 0，无穷与超界值压到 <see cref="MaxGap"/>。</summary>
        internal static object CoerceGap(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (!(value > 0))
            {
                return 0.0;
            }

            return Math.Min(value, MaxGap);
        }

        /// <summary>条目间距，见 <see cref="GapProperty"/>。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>向 <see cref="ItemsControl.Items"/> 直接放条目时原样使用，不再包一层。</summary>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentStatusStripItem;
        }

        /// <summary>为字符串 / 普通对象生成 <see cref="FluentStatusStripItem"/> 容器，文字取 <c>ToString()</c>。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentStatusStripItem();
        }

        /// <summary>容器就位后补上悬停提示开关与条目内容。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            FluentStatusStripItem container = element as FluentStatusStripItem;
            if (container == null)
            {
                return;
            }

            ToolTipService.SetIsEnabled(container, ShowItemToolTips);

            // 直接把 FluentStatusStripItem 写进 Items 时，容器就是条目本身；
            // 这时再把 Content 指回自己会造出一棵无限嵌套的逻辑树（Measure 阶段栈溢出）。
            if (!ReferenceEquals(container, item))
            {
                container.SetCurrentValue(ContentControl.ContentProperty, item);
            }
        }

        private static void OnShowItemToolTipsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentStatusStrip strip = (FluentStatusStrip)d;
            strip.ApplyToolTipPolicy();
        }

        /// <summary>把提示开关重新下发给已生成的容器（新容器由 <see cref="PrepareContainerForItemOverride"/> 负责）。</summary>
        private void ApplyToolTipPolicy()
        {
            for (int i = 0; i < Items.Count; i++)
            {
                FluentStatusStripItem container = ItemContainerGenerator.ContainerFromIndex(i) as FluentStatusStripItem;
                if (container != null)
                {
                    ToolTipService.SetIsEnabled(container, ShowItemToolTips);
                }
            }
        }
    }

    /// <summary>
    /// 状态栏排版面板：从左到右单行排列条目，并把剩余宽度按 <see cref="FluentStatusStripItem.IsSpring"/>
    /// 分给弹簧条目。WPF 的 <see cref="StackPanel"/> 没有「占满剩余」这一档，故自绘测量。
    /// <para>仅因 <see cref="FluentStatusStrip"/> 的样式需要它而公开，业务代码一般无需直接使用。</para>
    /// </summary>
    [ToolboxItem(false)]
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class FluentStatusStripPanel : Panel
    {
        private static readonly Size UnboundedConstraint = new Size(double.PositiveInfinity, double.PositiveInfinity);

        /// <summary>条目之间的水平间距（DIP），由状态栏样式绑定下发。</summary>
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentStatusStripPanel),
            new FrameworkPropertyMetadata(FluentStatusStrip.DefaultGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, FluentStatusStrip.CoerceGap));

        /// <summary>条目水平间距，见 <see cref="GapProperty"/>。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>先量非弹簧条目，再把剩余宽度平摊给弹簧条目；宿主未限宽时弹簧条目按自然尺寸参与。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            double gap = Gap < 0 ? 0 : Gap;
            double constraint = availableSize.Width;
            bool bounded = !double.IsNaN(constraint) && !double.IsPositiveInfinity(constraint) && constraint > 0;

            List<UIElement> springs = new List<UIElement>();
            double used = 0;
            double tallest = 0;
            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                if (IsSpringChild(child))
                {
                    springs.Add(child);
                    continue;
                }

                child.Measure(UnboundedConstraint);
                used += Sane(child.DesiredSize.Width);
                if (child.DesiredSize.Height > tallest)
                {
                    tallest = child.DesiredSize.Height;
                }
            }

            int gapCount = children.Count > 1 ? children.Count - 1 : 0;
            used += gap * gapCount;

            double each = 0;
            if (springs.Count > 0 && bounded)
            {
                each = Math.Max(0, (constraint - used) / springs.Count);
            }

            for (int i = 0; i < springs.Count; i++)
            {
                UIElement spring = springs[i];
                spring.Measure(bounded ? new Size(each, double.PositiveInfinity) : UnboundedConstraint);
                if (spring.DesiredSize.Height > tallest)
                {
                    tallest = spring.DesiredSize.Height;
                }

                if (!bounded)
                {
                    used += Sane(spring.DesiredSize.Width);
                }
            }

            double width = bounded ? constraint : used;
            return new Size(Math.Max(0, width), Math.Max(0, tallest));
        }

        /// <summary>按测量结果从左到右摆放，弹簧条目吃 <see cref="MeasureOverride"/> 算好的宽度。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            double gap = Gap < 0 ? 0 : Gap;
            double x = 0;
            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                double width = Sane(child.DesiredSize.Width);
                child.Arrange(new Rect(x, 0, width, Math.Max(0, finalSize.Height)));
                x += width + gap;
            }

            return finalSize;
        }

        private static bool IsSpringChild(UIElement child)
        {
            FluentStatusStripItem item = child as FluentStatusStripItem;
            return item != null && item.IsSpring;
        }

        private static double Sane(double value)
        {
            if (double.IsNaN(value) || double.IsNegativeInfinity(value))
            {
                return 0;
            }

            return Math.Max(0, value);
        }
    }

    /// <summary>
    /// Fluent 状态栏：底部条带，顶边一条分隔线，填主题化的次要底色，对应蓝本同名的
    /// <c>FluentStatusBar</c>（蓝本派生自 <c>Panel</c>，子控件直接 <c>Controls.Add</c>）。
    /// <para>
    /// 与 <see cref="FluentStatusStrip"/> 的分工照蓝本：本类是「任意元素自由摆放」的容器，
    /// 内容进 <see cref="ItemsControl.Items"/>，由 <c>DockPanel</c> 排布——直接放 UIElement 时
    /// 可以在元素上写 <c>DockPanel.Dock="Right"</c> 把它推到右端；需要图标 / 弹簧 / 点击语义时用
    /// <see cref="FluentStatusStrip"/>（条目模型 <see cref="FluentStatusStripItem"/>）。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 状态栏：底部条带，顶部分隔线，内容自由摆放。")]
    public class FluentStatusBar : ItemsControl
    {
        /// <summary>蓝本构造里写死的 28px 条带高，这里作为默认最小高度（内容变高时长条自然长高）。</summary>
        public const double DefaultMinHeight = 28;

        static FluentStatusBar()
        {
            FluentContainerDefaults.Apply(typeof(FluentStatusBar));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentStatusBar), new FrameworkPropertyMetadata(typeof(FluentStatusBar)));
        }

        /// <summary>创建状态栏。</summary>
        public FluentStatusBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }
    }
}
