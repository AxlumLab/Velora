// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: ContainerParaClient is responsible for handling display
//              related data of paragraph containers.
//


using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal class ContainerParaClient : BaseParaClient
{
    private bool _isFirstChunk;
    private bool _isLastChunk;

    internal ContainerParaClient(ContainerParagraph paragraph) : base(paragraph)
    {
    }

    internal override bool IsFirstChunk => _isFirstChunk;

    internal override bool IsLastChunk => _isLastChunk;

    protected override void OnArrange()
    {
        base.OnArrange();

        // Query paragraph details
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        // Adjust rectangle and offset to take into account MBPs
        var mbp = MbpInfo.FromElement(Paragraph.Element, Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        if (ParentFlowDirection != PageFlowDirection) mbp.MirrorMargin();

        _rect.u += mbp.MarginLeft;
        _rect.du -= mbp.MarginLeft + mbp.MarginRight;

        _rect.du = Math.Max(TextDpi.ToTextDpi(TextDpi.MinWidth), _rect.du);
        _rect.dv = Math.Max(TextDpi.ToTextDpi(TextDpi.MinWidth), _rect.dv);

        var fswdirSubtrack = PTS.FlowDirectionToFswdir(_flowDirection);

        // There is possibility to get empty track.
        if (subtrackDetails.cParas != 0)
        {
            // Get list of paragraphs
            PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

            PtsHelper.ArrangeParaList(PtsContext, subtrackDetails.fsrc, arrayParaDesc, fswdirSubtrack);
        }
    }

    internal override IInputElement InputHitTest(PTS.FSPOINT pt)
    {
        IInputElement ie = null;

        // Query paragraph details
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        // Hittest subtrack content.

        // There might be possibility to get empty sub-track, skip the sub-track
        // in such case.
        if (subtrackDetails.cParas != 0)
        {
            // Get list of paragraphs
            PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

            // Render list of paragraphs
            ie = PtsHelper.InputHitTestParaList(PtsContext, pt, ref subtrackDetails.fsrc, arrayParaDesc);
        }

        // If nothing is hit, return the owner of the paragraph.
        if (ie == null && _rect.Contains(pt)) ie = Paragraph.Element as IInputElement;

        return ie;
    }

    internal override List<Rect> GetRectangles(ContentElement e, int start, int length)
    {
        List<Rect> rectangles = new();

        if (Paragraph.Element as ContentElement == e)
        {
            // We have found the element. Return rectangles for this paragraph.
            GetRectanglesForParagraphElement(out rectangles);
        }
        else
        {
            // Element not found as Paragraph.Element. Look inside

            // Query paragraph details
            PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

            // There might be possibility to get empty sub-track, skip the sub-track
            // in such case.
            if (subtrackDetails.cParas != 0)
            {
                // Get list of paragraphs
                // No changes to offset, since there are no subpages generated, only lists of paragraphs
                PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

                // Render list of paragraphs
                rectangles = PtsHelper.GetRectanglesInParaList(PtsContext, e, start, length, arrayParaDesc);
            }
            else
            {
                rectangles = new List<Rect>();
            }
        }

        // Rectangles must be non-null
        Invariant.Assert(rectangles != null);
        return rectangles;
    }

    internal override void ValidateVisual(PTS.FSKUPDATE fskupdInherited)
    {
        // Query paragraph details
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        // Draw border and background info.

        // Adjust rectangle and offset to take into account MBPs
        var mbp = MbpInfo.FromElement(Paragraph.Element, Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        if (ThisFlowDirection != PageFlowDirection) mbp.MirrorBP();

        var backgroundBrush = (Brush)Paragraph.Element.GetValue(TextElement.BackgroundProperty);
        _visual.DrawBackgroundAndBorder(backgroundBrush, mbp.BorderBrush, mbp.Border, _rect.FromTextDpi(), IsFirstChunk,
            IsLastChunk);

        // There might be possibility to get empty sub-track, skip the sub-track in such case.
        if (subtrackDetails.cParas != 0)
        {
            // Get list of paragraphs
            PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

            // Render list of paragraphs
            PtsHelper.UpdateParaListVisuals(PtsContext, _visual.Children, fskupdInherited, arrayParaDesc);
        }
        else
        {
            _visual.Children.Clear();
        }
    }

    internal override void UpdateViewport(ref PTS.FSRECT viewport)
    {
        // Query paragraph details
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        // There might be possibility to get empty sub-track, skip the sub-track in such case.
        if (subtrackDetails.cParas != 0)
        {
            // Get list of paragraphs
            PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

            // Render list of paragraphs
            PtsHelper.UpdateViewportParaList(PtsContext, arrayParaDesc, ref viewport);
        }
    }

    internal override ParagraphResult CreateParagraphResult()
    {
        /*
        // Query paragraph details
        PTS.FSSUBTRACKDETAILS subtrackDetails;
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out subtrackDetails));

        // If there is just one paragraph, do not create container. Return just this paragraph.
        if (subtrackDetails.cParas == 1)
        {
            // Get list of paragraphs
            PTS.FSPARADESCRIPTION [] arrayParaDesc;
            PtsHelper.ParaListFromSubtrack(_paraHandle, ref subtrackDetails, out arrayParaDesc);

            BaseParaClient paraClient = PtsContext.HandleToObject(arrayParaDesc[0].pfsparaclient) as BaseParaClient;
            PTS.ValidateHandle(paraClient);
            return paraClient.CreateParagraphResult();
        }
        */
        return new ContainerParagraphResult(this);
    }

    internal override TextContentRange GetTextContentRange()
    {
        var elementOwner = Paragraph.Element as TextElement;
        TextContentRange textContentRange;
        BaseParaClient paraClient;

        Invariant.Assert(elementOwner != null, "Expecting TextElement as owner of ContainerParagraph.");

        // Query paragraph details
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        // If container is empty, return range for the entire element.
        // If the beginning and the end of content of the paragraph is 
        // part of this ParaClient, return range for the entire element.
        // Otherwise combine ranges from all nested paragraphs.
        if (subtrackDetails.cParas == 0 || (_isFirstChunk && _isLastChunk))
        {
            textContentRange = TextContainerHelper.GetTextContentRangeForTextElement(elementOwner);
        }
        else
        {
            PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

            // Merge TextContentRanges for all paragraphs
            textContentRange = new TextContentRange();
            for (var i = 0; i < arrayParaDesc.Length; i++)
            {
                paraClient =
                    Paragraph.StructuralCache.PtsContext.HandleToObject(arrayParaDesc[i].pfsparaclient) as
                        BaseParaClient;
                PTS.ValidateHandle(paraClient);
                textContentRange.Merge(paraClient.GetTextContentRange());
            }

            // If the first paragraph is the first paragraph in the container and it is the first chunk, 
            // include start position of this element.
            if (_isFirstChunk)
                textContentRange.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                    elementOwner, ElementEdge.BeforeStart));

            // If the last paragraph is the last paragraph in the container and it is the last chunk, 
            // include end position of this element.
            if (_isLastChunk)
                textContentRange.Merge(TextContainerHelper.GetTextContentRangeForTextElementEdge(
                    elementOwner, ElementEdge.AfterEnd));
        }

        Invariant.Assert(textContentRange != null);
        return textContentRange;
    }

    internal ReadOnlyCollection<ParagraphResult> GetChildrenParagraphResults(out bool hasTextContent)
    {
#if TEXTPANELLAYOUTDEBUG
        TextPanelDebug.IncrementCounter("ContainerPara.GetParagraphs", TextPanelDebug.Category.TextView);
#endif
        // Query paragraph details
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        // hasTextContent is set to true if any of the children paragraphs has text content, not just attached objects
        hasTextContent = false;

        if (subtrackDetails.cParas == 0) return [];

        // Get list of paragraphs
        PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

        List<ParagraphResult> paragraphResults = new(arrayParaDesc.Length);
        for (var i = 0; i < arrayParaDesc.Length; i++)
        {
            var paraClient = PtsContext.HandleToObject(arrayParaDesc[i].pfsparaclient) as BaseParaClient;
            PTS.ValidateHandle(paraClient);
            var paragraphResult = paraClient.CreateParagraphResult();
            if (paragraphResult.HasTextContent) hasTextContent = true;
            paragraphResults.Add(paragraphResult);
        }

        return new ReadOnlyCollection<ParagraphResult>(paragraphResults);
    }

    internal void SetChunkInfo(bool isFirstChunk, bool isLastChunk)
    {
        _isFirstChunk = isFirstChunk;
        _isLastChunk = isLastChunk;
    }

    internal override int GetFirstTextLineBaseline()
    {
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        if (subtrackDetails.cParas == 0) return _rect.v;

        // Get list of paragraphs
        PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

        var paraClient = PtsContext.HandleToObject(arrayParaDesc[0].pfsparaclient) as BaseParaClient;
        PTS.ValidateHandle(paraClient);

        return paraClient.GetFirstTextLineBaseline();
    }

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition,
        Rect visibleRect)
    {
        var paragraphs = GetChildrenParagraphResults(out var hasTextContent);
        Invariant.Assert(paragraphs != null, "Paragraph collection is null.");

        if (paragraphs.Count > 0)
            return TextDocumentView.GetTightBoundingGeometryFromTextPositionsHelper(paragraphs, startPosition,
                endPosition, TextDpi.FromTextDpi(_dvrTopSpace), visibleRect);

        return null;
    }
}