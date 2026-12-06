// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Resource key for a DataTemplate
//

namespace System.Windows;

public class DataTemplateKey : TemplateKey
{
    public DataTemplateKey()
        : base(TemplateType.DataTemplate)
    {
    }

    public DataTemplateKey(object dataType)
        : base(TemplateType.DataTemplate, dataType)
    {
    }
}