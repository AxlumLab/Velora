// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace MS.Win32;

internal static class WinInet
{
    internal static Uri InternetCacheFolder
    {
        get
        {
            // copied value 260 from orginal implementation in BitmapDownload.cs 
            const int maxPathSize = 260;
            const uint fieldControl = maxPathSize;

            NativeMethods.InternetCacheConfigInfo icci =
                new()
                {
                    CachePath = new string(new char[maxPathSize])
                };

            var size = (uint)Marshal.SizeOf(icci);
            icci.dwStructSize = size;

            var passed = UnsafeNativeMethods.GetUrlCacheConfigInfo(
                ref icci,
                ref size,
                fieldControl);

            if (!passed)
            {
                var hr = Marshal.GetHRForLastWin32Error();

                if (hr != 0) Marshal.ThrowExceptionForHR(hr);
            }

            return new Uri(icci.CachePath);
        }
    }
}