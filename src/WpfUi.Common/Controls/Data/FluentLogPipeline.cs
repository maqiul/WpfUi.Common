using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Threading;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 把 <c>System.Diagnostics.Trace</c> / <c>Debug</c> 的写入转成 <see cref="FluentLogView"/> 的条目。
    /// <para>
    /// 只做搬运，不做日志框架：不写文件、不定策略、不解析结构化模板。
    /// 视图用弱引用持有，宿主忘了从 <c>Trace.Listeners</c> 里摘掉也不会把已关闭的控件钉在内存上，
    /// 只是那条监听器从此不再产出，回收后需要重新挂。
    /// </para>
    /// <para>没有换行的 <c>Write</c> 先攒在缓冲里，等 <c>WriteLine</c> 或 <see cref="Flush"/> 再成条。</para>
    /// </summary>
    public sealed class FluentLogTraceListener : TraceListener
    {
        private readonly WeakReference<FluentLogView> _viewRef;
        private readonly StringBuilder _pending = new StringBuilder();
        private readonly FluentLogLevel _level;
        private readonly string _source;

        /// <summary>造一个监听器。</summary>
        /// <param name="view">目标视图。</param>
        /// <param name="level">默认级别。</param>
        /// <param name="source">来源列文字，可空。</param>
        /// <exception cref="ArgumentNullException"><paramref name="view"/> 为 null。</exception>
        public FluentLogTraceListener(FluentLogView view, FluentLogLevel level, string source)
        {
            if (view == null)
            {
                throw new ArgumentNullException("view");
            }

            _viewRef = new WeakReference<FluentLogView>(view);
            _level = level;
            _source = source;
        }

        /// <summary>是否按行首关键字（INFO / WARN / ERROR / FATAL 等）改判级别。</summary>
        public bool AutoDetectLevel { get; set; }

        /// <summary>写入一段文本；未遇换行前不会成条。</summary>
        /// <param name="message">文本。</param>
        public override void Write(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (message.IndexOf('\n') < 0)
            {
                _pending.Append(message);
                return;
            }

            _pending.Append(message);
            Drain(false);
        }

        /// <summary>写入一行并成条。</summary>
        /// <param name="message">文本。</param>
        public override void WriteLine(string message)
        {
            _pending.Append(message ?? string.Empty);
            Drain(true);
        }

        /// <summary>把攒着的半行也成条，一般在一批日志写完后调。</summary>
        public override void Flush()
        {
            Drain(true);
        }

        /// <summary>目标视图是否还活着。</summary>
        /// <returns>能拿到视图时为 true。</returns>
        public bool IsAttached
        {
            get { return TargetView != null; }
        }

        private FluentLogView TargetView
        {
            get
            {
                FluentLogView view;
                return _viewRef != null && _viewRef.TryGetTarget(out view) ? view : null;
            }
        }

        private void Drain(bool closeLine)
        {
            FluentLogView view = TargetView;
            if (view == null)
            {
                _pending.Clear();
                return;
            }

            string text = _pending.ToString();
            _pending.Clear();

            // Write 带进来的文本可能本身就含换行，逐行拆成条目
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                bool last = i == lines.Length - 1;
                string line = lines[i];
                if (last && !closeLine)
                {
                    _pending.Append(line);
                    break;
                }

                if (line.Length == 0)
                {
                    continue;
                }

                Emit(view, line);
            }
        }

        private void Emit(FluentLogView view, string line)
        {
            FluentLogLevel level = _level;
            string text = line;
            if (AutoDetectLevel)
            {
                FluentLogLevel detected;
                string body;
                if (FluentLogTextHints.TryDetectLevel(line, out detected, out body))
                {
                    level = detected;
                    text = body;
                }
            }

            view.Append(level, text, _source);
        }

        /// <summary>释放时把攒着的半行吐出去。</summary>
        /// <param name="disposing">是否由 <c>Dispose()</c> 触发。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Flush();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// 让 <see cref="FluentLogView"/> 能当 <see cref="TextWriter"/> 用的写入目标（<c>Console.SetOut</c>、
    /// <c>catch { ex.ToString() }</c> 往日志区里灌之类的场景）。
    /// <para>按换行拆条，未闭合的半行先攒着，<see cref="TextWriter.Flush"/> 或 <c>Dispose</c> 时成条；
    /// 跨线程写会转投到视图的调度器，宿主不必自己 marshal。</para>
    /// </summary>
    public sealed class FluentLogWriter : TextWriter
    {
        private readonly WeakReference<FluentLogView> _viewRef;
        private readonly object _gate = new object();
        private readonly StringBuilder _pending = new StringBuilder();
        private FluentLogLevel _level;
        private string _source;

        /// <summary>造一个写入目标。</summary>
        /// <param name="view">目标视图。</param>
        /// <param name="level">默认级别。</param>
        /// <param name="source">来源列文字，可空。</param>
        /// <exception cref="ArgumentNullException"><paramref name="view"/> 为 null。</exception>
        public FluentLogWriter(FluentLogView view, FluentLogLevel level, string source)
        {
            if (view == null)
            {
                throw new ArgumentNullException("view");
            }

            _viewRef = new WeakReference<FluentLogView>(view);
            _level = level;
            _source = source;
        }

        /// <summary>落到视图时使用的级别。</summary>
        public override IFormatProvider FormatProvider
        {
            get { return CultureInfo.CurrentCulture; }
        }

        /// <summary>输出编码；本写入目标只在内存里攒文本，取这个值是为了满足基类契约。</summary>
        public override Encoding Encoding
        {
            get { return Encoding.UTF8; }
        }

        /// <summary>落到视图时使用的级别。</summary>
        public FluentLogLevel Level
        {
            get { return _level; }
            set { _level = value; }
        }

        /// <summary>来源列文字。</summary>
        public string Source
        {
            get { return _source; }
            set { _source = value; }
        }

        /// <summary>是否按行首关键字（INFO / WARN / ERROR / FATAL 等）改判级别。</summary>
        public bool AutoDetectLevel { get; set; }

        /// <summary>写一个字符。</summary>
        /// <param name="value">字符。</param>
        public override void Write(char value)
        {
            lock (_gate)
            {
                _pending.Append(value);
                if (value == '\n')
                {
                    DrainLocked(false);
                }
            }
        }

        /// <summary>写一段文本。</summary>
        /// <param name="value">文本。</param>
        public override void Write(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            lock (_gate)
            {
                _pending.Append(value);
                if (value.IndexOf('\n') >= 0)
                {
                    DrainLocked(false);
                }
            }
        }

        /// <summary>写一段字符数组。</summary>
        /// <param name="buffer">缓冲区。</param>
        /// <param name="index">起始下标。</param>
        /// <param name="count">长度。</param>
        public override void Write(char[] buffer, int index, int count)
        {
            if (buffer == null || count <= 0)
            {
                return;
            }

            Write(new string(buffer, index, count));
        }

        /// <summary>写一行。</summary>
        /// <param name="value">文本，可空。</param>
        public override void WriteLine(string value)
        {
            lock (_gate)
            {
                _pending.Append(value ?? string.Empty);
                DrainLocked(true);
            }
        }

        /// <summary>把攒着的半行也成条。</summary>
        public override void Flush()
        {
            lock (_gate)
            {
                DrainLocked(true);
            }
        }

        /// <summary>目标视图是否还活着。</summary>
        public bool IsAttached
        {
            get
            {
                FluentLogView view;
                return _viewRef != null && _viewRef.TryGetTarget(out view);
            }
        }

        /// <summary>释放时把攒着的半行吐出去。</summary>
        /// <param name="disposing">是否由 <c>Dispose()</c> 触发。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Flush();
            }

            base.Dispose(disposing);
        }

        private void DrainLocked(bool closeLine)
        {
            if (_pending.Length == 0)
            {
                return;
            }

            string text = _pending.ToString();
            _pending.Clear();

            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                bool last = i == lines.Length - 1;
                string line = lines[i];
                if (last && !closeLine)
                {
                    _pending.Append(line);
                    continue;
                }

                if (line.Length == 0)
                {
                    continue;
                }

                Emit(line);
            }
        }

        private void Emit(string line)
        {
            FluentLogView view;
            if (_viewRef == null || !_viewRef.TryGetTarget(out view))
            {
                return;
            }

            FluentLogLevel level = _level;
            string text = line;
            if (AutoDetectLevel)
            {
                FluentLogLevel detected;
                string body;
                if (FluentLogTextHints.TryDetectLevel(line, out detected, out body))
                {
                    level = detected;
                    text = body;
                }
            }

            Dispatcher dispatcher = view.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)(() => view.Append(level, text, _source)));
                return;
            }

            view.Append(level, text, _source);
        }
    }

    /// <summary>
    /// 行首关键字定级的共用判法：<c>[ERROR] xxx</c>、<c>WARN: xxx</c>、<c>fatal - xxx</c> 都能认，
    /// 认不出来就不改级别。
    /// </summary>
    internal static class FluentLogTextHints
    {
        /// <summary>试着从行首取级别关键字。</summary>
        /// <param name="line">原始行。</param>
        /// <param name="level">识别出的级别。</param>
        /// <param name="rest">去掉关键字与其后分隔符之后的正文。</param>
        /// <returns>是否识别成功。</returns>
        internal static bool TryDetectLevel(string line, out FluentLogLevel level, out string rest)
        {
            level = FluentLogLevel.Info;
            rest = line;
            if (string.IsNullOrEmpty(line))
            {
                return false;
            }

            string text = line.TrimStart();
            if (text.StartsWith("[", StringComparison.OrdinalIgnoreCase))
            {
                int close = text.IndexOf(']');
                if (close <= 1)
                {
                    return false;
                }

                if (!Matches(text.Substring(1, close - 1), out level))
                {
                    return false;
                }

                rest = text.Substring(close + 1).TrimStart();
                return true;
            }

            int cut = 0;
            while (cut < text.Length && char.IsLetter(text[cut]))
            {
                cut++;
            }

            if (cut == 0 || !Matches(text.Substring(0, cut), out level))
            {
                return false;
            }

            string tail = text.Substring(cut).TrimStart();
            if (tail.Length == 0 || (tail[0] != ':' && tail[0] != '-' && tail[0] != ' ' && tail[0] != '|'))
            {
                return false;
            }

            rest = tail.Substring(1).TrimStart();
            return true;
        }

        private static bool Matches(string token, out FluentLogLevel level)
        {
            level = FluentLogLevel.Info;
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            string word = token.Trim().ToUpperInvariant();
            switch (word)
            {
                case "TRACE":
                case "VRB":
                case "VERBOSE":
                    level = FluentLogLevel.Trace;
                    return true;
                case "DBG":
                case "DEBUG":
                case "DIAG":
                    level = FluentLogLevel.Debug;
                    return true;
                case "INF":
                case "INFO":
                case "INFORMATION":
                case "NOTICE":
                    level = FluentLogLevel.Info;
                    return true;
                case "WRN":
                case "WARN":
                case "WARNING":
                    level = FluentLogLevel.Warn;
                    return true;
                case "ERR":
                case "ERROR":
                case "EXCEPTION":
                    level = FluentLogLevel.Error;
                    return true;
                case "FTL":
                case "FATAL":
                case "CRIT":
                case "CRITICAL":
                    level = FluentLogLevel.Fatal;
                    return true;
                default:
                    return false;
            }
        }
    }
}
