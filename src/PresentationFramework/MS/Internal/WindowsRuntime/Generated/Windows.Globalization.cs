// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using MS.Internal.WindowsRuntime.Windows.Globalization;
using WinRT;
using WinRT.Interop;

#pragma warning disable 0169 // warning CS0169: The field '...' is never used
#pragma warning disable 0649 // warning CS0169: Field '...' is never assigned to

namespace MS.Internal.WindowsRuntime
{
    namespace Windows.Globalization
    {
        [WindowsRuntimeType]
        [Guid("EA79A752-F7C2-4265-B1BD-C4DEC4E4F080")]
        internal interface ILanguage
        {
            string DisplayName { get; }
            string LanguageTag { get; }
            string NativeName { get; }
            string Script { get; }
        }

        [WindowsRuntimeType]
        [Guid("6A47E5B5-D94D-4886-A404-A5A5B9D5B494")]
        internal interface ILanguage2
        {
            LanguageLayoutDirection LayoutDirection { get; }
        }

        [WindowsRuntimeType]
        [Guid("7D7DAF45-368D-4364-852B-DEC927037B85")]
        internal interface ILanguageExtensionSubtags
        {
            IReadOnlyList<string> GetExtensionSubtags(string singleton);
        }

        [WindowsRuntimeType]
        [Guid("9B0252AC-0C27-44F8-B792-9793FB66C63E")]
        internal interface ILanguageFactory
        {
            Language CreateLanguage(string languageTag);
        }

        [WindowsRuntimeType]
        [Guid("B23CD557-0865-46D4-89B8-D59BE8990F0D")]
        internal interface ILanguageStatics
        {
            string CurrentInputMethodLanguageTag { get; }
            bool IsWellFormed(string languageTag);
        }

        [WindowsRuntimeType]
        [Guid("30199F6E-914B-4B2A-9D6E-E3B0E27DBE4F")]
        internal interface ILanguageStatics2
        {
            bool TrySetInputMethodLanguageTag(string languageTag);
        }

        [WindowsRuntimeType]
        [ProjectedRuntimeClass(nameof(_default))]
        internal sealed unsafe class Language : ICustomQueryInterface, IEquatable<Language>
        {
            private readonly Lazy<ABI.Windows.Globalization.ILanguage> _defaultLazy;

            private readonly IObjectReference _inner = null;

            public Language(string languageTag) : this(((Func<ABI.Windows.Globalization.ILanguage>)(() =>
            {
                var ptr = _ILanguageFactory.Instance.CreateLanguage(languageTag);
                try
                {
                    return new ABI.Windows.Globalization.ILanguage(
                        ComWrappersSupport.GetObjectReferenceForInterface(ptr));
                }
                finally
                {
                    MarshalInspectable.DisposeAbi(ptr);
                }
            }))())
            {
                ComWrappersSupport.RegisterObjectForInterface(this, ThisPtr);
            }

            public Language(ABI.Windows.Globalization.ILanguage ifc)
            {
                _defaultLazy = new Lazy<ABI.Windows.Globalization.ILanguage>(() => ifc);
            }

            public IntPtr ThisPtr => _default.ThisPtr;

            private ABI.Windows.Globalization.ILanguage _default => _defaultLazy.Value;

            public static string CurrentInputMethodLanguageTag =>
                _ILanguageStatics.Instance.CurrentInputMethodLanguageTag;

            public string DisplayName => _default.DisplayName;

            public string LanguageTag => _default.LanguageTag;

            public LanguageLayoutDirection LayoutDirection =>
                AsInternal(new InterfaceTag<ILanguage2>()).LayoutDirection;

            public string NativeName => _default.NativeName;

            public string Script => _default.Script;

            CustomQueryInterfaceResult ICustomQueryInterface.GetInterface(ref Guid iid, out IntPtr ppv)
            {
                ppv = IntPtr.Zero;
                if (IsOverridableInterface(iid) || typeof(IInspectable).GUID == iid)
                    return CustomQueryInterfaceResult.NotHandled;

                if (GetReferenceForQI().TryAs(iid, out ObjectReference<IUnknownVftbl> objRef) >= 0)
                    using (objRef)
                    {
                        ppv = objRef.GetRef();
                        return CustomQueryInterfaceResult.Handled;
                    }

                return CustomQueryInterfaceResult.NotHandled;
            }

            public bool Equals(Language other)
            {
                return this == other;
            }

