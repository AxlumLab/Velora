// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using MS.Internal.WindowsRuntime.Windows.Data.Text;
using WinRT;
using WinRT.Interop;

#pragma warning disable 0169 // warning CS0169: The field '...' is never used
#pragma warning disable 0649 // warning CS0169: Field '...' is never assigned to

namespace MS.Internal.WindowsRuntime
{
    namespace Windows.Data.Text
    {
        [WindowsRuntimeType]
        internal enum AlternateNormalizationFormat
        {
            NotNormalized = unchecked(0),
            Number = unchecked(0x1),
            Currency = unchecked(0x3),
            Date = unchecked(0x4),
            Time = unchecked(0x5)
        }

        [WindowsRuntimeType]
        [ProjectedRuntimeClass(nameof(_default))]
        internal sealed unsafe class AlternateWordForm : ICustomQueryInterface, IEquatable<AlternateWordForm>
        {
            private readonly Lazy<ABI.Windows.Data.Text.IAlternateWordForm> _defaultLazy;

            private readonly IObjectReference _inner = null;

            public AlternateWordForm(ABI.Windows.Data.Text.IAlternateWordForm ifc)
            {
                _defaultLazy = new Lazy<ABI.Windows.Data.Text.IAlternateWordForm>(() => ifc);
            }

            public IntPtr ThisPtr => _default.ThisPtr;

            private ABI.Windows.Data.Text.IAlternateWordForm _default => _defaultLazy.Value;

            public string AlternateText => _default.AlternateText;

            public AlternateNormalizationFormat NormalizationFormat => _default.NormalizationFormat;

            public TextSegment SourceTextSegment => _default.SourceTextSegment;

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

            public bool Equals(AlternateWordForm other)
            {
                return this == other;
            }

            public static AlternateWordForm FromAbi(IntPtr thisPtr)
            {
                if (thisPtr == IntPtr.Zero) return null;
                var obj = MarshalInspectable.FromAbi(thisPtr);
                return obj is AlternateWordForm
                    ? (AlternateWordForm)obj
                    : new AlternateWordForm((ABI.Windows.Data.Text.IAlternateWordForm)obj);
            }

            public static bool operator ==(AlternateWordForm x, AlternateWordForm y)
            {
                return (x?.ThisPtr ?? IntPtr.Zero) == (y?.ThisPtr ?? IntPtr.Zero);
            }

            public static bool operator !=(AlternateWordForm x, AlternateWordForm y)
            {
                return !(x == y);
            }

            public override bool Equals(object obj)
            {
                return obj is AlternateWordForm that && this == that;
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

            private IAlternateWordForm AsInternal(InterfaceTag<IAlternateWordForm> _)
            {
                return _default;
            }

            private bool IsOverridableInterface(Guid iid)
            {
                return false;
            }

            private unsafe struct InterfaceTag<I>
            {
            };
        }

        [WindowsRuntimeType]
        [Guid("47396C1E-51B9-4207-9146-248E636A1D1D")]
        internal interface IAlternateWordForm
        {
            string AlternateText { get; }
            AlternateNormalizationFormat NormalizationFormat { get; }
            TextSegment SourceTextSegment { get; }
        }

        [WindowsRuntimeType]
        [Guid("97909E87-9291-4F91-B6C8-B6E359D7A7FB")]
        internal interface IUnicodeCharactersStatics
        {
            uint GetCodepointFromSurrogatePair(uint highSurrogate, uint lowSurrogate);
            void GetSurrogatePairFromCodepoint(uint codepoint, out char highSurrogate, out char lowSurrogate);
            bool IsHighSurrogate(uint codepoint);
            bool IsLowSurrogate(uint codepoint);
            bool IsSupplementary(uint codepoint);
            bool IsNoncharacter(uint codepoint);
            bool IsWhitespace(uint codepoint);
            bool IsAlphabetic(uint codepoint);
            bool IsCased(uint codepoint);
            bool IsUppercase(uint codepoint);
            bool IsLowercase(uint codepoint);
            bool IsIdStart(uint codepoint);
            bool IsIdContinue(uint codepoint);
            bool IsGraphemeBase(uint codepoint);
            bool IsGraphemeExtend(uint codepoint);
            UnicodeNumericType GetNumericType(uint codepoint);
            UnicodeGeneralCategory GetGeneralCategory(uint codepoint);
        }

        [WindowsRuntimeType]
        [Guid("D2D4BA6D-987C-4CC0-B6BD-D49A11B38F9A")]
        internal interface IWordSegment
        {
            IReadOnlyList<AlternateWordForm> AlternateForms { get; }
            TextSegment SourceTextSegment { get; }
            string Text { get; }
        }

        [WindowsRuntimeType]
        [Guid("86B4D4D1-B2FE-4E34-A81D-66640300454F")]
        internal interface IWordsSegmenter
        {
            string ResolvedLanguage { get; }
            WordSegment GetTokenAt(string text, uint startIndex);
            IReadOnlyList<WordSegment> GetTokens(string text);
            void Tokenize(string text, uint startIndex, WordSegmentsTokenizingHandler handler);
        }

        [WindowsRuntimeType]
        [Guid("E6977274-FC35-455C-8BFB-6D7F4653CA97")]
        internal interface IWordsSegmenterFactory
        {
            WordsSegmenter CreateWithLanguage(string language);
        }

        [WindowsRuntimeType]
        internal unsafe struct TextSegment : IEquatable<TextSegment>
        {
            public uint StartPosition;
            public uint Length;

            public TextSegment(uint _StartPosition, uint _Length)
            {
                StartPosition = _StartPosition;
                Length = _Length;
            }

            public static bool operator ==(TextSegment x, TextSegment y)
            {
                return x.StartPosition == y.StartPosition && x.Length == y.Length;
            }

            public static bool operator !=(TextSegment x, TextSegment y)
            {
                return !(x == y);
            }

            public bool Equals(TextSegment other)
            {
                return this == other;
            }

            public override bool Equals(object obj)
            {
                return obj is TextSegment that && this == that;
            }

            public override int GetHashCode()
            {
                return StartPosition.GetHashCode() ^ Length.GetHashCode();
            }
        }

        internal static unsafe class UnicodeCharacters
        {
            public static uint GetCodepointFromSurrogatePair(uint highSurrogate, uint lowSurrogate)
            {
                return _IUnicodeCharactersStatics.Instance.GetCodepointFromSurrogatePair(highSurrogate, lowSurrogate);
            }

