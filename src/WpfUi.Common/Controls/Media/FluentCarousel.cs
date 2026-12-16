using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentCarousel"/> 两页之间的切换方式，对应 WinformUi 的同名枚举 <c>FluentCarouselTransition</c>。
    /// </summary>
    public enum FluentCarouselTransition
    {
        /// <summary>新的一页把当前页沿条带推出。</summary>
        Slide,

        /// <summary>两页原地交叉淡入淡出。</summary>
        Fade,

        /// <summary>立即切换，不动画。</summary>
        None
    }

    /// <summary>
    /// 幻灯片图片如何填满画框，对应 WinformUi 的同名枚举 <c>FluentCarouselImageFit</c>。
    /// <para>与 WPF <see cref="Stretch"/> 的对应关系：Zoom→UniformToFill、Fit→Uniform、Stretch→Fill、Center→None。</para>
    /// </summary>
    public enum FluentCarouselImageFit
    {
        /// <summary>等比放大铺满画框，超出部分裁掉。</summary>
        Zoom,

        /// <summary>等比缩到画框内，剩余部分留白。</summary>
        Fit,

        /// <summary>直接拉伸到画框。</summary>
        Stretch,

        /// <summary>按原图尺寸居中摆放。</summary>
        Center
    }

    /// <summary>
    /// <see cref="FluentCarousel"/> 的一页：一张图，图上可叠标题与说明。对应 WinformUi 的 <c>FluentCarouselItem</c>。
    /// <para>
    /// WPF 化的取舍：蓝本是普通对象（GDI+ 每次重绘现读字段，改了立刻见效），这里派生自
    /// <see cref="DependencyObject"/> 并把四个字段做成依赖属性，于是模板绑定能像蓝本的重绘一样
    /// 即时反映运行期的改动；蓝本的 <c>Image</c> 是 <c>System.Drawing.Image</c>，这里换成
    /// <see cref="ImageSource"/>；<c>[TypeConverter(ExpandableObjectConverter)]</c> 是设计器特性，WPF 无对应物，不再保留。
    /// </para>
    /// </summary>
    [Description("Fluent 轮播图的一页：图片 + 可选标题与说明。")]
    public sealed class FluentCarouselItem : DependencyObject
    {
        /// <summary>创建空白的一页。</summary>
        public FluentCarouselItem()
        {
            UpdateHasCaption();
        }

        /// <summary>以图片和标题创建一页。</summary>
        /// <param name="image">页面图片，可为 null。</param>
        /// <param name="title">标题。</param>
        public FluentCarouselItem(ImageSource image, string title)
        {
            Image = image;
            Title = title;
            UpdateHasCaption();
        }

        /// <summary>以图片、标题和说明创建一页。</summary>
        /// <param name="image">页面图片，可为 null。</param>
        /// <param name="title">标题。</param>
        /// <param name="description">说明文字。</param>
        public FluentCarouselItem(ImageSource image, string title, string description)
        {
            Image = image;
            Title = title;
            Description = description;
            UpdateHasCaption();
        }

        /// <summary>页面图片；留空则该页只剩底色，与蓝本一致。</summary>
        [Category("Fluent UI")]
        [Description("页面图片，null 表示只留底色。")]
        public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
            "Image",
            typeof(ImageSource),
            typeof(FluentCarouselItem),
            new PropertyMetadata(null));

        /// <summary>页面图片，见 <see cref="ImageProperty"/>。</summary>
        public ImageSource Image
        {
            get { return GetValue(ImageProperty) as ImageSource; }
            set { SetValue(ImageProperty, value); }
        }

        /// <summary>叠在图片上的主标题。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("叠在图片上的主标题。")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title",
            typeof(string),
            typeof(FluentCarouselItem),
            new PropertyMetadata(string.Empty, OnCaptionTextChanged));

        /// <summary>主标题，见 <see cref="TitleProperty"/>。</summary>
        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value ?? string.Empty); }
        }

        /// <summary>标题下方那行更安静的说明。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("标题下方的说明文字。")]
        public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
            "Description",
            typeof(string),
            typeof(FluentCarouselItem),
            new PropertyMetadata(string.Empty, OnCaptionTextChanged));

        /// <summary>说明文字，见 <see cref="DescriptionProperty"/>。</summary>
        public string Description
        {
            get { return (string)GetValue(DescriptionProperty); }
            set { SetValue(DescriptionProperty, value ?? string.Empty); }
        }

        /// <summary>随页面携带的应用数据，对应蓝本的 <c>Tag</c>。</summary>
        [Category("Fluent UI")]
        [Description("随页面携带的应用数据。")]
        public static readonly DependencyProperty TagProperty = DependencyProperty.Register(
            "Tag",
            typeof(object),
            typeof(FluentCarouselItem),
            new PropertyMetadata(null));

        /// <summary>应用数据，见 <see cref="TagProperty"/>。</summary>
        public object Tag
        {
            get { return GetValue(TagProperty); }
            set { SetValue(TagProperty, value); }
        }

        /// <summary><see cref="HasCaption"/> 的只读依赖属性标识。</summary>
        public static readonly DependencyPropertyKey HasCaptionPropertyKey = DependencyProperty.RegisterReadOnly(
            "HasCaption",
            typeof(bool),
            typeof(FluentCarouselItem),
            new PropertyMetadata(false));

        /// <summary>页面是否带文字说明的依赖属性标识。</summary>
        public static readonly DependencyProperty HasCaptionProperty = HasCaptionPropertyKey.DependencyProperty;

        /// <summary>
        /// 标题与说明是否至少有一个非空。模板据此决定要不要铺那层字幕渐变底，
        /// 省掉蓝本在 <c>PaintCaptions</c> 里做的那次判空。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool HasCaption
        {
            get { return (bool)GetValue(HasCaptionProperty); }
        }

        /// <summary>返回标题，与蓝本一致，便于调试与直接展示。</summary>
        public override string ToString()
        {
            return Title;
        }

        private static void OnCaptionTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCarouselItem item = (FluentCarouselItem)d;
            item.UpdateHasCaption();
        }

        private void UpdateHasCaption()
        {
            string title = GetValue(TitleProperty) as string;
            string description = GetValue(DescriptionProperty) as string;
            bool has = !string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(description);
            if (has != HasCaption)
            {
                SetValue(HasCaptionPropertyKey, has);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentCarousel"/> 的页面集合，对应 WinformUi 的 <c>FluentCarouselItemCollection</c>。
    /// <para>
    /// WPF 化的取舍：蓝本派生自 <c>Collection&lt;T&gt;</c> 并在 Insert / Set / Remove / Clear 后手工
    /// <c>Invalidate()</c>；这里派生自 <see cref="ObservableCollection{T}"/>，同样的四个钩子保留，
    /// 但增删改会自动通知模板里的 <c>PART_SlideHost</c> 与 <c>PART_IndicatorHost</c>，
    /// 宿主不必重绘。集合实现 <see cref="IAddChild"/>，因此 XAML 里可以直接把
    /// <c>&lt;ui:FluentCarouselItem/&gt;</c> 写成轮播的子元素。
    /// </para>
    /// </summary>
    [Description("Fluent 轮播图的页面集合。")]
    public sealed class FluentCarouselItemCollection : ObservableCollection<FluentCarouselItem>, IAddChild
    {
        private readonly FluentCarousel _owner;

        internal FluentCarouselItemCollection(FluentCarousel owner)
        {
            _owner = owner;
        }

        /// <summary>由一张图片和它的标题追加一页。</summary>
        /// <param name="image">页面图片。</param>
        /// <param name="title">页面标题。</param>
        /// <returns>新页面的下标，与蓝本的 <c>Add(Image, string)</c> 一致。</returns>
        public int Add(ImageSource image, string title)
        {
            FluentCarouselItem item = new FluentCarouselItem(image, title);
            Add(item);
            return Count - 1;
        }

        /// <summary>把一页加入集合，供 XAML 内容语法使用。</summary>
        /// <param name="value">必须是 <see cref="FluentCarouselItem"/>。</param>
        void IAddChild.AddChild(object value)
        {
            FluentCarouselItem item = value as FluentCarouselItem;
            if (item == null)
            {
                throw new ArgumentException("轮播集合只能接受 FluentCarouselItem 作为子元素。", "value");
            }

            Add(item);
        }

        /// <summary>集合不接受文本内容。</summary>
        /// <param name="text">XAML 里写下的文本。</param>
        void IAddChild.AddText(string text)
        {
            throw new InvalidOperationException("FluentCarouselItemCollection 不支持文本子元素。");
        }

        protected override void InsertItem(int index, FluentCarouselItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            base.InsertItem(index, item);
            NotifyOwner();
        }

        protected override void SetItem(int index, FluentCarouselItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            base.SetItem(index, item);
            NotifyOwner();
        }

        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            NotifyOwner();
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            NotifyOwner();
        }

        /// <summary>让宿主重算选区与自动播放——整表核对，不逐条处理，XAML 声明式子项也一样覆盖。</summary>
        private void NotifyOwner()
        {
            if (_owner != null)
            {
                _owner.ItemsChanged();
            }
        }
    }

    /// <summary>
    /// 轮播：一次显示一页，底部圆点跳页、两侧箭头翻页，可自动播放，标题与说明直接叠在图上。
    /// 对应 WinformUi 的 <c>FluentCarousel</c>。
    /// <para>
    /// WPF 化的取舍：蓝本是彻底自绘的（<c>DotBounds</c> / <c>ArrowBounds</c> 手算热区，鼠标事件里判命中），
    /// 这里改成模板控件——页面由模板里的 <c>PART_SlideHost</c>（<see cref="ItemsControl"/>）承载，
    /// 圆点是 <c>PART_IndicatorHost</c> 生成的真按钮，箭头是 <c>PART_PreviousButton</c> / <c>PART_NextButton</c>，
    /// 于是 Tab 焦点、悬停、可访问性都白拿；切换动画也从「15 毫秒计时器 + Invalidate」换成
    /// <see cref="UIElement.OpacityProperty"/> 与 <see cref="TranslateTransform"/> 上的动画。
    /// 蓝本的 <c>ImageFit</c> 换算成 <see cref="Stretch"/>，<c>PauseOnHover</c> 换算成
    /// <c>IsMouseOver</c>，<c>ItemClicked(MouseEventArgs)</c> 保留同名事件但参数换成 WPF 的
    /// <see cref="MouseButtonEventArgs"/>（点击坐标取 <c>e.GetPosition(carousel)</c>）。
    /// </para>
    /// <para>
    /// 计时器生命周期：自动播放表只在「已加载 + 可见 + 启用 + 至少两页 + AutoScroll」且（未悬停或关了
    /// <see cref="PauseOnHover"/>）且不在切换动画中时运行；<c>Unloaded</c> 立即停表，
    /// 藏在画廊页后不会继续轮播。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Items")]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    [TemplatePart(Name = FluentCarousel.PartSlideHost, Type = typeof(ItemsControl))]
    [TemplatePart(Name = FluentCarousel.PartIndicatorHost, Type = typeof(ItemsControl))]
    [TemplatePart(Name = FluentCarousel.PartPreviousButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = FluentCarousel.PartNextButton, Type = typeof(ButtonBase))]
    [Description("Fluent 轮播图，支持自动播放、圆点跳页与左右箭头。")]
    public class FluentCarousel : Control
    {
        /// <summary>承载各页幻灯片的 <see cref="ItemsControl"/> 模板部件名。</summary>
        public const string PartSlideHost = "PART_SlideHost";

        /// <summary>承载跳页圆点的 <see cref="ItemsControl"/> 模板部件名。</summary>
        public const string PartIndicatorHost = "PART_IndicatorHost";

        /// <summary>上一页按钮的模板部件名。</summary>
        public const string PartPreviousButton = "PART_PreviousButton";

        /// <summary>下一页按钮的模板部件名。</summary>
        public const string PartNextButton = "PART_NextButton";

        /// <summary>箭头按钮边长（DIP），与蓝本的 <c>ArrowSize</c> 一致。</summary>
        public const double ArrowSize = 32;

        /// <summary>跳页圆点直径（DIP），与蓝本的 <c>DotSize</c> 一致。</summary>
        public const double DotSize = 7;

        /// <summary>圆点之间的间距（DIP），与蓝本的 <c>DotGap</c> 一致。</summary>
        public const double DotGap = 6;

        /// <summary>
        /// 单个圆点按钮的边长（DIP）= <see cref="DotSize" /> + <see cref="DotGap" />。
        /// 蓝本靠 <c>Inflate(4)</c> 放大热区，这里让按钮本体连间距一起吃鼠标，
        /// 于是相邻两颗圆点的可见间距正好等于 <see cref="DotGap" />。
        /// </summary>
        public const double DotHitSize = DotSize + DotGap;

        /// <summary>标题 / 说明那一层底带的高度（DIP），对应蓝本的 <c>CaptionBand</c>。</summary>
        public const double CaptionBand = 62;

        /// <summary>自动播放的最短间隔（毫秒），对应蓝本的 <c>Math.Max(200, value)</c>。</summary>
        public const int MinimumInterval = 200;

        /// <summary>未给定约束时申请的默认宽（对齐蓝本的 <c>Size = 560x260</c>）。</summary>
        public const double PreferredWidth = 560;

        /// <summary>未给定约束时申请的默认高（对齐蓝本的 <c>Size = 560x260</c>）。</summary>
        public const double PreferredHeight = 260;

        private readonly FluentCarouselItemCollection _items;
        private readonly DispatcherTimer _autoTimer;
        private ItemsControl _slideHost;
        private ItemsControl _indicatorHost;
        private ButtonBase _previousButton;
        private ButtonBase _nextButton;
        private int _previousIndex = -1;
        private int _direction = 1;
        private bool _animating;
        private bool _pendingAnimate;

        static FluentCarousel()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCarousel), new FrameworkPropertyMetadata(typeof(FluentCarousel)));
        }

        /// <summary>创建轮播控件。</summary>
        public FluentCarousel()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            _items = new FluentCarouselItemCollection(this);
            SetValue(ItemsPropertyKey, _items);

            _autoTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(DefaultIntervalValue) };
            _autoTimer.Tick += delegate { Next(); };

            Loaded += delegate { UpdateAutoTimer(); };
            Unloaded += delegate { StopAnimation(); _autoTimer.Stop(); };
            IsVisibleChanged += delegate { UpdateAutoTimer(); };
            IsEnabledChanged += delegate { UpdateAutoTimer(); };
            MouseEnter += delegate { UpdateAutoTimer(); };
            MouseLeave += delegate { UpdateAutoTimer(); };
            AddHandler(Button.ClickEvent, new RoutedEventHandler(OnDotClicked));
        }

        /// <summary>正在显示的页发生变化时触发，对应蓝本的 <c>SelectedIndexChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("当前页发生变化时触发。")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>
        /// 点击幻灯片本体（圆点、箭头除外）时触发。蓝本给的是 <c>EventHandler&lt;MouseEventArgs&gt;</c>，
        /// WPF 里换成 <see cref="MouseButtonEventHandler"/>，坐标用 <c>e.GetPosition(carousel)</c> 取。
        /// </summary>
        [Category("Fluent UI")]
        [Description("点击幻灯片本体时触发。")]
        public event MouseButtonEventHandler ItemClicked;

        /// <summary><see cref="Items"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        public static readonly DependencyPropertyKey ItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            "Items",
            typeof(FluentCarouselItemCollection),
            typeof(FluentCarousel),
            new PropertyMetadata(null));

        /// <summary>页面集合依赖属性标识。</summary>
        public static readonly DependencyProperty ItemsProperty = ItemsPropertyKey.DependencyProperty;

        /// <summary>按顺序排列的各页。XAML 里直接写子元素即可填充，也可用 <see cref="AddItem(FluentCarouselItem)"/>。</summary>
        [Category("Fluent UI")]
        [Description("轮播的页面集合。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentCarouselItemCollection Items
        {
            get { return GetValue(ItemsProperty) as FluentCarouselItemCollection; }
        }

        /// <summary>数据源形式的页面；赋值即覆盖 <see cref="Items"/>，其中非 <see cref="FluentCarouselItem"/> 的条目被忽略。</summary>
        [Category("Fluent UI")]
        [Description("页面数据源，赋值后覆盖 Items。")]
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource",
            typeof(IEnumerable),
            typeof(FluentCarousel),
            new PropertyMetadata(null, OnItemsSourceChanged));

        /// <summary>页面数据源，见 <see cref="ItemsSourceProperty"/>。</summary>
        public IEnumerable ItemsSource
        {
            get { return GetValue(ItemsSourceProperty) as IEnumerable; }
            set { SetValue(ItemsSourceProperty, value); }
        }

        /// <summary>
        /// 当前页下标，空集合时为 -1；越界的赋值会被夹到最后一页。
        /// 直接赋值是「跳页」（与蓝本一致，不动画），要带动画请走 <see cref="Next"/> / <see cref="Previous"/> / <see cref="Select"/>。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(-1)]
        [Description("当前页下标，-1 表示无页；赋值即无动画跳页。")]
        public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
            "SelectedIndex",
            typeof(int),
            typeof(FluentCarousel),
            new FrameworkPropertyMetadata(-1, OnSelectedIndexChanged, CoerceSelectedIndex));

        /// <summary>当前页下标，见 <see cref="SelectedIndexProperty"/>。</summary>
        public int SelectedIndex
        {
            get { return (int)GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        /// <summary>一页停留多少毫秒后自动翻到下一页，最小 <see cref="MinimumInterval"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultIntervalValue)]
        [Description("自动播放的停留时长（毫秒）。")]
        public static readonly DependencyProperty IntervalProperty = DependencyProperty.Register(
            "Interval",
            typeof(int),
            typeof(FluentCarousel),
            new PropertyMetadata(DefaultIntervalValue, OnIntervalChanged, CoerceInterval));

        /// <summary>自动播放停留时长（毫秒），见 <see cref="IntervalProperty"/>。</summary>
        public int Interval
        {
            get { return (int)GetValue(IntervalProperty); }
            set { SetValue(IntervalProperty, value); }
        }

        /// <summary>默认自动播放停留时长（毫秒），与蓝本的 <c>_interval</c> 初值一致。</summary>
        private const int DefaultIntervalValue = 4000;

        /// <summary>翻页动画耗时（毫秒），0 表示瞬间切完。</summary>
        [Category("Fluent UI")]
        [DefaultValue(350)]
        [Description("翻页动画时长（毫秒），0 表示瞬切。")]
        public static readonly DependencyProperty TransitionDurationProperty = DependencyProperty.Register(
            "TransitionDuration",
            typeof(int),
            typeof(FluentCarousel),
            new PropertyMetadata(DefaultTransitionDurationValue, null, CoerceNonNegative));

        /// <summary>翻页动画时长（毫秒），见 <see cref="TransitionDurationProperty"/>。</summary>
        public int TransitionDuration
        {
            get { return (int)GetValue(TransitionDurationProperty); }
            set { SetValue(TransitionDurationProperty, value); }
        }

        /// <summary>默认翻页动画时长（毫秒），与蓝本的 <c>_transitionDuration</c> 初值一致。</summary>
        private const int DefaultTransitionDurationValue = 350;

        /// <summary>翻页用滑动、淡入淡出还是直接切。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentCarouselTransition.Slide)]
        [Description("翻页动画类型。")]
        public static readonly DependencyProperty TransitionProperty = DependencyProperty.Register(
            "Transition",
            typeof(FluentCarouselTransition),
            typeof(FluentCarousel),
            new PropertyMetadata(FluentCarouselTransition.Slide));

        /// <summary>翻页动画类型，见 <see cref="TransitionProperty"/>。</summary>
        public FluentCarouselTransition Transition
        {
            get { return (FluentCarouselTransition)GetValue(TransitionProperty); }
            set { SetValue(TransitionProperty, value); }
        }

        /// <summary>图片在画框里的填充方式，模板换算成 <see cref="Stretch"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentCarouselImageFit.Zoom)]
        [Description("图片填充方式。")]
        public static readonly DependencyProperty ImageFitProperty = DependencyProperty.Register(
            "ImageFit",
            typeof(FluentCarouselImageFit),
            typeof(FluentCarousel),
            new FrameworkPropertyMetadata(FluentCarouselImageFit.Zoom, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>图片填充方式，见 <see cref="ImageFitProperty"/>。</summary>
        public FluentCarouselImageFit ImageFit
        {
            get { return (FluentCarouselImageFit)GetValue(ImageFitProperty); }
            set { SetValue(ImageFitProperty, value); }
        }

        /// <summary>是否自动往下翻。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否自动播放。")]
        public static readonly DependencyProperty AutoScrollProperty = DependencyProperty.Register(
            "AutoScroll",
            typeof(bool),
            typeof(FluentCarousel),
            new PropertyMetadata(true, OnAutoScrollChanged));

        /// <summary>是否自动播放，见 <see cref="AutoScrollProperty"/>。</summary>
        public bool AutoScroll
        {
            get { return (bool)GetValue(AutoScrollProperty); }
            set { SetValue(AutoScrollProperty, value); }
        }

        /// <summary>指针停在幻灯片上时是否暂缓自动播放。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("悬停时暂停自动播放。")]
        public static readonly DependencyProperty PauseOnHoverProperty = DependencyProperty.Register(
            "PauseOnHover",
            typeof(bool),
            typeof(FluentCarousel),
            new PropertyMetadata(true, OnPauseOnHoverChanged));

        /// <summary>悬停是否暂停，见 <see cref="PauseOnHoverProperty"/>。</summary>
        public bool PauseOnHover
        {
            get { return (bool)GetValue(PauseOnHoverProperty); }
            set { SetValue(PauseOnHoverProperty, value); }
        }

        /// <summary>是否显示底部跳页圆点。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示底部跳页圆点。")]
        public static readonly DependencyProperty ShowIndicatorsProperty = DependencyProperty.Register(
            "ShowIndicators",
            typeof(bool),
            typeof(FluentCarousel),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否显示圆点，见 <see cref="ShowIndicatorsProperty"/>。</summary>
        public bool ShowIndicators
        {
            get { return (bool)GetValue(ShowIndicatorsProperty); }
            set { SetValue(ShowIndicatorsProperty, value); }
        }

        /// <summary>是否显示左右箭头。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示左右翻页箭头。")]
        public static readonly DependencyProperty ShowArrowsProperty = DependencyProperty.Register(
            "ShowArrows",
            typeof(bool),
            typeof(FluentCarousel),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否显示箭头，见 <see cref="ShowArrowsProperty"/>。</summary>
        public bool ShowArrows
        {
            get { return (bool)GetValue(ShowArrowsProperty); }
            set { SetValue(ShowArrowsProperty, value); }
        }

        /// <summary>是否把标题与说明叠在图片上。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("在图片上叠加标题与说明。")]
        public static readonly DependencyProperty ShowCaptionsProperty = DependencyProperty.Register(
            "ShowCaptions",
            typeof(bool),
            typeof(FluentCarousel),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否叠加字幕，见 <see cref="ShowCaptionsProperty"/>。</summary>
        public bool ShowCaptions
        {
            get { return (bool)GetValue(ShowCaptionsProperty); }
            set { SetValue(ShowCaptionsProperty, value); }
        }

        /// <summary>页数，对应蓝本的 <c>ItemCount</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ItemCount
        {
            get { return _items.Count; }
        }

        /// <summary>是否正处于两页之间的动画里，对应蓝本的 <c>IsAnimating</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsAnimating
        {
            get { return _animating; }
        }

        /// <summary>无限约束下退回蓝本的 560x260；给了有限约束就照约束报，绝不报无限尺寸。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : Math.Max(0, availableSize.Width);
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : Math.Max(0, availableSize.Height);
            return new Size(width, height);
        }

        /// <summary>翻到下一页，到底后回到第一页（带切换动画）。</summary>
        public void Next()
        {
            Advance(1);
        }

        /// <summary>翻到上一页，到顶后回到最后一页（带切换动画）。</summary>
        public void Previous()
        {
            Advance(-1);
        }

        /// <summary>
        /// 带动画跳到某一页：蓝本里这是点圆点走的私有 <c>SelectIndex</c>，这里对外开放。
        /// 下标越界按 <see cref="SelectedIndex"/> 的规则夹取。
        /// </summary>
        /// <param name="index">目标页下标。</param>
        public void Select(int index)
        {
            int count = _items.Count;
            if (count == 0)
            {
                return;
            }

            int target = Math.Max(0, Math.Min(count - 1, index));
            if (target == SelectedIndex)
            {
                return;
            }

            _direction = target > SelectedIndex ? 1 : -1;
            SelectIndex(target, true);
        }

        /// <summary>加入一页，等价于 <c>Items.Add(item)</c>。</summary>
        /// <param name="item">要加入的页面。</param>
        /// <returns>传入的页面，便于链式取用。</returns>
        public FluentCarouselItem AddItem(FluentCarouselItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            _items.Add(item);
            return item;
        }

        /// <summary>以一张图片和标题新建一页并加入（对齐蓝本的 <c>Items.Add(Image, string)</c>）。</summary>
        /// <param name="image">页面图片。</param>
        /// <param name="title">页面标题。</param>
        /// <returns>新建的页面。</returns>
        public FluentCarouselItem AddItem(ImageSource image, string title)
        {
            return AddItem(new FluentCarouselItem(image, title));
        }

        /// <summary>以图片、标题和说明新建一页并加入。</summary>
        /// <param name="image">页面图片。</param>
        /// <param name="title">页面标题。</param>
        /// <param name="description">说明文字。</param>
        /// <returns>新建的页面。</returns>
        public FluentCarouselItem AddItem(ImageSource image, string title, string description)
        {
            return AddItem(new FluentCarouselItem(image, title, description));
        }

        /// <summary>摘掉一页；不在集合里时什么都不做。</summary>
        /// <param name="item">要摘掉的页面。</param>
        public void RemoveItem(FluentCarouselItem item)
        {
            if (item != null)
            {
                _items.Remove(item);
            }
        }

        /// <summary>清空所有页。</summary>
        public void ClearItems()
        {
            _items.Clear();
        }

        /// <summary>模板套上后接管四个部件，并把页面集合交给宿主（模板已绑定时不覆盖）。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_previousButton != null)
            {
                _previousButton.Click -= OnPreviousButtonClick;
            }

            if (_nextButton != null)
            {
                _nextButton.Click -= OnNextButtonClick;
            }

            _slideHost = GetTemplateChild(PartSlideHost) as ItemsControl;
            _indicatorHost = GetTemplateChild(PartIndicatorHost) as ItemsControl;
            _previousButton = GetTemplateChild(PartPreviousButton) as ButtonBase;
            _nextButton = GetTemplateChild(PartNextButton) as ButtonBase;

            if (_previousButton != null)
            {
                _previousButton.Click += OnPreviousButtonClick;
            }

            if (_nextButton != null)
            {
                _nextButton.Click += OnNextButtonClick;
            }

            BindHost(_slideHost);
            BindHost(_indicatorHost);
            ItemsChanged();
        }
        /// <summary>左箭头点击。</summary>
        protected virtual void OnPreviousButtonClick(object sender, RoutedEventArgs e)
        {
            Previous();
        }

        /// <summary>右箭头点击。</summary>
        protected virtual void OnNextButtonClick(object sender, RoutedEventArgs e)
        {
            Next();
        }

        /// <summary>键盘左右键翻页，与蓝本的 <c>OnKeyDown</c> + <c>IsInputKey</c> 等价。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Left)
            {
                Previous();
                e.Handled = true;
            }
            else if (e.Key == Key.Right)
            {
                Next();
                e.Handled = true;
            }
        }

        /// <summary>点在幻灯片本体上（圆点与箭头自己吃掉事件，不会走到这里）时抛 <see cref="ItemClicked"/>。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled || e.Handled)
            {
                return;
            }

            Focus();
            MouseButtonEventHandler handler = ItemClicked;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>由页面集合回调：夹回选区、必要时补第一页，并重排动画与自动播放。</summary>
        internal void ItemsChanged()
        {
            StopAnimation();
            CoerceValue(SelectedIndexProperty);
            if (SelectedIndex < 0 && _items.Count > 0)
            {
                _previousIndex = -1;
                SelectIndex(0, false);
            }

            UpdateAutoTimer();
        }

        private void BindHost(ItemsControl host)
        {
            if (host == null)
            {
                return;
            }

            // 模板里已经用 Binding 挂上 Items 时不能覆盖，本地赋值会把绑定直接打掉
            if (host.ReadLocalValue(ItemsControl.ItemsSourceProperty) == DependencyProperty.UnsetValue)
            {
                host.ItemsSource = _items;
            }
        }

        private void Advance(int step)
        {
            int count = _items.Count;
            if (count == 0)
            {
                return;
            }

            int current = SelectedIndex;
            int target = current < 0
                ? (step > 0 ? 0 : count - 1)
                : (((current + step) % count) + count) % count;
            if (target == current)
            {
                return;
            }

            _direction = step;
            SelectIndex(target, true);
        }

        private void SelectIndex(int index, bool animate)
        {
            _pendingAnimate = animate;
            SelectedIndex = index;
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCarousel carousel = (FluentCarousel)d;
            carousel.ApplySelection(carousel._pendingAnimate);
            carousel._pendingAnimate = false;
        }

        /// <summary>把选区变化落到可视页面上：能动画就动画，否则直接复位。</summary>
        private void ApplySelection(bool animate)
        {
            int current = SelectedIndex;
            int leaving = _previousIndex == current ? -1 : _previousIndex;
            _previousIndex = current;

            UIElement incoming = Container(current);
            UIElement outgoing = Container(leaving);
            if (outgoing != null)
            {
                ClearAnimation(outgoing);
            }

            if (incoming != null)
            {
                ClearAnimation(incoming);
            }

            bool canAnimate = animate && incoming != null && Transition != FluentCarouselTransition.None
                && TransitionDuration > 0 && IsLoaded && IsVisible && IsEnabled;

            if (canAnimate)
            {
                _animating = true;
                incoming.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
                if (outgoing != null)
                {
                    outgoing.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
                }

                if (Transition == FluentCarouselTransition.Fade)
                {
                    AnimateFade(incoming, outgoing);
                }
                else
                {
                    AnimateSlide(incoming, outgoing);
                }
            }
            else
            {
                StopAnimation();
            }

            RaiseSelected();
        }

        private void AnimateFade(UIElement incoming, UIElement leaving)
        {
            Duration duration = new Duration(TimeSpan.FromMilliseconds(TransitionDuration));
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation enter = Fade(incoming, 0d, 1d, duration, ease);
            if (leaving != null)
            {
                Fade(leaving, 1d, 0d, duration, ease);
            }

            enter.Completed += delegate { StopAnimation(); };
        }

        private void AnimateSlide(UIElement incoming, UIElement leaving)
        {
            double distance = Math.Max(1, ActualWidth);
            Duration duration = new Duration(TimeSpan.FromMilliseconds(TransitionDuration));
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            // 蓝本把入场页放在行进方向的反侧（下一页从左边进来），这里按 WinUI 惯例走：
            // 下一页自右侧入场、上一页向左退场，方向语义与 _direction 一致。
            Panel.SetZIndex(incoming, 1);
            DoubleAnimation enter = Shift(incoming, distance * _direction, 0d, duration, ease);
            if (leaving != null)
            {
                Shift(leaving, 0d, -distance * _direction, duration, ease);
            }

            enter.Completed += delegate { StopAnimation(); };
        }

        private static DoubleAnimation Fade(UIElement target, double from, double to, Duration duration, IEasingFunction ease)
        {
            DoubleAnimation animation = new DoubleAnimation(from, to, duration);
            animation.EasingFunction = ease;
            target.BeginAnimation(UIElement.OpacityProperty, animation, HandoffBehavior.Compose);
            return animation;
        }

        private static DoubleAnimation Shift(UIElement target, double from, double to, Duration duration, IEasingFunction ease)
        {
            TranslateTransform transform = target.RenderTransform as TranslateTransform;
            if (transform == null)
            {
                transform = new TranslateTransform();
                target.RenderTransform = transform;
            }

            DoubleAnimation animation = new DoubleAnimation(from, to, duration);
            animation.EasingFunction = ease;
            transform.BeginAnimation(TranslateTransform.XProperty, animation, HandoffBehavior.Compose);
            return animation;
        }

        /// <summary>
        /// 收尾：把动画残留值清干净（否则下一页会停在半透明或半位移上），
        /// 可见性交还给容器样式里的「是不是当前页」触发器，并让自动播放重新计时。
        /// </summary>
        private void StopAnimation()
        {
            bool wasAnimating = _animating;
            _animating = false;
            ResetContainers(_previousIndex);
            if (wasAnimating)
            {
                UpdateAutoTimer();
            }
        }

        private void ResetContainers(int leaving)
        {
            ClearAnimation(Container(SelectedIndex));
            ClearAnimation(Container(leaving));
        }

        private static void ClearAnimation(UIElement target)
        {
            if (target == null)
            {
                return;
            }

            target.BeginAnimation(UIElement.OpacityProperty, null);
            target.ClearValue(UIElement.VisibilityProperty);
            target.ClearValue(Panel.ZIndexProperty);
            TranslateTransform transform = target.RenderTransform as TranslateTransform;
            if (transform != null)
            {
                transform.BeginAnimation(TranslateTransform.XProperty, null);
            }
        }

        private UIElement Container(int index)
        {
            if (_slideHost == null || index < 0 || index >= _items.Count)
            {
                return null;
            }

            return _slideHost.ItemContainerGenerator.ContainerFromIndex(index) as UIElement;
        }

        private void OnDotClicked(object sender, RoutedEventArgs e)
        {
            Button dot = e.OriginalSource as Button;
            if (dot == null || ReferenceEquals(dot, _previousButton) || ReferenceEquals(dot, _nextButton))
            {
                // 箭头也是 Button，Click 会一路冒泡到这里；它们有自己的处理函数，别当成圆点
                return;
            }

            FluentCarouselItem item = dot.DataContext as FluentCarouselItem;
            if (item == null)
            {
                return;
            }

            int index = _items.IndexOf(item);
            if (index < 0)
            {
                return;
            }

            // 事件挂在整个轮播上，幻灯片内容里的 Button 也拿得到条目作 DataContext，
            // 只认指示器宿主里长出来的按钮，否则宿主自己的按钮会被顺手吞掉
            DependencyObject node = dot;
            while (node != null && !ReferenceEquals(node, _indicatorHost))
            {
                node = VisualTreeHelper.GetParent(node);
            }

            if (node == null)
            {
                return;
            }

            Select(index);
            e.Handled = true;
        }

        private void RaiseSelected()
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }

            UpdateAutoTimer();
        }

        /// <summary>按「自动播放 + 至少两页 + 已加载 + 可见 + 启用 + 未悬停 + 不在动画中」决定计时表开停。</summary>
        private void UpdateAutoTimer()
        {
            _autoTimer.Stop();
            if (!AutoScroll || _items.Count < 2 || !IsLoaded || !IsVisible || !IsEnabled || _animating)
            {
                return;
            }

            if (PauseOnHover && IsMouseOver)
            {
                return;
            }

            _autoTimer.Interval = TimeSpan.FromMilliseconds(Interval);
            _autoTimer.Start();
        }

        private static object CoerceSelectedIndex(DependencyObject d, object baseValue)
        {
            FluentCarousel carousel = (FluentCarousel)d;
            int value = (int)baseValue;
            if (value < 0 || carousel._items.Count == 0)
            {
                return -1;
            }

            return Math.Min(value, carousel._items.Count - 1);
        }

        private static object CoerceInterval(DependencyObject d, object baseValue)
        {
            return Math.Max(MinimumInterval, (int)baseValue);
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            return Math.Max(0, (int)baseValue);
        }

        private static void OnIntervalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCarousel)d).UpdateAutoTimer();
        }

        private static void OnAutoScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCarousel)d).UpdateAutoTimer();
        }

        private static void OnPauseOnHoverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCarousel)d).UpdateAutoTimer();
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentCarousel carousel = (FluentCarousel)d;
            carousel._items.Clear();
            IEnumerable source = e.NewValue as IEnumerable;
            if (source == null)
            {
                return;
            }

            // 整表扫描：逐条 Add 的写法会漏掉 XAML 声明式子项与 Reset 通知
            foreach (object entry in source)
            {
                FluentCarouselItem item = entry as FluentCarouselItem;
                if (item != null)
                {
                    carousel._items.Add(item);
                }
            }
        }
    }

    /// <summary>
    /// 判断「容器自己的下标是否就是轮播的当前页」，供模板里给幻灯片容器与圆点打标记。
    /// <para>公开仅因 XAML 模板需要实例化它，属于框架内部支撑件，不要在业务代码里直接使用。</para>
    /// </summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class FluentCarouselIndexEqualsConverter : IMultiValueConverter
    {
        /// <summary>两个下标相等（且都非负）时为 true。</summary>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
            {
                return false;
            }

            if (!(values[0] is int) || !(values[1] is int))
            {
                return false;
            }

            int index = (int)values[0];
            int selected = (int)values[1];
            return index >= 0 && index == selected;
        }

        /// <summary>单向换算，不支持反向。</summary>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 把 <see cref="FluentCarousel.ImageFit"/> 换算成 WPF 的 <see cref="Stretch"/>。
    /// <para>公开仅因 XAML 模板需要实例化它，属于框架内部支撑件，不要在业务代码里直接使用。</para>
    /// </summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class FluentCarouselImageFitConverter : IValueConverter
    {
        /// <summary>Zoom→UniformToFill、Fit→Uniform、Center→None，其余一律 Fill。</summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            FluentCarouselImageFit fit = value is FluentCarouselImageFit
                ? (FluentCarouselImageFit)value
                : FluentCarouselImageFit.Zoom;
            switch (fit)
            {
                case FluentCarouselImageFit.Fit:
                    return Stretch.Uniform;
                case FluentCarouselImageFit.Center:
                    return Stretch.None;
                case FluentCarouselImageFit.Stretch:
                    return Stretch.Fill;
                default:
                    return Stretch.UniformToFill;
            }
        }

        /// <summary>单向换算，不支持反向。</summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
