using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Markup;

namespace WpfUi.Common.Markup
{
    /// <summary>
    /// 库内界面文案的取词表：按 <see cref="CultureInfo.CurrentUICulture"/> 取词，
    /// 语系是 <c>zh</c> 给简体中文，其余一律英文。
    /// <para>库不分发卫星程序集，也不提供强制语言的入口：宿主把线程的
    /// <c>CurrentUICulture</c> 设好（WPF 应用的常规做法是在 <c>App</c> 的构造函数里设），
    /// 界面文案就跟着走。取词时机有三处，都只发生一次、不随运行期改文化而刷新——
    /// 依赖属性的默认值在类型初始化（进程内首次使用该控件）时定词，库自带模板里的文案在该模板首次加载时定词，
    /// 宿主自己 XAML 里的 <see cref="UiTextExtension"/> 在每次解析时定词。所以要在运行期切语言，
    /// 得由宿主改写属性或重建控件。</para>
    /// <para>要固定的不是表里那套措辞，就直接设对应属性（如 <c>ConfirmText</c>、浮层按钮的
    /// <c>ToolTip</c>），或按 <c>FluentMessageBox.ButtonContent</c> 那样自己改写文案。</para>
    /// </summary>
    public static class UiText
    {
        // 键 -> { 简体中文, English }
        private static readonly Dictionary<string, string[]> Entries = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Confirm", new string[] { "确定", "OK" } },
            { "Cancel", new string[] { "取消", "Cancel" } },
            { "ChartEmpty", new string[] { "暂无数据", "No data" } },
            { "ChartSeriesFallback", new string[] { "序列 {0}", "Series {0}" } },
            { "ChartSummary", new string[] { "{0} 条序列共 {1} 个数据点；最大 {2}（{3}），最小 {4}（{5}）", "{0} series with {1} points; max {2} ({3}), min {4} ({5})" } },
            { "ChartHistogram", new string[] { "分布", "Distribution" } },
            { "ChartRange", new string[] { "区间", "Range" } },
            { "ChartOpen", new string[] { "开 {0}", "O {0}" } },
            { "ChartHigh", new string[] { "高 {0}", "H {0}" } },
            { "ChartLow", new string[] { "低 {0}", "L {0}" } },
            { "ChartClose", new string[] { "收 {0}", "C {0}" } },
            { "ChartVolume", new string[] { "量 {0}", "Vol {0}" } },
            { "ChartChange", new string[] { "涨跌 {0}", "Chg {0}" } },
            { "ChartBoxWhiskerHi", new string[] { "上缘 {0}", "Upper {0}" } },
            { "ChartBoxQ3", new string[] { "上四分位 {0}", "Q3 {0}" } },
            { "ChartBoxMedian", new string[] { "中位 {0}", "Median {0}" } },
            { "ChartBoxQ1", new string[] { "下四分位 {0}", "Q1 {0}" } },
            { "ChartBoxWhiskerLo", new string[] { "下缘 {0}", "Lower {0}" } },
            { "ChartBoxMean", new string[] { "均值 {0}", "Mean {0}" } },
            { "ChartBoxOutliers", new string[] { "离群 {0} 个", "{0} outliers" } },
            { "ChartCandles", new string[] { "K线", "Candlestick" } },
            { "ChartRowFallback", new string[] { "行 {0}", "Row {0}" } },
            { "ChartColumnFallback", new string[] { "列 {0}", "Column {0}" } },
            { "ChartHeatSummary", new string[] { "{0} × {1} 格；色阶 {2}..{3}，均值 {4}", "{0} × {1} cells; ramp {2}..{3}, mean {4}" } },
            { "ChartSankeyIn", new string[] { "入 {0}", "In {0}" } },
            { "ChartSankeyOut", new string[] { "出 {0}", "Out {0}" } },
            { "ChartSankeySummary", new string[] { "{0} 个节点 / {1} 条链路，总量 {2}", "{0} nodes / {1} links, total {2}" } },
            { "ChartLayerOf", new string[] { "占上层 {0}", "{0} of previous" } },
            { "ChartOfParent", new string[] { "占父节点 {0}", "{0} of parent" } },
            { "ChartOfSource", new string[] { "占源节点 {0}", "{0} of source" } },
            { "ChartSankeyNodeFallback", new string[] { "节点 {0}", "Node {0}" } },
            { "ChartSunSummary", new string[] { "{0} 环 / {1} 个扇区（{2} 叶），首环合计 {3}", "{0} rings / {1} sectors ({2} leaves), first ring sums to {3}" } },
            { "ChartTotal", new string[] { "合计", "Total" } },
            { "TabFallback", new string[] { "页签 {0}", "Tab {0}" } },
            { "GoToSlide", new string[] { "跳到这一页", "Go to this page" } },
            { "PreviousPage", new string[] { "上一页", "Previous page" } },
            { "NextPage", new string[] { "下一页", "Next page" } },
            { "Back", new string[] { "返回上一页", "Back" } },
            { "TogglePane", new string[] { "展开或收起导航栏", "Show or hide the navigation pane" } },
            { "GroupByCategory", new string[] { "按分类分组", "Group by category" } },
            { "ShowAlphabetically", new string[] { "按名称平铺", "Show alphabetically" } },
            { "ReloadValues", new string[] { "重新读取值", "Reload values" } },
            { "NewTab", new string[] { "新建页签", "New tab" } },

