// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public enum StylusPointPropertyUnit
{
    None = 0,
    Inches = 1,
    Centimeters = 2,
    Degrees = 3,
    Radians = 4,
    Seconds = 5,
    Pounds = 6,
    Grams = 7
}

internal static class StylusPointPropertyUnitHelper
{
    private const uint UNIT_MASK = 0x000F;


    private static readonly Dictionary<uint, StylusPointPropertyUnit> _pointerUnitMap = new()
    {
        { 1, StylusPointPropertyUnit.Centimeters },
        { 2, StylusPointPropertyUnit.Radians },
        { 3, StylusPointPropertyUnit.Inches },
        { 4, StylusPointPropertyUnit.Degrees }
    };


    internal static StylusPointPropertyUnit? FromPointerUnit(uint pointerUnit)
    {
        var unit = StylusPointPropertyUnit.None;

        _pointerUnitMap.TryGetValue(pointerUnit & UNIT_MASK, out unit);

        return IsDefined(unit) ? unit : null;
    }

    internal static bool IsDefined(StylusPointPropertyUnit unit)
    {
        if (unit is >= StylusPointPropertyUnit.None and <= StylusPointPropertyUnit.Grams) return true;
        return false;
    }
}