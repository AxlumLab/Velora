// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;

namespace System.Windows.Ink;

public delegate void StrokeCollectionChangedEventHandler(object sender, StrokeCollectionChangedEventArgs e);

public class StrokeCollectionChangedEventArgs : EventArgs
{
    private StrokeCollection.ReadOnlyStrokeCollection _added;
    private StrokeCollection.ReadOnlyStrokeCollection _removed;

    internal StrokeCollectionChangedEventArgs(StrokeCollection added, StrokeCollection removed, int index) :
        this(added, removed)
    {
        Index = index;
    }

    public StrokeCollectionChangedEventArgs(StrokeCollection added, StrokeCollection removed)
    {
        if (added == null && removed == null)
            throw new ArgumentException(SR.Format(SR.CannotBothBeNull, "added", "removed"));
        _added = added == null ? null : new StrokeCollection.ReadOnlyStrokeCollection(added);
        _removed = removed == null ? null : new StrokeCollection.ReadOnlyStrokeCollection(removed);
    }

    public StrokeCollection Added
    {
        get
        {
            _added ??= new StrokeCollection.ReadOnlyStrokeCollection(new StrokeCollection());
            return _added;
        }
    }

    public StrokeCollection Removed
    {
        get
        {
            _removed ??= new StrokeCollection.ReadOnlyStrokeCollection(new StrokeCollection());
            return _removed;
        }
    }

    internal int Index { get; } = -1;
}

public delegate void PropertyDataChangedEventHandler(object sender, PropertyDataChangedEventArgs e);

public class PropertyDataChangedEventArgs : EventArgs
{
    public PropertyDataChangedEventArgs(Guid propertyGuid,
        object newValue,
        object previousValue)
    {
        if (newValue == null && previousValue == null)
            throw new ArgumentException(SR.Format(SR.CannotBothBeNull, "newValue", "previousValue"));

        PropertyGuid = propertyGuid;
        NewValue = newValue;
        PreviousValue = previousValue;
    }

    public Guid PropertyGuid { get; }

    public object NewValue { get; }

    public object PreviousValue { get; }
}

internal delegate void ExtendedPropertiesChangedEventHandler(object sender, ExtendedPropertiesChangedEventArgs e);

internal class ExtendedPropertiesChangedEventArgs : EventArgs
{
    internal ExtendedPropertiesChangedEventArgs(ExtendedProperty oldProperty,
        ExtendedProperty newProperty)
    {
        if (oldProperty == null && newProperty == null) throw new ArgumentNullException(nameof(oldProperty));
        OldProperty = oldProperty;
        NewProperty = newProperty;
    }

    internal ExtendedProperty OldProperty { get; }

    internal ExtendedProperty NewProperty { get; }
}

public delegate void DrawingAttributesReplacedEventHandler(object sender, DrawingAttributesReplacedEventArgs e);

public class DrawingAttributesReplacedEventArgs : EventArgs
{
    public DrawingAttributesReplacedEventArgs(DrawingAttributes newDrawingAttributes,
        DrawingAttributes previousDrawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(newDrawingAttributes);
        ArgumentNullException.ThrowIfNull(previousDrawingAttributes);
        NewDrawingAttributes = newDrawingAttributes;
        PreviousDrawingAttributes = previousDrawingAttributes;
    }

    public DrawingAttributes NewDrawingAttributes { get; }

    public DrawingAttributes PreviousDrawingAttributes { get; }
}

public delegate void StylusPointsReplacedEventHandler(object sender, StylusPointsReplacedEventArgs e);

public class StylusPointsReplacedEventArgs : EventArgs
{
    public StylusPointsReplacedEventArgs(StylusPointCollection newStylusPoints,
        StylusPointCollection previousStylusPoints)
    {
        ArgumentNullException.ThrowIfNull(newStylusPoints);
        ArgumentNullException.ThrowIfNull(previousStylusPoints);
        NewStylusPoints = newStylusPoints;
        PreviousStylusPoints = previousStylusPoints;
    }

    public StylusPointCollection NewStylusPoints { get; }

    public StylusPointCollection PreviousStylusPoints { get; }
}