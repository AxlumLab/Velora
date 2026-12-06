// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: PageCache caches information about individual pages in a document.
//

using System.Collections;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;

namespace MS.Internal.Documents;

internal class PageCache
{
    //The List<T> that contains our cache.
    private readonly List<PageCacheEntry> _cache;

    //The default size of our List<T> cache.
    private readonly int _defaultCacheSize = 64;

    //The _default_ default page size.  We don't want the default to be (0,0) because:
    //a) (0,0) is nearly never a valid page size.
    //b) it causes page layout to end up with all pages initially visible which causes a huge perf hit.
    //Our initial default page size is 8.5"x11", which is 816x1056 pixels (at 1/96")
    private readonly Size _initialDefaultPageSize = new(816, 1056);

    //The PageDestroyedWatcher that keeps track of the Destroyed-state of DocumentPages.
    private readonly PageDestroyedWatcher _pageDestroyedWatcher;
    private Size _defaultPageSize;

    //Our document
    private DynamicDocumentPaginator _documentPaginator;

    //Whether the page sizes are uniform or not

    //Whether our content has a FlowDirection of RTL or not.

    //Flags related to the "default" size
    private bool _isDefaultSizeKnown;

    //Whether pagination has finished or is still in progress.

    //The last page size retrieved from the DocumentPaginator.
    private Size _lastPageSize;

    //The original state of IDP.IsBackgroundPaginationEnabled
    private bool _originalIsBackgroundPaginationEnabled;


    public PageCache()
    {
        //Create the internal representation of our Cache with a default size.
        //This cache is a dynamic List which will expand to accommodate larger documents.
        _cache = new List<PageCacheEntry>(_defaultCacheSize);

        //Create the PageDestroyedWatcher which will keep track of what DocumentPages
        //have been destroyed.
        _pageDestroyedWatcher = new PageDestroyedWatcher();
    }


    public DynamicDocumentPaginator Content
    {
        get =>
            //Just return our current paginator.
            _documentPaginator;
        set
        {
            //If the content is actually changing we update our paginator here.
            if (_documentPaginator != value)
            {
                //Reset our flags and default page size.
                DynamicPageSizes = false;
                _defaultPageSize = _initialDefaultPageSize;
                _isDefaultSizeKnown = false;
                IsPaginationCompleted = false;

                //If the old DocumentPaginator is non-null, we need to
                //remove the old event handlers before we assign the new one.
                if (_documentPaginator != null)
                {
                    _documentPaginator.PagesChanged -= OnPagesChanged;
                    _documentPaginator.GetPageCompleted -= OnGetPageCompleted;
                    _documentPaginator.PaginationProgress -= OnPaginationProgress;
                    _documentPaginator.PaginationCompleted -= OnPaginationCompleted;

                    //Reset the Background Pagination flag to its original state.
                    _documentPaginator.IsBackgroundPaginationEnabled = _originalIsBackgroundPaginationEnabled;
                }

                //Now assign the new paginator.
                _documentPaginator = value;

                //Clear our cache.
                ClearCache();

                //Attach our event handlers and set relevant properties if the new content is non-null.
                if (_documentPaginator != null)
                {
                    _documentPaginator.PagesChanged += OnPagesChanged;
                    _documentPaginator.GetPageCompleted += OnGetPageCompleted;
                    _documentPaginator.PaginationProgress += OnPaginationProgress;
                    _documentPaginator.PaginationCompleted += OnPaginationCompleted;

                    //Set the paginator's PageSize so the new content will reflow to fit in the requested space.                                                
                    _documentPaginator.PageSize = _defaultPageSize;

                    //We save off the original value so we can restore it when new content is assigned.
                    _originalIsBackgroundPaginationEnabled = _documentPaginator.IsBackgroundPaginationEnabled;

                    //Enable background pagination, and set the paginator's PageSize so the new content will
                    //reflow to fit in the requested space.                                                
                    _documentPaginator.IsBackgroundPaginationEnabled = true;

                    //Determine content flow direction, if the content has one specified.
                    //We look for the FrameworkElement.FlowDirection property.
                    //If it doesn't have one then we assume the content is Left-To-Right.
                    //(Note: FlowDirection is a value type and thus cannot be null;
                    //DependencyObject.GetValue will never return null for this even if the 
                    //DocumentPaginator does not have this property set -- it will just 
                    //return the default value for FlowDirectionProperty.)
                    if (_documentPaginator.Source is DependencyObject)
                    {
                        var flowDirection =
                            (FlowDirection)((DependencyObject)_documentPaginator.Source).GetValue(FrameworkElement
                                .FlowDirectionProperty);
                        if (flowDirection == FlowDirection.LeftToRight)
                            IsContentRightToLeft = false;
                        else
                            IsContentRightToLeft = true;
                    }
                }

                //If the content is already paginated (as is the case for certain Fixed content)
                //we'll call OnPaginationProgress here to let the Cache (and any listeners) know that 
                //some or all the pages are available.
                if (_documentPaginator != null)
                {
                    if (_documentPaginator.PageCount > 0)
                        OnPaginationProgress(_documentPaginator,
                            new PaginationProgressEventArgs(0, _documentPaginator.PageCount));

                    if (_documentPaginator.IsPageCountValid) OnPaginationCompleted(_documentPaginator, EventArgs.Empty);
                }
            }
        }
    }

