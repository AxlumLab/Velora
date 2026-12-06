// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 

using System.Windows.Documents;

namespace System.Windows.Navigation;

public class RequestNavigateEventArgs : RoutedEventArgs
{
    protected RequestNavigateEventArgs()
    {
        RoutedEvent = Hyperlink.RequestNavigateEvent;
    }

    public RequestNavigateEventArgs(Uri uri, string target)
    {
        Uri = uri;
        Target = target;

        RoutedEvent = Hyperlink.RequestNavigateEvent;
    }

    public Uri Uri { get; }

    public string Target { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (RoutedEvent == null) throw new InvalidOperationException(SR.RequestNavigateEventMustHaveRoutedEvent);

        var handler = (RequestNavigateEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}

public delegate void RequestNavigateEventHandler(object sender, RequestNavigateEventArgs e);