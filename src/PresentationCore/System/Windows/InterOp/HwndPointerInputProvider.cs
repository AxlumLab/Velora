// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Input.StylusPointer;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.Interop;
using MS.Win32;
using UnsafeNativeMethods = MS.Win32.Pointer.UnsafeNativeMethods;

namespace System.Windows.Interop;

internal sealed class HwndPointerInputProvider : DispatcherObject, IStylusInputProvider
{
    private readonly PointerLogic _pointerLogic;

    private readonly HwndSource _source;

    private PointerStylusDevice _currentStylusDevice;

    private PointerTabletDevice _currentTabletDevice;

    private bool _disposed;

    private InputProviderSite _site;


    internal HwndPointerInputProvider(HwndSource source)
    {
        _site = InputManager.Current.RegisterInputProvider(this);

        _source = source;
        _pointerLogic = StylusLogic.GetCurrentStylusLogicAs<PointerLogic>();

        // Register the stylus plugin manager
        _pointerLogic.PlugInManagers[_source] = new PointerStylusPlugInManager(_source);

        // Store if this window is enabled or disabled
        int style = MS.Win32.UnsafeNativeMethods.GetWindowLong(new HandleRef(this, source.Handle),
            NativeMethods.GWL_STYLE);
        IsWindowEnabled = (style & NativeMethods.WS_DISABLED) == 0;
    }


