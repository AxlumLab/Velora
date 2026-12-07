// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Media;

[StructLayout(LayoutKind.Sequential)]
internal struct EventProxyDescriptor
{
    internal delegate void Dispose(
        ref EventProxyDescriptor pEPD
    );

    internal delegate int RaiseEvent(
        ref EventProxyDescriptor pEPD,
        [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)]
        byte[] buffer,
        uint cb
    );

    internal Dispose pfnDispose;
    internal RaiseEvent pfnRaiseEvent;

    internal static void StaticDispose(ref EventProxyDescriptor pEPD)
    {
        Debug.Assert((IntPtr)pEPD.m_handle != IntPtr.Zero,
            "If this asserts fires: Why is it firing? It might be legal in future.");
        var epw = (EventProxyWrapper)pEPD.m_handle.Target;
        pEPD.m_handle.Free();
    }

    internal GCHandle m_handle;
}

internal static class EventProxyStaticPtrs
{
    internal static EventProxyDescriptor.Dispose pfnDispose;
    internal static EventProxyDescriptor.RaiseEvent pfnRaiseEvent;

    static EventProxyStaticPtrs()
    {
        pfnDispose = EventProxyDescriptor.StaticDispose;
        pfnRaiseEvent = EventProxyWrapper.RaiseEvent;
    }
}

internal class EventProxyWrapper
{
    private readonly WeakReference target;


    private EventProxyWrapper(IInvokable invokable)
    {
        target = new WeakReference(invokable);
    }


    public int RaiseEvent(byte[] buffer, uint cb)
    {
        try
        {
            ObjectDisposedException.ThrowIf(target == null, typeof(EventProxyWrapper));
            var invokable = (IInvokable)target.Target;
            if (invokable != null)
                invokable.RaiseEvent(buffer, (int)cb);
            else
                // return E_HANDLE to notify that object is no longer alive
                return NativeMethods.E_HANDLE;
        }
        catch (Exception e)
        {
            return Marshal.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }


    internal static EventProxyWrapper FromEPD(ref EventProxyDescriptor epd)
    {
        Debug.Assert((IntPtr)epd.m_handle != IntPtr.Zero, "Stream is disposed.");
        var handle = epd.m_handle;
        return (EventProxyWrapper)handle.Target;
    }

    internal static int RaiseEvent(ref EventProxyDescriptor pEPD, byte[] buffer, uint cb)
    {
        var target = FromEPD(ref pEPD);
        if (target != null) return target.RaiseEvent(buffer, cb);

        return NativeMethods.E_HANDLE;
    }


    internal static SafeMILHandle CreateEventProxyWrapper(IInvokable invokable)
    {
        ArgumentNullException.ThrowIfNull(invokable);


        EventProxyWrapper epw = new(invokable);
        EventProxyDescriptor epd = new()
        {
            pfnDispose = EventProxyStaticPtrs.pfnDispose,
            pfnRaiseEvent = EventProxyStaticPtrs.pfnRaiseEvent,

            m_handle = GCHandle.Alloc(epw, GCHandleType.Normal)
        };

        HRESULT.Check(MILCreateEventProxy(ref epd, out var eventProxy));

        return eventProxy;
    }


#if WPF_XPLAT
    private static int MILCreateEventProxy(ref EventProxyDescriptor pEPD, out SafeMILHandle ppEventProxy)
    {
        VeloraWin32Trace.LogUnimplemented("milcore!MILCreateEventProxy");
        ppEventProxy = default;
        return default;
    }
#else
    [DllImport(DllImport.MilCore)]
    private static extern int /* HRESULT */ MILCreateEventProxy(ref EventProxyDescriptor pEPD, out SafeMILHandle ppEventProxy);
#endif
}