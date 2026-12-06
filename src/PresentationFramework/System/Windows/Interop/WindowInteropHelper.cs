// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implements Avalon WindowInteropHelper classes, which helps
//              interop b/w legacy and Avalon Window.
//


using MS.Internal;

namespace System.Windows.Interop;

public sealed class WindowInteropHelper
{
    private readonly Window _window;

    public WindowInteropHelper(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _window = window;
    }


    public IntPtr Handle
    {
        get
        {
            Invariant.Assert(_window != null, "Cannot be null since we verify in the constructor");
            return _window.Handle;
        }
    }

    public IntPtr Owner
    {
        get
        {
            Debug.Assert(_window != null, "Cannot be null since we verify in the constructor");
            return _window.OwnerHandle;
        }
        set
        {
            Debug.Assert(_window != null, "Cannot be null since we verify in the constructor");
            // error checking done in Window
            _window.OwnerHandle = value;
        }
    }


    public IntPtr EnsureHandle()
    {
        if (Handle == IntPtr.Zero) _window.CreateSourceWindow(false /*create hwnd during show*/);

        return Handle;
    }
}