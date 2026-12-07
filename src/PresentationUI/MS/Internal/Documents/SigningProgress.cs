// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Description:
//    ProgressDialog invokes a progress notification dialog that runs on
//    its own thread, with its own message pump.  It is used to notify
//    users when a long, blocking operation on XPSViewer's main thread is
//    running (and blocking).
using System;
using System.Threading;
using MS.Internal.Documents.NativeDialogs;

namespace MS.Internal.Documents
{
    internal sealed partial class ProgressDialog : DialogBaseForm
    {

        internal sealed class ProgressDialogReference
        {
            public ProgressDialog Form => throw new PlatformNotSupportedException("Velora native progress dialogs are not implemented.");
        }
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------
        private ProgressDialog(string title, string message)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        public static ProgressDialogReference CreateThreaded(string title, string message)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static void CloseThreaded(ProgressDialog dialog)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
