// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Printing;

namespace System.Windows.Xps.Serialization
{
    internal interface IXpsSerializationManager
    {
        void OnXPSSerializationPrintTicketRequired(object operationState);

        void OnXPSSerializationProgressChanged(object operationState);

        void RegisterPageStart();

        void RegisterPageEnd();

        PrintTicket FixedPagePrintTicket
        {
            set;
            get;
        }

        Size FixedPageSize
        {
            set;
            get;
        }

        VisualSerializationService VisualSerializationService
        {
            get;
        }
    }
}
