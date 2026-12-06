// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Runtime.InteropServices;

internal partial class Interop
{
    internal partial class WinMM
    {
#if WPF_XPLAT
        public static int mmioAscend(IntPtr hMIO, MMCKINFO lpck, int flags)
        {
            return default;
        }
#else
        [DllImport(Libraries.WinMM, ExactSpelling = true)]
        public static extern int mmioAscend(IntPtr hMIO, MMCKINFO lpck, int flags);
#endif
    }
}
