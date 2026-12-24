using System.Windows.Automation.Peers;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 双滑块区间选择器：两个手柄之间的轨道染成强调色，即选中的区间。
    /// 对应 WinformUi 的 <c>FluentRangeSlider</c>（WinUI 参考示例里的 RangeSlider）。
    /// WPF 没有可继承的原生区间滑块，因此和 <see cref="FluentTimeBar"/> 一样是自绘
    /// <see cref="Control"/>，取色全部来自主题调色板，切主题时自动重绘。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("LowerValue")]
    [Description("双滑块区间选择器，支持拖拽、滚轮与键盘微调。")]
    public class FluentRangeSlider : Control
    {
        /// <summary>手柄直径，与 WinformUi 的 20 对齐。</summary>
        public const double ThumbSize = 20;

        /// <summary>轨道粗细，与 WinformUi 的 4 对齐。</summary>
        public const double TrackHeight = 4;

        /// <summary>未显式给宽度时申请的默认宽（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredWidth = 220;

        /// <summary>未显式给高度时申请的默认高。</summary>
        public const double PreferredHeight = 32;

        /// <summary>键盘与滚轮一步走的量程比例，与 WinformUi 的 (max-min)/100 一致。</summary>
        private const double StepDivisor = 100d;

        private int _dragThumb;

        /// <summary>焦点外框只在键盘操作后出现，鼠标点选不画（WinformUi 用 ShowFocusCues 表达同一语义）。</summary>
        private bool _focusWithKeyboard;

        public FluentRangeSlider()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Cursor = Cursors.Hand;
            IsEnabledChanged += delegate { InvalidateVisual(); };
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>任一数值发生变化（拖拽、滚轮、键盘或代码赋值皆可触发）。</summary>
        [Category("Behavior")]
        [Description("区间发生变化时触发。")]
        public event EventHandler ValueChanged;

        /// <summary>轨道左端对应的值。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("轨道左端对应的值。")]
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum",
            typeof(double),
            typeof(FluentRangeSlider),
            new PropertyMetadata(0.0, OnMinimumChanged));

        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        /// <summary>轨道右端对应的值，不得小于 <see cref="Minimum"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(100d)]
        [Description("轨道右端对应的值。")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum",
            typeof(double),
            typeof(FluentRangeSlider),
            new PropertyMetadata(100.0, OnMaximumChanged));

        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        /// <summary>靠前手柄的值，夹在 <see cref="Minimum"/> 与 <see cref="UpperValue"/> 之间。</summary>
        [Category("Fluent UI")]
        [DefaultValue(25d)]
        [Description("区间起点。")]
        public static readonly DependencyProperty LowerValueProperty = DependencyProperty.Register(
            "LowerValue",
            typeof(double),
            typeof(FluentRangeSlider),
            new FrameworkPropertyMetadata(25.0, FrameworkPropertyMetadataOptions.AffectsRender, OnLowerValueChanged));

        public double LowerValue
        {
            get { return (double)GetValue(LowerValueProperty); }
            set { SetValue(LowerValueProperty, value); }
        }

        /// <summary>靠后手柄的值，夹在 <see cref="LowerValue"/> 与 <see cref="Maximum"/> 之间。</summary>
        [Category("Fluent UI")]
        [DefaultValue(75d)]
        [Description("区间终点。")]
        public static readonly DependencyProperty UpperValueProperty = DependencyProperty.Register(
            "UpperValue",
            typeof(double),
            typeof(FluentRangeSlider),
            new FrameworkPropertyMetadata(75.0, FrameworkPropertyMetadataOptions.AffectsRender, OnUpperValueChanged));

        public double UpperValue
        {
            get { return (double)GetValue(UpperValueProperty); }
            set { SetValue(UpperValueProperty, value); }
        }

        /// <summary>刻度线间隔，0 表示不画刻度。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("刻度线间隔；0 表示不画刻度。")]
        public static readonly DependencyProperty TickFrequencyProperty = DependencyProperty.Register(
            "TickFrequency",
            typeof(double),
            typeof(FluentRangeSlider),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNonNegative));

        public double TickFrequency
        {
            get { return (double)GetValue(TickFrequencyProperty); }
            set { SetValue(TickFrequencyProperty, value); }
        }

        /// <summary>方向键与滚轮当前挪动哪个手柄：1 为前一个，2 为后一个。按下手柄或点击轨道时会自动落到最近的那个。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Category("Fluent UI")]
        public static readonly DependencyProperty ActiveThumbProperty = DependencyProperty.Register(
            "ActiveThumb",
            typeof(int),
            typeof(FluentRangeSlider),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsRender, OnActiveThumbChanged));

        public int ActiveThumb
        {
            get { return (int)GetValue(ActiveThumbProperty); }
            set { SetValue(ActiveThumbProperty, value); }
        }

        /// <summary>区间宽度，以滑块自身的单位计。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Range
        {
            get { return UpperValue - LowerValue; }
        }

        /// <summary>一次把区间设成给定两端。</summary>
        public void Select(double lower, double upper)
        {
            SetCurrentValue(LowerValueProperty, lower);
            SetCurrentValue(UpperValueProperty, upper);
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentRangeSlider</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentRangeSliderAutomationPeer(this);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height;
            return new Size(width, height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                double centerY = TrackCenterY;
                double left = TrackLeft;
                double right = TrackRight;
                double lowerX = ValueToX(LowerValue);
                double upperX = ValueToX(UpperValue);

                if (TickFrequency > 0 && IsEnabled)
                {
                    RenderTicks(drawingContext, centerY);
                }

                var track = new Rect(left, centerY - TrackHeight / 2, Math.Max(0, right - left), TrackHeight);
                FluentPainting.FillRoundedRect(drawingContext,
                    IsEnabled ? Palette.ControlStrongFillDefaultBrush : Palette.ControlStrongFillDisabledBrush,
                    track,
                    TrackHeight / 2);

                if (upperX - lowerX > 0.5)
                {
                    var span = new Rect(lowerX, centerY - TrackHeight / 2, upperX - lowerX, TrackHeight);
                    FluentPainting.FillRoundedRect(drawingContext,
                        IsEnabled ? Palette.SystemAccentColorPrimaryBrush : Palette.AccentFillDisabledBrush,
                        span,
                        TrackHeight / 2);
                }

                RenderThumb(drawingContext, lowerX, centerY, 1);
                RenderThumb(drawingContext, upperX, centerY, 2);

                if (IsKeyboardFocused && _focusWithKeyboard)
                {
                    double focusX = ActiveThumb == 2 ? upperX : lowerX;
                    Rect ring = Inflate(new Rect(focusX - ThumbSize / 2, centerY - ThumbSize / 2, ThumbSize, ThumbSize), 2, 2);
                    FluentPainting.DrawFocusVisual(drawingContext, Palette, ring, ThumbSize / 2);
                }
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!IsEnabled)
            {
                return;
            }

            Point point = e.GetPosition(this);
            int thumb = HitThumb(point);
            if (thumb == 0)
            {
                // 点轨道：把 nearer 的手柄挪到点击处，并接着让它可拖
                thumb = Math.Abs(point.X - ValueToX(LowerValue)) <= Math.Abs(point.X - ValueToX(UpperValue)) ? 1 : 2;
                SetThumb(thumb, XToValue(point.X));
            }

            _dragThumb = thumb;
            ActiveThumb = thumb;
            _focusWithKeyboard = false;
            Focus();
            CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragThumb != 0)
            {
                SetThumb(_dragThumb, XToValue(e.GetPosition(this).X));
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            EndDrag();
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);

            // 拖到一半被系统抢走焦点时不能把手柄卡在跟随状态
            EndDrag();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!IsEnabled)
            {
                return;
            }

            double step = Math.Max(0, Maximum - Minimum) / StepDivisor * 3;
            SetThumb(ActiveThumb, ThumbValue(ActiveThumb) + (e.Delta > 0 ? step : -step));
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!IsEnabled)
            {
                return;
            }

            double step = Math.Max(0, Maximum - Minimum) / StepDivisor;
            switch (e.Key)
            {
                case Key.Left:
                case Key.Down:
                    SetThumb(ActiveThumb, ThumbValue(ActiveThumb) - step);
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;
                case Key.Right:
                case Key.Up:
                    SetThumb(ActiveThumb, ThumbValue(ActiveThumb) + step);
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;
                case Key.Home:
                    SetThumb(ActiveThumb, Minimum);
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;
                case Key.End:
                    SetThumb(ActiveThumb, Maximum);
                    _focusWithKeyboard = true;
                    e.Handled = true;
                    break;
                case Key.Tab:
                    // WinformUi 用 Tab 切换活动手柄；Shift+Tab 留给焦点移出，否则键盘用户走不掉
                    if ((Keyboard.Modifiers & ModifierKeys.Shift) != ModifierKeys.Shift)
                    {
                        ActiveThumb = ActiveThumb == 1 ? 2 : 1;
                        _focusWithKeyboard = true;
                        e.Handled = true;
                    }

                    break;
            }
        }

        private void EndDrag()
        {
            if (_dragThumb == 0)
            {
                return;
            }

            _dragThumb = 0;
            InvalidateVisual();
        }

        private void SetThumb(int thumb, double value)
        {
            if (thumb == 2)
            {
                SetCurrentValue(UpperValueProperty, value);
            }
            else
            {
                SetCurrentValue(LowerValueProperty, value);
            }
        }

        private double ThumbValue(int thumb)
        {
            return thumb == 2 ? UpperValue : LowerValue;
        }

        /// <summary>手柄命中框：横向按直径、纵向放宽到两倍直径，方便点中细轨道上的圆。</summary>
        private Rect ThumbHit(int thumb)
        {
            double centerX = ValueToX(ThumbValue(thumb));
            double centerY = TrackCenterY;
            return new Rect(centerX - ThumbSize / 2, centerY - ThumbSize, ThumbSize, ThumbSize * 2);
        }

        private int HitThumb(Point point)
        {
            if (ThumbHit(1).Contains(point))
            {
                return 1;
            }

            return ThumbHit(2).Contains(point) ? 2 : 0;
        }

        private void RenderTicks(DrawingContext drawingContext, double centerY)
        {
            var pen = new Pen(Palette.ControlStrongFillDefaultBrush, 1);
            double top = centerY + ThumbSize / 2 + 2;

            for (double value = Minimum; value <= Maximum + 0.0001; value += TickFrequency)
            {
                double x = ValueToX(value);
                drawingContext.DrawLine(pen, new Point(x, top), new Point(x, top + 4));
            }
        }

        private void RenderThumb(DrawingContext drawingContext, double centerX, double centerY, int thumb)
        {
            var outer = new Rect(centerX - ThumbSize / 2, centerY - ThumbSize / 2, ThumbSize, ThumbSize);
            var center = new Point(centerX, centerY);

            drawingContext.DrawEllipse(
                IsEnabled ? Palette.ControlSolidFillDefaultBrush : Palette.ControlFillDisabledBrush,
                null,
                center,
                ThumbSize / 2,
                ThumbSize / 2);

            if (IsEnabled)
            {
                drawingContext.DrawEllipse(null, new Pen(Palette.ControlStrokeDefaultBrush, 1), center, ThumbSize / 2 - 1, ThumbSize / 2 - 1);
            }

            bool hot = thumb == ActiveThumb;
            double innerSize = hot ? (_dragThumb == thumb ? 8 : 12) : 10;
            Brush innerColor = IsEnabled ? Palette.SystemAccentColorPrimaryBrush : Palette.AccentFillDisabledBrush;
            drawingContext.DrawEllipse(innerColor, null, center, innerSize / 2, innerSize / 2);
        }

        private static void OnMinimumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var slider = (FluentRangeSlider)d;
            if (!FluentPainting.IsFinite(slider.Minimum))
            {
                // 量程一旦是 NaN，Math.Max / Math.Min 会把它原样传给两端，值与绘制全废
                slider.SetCurrentValue(MinimumProperty, (double)e.OldValue);
                return;
            }

            if (slider.Maximum < slider.Minimum)
            {
                slider.SetCurrentValue(MaximumProperty, slider.Minimum);
            }

            slider.ClampValues();
        }

        private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var slider = (FluentRangeSlider)d;
            if (!FluentPainting.IsFinite(slider.Maximum))
            {
                slider.SetCurrentValue(MaximumProperty, (double)e.OldValue);
                return;
            }

            if (slider.Minimum > slider.Maximum)
            {
                slider.SetCurrentValue(MinimumProperty, slider.Maximum);
            }

            slider.ClampValues();
        }

        private void ClampValues()
        {
            // 先把起点拉回区间，再让终点贴着起点走，否则收窄量程时两端会互相越过
            SetCurrentValue(LowerValueProperty, Math.Max(Minimum, Math.Min(Maximum, LowerValue)));
            SetCurrentValue(UpperValueProperty, Math.Max(LowerValue, Math.Min(Maximum, UpperValue)));
            InvalidateVisual();
        }

        private static void OnLowerValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var slider = (FluentRangeSlider)d;
            if (!FluentPainting.IsFinite(slider.LowerValue))
            {
                slider.SetCurrentValue(LowerValueProperty, (double)e.OldValue);
                return;
            }

            double clamped = Math.Max(slider.Minimum, Math.Min(slider.UpperValue, (double)e.NewValue));
            if (!Close(clamped, slider.LowerValue))
            {
                // 回写夹取后的值，第二次回调才走真正的事件
                slider.SetCurrentValue(LowerValueProperty, clamped);
                return;
            }

            slider.InvalidateVisual();
            slider.OnValueChanged(EventArgs.Empty);
        }

        private static void OnUpperValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var slider = (FluentRangeSlider)d;
            if (!FluentPainting.IsFinite(slider.UpperValue))
            {
                slider.SetCurrentValue(UpperValueProperty, (double)e.OldValue);
                return;
            }

            double clamped = Math.Min(slider.Maximum, Math.Max(slider.LowerValue, (double)e.NewValue));
            if (!Close(clamped, slider.UpperValue))
            {
                slider.SetCurrentValue(UpperValueProperty, clamped);
                return;
            }

            slider.InvalidateVisual();
            slider.OnValueChanged(EventArgs.Empty);
        }

        private static void OnActiveThumbChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var slider = (FluentRangeSlider)d;
            int normalized = (int)e.NewValue == 2 ? 2 : 1;
            if (normalized != slider.ActiveThumb)
            {
                slider.ActiveThumb = normalized;
                return;
            }

            slider.InvalidateVisual();
        }

        private static bool Close(double left, double right)
        {
            return Math.Abs(left - right) < 1e-10;
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            // Math.Max 对 NaN 原样返回、正无穷照收，两者都会带进布局与绘制
            double value = (double)baseValue;
            return double.IsNaN(value) || double.IsInfinity(value) || value < 0 ? 0d : value;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        private void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private double TrackLeft
        {
            get { return ThumbSize / 2 + Padding.Left; }
        }

        private double TrackRight
        {
            get { return Math.Max(TrackLeft, ActualWidth - ThumbSize / 2 - Padding.Right); }
        }

        private double TrackCenterY
        {
            get { return Padding.Top + (ActualHeight - Padding.Top - Padding.Bottom) / 2; }
        }

        private double ValueToX(double value)
        {
            double range = Maximum - Minimum;
            double fraction = range <= 0 ? 0 : (value - Minimum) / range;
            return TrackLeft + fraction * (TrackRight - TrackLeft);
        }

        private double XToValue(double x)
        {
            double span = Math.Max(1, TrackRight - TrackLeft);
            double fraction = (x - TrackLeft) / span;
            fraction = Math.Max(0, Math.Min(1, fraction));
            return Minimum + fraction * (Maximum - Minimum);
        }

        /// <summary>当前主题的调色板；自绘控件统一从这里取色，切主题时随 ThemeChanged 重绘。</summary>
        private static FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }

        private static Rect Inflate(Rect rect, double dx, double dy)
        {
            return new Rect(rect.X - dx, rect.Y - dy, Math.Max(0, rect.Width + dx * 2), Math.Max(0, rect.Height + dy * 2));
        }
    }
}
