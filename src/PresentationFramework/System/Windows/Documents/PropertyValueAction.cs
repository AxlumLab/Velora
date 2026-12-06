// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: PropertyValueAction is used in TextRange.ApplyPopertyValue method
//              for defining a way how to apply the value of a property.
//

namespace System.Windows.Documents;

internal enum PropertyValueAction
{
    SetValue,

    IncreaseByAbsoluteValue,

    DecreaseByAbsoluteValue,

    IncreaseByPercentageValue,

    DecreaseByPercentageValue
}