// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Ole Services for DragDrop and Clipboard.

using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal;
using MS.Win32;
using IComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace System.Windows;

// threading issues
//  - This class needs to be modified to marshal calls over to the Dispatcher/STA thread.
//  - Once we have an event we can listen to when a Dispatcher
//    shuts down, we should use that.  We currently listen to Dispatcher shutdown, which has no thread
//    affinity -- it could happen on any thread, which breaks us.
internal class OleServicesContext
{
    // This is a slot to store OleServicesContext class per thread.
    private static readonly LocalDataStoreSlot s_threadDataSlot = Thread.AllocateDataSlot();

#if DEBUG
    // Ref count of calls to OleInitialize/OleUnitialize.
    private int _debugOleInitializeRefCount;
#endif // DEBUG

    private OleServicesContext()
    {
        // We need to get the Dispatcher Thread in order to get OLE DragDrop and Clipboard services that
        // require STA.
        SetDispatcherThread();
    }

    internal static OleServicesContext CurrentOleServicesContext
    {
        get
        {
            // Get the ole services context from the Thread data slot.
            var oleServicesContext = (OleServicesContext)Thread.GetData(s_threadDataSlot);

            if (oleServicesContext is null)
            {
                // Create OleSErvicesContext instance.
                oleServicesContext = new OleServicesContext();

                // Save the ole services context into the UIContext data slot.
                Thread.SetData(s_threadDataSlot, oleServicesContext);
            }

            return oleServicesContext;
        }
    }

    internal static void EnsureThreadState()
    {
        // Poke the CurrentOleServicesContext to ensure it is created, this will throw if the current thread is not STA.
        _ = CurrentOleServicesContext;
    }

    internal void OleDoDragDrop(
        IComDataObject dataObject,
        UnsafeNativeMethods.IOleDropSource dropSource,
        int allowedEffects,
        int[] finalEffect)
    {
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new ThreadStateException(SR.OleServicesContext_ThreadMustBeSTA);

        var inputManager = (InputManager)Dispatcher.CurrentDispatcher.InputManager;
        inputManager?.InDragDrop = true;

        try
        {
            UnsafeNativeMethods.DoDragDrop(dataObject, dropSource, allowedEffects, finalEffect);
        }
        finally
        {
            inputManager?.InDragDrop = false;
        }
    }

    internal int OleRegisterDragDrop(HandleRef windowHandle, UnsafeNativeMethods.IOleDropTarget dropTarget)
    {
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new ThreadStateException(SR.OleServicesContext_ThreadMustBeSTA);

        return UnsafeNativeMethods.RegisterDragDrop(windowHandle, dropTarget);
    }

    internal int OleRevokeDragDrop(HandleRef windowHandle)
    {
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new ThreadStateException(SR.OleServicesContext_ThreadMustBeSTA);

        return UnsafeNativeMethods.RevokeDragDrop(windowHandle);
    }

    private void SetDispatcherThread()
    {
        int hr;

        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new ThreadStateException(SR.OleServicesContext_ThreadMustBeSTA);

        // Initialize Ole services.
        // Balanced with OleUninitialize call in OnDispatcherShutdown.
        hr = OleInitialize();

        if (!NativeMethods.Succeeded(hr))
            throw new SystemException(SR.Format(SR.OleServicesContext_oleInitializeFailure, hr));

        // Add Dispatcher.Shutdown event handler. 
        // We will call ole Uninitialize and clean up the resource when UIContext is terminated.
        Dispatcher.CurrentDispatcher.ShutdownFinished += OnDispatcherShutdown;
    }

    private void OnDispatcherShutdown(object sender, EventArgs args)
    {
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new ThreadStateException(SR.OleServicesContext_ThreadMustBeSTA);

        // Uninitialize Ole services.
        // Balanced with OleInitialize call in SetDispatcherThread.
        OleUninitialize();
    }

    // Wrapper for UnsafeNativeMethods.OleInitialize, useful for debugging.
    private int OleInitialize()
    {
#if DEBUG
        _debugOleInitializeRefCount++;
#endif // DEBUG
        return UnsafeNativeMethods.OleInitialize();
    }

    // Wrapper for UnsafeNativeMethods.OleUninitialize, useful for debugging.
    private int OleUninitialize()
    {
        int hr = UnsafeNativeMethods.OleUninitialize();
#if DEBUG
        _debugOleInitializeRefCount--;
        Invariant.Assert(_debugOleInitializeRefCount >= 0, "Unbalanced call to OleUnitialize!");
#endif // DEBUG

        return hr;
    }
}