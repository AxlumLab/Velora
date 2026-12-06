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
    public static bool IsBitmapScalingModeValid(object valueObject)
    {
        var value = (BitmapScalingMode)valueObject;

        return value is BitmapScalingMode.Unspecified or
            BitmapScalingMode.LowQuality or
            BitmapScalingMode.HighQuality or
            BitmapScalingMode.Linear or
            BitmapScalingMode.Fant or
            BitmapScalingMode.NearestNeighbor;
    }
}