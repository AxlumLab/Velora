// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using MS.Internal.Interop;

namespace MS.Win32;

internal class HwndSubclass : IDisposable
{
    // Perf bug: 1963989
    // _paramDispatcherCallbackOperation is a thread static member which should be reused to avoid
    // creating a new data structure every time we DispatcherCallbackOperation is called
    // It also contains the return results (handled and retValue) from DispatcherCallbackOperation call
    [ThreadStatic] private static DispatcherOperationCallbackParameter _paramDispatcherCallbackOperation;


    // Message to cause a detach.
    //      WPARAM=IntPtr returned from Attach(), or 0 to match all subclasses.
    //      LPARAM= 0 - normal (unhook subclass if it is first on the chain)
    //              1 - force unhooking subclass from the chain
    //              2 - force, and forward message to next WndProc
    internal static readonly WindowMessage DetachMessage;


    private static readonly NativeMethods.WndProc DefWndProcStub = DefWndProcWrapper;

    private static readonly IntPtr DefWndProc;
    private NativeMethods.WndProc _attachedWndProc;
    private Bond _bond;

    private DispatcherOperationCallback _dispatcherOperationCallback;
    private GCHandle _gcHandle;
    private WeakReference _hook;

    private IntPtr _hwndAttached;
    private HandleRef _hwndHandleRef;
    private IntPtr _oldWndProc;

    static HwndSubclass()
    {
        DetachMessage = UnsafeNativeMethods.RegisterWindowMessage("HwndSubclass.DetachMessage");

        // Go find the address of DefWindowProc.
        var hModuleUser32 = UnsafeNativeMethods.GetModuleHandle(ExternDll.User32);
        var address = UnsafeNativeMethods.GetProcAddress(new HandleRef(null, hModuleUser32), "DefWindowProcW");

        DefWndProc = address;
    }

    internal HwndSubclass(HwndWrapperHook hook)
    {
        ArgumentNullException.ThrowIfNull(hook);

        _bond = Bond.Unattached;
        _hook = new WeakReference(hook);

        // Allocate a GC handle so that we won't be collected, even if all
        // references to us get released.  This is because a component outside
        // of the managed code (ie. the window we are subclassing) still holds
        // a reference to us - just not a reference that the GC recognizes.
        _gcHandle = GCHandle.Alloc(this);
    }

    // This is LIVE OBJECT because it has a GCHandle. The only time LIVE OBJECTS 
    // are destroyed is during Shutdown. But Shutdown cleanup is handled through 
    // the ManagedWndProcTracker and hence no work needs to happen here. PLEASE 
    // NOTE that reintroducing any cleanup logic in here will conflict with the cleanup 
    // logic in ManagedWndProcTracker and hence must be avoided. If this instance 
    // has been disposed its GCHandle is released at the time and hence this object 
    // is available for GC thereafter. Even in that case since all the cleanup has been 
    // done during dispose there is no further cleanup required.

    // ~HwndSubclass()
    // {
    //     // In Shutdown, the finalizer is called on LIVE OBJECTS.
    //     //
    //     // So this method can be called.  (even though we are pinned)
    //     // If it is, we're shutting down so it's OK to force unhooking
    //     // the subclass.
    //     DisposeImpl(true);
    // }

    public virtual void Dispose()
    {
        DisposeImpl(false);
    }

    private bool DisposeImpl(bool forceUnhook)
    {
        _hook = null;

        return UnhookWindowProc(forceUnhook);
    }

    internal IntPtr Attach(IntPtr hwnd)
    {
        if (_bond != Bond.Unattached)
            throw new InvalidOperationException(SR.HwndSubclassMultipleAttach);

        return CriticalAttach(hwnd);
    }


    internal bool Detach(bool force)
    {
        return CriticalDetach(force);
    }

    internal bool CriticalDetach(bool force)
    {
        bool detached;

        // If we have already detached, return immediately.
        if (_bond is Bond.Detached or Bond.Unattached)
        {
            detached = true;
        }
        else
        {
            // When we detach, we simply make a note of it.
            _bond = Bond.Orphaned;

            // try to unhook the subclass
            detached = DisposeImpl(force);
        }

        return detached;
    }

    internal void RequestDetach(bool force)
    {
        // Let the static version do the work.
        if (_hwndAttached != IntPtr.Zero) RequestDetach(_hwndAttached, (IntPtr)_gcHandle, force);
    }

