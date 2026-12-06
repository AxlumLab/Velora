// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DataTemplateSelector allows the app writer to provide custom template selection logic.
//
// Specs:      Styling Revisited.doc
//

namespace System.Windows.Controls;

public class DataTemplateSelector
{
    public virtual DataTemplate SelectTemplate(object item, DependencyObject container)
    {
        return null;
    }
}