            public static bool IsWellFormed(string languageTag)
            {
                return _ILanguageStatics.Instance.IsWellFormed(languageTag);
            }

            public static bool TrySetInputMethodLanguageTag(string languageTag)
            {
                return _ILanguageStatics2.Instance.TrySetInputMethodLanguageTag(languageTag);
            }

            public static Language FromAbi(IntPtr thisPtr)
            {
                if (thisPtr == IntPtr.Zero) return null;
                var obj = MarshalInspectable.FromAbi(thisPtr);
                return obj is Language ? (Language)obj : new Language((ABI.Windows.Globalization.ILanguage)obj);
            }

            public static bool operator ==(Language x, Language y)
            {
                return (x?.ThisPtr ?? IntPtr.Zero) == (y?.ThisPtr ?? IntPtr.Zero);
            }

            public static bool operator !=(Language x, Language y)
            {
                return !(x == y);
            }

            public override bool Equals(object obj)
            {
                return obj is Language that && this == that;
            }

            public override int GetHashCode()
            {
                return ThisPtr.GetHashCode();
            }

            private IObjectReference GetDefaultReference<T>()
            {
                return _default.AsInterface<T>();
            }

            private IObjectReference GetReferenceForQI()
            {
                return _inner ?? _default.ObjRef;
            }

            private ILanguage AsInternal(InterfaceTag<ILanguage> _)
            {
                return _default;
            }

            private ILanguageExtensionSubtags AsInternal(InterfaceTag<ILanguageExtensionSubtags> _)
            {
                return new ABI.Windows.Globalization.ILanguageExtensionSubtags(
                    GetReferenceForQI());
            }

            public IReadOnlyList<string> GetExtensionSubtags(string singleton)
            {
                return AsInternal(new InterfaceTag<ILanguageExtensionSubtags>()).GetExtensionSubtags(singleton);
            }

            private ILanguage2 AsInternal(InterfaceTag<ILanguage2> _)
            {
                return new ABI.Windows.Globalization.ILanguage2(GetReferenceForQI());
            }

            private bool IsOverridableInterface(Guid iid)
            {
                return false;
            }

            internal unsafe class _ILanguageFactory : ABI.Windows.Globalization.ILanguageFactory
            {
                private static readonly WeakLazy<_ILanguageFactory> _instance = new();

                public _ILanguageFactory() : base(ActivationFactory<Language>.As<Vftbl>())
                {
                }

                public static _ILanguageFactory Instance => _instance.Value;

                public new IntPtr CreateLanguage(string languageTag)
                {
                    MarshalString __languageTag = default;
                    IntPtr __retval = default;
                    try
                    {
                        __languageTag = MarshalString.CreateMarshaler(languageTag);
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.CreateLanguage_0(ThisPtr,
                            MarshalString.GetAbi(__languageTag), out __retval));
                        return __retval;
                    }
                    finally
                    {
                        MarshalString.DisposeMarshaler(__languageTag);
                    }
                }
            }

            internal unsafe class _ILanguageStatics : ABI.Windows.Globalization.ILanguageStatics
            {
                private static readonly WeakLazy<_ILanguageStatics> _instance = new();

                public _ILanguageStatics() : base(
                    new BaseActivationFactory("Windows.Globalization", "Windows.Globalization.Language")._As<Vftbl>())
                {
                }

                public static ILanguageStatics Instance => _instance.Value;
            }

            internal unsafe class _ILanguageStatics2 : ABI.Windows.Globalization.ILanguageStatics2
            {
                private static readonly WeakLazy<_ILanguageStatics2> _instance = new();

                public _ILanguageStatics2() : base(
                    new BaseActivationFactory("Windows.Globalization", "Windows.Globalization.Language")._As<Vftbl>())
                {
                }

                public static ILanguageStatics2 Instance => _instance.Value;
            }

            private unsafe struct InterfaceTag<I>
            {
            };
        }

