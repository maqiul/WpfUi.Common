using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfUi.Common.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Gallery
{
    /// <summary>
    /// 控件总览窗口：顶部窗口效果开关，下面按分组陈列已实现的控件。
    /// 全部用运行期资源引用取色，因此切主题 / 换强调色不需要重建界面。
    /// </summary>
    public partial class MainWindow : FluentWindow
    {
        public MainWindow()
        {
            InitializeComponent();

            SampleCode.Code = CSharpSample;

            WireNavigationDemo();
            WireTabDemos();
            WireTagDemo();
            WireChoiceDemos();
            WireContainerDemos();
            WireMediaDemos();
            WireSeriesDemos();
            WireThirdBatchDemos();
            WireChartDemos();
            _demoReady = true;

            // 主题变化后刷新标题栏按钮的文字与提示条颜色（画刷本身由资源引用自动跟随）
            ApplicationThemeManager.ThemeChanged += delegate
            {
                UpdateThemeToggleLabel();
                UpdateHintBar();
            };

            Loaded += delegate { UpdateThemeToggleLabel(); };

            CountBox.ValueChanged += delegate
            {
                NumberHint.Text = "数字框当前值：" + CountBox.Value;
            };

            PhoneBox.TextChanged += delegate
            {
                MaskHint.Text = "掩码取值：" + (string.IsNullOrEmpty(PhoneBox.MaskedText) ? "（还没填写）" : PhoneBox.MaskedText)
                    + "　填完：" + PhoneBox.MaskCompleted;
            };

            // 掩码里的 {n} 重复语法 + 蓝本同款类型校验：填齐后按区域转成 DateTime
            DateBox.ValidatingType = typeof(DateTime);
            DateBox.TypeValidationCompleted += delegate(object sender, TypeValidationEventArgs e)
            {
                MaskValidateHint.Text = e.IsValid
                    ? "类型校验通过：" + ((DateTime)e.TypedObject).ToString("yyyy 年 MM 月 dd 日")
                    : "类型校验未过：" + e.ErrorMessage;
            };

            // DetectUrls：网址自动包成链接，点击只抛事件，开浏览器交给宿主
            NoteBox.Text = "手册在 https://github.com/maqiul/WpfUi.Common ，旧站点 www.example.com 也能点。";
            NoteBox.LinkClicked += delegate(object sender, LinkClickedEventArgs e)
            {
                RichLinkHint.Text = "点中链接：" + e.LinkText;
            };

            FruitBox.ItemsSource = new[]
            {
                "Apple", "Apricot", "Banana", "Blueberry", "Cherry",
                "Coconut", "Grape", "Kiwi", "Mango", "Orange", "Peach", "Watermelon"
            };
            FruitBox.SuggestionChosen += delegate
            {
                SuggestHint.Text = "已选中候选项：" + FruitBox.Text;
            };

            TaskList.ItemsSource = new[] { "整理接口文档", "补齐单元测试", "校对中文手册", "发布 NuGet 包" };
            TaskList.SetItemChecked(0, true);
            TaskList.SetItemCheckState(1, CheckState.Indeterminate);

            PackageList.ItemsSource = new[]
            {
                new { Name = "WpfUi.Common", Version = "1.3.4" },
                new { Name = "WpfUi.Common.IconFont", Version = "1.3.4" },
                new { Name = "WpfUi.Common.Themes", Version = "0.9.2" },
                new { Name = "WpfUi.Common.Tools", Version = "0.3.1" },
                new { Name = "WpfUi.Common.Tests", Version = "0.1.5" }
            };

            // TextSelector 取字优先级：同一批对象同时给 DisplayMemberPath 与委托，看谁盖住谁。
            // 委托只能代码侧赋值（普通 CLR 属性，XAML 写不出 Func<> 字面量）。
            List<DemoPackage> textSelRows = DemoPackages();
            TextSelList.ItemsSource = textSelRows;
            TextSelList.DisplayMemberPath = "Kind";
            TextSelList.SelectedIndex = 0;
            TextSelCombo.ItemsSource = textSelRows;
            TextSelCombo.DisplayMemberPath = "Kind";
            TextSelCombo.SelectedIndex = 0;
            TextSelList.TextSelector = PackageText;
            TextSelCombo.TextSelector = PackageText;

            // DetailsView 蓝本口径：标题在 XAML 的 Columns 里，取字交给 SubItemSelector。
            // DisplayMemberPath 只在摘掉自动视图、退回普通列表行时接手。
            PackageDetails.DisplayMemberPath = "Name";
            PackageDetails.SubItemSelector = delegate(object item)
            {
                DemoPackage row = item as DemoPackage;
                return row == null
                    ? null
                    : new[] { row.Name, row.Version, row.Kind, row.Size };
            };
            PackageDetails.ItemsSource = DemoPackages();


            for (int i = 1; i <= 24; i++)
            {
                LogLines.Children.Add(new FluentLabel { Text = "第 " + i + " 行日志" });
            }

            DemoBar.ValueChanged += delegate
            {
                BarHint.Text = "滚动条当前值：" + (int)DemoBar.Value;
            };
        }

        private void OnListSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListHint == null)
            {
                return;
            }

            ListBoxItem picked = FruitList.SelectedItem as ListBoxItem;
            ListHint.Text = "列表框选中：" + (picked == null ? "（空）" : picked.Content);
        }

        private void OnItemCheck(object sender, FluentItemCheckEventArgs e)
        {
            ListHint.Text = "「" + e.Item + "」变为 " + e.NewValue + "，已勾选 " + TaskList.CheckedItems.Count + " 项。";
        }

        /// <summary>演示用取字委托：把包名与版本号拼成一行，比 <c>ToString()</c> 和单列都信息更全。</summary>
        private static string PackageText(object item)
        {
            DemoPackage row = item as DemoPackage;
            return row == null ? string.Empty : row.Name + " · " + row.Version;
        }

        private void OnTextSelToggle(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            // 传 null 即撤掉委托：列表族按原生口径回填条目本身，这里是退回 DisplayMemberPath
            Func<object, string> selector = TextSelToggle.IsChecked == true ? PackageText : null;
            TextSelList.TextSelector = selector;
            TextSelCombo.TextSelector = selector;
            ListHint.Text = (TextSelToggle.IsChecked == true ? "TextSelector 生效，行文字：" : "撤掉委托，按 DisplayMemberPath 取字：")
                + TextSelList.GetItemText(TextSelList.SelectedItem);
        }

        private void OnDetailsToggle(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            bool on = DetailsToggle.IsChecked == true;
            PackageDetails.DetailsView = on;
            ListHint.Text = on
                ? "DetailsView 开启：自动生成 GridView，表头 30 高、行 30 高、列宽均分。"
                : "DetailsView 关闭：只摘它自己生成的视图，行退回 DisplayMemberPath 的单列样式。";
        }

        private void OnAddDetailsColumn(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            // Columns 增删即重建自动视图，列宽随之重新均分
            if (PackageDetails.Columns.Contains("大小"))
            {
                PackageDetails.Columns.Remove("大小");
                AddKindColumn.Content = "加一列";
                ListHint.Text = "去掉「大小」列：视图重建为 3 列，每列更宽。";
            }
            else
            {
                PackageDetails.Columns.Add("大小");
                AddKindColumn.Content = "去掉这列";
                ListHint.Text = "加了「大小」列：SubItemSelector 第 4 项直接落到新列，无需再声明绑定。";
            }
        }

        private void OnBackdropChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            WindowBackdropType backdrop;
            switch (SelectedText(BackdropBox))
            {
                case "Acrylic":
                    backdrop = WindowBackdropType.Acrylic;
                    break;
                case "Tabbed":
                    backdrop = WindowBackdropType.Tabbed;
                    break;
                case "None":
                    backdrop = WindowBackdropType.None;
                    break;
                default:
                    backdrop = WindowBackdropType.Mica;
                    break;
            }

            WindowBackdrop = backdrop;
            RefreshTitleBarTint();
        }

        private void OnCornerChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            WindowCornerPreference corner;
            switch (SelectedText(CornerBox))
            {
                case "DoNotRound":
                    corner = WindowCornerPreference.DoNotRound;
                    break;
                case "Round":
                    corner = WindowCornerPreference.Round;
                    break;
                case "RoundSmall":
                    corner = WindowCornerPreference.RoundSmall;
                    break;
                default:
                    corner = WindowCornerPreference.Default;
                    break;
            }

            CornerPreference = corner;
        }

        private void OnThemeToggle(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.Apply(ThemeToggle.IsChecked == true ? ApplicationTheme.Dark : ApplicationTheme.Light);
            UpdateThemeToggleLabel();
            RefreshTitleBarTint();
        }

        private void OnHelpClick(object sender, EventArgs e)
        {
            HelpPopup.IsOpen = !HelpPopup.IsOpen;
        }

        private void OnCardClicked(object sender, RoutedEventArgs e)
        {
            UpdateHintBar();
        }

        private void OnShowInfoBar(object sender, RoutedEventArgs e)
        {
            // 关闭时控件只改了自己的 Visibility，这里改回来即可复用同一条
            InfoDemo.SetCurrentValue(UIElement.VisibilityProperty, Visibility.Visible);
            FeedbackHint.Text = "第一条信息条已重新显示。";
        }

        private void OnInfoBarClosed(object sender, EventArgs e)
        {
            FeedbackHint.Text = "信息条在 " + DateTime.Now.ToString("HH:mm:ss")
                + " 收起（Closed 紧跟在 CloseButtonClick 之后触发）。";
        }

        private void OnShowSnackbar(object sender, RoutedEventArgs e)
        {
            FluentSnackbar bar = FluentSnackbar.Show(this, "已复制到剪贴板", "共 128 个字符", "撤销");
            bar.ActionClick += delegate { FeedbackHint.Text = "点了消息条上的「撤销」，消息条本身不会关闭。"; };
            bar.Hidden += delegate { FeedbackHint.Text = "消息条在 " + DateTime.Now.ToString("HH:mm:ss") + " 收起。"; };
        }

        private void OnProgressStep(object sender, RoutedEventArgs e)
        {
            double next = ProgressSample.Value + 15;
            ProgressSample.Value = next > ProgressSample.Maximum ? 0 : next;
        }

        private void OnIndeterminateToggle(object sender, RoutedEventArgs e)
        {
            ProgressSample.IsIndeterminate = !ProgressSample.IsIndeterminate;
            IndeterminateToggle.Content = ProgressSample.IsIndeterminate ? "切成确定态" : "切成不确定态";
        }

        private void OnRingToggle(object sender, RoutedEventArgs e)
        {
            PauseRing.IsActive = !PauseRing.IsActive;
            RingToggle.Content = PauseRing.IsActive ? "暂停进度环" : "继续转";
        }

        private void OnShowInfoBox(object sender, RoutedEventArgs e)
        {
            FluentMessageBoxResult result = FluentMessageBox.Show(this,
                "文件已写入本地缓存，之后可以离线查看。",
                "操作完成",
                FluentMessageBoxButtons.OK,
                FluentMessageBoxIcon.Information);
            DialogHint.Text = "提示框返回：" + result;
        }

        private void OnShowQuestionBox(object sender, RoutedEventArgs e)
        {
            FluentMessageBoxResult result = FluentMessageBox.Show(this,
                "当前修改尚未保存，确定要放弃它们吗？",
                "未保存的修改",
                FluentMessageBoxButtons.YesNoCancel,
                FluentMessageBoxIcon.Question);
            DialogHint.Text = "询问框返回：" + result;
        }

        private void OnShowWarningBox(object sender, RoutedEventArgs e)
        {
            FluentMessageBoxResult result = FluentMessageBox.Show(this,
                "与服务器的连接中断了，要再试一次吗？",
                "连接中断",
                FluentMessageBoxButtons.RetryCancel,
                FluentMessageBoxIcon.Warning);
            DialogHint.Text = "警告框返回：" + result;
        }

        private void OnShowErrorBox(object sender, RoutedEventArgs e)
        {
            FluentMessageBoxResult result = FluentMessageBox.Show(this,
                "写入注册表项失败：拒绝访问（0x80070005）。",
                "严重错误",
                FluentMessageBoxButtons.AbortRetryIgnore,
                FluentMessageBoxIcon.Error);
            DialogHint.Text = "错误框返回：" + result;
        }

        private void OnShowLocalizedBox(object sender, RoutedEventArgs e)
        {
            // 直接用窗口本体 + ButtonContent 委托改写按钮文字，静态 Show 只给内置英文标签
            var dialog = new FluentMessageBoxWindow
            {
                Text = "选中的 12 个文件将被永久删除，无法恢复。",
                Heading = "删除确认",
                Buttons = FluentMessageBoxButtons.OKCancel,
                Severity = FluentMessageBoxIcon.Warning,
                ButtonContent = delegate(string text, FluentMessageBoxResult result)
                {
                    if (result == FluentMessageBoxResult.OK)
                    {
                        return "删除";
                    }

                    return result == FluentMessageBoxResult.Cancel ? "先不删" : text;
                }
            };

            DialogHint.Text = "自定义文案框返回：" + dialog.ShowDialog(this);
        }

        private void OnShowContentDialog(object sender, RoutedEventArgs e)
        {
            // 对话框内容在代码里现做：XAML 里已有的元素带父级，不能直接搬进 ContentControl
            var body = new StackPanel();
            body.Children.Add(new FluentLabel { Text = "将要提交的内容", UseSecondaryColor = false, FontSize = 14 });
            body.Children.Add(new FluentLabel
            {
                Margin = new Thickness(0, 6, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                Text = string.IsNullOrEmpty(DialogInput.Text) ? "（输入框是空的）" : DialogInput.Text
            });

            var dialog = new FluentContentDialog
            {
                Title = "确认提交",
                Content = body,
                PrimaryButtonText = "提交",
                SecondaryButtonText = "存草稿",
                CloseButtonText = "取消"
            };

            dialog.PrimaryButtonClick += delegate { FeedbackFromDialog(dialog); };
            dialog.Closed += delegate { DialogHint.Text = "内容对话框结果：" + dialog.Result; };
            dialog.Show(this);
        }

        private void FeedbackFromDialog(FluentContentDialog dialog)
        {
            if (!string.IsNullOrEmpty(DialogInput.Text))
            {
                DialogHint.Text = "已把「" + DialogInput.Text + "」当作提交内容（这里只演示事件）。";
            }
        }

        private FluentFlyout _flyout;

        private void OnShowFlyout(object sender, RoutedEventArgs e)
        {
            if (_flyout == null)
            {
                var panel = new StackPanel();
                panel.Children.Add(new FluentLabel { Text = "浮出层里的任意内容", UseSecondaryColor = false, FontSize = 14 });
                panel.Children.Add(new FluentLabel { Margin = new Thickness(0, 4, 0, 0), Text = "点浮层外部会自动收起。" });
                _flyout = new FluentFlyout { Content = panel, VerticalOffset = 6 };
            }

            _flyout.ShowAt(FlyoutAnchor);
        }

        private void OnShowLoading(object sender, RoutedEventArgs e)
        {
            FluentLoadingScreen screen = FluentLoadingScreen.Show(this, "正在加载示例数据…");
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            timer.Tick += delegate
            {
                timer.Stop();
                screen.HideScreen();
                DialogHint.Text = "加载遮罩已揭开，窗口内容原样还原。";
            };
            timer.Start();
        }

        private readonly FluentErrorProvider _errors = new FluentErrorProvider();

        private void OnValidate(object sender, RoutedEventArgs e)
        {
            _errors.SetError(ErrorName, string.IsNullOrWhiteSpace(ErrorName.Text) ? "用户名不能为空" : null);
            _errors.SetError(ErrorPassword, ErrorPassword.Text.Length < 6 ? "至少 6 位" : null);
            _errors.SetError(ErrorKeepsToolTip, "第二个字段有问题时这里也会报");

            int count = _errors.ErrorCount;
            ErrorHint.Text = count == 0
                ? "全部通过：" + DateTime.Now.ToString("HH:mm:ss")
                : "有 " + count + " 处错误，鼠标停在红框控件上可以看到文案。";
        }

        private void OnClearErrors(object sender, RoutedEventArgs e)
        {
            _errors.ClearErrors();
            ErrorHint.Text = "已清除全部错误，第三个控件的原有 ToolTip 也回来了。";
        }

        private void OnToggleBlink(object sender, RoutedEventArgs e)
        {
            if (_errors.BlinkStyle == FluentErrorBlinkStyle.AlwaysBlink)
            {
                _errors.BlinkStyle = FluentErrorBlinkStyle.BlinkIfDifferentError;
                BlinkButton.Content = "改成常闪";
            }
            else
            {
                _errors.BlinkStyle = FluentErrorBlinkStyle.AlwaysBlink;
                BlinkButton.Content = "改成文案变化才闪";
            }

            ErrorHint.Text = "当前闪烁策略：" + _errors.BlinkStyle + "，重新校验即可观察图标行为。";
        }

        private readonly FluentTaskbarProgress _taskbar = new FluentTaskbarProgress();
        private DispatcherTimer _downloadTimer;

        private void OnStartProgress(object sender, RoutedEventArgs e)
        {
            if (_downloadTimer != null)
            {
                return;
            }

            DownloadButton.StartProgress();
            _downloadTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            _downloadTimer.Tick += delegate
            {
                DownloadButton.Increment(7);
                if (DownloadButton.ProgressValue >= DownloadButton.ProgressMaximum)
                {
                    StopDownload("下载完成，按钮恢复响应。");
                    return;
                }

                ProgressButtonHint.Text = "已下载 " + (int)DownloadButton.ProgressValue + "%，此时点它没有反应。";
            };
            _downloadTimer.Start();
        }

        private void OnStartCyclic(object sender, RoutedEventArgs e)
        {
            SyncButton.StartProgress();
            ProgressButtonHint.Text = "循环态没有数值，进度段自己扫过按钮。";
        }

        private void OnStopProgress(object sender, RoutedEventArgs e)
        {
            SyncButton.StopProgress();
            StopDownload("手动停止，进度带已收起。");
        }

        private void StopDownload(string message)
        {
            if (_downloadTimer != null)
            {
                _downloadTimer.Stop();
                _downloadTimer = null;
            }

            DownloadButton.StopProgress();
            ProgressButtonHint.Text = message;
        }

        private void OnStepBack(object sender, RoutedEventArgs e)
        {
            WizardSteps.Status = FluentStepStatus.Progress;
            WizardSteps.StepIndex = Math.Max(0, WizardSteps.StepIndex - 1);
        }

        private void OnStepNext(object sender, RoutedEventArgs e)
        {
            WizardSteps.Status = FluentStepStatus.Progress;
            WizardSteps.StepIndex = Math.Min(WizardSteps.Count - 1, WizardSteps.StepIndex + 1);
        }

        private void OnStepSuccess(object sender, RoutedEventArgs e)
        {
            WizardSteps.Status = FluentStepStatus.Success;
        }

        private void OnStepError(object sender, RoutedEventArgs e)
        {
            WizardSteps.Status = FluentStepStatus.Error;
        }

        private void OnStepOrientation(object sender, RoutedEventArgs e)
        {
            bool vertical = StepVertical.IsChecked == true;
            WizardSteps.Orientation = vertical ? FluentStepBarOrientation.Vertical : FluentStepBarOrientation.Horizontal;

            // 竖排要靠高度铺开，横排靠宽度铺开，否则圆标会挤在一起
            WizardSteps.Width = vertical ? 260 : 620;
            WizardSteps.Height = vertical ? 240 : 92;
        }

        private void OnStepDescriptions(object sender, RoutedEventArgs e)
        {
            WizardSteps.ShowDescriptions = StepDetails.IsChecked == true;
        }

        private void OnTaskbarQuarter(object sender, RoutedEventArgs e)
        {
            _taskbar.Window = this;
            _taskbar.State = TaskbarProgressState.Normal;
            _taskbar.Total = 100;
            _taskbar.Value = 25;
            TaskbarHint.Text = "任务栏图标上应出现 25% 进度条。";
        }

        private void OnTaskbarIndeterminate(object sender, RoutedEventArgs e)
        {
            _taskbar.Window = this;
            _taskbar.State = TaskbarProgressState.Indeterminate;
            TaskbarHint.Text = "任务栏图标上应出现系统的不定进度动画。";
        }

        private void OnTaskbarError(object sender, RoutedEventArgs e)
        {
            _taskbar.Window = this;
            _taskbar.State = TaskbarProgressState.Error;
            _taskbar.Total = 4;
            _taskbar.Value = 3;
            TaskbarHint.Text = "错误色进度：4 份里完成 3 份。";
        }

        private void OnTaskbarClear(object sender, RoutedEventArgs e)
        {
            _taskbar.Reset();
            TaskbarHint.Text = "已清除任务栏进度（进度画在任务栏图标上，不在窗口里）。";
        }

        private const string XamlSample =
            "<ui:FluentButton Content=\"下载\" Appearance=\"Primary\">\n"
            + "  <!-- 图标与文本会自动居中 -->\n"
            + "  <ui:FluentButton.Icon>\n"
            + "    <ui:SymbolIcon Symbol=\"Download24\" />\n"
            + "  </ui:FluentButton.Icon>\n"
            + "</ui:FluentButton>";

        private const string CSharpSample =
            "public sealed class Greeter\n"
            + "{\n"
            + "    private const int Repeat = 3;\n"
            + "\n"
            + "    public string Say(string name)\n"
            + "    {\n"
            + "        var builder = new StringBuilder();\n"
            + "        for (int i = 0; i < Repeat; i++)\n"
            + "        {\n"
            + "            builder.Append(\"你好 \" + name);\n"
            + "        }\n"
            + "\n"
            + "        return builder.ToString();\n"
            + "    }\n"
            + "}";

        private void OnTimeSelectionChanged(object sender, EventArgs e)
        {
            TimeHint.Text = "选中 " + Clock(MeetingBar.SelectionStart) + " → " + Clock(MeetingBar.SelectionEnd)
                + "，共 " + MeetingBar.SelectionRange.ToString("0.##") + " 小时。";
        }

        private static string Clock(double value)
        {
            int hours = (int)Math.Floor(value);
            int minutes = (int)Math.Round((value - hours) * 60);
            return string.Format("{0:00}:{1:00}", hours, minutes);
        }

        private void OnTimeWorkday(object sender, RoutedEventArgs e)
        {
            MeetingBar.Select(9, 18);
        }

        private void OnTimeReadOnly(object sender, RoutedEventArgs e)
        {
            MeetingBar.ReadOnly = TimeReadOnly.IsChecked == true;
            TimeHint.Text = MeetingBar.ReadOnly ? "只读：选区只能由代码改。" : "已放开，可以继续拖。";
        }

        private void OnPageChanged(object sender, FluentPaginationEventArgs e)
        {
            PageHint.Text = "第 " + e.PageIndex + " / " + e.PageCount + " 页。";
        }

        private void OnPageFewerItems(object sender, RoutedEventArgs e)
        {
            PageStrip.DataCount = Math.Max(0, PageStrip.DataCount - 200);
        }

        private void OnPageMoreItems(object sender, RoutedEventArgs e)
        {
            PageStrip.DataCount = PageStrip.DataCount + 200;
        }

        private void OnPageSummary(object sender, RoutedEventArgs e)
        {
            PageStrip.ShowSummary = PageSummary.IsChecked == true;
        }

        private void OnCodeXaml(object sender, RoutedEventArgs e)
        {
            SampleCode.Code = XamlSample;
            CodeHint.Text = "XAML 片段：标签、特性、字符串各按 VS 配色。";
        }

        private void OnCodeCSharp(object sender, RoutedEventArgs e)
        {
            SampleCode.Code = CSharpSample;
            CodeHint.Text = "C# 片段：关键字、数字、字符串着色。";
        }

        private void OnCodeCopy(object sender, RoutedEventArgs e)
        {
            SampleCode.CopySourceToClipboard();
            CodeHint.Text = "源码已复制到剪贴板。";
        }

        private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // XAML 解析阶段就会赋值 Value，那时提示文字还没建好
            if (!IsLoaded)
            {
                return;
            }

            Slider source = (Slider)sender;

            // 两个滑块共用一个提示：拼出最后一次被改动的那一个
            string name = ReferenceEquals(source, VerticalSlider) ? "竖向" : "音量";
            SliderHint.Text = name + " " + (int)Math.Round(source.Value) + " / " + (int)Math.Round(source.Maximum);
        }

        private void OnSliderMute(object sender, RoutedEventArgs e)
        {
            VolumeSlider.Value = 0;
            VerticalSlider.Value = 0;
        }

        private void OnSliderStep(object sender, RoutedEventArgs e)
        {
            // 显式设过步长后就不再跟着量程自动算了
            VolumeSlider.SmallChange = 5;
            SliderHint.Text = "小步长固定为 5（不再跟随量程）";
        }

        private void OnRangeChanged(object sender, EventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            RangeHint.Text = "价格区间 " + (int)Math.Round(PriceRange.LowerValue) + " - " + (int)Math.Round(PriceRange.UpperValue)
                             + "（跨度 " + (int)Math.Round(PriceRange.Range) + "）";
        }

        private void OnRangeAll(object sender, RoutedEventArgs e)
        {
            PriceRange.Select(PriceRange.Minimum, PriceRange.Maximum);
        }

        private void OnSearchInvoked(object sender, FluentSearchEventArgs e)
        {
            FluentSearchBar bar = (FluentSearchBar)sender;
            SearchHint.Text = "「" + e.Keyword + "」触发搜索（模式 " + bar.SearchMode + "）";
        }

        private void OnSearchCleared(object sender, EventArgs e)
        {
            SearchHint.Text = "搜索内容已清空";
        }

        private void OnMenuPick(object sender, RoutedEventArgs e)
        {
            MenuItem item = (MenuItem)sender;

            // 可勾选项的 Click 在勾选状态翻转之后触发，直接把当前状态报出来
            string suffix = item.IsCheckable ? (item.IsChecked ? "：已勾选" : "：已取消") : string.Empty;
            MenuHint.Text = "点了「" + item.Header + "」" + suffix;
        }

        private void OnRangeEnabled(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            PriceRange.IsEnabled = RangeEnabled.IsChecked == true;
            RangeHint.Text = PriceRange.IsEnabled ? "价格区间可用" : "区间滑块已禁用";
        }

        private void OnAccentChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            string name = SelectedText(AccentBox);
            Color accent;
            switch (name)
            {
                case "蓝":
                    accent = Color.FromRgb(0x00, 0x78, 0xD4);
                    break;
                case "青":
                    accent = Color.FromRgb(0x00, 0x99, 0xBC);
                    break;
                case "紫":
                    accent = Color.FromRgb(0x86, 0x61, 0xFF);
                    break;
                case "红":
                    accent = Color.FromRgb(0xC4, 0x2B, 0x1C);
                    break;
                case "绿":
                    accent = Color.FromRgb(0x10, 0x7C, 0x41);
                    break;
                default:
                    // 跟随系统强调色
                    ApplicationThemeManager.RefreshSystemColors();
                    RefreshTitleBarTint();
                    return;
            }

            ApplicationThemeManager.Apply(ApplicationThemeManager.CurrentTheme, accent);
            RefreshTitleBarTint();
        }

        private static string SelectedText(ComboBox box)
        {
            ComboBoxItem item = box.SelectedItem as ComboBoxItem;
            return item == null ? string.Empty : Convert.ToString(item.Content);
        }

        private void UpdateThemeToggleLabel()
        {
            if (ThemeToggle == null)
            {
                return;
            }

            bool dark = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
            ThemeToggle.Content = dark ? "浅色" : "深色";
            ThemeToggle.Icon = dark ? SymbolRegular.WeatherSunny24 : SymbolRegular.WeatherMoon24;
        }

        private void RefreshTitleBarTint()
        {
            // 标题栏取色必须显式下发给 DWM，否则深色主题下仍是系统默认的亮条
            UseDarkTitleBar = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
        }

        private void UpdateHintBar()
        {
            if (HintText == null)
            {
                return;
            }

            HintText.Text = "卡片已在 " + DateTime.Now.ToString("HH:mm:ss") + " 收到点击（FluentCardAction 本质是个 Button）。";
        }

        private void OnPickedDate(object sender, EventArgs e)
        {
            // 三个日期入口共用一条提示，各自报出自己的取值
            string calendar = CalendarPick.SelectedDate.HasValue
                ? CalendarPick.SelectedDate.Value.ToString("yyyy-MM-dd")
                : "（未选）";
            string standalone = StandaloneCalendar.SelectedDate.HasValue
                ? StandaloneCalendar.SelectedDate.Value.ToString("yyyy-MM-dd")
                : "（未选）";

            PickHint.Text = "日历框：" + calendar + "　分段选择器：" + SegmentPick.SelectedDate.ToString("yyyy-MM-dd")
                + "　月历：" + standalone;
        }

        private void OnPickedTime(object sender, EventArgs e)
        {
            PickHint.Text = "时间选择器：" + ClockPick.SelectedTime.ToString(@"hh\:mm");
        }

        /// <summary>两个日期时间选择器共用一条提示：浮层里点「确定」才走到这里。</summary>
        private void OnPickedDateTime(object sender, EventArgs e)
        {
            PickHint.Text = "日期时间：" + Text(DateTimePick.SelectedDateTime) + "　带秒：" + Text(SecondPick.SelectedDateTime);
        }

        private static string Text(DateTime? value)
        {
            return value == null ? "（已清空）" : value.Value.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private void OnBackToToday(object sender, RoutedEventArgs e)
        {
            StandaloneCalendar.GoToToday();
        }

        private void OnFirstDayChanged(object sender, RoutedEventArgs e)
        {
            StandaloneCalendar.FirstDayOfWeek = SundayFirst.IsChecked == true ? DayOfWeek.Sunday : DayOfWeek.Monday;
        }

        private void OnGoToYearView(object sender, RoutedEventArgs e)
        {
            StandaloneCalendar.View = FluentCalendarView.Year;
        }

        private void OnAppointmentChanged(object sender, EventArgs e)
        {
            AppointmentHint.Text = "一体面板：" + AppointmentPick.SelectedDateTime.ToString("yyyy-MM-dd HH:mm");
        }

        private void OnAppointmentConfirmed(object sender, EventArgs e)
        {
            AppointmentHint.Text = "已确认：" + AppointmentPick.SelectedDateTime.ToString("yyyy-MM-dd HH:mm");
        }

        private void OnAppointmentCancelled(object sender, EventArgs e)
        {
            AppointmentHint.Text = "已取消，回到今天此刻。";
            AppointmentPick.SelectToday();
        }

        private void OnAppointmentToday(object sender, RoutedEventArgs e)
        {
            AppointmentPick.SelectToday();
        }

        private void OnNavModeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NavDemo == null || NavModeBox.SelectedItem == null)
            {
                return;
            }

            string mode = (NavModeBox.SelectedItem as FluentComboBoxItem).Content.ToString();
            NavDemo.PaneDisplayMode = (NavigationPaneDisplayMode)Enum.Parse(typeof(NavigationPaneDisplayMode), mode);
            NavPaneToggle.IsChecked = NavDemo.IsPaneOpen;
            NavPaneToggle.Content = NavDemo.IsPaneOpen ? "收起导航栏" : "展开导航栏";
            NavHint.Text = "导航模式：" + mode;
        }

        private void OnNavPaneChecked(object sender, RoutedEventArgs e)
        {
            if (NavDemo == null)
            {
                return;
            }

            NavDemo.IsPaneOpen = NavPaneToggle.IsChecked == true;
            NavPaneToggle.Content = NavDemo.IsPaneOpen ? "收起导航栏" : "展开导航栏";
        }

        private void OnNavBack(object sender, RoutedEventArgs e)
        {
            NavDemo.GoBack();
        }

        private void OnNavForward(object sender, RoutedEventArgs e)
        {
            NavDemo.GoForward();
        }

        private bool _navFrameWired;

        private void WireNavigationDemo()
        {
            NavPaneToggle.Content = "收起导航栏";
            NavBackButton.IsEnabled = false;
            NavForwardButton.IsEnabled = false;
            NavDemo.SelectionChanged += delegate
            {
                NavigationViewItemBase current = NavDemo.SelectedItem;
                Type pageType = NavDemo.Frame == null ? null : NavDemo.Frame.CurrentPageType;
                NavHint.Text = current == null
                    ? "还没选中导航项。"
                    : "当前页：" + current.Content + "　实例：" + (pageType == null ? "—" : pageType.Name);
            };

            // Frame 是模板部件，构造阶段还拿不到，得等控件加载完
            NavDemo.Loaded += delegate { HookNavFrame(); };
        }

        private void HookNavFrame()
        {
            if (_navFrameWired || NavDemo.Frame == null)
            {
                return;
            }

            _navFrameWired = true;
            NavDemo.Frame.Navigated += delegate
            {
                NavBackButton.IsEnabled = NavDemo.Frame.CanGoBack;
                NavForwardButton.IsEnabled = NavDemo.Frame.CanGoForward;
            };
            NavBackButton.IsEnabled = NavDemo.Frame.CanGoBack;
            NavForwardButton.IsEnabled = NavDemo.Frame.CanGoForward;
        }

        private readonly string[] _crumbFull = { "此电脑", "工作目录", "wpfUi-common", "src", "WpfUi.Common" };

        private void WireTabDemos()
        {
            CrumbDemo.SetPath(_crumbFull);

            // 开关的初值只能在代码里给：XAML 写 IsChecked=True 会在控件建好之前就回调处理程序
            TabViewAddToggle.IsChecked = true;
            TabViewCloseToggle.IsChecked = true;

            TabViewDemo.SelectionChanged += delegate { UpdateTabViewHint(); };
            TabViewDemo.TabClosing += delegate
            {
                // 关掉后刷新计数；真正的移除由控件自己完成
                TabViewDemo.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdateTabViewHint));
            };
            UpdateTabViewHint();
        }

        private void OnTabDemoChanged(object sender, SelectionChangedEventArgs e)
        {
            FluentTabItem tab = TabDemo.SelectedItem as FluentTabItem;
            TabDemoHint.Text = "当前页：" + (tab == null ? "（空）" : Convert.ToString(tab.Header));
        }

        private void OnTabViewAdd(object sender, RoutedEventArgs e)
        {
            TabViewDemo.AddTab();
            UpdateTabViewHint();
        }

        private void OnTabViewClose(object sender, RoutedEventArgs e)
        {
            TabViewDemo.CloseSelectedTab();
            UpdateTabViewHint();
        }

        private void OnTabViewAddToggle(object sender, RoutedEventArgs e)
        {
            TabViewDemo.CanAddTabs = TabViewAddToggle.IsChecked == true;
        }

        private void OnTabViewCloseToggle(object sender, RoutedEventArgs e)
        {
            TabViewDemo.CanCloseTabs = TabViewCloseToggle.IsChecked == true;
        }

        private void UpdateTabViewHint()
        {
            TabViewHint.Text = "页签数：" + TabViewDemo.Items.Count
                + "　当前：" + (TabViewDemo.SelectedTab == null ? "（无）" : TabViewDemo.SelectedTab.Title);
        }

        private void OnCrumbClicked(object sender, FluentBreadcrumbItemEventArgs e)
        {
            string[] truncated = new string[e.Index + 1];
            Array.Copy(_crumbFull, truncated, e.Index + 1);
            CrumbDemo.SetPath(truncated);
            CrumbHint.Text = "点中了第 " + (e.Index + 1) + " 段，路径已截断到「" + e.Item + "」。";
        }

        private int _tagSeed;

        private void WireTagDemo()
        {
            TagRemoveToggle.IsChecked = true;
            TagHost.TagRemoved += delegate(object s, FluentTagEventArgs e)
            {
                TagHint.Text = "刚移除「" + e.Tag.Content + "」，还剩 " + TagHost.Items.Count + " 个。";
            };
        }

        private void OnTagAdd(object sender, RoutedEventArgs e)
        {
            _tagSeed++;
            FluentTag tag = TagHost.AddTag("新标签 " + _tagSeed);
            TagHint.Text = "加了「" + tag.Content + "」，共 " + TagHost.Items.Count + " 个，隐藏 " + TagHost.HiddenCount + " 个。";
        }

        private void OnTagClear(object sender, RoutedEventArgs e)
        {
            TagHost.ClearTags();
            TagHint.Text = "标签已清空。";
        }

        private void OnTagCanRemoveChanged(object sender, RoutedEventArgs e)
        {
            TagHost.CanRemoveTags = TagRemoveToggle.IsChecked == true;
        }

        /// <summary>选择类控件的交互接线：勾选摘要、按钮组下标、评分与点赞反馈。</summary>
        private void WireChoiceDemos()
        {
            CheckComboDemo.ItemsSource = new[] { "界面", "文档", "性能", "回归", "本地化", "打包", "设计器" };
            CheckComboDemo.SetItemChecked(0, true);
            CheckComboDemo.SetItemChecked(2, true);
            CheckComboDemo.CheckedItemsChanged += delegate
            {
                CheckComboHint.Text = "已选 " + CheckComboDemo.CheckedItems.Count + " 项，摘要：" + CheckComboDemo.SummaryText;
            };

            BtnGroupSingle.SelectedIndexChanged += delegate
            {
                BtnGroupHint.Text = "单选组下标：" + BtnGroupSingle.SelectedIndex + "　多选组已选 " + BtnGroupMulti.ActiveItems.Count + " 项。";
            };
            BtnGroupMulti.SelectedIndexChanged += delegate
            {
                BtnGroupHint.Text = "单选组下标：" + BtnGroupSingle.SelectedIndex + "　多选组已选 " + BtnGroupMulti.ActiveItems.Count + " 项。";
            };

            RatingDemo.ValueChanged += delegate { UpdateRateHint(); };
            ThumbDemo.ValueChanged += delegate { UpdateRateHint(); };
        }

        private void UpdateRateHint()
        {
            string thumb;
            if (ThumbDemo.Value == 1)
            {
                thumb = "赞";
            }
            else if (ThumbDemo.Value == -1)
            {
                thumb = "踩";
            }
            else
            {
                thumb = "未选";
            }

            RatingHint.Text = "评分：" + RatingDemo.Value + "　拇指：" + thumb;
        }

        /// <summary>容器类控件接线：分组选中与分栏比例回显。</summary>
        private void WireContainerDemos()
        {
            GroupHint.Text = "当前选中下标：" + GroupDemo.SelectedIndex;
        }

        private void OnGroupSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            GroupHint.Text = "当前选中下标：" + GroupDemo.SelectedIndex;
        }

        private void OnSplitterMoved(object sender, RoutedEventArgs e)
        {
            SplitHint.Text = "比例：" + SplitDemo.SplitterRatio.ToString("0.###");
        }

        private void OnStripItemClick(object sender, RoutedEventArgs e)
        {
            FluentStatusStripItem item = e.OriginalSource as FluentStatusStripItem;
            StripHint.Text = item == null ? "点到了状态栏空白处。" : "点中了状态项「" + item.Content + "」。";
        }

        private void OnFlyoutPick(object sender, RoutedEventArgs e)
        {
            MenuItem item = sender as MenuItem;
            FlyoutHint.Text = item == null ? "浮层里点了一项。" : "浮层里点了「" + item.Header + "」。";
        }

        private void OnSplitMainClick(object sender, RoutedEventArgs e)
        {
            FlyoutHint.Text = "主按钮执行了「保存」；只有点右侧箭头才开浮层。";
        }

        /// <summary>轮播：用程序生成的矢量图占位，避免给示例工程塞二进制图片。</summary>
        private void WireMediaDemos()
        {
            CarouselDemo.AddItem(MakeSlide(Color.FromRgb(0, 153, 188), Color.FromRgb(0, 99, 177)), "统一主题", "调色板令牌一处改，全库跟随。");
            CarouselDemo.AddItem(MakeSlide(Color.FromRgb(134, 99, 177), Color.FromRgb(80, 61, 158)), "八十来个控件", "对齐 WinformUi 蓝本逐个移植。");
            CarouselDemo.AddItem(MakeSlide(Color.FromRgb(20, 120, 80), Color.FromRgb(0, 90, 120)), "净中文文档", "属性表 + 示例 + 备注三段式手册。");
            CarouselDemo.ItemClicked += delegate(object s, MouseButtonEventArgs e)
            {
                CarouselHint.Text = "点到了第 " + (CarouselDemo.SelectedIndex + 1) + " 张。";
            };

            CarouselAutoToggle.IsChecked = true;
            CarouselDemo.AutoScroll = true;
        }

        /// <summary>时间线 / 骨架屏 / 空状态 / 迷你走势这组数据配角的初始值与事件。</summary>
        private void WireSeriesDemos()
        {
            SlotList.ItemsSource = new[] { "工单 #4217 网关超时", "工单 #4218 报表口径", "工单 #4220 权限申请" };
            ShowSlot(SlotSkeleton);
            PushSpark();
        }

        private readonly Random _series = new Random();
        private DispatcherTimer _slotTimer;

        /// <summary>骨架 / 空态 / 列表三选一占住同一个位置。</summary>
        private void ShowSlot(UIElement visible)
        {
            SlotSkeleton.Visibility = ReferenceEquals(visible, SlotSkeleton) ? Visibility.Visible : Visibility.Collapsed;
            SlotEmpty.Visibility = ReferenceEquals(visible, SlotEmpty) ? Visibility.Visible : Visibility.Collapsed;
            SlotList.Visibility = ReferenceEquals(visible, SlotList) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>延后一小段时间再执行，用来模拟一次网络往返。</summary>
        private void Delay(TimeSpan span, Action next)
        {
            if (_slotTimer != null)
            {
                _slotTimer.Stop();
            }

            var timer = new DispatcherTimer { Interval = span };
            timer.Tick += delegate
            {
                timer.Stop();
                next();
            };
            _slotTimer = timer;
            timer.Start();
        }

        private void OnSlotBusy(object sender, RoutedEventArgs e)
        {
            ShowSlot(SlotSkeleton);
            Delay(TimeSpan.FromMilliseconds(1500), delegate
            {
                SlotList.ItemsSource = new string[0];
                ShowSlot(SlotEmpty);
            });
        }

        private void OnSlotLoad(object sender, RoutedEventArgs e)
        {
            ShowSlot(SlotSkeleton);
            Delay(TimeSpan.FromMilliseconds(1500), delegate
            {
                SlotList.ItemsSource = Orders(_series.Next(2, 5));
                ShowSlot(SlotList);
            });
        }

        private void OnSlotClear(object sender, RoutedEventArgs e)
        {
            SlotList.ItemsSource = new string[0];
            ShowSlot(SlotEmpty);
        }

        private void OnSlotNew(object sender, RoutedEventArgs e)
        {
            SlotList.ItemsSource = Orders(1);
            ShowSlot(SlotList);
        }

        /// <summary>造几条工单标题，够填满骨架预留的那几行。</summary>
        private static string[] Orders(int count)
        {
            var rows = new List<string>();
            for (int i = 0; i < count; i++)
            {
                rows.Add("工单 #" + (4231 + i) + " 审批节点卡在人事复核");
            }

            return rows.ToArray();
        }

        private void OnEmptyImage(object sender, RoutedEventArgs e)
        {
            bool on = EmptyImage.IsChecked == true;
            ImageEmpty.ImageSource = on ? MakeSlide(Color.FromRgb(255, 122, 122), Color.FromRgb(196, 80, 160)) : null;
            EmptyHint.Text = on ? "图片进位，字形让开。" : "只写标题时，说明与操作区整块收起。";
        }

        private int _timelineStep;

        private void OnTimelineAppend(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            _timelineStep++;
            var item = new FluentTimelineItem
            {
                Label = DateTime.Now.ToString("MM-dd HH:mm"),
                Header = "补充说明 " + _timelineStep,
                Description = "代码里 new 一条塞进 Items，末尾收尾标记由控件自己挪过来。",
                State = _timelineStep % 3 == 0 ? FluentTimelineState.Done : FluentTimelineState.Default
            };

            if (TimelineBigNode.IsChecked == true)
            {
                item.NodeSize = 26;
            }

            ApprovalTimeline.Items.Add(item);
        }

        private void OnTimelineConnector(object sender, RoutedEventArgs e)
        {
            ApprovalTimeline.ShowConnector = TimelineConnector.IsChecked == true;
        }

        private void OnTimelineNodeSize(object sender, RoutedEventArgs e)
        {
            double size = TimelineBigNode.IsChecked == true ? 26 : FluentTimelineItem.DefaultNodeSize;
            foreach (object item in ApprovalTimeline.Items)
            {
                FluentTimelineItem entry = item as FluentTimelineItem;
                if (entry != null)
                {
                    entry.NodeSize = size;
                }
            }
        }

        private void PushSpark()
        {
            const int Count = 18;
            var data = new double[Count];
            double walk = 46 + _series.NextDouble() * 18;
            for (int i = 0; i < Count; i++)
            {
                walk += (_series.NextDouble() - 0.45) * 14;
                if (walk < 6)
                {
                    walk = 6;
                }

                if (walk > 94)
                {
                    walk = 94;
                }

                data[i] = Math.Round(walk, 1);
            }

            SparkLine.ItemsSource = data;
            SparkArea.ItemsSource = data;
            SparkTrend.ItemsSource = data;
            SparkColumn.ItemsSource = data;
            SparkHint.Text = "首 " + data[0] + "　末 " + data[Count - 1] + "　共 " + Count + " 点";
        }

        private void OnSparkSeed(object sender, RoutedEventArgs e)
        {
            PushSpark();
        }

        private void OnSparkBounds(object sender, RoutedEventArgs e)
        {
            bool fixedScale = SparkFixed.IsChecked == true;
            double floor = fixedScale ? 0d : double.NaN;
            double ceil = fixedScale ? 100d : double.NaN;
            foreach (FluentSparkline sparkline in new[] { SparkLine, SparkArea, SparkTrend, SparkColumn })
            {
                sparkline.Minimum = floor;
                sparkline.Maximum = ceil;
            }

            SparkHint.Text = fixedScale
                ? "上下界钉死 0–100：换一批数据也不会自己缩放。"
                : "放开上下界：每次按本批数据自动取极值。";
        }

        private void OnSparkDot(object sender, RoutedEventArgs e)
        {
            bool on = SparkDot.IsChecked == true;
            foreach (FluentSparkline sparkline in new[] { SparkLine, SparkArea, SparkTrend, SparkColumn })
            {
                sparkline.HighlightLast = on;
            }
        }

        private static ImageSource MakeSlide(Color from, Color to)
        {
            LinearGradientBrush background = new LinearGradientBrush(from, to, 45.0);
            background.Freeze();
            SolidColorBrush highlight = new SolidColorBrush(Color.FromArgb(88, 255, 255, 255));
            highlight.Freeze();

            DrawingGroup group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing(background, null, new RectangleGeometry(new Rect(0, 0, 640, 300))));
            group.Children.Add(new GeometryDrawing(highlight, null, new EllipseGeometry(new Point(500, 80), 74, 74)));
            group.Children.Add(new GeometryDrawing(highlight, null, new EllipseGeometry(new Point(120, 250), 46, 46)));

            DrawingImage image = new DrawingImage(group);
            image.Freeze();
            return image;
        }

        private void OnCarouselPrev(object sender, RoutedEventArgs e)
        {
            CarouselDemo.Previous();
        }

        private void OnCarouselNext(object sender, RoutedEventArgs e)
        {
            CarouselDemo.Next();
        }

        private void OnCarouselAutoChanged(object sender, RoutedEventArgs e)
        {
            CarouselDemo.AutoScroll = CarouselAutoToggle.IsChecked == true;
            CarouselHint.Text = CarouselDemo.AutoScroll ? "自动播放中，间隔 2.6 秒。" : "自动播放已停。";
        }

        private void OnCarouselChanged(object sender, EventArgs e)
        {
            CarouselHint.Text = "当前第 " + (CarouselDemo.SelectedIndex + 1) + " 张，共 " + CarouselDemo.Items.Count + " 张。";
        }

        private void OnTransitionLeft(object sender, RoutedEventArgs e)
        {
            SwitchTransition("从左侧切入", "SlideLeft", FluentContentTransition.SlideLeft);
        }

        private void OnTransitionFade(object sender, RoutedEventArgs e)
        {
            SwitchTransition("淡入淡出", "Fade", FluentContentTransition.Fade);
        }

        private void OnTransitionUp(object sender, RoutedEventArgs e)
        {
            SwitchTransition("从下方切入", "SlideUp", FluentContentTransition.SlideUp);
        }

        private int _transitionTurn;

        private void SwitchTransition(string label, string mode, FluentContentTransition transition)
        {
            _transitionTurn++;
            TransDemo.Transition = transition;
            TransDemo.Content = BuildTransitionPage(label, mode, _transitionTurn);
        }

        private static FrameworkElement BuildTransitionPage(string label, string mode, int turn)
        {
            SolidColorBrush fill = new SolidColorBrush(Color.FromRgb(0, 153, 188));
            fill.Freeze();

            Border border = new Border();
            border.Background = fill;
            border.CornerRadius = new CornerRadius(8);
            border.Child = new TextBlock
            {
                Margin = new Thickness(10, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Brushes.White,
                Text = label + "（" + mode + "，第 " + turn + " 次切换）"
            };
            return border;
        }

        // ============================================================================
        // 第三批控件演示：数据视图 / 属性面板 / 功能区 / 工具条 / 浮层 / 媒体
        // ============================================================================

        private FluentNotifyIcon _tray;
        private bool _demoReady;
        private int _chatTurn;
        private int _previewTurn;

        /// <summary>演示用的包数据行，同时喂给图块视图与数据表格。</summary>
        private sealed class DemoPackage
        {
            public string Name { get; set; }

            public string Version { get; set; }

            public string Kind { get; set; }

            public string Size { get; set; }
        }

        /// <summary>属性面板的演示对象：分类 / 字母两种排序、下拉与勾选编辑器都能露一面。</summary>
        private sealed class DemoSettings
        {
            [Category("常规")]
            [DisplayName("标题")]
            [Description("窗口标题，字符串走文本编辑器。")]
            public string Title { get; set; }

            [Category("常规")]
            [DisplayName("条目数")]
            [Description("整数走数值文本编辑器。")]
            public int ItemCount { get; set; }

            [Category("常规")]
            [DisplayName("主题")]
            [Description("枚举自动降级为下拉编辑器。")]
            public DemoTheme Choice { get; set; }

            [Category("行为")]
            [DisplayName("自动刷新")]
            [Description("布尔走勾选框。")]
            public bool AutoRefresh { get; set; }

            [Category("行为")]
            [DisplayName("刷新间隔秒")]
            public int IntervalSeconds { get; set; }

            [Category("外观")]
            [DisplayName("上次更新")]
            public DateTime UpdatedAt { get; set; }

            [Category("外观")]
            [DisplayName("圆角")]
            public double CornerRadius { get; set; }

            public DemoSettings()
            {
                Title = "控件总览";
                ItemCount = 82;
                Choice = DemoTheme.Fluent;
                AutoRefresh = true;
                IntervalSeconds = 30;
                UpdatedAt = new DateTime(2026, 12, 10, 9, 20, 0);
                CornerRadius = 8.0;
            }
        }

        private enum DemoTheme
        {
            Fluent,

            Classic,

            HighContrast
        }

        private static List<DemoPackage> DemoPackages()
        {
            return new List<DemoPackage>
            {
                new DemoPackage { Name = "WpfUi.Common", Version = "1.3.4", Kind = "控件库", Size = "412 KB" },
                new DemoPackage { Name = "WpfUi.Common.Icons", Version = "1.3.4", Kind = "图标字体", Size = "188 KB" },
                new DemoPackage { Name = "WpfUi.Common.Theming", Version = "1.3.4", Kind = "主题令牌", Size = "24 KB" },
                new DemoPackage { Name = "WpfUi.Common.Tools", Version = "0.3.1", Kind = "设计器支持", Size = "96 KB" },
                new DemoPackage { Name = "WpfUi.Common.Smoke", Version = "0.1.5", Kind = "冒烟测试", Size = "61 KB" }
            };
        }

        private void WireThirdBatchDemos()
        {
            WireDataDemos();
            WirePropertyDemos();
            WireToolBarDemos();
            WireOverlayDemos();
            WireChoiceExtraDemos();
            WireMediaExtraDemos();
            WireTrayDemos();
        }

        private static FluentTreeGridNode TreeLeaf(string text, string category, string status)
        {
            FluentTreeGridNode node = new FluentTreeGridNode(text);
            node.Cells.Add(category);
            node.Cells.Add(status);
            return node;
        }

        private void WireDataDemos()
        {
            GridDemo.DataSource = DemoPackages();

            TreeGridDemo.Columns.Add(new FluentTreeGridColumn("组件", 180));
            TreeGridDemo.Columns.Add(new FluentTreeGridColumn("分组", 120));
            TreeGridDemo.Columns.Add(new FluentTreeGridColumn("状态", 100));

            FluentTreeGridNode input = new FluentTreeGridNode("输入控件",
                TreeLeaf("FluentTextBox", "输入", "稳定"),
                TreeLeaf("FluentPasswordBox", "输入", "稳定"),
                TreeLeaf("FluentPinBox", "输入", "本批新增"));
            input.Cells.Add("输入");
            input.Cells.Add("8 个");
            input.IsExpanded = true;

            FluentTreeGridNode data = new FluentTreeGridNode("数据视图",
                TreeLeaf("FluentGridView", "数据", "本批新增"),
                TreeLeaf("FluentTreeGrid", "数据", "本批新增"),
                TreeLeaf("FluentDataGrid", "数据", "本批新增"));
            data.Cells.Add("数据");
            data.Cells.Add("3 个");

            FluentTreeGridNode overlay = new FluentTreeGridNode("浮层与通知",
                TreeLeaf("FluentPopup", "浮层", "本批新增"),
                TreeLeaf("FluentToast", "浮层", "本批新增"),
                TreeLeaf("FluentDrawer", "浮层", "本批新增"));
            overlay.Cells.Add("浮层");
            overlay.Cells.Add("3 个");

            TreeGridDemo.RootNodes.Add(input);
            TreeGridDemo.RootNodes.Add(data);
            TreeGridDemo.RootNodes.Add(overlay);
            TreeGridDemo.Rebuild();

            DataGridDemo.ItemsSource = DemoPackages();
        }

        private void OnGridTileClick(object sender, FluentGridViewItemClickEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            GridHint.Text = "点中第 " + (e.Index + 1) + " 块：" + GridDemo.GetItemText(e.Item);
        }

        private void OnGridTileChanged(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            GridHint.Text = "SelectedIndex = " + GridDemo.SelectedIndex
                + "，当前项：" + GridDemo.GetItemText(GridDemo.SelectedItem);
        }

        private void OnGridResize(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            GridDemo.TileSize = new Size(132, 104);
            GridHint.Text = "图块尺寸改成 132×104。";
        }

        private void OnGridStretch(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            GridDemo.StretchTiles = GridStretch.IsChecked == true;
            GridHint.Text = "平铺撑满：" + GridDemo.StretchTiles;
        }

        private void OnTreeGridExpand(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            FluentTreeGridNode node = TreeGridDemo.SelectedNode;
            TreeGridHint.Text = node == null
                ? "展开状态变了（还没选中节点）。"
                : "节点「" + node.Text + "」现在" + (node.IsExpanded ? "是展开的。" : "收起了。");
        }

        private void OnTreeGridPick(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            FluentTreeGridNode node = TreeGridDemo.SelectedNode;
            if (node == null)
            {
                TreeGridHint.Text = "选中已清空。";
                return;
            }

            TreeGridHint.Text = "选中「" + node.Text + "」　分组：" + CellAt(node, 1) + "　状态：" + CellAt(node, 2);
        }

        /// <summary>安全读取节点的第 index 列文本，越界时给占位符。</summary>
        private static string CellAt(FluentTreeGridNode node, int index)
        {
            if (node == null || node.Cells == null || index < 0 || index >= node.Cells.Count)
            {
                return "—";
            }

            return node.Cells[index];
        }

        private void OnDataGridRowChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            DemoPackage row = DataGridDemo.SelectedItem as DemoPackage;
            DataGridHint.Text = row == null
                ? "还没选中任何一行。"
                : "选中：" + row.Name + "　版本 " + row.Version + "　类型 " + row.Kind;
        }

        private void WirePropertyDemos()
        {
            PropGrid.SelectedObject = new DemoSettings();
            PropGrid.PropertyChanged += OnPropValueChanged;
        }

        private void OnPropValueChanged(object sender, FluentPropertyGridValueChangedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PropHint.Text = "属性 " + e.PropertyName + "：" + e.OldValue + " → " + e.NewValue;
        }

        private void OnPropSortToggle(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PropGrid.SortMode = PropGrid.SortMode == FluentPropertyGridSortMode.Categorized
                ? FluentPropertyGridSortMode.Alphabetical
                : FluentPropertyGridSortMode.Categorized;
            PropSortBtn.Content = PropGrid.SortMode == FluentPropertyGridSortMode.Categorized
                ? "切到字母序"
                : "切回分类序";
            PropHint.Text = "排序方式：" + PropGrid.SortMode;
        }

        private void OnPropExpand(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PropGrid.ExpandAll();
            PropHint.Text = "展开全部分类，共 " + PropGrid.RowCount + " 行。";
        }

        private void OnPropCollapse(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PropGrid.CollapseAll();
            PropHint.Text = "收起全部分类。";
        }

        private void OnPropSelectTitle(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            bool found = PropGrid.SelectProperty("Title");
            PropHint.Text = found ? "已定位到「标题」这一行。" : "没找到 Title 属性。";
        }

        private void OnPropReadOnly(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PropGrid.IsReadOnly = PropReadOnly.IsChecked == true;
            PropHint.Text = "整表只读：" + PropGrid.IsReadOnly;
        }

        private void OnRibbonItemClick(object sender, FluentRibbonItemEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            RibbonHint.Text = "功能区命令：" + (e.Item == null ? "（空）" : e.Item.Text)
                + "　当前页：" + (RibbonDemo.SelectedTab == null ? "—" : RibbonDemo.SelectedTab.Text);
        }

        private void OnRibbonTabChanged(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            RibbonHint.Text = "切到选项卡「" + (RibbonDemo.SelectedTab == null ? "—" : RibbonDemo.SelectedTab.Text)
                + "」（第 " + (RibbonDemo.SelectedIndex + 1) + " 页）。";
        }

        private void OnRibbonCommand(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            RibbonHint.Text = "Ribbon 命令被点击，统一走 ItemClicked 事件。";
        }

        private void OnRibbonNextScreen(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            RibbonDemo.SelectNext(1);
            RibbonHint.Text = "翻到下一页命令区。";
        }

        private void OnRibbonToggleTab(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (RibbonDemo.Tabs.Count < 2)
            {
                RibbonHint.Text = "只有一个选项卡，无法演示隐藏。";
                return;
            }

            FluentRibbonTab tab = RibbonDemo.Tabs[1];
            tab.Visible = !tab.Visible;
            RibbonHint.Text = "「" + tab.Text + "」现在" + (tab.Visible ? "可见。" : "被隐藏（仍留在 Tabs 集合里）。");
        }

        private void WireToolBarDemos()
        {
        }

        private static string ToolBarItemText(object source)
        {
            ContentControl content = source as ContentControl;
            if (content != null)
            {
                return Convert.ToString(content.Content);
            }

            FluentLabel label = source as FluentLabel;
            return label == null ? "（未知条目）" : label.Text;
        }

        private void OnToolBarItemClick(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ToolBarHint.Text = "条目点击：" + ToolBarItemText(e.OriginalSource)
                + "　溢出条目数：" + ToolBarDemo.HiddenItemCount;
        }

        private void OnToolBarSplitMain(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ToolBarHint.Text = "分裂按钮的主按钮部分被按下（下拉区走 Flyout）。";
        }

        private void OnToolBarFlyoutPick(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            FluentMenuItem picked = sender as FluentMenuItem;
            ToolBarHint.Text = "从粘贴浮层里选了「" + (picked == null ? "—" : picked.Header) + "」。";
        }

        private void OnToolBarOverflowOpen(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ToolBarDemo.OpenOverflow();
            ToolBarHint.Text = "溢出菜单已打开，隐藏 " + ToolBarDemo.HiddenItemCount + " 项。";
        }

        private void OnToolBarOverflowClose(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ToolBarDemo.CloseOverflow();
            ToolBarHint.Text = "溢出菜单已收起。";
        }

        private void OnToolBarRefresh(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ToolBarDemo.RefreshOverflow();
            ToolBarHint.Text = "重新计算溢出：隐藏 " + ToolBarDemo.HiddenItemCount + " 项。";
        }

        private void OnToolBarCompact(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            bool narrow = ToolCompact.IsChecked == true;
            ToolBarDemo.Width = narrow ? 300.0 : double.NaN;
            ToolBarDemo.RefreshOverflow();
            ToolBarHint.Text = narrow ? "容器压窄到 300，溢出的项收进右侧菜单。" : "恢复自动宽度。";
        }

        private void WireOverlayDemos()
        {
            DropListDemo.DataSource = new List<string>
            {
                "FluentPopup", "FluentDropDownList", "FluentToast", "FluentDrawer", "FluentFlyout", "FluentContentDialog"
            };

            PopupDemo.Opened += delegate
            {
                PopupHint.Text = "浮层已打开（Opened 事件）。";
            };
            PopupDemo.Closed += delegate
            {
                PopupHint.Text = "浮层已关闭（Closed 事件）。";
            };

            DrawerDemo.Opening += OnDrawerOpening;
            DrawerDemo.Closed += delegate
            {
                DrawerHint.Text = "抽屉已收起（Closed 事件）。";
            };

            _tray = Resources["TrayIcon"] as FluentNotifyIcon;
        }

        private void OnPopupShowBelow(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PopupDemo.ShowBelow(PopupAnchor);
            PopupHint.Text = "已在按钮下方弹出 FluentPopup。";
        }

        private void OnPopupSized(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PopupDemo.ShowBelow(PopupAnchor2, 120);
            PopupHint.Text = "已按定高 120 弹出。";
        }

        private void OnPopupIsOpen(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (PopupToggle.IsChecked == true)
            {
                PopupDemo.ShowBelow(PopupToggle);
            }
            else
            {
                PopupDemo.Close();
            }

            PopupHint.Text = "IsOpen = " + PopupDemo.IsOpen;
        }

        private void OnPopupCloseClick(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PopupDemo.Close();
            PopupToggle.IsChecked = false;
            PopupHint.Text = "由内容里的按钮主动 Close()。";
        }

        private void OnDropDownItemClicked(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            DropListHint.Text = "点了条目：" + DropListDemo.GetItemText(DropListDemo.SelectedItem);
        }

        private void OnDropDownIndexChanged(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            DropListHint.Text = "SelectedIndex = " + DropListDemo.SelectedIndex
                + "，值：" + DropListDemo.GetItemText(DropListDemo.SelectedItem);
        }

        private void ShowDemoToast(string caption, InfoBarSeverity severity)
        {
            FluentToast.Show(caption, "这条通知由 FluentToast.Show 一步弹出，挂在屏幕右上角。", severity, TimeSpan.FromSeconds(3));
            HintText.Text = "吐司：" + caption + "（" + severity + "）。";
        }

        private void OnToastInfo(object sender, RoutedEventArgs e)
        {
            ShowDemoToast("提示信息", InfoBarSeverity.Informational);
        }

        private void OnToastSuccess(object sender, RoutedEventArgs e)
        {
            ShowDemoToast("操作成功", InfoBarSeverity.Success);
        }

        private void OnToastWarning(object sender, RoutedEventArgs e)
        {
            ShowDemoToast("请注意", InfoBarSeverity.Warning);
        }

        private void OnToastError(object sender, RoutedEventArgs e)
        {
            ShowDemoToast("出错了", InfoBarSeverity.Error);
        }

        private void OnToastAnchored(object sender, RoutedEventArgs e)
        {
            // 传 owner 即锚定到本窗：按窗口右上角排布、摘掉全局置顶，连点几条自上而下堆 12 DIP
            FluentToast.Show("锚定通知", "这条挂在本窗右上角，拖动 / 最大化 / 还原窗口它跟着重排。",
                InfoBarSeverity.Success, TimeSpan.FromSeconds(5), this);
            HintText.Text = "锚定吐司已弹出（本窗右上角）。";
        }

        private void OpenDrawer(FluentDrawerPlacement placement)
        {
            DrawerDemo.Placement = placement;
            DrawerDemo.Open();
            DrawerHint.Text = "抽屉从" + DrawerPlacementName(placement) + "滑入（IsOpen=" + DrawerDemo.IsOpen + "）。";
        }

        private static string DrawerPlacementName(FluentDrawerPlacement placement)
        {
            switch (placement)
            {
                case FluentDrawerPlacement.Left:
                    return "左侧";
                case FluentDrawerPlacement.Top:
                    return "顶部";
                case FluentDrawerPlacement.Bottom:
                    return "底部";
                default:
                    return "右侧";
            }
        }

        private void OnDrawerOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            DrawerHint.Text = "Opening 事件里可以把 e.Cancel 置真来拦住这次展开。";
        }

        private void OnDrawerRight(object sender, RoutedEventArgs e)
        {
            OpenDrawer(FluentDrawerPlacement.Right);
        }

        private void OnDrawerLeft(object sender, RoutedEventArgs e)
        {
            OpenDrawer(FluentDrawerPlacement.Left);
        }

        private void OnDrawerTop(object sender, RoutedEventArgs e)
        {
            OpenDrawer(FluentDrawerPlacement.Top);
        }

        private void OnDrawerClose(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            DrawerDemo.Close();
            DrawerHint.Text = "已请求收起抽屉。";
        }

        private void WireChoiceExtraDemos()
        {
            TransferDemo.SourceItems = new List<string>
            {
                "FluentTextBox", "FluentNumberBox", "FluentComboBox", "FluentColorPicker", "FluentRatingControl", "FluentThumbRate"
            };
            TransferDemo.TargetItems = new List<string>();

            CoverDemo.Items.Add(new FluentCoverItem(MakeSlide(Color.FromRgb(0, 153, 188), Color.FromRgb(0, 99, 177)), "封面墙", "ItemSize / Gap / Columns 三件套"));
            CoverDemo.Items.Add(new FluentCoverItem(MakeSlide(Color.FromRgb(134, 99, 177), Color.FromRgb(80, 61, 158)), "说明行", "ShowDescription 关掉就只剩图"));
            CoverDemo.Items.Add(new FluentCoverItem(MakeSlide(Color.FromRgb(20, 120, 80), Color.FromRgb(0, 90, 120)), "选中态", "ItemClicked 与 SelectedIndexChanged"));
            CoverFlowDemo.Items.Add(new FluentCoverItem(MakeSlide(Color.FromRgb(196, 110, 48), Color.FromRgb(150, 60, 40)), "封面流", "中间块最大"));
            CoverFlowDemo.Items.Add(new FluentCoverItem(MakeSlide(Color.FromRgb(40, 120, 190), Color.FromRgb(20, 60, 150)), "邻块缩放", "NeighbourScale 控比例"));
            CoverFlowDemo.Items.Add(new FluentCoverItem(MakeSlide(Color.FromRgb(90, 60, 150), Color.FromRgb(40, 30, 110)), "透视", "Perspective 控景深"));
        }

        private void OnTransferChanged(object sender, FluentTransferEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            TransferHint.Text = "移动了 " + e.Items.Count + " 项，方向："
                + (e.Direction == TransferDirection.Forward ? "→ 目标侧" : "→ 源侧")
                + "（源 " + TransferDemo.SourceItems.Count + " / 目标 " + TransferDemo.TargetItems.Count + "）。";
        }

        private void OnColorChanged(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ColorHint.Text = "当前颜色 " + ColorDemo.Color
                + "　HSV：" + Math.Round(ColorDemo.Hue, 1) + "° / "
                + Math.Round(ColorDemo.Saturation * 100.0, 0) + "% / "
                + Math.Round(ColorDemo.Value * 100.0, 0) + "%";
        }

        private void OnColorPreset(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ColorDemo.Color = Color.FromRgb(0, 0x78, 0xD4);
            ColorHint.Text = "已用代码写入强调色 #0078D4。";
        }

        private void OnCoverItemClick(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            CoverHint.Text = "点了封面块，SelectedIndex = " + CoverDemo.SelectedIndex
                + "（共 " + CoverDemo.ItemCount + " 块，" + CoverDemo.RowCount + " 行）。";
        }

        private void OnCoverSelected(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            FluentCoverItem item = CoverDemo.SelectedItem;
            CoverHint.Text = item == null
                ? "没有选中项。"
                : "选中第 " + (CoverDemo.SelectedIndex + 1) + " 块：" + item.Label;
        }

        private void OnCoverFlowSelected(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            FluentCoverItem item = CoverFlowDemo.SelectedItem;
            CoverFlowHint.Text = "居中第 " + (CoverFlowDemo.SelectedIndex + 1) + " 块："
                + (item == null ? "—" : item.Label) + "（共 " + CoverFlowDemo.ItemCount + " 块）。";
        }

        private void OnCoverFlowNext(object sender, RoutedEventArgs e)
        {
            CoverFlowDemo.SelectNext();
        }

        private void OnCoverFlowPrev(object sender, RoutedEventArgs e)
        {
            CoverFlowDemo.SelectPrevious();
        }

        private void OnChatAppend(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            _chatTurn++;
            ChatLeft.Text = "第 " + _chatTurn + " 次追加：气泡会按新文本重新量尺寸，尾巴与头像位置不变。";
            ChatHint.Text = "已追加 " + _chatTurn + " 次。";
        }

        private void WireMediaExtraDemos()
        {
            CompareDemo.BeforeImage = MakeSlide(Color.FromRgb(120, 120, 128), Color.FromRgb(70, 70, 80));
            CompareDemo.AfterImage = MakeSlide(Color.FromRgb(0, 153, 188), Color.FromRgb(134, 99, 177));

            PreviewDemo.FrameProvider = delegate(double ratio)
            {
                byte step = (byte)Math.Round(40.0 + ratio * 1.8);
                return MakeSlide(Color.FromRgb(step, 90, 160), Color.FromRgb(60, step, 150));
            };
            PreviewDemo.Image = MakeSlide(Color.FromRgb(0, 153, 188), Color.FromRgb(0, 99, 177));

            GifDemo.Image = MakeSlide(Color.FromRgb(20, 120, 80), Color.FromRgb(0, 90, 120));
        }

        private void OnCompareChanged(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            CompareHint.Text = "分割线在 " + Math.Round(CompareDemo.Value, 1) + "% 处。";
        }

        private void OnPreviewChanged(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PreviewHint.Text = "拖动中：Value = " + Math.Round(PreviewDemo.Value, 1) + "（共 " + PreviewDemo.FrameCount + " 帧）。";
        }

        private void OnPreviewDragStarted(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            _previewTurn++;
            PreviewHint.Text = "第 " + _previewTurn + " 次按下开始拖动（DragStarted）。";
        }

        private void OnPreviewDragCompleted(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            PreviewHint.Text = "松手，最终停在 " + Math.Round(PreviewDemo.Value, 1) + "（DragCompleted）。";
        }

        private void OnGifFrameChanged(object sender, EventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            GifHint.Text = "帧 " + (GifDemo.FrameIndex + 1) + " / " + GifDemo.FrameCount
                + "　可动画：" + GifDemo.CanAnimate + "　播放中：" + GifDemo.IsPlaying;
        }

        private void OnGifPlay(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            GifDemo.Play();
            GifHint.Text = "调用 Play()：" + GifDemo.IsPlaying + "（静态图不可动画）。";
        }

        private void OnGifPause(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            GifDemo.Pause();
            GifHint.Text = "调用 Pause()。";
        }

        private void OnGifSource(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (GifSource.IsChecked == true)
            {
                GifDemo.Image = MakeSlide(Color.FromRgb(196, 110, 48), Color.FromRgb(150, 60, 40));
                GifHint.Text = "换了一张图（单帧 → CanAnimate=False）。";
            }
            else
            {
                GifDemo.Image = MakeSlide(Color.FromRgb(20, 120, 80), Color.FromRgb(0, 90, 120));
                GifHint.Text = "换回原图。";
            }
        }

        private void WireTrayDemos()
        {
            if (_tray == null)
            {
                TrayHint.Text = "没在资源里找到 TrayIcon。";
                return;
            }

            _tray.LeftClick += delegate
            {
                TrayHint.Text = "托盘左键被点到（LeftClick 事件）。";
            };
            _tray.BalloonTipClicked += delegate
            {
                TrayHint.Text = "气球提示被点击。";
            };
            _tray.BalloonTipClosed += delegate
            {
                TrayHint.Text = "气球提示已关闭。";
            };
        }

        private void OnTrayToggle(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (_tray == null)
            {
                return;
            }

            _tray.Visible = TrayToggle.IsChecked == true;
            TrayHint.Text = _tray.Visible
                ? "已注册到通知区域，IsRegistered = " + _tray.IsRegistered + "。"
                : "已从通知区域注销。";
        }

        private void OnTrayBalloon(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (_tray == null)
            {
                return;
            }

            _tray.ShowBalloonTip(TimeSpan.FromSeconds(3), "WpfUi.Common", "这是 FluentNotifyIcon 的气球提示（纯 Win32 Shell_NotifyIcon）。", FluentToolTipIcon.Info);
            TrayHint.Text = "已弹出一条气球提示。";
        }

        private void OnTrayMenuShow(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            Activate();
            TrayHint.Text = "托盘菜单里选了「显示主窗口」。";
        }

        private void OnTrayMenuBalloon(object sender, RoutedEventArgs e)
        {
            OnTrayBalloon(sender, e);
        }

        private void OnTrayMenuHide(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (_tray != null)
            {
                _tray.Visible = false;
            }

            TrayToggle.IsChecked = false;
            TrayHint.Text = "已从托盘移除。";
        }
        #region 日志控件演示

        private static readonly string[] LogSampleSources = { "AuthService", "OrderApi", "DbPool", "UiShell", "SyncJob" };

        private static readonly string[] LogSampleLines =
        {
            "处理请求完成，耗时 {0} ms",
            "缓存命中 {0} 项，未命中 {1} 项",
            "开始同步第 {0} 批数据",
            "连接池占用 {0}/{1}",
            "令牌将在 {0} 分钟后过期",
            "解析配置得到 {0} 个节点"
        };

        private readonly Random _logRandom = new Random();
        private FluentLogTraceListener _logListener;
        private System.IO.TextWriter _originalOut;
        private DispatcherTimer _logStreamTimer;
        private DispatcherTimer _progressTimer;
        private int _logSeq;

        private void OnLogSeed(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            for (int i = 0; i < 60; i++)
            {
                string message = string.Format(LogSampleLines[i % LogSampleLines.Length], _logRandom.Next(1, 900), _logRandom.Next(1, 60));
                LogDemo.Append((FluentLogLevel)(i % 6), message, LogSampleSources[i % LogSampleSources.Length]);
            }

            LogHint.Text = string.Format("共 {0} 条，可见 {1} 条，未读 {2} 条。", LogDemo.TotalCount, LogDemo.VisibleCount, LogDemo.UnreadCount);
        }

        private void OnLogException(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            Exception inner = new InvalidOperationException("订单号不能为空");
            LogDemo.Error("提交订单失败", "OrderApi", new ApplicationException("上游返回 502，已重试 3 次", inner));
            LogHint.Text = string.Format("已追加一条带异常堆栈的错误，共 {0} 条。", LogDemo.TotalCount);
        }

        private void OnLogStream(object sender, RoutedEventArgs e)
        {
            if (!_demoReady || _logStreamTimer != null)
            {
                return;
            }

            int left = 25;
            _logStreamTimer = new DispatcherTimer();
            _logStreamTimer.Interval = TimeSpan.FromMilliseconds(80);
            _logStreamTimer.Tick += delegate
            {
                _logSeq++;
                LogDemo.Info(string.Format("心跳 {0}：队列 {1} 条", _logSeq, _logRandom.Next(0, 12)), "SyncJob");
                LogHint.Text = string.Format("写入中，剩余 {0} 次…", left);
                if (--left <= 0)
                {
                    _logStreamTimer.Stop();
                    _logStreamTimer = null;
                    LogHint.Text = string.Format("流式写入结束，共 {0} 条，已跟随最新。", LogDemo.TotalCount);
                }
            };
            _logStreamTimer.Start();
        }

        private void OnLogExport(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wpfui-logview-demo.csv");
            int rows = LogDemo.ExportTo(path, FluentLogExportFormat.Csv);
            LogHint.Text = string.Format("已把 {0} 行写到 {1}", rows, path);
        }

        private void OnLogTrace(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (LogTraceToggle.IsChecked == true)
            {
                _logListener = LogDemo.CreateTraceListener(FluentLogLevel.Info, "Trace");
                System.Diagnostics.Trace.Listeners.Add(_logListener);
                System.Diagnostics.Trace.WriteLine("[WARN] 这条来自 System.Diagnostics.Trace");
                System.Diagnostics.Trace.WriteLine("这条没有级别前缀，按默认级别落进来");
                LogHint.Text = "已挂上 Trace 监听器，之后 Trace 的输出都会进日志。";
            }
            else
            {
                if (_logListener != null)
                {
                    System.Diagnostics.Trace.Listeners.Remove(_logListener);
                    _logListener.Dispose();
                    _logListener = null;
                }

                LogHint.Text = "Trace 监听器已摘掉。";
            }
        }

        private void OnLogConsoleOut(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            if (LogOutToggle.IsChecked == true)
            {
                _originalOut = Console.Out;
                Console.SetOut(LogDemo.CreateTextWriter(FluentLogLevel.Info, "Console"));
                Console.WriteLine("Console.WriteLine 现在直接进日志视图");
                LogHint.Text = "已接管 Console.Out，取消勾选恢复原状。";
            }
            else
            {
                Console.Out.Flush();
                if (_originalOut != null)
                {
                    Console.SetOut(_originalOut);
                    _originalOut = null;
                }

                LogHint.Text = "Console.Out 已还原。";
            }
        }

        private void OnLogSelection(object sender, RoutedEventArgs e)
        {
            var item = LogDemo.SelectedItem;
            LogHint.Text = item == null
                ? "没有选中项。"
                : string.Format("选中第 {0} 行：[{1}] {2}", LogDemo.SelectedIndex, item.Level, item.Message);
        }

        private void OnLogActivated(object sender, FluentLogEntryEventArgs e)
        {
            LogHint.Text = string.Format("双击第 {0} 行：{1}", LogDemo.SelectedIndex, e.Entry.Message);
        }

        private void OnConsoleActivated(object sender, FluentConsoleLineEventArgs e)
        {
            ConsoleHint.Text = string.Format("双击第 {0} 行：{1}", e.LineIndex, e.Line);
        }

        private void OnConsoleProgress(object sender, RoutedEventArgs e)
        {
            if (!_demoReady || _progressTimer != null)
            {
                return;
            }

            ConsoleDemo.WriteLine("开始下载 model.bin");
            int step = 0;
            _progressTimer = new DispatcherTimer();
            _progressTimer.Interval = TimeSpan.FromMilliseconds(120);
            _progressTimer.Tick += delegate
            {
                step++;
                int filled = Math.Min(20, step);
                ConsoleDemo.AppendText("\r下载中 [" + new string('#', filled) + new string('.', 20 - filled) + "] " + (filled * 5) + "%");
                if (step >= 20)
                {
                    _progressTimer.Stop();
                    _progressTimer = null;
                    ConsoleDemo.WriteLine(string.Empty);
                    ConsoleDemo.WriteLine(FluentLogLevel.Info, "下载完成");
                    ConsoleHint.Text = string.Format("回车覆写只占一行：共 {0} 行。", ConsoleDemo.LineCount);
                }
            };
            _progressTimer.Start();
        }

        private void OnConsoleAnsi(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ConsoleDemo.WriteLine("\u001b[31m红色\u001b[0m / \u001b[32m绿色\u001b[0m / \u001b[33m黄色\u001b[0m / \u001b[36m青色\u001b[0m / \u001b[35m紫红\u001b[0m");
            ConsoleDemo.WriteLine("\u001b[1m这段加粗\u001b[22m，\u001b[2m这段变暗\u001b[0m");
            for (int i = 0; i < 256; i += 8)
            {
                ConsoleDemo.AppendText(string.Format("\u001b[38;5;{0}m{1:X2}", i, i));
            }

            ConsoleDemo.AppendText("\u001b[0m");
            ConsoleDemo.WriteLine(string.Empty);
            ConsoleDemo.WriteLine("\u001b[38;2;255;140;60m真橙色\u001b[0m / \u001b[38;2;70;170;255m真蓝色\u001b[0m / \u001b[39m回到默认前景\u001b[0m");
            ConsoleHint.Text = string.Format("256 色与真彩走同一张调色板，当前 {0} 行。", ConsoleDemo.LineCount);
        }

        private void OnConsoleProc(object sender, RoutedEventArgs e)
        {
            if (!_demoReady)
            {
                return;
            }

            ConsoleDemo.WriteLine("[proc] 读取子进程输出…");
            var startInfo = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c set");
            startInfo.RedirectStandardOutput = true;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            var proc = System.Diagnostics.Process.Start(startInfo);
            proc.OutputDataReceived += delegate(object s2, System.Diagnostics.DataReceivedEventArgs a2)
            {
                if (a2.Data == null)
                {
                    return;
                }

                Dispatcher.BeginInvoke(new Action(delegate
                {
                    ConsoleDemo.WriteLine(FluentLogLevel.Info, a2.Data);
                    ConsoleHint.Text = string.Format("子进程输出中，当前 {0} 行，已丢弃 {1} 行。", ConsoleDemo.LineCount, ConsoleDemo.TrimmedLines);
                }));
            };
            proc.EnableRaisingEvents = true;
            proc.Exited += delegate
            {
                proc.Dispose();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    ConsoleDemo.WriteLine(FluentLogLevel.Info, "[proc] 子进程结束");
                    ConsoleHint.Text = string.Format("子进程结束，共 {0} 行，丢弃 {1} 行。", ConsoleDemo.LineCount, ConsoleDemo.TrimmedLines);
                }));
            };
            proc.BeginOutputReadLine();
        }

        private void OnConsoleClear(object sender, RoutedEventArgs e)
        {
            ConsoleDemo.Clear();
            ConsoleHint.Text = "已清空输出。";
        }

        private void OnConsoleAnsiMode(object sender, RoutedEventArgs e)
        {
            bool strip = ConsoleStrip.IsChecked == true;
            ConsoleDemo.AnsiRendering = strip ? FluentConsoleAnsi.Strip : FluentConsoleAnsi.Parse;
            ConsoleDemo.Text = strip
                ? "剥色模式：转义序列既不显示也不上色。"
                : "解析模式：转义序列上色，控制符不占位。";
            ConsoleHint.Text = "改的是 AnsiRendering，只影响之后写入的内容。";
        }

        private void WireChartDemos()
        {
            string[] months = { "1月", "2月", "3月", "4月", "5月", "6月" };
            Func<string[], double[], List<object>> column = delegate(string[] labels, double[] values)
            {
                var rows = new List<object>();
                for (int i = 0; i < labels.Length; i++)
                {
                    rows.Add(new { Label = labels[i], Value = values[i] });
                }

                return rows;
            };

            GalleryLine.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "今年",
                    ItemsSource = column(months, new double[] { 12, 18, 15, 22, 28, 25 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                },
                new FluentChartSeries
                {
                    Name = "去年",
                    ItemsSource = column(months, new double[] { 8, 11, 14, 13, 19, 24 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };
            GalleryLine.Smooth = true;
            GalleryLine.ShowArea = true;

            GalleryBar.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "门店 A",
                    ItemsSource = column(months, new double[] { 32, 41, 38, 47, 52, 49 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                },
                new FluentChartSeries
                {
                    Name = "门店 B",
                    ItemsSource = column(months, new double[] { 24, 30, 36, 33, 40, 44 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };

            GalleryPie.Series = new FluentChartSeriesCollection
            {
                new FluentChartSeries
                {
                    Name = "品类占比",
                    ItemsSource = column(new[] { "数码", "服饰", "食品", "家居", "其他" }, new double[] { 38, 26, 18, 12, 6 }),
                    ValuePath = "Value",
                    LabelPath = "Label"
                }
            };

            GalleryGauge.Indicators = new FluentGaugeIndicatorCollection
            {
                new FluentGaugeIndicator { Name = "负载", Value = 63.5, Minimum = 0, Maximum = 100 }
            };
        }

        #endregion
    }
}
