// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: This is the abstract base class for all paginating layouts. 
//              It provides default implementations for the asynchronous 
//              versions of GetPage and ComputePageCount.
//
//

using System.ComponentModel;
// AsyncCompletedEventArgs

// SR

namespace System.Windows.Documents;

public abstract class DocumentPaginator
{
    public abstract bool IsPageCountValid { get; }

    public abstract int PageCount { get; }

    public abstract Size PageSize { get; set; }

    public abstract IDocumentPaginatorSource Source { get; }


    public abstract DocumentPage GetPage(int pageNumber);

    public virtual void GetPageAsync(int pageNumber)
    {
        GetPageAsync(pageNumber, null);
    }

    public virtual void GetPageAsync(int pageNumber, object userState)
    {
        // Page number cannot be negative.
        if (pageNumber < 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), SR.PaginatorNegativePageNumber);

        var page = GetPage(pageNumber);
        OnGetPageCompleted(new GetPageCompletedEventArgs(page, pageNumber, null, false, userState));
    }

    public virtual void ComputePageCount()
    {
        // Force pagination of entire content.
        GetPage(int.MaxValue);
    }

    public virtual void ComputePageCountAsync()
    {
        ComputePageCountAsync(null);
    }

    public virtual void ComputePageCountAsync(object userState)
    {
        ComputePageCount();
        OnComputePageCountCompleted(new AsyncCompletedEventArgs(null, false, userState));
    }

    public virtual void CancelAsync(object userState)
    {
    }


    public event GetPageCompletedEventHandler GetPageCompleted;

    public event AsyncCompletedEventHandler ComputePageCountCompleted;

    public event PagesChangedEventHandler PagesChanged;


    protected virtual void OnGetPageCompleted(GetPageCompletedEventArgs e)
    {
        GetPageCompleted?.Invoke(this, e);
    }

    protected virtual void OnComputePageCountCompleted(AsyncCompletedEventArgs e)
    {
        ComputePageCountCompleted?.Invoke(this, e);
    }

    protected virtual void OnPagesChanged(PagesChangedEventArgs e)
    {
        PagesChanged?.Invoke(this, e);
    }
}