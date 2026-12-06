// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//              This event is fired before we start a navigation. The NavigationMode
//              property specifies the type of navigation (normal, refresh, journal)
//              This event is fired on INavigator and refired on the Application
// 

using System.ComponentModel;
using System.Net;

namespace System.Windows.Navigation;

public class NavigatingCancelEventArgs : CancelEventArgs
{
    // Internal constructor
    // <param name="uri">URI of the markup page being navigated to.</param>
    // <param name="content">Root of the element tree being navigated to.</param>
    // <param name="navigationMode">Enum {New, Back, Forward, Refresh}</param>
    // <param name="Naviagtor">navigator that raised this event</param>
    internal NavigatingCancelEventArgs(
        Uri uri, object content, CustomContentState customContentState,
        object extraData, NavigationMode navigationMode,
        WebRequest request, object Navigator, bool isNavInitiator)
    {
        Uri = uri;
        Content = content;
        TargetContentState = customContentState;
        NavigationMode = navigationMode;
        ExtraData = extraData;
        WebRequest = request;
        IsNavigationInitiator = isNavInitiator;
        this.Navigator = Navigator;
    }

    public Uri Uri { get; }

    public object Content { get; }

    public CustomContentState TargetContentState { get; }

    public CustomContentState ContentStateToSave { get; set; }

    public object ExtraData { get; }

    public NavigationMode NavigationMode { get; }

    public WebRequest WebRequest { get; }

    public bool IsNavigationInitiator { get; }

    public object Navigator { get; }
}