// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Section is representing a portion of a document in which 
// certain page formatting properties can be changed, such as line numbering, 
// number of columns, headers and footers. 
//


using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed unsafe class Section : UnmanagedHandle
{
    private BaseParagraph _mainTextSegment;


    internal Section(StructuralCache structuralCache) : base(structuralCache.PtsContext)
    {
        StructuralCache = structuralCache;
    }

    internal bool CanUpdate => _mainTextSegment != null;

    internal StructuralCache StructuralCache { get; }

    internal DependencyObject Element => StructuralCache.PropertyOwner;

    public override void Dispose()
    {
        DestroyStructure();
        base.Dispose();
    }


    internal void FSkipPage(
        out int fSkip)
    {
        // Never skip a page
        fSkip = PTS.False;
    }


    internal void GetPageDimensions(
        out uint fswdir,
        out int fHeaderFooterAtTopBottom,
        out int durPage,
        out int dvrPage,
        ref PTS.FSRECT fsrcMargin)
    {
        // Set page dimentions
        var pageSize = StructuralCache.CurrentFormatContext.PageSize;
        durPage = TextDpi.ToTextDpi(pageSize.Width);
        dvrPage = TextDpi.ToTextDpi(pageSize.Height);

        // Set page margin
        var pageMargin = StructuralCache.CurrentFormatContext.PageMargin;
        TextDpi.EnsureValidPageMargin(ref pageMargin, pageSize);
        fsrcMargin.u = TextDpi.ToTextDpi(pageMargin.Left);
        fsrcMargin.v = TextDpi.ToTextDpi(pageMargin.Top);
        fsrcMargin.du = durPage - TextDpi.ToTextDpi(pageMargin.Left + pageMargin.Right);
        fsrcMargin.dv = dvrPage - TextDpi.ToTextDpi(pageMargin.Top + pageMargin.Bottom);

        StructuralCache.PageFlowDirection =
            (FlowDirection)StructuralCache.PropertyOwner.GetValue(FrameworkElement.FlowDirectionProperty);
        fswdir = PTS.FlowDirectionToFswdir(StructuralCache.PageFlowDirection);

        //      Needs Header/footer support.
        fHeaderFooterAtTopBottom = PTS.False;
    }

    internal void GetJustificationProperties(
        IntPtr* rgnms,
        int cnms,
        int fLastSectionNotBroken,
        out int fJustify,
        out PTS.FSKALIGNPAGE fskal,
        out int fCancelAtLastColumn)
    {
        // NOTE: use the first section to report values (array is only for word compat).
        fJustify = PTS.False;
        fCancelAtLastColumn = PTS.False;
        fskal = PTS.FSKALIGNPAGE.fskalpgTop;
    }

    internal void GetNextSection(
        out int fSuccess,
        out IntPtr nmsNext)
    {
        fSuccess = PTS.False;
        nmsNext = IntPtr.Zero;
    }


    internal void GetSectionProperties(
        out int fNewPage,
        out uint fswdir,
        out int fApplyColumnBalancing,
        out int ccol,
        out int cSegmentDefinedColumnSpanAreas,
        out int cHeightDefinedColumnSpanAreas)
    {
        ColumnPropertiesGroup columnProperties = new(Element);
        var pageSize = StructuralCache.CurrentFormatContext.PageSize;
        var lineHeight = DynamicPropertyReader.GetLineHeightValue(Element);
        var pageMargin = StructuralCache.CurrentFormatContext.PageMargin;
        var pageFontSize = (double)StructuralCache.PropertyOwner.GetValue(Block.FontSizeProperty);
        var pageFontFamily = (FontFamily)StructuralCache.PropertyOwner.GetValue(Block.FontFamilyProperty);
        var enableColumns = StructuralCache.CurrentFormatContext.FinitePage;

        fNewPage = PTS.False; // Since only one section is supported, don't force page break before.
        fswdir = PTS.FlowDirectionToFswdir(
            (FlowDirection)StructuralCache.PropertyOwner.GetValue(FrameworkElement.FlowDirectionProperty));
        fApplyColumnBalancing = PTS.False;
        ccol = PtsHelper.CalculateColumnCount(columnProperties, lineHeight,
            pageSize.Width - (pageMargin.Left + pageMargin.Right), pageFontSize, pageFontFamily, enableColumns);
        cSegmentDefinedColumnSpanAreas = 0;
        cHeightDefinedColumnSpanAreas = 0;
    }

    internal void GetMainTextSegment(
        out IntPtr nmSegment)
    {
        // Create the main text segment
        _mainTextSegment ??= new ContainerParagraph(Element, StructuralCache);
        nmSegment = _mainTextSegment.Handle;
    }

    internal void GetHeaderSegment(
        IntPtr pfsbrpagePrelim,
        uint fswdir,
        out int fHeaderPresent,
        out int fHardMargin,
        out int dvrMaxHeight,
        out int dvrFromEdge,
        out uint fswdirHeader,
        out IntPtr nmsHeader)
    {
        fHeaderPresent = PTS.False;
        fHardMargin = PTS.False;
        dvrMaxHeight = dvrFromEdge = 0;
        fswdirHeader = fswdir;
        nmsHeader = IntPtr.Zero;
    }

    internal void GetFooterSegment(
        IntPtr pfsbrpagePrelim,
        uint fswdir,
        out int fFooterPresent,
        out int fHardMargin,
        out int dvrMaxHeight,
        out int dvrFromEdge,
        out uint fswdirFooter,
        out IntPtr nmsFooter)
    {
        fFooterPresent = PTS.False;
        fHardMargin = PTS.False;
        dvrMaxHeight = dvrFromEdge = 0;
        fswdirFooter = fswdir;
        nmsFooter = IntPtr.Zero;
    }

    internal unsafe void GetSectionColumnInfo(
        uint fswdir,
        int ncol,
        PTS.FSCOLUMNINFO* pfscolinfo,
        out int ccol)
    {
        ColumnPropertiesGroup columnProperties = new(Element);
        var pageSize = StructuralCache.CurrentFormatContext.PageSize;
        var lineHeight = DynamicPropertyReader.GetLineHeightValue(Element);
        var pageMargin = StructuralCache.CurrentFormatContext.PageMargin;
        var pageFontSize = (double)StructuralCache.PropertyOwner.GetValue(Block.FontSizeProperty);
        var pageFontFamily = (FontFamily)StructuralCache.PropertyOwner.GetValue(Block.FontFamilyProperty);
        var enableColumns = StructuralCache.CurrentFormatContext.FinitePage;

        ccol = ncol;
        PtsHelper.GetColumnsInfo(columnProperties, lineHeight, pageSize.Width - (pageMargin.Left + pageMargin.Right),
            pageFontSize, pageFontFamily, ncol, pfscolinfo, enableColumns);
    }

    internal void GetEndnoteSegment(
        out int fEndnotesPresent,
        out IntPtr nmsEndnotes)
    {
        fEndnotesPresent = PTS.False;
        nmsEndnotes = IntPtr.Zero;
    }

    internal void GetEndnoteSeparators(
        out IntPtr nmsEndnoteSeparator,
        out IntPtr nmsEndnoteContSeparator,
        out IntPtr nmsEndnoteContNotice)
    {
        nmsEndnoteSeparator = IntPtr.Zero;
        nmsEndnoteContSeparator = IntPtr.Zero;
        nmsEndnoteContNotice = IntPtr.Zero;
    }


    internal void InvalidateFormatCache()
    {
        _mainTextSegment?.InvalidateFormatCache();
    }

    internal void ClearUpdateInfo()
    {
        _mainTextSegment?.ClearUpdateInfo();
    }

    internal void InvalidateStructure()
    {
        if (_mainTextSegment != null)
        {
            var dtrs = StructuralCache.DtrList;
            if (dtrs != null) _mainTextSegment.InvalidateStructure(dtrs[0].StartIndex);
        }
    }

    internal void DestroyStructure()
    {
        _mainTextSegment?.Dispose();
        _mainTextSegment = null;
    }

    internal void UpdateSegmentLastFormatPositions()
    {
        _mainTextSegment?.UpdateLastFormatPositions();
    }
}