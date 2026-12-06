// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Defined our Delegates, EventHandlers and EventArgs
//

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Ink;

namespace System.Windows.Controls;

public delegate void InkCanvasStrokeCollectedEventHandler(object sender, InkCanvasStrokeCollectedEventArgs e);

public class InkCanvasStrokeCollectedEventArgs : RoutedEventArgs
{
    public InkCanvasStrokeCollectedEventArgs(Stroke stroke) : base(InkCanvas.StrokeCollectedEvent)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        Stroke = stroke;
    }

    public Stroke Stroke { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (InkCanvasStrokeCollectedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

public delegate void InkCanvasStrokesReplacedEventHandler(object sender, InkCanvasStrokesReplacedEventArgs e);

public class InkCanvasStrokesReplacedEventArgs : EventArgs
{
    internal InkCanvasStrokesReplacedEventArgs(StrokeCollection newStrokes, StrokeCollection previousStrokes)
    {
        ArgumentNullException.ThrowIfNull(newStrokes);
        ArgumentNullException.ThrowIfNull(previousStrokes);
        NewStrokes = newStrokes;
        PreviousStrokes = previousStrokes;
    }

    public StrokeCollection NewStrokes { get; }

    public StrokeCollection PreviousStrokes { get; }
}

public delegate void InkCanvasSelectionChangingEventHandler(object sender, InkCanvasSelectionChangingEventArgs e);

public class InkCanvasSelectionChangingEventArgs : CancelEventArgs
{
    private List<UIElement> _elements;
    private StrokeCollection _strokes;

    internal InkCanvasSelectionChangingEventArgs(StrokeCollection selectedStrokes,
        IEnumerable<UIElement> selectedElements)
    {
        ArgumentNullException.ThrowIfNull(selectedStrokes);
        ArgumentNullException.ThrowIfNull(selectedElements);
        _strokes = selectedStrokes;
        List<UIElement> elements =
            new(selectedElements);
        _elements = elements;

        StrokesChanged = false;
        ElementsChanged = false;
    }

    internal bool StrokesChanged { get; private set; }

    internal bool ElementsChanged { get; private set; }

    public void SetSelectedElements(IEnumerable<UIElement> selectedElements)
    {
        ArgumentNullException.ThrowIfNull(selectedElements);

        List<UIElement> elements =
            new(selectedElements);
        _elements = elements;
        ElementsChanged = true;
    }

    public ReadOnlyCollection<UIElement> GetSelectedElements()
    {
        return new ReadOnlyCollection<UIElement>(_elements);
    }

    public void SetSelectedStrokes(StrokeCollection selectedStrokes)
    {
        ArgumentNullException.ThrowIfNull(selectedStrokes);

        _strokes = selectedStrokes;
        StrokesChanged = true;
    }

    public StrokeCollection GetSelectedStrokes()
    {
        //
        // make a copy of out internal collection.
        //
        StrokeCollection sc = new();
        sc.Add(_strokes);
        return sc;
    }
}

public delegate void InkCanvasSelectionEditingEventHandler(object sender, InkCanvasSelectionEditingEventArgs e);

public class InkCanvasSelectionEditingEventArgs : CancelEventArgs
{
    internal InkCanvasSelectionEditingEventArgs(Rect oldRectangle, Rect newRectangle)
    {
        OldRectangle = oldRectangle;
        NewRectangle = newRectangle;
    }

    public Rect OldRectangle { get; }

    public Rect NewRectangle { get; set; }
}

public delegate void InkCanvasStrokeErasingEventHandler(object sender, InkCanvasStrokeErasingEventArgs e);

public class InkCanvasStrokeErasingEventArgs : CancelEventArgs
{
    internal InkCanvasStrokeErasingEventArgs(Stroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        Stroke = stroke;
    }

    public Stroke Stroke { get; }
}

public delegate void InkCanvasGestureEventHandler(object sender, InkCanvasGestureEventArgs e);

public class InkCanvasGestureEventArgs : RoutedEventArgs
{
    private readonly List<GestureRecognitionResult> _gestureRecognitionResults;

    public InkCanvasGestureEventArgs(StrokeCollection strokes,
        IEnumerable<GestureRecognitionResult> gestureRecognitionResults)
        : base(InkCanvas.GestureEvent)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count < 1) throw new ArgumentException(SR.InvalidEmptyStrokeCollection, nameof(strokes));
        ArgumentNullException.ThrowIfNull(gestureRecognitionResults);
        List<GestureRecognitionResult> results =
            new(gestureRecognitionResults);
        if (results.Count == 0) throw new ArgumentException(SR.InvalidEmptyArray, nameof(gestureRecognitionResults));
        Strokes = strokes;
        _gestureRecognitionResults = results;
    }

    public StrokeCollection Strokes { get; }

    public bool Cancel { get; set; }

    public ReadOnlyCollection<GestureRecognitionResult> GetGestureRecognitionResults()
    {
        return new ReadOnlyCollection<GestureRecognitionResult>(_gestureRecognitionResults);
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (InkCanvasGestureEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}