            public static void GetSurrogatePairFromCodepoint(uint codepoint, out char highSurrogate,
                out char lowSurrogate)
            {
                _IUnicodeCharactersStatics.Instance.GetSurrogatePairFromCodepoint(codepoint, out highSurrogate,
                    out lowSurrogate);
            }

            public static bool IsHighSurrogate(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsHighSurrogate(codepoint);
            }

            public static bool IsLowSurrogate(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsLowSurrogate(codepoint);
            }

            public static bool IsSupplementary(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsSupplementary(codepoint);
            }

            public static bool IsNoncharacter(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsNoncharacter(codepoint);
            }

            public static bool IsWhitespace(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsWhitespace(codepoint);
            }

            public static bool IsAlphabetic(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsAlphabetic(codepoint);
            }

            public static bool IsCased(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsCased(codepoint);
            }

            public static bool IsUppercase(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsUppercase(codepoint);
            }

            public static bool IsLowercase(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsLowercase(codepoint);
            }

            public static bool IsIdStart(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsIdStart(codepoint);
            }

            public static bool IsIdContinue(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsIdContinue(codepoint);
            }

            public static bool IsGraphemeBase(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsGraphemeBase(codepoint);
            }

            public static bool IsGraphemeExtend(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.IsGraphemeExtend(codepoint);
            }

            public static UnicodeNumericType GetNumericType(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.GetNumericType(codepoint);
            }

            public static UnicodeGeneralCategory GetGeneralCategory(uint codepoint)
            {
                return _IUnicodeCharactersStatics.Instance.GetGeneralCategory(codepoint);
            }

            internal unsafe class _IUnicodeCharactersStatics : ABI.Windows.Data.Text.IUnicodeCharactersStatics
            {
                private static readonly WeakLazy<_IUnicodeCharactersStatics> _instance = new();

                public _IUnicodeCharactersStatics() : base(
                    new BaseActivationFactory("Windows.Data.Text", "Windows.Data.Text.UnicodeCharacters")._As<Vftbl>())
                {
                }

                public static IUnicodeCharactersStatics Instance => _instance.Value;
            }
        }

        [WindowsRuntimeType]
        internal enum UnicodeGeneralCategory
        {
            UppercaseLetter = unchecked(0),
            LowercaseLetter = unchecked(0x1),
            TitlecaseLetter = unchecked(0x2),
            ModifierLetter = unchecked(0x3),
            OtherLetter = unchecked(0x4),
            NonspacingMark = unchecked(0x5),
            SpacingCombiningMark = unchecked(0x6),
            EnclosingMark = unchecked(0x7),
            DecimalDigitNumber = unchecked(0x8),
            LetterNumber = unchecked(0x9),
            OtherNumber = unchecked(0xa),
            SpaceSeparator = unchecked(0xb),
            LineSeparator = unchecked(0xc),
            ParagraphSeparator = unchecked(0xd),
            Control = unchecked(0xe),
            Format = unchecked(0xf),
            Surrogate = unchecked(0x10),
            PrivateUse = unchecked(0x11),
            ConnectorPunctuation = unchecked(0x12),
            DashPunctuation = unchecked(0x13),
            OpenPunctuation = unchecked(0x14),
            ClosePunctuation = unchecked(0x15),
            InitialQuotePunctuation = unchecked(0x16),
            FinalQuotePunctuation = unchecked(0x17),
            OtherPunctuation = unchecked(0x18),
            MathSymbol = unchecked(0x19),
            CurrencySymbol = unchecked(0x1a),
            ModifierSymbol = unchecked(0x1b),
            OtherSymbol = unchecked(0x1c),
            NotAssigned = unchecked(0x1d)
        }

        [WindowsRuntimeType]
        internal enum UnicodeNumericType
        {
            None = unchecked(0),
            Decimal = unchecked(0x1),
            Digit = unchecked(0x2),
            Numeric = unchecked(0x3)
        }

        [WindowsRuntimeType]
        [ProjectedRuntimeClass(nameof(_default))]
        internal sealed unsafe class WordSegment : ICustomQueryInterface, IEquatable<WordSegment>
        {
            private readonly Lazy<ABI.Windows.Data.Text.IWordSegment> _defaultLazy;

            private readonly IObjectReference _inner = null;

            public WordSegment(ABI.Windows.Data.Text.IWordSegment ifc)
            {
                _defaultLazy = new Lazy<ABI.Windows.Data.Text.IWordSegment>(() => ifc);
            }

            public IntPtr ThisPtr => _default.ThisPtr;

            private ABI.Windows.Data.Text.IWordSegment _default => _defaultLazy.Value;

            public IReadOnlyList<AlternateWordForm> AlternateForms => _default.AlternateForms;

            public TextSegment SourceTextSegment => _default.SourceTextSegment;

            public string Text => _default.Text;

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

            public bool Equals(WordSegment other)
            {
                return this == other;
            }

            public static WordSegment FromAbi(IntPtr thisPtr)
            {
                if (thisPtr == IntPtr.Zero) return null;
                var obj = MarshalInspectable.FromAbi(thisPtr);
                return obj is WordSegment ? (WordSegment)obj : new WordSegment((ABI.Windows.Data.Text.IWordSegment)obj);
            }

            public static bool operator ==(WordSegment x, WordSegment y)
            {
                return (x?.ThisPtr ?? IntPtr.Zero) == (y?.ThisPtr ?? IntPtr.Zero);
            }

            public static bool operator !=(WordSegment x, WordSegment y)
            {
                return !(x == y);
            }

            public override bool Equals(object obj)
            {
                return obj is WordSegment that && this == that;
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

            private IWordSegment AsInternal(InterfaceTag<IWordSegment> _)
            {
                return _default;
            }

            private bool IsOverridableInterface(Guid iid)
            {
                return false;
            }

            private unsafe struct InterfaceTag<I>
            {
            };
        }

        [WindowsRuntimeType]
        internal delegate void WordSegmentsTokenizingHandler(IEnumerable<WordSegment> precedingWords,
            IEnumerable<WordSegment> words);

        [WindowsRuntimeType]
        [ProjectedRuntimeClass(nameof(_default))]
        internal sealed unsafe partial class WordsSegmenter : ICustomQueryInterface, IEquatable<WordsSegmenter>
        {
            private readonly Lazy<ABI.Windows.Data.Text.IWordsSegmenter> _defaultLazy;