            // 以下按蓝本的英文原词命名（大小写不敏感），宿主也能直接用 Get("Yes") 取同一份措辞
            { "OK", new string[] { "确定", "OK" } },
            { "Yes", new string[] { "是", "Yes" } },
            { "No", new string[] { "否", "No" } },
            { "Retry", new string[] { "重试", "Retry" } },
            { "Abort", new string[] { "中止", "Abort" } },
            { "Ignore", new string[] { "忽略", "Ignore" } },
            { "Close", new string[] { "关闭", "Close" } },
            { "Loading", new string[] { "加载中...", "Loading..." } },
            { "Search", new string[] { "搜索", "Search" } },
            { "Available", new string[] { "可选项", "Available" } },
            { "Selected", new string[] { "已选项", "Selected" } },
            { "On", new string[] { "开", "On" } },
            { "Off", new string[] { "关", "Off" } },
            { "PickDate", new string[] { "选择日期", "Pick a date" } },
            { "PickDateTime", new string[] { "选择日期时间", "Pick a date and time" } },

            // 日志视图与流式终端共用：状态串里的 {0} / {1} 由 UiText.Format 填入
            { "LogFollow", new string[] { "跟随最新一条", "Follow the newest entry" } },
            { "LogCopy", new string[] { "复制可见内容", "Copy visible text" } },
            { "LogClear", new string[] { "清空", "Clear" } },
            { "LogEmpty", new string[] { "暂无日志", "No log entries" } },
            { "LogStatus", new string[] { "{0} / {1} 条", "{0} of {1} entries" } },
            { "LogTrimmed", new string[] { "已丢弃 {0} 条", "{0} trimmed" } },
            { "LogUnread", new string[] { "{0} 条新日志", "{0} new entries" } },
            { "ConsoleStatus", new string[] { "{0} 行", "{0} lines" } },
            { "ConsoleTrimmed", new string[] { "已丢弃 {0} 行", "{0} lines dropped" } },
            { "ConsoleEmpty", new string[] { "暂无输出", "No output" } }
        };

        /// <summary>当前是否按简体中文取词。</summary>
        public static bool PreferChinese
        {
            get { return string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>表里的全部键（大小写不敏感）。</summary>
        public static IEnumerable<string> Keys
        {
            get { return Entries.Keys; }
        }

        /// <summary>
        /// 取一条文案。
        /// <paramref name="key"/> 不在表里时原样返回它本身——宁可让宿主在界面上看见拼错的键，
        /// 也不要在模板实例化途中抛异常把整块控件换掉。
        /// </summary>
        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            string[] pair;
            if (!Entries.TryGetValue(key, out pair))
            {
                return key;
            }

            return PreferChinese ? pair[0] : pair[1];
        }

        /// <summary>取一条带 <c>{0}</c> 占位符的文案并填参，按当前 UI 文化格式化。</summary>
        public static string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentUICulture, Get(key), args);
        }

        /// <summary>确认按钮文字：中文「确定」/ 其余「OK」。</summary>
        public static string Confirm
        {
            get { return Get("Confirm"); }
        }

        /// <summary>取消按钮文字：中文「取消」/ 其余「Cancel」。</summary>
        public static string Cancel
        {
            get { return Get("Cancel"); }
        }

        /// <summary>页签没给标题时的兜底名：中文「页签 3」/ 其余「Tab 3」。</summary>
        public static string TabFallback(int index)
        {
            return Format("TabFallback", index);
        }
    }

    /// <summary>
    /// XAML 里按宿主 UI 文化取界面文案：<code>ToolTip="{ui:UiText NewTab}"</code>。
    /// 取词发生在解析时，库内模板则在模板首次加载时，见 <see cref="UiText"/>。
    /// </summary>
    [ContentProperty("Key")]
    [MarkupExtensionReturnType(typeof(string))]
    public class UiTextExtension : MarkupExtension
    {
        public UiTextExtension()
        {
        }

        public UiTextExtension(string key)
        {
            Key = key;
        }

        [ConstructorArgument("key")]
        public string Key { get; set; }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return UiText.Get(Key);
        }
    }
}
