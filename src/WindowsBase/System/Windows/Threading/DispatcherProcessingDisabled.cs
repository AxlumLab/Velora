// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public struct DispatcherProcessingDisabled : IDisposable
{
    public void Dispose()
    {
        if (_dispatcher != null)
        {
            _dispatcher.VerifyAccess();

            _dispatcher._disableProcessingCount--;
            _dispatcher = null;
        }
    }

    public override bool Equals(object obj)
    {
        if (obj is null or not DispatcherProcessingDisabled)
            return false;

        return _dispatcher == ((DispatcherProcessingDisabled)obj)._dispatcher;
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public static bool operator ==(DispatcherProcessingDisabled left, DispatcherProcessingDisabled right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(DispatcherProcessingDisabled left, DispatcherProcessingDisabled right)
    {
        return !left.Equals(right);
    }

    internal Dispatcher _dispatcher; // set by Dispatcher
}