// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics;

namespace System.Windows.Input.Manipulations
{
    internal static class Validations
    {
        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static void CheckFinite(float value, string paramName)
        {
            Debug.Assert(paramName != null);
            if (!IsFinite(value))
            {
                throw Exceptions.ValueMustBeFinite(paramName, value);
            }
        }

        public static bool IsFiniteOrNaN(float value)
        {
            return float.IsNaN(value) || !float.IsInfinity(value);
        }

        public static void CheckFiniteOrNaN(float value, string paramName)
        {
            Debug.Assert(paramName != null);
            if (!IsFiniteOrNaN(value))
            {
                throw Exceptions.ValueMustBeFiniteOrNaN(paramName, value);
            }
        }

        public static bool IsFiniteNonNegative(float value)
        {
            return !float.IsInfinity(value) && !float.IsNaN(value) && (value >= 0);
        }

        public static void CheckFiniteNonNegative(float value, string paramName)
        {
            if (!IsFiniteNonNegative(value))
            {
                throw Exceptions.ValueMustBeFiniteNonNegative(paramName, value);
            }
        }
    }
}
