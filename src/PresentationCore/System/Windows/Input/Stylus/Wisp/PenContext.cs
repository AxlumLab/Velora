// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Win32.Penimc;

namespace System.Windows.Input;

internal sealed class PenContext
{
    private readonly IntPtr _hwnd;

    private StylusPointPropertyInfo _infoX;
    private StylusPointPropertyInfo _infoY;
    private bool _isIntegrated;

    private PenThread _penThreadPenContext;


    internal IPimcContext3 _pimcContext;
    private int _statusPropertyIndex = -1;
    private List<int> _stylusDevicesInRange;

    private StylusPointDescription _stylusPointDescription;

    internal PenContext(IPimcContext3 pimcContext, IntPtr hwnd,
        PenContexts contexts, bool supportInRange, bool isIntegrated,
        int id, IntPtr commHandle, int tabletDeviceId, uint wispContextKey)
    {
        Contexts = contexts;
        _pimcContext = pimcContext;
        Id = id;
        TabletDeviceId = tabletDeviceId;
        CommHandle = commHandle;
        _hwnd = hwnd;
        SupportInRange = supportInRange;
        _isIntegrated = isIntegrated;
        WispContextKey = wispContextKey;
        UpdateScreenMeasurementsPending = false;
    }


    internal PenContexts Contexts { get; private set; }


    internal IntPtr CommHandle { get; }


    internal int Id { get; }


    internal int TabletDeviceId { get; }


    internal StylusPointDescription StylusPointDescription
    {
        get
        {
            if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

            return _stylusPointDescription;
        }
    }


    internal bool SupportInRange { get; }

    internal bool UpdateScreenMeasurementsPending { get; set; }

    // This keeps track of the last time we saw an InRange/OutOfRange event on the pen thread.
    internal int LastInRangeTime { get; private set; }

    // This returns the count of queued special InRange reports that we use to know if we are
    // potentially going inrange.
    internal int QueuedInRangeCount { get; private set; }

    internal uint WispContextKey { get; private set; }


    ~PenContext()
    {
        TryRemove(false); // Make sure we remove the context from the active list.

        _pimcContext = null;
        Contexts = null;

        GC.KeepAlive(this);
    }


    private void InitStylusPointDescription()
    {
        var pressureIndex = -1;

        // Make sure we are never called on the application thread when we need to talk
        // to penimc or else we can cause reentrancy!
        Debug.Assert(!Contexts._inputSource.CheckAccess());

        // We should always have a valid IPimcContext3 interface pointer.
        Debug.Assert(_pimcContext != null);

        _pimcContext.GetPacketDescriptionInfo(out var cProps,
            out var cButtons); // Calls Unmanaged code - SecurityCritical with SUC.

        List<StylusPointPropertyInfo> propertyInfos = new(cProps + cButtons + 3);
        for (var i = 0; i < cProps; i++)
        {
            _pimcContext.GetPacketPropertyInfo(i, out var guid, out var min, out var max, out var units,
                out var res); // Calls Unmanaged code - SecurityCritical with SUC.

            if (pressureIndex == -1 && guid == StylusPointPropertyIds.NormalPressure) pressureIndex = i;

            if (_statusPropertyIndex == -1 && guid == StylusPointPropertyIds.PacketStatus) _statusPropertyIndex = i;

            StylusPointPropertyInfo propertyInfo = new(new StylusPointProperty(guid, false), min, max,
                (StylusPointPropertyUnit)units, res);

            propertyInfos.Add(propertyInfo);
        }

        Debug.Assert(_statusPropertyIndex != -1); // We should always see this.

        // Make sure we actually created propertyInfos OK
        if (propertyInfos != null)
        {
            for (var i = 0; i < cButtons; i++)
            {
                _pimcContext.GetPacketButtonInfo(i,
                    out var buttonGuid); // Calls Unmanaged code - SecurityCritical with SUC.

                StylusPointProperty buttonProperty = new(buttonGuid, true);
                StylusPointPropertyInfo buttonInfo = new(buttonProperty);
                propertyInfos.Add(buttonInfo);
            }

            //validate we can never get X, Y at index != 0, 1
            Debug.Assert(propertyInfos[StylusPointDescription.RequiredXIndex /*0*/].Id == StylusPointPropertyIds.X,
                "X isn't where we expect it! Fix PenImc to ask for X at index 0");
            Debug.Assert(propertyInfos[StylusPointDescription.RequiredYIndex /*0*/].Id == StylusPointPropertyIds.Y,
                "Y isn't where we expect it! Fix PenImc to ask for Y at index 1");
            Debug.Assert(pressureIndex is -1 or StylusPointDescription.RequiredPressureIndex /*2*/,
                "Fix PenImc to ask for NormalPressure at index 2!");
            if (pressureIndex == -1)
                //pressure wasn't found.  Add it
                propertyInfos.Insert(StylusPointDescription.RequiredPressureIndex /*2*/,
                    StylusPointPropertyInfoDefaults.NormalPressure);
            _infoX = propertyInfos[0];
            _infoY = propertyInfos[1];

            _stylusPointDescription = new StylusPointDescription(propertyInfos, pressureIndex);
        }
    }


