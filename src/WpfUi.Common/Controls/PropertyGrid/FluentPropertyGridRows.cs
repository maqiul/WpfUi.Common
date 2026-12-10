using System;
using System.ComponentModel;
using System.Windows;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// <see cref="FluentPropertyGrid"/> 的内部行模型：一行要么是分类头、要么是一个属性。
    /// 对应蓝本 <c>FluentPropertyGrid</c> 里的私有嵌套类 <c>Row</c>（Title / Descriptor / Height），
    /// 差别是 WPF 用数据绑定渲染，所以这里带上 <see cref="INotifyPropertyChanged"/> 通知，
    /// 并补充模板需要的显示态（选中、编辑中、悬停三角字形、计数文字）。
    /// <para>
    /// 注意：本类的 <see cref="PropertyChanged"/> 是 <see cref="INotifyPropertyChanged"/> 的属性
    /// 变更通知（绑定引擎使用），与 <see cref="FluentPropertyGrid.PropertyChanged"/>（属性值写入事件）
    /// 只是同名，语义不同，互不相干。
    /// </para>
    /// </summary>
    [ToolboxItem(false)]
    [Description("属性网格的行模型（分类头或属性行），由 FluentPropertyGrid 内部生成。")]
    public sealed class FluentPropertyGridRow : INotifyPropertyChanged
    {
        private string _valueText = string.Empty;
        private bool _isNonDefault;
        private bool _isReadOnlyRow;
        private bool _isSelected;
        private bool _isEditing;
        private bool _isExpanded = true;
        private int _itemCount;

        /// <summary>创建一行。标题与描述符二者其一有意义：分类头只有 <paramref name="title"/>，属性行两者都有。</summary>
        /// <param name="title">分类名（分类头行的标题；属性行用作所属分类）。</param>
        /// <param name="descriptor">属性描述符；分类头行传 null。</param>
        internal FluentPropertyGridRow(string title, PropertyDescriptor descriptor)
        {
            Title = title ?? string.Empty;
            Descriptor = descriptor;
            IsHeader = descriptor == null;
            DisplayName = descriptor != null ? descriptor.DisplayName : string.Empty;
            CategoryName = descriptor != null ? descriptor.Category : string.Empty;
            DescriptionText = descriptor != null ? descriptor.Description : string.Empty;
        }

        /// <summary>绑定引擎用的属性变更通知。</summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>是否是分类头行（蓝本里以 <c>Descriptor == null</c> 判断）。</summary>
        public bool IsHeader { get; private set; }

        /// <summary>分类名。对应蓝本 <c>Row.Title</c>。</summary>
        public string Title { get; private set; }

        /// <summary>属性描述符，反射与读写值都走它；分类头行为 null。对应蓝本 <c>Row.Descriptor</c>。</summary>
        public PropertyDescriptor Descriptor { get; private set; }

        /// <summary>显示名（<c>DisplayNameAttribute</c> 生效后的名字）。</summary>
        public string DisplayName { get; private set; }

        /// <summary>所属分类（<c>CategoryAttribute</c> 生效后的名字）。</summary>
        public string CategoryName { get; private set; }

        /// <summary>说明文字（<c>DescriptionAttribute</c> 生效后的内容），底部帮助区使用。</summary>
        public string DescriptionText { get; private set; }

        /// <summary>值列文字。对应蓝本 <c>ValueText(descriptor)</c> 的绘制结果。</summary>
        public string ValueText
        {
            get { return _valueText; }
            internal set
            {
                if (_valueText == value)
                {
                    return;
                }

                _valueText = value ?? string.Empty;
                Raise("ValueText");
            }
        }

        /// <summary>当前值是否偏离默认值（蓝本用 <c>ShouldSerializeValue</c> 判断，命中时名字加粗）。</summary>
        public bool IsNonDefault
        {
            get { return _isNonDefault; }
            internal set
            {
                if (_isNonDefault == value)
                {
                    return;
                }

                _isNonDefault = value;
                Raise("IsNonDefault");
            }
        }

        /// <summary>本行是否不可编辑（属性自身 <c>ReadOnlyAttribute</c> 或整表只读时置真）。</summary>
        public bool IsReadOnlyRow
        {
            get { return _isReadOnlyRow; }
            internal set
            {
                if (_isReadOnlyRow == value)
                {
                    return;
                }

                _isReadOnlyRow = value;
                Raise("IsReadOnlyRow");
            }
        }

        /// <summary>是否被选中（蓝本的 <c>_selected</c> 索引态在这里改成挂在行上，供模板触发器使用）。</summary>
        public bool IsSelected
        {
            get { return _isSelected; }
            internal set
            {
                if (_isSelected == value)
                {
                    return;
                }

                _isSelected = value;
                Raise("IsSelected");
            }
        }

        /// <summary>值列是否处于编辑态（蓝本用 <c>_editing</c> 描述符抑制值文字绘制，这里切换编辑器可见性）。</summary>
        public bool IsEditing
        {
            get { return _isEditing; }
            internal set
            {
                if (_isEditing == value)
                {
                    return;
                }

                _isEditing = value;
                Raise("IsEditing");
            }
        }

        /// <summary>分类头是否展开（蓝本的 <c>_collapsed</c> 集合取反；折叠时属性行不进入行表）。</summary>
        public bool IsExpanded
        {
            get { return _isExpanded; }
            internal set
            {
                if (_isExpanded == value)
                {
                    return;
                }

                _isExpanded = value;
                Raise("IsExpanded");
                Raise("ChevronGlyph");
            }
        }

        /// <summary>分类内属性条数，分类头行的计数文字使用。</summary>
        public int ItemCount
        {
            get { return _itemCount; }
            internal set
            {
                if (_itemCount == value)
                {
                    return;
                }

                _itemCount = value;
                Raise("ItemCount");
                Raise("CountText");
            }
        }

        /// <summary>折叠三角字形：展开 ChevronDown、收起 ChevronRight，对应蓝本 <c>PaintHeader</c> 的分支。</summary>
        public string ChevronGlyph
        {
            get
            {
                return FluentTypography.Glyph(IsExpanded
                    ? (int)SymbolRegular.ChevronDown24
                    : (int)SymbolRegular.ChevronRight24);
            }
        }

        /// <summary>分类头的计数文字，形如 <c>(3)</c>。蓝本未画计数，这里按移植要求补齐。</summary>
        public string CountText
        {
            get { return IsHeader ? "(" + _itemCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")" : string.Empty; }
        }

        private void Raise(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
