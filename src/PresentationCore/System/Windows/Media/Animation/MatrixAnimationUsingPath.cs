// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Animation;

public class MatrixAnimationUsingPath : MatrixAnimationBase
{
    public static readonly DependencyProperty DoesRotateWithTangentProperty =
        DependencyProperty.Register(
            "DoesRotateWithTangent",
            typeof(bool),
            typeof(MatrixAnimationUsingPath),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsAngleCumulativeProperty =
        DependencyProperty.Register(
            "IsAngleCumulative",
            typeof(bool),
            typeof(MatrixAnimationUsingPath),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsOffsetCumulativeProperty =
        DependencyProperty.Register(
            "IsOffsetCumulative",
            typeof(bool),
            typeof(MatrixAnimationUsingPath),
            new PropertyMetadata(false));

    public static readonly DependencyProperty PathGeometryProperty =
        DependencyProperty.Register(
            "PathGeometry",
            typeof(PathGeometry),
            typeof(MatrixAnimationUsingPath),
            new PropertyMetadata(
                (PathGeometry)null));

    private double _accumulatingAngle;

    private Vector _accumulatingOffset;

    private bool _isValid;

    public bool DoesRotateWithTangent
    {
        get => (bool)GetValue(DoesRotateWithTangentProperty);
        set => SetValue(DoesRotateWithTangentProperty, value);
    }

    public bool IsAdditive
    {
        get => (bool)GetValue(IsAdditiveProperty);
        set => SetValue(IsAdditiveProperty, value);
    }

    public bool IsAngleCumulative
    {
        get => (bool)GetValue(IsAngleCumulativeProperty);
        set => SetValue(IsAngleCumulativeProperty, value);
    }

    public bool IsOffsetCumulative
    {
        get => (bool)GetValue(IsOffsetCumulativeProperty);
        set => SetValue(IsOffsetCumulativeProperty, value);
    }

    public PathGeometry PathGeometry
    {
        get => (PathGeometry)GetValue(PathGeometryProperty);
        set => SetValue(PathGeometryProperty, value);
    }


    public new MatrixAnimationUsingPath Clone()
    {
        return (MatrixAnimationUsingPath)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new MatrixAnimationUsingPath();
    }

    protected override void OnChanged()
    {
        _isValid = false;

        base.OnChanged();
    }


    protected override Matrix GetCurrentValueCore(Matrix defaultOriginValue, Matrix defaultDestinationValue,
        AnimationClock animationClock)
    {
        Debug.Assert(animationClock.CurrentState != ClockState.Stopped);

        var pathGeometry = PathGeometry;

        if (pathGeometry == null) return defaultDestinationValue;

        if (!_isValid) Validate();


        pathGeometry.GetPointAtFractionLength(animationClock.CurrentProgress.Value, out var pathPoint,
            out var pathTangent);

        var angle = 0.0;

        if (DoesRotateWithTangent)
            angle = DoubleAnimationUsingPath.CalculateAngleFromTangentVector(pathTangent.X, pathTangent.Y);

        Matrix matrix = new();

        var currentRepeat = (double)(animationClock.CurrentIteration - 1);

        if (currentRepeat > 0)
        {
            if (IsOffsetCumulative) pathPoint += _accumulatingOffset * currentRepeat;

            if (DoesRotateWithTangent
                && IsAngleCumulative)
                angle += _accumulatingAngle * currentRepeat;
        }

        matrix.Rotate(angle);
        matrix.Translate(pathPoint.X, pathPoint.Y);

        if (IsAdditive) return Matrix.Multiply(matrix, defaultOriginValue);

        return matrix;
    }


    private void Validate()
    {
        Debug.Assert(!_isValid);

        if (IsOffsetCumulative
            || IsAngleCumulative)
        {
            var pathGeometry = PathGeometry;

            // Get values at the beginning of the path.
            pathGeometry.GetPointAtFractionLength(0.0, out var startPoint, out var startTangent);

            // Get values at the end of the path.
            pathGeometry.GetPointAtFractionLength(1.0, out var endPoint, out var endTangent);

            // Calculate difference.
            _accumulatingAngle = DoubleAnimationUsingPath.CalculateAngleFromTangentVector(endTangent.X, endTangent.Y)
                                 - DoubleAnimationUsingPath.CalculateAngleFromTangentVector(startTangent.X,
                                     startTangent.Y);

            _accumulatingOffset.X = endPoint.X - startPoint.X;
            _accumulatingOffset.Y = endPoint.Y - startPoint.Y;
        }

        _isValid = true;
    }
}