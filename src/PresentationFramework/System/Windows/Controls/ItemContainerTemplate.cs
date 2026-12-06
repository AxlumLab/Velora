// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Markup;

namespace System.Windows.Controls;

[DictionaryKeyProperty("ItemContainerTemplateKey")]
public class ItemContainerTemplate : DataTemplate
{
    public object ItemContainerTemplateKey => DataType != null ? new ItemContainerTemplateKey(DataType) : null;
}