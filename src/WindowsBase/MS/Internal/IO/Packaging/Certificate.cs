// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Handles serialization to/from X509 Certificate part (X509v3 = ASN.1 DER format)

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography.X509Certificates;
using MS.Internal.IO.Packaging.Extensions;
// for Stream

namespace MS.Internal.IO.Packaging;

internal class CertificatePart
{
    // certificate part constants

    private static readonly long _maximumCertificateStreamLength = 0x40000; // 4MB

    private readonly PackagePart _part; // part that houses the certificate
    private X509Certificate2 _certificate; // certificate itself

    internal CertificatePart(Package container, Uri partName)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(partName);

        partName = PackUriHelper.ValidatePartUri(partName);

        // create if not found
        if (container.PartExists(partName))
        {
            // open the part
            _part = container.GetPart(partName);

            // ensure the part is of the expected type
            if (!_part.ValidatedContentType().AreTypeAndSubTypeEqual(ContentType))
                throw new FileFormatException(SR.CertificatePartContentTypeMismatch);
        }
        else
        {
            // create the part
            _part = container.CreatePart(partName, ContentType.ToString());
        }
    }

    internal static string RelationshipType { get; } =
        "http://schemas.openxmlformats.org/package/2006/relationships/digital-signature/certificate";

    internal static string PartNamePrefix { get; } = "/package/services/digital-signature/certificate/";

    internal static string PartNameExtension { get; } = ".cer";

    internal static ContentType ContentType { get; } =
        new("application/vnd.openxmlformats-package.digital-signature-certificate");

    internal Uri Uri => _part.Uri;

    internal X509Certificate2 GetCertificate()
    {
        // lazy init
        if (_certificate == null)
        {
            // obtain from the part
            using var s = _part.GetStream();
            if (s.Length > 0)
            {
                // throw if stream is beyond any reasonable length
                if (s.Length > _maximumCertificateStreamLength)
                    throw new FileFormatException(SR.CorruptedData);

                // X509Certificate constructor desires a byte array
                var byteArray = new byte[s.Length];
                PackagingUtilities.ReliableRead(s, byteArray, 0, (int)s.Length);
                _certificate = X509CertificateLoader.LoadCertificate(byteArray);
            }
        }

        return _certificate;
    }

    internal void SetCertificate(X509Certificate2 certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);

        _certificate = certificate;

        // persist to the part
        var byteArray = _certificate.GetRawCertData();

        // FileMode.Create will ensure that the stream will shrink if overwritten
        using var s = _part.GetSeekableStream(FileMode.Create, FileAccess.Write);
        s.Write(byteArray, 0, byteArray.Length);
    }
}