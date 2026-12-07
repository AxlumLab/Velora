// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//   The DigitalSignature class represents a digital signature or signature
//   request.

using System;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Xps.Packaging; // for XpsDigitalSignature

namespace MS.Internal.Documents
{
    internal sealed class DigitalSignature
    {
        #region Constructor

        internal DigitalSignature()
        {
        }

        #endregion Constructor

        #region Internal properties

        internal SignatureStatus SignatureState
        {
            get
            {
                return _signatureState;
            }

            set
            {
                _signatureState = value;
            }
        }

        internal string SubjectName
        {
            get
            {
                return _subjectName;
            }

            set
            {
                _subjectName = value;
            }
        }

        internal string Reason
        {
            get
            {
                return _reason;
            }

            set
            {
                _reason = value;
            }
        }

        internal DateTime? SignedOn
        {
            get
            {
                return _signedOn;
            }
            set
            {
                _signedOn = value;
            }
        }

        /// <security>
        /// Gets or sets the location field (what signer type into signature definition)
        /// </security>
        internal string Location
        {
            get
            {
                return _location;
            }

            set
            {
                _location = value;
            }
        }

        internal bool IsDocumentPropertiesRestricted
        {
            get
            {
                return _isDocumentPropertiesRestricted;
            }

            set
            {
                _isDocumentPropertiesRestricted = value;
            }
        }

        internal bool IsAddingSignaturesRestricted
        {
            get
            {
                return _isAddingSignaturesRestricted;
            }

            set
            {
                _isAddingSignaturesRestricted = value;
            }
        }

        internal Guid? GuidID
        {
            get
            {
                return _guidID;
            }

            set
            {
                _guidID = value;
            }
        }

        internal X509Certificate2 Certificate
        {
            get
            {
                return _x509Certificate2;
            }

            set
            {
                _x509Certificate2 = value;
            }
        }

        internal XpsDigitalSignature XpsDigitalSignature
        {
            get
            {
                return _xpsDigitalSignature;
            }

            set
            {
                _xpsDigitalSignature = value;
            }
        }

        #endregion Internal properties

        #region Private data

        private SignatureStatus _signatureState;

        private string _subjectName;

        private string _reason;

        private DateTime? _signedOn;

        private string _location;

        private bool _isDocumentPropertiesRestricted;

        private bool _isAddingSignaturesRestricted;

        private Guid? _guidID;

        private X509Certificate2 _x509Certificate2;

        private XpsDigitalSignature _xpsDigitalSignature;

        #endregion Private data
    }
}
