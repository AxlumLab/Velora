// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
//  Description: Wrapper for System.Threading.ExecutionContext that allows 
//               custom management of information relevant to a logical thread
//               of execution.
//
//               Starting .NET 4.6, ExecutionContext tracks
//               Thread.CurrentCulture and Thread.CurrentUICulture, 
//               which would be restored to their respective previous values 
//               after a call to ExecutionContext.Run. 
//               This behavior is undesirable within the Dispatcher - various dispatcher 
//               operations can run user code that can in turn set Thread.CurrentCulture or 
//               Thread.CurrentUICulture, and we do not want those values to be overwritten 
//               with their respective previous values. 
//
//               This wrapper forwards all calls to ExecutionContext, and manages the 
//               values of Thread.CurrentCulture and Thread.CurrentUICulture carefully
//               during Run and Dispose. 


using System.Globalization;
using System.Threading;

namespace MS.Internal;

internal class CulturePreservingExecutionContext : IDisposable
{
    // static delegate to prevent repeated implicit allocations during Run
    private static readonly ContextCallback CallbackWrapperDelegate;


    private readonly ExecutionContext _context;
    private CultureAndContextManager _cultureAndContext;

    private bool _disposed;


    static CulturePreservingExecutionContext()
    {
        CallbackWrapperDelegate = CallbackWrapper;
    }


    private CulturePreservingExecutionContext()
    {
        _context = ExecutionContext.Capture();
    }

    public void Dispose()
    {
        Dispose(true);
    }

    public static CulturePreservingExecutionContext Capture()
    {
        // ExecutionContext.SuppressFlow had been called - we expect
        // ExecutionContext.Capture() to return null, so match that 
        // behavior and return null. 
        if (ExecutionContext.IsFlowSuppressed()) return null;

        var culturePreservingContext = new CulturePreservingExecutionContext();

        if (culturePreservingContext._context != null) return culturePreservingContext;

        // If ExecutionContext.Capture() returns null for any other 
        // reason besides IsFlowSuppressed, then match that behavior
        // and return null 
        culturePreservingContext.Dispose();
        return null;
    }

    public static void Run(CulturePreservingExecutionContext executionContext, ContextCallback callback, object state)
    {
        ArgumentNullException.ThrowIfNull(executionContext);

        if (callback == null) return; // Bail out early if callback is null

        // Compat switch is set, defer directly to EC.Run
        if (BaseAppContextSwitches.DoNotUseCulturePreservingDispatcherOperations)
        {
            ExecutionContext.Run(executionContext._context, callback, state);
            return;
        }

        // Save culture information - we will need this to 
        // restore just before the callback is actually invoked from 
        // CallbackWrapper.
        executionContext._cultureAndContext = CultureAndContextManager.Initialize(callback, state);

        try
        {
            ExecutionContext.Run(
                executionContext._context,
                CallbackWrapperDelegate,
                executionContext._cultureAndContext);
        }
        finally
        {
            // Restore culture information - it might have been 
            // modified during the callback execution.
            executionContext._cultureAndContext.WriteCultureInfosToCurrentThread();
        }
    }


    private static void CallbackWrapper(object obj)
    {
        var cultureAndContext = obj as CultureAndContextManager;

        var callback = cultureAndContext.Callback;
        var state = cultureAndContext.State;

        // Restore cultre information previously saved from the call site, 
        // call into the callback, and recapture culture information which 
        // might have been updated by the callback. 
        // 
        // The callback is guaranteed to be non-null by Run, so an explicit
        // check is not needed here. 

        cultureAndContext.WriteCultureInfosToCurrentThread();
        callback.Invoke(state);
        cultureAndContext.ReadCultureInfosFromCurrentThread();
    }


    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _context?.Dispose();
            _disposed = true;
        }
    }


    private class CultureAndContextManager
    {
        private CultureInfo _culture;
        private CultureInfo _uICulture;

        private CultureAndContextManager(ContextCallback callback, object state)
        {
            Callback = callback;
            State = state;
            ReadCultureInfosFromCurrentThread();
        }

        public ContextCallback Callback { get; }

        public object State { get; }


        public static CultureAndContextManager Initialize(ContextCallback callback, object state)
        {
            return new CultureAndContextManager(callback, state);
        }


        public void ReadCultureInfosFromCurrentThread()
        {
            _culture = Thread.CurrentThread.CurrentCulture;
            _uICulture = Thread.CurrentThread.CurrentUICulture;
        }

        public void WriteCultureInfosToCurrentThread()
        {
            Thread.CurrentThread.CurrentCulture = _culture;
            Thread.CurrentThread.CurrentUICulture = _uICulture;
        }
    }
}