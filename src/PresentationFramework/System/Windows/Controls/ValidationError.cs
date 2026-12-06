// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//      An error in validation -- either created by an ValidationRule
//      or explicitly through MarkInvalid on BindingExpression or MultiBindingExpression.
//
// See specs at Validation.mht
//

namespace System.Windows.Controls;

public class ValidationError
{
    public ValidationError(ValidationRule ruleInError, object bindingInError, object errorContent, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(ruleInError);
        ArgumentNullException.ThrowIfNull(bindingInError);

        RuleInError = ruleInError;
        BindingInError = bindingInError;
        ErrorContent = errorContent;
        Exception = exception;
    }

    public ValidationError(ValidationRule ruleInError, object bindingInError) : this(ruleInError, bindingInError, null,
        null)
    {
    }

    public ValidationRule RuleInError { get; set; }

    public object ErrorContent { get; set; }

    public Exception Exception { get; set; }

    public object BindingInError { get; }
}