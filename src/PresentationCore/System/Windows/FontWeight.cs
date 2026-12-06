// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: FontWeight structure. 
//


using System.ComponentModel;

namespace System.Windows;

[TypeConverter(typeof(FontWeightConverter))]
[Localizability(LocalizationCategory.None)]
public struct FontWeight : IFormattable
{
    internal FontWeight(int weight)
    {
        Debug.Assert(weight is >= 1 and <= 999);

        // We want the default zero value of new FontWeight() to correspond to FontWeights.Normal.
        // Therefore, the _weight value is shifted by 400 relative to the OpenType weight value.
        _weight = weight - 400;
    }

    // Important note: when changing this method signature please make sure to update FontWeightConverter accordingly.
    public static FontWeight FromOpenTypeWeight(int weightValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(weightValue, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(weightValue, 999);
        return new FontWeight(weightValue);
    }

    // Important note: when changing this method signature please make sure to update FontWeightConverter accordingly.
    public int ToOpenTypeWeight()
    {
        return RealWeight;
    }

    public static int Compare(FontWeight left, FontWeight right)
    {
        return left._weight - right._weight;
    }

    public static bool operator <(FontWeight left, FontWeight right)
    {
        return Compare(left, right) < 0;
    }

    public static bool operator <=(FontWeight left, FontWeight right)
    {
        return Compare(left, right) <= 0;
    }

    public static bool operator >(FontWeight left, FontWeight right)
    {
        return Compare(left, right) > 0;
    }

    public static bool operator >=(FontWeight left, FontWeight right)
    {
        return Compare(left, right) >= 0;
    }

    public static bool operator ==(FontWeight left, FontWeight right)
    {
        return Compare(left, right) == 0;
    }

    public static bool operator !=(FontWeight left, FontWeight right)
    {
        return !(left == right);
    }

    public bool Equals(FontWeight obj)
    {
        return this == obj;
    }

    public override bool Equals(object obj)
    {
        if (obj is not FontWeight)
            return false;
        return this == (FontWeight)obj;
    }

    public override int GetHashCode()
    {
        return RealWeight;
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
        if (!FontWeights.FontWeightToString(RealWeight, out var convertedValue))
            // This can happen if _weight value is not a multiple of 100.
            return RealWeight.ToString(provider);
        return convertedValue;
    }

    private int RealWeight => _weight + 400;

    private readonly int _weight;
}