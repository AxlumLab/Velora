// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//#define TRACEPTW

using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Threading;
using MS.Win32.Penimc;

namespace System.Windows.Input;

internal sealed class PenThreadWorker
{
    private const int PenEventNone = 0;
    private const int PenEventTimeout = 1;
    private const int PenEventPenInRange = 707;
    private const int PenEventPenOutOfRange = 708;
    private const int PenEventPenDown = 709;
    private const int PenEventPenUp = 710;
    private const int PenEventPackets = 711;
    private const int PenEventSystem = 714;

    private const int
        MaxContextPerThread = 31; // (64 - 1) / 2 = 31.  Max handle limit for MsgWaitForMultipleMessageEx()

    private const int EventsFrequency = 8;

    private readonly IntPtr _pimcResetHandle;
    private readonly List<WorkerOperation> _workerOperation = new();
    private readonly object _workerOperationLock = new();
    private volatile bool __disposed;
    private int[] _cachedMoveData;

    // For caching move events.

    private PenContext _cachedMovePenContext;
    private int _cachedMoveStartTimestamp;

    private int _cachedMoveStylusPointerId;

    private IntPtr[] _handles = [];

    private WeakReference[] _penContexts = [];

    private IPimcContext3[] _pimcContexts = [];

    private uint[] _wispContextKeys = [];


    internal PenThreadWorker()
    {
        // Consider: We could use a AutoResetEvent handle instead and avoid the penimc.dll call.
        UnsafeNativeMethods.CreateResetEvent(out var resetHandle);
        _pimcResetHandle = resetHandle;

        WorkerOperationThreadStart started = new();
        lock (_workerOperationLock)
        {
            _workerOperation.Add(started);
        }

        Thread thread = new(ThreadProc)
        {
            IsBackground = true // don't hold process open due to this thread.
        };
        thread.Start();

        // Wait for this work to be completed (ie thread is started up).
        started.DoneEvent.WaitOne();
        started.DoneEvent.Close();
    }

    internal void Dispose()
    {
        if (!__disposed)
        {
            __disposed = true;

            // Kick thread to wake up and see we are disposed.
            UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);
            // Let it destroy the reset event.
        }

