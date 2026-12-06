// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Text Object Models Text pattern provider
// Spec for TextPattern at TextPatternSpecM8.doc
// Spec for Text Object Model (TOM) at Text Object Model.doc
//

using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;
// ReadOnlyCollection
// PresentationSource
// SupportedTextSelection
// AutomationPeer
// ITextProvider
// IScrollInfo
// ITextContainer
// Visual

// MultiPageTextView

namespace MS.Internal.Automation;

internal class TextAdaptor : ITextProvider, IDisposable
{
    private readonly ITextContainer _textContainer;


    private readonly AutomationPeer _textPeer;


    internal TextAdaptor(AutomationPeer textPeer, ITextContainer textContainer)
    {
        Invariant.Assert(textContainer != null, "Invalid ITextContainer");
        Invariant.Assert(textPeer is TextAutomationPeer or ContentTextAutomationPeer, "Invalid AutomationPeer");
        _textPeer = textPeer;
        _textContainer = textContainer;
        _textContainer.Changed += OnTextContainerChanged;
        _textContainer.TextSelection?.Changed += OnTextSelectionChanged;
    }

    public void Dispose()
    {
        if (_textContainer != null && _textContainer.TextSelection != null)
            _textContainer.TextSelection.Changed -= OnTextSelectionChanged;
        GC.SuppressFinalize(this);
    }


    ITextRangeProvider[] ITextProvider.GetSelection()
    {
        ITextRange selection = _textContainer.TextSelection;
        if (selection == null) throw new InvalidOperationException(SR.TextProvider_TextSelectionNotSupported);
        return [new TextRangeAdaptor(this, selection.Start, selection.End, _textPeer)];
    }

    ITextRangeProvider[] ITextProvider.GetVisibleRanges()
    {
        ITextRangeProvider[] ranges = null;
        var textView = GetUpdatedTextView();
        if (textView != null)
        {
            List<TextSegment> visibleTextSegments = new();

            // Get visible portion of the document. 
            // FUTURE-2005/01/12-vsmirnov - Narrow the range by skipping partially visible 
            // rows (columns, pages) on each end. For this, we need to know the limit values
            // (percents of row_width/column_height, I guess) to decide on row/column/page visibility.
            // Also, need to define what to do with margin cases, like 2 rows (columns, pages) are 
            // in the view but none of them is visible enough.
            if (textView is MultiPageTextView)
            {
                // For MultiPageTextView assume that all current pages are entirely visible.
                visibleTextSegments.AddRange(textView.TextSegments);
            }
            else
            {
                // For all others TextViews get visible rectangle and hittest TopLeft and 
                // BottomRight points to retrieve visible range.
                // Find out the bounds of the area visible through all nested scroll areas
                var visibleRect = GetVisibleRectangle(textView);
                if (!visibleRect.IsEmpty)
                {
                    var visibleStart = textView.GetTextPositionFromPoint(visibleRect.TopLeft, true);
                    var visibleEnd = textView.GetTextPositionFromPoint(visibleRect.BottomRight, true);
                    visibleTextSegments.Add(new TextSegment(visibleStart, visibleEnd, true));
                }
            }

            // Create collection of TextRangeProviders for visible ranges.
            if (visibleTextSegments.Count > 0)
            {
                ranges = new ITextRangeProvider[visibleTextSegments.Count];
                for (var i = 0; i < visibleTextSegments.Count; i++)
                    ranges[i] = new TextRangeAdaptor(this, visibleTextSegments[i].Start, visibleTextSegments[i].End,
                        _textPeer);
            }
        }

        // If no text is visible in the control, return the degenerate text range 
        // (empty range) at the beginning of the document.
        ranges ??= [new TextRangeAdaptor(this, _textContainer.Start, _textContainer.Start, _textPeer)];
        return ranges;
    }

