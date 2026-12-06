// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

public class StylusPointPropertyInfo : StylusPointProperty
{
    public StylusPointPropertyInfo(StylusPointProperty stylusPointProperty)
        : base(stylusPointProperty) //base checks for null
    {
        var info =
            StylusPointPropertyInfoDefaults.GetStylusPointPropertyInfoDefault(stylusPointProperty);
        Minimum = info.Minimum;
        Maximum = info.Maximum;
        Resolution = info.Resolution;
        Unit = info.Unit;
    }

    public StylusPointPropertyInfo(StylusPointProperty stylusPointProperty, int minimum, int maximum,
        StylusPointPropertyUnit unit, float resolution)
        : base(stylusPointProperty) //base checks for null
    {
        // validate unit
        if (!StylusPointPropertyUnitHelper.IsDefined(unit))
            throw new InvalidEnumArgumentException("unit", (int)unit, typeof(StylusPointPropertyUnit));

        // validate min/max
        if (maximum < minimum) throw new ArgumentException(SR.Stylus_InvalidMax, nameof(maximum));

        // validate resolution
        if (resolution < 0.0f)
            throw new ArgumentException(SR.InvalidStylusPointPropertyInfoResolution, nameof(resolution));

        Minimum = minimum;
        Maximum = maximum;
        Resolution = resolution;
        Unit = unit;
    }

    public int Minimum { get; }

    public int Maximum { get; }

    public float Resolution { get; internal set; }

    public StylusPointPropertyUnit Unit { get; }

    internal static bool AreCompatible(StylusPointPropertyInfo stylusPointPropertyInfo1,
        StylusPointPropertyInfo stylusPointPropertyInfo2)
    {
        if (stylusPointPropertyInfo1 == null || stylusPointPropertyInfo2 == null)
            throw new ArgumentNullException("stylusPointPropertyInfo");

        Debug.Assert(stylusPointPropertyInfo1.Id != StylusPointPropertyIds.X &&
                     stylusPointPropertyInfo1.Id != StylusPointPropertyIds.Y &&
                     stylusPointPropertyInfo2.Id != StylusPointPropertyIds.X &&
                     stylusPointPropertyInfo2.Id != StylusPointPropertyIds.Y,
            "Why are you checking X, Y for compatibility?  They're always compatible");
        //
        // we only take ID and IsButton into account, we don't take metrics into account
        //
        return stylusPointPropertyInfo1.Id == stylusPointPropertyInfo2.Id &&
               stylusPointPropertyInfo1.IsButton == stylusPointPropertyInfo2.IsButton;
    }
}