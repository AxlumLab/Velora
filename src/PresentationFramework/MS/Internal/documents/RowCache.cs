// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: RowCache caches information about Row layouts used by DocumentGrid.
//

using System.Windows;

namespace MS.Internal.Documents;

internal class RowCache
{
    private readonly int _defaultRowCacheSize = 32;

    //This is the number of digits of precision we round to when searching for Rows given an offset.
    //We do this to avoid returning extraneous pages which are "visible" only by a few hundredths of
    //a pixel (i.e. not really visible).
    private readonly int _findOffsetPrecision = 2;


    //The List<T> that contains our row cache.
    private readonly List<RowInfo> _rowCache;

    //This is the fraction of a pixel of overlap required for a given offset to be considered "visible."
    private readonly double _visibleDelta = 0.5;
    private double _horizontalPageSpacing;
    private bool _isLayoutCompleted;

    //Flag indicating if we've been asked for a row layout.
    private bool _isLayoutRequested;
    private int _layoutColumns;

    //Default Row Layout parameters:                
    private int _layoutPivotPage;

    //Reference to our PageCache
    private PageCache _pageCache;

    //The index of the pivot row
    private int _pivotRowIndex;
    private double _scale = 1.0;

    //Data for CLR properties.
    private double _verticalPageSpacing;

    public RowCache()
    {
        //Create the List which will hold our cached data.
        _rowCache = new List<RowInfo>(_defaultRowCacheSize);
    }


    public PageCache PageCache
    {
        get => _pageCache;

        set
        {
            //Clear our Cache.
            _rowCache.Clear();
            _isLayoutCompleted = false;
            _isLayoutRequested = false;

            //If the old PageCache is non-null, we need to
            //remove the old event handlers before we assign the new one.
            if (_pageCache != null)
            {
                _pageCache.PageCacheChanged -= OnPageCacheChanged;
                _pageCache.PaginationCompleted -= OnPaginationCompleted;
            }

            _pageCache = value;

            //Attach our event handlers if the new content is non-null.
            if (_pageCache != null)
            {
                _pageCache.PageCacheChanged += OnPageCacheChanged;
                _pageCache.PaginationCompleted += OnPaginationCompleted;
            }
        }
    }

    public int RowCount => _rowCache.Count;

    public double VerticalPageSpacing
    {
        get => _verticalPageSpacing;

        set
        {
            if (value < 0) value = 0;

            if (value != _verticalPageSpacing)
            {
                _verticalPageSpacing = value;
                RecalcLayoutForScaleOrSpacing();
            }
        }
    }

    public double HorizontalPageSpacing
    {
        get => _horizontalPageSpacing;

        set
        {
            if (value < 0) value = 0;

            if (value != _horizontalPageSpacing)
            {
                _horizontalPageSpacing = value;
                RecalcLayoutForScaleOrSpacing();
            }
        }
    }

    public double Scale
    {
        get => _scale;

        set
        {
            if (_scale != value)
            {
                _scale = value;
                RecalcLayoutForScaleOrSpacing();
            }
        }
    }


    public double ExtentHeight { get; private set; }

    public double ExtentWidth { get; private set; }

    public bool HasValidLayout { get; private set; }


    private int LastPageInCache
    {
        get
        {
            //If we have no rows, then we have no pages
            //at all in the cache.
            if (_rowCache.Count == 0) return -1;

            //Get the last row in the cache and return its
            //last page.
            var lastRow = _rowCache[^1];
            return lastRow.FirstPage + lastRow.PageCount - 1;
        }
    }


    public event RowCacheChangedEventHandler RowCacheChanged;

    public event RowLayoutCompletedEventHandler RowLayoutCompleted;


    public RowInfo GetRow(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _rowCache.Count);

