// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using MS.Win32;
using UISettingsRCW = MS.Internal.WindowsRuntime.Windows.UI.ViewManagement.UISettingsRCW;

namespace System.Windows;

public static partial class SystemColors
{
    // Shift count and bit mask for A, R, G, B components
    private const int AlphaShift = 24;
    private const int RedShift = 16;
    private const int GreenShift = 8;
    private const int BlueShift = 0;

    private const int Win32RedShift = 0;
    private const int Win32GreenShift = 8;
    private const int Win32BlueShift = 16;

    private static readonly BitArray _colorCacheValid = new((int)CacheSlot.NumSlots);
    private static readonly Color[] _colorCache = new Color[(int)CacheSlot.NumSlots];
    private static readonly BitArray _brushCacheValid = new((int)CacheSlot.NumSlots);
    private static readonly SolidColorBrush[] _brushCache = new SolidColorBrush[(int)CacheSlot.NumSlots];

    private static SystemResourceKey _cacheActiveBorderBrush;
    private static SystemResourceKey _cacheActiveCaptionBrush;
    private static SystemResourceKey _cacheActiveCaptionTextBrush;
    private static SystemResourceKey _cacheAppWorkspaceBrush;
    private static SystemResourceKey _cacheControlBrush;
    private static SystemResourceKey _cacheControlDarkBrush;
    private static SystemResourceKey _cacheControlDarkDarkBrush;
    private static SystemResourceKey _cacheControlLightBrush;
    private static SystemResourceKey _cacheControlLightLightBrush;
    private static SystemResourceKey _cacheControlTextBrush;
    private static SystemResourceKey _cacheDesktopBrush;
    private static SystemResourceKey _cacheGradientActiveCaptionBrush;
    private static SystemResourceKey _cacheGradientInactiveCaptionBrush;
    private static SystemResourceKey _cacheGrayTextBrush;
    private static SystemResourceKey _cacheHighlightBrush;
    private static SystemResourceKey _cacheHighlightTextBrush;
    private static SystemResourceKey _cacheHotTrackBrush;
    private static SystemResourceKey _cacheInactiveBorderBrush;
    private static SystemResourceKey _cacheInactiveCaptionBrush;
    private static SystemResourceKey _cacheInactiveCaptionTextBrush;
    private static SystemResourceKey _cacheInfoBrush;
    private static SystemResourceKey _cacheInfoTextBrush;
    private static SystemResourceKey _cacheMenuBrush;
    private static SystemResourceKey _cacheMenuBarBrush;
    private static SystemResourceKey _cacheMenuHighlightBrush;
    private static SystemResourceKey _cacheMenuTextBrush;
    private static SystemResourceKey _cacheScrollBarBrush;
    private static SystemResourceKey _cacheWindowBrush;
    private static SystemResourceKey _cacheWindowFrameBrush;
    private static SystemResourceKey _cacheWindowTextBrush;
    private static SystemResourceKey _cacheInactiveSelectionHighlightBrush;
    private static SystemResourceKey _cacheInactiveSelectionHighlightTextBrush;
    private static SystemResourceKey _cacheAccentColorBrush;
    private static SystemResourceKey _cacheAccentColorLight1Brush;
    private static SystemResourceKey _cacheAccentColorLight2Brush;
    private static SystemResourceKey _cacheAccentColorLight3Brush;
    private static SystemResourceKey _cacheAccentColorDark1Brush;
    private static SystemResourceKey _cacheAccentColorDark2Brush;
    private static SystemResourceKey _cacheAccentColorDark3Brush;
    private static SystemResourceKey _cacheActiveBorderColor;
    private static SystemResourceKey _cacheActiveCaptionColor;
    private static SystemResourceKey _cacheActiveCaptionTextColor;
    private static SystemResourceKey _cacheAppWorkspaceColor;
    private static SystemResourceKey _cacheControlColor;
    private static SystemResourceKey _cacheControlDarkColor;
    private static SystemResourceKey _cacheControlDarkDarkColor;
    private static SystemResourceKey _cacheControlLightColor;
    private static SystemResourceKey _cacheControlLightLightColor;
    private static SystemResourceKey _cacheControlTextColor;
    private static SystemResourceKey _cacheDesktopColor;
    private static SystemResourceKey _cacheGradientActiveCaptionColor;
    private static SystemResourceKey _cacheGradientInactiveCaptionColor;
    private static SystemResourceKey _cacheGrayTextColor;
    private static SystemResourceKey _cacheHighlightColor;
    private static SystemResourceKey _cacheHighlightTextColor;
    private static SystemResourceKey _cacheHotTrackColor;
    private static SystemResourceKey _cacheInactiveBorderColor;
    private static SystemResourceKey _cacheInactiveCaptionColor;
    private static SystemResourceKey _cacheInactiveCaptionTextColor;
    private static SystemResourceKey _cacheInfoColor;
    private static SystemResourceKey _cacheInfoTextColor;
    private static SystemResourceKey _cacheMenuColor;
    private static SystemResourceKey _cacheMenuBarColor;
    private static SystemResourceKey _cacheMenuHighlightColor;
    private static SystemResourceKey _cacheMenuTextColor;
    private static SystemResourceKey _cacheScrollBarColor;
    private static SystemResourceKey _cacheWindowColor;
    private static SystemResourceKey _cacheWindowFrameColor;
    private static SystemResourceKey _cacheWindowTextColor;
    private static SystemResourceKey _cacheAccentColor;
    private static SystemResourceKey _cacheAccentColorLight1;
    private static SystemResourceKey _cacheAccentColorLight2;
    private static SystemResourceKey _cacheAccentColorLight3;
    private static SystemResourceKey _cacheAccentColorDark1;
    private static SystemResourceKey _cacheAccentColorDark2;
    private static SystemResourceKey _cacheAccentColorDark3;