    ITextRangeProvider ITextProvider.RangeFromChild(IRawElementProviderSimple childElementProvider)
    {
        ArgumentNullException.ThrowIfNull(childElementProvider);

        // Retrieve DependencyObject from AutomationElement
        DependencyObject childElement;
        if (_textPeer is TextAutomationPeer)
            childElement = ((TextAutomationPeer)_textPeer).ElementFromProvider(childElementProvider);
        else
            childElement = ((ContentTextAutomationPeer)_textPeer).ElementFromProvider(childElementProvider);

        TextRangeAdaptor range = null;
        if (childElement != null)
        {
            ITextPointer rangeStart = null;
            ITextPointer rangeEnd = null;

            // Retrieve start and end positions for given element.
            // If element is TextElement, retrieve its Element Start and End positions.
            // If element is UIElement hosted by UIContainer (Inlien of Block), 
            // retrieve content Start and End positions of the container.
            // Otherwise scan ITextContainer to find a range for given element.
            if (childElement is TextElement)
            {
                rangeStart = ((TextElement)childElement).ElementStart;
                rangeEnd = ((TextElement)childElement).ElementEnd;
            }
            else
            {
                var parent = LogicalTreeHelper.GetParent(childElement);
                if (parent is InlineUIContainer or BlockUIContainer)
                {
                    rangeStart = ((TextElement)parent).ContentStart;
                    rangeEnd = ((TextElement)parent).ContentEnd;
                }
                else
                {
                    var position = _textContainer.Start.CreatePointer();
                    while (position.CompareTo(_textContainer.End) < 0)
                    {
                        var context = position.GetPointerContext(LogicalDirection.Forward);
                        if (context == TextPointerContext.ElementStart)
                        {
                            if (childElement == position.GetAdjacentElement(LogicalDirection.Forward))
                            {
                                rangeStart = position.CreatePointer(LogicalDirection.Forward);
                                position.MoveToElementEdge(ElementEdge.AfterEnd);
                                rangeEnd = position.CreatePointer(LogicalDirection.Backward);
                                break;
                            }
                        }
                        else if (context == TextPointerContext.EmbeddedElement)
                        {
                            if (childElement == position.GetAdjacentElement(LogicalDirection.Forward))
                            {
                                rangeStart = position.CreatePointer(LogicalDirection.Forward);
                                position.MoveToNextContextPosition(LogicalDirection.Forward);
                                rangeEnd = position.CreatePointer(LogicalDirection.Backward);
                                break;
                            }
                        }

                        position.MoveToNextContextPosition(LogicalDirection.Forward);
                    }
                }
            }

            // Create range
            if (rangeStart != null && rangeEnd != null)
                range = new TextRangeAdaptor(this, rangeStart, rangeEnd, _textPeer);
        }

        if (range == null) throw new InvalidOperationException(SR.TextProvider_InvalidChildElement);
        return range;
    }

    ITextRangeProvider ITextProvider.RangeFromPoint(Point location)
    {
        TextRangeAdaptor range = null;
        var textView = GetUpdatedTextView();
        if (textView != null)
        {
            // Convert the screen point to the element space coordinates.
            location = ScreenToClient(location, textView.RenderScope);
            var position = textView.GetTextPositionFromPoint(location, true);
            if (position != null) range = new TextRangeAdaptor(this, position, position, _textPeer);
        }

        if (range == null) throw new ArgumentException(SR.TextProvider_InvalidPoint);
        return range;
    }

    ITextRangeProvider ITextProvider.DocumentRange =>
        new TextRangeAdaptor(this, _textContainer.Start, _textContainer.End, _textPeer);

    SupportedTextSelection ITextProvider.SupportedTextSelection => _textContainer.TextSelection == null
        ? SupportedTextSelection.None
        : SupportedTextSelection.Single;


