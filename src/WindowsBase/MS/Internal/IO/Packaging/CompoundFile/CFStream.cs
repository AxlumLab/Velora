// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//   Stream interface for manipulating data within a container stream.

using System.ComponentModel;
using System.IO;
using System.IO.Packaging;

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class CFStream : Stream
{
    private readonly FileAccess access;

    private readonly StreamInfo backReference;

    private IStream _safeIStream;

    // Constructors
    internal CFStream(
        IStream underlyingStream,
        FileAccess openAccess,
        StreamInfo creator)
    {
        _safeIStream = underlyingStream;
        access = openAccess;
        backReference = creator;
    }

    public override bool CanRead =>
        !StreamDisposed && (FileAccess.Read == (access & FileAccess.Read) ||
                            FileAccess.ReadWrite == (access & FileAccess.ReadWrite));

    public override bool CanSeek =>
        // OLE32 DocFiles on local disk always seekable
        !StreamDisposed; // unless it's disposed

    public override bool CanWrite =>
        !StreamDisposed && (FileAccess.Write == (access & FileAccess.Write) ||
                            FileAccess.ReadWrite == (access & FileAccess.ReadWrite));

    public override long Length
    {
        get
        {
            CheckDisposedStatus();


            // STATFLAG_NONAME required on IStream::Stat
            _safeIStream.Stat(out var streamStat, SafeNativeCompoundFileConstants.STATFLAG_NONAME);

            return streamStat.cbSize;
        }
    }

    public override long Position
    {
        get
        {
            CheckDisposedStatus();


            _safeIStream.Seek(
                0, // Offset of zero
                SafeNativeCompoundFileConstants.STREAM_SEEK_CUR,
                out var seekPos);

            return seekPos;
        }
        set
        {
            CheckDisposedStatus();

            if (!CanSeek) throw new NotSupportedException(SR.SetPositionNotSupported);


            _safeIStream.Seek(
                value, // given offset
                SafeNativeCompoundFileConstants.STREAM_SEEK_SET,
                out var seekPos);

            if (value != seekPos)
                throw new IOException(
                    SR.SeekFailed);
        }
    }

    // Check whether this Stream object is still valid.
    internal bool StreamDisposed => backReference.StreamInfoDisposed || null == _safeIStream;


    public override void Flush()
    {
        CheckDisposedStatus();
        _safeIStream.Commit(0);
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposedStatus();

        if (!CanSeek) throw new NotSupportedException(SR.SeekNotSupported);

        // 
        var translatedSeekOrigin = 0;

        switch (origin)
        {
            case SeekOrigin.Begin:
                translatedSeekOrigin = SafeNativeCompoundFileConstants.STREAM_SEEK_SET;
                if (0 > offset)
                    throw new ArgumentOutOfRangeException(nameof(offset),
                        SR.SeekNegative);
                break;
            case SeekOrigin.Current:
                translatedSeekOrigin = SafeNativeCompoundFileConstants.STREAM_SEEK_CUR;
                // Need to find the current seek pointer to see if we'll end
                //  up with a negative position.
                break;
            case SeekOrigin.End:
                translatedSeekOrigin = SafeNativeCompoundFileConstants.STREAM_SEEK_END;
                // Need to find the current seek pointer to see if we'll end
                //  up with a negative position.
                break;
            default:
                throw new InvalidEnumArgumentException("origin", (int)origin, typeof(SeekOrigin));
        }

        _safeIStream.Seek(offset, translatedSeekOrigin, out var seekPos);

        return seekPos;
    }

    public override void SetLength(long newLength)
    {
        CheckDisposedStatus();

        if (!CanWrite) throw new NotSupportedException(SR.SetLengthNotSupported);

        if (0 > newLength)
            throw new ArgumentOutOfRangeException(nameof(newLength),
                SR.StreamLengthNegative);

        _safeIStream.SetSize(newLength);

        // updating the stream pointer if the stream has been truncated.
        if (newLength < Position)
            Position = newLength;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        CheckDisposedStatus();

        PackagingUtilities.VerifyStreamReadArgs(this, buffer, offset, count);

        var read = 0;

        if (0 == offset) // Zero offset is typical case
        {
            _safeIStream.Read(buffer, count, out read);
        }
        else // Non-zero offset
        {
            // Read into local array and then copy it into the given buffer at
            //  the specified offset.
            var localBuffer = new byte[count];
            _safeIStream.Read(localBuffer, count, out read);

            if (read > 0)
                Array.Copy(localBuffer, 0, buffer, offset, read);
        }

        return read;
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        CheckDisposedStatus();

        PackagingUtilities.VerifyStreamWriteArgs(this, buffer, offset, count);

        var written = 0; // CLR guys have deemed this uninteresting?

        if (0 == offset) // Zero offset is typical case
        {
            _safeIStream.Write(buffer, count, out written);
        }
        else // Non-zero offset
        {
            // Copy from indicated offset to zero-based temp buffer
            var localBuffer = new byte[count];
            Array.Copy(buffer, offset, localBuffer, 0, count);
            _safeIStream.Write(localBuffer, count, out written);
        }

        if (count != written)
            throw new IOException(
                SR.WriteFailure);
    }


    // Check whether this Stream object is still valid.  If not, thrown an
    //  ObjectDisposedException.
    internal void CheckDisposedStatus()
    {
        if (StreamDisposed)
            throw new ObjectDisposedException(null, SR.StreamObjectDisposed);
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
                // As per CLR docs for Stream.Close, calls to close on dead stream produces no exceptions.
                if (null != _safeIStream)
                    // No need to call IStream.Commit, commiting at storage root level
                    //  is sufficient.
                    // Can't do Marshal.ReleaseComObject() here because there's only 
                    //  one COM ref for each RCW and there may be other users.
                    _safeIStream = null;
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}