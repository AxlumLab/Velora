// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Ink;
using MS.Internal.Ink.InkSerializedFormat;

// Primary root namespace for TabletPC/Ink/Handwriting/Recognition in .NET

namespace System.Windows.Ink;

public partial class Stroke : INotifyPropertyChanged
{
    // Drawing attributes associated with this stroke
    private DrawingAttributes _drawingAttributes;

    // Custom attributes associated with this stroke
    private ExtendedPropertyCollection _extendedProperties;

    private StylusPointCollection _stylusPoints;

    public Stroke(StylusPointCollection stylusPoints)
        : this(stylusPoints, new DrawingAttributes(), null)
    {
    }

    public Stroke(StylusPointCollection stylusPoints, DrawingAttributes drawingAttributes)
        : this(stylusPoints, drawingAttributes, null)
    {
    }

    internal Stroke(StylusPointCollection stylusPoints, DrawingAttributes drawingAttributes,
        ExtendedPropertyCollection extendedProperties)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        if (stylusPoints.Count == 0)
            throw new ArgumentException(SR.InvalidStylusPointCollectionZeroCount, nameof(stylusPoints));
        ArgumentNullException.ThrowIfNull(drawingAttributes);

        _drawingAttributes = drawingAttributes;
        _stylusPoints = stylusPoints;
        _extendedProperties = extendedProperties;

