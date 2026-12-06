// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Element that represents InkCanvas selection
//


using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Media;

namespace MS.Internal.Ink;

internal sealed class InkCanvasSelection
{
    private readonly InkCanvas _inkCanvas;

    private InkCanvasSelectionHitResult? _activeSelectionHitResult;
    private bool _areStrokesChanged;
    private Rect _cachedStrokesBounds;
    private EventHandler _layoutUpdatedHandler;

    private List<UIElement> _selectedElements;

    private StrokeCollection _selectedStrokes;


    internal InkCanvasSelection(InkCanvas inkCanvas)
    {
        //validate
        ArgumentNullException.ThrowIfNull(inkCanvas);
        _inkCanvas = inkCanvas;

        _inkCanvas.FeedbackAdorner.UpdateBounds(Rect.Empty);
    }


    internal StrokeCollection SelectedStrokes
    {
        get
        {
            if (_selectedStrokes == null)
            {
                _selectedStrokes = new StrokeCollection();
                _areStrokesChanged = true;
            }

            return _selectedStrokes;
        }
    }

    internal ReadOnlyCollection<UIElement> SelectedElements
    {
        get
        {
            _selectedElements ??= new List<UIElement>();

            return new ReadOnlyCollection<UIElement>(_selectedElements);
        }
    }

    internal bool HasSelection => SelectedStrokes.Count != 0 || SelectedElements.Count != 0;

    internal Rect SelectionBounds => Rect.Union(GetStrokesBounds(), GetElementsUnionBounds());


    private IEnumerable<Rect> SelectedElementsBoundsEnumerator
    {
        get
        {
            // Ensure the elements have been rendered completely.
            EnusreElementsBounds();

            var innerCanvas = _inkCanvas.InnerCanvas;
            foreach (var element in SelectedElements)
            {
                // Get the transform from element to Canvas
                var elementToCanvas = element.TransformToAncestor(innerCanvas);

                // Get the element's render size.
                var size = element.RenderSize;

                Rect rect = new(0, 0, size.Width, size.Height); // Rect in element space
                rect = elementToCanvas.TransformBounds(rect); // Rect in Canvas space

                yield return rect;
            }
        }
    }


    internal void StartFeedbackAdorner(Rect feedbackRect, InkCanvasSelectionHitResult activeSelectionHitResult)
    {
        Debug.Assert(_inkCanvas.EditingCoordinator.UserIsEditing);
        Debug.Assert(activeSelectionHitResult != InkCanvasSelectionHitResult.None,
            "activeSelectionHitResult cannot be InkCanvasSelectionHitResult.None.");

        _activeSelectionHitResult = activeSelectionHitResult;

        var adornerLayer = AdornerLayer.GetAdornerLayer(_inkCanvas.InnerCanvas);

        // Until the next start, we are going to use this adorner regardless user will change feedback adorner or not during the editing.
        var feedbackAdorner = _inkCanvas.FeedbackAdorner;

        // The feedback adorner shouldn't have been connected to the adorner layer yet.
        Debug.Assert(VisualTreeHelper.GetParent(feedbackAdorner) == null,
            "feedbackAdorner shouldn't be added to tree.");

        // Now, attach the feedback adorner to the adorner layer. Then update its bounds
        adornerLayer.Add(feedbackAdorner);
        feedbackAdorner.UpdateBounds(feedbackRect);
    }

    internal void UpdateFeedbackAdorner(Rect feedbackRect)
    {
        Debug.Assert(VisualTreeHelper.GetParent(_inkCanvas.FeedbackAdorner)
                     == AdornerLayer.GetAdornerLayer(_inkCanvas.InnerCanvas),
            "feedbackAdorner should have been added to tree.");

        // Update the feedback bounds
        _inkCanvas.FeedbackAdorner.UpdateBounds(feedbackRect);
    }

