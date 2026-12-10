using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Gallery
{
    /// <summary>
    /// 导航演示页：页面只写排版，实例化、缓存与前后退栈都交给 FluentNavigationView 内部的 FluentFrame。
    /// </summary>
    public class NavHomeDemoPage : FluentPage
    {
        public NavHomeDemoPage()
        {
            Content = NavDemoPageFactory.Body("开始", "点导航项即换页；来回切同一页时命中缓存，输入内容不会丢。");
        }
    }

    /// <summary>关掉缓存的页面，用来对比「每次进入都是新实例」。</summary>
    public class NavComponentsDemoPage : FluentPage
    {
        public NavComponentsDemoPage()
        {
            NavigationCacheMode = NavigationCacheMode.Disabled;
            Content = NavDemoPageFactory.Body("组件", "本页 NavigationCacheMode=Disabled，每次进入都重建。");
        }
    }

    public class NavTypographyDemoPage : FluentPage
    {
        public NavTypographyDemoPage()
        {
            Content = NavDemoPageFactory.Body("排版", "字号标尺与 WinformUi 同源：Caption 12 / Body 14 / Subtitle 20 / Title 28。");
        }
    }

    public class NavSettingsDemoPage : FluentPage
    {
        public NavSettingsDemoPage()
        {
            Content = NavDemoPageFactory.Body("设置", "底部项与主列表共用同一套条目样式；收起导航栏时只留图标。");
        }
    }

    /// <summary>带参数的详情页：同一类型按不同导航参数各自缓存一份。</summary>
    public class NavDetailDemoPage : FluentPage
    {
        private readonly FluentLabel _paramLabel;

        public NavDetailDemoPage()
        {
            StackPanel panel = NavDemoPageFactory.Body("详情", "导航项的 Tag 会作为导航参数传进来，不同参数各缓存一份。");
            _paramLabel = new FluentLabel { Margin = new Thickness(0, 12, 0, 0), UseSecondaryColor = false };
            panel.Children.Add(_paramLabel);
            Content = panel;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _paramLabel.Text = "参数：" + (e.Parameter ?? "（无）") + "　模式：" + e.Mode;
        }
    }

    /// <summary>演示页共用的排版，省掉每个页面重复写一段 StackPanel。</summary>
    internal static class NavDemoPageFactory
    {
        public static StackPanel Body(string title, string description)
        {
            var panel = new StackPanel();
            panel.Children.Add(new FluentLabel
            {
                Text = title,
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                UseSecondaryColor = false
            });
            panel.Children.Add(new FluentLabel
            {
                Text = "FluentPage 自带 24/16 页面留白，背景取 LayerFillDefault。",
                Margin = new Thickness(0, 6, 0, 0)
            });
            panel.Children.Add(new FluentLabel
            {
                Text = description,
                Margin = new Thickness(0, 12, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
            return panel;
        }
    }
}
