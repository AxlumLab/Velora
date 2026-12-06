// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Media;
using MS.Internal.Ink;

namespace System.Windows.Ink;

internal class Renderer
{
    private readonly ContainerVisual _highlightersRoot;
    private readonly ContainerVisual _incrementalRenderingVisuals;
    private readonly ContainerVisual _regularInkVisuals;


    // The renderer's top level container visuals
    private readonly ContainerVisual _rootVisual;

    // Stroke-to-visual map
    private readonly Dictionary<Stroke, StrokeVisual> _visuals;

    // List of visuals attached via AttachIncrementalRendering
    private List<Visual> _attachedVisuals;

    // When true, will render in high contrast mode
    private bool _highContrast;
    private Color _highContrastColor = Colors.White;

    // Color-to-visual map for highlighter ink container visuals
    private Dictionary<Color, HighlighterContainerVisual> _highlighters;

    // Collection of strokes this Renderer renders
    private StrokeCollection _strokes;


    internal Renderer()
    {
        // Initialize the data members.
        // We intentionally don't use lazy initialization for the core members to avoid
        // hidden bug situations when one thing has been created while another not.
        // If the user is looking for lazy initialization, she should do that on her
        // own and create Renderer only when there's a need for it.

        // Create visuals that'll be the containers for all other visuals
        // created by the Renderer. This visuals are created once and are
        // not supposed to be replaced nor destroyed while the Renderer is alive.
        _rootVisual = new ContainerVisual();
        _highlightersRoot = new ContainerVisual();
        _regularInkVisuals = new ContainerVisual();
        _incrementalRenderingVisuals = new ContainerVisual();

        // Highlighters go to the bottom, then regular ink, and regular
        // ink' incremental rendering in on top.
        var rootChildren = _rootVisual.Children;
        rootChildren.Add(_highlightersRoot);
        rootChildren.Add(_regularInkVisuals);
        rootChildren.Add(_incrementalRenderingVisuals);

        // Set the default value of highcontrast to be false.
        _highContrast = false;

        // Create a stroke-visual dictionary
        _visuals = new Dictionary<Stroke, StrokeVisual>();
    }

    internal Visual RootVisual => _rootVisual;

