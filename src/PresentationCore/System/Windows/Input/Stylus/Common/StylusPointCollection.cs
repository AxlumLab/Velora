// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media;
using MS.Internal.Ink.InkSerializedFormat;

namespace System.Windows.Input;

public class StylusPointCollection : Collection<StylusPoint>
{
    private StylusPointDescription _stylusPointDescription;

    public StylusPointCollection()
    {
        _stylusPointDescription = new StylusPointDescription();
    }

    public StylusPointCollection(int initialCapacity)
        : this()
    {
        if (initialCapacity < 0)
            throw new ArgumentException(SR.InvalidStylusPointConstructionZeroLengthCollection, nameof(initialCapacity));
        ((List<StylusPoint>)Items).Capacity = initialCapacity;
    }

    public StylusPointCollection(StylusPointDescription stylusPointDescription)
    {
        ArgumentNullException.ThrowIfNull(stylusPointDescription);
        _stylusPointDescription = stylusPointDescription;
    }

    public StylusPointCollection(StylusPointDescription stylusPointDescription, int initialCapacity)
        : this(stylusPointDescription)
    {
        if (initialCapacity < 0)
            throw new ArgumentException(SR.InvalidStylusPointConstructionZeroLengthCollection, nameof(initialCapacity));
        ((List<StylusPoint>)Items).Capacity = initialCapacity;
    }


