// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Reflection;
using MS.Internal.KnownBoxes;
using System.ComponentModel;

namespace System.Windows;
#endif

internal enum SystemResourceKeyID
{
    // ---- Colors and Brushes section ----
    InternalSystemColorsStart = 0,

    ActiveBorderBrush,
    ActiveCaptionBrush,
    ActiveCaptionTextBrush,
    AppWorkspaceBrush,
    ControlBrush,
    ControlDarkBrush,
    ControlDarkDarkBrush,
    ControlLightBrush,
    ControlLightLightBrush,
    ControlTextBrush,
    DesktopBrush,
    GradientActiveCaptionBrush,
    GradientInactiveCaptionBrush,
    GrayTextBrush,
    HighlightBrush,
    HighlightTextBrush,
    HotTrackBrush,
    InactiveBorderBrush,
    InactiveCaptionBrush,
    InactiveCaptionTextBrush,
    InfoBrush,
    InfoTextBrush,
    MenuBrush,
    MenuBarBrush,
    MenuHighlightBrush,
    MenuTextBrush,
    ScrollBarBrush,
    WindowBrush,
    WindowFrameBrush,
    WindowTextBrush,
    ActiveBorderColor,
    ActiveCaptionColor,
    ActiveCaptionTextColor,
    AppWorkspaceColor,
    ControlColor,
    ControlDarkColor,
    ControlDarkDarkColor,
    ControlLightColor,
    ControlLightLightColor,
    ControlTextColor,
    DesktopColor,
    GradientActiveCaptionColor,
    GradientInactiveCaptionColor,
    GrayTextColor,
    HighlightColor,
    HighlightTextColor,
    HotTrackColor,
    InactiveBorderColor,
    InactiveCaptionColor,
    InactiveCaptionTextColor,
    InfoColor,
    InfoTextColor,
    MenuColor,
    MenuBarColor,
    MenuHighlightColor,
    MenuTextColor,
    ScrollBarColor,
    WindowColor,
    WindowFrameColor,
    WindowTextColor,

    InternalSystemColorsEnd,

    // ---- Fonts section ----
    InternalSystemFontsStart,

    CaptionFontSize,
    CaptionFontFamily,
    CaptionFontStyle,
    CaptionFontWeight,
    CaptionFontTextDecorations,
    SmallCaptionFontSize,
    SmallCaptionFontFamily,
    SmallCaptionFontStyle,
    SmallCaptionFontWeight,
    SmallCaptionFontTextDecorations,
    MenuFontSize,
    MenuFontFamily,
    MenuFontStyle,
    MenuFontWeight,
    MenuFontTextDecorations,
    StatusFontSize,
    StatusFontFamily,
    StatusFontStyle,
    StatusFontWeight,
    StatusFontTextDecorations,
    MessageFontSize,
    MessageFontFamily,
    MessageFontStyle,
    MessageFontWeight,
    MessageFontTextDecorations,
    IconFontSize,
    IconFontFamily,
    IconFontStyle,
    IconFontWeight,
    IconFontTextDecorations,

    InternalSystemFontsEnd,

    // ---- SystemParameters section ---
    InternalSystemParametersStart,

    ThinHorizontalBorderHeight,
    ThinVerticalBorderWidth,
    CursorWidth,
    CursorHeight,
    ThickHorizontalBorderHeight,
    ThickVerticalBorderWidth,
    FixedFrameHorizontalBorderHeight,
    FixedFrameVerticalBorderWidth,
    FocusHorizontalBorderHeight,
    FocusVerticalBorderWidth,
    FullPrimaryScreenWidth,
    FullPrimaryScreenHeight,
    HorizontalScrollBarButtonWidth,
    HorizontalScrollBarHeight,
    HorizontalScrollBarThumbWidth,
    IconWidth,
    IconHeight,
    IconGridWidth,
    IconGridHeight,
    MaximizedPrimaryScreenWidth,
    MaximizedPrimaryScreenHeight,
    MaximumWindowTrackWidth,
    MaximumWindowTrackHeight,
    MenuCheckmarkWidth,
    MenuCheckmarkHeight,
    MenuButtonWidth,
    MenuButtonHeight,
    MinimumWindowWidth,
    MinimumWindowHeight,
    MinimizedWindowWidth,
    MinimizedWindowHeight,
    MinimizedGridWidth,
    MinimizedGridHeight,
    MinimumWindowTrackWidth,
    MinimumWindowTrackHeight,
    PrimaryScreenWidth,
    PrimaryScreenHeight,
    WindowCaptionButtonWidth,
    WindowCaptionButtonHeight,
    ResizeFrameHorizontalBorderHeight,
    ResizeFrameVerticalBorderWidth,
    SmallIconWidth,
    SmallIconHeight,
    SmallWindowCaptionButtonWidth,
    SmallWindowCaptionButtonHeight,
    VirtualScreenWidth,
    VirtualScreenHeight,
    VerticalScrollBarWidth,
    VerticalScrollBarButtonHeight,
    WindowCaptionHeight,
    KanjiWindowHeight,
    MenuBarHeight,
    SmallCaptionHeight,
    VerticalScrollBarThumbHeight,
    IsImmEnabled,
    IsMediaCenter,
    IsMenuDropRightAligned,
    IsMiddleEastEnabled,
    IsMousePresent,
    IsMouseWheelPresent,
    IsPenWindows,
    IsRemotelyControlled,
    IsRemoteSession,
    ShowSounds,
    IsSlowMachine,
    SwapButtons,
    IsTabletPC,
    VirtualScreenLeft,
    VirtualScreenTop,
    FocusBorderWidth,
    FocusBorderHeight,
    HighContrast,
    DropShadow,
    FlatMenu,
    WorkArea,
    IconHorizontalSpacing,
    IconVerticalSpacing,
    IconTitleWrap,
    KeyboardCues,
    KeyboardDelay,
    KeyboardPreference,
    KeyboardSpeed,
    SnapToDefaultButton,
    WheelScrollLines,
    MouseHoverTime,
    MouseHoverHeight,
    MouseHoverWidth,
    MenuDropAlignment,
    MenuFade,
    MenuShowDelay,
    ComboBoxAnimation,
    ClientAreaAnimation,
    CursorShadow,
    GradientCaptions,
    HotTracking,
    ListBoxSmoothScrolling,
    MenuAnimation,
    SelectionFade,
    StylusHotTracking,
    ToolTipAnimation,
    ToolTipFade,
    UIEffects,
    MinimizeAnimation,
    Border,
    CaretWidth,
    ForegroundFlashCount,
    DragFullWindows,
    BorderWidth,
    ScrollWidth,
    ScrollHeight,
    CaptionWidth,
    CaptionHeight,
    SmallCaptionWidth,
    MenuWidth,
    MenuHeight,
    ComboBoxPopupAnimation,
    MenuPopupAnimation,
    ToolTipPopupAnimation,
    PowerLineStatus,

    // ---- SystemThemeStyle section ---
    InternalSystemThemeStylesStart,

    FocusVisualStyle,
    NavigationChromeDownLevelStyle,
    NavigationChromeStyle,

    InternalSystemParametersEnd,

    MenuItemSeparatorStyle,

    GridViewScrollViewerStyle,
    GridViewStyle,
    GridViewItemContainerStyle,

    StatusBarSeparatorStyle,

    ToolBarButtonStyle,
    ToolBarToggleButtonStyle,
    ToolBarSeparatorStyle,
    ToolBarCheckBoxStyle,
    ToolBarRadioButtonStyle,
    ToolBarComboBoxStyle,
    ToolBarTextBoxStyle,
    ToolBarMenuStyle,

    InternalSystemThemeStylesEnd,

    InternalSystemColorsExtendedStart,

    InactiveSelectionHighlightBrush,
    InactiveSelectionHighlightTextBrush,

    AccentColor,
    AccentColorLight1,
    AccentColorLight2,
    AccentColorLight3,
    AccentColorDark1,
    AccentColorDark2,
    AccentColorDark3,
    AccentColorBrush,
    AccentColorLight1Brush,
    AccentColorLight2Brush,
    AccentColorLight3Brush,
    AccentColorDark1Brush,
    AccentColorDark2Brush,
    AccentColorDark3Brush,

    InternalSystemColorsExtendedEnd
}

