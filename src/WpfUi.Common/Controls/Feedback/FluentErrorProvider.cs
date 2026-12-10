using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>错误图标的闪烁策略，对应 WinForms 的 <c>ErrorBlinkStyle</c>。</summary>
    public enum FluentErrorBlinkStyle
    {
        /// <summary>从不闪烁。</summary>
        NeverBlink,
        /// <summary>始终闪烁。</summary>
        AlwaysBlink,
        /// <summary>仅在错误文案变化时闪几下（WinformUi 默认）。</summary>
        BlinkIfDifferentError
    }

    /// <summary>错误状态变化事件的参数。</summary>
    public sealed class FluentErrorChangedEventArgs : EventArgs
    {
        /// <summary>构造事件参数。</summary>
        public FluentErrorChangedEventArgs(FrameworkElement element)
        {
            Element = element;
        }

        /// <summary>状态发生变化的控件。</summary>
        public FrameworkElement Element { get; private set; }
    }

    /// <summary>
    /// 验证错误提供器：给控件描一圈严重色边框，右上角放一个错误字形，
    /// 并把文案挂到控件的 ToolTip 上。对应 WinformUi 的 <c>FluentErrorProvider</c>。
    /// WPF 侧改用装饰器（Adorner）绘制，不再侵入控件自身的 OnPaint；
    /// 图标也不再是位图，而是跟随主题的 <see cref="SymbolRegular"/> 字形。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 验证错误提供器，SetError 给控件加红框、错误字形与悬停提示。")]
    public class FluentErrorProvider : Component
    {
        /// <summary>图标默认内边距（WinformUi 同款 2）。</summary>
        public const double DefaultIconPadding = 2;

        /// <summary>闪烁间隔毫秒。</summary>
        public const int BlinkIntervalMs = 500;

        /// <summary>文案变化时的闪烁次数。</summary>
        public const int BlinkTickCount = 4;

        /// <summary>图标默认字号。</summary>
        public const double DefaultIconSize = 16;

        private readonly Dictionary<FrameworkElement, ErrorEntry> _entries = new Dictionary<FrameworkElement, ErrorEntry>();
        private readonly DispatcherTimer _timer;
        private SymbolRegular _iconSymbol = SymbolRegular.ErrorCircle24;
        private double _iconPadding = DefaultIconPadding;
        private double _iconSize = DefaultIconSize;
        private FluentErrorBlinkStyle _blinkStyle = FluentErrorBlinkStyle.BlinkIfDifferentError;
        private int _blinkTicks;
        private bool _iconVisible = true;
        private bool _disposed;

        /// <summary>构造提供器，需要挂在窗口生命周期上（Component 会被容器回收）。</summary>
        public FluentErrorProvider()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BlinkIntervalMs) };
            _timer.Tick += OnTimerTick;
            ApplicationThemeManager.ThemeChanged += OnThemeChanged;
        }

        /// <summary>某个控件的错误状态发生变化。</summary>
        [Category("Fluent UI")]
        public event EventHandler<FluentErrorChangedEventArgs> ErrorChanged;

        /// <summary>错误字形，默认叉圈。</summary>
        [Category("Fluent UI")]
        [DefaultValue(SymbolRegular.ErrorCircle24)]
        public SymbolRegular IconSymbol
        {
            get { return _iconSymbol; }
            set
            {
                ThrowIfDisposed();
                if (_iconSymbol != value)
                {
                    _iconSymbol = value;
                    foreach (ErrorEntry entry in _entries.Values)
                    {
                        entry.RefreshIcon(_iconSymbol, _iconSize, _iconPadding);
                    }
                }
            }
        }

        /// <summary>图标与控件右上角的间隙。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultIconPadding)]
        public double IconPadding
        {
            get { return _iconPadding; }
            set
            {
                ThrowIfDisposed();
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException("value");
                }

                if (Math.Abs(_iconPadding - value) > double.Epsilon)
                {
                    _iconPadding = value;
                    InvalidateErrorElements();
                }
            }
        }

        /// <summary>图标字号。</summary>
        [Category("Fluent UI")]
        [DefaultValue(DefaultIconSize)]
        public double IconSize
        {
            get { return _iconSize; }
            set
            {
                ThrowIfDisposed();
                if (Math.Abs(_iconSize - value) > double.Epsilon)
                {
                    _iconSize = value;
                    foreach (ErrorEntry entry in _entries.Values)
                    {
                        entry.RefreshIcon(_iconSymbol, _iconSize, _iconPadding);
                    }
                }
            }
        }

        /// <summary>闪烁策略。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentErrorBlinkStyle.BlinkIfDifferentError)]
        public FluentErrorBlinkStyle BlinkStyle
        {
            get { return _blinkStyle; }
            set
            {
                ThrowIfDisposed();
                if (_blinkStyle != value)
                {
                    _blinkStyle = value;
                    _iconVisible = true;
                    _blinkTicks = 0;
                    ApplyIconVisibility();
                    UpdateBlinking();
                }
            }
        }

        /// <summary>当前挂了错误的控件数。</summary>
        [Browsable(false)]
        public int ErrorCount
        {
            get { return _entries.Count; }
        }

        /// <summary>设置或清除某个控件的错误（空文案即清除）。</summary>
        public void SetError(FrameworkElement element, string message)
        {
            if (element == null)
            {
                throw new ArgumentNullException("element");
            }

            ThrowIfDisposed();

            bool clear = string.IsNullOrEmpty(message);
            string previous = GetError(element);
            if (clear && previous == null)
            {
                return;
            }

            if (!clear && previous == message)
            {
                return;
            }

            if (clear)
            {
                _blinkTicks = 0;
                RemoveEntry(element);
            }
            else
            {
                AddEntry(element, message, previous);
            }

            UpdateBlinking();
            ErrorChanged?.Invoke(this, new FluentErrorChangedEventArgs(element));
        }

        /// <summary>取回当前错误文案，没有则返回空。</summary>
        public string GetError(FrameworkElement element)
        {
            if (element == null)
            {
                throw new ArgumentNullException("element");
            }

            ErrorEntry entry;
            return _entries.TryGetValue(element, out entry) ? entry.Message : null;
        }

        /// <summary>清除某个控件的错误。</summary>
        public void ClearError(FrameworkElement element)
        {
            SetError(element, null);
        }

        /// <summary>清除全部错误。</summary>
        public void ClearErrors()
        {
            if (_disposed)
            {
                return;
            }

            var elements = new List<FrameworkElement>(_entries.Keys);
            foreach (FrameworkElement element in elements)
            {
                RemoveEntry(element);
                ErrorChanged?.Invoke(this, new FluentErrorChangedEventArgs(element));
            }

            if (elements.Count > 0)
            {
                UpdateBlinking();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                ApplicationThemeManager.ThemeChanged -= OnThemeChanged;
                _timer.Stop();
                _timer.Tick -= OnTimerTick;

                foreach (ErrorEntry entry in new List<ErrorEntry>(_entries.Values))
                {
                    Detach(entry);
                }

                _entries.Clear();
                ErrorChanged = null;
            }

            base.Dispose(disposing);
        }

        private void AddEntry(FrameworkElement element, string message, string previous)
        {
            ErrorEntry entry;
            if (!_entries.TryGetValue(element, out entry))
            {
                entry = new ErrorEntry(element, _iconSymbol, _iconSize, _iconPadding);
                // ToolTip 是继承型属性，只能用「本地值」判断控件自己是否设过，清除时才不误伤
                entry.ToolTipWasSet = element.ReadLocalValue(FrameworkElement.ToolTipProperty) != DependencyProperty.UnsetValue;
                entry.PreviousToolTip = element.ToolTip;
                _entries.Add(element, entry);
                element.Loaded += OnElementLoaded;
                element.Unloaded += OnElementUnloaded;
            }

            entry.Message = message;
            element.ToolTip = message;

            bool blink = _blinkStyle == FluentErrorBlinkStyle.AlwaysBlink
                || (_blinkStyle == FluentErrorBlinkStyle.BlinkIfDifferentError && previous != null && previous != message);

            if (blink && _blinkStyle != FluentErrorBlinkStyle.AlwaysBlink)
            {
                _blinkTicks = BlinkTickCount;
            }

            _iconVisible = !blink;
            entry.Attach(element);
            entry.ApplyIconVisibility(_iconVisible);
        }

        private void RemoveEntry(FrameworkElement element)
        {
            ErrorEntry entry;
            if (!_entries.TryGetValue(element, out entry))
            {
                return;
            }

            _entries.Remove(element);
            Detach(entry);
        }

        private void Detach(ErrorEntry entry)
        {
            entry.Element.Loaded -= OnElementLoaded;
            entry.Element.Unloaded -= OnElementUnloaded;
            entry.Detach();
            if (entry.ToolTipWasSet)
            {
                entry.Element.ToolTip = entry.PreviousToolTip;
            }
            else
            {
                entry.Element.ClearValue(FrameworkElement.ToolTipProperty);
            }
        }

        private void OnElementLoaded(object sender, RoutedEventArgs e)
        {
            FrameworkElement element = (FrameworkElement)sender;
            ErrorEntry entry;
            if (_disposed || !_entries.TryGetValue(element, out entry))
            {
                return;
            }

            entry.Attach(element);
            entry.ApplyIconVisibility(_iconVisible);
        }

        private void OnElementUnloaded(object sender, RoutedEventArgs e)
        {
            FrameworkElement element = (FrameworkElement)sender;
            ErrorEntry entry;
            if (!_disposed && _entries.TryGetValue(element, out entry))
            {
                entry.Detach();
            }
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            if (_disposed || _blinkStyle == FluentErrorBlinkStyle.NeverBlink || _entries.Count == 0)
            {
                return;
            }

            _iconVisible = !_iconVisible;
            if (_blinkStyle == FluentErrorBlinkStyle.BlinkIfDifferentError && _blinkTicks > 0 && --_blinkTicks == 0)
            {
                _iconVisible = true;
            }

            ApplyIconVisibility();
            UpdateBlinking();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!_disposed)
            {
                InvalidateErrorElements();
            }
        }

        private void ApplyIconVisibility()
        {
            foreach (ErrorEntry entry in _entries.Values)
            {
                entry.ApplyIconVisibility(_iconVisible);
            }
        }

        private void UpdateBlinking()
        {
            if (_disposed)
            {
                return;
            }

            _timer.IsEnabled = _entries.Count > 0
                && (_blinkStyle == FluentErrorBlinkStyle.AlwaysBlink
                    || (_blinkStyle == FluentErrorBlinkStyle.BlinkIfDifferentError && _blinkTicks > 0));
        }

        private void InvalidateErrorElements()
        {
            if (_disposed)
            {
                return;
            }

            foreach (ErrorEntry entry in _entries.Values)
            {
                entry.Invalidate();
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(FluentErrorProvider));
            }
        }

        /// <summary>一个控件的错误装饰：红框由 OnRender 画，图标是挂在装饰器里的符号图标。</summary>
        private sealed class ErrorEntry
        {
            private readonly ErrorAdorner _adorner;

            public ErrorEntry(FrameworkElement element, SymbolRegular symbol, double size, double padding)
            {
                Element = element;
                _adorner = new ErrorAdorner(element, symbol, size, padding);
            }

            public FrameworkElement Element { get; private set; }

            public string Message { get; set; }

            public object PreviousToolTip { get; set; }

            public bool ToolTipWasSet { get; set; }

            public void Attach(FrameworkElement element)
            {
                AdornerLayer layer = AdornerLayer.GetAdornerLayer(element);
                if (layer != null && !IsAttached)
                {
                    layer.Add(_adorner);
                    _attachedTo = layer;
                }
            }

            private AdornerLayer _attachedTo;

            public bool IsAttached
            {
                get { return _attachedTo != null; }
            }

            public void Detach()
            {
                if (_attachedTo != null)
                {
                    _attachedTo.Remove(_adorner);
                    _attachedTo = null;
                }
            }

            public void ApplyIconVisibility(bool visible)
            {
                _adorner.SetIconVisible(visible);
            }

            public void RefreshIcon(SymbolRegular symbol, double size, double padding)
            {
                _adorner.RefreshIcon(symbol, size, padding);
            }

            public void Invalidate()
            {
                _adorner.InvalidateVisual();
            }
        }

        /// <summary>错误装饰器：控件外框一圈严重色描边 + 右上角错误字形。</summary>
        private sealed class ErrorAdorner : Adorner
        {
            private readonly SymbolIcon _icon;
            private double _padding;

            public ErrorAdorner(FrameworkElement adorned, SymbolRegular symbol, double size, double padding)
                : base(adorned)
            {
                IsHitTestVisible = false;
                _padding = padding;
                _icon = new SymbolIcon(symbol, size);
                _icon.SetResourceReference(IconElement.ForegroundProperty, "SystemFillCriticalBrush");
                AddVisualChild(_icon);
                AddLogicalChild(_icon);
            }

            public void SetIconVisible(bool visible)
            {
                _icon.Visibility = visible ? Visibility.Visible : Visibility.Hidden;
                InvalidateVisual();
            }

            public void RefreshIcon(SymbolRegular symbol, double size, double padding)
            {
                _icon.Symbol = symbol;
                _icon.FontSize = size;
                _padding = padding;
                InvalidateVisual();
                InvalidateArrange();
            }

            protected override int VisualChildrenCount
            {
                get { return 1; }
            }

            protected override Visual GetVisualChild(int index)
            {
                return _icon;
            }

            protected override Size MeasureOverride(Size availableSize)
            {
                _icon.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                return base.MeasureOverride(availableSize);
            }

            protected override Size ArrangeOverride(Size finalSize)
            {
                double width = Math.Min(_icon.DesiredSize.Width, finalSize.Width);
                double height = Math.Min(_icon.DesiredSize.Height, finalSize.Height);
                double x = Math.Max(0, finalSize.Width - width - _padding);
                double y = Math.Max(0, _padding);
                _icon.Arrange(new Rect(x, y, width, height));
                return finalSize;
            }

            protected override void OnRender(DrawingContext drawingContext)
            {
                base.OnRender(drawingContext);
                Size size = AdornedElement.RenderSize;
                if (size.Width <= 0 || size.Height <= 0)
                {
                    return;
                }

                // 主题切换由提供器统一 Invalidate，这里直接取当前调色板
                Pen pen = new Pen(ApplicationThemeManager.Palette.SystemFillCriticalBrush, 1);
                pen.Freeze();
                drawingContext.DrawRectangle(null, pen, new Rect(0.5, 0.5, Math.Max(0, size.Width - 1), Math.Max(0, size.Height - 1)));
            }
        }
    }
}
