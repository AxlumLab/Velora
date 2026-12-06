// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using MS.Internal.WindowsRuntime.Windows.UI.ViewManagement;

namespace System.Windows;

internal static class AccentColorHelper
{
    private static readonly Color _defaultAccentColor = Color.FromArgb(0xff, 0x00, 0x78, 0xd4);

    private static UISettings _uiSettings;


    internal static Color SystemAccentColor => GetAccentColor();

    private static UISettings UISettings
    {
        get
        {
            _uiSettings ??= new UISettings();

            return _uiSettings;
        }
    }


    internal static Color GetAccentColor(UISettingsRCW.UIColorType uiColorType = UISettingsRCW.UIColorType.Accent)
    {
        if (UISettings.TryGetColorValue(uiColorType, out var color)) return color;

        return _defaultAccentColor;
    }
}