        return _rowCache[index];
    }

    public RowInfo GetRowForPageNumber(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageNumber, LastPageInCache);

        return _rowCache[GetRowIndexForPageNumber(pageNumber)];
    }

    public int GetRowIndexForPageNumber(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageNumber, LastPageInCache);

        //Search our cache for the row that contains the page.
        //NOTE: Future perf item:
        //This search can be re-written as a binary search, which will be O(log(N))
        //instead of O(N).
        for (var i = 0; i < _rowCache.Count; i++)
        {
            var rowInfo = _rowCache[i];
            if (pageNumber >= rowInfo.FirstPage &&
                pageNumber < rowInfo.FirstPage + rowInfo.PageCount)
                //We found the row, return the index.
                return i;
        }

        //We didn't find it.  Something is very likely wrong with our layout.
        //We'll throw, as this is an indicator that our layout cannot be trusted.
        throw new InvalidOperationException(SR.RowCachePageNotFound);
    }

    public int GetRowIndexForVerticalOffset(double offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, ExtentHeight);

        //If we have no rows we'll return 0 (the top of the non-existent document)
        if (_rowCache.Count == 0) return 0;

        //We round the offsets and dimensions to the nearest 1/100th 
        //of a pixel to avoid decimal roundoff errors
        //that can result from scaling operations.  
        var roundedOffset = Math.Round(offset, _findOffsetPrecision);

        //Search our cache for the Row that occupies the specified offset.
        //NOTE: Future perf item:
        //This search can be re-written as a binary search, which will be O(log(N))
        //instead of O(N).
        for (var i = 0; i < _rowCache.Count; i++)
        {
            var rowOffset = Math.Round(_rowCache[i].VerticalOffset, _findOffsetPrecision);
            var rowHeight = Math.Round(_rowCache[i].RowSize.Height, _findOffsetPrecision);
            var rowHasZeroHeight = false;

            //Check to see if this row has zero height (or if it appears that way due to
            //decimal precision errors with very large (1.0x10^19, for example) page heights).
            if (DoubleUtil.AreClose(rowOffset, rowOffset + rowHeight)) rowHasZeroHeight = true;

            //If the current row has Zero height (or decimal precision makes it seem that way)
            //then we'll only return this page if the offset is equal to the offset of this row.
            //Note that when decimial precision issues cause rowHasZeroHeight to be set then
            //offset and rowOffset will also be "equal" if the offset points to this row.
            if (rowHasZeroHeight && DoubleUtil.AreClose(roundedOffset, rowOffset)) return i;
            //Otherwise if this row contains the passed in offset, we'll return it.                   
            if (roundedOffset >= rowOffset &&
                roundedOffset < rowOffset + rowHeight)
            {
                //We check that the bottom of the row would actually be visible -- if it won't be we use the next.
                //If this is the last row, we use it anyway.
                if (WithinVisibleDelta(rowOffset + rowHeight, roundedOffset) ||
                    i == _rowCache.Count - 1)
                    return i;

                //The last row was just barely not visible, so we know the next one is the one we're looking for.                     
                return i + 1;
            }
        }

        //If the offset is equal to the height of the document then we can just return the
        //last row in the document.
        //This handles the edge case caused by the fact that each row technically begins
        //"overlapping" the last -- a document with two rows of height 500.0 actually has 
        //the first row extend from 0.0 to 499.999999...9 and the second starts at 500.0 and
        //goes to 999.999999...9.  For all intents and purposes, the rows don't actually overlap,
        //but it does mean that if the offset passed in is exactly equal to ExtentHeight then
        //our algorithm won't find the row (the last row ends at ExtentHeight-0.000000...1, not ExtentHeight.)
        if (DoubleUtil.AreClose(offset, ExtentHeight)) return _rowCache.Count - 1;


        //We didn't find it.  Something is very likely wrong here, but it is not fatal.
        //We will just return the last page in the document.
        return _rowCache.Count - 1;
    }

    public void GetVisibleRowIndices(double startOffset, double endOffset, out int startRowIndex, out int rowCount)
    {
        startRowIndex = 0;
        rowCount = 0;

        ArgumentOutOfRangeException.ThrowIfLessThan(endOffset, startOffset);

        //If the offsets we're given are out of range we'll just return now
        //because we have no rows to find at this offset.
        if (startOffset < 0 || startOffset > ExtentHeight) return;

        //If we have no rows we'll return 0 for the start and count.
        if (_rowCache.Count == 0) return;

        //Get the first row that's visible.
        startRowIndex = GetRowIndexForVerticalOffset(startOffset);
        rowCount = 1;

        //We round the offsets and dimensions to the nearest 1/100th 
        //of a pixel to avoid decimal roundoff errors
        //that can result from scaling operations.
        startOffset = Math.Round(startOffset, _findOffsetPrecision);
        endOffset = Math.Round(endOffset, _findOffsetPrecision);

        //Now we continue downward until we either reach the end of the document
        //Or find a row that's outside the end offset (or close enough to it that it's not actually visible)         
        for (var i = startRowIndex + 1; i < _rowCache.Count; i++)
        {
            var rowOffset = Math.Round(_rowCache[i].VerticalOffset, _findOffsetPrecision);

            if (rowOffset >= endOffset ||
                !WithinVisibleDelta(endOffset, rowOffset))
                //We've found a row that isn't visible so we're done.
                break;

            //This row is visible, add it to the count.
            rowCount++;
        }
    }

    public void RecalcLayoutForScaleOrSpacing()
    {
        //Throw execption if we have no PageCache
        if (PageCache == null) throw new InvalidOperationException(SR.RowCacheRecalcWithNoPageCache);

        //Reset the extents
        ExtentWidth = 0.0;
        ExtentHeight = 0.0;

        //Walk through each row and based on the pages on the row,
        //recalculate the width and height of the row.
        var currentOffset = 0.0;
        for (var i = 0; i < _rowCache.Count; i++)
        {
            //Get this row and save off the page count.
            var currentRow = _rowCache[i];
            var pageCount = currentRow.PageCount;

            //Clear the pages so we can add the new, rescaled ones.
            currentRow.ClearPages();
            currentRow.VerticalOffset = currentOffset;

            //Add each page to the row.
            for (var j = currentRow.FirstPage; j < currentRow.FirstPage + pageCount; j++)
            {
                var pageSize = GetScaledPageSize(j);
                currentRow.AddPage(pageSize);
            }

            //Adjust the extent width if necessary                
            ExtentWidth = Math.Max(currentRow.RowSize.Width, ExtentWidth);

            currentOffset += currentRow.RowSize.Height;
            ExtentHeight += currentRow.RowSize.Height;
            _rowCache[i] = currentRow;
        }

        //Fire off our RowCacheChanged event indicating that all rows have changed.
        List<RowCacheChange> changes = new(1);
        changes.Add(new RowCacheChange(0, _rowCache.Count));
        RowCacheChangedEventArgs args = new(changes);
        RowCacheChanged(this, args);
    }

    public void RecalcRows(int pivotPage, int columns)
    {
        //Throw execption if we have no PageCache
        if (PageCache == null) throw new InvalidOperationException(SR.RowCacheRecalcWithNoPageCache);

        //Throw exception for illegal values
        ArgumentOutOfRangeException.ThrowIfNegative(pivotPage);
        //Throw exception for illegal values
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pivotPage, PageCache.PageCount);

        //Can't lay out fewer than 1 column of pages.
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        //Store off the requested layout parameters.
        _layoutColumns = columns;
        _layoutPivotPage = pivotPage;

        //We've started a new layout, reset the valid layout flag.
        HasValidLayout = false;

        //We can't do anything here if we haven't gotten enough pages to create the first row yet.
        //But we'll save off the specified columns & pivot page (above)
        //And as soon as we get some pages (in OnPageCacheChanged) 
        //we'll start laying them out in the requested manner.            
        if (PageCache.PageCount < _layoutColumns)
        {
            //If pagination is still happening or if we have no pages in our content
            //we need to wait until later.
            if (!PageCache.IsPaginationCompleted || PageCache.PageCount == 0)
            {
                //Reset our LayoutComputed flag, as we've been tasked to create a new one
                //but can't do it yet.
                _isLayoutRequested = true;
                _isLayoutCompleted = false;
                return;
            }
            //If pagination has completed, we trim down the column count and continue.

            //We're done paginating, but we don't have enough
            //pages to do the requested layout.  So we'll need to trim down the column count, with a
            //lower bound of 1 column.
            _layoutColumns = Math.Min(_layoutColumns, PageCache.PageCount);
            _layoutColumns = Math.Max(1, _layoutColumns);

            //The pivot page is always the first page in this instance                    
            _layoutPivotPage = 0;
        }

        //Reset the document extents, which will be recalculated by the RecalcRows methods.
        ExtentHeight = 0.0;
        ExtentWidth = 0.0;

        //Now call the specific RecalcRows... method for our document type.            
        if (PageCache.DynamicPageSizes)
            _pivotRowIndex = RecalcRowsForDynamicPageSizes(_layoutPivotPage, _layoutColumns);
        else
            _pivotRowIndex = RecalcRowsForFixedPageSizes(_layoutPivotPage, _layoutColumns);

        _isLayoutCompleted = true;
        _isLayoutRequested = false;

        //Set the valid layout flag now that we're done
        HasValidLayout = true;

        //We've computed the layout, so we'll fire off our RowLayoutCompleted event.
        //We pass along the pivotRow's Index so the listener can keep the pivot row visible.
        RowLayoutCompletedEventArgs args = new(_pivotRowIndex);
        RowLayoutCompleted(this, args);

        //Fire off our RowCacheChanged event indicating that all rows have changed.
        List<RowCacheChange> changes = new(1);
        changes.Add(new RowCacheChange(0, _rowCache.Count));
        RowCacheChangedEventArgs args2 = new(changes);
        RowCacheChanged(this, args2);
    }


    private bool WithinVisibleDelta(double offset1, double offset2)
    {
        return offset1 - offset2 > _visibleDelta;
    }

    private int RecalcRowsForDynamicPageSizes(int pivotPage, int columns)
    {
        //Throw exception for illegal values
        ArgumentOutOfRangeException.ThrowIfNegative(pivotPage);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pivotPage, PageCache.PageCount);

        //Can't lay out fewer than 1 column of pages.
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        //Adjust the pivot page as necessary so that the to-be-computed layout has the specified number
        //of columns on the row.
        //(If the pivot page is the last page in the document, for example, we need to move it back
        //by the column specification.)
        if (pivotPage + columns > PageCache.PageCount) pivotPage = Math.Max(0, PageCache.PageCount - columns);

        //Clear our cache, since we're calculating a new layout.
        _rowCache.Clear();

        //Calculate this row so we can get the row width information
        //we need for the other rows.
        var pivotRow = CreateFixedRow(pivotPage, columns);
        var pivotRowWidth = pivotRow.RowSize.Width;
        var pivotRowIndex = 0;

        //We work our way back up to the top of the document from the pivot
        //and recalc the rows along the way.
        //This is necessary because page sizes vary and
        //we want to guarantee that the pages that have been fit
        //on the pivot row are the ones displayed in that row.  If we were to start
        //at the top and work our way down, we might not end up with the
        //same pages on this row.

        //Store off the rows we calculate here, we’ll need them later.            
        List<RowInfo> tempRows = new(pivotPage / columns);
        var currentPage = pivotPage;
        while (currentPage > 0)
        {
            //Create our row, specifying a backwards direction
            var newRow = CreateDynamicRow(currentPage - 1, pivotRowWidth, false /* backwards */);
            currentPage = newRow.FirstPage;
            tempRows.Add(newRow);
        }

        //We’ve made it to the top.
        //Now we can calculate the offsets of each row and add them to the Row cache.                       
        for (var i = tempRows.Count - 1; i >= 0; i--) AddRow(tempRows[i]);

        //Save off the index of this row.
        pivotRowIndex = _rowCache.Count;

        //Add the pivot row (calculated earlier)            
        AddRow(pivotRow);

        //Now we continue working down from after the pivot to the end of the 
        //document.
        currentPage = pivotPage + columns;
        while (currentPage < PageCache.PageCount)
        {
            //Create our row, specifying a forward direction
            var newRow = CreateDynamicRow(currentPage, pivotRowWidth, true /*forwards */);
            currentPage += newRow.PageCount;
            AddRow(newRow);
        }

        //And we’re done.  Whew.
        return pivotRowIndex;
    }

    private RowInfo CreateDynamicRow(int startPage, double rowWidth, bool createForward)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startPage, PageCache.PageCount);

        //Given a starting page for this row, and the specified
        //width for each row, figure out how many pages will fit on this row
        //and return the resulting RowInfo object.

        //Populate the struct with initial data.
        RowInfo newRow = new();

        //Each row is guaranteed to have at least one page, even if it’s wider
        //than the allotted size, so we add it here.        
        var pageSize = GetScaledPageSize(startPage);
        newRow.AddPage(pageSize);

        //Keep adding pages until we either:
        // - run out of pages to add
        // - run out of space in the row
        for (;;)
        {
            if (createForward)
            {
                //Grab the next page.
                pageSize = GetScaledPageSize(startPage + newRow.PageCount);

                //We’re out of pages, or out of space.
                if (startPage + newRow.PageCount >= PageCache.PageCount ||
                    newRow.RowSize.Width + pageSize.Width > rowWidth)
                    break;
            }
            else
            {
                //Grab the previous page.
                pageSize = GetScaledPageSize(startPage - newRow.PageCount);

                //We’re out of pages, or out of space.
                if (startPage - newRow.PageCount < 0 ||
                    newRow.RowSize.Width + pageSize.Width > rowWidth)
                    break;
            }

            newRow.AddPage(pageSize);

            //If we've hit the hard upper limit for pages on a row then we're done with this row.
            if (newRow.PageCount == DocumentViewerConstants.MaximumMaxPagesAcross) break;
        }

        if (!createForward)
            newRow.FirstPage = startPage - (newRow.PageCount - 1);
        else
            newRow.FirstPage = startPage;

        return newRow;
    }

    private int RecalcRowsForFixedPageSizes(int startPage, int columns)
    {
        //Throw exception for illegal values
        ArgumentOutOfRangeException.ThrowIfNegative(startPage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(startPage, PageCache.PageCount);

        //Can't lay out fewer than 1 column of pages.
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        //Since all pages in the document have been determined to be
        //the same size, we can use a simple algorithm to create our row layout.

        //We start at the top (no need to specify a pivot)
        //and calculate the rows from there.
        //Each row will have exactly "columns" pages on it.        
        _rowCache.Clear();

        for (var i = 0; i < PageCache.PageCount; i += columns)
        {
            var newRow = CreateFixedRow(i, columns);
            AddRow(newRow);
        }

        //Find the row the start page lives on and return its index.
        return GetRowIndexForPageNumber(startPage);
    }

    private RowInfo CreateFixedRow(int startPage, int columns)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startPage, PageCache.PageCount);

        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        //Given a starting page for this row and the number of columns in the row
        //calculate the width & height and return the resulting RowInfo struct

        //Populate the struct with initial data
        RowInfo newRow = new()
        {
            FirstPage = startPage
        };

        //Keep adding pages until we either:
        // - run out of pages to add
        // - add the appropriate number of pages            
        for (var i = startPage; i < startPage + columns; i++)
        {
            //We’re out of pages.
            if (i > PageCache.PageCount - 1)
                break;

            //Get the size of the page
            var pageSize = GetScaledPageSize(i);

            //Add this page to the row
            newRow.AddPage(pageSize);
        }

        return newRow;
    }

    private RowCacheChange AddPageRange(int startPage, int count)
    {
        if (!_isLayoutCompleted) throw new InvalidOperationException(SR.RowCacheCannotModifyNonExistentLayout);

        var currentPage = startPage;
        var lastPage = startPage + count;

        var startRow = 0;
        var rowCount = 0;

        //First we check to see if startPage is such that we'd end up skipping
        //pages in the document -- that is, if the last page in our layout is currently
        //10 and start is 15, we need to fill in pages 11-14 as well.
        if (startPage > LastPageInCache + 1) currentPage = LastPageInCache + 1;

        //Get the last row in the layout
        var lastRow = _rowCache[^1];

        //Now we need to check to see if we can add any pages to this row 
        //without exceeding the current layout's pivot row width.

        //Get the size of the page to add
        var pageSize = GetScaledPageSize(currentPage);

        //Get the pivot row
        var pivotRow = GetRow(_pivotRowIndex);

        var lastRowUpdated = false;

        //Add new pages to the last row until we run out of pages or space.
        while (currentPage < lastPage &&
               lastRow.RowSize.Width + pageSize.Width <= pivotRow.RowSize.Width)
        {
            //Add the current page
            lastRow.AddPage(pageSize);
            currentPage++;

            //Get the size of the next page.
            pageSize = GetScaledPageSize(currentPage);

            //Note that we updated this row so we'll update the cache when we're done here.
            lastRowUpdated = true;
        }

        //If we actually made a change to the last row, then we need to update the row cache.
        if (lastRowUpdated)
        {
            startRow = _rowCache.Count - 1;
            //Update the last row
            UpdateRow(startRow, lastRow);
        }
        else
        {
            startRow = _rowCache.Count;
        }

        //Now we add more rows to the layout, if we have any pages left.
        while (currentPage < lastPage)
        {
            //Build a new row.
            RowInfo newRow = new()
            {
                FirstPage = currentPage
            };

            //Add pages until we either run out of pages or need to start a new row.               
            do
            {
                //Get the size of the next page
                pageSize = GetScaledPageSize(currentPage);

                //Add it.
                newRow.AddPage(pageSize);
                currentPage++;
            } while (newRow.RowSize.Width + pageSize.Width <= pivotRow.RowSize.Width
                     && currentPage < lastPage);

            //Add this new row to our cache
            AddRow(newRow);
            rowCount++;
        }

        return new RowCacheChange(startRow, rowCount);
    }

    private void AddRow(RowInfo newRow)
    {
        //If this is the first row in the document we just put it at the beginning
        if (_rowCache.Count == 0)
        {
            newRow.VerticalOffset = 0.0;

            //The width of the document is just the width of the first row.
            ExtentWidth = newRow.RowSize.Width;
        }
        else
        {
            //This is not the first row, so we put it at the end of the last row.
            var lastRow = _rowCache[^1];

            //The new row needs to be positioned at the bottom of the last row
            newRow.VerticalOffset = lastRow.VerticalOffset + lastRow.RowSize.Height;

            //Update the document's width                
            ExtentWidth = Math.Max(newRow.RowSize.Width, ExtentWidth);
        }

        //Update the layout
        ExtentHeight += newRow.RowSize.Height;

        //Add the row.
        _rowCache.Add(newRow);
    }

    private RowCacheChange UpdatePageRange(int startPage, int count)
    {
        if (!_isLayoutCompleted) throw new InvalidOperationException(SR.RowCacheCannotModifyNonExistentLayout);

        //Get the row that contains the first page
        var startRowIndex = GetRowIndexForPageNumber(startPage);
        var rowIndex = startRowIndex;

        var currentPage = startPage;

        //Recalculate the rows affected by the changed pages.
        while (currentPage < startPage + count && rowIndex < _rowCache.Count)
        {
            //Get the current row
            var currentRow = _rowCache[rowIndex];
            //Create a new row and copy pertinent data
            //from the old one.
            RowInfo updatedRow = new()
            {
                VerticalOffset = currentRow.VerticalOffset,
                FirstPage = currentRow.FirstPage
            };

            //Now rebuild this row, thus recalculating the row's size
            //based on the new page sizes.
            for (var i = currentRow.FirstPage; i < currentRow.FirstPage + currentRow.PageCount; i++)
            {
                //Get the updated page size and add it to our updated row
                var pageSize = GetScaledPageSize(i);
                updatedRow.AddPage(pageSize);
            }

            //Update the row layout with this new row.
            UpdateRow(rowIndex, updatedRow);

            //Move to the next group of pages.
            currentPage = updatedRow.FirstPage + updatedRow.PageCount;

            //Move to the next row.
            rowIndex++;
        }

        return new RowCacheChange(startRowIndex, rowIndex - startRowIndex);
    }

    private void UpdateRow(int index, RowInfo newRow)
    {
        if (!_isLayoutCompleted) throw new InvalidOperationException(SR.RowCacheCannotModifyNonExistentLayout);

        //Check for invalid indices.  If it's out of range then we just return.
        if (index > _rowCache.Count)
        {
            Debug.Fail("Requested to update a non-existent row.");
            return;
        }

        //Get the current entry.
        var oldRowInfo = _rowCache[index];

        //Replace the old with the new.
        _rowCache[index] = newRow;

        //Compare the heights -- if they differ we need to update the rows beneath it.
        if (oldRowInfo.RowSize.Height != newRow.RowSize.Height)
        {
            //The new row has a different height, so we add the delta
            //between the old and the new to every row below this one.
            var delta = newRow.RowSize.Height - oldRowInfo.RowSize.Height;
            for (var i = index + 1; i < _rowCache.Count; i++)
            {
                var row = _rowCache[i];
                row.VerticalOffset += delta;
                _rowCache[i] = row;
            }

            //Add the delta for this row to our vertical extent.
            ExtentHeight += delta;
        }

        //If the new row is wider than the current document's width, then we
        //can just update the document width now.
        if (newRow.RowSize.Width > ExtentWidth)
        {
            ExtentWidth = newRow.RowSize.Width;
        }
        //Otherwise, if the widths differ we need to recalculate the width 
        //of the document again.
        //(The logic is that this particular row could have defined the extent width, 
        //and now that it's changed size the extent may change as well.)
        else if (oldRowInfo.RowSize.Width != newRow.RowSize.Width)
        {
            //The width of this row has changed.
            //This means we need to recalculate the width of the entire document
            //by walking through each row.
            ExtentWidth = 0;
            for (var i = 0; i < _rowCache.Count; i++)
            {
                var row = _rowCache[i];
                //Update the extent width.
                ExtentWidth = Math.Max(row.RowSize.Width, ExtentWidth);
            }
        }
    }

    private RowCacheChange TrimPageRange(int startPage)
    {
        //First, we find the row the last page is on.
        var rowIndex = GetRowIndexForPageNumber(startPage);

        //Now we replace this row with a new row that has the deleted pages
        //removed, if there are pages on this row that aren't going to be deleted.
        var oldRow = GetRow(rowIndex);

        if (oldRow.FirstPage < startPage)
        {
            RowInfo updatedRow = new()
            {
                VerticalOffset = oldRow.VerticalOffset,
                FirstPage = oldRow.FirstPage
            };

            for (var i = oldRow.FirstPage; i < startPage; i++)
            {
                //Get the page we're interested in.
                var pageSize = GetScaledPageSize(i);
                //Add it.
                updatedRow.AddPage(pageSize);
            }

            UpdateRow(rowIndex, updatedRow);

            //Increment the rowIndex, since we're going to keep this row.
            rowIndex++;
        }

        var removeCount = _rowCache.Count - rowIndex;

        //Now remove all the rows below this one.
        if (rowIndex < _rowCache.Count) _rowCache.RemoveRange(rowIndex, removeCount);

        //Update our extents
        ExtentHeight = oldRow.VerticalOffset;

        return new RowCacheChange(rowIndex, removeCount);
    }

    private Size GetScaledPageSize(int pageNumber)
    {
        //GetPageSize will return (0,0) for out-of-range pages.
        var pageSize = PageCache.GetPageSize(pageNumber);

        if (pageSize.IsEmpty) pageSize = new Size(0, 0);

        pageSize.Width *= Scale;
        pageSize.Height *= Scale;
        pageSize.Width += HorizontalPageSpacing;
        pageSize.Height += VerticalPageSpacing;

        return pageSize;
    }

    private void OnPageCacheChanged(object sender, PageCacheChangedEventArgs args)
    {
        //If we have a computed layout then we'll add/remove/frob rows to conform
        //to that layout.            
        if (_isLayoutCompleted)
        {
            List<RowCacheChange> changes = new(args.Changes.Count);
            for (var i = 0; i < args.Changes.Count; i++)
            {
                var pageChange = args.Changes[i];
                switch (pageChange.Type)
                {
                    case PageCacheChangeType.Add:
                    case PageCacheChangeType.Update:
                        if (pageChange.Start > LastPageInCache)
                        {
                            //Completely new pages, so we add new cache entries
                            var change = AddPageRange(pageChange.Start, pageChange.Count);
                            if (change != null) changes.Add(change);
                        }
                        else
                        {
                            if (pageChange.Start + pageChange.Count - 1 <= LastPageInCache)
                            {
                                //All pre-existing pages, so we just update the current cache entries.
                                var change = UpdatePageRange(pageChange.Start, pageChange.Count);
                                if (change != null) changes.Add(change);
                            }
                            else
                            {
                                //Some pre-existing pages, some new.                        
                                RowCacheChange change;
                                change = UpdatePageRange(pageChange.Start, LastPageInCache - pageChange.Start);
                                if (change != null) changes.Add(change);
                                change = AddPageRange(LastPageInCache + 1,
                                    pageChange.Count - (LastPageInCache - pageChange.Start));
                                if (change != null) changes.Add(change);
                            }
                        }

                        break;

                    case PageCacheChangeType.Remove:
                        //If PageCount is now less than the size of our cache due to repagination
                        //we remove the corresponding entries from our row cache.
                        if (PageCache.PageCount - 1 < LastPageInCache)
                        {
                            //Remove pages starting at the first no-longer-existent page.
                            //(PageCache.PageCount now points to the first dead page)
                            var change = TrimPageRange(PageCache.PageCount);
                            if (change != null) changes.Add(change);
                        }

                        //If because of the above trimming we have fewer pages left 
                        //in the document than the columns that were initially requested
                        //We'll need to recalc our layout from scratch.
                        //First we check to see if we have one or fewer rows left.
                        if (_rowCache.Count <= 1)
                            //If we have either no rows left or the remaining row has
                            //less than _layoutColumns pages on it, we need to recalc from the first page.
                            if (_rowCache.Count == 0 || _rowCache[0].PageCount < _layoutColumns)
                                RecalcRows(0, _layoutColumns);

                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(args));
                }
            }

            RowCacheChangedEventArgs newArgs = new(changes);
            RowCacheChanged(this, newArgs);
        }
        else if (_isLayoutRequested)
        {
            //We've had a request to create a layout previously, but didn't have enough pages to do so before.
            //Try it now.
            RecalcRows(_layoutPivotPage, _layoutColumns);
        }
    }

    private void OnPaginationCompleted(object sender, EventArgs args)
    {
        if (_isLayoutRequested)
            //We've had a request to create a layout previously, but we don't have enough
            //pages to do it.  We'll call RecalcRows here which will now properly trim down
            //the column count.                
            RecalcRows(_layoutPivotPage, _layoutColumns);
    }
}

