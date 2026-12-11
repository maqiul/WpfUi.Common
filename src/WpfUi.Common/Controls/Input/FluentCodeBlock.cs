using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentCodeBlock"/> 能识别的语言。</summary>
    public enum SyntaxLanguage
    {
        /// <summary>按首个非空字符猜：以 &lt; 开头当 XAML，否则当 C#。</summary>
        Autodetect,

        /// <summary>XAML 标记。</summary>
        Xaml,

        /// <summary>C# 源码。</summary>
        CSharp,

        /// <summary>不着色，按普通文本显示。</summary>
        Plain
    }

    /// <summary>
    /// 只读、可选中、跟随主题的代码展示块：正则着色 XAML 与 C#，并可一键复制源码
    /// （对应 WinformUi 的 <c>FluentCodeBlock</c>）。
    /// WinformUi 直接改 RichTextBox 的选区颜色，WPF 这边把 <see cref="Code"/> 当唯一存储，
    /// 每次重建文档时按字符着色，因此不存在「改了文本忘了重新着色」的窗口。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Code")]
    [Description("只读代码块，XAML 与 C# 语法着色，支持复制源码。")]
    public class FluentCodeBlock : FluentRichTextBox
    {
        private static readonly string[] CSharpKeywords =
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
            "class", "const", "continue", "default", "delegate", "do", "double", "else", "enum",
            "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach",
            "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long",
            "namespace", "new", "null", "object", "operator", "out", "override", "params", "private",
            "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof",
            "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try",
            "typeof", "uint", "ulong", "unsafe", "ushort", "using", "var", "virtual", "void", "volatile", "while"
        };

        private static readonly string[] PreferredCodeFamilies = { "Fira Code", "Cascadia Code", "JetBrains Mono" };

        private static FontFamily _codeFamily;

        /// <summary>着色槽位，后匹配到的覆盖先匹配到的，与 WinformUi 逐段改选区颜色的顺序一致。</summary>
        private enum Ink
        {
            Plain,
            Comment,
            Text,
            Keyword,
            Tag,
            Attribute,
            Number
        }

        private struct Span
        {
            public Span(int start, int length, Ink ink)
            {
                Start = start;
                Length = length;
                Ink = ink;
            }

            public readonly int Start;
            public readonly int Length;
            public readonly Ink Ink;
        }

        private bool _rebuilding;

        public FluentCodeBlock()
        {
            IsReadOnly = true;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            FontFamily = CodeFamily;
            FontSize = 13.333;
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>要展示的源码；赋值即重新着色。</summary>
        [Category("Fluent UI")]
        [Localizable(true)]
        [DefaultValue("")]
        [Description("要展示的源码文本。")]
        public static readonly DependencyProperty CodeProperty = DependencyProperty.Register(
            "Code",
            typeof(string),
            typeof(FluentCodeBlock),
            new PropertyMetadata(string.Empty, OnCodeChanged));

        public string Code
        {
            get { return (string)GetValue(CodeProperty); }
            set { SetValue(CodeProperty, value); }
        }

        /// <summary>按哪种语言着色。</summary>
        [Category("Fluent UI")]
        [DefaultValue(SyntaxLanguage.Autodetect)]
        [Description("着色语言，Autodetect 由内容猜。")]
        public static readonly DependencyProperty CodeLanguageProperty = DependencyProperty.Register(
            "CodeLanguage",
            typeof(SyntaxLanguage),
            typeof(FluentCodeBlock),
            new PropertyMetadata(SyntaxLanguage.Autodetect, OnLanguageChanged));

        public SyntaxLanguage CodeLanguage
        {
            get { return (SyntaxLanguage)GetValue(CodeLanguageProperty); }
            set { SetValue(CodeLanguageProperty, value); }
        }

        /// <summary>读写都走 <see cref="Code"/>，让 XAML 里的 Text 与代码里的 Text 语义一致。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get { return Code; }
            set { Code = value ?? string.Empty; }
        }

        /// <summary>
        /// 把源码文本放进剪贴板，等价于参考实现上的复制按钮。
        /// <para>WPF 的 <c>Clipboard.SetText</c> 在剪贴板被别的进程占着时（上一个持有者还没释放、
        /// 远程桌面/剪贴板历史同步）会抛 <c>COMException：OpenClipboard 失败</c>
        /// （HRESULT 0x800401D0，<c>CLIPBRD_E_CANT_OPEN</c>）。用户只是点了下复制，
        /// 不该把宿主应用炸掉，故按退避重试；始终拿不到就静默放弃。</para>
        /// </summary>
        public void CopySourceToClipboard()
        {
            if (string.IsNullOrEmpty(Code))
            {
                return;
            }

            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    Clipboard.SetText(Code);
                    return;
                }
                catch (ExternalException)
                {
                    System.Threading.Thread.Sleep(40);
                }
            }
        }

        private static void OnCodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCodeBlock)d).Rebuild();
        }

        private static void OnLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCodeBlock)d).Rebuild();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Rebuild();
        }

        private SyntaxLanguage EffectiveLanguage
        {
            get
            {
                if (CodeLanguage != SyntaxLanguage.Autodetect)
                {
                    return CodeLanguage;
                }

                string text = Code;
                if (string.IsNullOrEmpty(text))
                {
                    return SyntaxLanguage.Xaml;
                }

                return text.TrimStart().StartsWith("<", StringComparison.Ordinal) ? SyntaxLanguage.Xaml : SyntaxLanguage.CSharp;
            }
        }

        private void Rebuild()
        {
            if (_rebuilding)
            {
                return;
            }

            _rebuilding = true;
            try
            {
                string text = (Code ?? string.Empty).Replace("\r\n", "\n");
                var inks = new Ink[text.Length];
                if (EffectiveLanguage != SyntaxLanguage.Plain && text.Length > 0)
                {
                    foreach (Span span in Tokenize(text, EffectiveLanguage))
                    {
                        int end = Math.Min(text.Length, span.Start + span.Length);
                        for (int i = span.Start; i < end; i++)
                        {
                            inks[i] = span.Ink;
                        }
                    }
                }

                var line = new Paragraph
                {
                    Margin = new Thickness(0),
                    Padding = new Thickness(0)
                };

                int index = 0;
                while (index < text.Length)
                {
                    if (text[index] == '\n')
                    {
                        line.Inlines.Add(new LineBreak());
                        index++;
                        continue;
                    }

                    Ink ink = inks[index];
                    int length = 1;
                    while (index + length < text.Length && text[index + length] != '\n' && inks[index + length] == ink)
                    {
                        length++;
                    }

                    line.Inlines.Add(new Run(text.Substring(index, length)) { Foreground = BrushFor(ink) });
                    index += length;
                }

                if (line.Inlines.Count == 0)
                {
                    line.Inlines.Add(new Run(string.Empty) { Foreground = BrushFor(Ink.Plain) });
                }

                Document.Blocks.Clear();
                Document.Blocks.Add(line);
            }
            finally
            {
                _rebuilding = false;
            }
        }

        private static IEnumerable<Span> Tokenize(string text, SyntaxLanguage language)
        {
            var spans = new List<Span>();
            if (language == SyntaxLanguage.Xaml)
            {
                AddMatches(spans, text, @"<!--[\s\S]*?-->|/\*[\s\S]*?\*/", Ink.Comment);
                AddMatches(spans, text, @"</?[A-Za-z_][\w.\-]*", Ink.Tag);
                AddMatches(spans, text, @"""[^""\n]*""|'[^'\n]*'", Ink.Text);
                AddMatches(spans, text, @"\b[A-Za-z_][\w\-]*(?==)", Ink.Attribute);
                AddMatches(spans, text, @"&[A-Za-z]+;|&#\d+;", Ink.Keyword);
            }
            else if (language == SyntaxLanguage.CSharp)
            {
                AddMatches(spans, text, @"//.*|/\*[\s\S]*?\*/", Ink.Comment);
                AddMatches(spans, text, @"""(?:\\.|[^""\\])*""|@\w*""(?:[^""\\]|"""")*""|'(?:\\.|[^'\\])*'", Ink.Text);
                AddMatches(spans, text, @"\b\d+(?:\.\d+)?[fFdDmMuUlL]?\b", Ink.Number);
                foreach (string keyword in CSharpKeywords)
                {
                    AddMatches(spans, text, @"\b" + keyword + @"\b", Ink.Keyword);
                }
            }

            return spans;
        }

        private static void AddMatches(List<Span> spans, string text, string pattern, Ink ink)
        {
            foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(text, pattern))
            {
                spans.Add(new Span(match.Index, match.Length, ink));
            }
        }

        /// <summary>取当前明暗主题下的 VS 代码配色，与 WinformUi 的十六进制值一一对应。</summary>
        private Brush BrushFor(Ink ink)
        {
            bool dark = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
            switch (ink)
            {
                case Ink.Comment:
                    return Frozen(dark ? Color.FromRgb(0x6A, 0x99, 0x59) : Color.FromRgb(0x00, 0x80, 0x00));
                case Ink.Text:
                    return Frozen(dark ? Color.FromRgb(0xD2, 0x6F, 0x6F) : Color.FromRgb(0xA3, 0x15, 0x15));
                case Ink.Keyword:
                    return Frozen(dark ? Color.FromRgb(0x56, 0x9C, 0xD5) : Color.FromRgb(0x00, 0x00, 0xFF));
                case Ink.Tag:
                    return Frozen(dark ? Color.FromRgb(0x64, 0x95, 0xED) : Color.FromRgb(0x00, 0x8B, 0x8B));
                case Ink.Attribute:
                    return Frozen(dark ? Color.FromRgb(0x9C, 0xDC, 0xFE) : Color.FromRgb(0xFF, 0x8C, 0x00));
                case Ink.Number:
                    return Frozen(dark ? Color.FromRgb(0xB5, 0xCE, 0xA8) : Color.FromRgb(0x09, 0x86, 0x1F));
                default:
                    return Frozen(dark ? Color.FromRgb(0x9C, 0xDC, 0xFE) : Color.FromRgb(0x64, 0x95, 0xED));
            }
        }

        private static readonly Dictionary<Color, Brush> _brushes = new Dictionary<Color, Brush>();

        private static Brush Frozen(Color color)
        {
            Brush brush;
            if (_brushes.TryGetValue(color, out brush))
            {
                return brush;
            }

            var created = new SolidColorBrush(color);
            created.Freeze();
            _brushes[color] = created;
            return created;
        }

        /// <summary>等宽字体族：优先编程字体，退到 Consolas，再退到 Courier New。</summary>
        private static FontFamily CodeFamily
        {
            get
            {
                if (_codeFamily != null)
                {
                    return _codeFamily;
                }

                string preferred = null;
                foreach (FontFamily family in Fonts.SystemFontFamilies)
                {
                    foreach (string name in PreferredCodeFamilies)
                    {
                        if (string.Equals(family.Source, name, StringComparison.OrdinalIgnoreCase))
                        {
                            preferred = name;
                            break;
                        }
                    }

                    if (preferred != null)
                    {
                        break;
                    }

                    if (string.Equals(family.Source, "Consolas", StringComparison.OrdinalIgnoreCase))
                    {
                        preferred = "Consolas";
                    }
                }

                _codeFamily = preferred != null ? new FontFamily(preferred) : new FontFamily("Courier New");
                return _codeFamily;
            }
        }
    }
}
