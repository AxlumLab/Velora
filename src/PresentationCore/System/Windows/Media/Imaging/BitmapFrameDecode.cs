// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

internal sealed class BitmapFrameDecode : BitmapFrame
{
    private BitmapCacheOption _cacheOption;

    private BitmapCreateOptions _createOptions;

    private BitmapDecoder _decoder;

    private int _frameNumber;


    private BitmapSourceSafeMILHandle _frameSource;

    private bool _isColorContextCached;

    private bool _isMetadataCached;

    private bool _isThumbnailCached;


    // Used to propagate DownloadCompleted events for cloned BitmapFrameDecodes that are still downloading
    private WeakBitmapFrameDecodeEventSink _weakBitmapFrameDecodeEventSink;

    internal BitmapFrameDecode(
        int frameNumber,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        BitmapDecoder decoder
    ) : base(true)
    {
        _bitmapInit.BeginInit();
        _frameNumber = frameNumber;
        _isThumbnailCached = false;
        _isMetadataCached = false;
        _frameSource = null;

        Debug.Assert(decoder != null);
        _decoder = decoder;
        _syncObject = decoder.SyncObject;
        _createOptions = createOptions;
        _cacheOption = cacheOption;

        _bitmapInit.EndInit();

        if ((createOptions & BitmapCreateOptions.DelayCreation) != 0)
            DelayCreation = true;
        else
            FinalizeCreation();
    }

    internal BitmapFrameDecode(
        int frameNumber,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        BitmapFrameDecode frameDecode
    ) : base(true)
    {
        _bitmapInit.BeginInit();
        _frameNumber = frameNumber;
        WicSourceHandle = frameDecode.WicSourceHandle;
        IsSourceCached = frameDecode.IsSourceCached;
        CreationCompleted = frameDecode.CreationCompleted;
        _frameSource = frameDecode._frameSource;
        _decoder = frameDecode.Decoder;
        _syncObject = _decoder.SyncObject;
        _createOptions = createOptions;
        _cacheOption = cacheOption;

        _thumbnail = frameDecode._thumbnail;
        _isThumbnailCached = frameDecode._isThumbnailCached;
        _metadata = frameDecode._metadata;
        _isMetadataCached = frameDecode._isMetadataCached;
        _readOnlycolorContexts = frameDecode._readOnlycolorContexts;
        _isColorContextCached = frameDecode._isColorContextCached;

        _bitmapInit.EndInit();

        if ((createOptions & BitmapCreateOptions.DelayCreation) != 0)
            DelayCreation = true;
        else if (!CreationCompleted)
            FinalizeCreation();
        else
            UpdateCachedSettings();
    }

    internal BitmapFrameDecode(
        int frameNumber,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        LateBoundBitmapDecoder decoder
    ) : base(true)
    {
        _bitmapInit.BeginInit();
        _frameNumber = frameNumber;

        var pixels = new byte[4];

        var source = Create(
            1,
            1,
            96,
            96,
            PixelFormats.Pbgra32,
            null,
            pixels,
            4
        );

        WicSourceHandle = source.WicSourceHandle;

        Debug.Assert(decoder != null);
        _decoder = decoder;
        _createOptions = createOptions;
        _cacheOption = cacheOption;

        //
        // Hook the decoders download events
        //
        _decoder.DownloadCompleted += OnDownloadCompleted;
        _decoder.DownloadProgress += OnDownloadProgress;
        _decoder.DownloadFailed += OnDownloadFailed;

        _bitmapInit.EndInit();
    }

    private BitmapFrameDecode() : base(true)
    {
    }


    public override Uri BaseUri
    {
        get
        {
            ReadPreamble();
            return _decoder._baseUri;
        }
        set => WritePreamble();
        // Nothing to do here.
    }


    public override BitmapSource Thumbnail
    {
        get
        {
            ReadPreamble();
            EnsureThumbnail();
            return _thumbnail;
        }
    }

    public override ImageMetadata Metadata
    {
        get
        {
            ReadPreamble();
            return InternalMetadata;
        }
    }

    public override BitmapDecoder Decoder
    {
        get
        {
            ReadPreamble();
            return _decoder;
        }
    }