internal class RowInfo
{
    private Size _rowSize;

    public RowInfo()
    {
        //Create our RowSize, which is (0,0) by default.
        _rowSize = new Size(0, 0);
    }

    public Size RowSize => _rowSize;

    public double VerticalOffset { get; set; }

    public int FirstPage { get; set; }

    public int PageCount { get; private set; }

    public void AddPage(Size pageSize)
    {
        //Add the page to this row.
        PageCount++;

        //Update the row's dimensions
        _rowSize.Width += pageSize.Width;
        _rowSize.Height = Math.Max(pageSize.Height, _rowSize.Height);
    }

    public void ClearPages()
    {
        PageCount = 0;
        _rowSize.Width = 0.0;
        _rowSize.Height = 0.0;
    }
}

internal delegate void RowCacheChangedEventHandler(object sender, RowCacheChangedEventArgs e);

internal delegate void RowLayoutCompletedEventHandler(object sender, RowLayoutCompletedEventArgs e);

internal class RowLayoutCompletedEventArgs : EventArgs
{
    public RowLayoutCompletedEventArgs(int pivotRowIndex)
    {
        PivotRowIndex = pivotRowIndex;
    }

    public int PivotRowIndex { get; }
}

internal class RowCacheChangedEventArgs : EventArgs
{
    public RowCacheChangedEventArgs(List<RowCacheChange> changes)
    {
        Changes = changes;
    }

    public List<RowCacheChange> Changes { get; }
}

internal class RowCacheChange
{
    public RowCacheChange(int start, int count)
    {
        Start = start;
        Count = count;
    }

    public int Start { get; }

    public int Count { get; }
}