// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//


namespace System.Windows.Media.Effects;

internal static partial class ValidateEnums
{
    public static bool IsEdgeProfileValid(object valueObject)
    {
        var value = (EdgeProfile)valueObject;

        return value is EdgeProfile.Linear or
            EdgeProfile.CurvedIn or
            EdgeProfile.CurvedOut or
            EdgeProfile.BulgedUp;
    }
}