// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.IO;

namespace MS.Internal.IO.Packaging;

internal class SynchronizingStream : Stream
{
    private readonly object _syncRoot; // object to lock on

    private Stream _baseStream; // stream we are wrapping

    internal SynchronizingStream(Stream stream, object syncRoot)
    {
        ArgumentNullException.ThrowIfNull(stream);

        ArgumentNullException.ThrowIfNull(syncRoot);

        _baseStream = stream;
        _syncRoot = syncRoot;
    }


    public override bool CanRead
    {
        get
        {
            lock (_syncRoot)
            {
                return _baseStream != null && _baseStream.CanRead;
            }
        }
    }

    public override bool CanSeek
    {
        get
        {
            lock (_syncRoot)
            {
                return _baseStream != null && _baseStream.CanSeek;
            }
        }
    }

    public override bool CanWrite
    {
        get
        {
            lock (_syncRoot)
            {
                return _baseStream != null && _baseStream.CanWrite;
            }
        }
    }

    public override long Position
    {
        get
        {
            lock (_syncRoot)
            {
                CheckDisposed();
                return _baseStream.Position;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                CheckDisposed();
                _baseStream.Position = value;
            }
        }
    }

    public override long Length
    {
        get
        {
            lock (_syncRoot)
            {
                CheckDisposed();
                return _baseStream.Length;
            }
        }
    }


    public override int Read(byte[] buffer, int offset, int count)
    {
        lock (_syncRoot)
        {
            CheckDisposed();
            return _baseStream.Read(buffer, offset, count);
        }
    }

    public override int ReadByte()
    {
        lock (_syncRoot)
        {
            CheckDisposed();
            return _baseStream.ReadByte();
        }
    }

    public override void WriteByte(byte b)
    {
        lock (_syncRoot)
        {
            CheckDisposed();
            _baseStream.WriteByte(b);
        }
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        lock (_syncRoot)
        {
            CheckDisposed();
            return _baseStream.Seek(offset, origin);
        }
    }

    public override void SetLength(long newLength)
    {
        lock (_syncRoot)
        {
            CheckDisposed();
            _baseStream.SetLength(newLength);
        }
    }

    public override void Write(byte[] buf, int offset, int count)
    {
        lock (_syncRoot)
        {
            CheckDisposed();
            _baseStream.Write(buf, offset, count);
        }
    }

    public override void Flush()
    {
        lock (_syncRoot)
        {
            CheckDisposed();
            _baseStream.Flush();
        }
    }

    protected override void Dispose(bool disposing)
    {
        lock (_syncRoot)
        {
            try
            {
                if (disposing && _baseStream != null)
                    // close the underlying Stream
                    _baseStream.Close();
                // NOTE: We cannot set _syncRoot to null because it is used
                // on entry to every public method and property.
            }
            finally
            {
                base.Dispose(disposing);
                _baseStream = null;
            }
        }
    }

    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(_baseStream is null, typeof(Stream));
    }
}