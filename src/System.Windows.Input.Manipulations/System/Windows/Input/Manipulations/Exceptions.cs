// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics;
using System.Globalization;

namespace System.Windows.Input.Manipulations
{
    internal static class Exceptions
    {
        public static Exception ValueMustBeFinite(string paramName, object value)
        {
            return ArgumentOutOfRange(paramName, value, SR.ValueMustBeFinite);
        }

        public static Exception ValueMustBeFiniteOrNaN(string paramName, object value)
        {
            return ArgumentOutOfRange(paramName, value, SR.ValueMustBeFiniteOrNaN);
        }

        public static Exception ValueMustBeFiniteNonNegative(string paramName, object value)
        {
            return ArgumentOutOfRange(paramName, value, SR.ValueMustBeFiniteNonNegative);
        }

        public static Exception IllegalPivotRadius(string paramName, object value)
        {
            return ArgumentOutOfRange(paramName, value, SR.IllegalPivotRadius);
        }

        public static Exception IllegialInertiaRadius(string paramName, object value)
        {
            return ArgumentOutOfRange(paramName, value, SR.InertiaProcessorInvalidRadius);
        }

        public static Exception InvalidTimestamp(string paramName, long value)
        {
            return ArgumentOutOfRange(paramName, value, SR.InvalidTimestamp);
        }

        public static Exception ArgumentOutOfRange(string paramName, object value)
        {
            return ArgumentOutOfRange(paramName, value, SR.ArgumentOutOfRange);
        }

        public static Exception OnlyProportionalExpansionSupported(
            string paramName1,
            string paramName2)
        {
            Debug.Assert(paramName1 != null);
            Debug.Assert(paramName2 != null);
            return new NotSupportedException(Format(
                SR.OnlyProportionalExpansionSupported,
                paramName1,
                paramName2));
        }

        public static Exception InertiaParametersUnspecified2(
            string paramName1,
            string paramName2)
        {
            Debug.Assert(paramName1 != null);
            Debug.Assert(paramName2 != null);
            return new InvalidOperationException(Format(
                SR.InertiaParametersUnspecified2,
                paramName1,
                paramName2));
        }

        public static Exception InertiaParametersUnspecified1and2(
            string paramName1,
            string paramName2a,
            string paramName2b)
        {
            Debug.Assert(paramName1 != null);
            Debug.Assert(paramName2a != null);
            Debug.Assert(paramName2b != null);
            return new InvalidOperationException(Format(
                SR.InertiaParametersUnspecified1and2,
                paramName1,
                paramName2a,
                paramName2b));
        }

        public static Exception CannotChangeParameterDuringInertia(string paramName)
        {
            return new InvalidOperationException(Format(
                SR.CannotChangeParameterDuringInertia,
                paramName));
        }

        public static Exception NoInertiaVelocitiesSpecified(
            string linearVelocityXParamName,
            string linearVelocityYParamName,
            string angularVelocityParamName,
            string expansionVelocityXParamName,
            string expansionVelocityYParamName)
        {
            return new InvalidOperationException(Format(
                SR.NoInertiaVelocitiesSpecified,
                linearVelocityXParamName,
                linearVelocityYParamName,
                angularVelocityParamName,
                expansionVelocityXParamName,
                expansionVelocityYParamName));
        }

        private static ArgumentOutOfRangeException ArgumentOutOfRange(
            string paramName,
            object value,
            string messageFormat)
        {
            Debug.Assert(paramName != null);
            Debug.Assert(messageFormat != null);

            string valueName = IsPropertyName(paramName) ? "value" : paramName;
            string message = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                messageFormat,
                paramName);
            return new ArgumentOutOfRangeException(valueName, value, message);
        }

        private static bool IsPropertyName(string paramName)
        {
            Debug.Assert(paramName != null);
            Debug.Assert(paramName.Length > 0);

            // We use capital letters to indicate property names. The
            // following code is culture-unsafe, and thus would be wholly
            // inappropriate for any string either taken from a user or from
            // localized SR.  We're only using it for hard-coded parameter
            // names from our own code, however, so this is fine.
            char firstLetter = paramName[0];
            return (firstLetter >= 'A') && (firstLetter <= 'Z');
        }

        private static string Format(string format, params ReadOnlySpan<object> args)
        {
            Debug.Assert(format != null);
            return string.Format(CultureInfo.CurrentCulture, format, args);
        }
    }
}
