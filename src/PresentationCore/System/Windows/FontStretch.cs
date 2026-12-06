// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: FontStretch structure. 
//

using System.ComponentModel;
using MS.Internal;

namespace System.Windows;

[TypeConverter(typeof(FontStretchConverter))]
[Localizability(LocalizationCategory.None)]
public struct FontStretch : IFormattable
{
    internal FontStretch(int stretch)
    {
        Debug.Assert(stretch is >= 1 and <= 9);

        // We want the default zero value of new FontStretch() to correspond to FontStretches.Normal.
        // Therefore, the _stretch value is shifted by 5 relative to the OpenType stretch value.
        _stretch = stretch - 5;
    }

    // Important note: when changing this method signature please make sure to update FontStretchConverter accordingly.
    public static FontStretch FromOpenTypeStretch(int stretchValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stretchValue, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stretchValue, 9);
        return new FontStretch(stretchValue);
    }

    // Important note: when changing this method signature please make sure to update FontStretchConverter accordingly.
    public int ToOpenTypeStretch()
    {
        Debug.Assert(RealStretch is >= 1 and <= 9);
        return RealStretch;
    }

    public static int Compare(FontStretch left, FontStretch right)
    {
        return left._stretch - right._stretch;
    }

    public static bool operator <(FontStretch left, FontStretch right)
    {
        return Compare(left, right) < 0;
    }

    public static bool operator <=(FontStretch left, FontStretch right)
    {
        return Compare(left, right) <= 0;
    }

    public static bool operator >(FontStretch left, FontStretch right)
    {
        return Compare(left, right) > 0;
    }

    public static bool operator >=(FontStretch left, FontStretch right)
    {
        return Compare(left, right) >= 0;
    }

    public static bool operator ==(FontStretch left, FontStretch right)
    {
        return Compare(left, right) == 0;
    }

    public static bool operator !=(FontStretch left, FontStretch right)
    {
        return !(left == right);
    }

    public bool Equals(FontStretch obj)
    {
        return this == obj;
    }

    public override bool Equals(object obj)
    {
        if (obj is not FontStretch)
            return false;
        return this == (FontStretch)obj;
    }

    public override int GetHashCode()
    {
        return RealStretch;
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

    private string ConvertToString(string format, IFormatProvider provider)
    {
        if (!FontStretches.FontStretchToString(RealStretch, out var convertedValue))
            // This can happen only if _stretch member is corrupted.
            Invariant.Assert(false);
        return convertedValue;
    }

    private int RealStretch => _stretch + 5;

    private readonly int _stretch;
}