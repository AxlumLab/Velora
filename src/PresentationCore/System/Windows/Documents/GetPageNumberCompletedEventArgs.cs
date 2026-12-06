// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: GetPageNumberCompleted event.
//
//

using System.ComponentModel;

// AsyncCompletedEventArgs

namespace System.Windows.Documents;

public delegate void GetPageNumberCompletedEventHandler(object sender, GetPageNumberCompletedEventArgs e);

public class GetPageNumberCompletedEventArgs : AsyncCompletedEventArgs
{
    private readonly ContentPosition _contentPosition;

    private readonly int _pageNumber;

    public GetPageNumberCompletedEventArgs(ContentPosition contentPosition, int pageNumber, Exception error,
        bool cancelled, object userState)
        :
        base(error, cancelled, userState)
    {
        _contentPosition = contentPosition;
        _pageNumber = pageNumber;
    }

    public ContentPosition ContentPosition
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _contentPosition;
        }
    }

    public int PageNumber
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _pageNumber;
        }
    }
}