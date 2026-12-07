// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: IDigSigProvider is a facade to the XPS Document signature implementation.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography.X509Certificates;

namespace MS.Internal.Documents
{
    internal interface IDigitalSignatureProvider
{
    #region Methods
    //--------------------------------------------------------------------------
    // Methods
    //--------------------------------------------------------------------------

    Guid AddRequestSignature(DigitalSignature digitalSignature);

    IList<X509Certificate2> GetAllCertificates();

    IDictionary<X509Certificate2, CertificatePriorityStatus> GetCertificateStatus(IList<X509Certificate2> certificates);

    void RemoveRequestSignature(Guid spotId);

    void SignDocument(DigitalSignature digitalSignature);

    void UnsignDocument(Guid id);

    void VerifySignatures();

    #endregion Methods

    #region Properties
    //--------------------------------------------------------------------------
    // Properties
    //--------------------------------------------------------------------------

    bool HasRequests { get; }

    bool IsSigned { get; }

    bool IsSignable { get; }

    ReadOnlyCollection<DigitalSignature> Signatures { get; }
    #endregion Properties
}
}
