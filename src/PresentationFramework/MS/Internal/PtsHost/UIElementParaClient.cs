// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: UIElementParaClient class is responsible for handling display
//              related data of BlockUIContainers.
//

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;
// FrameworkElement             
// Visual
// BlockUIContainer
// ParagraphResult, UIElementIsland
// TextDpi

// PTS

namespace MS.Internal.PtsHost;

internal sealed class UIElementParaClient : FloaterBaseParaClient
{
    internal UIElementParaClient(FloaterBaseParagraph paragraph)
        : base(paragraph)
    {
    }


    protected override void OnArrange()
    {
        base.OnArrange();

        PTS.Validate(PTS.FsQueryFloaterDetails(PtsContext.Context, _paraHandle, out var floaterDetails));

        // Get paragraph's rectangle.
        _rect = floaterDetails.fsrcFloater;

        var mbp = MbpInfo.FromElement(Paragraph.Element, Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);
        if (ParentFlowDirection != PageFlowDirection)
        {
            mbp.MirrorMargin();

            var pageRect = _pageContext.PageRect;
            PTS.Validate(PTS.FsTransformRectangle(PTS.FlowDirectionToFswdir(ParentFlowDirection), ref pageRect,
                ref _rect, PTS.FlowDirectionToFswdir(PageFlowDirection), out _rect));
        }

        _rect.u += mbp.MarginLeft;
        _rect.du -= mbp.MarginLeft + mbp.MarginRight;
        _rect.du = Math.Max(TextDpi.ToTextDpi(TextDpi.MinWidth), _rect.du);
        _rect.dv = Math.Max(TextDpi.ToTextDpi(TextDpi.MinWidth), _rect.dv);
    }

    internal override List<Rect> GetRectangles(ContentElement e, int start, int length)
    {
        List<Rect> rectangles = new();
        if (Paragraph.Element == e)
            // We have found the element. Return rectangles for this paragraph.
            GetRectanglesForParagraphElement(out rectangles);
        return rectangles;
    }

    internal override void ValidateVisual(PTS.FSKUPDATE fskupdInherited)
    {
        // Obtain all mbd info
        var mbp = MbpInfo.FromElement(Paragraph.Element, Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        // MIRROR entire element to interface with underlying layout tree. 
        // Border/Padding does not need to be mirrored, as it'll be mirrored with the content.
        PtsHelper.UpdateMirroringTransform(PageFlowDirection, ThisFlowDirection, _visual,
            TextDpi.FromTextDpi(2 * _rect.u + _rect.du));

        // Add UIElementIsland to visual tree and set appropiate offset.
        var uiElementIsland = ((UIElementParagraph)Paragraph).UIElementIsland;
        if (uiElementIsland != null)
        {
            if (_visual.Children.Count != 1 || _visual.Children[0] != uiElementIsland)
            {
                // Disconnect UIElementIsland from its old parent.
                if (VisualTreeHelper.GetParent(uiElementIsland) is Visual currentParent)
                {
                    var parent = currentParent as ContainerVisual;
                    Invariant.Assert(parent != null, "Parent should always derives from ContainerVisual.");
                    parent.Children.Remove(uiElementIsland);
                }

                _visual.Children.Clear();
                _visual.Children.Add(uiElementIsland);
            }

            uiElementIsland.Offset = new PTS.FSVECTOR(_rect.u + mbp.BPLeft, _rect.v + mbp.BPTop).FromTextDpi();
        }
        else
        {
            _visual.Children.Clear();
        }

        // Draw background and borders.
        var backgroundBrush = (Brush)Paragraph.Element.GetValue(TextElement.BackgroundProperty);
        _visual.DrawBackgroundAndBorder(backgroundBrush, mbp.BorderBrush, mbp.Border, _rect.FromTextDpi(), IsFirstChunk,
            IsLastChunk);
    }

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        if (startPosition.CompareTo(((BlockUIContainer)Paragraph.Element).ContentEnd) < 0 &&
            endPosition.CompareTo(((BlockUIContainer)Paragraph.Element).ContentStart) > 0)
            return new RectangleGeometry(_rect.FromTextDpi());
        return null;
    }

    internal override ParagraphResult CreateParagraphResult()
    {
        return new UIElementParagraphResult(this);
    }

    internal override IInputElement InputHitTest(PTS.FSPOINT pt)
    {
        if (_rect.Contains(pt)) return Paragraph.Element as IInputElement;
        return null;
    }

    internal override TextContentRange GetTextContentRange()
    {
        var elementOwner = (BlockUIContainer)Paragraph.Element;
        return TextContainerHelper.GetTextContentRangeForTextElement(elementOwner);
    }
}