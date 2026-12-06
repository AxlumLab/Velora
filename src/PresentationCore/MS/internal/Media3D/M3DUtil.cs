// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Collection of utility classes for the Media3D namespace.
//

using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MS.Internal.Media3D;

internal static class M3DUtil
{
    // Returns the interpolated 3D point from the given positions and barycentric
    // coordinate.
    //
    // NOTE: v0-v2 and barycentric are passed by ref for performance.  They are
    //       not modified.
    //
    internal static Point3D Interpolate(ref Point3D v0, ref Point3D v1, ref Point3D v2, ref Point barycentric)
    {
        var v = barycentric.X;
        var w = barycentric.Y;
        var u = 1 - v - w;

        return new Point3D(u * v0.X + v * v1.X + w * v2.X,
            u * v0.Y + v * v1.Y + w * v2.Y,
            u * v0.Z + v * v1.Z + w * v2.Z);
    }

    // Helper method for compiting the bounds of a set of points.  The given point
    // is added to the bounds of the given Rect3D.  The point/bounds are both passed
    // by reference for perf.  Only the bounds may be modified.
    private static void AddPointToBounds(ref Point3D point, ref Rect3D bounds)
    {
        Debug.Assert(!bounds.IsEmpty,
            "Caller should construct the Rect3D from the first point before calling this method.");

        if (point.X < bounds.X)
        {
            bounds.SizeX += bounds.X - point.X;
            bounds.X = point.X;
        }
        else if (point.X > bounds.X + bounds.SizeX)
        {
            bounds.SizeX = point.X - bounds.X;
        }

        if (point.Y < bounds.Y)
        {
            bounds.SizeY += bounds.Y - point.Y;
            bounds.Y = point.Y;
        }
        else if (point.Y > bounds.Y + bounds.SizeY)
        {
            bounds.SizeY = point.Y - bounds.Y;
        }

        if (point.Z < bounds.Z)
        {
            bounds.SizeZ += bounds.Z - point.Z;
            bounds.Z = point.Z;
        }
        else if (point.Z > bounds.Z + bounds.SizeZ)
        {
            bounds.SizeZ = point.Z - bounds.Z;
        }

#if NEVER
        // Because we do not store rectangles as TLRB (+ another dimension in 3D)
        // we need to compute SizeX/Y/Z which involves subtraction and introduces
        // cancelation so this assert isn't accurate.
        Debug.Assert(bounds.Contains(point),
            "Error detect - bounds did not contain point on exit.");
#endif
    }

    // Computes an axis aligned bounding box that contains the given set of points.
    internal static Rect3D ComputeAxisAlignedBoundingBox(Point3DCollection positions)
    {
        if (positions != null)
        {
            var points = positions._collection;

            if (points.Count != 0)
            {
                var p = points[0];
                Rect3D newBounds = new(p.X, p.Y, p.Z, 0, 0, 0);

                for (var i = 1; i < points.Count; i++)
                {
                    p = points[i];

                    AddPointToBounds(ref p, ref newBounds);
                }

                return newBounds;
            }
        }

        return Rect3D.Empty;
    }

    // Returns a new axis aligned bounding box that contains the old
    // bounding box post the given transformation.
    internal static Rect3D ComputeTransformedAxisAlignedBoundingBox( /* IN */ ref Rect3D originalBox,
        Transform3D transform)
    {
        if (transform == null || transform == Transform3D.Identity) return originalBox;

        var matrix = transform.Value;

        return ComputeTransformedAxisAlignedBoundingBox(ref originalBox, ref matrix);
    }

    // Returns a new axis aligned bounding box that contains the old
    // bounding box post the given transformation.
    internal static Rect3D ComputeTransformedAxisAlignedBoundingBox( /* IN */ ref Rect3D originalBox, /* IN */
        ref Matrix3D matrix)
    {
        if (originalBox.IsEmpty) return originalBox;

        if (matrix.IsAffine) return ComputeTransformedAxisAlignedBoundingBoxAffine(ref originalBox, ref matrix);

        return ComputeTransformedAxisAlignedBoundingBoxNonAffine(ref originalBox, ref matrix);
    }

