// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
All rights reserved.

--*/

namespace MS.Internal.Printing.Configuration
{
    internal enum DeviceCapability : short
    {
        DC_FIELDS = 1,

        DC_PAPERS = 2,

        DC_PAPERSIZE = 3,

        DC_MINEXTENT = 4,

        DC_MAXEXTENT = 5,

        DC_BINS = 6,

        DC_DUPLEX = 7,

        DC_SIZE = 8,

        DC_EXTRA = 9,

        DC_VERSION = 10,

        DC_DRIVER = 11,

        DC_BINNAMES = 12,

        DC_ENUMRESOLUTIONS = 13,

        DC_TRUETYPE = 15,

        DC_PAPERNAMES = 16,

        DC_ORIENTATION = 17,

        DC_COPIES = 18,

        DC_COLLATE = 22,

        DC_MEDIAREADY = 29,

        DC_STAPLE = 30,

        DC_COLORDEVICE = 32,

        DC_NUP = 33,

        DC_MEDIATYPENAMES = 34,

        DC_MEDIATYPES = 35,
    }
}