    internal void EndFeedbackAdorner(Rect finalRectangle)
    {
        var adornerLayer = AdornerLayer.GetAdornerLayer(_inkCanvas.InnerCanvas);
        var feedbackAdorner = _inkCanvas.FeedbackAdorner;

        Debug.Assert(VisualTreeHelper.GetParent(feedbackAdorner) == adornerLayer,
            "feedbackAdorner should have been added to tree.");

        // Reset the feedback bounds and detach it from the adorner layer.
        feedbackAdorner.UpdateBounds(Rect.Empty);
        adornerLayer.Remove(feedbackAdorner);

        // Commit the new rectange of the selection.
        CommitChanges(finalRectangle, true);

        _activeSelectionHitResult = null;
    }

    internal void Select(StrokeCollection strokes, IList<UIElement> elements, bool raiseSelectionChanged)
    {
        // Can't be null.
        Debug.Assert(strokes != null && elements != null);

        //
        // check to see if we're different.  If not, there is no need to raise the changed event
        //
        var count = 0;
        SelectionIsDifferentThanCurrent(strokes, out var strokesAreDifferent, elements, out var elementsAreDifferent);

        // Besides the differences of both the stroks and the elements, there is a chance that the selected strokes and elements
        // have been removed from the InkCanvas. Meanwhile, we may still hold the reference of _inkCanvasSelection which is empty.
        // So, we should make sure to remove _inkCanvasSelection in this case.
        if (strokesAreDifferent || elementsAreDifferent)
        {
            if (strokesAreDifferent && SelectedStrokes.Count != 0)
            {
                // PERF-2006/05/02-WAYNEZEN,
                // Unsubscribe the event fisrt so that reseting IsSelected won't call into our handler.
                //
                // quit listening to changes
                //
                QuitListeningToStrokeChanges();

                count = SelectedStrokes.Count;
                for (var i = 0; i < count; i++) SelectedStrokes[i].IsSelected = false;
            }

            _selectedStrokes = strokes;
            _areStrokesChanged = true;
            _selectedElements = new List<UIElement>(elements);


            // PERF-2006/05/02-WAYNEZEN,
            // Update IsSelected property before adding the event handlers.
            // 
            // We don't have to render hollow strokes if the current mode isn't Select mode
            if (_inkCanvas.ActiveEditingMode == InkCanvasEditingMode.Select)
            {
                // 
                // Updating the visuals of the hitted strokes.
                count = strokes.Count;
                for (var i = 0; i < count; i++) strokes[i].IsSelected = true;
            }

            // Add a LayoutUpdated handler if it's necessary.
            UpdateCanvasLayoutUpdatedHandler();

            // Update our selection adorner manually
            UpdateSelectionAdorner();

            ListenToStrokeChanges();

            //
            // And finally... raise the SelectionChanged event
            //
            if (raiseSelectionChanged) _inkCanvas.RaiseSelectionChanged(EventArgs.Empty);
        }
    }

    internal void CommitChanges(Rect finalRectangle, bool raiseEvent)
    {
        // The follow moving or resizing raises SelectionMove or SelectionResize event
        // The out-side code could throw exception in the their handlers. We use try/finally block to protect our status.
        var selectionBounds = SelectionBounds;

        // 
        // If the selection is cleared programmatically somehow during user interaction, we will get an empty source rect.
        // We should check if the source still valid here. If not, no selection needs to be changed.
        if (selectionBounds.IsEmpty) return;

        try
        {
            QuitListeningToStrokeChanges();

            if (raiseEvent)
            {
                //
                // see if we resized
                //
                if (!DoubleUtil.AreClose(finalRectangle.Height, selectionBounds.Height)
                    || !DoubleUtil.AreClose(finalRectangle.Width, selectionBounds.Width))
                    //
                    // we resized
                    //
                    CommitResizeChange(finalRectangle);
                else if (!DoubleUtil.AreClose(finalRectangle.Top, selectionBounds.Top)
                         || !DoubleUtil.AreClose(finalRectangle.Left, selectionBounds.Left))
                    //
                    // we moved
                    //
                    CommitMoveChange(finalRectangle);
            }
            else
            {
                //
                // Just perform the move without raising any events.
                //
                MoveSelection(selectionBounds, finalRectangle);
            }
        }
        finally
        {
            ListenToStrokeChanges();
        }
    }

