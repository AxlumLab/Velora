// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++

    Abstract:
        This is a wrapper class for the Package Digital Signature
        It provides binding information between the Xps Package and the Digital Signature
        such as what is the root objects signed and what are the signing restrictions


--*/
using System.IO.Packaging;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Collections.ObjectModel;
using System.Xml;
namespace System.Windows.Xps.Packaging
{
    public class XpsDigitalSignature
    {
        public
        XpsDigitalSignature(
            PackageDigitalSignature packageSignature,
            XpsDocument            package
            )
        {
            _packageSignature = packageSignature;
            _package = package;
        }

        #region Public properties

        public
        IXpsFixedDocumentSequenceReader
        SignedDocumentSequence
        {
            get
            {
                IXpsFixedDocumentSequenceReader seqReader = _package.FixedDocumentSequenceReader;
                IXpsFixedDocumentSequenceReader returnReader = null;
                if( seqReader != null )
                {
                    Dictionary<Uri, Uri> dependentList = new Dictionary<Uri,Uri>();

                    List<PackageRelationshipSelector> selectorList =
                        new List<PackageRelationshipSelector>();


                    _package.CollectSelfAndDependents(
                                        dependentList,
                                        selectorList,
                                        XpsDigSigPartAlteringRestrictions.None
                                     );
                    if( CollectionContainsCollection(_packageSignature.SignedParts,
                                                     dependentList.Keys) &&
                        CollectionContainsCollection(dependentList.Keys,
                                                     _packageSignature.SignedParts) &&
                        SelectorListContainsSelectorList(_packageSignature.SignedRelationshipSelectors,
                                                         selectorList )
                      )
                    {
                        returnReader = seqReader;
                    }
                }
                return returnReader;
            }
        }



        public
        bool
        SignatureOriginRestricted
        {
            get
            {   bool restrictedFlag = false;
                foreach( PackageRelationshipSelector selector in _packageSignature.SignedRelationshipSelectors )
                {
                    if( selector.SourceUri == _package.CurrentXpsManager.GetSignatureOriginUri() &&
                        selector.SelectionCriteria == XpsS0Markup.DitialSignatureRelationshipType )
                    {
                        restrictedFlag = true;
                        break;
                    }
                }
                return restrictedFlag;
            }
        }

        public
        bool
        DocumentPropertiesRestricted
        {
            get
            {   bool restrictedFlag = false;
                foreach( PackageRelationshipSelector selector in _packageSignature.SignedRelationshipSelectors )
                {
                    if( selector.SourceUri == MS.Internal.IO.Packaging.PackUriHelper.PackageRootUri &&
                        selector.SelectionCriteria == XpsS0Markup.CorePropertiesRelationshipType )
                    {
                        restrictedFlag = true;
                        break;
                    }
                }
                return restrictedFlag;
            }
        }


        public
        Guid?
        Id
        {
            get
            {
                Guid? id = null;
                Signature  sig = (Signature)_packageSignature.Signature;
                if( sig != null )
                {
                    try
                    {
                        if (MS.Internal.ReachAppContextSwitches.OptOutOfXpsSignatureIdBindingVerification)
                        {
                            string convertedId = XmlConvert.DecodeName(sig.Id);
                            id = new Guid(convertedId);
                        }
                        else
                        {
                            string rawId = sig.Id;
                            if (!string.IsNullOrEmpty(rawId) && IsSignatureIdBound(sig, rawId))
                            {
                                id = new Guid(XmlConvert.DecodeName(rawId));
                            }
                        }
                    }
                    catch( ArgumentNullException  )
                    {
                        id = null;
                    }
                    catch( FormatException  )
                    {
                        id = null;
                    }
                }
                return id;
            }
        }

