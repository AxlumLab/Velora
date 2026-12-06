// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      DataErrorValidationRule is used when a ValidationError is the result of
//      a data error in the source item itself (e.g. as exposed by IDataErrorInfo).
//

using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using MS.Internal;

namespace System.Windows.Controls;

public sealed class DataErrorValidationRule : ValidationRule
{
    internal static readonly DataErrorValidationRule Instance = new();

    public DataErrorValidationRule() : base(ValidationStep.UpdatedValue, true)
    {
    }

    public override ValidationResult Validate(object value, CultureInfo cultureInfo)
    {
        if (value is BindingGroup bindingGroup)
        {
            // in a BindingGroup, check the item-level IDataErrorInfo for each
            // source item in the group
            var items = bindingGroup.Items;
            for (var i = items.Count - 1; i >= 0; --i)
                if (items[i] is IDataErrorInfo idei)
                {
                    var error = idei.Error;
                    if (!string.IsNullOrEmpty(error)) return new ValidationResult(false, error);
                }
        }
        else if (value is BindingExpression bindingExpr)
        {
            // in a binding, check the error info for the binding's source
            // property
            var idei = bindingExpr.SourceItem as IDataErrorInfo;
            var name = idei != null ? bindingExpr.SourcePropertyName : null;

            if (!string.IsNullOrEmpty(name))
            {
                // get the data error information, if any, by calling idie[name].
                // We do this in a paranoid way, even though indexers with
                // string-valued arguments are not supposed to throw exceptions.

                string error;
                try
                {
                    error = idei[name];
                }
                catch (Exception ex)
                {
                    if (CriticalExceptions.IsCriticalApplicationException(ex))
                        throw;

                    error = null;

                    if (TraceData.IsEnabled)
                        TraceData.TraceAndNotify(TraceEventType.Error,
                            TraceData.DataErrorInfoFailed(
                                name,
                                idei.GetType().FullName,
                                ex.GetType().FullName,
                                ex.Message),
                            bindingExpr);
                }

                if (!string.IsNullOrEmpty(error)) return new ValidationResult(false, error);
            }
        }
        else
        {
            throw new InvalidOperationException(SR.Format(SR.ValidationRule_UnexpectedValue, this, value));
        }

        return ValidationResult.ValidResult;
    }
}