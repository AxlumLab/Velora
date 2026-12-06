// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.IO.Compression;

internal static partial class ZLibNative
{
    public enum CompressionLevel
    {
        NoCompression = 0,
        BestSpeed = 1,
        DefaultCompression = -1
    }

    public enum CompressionMethod
    {
        Deflated = 8
    }

    public enum CompressionStrategy
    {
        DefaultStrategy = 0
    }

    public enum ErrorCode
    {
        Ok = 0,
        StreamEnd = 1,
        NeedDictionary = 2,
        StreamError = -2,
        DataError = -3,
        MemError = -4,
        BufError = -5,
        VersionError = -6
    }

    public enum FlushCode
    {
        NoFlush = 0,
        SyncFlush = 2,
        Finish = 4
    }

    public const int Deflate_DefaultWindowBits = -15; // Legal values are 8..15 and -8..-15. 15 is the window size,
    // negative val causes deflate to produce raw deflate data (no zlib header).

    public const int GZip_DefaultWindowBits = 31;

    public const int Deflate_DefaultMemLevel = 8; // Memory usage by deflate. Legal range: [1..9]. 8 is ZLib default.

    // More is faster and better compression with more memory usage.
    public const int Deflate_NoCompressionMemLevel = 7;

    // This is the NULL pointer for using with ZLib pointers;
    // we prefer it to IntPtr.Zero to mimic the definition of Z_NULL in zlib.h:
    internal static readonly IntPtr ZNullPtr = IntPtr.Zero;

    public static ErrorCode CreateZLibStreamForDeflate(out ZLibStreamHandle zLibStreamHandle, CompressionLevel level,
        int windowBits, int memLevel, CompressionStrategy strategy)
    {
        zLibStreamHandle = new ZLibStreamHandle();
        return zLibStreamHandle.DeflateInit2_(level, windowBits, memLevel, strategy);
    }


    public static ErrorCode CreateZLibStreamForInflate(out ZLibStreamHandle zLibStreamHandle, int windowBits)
    {
        zLibStreamHandle = new ZLibStreamHandle();
        return zLibStreamHandle.InflateInit2_(windowBits);
    }

    /**
     * Do not remove the nested typing of types inside of
     * <code>System.IO.Compression.ZLibNative</code>
     * .
     * This was done on purpose to:
     * 
     * - Achieve the right encapsulation in a situation where
     * <code>ZLibNative</code>
     * may be compiled division-wide
     * into different assemblies that wish to consume
     * <code>CLRCompression</code>
     * . Since
     * <code>internal</code>
     * scope is effectively like
     * <code>public</code>
     * scope when compiling
     * <code>ZLibNative</code>
     * into a higher
     * level assembly, we need a combination of inner types and
     * <code>private</code>
     * -scope members to achieve
     * the right encapsulation.
     * 
     * - Achieve late dynamic loading of
     * <code>CLRCompression.dll</code>
     * at the right time.
     * The native assembly will not be loaded unless it is actually used since the loading is performed by a static
     * constructor of an inner type that is not directly referenced by user code.
     * 
     * In Dev12 we would like to create a proper feature for loading native assemblies from user-specified
     * directories in order to PInvoke into them. This would preferably happen in the native interop/PInvoke
     * layer; if not we can add a Framework level feature.
     */
    public sealed class ZLibStreamHandle : SafeHandle
    {
        public enum State
        {
            NotInitialized,
            InitializedForDeflate,
            InitializedForInflate,
            Disposed
        }

        private volatile State _initializationState;

        private ZStream _zStream;


        public ZLibStreamHandle()
            : base(new IntPtr(-1), true)
        {
            _zStream = new ZStream();

            _initializationState = State.NotInitialized;
            SetHandle(IntPtr.Zero);
        }

        public override bool IsInvalid => handle == new IntPtr(-1);

        public State InitializationState => _initializationState;

        public IntPtr NextIn
        {
            get => _zStream.nextIn;
            set => _zStream.nextIn = value;
        }

        public uint AvailIn
        {
            get => _zStream.availIn;
            set => _zStream.availIn = value;
        }

        public IntPtr NextOut
        {
            get => _zStream.nextOut;
            set => _zStream.nextOut = value;
        }

        public uint AvailOut
        {
            get => _zStream.availOut;
            set => _zStream.availOut = value;
        }


        protected override bool ReleaseHandle()
        {
            return InitializationState switch
            {
                State.NotInitialized => true,
                State.InitializedForDeflate => DeflateEnd() == ErrorCode.Ok,
                State.InitializedForInflate => InflateEnd() == ErrorCode.Ok,
                State.Disposed => true,
                _ => false // This should never happen. Did we forget one of the State enum values in the switch?
            };
        }

        private void EnsureNotDisposed()
        {
            ObjectDisposedException.ThrowIf(InitializationState == State.Disposed, this);
        }


        private void EnsureState(State requiredState)
        {
            if (InitializationState != requiredState)
                throw new InvalidOperationException("InitializationState != " + requiredState);
        }


        public ErrorCode DeflateInit2_(CompressionLevel level, int windowBits, int memLevel,
            CompressionStrategy strategy)
        {
            EnsureNotDisposed();
            EnsureState(State.NotInitialized);

            var errC = Interop.Zlib.DeflateInit2_(ref _zStream, level, CompressionMethod.Deflated, windowBits, memLevel,
                strategy);
            _initializationState = State.InitializedForDeflate;

            return errC;
        }


        public ErrorCode Deflate(FlushCode flush)
        {
            EnsureNotDisposed();
            EnsureState(State.InitializedForDeflate);
            return Interop.Zlib.Deflate(ref _zStream, flush);
        }


        public ErrorCode DeflateEnd()
        {
            EnsureNotDisposed();
            EnsureState(State.InitializedForDeflate);

            var errC = Interop.Zlib.DeflateEnd(ref _zStream);
            _initializationState = State.Disposed;

            return errC;
        }


        public ErrorCode InflateInit2_(int windowBits)
        {
            EnsureNotDisposed();
            EnsureState(State.NotInitialized);

            var errC = Interop.Zlib.InflateInit2_(ref _zStream, windowBits);
            _initializationState = State.InitializedForInflate;

            return errC;
        }


        public ErrorCode Inflate(FlushCode flush)
        {
            EnsureNotDisposed();
            EnsureState(State.InitializedForInflate);
            return Interop.Zlib.Inflate(ref _zStream, flush);
        }


        public ErrorCode InflateEnd()
        {
            EnsureNotDisposed();
            EnsureState(State.InitializedForInflate);

            var errC = Interop.Zlib.InflateEnd(ref _zStream);
            _initializationState = State.Disposed;

            return errC;
        }

        // This can work even after XxflateEnd().
        public string GetErrorMessage()
        {
            return _zStream.msg != ZNullPtr ? Marshal.PtrToStringAnsi(_zStream.msg) : string.Empty;
        }
    }
}