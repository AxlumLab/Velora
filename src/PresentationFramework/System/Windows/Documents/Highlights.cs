// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Text highlights associated with a TextContainer.
//

using System.Collections;
using System.Collections.ObjectModel;
using MS.Internal;

namespace System.Windows.Documents;

internal class Highlights
{
    // Associated TextContainer.

    // List of contained HighlightLayers.
    private ArrayList _layers;


    // Constructor.
    internal Highlights(ITextContainer textContainer)
    {
        TextContainer = textContainer;
    }


    protected ITextContainer TextContainer { get; }


    // Count of contained HighlightLayers.
    private int LayerCount => _layers == null ? 0 : _layers.Count;


    internal virtual object GetHighlightValue(StaticTextPointer textPosition, LogicalDirection direction,
        Type highlightLayerOwnerType)
    {
        int layerIndex;
        object value;
        HighlightLayer layer;

        value = DependencyProperty.UnsetValue;

        // Take the value on the closest layer.  "Closest" == added first.
        for (layerIndex = 0; layerIndex < LayerCount; layerIndex++)
        {
            layer = GetLayer(layerIndex);

            if (layer.OwnerType == highlightLayerOwnerType)
            {
                value = layer.GetHighlightValue(textPosition, direction);
                if (value != DependencyProperty.UnsetValue)
                    break;
            }
        }

        return value;
    }

    internal virtual bool IsContentHighlighted(StaticTextPointer textPosition, LogicalDirection direction)
    {
        int i;

        for (i = 0; i < LayerCount; i++)
            if (GetLayer(i).IsContentHighlighted(textPosition, direction))
                break;

        return i < LayerCount;
    }

    internal virtual StaticTextPointer GetNextHighlightChangePosition(StaticTextPointer textPosition,
        LogicalDirection direction)
    {
        StaticTextPointer changePosition;
        StaticTextPointer closestChangePosition;
        int i;

        closestChangePosition = StaticTextPointer.Null;

        // Calculate the min of the layers' transitions.
        for (i = 0; i < LayerCount; i++)
        {
            changePosition = GetLayer(i).GetNextChangePosition(textPosition, direction);

            if (!changePosition.IsNull)
            {
                if (closestChangePosition.IsNull)
                    closestChangePosition = changePosition;
                else if (direction == LogicalDirection.Forward)
                    closestChangePosition = StaticTextPointer.Min(closestChangePosition, changePosition);
                else
                    closestChangePosition = StaticTextPointer.Max(closestChangePosition, changePosition);
            }
        }

        return closestChangePosition;
    }

    internal virtual StaticTextPointer GetNextPropertyChangePosition(StaticTextPointer textPosition,
        LogicalDirection direction)
    {
        StaticTextPointer changePosition;
        StaticTextPointer characterRunEndPosition;

        switch (textPosition.GetPointerContext(direction))
        {
            case TextPointerContext.None:
                changePosition = StaticTextPointer.Null;
                break;

            case TextPointerContext.Text:
                changePosition = GetNextHighlightChangePosition(textPosition, direction);
                characterRunEndPosition = textPosition.GetNextContextPosition(LogicalDirection.Forward);

                if (changePosition.IsNull ||
                    characterRunEndPosition.CompareTo(changePosition) < 0)
                    changePosition = characterRunEndPosition;

                break;

            case TextPointerContext.EmbeddedElement:
            case TextPointerContext.ElementStart:
            case TextPointerContext.ElementEnd:
            default:
                changePosition = textPosition.CreatePointer(+1);
                break;
        }

        return changePosition;
    }

    internal void AddLayer(HighlightLayer highlightLayer)
    {
        // Delay alloc the layers store.
        _layers ??= new ArrayList(1);

        Invariant.Assert(!_layers.Contains(highlightLayer));

        _layers.Add(highlightLayer);

        highlightLayer.Changed += OnLayerChanged;

        // Raise initial change event to cover existing content.
        RaiseChangedEventForLayerContent(highlightLayer);
    }

    internal void RemoveLayer(HighlightLayer highlightLayer)
    {
        Invariant.Assert(_layers != null && _layers.Contains(highlightLayer));

        // Raise final change event to cover existing content.
        RaiseChangedEventForLayerContent(highlightLayer);

        highlightLayer.Changed -= OnLayerChanged;

        _layers.Remove(highlightLayer);
    }


    internal HighlightLayer GetLayer(Type highlightLayerType)
    {
        int i;

        for (i = 0; i < LayerCount; i++)
            if (highlightLayerType == GetLayer(i).OwnerType)
                return GetLayer(i);

        return null;
    }


    internal event HighlightChangedEventHandler Changed;


    // Returns a contained HighlightLayer.
    private HighlightLayer GetLayer(int index)
    {
        return (HighlightLayer)_layers[index];
    }

    // Callback for changes on a single layer.
    private void OnLayerChanged(object sender, HighlightChangedEventArgs args)
    {
        // Forward on the event to any listeners.
        if (Changed != null) Changed(this, args);
    }

    // Raises initial or final change event for added/removed layers.
    private void RaiseChangedEventForLayerContent(HighlightLayer highlightLayer)
    {
        List<TextSegment> ranges;
        StaticTextPointer highlightTransitionPosition;
        StaticTextPointer highlightRangeStart;

        if (Changed != null)
        {
            // Build a list of all highlights in this layer -- they're all
            // going to "change" as the layer is added/removed.

            ranges = new List<TextSegment>();

            highlightTransitionPosition = TextContainer.CreateStaticPointerAtOffset(0);

            while (true)
            {
                // Move to the next highlight start.
                if (!highlightLayer.IsContentHighlighted(highlightTransitionPosition, LogicalDirection.Forward))
                {
                    highlightTransitionPosition =
                        highlightLayer.GetNextChangePosition(highlightTransitionPosition, LogicalDirection.Forward);

                    // No more highlights?
                    if (highlightTransitionPosition.IsNull)
                        break;
                }

                highlightRangeStart = highlightTransitionPosition;
                highlightTransitionPosition =
                    highlightLayer.GetNextChangePosition(highlightTransitionPosition, LogicalDirection.Forward);
                Invariant.Assert(!highlightTransitionPosition.IsNull, "Highlight start not followed by highlight end!");

                ranges.Add(new TextSegment(highlightRangeStart.CreateDynamicTextPointer(LogicalDirection.Forward),
                    highlightTransitionPosition.CreateDynamicTextPointer(LogicalDirection.Forward)));
            }

            if (ranges.Count > 0)
                Changed(this,
                    new LayerHighlightChangedEventArgs(new ReadOnlyCollection<TextSegment>(ranges),
                        highlightLayer.OwnerType));
        }
    }


    // EventArgs for the Changed event.
    private sealed class LayerHighlightChangedEventArgs : HighlightChangedEventArgs
    {
        // Type identifying the owner of the changed layer.

        // List of changed ranges.
        private readonly ReadOnlyCollection<TextSegment> _ranges;

        // Constructor.
        internal LayerHighlightChangedEventArgs(ReadOnlyCollection<TextSegment> ranges, Type ownerType)
        {
            _ranges = ranges;
            OwnerType = ownerType;
        }

        // List of changed ranges.
        internal override IList<TextSegment> Ranges => _ranges;

        // Type identifying the owner of the changed layer.
        internal override Type OwnerType { get; }
    }
}