// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//   This class provides file versioning support for streams provided by 
//   IDataTransform implementations.

using System.IO;

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class VersionedStream : Stream
{
    private readonly VersionedStreamOwner _versionOwner;

    internal VersionedStream(Stream baseStream, VersionedStreamOwner versionOwner)
    {
        ArgumentNullException.ThrowIfNull(baseStream);
        ArgumentNullException.ThrowIfNull(versionOwner);

        BaseStream = baseStream;
        _versionOwner = versionOwner;
    }

    protected VersionedStream(Stream baseStream)
    {
        ArgumentNullException.ThrowIfNull(baseStream);

        BaseStream = baseStream;

        // we are actually a VersionedStreamOwner
        _versionOwner = (VersionedStreamOwner)this;
    }

    public override long Position
    {
        get
        {
            CheckDisposed();
            return BaseStream.Position;
        }
        set => Seek(value, SeekOrigin.Begin);
    }

    public override long Length
    {
        get
        {
            CheckDisposed();
            return BaseStream.Length;
        }
    }

    public override bool CanRead => BaseStream != null && BaseStream.CanRead && _versionOwner.IsReadable;

    public override bool CanSeek => BaseStream != null && BaseStream.CanSeek && _versionOwner.IsReadable;

    public override bool CanWrite => BaseStream != null && BaseStream.CanWrite && _versionOwner.IsUpdatable;

    protected Stream BaseStream { get; private set; }

    public override int Read(byte[] buffer, int offset, int count)
    {
        CheckDisposed();

        // ReadAttempt accepts an optional boolean.  If this is true, that means
        // we are expecting a legal FormatVersion to exist and that it is readable by our
        // code version.  We do not want to force this check if we are empty.
        _versionOwner.ReadAttempt(BaseStream.Length > 0);
        return BaseStream.Read(buffer, offset, count);
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        CheckDisposed();
        _versionOwner.WriteAttempt();
        BaseStream.Write(buffer, offset, count);
    }

    public override int ReadByte()
    {
        CheckDisposed();

        // ReadAttempt accepts an optional boolean.  If this is true, that means
        // we are expecting a legal FormatVersion to exist and that it is readable by our
        // code version.  We do not want to force this check if we are empty.
        _versionOwner.ReadAttempt(BaseStream.Length > 0);
        return BaseStream.ReadByte();
    }

    public override void WriteByte(byte b)
    {
        CheckDisposed();
        _versionOwner.WriteAttempt();
        BaseStream.WriteByte(b);
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposed();
        return BaseStream.Seek(offset, origin);
    }

    public override void SetLength(long newLength)
    {
        CheckDisposed();

        ArgumentOutOfRangeException.ThrowIfNegative(newLength);

        _versionOwner.WriteAttempt();
        BaseStream.SetLength(newLength);
    }

    public override void Flush()
    {
        CheckDisposed();
        BaseStream.Flush();
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && BaseStream != null) BaseStream.Close();
        }
        finally
        {
            BaseStream = null;
            base.Dispose(disposing);
        }
    }

    protected void CheckDisposed()
    {
        if (BaseStream == null)
            throw new ObjectDisposedException(null, SR.StreamObjectDisposed);
    }
}