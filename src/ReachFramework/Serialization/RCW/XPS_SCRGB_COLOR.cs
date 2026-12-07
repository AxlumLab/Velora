// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct XPS_SCRGB_COLOR
    {
        public float alpha;

        public float red;

        public float green;

        public float blue;
    }
}
