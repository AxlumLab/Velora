// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations
{
    public sealed class ManipulationPivot2D : ManipulationParameters2D
    {
        private float x = float.NaN;
        private float y = float.NaN;
        private float radius = float.NaN;

        [SuppressMessage("Microsoft.Naming", "CA1704:IdentifiersShouldBeSpelledCorrectly", MessageId = "X", Justification = "This is actually the best name for the parameter")]
        public float X
        {
            get { return this.x; }
            set
            {
                Validations.CheckFiniteOrNaN(value, "X");
                this.x = value;
            }
        }

        [SuppressMessage("Microsoft.Naming", "CA1704:IdentifiersShouldBeSpelledCorrectly", MessageId = "Y", Justification = "This is actually the best name for the parameter")]
        public float Y
        {
            get { return this.y; }
            set
            {
                Validations.CheckFiniteOrNaN(value, "Y");
                this.y = value;
            }
        }

        public float Radius
        {
            get { return this.radius; }
            set
            {
                CheckPivotRadius(value, "Radius");
                this.radius = value;
            }
        }

        internal bool HasPosition
        {
            get
            {
                return !float.IsNaN(this.x) && !float.IsNaN(this.y);
            }
        }

        internal override void Set(ManipulationProcessor2D processor)
        {
            Debug.Assert(processor != null);
            processor.Pivot = this;
        }

        private static void CheckPivotRadius(float value, string paramName)
        {
            if (!float.IsNaN(value) && (float.IsInfinity(value) || (value < 1.0F)))
            {
                throw Exceptions.IllegalPivotRadius(paramName, value);
            }
        }
    }
}
