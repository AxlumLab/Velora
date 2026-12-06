// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using MS.Win32;
using UnsafeNativeMethods = MS.Win32.Pointer.UnsafeNativeMethods;

namespace System.Windows.Input.StylusPointer;

internal class PointerTabletDevice : TabletDeviceBase
{
    private readonly Dictionary<uint, PointerStylusDevice> _stylusDeviceMap = new();

    private StylusDeviceCollection _stylusDevices;


    internal PointerTabletDevice(PointerTabletDeviceInfo deviceInfo)
        : base(deviceInfo)
    {
        DeviceInfo = deviceInfo;
        _tabletInfo = deviceInfo;

        UpdateSizeDeltas();

        BuildStylusDevices();
    }


    internal PointerTabletDeviceInfo DeviceInfo { get; }

    internal IntPtr Device => DeviceInfo.Device;

    internal int DoubleTapDelta =>
        _tabletInfo.DeviceType == TabletDeviceType.Touch
            ? StylusLogic.CurrentStylusLogic.TouchDoubleTapDelta
            : StylusLogic.CurrentStylusLogic.StylusDoubleTapDelta;

    internal int DoubleTapDeltaTime =>
        _tabletInfo.DeviceType == TabletDeviceType.Touch
            ? StylusLogic.CurrentStylusLogic.TouchDoubleTapDeltaTime
            : StylusLogic.CurrentStylusLogic.StylusDoubleTapDeltaTime;


    internal override Size DoubleTapSize => _doubleTapSize;

    internal override StylusDeviceCollection StylusDevices => _stylusDevices;

    internal override IInputElement Target => Stylus.CurrentStylusDevice?.Target;

    internal override PresentationSource ActiveSource => Stylus.CurrentStylusDevice?.ActiveSource;

    private void BuildStylusDevices()
    {
        uint cursorCount = 0;

        List<PointerStylusDevice> pointerStylusDevices = new();

        if (UnsafeNativeMethods.GetPointerDeviceCursors(DeviceInfo.Device, ref cursorCount, null))
        {
            var cursors = new UnsafeNativeMethods.POINTER_DEVICE_CURSOR_INFO[cursorCount];

            if (UnsafeNativeMethods.GetPointerDeviceCursors(DeviceInfo.Device, ref cursorCount, cursors))
                foreach (var cursor in cursors)
                {
                    PointerStylusDevice stylus = new(this, cursor);

                    _stylusDeviceMap.Add(stylus.CursorId, stylus);
                    pointerStylusDevices.Add(stylus);
                }
        }

        _stylusDevices = new StylusDeviceCollection(pointerStylusDevices.ToArray());
    }

    internal void UpdateSizeDeltas()
    {
        // Query default settings for mouse drag and double tap (with minimum of 1x1 size).
        Size mouseDoubleTapDefault = new(Math.Max(1, SafeSystemMetrics.DoubleClickDeltaX / 2),
            Math.Max(1, SafeSystemMetrics.DoubleClickDeltaY / 2));

        var xProperty = StylusPointDescription.GetPropertyInfo(StylusPointProperties.X);
        var yProperty = StylusPointDescription.GetPropertyInfo(StylusPointProperties.Y);

        var dwXValue = GetPropertyValue(xProperty);
        var dwYValue = GetPropertyValue(yProperty);

        if (dwXValue != 0 && dwYValue != 0)
        {
            _doubleTapSize = new Size((int)Math.Round(ScreenSize.Width * DoubleTapDelta / dwXValue),
                (int)Math.Round(ScreenSize.Height * DoubleTapDelta / dwYValue));

            // Make sure we return whole numbers (pixels are whole numbers) and take the maximum
            // value between mouse and stylus settings to be safe.
            _doubleTapSize.Width = Math.Max(mouseDoubleTapDefault.Width, _doubleTapSize.Width);
            _doubleTapSize.Height = Math.Max(mouseDoubleTapDefault.Height, _doubleTapSize.Height);
        }
        else
        {
            // If no info to do the calculation then use the mouse settings for the default.
            _doubleTapSize = mouseDoubleTapDefault;
        }

        _forceUpdateSizeDeltas = false;
    }


    internal PointerStylusDevice GetStylusByCursorId(uint cursorId)
    {
        _stylusDeviceMap.TryGetValue(cursorId, out var stylus);
        return stylus;
    }
}