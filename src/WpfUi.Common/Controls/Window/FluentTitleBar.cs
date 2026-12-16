using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 全屏宽标题栏：图标 + 标题 + 前 / 后插槽 + 帮助键与系统三键。
    /// 需配合 <see cref="FluentWindow.ExtendsContentIntoTitleBar"/> 使用；
    /// 拖动、双击最大化由窗口的 <c>WindowChrome</c> 负责，按钮区自动排除在命中测试之外。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 标题栏，自带最小化 / 最大化 / 关闭按钮。")]
    [Category("Fluent UI")]
    [TemplatePart(Name = "PART_CaptionButtons", Type = typeof(Panel))]
    public class FluentTitleBar : Control
    {
        /// <summary>Fluent 标题栏标准高度（DIP），与 WinformUi 的 48 对齐。</summary>
        public const double DefaultHeight = 48;

        /// <summary>单个标题栏按钮的宽度，对齐 WinformUi 的 46。</summary>
        public const double ButtonWidth = 46;

        private Panel _captionHost;

        static FluentTitleBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentTitleBar), new FrameworkPropertyMetadata(typeof(FluentTitleBar)));
            HeightProperty.OverrideMetadata(typeof(FluentTitleBar), new FrameworkPropertyMetadata(DefaultHeight));
        }

        public FluentTitleBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SetResourceReference(ForegroundProperty, "TextFillPrimaryBrush");
        }

        /// <summary>标题文字。留空则取所属窗口的 <see cref="Window.Title"/>。</summary>
        [Category("Fluent UI")]
        [Description("为空时自动跟随窗口标题。")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title",
            typeof(string),
            typeof(FluentTitleBar),
            new PropertyMetadata(string.Empty, OnTitleChanged));

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        /// <summary>标题栏图标。为空时取所属窗口的 <see cref="Window.Icon"/>。可直接赋值 Symbol 枚举。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentTitleBar),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>是否显示帮助按钮（对应 WinformUi 的 ShowHelpButton）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        public static readonly DependencyProperty ShowHelpButtonProperty = DependencyProperty.Register(
            "ShowHelpButton",
            typeof(bool),
            typeof(FluentTitleBar),
            new PropertyMetadata(false, OnShowHelpButtonChanged));

        public bool ShowHelpButton
        {
            get { return (bool)GetValue(ShowHelpButtonProperty); }
            set { SetValue(ShowHelpButtonProperty, value); }
        }

        /// <summary>标题左侧的自定义内容（返回按钮、面包屑等）。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty LeadingContentProperty = DependencyProperty.Register(
            "LeadingContent",
            typeof(UIElement),
            typeof(FluentTitleBar));

        public UIElement LeadingContent
        {
            get { return (UIElement)GetValue(LeadingContentProperty); }
            set { SetValue(LeadingContentProperty, value); }
        }

        /// <summary>标题栏按钮左侧的自定义内容（搜索、设置等）。</summary>
        [Category("Fluent UI")]
        public static readonly DependencyProperty TrailingContentProperty = DependencyProperty.Register(
            "TrailingContent",
            typeof(UIElement),
            typeof(FluentTitleBar));

        public UIElement TrailingContent
        {
            get { return (UIElement)GetValue(TrailingContentProperty); }
            set { SetValue(TrailingContentProperty, value); }
        }

        /// <summary>点击帮助按钮。</summary>
        public event EventHandler HelpButtonClick;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // OnApplyTemplate 可能重复执行，手柄不先摘就会在同一个宿主上叠好几层
            if (_captionHost != null)
            {
                _captionHost.Loaded -= OnCaptionHostLoaded;
            }

            _captionHost = GetTemplateChild("PART_CaptionButtons") as Panel;
            if (_captionHost != null)
            {
                _captionHost.Loaded += OnCaptionHostLoaded;
                SyncCaptionButtons();
            }

            UpdateTitleFromWindow();
        }

        private void OnCaptionHostLoaded(object sender, RoutedEventArgs e)
        {
            SyncCaptionButtons();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);

            // 双击空白区域切换最大化 / 还原，和系统标题栏一致
            if (e.ClickCount == 2)
            {
                Window window = Window.GetWindow(this);
                if (window != null && window.ResizeMode != ResizeMode.NoResize)
                {
                    window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                    e.Handled = true;
                }
            }
        }

        /// <summary>供模板内的帮助按钮调用。</summary>
        internal void RaiseHelpButtonClick()
        {
            EventHandler handler = HelpButtonClick;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 按窗口的 <see cref="Window.ResizeMode"/> 决定放哪些按钮，规则与 WPF 原生标题栏一致：
        /// NoResize 只剩关闭，CanMinimize 去掉最大化。放在 Loaded 而不是构造期，
        /// 因为此时才能通过 <see cref="Window.GetWindow"/> 拿到宿主窗口。
        /// </summary>
        private void SyncCaptionButtons()
        {
            if (_captionHost == null)
            {
                return;
            }

            Window window = Window.GetWindow(this);
            _captionHost.Children.Clear();

            if (ShowHelpButton)
            {
                FluentCaptionButton help = CreateButton(CaptionAction.Help);
                help.Click += delegate { RaiseHelpButtonClick(); };
                _captionHost.Children.Add(help);
            }

            ResizeMode mode = window == null ? ResizeMode.CanResize : window.ResizeMode;
            bool showMinimize = mode == ResizeMode.CanMinimize || mode == ResizeMode.CanResize || mode == ResizeMode.CanResizeWithGrip;
            bool showMaximize = mode == ResizeMode.CanResize || mode == ResizeMode.CanResizeWithGrip;

            if (showMinimize)
            {
                _captionHost.Children.Add(CreateButton(CaptionAction.Minimize));
            }

            if (showMaximize)
            {
                _captionHost.Children.Add(CreateButton(CaptionAction.Maximize));
            }

            _captionHost.Children.Add(CreateButton(CaptionAction.Close));
        }

        private static FluentCaptionButton CreateButton(CaptionAction action)
        {
            var button = new FluentCaptionButton
            {
                Action = action,
                Width = ButtonWidth,
                Height = 32
            };

            // 入树之后才能定位宿主窗口，进而订阅窗口状态以切换「最大化 / 还原」图标
            button.Loaded += delegate { button.Link(Window.GetWindow(button)); };
            return button;
        }

        private static void OnShowHelpButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentTitleBar)d).SyncCaptionButtons();
        }

        private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 显式清空时回落到窗口标题
            if (string.IsNullOrEmpty((string)e.NewValue))
            {
                ((FluentTitleBar)d).UpdateTitleFromWindow();
            }
        }

        private void UpdateTitleFromWindow()
        {
            if (!string.IsNullOrEmpty(Title))
            {
                return;
            }

            Window window = Window.GetWindow(this);
            if (window != null && !string.IsNullOrEmpty(window.Title))
            {
                SetCurrentValue(TitleProperty, window.Title);
            }
        }
    }
}
