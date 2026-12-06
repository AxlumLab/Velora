// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows.Input.StylusWisp;
using System.Windows.Input.Tracing;
using MS.Win32;

namespace System.Windows.Input;

internal class WispTabletDevice : TabletDeviceBase
{
    protected Size _cancelSize = Size.Empty;

    private StylusDeviceCollection _stylusDeviceCollection;

    internal WispTabletDevice(TabletDeviceInfo tabletInfo, PenThread penThread)
        : base(tabletInfo)
    {
        PenThread = penThread;


        // Constructing a WispTabletDevice means we will actually use this tablet for input purposes.
        // Lock the tablet and underlying WISP tablet at this point.
        // This is balanced in DisposeOrDeferDisposal.
        PenThread.WorkerAcquireTabletLocks(tabletInfo.PimcTablet, tabletInfo.WispTabletKey);

        var count = tabletInfo.StylusDevicesInfo.Length;

        var styluses = new WispStylusDevice[count];
        for (var i = 0; i < count; i++)
        {
            var cursorInfo = tabletInfo.StylusDevicesInfo[i];
            styluses[i] = new WispStylusDevice(
                this,
                cursorInfo.CursorName,
                cursorInfo.CursorId,
                cursorInfo.CursorInverted,
                cursorInfo.ButtonCollection);
        }

        _stylusDeviceCollection = new StylusDeviceCollection(styluses);

        // We only create a TabletDevice when one is connected (physically or virtually).
        // So we can log the connection in the constructor.
        StylusTraceLogger.LogDeviceConnect(
            new StylusTraceLogger.StylusDeviceInfo(
                Id,
                Name,
                ProductId,
                TabletHardwareCapabilities,
                TabletSize,
                ScreenSize,
                _tabletInfo.DeviceType,
                StylusDevices.Count));
    }

    internal override IInputElement Target
    {
        get
        {
            VerifyAccess();
            var stylusDevice = Stylus.CurrentStylusDevice;
            if (stylusDevice == null)
                return null;
            return stylusDevice.Target;
        }
    }

    internal override PresentationSource ActiveSource
    {
        get
        {
            VerifyAccess();
            var stylusDevice = Stylus.CurrentStylusDevice;
            if (stylusDevice == null)
                return null;
            return stylusDevice.ActiveSource; // This also does a security demand.
        }
    }

    internal override StylusDeviceCollection StylusDevices
    {
        get
        {
            VerifyAccess();

            Debug.Assert(_stylusDeviceCollection != null);
            return _stylusDeviceCollection;
        }
    }


    internal PenThread PenThread { get; private set; }

    // NOTE: UpdateSizeDeltas MUST be called before the returned Size is valid.
    //  Since we currently only call this while processing Down stylus events
    //  after StylusDevice.UpdateState has been called it will always be initialized appropriately.
    internal override Size DoubleTapSize => _doubleTapSize; // used for double tap detection - updating click count.

    // NOTE: UpdateSizeDeltas MUST be called before the returned Size is valid.
    //  Since we currently only call this while processing Move stylus events
    //  after StylusDevice.UpdateState has been called it will always be initialized appropriately.
    internal Size CancelSize => _cancelSize; // Used for drag detection when double tapping.

    internal bool IsDisposalPending { get; private set; }

    internal bool CanDispose => QueuedEventCount == 0;

    internal int QueuedEventCount { get; set; }

    internal uint WispTabletKey => _tabletInfo.WispTabletKey;

