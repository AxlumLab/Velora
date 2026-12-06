// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Implementation of Polygon shape element.
//


using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Shapes;

public sealed class Polygon : Shape
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        "Points", typeof(PointCollection), typeof(Polygon),
        new FrameworkPropertyMetadata(new FreezableDefaultValueFactory(PointCollection.Empty),
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillRuleProperty = DependencyProperty.Register(
        "FillRule",
        typeof(FillRule),
        typeof(Polygon),
        new FrameworkPropertyMetadata(
            FillRule.EvenOdd,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        Media.ValidateEnums.IsFillRuleValid
    );


    private Geometry _polygonGeometry;

    public PointCollection Points
    {
        get => (PointCollection)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public FillRule FillRule
    {
        get => (FillRule)GetValue(FillRuleProperty);
        set => SetValue(FillRuleProperty, value);
    }


    protected override Geometry DefiningGeometry => _polygonGeometry;


    internal override void CacheDefiningGeometry()
    {
        var pointCollection = Points;
        PathFigure pathFigure = new();

        // Are we degenerate?
        // Yes, if we don't have data
        if (pointCollection == null)
        {
            _polygonGeometry = Geometry.Empty;
            return;
        }

        // Create the polygon PathGeometry
        // ISSUE-rajatg-07/11/2003 - Bug 859068
        // The constructor for PathFigure that takes a PointCollection is internal in the Core
        // so the below causes an A/V. Consider making it public.
        if (pointCollection.Count > 0)
        {
            pathFigure.StartPoint = pointCollection[0];

            if (pointCollection.Count > 1)
            {
                var array = new Point[pointCollection.Count - 1];

                for (var i = 1; i < pointCollection.Count; i++) array[i - 1] = pointCollection[i];

                pathFigure.Segments.Add(new PolyLineSegment(array, true));
            }

            pathFigure.IsClosed = true;
        }

        PathGeometry polygonGeometry = new();
        polygonGeometry.Figures.Add(pathFigure);

        // Set FillRule
        polygonGeometry.FillRule = FillRule;

        _polygonGeometry = polygonGeometry;
    }
}