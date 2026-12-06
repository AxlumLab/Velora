// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Media3D;

public abstract partial class ProjectionCamera : Camera
{
    internal const double c_NearPlaneDistance = 0.125;
    internal const double c_FarPlaneDistance = double.PositiveInfinity;


    public static readonly DependencyProperty NearPlaneDistanceProperty;
    public static readonly DependencyProperty FarPlaneDistanceProperty;
    public static readonly DependencyProperty PositionProperty;
    public static readonly DependencyProperty LookDirectionProperty;
    public static readonly DependencyProperty UpDirectionProperty;
    internal static Point3D s_Position = new();
    internal static Vector3D s_LookDirection = new(0, 0, -1);
    internal static Vector3D s_UpDirection = new(0, 1, 0);


    static ProjectionCamera()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(ProjectionCamera);
        NearPlaneDistanceProperty =
            RegisterProperty("NearPlaneDistance",
                typeof(double),
                typeofThis,
                0.125,
                NearPlaneDistancePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        FarPlaneDistanceProperty =
            RegisterProperty("FarPlaneDistance",
                typeof(double),
                typeofThis,
                double.PositiveInfinity,
                FarPlaneDistancePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        PositionProperty =
            RegisterProperty("Position",
                typeof(Point3D),
                typeofThis,
                new Point3D(),
                PositionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        LookDirectionProperty =
            RegisterProperty("LookDirection",
                typeof(Vector3D),
                typeofThis,
                new Vector3D(0, 0, -1),
                LookDirectionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        UpDirectionProperty =
            RegisterProperty("UpDirection",
                typeof(Vector3D),
                typeofThis,
                new Vector3D(0, 1, 0),
                UpDirectionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double NearPlaneDistance
    {
        get => (double)GetValue(NearPlaneDistanceProperty);
        set => SetValueInternal(NearPlaneDistanceProperty, value);
    }

    public double FarPlaneDistance
    {
        get => (double)GetValue(FarPlaneDistanceProperty);
        set => SetValueInternal(FarPlaneDistanceProperty, value);
    }

    public Point3D Position
    {
        get => (Point3D)GetValue(PositionProperty);
        set => SetValueInternal(PositionProperty, value);
    }

    public Vector3D LookDirection
    {
        get => (Vector3D)GetValue(LookDirectionProperty);
        set => SetValueInternal(LookDirectionProperty, value);
    }

    public Vector3D UpDirection
    {
        get => (Vector3D)GetValue(UpDirectionProperty);
        set => SetValueInternal(UpDirectionProperty, value);
    }


    public new ProjectionCamera Clone()
    {
        return (ProjectionCamera)base.Clone();
    }

    public new ProjectionCamera CloneCurrentValue()
    {
        return (ProjectionCamera)base.CloneCurrentValue();
    }


    private static void NearPlaneDistancePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ProjectionCamera)d;


        target.PropertyChanged(NearPlaneDistanceProperty);
    }

    private static void FarPlaneDistancePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ProjectionCamera)d;


        target.PropertyChanged(FarPlaneDistanceProperty);
    }

    private static void PositionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ProjectionCamera)d;


        target.PropertyChanged(PositionProperty);
    }

    private static void LookDirectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ProjectionCamera)d;


        target.PropertyChanged(LookDirectionProperty);
    }

    private static void UpDirectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ProjectionCamera)d;


        target.PropertyChanged(UpDirectionProperty);
    }
}