// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input.Manipulations
{
    public sealed class InertiaExpansionBehavior2D : InertiaParameters2D
    {
        private const string initialRadiusName = "InitialRadius";
        private const string desiredDecelerationName = "DesiredDeceleration";
        private const string desiredExpansionXName = "DesiredExpansionX";
        private const string desiredExpansionYName = "DesiredExpansionY";
        private const string initialVelocityXName = "InitialVelocityX";
        private const string initialVelocityYName = "InitialVelocityY";

        private float initialRadius = 1;
        private float desiredDeceleration = float.NaN;
        private float desiredExpansionX = float.NaN;
        private float desiredExpansionY = float.NaN;
        private float initialVelocityX = float.NaN;
        private float initialVelocityY = float.NaN;

        public float InitialRadius
        {
            get
            {
                return this.initialRadius;
            }
            set
            {
                CheckRadius(value, initialRadiusName);
                ProtectedChangeProperty(
                    () => value == this.initialRadius,
                    () => this.initialRadius = value,
                    initialRadiusName);
            }
        }

        public float DesiredDeceleration
        {
            get { return this.desiredDeceleration; }
            set
            {
                Validations.CheckFiniteNonNegative(value, desiredDecelerationName);
                ProtectedChangeProperty(
                    () => value == this.desiredDeceleration,
                    () => { this.desiredDeceleration = value; this.desiredExpansionX = this.desiredExpansionY = float.NaN; },
                    desiredDecelerationName);
            }
        }

        public float DesiredExpansionX
        {
            get { return this.desiredExpansionX; }
            set
            {
                Validations.CheckFiniteNonNegative(value, desiredExpansionXName);
                ProtectedChangeProperty(
                    () => (value == this.desiredExpansionX),
                    () => { this.desiredExpansionX = value; this.desiredDeceleration = float.NaN; },
                    desiredExpansionXName);
            }
        }

        public float DesiredExpansionY
        {
            get { return this.desiredExpansionY; }
            set
            {
                Validations.CheckFiniteNonNegative(value, desiredExpansionYName);
                ProtectedChangeProperty(
                    () => (value == this.desiredExpansionY),
                    () => { this.desiredExpansionY = value; this.desiredDeceleration = float.NaN; },
                    desiredExpansionYName);
            }
        }

        public float InitialVelocityX
        {
            get { return this.initialVelocityX; }
            set
            {
                Validations.CheckFinite(value, initialVelocityXName);
                ProtectedChangeProperty(
                    () => value == this.initialVelocityX,
                    () => this.initialVelocityX = value,
                    initialVelocityXName);
            }
        }

        public float InitialVelocityY
        {
            get { return this.initialVelocityY; }
            set
            {
                Validations.CheckFinite(value, initialVelocityYName);
                ProtectedChangeProperty(
                    () => value == this.initialVelocityY,
                    () => this.initialVelocityY = value,
                    initialVelocityYName);
            }
        }

        internal void CheckValid()
        {
            if (float.IsNaN(this.initialVelocityX) && float.IsNaN(this.initialVelocityY))
            {
                // Velocity is unspecified, so no inertia will occur. This is
                // a valid state.
                return;
            }

            // X and Y components must match.
            if (this.initialVelocityX != this.initialVelocityY)
            {
                throw Exceptions.OnlyProportionalExpansionSupported(
                    SubpropertyName(initialVelocityXName),
                    SubpropertyName(initialVelocityYName));
            }
            if (!float.IsNaN(this.desiredExpansionX)
                && !float.IsNaN(this.desiredExpansionY)
                && (this.desiredExpansionX != this.desiredExpansionY))
            {
                throw Exceptions.OnlyProportionalExpansionSupported(
                    SubpropertyName(desiredExpansionXName),
                    SubpropertyName(desiredExpansionYName));
            }

            // Must specify either deceleration or desired expansion.
            if (float.IsNaN(this.desiredDeceleration)
                && (float.IsNaN(this.desiredExpansionX) || float.IsNaN(this.desiredExpansionY)))
            {
                throw Exceptions.InertiaParametersUnspecified1and2(
                    SubpropertyName(desiredDecelerationName),
                    SubpropertyName(desiredExpansionXName),
                    SubpropertyName(desiredExpansionYName));
            }
        }

        private static string SubpropertyName(string paramName)
        {
            return "ExpansionBehavior." + paramName;
        }

        private static void CheckRadius(float value, string paramName)
        {
            if (value < 1 || double.IsInfinity(value) || double.IsNaN(value))
            {
                throw Exceptions.IllegialInertiaRadius(paramName, value);
            }
        }

    }
}
