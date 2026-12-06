// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.IO;
using System.Net.Cache;
using MS.Internal;

namespace System.Windows.Media.Imaging;

public sealed class LateBoundBitmapDecoder : BitmapDecoder
{
    private readonly RequestCachePolicy _requestCachePolicy;

    private bool _failed;


    private bool _isDownloading;

    private BitmapDecoder _realDecoder;

    internal LateBoundBitmapDecoder(
        Uri baseUri,
        Uri uri,
        Stream stream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        RequestCachePolicy requestCachePolicy
    )
        : base(true)
    {
        _baseUri = baseUri;
        _uri = uri;
        _stream = stream;
        _createOptions = createOptions;
        _cacheOption = cacheOption;
        _requestCachePolicy = requestCachePolicy;
        // Capture the XPS package origin at construction time so the
        // deferred BitmapDownload worker thread can enforce same-package
        // containment even after the ambient XpsLoadingContext has ended.
        _xpsPackageOrigin = XpsLoadingContext.ActivePackageUri;

        // Check to see if we need to download content off thread
        var uriToDecode = _baseUri != null ? new Uri(_baseUri, _uri) : _uri;
        if (uriToDecode != null)
            if (uriToDecode.Scheme == Uri.UriSchemeHttp ||
                uriToDecode.Scheme == Uri.UriSchemeHttps)
            {
                // Begin the download
                BitmapDownload.BeginDownload(this, uriToDecode, _requestCachePolicy, _stream);
                _isDownloading = true;
            }

        if (_stream != null && !_stream.CanSeek)
        {
            // Begin the download
            BitmapDownload.BeginDownload(this, uriToDecode, _requestCachePolicy, _stream);
            _isDownloading = true;
        }
    }


    public override BitmapPalette Palette
    {
        get
        {
            VerifyAccess();

            if (_isDownloading) return null;

            return Decoder.Palette;
        }
    }

    public override ReadOnlyCollection<ColorContext> ColorContexts
    {
        get
        {
            VerifyAccess();

            if (_isDownloading) return null;

            return Decoder.ColorContexts;
        }
    }

    public override BitmapSource Thumbnail
    {
        get
        {
            VerifyAccess();

            if (_isDownloading) return null;

            return Decoder.Thumbnail;
        }
    }


    public override BitmapCodecInfo CodecInfo
    {
        get
        {
            VerifyAccess();


            if (_isDownloading) return null;

            return Decoder.CodecInfo;
        }
    }

    public override ReadOnlyCollection<BitmapFrame> Frames
    {
        get
        {
            VerifyAccess();

            // If the content is still being downloaded, create a collection
            // with 1 item that will point to an empty bitmap
            if (_isDownloading)
            {
                if (_readOnlyFrames == null)
                {
                    _frames = new List<BitmapFrame>(1);
                    _frames.Add(
                        new BitmapFrameDecode(
                            0,
                            _createOptions,
                            _cacheOption,
                            this
                        )
                    );
                    _readOnlyFrames = new ReadOnlyCollection<BitmapFrame>(_frames);
                }

                return _readOnlyFrames;
            }

            return Decoder.Frames;
        }
    }

    public override BitmapSource Preview
    {
        get
        {
            VerifyAccess();

            if (_isDownloading) return null;

            return Decoder.Preview;
        }
    }

    public BitmapDecoder Decoder
    {
        get
        {
            VerifyAccess();

            if (_isDownloading || _failed) return null;

            EnsureDecoder();
            return _realDecoder;
        }
    }

    public override bool IsDownloading
    {
        get
        {
            VerifyAccess();
            return _isDownloading;
        }
    }


    private void EnsureDecoder()
    {
        if (_realDecoder == null)
        {
            _realDecoder = CreateFromUriOrStream(
                _baseUri,
                _uri,
                _stream,
                _createOptions & ~BitmapCreateOptions.DelayCreation,
                _cacheOption,
                _requestCachePolicy,
                true
            );

            // Check to see if someone already got the frames
            // If so, we need to ensure that the real decoder
            // references the same frame as the one we already created
            // Creating a new object would be bad.
            if (_readOnlyFrames != null)
            {
                _realDecoder.SetupFrames(null, _readOnlyFrames);

                //
                // The frames have been transfered to the real decoder, so we no
                // longer need them.
                //
                _readOnlyFrames = null;
                _frames = null;
            }
        }
    }

    internal object DownloadCallback(object arg)
    {
        var newStream = (Stream)arg;

        // Assert that we are able to seek the new stream
        Debug.Assert(newStream.CanSeek);

        _stream = newStream;

        // If we are not supposed to delay create, then ensure the decoder
        // otherwise it will be done on first access
        if ((_createOptions & BitmapCreateOptions.DelayCreation) == 0)
            try
            {
                EnsureDecoder();
            }
            catch (Exception e)
            {
                return ExceptionCallback(e);
            }

        _isDownloading = false;
        _downloadEvent.InvokeEvents(this, null);

        return null;
    }

    internal object ProgressCallback(object arg)
    {
        var percentComplete = (int)arg;

        _progressEvent.InvokeEvents(this, new DownloadProgressEventArgs(percentComplete));

        return null;
    }

    internal object ExceptionCallback(object arg)
    {
        _isDownloading = false;
        _failed = true;
        _failedEvent.InvokeEvents(this, new ExceptionEventArgs((Exception)arg));

        return null;
    }


    internal override void SealObject()
    {
        throw new NotImplementedException();
    }
}