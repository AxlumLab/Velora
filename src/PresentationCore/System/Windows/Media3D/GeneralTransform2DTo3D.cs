// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Declaration of the GeneralTransform2DTo3D class.

namespace System.Windows.Media.Media3D;

public class GeneralTransform2DTo3D : Freezable
{
    private Rect _childBounds;

    private Point3DCollection _positions;
    private PointCollection _textureCoords;

    private GeneralTransform _transform2D;
    private GeneralTransform3D _transform3D;
    private Int32Collection _triIndices;

    internal GeneralTransform2DTo3D()
    {
    }

    internal GeneralTransform2DTo3D(GeneralTransform transform2D,
        Viewport2DVisual3D containingVisual3D,
        GeneralTransform3D transform3D)
    {
        var child = containingVisual3D.Visual;

        Debug.Assert(child != null, "Going from 2D to 3D containingVisual3D.Visual should not be null");

        _transform3D = (GeneralTransform3D)transform3D.GetCurrentValueAsFrozen();

        // we also need to go one more level up to handle a transform being placed
        // on the Viewport2DVisual3D's child
        GeneralTransformGroup transformGroup = new();
        transformGroup.Children.Add((GeneralTransform)transform2D.GetCurrentValueAsFrozen());
        transformGroup.Children.Add((GeneralTransform)child.TransformToOuterSpace().GetCurrentValueAsFrozen());
        transformGroup.Freeze();
        _transform2D = transformGroup;

        _positions = containingVisual3D.InternalPositionsCache;
        _textureCoords = containingVisual3D.InternalTextureCoordinatesCache;
        _triIndices = containingVisual3D.InternalTriangleIndicesCache;

        _childBounds = child.CalculateSubgraphRenderBoundsOuterSpace();
    }

    public bool TryTransform(Point inPoint, out Point3D result)
    {
        // assign this now so that we can return false if needed
        result = new Point3D();

        if (!_transform2D.TryTransform(inPoint, out var final2DPoint)) return false;

        var texCoord = Viewport2DVisual3D.VisualCoordsToTextureCoords(final2DPoint, _childBounds);

        // need to walk the texture coordinates on the Viewport2DVisual3D
        // and look for where this point intersects one of them
        if (!Viewport2DVisual3D.Get3DPointFor2DCoordinate(texCoord,
                out var coordPoint,
                _positions,
                _textureCoords,
                _triIndices))
            return false;

        if (!_transform3D.TryTransform(coordPoint, out result)) return false;

        return true;
    }

    public Point3D Transform(Point point)
    {
        if (!TryTransform(point, out var transformedPoint))
            throw new InvalidOperationException(SR.Format(SR.GeneralTransform_TransformFailed, null));

        return transformedPoint;
    }

    protected override Freezable CreateInstanceCore()
    {
        return new GeneralTransform2DTo3D();
    }


    protected override void CloneCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform2DTo3D)sourceFreezable;
        base.CloneCore(sourceFreezable);
        CopyCommon(transform);
    }


    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform2DTo3D)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);
        CopyCommon(transform);
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform2DTo3D)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);
        CopyCommon(transform);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform2DTo3D)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyCommon(transform);
    }

    private void CopyCommon(GeneralTransform2DTo3D transform)
    {
        _transform2D = transform._transform2D;
        _transform3D = transform._transform3D;
        _positions = transform._positions;
        _textureCoords = transform._textureCoords;
        _triIndices = transform._triIndices;
        _childBounds = transform._childBounds;
    }
}