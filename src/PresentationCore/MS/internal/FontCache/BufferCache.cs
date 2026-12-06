// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: BufferCache class implementation.
//

using System.Threading;
using MS.Internal.Text.TextInterface;

namespace MS.Internal.FontCache;

internal static class BufferCache
{
    // Max number of elements in any cached array.  If a request if made for a larger array
    // it will always be allocated from the heap.
    private const int MaxBufferLength = 1024;

    // Indices in _buffers for each supported type.
    private const int GlyphMetricsIndex = 0;
    private const int UIntsIndex = 1;
    private const int UShortsIndex = 2;
    private const int BuffersLength = 3;

    // Guards access to _buffers.
    private static long _mutex;

    // Array of cached arrays, one bucker per supported type.
    // Currently, we cache just one array per type.  A more general cache would hold N byte arrays.
    // However, we don't currently have any scenarios that hold more than one array of the same type
    // or more than two arrays of different types at the same time, so it is difficult to justify
    // making the implementation more complex.  ComputeTypographyAvailabilities could benefit from
    // a more general cache (UnicodeRange.GetFullRange could use a cached array), but the savings
    // in profiled scenarios are small, ~16k for MSNBaml.exe.  If we find a more compelling
    // scenario a change might be worthwhile.
    private static Array[] _buffers;


    internal static void Reset()
    {
        if (Interlocked.Increment(ref _mutex) == 1) _buffers = null;
        Interlocked.Decrement(ref _mutex);
    }

    internal static GlyphMetrics[] GetGlyphMetrics(int length)
    {
        var glyphMetrics = (GlyphMetrics[])GetBuffer(length, GlyphMetricsIndex);

        glyphMetrics ??= new GlyphMetrics[length];

        return glyphMetrics;
    }

    internal static void ReleaseGlyphMetrics(GlyphMetrics[] glyphMetrics)
    {
        ReleaseBuffer(glyphMetrics, GlyphMetricsIndex);
    }

    internal static ushort[] GetUShorts(int length)
    {
        var ushorts = (ushort[])GetBuffer(length, UShortsIndex);

        ushorts ??= new ushort[length];

        return ushorts;
    }

    internal static void ReleaseUShorts(ushort[] ushorts)
    {
        ReleaseBuffer(ushorts, UShortsIndex);
    }

    internal static uint[] GetUInts(int length)
    {
        var uints = (uint[])GetBuffer(length, UIntsIndex);

        uints ??= new uint[length];

        return uints;
    }

    internal static void ReleaseUInts(uint[] uints)
    {
        ReleaseBuffer(uints, UIntsIndex);
    }


    private static Array GetBuffer(int length, int index)
    {
        Array buffer = null;

        if (Interlocked.Increment(ref _mutex) == 1)
            if (_buffers != null &&
                _buffers[index] != null &&
                length <= _buffers[index].Length)
            {
                buffer = _buffers[index];
                _buffers[index] = null;
            }

        Interlocked.Decrement(ref _mutex);

        return buffer;
    }

    private static void ReleaseBuffer(Array buffer, int index)
    {
        if (buffer != null)
        {
            if (Interlocked.Increment(ref _mutex) == 1)
            {
                _buffers ??= new Array[BuffersLength];

                if (_buffers[index] == null ||
                    (_buffers[index].Length < buffer.Length && buffer.Length <= MaxBufferLength))
                    _buffers[index] = buffer;
            }

            Interlocked.Decrement(ref _mutex);
        }
    }
}