// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextViewBase is a minimal base class, providing only 
//              the functionality common across TextViews.
// 

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
// ReadOnlyCollection
// Point, Rect, ...
// DocumentPageView
// ITextView, ITextContainer

// VisualTreeHelper

namespace MS.Internal.Documents;

internal abstract class TextViewBase : ITextView
{
    internal abstract UIElement RenderScope { get; }

    internal abstract ITextContainer TextContainer { get; }

    internal abstract bool IsValid { get; }

    internal virtual bool RendersOwnSelection => false;


    internal abstract ReadOnlyCollection<TextSegment> TextSegments { get; }


    public event BringPositionIntoViewCompletedEventHandler BringPositionIntoViewCompleted;

    public event BringPointIntoViewCompletedEventHandler BringPointIntoViewCompleted;

    public event BringLineIntoViewCompletedEventHandler BringLineIntoViewCompleted;

    public event BringPageIntoViewCompletedEventHandler BringPageIntoViewCompleted;

    public event EventHandler Updated;


    ITextPointer ITextView.GetTextPositionFromPoint(Point point, bool snapToText)
    {
        return GetTextPositionFromPoint(point, snapToText);
    }

    Rect ITextView.GetRectangleFromTextPosition(ITextPointer position)
    {
        return GetRectangleFromTextPosition(position);
    }

