// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Definition for Unmanaged Handle. Provides identity (handle), 
//              which can be used in unmanaged world. 
//

namespace MS.Internal.PtsHost;

internal class UnmanagedHandle : IDisposable
{
    protected UnmanagedHandle(PtsContext ptsContext)
    {
        PtsContext = ptsContext;
        Handle = ptsContext.CreateHandle(this);
    }

    internal IntPtr Handle { get; private set; }

    internal PtsContext PtsContext { get; }

    public virtual void Dispose()
    {
        try
        {
            PtsContext.ReleaseHandle(Handle);
        }
        finally
        {
            Handle = IntPtr.Zero;
        }

        GC.SuppressFinalize(this);
    }
}