#if !PBTCOMPILER
[TypeConverter(typeof(SystemKeyConverter))]
internal class SystemResourceKey : ResourceKey
#else
internal static class SystemResourceKey
#endif
{
    //
    // This is the enum range representing the original SystemResource[Key]s.
    //
    private const short SystemResourceKeyIDStart = (short)SystemResourceKeyID.InternalSystemColorsStart;
    private const short SystemResourceKeyIDEnd = (short)SystemResourceKeyID.InternalSystemThemeStylesEnd;

    //
    // This is the enum range representing the extended SystemResource[Key]s.
    //
    private const short SystemResourceKeyIDExtendedStart = (short)SystemResourceKeyID.InternalSystemColorsExtendedStart;
    private const short SystemResourceKeyIDExtendedEnd = (short)SystemResourceKeyID.InternalSystemColorsExtendedEnd;

    //
    // This is the BAML id range representing the original SystemResourceKeys.
    //
    private const short SystemResourceKeyBAMLIDStart = SystemResourceKeyIDStart;
    private const short SystemResourceKeyBAMLIDEnd = SystemResourceKeyIDEnd;

    //
    // This is the BAML id range representing the original SystemResources.
    //
    private const short SystemResourceBAMLIDStart = SystemResourceKeyBAMLIDEnd;

    private const short SystemResourceBAMLIDEnd =
        SystemResourceBAMLIDStart + (SystemResourceKeyBAMLIDEnd - SystemResourceKeyBAMLIDStart);

    //
    // This is the BAML id range representing the extended SystemResourceKeys.
    //
    private const short SystemResourceKeyBAMLIDExtendedStart = SystemResourceBAMLIDEnd;

    private const short SystemResourceKeyBAMLIDExtendedEnd = SystemResourceKeyBAMLIDExtendedStart +
                                                             (SystemResourceKeyIDExtendedEnd -
                                                              SystemResourceKeyIDExtendedStart);

    //
    // This is the BAML id range representing the extended SystemResources.
    //
    private const short SystemResourceBAMLIDExtendedStart = SystemResourceKeyBAMLIDExtendedEnd;

    private const short SystemResourceBAMLIDExtendedEnd = SystemResourceBAMLIDExtendedStart +
                                                          (SystemResourceKeyBAMLIDExtendedEnd -
                                                           SystemResourceKeyBAMLIDExtendedStart);

#if !PBTCOMPILER
    internal static short GetSystemResourceKeyIdFromBamlId(short bamlId, out bool isKey)
    {
        isKey = true;

        if (bamlId is > SystemResourceBAMLIDStart and < SystemResourceBAMLIDEnd)
        {
            // Not extended and not a key
            bamlId -= SystemResourceBAMLIDStart;
            isKey = false;
        }
        else if (bamlId is > SystemResourceKeyBAMLIDExtendedStart and < SystemResourceKeyBAMLIDExtendedEnd)
        {
            // Extended Key
            bamlId -= SystemResourceKeyBAMLIDExtendedStart - SystemResourceKeyIDExtendedStart;
        }
        else if (bamlId is > SystemResourceBAMLIDExtendedStart and < SystemResourceBAMLIDExtendedEnd)
        {
            // Extended but not a key
            bamlId -= SystemResourceBAMLIDExtendedStart - SystemResourceKeyIDExtendedStart;
            isKey = false;
        }

        return bamlId;
    }
#endif

    internal static short GetBamlIdBasedOnSystemResourceKeyId(Type targetType, string memberName)
    {
        short memberId = 0;
        string srkField = null;
        var isKey = false;
        var found = true;

        if (memberName.EndsWith("Key", false, TypeConverterHelper.InvariantEnglishUS))
        {
            srkField = memberName[..^3];

            if (KnownTypes.Types[(int)KnownElements.MenuItem] == targetType ||
                KnownTypes.Types[(int)KnownElements.ToolBar] == targetType ||
                KnownTypes.Types[(int)KnownElements.StatusBar] == targetType)
                srkField = targetType.Name + srkField;

            isKey = true;
        }
        else
        {
            srkField = memberName;
        }
#if PBTCOMPILER
        found &= targetType.Assembly == XamlTypeMapper.AssemblyPF &&
            targetType.FullName == "System.Windows.SystemParameters";

#endif

        if (found &&
            Enum.TryParse(srkField, out SystemResourceKeyID srkId))
        {
            var isExtended = (short)srkId is > SystemResourceKeyIDExtendedStart and
                < SystemResourceKeyIDExtendedEnd;

            if (isExtended)
            {
                if (isKey)
                    // if keyId is more than the range it is the actual resource, else it is the key.
                    memberId = (short)-((short)srkId - SystemResourceKeyIDExtendedStart +
                                        SystemResourceKeyBAMLIDExtendedStart);
                else
                    memberId = (short)-((short)srkId - SystemResourceKeyIDExtendedStart +
                                        SystemResourceBAMLIDExtendedStart);
            }
            else
            {
                if (isKey)
                    // if keyId is more than the range it is the actual resource, else it is the key.
                    memberId = (short)-(short)srkId;
                else
                    memberId = (short)-((short)srkId + SystemResourceBAMLIDStart);
            }
        }

        return memberId;
    }

#if !PBTCOMPILER
    internal object Resource
    {
        get
        {
            // FxCop: FxCop may complain that this method is too long.
            //        A hashtable would be overkill, which is the reason for using a switch.

            return InternalKey switch
            {
                SystemResourceKeyID.ActiveBorderBrush => SystemColors.ActiveBorderBrush,
                SystemResourceKeyID.ActiveCaptionBrush => SystemColors.ActiveCaptionBrush,
                SystemResourceKeyID.ActiveCaptionTextBrush => SystemColors.ActiveCaptionTextBrush,
                SystemResourceKeyID.AppWorkspaceBrush => SystemColors.AppWorkspaceBrush,
                SystemResourceKeyID.ControlBrush => SystemColors.ControlBrush,
                SystemResourceKeyID.ControlDarkBrush => SystemColors.ControlDarkBrush,
                SystemResourceKeyID.ControlDarkDarkBrush => SystemColors.ControlDarkDarkBrush,
                SystemResourceKeyID.ControlLightBrush => SystemColors.ControlLightBrush,
                SystemResourceKeyID.ControlLightLightBrush => SystemColors.ControlLightLightBrush,
                SystemResourceKeyID.ControlTextBrush => SystemColors.ControlTextBrush,
                SystemResourceKeyID.DesktopBrush => SystemColors.DesktopBrush,
                SystemResourceKeyID.GradientActiveCaptionBrush => SystemColors.GradientActiveCaptionBrush,
                SystemResourceKeyID.GradientInactiveCaptionBrush => SystemColors.GradientInactiveCaptionBrush,
                SystemResourceKeyID.GrayTextBrush => SystemColors.GrayTextBrush,
                SystemResourceKeyID.HighlightBrush => SystemColors.HighlightBrush,
                SystemResourceKeyID.HighlightTextBrush => SystemColors.HighlightTextBrush,
                SystemResourceKeyID.HotTrackBrush => SystemColors.HotTrackBrush,
                SystemResourceKeyID.InactiveBorderBrush => SystemColors.InactiveBorderBrush,
                SystemResourceKeyID.InactiveCaptionBrush => SystemColors.InactiveCaptionBrush,
                SystemResourceKeyID.InactiveCaptionTextBrush => SystemColors.InactiveCaptionTextBrush,
                SystemResourceKeyID.InfoBrush => SystemColors.InfoBrush,
                SystemResourceKeyID.InfoTextBrush => SystemColors.InfoTextBrush,
                SystemResourceKeyID.MenuBrush => SystemColors.MenuBrush,
                SystemResourceKeyID.MenuBarBrush => SystemColors.MenuBarBrush,
                SystemResourceKeyID.MenuHighlightBrush => SystemColors.MenuHighlightBrush,
                SystemResourceKeyID.MenuTextBrush => SystemColors.MenuTextBrush,
                SystemResourceKeyID.ScrollBarBrush => SystemColors.ScrollBarBrush,
                SystemResourceKeyID.WindowBrush => SystemColors.WindowBrush,
                SystemResourceKeyID.WindowFrameBrush => SystemColors.WindowFrameBrush,
                SystemResourceKeyID.WindowTextBrush => SystemColors.WindowTextBrush,
                SystemResourceKeyID.InactiveSelectionHighlightBrush => SystemColors.InactiveSelectionHighlightBrush,
                SystemResourceKeyID.InactiveSelectionHighlightTextBrush => SystemColors
                    .InactiveSelectionHighlightTextBrush,
                SystemResourceKeyID.AccentColorBrush => SystemColors.AccentColorBrush,
                SystemResourceKeyID.AccentColorLight1Brush => SystemColors.AccentColorLight1Brush,
                SystemResourceKeyID.AccentColorLight2Brush => SystemColors.AccentColorLight2Brush,
                SystemResourceKeyID.AccentColorLight3Brush => SystemColors.AccentColorLight3Brush,
                SystemResourceKeyID.AccentColorDark1Brush => SystemColors.AccentColorDark1Brush,
                SystemResourceKeyID.AccentColorDark2Brush => SystemColors.AccentColorDark2Brush,
                SystemResourceKeyID.AccentColorDark3Brush => SystemColors.AccentColorDark3Brush,
                SystemResourceKeyID.ActiveBorderColor => SystemColors.ActiveBorderColor,
                SystemResourceKeyID.ActiveCaptionColor => SystemColors.ActiveCaptionColor,
                SystemResourceKeyID.ActiveCaptionTextColor => SystemColors.ActiveCaptionTextColor,
                SystemResourceKeyID.AppWorkspaceColor => SystemColors.AppWorkspaceColor,
                SystemResourceKeyID.ControlColor => SystemColors.ControlColor,
                SystemResourceKeyID.ControlDarkColor => SystemColors.ControlDarkColor,
                SystemResourceKeyID.ControlDarkDarkColor => SystemColors.ControlDarkDarkColor,
                SystemResourceKeyID.ControlLightColor => SystemColors.ControlLightColor,
                SystemResourceKeyID.ControlLightLightColor => SystemColors.ControlLightLightColor,
                SystemResourceKeyID.ControlTextColor => SystemColors.ControlTextColor,
                SystemResourceKeyID.DesktopColor => SystemColors.DesktopColor,
                SystemResourceKeyID.GradientActiveCaptionColor => SystemColors.GradientActiveCaptionColor,
                SystemResourceKeyID.GradientInactiveCaptionColor => SystemColors.GradientInactiveCaptionColor,
                SystemResourceKeyID.GrayTextColor => SystemColors.GrayTextColor,
                SystemResourceKeyID.HighlightColor => SystemColors.HighlightColor,
                SystemResourceKeyID.HighlightTextColor => SystemColors.HighlightTextColor,
                SystemResourceKeyID.HotTrackColor => SystemColors.HotTrackColor,
                SystemResourceKeyID.InactiveBorderColor => SystemColors.InactiveBorderColor,
                SystemResourceKeyID.InactiveCaptionColor => SystemColors.InactiveCaptionColor,
                SystemResourceKeyID.InactiveCaptionTextColor => SystemColors.InactiveCaptionTextColor,
                SystemResourceKeyID.InfoColor => SystemColors.InfoColor,
                SystemResourceKeyID.InfoTextColor => SystemColors.InfoTextColor,
                SystemResourceKeyID.MenuColor => SystemColors.MenuColor,
                SystemResourceKeyID.MenuBarColor => SystemColors.MenuBarColor,
                SystemResourceKeyID.MenuHighlightColor => SystemColors.MenuHighlightColor,
                SystemResourceKeyID.MenuTextColor => SystemColors.MenuTextColor,
                SystemResourceKeyID.ScrollBarColor => SystemColors.ScrollBarColor,
                SystemResourceKeyID.WindowColor => SystemColors.WindowColor,
                SystemResourceKeyID.WindowFrameColor => SystemColors.WindowFrameColor,
                SystemResourceKeyID.WindowTextColor => SystemColors.WindowTextColor,
                SystemResourceKeyID.AccentColor => SystemColors.AccentColor,
                SystemResourceKeyID.AccentColorLight1 => SystemColors.AccentColorLight1,
                SystemResourceKeyID.AccentColorLight2 => SystemColors.AccentColorLight2,
                SystemResourceKeyID.AccentColorLight3 => SystemColors.AccentColorLight3,
                SystemResourceKeyID.AccentColorDark1 => SystemColors.AccentColorDark1,
                SystemResourceKeyID.AccentColorDark2 => SystemColors.AccentColorDark2,
                SystemResourceKeyID.AccentColorDark3 => SystemColors.AccentColorDark3,
                SystemResourceKeyID.ThinHorizontalBorderHeight => SystemParameters.ThinHorizontalBorderHeight,
                SystemResourceKeyID.ThinVerticalBorderWidth => SystemParameters.ThinVerticalBorderWidth,
                SystemResourceKeyID.CursorWidth => SystemParameters.CursorWidth,
                SystemResourceKeyID.CursorHeight => SystemParameters.CursorHeight,
                SystemResourceKeyID.ThickHorizontalBorderHeight => SystemParameters.ThickHorizontalBorderHeight,
                SystemResourceKeyID.ThickVerticalBorderWidth => SystemParameters.ThickVerticalBorderWidth,
                SystemResourceKeyID.FixedFrameHorizontalBorderHeight => SystemParameters
                    .FixedFrameHorizontalBorderHeight,
                SystemResourceKeyID.FixedFrameVerticalBorderWidth => SystemParameters.FixedFrameVerticalBorderWidth,
                SystemResourceKeyID.FocusHorizontalBorderHeight => SystemParameters.FocusHorizontalBorderHeight,
                SystemResourceKeyID.FocusVerticalBorderWidth => SystemParameters.FocusVerticalBorderWidth,
                SystemResourceKeyID.FullPrimaryScreenWidth => SystemParameters.FullPrimaryScreenWidth,
                SystemResourceKeyID.FullPrimaryScreenHeight => SystemParameters.FullPrimaryScreenHeight,
                SystemResourceKeyID.HorizontalScrollBarButtonWidth => SystemParameters.HorizontalScrollBarButtonWidth,
                SystemResourceKeyID.HorizontalScrollBarHeight => SystemParameters.HorizontalScrollBarHeight,
                SystemResourceKeyID.HorizontalScrollBarThumbWidth => SystemParameters.HorizontalScrollBarThumbWidth,
                SystemResourceKeyID.IconWidth => SystemParameters.IconWidth,
                SystemResourceKeyID.IconHeight => SystemParameters.IconHeight,
                SystemResourceKeyID.IconGridWidth => SystemParameters.IconGridWidth,
                SystemResourceKeyID.IconGridHeight => SystemParameters.IconGridHeight,
                SystemResourceKeyID.MaximizedPrimaryScreenWidth => SystemParameters.MaximizedPrimaryScreenWidth,
                SystemResourceKeyID.MaximizedPrimaryScreenHeight => SystemParameters.MaximizedPrimaryScreenHeight,
                SystemResourceKeyID.MaximumWindowTrackWidth => SystemParameters.MaximumWindowTrackWidth,
                SystemResourceKeyID.MaximumWindowTrackHeight => SystemParameters.MaximumWindowTrackHeight,
                SystemResourceKeyID.MenuCheckmarkWidth => SystemParameters.MenuCheckmarkWidth,
                SystemResourceKeyID.MenuCheckmarkHeight => SystemParameters.MenuCheckmarkHeight,
                SystemResourceKeyID.MenuButtonWidth => SystemParameters.MenuButtonWidth,
                SystemResourceKeyID.MenuButtonHeight => SystemParameters.MenuButtonHeight,
                SystemResourceKeyID.MinimumWindowWidth => SystemParameters.MinimumWindowWidth,
                SystemResourceKeyID.MinimumWindowHeight => SystemParameters.MinimumWindowHeight,
                SystemResourceKeyID.MinimizedWindowWidth => SystemParameters.MinimizedWindowWidth,
                SystemResourceKeyID.MinimizedWindowHeight => SystemParameters.MinimizedWindowHeight,
                SystemResourceKeyID.MinimizedGridWidth => SystemParameters.MinimizedGridWidth,
                SystemResourceKeyID.MinimizedGridHeight => SystemParameters.MinimizedGridHeight,
                SystemResourceKeyID.MinimumWindowTrackWidth => SystemParameters.MinimumWindowTrackWidth,
                SystemResourceKeyID.MinimumWindowTrackHeight => SystemParameters.MinimumWindowTrackHeight,
                SystemResourceKeyID.PrimaryScreenWidth => SystemParameters.PrimaryScreenWidth,
                SystemResourceKeyID.PrimaryScreenHeight => SystemParameters.PrimaryScreenHeight,
                SystemResourceKeyID.WindowCaptionButtonWidth => SystemParameters.WindowCaptionButtonWidth,
                SystemResourceKeyID.WindowCaptionButtonHeight => SystemParameters.WindowCaptionButtonHeight,
                SystemResourceKeyID.ResizeFrameHorizontalBorderHeight => SystemParameters
                    .ResizeFrameHorizontalBorderHeight,
                SystemResourceKeyID.ResizeFrameVerticalBorderWidth => SystemParameters.ResizeFrameVerticalBorderWidth,
                SystemResourceKeyID.SmallIconWidth => SystemParameters.SmallIconWidth,
                SystemResourceKeyID.SmallIconHeight => SystemParameters.SmallIconHeight,
                SystemResourceKeyID.SmallWindowCaptionButtonWidth => SystemParameters.SmallWindowCaptionButtonWidth,
                SystemResourceKeyID.SmallWindowCaptionButtonHeight => SystemParameters.SmallWindowCaptionButtonHeight,
                SystemResourceKeyID.VirtualScreenWidth => SystemParameters.VirtualScreenWidth,
                SystemResourceKeyID.VirtualScreenHeight => SystemParameters.VirtualScreenHeight,
                SystemResourceKeyID.VerticalScrollBarWidth => SystemParameters.VerticalScrollBarWidth,
                SystemResourceKeyID.VerticalScrollBarButtonHeight => SystemParameters.VerticalScrollBarButtonHeight,
                SystemResourceKeyID.WindowCaptionHeight => SystemParameters.WindowCaptionHeight,
                SystemResourceKeyID.KanjiWindowHeight => SystemParameters.KanjiWindowHeight,
                SystemResourceKeyID.MenuBarHeight => SystemParameters.MenuBarHeight,
                SystemResourceKeyID.SmallCaptionHeight => SystemParameters.SmallCaptionHeight,
                SystemResourceKeyID.VerticalScrollBarThumbHeight => SystemParameters.VerticalScrollBarThumbHeight,
                SystemResourceKeyID.IsImmEnabled => BooleanBoxes.Box(SystemParameters.IsImmEnabled),
                SystemResourceKeyID.IsMediaCenter => BooleanBoxes.Box(SystemParameters.IsMediaCenter),
                SystemResourceKeyID.IsMenuDropRightAligned => BooleanBoxes.Box(SystemParameters.IsMenuDropRightAligned),
                SystemResourceKeyID.IsMiddleEastEnabled => BooleanBoxes.Box(SystemParameters.IsMiddleEastEnabled),
                SystemResourceKeyID.IsMousePresent => BooleanBoxes.Box(SystemParameters.IsMousePresent),
                SystemResourceKeyID.IsMouseWheelPresent => BooleanBoxes.Box(SystemParameters.IsMouseWheelPresent),
                SystemResourceKeyID.IsPenWindows => BooleanBoxes.Box(SystemParameters.IsPenWindows),
                SystemResourceKeyID.IsRemotelyControlled => BooleanBoxes.Box(SystemParameters.IsRemotelyControlled),
                SystemResourceKeyID.IsRemoteSession => BooleanBoxes.Box(SystemParameters.IsRemoteSession),
                SystemResourceKeyID.ShowSounds => BooleanBoxes.Box(SystemParameters.ShowSounds),
                SystemResourceKeyID.IsSlowMachine => BooleanBoxes.Box(SystemParameters.IsSlowMachine),
                SystemResourceKeyID.SwapButtons => BooleanBoxes.Box(SystemParameters.SwapButtons),
                SystemResourceKeyID.IsTabletPC => BooleanBoxes.Box(SystemParameters.IsTabletPC),
                SystemResourceKeyID.VirtualScreenLeft => SystemParameters.VirtualScreenLeft,
                SystemResourceKeyID.VirtualScreenTop => SystemParameters.VirtualScreenTop,
                SystemResourceKeyID.FocusBorderWidth => SystemParameters.FocusBorderWidth,
                SystemResourceKeyID.FocusBorderHeight => SystemParameters.FocusBorderHeight,
                SystemResourceKeyID.HighContrast => BooleanBoxes.Box(SystemParameters.HighContrast),
                SystemResourceKeyID.DropShadow => BooleanBoxes.Box(SystemParameters.DropShadow),
                SystemResourceKeyID.FlatMenu => BooleanBoxes.Box(SystemParameters.FlatMenu),
                SystemResourceKeyID.WorkArea => SystemParameters.WorkArea,
                SystemResourceKeyID.IconHorizontalSpacing => SystemParameters.IconHorizontalSpacing,
                SystemResourceKeyID.IconVerticalSpacing => SystemParameters.IconVerticalSpacing,
                SystemResourceKeyID.IconTitleWrap => SystemParameters.IconTitleWrap,
                SystemResourceKeyID.IconFontSize => SystemFonts.IconFontSize,
                SystemResourceKeyID.IconFontFamily => SystemFonts.IconFontFamily,
                SystemResourceKeyID.IconFontStyle => SystemFonts.IconFontStyle,
                SystemResourceKeyID.IconFontWeight => SystemFonts.IconFontWeight,
                SystemResourceKeyID.IconFontTextDecorations => SystemFonts.IconFontTextDecorations,
                SystemResourceKeyID.KeyboardCues => BooleanBoxes.Box(SystemParameters.KeyboardCues),
                SystemResourceKeyID.KeyboardDelay => SystemParameters.KeyboardDelay,
                SystemResourceKeyID.KeyboardPreference => BooleanBoxes.Box(SystemParameters.KeyboardPreference),
                SystemResourceKeyID.KeyboardSpeed => SystemParameters.KeyboardSpeed,
                SystemResourceKeyID.SnapToDefaultButton => BooleanBoxes.Box(SystemParameters.SnapToDefaultButton),
                SystemResourceKeyID.WheelScrollLines => SystemParameters.WheelScrollLines,
                SystemResourceKeyID.MouseHoverTime => SystemParameters.MouseHoverTime,
                SystemResourceKeyID.MouseHoverHeight => SystemParameters.MouseHoverHeight,
                SystemResourceKeyID.MouseHoverWidth => SystemParameters.MouseHoverWidth,
                SystemResourceKeyID.MenuDropAlignment => BooleanBoxes.Box(SystemParameters.MenuDropAlignment),
                SystemResourceKeyID.MenuFade => BooleanBoxes.Box(SystemParameters.MenuFade),
                SystemResourceKeyID.MenuShowDelay => SystemParameters.MenuShowDelay,
                SystemResourceKeyID.ComboBoxAnimation => BooleanBoxes.Box(SystemParameters.ComboBoxAnimation),
                SystemResourceKeyID.ClientAreaAnimation => BooleanBoxes.Box(SystemParameters.ClientAreaAnimation),
                SystemResourceKeyID.CursorShadow => BooleanBoxes.Box(SystemParameters.CursorShadow),
                SystemResourceKeyID.GradientCaptions => BooleanBoxes.Box(SystemParameters.GradientCaptions),
                SystemResourceKeyID.HotTracking => BooleanBoxes.Box(SystemParameters.HotTracking),
                SystemResourceKeyID.ListBoxSmoothScrolling => BooleanBoxes.Box(SystemParameters.ListBoxSmoothScrolling),
                SystemResourceKeyID.MenuAnimation => BooleanBoxes.Box(SystemParameters.MenuAnimation),
                SystemResourceKeyID.SelectionFade => BooleanBoxes.Box(SystemParameters.SelectionFade),
                SystemResourceKeyID.StylusHotTracking => BooleanBoxes.Box(SystemParameters.StylusHotTracking),
                SystemResourceKeyID.ToolTipAnimation => BooleanBoxes.Box(SystemParameters.ToolTipAnimation),
                SystemResourceKeyID.ToolTipFade => BooleanBoxes.Box(SystemParameters.ToolTipFade),
                SystemResourceKeyID.UIEffects => BooleanBoxes.Box(SystemParameters.UIEffects),
                SystemResourceKeyID.MinimizeAnimation => BooleanBoxes.Box(SystemParameters.MinimizeAnimation),
                SystemResourceKeyID.Border => SystemParameters.Border,
                SystemResourceKeyID.CaretWidth => SystemParameters.CaretWidth,
                SystemResourceKeyID.ForegroundFlashCount => SystemParameters.ForegroundFlashCount,
                SystemResourceKeyID.DragFullWindows => BooleanBoxes.Box(SystemParameters.DragFullWindows),
                SystemResourceKeyID.BorderWidth => SystemParameters.BorderWidth,
                SystemResourceKeyID.ScrollWidth => SystemParameters.ScrollWidth,
                SystemResourceKeyID.ScrollHeight => SystemParameters.ScrollHeight,
                SystemResourceKeyID.CaptionWidth => SystemParameters.CaptionWidth,
                SystemResourceKeyID.CaptionHeight => SystemParameters.CaptionHeight,
                SystemResourceKeyID.SmallCaptionWidth => SystemParameters.SmallCaptionWidth,
                SystemResourceKeyID.MenuWidth => SystemParameters.MenuWidth,
                SystemResourceKeyID.MenuHeight => SystemParameters.MenuHeight,
                SystemResourceKeyID.CaptionFontSize => SystemFonts.CaptionFontSize,
                SystemResourceKeyID.CaptionFontFamily => SystemFonts.CaptionFontFamily,
                SystemResourceKeyID.CaptionFontStyle => SystemFonts.CaptionFontStyle,
                SystemResourceKeyID.CaptionFontWeight => SystemFonts.CaptionFontWeight,
                SystemResourceKeyID.CaptionFontTextDecorations => SystemFonts.CaptionFontTextDecorations,
                SystemResourceKeyID.SmallCaptionFontSize => SystemFonts.SmallCaptionFontSize,
                SystemResourceKeyID.SmallCaptionFontFamily => SystemFonts.SmallCaptionFontFamily,
                SystemResourceKeyID.SmallCaptionFontStyle => SystemFonts.SmallCaptionFontStyle,
                SystemResourceKeyID.SmallCaptionFontWeight => SystemFonts.SmallCaptionFontWeight,
                SystemResourceKeyID.SmallCaptionFontTextDecorations => SystemFonts.SmallCaptionFontTextDecorations,
                SystemResourceKeyID.MenuFontSize => SystemFonts.MenuFontSize,
                SystemResourceKeyID.MenuFontFamily => SystemFonts.MenuFontFamily,
                SystemResourceKeyID.MenuFontStyle => SystemFonts.MenuFontStyle,
                SystemResourceKeyID.MenuFontWeight => SystemFonts.MenuFontWeight,
                SystemResourceKeyID.MenuFontTextDecorations => SystemFonts.MenuFontTextDecorations,
                SystemResourceKeyID.StatusFontSize => SystemFonts.StatusFontSize,
                SystemResourceKeyID.StatusFontFamily => SystemFonts.StatusFontFamily,
                SystemResourceKeyID.StatusFontStyle => SystemFonts.StatusFontStyle,
                SystemResourceKeyID.StatusFontWeight => SystemFonts.StatusFontWeight,
                SystemResourceKeyID.StatusFontTextDecorations => SystemFonts.StatusFontTextDecorations,
                SystemResourceKeyID.MessageFontSize => SystemFonts.MessageFontSize,
                SystemResourceKeyID.MessageFontFamily => SystemFonts.MessageFontFamily,
                SystemResourceKeyID.MessageFontStyle => SystemFonts.MessageFontStyle,
                SystemResourceKeyID.MessageFontWeight => SystemFonts.MessageFontWeight,
                SystemResourceKeyID.MessageFontTextDecorations => SystemFonts.MessageFontTextDecorations,
                SystemResourceKeyID.ComboBoxPopupAnimation => SystemParameters.ComboBoxPopupAnimation,
                SystemResourceKeyID.MenuPopupAnimation => SystemParameters.MenuPopupAnimation,
                SystemResourceKeyID.ToolTipPopupAnimation => SystemParameters.ToolTipPopupAnimation,
                SystemResourceKeyID.PowerLineStatus => SystemParameters.PowerLineStatus,
                _ => null
            };
        }
    }

    internal static ResourceKey GetResourceKey(short id)
    {
        return id switch
        {
            (short)SystemResourceKeyID.ActiveBorderBrush => SystemColors.ActiveBorderBrushKey,
            (short)SystemResourceKeyID.ActiveCaptionBrush => SystemColors.ActiveCaptionBrushKey,
            (short)SystemResourceKeyID.ActiveCaptionTextBrush => SystemColors.ActiveCaptionTextBrushKey,
            (short)SystemResourceKeyID.AppWorkspaceBrush => SystemColors.AppWorkspaceBrushKey,
            (short)SystemResourceKeyID.ControlBrush => SystemColors.ControlBrushKey,
            (short)SystemResourceKeyID.ControlDarkBrush => SystemColors.ControlDarkBrushKey,
            (short)SystemResourceKeyID.ControlDarkDarkBrush => SystemColors.ControlDarkDarkBrushKey,
            (short)SystemResourceKeyID.ControlLightBrush => SystemColors.ControlLightBrushKey,
            (short)SystemResourceKeyID.ControlLightLightBrush => SystemColors.ControlLightLightBrushKey,
            (short)SystemResourceKeyID.ControlTextBrush => SystemColors.ControlTextBrushKey,
            (short)SystemResourceKeyID.DesktopBrush => SystemColors.DesktopBrushKey,
            (short)SystemResourceKeyID.GradientActiveCaptionBrush => SystemColors.GradientActiveCaptionBrushKey,
            (short)SystemResourceKeyID.GradientInactiveCaptionBrush => SystemColors.GradientInactiveCaptionBrushKey,
            (short)SystemResourceKeyID.GrayTextBrush => SystemColors.GrayTextBrushKey,
            (short)SystemResourceKeyID.HighlightBrush => SystemColors.HighlightBrushKey,
            (short)SystemResourceKeyID.HighlightTextBrush => SystemColors.HighlightTextBrushKey,
            (short)SystemResourceKeyID.HotTrackBrush => SystemColors.HotTrackBrushKey,
            (short)SystemResourceKeyID.InactiveBorderBrush => SystemColors.InactiveBorderBrushKey,
            (short)SystemResourceKeyID.InactiveCaptionBrush => SystemColors.InactiveCaptionBrushKey,
            (short)SystemResourceKeyID.InactiveCaptionTextBrush => SystemColors.InactiveCaptionTextBrushKey,
            (short)SystemResourceKeyID.InfoBrush => SystemColors.InfoBrushKey,
            (short)SystemResourceKeyID.InfoTextBrush => SystemColors.InfoTextBrushKey,
            (short)SystemResourceKeyID.MenuBrush => SystemColors.MenuBrushKey,
            (short)SystemResourceKeyID.MenuBarBrush => SystemColors.MenuBarBrushKey,
            (short)SystemResourceKeyID.MenuHighlightBrush => SystemColors.MenuHighlightBrushKey,
            (short)SystemResourceKeyID.MenuTextBrush => SystemColors.MenuTextBrushKey,
            (short)SystemResourceKeyID.ScrollBarBrush => SystemColors.ScrollBarBrushKey,
            (short)SystemResourceKeyID.WindowBrush => SystemColors.WindowBrushKey,
            (short)SystemResourceKeyID.WindowFrameBrush => SystemColors.WindowFrameBrushKey,
            (short)SystemResourceKeyID.WindowTextBrush => SystemColors.WindowTextBrushKey,
            (short)SystemResourceKeyID.InactiveSelectionHighlightBrush => SystemColors
                .InactiveSelectionHighlightBrushKey,
            (short)SystemResourceKeyID.InactiveSelectionHighlightTextBrush => SystemColors
                .InactiveSelectionHighlightTextBrushKey,
            (short)SystemResourceKeyID.AccentColorBrush => SystemColors.AccentColorBrushKey,
            (short)SystemResourceKeyID.AccentColorLight1Brush => SystemColors.AccentColorLight1BrushKey,
            (short)SystemResourceKeyID.AccentColorLight2Brush => SystemColors.AccentColorLight2BrushKey,
            (short)SystemResourceKeyID.AccentColorLight3Brush => SystemColors.AccentColorLight3BrushKey,
            (short)SystemResourceKeyID.AccentColorDark1Brush => SystemColors.AccentColorDark1BrushKey,
            (short)SystemResourceKeyID.AccentColorDark2Brush => SystemColors.AccentColorDark2BrushKey,
            (short)SystemResourceKeyID.AccentColorDark3Brush => SystemColors.AccentColorDark3BrushKey,
            (short)SystemResourceKeyID.ActiveBorderColor => SystemColors.ActiveBorderColorKey,
            (short)SystemResourceKeyID.ActiveCaptionColor => SystemColors.ActiveCaptionColorKey,
            (short)SystemResourceKeyID.ActiveCaptionTextColor => SystemColors.ActiveCaptionTextColorKey,
            (short)SystemResourceKeyID.AppWorkspaceColor => SystemColors.AppWorkspaceColorKey,
            (short)SystemResourceKeyID.ControlColor => SystemColors.ControlColorKey,
            (short)SystemResourceKeyID.ControlDarkColor => SystemColors.ControlDarkColorKey,
            (short)SystemResourceKeyID.ControlDarkDarkColor => SystemColors.ControlDarkDarkColorKey,
            (short)SystemResourceKeyID.ControlLightColor => SystemColors.ControlLightColorKey,
            (short)SystemResourceKeyID.ControlLightLightColor => SystemColors.ControlLightLightColorKey,
            (short)SystemResourceKeyID.ControlTextColor => SystemColors.ControlTextColorKey,
            (short)SystemResourceKeyID.DesktopColor => SystemColors.DesktopColorKey,
            (short)SystemResourceKeyID.GradientActiveCaptionColor => SystemColors.GradientActiveCaptionColorKey,
            (short)SystemResourceKeyID.GradientInactiveCaptionColor => SystemColors.GradientInactiveCaptionColorKey,
            (short)SystemResourceKeyID.GrayTextColor => SystemColors.GrayTextColorKey,
            (short)SystemResourceKeyID.HighlightColor => SystemColors.HighlightColorKey,
            (short)SystemResourceKeyID.HighlightTextColor => SystemColors.HighlightTextColorKey,
            (short)SystemResourceKeyID.HotTrackColor => SystemColors.HotTrackColorKey,
            (short)SystemResourceKeyID.InactiveBorderColor => SystemColors.InactiveBorderColorKey,
            (short)SystemResourceKeyID.InactiveCaptionColor => SystemColors.InactiveCaptionColorKey,
            (short)SystemResourceKeyID.InactiveCaptionTextColor => SystemColors.InactiveCaptionTextColorKey,
            (short)SystemResourceKeyID.InfoColor => SystemColors.InfoColorKey,
            (short)SystemResourceKeyID.InfoTextColor => SystemColors.InfoTextColorKey,
            (short)SystemResourceKeyID.MenuColor => SystemColors.MenuColorKey,
            (short)SystemResourceKeyID.MenuBarColor => SystemColors.MenuBarColorKey,
            (short)SystemResourceKeyID.MenuHighlightColor => SystemColors.MenuHighlightColorKey,
            (short)SystemResourceKeyID.MenuTextColor => SystemColors.MenuTextColorKey,
            (short)SystemResourceKeyID.ScrollBarColor => SystemColors.ScrollBarColorKey,
            (short)SystemResourceKeyID.WindowColor => SystemColors.WindowColorKey,
            (short)SystemResourceKeyID.WindowFrameColor => SystemColors.WindowFrameColorKey,
            (short)SystemResourceKeyID.WindowTextColor => SystemColors.WindowTextColorKey,
            (short)SystemResourceKeyID.AccentColor => SystemColors.AccentColorKey,
            (short)SystemResourceKeyID.AccentColorLight1 => SystemColors.AccentColorLight1Key,
            (short)SystemResourceKeyID.AccentColorLight2 => SystemColors.AccentColorLight2Key,
            (short)SystemResourceKeyID.AccentColorLight3 => SystemColors.AccentColorLight3Key,
            (short)SystemResourceKeyID.AccentColorDark1 => SystemColors.AccentColorDark1Key,
            (short)SystemResourceKeyID.AccentColorDark2 => SystemColors.AccentColorDark2Key,
            (short)SystemResourceKeyID.AccentColorDark3 => SystemColors.AccentColorDark3Key,
            (short)SystemResourceKeyID.ThinHorizontalBorderHeight => SystemParameters.ThinHorizontalBorderHeightKey,
            (short)SystemResourceKeyID.ThinVerticalBorderWidth => SystemParameters.ThinVerticalBorderWidthKey,
            (short)SystemResourceKeyID.CursorWidth => SystemParameters.CursorWidthKey,
            (short)SystemResourceKeyID.CursorHeight => SystemParameters.CursorHeightKey,
            (short)SystemResourceKeyID.ThickHorizontalBorderHeight => SystemParameters.ThickHorizontalBorderHeightKey,
            (short)SystemResourceKeyID.ThickVerticalBorderWidth => SystemParameters.ThickVerticalBorderWidthKey,
            (short)SystemResourceKeyID.FixedFrameHorizontalBorderHeight => SystemParameters
                .FixedFrameHorizontalBorderHeightKey,
            (short)SystemResourceKeyID.FixedFrameVerticalBorderWidth => SystemParameters
                .FixedFrameVerticalBorderWidthKey,
            (short)SystemResourceKeyID.FocusHorizontalBorderHeight => SystemParameters.FocusHorizontalBorderHeightKey,
            (short)SystemResourceKeyID.FocusVerticalBorderWidth => SystemParameters.FocusVerticalBorderWidthKey,
            (short)SystemResourceKeyID.FullPrimaryScreenWidth => SystemParameters.FullPrimaryScreenWidthKey,
            (short)SystemResourceKeyID.FullPrimaryScreenHeight => SystemParameters.FullPrimaryScreenHeightKey,
            (short)SystemResourceKeyID.HorizontalScrollBarButtonWidth => SystemParameters
                .HorizontalScrollBarButtonWidthKey,
            (short)SystemResourceKeyID.HorizontalScrollBarHeight => SystemParameters.HorizontalScrollBarHeightKey,
            (short)SystemResourceKeyID.HorizontalScrollBarThumbWidth => SystemParameters
                .HorizontalScrollBarThumbWidthKey,
            (short)SystemResourceKeyID.IconWidth => SystemParameters.IconWidthKey,
            (short)SystemResourceKeyID.IconHeight => SystemParameters.IconHeightKey,
            (short)SystemResourceKeyID.IconGridWidth => SystemParameters.IconGridWidthKey,
            (short)SystemResourceKeyID.IconGridHeight => SystemParameters.IconGridHeightKey,
            (short)SystemResourceKeyID.MaximizedPrimaryScreenWidth => SystemParameters.MaximizedPrimaryScreenWidthKey,
            (short)SystemResourceKeyID.MaximizedPrimaryScreenHeight => SystemParameters.MaximizedPrimaryScreenHeightKey,
            (short)SystemResourceKeyID.MaximumWindowTrackWidth => SystemParameters.MaximumWindowTrackWidthKey,
            (short)SystemResourceKeyID.MaximumWindowTrackHeight => SystemParameters.MaximumWindowTrackHeightKey,
            (short)SystemResourceKeyID.MenuCheckmarkWidth => SystemParameters.MenuCheckmarkWidthKey,
            (short)SystemResourceKeyID.MenuCheckmarkHeight => SystemParameters.MenuCheckmarkHeightKey,
            (short)SystemResourceKeyID.MenuButtonWidth => SystemParameters.MenuButtonWidthKey,
            (short)SystemResourceKeyID.MenuButtonHeight => SystemParameters.MenuButtonHeightKey,
            (short)SystemResourceKeyID.MinimumWindowWidth => SystemParameters.MinimumWindowWidthKey,
            (short)SystemResourceKeyID.MinimumWindowHeight => SystemParameters.MinimumWindowHeightKey,
            (short)SystemResourceKeyID.MinimizedWindowWidth => SystemParameters.MinimizedWindowWidthKey,
            (short)SystemResourceKeyID.MinimizedWindowHeight => SystemParameters.MinimizedWindowHeightKey,
            (short)SystemResourceKeyID.MinimizedGridWidth => SystemParameters.MinimizedGridWidthKey,
            (short)SystemResourceKeyID.MinimizedGridHeight => SystemParameters.MinimizedGridHeightKey,
            (short)SystemResourceKeyID.MinimumWindowTrackWidth => SystemParameters.MinimumWindowTrackWidthKey,
            (short)SystemResourceKeyID.MinimumWindowTrackHeight => SystemParameters.MinimumWindowTrackHeightKey,
            (short)SystemResourceKeyID.PrimaryScreenWidth => SystemParameters.PrimaryScreenWidthKey,
            (short)SystemResourceKeyID.PrimaryScreenHeight => SystemParameters.PrimaryScreenHeightKey,
            (short)SystemResourceKeyID.WindowCaptionButtonWidth => SystemParameters.WindowCaptionButtonWidthKey,
            (short)SystemResourceKeyID.WindowCaptionButtonHeight => SystemParameters.WindowCaptionButtonHeightKey,
            (short)SystemResourceKeyID.ResizeFrameHorizontalBorderHeight => SystemParameters
                .ResizeFrameHorizontalBorderHeightKey,
            (short)SystemResourceKeyID.ResizeFrameVerticalBorderWidth => SystemParameters
                .ResizeFrameVerticalBorderWidthKey,
            (short)SystemResourceKeyID.SmallIconWidth => SystemParameters.SmallIconWidthKey,
            (short)SystemResourceKeyID.SmallIconHeight => SystemParameters.SmallIconHeightKey,
            (short)SystemResourceKeyID.SmallWindowCaptionButtonWidth => SystemParameters
                .SmallWindowCaptionButtonWidthKey,
            (short)SystemResourceKeyID.SmallWindowCaptionButtonHeight => SystemParameters
                .SmallWindowCaptionButtonHeightKey,
            (short)SystemResourceKeyID.VirtualScreenWidth => SystemParameters.VirtualScreenWidthKey,
            (short)SystemResourceKeyID.VirtualScreenHeight => SystemParameters.VirtualScreenHeightKey,
            (short)SystemResourceKeyID.VerticalScrollBarWidth => SystemParameters.VerticalScrollBarWidthKey,
            (short)SystemResourceKeyID.VerticalScrollBarButtonHeight => SystemParameters
                .VerticalScrollBarButtonHeightKey,
            (short)SystemResourceKeyID.WindowCaptionHeight => SystemParameters.WindowCaptionHeightKey,
            (short)SystemResourceKeyID.KanjiWindowHeight => SystemParameters.KanjiWindowHeightKey,
            (short)SystemResourceKeyID.MenuBarHeight => SystemParameters.MenuBarHeightKey,
            (short)SystemResourceKeyID.SmallCaptionHeight => SystemParameters.SmallCaptionHeightKey,
            (short)SystemResourceKeyID.VerticalScrollBarThumbHeight => SystemParameters.VerticalScrollBarThumbHeightKey,
            (short)SystemResourceKeyID.IsImmEnabled => SystemParameters.IsImmEnabledKey,
            (short)SystemResourceKeyID.IsMediaCenter => SystemParameters.IsMediaCenterKey,
            (short)SystemResourceKeyID.IsMenuDropRightAligned => SystemParameters.IsMenuDropRightAlignedKey,
            (short)SystemResourceKeyID.IsMiddleEastEnabled => SystemParameters.IsMiddleEastEnabledKey,
            (short)SystemResourceKeyID.IsMousePresent => SystemParameters.IsMousePresentKey,
            (short)SystemResourceKeyID.IsMouseWheelPresent => SystemParameters.IsMouseWheelPresentKey,
            (short)SystemResourceKeyID.IsPenWindows => SystemParameters.IsPenWindowsKey,
            (short)SystemResourceKeyID.IsRemotelyControlled => SystemParameters.IsRemotelyControlledKey,
            (short)SystemResourceKeyID.IsRemoteSession => SystemParameters.IsRemoteSessionKey,
            (short)SystemResourceKeyID.ShowSounds => SystemParameters.ShowSoundsKey,
            (short)SystemResourceKeyID.IsSlowMachine => SystemParameters.IsSlowMachineKey,
            (short)SystemResourceKeyID.SwapButtons => SystemParameters.SwapButtonsKey,
            (short)SystemResourceKeyID.IsTabletPC => SystemParameters.IsTabletPCKey,
            (short)SystemResourceKeyID.VirtualScreenLeft => SystemParameters.VirtualScreenLeftKey,
            (short)SystemResourceKeyID.VirtualScreenTop => SystemParameters.VirtualScreenTopKey,
            (short)SystemResourceKeyID.FocusBorderWidth => SystemParameters.FocusBorderWidthKey,
            (short)SystemResourceKeyID.FocusBorderHeight => SystemParameters.FocusBorderHeightKey,
            (short)SystemResourceKeyID.HighContrast => SystemParameters.HighContrastKey,
            (short)SystemResourceKeyID.DropShadow => SystemParameters.DropShadowKey,
            (short)SystemResourceKeyID.FlatMenu => SystemParameters.FlatMenuKey,
            (short)SystemResourceKeyID.WorkArea => SystemParameters.WorkAreaKey,
            (short)SystemResourceKeyID.IconHorizontalSpacing => SystemParameters.IconHorizontalSpacingKey,
            (short)SystemResourceKeyID.IconVerticalSpacing => SystemParameters.IconVerticalSpacingKey,
            (short)SystemResourceKeyID.IconTitleWrap => SystemParameters.IconTitleWrapKey,
            (short)SystemResourceKeyID.IconFontSize => SystemFonts.IconFontSizeKey,
            (short)SystemResourceKeyID.IconFontFamily => SystemFonts.IconFontFamilyKey,
            (short)SystemResourceKeyID.IconFontStyle => SystemFonts.IconFontStyleKey,
            (short)SystemResourceKeyID.IconFontWeight => SystemFonts.IconFontWeightKey,
            (short)SystemResourceKeyID.IconFontTextDecorations => SystemFonts.IconFontTextDecorationsKey,
            (short)SystemResourceKeyID.KeyboardCues => SystemParameters.KeyboardCuesKey,
            (short)SystemResourceKeyID.KeyboardDelay => SystemParameters.KeyboardDelayKey,
            (short)SystemResourceKeyID.KeyboardPreference => SystemParameters.KeyboardPreferenceKey,
            (short)SystemResourceKeyID.KeyboardSpeed => SystemParameters.KeyboardSpeedKey,
            (short)SystemResourceKeyID.SnapToDefaultButton => SystemParameters.SnapToDefaultButtonKey,
            (short)SystemResourceKeyID.WheelScrollLines => SystemParameters.WheelScrollLinesKey,
            (short)SystemResourceKeyID.MouseHoverTime => SystemParameters.MouseHoverTimeKey,
            (short)SystemResourceKeyID.MouseHoverHeight => SystemParameters.MouseHoverHeightKey,
            (short)SystemResourceKeyID.MouseHoverWidth => SystemParameters.MouseHoverWidthKey,
            (short)SystemResourceKeyID.MenuDropAlignment => SystemParameters.MenuDropAlignmentKey,
            (short)SystemResourceKeyID.MenuFade => SystemParameters.MenuFadeKey,
            (short)SystemResourceKeyID.MenuShowDelay => SystemParameters.MenuShowDelayKey,
            (short)SystemResourceKeyID.ComboBoxAnimation => SystemParameters.ComboBoxAnimationKey,
            (short)SystemResourceKeyID.ClientAreaAnimation => SystemParameters.ClientAreaAnimationKey,
            (short)SystemResourceKeyID.CursorShadow => SystemParameters.CursorShadowKey,
            (short)SystemResourceKeyID.GradientCaptions => SystemParameters.GradientCaptionsKey,
            (short)SystemResourceKeyID.HotTracking => SystemParameters.HotTrackingKey,
            (short)SystemResourceKeyID.ListBoxSmoothScrolling => SystemParameters.ListBoxSmoothScrollingKey,
            (short)SystemResourceKeyID.MenuAnimation => SystemParameters.MenuAnimationKey,
            (short)SystemResourceKeyID.SelectionFade => SystemParameters.SelectionFadeKey,
            (short)SystemResourceKeyID.StylusHotTracking => SystemParameters.StylusHotTrackingKey,
            (short)SystemResourceKeyID.ToolTipAnimation => SystemParameters.ToolTipAnimationKey,
            (short)SystemResourceKeyID.ToolTipFade => SystemParameters.ToolTipFadeKey,
            (short)SystemResourceKeyID.UIEffects => SystemParameters.UIEffectsKey,
            (short)SystemResourceKeyID.MinimizeAnimation => SystemParameters.MinimizeAnimationKey,
            (short)SystemResourceKeyID.Border => SystemParameters.BorderKey,
            (short)SystemResourceKeyID.CaretWidth => SystemParameters.CaretWidthKey,
            (short)SystemResourceKeyID.ForegroundFlashCount => SystemParameters.ForegroundFlashCountKey,
            (short)SystemResourceKeyID.DragFullWindows => SystemParameters.DragFullWindowsKey,
            (short)SystemResourceKeyID.BorderWidth => SystemParameters.BorderWidthKey,
            (short)SystemResourceKeyID.ScrollWidth => SystemParameters.ScrollWidthKey,
            (short)SystemResourceKeyID.ScrollHeight => SystemParameters.ScrollHeightKey,
            (short)SystemResourceKeyID.CaptionWidth => SystemParameters.CaptionWidthKey,
            (short)SystemResourceKeyID.CaptionHeight => SystemParameters.CaptionHeightKey,
            (short)SystemResourceKeyID.SmallCaptionWidth => SystemParameters.SmallCaptionWidthKey,
            (short)SystemResourceKeyID.MenuWidth => SystemParameters.MenuWidthKey,
            (short)SystemResourceKeyID.MenuHeight => SystemParameters.MenuHeightKey,
            (short)SystemResourceKeyID.CaptionFontSize => SystemFonts.CaptionFontSizeKey,
            (short)SystemResourceKeyID.CaptionFontFamily => SystemFonts.CaptionFontFamilyKey,
            (short)SystemResourceKeyID.CaptionFontStyle => SystemFonts.CaptionFontStyleKey,
            (short)SystemResourceKeyID.CaptionFontWeight => SystemFonts.CaptionFontWeightKey,
            (short)SystemResourceKeyID.CaptionFontTextDecorations => SystemFonts.CaptionFontTextDecorationsKey,
            (short)SystemResourceKeyID.SmallCaptionFontSize => SystemFonts.SmallCaptionFontSizeKey,
            (short)SystemResourceKeyID.SmallCaptionFontFamily => SystemFonts.SmallCaptionFontFamilyKey,
            (short)SystemResourceKeyID.SmallCaptionFontStyle => SystemFonts.SmallCaptionFontStyleKey,
            (short)SystemResourceKeyID.SmallCaptionFontWeight => SystemFonts.SmallCaptionFontWeightKey,
            (short)SystemResourceKeyID.SmallCaptionFontTextDecorations =>
                SystemFonts.SmallCaptionFontTextDecorationsKey,
            (short)SystemResourceKeyID.MenuFontSize => SystemFonts.MenuFontSizeKey,
            (short)SystemResourceKeyID.MenuFontFamily => SystemFonts.MenuFontFamilyKey,
            (short)SystemResourceKeyID.MenuFontStyle => SystemFonts.MenuFontStyleKey,
            (short)SystemResourceKeyID.MenuFontWeight => SystemFonts.MenuFontWeightKey,
            (short)SystemResourceKeyID.MenuFontTextDecorations => SystemFonts.MenuFontTextDecorationsKey,
            (short)SystemResourceKeyID.StatusFontSize => SystemFonts.StatusFontSizeKey,
            (short)SystemResourceKeyID.StatusFontFamily => SystemFonts.StatusFontFamilyKey,
            (short)SystemResourceKeyID.StatusFontStyle => SystemFonts.StatusFontStyleKey,
            (short)SystemResourceKeyID.StatusFontWeight => SystemFonts.StatusFontWeightKey,
            (short)SystemResourceKeyID.StatusFontTextDecorations => SystemFonts.StatusFontTextDecorationsKey,
            (short)SystemResourceKeyID.MessageFontSize => SystemFonts.MessageFontSizeKey,
            (short)SystemResourceKeyID.MessageFontFamily => SystemFonts.MessageFontFamilyKey,
            (short)SystemResourceKeyID.MessageFontStyle => SystemFonts.MessageFontStyleKey,
            (short)SystemResourceKeyID.MessageFontWeight => SystemFonts.MessageFontWeightKey,
            (short)SystemResourceKeyID.MessageFontTextDecorations => SystemFonts.MessageFontTextDecorationsKey,
            (short)SystemResourceKeyID.ComboBoxPopupAnimation => SystemParameters.ComboBoxPopupAnimationKey,
            (short)SystemResourceKeyID.MenuPopupAnimation => SystemParameters.MenuPopupAnimationKey,
            (short)SystemResourceKeyID.ToolTipPopupAnimation => SystemParameters.ToolTipPopupAnimationKey,
            (short)SystemResourceKeyID.FocusVisualStyle => SystemParameters.FocusVisualStyleKey,
            (short)SystemResourceKeyID.NavigationChromeDownLevelStyle => SystemParameters
                .NavigationChromeDownLevelStyleKey,
            (short)SystemResourceKeyID.NavigationChromeStyle => SystemParameters.NavigationChromeStyleKey,
            (short)SystemResourceKeyID.MenuItemSeparatorStyle => MenuItem.SeparatorStyleKey,
            (short)SystemResourceKeyID.GridViewScrollViewerStyle => GridView.GridViewScrollViewerStyleKey,
            (short)SystemResourceKeyID.GridViewStyle => GridView.GridViewStyleKey,
            (short)SystemResourceKeyID.GridViewItemContainerStyle => GridView.GridViewItemContainerStyleKey,
            (short)SystemResourceKeyID.StatusBarSeparatorStyle => StatusBar.SeparatorStyleKey,
            (short)SystemResourceKeyID.ToolBarButtonStyle => ToolBar.ButtonStyleKey,
            (short)SystemResourceKeyID.ToolBarToggleButtonStyle => ToolBar.ToggleButtonStyleKey,
            (short)SystemResourceKeyID.ToolBarSeparatorStyle => ToolBar.SeparatorStyleKey,
            (short)SystemResourceKeyID.ToolBarCheckBoxStyle => ToolBar.CheckBoxStyleKey,
            (short)SystemResourceKeyID.ToolBarRadioButtonStyle => ToolBar.RadioButtonStyleKey,
            (short)SystemResourceKeyID.ToolBarComboBoxStyle => ToolBar.ComboBoxStyleKey,
            (short)SystemResourceKeyID.ToolBarTextBoxStyle => ToolBar.TextBoxStyleKey,
            (short)SystemResourceKeyID.ToolBarMenuStyle => ToolBar.MenuStyleKey,
            (short)SystemResourceKeyID.PowerLineStatus => SystemParameters.PowerLineStatusKey,
            _ => null
        };
    }

    internal static ResourceKey GetSystemResourceKey(string keyName)
    {
        return keyName switch
        {
            "SystemParameters.FocusVisualStyleKey" => SystemParameters.FocusVisualStyleKey,
            "ToolBar.ButtonStyleKey" => ToolBarButtonStyleKey,
            "ToolBar.ToggleButtonStyleKey" => ToolBarToggleButtonStyleKey,
            "ToolBar.CheckBoxStyleKey" => ToolBarCheckBoxStyleKey,
            "ToolBar.RadioButtonStyleKey" => ToolBarRadioButtonStyleKey,
            "ToolBar.ComboBoxStyleKey" => ToolBarComboBoxStyleKey,
            "ToolBar.TextBoxStyleKey" => ToolBarTextBoxStyleKey,
            "ToolBar.MenuStyleKey" => ToolBarMenuStyleKey,
            "ToolBar.SeparatorStyleKey" => ToolBarSeparatorStyleKey,
            "MenuItem.SeparatorStyleKey" => MenuItemSeparatorStyleKey,
            "StatusBar.SeparatorStyleKey" => StatusBarSeparatorStyleKey,
            "SystemParameters.NavigationChromeStyleKey" => SystemParameters.NavigationChromeStyleKey,
            "SystemParameters.NavigationChromeDownLevelStyleKey" => SystemParameters.NavigationChromeDownLevelStyleKey,
            "GridView.GridViewStyleKey" => GridViewStyleKey,
            "GridView.GridViewScrollViewerStyleKey" => GridViewScrollViewerStyleKey,
            "GridView.GridViewItemContainerStyleKey" => GridViewItemContainerStyleKey,
            "DataGridColumnHeader.ColumnFloatingHeaderStyleKey" => DataGridColumnHeaderColumnFloatingHeaderStyleKey,
            "DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey" =>
                DataGridColumnHeaderColumnHeaderDropSeparatorStyleKey,
            "DataGrid.FocusBorderBrushKey" => DataGridFocusBorderBrushKey,
            "DataGridComboBoxColumn.TextBlockComboBoxStyleKey" => DataGridComboBoxColumnTextBlockComboBoxStyleKey,
            _ => null
        };
    }

    internal static object GetResource(short id)
    {
        var keyId = (SystemResourceKeyID)id;
        if (_srk == null)
            _srk = new SystemResourceKey(keyId);
        else
            _srk.InternalKey = keyId;

        return _srk.Resource;
    }

    internal SystemResourceKey(SystemResourceKeyID id)
    {
        Debug.Assert(id is > SystemResourceKeyID.InternalSystemColorsStart
                and < SystemResourceKeyID.InternalSystemColorsEnd or
                > SystemResourceKeyID.InternalSystemFontsStart and < SystemResourceKeyID.InternalSystemFontsEnd or
                > SystemResourceKeyID.InternalSystemParametersStart
                and < SystemResourceKeyID.InternalSystemParametersEnd or
                > SystemResourceKeyID.InternalSystemColorsExtendedStart
                and < SystemResourceKeyID.InternalSystemColorsExtendedEnd,
            $"Invalid SystemResourceKeyID (id={(int)id})");
        InternalKey = id;
    }

    internal SystemResourceKeyID InternalKey { get; private set; }

    public override Assembly Assembly => null;

    public override bool Equals(object o)
    {
        if (o is SystemResourceKey key) return key.InternalKey == InternalKey;

        return false;
    }

    public override int GetHashCode()
    {
        return (int)InternalKey;
    }

    public override string ToString()
    {
        return InternalKey.ToString();
    }


    internal static ComponentResourceKey DataGridFocusBorderBrushKey
    {
        get
        {
            _focusBorderBrushKey ??= new ComponentResourceKey(typeof(DataGrid), "FocusBorderBrushKey");

            return _focusBorderBrushKey;
        }
    }

    internal static ComponentResourceKey DataGridComboBoxColumnTextBlockComboBoxStyleKey
    {
        get
        {
            _textBlockComboBoxStyleKey ??= new ComponentResourceKey(typeof(DataGrid), "TextBlockComboBoxStyleKey");

            return _textBlockComboBoxStyleKey;
        }
    }

    internal static ResourceKey MenuItemSeparatorStyleKey
    {
        get
        {
            _menuItemSeparatorStyleKey ??= new SystemThemeKey(SystemResourceKeyID.MenuItemSeparatorStyle);
            return _menuItemSeparatorStyleKey;
        }
    }

    internal static ComponentResourceKey DataGridColumnHeaderColumnFloatingHeaderStyleKey
    {
        get
        {
            _columnFloatingHeaderStyleKey ??=
                new ComponentResourceKey(typeof(DataGrid), "ColumnFloatingHeaderStyleKey");

            return _columnFloatingHeaderStyleKey;
        }
    }

    internal static ComponentResourceKey DataGridColumnHeaderColumnHeaderDropSeparatorStyleKey
    {
        get
        {
            _columnHeaderDropSeparatorStyleKey ??=
                new ComponentResourceKey(typeof(DataGrid), "ColumnHeaderDropSeparatorStyleKey");

            return _columnHeaderDropSeparatorStyleKey;
        }
    }

    internal static ResourceKey GridViewItemContainerStyleKey
    {
        get
        {
            _gridViewItemContainerStyleKey ??= new SystemThemeKey(SystemResourceKeyID.GridViewItemContainerStyle);

            return _gridViewItemContainerStyleKey;
        }
    }

    internal static ResourceKey GridViewScrollViewerStyleKey
    {
        get
        {
            _scrollViewerStyleKey ??= new SystemThemeKey(SystemResourceKeyID.GridViewScrollViewerStyle);

            return _scrollViewerStyleKey;
        }
    }

    internal static ResourceKey GridViewStyleKey
    {
        get
        {
            _gridViewStyleKey ??= new SystemThemeKey(SystemResourceKeyID.GridViewStyle);

            return _gridViewStyleKey;
        }
    }

    internal static ResourceKey StatusBarSeparatorStyleKey
    {
        get
        {
            _statusBarSeparatorStyleKey ??= new SystemThemeKey(SystemResourceKeyID.StatusBarSeparatorStyle);
            return _statusBarSeparatorStyleKey;
        }
    }

    internal static ResourceKey ToolBarButtonStyleKey
    {
        get
        {
            _cacheButtonStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarButtonStyle);
            return _cacheButtonStyle;
        }
    }


    internal static ResourceKey ToolBarToggleButtonStyleKey
    {
        get
        {
            _cacheToggleButtonStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarToggleButtonStyle);
            return _cacheToggleButtonStyle;
        }
    }

    internal static ResourceKey ToolBarSeparatorStyleKey
    {
        get
        {
            _cacheSeparatorStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarSeparatorStyle);
            return _cacheSeparatorStyle;
        }
    }


    internal static ResourceKey ToolBarCheckBoxStyleKey
    {
        get
        {
            _cacheCheckBoxStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarCheckBoxStyle);
            return _cacheCheckBoxStyle;
        }
    }

    internal static ResourceKey ToolBarRadioButtonStyleKey
    {
        get
        {
            _cacheRadioButtonStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarRadioButtonStyle);
            return _cacheRadioButtonStyle;
        }
    }


    internal static ResourceKey ToolBarComboBoxStyleKey
    {
        get
        {
            _cacheComboBoxStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarComboBoxStyle);
            return _cacheComboBoxStyle;
        }
    }


    internal static ResourceKey ToolBarTextBoxStyleKey
    {
        get
        {
            _cacheTextBoxStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarTextBoxStyle);
            return _cacheTextBoxStyle;
        }
    }


    internal static ResourceKey ToolBarMenuStyleKey
    {
        get
        {
            _cacheMenuStyle ??= new SystemThemeKey(SystemResourceKeyID.ToolBarMenuStyle);
            return _cacheMenuStyle;
        }
    }

    private static SystemThemeKey _cacheSeparatorStyle;
    private static SystemThemeKey _cacheCheckBoxStyle;
    private static SystemThemeKey _cacheToggleButtonStyle;
    private static SystemThemeKey _cacheButtonStyle;
    private static SystemThemeKey _cacheRadioButtonStyle;
    private static SystemThemeKey _cacheComboBoxStyle;
    private static SystemThemeKey _cacheTextBoxStyle;
    private static SystemThemeKey _cacheMenuStyle;

    private static ComponentResourceKey _focusBorderBrushKey;
    private static ComponentResourceKey _textBlockComboBoxStyleKey;
    private static SystemThemeKey _menuItemSeparatorStyleKey;
    private static ComponentResourceKey _columnHeaderDropSeparatorStyleKey;
    private static ComponentResourceKey _columnFloatingHeaderStyleKey;
    private static SystemThemeKey _gridViewItemContainerStyleKey;
    private static SystemThemeKey _scrollViewerStyleKey;
    private static SystemThemeKey _gridViewStyleKey;
    private static SystemThemeKey _statusBarSeparatorStyleKey;


    [ThreadStatic] private static SystemResourceKey _srk;
#endif
}