    internal bool IsWindowEnabled { get; private set; }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }


    IntPtr IStylusInputProvider.FilterMessage(IntPtr hwnd, WindowMessage msg, IntPtr wParam, IntPtr lParam,
        ref bool handled)
    {
        handled = false;

        // Do not process any messages if the stack was disabled via reflection hack
        if (PointerLogic.IsEnabled)
            switch (msg)
            {
                case WindowMessage.WM_ENABLE:
                {
                    IsWindowEnabled = NativeMethods.IntPtrToInt32(wParam) == 1;
                }
                    break;
                case WindowMessage.WM_POINTERENTER:
                {
                    // Enter can be processed as an InRange.  
                    // The MSDN documentation is not correct for InRange (according to feisu)
                    // As such, using enter is the correct way to generate this.  This is also what DirectInk uses.
                    handled = ProcessMessage(GetPointerId(wParam), RawStylusActions.InRange, Environment.TickCount);
                }
                    break;
                case WindowMessage.WM_POINTERUPDATE:
                {
                    handled = ProcessMessage(GetPointerId(wParam), RawStylusActions.Move, Environment.TickCount);
                }
                    break;
                case WindowMessage.WM_POINTERDOWN:
                {
                    handled = ProcessMessage(GetPointerId(wParam), RawStylusActions.Down, Environment.TickCount);
                }
                    break;
                case WindowMessage.WM_POINTERUP:
                {
                    handled = ProcessMessage(GetPointerId(wParam), RawStylusActions.Up, Environment.TickCount);
                }
                    break;
                case WindowMessage.WM_POINTERLEAVE:
                {
                    // Leave can be processed as an OutOfRange.  
                    // The MSDN documentation is not correct for OutOfRange (according to feisu)
                    // As such, using leave is the correct way to generate this.  This is also what DirectInk uses.
                    handled = ProcessMessage(GetPointerId(wParam), RawStylusActions.OutOfRange, Environment.TickCount);
                }
                    break;
            }

        return IntPtr.Zero;
    }


    public bool ProvidesInputForRootVisual(Visual v)
    {
        return false;
    }

    public void NotifyDeactivate()
    {
    }

    ~HwndPointerInputProvider()
    {
        Dispose(false);
    }

    private void Dispose(bool disposing)
    {
        if (!_disposed)
            if (disposing)
            {
                _site?.Dispose();
                _site = null;

                _pointerLogic.PlugInManagers.Remove(_source);
            }

        _disposed = true;
    }


    private uint GetPointerId(IntPtr wParam)
    {
        return (uint)NativeMethods.SignedLOWORD(wParam);
    }

    private int[] GenerateRawStylusData(PointerData pointerData, PointerTabletDevice tabletDevice)
    {
        // Since we are copying raw pointer data, we want to use every property supported by this pointer.
        // We may never access some of the unknown (unsupported by WPF) properties, but they should be there
        // for consumption by the developer.
        var pointerPropertyCount = tabletDevice.DeviceInfo.SupportedPointerProperties.Length;

        // The data is as wide as the pointer properties and is per history point
        var rawPointerData = new int[pointerPropertyCount * pointerData.Info.historyCount];

        int[] data = [];

        // Get the raw data formatted to our supported properties
        if (UnsafeNativeMethods.GetRawPointerDeviceData(
                pointerData.Info.pointerId,
                pointerData.Info.historyCount,
                (uint)pointerPropertyCount,
                tabletDevice.DeviceInfo.SupportedPointerProperties,
                rawPointerData))
        {
            // Get the X and Y offsets to translate device coords to the origin of the hwnd
            GetOriginOffsetsLogical(out var originOffsetX, out var originOffsetY);

            var numButtons = tabletDevice.DeviceInfo.SupportedPointerProperties.Length -
                             tabletDevice.DeviceInfo.SupportedButtonPropertyIndex;

            var rawDataPointSize = numButtons > 0 ? pointerPropertyCount - numButtons + 1 : pointerPropertyCount;

            // Instead of a single entry for each button we use one entry for all buttons so reflect that in the raw data size
            data = new int[rawDataPointSize * pointerData.Info.historyCount];

            // Skip to the beginning of each stylus point in both the target WPF array and the pointer data array.
            // The pointer data is arranged from last point to first point in the history while WPF data is arranged
            // the reverse of this (in whole stylus points).  Therefore we need to fill backward from pointer data
            // via stylus point strides.
            for (int i = 0, j = rawPointerData.Length - pointerPropertyCount;
                 i < data.Length;
                 i += rawDataPointSize, j -= pointerPropertyCount)
            {
                Array.Copy(rawPointerData, j, data, i, rawDataPointSize);

                // Apply offsets from the origin to raw pointer data here
                data[i + StylusPointDescription.RequiredXIndex] -= originOffsetX;
                data[i + StylusPointDescription.RequiredYIndex] -= originOffsetY;

                if (numButtons > 0)
                {
                    var buttonIndex = i + rawDataPointSize - 1;

                    // The last data point probably has garbage in it, so clear it to store button info
                    data[buttonIndex] = 0;

                    // Condense any leftover button properties into a single entry
                    for (var k = tabletDevice.DeviceInfo.SupportedButtonPropertyIndex; k < pointerPropertyCount; k++)
                    {
                        var mask = rawPointerData[j + k] << (k - tabletDevice.DeviceInfo.SupportedButtonPropertyIndex);
                        data[buttonIndex] |= mask;
                    }
                }
            }
        }

        return data;
    }


    private bool ProcessMessage(uint pointerId, RawStylusActions action, int timestamp)
    {
        var handled = false;

        // Acquire all pointer data needed
        PointerData data = new(pointerId);

        // Only process touch or pen messages, do not process mouse or touchpad
        if (data.IsValid
            && (data.Info.pointerType == UnsafeNativeMethods.POINTER_INPUT_TYPE.PT_TOUCH
                || data.Info.pointerType == UnsafeNativeMethods.POINTER_INPUT_TYPE.PT_PEN))
        {
            uint cursorId = 0;

            if (UnsafeNativeMethods.GetPointerCursorId(pointerId, ref cursorId))
            {
                var deviceId = data.Info.sourceDevice;

                // If we cannot acquire the latest tablet and stylus then wait for the
                // next message.
                if (!UpdateCurrentTabletAndStylus(deviceId, cursorId)) return false;

                // Convert move to InAirMove if applicable
                if (action == RawStylusActions.Move
                    && !data.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_INCONTACT)
                    && data.Info.pointerFlags.HasFlag(UnsafeNativeMethods.POINTER_FLAGS.POINTER_FLAG_INRANGE))
                    action = RawStylusActions.InAirMove;

                // Generate a raw input to send to the input manager to start the event chain in PointerLogic
                RawStylusInputReport rsir =
                    new(
                        InputMode.Foreground,
                        timestamp,
                        _source,
                        action,
                        () => { return _currentTabletDevice.StylusPointDescription; },
                        _currentTabletDevice.Id,
                        _currentStylusDevice.Id,
                        GenerateRawStylusData(data, _currentTabletDevice))
                    {
                        StylusDevice = _currentStylusDevice.StylusDevice
                    };

                // Send the input report to the stylus plugins if we're not doing a drag and the window
                // is currently enabled.
                if (!_pointerLogic.InDragDrop && IsWindowEnabled)
                    if (_pointerLogic.PlugInManagers.TryGetValue(_source, out var manager))
                        manager.InvokeStylusPluginCollection(rsir);

                // Update the data in the stylus device with the latest pointer data
                _currentStylusDevice.Update(this, _source, data, rsir);

                // Call the StylusDevice to process and fire any interactions that
                // might have resulted from the input.  If the originating inputs
                // have been handled, we don't want to generate any gestures.
                _currentStylusDevice.UpdateInteractions(rsir);

                InputReportEventArgs irea = new(_currentStylusDevice.StylusDevice, rsir)
                {
                    RoutedEvent = InputManager.PreviewInputReportEvent
                };

                // Now send the input report
                InputManager.UnsecureCurrent.ProcessInput(irea);

                // If this is not a primary pointer input, we don't want to 
                // allow it to go to DefWindowProc, so we should handle it.
                // This ensures that primary pointer to mouse promotions
                // will occur in multi-touch scenarios.
                // We don't use the results of the input processing here as doing
                // so could possibly cause some messages of a pointer chain as
                // being handled, and some as being unhandled.  This results in
                // undefined behavior in the WM_POINTER stack.
                // <see cref="https://msdn.microsoft.com/en-us/library/windows/desktop/hh454923(v=vs.85).aspx"/>
                handled = !_currentStylusDevice.IsPrimary;
            }
        }

        return handled;
    }


    private void GetOriginOffsetsLogical(out int originOffsetX, out int originOffsetY)
    {
        var originScreenCoord = _source.RootVisual.PointToScreen(new Point(0, 0));

        // Use the inverse of our logical tablet to screen matrix to generate tablet coords
        MatrixTransform screenToTablet = new(_currentTabletDevice.TabletToScreen);
        screenToTablet = (MatrixTransform)screenToTablet.Inverse;

        var originTabletCoord = originScreenCoord * screenToTablet.Matrix;

        originOffsetX = (int)Math.Round(originTabletCoord.X);
        originOffsetY = (int)Math.Round(originTabletCoord.Y);
    }

    private bool UpdateCurrentTabletAndStylus(IntPtr deviceId, uint cursorId)
    {
        var tablets = Tablet.TabletDevices?.As<PointerTabletDeviceCollection>();

        // We have an invalid tablet collection, we should refresh to make sure 
        // we have the latest.
        if (!tablets.IsValid)
        {
            tablets.Refresh();

            // If the refresh fails, we need to skip input here, nothing we can do.
            // We'll try to pick up the proper state on the next WM_POINTER message.
            if (!tablets.IsValid) return false;
        }

        _currentTabletDevice = tablets?.GetByDeviceId(deviceId);

        _currentStylusDevice = _currentTabletDevice?.GetStylusByCursorId(cursorId);

        // Something went wrong when querying the tablet or stylus, attempt a refresh
        if (_currentTabletDevice == null || _currentStylusDevice == null)
        {
            tablets.Refresh();

            _currentTabletDevice = tablets?.GetByDeviceId(deviceId);

            _currentStylusDevice = _currentTabletDevice?.GetStylusByCursorId(cursorId);

            // Still can't get the proper devices, just wait for the next message
            if (_currentTabletDevice == null || _currentStylusDevice == null) return false;
        }

        return true;
    }
}