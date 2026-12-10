using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>标题栏按钮的职责，决定图标与点击行为。</summary>
    public enum CaptionAction
    {
        Minimize,
        Maximize,
        Restore,
        Close,
        Help
    }

    /// <summary>
    /// 标题栏三键（最小化 / 最大化 / 关闭）与帮助键：自绘外观、系统行为。
    /// 最大化键会监听窗口状态自动在「最大化 / 还原」图标之间切换。
    /// </summary>
    [ToolboxItem(false)]
    public class FluentCaptionButton : Button
    {
        private Window _linkedWindow;

        static FluentCaptionButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCaptionButton), new FrameworkPropertyMetadata(typeof(FluentCaptionButton)));
        }

        public FluentCaptionButton()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        [Category("Fluent UI")]
        [DefaultValue(CaptionAction.Minimize)]
        public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(
            "Action",
            typeof(CaptionAction),
            typeof(FluentCaptionButton),
            new PropertyMetadata(CaptionAction.Minimize, OnActionChanged));

        public CaptionAction Action
        {
            get { return (CaptionAction)GetValue(ActionProperty); }
            set { SetValue(ActionProperty, value); }
        }

        protected override void OnClick()
        {
            Window window = Window.GetWindow(this);
            if (window == null)
            {
                return;
            }

            switch (Action)
            {
                case CaptionAction.Minimize:
                    window.WindowState = WindowState.Minimized;
                    break;
                case CaptionAction.Maximize:
                    window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                    break;
                case CaptionAction.Restore:
                    window.WindowState = WindowState.Normal;
                    break;
                case CaptionAction.Close:
                    window.Close();
                    break;
            }

            base.OnClick();
        }

        private static void OnActionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FluentCaptionButton)d).UpdateMaximizeGlyph();
        }

        internal void Link(Window window)
        {
            if (ReferenceEquals(_linkedWindow, window))
            {
                return;
            }

            if (_linkedWindow != null)
            {
                _linkedWindow.StateChanged -= OnWindowStateChanged;
            }

            _linkedWindow = window;
            if (_linkedWindow != null)
            {
                _linkedWindow.StateChanged += OnWindowStateChanged;
            }

            UpdateMaximizeGlyph();
        }

        private void OnWindowStateChanged(object sender, EventArgs e)
        {
            UpdateMaximizeGlyph();
        }

        /// <summary>最大化状态下把图标换成「还原」，与系统标题栏行为一致。</summary>
        private void UpdateMaximizeGlyph()
        {
            if (Action != CaptionAction.Maximize)
            {
                SetCurrentValue(IconGlyphProperty, GlyphFor(Action));
                return;
            }

            bool maximized = _linkedWindow != null && _linkedWindow.WindowState == WindowState.Maximized;
            SetCurrentValue(IconGlyphProperty, GlyphFor(maximized ? CaptionAction.Restore : CaptionAction.Maximize));
        }

        /// <summary>Segoe Fluent Icons / Segoe MDL2 的系统窗口按钮码位。</summary>
        internal static string GlyphFor(CaptionAction action)
        {
            switch (action)
            {
                case CaptionAction.Minimize:
                    return "\uE921";
                case CaptionAction.Maximize:
                    return "\uE922";
                case CaptionAction.Restore:
                    return "\uE923";
                case CaptionAction.Close:
                    return "\uE8BB";
                default:
                    return "\uE897";
            }
        }

        public static readonly DependencyProperty IconGlyphProperty = DependencyProperty.Register(
            "IconGlyph",
            typeof(string),
            typeof(FluentCaptionButton),
            new PropertyMetadata(GlyphFor(CaptionAction.Minimize)));

        [Category("Fluent UI")]
        public string IconGlyph
        {
            get { return (string)GetValue(IconGlyphProperty); }
            set { SetValue(IconGlyphProperty, value); }
        }
    }
}
