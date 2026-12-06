// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Controls;

[TypeConverter(typeof(DataGridLengthConverter))]
public struct DataGridLength : IEquatable<DataGridLength>
{
    public DataGridLength(double pixels)
        : this(pixels, DataGridLengthUnitType.Pixel)
    {
    }

    public DataGridLength(double value, DataGridLengthUnitType type)
        : this(value, type, type == DataGridLengthUnitType.Pixel ? value : double.NaN,
            type == DataGridLengthUnitType.Pixel ? value : double.NaN)
    {
    }

    public DataGridLength(double value, DataGridLengthUnitType type, double desiredValue, double displayValue)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ArgumentException(
                SR.DataGridLength_Infinity,
                nameof(value));

        if (type is not DataGridLengthUnitType.Auto and
            not DataGridLengthUnitType.Pixel and
            not DataGridLengthUnitType.Star and
            not DataGridLengthUnitType.SizeToCells and
            not DataGridLengthUnitType.SizeToHeader)
            throw new ArgumentException(
                SR.DataGridLength_InvalidType,
                nameof(type));

        if (double.IsInfinity(desiredValue))
            throw new ArgumentException(
                SR.DataGridLength_Infinity,
                nameof(desiredValue));

        if (double.IsInfinity(displayValue))
            throw new ArgumentException(
                SR.DataGridLength_Infinity,
                nameof(displayValue));

        _unitValue = type == DataGridLengthUnitType.Auto ? AutoValue : value;
        UnitType = type;

        DesiredValue = desiredValue;
        DisplayValue = displayValue;
    }


    public static bool operator ==(DataGridLength gl1, DataGridLength gl2)
    {
        return gl1.UnitType == gl2.UnitType
               && gl1.Value == gl2.Value
               && (gl1.DesiredValue == gl2.DesiredValue ||
                   (double.IsNaN(gl1.DesiredValue) && double.IsNaN(gl2.DesiredValue)))
               && (gl1.DisplayValue == gl2.DisplayValue ||
                   (double.IsNaN(gl1.DisplayValue) && double.IsNaN(gl2.DisplayValue)));
    }

    public static bool operator !=(DataGridLength gl1, DataGridLength gl2)
    {
        return gl1.UnitType != gl2.UnitType
               || gl1.Value != gl2.Value
               || (gl1.DesiredValue != gl2.DesiredValue &&
                   !(double.IsNaN(gl1.DesiredValue) && double.IsNaN(gl2.DesiredValue)))
               || (gl1.DisplayValue != gl2.DisplayValue &&
                   !(double.IsNaN(gl1.DisplayValue) && double.IsNaN(gl2.DisplayValue)));
    }

    public override bool Equals(object obj)
    {
        if (obj is DataGridLength l) return this == l;

        return false;
    }

    public bool Equals(DataGridLength other)
    {
        return this == other;
    }

    public override int GetHashCode()
    {
        return (int)_unitValue + (int)UnitType + (int)DesiredValue + (int)DisplayValue;
    }

    public bool IsAbsolute => UnitType == DataGridLengthUnitType.Pixel;

    public bool IsAuto => UnitType == DataGridLengthUnitType.Auto;

    public bool IsStar => UnitType == DataGridLengthUnitType.Star;

    public bool IsSizeToCells => UnitType == DataGridLengthUnitType.SizeToCells;

    public bool IsSizeToHeader => UnitType == DataGridLengthUnitType.SizeToHeader;

    public double Value => UnitType == DataGridLengthUnitType.Auto ? AutoValue : _unitValue;

    public DataGridLengthUnitType UnitType { get; }

    public double DesiredValue { get; }

    public double DisplayValue { get; }

    public override string ToString()
    {
        return DataGridLengthConverter.ConvertToString(this, CultureInfo.InvariantCulture);
    }


    public static DataGridLength Auto { get; } = new(AutoValue, DataGridLengthUnitType.Auto, 0d, 0d);

    public static DataGridLength SizeToCells { get; } = new(AutoValue, DataGridLengthUnitType.SizeToCells, 0d, 0d);

    public static DataGridLength SizeToHeader { get; } = new(AutoValue, DataGridLengthUnitType.SizeToHeader, 0d, 0d);


    public static implicit operator DataGridLength(double value)
    {
        return new DataGridLength(value);
    }


    private readonly double _unitValue; // unit value storage

    private const double AutoValue = 1.0;

    // static instance of Auto DataGridLength
}