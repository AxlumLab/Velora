// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Wrapper for PTS page. 
//

using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal class PtsPage : IDisposable
{
    private static readonly DispatcherOperationCallback BackgroundUpdateCallback = BackgroundFormatStatic;


    private readonly Section _section;

    private DispatcherOperation _backgroundFormatOperation;

    private Size _calculatedSize;

    private Size _contentSize;

    private bool _disposed;


    internal bool _useSizingWorkaroundForTextBox;

    private ContainerVisual _visual;


    internal PtsPage(Section section) : this()
    {
        _section = section;
    }

    private PtsPage()
    {
        PageHandle = IntPtr.Zero;
    }


    internal PageBreakRecord BreakRecord { get; private set; }

    internal Size CalculatedSize => _calculatedSize;

    internal Size ContentSize => _contentSize;

    internal bool FinitePage { get; private set; }

    internal PageContext PageContext { get; } = new();

    internal bool IncrementalUpdate { get; private set; }

    internal PtsContext PtsContext => _section.PtsContext;

    internal IntPtr PageHandle { get; private set; }

    internal bool UseSizingWorkaroundForTextBox
    {
        get => _useSizingWorkaroundForTextBox;
        set => _useSizingWorkaroundForTextBox = value;
    }


    private bool IsEmpty => PageHandle == IntPtr.Zero;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    ~PtsPage()
    {
        Dispose(false);
    }


    // Prepare for incremental update process. If update is not possible
    // make sure that structural cache is in clean state.
    //
    // Following logic is used for to prepare for reformat/update:
    // a) if _ptsPage == NULL,  full format + clear NameTable(from DTRs) + clear DTRs
    // b) if NameTable == NULL, full format + clear DTRs (covered by a))
    // c) if ForceReformat,     full format + clear DTRs + clear NameTable
    // e) otherwise,            update
    //
    // Allow incremental update if there is a page previously created
    // and ForceReformat flag is not set.
    // Before formatting needs to make sure that following is done:
    // 1) If ForceReformat is true, clear entire NameTable.
    // 2) If there is existing DTR and update is not possible,
    //    invalidate NameTable from the firts position
    //    stored in DTR list, then clear DTR list.
    //
    // Returns: 'true' if can do incremental update.
    internal bool PrepareForBottomlessUpdate()
    {
        var canUpdate = !IsEmpty;

        if (!_section.CanUpdate)
        {
            // Main text segment is null for section, no update possible.
            canUpdate = false;
        }
        else if (_section.StructuralCache != null)
        {
            // No update is possible when ForceReformat flag is set.
            // Clear update information and clear entire NameTable.
            if (_section.StructuralCache.ForceReformat)
            {
                canUpdate = false;
                _section.StructuralCache.ClearUpdateInfo(true);
            }
            else if (_section.StructuralCache.DtrList != null)
            {
                // If there is DRT list and the page cannot be updated, 
                // invalidate entire NameTable starting from the position 
                // of the first DTR.
                // Then clear update info.
                if (!canUpdate)
                {
                    _section.InvalidateStructure();
                    _section.StructuralCache.ClearUpdateInfo(false);
                }
            }
            // else the NameTable is in a valid state.
        }

        return canUpdate;
    }

    // Prepare for incremental update process of a finite page. Finite 
    // page incremental is always done by PTS as full format with change
    // delta exposed through queries.
    // Allow incremental update if there is a page previously created.
    // Before formatting needs to make sure that following is done:
    // a) If ForceReformat is true, clear entire NameTable (reformat needs to
    //    start from the first page).
    // b) If there is existing DTR, invalidate NameTable from the firts position
    //    stored in DTR list, then clear DTR list.
    // NOTE: If ForceReformat is false and DTR list is null, it means that 
    //       existing NameTable is in a valid state, and format can be done using
    //       cached portion of the NameTable.
    //
    //      breakRecord - PageBreakRecord describing start position of the page.
    //
    // Returns: 'true' if can do incremental update.
    internal bool PrepareForFiniteUpdate(PageBreakRecord breakRecord)
    {
        var canUpdate = !IsEmpty;
#if DEBUG
        Debug.Assert(!canUpdate || _section.CanUpdate);
#endif
        if (_section.StructuralCache != null)
        {
            // No update is possible when ForceReformat flag is set.
            // Clear update information and clear entire NameTable.
            if (_section.StructuralCache.ForceReformat)
            {
                canUpdate = false;
                Debug.Assert(breakRecord == null || !_section.StructuralCache.DestroyStructure,
                    "Cannot format from dirty break record unless StructuralCache.DestroyStructure is not set.");

                _section.InvalidateStructure();
                // Update structural cache info. The DestroyStructureCache parameter is set to true if
                // the name table is not preserved. If the name table is to be preserved, e.g. for highlight
                // changed, we do not clear structure cache
                _section.StructuralCache.ClearUpdateInfo( /*destroy structure cache:*/
                    _section.StructuralCache.DestroyStructure);
            }
            // If there is DRT list, invalidate entire NameTable starting from the 
            // position of the first DTR.
            // Then clear update info, if incremental update is not possible.
            else if (_section.StructuralCache.DtrList != null)
            {
                _section.InvalidateStructure();
                if (!canUpdate) _section.StructuralCache.ClearUpdateInfo(false);
            }
            // The NameTable is in a valid state, but cannot do incremental update, because
            // there is no DTR stored anymore.
            else
            {
                canUpdate = false;
                _section.StructuralCache.ClearUpdateInfo(false);
            }
        }

        return canUpdate;
    }

    internal IInputElement InputHitTest(Point p)
    {
        IInputElement ie = null;
        if (!IsEmpty)
        {
            var pt = TextDpi.ToTextPoint(p);
            ie = InputHitTestPage(pt);
        }

        return ie;
    }

    internal List<Rect> GetRectangles(ContentElement e, int start, int length)
    {
        List<Rect> rectangles = new();
        if (!IsEmpty) rectangles = GetRectanglesInPage(e, start, length);
        return rectangles;
    }

    private static object BackgroundFormatStatic(object arg)
    {
        Invariant.Assert(arg is PtsPage);
        ((PtsPage)arg).BackgroundFormat();
        return null;
    }

    private void BackgroundFormat()
    {
        var formattingOwner = _section.StructuralCache.FormattingOwner;

        if (formattingOwner.Formatter is FlowDocumentFormatter)
            _section.StructuralCache.BackgroundFormatInfo.BackgroundFormat(formattingOwner.BottomlessFormatter,
                false /* ignoreThrottle */);
    }

    private void DeferFormattingToBackground()
    {
        var cpLast = _section.StructuralCache.BackgroundFormatInfo.CPInterrupted;
        var cpTextContainer = _section.StructuralCache.BackgroundFormatInfo.CchAllText;

        DirtyTextRange dtr = new(cpLast, cpTextContainer - cpLast, cpTextContainer - cpLast);
        _section.StructuralCache.AddDirtyTextRange(dtr);

        _backgroundFormatOperation =
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, BackgroundUpdateCallback, this);
    }

    internal void CreateBottomlessPage()
    {
        OnBeforeFormatPage(false, false);

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Start,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        var fserr = PTS.FsCreatePageBottomless(PtsContext.Context, _section.Handle, out var formattingResult,
            out var ptsPage);
        if (fserr != PTS.fserrNone)
        {
            // Formatting failed and ptsPage may be set to a partially formatted page. Set value to IntPtr.Zero
            PageHandle = IntPtr.Zero;
            PTS.ValidateAndTrace(fserr, PtsContext);
        }
        else
        {
            // Formatting succeeded. Set page value
            PageHandle = ptsPage;
        }

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Stop,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        OnAfterFormatPage(true, false);

        if (formattingResult == PTS.FSFMTRBL.fmtrblInterrupted) DeferFormattingToBackground();
    }

    internal void UpdateBottomlessPage()
    {
        if (IsEmpty) return;

        OnBeforeFormatPage(false, true);

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Start,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        var fserr = PTS.FsUpdateBottomlessPage(PtsContext.Context, PageHandle, _section.Handle,
            out var formattingResult);
        if (fserr != PTS.fserrNone)
        {
            // Do inplace cleanup.
            DestroyPage();

            // Generic error handling.
            PTS.ValidateAndTrace(fserr, PtsContext);
        }

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Stop,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        OnAfterFormatPage(true, true);

        if (formattingResult == PTS.FSFMTRBL.fmtrblInterrupted) DeferFormattingToBackground();
    }

    internal void CreateFinitePage(PageBreakRecord breakRecord)
    {
        OnBeforeFormatPage(true, false);

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Start,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        // Retrieve PTS break record
        var brIn = breakRecord != null ? breakRecord.BreakRecord : IntPtr.Zero;

        // Create finite page and update layout size information
        var fserr = PTS.FsCreatePageFinite(PtsContext.Context, brIn, _section.Handle, out var formattingResult,
            out var ptsPage, out var brOut);
        if (fserr != PTS.fserrNone)
        {
            // Formatting failed and ptsPage may be set to a partially formatted page. Set value to IntPtr.Zero
            PageHandle = IntPtr.Zero;
            brOut = IntPtr.Zero;
            PTS.ValidateAndTrace(fserr, PtsContext);
        }
        else
        {
            PageHandle = ptsPage;
        }

        if (brOut != IntPtr.Zero)
        {
            var structuralCache = _section.StructuralCache;
            if (structuralCache != null)
                BreakRecord = new PageBreakRecord(PtsContext, brOut,
                    breakRecord != null ? breakRecord.PageNumber + 1 : 1);
        }

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Stop,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        OnAfterFormatPage(true, false);
    }

    internal void UpdateFinitePage(PageBreakRecord breakRecord)
    {
        if (IsEmpty) return;

        OnBeforeFormatPage(true, true);

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Start,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        // Retrieve PTS break record
        var brIn = breakRecord != null ? breakRecord.BreakRecord : IntPtr.Zero;

        // Create finite page and update layout size information
        var fserr = PTS.FsUpdateFinitePage(PtsContext.Context, PageHandle, brIn,
            _section.Handle, out var formattingResult, out var brOut);

        if (fserr != PTS.fserrNone)
        {
            // Do inplace cleanup.
            DestroyPage();

            // Generic error handling.
            PTS.ValidateAndTrace(fserr, PtsContext);
        }

        if (brOut != IntPtr.Zero)
        {
            var structuralCache = _section.StructuralCache;
            if (structuralCache != null)
                BreakRecord = new PageBreakRecord(PtsContext, brOut,
                    breakRecord != null ? breakRecord.PageNumber + 1 : 1);
        }

        if (TracePageFormatting.IsEnabled)
            TracePageFormatting.Trace(
                TraceEventType.Stop,
                TracePageFormatting.FormatPage,
                PageContext,
                PtsContext);

        OnAfterFormatPage(true, true);
    }

    internal void ArrangePage()
    {
        if (IsEmpty) return;

        _section.UpdateSegmentLastFormatPositions();

        // Get page details
        PTS.Validate(PTS.FsQueryPageDetails(PtsContext.Context, PageHandle, out var pageDetails));


        // Arrange page content. Page content may be simple or complex -
        // depending of set of features used in the content of the page.
        // (1) simple page (contains only one track)
        // (2) complex page (contains header, page body (list of sections), footnotes and footer)
        if (PTS.ToBoolean(pageDetails.fSimple))
        {
            // (1) simple page (contains only one track)
            // Exceptions don't need to pop, as the top level arrange context will be nulled out if thrown.
            _section.StructuralCache.CurrentArrangeContext.PushNewPageData(PageContext,
                pageDetails.u.simple.trackdescr.fsrc, FinitePage);

            PtsHelper.ArrangeTrack(PtsContext, ref pageDetails.u.simple.trackdescr,
                PTS.FlowDirectionToFswdir(_section.StructuralCache.PageFlowDirection));

            _section.StructuralCache.CurrentArrangeContext.PopPageData();
        }
        else
        {
            // (2) complex page (contains header, page body (list of sections), footnotes and footer)
            //     NOTE: only page body (list of sections is currently supported).
            //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fTopBottomHeaderFooter), ErrorHandler.NotSupportedHeadersFooters);
            //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fJustified), ErrorHandler.NotSupportedVerticalJustify);
            ErrorHandler.Assert(pageDetails.u.complex.cFootnoteColumns == 0, ErrorHandler.NotSupportedFootnotes);

            // cSections == 0, means that page body content is empty.
            if (pageDetails.u.complex.cSections != 0)
            {
                // Retrieve description for each section.
                PtsHelper.SectionListFromPage(PtsContext, PageHandle, ref pageDetails, out var arraySectionDesc);

                // Arrange each section
                for (var index = 0; index < arraySectionDesc.Length; index++)
                    ArrangeSection(ref arraySectionDesc[index]);
            }
        }
    }

    internal void UpdateViewport(ref PTS.FSRECT viewport)
    {
        if (!IsEmpty)
        {
            // Get page details
            PTS.Validate(PTS.FsQueryPageDetails(PtsContext.Context, PageHandle, out var pageDetails));

            // Arrange page content. Page content may be simple or complex -
            // depending of set of features used in the content of the page.
            // (1) simple page (contains only one track)
            // (2) complex page (contains header, page body (list of sections), footnotes and footer)
            if (PTS.ToBoolean(pageDetails.fSimple))
            {
                // (1) simple page (contains only one track)

                PtsHelper.UpdateViewportTrack(PtsContext, ref pageDetails.u.simple.trackdescr, ref viewport);
            }
            else
            {
                // (2) complex page (contains header, page body (list of sections), footnotes and footer)
                //     NOTE: only page body (list of sections is currently supported).
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fTopBottomHeaderFooter), ErrorHandler.NotSupportedHeadersFooters);
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fJustified), ErrorHandler.NotSupportedVerticalJustify);
                ErrorHandler.Assert(pageDetails.u.complex.cFootnoteColumns == 0, ErrorHandler.NotSupportedFootnotes);

                // cSections == 0, means that page body content is empty.
                if (pageDetails.u.complex.cSections != 0)
                {
                    // Retrieve description for each section.
                    PtsHelper.SectionListFromPage(PtsContext, PageHandle, ref pageDetails, out var arraySectionDesc);

                    // Arrange each section
                    for (var index = 0; index < arraySectionDesc.Length; index++)
                        UpdateViewportSection(ref arraySectionDesc[index], ref viewport);
                }
            }
        }
    }

    internal void ClearUpdateInfo()
    {
        if (!IsEmpty)
            // Clear any incremental update state acummulated during update process.
            PTS.Validate(PTS.FsClearUpdateInfoInPage(PtsContext.Context, PageHandle), PtsContext);
    }

    internal ContainerVisual GetPageVisual()
    {
        _visual ??= new ContainerVisual();
        if (!IsEmpty)
            UpdatePageVisuals(_calculatedSize);
        else
            _visual.Children.Clear();
        return _visual;
    }


    private void Dispose(bool disposing)
    {
        if (!Interlocked.CompareExchange(ref _disposed, true, false))
        {
            // Destroy PTS page.
            // According to following article the entire reachable graph from 
            // a finalizable object is promoted, and it is safe to access its 
            // members if they do not have their own finalizers.
            // Hence it is OK to access _section during finalization.
            // See: http://blogs.msdn.com/cbrumme/archive/2004/02/20/77460.aspx
            if (!IsEmpty) _section.PtsContext.OnPageDisposed(PageHandle, disposing, true);

            // Cleanup the state.
            PageHandle = IntPtr.Zero;
            BreakRecord = null;
            _visual = null;
            _backgroundFormatOperation = null;
        }
    }

    private void OnBeforeFormatPage(bool finitePage, bool incremental)
    {
        // If not in incremental mode a new PTS page is created, hence there is 
        // a need to destroy existing one to avoid unmanaged resources leaking. 
        if (!incremental && !IsEmpty) DestroyPage();

        IncrementalUpdate = incremental;
        FinitePage = finitePage;
        BreakRecord = null;
        PageContext.PageRect = new PTS.FSRECT(new Rect(_section.StructuralCache.CurrentFormatContext.PageSize));

        // Ensure we have no background work pending
        _backgroundFormatOperation?.Abort();

        if (!FinitePage) _section.StructuralCache.BackgroundFormatInfo.UpdateBackgroundFormatInfo();
    }

    private void OnAfterFormatPage(bool setSize, bool incremental)
    {
        // Update page size if necessary
        if (setSize)
        {
            var rect = GetRect();
            var bbox = GetBoundingBox();
            // Workaround for PTS bug 860: get max of the page rect and 
            // bounding box of the page.
            if (!FinitePage && PTS.ToBoolean(bbox.fDefined)) rect.dv = Math.Max(rect.dv, bbox.fsrc.dv);
            // Set page size
            _calculatedSize.Width = Math.Max(TextDpi.MinWidth, TextDpi.FromTextDpi(rect.du));
            _calculatedSize.Height = Math.Max(TextDpi.MinWidth, TextDpi.FromTextDpi(rect.dv));
            // Set content size
            if (PTS.ToBoolean(bbox.fDefined))
            {
                _contentSize.Width = Math.Max(Math.Max(TextDpi.FromTextDpi(bbox.fsrc.du), TextDpi.MinWidth),
                    _calculatedSize.Width);
                _contentSize.Height = Math.Max(TextDpi.MinWidth, TextDpi.FromTextDpi(bbox.fsrc.dv));
                // In bottomless pages, page size reported by PTS is 
                // actually content size (see PTS bug 860 for exceptions).
                // Take PTS calculated value into account.
                if (!FinitePage) _contentSize.Height = Math.Max(_contentSize.Height, _calculatedSize.Height);
            }
            else
            {
                _contentSize = _calculatedSize;
            }
        }

        if (!IsEmpty)
            // If page has been just created, notify PtsContext about this fact.
            // PtsContext keeps track of all created pages.
            if (!incremental)
                PtsContext.OnPageCreated(PageHandle);

        // Make sure that structural cache is in clean state after formatting
        // is done.
        _section.StructuralCache?.ClearUpdateInfo(false);
    }

    private PTS.FSRECT GetRect()
    {
        PTS.FSRECT rect;
        // There are 3 cases when calculating page rect:
        // (1) PTS page is not created - return empty rect.
        // (2) PTS page    - use page PTS APIs to get page rectangle.
        // (3) PTS subpage - use subpage PTS APIs to get page rectangle.
        if (IsEmpty)
        {
            // (1) PTS page is not created - empty rect.
            rect = new PTS.FSRECT();
        }
        else
        {
            // (2) PTS page - use page PTS APIs to get page rectangle.
            PTS.Validate(PTS.FsQueryPageDetails(PtsContext.Context, PageHandle, out var pageDetails));

            // There are 2 different types of PTS page and calculated rectangle depends on it:
            // (a) simple page (contains only one track) - get rectanglefrom the track.
            // (b) complex page (contains header, page body, footnotes and footer) - get bounding 
            //     box of each segment and union them.
            if (PTS.ToBoolean(pageDetails.fSimple))
            {
                // (a) simple page (contains only one track) - get rectanglefrom the track.
                rect = pageDetails.u.simple.trackdescr.fsrc;
            }
            else
            {
                // (b) complex page (contains header, page body, footnotes and footer) - get rectangle 
                //     of each segment and union them.
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fTopBottomHeaderFooter) || this.PresenterCache.CurrentPresenter.IsBottomless, ErrorHandler.NotSupportedHeadersFooters);
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fJustified) || this.PresenterCache.CurrentPresenter.IsBottomless, ErrorHandler.NotSupportedVerticalJustify);
                ErrorHandler.Assert(pageDetails.u.complex.cFootnoteColumns == 0, ErrorHandler.NotSupportedFootnotes);

                // Since header/footer and footnotes are not supported yet, use page body rectangle
                rect = pageDetails.u.complex.fsrcPageBody;
            }
        }

        return rect;
    }

    private PTS.FSBBOX GetBoundingBox()
    {
        PTS.FSBBOX bbox = new();
        // There are 3 cases when calculating bounding box:
        // (1) PTS page is not created - return empty rect.
        // (2) PTS page - use page PTS APIs to get bounding box.
        // (3) PTS subpage - use subpage PTS APIs to get bounding box.
        if (IsEmpty)
        {
            // (1) PTS page is not created - bbox is not defined
        }
        else
        {
            // (2) PTS page - use page PTS APIs to get bounding box.
            PTS.Validate(PTS.FsQueryPageDetails(PtsContext.Context, PageHandle, out var pageDetails));

            // There are 2 different types of PTS page and bounding box calculation depends on it:
            // (a) simple page (contains only one track) - get bounding box from the track.
            // (b) complex page (contains header, page body, footnotes and footer) - get bounding 
            //     box of each segment and union them.
            if (PTS.ToBoolean(pageDetails.fSimple))
            {
                // (a) simple page (contains only one track) - get bounding box from the track.
                bbox = pageDetails.u.simple.trackdescr.fsbbox;
            }
            else
            {
                // (b) complex page (contains header, page body, footnotes and footer) - get bounding 
                //     box of each segment and union them.
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fTopBottomHeaderFooter), ErrorHandler.NotSupportedHeadersFooters);
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fJustified), ErrorHandler.NotSupportedVerticalJustify);
                ErrorHandler.Assert(pageDetails.u.complex.cFootnoteColumns == 0, ErrorHandler.NotSupportedFootnotes);
                // Since header/footer and footnotes are not supported yet, use page body bounding box
                bbox = pageDetails.u.complex.fsbboxPageBody;
            }
        }

        return bbox;
    }

    private void ArrangeSection(ref PTS.FSSECTIONDESCRIPTION sectionDesc)
    {
        // Get section details
        PTS.Validate(PTS.FsQuerySectionDetails(PtsContext.Context, sectionDesc.pfssection, out var sectionDetails));

        // There are 2 types of sections:
        // (1) with page notes - footnotes in section treated as endnotes
        // (2) with column notes - footnotes in section treated as column notes
        if (PTS.ToBoolean(sectionDetails.fFootnotesAsPagenotes))
        {
            // (1) with page notes - footnotes in section treated as endnotes
            ErrorHandler.Assert(sectionDetails.u.withpagenotes.cEndnoteColumns == 0,
                ErrorHandler.NotSupportedFootnotes);

            // Need to impl. Extended multi-column layout.
            Debug.Assert(sectionDetails.u.withpagenotes.cSegmentDefinedColumnSpanAreas == 0);
            Debug.Assert(sectionDetails.u.withpagenotes.cHeightDefinedColumnSpanAreas == 0);

            // cBasicColumns == 0, means that section content is empty.
            // In such case there is nothing to render.
            if (sectionDetails.u.withpagenotes.cBasicColumns != 0)
            {
                // Retrieve description for each column.
                PtsHelper.TrackListFromSection(PtsContext, sectionDesc.pfssection, ref sectionDetails,
                    out var arrayColumnDesc);

                // Arrange each column
                for (var index = 0; index < arrayColumnDesc.Length; index++)
                {
                    // Exceptions don't need to pop, as the top level arrange context will be nulled out if thrown.
                    _section.StructuralCache.CurrentArrangeContext.PushNewPageData(PageContext,
                        arrayColumnDesc[index].fsrc, FinitePage);

                    PtsHelper.ArrangeTrack(PtsContext, ref arrayColumnDesc[index],
                        sectionDetails.u.withpagenotes.fswdir);

                    _section.StructuralCache.CurrentArrangeContext.PopPageData();
                }
            }
        }
        else
        {
            // (2) with column notes - footnotes in section treated as column notes
            ErrorHandler.Assert(false, ErrorHandler.NotSupportedCompositeColumns);
        }
    }

    private void UpdateViewportSection(ref PTS.FSSECTIONDESCRIPTION sectionDesc, ref PTS.FSRECT viewport)
    {
        // Get section details
        PTS.Validate(PTS.FsQuerySectionDetails(PtsContext.Context, sectionDesc.pfssection, out var sectionDetails));

        // There are 2 types of sections:
        // (1) with page notes - footnotes in section treated as endnotes
        // (2) with column notes - footnotes in section treated as column notes
        if (PTS.ToBoolean(sectionDetails.fFootnotesAsPagenotes))
        {
            // (1) with page notes - footnotes in section treated as endnotes
            ErrorHandler.Assert(sectionDetails.u.withpagenotes.cEndnoteColumns == 0,
                ErrorHandler.NotSupportedFootnotes);

            //  Need to impl. Extended multi-column layout.
            Debug.Assert(sectionDetails.u.withpagenotes.cSegmentDefinedColumnSpanAreas == 0);
            Debug.Assert(sectionDetails.u.withpagenotes.cHeightDefinedColumnSpanAreas == 0);

            // cBasicColumns == 0, means that section content is empty.
            // In such case there is nothing to render.
            if (sectionDetails.u.withpagenotes.cBasicColumns != 0)
            {
                // Retrieve description for each column.
                PtsHelper.TrackListFromSection(PtsContext, sectionDesc.pfssection, ref sectionDetails,
                    out var arrayColumnDesc);

                // Arrange each column
                for (var index = 0; index < arrayColumnDesc.Length; index++)
                    PtsHelper.UpdateViewportTrack(PtsContext, ref arrayColumnDesc[index], ref viewport);
            }
        }
        else
        {
            // (2) with column notes - footnotes in section treated as column notes
            ErrorHandler.Assert(false, ErrorHandler.NotSupportedCompositeColumns);
        }
    }

    private void UpdatePageVisuals(Size arrangeSize)
    {
        Invariant.Assert(!IsEmpty);
        VisualCollection visualChildren;

        // Get page details
        PTS.Validate(PTS.FsQueryPageDetails(PtsContext.Context, PageHandle, out var pageDetails));

        // If there is no change, visual information is valid
        if (pageDetails.fskupd == PTS.FSKUPDATE.fskupdNoChange) return;
        ErrorHandler.Assert(pageDetails.fskupd != PTS.FSKUPDATE.fskupdShifted, ErrorHandler.UpdateShiftedNotValid);

        ContainerVisual pageContentVisual;
        ContainerVisual floatingElementsVisual;

        if (_visual.Children.Count != 2)
        {
            _visual.Children.Clear();
            _visual.Children.Add(new ContainerVisual());
            _visual.Children.Add(new ContainerVisual());
        }

        pageContentVisual = (ContainerVisual)_visual.Children[0];
        floatingElementsVisual = (ContainerVisual)_visual.Children[1];

        // Page content may be simple or complex -
        // depending of set of features used in the content of the page.
        // (1) simple page (contains only one track)
        // (2) complex page (contains header, page body (list of sections), footnotes and footer)
        if (PTS.ToBoolean(pageDetails.fSimple))
        {
            // (1) simple page (contains only one track)
            //     Each track is represented as a ContainerVisual.
            var fskupd = pageDetails.u.simple.trackdescr.fsupdinf.fskupd;
            if (fskupd == PTS.FSKUPDATE.fskupdInherited) fskupd = pageDetails.fskupd;
            visualChildren = pageContentVisual.Children;
            if (fskupd == PTS.FSKUPDATE.fskupdNew)
            {
                visualChildren.Clear();
                visualChildren.Add(new ContainerVisual());
            }
            // For complex page SectionVisual is added. So, when morphing
            // complex subpage to simple one, remove SectionVisual.
            else if (visualChildren.Count == 1 && visualChildren[0] is SectionVisual)
            {
                visualChildren.Clear();
                visualChildren.Add(new ContainerVisual());
            }

            Debug.Assert(visualChildren.Count == 1 && visualChildren[0] is ContainerVisual);
            var trackVisual = (ContainerVisual)visualChildren[0];
            PtsHelper.UpdateTrackVisuals(PtsContext, trackVisual.Children, pageDetails.fskupd,
                ref pageDetails.u.simple.trackdescr);
        }
        else
        {
            // (2) complex page (contains header, page body (list of sections), footnotes and footer)
            //     NOTE: only page body (list of sections is currently supported).
            //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fTopBottomHeaderFooter), ErrorHandler.NotSupportedHeadersFooters);
            //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fJustified), ErrorHandler.NotSupportedVerticalJustify);
            ErrorHandler.Assert(pageDetails.u.complex.cFootnoteColumns == 0, ErrorHandler.NotSupportedFootnotes);

            // cSections == 0, means that page body content is empty.
            var emptyPage = pageDetails.u.complex.cSections == 0;
            if (!emptyPage)
            {
                // Retrieve description for each section.
                PtsHelper.SectionListFromPage(PtsContext, PageHandle, ref pageDetails, out var arraySectionDesc);

                emptyPage = arraySectionDesc.Length == 0;
                if (!emptyPage)
                {
                    ErrorHandler.Assert(arraySectionDesc.Length == 1, ErrorHandler.NotSupportedMultiSection);

                    // For complex subpage SectionVisual is added. So, when morphing
                    // simple subpage to complex one, remove ParagraphVisual.
                    visualChildren = pageContentVisual.Children;
                    if (visualChildren.Count == 0)
                    {
                        visualChildren.Add(new SectionVisual());
                    }
                    else if (visualChildren[0] is not SectionVisual)
                    {
                        visualChildren.Clear();
                        visualChildren.Add(new SectionVisual());
                    }

                    UpdateSectionVisuals((SectionVisual)visualChildren[0], pageDetails.fskupd, ref arraySectionDesc[0]);
                }
            }

            if (emptyPage)
                // There is no content, remove all existing visuals.
                pageContentVisual.Children.Clear();
        }

        PtsHelper.UpdateFloatingElementVisuals(floatingElementsVisual, PageContext.FloatingElementList);
    }

    private void UpdateSectionVisuals(
        SectionVisual visual,
        PTS.FSKUPDATE fskupdInherited,
        ref PTS.FSSECTIONDESCRIPTION sectionDesc)
    {
        var fskupd = sectionDesc.fsupdinf.fskupd;
        if (fskupd == PTS.FSKUPDATE.fskupdInherited) fskupd = fskupdInherited;
        ErrorHandler.Assert(fskupd != PTS.FSKUPDATE.fskupdShifted, ErrorHandler.UpdateShiftedNotValid);

        // If there is no change, visual information is valid
        if (fskupd == PTS.FSKUPDATE.fskupdNoChange) return;

        bool emptySection;

        // Get section details
        PTS.Validate(PTS.FsQuerySectionDetails(PtsContext.Context, sectionDesc.pfssection, out var sectionDetails));

        // There are 2 types of sections:
        // (1) with page notes - footnotes in section treated as endnotes
        // (2) with column notes - footnotes in section treated as column notes
        if (PTS.ToBoolean(sectionDetails.fFootnotesAsPagenotes))
        {
            // (1) with page notes - footnotes in section treated as endnotes
            ErrorHandler.Assert(sectionDetails.u.withpagenotes.cEndnoteColumns == 0,
                ErrorHandler.NotSupportedFootnotes);

            //      Need to impl. Extended multi-column layout.
            Debug.Assert(sectionDetails.u.withpagenotes.cSegmentDefinedColumnSpanAreas == 0);
            Debug.Assert(sectionDetails.u.withpagenotes.cHeightDefinedColumnSpanAreas == 0);

            // cBasicColumns == 0, means that section content is empty.
            emptySection = sectionDetails.u.withpagenotes.cBasicColumns == 0;
            if (!emptySection)
            {
                // Retrieve description for each column.
                PtsHelper.TrackListFromSection(PtsContext, sectionDesc.pfssection, ref sectionDetails,
                    out var arrayColumnDesc);

                emptySection = arrayColumnDesc.Length == 0;
                if (!emptySection)
                {
                    // Draw column rules.
                    ColumnPropertiesGroup columnProperties = new(_section.Element);
                    visual.DrawColumnRules(ref arrayColumnDesc, TextDpi.FromTextDpi(sectionDesc.fsrc.v),
                        TextDpi.FromTextDpi(sectionDesc.fsrc.dv), columnProperties);

                    var visualChildren = visual.Children;
                    if (fskupd == PTS.FSKUPDATE.fskupdNew)
                    {
                        visualChildren.Clear();
                        for (var index = 0; index < arrayColumnDesc.Length; index++)
                            visualChildren.Add(new ContainerVisual());
                    }

                    ErrorHandler.Assert(visualChildren.Count == arrayColumnDesc.Length,
                        ErrorHandler.ColumnVisualCountMismatch);
                    for (var index = 0; index < arrayColumnDesc.Length; index++)
                    {
                        var trackVisual = (ContainerVisual)visualChildren[index];
                        PtsHelper.UpdateTrackVisuals(PtsContext, trackVisual.Children, fskupd,
                            ref arrayColumnDesc[index]);
                    }
                }
            }
        }
        else
        {
            // (2) with column notes - footnotes in section treated as column notes
            ErrorHandler.Assert(false, ErrorHandler.NotSupportedCompositeColumns);
            emptySection = true;
        }

        if (emptySection)
            // There is no content, remove all existing visuals.
            visual.Children.Clear();
    }

    private IInputElement InputHitTestPage(PTS.FSPOINT pt)
    {
        IInputElement ie = null;

        if (PageContext.FloatingElementList != null)
            for (var index = 0; index < PageContext.FloatingElementList.Count && ie == null; index++)
            {
                var floatingElement = PageContext.FloatingElementList[index];

                ie = floatingElement.InputHitTest(pt);
            }

        if (ie == null)
        {
            // Get page details
            PTS.Validate(PTS.FsQueryPageDetails(PtsContext.Context, PageHandle, out var pageDetails));

            // Hittest page content. Page content may be simple or complex -
            // depending of set of features used in the content of the page.
            // (1) simple page (contains only one track)
            // (2) complex page (contains header, page body (list of sections), footnotes and footer)
            if (PTS.ToBoolean(pageDetails.fSimple))
            {
                // (1) simple page (contains only one track)
                if (pageDetails.u.simple.trackdescr.fsrc.Contains(pt))
                    ie = PtsHelper.InputHitTestTrack(PtsContext, pt, ref pageDetails.u.simple.trackdescr);
            }
            else
            {
                // (2) complex page (contains header, page body (list of sections), footnotes and footer)
                //     NOTE: only page body (list of sections is currently supported).
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fTopBottomHeaderFooter), ErrorHandler.NotSupportedHeadersFooters);
                //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fJustified), ErrorHandler.NotSupportedVerticalJustify);
                ErrorHandler.Assert(pageDetails.u.complex.cFootnoteColumns == 0, ErrorHandler.NotSupportedFootnotes);

                // cSections == 0, means that page body content is empty.
                // In such case there is nothing to render.
                if (pageDetails.u.complex.cSections != 0)
                {
                    // Retrieve description for each section.
                    PtsHelper.SectionListFromPage(PtsContext, PageHandle, ref pageDetails, out var arraySectionDesc);

                    // Hittest each section
                    for (var index = 0; index < arraySectionDesc.Length && ie == null; index++)
                        if (arraySectionDesc[index].fsrc.Contains(pt))
                            ie = InputHitTestSection(pt, ref arraySectionDesc[index]);
                }
            }
        }

        return ie;
    }

    private List<Rect> GetRectanglesInPage(ContentElement e, int start, int length)
    {
        // Rectangles to be returned
        List<Rect> rectangles = new();
        Invariant.Assert(!IsEmpty);

        // Get page details
        PTS.Validate(PTS.FsQueryPageDetails(PtsContext.Context, PageHandle, out var pageDetails));

        // Check for page content - if simple, contains only one track and we call the helper to
        // find the element within that track. If complex, we must traverse sections within the content.
        if (PTS.ToBoolean(pageDetails.fSimple))
        {
            // (1) simple page (contains only one track)
            rectangles =
                PtsHelper.GetRectanglesInTrack(PtsContext, e, start, length, ref pageDetails.u.simple.trackdescr);
        }
        else
        {
            // (2) complex page (contains header, page body (list of sections), footnotes and footer)
            //     NOTE: only page body (list of sections is currently supported).
            //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fTopBottomHeaderFooter), ErrorHandler.NotSupportedHeadersFooters);
            //ErrorHandler.Assert(!PTS.ToBoolean(pageDetails.u.complex.fJustified), ErrorHandler.NotSupportedVerticalJustify);
            ErrorHandler.Assert(pageDetails.u.complex.cFootnoteColumns == 0, ErrorHandler.NotSupportedFootnotes);

            // cSections == 0, means that page body content is empty.
            // In such case there is nothing to render.
            if (pageDetails.u.complex.cSections != 0)
            {
                // Retrieve description for each section.
                PtsHelper.SectionListFromPage(PtsContext, PageHandle, ref pageDetails, out var arraySectionDesc);

                // Check each section for element
                for (var index = 0; index < arraySectionDesc.Length; index++)
                {
                    rectangles = GetRectanglesInSection(e, start, length, ref arraySectionDesc[index]);

                    // For consistency, helpers cannot return null for rectangles
                    Invariant.Assert(rectangles != null);
                    if (rectangles.Count != 0)
                        // Found element and rectangles. We will sotp here because the element has been
                        // found and it cannot span more than one section. So we do not need to search
                        // the rest of the sections
                        break;
                }
            }
            else
            {
                // No complex content, return empty list
                rectangles = new List<Rect>();
            }
        }

        return rectangles;
    }

    private IInputElement InputHitTestSection(
        PTS.FSPOINT pt,
        ref PTS.FSSECTIONDESCRIPTION sectionDesc)
    {
        IInputElement ie = null;

        // Get section details
        PTS.Validate(PTS.FsQuerySectionDetails(PtsContext.Context, sectionDesc.pfssection, out var sectionDetails));

        // There are 2 types of sections:
        // (1) with page notes - footnotes in section treated as endnotes
        // (2) with column notes - footnotes in section treated as column notes
        if (PTS.ToBoolean(sectionDetails.fFootnotesAsPagenotes))
        {
            // (1) with page notes - footnotes in section treated as endnotes
            ErrorHandler.Assert(sectionDetails.u.withpagenotes.cEndnoteColumns == 0,
                ErrorHandler.NotSupportedFootnotes);

            //  Need to impl. Extended multi-column layout.
            Debug.Assert(sectionDetails.u.withpagenotes.cSegmentDefinedColumnSpanAreas == 0);
            Debug.Assert(sectionDetails.u.withpagenotes.cHeightDefinedColumnSpanAreas == 0);

            // cBasicColumns == 0, means that section content is empty.
            // In such case there is nothing to hit-test.
            if (sectionDetails.u.withpagenotes.cBasicColumns != 0)
            {
                // Retrieve description for each column.
                PtsHelper.TrackListFromSection(PtsContext, sectionDesc.pfssection, ref sectionDetails,
                    out var arrayColumnDesc);

                // Hittest each column
                for (var index = 0; index < arrayColumnDesc.Length; index++)
                    if (arrayColumnDesc[index].fsrc.Contains(pt))
                    {
                        ie = PtsHelper.InputHitTestTrack(PtsContext, pt, ref arrayColumnDesc[index]);
                        break;
                    }
            }
        }
        else
        {
            // (2) with column notes - footnotes in section treated as column notes
            ErrorHandler.Assert(false, ErrorHandler.NotSupportedCompositeColumns);
        }

        return ie;
    }

    private List<Rect> GetRectanglesInSection(
        ContentElement e,
        int start,
        int length,
        ref PTS.FSSECTIONDESCRIPTION sectionDesc)
    {
        // Get section details
        PTS.Validate(PTS.FsQuerySectionDetails(PtsContext.Context, sectionDesc.pfssection, out var sectionDetails));

        // Declare ArrayList to be returned
        List<Rect> rectangles = new();

        // There are 2 types of sections:
        // (1) with page notes - footnotes in section treated as endnotes
        // (2) with column notes - footnotes in section treated as column notes
        if (PTS.ToBoolean(sectionDetails.fFootnotesAsPagenotes))
        {
            // (1) with page notes - footnotes in section treated as endnotes
            ErrorHandler.Assert(sectionDetails.u.withpagenotes.cEndnoteColumns == 0,
                ErrorHandler.NotSupportedFootnotes);

            //      Need to impl. Extended multi-column layout.
            Debug.Assert(sectionDetails.u.withpagenotes.cSegmentDefinedColumnSpanAreas == 0);
            Debug.Assert(sectionDetails.u.withpagenotes.cHeightDefinedColumnSpanAreas == 0);

            // cBasicColumns == 0, means that section content is empty.
            // In such case there is nothing to hit-test.
            if (sectionDetails.u.withpagenotes.cBasicColumns != 0)
            {
                // Retrieve description for each column.
                PtsHelper.TrackListFromSection(PtsContext, sectionDesc.pfssection, ref sectionDetails,
                    out var arrayColumnDesc);

                // Check each column for element or part of element - element may span multiple
                // columns/tracks
                for (var index = 0; index < arrayColumnDesc.Length; index++)
                {
                    // See if any rectangles for the element are found in this track
                    var trackRectangles =
                        PtsHelper.GetRectanglesInTrack(PtsContext, e, start, length, ref arrayColumnDesc[index]);

                    // For consistency, rectangles collection is never null, only empty
                    Invariant.Assert(trackRectangles != null);
                    if (trackRectangles.Count != 0)
                        // Add rectangles found in this track to rectangles for element
                        rectangles.AddRange(trackRectangles);
                }
            }
        }
        else
        {
            // (2) with column notes - footnotes in section treated as column notes
            ErrorHandler.Assert(false, ErrorHandler.NotSupportedCompositeColumns);
        }

        return rectangles;
    }

    private void DestroyPage()
    {
        if (PageHandle != IntPtr.Zero)
        {
            PtsContext.OnPageDisposed(PageHandle, true, false);
            PageHandle = IntPtr.Zero;
        }
    }
}

internal class PageContext
{
    internal PTS.FSRECT PageRect { get; set; }

    internal List<BaseParaClient> FloatingElementList { get; private set; }

    internal void AddFloatingParaClient(BaseParaClient floatingElement)
    {
        FloatingElementList ??= new List<BaseParaClient>();

        if (!FloatingElementList.Contains(floatingElement)) FloatingElementList.Add(floatingElement);
    }

    internal void RemoveFloatingParaClient(BaseParaClient floatingElement)
    {
        if (FloatingElementList.Contains(floatingElement)) FloatingElementList.Remove(floatingElement);

        if (FloatingElementList.Count == 0) FloatingElementList = null;
    }
}