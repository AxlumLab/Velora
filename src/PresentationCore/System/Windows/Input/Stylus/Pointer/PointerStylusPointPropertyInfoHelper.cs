// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using MS.Win32.Pointer;

namespace System.Windows.Input.StylusPointer;

internal class PointerStylusPointPropertyInfoHelper
{
    private const byte HidExponentMask = 0xF;


    private static readonly Dictionary<byte, short> _hidExponentMap = new()
    {
        { 5, 5 },
        { 6, 6 },
        { 7, 7 },
        { 8, -8 },
        { 9, -7 },
        { 0xA, -6 },
        { 0xB, -5 },
        { 0xC, -4 },
        { 0xD, -3 },
        { 0xE, -2 },
        { 0xF, -1 }
    };


    internal static StylusPointPropertyInfo CreatePropertyInfo(UnsafeNativeMethods.POINTER_DEVICE_PROPERTY prop)
    {
        StylusPointPropertyInfo result = null;

        // Get the mapped GUID for the HID usages
        var propGuid =
            StylusPointPropertyIds.GetKnownGuid(
                (StylusPointPropertyIds.HidUsagePage)prop.usagePageId,
                (StylusPointPropertyIds.HidUsage)prop.usageId);

        if (propGuid != Guid.Empty)
        {
            StylusPointProperty stylusProp = new(propGuid, StylusPointPropertyIds.IsKnownButton(propGuid));

            // Set Units
            var unit = StylusPointPropertyUnitHelper.FromPointerUnit(prop.unit);

            // If the parsed unit is invalid, set the default
            if (!unit.HasValue)
                unit = StylusPointPropertyInfoDefaults.GetStylusPointPropertyInfoDefault(stylusProp).Unit;

            // Set to default resolution
            var resolution = StylusPointPropertyInfoDefaults.GetStylusPointPropertyInfoDefault(stylusProp).Resolution;


            if (_hidExponentMap.TryGetValue((byte)(prop.unitExponent & HidExponentMask), out var mappedExponent))
            {
                var exponent = (float)Math.Pow(10, mappedExponent);

                // Guard against divide by zero or negative resolution
                if (prop.physicalMax - prop.physicalMin > 0)
                    // Calculated resolution is a scaling factor from logical units into the physical space
                    // at the given exponentiation.
                    resolution =
                        (prop.logicalMax - prop.logicalMin) / ((prop.physicalMax - prop.physicalMin) * exponent);
            }

            result = new StylusPointPropertyInfo(
                stylusProp,
                prop.logicalMin,
                prop.logicalMax,
                unit.Value,
                resolution);
        }

        return result;
    }
}