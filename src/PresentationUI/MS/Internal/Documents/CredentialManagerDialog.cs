// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Description:
//    CredentialManagerDialog is the Forms dialog that allows users to select RM Creds.
using System;
using System.Collections.Generic;
using System.Windows.TrustUI;

namespace MS.Internal.Documents
{
    internal sealed partial class CredentialManagerDialog : DialogBaseForm
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------
        internal CredentialManagerDialog(IList<string> accountList, string defaultAccount, DocumentRightsManagementManager docRightsManagementManager)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        //------------------------------------------------------
        //
        //  Public Methods
        //
        //------------------------------------------------------
        internal void SetCredentialManagementList(IList<string> accountList, string defaultAccount)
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
    }
}
