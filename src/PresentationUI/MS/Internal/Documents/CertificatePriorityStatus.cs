// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.Documents
{
    internal enum CertificatePriorityStatus
    {
        Ok,

        Corrupted,

        CannotBeVerified,

        IssuerNotTrusted,

        Revoked,

        Expired,

        NoCertificate,

        Verifying,

    }
}
