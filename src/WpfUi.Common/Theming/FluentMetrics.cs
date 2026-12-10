using System;
using System.Windows;

namespace WpfUi.Common.Theming
{
    /// <summary>
    /// 非颜色设计令牌（圆角、描边、控件高度、阴影、动效时长）。
    /// 这些值不随主题切换，由 <see cref="ApplicationThemeManager"/> 与主题字典一并注入，
    /// 控件样式通过 <c>{DynamicResource ControlCornerRadius}</c> 之类引用。
    /// </summary>
    public static class FluentMetrics
    {
        // 圆角
        public const double ControlCornerRadius = 4;
        public const double ControlSmallCornerRadius = 3;
        public const double CardCornerRadius = 8;
        public const double OverlayCornerRadius = 8;

        // 描边
        public const double ControlBorderThickness = 1;
        public const double CardBorderThickness = 1;
        public const double FocusBorderThickness = 2;

        // 控件高度
        public const double ControlHeight = 32;
        public const double ControlSmallHeight = 24;
        public const double ControlLargeHeight = 40;

        // 间距
        public const double GapSmall = 4;
        public const double GapMedium = 8;
        public const double GapLarge = 12;
        public const double PageMargin = 12;

        // 动效（毫秒）
        public const int FastAnimationDuration = 90;
        public const int MediumAnimationDuration = 170;
        public const int SlowAnimationDuration = 250;

        // 图标
        public const double IconSize = FluentTypography.DefaultIconFontSize;

        /// <summary>把度量令牌写入资源字典（键名与 wpfui 的 Variables 保持一致）。</summary>
        internal static void Populate(ResourceDictionary dictionary)
        {
            dictionary["ControlCornerRadius"] = new CornerRadius(ControlCornerRadius);
            dictionary["ControlSmallCornerRadius"] = new CornerRadius(ControlSmallCornerRadius);
            dictionary["CardCornerRadius"] = new CornerRadius(CardCornerRadius);
            dictionary["OverlayCornerRadius"] = new CornerRadius(OverlayCornerRadius);

            dictionary["DefaultControlCornerRadius"] = new CornerRadius(ControlCornerRadius);
            dictionary["OverlayCornerRadiusValue"] = OverlayCornerRadius;

            dictionary["ControlBorderThickness"] = new Thickness(ControlBorderThickness);
            dictionary["CardBorderThickness"] = new Thickness(CardBorderThickness);
            dictionary["FocusBorderThickness"] = new Thickness(FocusBorderThickness);

            dictionary["ControlHeight"] = ControlHeight;
            dictionary["ControlSmallHeight"] = ControlSmallHeight;
            dictionary["ControlLargeHeight"] = ControlLargeHeight;

            dictionary["GapSmall"] = GapSmall;
            dictionary["GapMedium"] = GapMedium;
            dictionary["GapLarge"] = GapLarge;
            dictionary["PageMargin"] = new Thickness(PageMargin);

            dictionary["FastAnimationDuration"] = FastAnimationDuration;
            dictionary["MediumAnimationDuration"] = MediumAnimationDuration;
            dictionary["SlowAnimationDuration"] = SlowAnimationDuration;

            dictionary["DefaultIconFontSize"] = IconSize;
            dictionary["DefaultFontSize"] = FluentTypography.BodySize;

            dictionary["TransientDisplacementShadow"] = new Thickness(0, 0, 0, 0);
        }
    }
}
