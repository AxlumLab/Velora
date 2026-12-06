// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

internal static class StylusPointPropertyInfoDefaults
{
    internal static readonly StylusPointPropertyInfo X =
        new(StylusPointProperties.X,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.Centimeters,
            1000.0f);

    internal static readonly StylusPointPropertyInfo Y =
        new(StylusPointProperties.Y,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.Centimeters,
            1000.0f);

    internal static readonly StylusPointPropertyInfo Z =
        new(StylusPointProperties.Z,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.Centimeters,
            1000.0f);

    internal static readonly StylusPointPropertyInfo Width =
        new(StylusPointProperties.Width,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.Centimeters,
            1000.0f);

    internal static readonly StylusPointPropertyInfo Height =
        new(StylusPointProperties.Height,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.Centimeters,
            1000.0f);

    internal static readonly StylusPointPropertyInfo SystemTouch =
        new(StylusPointProperties.SystemTouch,
            0,
            1,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo PacketStatus =
        new(StylusPointProperties.PacketStatus,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo SerialNumber =
        new(StylusPointProperties.SerialNumber,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo NormalPressure =
        new(StylusPointProperties.NormalPressure,
            0,
            1023,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo TangentPressure =
        new(StylusPointProperties.TangentPressure,
            0,
            1023,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo ButtonPressure =
        new(StylusPointProperties.ButtonPressure,
            0,
            1023,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo XTiltOrientation =
        new(StylusPointProperties.XTiltOrientation,
            0,
            3600,
            StylusPointPropertyUnit.Degrees,
            10.0f);

    internal static readonly StylusPointPropertyInfo YTiltOrientation =
        new(StylusPointProperties.YTiltOrientation,
            0,
            3600,
            StylusPointPropertyUnit.Degrees,
            10.0f);

    internal static readonly StylusPointPropertyInfo AzimuthOrientation =
        new(StylusPointProperties.AzimuthOrientation,
            0,
            3600,
            StylusPointPropertyUnit.Degrees,
            10.0f);

    internal static readonly StylusPointPropertyInfo AltitudeOrientation =
        new(StylusPointProperties.AltitudeOrientation,
            -900,
            900,
            StylusPointPropertyUnit.Degrees,
            10.0f);

    internal static readonly StylusPointPropertyInfo TwistOrientation =
        new(StylusPointProperties.TwistOrientation,
            0,
            3600,
            StylusPointPropertyUnit.Degrees,
            10.0f);

    internal static readonly StylusPointPropertyInfo PitchRotation =
        new(StylusPointProperties.PitchRotation,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo RollRotation =
        new(StylusPointProperties.RollRotation,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo YawRotation =
        new(StylusPointProperties.YawRotation,
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo TipButton =
        new(StylusPointProperties.TipButton,
            0,
            1,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo BarrelButton =
        new(StylusPointProperties.BarrelButton,
            0,
            1,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo SecondaryTipButton =
        new(StylusPointProperties.SecondaryTipButton,
            0,
            1,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static readonly StylusPointPropertyInfo DefaultValue =
        new(new StylusPointProperty(Guid.NewGuid(), false),
            int.MinValue,
            int.MaxValue,
            StylusPointPropertyUnit.None,
            1.0F);

    internal static readonly StylusPointPropertyInfo DefaultButton =
        new(new StylusPointProperty(Guid.NewGuid(), true),
            0,
            1,
            StylusPointPropertyUnit.None,
            1.0f);

    internal static StylusPointPropertyInfo GetStylusPointPropertyInfoDefault(StylusPointProperty stylusPointProperty)
    {
        if (stylusPointProperty.Id == StylusPointPropertyIds.X) return X;
        if (stylusPointProperty.Id == StylusPointPropertyIds.Y) return Y;
        if (stylusPointProperty.Id == StylusPointPropertyIds.Z) return Z;
        if (stylusPointProperty.Id == StylusPointPropertyIds.Width) return Width;
        if (stylusPointProperty.Id == StylusPointPropertyIds.Height) return Height;
        if (stylusPointProperty.Id == StylusPointPropertyIds.SystemTouch) return SystemTouch;
        if (stylusPointProperty.Id == StylusPointPropertyIds.PacketStatus) return PacketStatus;
        if (stylusPointProperty.Id == StylusPointPropertyIds.SerialNumber) return SerialNumber;
        if (stylusPointProperty.Id == StylusPointPropertyIds.NormalPressure) return NormalPressure;
        if (stylusPointProperty.Id == StylusPointPropertyIds.TangentPressure) return TangentPressure;
        if (stylusPointProperty.Id == StylusPointPropertyIds.ButtonPressure) return ButtonPressure;
        if (stylusPointProperty.Id == StylusPointPropertyIds.XTiltOrientation) return XTiltOrientation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.YTiltOrientation) return YTiltOrientation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.AzimuthOrientation) return AzimuthOrientation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.AltitudeOrientation) return AltitudeOrientation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.TwistOrientation) return TwistOrientation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.PitchRotation) return PitchRotation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.RollRotation) return RollRotation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.YawRotation) return YawRotation;
        if (stylusPointProperty.Id == StylusPointPropertyIds.TipButton) return TipButton;
        if (stylusPointProperty.Id == StylusPointPropertyIds.BarrelButton) return BarrelButton;
        if (stylusPointProperty.Id == StylusPointPropertyIds.SecondaryTipButton) return SecondaryTipButton;

        //
        // return a default
        //
        if (stylusPointProperty.IsButton) return DefaultButton;
        return DefaultValue;
    }
}