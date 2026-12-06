// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Media.Animation;

namespace System.Windows.Media.Animation
{
    public enum FillBehavior
    {
        HoldEnd,

#if IMPLEMENTED // Uncomment when implemented
        HoldBegin,

        HoldBeginAndEnd

#endif

        Stop
    }
}

namespace MS.Internal
{
    internal static partial class TimeEnumHelper
    {
        private const int c_maxFillBehavior = (int)FillBehavior.Stop;

        internal static bool IsValidFillBehavior(FillBehavior value)
        {
            return 0 <= value && (int)value <= c_maxFillBehavior;
        }
    }
}