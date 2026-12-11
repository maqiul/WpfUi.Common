using System;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 富文本框：原生 <see cref="RichTextBox"/> 引擎换上 Fluent 圆角外壳，
    /// 聚焦时同样显示 2px 强调色下划线；额外提供纯文本 / RTF 读写与「禁止框选」开关。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 富文本框，支持纯文本与 RTF 读写；多行编辑，占位文字在内容为空时显示。")]
    public class FluentRichTextBox : RichTextBox
    {
        static FluentRichTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentRichTextBox), new FrameworkPropertyMetadata(typeof(FluentRichTextBox)));
        }

        public FluentRichTextBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            TextChanged += delegate { SetValue(HasTextPropertyKey, GetPlainText().Length > 0); };
        }

        /// <summary>占位文字；内容为空时显示。</summary>
        [Category("Fluent UI")]
        [Description("占位文字。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentRichTextBox),
            new PropertyMetadata(string.Empty));

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("输入框圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentRichTextBox),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>
        /// 是否允许用户框选。false 时拖拽、双击取词、Shift 扩展、Ctrl+A 全部拦下，
        /// 但光标定位与编辑不受影响；与 只读属性 <c>IsReadOnly</c> 相互独立
        /// （只读仍可选中复制，这正是本开关用来区分开的场景）。
        /// </summary>
        [Category("Fluent UI")]
        [Description("禁止用户框选文字；光标定位与编辑不受影响。")]
        public static readonly DependencyProperty IsTextSelectionEnabledProperty = DependencyProperty.Register(
            "IsTextSelectionEnabled",
            typeof(bool),
            typeof(FluentRichTextBox),
            new PropertyMetadata(true, OnIsTextSelectionEnabledChanged));

        public bool IsTextSelectionEnabled
        {
            get { return (bool)GetValue(IsTextSelectionEnabledProperty); }
            set { SetValue(IsTextSelectionEnabledProperty, value); }
        }

        /// <summary>当前是否已有内容，占位文字显隐据此判断。</summary>
        private static readonly DependencyPropertyKey HasTextPropertyKey = DependencyProperty.RegisterReadOnly(
            "HasText",
            typeof(bool),
            typeof(FluentRichTextBox),
            new PropertyMetadata(false));

        public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

        public bool HasText
        {
            get { return (bool)GetValue(HasTextProperty); }
        }

        /// <summary>纯文本内容（不含富文本样式）；赋 null 按空串处理。派生类可改写其读写目标。</summary>
        [Category("Fluent UI")]
        [Description("纯文本内容。")]
        public virtual string Text
        {
            get { return GetPlainText(); }
            set
            {
                TextRange range = new TextRange(Document.ContentStart, Document.ContentEnd);
                range.Text = value ?? string.Empty;
            }
        }

        /// <summary>RTF 内容；整体替换当前文档。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Rtf
        {
            get
            {
                using (MemoryStream stream = new MemoryStream())
                {
                    new TextRange(Document.ContentStart, Document.ContentEnd).Save(stream, DataFormats.Rtf);
                    return Encoding.UTF8.GetString(stream.ToArray());
                }
            }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    Document = new FlowDocument();
                    return;
                }

                using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(value)))
                {
                    TextRange range = new TextRange(Document.ContentStart, Document.ContentEnd);
                    range.Load(stream, DataFormats.Rtf);
                }
            }
        }

        /// <summary>当前选区文本。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedText
        {
            get { return Selection.Text; }
            set { Selection.Text = value ?? string.Empty; }
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);

            if (IsTextSelectionEnabled || IsReadOnly)
            {
                return;
            }

            // 自己把光标落到点击处并收拢选区，再吃掉事件，默认的拖拽选择就不会启动
            TextPointer caret = GetPositionFromPoint(e.GetPosition(this), false);
            if (caret != null)
            {
                Selection.Select(caret, caret);
                CaretPosition = caret;
                Focus();
            }

            e.Handled = true;
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (!IsTextSelectionEnabled && !IsReadOnly)
            {
                bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
                bool control = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

                if (control && e.Key == Key.A)
                {
                    e.Handled = true;
                    return;
                }

                if (shift && (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Home || e.Key == Key.End))
                {
                    e.Handled = true;
                    return;
                }
            }

            base.OnPreviewKeyDown(e);
        }

        private static void OnIsTextSelectionEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRichTextBox box = (FluentRichTextBox)d;
            if (box.IsTextSelectionEnabled)
            {
                return;
            }

            // 关掉开关时收起已有选区，否则屏幕上仍留着一块高亮，语义上自相矛盾
            if (!box.IsReadOnly && box.Selection != null && !box.Selection.IsEmpty)
            {
                TextPointer caret = box.Selection.Start;
                box.Selection.Select(caret, caret);
            }
        }

        /// <summary>
        /// 蓝本的 <c>Select(start, length)</c>：下标口径与 <see cref="Text"/> 一致（段落分隔算一个换行字符），越界时不改选区。
        /// WPF 的 <see cref="RichTextBox"/> 只给了 <c>SelectAll</c> / <c>AppendText</c>，按偏移选区需要自己映射，故在此补齐。
        /// </summary>
        public void Select(int start, int length)
        {
            if (start < 0)
            {
                throw new ArgumentOutOfRangeException("start");
            }

            if (length < 0)
            {
                throw new ArgumentOutOfRangeException("length");
            }

            TextPointer from = PositionAtTextOffset(start);
            TextPointer to = PositionAtTextOffset(start + length);
            if (from == null || to == null)
            {
                return;
            }

            // 不能再补一句 CaretPosition = to：WPF 里挪光标会把选区收成零宽，选区就白设了
            Selection.Select(from, to);
        }

        /// <summary>清空全部内容，对齐蓝本的 <c>Clear()</c>（WPF 的 <see cref="RichTextBox"/> 没有这个方法）。</summary>
        public void Clear()
        {
            new TextRange(Document.ContentStart, Document.ContentEnd).Text = string.Empty;
        }

        /// <summary>
        /// 选区起点在 <see cref="Text"/> 里的下标（无选区时即插入点），对应蓝本的 <c>SelectionStart</c>；
        /// 赋值等价于以当前 <see cref="SelectionLength"/> 调 <see cref="Select"/>。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectionStart
        {
            get { return TextOffsetOf(Selection.Start); }
            set { Select(value, SelectionLength); }
        }

        /// <summary>选区长度（按 <see cref="Text"/> 的字符数，段落分隔算一个字符），对应蓝本的 <c>SelectionLength</c>。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectionLength
        {
            get
            {
                if (Selection.IsEmpty)
                {
                    return 0;
                }

                return TextOffsetOf(Selection.End) - TextOffsetOf(Selection.Start);
            }
            set { Select(SelectionStart, value); }
        }

        /// <summary>选区内容的 RTF，对应蓝本的 <c>SelectedRtf</c>；赋值即把 RTF 换进选区（保留其余内容）。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedRtf
        {
            get
            {
                if (Selection.IsEmpty)
                {
                    return string.Empty;
                }

                using (MemoryStream stream = new MemoryStream())
                {
                    Selection.Save(stream, DataFormats.Rtf);
                    return Encoding.UTF8.GetString(stream.ToArray());
                }
            }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    return;
                }

                using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(value)))
                {
                    Selection.Load(stream, DataFormats.Rtf);
                }
            }
        }

        /// <summary>把文档位置换算回 <see cref="Text"/> 的字符下标，口径与 <see cref="PositionAtTextOffset"/> 互为逆运算。</summary>
        private int TextOffsetOf(TextPointer position)
        {
            if (position == null)
            {
                return 0;
            }

            int index = 0;
            for (TextPointer p = Document.ContentStart; p != null; p = p.GetNextInsertionPosition(LogicalDirection.Forward))
            {
                if (p.CompareTo(position) >= 0)
                {
                    return index;
                }

                TextPointer next = p.GetNextInsertionPosition(LogicalDirection.Forward);
                if (next == null)
                {
                    break;
                }

                index += new TextRange(p, next).Text.Replace("\r\n", "\n").Length;
            }

            return index;
        }

        /// <summary>把对外纯文本的下标换算成文档插入点：插入点之间的文字逐个累加，<c>\r\n</c> 按一个字符计。</summary>
        private TextPointer PositionAtTextOffset(int offset)
        {
            int index = 0;
            for (TextPointer p = Document.ContentStart; p != null; p = p.GetNextInsertionPosition(LogicalDirection.Forward))
            {
                if (index >= offset)
                {
                    return p;
                }

                TextPointer next = p.GetNextInsertionPosition(LogicalDirection.Forward);
                if (next == null)
                {
                    break;
                }

                index += new TextRange(p, next).Text.Replace("\r\n", "\n").Length;
            }

            return offset <= index ? Document.ContentEnd : null;
        }

        private string GetPlainText()
        {
            string text = new TextRange(Document.ContentStart, Document.ContentEnd).Text;

            // FlowDocument 末尾总带一个段落结束符，纯文本语义里不该出现
            if (text.EndsWith("\r\n", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 2);
            }

            // 段落分隔在 TextRange 里是 \r\n，对外统一成 \n，赋值再读回才不会变样
            return text.Replace("\r\n", "\n");
        }
    }
}