    // CTAABB for an affine transforms
    internal static Rect3D ComputeTransformedAxisAlignedBoundingBoxAffine( /* IN */ ref Rect3D originalBox, /* IN */
        ref Matrix3D matrix)
    {
        Debug.Assert(matrix.IsAffine);

        // Based on Arvo's paper "Transforming Axis-Aligned Bounding Boxes" 
        // from the original Graphics Gems book. Specifically, this code
        // is based on Figure 1 which is for a box stored as min and
        // max points. Our bounding boxes are stored as a min point and
        // a diagonal so we'll convert when needed. Also, we have row
        // vectors.
        //
        // Mapping Arvo's variables to ours:
        // A - the untransformed box (originalBox) 
        // B - the transformed box (what we return at the end)
        // M - the rotation + scale (matrix.Mji)
        // T - the translation (matrix.Offset?)
        //
        // for i = 1 ... 3
        //     Bmin_i = Bmax_i = T_i
        //         for j = 1 ... 3
        //             a = M_ij * Amin_j
        //             b = M_ij * Amax_j
        //             Bmin_i += min(a, b)
        //             Bmax_i += max(a, b)
        //
        // Matrix3D doesn't have indexers because they're too slow so we'll
        // have to unroll the loops. A complete unroll of both loops was
        // found to be the fastest.

        var oldMaxX = originalBox.X + originalBox.SizeX;
        var oldMaxY = originalBox.Y + originalBox.SizeY;
        var oldMaxZ = originalBox.Z + originalBox.SizeZ;

        // i = 1 (X)
        var newMinX = matrix.OffsetX;
        var newMaxX = matrix.OffsetX;
        {
            // i = 1 (X), j = 1 (X)
            var a = matrix.M11 * originalBox.X;
            var b = matrix.M11 * oldMaxX;
            if (b > a)
            {
                newMinX += a;
                newMaxX += b;
            }
            else
            {
                newMinX += b;
                newMaxX += a;
            }

            // i = 1 (X), j = 2 (Y)
            a = matrix.M21 * originalBox.Y;
            b = matrix.M21 * oldMaxY;
            if (b > a)
            {
                newMinX += a;
                newMaxX += b;
            }
            else
            {
                newMinX += b;
                newMaxX += a;
            }

            // i = 1 (X), j = 3 (Z)
            a = matrix.M31 * originalBox.Z;
            b = matrix.M31 * oldMaxZ;
            if (b > a)
            {
                newMinX += a;
                newMaxX += b;
            }
            else
            {
                newMinX += b;
                newMaxX += a;
            }
        }

        // i = 2 (Y)
        var newMinY = matrix.OffsetY;
        var newMaxY = matrix.OffsetY;
        {
            // i = 2 (Y), j = 1 (X)
            var a = matrix.M12 * originalBox.X;
            var b = matrix.M12 * oldMaxX;
            if (b > a)
            {
                newMinY += a;
                newMaxY += b;
            }
            else
            {
                newMinY += b;
                newMaxY += a;
            }

            // i = 2 (Y), j = 2 (Y)
            a = matrix.M22 * originalBox.Y;
            b = matrix.M22 * oldMaxY;
            if (b > a)
            {
                newMinY += a;
                newMaxY += b;
            }
            else
            {
                newMinY += b;
                newMaxY += a;
            }

            // i = 2 (Y), j = 3 (Z)
            a = matrix.M32 * originalBox.Z;
            b = matrix.M32 * oldMaxZ;
            if (b > a)
            {
                newMinY += a;
                newMaxY += b;
            }
            else
            {
                newMinY += b;
                newMaxY += a;
            }
        }

        // i = 3 (Z)
        var newMinZ = matrix.OffsetZ;
        var newMaxZ = matrix.OffsetZ;
        {
            // i = 3 (Z), j = 1 (X)
            var a = matrix.M13 * originalBox.X;
            var b = matrix.M13 * oldMaxX;
            if (b > a)
            {
                newMinZ += a;
                newMaxZ += b;
            }
            else
            {
                newMinZ += b;
                newMaxZ += a;
            }

            // i = 3 (Z), j = 2 (Y)
            a = matrix.M23 * originalBox.Y;
            b = matrix.M23 * oldMaxY;
            if (b > a)
            {
                newMinZ += a;
                newMaxZ += b;
            }
            else
            {
                newMinZ += b;
                newMaxZ += a;
            }

            // i = 3 (Z), j = 3 (Z)
            a = matrix.M33 * originalBox.Z;
            b = matrix.M33 * oldMaxZ;
            if (b > a)
            {
                newMinZ += a;
                newMaxZ += b;
            }
            else
            {
                newMinZ += b;
                newMaxZ += a;
            }
        }

        return new Rect3D(newMinX, newMinY, newMinZ, newMaxX - newMinX, newMaxY - newMinY, newMaxZ - newMinZ);
    }

