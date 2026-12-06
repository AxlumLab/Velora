// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input.Tracing;

namespace System.Windows.Input;

internal class PenThreadPool
{
    private const int MAX_PENTHREAD_RETRIES = 10;

    [ThreadStatic] private static PenThreadPool _penThreadPool;

    private readonly List<WeakReference<PenThread>> _penThreadWeakRefList;

    static PenThreadPool()
    {
    }

    internal PenThreadPool()
    {
        _penThreadWeakRefList = new List<WeakReference<PenThread>>();
    }

    internal static PenThread GetPenThreadForPenContext(PenContext penContext)
    {
        // Create the threadstatic DynamicRendererThreadManager as needed for calling thread.
        // It only creates one 
        _penThreadPool ??= new PenThreadPool();
        return _penThreadPool.GetPenThreadForPenContextHelper(penContext); // Adds to weak ref list if creating new one.
    }

    private PenThread GetPenThreadForPenContextHelper(PenContext penContext)
    {
        // A list of full PenThreads that we should ignore when attempting to select a thread
        // for this context.
        List<PenThread> ignoredThreads = new();

        PenThread selectedPenThread = null;

        // We have gone over the max retries, something is forcing a huge amount
        // of re-entrancy.  In this case, break the loop and exit even if we might
        // have some issues with missing touch contexts and bad touch behavior.
        while (ignoredThreads.Count < MAX_PENTHREAD_RETRIES)
        {
            // Scan existing penthreads to find one to add the context to
            // We scan back to front to enable list cleanup.
            for (var i = _penThreadWeakRefList.Count - 1; i >= 0; i--)
                // Select a thread if it's a valid WeakReference and we're not ignoring it
                // Allow selection to happen multiple times so we get the first valid candidate
                // in forward order.
                if (_penThreadWeakRefList[i].TryGetTarget(out var candidatePenThread)
                    && !ignoredThreads.Contains(candidatePenThread))
                    selectedPenThread = candidatePenThread;
                // This is an invalid WeakReference and should be removed
                else if (candidatePenThread == null) _penThreadWeakRefList.RemoveAt(i);

            // If no valid thread was found, create a new one and add to the pool
            if (selectedPenThread == null)
            {
                selectedPenThread = new PenThread();

                _penThreadWeakRefList.Add(new WeakReference<PenThread>(selectedPenThread));
            }

            // If we have no context or we can successfully add to it, then end with this thread
            if (penContext == null || selectedPenThread.AddPenContext(penContext)) break;
            // If the add wasn't successful, this thread is full, so try again and ignore it
            ignoredThreads.Add(selectedPenThread);

            selectedPenThread = null;

            // Log re-entrant calls
            StylusTraceLogger.LogReentrancy();
        }

        //  If we're here due to max retries, log errors appropriately
        if (selectedPenThread == null)
        {
            StylusTraceLogger.LogReentrancyRetryLimitReached();

            Debug.Fail("Retry limit reached when acquiring PenThread");
        }

        return selectedPenThread;
    }
}