    public int PageCount => _cache.Count;

    public bool DynamicPageSizes { get; private set; }

    public bool IsContentRightToLeft { get; private set; }

    public bool IsPaginationCompleted { get; private set; }


    public event PaginationProgressEventHandler PaginationProgress;

    public event EventHandler PaginationCompleted;

    public event PagesChangedEventHandler PagesChanged;

    public event GetPageCompletedEventHandler GetPageCompleted;

    public event PageCacheChangedEventHandler PageCacheChanged;


    public Size GetPageSize(int pageNumber)
    {
        if (pageNumber >= 0 && pageNumber < _cache.Count)
        {
            var pageSize = _cache[pageNumber].PageSize;
            Invariant.Assert(pageSize != Size.Empty, "PageCache entry's PageSize is Empty.");
            return pageSize;
        }

        return new Size(0, 0);
    }

    // /// <summary>
    // /// --- Commenting out this method as it is currently unused. ---
    // /// Retrieves a page from the DocumentPaginator Asynchronously.
    // /// Caller will receive a GetPageCompleted event when the page is actually available,
    // /// and the Cache will be updated to reflect the true page dimensions at that time.
    // /// </summary>
    // /// <param name="pageNumber">The page to retrieve from the DocumentPaginator</param>
    // /// <returns>Nothing.</returns>
    // public void GetPage(int pageNumber)
    // {
    //     if (_documentPaginator != null)
    //     {
    //         _documentPaginator.GetPageAsync(pageNumber, (object)pageNumber);
    //     }
    // }

    public bool IsPageDirty(int pageNumber)
    {
        if (pageNumber >= 0 && pageNumber < _cache.Count) return _cache[pageNumber].Dirty;

        return true;
    }


