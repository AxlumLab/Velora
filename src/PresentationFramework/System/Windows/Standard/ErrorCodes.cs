// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Standard;

[StructLayout(LayoutKind.Explicit)]
internal struct Win32Error
{
    [FieldOffset(0)] private readonly int _value;

    // NOTE: These public static field declarations are automatically
    // picked up by (HRESULT's) ToString through reflection.

    public static readonly Win32Error ERROR_SUCCESS = new(0);
    public static readonly Win32Error ERROR_INVALID_FUNCTION = new(1);
    public static readonly Win32Error ERROR_FILE_NOT_FOUND = new(2);
    public static readonly Win32Error ERROR_PATH_NOT_FOUND = new(3);
    public static readonly Win32Error ERROR_TOO_MANY_OPEN_FILES = new(4);
    public static readonly Win32Error ERROR_ACCESS_DENIED = new(5);
    public static readonly Win32Error ERROR_INVALID_HANDLE = new(6);
    public static readonly Win32Error ERROR_OUTOFMEMORY = new(14);
    public static readonly Win32Error ERROR_NO_MORE_FILES = new(18);
    public static readonly Win32Error ERROR_SHARING_VIOLATION = new(32);
    public static readonly Win32Error ERROR_INVALID_PARAMETER = new(87);
    public static readonly Win32Error ERROR_INSUFFICIENT_BUFFER = new(122);
    public static readonly Win32Error ERROR_NESTING_NOT_ALLOWED = new(215);
    public static readonly Win32Error ERROR_KEY_DELETED = new(1018);
    public static readonly Win32Error ERROR_NOT_FOUND = new(1168);
    public static readonly Win32Error ERROR_NO_MATCH = new(1169);
    public static readonly Win32Error ERROR_BAD_DEVICE = new(1200);
    public static readonly Win32Error ERROR_CANCELLED = new(1223);
    public static readonly Win32Error ERROR_CLASS_ALREADY_EXISTS = new(1410);
    public static readonly Win32Error ERROR_INVALID_DATATYPE = new(1804);
    public static readonly Win32Error ERROR_INVALID_WINDOW_HANDLE = new(1400);
    public static readonly Win32Error ERROR_TIMEOUT = new(1460);

    public Win32Error(int i)
    {
        _value = i;
    }

    public static explicit operator HRESULT(Win32Error error)
    {
        // #define __HRESULT_FROM_WIN32(x)
        //     ((HRESULT)(x) <= 0 ? ((HRESULT)(x)) : ((HRESULT) (((x) & 0x0000FFFF) | (FACILITY_WIN32 << 16) | 0x80000000)))
        if (error._value <= 0) return new HRESULT((uint)error._value);
        return HRESULT.Make(true, Facility.Win32, error._value & 0x0000FFFF);
    }

    // Method version of the cast operation
    public HRESULT ToHRESULT()
    {
        return (HRESULT)this;
    }

    public static Win32Error GetLastError()
    {
        return new Win32Error(Marshal.GetLastWin32Error());
    }

    public override bool Equals(object obj)
    {
        try
        {
            return ((Win32Error)obj)._value == _value;
        }
        catch (InvalidCastException)
        {
            return false;
        }
    }

    public override int GetHashCode()
    {
        return _value.GetHashCode();
    }

    public static bool operator ==(Win32Error errLeft, Win32Error errRight)
    {
        return errLeft._value == errRight._value;
    }

    public static bool operator !=(Win32Error errLeft, Win32Error errRight)
    {
        return !(errLeft == errRight);
    }
}

internal enum Facility
{
    Null = 0,
    Rpc = 1,
    Dispatch = 2,
    Storage = 3,
    Itf = 4,
    Win32 = 7,
    Windows = 8,
    Control = 10,
    Ese = 0xE5E,
    WinCodec = 0x898
}

[StructLayout(LayoutKind.Explicit)]
internal struct HRESULT
{
    [FieldOffset(0)] private readonly uint _value;

