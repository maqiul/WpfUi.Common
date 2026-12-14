using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary><see cref="FluentSearchBar"/> 触发 <see cref="FluentSearchBar.SearchInvoked"/> 的时机。</summary>
    public enum FluentSearchMode
    {
        /// <summary>只有回车（或点搜索按钮）才触发。</summary>
        EnterKey,

        /// <summary>输入停顿超过 <see cref="FluentSearchBar.SuggestDelay"/> 就触发，用于即时建议。</summary>
        Suggest
    }

    /// <summary><see cref="FluentSearchBar.SearchInvoked"/> 的事件参数，带出关键词。</summary>
    public class FluentSearchEventArgs : EventArgs
    {
        internal FluentSearchEventArgs(string keyword)
        {
            Keyword = keyword ?? string.Empty;
        }

        /// <summary>当前要搜索的关键字。</summary>
        public string Keyword { get; private set; }
    }

    /// <summary>
    /// 搜索框：前导放大镜 + 有内容时右侧出现清除按钮。
    /// 对应 WinformUi 的 <c>FluentSearchBar</c>（WinUI 参考示例里的 SearchBar）：
    /// <see cref="FluentSearchMode.EnterKey"/> 只在回车时发 <see cref="SearchInvoked"/>，
    /// <see cref="FluentSearchMode.Suggest"/> 则在输入停顿 <see cref="SuggestDelay"/> 毫秒后自动发一次。
    /// Esc 清空内容，与 WinformUi 一致。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SearchInvoked")]
    [Description("Fluent 搜索框，支持回车搜索与输入即建议。")]
    public class FluentSearchBar : TextBox
    {
        /// <summary>清除按钮占位的宽度，与 WinformUi 的 28 对齐。</summary>
        public const double ClearButtonWidth = 28;

        /// <summary>建议延迟下限，低于该值容易在快速输入时抖动。</summary>
        public const int MinSuggestDelay = 50;

        private readonly DispatcherTimer _debounce;

        static FluentSearchBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentSearchBar), new FrameworkPropertyMetadata(typeof(FluentSearchBar)));
        }

        public FluentSearchBar()
        {
            ApplicationThemeManager.EnsureInstalled(this);
            Icon = new SymbolIcon(SymbolRegular.Search24);
            _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _debounce.Tick += delegate
            {
                // 定时器会重复走，一次改动只发一条建议
                _debounce.Stop();
                RaiseSearch();
            };
        }

        /// <summary>关键词确定（回车、点搜索按钮或建议停顿）。</summary>
        [Category("Behavior")]
        [Description("关键词确定时触发。")]
        public event EventHandler<FluentSearchEventArgs> SearchInvoked;

        /// <summary>内容被清除按钮或 Esc 清空。</summary>
        [Category("Behavior")]
        [Description("内容被清空时触发。")]
        public event EventHandler SearchCleared;

        /// <summary>
        /// 占位文字；文本为空时显示。默认随宿主 UI 文化取词：中文 <c>搜索</c>、其余 <c>Search</c>
        /// （蓝本固定写 <c>Search</c>），取词时机见 <see cref="UiText"/>。
        /// </summary>
        [Category("Fluent UI")]
        [Description("占位文字，默认随宿主 UI 文化取词（中文「搜索」/其余「Search」）。")]
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            "PlaceholderText",
            typeof(string),
            typeof(FluentSearchBar),
            new PropertyMetadata(UiText.Get("Search")));

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        /// <summary>前导图标，默认放大镜。</summary>
        [Category("Fluent UI")]
        [Description("输入框左侧的图标。")]
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(FluentSearchBar),
            new PropertyMetadata(null, null, IconElement.CoerceIcon));

        public IconElement Icon
        {
            get { return GetValue(IconProperty) as IconElement; }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>外壳圆角。</summary>
        [Category("Fluent UI")]
        [Description("输入框圆角半径。")]
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FluentSearchBar),
            new FrameworkPropertyMetadata(new CornerRadius(FluentMetrics.ControlCornerRadius)));

        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>有内容时是否显示右侧清除按钮。</summary>
        [Category("Fluent UI")]
        [DefaultValue(true)]
        [Description("有内容时是否显示右侧清除按钮。")]
        public static readonly DependencyProperty ShowClearButtonProperty = DependencyProperty.Register(
            "ShowClearButton",
            typeof(bool),
            typeof(FluentSearchBar),
            new PropertyMetadata(true));

        public bool ShowClearButton
        {
            get { return (bool)GetValue(ShowClearButtonProperty); }
            set { SetValue(ShowClearButtonProperty, value); }
        }

        /// <summary>搜索触发时机。</summary>
        [Category("Behavior")]
        [DefaultValue(FluentSearchMode.EnterKey)]
        [Description("搜索触发时机：仅回车，或输入停顿即建议。")]
        public static readonly DependencyProperty SearchModeProperty = DependencyProperty.Register(
            "SearchMode",
            typeof(FluentSearchMode),
            typeof(FluentSearchBar),
            new PropertyMetadata(FluentSearchMode.EnterKey, OnSearchModeChanged));

        public FluentSearchMode SearchMode
        {
            get { return (FluentSearchMode)GetValue(SearchModeProperty); }
            set { SetValue(SearchModeProperty, value); }
        }

        /// <summary>建议模式下判定「输入停顿」的毫秒数，最小 50。</summary>
        [Category("Behavior")]
        [DefaultValue(300)]
        [Description("建议模式下判定输入停顿的毫秒数。")]
        public static readonly DependencyProperty SuggestDelayProperty = DependencyProperty.Register(
            "SuggestDelay",
            typeof(int),
            typeof(FluentSearchBar),
            new PropertyMetadata(300, OnSuggestDelayChanged, CoerceSuggestDelay));

        public int SuggestDelay
        {
            get { return (int)GetValue(SuggestDelayProperty); }
            set { SetValue(SuggestDelayProperty, value); }
        }

        /// <summary>清空内容并发出 <see cref="SearchCleared"/>，同时取消待发的建议。</summary>
        public void ClearText()
        {
            _debounce.Stop();
            Text = string.Empty;
            EventHandler handler = SearchCleared;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            ButtonBase clear = GetTemplateChild("PART_ClearButton") as ButtonBase;
            if (clear != null)
            {
                clear.Click -= OnClearClick;
                clear.Click += OnClearClick;
            }
        }

        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            base.OnTextChanged(e);
            if (SearchMode != FluentSearchMode.Suggest)
            {
                return;
            }

            _debounce.Stop();
            if (Text.Length > 0)
            {
                _debounce.Start();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Key == Key.Escape && Text.Length > 0 && ShowClearButton && !IsReadOnly)
            {
                ClearText();
                e.Handled = true;
                return;
            }

            if ((e.Key == Key.Enter || e.Key == Key.Return) && SearchMode == FluentSearchMode.EnterKey)
            {
                _debounce.Stop();
                RaiseSearch();
                e.Handled = true;
            }
        }

        private void OnClearClick(object sender, RoutedEventArgs e)
        {
            ClearText();
            Focus();
        }

        private void RaiseSearch()
        {
            EventHandler<FluentSearchEventArgs> handler = SearchInvoked;
            if (handler != null)
            {
                handler(this, new FluentSearchEventArgs(Text));
            }
        }

        private static void OnSearchModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentSearchBar)d;
            if (bar.SearchMode != FluentSearchMode.Suggest)
            {
                bar._debounce.Stop();
            }
        }

        private static void OnSuggestDelayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (FluentSearchBar)d;
            bar._debounce.Interval = TimeSpan.FromMilliseconds(bar.SuggestDelay);
        }

        private static object CoerceSuggestDelay(DependencyObject d, object baseValue)
        {
            return Math.Max(MinSuggestDelay, (int)baseValue);
        }
    }
}
