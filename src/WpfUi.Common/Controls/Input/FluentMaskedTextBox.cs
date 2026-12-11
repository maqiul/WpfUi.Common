using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    /// Fluent 输入掩码文本框。WPF 并没有 WinForms 那样的原生 MaskedTextBox，
    /// 掩码由本控件自己实现：按掩码位逐个校验、字面量自动占位、退格跳过字面量。
    /// </summary>
    /// <remarks>
    /// 支持的掩码字符：<c>0</c> 必填数字、<c>9</c> 可选数字、<c>L</c> 必填字母、<c>?</c> 可选字母、
    /// <c>A</c> 必填字母或数字、<c>a</c> 可选字母或数字、<c>&amp;</c> 必填任意非空白、<c>C</c> 可选任意，
    /// <c>&lt;</c> / <c>&gt;</c> 切换后续大小写，<c>\</c> 转义下一个字符，其余字符按字面量显示。
    /// 类型校验（WinForms 的 ValidatingType）不在这里做，请在业务层用 <see cref="System.Windows.Controls.TextBox.Text"/> 自行解析。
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
            new PropertyMetadata('_', OnPromptCharChanged));

        public char PromptChar
        {
            get { return (char)GetValue(PromptCharProperty); }
            set { SetValue(PromptCharProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("拒绝非法输入时是否响铃。")]
        public static readonly DependencyProperty BeepOnErrorProperty = DependencyProperty.Register(
            "BeepOnError",
            typeof(bool),
            typeof(FluentMaskedTextBox),
            new PropertyMetadata(true));

        public bool BeepOnError
        {
            get { return (bool)GetValue(BeepOnErrorProperty); }
            set { SetValue(BeepOnErrorProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("Text 属性是否包含提示字符与字面量。")]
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
            Reset();

            _rendering = true;
            try
            {
                for (int i = 0; i < incoming.Length; i++)
                {
                    TryAccept(incoming[i]);
                }

                Render();
            }
            finally
            {
                _rendering = false;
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
                for (int i = 0; i < e.Text.Length; i++)
                {
                    TryAccept(e.Text[i]);
                }

                e.Handled = true;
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
                return;
            }

            if (e.Key == Key.Delete)
            {
                RemoveAtCaret();
                e.Handled = true;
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

                if (c == '\\')
                {
                    if (i + 1 < mask.Length)
                    {
                        _slots.Add(MaskSlot.AsLiteral(mask[++i]));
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

                MaskSlot slot = MaskSlot.TryParseEdit(c);
                if (slot != null)
                {
                    slot.Lowercase = lower;
                    slot.Uppercase = upper;
                    _slots.Add(slot);
                    continue;
                }

                _slots.Add(MaskSlot.AsLiteral(c));
            }

            _buffer = new char[_slots.Count];
            _filled = new bool[_slots.Count];

            for (int i = 0; i < _slots.Count; i++)
            {
                _buffer[i] = _slots[i].IsEdit ? PromptChar : _slots[i].Literal;
            }
        }

        private void TryAccept(char value)
        {
            int slot = FirstEditable(CaretIndex);
            if (slot < 0)
            {
                Reject(CaretIndex, MaskRejection.EndOfStringReached);
                return;
            }

            MaskSlot definition = _slots[slot];

            if (AsciiOnly && value > 127)
            {
                Reject(slot, MaskRejection.InvalidCharacter);
                return;
            }

            if (char.IsHighSurrogate(value))
            {
                Reject(slot, MaskRejection.DeadCharacter);
                return;
            }

            char normalized = definition.Lowercase ? char.ToLowerInvariant(value)
                : definition.Uppercase ? char.ToUpperInvariant(value)
                : value;

            if (!definition.Allows(normalized))
            {
                Reject(slot, MaskRejection.InvalidCharacter);
                return;
            }

            _buffer[slot] = normalized;
            _filled[slot] = true;
            Render();
            CaretIndex = FirstEditable(slot + 1) < 0 ? _buffer.Length : FirstEditable(slot + 1);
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
                if (_slots[i].IsEdit)
                {
                    _filled[i] = false;
                    _buffer[i] = PromptChar;
                    Render();
                    CaretIndex = i;
                    return;
                }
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
            bool includePrompt = format == MaskFormat.IncludePrompt || format == MaskFormat.IncludePromptAndLiterals;
            bool includeLiterals = format != MaskFormat.ExcludePromptAndLiterals && format != MaskFormat.IncludePromptAndLiterals;

            StringBuilder builder = new StringBuilder(_buffer.Length);
            for (int i = 0; i < _slots.Count; i++)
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

        public static MaskSlot TryParseEdit(char value)
        {
            switch (value)
            {
                case '0':
                case '9':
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
