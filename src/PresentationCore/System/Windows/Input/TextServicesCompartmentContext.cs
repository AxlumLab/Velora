// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Manages Text Services Compartment.
//
//

using System.Collections;
using MS.Win32;
using MS.Internal;

namespace System.Windows.Input;

internal class TextServicesCompartmentContext
{
    // cache of ITfCompartments
    private Hashtable _compartmentTable;
    private Hashtable _globalcompartmentTable;

    // cache of the global compartment manager
    private UnsafeNativeMethods.ITfCompartmentMgr _globalcompartmentmanager;

    private TextServicesCompartmentContext()
    {
    }


    internal static TextServicesCompartmentContext Current
    {
        get
        {
            // TextServicesCompartmentContext for the current Dispatcher is stored in InputMethod of
            // the current Dispatcher.
            if (InputMethod.Current.TextServicesCompartmentContext == null)
                InputMethod.Current.TextServicesCompartmentContext = new TextServicesCompartmentContext();

            return InputMethod.Current.TextServicesCompartmentContext;
        }
    }


    internal TextServicesCompartment GetCompartment(InputMethodStateType statetype)
    {
        for (var i = 0; i < InputMethodEventTypeInfo.InfoList.Length; i++)
        {
            var iminfo = InputMethodEventTypeInfo.InfoList[i];

            if (iminfo.Type == statetype)
            {
                if (iminfo.Scope == CompartmentScope.Thread)
                    return GetThreadCompartment(iminfo.Guid);
                if (iminfo.Scope == CompartmentScope.Global)
                    return GetGlobalCompartment(iminfo.Guid);
            }
        }

        return null;
    }

    internal TextServicesCompartment GetThreadCompartment(Guid guid)
    {
        // No TextServices are installed so that the compartment won't work.
        if (!TextServicesLoader.ServicesInstalled ||
            TextServicesContext.DispatcherCurrent == null)
            return null;

        UnsafeNativeMethods.ITfThreadMgr threadmgr = TextServicesContext.DispatcherCurrent.ThreadManager;
        if (threadmgr == null)
            return null;

        _compartmentTable ??= new Hashtable();

        TextServicesCompartment compartment;

        compartment = _compartmentTable[guid] as TextServicesCompartment;
        if (compartment == null)
        {
            compartment = new TextServicesCompartment(guid,
                threadmgr as UnsafeNativeMethods.ITfCompartmentMgr);
            _compartmentTable[guid] = compartment;
        }

        return compartment;
    }

    internal TextServicesCompartment GetGlobalCompartment(Guid guid)
    {
        // No TextServices are installed so that the compartment won't work.
        if (!TextServicesLoader.ServicesInstalled ||
            TextServicesContext.DispatcherCurrent == null)
            return null;

        _globalcompartmentTable ??= new Hashtable();

        if (_globalcompartmentmanager == null)
        {
            UnsafeNativeMethods.ITfThreadMgr threadmgr = TextServicesContext.DispatcherCurrent.ThreadManager;

            if (threadmgr == null)
                return null;

            threadmgr.GetGlobalCompartment(out _globalcompartmentmanager);
        }

        TextServicesCompartment compartment = null;

        compartment = _globalcompartmentTable[guid] as TextServicesCompartment;
        if (compartment == null)
        {
            compartment = new TextServicesCompartment(guid, _globalcompartmentmanager);
            _globalcompartmentTable[guid] = compartment;
        }

        return compartment;
    }
}