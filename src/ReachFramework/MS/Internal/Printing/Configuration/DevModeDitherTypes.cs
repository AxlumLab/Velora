// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
All rights reserved.

--*/

namespace MS.Internal.Printing.Configuration
{
    internal static class DevModeDitherTypes
    {
        public static readonly uint DMDITHER_NONE = 0x00000001;

        public static readonly uint DMDITHER_COARSE = 0x00000002;

        public static readonly uint DMDITHER_FINE = 0x00000003;

        public static readonly uint DMDITHER_LINEART = 0x00000004;

        public static readonly uint DMDITHER_ERRORDIFFUSION = 0x00000005;

        public static readonly uint DMDITHER_GRAYSCALE = 0x0000000A;
    }
}