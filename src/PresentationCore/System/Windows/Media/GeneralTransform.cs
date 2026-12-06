// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Declaration of the GeneralTransform class.
//

using System.Windows.Media.Animation;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class GeneralTransform : Animatable
{
    public abstract GeneralTransform Inverse { get; }

    internal virtual Transform AffineTransform => null;
    public abstract bool TryTransform(Point inPoint, out Point result);

    public Point Transform(Point point)
    {
        if (!TryTransform(point, out var transformedPoint))
            throw new InvalidOperationException(SR.Format(SR.GeneralTransform_TransformFailed, null));

        return transformedPoint;
    }

    public abstract Rect TransformBounds(Rect rect);
}