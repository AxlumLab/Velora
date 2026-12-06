// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//


namespace System.Windows.Media;

internal static partial class ValidateEnums
{
    public static bool IsTileModeValid(object valueObject)
    {
        var value = (TileMode)valueObject;

        return value is TileMode.None or
            TileMode.Tile or
            TileMode.FlipX or
            TileMode.FlipY or
            TileMode.FlipXY;
    }
}