    public override ReadOnlyCollection<ColorContext> ColorContexts
    {
        get
        {
            ReadPreamble();
            if (!_isColorContextCached && !IsDownloading)
            {
                EnsureSource();

                lock (_syncObject)
                {
                    var colorContextList = ColorContext.GetColorContextsHelper(GetColorContexts);

                    if (colorContextList != null)
                        _readOnlycolorContexts = new ReadOnlyCollection<ColorContext>(colorContextList);

                    _isColorContextCached = true;
                }
            }

            return _readOnlycolorContexts;
        }
    }

    public override bool IsDownloading
    {
        get
        {
            ReadPreamble();
            return Decoder.IsDownloading;
        }
    }

    //
    // Workaround for a change caused by a bug fix, CopyCommon checks this property when
    // copying the delegates attached to events.
    // Default implementation in BitmapSource, see comments in BitmapSource.cs for details.
    //
    internal override bool ShouldCloneEventDelegates => false;

    internal override BitmapMetadata InternalMetadata
    {
        get
        {
            // Demand Site Of Origin on the URI before usage of metadata.
            CheckIfSiteOfOrigin();

            if (!_isMetadataCached && !IsDownloading)
            {
                EnsureSource();

                var /* IWICMetadataQueryReader */
                    metadata = IntPtr.Zero;

                lock (_syncObject)
                {
                    // Check if there is embedded metadata or not
                    var hr = UnsafeNativeMethods.WICBitmapFrameDecode.GetMetadataQueryReader(
                        _frameSource,
                        out metadata
                    );

                    if (hr != (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION) HRESULT.Check(hr);
                }

                if (metadata != IntPtr.Zero)
                {
                    SafeMILHandle metadataHandle = new(metadata);

                    _metadata = new BitmapMetadata(metadataHandle, true,
                        _decoder != null ? _decoder.IsMetadataFixedSize : false, _syncObject);
                    _metadata.Freeze();
                }

                _isMetadataCached = true;
            }

            return _metadata;
        }
        set => throw new NotImplementedException();
    }

    private int GetColorContexts(ref uint numContexts, IntPtr[] colorContextPtrs)
    {
        Invariant.Assert(colorContextPtrs == null || numContexts <= colorContextPtrs.Length);

        return UnsafeNativeMethods.WICBitmapFrameDecode.GetColorContexts(_frameSource, numContexts, colorContextPtrs,
            out numContexts);
    }


    public override InPlaceBitmapMetadataWriter CreateInPlaceBitmapMetadataWriter()
    {
        ReadPreamble();

        _decoder?.CheckOriginalWritable();

        // Demand Site Of Origin on the URI before usage of metadata.
        CheckIfSiteOfOrigin();

        EnsureSource();

        return InPlaceBitmapMetadataWriter.CreateFromFrameDecode(_frameSource, _syncObject);
    }


    internal override bool CanSerializeToString()
    {
        ReadPreamble();

        return _decoder.CanConvertToString();
    }

    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        ReadPreamble();

        if (_decoder != null) return _decoder.ToString();

        return base.ConvertToString(format, provider);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BitmapFrameDecode();
    }

