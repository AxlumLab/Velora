// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Defines advanced methods and properties for paginating layouts, 
//              such as background pagination and methods for tracking content 
//              positions across repaginations.
//
//

// SR

namespace System.Windows.Documents;

public abstract class DynamicDocumentPaginator : DocumentPaginator
{
    public virtual bool IsBackgroundPaginationEnabled
    {
        get => false;
        set { }
    }


    public abstract int GetPageNumber(ContentPosition contentPosition);

    public virtual void GetPageNumberAsync(ContentPosition contentPosition)
    {
        GetPageNumberAsync(contentPosition, null);
    }

    public virtual void GetPageNumberAsync(ContentPosition contentPosition, object userState)
    {
        // Content position cannot be null.
        ArgumentNullException.ThrowIfNull(contentPosition);
        // Content position cannot be Missing.
        if (contentPosition == ContentPosition.Missing)
            throw new ArgumentException(SR.PaginatorMissingContentPosition, nameof(contentPosition));

        var pageNumber = GetPageNumber(contentPosition);
        OnGetPageNumberCompleted(
            new GetPageNumberCompletedEventArgs(contentPosition, pageNumber, null, false, userState));
    }

    public abstract ContentPosition GetPagePosition(DocumentPage page);

    public abstract ContentPosition GetObjectPosition(object value);


    public event GetPageNumberCompletedEventHandler GetPageNumberCompleted;

    public event EventHandler PaginationCompleted;

    public event PaginationProgressEventHandler PaginationProgress;


    protected virtual void OnGetPageNumberCompleted(GetPageNumberCompletedEventArgs e)
    {
        if (GetPageNumberCompleted != null) GetPageNumberCompleted(this, e);
    }

    protected virtual void OnPaginationProgress(PaginationProgressEventArgs e)
    {
        if (PaginationProgress != null) PaginationProgress(this, e);
    }

    protected virtual void OnPaginationCompleted(EventArgs e)
    {
        if (PaginationCompleted != null) PaginationCompleted(this, e);
    }
}