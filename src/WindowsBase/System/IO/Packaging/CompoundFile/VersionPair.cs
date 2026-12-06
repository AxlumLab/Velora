// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//  A major, minor version number pair.
//

#if PBTCOMPILER
using MS.Utility;     // For SR.cs
#else
#endif

namespace MS.Internal.IO.Packaging.CompoundFile;

#if !PBTCOMPILER
internal class VersionPair : IComparable
#else
internal  class VersionPair
#endif
{
    internal VersionPair(short major, short minor)
    {
        if (major < 0)
            throw new ArgumentOutOfRangeException(nameof(major),
                SR.VersionNumberComponentNegative);

        if (minor < 0)
            throw new ArgumentOutOfRangeException(nameof(minor),
                SR.VersionNumberComponentNegative);

        Major = major;
        Minor = minor;
    }


    public short Major { get; }

    public short Minor { get; }


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(null, stackalloc char[64], $"({Major},{Minor})");
    }

#endif


    public static bool operator ==(VersionPair v1, VersionPair v2)
    {
        var result = false;

        // If both v1 & v2 are null they are same
        if ((object)v1 == null && (object)v2 == null)
            result = true;
        // Do comparison only if both v1 and v2 are not null
        else if ((object)v1 != null && (object)v2 != null)
            if (v1.Major == v2.Major && v1.Minor == v2.Minor)
                result = true;

        return result;
    }

    public static bool operator !=(VersionPair v1, VersionPair v2)
    {
        // == is previously define so it can be used
        return !(v1 == v2);
    }

#if !PBTCOMPILER
    public static bool operator <(VersionPair v1, VersionPair v2)
    {
        var result = false;

        if ((object)v1 == null && (object)v2 != null)
            result = true;
        else if ((object)v1 != null && (object)v2 != null)
            // == is previously define so it can be used
            if (v1.Major < v2.Major || (v1.Major == v2.Major && v1.Minor < v2.Minor))
                result = true;

        return result;
    }

    public static bool operator >(VersionPair v1, VersionPair v2)
    {
        var result = false;

        if ((object)v1 != null && (object)v2 == null)
            result = true;
        // Comare only if neither v1 nor v2 are not null
        else if ((object)v1 != null && (object)v2 != null)
            // < and == are previously define so it can be used
            if (!(v1 < v2) && v1 != v2)
                return true;

        return result;
    }

    public static bool operator <=(VersionPair v1, VersionPair v2)
    {
        if (!(v1 > v2)) return true;

        return false;
    }

    public static bool operator >=(VersionPair v1, VersionPair v2)
    {
        if (!(v1 < v2)) return true;

        return false;
    }
#endif

    public override bool Equals(object obj)
    {
        if (obj == null) return false;

        if (obj.GetType() != GetType()) return false;

        var v = (VersionPair)obj;

        if (this != v) return false;

        return true;
    }

    public override int GetHashCode()
    {
        return Major << (16 + Minor);
    }

#if !PBTCOMPILER
    public int CompareTo(object obj)
    {
        if (obj == null) return 1;

        if (obj.GetType() != GetType()) throw new ArgumentException(SR.ExpectedVersionPairObject);

        var v = (VersionPair)obj;

        if (Equals(obj)) // equal
            return 0;
        // less than
        if (this < v) return -1;

        // greater than
        return 1;
    }
#endif


    // None
    // None       
    // None       
    // None       
    // None
    // None
}