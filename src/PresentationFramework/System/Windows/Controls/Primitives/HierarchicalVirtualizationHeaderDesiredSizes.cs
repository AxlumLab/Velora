// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Controls;

public struct HierarchicalVirtualizationHeaderDesiredSizes
{
    public HierarchicalVirtualizationHeaderDesiredSizes(Size logicalSize, Size pixelSize)
    {
        _logicalSize = logicalSize;
        _pixelSize = pixelSize;
    }


    public Size LogicalSize => _logicalSize;

    public Size PixelSize => _pixelSize;


    public static bool operator ==(HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes1,
        HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes2)
    {
        return headerDesiredSizes1.LogicalSize == headerDesiredSizes2.LogicalSize
               && headerDesiredSizes1.PixelSize == headerDesiredSizes2.PixelSize;
    }

    public static bool operator !=(HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes1,
        HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes2)
    {
        return headerDesiredSizes1.LogicalSize != headerDesiredSizes2.LogicalSize
               || headerDesiredSizes1.PixelSize != headerDesiredSizes2.PixelSize;
    }

    public override bool Equals(object oCompare)
    {
        if (oCompare is HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes)
            return this == headerDesiredSizes;

        return false;
    }

    public bool Equals(HierarchicalVirtualizationHeaderDesiredSizes comparisonHeaderSizes)
    {
        return this == comparisonHeaderSizes;
    }

    public override int GetHashCode()
    {
        return _logicalSize.GetHashCode() ^ _pixelSize.GetHashCode();
    }


    private Size _logicalSize;
    private Size _pixelSize;
}