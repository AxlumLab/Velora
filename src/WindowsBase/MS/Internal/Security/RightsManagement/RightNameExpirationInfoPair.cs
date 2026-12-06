// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Structure that keeps Right name as a string not as enum, so it can be used to carry 
//  names that are not part of the ContentRights enum. 

namespace MS.Internal.Security.RightsManagement;

internal class RightNameExpirationInfoPair
{
    internal RightNameExpirationInfoPair(string rightName, DateTime validFrom, DateTime validUntil)
    {
        Debug.Assert(rightName != null);

        RightName = rightName;
        ValidFrom = validFrom;
        ValidUntil = validUntil;
    }

    internal string RightName { get; }

    internal DateTime ValidFrom { get; }

    internal DateTime ValidUntil { get; }
}