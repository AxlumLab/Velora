// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using MS.Internal;
using MS.Win32;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media;

[StructLayout(LayoutKind.Sequential)]
internal struct StreamDescriptor
{
    internal delegate void Dispose(ref StreamDescriptor pSD);

    internal delegate int Read(ref StreamDescriptor pSD, IntPtr buffer, uint cb, out uint cbRead);

    internal unsafe delegate int Seek(ref StreamDescriptor pSD, long offset, uint origin, long* plibNewPostion);

    internal delegate int Stat(ref StreamDescriptor pSD, out STATSTG statstg, uint grfStatFlag);

    internal delegate int Write(ref StreamDescriptor pSD,
        [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] byte[] buffer, uint cb, out uint cbWritten);

    internal delegate int CopyTo(ref StreamDescriptor pSD, IntPtr pstm, long cb, out long cbRead, out long cbWritten);

    internal delegate int SetSize(ref StreamDescriptor pSD, long value);

    internal delegate int Revert(ref StreamDescriptor pSD);

    internal delegate int Commit(ref StreamDescriptor pSD, uint grfCommitFlags);

    internal delegate int LockRegion(ref StreamDescriptor pSD, long libOffset, long cb, uint dwLockType);

    internal delegate int UnlockRegion(ref StreamDescriptor pSD, long libOffset, long cb, uint dwLockType);

    internal delegate int Clone(ref StreamDescriptor pSD, out IntPtr stream);

    internal delegate int CanWrite(ref StreamDescriptor pSD, out bool canWrite);

    internal delegate int CanSeek(ref StreamDescriptor pSD, out bool canSeek);

    internal Dispose pfnDispose;
    internal Read pfnRead;

    internal Seek pfnSeek;

    internal Stat pfnStat;
    internal Write pfnWrite;

    internal CopyTo pfnCopyTo;

    internal SetSize pfnSetSize;
    internal Commit pfnCommit;
    internal Revert pfnRevert;
    internal LockRegion pfnLockRegion;
    internal UnlockRegion pfnUnlockRegion;
    internal Clone pfnClone;
    internal CanWrite pfnCanWrite;
    internal CanSeek pfnCanSeek;

    internal static void StaticDispose(ref StreamDescriptor pSD)
    {
        Debug.Assert((IntPtr)pSD.m_handle != IntPtr.Zero,
            "If this asserts fires: why is it firing. It might be legal in future.");
        var sais = (StreamAsIStream)pSD.m_handle.Target;
        pSD.m_handle.Free();
    }

    internal GCHandle m_handle;
}

internal static class StaticPtrs
{
    internal static StreamDescriptor.Dispose pfnDispose;
    internal static StreamDescriptor.Read pfnRead;

    internal static StreamDescriptor.Seek pfnSeek;

    internal static StreamDescriptor.Stat pfnStat;
    internal static StreamDescriptor.Write pfnWrite;

    internal static StreamDescriptor.CopyTo pfnCopyTo;

    internal static StreamDescriptor.SetSize pfnSetSize;
    internal static StreamDescriptor.Commit pfnCommit;
    internal static StreamDescriptor.Revert pfnRevert;
    internal static StreamDescriptor.LockRegion pfnLockRegion;
    internal static StreamDescriptor.UnlockRegion pfnUnlockRegion;
    internal static StreamDescriptor.Clone pfnClone;
    internal static StreamDescriptor.CanWrite pfnCanWrite;
    internal static StreamDescriptor.CanSeek pfnCanSeek;

