// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Implements a Highlight component that has markers at the end
//              It also listens to TextSelection.Changed and GotFocus/LostFocus
//              events of the TextContainerParent and activates/deactivates
//
//              See spec at StickyNoteControlSpec.mht
//

using System.Collections;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml;
using MS.Internal.Annotations.Anchoring;
using MS.Utility;

namespace MS.Internal.Annotations.Component;

internal sealed class MarkedHighlightComponent : Canvas, IAnnotationComponent
{
    //defines the meaning of the bits in the _state member
    private const byte FocusFlag = 0x1;
    private const byte FocusFlagComplement = 0x7E;
    private const byte SelectedFlag = 0x2;
    private const byte SelectedFlagComplement = 0x7D;

    //those properies are exposed to allow external components like StickyNote to synchronize their color
    // with MarkedHighlight colors
    public static DependencyProperty MarkerBrushProperty =
        DependencyProperty.Register("MarkerBrushProperty", typeof(Brush), typeof(MarkedHighlightComponent));

    //A DP for StrokeThickness to bind marker thickness to.
    public static DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register("StrokeThicknessProperty", typeof(double), typeof(MarkedHighlightComponent));


    //Colors of the MarkedHighlightComponent anchor
    internal static Color DefaultAnchorBackground = (Color)ColorConverter.ConvertFromString("#3380FF80");
    internal static Color DefaultMarkerColor = (Color)ColorConverter.ConvertFromString("#FF008000");
    internal static Color DefaultActiveAnchorBackground = (Color)ColorConverter.ConvertFromString("#3300FF00");
    internal static Color DefaultActiveMarkerColor = (Color)ColorConverter.ConvertFromString("#FF008000");
    internal static double MarkerStrokeThickness = 1;
    internal static double ActiveMarkerStrokeThickness = 2;
    internal static double MarkerVerticalSpace = 2;

    //We need to process all the anchors registered for the same selection
    // together, so we can ensure that we first deactivate every thing that needs to be
    // deactivated and then activate the segments to be activated. Otherwise it is possible
    // to live some of the overlaping segments drown as inactive even if they are active. This is used as
    // well for hadling MoseMove event in order to set IsMouseOverAnchor property
    // key is a TextSelection (which is unique per document, the value is of type ComponentRegister which contains an array of
    // MarkedHighlightComponent objects registered with this TextSelection along with the EventHandlers for the
    // TextSelection.Changed and document.MouseMove events
    private static readonly Hashtable _documentHandlers = new();
    private readonly DependencyObject _DPHost; //The DO that hosts IsActive and IsMouseOverAnchor DPs

    private IAttachedAnnotation _attachedAnnotation;
    private double _bodyHeight; // the height of the middle part of the anchor
    private double _bottomTailHeight; // the height of the bottom part of the bracket
    private HighlightComponent _highlightAnchor; // the HighlightComponent which visualizes the anchor
    private bool _isDirty = true; //shows if the annotation is in sync with the content of the AnnotatedElement
    private Path _leftMarker; //The path element to visualize left bracket
    private Path _rightMarker; //The path element to visualize right bracket


    //event sources
    private ITextRange _selection; // we need to listen to selection.Changed event


    private byte _state; //active or inactive
    private double _topTailHeight; // the height of the top part of the bracket
    private UIElement _uiParent; // the TextContainer parent. We need to handle GotFocus/LostFocus events

    public MarkedHighlightComponent(XmlQualifiedName type, DependencyObject host)
    {
        ArgumentNullException.ThrowIfNull(type);

        _DPHost = host ?? this;
        ClipToBounds = false;

        //create anchor highlight. The second parameter controls
        // if we want to render the entire anchor or only the Text content
        // This applies specificaly to tables, figures and floaters.
        // Currently implementation of GetTightBoundingGeometryForTextPointers does not
        // allow us to render the entire cell so we pass true (means content only).
        HighlightAnchor = new HighlightComponent(1, true, type);
        Children.Add(HighlightAnchor);

        //we will add the markers when the attached annotation is added
        //when we know the attachment level
        _leftMarker = null;
        _rightMarker = null;

        _state = 0;
        SetState();
    }


