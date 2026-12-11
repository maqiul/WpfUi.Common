using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// PIN / 验证码输入框：失焦时打码、光标进入即明文，右侧眼睛可把明文「钉住」，
    /// 对应 WinformUi 的 <c>FluentPinBox</c>。
    /// <para>
    /// 蓝本的 <c>FluentTextInputBase</c> 在 WPF 里由 <see cref="FluentPasswordBox"/> 承担：
    /// 内嵌原生 <see cref="PasswordBox"/> + 共用的明文 <see cref="TextBox"/> + 眼睛按钮，
    /// 切换只换可见的编辑框，不重建窗口句柄。因此本类只做「何时该明文」这一层策略：
    /// <list type="bullet">
    /// <item><description><c>Masked = IsPassword &amp;&amp; !(pinned || (RevealOnFocus &amp;&amp; focused))</c> →
    /// 取反写进基类的 <see cref="FluentPasswordBox.IsPasswordRevealedProperty"/>，模板据此切换两个编辑框。</description></item>
    /// <item><description><c>_pinned</c>（眼睛按钮）→ <see cref="IsPinnedProperty"/>：眼睛按钮的
    /// <c>Click</c> 之后把 <c>IsPasswordRevealed</c> 记回 <see cref="IsPinned"/>，失焦时就靠它决定要不要重新打码。</description></item>
    /// <item><description><c>QueueMaskUpdate</c> / <c>BeginInvoke</c> 去抖 → 未移植：WPF 换可见性不会重建 HWND，也就没有「焦点事件套焦点事件」的递归风险。</description></item>
    /// <item><description><c>ReservedRight = 30</c>、<c>RevealButtonBounds</c>、悬停胶囊与字形 → 全部落在基类模板的 <c>PART_RevealButton</c> / <c>UiRevealButtonStyle</c> 上。</description></item>
    /// <item><description>锁形图标随打码状态在 <see cref="SymbolRegular.LockClosed24"/> / <see cref="SymbolRegular.LockOpen24"/> 之间切换；用户在 XAML 里显式设过 <c>Icon</c> 时不再自动改（判定用 <c>ReadLocalValue</c>，本地值才算显式赋值）。</description></item>
    /// </list>
    /// 蓝本的 <c>Text</c> 覆写、<c>ApplyTheme</c>、<c>OnPaint</c> 在 WPF 里没有对应物（不自绘），
    /// <c>Password</c> 直接沿用基类的同名依赖属性。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Password")]
    [Description("Fluent PIN 输入框：默认打码，聚焦明文，可用眼睛按钮固定明文。")]
    [TemplatePart(Name = "PART_RevealButton", Type = typeof(ToggleButton))]
    public class FluentPinBox : FluentPasswordBox
    {
        private bool _applyingMask;
        private object _appliedLock;
        private ToggleButton _revealButton;

        static FluentPinBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentPinBox), new FrameworkPropertyMetadata(typeof(FluentPinBox)));
        }

        /// <summary>创建 PIN 输入框。</summary>
        public FluentPinBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            // 焦点落在内层编辑框上，外壳只能通过冒泡的键盘焦点事件知道进出
            AddHandler(GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnInnerFocusChanged));
            AddHandler(LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnInnerFocusChanged));
            Loaded += delegate { ApplyMask(); };
        }

        /// <summary>失焦时是否打码。置 false 即变成普通明文输入框（对应蓝本的 <c>IsPassword</c>）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否打码显示；false 时始终明文。")]
        public static readonly DependencyProperty IsPasswordProperty = DependencyProperty.Register(
            "IsPassword",
            typeof(bool),
            typeof(FluentPinBox),
            new PropertyMetadata(true, OnMaskSourceChanged));

        /// <summary>是否打码显示。</summary>
        public bool IsPassword
        {
            get { return (bool)GetValue(IsPasswordProperty); }
            set { SetValue(IsPasswordProperty, value); }
        }

        /// <summary>光标进入时是否临时显示明文（对应蓝本的 <c>RevealOnFocus</c>，默认开）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("获得焦点时临时显示明文。")]
        public static readonly DependencyProperty RevealOnFocusProperty = DependencyProperty.Register(
            "RevealOnFocus",
            typeof(bool),
            typeof(FluentPinBox),
            new PropertyMetadata(true, OnMaskSourceChanged));

        /// <summary>获得焦点时是否临时显示明文。</summary>
        public bool RevealOnFocus
        {
            get { return (bool)GetValue(RevealOnFocusProperty); }
            set { SetValue(RevealOnFocusProperty, value); }
        }

        /// <summary>
        /// 眼睛按钮是否把明文「钉住」：失焦后仍保持明文（对应蓝本的 <c>_pinned</c>）。
        /// 蓝本只给了个只读 <c>IsPinned</c>，这里做成可绑定、可代码设置的依赖属性。
        /// </summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("明文是否被眼睛按钮固定，失焦后仍然明文。")]
        public static readonly DependencyProperty IsPinnedProperty = DependencyProperty.Register(
            "IsPinned",
            typeof(bool),
            typeof(FluentPinBox),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnMaskSourceChanged));

        /// <summary>明文是否被固定。</summary>
        public bool IsPinned
        {
            get { return (bool)GetValue(IsPinnedProperty); }
            set { SetValue(IsPinnedProperty, value); }
        }

        /// <summary>当前是否处于打码状态，等价于蓝本的私有 <c>Masked</c>。</summary>
        [Browsable(false)]
        public bool IsMasked
        {
            get { return !IsPasswordRevealed; }
        }

        /// <summary>
        /// 已输入的码值，命名对齐蓝本重写的 <c>Text</c>（WinForms 里码值就是控件文本）；
        /// 底层即 <see cref="FluentPasswordBox.Password"/>，打码与否不影响取值。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Text
        {
            get { return Password ?? string.Empty; }
            set { Password = value ?? string.Empty; }
        }

        /// <summary>切换「钉住明文」状态，等价于蓝本点一下眼睛按钮。</summary>
        public void TogglePinned()
        {
            IsPinned = !IsPinned;
        }

        /// <summary>挂上眼睛按钮的点击：绑定已把 <c>IsPasswordRevealed</c> 写好，这里把它记回 <see cref="IsPinned"/>。</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            ToggleButton reveal = GetTemplateChild("PART_RevealButton") as ToggleButton;
            if (reveal != null && !ReferenceEquals(reveal, _revealButton))
            {
                if (_revealButton != null)
                {
                    _revealButton.Click -= OnRevealButtonClick;
                }

                _revealButton = reveal;
                _revealButton.Click += OnRevealButtonClick;
            }
        }


        private static void OnMaskSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentPinBox)d).ApplyMask();
        }

        private void OnInnerFocusChanged(object sender, KeyboardFocusChangedEventArgs e)
        {
            ApplyMask();
        }

        private void OnRevealButtonClick(object sender, RoutedEventArgs e)
        {
            if (_applyingMask)
            {
                return;
            }

            // 用户点眼睛 = 固定 / 取消固定当前可见性
            SetCurrentValue(IsPinnedProperty, IsPasswordRevealed);
        }

        /// <summary>按 <see cref="IsPassword"/> / <see cref="RevealOnFocus"/> / <see cref="IsPinned"/> 与焦点态算出该不该明文。</summary>
        private void ApplyMask()
        {
            bool reveal = !IsPassword || IsPinned || (RevealOnFocus && IsKeyboardFocusWithin);
            bool masked = !reveal;

            _applyingMask = true;
            try
            {
                if (IsPasswordRevealed != reveal)
                {
                    // SetCurrentValue：不拆掉模板里眼睛按钮的双向绑定
                    SetCurrentValue(IsPasswordRevealedProperty, reveal);
                }

                ApplyLockIcon(masked);
            }
            finally
            {
                _applyingMask = false;
            }
        }

        /// <summary>锁形图标跟着打码状态换；用户在 XAML 里显式设过 Icon 时不插手。</summary>
        private void ApplyLockIcon(bool masked)
        {
            if (ReadLocalValue(IconProperty) != DependencyProperty.UnsetValue)
            {
                return;
            }

            object wanted = masked ? SymbolRegular.LockClosed24 : SymbolRegular.LockOpen24;

            // Icon 经过强制转换后是 IconElement，比对原值要靠自记的这份
            if (Equals(_appliedLock, wanted))
            {
                return;
            }

            _appliedLock = wanted;
            SetCurrentValue(IconProperty, wanted);
        }
    }
}
