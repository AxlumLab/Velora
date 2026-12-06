// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      A rendering element which binds to the strokes data
//

using System.Windows.Automation.Peers;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.Ink;
using Renderer = System.Windows.Ink.Renderer;

namespace System.Windows.Controls;

public class InkPresenter : Decorator
{
    public static readonly DependencyProperty StrokesProperty =
        DependencyProperty.Register(
            "Strokes",
            typeof(StrokeCollection),
            typeof(InkPresenter),
            new FrameworkPropertyMetadata(
                new StrokeCollectionDefaultValueFactory(),
                OnStrokesChanged),
            delegate(object value) { return value != null; });

    //
    // HighContrast support
    //
    private readonly InkPresenterHighContrastCallback _contrastCallback;


    private readonly Renderer _renderer;
    private Rect? _cachedBounds;

    private Size _constraintSize;
    private bool _hasAddedRoot;


    public InkPresenter()
    {
        // Create the internal Renderer object.
        _renderer = new Renderer();

        SetStrokesChangedHandlers(Strokes, null);

        _contrastCallback = new InkPresenterHighContrastCallback(this);

        // Register rti high contrast callback. Then check whether we are under the high contrast already.
        HighContrastHelper.RegisterHighContrastCallback(_contrastCallback);
        if (SystemParameters.HighContrast) _contrastCallback.TurnHighContrastOn(SystemColors.WindowTextColor);

        _constraintSize = Size.Empty;
    }

    public StrokeCollection Strokes
    {
        get => (StrokeCollection)GetValue(StrokesProperty);
        set => SetValue(StrokesProperty, value);
    }


    protected override int VisualChildrenCount
    {
        get
        {
            // we can have 4 states:-
            // 1. no children
            // 2. only base.Child
            // 3. only _renderer.RootVisual as the child
            // 4. both base.Child and  _renderer.RootVisual

            if (base.Child != null)
            {
                if (_hasAddedRoot) return 2;

                return 1;
            }

            if (_hasAddedRoot) return 1;

            return 0;
        }
    }


    private Rect StrokesBounds
    {
        get
        {
            if (_cachedBounds == null) _cachedBounds = Strokes.GetBounds();

            return _cachedBounds.Value;
        }
    }


    public void AttachVisuals(Visual visual, DrawingAttributes drawingAttributes)
    {
        VerifyAccess();

        EnsureRootVisual();
        _renderer.AttachIncrementalRendering(visual, drawingAttributes);
    }

    public void DetachVisuals(Visual visual)
    {
        VerifyAccess();

        EnsureRootVisual();
        _renderer.DetachIncrementalRendering(visual);
    }

    private static void OnStrokesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var inkPresenter = (InkPresenter)d;

        var oldValue = (StrokeCollection)e.OldValue;
        var newValue = (StrokeCollection)e.NewValue;

