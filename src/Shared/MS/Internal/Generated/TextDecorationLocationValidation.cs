// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//


namespace System.Windows;

internal static partial class ValidateEnums
{
    public static bool IsTextDecorationLocationValid(object valueObject)
    {
        var value = (TextDecorationLocation)valueObject;

        return value is TextDecorationLocation.Underline or
            TextDecorationLocation.OverLine or
            TextDecorationLocation.Strikethrough or
            TextDecorationLocation.Baseline;
    }
}