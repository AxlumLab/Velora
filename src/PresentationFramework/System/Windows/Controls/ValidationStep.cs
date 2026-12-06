// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Enum describing the different steps in the validation process.
//

// doc comments

namespace System.Windows.Controls;

public enum ValidationStep
{
    RawProposedValue,
    ConvertedProposedValue,
    UpdatedValue,
    CommittedValue
}