    private void OnPaginationProgress(object sender, PaginationProgressEventArgs args)
    {
        //Since handling the PaginationProgress event entails a bit of work, we'll
        //have our dispatcher call the PaginationProgress event at Normal priority.
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal,
            new DispatcherOperationCallback(PaginationProgressDelegate), args);
    }

    private object PaginationProgressDelegate(object parameter)
    {
        if (parameter is not PaginationProgressEventArgs args) throw new InvalidOperationException("parameter");

        //Validate incoming parameters.
        ValidatePaginationArgs(args.Start, args.Count);

        if (IsPaginationCompleted)
        {
            if (args.Start == 0)
            {
                //Since we've started repaginating from the beginning of the document
                //after pagination was completed, we can't assume we know
                //the default page size anymore.
                _isDefaultSizeKnown = false;
                DynamicPageSizes = false;
            }

            //Reset our IsPaginationCompleted flag since we just got a pagination event.
            IsPaginationCompleted = false;
        }

        //Check for integer overflow.
        if (args.Start + args.Count < 0) throw new ArgumentOutOfRangeException("args");

        //Create our list of changes.  We allocate space for 2 changes here
        //as we can have as many as two changes resulting from a Pagination event.
        List<PageCacheChange> changes = new(2);
        PageCacheChange change;

        //If we have pages to add or modify, do so now.
        if (args.Count > 0)
        {
            //If pagination has added new pages onto the end of the document, we
            //add new entries to our cache.
            if (args.Start >= _cache.Count)
            {
                //Completely new pages, so we add new cache entries
                change = AddRange(args.Start, args.Count);
                if (change != null) changes.Add(change);
            }
            else
            {
                //Pagination has updated some currently existing pages, so we'll
                //update our entries.
                if (args.Start + args.Count < _cache.Count)
                {
                    //All pre-existing pages, so we just dirty the current cache entries.
                    change = DirtyRange(args.Start, args.Count);
                    if (change != null) changes.Add(change);
                }
                else
                {
                    //Some pre-existing pages, some new.
                    change = DirtyRange(args.Start, _cache.Count - args.Start);
                    if (change != null) changes.Add(change);

                    change = AddRange(_cache.Count, args.Count - (_cache.Count - args.Start) + 1);
                    if (change != null) changes.Add(change);
                }
            }
        }

        //If the document's PageCount is now less than the size of our cache due to repagination
        //we remove the extra entries.
        var pageCount = _documentPaginator != null ? _documentPaginator.PageCount : 0;

        if (pageCount < _cache.Count)
        {
            change = new PageCacheChange(pageCount, _cache.Count - pageCount, PageCacheChangeType.Remove);
            changes.Add(change);

            //Remove the pages from the cache.
            _cache.RemoveRange(pageCount, _cache.Count - pageCount);
        }

        //Fire off our PageCacheChanged event.
        FirePageCacheChangedEvent(changes);

        //Fire the PaginationProgress event.
        if (PaginationProgress != null) PaginationProgress(this, args);

        return null;
    }

    private void OnPaginationCompleted(object sender, EventArgs args)
    {
        //Since handling the PaginationCompleted event entails a bit of work, we'll
        //have our dispatcher call the PaginationCompleted event at Normal priority.
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal,
            new DispatcherOperationCallback(PaginationCompletedDelegate), args);
    }

    private object PaginationCompletedDelegate(object parameter)
    {
        if (parameter is not EventArgs args) throw new ArgumentOutOfRangeException(nameof(parameter));

        //set our IsPaginationCompleted flag since we're done paginating.
        IsPaginationCompleted = true;

        //Fire the PaginationProgress event.
        if (PaginationCompleted != null) PaginationCompleted(this, args);

        return null;
    }

    private void OnPagesChanged(object sender, PagesChangedEventArgs args)
    {
        //Since handling the PagesChanged event entails a bit of work, we'll
        //have our dispatcher call the PagesChangedDelegate at Normal priority.
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal,
            new DispatcherOperationCallback(PagesChangedDelegate), args);
    }

    private object PagesChangedDelegate(object parameter)
    {
        if (parameter is not PagesChangedEventArgs args) throw new ArgumentOutOfRangeException(nameof(parameter));

        //Validate incoming parameters
        ValidatePaginationArgs(args.Start, args.Count);

        //Start values outside the range of current pages are invalid.
        //if (args.Start >= _cache.Count)
        //{
        //    throw new ArgumentOutOfRangeException("args");
        //}

        //If the last page specified in the change is out of the range of currently-known
        //pages we make the assumption that the IDP means to invalidate all pages and so
        //we clip the count into range.
        //We also take into account integer overflow... if the sum of Start+Count is less than
        //zero then we've overflowed.
        var adjustedCount = args.Count;
        if (args.Start + args.Count >= _cache.Count ||
            args.Start + args.Count < 0)
            adjustedCount = _cache.Count - args.Start;

        //Create our list of changes.  We can have at most one.
        List<PageCacheChange> changes = new(1);

        //Now make the change if there is one to make.
        if (adjustedCount > 0)
        {
            var change = DirtyRange(args.Start, adjustedCount);
            if (change != null) changes.Add(change);

            //Fire off our PageCacheChanged event.
            FirePageCacheChangedEvent(changes);
        }

        //Fire the PagesChanged event.
        if (PagesChanged != null) PagesChanged(this, args);

        return null;
    }

    private void OnGetPageCompleted(object sender, GetPageCompletedEventArgs args)
    {
        if (!args.Cancelled && args.Error == null && args.DocumentPage != DocumentPage.Missing)
        {
            //Add the page to the Watcher so we can determine if the page has been
            //destroyed in our Delegate.
            _pageDestroyedWatcher.AddPage(args.DocumentPage);

            //Since handling the GetPageCompleted event entails a bit of work, we'll
            //have our dispatcher call the GetPageCompletedDelegate at Normal priority.
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal,
                new DispatcherOperationCallback(GetPageCompletedDelegate), args);
        }
    }

    private object GetPageCompletedDelegate(object parameter)
    {
        if (parameter is not GetPageCompletedEventArgs args) throw new ArgumentOutOfRangeException(nameof(parameter));

        //Check to see if the page has been destroyed, and remove it from the Watcher.
        var pageDestroyed = _pageDestroyedWatcher.IsDestroyed(args.DocumentPage);
        _pageDestroyedWatcher.RemovePage(args.DocumentPage);

        //The page was destroyed, return early.
        if (pageDestroyed) return null;

        //We only update the entry if the GetPageAsync call was not canceled,
        //points to a valid page (i.e. is not DocumentPage.Missing)
        //and did not result in an Error condition.
        if (!args.Cancelled && args.Error == null && args.DocumentPage != DocumentPage.Missing)
        {
            if (args.DocumentPage.Size == Size.Empty) throw new ArgumentOutOfRangeException("args");

            //Update the cache.
            PageCacheEntry newEntry;
            newEntry.PageSize = args.DocumentPage.Size;
            newEntry.Dirty = false;

            //Create our list of changes.  We can have at most two.
            List<PageCacheChange> changes = new(2);
            PageCacheChange change;

            //If we add pages such that there's going to be a gap
            //in the cache (for example if we get PaginationProgress events
            //for pages 1-3 and then 7-10), we need to fill in the gap with entries.
            if (args.PageNumber > _cache.Count - 1)
            {
                //Add the new page (this will cause any pages we
                //skipped over to be filled in)
                change = AddRange(args.PageNumber, 1);
                if (change != null) changes.Add(change);

                //Update the just-retrieved-page to reflect the actual page size.
                change = UpdateEntry(args.PageNumber, newEntry);
                if (change != null) changes.Add(change);
            }
            else
            {
                //Just update the retrieved page's cache entry.
                change = UpdateEntry(args.PageNumber, newEntry);
                if (change != null) changes.Add(change);
            }

            //If this page is a different size than the last-retrieved page, then we have a
            //dynamic document.
            if (_isDefaultSizeKnown && newEntry.PageSize != _lastPageSize) DynamicPageSizes = true;

            _lastPageSize = newEntry.PageSize;

            //If this is the first page in the document that we've actually retrieved from
            //the DocumentPaginator, we'll use this page's size as the default size and 
            //update any dirty pages in the cache with this default size.
            //(Technically there should be no non-dirty pages in the document at this point, but
            //if we want to change our heuristic (for example, use the "most common page size")
            //to define the default then we don't want to clobber known pages.)
            if (!_isDefaultSizeKnown)
            {
                _defaultPageSize = newEntry.PageSize;
                _isDefaultSizeKnown = true;

                SetDefaultPageSize(true);
            }

            //Fire off our PageCacheChanged event.
            FirePageCacheChangedEvent(changes);
        }

        //Fire the GetPageCompleted event.
        if (GetPageCompleted != null) GetPageCompleted(this, args);

        return null;
    }

    private void ValidatePaginationArgs(int start, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
    }

    private void SetDefaultPageSize(bool dirtyOnly)
    {
        //Create our list of changes.  We can potentially have as many
        //changes as there are pages in the document.
        List<PageCacheChange> changes = new(PageCount);

        Invariant.Assert(_defaultPageSize != Size.Empty, "Default Page Size is Empty.");

        for (var i = 0; i < _cache.Count; i++)
            if (_cache[i].Dirty || !dirtyOnly)
            {
                PageCacheEntry newEntry;
                newEntry.PageSize = _defaultPageSize;
                newEntry.Dirty = true;

                var change = UpdateEntry(i, newEntry);
                if (change != null) changes.Add(change);
            }

        //Fire off our PageCacheChanged event.
        FirePageCacheChangedEvent(changes);
    }

    private void FirePageCacheChangedEvent(List<PageCacheChange> changes)
    {
        Debug.Assert(changes != null, "Attempt to fire PageCacheChangedEvent with null change set.");

        //Fire off our PageCacheChangedEvent if we have any changes
        if (PageCacheChanged != null && changes != null && changes.Count > 0)
        {
            PageCacheChangedEventArgs args = new(changes);
            PageCacheChanged(this, args);
        }
    }

    private PageCacheChange AddRange(int start, int count)
    {
        //Make sure we're in range.
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        Invariant.Assert(_defaultPageSize != Size.Empty, "Default Page Size is Empty.");

        //If we add pages such that there's going to be a gap
        //in the cache (for example if we get PaginationProgress events
        //for pages 1-3 and then 7-10), we need to fill in the gap with entries.
        if (start >= _cache.Count)
        {
            count += start - _cache.Count;
            start = _cache.Count;
        }

        //Add the new entries.  
        //Each entry is marked as dirty and is assumed to have the default page size.
        for (var i = start; i < start + count; i++)
        {
            PageCacheEntry newEntry;
            newEntry.PageSize = _defaultPageSize;
            newEntry.Dirty = true;
            _cache.Add(newEntry);
        }

        return new PageCacheChange(start, count, PageCacheChangeType.Add);
    }

    private PageCacheChange UpdateEntry(int index, PageCacheEntry newEntry)
    {
        //Make sure we're in range.
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _cache.Count);
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        Invariant.Assert(newEntry.PageSize != Size.Empty, "Updated entry newEntry has Empty PageSize.");

        //Check to see if the entry has changed.
        if (newEntry.PageSize != _cache[index].PageSize ||
            newEntry.Dirty != _cache[index].Dirty)
        {
            //Update the cache entry
            _cache[index] = newEntry;

            return new PageCacheChange(index, 1, PageCacheChangeType.Update);
        }

        return null;
    }

    private PageCacheChange DirtyRange(int start, int count)
    {
        //Make sure we're in range.
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(start, _cache.Count);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, _cache.Count - start);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        Invariant.Assert(_defaultPageSize != Size.Empty, "Default Page Size is Empty.");

        for (var i = start; i < start + count; i++)
        {
            //Dirty the pages in the range of invalidated pages.
            //This entails setting the dirty bit and
            //setting the page size to the default.
            //We'll add new entries if necessary.
            PageCacheEntry newEntry;
            newEntry.Dirty = true;
            newEntry.PageSize = _defaultPageSize;
            _cache[i] = newEntry;
        }

        return new PageCacheChange(start, count, PageCacheChangeType.Update);
    }

    private void ClearCache()
    {
        if (_cache.Count > 0)
        {
            //Build our list of changes
            List<PageCacheChange> changes = new(1);
            //This change indicates that all of the pages were removed from the cache.
            PageCacheChange change = new(0, _cache.Count, PageCacheChangeType.Remove);
            changes.Add(change);

            //Clear the cache
            _cache.Clear();

            //Fire the event.
            FirePageCacheChangedEvent(changes);
        }
    }
}