    internal void Enable()
    {
        if (_pimcContext is not null) _penThreadPenContext = PenThreadPool.GetPenThreadForPenContext(this);
    }

    internal void Disable(bool shutdownWorkerThread)
    {
        if (TryRemove(shutdownWorkerThread))
            // A successful removal should suppress finalization as this is call is
            // explicity and the finalizer only calls DisableImpl directly.
            GC.SuppressFinalize(this);
    }

    private bool TryRemove(bool shutdownWorkerThread)
    {
        // There was a prior assumption here that this would always be called under Dispatcher.DisableProcessing.
        // This assumption has not been valid for some time, leading to re-entrancy.
        if (_penThreadPenContext != null)
            if (_penThreadPenContext.RemovePenContext(this))
            {
                // Check if we need to shut down our pen thread.
                if (shutdownWorkerThread)
                    // A re-entrant call might find us with a null penThreadContext so we 
                    // need to guard the call to Dispose against a null even though we already 
                    // have a check above.
                    _penThreadPenContext?.Dispose();

                _penThreadPenContext =
                    null; // Can't free this ref until we can remove this context or else we won't see the stylus OutOfRange.

                return true;
            }

        return false;
    }

    internal bool IsInRange(int stylusPointerId)
    {
        // zero is a special case where we want to know if any stylus devices are in range.
        if (stylusPointerId == 0)
            return _stylusDevicesInRange != null && _stylusDevicesInRange.Count > 0;
        return _stylusDevicesInRange != null && _stylusDevicesInRange.Contains(stylusPointerId);
    }


    internal void FirePenDown(int stylusPointerId, int[] data, int timestamp)
    {
        timestamp = EnsureTimestampUnique(timestamp);
        LastInRangeTime = timestamp;

        // make sure this gets initialized on the penthread!!
        if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

        Contexts.OnPenDown(this, TabletDeviceId, stylusPointerId, data, timestamp);
    }


    internal void FirePenUp(int stylusPointerId, int[] data, int timestamp)
    {
        timestamp = EnsureTimestampUnique(timestamp);
        LastInRangeTime = timestamp;

        // make sure this gets initialized on the penthread!!
        if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

        Contexts.OnPenUp(this, TabletDeviceId, stylusPointerId, data, timestamp);
    }


    internal void FirePackets(int stylusPointerId, int[] data, int timestamp)
    {
        timestamp = EnsureTimestampUnique(timestamp);
        LastInRangeTime = timestamp;

        // make sure this gets initialized on the penthread!!
        if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

        var fDownPackets = false;
        if (_statusPropertyIndex != -1)
        {
            var status = data[_statusPropertyIndex]; // (we take status of the first packet for status of all of them)
            fDownPackets = (status & 1 /*IP_CURSOR_DOWN*/) != 0;
        }

        if (fDownPackets)
            Contexts.OnPackets(this, TabletDeviceId, stylusPointerId, data, timestamp);
        else
            Contexts.OnInAirPackets(this, TabletDeviceId, stylusPointerId, data, timestamp);
    }


    internal void FirePenInRange(int stylusPointerId, int[] data, int timestamp)
    {
        // make sure this gets initialized on the penthread!!
        if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

        // Special case where we want to forward this to the application early (this is the real
        // stylus InRange event we don't currently use).
        if (data == null)
        {
            LastInRangeTime = timestamp; // Always reset timestamp on InRange!!  Don't call EnsureTimestampUnique.

            QueuedInRangeCount++;
            Contexts.OnPenInRange(this, TabletDeviceId, stylusPointerId, data, timestamp);
            return;
        }

        // This should not be called if this stylus ID is 0
        Debug.Assert(stylusPointerId != 0);

        if (!IsInRange(stylusPointerId))
        {
            LastInRangeTime = timestamp; // Always reset timestamp on InRange!!  Don't call EnsureTimestampUnique.

            _stylusDevicesInRange ??= new List<int>(); // create it as needed.
            _stylusDevicesInRange.Add(stylusPointerId);
            Contexts.OnPenInRange(this, TabletDeviceId, stylusPointerId, data, timestamp);
        }
    }


