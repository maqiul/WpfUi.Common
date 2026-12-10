// 本文件由 tools/gen_palette.py 自动生成，请勿手工编辑。
// 令牌清单与取值与 WinformUi.Theming.FluentPalette 保持逐一对齐（同名同值），
// 区别仅在于颜色类型为 System.Windows.Media.Color，并额外提供冻结画刷与资源字典投影。

// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Media;

namespace WpfUi.Common.Theming
{
    /// <summary>
    /// Fluent Design 颜色令牌（浅色 / 深色两套取值），与 WinformUi 的调色板一一对应。
    /// 强调色相关令牌由 <see cref="AccentColor.FillAccent" /> 在应用主题时计算填入。
    /// </summary>
    public sealed partial class FluentPalette
    {
        private readonly Dictionary<string, Brush> _brushCache = new Dictionary<string, Brush>();

        public ApplicationTheme Theme { get; internal set; }

        public Color ApplicationBackground { get; internal set; }
        public Color KeyboardFocusBorder { get; internal set; }
        public Color TextFillPrimary { get; internal set; }
        public Color TextFillSecondary { get; internal set; }
        public Color TextFillTertiary { get; internal set; }
        public Color TextFillDisabled { get; internal set; }
        public Color TextPlaceholder { get; internal set; }
        public Color TextFillInverse { get; internal set; }
        public Color AccentTextFillDisabled { get; internal set; }
        public Color TextOnAccentSelectedText { get; internal set; }
        public Color TextOnAccentPrimary { get; internal set; }
        public Color TextOnAccentSecondary { get; internal set; }
        public Color TextOnAccentDisabled { get; internal set; }
        public Color ControlFillDefault { get; internal set; }
        public Color ControlFillSecondary { get; internal set; }
        public Color ControlFillTertiary { get; internal set; }
        public Color ControlFillDisabled { get; internal set; }
        public Color ControlFillTransparent { get; internal set; }
        public Color ControlFillInputActive { get; internal set; }
        public Color ControlStrongFillDefault { get; internal set; }
        public Color ControlStrongFillDisabled { get; internal set; }
        public Color ControlSolidFillDefault { get; internal set; }
        public Color SubtleFillTransparent { get; internal set; }
        public Color SubtleFillSecondary { get; internal set; }
        public Color SubtleFillTertiary { get; internal set; }
        public Color SubtleFillDisabled { get; internal set; }
        public Color ControlAltFillTransparent { get; internal set; }
        public Color ControlAltFillSecondary { get; internal set; }
        public Color ControlAltFillTertiary { get; internal set; }
        public Color ControlAltFillQuarternary { get; internal set; }
        public Color ControlAltFillDisabled { get; internal set; }
        public Color ControlOnImageFillDefault { get; internal set; }
        public Color ControlOnImageFillSecondary { get; internal set; }
        public Color ControlOnImageFillTertiary { get; internal set; }
        public Color ControlOnImageFillDisabled { get; internal set; }
        public Color AccentFillDisabled { get; internal set; }
        public Color ControlStrokeDefault { get; internal set; }
        public Color ControlStrokeSecondary { get; internal set; }
        public Color ControlStrokeTertiary { get; internal set; }
        public Color ControlStrokeOnAccentDefault { get; internal set; }
        public Color ControlStrokeOnAccentSecondary { get; internal set; }
        public Color ControlStrokeOnAccentTertiary { get; internal set; }
        public Color ControlStrokeOnAccentDisabled { get; internal set; }
        public Color ControlStrokeForStrongFillWhenOnImage { get; internal set; }
        public Color CardStrokeDefault { get; internal set; }
        public Color CardStrokeDefaultSolid { get; internal set; }
        public Color ControlStrongStrokeDefault { get; internal set; }
        public Color ControlStrongStrokeDisabled { get; internal set; }
        public Color SurfaceStrokeDefault { get; internal set; }
        public Color SurfaceStrokeFlyout { get; internal set; }
        public Color SurfaceStrokeInverse { get; internal set; }
        public Color DividerStrokeDefault { get; internal set; }
        public Color FocusStrokeOuter { get; internal set; }
        public Color FocusStrokeInner { get; internal set; }
        public Color CardBackgroundFillDefault { get; internal set; }
        public Color CardBackgroundFillSecondary { get; internal set; }
        public Color SmokeFillDefault { get; internal set; }
        public Color LayerFillDefault { get; internal set; }
        public Color LayerFillAlt { get; internal set; }
        public Color LayerOnAcrylicFillDefault { get; internal set; }
        public Color LayerOnAccentAcrylicFillDefault { get; internal set; }
        public Color AcrylicBackgroundFillDefault { get; internal set; }
        public Color LayerOnMicaBaseAltFillDefault { get; internal set; }
        public Color LayerOnMicaBaseAltFillSecondary { get; internal set; }
        public Color LayerOnMicaBaseAltFillTertiary { get; internal set; }
        public Color LayerOnMicaBaseAltFillTransparent { get; internal set; }
        public Color SolidBackgroundFillBase { get; internal set; }
        public Color SolidBackgroundFillSecondary { get; internal set; }
        public Color SolidBackgroundFillTertiary { get; internal set; }
        public Color SolidBackgroundFillQuarternary { get; internal set; }
        public Color SolidBackgroundFillBaseAlt { get; internal set; }
        public Color SystemFillAttention { get; internal set; }
        public Color SystemFillInformational { get; internal set; }
        public Color SystemFillSuccess { get; internal set; }
        public Color SystemFillCaution { get; internal set; }
        public Color SystemFillCritical { get; internal set; }
        public Color SystemFillNeutral { get; internal set; }
        public Color SystemFillSolidNeutral { get; internal set; }
        public Color SystemFillAttentionBackground { get; internal set; }
        public Color SystemFillSuccessBackground { get; internal set; }
        public Color SystemFillCautionBackground { get; internal set; }
        public Color SystemFillCriticalBackground { get; internal set; }
        public Color SystemFillNeutralBackground { get; internal set; }
        public Color SystemFillSolidAttentionBackground { get; internal set; }
        public Color SystemFillSolidNeutralBackground { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color SystemAccentColor { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color SystemAccentColorPrimary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color SystemAccentColorSecondary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color SystemAccentColorTertiary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color AccentFillDefault { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color AccentFillSecondary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color AccentFillTertiary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color AccentTextFillPrimary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color AccentTextFillSecondary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color AccentTextFillTertiary { get; internal set; }
        /// <summary>强调色派生令牌，由 <see cref="AccentColor.FillAccent" /> 在应用主题时写入。</summary>
        public Color AccentFillSelectedTextBackground { get; internal set; }

        /// <summary>当前主题名（Light / Dark），用于资源键前缀与调试输出。</summary>
        public string ThemeName => Theme == ApplicationTheme.Dark ? "Dark" : "Light";

        /// <summary><see cref="ApplicationBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ApplicationBackgroundBrush => GetOrAddBrush("ApplicationBackgroundBrush", ApplicationBackground);
        /// <summary><see cref="KeyboardFocusBorder"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush KeyboardFocusBorderBrush => GetOrAddBrush("KeyboardFocusBorderBrush", KeyboardFocusBorder);
        /// <summary><see cref="TextFillPrimary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextFillPrimaryBrush => GetOrAddBrush("TextFillPrimaryBrush", TextFillPrimary);
        /// <summary><see cref="TextFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextFillSecondaryBrush => GetOrAddBrush("TextFillSecondaryBrush", TextFillSecondary);
        /// <summary><see cref="TextFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextFillTertiaryBrush => GetOrAddBrush("TextFillTertiaryBrush", TextFillTertiary);
        /// <summary><see cref="TextFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextFillDisabledBrush => GetOrAddBrush("TextFillDisabledBrush", TextFillDisabled);
        /// <summary><see cref="TextPlaceholder"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextPlaceholderBrush => GetOrAddBrush("TextPlaceholderBrush", TextPlaceholder);
        /// <summary><see cref="TextFillInverse"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextFillInverseBrush => GetOrAddBrush("TextFillInverseBrush", TextFillInverse);
        /// <summary><see cref="AccentTextFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentTextFillDisabledBrush => GetOrAddBrush("AccentTextFillDisabledBrush", AccentTextFillDisabled);
        /// <summary><see cref="TextOnAccentSelectedText"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextOnAccentSelectedTextBrush => GetOrAddBrush("TextOnAccentSelectedTextBrush", TextOnAccentSelectedText);
        /// <summary><see cref="TextOnAccentPrimary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextOnAccentPrimaryBrush => GetOrAddBrush("TextOnAccentPrimaryBrush", TextOnAccentPrimary);
        /// <summary><see cref="TextOnAccentSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextOnAccentSecondaryBrush => GetOrAddBrush("TextOnAccentSecondaryBrush", TextOnAccentSecondary);
        /// <summary><see cref="TextOnAccentDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush TextOnAccentDisabledBrush => GetOrAddBrush("TextOnAccentDisabledBrush", TextOnAccentDisabled);
        /// <summary><see cref="ControlFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlFillDefaultBrush => GetOrAddBrush("ControlFillDefaultBrush", ControlFillDefault);
        /// <summary><see cref="ControlFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlFillSecondaryBrush => GetOrAddBrush("ControlFillSecondaryBrush", ControlFillSecondary);
        /// <summary><see cref="ControlFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlFillTertiaryBrush => GetOrAddBrush("ControlFillTertiaryBrush", ControlFillTertiary);
        /// <summary><see cref="ControlFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlFillDisabledBrush => GetOrAddBrush("ControlFillDisabledBrush", ControlFillDisabled);
        /// <summary><see cref="ControlFillTransparent"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlFillTransparentBrush => GetOrAddBrush("ControlFillTransparentBrush", ControlFillTransparent);
        /// <summary><see cref="ControlFillInputActive"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlFillInputActiveBrush => GetOrAddBrush("ControlFillInputActiveBrush", ControlFillInputActive);
        /// <summary><see cref="ControlStrongFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrongFillDefaultBrush => GetOrAddBrush("ControlStrongFillDefaultBrush", ControlStrongFillDefault);
        /// <summary><see cref="ControlStrongFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrongFillDisabledBrush => GetOrAddBrush("ControlStrongFillDisabledBrush", ControlStrongFillDisabled);
        /// <summary><see cref="ControlSolidFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlSolidFillDefaultBrush => GetOrAddBrush("ControlSolidFillDefaultBrush", ControlSolidFillDefault);
        /// <summary><see cref="SubtleFillTransparent"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SubtleFillTransparentBrush => GetOrAddBrush("SubtleFillTransparentBrush", SubtleFillTransparent);
        /// <summary><see cref="SubtleFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SubtleFillSecondaryBrush => GetOrAddBrush("SubtleFillSecondaryBrush", SubtleFillSecondary);
        /// <summary><see cref="SubtleFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SubtleFillTertiaryBrush => GetOrAddBrush("SubtleFillTertiaryBrush", SubtleFillTertiary);
        /// <summary><see cref="SubtleFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SubtleFillDisabledBrush => GetOrAddBrush("SubtleFillDisabledBrush", SubtleFillDisabled);
        /// <summary><see cref="ControlAltFillTransparent"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlAltFillTransparentBrush => GetOrAddBrush("ControlAltFillTransparentBrush", ControlAltFillTransparent);
        /// <summary><see cref="ControlAltFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlAltFillSecondaryBrush => GetOrAddBrush("ControlAltFillSecondaryBrush", ControlAltFillSecondary);
        /// <summary><see cref="ControlAltFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlAltFillTertiaryBrush => GetOrAddBrush("ControlAltFillTertiaryBrush", ControlAltFillTertiary);
        /// <summary><see cref="ControlAltFillQuarternary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlAltFillQuarternaryBrush => GetOrAddBrush("ControlAltFillQuarternaryBrush", ControlAltFillQuarternary);
        /// <summary><see cref="ControlAltFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlAltFillDisabledBrush => GetOrAddBrush("ControlAltFillDisabledBrush", ControlAltFillDisabled);
        /// <summary><see cref="ControlOnImageFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlOnImageFillDefaultBrush => GetOrAddBrush("ControlOnImageFillDefaultBrush", ControlOnImageFillDefault);
        /// <summary><see cref="ControlOnImageFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlOnImageFillSecondaryBrush => GetOrAddBrush("ControlOnImageFillSecondaryBrush", ControlOnImageFillSecondary);
        /// <summary><see cref="ControlOnImageFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlOnImageFillTertiaryBrush => GetOrAddBrush("ControlOnImageFillTertiaryBrush", ControlOnImageFillTertiary);
        /// <summary><see cref="ControlOnImageFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlOnImageFillDisabledBrush => GetOrAddBrush("ControlOnImageFillDisabledBrush", ControlOnImageFillDisabled);
        /// <summary><see cref="AccentFillDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentFillDisabledBrush => GetOrAddBrush("AccentFillDisabledBrush", AccentFillDisabled);
        /// <summary><see cref="ControlStrokeDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeDefaultBrush => GetOrAddBrush("ControlStrokeDefaultBrush", ControlStrokeDefault);
        /// <summary><see cref="ControlStrokeSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeSecondaryBrush => GetOrAddBrush("ControlStrokeSecondaryBrush", ControlStrokeSecondary);
        /// <summary><see cref="ControlStrokeTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeTertiaryBrush => GetOrAddBrush("ControlStrokeTertiaryBrush", ControlStrokeTertiary);
        /// <summary><see cref="ControlStrokeOnAccentDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeOnAccentDefaultBrush => GetOrAddBrush("ControlStrokeOnAccentDefaultBrush", ControlStrokeOnAccentDefault);
        /// <summary><see cref="ControlStrokeOnAccentSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeOnAccentSecondaryBrush => GetOrAddBrush("ControlStrokeOnAccentSecondaryBrush", ControlStrokeOnAccentSecondary);
        /// <summary><see cref="ControlStrokeOnAccentTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeOnAccentTertiaryBrush => GetOrAddBrush("ControlStrokeOnAccentTertiaryBrush", ControlStrokeOnAccentTertiary);
        /// <summary><see cref="ControlStrokeOnAccentDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeOnAccentDisabledBrush => GetOrAddBrush("ControlStrokeOnAccentDisabledBrush", ControlStrokeOnAccentDisabled);
        /// <summary><see cref="ControlStrokeForStrongFillWhenOnImage"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrokeForStrongFillWhenOnImageBrush => GetOrAddBrush("ControlStrokeForStrongFillWhenOnImageBrush", ControlStrokeForStrongFillWhenOnImage);
        /// <summary><see cref="CardStrokeDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush CardStrokeDefaultBrush => GetOrAddBrush("CardStrokeDefaultBrush", CardStrokeDefault);
        /// <summary><see cref="CardStrokeDefaultSolid"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush CardStrokeDefaultSolidBrush => GetOrAddBrush("CardStrokeDefaultSolidBrush", CardStrokeDefaultSolid);
        /// <summary><see cref="ControlStrongStrokeDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrongStrokeDefaultBrush => GetOrAddBrush("ControlStrongStrokeDefaultBrush", ControlStrongStrokeDefault);
        /// <summary><see cref="ControlStrongStrokeDisabled"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush ControlStrongStrokeDisabledBrush => GetOrAddBrush("ControlStrongStrokeDisabledBrush", ControlStrongStrokeDisabled);
        /// <summary><see cref="SurfaceStrokeDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SurfaceStrokeDefaultBrush => GetOrAddBrush("SurfaceStrokeDefaultBrush", SurfaceStrokeDefault);
        /// <summary><see cref="SurfaceStrokeFlyout"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SurfaceStrokeFlyoutBrush => GetOrAddBrush("SurfaceStrokeFlyoutBrush", SurfaceStrokeFlyout);
        /// <summary><see cref="SurfaceStrokeInverse"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SurfaceStrokeInverseBrush => GetOrAddBrush("SurfaceStrokeInverseBrush", SurfaceStrokeInverse);
        /// <summary><see cref="DividerStrokeDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush DividerStrokeDefaultBrush => GetOrAddBrush("DividerStrokeDefaultBrush", DividerStrokeDefault);
        /// <summary><see cref="FocusStrokeOuter"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush FocusStrokeOuterBrush => GetOrAddBrush("FocusStrokeOuterBrush", FocusStrokeOuter);
        /// <summary><see cref="FocusStrokeInner"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush FocusStrokeInnerBrush => GetOrAddBrush("FocusStrokeInnerBrush", FocusStrokeInner);
        /// <summary><see cref="CardBackgroundFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush CardBackgroundFillDefaultBrush => GetOrAddBrush("CardBackgroundFillDefaultBrush", CardBackgroundFillDefault);
        /// <summary><see cref="CardBackgroundFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush CardBackgroundFillSecondaryBrush => GetOrAddBrush("CardBackgroundFillSecondaryBrush", CardBackgroundFillSecondary);
        /// <summary><see cref="SmokeFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SmokeFillDefaultBrush => GetOrAddBrush("SmokeFillDefaultBrush", SmokeFillDefault);
        /// <summary><see cref="LayerFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerFillDefaultBrush => GetOrAddBrush("LayerFillDefaultBrush", LayerFillDefault);
        /// <summary><see cref="LayerFillAlt"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerFillAltBrush => GetOrAddBrush("LayerFillAltBrush", LayerFillAlt);
        /// <summary><see cref="LayerOnAcrylicFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerOnAcrylicFillDefaultBrush => GetOrAddBrush("LayerOnAcrylicFillDefaultBrush", LayerOnAcrylicFillDefault);
        /// <summary><see cref="LayerOnAccentAcrylicFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerOnAccentAcrylicFillDefaultBrush => GetOrAddBrush("LayerOnAccentAcrylicFillDefaultBrush", LayerOnAccentAcrylicFillDefault);
        /// <summary><see cref="AcrylicBackgroundFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AcrylicBackgroundFillDefaultBrush => GetOrAddBrush("AcrylicBackgroundFillDefaultBrush", AcrylicBackgroundFillDefault);
        /// <summary><see cref="LayerOnMicaBaseAltFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerOnMicaBaseAltFillDefaultBrush => GetOrAddBrush("LayerOnMicaBaseAltFillDefaultBrush", LayerOnMicaBaseAltFillDefault);
        /// <summary><see cref="LayerOnMicaBaseAltFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerOnMicaBaseAltFillSecondaryBrush => GetOrAddBrush("LayerOnMicaBaseAltFillSecondaryBrush", LayerOnMicaBaseAltFillSecondary);
        /// <summary><see cref="LayerOnMicaBaseAltFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerOnMicaBaseAltFillTertiaryBrush => GetOrAddBrush("LayerOnMicaBaseAltFillTertiaryBrush", LayerOnMicaBaseAltFillTertiary);
        /// <summary><see cref="LayerOnMicaBaseAltFillTransparent"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush LayerOnMicaBaseAltFillTransparentBrush => GetOrAddBrush("LayerOnMicaBaseAltFillTransparentBrush", LayerOnMicaBaseAltFillTransparent);
        /// <summary><see cref="SolidBackgroundFillBase"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SolidBackgroundFillBaseBrush => GetOrAddBrush("SolidBackgroundFillBaseBrush", SolidBackgroundFillBase);
        /// <summary><see cref="SolidBackgroundFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SolidBackgroundFillSecondaryBrush => GetOrAddBrush("SolidBackgroundFillSecondaryBrush", SolidBackgroundFillSecondary);
        /// <summary><see cref="SolidBackgroundFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SolidBackgroundFillTertiaryBrush => GetOrAddBrush("SolidBackgroundFillTertiaryBrush", SolidBackgroundFillTertiary);
        /// <summary><see cref="SolidBackgroundFillQuarternary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SolidBackgroundFillQuarternaryBrush => GetOrAddBrush("SolidBackgroundFillQuarternaryBrush", SolidBackgroundFillQuarternary);
        /// <summary><see cref="SolidBackgroundFillBaseAlt"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SolidBackgroundFillBaseAltBrush => GetOrAddBrush("SolidBackgroundFillBaseAltBrush", SolidBackgroundFillBaseAlt);
        /// <summary><see cref="SystemFillAttention"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillAttentionBrush => GetOrAddBrush("SystemFillAttentionBrush", SystemFillAttention);
        /// <summary><see cref="SystemFillInformational"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillInformationalBrush => GetOrAddBrush("SystemFillInformationalBrush", SystemFillInformational);
        /// <summary><see cref="SystemFillSuccess"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillSuccessBrush => GetOrAddBrush("SystemFillSuccessBrush", SystemFillSuccess);
        /// <summary><see cref="SystemFillCaution"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillCautionBrush => GetOrAddBrush("SystemFillCautionBrush", SystemFillCaution);
        /// <summary><see cref="SystemFillCritical"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillCriticalBrush => GetOrAddBrush("SystemFillCriticalBrush", SystemFillCritical);
        /// <summary><see cref="SystemFillNeutral"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillNeutralBrush => GetOrAddBrush("SystemFillNeutralBrush", SystemFillNeutral);
        /// <summary><see cref="SystemFillSolidNeutral"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillSolidNeutralBrush => GetOrAddBrush("SystemFillSolidNeutralBrush", SystemFillSolidNeutral);
        /// <summary><see cref="SystemFillAttentionBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillAttentionBackgroundBrush => GetOrAddBrush("SystemFillAttentionBackgroundBrush", SystemFillAttentionBackground);
        /// <summary><see cref="SystemFillSuccessBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillSuccessBackgroundBrush => GetOrAddBrush("SystemFillSuccessBackgroundBrush", SystemFillSuccessBackground);
        /// <summary><see cref="SystemFillCautionBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillCautionBackgroundBrush => GetOrAddBrush("SystemFillCautionBackgroundBrush", SystemFillCautionBackground);
        /// <summary><see cref="SystemFillCriticalBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillCriticalBackgroundBrush => GetOrAddBrush("SystemFillCriticalBackgroundBrush", SystemFillCriticalBackground);
        /// <summary><see cref="SystemFillNeutralBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillNeutralBackgroundBrush => GetOrAddBrush("SystemFillNeutralBackgroundBrush", SystemFillNeutralBackground);
        /// <summary><see cref="SystemFillSolidAttentionBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillSolidAttentionBackgroundBrush => GetOrAddBrush("SystemFillSolidAttentionBackgroundBrush", SystemFillSolidAttentionBackground);
        /// <summary><see cref="SystemFillSolidNeutralBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemFillSolidNeutralBackgroundBrush => GetOrAddBrush("SystemFillSolidNeutralBackgroundBrush", SystemFillSolidNeutralBackground);
        /// <summary><see cref="SystemAccentColor"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemAccentColorBrush => GetOrAddBrush("SystemAccentColorBrush", SystemAccentColor);
        /// <summary><see cref="SystemAccentColorPrimary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemAccentColorPrimaryBrush => GetOrAddBrush("SystemAccentColorPrimaryBrush", SystemAccentColorPrimary);
        /// <summary><see cref="SystemAccentColorSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemAccentColorSecondaryBrush => GetOrAddBrush("SystemAccentColorSecondaryBrush", SystemAccentColorSecondary);
        /// <summary><see cref="SystemAccentColorTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush SystemAccentColorTertiaryBrush => GetOrAddBrush("SystemAccentColorTertiaryBrush", SystemAccentColorTertiary);
        /// <summary><see cref="AccentFillDefault"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentFillDefaultBrush => GetOrAddBrush("AccentFillDefaultBrush", AccentFillDefault);
        /// <summary><see cref="AccentFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentFillSecondaryBrush => GetOrAddBrush("AccentFillSecondaryBrush", AccentFillSecondary);
        /// <summary><see cref="AccentFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentFillTertiaryBrush => GetOrAddBrush("AccentFillTertiaryBrush", AccentFillTertiary);
        /// <summary><see cref="AccentTextFillPrimary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentTextFillPrimaryBrush => GetOrAddBrush("AccentTextFillPrimaryBrush", AccentTextFillPrimary);
        /// <summary><see cref="AccentTextFillSecondary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentTextFillSecondaryBrush => GetOrAddBrush("AccentTextFillSecondaryBrush", AccentTextFillSecondary);
        /// <summary><see cref="AccentTextFillTertiary"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentTextFillTertiaryBrush => GetOrAddBrush("AccentTextFillTertiaryBrush", AccentTextFillTertiary);
        /// <summary><see cref="AccentFillSelectedTextBackground"/> 的冻结画刷形式，供 XAML 与代码直接赋值使用。</summary>
        public Brush AccentFillSelectedTextBackgroundBrush => GetOrAddBrush("AccentFillSelectedTextBackgroundBrush", AccentFillSelectedTextBackground);

        /// <summary>
        /// 按资源键缓存并冻结画刷。调色板实例每次 Apply 时重建，因此缓存无需失效逻辑。
        /// </summary>
        private Brush GetOrAddBrush(string key, Color color)
        {
            Brush brush;
            if (!_brushCache.TryGetValue(key, out brush))
            {
                var paint = new SolidColorBrush(color);
                paint.Freeze();
                brush = paint;
                _brushCache[key] = brush;
            }

            return brush;
        }

        internal static Color C(string hex)
        {
            // #AARRGGBB，或 #RRGGBB 表示完全不透明
            string s = hex.TrimStart('#');
            if (s.Length == 6)
            {
                s = "FF" + s;
            }

            uint v = uint.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return Color.FromArgb((byte)((v >> 24) & 0xFF), (byte)((v >> 16) & 0xFF), (byte)((v >> 8) & 0xFF), (byte)(v & 0xFF));
        }

        public static FluentPalette CreateLight()
        {
            return new FluentPalette
            {
                Theme = ApplicationTheme.Light,
                ApplicationBackground = C("#FFFAFAFA"),
                KeyboardFocusBorder = C("#BE000000"),
                TextFillPrimary = C("#E4000000"),
                TextFillSecondary = C("#9E000000"),
                TextFillTertiary = C("#72000000"),
                TextFillDisabled = C("#5C000000"),
                TextPlaceholder = C("#9E000000"),
                TextFillInverse = C("#FFFFFF"),
                AccentTextFillDisabled = C("#5C000000"),
                TextOnAccentSelectedText = C("#FFFFFF"),
                TextOnAccentPrimary = C("#FFFFFF"),
                TextOnAccentSecondary = C("#B3FFFFFF"),
                TextOnAccentDisabled = C("#A3FFFFFF"),
                ControlFillDefault = C("#B3FFFFFF"),
                ControlFillSecondary = C("#80F9F9F9"),
                ControlFillTertiary = C("#4DF9F9F9"),
                ControlFillDisabled = C("#4DF9F9F9"),
                ControlFillTransparent = C("#00FFFFFF"),
                ControlFillInputActive = C("#FFFFFF"),
                ControlStrongFillDefault = C("#72000000"),
                ControlStrongFillDisabled = C("#51000000"),
                ControlSolidFillDefault = C("#FFFFFF"),
                SubtleFillTransparent = C("#00FFFFFF"),
                SubtleFillSecondary = C("#09000000"),
                SubtleFillTertiary = C("#06000000"),
                SubtleFillDisabled = C("#00FFFFFF"),
                ControlAltFillTransparent = C("#00FFFFFF"),
                ControlAltFillSecondary = C("#06000000"),
                ControlAltFillTertiary = C("#0F000000"),
                ControlAltFillQuarternary = C("#18000000"),
                ControlAltFillDisabled = C("#00FFFFFF"),
                ControlOnImageFillDefault = C("#C9FFFFFF"),
                ControlOnImageFillSecondary = C("#F3F3F3"),
                ControlOnImageFillTertiary = C("#EBEBEB"),
                ControlOnImageFillDisabled = C("#00FFFFFF"),
                AccentFillDisabled = C("#37000000"),
                ControlStrokeDefault = C("#0F000000"),
                ControlStrokeSecondary = C("#29000000"),
                ControlStrokeTertiary = C("#9E000000"),
                ControlStrokeOnAccentDefault = C("#14FFFFFF"),
                ControlStrokeOnAccentSecondary = C("#66000000"),
                ControlStrokeOnAccentTertiary = C("#37000000"),
                ControlStrokeOnAccentDisabled = C("#0F000000"),
                ControlStrokeForStrongFillWhenOnImage = C("#59FFFFFF"),
                CardStrokeDefault = C("#0F000000"),
                CardStrokeDefaultSolid = C("#EBEBEB"),
                ControlStrongStrokeDefault = C("#72000000"),
                ControlStrongStrokeDisabled = C("#37000000"),
                SurfaceStrokeDefault = C("#66757575"),
                SurfaceStrokeFlyout = C("#0F000000"),
                SurfaceStrokeInverse = C("#15FFFFFF"),
                DividerStrokeDefault = C("#0F000000"),
                FocusStrokeOuter = C("#E4000000"),
                FocusStrokeInner = C("#B3FFFFFF"),
                CardBackgroundFillDefault = C("#B3FFFFFF"),
                CardBackgroundFillSecondary = C("#80F6F6F6"),
                SmokeFillDefault = C("#4D000000"),
                LayerFillDefault = C("#80FFFFFF"),
                LayerFillAlt = C("#FFFFFF"),
                LayerOnAcrylicFillDefault = C("#40FFFFFF"),
                LayerOnAccentAcrylicFillDefault = C("#40FFFFFF"),
                AcrylicBackgroundFillDefault = C("#F9F9F9"),
                LayerOnMicaBaseAltFillDefault = C("#B3FFFFFF"),
                LayerOnMicaBaseAltFillSecondary = C("#0A000000"),
                LayerOnMicaBaseAltFillTertiary = C("#F9F9F9"),
                LayerOnMicaBaseAltFillTransparent = C("#00000000"),
                SolidBackgroundFillBase = C("#F3F3F3"),
                SolidBackgroundFillSecondary = C("#EEEEEE"),
                SolidBackgroundFillTertiary = C("#F9F9F9"),
                SolidBackgroundFillQuarternary = C("#FFFFFF"),
                SolidBackgroundFillBaseAlt = C("#DADADA"),
                SystemFillAttention = C("#0078D4"),
                SystemFillInformational = C("#8A8A8A"),
                SystemFillSuccess = C("#0F7B0F"),
                SystemFillCaution = C("#9D5D00"),
                SystemFillCritical = C("#C42B1C"),
                SystemFillNeutral = C("#72000000"),
                SystemFillSolidNeutral = C("#8A8A8A"),
                SystemFillAttentionBackground = C("#80F6F6F6"),
                SystemFillSuccessBackground = C("#DFF6DD"),
                SystemFillCautionBackground = C("#FFF4CE"),
                SystemFillCriticalBackground = C("#FDE7E9"),
                SystemFillNeutralBackground = C("#06000000"),
                SystemFillSolidAttentionBackground = C("#F7F7F7"),
                SystemFillSolidNeutralBackground = C("#F3F3F3"),
            };
        }

        public static FluentPalette CreateDark()
        {
            return new FluentPalette
            {
                Theme = ApplicationTheme.Dark,
                ApplicationBackground = C("#FF202020"),
                KeyboardFocusBorder = C("#87FFFFFF"),
                TextFillPrimary = C("#FFFFFF"),
                TextFillSecondary = C("#C5FFFFFF"),
                TextFillTertiary = C("#87FFFFFF"),
                TextFillDisabled = C("#5DFFFFFF"),
                TextPlaceholder = C("#87FFFFFF"),
                TextFillInverse = C("#E4000000"),
                AccentTextFillDisabled = C("#5DFFFFFF"),
                TextOnAccentSelectedText = C("#FFFFFF"),
                TextOnAccentPrimary = C("#000000"),
                TextOnAccentSecondary = C("#80000000"),
                TextOnAccentDisabled = C("#77000000"),
                ControlFillDefault = C("#0FFFFFFF"),
                ControlFillSecondary = C("#15FFFFFF"),
                ControlFillTertiary = C("#08FFFFFF"),
                ControlFillDisabled = C("#0BFFFFFF"),
                ControlFillTransparent = C("#00FFFFFF"),
                ControlFillInputActive = C("#B31E1E1E"),
                ControlStrongFillDefault = C("#8BFFFFFF"),
                ControlStrongFillDisabled = C("#3FFFFFFF"),
                ControlSolidFillDefault = C("#454545"),
                SubtleFillTransparent = C("#00FFFFFF"),
                SubtleFillSecondary = C("#0FFFFFFF"),
                SubtleFillTertiary = C("#0AFFFFFF"),
                SubtleFillDisabled = C("#00FFFFFF"),
                ControlAltFillTransparent = C("#00FFFFFF"),
                ControlAltFillSecondary = C("#19000000"),
                ControlAltFillTertiary = C("#0BFFFFFF"),
                ControlAltFillQuarternary = C("#12FFFFFF"),
                ControlAltFillDisabled = C("#00FFFFFF"),
                ControlOnImageFillDefault = C("#B31C1C1C"),
                ControlOnImageFillSecondary = C("#1A1A1A"),
                ControlOnImageFillTertiary = C("#131313"),
                ControlOnImageFillDisabled = C("#1E1E1E"),
                AccentFillDisabled = C("#28FFFFFF"),
                ControlStrokeDefault = C("#12FFFFFF"),
                ControlStrokeSecondary = C("#18FFFFFF"),
                ControlStrokeTertiary = C("#C5FFFFFF"),
                ControlStrokeOnAccentDefault = C("#14FFFFFF"),
                ControlStrokeOnAccentSecondary = C("#23000000"),
                ControlStrokeOnAccentTertiary = C("#37000000"),
                ControlStrokeOnAccentDisabled = C("#33000000"),
                ControlStrokeForStrongFillWhenOnImage = C("#6B000000"),
                CardStrokeDefault = C("#19000000"),
                CardStrokeDefaultSolid = C("#1C1C1C"),
                ControlStrongStrokeDefault = C("#8BFFFFFF"),
                ControlStrongStrokeDisabled = C("#28FFFFFF"),
                SurfaceStrokeDefault = C("#66757575"),
                SurfaceStrokeFlyout = C("#33000000"),
                SurfaceStrokeInverse = C("#0F000000"),
                DividerStrokeDefault = C("#15FFFFFF"),
                FocusStrokeOuter = C("#FFFFFF"),
                FocusStrokeInner = C("#B3000000"),
                CardBackgroundFillDefault = C("#0DFFFFFF"),
                CardBackgroundFillSecondary = C("#08FFFFFF"),
                SmokeFillDefault = C("#4D000000"),
                LayerFillDefault = C("#4C3A3A3A"),
                LayerFillAlt = C("#0DFFFFFF"),
                LayerOnAcrylicFillDefault = C("#09FFFFFF"),
                LayerOnAccentAcrylicFillDefault = C("#09FFFFFF"),
                AcrylicBackgroundFillDefault = C("#2C2C2C"),
                LayerOnMicaBaseAltFillDefault = C("#733A3A3A"),
                LayerOnMicaBaseAltFillSecondary = C("#0FFFFFFF"),
                LayerOnMicaBaseAltFillTertiary = C("#2C2C2C"),
                LayerOnMicaBaseAltFillTransparent = C("#00FFFFFF"),
                SolidBackgroundFillBase = C("#202020"),
                SolidBackgroundFillSecondary = C("#1C1C1C"),
                SolidBackgroundFillTertiary = C("#282828"),
                SolidBackgroundFillQuarternary = C("#2C2C2C"),
                SolidBackgroundFillBaseAlt = C("#0A0A0A"),
                SystemFillAttention = C("#4CC2FF"),
                SystemFillInformational = C("#9D9D9D"),
                SystemFillSuccess = C("#6CCB5F"),
                SystemFillCaution = C("#FCE100"),
                SystemFillCritical = C("#FF99A4"),
                SystemFillNeutral = C("#8BFFFFFF"),
                SystemFillSolidNeutral = C("#9D9D9D"),
                SystemFillAttentionBackground = C("#08FFFFFF"),
                SystemFillSuccessBackground = C("#393D1B"),
                SystemFillCautionBackground = C("#433519"),
                SystemFillCriticalBackground = C("#442726"),
                SystemFillNeutralBackground = C("#08FFFFFF"),
                SystemFillSolidAttentionBackground = C("#2E2E2E"),
                SystemFillSolidNeutralBackground = C("#2E2E2E"),
            };
        }

    }
}