    public StylusPointCollection(IEnumerable<StylusPoint> stylusPoints)
        //: this() //don't call the base ctor, we want to use the first sp
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);

        List<StylusPoint> points = new(stylusPoints);
        if (points.Count == 0)
            throw new ArgumentException(SR.InvalidStylusPointConstructionZeroLengthCollection, nameof(stylusPoints));

        //
        // set our packet description to the first in the array
        //
        _stylusPointDescription = points[0].Description;

        ((List<StylusPoint>)Items).Capacity = points.Count;
        for (var x = 0; x < points.Count; x++) Add(points[x]);
    }

    public StylusPointCollection(IEnumerable<Point> points)
        : this()
    {
        ArgumentNullException.ThrowIfNull(points);

        List<StylusPoint> stylusPoints = new();
        foreach (var point in points)
            //this can throw (since point.X or Y can be beyond our range)
            //don't add to our internal collection until after we instance
            //all of the styluspoints and we know the ranges are valid
            stylusPoints.Add(new StylusPoint(point.X, point.Y));

        if (stylusPoints.Count == 0)
            throw new ArgumentException(SR.InvalidStylusPointConstructionZeroLengthCollection, nameof(points));

        ((List<StylusPoint>)Items).Capacity = stylusPoints.Count;
        ((List<StylusPoint>)Items).AddRange(stylusPoints);
    }

    internal StylusPointCollection(StylusPointDescription stylusPointDescription, int[] rawPacketData,
        GeneralTransform tabletToView, Matrix tabletToViewMatrix)
    {
        ArgumentNullException.ThrowIfNull(stylusPointDescription);
        _stylusPointDescription = stylusPointDescription;

        var lengthPerPoint = stylusPointDescription.GetInputArrayLengthPerPoint();
        var logicalPointCount = rawPacketData.Length / lengthPerPoint;
        Debug.Assert(0 == rawPacketData.Length % lengthPerPoint,
            "Invalid assumption about packet length, there shouldn't be any remainder");

        //
        // set our capacity and validate
        //
        ((List<StylusPoint>)Items).Capacity = logicalPointCount;
        for (int count = 0, i = 0; count < logicalPointCount; count++, i += lengthPerPoint)
        {
            //first, determine the x, y values by xf-ing them
            Point p = new(rawPacketData[i], rawPacketData[i + 1]);
            if (tabletToView != null)
                tabletToView.TryTransform(p, out p);
            else
                p = tabletToViewMatrix.Transform(p);

            var startIndex = 2;
            var containsTruePressure = stylusPointDescription.ContainsTruePressure;
            if (containsTruePressure)
                //don't copy pressure in the int[] for extra data
                startIndex++;

            int[] data = null;
            var dataLength = lengthPerPoint - startIndex;
            if (dataLength > 0)
            {
                //copy the rest of the data
                var rawArrayStartIndex = i + startIndex;
                data = rawPacketData.AsSpan(rawArrayStartIndex, dataLength).ToArray();
            }

            StylusPoint newPoint = new(p.X, p.Y, StylusPoint.DefaultPressure, _stylusPointDescription, data, false,
                false);
            if (containsTruePressure)
            {
                //use the algorithm to set pressure in StylusPoint
                var pressure = rawPacketData[i + 2];
                newPoint.SetPropertyValue(StylusPointProperties.NormalPressure, pressure);
            }

            //this does not go through our protected virtuals
            ((List<StylusPoint>)Items).Add(newPoint);
        }
    }

    public StylusPointDescription Description
    {
        get
        {
            if (null == _stylusPointDescription) _stylusPointDescription = new StylusPointDescription();
            return _stylusPointDescription;
        }
    }

    public event EventHandler Changed;

    internal event CancelEventHandler CountGoingToZero;

    public void Add(StylusPointCollection stylusPoints)
    {
        //note that we don't raise an exception if stylusPoints.Count == 0
        ArgumentNullException.ThrowIfNull(stylusPoints);
        if (!StylusPointDescription.AreCompatible(stylusPoints.Description,
                _stylusPointDescription))
            throw new ArgumentException(SR.IncompatibleStylusPointDescriptions, nameof(stylusPoints));

        // cache count outside of the loop, so if this SPC is ever passed
        // we don't loop forever
        var count = stylusPoints.Count;
        for (var x = 0; x < count; x++)
        {
            var stylusPoint = stylusPoints[x];
            stylusPoint.Description = _stylusPointDescription;
            //this does not go through our protected virtuals
            ((List<StylusPoint>)Items).Add(stylusPoint);
        }

        if (stylusPoints.Count > 0) OnChanged(EventArgs.Empty);
    }

    protected sealed override void ClearItems()
    {
        if (CanGoToZero())
        {
            base.ClearItems();
            OnChanged(EventArgs.Empty);
        }
        else
        {
            throw new InvalidOperationException(SR.InvalidStylusPointCollectionZeroCount);
        }
    }

    protected sealed override void RemoveItem(int index)
    {
        if (Count > 1 || CanGoToZero())
        {
            base.RemoveItem(index);
            OnChanged(EventArgs.Empty);
        }
        else
        {
            throw new InvalidOperationException(SR.InvalidStylusPointCollectionZeroCount);
        }
    }

    protected sealed override void InsertItem(int index, StylusPoint stylusPoint)
    {
        if (!StylusPointDescription.AreCompatible(stylusPoint.Description,
                _stylusPointDescription))
            throw new ArgumentException(SR.IncompatibleStylusPointDescriptions, nameof(stylusPoint));

        stylusPoint.Description = _stylusPointDescription;
        base.InsertItem(index, stylusPoint);

        OnChanged(EventArgs.Empty);
    }

    protected sealed override void SetItem(int index, StylusPoint stylusPoint)
    {
        if (!StylusPointDescription.AreCompatible(stylusPoint.Description,
                _stylusPointDescription))
            throw new ArgumentException(SR.IncompatibleStylusPointDescriptions, nameof(stylusPoint));

        stylusPoint.Description = _stylusPointDescription;
        base.SetItem(index, stylusPoint);

        OnChanged(EventArgs.Empty);
    }

    public StylusPointCollection Clone()
    {
        return Clone(Media.Transform.Identity, Description, Count);
    }

    public static explicit operator Point[](StylusPointCollection stylusPoints)
    {
        if (stylusPoints == null) return null;

        var points = new Point[stylusPoints.Count];
        for (var i = 0; i < stylusPoints.Count; i++) points[i] = new Point(stylusPoints[i].X, stylusPoints[i].Y);
        return points;
    }

    internal StylusPointCollection Clone(int count)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Count);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        return Clone(Media.Transform.Identity, Description, count);
    }

    internal StylusPointCollection Clone(GeneralTransform transform, StylusPointDescription descriptionToUse)
    {
        return Clone(transform, descriptionToUse, Count);
    }


    private StylusPointCollection Clone(GeneralTransform transform, StylusPointDescription descriptionToUse, int count)
    {
        Debug.Assert(count <= Count);
        //
        // We don't need to copy our _stylusPointDescription because it is immutable
        // and we don't need to copy our StylusPoints, because they are structs.
        //
        StylusPointCollection newCollection =
            new(descriptionToUse, count);

        var isIdentity = transform is Transform ? ((Transform)transform).IsIdentity : false;
        for (var x = 0; x < count; x++)
            if (isIdentity)
            {
                ((List<StylusPoint>)newCollection.Items).Add(this[x]);
            }
            else
            {
                Point point = new();
                var stylusPoint = this[x];
                point.X = stylusPoint.X;
                point.Y = stylusPoint.Y;
                transform.TryTransform(point, out point);
                stylusPoint.X = point.X;
                stylusPoint.Y = point.Y;
                ((List<StylusPoint>)newCollection.Items).Add(stylusPoint);
            }

        return newCollection;
    }

    protected virtual void OnChanged(EventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Changed != null) Changed(this, e);
    }

    internal void Transform(GeneralTransform transform)
    {
        Point point = new();
        for (var i = 0; i < Count; i++)
        {
            var stylusPoint = this[i];
            point.X = stylusPoint.X;
            point.Y = stylusPoint.Y;
            transform.TryTransform(point, out point);
            stylusPoint.X = point.X;
            stylusPoint.Y = point.Y;

            //this does not go through our protected virtuals
            ((List<StylusPoint>)Items)[i] = stylusPoint;
        }

        if (Count > 0) OnChanged(EventArgs.Empty);
    }

    public StylusPointCollection Reformat(StylusPointDescription subsetToReformatTo)
    {
        return Reformat(subsetToReformatTo, Media.Transform.Identity);
    }

    internal StylusPointCollection Reformat(StylusPointDescription subsetToReformatTo, GeneralTransform transform)
    {
        if (!subsetToReformatTo.IsSubsetOf(Description))
            throw new ArgumentException(SR.InvalidStylusPointDescriptionSubset, nameof(subsetToReformatTo));

        var subsetToReformatToWithCurrentMetrics =
            StylusPointDescription.GetCommonDescription(subsetToReformatTo,
                Description); //preserve metrics from this spd

        if (StylusPointDescription.AreCompatible(Description, subsetToReformatToWithCurrentMetrics) &&
            transform is Transform && ((Transform)transform).IsIdentity)
            //subsetToReformatTo might have different x, y, p metrics
            return Clone(transform, subsetToReformatToWithCurrentMetrics);

        //
        // we really need to reformat this...
        //
        StylusPointCollection newCollection = new(subsetToReformatToWithCurrentMetrics, Count);
        var additionalDataCount = subsetToReformatToWithCurrentMetrics.GetExpectedAdditionalDataCount();

        var properties
            = subsetToReformatToWithCurrentMetrics.GetStylusPointProperties();
        var isIdentity = transform is Transform ? ((Transform)transform).IsIdentity : false;

        for (var i = 0; i < Count; i++)
        {
            var stylusPoint = this[i];

            var xCoord = stylusPoint.X;
            var yCoord = stylusPoint.Y;
            var pressure = stylusPoint.GetUntruncatedPressureFactor();

            if (!isIdentity)
            {
                Point p = new(xCoord, yCoord);
                transform.TryTransform(p, out p);
                xCoord = p.X;
                yCoord = p.Y;
            }

            int[] newData = null;
            if (additionalDataCount > 0)
                //don't init, we'll do that below
                newData = new int[additionalDataCount];

            StylusPoint newStylusPoint =
                new(xCoord, yCoord, pressure, subsetToReformatToWithCurrentMetrics, newData, false, false);

            //start at 3, skipping x, y, pressure
            for (var x = StylusPointDescription.RequiredCountOfProperties /*3*/; x < properties.Count; x++)
            {
                var value = stylusPoint.GetPropertyValue(properties[x]);
                newStylusPoint.SetPropertyValue(properties[x], value, false);
            }

            //bypass validation
            ((List<StylusPoint>)newCollection.Items).Add(newStylusPoint);
        }

        return newCollection;
    }

    public int[] ToHiMetricArray()
    {
        //
        // X and Y are in Avalon units, we need to convert to HIMETRIC
        //
        var lengthPerPoint = Description.GetOutputArrayLengthPerPoint();
        var output = new int[lengthPerPoint * Count];
        for (int i = 0, x = 0; i < Count; i++, x += lengthPerPoint)
        {
            var stylusPoint = this[i];
            output[x] = (int)Math.Round(stylusPoint.X * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            output[x + 1] = (int)Math.Round(stylusPoint.Y * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            output[x + 2] = stylusPoint.GetPropertyValue(StylusPointProperties.NormalPressure);

            if (lengthPerPoint > StylusPointDescription.RequiredCountOfProperties /*3*/)
            {
                var additionalData = stylusPoint.GetAdditionalData();
                var countToCopy = lengthPerPoint - StylusPointDescription.RequiredCountOfProperties; /*3*/
                Debug.Assert(additionalData.Length == countToCopy);

                for (var y = 0; y < countToCopy; y++) output[x + y + 3] = additionalData[y];
            }
        }

        return output;
    }

    internal void ToISFReadyArrays(out int[][] output, out bool shouldPersistPressure)
    {
        Debug.Assert(Count != 0, "Why are we serializing an empty StylusPointCollection???");
        //
        // X and Y are in Avalon units, we need to convert to HIMETRIC
        //

        //
        // 
        // We could optimize for the case where all of the point values are 
        // convertible to ints (see StylusPackets), but this is rare when using input...
        var lengthPerPoint = Description.GetOutputArrayLengthPerPoint();
        if (Description.ButtonCount > 0)
            //don't serialize button data.
            lengthPerPoint--;

        output = new int[lengthPerPoint][];
        for (var x = 0; x < lengthPerPoint; x++) output[x] = new int[Count];

        //
        // we serialize pressure if
        // 1) The StylusPointPropertyInfo for pressure is not the default
        // 2) There is at least one non-default pressure value in this SPC
        //
        var pressureInfo =
            Description.GetPropertyInfo(StylusPointPropertyIds.NormalPressure);
        shouldPersistPressure =
            !StylusPointPropertyInfo.AreCompatible(pressureInfo, StylusPointPropertyInfoDefaults.NormalPressure);

        for (var b = 0; b < Count; b++)
        {
            var stylusPoint = this[b];
            output[0][b] = (int)Math.Round(stylusPoint.X * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            output[1][b] = (int)Math.Round(stylusPoint.Y * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            output[2][b] = stylusPoint.GetPropertyValue(StylusPointProperties.NormalPressure);
            //
            // it's not necessary to check HasDefaultPressure if 
            // allDefaultPressures is already set
            //
            if (!shouldPersistPressure && !stylusPoint.HasDefaultPressure) shouldPersistPressure = true;
            if (lengthPerPoint > StylusPointDescription.RequiredCountOfProperties)
            {
                var additionalData = stylusPoint.GetAdditionalData();
                var countToCopy = lengthPerPoint - StylusPointDescription.RequiredCountOfProperties; /*3*/
                Debug.Assert(Description.ButtonCount > 0
                    ? additionalData.Length - 1 == countToCopy
                    : additionalData.Length == countToCopy);

                for (var y = 0; y < countToCopy; y++) output[y + 3][b] = additionalData[y];
            }
        }
    }

    private bool CanGoToZero()
    {
        if (null == CountGoingToZero)
            //
            // no one is listening
            //
            return true;

        CancelEventArgs e = new()
        {
            Cancel = false
        };

        //
        // call the listeners
        //
        CountGoingToZero(this, e);
        Debug.Assert(e.Cancel, "This event should always be cancelled");

        return !e.Cancel;
    }
}