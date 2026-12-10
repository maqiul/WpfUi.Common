using System.Collections.Generic;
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
                site.ContentTemplateSelector = DisplayMemberPathSelector.Instance;
            }
        }

        /// <summary>按 DisplayMemberPath 现场生成选择框模板的选择器；一旦设了 ItemTemplate 就交还给模板自身的 ContentTemplate。</summary>
        private sealed class DisplayMemberPathSelector : DataTemplateSelector
        {
            public static readonly DisplayMemberPathSelector Instance = new DisplayMemberPathSelector();

            private static readonly Dictionary<string, DataTemplate> TemplateCache = new Dictionary<string, DataTemplate>();

            public override DataTemplate SelectTemplate(object item, DependencyObject container)
            {
                ContentPresenter presenter = container as ContentPresenter;
                if (presenter == null)
                {
                    return null;
                }

                ComboBox owner = presenter.TemplatedParent as ComboBox;
                if (owner == null || owner.ItemTemplate != null)
                {
                    return null;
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
