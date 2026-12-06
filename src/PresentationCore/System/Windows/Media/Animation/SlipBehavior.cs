// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Media.Animation;

namespace System.Windows.Media.Animation
{
    public enum SlipBehavior
    {
        Grow,

        Slip
    }
}

namespace MS.Internal
{
    internal static partial class TimeEnumHelper
    {
        private const int c_maxSlipBehavior = (int)SlipBehavior.Slip;

        internal static bool IsValidSlipBehavior(SlipBehavior value)
        {
            return 0 <= value && (int)value <= c_maxSlipBehavior;
        }
    }
}