// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      ValidationRule is a member of ValidationRules Collection.
//      ValidationRulesCollection is a collection of ValidationRule
//      instances on either a Binding or a MultiBinding.  Each of the ValidationRules'
//      Validate is checked for validity on update
//
//
// See specs at Validation.mht
//

using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls;

public abstract class ValidationRule
{
    // the step defaults to RawProposedValue for compat with WPF 3.0/3.5.
    // A more useful default would be ConvertedProposedValue.  Usually people
    // want to validate the value about to be set into the source property,
    // not the UI representation of that value.
    protected ValidationRule() : this(ValidationStep.RawProposedValue, false)
    {
    }

    protected ValidationRule(ValidationStep validationStep, bool validatesOnTargetUpdated)
    {
        ValidationStep = validationStep;
        ValidatesOnTargetUpdated = validatesOnTargetUpdated;
    }

    public ValidationStep ValidationStep { get; set; }

    public bool ValidatesOnTargetUpdated { get; set; }

    public abstract ValidationResult Validate(object value, CultureInfo cultureInfo);

    public virtual ValidationResult Validate(object value, CultureInfo cultureInfo, BindingExpressionBase owner)
    {
        switch (ValidationStep)
        {
            case ValidationStep.UpdatedValue:
            case ValidationStep.CommittedValue:
                value = owner;
                break;
        }

        return Validate(value, cultureInfo);
    }

    public virtual ValidationResult Validate(object value, CultureInfo cultureInfo, BindingGroup owner)
    {
        return Validate(owner, cultureInfo);
    }
}