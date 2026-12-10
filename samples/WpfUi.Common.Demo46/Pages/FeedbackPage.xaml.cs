using System;
using System.Windows;
using System.Windows.Threading;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 反馈与通知演示页：区块顺序与蓝本 WinformUi.Demo 的 FeedbackPage 一致——
    /// 进度指示 / FluentInfoBar / 徽章 / Snackbar 与 Toast / 托盘与加载遮罩；
    /// 蓝本没有对应物的库内控件（StepBar / ChatBubble / CompareSlider / CoverView 家族）排在后面。
    /// </summary>
    public partial class FeedbackPage : FluentPage
    {
        /// <summary>当前遮罩实例（静态 Show 返回，回调里隐藏）。</summary>
        private FluentLoadingScreen _loadingScreen;

        /// <summary>延时隐藏遮罩的计时器。</summary>
        private DispatcherTimer _loadingTimer;

        /// <summary>构造函数。</summary>
        public FeedbackPage()
        {
            InitializeComponent();
        }

        // ------------------------------------------------------------ 一、进度指示

        /// <summary>进度加一成，上限 100（与蓝本的 Math.Min(100, Value + 10) 一致）。</summary>
        private void OnProgressPlus(object sender, RoutedEventArgs e)
        {
            if (WorkBar == null)
            {
                return;
            }

            UpdateProgress(Math.Min(WorkBar.Maximum, WorkBar.Value + 10));
        }

        /// <summary>进度归零。</summary>
        private void OnProgressReset(object sender, RoutedEventArgs e)
        {
            if (WorkBar == null)
            {
                return;
            }

            UpdateProgress(WorkBar.Minimum);
        }

        /// <summary>启停环形进度。</summary>
        private void OnRingToggle(object sender, RoutedEventArgs e)
        {
            if (DemoRing == null)
            {
                return;
            }

            DemoRing.IsActive = !DemoRing.IsActive;
        }

        /// <summary>进度三件套联动：进度条、圆弧扫过角（百分比 × 3.6 度）与百分比标签。</summary>
        private void UpdateProgress(double value)
        {
            if (WorkBar == null || DemoArc == null || ProgressValueLabel == null)
            {
                return;
            }

            WorkBar.Value = value;
            DemoArc.EndAngle = value * 3.6;
            ProgressValueLabel.Text = ((int)value).ToString() + "%";
        }

        // ------------------------------------------------------------ 二、InfoBar

        /// <summary>切到信息级。</summary>
        private void OnSeverityInfo(object sender, RoutedEventArgs e)
        {
            if (DemoInfoBar == null)
            {
                return;
            }

            DemoInfoBar.Severity = InfoBarSeverity.Informational;
        }

        /// <summary>切到成功级。</summary>
        private void OnSeveritySuccess(object sender, RoutedEventArgs e)
        {
            if (DemoInfoBar == null)
            {
                return;
            }

            DemoInfoBar.Severity = InfoBarSeverity.Success;
        }

        /// <summary>切到警告级。</summary>
        private void OnSeverityWarning(object sender, RoutedEventArgs e)
        {
            if (DemoInfoBar == null)
            {
                return;
            }

            DemoInfoBar.Severity = InfoBarSeverity.Warning;
        }

        /// <summary>切到错误级。</summary>
        private void OnSeverityError(object sender, RoutedEventArgs e)
        {
            if (DemoInfoBar == null)
            {
                return;
            }

            DemoInfoBar.Severity = InfoBarSeverity.Error;
        }

        // ------------------------------------------------------------ 三、徽章

        /// <summary>数值徽章加一。</summary>
        private void OnBadgePlus(object sender, RoutedEventArgs e)
        {
            if (BadgeNum == null)
            {
                return;
            }

            BadgeNum.Value = BadgeNum.Value + 1;
        }

        /// <summary>数值徽章减一，减到 0 为止（0 时库内自动收成圆点）。</summary>
        private void OnBadgeMinus(object sender, RoutedEventArgs e)
        {
            if (BadgeNum == null)
            {
                return;
            }

            BadgeNum.Value = Math.Max(0, BadgeNum.Value - 1);
        }

        // ------------------------------------------------------------ 四、Snackbar 与 Toast

        /// <summary>在宿主窗口底部弹一条 Snackbar（蓝本同款静态重载）。</summary>
        private void OnSnackbarShow(object sender, RoutedEventArgs e)
        {
            FluentSnackbar.Show(Window.GetWindow(this), "已保存", "文档已写入磁盘。", "撤销");
        }

        /// <summary>信息级 Toast。</summary>
        private void OnToastInfo(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("Toast 信息", "这是一条普通信息通知。", InfoBarSeverity.Informational, TimeSpan.FromSeconds(4));
        }

        /// <summary>成功级 Toast。</summary>
        private void OnToastSuccess(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("Toast 成功", "操作已成功完成。", InfoBarSeverity.Success, TimeSpan.FromSeconds(4));
        }

        /// <summary>警告级 Toast。</summary>
        private void OnToastWarning(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("Toast 警告", "连接断开，稍后自动重试。", InfoBarSeverity.Warning, TimeSpan.FromSeconds(4));
        }

        /// <summary>错误级 Toast。</summary>
        private void OnToastError(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("Toast 错误", "无法保存，请检查权限。", InfoBarSeverity.Error, TimeSpan.FromSeconds(4));
        }

        // ------------------------------------------------------------ 五、托盘与加载遮罩

        /// <summary>注册托盘图标：复用主窗口的 RegisterTray（内部会顺带弹一枚气球提示）。</summary>
        private void OnTrayRegister(object sender, RoutedEventArgs e)
        {
            MainWindow host = Window.GetWindow(this) as MainWindow;
            if (host != null)
            {
                host.RegisterTray();
            }
        }

        /// <summary>盖一层全屏加载遮罩，2 秒后自动收起（蓝本同款时长）。</summary>
        private void OnLoadingShow(object sender, RoutedEventArgs e)
        {
            if (_loadingScreen != null)
            {
                return;
            }

            _loadingScreen = FluentLoadingScreen.Show(Window.GetWindow(this), "正在加载，请稍候…");

            _loadingTimer = new DispatcherTimer();
            _loadingTimer.Interval = TimeSpan.FromSeconds(2);
            _loadingTimer.Tick += new EventHandler(OnLoadingTick);
            _loadingTimer.Start();
        }

        /// <summary>计时到点收起遮罩。</summary>
        private void OnLoadingTick(object sender, EventArgs e)
        {
            if (_loadingTimer != null)
            {
                _loadingTimer.Stop();
                _loadingTimer.Tick -= new EventHandler(OnLoadingTick);
            }

            if (_loadingScreen != null)
            {
                _loadingScreen.HideScreen();
                _loadingScreen = null;
            }
        }

        // ------------------------------------------------------------ 库内特有控件

        /// <summary>步骤条前进。</summary>
        private void OnStepNext(object sender, RoutedEventArgs e)
        {
            if (DemoSteps == null || StepEchoLabel == null)
            {
                return;
            }

            if (DemoSteps.StepIndex < DemoSteps.Steps.Count - 1)
            {
                DemoSteps.StepIndex = DemoSteps.StepIndex + 1;
            }

            DemoSteps.Status = FluentStepStatus.Progress;
            UpdateStepEcho();
        }

        /// <summary>步骤条后退。</summary>
        private void OnStepPrev(object sender, RoutedEventArgs e)
        {
            if (DemoSteps == null || StepEchoLabel == null)
            {
                return;
            }

            if (DemoSteps.StepIndex > 0)
            {
                DemoSteps.StepIndex = DemoSteps.StepIndex - 1;
            }

            DemoSteps.Status = FluentStepStatus.Progress;
            UpdateStepEcho();
        }

        /// <summary>整条标记成功。</summary>
        private void OnStepSuccess(object sender, RoutedEventArgs e)
        {
            if (DemoSteps == null || StepEchoLabel == null)
            {
                return;
            }

            DemoSteps.Status = FluentStepStatus.Success;
            UpdateStepEcho();
        }

        /// <summary>当前步骤标记失败。</summary>
        private void OnStepError(object sender, RoutedEventArgs e)
        {
            if (DemoSteps == null || StepEchoLabel == null)
            {
                return;
            }

            DemoSteps.Status = FluentStepStatus.Error;
            UpdateStepEcho();
        }

        /// <summary>刷新步骤回显文案。</summary>
        private void UpdateStepEcho()
        {
            if (DemoSteps == null || StepEchoLabel == null)
            {
                return;
            }

            StepEchoLabel.Text = "步骤:" + (DemoSteps.StepIndex + 1).ToString() + "/" +
                DemoSteps.Steps.Count.ToString() + " " + DemoSteps.Status;
        }

        /// <summary>对比滑块拖动回显（Value 是 0-100 百分数）；解析期初值也会触发一次，此时命名字段尚未赋值。</summary>
        private void OnCompareChanged(object sender, EventArgs e)
        {
            if (CompareEchoLabel == null)
            {
                return;
            }

            CompareEchoLabel.Text = "对比:" + ((int)CompareValueOf(sender)).ToString() + "%";
        }

        /// <summary>取事件源上的对比值。</summary>
        private static double CompareValueOf(object sender)
        {
            FluentCompareSlider slider = sender as FluentCompareSlider;
            if (slider != null)
            {
                return slider.Value;
            }

            return 0;
        }

        /// <summary>封面视图选中变化。</summary>
        private void OnCoverChanged(object sender, EventArgs e)
        {
            if (CoverView == null)
            {
                return;
            }

            FluentToast.Show("封面", "选中了第 " + (CoverView.SelectedIndex + 1).ToString() + " 张封面。", InfoBarSeverity.Informational);
        }
    }
}