    public bool Focused
    {
        set
        {
            var oldState = _state;

            if (value)
                _state |= FocusFlag;
            else
                _state &= FocusFlagComplement;

            if (_state == 0 != (oldState == 0)) SetState();
        }
    }

    public Brush MarkerBrush
    {
        set => SetValue(MarkerBrushProperty, value);
    }

    public double StrokeThickness
    {
        set => SetValue(StrokeThicknessProperty, value);
    }


    internal HighlightComponent HighlightAnchor
    {
        get => _highlightAnchor;

        set
        {
            _highlightAnchor = value;
            if (_highlightAnchor != null)
            {
                //set the default colors
                _highlightAnchor.DefaultBackground = DefaultAnchorBackground;
                _highlightAnchor.DefaultActiveBackground = DefaultActiveAnchorBackground;
            }
        }
    }


    public IList AttachedAnnotations
    {
        get
        {
            ArrayList list = new();
            if (_attachedAnnotation != null) list.Add(_attachedAnnotation);
            return list;
        }
    }

    public PresentationContext PresentationContext { get; set; }

    public int ZOrder
    {
        get => -1;

        set { }
    }

    public UIElement AnnotatedElement => _attachedAnnotation != null ? _attachedAnnotation.Parent as UIElement : null;

    public bool IsDirty
    {
        get => _isDirty;

        set
        {
            _isDirty = value;
            if (value)
                UpdateGeometry();
        }
    }


    public GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        //we need to recalculate RenderingTransformations of the markers
        //according to their current positions in the TextView
        //after the content reflow
        if (_attachedAnnotation == null)
            throw new InvalidOperationException(SR.InvalidAttachedAnnotation);

        HighlightAnchor.GetDesiredTransform(transform);

