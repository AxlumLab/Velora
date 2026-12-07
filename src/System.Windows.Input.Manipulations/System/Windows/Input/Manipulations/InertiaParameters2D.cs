// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics;

namespace System.Windows.Input.Manipulations
{
    public abstract class InertiaParameters2D
    {
        internal event Action<InertiaParameters2D, string> Changed;

        internal void ProtectedChangeProperty(Func<bool> isEqual, Action setNewValue, string paramName)
        {
            Debug.Assert(isEqual != null);
            Debug.Assert(setNewValue != null);
            Debug.Assert(paramName != null);

            if (!isEqual())
            {
                setNewValue();
                if (Changed != null)
                {
                    Changed(this, paramName);
                }
            }
        }

        internal InertiaParameters2D()
        {
        }
    }
}
