using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 功能区命令项的呈现种类，逐一对应 WinformUi <c>FluentRibbonItemKind</c> 的三个成员。
    /// </summary>
    public enum FluentRibbonItemKind
    {
        /// <summary>普通按钮命令。</summary>
        Button,

        /// <summary>按下后保持选中（合闸）的命令，选中态用强调色底呈现。</summary>
        Toggle,

        /// <summary>细分隔线，不占标题（文字）宽度。</summary>
        Separator
    }

    /// <summary>
    /// <see cref="FluentRibbon.ItemClicked"/> 的事件负载，对应 WinformUi 的 <c>FluentRibbonItemEventArgs</c>。
    /// </summary>
    public class FluentRibbonItemEventArgs : EventArgs
    {
        /// <summary>创建事件负载。</summary>
        /// <param name="item">被激活的功能区命令项。</param>
        public FluentRibbonItemEventArgs(FluentRibbonItem item)
            : base()
        {
            Item = item;
        }

        /// <summary>用户激活的那个命令项。</summary>
        public FluentRibbonItem Item
        {
            get;
            private set;
        }
    }

    /// <summary>
    /// 功能区面板上的一条命令，对应 WinformUi 的 <c>FluentRibbonItem</c>。
    /// <para>
    /// 与蓝本的映射（蓝本 <c>System.Drawing.Image</c> 在本库不存在）：
    /// <list type="bullet">
    /// <item><description><c>Image</c>（蓝本 <c>System.Drawing.Image</c>）→ 同名属性，类型换成
    /// <see cref="System.Windows.Media.ImageSource"/>；名不变、类型换，映射见 <see cref="Image"/>。</description></item>
    /// <item><description><c>Text / Large / Kind / Enabled / Checked / Description / Tag / Click / OnClick</c> → 同名同义。</description></item>
    /// <item><description>蓝本内部构造 <c>FluentRibbonItem(text, image, large)</c> 供集合便捷方法使用；这里额外给
    /// 公开无参构造，让 XAML 能直接写 <c>&lt;ui:FluentRibbonItem Text=".."/&gt;</c>。</description></item>
    /// </list>
    /// 与蓝本一致，它是普通对象而不是控件：真正上屏的可视化容器由 <see cref="FluentRibbon"/> 生成
    /// （见 <see cref="FluentRibbonItemView"/>）。属性赋值会沿 Item → Group → Ribbon 的链路上报重排，
    /// 与蓝本的 <c>Notify()</c> 链逐条对应。
    /// </para>
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentRibbonItem
    {
        private string _text = string.Empty;
        private ImageSource _image;
        private bool _large = true;
        private bool _enabled = true;
        private bool _checked;
        private string _description = string.Empty;
        private FluentRibbonItemKind _kind = FluentRibbonItemKind.Button;
        private object _tag;

        /// <summary>创建一个空命令项（XAML 用）。</summary>
        public FluentRibbonItem()
        {
        }

        /// <summary>创建一个带文字与图标的命令项。</summary>
        /// <param name="text">标题文字。</param>
        /// <param name="image">图标（可为 null）。</param>
        /// <param name="large">是否为大块磁贴。</param>
        public FluentRibbonItem(string text, ImageSource image, bool large)
        {
            _text = text ?? string.Empty;
            _image = image;
            _large = large;
        }

        /// <summary>所属分组（内部链路，供属性变更时上报重排）。</summary>
        internal FluentRibbonGroup OwnerGroup;

        /// <summary>画在图标下方（大项）或右侧（小项）的标题文字。赋值会触发重排，与蓝本一致。</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        public string Text
        {
            get { return _text; }
            set { _text = value ?? string.Empty; Notify(); }
        }

        /// <summary>
        /// 图标。蓝本是 <c>System.Drawing.Image</c>，本库对应 <see cref="System.Windows.Media.ImageSource"/>
        /// （位图或矢量源均可）；属性名保持 <c>Image</c> 不变，只有类型做了映射。
        /// </summary>
        [DefaultValue(null)]
        [Category("Appearance")]
        public ImageSource Image
        {
            get { return _image; }
            set { _image = value; Notify(); }
        }

        /// <summary>占高磁贴（true）还是叠放列里的一行（false）。对应蓝本的 <c>Large</c>。</summary>
        [DefaultValue(true)]
        [Category("Layout")]
        public bool Large
        {
            get { return _large; }
            set { _large = value; Notify(); }
        }

        /// <summary>命令项是普通按钮、合闸开关还是分隔线。对应蓝本的 <c>Kind</c>。</summary>
        [DefaultValue(FluentRibbonItemKind.Button)]
        [Category("Behavior")]
        public FluentRibbonItemKind Kind
        {
            get { return _kind; }
            set { _kind = value; Notify(); }
        }

        /// <summary>置灰并吞掉点击。对应蓝本的 <c>Enabled</c>。</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        public bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; Notify(); }
        }

        /// <summary>合闸状态，仅对 <see cref="FluentRibbonItemKind.Toggle"/> 有意义。对应蓝本的 <c>Checked</c>。</summary>
        [DefaultValue(false)]
        [Category("Behavior")]
        public bool Checked
        {
            get { return _checked; }
            set { _checked = value; Notify(); }
        }

        /// <summary>悬停命令项时工具提示里显示的文字。蓝本里该属性的 setter 不触发重排，这里保持一致。</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        public string Description
        {
            get { return _description; }
            set { _description = value ?? string.Empty; }
        }

        /// <summary>自由携带的数据。对应蓝本的 <c>Tag</c>；蓝本里 setter 不触发重排，这里保持一致。</summary>
        [DefaultValue(null)]
        [Category("Data")]
        public object Tag
        {
            get { return _tag; }
            set { _tag = value; }
        }

        /// <summary>命令项被激活时触发。对应蓝本的 <c>Click</c>。</summary>
        [Category("Behavior")]
        public event EventHandler Click;

        /// <summary>引发 <see cref="Click"/>。对应蓝本的 <c>OnClick</c>（蓝本签名带 <see cref="EventArgs"/> 形参，原样保留）。</summary>
        /// <param name="e">事件参数。</param>
        protected internal virtual void OnClick(EventArgs e)
        {
            EventHandler handler = Click;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>沿 Item → Group → Ribbon 链路上报内容变化（蓝本的 <c>Notify</c>）。</summary>
        internal void Notify()
        {
            FluentRibbonGroup group = OwnerGroup;
            if (group != null)
            {
                group.Notify();
            }
        }
    }

    /// <summary>
    /// <see cref="FluentRibbonGroup.Items"/> 的可编辑列表，对应蓝本派生自 <c>CollectionBase</c> 的
    /// <c>FluentRibbonItemCollection</c>。方法名（Add / AddSmall / AddSeparator / Insert / Remove /
    /// Contains / IndexOf）与蓝本一一对应；增删改后自动绑定 <c>OwnerGroup</c> 并触发功能区重排。
    /// </summary>
    public class FluentRibbonItemCollection : IEnumerable<FluentRibbonItem>, IList, IAddChild
    {
        private readonly List<FluentRibbonItem> _items = new List<FluentRibbonItem>();
        private readonly FluentRibbonGroup _owner;

        internal FluentRibbonItemCollection(FluentRibbonGroup owner)
        {
            _owner = owner;
        }

        /// <summary>命令项数量。</summary>
        public int Count
        {
            get { return _items.Count; }
        }

        /// <summary>按下标取命令项。</summary>
        /// <param name="index">下标。</param>
        /// <returns>该下标上的命令项。</returns>
        public FluentRibbonItem this[int index]
        {
            get { return _items[index]; }
            set
            {
                FluentRibbonItem item = value ?? new FluentRibbonItem();
                _items[index] = item;
                Bind();
            }
        }

        /// <summary>追加一个命令项，返回其下标（蓝本同款签名）。</summary>
        /// <param name="item">要追加的命令项。</param>
        /// <returns>新项的下标。</returns>
        public int Add(FluentRibbonItem item)
        {
            item.OwnerGroup = _owner;
            int index = _items.Count;
            _items.Add(item);
            Bind();
            return index;
        }

        /// <summary>追加一个大磁贴命令并返回它。对应蓝本的 <c>Add(text, image)</c>（蓝本 <c>Image</c> 为 <c>System.Drawing.Image</c>，这里为 <see cref="ImageSource"/>）。</summary>
        /// <param name="text">标题文字。</param>
        /// <param name="image">图标。</param>
        /// <returns>新追加的命令项。</returns>
        public FluentRibbonItem Add(string text, ImageSource image)
        {
            FluentRibbonItem item = new FluentRibbonItem(text, image, true);
            Add(item);
            return item;
        }

        /// <summary>追加一个叠放列里的小命令并返回它。对应蓝本的 <c>AddSmall(text, image)</c>。</summary>
        /// <param name="text">标题文字。</param>
        /// <param name="image">图标。</param>
        /// <returns>新追加的命令项。</returns>
        public FluentRibbonItem AddSmall(string text, ImageSource image)
        {
            FluentRibbonItem item = new FluentRibbonItem(text, image, false);
            Add(item);
            return item;
        }

        /// <summary>追加一条分隔线并返回它。对应蓝本的 <c>AddSeparator()</c>。</summary>
        /// <returns>新追加分隔项。</returns>
        public FluentRibbonItem AddSeparator()
        {
            FluentRibbonItem item = new FluentRibbonItem(string.Empty, null, false);
            item.Kind = FluentRibbonItemKind.Separator;
            Add(item);
            return item;
        }

        /// <summary>在指定位置插入命令项。对应蓝本的 <c>Insert(index, item)</c>。</summary>
        /// <param name="index">插入位置。</param>
        /// <param name="item">要插入的命令项。</param>
        public void Insert(int index, FluentRibbonItem item)
        {
            item.OwnerGroup = _owner;
            _items.Insert(index, item);
            Bind();
        }

        /// <summary>移除一个命令项。对应蓝本的 <c>Remove(item)</c>。</summary>
        /// <param name="item">要移除的命令项。</param>
        public void Remove(FluentRibbonItem item)
        {
            if (_items.Remove(item))
            {
                Bind();
            }
        }

        /// <summary>按下标移除命令项（补上 <c>CollectionBase</c> 原生的 <c>RemoveAt</c>）。</summary>
        /// <param name="index">要移除的下标。</param>
        public void RemoveAt(int index)
        {
            _items.RemoveAt(index);
            Bind();
        }

        /// <summary>清空全部命令项（蓝本经由 <c>CollectionBase.Clear</c> 提供，这里同名保留）。</summary>
        public void Clear()
        {
            if (_items.Count == 0)
            {
                return;
            }

            _items.Clear();
            Bind();
        }

        /// <summary>列表是否包含该命令项。对应蓝本的 <c>Contains(item)</c>。</summary>
        /// <param name="item">要查找的命令项。</param>
        /// <returns>包含返回 true。</returns>
        public bool Contains(FluentRibbonItem item)
        {
            return _items.Contains(item);
        }

        /// <summary>命令项的下标；不存在返回 -1。对应蓝本的 <c>IndexOf(item)</c>。</summary>
        /// <param name="item">要查找的命令项。</param>
        /// <returns>下标或 -1。</returns>
        public int IndexOf(FluentRibbonItem item)
        {
            return _items.IndexOf(item);
        }

        /// <summary>加入一个命令项，供 XAML 内容语法使用。</summary>
        /// <param name="value">必须是 <see cref="FluentRibbonItem"/>。</param>
        void IAddChild.AddChild(object value)
        {
            FluentRibbonItem child = value as FluentRibbonItem;
            if (child == null)
            {
                throw new ArgumentException("命令集合只能接受 FluentRibbonItem 作为子元素。", "value");
            }

            Add(child);
        }

        /// <summary>集合不接受文本子元素。</summary>
        /// <param name="text">XAML 里写下的文本。</param>
        void IAddChild.AddText(string text)
        {
            throw new InvalidOperationException("FluentRibbonItemCollection 不支持文本子元素。");
        }

        /// <summary>把 XAML 交来的对象收敛为命令项，类型不符则抛出可读异常。</summary>
        /// <param name="value">待转换的对象。</param>
        /// <returns>强类型命令项。</returns>
        private static FluentRibbonItem CoerceItem(object value)
        {
            FluentRibbonItem typed = value as FluentRibbonItem;
            if (typed == null)
            {
                throw new ArgumentException("FluentRibbonItemCollection 只能接受 FluentRibbonItem 作为子元素。", "value");
            }

            return typed;
        }

        /// <summary>非泛型追加，供 XAML 的只读集合内容语法使用。</summary>
        /// <param name="value">要追加的命令项。</param>
        /// <returns>新元素的的下标。</returns>
        int IList.Add(object value)
        {
            return Add(CoerceItem(value));
        }

        /// <summary>非泛型包含判断。</summary>
        /// <param name="value">待查对象。</param>
        /// <returns>包含返回 <c>true</c>。</returns>
        bool IList.Contains(object value)
        {
            return Contains(value as FluentRibbonItem);
        }

        /// <summary>非泛型下标查找。</summary>
        /// <param name="value">待查对象。</param>
        /// <returns>下标，找不到返回 -1。</returns>
        int IList.IndexOf(object value)
        {
            return IndexOf(value as FluentRibbonItem);
        }

        /// <summary>非泛型插入。</summary>
        /// <param name="index">插入位置。</param>
        /// <param name="value">要插入的命令项。</param>
        void IList.Insert(int index, object value)
        {
            Insert(index, CoerceItem(value));
        }

        /// <summary>非泛型移除。</summary>
        /// <param name="value">要移除的命令项。</param>
        void IList.Remove(object value)
        {
            Remove(value as FluentRibbonItem);
        }

        /// <summary>集合尺寸随增删而变，恒为 <c>false</c>。</summary>
        bool IList.IsFixedSize
        {
            get { return false; }
        }

        /// <summary>集合始终可写。</summary>
        bool IList.IsReadOnly
        {
            get { return false; }
        }

        /// <summary>非泛型索引器，读写都转交强类型索引器以保持绑定与刷新语义。</summary>
        /// <param name="index">下标。</param>
        /// <returns>该下标上的命令项。</returns>
        object IList.this[int index]
        {
            get { return this[index]; }
            set { this[index] = CoerceItem(value); }
        }

        /// <summary>集合不是线程安全的，恒为 <c>false</c>。</summary>
        bool ICollection.IsSynchronized
        {
            get { return false; }
        }

        /// <summary>同步根，返回集合自身。</summary>
        object ICollection.SyncRoot
        {
            get { return this; }
        }

        /// <summary>把元素复制进一个数组。</summary>
        /// <param name="array">目标数组。</param>
        /// <param name="index">目标起始下标。</param>
        void ICollection.CopyTo(Array array, int index)
        {
            CopyToTyped(array, index);
        }

        private void CopyToTyped(Array array, int index)
        {
            for (int i = 0; i < Count; i++)
            {
                array.SetValue(this[i], index + i);
            }
        }
        /// <summary>顺序枚举命令项。</summary>
        /// <returns>命令项枚举器。</returns>
        public IEnumerator<FluentRibbonItem> GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        /// <summary>统一回填归属链并通知功能区重排（对应蓝本的 <c>Bind</c>）。</summary>
        private void Bind()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].OwnerGroup = _owner;
            }

            if (_owner != null)
            {
                _owner.Notify();
            }
        }
    }

    /// <summary>
    /// 一板带标题的命令块，组与组之间以发丝线分隔，对应 WinformUi 的 <c>FluentRibbonGroup</c>。
    /// <para>
    /// 属性映射：<c>Title / Visible / Items</c> → 同名；<c>OwnerRibbon</c> 与 <c>Notify</c> 保持内部链路。
    /// XAML 里可直接嵌套书写（<c>[ContentProperty("Items")]</c>）：
    /// <c>&lt;ui:FluentRibbonGroup Title="粘贴"&gt;&lt;ui:FluentRibbonItem .../&gt;&lt;/ui:FluentRibbonGroup&gt;</c>。
    /// </para>
    /// </summary>
    [ContentProperty("Items")]
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentRibbonGroup
    {
        private readonly FluentRibbonItemCollection _items;
        private string _title = string.Empty;
        private bool _visible = true;

        /// <summary>创建一个空分组（XAML 用）。</summary>
        public FluentRibbonGroup()
        {
            _items = new FluentRibbonItemCollection(this);
        }

        /// <summary>创建一个带标题的分组。</summary>
        /// <param name="title">分组标题。</param>
        public FluentRibbonGroup(string title)
        {
            _title = title ?? string.Empty;
            _items = new FluentRibbonItemCollection(this);
        }

        /// <summary>所属功能区（内部链路）。</summary>
        internal FluentRibbon OwnerRibbon;

        /// <summary>画在命令块下方的标题。对应蓝本的 <c>Title</c>。</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        public string Title
        {
            get { return _title; }
            set { _title = value ?? string.Empty; Notify(); }
        }

        /// <summary>分组是否参与排布。对应蓝本的 <c>Visible</c>。</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        public bool Visible
        {
            get { return _visible; }
            set { _visible = value; Notify(); }
        }

        /// <summary>本组的命令项列表。</summary>
        [Category("Fluent")]
        public FluentRibbonItemCollection Items
        {
            get { return _items; }
        }

        /// <summary>上报内容变化到所属功能区（蓝本的 <c>Notify</c>，那边是 internal，这里同名）。</summary>
        internal void Notify()
        {
            FluentRibbon ribbon = OwnerRibbon;
            if (ribbon != null)
            {
                ribbon.OnItemsChanged();
            }
        }
    }

    /// <summary>
    /// <see cref="FluentRibbonTab.Groups"/> 的可编辑列表，对应蓝本的 <c>FluentRibbonGroupCollection</c>。
    /// 方法名（Add / Insert / Remove / IndexOf）与蓝本一一对应；<c>Add(title)</c> 便捷重载返回新分组。
    /// </summary>
    public class FluentRibbonGroupCollection : IEnumerable<FluentRibbonGroup>, IList, IAddChild
    {
        private readonly List<FluentRibbonGroup> _groups = new List<FluentRibbonGroup>();
        private readonly FluentRibbonTab _owner;

        internal FluentRibbonGroupCollection(FluentRibbonTab owner)
        {
            _owner = owner;
        }

        /// <summary>分组数量。</summary>
        public int Count
        {
            get { return _groups.Count; }
        }

        /// <summary>按下标取分组。</summary>
        /// <param name="index">下标。</param>
        /// <returns>该下标上的分组。</returns>
        public FluentRibbonGroup this[int index]
        {
            get { return _groups[index]; }
            set
            {
                FluentRibbonGroup group = value ?? new FluentRibbonGroup();
                _groups[index] = group;
                Bind();
            }
        }

        /// <summary>追加一个分组，返回其下标。对应蓝本的 <c>Add(group)</c>。</summary>
        /// <param name="group">要追加的分组。</param>
        /// <returns>新分组的下标。</returns>
        public int Add(FluentRibbonGroup group)
        {
            group.OwnerRibbon = _owner != null ? _owner.OwnerRibbon : null;
            int index = _groups.Count;
            _groups.Add(group);
            Bind();
            return index;
        }

        /// <summary>按标题追加一个分组并返回它。对应蓝本的 <c>Add(title)</c>。</summary>
        /// <param name="title">分组标题。</param>
        /// <returns>新追加的分组。</returns>
        public FluentRibbonGroup Add(string title)
        {
            FluentRibbonGroup group = new FluentRibbonGroup(title);
            Add(group);
            return group;
        }

        /// <summary>在指定位置插入分组。对应蓝本的 <c>Insert(index, group)</c>。</summary>
        /// <param name="index">插入位置。</param>
        /// <param name="group">要插入的分组。</param>
        public void Insert(int index, FluentRibbonGroup group)
        {
            group.OwnerRibbon = _owner != null ? _owner.OwnerRibbon : null;
            _groups.Insert(index, group);
            Bind();
        }

        /// <summary>移除一个分组。对应蓝本的 <c>Remove(group)</c>。</summary>
        /// <param name="group">要移除的分组。</param>
        public void Remove(FluentRibbonGroup group)
        {
            if (_groups.Remove(group))
            {
                Bind();
            }
        }

        /// <summary>按下标移除分组。</summary>
        /// <param name="index">要移除的下标。</param>
        public void RemoveAt(int index)
        {
            _groups.RemoveAt(index);
            Bind();
        }

        /// <summary>清空全部分组。</summary>
        public void Clear()
        {
            if (_groups.Count == 0)
            {
                return;
            }

            _groups.Clear();
            Bind();
        }

        /// <summary>列表是否包含该分组（蓝本经由 <c>CollectionBase</c> 的 <c>Contains</c> 提供，同名保留）。</summary>
        /// <param name="group">要查找的分组。</param>
        /// <returns>包含返回 true。</returns>
        public bool Contains(FluentRibbonGroup group)
        {
            return _groups.Contains(group);
        }

        /// <summary>分组的下标；不存在返回 -1。对应蓝本的 <c>IndexOf(group)</c>。</summary>
        /// <param name="group">要查找的分组。</param>
        /// <returns>下标或 -1。</returns>
        public int IndexOf(FluentRibbonGroup group)
        {
            return _groups.IndexOf(group);
        }

        /// <summary>加入一个分组，供 XAML 内容语法使用。</summary>
        /// <param name="value">必须是 <see cref="FluentRibbonGroup"/>。</param>
        void IAddChild.AddChild(object value)
        {
            FluentRibbonGroup child = value as FluentRibbonGroup;
            if (child == null)
            {
                throw new ArgumentException("分组集合只能接受 FluentRibbonGroup 作为子元素。", "value");
            }

            Add(child);
        }

        /// <summary>集合不接受文本子元素。</summary>
        /// <param name="text">XAML 里写下的文本。</param>
        void IAddChild.AddText(string text)
        {
            throw new InvalidOperationException("FluentRibbonGroupCollection 不支持文本子元素。");
        }

        /// <summary>把 XAML 交来的对象收敛为分组，类型不符则抛出可读异常。</summary>
        /// <param name="value">待转换的对象。</param>
        /// <returns>强类型分组。</returns>
        private static FluentRibbonGroup CoerceGroup(object value)
        {
            FluentRibbonGroup typed = value as FluentRibbonGroup;
            if (typed == null)
            {
                throw new ArgumentException("FluentRibbonGroupCollection 只能接受 FluentRibbonGroup 作为子元素。", "value");
            }

            return typed;
        }

        /// <summary>非泛型追加，供 XAML 的只读集合内容语法使用。</summary>
        /// <param name="value">要追加的分组。</param>
        /// <returns>新元素的的下标。</returns>
        int IList.Add(object value)
        {
            return Add(CoerceGroup(value));
        }

        /// <summary>非泛型包含判断。</summary>
        /// <param name="value">待查对象。</param>
        /// <returns>包含返回 <c>true</c>。</returns>
        bool IList.Contains(object value)
        {
            return Contains(value as FluentRibbonGroup);
        }

        /// <summary>非泛型下标查找。</summary>
        /// <param name="value">待查对象。</param>
        /// <returns>下标，找不到返回 -1。</returns>
        int IList.IndexOf(object value)
        {
            return IndexOf(value as FluentRibbonGroup);
        }

        /// <summary>非泛型插入。</summary>
        /// <param name="index">插入位置。</param>
        /// <param name="value">要插入的分组。</param>
        void IList.Insert(int index, object value)
        {
            Insert(index, CoerceGroup(value));
        }

        /// <summary>非泛型移除。</summary>
        /// <param name="value">要移除的分组。</param>
        void IList.Remove(object value)
        {
            Remove(value as FluentRibbonGroup);
        }

        /// <summary>集合尺寸随增删而变，恒为 <c>false</c>。</summary>
        bool IList.IsFixedSize
        {
            get { return false; }
        }

        /// <summary>集合始终可写。</summary>
        bool IList.IsReadOnly
        {
            get { return false; }
        }

        /// <summary>非泛型索引器，读写都转交强类型索引器以保持绑定与刷新语义。</summary>
        /// <param name="index">下标。</param>
        /// <returns>该下标上的分组。</returns>
        object IList.this[int index]
        {
            get { return this[index]; }
            set { this[index] = CoerceGroup(value); }
        }

        /// <summary>集合不是线程安全的，恒为 <c>false</c>。</summary>
        bool ICollection.IsSynchronized
        {
            get { return false; }
        }

        /// <summary>同步根，返回集合自身。</summary>
        object ICollection.SyncRoot
        {
            get { return this; }
        }

        /// <summary>把元素复制进一个数组。</summary>
        /// <param name="array">目标数组。</param>
        /// <param name="index">目标起始下标。</param>
        void ICollection.CopyTo(Array array, int index)
        {
            CopyToTyped(array, index);
        }

        private void CopyToTyped(Array array, int index)
        {
            for (int i = 0; i < Count; i++)
            {
                array.SetValue(this[i], index + i);
            }
        }
        /// <summary>顺序枚举分组。</summary>
        /// <returns>分组枚举器。</returns>
        public IEnumerator<FluentRibbonGroup> GetEnumerator()
        {
            return _groups.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _groups.GetEnumerator();
        }

        /// <summary>统一回填归属链（组 → 功能区、项 → 组）并通知重排（对应蓝本的 <c>Bind</c>）。</summary>
        private void Bind()
        {
            FluentRibbon ribbon = _owner != null ? _owner.OwnerRibbon : null;
            for (int i = 0; i < _groups.Count; i++)
            {
                FluentRibbonGroup group = _groups[i];
                group.OwnerRibbon = ribbon;
                for (int j = 0; j < group.Items.Count; j++)
                {
                    group.Items[j].OwnerGroup = group;
                }
            }

            if (_owner != null)
            {
                _owner.Notify();
            }
        }
    }

    /// <summary>
    /// 功能区的一页：一个标签头 + 它揭示的若干分组，对应 WinformUi 的 <c>FluentRibbonTab</c>。
    /// <para>
    /// 属性映射：<c>Text / Visible / IsSelected / Groups / AddGroup</c> → 同名；
    /// <c>Image</c>（蓝本 <c>System.Drawing.Image</c>）→ 同名 <see cref="ImageSource"/> 类型。
    /// XAML 里可直接嵌套书写（<c>[ContentProperty("Groups")]</c>）。
    /// </para>
    /// </summary>
    [ContentProperty("Groups")]
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentRibbonTab
    {
        private readonly FluentRibbonGroupCollection _groups;
        private string _text = string.Empty;
        private ImageSource _image;
        private bool _visible = true;
        private bool _selected;

        /// <summary>创建一个空标签页（XAML 用）。</summary>
        public FluentRibbonTab()
        {
            _groups = new FluentRibbonGroupCollection(this);
        }

        /// <summary>创建一个带文字的标签页。</summary>
        /// <param name="text">标签文字。</param>
        public FluentRibbonTab(string text)
        {
            _text = text ?? string.Empty;
            _groups = new FluentRibbonGroupCollection(this);
        }

        /// <summary>所属功能区（内部链路）。</summary>
        internal FluentRibbon OwnerRibbon;

        /// <summary>标签头文字。对应蓝本的 <c>Text</c>。</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        public string Text
        {
            get { return _text; }
            set { _text = value ?? string.Empty; Notify(); }
        }

        /// <summary>
        /// 标签头左侧的图标。蓝本是 <c>System.Drawing.Image</c>，本库换成 <see cref="ImageSource"/>，
        /// 属性名保持不变。
        /// </summary>
        [DefaultValue(null)]
        [Category("Appearance")]
        public ImageSource Image
        {
            get { return _image; }
            set { _image = value; Notify(); }
        }

        /// <summary>标签头是否参与排布。对应蓝本的 <c>Visible</c>。</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        public bool Visible
        {
            get { return _visible; }
            set { _visible = value; Notify(); }
        }

        /// <summary>本页是否为当前展示页。读取对蓝本的 <c>IsSelected</c>；写入留给 <see cref="FluentRibbon"/>（蓝本亦是 internal set）。</summary>
        [Browsable(false)]
        public bool IsSelected
        {
            get { return _selected; }
            internal set { _selected = value; }
        }

        /// <summary>本页排布的分组列表。</summary>
        [Category("Fluent")]
        public FluentRibbonGroupCollection Groups
        {
            get { return _groups; }
        }

        /// <summary>按标题追加一个分组并返回它。对应蓝本的 <c>AddGroup(title)</c>。</summary>
        /// <param name="title">分组标题。</param>
        /// <returns>新追加的分组。</returns>
        public FluentRibbonGroup AddGroup(string title)
        {
            return _groups.Add(title);
        }

        /// <summary>上报内容变化到所属功能区（蓝本的 <c>Notify</c>）。</summary>
        internal void Notify()
        {
            FluentRibbon ribbon = OwnerRibbon;
            if (ribbon != null)
            {
                ribbon.OnItemsChanged();
            }
        }
    }

    /// <summary>
    /// <see cref="FluentRibbon.Tabs"/> 的可编辑列表，对应蓝本的 <c>FluentRibbonTabCollection</c>。
    /// 方法名（Add / Insert / Remove / IndexOf）与蓝本一一对应；<c>Add(text)</c> 便捷重载返回新标签页。
    /// </summary>
    public class FluentRibbonTabCollection : IEnumerable<FluentRibbonTab>, IList, IAddChild
    {
        private readonly List<FluentRibbonTab> _tabs = new List<FluentRibbonTab>();
        private readonly FluentRibbon _owner;

        internal FluentRibbonTabCollection(FluentRibbon owner)
        {
            _owner = owner;
        }

        /// <summary>标签页数量。</summary>
        public int Count
        {
            get { return _tabs.Count; }
        }

        /// <summary>按下标取标签页（含隐藏页，与蓝本一致）。</summary>
        /// <param name="index">下标。</param>
        /// <returns>该下标上的标签页。</returns>
        public FluentRibbonTab this[int index]
        {
            get { return _tabs[index]; }
            set
            {
                FluentRibbonTab tab = value ?? new FluentRibbonTab();
                _tabs[index] = tab;
                Bind(tab);
                if (_owner != null)
                {
                    _owner.OnItemsChanged();
                }
            }
        }

        /// <summary>追加一个标签页，返回其下标。对应蓝本的 <c>Add(tab)</c>。</summary>
        /// <param name="tab">要追加的标签页。</param>
        /// <returns>新标签页的下标。</returns>
        public int Add(FluentRibbonTab tab)
        {
            Bind(tab);
            int index = _tabs.Count;
            _tabs.Add(tab);
            NotifyOwner();
            return index;
        }

        /// <summary>按文字追加一个标签页并返回它。对应蓝本的 <c>Add(text)</c>。</summary>
        /// <param name="text">标签文字。</param>
        /// <returns>新追加的标签页。</returns>
        public FluentRibbonTab Add(string text)
        {
            FluentRibbonTab tab = new FluentRibbonTab(text);
            Add(tab);
            return tab;
        }

        /// <summary>在指定位置插入标签页。对应蓝本的 <c>Insert(index, tab)</c>。</summary>
        /// <param name="index">插入位置。</param>
        /// <param name="tab">要插入的标签页。</param>
        public void Insert(int index, FluentRibbonTab tab)
        {
            Bind(tab);
            _tabs.Insert(index, tab);
            NotifyOwner();
        }

        /// <summary>移除一个标签页。对应蓝本的 <c>Remove(tab)</c>。</summary>
        /// <param name="tab">要移除的标签页。</param>
        public void Remove(FluentRibbonTab tab)
        {
            if (_tabs.Remove(tab))
            {
                NotifyOwner();
            }
        }

        /// <summary>按下标移除标签页。</summary>
        /// <param name="index">要移除的下标。</param>
        public void RemoveAt(int index)
        {
            _tabs.RemoveAt(index);
            NotifyOwner();
        }

        /// <summary>清空全部标签页。</summary>
        public void Clear()
        {
            if (_tabs.Count == 0)
            {
                return;
            }

            _tabs.Clear();
            NotifyOwner();
        }

        /// <summary>列表是否包含该标签页。</summary>
        /// <param name="tab">要查找的标签页。</param>
        /// <returns>包含返回 true。</returns>
        public bool Contains(FluentRibbonTab tab)
        {
            return _tabs.Contains(tab);
        }

        /// <summary>标签页的下标；不存在返回 -1。对应蓝本的 <c>IndexOf(tab)</c>。</summary>
        /// <param name="tab">要查找的标签页。</param>
        /// <returns>下标或 -1。</returns>
        public int IndexOf(FluentRibbonTab tab)
        {
            return _tabs.IndexOf(tab);
        }

        /// <summary>加入一个标签页，供 XAML 内容语法使用。</summary>
        /// <param name="value">必须是 <see cref="FluentRibbonTab"/>。</param>
        void IAddChild.AddChild(object value)
        {
            FluentRibbonTab child = value as FluentRibbonTab;
            if (child == null)
            {
                throw new ArgumentException("标签集合只能接受 FluentRibbonTab 作为子元素。", "value");
            }

            Add(child);
        }

        /// <summary>集合不接受文本子元素。</summary>
        /// <param name="text">XAML 里写下的文本。</param>
        void IAddChild.AddText(string text)
        {
            throw new InvalidOperationException("FluentRibbonTabCollection 不支持文本子元素。");
        }

        /// <summary>把 XAML 交来的对象收敛为标签页，类型不符则抛出可读异常。</summary>
        /// <param name="value">待转换的对象。</param>
        /// <returns>强类型标签页。</returns>
        private static FluentRibbonTab CoerceTab(object value)
        {
            FluentRibbonTab typed = value as FluentRibbonTab;
            if (typed == null)
            {
                throw new ArgumentException("FluentRibbonTabCollection 只能接受 FluentRibbonTab 作为子元素。", "value");
            }

            return typed;
        }

        /// <summary>非泛型追加，供 XAML 的只读集合内容语法使用。</summary>
        /// <param name="value">要追加的标签页。</param>
        /// <returns>新元素的的下标。</returns>
        int IList.Add(object value)
        {
            return Add(CoerceTab(value));
        }

        /// <summary>非泛型包含判断。</summary>
        /// <param name="value">待查对象。</param>
        /// <returns>包含返回 <c>true</c>。</returns>
        bool IList.Contains(object value)
        {
            return Contains(value as FluentRibbonTab);
        }

        /// <summary>非泛型下标查找。</summary>
        /// <param name="value">待查对象。</param>
        /// <returns>下标，找不到返回 -1。</returns>
        int IList.IndexOf(object value)
        {
            return IndexOf(value as FluentRibbonTab);
        }

        /// <summary>非泛型插入。</summary>
        /// <param name="index">插入位置。</param>
        /// <param name="value">要插入的标签页。</param>
        void IList.Insert(int index, object value)
        {
            Insert(index, CoerceTab(value));
        }

        /// <summary>非泛型移除。</summary>
        /// <param name="value">要移除的标签页。</param>
        void IList.Remove(object value)
        {
            Remove(value as FluentRibbonTab);
        }

        /// <summary>集合尺寸随增删而变，恒为 <c>false</c>。</summary>
        bool IList.IsFixedSize
        {
            get { return false; }
        }

        /// <summary>集合始终可写。</summary>
        bool IList.IsReadOnly
        {
            get { return false; }
        }

        /// <summary>非泛型索引器，读写都转交强类型索引器以保持绑定与刷新语义。</summary>
        /// <param name="index">下标。</param>
        /// <returns>该下标上的标签页。</returns>
        object IList.this[int index]
        {
            get { return this[index]; }
            set { this[index] = CoerceTab(value); }
        }

        /// <summary>集合不是线程安全的，恒为 <c>false</c>。</summary>
        bool ICollection.IsSynchronized
        {
            get { return false; }
        }

        /// <summary>同步根，返回集合自身。</summary>
        object ICollection.SyncRoot
        {
            get { return this; }
        }

        /// <summary>把元素复制进一个数组。</summary>
        /// <param name="array">目标数组。</param>
        /// <param name="index">目标起始下标。</param>
        void ICollection.CopyTo(Array array, int index)
        {
            CopyToTyped(array, index);
        }

        private void CopyToTyped(Array array, int index)
        {
            for (int i = 0; i < Count; i++)
            {
                array.SetValue(this[i], index + i);
            }
        }
        /// <summary>顺序枚举标签页。</summary>
        /// <returns>标签页枚举器。</returns>
        public IEnumerator<FluentRibbonTab> GetEnumerator()
        {
            return _tabs.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _tabs.GetEnumerator();
        }

        /// <summary>把标签页及其下所有分组、命令项的归属链一次补齐（对应蓝本的 <c>Bind(tab)</c>）。</summary>
        private void Bind(FluentRibbonTab tab)
        {
            tab.OwnerRibbon = _owner;
            for (int i = 0; i < tab.Groups.Count; i++)
            {
                FluentRibbonGroup group = tab.Groups[i];
                group.OwnerRibbon = _owner;
                for (int j = 0; j < group.Items.Count; j++)
                {
                    group.Items[j].OwnerGroup = group;
                }
            }
        }

        private void NotifyOwner()
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                Bind(_tabs[i]);
            }

            if (_owner != null)
            {
                _owner.OnItemsChanged();
            }
        }
    }
}
