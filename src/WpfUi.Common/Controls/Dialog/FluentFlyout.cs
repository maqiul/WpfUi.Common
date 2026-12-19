using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 浮出层：把任意内容以圆角浮窗形式贴在锚点控件旁边。
    /// 对应 WinformUi 的 <c>FluentFlyout</c>，改用 <see cref="Popup"/> 承载，
    /// 因此点浮层外部会自动收起（WinformUi 需自己处理失焦）。
    /// </summary>
    [ToolboxItem(false)]
    public class FluentFlyout : ContentControl
    {
        /// <summary>浮层内边距（WinformUi 同款 8）。</summary>
        public const double ContentPadding = 8;

        private Popup _popup;

        static FluentFlyout()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentFlyout), new FrameworkPropertyMetadata(typeof(FluentFlyout)));
        }

        /// <summary>构造浮层，内容通过 <see cref="ContentControl.Content"/> 给出。</summary>
        public FluentFlyout()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Focusable = false;
        }

        /// <summary>相对锚点的弹出方向，默认在锚点下方。</summary>
        [Category("Fluent UI")]
        [DefaultValue(PlacementMode.Bottom)]
        public PlacementMode Placement { get; set; }

        /// <summary>横向偏移。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        public double HorizontalOffset { get; set; }

        /// <summary>纵向偏移。</summary>
        [Category("Fluent UI")]
        [DefaultValue(4d)]
        public double VerticalOffset { get; set; }

        /// <summary>是否正在显示。</summary>
        [Browsable(false)]
        public bool IsOpen
        {
            get { return _popup != null && _popup.IsOpen; }
        }

        /// <summary>浮层收起后触发。</summary>
        [Category("Fluent UI")]
        public event EventHandler Closed;

        /// <summary>在锚点控件旁浮出。</summary>
        public void ShowAt(FrameworkElement anchor)
        {
            if (IsOpen || anchor == null)
            {
                return;
            }

            _popup = new Popup
            {
                Child = this,
                PlacementTarget = anchor,
                Placement = Placement == default(PlacementMode) ? PlacementMode.Bottom : Placement,
                HorizontalOffset = HorizontalOffset,
                VerticalOffset = VerticalOffset,
                AllowsTransparency = true,
                StaysOpen = false,
                Focusable = false
            };

            _popup.Closed += OnPopupClosed;

            _popup.IsOpen = true;
        }

        /// <summary>主动收起浮层。</summary>
        public void Close()
        {
            Popup popup = _popup;
            if (popup == null)
            {
                return;
            }

            // 先摘钩再关：Popup.Closed 可能延到下一轮派发，届时 _popup 已经是新浮层了
            popup.Closed -= OnPopupClosed;
            _popup = null;
            popup.IsOpen = false;
            popup.Child = null;
            Closed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>点浮层外部等自动收起的收尾；只认当前那一个浮层，旧浮层迟到的回调不许拆新浮层。</summary>
        private void OnPopupClosed(object sender, EventArgs e)
        {
            Popup popup = sender as Popup;
            if (!ReferenceEquals(popup, _popup))
            {
                return;
            }

            popup.Closed -= OnPopupClosed;
            popup.Child = null;
            _popup = null;
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
