// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: StyleSelector allows the app writer to provide custom style selection logic.
//
// Specs:       Data Styling.mht
//

namespace System.Windows.Controls;

public class StyleSelector
{
    public virtual Style SelectStyle(object item, DependencyObject container)
    {
        return null;
    }
}