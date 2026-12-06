// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Interface for the asynchronous data dispatcher.
//
// Specs:       Asynchronous Data Model.mht
//

namespace MS.Internal.Data;

internal interface IAsyncDataDispatcher
{
    void AddRequest(AsyncDataRequest request); // thread-safe

    void CancelAllRequests(); // thread-safe
}