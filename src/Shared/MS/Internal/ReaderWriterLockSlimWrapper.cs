// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Wrapper that allows ReaderWriterLockSlim to detect potential 
//              error conditions like (i) calling into Dispose() of the lock object
//              when it is already held, and (ii) attempts to acquire the lock after 
//              it has been disposed.

using System.Reflection;
using System.Threading;
using System.Windows.Threading;

namespace MS.Internal;

internal class ReaderWriterLockSlimWrapper : IDisposable
{
    private readonly bool _disableDispatcherProcessingWhenNoRecursion;
    private readonly LockRecursionPolicy _lockRecursionPolicy;

    private bool _disposed;


    private ReaderWriterLockSlim _rwLock;

    internal ReaderWriterLockSlimWrapper(
        LockRecursionPolicy recursionPolicy = LockRecursionPolicy.NoRecursion,
        bool disableDispatcherProcessingWhenNoRecursion = true)
    {
        _lockRecursionPolicy = recursionPolicy;
        _disableDispatcherProcessingWhenNoRecursion = disableDispatcherProcessingWhenNoRecursion;

        _rwLock = new ReaderWriterLockSlim(_lockRecursionPolicy);

        _disposed = false;

        // Suppress finalization of this object. 
        //
        // This ensures that the lock is usable within finalizers 
        // of other objects that have an instance of this type and 
        // use it for locking there.
        //
        // It would be the responsibility of caller to explicitly 
        // dispose this object. If an explicit call to Dispose() fails,
        // say because the lock is held at that time by another thread, 
        // we will re-enable finalization and try to cleanup again when 
        // Dispose is called from within the finalizer.
        // 
        // This can create the potential for this object to be
        // never finalized. This can happen if the caller forgets
        // to call Dispose() explicitly. In that case, the backing
        // ReaderWriterLockSlim object will still get disposed properly 
        // when its finalizer runs.

        GC.SuppressFinalize(this);
    }

    public void Dispose()
    {
        Dispose(true);
    }


    internal bool WithReadLock(Action criticalAction)
    {
        object oResult = null;
        return ExecuteWithinLockInternal(
            _rwLock.EnterReadLock,
            _rwLock.ExitReadLock,
            ref oResult,
            criticalAction, null);
    }

    internal bool WithReadLock<T>(Action<T> criticalAction, T arg)
    {
        object oResult = null;

        return ExecuteWithinLockInternal(
            _rwLock.EnterReadLock,
            _rwLock.ExitReadLock,
            ref oResult,
            criticalAction, arg);
    }

    internal bool WithReadLock<T, TResult>(Func<T, TResult> criticalAction, T arg, out TResult result)
    {
        object oResult = null;
        var success = false;

        try
        {
            success = ExecuteWithinLockInternal(
                _rwLock.EnterReadLock,
                _rwLock.ExitReadLock,
                ref oResult,
                criticalAction, arg);
        }
        finally
        {
            result = success ? (TResult)oResult : default;
        }

        return success;
    }

    internal bool WithReadLock<T1, T2, TResult>(Func<T1, T2, TResult> criticalAction, T1 arg1, T2 arg2,
        out TResult result)
    {
        object oResult = null;
        var success = false;

        try
        {
            success = ExecuteWithinLockInternal(
                _rwLock.EnterReadLock,
                _rwLock.ExitReadLock,
                ref oResult,
                criticalAction, arg1, arg2);
        }
        finally
        {
            result = success ? (TResult)oResult : default;
        }

        return success;
    }

    internal bool WithWriteLock(Action criticalAction)
    {
        object oResult = null;
        return ExecuteWithinLockInternal(
            _rwLock.EnterWriteLock,
            _rwLock.ExitWriteLock,
            ref oResult,
            criticalAction, null);
    }

    internal bool WithWriteLock<T>(Action<T> criticalAction, T arg)
    {
        object oResult = null;

        return ExecuteWithinLockInternal(
            _rwLock.EnterWriteLock,
            _rwLock.ExitWriteLock,
            ref oResult,
            criticalAction, arg);
    }

