// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input.Manipulations
{
    public sealed class InertiaTranslationBehavior2D : InertiaParameters2D
    {
        private const string desiredDecelerationName = "DesiredDeceleration";
        private const string desiredDisplacementName = "DesiredDisplacement";
        private const string initialVelocityXName = "InitialVelocityX";
        private const string initialVelocityYName = "InitialVelocityY";

        private float desiredDeceleration = float.NaN;
        private float desiredDisplacement = float.NaN;
        private float initialVelocityX = float.NaN;
        private float initialVelocityY = float.NaN;

        public float DesiredDeceleration
        {
            get { return this.desiredDeceleration; }
            set
            {
                Validations.CheckFiniteNonNegative(value, desiredDecelerationName);
                ProtectedChangeProperty(
                    () => value == this.desiredDeceleration,
                    () => { this.desiredDeceleration = value; this.desiredDisplacement = float.NaN; },
                    desiredDecelerationName);
            }
        }

        public float DesiredDisplacement
        {
            get { return this.desiredDisplacement; }
            set
            {
                Validations.CheckFiniteNonNegative(value, desiredDisplacementName);
                ProtectedChangeProperty(
                    () => value == this.desiredDisplacement,
                    () => { this.desiredDisplacement = value; this.desiredDeceleration = float.NaN; },
                    desiredDisplacementName);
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

            if (float.IsNaN(this.desiredDeceleration) && float.IsNaN(this.desiredDisplacement))
            {
                throw Exceptions.InertiaParametersUnspecified2(
                    SubpropertyName(desiredDecelerationName),
                    SubpropertyName(desiredDisplacementName));
            }
        }

        private static string SubpropertyName(string propertyName)
        {
            return "TranslationBehavior." + propertyName;
        }
    }
}