        return transform;
    }

    public void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        if (_attachedAnnotation != null) throw new ArgumentException(SR.MoreThanOneAttachedAnnotation);

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AddAttachedMHBegin);

        //save the attached annotation
        _attachedAnnotation = attachedAnnotation;

        //create anchor markers
        if ((attachedAnnotation.AttachmentLevel & AttachmentLevel.StartPortion) != 0)
            _leftMarker = CreateMarker(GetMarkerGeometry());
        if ((attachedAnnotation.AttachmentLevel & AttachmentLevel.EndPortion) != 0)
            _rightMarker = CreateMarker(GetMarkerGeometry());

        //create highlight, markers and register for TextSelection.Changed and other events
        RegisterAnchor();

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AddAttachedMHEnd);
    }

    public void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);

        if (attachedAnnotation != _attachedAnnotation)
            throw new ArgumentException(SR.InvalidAttachedAnnotation, nameof(attachedAnnotation));

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.RemoveAttachedMHBegin);

        //unregister markers from the adorner layer aND LISTENERS
        CleanUpAnchor();

        _attachedAnnotation = null;

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.RemoveAttachedMHEnd);
    }

    public void ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object previousAttachedAnchor,
        AttachmentLevel previousAttachmentLevel)
    {
        throw new NotSupportedException(SR.NotSupported);
    }


    internal void SetTabIndex(int index)
    {
        if (_DPHost != null)
            KeyboardNavigation.SetTabIndex(_DPHost, index);
    }


    private void SetMarkerTransform(Path marker, ITextPointer anchor, ITextPointer baseAnchor, int xScaleFactor)
    {
        //check if this marker is visible at all
        if (marker == null)
            return;

        Debug.Assert(anchor != null, "undefined anchor");
        Debug.Assert(marker.Data != null || marker.Data == Geometry.Empty, "undefined geometry");

        //marker.Data must be a GeometryGroup with 3 children
        var geometry = marker.Data as GeometryGroup;
        Debug.Assert(geometry != null, "unexpected geometry type");
        Debug.Assert(geometry.Children.Count == 3, "unexpected geometry children count");


        var markerRect = TextSelectionHelper.GetAnchorRectangle(anchor);

        if (markerRect == Rect.Empty)
            return;

        //transform of the body of the bracket
        var desiredBodyHeight = markerRect.Height - MarkerVerticalSpace - _bottomTailHeight - _topTailHeight;
        var scale = 0.0;
        double yScaleFactor = 0;
        if (desiredBodyHeight > 0)
        {
            scale = desiredBodyHeight / _bodyHeight;
            yScaleFactor = 1;
        }

        ScaleTransform bodyScale = new(1, scale);
        TranslateTransform bodyOffset = new(markerRect.X, markerRect.Y + _topTailHeight + MarkerVerticalSpace);
        TransformGroup bodyTransform = new();
        bodyTransform.Children.Add(bodyScale);
        bodyTransform.Children.Add(bodyOffset);

        //scale of the tails of the bracket
        ScaleTransform tailScale = new(xScaleFactor, yScaleFactor);

        //bottom tail offset
        TranslateTransform bottomOffset = new(markerRect.X, markerRect.Bottom - _bottomTailHeight);
        //top tail offset
        TranslateTransform topOffset = new(markerRect.X, markerRect.Top + MarkerVerticalSpace);

        //bottom tail transform
        TransformGroup bottomTailTransform = new();
        bottomTailTransform.Children.Add(tailScale);
        bottomTailTransform.Children.Add(bottomOffset);

        //top tail transform
        TransformGroup topTailTransform = new();
        topTailTransform.Children.Add(tailScale);
        topTailTransform.Children.Add(topOffset);

        geometry.Children[0]?.Transform = topTailTransform;

        geometry.Children[1]?.Transform = bodyTransform;
        geometry.Children[2]?.Transform = bottomTailTransform;

        //add transform to base anchor if needed
        if (baseAnchor != null)
        {
            var startView = TextSelectionHelper.GetDocumentPageTextView(baseAnchor);
            var endView = TextSelectionHelper.GetDocumentPageTextView(anchor);
            if (startView != endView && startView.RenderScope != null && endView.RenderScope != null)
                geometry.Transform = (Transform)endView.RenderScope.TransformToVisual(startView.RenderScope);
        }
    }

    private void SetSelected(bool selected)
    {
        Debug.Assert(_uiParent != null, "No selection container");
        var oldState = _state;

        if (selected && _uiParent.IsFocused)
            _state |= SelectedFlag;
        else
            _state &= SelectedFlagComplement;

        if (_state == 0 != (oldState == 0)) SetState();
    }

    private void RemoveHighlightMarkers()
    {
        if (_leftMarker != null)
            Children.Remove(_leftMarker);
        if (_rightMarker != null)
            Children.Remove(_rightMarker);
        _leftMarker = null;
        _rightMarker = null;
    }

    private void RegisterAnchor()
    {
        //register for caret events
        if (_attachedAnnotation.AttachedAnchor is not TextAnchor anchor)
            throw new ArgumentException(SR.InvalidAttachedAnchor);

        var textContainer = anchor.Start.TextContainer;
        Debug.Assert(textContainer != null, "TextAnchor does not belong to a TextContainer");

        HighlightAnchor.AddAttachedAnnotation(_attachedAnnotation);

        //this will set  correct transformations on the markers
        UpdateGeometry();

        //host in the appropriate adorner layer
        var layer = AdornerLayer.GetAdornerLayer(AnnotatedElement); // note, GetAdornerLayer requires UIElement
        if (layer == null)
            throw new InvalidOperationException(SR.Format(SR.NoPresentationContextForGivenElement, AnnotatedElement));

        AdornerPresentationContext.HostComponent(layer, this, AnnotatedElement, false);

        //register for selection changed
        _selection = textContainer.TextSelection;
        if (_selection != null)
        {
            //find the container's parent as well so we can listen to mouseMove events
            _uiParent = PathNode.GetParent(textContainer.Parent) as UIElement;

            RegisterComponent();

            //register for container's parent GotFocus/LostFocus
            if (_uiParent != null)
            {
                _uiParent.GotKeyboardFocus += OnContainerGotFocus;
                _uiParent.LostKeyboardFocus += OnContainerLostFocus;
                //check if it is currently selected
                if (HighlightAnchor.IsSelected(_selection))
                    SetSelected(true);
            }
        }
    }

    private void CleanUpAnchor()
    {
        //unregister for selection changed
        if (_selection != null)
        {
            UnregisterComponent();

            //unregister for container focus events
            if (_uiParent != null)
            {
                _uiParent.GotKeyboardFocus -= OnContainerGotFocus;
                _uiParent.LostKeyboardFocus -= OnContainerLostFocus;
            }
        }

        //remove from host
        PresentationContext.RemoveFromHost(this, false);

        //clear highlight if any
        if (HighlightAnchor != null)
        {
            HighlightAnchor.RemoveAttachedAnnotation(_attachedAnnotation);
            Children.Remove(HighlightAnchor);
            HighlightAnchor = null;
            //remove the Markers as well
            RemoveHighlightMarkers();
        }

        _attachedAnnotation = null;
    }

    private void SetState()
    {
        if (_state == 0)
        {
            _highlightAnchor?.Activate(false);
            MarkerBrush = new SolidColorBrush(DefaultMarkerColor);
            StrokeThickness = MarkerStrokeThickness;
            _DPHost.SetValue(StickyNoteControl.IsActiveProperty, false);
        }
        else
        {
            _highlightAnchor?.Activate(true);
            MarkerBrush = new SolidColorBrush(DefaultActiveMarkerColor);
            StrokeThickness = ActiveMarkerStrokeThickness;
            _DPHost.SetValue(StickyNoteControl.IsActiveProperty, true);
        }
    }

    private Path CreateMarker(Geometry geometry)
    {
        Path marker = new()
        {
            Data = geometry
        };

        //set activation binding
        Binding markerStroke = new("MarkerBrushProperty")
        {
            Source = this
        };
        marker.SetBinding(Path.StrokeProperty, markerStroke);
        Binding markerStrokeThickness = new("StrokeThicknessProperty")
        {
            Source = this
        };
        marker.SetBinding(Path.StrokeThicknessProperty, markerStrokeThickness);
        marker.StrokeEndLineCap = PenLineCap.Round;
        marker.StrokeStartLineCap = PenLineCap.Round;
        Children.Add(marker);

        return marker;
    }

    private void RegisterComponent()
    {
        var componentsRegister = (ComponentsRegister)_documentHandlers[_selection];
        if (componentsRegister == null)
        {
            //create a new selection entry
            componentsRegister = new ComponentsRegister(OnSelectionChanged, OnMouseMove);
            _documentHandlers.Add(_selection, componentsRegister);
            _selection.Changed += componentsRegister.SelectionHandler;

            //register with the container's mousemove event
            _uiParent?.MouseMove += componentsRegister.MouseMoveHandler;
        }

        componentsRegister.Add(this);
    }

    private void UnregisterComponent()
    {
        var componentsRegister = (ComponentsRegister)_documentHandlers[_selection];
        Debug.Assert(componentsRegister != null, "The selection is not registered");
        componentsRegister.Remove(this);
        if (componentsRegister.Components.Count == 0)
        {
            _documentHandlers.Remove(_selection);
            _selection.Changed -= componentsRegister.SelectionHandler;
            _uiParent?.MouseMove -= componentsRegister.MouseMoveHandler;
        }
    }

    private void UpdateGeometry()
    {
        if (HighlightAnchor is null or not IHighlightRange) throw new Exception(SR.UndefinedHighlightAnchor);

        var anchor = ((IHighlightRange)HighlightAnchor).Range;
        Debug.Assert(anchor != null, "wrong attachedAnchor");

        var start = anchor.Start.CreatePointer(LogicalDirection.Forward);
        var end = anchor.End.CreatePointer(LogicalDirection.Backward);

        var startFlowDirection = GetTextFlowDirection(start);
        var endFlowDirection = GetTextFlowDirection(end);

        SetMarkerTransform(_leftMarker, start, null, startFlowDirection == FlowDirection.LeftToRight ? 1 : -1);
        SetMarkerTransform(_rightMarker, end, start, endFlowDirection == FlowDirection.LeftToRight ? -1 : 1);

        // Highlight anchor might have changed too - mark it Dirty.
        HighlightAnchor.IsDirty = true;

        IsDirty = false;
    }

    private Geometry GetMarkerGeometry()
    {
        // Load the GeometryGroup from a resource - not working yet
        //The GeometryGroup must contain 3 geometries one for top part which is not transformed
        // one fo r the middle part which will strech with the font size and one for the bottom part which is not
        //transforemd either. Each geometry must have non-zero height.
        /*IResourceLoader loader = new ResourceLoader() as IResourceLoader;
        System.Windows.Shapes.Path path = loader.LoadResource(SNBConstants.c_MarkerPathResource) as System.Windows.Shapes.Path;
         */

        GeometryGroup markerGeometry = new();
        markerGeometry.Children.Add(new LineGeometry(new Point(0, 1), new Point(1, 0)));
        markerGeometry.Children.Add(new LineGeometry(new Point(0, 0), new Point(0, 50)));
        markerGeometry.Children.Add(new LineGeometry(new Point(0, 0), new Point(1, 1)));
        //set pixel height of geometry
        _bodyHeight = markerGeometry.Children[1].Bounds.Height;
        _topTailHeight = markerGeometry.Children[0].Bounds.Height;
        _bottomTailHeight = markerGeometry.Children[2].Bounds.Height;

        return markerGeometry;
    }

    private void CheckPosition(ITextPointer position)
    {
        IHighlightRange range = _highlightAnchor;
        var newState = range.Range.Contains(position);
        var currentState = (bool)_DPHost.GetValue(StickyNoteControl.IsMouseOverAnchorProperty);

        if (newState != currentState) _DPHost.SetValue(StickyNoteControl.IsMouseOverAnchorPropertyKey, newState);
    }

    private void OnContainerGotFocus(object sender, KeyboardFocusChangedEventArgs args)
    {
        //check if we need to activate the SN again
        if (HighlightAnchor != null && HighlightAnchor.IsSelected(_selection))
            SetSelected(true);
    }

    private void OnContainerLostFocus(object sender, KeyboardFocusChangedEventArgs args)
    {
        //deactivate SN
        SetSelected(false);
    }


    private static FlowDirection GetTextFlowDirection(ITextPointer pointer)
    {
        Invariant.Assert(pointer != null, "Null pointer passed.");
        Invariant.Assert(pointer.IsAtInsertionPosition, "Pointer is not an insertion position");

        var sign = 0;
        FlowDirection flowDirection;

        var direction = pointer.LogicalDirection;

        var currentContext = pointer.GetPointerContext(direction);
        if ((currentContext == TextPointerContext.ElementEnd || currentContext == TextPointerContext.ElementStart) &&
            !TextSchema.IsFormattingType(pointer.ParentType))
        {
            // If the current pointer (with its current direction) is at the start or end of a paragraph,
            // the next insertion position will be in a separate paragraph.  We can't determine direction
            // based on the pointer rects in that case so we use the direction of the Paragraph.
            flowDirection = (FlowDirection)pointer.GetValue(FlowDirectionProperty);
        }
        else
        {
            // We get the rects before and after the character following the current
            // pointer and determine that character's flow direction based on the x-values
            // of the rects.  Because we use direction when requesting a rect, we should
            // always get rects that are on the same line (except for the case above)

            // Forward gravity for leading edge
            var current = TextSelectionHelper.GetAnchorRectangle(pointer);

            // Get insertion position after the current pointer
            var nextPointer = pointer.GetNextInsertionPosition(direction);

            // There may be no more insertion positions in this document
            if (nextPointer != null)
            {
                // Backward gravity for trailing edge
                nextPointer = nextPointer.CreatePointer(direction == LogicalDirection.Backward
                    ? LogicalDirection.Forward
                    : LogicalDirection.Backward);

                // Special case - for pointers at the end of a paragraph
                // Actually the pointer is the last insertion position in the paragraph and the next insertion position is the first
                // in the next paragraph.  We handle this by detecting that the two pointers only have markup between them.  If the
                // markup was only formatting, there would also be content (because insertion position would move past a character).
                if (direction == LogicalDirection.Forward)
                {
                    if (currentContext == TextPointerContext.ElementEnd &&
                        nextPointer.GetPointerContext(nextPointer.LogicalDirection) == TextPointerContext.ElementStart)
                        return (FlowDirection)pointer.GetValue(FlowDirectionProperty);
                }
                else
                {
                    if (currentContext == TextPointerContext.ElementStart &&
                        nextPointer.GetPointerContext(nextPointer.LogicalDirection) == TextPointerContext.ElementEnd)
                        return (FlowDirection)pointer.GetValue(FlowDirectionProperty);
                }


                var next = TextSelectionHelper.GetAnchorRectangle(nextPointer);

                // Calculate the difference in x-coordinate between the two rects
                if (next != Rect.Empty && current != Rect.Empty)
                {
                    sign = Math.Sign(next.Left - current.Left);

                    // If we are looking at the character before the current pointer,
                    // we swap the difference since "next" was actually before "current"
                    if (direction == LogicalDirection.Backward) sign = -sign;
                }
            }

            // If the rects were at the same x-coordinate or we couldn't get rects
            // at all, we simply use the FlowDirection at that pointer.
            if (sign == 0)
                flowDirection = (FlowDirection)pointer.GetValue(FlowDirectionProperty);
            else
                // Positive is left to right, negative is right to left
                flowDirection = sign > 0 ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
        }

        return flowDirection;
    }

    private static void OnSelectionChanged(object sender, EventArgs args)
    {
        var selection = sender as ITextRange;
        Debug.Assert(selection != null, "Unexpected sender of Changed event");

        //get all the anchors
        var componentsRegister = (ComponentsRegister)_documentHandlers[selection];
        //Debug.Assert(stateHandler != null, "The selection is not registered");
        if (componentsRegister == null) return;
        var components = componentsRegister.Components;
        Debug.Assert(components != null, "No SN registered for this selection");

        //get the state and deactivate. We do not want to activate now -
        //the activation should happen after all deactivation is done in order to
        //make sure that overlaping parts of active and unactive anchor remain active.
        var active = new bool[components.Count];
        for (var i = 0; i < components.Count; i++)
        {
            Debug.Assert(components[i].HighlightAnchor != null, "Missing highlight anchor component");
            active[i] = components[i].HighlightAnchor.IsSelected(selection);
            if (!active[i])
                components[i].SetSelected(false);
        }

        //now activate
        for (var i = 0; i < components.Count; i++)
            if (active[i])
                components[i].SetSelected(true);
    }

    private static void OnMouseMove(object sender, MouseEventArgs args)
    {
        Debug.Assert(sender != null, "undefined sender");

        //the sender must provide ITextView service in order to have this feature working
        if (sender is not IServiceProvider service)
            return;

        var textView = (ITextView)service.GetService(typeof(ITextView));
        if (textView == null || !textView.IsValid)
            return;

        //get mouse point
        var currentPosition = Mouse.PrimaryDevice.GetPosition(textView.RenderScope);
        //now convert it to a text position
        var pos = textView.GetTextPositionFromPoint(currentPosition, false);

        if (pos != null)
            CheckAllHighlightRanges(pos);
    }

    private static void CheckAllHighlightRanges(ITextPointer pos)
    {
        Debug.Assert(pos != null, "null text pointer");

        var container = pos.TextContainer;
        if (container.TextSelection is not ITextRange selection)
            return;

        //now get the components registered with this selection
        var registry = (ComponentsRegister)_documentHandlers[selection];

        if (registry == null)
            return;

        var components = registry.Components;
        Debug.Assert(components != null && components.Count > 0, "invalid component registry");

        for (var i = 0; i < components.Count; i++) components[i].CheckPosition(pos);
    }


    private class ComponentsRegister
    {
        public ComponentsRegister(EventHandler selectionHandler, MouseEventHandler mouseMoveHandler)
        {
            Debug.Assert(selectionHandler != null, "SelectionHandler handler can not be null");
            Debug.Assert(mouseMoveHandler != null, "MouseMoveHandler handler can not be null");
            Components = new List<MarkedHighlightComponent>();
            SelectionHandler = selectionHandler;
            MouseMoveHandler = mouseMoveHandler;
        }

        public List<MarkedHighlightComponent> Components { get; }

        public EventHandler SelectionHandler { get; }

        public MouseEventHandler MouseMoveHandler { get; }

        public void Add(MarkedHighlightComponent component)
        {
            Debug.Assert(component != null, "component is null");
            Debug.Assert(Components != null, "_components are null");

            //if this is the first component set KeyboardNavigation mode of the host
            if (Components.Count == 0)
            {
                var host = component.PresentationContext.Host;
                if (host != null)
                {
                    KeyboardNavigation.SetTabNavigation(host, KeyboardNavigationMode.Local);
                    KeyboardNavigation.SetControlTabNavigation(host, KeyboardNavigationMode.Local);
                }
            }

            var i = 0;
            for (; i < Components.Count; i++)
                if (Compare(Components[i], component) > 0)
                    break;

            Components.Insert(i, component);

            //update TabStopIndexes
            for (; i < Components.Count; i++)
                Components[i].SetTabIndex(i);
        }

        public void Remove(MarkedHighlightComponent component)
        {
            Debug.Assert(component != null, "component is null");
            Debug.Assert(Components != null, "_components are null");

            var ind = 0;
            for (; ind < Components.Count; ind++)
                if (Components[ind] == component)
                    break;

            if (ind < Components.Count)
            {
                Components.RemoveAt(ind);

                //update TabIndexes
                for (; ind < Components.Count; ind++)
                    Components[ind].SetTabIndex(ind);
            }
        }

        private int Compare(IAnnotationComponent first, IAnnotationComponent second)
        {
            Debug.Assert(first != null, "first component is null");
            Debug.Assert(first.AttachedAnnotations != null && first.AttachedAnnotations.Count > 0,
                "first AttachedAnchor is null");
            Debug.Assert(second != null, "second component is null");
            Debug.Assert(second.AttachedAnnotations != null && second.AttachedAnnotations.Count > 0,
                "second AttachedAnchor is null");

            var firstAnchor = ((IAttachedAnnotation)first.AttachedAnnotations[0]).FullyAttachedAnchor as TextAnchor;
            var secondAnchor = ((IAttachedAnnotation)second.AttachedAnnotations[0]).FullyAttachedAnchor as TextAnchor;

            Debug.Assert(firstAnchor != null, " first TextAnchor is null");
            Debug.Assert(secondAnchor != null, " second TextAnchor is null");

            var res = firstAnchor.Start.CompareTo(secondAnchor.Start);
            if (res == 0)
                res = firstAnchor.End.CompareTo(secondAnchor.End);

            return res;
        }
    }
}