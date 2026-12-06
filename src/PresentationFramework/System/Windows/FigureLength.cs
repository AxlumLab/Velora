// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Figure length implementation
//
//
//

using System.ComponentModel;
using System.Globalization;
using MS.Internal.PtsHost.UnsafeNativeMethods;

// PTS restrictions

namespace System.Windows;

public enum FigureUnitType
{
    Auto = 0,
    Pixel,
    Column,

    Content,

    Page
}

[TypeConverter(typeof(FigureLengthConverter))]
public struct FigureLength : IEquatable<FigureLength>
{
    public FigureLength(double pixels)
        : this(pixels, FigureUnitType.Pixel)
    {
    }

    public FigureLength(double value, FigureUnitType type)
    {
        double maxColumns = PTS.Restrictions.tscColumnRestriction;
        double maxPixel = Math.Min(1000000, PTS.MaxPageSize);

        if (double.IsNaN(value)) throw new ArgumentException(SR.Format(SR.InvalidCtorParameterNoNaN, "value"));
        if (double.IsInfinity(value))
            throw new ArgumentException(SR.Format(SR.InvalidCtorParameterNoInfinity, "value"));
        if (value < 0.0) throw new ArgumentOutOfRangeException(SR.Format(SR.InvalidCtorParameterNoNegative, "value"));
        if (type is not FigureUnitType.Auto
            and not FigureUnitType.Pixel
            and not FigureUnitType.Column
            and not FigureUnitType.Content
            and not FigureUnitType.Page)
            throw new ArgumentException(SR.Format(SR.InvalidCtorParameterUnknownFigureUnitType, "type"));
        if (type is FigureUnitType.Content or FigureUnitType.Page)
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 1.0);

        if (type == FigureUnitType.Column) ArgumentOutOfRangeException.ThrowIfGreaterThan(value, maxColumns);

        if (type == FigureUnitType.Pixel) ArgumentOutOfRangeException.ThrowIfGreaterThan(value, maxPixel);

        _unitValue = type == FigureUnitType.Auto ? 0.0 : value;
        FigureUnitType = type;
    }


    public static bool operator ==(FigureLength fl1, FigureLength fl2)
    {
        return fl1.FigureUnitType == fl2.FigureUnitType
               && fl1.Value == fl2.Value;
    }

    public static bool operator !=(FigureLength fl1, FigureLength fl2)
    {
        return fl1.FigureUnitType != fl2.FigureUnitType
               || fl1.Value != fl2.Value;
    }

    public override bool Equals(object oCompare)
    {
        if (oCompare is FigureLength l) return this == l;

        return false;
    }

    public bool Equals(FigureLength figureLength)
    {
        return this == figureLength;
    }

    public override int GetHashCode()
    {
        return (int)_unitValue + (int)FigureUnitType;
    }

    public bool IsAbsolute => FigureUnitType == FigureUnitType.Pixel;

    public bool IsAuto => FigureUnitType == FigureUnitType.Auto;

    public bool IsColumn => FigureUnitType == FigureUnitType.Column;

    public bool IsContent => FigureUnitType == FigureUnitType.Content;

    public bool IsPage => FigureUnitType == FigureUnitType.Page;

    public double Value => FigureUnitType == FigureUnitType.Auto ? 1.0 : _unitValue;

    public FigureUnitType FigureUnitType { get; }

    public override string ToString()
    {
        return FigureLengthConverter.ToString(this, CultureInfo.InvariantCulture);
    }


    private readonly double _unitValue; //  unit value storage
}