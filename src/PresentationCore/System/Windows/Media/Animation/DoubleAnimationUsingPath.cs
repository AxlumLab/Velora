// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Animation;

public class DoubleAnimationUsingPath : DoubleAnimationBase
{
    public static readonly DependencyProperty PathGeometryProperty =
        DependencyProperty.Register(
            "PathGeometry",
            typeof(PathGeometry),
            typeof(DoubleAnimationUsingPath),
            new PropertyMetadata(
                (PathGeometry)null));

    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            "Source",
            typeof(PathAnimationSource),
            typeof(DoubleAnimationUsingPath),
            new PropertyMetadata(PathAnimationSource.X));

    private double _accumulatingValue;

    private bool _isValid;

    public PathGeometry PathGeometry
    {
        get => (PathGeometry)GetValue(PathGeometryProperty);
        set => SetValue(PathGeometryProperty, value);
    }

    public PathAnimationSource Source
    {
        get => (PathAnimationSource)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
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


    public new DoubleAnimationUsingPath Clone()
    {
        return (DoubleAnimationUsingPath)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new DoubleAnimationUsingPath();
    }

    protected override void OnChanged()
    {
        _isValid = false;

        base.OnChanged();
    }


    protected override double GetCurrentValueCore(double defaultOriginValue, double defaultDestinationValue,
        AnimationClock animationClock)
    {
        Debug.Assert(animationClock.CurrentState != ClockState.Stopped);

        var pathGeometry = PathGeometry;

        if (pathGeometry == null) return defaultDestinationValue;

        if (!_isValid) Validate();

        var pathValue = 0.0;

        pathGeometry.GetPointAtFractionLength(animationClock.CurrentProgress.Value, out var pathPoint,
            out var pathTangent);

        switch (Source)
        {
            case PathAnimationSource.Angle:
                pathValue = CalculateAngleFromTangentVector(pathTangent.X, pathTangent.Y);
                break;

            case PathAnimationSource.X:
                pathValue = pathPoint.X;
                break;

            case PathAnimationSource.Y:
                pathValue = pathPoint.Y;
                break;
        }

        var currentRepeat = (double)(animationClock.CurrentIteration - 1);

        if (IsCumulative
            && currentRepeat > 0)
            pathValue += _accumulatingValue * currentRepeat;

        if (IsAdditive) return defaultOriginValue + pathValue;

        return pathValue;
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

            switch (Source)
            {
                case PathAnimationSource.Angle:
                    _accumulatingValue = CalculateAngleFromTangentVector(endTangent.X, endTangent.Y)
                                         - CalculateAngleFromTangentVector(startTangent.X, startTangent.Y);
                    break;

                case PathAnimationSource.X:
                    _accumulatingValue = endPoint.X - startPoint.X;
                    break;

                case PathAnimationSource.Y:
                    _accumulatingValue = endPoint.Y - startPoint.Y;
                    break;
            }
        }

        _isValid = true;
    }

    internal static double CalculateAngleFromTangentVector(double x, double y)
    {
        var angle = Math.Acos(x) * (180.0 / Math.PI);

        if (y < 0.0) angle = 360 - angle;

        return angle;
    }
}