        [WindowsRuntimeType]
        internal enum LanguageLayoutDirection
        {
            Ltr = unchecked(0),
            Rtl = unchecked(0x1),
            TtbLtr = unchecked(0x2),
            TtbRtl = unchecked(0x3)
        }
    }

    namespace ABI.Windows.Globalization
    {
        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("EA79A752-F7C2-4265-B1BD-C4DEC4E4F080")]
        internal unsafe class ILanguage : WindowsRuntime.Windows.Globalization.ILanguage
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public ILanguage(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public ILanguage(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public string DisplayName
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_DisplayName_1(ThisPtr, out __retval));
                        return MarshalString.FromAbi(__retval);
                    }
                    finally
                    {
                        MarshalString.DisposeAbi(__retval);
                    }
                }
            }

            public string LanguageTag
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_LanguageTag_0(ThisPtr, out __retval));
                        return MarshalString.FromAbi(__retval);
                    }
                    finally
                    {
                        MarshalString.DisposeAbi(__retval);
                    }
                }
            }

            public string NativeName
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_NativeName_2(ThisPtr, out __retval));
                        return MarshalString.FromAbi(__retval);
                    }
                    finally
                    {
                        MarshalString.DisposeAbi(__retval);
                    }
                }
            }

            public string Script
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_Script_3(ThisPtr, out __retval));
                        return MarshalString.FromAbi(__retval);
                    }
                    finally
                    {
                        MarshalString.DisposeAbi(__retval);
                    }
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator ILanguage(IObjectReference obj)
            {
                return obj != null ? new ILanguage(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("EA79A752-F7C2-4265-B1BD-C4DEC4E4F080")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public _get_PropertyAsString get_LanguageTag_0;
                public _get_PropertyAsString get_DisplayName_1;
                public _get_PropertyAsString get_NativeName_2;
                public _get_PropertyAsString get_Script_3;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        get_LanguageTag_0 = Do_Abi_get_LanguageTag_0,
                        get_DisplayName_1 = Do_Abi_get_DisplayName_1,
                        get_NativeName_2 = Do_Abi_get_NativeName_2,
                        get_Script_3 = Do_Abi_get_Script_3
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 4);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_get_DisplayName_1(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport.FindObject<WindowsRuntime.Windows.Globalization.ILanguage>(thisPtr)
                            .DisplayName;
                        value = MarshalString.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_LanguageTag_0(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport.FindObject<WindowsRuntime.Windows.Globalization.ILanguage>(thisPtr)
                            .LanguageTag;
                        value = MarshalString.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_NativeName_2(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport.FindObject<WindowsRuntime.Windows.Globalization.ILanguage>(thisPtr)
                            .NativeName;
                        value = MarshalString.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_Script_3(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport.FindObject<WindowsRuntime.Windows.Globalization.ILanguage>(thisPtr)
                            .Script;
                        value = MarshalString.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }
            }
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("6A47E5B5-D94D-4886-A404-A5A5B9D5B494")]
        internal unsafe class ILanguage2 : WindowsRuntime.Windows.Globalization.ILanguage2
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public ILanguage2(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public ILanguage2(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public LanguageLayoutDirection LayoutDirection
            {
                get
                {
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_LayoutDirection_0(ThisPtr, out var __retval));
                    return __retval;
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator ILanguage2(IObjectReference obj)
            {
                return obj != null ? new ILanguage2(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("6A47E5B5-D94D-4886-A404-A5A5B9D5B494")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public ILanguage2_Delegates.get_LayoutDirection_0 get_LayoutDirection_0;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        get_LayoutDirection_0 = Do_Abi_get_LayoutDirection_0
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 1);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_get_LayoutDirection_0(IntPtr thisPtr, out LanguageLayoutDirection value)
                {
                    LanguageLayoutDirection __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Globalization.ILanguage2>(thisPtr).LayoutDirection;
                        value = __value;
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }
            }
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal static unsafe class ILanguage2_Delegates
        {
            public delegate int get_LayoutDirection_0(IntPtr thisPtr, out LanguageLayoutDirection value);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("7D7DAF45-368D-4364-852B-DEC927037B85")]
        internal unsafe class ILanguageExtensionSubtags : WindowsRuntime.Windows.Globalization.ILanguageExtensionSubtags
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public ILanguageExtensionSubtags(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public ILanguageExtensionSubtags(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public IReadOnlyList<string> GetExtensionSubtags(string singleton)
            {
                MarshalString __singleton = default;
                IntPtr __retval = default;
                try
                {
                    __singleton = MarshalString.CreateMarshaler(singleton);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.GetExtensionSubtags_0(ThisPtr,
                        MarshalString.GetAbi(__singleton), out __retval));
                    return System.Collections.Generic.IReadOnlyList<string>.FromAbi(__retval);
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__singleton);
                    System.Collections.Generic.IReadOnlyList<string>.DisposeAbi(__retval);
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator ILanguageExtensionSubtags(IObjectReference obj)
            {
                return obj != null ? new ILanguageExtensionSubtags(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("7D7DAF45-368D-4364-852B-DEC927037B85")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public ILanguageExtensionSubtags_Delegates.GetExtensionSubtags_0 GetExtensionSubtags_0;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        GetExtensionSubtags_0 = Do_Abi_GetExtensionSubtags_0
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 1);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_GetExtensionSubtags_0(IntPtr thisPtr, IntPtr singleton, out IntPtr value)
                {
                    IReadOnlyList<string> __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Globalization.ILanguageExtensionSubtags>(thisPtr)
                            .GetExtensionSubtags(MarshalString.FromAbi(singleton));
                        value = System.Collections.Generic.IReadOnlyList<string>.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }
            }
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal static unsafe class ILanguageExtensionSubtags_Delegates
        {
            public delegate int GetExtensionSubtags_0(IntPtr thisPtr, IntPtr singleton, out IntPtr value);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("9B0252AC-0C27-44F8-B792-9793FB66C63E")]
        internal unsafe class ILanguageFactory : WindowsRuntime.Windows.Globalization.ILanguageFactory
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public ILanguageFactory(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public ILanguageFactory(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public WindowsRuntime.Windows.Globalization.Language CreateLanguage(string languageTag)
            {
                MarshalString __languageTag = default;
                IntPtr __retval = default;
                try
                {
                    __languageTag = MarshalString.CreateMarshaler(languageTag);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.CreateLanguage_0(ThisPtr,
                        MarshalString.GetAbi(__languageTag), out __retval));
                    return Language.FromAbi(__retval);
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__languageTag);
                    Language.DisposeAbi(__retval);
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator ILanguageFactory(IObjectReference obj)
            {
                return obj != null ? new ILanguageFactory(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("9B0252AC-0C27-44F8-B792-9793FB66C63E")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public ILanguageFactory_Delegates.CreateLanguage_0 CreateLanguage_0;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        CreateLanguage_0 = Do_Abi_CreateLanguage_0
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 1);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_CreateLanguage_0(IntPtr thisPtr, IntPtr languageTag, out IntPtr result)
                {
                    WindowsRuntime.Windows.Globalization.Language __result = default;

                    result = default;

                    try
                    {
                        __result = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Globalization.ILanguageFactory>(thisPtr)
                            .CreateLanguage(MarshalString.FromAbi(languageTag));
                        result = Language.FromManaged(__result);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }
            }
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal static unsafe class ILanguageFactory_Delegates
        {
            public delegate int CreateLanguage_0(IntPtr thisPtr, IntPtr languageTag, out IntPtr result);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("B23CD557-0865-46D4-89B8-D59BE8990F0D")]
        internal unsafe class ILanguageStatics : WindowsRuntime.Windows.Globalization.ILanguageStatics
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public ILanguageStatics(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public ILanguageStatics(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public bool IsWellFormed(string languageTag)
            {
                MarshalString __languageTag = default;
                byte __retval = default;
                try
                {
                    __languageTag = MarshalString.CreateMarshaler(languageTag);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsWellFormed_0(ThisPtr,
                        MarshalString.GetAbi(__languageTag), out __retval));
                    return __retval != 0;
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__languageTag);
                }
            }

            public string CurrentInputMethodLanguageTag
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(
                            _obj.Vftbl.get_CurrentInputMethodLanguageTag_1(ThisPtr, out __retval));
                        return MarshalString.FromAbi(__retval);
                    }
                    finally
                    {
                        MarshalString.DisposeAbi(__retval);
                    }
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator ILanguageStatics(IObjectReference obj)
            {
                return obj != null ? new ILanguageStatics(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("B23CD557-0865-46D4-89B8-D59BE8990F0D")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public ILanguageStatics_Delegates.IsWellFormed_0 IsWellFormed_0;
                public _get_PropertyAsString get_CurrentInputMethodLanguageTag_1;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        IsWellFormed_0 = Do_Abi_IsWellFormed_0,
                        get_CurrentInputMethodLanguageTag_1 = Do_Abi_get_CurrentInputMethodLanguageTag_1
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 2);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_IsWellFormed_0(IntPtr thisPtr, IntPtr languageTag, out byte result)
                {
                    bool __result = default;

                    result = default;

                    try
                    {
                        __result = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Globalization.ILanguageStatics>(thisPtr)
                            .IsWellFormed(MarshalString.FromAbi(languageTag));
                        result = (byte)(__result ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_CurrentInputMethodLanguageTag_1(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Globalization.ILanguageStatics>(thisPtr)
                            .CurrentInputMethodLanguageTag;
                        value = MarshalString.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }
            }
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal static unsafe class ILanguageStatics_Delegates
        {
            public delegate int IsWellFormed_0(IntPtr thisPtr, IntPtr languageTag, out byte result);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("30199F6E-914B-4B2A-9D6E-E3B0E27DBE4F")]
        internal unsafe class ILanguageStatics2 : WindowsRuntime.Windows.Globalization.ILanguageStatics2
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public ILanguageStatics2(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public ILanguageStatics2(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public bool TrySetInputMethodLanguageTag(string languageTag)
            {
                MarshalString __languageTag = default;
                byte __retval = default;
                try
                {
                    __languageTag = MarshalString.CreateMarshaler(languageTag);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.TrySetInputMethodLanguageTag_0(ThisPtr,
                        MarshalString.GetAbi(__languageTag), out __retval));
                    return __retval != 0;
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__languageTag);
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator ILanguageStatics2(IObjectReference obj)
            {
                return obj != null ? new ILanguageStatics2(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("30199F6E-914B-4B2A-9D6E-E3B0E27DBE4F")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public ILanguageStatics2_Delegates.TrySetInputMethodLanguageTag_0 TrySetInputMethodLanguageTag_0;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        TrySetInputMethodLanguageTag_0 = Do_Abi_TrySetInputMethodLanguageTag_0
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 1);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_TrySetInputMethodLanguageTag_0(IntPtr thisPtr, IntPtr languageTag,
                    out byte result)
                {
                    bool __result = default;

                    result = default;

                    try
                    {
                        __result = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Globalization.ILanguageStatics2>(thisPtr)
                            .TrySetInputMethodLanguageTag(MarshalString.FromAbi(languageTag));
                        result = (byte)(__result ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }
            }
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal static unsafe class ILanguageStatics2_Delegates
        {
            public delegate int TrySetInputMethodLanguageTag_0(IntPtr thisPtr, IntPtr languageTag, out byte result);
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal unsafe struct Language
        {
            public static IObjectReference CreateMarshaler(WindowsRuntime.Windows.Globalization.Language obj)
            {
                return obj is null ? null : MarshalInspectable.CreateMarshaler(obj).As<ILanguage.Vftbl>();
            }

            public static IntPtr GetAbi(IObjectReference value)
            {
                return value is null ? IntPtr.Zero : MarshalInterfaceHelper<object>.GetAbi(value);
            }

            public static WindowsRuntime.Windows.Globalization.Language FromAbi(IntPtr thisPtr)
            {
                return WindowsRuntime.Windows.Globalization.Language.FromAbi(thisPtr);
            }

            public static IntPtr FromManaged(WindowsRuntime.Windows.Globalization.Language obj)
            {
                return obj is null ? IntPtr.Zero : CreateMarshaler(obj).GetRef();
            }

            public static MarshalInterfaceHelper<WindowsRuntime.Windows.Globalization.Language>.MarshalerArray
                CreateMarshalerArray(WindowsRuntime.Windows.Globalization.Language[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Globalization.Language>
                    .CreateMarshalerArray(array, o => CreateMarshaler(o));
            }

            public static (int length, IntPtr data) GetAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Globalization.Language>
                    .GetAbiArray(box);
            }

            public static WindowsRuntime.Windows.Globalization.Language[] FromAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Globalization.Language>
                    .FromAbiArray(box, FromAbi);
            }

            public static (int length, IntPtr data) FromManagedArray(
                WindowsRuntime.Windows.Globalization.Language[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Globalization.Language>
                    .FromManagedArray(array, o => FromManaged(o));
            }

            public static void DisposeMarshaler(IObjectReference value)
            {
                MarshalInspectable.DisposeMarshaler(value);
            }

            public static void DisposeMarshalerArray(
                MarshalInterfaceHelper<WindowsRuntime.Windows.Globalization.Language>.MarshalerArray array)
            {
                MarshalInterfaceHelper<WindowsRuntime.Windows.Globalization.Language>
                    .DisposeMarshalerArray(array);
            }

            public static void DisposeAbi(IntPtr abi)
            {
                MarshalInspectable.DisposeAbi(abi);
            }

            public static void DisposeAbiArray(object box)
            {
                MarshalInspectable.DisposeAbiArray(box);
            }
        }
    }
}