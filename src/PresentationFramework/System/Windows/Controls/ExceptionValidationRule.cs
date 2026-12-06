// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description:
//      ExceptionValidationRule is used when a ValidationError is the result of an Exception as
//      there is no actual ValidationRule.
//
//
// See specs at Validation.mht
//

using System.Globalization;

namespace System.Windows.Controls;

public sealed class ExceptionValidationRule : ValidationRule
{
    internal static readonly ExceptionValidationRule Instance = new();

    public override ValidationResult Validate(object value, CultureInfo cultureInfo)
    {
        return ValidationResult.ValidResult;
    }
}