using System;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 基础控件页：对齐蓝本 BasicPage 的六个区块（按钮外观 / 按钮家族 / 标签提示分隔线 /
    /// 图标 / 圆角图片 / 卡片家族），末尾保留本库特有的 Shield 与 Tag 区块。
    /// 蓝本的 FluentToggleSwitch、FluentThumbRate、FluentRatingControl 已按要求移到 InputPage。
    /// </summary>
    public partial class BasicPage : FluentPage
    {
        public BasicPage()
        {
            InitializeComponent();
        }

        /// <summary>六种外观按钮共用：按 Tag 内容弹 Toast 报告点击了哪种外观。</summary>
        private void OnAppearanceClick(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null)
            {
                return;
            }

            FluentToast.Show("按钮", "点击了「" + Convert.ToString(button.Tag) + "」外观按钮。", InfoBarSeverity.Informational);
        }

        /// <summary>按下切换按钮置为按下态，回显标签改为「已按下」（解析期触发时标签未就绪，直接跳过）。</summary>
        private void OnToggleChecked(object sender, RoutedEventArgs e)
        {
            if (ToggleStateLabel == null)
            {
                return;
            }

            ToggleStateLabel.Text = "已按下";
        }

        /// <summary>按下切换按钮恢复未按下态，回显标签改为「未按下」（解析期触发时标签未就绪，直接跳过）。</summary>
        private void OnToggleUnchecked(object sender, RoutedEventArgs e)
        {
            if (ToggleStateLabel == null)
            {
                return;
            }

            ToggleStateLabel.Text = "未按下";
        }

        /// <summary>超链接按钮点击：弹 Toast 说明 Click 事件（设 NavigateUri 后会用系统默认方式打开地址）。</summary>
        private void OnHyperlinkClick(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("超链接", "FluentHyperlinkButton 点击事件；设 NavigateUri 后会用系统默认方式打开地址。", InfoBarSeverity.Success);
        }

        /// <summary>可点击卡片点击：弹 Toast。</summary>
        private void OnCardActionClick(object sender, RoutedEventArgs e)
        {
            FluentToast.Show("卡片", "FluentCardAction 被点击。", InfoBarSeverity.Informational);
        }

        /// <summary>标签条里的标签被移除（CanRemove=True 才有删除钮）：弹 Toast。</summary>
        private void OnTagRemoved(object sender, EventArgs e)
        {
            FluentToast.Show("标签", "一个 FluentTag 被移除了（CanRemove=True 才会显示删除钮）。", InfoBarSeverity.Warning);
        }
    }
}