    // NOTE: These public static field declarations are automatically
    // picked up by ToString through reflection.
    public static readonly HRESULT S_OK = new(0x00000000);
    public static readonly HRESULT S_FALSE = new(0x00000001);
    public static readonly HRESULT E_PENDING = new(0x8000000A);
    public static readonly HRESULT E_NOTIMPL = new(0x80004001);
    public static readonly HRESULT E_NOINTERFACE = new(0x80004002);
    public static readonly HRESULT E_POINTER = new(0x80004003);
    public static readonly HRESULT E_ABORT = new(0x80004004);
    public static readonly HRESULT E_FAIL = new(0x80004005);
    public static readonly HRESULT E_UNEXPECTED = new(0x8000FFFF);
    public static readonly HRESULT STG_E_INVALIDFUNCTION = new(0x80030001);
    public static readonly HRESULT REGDB_E_CLASSNOTREG = new(0x80040154);

    public static readonly HRESULT DESTS_E_NO_MATCHING_ASSOC_HANDLER = new(0x80040F03);
    public static readonly HRESULT DESTS_E_NORECDOCS = new(0x80040F04);
    public static readonly HRESULT DESTS_E_NOTALLCLEARED = new(0x80040F05);

    public static readonly HRESULT E_ACCESSDENIED = new(0x80070005);
    public static readonly HRESULT E_OUTOFMEMORY = new(0x8007000E);
    public static readonly HRESULT E_INVALIDARG = new(0x80070057);
    public static readonly HRESULT INTSAFE_E_ARITHMETIC_OVERFLOW = new(0x80070216);
    public static readonly HRESULT COR_E_OBJECTDISPOSED = new(0x80131622);
    public static readonly HRESULT WC_E_GREATERTHAN = new(0xC00CEE23);
    public static readonly HRESULT WC_E_SYNTAX = new(0xC00CEE2D);

    public HRESULT(uint i)
    {
        _value = i;
    }

    public static HRESULT Make(bool severe, Facility facility, int code)
    {
        //#define MAKE_HRESULT(sev,fac,code) \
        //    ((HRESULT) (((unsigned long)(sev)<<31) | ((unsigned long)(fac)<<16) | ((unsigned long)(code))) )

        // Severity has 1 bit reserved.
        // bitness is enforced by the boolean parameter.

        // Facility has 11 bits reserved (different than SCODES, which have 4 bits reserved)
        // MSDN documentation incorrectly uses 12 bits for the ESE facility (e5e), so go ahead and let that one slide.
        // And WIC also ignores it the documented size...
        Assert.Implies((int)facility != ((int)facility & 0x1FF), facility is Facility.Ese or Facility.WinCodec);
        // Code has 4 bits reserved.
        Assert.AreEqual(code, code & 0xFFFF);

        return new HRESULT((uint)((severe ? 1 << 31 : 0) | ((int)facility << 16) | code));
    }

    public Facility Facility => GetFacility((int)_value);

    public static Facility GetFacility(int errorCode)
    {
        // #define HRESULT_FACILITY(hr)  (((hr) >> 16) & 0x1fff)
        return (Facility)((errorCode >> 16) & 0x1fff);
    }

    public int Code => GetCode((int)_value);

    public static int GetCode(int error)
    {
        // #define HRESULT_CODE(hr)    ((hr) & 0xFFFF)
        return error & 0xFFFF;
    }


