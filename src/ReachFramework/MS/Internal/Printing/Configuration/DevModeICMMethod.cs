// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
All rights reserved.

--*/

namespace MS.Internal.Printing.Configuration
{
    internal enum DevModeICMMethod : uint
    {
        DMICMMETHOD_NONE = 1,

        DMICMMETHOD_SYSTEM = 2,

        ///Specifies that ICM is handled by the device driver.
        DMICMMETHOD_DRIVER = 3,

        DMICMMETHOD_DEVICE = 4
    }
}