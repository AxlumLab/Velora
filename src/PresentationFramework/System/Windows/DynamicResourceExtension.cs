// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Class for Xaml markup extension for static resource references.
*
*
\***************************************************************************/

using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal;

// Helper

namespace System.Windows;

[TypeConverter(typeof(DynamicResourceExtensionConverter))]
[MarkupExtensionReturnType(typeof(object))]
public class DynamicResourceExtension : MarkupExtension
{
    private object _resourceKey;

    public DynamicResourceExtension()
    {
    }

    public DynamicResourceExtension(
        object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        _resourceKey = resourceKey;
    }


    [ConstructorArgument("resourceKey")] // Uses an instance descriptor
    public object ResourceKey
    {
        get => _resourceKey;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _resourceKey = value;
        }
    }


    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (ResourceKey == null) throw new InvalidOperationException(SR.MarkupExtensionResourceKey);

        if (serviceProvider != null)
            // DynamicResourceExtensions are not allowed On CLR props except for Setter,Trigger,Condition (bugs 1183373,1572537)
            Helper.CheckCanReceiveMarkupExtension(this, serviceProvider, out var targetDependencyObject,
                out var targetDependencyProperty);

        return new ResourceReferenceExpression(ResourceKey);
    }
}