    public static Color ActiveBorderColor => GetSystemColor(CacheSlot.ActiveBorder);

    public static Color ActiveCaptionColor => GetSystemColor(CacheSlot.ActiveCaption);

    public static Color ActiveCaptionTextColor => GetSystemColor(CacheSlot.ActiveCaptionText);

    public static Color AppWorkspaceColor => GetSystemColor(CacheSlot.AppWorkspace);

    public static Color ControlColor => GetSystemColor(CacheSlot.Control);

    public static Color ControlDarkColor => GetSystemColor(CacheSlot.ControlDark);

    public static Color ControlDarkDarkColor => GetSystemColor(CacheSlot.ControlDarkDark);

    public static Color ControlLightColor => GetSystemColor(CacheSlot.ControlLight);

    public static Color ControlLightLightColor => GetSystemColor(CacheSlot.ControlLightLight);

    public static Color ControlTextColor => GetSystemColor(CacheSlot.ControlText);

    public static Color DesktopColor => GetSystemColor(CacheSlot.Desktop);

    public static Color GradientActiveCaptionColor => GetSystemColor(CacheSlot.GradientActiveCaption);

    public static Color GradientInactiveCaptionColor => GetSystemColor(CacheSlot.GradientInactiveCaption);

    public static Color GrayTextColor => GetSystemColor(CacheSlot.GrayText);

    public static Color HighlightColor => GetSystemColor(CacheSlot.Highlight);

    public static Color HighlightTextColor => GetSystemColor(CacheSlot.HighlightText);

    public static Color HotTrackColor => GetSystemColor(CacheSlot.HotTrack);

    public static Color InactiveBorderColor => GetSystemColor(CacheSlot.InactiveBorder);

    public static Color InactiveCaptionColor => GetSystemColor(CacheSlot.InactiveCaption);

    public static Color InactiveCaptionTextColor => GetSystemColor(CacheSlot.InactiveCaptionText);

    public static Color InfoColor => GetSystemColor(CacheSlot.Info);

    public static Color InfoTextColor => GetSystemColor(CacheSlot.InfoText);

    public static Color MenuColor => GetSystemColor(CacheSlot.Menu);

    public static Color MenuBarColor => GetSystemColor(CacheSlot.MenuBar);

    public static Color MenuHighlightColor => GetSystemColor(CacheSlot.MenuHighlight);

    public static Color MenuTextColor => GetSystemColor(CacheSlot.MenuText);

    public static Color ScrollBarColor => GetSystemColor(CacheSlot.ScrollBar);

    public static Color WindowColor => GetSystemColor(CacheSlot.Window);

    public static Color WindowFrameColor => GetSystemColor(CacheSlot.WindowFrame);

    public static Color WindowTextColor => GetSystemColor(CacheSlot.WindowText);

    public static Color AccentColor => GetAccentColor(CacheSlot.AccentColor);

    public static Color AccentColorLight1 => GetAccentColor(CacheSlot.AccentColorLight1);

    public static Color AccentColorLight2 => GetAccentColor(CacheSlot.AccentColorLight2);

    public static Color AccentColorLight3 => GetAccentColor(CacheSlot.AccentColorLight3);

    public static Color AccentColorDark1 => GetAccentColor(CacheSlot.AccentColorDark1);

    public static Color AccentColorDark2 => GetAccentColor(CacheSlot.AccentColorDark2);

    public static Color AccentColorDark3 => GetAccentColor(CacheSlot.AccentColorDark3);


    public static ResourceKey ActiveBorderColorKey
    {
        get
        {
            _cacheActiveBorderColor ??= CreateInstance(SystemResourceKeyID.ActiveBorderColor);

            return _cacheActiveBorderColor;
        }
    }

    public static ResourceKey ActiveCaptionColorKey
    {
        get
        {
            _cacheActiveCaptionColor ??= CreateInstance(SystemResourceKeyID.ActiveCaptionColor);

            return _cacheActiveCaptionColor;
        }
    }

    public static ResourceKey ActiveCaptionTextColorKey
    {
        get
        {
            _cacheActiveCaptionTextColor ??= CreateInstance(SystemResourceKeyID.ActiveCaptionTextColor);

            return _cacheActiveCaptionTextColor;
        }
    }

    public static ResourceKey AppWorkspaceColorKey
    {
        get
        {
            _cacheAppWorkspaceColor ??= CreateInstance(SystemResourceKeyID.AppWorkspaceColor);

            return _cacheAppWorkspaceColor;
        }
    }

