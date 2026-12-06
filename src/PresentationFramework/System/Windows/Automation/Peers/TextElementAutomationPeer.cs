// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: AutomationPeer associated with TextElements.
//

using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Documents;
// ITextContainer
// Geometry
// HwndSource

// TextContainerHelper

namespace System.Windows.Automation.Peers;

public class TextElementAutomationPeer : ContentTextAutomationPeer
{
    public TextElementAutomationPeer(TextElement owner)
        : base(owner)
    {
    }

    internal bool? IsTextViewVisible
    {
        get
        {
            var textElement = (TextElement)Owner;
            var textView = textElement?.TextContainer?.TextView;
            var uiElement = textView?.RenderScope;
            return uiElement?.IsVisible;
        }
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        var textElement = (TextElement)Owner;
        return TextContainerHelper.GetAutomationPeersFromRange(textElement.ContentStart, textElement.ContentEnd, null);
    }

    protected override Rect GetBoundingRectangleCore()
    {
        var textElement = (TextElement)Owner;
        var textView = textElement.TextContainer.TextView;

        if (textView == null || !textView.IsValid) return Rect.Empty;

        var geometry =
            textView.GetTightBoundingGeometryFromTextPositions(textElement.ContentStart, textElement.ContentEnd);

        if (geometry != null)
        {
            var presentationSource = PresentationSource.CriticalFromVisual(textView.RenderScope);

            if (presentationSource == null) return Rect.Empty;


            // If the source isn't an HwnSource, there's not much we can do, return empty rect
            if (presentationSource is not HwndSource hwndSource) return Rect.Empty;

            var rectElement = geometry.Bounds;
            var rectRoot = PointUtil.ElementToRoot(rectElement, textView.RenderScope, presentationSource);
            var rectClient = PointUtil.RootToClient(rectRoot, presentationSource);
            var rectScreen = PointUtil.ClientToScreen(rectClient, hwndSource);

            return rectScreen;
        }

        return Rect.Empty;
    }

    protected override Point GetClickablePointCore()
    {
        Point pt = new();

        var textElement = (TextElement)Owner;
        var textView = textElement.TextContainer.TextView;
        if (textView == null || !textView.IsValid || (!textView.Contains(textElement.ContentStart) &&
                                                      !textView.Contains(textElement.ContentEnd))) return pt;

        var presentationSource = PresentationSource.CriticalFromVisual(textView.RenderScope);

        if (presentationSource == null) return pt;


        // If the source isn't an HwnSource, there's not much we can do, return empty rect
        if (presentationSource is not HwndSource hwndSource) return pt;

        var endPosition = textElement.ContentStart.GetNextInsertionPosition(LogicalDirection.Forward);
        if (endPosition == null || endPosition.CompareTo(textElement.ContentEnd) > 0)
            endPosition = textElement.ContentEnd;

        var rectElement = CalculateVisibleRect(textView, textElement, textElement.ContentStart, endPosition);
        var rectRoot = PointUtil.ElementToRoot(rectElement, textView.RenderScope, presentationSource);
        var rectClient = PointUtil.RootToClient(rectRoot, presentationSource);
        var rectScreen = PointUtil.ClientToScreen(rectClient, hwndSource);

        pt = new Point(rectScreen.Left + rectScreen.Width * 0.5, rectScreen.Top + rectScreen.Height * 0.5);

        return pt;
    }

    protected override bool IsOffscreenCore()
    {
        var behavior = AutomationProperties.GetIsOffscreenBehavior(Owner);

        switch (behavior)
        {
            case IsOffscreenBehavior.Onscreen:
                return false;

            case IsOffscreenBehavior.Offscreen:
                return true;

            default:
            {
                var textElement = (TextElement)Owner;
                var textView = textElement.TextContainer.TextView;
                if (textView == null || !textView.IsValid || (!textView.Contains(textElement.ContentStart) &&
                                                              !textView.Contains(textElement.ContentEnd))) return true;

                if (CalculateVisibleRect(textView, textElement, textElement.ContentStart, textElement.ContentEnd) ==
                    Rect.Empty) return true;

                return false;
            }
        }
    }

    private Rect CalculateVisibleRect(ITextView textView, TextElement textElement, TextPointer startPointer,
        TextPointer endPointer)
    {
        var geometry = textView.GetTightBoundingGeometryFromTextPositions(startPointer, endPointer);
        var visibleRect = geometry != null ? geometry.Bounds : Rect.Empty;
        Visual visual = textView.RenderScope;
        while (visual != null && visibleRect != Rect.Empty)
        {
            if (VisualTreeHelper.GetClip(visual) != null)
            {
                var transform = textView.RenderScope.TransformToAncestor(visual).Inverse;

                // Safer version of transform to descendent (doing the inverse ourself), 
                // we want the rect inside of our space. (Which is always rectangular and much nicer to work with)
                if (transform != null)
                {
                    var rectBounds = VisualTreeHelper.GetClip(visual).Bounds;
                    rectBounds = transform.TransformBounds(rectBounds);

                    visibleRect.Intersect(rectBounds);
                }
                else
                {
                    // No visibility if non-invertable transform exists.
                    return Rect.Empty;
                }
            }

            visual = VisualTreeHelper.GetParent(visual) as Visual;
        }

        return visibleRect;
    }

    internal override List<AutomationPeer> GetAutomationPeersFromRange(ITextPointer start, ITextPointer end)
    {
        // Force children connection to automation tree.
        GetChildren();

        var textElement = (TextElement)Owner;
        return TextContainerHelper.GetAutomationPeersFromRange(start, end, textElement.ContentStart);
    }
}