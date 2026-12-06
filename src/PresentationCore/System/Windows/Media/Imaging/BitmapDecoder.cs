// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Net.Cache;
using System.Text;
using System.Windows.Navigation;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;
using MS.Internal;
using MS.Internal.PresentationCore;
using MS.Win32;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media.Imaging;

public abstract class BitmapDecoder : DispatcherObject
{
    private readonly bool _isOriginalWritable;

    private readonly bool _shouldCacheDecoder = true;

    private readonly object _syncObject = new();

    internal Uri _baseUri;

    internal BitmapCacheOption _cacheOption;

    private BitmapDecoder _cachedDecoder;

    private BitmapCodecInfo _codecInfo;

    internal BitmapCreateOptions _createOptions;

    internal UniqueEventHelper _downloadEvent = new();

    internal UniqueEventHelper<ExceptionEventArgs> _failedEvent = new();

    internal List<BitmapFrame> _frames;


    private bool _isBuiltInDecoder;

    private bool _isColorContextCached;

    private bool _isMetadataCached;

    private bool _isPaletteCached;

    private bool _isPreviewCached;

    private bool _isThumbnailCached;

    private BitmapMetadata _metadata;

    private BitmapPalette _palette;

    private BitmapSource _preview;

    internal UniqueEventHelper<DownloadProgressEventArgs> _progressEvent = new();

    internal ReadOnlyCollection<BitmapFrame> _readOnlyFrames;

    internal ReadOnlyCollection<ColorContext> _readOnlycolorContexts;

    private SafeFileHandle _safeFilehandle;

    internal Stream _stream;

    private BitmapSource _thumbnail;

    // For UnmanagedMemoryStream we want to make sure that buffer
    // its pointing to is not getting release until decoder is alive
    private UnmanagedMemoryStream _unmanagedMemoryStream;

    internal Uri _uri;

    internal Stream _uriStream;

    internal Uri _xpsPackageOrigin;

    static BitmapDecoder()
    {
    }

    protected BitmapDecoder()
    {
    }

    internal BitmapDecoder(bool isBuiltIn)
    {
        _isBuiltInDecoder = isBuiltIn;
    }

    internal BitmapDecoder(
        Uri bitmapUri,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        Guid expectedClsId
    )
    {
        var clsId = Guid.Empty;
        var isOriginalWritable = false;

        ArgumentNullException.ThrowIfNull(bitmapUri);

        if ((createOptions & BitmapCreateOptions.IgnoreImageCache) != 0) ImagingCache.RemoveFromDecoderCache(bitmapUri);

        var decoder = CheckCache(bitmapUri, out clsId);
        if (decoder != null)
        {
            InternalDecoder = decoder.InternalDecoder;
        }
        else
        {
            InternalDecoder = SetupDecoderFromUriOrStream(
                bitmapUri,
                null,
                cacheOption,
                out clsId,
                out isOriginalWritable,
                out _uriStream,
                out _unmanagedMemoryStream,
                out _safeFilehandle
            );

            if (_uriStream == null) GC.SuppressFinalize(this);
        }

        if (clsId != expectedClsId) throw new FileFormatException(bitmapUri, SR.Image_CantDealWithUri);

        _uri = bitmapUri;
        _createOptions = createOptions;
        _cacheOption = cacheOption;
        _syncObject = InternalDecoder;
        _isOriginalWritable = isOriginalWritable;
        Initialize(decoder);
    }

    internal BitmapDecoder(
        Stream bitmapStream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        Guid expectedClsId
    )
    {
        var clsId = Guid.Empty;

        ArgumentNullException.ThrowIfNull(bitmapStream);

        InternalDecoder = SetupDecoderFromUriOrStream(
            null,
            bitmapStream,
            cacheOption,
            out clsId,
            out var isOriginalWritable,
            out _uriStream,
            out _unmanagedMemoryStream,
            out _safeFilehandle
        );

        if (_uriStream == null) GC.SuppressFinalize(this);

        if (clsId != Guid.Empty && clsId != expectedClsId)
            throw new FileFormatException(null, SR.Image_CantDealWithStream);

        _stream = bitmapStream;
        _createOptions = createOptions;
        _cacheOption = cacheOption;
        _syncObject = InternalDecoder;
        _isOriginalWritable = isOriginalWritable;
        Initialize(null);
    }