        Initialize();
    }


    public DrawingAttributes DrawingAttributes
    {
        get => _drawingAttributes;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _drawingAttributes.AttributeChanged -= DrawingAttributes_Changed;

            DrawingAttributesReplacedEventArgs e =
                new(value, _drawingAttributes);

            var previousDa = _drawingAttributes;
            _drawingAttributes = value;


            // If the drawing attributes change involves Width, Height, StylusTipTransform, IgnorePressure, or FitToCurve,
            // we need to force a recaculation of the cached path geometry right after the
            // DrawingAttributes changed, beforet the events are raised.
            if (!DrawingAttributes.GeometricallyEqual(previousDa, _drawingAttributes))
            {
                _cachedGeometry = null;
                // Set the cached bounds to empty, which will force a re-calculation of the _cachedBounds upon next GetBounds call.
                _cachedBounds = Rect.Empty;
            }

            _drawingAttributes.AttributeChanged += DrawingAttributes_Changed;
            OnDrawingAttributesReplaced(e);
            OnInvalidated(EventArgs.Empty);
            OnPropertyChanged(DrawingAttributesName);
        }
    }

    public StylusPointCollection StylusPoints
    {
        get => _stylusPoints;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value.Count == 0)
                //we don't allow this
                throw new ArgumentException(SR.InvalidStylusPointCollectionZeroCount);

            // Force a recaculation of the cached path geometry
            _cachedGeometry = null;

            // Set the cached bounds to empty, which will force a re-calculation of the _cachedBounds upon next GetBounds call.
            _cachedBounds = Rect.Empty;

            StylusPointsReplacedEventArgs e =
                new(value, _stylusPoints);

            _stylusPoints.Changed -= StylusPoints_Changed;
            _stylusPoints.CountGoingToZero -= StylusPoints_CountGoingToZero;

            _stylusPoints = value;

            _stylusPoints.Changed += StylusPoints_Changed;
            _stylusPoints.CountGoingToZero += StylusPoints_CountGoingToZero;

            // fire notification
            OnStylusPointsReplaced(e);
            OnInvalidated(EventArgs.Empty);
            OnPropertyChanged(StylusPointsName);
        }
    }


    internal ExtendedPropertyCollection ExtendedProperties
    {
        get
        {
            if (_extendedProperties == null) _extendedProperties = new ExtendedPropertyCollection();

            return _extendedProperties;
        }
    }

    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    private void Initialize()
    {
        _drawingAttributes.AttributeChanged += DrawingAttributes_Changed;
        _stylusPoints.Changed += StylusPoints_Changed;
        _stylusPoints.CountGoingToZero += StylusPoints_CountGoingToZero;
    }

    public virtual Stroke Clone()
    {
        //
        // use MemberwiseClone, which will instance the most derived type
        // We use this instead of Activator.CreateInstance because it does not 
        // require ReflectionPermission.  One thing to note, all references 
        // are shared, including event delegates, so we need to set those to null
        //
        var clone = (Stroke)MemberwiseClone();

        //
        // null the delegates in the cloned strokes
        //
        clone.DrawingAttributesChanged = null;
        clone.DrawingAttributesReplaced = null;
        clone.StylusPointsReplaced = null;
        clone.StylusPointsChanged = null;
        clone.PropertyDataChanged = null;
        clone.Invalidated = null;
        clone._propertyChanged = null;

        //Clone is also called from Stroke.Copy internally for point 
        //erase.  In that case, we don't want to clone the StylusPoints
        //because they will be replaced after we call
        if (_cloneStylusPoints) clone._stylusPoints = _stylusPoints.Clone();
        clone._drawingAttributes = _drawingAttributes.Clone();
        if (_extendedProperties != null) clone._extendedProperties = _extendedProperties.Clone();
        //set up listeners
        clone.Initialize();

        //
        // copy state
        //
        Debug.Assert(_cachedGeometry == null || _cachedGeometry.IsFrozen);
        //we don't need to cache if this is frozen
        //if (null != _cachedGeometry)
        //{
        //    clone._cachedGeometry = _cachedGeometry.Clone();
        //}
        //don't need to clone these, they are value types 
        //and are copied by MemberwiseClone
        //_isSelected
        //_drawAsHollow 
        //_cachedBounds

        //this need to be reset
        clone._cloneStylusPoints = true;

        return clone;
    }


    public virtual void Transform(Matrix transformMatrix, bool applyToStylusTip)
    {
        if (transformMatrix.IsIdentity) return;

        if (!transformMatrix.HasInverse) throw new ArgumentException(SR.MatrixNotInvertible, nameof(transformMatrix));

        if (MatrixHelper.ContainsNaN(transformMatrix))
            throw new ArgumentException(SR.InvalidMatrixContainsNaN, nameof(transformMatrix));

        if (MatrixHelper.ContainsInfinity(transformMatrix))
            throw new ArgumentException(SR.InvalidMatrixContainsInfinity, nameof(transformMatrix));

        // we need to force a recaculation of the cached path geometry right after the
        // DrawingAttributes changed, beforet the events are raised.
        _cachedGeometry = null;
        // Set the cached bounds to empty, which will force a re-calculation of the _cachedBounds upon next GetBounds call.
        _cachedBounds = Rect.Empty;

        if (applyToStylusTip)
            //we use this flag to prevent this method from causing two
            //invalidates, which causes a good deal of memory thrash when
            //the strokes are being rendered
            _delayRaiseInvalidated = true;

        try
        {
            _stylusPoints.Transform(new MatrixTransform(transformMatrix));

            if (applyToStylusTip)
            {
                var newMatrix = _drawingAttributes.StylusTipTransform;
                // Don't allow a Translation in the matrix
                transformMatrix.OffsetX = 0;
                transformMatrix.OffsetY = 0;
                newMatrix *= transformMatrix;
                //only persist the StylusTipTransform if there is an inverse.
                //there are cases where two invertible xf's result in a non-invertible one
                //we decided not to throw here because it is so unobvious
                if (newMatrix.HasInverse) _drawingAttributes.StylusTipTransform = newMatrix;
            }

            if (_delayRaiseInvalidated) OnInvalidated(EventArgs.Empty);
            //else OnInvalidated was already raised
        }
        finally
        {
            //We do this in a finally block to reset
            //our state in the event that an exception is thrown.
            _delayRaiseInvalidated = false;
        }
    }

    public StylusPointCollection GetBezierStylusPoints()
    {
        // Since we can't compute Bezier for single point stroke, we should return.
        if (_stylusPoints.Count < 2) return _stylusPoints;

        // Construct the Bezier approximation
        Bezier bezier = new();
        if (!bezier.ConstructBezierState(_stylusPoints,
                DrawingAttributes.FittingError))
            //construction failed, return a clone of the original points
            return _stylusPoints.Clone();

        var tolerance = 0.5;
        var stylusShape = DrawingAttributes.StylusShape;
        if (null != stylusShape)
        {
            var shapeBoundingBox = stylusShape.BoundingBox;
            var min = Math.Min(shapeBoundingBox.Width, shapeBoundingBox.Height);
            tolerance = Math.Log10(min + min);
            tolerance *= StrokeCollectionSerializer.AvalonToHimetricMultiplier / 2;
            if (tolerance < 0.5)
                //don't allow tolerance to drop below .5 or we 
                //can wind up with an huge amount of bezier points
                tolerance = 0.5;
        }

        var bezierPoints = bezier.Flatten(tolerance);
        return GetInterpolatedStylusPoints(bezierPoints);
    }

    private StylusPointCollection GetInterpolatedStylusPoints(List<Point> bezierPoints)
    {
        Debug.Assert(bezierPoints != null && bezierPoints.Count > 0);

        //new points need the same description
        StylusPointCollection bezierStylusPoints =
            new(_stylusPoints.Description, bezierPoints.Count);

        //
        // add the first point
        //
        AddInterpolatedBezierPoint(bezierStylusPoints,
            bezierPoints[0],
            _stylusPoints[0].GetAdditionalData(),
            _stylusPoints[0].PressureFactor);

        if (bezierPoints.Count == 1) return bezierStylusPoints;

        //
        // this is a little tricky... Bezier points are not equidistant, so we have to 
        // use the length between the points instead of the indexes to interpolate pressure
        //
        //  Bezier points:   P0 ------------------------------ P1 ---------- P2 --------- P3
        //  Stylus points:   P0 -------- P1 ------------ P2 ------------- P3 ---------- P4
        //  
        //  Or in terms of lengths...
        //  Bezier lengths:  L1 ------------------------------
        //                   L2 ---------------------------------------------
        //                   L3 ---------------------------------------------------------
        //
        //  Stylus lengths   L1 --------
        //                   L2 ------------------------
        //                   L3 -----------------------------------------
        //                   L4 --------------------------------------------------------
        //                   
        //                      
        //
        var bezierLength = 0.0;
        var prevUnbezierLength = 0.0;
        var unbezierLength = GetDistanceBetweenPoints((Point)_stylusPoints[0], (Point)_stylusPoints[1]);

        var stylusPointsIndex = 1;
        var stylusPointsCount = _stylusPoints.Count;
        //skip the first and last point
        for (var x = 1; x < bezierPoints.Count - 1; x++)
        {
            bezierLength += GetDistanceBetweenPoints(bezierPoints[x - 1], bezierPoints[x]);
            while (stylusPointsCount > stylusPointsIndex)
            {
                if (bezierLength >= prevUnbezierLength &&
                    bezierLength < unbezierLength)
                {
                    Debug.Assert(stylusPointsCount > stylusPointsIndex);

                    var prevStylusPoint = _stylusPoints[stylusPointsIndex - 1];
                    var percentFromPrev =
                        ((float)bezierLength - (float)prevUnbezierLength) /
                        ((float)unbezierLength - (float)prevUnbezierLength);
                    var pressureAtPrev = prevStylusPoint.PressureFactor;
                    var pressureDelta = _stylusPoints[stylusPointsIndex].PressureFactor - pressureAtPrev;
                    var interopolatedPressure = percentFromPrev * pressureDelta + pressureAtPrev;

                    AddInterpolatedBezierPoint(bezierStylusPoints,
                        bezierPoints[x],
                        prevStylusPoint.GetAdditionalData(),
                        interopolatedPressure);
                    break;
                }

                Debug.Assert(bezierLength >= prevUnbezierLength);
                //
                // move our unbezier lengths forward...
                // 
                stylusPointsIndex++;
                if (stylusPointsCount > stylusPointsIndex)
                {
                    prevUnbezierLength = unbezierLength;
                    unbezierLength +=
                        GetDistanceBetweenPoints((Point)_stylusPoints[stylusPointsIndex - 1],
                            (Point)_stylusPoints[stylusPointsIndex]);
                } //else we'll break
            }
        }

        //
        // add the last point
        //
        AddInterpolatedBezierPoint(bezierStylusPoints,
            bezierPoints[^1],
            _stylusPoints[stylusPointsCount - 1].GetAdditionalData(),
            _stylusPoints[stylusPointsCount - 1].PressureFactor);

        return bezierStylusPoints;
    }

    private double GetDistanceBetweenPoints(Point p1, Point p2)
    {
        var spine = p2 - p1;
        return Math.Sqrt(spine.LengthSquared);
    }

    private void AddInterpolatedBezierPoint(StylusPointCollection bezierStylusPoints,
        Point bezierPoint,
        int[] additionalData,
        float pressure)
    {
        var xVal = bezierPoint.X > StylusPoint.MaxXY ? StylusPoint.MaxXY :
            bezierPoint.X < StylusPoint.MinXY ? StylusPoint.MinXY : bezierPoint.X;

        var yVal = bezierPoint.Y > StylusPoint.MaxXY ? StylusPoint.MaxXY :
            bezierPoint.Y < StylusPoint.MinXY ? StylusPoint.MinXY : bezierPoint.Y;


        StylusPoint newBezierPoint =
            new(xVal, yVal, pressure, bezierStylusPoints.Description, additionalData, false, false);


        bezierStylusPoints.Add(newBezierPoint);
    }

    public void AddPropertyData(Guid propertyDataId, object propertyData)
    {
        DrawingAttributes.ValidateStylusTipTransform(propertyDataId, propertyData);

        object oldValue = null;
        if (ContainsPropertyData(propertyDataId))
        {
            oldValue = GetPropertyData(propertyDataId);
            ExtendedProperties[propertyDataId] = propertyData;
        }
        else
        {
            ExtendedProperties.Add(propertyDataId, propertyData);
        }

        // fire notification
        OnPropertyDataChanged(new PropertyDataChangedEventArgs(propertyDataId, propertyData, oldValue));
    }


    public void RemovePropertyData(Guid propertyDataId)
    {
        var propertyData = GetPropertyData(propertyDataId);
        ExtendedProperties.Remove(propertyDataId);
        // fire notification
        OnPropertyDataChanged(new PropertyDataChangedEventArgs(propertyDataId, null, propertyData));
    }

    public object GetPropertyData(Guid propertyDataId)
    {
        return ExtendedProperties[propertyDataId];
    }

    public Guid[] GetPropertyDataIds()
    {
        return ExtendedProperties.GetGuidArray();
    }

    public bool ContainsPropertyData(Guid propertyDataId)
    {
        return ExtendedProperties.Contains(propertyDataId);
    }

    public event PropertyDataChangedEventHandler DrawingAttributesChanged;

    public event DrawingAttributesReplacedEventHandler DrawingAttributesReplaced;

    public event StylusPointsReplacedEventHandler StylusPointsReplaced;

    public event EventHandler StylusPointsChanged;

    public event PropertyDataChangedEventHandler PropertyDataChanged;


    public event EventHandler Invalidated;

    protected virtual void OnDrawingAttributesChanged(PropertyDataChangedEventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        if (DrawingAttributesChanged != null) DrawingAttributesChanged(this, e);
    }

    protected virtual void OnDrawingAttributesReplaced(DrawingAttributesReplacedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (null != DrawingAttributesReplaced) DrawingAttributesReplaced(this, e);
    }

    protected virtual void OnStylusPointsReplaced(StylusPointsReplacedEventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        if (StylusPointsReplaced != null)
            StylusPointsReplaced(this, e);
    }

    protected virtual void OnStylusPointsChanged(EventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        if (StylusPointsChanged != null)
            StylusPointsChanged(this, e);
    }

    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        if (PropertyDataChanged != null) PropertyDataChanged(this, e);
    }


    protected virtual void OnInvalidated(EventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        if (Invalidated != null) Invalidated(this, e);
    }

    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (_propertyChanged != null) _propertyChanged(this, e);
    }


    private StrokeCollection Clip(StrokeFIndices[] cutAt)
    {
        Debug.Assert(cutAt != null);
        Debug.Assert(cutAt.Length != 0);

#if DEBUG
        //
        // Assert there are  no overlaps between multiple StrokeFIndices
        //
        AssertSortedNoOverlap(cutAt);
#endif

        StrokeCollection leftovers = new();
        if (cutAt.Length == 0) return leftovers;

        if (cutAt.Length == 1 && cutAt[0].IsFull)
        {
            leftovers.Add(Clone()); //clip and erase always return clones
            return leftovers;
        }


        var sourceStylusPoints = StylusPoints;
        if (DrawingAttributes.FitToCurve) sourceStylusPoints = GetBezierStylusPoints();

        //
        // Assert the findices are NOT out of range with the packets
        //
        Debug.Assert(DoubleUtil.AreClose(cutAt[^1].EndFIndex, StrokeFIndices.AfterLast) ||
                     Math.Ceiling(cutAt[^1].EndFIndex) <= sourceStylusPoints.Count - 1);

        for (var i = 0; i < cutAt.Length; i++)
        {
            var fragment = cutAt[i];
            if (DoubleUtil.GreaterThanOrClose(fragment.BeginFIndex, fragment.EndFIndex))
            {
                // ISSUE-2004/06/26-vsmirnov - temporary workaround for bugs
                // in point erasing: drop invalid fragments
                Debug.Assert(DoubleUtil.LessThan(fragment.BeginFIndex, fragment.EndFIndex));
                continue;
            }

            var stroke = Copy(sourceStylusPoints, fragment.BeginFIndex, fragment.EndFIndex);

            // Add the stroke to the output collection
            leftovers.Add(stroke);
        }

        return leftovers;
    }

    private StrokeCollection Erase(StrokeFIndices[] cutAt)
    {
        Debug.Assert(cutAt != null);
        Debug.Assert(cutAt.Length != 0);

#if DEBUG
        //
        // Assert there are  no overlaps between multiple StrokeFIndices
        //
        AssertSortedNoOverlap(cutAt);
#endif

        StrokeCollection leftovers = new();
        // Return an empty collection if the entire stroke it to erase
        if (cutAt.Length == 0 || (cutAt.Length == 1 && cutAt[0].IsFull)) return leftovers;

        var sourceStylusPoints = StylusPoints;
        if (DrawingAttributes.FitToCurve) sourceStylusPoints = GetBezierStylusPoints();

        //
        // Assert the findices are NOT out of range with the packets
        //
        Debug.Assert(DoubleUtil.AreClose(cutAt[^1].EndFIndex, StrokeFIndices.AfterLast) ||
                     Math.Ceiling(cutAt[^1].EndFIndex) <= sourceStylusPoints.Count - 1);


        var i = 0;
        var beginFIndex = StrokeFIndices.BeforeFirst;
        if (cutAt[0].BeginFIndex == StrokeFIndices.BeforeFirst)
        {
            beginFIndex = cutAt[0].EndFIndex;
            i++;
        }

        for (; i < cutAt.Length; i++)
        {
            var fragment = cutAt[i];
            if (DoubleUtil.GreaterThanOrClose(beginFIndex, fragment.BeginFIndex))
            {
                // ISSUE-2004/06/26-vsmirnov - temporary workaround for bugs
                // in point erasing: drop invalid fragments
                Debug.Assert(DoubleUtil.LessThan(beginFIndex, fragment.BeginFIndex));
                continue;
            }


            var stroke = Copy(sourceStylusPoints, beginFIndex, fragment.BeginFIndex);
            // Add the stroke to the output collection
            leftovers.Add(stroke);

            beginFIndex = fragment.EndFIndex;
        }

        if (beginFIndex != StrokeFIndices.AfterLast)
        {
            var stroke = Copy(sourceStylusPoints, beginFIndex, StrokeFIndices.AfterLast);

            // Add the stroke to the output collection
            leftovers.Add(stroke);
        }

        return leftovers;
    }


    private Stroke Copy(StylusPointCollection sourceStylusPoints, double beginFIndex, double endFIndex)
    {
        Debug.Assert(sourceStylusPoints != null);
        //
        // get the floor and ceiling to copy from, we'll adjust the ends below
        //
        var beginIndex =
            DoubleUtil.AreClose(StrokeFIndices.BeforeFirst, beginFIndex)
                ? 0
                : (int)Math.Floor(beginFIndex);

        var endIndex =
            DoubleUtil.AreClose(StrokeFIndices.AfterLast, endFIndex)
                ? sourceStylusPoints.Count - 1
                : (int)Math.Ceiling(endFIndex);

        var pointCount = endIndex - beginIndex + 1;
        Debug.Assert(pointCount >= 1);

        StylusPointCollection stylusPoints =
            new(StylusPoints.Description, pointCount);

        //
        // copy the data from the floor of beginIndex to the ceiling
        //
        for (var i = 0; i < pointCount; i++)
        {
            Debug.Assert(sourceStylusPoints.Count > i + beginIndex);
            var stylusPoint = sourceStylusPoints[i + beginIndex];
            stylusPoints.Add(stylusPoint);
        }

        Debug.Assert(stylusPoints.Count == pointCount);

        //
        // at this point, the stroke has been reduced to one with n number of points
        // so we need to adjust the fIndices based on the new point data
        //
        // for example, in a stroke with 4 points:
        // 0, 1, 2, 3
        //
        // if the fIndexes passed 1.1 and 2.7
        // at this point beginIndex is 1 and endIndex is 3
        //
        // now that we've copied the stroke points 1, 2 and 3, we need to
        // adjust beginFIndex to .1 and endFIndex to 1.7
        //
        if (!DoubleUtil.AreClose(beginFIndex, StrokeFIndices.BeforeFirst)) beginFIndex -= beginIndex;
        if (!DoubleUtil.AreClose(endFIndex, StrokeFIndices.AfterLast)) endFIndex -= beginIndex;

        if (stylusPoints.Count > 1)
        {
            var begPoint = (Point)stylusPoints[0];
            var endPoint = (Point)stylusPoints[^1];

            // Adjust the last point to fragment.EndFIndex.
            if (!DoubleUtil.AreClose(endFIndex, StrokeFIndices.AfterLast) && !DoubleUtil.AreClose(endIndex, endFIndex))
            {
                //
                // for 1.7, we need to get .3, because that is the distance
                // we need to back up between the third point and the second
                //
                // so this would be .3 = 2 - 1.7
                var ceiling = Math.Ceiling(endFIndex);
                var fraction = ceiling - endFIndex;

                endPoint = GetIntermediatePoint(stylusPoints[^1],
                    stylusPoints[^2],
                    fraction);
            }

            // Adjust the first point to fragment.BeginFIndex.
            if (!DoubleUtil.AreClose(beginFIndex, StrokeFIndices.BeforeFirst) &&
                !DoubleUtil.AreClose(beginIndex, beginFIndex))
                begPoint = GetIntermediatePoint(stylusPoints[0],
                    stylusPoints[1],
                    beginFIndex);

            //
            // now set the end points
            //
            var tempEnd = stylusPoints[^1];
            tempEnd.X = endPoint.X;
            tempEnd.Y = endPoint.Y;
            stylusPoints[^1] = tempEnd;

            var tempBegin = stylusPoints[0];
            tempBegin.X = begPoint.X;
            tempBegin.Y = begPoint.Y;
            stylusPoints[0] = tempBegin;
        }

        Stroke stroke = null;
        try
        {
            //
            // set a flag that tells clone not to clone the StylusPoints
            // we do this in a try finally so we alway reset our state
            // even if Clone (which is virtual) throws
            //
            _cloneStylusPoints = false;
            stroke = Clone();
            if (stroke.DrawingAttributes.FitToCurve)
                //
                // we're using the beziered points for the new data,
                // FitToCurve needs to be false to prevent re-bezier.
                //
                stroke.DrawingAttributes.FitToCurve = false;

            //this will reset the cachedGeometry and cachedBounds
            stroke.StylusPoints = stylusPoints;
        }
        finally
        {
            _cloneStylusPoints = true;
        }

        return stroke;
    }

    private Point GetIntermediatePoint(StylusPoint p1, StylusPoint p2, double findex)
    {
        var xDistance = p2.X - p1.X;
        var yDistance = p2.Y - p1.Y;

        var xFDistance = xDistance * findex;
        var yFDistance = yDistance * findex;

        return new Point(p1.X + xFDistance, p1.Y + yFDistance);
    }


    private void DrawingAttributes_Changed(object sender, PropertyDataChangedEventArgs e)
    {
        // set Geometry flag to be dirty if the DA change will cause change in geometry
        if (DrawingAttributes.IsGeometricalDaGuid(e.PropertyGuid))
        {
            _cachedGeometry = null;
            // Set the cached bounds to empty, which will force a re-calculation of the _cachedBounds upon next GetBounds call.
            _cachedBounds = Rect.Empty;
        }

        OnDrawingAttributesChanged(e);
        if (!_delayRaiseInvalidated)
            //when Stroke.Transform(Matrix, bool) is called, we don't raise invalidated from 
            //here, but rather from the Stroke.Transform method.
            OnInvalidated(EventArgs.Empty);
    }

    private void StylusPoints_Changed(object sender, EventArgs e)
    {
        _cachedGeometry = null;
        _cachedBounds = Rect.Empty;

        OnStylusPointsChanged(EventArgs.Empty);
        if (!_delayRaiseInvalidated)
            //when Stroke.Transform(Matrix, bool) is called, we don't raise invalidated from 
            //here, but rather from the Stroke.Transform method.
            OnInvalidated(EventArgs.Empty);
    }

    private void StylusPoints_CountGoingToZero(object sender, CancelEventArgs e)
    {
        e.Cancel = true;
        //StylusPoints will raise the exception
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }


