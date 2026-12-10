using System;
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 下拉列表：32 行高、悬停淡底、选中左侧 3×16 强调色指示条的可绑定列表，
    /// 对应 WinformUi 的 <c>FluentDropDownList</c>（蓝本塞在 <c>FluentPopupForm</c> 里当候选列表）。
    /// <para>
    /// 选型说明：蓝本是 <c>FluentControlBase</c> 自绘控件，自己维护 <c>IList</c> + <c>ListBinding</c>
    /// （Items/DataSource/DisplayMember/ValueMember/SelectedValue 一整套）。WPF 里这些能力
    /// <see cref="ListBox"/>（<see cref="System.Windows.Controls.Primitives.Selector"/>）原生就有，
    /// 因此本类派生自 <see cref="ListBox"/>：ItemsSource/SelectedItem/SelectedValue/SelectedIndex、
    /// 滚动与 EnsureVisible（蓝本手工维护 _scrollOffset）、↑/↓/Home/End 键盘导航全部由原生承担，
    /// 行的观感（悬停淡底 + 选中强调底 + 指示条）由 <c>FluentOverlay.xaml</c> 的条目样式给出。
    /// 命名取舍：WPF 原生名 <c>DisplayMemberPath</c> / <c>SelectedValuePath</c> / <c>ItemsSource</c> 保留为主用法，
    /// 同时提供蓝本名 <see cref="DisplayMember"/> / <see cref="ValueMember"/> / <see cref="DataSource"/>
    /// 作为兼容别名（手册可 1:1 映射）；<c>SelectedValue</c> 在路径为空时返回条目本身、置 null 即清空选中，
    /// 与蓝本语义逐条一致。
    /// </para>
    /// <para>
    /// 与蓝本的其余映射：
    /// <list type="bullet">
    /// <item><description><c>TextSelector</c>（Func&lt;object,string&gt;，优先级最高）→ 同名依赖属性，容器生成时改写内容。</description></item>
    /// <item><description><c>DataMember</c>（DataSet 里选表）→ 同名属性；DataTable/DataSet 经 <see cref="IListSource"/> / 反射取 DefaultView 展平后交给 ItemsSource（绑定层展平，替代蓝本 ListBinding）。</description></item>
    /// <item><description><c>ItemClicked</c> / <c>SelectedIndexChanged</c> → 同名事件；<c>OnItemClicked</c> / <c>OnSelectedIndexChanged</c> 依旧 protected virtual。</description></item>
    /// <item><description><c>ItemHeight = 32</c> → 同名依赖属性（默认 32，条目样式按祖先绑定读取，蓝本为只读常量，这里放宽可调）。</description></item>
    /// <item><description><c>_hoverIndex</c> / <c>EnsureVisible</c> / <c>OnMouseWheel</c> → WPF 的 IsMouseOver 触发器、<see cref="ScrollViewer"/> 原生滚动，无需移植。</description></item>
    /// <item><description>选中/悬停的胶囊底色：蓝本是 AccentColor 与 SubtleFillSecondary 的 GDI+ 混合；WPF 不硬编码混合色，悬停取 <c>SubtleFillSecondaryBrush</c>、选中取强调色派生令牌 <c>AccentFillTertiaryBrush</c>（同为「强调色淡底」语义，与库内列表规范一致）。</description></item>
    /// <item><description>指示条（<c>itemRect.X+2</c> 起、3×16、圆角 1.5、SystemAccentColorPrimary）→ 条目模板里同名几何的 Rectangle。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedIndexChanged")]
    [Description("Fluent 下拉列表；支持 ItemsSource/DataSource 绑定与 DisplayMember/ValueMember 取值，配合 FluentPopup 使用。")]
    public class FluentDropDownList : ListBox
    {
        private object _rawDataSource;
        private string _dataMember = string.Empty;

        static FluentDropDownList()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentDropDownList), new FrameworkPropertyMetadata(typeof(FluentDropDownList)));
        }

        /// <summary>创建下拉列表。</summary>
        public FluentDropDownList()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>主题切换后刷新（取色走 DynamicResource，这里兜底重绘）。</summary>
        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>单行条目高度（DIP），默认 32，对应蓝本的 <c>ItemHeight</c>；条目样式按祖先绑定读取本值。</summary>
        [Category("Fluent UI")]
        [DefaultValue(32.0)]
        [Description("单行条目的高度。")]
        public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
            "ItemHeight",
            typeof(double),
            typeof(FluentDropDownList),
            new FrameworkPropertyMetadata(32.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>单行条目高度。</summary>
        public double ItemHeight
        {
            get { return (double)GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
        }

        /// <summary>
        /// 代码侧文字选择器，对应蓝本的 <c>TextSelector</c>；置非空即覆盖 <see cref="ItemsControl.DisplayMemberPath"/>
        /// 的取字方式（蓝本同款优先级：TextSelector &gt; DisplayMember &gt; ToString）。
        /// </summary>
        [Category("Fluent UI")]
        [Description("条目文字的委托选择器。")]
        public static readonly DependencyProperty TextSelectorProperty = DependencyProperty.Register(
            "TextSelector",
            typeof(Func<object, string>),
            typeof(FluentDropDownList),
            new PropertyMetadata(null, OnTextSelectorChanged));

        /// <summary>条目文字的委托选择器。</summary>
        public Func<object, string> TextSelector
        {
            get { return GetValue(TextSelectorProperty) as Func<object, string>; }
            set { SetValue(TextSelectorProperty, value); }
        }

        /// <summary>
        /// 可绑定的数据源，对应蓝本的 <c>DataSource</c>（IList / IListSource / BindingSource / DataTable / DataSet 均可）。
        /// WPF 原生入口是 <see cref="ItemsControl.ItemsSource"/>，此处保留蓝本名作为兼容别名：
        /// 普通集合直接转交 ItemsSource；DataTable / DataSet（配合 <see cref="DataMember"/>）经反射取 DefaultView 展平。
        /// </summary>
        [Category("Data")]
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.Repaint)]
        public object DataSource
        {
            get { return _rawDataSource; }
            set
            {
                if (!Equals(_rawDataSource, value))
                {
                    _rawDataSource = value;
                    Rebind();
                }
            }
        }

        /// <summary>数据源为 DataSet 时选取的成员名（表名），对应蓝本的 <c>DataMember</c>。</summary>
        [Category("Data")]
        [DefaultValue("")]
        [RefreshProperties(RefreshProperties.Repaint)]
        public string DataMember
        {
            get { return _dataMember; }
            set
            {
                string next = value ?? string.Empty;
                if (_dataMember != next)
                {
                    _dataMember = next;
                    Rebind();
                }
            }
        }

        /// <summary>
        /// 用作显示文字的成员名，对应蓝本的 <c>DisplayMember</c>；
        /// 底层即 WPF 原生的 <see cref="ItemsControl.DisplayMemberPath"/>（主用法仍是原生名，此属性为蓝本兼容别名）。
        /// </summary>
        [Category("Data")]
        [DefaultValue("")]
        public string DisplayMember
        {
            get { return DisplayMemberPath ?? string.Empty; }
            set { DisplayMemberPath = value ?? string.Empty; }
        }

        /// <summary>
        /// 用作 <see cref="System.Windows.Controls.Primitives.Selector.SelectedValue"/> 取值的成员名，
        /// 对应蓝本的 <c>ValueMember</c>；底层即 WPF 原生的 <see cref="System.Windows.Controls.Primitives.Selector.SelectedValuePath"/>。
        /// </summary>
        [Category("Data")]
        [DefaultValue("")]
        public string ValueMember
        {
            get { return SelectedValuePath ?? string.Empty; }
            set { SelectedValuePath = value ?? string.Empty; }
        }

        /// <summary>条目被鼠标点击或在焦点上按 Enter 确认时触发，命名对齐蓝本的 <c>ItemClicked</c>。</summary>
        [Category("Fluent UI")]
        [Description("条目被点击或按 Enter 确认时触发。")]
        public event EventHandler ItemClicked;

        /// <summary>选中项下标变化后触发，命名对齐蓝本的 <c>SelectedIndexChanged</c>（由原生 SelectionChanged 转发）。</summary>
        [Category("Fluent UI")]
        [Description("选中项下标变化后触发。")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>触发 <see cref="ItemClicked"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnItemClicked(EventArgs e)
        {
            EventHandler handler = ItemClicked;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>触发 <see cref="SelectedIndexChanged"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>取条目用于显示的文字：优先 <see cref="TextSelector"/>，其次 <see cref="ItemsControl.DisplayMemberPath"/>，最后 <c>ToString()</c>（蓝本 GetItemText 语义）。</summary>
        /// <param name="item">数据条目。</param>
        /// <returns>显示文字。</returns>
        public string GetItemText(object item)
        {
            Func<object, string> selector = TextSelector;
            if (selector != null)
            {
                return selector(item) ?? string.Empty;
            }

            string path = DisplayMemberPath;
            if (item != null && !string.IsNullOrEmpty(path))
            {
                object value = ReadPath(item, path);
                return value == null ? string.Empty : value.ToString();
            }

            return item == null ? string.Empty : item.ToString();
        }

        /// <summary>选中变化即转发为蓝本的 SelectedIndexChanged（蓝本只在 SelectedIndex 真正变化时触发，Selector 同语义）。</summary>
        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            OnSelectedIndexChanged(EventArgs.Empty);
        }

        /// <summary>条目容器换成 <see cref="FluentDropDownListItem"/>。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentDropDownListItem();
        }

        /// <summary>手工写进 XAML 的容器原样使用。</summary>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentDropDownListItem;
        }

        /// <summary>生成容器时挂宿主引用；设了 <see cref="TextSelector"/> 时直接改写内容文字（蓝本 GetItemText 优先级的落点）。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            FluentDropDownListItem container = element as FluentDropDownListItem;
            if (container == null)
            {
                return;
            }

            container.Owner = this;

            if (TextSelector != null && !(item is UIElement))
            {
                container.SetCurrentValue(ContentControl.ContentProperty, GetItemText(item));
            }
        }

        /// <summary>释放容器时摘掉宿主引用。</summary>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            FluentDropDownListItem container = element as FluentDropDownListItem;
            if (container != null)
            {
                container.Owner = null;
            }

            base.ClearContainerForItemOverride(element, item);
        }

        /// <summary>条目点击 / Enter 确认后由容器调用（蓝本 IndexAt 命中 → ItemClicked 的落点）。</summary>
        internal void NotifyItemClicked()
        {
            OnItemClicked(EventArgs.Empty);
        }

        /// <summary>按 <see cref="DataSource"/> / <see cref="DataMember"/> 重新解析集合，等价蓝本 ListBinding.Rebind。</summary>
        private void Rebind()
        {
            ItemsSource = ResolveSource(_rawDataSource, _dataMember);
        }

        private static IEnumerable ResolveSource(object source, string dataMember)
        {
            if (source == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(dataMember))
            {
                object view = ReadDefaultView(source, dataMember);
                IEnumerable named = view as IEnumerable;
                if (named != null)
                {
                    return named;
                }
            }

            IEnumerable enumerable = source as IEnumerable;
            if (enumerable != null)
            {
                return enumerable;
            }

            IListSource listSource = source as IListSource;
            if (listSource != null)
            {
                IList inner = listSource.GetList();
                if (inner != null)
                {
                    return inner;
                }
            }

            return null;
        }

        /// <summary>DataSet.Tables[member].DefaultView 的反射版（不硬引用 System.Data 类型，DataTable 亦可命中 Tables-less 分支失败后走 IListSource）。</summary>
        private static object ReadDefaultView(object source, string dataMember)
        {
            PropertyInfo tables = source.GetType().GetProperty("Tables");
            if (tables == null)
            {
                return null;
            }

            object collection = tables.GetValue(source, null);
            if (collection == null)
            {
                return null;
            }

            PropertyInfo indexer = collection.GetType().GetProperty("Item", new Type[] { typeof(string) });
            if (indexer == null)
            {
                return null;
            }

            object table;
            try
            {
                table = indexer.GetValue(collection, new object[] { dataMember });
            }
            catch (TargetInvocationException)
            {
                // DataTableCollection 按名找不到表时抛异常，与蓝本一致地退回其它解析路径
                return null;
            }

            if (table == null)
            {
                return null;
            }

            PropertyInfo view = table.GetType().GetProperty("DefaultView");
            return view == null ? null : view.GetValue(table, null);
        }

        private static object ReadPath(object source, string path)
        {
            object current = source;
            string[] segments = path.Split('.');
            for (int i = 0; i < segments.Length && current != null; i++)
            {
                PropertyInfo property = current.GetType().GetProperty(segments[i]);
                if (property == null || !property.CanRead)
                {
                    return null;
                }

                current = property.GetValue(current, null);
            }

            return current;
        }

        private static void OnTextSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentDropDownList list = (FluentDropDownList)d;
            if (list.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
            {
                // 容器已生成，走 Items.Refresh 让条目按新选择器重新包装（生成器本身不公开 Refresh）
                list.Items.Refresh();
            }
        }
    }

    /// <summary>
    /// <see cref="FluentDropDownList"/> 的条目容器：观感由 <c>FluentOverlay.xaml</c> 的条目样式提供
    /// （蓝本自绘行的悬停淡底 / 选中胶囊 / 指示条全部落到模板触发器上），
    /// 这里只把「鼠标左键抬起、Enter」两下转发成宿主的 <see cref="FluentDropDownList.ItemClicked"/>。
    /// </summary>
    [ToolboxItem(false)]
    [Description("Fluent 下拉列表的条目容器。")]
    public class FluentDropDownListItem : ListBoxItem
    {
        static FluentDropDownListItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentDropDownListItem), new FrameworkPropertyMetadata(typeof(FluentDropDownListItem)));
        }

        /// <summary>创建条目容器。</summary>
        public FluentDropDownListItem()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>宿主下拉列表，由 <see cref="FluentDropDownList"/> 在生成容器时写入。</summary>
        internal FluentDropDownList Owner { get; set; }

        /// <summary>在条目上抬起左键即算一次点击（蓝本 OnMouseUp → SelectedIndex + ItemClicked 的抬起侧；选中本身由 ListBox 在按下时完成）。</summary>
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (e.ChangedButton == MouseButton.Left && IsSelected)
            {
                FluentDropDownList owner = Owner;
                if (owner != null)
                {
                    owner.NotifyItemClicked();
                }
            }
        }

        /// <summary>Enter 确认当前条目（蓝本 OnKeyDown 的 Enter 分支）。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Enter)
            {
                FluentDropDownList owner = Owner;
                if (owner != null)
                {
                    owner.NotifyItemClicked();
                    e.Handled = true;
                }
            }
        }
    }
}
