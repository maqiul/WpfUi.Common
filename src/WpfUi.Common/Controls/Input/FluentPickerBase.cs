using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 日期 / 时间选择器的公共壳子（对应 WinformUi 里几个 picker 共用的那套绘制）：
    /// 圆角控件填充 + 立体描边 + 右侧字形 + 键盘焦点框，外加一个统一的浮层宿主。
    /// <para>
    /// 三个 picker 的常态/悬停/展开取色完全一致，只有内容和浮层里的东西不同，
    /// 所以把壳子与浮层收敛到这里，派生类只写自己的排版与选项。
    /// </para>
    /// </summary>
    [ToolboxItem(false)]
    public abstract class FluentPickerBase : Control
    {
        private Popup _popup;
        private bool _isDropDownOpen;
        private bool _focusWithKeyboard;
        private bool _openOnRelease;

        static FluentPickerBase()
        {
            CursorProperty.OverrideMetadata(typeof(FluentPickerBase), new FrameworkPropertyMetadata(Cursors.Arrow));
        }

        /// <summary>创建选择器壳子。</summary>
        protected FluentPickerBase()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            // 自绘控件拿不到模板里的 DynamicResource，排版参数直接引用主题键，切主题才会跟着换
            this.SetResourceReference(Control.FontFamilyProperty, "UiTextFontFamily");
            this.SetResourceReference(Control.FontSizeProperty, "BodyFontSize");
            IsEnabledChanged += delegate { InvalidateVisual(); };
            // 焦点环看的是 IsKeyboardFocused，Tab 进来和走开都不会触发布局，必须自己重绘
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
            Loaded += delegate { ApplicationThemeManager.ThemeChanged += OnThemeChanged; };
            Unloaded += delegate { ApplicationThemeManager.ThemeChanged -= OnThemeChanged; };
        }

        /// <summary>指针是否停在本控件上（悬停与展开共用同一档填充色）。</summary>
        protected bool IsPointerOver { get; private set; }

        /// <summary>浮层是否打开。</summary>
        public bool IsDropDownOpen
        {
            get { return _isDropDownOpen; }
        }

        /// <summary>当前主题调色板。</summary>
        protected FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }

        /// <summary>外壳包围盒：内缩半像素，让 1 像素描边压在像素边界上不发虚。</summary>
        protected Rect ShellRect
        {
            get { return new Rect(0.5, 0.5, Math.Max(0, ActualWidth - 1), Math.Max(0, ActualHeight - 1)); }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>画外壳填充：禁用 / 悬停或展开 / 常态三档。</summary>
        protected void DrawShellFill(DrawingContext drawingContext)
        {
            Brush fill;
            if (!IsEnabled)
            {
                fill = Palette.ControlFillDisabledBrush;
            }
            else if (IsPointerOver || _isDropDownOpen)
            {
                fill = Palette.ControlFillSecondaryBrush;
            }
            else
            {
                fill = Palette.ControlFillDefaultBrush;
            }

            FluentPainting.FillRoundedRect(drawingContext, fill, ShellRect, FluentMetrics.ControlCornerRadius);
        }

        /// <summary>画立体描边。</summary>
        protected void DrawShellBorder(DrawingContext drawingContext)
        {
            FluentPainting.DrawElevationBorder(drawingContext, Palette, ShellRect, FluentMetrics.ControlCornerRadius);
        }

        /// <summary>键盘聚焦时在壳子外圈补一层 Fluent 焦点框。</summary>
        protected void DrawShellFocus(DrawingContext drawingContext)
        {
            if (!IsKeyboardFocused || !_focusWithKeyboard || _isDropDownOpen)
            {
                return;
            }

            Rect bounds = ShellRect;
            var ring = new Rect(bounds.X + 1, bounds.Y + 1, Math.Max(0, bounds.Width - 2), Math.Max(0, bounds.Height - 2));
            FluentPainting.DrawFocusVisual(drawingContext, Palette, ring, FluentMetrics.ControlCornerRadius);
        }

        /// <summary>在矩形内垂直居中画一行文字，超宽省略。</summary>
        protected void DrawText(DrawingContext drawingContext, string text, Brush brush, Rect rect, TextAlignment alignment)
        {
            DrawText(drawingContext, text, brush, rect, alignment, FontWeights.Normal);
        }

        /// <summary>在矩形内垂直居中画一行文字，可指定字重。</summary>
        protected void DrawText(DrawingContext drawingContext, string text, Brush brush, Rect rect, TextAlignment alignment, FontWeight weight)
        {
            FormattedText formatted = FluentPainting.Text(
                text,
                brush,
                FontFamily,
                FontSize,
                weight,
                rect.Width,
                alignment,
                this);
            drawingContext.DrawText(formatted, new Point(rect.X, rect.Y + Math.Max(0, (rect.Height - formatted.Height) / 2)));
        }

        /// <summary>在矩形正中画一个内嵌图标字形。</summary>
        protected void DrawGlyph(DrawingContext drawingContext, SymbolRegular symbol, Brush brush, double size, Rect rect)
        {
            FluentPainting.DrawGlyph(drawingContext, FluentTypography.Glyph((int)symbol), brush, size, rect, this);
        }

        /// <summary>宽度不受约束时的首选宽度，与 WinformUi 各 picker 的默认宽度一致。</summary>
        protected virtual double PreferredShellWidth
        {
            get { return 200; }
        }

        /// <summary>高度不受约束时的首选高度（标准控件高）。</summary>
        protected virtual double PreferredShellHeight
        {
            get { return FluentMetrics.ControlHeight; }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? PreferredShellWidth : availableSize.Width;
            double height = double.IsInfinity(availableSize.Height) ? PreferredShellHeight : availableSize.Height;
            return new Size(width, height);
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            IsPointerOver = true;
            InvalidateVisual();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            IsPointerOver = false;
            InvalidateVisual();
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton != MouseButton.Left || !IsEnabled)
            {
                return;
            }

            _focusWithKeyboard = false;
            Focus();
            if (_isDropDownOpen)
            {
                // 浮层已经开着：先就地收掉，别等 Popup 自己的「点外面就关」异步把它关掉后再被这次松手弹回来。
                // 收完之后要不要重开，交给派生类判断（分段选择器点在另一段上就该换一段）。
                bool reopen = ShouldReopenDropDown(e.GetPosition(this));
                CloseDropDown();
                if (!reopen)
                {
                    _openOnRelease = false;
                    e.Handled = true;
                    return;
                }
            }

            _openOnRelease = true;
            CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!_openOnRelease)
            {
                return;
            }

            _openOnRelease = false;
            ReleaseMouseCapture();

            // 按住后拖出去松手不算「点开」
            if (new Rect(0, 0, ActualWidth, ActualHeight).Contains(e.GetPosition(this)))
            {
                OpenDropDownCore();
            }

            e.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            _openOnRelease = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            _focusWithKeyboard = true;
            switch (e.Key)
            {
                case Key.Space:
                case Key.Enter:
                case Key.F4:
                    if (_isDropDownOpen)
                    {
                        CloseDropDown();
                    }
                    else
                    {
                        OpenDropDownCore();
                    }

                    e.Handled = true;
                    break;
                case Key.Escape:
                    if (_isDropDownOpen)
                    {
                        CloseDropDown();
                        e.Handled = true;
                    }

                    break;
            }

            InvalidateVisual();
        }

        /// <summary>
        /// 派生类构建浮层内容。点击控件或按空格/回车/F4 时调用。
        /// </summary>
        /// <returns>浮层内部内容；返回 null 表示本次不打开。</returns>
        protected abstract FrameworkElement CreateDropDownContent();

        /// <summary>浮层宽度；默认不小于控件自身宽度。</summary>
        protected virtual double GetDropDownWidth()
        {
            return ActualWidth;
        }

        /// <summary>浮层相对控件左缘的水平偏移，分段选择器用它对齐到自己那一段。</summary>
        protected virtual double DropDownHorizontalOffset
        {
            get { return 0; }
        }

        /// <summary>浮层内容与卡片边框之间的留白，与 WinformUi 弹层的 4px 内边距一致。</summary>
        protected virtual Thickness DropDownPadding
        {
            get { return new Thickness(4); }
        }

        /// <summary>
        /// 打开浮层前的准备钩子：派生类在这里决定要展开哪一段、哪一列。
        /// 返回 false 表示本次不打开（例如点击落在分段选择器的段间隙上）。
        /// </summary>
        protected virtual bool PrepareDropDown()
        {
            return true;
        }

        /// <summary>
        /// 浮层已经打开时又按了一次控件：返回 true 表示这次按下之后要按新落点重新打开（换一段），
        /// 返回 false 表示这就是「收起」。默认收起，与日历框、时间框这类单浮层控件一致。
        /// </summary>
        protected virtual bool ShouldReopenDropDown(Point position)
        {
            return false;
        }

        /// <summary>打开浮层。</summary>
        protected void OpenDropDownCore()
        {
            if (!PrepareDropDown())
            {
                return;
            }

            FrameworkElement content = CreateDropDownContent();
            if (content == null)
            {
                return;
            }

            if (_popup == null)
            {
                _popup = new Popup
                {
                    PlacementTarget = this,
                    Placement = PlacementMode.Bottom,
                    StaysOpen = false,
                    AllowsTransparency = true,
                    // 必须可聚焦：不可聚焦的浮层窗口第一次按下会被「激活窗口」吞掉，
                    // 按钮靠抬起仍能触发，但列表项是在按下时选中，于是永远点不动。
                    Focusable = true,
                    VerticalOffset = 4
                };
                _popup.Closed += OnPopupClosed;
            }

            var surface = new Border();
            surface.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillQuarternaryBrush");
            surface.SetResourceReference(Border.BorderBrushProperty, "CardElevationBorderBrush");
            surface.SetResourceReference(Border.BorderThicknessProperty, "ControlBorderThickness");
            surface.SetResourceReference(Border.CornerRadiusProperty, "OverlayCornerRadius");
            surface.SnapsToDevicePixels = true;
            surface.Padding = DropDownPadding;
            surface.Child = content;

            double width = Math.Max(ActualWidth, GetDropDownWidth());
            if (!double.IsNaN(width) && width > 0)
            {
                surface.Width = width;
            }

            _popup.Child = surface;
            _popup.HorizontalOffset = DropDownHorizontalOffset;
            _popup.IsOpen = true;
            _isDropDownOpen = true;
            InvalidateVisual();
        }

        /// <summary>
        /// 关闭浮层。状态在这里就地清掉：Popup.Closed 要等消息泵走完才发，
        /// 派生类在选完条目后立刻 CloseDropDown 并读 IsDropDownOpen 会读到旧值。
        /// </summary>
        protected void CloseDropDown()
        {
            if (_popup != null)
            {
                _popup.IsOpen = false;
            }

            if (!_isDropDownOpen)
            {
                return;
            }

            _isDropDownOpen = false;
            OnDropDownClosed();
            InvalidateVisual();
        }

        /// <summary>浮层关闭后调用，用于释放派生类挂在里面的状态。</summary>
        protected virtual void OnDropDownClosed()
        {
        }

        private void OnPopupClosed(object sender, EventArgs e)
        {
            if (!_isDropDownOpen)
            {
                return;
            }

            _isDropDownOpen = false;
            OnDropDownClosed();
            InvalidateVisual();
        }

        /// <summary>
        /// 造一个 Fluent 风格的单列选项列表，条目样式与自动建议框共用一套。
        /// </summary>
        protected static ListBox CreateOptionList(double itemWidth, double height)
        {
            var list = new ListBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                SelectionMode = SelectionMode.Single,
                Width = double.IsNaN(itemWidth) ? double.NaN : itemWidth,
                Height = height
            };
            ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
            list.SetResourceReference(ItemsControl.ItemContainerStyleProperty, "FluentSuggestionItemStyle");

            // 条目样式刻意把 Focusable 设为 false（浮层不该抢走宿主控件的键盘焦点），
            // 但 WPF 的 ListBoxItem 在不可聚焦时 IsSelectable 就是 false：它在按下里把事件标记为已处理，
            // 却根本不写选中项，表现成「悬停有高亮、点了没反应」。所以这里自己接管按下。
            list.AddHandler(Mouse.PreviewMouseDownEvent, new MouseButtonEventHandler(OnOptionPreviewMouseDown), true);
            return list;
        }

        private static void OnOptionPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            ListBox list = (ListBox)sender;
            ListBoxItem item = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (item == null)
            {
                return;
            }

            list.SelectedItem = item.DataContext;
            e.Handled = true;
        }
    }
}