    internal StrokeCollection Strokes
    {
        get
        {
            // We should never return a null value.
            if (_strokes == null)
            {
                _strokes = new StrokeCollection();

                // Start listening on events from the stroke collection.
                _strokes.StrokesChangedInternal += OnStrokesChanged;
            }

            return _strokes;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value == _strokes) return;

            // Detach the current stroke collection
            if (null != _strokes)
            {
                // Stop listening on events from the stroke collection.
                _strokes.StrokesChangedInternal -= OnStrokesChanged;

                foreach (var visual in _visuals.Values)
                {
                    StopListeningOnStrokeEvents(visual.Stroke);
                    // Detach the visual from the tree
                    DetachVisual(visual);
                }

                _visuals.Clear();
            }

            // Set it.
            _strokes = value;

            // Create visuals
            foreach (var stroke in _strokes)
            {
                // Create a visual per stroke
                StrokeVisual visual = new(stroke, this);

                // Store the stroke-visual pair in the dictionary
                _visuals.Add(stroke, visual);

                StartListeningOnStrokeEvents(visual.Stroke);

                // Attach it to the visual tree
                AttachVisual(visual, true);
            }

            // Start listening on events from the stroke collection.
            _strokes.StrokesChangedInternal += OnStrokesChanged;
        }
    }

    internal void AttachIncrementalRendering(Visual visual, DrawingAttributes drawingAttributes)
    {
        // Check the input parameters
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(drawingAttributes);

        //harden against eaten exceptions
        var exceptionRaised = false;

        // Verify that the visual hasn't been attached already
        if (_attachedVisuals != null)
        {
            foreach (var alreadyAttachedVisual in _attachedVisuals)
                if (visual == alreadyAttachedVisual)
                {
                    exceptionRaised = true;
                    throw new InvalidOperationException(SR.CannotAttachVisualTwice);
                }
        }
        else
        {
            // Create the list to register attached visuals in
            _attachedVisuals = new List<Visual>();
        }


        if (!exceptionRaised)
        {
            // The position of the visual in the tree depends on the drawingAttributes
            // Find the appropriate parent visual to attach this visual to.
            var parent = drawingAttributes.IsHighlighter
                ? GetContainerVisual(drawingAttributes)
                : _incrementalRenderingVisuals;

            // Attach the visual to the tree
            parent.Children.Add(visual);

            // Put the visual into the list of visuals attached via this method
            _attachedVisuals.Add(visual);
        }
    }

    internal void DetachIncrementalRendering(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);

        // Remove the visual in the list of attached via AttachIncrementalRendering
        if (_attachedVisuals == null || !_attachedVisuals.Remove(visual))
            throw new InvalidOperationException(SR.VisualCannotBeDetached);

        // Detach it from the tree
        DetachVisual(visual);
    }

    internal bool ContainsAttachedIncrementalRenderingVisual(Visual visual)
    {
        if (visual == null || _attachedVisuals == null) return false;

        return _attachedVisuals.Contains(visual);
    }

    internal bool AttachedVisualIsPositionedCorrectly(Visual visual, DrawingAttributes drawingAttributes)
    {
        if (visual == null || drawingAttributes == null || _attachedVisuals == null ||
            !_attachedVisuals.Contains(visual)) return false;

        var correctParent
            = drawingAttributes.IsHighlighter ? GetContainerVisual(drawingAttributes) : _incrementalRenderingVisuals;


        if (VisualTreeHelper.GetParent(visual) is not ContainerVisual currentParent ||
            correctParent != currentParent) return false;
        return true;
    }


    internal void TurnHighContrastOn(Color strokeColor)
    {
        if (!_highContrast || strokeColor != _highContrastColor)
        {
            _highContrast = true;
            _highContrastColor = strokeColor;
            UpdateStrokeVisuals();
        }
    }

    internal void TurnHighContrastOff()
    {
        if (_highContrast)
        {
            _highContrast = false;
            UpdateStrokeVisuals();
        }
    }

    internal bool IsHighContrast()
    {
        return _highContrast;
    }

    public Color GetHighContrastColor()
    {
        return _highContrastColor;
    }


    private void OnStrokesChanged(object sender, StrokeCollectionChangedEventArgs eventArgs)
    {
        Debug.Assert(sender == _strokes);

        // Read the args
        var added = eventArgs.Added;
        var removed = eventArgs.Removed;

        // Add new strokes
        foreach (var stroke in added)
        {
            // Verify that it's not a dupe
            if (_visuals.ContainsKey(stroke)) throw new ArgumentException(SR.DuplicateStrokeAdded);

            // Create a visual for the new stroke and add it to the dictionary
            StrokeVisual visual = new(stroke, this);
            _visuals.Add(stroke, visual);

            // Start listening on the stroke events
            StartListeningOnStrokeEvents(visual.Stroke);

            // Attach it to the visual tree
            AttachVisual(visual, false);
        }

        // Deal with removed strokes first
        foreach (var stroke in removed)
            // Verify that the event is in sync with the view
            if (_visuals.TryGetValue(stroke, out var visual))
            {
                // get rid of both the visual and the stroke
                DetachVisual(visual);
                StopListeningOnStrokeEvents(visual.Stroke);
                _visuals.Remove(stroke);
            }
            else
            {
                throw new ArgumentException(SR.UnknownStroke3);
            }
    }

    private void OnStrokeInvalidated(object sender, EventArgs eventArgs)
    {
        Debug.Assert(_strokes.IndexOf(sender as Stroke) != -1);

        // Find the visual associated with the changed stroke.
        var stroke = (Stroke)sender;
        if (!_visuals.TryGetValue(stroke, out var visual)) throw new ArgumentException(SR.UnknownStroke1);

        // The original value of IsHighligher and Color are cached in StrokeVisual.
        // if (IsHighlighter value changed or (IsHighlighter == true and not changed and color changed)
        // detach and re-attach the corresponding visual;
        // otherwise Invalidate the corresponding StrokeVisual
        if (visual.CachedIsHighlighter != stroke.DrawingAttributes.IsHighlighter ||
            (stroke.DrawingAttributes.IsHighlighter &&
             StrokeRenderer.GetHighlighterColor(visual.CachedColor) !=
             StrokeRenderer.GetHighlighterColor(stroke.DrawingAttributes.Color)))
        {
            // The change requires reparenting the visual in the tree.
            DetachVisual(visual);
            AttachVisual(visual, false);

            // Update the cached values
            visual.CachedIsHighlighter = stroke.DrawingAttributes.IsHighlighter;
            visual.CachedColor = stroke.DrawingAttributes.Color;
        }

        // Update the visual.
        visual.Update();
    }


    private void UpdateStrokeVisuals()
    {
        foreach (var strokeVisual in _visuals.Values) strokeVisual.Update();
    }

    private void AttachVisual(StrokeVisual visual, bool buildingStrokeCollection)
    {
        Debug.Assert(_strokes != null);

        if (visual.Stroke.DrawingAttributes.IsHighlighter)
        {
            // Find or create a container visual for highlighter strokes of the color
            var parent = GetContainerVisual(visual.Stroke.DrawingAttributes);
            Debug.Assert(visual is not null);

            //insert StrokeVisuals under any non-StrokeVisuals used for dynamic inking
            var i = 0;
            for (var j = parent.Children.Count - 1; j >= 0; j--)
                if (parent.Children[j] is StrokeVisual)
                {
                    i = j + 1;
                    break;
                }

            parent.Children.Insert(i, visual);
        }
        else
        {
            // For regular ink we have to respect the z-order of the strokes.
            // The implementation below is not optimal in a generic case, but the
            // most simple and should work ok in most common scenarios.

            // Find the nearest non-highlighter stroke with a lower z-order
            // and insert the new visual right next to the visual of that stroke.
            StrokeVisual precedingVisual = null;
            var i = 0;
            if (buildingStrokeCollection)
            {
                var visualStroke = visual.Stroke;
                //we're building up a stroke collection, no need to start at IndexOf,
                i = Math.Min(_visuals.Count, _strokes.Count); //not -1, we're about to decrement
                while (--i >= 0)
                    if (ReferenceEquals(_strokes[i], visualStroke))
                        break;
            }
            else
            {
                i = _strokes.IndexOf(visual.Stroke);
            }

            while (--i >= 0)
            {
                var stroke = _strokes[i];
                if (!stroke.DrawingAttributes.IsHighlighter
                    && _visuals.TryGetValue(stroke, out precedingVisual)
                    && VisualTreeHelper.GetParent(precedingVisual) != null)
                {
                    var children = ((ContainerVisual)VisualTreeHelper.GetParent(precedingVisual)).Children;
                    var index = children.IndexOf(precedingVisual);
                    children.Insert(index + 1, visual);
                    break;
                }
            }

            // If found no non-highlighter strokes with a lower z-order, insert
            // the stroke at the very bottom of the regular ink visual tree.
            if (i < 0)
            {
                var parent = GetContainerVisual(visual.Stroke.DrawingAttributes);
                parent.Children.Insert(0, visual);
            }
        }
    }

    private void DetachVisual(Visual visual)
    {
        var parent = (ContainerVisual)VisualTreeHelper.GetParent(visual);
        if (parent != null)
        {
            var children = parent.Children;
            children.Remove(visual);

            // If the parent is a childless highlighter, detach it too.
            if (parent is HighlighterContainerVisual hcVisual &&
                hcVisual.Children.Count == 0 &&
                _highlighters != null &&
                _highlighters.ContainsValue(hcVisual))
            {
                DetachVisual(hcVisual);
                _highlighters.Remove(hcVisual.Color);
            }
        }
    }

    private void StartListeningOnStrokeEvents(Stroke stroke)
    {
        Debug.Assert(stroke != null);
        stroke.Invalidated += OnStrokeInvalidated;
    }

    private void StopListeningOnStrokeEvents(Stroke stroke)
    {
        Debug.Assert(stroke != null);
        stroke.Invalidated -= OnStrokeInvalidated;
    }

    private ContainerVisual GetContainerVisual(DrawingAttributes drawingAttributes)
    {
        Debug.Assert(drawingAttributes != null);

        if (drawingAttributes.IsHighlighter)
        {
            // For a highlighter stroke, the color.A is neglected.
            var color = StrokeRenderer.GetHighlighterColor(drawingAttributes.Color);
            if (_highlighters == null || !_highlighters.TryGetValue(color, out var hcVisual))
            {
                _highlighters ??= new Dictionary<Color, HighlighterContainerVisual>();

                hcVisual = new HighlighterContainerVisual(color)
                {
                    Opacity = StrokeRenderer.HighlighterOpacity
                };
                _highlightersRoot.Children.Add(hcVisual);

                _highlighters.Add(color, hcVisual);
            }
            else if (VisualTreeHelper.GetParent(hcVisual) == null)
            {
                _highlightersRoot.Children.Add(hcVisual);
            }

            return hcVisual;
        }

        return _regularInkVisuals;
    }

    private class StrokeVisual : DrawingVisual
    {
        private readonly Renderer _renderer;

        internal StrokeVisual(Stroke stroke, Renderer renderer)
        {
            Debug.Assert(renderer != null);

            ArgumentNullException.ThrowIfNull(stroke);

            Stroke = stroke;
            _renderer = renderer;

            // The original value of the color and IsHighlighter are cached so
            // when Stroke.Invalidated is fired, Renderer knows whether re-arranging
            // the visual tree is needed.
            CachedColor = stroke.DrawingAttributes.Color;
            CachedIsHighlighter = stroke.DrawingAttributes.IsHighlighter;

            // Update the visual contents
            Update();
        }

        internal Stroke Stroke { get; }

        internal bool CachedIsHighlighter { get; set; }

        internal Color CachedColor { get; set; }

        internal void Update()
        {
            using var drawingContext = RenderOpen();
            var highContrast = _renderer.IsHighContrast();

            if (highContrast && Stroke.DrawingAttributes.IsHighlighter)
                // we don't render highlighters in high contrast
                return;

            DrawingAttributes da;
            if (highContrast)
            {
                da = Stroke.DrawingAttributes.Clone();
                da.Color = _renderer.GetHighContrastColor();
            }
            else if (Stroke.DrawingAttributes.IsHighlighter)
            {
                // Get the drawing attributes to use for a highlighter stroke. This can be a copied DA with color.A
                // overridden if color.A != 255.
                da = StrokeRenderer.GetHighlighterAttributes(Stroke, Stroke.DrawingAttributes);
            }
            else
            {
                // Otherwise, usethe DA on this stroke
                da = Stroke.DrawingAttributes;
            }

            // Draw selected stroke as hollow
            Stroke.DrawInternal(drawingContext, da, Stroke.IsSelected);
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParams)
        {
            return null;
        }
    }

    private class HighlighterContainerVisual : ContainerVisual
    {
        internal HighlighterContainerVisual(Color color)
        {
            Color = color;
        }

        internal Color Color { get; }
    }
}