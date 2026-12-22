using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 日志级别，六档，语义与 Serilog / NLog 的默认级别表一致。
    /// <para>本库不引任何日志框架：级别只是显示与过滤用的标签，宿主从哪个框架映射都行。</para>
    /// </summary>
    public enum FluentLogLevel
    {
        /// <summary>最细的跟踪信息，默认按灰色弱化显示。</summary>
        Trace,

        /// <summary>调试信息。</summary>
        Debug,

        /// <summary>常规运行记录。</summary>
        Info,

        /// <summary>警告：不影响继续运行，但值得关注。</summary>
        Warn,

        /// <summary>错误：某个操作失败。</summary>
        Error,

        /// <summary>致命错误：流程无法继续，整行按加粗强调画。</summary>
        Fatal
    }

    /// <summary>
    /// <see cref="FluentLogView.VisibleLevels"/> 用的级别集合。
    /// <para>是 <c>[Flags]</c> 而不是级别枚举本身，为的是「只看 Warn 与 Error」这类跳档筛选；
    /// 位值与 <see cref="FluentLogLevel"/> 的序号按 <c>1 &lt;&lt; (int)level</c> 对应。</para>
    /// </summary>
    [Flags]
    public enum FluentLogLevels
    {
        /// <summary>一条都不放，等价于全隐藏（用于宿主临时静音整块日志区）。</summary>
        None = 0,

        /// <summary><see cref="FluentLogLevel.Trace" />。</summary>
        Trace = 1 << 0,

        /// <summary><see cref="FluentLogLevel.Debug" />。</summary>
        Debug = 1 << 1,

        /// <summary><see cref="FluentLogLevel.Info" />。</summary>
        Info = 1 << 2,

        /// <summary><see cref="FluentLogLevel.Warn" />。</summary>
        Warn = 1 << 3,

        /// <summary><see cref="FluentLogLevel.Error" />。</summary>
        Error = 1 << 4,

        /// <summary><see cref="FluentLogLevel.Fatal" />。</summary>
        Fatal = 1 << 5,

        /// <summary>Debug 及以上（丢掉 Trace）。</summary>
        DebugAndUp = Debug | Info | Warn | Error | Fatal,

        /// <summary>Info 及以上（丢掉 Trace 与 Debug）。</summary>
        InfoAndUp = Info | Warn | Error | Fatal,

        /// <summary>Warn 及以上。</summary>
        WarnAndUp = Warn | Error | Fatal,

        /// <summary>只有错误与致命。</summary>
        ErrorsOnly = Error | Fatal,

        /// <summary>全部级别。</summary>
        All = Trace | Debug | Info | Warn | Error | Fatal
    }

    /// <summary><see cref="FluentLogView.SearchText"/> 在条目的哪些字段里查找。</summary>
    [Flags]
    public enum FluentLogSearchFields
    {
        /// <summary>只查消息正文。</summary>
        Message = 1 << 0,

        /// <summary>只查来源。</summary>
        Source = 1 << 1,

        /// <summary>两个字段都查，命中任一即算命中。</summary>
        All = Message | Source
    }

    /// <summary><see cref="FluentLogView.ExportTo(string, FluentLogExportFormat)"/> 的输出格式。</summary>
    public enum FluentLogExportFormat
    {
        /// <summary>一行一条 <c>时间戳 [级别] 来源: 消息</c>，异常另起缩进行。</summary>
        PlainText,

        /// <summary>带表头的 CSV：时间、级别、来源、消息、异常。</summary>
        Csv
    }

    /// <summary>
    /// <see cref="FluentLogView"/> 的一条日志：级别、时间、来源、消息与可选异常，构造后不可变。
    /// <para>
    /// 没有引任何日志框架：宿主用自己的级别枚举时，映射成 <see cref="FluentLogLevel"/> 即可；
    /// 只想把现成的字符串塞进日志区，用 <see cref="FluentConsole"/>。
    /// </para>
    /// </summary>
    [Description("一条日志：级别、时间戳、来源、消息与可选异常。")]
    public sealed class FluentLogEntry
    {
        /// <summary>造一条日志，时间戳取当前本地时间。</summary>
        /// <param name="level">日志级别。</param>
        /// <param name="message">消息正文，可为空串。</param>
        public FluentLogEntry(FluentLogLevel level, string message)
            : this(level, message, null, null, DateTime.Now)
        {
        }

        /// <summary>造一条带来源的日志，时间戳取当前本地时间。</summary>
        /// <param name="level">日志级别。</param>
        /// <param name="message">消息正文。</param>
        /// <param name="source">来源（模块名、类名或线程名），可为空。</param>
        public FluentLogEntry(FluentLogLevel level, string message, string source)
            : this(level, message, source, null, DateTime.Now)
        {
        }

        /// <summary>造一条带来源与异常的完整日志。</summary>
        /// <param name="level">日志级别。</param>
        /// <param name="message">消息正文。</param>
        /// <param name="source">来源，可为空。</param>
        /// <param name="exception">关联异常，可为空。</param>
        /// <param name="timestamp">条目的时间戳。</param>
        public FluentLogEntry(FluentLogLevel level, string message, string source, Exception exception, DateTime timestamp)
        {
            Level = level;
            Message = message ?? string.Empty;
            Source = source ?? string.Empty;
            Exception = exception;
            Timestamp = timestamp;
        }

        /// <summary>级别。</summary>
        public FluentLogLevel Level { get; private set; }

        /// <summary>消息正文，恒非 null（缺文本时是空串）。</summary>
        public string Message { get; private set; }

        /// <summary>来源，恒非 null（缺来源时是空串）。</summary>
        public string Source { get; private set; }

        /// <summary>关联异常，没有则为 null。行内只显示类型名，全文在悬停提示与导出里。</summary>
        public Exception Exception { get; private set; }

        /// <summary>条目时间戳（本地时间，除非宿主自己传入别的值）。</summary>
        public DateTime Timestamp { get; private set; }

        /// <summary>
        /// 异常的可读文本：优先 <see cref="Exception.ToString"/>，没有异常时是空串。
        /// </summary>
        public string ExceptionText
        {
            get { return Exception == null ? string.Empty : Exception.ToString(); }
        }

        /// <summary>按指定格式取时间戳文本，<paramref name="format"/> 为空回落到 ISO 的 <c>HH:mm:ss.fff</c>。</summary>
        /// <param name="format">日期格式串。</param>
        /// <returns>格式化后的时间戳。</returns>
        public string TimestampText(string format)
        {
            return TimestampText(format, CultureInfo.CurrentCulture);
        }

        /// <summary>按指定格式与文化取时间戳文本。</summary>
        /// <param name="format">日期格式串。</param>
        /// <param name="culture">区域设置。</param>
        /// <returns>格式化后的时间戳。</returns>
        public string TimestampText(string format, CultureInfo culture)
        {
            if (string.IsNullOrEmpty(format))
            {
                format = "HH:mm:ss.fff";
            }

            return Timestamp.ToString(format, culture ?? CultureInfo.CurrentCulture);
        }

        /// <summary>单行摘要：<c>HH:mm:ss.fff [INFO] 来源: 消息</c>，与 <see cref="FluentLogView.ExportTo(string, FluentLogExportFormat)"/> 的纯文本行一致。</summary>
        /// <returns>单行文本。</returns>
        public override string ToString()
        {
            return ToPlainText("HH:mm:ss.fff", CultureInfo.CurrentCulture);
        }

        /// <summary>导出用的一行纯文本（含来源与消息里的换行压平）。</summary>
        internal string ToPlainText(string format, CultureInfo culture)
        {
            string head = TimestampText(format, culture) + " [" + FluentLogLevelVisuals.Tag(Level) + "]";
            if (Source.Length > 0)
            {
                head += " " + Source;
            }

            string text = head + ": " + Flatten(Message);
            if (Exception != null)
            {
                text += Environment.NewLine + "    " + Flatten(ExceptionText);
            }

            return text;
        }

        /// <summary>CSV 用的一行：时间、级别、来源、消息、异常五列，全部按 RFC 4180 转义。</summary>
        internal string ToCsv(string format, CultureInfo culture)
        {
            return string.Join(",",
                Csv(TimestampText(format, culture)),
                Csv(FluentLogLevelVisuals.Tag(Level)),
                Csv(Source),
                Csv(Flatten(Message)),
                Csv(Flatten(ExceptionText)));
        }

        /// <summary>日志消息里带换行是常态（堆栈、多行报文），单行渲染前先压成空格。</summary>
        internal static string Flatten(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
        }

        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            bool needsQuote = value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0;
            if (needsQuote)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }
    }

    /// <summary>
    /// 级别到颜色的映射，<see cref="FluentLogView"/>、<see cref="FluentConsole"/> 与手册共用同一份取值。
    /// <para>色相全部取自主题调色板的语义色，明暗主题各有一套：Trace / Debug 走灰阶，
    /// Info 走强调色，Warn 走 caution，Error / Fatal 走 critical。</para>
    /// </summary>
    internal static class FluentLogLevelVisuals
    {
        /// <summary>行内与导出用的级别短标（三字符大写）。</summary>
        internal static string Tag(FluentLogLevel level)
        {
            switch (level)
            {
                case FluentLogLevel.Trace:
                    return "TRC";
                case FluentLogLevel.Debug:
                    return "DBG";
                case FluentLogLevel.Warn:
                    return "WRN";
                case FluentLogLevel.Error:
                    return "ERR";
                case FluentLogLevel.Fatal:
                    return "FTL";
                default:
                    return "INF";
            }
        }

        /// <summary>级别对应的名称，工具条筛选与手册列表用。</summary>
        internal static string Name(FluentLogLevel level)
        {
            switch (level)
            {
                case FluentLogLevel.Trace:
                    return "Trace";
                case FluentLogLevel.Debug:
                    return "Debug";
                case FluentLogLevel.Warn:
                    return "Warn";
                case FluentLogLevel.Error:
                    return "Error";
                case FluentLogLevel.Fatal:
                    return "Fatal";
                default:
                    return "Info";
            }
        }

        /// <summary>该级别在 <see cref="FluentLogLevels"/> 里的那一位。</summary>
        internal static FluentLogLevels Bit(FluentLogLevel level)
        {
            return (FluentLogLevels)(1 << (int)level);
        }

        /// <summary>文字 / 徽标前景色。</summary>
        internal static Brush Foreground(FluentPalette palette, FluentLogLevel level)
        {
            switch (level)
            {
                case FluentLogLevel.Trace:
                    return palette.TextFillDisabledBrush;
                case FluentLogLevel.Debug:
                    return palette.TextFillTertiaryBrush;
                case FluentLogLevel.Warn:
                    return palette.SystemFillCautionBrush;
                case FluentLogLevel.Error:
                case FluentLogLevel.Fatal:
                    return palette.SystemFillCriticalBrush;
                default:
                    return palette.SystemAccentColorPrimaryBrush;
            }
        }

        /// <summary>徽标底色；Trace / Debug 用极淡的中性底，避免出现六个颜色块。</summary>
        internal static Brush Badge(FluentPalette palette, FluentLogLevel level)
        {
            switch (level)
            {
                case FluentLogLevel.Trace:
                case FluentLogLevel.Debug:
                    return palette.SubtleFillTertiaryBrush;
                case FluentLogLevel.Warn:
                    return palette.SystemFillCautionBackgroundBrush;
                case FluentLogLevel.Error:
                case FluentLogLevel.Fatal:
                    return palette.SystemFillCriticalBackgroundBrush;
                default:
                    return palette.SystemFillAttentionBackgroundBrush;
                }
        }

        /// <summary>行首那条 3 DIP 宽的级别色条用色。</summary>
        internal static Brush Bar(FluentPalette palette, FluentLogLevel level)
        {
            switch (level)
            {
                case FluentLogLevel.Trace:
                case FluentLogLevel.Debug:
                    return palette.DividerStrokeDefaultBrush;
                case FluentLogLevel.Info:
                    return palette.SystemFillInformationalBrush;
                default:
                    return Foreground(palette, level);
            }
        }
    }
}
