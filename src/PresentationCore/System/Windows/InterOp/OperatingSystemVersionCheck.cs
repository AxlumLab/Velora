// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Interop;

internal static class OperatingSystemVersionCheck
{
    internal static bool IsVersionOrLater(OperatingSystemVersion version)
    {
        int major;
        int minor;
        var platform = PlatformID.Win32NT;
        switch (version)
        {
            case OperatingSystemVersion.Windows8:
                major = 6;
                minor = 2;
                break;

            case OperatingSystemVersion.Windows7:
                major = 6;
                minor = 1;
                break;

            case OperatingSystemVersion.WindowsVista:
                major = 6;
                minor = 0;
                break;

            case OperatingSystemVersion.WindowsXPSP2:
            default:
                major = 5;
                minor = 1;
                break;
        }

        var os = Environment.OSVersion;
        return os.Platform == platform &&
               ((os.Version.Major == major && os.Version.Minor >= minor) || os.Version.Major > major);
    }
}