#if DEBUG
    private void AssertSortedNoOverlap(StrokeFIndices[] fragments)
    {
        if (fragments.Length == 0) return;
        if (fragments.Length == 1)
        {
            Debug.Assert(IsValidStrokeFIndices(fragments[0]));
            return;
        }

        var current = StrokeFIndices.BeforeFirst;
        for (var x = 0; x < fragments.Length; x++)
        {
            if (fragments[x].BeginFIndex <= current)
                //
                // when x == 0, we're just starting, any value is valid
                //
                Debug.Assert(x == 0);
            current = fragments[x].BeginFIndex;
            Debug.Assert(IsValidStrokeFIndices(fragments[x]) && fragments[x].EndFIndex > current);
            current = fragments[x].EndFIndex;
        }
    }

    private bool IsValidStrokeFIndices(StrokeFIndices findex)
    {
        return !double.IsNaN(findex.BeginFIndex) && !double.IsNaN(findex.EndFIndex) &&
               findex.BeginFIndex < findex.EndFIndex;
    }

#endif
}

//internal helper to determine if a matix contains invalid values
internal static class MatrixHelper
{
    //returns true if any member is NaN
    internal static bool ContainsNaN(Matrix matrix)
    {
        if (double.IsNaN(matrix.M11) ||
            double.IsNaN(matrix.M12) ||
            double.IsNaN(matrix.M21) ||
            double.IsNaN(matrix.M22) ||
            double.IsNaN(matrix.OffsetX) ||
            double.IsNaN(matrix.OffsetY))
            return true;
        return false;
    }

    //returns true if any member is negative or positive infinity
    internal static bool ContainsInfinity(Matrix matrix)
    {
        if (double.IsInfinity(matrix.M11) ||
            double.IsInfinity(matrix.M12) ||
            double.IsInfinity(matrix.M21) ||
            double.IsInfinity(matrix.M22) ||
            double.IsInfinity(matrix.OffsetX) ||
            double.IsInfinity(matrix.OffsetY))
            return true;
        return false;
    }
}

internal static class IEnumerablePointHelper
{
    internal static int GetCount(IEnumerable<Point> ienum)
    {
        Debug.Assert(ienum != null);
        if (ienum is ICollection<Point> icol) return icol.Count;
        var count = 0;
        foreach (var point in ienum) count++;
        return count;
    }

    internal static Point[] GetPointArray(IEnumerable<Point> ienum)
    {
        Debug.Assert(ienum != null);
        if (ienum is Point[] points) return points;

        //
        // fall back to creating an array
        //
        points = new Point[GetCount(ienum)];
        var index = 0;
        foreach (var point in ienum) points[index++] = point;
        return points;
    }
}