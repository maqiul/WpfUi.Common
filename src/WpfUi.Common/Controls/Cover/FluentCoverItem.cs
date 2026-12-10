using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentCoverFlow"/> 与 <see cref="FluentCoverView"/> 共用的一枚封面块，对应 WinformUi 的 <c>FluentCoverItem</c>。
    /// <para>
    /// 蓝本 → WPF 逐条映射：
    /// <list type="bullet">
    /// <item><description><c>Image Image</c>（<c>System.Drawing.Image</c>）→ <see cref="ImageProperty"/>，类型换成
    /// <see cref="ImageSource"/>，与 <see cref="FluentCarouselItem.Image"/> 同一族。</description></item>
    /// <item><description><c>Label</c> / <c>Description</c> / <c>Tag</c> → 同名依赖属性；蓝本是普通对象（GDI+ 每帧现读字段），
    /// 这里做成依赖属性，模板与绑定能即时反映运行期改动。<c>null</c> 归一为 <see cref="string.Empty"/> 的 setter 语义原样保留。</description></item>
    /// <item><description><c>[TypeConverter(ExpandableObjectConverter)]</c>、<c>[RefreshProperties(Repaint)]</c> 是 WinForms
    /// 属性面板的设计器特性，WPF 无对应物，不再保留；<c>[Category("Data")]</c> 换成仓库统一的 <c>"Fluent UI"</c>。</description></item>
    /// <item><description><c>ToString()</c> 返回 <c>Label</c>，与蓝本一致。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [Description("Fluent 封面块：一张封面图 + 标题 + 可选第二行说明 + 随带数据。")]
    public sealed class FluentCoverItem : DependencyObject
    {
        /// <summary>创建空白封面块。</summary>
        public FluentCoverItem()
        {
        }

        /// <summary>以图片和标题创建封面块，对应蓝本的同名构造。</summary>
        /// <param name="image">封面图，可为 null。</param>
        /// <param name="label">标题。</param>
        public FluentCoverItem(ImageSource image, string label)
        {
            Image = image;
            Label = label;
        }

        /// <summary>以图片、标题和说明创建封面块，对应蓝本的同名构造。</summary>
        /// <param name="image">封面图，可为 null。</param>
        /// <param name="label">标题。</param>
        /// <param name="description">第二行说明。</param>
        public FluentCoverItem(ImageSource image, string label, string description)
        {
            Image = image;
            Label = label;
            Description = description;
        }

        /// <summary>封面图；留空则只剩底板，对应蓝本的 <c>Image</c>。</summary>
        [Category("Fluent UI")]
        [Description("封面图，null 表示只留底板。")]
        public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
            "Image",
            typeof(ImageSource),
            typeof(FluentCoverItem),
            new PropertyMetadata(null));

        /// <summary>封面图，见 <see cref="ImageProperty"/>。</summary>
        public ImageSource Image
        {
            get { return GetValue(ImageProperty) as ImageSource; }
            set { SetValue(ImageProperty, value); }
        }

        /// <summary>块下方的一行标题，对应蓝本的 <c>Label</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("块下方的一行标题。")]
        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            "Label",
            typeof(string),
            typeof(FluentCoverItem),
            new PropertyMetadata(string.Empty));

        /// <summary>标题，见 <see cref="LabelProperty"/>；赋 null 归一为空串。</summary>
        public string Label
        {
            get { return (string)GetValue(LabelProperty); }
            set { SetValue(LabelProperty, value ?? string.Empty); }
        }

        /// <summary>第二行说明，封面墙用，封面流忽略，对应蓝本的 <c>Description</c>。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        [Description("第二行说明，封面墙用。")]
        public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
            "Description",
            typeof(string),
            typeof(FluentCoverItem),
            new PropertyMetadata(string.Empty));

        /// <summary>说明文字，见 <see cref="DescriptionProperty"/>；赋 null 归一为空串。</summary>
        public string Description
        {
            get { return (string)GetValue(DescriptionProperty); }
            set { SetValue(DescriptionProperty, value ?? string.Empty); }
        }

        /// <summary>随块携带的应用数据，对应蓝本的 <c>Tag</c>。</summary>
        [Category("Fluent UI")]
        [Description("随块携带的应用数据。")]
        public static readonly DependencyProperty TagProperty = DependencyProperty.Register(
            "Tag",
            typeof(object),
            typeof(FluentCoverItem),
            new PropertyMetadata(null));

        /// <summary>应用数据，见 <see cref="TagProperty"/>。</summary>
        public object Tag
        {
            get { return GetValue(TagProperty); }
            set { SetValue(TagProperty, value); }
        }

        /// <summary>返回标题，与蓝本一致，便于调试与直接展示。</summary>
        public override string ToString()
        {
            return Label;
        }
    }

    /// <summary>
    /// 持有 <see cref="FluentCoverItemCollection"/> 的控件回调面，对应蓝本的 internal 接口 <c>IFluentCoverOwner</c>。
    /// <para>蓝本在集合增删改后先 <c>_owner.Invalidate()</c>、再经本接口让宿主修正选区；这里语义原样保留。</para>
    /// </summary>
    internal interface IFluentCoverOwner
    {
        /// <summary>封面集合发生结构性变化后由集合回调。</summary>
        void CoverItemsChanged();
    }

    /// <summary>
    /// <see cref="FluentCoverFlow"/> / <see cref="FluentCoverView"/> 的封面块集合，对应蓝本的 <c>FluentCoverItemCollection</c>。
    /// <para>
    /// 蓝本 → WPF 逐条映射：
    /// <list type="bullet">
    /// <item><description><c>Collection&lt;FluentCoverItem&gt;</c> → <see cref="ObservableCollection{T}"/>；
    /// 蓝本的 <c>InsertItem / SetItem / RemoveItem / ClearItems</c> 四个钩子与 <c>Add(Image, string)</c> 重载原样保留。</description></item>
    /// <item><description>蓝本的 <c>Changed()</c> 调 <c>_owner.Invalidate()</c> + <see cref="IFluentCoverOwner.CoverItemsChanged"/>；
    /// 这里同名同序：<see cref="UIElement.InvalidateVisual"/> 顶替 <c>Invalidate</c>，接口回调不变。</description></item>
    /// <item><description>额外实现 <see cref="IAddChild"/>（与 <see cref="FluentCarouselItemCollection"/> 同法），
    /// 让 XAML 里能直接把 <c>&lt;ui:FluentCoverItem/&gt;</c> 写成宿主控件的子元素。</description></item>
    /// </list>
    /// </para>
    /// </summary>
    [Description("Fluent 封面控件的封面块集合。")]
    public sealed class FluentCoverItemCollection : ObservableCollection<FluentCoverItem>, IAddChild
    {
        private readonly Control _owner;

        internal FluentCoverItemCollection(Control owner)
        {
            _owner = owner;
        }

        /// <summary>由一张图片和标题追加一块，对应蓝本的 <c>Add(Image, string)</c>。</summary>
        /// <param name="image">封面图。</param>
        /// <param name="label">标题。</param>
        /// <returns>新块的下标。</returns>
        public int Add(ImageSource image, string label)
        {
            FluentCoverItem item = new FluentCoverItem(image, label);
            Add(item);
            return Count - 1;
        }

        /// <summary>加入一块，供 XAML 内容语法使用。</summary>
        /// <param name="value">必须是 <see cref="FluentCoverItem"/>。</param>
        void IAddChild.AddChild(object value)
        {
            FluentCoverItem item = value as FluentCoverItem;
            if (item == null)
            {
                throw new ArgumentException("封面集合只能接受 FluentCoverItem 作为子元素。", "value");
            }

            Add(item);
        }

        /// <summary>集合不接受文本内容。</summary>
        /// <param name="text">XAML 里写下的文本。</param>
        void IAddChild.AddText(string text)
        {
            throw new InvalidOperationException("FluentCoverItemCollection 不支持文本子元素。");
        }

        /// <summary>插入一块，null 拒绝，与蓝本一致。</summary>
        protected override void InsertItem(int index, FluentCoverItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            base.InsertItem(index, item);
            Changed();
        }

        /// <summary>替换一块，null 拒绝，与蓝本一致。</summary>
        protected override void SetItem(int index, FluentCoverItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            base.SetItem(index, item);
            Changed();
        }

        /// <summary>移除一块。</summary>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Changed();
        }

        /// <summary>清空全部。</summary>
        protected override void ClearItems()
        {
            base.ClearItems();
            Changed();
        }

        /// <summary>蓝本的 <c>Changed()</c>：先让宿主重绘，再走 <see cref="IFluentCoverOwner.CoverItemsChanged"/> 修正选区。</summary>
        private void Changed()
        {
            if (_owner == null)
            {
                return;
            }

            _owner.InvalidateVisual();
            IFluentCoverOwner target = _owner as IFluentCoverOwner;
            if (target != null)
            {
                target.CoverItemsChanged();
            }
        }
    }
}
