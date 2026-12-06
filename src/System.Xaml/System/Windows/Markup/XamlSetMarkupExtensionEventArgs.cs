// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Xaml;

namespace System.Windows.Markup;

public class XamlSetMarkupExtensionEventArgs : XamlSetValueEventArgs
{
    public XamlSetMarkupExtensionEventArgs(XamlMember member,
        MarkupExtension value, IServiceProvider serviceProvider) :
        base(member, value)
    {
        ServiceProvider = serviceProvider;
    }

    internal XamlSetMarkupExtensionEventArgs(XamlMember member,
        MarkupExtension value, IServiceProvider serviceProvider, object targetObject)
        : this(member, value, serviceProvider)
    {
        TargetObject = targetObject;
    }

    public MarkupExtension MarkupExtension => Value as MarkupExtension;
    public IServiceProvider ServiceProvider { get; private set; }

    internal XamlType CurrentType { get; set; }
    internal object TargetObject { get; }

    public override void CallBase()
    {
        if (CurrentType is not null)
        {
            var baseType = CurrentType.BaseType;
            if (baseType is not null)
            {
                CurrentType = baseType;
                if (baseType.SetMarkupExtensionHandler is not null)
                    baseType.SetMarkupExtensionHandler(TargetObject, this);
            }
        }
    }
}