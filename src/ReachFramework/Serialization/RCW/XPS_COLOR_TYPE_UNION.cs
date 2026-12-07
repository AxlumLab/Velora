// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{

    [ComConversionLoss]
    [StructLayout(LayoutKind.Explicit, Pack = 4, Size = 40)]
    internal struct XPS_COLOR_TYPE_UNION
    {
        [FieldOffset(0)]
        internal XPS_SRGB_COLOR sRGB;

        [FieldOffset(0)]
        internal XPS_SCRGB_COLOR scRGB;
    }
}
