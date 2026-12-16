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
    /// 星级评分：自绘的五角星条，对应 WinformUi 的 <c>FluentRatingControl</c>。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>FluentControlBase</c> 整块 GDI+ 自绘 + 手工命中测试）：
    /// <list type="bullet">
    /// <item><description><c>Value</c> / <c>Maximum</c> / <c>ReadOnly</c> → 同名依赖属性，<see cref="Value"/> 钳到 0..N 且可双向绑定。</description></item>
    /// <item><description><c>ValueChanged</c> → 同名 CLR 事件；另加 <see cref="OnValueChanged(EventArgs)"/> 供子类拦截。</description></item>
    /// <item><description>蓝本 <c>OnPaint</c> 里的 <c>StarPath</c> 十点多边形（外径 / 内径 0.45）→ <see cref="CreateStarGeometry"/>，用 <see cref="DrawingContext"/> 填充 / 描边，观感一致。</description></item>
    /// <item><description><c>_hoverValue</c>（悬停预览）→ <see cref="OnMouseMove"/> 里维护的同名私有字段；WPF 额外用 <see cref="UIElement.IsKeyboardFocusWithin"/> 让键盘用户也能预览。</description></item>
    /// <item><description><c>Size = 140,28</c> → <see cref="MeasureOverride"/> 按 <see cref="StarCellSize"/> × <see cref="Maximum"/> 给自然尺寸，样式里给 28 的最小高。</description></item>
    /// </list>
    /// 蓝本只有鼠标；这里补上左右键调分、Home / End、Esc 清零（WPF 控件必须可键盘操作）。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 星级评分控件，支持鼠标、键盘与只读模式。")]
    public class FluentRatingControl : Control
    {
        /// <summary>单颗星占用的方形格子边长（DIP），对应蓝本默认尺寸 140×28 里的一格。</summary>
        public const double StarCellSize = 28;

        /// <summary>星与星之间留出的余量（DIP），蓝本用 <c>Height - 4</c> / <c>Width - 4</c> 收敛星形大小。</summary>
        public const double StarInset = 4;

        /// <summary>未选中星星的描边粗细，与蓝本的 <c>new Pen(..., 1.4f)</c> 一致。</summary>
        public const double StarStrokeThickness = 1.4;

        private int _hoverValue;
        private bool _hovering;

        static FluentRatingControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentRatingControl), new FrameworkPropertyMetadata(typeof(FluentRatingControl)));
        }

        /// <summary>创建星级评分控件。</summary>
        public FluentRatingControl()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            IsEnabledChanged += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>当前分值，自动钳到 0..<see cref="Maximum"/>。可双向绑定。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("当前分值，取值 0 到 Maximum。")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(FluentRatingControl),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender, OnValueChanged, CoerceValueInRange));

        /// <summary>当前分值。</summary>
        public int Value
        {
            get { return (int)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>星星总数，最小 1；改小时分值同步收敛（蓝本同款）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(5)]
        [Description("星星总数，最小为 1。")]
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum",
            typeof(int),
            typeof(FluentRatingControl),
            new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnMaximumChanged, CoerceMaximum));

        /// <summary>星星总数。</summary>
        public int Maximum
        {
            get { return (int)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }

        /// <summary>只读模式：不接受鼠标 / 键盘改分，光标回到箭头（对应蓝本的 <c>ReadOnly</c>）。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("只读模式，不接受交互改分。")]
        public static readonly DependencyProperty ReadOnlyProperty = DependencyProperty.Register(
            "ReadOnly",
            typeof(bool),
            typeof(FluentRatingControl),
            new PropertyMetadata(false, OnReadOnlyChanged));

        /// <summary>只读模式。</summary>
        public bool ReadOnly
        {
            get { return (bool)GetValue(ReadOnlyProperty); }
            set { SetValue(ReadOnlyProperty, value); }
        }

        /// <summary>分值变化后触发，命名对齐 WinformUi 的 <c>ValueChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("分值变化后触发。")]
        public event EventHandler ValueChanged;

        /// <summary>触发 <see cref="ValueChanged"/>。</summary>
        /// <param name="e">事件参数。</param>
        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>把分值清零。</summary>
        public void Reset()
        {
            Value = 0;
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentRatingControl</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentRatingControlAutomationPeer(this);
        }

        /// <summary>按格子数给出自然尺寸；父级限宽时星形自行收敛（与蓝本 <c>StarSize</c> 公式一致）。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = StarCellSize * Math.Max(1, Maximum) + StarInset;
            double height = StarCellSize;
            if (!double.IsNaN(availableSize.Width) && !double.IsPositiveInfinity(availableSize.Width))
            {
                width = Math.Min(width, availableSize.Width);
            }

            if (!double.IsNaN(availableSize.Height) && !double.IsPositiveInfinity(availableSize.Height))
            {
                height = Math.Min(height, availableSize.Height);
            }

            return new Size(width, height);
        }

        /// <summary>悬停预览：命中第几颗星（0 表示不在任何星上），与蓝本的 <c>StarAt</c> 同式。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (ReadOnly)
            {
                return;
            }

            int hover = StarAt(e.GetPosition(this));
            _hovering = true;
            if (_hoverValue != hover)
            {
                _hoverValue = hover;
                InvalidateVisual();
            }
        }

        /// <summary>移出后撤掉预览。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _hovering = false;
            if (_hoverValue != 0)
            {
                _hoverValue = 0;
                InvalidateVisual();
            }
        }

        /// <summary>按下即定分（蓝本用 MouseUp，这里用 Down 更贴 WPF 手感，且不会与焦点抢占冲突）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (ReadOnly)
            {
                return;
            }

            Focus();
            Value = StarAt(e.GetPosition(this));
            e.Handled = true;
        }

        /// <summary>键盘：左右（上下）加减一分，Home 置首星、End 满星，Esc 清零。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (ReadOnly)
            {
                return;
            }

            int current = Value;
            switch (e.Key)
            {
                case Key.Left:
                case Key.Down:
                    Value = Math.Max(0, current - 1);
                    e.Handled = true;
                    break;

                case Key.Right:
                case Key.Up:
                    Value = Math.Min(Maximum, current + 1);
                    e.Handled = true;
                    break;

                case Key.Home:
                    Value = 1;
                    e.Handled = true;
                    break;

                case Key.End:
                    Value = Maximum;
                    e.Handled = true;
                    break;

                case Key.Escape:
                    Value = 0;
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>绘制每颗星：已选填强调色，未选描边，禁用时换对应的弱化令牌。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            FluentPalette palette = ApplicationThemeManager.Palette;
            int display = DisplayValue();
            double size = StarSize();
            bool enabled = IsEnabled;

            Brush fill = enabled ? palette.SystemAccentColorPrimaryBrush : palette.AccentFillDisabledBrush;
            Pen stroke = new Pen(enabled ? palette.ControlStrongStrokeDefaultBrush : palette.ControlStrongStrokeDisabledBrush, StarStrokeThickness);
            stroke.Freeze();

            for (int i = 0; i < Maximum; i++)
            {
                double left = StarInset / 2 + i * size;

                // 挤不出格子（尺寸非正）或已经画到自身宽度之外就收手：
                // Maximum 被灌成天文数字时，继续走既看不见又要转上几十亿圈
                if (size - StarInset <= 0 || (i > 0 && left >= ActualWidth))
                {
                    break;
                }

                Rect cell = new Rect(left, (ActualHeight - size) / 2, size - StarInset, size - StarInset);
                if (cell.Width <= 0 || cell.Height <= 0)
                {
                    continue;
                }

                Geometry geometry = CreateStarGeometry(cell);
                if (i < display)
                {
                    drawingContext.DrawGeometry(fill, null, geometry);
                }
                else
                {
                    drawingContext.DrawGeometry(null, stroke, geometry);
                }
            }
        }

        /// <summary>
        /// 生成十点多边形星形（外半径 = 短边一半，内半径 = 0.45 倍，首顶点朝上），
        /// 与 WinformUi 的 <c>FluentRatingControl.StarPath</c> 同一套几何。
        /// </summary>
        /// <param name="bounds">星形所在的矩形。</param>
        /// <returns>可直接填充 / 描边的星形几何。</returns>
        public static Geometry CreateStarGeometry(Rect bounds)
        {
            double cx = bounds.X + bounds.Width / 2;
            double cy = bounds.Y + bounds.Height / 2;
            double outer = Math.Min(bounds.Width, bounds.Height) / 2;
            double inner = outer * 0.45;

            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                for (int i = 0; i < 10; i++)
                {
                    double radius = i % 2 == 0 ? outer : inner;
                    double angle = -Math.PI / 2 + i * Math.PI / 5;
                    Point point = new Point(cx + Math.Cos(angle) * radius, cy + Math.Sin(angle) * radius);
                    if (i == 0)
                    {
                        context.BeginFigure(point, true, true);
                    }
                    else
                    {
                        context.LineTo(point, true, false);
                    }
                }
            }

            geometry.Freeze();
            return geometry;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        private static object CoerceMaximum(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 1 ? 1 : value;
        }

        private static object CoerceValueInRange(DependencyObject d, object baseValue)
        {
            FluentRatingControl rating = (FluentRatingControl)d;
            int value = (int)baseValue;
            return Math.Max(0, Math.Min(rating.Maximum, value));
        }

        private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRatingControl rating = (FluentRatingControl)d;
            rating.CoerceValue(ValueProperty);
            rating.InvalidateVisual();
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRatingControl rating = (FluentRatingControl)d;
            rating.InvalidateVisual();
            rating.OnValueChanged(EventArgs.Empty);
        }

        private static void OnReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRatingControl rating = (FluentRatingControl)d;
            rating._hoverValue = 0;
            rating.InvalidateVisual();
        }

        /// <summary>单格边长：蓝本的 <c>Math.Min(Height - 4, (Width - 4) / Maximum)</c>。</summary>
        private double StarSize()
        {
            int maximum = Math.Max(1, Maximum);
            double width = ActualWidth > 0 ? ActualWidth : StarCellSize * maximum + StarInset;
            double height = ActualHeight > 0 ? ActualHeight : StarCellSize;
            return Math.Max(0, Math.Min(height - StarInset, (width - StarInset) / maximum));
        }

        /// <summary>当前该显示几颗星：悬停预览优先，其次键盘焦点时的分值。</summary>
        private int DisplayValue()
        {
            if (!ReadOnly && _hovering && _hoverValue > 0)
            {
                return _hoverValue;
            }

            return Value;
        }

        /// <summary>坐标落在第几颗星上，0 表示没命中。</summary>
        private int StarAt(Point position)
        {
            double size = StarSize();
            if (size <= 0)
            {
                return 0;
            }

            int index = (int)((position.X - StarInset / 2) / size);
            return index >= 0 && index < Maximum ? index + 1 : 0;
        }
    }
}
