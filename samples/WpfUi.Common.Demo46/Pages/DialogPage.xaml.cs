using System;
using System.Collections.Generic;
using System.Windows;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 对话框与菜单演示页：区块顺序与蓝本 WinformUi.Demo 的 DialogPage 一致——
    /// FluentMessageBox / FluentContentDialog 与 FluentFlyout / FluentContextMenu 与 FluentToolBar / FluentMenu；
    /// 蓝本没有对应物的库内控件（Popup / DropDownList / Toast / Drawer）排在后面。
    /// </summary>
    public partial class DialogPage : FluentPage
    {
        /// <summary>锚定浮出层（蓝本在按钮点击里现场 new，这里同样懒建一次复用）。</summary>
        private FluentFlyout _flyout;

        /// <summary>构造函数：填充下拉列表数据源并挂接浮层事件。</summary>
        public DialogPage()
        {
            InitializeComponent();

            OptionList.DisplayMember = "Name";
            OptionList.ValueMember = "Code";
            OptionList.DataSource = BuildOptions();

            FluentPopup popup = (FluentPopup)Resources["DemoPopup"];
            popup.Closed += new EventHandler(OnPopupClosed);
        }

        // ------------------------------------------------------------ 一、消息框

        /// <summary>简单提示：单 OK 按钮 + 信息图标。</summary>
        private void OnMsgSimple(object sender, RoutedEventArgs e)
        {
            FluentMessageBox.Show(Window.GetWindow(this), "这是一条消息提示。", "提示",
                FluentMessageBoxButtons.OK, FluentMessageBoxIcon.Information);
        }

        /// <summary>确认/取消：YesNo + 问号图标，返回值回显到标签。</summary>
        private void OnMsgConfirm(object sender, RoutedEventArgs e)
        {
            if (MsgResultLabel == null)
            {
                return;
            }

            FluentMessageBoxResult result = FluentMessageBox.Show(Window.GetWindow(this), "是否继续删除操作?", "确认",
                FluentMessageBoxButtons.YesNo, FluentMessageBoxIcon.Question);
            MsgResultLabel.Text = "结果: " + result;
        }

        // ------------------------------------------------------------ 二、内容对话框与浮出层

        /// <summary>打开内容对话框：标题 + 两行正文 + 主/次/关闭三按钮（蓝本同款文案）。</summary>
        private void OnDialogOpen(object sender, RoutedEventArgs e)
        {
            FluentContentDialog dialog = new FluentContentDialog();
            dialog.Title = "订阅确认";
            dialog.Content = new FluentLabel
            {
                Text = "内容对话框支持任意控件宿主，\r\n主/次/关闭三按钮。",
                UseSecondaryColor = false,
                TextWrapping = TextWrapping.Wrap
            };
            dialog.PrimaryButtonText = "订阅";
            dialog.SecondaryButtonText = "以后再说";
            dialog.CloseButtonText = "取消";
            dialog.Show(Window.GetWindow(this));
        }

        /// <summary>锚定弹出：在按钮旁浮出一行说明（蓝本同款）。</summary>
        private void OnFlyoutOpen(object sender, RoutedEventArgs e)
        {
            if (FlyoutAnchor == null)
            {
                return;
            }

            if (_flyout == null)
            {
                _flyout = new FluentFlyout();
                _flyout.Content = new FluentLabel
                {
                    Text = "FluentFlyout：锚定控件旁弹出浮层。",
                    UseSecondaryColor = false,
                    Padding = new Thickness(10)
                };
            }

            _flyout.ShowAt(FlyoutAnchor);
        }

        // ------------------------------------------------------------ 库内特有控件：Popup

        /// <summary>Popup 锚定在按钮下方弹出。</summary>
        private void OnPopupOpen(object sender, RoutedEventArgs e)
        {
            if (PopupAnchor == null || EchoLabel == null)
            {
                return;
            }

            FluentPopup popup = (FluentPopup)Resources["DemoPopup"];
            popup.ShowBelow(PopupAnchor, 150, 240);
            EchoLabel.Text = "浮层:Popup 已弹出";
        }

        /// <summary>Popup 内容里的关闭按钮。</summary>
        private void OnPopupClose(object sender, RoutedEventArgs e)
        {
            FluentPopup popup = (FluentPopup)Resources["DemoPopup"];
            popup.Close();
        }

        /// <summary>Popup 关闭后回显（含点空白自动关）。</summary>
        private void OnPopupClosed(object sender, EventArgs e)
        {
            if (EchoLabel == null)
            {
                return;
            }

            EchoLabel.Text = "浮层:Popup 已收起";
        }

        // ------------------------------------------------------------ 库内特有控件：DropDownList

        /// <summary>内嵌下拉列表点选。</summary>
        private void OnOptionClicked(object sender, EventArgs e)
        {
            if (OptionList == null || ListEchoLabel == null)
            {
                return;
            }

            OptionItem item = OptionList.SelectedItem as OptionItem;
            if (item != null)
            {
                ListEchoLabel.Text = "选中:" + item.Name + "（" + item.Code + "）";
            }
        }

        // ------------------------------------------------------------ 库内特有控件：Toast

        /// <summary>四类 Toast。</summary>
        private void OnToastInfo(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("提示", "这是一条普通信息。", InfoBarSeverity.Informational);
        }

        /// <summary>成功级 Toast。</summary>
        private void OnToastSuccess(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("完成", "操作已成功执行。", InfoBarSeverity.Success);
        }

        /// <summary>警告级 Toast。</summary>
        private void OnToastWarn(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("注意", "磁盘空间不足 10%。", InfoBarSeverity.Warning);
        }

        /// <summary>错误级 Toast，并指定停留时长。</summary>
        private void OnToastError(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("失败", "连接已断开，请检查网络。", InfoBarSeverity.Error, TimeSpan.FromSeconds(5));
        }

        // ------------------------------------------------------------ 库内特有控件：Drawer

        /// <summary>打开右侧抽屉：ShowIn 一行挂到宿主窗口并滑入。</summary>
        private void OnDrawerOpen(object sender, RoutedEventArgs e)
        {
            FluentDrawer drawer = (FluentDrawer)Resources["DemoDrawer"];
            drawer.ShowIn(Window.GetWindow(this));
        }

        /// <summary>抽屉内“完成”按钮。</summary>
        private void OnDrawerClose(object sender, RoutedEventArgs e)
        {
            FluentDrawer drawer = (FluentDrawer)Resources["DemoDrawer"];
            drawer.Close();
        }

        /// <summary>构造下拉列表数据源。</summary>
        private static List<OptionItem> BuildOptions()
        {
            List<OptionItem> list = new List<OptionItem>();
            list.Add(new OptionItem("P0", "低优先级"));
            list.Add(new OptionItem("P1", "中优先级"));
            list.Add(new OptionItem("P2", "高优先级"));
            list.Add(new OptionItem("P3", "紧急"));
            return list;
        }

        /// <summary>下拉列表演示项。</summary>
        private sealed class OptionItem
        {
            /// <summary>编码。</summary>
            public string Code { get; set; }

            /// <summary>名称。</summary>
            public string Name { get; set; }

            /// <summary>构造函数。</summary>
            public OptionItem(string code, string name)
            {
                Code = code;
                Name = name;
            }
        }
    }
}