    internal Rect[] GetBoundingRectangles(ITextPointer start, ITextPointer end, bool clipToView, bool transformToScreen)
    {
        var textView = GetUpdatedTextView();
        if (textView == null) return [];

        // If start/end positions are not in the visible range, move them to the first/last visible positions.
        var textSegments = textView.TextSegments;
        if (textSegments.Count > 0)
        {
            if (!textView.Contains(start) && start.CompareTo(textSegments[0].Start) < 0)
                start = textSegments[0].Start.CreatePointer();
            if (!textView.Contains(end) && end.CompareTo(textSegments[^1].End) > 0)
                end = textSegments[^1].End.CreatePointer();
        }

        if (!textView.Contains(start) || !textView.Contains(end)) return [];

        start = start.CreatePointer();
        end = end.CreatePointer();

        TextRangeAdaptor.MoveToInsertionPosition(start, LogicalDirection.Forward);
        TextRangeAdaptor.MoveToInsertionPosition(end, LogicalDirection.Backward);

        var visibleRect = Rect.Empty;
        if (clipToView)
        {
            visibleRect = GetVisibleRectangle(textView);
            // If clipping into view and visible rect is empty, return.
            if (visibleRect.IsEmpty) return [];
        }

        List<Rect> rectangles = new();
        var position = start.CreatePointer();
        while (position.CompareTo(end) < 0)
        {
            var lineRange = textView.GetLineRange(position);
            if (!lineRange.IsNull)
            {
                // Since range is limited to just one line, GetTightBoundingGeometry will return tight bounding
                // rectangle for given range. It will also work correctly with bidi text.
                var first = lineRange.Start.CompareTo(start) <= 0 ? start : lineRange.Start;
                var last = lineRange.End.CompareTo(end) >= 0 ? end : lineRange.End;
                var lineRect = Rect.Empty;
                var geometry = textView.GetTightBoundingGeometryFromTextPositions(first, last);
                if (geometry != null)
                {
                    lineRect = geometry.Bounds;
                    if (clipToView) lineRect.Intersect(visibleRect);
                    if (!lineRect.IsEmpty)
                    {
                        if (transformToScreen)
                            lineRect = new Rect(ClientToScreen(lineRect.TopLeft, textView.RenderScope),
                                ClientToScreen(lineRect.BottomRight, textView.RenderScope));
                        rectangles.Add(lineRect);
                    }
                }
            }

            if (position.MoveToLineBoundary(1) == 0) position = end;
        }

        return [.. rectangles];
    }

    internal ITextView GetUpdatedTextView()
    {
        var textView = _textContainer.TextView;
        if (textView != null)
            if (!textView.IsValid)
            {
                if (!textView.Validate()) textView = null;
                if (textView != null && !textView.IsValid) textView = null;
            }

        return textView;
    }

    internal void Select(ITextPointer start, ITextPointer end)
    {
        // Update the selection range
        _textContainer.TextSelection?.Select(start, end);
    }

    internal void ScrollIntoView(ITextPointer start, ITextPointer end, bool alignToTop)
    {
        // Calculate the bounding rectangle for the range
        var rangeBounds = Rect.Empty;
        var lineBounds = GetBoundingRectangles(start, end, false, false);
        foreach (var rect in lineBounds) rangeBounds.Union(rect);

        var textView = GetUpdatedTextView();
        if (textView != null && !rangeBounds.IsEmpty)
        {
            // Find out the visible portion of the range.
            var visibleRect = GetVisibleRectangle(textView);
            var rangeVisibleBounds = Rect.Intersect(rangeBounds, visibleRect);
            if (rangeVisibleBounds == rangeBounds)
                // The range is already in the view. It's probably not aligned as requested, 
                // but who cares since it's entirely visible anyway.
                return;

            // Ensure the visibility of the range. 
            // BringIntoView will do most of the magic except the very first scroll
            // in order to satisfy the requested alignment.
            var renderScope = textView.RenderScope;
            Visual visual = renderScope;
            while (visual != null)
            {
                if (visual is IScrollInfo isi)
                {
                    // Transform the bounding rectangle into the IScrollInfo coordinates.
                    if (visual != renderScope)
                    {
                        var childToParent = renderScope.TransformToAncestor(visual);
                        rangeBounds = childToParent.TransformBounds(rangeBounds);
                    }

                    if (isi.CanHorizontallyScroll)
                        isi.SetHorizontalOffset(alignToTop ? rangeBounds.Left : rangeBounds.Right - isi.ViewportWidth);
                    if (isi.CanVerticallyScroll)
                        isi.SetVerticalOffset(alignToTop ? rangeBounds.Top : rangeBounds.Bottom - isi.ViewportHeight);
                    break;
                }

                visual = VisualTreeHelper.GetParent(visual) as Visual;
            }

            var fe = renderScope as FrameworkElement;
            fe?.BringIntoView(rangeVisibleBounds);
        }
        else
        {
            // If failed to retrive range bounds, try to Bring into view closes element.
            var pointer = alignToTop ? start.CreatePointer() : end.CreatePointer();
            pointer.MoveToElementEdge(alignToTop ? ElementEdge.AfterStart : ElementEdge.AfterEnd);
            var element = pointer.GetAdjacentElement(LogicalDirection.Backward) as FrameworkContentElement;
            element?.BringIntoView();
        }
    }

