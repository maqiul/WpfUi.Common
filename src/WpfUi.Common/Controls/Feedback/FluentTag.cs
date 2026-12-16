using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 芯片移除前的可取消事件参数，对应 WinformUi 的 <c>FluentTagCancelEventArgs</c>。
    /// </summary>
    public class FluentTagCancelEventArgs : CancelEventArgs
    {
        /// <summary>创建事件参数。</summary>
        /// <param name="tag">即将被移除的芯片。</param>
        public FluentTagCancelEventArgs(FluentTag tag)
        {
            Tag = tag;
        }

        /// <summary>即将被移除的芯片。</summary>
        public FluentTag Tag { get; private set; }
    }

    /// <summary>
    /// 容器加入 / 移除芯片时的事件参数，对应 WinformUi 的 <c>FluentTagEventArgs</c>。
    /// </summary>
    public class FluentTagEventArgs : EventArgs
    {
        internal FluentTagEventArgs(FluentTag tag)
        {
            Tag = tag;
        }

        /// <summary>被操作的那一枚芯片。</summary>
        public FluentTag Tag { get; private set; }
    }

    /// <summary>
    /// 标签芯片：一枚圆角小胶囊，<see cref="ContentControl.Content"/> 就是它的文字，
    /// 可带前置图标与右侧「×」移除按钮。对应 WinformUi 的 <c>FluentTag</c>。
    /// <para>
    /// WPF 化的取舍：WinForms 那边是 owner-draw，宽度靠 <c>SizeToContent</c> 手算、
    /// 「×」只是一块鼠标热区；这里改用 <see cref="ContentControl"/> 的自然尺寸 + 模板，
    /// 宽度随内容自适应，「×」是真正的 <c>PART_RemoveButton</c> 按钮（可 Tab、可悬停）。
    /// </para>
    /// <para>
    /// 取色不再逐状态手绘，而是交给 <see cref="AppearanceBehavior"/> 走外观令牌矩阵：
    /// 九种 <see cref="Appearance"/> 各自拿到常态 / 悬停 / 禁用三色（蓝本除 Primary 之外一律画成中性灰），
    /// 按下态在表面叠一层 <c>ControlAltFillQuarternaryBrush</c> 半透明蒙版，深浅色主题都看得见。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TagClicked")]
    [TemplatePart(Name = PartRemoveButton, Type = typeof(ButtonBase))]
    [Description("Fluent 标签芯片，可点击并带可选的移除按钮。")]
    public class FluentTag : ContentControl, IAppearanceControl, IIconControl
    {
        /// <summary>移除按钮的模板部件名。</summary>
        public const string PartRemoveButton = "PART_RemoveButton";

        /// <summary>芯片最小高度（DIP），与 WinformUi 的固定 26 对齐。</summary>
        public const double TagHeight = 26;

        /// <summary>「×」热区宽度（DIP），WinformUi 同款 18。</summary>
        public const double RemoveButtonWidth = 18;

        /// <summary>图标与文字之间的间距（DIP）。</summary>
        public const double IconSpacing = 4;

        private bool _bodyPointerDown;
        private bool _canRemoveExplicit;
        private bool _applyingRemovePolicy;
        private ButtonBase _removeButton;

        static FluentTag()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTag), new FrameworkPropertyMetadata(typeof(FluentTag)));
        }

        /// <summary>创建标签芯片。</summary>
        public FluentTag()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>
        /// 芯片文字，命名对齐蓝本的 <c>Text</c>（蓝本继承 WinForms 控件基类的 <c>Text</c> 并重写）。
        /// WPF 侧文字本来就是 <see cref="ContentControl.Content"/>，因此该属性是「按字符串读写 Content」的别名：
        /// 读取时非字符串内容走 <c>ToString()</c>，<c>null</c> 给空串；赋值直接写回 <c>Content</c>，
        /// 所以放图像源等富内容仍用原生的 <see cref="ContentControl.Content"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("芯片文字，等价于按字符串读写 Content。")]
        public string Text
        {
            get
            {
                object content = Content;
                if (content == null)
                {
                    return string.Empty;
                }

                string text = content as string;
                return text ?? content.ToString();
            }
            set { SetCurrentValue(ContentProperty, value); }
        }

        /// <summary>前置图标，可直接赋值 <c>SymbolRegular</c> 枚举；留空则不显示。</summary>
        [Category("Fluent UI")]
        [Description("芯片前置图标，可直接赋值 SymbolRegular 枚举。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(IconElement),
            typeof(FluentTag),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        /// <summary>芯片前置图标。</summary>
        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>配色外观，取值与按钮一致；默认 <see cref="ControlAppearance.Secondary"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(ControlAppearance.Secondary)]
        [Description("芯片配色外观，取色走库统一的外观令牌矩阵。")]
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
            "Appearance",
            typeof(ControlAppearance),
            typeof(FluentTag),
            new PropertyMetadata(ControlAppearance.Secondary, OnAppearanceChanged));

        /// <summary>芯片配色外观。</summary>
        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        /// <summary>是否显示「×」并允许移除。容器级策略只会覆盖没有自己设过本属性的芯片。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("显示右侧移除按钮，并允许通过按钮或 Delete 键移除芯片。")]
        public static readonly DependencyProperty CanRemoveProperty = DependencyProperty.Register(
            "CanRemove",
            typeof(bool),
            typeof(FluentTag),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure, OnCanRemoveChanged));

        /// <summary>是否显示「×」并允许移除。</summary>
        public bool CanRemove
        {
            get { return (bool)GetValue(CanRemoveProperty); }
            set { SetValue(CanRemoveProperty, value); }
        }

        /// <summary>圆角半径（DIP），默认取 <see cref="FluentMetrics.ControlCornerRadius"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentMetrics.ControlCornerRadius)]
        [Description("芯片圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(double),
            typeof(FluentTag),
            new FrameworkPropertyMetadata(FluentMetrics.ControlCornerRadius, FrameworkPropertyMetadataOptions.AffectsMeasure, OnCornerRadiusChanged));

        /// <summary>芯片圆角半径。</summary>
        public double CornerRadius
        {
            get { return (double)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>
        /// <see cref="CornerRadius"/> 的结构体形式：<c>Border.CornerRadius</c> 要的是
        /// <see cref="CornerRadius"/>，而 double 到该结构没有可靠的类型转换，
        /// 故由代码同步，模板只绑这个派生值。
        /// </summary>
        [Browsable(false)]
        public static readonly DependencyProperty SurfaceCornerRadiusProperty = DependencyProperty.Register(
            "SurfaceCornerRadius",
            typeof(CornerRadius),
            typeof(FluentTag),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>供模板绑定的圆角结构体值。</summary>
        public CornerRadius SurfaceCornerRadius
        {
            get { return (CornerRadius)GetValue(SurfaceCornerRadiusProperty); }
        }

        /// <summary><see cref="IsPressed"/> 的只读依赖属性标识，必须先于对外标识声明（静态字段按声明顺序初始化）。</summary>
        private static readonly DependencyPropertyKey IsPressedPropertyKey = DependencyProperty.RegisterReadOnly(
            "IsPressed",
            typeof(bool),
            typeof(FluentTag),
            new FrameworkPropertyMetadata(false));

        /// <summary>指针按在芯片主体上时为真，模板据此叠出按下态蒙版。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty IsPressedProperty = IsPressedPropertyKey.DependencyProperty;

        /// <summary>芯片主体当前是否被按住。</summary>
        public bool IsPressed
        {
            get { return (bool)GetValue(IsPressedProperty); }
        }

        /// <summary>点击芯片主体（「×」之外）时触发，对应 WinformUi 的 <c>TagClicked</c>。</summary>
        [Category("Fluent UI")]
        [Description("点击芯片主体时触发。")]
        public event EventHandler TagClicked;

        /// <summary>移除前触发，置 <see cref="CancelEventArgs.Cancel"/> 可取消本次移除。</summary>
        [Category("Fluent UI")]
        [Description("移除前触发，可取消。")]
        public event EventHandler<FluentTagCancelEventArgs> Removing;

        /// <summary>芯片已从宿主上摘除后触发。</summary>
        [Category("Fluent UI")]
        [Description("芯片已摘除后触发。")]
        public event EventHandler Removed;

        /// <summary>宿主容器是否曾由用户显式赋过 <see cref="CanRemove"/>（内部策略判定用）。</summary>
        internal bool CanRemoveExplicit
        {
            get { return _canRemoveExplicit; }
        }

        /// <summary>由宿主容器下发移除策略：改生效值但不把芯片标记成「用户自己设过」。</summary>
        internal void SetRemovePolicy(bool canRemove)
        {
            _applyingRemovePolicy = true;
            try
            {
                SetValue(CanRemoveProperty, canRemove);
            }
            finally
            {
                _applyingRemovePolicy = false;
            }
        }

        /// <summary>
        /// 抛 <see cref="Removing"/>，未被取消就把自己从宿主上摘掉并抛 <see cref="Removed"/>。
        /// 摘除顺序：最近的 <see cref="FluentTagContainer"/> → 承载它的 <see cref="ItemsControl"/> →
        /// 直接视觉父面板 → 内容为自身的 <see cref="ContentControl"/>。
        /// </summary>
        public void RequestRemove()
        {
            FluentTagCancelEventArgs args = new FluentTagCancelEventArgs(this);
            EventHandler<FluentTagCancelEventArgs> removing = Removing;
            if (removing != null)
            {
                removing(this, args);
            }

            if (args.Cancel)
            {
                return;
            }

            Detach();
        }

        /// <summary>抛 <see cref="Removed"/>；宿主容器摘除芯片时走这里，保证两条路径语义一致。</summary>
        internal void RaiseRemoved()
        {
            EventHandler handler = Removed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>抛 <see cref="TagClicked"/>；<see cref="FluentTagContainer"/> 的溢出芯片也走这条路径响应点击。</summary>
        internal void RaiseTagClicked()
        {
            EventHandler handler = TagClicked;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 底色 / 文字 / 描边都来自外观令牌，改了值要重新登记资源引用
            AppearanceBehavior.Refresh((FluentTag)d);
        }

        private static void OnCanRemoveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTag tag = (FluentTag)d;
            if (!tag._applyingRemovePolicy)
            {
                tag._canRemoveExplicit = true;
            }
        }

        private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTag tag = (FluentTag)d;
            double radius = (double)e.NewValue;
            if (radius < 0)
            {
                radius = 0;
            }

            tag.SetCurrentValue(SurfaceCornerRadiusProperty, new CornerRadius(radius));
        }

        /// <summary>套用模板时重新挂接 <c>PART_RemoveButton</c> 的点击。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_removeButton != null)
            {
                _removeButton.Click -= OnRemoveButtonClick;
            }

            _removeButton = GetTemplateChild(PartRemoveButton) as ButtonBase;
            if (_removeButton != null)
            {
                _removeButton.Click += OnRemoveButtonClick;
            }
        }

        private void OnRemoveButtonClick(object sender, RoutedEventArgs e)
        {
            RequestRemove();
        }

        /// <summary>命中点是否落在「×」按钮（含其模板部件）之内。</summary>
        private bool HitsRemoveButton(object source)
        {
            if (_removeButton == null)
            {
                return false;
            }

            Visual visual = source as Visual;
            if (visual == null)
            {
                return false;
            }

            return _removeButton.IsAncestorOf(visual);
        }

        /// <summary>按住芯片主体时记下按压状态并抢焦点；点在「×」上不算主体点击。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled)
            {
                return;
            }

            // 「×」自己会吃掉手势，但类处理器是否仍被调用取决于 handledEventsToo，
            // 这里按命中源再判一次，保证两条路径语义一致。
            if (HitsRemoveButton(e.OriginalSource))
            {
                return;
            }

            _bodyPointerDown = true;
            SetValue(IsPressedPropertyKey, true);
            Focus();
        }

        /// <summary>松手时清掉按压状态，主体内的点击才算 <see cref="TagClicked"/>。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            bool clickedBody = _bodyPointerDown;
            _bodyPointerDown = false;
            if (IsPressed)
            {
                SetValue(IsPressedPropertyKey, false);
            }

            base.OnMouseLeftButtonUp(e);
            if (clickedBody && IsEnabled && !HitsRemoveButton(e.OriginalSource))
            {
                RaiseTagClicked();
            }
        }

        /// <summary>指针离开时补清按压状态，避免拖出边界后蒙版留在脸上。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _bodyPointerDown = false;
            if (IsPressed)
            {
                SetValue(IsPressedPropertyKey, false);
            }
        }

        /// <summary>键盘删除：Delete / Backspace 直接摘掉当前芯片（与 WinformUi 一致）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!IsEnabled || !CanRemove)
            {
                return;
            }

            // 与 WinformUi 一致：Delete / Backspace 直接摘掉当前芯片
            if (e.Key == Key.Delete || e.Key == Key.Back)
            {
                RequestRemove();
                e.Handled = true;
            }
        }

        private void Detach()
        {
            FluentTagContainer container = FluentTagContainer.FindOwnerContainer(this);
            if (container != null && container.Items != null && container.Items.Contains(this))
            {
                // 容器负责同步承载集合与补发事件，语义等同蓝本的 container.RemoveTag
                container.RemoveTag(this);
                return;
            }

            ItemsControl itemsHost = ItemsControl.ItemsControlFromItemContainer(this);
            if (itemsHost != null)
            {
                itemsHost.Items.Remove(this);
                RaiseRemoved();
                return;
            }

            DependencyObject parent = Parent;
            while (parent != null)
            {
                Panel panel = parent as Panel;
                if (panel != null)
                {
                    panel.Children.Remove(this);
                    break;
                }

                ContentControl host = parent as ContentControl;
                if (host != null && ReferenceEquals(host.Content, this))
                {
                    host.SetCurrentValue(ContentProperty, null);
                    break;
                }

                parent = VisualTreeHelper.GetParent(parent);
            }

            RaiseRemoved();
        }
    }

    /// <summary>
    /// 标签容器：承载若干 <see cref="FluentTag"/> 并按可用宽度自动换行，
    /// 可选行数上限，超出的一律折叠并在末尾留出一枚「+N」溢出芯片。
    /// 对应 WinformUi 的 <c>FluentTagContainer</c>（那边直接继承 <c>Panel</c> 并在
    /// <c>OnLayout</c> 里手排，这里拆成 <see cref="FluentTagPanel"/> + <c>ItemsControl</c> 宿主）。
    /// <para>
    /// 与蓝本的取舍：芯片集合对外是 <see cref="Items"/>（可直接在 XAML 里写子元素、
    /// 也支持增删改的即时重排），而不是只能调 <see cref="AddTag(FluentTag)"/>；
    /// 点击「+N」除了抛 <see cref="OverflowClicked"/>，容器自己记住展开态再点一次即收回
    /// （蓝本把展开完全交给宿主处理）。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Items")]
    [DefaultProperty("Items")]
    [DefaultEvent("TagRemoved")]
    [TemplatePart(Name = PartHost, Type = typeof(ItemsControl))]
    [Description("Fluent 标签容器，自动换行并把溢出折成「+N」。")]
    public class FluentTagContainer : Control
    {
        /// <summary>承载芯片的 <see cref="ItemsControl"/> 模板部件名。</summary>
        public const string PartHost = "PART_Host";

        /// <summary>芯片之间的默认间距（DIP），与 WinformUi 的 <c>Gap = 6</c> 对齐。</summary>
        public const double DefaultGap = 6;

        private readonly ObservableCollection<FluentTag> _layoutItems = new ObservableCollection<FluentTag>();
        private readonly FluentTag _overflowTag;
        private bool _syncing;
        private ItemsControl _host;

        static FluentTagContainer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTagContainer), new FrameworkPropertyMetadata(typeof(FluentTagContainer)));
        }

        /// <summary>创建标签容器。</summary>
        public FluentTagContainer()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            ObservableCollection<FluentTag> items = new ObservableCollection<FluentTag>();
            items.CollectionChanged += new NotifyCollectionChangedEventHandler(OnItemsChanged);
            SetValue(ItemsPropertyKey, items);
            SetValue(LayoutItemsPropertyKey, _layoutItems);

            // 溢出芯片本身就是一枚 FluentTag，只是不进对外集合、也不允许被移除
            _overflowTag = new FluentTag();
            _overflowTag.SetCurrentValue(ContentControl.ContentProperty, "+1");
            _overflowTag.SetCurrentValue(FluentTag.CanRemoveProperty, false);
            _overflowTag.TagClicked += delegate { OnOverflowTagClicked(); };
            SetValue(OverflowTagPropertyKey, _overflowTag);
        }

        /// <summary>容器里的芯片。XAML 里直接写子元素即可填充。</summary>
        [Category("Fluent UI")]
        [Description("容器里的标签芯片。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public static readonly DependencyPropertyKey ItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            "Items",
            typeof(ObservableCollection<FluentTag>),
            typeof(FluentTagContainer),
            new PropertyMetadata(null));

        /// <summary><see cref="Items"/> 的依赖属性标识。</summary>
        public static readonly DependencyProperty ItemsProperty = ItemsPropertyKey.DependencyProperty;

        /// <summary>容器里的标签芯片集合。</summary>
        public ObservableCollection<FluentTag> Items
        {
            get { return GetValue(ItemsProperty) as ObservableCollection<FluentTag>; }
        }

        /// <summary>
        /// 芯片集合的只读视图，命名对齐 WinformUi 的 <c>Tags</c>（蓝本同样是 <c>ReadOnlyCollection</c>）。
        /// 增删仍走 <see cref="AddTag(FluentTag)"/> / <see cref="RemoveTag"/> / <see cref="ClearTags"/> 或直接改 <see cref="Items"/>，
        /// 这样容器才来得及重排并抛 <see cref="TagAdded"/> / <see cref="TagRemoved"/>。
        /// </summary>
        [Browsable(false)]
        [Description("芯片集合的只读视图。")]
        public ReadOnlyCollection<FluentTag> Tags
        {
            get { return new ReadOnlyCollection<FluentTag>(Items); }
        }

        /// <summary>数据源形式的芯片；赋值即覆盖 <see cref="Items"/>。</summary>
        [Category("Fluent UI")]
        [Description("芯片数据源，赋值后覆盖 Items。")]
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource",
            typeof(IEnumerable),
            typeof(FluentTagContainer),
            new PropertyMetadata(null, OnItemsSourceChanged));

        /// <summary>芯片数据源，赋值后覆盖 <see cref="Items"/>。</summary>
        public IEnumerable ItemsSource
        {
            get { return GetValue(ItemsSourceProperty) as IEnumerable; }
            set { SetValue(ItemsSourceProperty, value); }
        }

        /// <summary>芯片之间的水平 / 垂直间距（DIP），默认 <see cref="FluentTagContainer.DefaultGap"/>；负值与非有限值按 0 处理，上限 <see cref="MaxGap"/>。</summary>
        [Category("Layout")]
        [DefaultValue(DefaultGap)]
        [Description("芯片之间的间距。")]
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentTagContainer),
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

        /// <summary>芯片之间的间距，负值按 0 处理。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>允许显示的行数上限，0 表示不限行数（全部显示）。</summary>
        [Category("Layout")]
        [DefaultValue(0)]
        [Description("行数上限，0 表示全部显示；超出部分折进「+N」溢出芯片。")]
        public static readonly DependencyProperty MaxRowsProperty = DependencyProperty.Register(
            "MaxRows",
            typeof(int),
            typeof(FluentTagContainer),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure, OnMaxRowsChanged));

        /// <summary>允许显示的行数上限，0 表示不限行数。</summary>
        public int MaxRows
        {
            get { return (int)GetValue(MaxRowsProperty); }
            set { SetValue(MaxRowsProperty, value < 0 ? 0 : value); }
        }

        /// <summary>容器级移除策略：只下发给没有自己设过 <see cref="FluentTag.CanRemove"/> 的芯片。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("容器级移除策略，未显式设置过 CanRemove 的芯片跟随本值。")]
        public static readonly DependencyProperty CanRemoveTagsProperty = DependencyProperty.Register(
            "CanRemoveTags",
            typeof(bool),
            typeof(FluentTagContainer),
            new PropertyMetadata(true, OnCanRemoveTagsChanged));

        /// <summary>容器级移除策略，未显式设过 <see cref="FluentTag.CanRemove"/> 的芯片跟随本值。</summary>
        public bool CanRemoveTags
        {
            get { return (bool)GetValue(CanRemoveTagsProperty); }
            set { SetValue(CanRemoveTagsProperty, value); }
        }

        /// <summary>溢出芯片是否处于展开态：为真时所有芯片都显示，「+N」变成「-N」用于收回。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("溢出芯片是否已展开。")]
        public static readonly DependencyProperty IsOverflowExpandedProperty = DependencyProperty.Register(
            "IsOverflowExpanded",
            typeof(bool),
            typeof(FluentTagContainer),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>溢出芯片是否已展开；为真时全部芯片可见，「+N」变为「-N」。</summary>
        public bool IsOverflowExpanded
        {
            get { return (bool)GetValue(IsOverflowExpandedProperty); }
            set { SetValue(IsOverflowExpandedProperty, value); }
        }

        /// <summary><see cref="LayoutItems"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        private static readonly DependencyPropertyKey LayoutItemsPropertyKey = DependencyProperty.RegisterReadOnly(
            "LayoutItems",
            typeof(ObservableCollection<FluentTag>),
            typeof(FluentTagContainer),
            new PropertyMetadata(null));

        /// <summary>实际参与换行的集合依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty LayoutItemsProperty = LayoutItemsPropertyKey.DependencyProperty;

        /// <summary>实际参与换行的芯片（对外 <see cref="Items"/> 再加末尾的溢出芯片），供模板与面板使用。</summary>
        [Browsable(false)]
        public ObservableCollection<FluentTag> LayoutItems
        {
            get { return GetValue(LayoutItemsProperty) as ObservableCollection<FluentTag>; }
        }

        /// <summary><see cref="OverflowTag"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        private static readonly DependencyPropertyKey OverflowTagPropertyKey = DependencyProperty.RegisterReadOnly(
            "OverflowTag",
            typeof(FluentTag),
            typeof(FluentTagContainer),
            new PropertyMetadata(null));

        /// <summary>溢出芯片实例依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty OverflowTagProperty = OverflowTagPropertyKey.DependencyProperty;

        /// <summary>容器自用的「+N」芯片实例，模板把它交给 <see cref="FluentTagPanel"/> 定位。</summary>
        [Browsable(false)]
        public FluentTag OverflowTag
        {
            get { return GetValue(OverflowTagProperty) as FluentTag; }
        }

        /// <summary><see cref="HiddenCount"/> 的只读依赖属性标识，必须先于对外标识声明。</summary>
        private static readonly DependencyPropertyKey HiddenCountPropertyKey = DependencyProperty.RegisterReadOnly(
            "HiddenCount",
            typeof(int),
            typeof(FluentTagContainer),
            new PropertyMetadata(0));

        /// <summary>被折叠数量依赖属性标识。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty HiddenCountProperty = HiddenCountPropertyKey.DependencyProperty;

        /// <summary>当前被折起来的芯片数量（展开态下为 0）。</summary>
        [Browsable(false)]
        public int HiddenCount
        {
            get { return (int)GetValue(HiddenCountProperty); }
        }

        /// <summary>芯片加入容器后触发。</summary>
        [Category("Fluent UI")]
        [Description("芯片加入容器后触发。")]
        public event EventHandler<FluentTagEventArgs> TagAdded;

        /// <summary>芯片离开容器后触发。</summary>
        [Category("Fluent UI")]
        [Description("芯片离开容器后触发。")]
        public event EventHandler<FluentTagEventArgs> TagRemoved;

        /// <summary>点击「+N」溢出芯片时触发，容器随后自行切换展开 / 收回。</summary>
        [Category("Fluent UI")]
        [Description("点击溢出芯片时触发。")]
        public event EventHandler OverflowClicked;

        /// <summary>加入一枚芯片，等价于直接写 <c>Items.Add</c>。</summary>
        /// <param name="tag">要加入的芯片。</param>
        /// <returns>传入的芯片，便于链式取用。</returns>
        public FluentTag AddTag(FluentTag tag)
        {
            if (tag == null)
            {
                throw new ArgumentNullException("tag");
            }

            Items.Add(tag);
            return tag;
        }

        /// <summary>以一段文字新建芯片并加入容器（对齐 WinformUi 的 <c>AddTag(string)</c>）。</summary>
        /// <param name="text">芯片文字。</param>
        /// <returns>新建的芯片。</returns>
        public FluentTag AddTag(string text)
        {
            FluentTag tag = new FluentTag();
            tag.Content = text;
            return AddTag(tag);
        }

        /// <summary>
        /// 摘掉一枚芯片：先抛容器的 <see cref="TagRemoved"/>，再抛芯片自己的 <see cref="FluentTag.Removed"/>。
        /// 芯片不在容器里时只补抛后者，语义与蓝本的独立芯片一致。
        /// </summary>
        /// <param name="tag">要摘掉的芯片。</param>
        public void RemoveTag(FluentTag tag)
        {
            if (tag == null)
            {
                return;
            }

            if (Items.Contains(tag))
            {
                Items.Remove(tag);
                tag.RaiseRemoved();
                return;
            }

            tag.RaiseRemoved();
        }

        /// <summary>清空全部芯片（「+N」芯片由容器自己维护，不受影响）。</summary>
        public void ClearTags()
        {
            Items.Clear();
        }

        /// <summary>沿可视 / 逻辑树向上找承载这个芯片的容器。</summary>
        internal static FluentTagContainer FindOwnerContainer(DependencyObject source)
        {
            while (source != null)
            {
                FluentTagContainer container = source as FluentTagContainer;
                if (container != null)
                {
                    return container;
                }

                source = source is Visual || source is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(source)
                    : LogicalTreeHelper.GetParent(source);
            }

            return null;
        }

        /// <summary>
        /// 由 <see cref="FluentTagPanel"/> 在量 layout 时回填：当前折起来的数量 + 溢出芯片要显示的数字。
        /// </summary>
        internal void ApplyOverflowState(int hidden, int overflowCount)
        {
            if (hidden < 0)
            {
                hidden = 0;
            }

            if ((int)GetValue(HiddenCountProperty) != hidden)
            {
                SetValue(HiddenCountPropertyKey, hidden);
            }

            if (overflowCount < 0)
            {
                overflowCount = 0;
            }

            if (overflowCount == 0)
            {
                // 没有可折叠的量，芯片已被面板折起来，文字留着不动以免无谓的重排
                return;
            }

            string number = overflowCount.ToString(CultureInfo.InvariantCulture);
            string text = IsOverflowExpanded ? string.Concat("-", number) : string.Concat("+", number);
            if (!Equals(_overflowTag.Content, text))
            {
                _overflowTag.SetCurrentValue(ContentControl.ContentProperty, text);
            }
        }

        /// <summary>把换行集合交给模板里的 <c>PART_Host</c> 宿主。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _host = GetTemplateChild(PartHost) as ItemsControl;
            if (_host == null)
            {
                return;
            }

            // 模板已经用 Binding 挂上 LayoutItems 时不覆盖，本地赋值会直接把绑定打掉
            if (_host.ReadLocalValue(ItemsControl.ItemsSourceProperty) == DependencyProperty.UnsetValue)
            {
                _host.ItemsSource = _layoutItems;
            }
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTagContainer container = (FluentTagContainer)d;
            container._syncing = true;
            try
            {
                container.Items.Clear();
                IEnumerable source = e.NewValue as IEnumerable;
                if (source != null)
                {
                    foreach (object item in source)
                    {
                        FluentTag tag = item as FluentTag;
                        if (tag != null)
                        {
                            container.Items.Add(tag);
                        }
                    }
                }
            }
            finally
            {
                container._syncing = false;
            }

            container.SyncOverflowChip();
            container.InvalidateMeasure();
        }

        private static void OnMaxRowsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTagContainer container = (FluentTagContainer)d;
            container.SyncOverflowChip();
            container.InvalidateMeasure();
        }

        private static void OnCanRemoveTagsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentTagContainer container = (FluentTagContainer)d;
            ObservableCollection<FluentTag> items = container.Items;
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                container.ApplyRemovePolicy(items[i]);
            }
        }

        private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (_syncing)
            {
                return;
            }

            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    {
                        for (int added = 0; added < e.NewItems.Count; added++)
                        {
                            FluentTag tag = e.NewItems[added] as FluentTag;
                            if (tag == null)
                            {
                                continue;
                            }

                            ApplyRemovePolicy(tag);
                            int insertAt = e.NewStartingIndex + added;
                            if (insertAt < 0 || insertAt > _layoutItems.Count)
                            {
                                insertAt = _layoutItems.Count;
                            }

                            _layoutItems.Insert(insertAt, tag);
                            RaiseTagAdded(tag);
                        }
                    }

                    break;

                case NotifyCollectionChangedAction.Remove:
                    {
                        for (int removed = 0; removed < e.OldItems.Count; removed++)
                        {
                            FluentTag stale = e.OldItems[removed] as FluentTag;
                            if (stale == null)
                            {
                                continue;
                            }

                            _layoutItems.Remove(stale);
                            RaiseTagRemoved(stale);
                        }
                    }

                    break;

                case NotifyCollectionChangedAction.Replace:
                    {
                        for (int removed = 0; removed < e.OldItems.Count; removed++)
                        {
                            FluentTag stale = e.OldItems[removed] as FluentTag;
                            if (stale == null)
                            {
                                continue;
                            }

                            int anchor = e.OldStartingIndex + removed;
                            _layoutItems.Remove(stale);
                            RaiseTagRemoved(stale);

                            FluentTag incoming = null;
                            if (e.NewItems != null && removed < e.NewItems.Count)
                            {
                                incoming = e.NewItems[removed] as FluentTag;
                            }

                            if (incoming == null)
                            {
                                continue;
                            }

                            ApplyRemovePolicy(incoming);
                            if (anchor < 0 || anchor > _layoutItems.Count)
                            {
                                anchor = _layoutItems.Count;
                            }

                            _layoutItems.Insert(anchor, incoming);
                            RaiseTagAdded(incoming);
                        }
                    }

                    break;

                default:
                    // Move / Reset 拿不到完整的旧项，整表重建再按差集补发事件
                    RebuildLayoutItems();
                    break;
            }

            SyncOverflowChip();
            InvalidateMeasure();
        }

        private void RebuildLayoutItems()
        {
            List<FluentTag> previous = new List<FluentTag>();
            for (int i = 0; i < _layoutItems.Count; i++)
            {
                if (!ReferenceEquals(_layoutItems[i], _overflowTag))
                {
                    previous.Add(_layoutItems[i]);
                }
            }

            _layoutItems.Clear();
            ObservableCollection<FluentTag> items = Items;
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    _layoutItems.Add(items[i]);
                }
            }

            for (int i = 0; i < previous.Count; i++)
            {
                if (!_layoutItems.Contains(previous[i]))
                {
                    RaiseTagRemoved(previous[i]);
                }
            }

            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (!previous.Contains(items[i]))
                {
                    ApplyRemovePolicy(items[i]);
                    RaiseTagAdded(items[i]);
                }
            }
        }

        /// <summary>把「+N」芯片挂在换行集合末尾：只有设了行数上限时才存在。</summary>
        private void SyncOverflowChip()
        {
            if (_overflowTag == null)
            {
                return;
            }

            int index = _layoutItems.IndexOf(_overflowTag);
            if (MaxRows > 0 && index < 0)
            {
                _layoutItems.Add(_overflowTag);
            }
            else if (MaxRows <= 0 && index >= 0)
            {
                _layoutItems.RemoveAt(index);
            }
        }

        private void ApplyRemovePolicy(FluentTag tag)
        {
            if (tag == null || tag.CanRemoveExplicit)
            {
                return;
            }

            tag.SetRemovePolicy(CanRemoveTags);
        }

        private void OnOverflowTagClicked()
        {
            EventHandler handler = OverflowClicked;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }

            IsOverflowExpanded = !IsOverflowExpanded;
        }

        private void RaiseTagAdded(FluentTag tag)
        {
            EventHandler<FluentTagEventArgs> handler = TagAdded;
            if (handler != null)
            {
                handler(this, new FluentTagEventArgs(tag));
            }
        }

        private void RaiseTagRemoved(FluentTag tag)
        {
            EventHandler<FluentTagEventArgs> handler = TagRemoved;
            if (handler != null)
            {
                handler(this, new FluentTagEventArgs(tag));
            }
        }
    }

    /// <summary>
    /// 标签换行面板：按可用宽度折行，可选行数上限，把放不下的芯片折起来并在末尾
    /// 留出「+N」溢出芯片的位置，同时把折叠数量回填给 <see cref="FluentTagContainer"/>。
    /// <para>
    /// 对应 WinformUi 的 <c>FluentTagContainer.OnLayout</c>：那边把换行与行数上限直接写在容器的
    /// 布局回调里，WPF 要交给 <see cref="ItemsControl"/> 生成容器，所以拆成独立面板。
    /// 折行 / 让位的判定与蓝本逐条对齐：一行放不下就换行，触到行上限时先试当前行剩下的空位，
    /// 放不下就把最后一个已摆放的芯片让出来。
    /// </para>
    /// </summary>
    public class FluentTagPanel : Panel
    {
        /// <summary>芯片之间的间距（DIP），由容器模板绑定下发。</summary>
        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            "Gap",
            typeof(double),
            typeof(FluentTagPanel),
            new FrameworkPropertyMetadata(FluentTagContainer.DefaultGap, FrameworkPropertyMetadataOptions.AffectsMeasure, null, FluentTagContainer.CoerceGap));

        /// <summary>芯片之间的间距。</summary>
        public double Gap
        {
            get { return (double)GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        /// <summary>行数上限，0 表示不限。</summary>
        public static readonly DependencyProperty MaxRowsProperty = DependencyProperty.Register(
            "MaxRows",
            typeof(int),
            typeof(FluentTagPanel),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>允许显示的行数上限，0 表示不限。</summary>
        public int MaxRows
        {
            get { return (int)GetValue(MaxRowsProperty); }
            set { SetValue(MaxRowsProperty, value); }
        }

        /// <summary>是否处于展开态：为真时不再折叠芯片，溢出芯片只作为「-N」收回入口留在末尾。</summary>
        public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
            "IsExpanded",
            typeof(bool),
            typeof(FluentTagPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>是否处于展开态：为真时不折叠任何芯片。</summary>
        public bool IsExpanded
        {
            get { return (bool)GetValue(IsExpandedProperty); }
            set { SetValue(IsExpandedProperty, value); }
        }

        /// <summary>末尾的「+N」芯片；为 null 时本面板只做普通换行。</summary>
        public static readonly DependencyProperty OverflowElementProperty = DependencyProperty.Register(
            "OverflowElement",
            typeof(UIElement),
            typeof(FluentTagPanel),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>末尾的「+N」芯片元素；为 null 时本面板只做普通换行。</summary>
        public UIElement OverflowElement
        {
            get { return GetValue(OverflowElementProperty) as UIElement; }
            set { SetValue(OverflowElementProperty, value); }
        }

        /// <summary>每个子项最近一次量到的尺寸；折叠中的子项量不到，只能靠这份缓存复述。</summary>
        private readonly Dictionary<UIElement, Size> _sizes = new Dictionary<UIElement, Size>();

        /// <summary>与 <see cref="Panel.InternalChildren"/> 下标一一对应的摆放矩形，由 Measure 算好给 Arrange 用。</summary>
        private readonly List<Rect> _rects = new List<Rect>();

        private FluentTagContainer _owner;

        private static readonly Size UnlimitedConstraint = new Size(double.PositiveInfinity, double.PositiveInfinity);

        /// <summary>按可用宽度折行、套行数上限，顺手把折叠结果与可见性写回子项和容器。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            double gap = Gap;
            if (gap < 0)
            {
                gap = 0;
            }

            UIElement chip = OverflowElement;
            int chipIndex = chip != null ? children.IndexOf(chip) : -1;

            // 除溢出芯片以外的都是普通芯片，并记住各自在子项集合里的下标
            List<int> tagIndexes = new List<int>(children.Count);
            for (int i = 0; i < children.Count; i++)
            {
                if (i != chipIndex)
                {
                    tagIndexes.Add(i);
                }
            }

            Dictionary<UIElement, Size> fresh = new Dictionary<UIElement, Size>(children.Count);
            List<Size> tagSizes = new List<Size>(tagIndexes.Count);
            for (int i = 0; i < tagIndexes.Count; i++)
            {
                tagSizes.Add(ReadChildSize(children[tagIndexes[i]], fresh));
            }

            Size chipSize = new Size(0, 0);
            if (chipIndex >= 0)
            {
                chipSize = ReadChildSize(children[chipIndex], fresh);
            }

            _sizes.Clear();
            foreach (KeyValuePair<UIElement, Size> entry in fresh)
            {
                _sizes.Add(entry.Key, entry.Value);
            }

            double availableWidth = availableSize.Width;
            bool wraps = !double.IsNaN(availableWidth) && !double.IsPositiveInfinity(availableWidth) && availableWidth > 0;
            double constraint = wraps ? availableWidth : double.MaxValue;
            int cap = wraps ? MaxRows : 0;

            TagFlowLayout flow;
            int hidden;
            int chipNumber;
            if (cap > 0 && !IsExpanded)
            {
                flow = BuildFlow(tagSizes, constraint, cap, gap, chipIndex >= 0, chipSize);
                hidden = tagIndexes.Count - flow.PlacedCount;
                chipNumber = hidden;
            }
            else
            {
                // 展开态：全部芯片都要摆出来，溢出芯片只是排在末尾的「-N」收回入口。
                // 把芯片当成序列末尾的额外一项参与换行，算完再把它的位置剥出来。
                List<Size> expandedSizes = new List<Size>(tagSizes);
                if (chipIndex >= 0)
                {
                    expandedSizes.Add(chipSize);
                }

                flow = BuildFlow(expandedSizes, constraint, 0, gap, false, new Size(0, 0));
                if (chipIndex >= 0 && flow.Placed.Count > 0)
                {
                    flow.ChipRect = flow.Placed[flow.Placed.Count - 1];
                    flow.Placed.RemoveAt(flow.Placed.Count - 1);
                }

                flow.PlacedCount = flow.Placed.Count;
                hidden = 0;
                chipNumber = 0;
                if (cap > 0 && chipIndex >= 0)
                {
                    // 展开态仍要知道「折回去会藏多少」，用同一套算法试算一遍
                    TagFlowLayout probe = BuildFlow(tagSizes, constraint, cap, gap, true, chipSize);
                    chipNumber = tagIndexes.Count - probe.PlacedCount;
                }
            }

            _rects.Clear();
            for (int i = 0; i < children.Count; i++)
            {
                _rects.Add(new Rect(0, 0, 0, 0));
            }

            for (int i = 0; i < flow.Placed.Count && i < tagIndexes.Count; i++)
            {
                _rects[tagIndexes[i]] = flow.Placed[i];
            }

            bool chipVisible = chipIndex >= 0 && chipNumber > 0;
            if (chipVisible)
            {
                _rects[chipIndex] = flow.ChipRect;
            }

            for (int i = 0; i < tagIndexes.Count; i++)
            {
                SetChildVisibility(children[tagIndexes[i]], i < flow.PlacedCount);
            }

            if (chipIndex >= 0)
            {
                SetChildVisibility(children[chipIndex], chipVisible);
            }

            if (_owner == null)
            {
                _owner = FluentTagContainer.FindOwnerContainer(this);
            }

            if (_owner != null)
            {
                _owner.ApplyOverflowState(hidden, chipNumber);
            }

            return new Size(Math.Max(0, flow.Width), Math.Max(0, flow.Height));
        }

        /// <summary>按 Measure 阶段算好的矩形摆放，折叠中的子项跳过。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                if (!child.IsVisible)
                {
                    continue;
                }

                Rect rect = i < _rects.Count ? _rects[i] : new Rect(0, 0, 0, 0);
                double width = rect.Width;
                if (double.IsNaN(width) || width < 0)
                {
                    width = 0;
                }

                double height = rect.Height;
                if (double.IsNaN(height) || height < 0)
                {
                    height = 0;
                }

                child.Arrange(new Rect(rect.X, rect.Y, width, height));
            }

            return finalSize;
        }

        /// <summary>
        /// 取子项尺寸：可见的直接量；已被折起来的芯片量出来恒为 0，只能沿用上一次量到的值，
        /// 否则换行判定会把它当成零宽芯片。
        /// </summary>
        private Size ReadChildSize(UIElement child, Dictionary<UIElement, Size> fresh)
        {
            Size size;
            if (child.Visibility == Visibility.Visible)
            {
                child.Measure(UnlimitedConstraint);
                size = child.DesiredSize;
            }
            else if (!_sizes.TryGetValue(child, out size))
            {
                size = new Size(0, 0);
            }

            if (double.IsNaN(size.Width))
            {
                size = new Size(0, size.Height);
            }

            if (double.IsNaN(size.Height))
            {
                size = new Size(size.Width, 0);
            }

            fresh[child] = size;
            return size;
        }

        private static void SetChildVisibility(UIElement child, bool visible)
        {
            Visibility wanted = visible ? Visibility.Visible : Visibility.Collapsed;
            if (child.Visibility != wanted)
            {
                child.SetCurrentValue(UIElement.VisibilityProperty, wanted);
            }
        }

        /// <summary>
        /// 换行主循环。<paramref name="maxRows"/> 为 0 表示不限行数；
        /// <paramref name="reserveChip"/> 为真时，触到行上限后要为溢出芯片腾出位置。
        /// </summary>
        private static TagFlowLayout BuildFlow(
            List<Size> sizes,
            double maxWidth,
            int maxRows,
            double gap,
            bool reserveChip,
            Size chipSize)
        {
            TagFlowLayout flow = new TagFlowLayout();
            double x = 0;
            double y = 0;
            double rowHeight = 0;
            int row = 1;

            for (int i = 0; i < sizes.Count; i++)
            {
                Size size = sizes[i];
                if (x > 0 && x + size.Width > maxWidth)
                {
                    if (maxRows > 0 && row >= maxRows)
                    {
                        break;
                    }

                    row++;
                    x = 0;
                    y += rowHeight + gap;
                    rowHeight = 0;
                }

                flow.Placed.Add(new Rect(x, y, size.Width, size.Height));
                x += size.Width + gap;
                if (size.Height > rowHeight)
                {
                    rowHeight = size.Height;
                }
            }

            flow.PlacedCount = flow.Placed.Count;

            if (reserveChip && flow.PlacedCount < sizes.Count)
            {
                double chipWidth = Math.Max(0, chipSize.Width);
                double chipHeight = Math.Max(chipSize.Height, rowHeight);
                if (flow.PlacedCount > 0 && x + chipWidth <= maxWidth)
                {
                    // 当前行剩下的空位够放，直接接在最后一枚芯片右边
                    Rect last = flow.Placed[flow.PlacedCount - 1];
                    flow.ChipRect = new Rect(x, last.Y, chipWidth, chipHeight);
                }
                else if (flow.PlacedCount > 0)
                {
                    // 不够放就把刚摆下的最后一枚芯片让出来（与蓝本一致）
                    Rect slot = flow.Placed[flow.PlacedCount - 1];
                    flow.Placed.RemoveAt(flow.PlacedCount - 1);
                    flow.PlacedCount = flow.Placed.Count;
                    double width = Math.Min(chipWidth, Math.Max(0, maxWidth - slot.X));
                    flow.ChipRect = new Rect(slot.X, slot.Y, width, Math.Max(chipHeight, slot.Height));
                }
                else
                {
                    flow.ChipRect = new Rect(0, y, chipWidth, chipHeight);
                }
            }
            else
            {
                flow.ChipRect = new Rect(0, 0, 0, 0);
            }

            double right = 0;
            double bottom = 0;
            for (int i = 0; i < flow.Placed.Count; i++)
            {
                Rect rect = flow.Placed[i];
                if (rect.Right > right)
                {
                    right = rect.Right;
                }

                if (rect.Bottom > bottom)
                {
                    bottom = rect.Bottom;
                }
            }

            if (flow.ChipRect.Right > right)
            {
                right = flow.ChipRect.Right;
            }

            if (flow.ChipRect.Bottom > bottom)
            {
                bottom = flow.ChipRect.Bottom;
            }

            flow.Width = right;
            flow.Height = bottom;
            return flow;
        }

        /// <summary>一次换行试算的结果：已摆放前缀的矩形、溢出芯片位置与包围盒。</summary>
        private sealed class TagFlowLayout
        {
            /// <summary>按顺序摆放的芯片矩形，未摆放的芯片不在其中。</summary>
            public readonly List<Rect> Placed = new List<Rect>();

            /// <summary>成功摆放的芯片数量，其余为折叠对象。</summary>
            public int PlacedCount;

            /// <summary>溢出芯片的摆放矩形，无需显示时为零矩形。</summary>
            public Rect ChipRect = new Rect(0, 0, 0, 0);

            /// <summary>包围盒宽度。</summary>
            public double Width;

            /// <summary>包围盒高度。</summary>
            public double Height;
        }
    }
}
