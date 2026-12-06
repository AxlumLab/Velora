// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Runtime.InteropServices;
using System.Windows.Threading;
using MS.Win32;

namespace System.Windows.Interop;

internal class HwndPanningFeedback
{
    private readonly HwndSource _hwndSource;

    private int _deviceOffsetX;
    private int _deviceOffsetY;
    private bool _inInertia;

    private bool _isProvidingPanningFeedback;
    private DispatcherOperation _updatePanningOperation;

    public HwndPanningFeedback(HwndSource hwndSource)
    {
        ArgumentNullException.ThrowIfNull(hwndSource);

        _hwndSource = hwndSource;
    }

    private static bool IsSupported => OperatingSystemVersionCheck.IsVersionOrLater(OperatingSystemVersion.Windows7);

    private HandleRef Handle
    {
        get
        {
            if (_hwndSource != null)
            {
                var handle = _hwndSource.Handle;
                if (handle != IntPtr.Zero) return new HandleRef(_hwndSource, handle);
            }

            return new HandleRef();
        }
    }

    public void UpdatePanningFeedback(Vector totalOverpanOffset, bool inInertia)
    {
        if (_hwndSource != null && IsSupported)
        {
            if (!_isProvidingPanningFeedback)
                _isProvidingPanningFeedback = UnsafeNativeMethods.BeginPanningFeedback(Handle);

            if (_isProvidingPanningFeedback)
            {
                var deviceOffset = _hwndSource.TransformToDevice((Point)totalOverpanOffset);
                _deviceOffsetX = (int)deviceOffset.X;
                _deviceOffsetY = (int)deviceOffset.Y;
                _inInertia = inInertia;

                _updatePanningOperation ??= _hwndSource.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                    new DispatcherOperationCallback(OnUpdatePanningFeedback),
                    this);
            }
        }
    }

    private object OnUpdatePanningFeedback(object args)
    {
        var panningFeedback = (HwndPanningFeedback)args;
        _updatePanningOperation = null;
        UnsafeNativeMethods.UpdatePanningFeedback(panningFeedback.Handle, panningFeedback._deviceOffsetX,
            panningFeedback._deviceOffsetY, panningFeedback._inInertia);
        return null;
    }

    public void EndPanningFeedback(bool animateBack)
    {
        if (_hwndSource != null && _isProvidingPanningFeedback)
        {
            _isProvidingPanningFeedback = false;
            _updatePanningOperation?.Abort();
            _updatePanningOperation = null;
            UnsafeNativeMethods.EndPanningFeedback(Handle, animateBack);
        }
    }
}