    internal void RemoveElement(UIElement removedElement)
    {
        // No selected element. Bail out
        if (_selectedElements == null || _selectedElements.Count == 0) return;

        if (_selectedElements.Remove(removedElement))
            // The element existed and was removed successfully.
            // Now if there is no selected element, we should remove our LayoutUpdated handler.
            if (_selectedElements.Count == 0)
            {
                UpdateCanvasLayoutUpdatedHandler();
                UpdateSelectionAdorner();
            }
    }

    internal void UpdateElementBounds(UIElement element, Matrix transform)
    {
        UpdateElementBounds(element, element, transform);
    }

    internal void UpdateElementBounds(UIElement originalElement, UIElement updatedElement, Matrix transform)
    {
        if (originalElement.DependencyObjectType.Id == updatedElement.DependencyObjectType.Id)
        {
            // Get the transform from element to Canvas
            var elementToCanvas = originalElement.TransformToAncestor(_inkCanvas.InnerCanvas);

            //cast to a FrameworkElement, nothing inherits from UIElement besides it right now
            var frameworkElement = originalElement as FrameworkElement;
            Size size;
            Thickness thickness = new();
            if (frameworkElement == null)
            {
                // Get the element's render size.
                size = originalElement.RenderSize;
            }
            else
            {
                size = new Size(frameworkElement.ActualWidth, frameworkElement.ActualHeight);
                thickness = frameworkElement.Margin;
            }

            Rect elementBounds = new(0, 0, size.Width, size.Height); // Rect in element space
            elementBounds = elementToCanvas.TransformBounds(elementBounds); // Rect in Canvas space

            // Now apply the matrix to the element bounds
            var newBounds = Rect.Transform(elementBounds, transform);

            if (!DoubleUtil.AreClose(elementBounds.Width, newBounds.Width))
            {
                if (frameworkElement == null)
                {
                    var newSize = originalElement.RenderSize;
                    newSize.Width = newBounds.Width;
                    updatedElement.RenderSize = newSize;
                }
                else
                {
                    ((FrameworkElement)updatedElement).Width = newBounds.Width;
                }
            }

            if (!DoubleUtil.AreClose(elementBounds.Height, newBounds.Height))
            {
                if (frameworkElement == null)
                {
                    var newSize = originalElement.RenderSize;
                    newSize.Height = newBounds.Height;
                    updatedElement.RenderSize = newSize;
                }
                else
                {
                    ((FrameworkElement)updatedElement).Height = newBounds.Height;
                }
            }

            var left = InkCanvas.GetLeft(originalElement);
            var top = InkCanvas.GetTop(originalElement);
            var right = InkCanvas.GetRight(originalElement);
            var bottom = InkCanvas.GetBottom(originalElement);

            Point originalPosition = new(); // Default as (0, 0)
            if (!double.IsNaN(left))
                originalPosition.X = left;
            else if (!double.IsNaN(right)) originalPosition.X = right;

            if (!double.IsNaN(top))
                originalPosition.Y = top;
            else if (!double.IsNaN(bottom)) originalPosition.Y = bottom;

            var newPosition = originalPosition * transform;

            if (!double.IsNaN(left))
                InkCanvas.SetLeft(updatedElement, newPosition.X - thickness.Left); // Left wasn't auto
            else if (!double.IsNaN(right))
                // NOTICE-2005/05/05-WAYNEZEN
                // Canvas.RightProperty means the distance between element right side and its parent Canvas
                // right side. The same definition is applied to Canvas.BottomProperty
                InkCanvas.SetRight(updatedElement,
                    right - (newPosition.X - originalPosition.X)); // Right wasn't not auto
            else
                InkCanvas.SetLeft(updatedElement,
                    newPosition.X - thickness.Left); // Both Left and Right were aut. Modify Left by default.

            if (!double.IsNaN(top))
                InkCanvas.SetTop(updatedElement, newPosition.Y - thickness.Top); // Top wasn't auto
            else if (!double.IsNaN(bottom))
                InkCanvas.SetBottom(updatedElement,
                    bottom - (newPosition.Y - originalPosition.Y)); // Bottom wasn't not auto
            else
                InkCanvas.SetTop(updatedElement,
                    newPosition.Y - thickness.Top); // Both Top and Bottom were aut. Modify Left by default.
        }
        else
        {
            Debug.Fail("The updatedElement has to be the same type as the originalElement.");
        }
    }

