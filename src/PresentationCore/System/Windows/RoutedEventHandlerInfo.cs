// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public struct RoutedEventHandlerInfo
{
    internal RoutedEventHandlerInfo(Delegate handler, bool handledEventsToo)
    {
        Handler = handler;
        InvokeHandledEventsToo = handledEventsToo;
    }


    public Delegate Handler { get; }

    public bool InvokeHandledEventsToo { get; }

    // Invokes handler instance as per specified 
    // invocation preferences
    internal void InvokeHandler(object target, RoutedEventArgs routedEventArgs)
    {
        if (!routedEventArgs.Handled || InvokeHandledEventsToo)
        {
            if (Handler is RoutedEventHandler)
                // Generic RoutedEventHandler is called directly here since
                //  we don't need the InvokeEventHandler override to cast to
                //  the proper type - we know what it is.
                ((RoutedEventHandler)Handler)(target, routedEventArgs);
            else
                // NOTE: Cannot call protected method InvokeEventHandler directly
                routedEventArgs.InvokeHandler(Handler, target);
        }
    }

    public override bool Equals(object obj)
    {
        if (obj is null or not RoutedEventHandlerInfo)
            return false;

        return Equals((RoutedEventHandlerInfo)obj);
    }

    public bool Equals(RoutedEventHandlerInfo handlerInfo)
    {
        return Handler == handlerInfo.Handler && InvokeHandledEventsToo == handlerInfo.InvokeHandledEventsToo;
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public static bool operator ==(RoutedEventHandlerInfo handlerInfo1, RoutedEventHandlerInfo handlerInfo2)
    {
        return handlerInfo1.Equals(handlerInfo2);
    }

    public static bool operator !=(RoutedEventHandlerInfo handlerInfo1, RoutedEventHandlerInfo handlerInfo2)
    {
        return !handlerInfo1.Equals(handlerInfo2);
    }

    /*
    Commented out to avoid "uncalled private code" fxcop violation
    internal void Clear()
    {
        _handler = null;
        _handledEventsToo = false;
    }
    */
}