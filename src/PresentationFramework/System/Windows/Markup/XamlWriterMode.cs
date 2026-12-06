// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   Xaml Writer Modes for values that are of type Expression.
//

namespace System.Windows.Markup;

public enum XamlWriterMode
{
    Expression,

    Value

    // NOTE: if you add or remove any values in this enum, be sure to update XamlDesignerSerializationManager.IsValidSerializationMode()
}