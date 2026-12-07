// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.IO;
using System.Text;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Media;

internal class MediaEventsHelper : IInvokable
{
    private readonly DispatcherOperationCallback _bufferingEnded;

    private readonly UniqueEventHelper _bufferingEndedHelper = new();

    private readonly DispatcherOperationCallback _bufferingStarted;

    private readonly UniqueEventHelper _bufferingStartedHelper = new();

    private readonly DispatcherOperationCallback _mediaEnded;

    private readonly UniqueEventHelper _mediaEndedHelper = new();

    private readonly DispatcherOperationCallback _mediaFailed;

    private readonly UniqueEventHelper<ExceptionEventArgs> _mediaFailedHelper = new();

    private readonly DispatcherOperationCallback _mediaOpened;

    private readonly UniqueEventHelper _mediaOpenedHelper = new();

    private readonly DispatcherOperationCallback _mediaPrerolled;

    private readonly UniqueEventHelper _mediaPrerolledHelper = new();

    private readonly DispatcherOperationCallback _newFrame;

    private readonly UniqueEventHelper _newFrameHelper = new();

    private readonly DispatcherOperationCallback _scriptCommand;

    private readonly UniqueEventHelper<MediaScriptCommandEventArgs> _scriptCommandHelper = new();

    private Dispatcher _dispatcher;


    private MediaPlayer _sender;

    internal MediaEventsHelper(MediaPlayer mediaPlayer)
    {
        _mediaOpened = OnMediaOpened;
        DispatcherMediaOpened += _mediaOpened;

        _mediaFailed = OnMediaFailed;
        DispatcherMediaFailed += _mediaFailed;

        _mediaPrerolled = OnMediaPrerolled;
        DispatcherMediaPrerolled += _mediaPrerolled;

        _mediaEnded = OnMediaEnded;
        DispatcherMediaEnded += _mediaEnded;

        _bufferingStarted = OnBufferingStarted;
        DispatcherBufferingStarted += _bufferingStarted;

        _bufferingEnded = OnBufferingEnded;
        DispatcherBufferingEnded += _bufferingEnded;

        _scriptCommand = OnScriptCommand;
        DispatcherScriptCommand += _scriptCommand;

        _newFrame = OnNewFrame;
        DispatcherMediaNewFrame += _newFrame;

        SetSender(mediaPlayer);
    }


    void IInvokable.RaiseEvent(byte[] buffer, int cb)
    {
        const int S_OK = 0;

        var avEventType = AVEvent.AVMediaNone;
        var failureHr = S_OK;
        var size = 0;

        //
        // Minumum size is the event enum, the error hresult and two
        // string lengths (as integers)
        //
        size = sizeof(int) * 4;

        //
        // The data could be larger, that is benign, in the case that we have
        // strings appended it will be.
        //
        if (cb < size)
        {
            Debug.Assert(cb == size, "Invalid event packet");
            return;
        }

        MemoryStream memStream = new(buffer);

        using BinaryReader reader = new(memStream);
        //
        // Unpack the event and the errorHResult
        //
        avEventType = (AVEvent)reader.ReadUInt32();
        failureHr = (int)reader.ReadUInt32();

        switch (avEventType)
        {
            case AVEvent.AVMediaOpened:

                if (DispatcherMediaOpened != null)
                    _dispatcher.BeginInvoke(DispatcherPriority.Normal, DispatcherMediaOpened, null);
                break;

            case AVEvent.AVMediaFailed:

                RaiseMediaFailed(HRESULT.ConvertHRToException(failureHr));
                break;

            case AVEvent.AVMediaBufferingStarted:

                if (DispatcherBufferingStarted != null)
                    _dispatcher.BeginInvoke(DispatcherPriority.Normal, DispatcherBufferingStarted, null);
                break;

            case AVEvent.AVMediaBufferingEnded:

                if (DispatcherBufferingEnded != null)
                    _dispatcher.BeginInvoke(DispatcherPriority.Normal, DispatcherBufferingEnded, null);
                break;

            case AVEvent.AVMediaEnded:

                if (DispatcherMediaEnded != null)
                    _dispatcher.BeginInvoke(DispatcherPriority.Normal, DispatcherMediaEnded, null);
                break;

            case AVEvent.AVMediaPrerolled:

                if (DispatcherMediaPrerolled != null)
                    _dispatcher.BeginInvoke(DispatcherPriority.Normal, DispatcherMediaPrerolled, null);
                break;

            case AVEvent.AVMediaScriptCommand:

                HandleScriptCommand(reader);
                break;

            case AVEvent.AVMediaNewFrame:

                if (DispatcherMediaNewFrame != null)
                    //
                    // We set frame updates to background because media is high frequency and bandwidth enough
                    // to interfere dramatically with input.
                    //
                    _dispatcher.BeginInvoke(DispatcherPriority.Background, DispatcherMediaNewFrame, null);
                break;
        }
    }


    internal static void CreateMediaEventsHelper(MediaPlayer mediaPlayer,
        out MediaEventsHelper eventsHelper,
        out SafeMILHandle unmanagedProxy)
    {
        eventsHelper = new MediaEventsHelper(mediaPlayer);

#if WPF_XPLAT
        unmanagedProxy = null;
#else
        // Created with ref count = 1. Since this object does not hold on
        // to the unmanaged proxy, the lifetime is now controlled by whoever
        // called CreateMediaEventsHelper.
        unmanagedProxy = EventProxyWrapper.CreateEventProxyWrapper(eventsHelper);
#endif
    }


