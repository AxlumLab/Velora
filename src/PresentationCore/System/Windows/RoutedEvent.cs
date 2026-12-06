// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using MS.Internal.PresentationCore;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows;

[TypeConverter("System.Windows.Markup.RoutedEventConverter, PresentationFramework, Version=" + BuildInfo.WCP_VERSION +
               ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN + ", Custom=null")]
[ValueSerializer("System.Windows.Markup.RoutedEventValueSerializer, PresentationFramework, Version=" +
                 BuildInfo.WCP_VERSION + ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN +
                 ", Custom=null")]
public sealed class RoutedEvent
{
    // Constructor for a RoutedEvent (is internal 
    // to the EventManager and is onvoked when a new
    // RoutedEvent is registered)
    internal RoutedEvent(
        string name,
        RoutingStrategy routingStrategy,
        Type handlerType,
        Type ownerType)
    {
        Name = name;
        RoutingStrategy = routingStrategy;
        HandlerType = handlerType;
        OwnerType = ownerType;

        GlobalIndex = GlobalEventManager.GetNextAvailableGlobalIndex();
    }

    public string Name { get; }

    public RoutingStrategy RoutingStrategy { get; }

    public Type HandlerType { get; }

    public Type OwnerType { get; }


    internal int GlobalIndex { get; }

    public RoutedEvent AddOwner(Type ownerType)
    {
        GlobalEventManager.AddOwner(this, ownerType);
        return this;
    }

    // Check to see if the given delegate is a legal handler for this type.
    //  It either needs to be a type that the registering class knows how to
    //  handle, or a RoutedEventHandler which we can handle without the help
    //  of the registering class.
    internal bool IsLegalHandler(Delegate handler)
    {
        var handlerType = handler.GetType();

        return handlerType == HandlerType ||
               handlerType == typeof(RoutedEventHandler);
    }

    public override string ToString()
    {
        return string.Format(CultureInfo.InvariantCulture, "{0}.{1}", OwnerType.Name, Name);
    }
}