// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Declaration of the GeneralTransform3D class.
//

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class GeneralTransform3D : Animatable
{
    internal GeneralTransform3D()
    {
    }


    public abstract GeneralTransform3D Inverse { get; }

    internal abstract Transform3D AffineTransform { get; }

    public abstract bool TryTransform(Point3D inPoint, out Point3D result);

    public Point3D Transform(Point3D point)
    {
        if (!TryTransform(point, out var transformedPoint))
            throw new InvalidOperationException(SR.Format(SR.GeneralTransform_TransformFailed, null));

        return transformedPoint;
    }

    public abstract Rect3D TransformBounds(Rect3D rect);
}