// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Bottomless content formatter associated with FlowDocument.
//

using System.Windows;
using System.Windows.Documents;
using MS.Internal.PtsHost;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;
// Size
// FlowDocument
// FlowDocumentPage

// PTS

namespace MS.Internal.Documents;

internal class FlowDocumentFormatter : IFlowDocumentFormatter
{
    private const double _defaultWidth = 500.0;


    private readonly FlowDocument _document;

    private bool _arrangedAfterFormat;

    private bool _isContentFormatValid;

    private bool _lastFormatSuccessful;


    internal FlowDocumentFormatter(FlowDocument document)
    {
        _document = document;
        DocumentPage = new FlowDocumentPage(_document.StructuralCache);
    }


    internal FlowDocumentPage DocumentPage { get; }


    void IFlowDocumentFormatter.OnContentInvalidated(bool affectsLayout)
    {
        // If change happens before we've been arranged, we need to do a full reformat
        if (affectsLayout)
        {
            if (!_arrangedAfterFormat) _document.StructuralCache.InvalidateFormatCache(true);
            _isContentFormatValid = false;
        }

        if (ContentInvalidated != null) ContentInvalidated(this, EventArgs.Empty);
    }

    void IFlowDocumentFormatter.OnContentInvalidated(bool affectsLayout, ITextPointer start, ITextPointer end)
    {
        ((IFlowDocumentFormatter)this).OnContentInvalidated(affectsLayout);
    }

    void IFlowDocumentFormatter.Suspend()
    {
        if (Suspended != null) Suspended(this, EventArgs.Empty);
    }

    bool IFlowDocumentFormatter.IsLayoutDataValid
    {
        get
        {
            // Layout is clean only when the page is calculated and it
            // is in the clean state - there are no pending changes that affect layout.
            //
            // Hittest can be called with invalid arrange. This happens in
            // following situation:
            //   Something is causing to call InvalidateTree and eventually 
            //   InvalidateAllProperties will be called in such case. In responce
            //   to that following properties are invalidated:
            //   * ClipToBounds - invalidates arrange
            //   * IsEnabled - calls MouseDevice.Synchronize and it will eventually
            //     do hittesting.
            //
            // OR
            //   TextContainer sends Changing event, which invalidates measure,
            //   but we have not yet received a matching Changed event.
            //
            // So, it is possible to receive hittesting request on dirty layout.
            var layoutValid = DocumentPage != null &&
                              _document.StructuralCache.IsFormattedOnce &&
                              !_document.StructuralCache.ForceReformat &&
                              _isContentFormatValid &&
                              !_document.StructuralCache.IsContentChangeInProgress &&
                              !_document.StructuralCache.IsFormattingInProgress;

            return layoutValid;
        }
    }


    internal void Format(Size constraint)
    {
        Thickness pageMargin;
        Size pageSize;

        // Reentrancy check.
        if (_document.StructuralCache.IsFormattingInProgress)
            throw new InvalidOperationException(SR.FlowDocumentFormattingReentrancy);
        if (_document.StructuralCache.IsContentChangeInProgress)
            throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);

        // Check if we can continue with formatting without nuking incremental udpate info.
        if (_document.StructuralCache.IsFormattedOnce)
        {
            if (!_lastFormatSuccessful)
                // We cannot resolve update info if last formatting was unsuccessful.
                _document.StructuralCache.InvalidateFormatCache(true);
            if (!_arrangedAfterFormat &&
                (!_document.StructuralCache.ForceReformat || !_document.StructuralCache.DestroyStructure))
            {
                // Need to clear update info by running arrange process.
                // This is necessary, because Format may be called more than once
                // before Arrange is called. But PTS is not able to merge update info.
                // To protect against loosing incremental changes delta, need
                // to arrange the page and create all necessary visuals.
                DocumentPage.Arrange(DocumentPage.ContentSize);
                DocumentPage.EnsureValidVisuals();
            }
        }

        _arrangedAfterFormat = false;
        _lastFormatSuccessful = false;
        _isContentFormatValid = false;

        pageSize = ComputePageSize(constraint);
        pageMargin = ComputePageMargin();

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy.
        using (_document.Dispatcher.DisableProcessing())
        {
            _document.StructuralCache.IsFormattingInProgress = true; // Set reentrancy flag.
            try
            {
                _document.StructuralCache.BackgroundFormatInfo.ViewportHeight = constraint.Height;
                DocumentPage.FormatBottomless(pageSize, pageMargin);
            }
            finally
            {
                _document.StructuralCache.IsFormattingInProgress = false; // Clear reentrancy flag.
            }
        }

        _lastFormatSuccessful = true;
    }

    internal void Arrange(Size arrangeSize, Rect viewport)
    {
        Invariant.Assert(_document.StructuralCache.DtrList == null || _document.StructuralCache.DtrList.Length == 0 ||
                         (_document.StructuralCache.DtrList.Length == 1 && _document.StructuralCache
                             .BackgroundFormatInfo.DoesFinalDTRCoverRestOfText));

        // Arrange the content and create visual tree.
        DocumentPage.Arrange(arrangeSize);
        DocumentPage.EnsureValidVisuals();
        _arrangedAfterFormat = true;

        // Render content only for the current viewport.
        if (viewport.IsEmpty)
            viewport = new Rect(0, 0, arrangeSize.Width, _document.StructuralCache.BackgroundFormatInfo.ViewportHeight);
        PTS.FSRECT fsrectViewport = new(viewport);
        DocumentPage.UpdateViewport(ref fsrectViewport, true);

        _isContentFormatValid = true;
    }


    internal event EventHandler ContentInvalidated;

    internal event EventHandler Suspended;


    private Size ComputePageSize(Size constraint)
    {
        double max, min;
        Size pageSize = new(_document.PageWidth, double.PositiveInfinity);
        if (double.IsNaN(pageSize.Width))
        {
            pageSize.Width = constraint.Width;
            max = _document.MaxPageWidth;
            if (pageSize.Width > max) pageSize.Width = max;
            min = _document.MinPageWidth;
            if (pageSize.Width < min) pageSize.Width = min;
        }

        // If the width is Double.PositiveInfinity, crop it to predefined value.
        if (double.IsPositiveInfinity(pageSize.Width)) pageSize.Width = _defaultWidth;
        return pageSize;
    }

    private Thickness ComputePageMargin()
    {
        var lineHeight = DynamicPropertyReader.GetLineHeightValue(_document);
        var pageMargin = _document.PagePadding;

        // If Padding value is 'Auto', treat it as 1*LineHeight.
        if (double.IsNaN(pageMargin.Left)) pageMargin.Left = lineHeight;
        if (double.IsNaN(pageMargin.Top)) pageMargin.Top = lineHeight;
        if (double.IsNaN(pageMargin.Right)) pageMargin.Right = lineHeight;
        if (double.IsNaN(pageMargin.Bottom)) pageMargin.Bottom = lineHeight;
        return pageMargin;
    }
}