    protected override void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
                // If this is an explicit dispose, need to check for deferral
                DisposeOrDeferDisposal();
            else
                _disposed = true;
        }
    }

    internal WispStylusDevice UpdateStylusDevices(int stylusId)
    {
        // REENTRANCY NOTE: Use PenThread to talk to wisptis.exe to make sure we are not reentrant!
        //                  PenImc will cache all the stylus device info so we don't have 
        //                  any Out of Proc calls to wisptis.exe to get this info.

        var stylusDevicesInfo = PenThread.WorkerRefreshCursorInfo(_tabletInfo.PimcTablet);

        var cCursors = stylusDevicesInfo.Length;

        if (cCursors > StylusDevices.Count)
            for (var iCursor = 0; iCursor < cCursors; iCursor++)
            {
                var stylusDeviceInfo = stylusDevicesInfo[iCursor];

                // See if we found it.  If so go and create the new StylusDevice and add it.
                if (stylusDeviceInfo.CursorId == stylusId)
                {
                    WispStylusDevice newStylusDevice = new(
                        this,
                        stylusDeviceInfo.CursorName,
                        stylusDeviceInfo.CursorId,
                        stylusDeviceInfo.CursorInverted,
                        stylusDeviceInfo.ButtonCollection);
                    StylusDevices.AddStylusDevice(iCursor, newStylusDevice);

                    return newStylusDevice;
                }
            }

        return null; // Nothing to add
    }

    public override string ToString()
    {
        return string.Format(CultureInfo.CurrentCulture, "{0}({1})", base.ToString(), Name);
    }

    internal PenContext CreateContext(IntPtr hwnd, PenContexts contexts)
    {
        PenContext penContext;
        var supportInRange = (TabletHardwareCapabilities & TabletHardwareCapabilities.HardProximity) != 0;
        var isIntegrated = (TabletHardwareCapabilities & TabletHardwareCapabilities.Integrated) != 0;

        // Use a PenThread to create a tablet context so we don't cause reentrancy.
        var result = PenThread.WorkerCreateContext(hwnd, _tabletInfo.PimcTablet);

        penContext = new PenContext(result.PimcContext,
            hwnd, contexts,
            supportInRange, isIntegrated, result.ContextId,
            result.CommHandle,
            Id, result.WispContextKey);
        return penContext;
    }

    internal void UpdateScreenMeasurements()
    {
        Debug.Assert(CheckAccess());

        // Update and reset these sizes to be recalculated the next time they are needed.
        _cancelSize = Size.Empty;
        _doubleTapSize = Size.Empty;

        // Update the size info we use to map tablet coordinates to screen coordinates.
        _tabletInfo.SizeInfo = PenThread.WorkerGetUpdatedSizes(_tabletInfo.PimcTablet);
    }

    // Forces the UpdateSizeDeltas to re-calc the sizes the next time it is called.
    // NOTE: We don't invalidate the sizes and just leave them till the next time we
    //  UpdateSizeDeltas gets called.
    internal void InvalidateSizeDeltas()
    {
        _forceUpdateSizeDeltas = true;
    }

    internal bool AreSizeDeltasValid()
    {
        return !(_doubleTapSize.IsEmpty || _cancelSize.IsEmpty);
    }

    internal void UpdateSizeDeltas(StylusPointDescription description, WispLogic stylusLogic)
    {
        // Query default settings for mouse drag and double tap (with minimum of 1x1 size).
        Size mouseDragDefault = new(Math.Max(1, SafeSystemMetrics.DragDeltaX / 2),
            Math.Max(1, SafeSystemMetrics.DragDeltaY / 2));
        Size mouseDoubleTapDefault = new(Math.Max(1, SafeSystemMetrics.DoubleClickDeltaX / 2),
            Math.Max(1, SafeSystemMetrics.DoubleClickDeltaY / 2));

        var xProperty = description.GetPropertyInfo(StylusPointProperties.X);
        var yProperty = description.GetPropertyInfo(StylusPointProperties.Y);

        var dwXValue = GetPropertyValue(xProperty);
        var dwYValue = GetPropertyValue(yProperty);

        if (dwXValue != 0 && dwYValue != 0)
        {
            _cancelSize = new Size((int)Math.Round(ScreenSize.Width * stylusLogic.CancelDelta / dwXValue),
                (int)Math.Round(ScreenSize.Height * stylusLogic.CancelDelta / dwYValue));

            // Make sure we return whole numbers (pixels are whole numbers) and take the maximum
            // value between mouse and stylus settings to be safe.
            _cancelSize.Width = Math.Max(mouseDragDefault.Width, _cancelSize.Width);
            _cancelSize.Height = Math.Max(mouseDragDefault.Height, _cancelSize.Height);

            _doubleTapSize = new Size((int)Math.Round(ScreenSize.Width * stylusLogic.DoubleTapDelta / dwXValue),
                (int)Math.Round(ScreenSize.Height * stylusLogic.DoubleTapDelta / dwYValue));

            // Make sure we return whole numbers (pixels are whole numbers) and take the maximum
            // value between mouse and stylus settings to be safe.
            _doubleTapSize.Width = Math.Max(mouseDoubleTapDefault.Width, _doubleTapSize.Width);
            _doubleTapSize.Height = Math.Max(mouseDoubleTapDefault.Height, _doubleTapSize.Height);
        }
        else
        {
            // If no info to do the calculation then use the mouse settings for the default.
            _doubleTapSize = mouseDoubleTapDefault;
            _cancelSize = mouseDragDefault;
        }

        _forceUpdateSizeDeltas = false;
    }

    internal void DisposeOrDeferDisposal()
    {
        // Only dispose when no input events are left in the queue
        if (CanDispose)
        {
            // Make sure this device is not the current one.
            if (Tablet.CurrentTabletDevice == TabletDevice)
                StylusLogic.GetCurrentStylusLogicAs<WispLogic>().SelectStylusDevice(null, null, true);

            // A disconnect will be logged in the dispose as WPF will have gotten rid of the tablet.
            StylusTraceLogger.LogDeviceDisconnect(_tabletInfo.Id);


            // Force tablets to clean up as soon as they are disposed.  This helps to reduce
            // COM references that might be waiting for RCWs to finalize.
            var tablet = _tabletInfo.PimcTablet;
            _tabletInfo.PimcTablet = null;

            if (tablet != null)
            {
                // Balance calls in PenThreadWorker.GetTabletInfoHelper and CPimcTablet::Init.
                PenThread.WorkerReleaseTabletLocks(tablet, _tabletInfo.WispTabletKey);

#if !WPF_XPLAT
                Marshal.ReleaseComObject(tablet);
#endif
            }

            var styluses = _stylusDeviceCollection;
            _stylusDeviceCollection = null;

            styluses?.Dispose();

            PenThread = null;
            IsDisposalPending = false;


            // Ensure that we are marked disposed and no longer attempt to finalize.
            _disposed = true;
            GC.SuppressFinalize(this);
        }
        else
        {
            IsDisposalPending = true;
        }
    }
}