        GC.KeepAlive(this);
    }


    internal bool WorkerAddPenContext(PenContext penContext)
    {
        if (__disposed) throw new ObjectDisposedException(null, SR.Penservice_Disposed);

        Debug.Assert(penContext != null);

        WorkerOperationAddContext addContextOperation = new(penContext, this);

        lock (_workerOperationLock)
        {
            _workerOperation.Add(addContextOperation);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        addContextOperation.DoneEvent.WaitOne();
        addContextOperation.DoneEvent.Close();

        return addContextOperation.Result;
    }


    internal bool WorkerRemovePenContext(PenContext penContext)
    {
        if (__disposed) return true;

        Debug.Assert(penContext != null);

        WorkerOperationRemoveContext removeContextOperation = new(penContext, this);

        lock (_workerOperationLock)
        {
            _workerOperation.Add(removeContextOperation);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        removeContextOperation.DoneEvent.WaitOne();
        removeContextOperation.DoneEvent.Close();

        return removeContextOperation.Result;
    }


    internal TabletDeviceInfo[] WorkerGetTabletsInfo()
    {
        // Set data up for this call
        WorkerOperationGetTabletsInfo getTablets = new();

        lock (_workerOperationLock)
        {
            _workerOperation.Add(getTablets);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        getTablets.DoneEvent.WaitOne();
        getTablets.DoneEvent.Close();

        return getTablets.TabletDevicesInfo;
    }


    internal PenContextInfo WorkerCreateContext(IntPtr hwnd, IPimcTablet3 pimcTablet)
    {
        WorkerOperationCreateContext createContextOperation = new(
            hwnd,
            pimcTablet);
        lock (_workerOperationLock)
        {
            _workerOperation.Add(createContextOperation);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        createContextOperation.DoneEvent.WaitOne();
        createContextOperation.DoneEvent.Close();

        return createContextOperation.Result;
    }

    internal bool WorkerAcquireTabletLocks(IPimcTablet3 tablet, uint wispTabletKey)
    {
        WorkerOperationAcquireTabletLocks acquireOperation =
            new(tablet, wispTabletKey);

        lock (_workerOperationLock)
        {
            _workerOperation.Add(acquireOperation);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        acquireOperation.DoneEvent.WaitOne();
        acquireOperation.DoneEvent.Close();

        return acquireOperation.Result;
    }

    internal bool WorkerReleaseTabletLocks(IPimcTablet3 tablet, uint wispTabletKey)
    {
        WorkerOperationReleaseTabletLocks releaseOperation =
            new(tablet, wispTabletKey);

        lock (_workerOperationLock)
        {
            _workerOperation.Add(releaseOperation);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        releaseOperation.DoneEvent.WaitOne();
        releaseOperation.DoneEvent.Close();

        return releaseOperation.Result;
    }

    internal StylusDeviceInfo[] WorkerRefreshCursorInfo(IPimcTablet3 pimcTablet)
    {
        WorkerOperationRefreshCursorInfo refreshCursorInfo = new(
            pimcTablet);
        lock (_workerOperationLock)
        {
            _workerOperation.Add(refreshCursorInfo);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        refreshCursorInfo.DoneEvent.WaitOne();
        refreshCursorInfo.DoneEvent.Close();

        return refreshCursorInfo.StylusDevicesInfo;
    }

    internal TabletDeviceInfo WorkerGetTabletInfo(uint index)
    {
        // Set up data for call
        WorkerOperationGetTabletInfo getTabletInfo = new(
            index);
        lock (_workerOperationLock)
        {
            _workerOperation.Add(getTabletInfo);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        getTabletInfo.DoneEvent.WaitOne();
        getTabletInfo.DoneEvent.Close();

        return getTabletInfo.TabletDeviceInfo;
    }

    internal TabletDeviceSizeInfo WorkerGetUpdatedSizes(IPimcTablet3 pimcTablet)
    {
        // Set data up for call
        WorkerOperationWorkerGetUpdatedSizes getUpdatedSizes = new(pimcTablet);
        lock (_workerOperationLock)
        {
            _workerOperation.Add(getUpdatedSizes);
        }

        // Kick thread to do this work.
        UnsafeNativeMethods.RaiseResetEvent(_pimcResetHandle);

        // Wait for this work to be completed.
        getUpdatedSizes.DoneEvent.WaitOne();
        getUpdatedSizes.DoneEvent.Close();

        return getUpdatedSizes.TabletDeviceSizeInfo;
    }

    private void FlushCache(bool goingOutOfRange)
    {
        // Force any cached move/inairmove data to be flushed if we have any.
        if (_cachedMoveData != null)
        {
            // If we are going out of range and this stylus id is not currently in range
            // then eat these cached events (keeps from going in and out of range quickly)
            if (!goingOutOfRange || _cachedMovePenContext.IsInRange(_cachedMoveStylusPointerId))
            {
                _cachedMovePenContext.FirePenInRange(_cachedMoveStylusPointerId, _cachedMoveData,
                    _cachedMoveStartTimestamp);
                _cachedMovePenContext.FirePackets(_cachedMoveStylusPointerId, _cachedMoveData,
                    _cachedMoveStartTimestamp);
            }

            _cachedMoveData = null;
            _cachedMovePenContext = null;
            _cachedMoveStylusPointerId = 0;
        }
    }


    private bool DoCacheEvent(int evt, PenContext penContext, int stylusPointerId, int[] data, int timestamp)
    {
        // NOTE: Big assumption is that we always get other events between packets (ie don't get move
        // down position followed by move in up position).  We don't account for that here but it should
        // never happen.
        if (evt == PenEventPackets)
        {
            // If no cache then just cache it.
            if (_cachedMoveData == null)
            {
                _cachedMovePenContext = penContext;
                _cachedMoveStylusPointerId = stylusPointerId;
                _cachedMoveStartTimestamp = timestamp;
                _cachedMoveData = data;
                return true;
            }

            if (_cachedMovePenContext == penContext && stylusPointerId == _cachedMoveStylusPointerId)
            {
                var sinceBeginning = timestamp - _cachedMoveStartTimestamp;
                if (timestamp < _cachedMoveStartTimestamp)
                    sinceBeginning = int.MaxValue - _cachedMoveStartTimestamp + timestamp;

                if (EventsFrequency > sinceBeginning)
                {
                    // Add to cache data
                    var data0 = _cachedMoveData;
                    _cachedMoveData = new int[data0.Length + data.Length];
                    data0.CopyTo(_cachedMoveData, 0);
                    data.CopyTo(_cachedMoveData, data0.Length);
                    return true;
                }
            }
        }

        return false;
    }


    internal void FireEvent(PenContext penContext, int evt, int stylusPointerId, int cPackets, int cbPacket,
        IntPtr pPackets)
    {
        // disposed?
        if (__disposed) return; // Don't process this event if we're in the process of shutting down.

        // marshal the data to our cache
        if (cbPacket % 4 != 0) throw new InvalidOperationException(SR.PenService_InvalidPacketData);

        var cItems = cPackets * (cbPacket / 4);
        int[] data = null;
        if (0 < cItems)
        {
            data = new int[cItems]; // GetDataArray(cItems); // see comment on GetDataArray
            Marshal.Copy(pPackets, data, 0, cItems);
            penContext.CheckForRectMappingChanged(data, cPackets);
        }
        else
        {
            data = null;
        }

        var timestamp = Environment.TickCount;

        // Deal with caching packet data.
        if (DoCacheEvent(evt, penContext, stylusPointerId, data, timestamp)) return;

        FlushCache(false); // make sure we flush cache if not caching.

        //
        // fire it
        //
        switch (evt)
        {
            case PenEventPenDown:
                penContext.FirePenInRange(stylusPointerId, data, timestamp);
                penContext.FirePenDown(stylusPointerId, data, timestamp);
                break;

            case PenEventPenUp:
                penContext.FirePenInRange(stylusPointerId, data, timestamp);
                penContext.FirePenUp(stylusPointerId, data, timestamp);
                break;

            case PenEventPackets:
                penContext.FirePenInRange(stylusPointerId, data, timestamp);
                penContext.FirePackets(stylusPointerId, data, timestamp);
                break;

            case PenEventPenInRange:
                // We fire this special event just to give the app thread an early peak at
                // the inrange to filter out mouse moves before we get our first stylus event.
                penContext.FirePenInRange(stylusPointerId, null, timestamp);
                break;

            case PenEventPenOutOfRange:
                penContext.FirePenOutOfRange(stylusPointerId, timestamp);
                break;

            case PenEventSystem:
                penContext.FireSystemGesture(stylusPointerId, timestamp);
                break;
        }
    }

    private static TabletDeviceInfo GetTabletInfoHelper(IPimcTablet3 pimcTablet)
    {
        TabletDeviceInfo tabletInfo = new()
        {
            PimcTablet = pimcTablet
        };
        pimcTablet.GetKey(out tabletInfo.Id);
        pimcTablet.GetName(out tabletInfo.Name);
        pimcTablet.GetPlugAndPlayId(out tabletInfo.PlugAndPlayId);
        pimcTablet.GetTabletAndDisplaySize(out var iTabletWidth, out var iTabletHeight, out var iDisplayWidth,
            out var iDisplayHeight);
        tabletInfo.SizeInfo = new TabletDeviceSizeInfo(new Size(iTabletWidth, iTabletHeight),
            new Size(iDisplayWidth, iDisplayHeight));
        pimcTablet.GetHardwareCaps(out var caps);
        tabletInfo.HardwareCapabilities = (TabletHardwareCapabilities)caps;
        pimcTablet.GetDeviceType(out var deviceType);
        tabletInfo.DeviceType = (TabletDeviceType)(deviceType - 1);

        // 
        // REENTRANCY NOTE: Let a PenThread do this work to avoid reentrancy!
        //                  The IPimcTablet3 object is created in the pen thread. If we access it from the UI thread,
        //                  COM will set up message pumping which will cause reentrancy here.
        InitializeSupportedStylusPointProperties(pimcTablet, tabletInfo);
        tabletInfo.StylusDevicesInfo = GetStylusDevicesInfo(pimcTablet);


        // Obtain the WispTabletKey for future use in locking the WISP tablet.
        tabletInfo.WispTabletKey = UnsafeNativeMethods.QueryWispTabletKey(pimcTablet);


        // If the manager has not already been created and locked, we will lock it here.  This is the first opportunity
        // we will have to lock the manager as it will have been created on the thread to instantiate the first tablet.
        UnsafeNativeMethods.SetWispManagerKey(pimcTablet);

        UnsafeNativeMethods.LockWispManager();

        return tabletInfo;
    }

    private static void InitializeSupportedStylusPointProperties(IPimcTablet3 pimcTablet, TabletDeviceInfo tabletInfo)
    {
        var pressureIndex = -1;

        pimcTablet.GetPacketDescriptionInfo(out var cProps,
            out var cButtons); // Calls Unmanaged code - SecurityCritical with SUC.
        List<StylusPointProperty> properties = new(cProps + cButtons + 3);
        for (var i = 0; i < cProps; i++)
        {
            pimcTablet.GetPacketPropertyInfo(i, out var guid, out var min, out var max, out var units,
                out var res); // Calls Unmanaged code - SecurityCritical with SUC.

            if (pressureIndex == -1 && guid == StylusPointPropertyIds.NormalPressure) pressureIndex = i;

            StylusPointProperty property = new(guid, false);
            properties.Add(property);
        }

        for (var i = 0; i < cButtons; i++)
        {
            pimcTablet.GetPacketButtonInfo(i, out var buttonGuid); // Calls Unmanaged code - SecurityCritical with SUC.

            StylusPointProperty buttonProperty = new(buttonGuid, true);
            properties.Add(buttonProperty);
        }

        //validate we can never get X, Y at index != 0, 1
        Debug.Assert(properties[StylusPointDescription.RequiredXIndex /*0*/].Id == StylusPointPropertyIds.X,
            "X isn't where we expect it! Fix PenImc to ask for X at index 0");
        Debug.Assert(properties[StylusPointDescription.RequiredYIndex /*1*/].Id == StylusPointPropertyIds.Y,
            "Y isn't where we expect it! Fix PenImc to ask for Y at index 1");
        // NOTE: We can't force pressure since touch digitizers may not provide this info.  The following assert is bogus.
        //Debug.Assert(pressureIndex == -1 || pressureIndex == StylusPointDescription.RequiredPressureIndex /*2*/,
        //    "Fix PenImc to ask for NormalPressure at index 2!");

        if (pressureIndex == -1)
            //pressure wasn't found.  Add it
            properties.Insert(StylusPointDescription.RequiredPressureIndex /*2*/, StylusPointProperties.NormalPressure);
        else
            //this device supports pressure
            tabletInfo.HardwareCapabilities |= TabletHardwareCapabilities.SupportsPressure;

        tabletInfo.StylusPointProperties = new ReadOnlyCollection<StylusPointProperty>(properties);
        tabletInfo.PressureIndex = pressureIndex;
    }

    private static StylusDeviceInfo[] GetStylusDevicesInfo(IPimcTablet3 pimcTablet)
    {
        pimcTablet.GetCursorCount(out var cCursors); // Calls Unmanaged code - SecurityCritical with SUC.

        var stylusDevicesInfo = new StylusDeviceInfo[cCursors];

        for (var iCursor = 0; iCursor < cCursors; iCursor++)
        {
            pimcTablet.GetCursorInfo(iCursor, out var sCursorName, out var cursorId,
                out var fCursorInverted); // Calls Unmanaged code - SecurityCritical with SUC.


            pimcTablet.GetCursorButtonCount(iCursor,
                out var cButtons); // Calls Unmanaged code - SecurityCritical with SUC.
            var buttons = new StylusButton[cButtons];
            for (var iButton = 0; iButton < cButtons; iButton++)
            {
                pimcTablet.GetCursorButtonInfo(iCursor, iButton, out var sButtonName,
                    out var buttonGuid); // Calls Unmanaged code - SecurityCritical with SUC.
                buttons[iButton] = new StylusButton(sButtonName, buttonGuid);
            }

            StylusButtonCollection buttonCollection = new(buttons);

            stylusDevicesInfo[iCursor].CursorName = sCursorName;
            stylusDevicesInfo[iCursor].CursorId = cursorId;
            stylusDevicesInfo[iCursor].CursorInverted = fCursorInverted;
            stylusDevicesInfo[iCursor].ButtonCollection = buttonCollection;
        }

        return stylusDevicesInfo;
    }


    internal bool AddPenContext(PenContext penContext)
    {
        List<PenContext> penContextRefs = new(); // keep them alive while processing!
        int i;
        var result = false;

        // Now go through and figure out the good entries
        // Need to clean up the list for gc'd references.
        for (i = 0; i < _penContexts.Length; i++)
            if (_penContexts[i].IsAlive)
                // We only need to ref if we have a penContext.
                if (_penContexts[i].Target is PenContext pc)
                    penContextRefs.Add(pc);

        // Now try again to see if we have room.
        if (penContextRefs.Count < MaxContextPerThread)
        {
            penContextRefs.Add(penContext); // add the new one to our list.


            // Lock the WISP Context to protect against COM rundown
            UnsafeNativeMethods.CheckedLockWispObjectFromGit(penContext.WispContextKey);

            // Now build up the handle array and PimcContext ref array.
            _pimcContexts = new IPimcContext3[penContextRefs.Count];
            _penContexts = new WeakReference[penContextRefs.Count];
            _handles = new IntPtr[penContextRefs.Count];
            _wispContextKeys = new uint[penContextRefs.Count];

            for (i = 0; i < penContextRefs.Count; i++)
            {
                var pc = penContextRefs[i];
                // We'd have hole in our array if this ever happened.
                Debug.Assert(pc != null && pc.CommHandle != IntPtr.Zero);
                _handles[i] = pc.CommHandle; // Add to array.
                _pimcContexts[i] = pc._pimcContext;
                _penContexts[i] = new WeakReference(pc);
                _wispContextKeys[i] = pc.WispContextKey;
                pc = null;
            }

            result = true;
        }

        // Now clean up old refs and assign new array.
        penContextRefs.Clear(); // Make sure we remove refs!
        penContextRefs = null;

        return result;
    }


    internal bool RemovePenContext(PenContext penContext)
    {
        List<PenContext> penContextRefs = new(); // keep them alive while processing!
        int i;
        var removed = false;

        // Now go through and figure out the good entries
        // Need to clean up the list for gc'd references.
        for (i = 0; i < _penContexts.Length; i++)
            if (_penContexts[i].IsAlive)
                // See if we should keep this PenContext.  
                // We keep if not GC'd and not the removing one (except if it is 
                // in range where we need to wait till it goes out of range).
                if (_penContexts[i].Target is PenContext pc && (pc != penContext || pc.IsInRange(0)))
                    penContextRefs.Add(pc);

        removed = !penContextRefs.Contains(penContext);

        // Now build up the handle array and PimcContext ref array.
        _pimcContexts = new IPimcContext3[penContextRefs.Count];
        _penContexts = new WeakReference[penContextRefs.Count];
        _handles = new IntPtr[penContextRefs.Count];
        _wispContextKeys = new uint[penContextRefs.Count];

        for (i = 0; i < penContextRefs.Count; i++)
        {
            var pc = penContextRefs[i];
            // We'd have hole in our array if this ever happened.
            Debug.Assert(pc != null && pc.CommHandle != IntPtr.Zero);
            _handles[i] = pc.CommHandle; // Add to array.
            _pimcContexts[i] = pc._pimcContext;
            _penContexts[i] = new WeakReference(pc);
            _wispContextKeys[i] = pc.WispContextKey;
            pc = null;
        }

        // Now clean up old refs and assign new array.
        penContextRefs.Clear(); // Make sure we remove refs!
        penContextRefs = null;

        if (removed)
        {
            // Unlock the WISP Context balancing the call in AddPenContext
            UnsafeNativeMethods.CheckedUnlockWispObjectFromGit(penContext.WispContextKey);


            // Since we are no longer using this PenContext, ensure it's released in the
            // native layer.
            // This is needed due to a COM rundown issue in the OS(OSGVSO:10779198).  If 
            // the COM proxy that the IPimcContext RCW holds is disconnected, the RCW will 
            // release the references to the underlying CPimcContext.  WPF will then use the
            // raw pointer to this object without realizing it has been destructed, leading
            // to AVs.
            penContext._pimcContext.ShutdownComm();


            // Release the PenIMC object only when we are assured that the
            // context was removed from the list of waiting handles.
#if !WPF_XPLAT
            Marshal.ReleaseComObject(penContext._pimcContext);
#endif
        }

        return removed;
    }

    private static bool IsKnownException(Exception e)
    {
        return e is COMException
            or ArgumentException
            or UnauthorizedAccessException
            or InvalidCastException;
    }


    internal void ThreadProc()
    {
        Thread.CurrentThread.Name = "Stylus Input";

        try
        {
            //
            // the rarely iterated loop
            //
            while (!__disposed)
            {
#if TRACEPTW
                Debug.WriteLine(String.Format("PenThreadWorker::ThreadProc():  Update __penContextWeakRefList loop"));
#endif

                // We need to ensure that the PenIMC COM objects can be used from this thread.
                // Try this every outer loop since we're, generally, about to do management
                // operations.
                UnsafeNativeMethods.EnsurePenImcClassesActivated();

                WorkerOperation[] workerOps = null;

                lock (_workerOperationLock)
                {
                    if (_workerOperation.Count > 0)
                    {
                        workerOps = [.. _workerOperation];
                        _workerOperation.Clear();
                    }
                }

                if (workerOps != null)
                {
                    for (var j = 0; j < workerOps.Length; j++) workerOps[j].DoWork();
                    workerOps = null;
                }

                //
                // the intense loop of dispatching events
                //

                while (true)
                {
#if TRACEPTW
                    Debug.WriteLine (String.Format("PenThreadWorker::ThreadProc - handle event loop"));
#endif
                    // get next event
                    int evt;
                    int stylusPointerId;
                    int cPackets, cbPacket;
                    IntPtr pPackets;
                    int iHandleEvt;

                    if (_handles.Length == 1)
                    {
                        if (!UnsafeNativeMethods.GetPenEvent(
                                _handles[0], _pimcResetHandle,
                                out evt, out stylusPointerId,
                                out cPackets, out cbPacket, out pPackets))
                            break;
                        iHandleEvt = 0;
                    }
                    else
                    {
                        if (!UnsafeNativeMethods.GetPenEventMultiple(
                                _handles.Length, _handles, _pimcResetHandle,
                                out iHandleEvt, out evt, out stylusPointerId,
                                out cPackets, out cbPacket, out pPackets))
                            break;
                    }

                    if (evt != PenEventTimeout)
                    {
                        // dispatch the event
#if TRACEPTW
                        Debug.WriteLine (String.Format("PenThreadWorker::ThreadProc - FireEvent [evt={0}, stylusId={1}]", evt, stylusPointerId));
#endif

                        // This comment addresses and IndexOutOfRangeException in PenThreadWorker which is related and likely caused by the above.
                        // This index is safe as long as there are no corruption issues within PenIMC.  There have been
                        // instances of IndexOutOfRangeExceptions from this code but this should not occur in practice.
                        // If this throws, check that the handles list generated in CPimcContext::GetPenEventMultiple
                        // is not corrupted (it has appropriate wait handles and does not point to invalid memory).
                        // If we get an event from a GC'd PenContext then just ignore.
                        if (_penContexts[iHandleEvt].Target is PenContext penContext)
                        {
                            FireEvent(penContext, evt, stylusPointerId, cPackets, cbPacket, pPackets);
                            penContext = null;
                        }
                    }
                    else
                    {
#if TRACEPTW
                        Debug.WriteLine (String.Format("PenThreadWorker::ThreadProc - FlushInput"));
#endif
                        FlushCache(true);

                        // we hit the timeout, make sure that all our devices are in the correct out-of-range state
                        // we are doing this to compinsate for drivers that send a move after they send a outofrange
                        for (var i = 0; i < _penContexts.Length; i++)
                            if (_penContexts[i].Target is PenContext penContext)
                            {
                                // we send 0 as the stulyspointerId to trigger code in PenContext::FirePenOutOfRange
                                penContext.FirePenOutOfRange(0, Environment.TickCount);
                                penContext = null;
                            }
                    }
                }
            }
        }

        finally
        {
            // Make sure we are marked as disposed now.  This keeps the
            // Dispose() method from doing any work.
            __disposed = true;

            // We've been disposed or hit thread abort.  Release this handle before exiting.
            UnsafeNativeMethods.DestroyResetEvent(_pimcResetHandle);


            // Release the manager locks, both PenIMC and WISP here to balance lock calls.
            UnsafeNativeMethods.UnlockWispManager();
            UnsafeNativeMethods.ReleaseManagerExternalLock();

            for (var i = 0; i < _pimcContexts.Length; i++)
            {
                // Unlock the WISP Context, balancing the call in AddPenContext.
                UnsafeNativeMethods.CheckedUnlockWispObjectFromGit(_wispContextKeys[i]);

                // Ensure that all native references are released.
                _pimcContexts[i].ShutdownComm();
            }

            // Ensure that any activation contexts used on this thread are cleaned.
            UnsafeNativeMethods.DeactivatePenImcClasses();

            // Make sure the _pimcResetHandle is still valid after Dispose is called and before
            // our thread exits.
            GC.KeepAlive(this);
        }
    }


    //
    // Here's a bunch of helper classes to manage marshalling the calls
    // over to the worker thread to be executed synchronously.
    //

    // Base class for all worker operations
    private abstract class WorkerOperation
    {
        internal WorkerOperation()
        {
            DoneEvent = new AutoResetEvent(false);
        }

        internal AutoResetEvent DoneEvent { get; }

        internal void DoWork()
        {
            try
            {
                OnDoWork();
            }
            finally
            {
                DoneEvent.Set();
            }
        }

        protected abstract void OnDoWork();
    }


    // Class that handles getting the current rect for a tablet device.
    private class WorkerOperationThreadStart : WorkerOperation
    {
        protected override void OnDoWork()
        {
            // We don't need to do anything.  Just have event signal we've executed.
        }
    }


    // Class that handles getting the tablet device info for all tablets on the system.
    private class WorkerOperationGetTabletsInfo : WorkerOperation
    {
        internal TabletDeviceInfo[] TabletDevicesInfo { get; private set; } = [];

        protected override void OnDoWork()
        {
            try
            {
                // create new collection of tablets
                var pimcManager = UnsafeNativeMethods.PimcManager;
                pimcManager.GetTabletCount(out var cTablets);

                var tablets = new TabletDeviceInfo[cTablets];

                for (uint iTablet = 0; iTablet < cTablets; iTablet++)
                {
                    pimcManager.GetTablet(iTablet, out var pimcTablet);

                    tablets[iTablet] = GetTabletInfoHelper(pimcTablet);
                }

                // Set result data and signal we are done.
                TabletDevicesInfo = tablets;
            }
            catch (Exception e) when (IsKnownException(e))
            {
                Debug.WriteLine("WorkerOperationGetTabletsInfo.OnDoWork failed due to: {0}{1}", Environment.NewLine, e);
            }
        }
    }

    // Class that handles creating a context for a particular tablet device.        
    private class WorkerOperationCreateContext : WorkerOperation
    {
        private readonly IntPtr _hwnd;
        private readonly IPimcTablet3 _pimcTablet;

        internal WorkerOperationCreateContext(IntPtr hwnd, IPimcTablet3 pimcTablet)
        {
            _hwnd = hwnd;
            _pimcTablet = pimcTablet;
        }

        internal PenContextInfo Result { get; private set; }

        protected override void OnDoWork()
        {
            try
            {
                _pimcTablet.CreateContext(_hwnd, true, 250, out var pimcContext, out var id, out var commHandle);
                // Set result data and signal we are done.
                PenContextInfo result;
                result.ContextId = id;
                result.PimcContext = pimcContext;

                // commHandle cannot be a IntPtr by itself because its native counterpart cannot be a
                // INT_PTR. The reason being that INT_PTR (__int3264) always gets marshalled as a
                // 32 bit value, which means in a 64 bit process we would lose the first half of the pointer.
                // Instead with this we always get a 64 bit value and then instantiate the IntPtr appropriately
                // so that nothing gets lost during marshalling. The cast from Int64 to Int32 below
                // should be lossless cast because both COM server and client are expected
                // to be of same bitness (they are in the same process).
                result.CommHandle = Environment.Is64BitProcess ? (nint)commHandle : (int)commHandle;

                result.WispContextKey = UnsafeNativeMethods.QueryWispContextKey(pimcContext);

                Result = result;
            }
            catch (Exception e) when (IsKnownException(e))
            {
                // result will not be initialized if we fail due to a COM exception.
                Debug.WriteLine("WorkerOperationCreateContext.OnDoWork failed due to a {0}{1}", Environment.NewLine, e);
            }
        }
    }

    private class WorkerOperationAcquireTabletLocks : WorkerOperation
    {
        private readonly IPimcTablet3 _tablet;

        private readonly uint _wispTabletKey;

        internal WorkerOperationAcquireTabletLocks(IPimcTablet3 tablet, uint wispTabletKey)
        {
            _tablet = tablet;
            _wispTabletKey = wispTabletKey;
        }

        internal bool Result { get; private set; }

        protected override void OnDoWork()
        {
            UnsafeNativeMethods.AcquireTabletExternalLock(_tablet);
            UnsafeNativeMethods.CheckedLockWispObjectFromGit(_wispTabletKey);
            Result = true;
        }
    }

    private class WorkerOperationReleaseTabletLocks : WorkerOperation
    {
        private readonly IPimcTablet3 _tablet;

        private readonly uint _wispTabletKey;

        internal WorkerOperationReleaseTabletLocks(IPimcTablet3 tablet, uint wispTabletKey)
        {
            _tablet = tablet;
            _wispTabletKey = wispTabletKey;
        }

        internal bool Result { get; private set; }

        protected override void OnDoWork()
        {
            UnsafeNativeMethods.CheckedUnlockWispObjectFromGit(_wispTabletKey);
            UnsafeNativeMethods.ReleaseTabletExternalLock(_tablet);
            Result = true;
        }
    }

    // Class that handles refreshing the cursor devices for a particular tablet device.        
    private class WorkerOperationRefreshCursorInfo : WorkerOperation
    {
        private readonly IPimcTablet3 _pimcTablet;

        internal WorkerOperationRefreshCursorInfo(IPimcTablet3 pimcTablet)
        {
            _pimcTablet = pimcTablet;
        }

        internal StylusDeviceInfo[] StylusDevicesInfo { get; private set; } = [];

        protected override void OnDoWork()
        {
            try
            {
                _pimcTablet.RefreshCursorInfo();
                StylusDevicesInfo = GetStylusDevicesInfo(_pimcTablet);
            }
            catch (Exception e) when (IsKnownException(e))
            {
                Debug.WriteLine("WorkerOperationRefreshCursorInfo.OnDoWork failed due to a {0}{1}", Environment.NewLine,
                    e);
            }
        }
    }

    // Class that handles getting info about a specific tablet device.
    private class WorkerOperationGetTabletInfo : WorkerOperation
    {
        private readonly uint _index;

        internal WorkerOperationGetTabletInfo(uint index)
        {
            _index = index;
        }

        internal TabletDeviceInfo TabletDeviceInfo { get; private set; } = new();

        protected override void OnDoWork()
        {
            try
            {
                // create new collection of tablets
                var pimcManager = UnsafeNativeMethods.PimcManager;
                pimcManager.GetTablet(_index, out var pimcTablet);

                // Set result data and signal we are done.
                TabletDeviceInfo = GetTabletInfoHelper(pimcTablet);
            }
            catch (Exception e) when (IsKnownException(e))
            {
                // result will not be initialized if we fail due to a COM exception.
                Debug.WriteLine("WorkerOperationGetTabletInfo.OnDoWork failed due to {0}{1}", Environment.NewLine, e);
            }
        }
    }

    // Class that handles getting the current rect for a tablet device.
    private class WorkerOperationWorkerGetUpdatedSizes : WorkerOperation
    {
        private readonly IPimcTablet3 _pimcTablet;

        internal WorkerOperationWorkerGetUpdatedSizes(IPimcTablet3 pimcTablet)
        {
            _pimcTablet = pimcTablet;
        }

        internal TabletDeviceSizeInfo TabletDeviceSizeInfo { get; private set; } = new(new Size(1, 1), new Size(1, 1));


        protected override void OnDoWork()
        {
            try
            {
                _pimcTablet.GetTabletAndDisplaySize(out var tabletWidth, out var tabletHeight, out var displayWidth,
                    out var displayHeight);

                // Set result data and signal we are done.
                TabletDeviceSizeInfo = new TabletDeviceSizeInfo(
                    new Size(tabletWidth, tabletHeight),
                    new Size(displayWidth, displayHeight));
            }
            catch (Exception e) when (IsKnownException(e))
            {
                Debug.WriteLine("WorkerOperationWorkerGetUpdatedSizes.OnDoWork failed due to a {0}{1}",
                    Environment.NewLine, e);
            }
        }
    }


    // Class that handles getting the current rect for a tablet device.
    private class WorkerOperationAddContext : WorkerOperation
    {
        private readonly PenContext _newPenContext;
        private readonly PenThreadWorker _penThreadWorker;

        internal WorkerOperationAddContext(PenContext penContext, PenThreadWorker penThreadWorker)
        {
            _newPenContext = penContext;
            _penThreadWorker = penThreadWorker;
        }

        internal bool Result { get; private set; }

        protected override void OnDoWork()
        {
            Result = _penThreadWorker.AddPenContext(_newPenContext);
        }
    }

    // Class that handles getting the current rect for a tablet device.
    private class WorkerOperationRemoveContext : WorkerOperation
    {
        private readonly PenContext _penContextToRemove;
        private readonly PenThreadWorker _penThreadWorker;

        internal WorkerOperationRemoveContext(PenContext penContext, PenThreadWorker penThreadWorker)
        {
            _penContextToRemove = penContext;
            _penThreadWorker = penThreadWorker;
        }

        internal bool Result { get; private set; }

        protected override void OnDoWork()
        {
            Result = _penThreadWorker.RemovePenContext(_penContextToRemove);
        }
    }
}