// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D transform implementation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string    
public abstract partial class Transform3D : GeneralTransform3D
{
    private static Transform3D s_identity;


    // Prevent 3rd parties from extending this abstract base class.
    internal Transform3D()
    {
    }

    public override GeneralTransform3D Inverse
    {
        get
        {
            ReadPreamble();

            var matrix = Value;

            if (!matrix.HasInverse) return null;

            matrix.Invert();
            return new MatrixTransform3D(matrix);
        }
    }

    internal override Transform3D AffineTransform => this;


    public static Transform3D Identity
    {
        get
        {
            // Make sure identity matrix is initialized.
            if (s_identity == null)
            {
                MatrixTransform3D identity = new();
                identity.Freeze();
                s_identity = identity;
            }

            return s_identity;
        }
    }

    public abstract bool IsAffine { get; }


    public abstract Matrix3D Value { get; }


    public new Point3D Transform(Point3D point)
    {
        // this function is included due to forward compatability reasons            
        return base.Transform(point);
    }


    public Vector3D Transform(Vector3D vector)
    {
        return Value.Transform(vector);
    }

    public Point4D Transform(Point4D point)
    {
        return Value.Transform(point);
    }

    public void Transform(Point3D[] points)
    {
        Value.Transform(points);
    }

    public void Transform(Vector3D[] vectors)
    {
        Value.Transform(vectors);
    }

    public void Transform(Point4D[] points)
    {
        Value.Transform(points);
    }

    public override bool TryTransform(Point3D inPoint, out Point3D result)
    {
        result = Value.Transform(inPoint);
        return true;
    }

    public override Rect3D TransformBounds(Rect3D rect)
    {
        return M3DUtil.ComputeTransformedAxisAlignedBoundingBox(ref rect, this);
    }


    internal abstract void Append(ref Matrix3D matrix);
}