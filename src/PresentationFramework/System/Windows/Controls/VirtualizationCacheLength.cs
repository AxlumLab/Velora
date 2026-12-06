// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Virtualization cache length implementation
//

using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Controls;

// Note: Keep the VirtualizationCacheLengthUnit enum in sync with the string representation 
//       of units (VirtualizationCacheLengthConverter._unitString). 
public enum VirtualizationCacheLengthUnit
{
    Pixel,
    Item,
    Page
}

[TypeConverter(typeof(VirtualizationCacheLengthConverter))]
public struct VirtualizationCacheLength : IEquatable<VirtualizationCacheLength>
{
    public VirtualizationCacheLength(double cacheBeforeAndAfterViewport)
        : this(cacheBeforeAndAfterViewport, cacheBeforeAndAfterViewport)
    {
    }

    public VirtualizationCacheLength(double cacheBeforeViewport, double cacheAfterViewport)
    {
        if (double.IsNaN(cacheBeforeViewport))
            throw new ArgumentException(SR.Format(SR.InvalidCtorParameterNoNaN, "cacheBeforeViewport"));

        if (double.IsNaN(cacheAfterViewport))
            throw new ArgumentException(SR.Format(SR.InvalidCtorParameterNoNaN, "cacheAfterViewport"));

        CacheBeforeViewport = cacheBeforeViewport;
        CacheAfterViewport = cacheAfterViewport;
    }


    public static bool operator ==(VirtualizationCacheLength cl1, VirtualizationCacheLength cl2)
    {
        return cl1.CacheBeforeViewport == cl2.CacheBeforeViewport
               && cl1.CacheAfterViewport == cl2.CacheAfterViewport;
    }

    public static bool operator !=(VirtualizationCacheLength cl1, VirtualizationCacheLength cl2)
    {
        return cl1.CacheBeforeViewport != cl2.CacheBeforeViewport
               || cl1.CacheAfterViewport != cl2.CacheAfterViewport;
    }

    public override bool Equals(object oCompare)
    {
        if (oCompare is VirtualizationCacheLength l) return this == l;

        return false;
    }

    public bool Equals(VirtualizationCacheLength cacheLength)
    {
        return this == cacheLength;
    }

    public override int GetHashCode()
    {
        return (int)CacheBeforeViewport + (int)CacheAfterViewport;
    }

    public double CacheBeforeViewport { get; }

    public double CacheAfterViewport { get; }

    public override string ToString()
    {
        return VirtualizationCacheLengthConverter.ToString(this, CultureInfo.InvariantCulture);
    }
}