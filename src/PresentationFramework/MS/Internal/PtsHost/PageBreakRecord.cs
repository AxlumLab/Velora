// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Break records for PTS pages.
//

using System.Threading;

// Interlocked

namespace MS.Internal.PtsHost;

internal sealed class PageBreakRecord : IDisposable
{
    private bool _disposed;

    private WeakReference _ptsContext;


    internal PageBreakRecord(PtsContext ptsContext, IntPtr br, int pageNumber)
    {
        Invariant.Assert(ptsContext != null, "Invalid PtsContext object.");
        Invariant.Assert(br != IntPtr.Zero, "Invalid break record object.");

        BreakRecord = br;
        PageNumber = pageNumber;

        // In the finalizer we may need to reference an object instance
        // to do the right cleanup. For this reason store a WeakReference
        // to such object.
        _ptsContext = new WeakReference(ptsContext);

        // BreakRecord contains unmanaged resources that need to be released when
        // BreakRecord is destroyed or Dispatcher is closing. For this reason keep 
        // track of this BreakRecord in PtsContext. 
        ptsContext.OnPageBreakRecordCreated(BreakRecord);
    }


    internal IntPtr BreakRecord { get; private set; }

    internal int PageNumber { get; }


    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    ~PageBreakRecord()
    {
        Dispose(false);
    }


    private void Dispose(bool disposing)
    {
        PtsContext ptsContext = null;

        // Do actual dispose only once.
        if (!Interlocked.CompareExchange(ref _disposed, true, false))
        {
            // Dispose PTS break record.
            // According to following article the entire reachable graph from 
            // a finalizable object is promoted, and it is safe to access its 
            // members if they do not have their own finalizers.
            // Hence it is OK to access _ptsContext during finalization.
            // See: http://blogs.msdn.com/cbrumme/archive/2004/02/20/77460.aspx
            ptsContext = _ptsContext.Target as PtsContext;
            if (ptsContext != null && !ptsContext.Disposed)
                // Notify PtsContext that BreakRecord is not used anymore, so all
                // associated resources can by destroyed.
                ptsContext.OnPageBreakRecordDisposed(BreakRecord, disposing);

            // Cleanup the state.
            BreakRecord = IntPtr.Zero;
            _ptsContext = null;
        }
    }
}