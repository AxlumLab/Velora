// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public static class StylusPointProperties
{
    public static readonly StylusPointProperty X =
        new(StylusPointPropertyIds.X, false);

    public static readonly StylusPointProperty Y =
        new(StylusPointPropertyIds.Y, false);

    public static readonly StylusPointProperty Z =
        new(StylusPointPropertyIds.Z, false);

    public static readonly StylusPointProperty Width =
        new(StylusPointPropertyIds.Width, false);

    public static readonly StylusPointProperty Height =
        new(StylusPointPropertyIds.Height, false);

    public static readonly StylusPointProperty SystemTouch =
        new(StylusPointPropertyIds.SystemTouch, false);

    public static readonly StylusPointProperty PacketStatus =
        new(StylusPointPropertyIds.PacketStatus, false);

    public static readonly StylusPointProperty SerialNumber =
        new(StylusPointPropertyIds.SerialNumber, false);

    public static readonly StylusPointProperty NormalPressure =
        new(StylusPointPropertyIds.NormalPressure, false);

    public static readonly StylusPointProperty TangentPressure =
        new(StylusPointPropertyIds.TangentPressure, false);

    public static readonly StylusPointProperty ButtonPressure =
        new(StylusPointPropertyIds.ButtonPressure, false);

    public static readonly StylusPointProperty XTiltOrientation =
        new(StylusPointPropertyIds.XTiltOrientation, false);

    public static readonly StylusPointProperty YTiltOrientation =
        new(StylusPointPropertyIds.YTiltOrientation, false);

    public static readonly StylusPointProperty AzimuthOrientation =
        new(StylusPointPropertyIds.AzimuthOrientation, false);

    public static readonly StylusPointProperty AltitudeOrientation =
        new(StylusPointPropertyIds.AltitudeOrientation, false);

    public static readonly StylusPointProperty TwistOrientation =
        new(StylusPointPropertyIds.TwistOrientation, false);

    public static readonly StylusPointProperty PitchRotation =
        new(StylusPointPropertyIds.PitchRotation, false);

    public static readonly StylusPointProperty RollRotation =
        new(StylusPointPropertyIds.RollRotation, false);

    public static readonly StylusPointProperty YawRotation =
        new(StylusPointPropertyIds.YawRotation, false);

    public static readonly StylusPointProperty TipButton =
        new(StylusPointPropertyIds.TipButton, true);

    public static readonly StylusPointProperty BarrelButton =
        new(StylusPointPropertyIds.BarrelButton, true);

    public static readonly StylusPointProperty SecondaryTipButton =
        new(StylusPointPropertyIds.SecondaryTipButton, true);
}