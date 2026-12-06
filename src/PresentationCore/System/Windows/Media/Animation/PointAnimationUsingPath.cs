// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Animation;

public class PointAnimationUsingPath : PointAnimationBase
{
    public static readonly DependencyProperty PathGeometryProperty =
        DependencyProperty.Register(
            "PathGeometry",
            typeof(PathGeometry),
            typeof(PointAnimationUsingPath),
            new PropertyMetadata(
                (PathGeometry)null));

    private Vector _accumulatingVector;

    private bool _isValid;

    public PathGeometry PathGeometry
    {
        get => (PathGeometry)GetValue(PathGeometryProperty);
        set => SetValue(PathGeometryProperty, value);
    }

    public bool IsAdditive
    {
        get => (bool)GetValue(IsAdditiveProperty);
        set => SetValue(IsAdditiveProperty, value);
    }

    public bool IsCumulative
    {
        get => (bool)GetValue(IsCumulativeProperty);
        set => SetValue(IsCumulativeProperty, value);
    }


    public new PointAnimationUsingPath Clone()
    {
        return (PointAnimationUsingPath)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new PointAnimationUsingPath();
    }

    protected override void OnChanged()
    {
        _isValid = false;

        base.OnChanged();
    }


    protected override Point GetCurrentValueCore(Point defaultOriginValue, Point defaultDestinationValue,
        AnimationClock animationClock)
    {
        Debug.Assert(animationClock.CurrentState != ClockState.Stopped);

        var pathGeometry = PathGeometry;

        if (pathGeometry == null) return defaultDestinationValue;

        if (!_isValid) Validate();


        pathGeometry.GetPointAtFractionLength(animationClock.CurrentProgress.Value, out var pathPoint,
            out var pathTangent);

        var currentRepeat = (double)(animationClock.CurrentIteration - 1);

        if (IsCumulative
            && currentRepeat > 0)
            pathPoint += _accumulatingVector * currentRepeat;

        if (IsAdditive) return defaultOriginValue + (Vector)pathPoint;

        return pathPoint;
    }


    private void Validate()
    {
        Debug.Assert(!_isValid);

        if (IsCumulative)
        {
            var pathGeometry = PathGeometry;

            // Get values at the beginning of the path.
            pathGeometry.GetPointAtFractionLength(0.0, out var startPoint, out var startTangent);

            // Get values at the end of the path.
            pathGeometry.GetPointAtFractionLength(1.0, out var endPoint, out var endTangent);

            _accumulatingVector.X = endPoint.X - startPoint.X;
            _accumulatingVector.Y = endPoint.Y - startPoint.Y;
        }

        _isValid = true;
    }
}