    static StaticPtrs()
    {
        pfnDispose = StreamDescriptor.StaticDispose;

        pfnClone = StreamAsIStream.Clone;
        pfnCommit = StreamAsIStream.Commit;
        pfnCopyTo = StreamAsIStream.CopyTo;
        pfnLockRegion = StreamAsIStream.LockRegion;
        pfnRead = StreamAsIStream.Read;
        pfnRevert = StreamAsIStream.Revert;
        unsafe
        {
            pfnSeek = StreamAsIStream.Seek;
        }

        pfnSetSize = StreamAsIStream.SetSize;
        pfnStat = StreamAsIStream.Stat;
        pfnUnlockRegion = StreamAsIStream.UnlockRegion;
        pfnWrite = StreamAsIStream.Write;
        pfnCanWrite = StreamAsIStream.CanWrite;
        pfnCanSeek = StreamAsIStream.CanSeek;
    }
}

internal class StreamAsIStream
{
    private const int STREAM_SEEK_SET = 0x0;
    private const int STREAM_SEEK_CUR = 0x1;
    private const int STREAM_SEEK_END = 0x2;

    protected Stream dataStream;
    private Exception _lastException;

    // to support seeking ahead of the stream length...
    private long virtualPosition = -1;

    private StreamAsIStream(Stream dataStream)
    {
        this.dataStream = dataStream;
    }

    private void ActualizeVirtualPosition()
    {
        if (virtualPosition == -1) return;

        if (virtualPosition > dataStream.Length) dataStream.SetLength(virtualPosition);

        dataStream.Position = virtualPosition;

        virtualPosition = -1;
    }

