// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Manages Text Services Compartment.
//
//

using MS.Win32;

namespace System.Windows.Input;

internal class TextServicesCompartment
{
    private readonly UnsafeNativeMethods.ITfCompartmentMgr _compartmentmgr;
    private int _cookie;

    private Guid _guid;

    internal TextServicesCompartment(Guid guid, UnsafeNativeMethods.ITfCompartmentMgr compartmentmgr)
    {
        _guid = guid;
        _compartmentmgr = compartmentmgr;
        _cookie = UnsafeNativeMethods.TF_INVALID_COOKIE;
    }


    internal bool BooleanValue
    {
        get
        {
            var obj = Value;
            if (obj == null)
                return false;

            if ((int)obj != 0)
                return true;

            return false;
        }
        set => Value = value ? 1 : 0;
    }

    internal int IntValue
    {
        get
        {
            var obj = Value;
            if (obj == null)
                return 0;

            return (int)obj;
        }
        set => Value = value;
    }

    internal object Value
    {
        get
        {
            UnsafeNativeMethods.ITfCompartment compartment = GetITfCompartment();

            if (compartment == null)
                return null;


            compartment.GetValue(out object obj);

#if !WPF_XPLAT
            Marshal.ReleaseComObject(compartment);
#endif

            return obj;
        }
        set
        {
            UnsafeNativeMethods.ITfCompartment compartment = GetITfCompartment();

            if (compartment == null)
                return;

            compartment.SetValue(0, ref value);
#if !WPF_XPLAT
            Marshal.ReleaseComObject(compartment);
#endif
        }
    }


    internal void AdviseNotifySink(UnsafeNativeMethods.ITfCompartmentEventSink sink)
    {
        Debug.Assert(_cookie == UnsafeNativeMethods.TF_INVALID_COOKIE, "cookie is already set.");

        UnsafeNativeMethods.ITfCompartment compartment = GetITfCompartment();
        if (compartment == null)
            return;

        UnsafeNativeMethods.ITfSource source = compartment as UnsafeNativeMethods.ITfSource;

        // workaround because I can't pass a ref to a readonly constant
        Guid guid = UnsafeNativeMethods.IID_ITfCompartmentEventSink;

        source.AdviseSink(ref guid, sink, out _cookie);
#if !WPF_XPLAT
        Marshal.ReleaseComObject(compartment);
        Marshal.ReleaseComObject(source);
#endif
    }

    internal void UnadviseNotifySink()
    {
        Debug.Assert(_cookie != UnsafeNativeMethods.TF_INVALID_COOKIE, "cookie is not set.");

        UnsafeNativeMethods.ITfCompartment compartment = GetITfCompartment();
        if (compartment == null)
            return;

        UnsafeNativeMethods.ITfSource source = compartment as UnsafeNativeMethods.ITfSource;
        source.UnadviseSink(_cookie);
        _cookie = UnsafeNativeMethods.TF_INVALID_COOKIE;

#if !WPF_XPLAT
        Marshal.ReleaseComObject(compartment);
        Marshal.ReleaseComObject(source);
#endif
    }

    internal UnsafeNativeMethods.ITfCompartment GetITfCompartment()
    {
        _compartmentmgr.GetCompartment(ref _guid, out UnsafeNativeMethods.ITfCompartment itfcompartment);
        return itfcompartment;
    }
}