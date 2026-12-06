// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Ink;

public enum StylusTip
{
    Rectangle = 0,

    Ellipse
}

internal static class StylusTipHelper
{
    internal static bool IsDefined(StylusTip stylusTip)
    {
        if (stylusTip is < StylusTip.Rectangle or > StylusTip.Ellipse) return false;
        return true;
    }
}