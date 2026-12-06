// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      ConversionValidationRule is used when a ValidationError is the result of
//      conversion failure, as there is no actual ValidationRule.
//

using System.Globalization;

namespace System.Windows.Controls;

internal sealed class ConversionValidationRule : ValidationRule
{
    internal static readonly ConversionValidationRule Instance = new();

    internal ConversionValidationRule() : base(ValidationStep.ConvertedProposedValue, false)
    {
    }

    public override ValidationResult Validate(object value, CultureInfo cultureInfo)
    {
        return ValidationResult.ValidResult;
    }
}