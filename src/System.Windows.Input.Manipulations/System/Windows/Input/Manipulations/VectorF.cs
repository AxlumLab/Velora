// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input.Manipulations
{
    internal struct VectorF
    {
        private float x;
        private float y;

        public VectorF(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public float X
        {
            get { return x; }
            set { x = value; }
        }

        public float Y
        {
            get { return y; }
            set { y = value; }
        }

        #region Conversion

        public static explicit operator PointF(VectorF vector)
        {
            return new PointF(vector.x, vector.y);
        }

        #endregion

        #region Negation

        public static VectorF operator -(VectorF vector)
        {
            return new VectorF(-vector.x, -vector.y);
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

        public static bool operator !=(VectorF vector1, VectorF vector2)
        {
            return (vector1.x != vector2.x || vector1.y != vector2.y);
        }

        public static bool operator ==(VectorF vector1, VectorF vector2)
        {
            return (vector1.x == vector2.x && vector1.y == vector2.y);
        }

        public override bool Equals(object o)
        {
            if (o is VectorF)
            {
                return (VectorF)o == this;
            }
            return false;
        }

#if false // unused
        public static bool Equals(VectorF vector1, VectorF vector2)
        {
            return vector1 == vector2;
        }

        public bool Equals(VectorF value)
        {
            return value == this;
        }
#endif

        #endregion

        #region Addition

        public static VectorF operator +(VectorF vector1, VectorF vector2)
        {
            return new VectorF(vector1.x + vector2.x, vector1.y + vector2.y);
        }

        public static PointF operator +(VectorF vector, PointF point)
        {
            return new PointF(point.X + vector.x, point.Y + vector.y);
        }

#if false // unused
        public static VectorF Add(VectorF vector1, VectorF vector2)
        {
            return vector1 + vector2;
        }

        public static PointF Add(VectorF vector, PointF point)
        {
            return vector + point;
        }
#endif

        #endregion

        #region Subtraction

        public static VectorF operator -(VectorF vector1, VectorF vector2)
        {
            return new VectorF(vector1.x - vector2.x, vector1.y - vector2.y);
        }

#if false // unused
        public static VectorF Subtract(VectorF vector1, VectorF vector2)
        {
            return vector1 - vector2;
        }
#endif

        #endregion

        #region Scaling

        public static VectorF operator *(float scalar, VectorF vector)
        {
            return new VectorF(vector.x * scalar, vector.y * scalar);
        }

        public static VectorF operator *(VectorF vector, float scalar)
        {
            return new VectorF(vector.x * scalar, vector.y * scalar);
        }

        public static VectorF operator /(VectorF vector, float scalar)
        {
            return new VectorF(vector.x / scalar, vector.y / scalar);
        }

#if false // unused
        public static VectorF Multiply(float scalar, VectorF vector)
        {
            return scalar * vector;
        }

        public static VectorF Multiply(VectorF vector, float scalar)
        {
            return vector * scalar;
        }

        public static VectorF Divide(VectorF vector, float scalar)
        {
            return vector / scalar;
        }
#endif

        #endregion

        #region Dot-Product

        public static float operator *(VectorF vector1, VectorF vector2)
        {
            return (vector1.x * vector2.x) + (vector1.y * vector2.y);
        }

#if false // unused
        public static float Multiply(VectorF vector1, VectorF vector2)
        {
            return vector1 * vector2;
        }
#endif

        #endregion

        #region Magnitude

        public float Length
        {
            get
            {
                return (float)Math.Sqrt(LengthSquared);
            }
        }

        public float LengthSquared
        {
            get
            {
                return this * this;
            }
        }

        public void Normalize()
        {
            float length = Length;
            x /= length;
            y /= length;
        }

        #endregion

        #region Vector Operations

#if false // unused
        public static float CrossProduct(VectorF vector1, VectorF vector2)
        {
            return (vector1.x * vector2.y) - (vector1.y * vector2.x);
        }

        public static float Determinant(VectorF vector1, VectorF vector2)
        {
            // In the case of two 2D vectors, the determinant is the cross-product.
            return CrossProduct(vector1, vector2);
        }
#endif

        public static float AngleBetween(VectorF vector1, VectorF vector2)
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
            return (float)angle;
        }

        #endregion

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
