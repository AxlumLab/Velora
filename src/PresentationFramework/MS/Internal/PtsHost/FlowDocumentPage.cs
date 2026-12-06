// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DocumentPage representing bottomless of finite page of
//              a PTS host (FlowDocument).
//

using System.Collections.ObjectModel;
using System.Threading;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class FlowDocumentPage : DocumentPage, IServiceProvider, IDisposable, IContentHost
{
    private TextPointer _DependentMax;

    private bool _disposed;

    private double _lastFormatWidth;

    private Thickness _pageMargin;

    private Size _partitionSize;


    private PtsPage _ptsPage;

    private TextDocumentView _textView;

    private bool _visualNeedsUpdate;


    internal FlowDocumentPage(StructuralCache structuralCache) : base(null)
    {
        StructuralCache = structuralCache;
        _ptsPage = new PtsPage(structuralCache.Section);
    }


    public override Visual Visual
    {
        get
        {
            if (IsDisposed) return null;
            UpdateVisual();
            return base.Visual;
        }
    }

    internal IEnumerator<IInputElement> HostedElementsCore
    {
        get
        {
            if (IsLayoutDataValid)
            {
                // At this point, we should create TextView if it doesn't exist
                _textView = GetTextView();
                Invariant.Assert(_textView != null && ((ITextView)_textView).TextSegments.Count > 0);
                return new HostedElements(((ITextView)_textView).TextSegments);
            }

            // Return empty collection
            return new HostedElements([]);
        }
    }

    // Floating element list
    internal ReadOnlyCollection<ParagraphResult> FloatingElementResults
    {
        get
        {
            List<ParagraphResult> floatingElements = new(0);
            var floatingElementList = _ptsPage.PageContext.FloatingElementList;
            if (floatingElementList != null)
                for (var i = 0; i < floatingElementList.Count; i++)
                {
                    var paragraphResult = floatingElementList[i].CreateParagraphResult();
                    floatingElements.Add(paragraphResult);
                }

            return new ReadOnlyCollection<ParagraphResult>(floatingElements);
        }
    }


    internal bool UseSizingWorkaroundForTextBox
    {
        get => _ptsPage.UseSizingWorkaroundForTextBox;
        set => _ptsPage.UseSizingWorkaroundForTextBox = value;
    }


    internal Thickness Margin => _pageMargin;

    internal bool IsDisposed => _disposed || StructuralCache.PtsContext.Disposed;

    internal Size ContentSize
    {
        get
        {
            var size = _ptsPage.ContentSize;
            size.Width += _pageMargin.Left + _pageMargin.Right;
            size.Height += _pageMargin.Top + _pageMargin.Bottom;
            return size;
        }
    }

    internal bool FinitePage => _ptsPage.FinitePage;

    internal PageContext PageContext => _ptsPage.PageContext;

    internal bool IncrementalUpdate => _ptsPage.IncrementalUpdate;

    internal StructuralCache StructuralCache { get; private set; }

    internal int FormattedLinesCount { get; private set; }

    internal bool IsLayoutDataValid
    {
        get
        {
            var layoutDataValid = false;
            if (!IsDisposed)
                // In case of any content/properties changes FlowDocument does BreakRecordTable
                // management and disposes any affected pages. So it is unnecessary to check
                // for DtrList of ForceReformat here, because _disposed flag reflects this fact
                // in more granular way.
                layoutDataValid = StructuralCache.FormattingOwner.IsLayoutDataValid;
            return layoutDataValid;
        }
    }

    internal TextPointer DependentMax
    {
        get => _DependentMax;
        set
        {
            if (_DependentMax == null || (value != null && value.CompareTo(_DependentMax) > 0)) _DependentMax = value;
        }
    }

    internal Rect Viewport => new(Size);


    private PageVisual PageVisual => base.Visual as PageVisual;


    IInputElement IContentHost.InputHitTest(Point point)
    {
        return InputHitTestCore(point);
    }

    ReadOnlyCollection<Rect> IContentHost.GetRectangles(ContentElement child)
    {
        // Restrict search to only the text segments in the page's text view. This is not needed for
        // HitTest because it takes only a point
        return GetRectanglesCore(child, true);
    }

    IEnumerator<IInputElement> IContentHost.HostedElements => HostedElementsCore;

    void IContentHost.OnChildDesiredSizeChanged(UIElement child)
    {
        OnChildDesiredSizeChangedCore(child);
    }


    public override void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);

        base.Dispose();
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        if (serviceType == typeof(ITextView))
        {
            _textView ??= new TextDocumentView(this, StructuralCache.TextContainer);

            return _textView;
        }

        return null;
    }

    ~FlowDocumentPage()
    {
        Dispose(false);
    }


    internal void FormatBottomless(Size pageSize, Thickness pageMargin)
    {
        Invariant.Assert(!IsDisposed);

        // Every time full format is done reset formatted lines count to 0.
        FormattedLinesCount = 0;

        // Make sure that PTS limitations are not exceeded.
        TextDpi.EnsureValidPageSize(ref pageSize);
        _pageMargin = pageMargin;
        SetSize(pageSize);

        if (!DoubleUtil.AreClose(_lastFormatWidth, pageSize.Width) ||
            !DoubleUtil.AreClose(_pageMargin.Left, pageMargin.Left) ||
            !DoubleUtil.AreClose(_pageMargin.Right, pageMargin.Right))
            // No incremental update if width changes.
            StructuralCache.InvalidateFormatCache(false);

        _lastFormatWidth = pageSize.Width;

        using (StructuralCache.SetDocumentFormatContext(this))
        {
            OnBeforeFormatPage();

            if (_ptsPage.PrepareForBottomlessUpdate())
            {
                StructuralCache.CurrentFormatContext.PushNewPageData(pageSize, _pageMargin, true, false);
                _ptsPage.UpdateBottomlessPage();
            }
            else
            {
                StructuralCache.CurrentFormatContext.PushNewPageData(pageSize, _pageMargin, false, false);
                _ptsPage.CreateBottomlessPage();
            }

            // In bottomless page scenario, need to update PageSize to reflect
            // calculated size of the page.
            pageSize = _ptsPage.CalculatedSize;
            pageSize.Width += pageMargin.Left + pageMargin.Right;
            pageSize.Height += pageMargin.Top + pageMargin.Bottom;
            SetSize(pageSize);
            SetContentBox(new Rect(pageMargin.Left, pageMargin.Top, _ptsPage.CalculatedSize.Width,
                _ptsPage.CalculatedSize.Height));
            StructuralCache.CurrentFormatContext.PopPageData();

            OnAfterFormatPage();

            StructuralCache.DetectInvalidOperation();
        }
    }

    internal PageBreakRecord FormatFinite(Size pageSize, Thickness pageMargin, PageBreakRecord breakRecord)
    {
        Invariant.Assert(!IsDisposed);

        // Every time full format is done reset formatted lines count to 0.
        FormattedLinesCount = 0;

        // Make sure that PTS limitations are not exceeded.
        TextDpi.EnsureValidPageSize(ref pageSize);
        TextDpi.EnsureValidPageMargin(ref pageMargin, pageSize);

        var pageMarginAdjustment =
            PtsHelper.CalculatePageMarginAdjustment(StructuralCache,
                pageSize.Width - (pageMargin.Left + pageMargin.Right));
        if (!DoubleUtil.IsZero(pageMarginAdjustment))
            // Potentially some FP drift here, as we're anticipating that our column count will now work out exactly. Add a small fraction back to prevent this
            pageMargin.Right += pageMarginAdjustment - pageMarginAdjustment / 100.0;
        _pageMargin = pageMargin;

        SetSize(pageSize);
        SetContentBox(new Rect(pageMargin.Left, pageMargin.Top,
            pageSize.Width - (pageMargin.Left + pageMargin.Right),
            pageSize.Height - (pageMargin.Top + pageMargin.Bottom)));

        using (StructuralCache.SetDocumentFormatContext(this))
        {
            OnBeforeFormatPage();

            if (_ptsPage.PrepareForFiniteUpdate(breakRecord))
            {
                StructuralCache.CurrentFormatContext.PushNewPageData(pageSize, _pageMargin, true, true);
                _ptsPage.UpdateFinitePage(breakRecord);
            }
            else
            {
                StructuralCache.CurrentFormatContext.PushNewPageData(pageSize, _pageMargin, false, true);
                _ptsPage.CreateFinitePage(breakRecord);
            }

            StructuralCache.CurrentFormatContext.PopPageData();

            OnAfterFormatPage();
            StructuralCache.DetectInvalidOperation();
        }

        return _ptsPage.BreakRecord;
    }

    internal void Arrange(Size partitionSize)
    {
        Invariant.Assert(!IsDisposed);

        _partitionSize = partitionSize;

        using (StructuralCache.SetDocumentArrangeContext(this))
        {
            _ptsPage.ArrangePage();
            StructuralCache.DetectInvalidOperation();
        }

        ValidateTextView();
    }

    internal void ForceReformat()
    {
        Invariant.Assert(!IsDisposed);
        // Clear update info for PTS page.
        _ptsPage.ClearUpdateInfo();
        // Force reformat
        StructuralCache.ForceReformat = true;
    }

    internal IInputElement InputHitTestCore(Point point)
    {
        Invariant.Assert(!IsDisposed);

        // Core services require that the IInputElement returned from hittesting
        // is a UIElement or it has a parent that is a UIElement.
        // When using DocumentPageView.DocumentPaginator directly, we may run
        // into case when FlowDocument does not have a logical parent. In
        // such case it is better to disable all core services.
        var frameworkParent = FrameworkElement.GetFrameworkParent(StructuralCache.FormattingOwner);
        if (frameworkParent == null) return null;

        IInputElement ie = null;
        if (IsLayoutDataValid)
        {
            // Transform point to PtsPage coordinate system.
            // NOTE: TransformToAncestor is safe (will never throw an exception).
            var transform = PageVisual.Child.TransformToAncestor(PageVisual);
            transform = transform.Inverse;

            // Hittest PtsPage only when transform can be inverted in order to calculate
            // point within PtsPage. If transform cannot be inverted, return the owner of this page.
            if (transform != null)
            {
                point = transform.Transform(point);
                ie = _ptsPage.InputHitTest(point);
            }
        }

        return ie ?? StructuralCache.FormattingOwner;
    }

    internal ReadOnlyCollection<Rect> GetRectanglesCore(ContentElement child, bool isLimitedToTextView)
    {
        Invariant.Assert(!IsDisposed);

        List<Rect> rectangles = new();
        Debug.Assert(child != null);
        if (IsLayoutDataValid)
        {
            var elementStart = FindElementPosition(child, isLimitedToTextView);
            if (elementStart != null)
            {
                // Element exists within this Page, calculate its length
                var elementStartOffset = StructuralCache.TextContainer.Start.GetOffsetToPosition(elementStart);
                var elementLength = 1;
                if (child is TextElement)
                {
                    TextPointer elementEnd = new(((TextElement)child).ElementEnd);
                    elementLength = elementStart.GetOffsetToPosition(elementEnd);
                }

                rectangles = _ptsPage.GetRectangles(child, elementStartOffset, elementLength);
            }
        }

        if (PageVisual != null && rectangles.Count > 0)
        {
            List<Rect> transformedRectangles = new(rectangles.Count);
            // NOTE: TransformToAncestor is safe (will never throw an exception).
            var transform = PageVisual.Child.TransformToAncestor(PageVisual);

            for (var index = 0; index < rectangles.Count; index++)
                transformedRectangles.Add(transform.TransformBounds(rectangles[index]));

            rectangles = transformedRectangles;
        }

        // We should never return null for rectangles from public API, only empty ArrayList
        Invariant.Assert(rectangles != null);

        return new ReadOnlyCollection<Rect>(rectangles);
    }

    internal void OnChildDesiredSizeChangedCore(UIElement child)
    {
        StructuralCache.FormattingOwner.OnChildDesiredSizeChanged(child);
    }

    internal ReadOnlyCollection<ColumnResult> GetColumnResults(out bool hasTextContent)
    {
        Invariant.Assert(!IsDisposed);
        List<ColumnResult> columnResults = new(0);

        // hasTextContent is set to true if any of the columns in the page has text content. This is determined by checking the columns'
        // paragraph collections
        hasTextContent = false;

        // There are 3 cases:
        // (1) PTS page is not created - no columns are available.
        // (2) PTS page - use page PTS APIs to get columns.
        if (_ptsPage.PageHandle == IntPtr.Zero)
        {
            // (1) PTS page is not created
        }
        else
        {
            // (2) PTS page - use page PTS APIs to get columns.
            PTS.Validate(PTS.FsQueryPageDetails(StructuralCache.PtsContext.Context, _ptsPage.PageHandle,
                out var pageDetails));

            // There are 2 different types of PTS page:
            // (a) simple page (contains only one track) - 1 column.
            // (b) complex page (contains header, page body, footnotes and footer) - get columns
            //     from the page body.
            if (PTS.ToBoolean(pageDetails.fSimple))
            {
                // (a) simple page (contains only one track) - 1 column.
                PTS.Validate(PTS.FsQueryTrackDetails(StructuralCache.PtsContext.Context,
                    pageDetails.u.simple.trackdescr.pfstrack, out var trackDetails));
                if (trackDetails.cParas > 0)
                {
                    columnResults = new List<ColumnResult>(1);
                    ColumnResult columnResult = new(this, ref pageDetails.u.simple.trackdescr, new Vector());
                    columnResults.Add(columnResult);
                    if (columnResult.HasTextContent) hasTextContent = true;
                }
            }
            else if (pageDetails.u.complex.cSections > 0)
            {
                // (b) complex page (contains header, page body, footnotes and footer) - get columns
                //     from the page body.
                Debug.Assert(pageDetails.u.complex.cSections == 1); // Only one section is supported right now.

                // Retrieve description for each section.
                PtsHelper.SectionListFromPage(StructuralCache.PtsContext, _ptsPage.PageHandle, ref pageDetails,
                    out var arraySectionDesc);

                // Get section details
                PTS.Validate(PTS.FsQuerySectionDetails(StructuralCache.PtsContext.Context,
                    arraySectionDesc[0].pfssection, out var sectionDetails));

                // There are 2 types of sections:
                // (1) with page notes - footnotes in section treated as endnotes
                // (2) with column notes - footnotes in section treated as column notes
                if (PTS.ToBoolean(sectionDetails.fFootnotesAsPagenotes))
                {
                    // (1) with page notes - footnotes in section treated as endnotes
                    Debug.Assert(sectionDetails.u.withpagenotes.cEndnoteColumns ==
                                 0); // Footnotes are not supported yet.

                    Debug.Assert(sectionDetails.u.withpagenotes.cSegmentDefinedColumnSpanAreas == 0);
                    Debug.Assert(sectionDetails.u.withpagenotes.cHeightDefinedColumnSpanAreas == 0);

                    // cBasicColumns == 0, means that section content is empty.
                    // In such case there is nothing to render.
                    if (sectionDetails.u.withpagenotes.cBasicColumns > 0)
                    {
                        // Retrieve description for each column.
                        PtsHelper.TrackListFromSection(StructuralCache.PtsContext, arraySectionDesc[0].pfssection,
                            ref sectionDetails, out var arrayColumnDesc);

                        columnResults = new List<ColumnResult>(sectionDetails.u.withpagenotes.cBasicColumns);
                        for (var i = 0; i < arrayColumnDesc.Length; i++)
                        {
                            var columnDesc = arrayColumnDesc[i];

                            // Column may have null track, in which case we should not add it
                            if (columnDesc.pfstrack != IntPtr.Zero)
                            {
                                PTS.Validate(PTS.FsQueryTrackDetails(StructuralCache.PtsContext.Context,
                                    columnDesc.pfstrack, out var trackDetails));
                                if (trackDetails.cParas > 0)
                                {
                                    ColumnResult columnResult = new(this, ref columnDesc, new Vector());
                                    columnResults.Add(columnResult);
                                    if (columnResult.HasTextContent) hasTextContent = true;
                                }
                            }
                        }
                    }
                    // else; section empty => no columns
                }
                else
                {
                    // (2) with column notes - footnotes in section treated as column notes
                    Debug.Assert(false); // Complex columns are not supported yet.
                }
            }
        }

        Invariant.Assert(columnResults != null);
        return new ReadOnlyCollection<ColumnResult>(columnResults);
    }

    internal TextContentRange GetTextContentRangeFromColumn(IntPtr pfstrack)
    {
        Invariant.Assert(!IsDisposed);
        // Get track details
        PTS.Validate(PTS.FsQueryTrackDetails(StructuralCache.PtsContext.Context, pfstrack, out var trackDetails));

        // Combine ranges from all nested paragraphs.
        TextContentRange textContentRange = new();
        if (trackDetails.cParas != 0)
        {
            PtsHelper.ParaListFromTrack(StructuralCache.PtsContext, pfstrack, ref trackDetails, out var arrayParaDesc);

            // Merge TextContentRanges for all paragraphs
            BaseParaClient paraClient;
            for (var i = 0; i < arrayParaDesc.Length; i++)
            {
                paraClient =
                    StructuralCache.PtsContext.HandleToObject(arrayParaDesc[i].pfsparaclient) as BaseParaClient;
                PTS.ValidateHandle(paraClient);
                textContentRange.Merge(paraClient.GetTextContentRange());
            }
        }

        return textContentRange;
    }

    internal ReadOnlyCollection<ParagraphResult> GetParagraphResultsFromColumn(IntPtr pfstrack, Vector parentOffset,
        out bool hasTextContent)
    {
        Invariant.Assert(!IsDisposed);
        // Get track details
        PTS.Validate(PTS.FsQueryTrackDetails(StructuralCache.PtsContext.Context, pfstrack, out var trackDetails));
        hasTextContent = false;

        if (trackDetails.cParas == 0) return [];

        PtsHelper.ParaListFromTrack(StructuralCache.PtsContext, pfstrack, ref trackDetails, out var arrayParaDesc);

        List<ParagraphResult> paragraphResults = new(arrayParaDesc.Length);
        for (var i = 0; i < arrayParaDesc.Length; i++)
        {
            var paraClient =
                StructuralCache.PtsContext.HandleToObject(arrayParaDesc[i].pfsparaclient) as BaseParaClient;
            PTS.ValidateHandle(paraClient);
            var paragraphResult = paraClient.CreateParagraphResult();
            if (paragraphResult.HasTextContent) hasTextContent = true;
            paragraphResults.Add(paragraphResult);
        }

        return new ReadOnlyCollection<ParagraphResult>(paragraphResults);
    }

    internal void OnFormatLine()
    {
        Invariant.Assert(!IsDisposed);
        ++FormattedLinesCount;
    }

    internal void EnsureValidVisuals()
    {
        Invariant.Assert(!IsDisposed);
        UpdateVisual();
    }

    internal void UpdateViewport(ref PTS.FSRECT viewport, bool drawBackground)
    {
        Rect contentViewport;

        // Transform point to PtsPage coordinate system.
        // NOTE: TransformToAncestor is safe (will never throw an exception).
        var transform = PageVisual.Child.TransformToAncestor(PageVisual);
        transform = transform.Inverse;

        contentViewport = viewport.FromTextDpi();
        if (transform != null) contentViewport = transform.TransformBounds(contentViewport);

        if (!IsDisposed)
        {
            // Draw background
            if (drawBackground)
                PageVisual.DrawBackground(
                    (Brush)StructuralCache.PropertyOwner.GetValue(FlowDocument.BackgroundProperty), contentViewport);

            using (StructuralCache.SetDocumentVisualValidationContext(this))
            {
                PTS.FSRECT contentViewportTextDpi = new(contentViewport);
                _ptsPage.UpdateViewport(ref contentViewportTextDpi);

                StructuralCache.DetectInvalidOperation();
            }

            ValidateTextView();
        }
    }


    private void Dispose(bool disposing)
    {
        // Do actual dispose only once.
        if (!Interlocked.CompareExchange(ref _disposed, true, false))
        {
            if (disposing)
            {
                // Clear content of the root visual
                if (PageVisual != null)
                {
                    // Disconnect all embedded visuals (UIElements) to make sure that
                    // they are not part of visual tree when page is destroyed.
                    // This is necessary for building proper event route, because
                    // BuildRoute prefers visual tree.
                    DestroyVisualLinks(PageVisual);

                    // Clear its drawing context and children collection.
                    PageVisual.Children.Clear();
                    PageVisual.ClearDrawingContext();
                }

                // Dispose PTS page
                _ptsPage?.Dispose();
            }

            try
            {
                if (disposing)
                    // Notify interested parties about disposal of the page.
                    OnPageDestroyed(EventArgs.Empty);
            }
            finally
            {
                _ptsPage = null;
                StructuralCache = null;
                _textView = null;
                _DependentMax = null;
            }
        }
    }

    private void UpdateVisual()
    {
        if (PageVisual == null) SetVisual(new PageVisual(this));
        if (_visualNeedsUpdate)
        {
            // Draw background
            PageVisual.DrawBackground((Brush)StructuralCache.PropertyOwner.GetValue(FlowDocument.BackgroundProperty),
                new Rect(_partitionSize));

            // Connect visual created by PTS page.
            ContainerVisual pageVisual = null;
            using (StructuralCache.SetDocumentVisualValidationContext(this))
            {
                pageVisual = _ptsPage.GetPageVisual(); // This method will update the visual tree if necessary.
                StructuralCache.DetectInvalidOperation();
            }

            PageVisual.Child = pageVisual; // No-op if already connected.

            // DocumentPage.Visual for printing scenarions needs to be always returned
            // in LeftToRight FlowDirection. Hence, if the document is RightToLeft,
            // mirroring transform need to be applied to the content of DocumentPage.Visual.
            var flowdirection =
                (FlowDirection)StructuralCache.PropertyOwner.GetValue(FlowDocument.FlowDirectionProperty);
            PtsHelper.UpdateMirroringTransform(FlowDirection.LeftToRight, flowdirection, pageVisual, Size.Width);

            // Clear update info for PTS page.
            using (StructuralCache.SetDocumentVisualValidationContext(this))
            {
                _ptsPage.ClearUpdateInfo();
                StructuralCache.DetectInvalidOperation();
            }

            _visualNeedsUpdate = false;
        }
    }

    private void OnBeforeFormatPage()
    {
        if (_visualNeedsUpdate)
            // Clear update info for PTS page.
            _ptsPage.ClearUpdateInfo();
    }

    private void OnAfterFormatPage()
    {
        _textView?.Invalidate();
        _visualNeedsUpdate = true;
    }


    private TextPointer FindElementPosition(IInputElement e, bool isLimitedToTextView)
    {
        // Parameter validation
        Debug.Assert(e != null);

        // Validate that this function is only called when a TextContainer exists as complex content
        Debug.Assert(StructuralCache.TextContainer is not null);

        TextPointer elementPosition = null;

        // If e is a TextElement we can optimize by checking its TextContainer
        if (e is TextElement)
        {
            if ((e as TextElement).TextContainer == StructuralCache.TextContainer)
                // Element found
                elementPosition = new TextPointer((e as TextElement).ElementStart);
            // else: elementPosition stays null
        }
        else
        {
            // Else: search for e in the complex content
            if (!(StructuralCache.TextContainer.Start is not null) ||
                !(StructuralCache.TextContainer.End is not null))
                // Invalid TextContainer, don't search
                return null;

            TextPointer searchPosition = new(StructuralCache.TextContainer.Start);
            while (elementPosition == null &&
                   ((ITextPointer)searchPosition).CompareTo(StructuralCache.TextContainer.End) < 0)
            {
                // Search each position in _structuralCache.TextContainer for the element
                switch (searchPosition.GetPointerContext(LogicalDirection.Forward))
                {
                    case TextPointerContext.EmbeddedElement:
                        var embeddedObject = searchPosition.GetAdjacentElement(LogicalDirection.Forward);
                        if (embeddedObject is ContentElement or UIElement)
                            if (embeddedObject == e as ContentElement || embeddedObject == e as UIElement)
                                // Element found. Stop searching
                                elementPosition = new TextPointer(searchPosition);

                        break;
                }

                searchPosition.MoveToNextContextPosition(LogicalDirection.Forward);
            }
        }

        // If the element was found, check if we are limited to text view
        if (elementPosition != null)
            if (isLimitedToTextView)
            {
                // At this point, we should create TextView if it doesn't exist
                _textView = GetTextView();
                Invariant.Assert(_textView != null);
                // Check all segements in text view for position
                for (var segmentIndex = 0; segmentIndex < ((ITextView)_textView).TextSegments.Count; segmentIndex++)
                    if (((ITextPointer)elementPosition).CompareTo(((ITextView)_textView).TextSegments[segmentIndex]
                            .Start) >= 0 &&
                        ((ITextPointer)elementPosition).CompareTo(((ITextView)_textView).TextSegments[segmentIndex]
                            .End) < 0)
                        // Element lies within a segment. Return position
                        return elementPosition;

                // Element not found in all segments of TextView. Set position to null
                elementPosition = null;
            }

        return elementPosition;
    }

    private void DestroyVisualLinks(ContainerVisual visual)
    {
        var vc = visual.Children;
        if (vc != null)
            for (var index = 0; index < vc.Count; index++)
                if (vc[index] is UIElementIsland)
                {
                    vc.RemoveAt(index);
                }
                else
                {
                    Invariant.Assert(vc[index] is ContainerVisual,
                        "The children should always derive from ContainerVisual");
                    DestroyVisualLinks((ContainerVisual)vc[index]);
                }
    }

    private void ValidateTextView()
    {
        _textView?.OnUpdated();
    }

    private TextDocumentView GetTextView()
    {
        var textView = (TextDocumentView)((IServiceProvider)this).GetService(typeof(ITextView));
        Invariant.Assert(textView != null);
        return textView;
    }
}