    public override string ToString()
    {
        // Use reflection to try to name this HRESULT.
        // This is expensive, but if someone's ever printing HRESULT strings then
        // I think it's a fair guess that they're not in a performance critical area
        // (e.g. printing exception strings).
        // This is less error prone than trying to keep the list in the function.
        // To properly add an HRESULT's name to the ToString table, just add the HRESULT
        // like all the others above.
        //
        // CONSIDER: This data is static.  It could be cached
        // after first usage for fast lookup since the keys are unique.
        //
        foreach (var publicStaticField in typeof(HRESULT).GetFields(BindingFlags.Static | BindingFlags.Public))
            if (publicStaticField.FieldType == typeof(HRESULT))
            {
                var hr = (HRESULT)publicStaticField.GetValue(null);
                if (hr == this) return publicStaticField.Name;
            }

        // Try Win32 error codes also
        if (Facility == Facility.Win32)
            foreach (var publicStaticField in typeof(Win32Error).GetFields(BindingFlags.Static | BindingFlags.Public))
                if (publicStaticField.FieldType == typeof(Win32Error))
                {
                    var error = (Win32Error)publicStaticField.GetValue(null);
                    if ((HRESULT)error == this) return $"HRESULT_FROM_WIN32({publicStaticField.Name})";
                }

        // If there's no good name for this HRESULT,
        // return the string as readable hex (0x########) format.
        return string.Create(CultureInfo.InvariantCulture, $"0x{_value:X8}");
    }

    public override bool Equals(object obj)
    {
        try
        {
            return ((HRESULT)obj)._value == _value;
        }
        catch (InvalidCastException)
        {
            return false;
        }
    }

    public override int GetHashCode()
    {
        return _value.GetHashCode();
    }


    public static bool operator ==(HRESULT hrLeft, HRESULT hrRight)
    {
        return hrLeft._value == hrRight._value;
    }

    public static bool operator !=(HRESULT hrLeft, HRESULT hrRight)
    {
        return !(hrLeft == hrRight);
    }

    public bool Succeeded => (int)_value >= 0;

    public bool Failed => (int)_value < 0;

    public void ThrowIfFailed()
    {
        ThrowIfFailed(null);
    }

    [SuppressMessage("Microsoft.Usage", "CA2201:DoNotRaiseReservedExceptionTypes",
        Justification = "Only recreating Exceptions that were already raised.")]
    public void ThrowIfFailed(string message)
    {
        if (Failed)
        {
            if (string.IsNullOrEmpty(message))
                message = ToString();
#if DEBUG
            else
                message += $" ({ToString()})";
#endif
            // Wow.  Reflection in a throw call.  Later on this may turn out to have been a bad idea.
            // If you're throwing an exception I assume it's OK for me to take some time to give it back.
            // I want to convert the HRESULT to a more appropriate exception type than COMException.
            // Marshal.ThrowExceptionForHR does this for me, but the general call uses GetErrorInfo
            // if it's set, and then ignores the HRESULT that I've provided.  This makes it so this
            // call works the first time but you get burned on the second.  To avoid this, I use
            // the overload that explicitly ignores the IErrorInfo.
            // In addition, the function doesn't allow me to set the Message unless I go through
            // the process of implementing an IErrorInfo and then use that.  There's no stock
            // implementations of IErrorInfo available and I don't think it's worth the maintenance
            // overhead of doing it, nor would it have significant value over this approach.
            Exception e = MS.Internal.PresentationFramework.SecurityHelper.GetExceptionForHR((int)_value);
            Assert.IsNotNull(e);
            // ArgumentNullException doesn't have the right constructor parameters,
            // (nor does Win32Exception...)
            // but E_POINTER gets mapped to NullReferenceException,
            // so I don't think it will ever matter.
            Assert.IsFalse(e is ArgumentNullException);

            // If we're not getting anything better than a COMException from Marshal,
            // then at least check the facility and attempt to do better ourselves.
            if (e.GetType() == typeof(COMException))
            {
                e = Facility switch
                {
                    Facility.Win32 => CreateWin32Exception(Code, message),
                    _ => new COMException(message, (int)_value)
                };
            }
            else
            {
                var cons = e.GetType().GetConstructor([typeof(string)]);
                if (null != cons)
                {
                    e = cons.Invoke([message]) as Exception;
                    Assert.IsNotNull(e);
                }
            }

            throw e;
        }
    }

    public static void ThrowLastError()
    {
        ((HRESULT)Win32Error.GetLastError()).ThrowIfFailed();
        // Only expecting to call this when we're expecting a failed GetLastError()
        Assert.Fail();
    }

    private static Exception CreateWin32Exception(int code, string message)
    {
        return new Win32Exception(code, message);
    }
}