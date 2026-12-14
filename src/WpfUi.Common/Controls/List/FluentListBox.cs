using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 列表框。行高 32，选中项左侧出现 3×16 的强调色指示条，悬停与选中共用同一层浅底。
    /// 条目容器直接用原生 <see cref="ListBoxItem"/>，样式由本控件的 ItemContainerStyle 提供，可以整体替换。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 列表框；条目行高与选中指示条统一由样式控制，支持 ItemsSource 数据绑定。")]
    public class FluentListBox : ListBox
    {
        static FluentListBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentListBox), new FrameworkPropertyMetadata(typeof(FluentListBox)));
        }

        public FluentListBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("外壳圆角。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentListBox),
            new PropertyMetadata(new CornerRadius(4)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>单行条目的高度；条目容器通过祖先绑定读取本值，派生控件可改默认值。</summary>
        [Category("Fluent UI")]
        [Description("单行条目的高度。")]
        public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
            "ItemHeight",
            typeof(double),
            typeof(FluentListBox),
            new PropertyMetadata(32.0));

        public double ItemHeight
        {
            get { return (double)GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
        }

        /// <summary>
        /// 当前选中项的下标，命名对齐 WinformUi 的 <c>SelectedIndices</c>。
        /// 每次取值现算（WPF 的选中态在 <see cref="System.Windows.Controls.ListBox.SelectedItems"/> 里），
        /// 所以多选切换后立刻读到的是新值；单选模式下最多只有一项。
        /// </summary>
        [Browsable(false)]
        [Description("当前选中项的下标集合。")]
        public IEnumerable<int> SelectedIndices
        {
            get
            {
                List<int> indices = new List<int>();
                for (int i = 0; i < Items.Count; i++)
                {
                    if (SelectedItems.Contains(Items[i]))
                    {
                        indices.Add(i);
                    }
                }

                return indices;
            }
        }

        private object _rawDataSource;
        private string _dataMember = string.Empty;

        /// <summary>
        /// 蓝本的 <c>DataSource</c>：普通集合直接转交 WPF 的 <see cref="ItemsControl.ItemsSource"/>，
        /// DataTable / DataSet（配合 <see cref="DataMember"/>）按蓝本语义展平。主用法仍是 <c>ItemsSource</c>，此处是兼容别名。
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

        /// <summary>数据源是 DataSet 时要用的表名，对应蓝本的 <c>DataMember</c>。</summary>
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
        /// 显示文字的成员名，对应蓝本的 <c>DisplayMember</c>；底层即 WPF 原生的
        /// <see cref="ItemsControl.DisplayMemberPath"/>（主用法仍是原生名，此属性为蓝本兼容别名）。
        /// </summary>
        [Category("Data")]
        [DefaultValue("")]
        public string DisplayMember
        {
            get { return DisplayMemberPath ?? string.Empty; }
            set { DisplayMemberPath = value ?? string.Empty; }
        }

        /// <summary>
        /// <see cref="System.Windows.Controls.Primitives.Selector.SelectedValue"/> 的取值成员名，对应蓝本的 <c>ValueMember</c>；
        /// 底层即 WPF 原生的 <see cref="System.Windows.Controls.Primitives.Selector.SelectedValuePath"/>。
        /// </summary>
        [Category("Data")]
        [DefaultValue("")]
        public string ValueMember
        {
            get { return SelectedValuePath ?? string.Empty; }
            set { SelectedValuePath = value ?? string.Empty; }
        }

        /// <summary>
        /// 是否允许多选，对应蓝本的 <c>MultiSelect</c>；底层即 WPF 的 <see cref="SelectionMode"/>，
        /// 置 true 等价 <see cref="SelectionMode.Multiple"/>、false 等价 <see cref="SelectionMode.Single"/>（读取时 Extended 也算多选）。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("是否允许多选。")]
        public bool MultiSelect
        {
            get { return SelectionMode != SelectionMode.Single; }
            set { SelectionMode = value ? SelectionMode.Multiple : SelectionMode.Single; }
        }

        /// <summary>按 <see cref="DataSource"/> / <see cref="DataMember"/> 重新解析一次并写回 <see cref="ItemsControl.ItemsSource"/>。</summary>
        private void Rebind()
        {
            ItemsSource = FluentListBinding.Resolve(_rawDataSource, _dataMember);
        }

        private Func<object, string> _textSelector;

        /// <summary>
        /// 逐条算显示文字的委托，对应蓝本的 <c>TextSelector</c>：设了它，条目文字由代码给出，
        /// 不再走 <see cref="ItemsControl.DisplayMemberPath"/> 或 <c>ToString()</c>。
        /// 优先级与蓝本一致：显式模板 &gt; <c>TextSelector</c> &gt; <c>DisplayMemberPath</c> &gt; <c>ToString()</c>，
        /// 即用户给了 <see cref="ItemsControl.ItemTemplate"/> / <see cref="ItemsControl.ItemTemplateSelector"/> 时本委托不参与
        /// （模板能表达的比一行文字多，硬盖反而丢信息）。
        /// </summary>
        [Browsable(false)]
        [Description("逐条算显示文字的委托。")]
        public Func<object, string> TextSelector
        {
            get { return _textSelector; }
            set
            {
                if (!ReferenceEquals(_textSelector, value))
                {
                    _textSelector = value;
                    ApplyTextToContainers();
                }
            }
        }

        /// <summary>取条目的显示文字：先看 <see cref="TextSelector"/>，再按 <see cref="ItemsControl.DisplayMemberPath"/> 取值，最后 <c>ToString()</c>。</summary>
        /// <param name="item">数据条目。</param>
        /// <returns>显示文字，永不为 null。</returns>
        public string GetItemText(object item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            Func<object, string> selector = _textSelector;
            if (selector != null)
            {
                return selector(item) ?? string.Empty;
            }

            string path = DisplayMemberPath;
            if (!string.IsNullOrEmpty(path))
            {
                object value = FluentListBinding.ReadValue(item, path);
                return value == null ? string.Empty : value.ToString();
            }

            return item.ToString();
        }

        /// <summary>生成容器时把 <see cref="TextSelector"/> 的结果写成内容；撤掉委托时按原生口径回填条目本身。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            WriteContainerText(element, item);
        }

        private void WriteContainerText(DependencyObject element, object item)
        {
            ContentControl container = element as ContentControl;
            if (container == null || ReferenceEquals(container, item) || item is UIElement)
            {
                return;
            }

            if (_textSelector == null || HasOwnItemTemplate)
            {
                container.SetCurrentValue(ContentControl.ContentProperty, item);
                return;
            }

            container.SetCurrentValue(ContentControl.ContentProperty, GetItemText(item));
            FluentListBinding.ClearDisplayMemberTemplate(container);
        }

        /// <summary>
        /// 用户是否自带了条目模板。设了 <see cref="ItemsControl.DisplayMemberPath"/> 时，
        /// WPF 会自己在 <see cref="ItemsControl.ItemTemplateSelectorProperty"/> 上挂一个内部的 DisplayMemberTemplateSelector，
        /// 那不是用户模板，不能拿它当「模板优先」的依据，所以只在没有 DisplayMemberPath 时才算用户给了选择器。
        /// </summary>
        private bool HasOwnItemTemplate
        {
            get { return ItemTemplate != null || (ItemTemplateSelector != null && string.IsNullOrEmpty(DisplayMemberPath)); }
        }

        /// <summary>委托换人后重刷已生成的容器（新容器走 <see cref="PrepareContainerForItemOverride"/>，老容器只能自己回填）。
        /// 走完整的 Prepare 而非只写内容，是为了让撤掉委托时 WPF 重新挂回 DisplayMemberPath 的内部模板选择器。</summary>
        private void ApplyTextToContainers()
        {
            for (int i = 0; i < Items.Count; i++)
            {
                DependencyObject container = ItemContainerGenerator.ContainerFromIndex(i);
                if (container != null)
                {
                    PrepareContainerForItemOverride(container, Items[i]);
                }
            }
        }
    }
}
