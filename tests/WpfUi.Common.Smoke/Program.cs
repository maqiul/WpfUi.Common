﻿using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WpfUi.Common.Controls;
using WpfUi.Common.Interop;
using WpfUi.Common.Markup;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Smoke
{
    /// <summary>
    /// 无界面自检：在 STA 线程上把控件放进窗口并完成一次布局，校验主题令牌、
    /// 外观取色、图标强制转换与 Themes/Generic.xaml 是否真正接通。退出码非 0 表示失败。
    /// </summary>
    internal static class Program
    {
        private static int _failed;
        private static int _passed;

        /// <summary>进程启动时的 UI 文化：依赖属性默认值就冻在这个时刻，取词断言要拿它做基准。</summary>
        private static readonly System.Globalization.CultureInfo InitialUiCulture = System.Threading.Thread.CurrentThread.CurrentUICulture;
        private static readonly System.Collections.Generic.List<Window> _roots = new System.Collections.Generic.List<Window>();

        [STAThread]
        private static int Main()
        {
            // 控制台默认跟随系统代码页（GBK），中文断言名会显示成乱码
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            // 与真实接入方一致：令牌字典 + 控件字典都并进 Application.Resources，
            // 否则代码里按 key 引用的样式（如候选项样式）在测试进程内解析不到
            var app = new Application();
            app.Resources.MergedDictionaries.Add(new ControlsDictionary());
            ApplicationThemeManager.Apply(ApplicationTheme.Light);

            if (Environment.GetCommandLineArgs().Length > 1)
            {
                if (Environment.GetCommandLineArgs()[1] == "render")
                {
                    RenderIcons();
                    return 0;
                }

                if (Environment.GetCommandLineArgs()[1] == "inputs")
                {
                    RenderInputs();
                    return 0;
                }

                if (Environment.GetCommandLineArgs()[1] == "lists")
                {
                    RenderLists();
                    return 0;
                }

                try
                {
                    var rd = new ResourceDictionary { Source = new Uri("pack://application:,,,/WpfUi.Common;component/Themes/Generic.xaml", UriKind.Absolute) };
                    Console.WriteLine("Generic.xaml 载入成功，合并数=" + rd.MergedDictionaries.Count);
                    var inner = rd.MergedDictionaries[0];
                    Console.WriteLine("Controls.xaml 合并数=" + inner.MergedDictionaries.Count);
                    Console.WriteLine("FluentButton 样式键存在=" + inner.Contains(typeof(FluentButton)));
                    var b = new FluentButton();
                    b.ApplyTemplate();
                    Console.WriteLine("template=" + (b.Template == null ? "null" : b.Template.TargetType.ToString()));
                }
                catch (Exception e)
                {
                    Console.WriteLine("Generic.xaml 载入失败: " + e.GetType().Name + " :: " + e.Message);
                    Exception inner2 = e.InnerException;
                    while (inner2 != null) { Console.WriteLine("   <- " + inner2.GetType().Name + " :: " + inner2.Message); inner2 = inner2.InnerException; }
                }
                return 0;
            }

            Check("主题：浅色调色板生效", delegate
            {
                AreEqual(ApplicationTheme.Light, ApplicationThemeManager.EffectiveTheme);
                AreEqual("#B3FFFFFF", ApplicationThemeManager.Palette.ControlFillDefault.ToString());
            });

            Check("样式：默认样式来自 Themes/Generic.xaml", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定" });
                True(button.Template != null, "default template");
                True(button.Template.FindName("RootBorder", button) is Border, "RootBorder");
                True(button.Template.FindName("IconPresenter", button) is ContentPresenter, "IconPresenter");
            });

            Check("取色：Secondary 常态取控件填充令牌", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定" });
                AreEqual(ApplicationThemeManager.Palette.ControlFillDefault, ColorOf(button.Background));
                AreEqual(ApplicationThemeManager.Palette.TextFillPrimary, ColorOf(button.Foreground));
            });

            Check("取色：切到 Primary 使用强调色", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定" });
                button.Appearance = ControlAppearance.Primary;
                AreEqual(ApplicationThemeManager.Palette.AccentFillDefault, ColorOf(button.Background));
                AreEqual(ApplicationThemeManager.Palette.TextOnAccentPrimary, ColorOf(button.Foreground));
            });

            Check("主题切换：合并字典顶替后 DynamicResource 重解析", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定", Appearance = ControlAppearance.Primary });
                Brush before = button.Background;
                ApplicationThemeManager.Apply(ApplicationTheme.Dark);
                True(!ReferenceEquals(before, button.Background), "brush instance replaced");
                AreEqual(ApplicationThemeManager.Palette.AccentFillDefault, ColorOf(button.Background));
                AreEqual(ApplicationTheme.Dark, ApplicationThemeManager.EffectiveTheme);
            });

            Check("主题切回：其它外观同样跟随", delegate
            {
                ApplicationThemeManager.Apply(ApplicationTheme.Light);
                FluentButton button = Host(new FluentButton { Content = "确定", Appearance = ControlAppearance.Danger });
                AreEqual(ApplicationThemeManager.Palette.SystemFillCriticalBackground, ColorOf(button.Background));
                AreEqual(ApplicationThemeManager.Palette.TextFillPrimary, ColorOf(button.Foreground));
            });

            Check("禁用态：取禁用填充", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定", Appearance = ControlAppearance.Primary });
                button.IsEnabled = false;
                AreEqual(ApplicationThemeManager.Palette.AccentFillDisabled, ColorOf(button.Background));
                AreEqual(ApplicationThemeManager.Palette.TextOnAccentDisabled, ColorOf(button.Foreground));
            });

            Check("显式赋值优先于外观取色", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定" });
                var explicitBrush = new SolidColorBrush(Colors.Magenta);
                button.Background = explicitBrush;
                button.Appearance = ControlAppearance.Primary;
                True(ReferenceEquals(explicitBrush, button.Background), "local value kept");

                button.ClearValue(Control.BackgroundProperty);
                button.Appearance = ControlAppearance.Secondary;
                AreEqual(ApplicationThemeManager.Palette.ControlFillDefault, ColorOf(button.Background));
            });

            Check("图标：SymbolRegular 枚举隐式转换为 SymbolIcon", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "首页" });
                button.Icon = SymbolRegular.Home24;
                SymbolIcon icon = (SymbolIcon)button.GetValue(FluentButton.IconProperty);
                AreEqual(SymbolRegular.Home24, icon.Symbol);
                True(icon.Glyph.Length > 0, "glyph resolved");

                ContentPresenter presenter = (ContentPresenter)button.Template.FindName("IconPresenter", button);
                True(presenter.Visibility == Visibility.Visible, "icon presenter shown");
            });

            Check("图标：无图标时图标位折叠", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定" });
                ContentPresenter presenter = (ContentPresenter)button.Template.FindName("IconPresenter", button);
                True(presenter.Visibility == Visibility.Collapsed, "icon presenter collapsed");
            });

            Check("按钮：文字居中不被图标间距顶偏", delegate
            {
                var button = new FluentButton { Content = "开始下载" };
                HostShown(button);
                button.UpdateLayout();

                ContentPresenter text = (ContentPresenter)button.Template.FindName("ContentPresenter", button);
                True(text.Margin.Left == 0, "无图标时不留左侧间距");
                double plain = text.TranslatePoint(new Point(text.ActualWidth / 2, 0), button).X;
                True(Math.Abs(plain - button.ActualWidth / 2) < 0.5, "文字落在按钮正中");

                button.Icon = SymbolRegular.Play20;
                button.UpdateLayout();
                True(text.Margin.Left == 8, "有图标时补回 8 间距");
                True(text.TranslatePoint(new Point(text.ActualWidth / 2, 0), button).X > plain, "图标把文字往右推");
            });

            Check("图标：空枚举归一为 null", delegate
            {
                FluentButton button = Host(new FluentButton { Content = "确定", Icon = new SymbolIcon(SymbolRegular.Home24) });
                button.Icon = SymbolRegular.Empty;
                True(button.GetValue(FluentButton.IconProperty) == null, "empty coerced to null");
            });

            Check("图标：内嵌字体族可解析", delegate
            {
                FontFamily regular = (FontFamily)Application.Current.Resources["FluentSystemIconsRegular"];
                True(regular != null, "regular icon font key");
                True(regular.FamilyTypefaces.Count >= 1, "embedded typefaces");
                FontFamily filled = (FontFamily)Application.Current.Resources["FluentSystemIconsFilled"];
                True(!ReferenceEquals(regular, filled), "filled font is a different family");
            });

            Check("开关按钮：Secondary 选中等同 Primary", delegate
            {
                FluentToggleButton toggle = Host(new FluentToggleButton { Content = "开关" });
                Color normal = ColorOf(toggle.Background);
                AreEqual(ApplicationThemeManager.Palette.ControlFillDefault, normal);
                toggle.IsChecked = true;
                AreEqual(ApplicationThemeManager.Palette.AccentFillDefault, ColorOf(toggle.Background));
                toggle.IsChecked = false;
                AreEqual(normal, ColorOf(toggle.Background));
            });

            Check("度量：圆角与控件高度令牌存在", delegate
            {
                True(Application.Current.Resources.Contains("ControlCornerRadius"), "ControlCornerRadius");
                AreEqual(32.0, (double)Application.Current.Resources["ControlHeight"]);
                AreEqual(new CornerRadius(4), (CornerRadius)new FluentButton().GetValue(FluentButton.CornerRadiusProperty));
            });

            Check("符号枚举：Regular 与 Filled 名称互转", delegate
            {
                AreEqual(SymbolFilled.Home24, SymbolRegular.Home24.Swap());
                AreEqual(SymbolRegular.Home24, SymbolFilled.Home24.Swap());
                SymbolRegular parsed;
                True(SymbolExtensions.TryParse("Home24", out parsed), "TryParse");
                AreEqual(SymbolRegular.Home24, parsed);
                True(char.IsLetterOrDigit(SymbolRegular.Home24.GetGlyph()) || SymbolRegular.Home24.GetGlyph() > 0xF000, "glyph char");
            });

            Check("跟随系统：解析为 Light 或 Dark 且与背景色一致", delegate
            {
                ApplicationThemeManager.ApplySystemTheme();
                ApplicationTheme effective = ApplicationThemeManager.EffectiveTheme;
                True(effective == ApplicationTheme.Light || effective == ApplicationTheme.Dark, "resolved");
                AreEqual(effective == ApplicationTheme.Dark, BackgroundIsDark());
                ApplicationThemeManager.Apply(ApplicationTheme.Light);
            });

            Check("标题栏按钮：默认样式来自 Generic.xaml", delegate
            {
                FluentCaptionButton minimize = Host(new FluentCaptionButton { Action = CaptionAction.Minimize });
                True(minimize.Template != null, "caption template");
                AreEqual("\uE921", minimize.IconGlyph);
                AreEqual("\uE8BB", Host(new FluentCaptionButton { Action = CaptionAction.Close }).IconGlyph);
                AreEqual("\uE923", Host(new FluentCaptionButton { Action = CaptionAction.Restore }).IconGlyph);
                AreEqual("\uE897", Host(new FluentCaptionButton { Action = CaptionAction.Help }).IconGlyph);
            });

            Check("标题栏：模板部件齐全且按钮按 ResizeMode 收缩", delegate
            {
                var bar = new FluentTitleBar();
                HostWindow(bar);
                True(bar.Template.FindName("TitleText", bar) is TextBlock, "TitleText");
                Panel captionHost = (Panel)bar.Template.FindName("PART_CaptionButtons", bar);
                AreEqual(3, captionHost.Children.Count);

                var helpBar = new FluentTitleBar { ShowHelpButton = true };
                HostWindow(helpBar);
                AreEqual(4, ((Panel)helpBar.Template.FindName("PART_CaptionButtons", helpBar)).Children.Count);

                var fixedBar = new FluentTitleBar();
                HostWindow(fixedBar, ResizeMode.NoResize);
                Panel fixedHost = (Panel)fixedBar.Template.FindName("PART_CaptionButtons", fixedBar);
                AreEqual(1, fixedHost.Children.Count);
                AreEqual(CaptionAction.Close, ((FluentCaptionButton)fixedHost.Children[0]).Action);
            });

            Check("标题栏：标题为空时回落窗口标题，图标为空时折叠", delegate
            {
                var bar = new FluentTitleBar();
                HostWindow(bar, ResizeMode.CanResize, "自检窗口");
                AreEqual("自检窗口", bar.Title);
                ContentPresenter icon = (ContentPresenter)bar.Template.FindName("IconPresenter", bar);
                True(icon.Visibility == Visibility.Collapsed, "icon collapsed when empty");

                var explicitBar = new FluentTitleBar { Title = "覆盖" };
                HostWindow(explicitBar, ResizeMode.CanResize, "自检窗口");
                AreEqual("覆盖", explicitBar.Title);
            });

            Check("FluentWindow：默认高度取标题栏常量", delegate
            {
                var window = new FluentWindow();
                _roots.Add(window);
                AreEqual(FluentTitleBar.DefaultHeight, window.TitleBarHeight);
                AreEqual(ApplicationThemeManager.Palette.ApplicationBackground, ColorOf(window.Background));
            });

            Check("FluentWindow：句柄建立后应用 DWM 效果并跟随主题", delegate
            {
                var window = new FluentWindow { Content = new FluentTitleBar() };
                _roots.Add(window);
                new WindowInteropHelper(window).EnsureHandle();
                True(window.IsBackdropApplied, "backdrop requested");
                if (window.IsBackdropApplied)
                {
                    // 没延伸标题栏时玻璃帧铺不到客户区，Mica 看不见，只能退回纯色背景
                    AreEqual(ApplicationThemeManager.Palette.ApplicationBackground, ColorOf(window.Background));
                }

                window.UseDarkTitleBar = null;
                ApplicationThemeManager.Apply(ApplicationTheme.Dark);
                AreEqual(ApplicationTheme.Dark, ApplicationThemeManager.EffectiveTheme);
                ApplicationThemeManager.Apply(ApplicationTheme.Light);
            });

            Check("FluentWindow：延伸标题栏后玻璃帧铺满客户区", delegate
            {
                var window = new FluentWindow
                {
                    Content = new FluentTitleBar(),
                    ExtendsContentIntoTitleBar = true
                };
                _roots.Add(window);
                new WindowInteropHelper(window).EnsureHandle();

                System.Windows.Shell.WindowChrome chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(window);
                True(chrome != null, "chrome attached");
                IntPtr handle = new WindowInteropHelper(window).Handle;
                True(!WindowEffects.AreCaptionButtonsVisible(handle), "延伸标题栏时系统三键收掉，不与自定义按钮重叠");
                if (window.IsBackdropApplied)
                {
                    True(chrome.GlassFrameThickness.Left < -0.5, "背景生效时玻璃帧铺满整窗");
                    True(ReferenceEquals(Brushes.Transparent, window.Background), "背景透明才透出 Mica");
                }

                window.WindowBackdrop = WindowBackdropType.None;
                System.Windows.Shell.WindowChrome plain = System.Windows.Shell.WindowChrome.GetWindowChrome(window);
                True(!ReferenceEquals(chrome, plain), "换背景类型时重建 chrome");
                True(plain.GlassFrameThickness.Left > -0.5, "关掉背景后收回玻璃帧");
                AreEqual(ApplicationThemeManager.Palette.ApplicationBackground, ColorOf(window.Background));

                window.TitleBarHeight = 60;
                True(System.Windows.Shell.WindowChrome.GetWindowChrome(window).CaptionHeight == 60, "标题栏高度交给 chrome");
            });

            Check("FluentWindow：不延伸标题栏时保留系统三键", delegate
            {
                var window = new FluentWindow
                {
                    Content = new FluentTitleBar(),
                    ExtendsContentIntoTitleBar = false
                };
                _roots.Add(window);
                new WindowInteropHelper(window).EnsureHandle();

                True(System.Windows.Shell.WindowChrome.GetWindowChrome(window) == null, "不延伸时不挂 chrome");
                True(WindowEffects.AreCaptionButtonsVisible(new WindowInteropHelper(window).Handle), "三键交给系统");
            });

            Check("FluentWindow：运行中切换延伸标题栏，三键与 chrome 一起交接", delegate
            {
                var window = new FluentWindow
                {
                    Content = new FluentTitleBar(),
                    ExtendsContentIntoTitleBar = true,
                    Width = 360,
                    Height = 200,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    Left = -32000,
                    Top = -32000
                };
                _roots.Add(window);
                window.Show();
                window.UpdateLayout();
                IntPtr handle = new WindowInteropHelper(window).Handle;
                True(!WindowEffects.AreCaptionButtonsVisible(handle), "延伸时系统三键收掉");

                window.ExtendsContentIntoTitleBar = false;
                True(System.Windows.Shell.WindowChrome.GetWindowChrome(window) == null, "切回后摘掉 chrome");
                True(WindowEffects.AreCaptionButtonsVisible(handle), "切回后三键补回来");

                window.ExtendsContentIntoTitleBar = true;
                True(System.Windows.Shell.WindowChrome.GetWindowChrome(window) != null, "再延伸又挂上 chrome");
                True(!WindowEffects.AreCaptionButtonsVisible(handle), "再延伸又收掉三键");
            });

            Check("标题栏：收掉 WS_SYSMENU 后自定义按钮仍能控制窗口", delegate
            {
                bool closed = false;
                var window = new FluentWindow
                {
                    Content = new FluentTitleBar { ShowHelpButton = false },
                    ExtendsContentIntoTitleBar = true,
                    Width = 360,
                    Height = 200,
                    ShowActivated = false,
                    // 工具窗口（ShowInTaskbar=false 会加 WS_EX_TOOLWINDOW）本身就不允许最小化，
                    // 这里要测的是摘掉 WS_SYSMENU 之后还能不能最小化，所以必须留在任务栏里
                    ShowInTaskbar = true,
                    Left = -32000,
                    Top = -32000
                };
                window.Closed += delegate { closed = true; };
                _roots.Add(window);
                window.Show();
                window.UpdateLayout();

                Panel host = (Panel)NamedElement(window, "PART_CaptionButtons");
                True(host != null, "按钮容器存在");
                AreEqual(3, host.Children.Count);
                AreEqual(CaptionAction.Minimize, ((FluentCaptionButton)host.Children[0]).Action);

                InvokeCaption((FluentCaptionButton)host.Children[0]);
                // WindowState 是系统回报 WM_SIZE 之后才落账的，不泵一下只能读到旧值
                PumpDispatcher(200);
                AreEqual(WindowState.Minimized, window.WindowState);

                window.WindowState = WindowState.Normal;
                PumpDispatcher(200);
                InvokeCaption((FluentCaptionButton)host.Children[2]);
                PumpDispatcher(200);
                True(closed, "关闭键仍能关窗口");
            });

            Check("卡片：默认样式、圆角与内边距令牌", delegate
            {
                FluentCard card = Host(new FluentCard { Content = "内容" });
                True(card.Template != null, "card template");
                AreEqual(new CornerRadius(FluentMetrics.CardCornerRadius), card.CornerRadius);
                AreEqual(new Thickness(FluentMetrics.PageMargin), card.Padding);
                AreEqual(ApplicationThemeManager.Palette.CardBackgroundFillDefault, ColorOf(card.Background));
            });

            Check("卡片：可点击卡片拿到按钮语义，色条卡片默认透明表示跟随强调色", delegate
            {
                FluentCardAction action = Host(new FluentCardAction { Content = "点我" });
                True(action.Template != null, "card action template");
                True(action.FocusVisualStyle != null, "focus visual");
                AreEqual(ApplicationThemeManager.Palette.CardBackgroundFillDefault, ColorOf(action.Background));

                FluentCardColor colorCard = Host(new FluentCardColor { Content = "状态" });
                True(colorCard is FluentCard, "色条卡片仍是卡片");
                AreEqual(Colors.Transparent, colorCard.AccentColor);
            });

            Check("容器：纯展示控件不聚焦也不占 Tab 位，可点击卡片仍保留按钮焦点", delegate
            {
                // 蓝本这些类型是 Panel / Label：不参与焦点。WPF 的 Control 默认 Focusable=true +
                // IsTabStop=true + 框架虚线焦点框，照搬会让面板变成 Tab 停靠点、被聚焦时套一圈描边。
                Control[] containers = new Control[]
                {
                    new FluentCard(), new FluentCardColor(), new FluentClientAreaBorder(),
                    new FluentStatusStrip(), new FluentStatusBar(), new FluentEmptyState(),
                    new FluentInfoBadge(), new FluentTimeline(), new FluentTimelineItem(),
                    new FluentProgressBar(), new FluentProgressRing(), new FluentStepBar(),
                    new FluentTransitioningContentControl(), new FluentArc(), new FluentInfoBar(),
                };
                foreach (Control container in containers)
                {
                    string name = container.GetType().Name;
                    True(!container.Focusable, name + " 不该可聚焦");
                    True(!container.IsTabStop, name + " 不该占 Tab 位");
                    True(!container.Focus(), name + " 程序聚焦应失败");
                }

                // Tab 序里真的跳得过容器：从按钮起 Tab，应直接落到下一个按钮，而不是停在卡片上
                var head = new FluentButton { Content = "起点" };
                var tail = new FluentButton { Content = "终点" };
                var strip = new StackPanel();
                strip.Children.Add(head);
                strip.Children.Add(new FluentCard { Content = "面板" });
                strip.Children.Add(tail);
                HostShown(strip);
                head.Focus();
                True(head.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)), "Tab 应能移动");
                True(ReferenceEquals(Keyboard.FocusedElement, tail),
                    "Tab 应跳过卡片，实际停在 " + (Keyboard.FocusedElement == null ? "null" : Keyboard.FocusedElement.GetType().Name));

                FluentCardAction actionCard = Host(new FluentCardAction { Content = "点我" });
                True(actionCard.Focusable && actionCard.IsTabStop, "可点击卡片仍可聚焦");
                True(actionCard.FocusVisualStyle != null, "可点击卡片仍画库内焦点框");
            });

            Check("折叠面板：默认折叠且状态变更会广播", delegate
            {
                int raised = 0;
                var expander = new FluentExpander { Header = "高级设置", Content = new FluentLabel { Text = "细节" } };
                expander.ExpandedChanged += delegate { raised++; };
                HostWindow(expander);
                True(expander.Template != null, "expander template");
                True(!expander.IsExpanded, "collapsed by default");
                AreEqual(0, raised);
                expander.IsExpanded = true;
                AreEqual(1, raised);

                ToggleButton header = (ToggleButton)expander.Template.FindName("HeaderSite", expander);
                True(header.IsChecked == true, "header toggle synced");
                AreEqual("高级设置", header.Content);

                var symbol = new FluentExpander { Header = "外观", HeaderIcon = SymbolRegular.Settings24 };
                Host(symbol);
                AreEqual(SymbolRegular.Settings24, ((SymbolIcon)symbol.HeaderIcon).Symbol);

                // 表头图标在嵌套的 ToggleButton 模板里，属于另一层名字作用域，要先进表头再找
                True(symbol.Template != null, "symbol expander template");
                ToggleButton symbolHeader = (ToggleButton)symbol.Template.FindName("HeaderSite", symbol);
                True(symbolHeader != null, "HeaderSite in symbol expander");
                symbolHeader.ApplyTemplate();
                True(symbolHeader.Template != null, "header toggle template");
                // 内联嵌套模板里的 x:Name 不进任何可查的名字作用域，只能沿视觉树找实例
                ContentPresenter iconHost = (ContentPresenter)FindByType(symbolHeader, typeof(ContentPresenter),
                    delegate(DependencyObject candidate) { return ((ContentPresenter)candidate).Content is SymbolIcon; });
                True(iconHost != null, "表头图标已实例化");
                True(iconHost.Visibility == Visibility.Visible, "表头图标可见");
            });

            Check("标签：默认次级文字色，禁用与开关分别取对应令牌", delegate
            {
                FluentLabel label = Host(new FluentLabel { Text = "说明" });
                AreEqual(ApplicationThemeManager.Palette.TextFillSecondary, ColorOf(label.Foreground));
                label.UseSecondaryColor = false;
                AreEqual(ApplicationThemeManager.Palette.TextFillPrimary, ColorOf(label.Foreground));
                label.IsEnabled = false;
                AreEqual(ApplicationThemeManager.Palette.TextFillDisabled, ColorOf(label.Foreground));

                var explicitLabel = new FluentLabel { Text = "标题", Foreground = Brushes.Magenta };
                Host(explicitLabel);
                explicitLabel.UseSecondaryColor = true;
                True(ReferenceEquals(Brushes.Magenta, explicitLabel.Foreground), "显式赋值优先");
            });

            Check("分隔线：默认水平，方向切换影响度量", delegate
            {
                FluentSeparator separator = Host(new FluentSeparator());
                True(separator.Template != null, "separator template");
                AreEqual(Orientation.Horizontal, separator.Orientation);
                AreEqual(1.0, separator.Height);
                separator.Orientation = Orientation.Vertical;
                AreEqual(1.0, separator.Width);
            });

            Check("超链按钮：走 Link 系列的强调色文字", delegate
            {
                FluentHyperlinkButton link = Host(new FluentHyperlinkButton { Content = "打开文档" });
                AreEqual(ControlAppearance.Transparent, link.Appearance);
                AreEqual(ApplicationThemeManager.Palette.AccentTextFillPrimary, ColorOf(link.Foreground));
                link.IsEnabled = false;
                AreEqual(ApplicationThemeManager.Palette.AccentTextFillDisabled, ColorOf(link.Foreground));
            });

            Check("悬停态：文字色键存在，不会因为缺键解析成空画刷", delegate
            {
                // 断言依赖 AppearanceBehavior 拼出的 …ButtonForegroundHoverBrush 已在调色板里落地
                FluentButton button = Host(new FluentButton { Content = "确定" });
                foreach (string appearance in new string[] { "Secondary", "Primary", "Info", "Success", "Caution", "Danger", "Transparent", "Dark", "Light", "Link" })
                {
                    string hoverForeground = appearance + "ButtonForegroundHoverBrush";
                    True(Application.Current.Resources.Contains(hoverForeground), hoverForeground);
                    True(Application.Current.Resources.Contains(appearance + "ButtonBackgroundHoverBrush"), appearance + "ButtonBackgroundHoverBrush");
                }

                AreEqual(ApplicationThemeManager.Palette.AccentTextFillPrimary,
                    ((SolidColorBrush)Application.Current.Resources["LinkButtonForegroundHoverBrush"]).Color);
            });

            Check("开关：轨道尺寸与状态文字随勾选切换", delegate
            {
                FluentToggleSwitch toggle = Host(new FluentToggleSwitch());
                True(toggle.Template != null, "switch template");
                Border track = (Border)toggle.Template.FindName("Track", toggle);
                AreEqual(FluentToggleSwitch.TrackWidth, track.Width);
                AreEqual(FluentToggleSwitch.TrackHeight, track.Height);
                AreEqual(UiText.Get("Off"), (string)((TextBlock)toggle.Template.FindName("OffText", toggle)).Text, "未勾选显默认关词");
                True(((TextBlock)toggle.Template.FindName("OnText", toggle)).Visibility == Visibility.Collapsed, "off text visible");
                AreEqual(ApplicationThemeManager.Palette.ControlAltFillSecondary, ColorOf(track.Background), "未勾选时轨道用次级替代填充");

                toggle.IsChecked = true;
                True(((TextBlock)toggle.Template.FindName("OnText", toggle)).Visibility == Visibility.Visible, "on text visible");
                AreEqual(UiText.Get("On"), (string)((TextBlock)toggle.Template.FindName("OnText", toggle)).Text, "勾选后显默认开词");
                AreEqual(ApplicationThemeManager.Palette.AccentFillDefault, ColorOf(track.Background));
                Ellipse knob = (Ellipse)toggle.Template.FindName("Knob", toggle);
                AreEqual(ApplicationThemeManager.Palette.TextOnAccentPrimary, ColorOf(knob.Fill), "勾选后旋钮换成反白文字色");

                var bare = Host(new FluentToggleSwitch { OnContent = string.Empty, OffContent = string.Empty });
                True(((TextBlock)bare.Template.FindName("OffText", bare)).Visibility == Visibility.Collapsed, "空状态文字不占位");
            });

            Check("复选框：三态分别呈现对勾与横杠", delegate
            {
                FluentCheckBox checkBox = Host(new FluentCheckBox { Content = "启用" });
                True(checkBox.Template != null, "checkbox template");
                TextBlock glyph = (TextBlock)checkBox.Template.FindName("CheckGlyph", checkBox);
                Border dash = (Border)checkBox.Template.FindName("IndeterminateDash", checkBox);
                True(glyph.Visibility == Visibility.Collapsed && dash.Visibility == Visibility.Collapsed, "unchecked");

                checkBox.IsChecked = true;
                True(glyph.Visibility == Visibility.Visible, "checked shows check mark");
                AreEqual(ApplicationThemeManager.Palette.AccentFillDefault, ColorOf(((Border)checkBox.Template.FindName("Box", checkBox)).Background));

                checkBox.IsThreeState = true;
                checkBox.IsChecked = null;
                True(checkBox.IsThreeState, "三态开关");
                True(dash.Visibility == Visibility.Visible && glyph.Visibility == Visibility.Collapsed, "indeterminate shows dash");
            });

            Check("单选按钮：选中显圆点，同组互斥", delegate
            {
                var panel = new StackPanel();
                var first = new FluentRadioButton { Content = "甲" };
                var second = new FluentRadioButton { Content = "乙" };
                panel.Children.Add(first);
                panel.Children.Add(second);
                HostWindow(panel);
                first.ApplyTemplate();
                second.ApplyTemplate();

                first.IsChecked = true;
                True(first.IsChecked == true && second.IsChecked == false, "same-parent exclusivity");
                Ellipse dot = (Ellipse)first.Template.FindName("Dot", first);
                True(dot.Visibility == Visibility.Visible, "dot visible");
            });

            Check("图标转换器：XAML 字符串写图标名即可得到符号图标", delegate
            {
                var converter = new IconElementTypeConverter();
                SymbolIcon symbol = (SymbolIcon)converter.ConvertFrom(null, System.Globalization.CultureInfo.InvariantCulture, "Play20");
                AreEqual(SymbolRegular.Play20, symbol.Symbol);
                True(!symbol.Filled, "默认线性字重");
                True(converter.ConvertFrom(null, System.Globalization.CultureInfo.InvariantCulture, "   ") == null, "空白视为无图标");
                True(converter.ConvertFrom(null, System.Globalization.CultureInfo.InvariantCulture, ((char)0xE72E).ToString()) is FontIcon, "单字符按字形处理");

                bool threw = false;
                try
                {
                    converter.ConvertFrom(null, System.Globalization.CultureInfo.InvariantCulture, "NoSuchIcon20");
                }
                catch (NotSupportedException)
                {
                    threw = true;
                }

                True(threw, "无法识别的图标名要报错，不能静默显示方框");
            });

            Check("接入面：XmlnsDefinition 命名空间可被 XamlReader 解析", delegate
            {
                const string xaml =
                    "<ui:FluentButton xmlns:ui=\"http://schemas.wpfui-common/2026/xaml\"" +
                    " Content=\"确定\" Icon=\"Home24\" Appearance=\"Primary\" />";
                FluentButton button = (FluentButton)System.Windows.Markup.XamlReader.Parse(xaml);
                AreEqual(ControlAppearance.Primary, button.Appearance);
                True(button.Icon is SymbolIcon, "Icon 特性走类型转换器");
                AreEqual(SymbolRegular.Home24, ((SymbolIcon)button.Icon).Symbol);
            });

            Check("图标字体：内嵌 Fluent System Icons 可加载且被符号图标使用", delegate
            {
                // 组件字体 Uri 写法不对时 WPF 不报错，只是静默回退到默认字体，
                // 于是图标全变方框；FamilyNames 来自真正加载的字体文件，用它判定最靠得住。
                True(HasFamilyName(FluentTypography.RegularIcon, "FluentSystemIcons-Regular"),
                    "常规内嵌字体真的被加载，实际族名=" + FamilyNameText(FluentTypography.RegularIcon));
                True(HasFamilyName(FluentTypography.FilledIcon, "FluentSystemIcons-Filled"),
                    "填充内嵌字体真的被加载，实际族名=" + FamilyNameText(FluentTypography.FilledIcon));

                SymbolIcon icon = Host(new SymbolIcon(SymbolRegular.Play20));
                True(icon.FontFamily != null && icon.FontFamily.Source.Contains("FluentSystemIcons-Regular"),
                    "SymbolIcon 字体族来自主题字典，实际=" + (icon.FontFamily == null ? "null" : icon.FontFamily.Source));
                AreEqual(((char)SymbolRegular.Play20).ToString(), icon.Glyph);
            });

            Check("文本框：占位文字随内容显隐，图标与圆角生效", delegate
            {
                FluentTextBox box = Host(new FluentTextBox
                {
                    PlaceholderText = "搜索...",
                    Icon = SymbolRegular.Search24,
                    CornerRadius = new CornerRadius(6)
                });
                True(box.Template != null, "textbox template");
                True(box.Template.FindName("PART_ContentHost", box) is ScrollViewer, "PART_ContentHost");

                TextBlock placeholder = (TextBlock)box.Template.FindName("Placeholder", box);
                True(placeholder.Visibility == Visibility.Visible, "空文本显示占位");
                box.Text = "关键字";
                True(placeholder.Visibility == Visibility.Collapsed, "有文本隐藏占位");

                ContentPresenter iconHost = (ContentPresenter)box.Template.FindName("IconPresenter", box);
                True(iconHost is ContentPresenter, "IconPresenter");
                True(iconHost.Visibility == Visibility.Visible, "有图标时图标位展开");
            });

            Check("文本框：光标起点与占位文字对齐，Padding 只算一次", delegate
            {
                var box = new FluentTextBox
                {
                    Width = 200,
                    VerticalAlignment = VerticalAlignment.Top,
                    PlaceholderText = "搜索...",
                    Icon = SymbolRegular.Search24
                };
                // ScrollContentPresenter 是 ScrollViewer 的模板内部件，只有真正走过一次显示布局才拿得到
                HostShown(box);

                // WPF 会把 TextBox.Padding 再应用一次到内容宿主内部的 ScrollContentPresenter 上，
                // 外壳若同时给 PART_ContentHost 叠一份 Margin，文字与光标就会比占位文字右移一个 Padding。
                ScrollViewer host = (ScrollViewer)box.Template.FindName("PART_ContentHost", box);
                ScrollContentPresenter presenter = (ScrollContentPresenter)FindByType(host, typeof(ScrollContentPresenter), delegate { return true; });
                True(presenter != null, "内容宿主里的 ScrollContentPresenter");

                TextBlock placeholder = (TextBlock)box.Template.FindName("Placeholder", box);
                double presenterX = Math.Round(presenter.TransformToVisual(box).Transform(new Point(0, 0)).X, 1);
                double placeholderX = Math.Round(placeholder.TransformToVisual(box).Transform(new Point(0, 0)).X, 1);
                AreEqual(placeholderX, presenterX);

                double presenterY = Math.Round(presenter.TransformToVisual(box).Transform(new Point(0, 0)).Y, 1);
                double placeholderY = Math.Round(placeholder.TransformToVisual(box).Transform(new Point(0, 0)).Y, 1);
                AreEqual(placeholderY, presenterY);

                // 高度不能再被双份 Padding 顶高：32 是 ControlHeight 令牌
                AreEqual(32d, Math.Round(box.ActualHeight));
            });

            Check("密码框：明文与内嵌原生框双向同步", delegate
            {
                int raised = 0;
                var box = new FluentPasswordBox { PlaceholderText = "请输入密码", MaxLength = 8 };
                box.PasswordChanged += delegate { raised++; };
                HostWindow(box);

                PasswordBox inner = (PasswordBox)box.Template.FindName(FluentPasswordBox.PartPasswordBox, box);
                True(inner != null, "PART_PasswordBox");
                AreEqual(8, inner.MaxLength);
                True(!box.HasPassword, "初始无密码");
                TextBlock placeholder = (TextBlock)box.Template.FindName("Placeholder", box);
                True(placeholder.Visibility == Visibility.Visible, "空密码显示占位");

                // 用户在内部框里敲字
                inner.Password = "abc";
                AreEqual("abc", box.Password);
                True(box.HasPassword, "键入后有密码");
                True(placeholder.Visibility == Visibility.Collapsed, "键入后隐藏占位");
                True(raised >= 1, "键入触发 PasswordChanged");

                // 代码/绑定反向写入
                int before = raised;
                box.Password = "xyz";
                AreEqual("xyz", inner.Password);
                True(raised > before, "赋值同样触发 PasswordChanged");

                box.Clear();
                AreEqual(string.Empty, inner.Password);
                True(!box.HasPassword, "清空后回到占位态");
                True(!box.IsTabStop, "外壳不作 Tab 停靠点");
            });

            Check("密码框：眼睛按钮切换明文，内容不丢", delegate
            {
                var box = new FluentPasswordBox { Password = "abc" };
                HostWindow(box);
                box.UpdateLayout();

                TextBox reveal = (TextBox)box.Template.FindName(FluentPasswordBox.PartRevealBox, box);
                ToggleButton revealButton = (ToggleButton)box.Template.FindName(FluentPasswordBox.PartRevealButton, box);
                True(reveal != null, "PART_RevealBox");
                True(revealButton != null, "PART_RevealButton");
                True(revealButton.IsChecked == false, "默认掩码");
                True(reveal.Visibility == Visibility.Collapsed, "掩码态明文框收起");

                box.IsPasswordRevealed = true;
                box.UpdateLayout();
                True(revealButton.IsChecked == true, "按钮状态跟随切换");
                True(reveal.Visibility == Visibility.Visible, "明文态明文框展开");
                AreEqual("abc", reveal.Text);

                // 明文框直接改文字，要能写回 Password
                reveal.Text = "xyz";
                AreEqual("xyz", box.Password);

                box.IsPasswordRevealed = false;
                PasswordBox inner = (PasswordBox)box.Template.FindName(FluentPasswordBox.PartPasswordBox, box);
                AreEqual("xyz", inner.Password);

                box.ShowRevealButton = false;
                AreEqual(Visibility.Collapsed, revealButton.Visibility);
            });

            Check("数字框：钳位、提交与步进", delegate
            {
                int raised = 0;
                var box = new FluentNumberBox { Minimum = 0, Maximum = 10, SmallChange = 2 };
                box.ValueChanged += delegate { raised++; };
                HostShown(box);

                box.Value = 50;
                AreEqual(10.0, box.Value);
                AreEqual((10.0).ToString(System.Globalization.CultureInfo.CurrentCulture), box.Text);

                box.Text = "-3";
                box.CommitText();
                AreEqual(0.0, box.Value);

                box.Text = "乱码";
                box.CommitText();
                AreEqual(0.0, box.Value);
                AreEqual((0.0).ToString(System.Globalization.CultureInfo.CurrentCulture), box.Text, "解析失败还原显示");

                RepeatButton up = (RepeatButton)box.Template.FindName("PART_SpinUp", box);
                RepeatButton down = (RepeatButton)box.Template.FindName("PART_SpinDown", box);
                True(up != null && down != null, "spin buttons");
                up.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                AreEqual(2.0, box.Value);
                down.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                AreEqual(0.0, box.Value);
                True(raised >= 4, "每次值变都广播");

                RaiseKey(box, Key.Up);
                AreEqual(2.0, box.Value, "向上键步进");
                RaiseKey(box, Key.Down);
                RaiseKey(box, Key.Down);
                AreEqual(0.0, box.Value, "向下键步进");
                RaiseKey(box, Key.PageUp);
                AreEqual(10.0, box.Value, "PageUp 走大步进");

                double keep = box.Value;
                box.Value = double.NaN;
                AreEqual(keep, box.Value);
            });

            Check("下拉框：容器换成 Fluent 项且占位可用", delegate
            {
                var combo = new FluentComboBox { PlaceholderText = "选一个" };
                combo.Items.Add("甲");
                combo.Items.Add(new FluentComboBoxItem { Content = "乙" });
                HostShown(combo);
                combo.UpdateLayout();

                True(combo.Template.FindName("PART_EditableTextBox", combo) is TextBox, "可编辑部件存在");
                TextBlock placeholder = (TextBlock)combo.Template.FindName("Placeholder", combo);
                True(placeholder.Visibility == Visibility.Visible, "未选中时显示占位");

                // 浮层最小宽度绑在控件本体上；路径写错时绑定停在 PathError，宽度退回 0，下拉就比输入框窄
                Border surface = (Border)combo.Template.FindName("DropDownSurface", combo);
                True(surface != null, "浮层面板存在");
                True(combo.ActualWidth > 0, "真实排版后控件有宽度");
                AreEqual(combo.ActualWidth, surface.MinWidth);

                combo.Width = 260;
                combo.UpdateLayout();
                True(Math.Abs(surface.MinWidth - combo.ActualWidth) < 0.01 && Math.Abs(combo.ActualWidth - 260) < 0.01, "改宽后浮层跟着走");

                var probe = new ComboBoxContainerProbe();
                True(probe.BuildsFluentItem(), "容器是 FluentComboBoxItem");
                True(probe.OwnsItem(new FluentComboBoxItem()), "自备项不再包一层");
                True(!probe.OwnsItem("甲"), "普通数据需要包容器");
            });

            Check("下拉框：数据源绑定 + DisplayMemberPath 时选择框显示成员文字", delegate
            {
                // DisplayMemberPath 的包装模板挂在 SelectionBoxItemTemplateSelector 上，
                // 模板没绑它就退回 item.ToString()。
                var combo = new FluentComboBox { Width = 180 };
                combo.DisplayMemberPath = "Name";
                combo.SelectedValuePath = "Code";
                combo.ItemsSource = new List<ComboCity>
                {
                    new ComboCity { Name = "北京", Code = "BJ" },
                    new ComboCity { Name = "上海", Code = "SH" }
                };
                combo.SelectedIndex = 0;
                HostShown(combo);
                combo.UpdateLayout();

                ContentPresenter site = (ContentPresenter)combo.Template.FindName("ContentSite", combo);
                True(site != null, "选择框部件存在");
                AreEqual("BJ", combo.SelectedValue, "SelectedValuePath 取到了 Code");
                True(site.ContentTemplateSelector != null, "DisplayMemberPath 走选择框模板选择器");

                TextBlock shown = FindByType(site, typeof(TextBlock), delegate(DependencyObject o) { return true; }) as TextBlock;
                True(shown != null, "选择框里有文本节点");
                AreEqual("北京", shown.Text, "选择框按 DisplayMemberPath 显示成员");
            });

            Check("浮层可聚焦：条目在按下时选中，浮层不可聚焦就永远点不动", delegate
            {
                // 不可聚焦的 Popup 是「非激活窗口」，第一次 WM_LBUTTONDOWN 被拿去激活窗口，
                // 按钮靠 MouseUp 还能响应，ListBoxItem 的选中发生在 MouseDown，于是整片列表点不动。
                var combo = new FluentComboBox { Width = 180 };
                combo.ItemsSource = new List<string> { "甲", "乙" };
                HostShown(combo);
                combo.UpdateLayout();
                Popup comboPopup = (Popup)combo.Template.FindName("PART_Popup", combo);
                True(comboPopup != null && comboPopup.Focusable, "下拉框浮层可聚焦");

                var check = new FluentCheckComboBox { Width = 180 };
                check.ItemsSource = new List<string> { "甲", "乙" };
                HostShown(check);
                check.UpdateLayout();
                Popup checkPopup = (Popup)check.Template.FindName("PART_Popup", check);
                True(checkPopup != null && checkPopup.Focusable, "多选下拉浮层可聚焦");

                var suggest = new FluentAutoSuggestBox { Width = 180 };
                HostShown(suggest);
                suggest.UpdateLayout();
                Popup suggestPopup = (Popup)PrivateField(suggest, "_popup");
                True(suggestPopup != null && suggestPopup.Focusable, "建议框浮层可聚焦");

                var time = new FluentTimePicker { Width = 160 };
                HostShown(time);
                time.UpdateLayout();
                RaiseKey(time, Key.Space);
                True(PickerPopup(time).Focusable, "时间选择浮层可聚焦");

                var date = new FluentDatePicker { Width = 240 };
                HostShown(date);
                date.UpdateLayout();
                RaiseKey(date, Key.Space);
                True(PickerPopup(date).Focusable, "日期选择浮层可聚焦");

                var calendar = new FluentCalendarDatePicker { Width = 200 };
                HostShown(calendar);
                calendar.UpdateLayout();
                RaiseKey(calendar, Key.Space);
                True(PickerPopup(calendar).Focusable, "月历浮层可聚焦");
            });

            Check("多选下拉：状态没变不发声、旁改数据源后重读只剪过期项", delegate
            {
                var source = new List<string> { "甲", "乙", "丙" };
                var combo = new FluentCheckComboBox { Width = 200 };
                combo.ItemsSource = source;
                HostShown(combo);
                combo.UpdateLayout();

                int changed = 0;
                combo.CheckedItemsChanged += delegate { changed++; };

                combo.SelectAll();
                AreEqual(3, combo.CheckedItems.Count, "全选进勾选集合");
                AreEqual(1, changed, "确有变化才发声");
                combo.SelectAll();
                AreEqual(1, changed, "已是目标状态不重复广播（宿主多半在事件里重画整页）");

                combo.ClearSelection();
                AreEqual(0, combo.CheckedItems.Count, "清空勾选");
                AreEqual(2, changed, "清空算一次变化");
                combo.ClearSelection();
                AreEqual(2, changed, "空集合再清一次不发声");

                combo.SetItemChecked(0, true);
                combo.SetItemChecked(2, true);
                combo.SetItemChecked(0, true);
                AreEqual(4, changed, "重复勾同一项不再发声");

                source.RemoveAt(2);
                combo.RefreshItems();
                AreEqual(1, combo.CheckedItems.Count, "重读只剪掉已不在列表的勾选");
                AreEqual("甲", combo.CheckedItems[0], "仍在列表里的勾选留着");
                AreEqual(5, changed, "剪掉过期勾选广播一次");

                combo.RefreshItems();
                AreEqual(5, changed, "没有剔除项时重读不额外发声");
            });

            Check("候选列表接管按下：条目不可聚焦时 WPF 只吞事件不选中", delegate
            {
                // FluentSuggestionItemStyle 刻意让条目不可聚焦（浮层不该抢走宿主控件的键盘焦点），
                // 但 ListBoxItem 在 IsSelectable=false 时把按下标成已处理却不写选中项，
                // 日期/时间选择器就表现为「悬停有高亮、点了没反应」。CreateOptionList 补的
                // PreviewMouseDown 处理器就是为这件事存在，这里沿同一条隧道事件验一次。
                var date = new FluentDatePicker { Width = 240 };
                HostShown(date);
                date.UpdateLayout();
                RaiseKey(date, Key.Space);
                Popup popup = PickerPopup(date);
                True(popup != null && popup.IsOpen, "日期浮层已打开");

                ListBox list = (ListBox)FindByType(popup.Child, typeof(ListBox), delegate { return true; });
                True(list != null, "浮层里有候选列表");
                list.UpdateLayout();
                ListBoxItem item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(4);
                True(item != null, "生成出条目容器");
                AreEqual(false, item.Focusable, "条目按样式不可聚焦");

                var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseDownEvent,
                    Source = item
                };
                list.RaiseEvent(down);
                AreEqual(4, list.SelectedIndex, "按下把选中写进了列表");
                AreEqual(5, date.SelectedDate.Day, "日期跟着改成按下那天");
                AreEqual(false, date.IsDropDownOpen, "选完自动收起");
            });

            Check("翻页时钟：翻动起停收敛，停定后与无动画帧像素一致", delegate
            {
                var anim = NewFlipClock();
                var still = NewFlipClock();
                still.FlipDuration = 0;
                HostShown(anim);
                HostShown(still);
                anim.UpdateLayout();
                still.UpdateLayout();
                PumpLoaded();

                anim.Time = new DateTime(2026, 12, 10, 14, 31, 3);
                still.Time = new DateTime(2026, 12, 10, 14, 31, 3);
                PumpLoaded();

                anim.Time = new DateTime(2026, 12, 10, 14, 31, 4);
                still.Time = new DateTime(2026, 12, 10, 14, 31, 4);
                True(anim.IsFlipping, "数位变了就起翻动");
                int strideA;
                int strideB;
                byte[] mid = RenderPixels(anim, out strideA);
                byte[] baseFrame = RenderPixels(still, out strideB);
                AreEqual(mid.Length, baseFrame.Length, "两个实例尺寸一致");

                double[] progress = (double[])PrivateField(anim, "_progress");
                int folding = 0;
                for (int i = 0; i < FluentFlipClock.MaximumDigits; i++)
                {
                    if (progress[i] < 1d)
                    {
                        folding++;
                    }
                }

                True(folding > 0, "未收敛前确实处于折页中间态");

                var deadline = DateTime.UtcNow.AddSeconds(3);
                while (anim.IsFlipping && DateTime.UtcNow < deadline)
                {
                    Dispatcher.CurrentDispatcher.Invoke(delegate { }, DispatcherPriority.Background);
                }

                True(!anim.IsFlipping, "超过时长后定时器自己停，不会留半张页片");
                for (int i = 0; i < FluentFlipClock.MaximumDigits; i++)
                {
                    True(progress[i] >= 1d, "第 " + i + " 位进度归一");
                }

                PumpLoaded();
                byte[] settled = RenderPixels(anim, out strideA);
                int diff = 0;
                for (int i = 0; i < settled.Length; i++)
                {
                    if (Math.Abs(settled[i] - baseFrame[i]) > 2)
                    {
                        diff++;
                    }
                }

                True(diff < settled.Length / 200, "停定帧与无动画帧基本重合（差异像素 " + diff + "）");

                // 离屏/隐藏会停掉推进折页的定时器，进度必须落定，否则卡片永久留一张没摊平的页片
                anim.Time = new DateTime(2026, 12, 10, 14, 31, 5);
                True(anim.IsFlipping, "再次起翻");
                anim.Visibility = Visibility.Hidden;
                PumpLoaded();
                for (int i = 0; i < FluentFlipClock.MaximumDigits; i++)
                {
                    True(progress[i] >= 1d, "隐藏后第 " + i + " 位也已落定");
                }

                anim.Visibility = Visibility.Visible;
                DumpFlipFrames(anim, still);
            });

            Check("步骤条：序号与对勾画在圆心", delegate
            {
                var bar = new FluentStepBar { StepIndex = 1, Width = 400, Height = 96 };
                bar.Steps.Add("准备环境");
                bar.Steps.Add("拉取数据");
                bar.Steps.Add("生成交付");
                HostShown(bar);
                bar.UpdateLayout();

                int stride;
                byte[] pixels = RenderPixels(bar, out stride);
                double offset = MaxInkOffsetInDiscs(pixels, stride, (int)bar.ActualWidth, (int)bar.ActualHeight);
                True(offset <= 1.0, "盘内墨迹居中，偏差 " + offset.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            });

            Check("步骤条：走过的连线逐段取强调色，未走的仍是分隔线", delegate
            {
                var bar = new FluentStepBar { StepIndex = 1, Width = 400, Height = 96 };
                bar.Steps.Add("准备环境");
                bar.Steps.Add("拉取数据");
                bar.Steps.Add("生成交付");
                HostShown(bar);
                bar.UpdateLayout();

                int stride;
                byte[] pixels = RenderPixels(bar, out stride);
                // 圆心按实测尺寸算，纵向取整行扫描：宿主给的位置不一定从 0 开始
                double first = bar.ActualWidth / (3 * 2.0);
                double gap = (bar.ActualWidth - first * 2) / 2;
                // 只取每段中间三成：宿主把控件摆在什么位置都不影响，也躲开了圆标的抗锯齿边
                int passedCount = CountAccentPixels(pixels, stride, (int)(bar.ActualHeight), (int)(first + gap * 0.35), (int)(first + gap * 0.65));
                int pendingCount = CountAccentPixels(pixels, stride, (int)(bar.ActualHeight), (int)(first + gap * 1.35), (int)(first + gap * 1.65));
                True(passedCount > 20, "已走过的第 0 段是强调色，命中 " + passedCount + " 像素，尺寸 " + bar.ActualWidth + "x" + bar.ActualHeight);
                AreEqual(0, pendingCount);

                bar.StepIndex = 2;
                bar.UpdateLayout();
                pixels = RenderPixels(bar, out stride);
                int alsoPassed = CountAccentPixels(pixels, stride, (int)(bar.ActualHeight), (int)(first + gap * 1.35), (int)(first + gap * 1.65));
                True(alsoPassed > 20, "推进后第 1 段也变强调色，命中 " + alsoPassed + " 像素");
            });

            Check("掩码文本框：逐位校验、字面量占位与格式取值", delegate
            {
                FluentMaskedTextBox box = Host(new FluentMaskedTextBox { Mask = "00/0000", BeepOnError = false });
                True(box.Template != null, "masked template");

                box.Text = "1234";
                AreEqual("12/34__", box.Text);
                AreEqual("12/34", box.MaskedText);
                True(!box.MaskCompleted, "必填位没填满");
                True(!box.MaskFull, "还没填满");

                box.Text = "123456";
                AreEqual("12/3456", box.Text);
                True(box.MaskCompleted && box.MaskFull, "填完");

                int rejected = -1;
                box.MaskInputRejected += delegate(object sender, MaskInputRejectedEventArgs e)
                {
                    rejected = e.Position;
                    AreEqual(MaskRejection.InvalidCharacter, e.RejectionHint);
                };
                box.Text = "a1";
                AreEqual(0, rejected);

                // 蓝本同款：RejectInputOnFirstFailure 默认 true，撞到非法字符整串不再往下走
                AreEqual("__/____", box.Text);

                box.RejectInputOnFirstFailure = false;
                box.Text = "a1";
                AreEqual("1_/____", box.Text);
                box.RejectInputOnFirstFailure = true;

                box.TextMaskFormat = MaskFormat.ExcludePromptAndLiterals;
                AreEqual("1", box.MaskedText);

                box.Clear();
                AreEqual("00/0000".Length, box.Text.Length);
            });

            Check("掩码文本框：{n} 重复、| 转义、大小写开关与插入 / 改写落点", delegate
            {
                FluentMaskedTextBox rep = Host(new FluentMaskedTextBox { Mask = "0{4}", BeepOnError = false });
                AreEqual("____", rep.Text, "0{4} 展开成四个必填数字位");
                rep.Text = "1234";
                AreEqual("1234", rep.Text, "重复位逐个填");
                True(rep.MaskFull, "四位填满");

                FluentMaskedTextBox esc = Host(new FluentMaskedTextBox { Mask = "|0C#", BeepOnError = false });
                AreEqual("0__", esc.Text, "|0 是字面量 0，后面 C 与 # 两位");
                esc.Text = "a-";
                AreEqual("0a-", esc.Text, "# 位收下负号");

                FluentMaskedTextBox up = Host(new FluentMaskedTextBox { Mask = ">L/x", BeepOnError = false });
                AreEqual("_/X", up.Text, "大写开关连字面量字母一起转");
                up.Text = "a";
                AreEqual("A/X", up.Text, "输入的 a 被大写开关转成 A");

                FluentMaskedTextBox ins = Host(new FluentMaskedTextBox { Mask = "000", BeepOnError = false });
                ins.Text = "123";
                ins.CaretIndex = 0;
                ins.InsertKeyMode = MaskInsertKeyMode.Insert;
                RaiseTextInput(ins, "9");
                AreEqual("912", ins.Text, "插入模式把后面的内容后移，末位被挤掉");

                ins.Text = "123";
                ins.CaretIndex = 0;
                ins.InsertKeyMode = MaskInsertKeyMode.Overwrite;
                RaiseTextInput(ins, "9");
                AreEqual("923", ins.Text, "改写模式只换当前位");

                // SkipLiterals=false：字面量位得照着敲，敲错即拒绝
                FluentMaskedTextBox lit = Host(new FluentMaskedTextBox { Mask = "A-0", BeepOnError = false });
                AreEqual("_-_", lit.Text, "默认自动跳过字面量");
                lit.SkipLiterals = false;
                lit.CaretIndex = 0;
                RaiseTextInput(lit, "z");
                RaiseTextInput(lit, "-");
                RaiseTextInput(lit, "5");
                AreEqual("z-5", lit.Text, "关掉跳字面量后按顺序把字面量敲出来");
                lit.CaretIndex = 0;
                int litReject = -1;
                lit.MaskInputRejected += delegate(object sender, MaskInputRejectedEventArgs e) { litReject = e.Position; };
                RaiseTextInput(lit, "9");
                AreEqual(1, litReject, "字面量位敲错停在原位");
                AreEqual("z-5", lit.Text, "敲错不改动内容");
            });

            Check("掩码文本框：提示字符开关、类型校验与 MaskChanged", delegate
            {
                FluentMaskedTextBox pr = Host(new FluentMaskedTextBox { Mask = "00", BeepOnError = false });
                pr.Text = "12";
                pr.CaretIndex = 0;
                RaiseTextInput(pr, "_");
                AreEqual("_2", pr.Text, "ResetOnPrompt 默认开：敲提示字符清空原位");

                pr.AllowPromptAsInput = false;
                int prReject = -1;
                pr.MaskInputRejected += delegate(object sender, MaskInputRejectedEventArgs e) { prReject = e.Position; };
                pr.CaretIndex = 0;
                RaiseTextInput(pr, "_");
                AreEqual(0, prReject, "AllowPromptAsInput=false 时提示字符按非法拒绝");
                AreEqual("_2", pr.Text, "被拒绝不动内容");

                FluentMaskedTextBox sp = Host(new FluentMaskedTextBox { Mask = "00", BeepOnError = false });
                sp.Text = "12";
                sp.CaretIndex = 0;
                RaiseTextInput(sp, " ");
                AreEqual("12", sp.Text, "ResetOnSpace 默认关：空格被拒绝");
                sp.ResetOnSpace = true;
                sp.CaretIndex = 0;
                RaiseTextInput(sp, " ");
                AreEqual("_2", sp.Text, "ResetOnSpace 打开后空格等于清空");

                FluentMaskedTextBox vt = Host(new FluentMaskedTextBox { Mask = "0000", BeepOnError = false });
                int validations = 0;
                bool lastValid = true;
                object lastValue = null;
                vt.TypeValidationCompleted += delegate(object sender, TypeValidationEventArgs e)
                {
                    validations++;
                    lastValid = e.IsValid;
                    lastValue = e.TypedObject;
                };
                vt.ValidatingType = typeof(int);
                vt.Text = "12";
                True(validations > 0 && !lastValid, "没填齐判不过");
                vt.Text = "1234";
                True(lastValid && lastValue is int && (int)lastValue == 1234, "填齐后按 ValidatingType 转成 int");

                FluentMaskedTextBox dt = Host(new FluentMaskedTextBox
                {
                    Mask = "00/00/0000",
                    BeepOnError = false,
                    ValidatingType = typeof(DateTime),
                    Culture = System.Globalization.CultureInfo.InvariantCulture
                });
                object dateValue = null;
                dt.TypeValidationCompleted += delegate(object sender, TypeValidationEventArgs e) { dateValue = e.TypedObject; };
                dt.Text = "12312024";
                AreEqual("12/31/2024", dt.MaskedText, "默认口径保留分隔符，正好能按区域解析");
                True(dateValue is DateTime && ((DateTime)dateValue).Year == 2024 && ((DateTime)dateValue).Month == 12, "按 Culture 把掩码值转成 DateTime");

                int changed = 0;
                FluentMaskedTextBox mc = Host(new FluentMaskedTextBox { BeepOnError = false });
                mc.MaskChanged += delegate { changed++; };
                mc.Mask = "00";
                AreEqual(1, changed, "改掩码派发一次 MaskChanged");
            });

            Check("富文本框：纯文本与 RTF 往返、禁选开关", delegate
            {
                FluentRichTextBox box = Host(new FluentRichTextBox { PlaceholderText = "写点什么" });
                True(box.Template != null, "richtext template");

                TextBlock placeholder = (TextBlock)box.Template.FindName("Placeholder", box);
                True(placeholder.Visibility == Visibility.Visible, "空文档显示占位");

                box.Text = "第一段\n第二段";
                AreEqual("第一段\n第二段", box.Text);
                True(box.HasText, "有内容");
                True(placeholder.Visibility == Visibility.Collapsed, "有内容时收起占位");

                box.AppendText("尾巴");
                True(box.Text.EndsWith("尾巴", StringComparison.Ordinal), "AppendText 走原生实现");

                string rtf = box.Rtf;
                True(rtf.Contains("rtf1"), "RTF 导出");
                box.Rtf = "{\\rtf1\\ansi PlainLoaded}";
                AreEqual("PlainLoaded", box.Text);

                AreEqual(true, box.IsTextSelectionEnabled);
                box.IsTextSelectionEnabled = false;
                True(!box.IsTextSelectionEnabled, "开关可关");
            });

            Check("富文本框：DetectUrls 识别链接与文本口径不变", delegate
            {
                FluentRichTextBox box = Host(new FluentRichTextBox());
                box.Text = "官网 https://wpfui.dev/docs，旧的 www.example.com 与 mailto:hi@wpfui.dev 都能点";
                AreEqual(0, RichLinks(box).Count, "开关关着时不识别");

                box.DetectUrls = true;
                List<Hyperlink> links = RichLinks(box);
                AreEqual(3, links.Count, "开关一开就把整篇补识别");
                AreEqual("https://wpfui.dev/docs", RichLinkText(links[0]), "中文逗号算链接边界，不吞后半个句子");
                AreEqual("www.example.com", RichLinkText(links[1]), "链接文本保持原样");
                AreEqual("http://www.example.com/", links[1].NavigateUri.AbsoluteUri, "www. 开头补上协议头（Uri 自带尾斜杠）");
                AreEqual("mailto:hi@wpfui.dev", RichLinkText(links[2]), "mailto: 也识别");
                AreEqual("官网 https://wpfui.dev/docs，旧的 www.example.com 与 mailto:hi@wpfui.dev 都能点", box.Text, "只改文档结构，纯文本一字不动");
                True(links[0].TextDecorations.Count > 0, "链接带下划线");
                AreEqual(Cursors.Hand, links[0].Cursor, "链接元素带手型光标");

                box.CaretPosition = box.Document.ContentEnd;
                int atEnd = box.SelectionStart;
                box.SelectedText = " 收尾";
                AreEqual(3, RichLinks(box).Count, "追加文本后不重复生成链接");
                AreEqual(0, box.SelectionLength, "写入后选区收成零宽");
                AreEqual(atEnd + 3, box.SelectionStart, "重排时光标跟着文本走");
                True(box.Text.EndsWith("收尾", StringComparison.Ordinal), "追加的内容留在原位");
            });

            Check("富文本框：逐段续写的链接收敛、句末标点与宿主自带链接", delegate
            {
                FluentRichTextBox typed = Host(new FluentRichTextBox { DetectUrls = true });
                typed.AppendText("看 https://a.b");
                typed.AppendText("c 完");
                List<Hyperlink> links = RichLinks(typed);
                AreEqual(1, links.Count, "边输边识别也只留一条链接");
                AreEqual("https://a.bc", RichLinkText(links[0]), "续写的字符并进同一条链接");
                AreEqual("看 https://a.bc 完", typed.Text, "续写后的文本口径不变");

                FluentRichTextBox edge = Host(new FluentRichTextBox { DetectUrls = true });
                edge.Text = "文件名 abcwww.demo.cn 不算链接，句末 https://end. 的句号要摘掉";
                List<Hyperlink> edges = RichLinks(edge);
                AreEqual(1, edges.Count, "紧挨字母的 www. 不误判");
                AreEqual("https://end", RichLinkText(edges[0]), "句末句号留在链接外");
                True(edge.Text.EndsWith("的句号要摘掉", StringComparison.Ordinal), "摘掉的标点没被吃掉");

                FluentRichTextBox mine = Host(new FluentRichTextBox { DetectUrls = true });
                Paragraph paragraph = new Paragraph();
                Hyperlink custom = new Hyperlink(new Run("自定义"));
                custom.NavigateUri = new Uri("https://custom.dev");
                paragraph.Inlines.Add(custom);
                paragraph.Inlines.Add(new Run(" 之后 https://auto.dev"));
                mine.Document.Blocks.Clear();
                mine.Document.Blocks.Add(paragraph);
                List<Hyperlink> both = RichLinks(mine);
                AreEqual(2, both.Count, "两条链接都在");
                True(ReferenceEquals(custom, both[0]) && custom.Tag == null, "宿主自己写的链接原样保留、不贴标记");
                AreEqual("https://auto.dev", RichLinkText(both[1]), "它后面的正文照常识别");
            });

            Check("富文本框：SelectedText 写后选区收成零宽、SelectionStart 夹住残留长度", delegate
            {
                FluentRichTextBox box = Host(new FluentRichTextBox());
                box.Text = "abcdef";
                box.Select(2, 2);
                AreEqual("cd", box.SelectedText, "按偏移取选区");

                box.SelectedText = "XY";
                AreEqual("abXYef", box.Text, "替换选区内容");
                AreEqual(0, box.SelectionLength, "写入后选区收成零宽（WPF 原生会把新内容留着选中，蓝本不会）");
                AreEqual(4, box.SelectionStart, "光标停在写入内容之后");

                box.SelectionLength = 9;
                AreEqual(2, box.SelectionLength, "长度超出文末时夹到文末");
                AreEqual("ef", box.SelectedText, "夹完仍从光标处取");

                box.SelectionStart = 1;
                AreEqual(1, box.SelectionStart, "残留长度不再把整条赋值顶掉");
                AreEqual("bX", box.SelectedText, "夹到剩余长度后照常选中");
            });

            Check("自动建议框：过滤、键盘高亮与回填", delegate
            {
                var box = new FluentAutoSuggestBox
                {
                    PlaceholderText = "输入水果名称...",
                    ItemsSource = new List<string> { "Apple", "Apricot", "Banana", "Blueberry", "Cherry" }
                };
                HostShown(box);

                box.Text = "ap";
                AreEqual(2, box.SuggestionCount);
                True(box.IsSuggestionOpen, "有候选即展开");

                box.Text = string.Empty;
                True(!box.IsSuggestionOpen, "清空即收起");

                box.Text = "an";
                box.FilterMode = AutoSuggestFilterMode.StartsWith;
                AreEqual(0, box.SuggestionCount, "前缀匹配没有命中");
                True(!box.IsSuggestionOpen, "无候选时收起");

                box.FilterMode = AutoSuggestFilterMode.Contains;
                AreEqual(1, box.SuggestionCount, "Banana 里含 an");

                box.Text = "ap";
                AreEqual(2, box.SuggestionCount, "重新输入后仍有候选");

                RaiseKey(box, Key.Down);
                AreEqual("Apple", box.SelectedSuggestion, "向下键高亮首项");
                RaiseKey(box, Key.Down);
                AreEqual("Apricot", box.SelectedSuggestion, "继续向下");
                RaiseKey(box, Key.Down);
                AreEqual("Apple", box.SelectedSuggestion, "到底回到首项");
                RaiseKey(box, Key.Up);
                AreEqual("Apricot", box.SelectedSuggestion, "到顶回到末项");

                int chosen = 0;
                box.SuggestionChosen += delegate { chosen++; };
                RaiseKey(box, Key.Enter);
                AreEqual("Apricot", box.Text, "回车回填");
                AreEqual(1, chosen);
                True(!box.IsSuggestionOpen, "选中后收起");

                box.Text = "ch";
                True(box.IsSuggestionOpen, "再次输入重新展开");
                RaiseKey(box, Key.Escape);
                True(!box.IsSuggestionOpen, "Esc 关闭");
            });

            Check("列表框：行高 32 与容器样式", delegate
            {
                var list = new FluentListBox();
                list.Items.Add("甲");
                list.Items.Add("乙");
                HostShown(list);
                list.UpdateLayout();

                AreEqual(32.0, list.ItemHeight);
                AreEqual(new CornerRadius(4), list.CornerRadius);
                list.SelectedIndex = 0;
                list.UpdateLayout();

                ListBoxItem container = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
                True(container != null, "首行容器已生成");
                True(container.ActualHeight >= 32, "行高至少 32，实际 " + container.ActualHeight);
                True(ReferenceEquals(container.Style, list.ItemContainerStyle), "容器套用 ItemContainerStyle");
            });

            Check("复选列表框：勾选、否决与三态循环", delegate
            {
                var list = new FluentCheckedListBox();
                list.Items.Add("苹果");
                list.Items.Add("香蕉");
                list.Items.Add("樱桃");
                Host(list);

                list.SetItemChecked(1, true);
                True(list.GetItemChecked(1) == true, "代码勾选");
                AreEqual("香蕉", list.CheckedItems[0]);
                True(new List<int>(list.CheckedIndices).Contains(1), "索引集合含 1");

                int raised = 0;
                list.ItemCheck += delegate(object sender, FluentItemCheckEventArgs e)
                {
                    raised++;
                    if (e.Index == 2)
                    {
                        e.Cancel = true;
                    }
                };
                list.SetItemChecked(2, true);
                AreEqual(1, raised, "否决也走 ItemCheck");
                True(list.GetItemChecked(2) == false, "被否决的勾选不生效");

                list.ThreeState = true;
                list.SetItemCheckState(0, CheckState.Indeterminate);
                True(list.GetItemChecked(0) == null, "不确定态读到 null");

                list.ThreeState = false;
                bool threw = false;
                try
                {
                    list.SetItemCheckState(1, CheckState.Indeterminate);
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                True(threw, "非三态时拒绝不确定值");

                threw = false;
                try
                {
                    list.GetItemCheckState(99);
                }
                catch (ArgumentOutOfRangeException)
                {
                    threw = true;
                }
                True(threw, "越界索引抛异常");

                var shown = new FluentCheckedListBox { ThreeState = true };
                shown.Items.Add("一");
                shown.Items.Add("二");
                HostShown(shown);
                shown.UpdateLayout();

                FluentCheckedListBoxItem item = (FluentCheckedListBoxItem)shown.ItemContainerGenerator.ContainerFromIndex(0);
                True(item != null, "容器是 FluentCheckedListBoxItem");
                item.ToggleCheck();
                AreEqual(CheckState.Checked, shown.GetItemCheckState(0));
                item.ToggleCheck();
                AreEqual(CheckState.Indeterminate, shown.GetItemCheckState(0));
                item.ToggleCheck();
                AreEqual(CheckState.Unchecked, shown.GetItemCheckState(0), "三态循环回到起点");
                AreEqual(CheckState.Unchecked, item.CheckState, "容器状态跟住状态表");
            });

            Check("树视图：层级模板、展开回写与事件", delegate
            {
                var root = new FluentTreeNode { Text = "根节点" };
                root.Nodes.Add(new FluentTreeNode { Text = "子节点" });
                var tree = new FluentTreeView();
                tree.Items.Add(root);
                HostShown(tree);
                tree.UpdateLayout();

                FluentTreeNodeEventArgs seen = null;
                tree.NodeExpandedChanged += delegate(object sender, FluentTreeNodeEventArgs e) { seen = e; };

                TreeViewItem container = (TreeViewItem)tree.ItemContainerGenerator.ContainerFromIndex(0);
                True(container != null, "根容器已生成");
                True(!container.IsExpanded, "初始收起");

                container.IsExpanded = true;
                tree.UpdateLayout();
                True(root.IsExpanded, "展开状态写回数据项");
                True(seen != null && ReferenceEquals(seen.Node, root), "展开事件带出节点");

                container.UpdateLayout();
                TreeViewItem child = (TreeViewItem)container.ItemContainerGenerator.ContainerFromIndex(0);
                True(child != null, "子容器由父容器生成");
                True(ReferenceEquals(child.DataContext, root.Nodes[0]), "子容器绑定到子节点");
                AreEqual(30.0, tree.ItemHeight);

                root.IsExpanded = false;
                tree.UpdateLayout();
                True(!container.IsExpanded, "数据项收起也同步到容器");

                // 悬停起底必须绑在标题行上：TreeViewItem 自身的 IsMouseOver 对每个祖先都为真
                //（条目模板里的 ItemsHost 就嵌在同一个 Border 内），挂错位置会点亮整条祖先链。
                Trigger rowHover = TemplateTrigger(container.Template, "IsMouseOver");
                True(rowHover != null, "模板里有悬停起底触发器");
                AreEqual("Row", rowHover == null ? null : rowHover.SourceName, "悬停只看标题行，不连带祖先");
            });

            Check("列表视图：表头样式与行高随 View 切换", delegate
            {
                var view = new FluentListView();
                Host(view);
                AreEqual(32.0, view.ItemHeight, "没有 View 时按单列");

                var grid = new GridView();
                grid.Columns.Add(new GridViewColumn { Header = "名称", DisplayMemberBinding = new Binding("Text") });
                grid.Columns.Add(new GridViewColumn { Header = "数量" });
                view.View = grid;

                True(grid.ColumnHeaderContainerStyle != null, "表头样式已套用");
                AreEqual(typeof(GridViewColumnHeader), grid.ColumnHeaderContainerStyle.TargetType);
                AreEqual(30.0, view.ItemHeight, "带列时行高 30");

                view.View = null;
                AreEqual(32.0, view.ItemHeight, "清掉 View 回到 32");

                view.ItemHeight = 40;
                view.View = grid;
                AreEqual(40.0, view.ItemHeight, "手动指定过行高就不再跟随 View");

                var shown = new FluentListView { Width = 260, Height = 140 };
                var columns = new GridView();
                columns.Columns.Add(new GridViewColumn { Header = "名称", Width = 120, DisplayMemberBinding = new Binding(".") });
                shown.View = columns;
                shown.Items.Add("甲乙丙");
                HostShown(shown);
                shown.UpdateLayout();

                DependencyObject header = FindByType(shown, typeof(GridViewHeaderRowPresenter), delegate { return true; });
                True(header != null, "表头呈现器已挂上");
                if (header == null)
                {
                    return;
                }

                True(((FrameworkElement)header).ActualHeight >= 30, "表头占位 30，实际 " + ((FrameworkElement)header).ActualHeight);
                // 表头行里还夹着填充单元和排序指示线，逐个挑出真正的列头看内容
                var titles = new System.Collections.Generic.List<string>();
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(header); i++)
                {
                    GridViewColumnHeader cell = VisualTreeHelper.GetChild(header, i) as GridViewColumnHeader;
                    if (cell != null)
                    {
                        titles.Add(Convert.ToString(cell.Content));
                    }
                }

                True(titles.Contains("名称"), "表头内容来自列定义，实际 " + string.Join("|", titles.ToArray()));
            });

            Check("滚动条：方向度量与 Dynamic 淡出", delegate
            {
                var bar = new FluentScrollBar { Minimum = 0, Maximum = 100, Value = 20 };
                HostShown(bar);
                True(!bar.Dynamic, "默认不自动淡出");
                AreEqual(14.0, bar.Width);
                True(bar.Template.FindName("PART_Track", bar) is Track, "纵向轨道部件");
                True(bar.Template.FindName("LineDown", bar) is RepeatButton, "纵向末端按钮");

                bar.Orientation = Orientation.Horizontal;
                bar.UpdateLayout();
                AreEqual(14.0, bar.Height);
                True(bar.Template.FindName("PART_Track", bar) is Track, "横向轨道部件");
                True(bar.Template.FindName("LineRight", bar) is RepeatButton, "横向末端按钮");

                bar.Orientation = Orientation.Vertical;
                bar.Dynamic = true;
                bar.Timeout = 120;
                bar.Value = 40;
                AreEqual(1.0, bar.Opacity, "值变化即重新出现");
                PumpDispatcher(600);
                True(bar.Opacity < 0.1, "静止后自动淡出，实际 " + bar.Opacity);
            });

            Check("滚动查看器：浮层不占布局、关闭后让位", delegate
            {
                var inner = new StackPanel();
                for (int i = 0; i < 40; i++)
                {
                    inner.Children.Add(new TextBlock { Text = "第 " + i + " 行" });
                }

                var viewer = new FluentScrollViewer { Width = 300, Height = 200, Content = inner };
                HostShown(viewer);
                viewer.UpdateLayout();

                True(viewer.ScrollableHeight > 0, "内容超出可视区");
                True(viewer.ViewportWidth >= 298, "浮层模式下内容宽度不被滚动条挤占，实际 " + viewer.ViewportWidth);
                True(viewer.Template.FindName("PART_VerticalScrollBar", viewer) is FluentScrollBar, "竖向条是 Fluent 滚动条");

                viewer.ScrollToVerticalOffset(60);
                viewer.UpdateLayout();
                AreEqual(60.0, viewer.VerticalOffset);

                viewer.IsOverlayScrollBars = false;
                viewer.UpdateLayout();
                True(viewer.ViewportWidth < 298, "非浮层模式让出轨道宽度，实际 " + viewer.ViewportWidth);
            });

            Check("信息条：图标跟随严重级别，显式图标不被覆盖", delegate
            {
                var bar = Host(new FluentInfoBar { Title = "保存失败", Message = "网络中断" });

                SymbolIcon auto = bar.Icon as SymbolIcon;
                True(auto != null, "未指定图标时自动补上状态图标");
                AreEqual(SymbolRegular.Info16, auto == null ? SymbolRegular.Empty : auto.Symbol, "默认是一般信息");

                bar.Severity = InfoBarSeverity.Success;
                AreEqual(SymbolRegular.Checkmark16, ((SymbolIcon)bar.Icon).Symbol);
                bar.Severity = InfoBarSeverity.Warning;
                AreEqual(SymbolRegular.Warning16, ((SymbolIcon)bar.Icon).Symbol);
                bar.Severity = InfoBarSeverity.Error;
                AreEqual(SymbolRegular.Dismiss16, ((SymbolIcon)bar.Icon).Symbol);

                bar.Icon = new SymbolIcon(SymbolRegular.Add24);
                bar.Severity = InfoBarSeverity.Success;
                AreEqual(SymbolRegular.Add24, ((SymbolIcon)bar.Icon).Symbol, "手工给过图标后不再自动替换");
            });

            Check("信息条：警告字形随主题取色，关闭按序触发", delegate
            {
                var bar = new FluentInfoBar { Severity = InfoBarSeverity.Warning };
                HostShown(bar);
                PumpDispatcher(120);

                Color lightGlyph = ((SolidColorBrush)bar.SeverityIconForeground).Color;
                AreEqual((byte)228, lightGlyph.A, "浅色主题下琥珀底配近黑字形");
                AreEqual((byte)0, lightGlyph.R);

                ApplicationThemeManager.Apply(ApplicationTheme.Dark);
                PumpDispatcher(80);
                True(ReferenceEquals(bar.SeverityIconForeground, Brushes.White), "深色主题回到白字");
                ApplicationThemeManager.Apply(ApplicationTheme.Light);
                PumpDispatcher(80);
                AreEqual((byte)228, ((SolidColorBrush)bar.SeverityIconForeground).Color.A, "切回浅色又跟上");

                bar.Severity = InfoBarSeverity.Error;
                True(ReferenceEquals(bar.SeverityIconForeground, Brushes.White), "只有警告需要退到近黑");

                var order = new List<string>();
                bar.CloseButtonClick += delegate { order.Add("click"); };
                bar.Closed += delegate { order.Add("closed"); };

                ButtonBase close = bar.Template.FindName("PART_CloseButton", bar) as ButtonBase;
                True(close != null, "关闭按钮在模板里");
                if (close == null)
                {
                    return;
                }

                AreEqual(24.0, close.Width);
                close.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                AreEqual("click|closed", string.Join("|", order.ToArray()), "先报点击再报收起");
                AreEqual(Visibility.Collapsed, bar.Visibility);
            });

            Check("徽标：胶囊取色与信息徽标的点 / 数字宽度", delegate
            {
                var badge = Host(new FluentBadge());
                AreEqual("1", badge.Content);
                AreEqual(ControlAppearance.Primary, badge.Appearance);
                True(badge.Background != null, "外观令牌写上了胶囊底色");
                Brush primary = badge.Background;

                badge.Appearance = ControlAppearance.Success;
                True(!ReferenceEquals(primary, badge.Background), "换外观即换色");

                var dot = new FluentInfoBadge();
                dot.Measure(new Size(100, 100));
                True(dot.IsDot, "Value=0 是圆点");
                AreEqual(FluentInfoBadge.DotSize, dot.DesiredSize.Width, "圆点按蓝本 1.8.1 定为 10");
                AreEqual(FluentInfoBadge.DotSize, dot.DesiredSize.Height, "圆点是正方");

                var one = new FluentInfoBadge { Value = 5 };
                one.Measure(new Size(100, 100));
                True(!one.IsDot, "有数字时不再走圆点");
                True(one.DesiredSize.Width >= FluentInfoBadge.MinNumericWidth, "一位数字兜到最小宽 18");
                AreEqual(FluentInfoBadge.BadgeHeight, one.DesiredSize.Height);

                var many = new FluentInfoBadge { Value = 120 };
                many.Measure(new Size(100, 100));
                True(many.DesiredSize.Width > one.DesiredSize.Width, "按实测文字宽度加宽，三位比一位宽");

                var shown = Host(many);
                shown.UpdateLayout();
                TextBlock number = shown.Template.FindName("NumberText", shown) as TextBlock;
                AreEqual("120", number == null ? null : number.Text, "数字来自 Value");

                var hidden = Host(new FluentInfoBadge());
                hidden.UpdateLayout();
                TextBlock dotText = hidden.Template.FindName("NumberText", hidden) as TextBlock;
                True(dotText != null && dotText.Visibility == Visibility.Collapsed, "圆点态藏住文字");
            });

            Check("消息条：超时下限、动作按钮与浮层收起", delegate
            {
                var bar = new FluentSnackbar { Title = "已同步", Message = "共 12 项", ActionText = "撤销" };
                Host(bar);
                AreEqual(4000, bar.Timeout);
                bar.Timeout = 100;
                AreEqual(FluentSnackbar.MinTimeout, bar.Timeout, "下限兜住，避免闪一下就没了");

                int actions = 0;
                bar.ActionClick += delegate { actions++; };
                Button action = bar.Template.FindName("PART_ActionButton", bar) as Button;
                True(action != null, "操作按钮在模板里");
                if (action != null)
                {
                    action.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                }

                AreEqual(1, actions);
                True(bar.Visibility != Visibility.Visible, "默认折叠，不占布局");

                int hidden = 0;
                bar.Hidden += delegate { hidden++; };
                bar.ShowSnackbar();
                True(bar.IsOpen, "就地显示后即打开");
                PumpDispatcher(150);
                AreEqual(0, hidden, "未到时长不提前隐藏");
                bar.Timeout = 500;
                bar.ShowSnackbar();
                PumpDispatcher(900);
                AreEqual(1, hidden, "超时自动隐藏并回调");
                AreEqual(Visibility.Collapsed, bar.Visibility);

                var owner = new Window
                {
                    Width = 420,
                    Height = 240,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Opacity = 0,
                    Left = -32000,
                    Top = -32000
                };
                owner.Show();

                var popped = FluentSnackbar.Show(owner, "标题", "正文");
                AreEqual("标题", popped.Title);
                True(popped.IsOpen, "浮层已打开");
                AreEqual(Visibility.Visible, popped.Visibility, "浮层里的内容不能留在折叠态");

                // 浮层靠算偏移贴底居中，宿主改大小必须重算（蓝本 Anchor=Bottom 天然跟随，WPF 得自己贴回去）
                Popup floatPopup = PrivateField(popped, "_popup") as Popup;
                True(floatPopup != null, "静态 Show 建起了浮层");
                double offsetBefore = floatPopup == null ? 0 : floatPopup.HorizontalOffset;
                owner.Width = 860;
                owner.UpdateLayout();
                PumpDispatcher(60);
                True(floatPopup != null && floatPopup.HorizontalOffset > offsetBefore, "宿主变宽后重新居中");
                double bottomBefore = floatPopup == null ? 0 : floatPopup.VerticalOffset;
                owner.Height = 520;
                owner.UpdateLayout();
                PumpDispatcher(60);
                True(floatPopup != null && floatPopup.VerticalOffset > bottomBefore, "宿主变高后仍贴底部");

                popped.HideSnackbar();
                True(!popped.IsOpen, "隐藏后浮层拆掉");
                AreEqual(Visibility.Collapsed, popped.Visibility);
                owner.Close();
            });

            Check("工具提示：隐式样式给出 Fluent 外观", delegate
            {
                // ToolTip 不能当窗口内容，它自己就是浮层的根，只能单独 ApplyTemplate 后看模板产物
                var tip = new ToolTip { Content = "提示文字" };
                tip.ApplyTemplate();

                Border surface = tip.Template.FindName("Surface", tip) as Border;
                True(surface != null, "模板里的圆角底板");
                if (surface == null)
                {
                    return;
                }

                AreEqual(1.0, surface.BorderThickness.Left);
                AreEqual(new CornerRadius(FluentMetrics.ControlCornerRadius), surface.CornerRadius);
                True(surface.Child is ContentPresenter, "内容交给呈现器");
                True(tip.Background != null && tip.BorderBrush != null, "亚克力底与悬浮描边都取到令牌");
            });

            Check("进度条：确定态按占比给宽，范围变更即重算", delegate
            {
                var bar = new FluentProgressBar { Width = 200, Value = 25 };
                HostShown(bar);
                bar.UpdateLayout();

                AreEqual(100.0, bar.Maximum, "默认刻度按百分比而不是 0~1");
                Border indicator = bar.Template.FindName("PART_Indicator", bar) as Border;
                True(indicator != null, "进度块在模板里");
                if (indicator == null)
                {
                    return;
                }

                AreEqual(4.0, ((Border)bar.Template.FindName("PART_Track", bar)).Height);
                AreEqual(50.0, indicator.Width, "25% 对应 50 DIP，实际 " + indicator.Width);

                bar.Maximum = 50;
                bar.UpdateLayout();
                AreEqual(100.0, indicator.Width, "改上限后按新占比重算");

                bar.Value = 200;
                AreEqual(50.0, bar.Value, "Value 被 RangeBase 夹在上限");
                AreEqual(200.0, indicator.Width);

                bar.Minimum = 60;
                AreEqual(60.0, bar.Value, "抬地下限同样夹住 Value");

                bar.Minimum = 0;
                bar.Maximum = 100;
                bar.Value = 40;
                bar.IsIndeterminate = true;
                bar.UpdateLayout();
                AreEqual(70.0, indicator.Width, "不确定态滑块占轨道 35%");

                TranslateTransform glide = indicator.RenderTransform as TranslateTransform;
                True(glide != null, "滑块挂了平移变换");
                if (glide == null)
                {
                    return;
                }

                double start = glide.X;
                PumpDispatcher(250);
                True(!Equals(start, glide.X), "动画在推进：" + start + " -> " + glide.X);

                bar.IsIndeterminate = false;
                True(indicator.RenderTransform == null, "退出不确定态即拆掉动画");
                AreEqual(80.0, indicator.Width, "回到确定态：40% 乘轨道宽 200");
            });

            Check("进度环：虚线截出 270 度，停用时收起", delegate
            {
                var ring = new FluentProgressRing();
                HostShown(ring);
                ring.UpdateLayout();

                Ellipse shape = ring.Template.FindName("PART_Ring", ring) as Ellipse;
                True(shape != null, "圆环部件");
                if (shape == null)
                {
                    return;
                }

                AreEqual(3.2, shape.StrokeThickness, "32 边长按 1/10 取描边");
                AreEqual(28.8, shape.Width, "直径要留出描边");
                double units = Math.PI * 28.8 / 3.2;
                True(Math.Abs(shape.StrokeDashArray[0] - units * 0.75) < 0.01, "可见弧 270 度");
                True(Math.Abs(shape.StrokeDashArray[1] - units * 0.25) < 0.01, "缺口 90 度");

                RotateTransform rotate = shape.RenderTransform as RotateTransform;
                True(rotate != null, "旋转变换就位");
                if (rotate == null)
                {
                    return;
                }

                double angle = rotate.Angle;
                PumpDispatcher(250);
                True(!Equals(angle, rotate.Angle), "默认在转：" + angle + " -> " + rotate.Angle);

                ring.IsActive = false;
                ring.UpdateLayout();
                AreEqual(Visibility.Collapsed, shape.Visibility, "停转即收起");

                ring.IsActive = true;
                ring.UpdateLayout();
                AreEqual(Visibility.Visible, shape.Visibility);
            });

            Check("消息框：按钮组合给出默认键并回写结果", delegate
            {
                System.Globalization.CultureInfo original = System.Threading.Thread.CurrentThread.CurrentUICulture;
                try
                {
                    // 按钮在每次建键时取词（不是依赖属性默认值那种类型初始化定词），运行期换文化后重建即换词
                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
                    var dialog = new FluentMessageBoxWindow { Text = "只有正文" };
                    ShowOffscreen(dialog);
                    System.Collections.Generic.List<FluentButton> single = NamedButtons(dialog, "PART_Buttons");
                    AreEqual(1, single.Count, "默认只有一个确定键");
                    AreEqual("确定", single[0].Content, "中文宿主下给中文词");
                    True(single[0].IsDefault, "确定键吃回车");
                    AreEqual(FluentMessageBox.ButtonWidth, single[0].Width, "按钮宽 110");

                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
                    dialog.Buttons = FluentMessageBoxButtons.AbortRetryIgnore;
                    dialog.UpdateLayout();
                    var texts = new System.Collections.Generic.List<string>();
                    foreach (FluentButton button in NamedButtons(dialog, "PART_Buttons"))
                    {
                        texts.Add((string)button.Content);
                    }

                    AreEqual("Abort|Retry|Ignore", string.Join("|", texts), "英文宿主下按组合顺序给蓝本同字标签");
                    True(NamedButtons(dialog, "PART_Buttons")[1].IsDefault, "重试是主键");

                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
                    dialog.Buttons = FluentMessageBoxButtons.YesNoCancel;
                    dialog.UpdateLayout();
                    texts.Clear();
                    foreach (FluentButton button in NamedButtons(dialog, "PART_Buttons"))
                    {
                        texts.Add((string)button.Content);
                    }

                    AreEqual("是|否|取消", string.Join("|", texts), "换回中文文化重建即换词");

                    dialog.ButtonContent = delegate(string text, FluentMessageBoxResult result)
                    {
                        return result == FluentMessageBoxResult.OK ? "确定" : text;
                    };
                    dialog.Buttons = FluentMessageBoxButtons.OKCancel;
                    dialog.UpdateLayout();
                    System.Collections.Generic.List<FluentButton> localized = NamedButtons(dialog, "PART_Buttons");
                    AreEqual("确定", localized[0].Content, "提供方改写主键文案");
                    AreEqual("Cancel", localized[1].Content, "提供方拿到的始终是英文原词，未改写就保留英文标签");
                    True(localized[1].IsCancel, "取消键吃 Esc");

                    localized[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    PumpDispatcher(80);
                    AreEqual(FluentMessageBoxResult.OK, dialog.Result, "点击即落结果");
                    AreEqual(false, dialog.IsVisible, "点完自动关窗");
                }
                finally
                {
                    System.Threading.Thread.CurrentThread.CurrentUICulture = original;
                }
            });

            Check("消息框：图标决定字形与取色，空标题收起头部", delegate
            {
                var dialog = new FluentMessageBoxWindow { Text = "正文", Heading = "标题", Severity = FluentMessageBoxIcon.None };
                ShowOffscreen(dialog);
                var glyph = FindByType(dialog, typeof(SymbolIcon), delegate { return true; }) as SymbolIcon;
                True(glyph != null, "模板里有图标位");
                AreEqual(Visibility.Collapsed, glyph.Visibility, "None 时图标整块收起");
                FrameworkElement header = NamedElement(dialog, "Header");
                AreEqual(Visibility.Visible, header.Visibility, "有标题就留头部行");

                dialog.Severity = FluentMessageBoxIcon.Error;
                dialog.UpdateLayout();
                AreEqual(SymbolRegular.ErrorCircle24, glyph.Symbol, "错误用叉圈");
                AreEqual(ApplicationThemeManager.Palette.SystemFillCritical, ((System.Windows.Media.SolidColorBrush)glyph.Foreground).Color, "错误字形取严重色");

                dialog.Severity = FluentMessageBoxIcon.Warning;
                dialog.UpdateLayout();
                AreEqual(SymbolRegular.Warning24, glyph.Symbol, "警告用三角");

                dialog.Heading = string.Empty;
                dialog.Severity = FluentMessageBoxIcon.None;
                dialog.UpdateLayout();
                AreEqual(Visibility.Collapsed, header.Visibility, "既无图标又无标题时头部不占位");
                dialog.Close();
            });

            Check("内容对话框：遮罩盖上再还原，结果与事件按序", delegate
            {
                var body = new StackPanel();
                Window owner = ShowOwnerWindow(body);
                var order = string.Empty;
                var dialog = new FluentContentDialog
                {
                    Title = "标题",
                    Content = new TextBlock { Text = "正文" },
                    PrimaryButtonText = "好",
                    CloseButtonText = "关"
                };

                dialog.PrimaryButtonClick += delegate { order += "primary|"; };
                dialog.Closed += delegate { order += "closed"; };
                dialog.Show(owner);
                owner.UpdateLayout();
                True(dialog.IsOpen, "已浮出");

                var layers = owner.Content as Grid;
                True(layers != null, "窗口内容被包成一层 Grid");
                AreEqual(3, layers.Children.Count, "原内容 + 遮罩 + 对话框");
                True(ReferenceEquals(body, layers.Children[0]), "原内容整体下移一层，不被销毁");

                FluentButton primary = NamedButton(owner, "PART_PrimaryButton");
                FluentButton secondary = NamedButton(owner, "PART_SecondaryButton");
                True(primary != null && secondary != null, "按钮部件都在模板里");
                AreEqual(Visibility.Collapsed, secondary.Visibility, "留空的次按钮整块收起");
                AreEqual(FluentContentDialog.DialogButtonWidth, primary.Width, "对话框按钮宽 130");
                True(owner.ActualWidth - dialog.Width >= 48, "宽度受窗口约束");

                primary.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                AreEqual("primary|closed", order, "先事件后收起");
                AreEqual(FluentContentDialogResult.Primary, dialog.Result, "结果落到主键");
                AreEqual(false, dialog.IsOpen, "已收起");
                True(ReferenceEquals(body, owner.Content), "窗口内容原样还原");

                dialog.Show(owner);
                PumpDispatcher(60);
                var smoke = ((Grid)owner.Content).Children[1] as Border;
                True(smoke != null && smoke.Background != null, "遮罩有半透明底色");
                smoke.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                AreEqual(FluentContentDialogResult.Close, dialog.Result, "点遮罩算关闭");
                True(ReferenceEquals(body, owner.Content), "遮罩关闭同样还原内容");
                owner.Close();
            });

            Check("内容对话框：主按钮留空时焦点不落在收起按钮上，Esc 由宿主兜住", delegate
            {
                var box = new TextBox();
                Window owner = ShowOwnerWindow(box);
                var dialog = new FluentContentDialog
                {
                    Title = "标题",
                    Content = new TextBlock { Text = "正文" },
                    PrimaryButtonText = string.Empty,
                    SecondaryButtonText = "稍后",
                    CloseButtonText = "关闭"
                };

                int closes = 0;
                int closed = 0;
                dialog.CloseButtonClick += delegate { closes++; };
                dialog.Closed += delegate { closed++; };
                dialog.Show(owner);
                owner.UpdateLayout();
                PumpDispatcher(80);

                FluentButton primary = NamedButton(owner, "PART_PrimaryButton");
                FluentButton secondary = NamedButton(owner, "PART_SecondaryButton");
                True(primary != null && secondary != null, "按钮部件都在模板里");
                AreEqual(Visibility.Collapsed, primary.Visibility, "留空的主按钮整块收起");
                AreEqual(false, primary.IsKeyboardFocused, "收起的按钮拿不到键盘焦点");
                True(secondary.IsKeyboardFocused || dialog.IsKeyboardFocusWithin, "焦点收进对话框这一层");

                // 焦点未必真进得来（宿主窗口没激活时 WPF 会留在原处），所以按键兜底挂在宿主上：
                // 蓝本是浮窗自己接键，这里等价物就是遮罩期间 Esc 一定关得掉。
                box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(owner), 0, Key.Escape)
                {
                    RoutedEvent = UIElement.PreviewKeyDownEvent,
                    Source = box
                });
                AreEqual(1, closes, "Esc 按关闭按钮语义走");
                AreEqual(FluentContentDialogResult.Close, dialog.Result, "结果记为关闭");
                AreEqual(false, dialog.IsOpen, "已收起");
                AreEqual(1, closed, "收起只广播一次");
                True(ReferenceEquals(box, owner.Content), "窗口内容原样还原");

                box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(owner), 0, Key.Escape)
                {
                    RoutedEvent = UIElement.PreviewKeyDownEvent,
                    Source = box
                });
                AreEqual(1, closes, "收起后宿主按键不再重复触发");
                owner.Close();
            });

            Check("浮出层：贴锚点浮出，主动关闭触发 Closed", delegate
            {
                var anchor = new FluentButton { Content = "锚点" };
                HostShown(anchor);
                var flyout = new FluentFlyout { Content = new TextBlock { Text = "浮层内容" } };
                int closed = 0;
                flyout.Closed += delegate { closed++; };
                flyout.ShowAt(anchor);
                PumpDispatcher(80);
                True(flyout.IsOpen, "已浮出");
                flyout.ShowAt(anchor);
                AreEqual(true, flyout.IsOpen, "重复调用不再叠一层");

                flyout.Close();
                PumpDispatcher(120);
                AreEqual(1, closed, "收起后回调一次");
                AreEqual(false, flyout.IsOpen, "已收起");

                flyout.ShowAt(anchor);
                PumpDispatcher(80);
                Popup inner = PrivateField(flyout, "_popup") as Popup;
                True(inner != null, "内部浮层已建起");
                if (inner != null)
                {
                    inner.IsOpen = false;
                    PumpDispatcher(120);
                    AreEqual(2, closed, "点外部收起同样广播一次 Closed");
                    flyout.Close();
                    PumpDispatcher(120);
                    AreEqual(2, closed, "拆掉之后再补 Close 不二次广播");
                    AreEqual(false, flyout.IsOpen, "light-dismiss 后状态也回落");
                }
            });

            Check("加载遮罩：整窗覆盖，纯文本内容也能还原", delegate
            {
                var body = new TextBlock { Text = "原内容" };
                Window owner = ShowOwnerWindow(body);
                FluentLoadingScreen screen = FluentLoadingScreen.Show(owner, "正在处理");
                owner.UpdateLayout();
                True(screen.IsShowing, "已盖上");
                var layers = owner.Content as Grid;
                AreEqual(2, layers.Children.Count, "原内容 + 遮罩两层");
                True(FindByType(screen, typeof(FluentProgressRing), delegate { return true; }) != null, "遮罩中间是进度环");
                AreEqual("正在处理", screen.LoadingText, "文字写进依赖属性");

                screen.HideScreen();
                True(ReferenceEquals(body, owner.Content), "还原原内容");
                AreEqual(false, screen.IsShowing, "已揭开");

                // 两次 Show 必须复用同一层（蓝本 FluentDialogs 同款）：叠两层时 HideScreen
                // 只揭掉最外那层，宿主内容被压在剩下的遮罩下永久取不回。
                FluentLoadingScreen again = FluentLoadingScreen.Show(owner, "第一次");
                Grid layers2 = owner.Content as Grid;
                FluentLoadingScreen reuse = FluentLoadingScreen.Show(owner, "第二次");
                True(ReferenceEquals(again, reuse), "同窗口二次 Show 拿回同一个遮罩");
                AreEqual(2, layers2.Children.Count, "没有再叠一层");
                AreEqual("第二次", reuse.LoadingText, "文字按最后一次请求更新");
                reuse.HideScreen();
                True(ReferenceEquals(body, owner.Content), "一次收起即还原");

                owner.Content = "纯文本";
                FluentLoadingScreen textScreen = FluentLoadingScreen.Show(owner, "稍等");
                True(owner.Content is Grid, "非可视化内容被垫进 ContentControl");
                textScreen.HideScreen();
                AreEqual("纯文本", owner.Content, "还原回字符串本体");
                owner.Close();
            });

            Check("错误提供器：挂装饰、占提示，清除后逐项还原", delegate
            {
                var box = HostShownBox();
                int changed = 0;
                using (var provider = new FluentErrorProvider())
                {
                    provider.ErrorChanged += delegate { changed++; };
                    provider.SetError(box, "不能为空");
                    AreEqual("不能为空", provider.GetError(box), "取回错误文案");
                    AreEqual("不能为空", box.ToolTip, "文案挂到 ToolTip 上");
                    AreEqual(1, changed, "首次设置触发一次事件");

                    Adorner[] adorners = AdornerLayer.GetAdornerLayer(box).GetAdorners(box);
                    True(adorners != null && adorners.Length == 1, "只挂一层装饰");
                    var icon = FindByType(adorners[0], typeof(SymbolIcon), delegate { return true; }) as SymbolIcon;
                    True(icon != null, "装饰里带错误字形");
                    AreEqual(SymbolRegular.ErrorCircle24, icon.Symbol, "默认叉圈");
                    AreEqual(Visibility.Visible, icon.Visibility, "首次设置不闪");

                    provider.SetError(box, "不能为空");
                    AreEqual(1, changed, "同文案重复设置不再触发事件");

                    provider.SetError(box, "长度不够");
                    AreEqual(Visibility.Hidden, icon.Visibility, "换文案先隐藏图标开始闪");

                    provider.ClearError(box);
                    AreEqual(null, provider.GetError(box), "错误已清");
                    AreEqual(3, changed, "清除也算一次变化");
                    True(AdornerLayer.GetAdornerLayer(box).GetAdorners(box) == null, "装饰被拆掉");
                    True(box.ReadLocalValue(FrameworkElement.ToolTipProperty) == DependencyProperty.UnsetValue, "原本没设提示就还原成未设置");

                    bool threw = false;
                    try
                    {
                        provider.IconPadding = -1;
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        threw = true;
                    }

                    True(threw, "负的内边距直接拒绝");

                    var standalone = new FluentErrorProvider();
                    standalone.Dispose();
                    bool disposedThrew = false;
                    try
                    {
                        standalone.SetError(box, "已释放");
                    }
                    catch (ObjectDisposedException)
                    {
                        disposedThrew = true;
                    }

                    True(disposedThrew, "释放后调用抛 ObjectDisposedException");
                }
            });

            Check("错误提供器：闪烁策略切换与既有提示共存", delegate
            {
                var box = HostShownBox();
                box.ToolTip = "原有提示";
                box.ApplyTemplate();
                using (var provider = new FluentErrorProvider())
                {
                    provider.BlinkStyle = FluentErrorBlinkStyle.AlwaysBlink;
                    provider.SetError(box, "错误一");
                    var icon = FindByType(AdornerLayer.GetAdornerLayer(box).GetAdorners(box)[0], typeof(SymbolIcon), delegate { return true; }) as SymbolIcon;
                    AreEqual("错误一", box.ToolTip, "覆盖本地提示但保留原值");

                    Visibility first = icon.Visibility;
                    PumpDispatcher(FluentErrorProvider.BlinkIntervalMs + 150);
                    True(icon.Visibility != first, "常闪：图标按时钟翻转");

                    provider.BlinkStyle = FluentErrorBlinkStyle.NeverBlink;
                    provider.SetError(box, "错误二");
                    Visibility stopped = icon.Visibility;
                    PumpDispatcher(FluentErrorProvider.BlinkIntervalMs + 150);
                    AreEqual(stopped, icon.Visibility, "不闪：时钟已停");

                    provider.IconSymbol = SymbolRegular.Warning20;
                    provider.IconSize = 20;
                    AreEqual(SymbolRegular.Warning20, icon.Symbol, "字形可换");
                    AreEqual(20d, icon.FontSize, "字号可改");

                    provider.ClearErrors();
                    AreEqual("原有提示", box.ToolTip, "清除后回到用户自己的提示");
                    AreEqual(0, provider.ErrorCount, "错误数归零");
                }
            });

            Check("进度按钮：进度带按占比给宽，进度态吞掉点击", delegate
            {
                var button = new ClickProbeButton { Width = 160, Content = "下载" };
                HostShown(button);
                button.UpdateLayout();

                Border band = button.Template.FindName("PART_Progress", button) as Border;
                True(band != null, "外壳里预留了进度带");
                if (band == null)
                {
                    return;
                }

                AreEqual(Visibility.Collapsed, band.Visibility, "空闲态不画进度带");

                bool clicked = false;
                button.Click += delegate { clicked = true; };
                button.RaiseClick();
                True(clicked, "空闲态点击照常触发");

                button.ProgressValue = 25;
                button.UpdateLayout();
                AreEqual(Visibility.Visible, band.Visibility, "确定态设了值就画，不必先进进度态");
                double track = ((FrameworkElement)band.Parent).ActualWidth - 4;
                AreEqual(track * 0.25, band.Width, "四分之一进度即轨道四分之一宽，实际 " + band.Width);
                AreEqual(FluentProgressButton.DefaultProgressThickness, band.Height, "默认 3 DIP 粗");

                button.StartProgress();
                button.Increment(50);
                button.UpdateLayout();
                AreEqual(50d, button.ProgressValue, "开始进度会清零再累加");
                AreEqual(track * 0.5, band.Width);

                clicked = false;
                button.RaiseClick();
                AreEqual(false, clicked, "进度态屏蔽点击");

                button.ProgressValue = 1000;
                AreEqual(100d, button.ProgressValue, "超出总量即截断");
                AreEqual(track, band.Width, "满进度铺满轨道");

                button.ProgressMaximum = 200;
                AreEqual(0.5, button.Fraction, "抬高采样上限后占比重算");
                button.ProgressMaximum = 0;
                AreEqual(1d, button.ProgressMaximum, "非正总量按蓝本回落到 1");

                button.StopProgress();
                AreEqual(0d, button.ProgressValue, "停进度清零");
                AreEqual(Visibility.Collapsed, band.Visibility);

                button.ProgressStyle = FluentProgressStyle.Cyclic;
                button.StartProgress();
                button.UpdateLayout();
                AreEqual(track * FluentProgressButton.CyclicFraction, band.Width, "循环滑块占 34%");
                TranslateTransform glide = band.RenderTransform as TranslateTransform;
                True(glide != null, "循环态挂平移变换");
                if (glide == null)
                {
                    return;
                }

                double offset = glide.X;
                PumpDispatcher(250);
                True(!Equals(offset, glide.X), "滑块在推进：" + offset + " -> " + glide.X);

                button.StopProgress();
                True(band.RenderTransform == null, "停下即拆掉动画");

                button.Appearance = ControlAppearance.Primary;
                button.ProgressValue = 60;
                button.UpdateLayout();
                AreEqual(ApplicationThemeManager.Palette.TextOnAccentPrimary, ColorOf(band.Background), "主外观用反白文字色");

                button.Appearance = ControlAppearance.Secondary;
                button.UpdateLayout();
                AreEqual(ApplicationThemeManager.Palette.SystemAccentColorPrimary, ColorOf(band.Background), "次要外观改用强调色");
            });

            Check("步骤条：圆标取色随索引与状态，说明行可收起", delegate
            {
                // 宿主窗口会把内容居中，位图取样要按控件自身坐标，所以钉在左上角
                var bar = new FluentStepBar
                {
                    Width = 480,
                    Height = 92,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                bar.Steps.Add("准备");
                bar.Steps.Add("处理");
                bar.Steps.Add("完成");
                bar.Descriptions.Add("载入数据");
                bar.Descriptions.Add("逐项计算");
                HostShown(bar);
                bar.StepIndex = 1;
                bar.UpdateLayout();

                AreEqual(3, bar.Count, "步骤数即标题数");
                var auto = new FluentStepBar();
                for (int i = 0; i < 6; i++)
                {
                    auto.Steps.Add("步骤" + i);
                }

                auto.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                AreEqual(576.0, auto.DesiredSize.Width, "六步按每步 96 宽申请空间");
                AreEqual(FluentStepBar.PreferredHeight, auto.DesiredSize.Height);

                int stride;
                byte[] pixels = RenderPixels(bar, out stride);
                Color accent = ApplicationThemeManager.Palette.SystemAccentColorPrimary;

                // 布局全按控件实际尺寸推导，别把宿主窗口的宽高写死进断言
                double width = bar.ActualWidth;
                double first = width / (bar.Count * 2);
                double stride2 = (width - first * 2) / (bar.Count - 1);
                double centerY = FluentStepBar.MarkerSize / 2 + 4;
                double sampleY = centerY - 9;

                // 圆心让给编号，取上方 9 DIP：仍在 28 的圆内又避开字形
                AreEqual(accent.R, PixelAt(pixels, stride, first, sampleY).R, "已完成圆标走强调色");
                AreEqual(accent.G, PixelAt(pixels, stride, first + stride2, sampleY).G, "当前圆标同样");
                Color pending = PixelAt(pixels, stride, first + stride2 * 2, sampleY);
                True(pending.A > 0 && pending.A < 255, "未到达的圆标是半透明底，实际 alpha " + pending.A);
                AreEqual(accent.R, PixelAt(pixels, stride, first + stride2 * 0.5, centerY).R, "已走过的连线染成强调色");
                True(PixelAt(pixels, stride, first + stride2 * 1.5, centerY).A < 255, "未走到的连线仍是淡分隔色");

                int details = InkCount(pixels, stride, (int)first, (int)(width - first), (int)(bar.ActualHeight * 0.6), (int)(bar.ActualHeight - 2));
                True(details > 0, "说明行有落墨，共 " + details + " 点");
                bar.ShowDescriptions = false;
                bar.UpdateLayout();
                pixels = RenderPixels(bar, out stride);
                True(InkCount(pixels, stride, (int)first, (int)(width - first), (int)(bar.ActualHeight * 0.6), (int)(bar.ActualHeight - 2)) < details, "关掉说明行后下方墨点变少");
                bar.ShowDescriptions = true;

                bar.Status = FluentStepStatus.Error;
                bar.UpdateLayout();
                pixels = RenderPixels(bar, out stride);
                AreEqual(ApplicationThemeManager.Palette.SystemFillCritical.R, PixelAt(pixels, stride, first + stride2, sampleY).R, "失败态当前圆标转严重色");

                bar.Status = FluentStepStatus.Success;
                bar.UpdateLayout();
                pixels = RenderPixels(bar, out stride);
                AreEqual(accent.R, PixelAt(pixels, stride, first + stride2 * 2, sampleY).R, "整体成功时所有圆标连成一条强调色");
                bar.Status = FluentStepStatus.Progress;

                bar.Orientation = FluentStepBarOrientation.Vertical;
                bar.UpdateLayout();
                pixels = RenderPixels(bar, out stride);
                double height = bar.ActualHeight;
                double vFirst = height / (bar.Count * 2);
                double vStride = (height - vFirst * 2) / (bar.Count - 1);
                AreEqual(accent.R, PixelAt(pixels, stride, FluentStepBar.MarkerSize / 2 + 4, vFirst - 9).R, "竖排同样按索引上色");
                AreEqual(accent.G, PixelAt(pixels, stride, FluentStepBar.MarkerSize / 2 + 4, vFirst + vStride - 9).G, "竖排当前圆标也上色");

            });

            Check("任务栏进度：句柄未就绪时静默，状态下发不影响数值", delegate
            {
                var window = new Window { Width = 240, Height = 160, ShowInTaskbar = false };
                var progress = new FluentTaskbarProgress();
                AreEqual(TaskbarProgressState.None, progress.State, "默认不显示进度");
                AreEqual(100, progress.Total);

                progress.Window = window;
                progress.Value = -5;
                AreEqual(0, progress.Value, "负值夹到 0");
                progress.Total = 0;
                AreEqual(100, progress.Total, "非正总量回落到 100");
                progress.State = TaskbarProgressState.Normal;
                progress.Value = 40;
                progress.Apply();

                ShowOffscreen(window);
                True(FluentTaskbarProgress.IsSupported, "Windows 7 起提供任务栏进度接口");
                AreEqual(40, progress.Value, "补发不改数值");
                window.Close();
                AreEqual(TaskbarProgressState.None, progress.State, "窗口关闭后自动复位");

                progress.Window = null;
                progress.Dispose();
            });

            Check("时间刻度尺：选区吸附与夹取，键盘只挪活动边", delegate
            {
                // 位图取样按控件自身坐标，宿主窗口的居中会把偏移烘进渲染结果
                var bar = new FluentTimeBar
                {
                    Width = 420,
                    Height = 56,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(bar);

                int hits = 0;
                bar.SelectionChanged += delegate { hits++; };
                AreEqual(6.0, bar.SelectionStart, "默认选区 6-12");
                AreEqual(12.0, bar.SelectionEnd);
                AreEqual(6.0, bar.SelectionRange, "跨度即两端之差");

                bar.SelectionEnd = 12;
                AreEqual(0, hits, "赋同值不发事件");

                bar.SelectionStart = 6.1;
                AreEqual(6.0, bar.SelectionStart, "非步长整数倍吸附回 6");
                bar.SelectionStart = 6.4;
                AreEqual(6.5, bar.SelectionStart, "步长 0.25 时 6.4 吸附到 6.5");
                AreEqual(2, hits, "两次吸附各发一次事件");

                bar.SelectionEnd = 30;
                AreEqual(24.0, bar.SelectionEnd, "越过右端夹到 Maximum");
                bar.SelectionStart = 23;
                AreEqual(23.0, bar.SelectionStart, "起点可以贴着终点");
                bar.SelectionEnd = 10;
                AreEqual(10.0, bar.SelectionStart, "终点退到起点之前时起点跟着走");

                bar.Select(6, 12);
                bar.ShiftSelection(2);
                AreEqual(8.0, bar.SelectionStart, "整段平移保持长度");
                AreEqual(14.0, bar.SelectionEnd);

                bar.Minimum = 10;
                AreEqual(10.0, bar.SelectionStart, "区间收窄时起点被抬进新区间");
                bar.Maximum = 5;
                AreEqual(11.0, bar.Maximum, "上限不大于下限时自动撑开一格");
                AreEqual(11.0, bar.SelectionEnd, "终点跟着夹到新上限");

                bar.Minimum = 0;
                bar.Maximum = 24;
                bar.Select(6, 12);
                True(RaiseKey(bar, Key.Right), "方向键被控件吃掉");
                AreEqual(12.25, bar.SelectionEnd, "默认活动边是终点");
                RaiseKey(bar, Key.Left);
                AreEqual(12.0, bar.SelectionEnd);
                RaiseKey(bar, Key.Tab);
                RaiseKey(bar, Key.Right);
                AreEqual(6.25, bar.SelectionStart, "Tab 之后挪的是起点");
                RaiseKey(bar, Key.Home);
                AreEqual(0.0, bar.SelectionStart, "Home 把活动边推到下限");
                RaiseKey(bar, Key.End);
                AreEqual(24.0, bar.SelectionStart, "End 把活动边推到上限");
                AreEqual(24.0, bar.SelectionEnd, "起点越过终点时终点被拉平");

                bar.ReadOnly = true;
                RaiseKey(bar, Key.Left);
                AreEqual(24.0, bar.SelectionStart, "只读时键盘不再改动选区");
                bar.ReadOnly = false;
                bar.IsEnabled = false;
                RaiseKey(bar, Key.Right);
                AreEqual(24.0, bar.SelectionStart, "禁用时同样不响应");
                bar.IsEnabled = true;

                // 布局全按控件实际尺寸推导：轨道左右各留半个手柄，中线由标签高度决定
                bar.Select(6, 12);
                bar.UpdateLayout();
                int stride;
                byte[] pixels = RenderPixels(bar, out stride);
                Color accent = ApplicationThemeManager.Palette.SystemAccentColorPrimary;
                double centerY = (56 - 16 - FluentTimeBar.TrackHeight) / 2 + FluentTimeBar.TrackHeight / 2;
                double trackLeft = FluentTimeBar.HandleSize / 2;
                double trackRight = bar.ActualWidth - FluentTimeBar.HandleSize / 2;
                double startX = trackLeft + (6.0 / 24) * (trackRight - trackLeft);
                double endX = trackLeft + (12.0 / 24) * (trackRight - trackLeft);
                AreEqual(accent.R, PixelAt(pixels, stride, (startX + endX) / 2, centerY).R, "选区中段是强调色");
                Color idle = PixelAt(pixels, stride, startX - 40, centerY);
                True(idle.A > 0 && idle.A < 255, "选区外仍是半透明的强对比轨道，实际 alpha " + idle.A);
                True(InkCount(pixels, stride, 0, 48, 36, 48) > 0, "刻度标签有落墨");
                // 手柄会压到刻度带上，取样只取选区右侧那段空白
                True(InkCount(pixels, stride, 250, 412, 25, 28) > 0, "刻度线有落墨");

                bar.ShowLabels = false;
                bar.UpdateLayout();
                pixels = RenderPixels(bar, out stride);
                AreEqual(0, InkCount(pixels, stride, 0, 48, 40, 52), "收起标签后原处不再落墨");
                bar.ShowLabels = true;
                bar.TickInterval = 0;
                bar.UpdateLayout();
                pixels = RenderPixels(bar, out stride);
                AreEqual(0, InkCount(pixels, stride, 250, 412, 25, 28), "间隔为 0 时刻度线也不画");
            });

            Check("分页条：页码夹取与折叠，事件带出总量", delegate
            {
                var strip = new FluentPagination
                {
                    Width = 460,
                    Height = 38,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(strip);
                AreEqual(1, strip.PageCount, "没有数据也按一页算");
                AreEqual(1, strip.PageIndex);

                int hits = 0;
                int lastCount = 0;
                strip.PageIndexChanged += delegate(object sender, FluentPaginationEventArgs e)
                {
                    hits++;
                    lastCount = e.PageCount;
                };

                strip.DataCount = 95;
                strip.PageSize = 10;
                AreEqual(10, strip.PageCount, "95 条按 10 一页向上取整");
                strip.PageIndex = 999;
                AreEqual(10, strip.PageIndex, "越界页码夹到末页");
                strip.PageIndex = 0;
                AreEqual(1, strip.PageIndex, "小于 1 夹到首页");
                AreEqual(2, hits, "两次夹取各发一次事件");
                AreEqual(10, lastCount, "事件带出总页数");

                strip.GoNext();
                AreEqual(2, strip.PageIndex);
                strip.GoPrevious();
                AreEqual(1, strip.PageIndex);
                strip.GoPrevious();
                AreEqual(1, strip.PageIndex, "首页再往前不动");

                True(RaiseKey(strip, Key.End), "末页键被控件吃掉");
                AreEqual(10, strip.PageIndex);
                RaiseKey(strip, Key.Home);
                AreEqual(1, strip.PageIndex);

                strip.DataCount = 1000;
                strip.MaxPageButtons = 3;
                strip.PageIndex = 50;
                strip.UpdateLayout();
                int stride;
                byte[] pixels = RenderPixels(strip, out stride);
                Color accent = ApplicationThemeManager.Palette.SystemAccentColorPrimary;
                int chip = 0;
                for (int x = 0; x < strip.ActualWidth; x++)
                {
                    Color sample = PixelAt(pixels, stride, x, 19);
                    if (sample.A == 255 && sample.R == accent.R && sample.G == accent.G)
                    {
                        chip++;
                    }
                }

                True(chip > 8, "折叠后当前页仍是强调色底，共 " + chip + " 点");
                int summary = InkCount(pixels, stride, 0, 120, 8, 30);
                True(summary > 0, "摘要文字有落墨");
                strip.ShowSummary = false;
                strip.UpdateLayout();
                pixels = RenderPixels(strip, out stride);
                True(InkCount(pixels, stride, 0, 120, 8, 30) < summary, "收起摘要后左侧不再落墨");

                strip.ShowSummary = true;
                strip.DataCount = 0;
                AreEqual(1, strip.PageIndex, "清空数据回到首页");
            });

            Check("分页条：焦点框只剩自绘一圈，框架虚线框塞不进来", delegate
            {
                var strip = new FluentPagination
                {
                    Width = 460,
                    Height = 38,
                    DataCount = 120,
                    PageSize = 10,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(strip);

                // 宿主样式即使硬塞 FocusVisualStyle，也压不过构造期写下的本地 null
                var hostile = new Style(typeof(FluentPagination));
                hostile.Setters.Add(new Setter(Control.FocusVisualStyleProperty, new Style(typeof(Control))));
                strip.Style = hostile;
                AreEqual(null, strip.GetValue(Control.FocusVisualStyleProperty), "样式的 FocusVisualStyle 被本地值压住");

                Keyboard.Focus(strip);
                True(strip.IsKeyboardFocused, "分页条可被键盘聚焦");
                AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(strip);
                Adorner[] adorners = adornerLayer == null ? null : adornerLayer.GetAdorners(strip);
                AreEqual(adorners == null ? 0 : adorners.Length, 0, "聚焦后没有框架焦点 adorner");

                int stride;
                strip.UpdateLayout();
                byte[] focused = RenderPixels(strip, out stride);
                Color ring = ApplicationThemeManager.Palette.FocusStrokeOuter;
                AreEqual(0, RingInk(focused, stride, ring, 150, 455), "只给焦点不给按键时不落环（鼠标点选走的就是这条）");

                RaiseKey(strip, Key.Right);
                AreEqual(2, strip.PageIndex, "方向键翻到第 2 页");
                True(strip.IsKeyboardFocused, "按键后仍持有键盘焦点");
                strip.UpdateLayout();
                byte[] keyed = RenderPixels(strip, out stride);
                int band = DiffInk(focused, keyed, stride, 120, 455, 0, 5);
                True(band > 20, "键盘操作后按钮上方多出 " + band + " 点环的落墨");
            });

            Check("代码块：按语言分段着色，Text 与剪贴板都走 Code", delegate
            {
                bool dark = ApplicationThemeManager.EffectiveTheme == ApplicationTheme.Dark;
                var code = new FluentCodeBlock
                {
                    Width = 420,
                    Height = 120,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(code);

                code.Code = "public int Value = 42;";
                Color keyword = dark ? Color.FromRgb(0x56, 0x9C, 0xD5) : Color.FromRgb(0x00, 0x00, 0xFF);
                AreEqual(keyword, RunInk(code, "public"), "关键字按主题配色");
                AreEqual(dark ? Color.FromRgb(0xB5, 0xCE, 0xA8) : Color.FromRgb(0x09, 0x86, 0x1F), RunInk(code, "42"), "数字自成一段");

                code.Code = "<Grid Width=\"12\" />\n<TextBlock />";
                True(RunInk(code, "<Grid") == (dark ? Color.FromRgb(0x64, 0x95, 0xED) : Color.FromRgb(0x00, 0x8B, 0x8B)), "XAML 标签名独立成段");
                AreEqual(dark ? Color.FromRgb(0x9C, 0xDC, 0xFE) : Color.FromRgb(0xFF, 0x8C, 0x00), RunInk(code, "Width"), "特性名着色");
                AreEqual(dark ? Color.FromRgb(0xD2, 0x6F, 0x6F) : Color.FromRgb(0xA3, 0x15, 0x15), RunInk(code, "\"12\""), "字符串着色");
                True(FindRun(code, "<TextBlock") != null, "换行后的第二个标签也切了出来");

                code.CodeLanguage = SyntaxLanguage.Plain;
                Color plain = dark ? Color.FromRgb(0x9C, 0xDC, 0xFE) : Color.FromRgb(0x64, 0x95, 0xED);
                int colored = 0;
                foreach (Inline inline in ((Paragraph)code.Document.Blocks.FirstBlock).Inlines)
                {
                    var run = inline as Run;
                    if (run != null && ColorOf(run.Foreground) != plain)
                    {
                        colored++;
                    }
                }

                AreEqual(0, colored, "Plain 模式一段都不染");
                code.CodeLanguage = SyntaxLanguage.Autodetect;

                code.Text = "int x = 1;";
                AreEqual("int x = 1;", code.Code, "Text 读写都落到 Code");
                AreEqual(plain, RunInk(code, " x = "), "普通标识符保持默认色");
                AreEqual(dark ? Color.FromRgb(0xB5, 0xCE, 0xA8) : Color.FromRgb(0x09, 0x86, 0x1F), RunInk(code, "1"), "数字独立成段");
                True(FindRun(code, "int") != null, "赋值 Text 也会重新着色");

                code.CopySourceToClipboard();
                AreEqual(code.Code, ClipboardText(), "复制走源码");

                ApplicationThemeManager.Apply(dark ? ApplicationTheme.Light : ApplicationTheme.Dark);
                AreEqual(dark ? Color.FromRgb(0x00, 0x00, 0xFF) : Color.FromRgb(0x56, 0x9C, 0xD5), RunInk(code, "int"), "换主题后重新着色");
                ApplicationThemeManager.Apply(dark ? ApplicationTheme.Dark : ApplicationTheme.Light);
            });

            Check("滑块：量程决定自动步长，滚轮走三个小步", delegate
            {
                FluentSlider slider = Host(new FluentSlider { Width = 200, Height = 32 });
                AreEqual(0.0, slider.Minimum, "默认从 0 起");
                AreEqual(100.0, slider.Maximum, "默认到 100 止");
                AreEqual(1.0, slider.SmallChange, "自动步长取量程的 1%");
                True(slider.IsMoveToPointEnabled, "默认点哪儿就走到哪儿");
                AreEqual(TickPlacement.BottomRight, slider.TickPlacement, "默认把刻度摆在下方");

                slider.Maximum = 1000;
                AreEqual(10.0, slider.SmallChange, "量程变了步长跟着变");
                slider.SmallChange = 3;
                slider.Maximum = 100;
                AreEqual(3.0, slider.SmallChange, "显式设过步长后不再跟随量程");

                slider.Value = 200;
                AreEqual(100.0, slider.Value, "越界值由原生 RangeBase 夹住");
                slider.Value = 50;

                int hits = 0;
                slider.ValueChanged += delegate { hits++; };
                RaiseWheel(slider, 120);
                AreEqual(53.0, slider.Value, "滚轮向上走三个小步");
                RaiseWheel(slider, -120);
                AreEqual(50.0, slider.Value, "向下再退回来");
                AreEqual(2, hits, "两次滚轮各发一次变化");

                slider.IsEnabled = false;
                RaiseWheel(slider, 120);
                AreEqual(50.0, slider.Value, "禁用时滚轮不再改动");
                slider.IsEnabled = true;

                True(slider.Template.FindName("PART_Track", slider) is Track, "模板里挂着 PART_Track");
                Thumb thumb = (Thumb)slider.Template.FindName("Thumb", slider);
                AreEqual(FluentSlider.ThumbSize, thumb.Width, "手柄直径与 WinformUi 对齐");

                TickBar ticks = (TickBar)slider.Template.FindName("BottomTicks", slider);
                AreEqual(Visibility.Collapsed, ticks.Visibility, "间隔为 0 时不摆刻度");
                slider.TickFrequency = 10;
                slider.UpdateLayout();
                AreEqual(Visibility.Visible, ticks.Visibility, "给了间隔就露出刻度");

                slider.Orientation = Orientation.Vertical;
                True(slider.ApplyTemplate(), "换方向后重新套用模板");
                True(slider.Template.FindName("PART_Track", slider) is Track, "竖向模板同样有 PART_Track");
                AreEqual(200.0, slider.MinHeight, "竖过来后默认高换成 200");

                // 竖向的 0 在下方：值越大手柄越靠上，模板里多设方向翻转会把这条轴倒过来
                var up = new FluentSlider
                {
                    Width = 32,
                    Height = 200,
                    Value = 60,
                    Orientation = Orientation.Vertical,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(up);
                up.UpdateLayout();
                Track upTrack = (Track)up.Template.FindName("PART_Track", up);
                double thumbY = upTrack.Thumb.TransformToVisual(upTrack).Transform(new Point(0, 0)).Y;
                True(thumbY < upTrack.ActualHeight / 2, "值 60 的手柄落在上半段，实际 Y=" + thumbY);
            });

            Check("区间滑块：两端互相顶住，Tab 换活动手柄", delegate
            {
                // 位图取样按控件自身坐标，宿主窗口的居中会把偏移烘进渲染结果
                var range = new FluentRangeSlider
                {
                    Width = 220,
                    Height = 32,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(range);

                int hits = 0;
                range.ValueChanged += delegate { hits++; };
                AreEqual(25.0, range.LowerValue, "默认区间 25-75");
                AreEqual(75.0, range.UpperValue);
                AreEqual(50.0, range.Range, "跨度即两端之差");

                range.LowerValue = 80;
                AreEqual(75.0, range.LowerValue, "起点顶到终点就停住");
                range.UpperValue = 10;
                AreEqual(75.0, range.UpperValue, "终点退到起点之前被弹回");
                AreEqual(2, hits, "两次夹取各发一次事件");

                range.Select(20, 60);
                range.Minimum = 50;
                AreEqual(50.0, range.LowerValue, "下限抬高时起点跟着进来");
                AreEqual(60.0, range.UpperValue, "终点还在新区间内就不动");
                range.Maximum = 55;
                AreEqual(55.0, range.UpperValue, "上限压低时终点被夹住");
                range.Minimum = 100;
                AreEqual(100.0, range.LowerValue, "下限越过终点时两端一起贴到下限");
                AreEqual(100.0, range.UpperValue, "终点不再留在后面");

                range.Minimum = 0;
                range.Maximum = 100;
                range.Select(25, 75);
                AreEqual(1, range.ActiveThumb, "默认活动手柄是前一个");
                True(RaiseKey(range, Key.Right), "方向键被控件吃掉");
                AreEqual(26.0, range.LowerValue, "键盘步长取量程的 1%");

                RaiseKey(range, Key.Tab);
                AreEqual(2, range.ActiveThumb, "Tab 换到后一个手柄");
                RaiseKey(range, Key.Right);
                AreEqual(76.0, range.UpperValue, "换完手柄后挪的是终点");
                RaiseKey(range, Key.Home);
                AreEqual(26.0, range.UpperValue, "Home 把后手柄拉回下限，但被前手柄顶住");

                range.ActiveThumb = 7;
                AreEqual(1, range.ActiveThumb, "越界的手柄序号归一");

                range.IsEnabled = false;
                range.ActiveThumb = 2;
                RaiseKey(range, Key.Right);
                AreEqual(26.0, range.UpperValue, "禁用时键盘不再改动");
                range.IsEnabled = true;

                // 轨道左右各留半个手柄，中线就是控件高度的一半
                range.Select(25, 75);
                range.TickFrequency = 10;
                range.UpdateLayout();
                int stride;
                byte[] pixels = RenderPixels(range, out stride);
                Color accent = ApplicationThemeManager.Palette.SystemAccentColorPrimary;
                double centerY = 32 / 2;
                double trackLeft = FluentRangeSlider.ThumbSize / 2;
                double trackRight = range.ActualWidth - FluentRangeSlider.ThumbSize / 2;
                double lowerX = trackLeft + 0.25 * (trackRight - trackLeft);
                double upperX = trackLeft + 0.75 * (trackRight - trackLeft);
                AreEqual(accent.R, PixelAt(pixels, stride, (lowerX + upperX) / 2, centerY).R, "两手柄之间是强调色");
                Color idle = PixelAt(pixels, stride, lowerX - 30, centerY);
                True(idle.A > 0 && idle.A < 255, "区间外仍是半透明的强对比轨道，实际 alpha " + idle.A);
                AreEqual(255, PixelAt(pixels, stride, lowerX, centerY).A, "手柄是实心不透明的");
                True(InkCount(pixels, stride, 30, 200, 28, 31) > 0, "刻度线有落墨");

                range.TickFrequency = 0;
                range.UpdateLayout();
                pixels = RenderPixels(range, out stride);
                AreEqual(0, InkCount(pixels, stride, 30, 200, 28, 31), "间隔为 0 时刻度线也不画");
            });

            Check("菜单：按角色换模板，勾选与图标位互斥", delegate
            {
                var bar = new FluentMenu();
                var file = new FluentMenuItem { Header = "文件" };
                var fresh = new FluentMenuItem { Header = "新建", InputGestureText = "Ctrl+N" };
                var save = new FluentMenuItem { Header = "保存", IsChecked = true };
                file.Items.Add(fresh);
                file.Items.Add(new FluentSeparator());
                file.Items.Add(save);
                bar.Items.Add(file);
                HostShown(bar);
                PumpDispatcher(60);

                AreEqual(MenuItemRole.TopLevelHeader, file.Role, "菜单条上带子菜单的项是顶层表头");
                AreEqual(0.0, file.MinHeight, "顶层项不强制 32 行高");
                True(file.Template.FindName("IconColumn", file) == null, "顶层模板没有图标列");

                file.IsSubmenuOpen = true;
                PumpDispatcher(150);
                Popup submenu = (Popup)file.Template.FindName("PART_Popup", file);
                // 同右键菜单：宿主窗口被后续 HostShown 抢走激活时浮层会自行收起，重开一次再断言
                if (submenu != null && !submenu.IsOpen)
                {
                    PumpDispatcher(60);
                    file.IsSubmenuOpen = true;
                    PumpDispatcher(150);
                }
                True(submenu != null && submenu.IsOpen, "子菜单浮层已打开");

                var created = (FluentMenuItem)FindByType(submenu.Child, typeof(FluentMenuItem), delegate
                {
                    return !ReferenceEquals(submenu.Child, null);
                });
                True(created != null, "下拉里生成了菜单项");
                AreEqual(MenuItemRole.SubmenuItem, created.Role, "下拉项走子菜单角色");
                AreEqual(FluentMenuItem.ItemHeight, created.MinHeight, "下拉项行高 32");

                Border iconColumn = (Border)created.Template.FindName("IconColumn", created);
                AreEqual(Visibility.Collapsed, iconColumn.Visibility, "没有图标时让出图标位");
                TextBlock gesture = (TextBlock)created.Template.FindName("Gesture", created);
                AreEqual("Ctrl+N", gesture.Text, "快捷键提示取自 InputGestureText");

                var checkedItem = (FluentMenuItem)file.Items[2];
                True(checkedItem.IsLoaded, "第三项也已生成");
                TextBlock checkGlyph = (TextBlock)checkedItem.Template.FindName("CheckGlyph", checkedItem);
                AreEqual(Visibility.Visible, checkGlyph.Visibility, "勾选项显示对勾");
                AreEqual(Visibility.Visible, ((Border)checkedItem.Template.FindName("IconColumn", checkedItem)).Visibility, "勾选位不会被图标列收起挤掉");
                AreEqual(ApplicationThemeManager.Palette.SystemAccentColorPrimary, ColorOf(checkGlyph.Foreground), "对勾用强调色");

                // 浮层里的隐式样式会被主题样式压过，容器生成时显式套样式才压得住
                FluentSeparator line = (FluentSeparator)file.Items[1];
                True(line.IsLoaded, "分隔线也生成了");
                AreEqual(new Thickness(8, 4, 8, 4), line.Margin, "分隔线左右各收 8");
                AreEqual(ApplicationThemeManager.Palette.DividerStrokeDefault, ColorOf(line.Background), "分隔线用默认分隔色");


                Border submenuSurface = (Border)file.Template.FindName("PopupSurface", file);
                AreEqual(ApplicationThemeManager.Palette.AcrylicBackgroundFillDefault, ColorOf(submenuSurface.Background), "浮层是亚克力底");
                AreEqual(ApplicationThemeManager.Palette.SurfaceStrokeFlyout, ColorOf(submenuSurface.BorderBrush), "浮层描边用飞行描边");

                file.IsSubmenuOpen = false;

                var anchor = new FluentButton { Content = "锚点" };
                HostShown(anchor);
                var popup = new FluentContextMenu
                {
                    PlacementTarget = anchor,
                    Items =
                    {
                        new FluentMenuItem { Header = "复制" },
                        new FluentMenuItem { Header = "禁用项", IsEnabled = false }
                    }
                };
                popup.IsOpen = true;
                PumpDispatcher(150);
                // 离屏宿主刚被下一个 HostShown 抢走激活时，浮层会按「失焦即关」自己收起；重开一次再断言，
                // 免得把这条时序抖动算成 IsOpen 的缺陷。
                if (!popup.IsOpen)
                {
                    PumpDispatcher(60);
                    popup.IsOpen = true;
                    PumpDispatcher(150);
                }
                True(popup.IsOpen, "右键菜单已打开");
                Border contextSurface = (Border)popup.Template.FindName("PopupSurface", popup);
                AreEqual(ApplicationThemeManager.Palette.AcrylicBackgroundFillDefault, ColorOf(contextSurface.Background), "右键菜单同款浮层底");
                var disabledItem = (FluentMenuItem)FindByType(popup, typeof(FluentMenuItem), delegate(DependencyObject d)
                {
                    return !((MenuItem)d).IsEnabled;
                });
                True(disabledItem != null, "禁用项已生成");
                AreEqual(ApplicationThemeManager.Palette.TextFillDisabled, ColorOf(disabledItem.Foreground), "禁用项文字转灰");
                popup.IsOpen = false;
                PumpDispatcher(60);
            });

            Check("搜索框：回车与停顿建议各发一次，Esc 清空", delegate
            {
                var search = new FluentSearchBar
                {
                    Width = 280,
                    Text = "wpf",
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(search);

                int invoked = 0;
                string keyword = null;
                int cleared = 0;
                search.SearchInvoked += delegate(object s, FluentSearchEventArgs e)
                {
                    invoked++;
                    keyword = e.Keyword;
                };
                search.SearchCleared += delegate { cleared++; };

                AreEqual(UiText.Get("Search"), search.PlaceholderText, "默认占位文字随宿主 UI 文化取词");
                True(search.Icon is SymbolIcon, "默认前导图标是符号图标");
                AreEqual(FluentSearchMode.EnterKey, search.SearchMode);
                AreEqual(300, search.SuggestDelay, "默认建议停顿 300ms");

                Button clearButton = (Button)search.Template.FindName("PART_ClearButton", search);
                True(clearButton != null, "模板里有清除按钮");
                AreEqual(Visibility.Visible, clearButton.Visibility, "有内容时清除按钮露面");
                search.ShowClearButton = false;
                search.UpdateLayout();
                AreEqual(Visibility.Collapsed, clearButton.Visibility, "关掉开关后不再显示");
                search.ShowClearButton = true;

                // 建议模式只认停顿，回车不该重复发
                search.SearchMode = FluentSearchMode.Suggest;
                True(!RaiseKey(search, Key.Enter), "建议模式下回车不归控件管");
                AreEqual(0, invoked, "建议模式下回车不触发");

                search.Text = "wpf ui";
                PumpDispatcher(420);
                AreEqual(1, invoked, "停顿后自动发一条建议");
                AreEqual("wpf ui", keyword, "事件带出关键词");

                search.Text = "abc";
                search.Text = "abcd";
                AreEqual(1, invoked, "连续改动不会叠出多条建议");
                PumpDispatcher(420);
                AreEqual(2, invoked, "最后一次改动仍然会发");
                AreEqual("abcd", keyword);

                search.SearchMode = FluentSearchMode.EnterKey;
                search.Text = "wpf";
                AreEqual(2, invoked, "切回回车模式后输入不再自动发");
                RaiseKey(search, Key.Enter);
                AreEqual(3, invoked, "回车触发一次");
                AreEqual("wpf", keyword);

                RaiseKey(search, Key.Escape);
                AreEqual(string.Empty, search.Text, "Esc 清空内容");
                AreEqual(1, cleared, "清空发一次 SearchCleared");

                search.Text = "x";
                search.ClearText();
                AreEqual(string.Empty, search.Text, "ClearText 同样清空");
                AreEqual(2, cleared);

                search.SuggestDelay = 10;
                AreEqual(FluentSearchBar.MinSuggestDelay, search.SuggestDelay, "建议延迟有下限");
            });

            Check("月历：首选尺寸 280×276，显示月只保留到月", delegate
            {
                FluentCalendar calendar = Host(new FluentCalendar());
                calendar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                AreEqual(280d, calendar.DesiredSize.Width, "无约束时取首选宽");
                AreEqual(276d, calendar.DesiredSize.Height, "六行格子刚好铺满，不留 WinformUi 那 16 空高");

                calendar.DisplayMonth = new DateTime(2026, 5, 20);
                AreEqual(new DateTime(2026, 5, 1), calendar.DisplayMonth, "显示月归一到当月 1 号");

                int changed = 0;
                calendar.DisplayMonthChanged += delegate { changed++; };
                calendar.GoToNextMonth();
                AreEqual(new DateTime(2026, 6, 1), calendar.DisplayMonth);
                calendar.GoToPreviousMonth();
                calendar.GoToPreviousMonth();
                AreEqual(new DateTime(2026, 4, 1), calendar.DisplayMonth, "连续翻月");
                AreEqual(3, changed, "每次翻月都广播一次");

                calendar.SelectedDate = new DateTime(2026, 12, 25);
                AreEqual(new DateTime(2026, 12, 1), calendar.DisplayMonth, "选中跨月日期时视图跟过去");
                calendar.GoToToday();
                AreEqual(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), calendar.DisplayMonth, "回到今天落在当月 1 号");
                calendar.SelectedDate = null;
                AreEqual(null, calendar.SelectedDate, "允许清空选中");
            });

            Check("月历：选中铺强调色圆角块、今天画强调色实心圆", delegate
            {
                var calendar = new FluentCalendar { Width = 280, Height = 276 };
                HostShown(calendar);
                DateTime today = DateTime.Today;

                // 落位由「每周第一天」决定，不钉死就没法预测选中块画在哪一列，也就没法数块
                calendar.FirstDayOfWeek = DayOfWeek.Monday;
                int otherDay = 1;
                for (int d = 1; d <= 28; d++)
                {
                    if (d != today.Day && new DateTime(today.Year, today.Month, d).DayOfWeek == DayOfWeek.Wednesday)
                    {
                        otherDay = d;
                        break;
                    }
                }

                calendar.SelectedDate = new DateTime(today.Year, today.Month, otherDay);
                PumpLoaded();

                int stride;
                byte[] pixels = RenderPixels(calendar, out stride);
                Color accent = ApplicationThemeManager.Palette.SystemAccentColorPrimary;
                List<Rect> blobs = AccentBlobs(pixels, stride, accent);

                AreEqual(2, blobs.Count, "强调色块只有今天与选中两处");
                double round = FillRatio(pixels, stride, accent, blobs[0]);
                double square = FillRatio(pixels, stride, accent, blobs[1]);
                True(blobs[0].Width != blobs[1].Width || blobs[0].Height != blobs[1].Height
                    || Math.Abs(round - square) > 0.02, "两块形状不同：" + blobs[0] + "/" + blobs[1]);
                True(Math.Min(round, square) < 0.86 && Math.Max(round, square) > 0.88,
                    "一处是圆（约 78% 填充），一处是圆角块（近乎满填充）：" + round.ToString("0.00") + "/" + square.ToString("0.00"));
                True(blobs[0].Width <= 36 && blobs[1].Width <= 36, "两块都只占一格");

                calendar.SelectedDate = null;
                PumpLoaded();
                blobs = AccentBlobs(RenderPixels(calendar, out stride), stride, accent);
                AreEqual(1, blobs.Count, "取消选中后只剩今天一个圆");
            });

            Check("月历：容器再宽也只长到上限，多出的宽度用来居中", delegate
            {
                var wide = new FluentCalendar();
                wide.Measure(new Size(900, 600));
                wide.Arrange(new Rect(0, 0, 900, 600));

                double cellWidth = (double)typeof(FluentCalendar).GetProperty("CellWidth", PrivateInstance).GetValue(wide, null);
                AreEqual(44d, cellWidth, "单元格调宽封顶 44");
                double cellHeight = (double)typeof(FluentCalendar).GetProperty("CellHeight", PrivateInstance).GetValue(wide, null);
                True(cellHeight <= 40, "单元格调高封顶 40：" + cellHeight);

                double gridLeft = (double)typeof(FluentCalendar).GetProperty("GridLeft", PrivateInstance).GetValue(wide, null);
                AreEqual(8 + (900 - 16 - 44 * 7) / 2, gridLeft, "多余宽度让给左右留白，网格居中");

                System.Reflection.MethodInfo cellIndex = typeof(FluentCalendar).GetMethod("CellIndexAt", PrivateInstance);
                int center = (int)cellIndex.Invoke(wide, new object[] { new Point(450, 300) });
                True(center >= 0 && center < 42, "正中心仍落在某个日期格里：" + center);
                int blank = (int)cellIndex.Invoke(wide, new object[] { new Point(20, 300) });
                AreEqual(-1, blank, "居中留出来的左侧留白不再命中日期");
            });

            Check("月历：点标题按日→年→月→日循环，箭头步长按档位取", delegate
            {
                var calendar = LaidOutCalendar();
                calendar.DisplayMonth = new DateTime(2026, 12, 1);
                AreEqual(FluentCalendarView.Day, calendar.View, "默认落在日态");

                int titleHit = (int)typeof(FluentCalendar).GetMethod("HeaderHitAt", PrivateInstance)
                    .Invoke(calendar, new object[] { CalendarTitleCenter(calendar) });
                AreEqual(3, titleHit, "标题自己有命中区（表头第 3 档）");

                ClickCalendar(calendar, CalendarTitleCenter(calendar));
                AreEqual(FluentCalendarView.Year, calendar.View, "日态点标题进年态");
                ClickCalendar(calendar, CalendarTitleCenter(calendar));
                AreEqual(FluentCalendarView.Month, calendar.View, "年态点标题进月态");
                ClickCalendar(calendar, CalendarTitleCenter(calendar));
                AreEqual(FluentCalendarView.Day, calendar.View, "月态点标题回日态，一圈闭合");

                ClickCalendar(calendar, CalendarArrowCenter(calendar, 1, false));
                AreEqual(new DateTime(2027, 1, 1), calendar.DisplayMonth, "日态单箭头从 12 月翻到次年 1 月");

                calendar.View = FluentCalendarView.Month;
                ClickCalendar(calendar, CalendarArrowCenter(calendar, 1, false));
                AreEqual(new DateTime(2028, 1, 1), calendar.DisplayMonth, "月态单箭头翻一年");

                calendar.View = FluentCalendarView.Year;
                ClickCalendar(calendar, CalendarArrowCenter(calendar, -1, false));
                AreEqual(new DateTime(2016, 1, 1), calendar.DisplayMonth, "年态单箭头往回翻一页（12 年）");
            });

            Check("月历：日态那对双箭头翻年，与 GoToPreviousYear / GoToNextYear 同一步", delegate
            {
                var calendar = LaidOutCalendar();
                calendar.DisplayMonth = new DateTime(2026, 12, 1);
                ClickCalendar(calendar, CalendarArrowCenter(calendar, -1, true));
                AreEqual(new DateTime(2025, 12, 1), calendar.DisplayMonth, "« 退一年且月份不动");
                ClickCalendar(calendar, CalendarArrowCenter(calendar, 1, true));
                AreEqual(new DateTime(2026, 12, 1), calendar.DisplayMonth, "» 进一年");

                calendar.GoToPreviousYear();
                AreEqual(new DateTime(2025, 12, 1), calendar.DisplayMonth, "GoToPreviousYear 与箭头同一步");
                calendar.GoToNextYear();
                AreEqual(new DateTime(2026, 12, 1), calendar.DisplayMonth, "GoToNextYear 与箭头同一步");
                calendar.GoToToday();
                AreEqual(FluentCalendarView.Day, calendar.View, "回到今天顺带回日态");

                calendar.View = FluentCalendarView.Year;
                AreEqual(Rect.Empty, CalendarHeaderRect(calendar, "PrevYearRect"), "年态不铺双箭头，命中区即空");
                AreEqual(Rect.Empty, CalendarHeaderRect(calendar, "NextYearRect"), "月态同理，右箭头也不铺");
            });

            Check("月历：年态一屏 12 年铺在 280×276 内，页起始按 12 对齐", delegate
            {
                var calendar = LaidOutCalendar();
                calendar.DisplayMonth = new DateTime(2026, 5, 1);
                calendar.View = FluentCalendarView.Year;

                AreEqual(4, (int)typeof(FluentCalendar).GetProperty("GridColumns", PrivateInstance).GetValue(calendar, null), "年态四列");
                AreEqual(3, (int)typeof(FluentCalendar).GetProperty("GridRowCount", PrivateInstance).GetValue(calendar, null), "年态三行");
                int cells = (int)typeof(FluentCalendar).GetProperty("CellCount", PrivateInstance).GetValue(calendar, null);
                AreEqual(12, cells, "年态一屏 12 格");

                System.Reflection.PropertyInfo pageStart = typeof(FluentCalendar).GetProperty("YearPageStart", PrivateInstance);
                AreEqual(2016, (int)pageStart.GetValue(calendar, null), "2026 所在那页从 12 的整倍数起");

                for (int i = 0; i < cells; i++)
                {
                    Rect cell = (Rect)typeof(FluentCalendar).GetMethod("CellRect", PrivateInstance).Invoke(calendar, new object[] { i });
                    True(cell.X >= 8 && cell.Right <= 272 && cell.Y >= 8 && cell.Bottom <= 268, "第 " + i + " 格不越框：" + cell);
                }

                int center = (int)typeof(FluentCalendar).GetMethod("CellIndexAt", PrivateInstance)
                    .Invoke(calendar, new object[] { new Point(140, 138) });
                True(center >= 0 && center < cells, "画面正中仍落在某个年份格里：" + center);

                ClickCalendar(calendar, CalendarArrowCenter(calendar, 1, false));
                AreEqual(2028, (int)pageStart.GetValue(calendar, null), "翻一页正好推进 12 年，不重不漏");
            });

            Check("月历：选年选月只翻视图，点到日格才广播 DateSelected", delegate
            {
                var calendar = LaidOutCalendar();
                calendar.FirstDayOfWeek = DayOfWeek.Monday;
                calendar.DisplayMonth = new DateTime(2026, 12, 1);
                int raised = 0;
                calendar.DateSelected += delegate { raised++; };

                calendar.View = FluentCalendarView.Year;
                ClickCalendar(calendar, CalendarCellCenter(calendar, 0));
                AreEqual(FluentCalendarView.Month, calendar.View, "点年份格进月态");
                AreEqual(new DateTime(2016, 12, 1), calendar.DisplayMonth, "选年保留原月份");
                AreEqual(0, raised, "选年不算选中日期");

                ClickCalendar(calendar, CalendarCellCenter(calendar, 9));
                AreEqual(FluentCalendarView.Day, calendar.View, "点月份格回日态");
                AreEqual(new DateTime(2016, 10, 1), calendar.DisplayMonth, "月份按格子序号落位");
                AreEqual(0, raised, "选月也不算选中日期");

                ClickCalendar(calendar, CalendarCellCenter(calendar, 14));
                AreEqual(new DateTime(2016, 10, 10), calendar.SelectedDate, "日态第 14 格即 10 月 10 日");
                AreEqual(1, raised, "点到日格才广播一次");
            });

            Check("日历框：年态月态不收浮层，选到日才回填并收起", delegate
            {
                var pick = new FluentCalendarDatePicker { Width = 200, Height = 32 };
                HostShown(pick);
                RaiseKey(pick, Key.Space);
                Popup flyout = PickerPopup(pick);
                var inner = (FluentCalendar)FindByType(flyout.Child, typeof(FluentCalendar), delegate { return true; });
                inner.FirstDayOfWeek = DayOfWeek.Monday;
                inner.UpdateLayout();
                PumpLoaded();
                True(inner.ActualWidth >= 280, "浮层里的月历已排版：" + inner.ActualWidth);

                int picked = 0;
                pick.DateSelected += delegate { picked++; };

                ClickCalendar(inner, CalendarTitleCenter(inner));
                AreEqual(FluentCalendarView.Year, inner.View, "浮层里点标题进年态");
                ClickCalendar(inner, CalendarCellCenter(inner, 0));
                True(pick.IsDropDownOpen, "选完年浮层不收");
                ClickCalendar(inner, CalendarCellCenter(inner, 9));
                True(pick.IsDropDownOpen, "选完月浮层仍不收");
                AreEqual(0, picked, "年与月都不回写壳子");

                ClickCalendar(inner, CalendarCellCenter(inner, 14));
                AreEqual(new DateTime(2016, 10, 10), pick.SelectedDate, "选到日才回写");
                AreEqual(1, picked, "回写广播一次");
                True(!pick.IsDropDownOpen, "选完日自动收起");
            });

            Check("日期时间一体面板：默认今天、时分文本两位补零", delegate
            {
                var pick = new FluentCalendarWithClock();
                HostShown(pick);

                AreEqual(DateTime.Today, pick.SelectedDateTime.Date, "默认落在今天");
                AreEqual("00", pick.HourText, "默认时刻是零点整，时字段补零");
                AreEqual("00", pick.MinuteText, "默认时刻是零点整，分字段补零");
                AreEqual(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), pick.VisibleMonth, "可见月就是当月");
            });

            Check("日期时间一体面板：模板接通后月历与表盘都跟随选中", delegate
            {
                var pick = new FluentCalendarWithClock();
                HostShown(pick);
                var clock = (FluentClock)FindByType(pick, typeof(FluentClock), delegate(DependencyObject d) { return true; });
                var calendar = (FluentCalendar)FindByType(pick, typeof(FluentCalendar), delegate(DependencyObject d) { return true; });
                True(clock != null, "模板里挂了 PART_Clock");
                True(calendar != null, "模板里挂了 PART_Calendar");

                pick.SelectedDateTime = new DateTime(2026, 5, 10, 7, 30, 0);
                PumpLoaded();

                AreEqual("07", pick.HourText, "时字段补零显示");
                AreEqual("30", pick.MinuteText, "分字段补零显示");
                if (calendar != null)
                {
                    AreEqual(new DateTime(2026, 5, 1), calendar.DisplayMonth, "月历跟到选中月");
                    AreEqual(new DateTime(2026, 5, 10), calendar.SelectedDate, "月历选中同步");
                }

                if (clock != null)
                {
                    AreEqual(new DateTime(2026, 5, 10, 7, 30, 0), clock.Time, "表盘指向选中时刻");
                    AreEqual(false, clock.UseSystemTime, "SelectTimeOnConfirm 为真时表盘不跟系统时钟");
                }
            });

            Check("日期时间一体面板：越界日期收敛，边界收窄后折回", delegate
            {
                var pick = new FluentCalendarWithClock();
                HostShown(pick);
                pick.MinDate = new DateTime(2026, 3, 1);
                pick.MaxDate = new DateTime(2026, 3, 31);

                pick.SelectedDateTime = new DateTime(2026, 1, 5, 9, 0, 0);
                AreEqual(new DateTime(2026, 3, 1, 9, 0, 0), pick.SelectedDateTime, "早于最小日只把日期抬到边界，时间原样留着");

                pick.SelectedDateTime = new DateTime(2026, 6, 20, 18, 45, 0);
                AreEqual(new DateTime(2026, 3, 31, 18, 45, 0), pick.SelectedDateTime, "晚于最大日压回边界日");

                int raised = 0;
                pick.SelectedDateTimeChanged += delegate { raised++; };
                pick.MaxDate = new DateTime(2026, 3, 15);
                AreEqual(new DateTime(2026, 3, 15, 18, 45, 0), pick.SelectedDateTime, "边界收窄后选中日折回界内");
                True(raised >= 1, "折回时抛一次变化");
            });

            Check("日期时间一体面板：时间进位跨日被夹住，翻月止于边界", delegate
            {
                var pick = new FluentCalendarWithClock();
                HostShown(pick);
                pick.MinDate = new DateTime(2026, 1, 1);
                pick.MaxDate = new DateTime(2026, 12, 31);
                pick.SelectedDateTime = new DateTime(2026, 12, 31, 23, 30, 0);

                pick.AddHours(1);
                AreEqual(new DateTime(2026, 12, 31, 0, 30, 0), pick.SelectedDateTime, "跨到界外那天时把日拉回、时刻留步进结果");

                pick.AddMinutes(-31);
                AreEqual(new DateTime(2026, 12, 30, 23, 59, 0), pick.SelectedDateTime, "分钟退位连着跨日");

                AreEqual(new DateTime(2026, 12, 1), pick.VisibleMonth, "可见月跟到选中月");
                pick.NextMonth();
                AreEqual(new DateTime(2026, 12, 1), pick.VisibleMonth, "整月都在界外时不翻月");

                pick.SelectedDateTime = new DateTime(2026, 1, 10, 8, 0, 0);
                pick.PreviousMonth();
                AreEqual(new DateTime(2026, 1, 1), pick.VisibleMonth, "往前也止于最小日所在月");
            });

            Check("日期时间一体面板：只有当前字段画一圈强调色描边", delegate
            {
                var pick = new FluentCalendarWithClock { Width = 460, Height = 320 };
                HostShown(pick);
                var hourRing = (Border)FindByType(pick, typeof(Border), delegate(DependencyObject d)
                {
                    return ((FrameworkElement)d).Name == "PART_HourFocus";
                });
                var minuteRing = (Border)FindByType(pick, typeof(Border), delegate(DependencyObject d)
                {
                    return ((FrameworkElement)d).Name == "PART_MinuteFocus";
                });
                True(hourRing != null, "模板里有 PART_HourFocus");
                True(minuteRing != null, "模板里有 PART_MinuteFocus");

                if (hourRing != null)
                {
                    AreEqual(Visibility.Collapsed, hourRing.Visibility, "未激活时不描边");
                }

                pick.ActiveField = 1;
                PumpLoaded();
                if (hourRing != null)
                {
                    AreEqual(Visibility.Visible, hourRing.Visibility, "激活时字段描边");
                }

                if (minuteRing != null)
                {
                    AreEqual(Visibility.Collapsed, minuteRing.Visibility, "另一格仍不描边");
                }

                pick.ShowClock = false;
                PumpLoaded();
                if (hourRing != null)
                {
                    AreEqual(0, pick.ActiveField, "关掉表盘后当前字段一并清空");
                }
            });

            Check("日历框：键盘展开浮层，浮层里是月历，选完回填并收起", delegate
            {
                var pick = new FluentCalendarDatePicker { Width = 200, Height = 32 };
                HostShown(pick);
                pick.UpdateLayout();
                True(!pick.IsDropDownOpen, "常态不展开");

                RaiseKey(pick, Key.Space);
                True(pick.IsDropDownOpen, "空格即展开");
                Popup flyout = PickerPopup(pick);
                True(flyout != null && flyout.IsOpen, "浮层宿主已打开");
                PumpLoaded();
                FluentCalendar inner = (FluentCalendar)FindByType(flyout.Child, typeof(FluentCalendar), delegate { return true; });
                True(inner != null, "浮层内容是自绘月历");
                True(((Border)flyout.Child).Background != null, "浮层表面带卡片底色");
                inner.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                AreEqual(280d, inner.DesiredSize.Width, "浮层里的月历按首选宽排");

                int picked = 0;
                pick.DateSelected += delegate { picked++; };
                inner.SelectedDate = new DateTime(2026, 7, 15);
                AreEqual(new DateTime(2026, 7, 15), pick.SelectedDate.Value, "月历选中回写到壳子");
                AreEqual(1, picked, "回写只广播一次");
                True(!pick.IsDropDownOpen, "选完自动收起");

                RaiseKey(pick, Key.Enter);
                True(pick.IsDropDownOpen, "回车同样展开");
                RaiseKey(pick, Key.Escape);
                True(!pick.IsDropDownOpen, "Esc 收起浮层");
            });

            Check("分段日期选择器：键盘弹日期段，段命中与段内容按日历对齐", delegate
            {
                var pick = new FluentDatePicker { Width = 260, Height = 32 };
                HostShown(pick);
                pick.UpdateLayout();
                AreEqual(DateTime.Today, pick.SelectedDate, "默认落在今天");

                RaiseKey(pick, Key.Space);
                True(pick.IsDropDownOpen, "空格展开日期段");
                PumpLoaded();
                Popup flyout = PickerPopup(pick);
                var days = (ListBox)FindByType(flyout.Child, typeof(ListBox), delegate { return true; });
                int daysInMonth = DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month);
                AreEqual(daysInMonth, days.Items.Count, "日期段列出当月天数");
                AreEqual(DateTime.Today.Day - 1, days.SelectedIndex, "打开时定位到当前日");
                True(days.ItemContainerStyle != null, "条目沿用建议列表样式");
                int target = DateTime.Today.Day - 1 == 0 ? 1 : 0;
                days.SelectedIndex = target;
                AreEqual(target + 1, pick.SelectedDate.Day, "选中第 N 项即 N+1 号");
                AreEqual(DateTime.Today.Month, pick.SelectedDate.Month, "改日不动月");
                True(!pick.IsDropDownOpen, "选完即收");

                // 段落命中与三段内容都是私有实现，只能反射核对数学
                System.Reflection.MethodInfo segmentAt = typeof(FluentDatePicker).GetMethod("SegmentAt", PrivateInstance);
                AreEqual(1, (int)segmentAt.Invoke(pick, new object[] { new Point(20, 16) }), "左段落日");
                AreEqual(2, (int)segmentAt.Invoke(pick, new object[] { new Point(130, 16) }), "中段落月");
                AreEqual(3, (int)segmentAt.Invoke(pick, new object[] { new Point(240, 16) }), "右段落年");
                AreEqual(0, (int)segmentAt.Invoke(pick, new object[] { new Point(400, 16) }), "越界不落段");

                System.Reflection.MethodInfo build = typeof(FluentDatePicker).GetMethod("BuildSegment", PrivateInstance);
                pick.SelectedDate = new DateTime(2026, 2, 10);
                object[] args = { 2, null, 0 };
                build.Invoke(pick, args);
                var months = (List<object>)args[1];
                AreEqual(12, months.Count, "月份段固定 12 项");
                AreEqual(1, (int)args[2], "选中项下标即当前月减一");
                args = new object[] { 3, null, 0 };
                build.Invoke(pick, args);
                var years = (List<object>)args[1];
                AreEqual(101, years.Count, "年份段前后各 50 年");
                AreEqual(2026, (int)years[50], "中项是当前选中年");
                AreEqual(50, (int)args[2], "年份定位到中项");
                args = new object[] { 1, null, 0 };
                build.Invoke(pick, args);
                AreEqual(28, ((List<object>)args[1]).Count, "非闰年 2 月只有 28 项");
                args = new object[] { 1, null, 0 };
                pick.SelectedDate = new DateTime(2028, 2, 10);
                build.Invoke(pick, args);
                AreEqual(29, ((List<object>)args[1]).Count, "闰年 2 月有 29 项");
            });

            Check("时间选择器：两列时分定位到当前值，确认才提交", delegate
            {
                var pick = new FluentTimePicker { Width = 160, Height = 32 };
                HostShown(pick);
                pick.UpdateLayout();
                pick.SelectedTime = new TimeSpan(9, 5, 0);

                RaiseKey(pick, Key.Space);
                True(pick.IsDropDownOpen, "空格展开时分浮层");
                PumpLoaded();
                Popup flyout = PickerPopup(pick);
                var columns = new List<ListBox>();
                CollectLists(flyout.Child, columns);
                AreEqual(2, columns.Count, "小时列 + 分钟列");
                AreEqual(24, columns[0].Items.Count, "小时 00-23");
                AreEqual(60, columns[1].Items.Count, "分钟 00-59");
                AreEqual("09", columns[0].SelectedItem);
                AreEqual("05", columns[1].SelectedItem, "打开时定位到当前值");

                columns[0].SelectedIndex = 14;
                columns[1].SelectedIndex = 40;
                FluentButton accept = (FluentButton)FindByType(flyout.Child, typeof(FluentButton), delegate (DependencyObject o) { return ((FluentButton)o).Appearance == ControlAppearance.Primary; });
                int committed = 0;
                pick.TimeSelected += delegate { committed++; };
                RaiseKey(accept, Key.Enter);
                AreEqual(new TimeSpan(14, 40, 0), pick.SelectedTime, "确认才提交");
                AreEqual(1, committed, "提交广播一次");
                True(!pick.IsDropDownOpen, "提交后收起");

                RaiseKey(pick, Key.Space);
                PumpLoaded();
                flyout = PickerPopup(pick);
                var again = new List<ListBox>();
                CollectLists(flyout.Child, again);
                AreEqual(14, again[0].SelectedIndex, "重开时列表定位到已提交值");
                again[0].SelectedIndex = 3;
                FluentButton cancel = (FluentButton)FindByType(flyout.Child, typeof(FluentButton), delegate (DependencyObject o) { return ((FluentButton)o).Appearance != ControlAppearance.Primary; });
                RaiseKey(cancel, Key.Enter);
                AreEqual(new TimeSpan(14, 40, 0), pick.SelectedTime, "取消不改动取值");
                True(!pick.IsDropDownOpen, "取消后收起");
            });

            Check("导航视图：部件齐全，点选互斥并驱动导航帧", delegate
            {
                var nav = new FluentNavigationView { Width = 620, Height = 360 };
                HostShown(nav);
                var home = new NavigationViewItem { Content = "首页", TargetPageType = typeof(SmokeNavPageA) };
                var list = new NavigationViewItem { Content = "列表", TargetPageType = typeof(SmokeNavPageB) };
                var settings = new NavigationViewItem { Content = "设置", TargetPageType = typeof(SmokeNavPageA), Tag = "settings" };
                nav.Items.Add(new NavigationViewItemHeader { Content = "浏览" });
                nav.Items.Add(home);
                nav.Items.Add(list);
                nav.FooterItems.Add(settings);
                PumpLoaded();

                True(FindByType(nav, typeof(FluentFrame), delegate { return true; }) != null, "模板里有 PART_Frame");
                AreEqual(48d, nav.CompactPaneWidth, "收起宽度 48");
                AreEqual(220d, nav.PaneWidth, "展开宽度 220");
                AreEqual(220d, nav.PaneVisualWidth, "默认展开");
                AreEqual(220d, ((Thickness)nav.ContentInset).Left, "内容让出导航栏宽度");
                True(nav.SelectedItem == null, "初始无选中");

                int selections = 0;
                nav.SelectionChanged += delegate { selections++; };
                RaiseKey(home, Key.Enter);
                AreEqual(home, nav.SelectedItem, "键盘回车即选中主列表项");
                AreEqual(1, selections, "选中广播一次");
                True(home.IsSelected && !list.IsSelected, "互斥");
                True(nav.Frame.CurrentPage is SmokeNavPageA, "导航帧已换页");
                AreEqual(1, nav.Frame.Children.Count, "只留一个页面实例");

                RaiseKey(list, Key.Enter);
                True(list.IsSelected && !home.IsSelected, "换项后旧项取消选中");
                RaiseKey(settings, Key.Enter);
                True(settings.IsSelected, "底部项同样可选中");
                AreEqual("settings", nav.Frame.CurrentParameter, "Tag 作为导航参数传入");
                AreEqual(3, selections, "三次点选各广播一次");

                True(nav.Frame.CanGoBack, "有历史即可后退");
                True(!nav.Frame.CanGoForward, "最新一项没有前进");
                nav.GoBack();
                AreEqual(list, nav.SelectedItem, "后退把选中带回来");
                nav.GoForward();
                AreEqual(settings, nav.SelectedItem, "前进回到最新一项");

                RaiseKey(list, Key.Enter);
                True(!settings.IsSelected && list.IsSelected, "新导航重设历史后前进作废");
                True(!nav.Frame.CanGoForward, "分支历史被截断");

                nav.IsPaneOpen = false;
                nav.UpdateLayout();
                AreEqual(48d, nav.PaneVisualWidth, "收起后走紧凑宽");
                AreEqual(48d, ((Thickness)nav.ContentInset).Left, "内容跟着让位");
                True(nav.IsPaneCompact, "紧凑态标记生效");

                nav.PaneDisplayMode = NavigationPaneDisplayMode.LeftMinimal;
                nav.UpdateLayout();
                True(!nav.IsPaneOpen, "切到 Minimal 时面板自动收回，不再出厂即浮层");
                True(nav.IsPaneToggleOnly, "收起的 Minimal 只剩汉堡一列");
                nav.IsPaneOpen = true;
                nav.UpdateLayout();
                AreEqual(48d, ((Thickness)nav.ContentInset).Left, "Minimal 展开时内容位置不变，导航栏盖上去");
                True(nav.IsPaneOverlay, "覆盖态标记生效");
                True(!nav.IsPaneToggleOnly, "展开的 Minimal 不再是汉堡专列");

                nav.PaneDisplayMode = NavigationPaneDisplayMode.Top;
                nav.UpdateLayout();
                AreEqual(0d, nav.PaneVisualWidth, "顶栏模式没有竖导航栏");
                AreEqual(FluentNavigationView.TopPaneHeight, ((Thickness)nav.ContentInset).Top, "内容下移一条顶栏");
                True(!nav.IsPaneCompact && !nav.IsPaneOverlay, "顶栏模式既非紧凑也非覆盖");

                nav.FooterItems.Clear();
                PumpLoaded();
                Border divider = (Border)FindByType(nav, typeof(Border), delegate (DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_FooterDivider";
                });
                True(divider == null || divider.Visibility != Visibility.Visible, "底部项清空后分隔线收起");
            });

            Check("导航视图：切到紧凑/最小模式先收回面板，展开与否仍归调用方", delegate
            {
                var nav = new FluentNavigationView { Width = 620, Height = 360 };
                HostShown(nav);
                nav.Items.Add(new NavigationViewItem { Content = "首页" });
                PumpLoaded();

                True(nav.IsPaneOpen, "Left 模式出厂展开");
                AreEqual(220d, nav.PaneVisualWidth, "Left 走全宽导航栏");

                nav.PaneDisplayMode = NavigationPaneDisplayMode.LeftCompact;
                True(!nav.IsPaneOpen, "切到 Compact 面板收回");
                nav.UpdateLayout();
                AreEqual(48d, nav.PaneVisualWidth, "Compact 收成图标条");
                AreEqual(48d, ((Thickness)nav.ContentInset).Left, "Compact 内容照样让位");
                True(nav.IsPaneCompact && !nav.IsPaneOverlay, "Compact 是常驻窄栏而非浮层");

                nav.PaneDisplayMode = NavigationPaneDisplayMode.LeftMinimal;
                True(!nav.IsPaneOpen, "切到 Minimal 面板同样收回");
                nav.UpdateLayout();
                AreEqual(48d, nav.PaneVisualWidth, "Minimal 收起后只剩汉堡一列");
                AreEqual(48d, ((Thickness)nav.ContentInset).Left, "内容让出汉堡那一列");
                True(nav.IsPaneToggleOnly && nav.IsPaneOverlay, "Minimal 收起态既是专列也是浮层预备");
                ItemsControl host = (ItemsControl)FindByType(nav, typeof(ItemsControl), delegate (DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_ItemsHost";
                });
                True(host != null && !host.IsVisible, "收起的 Minimal 不显示导航项");
                Button toggle = (Button)FindByType(nav, typeof(Button), delegate (DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_PaneToggle";
                });
                True(toggle != null && toggle.IsVisible, "汉堡仍在，浮层不会唤不出来");

                nav.IsPaneOpen = true;
                nav.UpdateLayout();
                AreEqual(220d, nav.PaneVisualWidth, "手动展开后回到全宽浮层");
                AreEqual(48d, ((Thickness)nav.ContentInset).Left, "展开浮层时内容位置不动");
                True(!nav.IsPaneToggleOnly, "展开后不再是汉堡专列");
                True(host.IsVisible, "展开的 Minimal 列出导航项");

                nav.PaneDisplayMode = NavigationPaneDisplayMode.Left;
                True(nav.IsPaneOpen, "切回 Left 不反写调用方的展开选择");
            });

            Check("导航视图：预先选中的项在模板落地后自动补上首屏", delegate
            {
                var nav = new FluentNavigationView { Width = 620, Height = 360 };
                var head = new NavigationViewItemHeader { Content = "分组" };
                var home = new NavigationViewItem { Content = "首页", IsSelected = true, TargetPageType = typeof(SmokeNavPageA) };
                var other = new NavigationViewItem { Content = "次页", TargetPageType = typeof(SmokeNavPageB) };
                nav.Items.Add(head);
                nav.Items.Add(home);
                nav.Items.Add(other);
                HostShown(nav);
                PumpLoaded();

                AreEqual(home, nav.SelectedItem, "分组标题被跳过，预选项收养为当前选中");
                True(home.IsSelected, "预选项保持选中态");
                True(nav.Frame.CurrentPage is SmokeNavPageA, "内容区不再是空白");
                AreEqual(1, nav.Frame.Children.Count, "没有重复建页");

                RaiseKey(other, Key.Enter);
                AreEqual(other, nav.SelectedItem, "收养之后仍可正常切换");
                RaiseKey(home, Key.Enter);
                nav.GoBack();
                AreEqual(other, nav.SelectedItem, "预选项计入历史，后退能回到次页");
            });

            Check("导航视图：标题与禁用项不可选，ItemsSource 走同样语义", delegate
            {
                var nav = new FluentNavigationView { Width = 620, Height = 320 };
                HostShown(nav);
                var header = new NavigationViewItemHeader { Content = "分组" };
                var disabled = new NavigationViewItem { Content = "禁用", TargetPageType = typeof(SmokeNavPageA), IsEnabled = false };
                var normal = new NavigationViewItem { Content = "正常", TargetPageType = typeof(SmokeNavPageB) };
                nav.ItemsSource = new NavigationViewItemBase[] { header, disabled, normal };
                PumpLoaded();
                AreEqual(3, nav.Items.Count, "数据源被拷进 Items");

                RaiseKey(header, Key.Enter);
                True(nav.SelectedItem == null, "分组标题不可选");
                RaiseKey(disabled, Key.Enter);
                True(nav.SelectedItem == null, "禁用项不响应点选");
                RaiseKey(normal, Key.Enter);
                AreEqual(normal, nav.SelectedItem, "正常项可选");

                nav.ItemsSource = new NavigationViewItemBase[] { new NavigationViewItemSeparator() };
                AreEqual(1, nav.Items.Count, "重设数据源覆盖旧项");
                nav.Navigate(typeof(SmokeNavPageA), null);
                AreEqual(typeof(SmokeNavPageA), nav.Frame.CurrentPageType, "Navigate 直接换页");
            });

            Check("导航帧：同页重导航只报刷新，Required 页不被缓存挤掉", delegate
            {
                var frame = Host(new FluentFrame { Width = 400, Height = 200 });
                int navigated = 0;
                frame.Navigated += delegate { navigated++; };
                SmokeNavPageA first = frame.Navigate(typeof(SmokeNavPageA)) as SmokeNavPageA;
                True(first != null, "反射创建页面");
                AreEqual(1, navigated, "首次导航算一次 New");
                AreEqual(NavigationMode.New, first.LastMode, "页面收到 New");

                frame.Navigate(typeof(SmokeNavPageA));
                AreEqual(2, navigated, "同类型重复导航仍然通知");
                AreEqual(first, frame.CurrentPage, "复用同一个实例");
                AreEqual(NavigationMode.Refresh, first.LastMode, "同页只报 Refresh");

                frame.Navigate(typeof(SmokeNavPageB));
                frame.Navigate(typeof(SmokeNavPageC));
                SmokeNavPageRequired kept = frame.Navigate(typeof(SmokeNavPageRequired)) as SmokeNavPageRequired;
                AreEqual(NavigationCacheMode.Required, kept.NavigationCacheMode, "该页声明必留");

                frame.CacheSize = 1;
                frame.Navigate(typeof(SmokeNavPageD));
                frame.UpdateLayout();
                True(!frame.Children.Contains(first), "超出缓存上限的普通页被挤掉");
                True(frame.Children.Contains(kept), "Required 页始终留在可视树");
                AreEqual(typeof(SmokeNavPageD), frame.CurrentPageType, "当前页正常切换");

                frame.CacheSize = 10;
                frame.GoBack();
                AreEqual(typeof(SmokeNavPageRequired), frame.CurrentPageType, "后退一格回到必留页");
                frame.GoBack();
                AreEqual(typeof(SmokeNavPageC), frame.CurrentPageType, "再后退回到上一格");
                AreEqual(NavigationMode.Back, ((SmokeNavPageC)frame.CurrentPage).LastMode, "后退带 Back 语义");
                frame.GoForward();
                AreEqual(NavigationMode.Forward, ((SmokeNavPageRequired)frame.CurrentPage).LastMode, "前进带 Forward 语义");
                True(kept == frame.CurrentPage, "缓存里的 Required 页被复用，没有重建");
                frame.GoForward();
                AreEqual(typeof(SmokeNavPageD), frame.CurrentPageType, "前进到底回到最新页");
                AreEqual(3, kept.EnterCount, "必留页三次进入仍是同一实例");

                frame.ClearNavigation();
                True(!frame.CanGoBack && !frame.CanGoForward, "清历史后前后退都不可用");
                AreEqual(0, frame.Children.Count, "页面实例一并释放");
                True(frame.CurrentPage == null, "清完没有当前页");

                int built = 0;
                frame.PageFactory = delegate(Type type, object parameter)
                {
                    built++;
                    return new SmokeNavPageA();
                };
                frame.Navigate(typeof(SmokeNavPageA), "tag");
                AreEqual(1, built, "设置了工厂就走工厂");
                AreEqual("tag", frame.CurrentParameter, "参数照样带上");
            });

            Check("选项卡：条目包成 FluentTabItem，表头高统一下发且夹到下限", delegate
            {
                var tabs = new FluentTabControl { Width = 300, Height = 160 };
                HostShown(tabs);
                tabs.Items.Add("第一页");
                tabs.Items.Add("第二页");
                PumpLoaded();

                FluentTabItem first = tabs.ItemContainerGenerator.ContainerFromIndex(0) as FluentTabItem;
                True(first != null, "字符串条目被包成 FluentTabItem");
                AreEqual(FluentTabControl.DefaultTabHeight, first.StripHeight, "默认表头高取蓝本的 36");

                int changed = 0;
                tabs.SelectedIndexChanged += delegate { changed++; };
                tabs.SelectedIndex = 1;
                AreEqual(1, changed, "换页触发 SelectedIndexChanged");

                tabs.TabHeight = 28;
                PumpLoaded();
                FluentTabItem second = tabs.ItemContainerGenerator.ContainerFromIndex(1) as FluentTabItem;
                AreEqual(28, second.StripHeight, "改表头高后下发到容器");
                tabs.TabHeight = 8;
                AreEqual(24, tabs.TabHeight, "小于 24 被夹到 24，与蓝本一致");
            });

            Check("选项卡：页签模板带关闭按钮，按下冒泡 CloseRequested", delegate
            {
                var tabs = new FluentTabControl { Width = 300, Height = 160 };
                HostShown(tabs);
                var tab = new FluentTabItem { Header = "可关", IsClosable = true };
                tabs.Items.Add(tab);
                PumpLoaded();

                var close = FindByType(tab, typeof(Button), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_CloseButton";
                }) as Button;
                True(close != null, "模板里挂了 PART_CloseButton");
                AreEqual(Visibility.Visible, close.Visibility, "IsClosable 打开后关闭按钮可见");

                int requested = 0;
                tab.CloseRequested += delegate { requested++; };
                InvokeButton(close);
                AreEqual(1, requested, "按下关闭按钮抛出 CloseRequested");

                var plainTabs = new FluentTabControl { Width = 300, Height = 160 };
                HostShown(plainTabs);
                var plain = new FluentTabItem { Header = "不可关" };
                plainTabs.Items.Add(plain);
                PumpLoaded();
                var plainClose = FindByType(plain, typeof(Button), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_CloseButton";
                }) as Button;
                AreEqual(Visibility.Collapsed, plainClose.Visibility, "没开 IsClosable 时关闭按钮折叠");
            });

            Check("选项卡视图：加号建页、策略下发、关闭可取消", delegate
            {
                var view = Host(new FluentTabView { Width = 320, Height = 180 });
                var declared = new FluentTabViewItem { Title = "声明页" };
                view.Items.Add(declared);
                True(declared.IsClosable, "进集合的页签按容器策略自动带上关闭按钮");

                FluentTabViewItem added = view.AddTab(null, "新页");
                AreEqual(2, view.Items.Count, "AddTab 真的加了一页");
                AreEqual(added, view.SelectedTab, "新页立即被选中");
                AreEqual("新页", added.Title, "标题写进页签");
                True(added.IsClosable, "默认继承容器的可关闭策略");

                view.CanCloseTabs = false;
                True(!added.IsClosable, "关掉策略后未显式设过的页签跟着不可关");

                FluentTabViewItem pinned = view.AddTab(new FluentTabViewItem { Title = "固定", IsClosable = true }, null);
                True(pinned.IsClosable, "显式设过 IsClosable 的页签不受策略覆盖");

                int closing = 0;
                view.TabClosing += delegate(object s, TabViewTabClosingEventArgs e)
                {
                    closing++;
                    if (ReferenceEquals(e.Tab, pinned))
                    {
                        e.Cancel = true;
                    }
                };
                True(!view.CloseTab(pinned), "被取消的关闭返回 false");
                AreEqual(3, view.Items.Count, "取消后页签还在");
                AreEqual(1, closing, "关闭前确实问过处理程序");
                True(view.CloseTab(added), "未取消的页签正常关闭");
                AreEqual(2, view.Items.Count, "关掉后少一页");

                view.TabAdding += delegate(object s, TabViewTabAddingEventArgs e) { e.Cancel = true; };
                True(view.AddTab() == null, "新增可被取消");
                AreEqual(2, view.Items.Count, "取消的新增没有留下页签");
            });

            Check("选项卡视图：XAML 声明的页签按容器策略带关闭按钮，显式 False 不被覆盖", delegate
            {
                const string xaml =
                    "<ui:FluentTabView xmlns:ui=\"http://schemas.wpfui-common/2026/xaml\"" +
                    " Width=\"320\" Height=\"180\">" +
                    "<ui:FluentTabViewItem Title=\"首页\" />" +
                    "<ui:FluentTabViewItem Title=\"固定\" IsClosable=\"False\" />" +
                    "</ui:FluentTabView>";

                var view = (FluentTabView)System.Windows.Markup.XamlReader.Parse(xaml);
                HostShown(view);
                PumpLoaded();

                FluentTabViewItem loose = (FluentTabViewItem)view.Items[0];
                FluentTabViewItem pinned = (FluentTabViewItem)view.Items[1];
                True(loose.IsClosable, "没显式设过的页签跟随 CanCloseTabs");
                True(!pinned.IsClosable, "显式 IsClosable=False 保持不显示关闭按钮");

                var close = FindByType(loose, typeof(Button), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_CloseButton";
                }) as Button;
                AreEqual(Visibility.Visible, close.Visibility, "XAML 页签的关闭按钮真的画出来");
            });

            Check("选项卡视图：表头只写 Title 显示标题，改写 Header 时切换到 Header", delegate
            {
                const string xaml =
                    "<ui:FluentTabView xmlns:ui=\"http://schemas.wpfui-common/2026/xaml\"" +
                    " Width=\"320\" Height=\"180\">" +
                    "<ui:FluentTabViewItem Title=\"首页\" />" +
                    "<ui:FluentTabViewItem Header=\"页签名\" />" +
                    "</ui:FluentTabView>";

                var view = (FluentTabView)System.Windows.Markup.XamlReader.Parse(xaml);
                HostShown(view);
                PumpLoaded();

                var byTitle = (FluentTabViewItem)view.Items[0];
                var titleSite = FindByType(byTitle, typeof(TextBlock), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "TitleSite";
                }) as TextBlock;
                AreEqual(Visibility.Visible, titleSite.Visibility, "只写 Title 时标题文本可见");
                AreEqual("首页", titleSite.Text, "标题文本取自 Title");

                var byHeader = (FluentTabViewItem)view.Items[1];
                var headerSite = FindByType(byHeader, typeof(ContentPresenter), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "HeaderSite";
                }) as ContentPresenter;
                var headerTitleSite = FindByType(byHeader, typeof(TextBlock), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "TitleSite";
                }) as TextBlock;
                AreEqual(Visibility.Visible, headerSite.Visibility, "写了 Header 时表头改用 Header 呈现");
                AreEqual("页签名", headerSite.Content, "Header 内容原样送进表头");
                AreEqual(Visibility.Collapsed, headerTitleSite.Visibility, "写了 Header 时空标题文本不再占位");
            });

            Check("标签容器：XAML 子项进集合，超过行数折成隐藏项", delegate
            {
                const string xaml =
                    "<ui:FluentTagContainer xmlns:ui=\"http://schemas.wpfui-common/2026/xaml\"" +
                    " Width=\"200\" MaxRows=\"1\">" +
                    "<ui:FluentTag Content=\"单元测试覆盖率\" />" +
                    "<ui:FluentTag Content=\"中文手册校对\" />" +
                    "<ui:FluentTag Content=\"NuGet 发布\" />" +
                    "</ui:FluentTagContainer>";

                var host = (FluentTagContainer)System.Windows.Markup.XamlReader.Parse(xaml);
                HostShown(host);
                PumpLoaded();

                AreEqual(3, host.Items.Count, "ContentProperty 让芯片直接写成子元素");
                True(host.LayoutItems.Contains(host.OverflowTag), "参与排布的集合末尾挂着溢出芯片");
                True(host.HiddenCount > 0, "一行放不下时报出隐藏数");
                True(host.OverflowTag != null, "溢出芯片已备好");
                AreEqual(ControlAppearance.Secondary, host.Items[0].Appearance, "默认次级外观");
                True(host.Items[0].CanRemove, "默认可删除");

                host.CanRemoveTags = false;
                True(!host.Items[0].CanRemove, "容器策略下发到未显式设过的芯片");
            });

            Check("标签：移除可取消，移除后从容器集合里摘掉", delegate
            {
                var host = new FluentTagContainer { Width = 320 };
                HostShown(host);
                PumpLoaded();

                int removed = 0;
                host.TagRemoved += delegate { removed++; };
                FluentTag tag = host.AddTag("待删");
                AreEqual(1, host.Items.Count, "AddTag 文本直接建芯片");
                PumpLoaded();

                bool cancel = true;
                tag.Removing += delegate(object s, FluentTagCancelEventArgs e)
                {
                    if (cancel)
                    {
                        e.Cancel = true;
                    }
                };

                var remove = FindByType(tag, typeof(Button), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_RemoveButton";
                }) as Button;
                True(remove != null, "模板里挂了 PART_RemoveButton");
                AreEqual(Visibility.Visible, remove.Visibility, "可删除时画得出 ×");

                InvokeButton(remove);
                AreEqual(0, removed, "取消后不发 Removed");
                AreEqual(1, host.Items.Count, "取消后芯片还在集合里");

                cancel = false;
                InvokeButton(remove);
                AreEqual(1, removed, "没取消时真的移除");
                AreEqual(0, host.Items.Count, "容器集合已空");

                FluentTag plain = host.AddTag("不可删");
                plain.CanRemove = false;
                PumpLoaded();
                var plainRemove = FindByType(plain, typeof(Button), delegate(DependencyObject o)
                {
                    return ((FrameworkElement)o).Name == "PART_RemoveButton";
                }) as Button;
                AreEqual(Visibility.Collapsed, plainRemove.Visibility, "关掉 CanRemove 后 × 收起");
                host.CanRemoveTags = true;
                True(!plain.CanRemove, "显式设过的芯片不被容器策略覆盖");
            });

            Check("面包屑：SetPath 生成条目，末项作为当前页不可点", delegate
            {
                var bar = new FluentBreadcrumbBar();
                HostShown(bar);
                int clicks = 0;
                object clicked = null;
                bar.ItemClicked += delegate(object s, FluentBreadcrumbItemEventArgs e)
                {
                    clicks++;
                    clicked = e.Item;
                    AreEqual(0, e.Index, "点第一段索引为 0");
                };

                bar.SetPath("此电脑", "工作目录", "src");
                PumpLoaded();
                AreEqual(3, bar.Items.Count, "字符串数组变成三条");

                FluentBreadcrumbItem first = bar.ItemContainerGenerator.ContainerFromIndex(0) as FluentBreadcrumbItem;
                FluentBreadcrumbItem last = bar.ItemContainerGenerator.ContainerFromIndex(2) as FluentBreadcrumbItem;
                True(first != null && last != null, "条目容器已生成");
                True(!first.IsCurrentPage, "非末项不是当前页");
                True(last.IsCurrentPage, "末项标记为当前页");
                AreEqual(true, first.Focusable, "可点条目保留原生可聚焦");
                AreEqual(false, last.Focusable, "当前页不进 Tab 顺序");

                InvokeButton(first);
                AreEqual(1, clicks, "点非末项触发 ItemClicked");
                AreEqual("此电脑", clicked, "负载带上原始数据项");

                InvokeButton(last);
                AreEqual(1, clicks, "点当前页不再触发");
            });

            Check("盾牌：默认 build/passing 与 Success 外观，图标走同一条通道", delegate
            {
                var shield = Host(new FluentShield());
                AreEqual("build", shield.Subject, "默认左段文字");
                AreEqual("passing", shield.Status, "默认右段文字");
                AreEqual(ControlAppearance.Success, shield.Appearance, "默认成功色");
                True(shield.Template != null, "样式来自主题字典");

                shield.Appearance = ControlAppearance.Danger;
                shield.Subject = "coverage";
                shield.Status = "0%";
                shield.Icon = SymbolRegular.AppsList24;
                shield.UpdateLayout();
                AreEqual("coverage", shield.Subject, "文字可改");
                True(shield.Icon is SymbolIcon, "符号枚举隐式转成 SymbolIcon");
            });

            Check("图块网格：TileSize 钳位、数据源取字、ItemClicked 与 RefreshItems", delegate
            {
                FluentGridView grid = new FluentGridView();
                int clickedIndex = -1;
                object clickedItem = null;
                grid.ItemClicked += delegate(object sender, FluentGridViewItemClickEventArgs e)
                {
                    clickedIndex = e.Index;
                    clickedItem = e.Item;
                };

                HostShown(grid);
                AreEqual(new Size(88, 88), grid.TileSize, "TileSize 默认取蓝本的 88");
                grid.TileSize = new Size(10, 10);
                AreEqual(new Size(24, 24), grid.TileSize, "小于 24 的宽高收敛到 24（蓝本同款下限）");
                grid.StretchTiles = false;
                grid.UpdateLayout();
                AreEqual(24.0, grid.ComputedTileWidth, "关掉铺满后单元宽回到图块宽");

                SmokeGridViewProbe probe = new SmokeGridViewProbe();
                True(probe.BuildsTile(), "数据条目包成 FluentGridViewItem");
                True(probe.OwnsTile(new FluentGridViewItem()), "手工写的图块容器原样使用");

                List<string> letters = new List<string>();
                letters.Add("甲");
                letters.Add("乙");
                letters.Add("丙");
                grid.DataSource = letters;
                grid.UpdateLayout();
                PumpLoaded();
                AreEqual(3, grid.Items.Count, "DataSource 是 ItemsSource 的别名");
                AreEqual("乙", grid.GetItemText("乙"), "无选择器时回退 ToString 取字");

                FluentGridViewItem secondTile = (FluentGridViewItem)grid.ItemContainerGenerator.ContainerFromIndex(1);
                True(secondTile != null, "图块容器已生成");
                // 直接 RaiseEvent(MouseLeftButtonUp) 只在源元素本地路由，不会往上冒；
                // 通用 MouseUp 才让 WPF 按 ChangedButton 合成并冒泡出 MouseLeftButtonUp。
                secondTile.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseUpEvent,
                    Source = secondTile
                });
                AreEqual(1, clickedIndex, "图块上抬起左键报 ItemClicked 下标");
                AreEqual("乙", clickedItem, "事件负载带上原始数据项");

                letters.Add("丁");
                grid.RefreshItems();
                AreEqual(4, grid.Items.Count, "绑定列表原地加行后 RefreshItems 能刷出来");

                bool threw = false;
                try { grid.DataSource = 42; }
                catch (InvalidOperationException) { threw = true; }
                True(threw, "非 IEnumerable 的 DataSource 按蓝本语义抛异常");
            });

            Check("大数据：数据表格只建视口内的行", delegate
            {
                var rows = new List<SmokePerfRow>();
                for (int i = 0; i < 10000; i++)
                {
                    rows.Add(new SmokePerfRow("行 " + i, i));
                }

                var grid = Shown(new FluentDataGrid { AutoGenerateColumns = true }, 420, 260);
                grid.ItemsSource = rows;
                grid.UpdateLayout();
                PumpDispatcher(60);
                True(ScrollViewer.GetCanContentScroll(grid), "本库样式不 BasedOn 原生 DataGrid，得自己把条目滚动开回来");
                int realized = CountVisual(grid, typeof(DataGridRow));
                True(realized > 0, "首屏至少画出一批行");
                True(realized < 200, "一万行只建视口内的行（实际 " + realized + " 行）");
            });

            Check("大数据：下拉框展开只建视口内的条目", delegate
            {
                var combo = Shown(new FluentComboBox(), 240, 32);
                combo.DataSource = PerfRows(10000);
                combo.IsDropDownOpen = true;
                combo.UpdateLayout();
                PumpDispatcher(80);
                DependencyObject popup = PopupRoot(combo);
                True(popup != null, "浮层已展开");
                int realized = CountVisual(popup, typeof(FluentComboBoxItem));
                True(realized > 0, "浮层里建出了条目");
                True(realized < 200, "一万条只建视口内的条目（实际 " + realized + " 条）");
                combo.IsDropDownOpen = false;
            });

            Check("大数据：多选下拉展开只建视口内的条目且不丢勾选", delegate
            {
                var combo = Shown(new FluentCheckComboBox(), 240, 32);
                combo.DataSource = PerfRows(10000);
                combo.UpdateLayout();
                combo.SetItemChecked(7000, true);
                combo.IsDropDownOpen = true;
                combo.UpdateLayout();
                PumpDispatcher(80);
                DependencyObject popup = PopupRoot(combo);
                True(popup != null, "浮层已展开");
                int realized = CountVisual(popup, typeof(FluentCheckComboBoxItem));
                True(realized > 0, "浮层里建出了条目");
                True(realized < 200, "一万条只建视口内的条目（实际 " + realized + " 条）");
                AreEqual(1, combo.CheckedItems.Count, "远端下标的勾在数据侧，容器回收不丢");
                combo.IsDropDownOpen = false;
            });

            Check("大数据：树形表格逐条灌根节点不再整表重建", delegate
            {
                var grid = new FluentTreeGrid();
                grid.Columns.Add(new FluentTreeGridColumn("名称", 160));
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 3000; i++)
                {
                    grid.RootNodes.Add(new FluentTreeGridNode("节点 " + i));
                }

                int rows = grid.VisibleRows.Count;
                long elapsed = watch.ElapsedMilliseconds;
                AreEqual(3000, rows, "读到行时把合批挂着的重建补掉");
                True(elapsed < 3000, "逐条 Add 3000 个根节点在 3 秒内（实际 " + elapsed + " ms，未合批时要几十秒）");
                watch.Restart();
                grid.RootNodes.RemoveAt(0);
                watch.Stop();
                AreEqual(2999, grid.VisibleRows.Count, "移除当场生效，不等下一轮派发");
            });

            Check("大数据：日志视图首屏不按条目数重画", delegate
            {
                var view = new FluentLogView { MaxEntries = 20000 };
                for (int i = 0; i < 10000; i++)
                {
                    view.Info("日志行 " + i + " 的正文内容", "自检");
                }

                var watch = System.Diagnostics.Stopwatch.StartNew();
                Shown(view, 420, 260);
                PumpDispatcher(80);
                long elapsed = watch.ElapsedMilliseconds;
                True(elapsed < 1500, "一万条首屏在 1.5 秒内（实际 " + elapsed + " ms，按内容高兜底整表重画时要 6 秒以上）");
                True(view.ActualHeight > 0, "首屏走完了布局");
            });

            Check("大数据：控制台往同一行里续写不按长度重抄", delegate
            {
                var box = Shown(new FluentConsole { MaxLines = 20000 }, 420, 260);
                string chunk = new string('m', 200);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 5000; i++)
                {
                    box.AppendText(chunk);
                }

                long elapsed = watch.ElapsedMilliseconds;
                watch.Stop();
                True(box.LineCount <= 1, "续写没换行仍是一行");
                True(elapsed < 1500, "一百万字符续写在 1.5 秒内（实际 " + elapsed + " ms，逐段重抄要分钟级）");
            });

            Check("大数据：图块视图只建视口内的图块且窗口随滚动位移", delegate
            {
                var grid = Shown(new FluentGridView(), 420, 300);
                grid.ItemsSource = PerfRows(8000);
                grid.UpdateLayout();
                PumpDispatcher(80);
                var scroll = NamedElement(grid, "GridScroll") as ScrollViewer;
                True(scroll != null && ScrollViewer.GetCanContentScroll(scroll), "图块外壳按条目滚动，面板量到的是视口而不是全部图块");
                int realized = CountVisual(grid, typeof(FluentGridViewItem));
                True(realized > 0, "首屏画出了图块");
                True(realized < 300, "八千个图块只建视口内的（实际 " + realized + " 个，用原生 WrapPanel 排是 8000 个）");

                var head = new List<int>();
                CollectRealizedIndices(grid, grid, head);
                True(head.Count > 0 && Min(head) == 0, "首屏窗口从头开始（实际 " + Min(head) + " 起）");
                True(Max(head) < 600, "首屏不预建到尾（最大下标 " + Max(head) + "）");

                grid.SelectedIndex = 7000;
                grid.UpdateLayout();
                PumpDispatcher(80);
                AreEqual(7000, grid.SelectedIndex, "选中在数据侧，容器没生成也记着");
                AreEqual(0, CountSelectedContainers(grid), "选中项还在视口外，视图上不该有亮点");

                scroll.ScrollToVerticalOffset(scroll.ScrollableHeight * 7000 / 7999);
                grid.UpdateLayout();
                PumpDispatcher(80);
                AreEqual(1, CountSelectedContainers(grid), "滚进视口的选中容器自动带上选中，且只有一个亮点");

                scroll.ScrollToVerticalOffset(scroll.ScrollableHeight);
                grid.UpdateLayout();
                PumpDispatcher(80);
                var tail = new List<int>();
                CollectRealizedIndices(grid, grid, tail);
                AreEqual(7000, grid.SelectedIndex, "滚过一整屏选中不丢");
                True(CountSelectedContainers(grid) <= 1, "回收容器不会留下多余的选中亮点");
                True(tail.Count > 0 && Max(tail) >= 7999, "滚到底窗口跟到末条（最大下标 " + Max(tail) + "）");
                True(Min(tail) > 600, "滚到底已经把首屏那批图块丢掉（最小下标 " + Min(tail) + "）");
                grid.SelectedIndex = -1;
            });

            Check("大数据：树视图根层只建视口内的节点，选中未生成的节点照样落地", delegate
            {
                var nodes = new List<FluentTreeNode>();
                for (int i = 0; i < 6000; i++)
                {
                    nodes.Add(new FluentTreeNode { Text = "节点 " + i });
                }

                var tree = Shown(new FluentTreeView(), 360, 300);
                tree.ItemsSource = nodes;
                tree.UpdateLayout();
                PumpDispatcher(80);
                var scroll = FindByType(tree, typeof(ScrollViewer), delegate (DependencyObject d) { return true; }) as ScrollViewer;
                True(scroll != null && ScrollViewer.GetCanContentScroll(scroll), "树外壳按条目滚动，面板量到的是视口而不是整棵树");
                int realized = CountVisual(tree, typeof(TreeViewItem));
                True(realized > 0, "首屏画出了节点");
                True(realized < 200, "六千个根节点只建视口内的（实际 " + realized + " 个，原生 TreeView 是 6000 个）");

                var middle = nodes[3000];
                tree.SelectNode(middle);
                tree.UpdateLayout();
                PumpDispatcher(80);
                True(ReferenceEquals(tree.SelectedNode, middle), "目标没生成容器也能选中：选中落在数据侧");
                True(middle.IsSelected, "选中状态随节点数据走");
                AreEqual(0, CountSelectedContainers(tree), "容器还没生成，视图上不会有亮点");

                // 按条目数均分的高度把选中项滚进视口，容器生成时应自动带上选中
                scroll.ScrollToVerticalOffset(scroll.ScrollableHeight * 3000 / (nodes.Count - 1));
                tree.UpdateLayout();
                PumpDispatcher(80);
                AreEqual(1, CountSelectedContainers(tree), "滚过去之后容器亮起来，且只有一个亮点");
                True(ReferenceEquals(tree.SelectedNode, middle), "选中项进视口前后都读得到");

                var last = nodes[nodes.Count - 1];
                tree.SelectNode(last);
                scroll.ScrollToVerticalOffset(scroll.ScrollableHeight);
                tree.UpdateLayout();
                PumpDispatcher(80);
                AreEqual(1, CountSelectedContainers(tree), "选中末条同样只有一个亮点");
                tree.Rebuild();
                True(ReferenceEquals(tree.SelectedNode, last), "Rebuild 之后选中按数据侧还原，不受容器重建影响");
                tree.SelectNode(null);
                AreEqual(0, CountSelectedContainers(tree), "取消选中把亮点收干净");
                True(!last.IsSelected && !middle.IsSelected, "取消选中后节点数据上的标记也回收");
            });

            Check("大数据：树视图键盘链在虚拟化下照样逐条移动", delegate
            {
                var items = new List<FluentTreeNode>();
                for (int i = 0; i < 4000; i++)
                {
                    items.Add(new FluentTreeNode { Text = "节点 " + i });
                }

                var tree = Shown(new FluentTreeView(), 360, 300);
                tree.ItemsSource = items;
                tree.UpdateLayout();
                PumpDispatcher(80);
                tree.SelectNode(items[0]);
                tree.UpdateLayout();
                PumpDispatcher(40);
                var head = tree.ItemContainerGenerator.ContainerFromIndex(0) as TreeViewItem;
                True(head != null, "首行容器已生成");
                Keyboard.Focus(head);
                PresentationSource source = PresentationSource.FromVisual(tree);
                True(source != null, "控件挂在呈现源上，键盘事件能走");
                for (int i = 0; i < 30; i++)
                {
                    UIElement sink = (Keyboard.FocusedElement as UIElement) ?? tree;
                    sink.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Down) { RoutedEvent = UIElement.KeyDownEvent });
                    tree.UpdateLayout();
                }

                PumpDispatcher(60);
                FluentTreeNode moved = tree.SelectedNode;
                True(moved != null && items.IndexOf(moved) >= 20, "向下 30 次选中跟着走（实际 " + (moved == null ? "null" : moved.Text) + "）");
                AreEqual(1, CountSelectedContainers(tree), "键盘移动后仍只有一个亮点");
                var scroll = FindByType(tree, typeof(ScrollViewer), delegate (DependencyObject d) { return true; }) as ScrollViewer;
                True(scroll != null && scroll.VerticalOffset > 0, "选中项被滚进视口（偏移 " + (scroll == null ? 0 : scroll.VerticalOffset) + "）");
                UIElement endSink = (Keyboard.FocusedElement as UIElement) ?? tree;
                endSink.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.End) { RoutedEvent = UIElement.KeyDownEvent });
                tree.UpdateLayout();
                PumpDispatcher(60);
                True(ReferenceEquals(tree.SelectedNode, items[items.Count - 1]), "End 跳到末条（实际 " + (tree.SelectedNode == null ? "null" : tree.SelectedNode.Text) + "）");
                AreEqual(1, CountSelectedContainers(tree), "跳到末条也只有一个亮点");
                True(CountVisual(tree, typeof(TreeViewItem)) < 200, "跳到末条也只建视口内的容器（实际 " + CountVisual(tree, typeof(TreeViewItem)) + " 个）");
            });

            Check("树形表格：列与根节点建行、展开折叠、选中随 Rebuild 保留", delegate
            {
                FluentTreeGrid grid = new FluentTreeGrid();
                grid.Columns.Add(new FluentTreeGridColumn("名称", 160));
                grid.Columns.Add(new FluentTreeGridColumn("说明", 5));
                FluentTreeGridNode root = new FluentTreeGridNode("根");
                FluentTreeGridNode child = new FluentTreeGridNode("子一");
                child.Cells.Add("子一说明");
                root.Nodes.Add(child);
                root.Nodes.Add(new FluentTreeGridNode("子二"));
                grid.RootNodes.Add(root);
                root.IsExpanded = true;

                AreEqual(3, grid.VisibleRows.Count, "展开后把树扁平化成 3 行");
                AreEqual(1, grid.VisibleRows[1].Depth, "子行深度为 1");
                AreEqual("子一说明", grid.VisibleRows[1].GetCellText(1), "列 c 取 Cells[c-1]");
                AreEqual(false, grid.VisibleRows[1].HasChildren, "叶子节点不带展开角");

                GridView view = grid.View as GridView;
                True(view != null && view.Columns.Count == 2, "列改动同步进 GridView 视图");
                AreEqual(20.0, view.Columns[1].Width, "窄列夹到 20 的下限");
                AreEqual("名称", view.Columns[0].Header, "表头取列标题");

                int expandedChanged = 0;
                grid.NodeExpandedChanged += delegate { expandedChanged++; };
                root.IsExpanded = false;
                AreEqual(1, grid.VisibleRows.Count, "折叠后只剩根行");
                AreEqual(1, expandedChanged, "折叠也广播 NodeExpandedChanged");

                root.IsExpanded = true;
                grid.SelectedNode = child;
                True(ReferenceEquals(child, grid.SelectedNode), "SelectedNode 命中可见行");
                grid.Rebuild();
                True(ReferenceEquals(child, grid.SelectedNode), "Rebuild 按节点引用保住选中");
                int selectedChanged = 0;
                grid.SelectedNodeChanged += delegate { selectedChanged++; };
                root.IsExpanded = false;
                True(ReferenceEquals(child, grid.SelectedNode), "折叠挡住时保留原选中（蓝本同款判定）");
                AreEqual(0, selectedChanged, "折叠不是选中丢失，不该广播");

                root.IsExpanded = true;
                True(ReferenceEquals(child, grid.SelectedNode), "重展开自动找回选中");
                True((grid.SelectedItem as FluentTreeGridRow) != null && ReferenceEquals(((FluentTreeGridRow)grid.SelectedItem).Node, child), "选中行同步回到该节点");
                AreEqual(0, selectedChanged, "折叠再展开这一路都不广播选中变化");

                grid.RootNodes.Remove(root);
                AreEqual(1, selectedChanged, "节点真离开树才广播选中丢失");
                True(grid.SelectedNode == null, "离开树之后落空");
            });

            Check("树与树表：成环守卫拦下自我装配", delegate
            {
                // 拉平是沿 Nodes 递归走的，脏数据一成环就把进程带走（栈溢出），入口必须拒收
                bool threw = false;
                var loop = new FluentTreeGridNode("自环");
                try
                {
                    loop.Nodes.Add(loop);
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                True(threw, "树表节点装进自己直接拒");
                AreEqual(0, loop.Nodes.Count, "被拒的集合没被改动");

                var first = new FluentTreeGridNode("甲");
                var second = new FluentTreeGridNode("乙");
                var third = new FluentTreeGridNode("丙");
                first.Nodes.Add(second);
                second.Nodes.Add(third);
                threw = false;
                try
                {
                    third.Nodes.Add(first);
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                True(threw, "装进后代也拒");

                var treeLoop = new FluentTreeNode { Text = "自环" };
                threw = false;
                try
                {
                    treeLoop.Nodes.Add(treeLoop);
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                True(threw, "树视图同款守卫");

                var treeFirst = new FluentTreeNode { Text = "甲" };
                var treeSecond = new FluentTreeNode { Text = "乙" };
                treeFirst.Nodes.Add(treeSecond);
                threw = false;
                try
                {
                    treeSecond.Nodes.Add(treeFirst);
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                True(threw, "树视图成环同样拦");
            });

            Check("数据表格：构造即套用蓝本默认交互参数", delegate
            {
                FluentDataGrid grid = Host(new FluentDataGrid());
                AreEqual(DataGridGridLinesVisibility.Horizontal, grid.GridLinesVisibility, "只画横线");
                AreEqual(DataGridHeadersVisibility.Column, grid.HeadersVisibility, "藏行头只留列头");
                AreEqual(false, grid.CanUserAddRows, "禁止行末新增行");
                AreEqual(false, grid.CanUserResizeRows, "禁止拖动行高");
                AreEqual(DataGridSelectionUnit.FullRow, grid.SelectionUnit, "整行选取");
                AreEqual(DataGridSelectionMode.Single, grid.SelectionMode, "默认单选");
                True(grid.ColumnWidth.IsStar && grid.ColumnWidth.Value == 1, "星号列宽即填充语义");
                AreEqual(32.0, grid.RowHeight, "行高 32");
                AreEqual(36.0, grid.ColumnHeaderHeight, "表头高 36");
            });

            Check("属性网格：反射出行、分类分组、只读行与值回写", delegate
            {
                SmokeGridSubject subject = new SmokeGridSubject();
                FluentPropertyGrid grid = Host(new FluentPropertyGrid { SelectedObject = subject });
                AreEqual(5, grid.RowCount, "两个分类头 + 三行属性（不可浏览项被滤掉）");
                List<FluentPropertyGridRow> rows = PropertyGridRows(grid);
                AreEqual(1, rows[0].ItemCount, "首个分类（信息）只有一条属性");
                AreEqual("(2)", rows[2].CountText, "常用分类的计数文字");
                FluentPropertyGridRow nameRow = FindPropertyGridRow(grid, "名称");
                FluentPropertyGridRow codeRow = FindPropertyGridRow(grid, "编号");
                True(nameRow != null && codeRow != null, "DisplayName 生效成中文行名");
                AreEqual("初始", nameRow.ValueText, "行值取自对象");
                AreEqual(true, codeRow.IsReadOnlyRow, "ReadOnly 属性行标记为不可编辑");
                AreEqual(false, nameRow.IsReadOnlyRow, "普通行可编辑");

                AreEqual(42, grid.SplitterPercent, "默认名字列占比 42");
                grid.SplitterPercent = 90;
                AreEqual(80, grid.SplitterPercent, "越上界钳到 80");
                grid.SplitterPercent = 5;
                AreEqual(20, grid.SplitterPercent, "越下界钳到 20");

                True(grid.SelectProperty("名称"), "按显示名可选中属性");
                AreEqual("名称", grid.SelectedProperty, "SelectedProperty 回读");
                AreEqual("常用 | 名称", grid.HelpTitle, "帮助标题拼成「分类 | 显示名」");

                int commits = 0;
                string commitOld = null;
                grid.PropertyChanged += delegate(object sender, FluentPropertyGridValueChangedEventArgs e)
                {
                    commits++;
                    commitOld = Convert.ToString(e.OldValue);
                };
                CommitPropertyGridEdit(grid, nameRow, "改名");
                AreEqual("改名", subject.Name, "编辑器提交后写回目标对象");
                AreEqual(1, commits, "提交广播一次 PropertyChanged");
                AreEqual("初始", commitOld, "事件负载带出旧值");
                AreEqual("改名", FindPropertyGridRow(grid, "名称").ValueText, "行值同步刷新");

                grid.IsReadOnly = true;
                AreEqual(true, FindPropertyGridRow(grid, "名称").IsReadOnlyRow, "整表只读叠加后普通行也不可编辑");
                grid.IsReadOnly = false;
                grid.CollapseAll();
                AreEqual(2, grid.RowCount, "折叠全部后只剩分类头");
                grid.ExpandAll();
                AreEqual(5, grid.RowCount, "展开全部回到全量行");
                True(!grid.SelectProperty("不存在"), "行表里没有的属性返回 false");
            });

            Check("功能区：模型装配、切页事件与命令项激活", delegate
            {
                FluentRibbon ribbon = new FluentRibbon();
                HostShown(ribbon);
                AreEqual(-1, ribbon.SelectedIndex, "空功能区下标为 -1");
                ribbon.SelectedIndex = 5;
                AreEqual(-1, ribbon.SelectedIndex, "没有可见页时钳回 -1");
                AreEqual(FluentRibbon.CommandHeightDefault, ribbon.CommandHeight, "命令面板默认高 92");
                ribbon.CommandHeight = 10;
                AreEqual(40.0, ribbon.CommandHeight, "命令面板高钳到下限 40");

                FluentRibbonTab start = ribbon.Tabs.Add("开始");
                FluentRibbonGroup clipboard = start.AddGroup("剪贴板");
                FluentRibbonItem cut = clipboard.Items.Add("剪切", null);
                clipboard.Items.AddSeparator();
                FluentRibbonItem bold = clipboard.Items.AddSmall("加粗", null);
                bold.Kind = FluentRibbonItemKind.Toggle;
                FluentRibbonTab hidden = ribbon.Tabs.Add("隐藏页");
                hidden.Visible = false;
                FluentRibbonTab view = ribbon.Tabs.Add("视图");
                view.AddGroup("显示");
                view.AddGroup("布局");
                PumpLoaded();
                AreEqual(2, view.Groups.Count, "AddGroup 即挂进本页分组序列");
                AreEqual(3, clipboard.Items.Count, "命令项进组，含分隔线");

                ribbon.SelectedIndex = 9;
                AreEqual(1, ribbon.SelectedIndex, "越界钳到最后一个可见页（隐藏页被跳过）");
                True(ReferenceEquals(view, ribbon.SelectedTab), "SelectedTab 命中末页视图");

                int tabChanged = 0;
                ribbon.SelectedTabChanged += delegate { tabChanged++; };
                ribbon.SelectTab(start);
                True(ReferenceEquals(start, ribbon.SelectedTab), "SelectTab 切回开始页");
                True(start.IsSelected, "当前页盖上 IsSelected 旗");
                AreEqual(1, tabChanged, "切页广播 SelectedTabChanged");
                ribbon.SelectTab(hidden);
                AreEqual(0, ribbon.SelectedIndex, "选隐藏页不生效");
                ribbon.SelectNext(1);
                AreEqual(1, ribbon.SelectedIndex, "SelectNext 步进一页");
                ribbon.SelectNext(1);
                AreEqual(0, ribbon.SelectedIndex, "越过末页按可见页数回绕");

                int itemClicks = 0;
                FluentRibbonItem activatedItem = null;
                ribbon.ItemClicked += delegate(object sender, FluentRibbonItemEventArgs e)
                {
                    itemClicks++;
                    activatedItem = e.Item;
                };
                InvokeButton(RibbonItemView(ribbon, "剪切"));
                AreEqual(1, itemClicks, "点命令项冒泡 ItemClicked");
                True(ReferenceEquals(cut, activatedItem), "事件负载是原始命令项");
                InvokeButton(RibbonItemView(ribbon, "加粗"));
                AreEqual(true, bold.Checked, "Toggle 项点击翻转 Checked");

                cut.Enabled = false;
                PumpLoaded();
                InvokeButton(RibbonItemView(ribbon, "剪切"));
                AreEqual(2, itemClicks, "禁用项按蓝本语义吞掉点击");
            });

            Check("工具条：容器生成、溢出折行与条目点击", delegate
            {
                SmokeToolBarProbe probe = new SmokeToolBarProbe();
                True(probe.BuildsFluentButton(), "字符串条目生成 FluentToolBarButton");
                True(probe.OwnsButton(new FluentButton()), "已是可视元素的条目不再包一层");

                FluentToolBar bar = new FluentToolBar();
                int itemClicks = 0;
                bar.ItemClick += delegate { itemClicks++; };
                bar.Width = 240;
                for (int i = 0; i < 10; i++)
                {
                    bar.Items.Add("按钮" + i.ToString());
                }

                HostShown(bar);
                bar.UpdateLayout();
                PumpLoaded();
                AreEqual(true, bar.IsOverflowEnabled, "溢出开关默认开启");
                AreEqual(true, bar.HasOverflowItems, "窄容器下有条目被折进溢出菜单");
                True(bar.HiddenItemCount > 0, "隐藏计数非零");
                bar.OpenOverflow();
                AreEqual(true, bar.IsOverflowOpen, "OpenOverflow 展开溢出菜单");
                bar.CloseOverflow();
                AreEqual(false, bar.IsOverflowOpen, "CloseOverflow 收起溢出菜单");

                // 工具条自托管容器（ItemsHost 面板不能搬移），容器查询走自己的 API
                InvokeButton((FluentToolBarButton)bar.ContainerFromIndex(0));
                AreEqual(1, itemClicks, "条目点击转成 ItemClick 路由事件");

                bar.IsOverflowEnabled = false;
                bar.UpdateLayout();
                AreEqual(false, bar.HasOverflowItems, "关掉溢出开关后一律排在条上");

                bar.Items.RemoveAt(0);
                bar.Items.Clear();
                bar.UpdateLayout();
                AreEqual(0, bar.HiddenItemCount, "清空条目后不再计数");
                True(bar.ContainerFromIndex(0) == null, "清空后查不到容器");
                bar.Items.Add("补回的条目");
                bar.UpdateLayout();
                PumpLoaded();
                True(bar.ContainerFromIndex(0) != null, "重新加条目还能生成容器");
            });

            Check("浮出层：ShowBelow 宽度算法、Opened/Closed 与 Esc 收起", delegate
            {
                Button anchorButton = new Button { Content = "锚", Width = 40 };
                FluentPopup popup = new FluentPopup { Content = new TextBlock { Text = "候选内容" } };
                Grid popupDock = new Grid();
                popupDock.Children.Add(anchorButton);
                ShowOwnerWindow(popupDock);
                anchorButton.UpdateLayout();
                int opened = 0;
                int closed = 0;
                popup.Opened += delegate { opened++; };
                popup.Closed += delegate { closed++; };

                popup.ShowBelow(anchorButton, 200, 150);
                AreEqual(true, popup.IsOpen, "ShowBelow 立即置起 IsOpen");
                AreEqual(150.0, popup.Width, "显式给宽时按参数");
                AreEqual(200.0, popup.Height, "显式给高时按参数");
                PumpDispatcher(120);
                AreEqual(1, opened, "底层 Popup 打开后广播 Opened");

                // WPF 的 Popup 只会换边，不会把超出屏幕的宽高收回来；比工作区还高的浮层两头都够不着
                popup.ShowBelow(anchorButton, SystemParameters.WorkArea.Height + 4000, SystemParameters.WorkArea.Width + 4000);
                AreEqual(SystemParameters.WorkArea.Width, popup.Width, "超宽时夹进工作区");
                AreEqual(SystemParameters.WorkArea.Height, popup.Height, "超高时夹进工作区");
                popup.ShowBelow(anchorButton, 200, 150);
                AreEqual(150.0, popup.Width, "夹取不影响后续正常尺寸");
                AreEqual(200.0, popup.Height, "夹取不影响后续正常尺寸");

                popup.Close();
                PumpDispatcher(120);
                AreEqual(false, popup.IsOpen, "Close 同步回落 IsOpen");
                AreEqual(1, closed, "收起后广播 Closed");

                popup.ShowBelow(anchorButton);
                AreEqual(FluentPopup.MinimumPopupWidth, popup.Width, "锚点不足 120 时补到最小浮出宽");
                True(double.IsNaN(popup.Height), "未给高度时按内容自适应");
                PumpDispatcher(120);
                popup.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(anchorButton), 0, Key.Escape)
                {
                    RoutedEvent = Keyboard.KeyDownEvent
                });
                PumpDispatcher(120);
                AreEqual(false, popup.IsOpen, "Esc 收起浮层");
                AreEqual(2, closed, "Esc 收起同样走 Closed 事件");
            });

            Check("下拉列表：DataSource 取字、下标事件与条目点击", delegate
            {
                FluentDropDownList list = new FluentDropDownList();
                List<SmokeGridSubject> people = new List<SmokeGridSubject>();
                people.Add(new SmokeGridSubject("甲"));
                people.Add(new SmokeGridSubject("乙"));
                people.Add(new SmokeGridSubject("丙"));
                list.DataSource = people;
                list.DisplayMember = "Name";
                list.ValueMember = "Name";
                AreEqual(3, list.Items.Count, "DataSource 重绑后进条目集合");
                AreEqual("乙", list.GetItemText(people[1]), "DisplayMember 路径取显示文本");
                list.TextSelector = delegate(object o) { return "覆盖"; };
                AreEqual("覆盖", list.GetItemText(people[1]), "TextSelector 优先级高于 DisplayMember");
                list.TextSelector = null;

                int itemClicked = 0;
                int indexChanged = 0;
                list.ItemClicked += delegate { itemClicked++; };
                list.SelectedIndexChanged += delegate { indexChanged++; };
                HostShown(list);
                list.UpdateLayout();
                PumpLoaded();
                True(list.ItemContainerGenerator.ContainerFromIndex(0) is FluentDropDownListItem, "条目容器换成 FluentDropDownListItem");
                list.SelectedIndex = 1;
                AreEqual(1, indexChanged, "下标变化转发 SelectedIndexChanged");
                AreEqual("乙", list.SelectedValue, "ValueMember 走 SelectedValuePath 取值");

                FluentDropDownListItem row = (FluentDropDownListItem)list.ItemContainerGenerator.ContainerFromIndex(1);
                row.IsSelected = true;
                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                    Source = row
                });
                AreEqual(1, itemClicked, "条目上抬起左键发 ItemClicked");
            });

            Check("通知卡片：默认时长级别与单双行文字合成（只测数据合成，不弹真窗）", delegate
            {
                FluentToast toast = new FluentToast();
                AreEqual(TimeSpan.FromSeconds(4), toast.Duration, "默认停留 4 秒");
                AreEqual(InfoBarSeverity.Informational, toast.Severity, "默认信息级");
                AreEqual(340.0, FluentToastHost.CardWidth, "卡片宽沿用蓝本 340");
                AreEqual(500, FluentToastHost.MinAutoDismissMs, "自动消失下限 500ms");

                FluentToastHost both = new FluentToastHost();
                both.Title = "标题";
                both.Message = "正文";
                AreEqual("标题", both.SingleText, "标题正文都在时单行文字取标题");
                AreEqual(true, both.HasBothText, "双行版式旗标");
                AreEqual(FluentToastHost.CardHeightFull, both.Height, "双行时卡片高 74");

                FluentToastHost onlyMessage = new FluentToastHost();
                onlyMessage.Message = "只有正文";
                AreEqual("只有正文", onlyMessage.SingleText, "无标题时单行文字退回正文");
                AreEqual(false, onlyMessage.HasBothText, "单行版式");
                AreEqual(false, onlyMessage.SingleTextStrong, "取正文时不算强调行");
                AreEqual(FluentToastHost.CardHeightCompact, onlyMessage.Height, "单行时卡片高 50");
            });

            Check("通知：锚定窗口时建从属关系、摘掉置顶，并贴窗口右上角随移动重排", delegate
            {
                Window owner = ToastOwnerWindow(-31000, -31000, 600, 400);
                FluentToastHost host = FluentToast.Show("已同步", "正文两行", InfoBarSeverity.Success, TimeSpan.FromSeconds(30), owner);
                PumpDispatcher(120);

                try
                {
                    True(ReferenceEquals(host.Owner, owner), "owner 模式建立了从属关系");
                    AreEqual(false, host.Topmost, "owner 模式摘掉全局置顶");

                    double expectedLeft = OwnerRight(owner) - FluentToastHost.CardWidth - FluentToastHost.ScreenMargin;
                    NearHost(expectedLeft, host.Left, "贴锚定窗口右上角");
                    NearHost(owner.Top + FluentToastHost.ScreenMargin, host.Top, "距锚定窗口顶边 12");

                    owner.Left = owner.Left + 420;
                    owner.Top = owner.Top + 180;
                    PumpDispatcher(80);
                    NearHost(Math.Max(owner.Left, OwnerRight(owner) - FluentToastHost.CardWidth - FluentToastHost.ScreenMargin), host.Left, "窗口右移后重排");
                    NearHost(owner.Top + FluentToastHost.ScreenMargin, host.Top, "窗口下移后重排");

                    owner.Width = 900;
                    owner.UpdateLayout();
                    PumpDispatcher(80);
                    NearHost(Math.Max(owner.Left, OwnerRight(owner) - FluentToastHost.CardWidth - FluentToastHost.ScreenMargin), host.Left, "窗口变宽后跟着右移");

                    // 应用侧写法：severity 之后直接具名 owner，其余走默认值
                    FluentToastHost named = FluentToast.Show("具名锚定", "只写 owner", InfoBarSeverity.Warning, owner: owner);
                    PumpDispatcher(120);
                    try
                    {
                        True(ReferenceEquals(named.Owner, owner), "具名 owner 同样建了从属关系");
                        AreEqual(false, named.Topmost, "具名 owner 也摘掉置顶");
                    }
                    finally
                    {
                        named.Close();
                    }
                }
                finally
                {
                    host.Close();
                    owner.Close();
                }
            });

            Check("通知：同一窗口自上而下堆叠 12 DIP，两个窗口各自成一叠", delegate
            {
                Window first = ToastOwnerWindow(-31000, -31000, 520, 380);
                // 同位置、不同宽度：离屏窗口会被系统夹到同一个可视原点，靠宽度差才能把两叠分开
                Window second = ToastOwnerWindow(-31000, -31000, 900, 380);
                FluentToastHost older = FluentToast.Show("旧一条", "正文", InfoBarSeverity.Informational, TimeSpan.FromSeconds(30), first);
                FluentToastHost newer = FluentToast.Show("新一句", "正文", InfoBarSeverity.Informational, TimeSpan.FromSeconds(30), first);
                FluentToastHost other = FluentToast.Show("另一个窗口", "正文", InfoBarSeverity.Informational, TimeSpan.FromSeconds(30), second);
                PumpDispatcher(120);

                try
                {
                    double gap = FluentToastHost.ScreenMargin;
                    NearHost(first.Top + gap, newer.Top, "同窗最新一条贴顶");
                    NearHost(first.Top + gap + FluentToastHost.CardHeightFull + gap, older.Top, "上一条被双行卡高 74 + 间距压到下移");
                    NearHost(other.Top, newer.Top, "两个窗口的首条同高");
                    NearHost(Math.Max(second.Left, OwnerRight(second) - FluentToastHost.CardWidth - gap), other.Left, "另一叠按自己窗口的右上角");
                    True(Math.Abs(other.Left - newer.Left) > 1, "两个窗口各按自己的右上角成叠");
                }
                finally
                {
                    older.Close();
                    newer.Close();
                    other.Close();
                    first.Close();
                    second.Close();
                }
            });

            Check("通知：锚定窗口后显示也能补建从属关系，窗口关闭整叠收起且不再残留", delegate
            {
                var owner = new Window
                {
                    Width = 560,
                    Height = 360,
                    Left = -31000,
                    Top = -31000,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Opacity = 0
                };

                FluentToast toast = new FluentToast
                {
                    Title = "还没显示",
                    Message = "owner 建句柄后补挂",
                    Duration = TimeSpan.FromSeconds(30),
                    Owner = owner,
                    Anchor = ToastAnchor.OwnerWindow
                };

                FluentToastHost host = toast.Show();
                PumpDispatcher(60);
                True(!ReferenceEquals(host.Owner, owner), "owner 没有句柄时先不建从属关系");

                owner.Show();
                _roots.Add(owner);
                PumpDispatcher(160);
                True(ReferenceEquals(host.Owner, owner), "owner 建好句柄后补上从属关系");

                owner.Close();
                PumpDispatcher(160);
                AreEqual(false, host.IsVisible, "锚定窗口关闭时整叠通知一起收起");
            });

            Check("通知：不传 owner 仍是屏幕工作区角 + 全局置顶（向后兼容）", delegate
            {
                Rect work = SystemParameters.WorkArea;
                FluentToastHost host = FluentToast.Show("无锚定", "正文", InfoBarSeverity.Warning, TimeSpan.FromSeconds(30));
                PumpDispatcher(120);

                try
                {
                    AreEqual(true, host.Topmost, "未锚定时保持置顶");
                    AreEqual(null, host.Owner, "未锚定时没有从属窗口");
                    NearHost(Math.Max(work.Left, work.Right - FluentToastHost.CardWidth - FluentToastHost.ScreenMargin), host.Left, "未锚定贴屏幕工作区右上角");
                    NearHost(work.Top + FluentToastHost.ScreenMargin, host.Top, "未锚定距屏幕顶 12");
                }
                finally
                {
                    host.Close();
                }
            });

            Check("通知：卡片 Surface 铺不透明底，半透明的严重级色不再透出桌面", delegate
            {
                var owner = ToastOwnerWindow(-31000, -31000, 520, 300);
                FluentToastHost host = FluentToast.Show("垫底", "信息级只有 50%（亮）/ 3%（暗）不透明",
                    InfoBarSeverity.Informational, TimeSpan.FromSeconds(30), owner);
                PumpDispatcher(160);

                try
                {
                    Border surface = FindByType(host, typeof(Border), delegate(DependencyObject node)
                    {
                        return ((Border)node).Name == "Surface";
                    }) as Border;
                    True(surface != null, "模板里有 Surface 这块垫底");
                    SolidColorBrush plate = surface == null ? null : surface.Background as SolidColorBrush;
                    True(plate != null && plate.Color.A == 255, "垫底是不透明画刷（宿主窗全透明，缺它就透出桌面）");

                    Border tint = FindByType(host, typeof(Border), delegate(DependencyObject node)
                    {
                        return ((Border)node).Name == "Tint";
                    }) as Border;
                    True(tint != null, "模板里有 Tint 这层严重级色");
                    SolidColorBrush tintBrush = tint == null ? null : tint.Background as SolidColorBrush;
                    True(tintBrush != null && tintBrush.Color.A < 255, "严重级色本身半透明，卡片可见性确实来自垫底");
                }
                finally
                {
                    host.Close();
                    owner.Close();
                }
            });

            Check("通知：悬停只暂停计时，移开按剩余时间续计而不是整段重来", delegate
            {
                var owner = ToastOwnerWindow(-31000, -31000, 520, 300);
                FluentToastHost host = FluentToast.Show("暂停", "按剩余时间续计", InfoBarSeverity.Success,
                    TimeSpan.FromSeconds(8), owner);
                PumpDispatcher(160);

                try
                {
                    DispatcherTimer timer = (DispatcherTimer)PrivateField(host, "_autoClose");
                    AreEqual(8000, (int)timer.Interval.TotalMilliseconds, "Loaded 后按整段时长上表");
                    True(timer.IsEnabled, "计时确实在跑");

                    InvokeToastHost(host, "PauseAutoDismiss");
                    True(!timer.IsEnabled, "悬停停表");
                    PumpDispatcher(500);
                    InvokeToastHost(host, "ResumeAutoDismiss");

                    int resumed = (int)timer.Interval.TotalMilliseconds;
                    True(resumed > 5000 && resumed < 8000, "移开按剩余时间上表：" + resumed + "ms");
                    True(timer.IsEnabled, "续计后计时器重新在跑");

                    // 到点自己退场（顺带证明上表确实在倒计时），且退场已经开始就救不回来
                    FluentToastHost brief = FluentToast.Show("短时长", "500ms 到点自己收", InfoBarSeverity.Informational,
                        TimeSpan.FromMilliseconds(500), owner);
                    PumpDispatcher(120);
                    True(((DispatcherTimer)PrivateField(brief, "_autoClose")).IsEnabled, "短时长也照常上表");
                    PumpDispatcher(700);
                    True((bool)PrivateField(brief, "_fadingOut"), "到点自动开始退场");
                    InvokeToastHost(brief, "PauseAutoDismiss");
                    InvokeToastHost(brief, "ResumeAutoDismiss");
                    True((bool)PrivateField(brief, "_fadingOut"), "已在退场时再悬停也改不写退场");

                    // 蓝本同款兜底：剩余被算成非正数时退回原时长上表，而不是直接收起
                    FluentToastHost stale = FluentToast.Show("兜底", "剩余为负也不续整段", InfoBarSeverity.Warning,
                        TimeSpan.FromSeconds(6), owner);
                    PumpDispatcher(120);
                    typeof(FluentToastHost).GetField("_remaining", PrivateInstance).SetValue(stale, -100);
                    InvokeToastHost(stale, "ResumeAutoDismiss");
                    AreEqual(6000, (int)((DispatcherTimer)PrivateField(stale, "_autoClose")).Interval.TotalMilliseconds,
                        "剩余非正时退回原时长");
                    stale.Close();
                    try
                    {
                        brief.Close();
                    }
                    catch (InvalidOperationException)
                    {
                        // 淡出收尾时已经自己关掉了
                    }
                }
                finally
                {
                    host.Close();
                    owner.Close();
                }
            });

            Check("通知：一组排不下时最旧一条让位，卡片不停到屏外继续计时", delegate
            {
                double gap = FluentToastHost.ScreenMargin;
                var owner = ToastOwnerWindow(-31000, -31000, 520, 200);
                FluentToastHost oldest = FluentToast.Show("最早", "该让位了", InfoBarSeverity.Informational,
                    TimeSpan.FromSeconds(30), owner);
                FluentToastHost middle = FluentToast.Show("中间", "接在最新一条下面", InfoBarSeverity.Informational,
                    TimeSpan.FromSeconds(30), owner);
                FluentToastHost newest = FluentToast.Show("最新", "钉在组首", InfoBarSeverity.Informational,
                    TimeSpan.FromSeconds(30), owner);
                PumpDispatcher(160);

                try
                {
                    AreEqual(false, oldest.IsVisible, "排不下的最旧一条被收起");
                    True(middle.IsVisible && newest.IsVisible, "新来的两条保位");
                    NearHost(owner.Top + gap, newest.Top, "最新一条钉在组首");
                    NearHost(owner.Top + gap + FluentToastHost.CardHeightFull + gap, middle.Top, "第二条接在其下");
                    True(middle.Top + FluentToastHost.CardHeightFull <= owner.Top + 200, "留下的卡片都在锚定窗口范围内");
                }
                finally
                {
                    newest.Close();
                    middle.Close();
                    owner.Close();
                }
            });

            Check("抽屉：Placement 与厚度钳位、开关事件与动画收敛（时长归零免等）", delegate
            {
                FluentDrawer drawer = new FluentDrawer();
                AreEqual(FluentDrawerPlacement.Left, drawer.Placement, "默认从左滑入");
                AreEqual(FluentDrawer.DefaultPanelWidth, drawer.PanelWidth, "默认厚度取蓝本 280");
                drawer.PanelWidth = 10;
                AreEqual(FluentDrawer.MinPanelWidth, drawer.PanelWidth, "厚度下限 24");
                drawer.ScrimOpacity = 2.0;
                AreEqual(1.0, drawer.ScrimOpacity, "遮罩强度钳到 1");
                drawer.Placement = FluentDrawerPlacement.Right;
                drawer.Duration = 0;
                drawer.CloseOnEscape = false;
                AreEqual(false, drawer.CloseOnEscape, "开关可关");

                Grid dock = new Grid();
                dock.Children.Add(drawer);
                ShowOwnerWindow(dock);
                drawer.UpdateLayout();
                AreEqual(false, drawer.IsOpen, "初始收起");

                int openings = 0;
                int closings = 0;
                int openedCount = 0;
                drawer.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e) { openings++; };
                drawer.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) { closings++; };
                drawer.Opened += delegate { openedCount++; };
                drawer.Open();
                AreEqual(1, openings, "滑入前抛 Opening");
                AreEqual(true, drawer.IsOpen, "时长为 0 时立即落位");
                AreEqual(1, openedCount, "落位后抛 Opened");
                AreEqual(false, drawer.IsAnimating, "瞬开后动画旗收敛");
                drawer.Close();
                AreEqual(1, closings, "滑出前抛 Closing");
                AreEqual(false, drawer.IsOpen, "关闭落位");
                AreEqual(false, drawer.IsAnimating, "瞬关后动画旗收敛");
                drawer.Open();
                drawer.Toggle();
                AreEqual(false, drawer.IsOpen, "Toggle 等价关闭");

                FluentDrawer vetoed = new FluentDrawer();
                vetoed.Duration = 0;
                vetoed.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e) { e.Cancel = true; };
                Grid vetoDock = new Grid();
                vetoDock.Children.Add(vetoed);
                ShowOwnerWindow(vetoDock);
                vetoed.Open();
                AreEqual(false, vetoed.IsOpen, "Opening 被取消则不滑入");
            });

            Check("穿梭框：选中搬运、Transferred 负载与清空选中", delegate
            {
                FluentTransfer transfer = new FluentTransfer();
                transfer.SourceItems = new List<string>(new string[] { "甲", "乙", "丙", "丁" });
                transfer.TargetItems = new List<string>();
                AreEqual(true, transfer.CanMultipleSelect, "默许多选");
                AreEqual(UiText.Get("Available"), transfer.SourceTitle, "源侧标题按宿主 UI 文化取词（蓝本原词 Available）");
                FluentListBox sourceList = (FluentListBox)PrivateField(transfer, "_sourceList");
                sourceList.SelectedItems.Add("甲");
                sourceList.SelectedItems.Add("丙");

                int movedEvents = 0;
                TransferDirection movedDirection = TransferDirection.Forward;
                int movedCount = 0;
                object firstMoved = null;
                transfer.Transferred += delegate(object sender, FluentTransferEventArgs e)
                {
                    movedEvents++;
                    movedDirection = e.Direction;
                    movedCount = e.Items.Count;
                    firstMoved = e.Items[0];
                };
                transfer.MoveSelected();
                AreEqual(1, movedEvents, "一次移动广播一次 Transferred");
                AreEqual(TransferDirection.Forward, movedDirection, "负载带出方向");
                AreEqual(2, movedCount, "负载带出搬动的条目");
                AreEqual("甲", firstMoved, "按原相对顺序插到对侧头部");
                AreEqual(2, transfer.SourceItems.Count, "源侧剩两条");
                AreEqual("丙", transfer.TargetItems[1], "目标侧顺序正确");
                AreEqual(0, transfer.SelectedSourceItems.Count, "移动收尾清空源侧选中");

                transfer.MoveAll();
                AreEqual(0, transfer.SourceItems.Count, "全部移动后源侧清空");
                AreEqual(4, transfer.TargetItems.Count, "四条都在目标侧");
                transfer.MoveAllBack();
                AreEqual(0, transfer.TargetItems.Count, "整批搬回后目标侧清空");
                AreEqual(4, transfer.SourceItems.Count, "源侧恢复四条");
            });

            Check("穿梭框：构造后才赋可通知集合也要挂进列表", delegate
            {
                // 构造期挂的 ItemsSource 是空引用；若只认「可通知集合由视图自刷新」就永远不重挂，
                // 标题计数正常但两侧列表空白。
                FluentTransfer transfer = new FluentTransfer();
                ObservableCollection<string> source = new ObservableCollection<string>();
                source.Add("北京");
                source.Add("上海");
                ObservableCollection<string> target = new ObservableCollection<string>();
                target.Add("成都");
                transfer.SourceItems = source;
                transfer.TargetItems = target;

                FluentListBox sourceList = (FluentListBox)PrivateField(transfer, "_sourceList");
                FluentListBox targetList = (FluentListBox)PrivateField(transfer, "_targetList");
                AreEqual(2, sourceList.Items.Count, "源侧列表取到两条");
                AreEqual("北京", sourceList.Items[0], "源侧条目内容正确");
                AreEqual(1, targetList.Items.Count, "目标侧列表取到一条");

                source.Add("广州");
                AreEqual(3, sourceList.Items.Count, "同一集合实例原地增项由视图跟进");
            });

            Check("颜色选择器：HSV 往返与 Hex 解析（不依赖模板）", delegate
            {
                FluentColorPicker picker = new FluentColorPicker();
                AreEqual(Colors.Red, picker.Color, "默认色取蓝本的纯红");
                picker.Color = Colors.Lime;
                AreEqual(120.0, Math.Round(picker.Hue), "绿分量的色相 120");
                AreEqual(1.0, picker.Saturation, "纯色饱和度 1");
                picker.Hue = 240;
                AreEqual(Colors.Blue, picker.Color, "色相 240 换算回纯蓝");
                picker.Color = Color.FromArgb(128, 255, 0, 0);
                AreEqual((byte)128, picker.Color.A, "设入颜色的 alpha 被保留");

                int changed = 0;
                picker.ColorChanged += delegate { changed++; };
                picker.Value = 0.5;
                AreEqual(1, changed, "HSV 变动回写颜色并广播 ColorChanged");
                AreEqual((byte)128, picker.Color.R, "明度 0.5 把红分量折到 128");

                Color parsed;
                AreEqual(true, FluentColorPicker.TryParseHex("#1A2B3C", out parsed), "带 # 的六位可解析");
                AreEqual((byte)0x1A, parsed.R, "逐段取字节");
                AreEqual(false, FluentColorPicker.TryParseHex("12345", out parsed), "位数不足判失败");
                AreEqual(false, FluentColorPicker.TryParseHex("gggggg", out parsed), "非十六进制判失败");
                Color hsv = FluentColorPicker.HsvToRgb(120, 1, 1);
                AreEqual(Colors.Lime, hsv, "HsvToRgb 绿分量对照");
            });

            Check("封面视图：列数行数换算与选中钳位", delegate
            {
                FluentCoverView view = new FluentCoverView();
                AreEqual(new Size(140, 116), view.ItemSize, "块尺寸默认 140×116");
                view.ItemSize = new Size(10, 10);
                AreEqual(new Size(FluentCoverView.MinimumItemSize, FluentCoverView.MinimumItemSize), view.ItemSize, "块尺寸两轴下限 24");
                view.Gap = -6;
                AreEqual(0, view.Gap, "负间距收敛为 0");
                for (int i = 0; i < 5; i++)
                {
                    view.Items.Add(null, "块" + i.ToString());
                }

                AreEqual(5, view.ItemCount, "条目进集合");
                view.Columns = 2;
                AreEqual(3, view.RowCount, "5 块 2 列排 3 行");
                int selectedChanged = 0;
                view.SelectedIndexChanged += delegate { selectedChanged++; };
                view.SelectedIndex = 9;
                AreEqual(4, view.SelectedIndex, "越界下标钳到最后一块");
                True(ReferenceEquals(view.Items[4], view.SelectedItem), "SelectedItem 与下标同步");
                view.SelectedIndex = -3;
                AreEqual(-1, view.SelectedIndex, "负下标收敛为 -1（无选中）");
                view.SelectedIndex = 1;
                AreEqual(3, selectedChanged, "每次真实改选都广播 SelectedIndexChanged");
            });

            Check("封面流：参数钳位与步进停边", delegate
            {
                FluentCoverFlow flow = new FluentCoverFlow();
                AreEqual(new Size(150, 112), flow.ItemSize, "块尺寸默认 150×112");
                flow.Overlap = 200;
                AreEqual(100, flow.Overlap, "叠放比例钳到 100");
                flow.NeighbourScale = 10;
                AreEqual(FluentCoverFlow.MinimumNeighbourScale, flow.NeighbourScale, "邻块缩放下限 40");
                flow.Perspective = 150;
                AreEqual(FluentCoverFlow.MaximumPerspective, flow.Perspective, "透视上限 100");
                for (int i = 0; i < 4; i++)
                {
                    flow.Items.Add(null, "帧" + i.ToString());
                }

                AreEqual(0, flow.SelectedIndex, "首批条目落地即自动聚焦首块");
                flow.SelectNext();
                AreEqual(1, flow.SelectedIndex, "步进向前一块");
                flow.SelectNext();
                flow.SelectNext();
                AreEqual(3, flow.SelectedIndex, "步进逐块推进");
                flow.SelectNext();
                AreEqual(3, flow.SelectedIndex, "到尾停住不回绕");
                flow.SelectPrevious();
                AreEqual(2, flow.SelectedIndex, "上一步回退");
                True(ReferenceEquals(flow.Items[2], flow.SelectedItem), "SelectedItem 跟随下标");
            });

            Check("聊天气泡：Placement 决定占位侧与尾巴、测量封顶 MaxContentWidth", delegate
            {
                FluentChatBubble bubble = new FluentChatBubble();
                AreEqual(FluentChatPlacement.Left, bubble.Placement, "默认在对方一侧");
                AreEqual("Message", bubble.Text, "默认正文取蓝本占位");
                bubble.MaxContentWidth = 10;
                AreEqual(FluentChatBubble.MinimumMaxContentWidth, bubble.MaxContentWidth, "正文宽度下限 80");
                bubble.MaxContentWidth = 800;
                bubble.Text = "冒烟测试文本";

                bubble.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double withAvatar = bubble.DesiredSize.Width;
                True(withAvatar > 0, "文本测量结果不为零");
                bubble.ShowAvatar = false;
                bubble.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                AreEqual(withAvatar - (FluentChatBubble.AvatarBox + FluentChatBubble.AvatarGap), bubble.DesiredSize.Width, "收掉头像让出 32+8 的头部空间");
                bubble.ShowAvatar = true;
                bubble.Placement = FluentChatPlacement.Right;
                bubble.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double mineNoTail = bubble.DesiredSize.Width;
                bubble.ShowTail = true;
                bubble.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                AreEqual(mineNoTail + FluentChatBubble.TailWidth, bubble.DesiredSize.Width, "尾巴只在朝头像的一侧外探 7");
            });

            Check("对比滑块：百分比钳位与变化事件", delegate
            {
                FluentCompareSlider slider = new FluentCompareSlider();
                AreEqual(50.0, slider.Value, "分割线默认停在正中");
                slider.Value = 150;
                AreEqual(100.0, slider.Value, "越上界钳到 100");
                slider.Value = -3;
                AreEqual(0.0, slider.Value, "越下界钳到 0");
                int changed = 0;
                slider.ValueChanged += delegate { changed++; };
                slider.Value = 30;
                slider.Value = 30;
                AreEqual(1, changed, "等值赋值不再重复发事件");
                AreEqual(Stretch.Uniform, slider.ImageLayout, "铺排默认等比居中");
                slider.CornerRadius = -4;
                AreEqual(0.0, slider.CornerRadius, "负圆角按 0 处理");
            });

            Check("帧预览滑块：量程夹取、帧数下限与预览尺寸钳位", delegate
            {
                FluentPreviewSlider slider = new FluentPreviewSlider();
                AreEqual(0.0, slider.Value, "默认停在量程下端");
                slider.Maximum = 50;
                slider.Value = 80;
                AreEqual(50.0, slider.Value, "Value 钳在 Minimum..Maximum");
                slider.Minimum = 60;
                True(slider.Maximum >= slider.Minimum, "抬下限时上限被同向保护");
                slider.Minimum = 0;
                slider.Maximum = 100;
                slider.FrameCount = 0;
                AreEqual(1, slider.FrameCount, "帧数下限 1（整图即一帧）");
                slider.PreviewWidth = 10;
                AreEqual(32, slider.PreviewWidth, "预览宽下限 32");
                slider.PreviewHeight = 5;
                AreEqual(24, slider.PreviewHeight, "预览高下限 24");
                int changed = 0;
                slider.ValueChanged += delegate { changed++; };
                slider.Value = 20;
                slider.Value = 20;
                AreEqual(1, changed, "等值重放只发一次事件");
            });

            Check("动图宿主：无源不可播、静态图单帧、帧号兜底（帧推进依赖定时器，只测状态机）", delegate
            {
                FluentGifImage gif = new FluentGifImage();
                AreEqual(0, gif.FrameCount, "未赋图时帧表为空");
                AreEqual(false, gif.CanAnimate, "无源不可播");
                AreEqual(0, gif.FrameIndex, "帧号从 0 起");
                gif.Play();
                AreEqual(false, gif.IsPlaying, "未加载完成时 Play 不起表");
                gif.Pause();

                gif.Image = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, new byte[16], 8);
                AreEqual(1, gif.FrameCount, "静态位图按单帧兜底");
                AreEqual(false, gif.CanAnimate, "单帧谈不上逐帧");
                gif.Play();
                AreEqual(false, gif.IsPlaying, "单帧不起定时器");
                AreEqual(0, gif.FrameIndex, "静态图帧号恒 0");
                gif.CornerRadius = -6;
                AreEqual(0, gif.CornerRadius, "负圆角收敛为 0");
                AreEqual(true, gif.AutoPlay, "默认自动播放");
            });

            Check("托盘图标：注册状态机与释放兜底（不真正挂到通知区域，只测纯逻辑）", delegate
            {
                FluentNotifyIcon icon = new FluentNotifyIcon();
                AreEqual(false, icon.IsRegistered, "初始未注册");
                AreEqual(false, icon.Visible, "可见性即注册态");
                icon.Visible = false;
                AreEqual(false, icon.IsRegistered, "重复隐藏是空操作");
                icon.Unregister();
                icon.TooltipText = null;
                AreEqual(string.Empty, icon.TooltipText, "提示文字 null 归一成空串");
                AreEqual(TimeSpan.FromSeconds(3), icon.BalloonTimeout, "气球默认停留 3 秒");
                AreEqual(true, icon.FocusOnLeftClick, "左键唤窗默认开");
                AreEqual(true, icon.MenuOnRightClick, "右键弹菜单默认开");

                FluentContextMenu menu = new FluentContextMenu();
                menu.Items.Add(new MenuItem { Header = "显示主窗" });
                menu.Items.Add(new MenuItem { Header = "退出" });
                icon.Menu = menu;
                AreEqual(2, icon.Menu.Items.Count, "菜单模型原样挂上");
                icon.ShowBalloonTip(TimeSpan.FromSeconds(1));
                AreEqual(false, icon.IsRegistered, "未注册时弹气球被静默吞掉");
                icon.Dispose();
                icon.Dispose();
                icon.Visible = true;
                AreEqual(false, icon.IsRegistered, "释放后注册请求是空操作，不炸托盘");
            });

            Check("蓝本事件名：开关族 CheckedChanged 与三态 CheckStateChanged", delegate
            {
                int changed = 0;
                int stateChanged = 0;
                var check = Host(new FluentCheckBox());
                check.CheckedChanged += delegate { changed++; };
                check.CheckStateChanged += delegate { stateChanged++; };
                check.IsChecked = true;
                AreEqual(1, changed, "勾上一次抛一次 CheckedChanged");
                AreEqual(1, stateChanged, "同一变化也抛一次 CheckStateChanged");
                check.IsChecked = null;
                AreEqual(2, changed, "蓝本在任意状态变化时成对抛，这里照做");
                AreEqual(2, stateChanged, "不确定态仍算三态变化");
                check.IsChecked = true;
                AreEqual(3, changed, "三次变化成对抛满");
                AreEqual(3, stateChanged, "从不确定态回到勾选");

                var radio = Host(new FluentRadioButton());
                int radioChanged = 0;
                radio.CheckedChanged += delegate { radioChanged++; };
                radio.IsChecked = true;
                radio.IsChecked = false;
                AreEqual(2, radioChanged, "单选按钮的选中态变化成对抛出");

                var toggle = Host(new FluentToggleButton());
                int toggleChanged = 0;
                toggle.CheckedChanged += delegate { toggleChanged++; };
                toggle.IsChecked = true;
                toggle.IsChecked = true;
                AreEqual(1, toggleChanged, "重复赋值不算变化");

                var sw = Host(new FluentToggleSwitch());
                int switchChanged = 0;
                sw.CheckedChanged += delegate { switchChanged++; };
                sw.IsChecked = true;
                AreEqual(1, switchChanged, "开关拨动抛 CheckedChanged");
            });

            Check("进度按钮：总量非正回落到 1 而非 100", delegate
            {
                var button = Host(new FluentProgressButton());
                AreEqual(100d, button.ProgressMaximum, "默认总量 100");
                button.ProgressMaximum = 0;
                AreEqual(1d, button.ProgressMaximum, "归零按蓝本回落到 1");
                button.ProgressMaximum = -8;
                AreEqual(1d, button.ProgressMaximum, "负总量同样回落到 1");
                button.ProgressValue = 5;
                AreEqual(1d, button.ProgressValue, "总量为 1 时进度值被夹到上限");
            });

            Check("选项卡：AddTab 一次给足表头与内容并自动选中首项", delegate
            {
                var tabs = Host(new FluentTabControl());
                AreEqual(-1, tabs.SelectedIndex, "空控件无选中");
                var page = tabs.AddTab("首页", new FluentLabel { Text = "内容" });
                AreEqual(1, tabs.Items.Count, "页签进集合");
                AreEqual(0, tabs.SelectedIndex, "首个页签自动选中");
                AreEqual("首页", page.Header);
                True(page.Content is FluentLabel, "内容原样挂上");
                tabs.AddTab("第二页", null);
                AreEqual(0, tabs.SelectedIndex, "后续页签不抢选中");
            });

            Check("树视图：SelectedNode 可写，深层赋值会展开祖先链", delegate
            {
                var leaf = new FluentTreeNode { Text = "孙节点" };
                var child = new FluentTreeNode { Text = "子节点" };
                child.Nodes.Add(leaf);
                var root = new FluentTreeNode { Text = "根节点" };
                root.Nodes.Add(child);

                var tree = new FluentTreeView();
                tree.Items.Add(root);
                HostShown(tree);

                int raised = 0;
                tree.SelectedNodeChanged += delegate { raised++; };
                tree.SelectedNode = leaf;
                AreEqual(leaf, tree.SelectedNode, "选中落到深层节点");
                AreEqual(true, raised > 0, "赋值过程抛 SelectedNodeChanged");

                tree.SelectedNode = null;
                AreEqual(null, tree.SelectedNode, "传 null 取消选中");

                tree.SelectedNode = new FluentTreeNode { Text = "不在树里" };
                AreEqual(null, tree.SelectedNode, "树外节点是空操作，不抛异常");
            });

            Check("圆角图片：半径强制夹取、裁剪几何与直角时解除裁剪", delegate
            {
                var box = Host(new FluentPictureBox
                {
                    Source = new DrawingImage(new GeometryDrawing(Brushes.SteelBlue, null, new RectangleGeometry(new Rect(0, 0, 110, 66)))),
                    Width = 110,
                    Height = 66
                });
                AreEqual(0, box.CornerRadius, "默认直角不裁剪");
                AreEqual(Stretch.Uniform, box.Stretch, "默认等比缩放，对齐蓝本 PictureBoxSizeMode.Zoom");
                True(box.Clip == null, "半径 0 时不设裁剪几何");

                box.CornerRadius = 12;
                box.Measure(new Size(110, 66));
                box.Arrange(new Rect(0, 0, 110, 66));
                RectangleGeometry clip = box.Clip as RectangleGeometry;
                True(clip != null, "半径大于 0 时按最终尺寸切圆角矩形");
                AreEqual(12d, clip.RadiusX, "横向半径跟随");
                AreEqual(12d, clip.RadiusY, "纵向半径跟随");
                AreEqual(new Rect(0, 0, 110, 66), clip.Rect, "裁剪范围是排版后的实际尺寸");

                box.CornerRadius = -5;
                box.Measure(new Size(110, 66));
                box.Arrange(new Rect(0, 0, 110, 66));
                AreEqual(0, box.CornerRadius, "负半径被强制夹到 0，属性读回也是合法值");
                True(box.Clip == null, "夹回 0 后裁剪解除");
            });

            Check("状态栏：条带常量、DockPanel 容器与顶部分隔线", delegate
            {
                AreEqual(28d, FluentStatusBar.DefaultMinHeight, "条带高取蓝本写死的 28px");

                var left = new FluentLabel { Text = "就绪" };
                var right = new FluentButton { Content = "详情" };
                var bar = new FluentStatusBar();
                bar.Items.Add(left);
                bar.Items.Add(right);
                Host(bar);
                // ItemsControl 的条目面板在样式应用后的那一次排版里才建，Host 的排版早于样式，补一次
                bar.Measure(new Size(320, FluentStatusBar.DefaultMinHeight));
                bar.Arrange(new Rect(0, 0, 320, FluentStatusBar.DefaultMinHeight));

                True(bar.Template != null, "默认样式来自 Generic.xaml");
                AreEqual(28d, bar.MinHeight, "条带最小高生效");
                AreEqual(ApplicationThemeManager.Palette.SolidBackgroundFillSecondary, ColorOf(bar.Background), "次要底色跟随主题");

                Border frame = FindByType(bar, typeof(Border), delegate (DependencyObject d)
                {
                    Border b = (Border)d;
                    return b.BorderThickness.Top > 0;
                }) as Border;
                True(frame != null, "顶边有分隔线");
                AreEqual(0d, frame.BorderThickness.Left, "只画顶边");
                AreEqual(0d, frame.BorderThickness.Bottom, "只画顶边");
                True(frame.Child is ItemsPresenter, "分隔线里装条目呈现器");

                DockPanel host = FindByType(bar, typeof(DockPanel), delegate { return true; }) as DockPanel;
                True(host != null, "条目面板是 DockPanel");
                AreEqual(false, host.LastChildFill, "末位不填充，右侧条目才贴得到边");
                True(ReferenceEquals(host.Children[0], left) && ReferenceEquals(host.Children[1], right),
                    "UIElement 条目直接进面板，不套 ContentPresenter");
            });
            Check("下拉框：蓝本的 DroppedDown / OpenDropDown / CloseDropDown / SelectedText", delegate
            {
                var combo = new FluentComboBox
                {
                    Width = 180,
                    DisplayMemberPath = "Name",
                    ItemsSource = new List<ComboCity>
                    {
                        new ComboCity { Name = "北京", Code = "BJ" },
                        new ComboCity { Name = "上海", Code = "SH" }
                    }
                };
                HostShown(combo);
                combo.UpdateLayout();

                AreEqual(false, combo.DroppedDown, "默认收起");
                combo.OpenDropDown();
                AreEqual(true, combo.DroppedDown, "OpenDropDown 之后状态跟随 IsDropDownOpen");
                combo.CloseDropDown();
                AreEqual(false, combo.DroppedDown, "CloseDropDown 收起");
                AreEqual(string.Empty, combo.SelectedText, "未选中时是空串");
                combo.SelectedIndex = 1;
                AreEqual("上海", combo.SelectedText, "SelectedText 按 DisplayMemberPath 取显示文字");

                var plain = new FluentComboBox { Width = 140 };
                plain.Items.Add(new FluentComboBoxItem { Content = "乙" });
                HostShown(plain);
                plain.SelectedIndex = 0;
                AreEqual("乙", plain.SelectedText, "自备容器时取内容文字");
            });

            Check("列表框：SelectedIndices 按下标给出选中项", delegate
            {
                var list = new FluentListBox { Width = 160, Height = 120, SelectionMode = SelectionMode.Multiple };
                list.Items.Add("甲");
                list.Items.Add("乙");
                list.Items.Add("丙");
                HostShown(list);
                list.UpdateLayout();

                var picked = new List<int>();
                foreach (int index in list.SelectedIndices)
                {
                    picked.Add(index);
                }
                AreEqual(0, picked.Count, "未选中时给出空集合");

                list.SelectedItems.Add("乙");
                list.SelectedItems.Add("丙");
                picked.Clear();
                foreach (int index in list.SelectedIndices)
                {
                    picked.Add(index);
                }
                AreEqual(2, picked.Count, "多选给出两项");
                AreEqual(1, picked[0], "按下标升序");
                AreEqual(2, picked[1], "按下标升序");

                list.SelectedItems.Clear();
                list.SelectedIndex = 0;
                picked.Clear();
                foreach (int index in list.SelectedIndices)
                {
                    picked.Add(index);
                }
                AreEqual(1, picked.Count, "单选只有一项");
                AreEqual(0, picked[0], "下标就是选中行");
            });

            Check("树视图：RootNodes 与 Items 同源，Rebuild 不丢选中", delegate
            {
                var leaf = new FluentTreeNode { Text = "孙节点" };
                var child = new FluentTreeNode { Text = "子节点" };
                child.Nodes.Add(leaf);
                var root = new FluentTreeNode { Text = "根节点" };
                root.Nodes.Add(child);

                var tree = new FluentTreeView();
                tree.RootNodes.Add(root);
                True(ReferenceEquals(tree.RootNodes, tree.Items), "RootNodes 就是 Items");
                HostShown(tree);
                tree.UpdateLayout();

                tree.SelectedNode = leaf;
                AreEqual(leaf, tree.SelectedNode, "先把选中放到深层节点");

                tree.Rebuild();
                AreEqual(leaf, tree.SelectedNode, "Rebuild 之后按对象引用还原选中");
                AreEqual(1, tree.Items.Count, "条目没被重建弄丢");

                tree.Items.Clear();
                tree.ItemsSource = new List<FluentTreeNode> { root };
                tree.Rebuild();
                AreEqual(1, tree.Items.Count, "换绑数据源时走 ItemsSource 重挂分支");
                tree.ItemsSource = null;
            });

            Check("选项卡：TabPages 与 Items 同源，可按蓝本写法直接加页", delegate
            {
                var tabs = Host(new FluentTabControl());
                tabs.TabPages.Add(new FluentTabItem("首页", null));
                tabs.TabPages.Add(new FluentTabItem("设置", null));
                True(ReferenceEquals(tabs.TabPages, tabs.Items), "返回的是同一个集合");
                AreEqual(2, tabs.TabPages.Count, "加了两页");
                AreEqual(-1, tabs.SelectedIndex, "和蓝本一致：直接加页不抢选中，要自动选中用 AddTab");
                tabs.TabPages.RemoveAt(0);
                AreEqual("设置", ((FluentTabItem)tabs.TabPages[0]).Header, "摘掉首页后剩下的就是原第二页");
            });

            Check("页签视图：AddPage 绕过 TabAdding 登记，Page 是 Tab 的别名", delegate
            {
                var view = Host(new FluentTabView());
                int adding = 0;
                view.TabAdding += delegate(object sender, TabViewTabAddingEventArgs e)
                {
                    adding++;
                    True(ReferenceEquals(e.Page, e.Tab), "Adding 事件里 Page 与 Tab 同一对象");
                };

                view.AddPage(new FluentTabViewItem { Title = "手动登记" });
                AreEqual(0, adding, "AddPage 不抛 TabAdding");
                AreEqual(1, view.Pages.Count, "Pages 与 Items 同源");
                AreEqual("手动登记", ((FluentTabViewItem)view.Items[0]).Title, "没给标题就留页签自己的");
                AreEqual(0, view.SelectedIndex, "首条登记自动选中");

                view.AddPage(new FluentTabViewItem(), "标题覆盖");
                AreEqual("标题覆盖", ((FluentTabViewItem)view.Items[1]).Title, "AddPage 的标题生效");

                view.AddPage((FluentTabViewItem)view.Items[1], "重复登记");
                AreEqual(2, view.Pages.Count, "已在条带里的页签不再重复登记");

                view.AddTab(new FluentTabViewItem(), "第三");
                AreEqual(1, adding, "AddTab 才抛 TabAdding");
                AreEqual(2, view.SelectedIndex, "AddTab 把新页签选中");

                bool closingSeen = false;
                view.TabClosing += delegate(object sender, TabViewTabClosingEventArgs e)
                {
                    closingSeen = true;
                    True(ReferenceEquals(e.Page, e.Tab), "Closing 事件里 Page 与 Tab 同一对象");
                    e.Cancel = true;
                };
                view.CloseTab((FluentTabViewItem)view.Items[0]);
                True(closingSeen, "CloseTab 抛 TabClosing");
                AreEqual(3, view.Pages.Count, "被否决的关闭不摘页签");
            });

            Check("标签容器：Tags 是只读视图，增删仍走 AddTag / RemoveTag", delegate
            {
                var box = Host(new FluentTagContainer());
                box.AddTag("甲");
                box.AddTag("乙");
                AreEqual(2, box.Tags.Count, "Tags 跟着 Items 走");
                System.Collections.Generic.IList<FluentTag> view = (System.Collections.Generic.IList<FluentTag>)box.Tags;
                True(view.IsReadOnly, "只读视图，对齐蓝本的 ReadOnlyCollection");

                bool threw = false;
                try
                {
                    view.Add(new FluentTag());
                }
                catch (NotSupportedException)
                {
                    threw = true;
                }
                True(threw, "往只读视图里塞芯片会抛 NotSupportedException");

                box.RemoveTag(box.Items[0]);
                AreEqual(1, box.Tags.Count, "摘掉一枚后视图同步");
                box.ClearTags();
                AreEqual(0, box.Tags.Count, "ClearTags 一起清掉");
            });

            Check("掩码文本框：ValidateText 未填齐给 null，填齐按格式口径取值", delegate
            {
                FluentMaskedTextBox box = Host(new FluentMaskedTextBox { Mask = "00/0000" });
                True(box.ValidateText() == null, "空值必填位没填齐");

                box.Text = "1234";
                True(box.ValidateText() == null, "只填四位仍不完整");

                box.Text = "123456";
                object value = box.ValidateText();
                True(value is string, "填齐后返回字符串");
                AreEqual("12/3456", (string)value, "默认口径保留字面量");

                box.TextMaskFormat = MaskFormat.ExcludePromptAndLiterals;
                AreEqual("123456", (string)box.ValidateText(), "换口径后按新格式取值");
            });

            Check("富文本框：Select 按纯文本下标给选区，Clear 清空文档", delegate
            {
                FluentRichTextBox box = Host(new FluentRichTextBox());
                box.Text = "第一段\n第二段";

                box.Select(0, 3);
                AreEqual("第一段", box.SelectedText, "段内按下标取长度");
                box.Select(1, 2);
                AreEqual("一段", box.SelectedText, "偏移按字符逐个走");
                box.Select(2, 2);
                True(box.SelectedText.StartsWith("段", StringComparison.Ordinal), "跨段选区从段尾字符开始");
                box.Select(3, 1);
                True(box.SelectedText.Length > 0, "段落分隔也算一个可选字符");
                box.Select(0, 0);
                AreEqual(0, box.SelectedText.Length, "零宽选区没有文字");

                box.Clear();
                AreEqual(string.Empty, box.Text, "Clear 之后没内容");
                AreEqual(false, box.HasText, "HasText 跟随清空");

                bool threw = false;
                try
                {
                    box.Select(-1, 1);
                }
                catch (ArgumentOutOfRangeException)
                {
                    threw = true;
                }
                True(threw, "负下标抛 ArgumentOutOfRangeException");
            });
            Check("列表框：蓝本的 DataSource / DisplayMember / ValueMember / MultiSelect", delegate
            {
                var list = new FluentListBox { Width = 160, Height = 120, DisplayMember = "Name", ValueMember = "Code" };
                list.DataSource = new List<ComboCity>
                {
                    new ComboCity { Name = "北京", Code = "BJ" },
                    new ComboCity { Name = "上海", Code = "SH" }
                };
                HostShown(list);
                list.UpdateLayout();

                AreEqual(2, list.Items.Count, "DataSource 转交 ItemsSource 后进条目集合");
                AreEqual("Name", list.DisplayMemberPath, "DisplayMember 是原生名的别名");
                AreEqual("Code", list.SelectedValuePath, "ValueMember 同理");
                list.SelectedIndex = 1;
                AreEqual("SH", list.SelectedValue, "SelectedValue 按 ValueMember 取值");

                AreEqual(false, list.MultiSelect, "默认单选");
                list.MultiSelect = true;
                AreEqual(SelectionMode.Multiple, list.SelectionMode, "MultiSelect 置真切到多选");
                AreEqual(true, list.MultiSelect, "Extended 也算多选");
                list.MultiSelect = false;
                AreEqual(SelectionMode.Single, list.SelectionMode, "关掉回到单选");

                list.DataSource = null;
                AreEqual(0, list.Items.Count, "清空数据源");
            });

            Check("下拉框：DataSource 支持 DataSet + DataMember（按蓝本反射展平）", delegate
            {
                var data = new System.Data.DataSet();
                System.Data.DataTable table = data.Tables.Add("Cities");
                table.Columns.Add("Name", typeof(string));
                table.Columns.Add("Code", typeof(string));
                table.Rows.Add("北京", "BJ");
                table.Rows.Add("上海", "SH");

                var combo = new FluentComboBox { Width = 160, DisplayMember = "Name", ValueMember = "Code" };
                HostShown(combo);
                combo.DataSource = data;
                combo.UpdateLayout();
                AreEqual(1, combo.Items.Count, "没给 DataMember 时按原生口径枚举 DataSet 里的表（只有一张）");

                combo.DataMember = "Cities";
                combo.UpdateLayout();
                AreEqual(2, combo.Items.Count, "按表名取 DefaultView 后是两行数据");
                combo.SelectedIndex = 0;
                AreEqual("北京", combo.SelectedText, "行数据按 DisplayMember 取字");
                AreEqual("BJ", combo.SelectedValue, "行数据按 ValueMember 取值");

                var plain = new FluentComboBox { Width = 160 };
                plain.DataSource = 42;
                AreEqual(null, plain.ItemsSource, "解析不出集合的数据源等同没给（蓝本不抛）");
            });

            Check("页签视图：SelectedPage 与 SelectedTab 同一个页签", delegate
            {
                var view = Host(new FluentTabView());
                var first = view.AddTab(new FluentTabViewItem { Title = "一" }, null);
                view.AddTab(new FluentTabViewItem { Title = "二" }, null);
                True(ReferenceEquals(view.SelectedPage, view.SelectedTab), "读取口径同源");

                view.SelectedPage = first;
                AreEqual(first, view.SelectedTab, "赋值落到 SelectedTab");
                view.SelectedPage = null;
                AreEqual(null, view.SelectedTab, "传 null 取消选中");
            });

            Check("滚动视图：ScrollOffset 就是纵向偏移的蓝本别名", delegate
            {
                var inner = new StackPanel();
                for (int i = 0; i < 6; i++)
                {
                    inner.Children.Add(new Border { Height = 100, Background = Brushes.White });
                }

                var scroll = new FluentScrollViewer
                {
                    Width = 200,
                    Height = 200,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = inner
                };
                HostShown(scroll);
                scroll.UpdateLayout();
                AreEqual(0d, scroll.ScrollOffset, "默认在顶部");

                scroll.ScrollOffset = 120;
                scroll.UpdateLayout();
                AreEqual(120d, scroll.VerticalOffset, "赋值即纵向滚动");

                scroll.ScrollOffset = 9999;
                scroll.UpdateLayout();
                True(Math.Abs(scroll.ScrollOffset - scroll.ScrollableHeight) < 0.01,
                    "超出范围夹到最大偏移（offset=" + scroll.ScrollOffset + " scrollable=" + scroll.ScrollableHeight + "）");
            });

            Check("窗口：BackdropType 与 WindowBackdrop 同源", delegate
            {
                var window = new FluentWindow();
                AreEqual(WindowBackdropType.Mica, window.WindowBackdrop, "默认 Mica");
                window.BackdropType = WindowBackdropType.None;
                AreEqual(WindowBackdropType.None, window.WindowBackdrop, "别名写回同一属性");
                AreEqual(WindowBackdropType.None, window.BackdropType, "读取也同源");
            });

            Check("穿梭框：Items 是源侧集合的蓝本别名", delegate
            {
                var transfer = Host(new FluentTransfer());
                transfer.Items = new List<string> { "甲", "乙" };
                AreEqual(2, transfer.SourceItems.Count, "赋值落到源侧");
                transfer.TargetItems = new List<string> { "丙" };
                AreEqual(2, transfer.Items.Count, "读取仍是源侧，不混目标侧");
            });

            Check("富文本框：SelectionStart / SelectionLength / SelectedRtf 跟随选区", delegate
            {
                FluentRichTextBox box = Host(new FluentRichTextBox());
                box.Text = "第一段\n第二段";

                box.Select(1, 2);
                AreEqual(1, box.SelectionStart, "起点按下标读回");
                AreEqual(2, box.SelectionLength, "长度按下标读回");

                box.SelectionStart = 4;
                AreEqual(4, box.SelectionStart, "改起点后读回一致");
                AreEqual(2, box.SelectionLength, "只动起点，长度不变");

                box.Select(0, 3);
                string rtf = box.SelectedRtf;
                True(rtf.Contains("rtf1"), "选区能导出 RTF");
                box.Select(box.Text.Length, 0);
                box.SelectedRtf = rtf;
                True(box.Text.EndsWith("第一段", StringComparison.Ordinal), "RTF 插回末尾后内容按原样回来");

                box.Select(0, 0);
                AreEqual(string.Empty, box.SelectedRtf, "空选区没有 RTF");
            });

            Check("蓝本文字别名：芯片 Text 走 Content、徽标 Text 走 Status、码框 Text 走 Password", delegate
            {
                var tag = Host(new FluentTag());
                tag.Text = "标签";
                AreEqual("标签", tag.Content, "赋值写到 Content");
                AreEqual("标签", tag.Text, "读取同源");
                tag.Content = 42;
                AreEqual("42", tag.Text, "非字符串内容按 ToString 回读");
                tag.Content = null;
                AreEqual(string.Empty, tag.Text, "空内容给空串");

                var shield = Host(new FluentShield());
                shield.Text = "passing";
                AreEqual("passing", shield.Status, "徽标的 Text 就是结论段");
                shield.Status = "failing";
                AreEqual("failing", shield.Text, "反向同源");

                var pin = Host(new FluentPinBox());
                pin.Text = "1234";
                AreEqual("1234", pin.Password, "码框的 Text 就是码值");
                pin.Password = "9";
                AreEqual("9", pin.Text, "打码与否都不影响取值");
            });

            Check("复选框：ThreeState 与 IsThreeState 同源", delegate
            {
                var box = Host(new FluentCheckBox());
                AreEqual(false, box.ThreeState, "默认两态");
                box.ThreeState = true;
                AreEqual(true, box.IsThreeState, "赋值落到原生属性");
                box.IsThreeState = false;
                AreEqual(false, box.ThreeState, "读取同源");
            });

            Check("列表框：TextSelector 逐条给行文字", delegate
            {
                var list = new FluentListBox { Width = 160, Height = 120, DisplayMember = "Name" };
                list.ItemsSource = new List<ComboCity>
                {
                    new ComboCity { Name = "北京", Code = "BJ" },
                    new ComboCity { Name = "上海", Code = "SH" }
                };
                HostShown(list);
                list.UpdateLayout();

                ListBoxItem first = list.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
                True(first != null, "容器已生成");
                True(!(first.Content is string), "没给委托时不改容器内容");

                list.TextSelector = delegate (object o) { return "城:" + ((ComboCity)o).Name; };
                list.UpdateLayout();
                AreEqual((object)"城:北京", ((ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)).Content, "行内容按委托出字");
                AreEqual("城:上海", list.GetItemText(list.Items[1]), "取字口径同一条路");

                list.TextSelector = null;
                list.UpdateLayout();
                True(ReferenceEquals(((ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)).Content, list.Items[0]), "撤掉委托后回填条目本身，DisplayMember 继续生效");
            });

            Check("下拉框：TextSelector 同时管选择框与下拉行", delegate
            {
                var combo = new FluentComboBox { Width = 180, DisplayMember = "Name" };
                combo.ItemsSource = new List<ComboCity>
                {
                    new ComboCity { Name = "北京", Code = "BJ" },
                    new ComboCity { Name = "上海", Code = "SH" }
                };
                HostShown(combo);
                combo.UpdateLayout();

                combo.SelectedIndex = 1;
                AreEqual("上海", combo.SelectedText, "没给委托时按 DisplayMember 出字");

                combo.TextSelector = delegate (object o) { return "选:" + ((ComboCity)o).Name; };
                combo.UpdateLayout();
                AreEqual("选:上海", combo.SelectedText, "委托优先于 DisplayMember（蓝本同口径）");

                ContentPresenter site = FindByType(combo, typeof(ContentPresenter), delegate (DependencyObject d)
                {
                    return ((FrameworkElement)d).Name == "ContentSite";
                }) as ContentPresenter;
                True(site != null, "拿到选择框内容位");

                TextBlock box = FindByType(site, typeof(TextBlock), delegate (DependencyObject d) { return true; }) as TextBlock;
                True(box != null, "内容位里有文字");
                AreEqual("选:上海", box.Text, "选择框按委托出字");

                combo.TextSelector = null;
                combo.UpdateLayout();
                TextBlock plain = FindByType(site, typeof(TextBlock), delegate (DependencyObject d) { return true; }) as TextBlock;
                AreEqual("上海", plain == null ? null : plain.Text, "撤掉委托回到 DisplayMember 口径");
            });

            Check("TextSelector 压过 DisplayMemberPath 时行里真能出字（不是只改了 Content）", delegate
            {
                List<ComboCity> cities = new List<ComboCity>
                {
                    new ComboCity { Name = "北京", Code = "BJ" },
                    new ComboCity { Name = "上海", Code = "SH" }
                };

                var list = new FluentListBox { Width = 160, Height = 120, DisplayMemberPath = "Name" };
                list.ItemsSource = cities;
                HostShown(list);
                list.UpdateLayout();
                AreEqual("北京", CellText(list.ItemContainerGenerator.ContainerFromIndex(0)), "没给委托时按 DisplayMemberPath 出字");

                list.TextSelector = delegate (object o) { return "城:" + ((ComboCity)o).Name; };
                list.UpdateLayout();
                AreEqual("城:北京", CellText(list.ItemContainerGenerator.ContainerFromIndex(0)),
                    "委托生效即摘掉框架为 DisplayMemberPath 挂的模板选择器，行按委托出字");

                list.TextSelector = null;
                list.UpdateLayout();
                AreEqual("北京", CellText(list.ItemContainerGenerator.ContainerFromIndex(0)), "撤掉委托后路径口径原样回来");

                var combo = new FluentComboBox { Width = 160, DisplayMemberPath = "Name" };
                combo.ItemsSource = cities;
                HostShown(combo);
                combo.IsDropDownOpen = true;
                combo.UpdateLayout();
                AreEqual("北京", CellText(combo.ItemContainerGenerator.ContainerFromIndex(0)), "下拉行按 DisplayMemberPath 出字");
                combo.TextSelector = delegate (object o) { return "选:" + ((ComboCity)o).Name; };
                combo.UpdateLayout();
                AreEqual("选:北京", CellText(combo.ItemContainerGenerator.ContainerFromIndex(0)), "下拉行同样按委托出字");
                combo.IsDropDownOpen = false;

                var drop = new FluentDropDownList { Width = 160, Height = 120 };
                drop.DisplayMember = "Name";
                drop.DataSource = cities;
                HostShown(drop);
                drop.UpdateLayout();
                AreEqual("北京", CellText(drop.ItemContainerGenerator.ContainerFromIndex(0)), "裸下拉按 DisplayMember 出字");
                drop.TextSelector = delegate (object o) { return "覆:" + ((ComboCity)o).Name; };
                drop.UpdateLayout();
                AreEqual("覆:北京", CellText(drop.ItemContainerGenerator.ContainerFromIndex(0)), "裸下拉的委托取字也真出字");
            });

            Check("列表视图：蓝本的 DetailsView / Columns / SubItemSelector", delegate
            {
                var view = new FluentListView { Width = 260, Height = 160 };
                view.ItemsSource = new List<ComboCity>
                {
                    new ComboCity { Name = "北京", Code = "BJ" },
                    new ComboCity { Name = "上海", Code = "SH" }
                };
                HostShown(view);
                view.UpdateLayout();
                AreEqual(null, view.View, "默认单列模式，不自动生成视图");

                view.Columns.Add("名称");
                view.Columns.Add("编码");
                AreEqual(null, view.View, "没开 DetailsView 时只攒标题（蓝本 HasHeader 同样要看 DetailsView）");

                view.SubItemSelector = delegate (object o)
                {
                    ComboCity city = (ComboCity)o;
                    return new[] { city.Name, city.Code };
                };
                view.DetailsView = true;
                view.UpdateLayout();
                GridView grid = view.View as GridView;
                True(grid != null && grid.Columns.Count == 2, "开关联动生成两列");
                AreEqual("名称", grid == null ? null : grid.Columns[0].Header as string, "表头用攒下的标题");
                AreEqual(30.0, view.ItemHeight, "多列行高与蓝本一致");
                double half = (view.ActualWidth - 8.0) / 2.0;
                True(grid != null && Math.Abs(grid.Columns[0].Width - half) < 0.01,
                    "列宽按蓝本口径均分可视宽度（列宽 " + (grid == null ? 0 : grid.Columns[0].Width) + "，半宽 " + half + "）");

                TextBlock cell = FindByType(view, typeof(TextBlock), delegate (DependencyObject d) { return ((TextBlock)d).Text == "BJ"; }) as TextBlock;
                True(cell != null, "单元格按 SubItemSelector 出字");

                view.Columns.Add("第三");
                grid = view.View as GridView;
                AreEqual(3, grid == null ? 0 : grid.Columns.Count, "加标题即时重建列");
                view.UpdateLayout();
                double third = (view.ActualWidth - 8.0) / 3.0;
                True(grid != null && Math.Abs(grid.Columns[2].Width - third) < 0.01, "重建后列宽按新列数重算");

                view.DetailsView = false;
                AreEqual(null, view.View, "关掉即摘掉自动视图");

                view.DetailsView = true;
                view.Columns.Clear();
                AreEqual(null, view.View, "没有标题时不出表头");
            });

            Check("原生滚动条也吃本库隐式样式（不再退回经典箭头条）", delegate
            {
                var native = Host(new ScrollBar { Orientation = Orientation.Vertical });
                native.UpdateLayout();
                AreEqual(14.0, native.Width, "竖向原生条按本库度量给宽");
                Thumb thumb = FindByType(native, typeof(Thumb), delegate { return true; }) as Thumb;
                True(thumb != null && Math.Abs(thumb.Width - 6.0) < 0.01, "套的是本库的细条模板（滑块 6 DIP）");

                var wide = Host(new ScrollBar { Orientation = Orientation.Horizontal });
                wide.UpdateLayout();
                AreEqual(14.0, wide.Height, "横向原生条按本库度量给高");
            });

            Check("滑块只沿数轴设最短，跨轴宽度不被 Min 顶回 24", delegate
            {
                // 断的是 Min 值与按轨道约束量出来的 DesiredSize，不是 Width：模板里 Width=6 是本地值，
                // 样式里多一条 MinWidth=24 照样把实测宽顶到 24，只读 Width 会一路绿灯，
                // 条却溢出 14 的轨道压在内容上。
                var up = Host(new ScrollBar { Orientation = Orientation.Vertical });
                Thumb upThumb = FindByType(up, typeof(Thumb), delegate { return true; }) as Thumb;
                True(upThumb != null, "竖向条找得到滑块");
                AreEqual(0.0, upThumb.GetValue(FrameworkElement.MinWidthProperty), "竖向滑块不设横向最短");
                AreEqual(24.0, upThumb.GetValue(FrameworkElement.MinHeightProperty), "竖向滑块只兜数轴最短");
                upThumb.Measure(new Size(14, 200));
                AreEqual(6.0, upThumb.DesiredSize.Width, "按轨道宽度量后滑块仍是 6 DIP");

                var side = Host(new ScrollBar { Orientation = Orientation.Horizontal });
                Thumb sideThumb = FindByType(side, typeof(Thumb), delegate { return true; }) as Thumb;
                True(sideThumb != null, "横向条找得到滑块");
                AreEqual(24.0, sideThumb.GetValue(FrameworkElement.MinWidthProperty), "横向滑块只兜数轴最短");
                AreEqual(0.0, sideThumb.GetValue(FrameworkElement.MinHeightProperty), "横向滑块不设纵向最短");
                sideThumb.Measure(new Size(200, 14));
                AreEqual(6.0, sideThumb.DesiredSize.Height, "按轨道高度量后滑块仍是 6 DIP");
            });

            Check("滑块沿数轴不越出轨道：轨道按滑块实际长度把起点夹回来", delegate
            {
                // 上一例断的是跨轴，这里断数轴：原生 Track 用「没被最短夹过」的逻辑长度算偏移，
                // MinHeight 在夹最终尺寸时才生效，于是末端顶出轨道、压在翻页箭头甚至条自身边界上。
                // 所以只能量实测几何（TranslatePoint + RenderSize），读 Min / DesiredSize 都看不见。
                // 承载要用真窗口：Host 只手动量排不 Show，模板部件拿不到 RenderSize。
                var up = new FluentScrollBar
                {
                    Orientation = Orientation.Vertical,
                    Minimum = 0,
                    Maximum = 1000,
                    ViewportSize = 10,
                    Value = 1000,
                    Height = 120
                };
                HostShown(up);
                Track upTrack = FindByType(up, typeof(Track), delegate { return true; }) as Track;
                Thumb upThumb = FindByType(up, typeof(Thumb), delegate { return true; }) as Thumb;
                True(upTrack is FluentScrollBarTrack, "竖向轨道换成自定义轨道");
                True(upThumb.RenderSize.Height > 0 && upTrack.RenderSize.Height > 0,
                    "承载窗量到了实际尺寸：滑块 " + upThumb.RenderSize.Height + " / 轨道 " + upTrack.RenderSize.Height);
                double upEnd = upThumb.TranslatePoint(new Point(0, 0), upTrack).Y + upThumb.RenderSize.Height;
                True(upEnd <= upTrack.RenderSize.Height + 0.01,
                    "纵向滑块末端不越过轨道：" + upEnd + " vs 轨道 " + upTrack.RenderSize.Height);
                True(Math.Abs(upThumb.RenderSize.Height - 24.0) < 0.01, "最短 24 仍然保留");
                True(Math.Abs(upThumb.RenderSize.Width - 6.0) < 0.01, "重排不动跨轴尺寸，仍 6 DIP");

                var side = new FluentScrollBar
                {
                    Orientation = Orientation.Horizontal,
                    Minimum = 0,
                    Maximum = 1000,
                    ViewportSize = 10,
                    Value = 1000,
                    Width = 120
                };
                HostShown(side);
                Track sideTrack = FindByType(side, typeof(Track), delegate { return true; }) as Track;
                Thumb sideThumb = FindByType(side, typeof(Thumb), delegate { return true; }) as Thumb;
                True(sideTrack is FluentScrollBarTrack, "横向轨道换成自定义轨道");
                double sideEnd = sideThumb.TranslatePoint(new Point(0, 0), sideTrack).X + sideThumb.RenderSize.Width;
                True(sideEnd <= sideTrack.RenderSize.Width + 0.01,
                    "横向滑块末端不越过轨道：" + sideEnd + " vs 轨道 " + sideTrack.RenderSize.Width);
                True(Math.Abs(sideThumb.RenderSize.Width - 24.0) < 0.01, "最短 24 仍然保留");

                var native = new ScrollBar
                {
                    Orientation = Orientation.Vertical,
                    Minimum = 0,
                    Maximum = 20000,
                    ViewportSize = 10,
                    Value = 20000,
                    Height = 120
                };
                HostShown(native);
                Track nativeTrack = FindByType(native, typeof(Track), delegate { return true; }) as Track;
                Thumb nativeThumb = FindByType(native, typeof(Thumb), delegate { return true; }) as Thumb;
                True(nativeTrack is FluentScrollBarTrack, "原生条共用同一份轨道实现");
                double nativeEnd = nativeThumb.TranslatePoint(new Point(0, 0), nativeTrack).Y + nativeThumb.RenderSize.Height;
                True(nativeEnd <= nativeTrack.RenderSize.Height + 0.01, "原生条同样不越界：" + nativeEnd);
            });

            Check("Dynamic 条拖动期间不淡出：守卫看的是滑块拖动，不是条自身捕获", delegate
            {
                var bar = Host(new FluentScrollBar
                {
                    Orientation = Orientation.Vertical,
                    Minimum = 0,
                    Maximum = 1000,
                    ViewportSize = 10,
                    Value = 500,
                    Height = 200,
                    Dynamic = true,
                    Timeout = 200
                });
                bar.UpdateLayout();
                Thumb thumb = FindByType(bar, typeof(Thumb), delegate { return true; }) as Thumb;
                True(thumb != null, "找得到滑块");
                True(!bar.IsMouseCaptured, "拖动时捕获归滑块，条自身没有捕获（旧守卫正是判错在这里）");

                var started = new DragStartedEventArgs(0.0, 800.0);
                started.RoutedEvent = Thumb.DragStartedEvent;
                started.Source = thumb;
                thumb.RaiseEvent(started);
                AreEqual(true, PrivateField(bar, "_dragging"), "DragStarted 置起拖动标记");
                typeof(FluentScrollBar).GetMethod("FadeOut", PrivateInstance).Invoke(bar, null);
                AreEqual(false, PrivateField(bar, "_faded"), "拖动期间不启动淡出");

                var completed = new DragCompletedEventArgs(0.0, 0.0, false);
                completed.RoutedEvent = Thumb.DragCompletedEvent;
                completed.Source = thumb;
                thumb.RaiseEvent(completed);
                AreEqual(false, PrivateField(bar, "_dragging"), "DragCompleted 放下拖动标记");
                typeof(FluentScrollBar).GetMethod("FadeOut", PrivateInstance).Invoke(bar, null);
                AreEqual(true, PrivateField(bar, "_faded"), "拖动结束后恢复淡出");
            });

            Check("Dynamic 条拖到一半被拆树不卡在揭示态：Unloaded 顺带清拖动标记", delegate
            {
                // 关页签、收浮层都会把条整块拆出树，此时滑块的 DragCompleted 未必还能冒泡到条上。
                // 标记留着就再也淡不出去——条会赖在不透明的揭示态，且没有任何用户动作能救回来。
                var bar = new FluentScrollBar
                {
                    Orientation = Orientation.Vertical,
                    Minimum = 0,
                    Maximum = 1000,
                    ViewportSize = 10,
                    Value = 500,
                    Height = 200,
                    Dynamic = true,
                    Timeout = 200
                };
                HostShown(bar);
                Thumb thumb = FindByType(bar, typeof(Thumb), delegate { return true; }) as Thumb;
                True(thumb != null, "找得到滑块");
                var started = new DragStartedEventArgs(0.0, 800.0);
                started.RoutedEvent = Thumb.DragStartedEvent;
                started.Source = thumb;
                thumb.RaiseEvent(started);
                AreEqual(true, PrivateField(bar, "_dragging"), "拖动标记已置起");

                Window root = _roots[_roots.Count - 1];
                root.Content = null;
                PumpDispatcher(120);
                root.Close();
                AreEqual(false, PrivateField(bar, "_dragging"), "拆树后拖动标记被清掉");

                typeof(FluentScrollBar).GetMethod("RestartTimer", PrivateInstance).Invoke(bar, null);
                PumpDispatcher(420);
                AreEqual(true, PrivateField(bar, "_faded"), "淡出通道恢复，不再被卡住");
            });

            Check("自绘封面不把跨边界的块画到控件外：整段绘制裁进自身矩形", delegate
            {
                // WPF 控件默认 ClipToBounds=false，而蓝本的 GDI+ Graphics 天生裁在客户区里。
                // 照搬绘制算术后，跨底边的半块会画到兄弟控件身上，只能量像素——读几何属性看不见。
                var canvas = new Canvas { Width = 320, Height = 420 };
                var cover = new FluentCoverView { Width = 240, Height = 120, Columns = 3, Gap = 8, ItemSize = new Size(60, 44) };
                for (int i = 0; i < 24; i++)
                {
                    cover.Items.Add(null, "条目 " + i);
                }

                Canvas.SetLeft(cover, 40);
                Canvas.SetTop(cover, 40);
                canvas.Children.Add(cover);
                canvas.Measure(new Size(320, 420));
                canvas.Arrange(new Rect(0, 0, 320, 420));
                canvas.UpdateLayout();
                var offsetProperty = (DependencyProperty)typeof(FluentCoverView)
                    .GetField("ScrollOffsetProperty", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    .GetValue(null);
                cover.SetValue(offsetProperty, 47.0);
                canvas.UpdateLayout();

                int stride;
                byte[] pixels = RenderPixels(canvas, out stride);
                int rows = pixels.Length / stride;
                int bottom = (int)(40 + cover.ActualHeight);
                True(cover.ActualHeight > 0, "封面拿到了实际高度：" + cover.ActualHeight);
                int inside = 0;
                for (int y = 40; y < bottom; y++)
                {
                    for (int x = 40; x < 280; x++)
                    {
                        if (pixels[y * stride + x * 4 + 3] > 8)
                        {
                            inside++;
                        }
                    }
                }

                True(inside > 200, "框内确有落墨，断言不是空过：" + inside);
                int bleed = 0;
                for (int y = bottom + 1; y < rows; y++)
                {
                    for (int x = 40; x < 280; x++)
                    {
                        if (pixels[y * stride + x * 4 + 3] > 8)
                        {
                            bleed++;
                        }
                    }
                }

                AreEqual(0, bleed, "底边以下零落墨（不裁剪时实测外溢 746 px）");
            });

            Check("自绘控件批量测框外落墨：越界绘制一律裁进自身矩形", delegate
            {
                // 蓝本的 GDI+ Graphics 天生裁在客户区里，WPF 控件默认 ClipToBounds=false。
                // 照搬绘制算术后，跨底边的半行、贴边的把手会画到兄弟控件身上；读几何属性看不见，只能按父级坐标数像素。
                var offenders = new List<string>();
                foreach (SelfDrawProbe probe in SelfDrawProbes())
                {
                    int inside;
                    int bleed;
                    MeasureBoxInk(probe.Build(), out inside, out bleed);
                    if (inside < 30)
                    {
                        offenders.Add(probe.Name + " 框内无落墨（取样无效）");
                    }
                    else if (bleed > 0)
                    {
                        offenders.Add(probe.Name + " 框外落墨 " + bleed + " px");
                    }
                }

                AreEqual("", offenders.Count == 0 ? "" : string.Join(" | ", offenders.ToArray()), "全部自绘控件框外零落墨");
            });

            Check("自绘控件批量测框外落墨：取样器看得见越界（反向对照）", delegate
            {
                int inside;
                int bleed;
                MeasureBoxInk(new BleedProbeControl { Width = 200, Height = 100 }, out inside, out bleed);
                True(inside > 15000, "框内落墨可测：" + inside);
                True(bleed > 5000, "故意越界 30 的控件被量出框外落墨：" + bleed);
            });

            Check("界面文案：取词表按宿主 UI 文化给中英两套词", delegate
            {
                System.Globalization.CultureInfo original = System.Threading.Thread.CurrentThread.CurrentUICulture;
                try
                {
                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
                    True(UiText.PreferChinese, "zh-CN 判为中文取词");
                    AreEqual("确定", UiText.Confirm, "中文确认词");
                    AreEqual("取消", UiText.Cancel, "中文取消词");
                    AreEqual("页签 3", UiText.TabFallback(3), "中文兜底页签名");
                    AreEqual("确定|是|否|重试|中止|忽略", UiText.Get("OK") + "|" + UiText.Get("Yes") + "|" + UiText.Get("No") + "|" + UiText.Get("Retry") + "|" + UiText.Get("Abort") + "|" + UiText.Get("Ignore"), "中文按钮词");
                    AreEqual("关闭|加载中...|搜索|可选项|已选项|开|关|选择日期|选择日期时间", UiText.Get("Close") + "|" + UiText.Get("Loading") + "|" + UiText.Get("Search") + "|" + UiText.Get("Available") + "|" + UiText.Get("Selected") + "|" + UiText.Get("On") + "|" + UiText.Get("Off") + "|" + UiText.Get("PickDate") + "|" + UiText.Get("PickDateTime"), "中文标题与占位词");

                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
                    True(!UiText.PreferChinese, "en-US 走英文取词");
                    AreEqual("OK", UiText.Confirm, "英文确认词与蓝本同字面");
                    AreEqual("Cancel", UiText.Cancel, "英文取消词");
                    AreEqual("Tab 3", UiText.TabFallback(3), "英文兜底页签名");
                    AreEqual("Next page", UiText.Get("NextPage"), "只给模板用的键也走同一张表");
                    AreEqual("Next page", UiText.Get("nextpage"), "键名大小写不敏感");
                    AreEqual("OK|Yes|No|Retry|Abort|Ignore", UiText.Get("OK") + "|" + UiText.Get("Yes") + "|" + UiText.Get("No") + "|" + UiText.Get("Retry") + "|" + UiText.Get("Abort") + "|" + UiText.Get("Ignore"), "英文按钮词与蓝本同字面");
                    AreEqual("Close|Loading...|Search|Available|Selected|On|Off|Pick a date|Pick a date and time", UiText.Get("Close") + "|" + UiText.Get("Loading") + "|" + UiText.Get("Search") + "|" + UiText.Get("Available") + "|" + UiText.Get("Selected") + "|" + UiText.Get("On") + "|" + UiText.Get("Off") + "|" + UiText.Get("PickDate") + "|" + UiText.Get("PickDateTime"), "英文标题与占位词与蓝本同字面");
                    AreEqual("NotInTable", UiText.Get("NotInTable"), "表外键原样返回，不在模板实例化途中抛");
                    AreEqual(string.Empty, UiText.Get(null), "null 键给空串");

                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
                    var chinese = new System.Collections.Generic.List<string>();
                    foreach (string key in UiText.Keys)
                    {
                        chinese.Add(UiText.Get(key));
                    }

                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
                    int slot = 0;
                    foreach (string key in UiText.Keys)
                    {
                        string english = UiText.Get(key);
                        True(!string.IsNullOrEmpty(english), key + " 的英文词非空");
                        True(!string.Equals(chinese[slot], english, StringComparison.Ordinal), key + " 中英两词不同");
                        slot++;
                    }

                    True(slot >= 26, "表里 26 个键全覆盖");
                }
                finally
                {
                    System.Threading.Thread.CurrentThread.CurrentUICulture = original;
                }
            });

            Check("界面文案：默认值、XAML 取词与模板加载时机都按口径生效", delegate
            {
                // 依赖属性默认值在类型初始化（进程内首次使用该控件）时定词，基准取进程启动时的文化
                System.Threading.Thread.CurrentThread.CurrentUICulture = InitialUiCulture;
                var picker = new FluentCalendarWithClock();
                AreEqual(UiText.Confirm, picker.ConfirmText, "确认按钮默认取自取词表");
                AreEqual(UiText.Cancel, picker.CancelText, "取消按钮默认取自取词表");

                const string snippet =
                    "<Button xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"" +
                    " xmlns:ui=\"http://schemas.wpfui-common/2026/xaml\"" +
                    " ToolTip=\"{ui:UiText NewTab}\" />";

                System.Globalization.CultureInfo original = System.Threading.Thread.CurrentThread.CurrentUICulture;
                try
                {
                    // XAML 里的扩展在每次解析时取词
                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
                    AreEqual("New tab", ((Button)System.Windows.Markup.XamlReader.Parse(snippet)).ToolTip, "宿主写 {ui:UiText} 按英文取词");
                    var enTabs = Host(new FluentTabView { Width = 320, Height = 180 });
                    AreEqual("Tab 1", enTabs.AddTab().Title, "英文宿主下新建页签给英文兜底名");

                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
                    AreEqual("新建页签", ((Button)System.Windows.Markup.XamlReader.Parse(snippet)).ToolTip, "同一份 XAML 换文化即换词");
                    var zhTabs = Host(new FluentTabView { Width = 320, Height = 180 });
                    AreEqual("页签 1", zhTabs.AddTab().Title, "换中文宿主后新建页签跟着换词");

                    // 库自带模板的文案在模板首次加载时定词，同进程内不再重取：
                    // 两次实例化跨文化也必须同词，且词必须来自取词表
                    var firstCarousel = Host(new FluentCarousel { Width = 320, Height = 160 });
                    firstCarousel.Items.Add(new FluentCarouselItem { Title = "第一页" });
                    firstCarousel.UpdateLayout();
                    object firstTip = NamedElement(firstCarousel, "PART_NextButton").ToolTip;
                    True((string)firstTip == "下一页" || (string)firstTip == "Next page", "模板提示取自取词表");

                    System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
                    var secondCarousel = Host(new FluentCarousel { Width = 320, Height = 160 });
                    secondCarousel.Items.Add(new FluentCarouselItem { Title = "第一页" });
                    secondCarousel.UpdateLayout();
                    AreEqual(firstTip, NamedElement(secondCarousel, "PART_NextButton").ToolTip, "模板文案按首次加载时的文化定，运行期换文化不重取");
                }
                finally
                {
                    System.Threading.Thread.CurrentThread.CurrentUICulture = original;
                }
            });

            Check("界面文案：对话框与选择控件的默认文字也走取词表", delegate
            {
                // 这八处原本是写死的英文原词，现在按宿主 UI 文化取词；
                // 默认值同样在类型初始化时定，基准取进程启动时的文化
                System.Threading.Thread.CurrentThread.CurrentUICulture = InitialUiCulture;
                AreEqual(UiText.Get("Close"), new FluentContentDialog().CloseButtonText, "内容对话框关闭键默认取词");
                AreEqual(UiText.Get("Loading"), new FluentLoadingScreen().LoadingText, "加载遮罩提示默认取词");
                AreEqual(UiText.Get("Search"), new FluentSearchBar().PlaceholderText, "搜索框占位默认取词");
                AreEqual(UiText.Get("PickDate"), new FluentCalendarDatePicker().PlaceholderText, "日期选取器占位默认取词");

                var transfer = new FluentTransfer();
                AreEqual(UiText.Get("Available"), transfer.SourceTitle, "穿梭框源侧标题默认取词");
                AreEqual(UiText.Get("Selected"), transfer.TargetTitle, "穿梭框目标侧标题默认取词");

                var toggle = new FluentToggleSwitch();
                AreEqual(UiText.Get("On"), toggle.OnContent, "开关勾选文字默认取词");
                AreEqual(UiText.Get("Off"), toggle.OffContent, "开关未勾选文字默认取词");
            });


            Check("脏值回归：时间轴吸附取整后再夹一次，末点不会被顶出量程", delegate
            {
                // Maximum/Step 落在 .5 上时 Math.Round 取偶会把端点推到量程外（23.75/0.5=47.5→24）
                var bar = new FluentTimeBar { Minimum = 0, Maximum = 23.75, Step = 0.5 };
                HostShown(bar);
                bar.Select(0, 1);
                bar.ShiftSelection(30);
                AreEqual(23.75, bar.SelectionEnd, "平移到尽头时末点停在 23.75");
                True(bar.SelectionStart < bar.SelectionEnd, "平移之后选区仍非空");

                bar.Step = double.NaN;
                True(Math.Abs(bar.Step - 0.0001) < 1e-9, "步长 NaN 抬到下限");
                bar.Step = 0;
                True(Math.Abs(bar.Step - 0.0001) < 1e-9, "步长 0 抬到下限");
                bar.Step = -2;
                True(Math.Abs(bar.Step - 0.0001) < 1e-9, "负步长抬到下限");
                True(!double.IsNaN(bar.SelectionEnd), "脏步长不把选区染成 NaN");

                bar.Maximum = double.NaN;
                AreEqual(23.75, bar.Maximum, "量程末端的 NaN 退回上一值");
                bar.Minimum = double.PositiveInfinity;
                AreEqual(0.0, bar.Minimum, "量程起点的无穷退回上一值");
            });

            Check("脏值回归：区间滑块的量程与端点都不收非有限值", delegate
            {
                var slider = new FluentRangeSlider { Minimum = 0, Maximum = 100, LowerValue = 20, UpperValue = 70 };
                HostShown(slider);
                slider.LowerValue = double.NaN;
                AreEqual(20.0, slider.LowerValue, "起点 NaN 退回上一值");
                slider.UpperValue = double.PositiveInfinity;
                AreEqual(70.0, slider.UpperValue, "终点无穷退回上一值");
                slider.Minimum = double.NaN;
                AreEqual(0.0, slider.Minimum, "量程起点同样守住");
                slider.Maximum = double.NaN;
                AreEqual(100.0, slider.Maximum, "量程终点同样守住");
                slider.Minimum = 90;
                AreEqual(90.0, slider.LowerValue, "起点抬高后原终点被夹进新量程");
                AreEqual(90.0, slider.UpperValue, "终点不会落在起点之前");
                slider.TickFrequency = double.NaN;
                AreEqual(0.0, slider.TickFrequency, "刻度间隔 NaN 按不画刻度处理");
            });

            Check("脏值回归：内部夹取走 SetCurrentValue，宿主的 TwoWay 绑定不被替换掉", delegate
            {
                // 夹取回写若用 CLR 赋值，宿主的本地值槽会被顶掉，绑定当场断掉且不再回写
                var anchor = new Grid { Width = 90 };
                var bar = new FluentTimeBar { Minimum = 0, Maximum = 10, Step = 0.5 };
                HostShown(bar);
                bar.SetBinding(FluentTimeBar.SelectionEndProperty, new Binding("Width") { Source = anchor, Mode = BindingMode.TwoWay });
                True(BindingOperations.GetBindingExpression(bar, FluentTimeBar.SelectionEndProperty) != null, "绑定挂上了");
                AreEqual(10.0, bar.SelectionEnd, "初值越界就夹到量程终点");
                AreEqual(10.0, anchor.Width, "夹取结果回写给绑定源");

                bar.Select(0, 40);
                AreEqual(10.0, bar.SelectionEnd, "再次越界仍夹在终点");
                True(BindingOperations.GetBindingExpression(bar, FluentTimeBar.SelectionEndProperty) != null, "夹取之后绑定仍挂在原处");
                AreEqual(10.0, anchor.Width, "回写通道没断");

                bar.Select(double.NaN, double.NaN);
                True(!double.IsNaN(bar.SelectionEnd), "NaN 选区被退回，不留在属性上");
                True(BindingOperations.GetBindingExpression(bar, FluentTimeBar.SelectionEndProperty) != null, "脏值回退也不解绑");

                var host = new FluentRangeSlider { Minimum = 0, Maximum = 100, LowerValue = 10, UpperValue = 90 };
                var slider = new FluentRangeSlider();
                HostShown(slider);
                slider.SetBinding(FluentRangeSlider.MaximumProperty, new Binding("UpperValue") { Source = host, Mode = BindingMode.TwoWay });
                slider.Minimum = 95;
                AreEqual(95.0, slider.Maximum, "起点越过终点时终点被顶上去");
                True(BindingOperations.GetBindingExpression(slider, FluentRangeSlider.MaximumProperty) != null, "量程交接没有把宿主的绑定顶掉");
                AreEqual(95.0, host.UpperValue, "交接后的量程回写绑定源");
            });

            Check("脏值回归：容器与面板的非有限参数一律收敛", delegate
            {
                var split = new FluentSplitContainer();
                HostShown(split);
                split.Pane1MinSize = double.NaN;
                AreEqual(0.0, split.Pane1MinSize, "分栏下限 NaN 收 0");
                split.Pane2MinSize = double.PositiveInfinity;
                AreEqual(0.0, split.Pane2MinSize, "分栏下限无穷收 0");
                split.SplitterWidth = double.PositiveInfinity;
                AreEqual(FluentSplitContainer.DefaultSplitterWidth, split.SplitterWidth, "分隔条宽度给无穷退回默认厚度");

                var ribbon = new FluentRibbon();
                HostShown(ribbon);
                ribbon.CommandHeight = double.NaN;
                AreEqual(40.0, ribbon.CommandHeight, "命令行高 NaN 落到下限 40");
                ribbon.CommandHeight = double.PositiveInfinity;
                AreEqual(40.0, ribbon.CommandHeight, "命令行高无穷落到下限 40");

                var grid = new FluentGridView();
                HostShown(grid);
                grid.TileSize = new Size(double.NaN, double.PositiveInfinity);
                AreEqual(new Size(24, 24), grid.TileSize, "图块尺寸两轴都落回下限");

                var cover = new FluentCoverView();
                cover.ItemSize = new Size(double.PositiveInfinity, 120);
                AreEqual(new Size(FluentCoverView.MinimumItemSize, 120), cover.ItemSize, "块尺寸只夹非有限的那一轴");

                var group = new FluentButtonGroup { Gap = double.NaN };
                HostShown(group);
                AreEqual(0.0, group.Gap, "按钮组间距 NaN 按 0 处理");
                group.Gap = double.MaxValue;
                AreEqual(FluentButtonGroup.MaxGap, group.Gap, "间距上限 4096");
                var panel = new FluentButtonGroupPanel { Gap = double.PositiveInfinity };
                HostShown(panel);
                AreEqual(FluentButtonGroup.MaxGap, panel.Gap, "面板版同样夹上限");
                group.UpdateLayout();
                True(!double.IsNaN(group.DesiredSize.Width) && !double.IsInfinity(group.DesiredSize.Width), "测出来的期望尺寸有限");
            });

            Check("脏值回归：气泡正文宽度和图块间距都不会把布局量成 NaN 或无穷", delegate
            {
                var bubble = new FluentChatBubble { MaxContentWidth = double.NaN, Text = "一段中文正文" };
                HostShown(bubble);
                AreEqual(FluentChatBubble.MinimumMaxContentWidth, bubble.MaxContentWidth, "NaN 正文宽落到下限而不是留在属性上");
                bubble.UpdateLayout();
                True(!double.IsNaN(bubble.DesiredSize.Width) && !double.IsInfinity(bubble.DesiredSize.Width), "量出来的期望尺寸有限");

                bubble.MaxContentWidth = double.PositiveInfinity;
                AreEqual(FluentChatBubble.MinimumMaxContentWidth, bubble.MaxContentWidth, "无穷正文宽同样落到下限");

                var grid = new FluentGridView { Spacing = double.MaxValue };
                HostShown(grid);
                AreEqual(FluentGridView.MaxSpacing, grid.Spacing, "间距被压到上限 4096");
                grid.UpdateLayout();
                True(!double.IsInfinity(grid.DesiredSize.Width), "图块面板不再量出无穷宽");
                grid.Spacing = double.NaN;
                AreEqual(0.0, grid.Spacing, "NaN 间距按 0 处理");
            });

            Check("脏值回归：星级评分与进度按钮的极端参数不会画不出来", delegate
            {
                var rating = new FluentRatingControl { Maximum = int.MaxValue, Width = 200, Height = 28 };
                HostShown(rating);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                int stride;
                RenderPixels(rating, out stride);
                watch.Stop();
                True(watch.ElapsedMilliseconds < 3000, "星数被灌爆时渲染及时收手（" + watch.ElapsedMilliseconds + "ms）");
                rating.Maximum = 0;
                AreEqual(1, rating.Maximum, "星数下限 1");
                rating.Maximum = 5;
                rating.Value = 99;
                AreEqual(5, rating.Value, "分值夹到星数");

                var button = new FluentProgressButton { ProgressMaximum = 100, ProgressValue = 30 };
                HostShown(button);
                button.ProgressValue = double.NaN;
                AreEqual(30.0, button.ProgressValue, "进度值 NaN 退回上一值");
                button.ProgressMaximum = double.NaN;
                AreEqual(1.0, button.ProgressMaximum, "非有限的进度总量退回 1");
                button.ProgressMaximum = 0;
                AreEqual(1.0, button.ProgressMaximum, "总量 0 同样退回 1");
                True(button.ProgressValue >= 0 && button.ProgressValue <= button.ProgressMaximum, "进度值始终留在可用区间内");

                var password = new FluentPasswordBox();
                HostShown(password);
                password.UpdateLayout();
                password.MaxLength = -1;
                AreEqual(0, password.MaxLength, "负长度按「不限制」处理而不是抛给原生密码框");
                password.MaxLength = int.MinValue;
                AreEqual(0, password.MaxLength, "极小值同样按不限制处理");
                password.Password = "secret";
                AreEqual("secret", password.Password, "不限制时照常写入");
            });

            Check("标题栏：重复套用模板不再叠挂按钮宿主的 Loaded", delegate
            {
                var bar = new FluentTitleBar();
                HostShown(bar);
                bar.UpdateLayout();
                var host = NamedElement(bar, "PART_CaptionButtons") as Panel;
                True(host != null, "模板里能找到按钮宿主");
                bar.ApplyTemplate();
                int count = host.Children.Count;
                True(count >= 3, "可缩放窗口给满三键（实际 " + count + "）");
                bar.ApplyTemplate();
                bar.ApplyTemplate();
                AreEqual(count, host.Children.Count, "再套几次模板按钮数不变");
            });

            Check("选择器壳：键盘聚焦与失焦都会立刻重绘焦点环", delegate
            {
                var picker = new FluentDatePicker { Width = 240, Height = 32 };
                var grabber = new FluentTextBox { Width = 120, Height = 32 };
                var stack = new StackPanel { Orientation = Orientation.Vertical };
                stack.Children.Add(picker);
                stack.Children.Add(grabber);
                HostShown(stack);
                picker.UpdateLayout();

                Keyboard.Focus(picker);
                RaiseKey(picker, Key.F1);
                True(picker.IsKeyboardFocused, "日期框可被键盘聚焦");
                picker.UpdateLayout();
                int stride;
                byte[] keyed = RenderPixels(picker, out stride);

                Keyboard.Focus(grabber);
                True(!picker.IsKeyboardFocused, "焦点已交棒给文本框");
                picker.UpdateLayout();
                byte[] blurred = RenderPixels(picker, out stride);
                int left = DiffInk(keyed, blurred, stride, 0, (int)picker.ActualWidth - 1, 0, (int)picker.ActualHeight - 1);
                True(left > 20, "失焦后焦点环的落墨被清掉（差 " + left + " 点，为 0 就是环粘在壳上）");
            });

            Check("封面视图：键盘聚焦与失焦都会立刻重绘焦点环", delegate
            {
                var view = new FluentCoverView { Width = 360, Height = 200 };
                for (int i = 0; i < 4; i++)
                {
                    view.Items.Add(null, "块" + i.ToString());
                }

                var grabber = new FluentTextBox { Width = 120, Height = 28 };
                var stack = new StackPanel { Orientation = Orientation.Vertical };
                stack.Children.Add(view);
                stack.Children.Add(grabber);
                HostShown(stack);
                view.UpdateLayout();

                Keyboard.Focus(view);
                view.SelectedIndex = 1;
                RaiseKey(view, Key.Left);
                AreEqual(0, view.SelectedIndex, "方向键步进一块");
                view.UpdateLayout();
                int stride;
                byte[] keyed = RenderPixels(view, out stride);

                Keyboard.Focus(grabber);
                True(!view.IsKeyboardFocused, "焦点已交棒");
                view.UpdateLayout();
                byte[] blurred = RenderPixels(view, out stride);
                int left = DiffInk(keyed, blurred, stride, 0, (int)view.ActualWidth - 1, 0, (int)view.ActualHeight - 1);
                True(left > 20, "失焦后块上的焦点环落墨被清掉（差 " + left + " 点）");
            });

            Check("轮播：幻灯片内容里的按钮不会被当成指示器圆点", delegate
            {
                var carousel = new FluentCarousel { Width = 320, Height = 160 };
                for (int i = 0; i < 3; i++)
                {
                    carousel.Items.Add(new FluentCarouselItem(null, "第" + (i + 1).ToString() + "页"));
                }

                HostShown(carousel);
                carousel.UpdateLayout();
                var slides = NamedElement(carousel, FluentCarousel.PartSlideHost) as ItemsControl;
                var dots = NamedElement(carousel, FluentCarousel.PartIndicatorHost) as ItemsControl;
                True(slides != null && dots != null, "幻灯片与圆点两个宿主都在");

                // 条目内容里的按钮同样继承到条目作 DataContext，靠的正是「是否在指示器宿主里」这条判定。
                // 幻灯片宿主是 ItemsSource 驱动的，塞不进去，就把它外面那层面板当宿主用
                DependencyObject node = VisualTreeHelper.GetParent(slides);
                Panel shell = null;
                while (node != null && !ReferenceEquals(node, carousel))
                {
                    shell = node as Panel ?? shell;
                    node = VisualTreeHelper.GetParent(node);
                }

                True(shell != null, "轮播模板里找得到承载面板");
                var probe = new Button { DataContext = carousel.Items[2] };
                shell.Children.Add(probe);
                carousel.UpdateLayout();
                carousel.SelectedIndex = 0;
                probe.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, probe));
                AreEqual(0, carousel.SelectedIndex, "指示器之外的按钮不跳页");

                var dot = FindByType(dots, typeof(Button), delegate { return true; }) as Button;
                True(dot != null, "指示器宿主里长出真按钮");
                dot.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, dot));
                AreEqual(0, carousel.SelectedIndex, "圆点自身仍被认下（第一颗即当前页）");
                shell.Children.Remove(probe);
            });

            Check("属性网格：编辑器内的二次点击交还给编辑器放光标", delegate
            {
                var subject = new SmokeGridSubject();
                var grid = new FluentPropertyGrid { SelectedObject = subject };
                HostShown(grid);
                grid.UpdateLayout();
                True(grid.SelectProperty("名称"), "按显示名选中名称行");
                RaiseKey(grid, Key.F2);
                var editor = PrivateField(grid, "_editor") as UIElement;
                True(editor != null, "F2 唤起了行内编辑器");

                var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                    Source = editor
                };
                editor.RaiseEvent(args);
                AreEqual(false, args.Handled, "点编辑器自身不被网格吃掉（吃掉就放不了光标）");
                True(PrivateField(grid, "_editor") != null, "这次点击没有顺手提交编辑器");
            });

            Check("脏值回归：面板的间距与内缩被灌脏也不再抛「不是有效值」", delegate
            {
                // 强制回调一旦把 0 装箱成 Int32，属性系统随后按 double 校验，宿主写 XAML 直接吃 ArgumentException
                var wrap = new FluentWrapPanel();
                HostShown(wrap);
                wrap.Children.Add(new TextBlock { Text = "甲" });
                wrap.Children.Add(new TextBlock { Text = "乙" });
                wrap.ItemSpacing = -1;
                AreEqual(0.0, wrap.ItemSpacing, "负的行内空隙收 0");
                wrap.RowSpacing = double.NaN;
                AreEqual(0.0, wrap.RowSpacing, "NaN 的行间空隙收 0");
                wrap.RowSpacing = double.PositiveInfinity;
                AreEqual(0.0, wrap.RowSpacing, "正无穷的行间空隙同样收 0");
                wrap.Padding = new Thickness(double.NaN, -3, double.PositiveInfinity, 400);
                AreEqual(0.0, wrap.Padding.Left, "NaN 的内缩按 0");
                AreEqual(FluentLayoutPanel.MaxPadding, wrap.Padding.Right, "正无穷的内缩压到上限");
                AreEqual(0.0, wrap.Padding.Top, "负内缩按 0");
                wrap.UpdateLayout();
                True(Finite(wrap.DesiredSize.Width) && Finite(wrap.DesiredSize.Height), "脏参数下依旧量得出有限尺寸");

                var uniform = new FluentUniformGrid { Rows = 2 };
                HostShown(uniform);
                uniform.Children.Add(new TextBlock { Text = "甲" });
                uniform.Gap = double.NaN;
                AreEqual(0.0, uniform.Gap, "均分面板的缝隙 NaN 收 0");
                uniform.Gap = double.MaxValue;
                True(!double.IsInfinity(uniform.Gap) && !double.IsNaN(uniform.Gap), "极大的缝隙原样保留（面板按可用宽度均分，不会被它顶爆）");
                uniform.UpdateLayout();
                True(Finite(uniform.DesiredSize.Width) && Finite(uniform.DesiredSize.Height), "极大缝隙下均分面板仍量得出有限尺寸");

                var circle = new FluentCirclePanel();
                HostShown(circle);
                circle.Children.Add(new TextBlock { Text = "甲" });
                circle.Radius = double.NaN;
                AreEqual(0.0, circle.Radius, "半径 NaN 收 0");
                circle.AngleStep = -30;
                AreEqual(0.0, circle.AngleStep, "负的步进角收 0");

                var honeycomb = new FluentHoneycombPanel();
                HostShown(honeycomb);
                honeycomb.Children.Add(new TextBlock { Text = "甲" });
                honeycomb.Gap = double.PositiveInfinity;
                AreEqual(0.0, honeycomb.Gap, "蜂窝面板的缝隙不再抛异常");
            });

            Check("脏值回归：元素分组与瀑布流不再被脏值量爆或撑爆内存", delegate
            {
                var group = new FluentElementGroup();
                HostShown(group);
                group.Children.Add(new TextBlock { Text = "甲" });
                group.Children.Add(new TextBlock { Text = "乙" });
                group.CellWidth = double.NaN;
                AreEqual(0.0, group.CellWidth, "NaN 的单元格宽度退回自动取值");
                group.CellHeight = double.MaxValue;
                AreEqual(FluentElementGroup.MaxCellSize, group.CellHeight, "极大的单元格高度压到上限");
                group.Gap = double.PositiveInfinity;
                AreEqual(FluentElementGroup.MaxCellSize, group.Gap, "无穷的单元格间距压到上限");
                group.UpdateLayout();
                True(Finite(group.DesiredSize.Width) && Finite(group.DesiredSize.Height), "单元格灌爆时依旧量得出有限尺寸");
                int stride;
                RenderPixels(group, out stride);
                True(stride > 0, "脏单元格参数下仍然画得出来");

                var waterfall = new FluentWaterfallPanel();
                HostShown(waterfall);
                waterfall.Children.Add(new TextBlock { Text = "甲" });
                waterfall.Children.Add(new TextBlock { Text = "乙" });
                waterfall.Columns = int.MaxValue;
                AreEqual(FluentWaterfallPanel.MaxColumns, waterfall.Columns, "轨道数不再按天文数字分配数组");
                waterfall.Columns = -5;
                AreEqual(1, waterfall.Columns, "轨道数下限 1");
                waterfall.UpdateLayout();
                True(Finite(waterfall.DesiredSize.Width) && Finite(waterfall.DesiredSize.Height), "极限轨道数下尺寸有限");
            });

            Check("树视图：行高夹进可用区间，DisplayMemberPath 按原生互斥规则行事", delegate
            {
                var tree = new FluentTreeView();
                HostShown(tree);
                tree.ItemHeight = double.NaN;
                AreEqual(FluentTreeView.DefaultItemHeight, tree.ItemHeight, "NaN 行高退回默认值");
                tree.ItemHeight = double.PositiveInfinity;
                AreEqual(FluentTreeView.DefaultItemHeight, tree.ItemHeight, "无穷行高退回默认值");
                tree.ItemHeight = 2;
                AreEqual(FluentTreeView.MinimumItemHeight, tree.ItemHeight, "过小的行高抬到下限");
                tree.ItemHeight = 99999;
                AreEqual(FluentTreeView.MaxItemHeight, tree.ItemHeight, "极大的行高压到上限");
                tree.UpdateLayout();
                True(Finite(tree.DesiredSize.Width) && Finite(tree.DesiredSize.Height), "极限行高下尺寸依旧有限");

                // 构造时预置了层级模板，因此沿用原生 ItemsControl 的互斥规则：先摘模板再给路径
                bool threw = false;
                try
                {
                    tree.DisplayMemberPath = "Name";
                }
                catch (InvalidOperationException)
                {
                    threw = true;
                }

                True(threw, "带着预置模板设 DisplayMemberPath 按原生规则抛互斥异常");
                tree.ItemTemplate = null;
                tree.DisplayMemberPath = "Name";
                tree.ItemsSource = new List<object> { new SmokeGridSubject("甲"), new SmokeGridSubject("乙") };
                tree.UpdateLayout();
                int stride;
                RenderPixels(tree, out stride);
                True(stride > 0 && tree.ItemContainerGenerator.ContainerFromIndex(0) != null, "摘掉模板后按字段名照样出条目");
            });

            Check("脏值回归：状态栏 / 标签容器 / 工具栏的缝隙都夹进有限区间", delegate
            {
                var strip = new FluentStatusStrip();
                HostShown(strip);
                strip.Items.Add("甲");
                strip.Items.Add("乙");
                strip.Gap = double.NaN;
                AreEqual(0.0, strip.Gap, "状态栏缝隙 NaN 收 0");
                strip.Gap = double.MaxValue;
                AreEqual(FluentStatusStrip.MaxGap, strip.Gap, "极大的缝隙压到上限");
                strip.Gap = -4;
                AreEqual(0.0, strip.Gap, "负缝隙按 0");
                strip.UpdateLayout();
                True(Finite(strip.DesiredSize.Width) && Finite(strip.DesiredSize.Height), "脏缝隙下状态栏尺寸有限");

                var tags = new FluentTagContainer();
                HostShown(tags);
                tags.Items.Add(new FluentTag { Text = "甲" });
                tags.Items.Add(new FluentTag { Text = "乙" });
                tags.Gap = double.PositiveInfinity;
                AreEqual(FluentTagContainer.MaxGap, tags.Gap, "无穷的芯片间距压到上限");
                tags.Gap = double.NaN;
                AreEqual(0.0, tags.Gap, "NaN 的芯片间距收 0");

                var bar = new FluentToolBar();
                HostShown(bar);
                bar.Items.Add(new Button { Content = "甲" });
                bar.Items.Add(new Button { Content = "乙" });
                bar.Gap = double.MaxValue;
                AreEqual(FluentToolBar.MaxGap, bar.Gap, "工具栏缝隙上限生效");
                bar.Gap = double.NaN;
                AreEqual(0.0, bar.Gap, "NaN 的工具栏缝隙收 0");
                bar.UpdateLayout();
                True(Finite(bar.DesiredSize.Width) && Finite(bar.DesiredSize.Height), "脏缝隙下工具栏尺寸有限");
            });

            Check("日期时间选择器：浮层是月历配时分列，点确定才写回", delegate
            {
                var picker = new FluentDateTimePicker { Width = 240 };
                HostShown(picker);
                picker.UpdateLayout();
                RaiseKey(picker, Key.Space);

                Popup popup = PickerPopup(picker);
                True(popup != null && popup.IsOpen, "空格键唤出浮层");
                True(popup.Focusable, "浮层可聚焦，候选条目才接得住点击");

                var calendar = (FluentCalendar)FindByType(popup.Child, typeof(FluentCalendar), delegate { return true; });
                True(calendar != null, "浮层里有月历");

                var columns = new List<ListBox>();
                CollectLists(popup.Child, columns);
                AreEqual(2, columns.Count, "默认只有时、分两列");
                AreEqual(24, columns[0].Items.Count, "时刻列 24 格");
                AreEqual(60, columns[1].Items.Count, "分钟列 60 格");

                // 草稿只在浮层里动：改选中不该顶掉宿主绑定
                var hours = (ListBox)PrivateField(picker, "_hourList");
                hours.SelectedIndex = 5;
                True(picker.SelectedDateTime == null, "浮层里挑时刻不写回");

                FluentButton confirm = (FluentButton)FindByType(popup.Child, typeof(FluentButton),
                    delegate(DependencyObject o) { return Equals(((FluentButton)o).Content, UiText.Confirm); });
                True(confirm != null, "浮层里有确定按钮");
                InvokeButton(confirm);
                True(picker.SelectedDateTime != null, "确定后才有值");
                AreEqual(5, picker.SelectedDateTime.Value.Hour, "确定把草稿的小时落进选中值");
                AreEqual(false, PickerPopup(picker).IsOpen, "写回后浮层收起");

                // 取消：浮层里的改动整批作废
                RaiseKey(picker, Key.Space);
                var again = (ListBox)PrivateField(picker, "_hourList");
                again.SelectedIndex = 21;
                FluentButton cancel = (FluentButton)FindByType(PickerPopup(picker).Child, typeof(FluentButton),
                    delegate(DependencyObject o) { return Equals(((FluentButton)o).Content, UiText.Cancel); });
                InvokeButton(cancel);
                AreEqual(5, picker.SelectedDateTime.Value.Hour, "取消保留原值，不采纳浮层里的改动");

                var seconds = new FluentDateTimePicker { Width = 250, ShowSeconds = true };
                HostShown(seconds);
                seconds.UpdateLayout();
                RaiseKey(seconds, Key.Space);
                var three = new List<ListBox>();
                CollectLists(PickerPopup(seconds).Child, three);
                AreEqual(3, three.Count, "开了 ShowSeconds 多出秒列");
                AreEqual(60, three[2].Items.Count, "秒列 60 格");
            });

            Check("日期时间选择器：越界写入折回界内，脏参数与清空都收得住", delegate
            {
                var picker = new FluentDateTimePicker();
                HostShown(picker);
                picker.MinDate = new DateTime(2026, 3, 1, 9, 0, 0);
                picker.MaxDate = new DateTime(2026, 3, 20, 18, 30, 0);

                picker.SelectedDateTime = new DateTime(2020, 1, 1, 12, 0, 0);
                AreEqual(new DateTime(2026, 3, 1, 12, 0, 0), picker.SelectedDateTime.Value, "早于下限折到下限那天，原时刻留着");
                picker.SelectedDateTime = new DateTime(2020, 1, 1, 3, 0, 0);
                AreEqual(picker.MinDate.Value, picker.SelectedDateTime.Value, "折回来还早于下限时刻的，顶到下限");
                picker.SelectedDateTime = new DateTime(2030, 6, 6, 12, 0, 0);
                AreEqual(new DateTime(2026, 3, 20, 12, 0, 0), picker.SelectedDateTime.Value, "晚于上限折到上限那天");
                picker.SelectedDateTime = new DateTime(2030, 6, 6, 22, 0, 0);
                AreEqual(picker.MaxDate.Value, picker.SelectedDateTime.Value, "折回来还晚于上限时刻的，顶到上限");
                picker.SelectedDateTime = new DateTime(2026, 3, 10, 3, 0, 0);
                AreEqual(new DateTime(2026, 3, 10, 3, 0, 0), picker.SelectedDateTime.Value, "中间那几天不受边界时刻约束");

                picker.MinuteIncrement = 0;
                AreEqual(1, picker.MinuteIncrement, "增量 0 收 1");
                picker.MinuteIncrement = 500;
                AreEqual(60, picker.MinuteIncrement, "极大增量压到 60");

                int fired = 0;
                picker.DateTimeSelected += delegate { fired++; };
                picker.SelectedDateTime = new DateTime(2026, 3, 11, 10, 0, 0);
                True(fired >= 1, "写回后报一次 DateTimeSelected");
                picker.Clear();
                True(picker.SelectedDateTime == null, "Clear 收得掉选中值");

                picker.SelectedDateTime = new DateTime(2026, 3, 12, 10, 0, 0);
                RaiseKey(picker, Key.Delete);
                True(picker.SelectedDateTime == null, "关闭态按 Delete 即清空");

                picker.SelectedDateTime = new DateTime(2026, 3, 13, 10, 0, 0);
                picker.MinDate = new DateTime(2027, 1, 1);
                AreEqual(picker.MaxDate.Value, picker.SelectedDateTime.Value, "上下限冲突时按上限收敛");
                picker.MinDate = new DateTime(2026, 3, 1, 9, 0, 0);
                True(picker.SelectedDateTime.Value >= picker.MinDate.Value && picker.SelectedDateTime.Value <= picker.MaxDate.Value,
                    "恢复下限后取值落在区间里");

                var blank = new FluentDateTimePicker { DateFormat = "yyyy-MM-dd HH:mm" };
                HostShown(blank);
                blank.UpdateLayout();
                AreEqual(UiText.Get("PickDateTime"), new FluentDateTimePicker().PlaceholderText, "占位词取自取词表");
                True(Finite(blank.DesiredSize.Width) && Finite(blank.DesiredSize.Height), "默认尺寸有限");
            });

            Check("空状态：缺项整块收起，图片优先于字形", delegate
            {
                var only = new FluentEmptyState { Title = "还没有工单" };
                HostShown(only);
                only.ApplyTemplate();
                only.UpdateLayout();

                var title = (TextBlock)Part(only, "TitleText");
                var description = (TextBlock)Part(only, "DescriptionText");
                var action = (ContentPresenter)Part(only, "ActionHost");
                var glyph = (SymbolIcon)Part(only, "GlyphIcon");
                var image = (Image)Part(only, "ImageIcon");
                True(title != null, "模板里有标题行");
                AreEqual("还没有工单", title.Text, "标题原样落字");
                AreEqual(Visibility.Visible, title.Visibility, "有标题就占一行");
                AreEqual(Visibility.Collapsed, description.Visibility, "说明为空整块收起");
                AreEqual(Visibility.Collapsed, action.Visibility, "没有操作内容也收起");
                AreEqual(Visibility.Visible, glyph.Visibility, "没给图片时显示字形");
                AreEqual(Visibility.Collapsed, image.Visibility, "图片位空着");

                only.Description = "新建一条工单后会显示在这里。";
                only.Content = new Button { Content = "去新建" };
                only.UpdateLayout();
                AreEqual(Visibility.Visible, description.Visibility, "补上说明即展开");
                AreEqual(Visibility.Visible, action.Visibility, "挂上按钮即出现操作区");
                True(FindByType(only, typeof(Button), delegate { return true; }) != null, "操作区挂得上按钮");

                var drawing = new DrawingGroup();
                drawing.Children.Add(new GeometryDrawing(Brushes.Red, null, new EllipseGeometry(new Point(8, 8), 8, 8)));
                only.ImageSource = new DrawingImage(drawing);
                only.UpdateLayout();
                AreEqual(Visibility.Visible, image.Visibility, "给了图片就画图");
                AreEqual(Visibility.Collapsed, glyph.Visibility, "画图时字形让开");

                var textless = new FluentEmptyState();
                HostShown(textless);
                textless.ApplyTemplate();
                textless.UpdateLayout();
                AreEqual(Visibility.Collapsed, (Visibility)((TextBlock)Part(textless, "TitleText")).Visibility, "三段全空时不留空行");

                textless.GlyphSize = double.NaN;
                AreEqual(48.0, textless.GlyphSize, "NaN 的字形边长退回默认");
                textless.GlyphSize = -6;
                AreEqual(1.0, textless.GlyphSize, "负边长夹到 1");
                textless.GlyphSize = double.PositiveInfinity;
                AreEqual(FluentEmptyState.MaxGlyphSize, textless.GlyphSize, "无穷的边长压到上限");
                textless.TextMaxWidth = double.NaN;
                AreEqual(320.0, textless.TextMaxWidth, "NaN 的文字宽度退回默认");
                textless.TextMaxWidth = double.MaxValue;
                AreEqual(FluentEmptyState.MaxTextWidth, textless.TextMaxWidth, "极大的文字宽度压到上限");
            });

            Check("骨架屏：离开关即停高光，脏尺寸夹进区间后仍落墨", delegate
            {
                var skeleton = new FluentSkeleton
                {
                    Width = 220,
                    Height = 64,
                    // 系统关掉「窗口内动画」时出厂就是静态的（CI runner 正是这种会话），
                    // 这条要测的是「开关 + 在树 + 可见」三门控，所以自己把开关按下
                    Animate = true,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(skeleton);
                skeleton.UpdateLayout();
                PumpLoaded();
                AreEqual(true, (bool)PrivateField(skeleton, "_animating"), "在树又可见时跑高光");
                PumpDispatcher(240);
                True(skeleton.ShimmerPhase > 0d, "高光相位确实在推进");
                AreEqual(SystemParameters.ClientAreaAnimation, new FluentSkeleton().Animate,
                    "新建实例的动画开关跟随系统的窗口内动画设置");

                skeleton.Animate = false;
                AreEqual(false, (bool)PrivateField(skeleton, "_animating"), "关掉开关高光立刻停");
                AreEqual(0.0, skeleton.ShimmerPhase, "停转后相位归零");

                skeleton.Lines = 0;
                AreEqual(1, skeleton.Lines, "行数下限 1");
                skeleton.Lines = 9999;
                AreEqual(FluentSkeleton.MaxLines, skeleton.Lines, "极大行数压到上限");
                skeleton.RowHeight = double.NaN;
                AreEqual(14.0, skeleton.RowHeight, "NaN 行高退回默认");
                skeleton.RowGap = -8;
                AreEqual(0.0, skeleton.RowGap, "负行距收 0");
                skeleton.CornerRadius = double.PositiveInfinity;
                AreEqual(FluentSkeleton.MaxLength, skeleton.CornerRadius, "无穷的圆角压到上限");
                skeleton.AvatarSize = -40;
                AreEqual(8.0, skeleton.AvatarSize, "极小头像夹到 8");
                skeleton.UpdateLayout();
                True(Finite(skeleton.DesiredSize.Width) && Finite(skeleton.DesiredSize.Height), "脏参数下尺寸仍有限");

                int stride;
                byte[] pixels = RenderPixels(skeleton, out stride);
                // 占位色本身就极淡（浅色主题只有 6/255 的不透明度），按色值的 alpha 起数才分得开「画了」与「没画」
                byte fillAlpha = ApplicationThemeManager.Palette.SubtleFillTertiary.A;
                int rows = InkCountAtLeast(pixels, stride, 0, 219, 0, 63, fillAlpha);
                True(rows > 0, "静态灰块照样画得出来，命中 " + rows + " 点，占位色 alpha " + fillAlpha
                    + "，峰值 alpha " + MaxAlpha(pixels, stride, 0, 219, 0, 63)
                    + "，尺寸 " + skeleton.ActualWidth + "x" + skeleton.ActualHeight);

                var free = new FluentSkeleton();
                free.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                True(Finite(free.DesiredSize.Width) && Finite(free.DesiredSize.Height), "无约束时的自然尺寸有限");

                var circle = new FluentSkeleton
                {
                    Shape = FluentSkeletonShape.Circle,
                    Width = 40,
                    Height = 40,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(circle);
                circle.UpdateLayout();
                pixels = RenderPixels(circle, out stride);
                True(InkCountAtLeast(pixels, stride, 0, 39, 0, 39, fillAlpha) > 0, "圆形占位落墨");
                True(InkCountAtLeast(pixels, stride, 18, 22, 18, 22, fillAlpha) > 0, "圆心处有墨");
                AreEqual(0, InkCountAtLeast(pixels, stride, 0, 2, 0, 2, 1), "正圆不铺到方角");
            });

            Check("时间线：普通对象包成条目，收尾标记随增删挪动", delegate
            {
                var line = new FluentTimeline();
                HostShown(line);
                line.Items.Add("提交");
                line.Items.Add("审批");
                line.UpdateLayout();

                var first = (FluentTimelineItem)line.ItemContainerGenerator.ContainerFromIndex(0);
                var last = (FluentTimelineItem)line.ItemContainerGenerator.ContainerFromIndex(1);
                True(first != null && last != null, "两条容器都生成了");
                AreEqual("提交", first.Content, "原对象进了条目的 Content");
                AreEqual(false, first.IsLast, "首条不带收尾标记");
                AreEqual(true, last.IsLast, "末条带收尾标记");

                line.Items.RemoveAt(1);
                line.UpdateLayout();
                var only = (FluentTimelineItem)line.ItemContainerGenerator.ContainerFromIndex(0);
                AreEqual(true, only.IsLast, "删掉末条后标记挪到新的末条");

                line.ShowConnector = false;
                AreEqual(false, only.ShowConnector, "连接线总开关下发到条目");
                line.ShowConnector = true;
                AreEqual(true, only.ShowConnector, "重新打开也下发");

                var written = new FluentTimelineItem { Header = "手写条目", ColumnGap = 30 };
                line.Items.Add(written);
                line.UpdateLayout();
                line.ColumnGap = 4;
                AreEqual(30.0, written.ColumnGap, "条目自己写过的间距不被父级覆盖");
                AreEqual(4.0, only.ColumnGap, "没写过的条目跟着父级走");

                line.ColumnGap = double.NaN;
                AreEqual(0.0, line.ColumnGap, "NaN 的间距收 0");
                line.ColumnGap = -12;
                AreEqual(0.0, line.ColumnGap, "负间距按 0");
                line.ColumnGap = double.MaxValue;
                AreEqual(FluentTimelineItem.MaxColumnGap, line.ColumnGap, "极大间距压到上限");

                written.NodeSize = double.NaN;
                AreEqual(FluentTimelineItem.DefaultNodeSize, written.NodeSize, "NaN 的节点直径退回默认");
                written.NodeSize = 1;
                AreEqual(6.0, written.NodeSize, "极小节点夹到 6");
                written.NodeSize = double.PositiveInfinity;
                AreEqual(FluentTimelineItem.MaxNodeSize, written.NodeSize, "无穷的节点直径压到上限");

                var stateful = new FluentTimeline
                {
                    Items =
                    {
                        new FluentTimelineItem { Header = "完成", State = FluentTimelineState.Done },
                        new FluentTimelineItem { Header = "进行中", State = FluentTimelineState.Current },
                        new FluentTimelineItem { Header = "驳回", State = FluentTimelineState.Failed }
                    }
                };
                HostShown(stateful);
                stateful.UpdateLayout();
                int stride;
                byte[] pixels = RenderPixels(stateful, out stride);
                True(InkCount(pixels, stride, 0, Math.Max(0, (int)stateful.ActualWidth - 1), 0, Math.Max(0, (int)stateful.ActualHeight - 1)) > 0, "四种状态节点都画得出墨");
                True(Finite(stateful.DesiredSize.Width) && Finite(stateful.DesiredSize.Height), "时间线尺寸有限");
            });

            Check("迷你走势：脏数据跳过去，全平与钉界都画得出有限几何", delegate
            {
                var spark = new FluentSparkline
                {
                    Width = 200,
                    Height = 40,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(spark);
                spark.ItemsSource = new object[] { 1, 2.5, double.NaN, "x", null, 7, decimal.Zero };
                spark.UpdateLayout();
                int stride;
                byte[] pixels = RenderPixels(spark, out stride);
                int dirtyInk = InkCount(pixels, stride, 0, 199, 0, 39);
                True(dirtyInk > 0, "混进脏值的序列仍画得出折线，命中 " + dirtyInk + " 点，峰值 alpha "
                    + MaxAlpha(pixels, stride, 0, 199, 0, 39) + "，尺寸 " + spark.ActualWidth + "x" + spark.ActualHeight
                    + "，笔画 " + spark.StrokeThickness + "，类型 " + spark.Kind);

                spark.ItemsSource = new double[] { 5, 5, 5 };
                spark.UpdateLayout();
                pixels = RenderPixels(spark, out stride);
                True(InkCount(pixels, stride, 0, 199, 0, 39) > 0, "全平的一组也撑得开上下界");

                spark.ItemsSource = null;
                spark.UpdateLayout();
                pixels = RenderPixels(spark, out stride);
                AreEqual(0, InkCount(pixels, stride, 0, 199, 0, 39), "没有数据时不落墨");

                var rows = new[] { new { Amount = 3 }, new { Amount = 9 }, new { Amount = 6 } };
                var byPath = new FluentSparkline
                {
                    Width = 180,
                    Height = 36,
                    ValuePath = "Amount",
                    Kind = FluentSparklineKind.Column,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(byPath);
                byPath.ItemsSource = rows;
                byPath.UpdateLayout();
                pixels = RenderPixels(byPath, out stride);
                True(InkCount(pixels, stride, 0, 179, 0, 35) > 0, "ValuePath 取数能画柱子");

                var list = new System.Collections.ObjectModel.ObservableCollection<double> { 2, 4 };
                var watched = new FluentSparkline
                {
                    Width = 160,
                    Height = 32,
                    ItemsSource = list,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                HostShown(watched);
                watched.UpdateLayout();
                PumpDispatcher(120);
                byte[] before = RenderPixels(watched, out stride);
                list.Add(9);
                watched.UpdateLayout();
                PumpDispatcher(120);
                byte[] after = RenderPixels(watched, out stride);
                int beforeInk = InkCount(before, stride, 0, 159, 0, 31);
                int afterInk = InkCount(after, stride, 0, 159, 0, 31);
                True(!SamePixels(before, after), "集合增项后自动重画（折线长度相近，比的是画面是否变了），增项前 "
                    + beforeInk + " 点、增项后 " + afterInk + " 点");

                byPath.StrokeThickness = double.NaN;
                AreEqual(2.0, byPath.StrokeThickness, "NaN 线宽退回默认");
                byPath.StrokeThickness = -3;
                AreEqual(0.5, byPath.StrokeThickness, "负线宽夹到下限");
                byPath.StrokeThickness = double.PositiveInfinity;
                AreEqual(FluentSparkline.MaxStrokeThickness, byPath.StrokeThickness, "无穷的线宽压到上限");
                byPath.ColumnGap = 9999;
                AreEqual(64.0, byPath.ColumnGap, "极大的柱间距压到上限");
                byPath.CornerRadius = double.NaN;
                AreEqual(1.5, byPath.CornerRadius, "NaN 的柱圆角退回默认");

                byPath.Minimum = double.PositiveInfinity;
                True(double.IsNaN(byPath.Minimum), "无穷的轴界当作未设置");
                byPath.Minimum = 0d;
                byPath.Maximum = 100d;
                AreEqual(0.0, byPath.Minimum, "有限轴界原样保留");
                byPath.Minimum = 120d;
                byPath.Maximum = 20d;
                byPath.StrokeThickness = 2d;
                byPath.UpdateLayout();
                pixels = RenderPixels(byPath, out stride);
                True(InkCount(pixels, stride, 0, 179, 0, 35) > 0, "轴界写反也不会画不出来");

                // 笔画粗到「末点圆半径盖过控件高」时，留给圆点的边距把排版框整个挤到控件外：蓝本同一段算术
                // （Graphics 裁在客户区里）在这里也是整块空白，我们的自裁剪同样收成不画，而不是外溢到兄弟控件上。
                byPath.StrokeThickness = FluentSparkline.MaxStrokeThickness;
                byPath.UpdateLayout();
                pixels = RenderPixels(byPath, out stride);
                AreEqual(0, InkCount(pixels, stride, 0, 179, 0, 35), "粗到装不下的笔画整块让位，不外溢");
                byPath.StrokeThickness = 2d;

                var sized = new FluentSparkline();
                sized.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                True(Finite(sized.DesiredSize.Width) && Finite(sized.DesiredSize.Height), "无约束时的自然尺寸有限");

                var big = new FluentSparkline { Kind = FluentSparklineKind.Area };
                HostShown(big);
                var many = new List<double>();
                for (int i = 0; i < FluentSparkline.MaxPointCount + 500; i++)
                {
                    many.Add(i % 7);
                }

                big.ItemsSource = many;
                big.UpdateLayout();
                True(Finite(big.DesiredSize.Width) && Finite(big.DesiredSize.Height), "超出点数上限的序列也被收住");
            });

            Check("日志视图：模板部件齐备，空态有占位文字", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                view.UpdateLayout();
                PumpDispatcher(80);
                True(view.Template != null && view.Template.TargetType == typeof(FluentLogView), "套的是日志视图自己的样式");
                True(NamedElement(view, FluentLogView.PartScroll) != null, "PART_Scroll 落进可视树");
                True(NamedElement(view, FluentLogView.PartToolbar) != null, "PART_Toolbar 落进可视树");
                True(NamedElement(view, FluentLogView.PartLevelHost) != null, "PART_LevelHost 落进可视树");
                True(NamedElement(view, FluentLogView.PartUnread) != null, "PART_Unread 浮标在位");
                AreEqual(0, view.TotalCount, "新建时没有条目");
                AreEqual(0, view.VisibleCount, "新建时没有可见行");
                var chips = FindByType(view, typeof(Panel), delegate (DependencyObject d)
                {
                    return ((FrameworkElement)d).Name == FluentLogView.PartLevelHost;
                }) as Panel;
                True(chips != null && chips.Children.Count == 6, "工具条上有六枚级别芯片");
                int stride;
                byte[] pixels = RenderPixels(view, out stride);
                True(InkCount(pixels, stride, 0, (int)view.ActualWidth - 1, 0, (int)view.ActualHeight - 1) > 0, "空态也画得出来");
            });

            Check("日志视图：级别筛选与关键字只动可见集，总数不减", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                for (int i = 0; i < 12; i++)
                {
                    view.Append((FluentLogLevel)(i % 6), "超时重试第 " + i.ToString() + " 次", i % 2 == 0 ? "OrderApi" : "DbPool");
                }

                AreEqual(12, view.TotalCount, "十二条都收下了");
                AreEqual(12, view.VisibleCount, "默认全级别全可见");
                AreEqual(FluentLogLevel.Trace, view.EntryAt(0).Level, "第 0 行是 Trace");
                int errors = view.CountFor(FluentLogLevel.Error) + view.CountFor(FluentLogLevel.Fatal);
                view.VisibleLevels = FluentLogLevels.ErrorsOnly;
                AreEqual(errors, view.VisibleCount, "只留错误与严重");
                view.VisibleLevels = FluentLogLevels.All;
                view.SearchText = "第 3 次";
                AreEqual(1, view.VisibleCount, "关键字命中一条");
                AreEqual("超时重试第 3 次", view.EntryAt(0).Message, "命中的正是第 3 次那条");
                view.SearchIn = FluentLogSearchFields.Source;
                view.SearchText = "dbpool";
                AreEqual(6, view.VisibleCount, "搜来源且不区分大小写");
                view.ResetFilter();
                AreEqual(FluentLogLevels.All, view.VisibleLevels, "复位把级别筛回全选");
                AreEqual(0, view.SearchText.Length, "复位清掉关键字");
                AreEqual(12, view.VisibleCount, "复位后可见回到总数");

                var bound = new FluentLogView();
                HostShown(bound);
                var source = new System.Collections.ObjectModel.ObservableCollection<FluentLogEntry>();
                bound.Entries = source;
                source.Add(new FluentLogEntry(FluentLogLevel.Info, "绑定来的第一条"));
                source.Add(new FluentLogEntry(FluentLogLevel.Error, "绑定来的第二条"));
                source.RemoveAt(0);
                PumpDispatcher(60);
                AreEqual(1, bound.TotalCount, "外部集合增删同步到视图");
                AreEqual("绑定来的第二条", bound.EntryAt(0).Message, "留下的正是没被删的那条");
            });

            Check("日志视图：超出上限裁头计数，选中跟着条目走", delegate
            {
                var view = new FluentLogView { MaxEntries = 20 };
                HostShown(view);
                var surface = PrivateField(view, "_surface") as FrameworkElement;
                True(surface != null, "行面已建好");
                int trimmed = 0;
                view.EntriesTrimmed += delegate (object sender, FluentLogTrimmedEventArgs e) { trimmed += e.TrimmedCount; };
                for (int i = 0; i < 10; i++)
                {
                    view.Info("首批 " + i.ToString(), "Batch1");
                }

                System.Reflection.MethodInfo click = typeof(FluentLogView).GetMethod("HandleClick", PrivateInstance);
                True(click != null, "找到私有点击链 HandleClick");
                Point first = surface.TranslatePoint(new Point(12, 4), view);
                True((bool)click.Invoke(view, new object[] { first, 1, ModifierKeys.None }), "点在第一行上");
                FluentLogEntry picked = view.SelectedItem;
                True(picked != null, "点中了第一行");

                for (int i = 0; i < 20; i++)
                {
                    view.Info("次批 " + i.ToString(), "Batch2");
                }

                AreEqual(20, view.TotalCount, "条数钉在上限");
                AreEqual(10, view.TrimmedCount, "累计丢弃十条");
                AreEqual(10, trimmed, "裁剪事件报的就是丢弃条数");
                True(picked == null || view.SelectedIndex < 0 || view.SelectedItem == picked, "裁掉的行不会顶替选中");
                AreEqual("次批 19", view.EntryAt(view.VisibleCount - 1).Message, "末尾是最新一条");
                view.RowHeight = double.NaN;
                AreEqual(FluentLogView.DefaultRowHeight, view.RowHeight, "NaN 行高退回默认");
                view.RowHeight = 3;
                AreEqual(14.0, view.RowHeight, "过小的行高压到下限");
                view.MaxEntries = 0;
                AreEqual(1, view.MaxEntries, "上限至少留一条");
                view.Clear();
                AreEqual(0, view.TotalCount, "清空之后不留条目");
                AreEqual(0, view.TrimmedCount, "清空把丢弃计数一起归零，不留「已丢弃 N 条」的假信息");
            });

            Check("日志视图：贴底才跟随最新，上翻后累计未读", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                view.Height = 160;
                view.UpdateLayout();
                for (int i = 0; i < 80; i++)
                {
                    view.Info("滚动 " + i.ToString(), "Scroll");
                }

                PumpDispatcher(120);
                var scroll = NamedElement(view, FluentLogView.PartScroll) as ScrollViewer;
                True(scroll != null, "取到滚动宿主");
                True(scroll.ScrollableHeight > 100, "行面把总高报给了滚动宿主，实际 " + scroll.ScrollableHeight.ToString());
                True(view.IsAutoScroll, "默认跟随最新");
                True(scroll.VerticalOffset >= scroll.ScrollableHeight - 1.0, "写入后停在底部，实际 " + scroll.VerticalOffset.ToString());
                AreEqual(0, view.UnreadCount, "跟随态没有未读");

                scroll.ScrollToVerticalOffset(0);
                PumpDispatcher(60);
                True(!view.IsAutoScroll, "往上翻就脱离跟随");
                view.Info("脱离后的一条", "Scroll");
                view.Info("脱离后的两条", "Scroll");
                PumpDispatcher(60);
                AreEqual(2, view.UnreadCount, "脱离期间攒了两条未读");
                scroll.ScrollToEnd();
                PumpDispatcher(60);
                True(view.IsAutoScroll, "滚回底部自动接上跟随");
                AreEqual(0, view.UnreadCount, "接上后未读清零");
                view.IsAutoScroll = false;
                scroll.ScrollToVerticalOffset(scroll.ScrollableHeight * 0.5);
                PumpDispatcher(60);
                True(!view.IsAutoScroll, "手动关掉跟随后停在半路不会被重新咬上");
                view.Info("手动关跟随后的一条", "Scroll");
                PumpDispatcher(60);
                AreEqual(1, view.UnreadCount, "不跟随且没贴底时新条目算未读");
                AreEqual(83, view.TotalCount, "不跟随也不影响收条");
            });

            Check("日志视图：关跟随后新行不拽视口，点未读浮标跳到底并清零", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                view.Height = 160;
                view.UpdateLayout();
                for (int i = 0; i < 60; i++)
                {
                    view.Info("第一批 " + i.ToString(), "Diag");
                }

                PumpDispatcher(120);
                var scroll = NamedElement(view, FluentLogView.PartScroll) as ScrollViewer;
                True(scroll != null, "取到滚动宿主");
                double held = scroll.VerticalOffset;
                view.IsAutoScroll = false;
                for (int i = 0; i < 60; i++)
                {
                    view.Info("第二批 " + i.ToString(), "Diag");
                }

                PumpDispatcher(160);
                AreEqual(60, view.UnreadCount, "不跟随时新行都算未读");
                AreEqual(held, scroll.VerticalOffset, "视口按在关掉跟随时的位置，实际 " + scroll.VerticalOffset.ToString());
                True(scroll.ScrollableHeight - scroll.VerticalOffset > 1000.0, "新行确实堆在了视口下面");

                var chip = NamedElement(view, FluentLogView.PartUnread) as System.Windows.Controls.Primitives.ButtonBase;
                True(chip != null, "未读浮标在");
                chip.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                PumpDispatcher(160);
                AreEqual(0, view.UnreadCount, "点浮标之后未读清零");
                True(scroll.VerticalOffset >= scroll.ScrollableHeight - 1.0, "点浮标之后跳到底，实际 " + scroll.VerticalOffset.ToString());
                True(view.IsAutoScroll, "跳到底自动接上跟随");

                view.IsAutoScroll = false;
                view.Info("清空前的最后一条", "Diag");
                PumpDispatcher(80);
                AreEqual(1, view.UnreadCount, "再攒一条未读");
                view.Clear();
                PumpDispatcher(80);
                AreEqual(0, view.UnreadCount, "清空之后不留假浮标");
            });

            Check("终端：关跟随后新行不拽视口", delegate
            {
                var term = new FluentConsole();
                HostShown(term);
                term.Height = 120;
                term.UpdateLayout();
                for (int i = 0; i < 60; i++)
                {
                    term.WriteLine(FluentLogLevel.Info, "裸滚动 " + i.ToString());
                }

                PumpDispatcher(120);
                var scroll = NamedElement(term, FluentConsole.PartScroll) as ScrollViewer;
                True(scroll != null, "取到终端滚动宿主");
                double held = scroll.VerticalOffset;
                term.IsAutoScroll = false;
                for (int i = 0; i < 40; i++)
                {
                    term.WriteLine(FluentLogLevel.Info, "追加 " + i.ToString());
                }

                PumpDispatcher(160);
                AreEqual(100, term.LineCount, "关掉跟随不影响收行");
                AreEqual(held, scroll.VerticalOffset, "终端视口同样按在原地，实际 " + scroll.VerticalOffset.ToString());
                term.ScrollToEnd();
                PumpDispatcher(120);
                True(scroll.VerticalOffset >= scroll.ScrollableHeight - 1.0, "手动跳到底");
            });

            Check("日志视图：可见文本 / 选中文本与导出同一口径", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                var surface = PrivateField(view, "_surface") as FrameworkElement;
                view.Info("普通一条", "A");
                view.Error("错误一条", "B", new InvalidOperationException("根因"));
                view.Debug("被筛掉的", "C");
                string all = view.GetVisibleText();
                True(all.Contains("普通一条") && all.Contains("错误一条") && all.Contains("被筛掉的"), "全筛时三条都在文本里");
                True(all.Contains("根因"), "异常文本跟着条目一起出");
                view.VisibleLevels = FluentLogLevels.WarnAndUp;
                string visible = view.GetVisibleText();
                True(visible.Contains("错误一条") && !visible.Contains("被筛掉的") && !visible.Contains("普通一条"), "文本跟着筛选走");
                System.Reflection.MethodInfo click = typeof(FluentLogView).GetMethod("HandleClick", PrivateInstance);
                True((bool)click.Invoke(view, new object[] { surface.TranslatePoint(new Point(12, 4), view), 1, ModifierKeys.None }), "筛后点第一行");
                AreEqual(1, view.SelectedIndexes.Count, "筛后只选中一条");
                True(view.GetSelectedText().Contains("错误一条"), "选中文本含那条错误");
                True(!view.GetSelectedText().Contains("被筛掉的"), "选中文本不含被筛掉的行");

                string plain = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "smoke-logview-plain.log");
                AreEqual(1, view.ExportTo(plain), "导出行数等于可见行数");
                True(System.IO.File.ReadAllText(plain).Contains("错误一条"), "纯文本导出含正文");

                view.VisibleLevels = FluentLogLevels.All;
                string csv = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "smoke-logview.csv");
                AreEqual(3, view.ExportTo(csv, FluentLogExportFormat.Csv), "CSV 导出报的是写出的数据行");
                string[] rows = System.IO.File.ReadAllLines(csv);
                AreEqual("timestamp,level,source,message,exception", rows[0], "CSV 表头固定五列");
                True(rows.Length >= 4, "CSV 至少表头加三条数据，实际 " + rows.Length.ToString() + " 行");
                True(rows[1].Contains("普通一条"), "第一条数据是普通一条");
                True(rows[2].Contains("根因"), "异常列被写进 CSV");
                view.Clear();
                AreEqual(0, view.TotalCount, "清空后总数归零");
                AreEqual(0, view.TrimmedCount, "清空把裁剪计数一起归零");
            });

            Check("日志视图：文本写入器按行拆条，半行等换行或 Flush", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                var writer = view.CreateTextWriter(FluentLogLevel.Info, "Writer");
                writer.AutoDetectLevel = true;
                True(writer.IsAttached, "写入器认得活着的视图");
                writer.Write("没有换行的半句 ");
                writer.Write("补上后半句");
                PumpDispatcher(60);
                AreEqual(0, view.TotalCount, "半句还没成条");
                writer.Write("\n");
                writer.WriteLine("[WARN] 尾段带级别");
                writer.Write("悬着的末段");
                writer.Flush();
                PumpDispatcher(60);
                AreEqual(3, view.TotalCount, "换行、WriteLine 与 Flush 各成一条");
                AreEqual("没有换行的半句 补上后半句", view.EntryAt(0).Message, "两段拼成一条");
                AreEqual(FluentLogLevel.Info, view.EntryAt(0).Level, "没关键字时按默认级别");
                AreEqual(FluentLogLevel.Warn, view.EntryAt(1).Level, "行首 WARN 改判级别");
                AreEqual("尾段带级别", view.EntryAt(1).Message, "关键字与其后分隔符被剥掉");
                AreEqual("Writer", view.EntryAt(1).Source, "来源用构造时给的");
                AreEqual(3, view.TotalCount, "Flush 已把攒着的末段成条");
                writer.Write("Dispose 收尾的末段");
                writer.Dispose();
                PumpDispatcher(60);
                AreEqual(4, view.TotalCount, "Dispose 把最后攒着的半句也成条");
            });

            Check("日志视图：Trace 监听器转发，摘掉之后不再落条目", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                FluentLogTraceListener listener = view.CreateTraceListener(FluentLogLevel.Info, "Trace");
                listener.AutoDetectLevel = true;
                System.Diagnostics.Trace.Listeners.Add(listener);
                True(listener.IsAttached, "监听器还连着活着的视图");
                System.Diagnostics.Trace.WriteLine("普通一条走 Trace");
                System.Diagnostics.Trace.WriteLine("[ERROR] 带前缀的一条");
                System.Diagnostics.Trace.Write("攒着");
                System.Diagnostics.Trace.WriteLine("的分段");
                PumpDispatcher(80);
                AreEqual(3, view.TotalCount, "三行都进了日志");
                AreEqual(FluentLogLevel.Error, view.EntryAt(1).Level, "Trace 的行首关键字也认");
                AreEqual("攒着的分段", view.EntryAt(2).Message, "Write + WriteLine 拼成一条");
                System.Diagnostics.Trace.Listeners.Remove(listener);
                listener.Dispose();
                System.Diagnostics.Trace.WriteLine("这条没人收了");
                PumpDispatcher(60);
                AreEqual(3, view.TotalCount, "摘掉之后 Trace 不再进日志");
            });

            Check("日志视图：点击链按坐标命中，双击发激活、Ctrl 与 Shift 改选区", delegate
            {
                var view = new FluentLogView();
                HostShown(view);
                var surface = PrivateField(view, "_surface") as FrameworkElement;
                True(surface != null, "行面已建好");
                for (int i = 0; i < 8; i++)
                {
                    view.Info("行 " + i.ToString(), "Click");
                }

                view.UpdateLayout();
                PumpDispatcher(80);
                int activated = 0;
                int selectionChanged = 0;
                view.EntryActivated += delegate (object sender, FluentLogEntryEventArgs e) { activated++; };
                view.SelectionChanged += delegate { selectionChanged++; };
                System.Reflection.MethodInfo click = typeof(FluentLogView).GetMethod("HandleClick", PrivateInstance);
                True(click != null, "找到私有点击链 HandleClick");
                double rowHeight = view.RowHeight;
                True((bool)click.Invoke(view, new object[] { surface.TranslatePoint(new Point(20, rowHeight * 2 + 2), view), 1, ModifierKeys.None }), "第三行命中");
                AreEqual(2, view.SelectedIndex, "按行面坐标命中第三行");
                AreEqual(1, view.SelectedIndexes.Count, "单选只有一条");
                True(selectionChanged >= 1, "选中变化至少广播一次");
                click.Invoke(view, new object[] { surface.TranslatePoint(new Point(20, rowHeight * 5 + 2), view), 1, ModifierKeys.Control });
                AreEqual(2, view.SelectedIndexes.Count, "Ctrl 点后两行都选中");
                AreEqual(-1, view.SelectedIndex, "多行选中时 SelectedIndex 归为无单选");
                click.Invoke(view, new object[] { surface.TranslatePoint(new Point(20, rowHeight * 2 + 2), view), 1, ModifierKeys.Control });
                AreEqual(1, view.SelectedIndexes.Count, "Ctrl 再点把那一行摘出去");
                AreEqual(5, view.SelectedIndex, "剩下的正是第六行");
                click.Invoke(view, new object[] { surface.TranslatePoint(new Point(20, rowHeight * 5 + 2), view), 1, ModifierKeys.Shift });
                AreEqual(4, view.SelectedIndexes.Count, "Shift 从锚点连选到第五行");
                True(view.GetSelectedText().Contains("行 3") && view.GetSelectedText().Contains("行 5"), "选中文本覆盖连选区间");
                click.Invoke(view, new object[] { surface.TranslatePoint(new Point(20, rowHeight + 2), view), 2, ModifierKeys.None });
                AreEqual(1, activated, "双击触发一次激活");
                True(!(bool)click.Invoke(view, new object[] { new Point(20, 4000), 1, ModifierKeys.None }), "落在行面之外的按下不吃掉");
                AreEqual(1, activated, "越界点击不会多触发激活");
                True(RaiseKey(view, Key.Down), "方向键能把焦点下移");
                AreEqual(2, view.SelectedIndex, "焦点从第二行下移落到第三行");
                view.ClearSelection();
                AreEqual(-1, view.SelectedIndex, "清选后没有选中行");
                AreEqual(0, view.SelectedIndexes.Count, "清选后选区为空");
            });

            Check("终端：回车覆写不增行，ANSI 上色与剥色都不漏字", delegate
            {
                var term = new FluentConsole();
                HostShown(term);
                term.UpdateLayout();
                term.WriteLine("第一行");
                AreEqual(1, term.LineCount, "WriteLine 只占一行");
                True(!term.HasOpenLine, "闭合之后没有悬空行");
                term.AppendText("进度 10%");
                AreEqual(2, term.LineCount, "未闭合的行也算一行");
                True(term.HasOpenLine, "未闭合时算作忙碌");
                term.AppendText("\r进度 20%");
                term.AppendText("\r进度 30%");
                AreEqual(2, term.LineCount, "回车覆写不新增行");
                AreEqual("进度 30%", term.LineAt(1), "最后一行只剩最新一次覆写");
                term.WriteLine(string.Empty);
                term.AppendText("\u001b[31m红色错误\u001b[0m 与 \u001b[1m粗体\u001b[22m");
                term.WriteLine(string.Empty);
                AreEqual("红色错误 与 粗体", term.LineAt(term.LineCount - 1), "解析模式下控制符不占位");
                True(term.GetText().Contains("红色错误"), "整段文本也拿得到");
                term.AnsiRendering = FluentConsoleAnsi.Strip;
                term.Text = "\u001b[38;5;196m剥色\u001b[0m后只剩字";
                AreEqual(1, term.LineCount, "剥色模式不额外生行");
                AreEqual("剥色后只剩字", term.LineAt(0), "转义序列被整段丢掉");
                term.AnsiRendering = FluentConsoleAnsi.Off;
                term.Text = "\u001b[31m原样\u001b[0m";
                True(term.LineAt(0).IndexOf('\u001b') >= 0, "关掉 ANSI 处理时按原字符留着");
                term.MaxLines = 0;
                AreEqual(1, term.MaxLines, "行数上限至少留一行");
                term.RowHeight = double.PositiveInfinity;
                AreEqual(FluentConsole.DefaultRowHeight, term.RowHeight, "无穷的行长退回默认");
            });

            Check("终端：按行裁剪与写入器拆行，导出行数等于当前行数", delegate
            {
                var term = new FluentConsole { MaxLines = 30 };
                HostShown(term);
                int trimmed = 0;
                term.LinesTrimmed += delegate (object sender, FluentLogTrimmedEventArgs e) { trimmed += e.TrimmedCount; };
                for (int i = 0; i < 50; i++)
                {
                    term.WriteLine("输出 " + i.ToString());
                }

                AreEqual(30, term.LineCount, "行数钉在上限");
                AreEqual(20, term.TrimmedLines, "累计丢弃二十行");
                AreEqual(20, trimmed, "裁剪事件报的就是丢弃行数");
                AreEqual("输出 20", term.LineAt(0), "留下的是最早的存活行");
                AreEqual("输出 49", term.LineAt(29), "末尾是最新一条");
                term.UpdateLayout();
                var scroll = NamedElement(term, FluentConsole.PartScroll) as ScrollViewer;
                True(scroll != null, "终端取到滚动宿主");
                True(scroll.ScrollableHeight > 100, "行面把总高报给了滚动宿主，实际 " + scroll.ScrollableHeight.ToString());
                term.RowHeight = 90;
                AreEqual(64.0, term.RowHeight, "过大的行高压到上限");
                term.RowHeight = 2;
                AreEqual(12.0, term.RowHeight, "过小的行高压到下限");
                term.RowHeight = 20;

                var writer = term.CreateTextWriter(FluentLogLevel.Warn);
                writer.Write("写入器一行\n写入器两行");
                writer.Flush();
                PumpDispatcher(60);
                AreEqual(30, term.LineCount, "补齐两行仍钉在上限");
                AreEqual(22, term.TrimmedLines, "写入器这两行又挤掉两条");
                AreEqual("写入器一行", term.LineAt(28), "写入器按换行拆成两行");
                AreEqual("写入器两行", term.LineAt(29), "Flush 让攒着的末行成条");
                string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "smoke-console.txt");
                term.ExportTo(file);
                string[] lines = System.IO.File.ReadAllLines(file);
                AreEqual(term.LineCount, lines.Length, "导出行数等于当前行数");
                AreEqual("写入器两行", lines[lines.Length - 1], "导出末尾是最新一行");
                term.Clear();
                AreEqual(0, term.LineCount, "清空后没有行");
                AreEqual(0, term.TrimmedLines, "清空把丢弃计数一起归零");
                True(!term.HasOpenLine, "清空后不再忙碌");
                int stride;
                byte[] pixels = RenderPixels(term, out stride);
                True(InkCount(pixels, stride, 0, (int)term.ActualWidth - 1, 0, (int)term.ActualHeight - 1) > 0, "空态占位也画得出墨");
            });

            Check("终端：点击链选中整行，导出与剪贴板只取选中", delegate
            {
                var term = new FluentConsole();
                HostShown(term);
                var surface = PrivateField(term, "_surface") as FrameworkElement;
                True(surface != null, "行面已建好");
                for (int i = 0; i < 6; i++)
                {
                    term.WriteLine("终端行 " + i.ToString());
                }

                term.UpdateLayout();
                PumpDispatcher(80);
                int activated = 0;
                string activatedText = null;
                term.LineActivated += delegate (object sender, FluentConsoleLineEventArgs e)
                {
                    activated++;
                    activatedText = e.Line;
                };
                System.Reflection.MethodInfo click = typeof(FluentConsole).GetMethod("HandleClick", PrivateInstance);
                True(click != null, "终端也走同一套私有点击链");
                double rowHeight = term.RowHeight;
                True((bool)click.Invoke(term, new object[] { surface.TranslatePoint(new Point(30, rowHeight * 3 + 2), term), 1, ModifierKeys.None }), "第四行命中");
                AreEqual(1, term.SelectedIndexes.Count, "单击选中一行");
                AreEqual(3, term.SelectedIndexes[0], "按行面坐标命中的正是第四行");
                click.Invoke(term, new object[] { surface.TranslatePoint(new Point(30, rowHeight + 2), term), 1, ModifierKeys.Shift });
                AreEqual(3, term.SelectedIndexes.Count, "Shift 往回连选三行");
                True(term.GetSelectedText().Contains("终端行 2"), "选中文本含中间那行");
                term.ClearSelection();
                AreEqual(0, term.GetSelectedText().Length, "没选中时选中文本为空");
                click.Invoke(term, new object[] { surface.TranslatePoint(new Point(30, rowHeight * 4 + 2), term), 2, ModifierKeys.None });
                AreEqual(1, activated, "双击触发一次行激活");
                AreEqual("终端行 4", activatedText, "激活参数就是那一行的文本");
                True(!(bool)click.Invoke(term, new object[] { new Point(30, 4000), 1, ModifierKeys.None }), "落在行面之外的按下不吃掉");
                term.SelectAllLines();
                AreEqual(6, term.SelectedIndexes.Count, "全选覆盖所有行");
                term.CopySelectedToClipboard();
                AreEqual(6, System.Text.RegularExpressions.Regex.Matches(ClipboardText(), "终端行").Count, "复制的是选中的六行");
                True(RaiseKey(term, Key.Down), "终端也吃方向键");
            });

            Console.WriteLine();
            Console.WriteLine("通过 " + _passed + " 项，失败 " + _failed + " 项。");
            return _failed == 0 ? 0 : 1;
        }

        /// <summary>
        /// 把控件放进一个不显示的窗口并完成测量 / 排列：
        /// 游离元素不会登记动态资源依赖，只有入树后才能观察到换主题时的重解析。
        /// </summary>
        /// <summary>
        /// 在自绘位图里找出「强调色圆盘」（一列里强调色够多才认，免得把连接线当成盘），
        /// 返回盘内亮色墨迹（序号与对勾）中心相对盘心的最大偏差，单位是逻辑像素。
        /// 居中算错时这个偏差会直接反映成序号偏右，所以阈值压到 1。
        /// </summary>
        private static double MaxInkOffsetInDiscs(byte[] pixels, int stride, int width, int height)
        {
            double worst = 0;
            int discStart = -1;
            for (int x = 0; x <= width; x++)
            {
                bool thick = false;
                if (x < width)
                {
                    int count = 0;
                    for (int y = 0; y < height; y++)
                    {
                        int i = y * stride + x * 4;
                        if (pixels[i] > 120 && pixels[i] > pixels[i + 2] + 40 && pixels[i + 3] > 200)
                        {
                            count++;
                        }
                    }

                    thick = count >= 8;
                }

                if (thick)
                {
                    if (discStart < 0)
                    {
                        discStart = x;
                    }

                    continue;
                }

                if (discStart < 0)
                {
                    continue;
                }

                int discEnd = x - 1;
                int top = height;
                int bottom = 0;
                for (int y = 0; y < height; y++)
                {
                    for (int cx = discStart; cx <= discEnd; cx++)
                    {
                        int i = y * stride + cx * 4;
                        if (pixels[i] > 120 && pixels[i] > pixels[i + 2] + 40 && pixels[i + 3] > 200)
                        {
                            if (y < top)
                            {
                                top = y;
                            }

                            if (y > bottom)
                            {
                                bottom = y;
                            }

                            break;
                        }
                    }
                }

                double sum = 0;
                double weight = 0;
                for (int cx = discStart + 3; cx <= discEnd - 3; cx++)
                {
                    for (int y = top + 3; y <= bottom - 3; y++)
                    {
                        int i = y * stride + cx * 4;
                        int score = pixels[i + 2] - 110;
                        if (score > 0 && pixels[i + 3] > 200)
                        {
                            sum += cx * score;
                            weight += score;
                        }
                    }
                }

                if (weight > 0)
                {
                    worst = Math.Max(worst, Math.Abs(sum / weight - (discStart + discEnd) / 2.0));
                }

                discStart = -1;
            }

            return worst;
        }

        private static T Host<T>(T control) where T : FrameworkElement
        {
            // 根必须是 Window：动态资源引用的失效通知只在元素接到演示源（HwndSource）后才送达，
            // 挂在游离面板上的控件读到的是首次解析的缓存值。窗口不 Show，屏幕上不会出现任何东西。
            var window = new Window
            {
                Content = control,
                Width = 320,
                Height = 260,
                ShowActivated = false,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                AllowsTransparency = true,
                Opacity = 0,
                Left = -32000,
                Top = -32000
            };

            window.Measure(new Size(320, 200));
            window.Arrange(new Rect(0, 0, 320, 200));
            control.ApplyTemplate();
            _roots.Add(window);
            return control;
        }

        /// <summary>大数据门禁的条目源。</summary>
        private static List<string> PerfRows(int count)
        {
            var items = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                items.Add("条目 " + i);
            }

            return items;
        }

        /// <summary>带尺寸地真正显示控件并返回它：虚拟化门禁要的是走完布局的真树。</summary>
        private static T Shown<T>(T control, double width, double height) where T : FrameworkElement
        {
            control.Width = width;
            control.Height = height;
            HostShown(control);
            return control;
        }

        /// <summary>数视觉树里某类型的元素个数：容器只该随视口增长，不随条数增长。</summary>
        private static int CountVisual(DependencyObject root, Type type)
        {
            int found = 0;
            int children = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < children; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                if (type.IsInstanceOfType(child))
                {
                    found++;
                }

                found += CountVisual(child, type);
            }

            return found;
        }

        /// <summary>数视觉树里处于选中态的条目容器：虚拟化下选中靠数据走，视图上同一时刻只能有一个亮点。</summary>
        private static int CountSelectedContainers(DependencyObject root)
        {
            int found = 0;
            int children = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < children; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                var box = child as ListBoxItem;
                if (box != null && box.IsSelected)
                {
                    found++;
                }

                var node = child as TreeViewItem;
                if (node != null && node.IsSelected)
                {
                    found++;
                }

                found += CountSelectedContainers(child);
            }

            return found;
        }

        /// <summary>收集已生成条目容器承载的数据下标，用来核对虚拟化的窗口是否随滚动整体位移。</summary>
        private static void CollectRealizedIndices(DependencyObject root, ItemsControl owner, List<int> into)
        {
            int children = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < children; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                if (child is ListBoxItem || child is TreeViewItem)
                {
                    int index = owner.ItemContainerGenerator.IndexFromContainer(child);
                    if (index >= 0)
                    {
                        into.Add(index);
                    }
                }

                CollectRealizedIndices(child, owner, into);
            }
        }

        /// <summary>下标区间的两端，读日志方便。</summary>
        private static int Min(List<int> values)
        {
            int best = int.MaxValue;
            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] < best)
                {
                    best = values[i];
                }
            }

            return best == int.MaxValue ? -1 : best;
        }

        private static int Max(List<int> values)
        {
            int best = int.MinValue;
            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] > best)
                {
                    best = values[i];
                }
            }

            return best == int.MinValue ? -1 : best;
        }

        /// <summary>取下拉浮层的可视根：浮层在独立弹窗里，控件自身树下读不到条目容器。</summary>
        private static DependencyObject PopupRoot(ItemsControl owner)
        {
            Popup popup = owner.Template != null ? owner.Template.FindName("PART_Popup", owner) as Popup : null;
            return popup != null && popup.IsOpen ? popup.Child : null;
        }

        /// <summary>
        /// 用常规窗口承载控件：标题栏要读 Window.ResizeMode / Title，
        /// 而 Host 为了避开 AllowsTransparency 限制用的是无边框窗口，不适合这组断言。
        /// </summary>
        private static Window HostWindow(FrameworkElement control, ResizeMode resizeMode = ResizeMode.CanResize, string windowTitle = "")
        {
            var window = new Window
            {
                Content = control,
                Title = windowTitle,
                Width = 420,
                Height = 240,
                ShowActivated = false,
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                ResizeMode = resizeMode,
                Left = -32000,
                Top = -32000
            };

            window.Measure(new Size(420, 240));
            window.Arrange(new Rect(0, 0, 420, 240));
            control.ApplyTemplate();
            _roots.Add(window);
            return window;
        }

        /// <summary>沿视觉树深度优先查找第一个满足条件的子元素，用于取内联模板里的部件。</summary>
        /// <summary>容器里第一个 TextBlock 的文字：取字口径要看的是「真渲染出来了」，不只看 Content。</summary>
        private static string CellText(DependencyObject root)
        {
            if (root == null)
            {
                return "<容器未生成>";
            }

            TextBlock text = FindByType(root, typeof(TextBlock), delegate (DependencyObject d) { return true; }) as TextBlock;
            return text == null ? "<无文字节点>" : text.Text;
        }

        private static DependencyObject FindByType(DependencyObject root, Type type, Predicate<DependencyObject> match)
        {
            int children = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < children; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                if (type.IsInstanceOfType(child) && match(child))
                {
                    return child;
                }

                DependencyObject deeper = FindByType(child, type, match);
                if (deeper != null)
                {
                    return deeper;
                }
            }

            return null;
        }

        /// <summary>离屏真正显示一个窗口：消息框的模板根本身就是 Window，塞不进 Host。</summary>
        private static void ShowOffscreen(Window window)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.ShowActivated = false;
            window.Left = -32000;
            window.Top = -32000;
            window.Opacity = 0;
            window.Show();
            window.UpdateLayout();
            _roots.Add(window);
        }

        /// <summary>把控件装进离屏窗口并显示，返回该窗口（遮罩类控件需要一个真实宿主）。</summary>
        private static Window ShowOwnerWindow(FrameworkElement content)
        {
            var window = new Window
            {
                Content = content,
                Width = 600,
                Height = 400,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                ResizeMode = ResizeMode.NoResize
            };

            ShowOffscreen(window);
            return window;
        }

        /// <summary>真正显示出来的文本框：装饰器层需要元素接到演示源上才拿得到。</summary>
        private static FluentTextBox HostShownBox()
        {
            var box = new FluentTextBox { Width = 220, Height = 32 };
            HostShown(box);
            box.UpdateLayout();
            return box;
        }

        private static FrameworkElement NamedElement(DependencyObject root, string name)
        {
            return FindByType(root, typeof(FrameworkElement), delegate(DependencyObject d)
            {
                return ((FrameworkElement)d).Name == name;
            }) as FrameworkElement;
        }

        /// <summary>取承载按钮的面板（按 x:Name），按顺序返回其中的 FluentButton。</summary>
        private static System.Collections.Generic.List<FluentButton> NamedButtons(DependencyObject root, string panelName)
        {
            var list = new System.Collections.Generic.List<FluentButton>();
            var host = FindByType(root, typeof(StackPanel), delegate(DependencyObject d)
            {
                return ((FrameworkElement)d).Name == panelName;
            }) as StackPanel;

            if (host == null)
            {
                return list;
            }

            foreach (UIElement child in host.Children)
            {
                var button = child as FluentButton;
                if (button != null)
                {
                    list.Add(button);
                }
            }

            return list;
        }

        /// <summary>按 x:Name 取单个按钮部件。</summary>
        /// <summary>取模板里按 <c>Property</c> 匹配的第一个属性触发器（悬停起底那类）。</summary>
        private static Trigger TemplateTrigger(ControlTemplate template, string propertyName)
        {
            if (template == null)
            {
                return null;
            }

            foreach (TriggerBase item in template.Triggers)
            {
                var trigger = item as Trigger;
                if (trigger != null && trigger.Property != null && trigger.Property.Name == propertyName)
                {
                    return trigger;
                }
            }

            return null;
        }

        private static FluentButton NamedButton(DependencyObject root, string name)
        {
            return FindByType(root, typeof(FluentButton), delegate(DependencyObject d)
            {
                return ((FrameworkElement)d).Name == name;
            }) as FluentButton;
        }

        private static string FirstKeys(ResourceDictionary dictionary, int take)
        {
            var keys = new System.Collections.Generic.List<string>();
            foreach (object key in dictionary.Keys)
            {
                if (keys.Count >= take)
                {
                    break;
                }

                keys.Add(Convert.ToString(key));
            }

            return string.Join(",", keys);
        }

        /// <summary>
        /// 离线渲染一小片图标到 PNG（<c>WpfUi.Common.Smoke render</c>），用来肉眼确认内嵌字体真的画出来了。
        /// <para>GDI 截屏抓不到 Mica 背衬，所以别用截屏判断图标；RenderTargetBitmap 是直接画元素，最可靠。</para>
        /// </summary>
        private static void RenderIcons()
        {
            var panel = new StackPanel
            {
                Background = Brushes.White,
                Width = 420,
                Height = 170
            };

            panel.Children.Add(new TextBlock
            {
                Text = "内嵌常规 " + (char)SymbolRegular.Play20 + " " + (char)SymbolRegular.Home24 + " " + (char)SymbolRegular.Add20,
                FontFamily = FluentTypography.RegularIcon,
                FontSize = 20
            });
            panel.Children.Add(new TextBlock
            {
                Text = "内嵌填充 " + (char)SymbolFilled.Play20 + " " + (char)SymbolFilled.Home24 + " " + (char)SymbolFilled.Add20,
                FontFamily = FluentTypography.FilledIcon,
                FontSize = 20
            });
            panel.Children.Add(new TextBlock
            {
                Text = "系统字体 " + (char)0xE72E + " " + (char)0xE71D,
                FontFamily = FluentTypography.SystemIcon,
                FontSize = 20
            });
            panel.Children.Add(new SymbolIcon(SymbolRegular.AlertUrgent24) { FontSize = 20, Margin = new Thickness(0, 6, 0, 0) });
            panel.Children.Add(new FluentButton
            {
                Content = "带图标的按钮",
                Icon = new SymbolIcon(SymbolRegular.ClipboardPaste24),
                Margin = new Thickness(0, 6, 0, 0)
            });

            var window = new Window
            {
                Content = panel,
                Width = 420,
                Height = 170,
                ShowActivated = false,
                Left = -32000,
                Top = -32000,
                WindowStyle = WindowStyle.None
            };

            window.Show();
            panel.UpdateLayout();

            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(840, 340, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(panel);

            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            string path = System.IO.Path.GetFullPath("icon-render.png");
            using (var stream = System.IO.File.Create(path))
            {
                encoder.Save(stream);
            }

            Console.WriteLine("已渲染 " + path);
            window.Close();
        }

        /// <summary>把面板按 2x 像素渲染成 PNG，用于肉眼确认排版与取色。</summary>
        private static void SavePanel(FrameworkElement panel, string fileName)
        {
            SavePanel(panel, fileName, null);
        }

        /// <summary>同上；afterShow 在窗口显示并完成布局后执行，用于制造焦点态再截图。</summary>
        private static void SavePanel(FrameworkElement panel, string fileName, Action<Window> afterShow)
        {
            var window = new Window
            {
                Content = panel,
                Width = panel.Width,
                Height = panel.Height,
                ShowActivated = false,
                Left = -32000,
                Top = -32000,
                WindowStyle = WindowStyle.None
            };

            window.Show();
            // 连续渲染多张图时，Show 之后的布局要等一轮消息才真正跑起来，不泵一下第二张就是空白
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(
                delegate { }, System.Windows.Threading.DispatcherPriority.Loaded);
            window.UpdateLayout();
            True(panel.ActualWidth > 0 && panel.ActualHeight > 0, "面板已完成布局，实际尺寸 " + panel.ActualWidth + "x" + panel.ActualHeight);

            if (afterShow != null)
            {
                window.Activate();
                afterShow(window);
                window.UpdateLayout();
            }

            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
                (int)(panel.ActualWidth * 2), (int)(panel.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(panel);

            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            string path = System.IO.Path.GetFullPath(fileName);
            using (var stream = System.IO.File.Create(path))
            {
                encoder.Save(stream);
            }

            Console.WriteLine("已渲染 " + path);

            // 关窗要等一轮消息才收尾完，紧接着 Show 下一个窗口就不会布局；这里留到批量结束后统一关
            _pendingRenderWindows.Add(window);
        }

        private static readonly System.Collections.Generic.List<Window> _pendingRenderWindows =
            new System.Collections.Generic.List<Window>();

        private static void CloseRenderWindows()
        {
            foreach (Window window in _pendingRenderWindows)
            {
                window.Close();
            }

            _pendingRenderWindows.Clear();
        }

        /// <summary>搭一块输入控件展示面板；filled=true 时填入内容并让数字框处于聚焦态。</summary>
        private static StackPanel BuildInputPanel(bool filled, out FluentPasswordBox password, out FluentNumberBox number, out FluentComboBox combo)
        {
            var panel = new StackPanel
            {
                Background = ApplicationThemeManager.Palette.ApplicationBackgroundBrush,
                Width = 520,
                Height = 560
            };

            panel.Children.Add(new FluentTextBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12),
                Icon = new SymbolIcon(SymbolRegular.Search24),
                PlaceholderText = "搜索..."
            });
            panel.Children.Add(new FluentTextBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                Text = filled ? "已输入的关键字" : string.Empty,
                Icon = new SymbolIcon(SymbolRegular.Edit24)
            });

            password = new FluentPasswordBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                Icon = new SymbolIcon(SymbolRegular.LockClosed24),
                PlaceholderText = "请输入密码"
            };
            panel.Children.Add(password);

            number = new FluentNumberBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                Value = 42,
                Minimum = 0,
                Maximum = 100
            };
            panel.Children.Add(number);

            combo = new FluentComboBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                PlaceholderText = "选一个"
            };
            combo.Items.Add(new FluentComboBoxItem { Content = "选项一" });
            combo.Items.Add(new FluentComboBoxItem { Content = "选项二" });
            panel.Children.Add(combo);

            panel.Children.Add(new FluentTextBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                Text = "禁用状态",
                IsEnabled = false
            });

            panel.Children.Add(new FluentMaskedTextBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                Icon = new SymbolIcon(SymbolRegular.Call24),
                Mask = "(000) 000-0000",
                BeepOnError = false,
                Text = filled ? "13800138000" : string.Empty
            });

            panel.Children.Add(new FluentAutoSuggestBox
            {
                Width = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                Icon = new SymbolIcon(SymbolRegular.Search24),
                PlaceholderText = "输入水果名称...",
                Text = filled ? "ap" : string.Empty,
                ItemsSource = new List<string> { "Apple", "Apricot", "Banana", "Blueberry", "Cherry" }
            });

            panel.Children.Add(new FluentRichTextBox
            {
                Width = 470,
                Height = 90,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(12, 0, 12, 12),
                PlaceholderText = "支持加粗、列表的富文本区域",
                Text = filled ? "第一段\n第二段" : string.Empty
            });

            if (filled)
            {
                password.Password = "secret";
                combo.SelectedIndex = 0;
            }

            return panel;
        }

        /// <summary>候选弹层是独立窗口，面板截图带不上，单独把弹层表面渲染成图。</summary>
        private static void RenderSuggestPopup()
        {
            var box = new FluentAutoSuggestBox
            {
                Width = 240,
                Icon = new SymbolIcon(SymbolRegular.Search24),
                PlaceholderText = "输入水果名称...",
                ItemsSource = new List<string> { "Apple", "Apricot", "Banana", "Blueberry", "Cherry" }
            };
            HostShown(box);
            box.Focus();
            box.Text = "ap";
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(
                delegate { }, System.Windows.Threading.DispatcherPriority.Loaded);

            True(box.IsSuggestionOpen, "候选弹层已展开");
            Border surface = (Border)typeof(FluentAutoSuggestBox)
                .GetField("_surface", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(box);
            var rows = (ListBox)typeof(FluentAutoSuggestBox)
                .GetField("_list", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(box);
            True(rows.ItemContainerStyle != null, "候选项样式按 key 取得到");
            var first = (ListBoxItem)rows.ItemContainerGenerator.ContainerFromIndex(0);
            True(first != null && first.ActualHeight >= 32, "候选行至少 32 高，实际 " + (first == null ? 0 : first.ActualHeight));
            SaveVisual(surface, "input-suggest.png");
        }

        /// <summary>能主动走一次 OnClick 的探针按钮，用于验证进度态是否真把点击吞掉。</summary>
        private sealed class ClickProbeButton : FluentProgressButton
        {
            public void RaiseClick()
            {
                OnClick();
            }
        }

        /// <summary>翻页时钟冒烟用实例：固定尺寸、强对比卡面，方便按 DIP 坐标断言像素。</summary>
        private static FluentFlipClock NewFlipClock()
        {
            return new FluentFlipClock
            {
                Width = 420,
                Height = 120,
                DigitSize = new Size(56, 80),
                UseSystemTime = false,
                Is24Hour = true,
                ShowSeconds = true,
                CardBackground = System.Windows.Media.Brushes.White,
                CardForeground = System.Windows.Media.Brushes.Black
            };
        }

        /// <summary>把「翻页中途」与「静止」两帧导出到 _test，人工核对有没有多出一号小字。</summary>
        private static void DumpFlipFrames(FluentFlipClock anim, FluentFlipClock still)
        {
            try
            {
                double[] progress = (double[])PrivateField(anim, "_progress");
                int[] shown = (int[])PrivateField(anim, "_shown");
                int[] target = (int[])PrivateField(anim, "_target");

                // 复位成「秒位 3 -> 4」的半途状态，再取一张图
                shown[5] = 3;
                target[5] = 4;
                progress[5] = 0.75d;
                anim.InvalidateVisual();
                PumpLoaded();
                SavePng(anim, "flip-mid.png");

                progress[5] = 1d;
                shown[5] = 4;
                anim.InvalidateVisual();
                PumpLoaded();
                SavePng(anim, "flip-rest.png");
                SavePng(still, "flip-still.png");

                // 整段折页过程逐帧导出，肉眼核对「小一号幽灵数字」是否真的消失
                var film = new List<string>();
                for (int frame = 1; frame <= 9; frame++)
                {
                    shown[5] = 3;
                    target[5] = 4;
                    progress[5] = frame / 10d;
                    anim.InvalidateVisual();
                    PumpLoaded();
                    string name = "flip-seq" + frame + ".png";
                    SavePng(anim, name);
                    film.Add(name);
                }
            }
            catch (Exception)
            {
                // 导出图片只是辅助，失败不影响断言
            }
        }

        /// <summary>把元素按 4 倍放大渲染成 PNG 存到仓库 _test 目录，便于肉眼核对细节。</summary>
        private static void SavePng(FrameworkElement element, string fileName)
        {
            int width = Math.Max(1, (int)element.ActualWidth);
            int height = Math.Max(1, (int)element.ActualHeight);
            var full = new System.Windows.Media.Imaging.RenderTargetBitmap(width * 4, height * 4, 384, 384, PixelFormats.Pbgra32);
            full.Render(element);
            var crop = new System.Windows.Media.Imaging.CroppedBitmap(
                full, new Int32Rect(width * 4 - 300, (height - 100) * 4, 300, 400));
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(crop));
            string path = System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "_test", fileName);
            using (var stream = System.IO.File.Create(System.IO.Path.GetFullPath(path)))
            {
                encoder.Save(stream);
            }
        }

        /// <summary>把已完成布局的控件按 96dpi 拍成位图，便于按 DIP 坐标取样核对绘制结果。</summary>
        /// <summary>
        /// 把元素自己画成 Pbgra 位图（96dpi，像素与 DIP 一一对应）。
        /// <para>
        /// 注意 <c>RenderTargetBitmap.Render</c> 是按<strong>父级坐标</strong>取内容的：
        /// 元素在宿主窗口里居中时，绘制内容会整体挪到位图外，小元素会一个像素都取不到。
        /// 要按自身坐标取样的控件记得在进宿主前设 <c>HorizontalAlignment=Left / VerticalAlignment=Top</c>。
        /// </para>
        /// </summary>
        /// <summary>
        /// 把控件按已知矩形摆进背景为空的 Canvas，整块父级渲染后数「框内落墨」与「框外落墨」。
        /// 父级不能给 Background：不透明底色会让每个像素都算落墨，越界判据当场失真。
        /// 边界按 ActualWidth/ActualHeight 算，不是请求尺寸——带最小尺寸的控件会被布局抬高。
        /// </summary>
        private static void MeasureBoxInk(FrameworkElement control, out int inside, out int bleed)
        {
            const double canvasWidth = 320;
            const double canvasHeight = 420;
            const double boxLeft = 40;
            const double boxTop = 40;
            var canvas = new Canvas { Width = canvasWidth, Height = canvasHeight };
            Canvas.SetLeft(control, boxLeft);
            Canvas.SetTop(control, boxTop);
            canvas.Children.Add(control);
            canvas.Measure(new Size(canvasWidth, canvasHeight));
            canvas.Arrange(new Rect(0, 0, canvasWidth, canvasHeight));
            canvas.UpdateLayout();

            int stride;
            byte[] pixels = RenderPixels(canvas, out stride);
            int columns = stride / 4;
            int rows = pixels.Length / stride;
            int x0 = (int)boxLeft;
            int y0 = (int)boxTop;
            int x1 = (int)Math.Round(boxLeft + control.ActualWidth);
            int y1 = (int)Math.Round(boxTop + control.ActualHeight);
            inside = 0;
            bleed = 0;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    // 门槛取 0 而不是 8：骨架屏这类用 #06 微透明占位色自绘的控件，alpha 只有 6，按 8 数会误判成没落墨
                    if (pixels[y * stride + x * 4 + 3] <= 0)
                    {
                        continue;
                    }

                    if (x >= x0 && x < x1 && y >= y0 && y < y1)
                    {
                        inside++;
                    }
                    else
                    {
                        bleed++;
                    }
                }
            }
        }

        /// <summary>批量取样用的名字加构造函数（net46 没有值元组，用一个小载体）。</summary>
        private sealed class SelfDrawProbe
        {
            private readonly string _name;
            private readonly Func<FrameworkElement> _build;

            internal SelfDrawProbe(string name, Func<FrameworkElement> build)
            {
                _name = name;
                _build = build;
            }

            public string Name
            {
                get { return _name; }
            }

            public FrameworkElement Build()
            {
                return _build();
            }
        }

        /// <summary>反向对照控件：故意向右、向下各越界 30，用来证明取样器看得见框外落墨。</summary>
        private sealed class BleedProbeControl : Control
        {
            protected override void OnRender(DrawingContext drawingContext)
            {
                base.OnRender(drawingContext);
                drawingContext.DrawRectangle(Brushes.Red, null, new Rect(0, 0, ActualWidth, ActualHeight));
                drawingContext.DrawRectangle(Brushes.Blue, null, new Rect(0, ActualHeight, ActualWidth, 30));
                drawingContext.DrawRectangle(Brushes.Green, null, new Rect(ActualWidth, 0, 30, ActualHeight));
            }
        }

        /// <summary>自绘取样清单，每项都把内容填到会自然越界的程度。</summary>
        private static SelfDrawProbe[] SelfDrawProbes()
        {
            var group = new DrawingGroup();
            using (DrawingContext dc = group.Open())
            {
                dc.DrawRectangle(Brushes.SteelBlue, null, new Rect(0, 0, 120, 90));
            }

            var image = new DrawingImage(group);
            var sparkValues = new List<double>();
            for (int i = 0; i < 40; i++)
            {
                sparkValues.Add(Math.Sin(i / 3.0) * 40 + 50);
            }

            var logEntries = new List<FluentLogEntry>();
            for (int i = 0; i < 40; i++)
            {
                logEntries.Add(new FluentLogEntry(i % 4 == 0 ? FluentLogLevel.Error : FluentLogLevel.Info, "越界取样日志行 " + i, "Sample.Source"));
            }

            var consoleText = new System.Text.StringBuilder();
            for (int i = 0; i < 40; i++)
            {
                consoleText.Append("output line ").Append(i.ToString()).Append('\n');
            }

            var coverFlow = new FluentCoverFlow { Width = 240, Height = 120 };
            for (int i = 0; i < 8; i++)
            {
                coverFlow.Items.Add(null, "帧" + i.ToString());
            }

            var sparkLine = new FluentSparkline { Width = 120, Height = 40, ItemsSource = sparkValues, HighlightLast = true };
            var sparkColumn = new FluentSparkline { Width = 120, Height = 40, ItemsSource = sparkValues, Kind = FluentSparklineKind.Column };
            var stepBar = new FluentStepBar { Width = 240, Height = 110, ShowDescriptions = true, StepIndex = 3 };
            stepBar.Steps.Add("下单");
            stepBar.Steps.Add("付款");
            stepBar.Steps.Add("发货");
            stepBar.Steps.Add("在途");
            stepBar.Steps.Add("签收");
            stepBar.Steps.Add("评价");

            return new SelfDrawProbe[]
            {
                new SelfDrawProbe("封面流", delegate { return coverFlow; }),
                new SelfDrawProbe("控制台", delegate { return new FluentConsole { Width = 240, Height = 120, Text = consoleText.ToString(), ShowLineNumbers = true, ShowTimestamp = true }; }),
                new SelfDrawProbe("日志视图", delegate { return new FluentLogView { Width = 240, Height = 140, Entries = logEntries }; }),
                new SelfDrawProbe("迷你折线", delegate { return sparkLine; }),
                new SelfDrawProbe("迷你柱状", delegate { return sparkColumn; }),
                new SelfDrawProbe("对话气泡", delegate { return new FluentChatBubble { Width = 200, Text = "这段气泡文字故意写得很长，好让排版越过控件右边界，看裁剪有没有把它收住。", Header = "小赵" }; }),
                new SelfDrawProbe("骨架屏", delegate { return new FluentSkeleton { Width = 240, Height = 140, Lines = 8, ShowAvatar = true }; }),
                new SelfDrawProbe("水印", delegate { return new FluentWatermark { Width = 240, Height = 200, Text = "机密文档", Tile = true }; }),
                new SelfDrawProbe("拇指评分", delegate { return new FluentThumbRate { Width = 160, Height = 48, Value = 1 }; }),
                new SelfDrawProbe("月历", delegate { return new FluentCalendar { Width = 240, Height = 120 }; }),
                new SelfDrawProbe("区间滑块", delegate { return new FluentRangeSlider { Width = 240, Height = 40, LowerValue = 20, UpperValue = 80 }; }),
                new SelfDrawProbe("时间条", delegate { return new FluentTimeBar { Width = 240, Height = 60, Minimum = 0, Maximum = 100, SelectionStart = 30, SelectionEnd = 70, ShowLabels = true }; }),
                new SelfDrawProbe("步骤条", delegate { return stepBar; }),
                new SelfDrawProbe("分页条", delegate { return new FluentPagination { Width = 240, Height = 40, DataCount = 900, PageSize = 10 }; }),
                new SelfDrawProbe("对比滑块", delegate { return new FluentCompareSlider { Width = 240, Height = 120, BeforeImage = image, AfterImage = image, Value = 0 }; }),
                new SelfDrawProbe("表盘时钟", delegate { return new FluentClock { Width = 160, Height = 160, UseSystemTime = false, Time = new DateTime(2026, 12, 24, 10, 8, 42), ShowSeconds = true, ShowNumerals = true, ShowDigital = true }; }),
                new SelfDrawProbe("翻页钟", delegate { return new FluentFlipClock { Width = 240, Height = 80, UseSystemTime = false, Time = new DateTime(2026, 12, 24, 10, 8, 42), ShowSeconds = true }; }),
                new SelfDrawProbe("动图宿主", delegate { return new FluentGifImage { Width = 120, Height = 90, Image = image }; }),
                new SelfDrawProbe("时刻选择", delegate { return new FluentTimePicker { Width = 200, Height = 32 }; }),
                new SelfDrawProbe("日历日期选择", delegate { return new FluentCalendarDatePicker { Width = 200, Height = 32 }; }),
                new SelfDrawProbe("日期时间选择", delegate { return new FluentDateTimePicker { Width = 220, Height = 32 }; }),
                new SelfDrawProbe("颜色选择", delegate { return new FluentColorPicker { Width = 200, Height = 32 }; }),
                new SelfDrawProbe("图片框", delegate { return new FluentPictureBox { Width = 120, Height = 90, Source = image, Stretch = Stretch.Fill }; }),
                new SelfDrawProbe("评分控件", delegate { return new FluentRatingControl { Width = 200, Height = 32, Value = 3 }; }),
                new SelfDrawProbe("弧形进度", delegate { return new FluentArc { Width = 120, Height = 120, EndAngle = 300, Thickness = 12 }; }),
                new SelfDrawProbe("日期选择", delegate { return new FluentDatePicker { Width = 200, Height = 32 }; }),
                new SelfDrawProbe("帧预览滑块", delegate { return new FluentPreviewSlider { Width = 200, Height = 120, Image = image, Maximum = 9 }; }),
                new SelfDrawProbe("元素组", delegate { var group = new FluentElementGroup { Width = 240, Height = 90, CellWidth = 60, CellHeight = 34, SelectedIndex = 0 }; for (int i = 0; i < 4; i++) { group.Children.Add(new Button { Content = "项" + i.ToString(), Width = 60, Height = 34 }); } return group; }),
                new SelfDrawProbe("换行面板", delegate { var panel = new FluentWrapPanel { Width = 150, Height = 60 }; for (int i = 0; i < 6; i++) { panel.Children.Add(new Button { Content = "块" + i.ToString(), Width = 60, Height = 34 }); } return panel; }),
            };
        }

        private static byte[] RenderPixels(FrameworkElement element, out int stride)
        {
            int width = Math.Max(1, (int)element.ActualWidth);
            int height = Math.Max(1, (int)element.ActualHeight);
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(element);
            stride = width * 4;
            var pixels = new byte[stride * height];
            bitmap.CopyPixels(pixels, stride, 0);
            return pixels;
        }

        /// <summary>取 Pbgra 位图里某个 DIP 坐标的颜色（96dpi 渲染时像素与 DIP 一一对应）。</summary>
        private static Color PixelAt(byte[] pixels, int stride, double x, double y)
        {
            int index = (int)y * stride + (int)x * 4;
            return Color.FromArgb(pixels[index + 3], pixels[index + 2], pixels[index + 1], pixels[index]);
        }

        /// <summary>数一段竖直条带里的强调色像素，用来确认某条连线画的是哪个颜色。</summary>
        private static int CountAccentPixels(byte[] pixels, int stride, int height, int x0, int x1)
        {
            int hits = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = Math.Max(0, x0); x <= Math.Min(stride / 4 - 1, x1); x++)
                {
                    int index = y * stride + x * 4;
                    // Pbgra 字节序是 B,G,R,A
                    if (pixels[index + 3] > 120 && pixels[index] > 120 && pixels[index] - pixels[index + 2] > 40)
                    {
                        hits++;
                    }
                }
            }
            return hits;
        }

        /// <summary>统计一块矩形区域内的落墨像素数，用来判断某段文字有没有真的画出来。</summary>
        private static int InkCount(byte[] pixels, int stride, int x0, int x1, int y0, int y1)
        {
            return InkCountAtLeast(pixels, stride, x0, x1, y0, y1, 9);
        }

        /// <summary>数一段矩形里 alpha 不低于阈值的像素：占位色这类淡墨要把阈值压到色值本身。</summary>
        private static int InkCountAtLeast(byte[] pixels, int stride, int x0, int x1, int y0, int y1, byte atLeast)
        {
            int ink = 0;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (pixels[y * stride + x * 4 + 3] >= atLeast)
                    {
                        ink++;
                    }
                }
            }

            return ink;
        }

        /// <summary>取一段矩形里的最大 alpha，用来判断「没落墨」是画得淡还是根本没画。</summary>
        private static byte MaxAlpha(byte[] pixels, int stride, int x0, int x1, int y0, int y1)
        {
            byte max = 0;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    byte alpha = pixels[y * stride + x * 4 + 3];
                    if (alpha > max)
                    {
                        max = alpha;
                    }
                }
            }

            return max;
        }

        /// <summary>两张位图是否逐字节相同：数据变了但墨点总数差不多时（折线长度相近），用它判断有没有真的重画。</summary>
        private static bool SamePixels(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>数按钮上方三条扫描线里与焦点外框同色的落墨：那一行只有自绘环会占，框架虚线框不在此处。</summary>
        private static int RingInk(byte[] pixels, int stride, Color ring, int x0, int x1)
        {
            int ink = 0;
            for (int y = 1; y <= 3; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int index = y * stride + x * 4;
                    if (pixels[index + 3] == 255 && pixels[index] == ring.B && pixels[index + 1] == ring.G && pixels[index + 2] == ring.R)
                    {
                        ink++;
                    }
                }
            }

            return ink;
        }

        /// <summary>数同一块区域里两次渲染发生变化的像素，用来确认"多画了一圈"而不是比对具体颜色。</summary>
        private static int DiffInk(byte[] before, byte[] after, int stride, int x0, int x1, int y0, int y1)
        {
            int changed = 0;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int index = y * stride + x * 4;
                    if (before[index] != after[index] || before[index + 1] != after[index + 1]
                        || before[index + 2] != after[index + 2] || before[index + 3] != after[index + 3])
                    {
                        changed++;
                    }
                }
            }

            return changed;
        }

        /// <summary>在代码块的首个段落里找文本完全一致的 Run。</summary>
        private static Run FindRun(FluentCodeBlock block, string text)
        {
            if (block.Document.Blocks.Count == 0)
            {
                return null;
            }

            foreach (Inline inline in ((Paragraph)block.Document.Blocks.FirstBlock).Inlines)
            {
                var run = inline as Run;
                if (run != null && run.Text == text)
                {
                    return run;
                }
            }

            return null;
        }

        /// <summary>取某个片段的着色，找不到就按失败处理。</summary>
        private static Color RunInk(FluentCodeBlock block, string text)
        {
            Run run = FindRun(block, text);
            True(run != null, "找到了片段 " + text);
            return run == null ? Colors.Transparent : ColorOf(run.Foreground);
        }

        /// <summary>把已完成布局的元素按 2 倍分辨率写成 PNG。</summary>
        private static void SaveVisual(FrameworkElement visual, string fileName)
        {
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
                Math.Max(1, (int)(visual.ActualWidth * 2)), Math.Max(1, (int)(visual.ActualHeight * 2)), 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            string path = System.IO.Path.GetFullPath(fileName);
            using (var stream = System.IO.File.Create(path))
            {
                encoder.Save(stream);
            }

            Console.WriteLine("已渲染 " + path + " " + visual.ActualWidth + "x" + visual.ActualHeight);
        }

        private static void RenderInputs()
        {
            FluentPasswordBox password;
            FluentNumberBox number;
            FluentComboBox combo;

            ApplicationThemeManager.Apply(ApplicationTheme.Light);
            SavePanel(BuildInputPanel(false, out password, out number, out combo), "input-render.png");

            // 聚焦态单独一张：数字框拿到键盘焦点后应出现 2px 下划线并露出步进按钮
            SavePanel(BuildInputPanel(true, out password, out number, out combo), "input-render-filled.png");

            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
            SavePanel(BuildInputPanel(true, out password, out number, out combo), "input-render-dark.png");

            // 焦点态：数字框拿到键盘焦点后应出现 2px 强调色下划线，并露出上下步进按钮
            ApplicationThemeManager.Apply(ApplicationTheme.Light);
            StackPanel focusPanel = BuildInputPanel(true, out password, out number, out combo);
            SavePanel(focusPanel, "input-render-focus.png", delegate { number.Focus(); });
            RenderSuggestPopup();
            CloseRenderWindows();
        }

        /// <summary>搭一块列表与滚动控件的展示面板。</summary>
        private static WrapPanel BuildListPanel()
        {
            var panel = new WrapPanel
            {
                Background = ApplicationThemeManager.Palette.ApplicationBackgroundBrush,
                Width = 560,
                Height = 660
            };

            var list = new FluentListBox { Width = 250, Height = 160, Margin = new Thickness(12), SelectedIndex = 1 };
            list.Items.Add("苹果");
            list.Items.Add("香蕉");
            list.Items.Add("樱桃");
            var disabledItem = new ListBoxItem { Content = "榴莲（禁用）", IsEnabled = false };
            list.Items.Add(disabledItem);
            panel.Children.Add(list);

            var checkList = new FluentCheckedListBox { Width = 250, Height = 160, Margin = new Thickness(12), ThreeState = true };
            checkList.Items.Add("已勾选");
            checkList.Items.Add("不确定态");
            checkList.Items.Add("未勾选");
            checkList.Items.Add("再来一行");
            panel.Children.Add(checkList);
            checkList.SetItemChecked(0, true);
            checkList.SetItemCheckState(1, CheckState.Indeterminate);

            var root = new FluentTreeNode { Text = "解决方案", IsExpanded = true };
            var project = new FluentTreeNode { Text = "WpfUi.Common", IsExpanded = true };
            project.Nodes.Add(new FluentTreeNode { Text = "Controls", Icon = new SymbolIcon(SymbolRegular.Folder24) });
            project.Nodes.Add(new FluentTreeNode { Text = "Themes", Icon = new SymbolIcon(SymbolRegular.Folder24) });
            root.Nodes.Add(project);
            root.Nodes.Add(new FluentTreeNode { Text = "README.md", Icon = new SymbolIcon(SymbolRegular.Document24) });
            var tree = new FluentTreeView { Width = 250, Height = 160, Margin = new Thickness(12) };
            tree.Items.Add(root);
            panel.Children.Add(tree);

            var view = new FluentListView { Width = 250, Height = 160, Margin = new Thickness(12) };
            var grid = new GridView();
            grid.Columns.Add(new GridViewColumn { Header = "名称", Width = 110, DisplayMemberBinding = new Binding(".") });
            grid.Columns.Add(new GridViewColumn { Header = "长度", Width = 60, DisplayMemberBinding = new Binding("Length") });
            view.View = grid;
            view.Items.Add("甲乙丙");
            view.Items.Add("一二");
            view.Items.Add("三四五");
            view.SelectedIndex = 0;
            panel.Children.Add(view);

            var inner = new StackPanel();
            for (int i = 1; i <= 20; i++)
            {
                inner.Children.Add(new TextBlock
                {
                    Text = "第 " + i + " 行内容",
                    Margin = new Thickness(10, 4, 10, 4),
                    Foreground = ApplicationThemeManager.Palette.TextFillPrimaryBrush
                });
            }

            var viewer = new FluentScrollViewer { Width = 250, Height = 160, Margin = new Thickness(12), Content = inner };
            panel.Children.Add(viewer);

            var bar = new FluentScrollBar
            {
                Width = 250,
                Margin = new Thickness(12),
                Orientation = Orientation.Horizontal,
                Minimum = 0,
                Maximum = 100,
                Value = 35,
                ViewportSize = 30
            };
            panel.Children.Add(bar);

            return panel;
        }

        private static void RenderLists()
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Light);
            SavePanel(BuildListPanel(), "list-render.png");

            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
            SavePanel(BuildListPanel(), "list-render-dark.png");

            CloseRenderWindows();
        }

        /// <summary>尺寸是否为可参与布局的有限值。net46 没有 <c>double.IsFinite</c>，逐项判。</summary>
        private static bool Finite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool HasFamilyName(FontFamily family, string expected)
        {
            foreach (System.Collections.Generic.KeyValuePair<System.Windows.Markup.XmlLanguage, string> pair in family.FamilyNames)
            {
                if (string.Equals(pair.Value, expected, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string FamilyNameText(FontFamily family)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (System.Collections.Generic.KeyValuePair<System.Windows.Markup.XmlLanguage, string> pair in family.FamilyNames)
            {
                names.Add(pair.Value);
            }

            return string.Join("|", names.ToArray());
        }

        private static bool BackgroundIsDark()
        {
            SolidColorBrush brush = Application.Current.Resources["ApplicationBackgroundBrush"] as SolidColorBrush;
            if (brush == null)
            {
                return false;
            }

            return (0.2126 * brush.Color.R + 0.7152 * brush.Color.G + 0.0722 * brush.Color.B) < 128;
        }

        private static Color ColorOf(Brush brush)
        {
            SolidColorBrush solid = brush as SolidColorBrush;
            if (solid == null)
            {
                throw new InvalidOperationException("期望纯色画刷，实际为 " + (brush == null ? "null" : brush.GetType().Name));
            }

            return solid.Color;
        }

        /// <summary>直接投递按键给控件，触发它的 OnKeyDown 分支（不需要真实键盘焦点）。</summary>
        private static bool RaiseKey(UIElement target, Key key)
        {
            // KeyEventArgs 不接受空的输入源，所以控件必须待在真正显示出来的窗口里
            PresentationSource source = PresentationSource.FromVisual(target);
            True(source != null, "控件已挂在显示的窗口上");
            // 真实按键先向下隧道再向上冒泡，只冒泡一个事件会让控件的 Preview 处理形同虚设
            var preview = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            target.RaiseEvent(preview);
            if (preview.Handled)
            {
                return true;
            }

            var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.KeyDownEvent };
            target.RaiseEvent(args);
            return args.Handled;
        }

        /// <summary>
        /// 模拟一次输入法上屏（TextInput 事件），用来驱动依赖光标位置的逐位输入逻辑。
        /// 走的是键盘的文本输入通道，和 RaiseKey 投递的按键事件不是一回事。
        /// </summary>
        private static void RaiseTextInput(UIElement target, string text)
        {
            var composition = new TextComposition(InputManager.Current, (IInputElement)target, text);
            var args = new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
            {
                RoutedEvent = UIElement.PreviewTextInputEvent,
                Source = target
            };
            target.RaiseEvent(args);
        }

        /// <summary>向控件直接抛一次滚轮事件（正值向上）。</summary>
        private static void RaiseWheel(UIElement target, int delta)        {
            var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta)
            {
                RoutedEvent = UIElement.MouseWheelEvent,
                Source = target
            };
            target.RaiseEvent(args);
        }

        /// <summary>空转消息泵若干毫秒，让 DispatcherTimer 真正走完。</summary>
        private static void PumpDispatcher(int milliseconds)
        {
            var frame = new DispatcherFrame();
            var stop = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
            stop.Tick += delegate { stop.Stop(); frame.Continue = false; };
            stop.Start();
            Dispatcher.PushFrame(frame);
        }

        /// <summary>
        /// 读剪贴板文本，被别的进程占着（<c>CLIPBRD_E_CANT_OPEN</c>）时按退避重试。
        /// 剪贴板是系统级独占资源，一次锁不到不算控件缺陷。
        /// </summary>
        private static string ClipboardText()
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                try
                {
                    return Clipboard.GetText();
                }
                catch (ExternalException)
                {
                    PumpDispatcher(50);
                }
            }

            return string.Empty;
        }

        /// <summary>走 Automation 的 Invoke 模式点一下标题栏按钮，等价于真实鼠标点击。</summary>
        private static void InvokeCaption(FluentCaptionButton button)
        {
            var peer = new System.Windows.Automation.Peers.ButtonAutomationPeer(button);
            ((System.Windows.Automation.Provider.IInvokeProvider)peer).Invoke();
        }

        /// <summary>
        /// 真正按一下按钮：直接抛 ButtonBase.Click，等价于原生触发路径
        /// （CLR 事件包装挂在同一根路由事件上，订阅方照常收到）。
        /// </summary>
        private static void InvokeButton(ButtonBase button)
        {
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
        }

        /// <summary>真正显示一个不可见的离屏窗口，用于需要 PresentationSource 的断言。</summary>
        private static void HostShown(FrameworkElement control)
        {
            var window = new Window
            {
                Content = control,
                Width = 420,
                Height = 240,
                ShowActivated = false,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Opacity = 0,
                Left = -32000,
                Top = -32000
            };

            window.Show();
            window.UpdateLayout();
            _roots.Add(window);
        }

        /// <summary>通知锚定用例的离屏锚定窗口：不激活、不进任务栏、全透明，位置与尺寸可随意改。</summary>
        private static Window ToastOwnerWindow(double left, double top, double width, double height)
        {
            var owner = new Window
            {
                Width = width,
                Height = height,
                Left = left,
                Top = top,
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Opacity = 0
            };

            owner.Show();
            _roots.Add(owner);
            PumpDispatcher(80);
            return owner;
        }

        /// <summary>调通知宿主的私有方法（悬停暂停 / 续计没有公开入口，只能反射）。</summary>
        private static void InvokeToastHost(FluentToastHost host, string name)
        {
            System.Reflection.MethodInfo method = typeof(FluentToastHost).GetMethod(name, PrivateInstance);
            True(method != null, "找到私有方法 " + name);
            method.Invoke(host, null);
        }

        /// <summary>窗口位置断言：HWND 最终落在整数设备像素上，回读值与 DIP 计算值可差不到 1 DIP。</summary>
        private static void NearHost(double expected, double actual, string what)
        {
            if (Math.Abs(expected - actual) > 1.5)
            {
                throw new InvalidOperationException("期望 " + expected + "，实际 " + actual + "（" + what + "）");
            }
        }

        /// <summary>窗口右边界的 DIP 坐标（<c>Window</c> 没有 <c>Right</c>，只能用 Left + 实际宽算）。</summary>
        private static double OwnerRight(Window owner)
        {
            return owner.Left + (owner.ActualWidth > 0 ? owner.ActualWidth : owner.Width);
        }

        /// <summary>ItemsControl 的容器工厂是 protected，自检只能借派生类探一下。</summary>
        private sealed class ComboBoxContainerProbe : FluentComboBox
        {
            public bool BuildsFluentItem()
            {
                return GetContainerForItemOverride() is FluentComboBoxItem;
            }

            public bool OwnsItem(object item)
            {
                return IsItemItsOwnContainerOverride(item);
            }
        }

        /// <summary>下拉框数据源绑定用例的演示模型：给 DisplayMemberPath / SelectedValuePath 提供成员。</summary>
        public sealed class ComboCity
        {
            public string Name { get; set; }
            public string Code { get; set; }
        }

        /// <summary>同款探针：图块网格的容器工厂。</summary>
        private sealed class SmokeGridViewProbe : FluentGridView
        {
            public bool BuildsTile()
            {
                return GetContainerForItemOverride() is FluentGridViewItem;
            }

            public bool OwnsTile(FluentGridViewItem item)
            {
                return IsItemItsOwnContainerOverride(item);
            }
        }

        /// <summary>同款探针：工具条的容器工厂。</summary>
        private sealed class SmokeToolBarProbe : FluentToolBar
        {
            public bool BuildsFluentButton()
            {
                return GetContainerForItemOverride() is FluentToolBarButton;
            }

            public bool OwnsButton(FluentButton item)
            {
                return IsItemItsOwnContainerOverride(item);
            }
        }

        /// <summary>
        /// 把消息泵推到 ContextIdle：比 Render 优先级更高，因此既能让弹层建出可视树，
        /// 也能让 InvalidateVisual 排的那次重绘真正走完，取到的像素才是新状态。
        /// </summary>
        private static void PumpLoaded()
        {
            Dispatcher.CurrentDispatcher.Invoke(delegate { }, DispatcherPriority.ContextIdle);
        }

        private const System.Reflection.BindingFlags PrivateInstance =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        /// <summary>取 picker 基类里那个私有浮层宿主。</summary>
        private static Popup PickerPopup(object picker)
        {
            System.Reflection.FieldInfo field = typeof(FluentPickerBase).GetField("_popup", PrivateInstance);
            return field == null ? null : field.GetValue(picker) as Popup;
        }

        /// <summary>按名字取私有实例字段（个别控件的内部列表没有公开出入口）。</summary>
        private static object PrivateField(object target, string fieldName)
        {
            System.Reflection.FieldInfo field = target.GetType().GetField(fieldName, PrivateInstance);
            True(field != null, "找到私有字段 " + fieldName);
            return field.GetValue(target);
        }

        /// <summary>量一张 280×276 的月历：几何命中全看 ActualWidth / ActualHeight，不必进可视树。</summary>
        private static FluentCalendar LaidOutCalendar()
        {
            var calendar = new FluentCalendar();
            calendar.Measure(new Size(280, 276));
            calendar.Arrange(new Rect(0, 0, 280, 276));
            return calendar;
        }

        /// <summary>走一遍月历的点击命中链（自绘控件没有可视化子元素，只能按坐标投递）。</summary>
        private static void ClickCalendar(FluentCalendar calendar, Point point)
        {
            System.Reflection.MethodInfo handle = typeof(FluentCalendar).GetMethod("HandleClick", PrivateInstance);
            True(handle != null, "找到月历的私有点击处理 HandleClick");
            handle.Invoke(calendar, new object[] { point });
        }

        /// <summary>读月历表头的某个私有命中矩形（Rect.Empty 表示该档没有这一处）。</summary>
        private static Rect CalendarHeaderRect(FluentCalendar calendar, string name)
        {
            return (Rect)typeof(FluentCalendar).GetProperty(name, PrivateInstance).GetValue(calendar, null);
        }

        private static Point CenterOf(Rect rect)
        {
            return new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        }

        /// <summary>表头标题中心：点它切档位。</summary>
        private static Point CalendarTitleCenter(FluentCalendar calendar)
        {
            return CenterOf(CalendarHeaderRect(calendar, "TitleRect"));
        }

        /// <summary>表头箭头中心：side 取 -1 / +1，doubleArrow 为真时是日态那对翻年箭头。</summary>
        private static Point CalendarArrowCenter(FluentCalendar calendar, int side, bool doubleArrow)
        {
            string name = doubleArrow ? (side < 0 ? "PrevYearRect" : "NextYearRect") : (side < 0 ? "PrevRect" : "NextRect");
            return CenterOf(CalendarHeaderRect(calendar, name));
        }

        /// <summary>当前档位下第 index 格的中心点。</summary>
        private static Point CalendarCellCenter(FluentCalendar calendar, int index)
        {
            System.Reflection.MethodInfo cellRect = typeof(FluentCalendar).GetMethod("CellRect", PrivateInstance);
            True(cellRect != null, "找到月历的私有几何 CellRect");
            return CenterOf((Rect)cellRect.Invoke(calendar, new object[] { index }));
        }

        /// <summary>读属性网格的私有行表（RowCount 只给条数，行内容要自己取）。</summary>
        private static List<FluentPropertyGridRow> PropertyGridRows(FluentPropertyGrid grid)
        {
            System.Collections.ObjectModel.ObservableCollection<FluentPropertyGridRow> rows =
                (System.Collections.ObjectModel.ObservableCollection<FluentPropertyGridRow>)PrivateField(grid, "_rows");
            return new List<FluentPropertyGridRow>(rows);
        }

        /// <summary>按显示名找属性行，找不到返回 null。</summary>
        private static FluentPropertyGridRow FindPropertyGridRow(FluentPropertyGrid grid, string displayName)
        {
            List<FluentPropertyGridRow> rows = PropertyGridRows(grid);
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].DisplayName == displayName)
                {
                    return rows[i];
                }
            }

            return null;
        }

        /// <summary>模拟编辑器提交：直接喂一个填好文字的文本框给私有 CommitEditor。</summary>
        private static void CommitPropertyGridEdit(FluentPropertyGrid grid, FluentPropertyGridRow row, string text)
        {
            System.Reflection.MethodInfo commit = typeof(FluentPropertyGrid).GetMethod("CommitEditor", PrivateInstance);
            True(commit != null, "找到私有方法 CommitEditor");
            True(row != null && row.Descriptor != null, "行与描述符齐备");
            FluentTextBox editor = new FluentTextBox { Text = text };
            commit.Invoke(grid, new object[] { editor, row.Descriptor });
        }

        /// <summary>在功能区可视树里找某个文字的命令按钮视图。</summary>
        private static ButtonBase RibbonItemView(FluentRibbon ribbon, string text)
        {
            DependencyObject view = FindByType(ribbon, typeof(FluentRibbonItemView), delegate(DependencyObject node)
            {
                FluentRibbonItemView item = node as FluentRibbonItemView;
                return item != null && item.Text == text;
            });
            return view as ButtonBase;
        }

        /// <summary>按模板里的 x:Name 取部件，用来验样式触发器有没有真的把某块收起。</summary>
        private static FrameworkElement Part(Control control, string name)
        {
            var template = control.Template as ControlTemplate;
            return template == null ? null : template.FindName(name, control) as FrameworkElement;
        }

        /// <summary>深度优先收集浮层里的所有列表（时间选择器有两列）。</summary>
        private static void CollectLists(DependencyObject root, List<ListBox> into)
        {
            if (root == null)
            {
                return;
            }

            ListBox list = root as ListBox;
            if (list != null)
            {
                into.Add(list);
            }

            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                CollectLists(VisualTreeHelper.GetChild(root, i), into);
            }
        }

        /// <summary>
        /// 把位图里所有近似强调色的像素聚成连通块（四邻域），返回每块的外接矩形。
        /// 离屏宿主给的绘制原点不一定从 0 开始，所以按绝对坐标取色不可靠，改用连通块形状判断画的是圆还是块。
        /// </summary>
        private static List<Rect> AccentBlobs(byte[] pixels, int stride, Color accent)
        {
            int width = stride / 4;
            int height = pixels.Length / stride;
            var visited = new bool[width * height];
            var blobs = new List<Rect>();
            var pending = new Stack<int>();

            for (int seed = 0; seed < width * height; seed++)
            {
                if (visited[seed] || !IsAccent(pixels, seed * 4, accent))
                {
                    continue;
                }

                int minX = width, minY = height, maxX = -1, maxY = -1, count = 0;
                pending.Push(seed);
                while (pending.Count > 0)
                {
                    int index = pending.Pop();
                    if (visited[index] || !IsAccent(pixels, index * 4, accent))
                    {
                        continue;
                    }

                    visited[index] = true;
                    int x = index % width;
                    int y = index / width;
                    count++;
                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);

                    if (x > 0) { pending.Push(index - 1); }
                    if (x < width - 1) { pending.Push(index + 1); }
                    if (y > 0) { pending.Push(index - width); }
                    if (y < height - 1) { pending.Push(index + width); }
                }

                // 忽略描边渐变之类零星落墨，只留成片的色块
                if (count >= 120)
                {
                    blobs.Add(new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1));
                }
            }

            return blobs;
        }

        /// <summary>数一个外接框里实际落墨的强调色占比，用来区分圆（约 78%）与圆角块（近乎满）。</summary>
        private static double FillRatio(byte[] pixels, int stride, Color accent, Rect box)
        {
            int hits = 0;
            for (int y = (int)box.Y; y < box.Y + box.Height; y++)
            {
                for (int x = (int)box.X; x < box.X + box.Width; x++)
                {
                    if (IsAccent(pixels, y * stride + x * 4, accent))
                    {
                        hits++;
                    }
                }
            }

            return hits / (box.Width * box.Height);
        }

        private static bool IsAccent(byte[] pixels, int index, Color accent)
        {
            // Pbgra 字节序是 B,G,R,A
            return pixels[index + 3] > 200
                && NearColor(Color.FromRgb(pixels[index + 2], pixels[index + 1], pixels[index]), accent);
        }

        /// <summary>颜色近似比较：渲染链路带 alpha，留一点容差。</summary>
        private static bool NearColor(Color a, Color b)
        {
            return Math.Abs(a.R - b.R) <= 10 && Math.Abs(a.G - b.G) <= 10 && Math.Abs(a.B - b.B) <= 10;
        }

        /// <summary>按文档顺序摊平富文本框里的全部链接（含宿主自己写的）。</summary>
        private static List<Hyperlink> RichLinks(FluentRichTextBox box)
        {
            var hits = new List<Hyperlink>();
            CollectRichLinks(box.Document, hits);
            return hits;
        }

        private static void CollectRichLinks(DependencyObject root, List<Hyperlink> hits)
        {
            foreach (object raw in LogicalTreeHelper.GetChildren(root))
            {
                // 逻辑子节点里混得进 Run 的纯文本字符串，只能先当 object 再筛
                DependencyObject child = raw as DependencyObject;
                if (child == null)
                {
                    continue;
                }

                Hyperlink link = child as Hyperlink;
                if (link != null)
                {
                    hits.Add(link);
                }

                CollectRichLinks(child, hits);
            }
        }

        private static string RichLinkText(Hyperlink link)
        {
            return new TextRange(link.ContentStart, link.ContentEnd).Text;
        }

        private static void Check(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine("[ok]   " + name);
            }
            catch (Exception e)
            {
                _failed++;
                Console.WriteLine("[fail] " + name + " -> " + e.Message);
            }
        }

        private static void True(bool condition, string what)
        {
            if (!condition)
            {
                throw new InvalidOperationException("断言失败: " + what);
            }
        }

        private static void AreEqual<T>(T expected, T actual, string what)
        {
            if (!Equals(expected, actual))
            {
                throw new InvalidOperationException("期望 " + expected + "，实际 " + actual + "（" + what + "）");
            }
        }

        private static void AreEqual<T>(T expected, T actual)
        {
            if (!Equals(expected, actual))
            {
                throw new InvalidOperationException("期望 " + expected + "，实际 " + actual);
            }
        }
    }

    /// <summary>导航自检页：记下最后一次收到的导航模式，供断言核对。</summary>
    public class SmokeNavPageA : FluentPage
    {
        public NavigationMode LastMode { get; internal set; }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LastMode = e.Mode;
        }
    }

    public class SmokeNavPageB : FluentPage
    {
        public NavigationMode LastMode { get; internal set; }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LastMode = e.Mode;
        }
    }

    public class SmokeNavPageC : FluentPage
    {
        public NavigationMode LastMode { get; internal set; }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LastMode = e.Mode;
        }
    }

    public class SmokeNavPageD : FluentPage
    {
        public NavigationMode LastMode { get; internal set; }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LastMode = e.Mode;
        }
    }

    public class SmokeNavPageE : FluentPage
    {
    }

    /// <summary>声明必留的页面，用来验证缓存淘汰不会把它踢掉。</summary>
    public class SmokeNavPageRequired : FluentPage
    {
        public int EnterCount { get; private set; }

        public NavigationMode LastMode { get; private set; }

        public SmokeNavPageRequired()
        {
            NavigationCacheMode = NavigationCacheMode.Required;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            EnterCount++;
            LastMode = e.Mode;
        }
    }

    /// <summary>大数据门禁的行样例：两列自动生成，够让表格算出真实行宽。</summary>
    public class SmokePerfRow
    {
        public SmokePerfRow(string name, int value)
        {
            Name = name;
            Value = value;
        }

        public string Name { get; set; }

        public int Value { get; set; }
    }

    /// <summary>属性网格自检的样例对象：两个中文分类、一条只读行与一条不可浏览行。</summary>
    public class SmokeGridSubject
    {
        public SmokeGridSubject()
            : this("初始")
        {
        }

        public SmokeGridSubject(string name)
        {
            Name = name;
        }

        [System.ComponentModel.Category("信息")]
        [System.ComponentModel.DisplayName("编号")]
        [System.ComponentModel.ReadOnly(true)]
        public string Code
        {
            get { return "A-1"; }
        }

        [System.ComponentModel.Category("常用")]
        [System.ComponentModel.DisplayName("名称")]
        public string Name { get; set; }

        [System.ComponentModel.Category("常用")]
        [System.ComponentModel.DisplayName("金额")]
        public int Amount { get; set; }

        [System.ComponentModel.Browsable(false)]
        public string Hidden
        {
            get { return "不展示"; }
        }
    }
}