    internal bool WithWriteLock<T, TResult>(Func<T, TResult> criticalAction, T arg, out TResult result)
    {
        var success = false;
        object oResult = null;

        try
        {
            success = ExecuteWithinLockInternal(
                _rwLock.EnterWriteLock,
                _rwLock.ExitWriteLock,
                ref oResult,
                criticalAction, arg);
        }
        finally
        {
            result = success ? (TResult)oResult : default;
        }

        return success;
    }

    internal bool WithWriteLock<T1, T2, TResult>(Func<T1, T2, TResult> criticalAction, T1 arg1, T2 arg2,
        out TResult result)
    {
        var success = false;
        object oResult = null;

        try
        {
            success = ExecuteWithinLockInternal(
                _rwLock.EnterWriteLock,
                _rwLock.ExitWriteLock,
                ref oResult,
                criticalAction, arg1, arg2);
        }
        finally
        {
            result = success ? (TResult)oResult : default;
        }

        return success;
    }


    private bool ExecuteWithinLockInternal(Action lockAcquire, Action lockRelease, ref object result,
        Delegate criticalAction, params object[] args)
    {
        ArgumentNullException.ThrowIfNull(criticalAction);

        var lockAcquired = false;
        DispatcherProcessingDisabled? dispatcherProcessingDisabled = null;

        if (_lockRecursionPolicy == LockRecursionPolicy.NoRecursion && _disableDispatcherProcessingWhenNoRecursion)
            dispatcherProcessingDisabled =
                Dispatcher.FromThread(Thread.CurrentThread)?.DisableProcessing();

        try
        {
            lockAcquire();
            lockAcquired = true;
        }
        catch (Exception e)
            when (e is ObjectDisposedException or
                      LockRecursionException)
        {
            // Do nothing
        }
        finally
        {
            try
            {
                if (lockAcquired) result = criticalAction.DynamicInvoke(args);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }
            finally
            {
                // We don't really expect lockRelease() to throw, 
                // but we gaurd it within try-finally anyway to be 
                // very sure that Dispatcher processing will be 
                // re-enabled after the lock is released. 
                try
                {
                    if (lockAcquired) lockRelease();
                }
                finally
                {
                    dispatcherProcessingDisabled?.Dispose();
                }
            }
        }

        return lockAcquired;
    }


    ~ReaderWriterLockSlimWrapper()
    {
        Dispose(false);
    }

    protected virtual void Dispose(bool disposing)
    {
        ObjectDisposedException.ThrowIf(_disposed, typeof(ReaderWriterLockSlimWrapper));

        try
        {
            _rwLock.Dispose();
            _disposed = true;
            _rwLock = null;
        }
        catch (SynchronizationLockException) when (disposing)
        {
            // Propagate the exception only if we are in 
            // the finalizer (i.e., disposing == false) - this 
            // indicates that we have a potential deadlock. 
            //
            // If we are in an explicit call to Dispose(), then 
            // suppress this exception and do nothing further.
        }
        finally
        {
            /*
             *   -----------------------------------------------------------------------------------
             *   | _disposed | disposing  |         Notes            |         Action              |
             *   -----------------------------------------------------------------------------------
             *   |   false   |   false    | In finalizer -           | Propagate the exception     |
             *   |           |            |      potential deadlock  |  i.e., don't catch it.      |
             *   -----------------------------------------------------------------------------------
             *   |   false   |   true     | In explicit Dispose() -  | Call                        |
             *   |           |            |   try again in finalizer |  GC.ReRegisterForFinalize   |
             *   -----------------------------------------------------------------------------------
             *   |   true    |   false    | In finalizer             | Do nothing                  |
             *   -----------------------------------------------------------------------------------
             *   |   true    |   true     | In explicit Dispose() -  | Do nothing - finalization   |
             *   |           |            |  prevent finalizer from  |  was suppresssed in cctor   |
             *   |           |            |  running                 |                             |
             *   -----------------------------------------------------------------------------------
             */

            if (!_disposed && disposing) GC.ReRegisterForFinalize(this);
        }
    }
}