    public int Clone(out IntPtr stream)
    {
        stream = IntPtr.Zero;

        try
        {
            Verify();
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.E_NOTIMPL;
    }

    public int Commit(uint grfCommitFlags)
    {
        try
        {
            Verify();
            dataStream.Flush();
            // Extend the length of the file if needed.
            ActualizeVirtualPosition();
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    public int CopyTo(IntPtr /* IStream */ pstm, long cb, out long cbRead, out long cbWritten)
    {
        var hr = NativeMethods.S_OK;

        uint bufsize = 4096; // one page

        var buffer = new byte[bufsize];

        cbWritten = 0;
        cbRead = 0;

        try
        {
            Verify();

            while (cbWritten < cb)
            {
                var toRead = bufsize;

                if (cbWritten + toRead > cb) toRead = (uint)(cb - cbWritten);


                hr = Read(buffer.AsSpan(0, (int)toRead), out var read);

                if (read == 0) break;

                cbRead += read;


                hr = MILIStreamWrite(pstm, buffer, read, out var written);

                if (written != read) return hr;

                cbWritten += read;
            }
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return hr;
    }

    public int LockRegion(long libOffset, long cb, uint dwLockType)
    {
        try
        {
            Verify();
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.E_NOTIMPL;
    }

    public int Read(Span<byte> buffer, out uint cbRead)
    {
        cbRead = 0;

        try
        {
            Verify();
            ActualizeVirtualPosition();

            cbRead = (uint)dataStream.Read(buffer);
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    public int Revert()
    {
        try
        {
            Verify();
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.E_NOTIMPL;
    }

    public unsafe int Seek(long offset, uint origin, long* plibNewPostion)
    {
        try
        {
            Verify();
            var pos = virtualPosition;

            if (virtualPosition == -1) pos = dataStream.Position;
            var len = dataStream.Length;

            switch (origin)
            {
                case STREAM_SEEK_SET:
                    if (offset <= len)
                    {
                        dataStream.Position = offset;
                        virtualPosition = -1;
                    }
                    else
                    {
                        virtualPosition = offset;
                    }

                    break;
                case STREAM_SEEK_END:
                    if (offset <= 0)
                    {
                        dataStream.Position = len + offset;
                        virtualPosition = -1;
                    }
                    else
                    {
                        virtualPosition = len + offset;
                    }

                    break;
                case STREAM_SEEK_CUR:
                    if (offset + pos <= len)
                    {
                        dataStream.Position = pos + offset;
                        virtualPosition = -1;
                    }
                    else
                    {
                        virtualPosition = offset + pos;
                    }

                    break;
            }

            if (plibNewPostion != null)
            {
                if (virtualPosition != -1)
                    *plibNewPostion = virtualPosition;
                else
                    *plibNewPostion = dataStream.Position;
            }
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    public int SetSize(long value)
    {
        try
        {
            Verify();

            dataStream.SetLength(value);
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    public int Stat(out STATSTG statstg, uint grfStatFlag)
    {
        STATSTG statstgOut = new();
        statstg = statstgOut;

        try
        {
            Verify();

            statstgOut.type = 2; // STGTY_STREAM
            statstgOut.cbSize = dataStream.Length;
            statstgOut.grfLocksSupported = 2; //LOCK_EXCLUSIVE
            statstgOut.pwcsName = null;
            statstg = statstgOut;
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    public int UnlockRegion(long libOffset, long cb, uint dwLockType)
    {
        try
        {
            Verify();
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.E_NOTIMPL;
    }

    public int Write(byte[] buffer, uint cb, out uint cbWritten)
    {
        cbWritten = 0;

        try
        {
            Verify();

            ActualizeVirtualPosition();

            dataStream.Write(buffer, 0, (int)cb);

            cbWritten = cb;
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    public int CanWrite(out bool canWrite)
    {
        canWrite = false;

        try
        {
            Verify();

            canWrite = dataStream.CanWrite;
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    public int CanSeek(out bool canSeek)
    {
        canSeek = false;

        try
        {
            Verify();

            canSeek = dataStream.CanSeek;
        }
        catch (Exception e)
        {
            // store the last exception
            _lastException = e;
            return SecurityHelper.GetHRForException(e);
        }

        return NativeMethods.S_OK;
    }

    private void Verify()
    {
        if (dataStream == null) throw new ObjectDisposedException(SR.Media_StreamClosed);
    }

    internal static StreamAsIStream FromSD(ref StreamDescriptor sd)
    {
        Debug.Assert((IntPtr)sd.m_handle != IntPtr.Zero, "Stream is disposed.");
        var handle = sd.m_handle;
        return (StreamAsIStream)handle.Target;
    }

    internal static int Clone(ref StreamDescriptor pSD, out IntPtr stream)
    {
        return FromSD(ref pSD).Clone(out stream);
    }

    internal static int Commit(ref StreamDescriptor pSD, uint grfCommitFlags)
    {
        return FromSD(ref pSD).Commit(grfCommitFlags);
    }

    internal static int CopyTo(ref StreamDescriptor pSD, IntPtr pstm, long cb, out long cbRead, out long cbWritten)
    {
        return FromSD(ref pSD).CopyTo(pstm, cb, out cbRead, out cbWritten);
    }

    internal static int LockRegion(ref StreamDescriptor pSD, long libOffset, long cb, uint dwLockType)
    {
        return FromSD(ref pSD).LockRegion(libOffset, cb, dwLockType);
    }

    internal static unsafe int Read(ref StreamDescriptor pSD, IntPtr buffer, uint cb, out uint cbRead)
    {
        var span = new Span<byte>(buffer.ToPointer(), (int)cb);
        return FromSD(ref pSD).Read(span, out cbRead);
    }

    internal static int Revert(ref StreamDescriptor pSD)
    {
        return FromSD(ref pSD).Revert();
    }

    internal static unsafe int Seek(ref StreamDescriptor pSD, long offset, uint origin, long* plibNewPostion)
    {
        return FromSD(ref pSD).Seek(offset, origin, plibNewPostion);
    }

    internal static int SetSize(ref StreamDescriptor pSD, long value)
    {
        return FromSD(ref pSD).SetSize(value);
    }

    internal static int Stat(ref StreamDescriptor pSD, out STATSTG statstg, uint grfStatFlag)
    {
        return FromSD(ref pSD).Stat(out statstg, grfStatFlag);
    }

    internal static int UnlockRegion(ref StreamDescriptor pSD, long libOffset, long cb, uint dwLockType)
    {
        return FromSD(ref pSD).UnlockRegion(libOffset, cb, dwLockType);
    }

    internal static int Write(ref StreamDescriptor pSD, byte[] buffer, uint cb, out uint cbWritten)
    {
        return FromSD(ref pSD).Write(buffer, cb, out cbWritten);
    }

    internal static int CanWrite(ref StreamDescriptor pSD, out bool canWrite)
    {
        return FromSD(ref pSD).CanWrite(out canWrite);
    }

    internal static int CanSeek(ref StreamDescriptor pSD, out bool canSeek)
    {
        return FromSD(ref pSD).CanSeek(out canSeek);
    }

    // Takes an IStream that is potentially not seekable and returns
    // a seekable memory stream that is a copy of it.
    internal static IntPtr IStreamMemoryFrom(IntPtr comStream)
    {
        var pIStream = IntPtr.Zero;

        using (FactoryMaker myFactory = new())
        {
            if (HRESULT.Failed(
                    UnsafeNativeMethods.WICImagingFactory.CreateStream(myFactory.ImagingFactoryPtr, out pIStream)))
                return IntPtr.Zero;

            if (HRESULT.Failed(UnsafeNativeMethods.WICStream.InitializeFromIStream(pIStream, comStream)))
            {
                UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref pIStream);

                return IntPtr.Zero;
            }
        }

        return pIStream;
    }

    internal static IntPtr IStreamFrom(IntPtr memoryBuffer, int bufferSize)
    {
        var pIStream = IntPtr.Zero;

        using (FactoryMaker myFactory = new())
        {
            if (HRESULT.Failed(
                    UnsafeNativeMethods.WICImagingFactory.CreateStream(myFactory.ImagingFactoryPtr, out pIStream)))
                return IntPtr.Zero;

            if (HRESULT.Failed(
                    UnsafeNativeMethods.WICStream.InitializeFromMemory(pIStream, memoryBuffer, (uint)bufferSize)))
            {
                UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref pIStream);

                return IntPtr.Zero;
            }
        }

        return pIStream;
    }

    internal static IntPtr IStreamFrom(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var pStream = IntPtr.Zero;

        StreamAsIStream sais = new(stream);
        StreamDescriptor sd = new()
        {
            pfnDispose = StaticPtrs.pfnDispose,

            pfnClone = StaticPtrs.pfnClone,
            pfnCommit = StaticPtrs.pfnCommit,
            pfnCopyTo = StaticPtrs.pfnCopyTo,
            pfnLockRegion = StaticPtrs.pfnLockRegion,
            pfnRead = StaticPtrs.pfnRead,
            pfnRevert = StaticPtrs.pfnRevert
        };
        sd.pfnSeek = StaticPtrs.pfnSeek;
        sd.pfnSetSize = StaticPtrs.pfnSetSize;
        sd.pfnStat = StaticPtrs.pfnStat;
        sd.pfnUnlockRegion = StaticPtrs.pfnUnlockRegion;
        sd.pfnWrite = StaticPtrs.pfnWrite;
        sd.pfnCanWrite = StaticPtrs.pfnCanWrite;
        sd.pfnCanSeek = StaticPtrs.pfnCanSeek;

        sd.m_handle = GCHandle.Alloc(sais, GCHandleType.Normal);

        HRESULT.Check(UnsafeNativeMethods.MilCoreApi.MILCreateStreamFromStreamDescriptor(ref sd, out pStream));

        return pStream;
    }

#if WPF_XPLAT
    private static int MILIStreamWrite(IntPtr pStream, byte[] buffer, uint cb, out uint cbWritten)
    {
        VeloraWin32Trace.LogUnimplemented("milcore!MILIStreamWrite");
        cbWritten = default;
        return default;
    }
#else
    [DllImport(DllImport.MilCore)]//CASRemoval:
    private static extern int /* HRESULT */ MILIStreamWrite(IntPtr pStream, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex
 = 2)]byte[] buffer, uint cb, out uint cbWritten);
#endif
}