    Rect ITextView.GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        return GetRawRectangleFromTextPosition(position, out transform);
    }

    Geometry ITextView.GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        return GetTightBoundingGeometryFromTextPositions(startPosition, endPosition);
    }

    ITextPointer ITextView.GetPositionAtNextLine(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved)
    {
        return GetPositionAtNextLine(position, suggestedX, count, out newSuggestedX, out linesMoved);
    }

    ITextPointer ITextView.GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count,
        out Point newSuggestedOffset, out int pagesMoved)
    {
        return GetPositionAtNextPage(position, suggestedOffset, count, out newSuggestedOffset, out pagesMoved);
    }

    bool ITextView.IsAtCaretUnitBoundary(ITextPointer position)
    {
        return IsAtCaretUnitBoundary(position);
    }

    ITextPointer ITextView.GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        return GetNextCaretUnitPosition(position, direction);
    }

    ITextPointer ITextView.GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        return GetBackspaceCaretUnitPosition(position);
    }

    TextSegment ITextView.GetLineRange(ITextPointer position)
    {
        return GetLineRange(position);
    }

    ReadOnlyCollection<GlyphRun> ITextView.GetGlyphRuns(ITextPointer start, ITextPointer end)
    {
        return GetGlyphRuns(start, end);
    }

    bool ITextView.Contains(ITextPointer position)
    {
        return Contains(position);
    }

    void ITextView.BringPositionIntoViewAsync(ITextPointer position, object userState)
    {
        BringPositionIntoViewAsync(position, userState);
    }

    void ITextView.BringPointIntoViewAsync(Point point, object userState)
    {
        BringPointIntoViewAsync(point, userState);
    }

    void ITextView.BringLineIntoViewAsync(ITextPointer position, double suggestedX, int count, object userState)
    {
        BringLineIntoViewAsync(position, suggestedX, count, userState);
    }

    void ITextView.BringPageIntoViewAsync(ITextPointer position, Point suggestedOffset, int count, object userState)
    {
        BringPageIntoViewAsync(position, suggestedOffset, count, userState);
    }

    void ITextView.CancelAsync(object userState)
    {
        CancelAsync(userState);
    }

    bool ITextView.Validate()
    {
        return Validate();
    }

    bool ITextView.Validate(Point point)
    {
        return Validate(point);
    }

    bool ITextView.Validate(ITextPointer position)
    {
        return Validate(position);
    }

    void ITextView.ThrottleBackgroundTasksForUserInput()
    {
        ThrottleBackgroundTasksForUserInput();
    }

    UIElement ITextView.RenderScope => RenderScope;

    ITextContainer ITextView.TextContainer => TextContainer;

    bool ITextView.IsValid => IsValid;

    bool ITextView.RendersOwnSelection => RendersOwnSelection;

    ReadOnlyCollection<TextSegment> ITextView.TextSegments => TextSegments;


    internal abstract ITextPointer GetTextPositionFromPoint(Point point, bool snapToText);

    internal virtual Rect GetRectangleFromTextPosition(ITextPointer position)
    {
        var rect = GetRawRectangleFromTextPosition(position, out var transform);
        // Transform must not be null. TextViews returning no transform should return identity
        Invariant.Assert(transform != null);
        if (rect != Rect.Empty) rect = transform.TransformBounds(rect);
        return rect;
    }

    internal abstract Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform);

    internal abstract Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition,
        ITextPointer endPosition);

    internal abstract ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count,
        out double newSuggestedX, out int linesMoved);

    internal virtual ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count,
        out Point newSuggestedOffset, out int pagesMoved)
    {
        newSuggestedOffset = suggestedOffset;
        pagesMoved = 0;
        return position;
    }

    internal abstract bool IsAtCaretUnitBoundary(ITextPointer position);

    internal abstract ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction);

    internal abstract ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position);

    internal abstract TextSegment GetLineRange(ITextPointer position);

    internal virtual ReadOnlyCollection<GlyphRun> GetGlyphRuns(ITextPointer start, ITextPointer end)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        return [];
    }

    internal abstract bool Contains(ITextPointer position);

    internal static void BringRectIntoViewMinimally(ITextView textView, Rect rect)
    {
        if (textView.RenderScope is IScrollInfo isi)
        {
            // Initialize the viewport
            Rect viewport = new(isi.HorizontalOffset, isi.VerticalOffset, isi.ViewportWidth, isi.ViewportHeight);
            rect.X += viewport.X;
            rect.Y += viewport.Y;

            // Compute the offsets required to minimally scroll the child maximally into view.
            var minX = ScrollContentPresenter.ComputeScrollOffsetWithMinimalScroll(viewport.Left, viewport.Right,
                rect.Left, rect.Right);
            var minY = ScrollContentPresenter.ComputeScrollOffsetWithMinimalScroll(viewport.Top, viewport.Bottom,
                rect.Top, rect.Bottom);

            // We have computed the scrolling offsets; scroll to them.
            isi.SetHorizontalOffset(minX);
            isi.SetVerticalOffset(minY);

            // Adjust rect to reflect changes and allow outer IScrollInfos to react
            if (FrameworkElement.GetFrameworkParent(textView.RenderScope) is FrameworkElement frameworkParent)
            {
                if (isi.ViewportWidth > 0) rect.X -= minX;
                if (isi.ViewportHeight > 0) rect.Y -= minY;
                frameworkParent.BringIntoView(rect);
            }
        }
        else
        {
            ((FrameworkElement)textView.RenderScope).BringIntoView(rect);
        }
    }

    internal virtual void BringPositionIntoViewAsync(ITextPointer position, object userState)
    {
        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        OnBringPositionIntoViewCompleted(
            new BringPositionIntoViewCompletedEventArgs(position, Contains(position), null, false, userState));
    }

    internal virtual void BringPointIntoViewAsync(Point point, object userState)
    {
        ITextPointer position;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        position = GetTextPositionFromPoint(point, true);
        OnBringPointIntoViewCompleted(
            new BringPointIntoViewCompletedEventArgs(point, position, position != null, null, false, userState));
    }

    internal virtual void BringLineIntoViewAsync(ITextPointer position, double suggestedX, int count, object userState)
    {
        ITextPointer newPosition;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        newPosition = GetPositionAtNextLine(position, suggestedX, count, out var newSuggestedX, out var linesMoved);
        OnBringLineIntoViewCompleted(new BringLineIntoViewCompletedEventArgs(position, suggestedX, count, newPosition,
            newSuggestedX, linesMoved, linesMoved == count, null, false, userState));
    }

    internal virtual void BringPageIntoViewAsync(ITextPointer position, Point suggestedOffset, int count,
        object userState)
    {
        ITextPointer newPosition;

        // Verify that layout information is valid. Cannot continue if not valid.
        if (!IsValid) throw new InvalidOperationException(SR.TextViewInvalidLayout);
        newPosition = GetPositionAtNextPage(position, suggestedOffset, count, out var newSuggestedOffset,
            out var pagesMoved);
        OnBringPageIntoViewCompleted(new BringPageIntoViewCompletedEventArgs(position, suggestedOffset, count,
            newPosition, newSuggestedOffset, pagesMoved, pagesMoved == count, null, false, userState));
    }

    internal virtual void CancelAsync(object userState)
    {
    }

    internal virtual bool Validate()
    {
        return IsValid;
    }

    internal virtual bool Validate(Point point)
    {
        return Validate();
    }

    internal virtual bool Validate(ITextPointer position)
    {
        Validate();
        return IsValid && Contains(position);
    }

    internal virtual void ThrottleBackgroundTasksForUserInput()
    {
    }


    protected virtual void OnBringPositionIntoViewCompleted(BringPositionIntoViewCompletedEventArgs e)
    {
        if (BringPositionIntoViewCompleted != null) BringPositionIntoViewCompleted(this, e);
    }

    protected virtual void OnBringPointIntoViewCompleted(BringPointIntoViewCompletedEventArgs e)
    {
        if (BringPointIntoViewCompleted != null) BringPointIntoViewCompleted(this, e);
    }

    protected virtual void OnBringLineIntoViewCompleted(BringLineIntoViewCompletedEventArgs e)
    {
        if (BringLineIntoViewCompleted != null) BringLineIntoViewCompleted(this, e);
    }

    protected virtual void OnBringPageIntoViewCompleted(BringPageIntoViewCompletedEventArgs e)
    {
        if (BringPageIntoViewCompleted != null) BringPageIntoViewCompleted(this, e);
    }

    protected virtual void OnUpdated(EventArgs e)
    {
        if (Updated != null) Updated(this, e);
    }

    protected virtual Transform GetAggregateTransform(Transform firstTransform, Transform secondTransform)
    {
        Invariant.Assert(firstTransform != null);
        Invariant.Assert(secondTransform != null);

        if (firstTransform.IsIdentity)
            // First transform is Identity. No aggregation needed. Return second transform.
            return secondTransform;

        if (secondTransform.IsIdentity)
            // Second transform is Identity. No aggregation needed. Return first transform.
            return firstTransform;

        // Both transforms are non-identity. Return matrix transform that is the product of firstTransform * secondTransform
        Transform transform = new MatrixTransform(firstTransform.Value * secondTransform.Value);
        return transform;
    }
}