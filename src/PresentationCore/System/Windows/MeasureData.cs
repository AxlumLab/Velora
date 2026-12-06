// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//  This file defines a class intended to be passed as a parameter to Measure.  It contains
//  available size and viewport information.
//

using MS.Internal;

namespace System.Windows;

internal class MeasureData
{
    public MeasureData(Size availableSize, Rect viewport)
    {
        AvailableSize = availableSize;
        Viewport = viewport;
    }

    public MeasureData(MeasureData data) : this(data.AvailableSize, data.Viewport)
    {
    }

    public bool HasViewport => Viewport != Rect.Empty;


    public Size AvailableSize { get; set; }

    public Rect Viewport { get; set; }


    public bool IsCloseTo(MeasureData other)
    {
        if (other == null) return false;

        var isClose = DoubleUtil.AreClose(AvailableSize, other.AvailableSize);
        isClose &= DoubleUtil.AreClose(Viewport, other.Viewport);

        return isClose;
    }
}