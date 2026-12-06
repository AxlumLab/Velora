// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.IO.Compression;

internal static partial class ZLibNative
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct ZStream
    {
        internal IntPtr nextIn; //Bytef    *next_in;  /* next input byte */
        internal IntPtr nextOut; //Bytef    *next_out; /* next output byte should be put there */
        internal IntPtr msg; //char     *msg;      /* last error message, NULL if no error */
        internal IntPtr state; //struct internal_state FAR *state; /* not visible by applications */


        internal uint availIn; //uInt     avail_in;  /* number of bytes available at next_in */
        internal uint availOut; //uInt     avail_out; /* remaining free space at next_out */
    }
}