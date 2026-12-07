// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input.Manipulations
{
    public sealed class InertiaRotationBehavior2D : InertiaParameters2D
    {
        private const string desiredDecelerationName = "DesiredDeceleration";
        private const string desiredRotationName = "DesiredRotation";
        private const string initialVelocityName = "InitialVelocity";

        private float desiredDeceleration = float.NaN;
        private float desiredRotation = float.NaN;
        private float initialVelocity = float.NaN;

        public float DesiredDeceleration
        {
            get { return this.desiredDeceleration; }
            set
            {
                Validations.CheckFiniteNonNegative(value, desiredDecelerationName);
                ProtectedChangeProperty(
                    () => value == this.desiredDeceleration,
                    () => { this.desiredDeceleration = value; this.desiredRotation = float.NaN; },
                    desiredDecelerationName);
            }
        }

        public float DesiredRotation
        {
            get { return this.desiredRotation; }
            set
            {
                Validations.CheckFiniteNonNegative(value, desiredRotationName);
                ProtectedChangeProperty(
                    () => value == this.desiredRotation,
                    () => { this.desiredRotation = value; this.desiredDeceleration = float.NaN; },
                    desiredRotationName);
            }
        }

        public float InitialVelocity
        {
            get { return this.initialVelocity; }
            set
            {
                Validations.CheckFinite(value, initialVelocityName);
                ProtectedChangeProperty(
                    () => value == this.initialVelocity,
                    () => this.initialVelocity = value,
                    initialVelocityName);
            }
        }

        internal void CheckValid()
        {
            if (float.IsNaN(this.initialVelocity))
            {
                // Velocity is unspecified, so no inertia will occur. This is
                // a valid state.
                return;
            }

            if (float.IsNaN(this.desiredDeceleration) && float.IsNaN(this.desiredRotation))
            {
                throw Exceptions.InertiaParametersUnspecified2(
                    SubpropertyName(desiredDecelerationName),
                    SubpropertyName(desiredRotationName));
            }
        }

        private static string SubpropertyName(string paramName)
        {
            return "RotationBehavior." + paramName;
        }
    }
}
