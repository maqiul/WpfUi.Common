using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 输入控件页：对齐蓝本 InputPage 的五个区块（文本输入 / 数值与滑块 / 下拉与自动建议 /
    /// 勾选单选开关 / 评分点赞校验）；深色开关与主窗口「视图」菜单双向同步。
    /// 蓝本用 _syncing 标志防联动回环，NumberBox↔Slider 在 WPF 侧改用 ElementName 双向绑定；
    /// 本库特有的 RangeSlider、CheckComboBox、PinBox、SearchBar 作为额外条目保留在对应区块内。
    /// </summary>
    public partial class InputPage : FluentPage
    {
        /// <summary>演示模型：城市（绑定 ComboBox / AutoSuggestBox 用）。</summary>
        private sealed class CityInfo
        {
            public string Name { get; set; }
            public string Code { get; set; }
            public int Population { get; set; }
        }

        /// <summary>必填字段校验提供器（蓝本 FluentErrorProvider，本库为 Adorner 实现，需代码创建）。</summary>
        private FluentErrorProvider _errorProvider;

        /// <summary>深色开关与菜单互同步的回环保护标志，对应蓝本 _syncing。</summary>
        private bool _syncingDark;

        public InputPage()
        {
            InitializeComponent();

            // 整页 DataContext 即城市列表，XAML 里 {Binding} 直接当 ItemsSource
            DataContext = BuildCities();

            // 深色开关事件在构造函数里以委托形式挂接，避开 XAML 解析期触发
            DarkSwitch.Checked += new RoutedEventHandler(OnDarkSwitchChecked);
            DarkSwitch.Unchecked += new RoutedEventHandler(OnDarkSwitchUnchecked);
            Loaded += new RoutedEventHandler(OnPageLoaded);
            Unloaded += new RoutedEventHandler(OnPageUnloaded);

            // 蓝本挂 FluentErrorProvider(BlinkStyle=NeverBlink) 并初始置错误；本库同名组件用 SetError 挂装饰器
            _errorProvider = new FluentErrorProvider();
            _errorProvider.BlinkStyle = FluentErrorBlinkStyle.NeverBlink;
            _errorProvider.SetError(RequiredBox, "此字段为必填项");

            // 绑定下拉预选第一项：解析期设 SelectedIndex 会撞上 CodeEchoLabel 尚未赋值的守卫，
            // 放在 InitializeComponent 之后让 Code 回显一起跟上。
            BoundCombo.SelectedIndex = 0;
        }

        /// <summary>构造演示城市列表（未绑定区块的字符串项在 XAML 里直接给出，这里供数据绑定行使用）。</summary>
        private static List<CityInfo> BuildCities()
        {
            List<CityInfo> list = new List<CityInfo>();
            list.Add(new CityInfo { Name = "北京", Code = "BJ", Population = 2189 });
            list.Add(new CityInfo { Name = "上海", Code = "SH", Population = 2487 });
            list.Add(new CityInfo { Name = "广州", Code = "GZ", Population = 1868 });
            list.Add(new CityInfo { Name = "深圳", Code = "SZ", Population = 1756 });
            list.Add(new CityInfo { Name = "杭州", Code = "HZ", Population = 1194 });
            list.Add(new CityInfo { Name = "成都", Code = "CD", Population = 2094 });
            return list;
        }

        /// <summary>页面载入：初始勾选态取当前主题，并订阅全局主题变化以同步开关与菜单。</summary>
        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            _syncingDark = true;
            DarkSwitch.IsChecked = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
            _syncingDark = false;
            ApplicationThemeManager.ThemeChanged += new EventHandler(OnThemeChangedForSwitch);
        }

        /// <summary>页面卸载：退订全局主题事件，避免页面重建后叠加旧订阅。</summary>
        private void OnPageUnloaded(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.ThemeChanged -= new EventHandler(OnThemeChangedForSwitch);
        }

        /// <summary>深色开关置为开启：应用深色主题（ThemeChanged 回调里再同步菜单勾选，防回环）。</summary>
        private void OnDarkSwitchChecked(object sender, RoutedEventArgs e)
        {
            if (_syncingDark)
            {
                return;
            }

            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
        }

        /// <summary>深色开关置为关闭：应用浅色主题。</summary>
        private void OnDarkSwitchUnchecked(object sender, RoutedEventArgs e)
        {
            if (_syncingDark)
            {
                return;
            }

            ApplicationThemeManager.Apply(ApplicationTheme.Light);
        }

        /// <summary>全局主题变化（无论从菜单还是开关发起）：同步深色开关勾选并回写主窗口菜单。</summary>
        private void OnThemeChangedForSwitch(object sender, EventArgs e)
        {
            _syncingDark = true;
            DarkSwitch.IsChecked = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
            _syncingDark = false;

            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host != null)
            {
                host.SyncDarkMenuCheck();
            }
        }

        /// <summary>文本框实时回显（解析期若触发则命名控件未就绪，跳过即为期望语义）。</summary>
        private void OnInputTextChanged(object sender, TextChangedEventArgs e)
        {
            if (SourceBox == null || EchoLabel == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(SourceBox.Text))
            {
                EchoLabel.Text = "回显: (空)";
            }
            else
            {
                EchoLabel.Text = "回显: " + SourceBox.Text;
            }
        }

        /// <summary>搜索栏回车：弹 Toast 报告关键字。</summary>
        private void OnSearchInvoked(object sender, FluentSearchEventArgs e)
        {
            FluentToast.Show("搜索", "SearchInvoked 关键字:" + e.Keyword, InfoBarSeverity.Informational);
        }

        /// <summary>搜索栏清空：弹 Toast。</summary>
        private void OnSearchCleared(object sender, EventArgs e)
        {
            FluentToast.Show("搜索", "SearchCleared：搜索词已清空。", InfoBarSeverity.Warning);
        }

        /// <summary>绑定下拉选择变化：把 SelectedValue（Code）回显到标签。</summary>
        private void OnBoundComboChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BoundCombo == null || CodeEchoLabel == null)
            {
                return;
            }

            if (BoundCombo.SelectedValue == null)
            {
                CodeEchoLabel.Text = "Code: —";
            }
            else
            {
                CodeEchoLabel.Text = "Code: " + Convert.ToString(BoundCombo.SelectedValue);
            }
        }

        /// <summary>自动建议选中一项：弹 Toast 报告城市与编码，数据对象取不到时按文本反查。</summary>
        private void OnSuggestionChosen(object sender, EventArgs e)
        {
            if (SuggestBox == null)
            {
                return;
            }

            CityInfo chosen = SuggestBox.SelectedSuggestion as CityInfo;
            if (chosen == null)
            {
                chosen = FindCityByText(SuggestBox.Text);
            }

            if (chosen != null)
            {
                FluentToast.Show("自动建议", "选中了 " + chosen.Name + "(" + chosen.Code + ")。", InfoBarSeverity.Success);
            }
        }

        /// <summary>按输入文本在演示数据里找城市，找不到返回 null。</summary>
        private static CityInfo FindCityByText(string text)
        {
            List<CityInfo> cities = BuildCities();
            for (int i = 0; i < cities.Count; i++)
            {
                if (cities[i].Name == text)
                {
                    return cities[i];
                }
            }

            return null;
        }

        /// <summary>多选下拉勾选变化：回显已选数量。</summary>
        private void OnCheckedItemsChanged(object sender, EventArgs e)
        {
            if (FruitCombo == null || FruitEchoLabel == null)
            {
                return;
            }

            FruitEchoLabel.Text = "已选:" + FruitCombo.CheckedItems.Count.ToString() + " 项";
        }

        /// <summary>校验 PIN 码位数，弹 Toast 报告结果（不回显明文）。</summary>
        private void OnPinCheckClick(object sender, RoutedEventArgs e)
        {
            if (PinInput.Password.Length == 4)
            {
                FluentToast.Show("PIN", "PIN 码格式正确（值不会回显）。", InfoBarSeverity.Success);
            }
            else
            {
                FluentToast.Show("PIN", "请输入 4 位 PIN 码。", InfoBarSeverity.Warning);
            }
        }

        /// <summary>三态复选点击：把 bool? 状态翻译成文案回显。</summary>
        private void OnTriStateClick(object sender, RoutedEventArgs e)
        {
            if (CheckTri == null || CheckEchoLabel == null)
            {
                return;
            }

            bool? state = CheckTri.IsChecked;
            if (state == null)
            {
                CheckEchoLabel.Text = "状态: 不确定";
            }
            else if (state.Value)
            {
                CheckEchoLabel.Text = "状态: 已选";
            }
            else
            {
                CheckEchoLabel.Text = "状态: 未选";
            }
        }

        /// <summary>单选钮选中：回显当前选项（解析期 RadioA 初始 Checked 触发时标签未就绪，跳过）。</summary>
        private void OnRadioChanged(object sender, RoutedEventArgs e)
        {
            if (RadioA == null || RadioEchoLabel == null)
            {
                return;
            }

            if (RadioA.IsChecked == true)
            {
                RadioEchoLabel.Text = "已选: 选项 A";
            }
            else
            {
                RadioEchoLabel.Text = "已选: 选项 B";
            }
        }

        /// <summary>双滑块区间变化：回显上下限（XAML 里初始 Lower/UpperValue 会在解析期触发，靠空值守卫跳过）。</summary>
        private void OnRangeChanged(object sender, EventArgs e)
        {
            if (RangeBox == null || RangeEchoLabel == null)
            {
                return;
            }

            RangeEchoLabel.Text = "区间:" + RangeBox.LowerValue.ToString("0") + " – " + RangeBox.UpperValue.ToString("0");
        }

        /// <summary>评分控件变化：回显星级（XAML 初始 Value=3 在解析期触发，靠空值守卫跳过）。</summary>
        private void OnRatingChanged(object sender, EventArgs e)
        {
            if (Stars == null || RatingEchoLabel == null)
            {
                return;
            }

            RatingEchoLabel.Text = "星级: " + Stars.Value.ToString();
        }

        /// <summary>点赞控件变化：Value 为 1/-1/0 分别回显赞/踩/无。</summary>
        private void OnThumbChanged(object sender, EventArgs e)
        {
            if (Thumb == null || ThumbEchoLabel == null)
            {
                return;
            }

            if (Thumb.Value > 0)
            {
                ThumbEchoLabel.Text = "点赞: 赞";
            }
            else if (Thumb.Value < 0)
            {
                ThumbEchoLabel.Text = "点赞: 踩";
            }
            else
            {
                ThumbEchoLabel.Text = "点赞: 无";
            }
        }

        /// <summary>必填字段文本变化：空则挂错误、有字即清除（对应蓝本 SetError 切换）。</summary>
        private void OnRequiredChanged(object sender, TextChangedEventArgs e)
        {
            if (_errorProvider == null || RequiredBox == null)
            {
                return;
            }

            if (RequiredBox.Text.Length == 0)
            {
                _errorProvider.SetError(RequiredBox, "此字段为必填项");
            }
            else
            {
                _errorProvider.SetError(RequiredBox, null);
            }
        }
    }
}