    internal BitmapDecoder(
        SafeMILHandle decoderHandle,
        BitmapDecoder decoder,
        Uri baseUri,
        Uri uri,
        Stream stream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        bool insertInDecoderCache,
        bool isOriginalWritable,
        Stream uriStream,
        UnmanagedMemoryStream unmanagedMemoryStream,
        SafeFileHandle safeFilehandle
    )
    {
        InternalDecoder = decoderHandle;
        _baseUri = baseUri;
        _uri = uri;
        _stream = stream;
        _createOptions = createOptions;
        _cacheOption = cacheOption;
        _syncObject = decoderHandle;
        _shouldCacheDecoder = insertInDecoderCache;
        _isOriginalWritable = isOriginalWritable;
        _uriStream = uriStream;
        _unmanagedMemoryStream = unmanagedMemoryStream;
        _safeFilehandle = safeFilehandle;

        if (_uriStream == null) GC.SuppressFinalize(this);

        Initialize(decoder);
    }


    public virtual BitmapPalette Palette
    {
        get
        {
            VerifyAccess();
            EnsureBuiltInDecoder();

            if (!_isPaletteCached)
            {
                var /* IWICBitmapPalette */
                    paletteHandle = BitmapPalette.CreateInternalPalette();

                lock (_syncObject)
                {
                    var hr = UnsafeNativeMethods.WICBitmapDecoder.CopyPalette(
                        InternalDecoder,
                        paletteHandle
                    );
                    if (hr != (int)WinCodecErrors.WINCODEC_ERR_PALETTEUNAVAILABLE)
                    {
                        HRESULT.Check(hr);
                        _palette = new BitmapPalette(paletteHandle);
                    }
                }

                _isPaletteCached = true;
            }

            return _palette;
        }
    }

    public virtual ReadOnlyCollection<ColorContext> ColorContexts
    {
        get
        {
            VerifyAccess();

            return InternalColorContexts;
        }
    }

    public virtual BitmapSource Thumbnail
    {
        get
        {
            VerifyAccess();
            EnsureBuiltInDecoder();

            if (!_isThumbnailCached)
            {
                var /* IWICBitmapSource */
                    thumbnail = IntPtr.Zero;

                // Check if there is embedded thumbnail or not
                lock (_syncObject)
                {
                    var hr = UnsafeNativeMethods.WICBitmapDecoder.GetThumbnail(
                        InternalDecoder,
                        out thumbnail
                    );
                    if (hr != (int)WinCodecErrors.WINCODEC_ERR_CODECNOTHUMBNAIL) HRESULT.Check(hr);
                }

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
                        BitmapSource.CreateCachedBitmap(
                            null,
                            thumbHandle,
                            BitmapCreateOptions.PreservePixelFormat,
                            _cacheOption,
                            palette
                        ));
                    _thumbnail.Freeze();
                }

                _isThumbnailCached = true;
            }

