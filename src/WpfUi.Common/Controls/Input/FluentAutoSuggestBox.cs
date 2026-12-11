using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>自动建议的过滤方式。</summary>
    public enum AutoSuggestFilterMode
    {
        /// <summary>包含匹配（不区分大小写，按当前文化比较）。</summary>
        Contains,

        /// <summary>前缀匹配。</summary>
        StartsWith
    }

    /// <summary>
    /// Fluent 自动建议框：继承文本框的外壳与输入语义，边打字边在下方弹出候选列表。
    /// 列表不抢焦点，↑/↓ 移动高亮、Enter 确认、Esc 关闭；无匹配或失去焦点即收起。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 自动建议框；ItemsSource 提供候选全集，按输入内容实时过滤。")]
    public class FluentAutoSuggestBox : FluentTextBox
    {
        static FluentAutoSuggestBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentAutoSuggestBox), new FrameworkPropertyMetadata(typeof(FluentAutoSuggestBox)));
        }

        public FluentAutoSuggestBox()
        {
            _list = new ListBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                SelectionMode = SelectionMode.Single
            };
            _list.SetResourceReference(ItemsControl.ItemContainerStyleProperty, "FluentSuggestionItemStyle");
            _list.PreviewMouseLeftButtonUp += OnSuggestionMouseUp;
            _list.MouseEnter += delegate { _pointerInside = true; };
            _list.MouseLeave += delegate { _pointerInside = false; };

            _surface = new Border();
            _surface.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillQuarternaryBrush");
            _surface.SetResourceReference(Border.BorderBrushProperty, "CardElevationBorderBrush");
            _surface.SetResourceReference(Border.BorderThicknessProperty, "ControlBorderThickness");
            _surface.SetResourceReference(Border.CornerRadiusProperty, "OverlayCornerRadius");
            _surface.Padding = new Thickness(0, 4, 0, 4);
            _surface.Child = _list;

            _popup = new Popup
            {
                Placement = PlacementMode.Bottom,
                PlacementTarget = this,
                AllowsTransparency = true,
                // 同 FluentPickerBase：浮层不可聚焦时第一次按下被窗口激活吃掉，列表项点不中
                Focusable = true,
                StaysOpen = false,
                VerticalOffset = 4,
                Child = _surface
            };
            _popup.SetBinding(FrameworkElement.WidthProperty, new Binding("ActualWidth") { Source = this });
        }

        /// <summary>选中某个候选项并完成回填后触发（手动输入不触发）。</summary>
        public event EventHandler SuggestionChosen;

        /// <summary>候选项全集，控件按输入内容实时过滤。</summary>
        [Category("Fluent UI")]
        [Description("候选项全集。")]
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            "ItemsSource",
            typeof(IEnumerable),
            typeof(FluentAutoSuggestBox),
            new PropertyMetadata(null, delegate (DependencyObject d, DependencyPropertyChangedEventArgs e) { ((FluentAutoSuggestBox)d).RefreshSuggestions(); }));

        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        /// <summary>
        /// 候选项集合，对应蓝本同名的 <c>Items</c>；底层即 <see cref="ItemsSource"/>（主用法仍是原生名，此属性为蓝本兼容别名）。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IEnumerable Items
        {
            get { return ItemsSource; }
            set { ItemsSource = value; }
        }

        /// <summary>取候选项显示文本的属性名；留空则用 ToString()。</summary>
        [Category("Fluent UI")]
        [Description("候选项显示文本的属性名；留空则用 ToString()。")]
        public static readonly DependencyProperty TextMemberPathProperty = DependencyProperty.Register(
            "TextMemberPath",
            typeof(string),
            typeof(FluentAutoSuggestBox),
            new PropertyMetadata(string.Empty));

        public string TextMemberPath
        {
            get { return (string)GetValue(TextMemberPathProperty); }
            set { SetValue(TextMemberPathProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("过滤方式：包含匹配或前缀匹配。")]
        public static readonly DependencyProperty FilterModeProperty = DependencyProperty.Register(
            "FilterMode",
            typeof(AutoSuggestFilterMode),
            typeof(FluentAutoSuggestBox),
            new PropertyMetadata(AutoSuggestFilterMode.Contains, delegate (DependencyObject d, DependencyPropertyChangedEventArgs e) { ((FluentAutoSuggestBox)d).RefreshSuggestions(); }));

        public AutoSuggestFilterMode FilterMode
        {
            get { return (AutoSuggestFilterMode)GetValue(FilterModeProperty); }
            set { SetValue(FilterModeProperty, value); }
        }

        [Category("Fluent UI")]
        [Description("一次最多展示的候选条数，超出部分靠列表滚动。")]
        public static readonly DependencyProperty MaxSuggestionsOpenedProperty = DependencyProperty.Register(
            "MaxSuggestionsOpened",
            typeof(int),
            typeof(FluentAutoSuggestBox),
            new PropertyMetadata(8));

        public int MaxSuggestionsOpened
        {
            get { return (int)GetValue(MaxSuggestionsOpenedProperty); }
            set { SetValue(MaxSuggestionsOpenedProperty, value); }
        }

        /// <summary>候选列表当前是否展开。</summary>
        private static readonly DependencyPropertyKey IsSuggestionOpenPropertyKey = DependencyProperty.RegisterReadOnly(
            "IsSuggestionOpen",
            typeof(bool),
            typeof(FluentAutoSuggestBox),
            new PropertyMetadata(false));

        public static readonly DependencyProperty IsSuggestionOpenProperty = IsSuggestionOpenPropertyKey.DependencyProperty;

        public bool IsSuggestionOpen
        {
            get { return (bool)GetValue(IsSuggestionOpenProperty); }
        }

        /// <summary>当前高亮的候选项；未展开或无候选时为 null。</summary>
        public object SelectedSuggestion
        {
            get { return _list.SelectedItem; }
        }

        /// <summary>当前过滤出的候选条数。</summary>
        public int SuggestionCount
        {
            get { return _list.Items.Count; }
        }

        private const double SuggestionRowHeight = 32;
        private const double PopupMaxHeight = 280;

        private readonly Popup _popup;
        private readonly Border _surface;
        private readonly ListBox _list;
        private bool _pointerInside;
        private bool _choosing;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // Popup 的内容不在控件可视树里，挂进逻辑树才能拿到主题资源
            if (!_popupAttached)
            {
                AddLogicalChild(_popup);
                _popupAttached = true;
            }
        }

        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            base.OnTextChanged(e);

            if (!_choosing)
            {
                RefreshSuggestions();
            }
        }

        // 必须在 Preview 阶段拦截：TextBox 的类处理器会先吃掉上下键，普通 KeyDown 根本到不了本控件
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (IsSuggestionOpen)
            {
                if (e.Key == Key.Escape)
                {
                    CloseSuggestions();
                    e.Handled = true;
                    return;
                }

                if (e.Key == Key.Down)
                {
                    MoveHighlight(1);
                    e.Handled = true;
                    return;
                }

                if (e.Key == Key.Up)
                {
                    MoveHighlight(-1);
                    e.Handled = true;
                    return;
                }

                if (e.Key == Key.Enter && _list.SelectedItem != null)
                {
                    Choose(_list.SelectedItem);
                    e.Handled = true;
                    return;
                }
            }

            base.OnPreviewKeyDown(e);
        }

        protected override void OnLostFocus(RoutedEventArgs e)
        {
            base.OnLostFocus(e);

            // 点候选项时鼠标在列表里，此刻不能收，否则永远点不中
            if (!_pointerInside)
            {
                CloseSuggestions();
            }
        }

        private bool _popupAttached;

        private void OnSuggestionMouseUp(object sender, MouseButtonEventArgs e)
        {
            ListBoxItem item = FindAncestorItem(e.OriginalSource as DependencyObject);
            if (item != null && item.DataContext != null)
            {
                Choose(item.DataContext);
                e.Handled = true;
            }
        }

        private void MoveHighlight(int delta)
        {
            int count = _list.Items.Count;
            if (count == 0)
            {
                return;
            }

            int index = _list.SelectedIndex;
            index = index < 0
                ? (delta > 0 ? 0 : count - 1)
                : (index + delta + count) % count;

            _list.SelectedIndex = index;
            _list.ScrollIntoView(_list.SelectedItem);
        }

        private void RefreshSuggestions()
        {
            List<object> matches = new List<object>();
            IEnumerable source = ItemsSource;
            string query = Text == null ? string.Empty : Text.Trim();

            if (source != null && query.Length > 0)
            {
                foreach (object candidate in source)
                {
                    string text = GetDisplayText(candidate);
                    bool hit = FilterMode == AutoSuggestFilterMode.StartsWith
                        ? text.StartsWith(query, StringComparison.CurrentCultureIgnoreCase)
                        : text.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;

                    if (hit)
                    {
                        matches.Add(candidate);
                    }
                }
            }

            _list.ItemsSource = matches;

            double wanted = Math.Max(1, MaxSuggestionsOpened) * SuggestionRowHeight + 8;
            _list.MaxHeight = Math.Min(PopupMaxHeight, wanted);

            if (matches.Count == 0)
            {
                CloseSuggestions();
                return;
            }

            OpenSuggestions();
        }

        private void OpenSuggestions()
        {
            if (IsSuggestionOpen)
            {
                return;
            }

            _popup.IsOpen = true;
            SetValue(IsSuggestionOpenPropertyKey, true);
        }

        private void CloseSuggestions()
        {
            if (!IsSuggestionOpen)
            {
                return;
            }

            _popup.IsOpen = false;
            SetValue(IsSuggestionOpenPropertyKey, false);
        }

        private void Choose(object suggestion)
        {
            CloseSuggestions();

            _choosing = true;
            try
            {
                Text = GetDisplayText(suggestion);
                CaretIndex = Text.Length;
            }
            finally
            {
                _choosing = false;
            }

            EventHandler handler = SuggestionChosen;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private string GetDisplayText(object item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            string path = TextMemberPath;
            if (string.IsNullOrEmpty(path))
            {
                return item.ToString() ?? string.Empty;
            }

            object value = FluentListBinding.ReadValue(item, path);
            return value == null ? string.Empty : value.ToString();
        }

        private static ListBoxItem FindAncestorItem(DependencyObject source)
        {
            while (source != null && !(source is ListBoxItem))
            {
                source = source is Visual || source is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(source)
                    : LogicalTreeHelper.GetParent(source);
            }

            return source as ListBoxItem;
        }
    }
}
