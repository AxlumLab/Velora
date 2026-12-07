// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct XPS_SRGB_COLOR
    {
        public byte alpha;

        public byte red;

        public byte green;

        public byte blue;
    }
}
