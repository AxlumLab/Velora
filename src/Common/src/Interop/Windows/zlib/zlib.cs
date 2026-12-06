// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO.Compression;

internal static partial class Interop
{
    internal static class Zlib
    {
        internal static readonly byte[] ZLibVersion = [(byte)'1', (byte)'.', (byte)'2', (byte)'.', (byte)'3', 0];
#if WPF_XPLAT
        internal static ZLibNative.ErrorCode DeflateInit2_(ref ZLibNative.ZStream stream,
            ZLibNative.CompressionLevel level, ZLibNative.CompressionMethod method, int windowBits, int memLevel,
            ZLibNative.CompressionStrategy strategy)
        {
            return default;
        }
#else
        [DllImport(Libraries.CompressionNative, EntryPoint = "CompressionNative_DeflateInit2_")]

        internal static extern ZLibNative.ErrorCode DeflateInit2_(

            ref ZLibNative.ZStream stream,

            ZLibNative.CompressionLevel level,

            ZLibNative.CompressionMethod method,

            int windowBits,

            int memLevel,

            ZLibNative.CompressionStrategy strategy);
#endif


#if WPF_XPLAT
        internal static ZLibNative.ErrorCode Deflate(ref ZLibNative.ZStream stream, ZLibNative.FlushCode flush)
        {
            return default;
        }
#else
        [DllImport(Libraries.CompressionNative, EntryPoint = "CompressionNative_Deflate")]

        internal static extern ZLibNative.ErrorCode Deflate(ref ZLibNative.ZStream stream, ZLibNative.FlushCode flush);
#endif


#if WPF_XPLAT
        internal static ZLibNative.ErrorCode DeflateEnd(ref ZLibNative.ZStream stream)
        {
            return default;
        }
#else
        [DllImport(Libraries.CompressionNative, EntryPoint = "CompressionNative_DeflateEnd")]

        internal static extern ZLibNative.ErrorCode DeflateEnd(ref ZLibNative.ZStream stream);
#endif


#if WPF_XPLAT
        internal static ZLibNative.ErrorCode InflateInit2_(ref ZLibNative.ZStream stream, int windowBits)
        {
            return default;
        }
#else
        [DllImport(Libraries.CompressionNative, EntryPoint = "CompressionNative_InflateInit2_")]

        internal static extern ZLibNative.ErrorCode InflateInit2_(ref ZLibNative.ZStream stream, int windowBits);
#endif


#if WPF_XPLAT
        internal static ZLibNative.ErrorCode Inflate(ref ZLibNative.ZStream stream, ZLibNative.FlushCode flush)
        {
            return default;
        }
#else
        [DllImport(Libraries.CompressionNative, EntryPoint = "CompressionNative_Inflate")]

        internal static extern ZLibNative.ErrorCode Inflate(ref ZLibNative.ZStream stream, ZLibNative.FlushCode flush);
#endif


#if WPF_XPLAT
        internal static ZLibNative.ErrorCode InflateEnd(ref ZLibNative.ZStream stream)
        {
            return default;
        }
#else
        [DllImport(Libraries.CompressionNative, EntryPoint = "CompressionNative_InflateEnd")]

        internal static extern ZLibNative.ErrorCode InflateEnd(ref ZLibNative.ZStream stream);
#endif


#if WPF_XPLAT
        internal static unsafe uint crc32(uint crc, byte* buffer, int len)
        {
            return default;
        }
#else
        [DllImport(Libraries.CompressionNative, EntryPoint = "CompressionNative_Crc32")]

        internal static extern unsafe uint crc32(uint crc, byte* buffer, int len);
#endif
    }
}