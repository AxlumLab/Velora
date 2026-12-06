// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Controls;

public struct HierarchicalVirtualizationConstraints
{
    public HierarchicalVirtualizationConstraints(VirtualizationCacheLength cacheLength,
        VirtualizationCacheLengthUnit cacheLengthUnit,
        Rect viewport)
    {
        _cacheLength = cacheLength;
        CacheLengthUnit = cacheLengthUnit;
        _viewport = viewport;
        ScrollGeneration = 0; // internal field set separately by caller
    }


    public VirtualizationCacheLength CacheLength => _cacheLength;

    public VirtualizationCacheLengthUnit CacheLengthUnit { get; }

    public Rect Viewport => _viewport;


    public static bool operator ==(HierarchicalVirtualizationConstraints constraints1,
        HierarchicalVirtualizationConstraints constraints2)
    {
        return constraints1.CacheLength == constraints2.CacheLength &&
               constraints1.CacheLengthUnit == constraints2.CacheLengthUnit &&
               constraints2.Viewport == constraints2.Viewport;
    }

    public static bool operator !=(HierarchicalVirtualizationConstraints constraints1,
        HierarchicalVirtualizationConstraints constraints2)
    {
        return constraints1.CacheLength != constraints2.CacheLength ||
               constraints1.CacheLengthUnit != constraints2.CacheLengthUnit ||
               constraints1.Viewport != constraints2.Viewport;
    }

    public override bool Equals(object oCompare)
    {
        if (oCompare is HierarchicalVirtualizationConstraints constraints) return this == constraints;

        return false;
    }

    public bool Equals(HierarchicalVirtualizationConstraints comparisonConstraints)
    {
        return this == comparisonConstraints;
    }

    public override int GetHashCode()
    {
        return _cacheLength.GetHashCode() ^ CacheLengthUnit.GetHashCode() ^ _viewport.GetHashCode();
    }


    internal long ScrollGeneration { get; set; }


    private VirtualizationCacheLength _cacheLength;
    private Rect _viewport;
}