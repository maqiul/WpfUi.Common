using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>内容对话框的用户选择。</summary>
    public enum FluentContentDialogResult
    {
        /// <summary>未选择。</summary>
        None,
        /// <summary>主按钮。</summary>
        Primary,
        /// <summary>次按钮。</summary>
        Secondary,
        /// <summary>关闭按钮或点击遮罩 / Esc。</summary>
        Close
    }

    /// <summary>
    /// Fluent 内容对话框：在宿主窗口内加一层半透明遮罩，中间浮出对话框表面，
    /// 最多三个底部按钮。对应 WinformUi 的 <c>FluentContentDialog</c>。
    /// 遮罩直接用 <c>SmokeFillDefault</c> 的半透明画刷，无需像 GDI+ 那样预先与底色混合。
    /// </summary>
    [ToolboxItem(false)]
    public class FluentContentDialog : ContentControl
    {
        /// <summary>对话框最大宽度（WinformUi 同款 520）。</summary>
        public const double MaxDialogWidth = 520;

        /// <summary>底部按钮区高度。</summary>
        public const double FooterHeight = 64;

        /// <summary>按钮宽度。</summary>
        public const double DialogButtonWidth = 130;

        /// <summary>按钮高度。</summary>
        public const double DialogButtonHeight = 32;

        private WindowOverlayHost _host;
        private Border _smoke;
        private FluentButton _primary;
        private FluentButton _secondary;
        private FluentButton _close;
        private Window _owner;
        private IInputElement _focusedBefore;

        static FluentContentDialog()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentContentDialog), new FrameworkPropertyMetadata(typeof(FluentContentDialog)));
        }

        /// <summary>构造内容对话框，此时尚未显示。</summary>
        public FluentContentDialog()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = true;
        }

        /// <summary>标题。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title",
            typeof(string),
            typeof(FluentContentDialog),
            new PropertyMetadata(string.Empty));

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        /// <summary>主按钮文字，留空则不显示该按钮。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty PrimaryButtonTextProperty = DependencyProperty.Register(
            "PrimaryButtonText",
            typeof(string),
            typeof(FluentContentDialog),
            new PropertyMetadata(string.Empty, OnButtonTextChanged));

        public string PrimaryButtonText
        {
            get { return (string)GetValue(PrimaryButtonTextProperty); }
            set { SetValue(PrimaryButtonTextProperty, value); }
        }

        /// <summary>次按钮文字，留空则不显示该按钮。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty SecondaryButtonTextProperty = DependencyProperty.Register(
            "SecondaryButtonText",
            typeof(string),
            typeof(FluentContentDialog),
            new PropertyMetadata(string.Empty, OnButtonTextChanged));

        public string SecondaryButtonText
        {
            get { return (string)GetValue(SecondaryButtonTextProperty); }
            set { SetValue(SecondaryButtonTextProperty, value); }
        }

        /// <summary>
        /// 关闭按钮文字。默认随宿主 UI 文化取词：中文 <c>关闭</c>、其余 <c>Close</c>（蓝本固定写 <c>Close</c>），
        /// 取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("关闭按钮的文字，默认随宿主 UI 文化取词（中文「关闭」/其余「Close」）。")]
        public static readonly DependencyProperty CloseButtonTextProperty = DependencyProperty.Register(
            "CloseButtonText",
            typeof(string),
            typeof(FluentContentDialog),
            new PropertyMetadata(UiText.Get("Close"), OnButtonTextChanged));

        public string CloseButtonText
        {
            get { return (string)GetValue(CloseButtonTextProperty); }
            set { SetValue(CloseButtonTextProperty, value); }
        }

        /// <summary>本次显示的结果。</summary>
        [Browsable(false)]
        public FluentContentDialogResult Result { get; private set; }

        /// <summary>是否正在显示。</summary>
        [Browsable(false)]
        public bool IsOpen
        {
            get { return _host != null; }
        }

        /// <summary>点击主按钮时触发，随后自动关闭。</summary>
        [Category("Fluent UI")]
        public event EventHandler PrimaryButtonClick;

        /// <summary>点击次按钮时触发，随后自动关闭。</summary>
        [Category("Fluent UI")]
        public event EventHandler SecondaryButtonClick;

        /// <summary>点击关闭按钮、点遮罩或按 Esc 时触发，随后自动关闭。</summary>
        [Category("Fluent UI")]
        public event EventHandler CloseButtonClick;

        /// <summary>对话框收起后触发。</summary>
        [Category("Fluent UI")]
        public event EventHandler Closed;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_primary != null)
            {
                _primary.Click -= OnPrimaryClick;
            }

            if (_secondary != null)
            {
                _secondary.Click -= OnSecondaryClick;
            }

            if (_close != null)
            {
                _close.Click -= OnCloseClick;
            }

            _primary = GetTemplateChild("PART_PrimaryButton") as FluentButton;
            _secondary = GetTemplateChild("PART_SecondaryButton") as FluentButton;
            _close = GetTemplateChild("PART_CloseButton") as FluentButton;

            if (_primary != null)
            {
                _primary.Click += OnPrimaryClick;
            }

            if (_secondary != null)
            {
                _secondary.Click += OnSecondaryClick;
            }

            if (_close != null)
            {
                _close.Click += OnCloseClick;
            }

            // 模板可能是 Show 之后才套上的，可见性要在这里补一次
            UpdateButtonVisibility();
        }

        private void OnPrimaryClick(object sender, RoutedEventArgs e)
        {
            Result = FluentContentDialogResult.Primary;
            PrimaryButtonClick?.Invoke(this, EventArgs.Empty);
            Close();
        }

        private void OnSecondaryClick(object sender, RoutedEventArgs e)
        {
            Result = FluentContentDialogResult.Secondary;
            SecondaryButtonClick?.Invoke(this, EventArgs.Empty);
            Close();
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            CloseWithCancel();
        }

        /// <summary>在指定窗口内浮出对话框（非阻塞，用 <see cref="Closed"/> 收尾）。</summary>
        public void Show(Window owner)
        {
            if (_host != null || owner == null)
            {
                return;
            }

            Result = FluentContentDialogResult.None;
            _host = new WindowOverlayHost(owner);
            _owner = owner;
            _focusedBefore = Keyboard.FocusedElement;

            _smoke = new Border();
            _smoke.SetResourceReference(Border.BackgroundProperty, "SmokeFillDefaultBrush");
            _smoke.MouseLeftButtonUp += delegate { CloseWithCancel(); };

            // 遮罩只压住可视内容不够，键盘也得收进来：挂宿主窗口的 PreviewKeyDown，
            // 与 FluentDrawer 同款拦截，焦点落在哪一节都按得到 Esc。
            owner.PreviewKeyDown += OnOwnerPreviewKeyDown;
            owner.Closed -= OnOwnerClosed;
            owner.Closed += OnOwnerClosed;

            double width = Math.Min(MaxDialogWidth, Math.Max(240, owner.ActualWidth - 48));
            Width = width;
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;

            _host.Attach(_smoke, this);
            UpdateButtonVisibility();
            Dispatcher.BeginInvoke(new Action(FocusFirstVisibleButton), System.Windows.Threading.DispatcherPriority.Input);
        }

        /// <summary>
        /// 焦点交给第一个真有文字的按钮：文字为空的按钮被 <see cref="UpdateButtonVisibility"/> 整块折叠，
        /// 而折叠元素拿不到焦点——直接点主按钮会让焦点留在宿主，对话框自己收不到按键。
        /// 三个按钮都没文字时焦点落在对话框表面。
        /// </summary>
        private void FocusFirstVisibleButton()
        {
            if (FocusIfVisible(_primary) || FocusIfVisible(_secondary) || FocusIfVisible(_close))
            {
                return;
            }

            Focus();
        }

        private static bool FocusIfVisible(FluentButton button)
        {
            return button != null && button.Visibility == Visibility.Visible && button.Focus();
        }

        private void OnOwnerPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _host != null)
            {
                e.Handled = true;
                CloseWithCancel();
            }
        }

        /// <summary>宿主窗口收尾时先自行收起：遮罩是塞进宿主内容的，等宿主销毁就没人还原它了。</summary>
        private void OnOwnerClosed(object sender, EventArgs e)
        {
            Close();
        }

        private void CloseWithCancel()
        {
            Result = FluentContentDialogResult.Close;
            CloseButtonClick?.Invoke(this, EventArgs.Empty);
            Close();
        }

        /// <summary>收起对话框并还原窗口原本的内容。</summary>
        public void Close()
        {
            if (_host == null)
            {
                return;
            }

            Window owner = _owner;
            IInputElement restore = _focusedBefore;
            _owner = null;
            _focusedBefore = null;

            if (owner != null)
            {
                owner.PreviewKeyDown -= OnOwnerPreviewKeyDown;
                owner.Closed -= OnOwnerClosed;
            }

            _host.Detach();
            if (_smoke != null)
            {
                _smoke.Child = null;
                _smoke = null;
            }

            _host = null;

            // 遮罩期间焦点在对话框这一层，收起后归还给宿主里原先打字的元素（蓝本 Close 的 _focusedBefore.Select）
            UIElement element = restore as UIElement;
            if (element != null && element.IsVisible)
            {
                element.Focus();
            }

            Closed?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!e.Handled && e.Key == Key.Escape && _host != null)
            {
                e.Handled = true;
                CloseWithCancel();
            }
        }

        private static void OnButtonTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentContentDialog)d).UpdateButtonVisibility();
        }

        /// <summary>文字为空的按钮整块收起，避免留下空隙。</summary>
        private void UpdateButtonVisibility()
        {
            ApplyVisibility(_primary, PrimaryButtonText);
            ApplyVisibility(_secondary, SecondaryButtonText);
            ApplyVisibility(_close, CloseButtonText);
        }

        private static void ApplyVisibility(FluentButton button, string text)
        {
            if (button != null)
            {
                button.SetCurrentValue(VisibilityProperty, string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible);
            }
        }
    }
}
