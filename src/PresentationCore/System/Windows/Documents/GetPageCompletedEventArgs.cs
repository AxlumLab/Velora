// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: GetPageCompleted event.
//
//

using System.ComponentModel;

// AsyncCompletedEventArgs

namespace System.Windows.Documents;

public delegate void GetPageCompletedEventHandler(object sender, GetPageCompletedEventArgs e);

public class GetPageCompletedEventArgs : AsyncCompletedEventArgs
{
    private readonly DocumentPage _page;

    private readonly int _pageNumber;

    public GetPageCompletedEventArgs(DocumentPage page, int pageNumber, Exception error, bool cancelled,
        object userState)
        :
        base(error, cancelled, userState)
    {
        _page = page;
        _pageNumber = pageNumber;
    }

    public DocumentPage DocumentPage
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _page;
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