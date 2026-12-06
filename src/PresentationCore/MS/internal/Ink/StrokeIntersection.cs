// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using MS.Internal.Ink;

namespace System.Windows.Ink;

internal struct StrokeIntersection
{
    private static StrokeIntersection s_empty = new(AfterLast, AfterLast, BeforeFirst, BeforeFirst);


    internal static double BeforeFirst => StrokeFIndices.BeforeFirst;

    internal static double AfterLast => StrokeFIndices.AfterLast;

    internal StrokeIntersection(double hitBegin, double inBegin, double inEnd, double hitEnd)
    {
        //ISSUE-2004/12/06-XiaoTu: should we validate the input?
        _hitSegment = new StrokeFIndices(hitBegin, hitEnd);
        _inSegment = new StrokeFIndices(inBegin, inEnd);
    }

    internal double HitBegin
    {
        set => _hitSegment.BeginFIndex = value;
    }

    internal double HitEnd
    {
        get => _hitSegment.EndFIndex;
        set => _hitSegment.EndFIndex = value;
    }


    internal double InBegin
    {
        get => _inSegment.BeginFIndex;
        set => _inSegment.BeginFIndex = value;
    }

    internal double InEnd
    {
        get => _inSegment.EndFIndex;
        set => _inSegment.EndFIndex = value;
    }

    public override string ToString()
    {
        return "{" + StrokeFIndices.GetStringRepresentation(_hitSegment.BeginFIndex) + ","
               + StrokeFIndices.GetStringRepresentation(_inSegment.BeginFIndex) + ","
               + StrokeFIndices.GetStringRepresentation(_inSegment.EndFIndex) + ","
               + StrokeFIndices.GetStringRepresentation(_hitSegment.EndFIndex) + "}";
    }


    public override bool Equals(object obj)
    {
        // Check for null and compare run-time types
        if (obj == null || GetType() != obj.GetType())
            return false;
        return (StrokeIntersection)obj == this;
    }

    public override int GetHashCode()
    {
        return _hitSegment.GetHashCode() ^ _inSegment.GetHashCode();
    }


    public static bool operator ==(StrokeIntersection left, StrokeIntersection right)
    {
        return left._hitSegment == right._hitSegment && left._inSegment == right._inSegment;
    }

    public static bool operator !=(StrokeIntersection left, StrokeIntersection right)
    {
        return !(left == right);
    }


    internal static StrokeIntersection Full { get; } = new(BeforeFirst, BeforeFirst, AfterLast, AfterLast);

    internal bool IsEmpty => _hitSegment.IsEmpty;


    internal StrokeFIndices HitSegment => _hitSegment;

    internal StrokeFIndices InSegment => _inSegment;


    internal static StrokeFIndices[] GetInSegments(StrokeIntersection[] intersections)
    {
        Debug.Assert(intersections != null);
        Debug.Assert(intersections.Length > 0);

        List<StrokeFIndices> inFIndices = new(intersections.Length);
        for (var j = 0; j < intersections.Length; j++)
        {
            Debug.Assert(!intersections[j].IsEmpty);
            if (!intersections[j].InSegment.IsEmpty)
            {
                if (inFIndices.Count > 0 &&
                    inFIndices[^1].EndFIndex >=
                    intersections[j].InSegment.BeginFIndex)
                {
                    //merge
                    var sfiPrevious = inFIndices[^1];
                    sfiPrevious.EndFIndex = intersections[j].InSegment.EndFIndex;
                    inFIndices[^1] = sfiPrevious;
                }
                else
                {
                    inFIndices.Add(intersections[j].InSegment);
                }
            }
        }

        return [.. inFIndices];
    }

    internal static StrokeFIndices[] GetHitSegments(StrokeIntersection[] intersections)
    {
        Debug.Assert(intersections != null);
        Debug.Assert(intersections.Length > 0);

        List<StrokeFIndices> hitFIndices = new(intersections.Length);
        for (var j = 0; j < intersections.Length; j++)
        {
            Debug.Assert(!intersections[j].IsEmpty);
            if (!intersections[j].HitSegment.IsEmpty)
            {
                if (hitFIndices.Count > 0 &&
                    hitFIndices[^1].EndFIndex >=
                    intersections[j].HitSegment.BeginFIndex)
                {
                    //merge
                    var sfiPrevious = hitFIndices[^1];
                    sfiPrevious.EndFIndex = intersections[j].HitSegment.EndFIndex;
                    hitFIndices[^1] = sfiPrevious;
                }
                else
                {
                    hitFIndices.Add(intersections[j].HitSegment);
                }
            }
        }

        return [.. hitFIndices];
    }


    private StrokeFIndices _hitSegment;
    private StrokeFIndices _inSegment;
}