// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Threading;

namespace System.Windows.Threading;

public sealed class DispatcherSynchronizationContext : SynchronizationContext
{
    private readonly DispatcherPriority _priority;


    internal Dispatcher _dispatcher;

    public DispatcherSynchronizationContext() : this(Dispatcher.CurrentDispatcher, DispatcherPriority.Normal)
    {
    }

    public DispatcherSynchronizationContext(Dispatcher dispatcher) : this(dispatcher, DispatcherPriority.Normal)
    {
    }

    public DispatcherSynchronizationContext(Dispatcher dispatcher, DispatcherPriority priority)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        Dispatcher.ValidatePriority(priority, "priority");

        _dispatcher = dispatcher;
        _priority = priority;

        // Tell the CLR to call us when blocking.
        SetWaitNotificationRequired();
    }


    public override void Send(SendOrPostCallback d, object state)
    {
        // Call the Invoke overload that preserves the behavior of passing
        // exceptions to Dispatcher.UnhandledException.  
        if (BaseCompatibilityPreferences.GetInlineDispatcherSynchronizationContextSend() && _dispatcher.CheckAccess())
            // Same-thread, use send priority to avoid any reentrancy.
            _dispatcher.Invoke(DispatcherPriority.Send, d, state);
        else
            // Cross-thread, use the cached priority.
            _dispatcher.Invoke(_priority, d, state);
    }

    public override void Post(SendOrPostCallback d, object state)
    {
        // Call BeginInvoke with the cached priority.  Note that BeginInvoke
        // preserves the behavior of passing exceptions to
        // Dispatcher.UnhandledException unlike InvokeAsync.  This is
        // desireable because there is no way to await the call to Post, so
        // exceptions are hard to observe.
        _dispatcher.BeginInvoke(_priority, d, state);
    }

    public override int Wait(IntPtr[] waitHandles, bool waitAll, int millisecondsTimeout)
    {
#if WPF_XPLAT
        return WaitHelper(waitHandles, waitAll, millisecondsTimeout);
#else
        if(_dispatcher._disableProcessingCount > 0)
        {
            // Call into native code directly in order to avoid the default
            // CLR locking behavior which pumps messages under contention.
            // Even though they try to pump only the COM messages, any
            // messages that have been SENT to the window are also
            // dispatched.  This can lead to unpredictable reentrancy.
            return MS.Win32.UnsafeNativeMethods.WaitForMultipleObjectsEx(waitHandles.Length, waitHandles, waitAll, millisecondsTimeout, false);
        }
        else
        {
            return SynchronizationContext.WaitHelper(waitHandles, waitAll, millisecondsTimeout);
        }
#endif
    }

    public override SynchronizationContext CreateCopy()
    {
        DispatcherSynchronizationContext copy;

        if (BaseCompatibilityPreferences.GetReuseDispatcherSynchronizationContextInstance())
        {
            copy = this;
        }
        else
        {
            if (BaseCompatibilityPreferences.GetFlowDispatcherSynchronizationContextPriority())
                copy = new DispatcherSynchronizationContext(_dispatcher, _priority);
            else
                copy = new DispatcherSynchronizationContext(_dispatcher, DispatcherPriority.Normal);
        }

        return copy;
    }
}