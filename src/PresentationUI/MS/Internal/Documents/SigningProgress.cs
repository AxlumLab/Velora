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
        /// <summary>
        /// Private Constructor
        /// </summary>
        private ProgressDialog(string title, string message)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
        /// <summary>
        /// Creates an instance of the ProgressDialog in a new thread, returning a
        /// ProgressDialogReference wrapper which will eventually contain a valid
        /// reference to the dialog (when the dialog is actually instantiated.)
        /// </summary>
        /// <param name = "title">The title to appear in the Titlebar of the dialog</param>
        /// <param name = "message">The message to appear in the dialog</param>
        /// <returns></returns>
        public static ProgressDialogReference CreateThreaded(string title, string message)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// Closes an instance of a ProgressDialog on its thread.
        /// </summary>
        /// <param name = "dialog"></param>
        public static void CloseThreaded(ProgressDialog dialog)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
