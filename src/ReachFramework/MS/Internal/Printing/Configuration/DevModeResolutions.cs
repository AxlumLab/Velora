// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
All rights reserved.

--*/

namespace MS.Internal.Printing.Configuration
{
    internal static class DevModeResolutions
    {
        public static bool IsCustom(short xResolution)
        {
            return xResolution > 0;
        }

        public const short DMRES_HIGH = unchecked((short)0xFFFC);

        public const short DMRES_MEDIUM = unchecked((short)0xFFFD);

        public const short DMRES_LOW = unchecked((short)0xFFFE);

        public const short DMRES_DRAFT = unchecked((short)0xFFFF);
    }
}