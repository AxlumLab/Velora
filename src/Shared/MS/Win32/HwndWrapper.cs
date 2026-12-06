// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Interop;

namespace MS.Win32;

internal class HwndWrapper : DispatcherObject, IDisposable
{
    // Message to cause a dispose.  We need this to ensure we destroy the window on the right thread.
    private static readonly WindowMessage s_msgGCMemory;

    private readonly bool _isInCreateWindow; // debugging variable (temporary)
    private readonly int _ownerThreadID;

    private readonly HwndWrapperHook _wndProc;
    private ushort _classAtom;


    private WeakReferenceList _hooks;
    private bool _isDisposed;

    static HwndWrapper()
    {
        s_msgGCMemory = UnsafeNativeMethods.RegisterWindowMessage("HwndWrapper.GetGCMemMessage");
    }

    public HwndWrapper(
        int classStyle,
        int style,
        int exStyle,
        int x,
        int y,
        int width,
        int height,
        string name,
        IntPtr parent,
        HwndWrapperHook[] hooks)
    {
        _ownerThreadID = Environment.CurrentManagedThreadId;


        // First, add the set of hooks.  This allows the hooks to receive the
        // messages sent to the window very early in the process.
        if (hooks != null)
            for (int i = 0, iEnd = hooks.Length; i < iEnd; i++)
                if (null != hooks[i])
                    AddHook(hooks[i]);


        _wndProc = WndProc;

        // We create the HwndSubclass object so that we can use its
        // window proc directly.  We will not be "subclassing" the
        // window we create.
        HwndSubclass hwndSubclass = new(_wndProc);

        // Register a unique window class for this instance.
        NativeMethods.WNDCLASSEX_D wc_d = new();

        var hNullBrush = UnsafeNativeMethods.CriticalGetStockObject(NativeMethods.NULL_BRUSH);

        if (hNullBrush == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());

        var hInstance = UnsafeNativeMethods.GetModuleHandle(null);

        // We need to keep the Delegate object alive through the call to CreateWindowEx().
        // Subclass.WndProc will install a better delegate (to the same function) when it
        // processes the first message.
        // But this first delegate needs be held alive until then.
        NativeMethods.WndProc initialWndProc = hwndSubclass.SubclassWndProc;

        // The class name is a concat of AppName, ThreadName, and RandomNumber.
        // Register will fail if the string gets over 255 in length.
        // So limit each part to a reasonable amount.
        string appName;
        var currentDomainFriendlyName = AppDomain.CurrentDomain.FriendlyName;
        if (null != currentDomainFriendlyName && 128 <= currentDomainFriendlyName.Length)
            appName = currentDomainFriendlyName[..128];
        else
            appName = currentDomainFriendlyName;

        string threadName;
        if (null != Thread.CurrentThread.Name && 64 <= Thread.CurrentThread.Name.Length)
            threadName = Thread.CurrentThread.Name[..64];
        else
            threadName = Thread.CurrentThread.Name;

        // Create a suitable unique class name.
        _classAtom = 0;
        var randomName = Guid.NewGuid().ToString();
        var className = string.Format(CultureInfo.InvariantCulture, "HwndWrapper[{0};{1};{2}]", appName, threadName,
            randomName);

        wc_d.cbSize = Marshal.SizeOf(typeof(NativeMethods.WNDCLASSEX_D));
        wc_d.style = classStyle;
        wc_d.lpfnWndProc = initialWndProc;
        wc_d.cbClsExtra = 0;
        wc_d.cbWndExtra = 0;
        wc_d.hInstance = hInstance;
        wc_d.hIcon = IntPtr.Zero;
        wc_d.hCursor = IntPtr.Zero;
        wc_d.hbrBackground = hNullBrush;
        wc_d.lpszMenuName = "";
        wc_d.lpszClassName = className;
        wc_d.hIconSm = IntPtr.Zero;

        // Register the unique class for this instance.
        // Note we use a GUID in the name so we are confident that
        // the class name should be unique.  And RegisterClassEx won't
        // fail (for that reason).
        _classAtom = UnsafeNativeMethods.RegisterClassEx(wc_d);

        // call CreateWindow
        _isInCreateWindow = true;
        try
        {
            Handle = UnsafeNativeMethods.CreateWindowEx(exStyle,
                className,
                name,
                style,
                x,
                y,
                width,
                height,
                new HandleRef(null, parent),
                new HandleRef(null, IntPtr.Zero),
                new HandleRef(null, IntPtr.Zero),
                null);
        }
        finally
        {
            _isInCreateWindow = false;
            if (Handle == 0)
                // Because the HwndSubclass is pinned, but the HWND creation failed,
                // we need to manually clean it up.
                hwndSubclass.Dispose();
        }

        GC.KeepAlive(initialWndProc);
    }

    public IntPtr Handle { get; private set; }

    public virtual void Dispose()
    {
        //             VerifyAccess();

        Dispose( /*disposing = */ true,
            /*isHwndBeingDestroyed = */ false);
        GC.SuppressFinalize(this);
    }


