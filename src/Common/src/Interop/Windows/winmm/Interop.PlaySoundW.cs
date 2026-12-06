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
        public static bool PlaySoundW(string soundName, IntPtr hmod, int soundFlags)
        {
            return default;
        }
#else
        [DllImport(Libraries.WinMM, ExactSpelling = true, CharSet = CharSet.Unicode)]
        public static extern bool PlaySoundW(string soundName, IntPtr hmod, int soundFlags);
#endif

#if WPF_XPLAT
        public static bool PlaySoundW(byte[] soundData, IntPtr hmod, int soundFlags)
        {
            return default;
        }
#else
        [DllImport(Libraries.WinMM, ExactSpelling = true)]
        public static extern bool PlaySoundW(byte[] soundData, IntPtr hmod, int soundFlags);
#endif
    }
}
