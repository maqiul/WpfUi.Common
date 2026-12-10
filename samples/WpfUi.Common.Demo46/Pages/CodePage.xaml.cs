using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using WpfUi.Common.Controls;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 代码与滚动页：FluentCodeBlock 两种语言、FluentRichTextBox 富文本追加与可选开关、
    /// FluentScrollBar 三种形态。对应蓝本 CodePage。
    /// </summary>
    public partial class CodePage : FluentPage
    {
        /// <summary>C# 示例源码（含关键字、字符串与注释三类着色样本）。</summary>
        private const string CsSample = "class Demo\n"
            + "{\n"
            + "    // 注释行\n"
            + "    static void Main()\n"
            + "    {\n"
            + "        string msg = \"hello, fluent\";\n"
            + "        System.Console.WriteLine(msg); // 打印\n"
            + "    }\n"
            + "}";

        /// <summary>XAML 示例源码。</summary>
        private const string XamlSample = "<StackPanel Orientation=\"Vertical\">\n"
            + "    <Button Content=\"确定\" />\n"
            + "    <!-- XAML 注释 -->\n"
            + "</StackPanel>";

        public CodePage()
        {
            InitializeComponent();

            CodeCs.Code = CsSample;
            CodeXaml.Code = XamlSample;
            Loaded += new RoutedEventHandler(OnPageLoaded);
        }

        /// <summary>首帧后追加富文本，确保文档已就绪。</summary>
        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            if (Rich == null || Rich.Document == null)
            {
                return;
            }

            if (_richFilled)
            {
                return;
            }

            _richFilled = true;
            Paragraph block = new Paragraph();
            block.Inlines.Add(new Run("富文本外壳（可编辑）\n") { Foreground = Brushes.Crimson, FontWeight = FontWeights.Bold });
            block.Inlines.Add(new Run("正文段落：支持颜色与粗体追加。\n") { Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)) });
            block.Inlines.Add(new Run("焦点时底部显示强调条。") { Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x99, 0x99)), FontWeight = FontWeights.Bold });
            Rich.Document.Blocks.Clear();
            Rich.Document.Blocks.Add(block);
        }

        /// <summary>富文本是否已填充，避免导航返回时重复追加。</summary>
        private bool _richFilled;

        private void OnCopyCsClick(object sender, RoutedEventArgs e)
        {
            CodeCs.CopySourceToClipboard();
            FluentToast.Show("已复制", "C# 源码已写入剪贴板。", InfoBarSeverity.Success);
        }

        private void OnRichSelClick(object sender, RoutedEventArgs e)
        {
            if (Rich == null || RichSel == null)
            {
                return;
            }

            Rich.IsTextSelectionEnabled = RichSel.IsChecked == true;
        }

        private void OnBarValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (BarEchoLabel == null)
            {
                return;
            }

            BarEchoLabel.Text = "值:" + ((int)e.NewValue).ToString();
        }
    }
}