    internal void SetSender(MediaPlayer sender)
    {
        Debug.Assert(sender != null, "Sender is null");
        Debug.Assert(sender.Dispatcher != null, "Dispatcher is null");

        _sender = sender;
        _dispatcher = sender.Dispatcher;
    }

    internal event EventHandler<ExceptionEventArgs> MediaFailed
    {
        add => _mediaFailedHelper.AddEvent(value);
        remove => _mediaFailedHelper.RemoveEvent(value);
    }

    internal event EventHandler MediaOpened
    {
        add => _mediaOpenedHelper.AddEvent(value);
        remove => _mediaOpenedHelper.RemoveEvent(value);
    }

    internal event EventHandler MediaPrerolled
    {
        add => _mediaPrerolledHelper.AddEvent(value);
        remove => _mediaPrerolledHelper.RemoveEvent(value);
    }

    internal event EventHandler MediaEnded
    {
        add => _mediaEndedHelper.AddEvent(value);
        remove => _mediaEndedHelper.RemoveEvent(value);
    }

    internal event EventHandler BufferingStarted
    {
        add => _bufferingStartedHelper.AddEvent(value);
        remove => _bufferingStartedHelper.RemoveEvent(value);
    }

    internal event EventHandler BufferingEnded
    {
        add => _bufferingEndedHelper.AddEvent(value);
        remove => _bufferingEndedHelper.RemoveEvent(value);
    }

    internal event EventHandler<MediaScriptCommandEventArgs> ScriptCommand
    {
        add => _scriptCommandHelper.AddEvent(value);

        remove => _scriptCommandHelper.RemoveEvent(value);
    }

    internal event EventHandler NewFrame
    {
        add => _newFrameHelper.AddEvent(value);

        remove => _newFrameHelper.RemoveEvent(value);
    }

    internal void RaiseMediaFailed(Exception e)
    {
        if (DispatcherMediaFailed != null)
            _dispatcher.BeginInvoke(
                DispatcherPriority.Normal,
                DispatcherMediaFailed,
                new ExceptionEventArgs(e));
    }


    private
        void
        HandleScriptCommand(
            BinaryReader reader
        )
    {
        var parameterTypeLength = (int)reader.ReadUInt32();
        var parameterValueLength = (int)reader.ReadUInt32();

        if (DispatcherScriptCommand != null)
        {
            var parameterType = GetStringFromReader(reader, parameterTypeLength);
            var parameterValue = GetStringFromReader(reader, parameterValueLength);

            _dispatcher.BeginInvoke(
                DispatcherPriority.Normal,
                DispatcherScriptCommand,
                new MediaScriptCommandEventArgs(
                    parameterType,
                    parameterValue));
        }
    }

    private
        string
        GetStringFromReader(
            BinaryReader reader,
            int stringLength
        )
    {
        //
        // Set the initial capacity of the string builder to stringLength
        //
        StringBuilder stringBuilder = new(stringLength)
        {
            //
            // Also set the actual length, this allows the string to be indexed
            // to that point.
            //
            Length = stringLength
        };

        for (var i = 0; i < stringLength; i++) stringBuilder[i] = (char)reader.ReadUInt16();

        return stringBuilder.ToString();
    }

    private object OnMediaOpened(object o)
    {
        _mediaOpenedHelper.InvokeEvents(_sender, null);

        return null;
    }

    private object OnMediaPrerolled(object o)
    {
        _mediaPrerolledHelper.InvokeEvents(_sender, null);

        return null;
    }

    private object OnMediaEnded(object o)
    {
        _mediaEndedHelper.InvokeEvents(_sender, null);

        return null;
    }

    private object OnBufferingStarted(object o)
    {
        _bufferingStartedHelper.InvokeEvents(_sender, null);

        return null;
    }

    private object OnBufferingEnded(object o)
    {
        _bufferingEndedHelper.InvokeEvents(_sender, null);

        return null;
    }

    private object OnMediaFailed(object o)
    {
        var e = (ExceptionEventArgs)o;
        _mediaFailedHelper.InvokeEvents(_sender, e);

        return null;
    }

    private object OnScriptCommand(object o)
    {
        var e = (MediaScriptCommandEventArgs)o;

        _scriptCommandHelper.InvokeEvents(_sender, e);

        return null;
    }

    private object OnNewFrame(object e)
    {
        _newFrameHelper.InvokeEvents(_sender, null);

        return null;
    }

    private event DispatcherOperationCallback DispatcherMediaFailed;

    private event DispatcherOperationCallback DispatcherMediaOpened;

    private event DispatcherOperationCallback DispatcherMediaPrerolled;

    private event DispatcherOperationCallback DispatcherMediaEnded;

    private event DispatcherOperationCallback DispatcherBufferingStarted;

    private event DispatcherOperationCallback DispatcherBufferingEnded;

    private event DispatcherOperationCallback DispatcherScriptCommand;

    private event DispatcherOperationCallback DispatcherMediaNewFrame;
}