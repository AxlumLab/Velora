// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Declaration of the GeneralTransform3DTo2D class.

namespace System.Windows.Media.Media3D;

public class GeneralTransform3DTo2D : Freezable
{
    private Matrix3D _projectionTransform;
    private GeneralTransform _transformBetween2D;

    internal GeneralTransform3DTo2D()
    {
        _transformBetween2D = null;
    }

    internal GeneralTransform3DTo2D(Matrix3D projectionTransform, GeneralTransform transformBetween2D)
    {
        _projectionTransform = projectionTransform;
        _transformBetween2D = (GeneralTransform)transformBetween2D.GetAsFrozen();
    }

    public bool TryTransform(Point3D inPoint, out Point result)
    {
        var success = false;
        result = new Point();

        // project the point
        var projectedPoint = _projectionTransform.Transform(inPoint);

        if (_transformBetween2D != null)
        {
            result = _transformBetween2D.Transform(new Point(projectedPoint.X, projectedPoint.Y));
            success = true;
        }

        return success;
    }

    public Point Transform(Point3D point)
    {
        if (!TryTransform(point, out var transformedPoint))
            throw new InvalidOperationException(SR.Format(SR.GeneralTransform_TransformFailed, null));

        return transformedPoint;
    }

    public Rect TransformBounds(Rect3D rect3D)
    {
        if (_transformBetween2D != null)
            return _transformBetween2D.TransformBounds(MILUtilities.ProjectBounds(ref _projectionTransform,
                ref rect3D));

        return Rect.Empty;
    }

    protected override Freezable CreateInstanceCore()
    {
        return new GeneralTransform3DTo2D();
    }


    protected override void CloneCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform3DTo2D)sourceFreezable;
        base.CloneCore(sourceFreezable);
        CopyCommon(transform);
    }


    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform3DTo2D)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);
        CopyCommon(transform);
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform3DTo2D)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);
        CopyCommon(transform);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var transform = (GeneralTransform3DTo2D)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyCommon(transform);
    }

    private void CopyCommon(GeneralTransform3DTo2D transform)
    {
        _projectionTransform = transform._projectionTransform;
        _transformBetween2D = transform._transformBetween2D;
    }
}