    public static ResourceKey ControlColorKey
    {
        get
        {
            _cacheControlColor ??= CreateInstance(SystemResourceKeyID.ControlColor);

            return _cacheControlColor;
        }
    }

    public static ResourceKey ControlDarkColorKey
    {
        get
        {
            _cacheControlDarkColor ??= CreateInstance(SystemResourceKeyID.ControlDarkColor);

            return _cacheControlDarkColor;
        }
    }

    public static ResourceKey ControlDarkDarkColorKey
    {
        get
        {
            _cacheControlDarkDarkColor ??= CreateInstance(SystemResourceKeyID.ControlDarkDarkColor);

            return _cacheControlDarkDarkColor;
        }
    }

    public static ResourceKey ControlLightColorKey
    {
        get
        {
            _cacheControlLightColor ??= CreateInstance(SystemResourceKeyID.ControlLightColor);

            return _cacheControlLightColor;
        }
    }

    public static ResourceKey ControlLightLightColorKey
    {
        get
        {
            _cacheControlLightLightColor ??= CreateInstance(SystemResourceKeyID.ControlLightLightColor);

            return _cacheControlLightLightColor;
        }
    }

    public static ResourceKey ControlTextColorKey
    {
        get
        {
            _cacheControlTextColor ??= CreateInstance(SystemResourceKeyID.ControlTextColor);

            return _cacheControlTextColor;
        }
    }

    public static ResourceKey DesktopColorKey
    {
        get
        {
            _cacheDesktopColor ??= CreateInstance(SystemResourceKeyID.DesktopColor);

            return _cacheDesktopColor;
        }
    }

    public static ResourceKey GradientActiveCaptionColorKey
    {
        get
        {
            _cacheGradientActiveCaptionColor ??= CreateInstance(SystemResourceKeyID.GradientActiveCaptionColor);

            return _cacheGradientActiveCaptionColor;
        }
    }

    public static ResourceKey GradientInactiveCaptionColorKey
    {
        get
        {
            _cacheGradientInactiveCaptionColor ??= CreateInstance(SystemResourceKeyID.GradientInactiveCaptionColor);

            return _cacheGradientInactiveCaptionColor;
        }
    }

    public static ResourceKey GrayTextColorKey
    {
        get
        {
            _cacheGrayTextColor ??= CreateInstance(SystemResourceKeyID.GrayTextColor);

            return _cacheGrayTextColor;
        }
    }

    public static ResourceKey HighlightColorKey
    {
        get
        {
            _cacheHighlightColor ??= CreateInstance(SystemResourceKeyID.HighlightColor);

            return _cacheHighlightColor;
        }
    }

    public static ResourceKey HighlightTextColorKey
    {
        get
        {
            _cacheHighlightTextColor ??= CreateInstance(SystemResourceKeyID.HighlightTextColor);

            return _cacheHighlightTextColor;
        }
    }

    public static ResourceKey HotTrackColorKey
    {
        get
        {
            _cacheHotTrackColor ??= CreateInstance(SystemResourceKeyID.HotTrackColor);

            return _cacheHotTrackColor;
        }
    }

    public static ResourceKey InactiveBorderColorKey
    {
        get
        {
            _cacheInactiveBorderColor ??= CreateInstance(SystemResourceKeyID.InactiveBorderColor);

            return _cacheInactiveBorderColor;
        }
    }

    public static ResourceKey InactiveCaptionColorKey
    {
        get
        {
            _cacheInactiveCaptionColor ??= CreateInstance(SystemResourceKeyID.InactiveCaptionColor);

            return _cacheInactiveCaptionColor;
        }
    }

    public static ResourceKey InactiveCaptionTextColorKey
    {
        get
        {
            _cacheInactiveCaptionTextColor ??= CreateInstance(SystemResourceKeyID.InactiveCaptionTextColor);

            return _cacheInactiveCaptionTextColor;
        }
    }

    public static ResourceKey InfoColorKey
    {
        get
        {
            _cacheInfoColor ??= CreateInstance(SystemResourceKeyID.InfoColor);

            return _cacheInfoColor;
        }
    }

    public static ResourceKey InfoTextColorKey
    {
        get
        {
            _cacheInfoTextColor ??= CreateInstance(SystemResourceKeyID.InfoTextColor);

            return _cacheInfoTextColor;
        }
    }

    public static ResourceKey MenuColorKey
    {
        get
        {
            _cacheMenuColor ??= CreateInstance(SystemResourceKeyID.MenuColor);

            return _cacheMenuColor;
        }
    }

    public static ResourceKey MenuBarColorKey
    {
        get
        {
            _cacheMenuBarColor ??= CreateInstance(SystemResourceKeyID.MenuBarColor);

            return _cacheMenuBarColor;
        }
    }

    public static ResourceKey MenuHighlightColorKey
    {
        get
        {
            _cacheMenuHighlightColor ??= CreateInstance(SystemResourceKeyID.MenuHighlightColor);

            return _cacheMenuHighlightColor;
        }
    }

    public static ResourceKey MenuTextColorKey
    {
        get
        {
            _cacheMenuTextColor ??= CreateInstance(SystemResourceKeyID.MenuTextColor);

            return _cacheMenuTextColor;
        }
    }

