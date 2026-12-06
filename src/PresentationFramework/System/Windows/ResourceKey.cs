// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* Base class for various types of key objects to use in resource dictionaries.
*
*
\***************************************************************************/

using System.Reflection;
using System.Windows.Markup;

namespace System.Windows;

[MarkupExtensionReturnType(typeof(ResourceKey))]
public abstract class ResourceKey : MarkupExtension
{
    public abstract Assembly Assembly { get; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return this;
    }
}