internal class PageDestroyedWatcher
{
    //Hashtable to associate Destroyed states with DocumentPages.
    private readonly Hashtable _table;

    public PageDestroyedWatcher()
    {
        _table = new Hashtable(16);
    }

    public void AddPage(DocumentPage page)
    {
        if (!_table.Contains(page))
        {
            _table.Add(page, false);
            page.PageDestroyed += OnPageDestroyed;
        }
        else
        {
            _table[page] = false;
        }
    }

    public void RemovePage(DocumentPage page)
    {
        if (_table.Contains(page))
        {
            _table.Remove(page);
            page.PageDestroyed -= OnPageDestroyed;
        }
    }

    public bool IsDestroyed(DocumentPage page)
    {
        if (_table.Contains(page)) return (bool)_table[page];

        return true;
    }

    private void OnPageDestroyed(object sender, EventArgs e)
    {
        var page = sender as DocumentPage;
        Invariant.Assert(page != null, "Invalid type in PageDestroyedWatcher");

        if (_table.Contains(page)) _table[page] = true;
    }
}

internal struct PageCacheEntry
{
    public Size PageSize;

    public bool Dirty;
}

internal delegate void PageCacheChangedEventHandler(object sender, PageCacheChangedEventArgs e);

internal class PageCacheChangedEventArgs : EventArgs
{
    public PageCacheChangedEventArgs(List<PageCacheChange> changes)
    {
        Changes = changes;
    }

    public List<PageCacheChange> Changes { get; }
}

internal class PageCacheChange
{
    public PageCacheChange(int start, int count, PageCacheChangeType type)
    {
        Start = start;
        Count = count;
        Type = type;
    }

    public int Start { get; }

    public int Count { get; }

    public PageCacheChangeType Type { get; }
}

internal enum PageCacheChangeType
{
    Add = 0,

    Remove,

    Update
}