    internal void TransformStrokes(StrokeCollection strokes, Matrix matrix)
    {
        strokes.Transform(matrix, false /*Don't apply the transform to StylusTip*/);
    }

    internal InkCanvasSelectionHitResult HitTestSelection(Point pointOnInkCanvas)
    {
        // If Selection is moving or resizing now, we should returns the active hit result.
        if (_activeSelectionHitResult.HasValue) return _activeSelectionHitResult.Value;

        // No selection at all. Just return None.
        if (!HasSelection) return InkCanvasSelectionHitResult.None;

        // Get the transform from InkCanvas to SelectionAdorner
        var inkCanvasToSelectionAdorner = _inkCanvas.TransformToDescendant(_inkCanvas.SelectionAdorner);
        var pointOnSelectionAdorner = inkCanvasToSelectionAdorner.Transform(pointOnInkCanvas);

        var hitResult = _inkCanvas.SelectionAdorner.SelectionHandleHitTest(pointOnSelectionAdorner);

        // If the hit test returns Selection and there is one and only one element is selected.
        // We have to check whether we hit on inside the element.
        if (hitResult == InkCanvasSelectionHitResult.Selection
            && SelectedElements.Count == 1
            && SelectedStrokes.Count == 0)
        {
            var transformToInnerCanvas = _inkCanvas.TransformToDescendant(_inkCanvas.InnerCanvas);
            var pointOnInnerCanvas = transformToInnerCanvas.Transform(pointOnInkCanvas);

            // Try to find out whether we hit the single selement. If so, just return None.
            if (HasHitSingleSelectedElement(pointOnInnerCanvas)) hitResult = InkCanvasSelectionHitResult.None;
        }

        return hitResult;
    }

    internal void SelectionIsDifferentThanCurrent(StrokeCollection strokes,
        out bool strokesAreDifferent,
        IList<UIElement> elements,
        out bool elementsAreDifferent)
    {
        strokesAreDifferent = false;
        elementsAreDifferent = false;

        if (SelectedStrokes.Count == 0)
        {
            if (strokes.Count > 0) strokesAreDifferent = true;
        }
        else if (!StrokesAreEqual(SelectedStrokes, strokes))
        {
            strokesAreDifferent = true;
        }

        if (SelectedElements.Count == 0)
        {
            if (elements.Count > 0) elementsAreDifferent = true;
        }
        else if (!FrameworkElementArraysAreEqual(elements, SelectedElements))
        {
            elementsAreDifferent = true;
        }
    }


    private bool HasHitSingleSelectedElement(Point pointOnInnerCanvas)
    {
        var hasHit = false;

        if (SelectedElements.Count == 1)
        {
            var enumerator = SelectedElementsBoundsEnumerator.GetEnumerator();
            if (enumerator.MoveNext())
            {
                var elementRect = enumerator.Current;
                hasHit = elementRect.Contains(pointOnInnerCanvas);
            }
            else
            {
                Debug.Fail("An unexpected single selected Element");
            }
        }

        return hasHit;
    }

    private void QuitListeningToStrokeChanges()
    {
        _inkCanvas.Strokes?.StrokesChanged -= OnStrokeCollectionChanged;

        foreach (var s in SelectedStrokes) s.Invalidated -= OnStrokeInvalidated;
    }

    private void ListenToStrokeChanges()
    {
        _inkCanvas.Strokes?.StrokesChanged += OnStrokeCollectionChanged;

        foreach (var s in SelectedStrokes) s.Invalidated += OnStrokeInvalidated;
    }

    private void CommitMoveChange(Rect finalRectangle)
    {
        var selectionBounds = SelectionBounds;
        //
        //*** MOVED ***
        //
        InkCanvasSelectionEditingEventArgs args =
            new(selectionBounds, finalRectangle);

        _inkCanvas.RaiseSelectionMoving(args);

        if (!args.Cancel)
        {
            if (finalRectangle != args.NewRectangle) finalRectangle = args.NewRectangle;

            //
            // perform the move
            //
            MoveSelection(selectionBounds, finalRectangle);

            //
            // raise the 'changed' event
            //
            _inkCanvas.RaiseSelectionMoved(EventArgs.Empty);
        }
    }