    public static ResourceKey ScrollBarColorKey
    {
        get
        {
            _cacheScrollBarColor ??= CreateInstance(SystemResourceKeyID.ScrollBarColor);

            return _cacheScrollBarColor;
        }
    }

    public static ResourceKey WindowColorKey
    {
        get
        {
            _cacheWindowColor ??= CreateInstance(SystemResourceKeyID.WindowColor);

            return _cacheWindowColor;
        }
    }

    public static ResourceKey WindowFrameColorKey
    {
        get
        {
            _cacheWindowFrameColor ??= CreateInstance(SystemResourceKeyID.WindowFrameColor);

            return _cacheWindowFrameColor;
        }
    }

    public static ResourceKey WindowTextColorKey
    {
        get
        {
            _cacheWindowTextColor ??= CreateInstance(SystemResourceKeyID.WindowTextColor);

            return _cacheWindowTextColor;
        }
    }

    public static ResourceKey AccentColorKey
    {
        get
        {
            _cacheAccentColor ??= CreateInstance(SystemResourceKeyID.AccentColor);

            return _cacheAccentColor;
        }
    }

    public static ResourceKey AccentColorLight1Key
    {
        get
        {
            _cacheAccentColorLight1 ??= CreateInstance(SystemResourceKeyID.AccentColorLight1);

            return _cacheAccentColorLight1;
        }
    }

    public static ResourceKey AccentColorLight2Key
    {
        get
        {
            _cacheAccentColorLight2 ??= CreateInstance(SystemResourceKeyID.AccentColorLight2);

            return _cacheAccentColorLight2;
        }
    }

    public static ResourceKey AccentColorLight3Key
    {
        get
        {
            _cacheAccentColorLight3 ??= CreateInstance(SystemResourceKeyID.AccentColorLight3);

            return _cacheAccentColorLight3;
        }
    }

    public static ResourceKey AccentColorDark1Key
    {
        get
        {
            _cacheAccentColorDark1 ??= CreateInstance(SystemResourceKeyID.AccentColorDark1);

            return _cacheAccentColorDark1;
        }
    }

    public static ResourceKey AccentColorDark2Key
    {
        get
        {
            _cacheAccentColorDark2 ??= CreateInstance(SystemResourceKeyID.AccentColorDark2);

            return _cacheAccentColorDark2;
        }
    }

    public static ResourceKey AccentColorDark3Key
    {
        get
        {
            _cacheAccentColorDark3 ??= CreateInstance(SystemResourceKeyID.AccentColorDark3);

            return _cacheAccentColorDark3;
        }
    }


    public static SolidColorBrush ActiveBorderBrush => MakeBrush(CacheSlot.ActiveBorder);

    public static SolidColorBrush ActiveCaptionBrush => MakeBrush(CacheSlot.ActiveCaption);

    public static SolidColorBrush ActiveCaptionTextBrush => MakeBrush(CacheSlot.ActiveCaptionText);

    public static SolidColorBrush AppWorkspaceBrush => MakeBrush(CacheSlot.AppWorkspace);

    public static SolidColorBrush ControlBrush => MakeBrush(CacheSlot.Control);

    public static SolidColorBrush ControlDarkBrush => MakeBrush(CacheSlot.ControlDark);

    public static SolidColorBrush ControlDarkDarkBrush => MakeBrush(CacheSlot.ControlDarkDark);

    public static SolidColorBrush ControlLightBrush => MakeBrush(CacheSlot.ControlLight);

    public static SolidColorBrush ControlLightLightBrush => MakeBrush(CacheSlot.ControlLightLight);

    public static SolidColorBrush ControlTextBrush => MakeBrush(CacheSlot.ControlText);

    public static SolidColorBrush DesktopBrush => MakeBrush(CacheSlot.Desktop);

    public static SolidColorBrush GradientActiveCaptionBrush => MakeBrush(CacheSlot.GradientActiveCaption);

    public static SolidColorBrush GradientInactiveCaptionBrush => MakeBrush(CacheSlot.GradientInactiveCaption);

    public static SolidColorBrush GrayTextBrush => MakeBrush(CacheSlot.GrayText);

    public static SolidColorBrush HighlightBrush => MakeBrush(CacheSlot.Highlight);

    public static SolidColorBrush HighlightTextBrush => MakeBrush(CacheSlot.HighlightText);

    public static SolidColorBrush HotTrackBrush => MakeBrush(CacheSlot.HotTrack);

    public static SolidColorBrush InactiveBorderBrush => MakeBrush(CacheSlot.InactiveBorder);

    public static SolidColorBrush InactiveCaptionBrush => MakeBrush(CacheSlot.InactiveCaption);

    public static SolidColorBrush InactiveCaptionTextBrush => MakeBrush(CacheSlot.InactiveCaptionText);

    public static SolidColorBrush InfoBrush => MakeBrush(CacheSlot.Info);

    public static SolidColorBrush InfoTextBrush => MakeBrush(CacheSlot.InfoText);

    public static SolidColorBrush MenuBrush => MakeBrush(CacheSlot.Menu);

    public static SolidColorBrush MenuBarBrush => MakeBrush(CacheSlot.MenuBar);

