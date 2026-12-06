// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Font face matching style
//


using System.Windows;

namespace MS.Internal.FontFace;

internal struct MatchingStyle
{
    private Vector _vector;

    // These should be prime numbers.
    private const double FontWeightScale = 5;
    private const double FontStyleScale = 7;
    private const double FontStretchScale = 11;


    internal MatchingStyle(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch
    )
    {
        _vector = new Vector(
            (stretch.ToOpenTypeStretch() - FontStretches.Normal.ToOpenTypeStretch()) * FontStretchScale,
            style.GetStyleForInternalConstruction() * FontStyleScale,
            (weight.ToOpenTypeWeight() - FontWeights.Normal.ToOpenTypeWeight()) / 100.0 * FontWeightScale
        );
    }


    public static bool operator ==(MatchingStyle l, MatchingStyle r)
    {
        return l._vector == r._vector;
    }

    public static bool operator !=(MatchingStyle l, MatchingStyle r)
    {
        return l._vector != r._vector;
    }

    public override bool Equals(object o)
    {
        if (o == null)
            return false;

        return o is MatchingStyle && this == (MatchingStyle)o;
    }

    public override int GetHashCode()
    {
        return _vector.GetHashCode();
    }


    internal static bool IsBetterMatch(
        MatchingStyle target,
        MatchingStyle best,
        ref MatchingStyle matching
    )
    {
        return matching.IsBetterMatch(target, best);
    }


    internal bool IsBetterMatch(
        MatchingStyle target,
        MatchingStyle best
    )
    {
        var currentDiffSize = (_vector - target._vector).LengthSquared;
        var bestDiffSize = (best._vector - target._vector).LengthSquared;

        // better match found when...

        if (currentDiffSize < bestDiffSize)
            // the distance from the current vector to target is shorter
            return true;

        if (currentDiffSize == bestDiffSize)
        {
            var dotCurrent = Vector.DotProduct(_vector, target._vector);
            var dotBest = Vector.DotProduct(best._vector, target._vector);

            if (dotCurrent > dotBest)
                // when distances are equal, the current vector has a stronger
                // projection onto target.
                return true;

            if (dotCurrent == dotBest)
                if (_vector.X > best._vector.X
                    || (_vector.X == best._vector.X
                        && (_vector.Y > best._vector.Y
                            || (_vector.Y == best._vector.Y
                                && _vector.Z > best._vector.Z))))
                    // when projections onto target are still equally strong, the current
                    // vector has a stronger component.
                    return true;
        }

        return false;
    }


    private struct Vector
    {
        internal Vector(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        internal double X { get; }

        internal double Y { get; }

        internal double Z { get; }

        internal double LengthSquared => X * X + Y * Y + Z * Z;


        internal static double DotProduct(Vector l, Vector r)
        {
            return l.X * r.X + l.Y * r.Y + l.Z * r.Z;
        }


        public static Vector operator -(Vector l, Vector r)
        {
            return new Vector(l.X - r.X, l.Y - r.Y, l.Z - r.Z);
        }


        public static bool operator ==(Vector l, Vector r)
        {
            return l.X == r.X && l.Y == r.Y && l.Z == r.Z;
        }


        public static bool operator !=(Vector l, Vector r)
        {
            return !(l == r);
        }


        public override bool Equals(object o)
        {
            if (null == o) return false;

            if (o is Vector vector) return this == vector;

            return false;
        }


        public override int GetHashCode()
        {
            return X.GetHashCode() ^ Y.GetHashCode() ^ Z.GetHashCode();
        }
    }
}