    // convert a range given by TextPointers to a UIA TextRange
    // (helper method for raising ActiveTextPositionChanged event)
    internal ITextRangeProvider TextRangeFromTextPointers(ITextPointer rangeStart, ITextPointer rangeEnd)
    {
        // special case for the entire range
        if (rangeStart == null && rangeEnd == null)
            return null;

        // map null into the appropriate endpoint
        rangeStart ??= _textContainer.Start;
        rangeEnd ??= _textContainer.End;

        // if either pointer belongs to the wrong tree, return null (meaning "entire range")
        if (rangeStart.TextContainer != _textContainer || rangeEnd.TextContainer != _textContainer)
            return null;

        // swap the pointers, if necessary
        if (rangeStart.CompareTo(rangeEnd) > 0)
        {
            var temp = rangeStart;
            rangeStart = rangeEnd;
            rangeEnd = rangeStart;
        }

        // return the resulting range, wrapped so that it's ready for use by UIA
        ITextRangeProvider textRange = new TextRangeAdaptor(this, rangeStart, rangeEnd, _textPeer);
        return TextRangeProviderWrapper.WrapArgument(textRange, _textPeer);
    }


    private void OnTextContainerChanged(object sender, TextContainerChangedEventArgs e)
    {
        _textPeer.RaiseAutomationEvent(AutomationEvents.TextPatternOnTextChanged);
    }

    private void OnTextSelectionChanged(object sender, EventArgs e)
    {
        _textPeer.RaiseAutomationEvent(AutomationEvents.TextPatternOnTextSelectionChanged);
    }

    private Rect GetVisibleRectangle(ITextView textView)
    {
        Rect visibleRect = new(textView.RenderScope.RenderSize);
        var visual = VisualTreeHelper.GetParent(textView.RenderScope) as Visual;

        while (visual != null && visibleRect != Rect.Empty)
        {
            if (VisualTreeHelper.GetClip(visual) != null)
            {
                var transform = textView.RenderScope.TransformToAncestor(visual).Inverse;
                // Safer version of transform to descendent (doing the inverse ourself), 
                // we want the rect inside of our space. (Which is always rectangular and much nicer to work with).
                if (transform != null)
                {
                    var rectBounds = VisualTreeHelper.GetClip(visual).Bounds;
                    rectBounds = transform.TransformBounds(rectBounds);
                    visibleRect.Intersect(rectBounds);
                }
                else
                {
                    // No visibility if non-invertable transform exists.
                    visibleRect = Rect.Empty;
                }
            }

            visual = VisualTreeHelper.GetParent(visual) as Visual;
        }

        return visibleRect;
    }

    private Point ClientToScreen(Point point, Visual visual)
    {
        if (AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures)
            return ObsoleteClientToScreen(point, visual);

        try
        {
            point = visual.PointToScreen(point);
        }
        catch (InvalidOperationException)
        {
        }

        return point;
    }

    private Point ObsoleteClientToScreen(Point point, Visual visual)
    {
        var presentationSource = PresentationSource.CriticalFromVisual(visual);
        if (presentationSource != null)
        {
            var transform = visual.TransformToAncestor(presentationSource.RootVisual);
            if (transform != null) point = transform.Transform(point);
        }

        return PointUtil.ClientToScreen(point, presentationSource);
    }

    private Point ScreenToClient(Point point, Visual visual)
    {
        if (AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures)
            return ObsoleteScreenToClient(point, visual);

        try
        {
            point = visual.PointFromScreen(point);
        }
        catch (InvalidOperationException)
        {
        }

        return point;
    }

    private Point ObsoleteScreenToClient(Point point, Visual visual)
    {
        var presentationSource = PresentationSource.CriticalFromVisual(visual);
        point = PointUtil.ScreenToClient(point, presentationSource);
        if (presentationSource != null)
        {
            var transform = visual.TransformToAncestor(presentationSource.RootVisual);
            if (transform != null)
            {
                transform = transform.Inverse;
                if (transform != null) point = transform.Transform(point);
            }
        }

        return point;
    }
}