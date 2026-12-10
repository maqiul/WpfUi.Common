using System;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 导航与容器页：FluentTabView / FluentTabControl / 展开器 / FluentSplitContainer /
    /// FluentWrapPanel / FluentUniformGrid / FluentScrollViewer / FluentBreadcrumbBar，
    /// 外加标题栏演示窗入口。对应蓝本 ContainersPage。
    /// </summary>
    public partial class ContainersPage : FluentPage
    {
        /// <summary>本次会话里新增的页签数。</summary>
        private int _tabsAdded;

        public ContainersPage()
        {
            InitializeComponent();

            Crumbs.SetPath("首页", "列表", "详情");
            SplitHost.SetSplitterRatio(0.4);
            EchoRatio();
        }

        private void OnTabAdding(object sender, TabViewTabAddingEventArgs e)
        {
            if (TabEchoLabel == null)
            {
                return;
            }

            _tabsAdded = _tabsAdded + 1;
            TabEchoLabel.Text = "已新增 " + _tabsAdded.ToString() + " 个页签（可拖动重排、点 × 关闭）";
        }

        private void OnInnerTabChanged(object sender, EventArgs e)
        {
            if (InnerTabEchoLabel == null || InnerTabs == null)
            {
                return;
            }

            FluentTabItem item = InnerTabs.SelectedItem as FluentTabItem;
            InnerTabEchoLabel.Text = "当前:" + (item == null ? "无" : Convert.ToString(item.Header));
        }

        private void OnExpanderChanged(object sender, EventArgs e)
        {
            if (ExpanderEchoLabel == null || sender == null)
            {
                return;
            }

            FluentExpander expander = sender as FluentExpander;
            if (expander == null)
            {
                return;
            }

            ExpanderEchoLabel.Text = "展开器当前:" + (expander.IsExpanded ? "展开" : "收起");
        }

        private void OnCardExpanderChanged(object sender, EventArgs e)
        {
            if (ExpanderEchoLabel == null || DemoCardExpander == null)
            {
                return;
            }

            ExpanderEchoLabel.Text = "卡片展开器:" + (DemoCardExpander.IsExpanded ? "展开" : "收起");
        }

        private void OnSplitterMoved(object sender, RoutedEventArgs e)
        {
            EchoRatio();
        }

        private void OnRatioLeftClick(object sender, RoutedEventArgs e)
        {
            SplitHost.SetSplitterRatio(0.4);
            EchoRatio();
        }

        private void OnRatioHalfClick(object sender, RoutedEventArgs e)
        {
            SplitHost.SetSplitterRatio(0.5);
            EchoRatio();
        }

        /// <summary>把当前分隔比写回提示行。</summary>
        private void EchoRatio()
        {
            if (SplitEchoLabel == null || SplitHost == null)
            {
                return;
            }

            SplitEchoLabel.Text = "分隔比:" + SplitHost.SplitterRatio.ToString("0.00");
        }

        private void OnCrumbClicked(object sender, FluentBreadcrumbItemEventArgs e)
        {
            if (CrumbEchoLabel == null)
            {
                return;
            }

            CrumbEchoLabel.Text = "点击了第 " + (e.Index + 1).ToString() + " 级：" + Convert.ToString(e.Item);
        }

        private void OnOpenChromeClick(object sender, RoutedEventArgs e)
        {
            ChromeDemoWindow window = new ChromeDemoWindow();
            window.Owner = Window.GetWindow(this);
            window.Show();
        }
    }
}
