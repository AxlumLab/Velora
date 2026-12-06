// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

[ContentProperty("Children")]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed partial class GeneralTransform3DGroup : GeneralTransform3D
{
    public override GeneralTransform3D Inverse
    {
        get
        {
            // cache the children to avoid a repeated DP access
            var children = Children;

            if (children == null || children.Count == 0) return null;

            GeneralTransform3DGroup group = new();
            for (var i = children.Count - 1; i >= 0; i--)
            {
                var g = children._collection[i].Inverse;

                // if any of the transforms does not have an inverse,
                // then the entire group does not have one
                if (g == null)
                    return null;

                group.Children.Add(g);
            }

            return group;
        }
    }

    internal override Transform3D AffineTransform
    {
        get
        {
            // cache the children to avoid a repeated DP access
            var children = Children;

            if (children == null || children.Count == 0) return null;

            var matrix = Matrix3D.Identity;
            for (int i = 0, count = children.Count; i < count; i++)
            {
                var t = children._collection[i].AffineTransform;

                t.Append(ref matrix);
            }

            return new MatrixTransform3D(matrix);
        }
    }

    public override bool TryTransform(Point3D inPoint, out Point3D result)
    {
        result = inPoint;

        // cache the children to avoid a repeated DP access
        var children = Children;

        if (children == null || children.Count == 0) return false;

        var pointTransformed = true;
        // transform the point through each of the transforms
        for (int i = 0, count = children.Count; i < count; i++)
        {
            if (!children._collection[i].TryTransform(inPoint, out result))
            {
                pointTransformed = false;
                break;
            }

            inPoint = result;
        }

        return pointTransformed;
    }

    public override Rect3D TransformBounds(Rect3D rect)
    {
        // cache the children to avoid a repeated DP access
        var children = Children;

        if (children == null || children.Count == 0) return rect;

        var result = rect;
        for (int i = 0, count = children.Count; i < count; i++)
            result = children._collection[i].TransformBounds(result);

        return result;
    }
}