// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using MS.Win32;
using WinRT.Interop;

#pragma warning disable 0169 // The field 'xxx' is never used
#pragma warning disable 0649 // Field 'xxx' is never assigned to, and will always have its default value

namespace WinRT;

internal static class DelegateExtensions
{
    public static void DynamicInvokeAbi(this Delegate del, object[] invoke_params)
    {
        Marshal.ThrowExceptionForHR((int)del.DynamicInvoke(invoke_params));
    }

    public static T AsDelegate<T>(this MulticastDelegate del)
    {
        return Marshal.GetDelegateForFunctionPointer<T>(
            Marshal.GetFunctionPointerForDelegate(del));
    }
}

internal unsafe class Platform
{
#if WPF_XPLAT
    public static int CoDecrementMTAUsage(IntPtr cookie)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-com-l1-1-0!CoDecrementMTAUsage");
        return default;
    }
#else
    [DllImport("api-ms-win-core-com-l1-1-0.dll")]
    public static extern int CoDecrementMTAUsage(IntPtr cookie);
#endif

#if WPF_XPLAT
    public static int CoIncrementMTAUsage(IntPtr* cookie)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-com-l1-1-0!CoIncrementMTAUsage");
        return default;
    }
#else
    [DllImport("api-ms-win-core-com-l1-1-0.dll")]
    public static extern unsafe int CoIncrementMTAUsage(IntPtr* cookie);
#endif

#if WPF_XPLAT
    public static bool FreeLibrary(IntPtr moduleHandle)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!FreeLibrary");
        return default;
    }
#else
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool FreeLibrary(IntPtr moduleHandle);
#endif

#if WPF_XPLAT
    public static IntPtr GetProcAddress(IntPtr moduleHandle, string functionName)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!GetProcAddress");
        return default;
    }
#else
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern IntPtr GetProcAddress(IntPtr moduleHandle, [MarshalAs(UnmanagedType.LPStr)] string functionName);
#endif

    public static T GetProcAddress<T>(IntPtr moduleHandle)
    {
        var functionPtr = GetProcAddress(moduleHandle, typeof(T).Name);
        if (functionPtr == IntPtr.Zero) Marshal.ThrowExceptionForHR(Marshal.GetHRForLastWin32Error());
        return Marshal.GetDelegateForFunctionPointer<T>(functionPtr);
    }

#if WPF_XPLAT
    public static IntPtr LoadLibraryExW(string fileName, IntPtr fileHandle, uint flags)
    {
        VeloraWin32Trace.LogUnimplemented("kernel32!LoadLibraryExW");
        return default;
    }
#else
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern IntPtr LoadLibraryExW([MarshalAs(UnmanagedType.LPWStr)] string fileName, IntPtr fileHandle, uint flags);
#endif

#if WPF_XPLAT
    public static int RoGetActivationFactory(IntPtr runtimeClassId, ref Guid iid, IntPtr* factory)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-winrt-l1-1-0!RoGetActivationFactory");
        return default;
    }
#else
    [DllImport("api-ms-win-core-winrt-l1-1-0.dll")]
    public static extern unsafe int RoGetActivationFactory(IntPtr runtimeClassId, ref Guid iid, IntPtr* factory);
#endif

#if WPF_XPLAT
    public static int WindowsCreateString(string sourceString, int length, IntPtr* hstring)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-winrt-string-l1-1-0!WindowsCreateString");
        return default;
    }
#else
    [DllImport("api-ms-win-core-winrt-string-l1-1-0.dll", CallingConvention = CallingConvention.StdCall)]
    public static extern unsafe int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string sourceString,
                                              int length,
                                              IntPtr* hstring);
#endif

#if WPF_XPLAT
    public static int WindowsCreateStringReference(char* sourceString, int length, IntPtr* hstring_header,
        IntPtr* hstring)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-winrt-string-l1-1-0!WindowsCreateStringReference");
        return default;
    }
#else
    [DllImport("api-ms-win-core-winrt-string-l1-1-0.dll", CallingConvention = CallingConvention.StdCall)]
    public static extern unsafe int WindowsCreateStringReference(char* sourceString,
                                              int length,
                                              IntPtr* hstring_header,
                                              IntPtr* hstring);
#endif

