// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//              This event is fired when a navigation is in progress. It is fired for 
//              every chunk of 1024 bytes read. 
//              This event is fired on INavigator and refired on the NavigationWindow 
//              and Application. When the event is re-fired on the 
//              NavigationWindow, the bytesRead and maxBytes are the cumulative
//              totals of all navigations in progress in that window. The uri is the
//              uri that is contributing to this event, for frame level this is the frame's
//              uri, for window level it is the INavigator's Uri which received this
//              notification from the Loader
//

namespace System.Windows.Navigation;

public class NavigationProgressEventArgs : EventArgs
{
    // Internal constructor
    // <param name="uri">URI of the markup page to navigate to.</param>
    // <param name="bytesRead">The number of bytes that have already been downloaded.</param>
    // <param name="maxBytes">The maximum number of bytes to be downloaded.</param>
    // <param name="Navigator">navigator that raised this event</param>
    internal NavigationProgressEventArgs(Uri uri, long bytesRead, long maxBytes, object Navigator)
    {
        Uri = uri;
        BytesRead = bytesRead;
        MaxBytes = maxBytes;
        this.Navigator = Navigator;
    }

    public Uri Uri { get; }

    public long BytesRead { get; }

    public long MaxBytes { get; }

    public object Navigator { get; }
}