    internal void FirePenOutOfRange(int stylusPointerId, int timestamp)
    {
        // We only do work here if we truly had a stylus in range.
        if (stylusPointerId != 0)
        {
            if (IsInRange(stylusPointerId))
            {
                timestamp = EnsureTimestampUnique(timestamp);
                LastInRangeTime = timestamp;

                // make sure this gets initialized on the penthread!!
                if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

                _stylusDevicesInRange.Remove(stylusPointerId);
                Contexts.OnPenOutOfRange(this, TabletDeviceId, stylusPointerId, timestamp);
                if (_stylusDevicesInRange.Count == 0) _stylusDevicesInRange = null; // not needed anymore.
            }
        }
        else if (_stylusDevicesInRange != null)
        {
            timestamp = EnsureTimestampUnique(timestamp);
            LastInRangeTime = timestamp;

            // make sure this gets initialized on the penthread!!
            if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

            // Send event for each StylusDevice being out of range, then clear out the map.
            for (var i = 0; i < _stylusDevicesInRange.Count; i++)
                Contexts.OnPenOutOfRange(this, TabletDeviceId, _stylusDevicesInRange[i], timestamp);
            _stylusDevicesInRange = null; // nothing in range now.
        }
    }


    internal void FireSystemGesture(int stylusPointerId, int timestamp)
    {
        timestamp = EnsureTimestampUnique(timestamp);
        LastInRangeTime = timestamp;

        // make sure this gets initialized on the penthread!!
        if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

        // (these are not used)

        UnsafeNativeMethods.GetLastSystemEventData(
            CommHandle,
            out var id, out var modifier, out var character,
            out var x, out var y, out var stylusMode, out var buttonState);

        Contexts.OnSystemEvent(
            this, TabletDeviceId, stylusPointerId, timestamp,
            (SystemGesture)id, x, y, buttonState);
    }

    //
    // Iterates through data for every packet, checks packet status and invalidates
    // screen measurements accordingly
    //
    internal void CheckForRectMappingChanged(int[] data, int numPackets)
    {
        const int ipRectMappingChangedFlag = 0x10;
        if (UpdateScreenMeasurementsPending) return;

        Debug.Assert(numPackets != 0);
        Debug.Assert(data != null);

        if (_stylusPointDescription == null) InitStylusPointDescription(); // init _stylusPointDescription.

        if (_statusPropertyIndex == -1) return;

        // Check each packet to see if the rects have changed.
        var itemsPerPacket = data.Length / numPackets;
        for (var i = 0; i < numPackets; i++)
        {
            var status = data[i * itemsPerPacket + _statusPropertyIndex];
            if ((status & ipRectMappingChangedFlag) != 0) // Is IP_RECT_MAPPING_CHANGED (0x00000010) set?
            {
                UpdateScreenMeasurementsPending = true;
                break;
            }
        }
    }

    //
    // Make sure timestamp is unique for each event.  Note that on each InRange event the
    // timestamp _lastInRangeTime is reset to the real event time so we don't have to worry
    // about really stale timestamps due to lack of use of a stylus device.
    //
    private int EnsureTimestampUnique(int timestamp)
    {
        var delta = unchecked(LastInRangeTime - timestamp);

        // Is last time more current?  If so we need to increment and return this.
        // NOTE: This deals with wrapping from MaxInt to MinInt.
        //  Here's some info on how this works...
        //      int.MaxValue - int.MinValue = -1 (subtracting any negative # from MaxValue keeps this negative)
        //      int.MinValue - int.MaxValue = 1 (subtracting any positive # from MinValue keeps this positive)
        //  So as _lastInRangeTime approaches MaxInt if subtracting timestamp is positive then timestamp
        //   is older and we want to use _lastInRangeTime + 1 to keep the time unique.
        //  and if _lastInRangeTime is near MinInt then if subtracting timestamp is positive the
        //   same condition is true in that timestamp is older.
        if (delta >= 0) timestamp = unchecked(LastInRangeTime + 1);

        return timestamp;
    }

    // The application uses this to decrement the queued InRange count when it arrives on the app thread.
    internal void DecrementQueuedInRangeCount()
    {
        QueuedInRangeCount--;
    }
}