        inkPresenter.SetStrokesChangedHandlers(newValue, oldValue);
        inkPresenter.OnStrokeChanged(inkPresenter, EventArgs.Empty);
    }


    protected override Size MeasureOverride(Size constraint)
    {
        // No need to call VerifyAccess since we call the method on the base here.

        var strokes = Strokes;

        // Measure the child first
        var newSize = base.MeasureOverride(constraint);

        // If there are strokes in IP, we need to combine the size to final size.
        if (strokes != null && strokes.Count != 0)
        {
            // Get the bounds of the stroks
            var boundingRect = StrokesBounds;

            // If we have an empty bounding box or the Right/Bottom value is negative,
            // an empty size will be returned.
            if (!boundingRect.IsEmpty && boundingRect.Right > 0.0 && boundingRect.Bottom > 0.0)
            {
                // The new size needs to contain the right boundary and bottom boundary.
                Size sizeStrokes = new(boundingRect.Right, boundingRect.Bottom);

                newSize.Width = Math.Max(newSize.Width, sizeStrokes.Width);
                newSize.Height = Math.Max(newSize.Height, sizeStrokes.Height);
            }
        }

        if (Child != null)
            _constraintSize = constraint;
        else
            _constraintSize = Size.Empty;

        return newSize;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        VerifyAccess();

        EnsureRootVisual();

        // 
        // When we arrange the child, we shouldn't count in the strokes' bounds. 
        // We only use the constraint size for the child.
        var availableSize = arrangeSize;
        if (!_constraintSize.IsEmpty)
            availableSize = new Size(Math.Min(arrangeSize.Width, _constraintSize.Width),
                Math.Min(arrangeSize.Height, _constraintSize.Height));

        // We arrange our child as what Decorator does 
        // exceopt we are using the available size computed from our cached measure size.
        var child = Child;
        child?.Arrange(new Rect(availableSize));

        return arrangeSize;
    }

    protected override Geometry GetLayoutClip(Size layoutSlotSize)
    {
        // 
        // By default an FE will clip its content if the ink size exceeds the layout size (the final arrange size).
        // Since we are auto growing, the ink size is same as the desired size. So it ends up the strokes will be clipped
        // regardless ClipToBounds is set or not. 
        // We override the GetLayoutClip method so that we can bypass the default layout clip if ClipToBounds is set to false.
        // So we allow the ink to be drown anywhere when no clip is set.
        if (ClipToBounds) return base.GetLayoutClip(layoutSlotSize);

        return null;
    }

    protected override Visual GetVisualChild(int index)
    {
        var count = VisualChildrenCount;

        if (count == 2)
            return index switch
            {
                0 => base.Child,
                1 => _renderer.RootVisual,
                _ => throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange)
            };

        if (index == 0 && count == 1)
        {
            if (_hasAddedRoot) return _renderer.RootVisual;

            if (base.Child != null) return base.Child;
        }

        throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new InkPresenterAutomationPeer(this);
    }


    internal bool ContainsAttachedVisual(Visual visual)
    {
        VerifyAccess();
        return _renderer.ContainsAttachedIncrementalRenderingVisual(visual);
    }


    internal bool AttachedVisualIsPositionedCorrectly(Visual visual, DrawingAttributes drawingAttributes)
    {
        VerifyAccess();
        return _renderer.AttachedVisualIsPositionedCorrectly(visual, drawingAttributes);
    }


    private void SetStrokesChangedHandlers(StrokeCollection newStrokes, StrokeCollection oldStrokes)
    {
        Debug.Assert(newStrokes != null, "Cannot set a null to InkPresenter");

        // Remove the event handlers from the old stroke collection

        // Stop listening on events from the stroke collection.
        oldStrokes?.StrokesChanged -= OnStrokesChanged;

        // Start listening on events from the stroke collection.
        newStrokes.StrokesChanged += OnStrokesChanged;

        // Replace the renderer stroke collection.
        _renderer.Strokes = newStrokes;

        SetStrokeChangedHandlers(newStrokes, oldStrokes);
    }

    private void OnStrokesChanged(object sender, StrokeCollectionChangedEventArgs eventArgs)
    {
        Debug.Assert(sender == Strokes);

        SetStrokeChangedHandlers(eventArgs.Added, eventArgs.Removed);
        OnStrokeChanged(this, EventArgs.Empty);
    }

    private void SetStrokeChangedHandlers(StrokeCollection addedStrokes, StrokeCollection removedStrokes)
    {
        Debug.Assert(addedStrokes != null, "The added StrokeCollection cannot be null.");
        int count, i;

        if (removedStrokes != null)
        {
            // Deal with removed strokes first
            count = removedStrokes.Count;
            for (i = 0; i < count; i++) StopListeningOnStrokeEvents(removedStrokes[i]);
        }

        // Add new strokes
        count = addedStrokes.Count;
        for (i = 0; i < count; i++) StartListeningOnStrokeEvents(addedStrokes[i]);
    }

    private void OnStrokeChanged(object sender, EventArgs e)
    {
        OnStrokeChanged();
    }

    private void OnStrokeChanged()
    {
        // Recalculate the bound of the StrokeCollection
        _cachedBounds = null;
        // Invalidate the current measure when any change happens on the stroke or strokes.
        InvalidateMeasure();
    }

    private void StartListeningOnStrokeEvents(Stroke stroke)
    {
        Debug.Assert(stroke != null);
        stroke.Invalidated += OnStrokeChanged;
    }

    private void StopListeningOnStrokeEvents(Stroke stroke)
    {
        Debug.Assert(stroke != null);
        stroke.Invalidated -= OnStrokeChanged;
    }

    private void EnsureRootVisual()
    {
        if (!_hasAddedRoot)
        {
            // Ideally we should set _hasAddedRoot to true before calling AddVisualChild.
            // So that VisualDiagnostics.OnVisualChildChanged can get correct child index.
            // However it is not clear what can regress. For now we'll temporary set
            // _parentIndex property. We'll use _parentIndex.
            // Note that there is a comment in Visual.cs stating that _parentIndex should
            // be set to -1 in DEBUG builds when child is removed. We are not going to 
            // honor it. There is no _parentIndex == -1 validation is performed anywhere.
            _renderer.RootVisual._parentIndex = 0;

            AddVisualChild(_renderer.RootVisual);
            _hasAddedRoot = true;
        }
    }


    private class InkPresenterHighContrastCallback : HighContrastCallback
    {
        private readonly InkPresenter _thisInkPresenter;


        internal InkPresenterHighContrastCallback(InkPresenter inkPresenter)
        {
            _thisInkPresenter = inkPresenter;
        }

        private InkPresenterHighContrastCallback()
        {
        }


        internal override Dispatcher Dispatcher => _thisInkPresenter.Dispatcher;


        internal override void TurnHighContrastOn(Color highContrastColor)
        {
            _thisInkPresenter._renderer.TurnHighContrastOn(highContrastColor);
            _thisInkPresenter.OnStrokeChanged();
        }

        internal override void TurnHighContrastOff()
        {
            _thisInkPresenter._renderer.TurnHighContrastOff();
            _thisInkPresenter.OnStrokeChanged();
        }
    }
}