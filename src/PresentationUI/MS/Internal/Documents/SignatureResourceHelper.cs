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
        /// <summary>
        /// This will return the resources based on the overall status of the document.
        /// </summary>
        /// <param name = "status">The overall status of the document.</param>
        /// <returns>The document level resources.</returns>
        internal static DocumentStatusResources GetDocumentLevelResources(SignatureStatus status)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// Get the Image icon for the status.
        /// </summary>
        /// <param name = "sigStatus">Requested signature status</param>
        /// <param name = "certStatus">Requested certificate status</param>
        /// <returns>A Image on success (valid status, DrawingBrush found), null
        /// otherwise.</returns>
        internal static Drawing.Image GetImageFromStatus(int height, int width, SignatureStatus sigStatus, CertificatePriorityStatus certStatus)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// Will return the resources for the provided digital signature.
        /// </summary>
        /// <param name = "signature">The signature to get resources for.</param>
        /// <returns>The signature resources.</returns>
        internal static SignatureResources GetResources(DigitalSignature signature, CertificatePriorityStatus certStatus)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    /// <summary>
    /// Internal representation of the document's signature status
    /// </summary>
    internal struct SignatureResources
    {
        internal string _subjectName;
        internal string _reason;
        internal string _location;
        /// <summary>
        /// Provide a ToString implementation so that the ListItems in the
        /// SignatureSummary dialog provide text information for UIAutomation.
        /// </summary>
        /// <returns></returns>
        public string ToString()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
