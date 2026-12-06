// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media;

public sealed partial class PolyQuadraticBezierSegment : PathSegment
{
    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        return Points != null ? "Q" + Points.ConvertToString(format, provider) : "";
    }
}