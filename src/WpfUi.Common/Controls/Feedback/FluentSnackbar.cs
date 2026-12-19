using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 消息条：贴在窗口底部居中的临时通知，可选一个操作按钮，超时自动消失。
    /// 对应 WinformUi 的 <c>FluentSnackbar</c>；浮层改用 <see cref="Popup"/> 承载，
    /// 不再往宿主窗口的控件树里塞东西。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 消息条，Timeout 毫秒后自动隐藏并触发 Hidden。")]
    public class FluentSnackbar : Control
    {
        /// <summary>默认宽度（WinformUi 同款 420）。</summary>
        public const double DefaultWidth = 420;

        /// <summary>默认高度。</summary>
        public const double DefaultHeight = 56;

        /// <summary>距窗口底边的间隙。</summary>
        public const double BottomGap = 16;

        /// <summary>自动隐藏的最小时长，防止 0 值把消息条闪掉。</summary>
        public const int MinTimeout = 500;

        private readonly DispatcherTimer _timer;
        private Popup _popup;
        private Window _owner;

        static FluentSnackbar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentSnackbar), new FrameworkPropertyMetadata(typeof(FluentSnackbar)));
        }

        public FluentSnackbar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(4000) };
            _timer.Tick += delegate { HideSnackbar(); };
        }

        /// <summary>标题（强体），与正文同时出现时各占一行。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title",
            typeof(string),
            typeof(FluentSnackbar),
            new PropertyMetadata(string.Empty));

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        /// <summary>正文。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
            "Message",
            typeof(string),
            typeof(FluentSnackbar),
            new PropertyMetadata(string.Empty));

        public string Message
        {
            get { return (string)GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        /// <summary>右侧操作按钮文字，留空则不显示按钮。</summary>
        [Category("Fluent UI")]
        [DefaultValue("")]
        public static readonly DependencyProperty ActionTextProperty = DependencyProperty.Register(
            "ActionText",
            typeof(string),
            typeof(FluentSnackbar),
            new FrameworkPropertyMetadata(string.Empty, OnActionTextChanged));

        public string ActionText
        {
            get { return (string)GetValue(ActionTextProperty); }
            set { SetValue(ActionTextProperty, value); }
        }

        /// <summary>自动隐藏前的停留毫秒数，下限 <see cref="MinTimeout"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(4000)]
        public int Timeout
        {
            get { return (int)_timer.Interval.TotalMilliseconds; }
            set { _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(MinTimeout, value)); }
        }

        /// <summary>是否正在显示。</summary>
        [Browsable(false)]
        public bool IsOpen
        {
            get { return _popup != null ? _popup.IsOpen : Visibility == Visibility.Visible; }
        }

        /// <summary>点击操作按钮时触发；与 WinformUi 一致，不会自动关闭消息条。</summary>
        [Category("Fluent UI")]
        public event EventHandler ActionClick;

        /// <summary>消息条隐藏后触发。</summary>
        [Category("Fluent UI")]
        public event EventHandler Hidden;

        private ButtonBase _actionButton;

        private static void OnActionTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentSnackbar)d).InvalidateMeasure();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_actionButton != null)
            {
                _actionButton.Click -= OnActionButtonClick;
            }

            _actionButton = GetTemplateChild("PART_ActionButton") as ButtonBase;
            if (_actionButton != null)
            {
                _actionButton.Click += OnActionButtonClick;
            }
        }

        private void OnActionButtonClick(object sender, RoutedEventArgs e)
        {
            ActionClick?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>就地显示（消息条已在布局里时用它，只切可见性并计时）。</summary>
        public void ShowSnackbar()
        {
            if (_popup != null)
            {
                _popup.IsOpen = true;
            }
            else
            {
                SetCurrentValue(VisibilityProperty, Visibility.Visible);
            }

            RestartTimer();
        }

        /// <summary>在指定窗口底部居中浮出。</summary>
        public void ShowSnackbar(Window owner)
        {
            if (owner == null)
            {
                ShowSnackbar();
                return;
            }

            EnsurePopup(owner);

            // Popup 的子元素默认折叠（样式给的初始态），不显出来浮层就是一片空白
            SetCurrentValue(VisibilityProperty, Visibility.Visible);
            _popup.IsOpen = true;
            RestartTimer();
        }

        /// <summary>立即隐藏并触发 <see cref="Hidden"/>。</summary>
        public void HideSnackbar()
        {
            _timer.Stop();

            if (_popup != null)
            {
                _popup.IsOpen = false;
            }

            SetCurrentValue(VisibilityProperty, Visibility.Collapsed);
            Hidden?.Invoke(this, EventArgs.Empty);
        }

        private void RestartTimer()
        {
            _timer.Stop();
            _timer.Start();
        }

        private void EnsurePopup(Window owner)
        {
            if (_popup != null && !ReferenceEquals(_popup.PlacementTarget, owner))
            {
                ClosePopup();
            }

            if (_popup != null)
            {
                return;
            }

            _popup = new Popup
            {
                Child = this,
                PlacementTarget = owner,
                Placement = PlacementMode.Relative,
                AllowsTransparency = true,
                StaysOpen = true,
                Focusable = false
            };

            _owner = owner;
            _popup.Opened += delegate { UpdateOffsets(); };
            // 浮层位置是算出来的偏移，所以本控件与宿主的尺寸变化都要重算：
            // 蓝本靠 Anchor=Bottom 天然跟随，显示期间宿主窗口改大小我们得自己贴回底部居中
            SizeChanged += OnOffsetTriggerChanged;
            owner.SizeChanged += OnOffsetTriggerChanged;
        }

        private void OnOffsetTriggerChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateOffsets();
        }

        private void ClosePopup()
        {
            if (_popup == null)
            {
                return;
            }

            // 挂钩与摘钩对称：EnsurePopup 每重建一次浮层就会多挂一个 SizeChanged 处理器
            SizeChanged -= OnOffsetTriggerChanged;
            if (_owner != null)
            {
                _owner.SizeChanged -= OnOffsetTriggerChanged;
                _owner = null;
            }

            _timer.Stop();
            _popup.IsOpen = false;
            _popup.Child = null;
            _popup = null;
        }

        /// <summary>浮层相对窗口左上角定位，因此每次都要按当前尺寸重算居中与底部间隙。</summary>
        private void UpdateOffsets()
        {
            if (_popup == null || _popup.PlacementTarget == null)
            {
                return;
            }

            // PlacementTarget 的声明类型是 UIElement，取尺寸要回到 FrameworkElement
            FrameworkElement target = _popup.PlacementTarget as FrameworkElement;
            if (target == null)
            {
                return;
            }

            double width = ActualWidth > 0 ? ActualWidth : DefaultWidth;
            double height = ActualHeight > 0 ? ActualHeight : DefaultHeight;

            _popup.HorizontalOffset = Math.Max(0, (target.ActualWidth - width) / 2);
            _popup.VerticalOffset = Math.Max(0, target.ActualHeight - height - BottomGap);
        }

        /// <summary>
        /// 在窗口底部浮出一条消息条；隐藏后浮层自动拆掉。
        /// 对应 WinformUi 的静态 <c>Show</c>，只是不再需要把控件加进宿主窗口的子控件集合。
        /// </summary>
        public static FluentSnackbar Show(Window owner, string title, string message, string actionText = null)
        {
            var snackbar = new FluentSnackbar
            {
                Title = title,
                Message = message,
                ActionText = actionText ?? string.Empty
            };

            snackbar.Hidden += delegate { snackbar.ClosePopup(); };

            snackbar.ShowSnackbar(owner);
            return snackbar;
        }
    }
}
