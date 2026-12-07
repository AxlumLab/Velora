// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
All rights reserved.

--*/

namespace MS.Internal.Printing.Configuration
{
    internal static class DevModeMediaTypes
    {
        public static bool IsCustom(short mediaTypeCode)
        {
            return mediaTypeCode >= DMMEDIA_USER;
        }

        public const uint DMMEDIA_STANDARD = 0x0001;

        public const uint DMMEDIA_TRANSPARENCY = 0x0002;

        public const uint DMMEDIA_GLOSSY = 0x0003;

        private static readonly uint DMMEDIA_USER = 0x100;
    }
}