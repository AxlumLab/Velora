// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Predefined FontStretch structures that correspond to common font stretches. 
//

using System.Globalization;

namespace System.Windows;

public static class FontStretches
{
    public static FontStretch UltraCondensed => new(1);

    public static FontStretch ExtraCondensed => new(2);

    public static FontStretch Condensed => new(3);

    public static FontStretch SemiCondensed => new(4);

    public static FontStretch Normal => new(5);

    public static FontStretch Medium => new(5);

    public static FontStretch SemiExpanded => new(6);

    public static FontStretch Expanded => new(7);

    public static FontStretch ExtraExpanded => new(8);

    public static FontStretch UltraExpanded => new(9);

    internal static bool FontStretchStringToKnownStretch(string s, IFormatProvider provider,
        ref FontStretch fontStretch)
    {
        switch (s.Length)
        {
            case 6:
                if (s.Equals("Normal", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = Normal;
                    return true;
                }

                if (s.Equals("Medium", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = Medium;
                    return true;
                }

                break;

            case 8:
                if (s.Equals("Expanded", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = Expanded;
                    return true;
                }

                break;

            case 9:
                if (s.Equals("Condensed", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = Condensed;
                    return true;
                }

                break;

            case 12:
                if (s.Equals("SemiExpanded", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = SemiExpanded;
                    return true;
                }

                break;

            case 13:
                if (s.Equals("SemiCondensed", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = SemiCondensed;
                    return true;
                }

                if (s.Equals("ExtraExpanded", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = ExtraExpanded;
                    return true;
                }

                if (s.Equals("UltraExpanded", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = UltraExpanded;
                    return true;
                }

                break;

            case 14:
                if (s.Equals("UltraCondensed", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = UltraCondensed;
                    return true;
                }

                if (s.Equals("ExtraCondensed", StringComparison.OrdinalIgnoreCase))
                {
                    fontStretch = ExtraCondensed;
                    return true;
                }

                break;
        }

        if (int.TryParse(s, NumberStyles.Integer, provider, out var stretchValue))
        {
            fontStretch = FontStretch.FromOpenTypeStretch(stretchValue);
            return true;
        }

        return false;
    }

    internal static bool FontStretchToString(int stretch, out string convertedValue)
    {
        switch (stretch)
        {
            case 1:
                convertedValue = "UltraCondensed";
                return true;
            case 2:
                convertedValue = "ExtraCondensed";
                return true;
            case 3:
                convertedValue = "Condensed";
                return true;
            case 4:
                convertedValue = "SemiCondensed";
                return true;
            case 5:
                convertedValue = "Normal";
                return true;
            case 6:
                convertedValue = "SemiExpanded";
                return true;
            case 7:
                convertedValue = "Expanded";
                return true;
            case 8:
                convertedValue = "ExtraExpanded";
                return true;
            case 9:
                convertedValue = "UltraExpanded";
                return true;
        }

        convertedValue = null;
        return false;
    }
}