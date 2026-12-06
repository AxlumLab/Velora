// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Implementation of a helper class that provides a fully functional Stream on a restricted functionality
//  Compression stream (System.IO.Compression.DeflateStream).

using System.IO;
using System.IO.Compression;

// for DeflateStream

namespace MS.Internal.IO.Packaging;

internal class DeflateEmulationTransform : IDeflateTransform
{
    private byte[] _buffer; // alloc and re-use to reduce memory fragmentation

    private byte[] Buffer
    {
        get
        {
            _buffer ??= new byte[0x1000]; // 4k 

            return _buffer;
        }
    }

    public void Decompress(Stream source, Stream sink)
    {
        // for non-empty stream create deflate stream that can 
        // actually decompress
        using DeflateStream deflateStream = new(
            source, // source of compressed data
            CompressionMode.Decompress, // compress or decompress
            true); // leave base stream open when the deflate stream is closed
        var bytesRead = 0;
        do
        {
            bytesRead = deflateStream.Read(Buffer, 0, Buffer.Length);
            if (bytesRead > 0)
                sink.Write(Buffer, 0, bytesRead);
        } while (bytesRead > 0);
    }

    public void Compress(Stream source, Stream sink)
    {
        // create deflate stream that can actually compress or decompress
        using (DeflateStream deflateStream = new(
                   sink, // destination for compressed data
                   CompressionMode.Compress, // compress or decompress
                   true)) // leave base stream open when the deflate stream is closed
        {
            // persist to deflated stream from working stream
            var bytesRead = 0;
            do
            {
                bytesRead = source.Read(Buffer, 0, Buffer.Length);
                if (bytesRead > 0)
                    deflateStream.Write(Buffer, 0, bytesRead);
            } while (bytesRead > 0);
        }

        // truncate if necessary and possible
        if (sink.CanSeek)
            sink.SetLength(sink.Position);
    }
    // this is safe because we are not thread-safe
}