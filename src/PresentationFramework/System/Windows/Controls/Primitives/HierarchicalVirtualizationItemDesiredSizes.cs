// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Controls;

public struct HierarchicalVirtualizationItemDesiredSizes
{
    public HierarchicalVirtualizationItemDesiredSizes(Size logicalSize,
        Size logicalSizeInViewport,
        Size logicalSizeBeforeViewport,
        Size logicalSizeAfterViewport,
        Size pixelSize,
        Size pixelSizeInViewport,
        Size pixelSizeBeforeViewport,
        Size pixelSizeAfterViewport)
    {
        _logicalSize = logicalSize;
        _logicalSizeInViewport = logicalSizeInViewport;
        _logicalSizeBeforeViewport = logicalSizeBeforeViewport;
        _logicalSizeAfterViewport = logicalSizeAfterViewport;
        _pixelSize = pixelSize;
        _pixelSizeInViewport = pixelSizeInViewport;
        _pixelSizeBeforeViewport = pixelSizeBeforeViewport;
        _pixelSizeAfterViewport = pixelSizeAfterViewport;
    }


    public Size LogicalSize => _logicalSize;

    public Size LogicalSizeInViewport => _logicalSizeInViewport;

    public Size LogicalSizeBeforeViewport => _logicalSizeBeforeViewport;

    public Size LogicalSizeAfterViewport => _logicalSizeAfterViewport;

    public Size PixelSize => _pixelSize;

    public Size PixelSizeInViewport => _pixelSizeInViewport;

    public Size PixelSizeBeforeViewport => _pixelSizeBeforeViewport;

    public Size PixelSizeAfterViewport => _pixelSizeAfterViewport;


    public static bool operator ==(HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes1,
        HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes2)
    {
        return itemDesiredSizes1.LogicalSize == itemDesiredSizes2.LogicalSize &&
               itemDesiredSizes1.LogicalSizeInViewport == itemDesiredSizes2.LogicalSizeInViewport &&
               itemDesiredSizes1.LogicalSizeBeforeViewport == itemDesiredSizes2.LogicalSizeBeforeViewport &&
               itemDesiredSizes1.LogicalSizeAfterViewport == itemDesiredSizes2.LogicalSizeAfterViewport &&
               itemDesiredSizes1.PixelSize == itemDesiredSizes2.PixelSize &&
               itemDesiredSizes1.PixelSizeInViewport == itemDesiredSizes2.PixelSizeInViewport &&
               itemDesiredSizes1.PixelSizeBeforeViewport == itemDesiredSizes2.PixelSizeBeforeViewport &&
               itemDesiredSizes1.PixelSizeAfterViewport == itemDesiredSizes2.PixelSizeAfterViewport;
    }

    public static bool operator !=(HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes1,
        HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes2)
    {
        return itemDesiredSizes1.LogicalSize != itemDesiredSizes2.LogicalSize ||
               itemDesiredSizes1.LogicalSizeInViewport != itemDesiredSizes2.LogicalSizeInViewport ||
               itemDesiredSizes1.LogicalSizeBeforeViewport != itemDesiredSizes2.LogicalSizeBeforeViewport ||
               itemDesiredSizes1.LogicalSizeAfterViewport != itemDesiredSizes2.LogicalSizeAfterViewport ||
               itemDesiredSizes1.PixelSize != itemDesiredSizes2.PixelSize ||
               itemDesiredSizes1.PixelSizeInViewport != itemDesiredSizes2.PixelSizeInViewport ||
               itemDesiredSizes1.PixelSizeBeforeViewport != itemDesiredSizes2.PixelSizeBeforeViewport ||
               itemDesiredSizes1.PixelSizeAfterViewport != itemDesiredSizes2.PixelSizeAfterViewport;
    }

    public override bool Equals(object oCompare)
    {
        if (oCompare is HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes) return this == itemDesiredSizes;

        return false;
    }

    public bool Equals(HierarchicalVirtualizationItemDesiredSizes comparisonItemSizes)
    {
        return this == comparisonItemSizes;
    }

    public override int GetHashCode()
    {
        return _logicalSize.GetHashCode() ^
               _logicalSizeInViewport.GetHashCode() ^
               _logicalSizeBeforeViewport.GetHashCode() ^
               _logicalSizeAfterViewport.GetHashCode() ^
               _pixelSize.GetHashCode() ^
               _pixelSizeInViewport.GetHashCode() ^
               _pixelSizeBeforeViewport.GetHashCode() ^
               _pixelSizeAfterViewport.GetHashCode();
    }


    private Size _logicalSize;
    private Size _logicalSizeInViewport;
    private Size _logicalSizeBeforeViewport;
    private Size _logicalSizeAfterViewport;
    private Size _pixelSize;
    private Size _pixelSizeInViewport;
    private Size _pixelSizeBeforeViewport;
    private Size _pixelSizeAfterViewport;
}