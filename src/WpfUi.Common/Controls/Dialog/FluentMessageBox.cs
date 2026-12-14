using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>消息框按钮组合，对应 WinformUi 使用的 <c>MessageBoxButtons</c>。</summary>
    public enum FluentMessageBoxButtons
    {
        /// <summary>仅确定。</summary>
        OK,
        /// <summary>确定 + 取消。</summary>
        OKCancel,
        /// <summary>是 + 否。</summary>
        YesNo,
        /// <summary>是 + 否 + 取消。</summary>
        YesNoCancel,
        /// <summary>重试 + 取消。</summary>
        RetryCancel,
        /// <summary>中止 + 重试 + 忽略。</summary>
        AbortRetryIgnore
    }

    /// <summary>消息框图标，对应 WinformUi 使用的 <c>MessageBoxIcon</c>。</summary>
    public enum FluentMessageBoxIcon
    {
        /// <summary>不显示图标。</summary>
        None,
        /// <summary>提示（信息）。</summary>
        Information,
        /// <summary>警告。</summary>
        Warning,
        /// <summary>错误。</summary>
        Error,
        /// <summary>询问。</summary>
        Question
    }

    /// <summary>
    /// 消息框返回值。WPF 自带的 <c>MessageBoxResult</c> 没有 Abort / Retry / Ignore，
    /// 而 WinformUi 的消息框要支持这两组按钮，因此在本库内自定义一份完整取值。
    /// </summary>
    public enum FluentMessageBoxResult
    {
        /// <summary>未选择。</summary>
        None,
        /// <summary>确定。</summary>
        OK,
        /// <summary>取消。</summary>
        Cancel,
        /// <summary>是。</summary>
        Yes,
        /// <summary>否。</summary>
        No,
        /// <summary>重试。</summary>
        Retry,
        /// <summary>中止。</summary>
        Abort,
        /// <summary>忽略。</summary>
        Ignore
    }

    /// <summary>
    /// Fluent 风格消息框：无边框圆角窗口 + 严重级别字形 + 标题 / 正文 + 底部按钮。
    /// 对应 WinformUi 的 <c>FluentMessageBox</c>，返回值用本库的
    /// <see cref="FluentMessageBoxResult"/>（WPF 自带的取值没有 Abort / Retry / Ignore）。
    /// </summary>
    public static class FluentMessageBox
    {
        /// <summary>卡片宽度，与 WinformUi 的 440 一致。</summary>
        public const double DialogWidth = 440;

        /// <summary>按钮宽度。</summary>
        public const double ButtonWidth = 110;

        /// <summary>按钮高度。</summary>
        public const double ButtonHeight = 32;

        /// <summary>阴影留白：卡片外边距，让投影不被窗口边界裁掉。</summary>
        public const double ShadowPadding = 12;

        /// <summary>底部按钮区高度（WinformUi 同款 64）。</summary>
        public const double FooterHeight = 64;

        /// <summary>卡片外的投影留白，供模板直接引用。</summary>
        public static readonly Thickness ShadowThickness = new Thickness(ShadowPadding);

        /// <summary>只显示正文。</summary>
        public static FluentMessageBoxResult Show(string text)
        {
            return Show(null, text, string.Empty, FluentMessageBoxButtons.OK, FluentMessageBoxIcon.None);
        }

        /// <summary>带标题的正文。</summary>
        public static FluentMessageBoxResult Show(string text, string title)
        {
            return Show(null, text, title, FluentMessageBoxButtons.OK, FluentMessageBoxIcon.None);
        }

        /// <summary>完整参数：标题、按钮组合与图标。</summary>
        public static FluentMessageBoxResult Show(string text, string title, FluentMessageBoxButtons buttons, FluentMessageBoxIcon icon)
        {
            return Show(null, text, title, buttons, icon);
        }

        /// <summary>以指定窗口为父级弹出模态消息框。</summary>
        public static FluentMessageBoxResult Show(Window owner, string text, string title, FluentMessageBoxButtons buttons, FluentMessageBoxIcon icon)
        {
            var dialog = new FluentMessageBoxWindow
            {
                Text = text ?? string.Empty,
                Heading = title ?? string.Empty,
                Buttons = buttons,
                Severity = icon
            };

            try
            {
                return dialog.ShowDialog(owner);
            }
            finally
            {
                if (dialog.IsVisible)
                {
                    dialog.Close();
                }
            }
        }
    }

    /// <summary>
    /// 消息框窗口本体。单独暴露出来便于在自定义流程里复用（例如按钮文字需要本地化时
    /// 直接改 <see cref="ButtonContent"/>），常规场景用 <see cref="FluentMessageBox.Show(string)"/> 即可。
    /// </summary>
    [ToolboxItem(false)]
    public class FluentMessageBoxWindow : Window
    {
        private StackPanel _buttonHost;
        private bool _modal;

        static FluentMessageBoxWindow()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentMessageBoxWindow), new FrameworkPropertyMetadata(typeof(FluentMessageBoxWindow)));
        }

        /// <summary>构造一个无边框、自动按内容取高的消息框窗口。</summary>
        public FluentMessageBoxWindow()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Background = System.Windows.Media.Brushes.Transparent;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Focusable = false;
            UseLayoutRounding = true;
        }

        /// <summary>正文。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(FluentMessageBoxWindow),
            new PropertyMetadata(string.Empty));

        public string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        /// <summary>标题；留空且图标为 <see cref="FluentMessageBoxIcon.None"/> 时整行头部收起。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty HeadingProperty = DependencyProperty.Register(
            "Heading",
            typeof(string),
            typeof(FluentMessageBoxWindow),
            new PropertyMetadata(string.Empty));

        public string Heading
        {
            get { return (string)GetValue(HeadingProperty); }
            set { SetValue(HeadingProperty, value); }
        }

        /// <summary>按钮组合。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentMessageBoxButtons.OK)]
        public static readonly DependencyProperty ButtonsProperty = DependencyProperty.Register(
            "Buttons",
            typeof(FluentMessageBoxButtons),
            typeof(FluentMessageBoxWindow),
            new PropertyMetadata(FluentMessageBoxButtons.OK, OnButtonsChanged));

        public FluentMessageBoxButtons Buttons
        {
            get { return (FluentMessageBoxButtons)GetValue(ButtonsProperty); }
            set { SetValue(ButtonsProperty, value); }
        }

        /// <summary>图标（<c>Window.Icon</c> 已被占用，故命名沿用信息条的 Severity）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentMessageBoxIcon.None)]
        public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(
            "Severity",
            typeof(FluentMessageBoxIcon),
            typeof(FluentMessageBoxWindow),
            new PropertyMetadata(FluentMessageBoxIcon.None));

        public FluentMessageBoxIcon Severity
        {
            get { return (FluentMessageBoxIcon)GetValue(SeverityProperty); }
            set { SetValue(SeverityProperty, value); }
        }

        /// <summary>用户的选择结果。</summary>
        [Browsable(false)]
        public FluentMessageBoxResult Result { get; private set; }

        private static void OnButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 模板还没套上时先记下，OnApplyTemplate 里会再建一次
            ((FluentMessageBoxWindow)d).BuildButtons();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _buttonHost = GetTemplateChild("PART_Buttons") as StackPanel;
            BuildButtons();
        }

        /// <summary>
        /// 按钮文字提供方：返回显示文本，参数为内置英文标签与对应结果。
        /// 置空则按宿主 UI 文化取词（见 <see cref="UiText"/>）。
        /// 传给委托的一律是英文原词，不受文化影响。
        /// </summary>
        [Browsable(false)]
        public ButtonContentProvider ButtonContent { get; set; }

        /// <summary>按当前 <see cref="Buttons"/> 重建底部按钮。</summary>
        private void BuildButtons()
        {
            if (_buttonHost == null)
            {
                return;
            }

            _buttonHost.Children.Clear();
            foreach (FluentButton button in CreateButtons(Buttons))
            {
                _buttonHost.Children.Add(button);
            }
        }

        private System.Collections.Generic.List<FluentButton> CreateButtons(FluentMessageBoxButtons buttons)
        {
            var list = new System.Collections.Generic.List<FluentButton>();
            switch (buttons)
            {
                case FluentMessageBoxButtons.OKCancel:
                    list.Add(MakeButton("OK", FluentMessageBoxResult.OK, true, false));
                    list.Add(MakeButton("Cancel", FluentMessageBoxResult.Cancel, false, true));
                    break;
                case FluentMessageBoxButtons.YesNo:
                    list.Add(MakeButton("Yes", FluentMessageBoxResult.Yes, true, false));
                    list.Add(MakeButton("No", FluentMessageBoxResult.No, false, false));
                    break;
                case FluentMessageBoxButtons.YesNoCancel:
                    list.Add(MakeButton("Yes", FluentMessageBoxResult.Yes, true, false));
                    list.Add(MakeButton("No", FluentMessageBoxResult.No, false, false));
                    list.Add(MakeButton("Cancel", FluentMessageBoxResult.Cancel, false, true));
                    break;
                case FluentMessageBoxButtons.RetryCancel:
                    list.Add(MakeButton("Retry", FluentMessageBoxResult.Retry, true, false));
                    list.Add(MakeButton("Cancel", FluentMessageBoxResult.Cancel, false, true));
                    break;
                case FluentMessageBoxButtons.AbortRetryIgnore:
                    list.Add(MakeButton("Abort", FluentMessageBoxResult.Abort, false, false));
                    list.Add(MakeButton("Retry", FluentMessageBoxResult.Retry, true, false));
                    list.Add(MakeButton("Ignore", FluentMessageBoxResult.Ignore, false, false));
                    break;
                default:
                    list.Add(MakeButton("OK", FluentMessageBoxResult.OK, true, false));
                    break;
            }

            return list;
        }

        private FluentButton MakeButton(string text, FluentMessageBoxResult result, bool primary, bool cancel)
        {
            // 委托拿到的始终是蓝本同字的英文标签；不给委托才按宿主文化取词
            var button = new FluentButton
            {
                Content = ButtonContent == null ? UiText.Get(text) : ButtonContent(text, result),
                Width = FluentMessageBox.ButtonWidth,
                Height = FluentMessageBox.ButtonHeight,
                MinHeight = FluentMessageBox.ButtonHeight,
                Margin = new Thickness(8, 0, 0, 0),
                Appearance = primary ? ControlAppearance.Primary : ControlAppearance.Secondary,
                IsDefault = primary,
                IsCancel = cancel,
                Tag = result
            };

            button.Click += OnButtonClick;
            return button;
        }

        private void OnButtonClick(object sender, RoutedEventArgs e)
        {
            var button = (ButtonBase)sender;
            Result = button.Tag is FluentMessageBoxResult ? (FluentMessageBoxResult)button.Tag : FluentMessageBoxResult.None;

            // 只有真正以模态方式弹出时才回写 DialogResult，否则 WPF 会抛异常
            if (_modal)
            {
                DialogResult = ToDialogResult(Result);
            }

            Close();
        }

        private static bool? ToDialogResult(FluentMessageBoxResult result)
        {
            switch (result)
            {
                case FluentMessageBoxResult.OK:
                case FluentMessageBoxResult.Yes:
                case FluentMessageBoxResult.Retry:
                case FluentMessageBoxResult.Ignore:
                    return true;
                case FluentMessageBoxResult.No:
                case FluentMessageBoxResult.Cancel:
                case FluentMessageBoxResult.Abort:
                    return false;
                default:
                    return null;
            }
        }

        /// <summary>以指定窗口为父级模态弹出；父级为空时居中于屏幕。</summary>
        public FluentMessageBoxResult ShowDialog(Window owner)
        {
            _modal = true;
            Result = FluentMessageBoxResult.None;
            if (owner != null && owner.IsLoaded && !ReferenceEquals(owner, this))
            {
                Owner = owner;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }

            ShowDialog();
            return Result;
        }

        /// <summary>消息框按钮文字提供方委托。</summary>
        public delegate string ButtonContentProvider(string defaultText, FluentMessageBoxResult result);
    }
}
