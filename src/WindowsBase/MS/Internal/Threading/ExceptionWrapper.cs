// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Threading;

namespace System.Windows.Threading;

internal class ExceptionWrapper
{
    public delegate bool CatchHandler(object source, Exception e);

    public delegate bool FilterHandler(object source, Exception e);

    // Helper for exception filtering:
    public object TryCatchWhen(object source, Delegate callback, object args, int numArgs, Delegate catchHandler)
    {
        object result = null;

        try
        {
            result = InternalRealCall(callback, args, numArgs);
        }
        catch (Exception e) when (FilterException(source, e))
        {
            if (!CatchException(source, e, catchHandler)) throw;
        }

        return result;
    }

    private object InternalRealCall(Delegate callback, object args, int numArgs)
    {
        object result = null;

        Debug.Assert(numArgs is 0 or // old API, no args
            1 or // old API, 1 arg, the args param is it
            -1); // new API, any number of args, the args param is an array of them

        // Support the fast-path for certain 0-param and 1-param delegates, even
        // of an arbitrary "params object[]" is passed.
        var numArgsEx = numArgs;
        var singleArg = args;
        if (numArgs == -1)
        {
            var argsArr = (object[])args;
            if (argsArr == null || argsArr.Length == 0)
            {
                numArgsEx = 0;
            }
            else if (argsArr.Length == 1)
            {
                numArgsEx = 1;
                singleArg = argsArr[0];
            }
        }

        // Special-case delegates that we know about to avoid the
        // expensive DynamicInvoke call.
        if (numArgsEx == 0)
        {
            if (callback is Action action)
            {
                action();
            }
            else
            {
                if (callback is Dispatcher.ShutdownCallback shutdownCallback)
                    shutdownCallback();
                else
                    // The delegate could return anything.
                    result = callback.DynamicInvoke();
            }
        }
        else if (numArgsEx == 1)
        {
            if (callback is DispatcherOperationCallback dispatcherOperationCallback)
            {
                result = dispatcherOperationCallback(singleArg);
            }
            else
            {
                if (callback is SendOrPostCallback sendOrPostCallback)
                {
                    sendOrPostCallback(singleArg);
                }
                else
                {
                    if (numArgs == -1)
                        // Explicitly pass an object[] to DynamicInvoke so that
                        // it will not try to wrap the arg in another object[].
                        result = callback.DynamicInvoke((object[])args);
                    else
                        // By pass the args parameter as a single object,
                        // DynamicInvoke will wrap it in an object[] due to the
                        // params keyword.
                        result = callback.DynamicInvoke(args);
                }
            }
        }
        else
        {
            // Explicitly pass an object[] to DynamicInvoke so that
            // it will not try to wrap the arg in another object[].
            result = callback.DynamicInvoke((object[])args);
        }

        return result;
    }

    private bool FilterException(object source, Exception e)
    {
        // If we have a Catch handler we should catch the exception
        // unless the Filter handler says we shouldn't.
        var shouldCatch = null != Catch;
        if (null != Filter) shouldCatch = Filter(source, e);
        return shouldCatch;
    }

    // This returns false when caller should rethrow the exception.
    // true means Exception is "handled" and things just continue on.
    private bool CatchException(object source, Exception e, Delegate catchHandler)
    {
        if (catchHandler != null)
        {
            if (catchHandler is DispatcherOperationCallback)
                ((DispatcherOperationCallback)catchHandler)(null);
            else
                catchHandler.DynamicInvoke(null);
        }

        if (null != Catch)
            return Catch(source, e);

        return false;
    }

    public event CatchHandler Catch;
    public event FilterHandler Filter;
}