    private void CommitResizeChange(Rect finalRectangle)
    {
        var selectionBounds = SelectionBounds;
        //
        // *** RESIZED ***
        //
        InkCanvasSelectionEditingEventArgs args =
            new(selectionBounds, finalRectangle);

        _inkCanvas.RaiseSelectionResizing(args);

        if (!args.Cancel)
        {
            if (finalRectangle != args.NewRectangle) finalRectangle = args.NewRectangle;

            //
            // perform the move
            //
            MoveSelection(selectionBounds, finalRectangle);

            //
            // raise the 'changed' event
            //
            _inkCanvas.RaiseSelectionResized(EventArgs.Empty);
        }
    }

    private void MoveSelection(Rect previousRect, Rect newRect)
    {
        //
        // compute our transform, but first remove our artificial border
        //
        var matrix = MapRectToRect(newRect, previousRect);

        //
        // transform the elements
        //
        var count = SelectedElements.Count;
        IList<UIElement> elements = SelectedElements;
        for (var i = 0; i < count; i++) UpdateElementBounds(elements[i], matrix);

        //
        // transform the strokes
        //
        if (SelectedStrokes.Count > 0)
        {
            TransformStrokes(SelectedStrokes, matrix);
            // Flag the change
            _areStrokesChanged = true;
        }

        if (SelectedElements.Count == 0)
            // If there is no element in the current selection, the inner canvas won't have layout changes.
            // So there is no LayoutUpdated event. We have to manually update the selection bounds.
            UpdateSelectionAdorner();

        // 
        // Always bring the new selection rectangle into the current view when the InkCanvas is hosted inside a ScrollViewer.
        _inkCanvas.BringIntoView(newRect);
    }

    private void OnCanvasLayoutUpdated(object sender, EventArgs e)
    {
        Debug.Assert(SelectedElements.Count != 0,
            "The handler only can be hooked up when there are elements being selected");

        // Update the selection adorner when receive the layout changed
        UpdateSelectionAdorner();
    }

    private void OnStrokeInvalidated(object sender, EventArgs e)
    {
        OnStrokeCollectionChanged(sender,
            new StrokeCollectionChangedEventArgs(new StrokeCollection(), new StrokeCollection()));
    }

    private void OnStrokeCollectionChanged(object target, StrokeCollectionChangedEventArgs e)
    {
        // If the strokes only get added to the InkCanvas, we don't have to update our internal selected strokes.
        if (e.Added.Count != 0 && e.Removed.Count == 0) return;

        foreach (var s in e.Removed)
            if (SelectedStrokes.Contains(s))
            {
                s.Invalidated -= OnStrokeInvalidated;
                s.IsSelected = false;

                // Now remove the stroke from our private collection.
                SelectedStrokes.Remove(s);
            }

        // Mark the strokes change
        _areStrokesChanged = true;
        UpdateSelectionAdorner();
    }

    private Rect GetStrokesBounds()
    {
        // Update the strokes bounds if they are changed.
        if (_areStrokesChanged)
        {
            _cachedStrokesBounds = SelectedStrokes.Count != 0 ? SelectedStrokes.GetBounds() : Rect.Empty;
            _areStrokesChanged = false;
        }

        return _cachedStrokesBounds;
    }

    private List<Rect> GetElementsBounds()
    {
        List<Rect> rects = new();

        if (SelectedElements.Count != 0)
            // The private SelectedElementsBounds property will ensure the size is got after rendering's done.
            foreach (var elementRect in SelectedElementsBoundsEnumerator)
                rects.Add(elementRect);

        return rects;
    }

    private Rect GetElementsUnionBounds()
    {
        if (SelectedElements.Count == 0) return Rect.Empty;

        var elementsBounds = Rect.Empty;

        // The private SelectedElementsBounds property will ensure the size is got after rendering's done.
        foreach (var elementRect in SelectedElementsBoundsEnumerator) elementsBounds.Union(elementRect);

        return elementsBounds;
    }

