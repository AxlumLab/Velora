// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Description:
//    SigningDialog is the Forms dialog that allows users to select signing parameters.
using System;
using System.Drawing;
using System.Windows.TrustUI;
using System.Security.Cryptography.X509Certificates;
using System.Globalization; // For localization of string conversion
using MS.Internal.Documents.Application;

namespace MS.Internal.Documents
{
    internal sealed partial class SigningDialog : DialogBaseForm
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------
        internal SigningDialog(X509Certificate2 x509Certificate2, DigitalSignature digitalSignatureRequest, DocumentSignatureManager docSigManager)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        //------------------------------------------------------
        //
        //  Protected Methods
        //
        //------------------------------------------------------
        protected void ApplyResources()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected void ApplyStyle()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        internal string Intent
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        internal string LocationText
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        internal bool IsDocPropsRestricted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        internal bool IsDigSigRestricted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        internal X509Certificate2 Certificate
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }
    }
}
