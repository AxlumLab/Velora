// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;

namespace MS.Internal.Ink;

internal struct StrokeFIndices : IEquatable<StrokeFIndices>
{
    internal static double BeforeFirst => double.MinValue;

    internal static double AfterLast => double.MaxValue;

    internal StrokeFIndices(double beginFIndex, double endFIndex)
    {
        BeginFIndex = beginFIndex;
        EndFIndex = endFIndex;
    }

    internal double BeginFIndex { get; set; }

    internal double EndFIndex { get; set; }

    public override string ToString()
    {
        return "{" + GetStringRepresentation(BeginFIndex) + "," + GetStringRepresentation(EndFIndex) + "}";
    }

    public bool Equals(StrokeFIndices strokeFIndices)
    {
        return strokeFIndices == this;
    }

    public override bool Equals(object obj)
    {
        // Check for null and compare run-time types
        if (obj == null || GetType() != obj.GetType())
            return false;
        return (StrokeFIndices)obj == this;
    }

    public override int GetHashCode()
    {
        return BeginFIndex.GetHashCode() ^ EndFIndex.GetHashCode();
    }

    public static bool operator ==(StrokeFIndices sfiLeft, StrokeFIndices sfiRight)
    {
        return DoubleUtil.AreClose(sfiLeft.BeginFIndex, sfiRight.BeginFIndex)
               && DoubleUtil.AreClose(sfiLeft.EndFIndex, sfiRight.EndFIndex);
    }

    public static bool operator !=(StrokeFIndices sfiLeft, StrokeFIndices sfiRight)
    {
        return !(sfiLeft == sfiRight);
    }

    internal static string GetStringRepresentation(double fIndex)
    {
        if (DoubleUtil.AreClose(fIndex, BeforeFirst)) return "BeforeFirst";
        if (DoubleUtil.AreClose(fIndex, AfterLast)) return "AfterLast";
        return fIndex.ToString(CultureInfo.InvariantCulture);
    }

    internal static StrokeFIndices Empty { get; } = new(AfterLast, BeforeFirst);

    internal static StrokeFIndices Full { get; } = new(BeforeFirst, AfterLast);

    internal bool IsEmpty => DoubleUtil.GreaterThanOrClose(BeginFIndex, EndFIndex);

    internal bool IsFull => DoubleUtil.AreClose(BeginFIndex, BeforeFirst) && DoubleUtil.AreClose(EndFIndex, AfterLast);


#if DEBUG
    private bool IsValid => !double.IsNaN(BeginFIndex) && !double.IsNaN(EndFIndex) && BeginFIndex < EndFIndex;

#endif

    internal int CompareTo(StrokeFIndices fIndices)
    {
#if DEBUG
        Debug.Assert(!double.IsNaN(BeginFIndex) && !double.IsNaN(EndFIndex) &&
                     DoubleUtil.LessThan(BeginFIndex, EndFIndex));
#endif
        if (DoubleUtil.AreClose(BeginFIndex, fIndices.BeginFIndex)) return 0;

        if (DoubleUtil.GreaterThan(BeginFIndex, fIndices.BeginFIndex)) return 1;

        return -1;
    }
}