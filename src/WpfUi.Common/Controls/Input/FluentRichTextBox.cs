using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 富文本框：原生 <see cref="RichTextBox"/> 引擎换上 Fluent 圆角外壳，
    /// 聚焦时同样显示 2px 强调色下划线；额外提供纯文本 / RTF 读写、「禁止框选」开关
    /// 与 <see cref="DetectUrls"/> 链接识别（识别出的链接可点，点击即触发 <see cref="LinkClicked"/>）。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 富文本框，支持纯文本与 RTF 读写；多行编辑，占位文字在内容为空时显示。")]
    public class FluentRichTextBox : RichTextBox
    {
        /// <summary>贴在自动识别出的链接上，用来把「本库生成的链接」和宿主自己写的 <see cref="Hyperlink"/> 区分开。</summary>
        private static readonly object AutoLinkTag = new object();

        /// <summary>
        /// 链接体的字符集：空白与中日韩文字都算边界。中文句子里 URL 后面紧跟汉字是常态，
        /// 只按空白切会把整句吞进链接。
        /// </summary>
        private const string UrlChar = "[^\\s\\u2000-\\u206F\\u3000-\\u303F\\u3040-\\u30FF\\u3400-\\u4DBF\\u4E00-\\u9FFF\\uF900-\\uFAFF\\uFF00-\\uFFEF]";

        /// <summary>蓝本 <c>DetectUrls</c> 的识别口径：协议头、<c>www.</c> 主机名、<c>mailto:</c>。</summary>
        private static readonly Regex UrlPattern = new Regex(
            "(?:https?|ftp)://" + UrlChar + "+|(?<![\\w.\\-/])www\\." + UrlChar + "+|mailto:" + UrlChar + "+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>识别结果尾部要摘掉的标点，中英文分隔符都算在内（摘完才回填链接文本，纯文本本身不动）。</summary>
        private const string TrailingPunctuation = ".,;:!?)]}>\"'»』」），。、；：！？】》";

        private bool _syncingLinks;

        static FluentRichTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentRichTextBox), new FrameworkPropertyMetadata(typeof(FluentRichTextBox)));
        }

        public FluentRichTextBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Loaded += delegate
            {
                ApplicationThemeManager.ThemeChanged += OnThemeChanged;
                SyncLinks();
            };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
            TextChanged += delegate
            {
                SetValue(HasTextPropertyKey, GetPlainText().Length > 0);
                SyncLinks();
            };
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            RefreshLinkBrushes();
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

        /// <summary>
        /// 是否自动识别正文里的链接。开启后，<c>http/https/ftp://</c> 协议头、<c>www.</c> 主机名与
        /// <c>mailto:</c> 开头的片段会被包成 <see cref="Hyperlink"/>（下划线 + 强调色 + 手型光标），
        /// 点上去触发 <see cref="LinkClicked"/>；本库不代开浏览器，交给宿主决定。
        /// 空白与中日韩文字都算链接边界，句末的 <c>.,;:!?)]}</c> 一类标点会摘回正文；
        /// 关掉开关只停止后续识别，已经生成的链接留在文档里——蓝本转发的 WinForms
        /// <c>RichTextBox.DetectUrls</c> 同样是「已识别的不回收」。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("自动识别 http/https/ftp、www. 与 mailto: 链接，点击触发 LinkClicked。")]
        public static readonly DependencyProperty DetectUrlsProperty = DependencyProperty.Register(
            "DetectUrls",
            typeof(bool),
            typeof(FluentRichTextBox),
            new PropertyMetadata(false, OnDetectUrlsChanged));

        public bool DetectUrls
        {
            get { return (bool)GetValue(DetectUrlsProperty); }
            set { SetValue(DetectUrlsProperty, value); }
        }

        /// <summary>
        /// 点中 <see cref="DetectUrls"/> 识别出的链接时触发，对应蓝本转发的 WinForms <c>LinkClicked</c>。
        /// 命中判定由本控件在按下事件的隧道阶段自己做（WPF 的 <see cref="Hyperlink"/> 只在只读文档里响应鼠标，
        /// 内部 TextBoxView 又会把冒泡阶段的按下事件吃掉），所以可编辑与只读两种状态下都能收到；
        /// 事件不吃掉鼠标消息，光标照常落到点处。宿主自己写进文档的 <see cref="Hyperlink"/> 不走这里。
        /// </summary>
        [Category("Fluent UI")]
        [Description("点中自动识别出的链接时触发。")]
        public event EventHandler<LinkClickedEventArgs> LinkClicked;

        /// <summary>触发 <see cref="LinkClicked"/>；派生类可改写以先做过滤。</summary>
        protected virtual void OnLinkClicked(LinkClickedEventArgs e)
        {
            EventHandler<LinkClickedEventArgs> handler = LinkClicked;
            if (handler != null)
            {
                handler(this, e);
            }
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

        /// <summary>
        /// 当前选区文本。赋值后选区收成零宽、光标停在新插入内容之后，对齐蓝本
        /// WinForms <c>RichTextBox.SelectedText</c>；WPF 原生会把插入的内容留在选区里。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedText
        {
            get { return Selection.Text; }
            set
            {
                Selection.Text = value ?? string.Empty;
                TextPointer end = Selection.End;
                Selection.Select(end, end);
            }
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);

            if (DetectUrls)
            {
                // 链接判定必须走在隧道阶段：内部 TextBoxView 会把 Bubbling 的按下事件吃掉，OnMouseLeftButtonDown 根本轮不到
                string url = LinkTextAt(GetPositionFromPoint(e.GetPosition(this), false));
                if (url != null)
                {
                    OnLinkClicked(new LinkClickedEventArgs(url));
                }
            }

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

        /// <summary>鼠标停在链接上时给手型光标；<see cref="Hyperlink"/> 自带的 Cursor 在可编辑文档里不生效。</summary>
        protected override void OnQueryCursor(QueryCursorEventArgs e)
        {
            base.OnQueryCursor(e);

            if (!DetectUrls)
            {
                return;
            }

            string url = LinkTextAt(GetPositionFromPoint(e.GetPosition(this), false));
            if (url != null)
            {
                e.Cursor = Cursors.Hand;
                e.Handled = true;
            }
        }

        /// <summary>
        /// 取该位置所在段落里正好罩住这个位置的链接片段，不在链接上返回 <c>null</c>。
        /// 按段落而不是按可视行取，折行的链接照样点得中。
        /// </summary>
        private string LinkTextAt(TextPointer position)
        {
            if (position == null)
            {
                return null;
            }

            Block block = position.Paragraph;
            if (block == null)
            {
                return null;
            }

            string text = new TextRange(block.ContentStart, block.ContentEnd).Text;
            int at = new TextRange(block.ContentStart, position).Text.Length;
            foreach (Match match in UrlPattern.Matches(text))
            {
                string url = TrimTrailing(match.Value);
                if (url.Length > 0 && at >= match.Index && at <= match.Index + url.Length)
                {
                    return url;
                }
            }

            return null;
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

        private static void OnDetectUrlsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentRichTextBox)d).SyncLinks();
        }

        /// <summary>
        /// 把文档里新出现的链接片段包成 <see cref="Hyperlink"/>。做法是按段落把「纯文本 inline +
        /// 本库已生成的链接」摊成一段连续文本重新切分：切出来的片段能整段对上原有对象就沿用对象，
        /// 对不上才改写文档，所以接着往链接里打字并不会重建它，只有链接边界真变了才动。
        /// 动过之后要按「原来落在哪个片段的第几个字符」把选区和光标一起复位——只按纯文本下标复位不够：
        /// 同一个下标在元素边界上有内外两个插入点，落到外侧下一个字符就不并进链接；而 WPF 的输入管线
        /// 是按选区落字的，光复位 <c>CaretPosition</c> 会让字符丢回旧位置。
        /// </summary>
        private void SyncLinks()
        {
            if (!DetectUrls || _syncingLinks)
            {
                return;
            }

            _syncingLinks = true;
            try
            {
                List<InlinePlan> plans = null;
                foreach (Block block in Document.Blocks)
                {
                    PlanBlock(block, ref plans);
                }

                if (plans == null)
                {
                    return;
                }

                TextPointer caret = CaretPosition;
                TextPointer selStart = Selection.Start;
                TextPointer selEnd = Selection.End;
                bool selEmpty = Selection.IsEmpty;
                Anchor caretAnchor = FindAnchor(plans, caret);
                Anchor startAnchor = FindAnchor(plans, selStart);
                Anchor endAnchor = FindAnchor(plans, selEnd);
                int caretPlain = TextOffsetOf(caret);
                int startPlain = TextOffsetOf(selStart);
                int endPlain = TextOffsetOf(selEnd);

                for (int i = 0; i < plans.Count; i++)
                {
                    plans[i].Apply();
                }

                TextPointer at = Restore(caretAnchor, plans, caretPlain);
                if (at == null)
                {
                    return;
                }

                // 只复位 CaretPosition 不够：WPF 的输入管线按选区落字，选区不动就会把字符丢回旧位置
                if (selEmpty)
                {
                    Selection.Select(at, at);
                }
                else
                {
                    TextPointer from = Restore(startAnchor, plans, startPlain);
                    TextPointer to = Restore(endAnchor, plans, endPlain);
                    if (from != null && to != null)
                    {
                        Selection.Select(from, to);
                    }
                }

                CaretPosition = at;
            }
            finally
            {
                _syncingLinks = false;
            }
        }

        private static Anchor FindAnchor(List<InlinePlan> plans, TextPointer pointer)
        {
            if (pointer == null)
            {
                return new Anchor(-1, 0);
            }

            for (int i = 0; i < plans.Count; i++)
            {
                int local = plans[i].LocalOffsetOf(pointer);
                if (local >= 0)
                {
                    return new Anchor(i, local);
                }
            }

            return new Anchor(-1, 0);
        }

        private TextPointer Restore(Anchor anchor, List<InlinePlan> plans, int plainOffset)
        {
            TextPointer got = anchor.PlanIndex < 0 ? null : plans[anchor.PlanIndex].PositionAt(anchor.LocalOffset);
            return got ?? PositionAtTextOffset(plainOffset);
        }

        private void PlanBlock(Block block, ref List<InlinePlan> plans)
        {
            Paragraph paragraph = block as Paragraph;
            if (paragraph != null)
            {
                AddPlan(paragraph.Inlines, ref plans);
                return;
            }

            List list = block as List;
            if (list != null)
            {
                foreach (ListItem item in list.ListItems)
                {
                    foreach (Block child in item.Blocks)
                    {
                        PlanBlock(child, ref plans);
                    }
                }
            }
        }

        /// <summary>为一个 <see cref="InlineCollection"/> 生成重排方案；现状已经正确就不建方案。</summary>
        private void AddPlan(InlineCollection inlines, ref List<InlinePlan> plans)
        {
            List<Inline> source = new List<Inline>();
            foreach (Inline inline in inlines)
            {
                Span nested = inline as Span;
                if (nested != null && !(nested is Hyperlink))
                {
                    // 加粗 / 斜体一类的容器单独成案，父级只当它是不可切分的整体
                    AddPlan(nested.Inlines, ref plans);
                }

                source.Add(inline);
            }

            List<Inline> rebuilt = new List<Inline>();
            int at = 0;
            while (at < source.Count)
            {
                if (!IsPlainText(source[at]))
                {
                    rebuilt.Add(source[at]);
                    at++;
                    continue;
                }

                int end = at;
                StringBuilder text = new StringBuilder();
                while (end < source.Count && IsPlainText(source[end]))
                {
                    text.Append(InlineText(source[end]));
                    end++;
                }

                // 组里每个源元素占的字符区间：切出来的片段能整段对上就沿用原对象，别白改一遍文档
                int[] begs = new int[end - at];
                int[] ends = new int[end - at];
                int acc = 0;
                for (int i = at; i < end; i++)
                {
                    begs[i - at] = acc;
                    acc += InlineText(source[i]).Length;
                    ends[i - at] = acc;
                }

                AppendSegments(text.ToString(), source, at, begs, ends, rebuilt);
                at = end;
            }

            if (SameInlines(source, rebuilt))
            {
                return;
            }

            if (plans == null)
            {
                plans = new List<InlinePlan>();
            }

            plans.Add(new InlinePlan(inlines, source, rebuilt));
        }

        /// <summary>把一段连续纯文本按链接切成 Run / Hyperlink 追加到结果里。</summary>
        private void AppendSegments(string text, List<Inline> source, int start, int[] begs, int[] ends, List<Inline> rebuilt)
        {
            MatchCollection matches = UrlPattern.Matches(text);
            if (matches.Count == 0)
            {
                rebuilt.Add(RangeRun(source, start, begs, ends, 0, text.Length, text));
                return;
            }

            int cursor = 0;
            foreach (Match match in matches)
            {
                string url = TrimTrailing(match.Value);
                if (url.Length == 0)
                {
                    cursor = match.Index + match.Value.Length;
                    continue;
                }

                if (match.Index > cursor)
                {
                    rebuilt.Add(RangeRun(source, start, begs, ends, cursor, match.Index, text));
                }

                Inline link = RangeLink(source, start, begs, ends, match.Index, match.Index + url.Length, url);
                rebuilt.Add(link ?? CreateLink(url));
                cursor = match.Index + url.Length;
            }

            if (cursor < text.Length)
            {
                rebuilt.Add(RangeRun(source, start, begs, ends, cursor, text.Length, text));
            }
        }

        /// <summary>区间正好罩住某个源 <see cref="Run"/> 就沿用对象：内容没变的键位不该引发文档改写。</summary>
        private static Inline RangeRun(List<Inline> source, int start, int[] begs, int[] ends, int from, int to, string text)
        {
            for (int k = 0; k < begs.Length; k++)
            {
                if (begs[k] > from)
                {
                    break;
                }

                if (begs[k] != from || ends[k] != to)
                {
                    continue;
                }

                Run run = source[start + k] as Run;
                if (run != null && string.Equals(run.Text, text.Substring(from, to - from), StringComparison.Ordinal))
                {
                    return run;
                }
            }

            return new Run(text.Substring(from, to - from));
        }

        /// <summary>
        /// 区间正好罩住一个已有的自动链接就沿用对象。链接里的字被接着打时，它的文本已经跟着长了，
        /// 复用即是不改动文档——重建反而会把光标和输入合成器的位置搅乱。
        /// </summary>
        private static Inline RangeLink(List<Inline> source, int start, int[] begs, int[] ends, int from, int to, string url)
        {
            for (int k = 0; k < begs.Length; k++)
            {
                if (begs[k] > from)
                {
                    break;
                }

                if (begs[k] != from || ends[k] != to)
                {
                    continue;
                }

                Hyperlink link = source[start + k] as Hyperlink;
                if (link != null && ReferenceEquals(link.Tag, AutoLinkTag)
                    && string.Equals(InlineText(link), url, StringComparison.Ordinal))
                {
                    return link;
                }
            }

            return null;
        }

        private Hyperlink CreateLink(string url)
        {
            Hyperlink link = new Hyperlink(new Run(url));
            link.Tag = AutoLinkTag;
            link.Cursor = Cursors.Hand;
            link.TextDecorations = TextDecorations.Underline;

            Uri target;
            if (Uri.TryCreate(url, UriKind.Absolute, out target) || Uri.TryCreate("http://" + url, UriKind.Absolute, out target))
            {
                link.NavigateUri = target;
            }

            link.RequestNavigate += OnAutoLinkRequestNavigate;
            link.Foreground = ApplicationThemeManager.Palette.SystemAccentColorPrimaryBrush;
            return link;
        }

        private void OnAutoLinkRequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            // 只读文档里 WPF 会自己导航；蓝本只抛事件，浏览器交给宿主
            e.Handled = true;
        }

        /// <summary>换主题后把已生成的链接重新染色；只改属性，不动文档结构。</summary>
        private void RefreshLinkBrushes()
        {
            if (!DetectUrls)
            {
                return;
            }

            Brush brush = ApplicationThemeManager.Palette.SystemAccentColorPrimaryBrush;
            foreach (Block block in Document.Blocks)
            {
                RefreshBlockBrushes(block, brush);
            }
        }

        private void RefreshBlockBrushes(Block block, Brush brush)
        {
            Paragraph paragraph = block as Paragraph;
            if (paragraph != null)
            {
                RefreshInlineBrushes(paragraph.Inlines, brush);
                return;
            }

            List list = block as List;
            if (list != null)
            {
                foreach (ListItem item in list.ListItems)
                {
                    foreach (Block child in item.Blocks)
                    {
                        RefreshBlockBrushes(child, brush);
                    }
                }
            }
        }

        private void RefreshInlineBrushes(InlineCollection inlines, Brush brush)
        {
            foreach (Inline inline in inlines)
            {
                Hyperlink link = inline as Hyperlink;
                if (link != null)
                {
                    if (ReferenceEquals(link.Tag, AutoLinkTag))
                    {
                        link.Foreground = brush;
                    }

                    continue;
                }

                Span span = inline as Span;
                if (span != null)
                {
                    RefreshInlineBrushes(span.Inlines, brush);
                }
            }
        }

        private static bool IsPlainText(Inline inline)
        {
            if (inline is Run)
            {
                return true;
            }

            Hyperlink link = inline as Hyperlink;
            return link != null && ReferenceEquals(link.Tag, AutoLinkTag);
        }

        private static string InlineText(Inline inline)
        {
            Run run = inline as Run;
            if (run != null)
            {
                return run.Text;
            }

            return new TextRange(inline.ContentStart, inline.ContentEnd).Text;
        }

        private static string TrimTrailing(string value)
        {
            int length = value.Length;
            while (length > 0 && TrailingPunctuation.IndexOf(value[length - 1]) >= 0)
            {
                length--;
            }

            return value.Substring(0, length);
        }

        private static bool SameInlines(List<Inline> left, List<Inline> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            for (int i = 0; i < left.Count; i++)
            {
                if (!ReferenceEquals(left[i], right[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>重排前端点的位置：落在第几个方案里的第几个字符，-1 表示不在这批集合内。</summary>
        private sealed class Anchor
        {
            public Anchor(int planIndex, int localOffset)
            {
                PlanIndex = planIndex;
                LocalOffset = localOffset;
            }

            public readonly int PlanIndex;
            public readonly int LocalOffset;
        }

        /// <summary>一处 <see cref="InlineCollection"/> 的重排方案：先算好新的 inline 序列，确认要改才落盘。</summary>
        private sealed class InlinePlan
        {
            private readonly InlineCollection _owner;
            private readonly List<Inline> _source;
            private readonly List<Inline> _pieces;

            public InlinePlan(InlineCollection owner, List<Inline> source, List<Inline> pieces)
            {
                _owner = owner;
                _source = source;
                _pieces = pieces;
            }

            /// <summary>光标落在本处集合里时，返回它在摊平文本中的下标；否则返回 -1。</summary>
            public int LocalOffsetOf(TextPointer caret)
            {
                int acc = 0;
                for (int i = 0; i < _source.Count; i++)
                {
                    DependencyObject node = caret.Parent;
                    while (node != null && !ReferenceEquals(node, _source[i]))
                    {
                        node = LogicalTreeHelper.GetParent(node);
                    }

                    if (node != null)
                    {
                        Inline owner = (Inline)node;
                        return acc + new TextRange(owner.ContentStart, caret).Text.Length;
                    }

                    acc += InlineText(_source[i]).Length;
                }

                return -1;
            }

            /// <summary>重排后按组内下标取插入点，保证落点在片段内部而不是元素外面。</summary>
            public TextPointer PositionAt(int offset)
            {
                int acc = 0;
                for (int i = 0; i < _pieces.Count; i++)
                {
                    int length = InlineText(_pieces[i]).Length;
                    if (offset <= acc + length)
                    {
                        return PositionInInline(_pieces[i], offset - acc);
                    }

                    acc += length;
                }

                return null;
            }

            private static TextPointer PositionInInline(Inline piece, int chars)
            {
                TextPointer at = piece.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                if (at == null)
                {
                    return piece.ContentStart;
                }

                for (int i = 0; i < chars; i++)
                {
                    TextPointer next = at.GetNextInsertionPosition(LogicalDirection.Forward);
                    if (next == null || next.CompareTo(piece.ContentEnd) > 0)
                    {
                        break;
                    }

                    at = next;
                }

                return at;
            }

            public void Apply()
            {
                _owner.Clear();
                for (int i = 0; i < _pieces.Count; i++)
                {
                    _owner.Add(_pieces[i]);
                }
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
        /// 赋值保留当前 <see cref="SelectionLength"/>，但超出文末的部分按蓝本截断，不会整条不起作用。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectionStart
        {
            get { return TextOffsetOf(Selection.Start); }
            set { Select(value, ClampLength(value, SelectionLength)); }
        }

        /// <summary>
        /// 选区长度（按 <see cref="Text"/> 的字符数，段落分隔算一个字符），对应蓝本的 <c>SelectionLength</c>；
        /// 赋值同样按文末截断。
        /// </summary>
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
            set
            {
                int start = SelectionStart;
                Select(start, ClampLength(start, value));
            }
        }

        /// <summary>
        /// 蓝本的选区属性是「能取多长取多长」，不是「越界就不动」：先写 <c>SelectedText</c> 再写
        /// <c>SelectionStart</c> 时，上一句留下的长度必须被夹住，否则整条赋值会被 <see cref="Select"/> 挡掉。
        /// </summary>
        private int ClampLength(int start, int length)
        {
            int remaining = Text.Length - start;
            if (remaining < 0)
            {
                return 0;
            }

            return length > remaining ? remaining : length;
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

    /// <summary>
    /// <see cref="FluentRichTextBox.LinkClicked"/> 的参数，与蓝本转发的 WinForms
    /// <c>LinkClickedEventArgs</c> 同名同字段（那边的类型绑在 WinForms 上，这里只留文本）。
    /// </summary>
    public sealed class LinkClickedEventArgs : EventArgs
    {
        public LinkClickedEventArgs(string linkText)
        {
            LinkText = linkText ?? string.Empty;
        }

        /// <summary>被点中的链接原文；<c>www.</c> 开头的条目不补协议头。</summary>
        public string LinkText { get; private set; }
    }
}
