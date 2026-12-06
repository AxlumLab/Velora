// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MS.Internal.WindowsRuntime.ABI.Windows.Data.Text;
using WinRT.Interop;
using static System.Runtime.InteropServices.ComWrappers;
using WordSegment = MS.Internal.WindowsRuntime.Windows.Data.Text.WordSegment;

namespace WinRT;

internal static partial class ComWrappersSupport
{
    public static readonly ConditionalWeakTable<object, InspectableInfo> InspectableInfoTable = new();

    private static ComWrappers ComWrappers { get; } = new WpfWinRTComWrappers();

    public static IUnknownVftbl IUnknownVftbl { get; private set; }

    public static InspectableInfo GetInspectableInfo(IntPtr pThis)
    {
        var _this = FindObject<object>(pThis);
        return InspectableInfoTable.GetValue(_this, o => PregenerateNativeTypeInformation(o).inspectableInfo);
    }

    public static object CreateRcwForComObject(IntPtr ptr)
    {
        return ComWrappers.GetOrCreateObjectForComInstance(ptr, CreateObjectFlags.TrackerObject);
    }

    public static void RegisterObjectForInterface(object obj, IntPtr thisPtr)
    {
        TryRegisterObjectForInterface(obj, thisPtr);
    }

    public static object TryRegisterObjectForInterface(object obj, IntPtr thisPtr)
    {
        return ComWrappers.GetOrRegisterObjectForComInstance(thisPtr, CreateObjectFlags.TrackerObject, obj);
    }

    public static IObjectReference CreateCCWForObject(object obj)
    {
        var ccw = ComWrappers.GetOrCreateComInterfaceForObject(obj, CreateComInterfaceFlags.TrackerSupport);
        return ObjectReference<IUnknownVftbl>.Attach(ref ccw);
    }

    public static unsafe T FindObject<T>(IntPtr ptr)
        where T : class
    {
        return ComInterfaceDispatch.GetInstance<T>((ComInterfaceDispatch*)ptr);
    }

    private static T FindDelegate<T>(IntPtr thisPtr)
        where T : class, Delegate
    {
        return FindObject<T>(thisPtr);
    }

    public static IntPtr AllocateVtableMemory(Type vtableType, int size)
    {
        return RuntimeHelpers.AllocateTypeAssociatedMemory(vtableType, size);
    }

    static partial void PlatformSpecificInitialize()
    {
        IUnknownVftbl = WpfWinRTComWrappers.IUnknownVftbl;
    }
}

internal class WpfWinRTComWrappers : ComWrappers
{
    private static readonly ConditionalWeakTable<object, VtableEntriesCleanupScout> ComInterfaceEntryCleanupTable =
        new();

    static WpfWinRTComWrappers()
    {
        GetIUnknownImpl(out var qi, out var addRef, out var release);
        IUnknownVftbl = new IUnknownVftbl
        {
            QueryInterface = Marshal.GetDelegateForFunctionPointer<IUnknownVftbl._QueryInterface>(qi),
            AddRef = Marshal.GetDelegateForFunctionPointer<IUnknownVftbl._AddRef>(addRef),
            Release = Marshal.GetDelegateForFunctionPointer<IUnknownVftbl._Release>(release)
        };
    }

    public static IUnknownVftbl IUnknownVftbl { get; }

    protected override unsafe ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags,
        out int count)
    {
        var entries = ComWrappersSupport.GetInterfaceTableEntries(obj);

        if (flags.HasFlag(CreateComInterfaceFlags.CallerDefinedIUnknown))
            entries.Add(new ComInterfaceEntry
            {
                IID = typeof(IUnknownVftbl).GUID,
                Vtable = IUnknownVftbl.AbiToProjectionVftblPtr
            });

        entries.Add(new ComInterfaceEntry
        {
            IID = typeof(IInspectable).GUID,
            Vtable = IInspectable.Vftbl.AbiToProjectionVftablePtr
        });

        count = entries.Count;
        var nativeEntries = (ComInterfaceEntry*)Marshal.AllocCoTaskMem(sizeof(ComInterfaceEntry) * count);

        for (var i = 0; i < count; i++) nativeEntries[i] = entries[i];

        ComInterfaceEntryCleanupTable.Add(obj, new VtableEntriesCleanupScout(nativeEntries));

        return nativeEntries;
    }

    protected override object CreateObject(IntPtr externalComObject, CreateObjectFlags flags)
    {
        var objRef = ComWrappersSupport.GetObjectReferenceForInterface(externalComObject);

        if (objRef.TryAs<IInspectable.Vftbl>(out var inspectableRef) == 0)
        {
            IInspectable inspectable = new(inspectableRef);

            var runtimeClassName = inspectable.GetRuntimeClassName(true);

            return runtimeClassName switch
            {
                "Windows.Data.Text.WordSegment" => new WordSegment(new IWordSegment(objRef)),
                _ => inspectable
            };
        }

        // If the external COM object isn't IInspectable, we can't handle it.
        // If we're registered globally, we want to let the runtime fall back for IUnknown and IDispatch support.
        // Return null so the runtime can fall back gracefully in IUnknown and IDispatch scenarios.
        return null;
    }

    protected override void ReleaseObjects(IEnumerable objects)
    {
        foreach (var obj in objects)
            if (ComWrappersSupport.TryUnwrapObject(obj, out var objRef))
                objRef.Dispose();
            else
                throw new InvalidOperationException(
                    "Cannot release objects that are not runtime wrappers of native WinRT objects.");
    }

    private unsafe class VtableEntriesCleanupScout
    {
        private readonly ComInterfaceEntry* _data;

        public VtableEntriesCleanupScout(ComInterfaceEntry* data)
        {
            _data = data;
        }

        ~VtableEntriesCleanupScout()
        {
            Marshal.FreeCoTaskMem((IntPtr)_data);
        }
    }
}