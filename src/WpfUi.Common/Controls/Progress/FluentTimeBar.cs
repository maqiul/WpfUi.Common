using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentTimeBar"/> 键盘操作当前挪动选区的哪一条边。</summary>
    public enum FluentTimeBarEdge
    {
        /// <summary>靠前的一条边。</summary>
        Start,

        /// <summary>靠后的一条边。</summary>
        End
    }

    /// <summary>
    /// 横向时间刻度尺，中间是可拖拽、可缩放的选区，用来在一整段区间里圈出一小截（对应 WinformUi 的
    /// <c>FluentTimeBar</c>，即 WinUI 参考示例里的 TimeBar）。绘制走 <see cref="OnRender"/>，
    /// 取色全部来自主题调色板，因此切主题时会自动重绘。
    /// WinformUi 需把半透明色先与底色混合（GDI+ 不支持 alpha 合成），这里直接交给 WPF 合成。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("SelectionStart")]
    [Description("时间刻度尺，可拖拽与缩放选区，支持键盘微调。")]
    public class FluentTimeBar : Control
    {
        /// <summary>轨道粗细。</summary>
        public const double TrackHeight = 6;

        /// <summary>选区手柄直径。</summary>
        public const double HandleSize = 16;
        private const double HandleHit = 12;
        private const double LabelSpace = 16;
        private const double LabelWidth = 48;
        private const double LabelHeight = 14;
        private const double TickLength = 4;

        /// <summary>未显式给宽度时申请的默认宽（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredWidth = 420;

        /// <summary>未显式给高度时申请的默认高（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredHeight = 56;

        private enum DragMode
        {
            None,
            Start,
            End,
            Move
        }

        private DragMode _drag = DragMode.None;
        private double _dragOffset;
        private int _hoveredHandle = -1;
        private FluentTimeBarEdge _activeEdge = FluentTimeBarEdge.End;

        /// <summary>焦点外框只在键盘操作后出现，鼠标点选不画（WinformUi 用 ShowFocusCues 表达同一语义）。</summary>
        private bool _focusWithKeyboard;

        public FluentTimeBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Cursor = Cursors.Arrow;
            IsEnabledChanged += delegate { InvalidateVisual(); };
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>选区发生变化（拖拽、键盘或代码赋值皆可触发）。</summary>
        [Category("Behavior")]
        [Description("选区发生变化时触发。")]
        public event EventHandler SelectionChanged;

        /// <summary>刻度尺左端对应的值。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0d)]
        [Description("刻度尺左端对应的值。")]
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            "Minimum",
            typeof(double),
            typeof(FluentTimeBar),
            new PropertyMetadata(0.0, OnRangeChanged));

        public double Minimum
        {
            get { return (double)GetValue(MinimumProperty); }
            set { SetValue(MinimumProperty, value); }
        }

        /// <summary>刻度尺右端对应的值，必须大于 <see cref="Minimum"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(24d)]
        [Description("刻度尺右端对应的值。")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum",
            typeof(double),
            typeof(FluentTimeBar),
            new PropertyMetadata(24.0, OnRangeChanged));

        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        /// <summary>选区靠前的一条边。</summary>
        [Category("Fluent UI")]
        [DefaultValue(6d)]
        [Description("选区起点，按 Step 对齐并夹在区间内。")]
        public static readonly DependencyProperty SelectionStartProperty = DependencyProperty.Register(
            "SelectionStart",
            typeof(double),
            typeof(FluentTimeBar),
            new PropertyMetadata(6.0, OnSelectionStartChanged));

        public double SelectionStart
        {
            get { return (double)GetValue(SelectionStartProperty); }
            set { SetValue(SelectionStartProperty, value); }
        }

        /// <summary>选区靠后的一条边。</summary>
        [Category("Fluent UI")]
        [DefaultValue(12d)]
        [Description("选区终点，按 Step 对齐并夹在区间内。")]
        public static readonly DependencyProperty SelectionEndProperty = DependencyProperty.Register(
            "SelectionEnd",
            typeof(double),
            typeof(FluentTimeBar),
            new PropertyMetadata(12.0, OnSelectionEndChanged));

        public double SelectionEnd
        {
            get { return (double)GetValue(SelectionEndProperty); }
            set { SetValue(SelectionEndProperty, value); }
        }

        /// <summary>相邻刻度线之间的跨度，0 表示不画刻度。</summary>
        [Category("Fluent UI")]
        [DefaultValue(3d)]
        [Description("刻度间隔，0 隐藏刻度。")]
        public static readonly DependencyProperty TickIntervalProperty = DependencyProperty.Register(
            "TickInterval",
            typeof(double),
            typeof(FluentTimeBar),
            new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceNonNegative));

        public double TickInterval
        {
            get { return (double)GetValue(TickIntervalProperty); }
            set { SetValue(TickIntervalProperty, value); }
        }

        /// <summary>是否在每条刻度下方标出数值。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("在刻度下方标注数值。")]
        public static readonly DependencyProperty ShowLabelsProperty = DependencyProperty.Register(
            "ShowLabels",
            typeof(bool),
            typeof(FluentTimeBar),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowLabels
        {
            get { return (bool)GetValue(ShowLabelsProperty); }
            set { SetValue(ShowLabelsProperty, value); }
        }

        /// <summary>选区边能落到的最小粒度。</summary>
        [Category("Behavior")]
        [DefaultValue(0.25d)]
        [Description("选区边对齐的步长。")]
        public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
            "Step",
            typeof(double),
            typeof(FluentTimeBar),
            new PropertyMetadata(0.25, OnStepChanged));

        public double Step
        {
            get { return (double)GetValue(StepProperty); }
            set { SetValue(StepProperty, value); }
        }

        /// <summary>只能由代码改选区，鼠标与键盘失效。</summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("只读，选区只能由代码修改。")]
        public static readonly DependencyProperty ReadOnlyProperty = DependencyProperty.Register(
            "ReadOnly",
            typeof(bool),
            typeof(FluentTimeBar),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnReadOnlyChanged));

        public bool ReadOnly
        {
            get { return (bool)GetValue(ReadOnlyProperty); }
            set { SetValue(ReadOnlyProperty, value); }
        }

        /// <summary>选区跨度，以刻度尺自身的单位计。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double SelectionRange
        {
            get { return SelectionEnd - SelectionStart; }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredHeight : availableSize.Height;
            return new Size(width, height);
        }

        /// <summary>整段选区平移若干单位，长度保持不变。</summary>
        public void ShiftSelection(double delta)
        {
            double length = SelectionRange;
            double start = Math.Max(Minimum, Math.Min(Maximum - length, SelectionStart + delta));
            SetCurrentValue(SelectionStartProperty, Snap(start));
            SetCurrentValue(SelectionEndProperty, Snap(Math.Min(Maximum, SelectionStart + length)));
        }

        /// <summary>一次把选区设成给定区间。</summary>
        public void Select(double start, double end)
        {
            SetCurrentValue(SelectionStartProperty, start);
            SetCurrentValue(SelectionEndProperty, end);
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

                if (TickInterval > 0)
                {
                    RenderTicks(drawingContext, centerY, left, right);
                }

                var track = new Rect(left, centerY - TrackHeight / 2, Math.Max(0, right - left), TrackHeight);
                FluentPainting.FillRoundedRect(drawingContext,
                    IsEnabled ? Palette.ControlStrongFillDefaultBrush : Palette.ControlStrongFillDisabledBrush,
                    track,
                    TrackHeight / 2);

                double startX = ValueToX(SelectionStart);
                double endX = ValueToX(SelectionEnd);
                if (endX - startX > 0.5)
                {
                    var span = new Rect(startX, centerY - TrackHeight / 2, endX - startX, TrackHeight);
                    FluentPainting.FillRoundedRect(drawingContext,
                        IsEnabled ? Palette.SystemAccentColorPrimaryBrush : Palette.AccentFillDisabledBrush,
                        span,
                        TrackHeight / 2);
                }

                RenderHandle(drawingContext, true);
                RenderHandle(drawingContext, false);

                if (IsKeyboardFocused && _focusWithKeyboard)
                {
                    var ring = new Rect(left - 4, centerY - HandleSize / 2 - 4, right - left + 8, HandleSize + 8);
                    FluentPainting.DrawFocusVisual(drawingContext, Palette, ring, HandleSize / 2 + 2);
                }
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (!Interactive)
            {
                return;
            }

            Point point = e.GetPosition(this);
            if (HandleBounds(true).Contains(point))
            {
                _drag = DragMode.Start;
                _activeEdge = FluentTimeBarEdge.Start;
            }
            else if (HandleBounds(false).Contains(point))
            {
                _drag = DragMode.End;
                _activeEdge = FluentTimeBarEdge.End;
            }
            else if (InsideSpan(point))
            {
                _drag = DragMode.Move;
                _dragOffset = XToValue(point.X) - SelectionStart;
            }
            else
            {
                // 点空白处：把离它近的那条边挪过去，并接着让它可拖
                double value = Snap(XToValue(point.X));
                bool nearerStart = Math.Abs(value - SelectionStart) <= Math.Abs(value - SelectionEnd);
                if (nearerStart)
                {
                    SetCurrentValue(SelectionStartProperty, value);
                    _drag = DragMode.Start;
                    _activeEdge = FluentTimeBarEdge.Start;
                }
                else
                {
                    SetCurrentValue(SelectionEndProperty, value);
                    _drag = DragMode.End;
                    _activeEdge = FluentTimeBarEdge.End;
                }
            }

            _focusWithKeyboard = false;
            Focus();
            CaptureMouse();
            InvalidateVisual();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point point = e.GetPosition(this);
            switch (_drag)
            {
                case DragMode.Start:
                    SetCurrentValue(SelectionStartProperty, XToValue(point.X));
                    break;
                case DragMode.End:
                    SetCurrentValue(SelectionEndProperty, XToValue(point.X));
                    break;
                case DragMode.Move:
                    ShiftSelection(XToValue(point.X) - _dragOffset - SelectionStart);
                    break;
                default:
                    if (Interactive)
                    {
                        Cursor = HitHandle(point) >= 0 || InsideSpan(point) ? Cursors.SizeWE : Cursors.Arrow;
                        int handle = HitHandle(point);
                        if (handle != _hoveredHandle)
                        {
                            _hoveredHandle = handle;
                            InvalidateVisual();
                        }
                    }

                    break;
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

            // 拖到一半被系统抢走焦点时不能把选区卡在跟随状态
            EndDrag();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Arrow;
            if (_hoveredHandle != -1)
            {
                _hoveredHandle = -1;
                InvalidateVisual();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Interactive)
            {
                return;
            }

            _focusWithKeyboard = true;
            double delta = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift ? Step * 4 : Step;
            switch (e.Key)
            {
                case Key.Left:
                case Key.Down:
                    MoveEdge(-delta);
                    e.Handled = true;
                    break;
                case Key.Right:
                case Key.Up:
                    MoveEdge(delta);
                    e.Handled = true;
                    break;
                case Key.Home:
                    if (_activeEdge == FluentTimeBarEdge.Start)
                    {
                        SetCurrentValue(SelectionStartProperty, Minimum);
                    }
                    else
                    {
                        SetCurrentValue(SelectionEndProperty, Minimum);
                    }

                    e.Handled = true;
                    break;
                case Key.End:
                    if (_activeEdge == FluentTimeBarEdge.Start)
                    {
                        SetCurrentValue(SelectionStartProperty, Maximum);
                    }
                    else
                    {
                        SetCurrentValue(SelectionEndProperty, Maximum);
                    }

                    e.Handled = true;
                    break;
                case Key.Tab:
                    _activeEdge = _activeEdge == FluentTimeBarEdge.Start ? FluentTimeBarEdge.End : FluentTimeBarEdge.Start;
                    InvalidateVisual();
                    e.Handled = true;
                    break;
            }
        }

        private void EndDrag()
        {
            if (_drag == DragMode.None)
            {
                return;
            }

            _drag = DragMode.None;
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }

            InvalidateVisual();
        }

        private void MoveEdge(double delta)
        {
            if (_activeEdge == FluentTimeBarEdge.Start)
            {
                SetCurrentValue(SelectionStartProperty, SelectionStart + delta);
            }
            else
            {
                SetCurrentValue(SelectionEndProperty, SelectionEnd + delta);
            }
        }

        private void RenderTicks(DrawingContext drawingContext, double centerY, double left, double right)
        {
            var tickPen = new Pen(Palette.ControlStrongFillDefaultBrush, 1);
            Brush label = IsEnabled ? Palette.TextFillSecondaryBrush : Palette.TextFillDisabledBrush;
            double top = centerY + TrackHeight / 2 + 2;

            for (double value = Minimum; value <= Maximum + 0.0001; value += TickInterval)
            {
                double x = ValueToX(value);
                drawingContext.DrawLine(tickPen, new Point(x, top), new Point(x, top + TickLength));
                if (!ShowLabels)
                {
                    continue;
                }

                // 两端的标签贴着控件边缘收，免得被裁掉半个字
                double boxX = Math.Min(Math.Max(x - LabelWidth / 2, 0), Math.Max(0, ActualWidth - LabelWidth));
                FormattedText text = FluentPainting.Text(Format(value), label, FluentTypography.Text,
                    FluentTypography.CaptionSize, FontWeights.Normal, LabelWidth, TextAlignment.Center, this);
                drawingContext.DrawText(text, new Point(boxX, centerY + TrackHeight / 2 + 6));
            }
        }

        private void RenderHandle(DrawingContext drawingContext, bool start)
        {
            Rect bounds = HandleBounds(start);
            bool active = Interactive && (start ? _activeEdge == FluentTimeBarEdge.Start : _activeEdge == FluentTimeBarEdge.End);
            bool hovered = Interactive && _hoveredHandle == (start ? 0 : 1);
            double size = HandleSize + (hovered ? 2 : 0);
            var outer = new Rect(bounds.X + (bounds.Width - size) / 2, bounds.Y + (bounds.Height - size) / 2, size, size);

            drawingContext.DrawEllipse(IsEnabled ? Palette.ControlSolidFillDefaultBrush : Palette.ControlFillDisabledBrush,
                null,
                new Point(outer.X + outer.Width / 2, outer.Y + outer.Height / 2),
                outer.Width / 2,
                outer.Height / 2);

            var stroke = new Pen(active && IsEnabled ? Palette.SystemAccentColorPrimaryBrush : Palette.ControlStrokeDefaultBrush, active ? 2 : 1);
            Rect ring = Inflate(outer, -1, -1);
            drawingContext.DrawEllipse(null, stroke, new Point(outer.X + outer.Width / 2, outer.Y + outer.Height / 2), ring.Width / 2, ring.Height / 2);

            if (active)
            {
                return;
            }

            Brush dot = IsEnabled ? Palette.SystemAccentColorPrimaryBrush : Palette.TextFillSecondaryBrush;
            drawingContext.DrawEllipse(dot, null, new Point(outer.X + outer.Width / 2, outer.Y + outer.Height / 2), 3, 3);
        }

        private static Rect Inflate(Rect rect, double dx, double dy)
        {
            return new Rect(rect.X - dx, rect.Y - dy, Math.Max(0, rect.Width + dx * 2), Math.Max(0, rect.Height + dy * 2));
        }

        private static object CoerceNonNegative(DependencyObject d, object baseValue)
        {
            // Math.Max 对 NaN 原样返回、正无穷照收，两者都会带进布局与绘制
            double value = (double)baseValue;
            return double.IsNaN(value) || double.IsInfinity(value) || value < 0 ? 0d : value;
        }

        private bool Interactive
        {
            get { return IsEnabled && !ReadOnly; }
        }

        private double TrackLeft
        {
            get { return HandleSize / 2 + Padding.Left; }
        }

        private double TrackRight
        {
            get { return Math.Max(TrackLeft, ActualWidth - HandleSize / 2 - Padding.Right); }
        }

        private double TrackCenterY
        {
            get
            {
                double labelSpace = ShowLabels ? LabelSpace : 0;
                return Padding.Top + (ActualHeight - Padding.Top - Padding.Bottom - labelSpace - TrackHeight) / 2 + TrackHeight / 2;
            }
        }

        private double ValueToX(double value)
        {
            double range = Maximum - Minimum;
            double fraction = range <= 0 ? 0 : (value - Minimum) / range;
            return TrackLeft + fraction * (TrackRight - TrackLeft);
        }

        private double XToValue(double x)
        {
            double fraction = (x - TrackLeft) / Math.Max(1, TrackRight - TrackLeft);
            fraction = Math.Max(0, Math.Min(1, fraction));
            return Minimum + fraction * (Maximum - Minimum);
        }

        private Rect HandleBounds(bool start)
        {
            double x = ValueToX(start ? SelectionStart : SelectionEnd);
            double centerY = TrackCenterY;
            return new Rect(x - HandleSize / 2, centerY - HandleSize / 2, HandleSize, HandleSize);
        }

        private int HitHandle(Point point)
        {
            if (HandleBounds(true).Contains(point))
            {
                return 0;
            }

            return HandleBounds(false).Contains(point) ? 1 : -1;
        }

        private bool InsideSpan(Point point)
        {
            double left = ValueToX(SelectionStart);
            double right = ValueToX(SelectionEnd);
            return point.X >= left - HandleHit && point.X <= right + HandleHit
                && Math.Abs(point.Y - TrackCenterY) <= HandleSize;
        }

        private double Snap(double value)
        {
            // 夹取放在取整之前会漏：Math.Round 取偶，Maximum/Step 落在 .5 上时（如 23.75/0.5=47.5）
            // 取整结果反而越界，手柄画到轨外且点不回来，故取整后再夹一次
            double snapped = Math.Round(value / Step) * Step;
            return Math.Max(Minimum, Math.Min(Maximum, snapped));
        }

        private static string Format(double value)
        {
            // 用总小时数而不是 TimeSpan.Hours：一天的刻度尺末尾要读作 24:00
            int hours = (int)Math.Floor(value);
            int minutes = (int)Math.Round((value - hours) * 60);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", hours, minutes);
        }

        private static bool Close(double left, double right)
        {
            return Math.Abs(left - right) < 0.0001;
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentTimeBar)d;

            // 量程被 NaN 或无穷占住时，Math.Max / Math.Min 会原样放行，整条尺子和命中测试都废掉
            if (e.Property == MinimumProperty && !FluentPainting.IsFinite(bar.Minimum))
            {
                bar.SetCurrentValue(MinimumProperty, (double)e.OldValue);
                return;
            }

            if (e.Property == MaximumProperty && !FluentPainting.IsFinite(bar.Maximum))
            {
                bar.SetCurrentValue(MaximumProperty, (double)e.OldValue);
                return;
            }

            bar.ClampAll();
        }

        private static void OnStepChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentTimeBar)d;
            // NaN 与任何比较都是 false，写成 Step < 0.0001 会放 NaN 过关，之后 Snap 全是 NaN
            if (!(bar.Step >= 0.0001))
            {
                bar.SetCurrentValue(StepProperty, 0.0001);
                return;
            }

            bar.ClampAll();
        }

        private static void OnReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentTimeBar)d;
            if (!(bool)e.NewValue)
            {
                return;
            }

            // 只读后不再跟随指针变形，悬停态也一并清掉；AffectsRender 已安排重绘
            bar.Cursor = Cursors.Arrow;
            bar._hoveredHandle = -1;
        }

        private static void OnSelectionStartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentTimeBar)d;
            if (!FluentPainting.IsFinite(bar.SelectionStart))
            {
                bar.SetCurrentValue(SelectionStartProperty, (double)e.OldValue);
                return;
            }

            double snapped = bar.Snap(Math.Max(bar.Minimum, Math.Min(bar.Maximum, (double)e.NewValue)));
            if (!Close(snapped, bar.SelectionStart))
            {
                // 回写对齐后的值，第二次回调才走真正的事件；用 SetCurrentValue 保留宿主绑定
                bar.SetCurrentValue(SelectionStartProperty, snapped);
                return;
            }

            if (bar.SelectionEnd < bar.SelectionStart)
            {
                bar.SetCurrentValue(SelectionEndProperty, bar.SelectionStart);
            }

            bar.InvalidateVisual();
            bar.OnSelectionChanged(EventArgs.Empty);
        }

        private static void OnSelectionEndChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentTimeBar)d;
            if (!FluentPainting.IsFinite(bar.SelectionEnd))
            {
                bar.SetCurrentValue(SelectionEndProperty, (double)e.OldValue);
                return;
            }

            double snapped = bar.Snap(Math.Max(bar.Minimum, Math.Min(bar.Maximum, (double)e.NewValue)));
            if (!Close(snapped, bar.SelectionEnd))
            {
                bar.SetCurrentValue(SelectionEndProperty, snapped);
                return;
            }

            if (bar.SelectionStart > bar.SelectionEnd)
            {
                bar.SetCurrentValue(SelectionStartProperty, bar.SelectionEnd);
            }

            bar.InvalidateVisual();
            bar.OnSelectionChanged(EventArgs.Empty);
        }

        private void ClampAll()
        {
            if (Maximum <= Minimum)
            {
                SetCurrentValue(MaximumProperty, Minimum + 1);
            }

            double start = Snap(Math.Max(Minimum, Math.Min(Maximum, SelectionStart)));
            if (!Close(start, SelectionStart))
            {
                SetCurrentValue(SelectionStartProperty, start);
            }

            double end = Snap(Math.Max(Minimum, Math.Min(Maximum, SelectionEnd)));
            if (!Close(end, SelectionEnd))
            {
                SetCurrentValue(SelectionEndProperty, end);
            }

            if (SelectionEnd < SelectionStart)
            {
                SetCurrentValue(SelectionEndProperty, SelectionStart);
            }

            InvalidateVisual();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        protected virtual void OnSelectionChanged(EventArgs e)
        {
            EventHandler handler = SelectionChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private static FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }
    }
}
