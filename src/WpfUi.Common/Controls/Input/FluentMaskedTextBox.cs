using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Media;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>掩码位的输入拒绝原因。</summary>
    public enum MaskRejection
    {
        /// <summary>没有被拒绝。</summary>
        Success,

        /// <summary>字符与掩码位要求的类别不符。</summary>
        InvalidCharacter,

        /// <summary>没有可填写的空位了。</summary>
        EndOfStringReached,

        /// <summary> surrogate 起始字符这类无法单独成字的输入。 </summary>
        DeadCharacter
    }

    /// <summary><see cref="FluentMaskedTextBox.MaskedText"/> 的呈现方式。</summary>
    public enum MaskFormat
    {
        /// <summary>不含提示字符，含字面量。</summary>
        ExcludePrompt,

        /// <summary>含提示字符，含字面量。</summary>
        IncludePrompt,

        /// <summary>不含提示字符，不含字面量。</summary>
        ExcludePromptAndLiterals,

        /// <summary>含提示字符，不含字面量。</summary>
        IncludePromptAndLiterals
    }

    /// <summary>
    /// 蓝本的 <c>MaskedTextBox.InsertKeyMode</c>：新字符是顶掉原位还是把后面的内容后移。
    /// 蓝本另有 <c>System</c> 与 <c>Default</c> 两个值，含义都是「按控件默认（插入）」，
    /// WPF 没有宿主按键状态可跟随，故只留 <see cref="Default"/>（等同 <see cref="Insert"/>）、
    /// <see cref="Insert"/>、<see cref="Overwrite"/>。
    /// </summary>
    public enum MaskInsertKeyMode
    {
        /// <summary>与 <see cref="Insert"/> 等价，蓝本里给宿主按键状态用的占位值。</summary>
        Default,

        /// <summary>插入：新字符占住当前位，后面的内容整体后移一格，末位被挤掉。</summary>
        Insert,

        /// <summary>改写：新字符顶掉当前位的字符，后面不动。</summary>
        Overwrite
    }

    /// <summary>
    /// Fluent 输入掩码文本框。WPF 并没有 WinForms 那样的原生 MaskedTextBox，
    /// 掩码由本控件自己实现：按掩码位逐个校验、字面量自动占位、退格跳过字面量。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 支持的掩码字符（与蓝本转发的原生 <c>MaskedTextBox</c> 对齐）：<c>0</c> 必填数字、<c>9</c> 可选数字、
    /// <c>#</c> 可选数字且允许正负号、<c>L</c> 必填字母、<c>?</c> 可选字母、<c>A</c> 必填字母或数字、
    /// <c>a</c> 可选字母或数字、<c>&amp;</c> 必填任意非空白、<c>C</c> 可选任意字符；
    /// <c>&lt;</c> / <c>&gt;</c> 把其后的位（含字面量）转成小写 / 大写，<c>\</c> 与 <c>|</c> 转义下一个字符，
    /// <c>{n}</c> 把前一位重复 n 次（如 <c>"0{4}"</c> 等价于 <c>"0000"</c>），其余字符按字面量显示。
    /// </para>
    /// <para>
    /// 行为开关与蓝本同名同默认值：<see cref="SkipLiterals"/>、<see cref="InsertKeyMode"/>、
    /// <see cref="ResetOnPrompt"/>、<see cref="ResetOnSpace"/>、<see cref="AllowPromptAsInput"/>、
    /// <see cref="RejectInputOnFirstFailure"/>、<see cref="CutCopyMaskFormat"/>、
    /// <see cref="ValidatingType"/> 与 <see cref="Culture"/>（后者驱动 <see cref="TypeValidationCompleted"/>）。
    /// </para>
    /// <para>
    /// 两处刻意与蓝本不同：蓝本的 <c>Text</c> 会随 <c>TextMaskFormat</c> 变长短，本控件的 <c>Text</c>
    /// 始终是「提示字符 + 字面量」的定宽显示形态（光标才谈得上与掩码位一一对应），按格式取业务值请读
    /// <see cref="MaskedText"/>；蓝本的 <c>PasswordChar</c> / <c>UseSystemPasswordChar</c> 由原生文本框的回显能力提供，
    /// WPF 文本框没有这个能力，需要掩码回显请用 <see cref="FluentPasswordBox"/>。
    /// </para>
    /// </remarks>
    [ToolboxItem(true)]
    [Description("Fluent 输入掩码文本框；Mask 定义逐位校验规则，字面量自动显示。")]
    public class FluentMaskedTextBox : FluentTextBox
    {
        static FluentMaskedTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentMaskedTextBox), new FrameworkPropertyMetadata(typeof(FluentMaskedTextBox)));
        }

        public FluentMaskedTextBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            BuildBuffer();
            DataObject.AddCopyingHandler(this, OnCopying);
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Cut, OnCutExecuted, OnCutCanExecute));
        }

        /// <summary>掩码定义；null 规范化为空字符串。</summary>
        [Category("Fluent UI")]
        [Description("输入掩码，例如 \"000-0000\"、\"(000) 000-0000\"、\">LLLL \\9\"。")]
        public static readonly DependencyProperty MaskProperty = DependencyProperty.Register(
            "Mask",
            typeof(string),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(string.Empty, OnMaskChanged));

        public string Mask
        {
            get { return (string)GetValue(MaskProperty); }
            set { SetValue(MaskProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("未填写位置的提示字符。")]
        public static readonly DependencyProperty PromptCharProperty = DependencyProperty.Register(
            "PromptChar",
            typeof(char),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata('_', OnPromptCharChanged), IsValidPromptChar);

        public char PromptChar
        {
            get { return (char)GetValue(PromptCharProperty); }
            set { SetValue(PromptCharProperty, value); }
        }

        /// <summary>蓝本沿用原生 <c>PromptChar</c> 的约束：字母、数字、正负号与空白都不能当提示字符。</summary>
        private static bool IsValidPromptChar(object value)
        {
            char c = (char)value;
            return !char.IsLetterOrDigit(c) && c != '-' && c != '+' && !char.IsWhiteSpace(c);
        }

        [Category("Fluent UI")]
        [Description("拒绝非法输入时是否响铃。")]
        public static readonly DependencyProperty BeepOnErrorProperty = DependencyProperty.Register(
            "BeepOnError",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(false));

        public bool BeepOnError
        {
            get { return (bool)GetValue(BeepOnErrorProperty); }
            set { SetValue(BeepOnErrorProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("MaskedText 与 ValidateText 的取值口径（Text 始终是定宽掩码形态）。")]
        public static readonly DependencyProperty TextMaskFormatProperty = DependencyProperty.Register(
            "TextMaskFormat",
            typeof(MaskFormat),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(MaskFormat.ExcludePrompt));

        public MaskFormat TextMaskFormat
        {
            get { return (MaskFormat)GetValue(TextMaskFormatProperty); }
            set { SetValue(TextMaskFormatProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("只接受 ASCII 字符。")]
        public static readonly DependencyProperty AsciiOnlyProperty = DependencyProperty.Register(
            "AsciiOnly",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(false));

        public bool AsciiOnly
        {
            get { return (bool)GetValue(AsciiOnlyProperty); }
            set { SetValue(AsciiOnlyProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("输入时是否自动跳过字面量；关掉后字面量也要照着敲，敲错即拒绝。")]
        public static readonly DependencyProperty SkipLiteralsProperty = DependencyProperty.Register(
            "SkipLiterals",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(true));

        public bool SkipLiterals
        {
            get { return (bool)GetValue(SkipLiteralsProperty); }
            set { SetValue(SkipLiteralsProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("新字符是插入（后移一格）还是改写（顶掉原位）。")]
        public static readonly DependencyProperty InsertKeyModeProperty = DependencyProperty.Register(
            "InsertKeyMode",
            typeof(MaskInsertKeyMode),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(MaskInsertKeyMode.Insert));

        public MaskInsertKeyMode InsertKeyMode
        {
            get { return (MaskInsertKeyMode)GetValue(InsertKeyModeProperty); }
            set { SetValue(InsertKeyModeProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("敲入提示字符时是否清空该掩码位。")]
        public static readonly DependencyProperty ResetOnPromptProperty = DependencyProperty.Register(
            "ResetOnPrompt",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(true));

        public bool ResetOnPrompt
        {
            get { return (bool)GetValue(ResetOnPromptProperty); }
            set { SetValue(ResetOnPromptProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("该位不接受空格时，敲空格是否等价于清空该位。")]
        public static readonly DependencyProperty ResetOnSpaceProperty = DependencyProperty.Register(
            "ResetOnSpace",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(false));

        public bool ResetOnSpace
        {
            get { return (bool)GetValue(ResetOnSpaceProperty); }
            set { SetValue(ResetOnSpaceProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("提示字符能否作为输入被接受；关掉后敲提示字符直接按非法拒绝。")]
        public static readonly DependencyProperty AllowPromptAsInputProperty = DependencyProperty.Register(
            "AllowPromptAsInput",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(true));

        public bool AllowPromptAsInput
        {
            get { return (bool)GetValue(AllowPromptAsInputProperty); }
            set { SetValue(AllowPromptAsInputProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("一次输入多个字符时，遇到第一个非法字符就整串作废（true），还是跳过非法字符继续消费后面的字符（false）。")]
        public static readonly DependencyProperty RejectInputOnFirstFailureProperty = DependencyProperty.Register(
            "RejectInputOnFirstFailure",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(true));

        public bool RejectInputOnFirstFailure
        {
            get { return (bool)GetValue(RejectInputOnFirstFailureProperty); }
            set { SetValue(RejectInputOnFirstFailureProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("复制 / 剪切写入剪贴板时的口径，蓝本同款默认「不含提示字符也不含字面量」。")]
        public static readonly DependencyProperty CutCopyMaskFormatProperty = DependencyProperty.Register(
            "CutCopyMaskFormat",
            typeof(MaskFormat),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(MaskFormat.ExcludePromptAndLiterals));

        public MaskFormat CutCopyMaskFormat
        {
            get { return (MaskFormat)GetValue(CutCopyMaskFormatProperty); }
            set { SetValue(CutCopyMaskFormatProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("离开输入或填完掩码后要校验成的类型；为空不做类型校验。")]
        public static readonly DependencyProperty ValidatingTypeProperty = DependencyProperty.Register(
            "ValidatingType",
            typeof(Type),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(null));

        public Type ValidatingType
        {
            get { return (Type)GetValue(ValidatingTypeProperty); }
            set { SetValue(ValidatingTypeProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("类型校验使用的区域设置，影响小数点、千分位与日期格式；为空用当前区域。")]
        public static readonly DependencyProperty CultureProperty = DependencyProperty.Register(
            "Culture",
            typeof(CultureInfo),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(null));

        public CultureInfo Culture
        {
            get { return (CultureInfo)GetValue(CultureProperty); }
            set { SetValue(CultureProperty, value); }
        }

        /// <summary>所有必填位是否已填写完成。</summary>
        public bool MaskCompleted
        {
            get
            {
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (_slots[i].IsEdit && _slots[i].IsRequired && !_filled[i])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>必填位与可选位是否全部填写。</summary>
        public bool MaskFull
        {
            get
            {
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (_slots[i].IsEdit && !_filled[i])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>输入被某一位拒绝时触发。</summary>
        public event EventHandler<MaskInputRejectedEventArgs> MaskInputRejected;

        /// <summary><see cref="Mask"/> 变更后触发，对应蓝本的同名事件。</summary>
        public event EventHandler MaskChanged;

        /// <summary>设了 <see cref="ValidatingType"/> 时，掩码填齐或焦点离开后触发。</summary>
        public event EventHandler<TypeValidationEventArgs> TypeValidationCompleted;

        /// <summary>按当前 <see cref="TextMaskFormat"/> 取掩码内容；<see cref="System.Windows.Controls.TextBox.Text"/> 始终是定宽显示形态。</summary>
        public string MaskedText
        {
            get { return RenderWith(TextMaskFormat); }
        }

        /// <summary>
        /// 蓝本的 <c>ValidateText()</c>：必填位没填齐返回 <c>null</c>，填齐则按当前
        /// <see cref="TextMaskFormat"/> 返回内容（装箱成 <c>object</c>，与蓝本签名一致，方便原样搬运判空逻辑）。
        /// </summary>
        public object ValidateText()
        {
            return MaskCompleted ? (object)MaskedText : null;
        }

        /// <summary>外部给 Text 赋值时，把可识别的字符逐个填进掩码位。</summary>
        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            base.OnTextChanged(e);

            if (_rendering || _slots.Count == 0)
            {
                return;
            }

            string incoming = Text;

            _rendering = true;
            try
            {
                Reset();
                CaretIndex = 0;
                Consume(incoming);
                Render();
            }
            finally
            {
                _rendering = false;
            }

            RaiseTypeValidation();
        }

        /// <summary>焦点离开时做一次类型校验，蓝本的 <c>TypeValidationCompleted</c> 也在这个时机触发。</summary>
        protected override void OnLostFocus(RoutedEventArgs e)
        {
            base.OnLostFocus(e);
            RaiseTypeValidation();
        }

        /// <summary>复制：选区按 <see cref="CutCopyMaskFormat"/> 的口径写进剪贴板，与蓝本一致。</summary>
        private void OnCopying(object sender, DataObjectCopyingEventArgs e)
        {
            if (_slots.Count == 0 || SelectionLength <= 0)
            {
                return;
            }

            string data = RenderRange(SelectionStart, SelectionStart + SelectionLength, CutCopyMaskFormat);
            if (data.Length == 0)
            {
                return;
            }

            // 接管这次复制：Handled 之后文本框不再写默认的定宽文本，改由我们按口径写入
            e.Handled = true;
            Clipboard.SetDataObject(data, true);
        }

        /// <summary>只在有掩码时接管剪切；没掩码时把命令让回 <c>TextBox</c> 的默认实现。</summary>
        private void OnCutCanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            bool masked = _slots.Count > 0;
            e.CanExecute = masked && !IsReadOnly && SelectionLength > 0;
            e.Handled = masked;
        }

        /// <summary>剪切：先按 <see cref="CutCopyMaskFormat"/> 复制，再把选区覆盖到的掩码位就地清空。</summary>
        private void OnCutExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            if (_slots.Count == 0)
            {
                return;
            }

            e.Handled = true;

            int start = SelectionStart;
            int length = SelectionLength;
            string data = RenderRange(start, start + length, CutCopyMaskFormat);
            if (data.Length > 0)
            {
                Clipboard.SetDataObject(data, true);
            }

            ClearRange(start, start + length);
            SelectionStart = start;
            SelectionLength = 0;
            RaiseTypeValidation();
        }

        /// <summary>
        /// 逐字符消费一串输入。<see cref="RejectInputOnFirstFailure"/> 为 <c>true</c> 时，
        /// 撞到第一个非法字符就整串不再往下走；为 <c>false</c> 时跳过非法字符继续填。
        /// </summary>
        private void Consume(string input)
        {
            for (int i = 0; i < input.Length; i++)
            {
                if (TryAccept(input[i]) || !RejectInputOnFirstFailure)
                {
                    continue;
                }

                return;
            }
        }

        private void Reset()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                _filled[i] = false;
                _buffer[i] = _slots[i].IsEdit ? PromptChar : _slots[i].Literal;
            }
        }

        protected override void OnPreviewTextInput(TextCompositionEventArgs e)
        {
            if (IsReadOnly || _slots.Count == 0)
            {
                return;
            }

            if (e.Text.Length > 0)
            {
                // 一次输入可能带来多个字符（例如输入法上屏），逐个按位消费
                Consume(e.Text);
                e.Handled = true;
                RaiseTypeValidation();
            }

            base.OnPreviewTextInput(e);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (IsReadOnly || _slots.Count == 0)
            {
                return;
            }

            if (e.Key == Key.Back)
            {
                RemoveBeforeCaret();
                e.Handled = true;
                RaiseTypeValidation();
                return;
            }

            if (e.Key == Key.Delete)
            {
                RemoveAtCaret();
                e.Handled = true;
                RaiseTypeValidation();
                return;
            }

            base.OnPreviewKeyDown(e);
        }

        private readonly List<MaskSlot> _slots = new List<MaskSlot>();
        private char[] _buffer = new char[0];
        private bool[] _filled = new bool[0];
        private bool _rendering;

        private static void OnMaskChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentMaskedTextBox box = (FluentMaskedTextBox)d;
            box.BuildBuffer();
            box.Render();

            EventHandler handler = box.MaskChanged;
            if (handler != null)
            {
                handler(box, EventArgs.Empty);
            }
        }

        private static void OnPromptCharChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentMaskedTextBox box = (FluentMaskedTextBox)d;
            box.BuildBuffer();
            box.Render();
        }

        private void BuildBuffer()
        {
            _slots.Clear();

            string mask = Mask ?? string.Empty;
            bool lower = false;
            bool upper = false;

            for (int i = 0; i < mask.Length; i++)
            {
                char c = mask[i];

                // \ 与 | 都是转义：下一个字符一律按字面量处理
                if (c == '\\' || c == '|')
                {
                    if (i + 1 < mask.Length)
                    {
                        _slots.Add(MaskSlot.AsLiteral(ConvertCase(mask[++i], lower, upper)));
                    }

                    continue;
                }

                if (c == '<')
                {
                    lower = true;
                    upper = false;
                    continue;
                }

                if (c == '>')
                {
                    upper = true;
                    lower = false;
                    continue;
                }

                // {n}：把刚生成的那一位重复 n 次（蓝本 "0{4}" == "0000"）
                if (c == '{' && _slots.Count > 0)
                {
                    int close = mask.IndexOf('}', i + 1);
                    int count;
                    if (close > i
                        && int.TryParse(mask.Substring(i + 1, close - i - 1), NumberStyles.None, CultureInfo.InvariantCulture, out count)
                        && count > 0)
                    {
                        MaskSlot template = _slots[_slots.Count - 1];
                        for (int n = 1; n < count; n++)
                        {
                            _slots.Add(template.IsEdit
                                ? MaskSlot.CloneEdit(template)
                                : MaskSlot.AsLiteral(template.Literal));
                        }

                        i = close;
                        continue;
                    }
                }

                MaskSlot slot = MaskSlot.TryParseEdit(c);
                if (slot != null)
                {
                    slot.Lowercase = lower;
                    slot.Uppercase = upper;
                    _slots.Add(slot);
                    continue;
                }

                // 字面量也吃当前的大小写开关（蓝本 ">LL-00" 里分隔字母按开关呈现）
                _slots.Add(MaskSlot.AsLiteral(ConvertCase(c, lower, upper)));
            }

            _buffer = new char[_slots.Count];
            _filled = new bool[_slots.Count];

            for (int i = 0; i < _slots.Count; i++)
            {
                _buffer[i] = _slots[i].IsEdit ? PromptChar : _slots[i].Literal;
            }
        }

        /// <summary>把字符按掩码上生效的大小写开关转一遍。</summary>
        private static char ConvertCase(char value, bool lower, bool upper)
        {
            if (lower)
            {
                return char.ToLowerInvariant(value);
            }

            return upper ? char.ToUpperInvariant(value) : value;
        }

        /// <summary>接受一个字符；成功返回 <c>true</c>，被拒绝返回 <c>false</c>（并已经响铃与派发事件）。</summary>
        private bool TryAccept(char value)
        {
            int slot = NextTarget(CaretIndex);
            if (slot < 0)
            {
                Reject(CaretIndex, MaskRejection.EndOfStringReached);
                return false;
            }

            MaskSlot definition = _slots[slot];

            if (!definition.IsEdit)
            {
                // SkipLiterals=false：字面量要照着敲，敲对只是把光标推到这一位之后
                if (value != definition.Literal)
                {
                    Reject(slot, MaskRejection.InvalidCharacter);
                    return false;
                }

                CaretIndex = slot + 1;
                return true;
            }

            if (value == PromptChar)
            {
                if (!AllowPromptAsInput)
                {
                    Reject(slot, MaskRejection.InvalidCharacter);
                    return false;
                }

                if (ResetOnPrompt)
                {
                    ClearSlot(slot);
                    Render();
                }

                CaretIndex = Advance(slot);
                return true;
            }

            if (AsciiOnly && value > 127)
            {
                Reject(slot, MaskRejection.InvalidCharacter);
                return false;
            }

            if (char.IsHighSurrogate(value))
            {
                Reject(slot, MaskRejection.DeadCharacter);
                return false;
            }

            char normalized = ConvertCase(value, definition.Lowercase, definition.Uppercase);

            if (!definition.Allows(normalized))
            {
                if (normalized == ' ' && ResetOnSpace)
                {
                    ClearSlot(slot);
                    Render();
                    CaretIndex = Advance(slot);
                    return true;
                }

                Reject(slot, MaskRejection.InvalidCharacter);
                return false;
            }

            if (_filled[slot] && InsertKeyMode != MaskInsertKeyMode.Overwrite)
            {
                ShiftRightFrom(slot);
            }

            _buffer[slot] = normalized;
            _filled[slot] = true;
            Render();
            CaretIndex = Advance(slot);
            return true;
        }

        /// <summary>填完之后光标该落在哪儿：下一处目标位，没有就停在末尾。</summary>
        private int Advance(int slot)
        {
            int next = NextTarget(slot + 1);
            return next < 0 ? _buffer.Length : next;
        }

        private void ClearSlot(int slot)
        {
            _filled[slot] = false;
            _buffer[slot] = PromptChar;
        }

        /// <summary>
        /// 插入模式下把 <paramref name="slot"/> 起已有的内容整体往后挪一格（末位被挤掉），
        /// 挪不动的（目标位不接受该字符）就地丢弃，与蓝本的插入行为一致。
        /// </summary>
        private void ShiftRightFrom(int slot)
        {
            char carry = _buffer[slot];
            bool carryFilled = _filled[slot];

            ClearSlot(slot);

            for (int i = slot + 1; i < _slots.Count && carryFilled; i++)
            {
                if (!_slots[i].IsEdit)
                {
                    continue;
                }

                if (!_slots[i].Allows(carry))
                {
                    break;
                }

                char next = _buffer[i];
                bool nextFilled = _filled[i];

                _buffer[i] = carry;
                _filled[i] = true;

                carry = next;
                carryFilled = nextFilled;
            }
        }


        private void RemoveBeforeCaret()
        {
            int caret = CaretIndex;
            if (SelectionLength > 0)
            {
                ClearRange(caret, caret + SelectionLength);
                SelectionStart = caret;
                return;
            }

            for (int i = caret - 1; i >= 0; i--)
            {
                if (!_slots[i].IsEdit)
                {
                    // 不自动跳字面量时，退格先把光标退回这一位，好让它被重新输入
                    if (!SkipLiterals)
                    {
                        CaretIndex = i;
                    }

                    continue;
                }

                _filled[i] = false;
                _buffer[i] = PromptChar;
                Render();
                CaretIndex = i;
                return;
            }
        }

        private void RemoveAtCaret()
        {
            int caret = CaretIndex;
            if (SelectionLength > 0)
            {
                ClearRange(caret, caret + SelectionLength);
                SelectionStart = caret;
                return;
            }

            int slot = FirstEditable(caret);
            if (slot >= 0)
            {
                _filled[slot] = false;
                _buffer[slot] = PromptChar;
                Render();
                CaretIndex = slot;
            }
        }

        private void ClearRange(int start, int end)
        {
            for (int i = start; i < end && i < _slots.Count; i++)
            {
                if (_slots[i].IsEdit)
                {
                    _filled[i] = false;
                    _buffer[i] = PromptChar;
                }
            }

            Render();
        }

        /// <summary>从 <paramref name="from"/> 起第一个还没填写的掩码编辑位；没有则返回 -1。</summary>
        private int FirstEditable(int from)
        {
            for (int i = Math.Max(0, from); i < _slots.Count; i++)
            {
                if (_slots[i].IsEdit && !_filled[i])
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// 下一个该接受输入的掩码位。<see cref="SkipLiterals"/> 为 <c>true</c> 时跳过字面量，
        /// 为 <c>false</c> 时字面量也算目标位；掩码填满后落点回到光标所在位，好让插入 / 改写能覆盖。
        /// </summary>
        private int NextTarget(int from)
        {
            int start = Math.Max(0, from);

            if (!SkipLiterals)
            {
                for (int i = start; i < _slots.Count; i++)
                {
                    if (!_slots[i].IsEdit || !_filled[i])
                    {
                        return i;
                    }
                }
            }
            else
            {
                int empty = FirstEditable(start);
                if (empty >= 0)
                {
                    return empty;
                }

                for (int i = start; i < _slots.Count; i++)
                {
                    if (_slots[i].IsEdit)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        private void Render()
        {
            // 显示形态固定为「提示字符 + 字面量」的定宽掩码，光标位置才能与掩码位一一对应；
            // 业务取值请按 TextMaskFormat 读 MaskedText。
            string text = RenderWith(MaskFormat.IncludePrompt);
            if (string.Equals(Text, text, StringComparison.Ordinal))
            {
                return;
            }

            // 自绘回写不能再被 OnTextChanged 当成用户输入解析一遍
            _rendering = true;
            try
            {
                Text = text;
            }
            finally
            {
                _rendering = false;
            }
        }

        private string RenderWith(MaskFormat format)
        {
            return RenderRange(0, _slots.Count, format);
        }

        /// <summary>取 [<paramref name="start"/>, <paramref name="end"/>) 这段掩码按指定口径的文本。</summary>
        private string RenderRange(int start, int end, MaskFormat format)
        {
            bool includePrompt = format == MaskFormat.IncludePrompt || format == MaskFormat.IncludePromptAndLiterals;
            bool includeLiterals = format != MaskFormat.ExcludePromptAndLiterals && format != MaskFormat.IncludePromptAndLiterals;

            StringBuilder builder = new StringBuilder(Math.Max(0, end - start));
            for (int i = Math.Max(0, start); i < end && i < _slots.Count; i++)
            {
                MaskSlot slot = _slots[i];

                if (slot.IsEdit)
                {
                    if (_filled[i] || includePrompt)
                    {
                        builder.Append(_filled[i] ? _buffer[i] : PromptChar);
                    }

                    continue;
                }

                if (includeLiterals)
                {
                    builder.Append(slot.Literal);
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// 蓝本的 <c>OnTypeValidationCompleted</c>：没设 <see cref="ValidatingType"/> 就不派发；
        /// 必填位没填齐直接判不过，填齐则按 <see cref="Culture"/> 把 <see cref="MaskedText"/> 转成目标类型。
        /// </summary>
        private void RaiseTypeValidation()
        {
            EventHandler<TypeValidationEventArgs> handler = TypeValidationCompleted;
            Type target = ValidatingType;
            if (handler == null || target == null)
            {
                return;
            }

            TypeValidationEventArgs args = new TypeValidationEventArgs();
            args.Text = MaskedText;

            if (!MaskCompleted)
            {
                args.IsValid = false;
                args.TypedObject = null;
                args.ErrorMessage = "Mask positions are not filled.";
            }
            else
            {
                string error;
                object converted = ConvertValue(args.Text, target, out error);
                args.IsValid = error == null;
                args.TypedObject = converted;
                args.ErrorMessage = error;
            }

            handler(this, args);
        }

        /// <summary>按蓝本的口径把掩码文本转成目标类型：字符串 / 枚举走各自通道，其余先试 TypeConverter 再退到 Convert.ChangeType。</summary>
        private object ConvertValue(string text, Type target, out string error)
        {
            error = null;
            CultureInfo culture = Culture ?? CultureInfo.CurrentCulture;
            string trimmed = text.Trim();

            try
            {
                if (target == typeof(string))
                {
                    return text;
                }

                if (target.IsEnum)
                {
                    return Enum.Parse(target, trimmed, true);
                }

                TypeConverter converter = TypeDescriptor.GetConverter(target);
                if (converter.CanConvertFrom(typeof(string)))
                {
                    return converter.ConvertFrom(null, culture, trimmed);
                }

                return Convert.ChangeType(trimmed, target, culture);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        private void Reject(int position, MaskRejection reason)
        {
            if (BeepOnError)
            {
                SystemSounds.Beep.Play();
            }

            EventHandler<MaskInputRejectedEventArgs> handler = MaskInputRejected;
            if (handler != null)
            {
                handler(this, new MaskInputRejectedEventArgs(position, reason));
            }
        }
    }

    /// <summary><see cref="FluentMaskedTextBox.MaskInputRejected"/> 的参数。</summary>
    public sealed class MaskInputRejectedEventArgs : EventArgs
    {
        public MaskInputRejectedEventArgs(int position, MaskRejection reason)
        {
            Position = position;
            RejectionHint = reason;
        }

        /// <summary>被拒绝的掩码位下标。</summary>
        public int Position { get; private set; }

        /// <summary>拒绝原因。</summary>
        public MaskRejection RejectionHint { get; private set; }
    }

    /// <summary><see cref="FluentMaskedTextBox.TypeValidationCompleted"/> 的参数，与蓝本同名同字段。</summary>
    public sealed class TypeValidationEventArgs : EventArgs
    {
        /// <summary>转换是否成功。</summary>
        public bool IsValid { get; set; }

        /// <summary>按 <see cref="FluentMaskedTextBox.ValidatingType"/> 转出来的对象，失败为 <c>null</c>。</summary>
        public object TypedObject { get; set; }

        /// <summary>参与校验的掩码文本（按当前 <see cref="FluentMaskedTextBox.TextMaskFormat"/> 取）。</summary>
        public string Text { get; set; }

        /// <summary>失败原因，成功时为 <c>null</c>。</summary>
        public string ErrorMessage { get; set; }
    }

    /// <summary>掩码里的一位：字面量或某个类别的编辑位。</summary>
    internal sealed class MaskSlot
    {
        private char _kind;

        private MaskSlot(bool isEdit, char kind, char literal)
        {
            IsEdit = isEdit;
            _kind = kind;
            Literal = literal;
        }

        public bool IsEdit { get; private set; }

        public char Literal { get; private set; }

        public bool IsRequired
        {
            get { return _kind == '0' || _kind == 'L' || _kind == 'A' || _kind == '&'; }
        }

        public bool Lowercase { get; set; }

        public bool Uppercase { get; set; }

        public static MaskSlot AsLiteral(char value)
        {
            return new MaskSlot(false, '\0', value);
        }

        /// <summary>复制一个编辑位（含大小写开关），供掩码里的 <c>{n}</c> 重复语法使用。</summary>
        public static MaskSlot CloneEdit(MaskSlot source)
        {
            MaskSlot clone = new MaskSlot(true, source._kind, '\0');
            clone.Lowercase = source.Lowercase;
            clone.Uppercase = source.Uppercase;
            return clone;
        }

        public static MaskSlot TryParseEdit(char value)
        {
            switch (value)
            {
                case '0':
                case '9':
                case '#':
                case 'L':
                case '?':
                case 'A':
                case 'a':
                case '&':
                case 'C':
                    return new MaskSlot(true, value, '\0');
                default:
                    return null;
            }
        }

        public bool Allows(char value)
        {
            switch (_kind)
            {
                case '0':
                    return char.IsDigit(value);
                case '9':
                    return char.IsDigit(value) || value == ' ';
                case '#':
                    return char.IsDigit(value) || value == ' ' || value == '+' || value == '-';
                case 'L':
                    return char.IsLetter(value);
                case '?':
                    return char.IsLetter(value) || value == ' ';
                case 'A':
                    return char.IsLetterOrDigit(value);
                case 'a':
                    return char.IsLetterOrDigit(value) || value == ' ';
                case '&':
                    return !char.IsWhiteSpace(value);
                case 'C':
                    return true;
                default:
                    return false;
            }
        }
    }
}
