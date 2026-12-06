// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Predefined FontWeight structures that correspond to common font weights. 
//

using System.Globalization;

namespace System.Windows;

public static class FontWeights
{
    public static FontWeight Thin => new(100);

    public static FontWeight ExtraLight => new(200);

    public static FontWeight UltraLight => new(200);

    public static FontWeight Light => new(300);

    public static FontWeight Normal => new(400);

    public static FontWeight Regular => new(400);

    public static FontWeight Medium => new(500);

    public static FontWeight DemiBold => new(600);

    public static FontWeight SemiBold => new(600);

    public static FontWeight Bold => new(700);

    public static FontWeight ExtraBold => new(800);

    public static FontWeight UltraBold => new(800);

    public static FontWeight Black => new(900);

    public static FontWeight Heavy => new(900);

    public static FontWeight ExtraBlack => new(950);

    public static FontWeight UltraBlack => new(950);

    internal static bool FontWeightStringToKnownWeight(string s, IFormatProvider provider, ref FontWeight fontWeight)
    {
        switch (s.Length)
        {
            case 4:
                if (s.Equals("Bold", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Bold;
                    return true;
                }

                if (s.Equals("Thin", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Thin;
                    return true;
                }

                break;

            case 5:
                if (s.Equals("Black", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Black;
                    return true;
                }

                if (s.Equals("Light", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Light;
                    return true;
                }

                if (s.Equals("Heavy", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Heavy;
                    return true;
                }

                break;

            case 6:
                if (s.Equals("Normal", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Normal;
                    return true;
                }

                if (s.Equals("Medium", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Medium;
                    return true;
                }

                break;

            case 7:
                if (s.Equals("Regular", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = Regular;
                    return true;
                }

                break;

            case 8:
                if (s.Equals("SemiBold", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = SemiBold;
                    return true;
                }

                if (s.Equals("DemiBold", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = DemiBold;
                    return true;
                }

                break;

            case 9:
                if (s.Equals("ExtraBold", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = ExtraBold;
                    return true;
                }

                if (s.Equals("UltraBold", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = UltraBold;
                    return true;
                }

                break;

            case 10:
                if (s.Equals("ExtraLight", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = ExtraLight;
                    return true;
                }

                if (s.Equals("UltraLight", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = UltraLight;
                    return true;
                }

                if (s.Equals("ExtraBlack", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = ExtraBlack;
                    return true;
                }

                if (s.Equals("UltraBlack", StringComparison.OrdinalIgnoreCase))
                {
                    fontWeight = UltraBlack;
                    return true;
                }

                break;
        }

        if (int.TryParse(s, NumberStyles.Integer, provider, out var weightValue))
        {
            fontWeight = FontWeight.FromOpenTypeWeight(weightValue);
            return true;
        }

        return false;
    }

    internal static bool FontWeightToString(int weight, out string convertedValue)
    {
        switch (weight)
        {
            case 100:
                convertedValue = "Thin";
                return true;
            case 200:
                convertedValue = "ExtraLight";
                return true;
            case 300:
                convertedValue = "Light";
                return true;
            case 400:
                convertedValue = "Normal";
                return true;
            case 500:
                convertedValue = "Medium";
                return true;
            case 600:
                convertedValue = "SemiBold";
                return true;
            case 700:
                convertedValue = "Bold";
                return true;
            case 800:
                convertedValue = "ExtraBold";
                return true;
            case 900:
                convertedValue = "Black";
                return true;
            case 950:
                convertedValue = "ExtraBlack";
                return true;
        }

        convertedValue = null;
        return false;
    }
}