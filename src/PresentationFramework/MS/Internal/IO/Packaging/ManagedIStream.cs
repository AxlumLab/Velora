// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//              Implements an IStream component initialized from an
//              object of type System.IO.Stream.
//

using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using MS.Win32;
using System;
using SR = System.Windows.SR;
// for Marshal, COMException, etc.
// for IStream
// for ExceptionStringTable

// for NativeMethods

namespace MS.Internal.IO.Packaging;

// The class ManagedIStream is not COM-visible. Its purpose is to be able to invoke COM interfaces
// from managed code rather than the contrary.
internal class ManagedIStream : IStream
{
    private readonly Stream _ioStream;

    internal ManagedIStream(Stream ioStream)
    {
        ArgumentNullException.ThrowIfNull(ioStream);
        _ioStream = ioStream;
    }

    void IStream.Read(byte[] buffer, int bufferSize, IntPtr bytesReadPtr)
    {
        var bytesRead = _ioStream.Read(buffer, 0, bufferSize);
        if (bytesReadPtr != IntPtr.Zero) Marshal.WriteInt32(bytesReadPtr, bytesRead);
    }

    void IStream.Seek(long offset, int origin, IntPtr newPositionPtr)
    {
        var seekOrigin = origin switch
        {
            NativeMethods.STREAM_SEEK_SET => SeekOrigin.Begin,
            NativeMethods.STREAM_SEEK_CUR => SeekOrigin.Current,
            NativeMethods.STREAM_SEEK_END => SeekOrigin.End,
            _ => throw new ArgumentOutOfRangeException(nameof(origin))
        };
        var position = _ioStream.Seek(offset, seekOrigin);

        // Dereference newPositionPtr and assign to the pointed location.
        if (newPositionPtr != IntPtr.Zero) Marshal.WriteInt64(newPositionPtr, position);
    }

    void IStream.SetSize(long libNewSize)
    {
        _ioStream.SetLength(libNewSize);
    }

    void IStream.Stat(out STATSTG streamStats, int grfStatFlag)
    {
        streamStats = new STATSTG
        {
            type = NativeMethods.STGTY_STREAM,
            cbSize = _ioStream.Length,

            // Return access information in grfMode.
            grfMode = 0 // default value for each flag will be false
        };
        if (_ioStream.CanRead && _ioStream.CanWrite)
            streamStats.grfMode |= NativeMethods.STGM_READWRITE;
        else if (_ioStream.CanRead)
            streamStats.grfMode |= NativeMethods.STGM_READ;
        else if (_ioStream.CanWrite)
            streamStats.grfMode |= NativeMethods.STGM_WRITE;
        else
            // A stream that is neither readable nor writable is a closed stream.
            // Note the use of an exception that is known to the interop marshaller
            // (unlike ObjectDisposedException).
            throw new IOException(SR.StreamObjectDisposed);
    }

    void IStream.Write(byte[] buffer, int bufferSize, IntPtr bytesWrittenPtr)
    {
        _ioStream.Write(buffer, 0, bufferSize);
        if (bytesWrittenPtr != IntPtr.Zero)
            // If fewer than bufferSize bytes had been written, an exception would
            // have been thrown, so it can be assumed we wrote bufferSize bytes.
            Marshal.WriteInt32(bytesWrittenPtr, bufferSize);
    }

    void IStream.Clone(out IStream streamCopy)
    {
        streamCopy = null;
        throw new NotSupportedException();
    }

    void IStream.CopyTo(IStream targetStream, long bufferSize, IntPtr buffer, IntPtr bytesWrittenPtr)
    {
        throw new NotSupportedException();
    }

    void IStream.Commit(int flags)
    {
        throw new NotSupportedException();
    }

    void IStream.LockRegion(long offset, long byteCount, int lockType)
    {
        throw new NotSupportedException();
    }

    void IStream.Revert()
    {
        throw new NotSupportedException();
    }

    void IStream.UnlockRegion(long offset, long byteCount, int lockType)
    {
        throw new NotSupportedException();
    }
}