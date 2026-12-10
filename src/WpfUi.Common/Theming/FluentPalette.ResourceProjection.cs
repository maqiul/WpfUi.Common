// 本文件由 tools/gen_palette.py 自动生成，请勿手工编辑。
// 令牌清单与取值与 WinformUi.Theming.FluentPalette 保持逐一对齐（同名同值），
// 区别仅在于颜色类型为 System.Windows.Media.Color，并额外提供冻结画刷与资源字典投影。

// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.

using System.Windows;
using System.Windows.Media;

namespace WpfUi.Common.Theming
{
    public sealed partial class FluentPalette
    {
        /// <summary>
        /// 把全部令牌写入 WPF 资源字典：每个令牌同时提供 <c>{Token}Color</c>（<see cref="Color"/>）
        /// 与 <c>{Token}Brush</c>（冻结 <see cref="SolidColorBrush"/>），以及一个 <c>Is{Theme}Theme</c> 布尔标记。
        /// 控件样式通过 <c>{DynamicResource TextFillPrimaryBrush}</c> 引用，切换主题时整本字典替换，
        /// 所有 DynamicResource 消费者自动重绘。
        /// </summary>
        internal void WriteResources(ResourceDictionary dictionary)
        {
            dictionary["ThemeName"] = ThemeName;
            dictionary["IsLightTheme"] = Theme == ApplicationTheme.Light;
            dictionary["IsDarkTheme"] = Theme == ApplicationTheme.Dark;

            dictionary["ApplicationBackgroundColor"] = ApplicationBackground;
            dictionary["ApplicationBackgroundBrush"] = ApplicationBackgroundBrush;
            dictionary["KeyboardFocusBorderColor"] = KeyboardFocusBorder;
            dictionary["KeyboardFocusBorderBrush"] = KeyboardFocusBorderBrush;
            dictionary["TextFillPrimaryColor"] = TextFillPrimary;
            dictionary["TextFillPrimaryBrush"] = TextFillPrimaryBrush;
            dictionary["TextFillSecondaryColor"] = TextFillSecondary;
            dictionary["TextFillSecondaryBrush"] = TextFillSecondaryBrush;
            dictionary["TextFillTertiaryColor"] = TextFillTertiary;
            dictionary["TextFillTertiaryBrush"] = TextFillTertiaryBrush;
            dictionary["TextFillDisabledColor"] = TextFillDisabled;
            dictionary["TextFillDisabledBrush"] = TextFillDisabledBrush;
            dictionary["TextPlaceholderColor"] = TextPlaceholder;
            dictionary["TextPlaceholderBrush"] = TextPlaceholderBrush;
            dictionary["TextFillInverseColor"] = TextFillInverse;
            dictionary["TextFillInverseBrush"] = TextFillInverseBrush;
            dictionary["AccentTextFillDisabledColor"] = AccentTextFillDisabled;
            dictionary["AccentTextFillDisabledBrush"] = AccentTextFillDisabledBrush;
            dictionary["TextOnAccentSelectedTextColor"] = TextOnAccentSelectedText;
            dictionary["TextOnAccentSelectedTextBrush"] = TextOnAccentSelectedTextBrush;
            dictionary["TextOnAccentPrimaryColor"] = TextOnAccentPrimary;
            dictionary["TextOnAccentPrimaryBrush"] = TextOnAccentPrimaryBrush;
            dictionary["TextOnAccentSecondaryColor"] = TextOnAccentSecondary;
            dictionary["TextOnAccentSecondaryBrush"] = TextOnAccentSecondaryBrush;
            dictionary["TextOnAccentDisabledColor"] = TextOnAccentDisabled;
            dictionary["TextOnAccentDisabledBrush"] = TextOnAccentDisabledBrush;
            dictionary["ControlFillDefaultColor"] = ControlFillDefault;
            dictionary["ControlFillDefaultBrush"] = ControlFillDefaultBrush;
            dictionary["ControlFillSecondaryColor"] = ControlFillSecondary;
            dictionary["ControlFillSecondaryBrush"] = ControlFillSecondaryBrush;
            dictionary["ControlFillTertiaryColor"] = ControlFillTertiary;
            dictionary["ControlFillTertiaryBrush"] = ControlFillTertiaryBrush;
            dictionary["ControlFillDisabledColor"] = ControlFillDisabled;
            dictionary["ControlFillDisabledBrush"] = ControlFillDisabledBrush;
            dictionary["ControlFillTransparentColor"] = ControlFillTransparent;
            dictionary["ControlFillTransparentBrush"] = ControlFillTransparentBrush;
            dictionary["ControlFillInputActiveColor"] = ControlFillInputActive;
            dictionary["ControlFillInputActiveBrush"] = ControlFillInputActiveBrush;
            dictionary["ControlStrongFillDefaultColor"] = ControlStrongFillDefault;
            dictionary["ControlStrongFillDefaultBrush"] = ControlStrongFillDefaultBrush;
            dictionary["ControlStrongFillDisabledColor"] = ControlStrongFillDisabled;
            dictionary["ControlStrongFillDisabledBrush"] = ControlStrongFillDisabledBrush;
            dictionary["ControlSolidFillDefaultColor"] = ControlSolidFillDefault;
            dictionary["ControlSolidFillDefaultBrush"] = ControlSolidFillDefaultBrush;
            dictionary["SubtleFillTransparentColor"] = SubtleFillTransparent;
            dictionary["SubtleFillTransparentBrush"] = SubtleFillTransparentBrush;
            dictionary["SubtleFillSecondaryColor"] = SubtleFillSecondary;
            dictionary["SubtleFillSecondaryBrush"] = SubtleFillSecondaryBrush;
            dictionary["SubtleFillTertiaryColor"] = SubtleFillTertiary;
            dictionary["SubtleFillTertiaryBrush"] = SubtleFillTertiaryBrush;
            dictionary["SubtleFillDisabledColor"] = SubtleFillDisabled;
            dictionary["SubtleFillDisabledBrush"] = SubtleFillDisabledBrush;
            dictionary["ControlAltFillTransparentColor"] = ControlAltFillTransparent;
            dictionary["ControlAltFillTransparentBrush"] = ControlAltFillTransparentBrush;
            dictionary["ControlAltFillSecondaryColor"] = ControlAltFillSecondary;
            dictionary["ControlAltFillSecondaryBrush"] = ControlAltFillSecondaryBrush;
            dictionary["ControlAltFillTertiaryColor"] = ControlAltFillTertiary;
            dictionary["ControlAltFillTertiaryBrush"] = ControlAltFillTertiaryBrush;
            dictionary["ControlAltFillQuarternaryColor"] = ControlAltFillQuarternary;
            dictionary["ControlAltFillQuarternaryBrush"] = ControlAltFillQuarternaryBrush;
            dictionary["ControlAltFillDisabledColor"] = ControlAltFillDisabled;
            dictionary["ControlAltFillDisabledBrush"] = ControlAltFillDisabledBrush;
            dictionary["ControlOnImageFillDefaultColor"] = ControlOnImageFillDefault;
            dictionary["ControlOnImageFillDefaultBrush"] = ControlOnImageFillDefaultBrush;
            dictionary["ControlOnImageFillSecondaryColor"] = ControlOnImageFillSecondary;
            dictionary["ControlOnImageFillSecondaryBrush"] = ControlOnImageFillSecondaryBrush;
            dictionary["ControlOnImageFillTertiaryColor"] = ControlOnImageFillTertiary;
            dictionary["ControlOnImageFillTertiaryBrush"] = ControlOnImageFillTertiaryBrush;
            dictionary["ControlOnImageFillDisabledColor"] = ControlOnImageFillDisabled;
            dictionary["ControlOnImageFillDisabledBrush"] = ControlOnImageFillDisabledBrush;
            dictionary["AccentFillDisabledColor"] = AccentFillDisabled;
            dictionary["AccentFillDisabledBrush"] = AccentFillDisabledBrush;
            dictionary["ControlStrokeDefaultColor"] = ControlStrokeDefault;
            dictionary["ControlStrokeDefaultBrush"] = ControlStrokeDefaultBrush;
            dictionary["ControlStrokeSecondaryColor"] = ControlStrokeSecondary;
            dictionary["ControlStrokeSecondaryBrush"] = ControlStrokeSecondaryBrush;
            dictionary["ControlStrokeTertiaryColor"] = ControlStrokeTertiary;
            dictionary["ControlStrokeTertiaryBrush"] = ControlStrokeTertiaryBrush;
            dictionary["ControlStrokeOnAccentDefaultColor"] = ControlStrokeOnAccentDefault;
            dictionary["ControlStrokeOnAccentDefaultBrush"] = ControlStrokeOnAccentDefaultBrush;
            dictionary["ControlStrokeOnAccentSecondaryColor"] = ControlStrokeOnAccentSecondary;
            dictionary["ControlStrokeOnAccentSecondaryBrush"] = ControlStrokeOnAccentSecondaryBrush;
            dictionary["ControlStrokeOnAccentTertiaryColor"] = ControlStrokeOnAccentTertiary;
            dictionary["ControlStrokeOnAccentTertiaryBrush"] = ControlStrokeOnAccentTertiaryBrush;
            dictionary["ControlStrokeOnAccentDisabledColor"] = ControlStrokeOnAccentDisabled;
            dictionary["ControlStrokeOnAccentDisabledBrush"] = ControlStrokeOnAccentDisabledBrush;
            dictionary["ControlStrokeForStrongFillWhenOnImageColor"] = ControlStrokeForStrongFillWhenOnImage;
            dictionary["ControlStrokeForStrongFillWhenOnImageBrush"] = ControlStrokeForStrongFillWhenOnImageBrush;
            dictionary["CardStrokeDefaultColor"] = CardStrokeDefault;
            dictionary["CardStrokeDefaultBrush"] = CardStrokeDefaultBrush;
            dictionary["CardStrokeDefaultSolidColor"] = CardStrokeDefaultSolid;
            dictionary["CardStrokeDefaultSolidBrush"] = CardStrokeDefaultSolidBrush;
            dictionary["ControlStrongStrokeDefaultColor"] = ControlStrongStrokeDefault;
            dictionary["ControlStrongStrokeDefaultBrush"] = ControlStrongStrokeDefaultBrush;
            dictionary["ControlStrongStrokeDisabledColor"] = ControlStrongStrokeDisabled;
            dictionary["ControlStrongStrokeDisabledBrush"] = ControlStrongStrokeDisabledBrush;
            dictionary["SurfaceStrokeDefaultColor"] = SurfaceStrokeDefault;
            dictionary["SurfaceStrokeDefaultBrush"] = SurfaceStrokeDefaultBrush;
            dictionary["SurfaceStrokeFlyoutColor"] = SurfaceStrokeFlyout;
            dictionary["SurfaceStrokeFlyoutBrush"] = SurfaceStrokeFlyoutBrush;
            dictionary["SurfaceStrokeInverseColor"] = SurfaceStrokeInverse;
            dictionary["SurfaceStrokeInverseBrush"] = SurfaceStrokeInverseBrush;
            dictionary["DividerStrokeDefaultColor"] = DividerStrokeDefault;
            dictionary["DividerStrokeDefaultBrush"] = DividerStrokeDefaultBrush;
            dictionary["FocusStrokeOuterColor"] = FocusStrokeOuter;
            dictionary["FocusStrokeOuterBrush"] = FocusStrokeOuterBrush;
            dictionary["FocusStrokeInnerColor"] = FocusStrokeInner;
            dictionary["FocusStrokeInnerBrush"] = FocusStrokeInnerBrush;
            dictionary["CardBackgroundFillDefaultColor"] = CardBackgroundFillDefault;
            dictionary["CardBackgroundFillDefaultBrush"] = CardBackgroundFillDefaultBrush;
            dictionary["CardBackgroundFillSecondaryColor"] = CardBackgroundFillSecondary;
            dictionary["CardBackgroundFillSecondaryBrush"] = CardBackgroundFillSecondaryBrush;
            dictionary["SmokeFillDefaultColor"] = SmokeFillDefault;
            dictionary["SmokeFillDefaultBrush"] = SmokeFillDefaultBrush;
            dictionary["LayerFillDefaultColor"] = LayerFillDefault;
            dictionary["LayerFillDefaultBrush"] = LayerFillDefaultBrush;
            dictionary["LayerFillAltColor"] = LayerFillAlt;
            dictionary["LayerFillAltBrush"] = LayerFillAltBrush;
            dictionary["LayerOnAcrylicFillDefaultColor"] = LayerOnAcrylicFillDefault;
            dictionary["LayerOnAcrylicFillDefaultBrush"] = LayerOnAcrylicFillDefaultBrush;
            dictionary["LayerOnAccentAcrylicFillDefaultColor"] = LayerOnAccentAcrylicFillDefault;
            dictionary["LayerOnAccentAcrylicFillDefaultBrush"] = LayerOnAccentAcrylicFillDefaultBrush;
            dictionary["AcrylicBackgroundFillDefaultColor"] = AcrylicBackgroundFillDefault;
            dictionary["AcrylicBackgroundFillDefaultBrush"] = AcrylicBackgroundFillDefaultBrush;
            dictionary["LayerOnMicaBaseAltFillDefaultColor"] = LayerOnMicaBaseAltFillDefault;
            dictionary["LayerOnMicaBaseAltFillDefaultBrush"] = LayerOnMicaBaseAltFillDefaultBrush;
            dictionary["LayerOnMicaBaseAltFillSecondaryColor"] = LayerOnMicaBaseAltFillSecondary;
            dictionary["LayerOnMicaBaseAltFillSecondaryBrush"] = LayerOnMicaBaseAltFillSecondaryBrush;
            dictionary["LayerOnMicaBaseAltFillTertiaryColor"] = LayerOnMicaBaseAltFillTertiary;
            dictionary["LayerOnMicaBaseAltFillTertiaryBrush"] = LayerOnMicaBaseAltFillTertiaryBrush;
            dictionary["LayerOnMicaBaseAltFillTransparentColor"] = LayerOnMicaBaseAltFillTransparent;
            dictionary["LayerOnMicaBaseAltFillTransparentBrush"] = LayerOnMicaBaseAltFillTransparentBrush;
            dictionary["SolidBackgroundFillBaseColor"] = SolidBackgroundFillBase;
            dictionary["SolidBackgroundFillBaseBrush"] = SolidBackgroundFillBaseBrush;
            dictionary["SolidBackgroundFillSecondaryColor"] = SolidBackgroundFillSecondary;
            dictionary["SolidBackgroundFillSecondaryBrush"] = SolidBackgroundFillSecondaryBrush;
            dictionary["SolidBackgroundFillTertiaryColor"] = SolidBackgroundFillTertiary;
            dictionary["SolidBackgroundFillTertiaryBrush"] = SolidBackgroundFillTertiaryBrush;
            dictionary["SolidBackgroundFillQuarternaryColor"] = SolidBackgroundFillQuarternary;
            dictionary["SolidBackgroundFillQuarternaryBrush"] = SolidBackgroundFillQuarternaryBrush;
            dictionary["SolidBackgroundFillBaseAltColor"] = SolidBackgroundFillBaseAlt;
            dictionary["SolidBackgroundFillBaseAltBrush"] = SolidBackgroundFillBaseAltBrush;
            dictionary["SystemFillAttentionColor"] = SystemFillAttention;
            dictionary["SystemFillAttentionBrush"] = SystemFillAttentionBrush;
            dictionary["SystemFillInformationalColor"] = SystemFillInformational;
            dictionary["SystemFillInformationalBrush"] = SystemFillInformationalBrush;
            dictionary["SystemFillSuccessColor"] = SystemFillSuccess;
            dictionary["SystemFillSuccessBrush"] = SystemFillSuccessBrush;
            dictionary["SystemFillCautionColor"] = SystemFillCaution;
            dictionary["SystemFillCautionBrush"] = SystemFillCautionBrush;
            dictionary["SystemFillCriticalColor"] = SystemFillCritical;
            dictionary["SystemFillCriticalBrush"] = SystemFillCriticalBrush;
            dictionary["SystemFillNeutralColor"] = SystemFillNeutral;
            dictionary["SystemFillNeutralBrush"] = SystemFillNeutralBrush;
            dictionary["SystemFillSolidNeutralColor"] = SystemFillSolidNeutral;
            dictionary["SystemFillSolidNeutralBrush"] = SystemFillSolidNeutralBrush;
            dictionary["SystemFillAttentionBackgroundColor"] = SystemFillAttentionBackground;
            dictionary["SystemFillAttentionBackgroundBrush"] = SystemFillAttentionBackgroundBrush;
            dictionary["SystemFillSuccessBackgroundColor"] = SystemFillSuccessBackground;
            dictionary["SystemFillSuccessBackgroundBrush"] = SystemFillSuccessBackgroundBrush;
            dictionary["SystemFillCautionBackgroundColor"] = SystemFillCautionBackground;
            dictionary["SystemFillCautionBackgroundBrush"] = SystemFillCautionBackgroundBrush;
            dictionary["SystemFillCriticalBackgroundColor"] = SystemFillCriticalBackground;
            dictionary["SystemFillCriticalBackgroundBrush"] = SystemFillCriticalBackgroundBrush;
            dictionary["SystemFillNeutralBackgroundColor"] = SystemFillNeutralBackground;
            dictionary["SystemFillNeutralBackgroundBrush"] = SystemFillNeutralBackgroundBrush;
            dictionary["SystemFillSolidAttentionBackgroundColor"] = SystemFillSolidAttentionBackground;
            dictionary["SystemFillSolidAttentionBackgroundBrush"] = SystemFillSolidAttentionBackgroundBrush;
            dictionary["SystemFillSolidNeutralBackgroundColor"] = SystemFillSolidNeutralBackground;
            dictionary["SystemFillSolidNeutralBackgroundBrush"] = SystemFillSolidNeutralBackgroundBrush;
            dictionary["SystemAccentColorColor"] = SystemAccentColor;
            dictionary["SystemAccentColorBrush"] = SystemAccentColorBrush;
            dictionary["SystemAccentColorPrimaryColor"] = SystemAccentColorPrimary;
            dictionary["SystemAccentColorPrimaryBrush"] = SystemAccentColorPrimaryBrush;
            dictionary["SystemAccentColorSecondaryColor"] = SystemAccentColorSecondary;
            dictionary["SystemAccentColorSecondaryBrush"] = SystemAccentColorSecondaryBrush;
            dictionary["SystemAccentColorTertiaryColor"] = SystemAccentColorTertiary;
            dictionary["SystemAccentColorTertiaryBrush"] = SystemAccentColorTertiaryBrush;
            dictionary["AccentFillDefaultColor"] = AccentFillDefault;
            dictionary["AccentFillDefaultBrush"] = AccentFillDefaultBrush;
            dictionary["AccentFillSecondaryColor"] = AccentFillSecondary;
            dictionary["AccentFillSecondaryBrush"] = AccentFillSecondaryBrush;
            dictionary["AccentFillTertiaryColor"] = AccentFillTertiary;
            dictionary["AccentFillTertiaryBrush"] = AccentFillTertiaryBrush;
            dictionary["AccentTextFillPrimaryColor"] = AccentTextFillPrimary;
            dictionary["AccentTextFillPrimaryBrush"] = AccentTextFillPrimaryBrush;
            dictionary["AccentTextFillSecondaryColor"] = AccentTextFillSecondary;
            dictionary["AccentTextFillSecondaryBrush"] = AccentTextFillSecondaryBrush;
            dictionary["AccentTextFillTertiaryColor"] = AccentTextFillTertiary;
            dictionary["AccentTextFillTertiaryBrush"] = AccentTextFillTertiaryBrush;
            dictionary["AccentFillSelectedTextBackgroundColor"] = AccentFillSelectedTextBackground;
            dictionary["AccentFillSelectedTextBackgroundBrush"] = AccentFillSelectedTextBackgroundBrush;

        }

    }
}
