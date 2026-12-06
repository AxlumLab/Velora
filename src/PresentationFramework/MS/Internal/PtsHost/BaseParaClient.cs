// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: BaseParagraph provides identity for displayable part of 
//              paragraph in PTS world.
//

using System.Windows;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;
// ParagraphResult

namespace MS.Internal.PtsHost;

internal abstract class BaseParaClient : UnmanagedHandle
{
    protected readonly BaseParagraph _paragraph;

    protected int _dvrTopSpace;
    protected FlowDirection _flowDirection;

    protected FlowDirection _flowDirectionParent;

    protected PageContext _pageContext;

    protected IntPtr _paraHandle;

    protected PTS.FSRECT _rect;

    protected ParagraphVisual _visual;


    protected BaseParaClient(BaseParagraph paragraph) : base(paragraph.PtsContext)
    {
        _paraHandle = IntPtr.Zero;
        _paragraph = paragraph;
    }


    internal virtual ParagraphVisual Visual
    {
        get
        {
            _visual ??= new ParagraphVisual();
            return _visual;
        }
    }

    internal virtual bool IsFirstChunk => true;

    internal virtual bool IsLastChunk => true;

    internal BaseParagraph Paragraph => _paragraph;

    internal PTS.FSRECT Rect => _rect;

    internal FlowDirection ThisFlowDirection => _flowDirection;
    internal FlowDirection ParentFlowDirection => _flowDirectionParent;
    internal FlowDirection PageFlowDirection => Paragraph.StructuralCache.PageFlowDirection;


    internal void Arrange(IntPtr pfspara, PTS.FSRECT rcPara, int dvrTopSpace, uint fswdirParent)
    {
        // Make sure that paragraph handle (PFSPARA) is set. It is required to query paragraph content.
        Debug.Assert(_paraHandle == IntPtr.Zero || _paraHandle == pfspara);
        _paraHandle = pfspara;

        // Set paragraph rectangle (relative to the page)
        _rect = rcPara;

        // Cache dvrTopSpace
        // Note: currently used only by tight geometry bound calculation code
        _dvrTopSpace = dvrTopSpace;

        // Current page context (used for mirroring and offsets)
        _pageContext = Paragraph.StructuralCache.CurrentArrangeContext.PageContext;

        // Cache flow directions
        _flowDirectionParent = PTS.FswdirToFlowDirection(fswdirParent);
        _flowDirection = (FlowDirection)Paragraph.Element.GetValue(FrameworkElement.FlowDirectionProperty);

        // Do paragraph specifc arrange
        OnArrange();
    }

    internal virtual int GetFirstTextLineBaseline()
    {
        return _rect.v + _rect.dv;
    }

    internal void TransferDisplayInfo(BaseParaClient oldParaClient)
    {
        Debug.Assert(oldParaClient._visual != null);

        // Transfer visual node ownership
        _visual = oldParaClient._visual;
        oldParaClient._visual = null;
    }

    internal virtual IInputElement InputHitTest(PTS.FSPOINT pt)
    {
        return null;
    }

    internal virtual List<Rect> GetRectangles(ContentElement e, int start, int length)
    {
        // Return empty collection as default
        return new List<Rect>();
    }

    internal virtual void GetRectanglesForParagraphElement(out List<Rect> rectangles)
    {
        rectangles = new List<Rect>();
        // Convert rect from Text DPI values
        var rect = TextDpi.FromTextRect(_rect);

        rectangles.Add(rect);
    }

    internal virtual void ValidateVisual(PTS.FSKUPDATE fskupdInherited)
    {
    }

    internal virtual void UpdateViewport(ref PTS.FSRECT viewport)
    {
    }

    internal abstract ParagraphResult CreateParagraphResult();

    internal abstract TextContentRange GetTextContentRange();


    protected virtual void OnArrange()
    {
        Paragraph.UpdateLastFormatPositions();
    }
}