            private readonly IObjectReference _inner = null;

            public WordsSegmenter(string language) : this(((Func<ABI.Windows.Data.Text.IWordsSegmenter>)(() =>
            {
                var ptr = _IWordsSegmenterFactory.Instance.CreateWithLanguage(language);
                try
                {
                    return new ABI.Windows.Data.Text.IWordsSegmenter(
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

            public WordsSegmenter(ABI.Windows.Data.Text.IWordsSegmenter ifc)
            {
                _defaultLazy = new Lazy<ABI.Windows.Data.Text.IWordsSegmenter>(() => ifc);
            }

            public IntPtr ThisPtr => _default.ThisPtr;

            private ABI.Windows.Data.Text.IWordsSegmenter _default => _defaultLazy.Value;

            public string ResolvedLanguage => _default.ResolvedLanguage;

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

            public bool Equals(WordsSegmenter other)
            {
                return this == other;
            }

            public static WordsSegmenter FromAbi(IntPtr thisPtr)
            {
                if (thisPtr == IntPtr.Zero) return null;
                var obj = MarshalInspectable.FromAbi(thisPtr);
                return obj is WordsSegmenter
                    ? (WordsSegmenter)obj
                    : new WordsSegmenter((ABI.Windows.Data.Text.IWordsSegmenter)obj);
            }

            public static bool operator ==(WordsSegmenter x, WordsSegmenter y)
            {
                return (x?.ThisPtr ?? IntPtr.Zero) == (y?.ThisPtr ?? IntPtr.Zero);
            }

            public static bool operator !=(WordsSegmenter x, WordsSegmenter y)
            {
                return !(x == y);
            }

            public override bool Equals(object obj)
            {
                return obj is WordsSegmenter that && this == that;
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

            private IWordsSegmenter AsInternal(InterfaceTag<IWordsSegmenter> _)
            {
                return _default;
            }

            public WordSegment GetTokenAt(string text, uint startIndex)
            {
                return _default.GetTokenAt(text, startIndex);
            }

            public IReadOnlyList<WordSegment> GetTokens(string text)
            {
                return _default.GetTokens(text);
            }

            public void Tokenize(string text, uint startIndex, WordSegmentsTokenizingHandler handler)
            {
                _default.Tokenize(text, startIndex, handler);
            }

            private bool IsOverridableInterface(Guid iid)
            {
                return false;
            }

            internal unsafe class _IWordsSegmenterFactory : ABI.Windows.Data.Text.IWordsSegmenterFactory
            {
                private static readonly WeakLazy<_IWordsSegmenterFactory> _instance = new();

                public _IWordsSegmenterFactory() : base(ActivationFactory<WordsSegmenter>.As<Vftbl>())
                {
                }

                public static _IWordsSegmenterFactory Instance => _instance.Value;

                public new IntPtr CreateWithLanguage(string language)
                {
                    MarshalString __language = default;
                    IntPtr __retval = default;
                    try
                    {
                        __language = MarshalString.CreateMarshaler(language);
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.CreateWithLanguage_0(ThisPtr,
                            MarshalString.GetAbi(__language), out __retval));
                        return __retval;
                    }
                    finally
                    {
                        MarshalString.DisposeMarshaler(__language);
                    }
                }
            }

            private unsafe struct InterfaceTag<I>
            {
            };
        }
    }

    namespace ABI.Windows.Data.Text
    {
        [EditorBrowsable(EditorBrowsableState.Never)]
        internal unsafe struct AlternateWordForm
        {
            public static IObjectReference CreateMarshaler(WindowsRuntime.Windows.Data.Text.AlternateWordForm obj)
            {
                return obj is null ? null : MarshalInspectable.CreateMarshaler(obj).As<IAlternateWordForm.Vftbl>();
            }

            public static IntPtr GetAbi(IObjectReference value)
            {
                return value is null ? IntPtr.Zero : MarshalInterfaceHelper<object>.GetAbi(value);
            }

            public static WindowsRuntime.Windows.Data.Text.AlternateWordForm FromAbi(IntPtr thisPtr)
            {
                return WindowsRuntime.Windows.Data.Text.AlternateWordForm.FromAbi(thisPtr);
            }

            public static IntPtr FromManaged(WindowsRuntime.Windows.Data.Text.AlternateWordForm obj)
            {
                return obj is null ? IntPtr.Zero : CreateMarshaler(obj).GetRef();
            }

            public static MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.AlternateWordForm>.MarshalerArray
                CreateMarshalerArray(WindowsRuntime.Windows.Data.Text.AlternateWordForm[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.AlternateWordForm>
                    .CreateMarshalerArray(array, o => CreateMarshaler(o));
            }

            public static (int length, IntPtr data) GetAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.AlternateWordForm>
                    .GetAbiArray(box);
            }

            public static WindowsRuntime.Windows.Data.Text.AlternateWordForm[] FromAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.AlternateWordForm>
                    .FromAbiArray(box, FromAbi);
            }

            public static (int length, IntPtr data) FromManagedArray(
                WindowsRuntime.Windows.Data.Text.AlternateWordForm[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.AlternateWordForm>
                    .FromManagedArray(array, o => FromManaged(o));
            }

            public static void DisposeMarshaler(IObjectReference value)
            {
                MarshalInspectable.DisposeMarshaler(value);
            }

            public static void DisposeMarshalerArray(
                MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.AlternateWordForm>.MarshalerArray array)
            {
                MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.AlternateWordForm>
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

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("47396C1E-51B9-4207-9146-248E636A1D1D")]
        internal unsafe class IAlternateWordForm : WindowsRuntime.Windows.Data.Text.IAlternateWordForm
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public IAlternateWordForm(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public IAlternateWordForm(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public string AlternateText
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_AlternateText_1(ThisPtr, out __retval));
                        return MarshalString.FromAbi(__retval);
                    }
                    finally
                    {
                        MarshalString.DisposeAbi(__retval);
                    }
                }
            }

            public AlternateNormalizationFormat NormalizationFormat
            {
                get
                {
                    ExceptionHelpers.ThrowExceptionForHR(
                        _obj.Vftbl.get_NormalizationFormat_2(ThisPtr, out var __retval));
                    return __retval;
                }
            }

            public TextSegment SourceTextSegment
            {
                get
                {
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_SourceTextSegment_0(ThisPtr, out var __retval));
                    return __retval;
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator IAlternateWordForm(IObjectReference obj)
            {
                return (obj != null) ? new IAlternateWordForm(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("47396C1E-51B9-4207-9146-248E636A1D1D")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public IAlternateWordForm_Delegates.get_SourceTextSegment_0 get_SourceTextSegment_0;
                public _get_PropertyAsString get_AlternateText_1;
                public IAlternateWordForm_Delegates.get_NormalizationFormat_2 get_NormalizationFormat_2;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        get_SourceTextSegment_0 = Do_Abi_get_SourceTextSegment_0,
                        get_AlternateText_1 = Do_Abi_get_AlternateText_1,
                        get_NormalizationFormat_2 = Do_Abi_get_NormalizationFormat_2
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 3);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_get_AlternateText_1(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IAlternateWordForm>(thisPtr).AlternateText;
                        value = MarshalString.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_NormalizationFormat_2(IntPtr thisPtr,
                    out AlternateNormalizationFormat value)
                {
                    AlternateNormalizationFormat __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IAlternateWordForm>(thisPtr)
                            .NormalizationFormat;
                        value = __value;
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_SourceTextSegment_0(IntPtr thisPtr, out TextSegment value)
                {
                    TextSegment __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IAlternateWordForm>(thisPtr).SourceTextSegment;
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
        internal static unsafe class IAlternateWordForm_Delegates
        {
            public delegate int get_NormalizationFormat_2(IntPtr thisPtr, out AlternateNormalizationFormat value);

            public delegate int get_SourceTextSegment_0(IntPtr thisPtr, out TextSegment value);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("97909E87-9291-4F91-B6C8-B6E359D7A7FB")]
        internal unsafe class IUnicodeCharactersStatics : WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public IUnicodeCharactersStatics(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public IUnicodeCharactersStatics(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public uint GetCodepointFromSurrogatePair(uint highSurrogate, uint lowSurrogate)
            {
                ExceptionHelpers.ThrowExceptionForHR(
                    _obj.Vftbl.GetCodepointFromSurrogatePair_0(ThisPtr, highSurrogate, lowSurrogate, out var __retval));
                return __retval;
            }

            public void GetSurrogatePairFromCodepoint(uint codepoint, out char highSurrogate, out char lowSurrogate)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.GetSurrogatePairFromCodepoint_1(ThisPtr, codepoint,
                    out var __highSurrogate, out var __lowSurrogate));
                highSurrogate = (char)__highSurrogate;
                lowSurrogate = (char)__lowSurrogate;
            }

            public bool IsHighSurrogate(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsHighSurrogate_2(ThisPtr, codepoint,
                    out var __retval));
                return __retval != 0;
            }

            public bool IsLowSurrogate(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsLowSurrogate_3(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsSupplementary(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsSupplementary_4(ThisPtr, codepoint,
                    out var __retval));
                return __retval != 0;
            }

            public bool IsNoncharacter(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsNoncharacter_5(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsWhitespace(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsWhitespace_6(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsAlphabetic(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsAlphabetic_7(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsCased(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsCased_8(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsUppercase(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsUppercase_9(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsLowercase(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsLowercase_10(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsIdStart(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsIdStart_11(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsIdContinue(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsIdContinue_12(ThisPtr, codepoint, out var __retval));
                return __retval != 0;
            }

            public bool IsGraphemeBase(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsGraphemeBase_13(ThisPtr, codepoint,
                    out var __retval));
                return __retval != 0;
            }

            public bool IsGraphemeExtend(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.IsGraphemeExtend_14(ThisPtr, codepoint,
                    out var __retval));
                return __retval != 0;
            }

            public UnicodeNumericType GetNumericType(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.GetNumericType_15(ThisPtr, codepoint,
                    out var __retval));
                return __retval;
            }

            public UnicodeGeneralCategory GetGeneralCategory(uint codepoint)
            {
                ExceptionHelpers.ThrowExceptionForHR(
                    _obj.Vftbl.GetGeneralCategory_16(ThisPtr, codepoint, out var __retval));
                return __retval;
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator IUnicodeCharactersStatics(IObjectReference obj)
            {
                return (obj != null) ? new IUnicodeCharactersStatics(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("97909E87-9291-4F91-B6C8-B6E359D7A7FB")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;

                public IUnicodeCharactersStatics_Delegates.GetCodepointFromSurrogatePair_0
                    GetCodepointFromSurrogatePair_0;

                public IUnicodeCharactersStatics_Delegates.GetSurrogatePairFromCodepoint_1
                    GetSurrogatePairFromCodepoint_1;

                public IUnicodeCharactersStatics_Delegates.IsHighSurrogate_2 IsHighSurrogate_2;
                public IUnicodeCharactersStatics_Delegates.IsLowSurrogate_3 IsLowSurrogate_3;
                public IUnicodeCharactersStatics_Delegates.IsSupplementary_4 IsSupplementary_4;
                public IUnicodeCharactersStatics_Delegates.IsNoncharacter_5 IsNoncharacter_5;
                public IUnicodeCharactersStatics_Delegates.IsWhitespace_6 IsWhitespace_6;
                public IUnicodeCharactersStatics_Delegates.IsAlphabetic_7 IsAlphabetic_7;
                public IUnicodeCharactersStatics_Delegates.IsCased_8 IsCased_8;
                public IUnicodeCharactersStatics_Delegates.IsUppercase_9 IsUppercase_9;
                public IUnicodeCharactersStatics_Delegates.IsLowercase_10 IsLowercase_10;
                public IUnicodeCharactersStatics_Delegates.IsIdStart_11 IsIdStart_11;
                public IUnicodeCharactersStatics_Delegates.IsIdContinue_12 IsIdContinue_12;
                public IUnicodeCharactersStatics_Delegates.IsGraphemeBase_13 IsGraphemeBase_13;
                public IUnicodeCharactersStatics_Delegates.IsGraphemeExtend_14 IsGraphemeExtend_14;
                public IUnicodeCharactersStatics_Delegates.GetNumericType_15 GetNumericType_15;
                public IUnicodeCharactersStatics_Delegates.GetGeneralCategory_16 GetGeneralCategory_16;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        GetCodepointFromSurrogatePair_0 = Do_Abi_GetCodepointFromSurrogatePair_0,
                        GetSurrogatePairFromCodepoint_1 = Do_Abi_GetSurrogatePairFromCodepoint_1,
                        IsHighSurrogate_2 = Do_Abi_IsHighSurrogate_2,
                        IsLowSurrogate_3 = Do_Abi_IsLowSurrogate_3,
                        IsSupplementary_4 = Do_Abi_IsSupplementary_4,
                        IsNoncharacter_5 = Do_Abi_IsNoncharacter_5,
                        IsWhitespace_6 = Do_Abi_IsWhitespace_6,
                        IsAlphabetic_7 = Do_Abi_IsAlphabetic_7,
                        IsCased_8 = Do_Abi_IsCased_8,
                        IsUppercase_9 = Do_Abi_IsUppercase_9,
                        IsLowercase_10 = Do_Abi_IsLowercase_10,
                        IsIdStart_11 = Do_Abi_IsIdStart_11,
                        IsIdContinue_12 = Do_Abi_IsIdContinue_12,
                        IsGraphemeBase_13 = Do_Abi_IsGraphemeBase_13,
                        IsGraphemeExtend_14 = Do_Abi_IsGraphemeExtend_14,
                        GetNumericType_15 = Do_Abi_GetNumericType_15,
                        GetGeneralCategory_16 = Do_Abi_GetGeneralCategory_16
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 17);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_GetCodepointFromSurrogatePair_0(IntPtr thisPtr, uint highSurrogate,
                    uint lowSurrogate, out uint codepoint)
                {
                    uint __codepoint = default;

                    codepoint = default;

                    try
                    {
                        __codepoint = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .GetCodepointFromSurrogatePair(highSurrogate, lowSurrogate);
                        codepoint = __codepoint;
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_GetSurrogatePairFromCodepoint_1(IntPtr thisPtr, uint codepoint,
                    out ushort highSurrogate, out ushort lowSurrogate)
                {
                    highSurrogate = default;
                    lowSurrogate = default;
                    char __highSurrogate = default;
                    char __lowSurrogate = default;

                    try
                    {
                        ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .GetSurrogatePairFromCodepoint(codepoint, out __highSurrogate, out __lowSurrogate);
                        highSurrogate = __highSurrogate;
                        lowSurrogate = __lowSurrogate;
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsHighSurrogate_2(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsHighSurrogate(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsLowSurrogate_3(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsLowSurrogate(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsSupplementary_4(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsSupplementary(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsNoncharacter_5(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsNoncharacter(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsWhitespace_6(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsWhitespace(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsAlphabetic_7(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsAlphabetic(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsCased_8(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsCased(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsUppercase_9(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsUppercase(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsLowercase_10(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsLowercase(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsIdStart_11(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsIdStart(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsIdContinue_12(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsIdContinue(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsGraphemeBase_13(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsGraphemeBase(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_IsGraphemeExtend_14(IntPtr thisPtr, uint codepoint, out byte value)
                {
                    bool __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .IsGraphemeExtend(codepoint);
                        value = (byte)(__value ? 1 : 0);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_GetNumericType_15(IntPtr thisPtr, uint codepoint,
                    out UnicodeNumericType value)
                {
                    UnicodeNumericType __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .GetNumericType(codepoint);
                        value = __value;
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_GetGeneralCategory_16(IntPtr thisPtr, uint codepoint,
                    out UnicodeGeneralCategory value)
                {
                    UnicodeGeneralCategory __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IUnicodeCharactersStatics>(thisPtr)
                            .GetGeneralCategory(codepoint);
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
        internal static unsafe class IUnicodeCharactersStatics_Delegates
        {
            public delegate int GetCodepointFromSurrogatePair_0(IntPtr thisPtr, uint highSurrogate, uint lowSurrogate,
                out uint codepoint);

            public delegate int GetGeneralCategory_16(IntPtr thisPtr, uint codepoint, out UnicodeGeneralCategory value);

            public delegate int GetNumericType_15(IntPtr thisPtr, uint codepoint, out UnicodeNumericType value);

            public delegate int GetSurrogatePairFromCodepoint_1(IntPtr thisPtr, uint codepoint,
                out ushort highSurrogate, out ushort lowSurrogate);

            public delegate int IsAlphabetic_7(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsCased_8(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsGraphemeBase_13(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsGraphemeExtend_14(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsHighSurrogate_2(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsIdContinue_12(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsIdStart_11(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsLowSurrogate_3(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsLowercase_10(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsNoncharacter_5(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsSupplementary_4(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsUppercase_9(IntPtr thisPtr, uint codepoint, out byte value);

            public delegate int IsWhitespace_6(IntPtr thisPtr, uint codepoint, out byte value);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("D2D4BA6D-987C-4CC0-B6BD-D49A11B38F9A")]
        internal unsafe class IWordSegment : WindowsRuntime.Windows.Data.Text.IWordSegment
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public IWordSegment(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public IWordSegment(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public IReadOnlyList<WindowsRuntime.Windows.Data.Text.AlternateWordForm> AlternateForms
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_AlternateForms_2(ThisPtr, out __retval));
                        return System.Collections.Generic
                            .IReadOnlyList<WindowsRuntime.Windows.Data.Text.AlternateWordForm>.FromAbi(__retval);
                    }
                    finally
                    {
                        System.Collections.Generic.IReadOnlyList<WindowsRuntime.Windows.Data.Text.AlternateWordForm>
                            .DisposeAbi(__retval);
                    }
                }
            }

            public TextSegment SourceTextSegment
            {
                get
                {
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_SourceTextSegment_1(ThisPtr, out var __retval));
                    return __retval;
                }
            }

            public string Text
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_Text_0(ThisPtr, out __retval));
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

            public static implicit operator IWordSegment(IObjectReference obj)
            {
                return (obj != null) ? new IWordSegment(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("D2D4BA6D-987C-4CC0-B6BD-D49A11B38F9A")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public _get_PropertyAsString get_Text_0;
                public IWordSegment_Delegates.get_SourceTextSegment_1 get_SourceTextSegment_1;
                public _get_PropertyAsObject get_AlternateForms_2;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        get_Text_0 = Do_Abi_get_Text_0,
                        get_SourceTextSegment_1 = Do_Abi_get_SourceTextSegment_1,
                        get_AlternateForms_2 = Do_Abi_get_AlternateForms_2
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 3);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_get_AlternateForms_2(IntPtr thisPtr, out IntPtr value)
                {
                    IReadOnlyList<WindowsRuntime.Windows.Data.Text.AlternateWordForm> __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport.FindObject<WindowsRuntime.Windows.Data.Text.IWordSegment>(thisPtr)
                            .AlternateForms;
                        value = System.Collections.Generic
                            .IReadOnlyList<WindowsRuntime.Windows.Data.Text.AlternateWordForm>.FromManaged(__value);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_SourceTextSegment_1(IntPtr thisPtr, out TextSegment value)
                {
                    TextSegment __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport.FindObject<WindowsRuntime.Windows.Data.Text.IWordSegment>(thisPtr)
                            .SourceTextSegment;
                        value = __value;
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_Text_0(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport.FindObject<WindowsRuntime.Windows.Data.Text.IWordSegment>(thisPtr)
                            .Text;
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
        internal static unsafe class IWordSegment_Delegates
        {
            public delegate int get_SourceTextSegment_1(IntPtr thisPtr, out TextSegment value);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("86B4D4D1-B2FE-4E34-A81D-66640300454F")]
        internal unsafe class IWordsSegmenter : WindowsRuntime.Windows.Data.Text.IWordsSegmenter
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public IWordsSegmenter(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public IWordsSegmenter(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public WindowsRuntime.Windows.Data.Text.WordSegment GetTokenAt(string text, uint startIndex)
            {
                MarshalString __text = default;
                IntPtr __retval = default;
                try
                {
                    __text = MarshalString.CreateMarshaler(text);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.GetTokenAt_1(ThisPtr, MarshalString.GetAbi(__text),
                        startIndex, out __retval));
                    return WordSegment.FromAbi(__retval);
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__text);
                    WordSegment.DisposeAbi(__retval);
                }
            }

            public IReadOnlyList<WindowsRuntime.Windows.Data.Text.WordSegment> GetTokens(string text)
            {
                MarshalString __text = default;
                IntPtr __retval = default;
                try
                {
                    __text = MarshalString.CreateMarshaler(text);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.GetTokens_2(ThisPtr, MarshalString.GetAbi(__text),
                        out __retval));
                    return System.Collections.Generic.IReadOnlyList<WindowsRuntime.Windows.Data.Text.WordSegment>
                        .FromAbi(__retval);
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__text);
                    System.Collections.Generic.IReadOnlyList<WindowsRuntime.Windows.Data.Text.WordSegment>.DisposeAbi(
                        __retval);
                }
            }

            public void Tokenize(string text, uint startIndex,
                WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler handler)
            {
                MarshalString __text = default;
                IObjectReference __handler = default;
                try
                {
                    __text = MarshalString.CreateMarshaler(text);
                    __handler = WordSegmentsTokenizingHandler.CreateMarshaler(handler);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.Tokenize_3(ThisPtr, MarshalString.GetAbi(__text),
                        startIndex, WordSegmentsTokenizingHandler.GetAbi(__handler)));
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__text);
                    WordSegmentsTokenizingHandler.DisposeMarshaler(__handler);
                }
            }

            public string ResolvedLanguage
            {
                get
                {
                    IntPtr __retval = default;
                    try
                    {
                        ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.get_ResolvedLanguage_0(ThisPtr, out __retval));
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

            public static implicit operator IWordsSegmenter(IObjectReference obj)
            {
                return (obj != null) ? new IWordsSegmenter(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("86B4D4D1-B2FE-4E34-A81D-66640300454F")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public _get_PropertyAsString get_ResolvedLanguage_0;
                public IWordsSegmenter_Delegates.GetTokenAt_1 GetTokenAt_1;
                public IWordsSegmenter_Delegates.GetTokens_2 GetTokens_2;
                public IWordsSegmenter_Delegates.Tokenize_3 Tokenize_3;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        get_ResolvedLanguage_0 = Do_Abi_get_ResolvedLanguage_0,
                        GetTokenAt_1 = Do_Abi_GetTokenAt_1,
                        GetTokens_2 = Do_Abi_GetTokens_2,
                        Tokenize_3 = Do_Abi_Tokenize_3
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 4);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_GetTokenAt_1(IntPtr thisPtr, IntPtr text, uint startIndex, out IntPtr result)
                {
                    WindowsRuntime.Windows.Data.Text.WordSegment __result = default;

                    result = default;

                    try
                    {
                        __result = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IWordsSegmenter>(thisPtr)
                            .GetTokenAt(MarshalString.FromAbi(text), startIndex);
                        result = WordSegment.FromManaged(__result);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_GetTokens_2(IntPtr thisPtr, IntPtr text, out IntPtr result)
                {
                    IReadOnlyList<WindowsRuntime.Windows.Data.Text.WordSegment> __result = default;

                    result = default;

                    try
                    {
                        __result = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IWordsSegmenter>(thisPtr)
                            .GetTokens(MarshalString.FromAbi(text));
                        result = System.Collections.Generic.IReadOnlyList<WindowsRuntime.Windows.Data.Text.WordSegment>
                            .FromManaged(__result);
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_Tokenize_3(IntPtr thisPtr, IntPtr text, uint startIndex, IntPtr handler)
                {
                    try
                    {
                        ComWrappersSupport.FindObject<WindowsRuntime.Windows.Data.Text.IWordsSegmenter>(thisPtr)
                            .Tokenize(MarshalString.FromAbi(text), startIndex,
                                WordSegmentsTokenizingHandler.FromAbi(handler));
                    }
                    catch (Exception __exception__)
                    {
                        ExceptionHelpers.SetErrorInfo(__exception__);
                        return ExceptionHelpers.GetHRForException(__exception__);
                    }

                    return 0;
                }

                private static int Do_Abi_get_ResolvedLanguage_0(IntPtr thisPtr, out IntPtr value)
                {
                    string __value = default;

                    value = default;

                    try
                    {
                        __value = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IWordsSegmenter>(thisPtr).ResolvedLanguage;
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
        internal static unsafe class IWordsSegmenter_Delegates
        {
            public delegate int GetTokenAt_1(IntPtr thisPtr, IntPtr text, uint startIndex, out IntPtr result);

            public delegate int GetTokens_2(IntPtr thisPtr, IntPtr text, out IntPtr result);

            public delegate int Tokenize_3(IntPtr thisPtr, IntPtr text, uint startIndex, IntPtr handler);
        }

        [ObjectReferenceWrapper(nameof(_obj))]
        [Guid("E6977274-FC35-455C-8BFB-6D7F4653CA97")]
        internal unsafe class IWordsSegmenterFactory : WindowsRuntime.Windows.Data.Text.IWordsSegmenterFactory
        {
            protected readonly ObjectReference<Vftbl> _obj;

            public IWordsSegmenterFactory(IObjectReference obj) : this(obj.As<Vftbl>())
            {
            }

            public IWordsSegmenterFactory(ObjectReference<Vftbl> obj)
            {
                _obj = obj;
            }

            public IObjectReference ObjRef => _obj;
            public IntPtr ThisPtr => _obj.ThisPtr;

            public WindowsRuntime.Windows.Data.Text.WordsSegmenter CreateWithLanguage(string language)
            {
                MarshalString __language = default;
                IntPtr __retval = default;
                try
                {
                    __language = MarshalString.CreateMarshaler(language);
                    ExceptionHelpers.ThrowExceptionForHR(_obj.Vftbl.CreateWithLanguage_0(ThisPtr,
                        MarshalString.GetAbi(__language), out __retval));
                    return WordsSegmenter.FromAbi(__retval);
                }
                finally
                {
                    MarshalString.DisposeMarshaler(__language);
                    WordsSegmenter.DisposeAbi(__retval);
                }
            }

            public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
            {
                return ObjectReference<Vftbl>.FromAbi(thisPtr);
            }

            public static implicit operator IWordsSegmenterFactory(IObjectReference obj)
            {
                return (obj != null) ? new IWordsSegmenterFactory(obj) : null;
            }

            public ObjectReference<I> AsInterface<I>()
            {
                return _obj.As<I>();
            }

            public A As<A>()
            {
                return _obj.AsType<A>();
            }

            [Guid("E6977274-FC35-455C-8BFB-6D7F4653CA97")]
            internal unsafe struct Vftbl
            {
                public IInspectable.Vftbl IInspectableVftbl;
                public IWordsSegmenterFactory_Delegates.CreateWithLanguage_0 CreateWithLanguage_0;

                private static readonly Vftbl AbiToProjectionVftable;
                public static readonly IntPtr AbiToProjectionVftablePtr;

                static Vftbl()
                {
                    AbiToProjectionVftable = new Vftbl
                    {
                        IInspectableVftbl = IInspectable.Vftbl.AbiToProjectionVftable,
                        CreateWithLanguage_0 = Do_Abi_CreateWithLanguage_0
                    };
                    var nativeVftbl = (IntPtr*)ComWrappersSupport.AllocateVtableMemory(typeof(Vftbl),
                        Marshal.SizeOf<IInspectable.Vftbl>() + sizeof(IntPtr) * 1);
                    Marshal.StructureToPtr(AbiToProjectionVftable, (IntPtr)nativeVftbl, false);
                    AbiToProjectionVftablePtr = (IntPtr)nativeVftbl;
                }

                private static int Do_Abi_CreateWithLanguage_0(IntPtr thisPtr, IntPtr language, out IntPtr result)
                {
                    WindowsRuntime.Windows.Data.Text.WordsSegmenter __result = default;

                    result = default;

                    try
                    {
                        __result = ComWrappersSupport
                            .FindObject<WindowsRuntime.Windows.Data.Text.IWordsSegmenterFactory>(thisPtr)
                            .CreateWithLanguage(MarshalString.FromAbi(language));
                        result = WordsSegmenter.FromManaged(__result);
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
        internal static unsafe class IWordsSegmenterFactory_Delegates
        {
            public delegate int CreateWithLanguage_0(IntPtr thisPtr, IntPtr language, out IntPtr result);
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal unsafe struct WordSegment
        {
            public static IObjectReference CreateMarshaler(WindowsRuntime.Windows.Data.Text.WordSegment obj)
            {
                return obj is null ? null : MarshalInspectable.CreateMarshaler(obj).As<IWordSegment.Vftbl>();
            }

            public static IntPtr GetAbi(IObjectReference value)
            {
                return value is null ? IntPtr.Zero : MarshalInterfaceHelper<object>.GetAbi(value);
            }

            public static WindowsRuntime.Windows.Data.Text.WordSegment FromAbi(IntPtr thisPtr)
            {
                return WindowsRuntime.Windows.Data.Text.WordSegment.FromAbi(thisPtr);
            }

            public static IntPtr FromManaged(WindowsRuntime.Windows.Data.Text.WordSegment obj)
            {
                return obj is null ? IntPtr.Zero : CreateMarshaler(obj).GetRef();
            }

            public static MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordSegment>.MarshalerArray
                CreateMarshalerArray(WindowsRuntime.Windows.Data.Text.WordSegment[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordSegment>
                    .CreateMarshalerArray(array, o => CreateMarshaler(o));
            }

            public static (int length, IntPtr data) GetAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordSegment>
                    .GetAbiArray(box);
            }

            public static WindowsRuntime.Windows.Data.Text.WordSegment[] FromAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordSegment>
                    .FromAbiArray(box, FromAbi);
            }

            public static (int length, IntPtr data) FromManagedArray(
                WindowsRuntime.Windows.Data.Text.WordSegment[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordSegment>
                    .FromManagedArray(array, o => FromManaged(o));
            }

            public static void DisposeMarshaler(IObjectReference value)
            {
                MarshalInspectable.DisposeMarshaler(value);
            }

            public static void DisposeMarshalerArray(
                MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordSegment>.MarshalerArray array)
            {
                MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordSegment>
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

        [EditorBrowsable(EditorBrowsableState.Never)]
        [Guid("A5DD6357-BF2A-4C4F-A31F-29E71C6F8B35")]
        internal static unsafe class WordSegmentsTokenizingHandler
        {
            private static readonly IDelegateVftbl AbiToProjectionVftable;
            public static readonly IntPtr AbiToProjectionVftablePtr;

            static WordSegmentsTokenizingHandler()
            {
                AbiInvokeDelegate = new Abi_Invoke(Do_Abi_Invoke);
                AbiToProjectionVftable = new IDelegateVftbl
                {
                    IUnknownVftbl = IUnknownVftbl.AbiToProjectionVftbl,
                    Invoke = Marshal.GetFunctionPointerForDelegate(AbiInvokeDelegate)
                };
                var nativeVftbl = ComWrappersSupport.AllocateVtableMemory(typeof(WordSegmentsTokenizingHandler),
                    Marshal.SizeOf<IDelegateVftbl>());
                Marshal.StructureToPtr(AbiToProjectionVftable, nativeVftbl, false);
                AbiToProjectionVftablePtr = nativeVftbl;
            }

            public static Delegate AbiInvokeDelegate { get; }

            public static IObjectReference CreateMarshaler(
                WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler managedDelegate)
            {
                return managedDelegate is null
                    ? null
                    : ComWrappersSupport.CreateCCWForObject(managedDelegate)
                        .As<IDelegateVftbl>(GuidGenerator.GetIID(typeof(WordSegmentsTokenizingHandler)));
            }

            public static IntPtr GetAbi(IObjectReference value)
            {
                return MarshalInterfaceHelper<
                    WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler>.GetAbi(value);
            }

            public static WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler FromAbi(IntPtr nativeDelegate)
            {
                var abiDelegate = ObjectReference<IDelegateVftbl>.FromAbi(nativeDelegate);
                return abiDelegate is null
                    ? null
                    : (WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler)
                    ComWrappersSupport.TryRegisterObjectForInterface(
                        new WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler(
                            new NativeDelegateWrapper(abiDelegate).Invoke), nativeDelegate);
            }

            public static IntPtr FromManaged(
                WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler managedDelegate)
            {
                return CreateMarshaler(managedDelegate)?.GetRef() ?? IntPtr.Zero;
            }

            public static void DisposeMarshaler(IObjectReference value)
            {
                MarshalInterfaceHelper<
                        WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler>
                    .DisposeMarshaler(value);
            }

            public static void DisposeAbi(IntPtr abi)
            {
                MarshalInterfaceHelper<
                    WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler>.DisposeAbi(abi);
            }

            private static int Do_Abi_Invoke(IntPtr thisPtr, IntPtr precedingWords, IntPtr words)
            {
                try
                {
                    ComWrappersSupport.MarshalDelegateInvoke(thisPtr,
                        (WindowsRuntime.Windows.Data.Text.WordSegmentsTokenizingHandler invoke) =>
                        {
                            invoke(
                                System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>
                                    .FromAbi(precedingWords),
                                System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>
                                    .FromAbi(words));
                        });
                }
                catch (Exception __exception__)
                {
                    ExceptionHelpers.SetErrorInfo(__exception__);
                    return ExceptionHelpers.GetHRForException(__exception__);
                }

                return 0;
            }

            private delegate int Abi_Invoke(IntPtr thisPtr, IntPtr precedingWords, IntPtr words);

            [ObjectReferenceWrapper(nameof(_nativeDelegate))]
            private unsafe class NativeDelegateWrapper
            {
                private readonly ObjectReference<IDelegateVftbl> _nativeDelegate;

                public NativeDelegateWrapper(ObjectReference<IDelegateVftbl> nativeDelegate)
                {
                    _nativeDelegate = nativeDelegate;
                }

                public void Invoke(IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment> precedingWords,
                    IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment> words)
                {
                    var ThisPtr = _nativeDelegate.ThisPtr;
                    var abiInvoke = Marshal.GetDelegateForFunctionPointer<Abi_Invoke>(_nativeDelegate.Vftbl.Invoke);
                    IObjectReference __precedingWords = default;
                    IObjectReference __words = default;
                    try
                    {
                        __precedingWords =
                            System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>
                                .CreateMarshaler(precedingWords);
                        __words = System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>
                            .CreateMarshaler(words);
                        ExceptionHelpers.ThrowExceptionForHR(abiInvoke(ThisPtr,
                            System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>.GetAbi(
                                __precedingWords),
                            System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>.GetAbi(
                                __words)));
                    }
                    finally
                    {
                        System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>
                            .DisposeMarshaler(__precedingWords);
                        System.Collections.Generic.IEnumerable<WindowsRuntime.Windows.Data.Text.WordSegment>
                            .DisposeMarshaler(__words);
                    }
                }
            }
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        internal unsafe struct WordsSegmenter
        {
            public static IObjectReference CreateMarshaler(WindowsRuntime.Windows.Data.Text.WordsSegmenter obj)
            {
                return obj is null ? null : MarshalInspectable.CreateMarshaler(obj).As<IWordsSegmenter.Vftbl>();
            }

            public static IntPtr GetAbi(IObjectReference value)
            {
                return value is null ? IntPtr.Zero : MarshalInterfaceHelper<object>.GetAbi(value);
            }

            public static WindowsRuntime.Windows.Data.Text.WordsSegmenter FromAbi(IntPtr thisPtr)
            {
                return WindowsRuntime.Windows.Data.Text.WordsSegmenter.FromAbi(thisPtr);
            }

            public static IntPtr FromManaged(WindowsRuntime.Windows.Data.Text.WordsSegmenter obj)
            {
                return obj is null ? IntPtr.Zero : CreateMarshaler(obj).GetRef();
            }

            public static MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordsSegmenter>.MarshalerArray
                CreateMarshalerArray(WindowsRuntime.Windows.Data.Text.WordsSegmenter[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordsSegmenter>
                    .CreateMarshalerArray(array, o => CreateMarshaler(o));
            }

            public static (int length, IntPtr data) GetAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordsSegmenter>
                    .GetAbiArray(box);
            }

            public static WindowsRuntime.Windows.Data.Text.WordsSegmenter[] FromAbiArray(object box)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordsSegmenter>
                    .FromAbiArray(box, FromAbi);
            }

            public static (int length, IntPtr data) FromManagedArray(
                WindowsRuntime.Windows.Data.Text.WordsSegmenter[] array)
            {
                return MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordsSegmenter>
                    .FromManagedArray(array, o => FromManaged(o));
            }

            public static void DisposeMarshaler(IObjectReference value)
            {
                MarshalInspectable.DisposeMarshaler(value);
            }

            public static void DisposeMarshalerArray(
                MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordsSegmenter>.MarshalerArray array)
            {
                MarshalInterfaceHelper<WindowsRuntime.Windows.Data.Text.WordsSegmenter>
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