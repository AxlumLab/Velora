// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//      A wrapper for a top-level hidden window that is used to process
//      messages broadcasted to top-level windows only (such as DWM's
//      WM_DWMCOMPOSITIONCHANGED). If the WPF application doesn't have
//      a top-level window (as it is the case for XBAP applications),
//      such messages would have been ignored.

using System.Runtime.InteropServices;
using MS.Internal.Interop;
using MS.Win32;
using HRESULT = MS.Internal.HRESULT;

namespace System.Windows.Media;

internal class MediaContextNotificationWindow : IDisposable
{
    static MediaContextNotificationWindow()
    {
#if !WPF_XPLAT
        s_channelNotifyMessage = UnsafeNativeMethods.RegisterWindowMessage("MilChannelNotify");
        s_dwmRedirectionEnvironmentChanged =
 UnsafeNativeMethods.RegisterWindowMessage("DwmRedirectionEnvironmentChangedHint");
#endif
    }

    //+---------------------------------------------------------------------
    //
    //  Internal Methods
    //


    internal MediaContextNotificationWindow(MediaContext ownerMediaContext)
    {
        // Remember the pointer to the owner MediaContext that we'll forward the broadcasts to.
        _ownerMediaContext = ownerMediaContext;

#if WPF_XPLAT
        _isDisposed = false;
#else
        // Create a top-level, invisible window so we can get the WM_DWMCOMPOSITIONCHANGED
        // and other DWM notifications that are broadcasted to top-level windows only.
        HwndWrapper hwndNotification;
        hwndNotification =
 new HwndWrapper(0, NativeMethods.WS_POPUP, 0, 0, 0, 0, 0, "MediaContextNotificationWindow", IntPtr.Zero, null);

        _hwndNotificationHook = new HwndWrapperHook(MessageFilter);

        _hwndNotification = hwndNotification;
        _hwndNotification.AddHook(_hwndNotificationHook);

        _isDisposed = false;

        //
        // On Vista, we need to know when the Magnifier goes on and off
        // in order to switch to and from software rendering because the
        // Vista Magnifier cannot magnify D3D content. To receive the
        // window message informing us of this, we must tell the DWM
        // we are MIL content.
        //
        // The Win7 Magnifier can magnify D3D content so it's not an
        // issue there. In fact, Win7 doesn't even send the WM.
        //
        // If the DWM is not running, this call will result in NoOp.
        //

        ChangeWindowMessageFilter(s_dwmRedirectionEnvironmentChanged, 1 /* MSGFLT_ADD */);
        MS.Internal.HRESULT.Check(MilContent_AttachToHwnd(_hwndNotification.Handle));
#endif
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
#if !WPF_XPLAT
            //
            // If DWM is not running, this call will result in NoOp.
            //
            MS.Internal.HRESULT.Check(MilContent_DetachFromHwnd(_hwndNotification.Handle));

            _hwndNotification.Dispose();

            _hwndNotificationHook = null;
#endif
            _hwndNotification = null;

            _ownerMediaContext = null;

            _isDisposed = true;

            GC.SuppressFinalize(this);
        }
    }


    //+---------------------------------------------------------------------
    //
    //  Private Methods
    //


    internal void SetAsChannelNotificationWindow()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, typeof(MediaContextNotificationWindow));

#if !WPF_XPLAT
        _ownerMediaContext.Channel.SetNotificationWindow(_hwndNotification.Handle, s_channelNotifyMessage);
#endif
    }

    private IntPtr MessageFilter(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, typeof(MediaContextNotificationWindow));

        var message = (WindowMessage)msg;
        Debug.Assert(_ownerMediaContext != null);

        if (message == WindowMessage.WM_DWMCOMPOSITIONCHANGED)
            //
            // We need to register as MIL content to receive the Vista Magnifier messages
            // (see comments in ctor).
            //
            // We're going to attempt to attach to DWM every time the desktop composition
            // state changes to ensure that we properly handle DWM crashing/restarting/etc.
            //
            HRESULT.Check(MilContent_AttachToHwnd(_hwndNotification.Handle));
        else if (message == s_channelNotifyMessage)
            _ownerMediaContext.NotifyChannelMessage();
        else if (message == s_dwmRedirectionEnvironmentChanged) MediaSystem.NotifyRedirectionEnvironmentChanged();

        return IntPtr.Zero;
    }

#if WPF_XPLAT
    private static int MilContent_AttachToHwnd(IntPtr hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("milcore!MilContent_AttachToHwnd");
        return default;
    }
#else
    [DllImport(DllImport.MilCore)]
    private static extern int MilContent_AttachToHwnd(
        IntPtr hwnd
        );
#endif

#if WPF_XPLAT
    private static int MilContent_DetachFromHwnd(IntPtr hwnd)
    {
        VeloraWin32Trace.LogUnimplemented("milcore!MilContent_DetachFromHwnd");
        return default;
    }
#else
    [DllImport(DllImport.MilCore)]
    private static extern int MilContent_DetachFromHwnd(
        IntPtr hwnd
        );
#endif

    private void ChangeWindowMessageFilter(WindowMessage message, uint flag)
    {
        // Find the address of ChangeWindowMessageFilter in user32.dll.
        IntPtr user32Module = UnsafeNativeMethods.GetModuleHandle("user32.dll");

        // Get the address of the function. If this fails it means the OS
        // doesn't support this function, in which case we don't
        // need to do anything further.
        IntPtr functionAddress = UnsafeNativeMethods.GetProcAddressNoThrow(
            new HandleRef(null, user32Module),
            "ChangeWindowMessageFilter");

        if (functionAddress != IntPtr.Zero)
        {
            // Convert the function pointer into a callable delegate and then call it
            var function = Marshal.GetDelegateForFunctionPointer(
                functionAddress,
                typeof(ChangeWindowMessageFilterNative)) as ChangeWindowMessageFilterNative;

            function(message, flag);
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void ChangeWindowMessageFilterNative(WindowMessage message, uint flag);


    //+---------------------------------------------------------------------
    //
    //  Private Fields
    //


    private bool _isDisposed;

    // The owner MediaContext
    private MediaContext _ownerMediaContext;

    // A top-level hidden window.
    private HwndWrapper _hwndNotification;

#if !WPF_XPLAT
    // The message filter hook for the top-level hidden window.
    private HwndWrapperHook _hwndNotificationHook;
#endif

    // The window message used to announce a channel notification.
    private static readonly WindowMessage s_channelNotifyMessage = 0;

    // We receive this when the Vista Magnifier goes on/off
    private static readonly WindowMessage s_dwmRedirectionEnvironmentChanged = 0;
}