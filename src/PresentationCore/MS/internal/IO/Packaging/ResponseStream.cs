// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//  Description:    Exists so that the gc lifetime for the container
//                  and the webresponse are shared.
//
//                  This wrapper is returned for any PackWebResponse satisified
//                  with a container.  It ensures that the container lives until
//                  the stream is closed because we are unaware of the lifetime of
//                  the stream and the client is unaware of the existence of the
//                  container.
//
//                  Container is never closed because it may be used by other
//                  responses.
//
//                  12/11/03 - brucemac - adapted from ResponseStream
//                  15/10/04 - brucemac - adapted from ContainerResponseStream

using System.IO;
using System.IO.Packaging;
using MS.Utility;
// for PackWebResponse

namespace MS.Internal.IO.Packaging;

internal class ResponseStream : Stream
{
    private bool _closed; // prevent recursion
    private Package _container; // container to release when we are closed
    private Stream _innerStream; // stream we are emulating
    private Stream _owningStream; // stream under the _innerStream when opening a Part
    private PackWebResponse _response; // packWebResponse we can consult for reliable length

    internal ResponseStream(Stream s, PackWebResponse response, Stream owningStream, Package container)
    {
        Debug.Assert(container != null, "Logic error: use other constructor for full package request streams");
        Debug.Assert(owningStream != null, "Logic error: use other constructor for full package request streams");
        Init(s, response, owningStream, container);
    }

    internal ResponseStream(Stream s, PackWebResponse response)
    {
        Init(s, response, null, null);
    }


    public override bool CanRead => !_closed && _innerStream.CanRead;

    public override bool CanSeek => !_closed && _innerStream.CanSeek;

    public override bool CanWrite => !_closed && _innerStream.CanWrite;

    public override long Position
    {
        get
        {
            CheckDisposed();
            return _innerStream.Position;
        }
        set
        {
            CheckDisposed();
            _innerStream.Position = value;
        }
    }

    public override long Length
    {
        get
        {
            CheckDisposed();

            // inner stream should always know its length because it's based on a local file
            // or because it's on a NetStream that can fake this
            return _innerStream.Length;
        }
    }

    private void Init(Stream s, PackWebResponse response, Stream owningStream, Package container)
    {
        Debug.Assert(s != null, "Logic error: base stream cannot be null");
        Debug.Assert(response != null, "Logic error: response cannot be null");

        _innerStream = s;
        _response = response;
        _owningStream = owningStream;
        _container = container;
    }


    public override int Read(byte[] buffer, int offset, int count)
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Level.Verbose,
            EventTrace.Event.WClientDRXReadStreamBegin, count);

        CheckDisposed();

        var rslt = _innerStream.Read(buffer, offset, count);

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Level.Verbose,
            EventTrace.Event.WClientDRXReadStreamEnd, rslt);

        return rslt;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposed();
        return _innerStream.Seek(offset, origin);
    }

    public override void SetLength(long newLength)
    {
        CheckDisposed();
        _innerStream.SetLength(newLength);
    }

    public override void Write(byte[] buf, int offset, int count)
    {
        CheckDisposed();
        _innerStream.Write(buf, offset, count);
    }

    public override void Flush()
    {
        CheckDisposed();
        _innerStream.Flush();
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !_closed)
            {
#if DEBUG
                if (PackWebRequestFactory._traceSwitch.Enabled)
                    Trace.TraceInformation("ContainerResponseStream.Dispose(bool)");
#endif
                _container = null;

                // close the Part or NetStream
                _innerStream.Close();

                // in this case, the innerStream was the part so this is the NetStream
                _owningStream?.Close();
            }
        }
        finally
        {
            _innerStream = null;
            _owningStream = null;
            _response = null;
            _closed = true;
            base.Dispose(disposing);
        }
    }

    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(_closed, typeof(ResponseStream));
    }
}