// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Grid length implementation
//
//              See spec at http://avalon/layout/Specs/Star%20LengthUnit.mht
//
//

using System.ComponentModel;
using System.Globalization;

namespace System.Windows;

// Note: Keep the GridUnitType enum in sync with the string representation 
//       of units (GridLengthConverter._unitString). 
public enum GridUnitType
{
    Auto = 0,
    Pixel,
    Star
}

[TypeConverter(typeof(GridLengthConverter))]
public struct GridLength : IEquatable<GridLength>
{
    public GridLength(double pixels)
        : this(pixels, GridUnitType.Pixel)
    {
    }

    public GridLength(double value, GridUnitType type)
    {
        if (double.IsNaN(value)) throw new ArgumentException(SR.Format(SR.InvalidCtorParameterNoNaN, "value"));
        if (double.IsInfinity(value))
            throw new ArgumentException(SR.Format(SR.InvalidCtorParameterNoInfinity, "value"));
        if (type is not GridUnitType.Auto
            and not GridUnitType.Pixel
            and not GridUnitType.Star)
            throw new ArgumentException(SR.Format(SR.InvalidCtorParameterUnknownGridUnitType, "type"));

        _unitValue = type == GridUnitType.Auto ? 0.0 : value;
        GridUnitType = type;
    }


    public static bool operator ==(GridLength gl1, GridLength gl2)
    {
        return gl1.GridUnitType == gl2.GridUnitType
               && gl1.Value == gl2.Value;
    }

    public static bool operator !=(GridLength gl1, GridLength gl2)
    {
        return gl1.GridUnitType != gl2.GridUnitType
               || gl1.Value != gl2.Value;
    }

    public override bool Equals(object oCompare)
    {
        if (oCompare is GridLength l) return this == l;

        return false;
    }

    public bool Equals(GridLength gridLength)
    {
        return this == gridLength;
    }

    public override int GetHashCode()
    {
        return (int)_unitValue + (int)GridUnitType;
    }

    public bool IsAbsolute => GridUnitType == GridUnitType.Pixel;

    public bool IsAuto => GridUnitType == GridUnitType.Auto;

    public bool IsStar => GridUnitType == GridUnitType.Star;

    public double Value => GridUnitType == GridUnitType.Auto ? 1.0 : _unitValue;

    public GridUnitType GridUnitType { get; }

    public override string ToString()
    {
        return GridLengthConverter.ToString(this, CultureInfo.InvariantCulture);
    }


    public static GridLength Auto { get; } = new(1.0, GridUnitType.Auto);


    private readonly double _unitValue; //  unit value storage

    //  static instance of Auto GridLength
}