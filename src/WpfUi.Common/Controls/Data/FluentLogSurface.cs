using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 日志类控件的自绘行面：把「行高 × 行数」报成自己的尺寸，只画落在视口里的那几行。
    /// <para>
    /// 它是 <see cref="FluentLogView"/> 与 <see cref="FluentConsole"/> 的内部件，放进
    /// <see cref="FluentScrollViewer"/> 的 <c>Content</c> 里：滚动、滚轮、触摸惯性、滚动条显隐
    /// 全部交给 WPF 的 <see cref="ScrollViewer"/>，行本身一个可视元素都不建，所以十万行也不涨。
    /// 视口变化由宿主的 <see cref="ScrollViewer.ScrollChanged"/> 触发重画，
    /// 内容变化由宿主调 <see cref="Refresh"/>。
    /// </para>
    /// </summary>
    internal sealed class LogRowSurface : FrameworkElement
    {
        private readonly Func<int> _rowCount;
        private readonly Func<double> _rowHeight;
        private readonly Action<DrawingContext, int, Rect> _paintRow;
        private ScrollViewer _scroll;
        private bool _viewportPending;

        internal LogRowSurface(Func<int> rowCount, Func<double> rowHeight, Action<DrawingContext, int, Rect> paintRow)
        {
            _rowCount = rowCount;
            _rowHeight = rowHeight;
            _paintRow = paintRow;
            IsHitTestVisible = true;
            Focusable = false;
        }

        /// <summary>挂上滚动宿主（找不到的话退回控件自身绘制，见 <see cref="FluentLogView.OnApplyTemplate"/>）。</summary>
        internal ScrollViewer ScrollHost
        {
            get
            {
                if (_scroll == null)
                {
                    DependencyObject parent = VisualTreeHelper.GetParent(this);
                    while (parent != null)
                    {
                        ScrollViewer candidate = parent as ScrollViewer;
                        if (candidate != null)
                        {
                            _scroll = candidate;
                            break;
                        }

                        parent = VisualTreeHelper.GetParent(parent);
                    }
                }

                return _scroll;
            }
        }

        /// <summary>行数或行高变了：重新报尺寸并重画。</summary>
        internal void Refresh()
        {
            InvalidateMeasure();
            InvalidateVisual();
        }

        /// <summary>
        /// 这一帧真正能看见多高。排布完成之前滚动宿主还没拿到约束，<c>ViewportHeight</c> 与
        /// <see cref="FrameworkElement.ActualHeight" /> 都是 0，此时按面自身高度（= 行高 × 行数）画
        /// 等于把整份日志重画一遍（实测 1 万行首屏 6.7 秒）。未知的那一帧只画一行占位，
        /// 并挂一次 <c>Loaded</c> 优先级重画，等排布结果出来再补上真正的视口。
        /// </summary>
        private double VisibleHeight(ScrollViewer scroll, double rowHeight)
        {
            double visible;
            if (scroll != null)
            {
                visible = scroll.ViewportHeight > 0 ? scroll.ViewportHeight : scroll.ActualHeight;
            }
            else
            {
                Window host = Window.GetWindow(this);
                visible = host != null && host.ActualHeight > 0 ? host.ActualHeight : ActualHeight;
            }

            if (visible > 0)
            {
                return visible;
            }

            if (!_viewportPending)
            {
                _viewportPending = true;
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(delegate
                {
                    _viewportPending = false;
                    InvalidateVisual();
                }));
            }

            return rowHeight;
        }

        /// <summary>把行内容重画一遍（选中、悬停、主题切换这类不改尺寸的变化用）。</summary>
        internal void Repaint()
        {
            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = FluentPainting.IsFinite(availableSize.Width) ? availableSize.Width : 0;
            double height = Math.Max(0, _rowCount() * _rowHeight());
            return new Size(width, height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            int rows = _rowCount();
            double rowHeight = _rowHeight();
            double width = ActualWidth;
            if (rows <= 0 || rowHeight <= 0 || width <= 0)
            {
                return;
            }

            ScrollViewer scroll = ScrollHost;
            double top = scroll != null ? scroll.VerticalOffset : 0;
            double viewport = VisibleHeight(scroll, rowHeight);

            int first = Math.Max(0, (int)(top / rowHeight));
            int last = Math.Min(rows - 1, (int)((top + viewport) / rowHeight) + 1);
            for (int index = first; index <= last; index++)
            {
                _paintRow(drawingContext, index, new Rect(0, index * rowHeight, width, rowHeight));
            }
        }
    }

    /// <summary>
    /// 带条目的日志事件参数，服务于 <see cref="FluentLogView.EntryAdded"/> 与 <see cref="FluentLogView.EntryActivated"/>。
    /// </summary>
    public class FluentLogEntryEventArgs : RoutedEventArgs
    {
        /// <summary>造事件参数。</summary>
        /// <param name="routedEvent">事件标识。</param>
        /// <param name="source">事件源。</param>
        /// <param name="entry">相关条目，可能为 null（例如在空行上按了回车）。</param>
        public FluentLogEntryEventArgs(RoutedEvent routedEvent, object source, FluentLogEntry entry)
            : base(routedEvent, source)
        {
            Entry = entry;
        }

        /// <summary>事件对应的那条日志；没有可指的对象时是 null。</summary>
        public FluentLogEntry Entry { get; private set; }
    }

    /// <summary>日志条目事件的委托签名，配合 <see cref="FluentLogEntryEventArgs"/> 使用。</summary>
    /// <param name="sender">事件源。</param>
    /// <param name="e">事件参数。</param>
    public delegate void FluentLogEntryEventHandler(object sender, FluentLogEntryEventArgs e);

    /// <summary><see cref="FluentLogView.EntriesTrimmed"/> 的参数，带这次被裁掉的条数。</summary>
    public class FluentLogTrimmedEventArgs : RoutedEventArgs
    {
        /// <summary>造事件参数。</summary>
        /// <param name="routedEvent">事件标识。</param>
        /// <param name="source">事件源。</param>
        /// <param name="trimmedCount">这次裁掉的条数。</param>
        public FluentLogTrimmedEventArgs(RoutedEvent routedEvent, object source, int trimmedCount)
            : base(routedEvent, source)
        {
            TrimmedCount = trimmedCount;
        }

        /// <summary>本次移除的条数（累计值看 <see cref="FluentLogView.TrimmedCount"/>）。</summary>
        public int TrimmedCount { get; private set; }
    }

    /// <summary>
    /// 日志控件共用的写剪贴板小件。WPF 的 <c>Clipboard.SetText</c> 在剪贴板被别的进程占着时
    /// 会抛 <c>COMException：OpenClipboard 失败</c>（<c>CLIPBRD_E_CANT_OPEN</c>），
    /// 用户只是点了下复制，不该把宿主炸掉，故按退避重试；始终拿不到就静默放弃。
    /// 与 <see cref="FluentCodeBlock.CopySourceToClipboard"/> 同一口径。
    /// </summary>
    internal static class LogClipboard
    {
        internal static void SetText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    Clipboard.SetText(text);
                    return;
                }
                catch (ExternalException)
                {
                    System.Threading.Thread.Sleep(40);
                }
            }
        }
    }
}
