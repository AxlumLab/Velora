// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Diagnostics;

namespace System.Windows.Input.Manipulations
{
    public class Manipulation2DStartedEventArgs: EventArgs
    {
        private readonly float originX;
        private readonly float originY;

        internal Manipulation2DStartedEventArgs(float originX, float originY)
        {
            Debug.Assert(Validations.IsFinite(originX));
            Debug.Assert(Validations.IsFinite(originY));
            this.originX = originX;
            this.originY = originY;
        }

        public float OriginX
        {
            get
            {
                return this.originX;
            }
        }

        public float OriginY
        {
            get
            {
                return this.originY;
            }
        }
    }
}