    public static SolidColorBrush MenuHighlightBrush => MakeBrush(CacheSlot.MenuHighlight);

    public static SolidColorBrush MenuTextBrush => MakeBrush(CacheSlot.MenuText);

    public static SolidColorBrush ScrollBarBrush => MakeBrush(CacheSlot.ScrollBar);

    public static SolidColorBrush WindowBrush => MakeBrush(CacheSlot.Window);

    public static SolidColorBrush WindowFrameBrush => MakeBrush(CacheSlot.WindowFrame);

    public static SolidColorBrush WindowTextBrush => MakeBrush(CacheSlot.WindowText);

    public static SolidColorBrush InactiveSelectionHighlightBrush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightBrush;

            return ControlBrush;
        }
    }

    public static SolidColorBrush InactiveSelectionHighlightTextBrush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return ControlTextBrush;
        }
    }

    public static SolidColorBrush AccentColorBrush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return MakeAccentBrush(CacheSlot.AccentColor);
        }
    }

    public static SolidColorBrush AccentColorLight1Brush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return MakeAccentBrush(CacheSlot.AccentColorLight1);
        }
    }

    public static SolidColorBrush AccentColorLight2Brush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return MakeAccentBrush(CacheSlot.AccentColorLight2);
        }
    }

    public static SolidColorBrush AccentColorLight3Brush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return MakeAccentBrush(CacheSlot.AccentColorLight3);
        }
    }

    public static SolidColorBrush AccentColorDark1Brush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return MakeAccentBrush(CacheSlot.AccentColorDark1);
        }
    }

    public static SolidColorBrush AccentColorDark2Brush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return MakeAccentBrush(CacheSlot.AccentColorDark2);
        }
    }

    public static SolidColorBrush AccentColorDark3Brush
    {
        get
        {
            if (SystemParameters.HighContrast) return HighlightTextBrush;

            return MakeAccentBrush(CacheSlot.AccentColorDark3);
        }
    }


    public static ResourceKey ActiveBorderBrushKey
    {
        get
        {
            _cacheActiveBorderBrush ??= CreateInstance(SystemResourceKeyID.ActiveBorderBrush);

            return _cacheActiveBorderBrush;
        }
    }

    public static ResourceKey ActiveCaptionBrushKey
    {
        get
        {
            _cacheActiveCaptionBrush ??= CreateInstance(SystemResourceKeyID.ActiveCaptionBrush);

            return _cacheActiveCaptionBrush;
        }
    }

    public static ResourceKey ActiveCaptionTextBrushKey
    {
        get
        {
            _cacheActiveCaptionTextBrush ??= CreateInstance(SystemResourceKeyID.ActiveCaptionTextBrush);

            return _cacheActiveCaptionTextBrush;
        }
    }

    public static ResourceKey AppWorkspaceBrushKey
    {
        get
        {
            _cacheAppWorkspaceBrush ??= CreateInstance(SystemResourceKeyID.AppWorkspaceBrush);

            return _cacheAppWorkspaceBrush;
        }
    }

    public static ResourceKey ControlBrushKey
    {
        get
        {
            _cacheControlBrush ??= CreateInstance(SystemResourceKeyID.ControlBrush);

            return _cacheControlBrush;
        }
    }

    public static ResourceKey ControlDarkBrushKey
    {
        get
        {
            _cacheControlDarkBrush ??= CreateInstance(SystemResourceKeyID.ControlDarkBrush);

            return _cacheControlDarkBrush;
        }
    }

    public static ResourceKey ControlDarkDarkBrushKey
    {
        get
        {
            _cacheControlDarkDarkBrush ??= CreateInstance(SystemResourceKeyID.ControlDarkDarkBrush);

            return _cacheControlDarkDarkBrush;
        }
    }

    public static ResourceKey ControlLightBrushKey
    {
        get
        {
            _cacheControlLightBrush ??= CreateInstance(SystemResourceKeyID.ControlLightBrush);

            return _cacheControlLightBrush;
        }
    }

    public static ResourceKey ControlLightLightBrushKey
    {
        get
        {
            _cacheControlLightLightBrush ??= CreateInstance(SystemResourceKeyID.ControlLightLightBrush);

            return _cacheControlLightLightBrush;
        }
    }

    public static ResourceKey ControlTextBrushKey
    {
        get
        {
            _cacheControlTextBrush ??= CreateInstance(SystemResourceKeyID.ControlTextBrush);

            return _cacheControlTextBrush;
        }
    }

    public static ResourceKey DesktopBrushKey
    {
        get
        {
            _cacheDesktopBrush ??= CreateInstance(SystemResourceKeyID.DesktopBrush);

            return _cacheDesktopBrush;
        }
    }

    public static ResourceKey GradientActiveCaptionBrushKey
    {
        get
        {
            _cacheGradientActiveCaptionBrush ??= CreateInstance(SystemResourceKeyID.GradientActiveCaptionBrush);

            return _cacheGradientActiveCaptionBrush;
        }
    }

    public static ResourceKey GradientInactiveCaptionBrushKey
    {
        get
        {
            _cacheGradientInactiveCaptionBrush ??= CreateInstance(SystemResourceKeyID.GradientInactiveCaptionBrush);

            return _cacheGradientInactiveCaptionBrush;
        }
    }

    public static ResourceKey GrayTextBrushKey
    {
        get
        {
            _cacheGrayTextBrush ??= CreateInstance(SystemResourceKeyID.GrayTextBrush);

            return _cacheGrayTextBrush;
        }
    }

    public static ResourceKey HighlightBrushKey
    {
        get
        {
            _cacheHighlightBrush ??= CreateInstance(SystemResourceKeyID.HighlightBrush);

            return _cacheHighlightBrush;
        }
    }

    public static ResourceKey HighlightTextBrushKey
    {
        get
        {
            _cacheHighlightTextBrush ??= CreateInstance(SystemResourceKeyID.HighlightTextBrush);

            return _cacheHighlightTextBrush;
        }
    }

    public static ResourceKey HotTrackBrushKey
    {
        get
        {
            _cacheHotTrackBrush ??= CreateInstance(SystemResourceKeyID.HotTrackBrush);

            return _cacheHotTrackBrush;
        }
    }

    public static ResourceKey InactiveBorderBrushKey
    {
        get
        {
            _cacheInactiveBorderBrush ??= CreateInstance(SystemResourceKeyID.InactiveBorderBrush);

            return _cacheInactiveBorderBrush;
        }
    }

    public static ResourceKey InactiveCaptionBrushKey
    {
        get
        {
            _cacheInactiveCaptionBrush ??= CreateInstance(SystemResourceKeyID.InactiveCaptionBrush);

            return _cacheInactiveCaptionBrush;
        }
    }

    public static ResourceKey InactiveCaptionTextBrushKey
    {
        get
        {
            _cacheInactiveCaptionTextBrush ??= CreateInstance(SystemResourceKeyID.InactiveCaptionTextBrush);

            return _cacheInactiveCaptionTextBrush;
        }
    }

    public static ResourceKey InfoBrushKey
    {
        get
        {
            _cacheInfoBrush ??= CreateInstance(SystemResourceKeyID.InfoBrush);

            return _cacheInfoBrush;
        }
    }

    public static ResourceKey InfoTextBrushKey
    {
        get
        {
            _cacheInfoTextBrush ??= CreateInstance(SystemResourceKeyID.InfoTextBrush);

            return _cacheInfoTextBrush;
        }
    }

    public static ResourceKey MenuBrushKey
    {
        get
        {
            _cacheMenuBrush ??= CreateInstance(SystemResourceKeyID.MenuBrush);

            return _cacheMenuBrush;
        }
    }

    public static ResourceKey MenuBarBrushKey
    {
        get
        {
            _cacheMenuBarBrush ??= CreateInstance(SystemResourceKeyID.MenuBarBrush);

            return _cacheMenuBarBrush;
        }
    }

    public static ResourceKey MenuHighlightBrushKey
    {
        get
        {
            _cacheMenuHighlightBrush ??= CreateInstance(SystemResourceKeyID.MenuHighlightBrush);

            return _cacheMenuHighlightBrush;
        }
    }

    public static ResourceKey MenuTextBrushKey
    {
        get
        {
            _cacheMenuTextBrush ??= CreateInstance(SystemResourceKeyID.MenuTextBrush);

            return _cacheMenuTextBrush;
        }
    }

    public static ResourceKey ScrollBarBrushKey
    {
        get
        {
            _cacheScrollBarBrush ??= CreateInstance(SystemResourceKeyID.ScrollBarBrush);

            return _cacheScrollBarBrush;
        }
    }

    public static ResourceKey WindowBrushKey
    {
        get
        {
            _cacheWindowBrush ??= CreateInstance(SystemResourceKeyID.WindowBrush);

            return _cacheWindowBrush;
        }
    }

    public static ResourceKey WindowFrameBrushKey
    {
        get
        {
            _cacheWindowFrameBrush ??= CreateInstance(SystemResourceKeyID.WindowFrameBrush);

            return _cacheWindowFrameBrush;
        }
    }

    public static ResourceKey WindowTextBrushKey
    {
        get
        {
            _cacheWindowTextBrush ??= CreateInstance(SystemResourceKeyID.WindowTextBrush);

            return _cacheWindowTextBrush;
        }
    }

    public static ResourceKey InactiveSelectionHighlightBrushKey
    {
        get
        {
            if (FrameworkCompatibilityPreferences.GetAreInactiveSelectionHighlightBrushKeysSupported())
            {
                _cacheInactiveSelectionHighlightBrush ??=
                    CreateInstance(SystemResourceKeyID.InactiveSelectionHighlightBrush);

                return _cacheInactiveSelectionHighlightBrush;
            }

            return ControlBrushKey;
        }
    }

    public static ResourceKey InactiveSelectionHighlightTextBrushKey
    {
        get
        {
            if (FrameworkCompatibilityPreferences.GetAreInactiveSelectionHighlightBrushKeysSupported())
            {
                _cacheInactiveSelectionHighlightTextBrush ??=
                    CreateInstance(SystemResourceKeyID.InactiveSelectionHighlightTextBrush);

                return _cacheInactiveSelectionHighlightTextBrush;
            }

            return ControlTextBrushKey;
        }
    }

    public static ResourceKey AccentColorBrushKey
    {
        get
        {
            _cacheAccentColorBrush ??= CreateInstance(SystemResourceKeyID.AccentColorBrush);

            return _cacheAccentColorBrush;
        }
    }

    public static ResourceKey AccentColorLight1BrushKey
    {
        get
        {
            _cacheAccentColorLight1Brush ??= CreateInstance(SystemResourceKeyID.AccentColorLight1Brush);

            return _cacheAccentColorLight1Brush;
        }
    }

    public static ResourceKey AccentColorLight2BrushKey
    {
        get
        {
            _cacheAccentColorLight2Brush ??= CreateInstance(SystemResourceKeyID.AccentColorLight2Brush);

            return _cacheAccentColorLight2Brush;
        }
    }

    public static ResourceKey AccentColorLight3BrushKey
    {
        get
        {
            _cacheAccentColorLight3Brush ??= CreateInstance(SystemResourceKeyID.AccentColorLight3Brush);

            return _cacheAccentColorLight3Brush;
        }
    }

    public static ResourceKey AccentColorDark1BrushKey
    {
        get
        {
            _cacheAccentColorDark1Brush ??= CreateInstance(SystemResourceKeyID.AccentColorDark1Brush);

            return _cacheAccentColorDark1Brush;
        }
    }

    public static ResourceKey AccentColorDark2BrushKey
    {
        get
        {
            _cacheAccentColorDark2Brush ??= CreateInstance(SystemResourceKeyID.AccentColorDark2Brush);

            return _cacheAccentColorDark2Brush;
        }
    }

    public static ResourceKey AccentColorDark3BrushKey
    {
        get
        {
            _cacheAccentColorDark3Brush ??= CreateInstance(SystemResourceKeyID.AccentColorDark3Brush);

            return _cacheAccentColorDark3Brush;
        }
    }


    [MethodImpl(MethodImplOptions.NoInlining)]
    private static SystemResourceKey CreateInstance(SystemResourceKeyID KeyId)
    {
        return new SystemResourceKey(KeyId);
    }


    internal static bool InvalidateCache()
    {
        var color = SystemResources.ClearBitArray(_colorCacheValid);
        var brush = SystemResources.ClearBitArray(_brushCacheValid);
        return color || brush;
    }

    private static int Encode(int alpha, int red, int green, int blue)
    {
        return (red << RedShift) | (green << GreenShift) | (blue << BlueShift) | (alpha << AlphaShift);
    }

    private static int FromWin32Value(int value)
    {
        return Encode(255,
            (value >> Win32RedShift) & 0xFF,
            (value >> Win32GreenShift) & 0xFF,
            (value >> Win32BlueShift) & 0xFF);
    }

    private static Color GetSystemColor(CacheSlot slot)
    {
        Color color;

        lock (_colorCacheValid)
        {
            // the loop protects against a race condition - see SystemParameters
            while (!_colorCacheValid[(int)slot])
            {
                _colorCacheValid[(int)slot] = true;

                uint argb;
                var sysColor = SafeNativeMethods.GetSysColor(SlotToFlag(slot));

                argb = (uint)FromWin32Value(sysColor);
                color = Color.FromArgb((byte)((argb & 0xff000000) >> 24), (byte)((argb & 0x00ff0000) >> 16),
                    (byte)((argb & 0x0000ff00) >> 8), (byte)(argb & 0x000000ff));

                _colorCache[(int)slot] = color;
            }

            color = _colorCache[(int)slot];
        }

        return color;
    }

    private static Color GetAccentColor(CacheSlot slot)
    {
        Color color;

        lock (_colorCacheValid)
        {
            while (!_colorCacheValid[(int)slot])
            {
                _colorCacheValid[(int)slot] = true;

                color = slot switch
                {
                    CacheSlot.AccentColor => AccentColorHelper.GetAccentColor(),
                    CacheSlot.AccentColorLight1 => AccentColorHelper.GetAccentColor(UISettingsRCW.UIColorType
                        .AccentLight1),
                    CacheSlot.AccentColorLight2 => AccentColorHelper.GetAccentColor(UISettingsRCW.UIColorType
                        .AccentLight2),
                    CacheSlot.AccentColorLight3 => AccentColorHelper.GetAccentColor(UISettingsRCW.UIColorType
                        .AccentLight3),
                    CacheSlot.AccentColorDark1 => AccentColorHelper.GetAccentColor(
                        UISettingsRCW.UIColorType.AccentDark1),
                    CacheSlot.AccentColorDark2 => AccentColorHelper.GetAccentColor(
                        UISettingsRCW.UIColorType.AccentDark2),
                    CacheSlot.AccentColorDark3 => AccentColorHelper.GetAccentColor(
                        UISettingsRCW.UIColorType.AccentDark3),
                    _ => Colors.Transparent
                };
                _colorCache[(int)slot] = color;
            }

            color = _colorCache[(int)slot];
        }

        return color;
    }

    private static SolidColorBrush MakeBrush(CacheSlot slot)
    {
        SolidColorBrush brush;

        lock (_brushCacheValid)
        {
            // the loop protects against a race condition - see SystemParameters
            while (!_brushCacheValid[(int)slot])
            {
                _brushCacheValid[(int)slot] = true;

                brush = new SolidColorBrush(GetSystemColor(slot));
                brush.Freeze();

                _brushCache[(int)slot] = brush;
            }

            brush = _brushCache[(int)slot];
        }

        return brush;
    }

    private static SolidColorBrush MakeAccentBrush(CacheSlot slot)
    {
        SolidColorBrush brush;

        lock (_brushCacheValid)
        {
            while (!_brushCacheValid[(int)slot])
            {
                _brushCacheValid[(int)slot] = true;

                brush = new SolidColorBrush(GetAccentColor(slot));
                brush.Freeze();

                _brushCache[(int)slot] = brush;
            }

            brush = _brushCache[(int)slot];
        }

        return brush;
    }

    private static int SlotToFlag(CacheSlot slot)
    {
        // FxCop: Hashtable would be overkill, using switch instead

        return slot switch
        {
            CacheSlot.ActiveBorder => (int)NativeMethods.Win32SystemColors.ActiveBorder,
            CacheSlot.ActiveCaption => (int)NativeMethods.Win32SystemColors.ActiveCaption,
            CacheSlot.ActiveCaptionText => (int)NativeMethods.Win32SystemColors.ActiveCaptionText,
            CacheSlot.AppWorkspace => (int)NativeMethods.Win32SystemColors.AppWorkspace,
            CacheSlot.Control => (int)NativeMethods.Win32SystemColors.Control,
            CacheSlot.ControlDark => (int)NativeMethods.Win32SystemColors.ControlDark,
            CacheSlot.ControlDarkDark => (int)NativeMethods.Win32SystemColors.ControlDarkDark,
            CacheSlot.ControlLight => (int)NativeMethods.Win32SystemColors.ControlLight,
            CacheSlot.ControlLightLight => (int)NativeMethods.Win32SystemColors.ControlLightLight,
            CacheSlot.ControlText => (int)NativeMethods.Win32SystemColors.ControlText,
            CacheSlot.Desktop => (int)NativeMethods.Win32SystemColors.Desktop,
            CacheSlot.GradientActiveCaption => (int)NativeMethods.Win32SystemColors.GradientActiveCaption,
            CacheSlot.GradientInactiveCaption => (int)NativeMethods.Win32SystemColors.GradientInactiveCaption,
            CacheSlot.GrayText => (int)NativeMethods.Win32SystemColors.GrayText,
            CacheSlot.Highlight => (int)NativeMethods.Win32SystemColors.Highlight,
            CacheSlot.HighlightText => (int)NativeMethods.Win32SystemColors.HighlightText,
            CacheSlot.HotTrack => (int)NativeMethods.Win32SystemColors.HotTrack,
            CacheSlot.InactiveBorder => (int)NativeMethods.Win32SystemColors.InactiveBorder,
            CacheSlot.InactiveCaption => (int)NativeMethods.Win32SystemColors.InactiveCaption,
            CacheSlot.InactiveCaptionText => (int)NativeMethods.Win32SystemColors.InactiveCaptionText,
            CacheSlot.Info => (int)NativeMethods.Win32SystemColors.Info,
            CacheSlot.InfoText => (int)NativeMethods.Win32SystemColors.InfoText,
            CacheSlot.Menu => (int)NativeMethods.Win32SystemColors.Menu,
            CacheSlot.MenuBar => (int)NativeMethods.Win32SystemColors.MenuBar,
            CacheSlot.MenuHighlight => (int)NativeMethods.Win32SystemColors.MenuHighlight,
            CacheSlot.MenuText => (int)NativeMethods.Win32SystemColors.MenuText,
            CacheSlot.ScrollBar => (int)NativeMethods.Win32SystemColors.ScrollBar,
            CacheSlot.Window => (int)NativeMethods.Win32SystemColors.Window,
            CacheSlot.WindowFrame => (int)NativeMethods.Win32SystemColors.WindowFrame,
            CacheSlot.WindowText => (int)NativeMethods.Win32SystemColors.WindowText,
            _ => 0
        };
    }

    private enum CacheSlot
    {
        ActiveBorder,
        ActiveCaption,
        ActiveCaptionText,
        AppWorkspace,
        Control,
        ControlDark,
        ControlDarkDark,
        ControlLight,
        ControlLightLight,
        ControlText,
        Desktop,
        GradientActiveCaption,
        GradientInactiveCaption,
        GrayText,
        Highlight,
        HighlightText,
        HotTrack,
        InactiveBorder,
        InactiveCaption,
        InactiveCaptionText,
        Info,
        InfoText,
        Menu,
        MenuBar,
        MenuHighlight,
        MenuText,
        ScrollBar,
        Window,
        WindowFrame,
        WindowText,
        AccentColor,
        AccentColorLight1,
        AccentColorLight2,
        AccentColorLight3,
        AccentColorDark1,
        AccentColorDark2,
        AccentColorDark3,

        NumSlots
    }
#if WPF_XPLAT
    static SystemColors()
    {
        InitializeVeloraDefaults();
    }

    static partial void InitializeVeloraDefaults();
#endif
}