            return _thumbnail;
        }
    }

    public virtual BitmapMetadata Metadata
    {
        get
        {
            VerifyAccess();
            EnsureBuiltInDecoder();

            if (!_isMetadataCached)
            {
                var /* IWICMetadataQueryReader */
                    metadata = IntPtr.Zero;

                lock (_syncObject)
                {
                    var hr = UnsafeNativeMethods.WICBitmapDecoder.GetMetadataQueryReader(
                        InternalDecoder,
                        out metadata
                    );
                    if (hr != (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION) HRESULT.Check(hr);
                }

                if (metadata != IntPtr.Zero)
                {
                    SafeMILHandle metadataHandle = new(metadata);

                    _metadata = new BitmapMetadata(metadataHandle, true, IsMetadataFixedSize, _syncObject);
                    _metadata.Freeze();
                }

                _isMetadataCached = true;
            }

            return _metadata;
        }
    }

    public virtual BitmapCodecInfo CodecInfo
    {
        get
        {
            VerifyAccess();
            EnsureBuiltInDecoder();

            // There should always be a codec info.
            if (_codecInfo == null)
            {
                SafeMILHandle /* IWICBitmapDecoderInfo */
                    codecInfoHandle = new();

                HRESULT.Check(UnsafeNativeMethods.WICBitmapDecoder.GetDecoderInfo(
                    InternalDecoder,
                    out codecInfoHandle
                ));

                _codecInfo = new BitmapCodecInfoInternal(codecInfoHandle);
            }

            return _codecInfo;
        }
    }

    public virtual ReadOnlyCollection<BitmapFrame> Frames
    {
        get
        {
            VerifyAccess();
            EnsureBuiltInDecoder();

            if (_frames == null) SetupFrames(null, null);

            _readOnlyFrames ??= new ReadOnlyCollection<BitmapFrame>(_frames);

            return _readOnlyFrames;
        }
    }

    public virtual BitmapSource Preview
    {
        get
        {
            VerifyAccess();
            EnsureBuiltInDecoder();

            if (!_isPreviewCached)
            {
                var /* IWICBitmapSource */
                    preview = IntPtr.Zero;

                lock (_syncObject)
                {
                    // Check if there is embedded preview or not
                    var hr = UnsafeNativeMethods.WICBitmapDecoder.GetPreview(
                        InternalDecoder,
                        out preview
                    );
                    if (hr != (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION) HRESULT.Check(hr);
                }

                if (preview != IntPtr.Zero)
                {
                    BitmapSourceSafeMILHandle previewHandle = new(preview);
                    var unmanagedPalette = BitmapPalette.CreateInternalPalette();
                    BitmapPalette palette = null;

                    var hr = UnsafeNativeMethods.WICBitmapSource.CopyPalette(
                        previewHandle,
                        unmanagedPalette
                    );
                    if (hr == HRESULT.S_OK) palette = new BitmapPalette(unmanagedPalette);

                    _preview = new UnmanagedBitmapWrapper(
                        BitmapSource.CreateCachedBitmap(
                            null,
                            previewHandle,
                            BitmapCreateOptions.PreservePixelFormat,
                            _cacheOption,
                            palette
                        ));
                    _preview.Freeze();
                }

                _isPreviewCached = true;
            }

            return _preview;
        }
    }

    public virtual bool IsDownloading
    {
        get
        {
            VerifyAccess();
            EnsureBuiltInDecoder();
            return false;
        }
    }


    internal SafeMILHandle InternalDecoder { get; }

    internal virtual bool IsMetadataFixedSize => false;

    internal object SyncObject
    {
        get
        {
            Debug.Assert(_syncObject != null);
            return _syncObject;
        }
    }

    internal ReadOnlyCollection<ColorContext> InternalColorContexts
    {
        get
        {
            EnsureBuiltInDecoder();

            if (!_isColorContextCached)
                lock (_syncObject)
                {
                    var colorContextList = ColorContext.GetColorContextsHelper(GetColorContexts);

                    if (colorContextList != null)
                        _readOnlycolorContexts = new ReadOnlyCollection<ColorContext>(colorContextList);

                    _isColorContextCached = true;
                }

            return _readOnlycolorContexts;
        }
    }

    ~BitmapDecoder()
    {
        //
        // Normally _uriStream gets GCed because this BitmapDecoder is the only thing that
        // references it, and the stream's finalizer closes it. However, in some cases, other
        // objects still have references to the _uriStream, so it won't get GCed because this
        // decoder does. One such case is getting the stream from a pack uri that points to
        // a resource. In those cases, PackagePart created the streams and is also holding on
        // to them. It won't let go unless the stream is closed, but the stream won't close
        // unless it's been let go, so the stream is leaked. Closing the stream removes the
        // leak.
        //
        // _uriStream is always created within SetupDecoderFromUriOrStream. Either it's set
        // using an out parameter, or it's set in the internal constructor that takes a
        // uriStream parameter. That internal constructor is called by the sealed subclasses
        // of BitmapDecoder (such as JpegBitmapDecoder), those subclasses are constructed in
        // CreateFromUriOrStream, which also gets uriStream from SetupDecoderFromUriOrStream.
        //
        _uriStream?.Close();
    }

    internal static BitmapDecoder CreateFromUriOrStream(
        Uri baseUri,
        Uri uri,
        Stream stream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        RequestCachePolicy uriCachePolicy,
        bool insertInDecoderCache
    )
    {
        var clsId = Guid.Empty;
        var isOriginalWritable = false;
        SafeMILHandle decoderHandle = null;
        BitmapDecoder cachedDecoder = null;
        Uri finalUri = null;
        Stream uriStream = null;
        UnmanagedMemoryStream unmanagedMemoryStream = null;
        SafeFileHandle safeFilehandle = null;

        if (uri != null)
        {
            finalUri = baseUri != null ? BaseUriHelper.GetResolvedUri(baseUri, uri) : uri;

            // Security: When loading XPS content, block URIs that escape the
            // current package to prevent SSRF (outbound HTTP/NTLM requests via
            // attacker-controlled ImageSource attributes in XPS FixedPages).
            // This check runs before the cache lookup so that a previously-
            // cached external URI cannot bypass containment.
            if (finalUri != null
                && finalUri.IsAbsoluteUri
                && !XpsLoadingContext.IsUriAllowedInCurrentContext(finalUri))
                throw new FileFormatException(SR.Resource_XpsPackageBoundaryViolation);

            if (insertInDecoderCache)
            {
                if ((createOptions & BitmapCreateOptions.IgnoreImageCache) != 0)
                    ImagingCache.RemoveFromDecoderCache(finalUri);

                cachedDecoder = CheckCache(
                    finalUri,
                    out clsId
                );
            }
        }

        // try to retrieve the cached decoder
        if (cachedDecoder != null)
            decoderHandle = cachedDecoder.InternalDecoder;
        else if (finalUri != null && finalUri.IsAbsoluteUri && stream == null &&
                 (finalUri.Scheme == Uri.UriSchemeHttp ||
                  finalUri.Scheme == Uri.UriSchemeHttps))
            return new LateBoundBitmapDecoder(baseUri, uri, stream, createOptions, cacheOption, uriCachePolicy);
        else if (stream != null && !stream.CanSeek)
            return new LateBoundBitmapDecoder(baseUri, uri, stream, createOptions, cacheOption, uriCachePolicy);
        else
            // Create an unmanaged decoder
            decoderHandle = SetupDecoderFromUriOrStream(
                finalUri,
                stream,
                cacheOption,
                out clsId,
                out isOriginalWritable,
                out uriStream,
                out unmanagedMemoryStream,
                out safeFilehandle
            );

        BitmapDecoder decoder = null;

        // Find out the decoder type and wrap it appropriately and return that
        if (MILGuidData.GUID_ContainerFormatBmp == clsId)
            decoder = new BmpBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );
        else if (MILGuidData.GUID_ContainerFormatGif == clsId)
            decoder = new GifBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );
        else if (MILGuidData.GUID_ContainerFormatIco == clsId)
            decoder = new IconBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );
        else if (MILGuidData.GUID_ContainerFormatJpeg == clsId)
            decoder = new JpegBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );
        else if (MILGuidData.GUID_ContainerFormatPng == clsId)
            decoder = new PngBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );
        else if (MILGuidData.GUID_ContainerFormatTiff == clsId)
            decoder = new TiffBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );
        else if (MILGuidData.GUID_ContainerFormatWmp == clsId)
            decoder = new WmpBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );
        else
            decoder = new UnknownBitmapDecoder(
                decoderHandle,
                cachedDecoder,
                baseUri,
                uri,
                stream,
                createOptions,
                cacheOption,
                insertInDecoderCache,
                isOriginalWritable,
                uriStream,
                unmanagedMemoryStream,
                safeFilehandle
            );

        return decoder;
    }

    public static BitmapDecoder Create(
        Uri bitmapUri,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption
    )
    {
        return Create(bitmapUri, createOptions, cacheOption, null);
    }

    public static BitmapDecoder Create(
        Uri bitmapUri,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        RequestCachePolicy uriCachePolicy
    )
    {
        ArgumentNullException.ThrowIfNull(bitmapUri);

        return CreateFromUriOrStream(
            null,
            bitmapUri,
            null,
            createOptions,
            cacheOption,
            uriCachePolicy,
            true
        );
    }

    public static BitmapDecoder Create(
        Stream bitmapStream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption
    )
    {
        ArgumentNullException.ThrowIfNull(bitmapStream);

        return CreateFromUriOrStream(
            null,
            null,
            bitmapStream,
            createOptions,
            cacheOption,
            null,
            true
        );
    }

    public virtual event EventHandler DownloadCompleted
    {
        add
        {
            VerifyAccess();
            EnsureBuiltInDecoder();
            _downloadEvent.AddEvent(value);
        }
        remove
        {
            VerifyAccess();
            EnsureBuiltInDecoder();
            _downloadEvent.RemoveEvent(value);
        }
    }

    public virtual event EventHandler<DownloadProgressEventArgs> DownloadProgress
    {
        add
        {
            VerifyAccess();
            EnsureBuiltInDecoder();
            _progressEvent.AddEvent(value);
        }
        remove
        {
            VerifyAccess();
            EnsureBuiltInDecoder();
            _progressEvent.RemoveEvent(value);
        }
    }

    public virtual event EventHandler<ExceptionEventArgs> DownloadFailed
    {
        add
        {
            VerifyAccess();
            EnsureBuiltInDecoder();
            _failedEvent.AddEvent(value);
        }
        remove
        {
            VerifyAccess();
            EnsureBuiltInDecoder();
            _failedEvent.RemoveEvent(value);
        }
    }


    public virtual InPlaceBitmapMetadataWriter CreateInPlaceBitmapMetadataWriter()
    {
        VerifyAccess();
        EnsureBuiltInDecoder();

        CheckOriginalWritable();

        return InPlaceBitmapMetadataWriter.CreateFromDecoder(InternalDecoder, _syncObject);
    }


    public override string ToString()
    {
        VerifyAccess();

        if (!_isBuiltInDecoder) return base.ToString();

        if (_uri != null)
        {
            if (_baseUri != null)
            {
                Uri uri = new(_baseUri, _uri);
                return BindUriHelper.UriToString(uri);
            }

            return BindUriHelper.UriToString(_uri);
        }

        return SafeSecurityHelper.IMAGE;
    }

    private int GetColorContexts(ref uint numContexts, IntPtr[] colorContextPtrs)
    {
        Invariant.Assert(colorContextPtrs == null || numContexts <= colorContextPtrs.Length);

        return UnsafeNativeMethods.WICBitmapDecoder.GetColorContexts(InternalDecoder, numContexts, colorContextPtrs,
            out numContexts);
    }


    internal void CheckOriginalWritable()
    {
        if (!_isOriginalWritable) throw new InvalidOperationException(SR.Image_OriginalStreamReadOnly);
    }


    internal static SafeMILHandle SetupDecoderFromUriOrStream(
        Uri uri,
        Stream stream,
        BitmapCacheOption cacheOption,
        out Guid clsId,
        out bool isOriginalWritable,
        out Stream uriStream,
        out UnmanagedMemoryStream unmanagedMemoryStream,
        out SafeFileHandle safeFilehandle
    )
    {
        SafeMILHandle decoderHandle;
        var decoder = IntPtr.Zero;
        Stream bitmapStream = null;
        unmanagedMemoryStream = null;
        safeFilehandle = null;
        isOriginalWritable = false;
        uriStream = null;

        if (uri != null && stream != null)
        {
            // In this case we expect the Uri to be http(s)
            Debug.Assert(uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
            Debug.Assert(stream.CanSeek);
        }

        // Uri
        if (uri != null)
        {
            if (uri.IsAbsoluteUri)
                // This code path executes only for pack web requests
                if (string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
                {
                    var response = WpfWebRequestHelper.CreateRequestAndGetResponse(uri);
                    bitmapStream = response.GetResponseStream();
                    uriStream = bitmapStream;
                }

            if (bitmapStream == null || bitmapStream == Stream.Null)
            {
                // We didn't get a stream from the pack web request, so we have
                // to try to create one ourselves.
                if (uri.IsAbsoluteUri)
                {
                    // The Uri class can't tell if it is a file unless it
                    // has an absolute path.
                    int targetZone = SecurityHelper.MapUrlToZoneWrapper(uri);
                    if (targetZone == NativeMethods.URLZONE_LOCAL_MACHINE)
                    {
                        if (uri.IsFile)
                            // FileStream does a demand for us, so no need to do a demand
                            bitmapStream = new FileStream(uri.LocalPath, FileMode.Open, FileAccess.Read,
                                FileShare.Read);
                    }
                    else // Any other zone
                    {
                        // UNC path for a file which is not http
                        if (uri.IsFile && uri.IsUnc) // for UNC
                            bitmapStream = ProcessUncFiles(uri);
                        else if (uri.Scheme == Uri.UriSchemeHttp) // for http
                            bitmapStream = ProcessHttpFiles(uri, stream);
                        else if (uri.Scheme == Uri.UriSchemeHttps) // for https
                            bitmapStream = ProcessHttpsFiles(uri, stream);
                        else
                            // The Uri is a custom Uri. Try to grab the stream from its WebResponse.
                            bitmapStream = WpfWebRequestHelper.CreateRequestAndGetResponseStream(uri);
                    }
                }
                else
                {
                    // We don't have an absolute URI, so we don't necessarily know
                    // if it is a file, but we'll have to assume it is and try to
                    // create a stream from the original string.
                    bitmapStream = new FileStream(uri.OriginalString, FileMode.Open, FileAccess.Read, FileShare.Read);
                }

                uriStream = bitmapStream;
            }
        }

        // We need to use the stream created from the Uri.
        if (bitmapStream != null)
            stream = bitmapStream;
        else
            // Note whether the original stream is writable.
            isOriginalWritable = stream.CanSeek && stream.CanWrite;

        // Make sure we always use a seekable stream to avoid problems with http Uris etc.
        stream = GetSeekableStream(stream);

        if (stream is UnmanagedMemoryStream) unmanagedMemoryStream = stream as UnmanagedMemoryStream;

        var comStream = IntPtr.Zero;

        if (stream is FileStream)
        {
            var filestream = stream as FileStream;
            try
            {
                if (!filestream.IsAsync)
                    safeFilehandle = filestream.SafeFileHandle;
                else
                    // The IWICImagingFactory_CreateDecoderFromFileHandle_Proxy do not support async Filestream, so we revert to old code path.
                    safeFilehandle = null;
            }
            catch
            {
                // If Filestream doesn't support SafeHandle then revert to old code path.
                // See https://github.com/dotnet/wpf/issues/4355
                safeFilehandle = null;
            }
        }

        try
        {
            Guid vendorMicrosoft = new(MILGuidData.GUID_VendorMicrosoft);
            var metadataFlags = (uint)WICMetadataCacheOptions.WICMetadataCacheOnDemand;

            if (cacheOption == BitmapCacheOption.OnLoad)
                metadataFlags = (uint)WICMetadataCacheOptions.WICMetadataCacheOnLoad;

            // We have a SafeHandle.
            if (safeFilehandle != null)
            {
                using FactoryMaker myFactory = new();
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateDecoderFromFileHandle(
                    myFactory.ImagingFactoryPtr,
                    safeFilehandle,
                    ref vendorMicrosoft,
                    metadataFlags,
                    out decoder
                ));
            }
            else
            {
                comStream = GetIStreamFromStream(ref stream);

                using FactoryMaker myFactory = new();
                // This does an add-ref on the comStream
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateDecoderFromStream(
                    myFactory.ImagingFactoryPtr,
                    comStream,
                    ref vendorMicrosoft,
                    metadataFlags,
                    out decoder
                ));
            }

            Debug.Assert(decoder != IntPtr.Zero);
            decoderHandle = new SafeMILHandle(decoder);
        }
        catch
        {
            bitmapStream?.Close();

            decoderHandle = null;
            throw;
        }
        finally
        {
            UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref comStream);
        }

        clsId = GetCLSIDFromDecoder(decoderHandle, out var decoderMimeTypes);

        return decoderHandle;
    }

    private static Stream ProcessHttpsFiles(Uri uri, Stream stream)
    {
        var bitmapStream = stream;
        // This is the condition where the Bitmap has already been downloaded
        // or the stream is not seekable
        // using async dowload in that case simply return the original stream
        // else you download the stream
        if (bitmapStream == null || !bitmapStream.CanSeek)
        {
            WebRequest request = null;

            request = WpfWebRequestHelper.CreateRequest(uri);

            bitmapStream = WpfWebRequestHelper.GetResponseStream(request);
        }

        return bitmapStream;
    }

    private static Stream ProcessHttpFiles(Uri uri, Stream stream)
    {
        WebRequest request = null;
        var bitmapStream = stream;
        // Download only if this content is not already downloaded or stream is not seekable
        if (bitmapStream == null || !bitmapStream.CanSeek)
        {
            request = WpfWebRequestHelper.CreateRequest(uri);

            // Download only if this content is not already downloaded or stream is not seekable
            bitmapStream = WpfWebRequestHelper.GetResponseStream(request);
        }

        return bitmapStream;
    }

    private static Stream ProcessUncFiles(Uri uri)
    {
        return new FileStream(uri.LocalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    private static Guid GetCLSIDFromDecoder(SafeMILHandle decoderHandle, out string decoderMimeTypes)
    {
        // Get the decoder info
        SafeMILHandle decoderInfo = new();
        HRESULT.Check(UnsafeNativeMethods.WICBitmapDecoder.GetDecoderInfo(
            decoderHandle,
            out decoderInfo
        ));

        // Get CLSID for the decoder
        HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetContainerFormat(decoderInfo, out var clsId));

        StringBuilder mimeTypes = null;

        // Find the length of the string needed
        HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetMimeTypes(
            decoderInfo,
            0,
            mimeTypes,
            out var length
        ));

        // get the string back
        if (length > 0)
        {
            mimeTypes = new StringBuilder((int)length);

            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetMimeTypes(
                decoderInfo,
                length,
                mimeTypes,
                out length
            ));
        }

        if (mimeTypes != null)
            decoderMimeTypes = mimeTypes.ToString();
        else
            decoderMimeTypes = string.Empty;

        return clsId;
    }

    private static Stream GetSeekableStream(Stream bitmapStream)
    {
        // MIL codecs require the source stream to be seekable. But if
        // the source stream is an internet stream, it is not seekable.
        // The data is probably not in the stream yet.

        if (bitmapStream.CanSeek) return bitmapStream;

        // If the source is not seekable, we have to download the
        // stream into a memory stream before we can decode it.
        // ISSUE-2002/10/03--minliu: later on, if we can make MIL
        // support progressive JPEG etc., we should take out the
        // hack here and pass the network stream (CConectStream)
        // directly to the unmanaged code

        MemoryStream memStream =
            new();

        var buffer = new byte[1024];
        int read;

        // Read all the bytes and write it to a memory stream
        // This could be unbounded Going forward,
        // we either need to eliminate this code and come up
        // with a cleaner way of doing this, or prevent unbounded
        // memory creation.
        do
        {
            read = bitmapStream.Read(buffer, 0, 1024);
            if (read <= 0) break;
            memStream.Write(buffer, 0, read);
        } while (true);

        // Reset the memory stream pointer back to the begining
        memStream.Seek(0, SeekOrigin.Begin);

        // Use the new stream

        return memStream;
    }

    private static BitmapDecoder CheckCache(
        Uri uri,
        out Guid clsId
    )
    {
        clsId = Guid.Empty;

        if (uri != null)
            if (ImagingCache.CheckDecoderCache(uri) is WeakReference weakRef)
            {
                var bitmapDecoder = weakRef.Target as BitmapDecoder;
                if (bitmapDecoder != null && bitmapDecoder.CheckAccess())
                    lock (bitmapDecoder.SyncObject)
                    {
                        clsId = GetCLSIDFromDecoder(bitmapDecoder.InternalDecoder, out var mimeTypes);
                        return bitmapDecoder;
                    }

                // Remove from the cache if bitmapDecoder is already been collected
                if (bitmapDecoder == null) ImagingCache.RemoveFromDecoderCache(uri);
            }

        return null;
    }

    private void Initialize(BitmapDecoder decoder)
    {
        _isBuiltInDecoder = true;

        if (decoder != null)
        {
            SetupFrames(decoder, null);
            //
            // We need to keep the strong reference to the cached decoder for a few reasons:
            //
            //    The application may release the original cached decoder and then keep a
            //    reference to this decoder only, in which case, the cache can be collected.
            //    This will cause a few undesirable results:
            //    1. The application may choose to decode the same URI again in which case
            //       we will not retrieve it from the cache even though we have a copy already
            //       decoded.
            //    2. The original cached decoder holds onto the file stream indirectly which if
            //       collected can cause bad behavior if the entire decoder is not loaded into
            //       memory.
            //
            _cachedDecoder = decoder;
        }
        else if ((_createOptions & BitmapCreateOptions.DelayCreation) == 0 && _cacheOption == BitmapCacheOption.OnLoad)
        {
            SetupFrames(null, null);

            // Its ok to close the stream since the frames are not delay created and caching is immediate
            CloseStream();
        }


        if (_uri != null && decoder == null && _shouldCacheDecoder)
            // Add this decoder to the decoder cache
            ImagingCache.AddToDecoderCache(
                _baseUri == null ? _uri : new Uri(_baseUri, _uri),
                new WeakReference(this)
            );
    }

    internal void CloseStream()
    {
        if (_uriStream != null)
        {
            _uriStream.Close();
            _uriStream = null;

            // The finalizer closes _uriStream, we already closed it so there's no need to run
            // the finalizer anymore.
            GC.SuppressFinalize(this);
        }
    }

    internal void SetupFrames(BitmapDecoder decoder, ReadOnlyCollection<BitmapFrame> frames)
    {
        HRESULT.Check(UnsafeNativeMethods.WICBitmapDecoder.GetFrameCount(InternalDecoder, out var numFrames));

        _frames = new List<BitmapFrame>((int)numFrames);

        // initialize the list of frames to null.
        // We'll fill it as it's used (pay for play).
        for (var i = 0; i < (int)numFrames; i++)
        {
            if (i > 0 && _cacheOption != BitmapCacheOption.OnLoad) _createOptions |= BitmapCreateOptions.DelayCreation;

            BitmapFrameDecode bfd = null;

            if (frames != null && frames.Count == i + 1)
            {
                // If we already have a frames collection, get the BitmapFrame from it
                bfd = frames[i] as BitmapFrameDecode;
                bfd.UpdateDecoder(this);
            }
            else if (decoder == null)
            {
                // All frames should be frozen.
                bfd = new BitmapFrameDecode(
                    i,
                    _createOptions,
                    _cacheOption,
                    this
                );
                bfd.Freeze();
            }
            else
            {
                // if we are creating from an existing cache, use the frames
                // already stored in that cache
                // All frames should be frozen.
                bfd = new BitmapFrameDecode(
                    i,
                    _createOptions,
                    _cacheOption,
                    decoder.Frames[i] as BitmapFrameDecode
                );
                bfd.Freeze();
            }

            _frames.Add(bfd);
        }
    }

    private void EnsureBuiltInDecoder()
    {
        if (!_isBuiltInDecoder) throw new NotImplementedException();
    }

    private static IntPtr GetIStreamFromStream(ref Stream bitmapStream)
    {
        var comStream = IntPtr.Zero;

        // ensure the stream is seekable
        var seekable = bitmapStream.CanSeek;

        if (bitmapStream is UnmanagedMemoryStream)
        {
            var memoryStream = bitmapStream as UnmanagedMemoryStream;
            var bufferPtr = IntPtr.Zero;
            var length = 0;

            unsafe
            {
                bufferPtr = (IntPtr)memoryStream.PositionPointer;
                length = (int)memoryStream.Length;
            }

            if (bufferPtr != IntPtr.Zero) comStream = StreamAsIStream.IStreamFrom(bufferPtr, length);
        }
        else
        {
            comStream = StreamAsIStream.IStreamFrom(bitmapStream);

            if (comStream == IntPtr.Zero)
                throw new InvalidOperationException(
                    SR.Image_CantDealWithStream);

            // If the stream is not seekable, we must create a
            // seekable one for the decoder.
            if (!seekable || (!bitmapStream.CanWrite && bitmapStream.Length <= 1048576))
            {
                var memoryStream = StreamAsIStream.IStreamMemoryFrom(comStream);

                if (memoryStream != IntPtr.Zero)
                {
                    // we don't need the original stream anymore
                    UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref comStream);
                    bitmapStream = Stream.Null;
                    return memoryStream;
                }

                if (!seekable)
                    throw new InvalidOperationException(
                        SR.Image_CantDealWithStream);
            }
        }

        if (comStream == IntPtr.Zero)
            throw new InvalidOperationException(
                SR.Image_CantDealWithStream);

        return comStream;
    }


    internal bool CanConvertToString()
    {
        return _uri != null;
    }


    internal abstract void SealObject();
}