#if WPF_XPLAT
    public static int WindowsDeleteString(IntPtr hstring)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-winrt-string-l1-1-0!WindowsDeleteString");
        return default;
    }
#else
    [DllImport("api-ms-win-core-winrt-string-l1-1-0.dll", CallingConvention = CallingConvention.StdCall)]
    public static extern int WindowsDeleteString(IntPtr hstring);
#endif

#if WPF_XPLAT
    public static int WindowsDuplicateString(IntPtr sourceString, IntPtr* hstring)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-winrt-string-l1-1-0!WindowsDuplicateString");
        return default;
    }
#else
    [DllImport("api-ms-win-core-winrt-string-l1-1-0.dll", CallingConvention = CallingConvention.StdCall)]
    public static extern unsafe int WindowsDuplicateString(IntPtr sourceString,
                                              IntPtr* hstring);
#endif

#if WPF_XPLAT
    public static char* WindowsGetStringRawBuffer(IntPtr hstring, uint* length)
    {
        VeloraWin32Trace.LogUnimplemented("api-ms-win-core-winrt-string-l1-1-0!WindowsGetStringRawBuffer");
        return default;
    }
#else
    [DllImport("api-ms-win-core-winrt-string-l1-1-0.dll", CallingConvention = CallingConvention.StdCall)]
    public static extern unsafe char* WindowsGetStringRawBuffer(IntPtr hstring, uint* length);
#endif
}

internal struct VftblPtr
{
    public IntPtr Vftbl;
}

internal class DllModule
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate int DllCanUnloadNow();

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate int DllGetActivationFactory(
        IntPtr activatableClassId,
        out IntPtr activationFactory);

    private static readonly string _currentModuleDirectory =
        Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

    private static readonly Dictionary<string, DllModule> _cache = new();
    private readonly DllCanUnloadNow _CanUnloadNow; // TODO: Eventually periodically call
    private readonly DllGetActivationFactory _GetActivationFactory;

    private readonly string _fileName;
    private readonly IntPtr _moduleHandle;

    private DllModule(string fileName)
    {
#if WPF_XPLAT
        throw new PlatformNotSupportedException($"WinRT module '{fileName}' is not supported under WPF_XPLAT.");
#else
        _fileName = fileName;

        // Explicitly look for module in the same directory as this one, and
        // use altered search path to ensure any dependencies in the same directory are found.
        _moduleHandle =
 Platform.LoadLibraryExW(System.IO.Path.Combine(_currentModuleDirectory, fileName), IntPtr.Zero, /* LOAD_WITH_ALTERED_SEARCH_PATH */ 8);
#if !NETSTANDARD2_0 && !NETCOREAPP2_0
        if (_moduleHandle == IntPtr.Zero)
        {
            try 
	            {	        
                // Allow runtime to find module in RID-specific relative subfolder
                _moduleHandle = NativeLibrary.Load(fileName, Assembly.GetExecutingAssembly(), null);
	            }
            catch (Exception) { }
        }
#endif
        if (_moduleHandle == IntPtr.Zero)
        {
            Marshal.ThrowExceptionForHR(Marshal.GetHRForLastWin32Error());
        }

        _GetActivationFactory = Platform.GetProcAddress<DllGetActivationFactory>(_moduleHandle);

        var canUnloadNow = Platform.GetProcAddress(_moduleHandle, "DllCanUnloadNow");
        if (canUnloadNow != IntPtr.Zero)
        {
            _CanUnloadNow = Marshal.GetDelegateForFunctionPointer<DllCanUnloadNow>(canUnloadNow);
        }
#endif
    }

    public static DllModule Load(string fileName)
    {
        lock (_cache)
        {
            if (!_cache.TryGetValue(fileName, out var module))
            {
                module = new DllModule(fileName);
                _cache[fileName] = module;
            }

            return module;
        }
    }

    public (ObjectReference<IActivationFactoryVftbl> obj, int hr) GetActivationFactory(string runtimeClassId)
    {
        var hstrRuntimeClassId = MarshalString.CreateMarshaler(runtimeClassId);
        var hr = _GetActivationFactory(MarshalString.GetAbi(hstrRuntimeClassId), out var instancePtr);
        return (hr == 0 ? ObjectReference<IActivationFactoryVftbl>.Attach(ref instancePtr) : null, hr);
    }

    ~DllModule()
    {
        Debug.Assert(_CanUnloadNow == null || _CanUnloadNow() == 0); // S_OK
        lock (_cache)
        {
            _cache.Remove(_fileName);
        }

        if (_moduleHandle != IntPtr.Zero && !Platform.FreeLibrary(_moduleHandle))
            Marshal.ThrowExceptionForHR(Marshal.GetHRForLastWin32Error());
    }
}

