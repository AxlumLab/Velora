// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;

namespace System.Windows.Baml2006;

internal class SharedStream : Stream
{
    private long _length;
    private long _offset;
    private long _position;
    private RefCount _refCount;

    public SharedStream(Stream baseStream)
    {
        ArgumentNullException.ThrowIfNull(baseStream);

        Initialize(baseStream, 0, baseStream.Length);
    }

    public SharedStream(Stream baseStream, long offset, long length)
    {
        ArgumentNullException.ThrowIfNull(baseStream);

        Initialize(baseStream, offset, length);
    }

    public virtual int SharedCount => _refCount.Value;

    public override bool CanRead
    {
        get
        {
            CheckDisposed();
            return BaseStream.CanRead;
        }
    }

    public override bool CanSeek => true;

    public override bool CanWrite
    {
        get
        {
#if true
            return false;
#else
            CheckDisposed();
            return _baseStream.CanWrite;
#endif
        }
    }

    public override long Length => _length;

    public override long Position
    {
        get => _position;
        set
        {
            if (value < 0 || value >= _length)
                throw new ArgumentOutOfRangeException(nameof(value), value, string.Empty);

            _position = value;
        }
    }

    public virtual bool IsDisposed => BaseStream == null;

    public Stream BaseStream { get; private set; }

    private void Initialize(Stream baseStream, long offset, long length)
    {
        if (!baseStream.CanSeek) throw new ArgumentException("can\u2019t seek on baseStream");

        ArgumentOutOfRangeException.ThrowIfNegative(offset);

        ArgumentOutOfRangeException.ThrowIfNegative(length);

        if (baseStream is SharedStream subStream)
        {
            BaseStream = subStream.BaseStream;
            _offset = offset + subStream._offset;
            _length = length;
            _refCount = subStream._refCount;
            _refCount.Value++;
        }
        else
        {
            BaseStream = baseStream;
            _offset = offset;
            _length = length;
            _refCount = new RefCount();
            _refCount.Value++;
        }
    }

    public override void Flush()
    {
        CheckDisposed();
        BaseStream.Flush();
    }

    public override int ReadByte()
    {
        CheckDisposed();

        var end = Math.Min(_position + 1, _length);

        int b;
        if (Sync())
        {
            b = BaseStream.ReadByte();
            _position = BaseStream.Position - _offset;
        }
        else
        {
            b = -1;
        }

        return b;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(offset, buffer.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, buffer.Length - count);

        CheckDisposed();

        var end = Math.Min(_position + count, _length);

        var bytesRead = 0;

        if (Sync())
        {
            bytesRead = BaseStream.Read(buffer, offset, (int)(end - _position));
            _position = BaseStream.Position - _offset;
        }

        return bytesRead;
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
#if true
        throw new NotSupportedException();
#else
        if(buffer == null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        if(offset < 0 || offset >= buffer.Length) {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        if((offset + count) > buffer.Length) {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        CheckDisposed(); 
            
        long end = Math.Min(_position + count, _length);

        if (Sync())
        {
            _baseStream.Write(buffer, offset, (int)(end - _position));
            _position = _baseStream.Position - _offset;
        }
#endif
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        var newPosition = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => _length + offset,
            _ => throw new InvalidEnumArgumentException(nameof(origin), (int)origin, typeof(SeekOrigin))
        };
        if (newPosition < 0 || newPosition >= _length)
            throw new ArgumentOutOfRangeException(nameof(offset), offset, string.Empty);

        CheckDisposed();

        _position = newPosition;

        return _position;
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            if (BaseStream != null)
            {
                _refCount.Value--;
                if (_refCount.Value < 1) BaseStream.Close();
                _refCount = null;
                BaseStream = null;
            }

        base.Dispose(disposing);
    }

    private void CheckDisposed()
    {
        if (IsDisposed) throw new ObjectDisposedException("BaseStream");
    }

    private bool Sync()
    {
        Debug.Assert(BaseStream != null, "Stream has already been disposed");

        if (_position >= 0 && _position < _length)
        {
            if (_position + _offset != BaseStream.Position)
                BaseStream.Seek(_offset + _position, SeekOrigin.Begin);
            return true;
        }

        return false;
    }

    private class RefCount
    {
        public int Value;
    }
}