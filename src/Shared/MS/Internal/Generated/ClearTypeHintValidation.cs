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
    public static bool IsClearTypeHintValid(object valueObject)
    {
        var value = (ClearTypeHint)valueObject;

        return value is ClearTypeHint.Auto or
            ClearTypeHint.Enabled;
    }
}