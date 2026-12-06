// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Implements a monitored stream so that all calls to the base stream
// can be intersected and thereby loading progress can be accurately measured.
//


using System.IO;
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Threading;
using MS.Internal.AppModel;
//DispatcherObject

namespace MS.Internal.Navigation;

// Implements a monitored stream so that all calls to the base stream
// can be intersected and thereby loading progress can be accurately measured.
internal class BindStream : Stream, IStreamInfo
{
    private const long _bytesInterval = 1024;
    private readonly Dispatcher _callbackDispatcher;
    private readonly IContentContainer _cc;
    private readonly Uri _uri;


    private long _bytesRead;
    private long _lastProgressEventByte;
    private long _maxBytes;

    internal BindStream(Stream stream, long maxBytes,
        Uri uri, IContentContainer cc, Dispatcher callbackDispatcher)
    {
        _bytesRead = 0;
        _maxBytes = maxBytes;
        _lastProgressEventByte = 0;
        Stream = stream;
        _uri = uri;
        _cc = cc;
        _callbackDispatcher = callbackDispatcher;
    }


    public override bool CanRead => Stream.CanRead;

    public override bool CanSeek => Stream.CanSeek;

    public override bool CanWrite => Stream.CanWrite;

    public override long Length => Stream.Length;

    public override long Position
    {
        get => Stream.Position;
        set => Stream.Position = value;
    }


    public Stream Stream { get; }

    //
    // Assembly which contains the stream data.
    //
    Assembly IStreamInfo.Assembly
    {
        get
        {
            Assembly assembly = null;
            if (Stream != null)
                if (Stream is IStreamInfo streamInfo)
                    assembly = streamInfo.Assembly;

            return assembly;
        }
    }


    private void UpdateNavigationProgress()
    {
        for (var numBytes = _lastProgressEventByte + _bytesInterval;
             numBytes <= _bytesRead;
             numBytes += _bytesInterval)
        {
            UpdateNavProgressHelper(numBytes);
            _lastProgressEventByte = numBytes;
        }

        if (_bytesRead == _maxBytes && _lastProgressEventByte < _maxBytes)
        {
            UpdateNavProgressHelper(_maxBytes);
            _lastProgressEventByte = _maxBytes;
        }
    }

    private void UpdateNavProgressHelper(long numBytes)
    {
        if (_callbackDispatcher != null && !_callbackDispatcher.CheckAccess())
            _callbackDispatcher.BeginInvoke(
                DispatcherPriority.Send,
                (DispatcherOperationCallback)delegate
                {
                    _cc.OnNavigationProgress(_uri, numBytes, _maxBytes);
                    return null;
                },
                null);
        else
            _cc.OnNavigationProgress(_uri, numBytes, _maxBytes);
    }


    public override IAsyncResult BeginRead(
        byte[] buffer,
        int offset,
        int count,
        AsyncCallback callback,
        object state
    )
    {
        return Stream.BeginRead(buffer, offset, count, callback, state);
    }

    public override IAsyncResult BeginWrite(
        byte[] buffer,
        int offset,
        int count,
        AsyncCallback callback,
        object state
    )
    {
        return Stream.BeginWrite(buffer, offset, count, callback, state);
    }

    public override void Close()
    {
        Stream.Close();

        // if current dispatcher is not the same as the dispatcher we should call back on,
        // post to the call back dispatcher.
        if (_callbackDispatcher != null && !_callbackDispatcher.CheckAccess())
            _callbackDispatcher.BeginInvoke(
                DispatcherPriority.Send,
                (DispatcherOperationCallback)delegate
                {
                    _cc.OnStreamClosed(_uri);
                    return null;
                },
                null);
        else
            _cc.OnStreamClosed(_uri);
    }

    public override int EndRead(
        IAsyncResult asyncResult
    )
    {
        return Stream.EndRead(asyncResult);
    }

    public override void EndWrite(
        IAsyncResult asyncResult
    )
    {
        Stream.EndWrite(asyncResult);
    }

    public override bool Equals(
        object obj
    )
    {
        return Stream.Equals(obj);
    }

    public override void Flush()
    {
        Stream.Flush();
    }

    public override int GetHashCode()
    {
        return Stream.GetHashCode();
    }

    /*/// <summary>
    // Do we want this method here?
    public new object GetLifetimeService()
    {
        return _stream.GetLifetimeService();
    }

    // Do we want this method here?
    public new Type GetType()
    {
        return _stream.GetType();
    }*/

    [ObsoleteAttribute("InitializeLifetimeService is obsolete.", false)]
    public override object InitializeLifetimeService()
    {
        return Stream.InitializeLifetimeService();
    }

    public override int Read(
        byte[] buffer,
        int offset,
        int count
    )
    {
        var bytes = Stream.Read(buffer, offset, count);
        _bytesRead += bytes;

        //File, http, stream resources all seem to pass in a valid maxbytes. 
        //Incase loading compressed container or asp files serving out content cause maxbytes
        //to be not known upfront or a webserver does not send a content length(does http spec mandate it), 
        //update the maxbytes dynamically here. Also if we reach the end of the download stream
        //force a NavigationProgress event with the last set of bytes and the final maxbytes value

        _maxBytes = _bytesRead > _maxBytes ? _bytesRead : _maxBytes;

        //Make sure the final notification is sent incase _maxBytes falls below the interval boundary
        if (_lastProgressEventByte + _bytesInterval <= _bytesRead ||
            bytes == 0)
            UpdateNavigationProgress();

        return bytes;
    }

    public override int ReadByte()
    {
        var val = Stream.ReadByte();
        if (val != -1)
        {
            _bytesRead++;
            _maxBytes = _bytesRead > _maxBytes ? _bytesRead : _maxBytes;
        }

        //Make sure the final notification is sent incase _maxBytes falls below the interval boundary
        if (_lastProgressEventByte + _bytesInterval <= _bytesRead ||
            val == -1)
            UpdateNavigationProgress();

        return val;
    }

    public override long Seek(
        long offset,
        SeekOrigin origin
    )
    {
        return Stream.Seek(offset, origin);
    }

    public override void SetLength(
        long value
    )
    {
        Stream.SetLength(value);
    }

    public override string ToString()
    {
        return Stream.ToString();
    }

    public override void Write(
        byte[] buffer,
        int offset,
        int count
    )
    {
        Stream.Write(buffer, offset, count);
    }

    public override void WriteByte(
        byte value
    )
    {
        Stream.WriteByte(value);
    }
}