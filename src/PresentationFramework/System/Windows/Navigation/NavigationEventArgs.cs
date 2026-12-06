// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//              This event is fired when a navigation is completed. 
//              This event is fired on INavigator and refired on the Application
// 

using System.Net;

namespace System.Windows.Navigation;

public class NavigationEventArgs : EventArgs
{
    // Internal constructor
    // <param name="uri">URI of the content navigated to.</param>
    // <param name="content">Root of the element tree being navigated to.</param>
    // <param name="isNavigationInitiator">Indicates whether this navigator is 
    //        initiating the navigation or whether a parent </param>
    internal NavigationEventArgs(Uri uri, object content, object extraData, WebResponse response, object Navigator,
        bool isNavigationInitiator)
    {
        Uri = uri;
        Content = content;
        ExtraData = extraData;
        WebResponse = response;
        IsNavigationInitiator = isNavigationInitiator;
        this.Navigator = Navigator;
    }

    public Uri Uri { get; }

    public object Content { get; }

    public bool IsNavigationInitiator { get; }

    public object ExtraData { get; }

    public WebResponse WebResponse { get; }

    public object Navigator { get; }
}