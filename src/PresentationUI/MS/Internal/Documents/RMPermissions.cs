// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System;
using System.Collections.Generic;
using MS.Internal.Documents.NativeDialogs;
using System.Windows.TrustUI;
using MS.Internal.Documents.Application;

namespace MS.Internal.Documents
{
    /// <summary>
    /// Class representing the Rights Management Permissions dialog.
    /// </summary>
    internal sealed partial class RMPermissionsDialog : DialogBaseForm
    {
        //--------------------------------------------------------------------------
        // Constructors
        //--------------------------------------------------------------------------
        /// <summary>
        /// Constructor to use for non-owners
        /// </summary>
        /// <param name = "userLicense">The use license of the current user</param>
        internal RMPermissionsDialog(RightsManagementLicense userLicense)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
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
