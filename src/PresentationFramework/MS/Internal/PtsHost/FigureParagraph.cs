// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: FigureParagraph class provides a wrapper for nested UIElements, 
//              which are treated by PTS as figures.
//              
//              Figures now are finite only.
//

using System.Windows;
using System.Windows.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed unsafe class FigureParagraph : BaseParagraph
{
    private BaseParagraph _mainTextSegment;


    internal FigureParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(element, structuralCache)
    {
    }

    public override void Dispose()
    {
        base.Dispose();
        _mainTextSegment?.Dispose();
        _mainTextSegment = null;
    }


    internal override void GetParaProperties(
        ref PTS.FSPAP fspap) // OUT: paragraph properties
    {
        GetParaProperties(ref fspap, false);
        fspap.idobj = PTS.fsidobjFigure;
    }

    internal override void CreateParaclient(
        out IntPtr paraClientHandle) // OUT: opaque to PTS paragraph client
    {
        // FigureParaClient is an UnmamangedHandle, that adds itself
        // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and 
        // calls DestroyParaclient to get rid of it. DestroyParaclient will call Dispose() on the object
        // and remove it from HandleMapper.
        FigureParaClient paraClient = new(this);
        paraClientHandle = paraClient.Handle;

        // Create the main text segment
        _mainTextSegment ??= new ContainerParagraph(Element, StructuralCache);
    }

    internal void GetFigureProperties(
        FigureParaClient paraClient, // IN:
        int fInTextLine, // IN:  it is attached to text line
        uint fswdir, // IN:  current direction
        int fBottomUndefined, // IN:  bottom of page is not defined
        out int dur, // OUT: width of figure
        out int dvr, // OUT: height of figure
        out PTS.FSFIGUREPROPS fsfigprops, // OUT: figure attributes
        out int cPolygons, // OUT: number of polygons
        out int cVertices, // OUT: total number of vertices in all polygons
        out int durDistTextLeft, // OUT: distance to text from MinU side
        out int durDistTextRight, // OUT: distance to text from MaxU side
        out int dvrDistTextTop, // OUT: distance to text from MinV side
        out int dvrDistTextBottom) // OUT: distance to text from MaxV side
    {
        Invariant.Assert(StructuralCache.CurrentFormatContext.FinitePage);

        var fswdirPara =
            PTS.FlowDirectionToFswdir((FlowDirection)Element.GetValue(FrameworkElement.FlowDirectionProperty));

        IntPtr pfsFigureContent;
        PTS.FSBBOX fsbbox;
        int cColumns;
        int dvrTopSpace;
        PTS.FSCOLUMNINFO[] columnInfoCollection;
        IntPtr pmcsclientOut;
        MbpInfo mbp;

        var element = (Figure)Element;

        // Initialize the subpage size. PTS subpage margin is always set to 0 for Figures.
        // If width on figure is specified, use the specified value.
        // Border and padding of the figure is extracted from available subpage width.
        // We use StructuralCache.CurrentFormatContext's page dimensions as limiting values for figure MBP
        mbp = MbpInfo.FromElement(Element, StructuralCache.TextFormatterHost.PixelsPerDip);
        // We do not mirror margin as it's used to dist text left and right, and is unnecessary.

        durDistTextLeft = durDistTextRight = dvrDistTextTop = dvrDistTextBottom = 0;

        // Calculate specified width. IsAuto flag is needed because Auto is formatted the same way as column and will
        // not return Double.NaN.
        var specifiedWidth = FigureHelper.CalculateFigureWidth(StructuralCache, element,
            element.Width,
            out var isWidthAuto);


        var anchorLimitedWidth =
            LimitTotalWidthFromAnchor(specifiedWidth, TextDpi.FromTextDpi(mbp.MarginLeft + mbp.MarginRight));
        var subpageWidth = Math.Max(1, TextDpi.ToTextDpi(anchorLimitedWidth) - (mbp.BPLeft + mbp.BPRight));

        // Calculate figure height, IsAuto flag is used as specifiedHeight will never be NaN.
        var specifiedHeight = FigureHelper.CalculateFigureHeight(StructuralCache, element,
            element.Height,
            out var isHeightAuto);

        var anchorLimitedHeight =
            LimitTotalHeightFromAnchor(specifiedHeight, TextDpi.FromTextDpi(mbp.MarginTop + mbp.MarginBottom));
        var subpageHeight = Math.Max(1, TextDpi.ToTextDpi(anchorLimitedHeight) - (mbp.BPTop + mbp.BPBottom));

        // Initialize column info. Figure always has just 1 column.
        cColumns = 1;
        columnInfoCollection = new PTS.FSCOLUMNINFO[cColumns];
        columnInfoCollection[0].durBefore = 0;
        columnInfoCollection[0].durWidth = subpageWidth;

        // Create subpage
        {
            PTS.FSRECT marginRect = new(0, 0, subpageWidth, subpageHeight);

            CreateSubpageFiniteHelper(PtsContext, IntPtr.Zero, PTS.False, _mainTextSegment.Handle, IntPtr.Zero,
                PTS.False, PTS.True,
                fswdir, subpageWidth, subpageHeight, ref marginRect,
                cColumns, columnInfoCollection, PTS.False,
                out var fsfmtr, out pfsFigureContent, out var brParaOut, out dvr, out fsbbox, out pmcsclientOut,
                out dvrTopSpace);

            if (brParaOut != IntPtr.Zero) PTS.Validate(PTS.FsDestroySubpageBreakRecord(PtsContext.Context, brParaOut));
        }

        // PTS subpage does not support autosizing, but Figure needs to autosize to its
        // content. To workaround this problem, second format of subpage is performed, if 
        // necessary. It means that if the width of bounding box is smaller than subpage's
        // width, second formatting is performed.

        if (PTS.ToBoolean(fsbbox.fDefined))
        {
            if (fsbbox.fsrc.du < subpageWidth && isWidthAuto)
            {
                // There is a need to reformat PTS subpage, so destroy any resourcces allocated by PTS
                // during previous formatting.
                if (pfsFigureContent != IntPtr.Zero)
                    PTS.Validate(PTS.FsDestroySubpage(PtsContext.Context, pfsFigureContent), PtsContext);
                if (pmcsclientOut != IntPtr.Zero)
                {
                    var mcs = PtsContext.HandleToObject(pmcsclientOut) as MarginCollapsingState;
                    PTS.ValidateHandle(mcs);
                    mcs.Dispose();
                    pmcsclientOut = IntPtr.Zero;
                }

                // Create subpage with new width.
                subpageWidth = fsbbox.fsrc.du + 1; // add 1/300px to avoid rounding errors
                columnInfoCollection[0].durWidth = subpageWidth;

                // Create subpage
                PTS.FSRECT marginRect = new(0, 0, subpageWidth, subpageHeight);

                CreateSubpageFiniteHelper(PtsContext, IntPtr.Zero, PTS.False, _mainTextSegment.Handle, IntPtr.Zero,
                    PTS.False, PTS.True,
                    fswdir, subpageWidth, subpageHeight, ref marginRect,
                    cColumns, columnInfoCollection, PTS.False,
                    out var fsfmtr, out pfsFigureContent, out var brParaOut, out dvr, out fsbbox, out pmcsclientOut,
                    out dvrTopSpace);

                if (brParaOut != IntPtr.Zero)
                    PTS.Validate(PTS.FsDestroySubpageBreakRecord(PtsContext.Context, brParaOut));
            }
        }
        else
        {
            subpageWidth = TextDpi.ToTextDpi(TextDpi.MinWidth);
        }


        // Get the size of the figure. For height PTS already reports calculated value.
        // But width is the same as subpage width. Include margins in dur since we are not using
        // distance to text anymore.
        dur = subpageWidth + mbp.MBPLeft + mbp.MBPRight;

        // Destroy objects created by PTS, but not used here.
        if (pmcsclientOut != IntPtr.Zero)
        {
            var mcs = PtsContext.HandleToObject(pmcsclientOut) as MarginCollapsingState;
            PTS.ValidateHandle(mcs);
            mcs.Dispose();
            pmcsclientOut = IntPtr.Zero;
        }

        dvr += mbp.MBPTop + mbp.MBPBottom;
        if (!isHeightAuto)
            // Replace height with explicit height if specified, adding margins in addition to height 
            // Border and padding are included in specified height but margins are external
            dvr = TextDpi.ToTextDpi(anchorLimitedHeight) + mbp.MarginTop + mbp.MarginBottom;

        var horzAnchor = element.HorizontalAnchor;
        var vertAnchor = element.VerticalAnchor;

        fsfigprops.fskrefU = (PTS.FSKREF)((int)horzAnchor / 3);
        fsfigprops.fskrefV = (PTS.FSKREF)((int)vertAnchor / 3);
        fsfigprops.fskalfU = (PTS.FSKALIGNFIG)((int)horzAnchor % 3);
        fsfigprops.fskalfV = (PTS.FSKALIGNFIG)((int)vertAnchor % 3);

        // PTS does not allow to anchor delayed figures to 'Character'
        if (!PTS.ToBoolean(fInTextLine))
        {
            if (fsfigprops.fskrefU == PTS.FSKREF.fskrefChar)
            {
                fsfigprops.fskrefU = PTS.FSKREF.fskrefMargin;
                fsfigprops.fskalfU = PTS.FSKALIGNFIG.fskalfMin;
            }

            if (fsfigprops.fskrefV == PTS.FSKREF.fskrefChar)
            {
                fsfigprops.fskrefV = PTS.FSKREF.fskrefMargin;
                fsfigprops.fskalfV = PTS.FSKALIGNFIG.fskalfMin;
            }
        }

        // Always wrap text on both sides of the floater.
        fsfigprops.fskwrap = PTS.WrapDirectionToFskwrap(element.WrapDirection);
        fsfigprops.fNonTextPlane = PTS.False;
        fsfigprops.fAllowOverlap = PTS.False;
        fsfigprops.fDelayable = PTS.FromBoolean(element.CanDelayPlacement);

        // Tight wrap is disabled for now.
        cPolygons = cVertices = 0;

        // Update handle to PTS subpage.
        paraClient.SubpageHandle = pfsFigureContent;
    }

    internal void GetFigurePolygons(
        FigureParaClient paraClient, // IN:
        uint fswdir, // IN:  current direction
        int ncVertices, // IN:  size of array of vertex counts (= number of polygons)
        int nfspt, // IN:  size of the array of all vertices
        int* rgcVertices, // OUT: array of vertex counts (array containing number of vertices for each polygon)
        out int ccVertices, // OUT: actual number of vertex counts
        PTS.FSPOINT* rgfspt, // OUT: array of all vertices
        out int cfspt, // OUT: actual total number of vertices in all polygons
        out int fWrapThrough) // OUT: fill text in empty areas within obstacles?
    {
        Debug.Fail("Tight wrap is not currently supported.");
        ccVertices = cfspt = fWrapThrough = 0;
    }

    internal void CalcFigurePosition(
        FigureParaClient paraClient, // IN:
        uint fswdir, // IN:  current direction
        ref PTS.FSRECT fsrcPage, // IN:  page rectangle
        ref PTS.FSRECT fsrcMargin, // IN:  rectangle within page margins
        ref PTS.FSRECT fsrcTrack, // IN:  track rectangle
        ref PTS.FSRECT fsrcFigurePreliminary, // IN:  prelim figure rect calculated from figure props
        int fMustPosition, // IN:  must find position in this track?
        int fInTextLine, // IN:  it is attached to text line
        out int fPushToNextTrack, // OUT: push to next track?
        out PTS.FSRECT fsrcFlow, // OUT: FlowAround rectangle
        out PTS.FSRECT fsrcOverlap, // OUT: Overlap rectangle
        out PTS.FSBBOX fsbbox, // OUT: bbox
        out PTS.FSRECT fsrcSearch) // OUT: search area for overlap
    {
        var element = (Figure)Element;

        // If overlapping happens, let PTS find another position withing
        // the track rectangle.

        var horizAnchor = element.HorizontalAnchor;
        var vertAnchor = element.VerticalAnchor;

        fsrcSearch = CalculateSearchArea(horizAnchor, vertAnchor, ref fsrcPage, ref fsrcMargin, ref fsrcTrack,
            ref fsrcFigurePreliminary);

        if (vertAnchor == FigureVerticalAnchor.ParagraphTop &&
            fsrcFigurePreliminary.v != fsrcMargin.v && // If we're not at the top of the column
            fsrcFigurePreliminary.v + fsrcFigurePreliminary.dv >
            fsrcTrack.v + fsrcTrack.dv && // And we exceed column height
            !PTS.ToBoolean(fMustPosition)) // Can delay placement is handled by figure properties.
            fPushToNextTrack = PTS.True;
        else
            fPushToNextTrack = PTS.False;


        // Use rectangle proposed by PTS and make sure that figure fits completely in the page.

        fsrcFlow = fsrcFigurePreliminary;

        if (FigureHelper.IsHorizontalColumnAnchor(horizAnchor))
            fsrcFlow.u += CalculateParagraphToColumnOffset(horizAnchor, fsrcFigurePreliminary);

        // Apply horizontal and vertical offsets. Offsets are limited by page height and width
        fsrcFlow.u += TextDpi.ToTextDpi(element.HorizontalOffset);
        fsrcFlow.v += TextDpi.ToTextDpi(element.VerticalOffset);

        // Overlap rectangle is the same as flow around rect
        fsrcOverlap = fsrcFlow;


        /* If we're anchored to column/content left or right, inflate our overlap width to prevent from aligning two figures right next to one another
        by incorporating column gap information */
        if (!FigureHelper.IsHorizontalPageAnchor(horizAnchor) &&
            horizAnchor != FigureHorizontalAnchor.ColumnCenter &&
            horizAnchor != FigureHorizontalAnchor.ContentCenter)
        {
            FigureHelper.GetColumnMetrics(StructuralCache, out var cColumns, out var columnWidth, out var gap,
                out var rule);

            var duColumnWidth = TextDpi.ToTextDpi(columnWidth);
            var duGapWidth = TextDpi.ToTextDpi(gap);
            var duColumnWidthWithGap = duColumnWidth + duGapWidth;
            var fullColumns = fsrcOverlap.du / duColumnWidthWithGap;
            var duRoundedToNearestColumn = (fullColumns + 1) * duColumnWidthWithGap - duGapWidth;

            fsrcOverlap.du = duRoundedToNearestColumn; // Round overlap rect to nearest column

            if (horizAnchor is FigureHorizontalAnchor.ContentRight or
                FigureHorizontalAnchor.ColumnRight)
                fsrcOverlap.u = fsrcFlow.u + fsrcFlow.du + duGapWidth - fsrcOverlap.du;

            // Force search rect to only work vertically within overlap space.
            fsrcSearch.u = fsrcOverlap.u;
            fsrcSearch.du = fsrcOverlap.du;
        }

        // Bounding box is equal to actual size of the figure.
        fsbbox = new PTS.FSBBOX
        {
            fDefined = PTS.True,
            fsrc = fsrcFlow
        };
    }


    internal override void ClearUpdateInfo()
    {
        _mainTextSegment?.ClearUpdateInfo();
        base.ClearUpdateInfo();
    }

    internal override bool InvalidateStructure(int startPosition)
    {
        Debug.Assert(ParagraphEndCharacterPosition >= startPosition);
        if (_mainTextSegment != null)
            if (_mainTextSegment.InvalidateStructure(startPosition))
            {
                _mainTextSegment.Dispose();
                _mainTextSegment = null;
            }

        return _mainTextSegment == null;
    }

    internal override void InvalidateFormatCache()
    {
        _mainTextSegment?.InvalidateFormatCache();
    }

    internal void UpdateSegmentLastFormatPositions()
    {
        _mainTextSegment.UpdateLastFormatPositions();
    }


    private unsafe void CreateSubpageFiniteHelper(
        PtsContext ptsContext, // IN:  ptr to FS context
        IntPtr brParaIn, // IN:  break record---use if !NULL
        int fFromPreviousPage, // IN:  break record was created on previous page
        IntPtr nSeg, // IN:  name of the segment to start from-if pointer to break rec is NULL
        IntPtr pFtnRej, // IN:  pftnrej
        int fEmptyOk, // IN:  fEmptyOK
        int fSuppressTopSpace, // IN:  fSuppressTopSpace
        uint fswdir, // IN:  fswdir
        int lWidth, // IN:  width of subpage
        int lHeight, // IN:  height of subpage
        ref PTS.FSRECT rcMargin, // IN:  rectangle within subpage margins
        int cColumns, // IN:  number of columns
        PTS.FSCOLUMNINFO[] columnInfoCollection, // IN:  array of column info
        int fApplyColumnBalancing, // IN:  apply column balancing?
        out PTS.FSFMTR fsfmtr, // OUT: why formatting was stopped
        out IntPtr pSubPage, // OUT: ptr to the subpage
        out IntPtr brParaOut, // OUT: break record of the subpage
        out int dvrUsed, // OUT: dvrUsed
        out PTS.FSBBOX fsBBox, // OUT: subpage bbox
        out IntPtr pfsMcsClient, // OUT: margin collapsing state at the bottom
        out int topSpace) // OUT: top space due to collapsed margins
    {
        // Exceptions don't need to pop, as the top level measure context will be nulled out if thrown.
        StructuralCache.CurrentFormatContext.PushNewPageData(
            new Size(TextDpi.FromTextDpi(lWidth), TextDpi.FromTextDpi(lHeight)),
            new Thickness(),
            false,
            true);

        fixed (PTS.FSCOLUMNINFO* rgColumnInfo = columnInfoCollection)
        {
            PTS.Validate(PTS.FsCreateSubpageFinite(ptsContext.Context, brParaIn, fFromPreviousPage, nSeg,
                    pFtnRej, fEmptyOk, fSuppressTopSpace, fswdir, lWidth, lHeight,
                    ref rcMargin, cColumns, rgColumnInfo, PTS.False,
                    0, null, null, 0, null, null, PTS.False,
                    PTS.FSKSUPPRESSHARDBREAKBEFOREFIRSTPARA.fsksuppresshardbreakbeforefirstparaNone,
                    out fsfmtr, out pSubPage, out brParaOut, out dvrUsed, out fsBBox, out pfsMcsClient, out topSpace),
                ptsContext);
        }

        StructuralCache.CurrentFormatContext.PopPageData();
    }

    private int CalculateParagraphToColumnOffset(FigureHorizontalAnchor horizontalAnchor, PTS.FSRECT fsrcInColumn)
    {
        Invariant.Assert(FigureHelper.IsHorizontalColumnAnchor(horizontalAnchor));

        int uComparisonPoint;

        // Depending on anchoring, only the anchored edge (center) is guaranteed to be inside of the column, so finding affected column 
        // requires us to compare against the anchored edge U position.
        if (horizontalAnchor == FigureHorizontalAnchor.ColumnLeft)
            uComparisonPoint = fsrcInColumn.u;
        else if (horizontalAnchor == FigureHorizontalAnchor.ColumnRight)
            uComparisonPoint = fsrcInColumn.u + fsrcInColumn.du - 1; // du is non-inclusive
        else
            uComparisonPoint = fsrcInColumn.u + fsrcInColumn.du / 2 - 1; // du is non-inclusive


        FigureHelper.GetColumnMetrics(StructuralCache, out var cColumns, out var columnWidth, out var gap,
            out var rule);

        Invariant.Assert(cColumns > 0);

        var duColumnTotal = TextDpi.ToTextDpi(columnWidth + gap);
        var affectedColumn = (uComparisonPoint - StructuralCache.CurrentFormatContext.PageMarginRect.u) / duColumnTotal;
        var columnLeft = StructuralCache.CurrentFormatContext.PageMarginRect.u + affectedColumn * duColumnTotal;
        var columnDU = TextDpi.ToTextDpi(columnWidth);

        var totalMarginLeft = columnLeft - fsrcInColumn.u;
        var totalMarginRight = columnLeft + columnDU - (fsrcInColumn.u + fsrcInColumn.du);

        if (horizontalAnchor == FigureHorizontalAnchor.ColumnLeft) return totalMarginLeft;

        if (horizontalAnchor == FigureHorizontalAnchor.ColumnRight) return totalMarginRight;

        return (totalMarginRight + totalMarginLeft) / 2;
    }

    private double LimitTotalWidthFromAnchor(double width, double elementMarginWidth)
    {
        var element = (Figure)Element;
        var horizAnchor = element.HorizontalAnchor;

        var maxTotalWidth = 0.0;
        // Value is in pixels. Now we limit value to max out depending on anchoring.
        if (FigureHelper.IsHorizontalPageAnchor(horizAnchor))
        {
            maxTotalWidth = StructuralCache.CurrentFormatContext.PageWidth;
        }
        else if (FigureHelper.IsHorizontalContentAnchor(horizAnchor))
        {
            var pageMargin = StructuralCache.CurrentFormatContext.PageMargin;
            maxTotalWidth = StructuralCache.CurrentFormatContext.PageWidth - pageMargin.Left - pageMargin.Right;
        }
        else
        {
            FigureHelper.GetColumnMetrics(StructuralCache, out var cColumns, out var columnWidth, out var gap,
                out var rule);

            maxTotalWidth = columnWidth;
        }

        if (width + elementMarginWidth > maxTotalWidth)
            width = Math.Max(TextDpi.MinWidth, maxTotalWidth - elementMarginWidth);

        return width;
    }

    private double LimitTotalHeightFromAnchor(double height, double elementMarginHeight)
    {
        var element = (Figure)Element;
        var vertAnchor = element.VerticalAnchor;

        var maxTotalHeight = 0.0;
        // Value is in pixels. Now we limit value to max out depending on anchoring.
        if (FigureHelper.IsVerticalPageAnchor(vertAnchor))
        {
            maxTotalHeight = StructuralCache.CurrentFormatContext.PageHeight;
        }
        else
        {
            var pageMargin = StructuralCache.CurrentFormatContext.PageMargin;
            maxTotalHeight = StructuralCache.CurrentFormatContext.PageHeight - pageMargin.Top - pageMargin.Bottom;
        }

        if (height + elementMarginHeight > maxTotalHeight)
            height = Math.Max(TextDpi.MinWidth, maxTotalHeight - elementMarginHeight);

        return height;
    }


    private PTS.FSRECT CalculateSearchArea(FigureHorizontalAnchor horizAnchor, FigureVerticalAnchor vertAnchor,
        ref PTS.FSRECT fsrcPage, ref PTS.FSRECT fsrcMargin, ref PTS.FSRECT fsrcTrack,
        ref PTS.FSRECT fsrcFigurePreliminary)
    {
        PTS.FSRECT fsrcSearch;

        if (FigureHelper.IsHorizontalPageAnchor(horizAnchor))
        {
            fsrcSearch.u = fsrcPage.u;
            fsrcSearch.du = fsrcPage.du;
        }
        else if (FigureHelper.IsHorizontalContentAnchor(horizAnchor))
        {
            fsrcSearch.u = fsrcMargin.u;
            fsrcSearch.du = fsrcMargin.du;
        }
        else
        {
            fsrcSearch.u = fsrcTrack.u;
            fsrcSearch.du = fsrcTrack.du;
        }

        if (FigureHelper.IsVerticalPageAnchor(vertAnchor))
        {
            fsrcSearch.v = fsrcPage.v;
            fsrcSearch.dv = fsrcPage.dv;
        }
        else if (FigureHelper.IsVerticalContentAnchor(vertAnchor))
        {
            fsrcSearch.v = fsrcMargin.v;
            fsrcSearch.dv = fsrcMargin.dv;
        }
        else
        {
            fsrcSearch.v = fsrcFigurePreliminary.v;
            fsrcSearch.dv = fsrcTrack.v + fsrcTrack.dv - fsrcFigurePreliminary.v;
        }

        return fsrcSearch;
    }
}