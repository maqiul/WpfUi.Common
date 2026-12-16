using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace WpfUi.Common.Theming
{
    /// <summary>标记「本字典负责承载主题令牌」，供发布逻辑识别并就地刷新。</summary>
    internal interface IThemeResourceCarrier
    {
    }

    /// <summary>
    /// 主题资源字典：由 <see cref="FluentPalette"/> 在运行时投影生成，整本替换即可全局换肤。
    /// 用它而非普通字典，是为了在合并字典里被识别并就地替换（不依赖 Source Uri）。
    /// </summary>
    internal sealed class ThemeResourceDictionary : ResourceDictionary, IThemeResourceCarrier
    {
    }

    /// <summary>
    /// 全局主题入口：切换浅色 / 深色调色板，把设计令牌投影进 WPF 资源字典并广播变更。
    /// 启动时调用一次 <see cref="Apply(ApplicationTheme)"/>；所有控件样式都用
    /// <c>{DynamicResource …}</c> 引用令牌，字典替换后自动重绘，无需逐控件刷新。
    /// </summary>
    public static class ApplicationThemeManager
    {
        private static FluentPalette _palette = BuildPalette(ApplicationTheme.Light, Theming.AccentColor.GetSystemAccent());
        private static ResourceDictionary _themeResources;

        // 需要跟随主题刷新的资源作用域（应用级 + 显式 Apply(element) 的元素级）
        private static readonly List<WeakReference<ResourceDictionary>> _sites = new List<WeakReference<ResourceDictionary>>();

        public static event EventHandler ThemeChanged;

        public static ApplicationTheme CurrentTheme { get; private set; } = ApplicationTheme.Light;

        /// <summary>实际生效的主题（System 会解析为 Light / Dark）。</summary>
        public static ApplicationTheme EffectiveTheme => _palette.Theme;

        public static FluentPalette Palette => _palette;

        /// <summary>当前强调色。</summary>
        public static Color AccentColor => _palette.SystemAccentColor;

        /// <summary>
        /// 当前主题的资源字典（令牌画刷 / 颜色、度量、字体）。
        /// <para>
        /// 换主题时这里会换成<b>新实例</b>：WPF 的 <c>DynamicResource</c> 只在合并字典这个
        /// 整体被替换 / 增删时通知消费者，就地改写键值不会触发重解析，因此
        /// <see cref="Publish"/> 用新实例顶替旧的合并位点。
        /// </para>
        /// </summary>
        public static ResourceDictionary ThemeResources
        {
            get
            {
                if (_themeResources == null)
                {
                    _themeResources = CreateDictionary(_palette);
                }

                return _themeResources;
            }
        }

        public static void Apply(ApplicationTheme theme)
        {
            Apply(theme, Theming.AccentColor.GetSystemAccent());
        }

        public static void Apply(ApplicationTheme theme, Color accent)
        {
            CurrentTheme = theme;
            _palette = BuildPalette(theme, accent);
            Publish();
            OnThemeChanged();
        }

        public static void ApplySystemTheme()
        {
            Apply(ApplicationTheme.System);
        }

        /// <summary>
        /// 仅重新读取系统强调色（当前主题不变），用于 WM_DWMCOLORIZATIONCOLORCHANGED。
        /// </summary>
        public static void RefreshAccent()
        {
            _palette = BuildPalette(CurrentTheme, Theming.AccentColor.GetSystemAccent());
            Publish();
            OnThemeChanged();
        }

        /// <summary>
        /// 重新读取系统强调色与应用主题（收到 WM_SETTINGCHANGE / WM_DWMCOLORIZATIONCOLORCHANGED 时调用）。
        /// 仅在跟随系统时生效。
        /// </summary>
        public static void RefreshSystemColors()
        {
            if (CurrentTheme != ApplicationTheme.System)
            {
                return;
            }

            _palette = BuildPalette(ApplicationTheme.System, Theming.AccentColor.GetSystemAccent());
            Publish();
            OnThemeChanged();
        }

        /// <summary>
        /// 把当前主题资源注入某个元素的资源作用域（用于需要局部主题隔离的场景）。
        /// 元素会被登记进刷新列表，之后换主题自动跟随。
        /// </summary>
        public static void Apply(FrameworkElement element)
        {
            if (element == null)
            {
                return;
            }

            if (element.Resources == null)
            {
                element.Resources = new ResourceDictionary();
            }

            Track(element.Resources);
            InstallInto(element.Resources);
        }

        /// <summary>
        /// 供 <c>ThemesDictionary</c> 使用：设置主题状态并把令牌写进调用方的字典。
        /// 该字典同时被登记为刷新位点，后续 <see cref="Apply(ApplicationTheme)"/> 会整本替换它。
        /// </summary>
        internal static void ApplyFromCarrier(ResourceDictionary carrier, ApplicationTheme theme)
        {
            CurrentTheme = theme;
            _palette = BuildPalette(theme, Theming.AccentColor.GetSystemAccent());
            _themeResources = CreateDictionary(_palette);
            PopulateInto(carrier, _palette);
            Track(carrier);
            OnThemeChanged();
        }

        private static FluentPalette BuildPalette(ApplicationTheme theme, Color accent)
        {
            ApplicationTheme resolved = theme == ApplicationTheme.System
                ? (Theming.AccentColor.IsSystemThemeDark() ? ApplicationTheme.Dark : ApplicationTheme.Light)
                : theme;

            FluentPalette palette = resolved == ApplicationTheme.Dark
                ? FluentPalette.CreateDark()
                : FluentPalette.CreateLight();

            Theming.AccentColor.FillAccent(palette, accent);
            return palette;
        }

        /// <summary>
        /// 未做 App.xaml 合并时的兜底注入：优先合并到应用级资源，没有 Application
        /// （设计器、宿主自绘窗口）时退化为元素级注入。合并的是 <see cref="ThemeResources"/>
        /// 单例，因此重复调用不会累积字典，换主题也不会失效。
        /// </summary>
        internal static void EnsureInstalled(FrameworkElement element)
        {
            Application application = Application.Current;
            if (application != null)
            {
                Track(application.Resources);
                InstallInto(application.Resources);
                return;
            }

            if (element == null)
            {
                return;
            }

            if (element.Resources == null)
            {
                element.Resources = new ResourceDictionary();
            }

            Track(element.Resources);
            InstallInto(element.Resources);
        }

        /// <summary>登记一个需要跟随主题刷新的资源作用域（弱引用，不阻止回收）。</summary>
        private static void Track(ResourceDictionary root)
        {
            if (root == null)
            {
                return;
            }

            // 没有 Application 时按元素登记，作用域被回收后留下的空壳必须顺手摘掉，
            // 否则表只增不减，每次构造控件都要白扫一遍
            for (int i = _sites.Count - 1; i >= 0; i--)
            {
                ResourceDictionary site;
                if (!_sites[i].TryGetTarget(out site))
                {
                    _sites.RemoveAt(i);
                }
                else if (ReferenceEquals(site, root))
                {
                    return;
                }
            }

            _sites.Add(new WeakReference<ResourceDictionary>(root));
        }

        /// <summary>
        /// 把当前主题字典放进目标作用域：顶替旧的载体（含用户在 App.xaml 声明的
        /// <c>ThemesDictionary</c>），没有则追加。已在位则什么都不做。
        /// </summary>
        private static void InstallInto(ResourceDictionary root)
        {
            if (root == null)
            {
                return;
            }

            ResourceDictionary theme = ThemeResources;
            try
            {
                System.Collections.ObjectModel.Collection<ResourceDictionary> list = root.MergedDictionaries;
                for (int i = 0; i < list.Count; i++)
                {
                    if (ReferenceEquals(list[i], theme))
                    {
                        return;
                    }

                    if (list[i] is IThemeResourceCarrier)
                    {
                        list[i] = theme;
                        return;
                    }
                }

                list.Add(theme);
            }
            catch (InvalidOperationException)
            {
                // 该字典已被别处合并成为只读：忽略，控件仍会从其它作用域取到令牌
            }
        }

        /// <summary>
        /// 把当前主题的全部资源写入目标字典（先清空，保证重复调用不残留旧令牌）。
        /// </summary>
        internal static void PopulateInto(ResourceDictionary target, FluentPalette palette)
        {
            target.Clear();

            FluentMetrics.Populate(target);
            palette.WriteResources(target);
            PopulateFonts(target);
            PopulateCompositeBrushes(target, palette);
        }

        private static void PopulateFonts(ResourceDictionary dictionary)
        {
            dictionary["UiTextFontFamily"] = FluentTypography.Text;
            dictionary["UiDisplayFontFamily"] = FluentTypography.Display;
            dictionary["UiSystemIconFontFamily"] = FluentTypography.SystemIcon;

            // 内嵌 Fluent System Icons：SymbolRegular / SymbolFilled 的码位只有在这两个族下才能解析
            dictionary["FluentSystemIcons"] = FluentTypography.RegularIcon;
            dictionary["FluentSystemIconsRegular"] = FluentTypography.RegularIcon;
            dictionary["FluentSystemIconsFilled"] = FluentTypography.FilledIcon;

            dictionary["CaptionFontSize"] = FluentTypography.CaptionSize;
            dictionary["BodyFontSize"] = FluentTypography.BodySize;
            dictionary["BodyLargeFontSize"] = FluentTypography.BodyLargeSize;
            dictionary["SubtitleFontSize"] = FluentTypography.SubtitleSize;
            dictionary["TitleFontSize"] = FluentTypography.TitleSize;
            dictionary["TitleLargeFontSize"] = FluentTypography.TitleLargeSize;
            dictionary["DisplayFontSize"] = FluentTypography.DisplaySize;
        }

        /// <summary>
        /// 由令牌组合出的派生资源：WinUI 的「浮起描边」是上浅下深的双色渐变，
        /// 焦点框是内外两层，这里一次性算好，样式里直接引用。
        /// </summary>
        private static void PopulateCompositeBrushes(ResourceDictionary dictionary, FluentPalette p)
        {
            dictionary["ControlElevationBorderBrush"] = ElevationBorder(p.ControlStrokeSecondary, p.ControlStrokeDefault);
            // 输入框的描边与按钮同档：Tertiary（浅色系 62% 黑）只用于强描边语义，
            // 拿来做常态边框会让底边过重、其余三面相对看不见。
            dictionary["TextControlElevationBorderBrush"] = ElevationBorder(p.ControlStrokeSecondary, p.ControlStrokeDefault);
            dictionary["CardElevationBorderBrush"] = ElevationBorder(p.CardStrokeDefaultSolid, p.CardStrokeDefault);
            dictionary["ControlOnImageElevationBorderBrush"] = ElevationBorder(p.ControlStrokeOnAccentSecondary, p.ControlStrokeOnAccentDefault);

            dictionary["FocusVisualPrimaryBrush"] = p.FocusStrokeOuterBrush;
            dictionary["FocusVisualSecondaryBrush"] = p.FocusStrokeInnerBrush;

            dictionary["AccentButtonForegroundBrush"] = p.TextOnAccentPrimaryBrush;
            dictionary["AccentButtonBackgroundBrush"] = p.AccentFillDefaultBrush;
            dictionary["AccentButtonBackgroundPointerOverBrush"] = p.AccentFillSecondaryBrush;
            dictionary["AccentButtonBackgroundPressedBrush"] = p.AccentFillTertiaryBrush;
            dictionary["AccentButtonBackgroundDisabledBrush"] = p.AccentFillDisabledBrush;
            dictionary["AccentButtonBorderBrush"] = p.ControlStrokeOnAccentDefaultBrush;

            dictionary["SubtleFillColorSecondaryBrush"] = p.SubtleFillSecondaryBrush;
            dictionary["SubtleFillColorTertiaryBrush"] = p.SubtleFillTertiaryBrush;

            PopulateAppearanceBrushes(dictionary, p);

            // Fluent 标志性的「浮起描边」：Secondary / Primary 用自上而下的渐变而非纯色
            dictionary["SecondaryButtonBorderBrush"] = dictionary["ControlElevationBorderBrush"];
            dictionary["PrimaryButtonBorderBrush"] = dictionary["ControlOnImageElevationBorderBrush"];
        }

        /// <summary>
        /// 把「外观 × 视觉状态」的颜色矩阵投影成资源键，控件样式的 Trigger 直接引用
        /// <c>{Appearance}ButtonBackgroundBrush</c> / <c>…Hover</c> / <c>…Pressed</c> / <c>…Disabled</c>
        /// 与 <c>{Appearance}ButtonForegroundBrush</c> 系列。
        /// <para>
        /// 取值规则与 WinformUi 的 <c>ControlHelper.GetFill</c> / <c>GetForeground</c> 一致；
        /// 差别在于 WPF 画笔自带 alpha 合成，不再需要把半透明令牌预先 Blend 到父背景上。
        /// </para>
        /// </summary>
        private static void PopulateAppearanceBrushes(ResourceDictionary dictionary, FluentPalette p)
        {
            // Secondary（默认）：中性控件填充
            AddAppearance(dictionary, "Secondary", p.ControlFillDefault, p.ControlFillSecondary, p.ControlFillTertiary, p.ControlFillDisabled,
                p.TextFillPrimary, p.TextFillSecondary, p.TextFillDisabled, p.ControlStrokeDefault);

            // Primary：强调色填充，文字取「强调色之上」系列
            AddAppearance(dictionary, "Primary", p.AccentFillDefault, p.AccentFillSecondary, p.AccentFillTertiary, p.AccentFillDisabled,
                p.TextOnAccentPrimary, p.TextOnAccentSecondary, p.TextOnAccentDisabled, p.ControlStrokeOnAccentDefault);

            // 状态色外观：常态用淡背景，悬停转为实心，按下按 WinformUi 的 alpha 160 叠加；描边取该状态的纯色
            AddAppearance(dictionary, "Info", p.SystemFillAttentionBackground, p.SystemFillAttention,
                Theming.AccentColor.Blend(Color.FromArgb(160, p.SystemFillAttention.R, p.SystemFillAttention.G, p.SystemFillAttention.B), p.SystemFillAttentionBackground),
                p.ControlFillDisabled, p.TextFillPrimary, p.TextFillSecondary, p.TextFillDisabled, p.SystemFillAttention);

            AddAppearance(dictionary, "Success", p.SystemFillSuccessBackground, p.SystemFillSuccess,
                Theming.AccentColor.Blend(Color.FromArgb(160, p.SystemFillSuccess.R, p.SystemFillSuccess.G, p.SystemFillSuccess.B), p.SystemFillSuccessBackground),
                p.ControlFillDisabled, p.TextFillPrimary, p.TextFillSecondary, p.TextFillDisabled, p.SystemFillSuccess);

            AddAppearance(dictionary, "Caution", p.SystemFillCautionBackground, p.SystemFillCaution,
                Theming.AccentColor.Blend(Color.FromArgb(160, p.SystemFillCaution.R, p.SystemFillCaution.G, p.SystemFillCaution.B), p.SystemFillCautionBackground),
                p.ControlFillDisabled, p.TextFillPrimary, p.TextFillSecondary, p.TextFillDisabled, p.SystemFillCaution);

            AddAppearance(dictionary, "Danger", p.SystemFillCriticalBackground, p.SystemFillCritical,
                Theming.AccentColor.Blend(Color.FromArgb(160, p.SystemFillCritical.R, p.SystemFillCritical.G, p.SystemFillCritical.B), p.SystemFillCriticalBackground),
                p.ControlFillDisabled, p.TextFillPrimary, p.TextFillSecondary, p.TextFillDisabled, p.SystemFillCritical);

            // Transparent：常态完全透明
            AddAppearance(dictionary, "Transparent", p.ControlFillTransparent, p.SubtleFillSecondary, p.SubtleFillTertiary, p.ControlFillTransparent,
                p.TextFillPrimary, p.TextFillSecondary, p.TextFillDisabled, p.ControlFillTransparent);

            // Dark / Light：固定不随主题变化（与 WinformUi 的常量一致）
            AddAppearance(dictionary, "Dark", Color.FromArgb(255, 32, 32, 32), Color.FromArgb(255, 43, 43, 43), Color.FromArgb(255, 22, 22, 22), Color.FromArgb(255, 32, 32, 32),
                Colors.White, Color.FromArgb(128, 255, 255, 255), Color.FromArgb(85, 255, 255, 255), p.ControlStrokeDefault);

            AddAppearance(dictionary, "Light", Color.FromArgb(255, 250, 250, 250), Colors.White, Color.FromArgb(255, 238, 238, 238), Color.FromArgb(255, 250, 250, 250),
                Color.FromArgb(228, 0, 0, 0), Color.FromArgb(158, 0, 0, 0), Color.FromArgb(92, 0, 0, 0), p.ControlStrokeDefault);

            // Link：不是对外暴露的 Appearance，专供 FluentHyperlinkButton 取强调色文字
            AddAppearance(dictionary, "Link", p.ControlFillTransparent, p.SubtleFillSecondary, p.SubtleFillTertiary, p.ControlFillTransparent,
                p.AccentTextFillPrimary, p.AccentTextFillTertiary, p.AccentTextFillDisabled, p.ControlFillTransparent);
        }

        private static void AddAppearance(
            ResourceDictionary dictionary,
            string name,
            Color normal,
            Color hover,
            Color pressed,
            Color disabled,
            Color foreground,
            Color foregroundPressed,
            Color foregroundDisabled,
            Color border)
        {
            dictionary[name + "ButtonBackgroundBrush"] = Frozen(normal);
            dictionary[name + "ButtonBackgroundHoverBrush"] = Frozen(hover);
            dictionary[name + "ButtonBackgroundPressedBrush"] = Frozen(pressed);
            dictionary[name + "ButtonBackgroundDisabledBrush"] = Frozen(disabled);
            dictionary[name + "ButtonForegroundBrush"] = Frozen(foreground);
            // Fluent 按钮悬停只改底色，文字色与常态一致；缺了这个键引用会解析成 null，文字直接消失
            dictionary[name + "ButtonForegroundHoverBrush"] = Frozen(foreground);
            dictionary[name + "ButtonForegroundPressedBrush"] = Frozen(foregroundPressed);
            dictionary[name + "ButtonForegroundDisabledBrush"] = Frozen(foregroundDisabled);
            dictionary[name + "ButtonBorderBrush"] = Frozen(border);
        }

        private static SolidColorBrush Frozen(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static LinearGradientBrush ElevationBorder(Color strongerBottom, Color lighterTop)
        {
            // WinUI 的浮起感只在底部 3 DIP 内「由重转轻」：底边一档重色，其余三面统一用轻色。
            // 若把渐变铺满整个高度，32 DIP 高的输入框上半截会被拉淡到几乎看不见，
            // 上、左、右三面等于没有，只剩一条下边框。
            var brush = new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 3),
                // 轴心翻到包围盒中线，3 DIP 的渐变带就从顶端挪到底端
                RelativeTransform = new ScaleTransform(0.0, 0.5, 1.0, -1.0)
            };
            brush.GradientStops.Add(new GradientStop(strongerBottom, 0.33));
            brush.GradientStops.Add(new GradientStop(lighterTop, 1.0));
            brush.Freeze();
            return brush;
        }

        /// <summary>按当前调色板生成一份全新的主题资源字典。</summary>
        private static ResourceDictionary CreateDictionary(FluentPalette palette)
        {
            var dictionary = new ThemeResourceDictionary();
            PopulateInto(dictionary, palette);
            return dictionary;
        }

        /// <summary>
        /// 生成新实例并顶替所有已登记作用域里的旧主题字典，让 <c>DynamicResource</c> 收到
        /// 合并项替换通知从而重解析。早于 Application 创建时调用只更新实例，
        /// 控件构造时的 <c>EnsureInstalled</c> 会补上合并位点。
        /// </summary>
        private static void Publish()
        {
            _themeResources = CreateDictionary(_palette);

            Application application = Application.Current;
            if (application != null)
            {
                Track(application.Resources);
            }

            foreach (WeakReference<ResourceDictionary> site in _sites.ToArray())
            {
                ResourceDictionary root;
                if (site.TryGetTarget(out root))
                {
                    InstallInto(root);
                }
            }
        }

        private static void OnThemeChanged()
        {
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }
    }
}
