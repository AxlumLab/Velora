// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Input.Manipulations
{
    internal struct VectorD
    {
        private double x;
        private double y;

        public VectorD(double x, double y)
        {
            this.x = x;
            this.y = y;
        }

        public double X
        {
            get { return x; }
            // unused set { x = value; }
        }

        public double Y
        {
            get { return y; }
            // unused set { y = value; }
        }

#if false // unused
        #region Conversion


        public static explicit operator PointD(VectorD vector)
        {
            return new PointD(vector.x, vector.y);
        }

        public static explicit operator SizeD(VectorD vector)
        {
            return new SizeD(vector.x, vector.y);
        }

        #endregion
#endif

        #region Negation

        public static VectorD operator -(VectorD vector)
        {
            return new VectorD(-vector.x, -vector.y);
        }

#if false // unused
        public void Negate()
        {
            x = -x;
            y = -y;
        }
#endif

        #endregion

        #region Equality

        public static bool operator !=(VectorD vector1, VectorD vector2)
        {
            return (vector1.x != vector2.x || vector1.y != vector2.y);
        }

        public static bool operator ==(VectorD vector1, VectorD vector2)
        {
            return (vector1.x == vector2.x && vector1.y == vector2.y);
        }

        public override bool Equals(object o)
        {
            if (o is VectorD)
            {
                return (VectorD)o == this;
            }
            return false;
        }

#if false // unused
        public static bool Equals(VectorD vector1, VectorD vector2)
        {
            return vector1 == vector2;
        }

        public bool Equals(VectorD value)
        {
            return value == this;
        }
#endif

        #endregion

        #region Addition

        public static VectorD operator +(VectorD vector1, VectorD vector2)
        {
            return new VectorD(vector1.x + vector2.x, vector1.y + vector2.y);
        }

#if false // unused
        public static VectorD Add(VectorD vector1, VectorD vector2)
        {
            return vector1 + vector2;
        }

        public static PointD operator +(VectorD vector, PointD point)
        {
            return new PointD(point.X + vector.x, point.Y + vector.y);
        }


        public static PointD Add(VectorD vector, PointD point)
        {
            return vector + point;
        }
#endif
        #endregion

        #region Subtraction

        public static VectorD operator -(VectorD vector1, VectorD vector2)
        {
            return new VectorD(vector1.x - vector2.x, vector1.y - vector2.y);
        }

#if false // unused
        public static VectorD Subtract(VectorD vector1, VectorD vector2)
        {
            return vector1 - vector2;
        }
#endif

        #endregion

        #region Scaling

        public static VectorD operator *(double scalar, VectorD vector)
        {
            return new VectorD(vector.x * scalar, vector.y * scalar);
        }

        public static VectorD operator *(VectorD vector, double scalar)
        {
            return new VectorD(vector.x * scalar, vector.y * scalar);
        }

        public static VectorD operator /(VectorD vector, double scalar)
        {
            return new VectorD(vector.x / scalar, vector.y / scalar);
        }

#if false // unused
        public static VectorD Multiply(double scalar, VectorD vector)
        {
            return scalar * vector;
        }

        public static VectorD Multiply(VectorD vector, double scalar)
        {
            return vector * scalar;
        }

        public static VectorD Divide(VectorD vector, double scalar)
        {
            return vector / scalar;
        }
#endif

        #endregion

        #region Dot-Product

        public static double operator *(VectorD vector1, VectorD vector2)
        {
            return (vector1.x * vector2.x) + (vector1.y * vector2.y);
        }

#if false // unused
        public static double Multiply(VectorD vector1, VectorD vector2)
        {
            return vector1 * vector2;
        }
#endif

        #endregion

        #region Magnitude

        public double Length
        {
            get
            {
                return Math.Sqrt(LengthSquared);
            }
        }

        public double LengthSquared
        {
            get
            {
                return this * this;
            }
        }

#if false // unused
        public void Normalize()
        {
            double length = Length;
            x /= length;
            y /= length;
        }
#endif

        #endregion

        #region Vector Operations

#if false // unused
        public static double CrossProduct(VectorD vector1, VectorD vector2)
        {
            return (vector1.x * vector2.y) - (vector1.y * vector2.x);
        }

        public static double Determinant(VectorD vector1, VectorD vector2)
        {
            // In the case of two 2D vectors, the determinant is the cross-product.
            return CrossProduct(vector1, vector2);
        }

        public static double AngleBetween(VectorD vector1, VectorD vector2)
        {
            vector1.Normalize();
            vector2.Normalize();
            double angle = Math.Atan2(vector2.y, vector2.x) - Math.Atan2(vector1.y, vector1.x);
            if (angle > Math.PI)
            {
                angle -= Math.PI * 2.0;
            }
            else if (angle < -Math.PI)
            {
                angle += Math.PI * 2.0;
            }
            return angle;
        }
#endif

        #endregion

        public override int GetHashCode()
        {
            return (x.GetHashCode() ^ y.GetHashCode());
        }

        public override string ToString()
        {
            return ToString(System.Globalization.CultureInfo.CurrentCulture);
        }

        public string ToString(IFormatProvider provider)
        {
            return String.Format(provider, "X={0}, Y={1}", x, y);
        }
    }
}
