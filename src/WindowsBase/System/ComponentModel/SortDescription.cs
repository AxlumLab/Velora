// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.ComponentModel;

public struct SortDescription
{
    public SortDescription(string propertyName, ListSortDirection direction)
    {
        if (direction is not ListSortDirection.Ascending and not ListSortDirection.Descending)
            throw new InvalidEnumArgumentException("direction", (int)direction, typeof(ListSortDirection));

        _propertyName = propertyName;
        _direction = direction;
        IsSealed = false;
    }


    public string PropertyName
    {
        get => _propertyName;
        set
        {
            if (IsSealed)
                throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "SortDescription"));

            _propertyName = value;
        }
    }

    public ListSortDirection Direction
    {
        get => _direction;
        set
        {
            if (IsSealed)
                throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "SortDescription"));

            if (value is < ListSortDirection.Ascending or > ListSortDirection.Descending)
                throw new InvalidEnumArgumentException("value", (int)value, typeof(ListSortDirection));

            _direction = value;
        }
    }

    public bool IsSealed { get; private set; }


    public override bool Equals(object obj)
    {
        return obj is SortDescription ? this == (SortDescription)obj : false;
    }

    public static bool operator ==(SortDescription sd1, SortDescription sd2)
    {
        return sd1.PropertyName == sd2.PropertyName &&
               sd1.Direction == sd2.Direction;
    }

    public static bool operator !=(SortDescription sd1, SortDescription sd2)
    {
        return !(sd1 == sd2);
    }

    public override int GetHashCode()
    {
        var result = Direction.GetHashCode();
        if (PropertyName != null) result = unchecked(PropertyName.GetHashCode() + result);
        return result;
    }


    internal void Seal()
    {
        IsSealed = true;
    }


    private string _propertyName;
    private ListSortDirection _direction;
}