// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Controls;

public class ItemContainerTemplateKey : TemplateKey
{
    public ItemContainerTemplateKey()
        : base(TemplateType.TableTemplate) // This should be TemplateType.ItemContainerTemplate
    {
    }

    public ItemContainerTemplateKey(object dataType)
        : base(TemplateType.TableTemplate, dataType) // This should be TemplateType.ItemContainerTemplate
    {
    }
}