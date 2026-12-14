using System;
using System.Collections.Generic;
using System.Globalization;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 下拉框：外壳与文本框同款（四态取色 + 聚焦下划线），
    /// 额外提供占位文字——未选中任何项时显示，与 <see cref="System.Windows.Controls.Primitives.Selector.SelectedIndex"/> 为 -1 等价。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 下拉框，支持占位文字、可编辑模式与圆角。")]
    public class FluentComboBox : ComboBox
    {
        static FluentComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentComboBox), new FrameworkPropertyMetadata(typeof(FluentComboBox)));
        }

        public FluentComboBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        [Category("Fluent UI")]
        [Description("未选中任何项时显示的占位文字。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentComboBox),
            new PropertyMetadata(string.Empty));

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("下拉框圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentComboBox),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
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

        /// <summary>按 <see cref="DataSource"/> / <see cref="DataMember"/> 重新解析一次并写回 <see cref="ItemsControl.ItemsSource"/>。</summary>
        private void Rebind()
        {
            ItemsSource = FluentListBinding.Resolve(_rawDataSource, _dataMember);
        }

        /// <summary>下拉项容器换成 Fluent 版，才能套用列表项样式。</summary>
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentComboBoxItem();
        }

        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentComboBoxItem;
        }

        /// <summary>
        /// 下拉是否展开，命名对齐 WinformUi 的 <c>DroppedDown</c>（蓝本同样只读，展开由交互驱动）。
        /// 代码展开 / 收起用 <see cref="OpenDropDown"/> / <see cref="CloseDropDown"/>，需要双向绑定时用 WPF 原生的 <see cref="ComboBox.IsDropDownOpen"/>。
        /// </summary>
        [Browsable(false)]
        [Description("下拉是否展开。")]
        public bool DroppedDown
        {
            get { return IsDropDownOpen; }
        }

        /// <summary>
        /// 选中条目的显示文字，对应蓝本的 <c>SelectedText</c>：
        /// 设了 <see cref="System.Windows.Controls.ItemsControl.DisplayMemberPath"/> 时取该属性（支持 <c>A.B</c> 形式），否则取条目容器内容或 <c>ToString()</c>；未选中时为空串。
        /// </summary>
        [Browsable(false)]
        [Description("选中条目的显示文字。")]
        public string SelectedText
        {
            get { return GetItemText(SelectedItem); }
        }

        /// <summary>展开下拉，等价蓝本的 <c>OpenDropDown()</c>。</summary>
        public void OpenDropDown()
        {
            IsDropDownOpen = true;
        }

        /// <summary>收起下拉，等价蓝本的 <c>CloseDropDown()</c>。</summary>
        public void CloseDropDown()
        {
            IsDropDownOpen = false;
        }

        /// <summary>取条目对外显示的文字；与选择框的 <see cref="DisplayMemberPathSelector"/> 同一套取值口径。</summary>
        private string GetItemText(object item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            if (_textSelector != null)
            {
                return _textSelector(item) ?? string.Empty;
            }

            if (!string.IsNullOrEmpty(DisplayMemberPath))
            {
                object value = FluentListBinding.ReadValue(item, DisplayMemberPath);
                return value == null ? string.Empty : value.ToString();
            }

            ContentControl container = item as ContentControl;
            if (container != null && container.Content != null)
            {
                return container.Content.ToString();
            }

            return item.ToString();
        }

        private Func<object, string> _textSelector;

        /// <summary>
        /// 逐条算显示文字的委托，对应蓝本的 <c>TextSelector</c>（蓝本渲染口径：显式模板 &gt; <c>TextSelector</c> &gt; <c>DisplayMember</c> &gt; <c>ToString()</c>）。
        /// 下拉行与选择框都走这份口径：行在容器生成时写入内容，选择框由 <see cref="DisplayMemberPathSelector"/> 现场造模板，
        /// 所以给对象集合按 <c>"省 / 市"</c> 之类拼字也能直接显示，而不必再建一个只装字符串的集合。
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
                    RefreshSelectionBox();
                }
            }
        }

        /// <summary>生成容器时按 <see cref="TextSelector"/> 写行内容；未设委托时交回 WPF 的原生口径。</summary>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            ContentControl container = element as ContentControl;
            if (container == null || ReferenceEquals(container, item) || item is UIElement)
            {
                return;
            }

            if (_textSelector == null || ItemTemplate != null
                || (ItemTemplateSelector != null && string.IsNullOrEmpty(DisplayMemberPath)))
            {
                return;
            }

            container.SetCurrentValue(ContentControl.ContentProperty, GetItemText(item));
            FluentListBinding.ClearDisplayMemberTemplate(container);
        }

        /// <summary>委托换人后重刷已生成的下拉行（滚动回收的老容器不会重走 Prepare）。</summary>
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

        /// <summary>让选择框重选一次模板：模板选择器只在值变化时重新求值，换个委托得手动触发。</summary>
        private void RefreshSelectionBox()
        {
            if (_contentSite == null)
            {
                return;
            }

            _contentSite.ContentTemplateSelector = null;
            _contentSite.ContentTemplateSelector = DisplayMemberPathSelector.Instance;
        }

        private ContentPresenter _contentSite;

        /// <summary>
        /// 套用模板后给选择框补一层 DisplayMemberPath 模板选择器。
        /// 系统 ComboBox 靠 Selector 的内部属性 SelectionBoxItemTemplateSelector 做到这一点，
        /// 该属性对外不可见，模板里既绑不到也不能靠代码按内部字段取，只能自建等价选择器。
        /// </summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            ContentPresenter site = GetTemplateChild("ContentSite") as ContentPresenter;
            if (site != null)
            {
                _contentSite = site;
                site.ContentTemplateSelector = DisplayMemberPathSelector.Instance;
            }
        }

        /// <summary>
        /// 按 DisplayMemberPath / TextSelector 现场生成选择框模板的选择器；一旦设了 ItemTemplate 就交还给模板自身的 ContentTemplate。
        /// </summary>
        private sealed class DisplayMemberPathSelector : DataTemplateSelector
        {
            public static readonly DisplayMemberPathSelector Instance = new DisplayMemberPathSelector();

            private static readonly Dictionary<string, DataTemplate> TemplateCache = new Dictionary<string, DataTemplate>();

            /// <summary>TextSelector 版模板只读宿主属性，与具体委托实例无关，因此全局共用一份。</summary>
            private static readonly DataTemplate SelectorTemplate = CreateSelectorTemplate();

            public override DataTemplate SelectTemplate(object item, DependencyObject container)
            {
                ContentPresenter presenter = container as ContentPresenter;
                if (presenter == null)
                {
                    return null;
                }

                FluentComboBox owner = presenter.TemplatedParent as FluentComboBox;
                if (owner == null || owner.ItemTemplate != null)
                {
                    return null;
                }

                if (owner._textSelector != null)
                {
                    return SelectorTemplate;
                }

                string path = owner.DisplayMemberPath;
                if (string.IsNullOrEmpty(path))
                {
                    return null;
                }

                lock (TemplateCache)
                {
                    DataTemplate template;
                    if (!TemplateCache.TryGetValue(path, out template))
                    {
                        template = CreateTemplate(path);
                        TemplateCache[path] = template;
                    }

                    return template;
                }
            }

            private static DataTemplate CreateTemplate(string path)
            {
                FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
                text.SetBinding(TextBlock.TextProperty, new Binding(path));
                text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);

                DataTemplate template = new DataTemplate();
                template.VisualTree = text;
                return template;
            }

            /// <summary>
            /// 委托版选择框模板：一条 MultiBinding 同时取「当前条目」和「宿主的 TextSelector」，
            /// 交给 <see cref="SelectorTextConverter"/> 现算，因此换委托不需要重建模板。
            /// </summary>
            private static DataTemplate CreateSelectorTemplate()
            {
                MultiBinding binding = new MultiBinding();
                binding.Bindings.Add(new Binding());
                binding.Bindings.Add(new Binding("TextSelector")
                {
                    RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(FluentComboBox), 1)
                });
                binding.Converter = SelectorTextConverter.Instance;

                FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
                text.SetBinding(TextBlock.TextProperty, binding);
                text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);

                DataTemplate template = new DataTemplate();
                template.VisualTree = text;
                return template;
            }
        }

        /// <summary>把「条目 + 宿主委托」折成一行文字的转换器（宿主未设委托时退回 <c>ToString()</c>）。</summary>
        private sealed class SelectorTextConverter : IMultiValueConverter
        {
            public static readonly SelectorTextConverter Instance = new SelectorTextConverter();

            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
            {
                if (values == null || values.Length < 2 || values[0] == DependencyProperty.UnsetValue)
                {
                    return string.Empty;
                }

                Func<object, string> selector = values[1] as Func<object, string>;
                if (selector != null)
                {
                    return selector(values[0]) ?? string.Empty;
                }

                return values[0].ToString();
            }

            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }
    }

    /// <summary><see cref="FluentComboBox"/> 的下拉项：悬停 / 选中走 Subtle 与 Alt 系列令牌。</summary>
    [ToolboxItem(false)]
    public class FluentComboBoxItem : ComboBoxItem
    {
        static FluentComboBoxItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentComboBoxItem), new FrameworkPropertyMetadata(typeof(FluentComboBoxItem)));
        }
    }
}
