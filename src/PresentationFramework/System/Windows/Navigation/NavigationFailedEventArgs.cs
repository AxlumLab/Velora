// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//              This event is fired when an error is encountered during a navigation.
//              The NavigationFailedEventArgs contains the error status code and 
//              the exception that was thrown. By default Handled property is set to false, 
//              which allows the exception to be rethrown. 
//              The event handler can prevent exception from throwing
//              to the user by setting the Handled property to true
//
//              This event is fired on navigation container and refired on the NavigationApplication
//

using System.Net;

namespace System.Windows.Navigation;

public class NavigationFailedEventArgs : EventArgs
{
    // Internal constructor        
    internal NavigationFailedEventArgs(Uri uri, object extraData, object navigator, WebRequest request,
        WebResponse response, Exception e)
    {
        Uri = uri;
        ExtraData = extraData;
        Navigator = navigator;
        WebRequest = request;
        WebResponse = response;
        Exception = e;
    }

    public Uri Uri { get; }

    public object ExtraData { get; }

    public object Navigator { get; }

    public WebRequest WebRequest { get; }

    public WebResponse WebResponse { get; }

    public Exception Exception { get; }

    public bool Handled { get; set; }
}