// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: FontStyle structure. 


using System.ComponentModel;

namespace System.Windows;

[TypeConverter(typeof(FontStyleConverter))]
[Localizability(LocalizationCategory.None)]
public struct FontStyle : IFormattable
{
    internal FontStyle(int style)
    {
        Debug.Assert(style is >= 0 and <= 2);

        _style = style;
    }

    public static bool operator ==(FontStyle left, FontStyle right)
    {
        return left._style == right._style;
    }

    public static bool operator !=(FontStyle left, FontStyle right)
    {
        return !(left == right);
    }

    public bool Equals(FontStyle obj)
    {
        return this == obj;
    }

    public override bool Equals(object obj)
    {
        if (obj is not FontStyle)
            return false;
        return this == (FontStyle)obj;
    }

    public override int GetHashCode()
    {
        return _style;
    }

    public override string ToString()
    {
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null, null);
    }

    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }

    internal int GetStyleForInternalConstruction()
    {
        Debug.Assert(_style is >= 0 and <= 2);
        return _style;
    }

    private string ConvertToString(string format, IFormatProvider provider)
    {
        if (_style == 0)
            return "Normal";
        if (_style == 1)
            return "Oblique";
        Debug.Assert(_style == 2);
        return "Italic";
    }

    private readonly int _style;
}