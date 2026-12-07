// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  The XpsViewerException is thrown when an error occurs in XPS Viewer that
//  cannot be handled in the application.

using System;
using System.Runtime.Serialization;
using System.Windows.TrustUI;

namespace MS.Internal.Documents.Application
{
    [Serializable()]
    internal class XpsViewerException : Exception
    {
        internal XpsViewerException()
            : base(SR.XpsViewerGenericException)
        {}

        internal XpsViewerException(string message)
            : base(message)
        {}

        internal XpsViewerException(string message, Exception innerException)
            : base(message, innerException)
        {}
#pragma warning disable SYSLIB0051 // Type or member is obsolete
        protected XpsViewerException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        { }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
    }
}