    private void UpdateSelectionAdorner()
    {
        // The Selection Adorner will be visible all the time unless the ActiveEditingMode is None.
        if (_inkCanvas.ActiveEditingMode != InkCanvasEditingMode.None)
        {
            Debug.Assert(_inkCanvas.SelectionAdorner.Visibility == Visibility.Visible,
                "SelectionAdorner should be always visible except under the None ActiveEditingMode");

            _inkCanvas.SelectionAdorner.UpdateSelectionWireFrame(GetStrokesBounds(), GetElementsBounds());
        }
        else
        {
            Debug.Assert(_inkCanvas.SelectionAdorner.Visibility == Visibility.Collapsed,
                "SelectionAdorner should be collapsed except if the ActiveEditingMode is None");
        }
    }

    private void EnusreElementsBounds()
    {
        var innerCanvas = _inkCanvas.InnerCanvas;

        // Make sure the arrange is valid. If not, we invoke UpdateLayout now.
        if (!innerCanvas.IsMeasureValid || !innerCanvas.IsArrangeValid) innerCanvas.UpdateLayout();
    }

    private static Matrix MapRectToRect(Rect target, Rect source)
    {
        if (source.IsEmpty)
            throw new ArgumentOutOfRangeException(nameof(source), SR.InvalidDiameter);
        /*
        In the horizontal direction:

                M11*source.left  + Dx = target.left
                M11*source.right + Dx = target.right

        Subtracting the equations yields:

                M11*(source.right - source.left) = target.right - target.left
        hence:
                M11 = (target.right - target.left) / (source.right - source.left)

        Having computed M11, solve the first equation for Dx:

                Dx = target.left - M11*source.left
        */
        var m11 = target.Width / source.Width;
        var dx = target.Left - m11 * source.Left;

        // Now do the same thing in the vertical direction
        var m22 = target.Height / source.Height;
        var dy = target.Top - m22 * source.Top;
        /*
        We are looking for the transformation that takes one upright rectangle to
        another.  This involves neither rotation nor shear, so:
        */
        return new Matrix(m11, 0, 0, m22, dx, dy);
    }

    private void UpdateCanvasLayoutUpdatedHandler()
    {
        // If there are selected elements, we should create a LayoutUpdated handler in order to monitor their arrange changes.
        // Otherwise, we don't have to listen the LayoutUpdated if there is no selected element at all.
        if (SelectedElements.Count != 0)
        {
            // Make sure we hook up the event handler.
            if (_layoutUpdatedHandler == null)
            {
                _layoutUpdatedHandler = OnCanvasLayoutUpdated;
                _inkCanvas.InnerCanvas.LayoutUpdated += _layoutUpdatedHandler;
            }
        }
        else
        {
            // Remove the handler if there is one.
            if (_layoutUpdatedHandler != null)
            {
                _inkCanvas.InnerCanvas.LayoutUpdated -= _layoutUpdatedHandler;
                _layoutUpdatedHandler = null;
            }
        }
    }

    private static bool StrokesAreEqual(StrokeCollection strokes1, StrokeCollection strokes2)
    {
        if (strokes1 == null && strokes2 == null) return true;
        //
        // we know that one of the stroke collections is
        // not null.  If the other one is, they're not
        // equal
        //
        if (strokes1 == null || strokes2 == null) return false;
        if (strokes1.Count != strokes2.Count) return false;
        foreach (var s in strokes1)
            if (!strokes2.Contains(s))
                return false;

        return true;
    }

    private static bool FrameworkElementArraysAreEqual(IList<UIElement> elements1, IList<UIElement> elements2)
    {
        if (elements1 == null && elements2 == null) return true;
        //
        // we know that one of the stroke collections is
        // not null.  If the other one is, they're not
        // equal
        //
        if (elements1 == null || elements2 == null) return false;
        if (elements1.Count != elements2.Count) return false;
        foreach (var e in elements1)
            if (!elements2.Contains(e))
                return false;

        return true;
    }
}