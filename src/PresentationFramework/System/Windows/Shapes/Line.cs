// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Implementation of Line shape element.
//

using System.ComponentModel;
using System.Windows.Media;

namespace System.Windows.Shapes;

public sealed class Line : Shape
{
    public static readonly DependencyProperty X1Property =
        DependencyProperty.Register("X1", typeof(double), typeof(Line),
            new FrameworkPropertyMetadata(0d,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsDoubleFinite);

    public static readonly DependencyProperty Y1Property =
        DependencyProperty.Register("Y1", typeof(double), typeof(Line),
            new FrameworkPropertyMetadata(0d,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsDoubleFinite);

    public static readonly DependencyProperty X2Property =
        DependencyProperty.Register("X2", typeof(double), typeof(Line),
            new FrameworkPropertyMetadata(0d,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsDoubleFinite);

    public static readonly DependencyProperty Y2Property =
        DependencyProperty.Register("Y2", typeof(double), typeof(Line),
            new FrameworkPropertyMetadata(0d,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsDoubleFinite);


    private LineGeometry _lineGeometry;

    [TypeConverter(typeof(LengthConverter))]
    public double X1
    {
        get => (double)GetValue(X1Property);
        set => SetValue(X1Property, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double Y1
    {
        get => (double)GetValue(Y1Property);
        set => SetValue(Y1Property, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double X2
    {
        get => (double)GetValue(X2Property);
        set => SetValue(X2Property, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double Y2
    {
        get => (double)GetValue(Y2Property);
        set => SetValue(Y2Property, value);
    }


    protected override Geometry DefiningGeometry => _lineGeometry;


    internal override void CacheDefiningGeometry()
    {
        Point point1 = new(X1, Y1);
        Point point2 = new(X2, Y2);

        // Create the Line geometry
        _lineGeometry = new LineGeometry(point1, point2);
    }
}