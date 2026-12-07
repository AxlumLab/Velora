// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input.Manipulations
{
    internal readonly struct PointF
    {
        private readonly float x;
        private readonly float y;

        public PointF(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public static explicit operator VectorF(in PointF point)
        {
            return new VectorF(point.x, point.y);
        }

        public static bool operator !=(in PointF left, in PointF right)
        {
            return left.X != right.X || left.Y != right.Y;
        }

        public static bool operator ==(in PointF left, in PointF right)
        {
            return left.X == right.X && left.Y == right.Y;
        }

        public static PointF operator +(in PointF pt, VectorF offset)
        {
            return new PointF(pt.X + offset.X, pt.Y + offset.Y);
        }

        public static VectorF operator -(in PointF point1, in PointF point2)
        {
            return new VectorF(point1.x - point2.x, point1.y - point2.y);
        }

        public static PointF operator -(in PointF point, VectorF vector)
        {
            return new PointF(point.x - vector.X, point.y - vector.Y);
        }

        public float X
        {
            get { return x; }
            // unused set { x = value; }
        }

        public float Y
        {
            get { return y; }
            // unused set { y = value; }
        }

        public override bool Equals(object obj)
        {
            if (obj is PointF)
                return (PointF)obj == this;

            return false;
        }

        public override int GetHashCode()
        {
            return (x.GetHashCode() ^ y.GetHashCode());
        }

        public override string ToString()
        {
            return String.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                "(X={0}, Y={1})", // okay not to use resources, since this is internal class
                x,
                y);
        }
    }
}
