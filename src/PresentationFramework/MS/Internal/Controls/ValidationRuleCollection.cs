// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//     ValidationRulesCollection is a collection of ValidationRule
//     instances on either a Binding or a MultiBinding.  Each of the rules
//     is checked for validity on update
//
// See specs at Specs/Validation.mht
//


using System.Collections.ObjectModel;
using System.Windows.Controls;

namespace MS.Internal.Controls;

internal class ValidationRuleCollection : Collection<ValidationRule>
{
    protected override void InsertItem(int index, ValidationRule item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
    }

    protected override void SetItem(int index, ValidationRule item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.SetItem(index, item);
    }
}