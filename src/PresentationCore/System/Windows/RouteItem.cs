// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

// An item in the EventRoute
//
// RouteItem constitutes
// the target object and
// list of RoutedEventHandlerInfo that need 
// to be invoked upon the target object
internal struct RouteItem
{
    // Constructor for RouteItem
    internal RouteItem(object target, RoutedEventHandlerInfo routedEventHandlerInfo)
    {
        Target = target;
        _routedEventHandlerInfo = routedEventHandlerInfo;
    }


    // Returns target
    internal object Target { get; }

    // Invokes the associated RoutedEventHandler
    // on the target object with the given 
    // RoutedEventArgs
    internal void InvokeHandler(RoutedEventArgs routedEventArgs)
    {
        _routedEventHandlerInfo.InvokeHandler(Target, routedEventArgs);
    }

    /*
    Commented out to avoid "uncalled private code" fxcop violation

    internal void Clear()
    {
        _target = null;
        _routedEventHandlerInfo.Clear();
    }
    */

    public override bool Equals(object o)
    {
        return Equals((RouteItem)o);
    }

    public bool Equals(RouteItem routeItem)
    {
        return routeItem.Target == Target &&
               routeItem._routedEventHandlerInfo == _routedEventHandlerInfo;
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public static bool operator ==(RouteItem routeItem1, RouteItem routeItem2)
    {
        return routeItem1.Equals(routeItem2);
    }

    public static bool operator !=(RouteItem routeItem1, RouteItem routeItem2)
    {
        return !routeItem1.Equals(routeItem2);
    }


    private RoutedEventHandlerInfo _routedEventHandlerInfo;
}