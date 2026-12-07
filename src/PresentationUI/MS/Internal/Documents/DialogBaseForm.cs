// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Description:
//    DialogBaseForm:  Base class for all DRP dialogs
using MS.Internal.Documents.NativeDialogs;
using System.Globalization;
using System.Windows.TrustUI;

namespace MS.Internal.Documents
{
    internal class DialogBaseForm : Form
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------
        public DialogBaseForm()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        //------------------------------------------------------
        //
        //  Protected Methods
        //
        //------------------------------------------------------
        protected virtual void InitializeComponent()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void ApplyStyle()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void ApplyResources()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
