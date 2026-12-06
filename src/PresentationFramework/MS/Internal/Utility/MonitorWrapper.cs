// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Wraps System.Threading.Monitor and adds a busy flag
//


using System.Threading;

namespace MS.Internal.Utility;

internal class MonitorWrapper
{
    private readonly object _syncRoot = new();

    private int _enterCount;

    public bool Busy => _enterCount > 0;

    public IDisposable Enter()
    {
        Monitor.Enter(_syncRoot);
        Interlocked.Increment(ref _enterCount);
        return new MonitorHelper(this);
    }

    public void Exit()
    {
        var count = Interlocked.Decrement(ref _enterCount);
        Invariant.Assert(count >= 0, "unmatched call to MonitorWrapper.Exit");
        Monitor.Exit(_syncRoot);
    }

    private class MonitorHelper : IDisposable
    {
        private MonitorWrapper _monitorWrapper;

        public MonitorHelper(MonitorWrapper monitorWrapper)
        {
            _monitorWrapper = monitorWrapper;
        }

        public void Dispose()
        {
            _monitorWrapper?.Exit();
            _monitorWrapper = null;
            GC.SuppressFinalize(this);
        }
    }
}