    // CTAABB for non-affine transformations
    internal static Rect3D ComputeTransformedAxisAlignedBoundingBoxNonAffine( /* IN */ ref Rect3D originalBox, /* IN */
        ref Matrix3D matrix)
    {
        Debug.Assert(!matrix.IsAffine);

        var x1 = originalBox.X;
        var y1 = originalBox.Y;
        var z1 = originalBox.Z;
        var x2 = originalBox.X + originalBox.SizeX;
        var y2 = originalBox.Y + originalBox.SizeY;
        var z2 = originalBox.Z + originalBox.SizeZ;

        Point3D[] points =
        [
            new(x1, y1, z1),
            new(x1, y1, z2),
            new(x1, y2, z1),
            new(x1, y2, z2),
            new(x2, y1, z1),
            new(x2, y1, z2),
            new(x2, y2, z1),
            new(x2, y2, z2)
        ];

        matrix.Transform(points);

        var p = points[0];
        Rect3D newBounds = new(p.X, p.Y, p.Z, 0, 0, 0);

        // Traverse the entire mesh and compute bounding box.
        for (var i = 1; i < points.Length; i++)
        {
            p = points[i];

            AddPointToBounds(ref p, ref newBounds);
        }

        return newBounds;
    }

    // Returns the aspect ratio of the given size.
    internal static double GetAspectRatio(Size viewSize)
    {
        return viewSize.Width / viewSize.Height;
    }

    // Normalizes the point in the given size to the range [-1, 1].
    internal static Point GetNormalizedPoint(Point point, Size size)
    {
        return new Point(
            2 * point.X / size.Width - 1,
            -(2 * point.Y / size.Height - 1));
    }

    internal static double RadiansToDegrees(double radians)
    {
        return radians * (180.0 / Math.PI);
    }

    internal static double DegreesToRadians(double degrees)
    {
        return degrees * (Math.PI / 180.0);
    }

    internal static Matrix3D GetWorldToViewportTransform3D(Camera camera, Rect viewport)
    {
        Debug.Assert(camera != null, "Caller is responsible for ensuring camera is not null.");

        return camera.GetViewMatrix() *
               camera.GetProjectionMatrix(GetAspectRatio(viewport.Size)) *
               GetHomogeneousToViewportTransform3D(viewport);
    }

    internal static Matrix3D GetHomogeneousToViewportTransform3D(Rect viewport)
    {
        // Matrix3D scaling = new Matrix3D(
        //     1,  0, 0, 0, 
        //     0, -1, 0, 0,
        //     0,  0, 1, 0,
        //     0,  0, 0, 1);
        // 
        // Matrix3D translation = new Matrix3D(
        //     1, 0, 0, 0,
        //     0, 1, 0, 0,
        //     0, 0, 1, 0,
        //     1, 1, 0, 1);
        // 
        // scaling * translation 
        //
        // 
        // == 
        //
        // 1,  0, 0, 0,
        // 0, -1, 0, 0,
        // 0,  0, 1, 0,
        // 1,  1, 0, 1
        // 
        // 
        // Matrix3D viewportScale = new Matrix3D(
        //     Viewport.Width / 2, 0,                   0, 0,
        //     0,                  Viewport.Height / 2, 0, 0,
        //     0,                  0,                   1, 0,
        //     0,                  0,                   0, 1);
        // 
        // 
        // * viewportScale
        // 
        // ==
        // 
        // vw/2, 0,     0, 0,
        // 0,    -vh/2, 0, 0,
        // 0,    0,     1, 0,
        // vw/2, vh/2,  0, 1,
        // 
        // 
        // Matrix3D viewportOffset = new Matrix3D(
        //     1, 0, 0, 0,
        //     0, 1, 0, 0,
        //     0, 0, 1, 0,
        //     Viewport.X, Viewport.Y, 0, 1);
        // 
        // 
        // * viewportOffset
        // 
        // ==
        // 
        // vw/2, 0,     0, 0,
        // 0,    -vh/2, 0, 0,
        // 0,    0,     1, 0,
        // vw/2+vx, vh/2+vy, 0, 1

        var sx = viewport.Width / 2; // half viewport width
        var sy = viewport.Height / 2; // half viewport height
        var tx = viewport.X + sx;
        var ty = viewport.Y + sy;

        return new Matrix3D(
            sx, 0, 0, 0,
            0, -sy, 0, 0,
            0, 0, 1, 0,
            tx, ty, 0, 1);
    }

