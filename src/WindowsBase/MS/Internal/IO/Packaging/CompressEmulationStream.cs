// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Abstract base class that provides a fully functional Stream on top of different
//  various compression implementations.

using System.IO;

namespace MS.Internal.IO.Packaging;

internal interface IDeflateTransform
{
    void Decompress(Stream source, Stream sink);
    void Compress(Stream source, Stream sink);
}

internal class CompressEmulationStream : Stream
{
    private readonly IDeflateTransform _transformer; // does the actual compress/decompress for us
    protected Stream _baseStream; // stream we ultimately decompress from and to in the container
    private bool _dirty; // do we need to recompress?

    private bool _disposed; // disposed?
    protected Stream _tempStream; // temporary storage for the uncompressed stream

    internal CompressEmulationStream(Stream baseStream, Stream tempStream, long position, IDeflateTransform transformer)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position);

        ArgumentNullException.ThrowIfNull(baseStream);

        // seek and read required for emulation
        if (!baseStream.CanSeek)
            throw new InvalidOperationException(SR.SeekNotSupported);

        if (!baseStream.CanRead)
            throw new InvalidOperationException(SR.ReadNotSupported);

        ArgumentNullException.ThrowIfNull(tempStream);
        ArgumentNullException.ThrowIfNull(transformer);

        _baseStream = baseStream;
        _tempStream = tempStream;
        _transformer = transformer;

        // extract to temporary stream
        _baseStream.Position = 0;
        _tempStream.Position = 0;
        _transformer.Decompress(baseStream, tempStream);

        // seek to the current logical position
        _tempStream.Position = position;
    }

    public override long Position
    {
        get
        {
            CheckDisposed();
            return _tempStream.Position;
        }
        set
        {
            CheckDisposed();

            if (value < 0)
                throw new ArgumentException(SR.SeekNegative);

            _tempStream.Position = value;
        }
    }

    public override long Length
    {
        get
        {
            CheckDisposed();
            return _tempStream.Length;
        }
    }

    public override bool CanRead => !_disposed && _baseStream.CanRead;

    public override bool CanSeek => !_disposed && _baseStream.CanSeek;

    public override bool CanWrite => !_disposed && _baseStream.CanWrite;

    public override int Read(byte[] buffer, int offset, int count)
    {
        CheckDisposed();

        PackagingUtilities.VerifyStreamReadArgs(this, buffer, offset, count);

        return _tempStream.Read(buffer, offset, count);
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposed();

        long temp = 0;
        switch (origin)
        {
            case SeekOrigin.Begin:
            {
                temp = offset;
                break;
            }
            case SeekOrigin.Current:
            {
                checked
                {
                    temp = _tempStream.Position + offset;
                }

                break;
            }
            case SeekOrigin.End:
            {
                checked
                {
                    temp = _tempStream.Length + offset;
                }

                break;
            }
            default:
            {
                throw new ArgumentOutOfRangeException(nameof(origin), SR.SeekOriginInvalid);
            }
        }

        if (temp < 0) throw new ArgumentException(SR.SeekNegative);

        return _tempStream.Seek(offset, origin);
    }

    public override void SetLength(long newLength)
    {
        CheckDisposed();

        _tempStream.SetLength(newLength);

        // truncation always involves change of stream pointer
        if (newLength < _tempStream.Position)
            _tempStream.Position = newLength;

        _dirty = true;
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        CheckDisposed();

        PackagingUtilities.VerifyStreamWriteArgs(this, buffer, offset, count);

        // no-op
        if (count == 0)
            return;

        _tempStream.Write(buffer, offset, count);
        _dirty = true;
    }

    public override void Flush()
    {
        CheckDisposed();

        if (_dirty)
        {
            // don't disturb our current position
            var tempPosition = _tempStream.Position;

            // compress
            _tempStream.Position = 0;
            _baseStream.Position = 0;
            _transformer.Compress(_tempStream, _baseStream);

            // restore
            _tempStream.Position = tempPosition;

            _baseStream.Flush();
            _dirty = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
                if (!_disposed)
                {
                    Flush();

                    _tempStream.Close();
                    _tempStream = null;

                    // never close base stream - we don't own it
                    //                        _baseStream.Close();
                    _baseStream = null;

                    _disposed = true;
                }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    protected void CheckDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(null, SR.StreamObjectDisposed);
    }
}