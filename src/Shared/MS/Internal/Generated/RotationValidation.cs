// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//


namespace System.Windows.Media.Imaging;

internal static class ValidateEnums
{
    public static bool IsRotationValid(object valueObject)
    {
        var value = (Rotation)valueObject;

        return value is Rotation.Rotate0 or
            Rotation.Rotate90 or
            Rotation.Rotate180 or
            Rotation.Rotate270;
    }
}