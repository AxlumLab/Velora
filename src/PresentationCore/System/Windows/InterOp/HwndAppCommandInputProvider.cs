// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.Interop;
using MS.Win32;

namespace System.Windows.Interop;

internal sealed class HwndAppCommandInputProvider : DispatcherObject, IInputProvider, IDisposable
{
    private InputProviderSite _site;

    private HwndSource _source;

    internal HwndAppCommandInputProvider(HwndSource source)
    {
        _site = InputManager.Current.RegisterInputProvider(this);
        _source = source;
    }

    public void Dispose()
    {
        _site?.Dispose();
        _site = null;
        _source = null;
    }

    bool IInputProvider.ProvidesInputForRootVisual(Visual v)
    {
        Debug.Assert(null != _source);
        return _source.RootVisual == v;
    }

    void IInputProvider.NotifyDeactivate()
    {
    }

    internal IntPtr FilterMessage(IntPtr hwnd, WindowMessage msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // It is possible to be re-entered during disposal.  Just return.
        if (_source is null) return IntPtr.Zero;

        if (msg == WindowMessage.WM_APPCOMMAND)
        {
            // WM_APPCOMMAND message notifies a window that the user generated an application command event,
            // for example, by clicking an application command button using the mouse or typing an application command
            // key on the keyboard.
            RawAppCommandInputReport report = new(
                _source,
                InputMode.Foreground,
                SafeNativeMethods.GetMessageTime(),
                GetAppCommand(lParam),
                GetDevice(lParam),
                InputType.Command);

            handled = _site.ReportInput(report);
        }

        return handled ? new IntPtr(1) : IntPtr.Zero;
    }

    private static int GetAppCommand(IntPtr lParam)
    {
        return (short)(NativeMethods.SignedHIWORD(NativeMethods.IntPtrToInt32(lParam)) &
                       ~NativeMethods.FAPPCOMMAND_MASK);
    }

    private static InputType GetDevice(IntPtr lParam)
    {
        var inputType = InputType.Hid;

        // Implementation of the GET_DEVICE_LPARAM macro defined in Winuser.h
        // Returns either FAPPCOMMAND_KEY (the user pressed a key), FAPPCOMMAND_MOUSE
        // (the user clicked a mouse button) or FAPPCOMMAND_OEM (unknown device)
        var deviceId = (ushort)(NativeMethods.SignedHIWORD(NativeMethods.IntPtrToInt32(lParam)) &
                                NativeMethods.FAPPCOMMAND_MASK);

        inputType = deviceId switch
        {
            NativeMethods.FAPPCOMMAND_MOUSE => InputType.Mouse,
            NativeMethods.FAPPCOMMAND_KEY => InputType.Keyboard,
            _ => InputType.Hid // Unknown device id or FAPPCOMMAND_OEM.
            // In either cases we set it to the generic human interface device.
        };
        return inputType;
    }
}