internal class WeakLazy<T> where T : class, new()
{
    private readonly WeakReference<T> _instance = new(null);

    public T Value
    {
        get
        {
            lock (_instance)
            {
                if (!_instance.TryGetTarget(out var value))
                {
                    value = new T();
                    _instance.SetTarget(value);
                }

                return value;
            }
        }
    }
}

internal class WinrtModule
{
    private static readonly Lazy<WinrtModule> _instance = new();
    private readonly IntPtr _mtaCookie;

    public unsafe WinrtModule()
    {
        IntPtr mtaCookie;
        Marshal.ThrowExceptionForHR(Platform.CoIncrementMTAUsage(&mtaCookie));
        _mtaCookie = mtaCookie;
    }

    public static WinrtModule Instance => _instance.Value;

    public static unsafe (ObjectReference<IActivationFactoryVftbl> obj, int hr) GetActivationFactory(
        string runtimeClassId)
    {
        var module = Instance; // Ensure COM is initialized
        var iid = typeof(IActivationFactoryVftbl).GUID;
        IntPtr instancePtr;
        var hstrRuntimeClassId = MarshalString.CreateMarshaler(runtimeClassId);
        var hr = Platform.RoGetActivationFactory(MarshalString.GetAbi(hstrRuntimeClassId), ref iid, &instancePtr);
        return (hr == 0 ? ObjectReference<IActivationFactoryVftbl>.Attach(ref instancePtr) : null, hr);
    }

    ~WinrtModule()
    {
        Marshal.ThrowExceptionForHR(Platform.CoDecrementMTAUsage(_mtaCookie));
    }
}

internal class BaseActivationFactory
{
    private readonly ObjectReference<IActivationFactoryVftbl> _IActivationFactory;

    public BaseActivationFactory(string typeNamespace, string typeFullName)
    {
        var runtimeClassId = TypeExtensions.RemoveNamespacePrefix(typeFullName);

        // Prefer the RoGetActivationFactory HRESULT failure over the LoadLibrary/etc. failure
        int hr;
        (_IActivationFactory, hr) = WinrtModule.GetActivationFactory(runtimeClassId);
        if (_IActivationFactory != null) return;

        var moduleName = typeNamespace;
        while (true)
        {
            try
            {
                (_IActivationFactory, _) = DllModule.Load($"{moduleName}.dll").GetActivationFactory(runtimeClassId);
                if (_IActivationFactory != null) return;
            }
            catch (Exception)
            {
            }

            var lastSegment = moduleName.LastIndexOf('.');
            if (lastSegment <= 0) Marshal.ThrowExceptionForHR(hr);
            moduleName = moduleName[..lastSegment];
        }
    }

    public ObjectReference<I> _ActivateInstance<I>()
    {
        Marshal.ThrowExceptionForHR(
            _IActivationFactory.Vftbl.ActivateInstance(_IActivationFactory.ThisPtr, out var instancePtr));
        try
        {
            return ComWrappersSupport.GetObjectReferenceForInterface(instancePtr).As<I>();
        }
        finally
        {
            MarshalInspectable.DisposeAbi(instancePtr);
        }
    }

    public ObjectReference<I> _As<I>()
    {
        return _IActivationFactory.As<I>();
    }
}

internal class ActivationFactory<T> : BaseActivationFactory
{
    private static readonly WeakLazy<ActivationFactory<T>> _factory = new();

    public ActivationFactory() : base(typeof(T).Namespace, typeof(T).FullName)
    {
    }

    public static ObjectReference<I> As<I>()
    {
        return _factory.Value._As<I>();
    }

    public static ObjectReference<I> ActivateInstance<I>()
    {
        return _factory.Value._ActivateInstance<I>();
    }
}