    ~HwndWrapper()
    {
        Dispose( /*disposing = */ false,
            /*isHwndBeingDestroyed = */ false);
    }

    // internal Dispose(bool, bool)
    private void Dispose(bool disposing, bool isHwndBeingDestroyed)
    {
        if (_isDisposed)
            // protect against re-entrancy:  Calling DestroyWindow here will send
            // a WM_NCDESTROY -- WndProc may catch this and call Dispose again.
            return;

        if (disposing)
            // diposing == false means we're being called from the finalizer
            // and can't follow any reference types that may themselves be
            // finalizable - thus don't call the Disposed callback.
            // Notify listeners that we are being disposed.
            if (Disposed != null)
                Disposed(this, EventArgs.Empty);

        // We are now considered disposed.
        _isDisposed = true;


        if (isHwndBeingDestroyed)
        {
            // The window is in the process of being destroyed.  We can't call UnregisterClass yet
            // so we'll ask the Dispatcher to do it later when the window is gone.
            Dispatcher.BeginInvoke(DispatcherPriority.Normal, (DispatcherOperationCallback)UnregisterClass, _classAtom);
        }
        else if (Handle != 0)
        {
            // The window isn't in the process of being destroyed and it hasn't been destroyed yet
            // (we know this since we're listening for WM_NCDESTROY).  Since we're being disposed
            // we destroy it now.

            if (Environment.CurrentManagedThreadId == _ownerThreadID)
                // We are the owner thread, we can safely destroy the window and unregister
                // the class
                DestroyWindow(new DestroyWindowArgs(Handle, _classAtom));
            else
                // Post a DispatcherOperation to ask the owner thread to destroy the window for us.
                Dispatcher.BeginInvoke(
                    DispatcherPriority.Normal,
                    (DispatcherOperationCallback)DestroyWindow,
                    new DestroyWindowArgs(Handle, _classAtom));
        }


        _classAtom = 0;
        Handle = default;
    }

    public event EventHandler Disposed;

    public void AddHook(HwndWrapperHook hook)
    {
        _hooks ??= [];
        _hooks.Insert(0, hook);
    }

    internal void AddHookLast(HwndWrapperHook hook)
    {
        _hooks ??= [];
        _hooks.Add(hook);
    }

    public void RemoveHook(HwndWrapperHook hook)
    {
        _hooks?.Remove(hook);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // The default result for messages we handle is 0.
        var result = IntPtr.Zero;
        var message = (WindowMessage)msg;

        // Call all of the hooks
        if (_hooks is not null)
            foreach (HwndWrapperHook hook in _hooks)
            {
                result = hook(hwnd, msg, wParam, lParam, ref handled);

                CheckForCreateWindowFailure(result, handled);

                if (handled) break;
            }

        if (message == WindowMessage.WM_NCDESTROY)
        {
            Dispose( /*disposing = */ true,
                /*isHwndBeingDestroyed = */ true);
            GC.SuppressFinalize(this);

            // We want the default window proc to process this message as
            // well, so we mark it as unhandled.
            handled = false;
        }
        else if (message == s_msgGCMemory)
        {
            // This is a special message we respond to by forcing a GC Collect.  This
            // is used by test apps and such.
            var lHeap = (IntPtr)GC.GetTotalMemory(wParam == new IntPtr(1) ? true : false);
            result = lHeap;
            handled = true;
        }

        CheckForCreateWindowFailure(result, true);

        // return our result
        return result;
    }

    private void CheckForCreateWindowFailure(IntPtr result, bool handled)
    {
        if (!_isInCreateWindow)
            return;

        if (IntPtr.Zero != result)
        {
            Debug.WriteLine("Non-zero WndProc result=" + result);
            if (handled)
            {
                if (Debugger.IsAttached)
                    Debugger.Break();
                else
                    throw new InvalidOperationException();
            }
        }
    }


    internal static object DestroyWindow(object args)
    {
        var handle = ((DestroyWindowArgs)args).Handle;
        var classAtom = ((DestroyWindowArgs)args).ClassAtom;

        Invariant.Assert(handle != 0,
            "Attempting to destroy an invalid hwnd");

        UnsafeNativeMethods.DestroyWindow(new HandleRef(null, handle));

        UnregisterClass(classAtom);

        return null;
    }

    internal static object UnregisterClass(object arg)
    {
        var classAtom = (ushort)arg;

        if (classAtom != 0)
        {
            var hInstance = UnsafeNativeMethods.GetModuleHandle(null);
            UnsafeNativeMethods.UnregisterClass(
                new IntPtr(classAtom), //* this function is defined as taking a type lpClassName - but this can be an atom. 2 Low Bytes are the atom*/ 
                hInstance);
        }

        return null;
    }

    // This is used only so that DestroyWindow can take a single object parameter
    // in order for it to be called by a DispatcherOperationCallback
    internal class DestroyWindowArgs
    {
        public DestroyWindowArgs(IntPtr handle, ushort classAtom)
        {
            Handle = handle;
            ClassAtom = classAtom;
        }

        public IntPtr Handle { get; }

        public ushort ClassAtom { get; }
    }
} // class RawWindow