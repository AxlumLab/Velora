// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.RightsManagement;
using System.Windows;
using MS.Internal.Documents.NativeDialogs;
using System.Windows.TrustUI;
using MS.Internal.Documents.Application;

namespace MS.Internal.Documents
{
    /// <summary>
    /// The publishing dialog.
    /// </summary>
    internal sealed partial class RMPublishingDialog : DialogBaseForm
    {
        //------------------------------------------------------
        // Constructors
        //------------------------------------------------------
        /// <summary>
        /// Creates a new Publishing dialog for the given user with the given list of
        /// already granted rights.
        /// </summary>
        /// <param name = "grantDictionary">A dictionary of rights already granted on the
        /// document.  This should be null if the document is not protected, and an
        /// empty dictionary if it is but no grants exist.</param>
        internal RMPublishingDialog(RightsManagementUser user, IDictionary<RightsManagementUser, RightsManagementLicense> grantDictionary)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        //------------------------------------------------------
        // Internal Properties
        //------------------------------------------------------
        /// <summary>
        /// A list of all the RM licenses to grant for this document.
        /// </summary>
        internal IList<RightsManagementLicense> Licenses
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        /// <summary>
        /// The time until when the protection on the document is valid, in the
        /// UTC time zone.
        /// </summary>
        internal DateTime? ValidUntil
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        /// <summary>
        /// The address to contact for more permissions on the document. This
        /// may return null if none was specified.
        /// </summary>
        internal Uri ReferralUri
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        /// <summary>
        /// Indicates the type of Save operation chosen.
        /// </summary>
        internal bool IsSaveAs
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        /// <summary>
        /// The uri of the currently selected template.
        /// Will be null if no template is currently selected.
        /// </summary>
        internal Uri Template
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }
        //------------------------------------------------------
        // Protected Methods
        //------------------------------------------------------
        /// <summary>
        /// ApplyResources override.  Called to apply dialog resources.
        /// </summary>
        protected void ApplyResources()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
