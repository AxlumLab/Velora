// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: Adorner for column resize.
// 

using System.Windows.Media;

namespace System.Windows.Documents.Internal;

internal class ColumnResizeAdorner : Adorner
{
    private readonly Pen _pen;

    // Cached adornerlayer
    private AdornerLayer _adornerLayer;

    // height
    private double _height;

    // top position
    private double _top;


    // x position
    private double _x;


    internal ColumnResizeAdorner(UIElement scope) : base(scope)
    {
        Debug.Assert(scope != null);

        // position
        _pen = new Pen(new SolidColorBrush(Colors.LightSlateGray), 2.0);

        _x = double.NaN;
        _top = double.NaN;
        _height = double.NaN;
    }


    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        GeneralTransformGroup group;
        TranslateTransform translation;

        group = new GeneralTransformGroup();
        translation = new TranslateTransform(_x, _top);

        group.Children.Add(translation);

        if (transform != null) group.Children.Add(transform);

        return group;
    }


    protected override void OnRender(DrawingContext drawingContext)
    {
        // Render as a 2 pixel wide rect, one pixel in each bordering char bounding box.

        drawingContext.DrawLine(_pen, new Point(0, 0),
            new Point(0, _height));
    }


    internal void Update(double newX)
    {
        if (_x != newX)
        {
            _x = newX;
            AdornerLayer adornerLayer;

            adornerLayer = VisualTreeHelper.GetParent(this) as AdornerLayer;
            if (adornerLayer != null)
            {
                // It may be null when TextBox is detached from a tree
                adornerLayer.Update(AdornedElement);
                adornerLayer.InvalidateVisual();
            }
        }
    }

    internal void Initialize(UIElement renderScope, double xPos, double yPos, double height)
    {
        Debug.Assert(_adornerLayer == null, "Attempt to overwrite existing AdornerLayer!");

        _adornerLayer = AdornerLayer.GetAdornerLayer(renderScope);

        _adornerLayer?.Add(this);

        _x = xPos;
        _top = yPos;
        _height = height;
    }

    internal void Uninitialize()
    {
        _adornerLayer?.Remove(this);
        _adornerLayer = null;
    }
}