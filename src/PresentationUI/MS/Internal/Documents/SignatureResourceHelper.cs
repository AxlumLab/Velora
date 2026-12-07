// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Description:
//    SignatureResourceHelper is a helper class used to get resources.
using System;
using Drawing = System.Drawing;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.TrustUI;
using MS.Internal.Documents.Application;

namespace MS.Internal.Documents
{
    internal static class SignatureResourceHelper
    {
        //--------------------------------------------------------------------------------
        //  Internal Methods
        //--------------------------------------------------------------------------------
        internal static DocumentStatusResources GetDocumentLevelResources(SignatureStatus status)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        internal static Drawing.Image GetImageFromStatus(int height, int width, SignatureStatus sigStatus, CertificatePriorityStatus certStatus)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        internal static SignatureResources GetResources(DigitalSignature signature, CertificatePriorityStatus certStatus)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    internal struct SignatureResources
    {
        internal string _subjectName;
        internal string _reason;
        internal string _location;
        public string ToString()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
