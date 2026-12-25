using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentStepBar"/> 当前步骤的标注状态。</summary>
    public enum FluentStepStatus
    {
        /// <summary>进行中。</summary>
        Progress,

        /// <summary>整条流程已成功走完。</summary>
        Success,

        /// <summary>当前步骤失败。</summary>
        Error
    }

    /// <summary><see cref="FluentStepBar"/> 的排列方向。</summary>
    public enum FluentStepBarOrientation
    {
        /// <summary>从左到右，标题在圆标下方。</summary>
        Horizontal,

        /// <summary>从上到下，标题在圆标右侧。</summary>
        Vertical
    }

    /// <summary>
    /// 向导式步骤条：编号圆标 + 连接线，每步可带标题与说明（对应 WinformUi 的 <c>FluentStepBar</c>）。
    /// 绘制走 <see cref="OnRender"/>，取色全部来自主题调色板，因此切主题时会自动重绘。
    /// WinformUi 需把半透明色先与底色混合（GDI+ 不支持 alpha 合成），这里直接交给 WPF 合成，颜色更贴近 WinUI 原值。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("StepIndex")]
    [Description("步骤条，圆标 + 连接线，支持横竖排列、成功与失败态。")]
    public class FluentStepBar : Control
    {
        static FluentStepBar()
        {
            FluentContainerDefaults.Apply(typeof(FluentStepBar));
        }

        /// <summary>圆标直径。</summary>
        public const double MarkerSize = 28;

        /// <summary>圆标内勾形图标的基准字号（实际取 0.75 倍，与 WinformUi 一致）。</summary>
        public const double MarkerFontSize = 11;

        /// <summary>未显式给宽度时申请的默认宽（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredWidth = 520;

        /// <summary>横排且带说明行时申请的默认高（与 WinformUi 的默认 Size 对齐）。</summary>
        public const double PreferredHeight = 92;
        private const double LineThickness = 2;
        private const double CaptionHeight = 18;
        private const double DescriptionHeight = 16;

        private readonly ObservableCollection<string> _steps = new ObservableCollection<string>();
        private readonly ObservableCollection<string> _descriptions = new ObservableCollection<string>();

        public FluentStepBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            _steps.CollectionChanged += OnCollectionChanged;
            _descriptions.CollectionChanged += OnCollectionChanged;
            IsEnabledChanged += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>每一步的标题，按顺序填写。XAML 里可直接用隐式集合语法追加。</summary>
        [Category("Data")]
        [Description("每一步的标题。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ObservableCollection<string> Steps
        {
            get { return _steps; }
        }

        /// <summary>每一步的可选第二行说明，长度可少于标题。</summary>
        [Category("Data")]
        [Description("每一步的说明文字。")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ObservableCollection<string> Descriptions
        {
            get { return _descriptions; }
        }

        /// <summary>当前步骤的零基索引，之前的步骤视为已完成。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("当前步骤索引，从 0 开始。")]
        public static readonly DependencyProperty StepIndexProperty = DependencyProperty.Register(
            "StepIndex",
            typeof(int),
            typeof(FluentStepBar),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public int StepIndex
        {
            get { return (int)GetValue(StepIndexProperty); }
            set { SetValue(StepIndexProperty, value); }
        }

        /// <summary>当前步骤如何标注。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentStepStatus.Progress)]
        [Description("当前步骤状态：进行中、成功、失败。")]
        public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
            "Status",
            typeof(FluentStepStatus),
            typeof(FluentStepBar),
            new FrameworkPropertyMetadata(FluentStepStatus.Progress, FrameworkPropertyMetadataOptions.AffectsRender));

        public FluentStepStatus Status
        {
            get { return (FluentStepStatus)GetValue(StatusProperty); }
            set { SetValue(StatusProperty, value); }
        }

        /// <summary>横排还是竖排。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentStepBarOrientation.Horizontal)]
        [Description("步骤条排列方向。")]
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            "Orientation",
            typeof(FluentStepBarOrientation),
            typeof(FluentStepBar),
            new FrameworkPropertyMetadata(FluentStepBarOrientation.Horizontal, OnOrientationChanged));

        public FluentStepBarOrientation Orientation
        {
            get { return (FluentStepBarOrientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        /// <summary>是否在标题下方再画一行说明。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("是否显示说明行。")]
        public static readonly DependencyProperty ShowDescriptionsProperty = DependencyProperty.Register(
            "ShowDescriptions",
            typeof(bool),
            typeof(FluentStepBar),
            new FrameworkPropertyMetadata(true, OnOrientationChanged));

        public bool ShowDescriptions
        {
            get { return (bool)GetValue(ShowDescriptionsProperty); }
            set { SetValue(ShowDescriptionsProperty, value); }
        }

        /// <summary>步骤数量，至少按 1 计算以免除零。</summary>
        [Browsable(false)]
        public int Count
        {
            get { return Math.Max(1, _steps.Count); }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            int count = Count;
            bool horizontal = Orientation == FluentStepBarOrientation.Horizontal;

            double width = double.IsInfinity(availableSize.Width)
                ? (horizontal ? Math.Max(PreferredWidth, count * 96) : 200)
                : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height)
                ? (horizontal ? (ShowDescriptions ? PreferredHeight : PreferredHeight - DescriptionHeight) : Math.Max(140, count * 60))
                : availableSize.Height;

            return new Size(width, height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                if (_steps.Count == 0)
                {
                    return;
                }

                if (Orientation == FluentStepBarOrientation.Horizontal)
                {
                    RenderHorizontal(drawingContext);
                }
                else
                {
                    RenderVertical(drawingContext);
                }
            }
        }

        private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentStepBar)d;
            bar.InvalidateMeasure();
            bar.InvalidateVisual();
        }

        private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            InvalidateMeasure();
            InvalidateVisual();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        private void RenderHorizontal(DrawingContext drawingContext)
        {
            int count = Count;
            double centerY = MarkerSize / 2 + 4;
            double first = ActualWidth / (count * 2);
            double stride = count > 1 ? (ActualWidth - first * 2) / (count - 1) : 0;

            // 每段单独一个 Pen：DrawingContext 在批次提交时才读取 Pen 的值，
            // 复用同一个 Pen 中途改 Brush 会让所有已提交的线段都用最后一次的颜色。
            var donePen = new Pen(Palette.SystemAccentColorPrimaryBrush, LineThickness);
            var todoPen = new Pen(Palette.DividerStrokeDefaultBrush, LineThickness);
            for (int i = 0; i < count - 1; i++)
            {
                double x = first + i * stride + MarkerSize / 2;
                double to = first + (i + 1) * stride - MarkerSize / 2;
                drawingContext.DrawLine(Reached(i) ? donePen : todoPen, new Point(x, centerY), new Point(Math.Max(x, to), centerY));
            }

            for (int i = 0; i < count; i++)
            {
                var center = new Point(first + i * stride, centerY);
                RenderMarker(drawingContext, center, i);
                double textWidth = stride > 0 ? Math.Max(60, stride - 8) : ActualWidth / count;
                double top = centerY + MarkerSize / 2 + 6;
                RenderCaption(drawingContext, i, center.X - textWidth / 2, top, textWidth, TextAlignment.Center);
            }
        }

        private void RenderVertical(DrawingContext drawingContext)
        {
            int count = Count;
            double first = ActualHeight / (count * 2);
            double stride = count > 1 ? (ActualHeight - first * 2) / (count - 1) : 0;
            double x = MarkerSize / 2 + 4;

            var donePen = new Pen(Palette.SystemAccentColorPrimaryBrush, LineThickness);
            var todoPen = new Pen(Palette.DividerStrokeDefaultBrush, LineThickness);
            for (int i = 0; i < count - 1; i++)
            {
                double y = first + i * stride + MarkerSize / 2;
                double to = first + (i + 1) * stride - MarkerSize / 2;
                drawingContext.DrawLine(Reached(i) ? donePen : todoPen, new Point(x, y), new Point(x, Math.Max(y, to)));
            }

            for (int i = 0; i < count; i++)
            {
                var center = new Point(x, first + i * stride);
                RenderMarker(drawingContext, center, i);
                double textWidth = Math.Max(60, ActualWidth - x - MarkerSize);
                RenderCaption(drawingContext, i, x + MarkerSize / 2 + 10, center.Y - 10, textWidth, TextAlignment.Left);
            }
        }

        private void RenderMarker(DrawingContext drawingContext, Point center, int index)
        {
            bool done = index < StepIndex || Status == FluentStepStatus.Success;
            bool current = index == StepIndex && Status != FluentStepStatus.Success;
            bool failed = current && Status == FluentStepStatus.Error;
            double radius = MarkerSize / 2;

            Brush fill;
            Brush content;
            if (failed)
            {
                fill = Palette.SystemFillCriticalBrush;
                content = Brushes.White;
            }
            else if (done || current)
            {
                fill = Palette.SystemAccentColorPrimaryBrush;
                content = Palette.TextOnAccentPrimaryBrush;
            }
            else
            {
                fill = Palette.ControlFillSecondaryBrush;
                content = IsEnabled ? Palette.TextFillSecondaryBrush : Palette.TextFillDisabledBrush;
            }

            drawingContext.DrawEllipse(fill, null, center, radius, radius);
            if (!done && !current)
            {
                drawingContext.DrawEllipse(null, new Pen(Palette.ControlStrokeDefaultBrush, 1), center, radius - 0.5, radius - 0.5);
            }

            if (done && !current)
            {
                FormattedText glyph = NewText(FluentTypography.Glyph((int)SymbolRegular.Checkmark24), content,
                    FluentTypography.RegularIcon, MarkerFontSize * 0.75, FontWeights.Normal, MarkerSize);
                DrawCentered(drawingContext, glyph, center);
                return;
            }

            FormattedText number = NewText((index + 1).ToString(CultureInfo.InvariantCulture), content,
                FluentTypography.Text, FluentTypography.BodySize, FontWeights.SemiBold, MarkerSize);
            DrawCentered(drawingContext, number, center);
        }

        private void RenderCaption(DrawingContext drawingContext, int index, double x, double top, double textWidth, TextAlignment alignment)
        {
            Brush titleColor = !IsEnabled
                ? Palette.TextFillDisabledBrush
                : Reached(index) ? Palette.TextFillPrimaryBrush : Palette.TextFillSecondaryBrush;
            string title = index < _steps.Count ? _steps[index] : string.Empty;

            FormattedText titleText = NewText(title, titleColor, FluentTypography.Text, FluentTypography.BodySize,
                FontWeights.SemiBold, textWidth, alignment);
            drawingContext.DrawText(titleText, new Point(x, top));

            if (!ShowDescriptions || index >= _descriptions.Count)
            {
                return;
            }

            FormattedText detail = NewText(_descriptions[index], Palette.TextFillSecondaryBrush, FluentTypography.Text,
                FluentTypography.CaptionSize, FontWeights.Normal, textWidth, alignment);
            drawingContext.DrawText(detail, new Point(x, top + CaptionHeight));
        }

        /// <summary>该索引之前的连线是否已经走过（含整体成功）。</summary>
        private bool Reached(int index)
        {
            return index < StepIndex || Status == FluentStepStatus.Success;
        }

        private static FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }

        // net46 没有 VisualTreeHelper.GetDpi，取组成变换的 M11（等于 DPI/96）在四个目标框架上行为一致
        private FormattedText NewText(string text, Brush brush, FontFamily family, double size, FontWeight weight, double maxWidth)
        {
            return NewText(text, brush, family, size, weight, maxWidth, TextAlignment.Center);
        }

        private FormattedText NewText(string text, Brush brush, FontFamily family, double size, FontWeight weight, double maxWidth, TextAlignment alignment)
        {
            return FluentPainting.Text(text, brush, family, size, weight, maxWidth, alignment, this);
        }

        private static void DrawCentered(DrawingContext drawingContext, FormattedText text, Point center)
        {
            FluentPainting.DrawCentered(drawingContext, text, center);
        }
    }
}
