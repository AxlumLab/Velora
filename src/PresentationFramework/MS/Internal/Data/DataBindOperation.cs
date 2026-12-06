// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Analogous to DispatcherOperation - one unit of cross-thread work.
//

using System.Windows.Threading;

namespace MS.Internal.Data;

internal class DataBindOperation
{
    private readonly object _arg;

    private readonly DispatcherOperationCallback _method;

    public DataBindOperation(DispatcherOperationCallback method, object arg, int cost = 1)
    {
        _method = method;
        _arg = arg;
        Cost = cost;
    }

    public int Cost { get; set; }

    public void Invoke()
    {
        _method(_arg);
    }
}