// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.TrustUI;
using System.Globalization; // For localization of string conversion
using System.Security.RightsManagement;

namespace MS.Internal.Documents
{
    internal sealed class RightsManagementResourceHelper
    {
        //------------------------------------------------------
        // Constructors
        //------------------------------------------------------
        private RightsManagementResourceHelper()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        //------------------------------------------------------
        // Internal Methods
        //------------------------------------------------------
        internal static DocumentStatusResources GetDocumentLevelResources(RightsManagementStatus status)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        internal static string GetCredentialManagementResources(RightsManagementUser user)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