    private void CopyCommon(BitmapFrameDecode sourceBitmapFrameDecode)
    {
        _bitmapInit.BeginInit();
        _frameNumber = sourceBitmapFrameDecode._frameNumber;
        _isThumbnailCached = sourceBitmapFrameDecode._isThumbnailCached;
        _isMetadataCached = sourceBitmapFrameDecode._isMetadataCached;
        _isColorContextCached = sourceBitmapFrameDecode._isColorContextCached;
        _frameSource = sourceBitmapFrameDecode._frameSource;
        _thumbnail = sourceBitmapFrameDecode._thumbnail;
        _metadata = sourceBitmapFrameDecode.InternalMetadata;
        _readOnlycolorContexts = sourceBitmapFrameDecode._readOnlycolorContexts;

        _decoder = sourceBitmapFrameDecode._decoder;
        if (_decoder != null && _decoder.IsDownloading)
            // UpdateDecoder must be called when download completes and the real decoder
            // is created. Normally _decoder will call UpdateDecoder, but in this case the
            // decoder will not know about the cloned BitmapFrameDecode and will only call
            // UpdateDecoder on the original. The clone will need to listen to the original
            // BitmapFrameDecode for DownloadCompleted, then call UpdateDecoder on itself.
            // The weak event sink hooks up handlers on DownloadCompleted, DownloadFailed,
            // and DownloadProgress
            _weakBitmapFrameDecodeEventSink =
                new WeakBitmapFrameDecodeEventSink(this, sourceBitmapFrameDecode);

        _syncObject = _decoder.SyncObject;
        _createOptions = sourceBitmapFrameDecode._createOptions;
        _cacheOption = sourceBitmapFrameDecode._cacheOption;
        _bitmapInit.EndInit();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceBitmapFrameDecode = (BitmapFrameDecode)sourceFreezable;
        base.CloneCore(sourceFreezable);

        CopyCommon(sourceBitmapFrameDecode);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceBitmapFrameDecode = (BitmapFrameDecode)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceBitmapFrameDecode);
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmapFrameDecode = (BitmapFrameDecode)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmapFrameDecode);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmapFrameDecode = (BitmapFrameDecode)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmapFrameDecode);
    }


    internal void UpdateDecoder(BitmapDecoder decoder)
    {
        Debug.Assert(_decoder != null);
        _decoder = decoder;
        _syncObject = decoder.SyncObject;
        WicSourceHandle = null;
        _needsUpdate = true;
        FinalizeCreation();

        // Trigger a update of the UCE resource
        RegisterForAsyncUpdateResource();
    }

    internal override void FinalizeCreation()
    {
        EnsureSource();

        // Set the WicSourceHandle and Update the cached settings so that we
        // can query the source for information such as the palette which we need
        // to determine if we need to format convert or not.
        WicSourceHandle = _frameSource;
        UpdateCachedSettings();

        lock (_syncObject)
        {
            WicSourceHandle = CreateCachedBitmap(this, _frameSource, _createOptions, _cacheOption, Palette);
        }

        IsSourceCached = _cacheOption != BitmapCacheOption.None;
        CreationCompleted = true;
        UpdateCachedSettings();
        EnsureThumbnail();
    }


    private void OnDownloadCompleted(object sender, EventArgs e)
    {
        //
        // The sender should be the LateBoundDecoder that we hooked when it was _decoder.
        //
        var decoder = (LateBoundBitmapDecoder)sender;

        //
        // Unhook the decoders download events
        //
        decoder.DownloadCompleted -= OnDownloadCompleted;
        decoder.DownloadProgress -= OnDownloadProgress;
        decoder.DownloadFailed -= OnDownloadFailed;

        FireChanged();
        _downloadEvent.InvokeEvents(this, null);
    }

    private void OnDownloadProgress(object sender, DownloadProgressEventArgs e)
    {
        _progressEvent.InvokeEvents(this, e);
    }

    private void OnDownloadFailed(object sender, ExceptionEventArgs e)
    {
        //
        // The sender should be the LateBoundDecoder that we hooked when it was _decoder.
        //
        var decoder = (LateBoundBitmapDecoder)sender;

        //
        // Unhook the decoders download events
        //
        decoder.DownloadCompleted -= OnDownloadCompleted;
        decoder.DownloadProgress -= OnDownloadProgress;
        decoder.DownloadFailed -= OnDownloadFailed;

        _failedEvent.InvokeEvents(this, e);
    }

    private void OnOriginalDownloadCompleted(BitmapFrameDecode original, EventArgs e)
    {
        CleanUpWeakEventSink();

        // Update the underlying decoder to match the original's
        // We already have a _decoder from the cloning, but it's referencing the
        // LateBoundBitmapDecoder. When download completes, LateBoundBitmapDecoder calls
        // EnsureDecoder to make the _realDecoder (something like JpegBitmapDecoder),
        // then calls SetupFrames on the _realDecoder, which calls BitmapFrameDecode's
        // UpdateDecoder to set _decoder to the JpegBitmapDecoder. So the original's _decoder
        // changes after download completes, and the clone should change as well.
        UpdateDecoder(original.Decoder);

        FireChanged();
        _downloadEvent.InvokeEvents(this, e);
    }

    private void OnOriginalDownloadFailed(ExceptionEventArgs e)
    {
        CleanUpWeakEventSink();

        _failedEvent.InvokeEvents(this, e);
    }

    private void CleanUpWeakEventSink()
    {
        // Unhook the decoders download events
        _weakBitmapFrameDecodeEventSink.DetachSourceDownloadHandlers();
        _weakBitmapFrameDecodeEventSink = null;
    }

    private void EnsureThumbnail()
    {
        if (_isThumbnailCached || IsDownloading)
        {
        }
        else
        {
            EnsureSource();

            var /* IWICBitmapSource */
                thumbnail = IntPtr.Zero;

            lock (_syncObject)
            {
                // Check if there is embedded thumbnail or not
                var hr = UnsafeNativeMethods.WICBitmapFrameDecode.GetThumbnail(
                    _frameSource,
                    out thumbnail
                );

                if (hr != (int)WinCodecErrors.WINCODEC_ERR_CODECNOTHUMBNAIL) HRESULT.Check(hr);
            }

            _isThumbnailCached = true;

            if (thumbnail != IntPtr.Zero)
            {
                BitmapSourceSafeMILHandle thumbHandle = new(thumbnail);
                var unmanagedPalette = BitmapPalette.CreateInternalPalette();
                BitmapPalette palette = null;

                var hr = UnsafeNativeMethods.WICBitmapSource.CopyPalette(
                    thumbHandle,
                    unmanagedPalette
                );
                if (hr == HRESULT.S_OK) palette = new BitmapPalette(unmanagedPalette);

                _thumbnail = new UnmanagedBitmapWrapper(
                    CreateCachedBitmap(
                        null,
                        thumbHandle,
                        BitmapCreateOptions.PreservePixelFormat,
                        _cacheOption,
                        palette
                    ));
                _thumbnail.Freeze();
            }
        }
    }

    private void EnsureSource()
    {
        if (_frameSource == null)
        {
            if (_decoder == null) HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_NOTINITIALIZED);

            //
            // Its possible that the frame was originally created with a network URI
            // and DelayCreation was enabled. In this case, the decoder may not yet
            // exist even though the download is complete. The code below creates a
            // decoder if one does not exist.
            //
            if (_decoder.InternalDecoder == null)
            {
                Debug.Assert(_decoder is LateBoundBitmapDecoder);
                Debug.Assert(!IsDownloading);

                _decoder = ((LateBoundBitmapDecoder)_decoder).Decoder;
                _syncObject = _decoder.SyncObject;

                Debug.Assert(_decoder.InternalDecoder != null);
            }

            var frameDecode = IntPtr.Zero;

            Debug.Assert(_syncObject != null);
            lock (_syncObject)
            {
                HRESULT.Check(UnsafeNativeMethods.WICBitmapDecoder.GetFrame(
                    _decoder.InternalDecoder,
                    (uint)_frameNumber,
                    out frameDecode
                ));

                _frameSource = new BitmapSourceSafeMILHandle(frameDecode);
                _frameSource.CalculateSize();
            }
        }
    }

    private class WeakBitmapFrameDecodeEventSink : WeakReference
    {
        private readonly BitmapFrameDecode _original;

        public WeakBitmapFrameDecodeEventSink(BitmapFrameDecode cloned, BitmapFrameDecode original)
            : base(cloned)
        {
            _original = original;

            if (!_original.IsFrozen)
            {
                _original.DownloadCompleted += OnSourceDownloadCompleted;
                _original.DownloadFailed += OnSourceDownloadFailed;
                _original.DownloadProgress += OnSourceDownloadProgress;
            }
        }

        public void OnSourceDownloadCompleted(object sender, EventArgs e)
        {
            if (Target is BitmapFrameDecode clone)
                clone.OnOriginalDownloadCompleted(_original, e);
            else
                DetachSourceDownloadHandlers();
        }

        public void OnSourceDownloadFailed(object sender, ExceptionEventArgs e)
        {
            if (Target is BitmapFrameDecode clone)
                clone.OnOriginalDownloadFailed(e);
            else
                DetachSourceDownloadHandlers();
        }

        public void OnSourceDownloadProgress(object sender, DownloadProgressEventArgs e)
        {
            if (Target is BitmapFrameDecode clone)
                clone.OnDownloadProgress(sender, e);
            else
                DetachSourceDownloadHandlers();
        }

        public void DetachSourceDownloadHandlers()
        {
            if (!_original.IsFrozen)
            {
                _original.DownloadCompleted -= OnSourceDownloadCompleted;
                _original.DownloadFailed -= OnSourceDownloadFailed;
                _original.DownloadProgress -= OnSourceDownloadProgress;
            }
        }
    }
}