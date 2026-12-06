// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  This is a structure representing a revocation point, as it is being defined by the 
//  DRMGetRevocationPoint DRMSetRevocationPoint   MS DRM SDK functions.

namespace MS.Internal.Security.RightsManagement;

internal class RevocationPoint
{
    internal string Id { get; set; }

    internal string IdType { get; set; }

    internal Uri Url { get; set; }

    internal SystemTime Frequency { get; set; }

    internal string Name { get; set; }

    internal string PublicKey { get; set; }
}