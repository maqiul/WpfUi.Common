using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 进度环：强调色描出的 270° 圆弧匀速旋转，用于等待型反馈。
    /// 对应 WinformUi 的 <c>FluentProgressRing</c>；<c>IsActive=False</c> 时停转并收起圆环，但控件仍按
    /// <c>Width</c> / <c>Height</c> 占位——蓝本停转后控件尺寸也不变，占位可避免布局在忙/闲之间跳动。
    /// 要整块消失请改本控件的 <c>Visibility</c>。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 进度环，IsActive=False 时停转并收起圆环（控件仍占位，隐藏请改 Visibility）。")]
    [TemplatePart(Name = "PART_Ring", Type = typeof(Ellipse))]
    public class FluentProgressRing : Control
    {
        /// <summary>默认边长（WinformUi 同款 32）。</summary>
        public const double DefaultSize = 32;

        /// <summary>描边宽度下限。</summary>
        public const double MinStrokeThickness = 2;

        /// <summary>可见弧占整圈的比例，对应 WinformUi 画的 270 度。</summary>
        public const double ArcSweep = 0.75;

        /// <summary>转一圈的时长（秒）。</summary>
        public const double RotationSeconds = 1.5;

        private Ellipse _ring;

        static FluentProgressRing()
        {
            FluentContainerDefaults.Apply(typeof(FluentProgressRing));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentProgressRing), new FrameworkPropertyMetadata(typeof(FluentProgressRing)));
        }

        public FluentProgressRing()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            SizeChanged += delegate { UpdateArc(); };
        }

        /// <summary>是否正在转。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
            "IsActive",
            typeof(bool),
            typeof(FluentProgressRing),
            new PropertyMetadata(true));

        public bool IsActive
        {
            get { return (bool)GetValue(IsActiveProperty); }
            set { SetValue(IsActiveProperty, value); }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _ring = GetTemplateChild("PART_Ring") as Ellipse;
            UpdateArc();
        }

        /// <summary>
        /// 用虚线数组在整圈描边上截出 270°：WPF 的 <c>StrokeDashArray</c> 按描边宽度的倍数解释，
        /// 所以先把圆周长换算成「多少个线宽」，再按可见弧比例切开。
        /// </summary>
        private void UpdateArc()
        {
            if (_ring == null)
            {
                return;
            }

            double size = Math.Min(
                ActualWidth > 0 ? ActualWidth : DefaultSize,
                ActualHeight > 0 ? ActualHeight : DefaultSize);

            double thickness = Math.Max(MinStrokeThickness, size / 10);
            double diameter = Math.Max(0, size - thickness);
            double perimeter = Math.PI * diameter / thickness;

            _ring.StrokeThickness = thickness;
            _ring.Width = diameter;
            _ring.Height = diameter;
            _ring.StrokeDashArray = new DoubleCollection
            {
                perimeter * ArcSweep,
                perimeter * (1 - ArcSweep)
            };
        }
    }
}
