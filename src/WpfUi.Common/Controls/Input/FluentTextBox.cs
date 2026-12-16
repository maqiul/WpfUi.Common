using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 文本框：在原生 <see cref="TextBox"/> 之上补占位文字、前导图标与圆角，
    /// 取色走 WinUI 的输入框系列（常态 / 悬停 / 聚焦 / 禁用四态 + 聚焦时 2px 强调色下划线）。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 文本框，支持占位文字与前导图标；多行请设 AcceptsReturn=True。")]
    public class FluentTextBox : TextBox
    {
        static FluentTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTextBox), new FrameworkPropertyMetadata(typeof(FluentTextBox)));
        }

        public FluentTextBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>占位文字；文本为空时显示，不参与 <see cref="TextBox.Text"/> 取值。</summary>
        [Category("Fluent UI")]
        [Description("占位文字。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentTextBox),
            new PropertyMetadata(string.Empty));

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        /// <summary>前导图标，为空时不占位。</summary>
        [Category("Fluent UI")]
        [Description("输入框左侧的图标。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentTextBox),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>外壳圆角，默认取度量令牌 ControlCornerRadius（4）。</summary>
        [Category("Fluent UI")]
        [Description("输入框圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentTextBox),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }
    }

    /// <summary>
    /// Fluent 密码框：圆角外壳内嵌原生 <see cref="System.Windows.Controls.PasswordBox"/>。
    /// </summary>
    /// <remarks>
    /// WPF 的 <c>PasswordBox</c> 是密封类，无法像其余输入控件那样直接继承，
    /// 所以这里采用与 WinformUi 同款的「外壳 + 内部编辑器」组合结构：
    /// 明文只通过 <see cref="Password"/> 进出，掩码显示由内部原生控件负责（WPF 固定用 ●，不支持自定义掩码字符）。
    /// 需要看清明文时点右侧的眼睛按钮（<see cref="IsPasswordRevealed"/>），它把内部换成一个等价的明文编辑框，
    /// 两种显示模式共用同一个 <see cref="Password"/>，切换不会丢内容。
    /// 外壳本身不吃焦点，Tab 与点击焦点都落在当前可见的内部编辑框上。
    /// </remarks>
    [ToolboxItem(true)]
    [Description("Fluent 密码框，支持占位文字与前导图标；明文读写走 Password 属性。")]
    public class FluentPasswordBox : Control
    {
        static FluentPasswordBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentPasswordBox), new FrameworkPropertyMetadata(typeof(FluentPasswordBox)));
            FocusableProperty.OverrideMetadata(typeof(FluentPasswordBox), new FrameworkPropertyMetadata(false));
        }

        public FluentPasswordBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            IsTabStop = false;
        }

        /// <summary>内部原生密码框在模板中的名称，供样式与派生类定位。</summary>
        public const string PartPasswordBox = "PART_PasswordBox";

        /// <summary>明文模式下替换密码框的编辑框在模板中的名称。</summary>
        public const string PartRevealBox = "PART_RevealBox";

        /// <summary>眼睛按钮在模板中的名称。</summary>
        public const string PartRevealButton = "PART_RevealButton";

        /// <summary>明文密码；支持双向绑定，赋值会同步刷新内部输入框。</summary>
        [Category("Fluent UI")]
        [Description("明文密码内容，可双向绑定。")]
        public static readonly DependencyProperty PasswordProperty = DependencyProperty.Register(
            "Password",
            typeof(string),
            typeof(FluentPasswordBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPasswordChanged));

        public string Password
        {
            get { return (string)GetValue(PasswordProperty); }
            set { SetValue(PasswordProperty, value); }
        }

        /// <summary>当前是否已输入内容，占位文字显隐据此判断。</summary>
        private static readonly DependencyPropertyKey HasPasswordPropertyKey = DependencyProperty.RegisterReadOnly(
            "HasPassword",
            typeof(bool),
            typeof(FluentPasswordBox),
            new PropertyMetadata(false));

        public static readonly DependencyProperty HasPasswordProperty = HasPasswordPropertyKey.DependencyProperty;

        public bool HasPassword
        {
            get { return (bool)GetValue(HasPasswordProperty); }
        }

        /// <summary>可输入的字符上限，转发给内部原生密码框。</summary>
        [Category("Fluent UI")]
        [Description("最大可输入字符数；0 表示不限制。")]
        public static readonly DependencyProperty MaxLengthProperty = DependencyProperty.Register(
            "MaxLength",
            typeof(int),
            typeof(FluentPasswordBox),
            new PropertyMetadata(0, OnMaxLengthChanged, CoerceMaxLength));

        public int MaxLength
        {
            get { return (int)GetValue(MaxLengthProperty); }
            set { SetValue(MaxLengthProperty, value); }
        }

        /// <summary><see cref="Password"/> 变化后触发（键入、代码赋值、清空都会）。</summary>
        public event EventHandler PasswordChanged;

        /// <summary>是否在右侧显示眼睛按钮，用来切换明文 / 掩码。</summary>
        [Category("Fluent UI")]
        [Description("是否显示用于切换明文显示的按钮。")]
        public static readonly DependencyProperty ShowRevealButtonProperty = DependencyProperty.Register(
            "ShowRevealButton",
            typeof(bool),
            typeof(FluentPasswordBox),
            new PropertyMetadata(true));

        public bool ShowRevealButton
        {
            get { return (bool)GetValue(ShowRevealButtonProperty); }
            set { SetValue(ShowRevealButtonProperty, value); }
        }

        /// <summary>密码是否以明文显示。点眼睛按钮切换，也可双向绑定。</summary>
        [Category("Fluent UI")]
        [Description("True 时明文显示密码；切换只换显示方式，Password 内容不变。")]
        public static readonly DependencyProperty IsPasswordRevealedProperty = DependencyProperty.Register(
            "IsPasswordRevealed",
            typeof(bool),
            typeof(FluentPasswordBox),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsPasswordRevealedChanged));

        public bool IsPasswordRevealed
        {
            get { return (bool)GetValue(IsPasswordRevealedProperty); }
            set { SetValue(IsPasswordRevealedProperty, value); }
        }

        /// <summary>清空密码并把焦点交给内部输入框。</summary>
        public void Clear()
        {
            Password = string.Empty;
        }

        /// <summary>把键盘焦点交给当前可见的内部编辑框，返回是否成功。</summary>
        public bool MoveFocusToText()
        {
            if (IsPasswordRevealed && _revealBox != null)
            {
                return _revealBox.Focus();
            }

            PasswordBox inner = _innerBox;
            if (inner == null)
            {
                return false;
            }

            return inner.Focus();
        }

        [Category("Fluent UI")]
        [Description("占位文字。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentPasswordBox),
            new PropertyMetadata(string.Empty));

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("输入框左侧的图标。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentPasswordBox),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("输入框圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentPasswordBox),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            PasswordBox inner = GetTemplateChild(PartPasswordBox) as PasswordBox;
            _revealBox = GetTemplateChild(PartRevealBox) as TextBox;
            if (ReferenceEquals(inner, _innerBox))
            {
                return;
            }

            if (_innerBox != null)
            {
                _innerBox.PasswordChanged -= OnInnerPasswordChanged;
            }

            _innerBox = inner;
            if (_innerBox == null)
            {
                return;
            }

            _innerBox.PasswordChanged += OnInnerPasswordChanged;
            _innerBox.MaxLength = MaxLength;
            _innerBox.Password = Password ?? string.Empty;
            SetValue(HasPasswordPropertyKey, _innerBox.Password.Length > 0);
        }

        private PasswordBox _innerBox;
        private TextBox _revealBox;
        private bool _syncingPassword;

        private static void OnIsPasswordRevealedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPasswordBox box = (FluentPasswordBox)d;
            bool revealed = (bool)e.NewValue;

            // 显隐由样式触发器负责，代码只管把键盘焦点带到切换后可见的那个编辑框；
            // 触发器要等这一轮布局走完才生效，所以焦点也得排到 Input 优先级上。
            bool hadFocus = revealed
                ? (box._innerBox != null && box._innerBox.IsKeyboardFocused)
                : (box._revealBox != null && box._revealBox.IsKeyboardFocused);
            if (!hadFocus)
            {
                return;
            }

            box.Dispatcher.BeginInvoke(new Action(delegate
            {
                if (revealed)
                {
                    if (box._revealBox != null)
                    {
                        box._revealBox.Focus();
                    }
                }
                else if (box._innerBox != null)
                {
                    box._innerBox.Focus();
                }
            }), DispatcherPriority.Input);
        }

        private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPasswordBox box = (FluentPasswordBox)d;
            if (box._syncingPassword)
            {
                return;
            }

            box.SyncFromOuter((string)e.NewValue);
        }

        /// <summary>原生密码框不接受负长度（会直接抛异常），按「不限制」的 0 处理。</summary>
        private static object CoerceMaxLength(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 0 ? 0 : value;
        }

        private static void OnMaxLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPasswordBox box = (FluentPasswordBox)d;
            if (box._innerBox != null)
            {
                box._innerBox.MaxLength = (int)e.NewValue;
            }
        }

        private void SyncFromOuter(string password)
        {
            _syncingPassword = true;
            try
            {
                string value = password ?? string.Empty;
                if (_innerBox != null && _innerBox.Password != value)
                {
                    _innerBox.Password = value;
                }

                SetValue(HasPasswordPropertyKey, value.Length > 0);
            }
            finally
            {
                _syncingPassword = false;
            }

            RaisePasswordChanged();
        }

        private void OnInnerPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_syncingPassword)
            {
                return;
            }

            _syncingPassword = true;
            try
            {
                string value = _innerBox.Password;
                SetCurrentValue(PasswordProperty, value);
                SetValue(HasPasswordPropertyKey, value.Length > 0);
            }
            finally
            {
                _syncingPassword = false;
            }

            RaisePasswordChanged();
        }

        private void RaisePasswordChanged()
        {
            EventHandler handler = PasswordChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
