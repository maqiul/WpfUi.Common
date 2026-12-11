using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 圆角图片：在原生 <see cref="Image"/> 外面套一层圆角裁剪与一条发丝描边，
    /// 对应蓝本 WinformUi 的 <c>FluentPictureBox</c>（蓝本是 <c>PictureBox</c> + <c>Graphics.SetClip</c>）。
    /// <para>
    /// 属性映射：<c>PictureBox.Image</c> → <see cref="Image.Source"/>；<c>PictureBoxSizeMode.Zoom</c> →
    /// <see cref="Image.Stretch"/>（构造预设为 <see cref="Stretch.Uniform"/>，与蓝本一致）；
    /// <c>CornerRadius</c> 沿用蓝本的整数 DIP 语义，0 表示既不裁剪也不描边。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Source")]
    [Description("带圆角裁剪与描边的图片。")]
    public class FluentPictureBox : Image
    {
        /// <summary><see cref="CornerRadius"/> 的依赖属性。</summary>
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(int),
            typeof(FluentPictureBox),
            new PropertyMetadata(0, OnCornerRadiusChanged, OnCoerceCornerRadius));

        private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentPictureBox box = (FluentPictureBox)d;
            box.InvalidateArrange();
            box.InvalidateVisual();
        }

        /// <summary>蓝本在 setter 里把负值夹到 0，这里用强制回调做到属性读回也永远是合法半径。</summary>
        private static object OnCoerceCornerRadius(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return value < 0 ? 0 : value;
        }

        /// <summary>创建圆角图片，<see cref="Stretch"/> 预设为等比缩放。</summary>
        public FluentPictureBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Stretch = Stretch.Uniform;

            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>圆角半径（DIP）。为 0 时不裁剪、不描边；负值按 0 处理。</summary>
        [Category("Fluent UI")]
        [Description("圆角半径（DIP），0 表示不裁剪、不描边。")]
        public int CornerRadius
        {
            get { return (int)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            // 描边取的是主题令牌，换肤后必须重画
            InvalidateVisual();
        }

        /// <summary>按最终摆放区域生成圆角裁剪几何；半径为 0 时清除裁剪。</summary>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Size size = base.ArrangeOverride(arrangeBounds);
            int radius = CornerRadius;
            Clip = radius > 0 ? new RectangleGeometry(new Rect(size), radius, radius) : null;
            return size;
        }

        /// <summary>画完图像本体后补一圈圆角发丝描边（内缩 0.5 DIP，与蓝本一致）。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            int radius = CornerRadius;
            if (radius <= 0)
            {
                return;
            }

            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            Pen pen = new Pen(ApplicationThemeManager.Palette.DividerStrokeDefaultBrush, 1d);
            pen.Freeze();
            drawingContext.DrawRoundedRectangle(
                null,
                pen,
                new Rect(0.5, 0.5, Math.Max(0, width - 1d), Math.Max(0, height - 1d)),
                radius,
                radius);
        }
    }
}
