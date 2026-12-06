// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Ink;

[Flags]
internal enum DrawingFlags
{
    Polyline = 0x00000000,
    FitToCurve = 0x00000001,
    SubtractiveTransparency = 0x00000002,
    IgnorePressure = 0x00000004,
    AntiAliased = 0x00000010,
    IgnoreRotation = 0x00000020,
    IgnoreAngle = 0x00000040
}