// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Markup;

namespace System.Windows.Media;

[ContentProperty("Children")]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed partial class GeneralTransformGroup : GeneralTransform
{
    public override GeneralTransform Inverse
    {
        get
        {
            ReadPreamble();

            if (Children == null || Children.Count == 0) return null;

            GeneralTransformGroup group = new();
            for (var i = Children.Count - 1; i >= 0; i--)
            {
                var g = Children.Internal_GetItem(i).Inverse;

                // if any of the transforms does not have an inverse,
                // then the entire group does not have one
                if (g == null)
                    return null;

                group.Children.Add(g);
            }

            return group;
        }
    }

    internal override Transform AffineTransform
    {
        get
        {
            if (Children == null || Children.Count == 0) return null;

            var matrix = Matrix.Identity;
            foreach (var gt in Children)
            {
                var t = gt.AffineTransform;
                if (t != null) matrix *= t.Value;
            }

            return new MatrixTransform(matrix);
        }
    }

    public override bool TryTransform(Point inPoint, out Point result)
    {
        result = inPoint;
        if (Children == null || Children.Count == 0) return false;

        var inP = inPoint;
        var fPointTransformed = true;
        // transform the point through each of the transforms
        for (var i = 0; i < Children.Count; i++)
        {
            if (!Children.Internal_GetItem(i).TryTransform(inPoint, out result)) fPointTransformed = false;

            inPoint = result;
        }

        return fPointTransformed;
    }

    public override Rect TransformBounds(Rect rect)
    {
        if (Children == null || Children.Count == 0) return rect;

        var result = rect;
        for (var i = 0; i < Children.Count; i++) result = Children.Internal_GetItem(i).TransformBounds(result);

        return result;
    }
}