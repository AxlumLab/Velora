// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Security.Cryptography.Xml;
using System.Security.Cryptography.X509Certificates;
using MS.Internal.IO.Packaging;
using System.Collections.ObjectModel;

namespace System.IO.Packaging
{
    public enum VerifyResult : int
    {
        Success,               // signature valid
    
        InvalidSignature,      // hash incorrect
    
        CertificateRequired,   // no certificate is embedded in container - caller must provide one
    
        InvalidCertificate,    // certificate problem - verify does not fully verify cert
    
        ReferenceNotFound,     // signature failed because a part is missing
    
        NotSigned               // no signatures were found
    }

    public class PackageDigitalSignature
    {
        public ReadOnlyCollection<Uri> SignedParts
        {
            get 
            {
                ThrowIfInvalidated();

                // wrap in read-only collection to protect against alteration
                if (_signedParts == null)
                    _signedParts = new ReadOnlyCollection<Uri>(_processor.PartManifest);

                return _signedParts;
            }
        }

        public ReadOnlyCollection<PackageRelationshipSelector> SignedRelationshipSelectors
        {
            get
            {
                ThrowIfInvalidated();

                // wrap in read-only collection to protect against alteration
                if (_signedRelationshipSelectors == null)
                    _signedRelationshipSelectors = new ReadOnlyCollection<PackageRelationshipSelector>(_processor.RelationshipManifest);

                return _signedRelationshipSelectors;
            }
        }

        public PackagePart SignaturePart
        {
            get
            {
                ThrowIfInvalidated();

                return _processor.SignaturePart;
            }
        }

        public X509Certificate Signer 
        {
            get
            {
                ThrowIfInvalidated();

                return _processor.Signer;
            }
        }
 
        public DateTime SigningTime
        {
            get
            {
                ThrowIfInvalidated();

                return _processor.SigningTime;
            }
        }

        public String TimeFormat
        {
            get
            {
                ThrowIfInvalidated();

                return _processor.TimeFormat;
            }
        }

        public byte[] SignatureValue
        {
            get
            {
                ThrowIfInvalidated();

                return _processor.SignatureValue;
            }
        }

        public String SignatureType
        {
            get
            {
                ThrowIfInvalidated();

                return XmlDigitalSignatureProcessor.ContentType.ToString();
            }
        }

        public Signature Signature
        {
            get
            {
                ThrowIfInvalidated();
                return _processor.Signature;
            }
            set
            {
                ThrowIfInvalidated();
                ArgumentNullException.ThrowIfNull(value);

                _processor.Signature = value;
            }
        }

        public CertificateEmbeddingOption CertificateEmbeddingOption
        {
            get
            {
                ThrowIfInvalidated();

                if (GetCertificatePart() == null)
                {
                    if (Signer == null)
                    {
                        return CertificateEmbeddingOption.NotEmbedded;
                    }
                    else
                    {
                        return CertificateEmbeddingOption.InSignaturePart;
                    }
                }
                else
                {
                    return CertificateEmbeddingOption.InCertificatePart;
                }
            }
        }
        
        public List<String> GetPartTransformList(Uri partName)
        {
            ThrowIfInvalidated();

            // no need to clone this for return as it's already a single-use collection
            return _processor.GetPartTransformList(partName);
        }
        
        public VerifyResult Verify()
        {
            ThrowIfInvalidated();

            if (Signer == null)
                return VerifyResult.CertificateRequired;

            return Verify(Signer);
        }

        public VerifyResult Verify(X509Certificate signingCertificate)
        {
            ThrowIfInvalidated();

            VerifyResult result = VerifyResult.NotSigned;

            ArgumentNullException.ThrowIfNull(signingCertificate);

            // Check for part existence
            foreach (Uri partUri in SignedParts)
            {
                // check if they exist
                if (!_manager.Package.PartExists(partUri))
                {
                    return VerifyResult.ReferenceNotFound;
                }
            }

            // convert to Ex variant that has more functionality
            if (signingCertificate is not X509Certificate2 certificate)
                certificate = new X509Certificate2(signingCertificate.Handle);

            // verify
            if (_processor.Verify(certificate))
                result = VerifyResult.Success;
            else
                result = VerifyResult.InvalidSignature;

            return result;
        }


        internal PackageDigitalSignature(
            PackageDigitalSignatureManager manager, 
            XmlDigitalSignatureProcessor processor)
        {
            Debug.Assert(processor.PackageSignature == null, "Logic Error: one processor per-signature");
            _manager = manager;
            _processor = processor;
//            _processor.PackageSignature = this;
        }

        internal PackageDigitalSignature(
            PackageDigitalSignatureManager manager,
            PackagePart signaturePart)
        {
            _manager = manager;
            _processor = new XmlDigitalSignatureProcessor(manager, signaturePart, this);
        }

        internal void Invalidate()
        {
            _invalid = true;
        }

        internal CertificatePart GetCertificatePart()
        {
            // lazy init
            if (_certificatePart == null && !_alreadyLookedForCertPart)
            {
                PackageRelationshipCollection relationships = SignaturePart.GetRelationshipsByType(
                    CertificatePart.RelationshipType);
                foreach (PackageRelationship relationship in relationships)
                {
                    // don't resolve if external
                    if (relationship.TargetMode != TargetMode.Internal)
                        throw new FileFormatException(SR.PackageSignatureCorruption);

                    Uri resolvedUri = PackUriHelper.ResolvePartUri(SignaturePart.Uri, relationship.TargetUri);

                    // don't create if it doesn't exist
                    if (!_manager.Package.PartExists(resolvedUri))
                    {
                        continue;
                    }

                    // find the cert
                    _certificatePart = new CertificatePart(_manager.Package, resolvedUri);
                    break;
                }
                _alreadyLookedForCertPart = true;
            }
            
            return _certificatePart;
        }
        
        internal void SetCertificatePart(CertificatePart certificatePart)
        {
            Debug.Assert(certificatePart != null, "Logic Error: Not expecting setting certificate part to null on digital signature");
            _certificatePart = certificatePart;
        }



        private void ThrowIfInvalidated()
        {
            if (_invalid)
                throw new InvalidOperationException(SR.SignatureDeleted);
        }


        private PackageDigitalSignatureManager                     _manager;
        private XmlDigitalSignatureProcessor                       _processor;
        private CertificatePart                                    _certificatePart;
        private ReadOnlyCollection<Uri>                            _signedParts;
        private ReadOnlyCollection<PackageRelationshipSelector>    _signedRelationshipSelectors;
        private bool                                               _alreadyLookedForCertPart;
        private bool                                               _invalid;   // have we been invalidated?
    }
}

