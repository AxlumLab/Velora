// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: The ColumnResult class provides access to layout-calculated 
//              information for a column.
//

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using MS.Internal.PtsHost;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.Documents;

internal sealed class ColumnResult
{
    private readonly IntPtr _columnHandle;

    private readonly Vector _columnOffset;

    private readonly Rect _layoutBox;


    private readonly FlowDocumentPage _page;

    private readonly BaseParaClient _subpage;

    private TextContentRange _contentRange;

    private bool _hasTextContent;

    private ReadOnlyCollection<ParagraphResult> _paragraphs;


    internal ColumnResult(FlowDocumentPage page, ref PTS.FSTRACKDESCRIPTION trackDesc, Vector contentOffset)
    {
        _page = page;
        _columnHandle = trackDesc.pfstrack;
        _layoutBox = new Rect(
            TextDpi.FromTextDpi(trackDesc.fsrc.u), TextDpi.FromTextDpi(trackDesc.fsrc.v),
            TextDpi.FromTextDpi(trackDesc.fsrc.du), TextDpi.FromTextDpi(trackDesc.fsrc.dv));
        _layoutBox.X += contentOffset.X;
        _layoutBox.Y += contentOffset.Y;
        _columnOffset = new Vector(TextDpi.FromTextDpi(trackDesc.fsrc.u), TextDpi.FromTextDpi(trackDesc.fsrc.v));
        _hasTextContent = false;
    }

    internal ColumnResult(BaseParaClient subpage, ref PTS.FSTRACKDESCRIPTION trackDesc, Vector contentOffset)
    {
        // Subpage must be figure, floater or subpage paraclient
        Invariant.Assert(subpage is SubpageParaClient or FigureParaClient or FloaterParaClient);
        _subpage = subpage;
        _columnHandle = trackDesc.pfstrack;
        _layoutBox = new Rect(
            TextDpi.FromTextDpi(trackDesc.fsrc.u), TextDpi.FromTextDpi(trackDesc.fsrc.v),
            TextDpi.FromTextDpi(trackDesc.fsrc.du), TextDpi.FromTextDpi(trackDesc.fsrc.dv));
        _layoutBox.X += contentOffset.X;
        _layoutBox.Y += contentOffset.Y;
        _columnOffset = new Vector(TextDpi.FromTextDpi(trackDesc.fsrc.u), TextDpi.FromTextDpi(trackDesc.fsrc.v));
    }


    internal ITextPointer StartPosition
    {
        get
        {
            EnsureTextContentRange();
            return _contentRange.StartPosition;
        }
    }

    internal ITextPointer EndPosition
    {
        get
        {
            EnsureTextContentRange();
            return _contentRange.EndPosition;
        }
    }

    internal Rect LayoutBox => _layoutBox;

    internal ReadOnlyCollection<ParagraphResult> Paragraphs
    {
        get
        {
            if (_paragraphs == null)
            {
                // Set _hasTextContent to true when getting paragraph collections if any paragraph has text content.
                _hasTextContent = false;
                if (_page != null)
                {
                    _paragraphs =
                        _page.GetParagraphResultsFromColumn(_columnHandle, _columnOffset, out _hasTextContent);
                }
                else
                {
                    if (_subpage is FigureParaClient)
                        _paragraphs =
                            ((FigureParaClient)_subpage).GetParagraphResultsFromColumn(_columnHandle, _columnOffset,
                                out _hasTextContent);
                    else if (_subpage is FloaterParaClient)
                        _paragraphs =
                            ((FloaterParaClient)_subpage).GetParagraphResultsFromColumn(_columnHandle, _columnOffset,
                                out _hasTextContent);
                    else if (_subpage is SubpageParaClient)
                        _paragraphs =
                            ((SubpageParaClient)_subpage).GetParagraphResultsFromColumn(_columnHandle, _columnOffset,
                                out _hasTextContent);
                    else
                        Invariant.Assert(false, "Expecting Subpage, Figure or Floater ParaClient");
                }

                Debug.Assert(_paragraphs != null && _paragraphs.Count > 0);
            }

            return _paragraphs;
        }
    }

    internal bool HasTextContent
    {
        get
        {
            if (_paragraphs == null)
            {
                // Creating paragraph results will query the page/subpage about text content in the paragrph collection and
                // set _hasTextContent appropriately
                var paragraphs = Paragraphs;
            }

            return _hasTextContent;
        }
    }

    internal TextContentRange TextContentRange
    {
        get
        {
            EnsureTextContentRange();
            return _contentRange;
        }
    }


    internal bool Contains(ITextPointer position, bool strict)
    {
        EnsureTextContentRange();
        return _contentRange.Contains(position, strict);
    }


    private void EnsureTextContentRange()
    {
        if (_contentRange == null)
        {
            if (_page != null)
            {
                _contentRange = _page.GetTextContentRangeFromColumn(_columnHandle);
            }
            else
            {
                if (_subpage is FigureParaClient)
                    _contentRange = ((FigureParaClient)_subpage).GetTextContentRangeFromColumn(_columnHandle);
                else if (_subpage is FloaterParaClient)
                    _contentRange = ((FloaterParaClient)_subpage).GetTextContentRangeFromColumn(_columnHandle);
                else if (_subpage is SubpageParaClient)
                    _contentRange = ((SubpageParaClient)_subpage).GetTextContentRangeFromColumn(_columnHandle);
                else
                    Invariant.Assert(false, "Expecting Subpage, Figure or Floater ParaClient");
            }

            Invariant.Assert(_contentRange != null);
        }
    }
}