        private static bool IsSignatureIdBound(Signature sig, string signatureId)
        {
            Dictionary<string, object> signedObjectIds = new Dictionary<string, object>(StringComparer.Ordinal);
            if (sig.SignedInfo != null)
            {
                foreach (Reference reference in sig.SignedInfo.References)
                {
                    string uri = reference.Uri;
                    if (!string.IsNullOrEmpty(uri) && uri.Length > 1 && uri[0] == '#')
                    {
                        signedObjectIds[uri.Substring(1)] = null;
                    }
                }
            }

            string expectedTarget = "#" + signatureId;
            foreach (System.Security.Cryptography.Xml.DataObject dataObject in sig.ObjectList)
            {
                if (string.IsNullOrEmpty(dataObject.Id) || !signedObjectIds.ContainsKey(dataObject.Id))
                {
                    continue;
                }

                XmlNodeList objectData = dataObject.Data;
                if (objectData == null)
                {
                    continue;
                }

                foreach (XmlNode node in objectData)
                {
                    XmlElement signatureProperties = node as XmlElement;
                    if (signatureProperties == null ||
                        !string.Equals(signatureProperties.LocalName, "SignatureProperties", StringComparison.Ordinal) ||
                        !string.Equals(signatureProperties.NamespaceURI, SignedXml.XmlDsigNamespaceUrl, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (XmlNode propertyNode in signatureProperties.ChildNodes)
                    {
                        XmlElement propertyElement = propertyNode as XmlElement;
                        if (propertyElement != null &&
                            string.Equals(propertyElement.LocalName, "SignatureProperty", StringComparison.Ordinal) &&
                            string.Equals(propertyElement.NamespaceURI, SignedXml.XmlDsigNamespaceUrl, StringComparison.Ordinal) &&
                            string.Equals(propertyElement.GetAttribute("Target"), expectedTarget, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public
        X509Certificate
        SignerCertificate
        {
            get
            {
                return _packageSignature.Signer;
            }
         }


        public
        DateTime
        SigningTime
        {
            get
            {
                return _packageSignature.SigningTime;
             }
        }


        public
        byte[]
        SignatureValue
        {
            get
            {
                return _packageSignature.SignatureValue;
            }
        }

        public
        String
        SignatureType
        {
            get
            {
                 return _packageSignature.SignatureType;
            }
        }

       public
        bool
        IsCertificateAvailable
        {
            get
            {

               return ( _packageSignature.CertificateEmbeddingOption ==
                    CertificateEmbeddingOption.InCertificatePart);
            }
        }
        #endregion Public properties

        #region Public methods

        public
        VerifyResult
        Verify()
        {
            return _packageSignature.Verify();
        }

        public
        VerifyResult
        Verify(X509Certificate certificate)
        {
            return _packageSignature.Verify(certificate);
        }

        public
        X509ChainStatusFlags
        VerifyCertificate()
        {
            return VerifyCertificate(_packageSignature.Signer);
        }
        public
        static
        X509ChainStatusFlags
        VerifyCertificate(X509Certificate certificate)
        {
            return PackageDigitalSignatureManager.VerifyCertificate(certificate);
        }
        #endregion Public methods

        #region Internal property
        internal
        PackageDigitalSignature
        PackageSignature
        {
            get
            {
                return _packageSignature;            }
        }
        #endregion Internal property
        #region Private methods
        private bool CollectionContainsCollection(
            ICollection<Uri> containingCollection,
            ICollection<Uri> containedCollection
            )
        {
            bool contained = true;
            //
            // Convert the containing collection to a hash table
            Dictionary<Uri, Uri> hashTable = new Dictionary<Uri, Uri>();
            foreach( Uri uri in containingCollection )
            {
                hashTable[uri] = uri;
            }

            //
            // Iteratate the contained collection
            // and cofirm existance in the contained collection
            //
            foreach( Uri uri in containedCollection )
            {
                bool isOptional = IsOptional( uri );
                if( !hashTable.ContainsKey( uri )&& !isOptional)
                {
                    contained = false;
                    break;

                }
            }
            return contained;
        }

        private bool IsOptional( Uri uri )
        {
           string contentType =  _package.CurrentXpsManager.MetroPackage.GetPart(uri).ContentType;
           return( OptionalSignedParts.ContainsKey( contentType ) );
        }

        private bool SelectorListContainsSelectorList(
            ReadOnlyCollection<PackageRelationshipSelector> containingCollection,
            List<PackageRelationshipSelector> containedCollection
            )
        {
            bool contained = true;
            //
            // Convert the containing collection to a hash table
            Dictionary<Uri, Dictionary<string, int>> uriHashTable = new Dictionary<Uri, Dictionary<string, int>>();
            foreach (PackageRelationshipSelector selector in containingCollection)
            {
                //
                // If the Source Uri is already in the  hash table
                // pull out the existing  relationship dictionary
                Dictionary<string, int> relHash = null;
                if( uriHashTable.ContainsKey( selector.SourceUri ) )
                {
                    relHash = uriHashTable[selector.SourceUri];
                }
                //
                // Else create a new one and add it into Uri Hash
                //
                else
                {
                    relHash = new Dictionary<string, int>();
                    uriHashTable[selector.SourceUri] = relHash;
                }
                //
                // The value is unused we are using this as a hash table
                //
                relHash[selector.SelectionCriteria] = 0;
            }

            //
            // Iteratate the contained collection
            // and cofirm existance in the contained collection
            //
            foreach (PackageRelationshipSelector selector in containedCollection)
            {
                //
                // If the source Uri is not in the hash this fails
                if (!uriHashTable.ContainsKey(selector.SourceUri))
                {
                    contained = false;
                    break;
                }
                else
                {
                    Dictionary<string, int> relHash = uriHashTable[selector.SourceUri];
                    if (!relHash.ContainsKey(selector.SelectionCriteria))
                    {
                        contained = false;
                        break;
                    }
                }

            }
            return contained;
        }

        private Dictionary<string, string> OptionalSignedParts
        {
            get
            {
                if( _optionalSignedTypes == null )
                {
                    _optionalSignedTypes = new Dictionary<string, string>();
                    _optionalSignedTypes[XpsS0Markup.CoreDocumentPropertiesType.OriginalString] = "";
                    _optionalSignedTypes[XpsS0Markup.PrintTicketContentType.OriginalString] = "";
                    _optionalSignedTypes[XpsS0Markup.SigOriginContentType.OriginalString] = "";
                    _optionalSignedTypes[XpsS0Markup.SigCertContentType.OriginalString] = "";
                    _optionalSignedTypes[XpsS0Markup.DiscardContentType.OriginalString] = "";

                    // Compatibility Note:
                    // StoryFragment parts are treated as optional because managed viewer released in Vista does not sign them.
                    _optionalSignedTypes[XpsS0Markup.StoryFragmentsContentType.OriginalString] = "";

                    _optionalSignedTypes[XpsS0Markup.RelationshipContentType.OriginalString] = "";
                }
                return _optionalSignedTypes;

            }
        }
        #endregion Private methods

        #region Private data
        private PackageDigitalSignature _packageSignature;
        private XpsDocument _package;
        private static Dictionary<string, string> _optionalSignedTypes;
        #endregion Private data
    }

    [FlagsAttribute]
    public enum XpsDigSigPartAlteringRestrictions
    {
        None                    = 0x00000000,
        CoreMetadata            = 0x00000001,
        Annotations             = 0x00000002,
        SignatureOrigin         = 0x00000004
    };
}
