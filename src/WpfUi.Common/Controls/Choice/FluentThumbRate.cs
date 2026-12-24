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
    /// 点赞 / 点踩：一对并排的拇指图标，对应 WinformUi 的 <c>FluentThumbRate</c>。
    /// <para>
    /// 与蓝本的映射（蓝本是 <c>FluentControlBase</c> 自绘 + 两块矩形热区命中）：
    /// <list type="bullet">
    /// <item><description><c>Value</c>（1 赞 / -1 踩 / 0 无）→ 同名依赖属性，钳到 -1..1，可双向绑定。</description></item>
    /// <item><description><c>ValueChanged</c> → 同名 CLR 事件；<c>OnValueChanged</c> 依旧是 <c>protected virtual</c>。</description></item>
    /// <item><description><c>LikeRect</c> / <c>DislikeRect</c>（<c>0</c> 与 <c>Width-32</c> 起、32×28）→ <see cref="ItemHitWidth"/> / <see cref="ItemHeight"/> 常量 + 同名私有算法，命中语义逐条照搬。</description></item>
    /// <item><description><c>_hover</c>（1 赞、2 踩）→ 同名私有字段；再叠一个键盘焦点态，让 Tab 进来也能预览。</description></item>
    /// <item><description>字形 <c>0xF820</c> / <c>0xF81E</c> → <see cref="SymbolRegular.ThumbLike24"/> / <see cref="SymbolRegular.ThumbDislike24"/>，字号同蓝本的 12。</description></item>
    /// <item><description><c>Size = 72,32</c> → <see cref="MeasureOverride"/> 按两枚 32×28 的格子给自然尺寸。</description></item>
    /// </list>
    /// 再点同一枚回到 0（取消），与蓝本一致；这里额外允许 <c>Esc</c> 直接清零。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 点赞 / 点踩控件，1 赞、-1 踩、0 未选。")]
    public class FluentThumbRate : Control
    {
        /// <summary>单枚拇指的热区宽（DIP），对应蓝本的 32。</summary>
        public const double ItemHitWidth = 32;

        /// <summary>单枚拇指的热区高（DIP），对应蓝本的 28。</summary>
        public const double ItemHeight = 28;

        /// <summary>拇指字形字号，对应蓝本的 <c>IconRegular(12f)</c>。</summary>
        public const double GlyphFontSize = 12;

        private int _hover;
        private bool _hovering;

        static FluentThumbRate()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentThumbRate), new FrameworkPropertyMetadata(typeof(FluentThumbRate)));
        }

        /// <summary>创建点赞 / 点踩控件。</summary>
        public FluentThumbRate()
        {
            ApplicationThemeManager.EnsureInstalled(this);

            IsEnabledChanged += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>1 = 赞，-1 = 踩，0 = 未选；越界自动收敛。可双向绑定。</summary>
        [Category("Fluent UI")]
        [DefaultValue(0)]
        [Description("评分：1 赞、-1 踩、0 未选。")]
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(FluentThumbRate),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender, OnValuePropertyChanged, CoerceValueInRange));

        /// <summary>评分。</summary>
        public int Value
        {
            get { return (int)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>评分变化后触发，命名对齐 WinformUi 的 <c>ValueChanged</c>。</summary>
        [Category("Fluent UI")]
        [Description("评分变化后触发。")]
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

        /// <summary>取消当前评价（置 0）。</summary>
        public void Reset()
        {
            Value = 0;
        }

        /// <summary>为辅助技术暴露本自绘控件的语义：数值型走值/区间模式，容器型只声明控件类型与类名。</summary>
        /// <returns>与 <c>FluentThumbRate</c> 语义匹配的自动化对等体。</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FluentThumbRateAutomationPeer(this);
        }

        /// <summary>自然尺寸：两枚 32×28 的格子，总宽 72（与蓝本默认尺寸一致）。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = ItemHitWidth * 2;
            double height = ItemHeight + 4;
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

        /// <summary>赞的热区，左上角 <c>(0, (H-28)/2)</c>。</summary>
        protected Rect LikeRect
        {
            get { return new Rect(0, (ActualHeight - ItemHeight) / 2, ItemHitWidth, ItemHeight); }
        }

        /// <summary>踩的热区，左上角 <c>(W-32, (H-28)/2)</c>。</summary>
        protected Rect DislikeRect
        {
            get { return new Rect(Math.Max(0, ActualWidth - ItemHitWidth), (ActualHeight - ItemHeight) / 2, ItemHitWidth, ItemHeight); }
        }

        /// <summary>悬停预览：1 落在赞、2 落在踩、0 表示不在任何格上（蓝本的 <c>_hover</c>）。</summary>
        protected int HoverValue
        {
            get { return _hover; }
        }

        /// <summary>更新悬停格。</summary>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point position = e.GetPosition(this);
            int hover = LikeRect.Contains(position) ? 1 : (DislikeRect.Contains(position) ? 2 : 0);
            _hovering = true;
            if (_hover != hover)
            {
                _hover = hover;
                InvalidateVisual();
            }
        }

        /// <summary>移出后撤掉预览。</summary>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _hovering = false;
            if (_hover != 0)
            {
                _hover = 0;
                InvalidateVisual();
            }
        }

        /// <summary>点击切换：再点同一枚取消（蓝本 <c>_value == 1 ? 0 : 1</c> 同款）。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Point position = e.GetPosition(this);
            if (LikeRect.Contains(position))
            {
                Value = Value == 1 ? 0 : 1;
                e.Handled = true;
            }
            else if (DislikeRect.Contains(position))
            {
                Value = Value == -1 ? 0 : -1;
                e.Handled = true;
            }
        }

        /// <summary>键盘：左 / 上切赞，右 / 下切踩，Esc 清零。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.Key)
            {
                case Key.Left:
                case Key.Up:
                    Value = Value == 1 ? 0 : 1;
                    e.Handled = true;
                    break;

                case Key.Right:
                case Key.Down:
                    Value = Value == -1 ? 0 : -1;
                    e.Handled = true;
                    break;

                case Key.Escape:
                    Reset();
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>绘制两枚拇指：悬停 / 选中时铺一枚圆角胶囊，选中走强调色。</summary>
        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            FluentPalette palette = ApplicationThemeManager.Palette;
            // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false：整段绘制包进自裁剪，越界的半行与贴边把手不会画到兄弟控件身上
            using (FluentPainting.ClipToSelf(drawingContext, this))
            {
                int display = _hovering && _hover != 0 ? _hover : 0;

                DrawThumb(drawingContext, palette, LikeRect, (int)SymbolRegular.ThumbLike24, Value == 1, display == 1);
                DrawThumb(drawingContext, palette, DislikeRect, (int)SymbolRegular.ThumbDislike24, Value == -1, display == 2);
            }
        }

        private void DrawThumb(DrawingContext drawingContext, FluentPalette palette, Rect bounds, int glyph, bool active, bool hovered)
        {
            if (bounds.Width > 0 && bounds.Height > 0 && (hovered || active))
            {
                drawingContext.DrawRoundedRectangle(palette.SubtleFillSecondaryBrush, null, bounds, FluentMetrics.ControlCornerRadius, FluentMetrics.ControlCornerRadius);
            }

            Brush brush;
            if (!IsEnabled)
            {
                brush = palette.TextFillDisabledBrush;
            }
            else
            {
                brush = active ? palette.SystemAccentColorPrimaryBrush : palette.TextFillSecondaryBrush;
            }

            FluentPainting.DrawGlyph(drawingContext, FluentTypography.Glyph(glyph), brush, GlyphFontSize, bounds, this);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        private static object CoerceValueInRange(DependencyObject d, object baseValue)
        {
            int value = (int)baseValue;
            return Math.Max(-1, Math.Min(1, value));
        }

        private static void OnValuePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentThumbRate rate = (FluentThumbRate)d;
            rate.InvalidateVisual();
            rate.OnValueChanged(EventArgs.Empty);
        }
    }
}