    internal static Matrix GetHomogeneousToViewportTransform(Rect viewport)
    {
        var sx = viewport.Width / 2; // half viewport width
        var sy = viewport.Height / 2; // half viewport height
        var tx = viewport.X + sx;
        var ty = viewport.Y + sy;

        return new Matrix(
            sx, 0,
            0, -sy,
            tx, ty);
    }

    internal static Matrix3D GetWorldTransformationMatrix(Visual3D visual)
    {
        return GetWorldTransformationMatrix(visual, out var ignored);
    }

    internal static Matrix3D GetWorldTransformationMatrix(Visual3D visual3DStart, out Viewport3DVisual viewport)
    {
        DependencyObject dependencyObject = visual3DStart;
        var worldTransform = Matrix3D.Identity;

        while (dependencyObject != null)
        {
            // we reached the top
            if (dependencyObject is not Visual3D visual3D) break;

            var transform = (Transform3D)visual3D.GetValue(Visual3D.TransformProperty);

            transform?.Append(ref worldTransform);

            dependencyObject = VisualTreeHelper.GetParent(dependencyObject);
        }

        if (dependencyObject != null)
            viewport = (Viewport3DVisual)dependencyObject;
        else
            viewport = null;

        return worldTransform;
    }

    internal static bool TryTransformToViewport3DVisual(Visual3D visual3D, out Viewport3DVisual viewport,
        out Matrix3D matrix)
    {
        matrix = GetWorldTransformationMatrix(visual3D, out viewport);

        if (viewport != null)
        {
            matrix *= GetWorldToViewportTransform3D(viewport.Camera, viewport.Viewport);
            return true;
        }

        return false;
    }

    internal static bool IsPointInTriangle(Point p, Point[] triUVVertices, Point3D[] tri3DVertices,
        out Point3D inters3DPoint)
    {
        var denom = 0.0;
        inters3DPoint = new Point3D();

        //
        // get the barycentric coordinates and then use these to test if the point is in the triangle
        // any standard math reference on barycentric coordinates will give the derivation for the below
        // parameters.
        //
        var A = triUVVertices[0].X - triUVVertices[2].X;
        var B = triUVVertices[1].X - triUVVertices[2].X;
        var C = triUVVertices[2].X - p.X;
        var D = triUVVertices[0].Y - triUVVertices[2].Y;
        var E = triUVVertices[1].Y - triUVVertices[2].Y;
        var F = triUVVertices[2].Y - p.Y;

        denom = A * E - B * D;
        if (denom == 0) return false;
        var lambda1 = (B * F - C * E) / denom;

        denom = B * D - A * E;
        if (denom == 0) return false;
        var lambda2 = (A * F - C * D) / denom;

        if (lambda1 < 0 || lambda1 > 1 ||
            lambda2 < 0 || lambda2 > 1 ||
            lambda1 + lambda2 > 1)
            return false;

        inters3DPoint = (Point3D)(lambda1 * (Vector3D)tri3DVertices[0] +
                                  lambda2 * (Vector3D)tri3DVertices[1] +
                                  (1.0f - lambda1 - lambda2) * (Vector3D)tri3DVertices[2]);

        return true;
    }
}