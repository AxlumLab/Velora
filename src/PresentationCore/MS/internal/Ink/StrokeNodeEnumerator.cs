// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

namespace MS.Internal.Ink;

internal class StrokeNodeIterator
{
    private readonly StrokeNodeOperations _operations;
    private readonly StylusPointCollection _stylusPoints;

    private readonly bool _usePressure;

    internal StrokeNodeIterator(StylusShape nodeShape)
        : this(null, //stylusPoints
            StrokeNodeOperations.CreateInstance(nodeShape),
            false) //usePressure)
    {
    }

    internal StrokeNodeIterator(DrawingAttributes drawingAttributes)
        : this(null, //stylusPoints
            StrokeNodeOperations.CreateInstance(drawingAttributes?.StylusShape),
            drawingAttributes == null ? false : !drawingAttributes.IgnorePressure) //usePressure
    {
    }

    internal StrokeNodeIterator(StylusPointCollection stylusPoints,
        StrokeNodeOperations operations,
        bool usePressure)
    {
        //Note, StylusPointCollection can be null
        _stylusPoints = stylusPoints;
        ArgumentNullException.ThrowIfNull(operations);
        _operations = operations;
        _usePressure = usePressure;
    }

    internal int Count
    {
        get
        {
            if (_stylusPoints == null) return 0;
            return _stylusPoints.Count;
        }
    }

    internal StrokeNode this[int index] => this[index, index == 0 ? -1 : index - 1];

    internal StrokeNode this[int index, int previousIndex]
    {
        get
        {
            if (_stylusPoints == null || index < 0 || index >= _stylusPoints.Count || previousIndex < -1 ||
                previousIndex >= index) throw new IndexOutOfRangeException();

            var stylusPoint = _stylusPoints[index];
            var previousStylusPoint = previousIndex == -1 ? new StylusPoint() : _stylusPoints[previousIndex];
            var pressureFactor = 1.0f;
            var previousPressureFactor = 1.0f;
            if (_usePressure)
            {
                pressureFactor = GetNormalizedPressureFactor(stylusPoint.PressureFactor);
                previousPressureFactor = GetNormalizedPressureFactor(previousStylusPoint.PressureFactor);
            }

            StrokeNodeData nodeData = new((Point)stylusPoint, pressureFactor);
            var lastNodeData = StrokeNodeData.Empty;
            if (previousIndex != -1)
                lastNodeData = new StrokeNodeData((Point)previousStylusPoint, previousPressureFactor);

            //we use previousIndex+1 because index can skip ahead
            return new StrokeNode(_operations, previousIndex + 1, nodeData, lastNodeData,
                index == _stylusPoints.Count - 1);
        }
    }

    internal static StrokeNodeIterator GetIterator(Stroke stroke, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        ArgumentNullException.ThrowIfNull(drawingAttributes);

        var stylusPoints =
            drawingAttributes.FitToCurve ? stroke.GetBezierStylusPoints() : stroke.StylusPoints;

        return GetIterator(stylusPoints, drawingAttributes);
    }

    internal static StrokeNodeIterator GetIterator(StylusPointCollection stylusPoints,
        DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        ArgumentNullException.ThrowIfNull(drawingAttributes);

        var operations =
            StrokeNodeOperations.CreateInstance(drawingAttributes.StylusShape);

        var usePressure = !drawingAttributes.IgnorePressure;

        return new StrokeNodeIterator(stylusPoints, operations, usePressure);
    }


    private static float GetNormalizedPressureFactor(float stylusPointPressureFactor)
    {
        //
        // create a compatible pressure value that maps 0-1 to 0.25 - 1.75
        //
        return 1.5f * stylusPointPressureFactor + 0.25f;
    }

    internal StrokeNodeIterator GetIteratorForNextSegment(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);

        if (_stylusPoints != null && _stylusPoints.Count > 0 && stylusPoints.Count > 0)
        {
            //insert the previous last point, but we need insert a compatible
            //previous point.  The easiest way to do this is to clone a point
            //(since StylusPoint is a struct, we get get one out to get a copy
            var sp = stylusPoints[0];
            var lastStylusPoint = _stylusPoints[^1];
            sp.X = lastStylusPoint.X;
            sp.Y = lastStylusPoint.Y;
            sp.PressureFactor = lastStylusPoint.PressureFactor;
            stylusPoints.Insert(0, sp);
        }

        return new StrokeNodeIterator(stylusPoints,
            _operations,
            _usePressure);
    }

    internal StrokeNodeIterator GetIteratorForNextSegment(Point[] points)
    {
        ArgumentNullException.ThrowIfNull(points);
        StylusPointCollection newStylusPoints = new(points);
        if (_stylusPoints != null && _stylusPoints.Count > 0)
            //insert the previous last point
            newStylusPoints.Insert(0, _stylusPoints[^1]);

        return new StrokeNodeIterator(newStylusPoints,
            _operations,
            _usePressure);
    }
}