    internal static void RequestDetach(IntPtr hwnd, IntPtr subclass, bool force)
    {
        if (hwnd == IntPtr.Zero) throw new ArgumentNullException(nameof(hwnd));
        if (subclass == IntPtr.Zero) throw new ArgumentNullException(nameof(subclass));

        var iForce = force ? 1 : 0;
        UnsafeNativeMethods.UnsafeSendMessage(hwnd, DetachMessage, subclass, iForce);
    }

    internal IntPtr SubclassWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam)
    {
        var retval = IntPtr.Zero;
        var handled = false;
        var message = (WindowMessage)msg;

        // If we are unattached and we receive a message, then we must have
        // been used as the original window proc.  In this case, we insert
        // ourselves as if the original window proc had been DefWindowProc.
        // We pass in DefWndProcStub as a workaround for a bug in UxTheme on
        // Windows XP. For details see the comment on the DefWndProcWrapper method.
        if (_bond == Bond.Unattached)
            HookWindowProc(hwnd, SubclassWndProc,
                Marshal.GetFunctionPointerForDelegate(DefWndProcStub));
        else if (_bond == Bond.Detached) throw new InvalidOperationException();

        var oldWndProc = _oldWndProc; // in case we get detached during this method

        if (message == DetachMessage)
        {
            // We received our special message to detach.  Make sure it is intended
            // for us by matching the bridge.
            if (wParam == IntPtr.Zero || wParam == (IntPtr)_gcHandle)
            {
                var param = (int)lParam; // 0 - normal, 1 - force, 2 - force and forward
                var force = param > 0;

                retval = CriticalDetach(force) ? new IntPtr(1) : IntPtr.Zero;
                handled = param < 2;
            }
        }
        else
        {
            // Pass this message to our delegate function.  Do this under
            // the exception filter/handlers of the dispatcher for this thread.
            var dispatcher = Dispatcher.FromThread(Thread.CurrentThread);
            if (dispatcher != null && !dispatcher.HasShutdownFinished)
            {
                _dispatcherOperationCallback ??= DispatcherCallbackOperation;

                // _paramDispatcherCallbackOperation is a thread static member which should be reused to avoid
                // creating a new data structure every time we call DispatcherCallbackOperation
                // Cache the param locally in case of reentrance and set _paramDispatcherCallbackOperation to null so reentrancy calls will create a new param
                _paramDispatcherCallbackOperation ??= new DispatcherOperationCallbackParameter();

                var param = _paramDispatcherCallbackOperation;
                _paramDispatcherCallbackOperation = null;
                param.hwnd = hwnd;
                param.msg = msg;
                param.wParam = wParam;
                param.lParam = lParam;
                //synchronous call
                var result = dispatcher.Invoke(
                    DispatcherPriority.Send,
                    _dispatcherOperationCallback,
                    param);


                if (result != null)
                {
                    handled = param.handled;
                    retval = param.retVal;
                }

                // Restore _paramDispatcherCallbackOperation to the previous value so we will reuse it on the next call
                _paramDispatcherCallbackOperation = param;
            }

            // Handle WM_NCDESTROY explicitly to forcibly clean up.
            if (message == WindowMessage.WM_NCDESTROY)
            {
                // The fact that we received this message means that we are
                // still in the call chain.  This is our last chance to clean
                // up, and no other message should be received by this window
                // proc again. It is OK to force a cleanup now.
                CriticalDetach(true);

                // Always pass the WM_NCDESTROY message down the chain!
                handled = false;
            }
        }

        // If our window proc didn't handle this message, pass it on down the
        // chain.
        if (!handled) retval = CallOldWindowProc(oldWndProc, hwnd, message, wParam, lParam);

        return retval;
    }

    internal IntPtr CriticalAttach(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) throw new ArgumentNullException(nameof(hwnd));
        if (_bond != Bond.Unattached) throw new InvalidOperationException();

        NativeMethods.WndProc newWndProc = SubclassWndProc;
        var oldWndProc = UnsafeNativeMethods.GetWindowLongPtr(new HandleRef(this, hwnd), NativeMethods.GWL_WNDPROC);
        HookWindowProc(hwnd, newWndProc, oldWndProc);

        // Return the GC handle as a unique identifier of this
        return (IntPtr)_gcHandle;
    }

    private object DispatcherCallbackOperation(object o)
    {
        var param = (DispatcherOperationCallbackParameter)o;
        param.handled = false;
        param.retVal = IntPtr.Zero;
        if (_bond == Bond.Attached)
            if (_hook.Target is HwndWrapperHook hook)
                // make the call
                param.retVal = hook(param.hwnd, param.msg, param.wParam, param.lParam, ref param.handled);

        return param;
    }

    private IntPtr CallOldWindowProc(IntPtr oldWndProc, IntPtr hwnd, WindowMessage msg, IntPtr wParam, IntPtr lParam)
    {
        return UnsafeNativeMethods.CallWindowProc(oldWndProc, hwnd, (int)msg, wParam, lParam);
    }

    private void HookWindowProc(IntPtr hwnd, NativeMethods.WndProc newWndProc, IntPtr oldWndProc)
    {
        _hwndAttached = hwnd;
        _hwndHandleRef = new HandleRef(null, _hwndAttached);
        _bond = Bond.Attached;

        _attachedWndProc = newWndProc;
        _oldWndProc = oldWndProc;
        var oldWndProc2 =
            UnsafeNativeMethods.CriticalSetWindowLong(_hwndHandleRef, NativeMethods.GWL_WNDPROC, _attachedWndProc);

        // Track this window so that we can rip out the managed window proc
        // when the CLR shuts down.
        ManagedWndProcTracker.TrackHwndSubclass(this, _hwndAttached);
    }

    // This method should only be called from Dispose. Otherwise assumptions about the disposing/finalize state could be violated.
    // force - when true, remove this subclass from the WndProc chain regardless of
    //          its current position.  When false, remove this subclass only
    //          if it is possible to do so without damaging other WndProcs
    //          (i.e. only if this is at the head of the chain).
    //
    // Removing this subclass from the WndProc chain when it is not at the head
    // also removes all other WndProcs that appear before this one on the chain,
    // so is generally not appropriate. It is OK in the following situations:
    //  a) in response to the WM_NCDESTROY message
    //  b) in response to the AppDomainProcessExit event
    //  c) in response to the AppDomainExit event
    // In cases (a) and (b) the HWND is being destroyed, so the earlier
    // WndProcs are no longer useful anyway.  In case (c), we have to remove
    // all managed code from the chain lest it be called after it has been
    // removed from memory;  removing earlier WndProcs is unfortunate, but
    // necessary.  [Note that at AppDomainExit we remove all managed WndProcs,
    // regardless of which AppDomain they came from.  There is room for
    // improvement here - we could remove only the ones belong to the AppDomain
    // that is exiting.  This situation seems too unlikely to worry about in V1.]
    //
    // This method returns true if the subclass is no longer in the WndProc chain.
    //
    private bool UnhookWindowProc(bool force)
    {
        // if we're not in the WndProc chain, there's nothing to do
        if (_bond is Bond.Unattached or Bond.Detached) return true;

        // we'll remove ourselves from the chain if we're at the head, or if
        // the 'force' parameter was true.
        if (!force)
        {
            var currentWndProc = UnsafeNativeMethods.GetWindowLongWndProc(new HandleRef(this, _hwndAttached));
            force = currentWndProc == _attachedWndProc;
        }

        // if we're not unhooking, return and report
        if (!force) return false;

        // unhook from the tracker
        _bond = Bond.Orphaned; // ignore messages while we're unhooking
        ManagedWndProcTracker.UnhookHwndSubclass(this);

        // unhook, the Win32 way
        try
        {
            UnsafeNativeMethods.CriticalSetWindowLong(_hwndHandleRef, NativeMethods.GWL_WNDPROC, _oldWndProc);
        }
        catch (Win32Exception e)
        {
            if (e.NativeErrorCode != 1400) // ERROR_INVALID_WINDOW_HANDLE
                throw;
        }


        // clear our state
        _bond = Bond.Detached;

        _oldWndProc = IntPtr.Zero;
        _attachedWndProc = null;
        _hwndAttached = IntPtr.Zero;
        _hwndHandleRef = new HandleRef(null, IntPtr.Zero);

        // un-Pin this object.
        // Note: the GC is free to collect this object at anytime
        // after we have freed this handle - that is, once all
        // other managed references go away.

        //AvDebug.Assert(_gcHandle.IsAllocated, "External GC handle has not been allocated.");

        // GCHandle is a non-nullable type.  Check GCHandle.IsAllocated before calling Free().
        if (_gcHandle.IsAllocated)
            _gcHandle.Free();

        return true;
    }


    private static IntPtr DefWndProcWrapper(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam)
    {
        return UnsafeNativeMethods.CallWindowProc(DefWndProc, hwnd, msg, wParam, lParam);
    }

    // This class is used as a parameter and return result for DispatcherCallbackOperation call
    private class DispatcherOperationCallbackParameter
    {
        internal bool handled;
        internal IntPtr hwnd, wParam, lParam, retVal;
        internal int msg;
    }

    private enum Bond
    {
        Unattached,
        Attached,
        Detached,
        Orphaned
    }
}