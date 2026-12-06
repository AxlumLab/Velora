// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Media.Animation;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class PathSegment : Animatable
{
    internal const bool c_isStrokedDefault = true;

    internal PathSegment()
    {
    }


    internal abstract void AddToFigure(
        Matrix matrix, // The transformation matrid
        PathFigure figure, // The figure to add to
        ref Point current); // In: Segment start point, Out: Segment endpoint
    //     not transformed

    internal virtual bool IsEmpty()
    {
        return false;
    }

    internal abstract bool IsCurved();

    internal abstract string ConvertToString(string format, IFormatProvider provider);


    internal abstract void SerializeData(StreamGeometryContext ctx);
}