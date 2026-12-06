// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Predefined FontStyle structures that correspond to common font styles. 
//

namespace System.Windows;

public static class FontStyles
{
    public static FontStyle Normal => new(0);

    public static FontStyle Oblique => new(1);

    public static FontStyle Italic => new(2);

    internal static bool FontStyleStringToKnownStyle(string s, IFormatProvider provider, ref FontStyle fontStyle)
    {
        if (s.Equals("Normal", StringComparison.OrdinalIgnoreCase))
        {
            fontStyle = Normal;
            return true;
        }

        if (s.Equals("Italic", StringComparison.OrdinalIgnoreCase))
        {
            fontStyle = Italic;
            return true;
        }

        if (s.Equals("Oblique", StringComparison.OrdinalIgnoreCase))
        {
            fontStyle = Oblique;
            return true;
        }

        return false;
    }
}