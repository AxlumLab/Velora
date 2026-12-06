// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Threading;

namespace System.Windows.Threading;

public abstract class DispatcherObject
{
    private static Dispatcher _sentinelDispatcher;

    protected DispatcherObject()
    {
        Dispatcher = Dispatcher.CurrentDispatcher;
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public Dispatcher Dispatcher { get; private set; }

    // This method allows certain derived classes to break the dispatcher affinity
    // of our objects.
    internal void DetachFromDispatcher()
    {
        Dispatcher = null;
    }

    // Make this object a "sentinel" - it can be used in equality tests, but should
    // not be used in any other way.  To enforce this and catch bugs, use a special
    // sentinel dispatcher, so that calls to CheckAccess and VerifyAccess will
    // fail;  this will catch most accidental uses of the sentinel.
    internal void MakeSentinel()
    {
        Dispatcher = EnsureSentinelDispatcher();
    }

    private static Dispatcher EnsureSentinelDispatcher()
    {
        if (_sentinelDispatcher == null)
        {
            // lazy creation - the first thread reaching here creates the sentinel
            // dispatcher, all other threads use it.
            Dispatcher sentinelDispatcher = new(true);
            Interlocked.CompareExchange(ref _sentinelDispatcher, sentinelDispatcher, null);
        }

        return _sentinelDispatcher;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool CheckAccess()
    {
        // This method is free-threaded.

        var accessAllowed = true;
        var dispatcher = Dispatcher;

        // Note: a DispatcherObject that is not associated with a
        // dispatcher is considered to be free-threaded.
        if (dispatcher != null) accessAllowed = dispatcher.CheckAccess();

        return accessAllowed;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void VerifyAccess()
    {
        // This method is free-threaded.

        var dispatcher = Dispatcher;

        // Note: a DispatcherObject that is not associated with a
        // dispatcher is considered to be free-threaded.
        dispatcher?.VerifyAccess();
    }
}