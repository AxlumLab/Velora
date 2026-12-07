// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Media.Composition;
using MS.Internal;
using MS.Win32;
using Wpf.Platform.Imaging;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media.Imaging;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract class BitmapSource : ImageSource, DUCE.IResource
{
    private static readonly PixelFormat[] s_supportedDUCEFormats =
    [
        PixelFormats.Indexed1,
        PixelFormats.BlackWhite,
        PixelFormats.Indexed2,
        PixelFormats.Gray2,
        PixelFormats.Indexed4,
        PixelFormats.Gray4,
        PixelFormats.Indexed8,
        PixelFormats.Gray8,
        PixelFormats.Bgr555,
        PixelFormats.Bgr565,
        PixelFormats.Bgr32,
        PixelFormats.Bgra32,
        PixelFormats.Pbgra32
    ];

    internal BitmapInitialize _bitmapInit = new();

    internal BitmapSourceSafeMILHandle _convertedDUCEPtr;
    internal UniqueEventHelper<ExceptionEventArgs> _decodeFailedEvent = new();


    private bool _delayCreation;
    internal UniqueEventHelper _downloadEvent = new();
    internal double _dpiX = 96.0;
    internal double _dpiY = 96.0;

    internal DUCE.MultiChannelResource _duceResource;
    internal UniqueEventHelper<ExceptionEventArgs> _failedEvent = new();

    // cached properties. should always reflect the unmanaged copy
    internal PixelFormat _format = PixelFormats.Default;

    internal bool _isColorCorrected;
    internal bool _isSourceCached;

    // Setting this to true causes us to throw away the old DUCECompatiblePtr which contains
    // a cache of the bitmap in video memory. We'll create a new DUCECompatiblePtr and
    // eventually send the bitmap to video memory again.
    internal bool _needsUpdate;
    internal BitmapPalette _palette;
    internal int _pixelHeight;
    internal int _pixelWidth;
    internal UniqueEventHelper<DownloadProgressEventArgs> _progressEvent = new();

    internal object _syncObject;
    private bool _useVirtuals;

    // For propagating events in bitmap chains
    private WeakBitmapSourceEventSink _weakBitmapSourceEventSink;

    internal BitmapSourceSafeMILHandle _wicSource;


    protected BitmapSource()
    {
        // Synchronize for *this* object only by default.
        _syncObject = _bitmapInit;
        _isSourceCached = false;
    }

    internal BitmapSource(bool useVirtuals)
    {
        _useVirtuals = true;
        _isSourceCached = false;

        // Synchronize for *this* object only by default.
        _syncObject = _bitmapInit;
    }


    public virtual PixelFormat Format
    {
        get
        {
            ReadPreamble();
            EnsureShouldUseVirtuals();
            _bitmapInit.EnsureInitializedComplete();
            CompleteDelayedCreation();

            return _format;
        }
    }

    public virtual int PixelWidth
    {
        get
        {
            ReadPreamble();
            EnsureShouldUseVirtuals();
            _bitmapInit.EnsureInitializedComplete();
            CompleteDelayedCreation();

            return _pixelWidth;
        }
    }

    public virtual int PixelHeight
    {
        get
        {
            ReadPreamble();
            EnsureShouldUseVirtuals();
            _bitmapInit.EnsureInitializedComplete();
            CompleteDelayedCreation();

            return _pixelHeight;
        }
    }


    public virtual double DpiX
    {
        get
        {
            ReadPreamble();
            EnsureShouldUseVirtuals();
            _bitmapInit.EnsureInitializedComplete();
            CompleteDelayedCreation();

            return _dpiX;
        }
    }


    public virtual double DpiY
    {
        get
        {
            ReadPreamble();
            EnsureShouldUseVirtuals();
            _bitmapInit.EnsureInitializedComplete();
            CompleteDelayedCreation();

            return _dpiY;
        }
    }

    public virtual BitmapPalette Palette
    {
        get
        {
            ReadPreamble();
            EnsureShouldUseVirtuals();
            _bitmapInit.EnsureInitializedComplete();
            CompleteDelayedCreation();

            if (_palette == null)
                // update the local palette
                if (_format.Palettized)
                    _palette = BitmapPalette.CreateFromBitmapSource(this);

            return _palette;
        }
    }

    public virtual bool IsDownloading
    {
        get
        {
            ReadPreamble();
            return false;
        }
    }

    public override double Width
    {
        get
        {
            ReadPreamble();

            return GetWidthInternal();
        }
    }

    public override double Height
    {
        get
        {
            ReadPreamble();

            return GetHeightInternal();
        }
    }

    public override ImageMetadata Metadata
    {
        get
        {
            ReadPreamble();

            return null;
        }
    }

    internal override Size Size
    {
        get
        {
            ReadPreamble();

            return new Size(Math.Max(0, GetWidthInternal()),
                Math.Max(0, GetHeightInternal()));
        }
    }

    internal bool DelayCreation
    {
        get => _delayCreation;
        set
        {
            _delayCreation = value;

            if (_delayCreation) CreationCompleted = false;
        }
    }

    internal bool CreationCompleted { get; set; }

    internal object SyncObject
    {
        get
        {
            Debug.Assert(_syncObject != null);
            return _syncObject;
        }
    }

    internal bool IsSourceCached
    {
        get => _isSourceCached;
        set => _isSourceCached = value;
    }

    internal BitmapSourceSafeMILHandle WicSourceHandle
    {
        get
        {
            CompleteDelayedCreation();
            if (_wicSource == null || _wicSource.IsInvalid)
            {
                ManagedBitmapSource managedBitmapSource = new(this);
#if WPF_XPLAT
                _wicSource = new BitmapSourceSafeMILHandle(IntPtr.Zero);
#else
                _wicSource = new BitmapSourceSafeMILHandle(Marshal.GetComInterfaceForObject(
                        managedBitmapSource,
                        typeof(System.Windows.Media.Imaging.BitmapSource.IWICBitmapSource)));
#endif
            }

            return _wicSource;
        }
        set
        {
            if (value != null)
            {
                var wicSource = IntPtr.Zero;
                var _uuidWicBitmapSource = MILGuidData.IID_IWICBitmapSource;
                HRESULT.Check(UnsafeNativeMethods.MILUnknown.QueryInterface(
                    value,
                    ref _uuidWicBitmapSource,
                    out wicSource));

                _wicSource = new BitmapSourceSafeMILHandle(wicSource, value);
                UpdateCachedSettings();
            }
            else
            {
                _wicSource = null;
            }
        }
    }

    internal virtual BitmapSourceSafeMILHandle DUCECompatiblePtr
    {
        get
        {
            var /* IWICBitmapSource */
                pIWICSource = WicSourceHandle;
            BitmapSourceSafeMILHandle /* CWICWrapperBitmap as IWICBitmapSource */
                pCWICWrapperBitmap = null;

            // if we've already cached the ptr, reuse it.
            if (_convertedDUCEPtr != null && !_convertedDUCEPtr.IsInvalid)
            {
                // already in friendly format
                Debug.Assert(_isSourceCached);
            }
            else
            {
                if (UsableWithoutCache)
                {
                    // In the case that the source is cached (ie it is already an IWICBitmap),
                    // its possible that the bitmap is a demand bitmap. The demand bitmap only
                    // copies the source bits when absolutely required (ie CopyPixels). This means
                    // that if a decode frame is attached to the demand bitmap, it may decode bits
                    // on the render thread (bad!). To prevent that, we call CopyPixels for the first
                    // pixel which will decode the entire image.
                    //
                    // Ideally, we need an implementation of IWICBitmap that can cache on a scanline
                    // basis as well can be forced to "realize" its cache when requested. Consider
                    // adding a method on IWICBitmap such as RealizeCache(WICRect *).
                    //
                    Int32Rect sourceRect = new(0, 0, 1, 1);
                    var format = Format;
                    var bufferSize = (format.BitsPerPixel + 7) / 8;
                    var buffer = new byte[bufferSize];

                    // If the bitmap has corrupt pixel data, we may not have detected it until now.
                    // At this point the user cannot recover gracefully, so we'll display a 1x1 image
                    // similar to what LateBoundDecoder does before it's done downloading.

                    try
                    {
                        unsafe
                        {
                            fixed (void* pixelArray = &buffer[0])
                            {
                                HRESULT.Check(UnsafeNativeMethods.WICBitmapSource.CopyPixels(
                                    pIWICSource,
                                    ref sourceRect,
                                    (uint)bufferSize,
                                    (uint)bufferSize,
                                    (IntPtr)pixelArray
                                ));
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        RecoverFromDecodeFailure(e);

                        // the source will change during recovery, so we need to grab its new value
                        pIWICSource = WicSourceHandle;
                    }
                }
                else // needs caching
                {
                    BitmapSourceSafeMILHandle pIWicConverter = null;

                    using FactoryMaker factoryMaker = new();
                    try
                    {
                        if (!HasCompatibleFormat)
                        {
                            var destFmt = GetClosestDUCEFormat(Format, Palette).Guid;

                            // This forces a cached system memory copy of the image in PARGB32 format.  This is
                            // necessary to avoid format conversion in the UCE during render and accompanying
                            // sychronization locks with UI thread during bitmap access.

                            HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateFormatConverter(
                                factoryMaker.ImagingFactoryPtr,
                                out pIWicConverter));

                            HRESULT.Check(UnsafeNativeMethods.WICFormatConverter.Initialize(
                                pIWicConverter,
                                pIWICSource,
                                ref destFmt,
                                DitherType.DitherTypeNone,
                                new SafeMILHandle(IntPtr.Zero),
                                0,
                                WICPaletteType.WICPaletteTypeCustom));

                            pIWICSource = pIWicConverter;
                        }


                        try
                        {
                            HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFromSource(
                                factoryMaker.ImagingFactoryPtr,
                                pIWICSource,
                                WICBitmapCreateCacheOptions.WICBitmapCacheOnLoad,
                                out pIWICSource));
                        }
                        catch (Exception e)
                        {
                            RecoverFromDecodeFailure(e);

                            // the source will change during recovery, so we need to grab its new value
                            pIWICSource = WicSourceHandle;
                        }

                        _isSourceCached = true;
                    }
                    finally
                    {
                        pIWicConverter?.Close();
                    }
                }

                HRESULT.Check(UnsafeNativeMethods.MilCoreApi.CreateCWICWrapperBitmap(
                    pIWICSource,
                    out pCWICWrapperBitmap));

                UnsafeNativeMethods.MILUnknown.AddRef(pCWICWrapperBitmap);
                _convertedDUCEPtr = new BitmapSourceSafeMILHandle(pCWICWrapperBitmap.DangerousGetHandle(), pIWICSource);
            }

            return _convertedDUCEPtr;
        }
    }


    //
    // Workaround for a behavior change caused by a bug fix
    //
    // According to the old implementation, CopyCommon will clone the download events as
    // well (_asdfEvent = sourceBitmap._asdfEvent.Clone();). The problem with this is the
    // _asdfEvent.Clone() will also clone all the delegates currently attached to _asdfEvent,
    // so anyone listening to the original would be implicitly listening to the clone as well.
    //
    // The bug was that BitmapFrameDecode's clone was broken if it was made while the original
    // BFD was still downloading. The clone never does anything, so it doesn't update to show
    // the image after download completes and doesn't fire any events. So the net effect is
    // that anyone attached to the original BFD would still see only 1 event get fired despite
    // implicitly listening to the clone as well.
    //
    // The problem comes in when the BFD clone got fixed. It'll now update to show the image,
    // but it will also start firing events. So people listening to the original BFD will now
    // see a behavior change (used to get download only once, but will now get download from
    // the fixed clone as well). This flag is introduced as a workaround. When it's true,
    // CopyCommon works as it did before: delegates get copied. When it's false, delegates do
    // not get copied. BitmapFrameDecode will override this to return false in order to
    // simulate the old BFD behavior when clones didn't fire and the listeners on the original
    // only got the event once.
    //
    internal virtual bool ShouldCloneEventDelegates => true;

#if WPF_XPLAT
    internal ImageId VeloraImageId { get; set; }
#endif

    // Whether or not the _wicSource handle must be cached on the UI Thread
    // before being passed to the render thread.
    internal bool UsableWithoutCache => HasCompatibleFormat && _isSourceCached;

    // Whether or not the _wicSource has a pixel format that is compatible
    // with the render thread.
    internal bool HasCompatibleFormat => IsCompatibleFormat(Format);

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            return AddRefOnChannelCore(channel);
        }
    }

    int DUCE.IResource.GetChannelCount()
    {
        return GetChannelCountCore();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return GetChannelCore(index);
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            ReleaseOnChannelCore(channel);
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            return GetHandleCore(channel);
        }
    }

    public static BitmapSource Create(
        int pixelWidth,
        int pixelHeight,
        double dpiX,
        double dpiY,
        PixelFormat pixelFormat,
        BitmapPalette palette,
        Array pixels,
        int stride
    )
    {
        return new CachedBitmap(
            pixelWidth, pixelHeight,
            dpiX, dpiY,
            pixelFormat, palette,
            pixels, stride);
    }


    public static BitmapSource Create(
        int pixelWidth,
        int pixelHeight,
        double dpiX,
        double dpiY,
        PixelFormat pixelFormat,
        BitmapPalette palette,
        IntPtr buffer,
        int bufferSize,
        int stride
    )
    {
        return new CachedBitmap(
            pixelWidth, pixelHeight,
            dpiX, dpiY,
            pixelFormat, palette,
            buffer, bufferSize, stride);
    }

    public new BitmapSource Clone()
    {
        return (BitmapSource)base.Clone();
    }

    public new BitmapSource CloneCurrentValue()
    {
        return (BitmapSource)base.CloneCurrentValue();
    }

    public virtual event EventHandler DownloadCompleted
    {
        add
        {
            WritePreamble();
            _downloadEvent.AddEvent(value);
        }
        remove
        {
            WritePreamble();
            _downloadEvent.RemoveEvent(value);
        }
    }

    public virtual event EventHandler<DownloadProgressEventArgs> DownloadProgress
    {
        add
        {
            WritePreamble();
            _progressEvent.AddEvent(value);
        }
        remove
        {
            WritePreamble();
            _progressEvent.RemoveEvent(value);
        }
    }

    public virtual event EventHandler<ExceptionEventArgs> DownloadFailed
    {
        add
        {
            WritePreamble();
            _failedEvent.AddEvent(value);
        }
        remove
        {
            WritePreamble();
            _failedEvent.RemoveEvent(value);
        }
    }

    public virtual event EventHandler<ExceptionEventArgs> DecodeFailed
    {
        add
        {
            WritePreamble();
            EnsureShouldUseVirtuals();
            _decodeFailedEvent.AddEvent(value);
        }
        remove
        {
            WritePreamble();
            EnsureShouldUseVirtuals();
            _decodeFailedEvent.RemoveEvent(value);
        }
    }


    public virtual void CopyPixels(Int32Rect sourceRect, Array pixels, int stride, int offset)
    {
        EnsureShouldUseVirtuals();

        // Demand Site Of origin on the URI if it passes then this  information is ok to expose
        CheckIfSiteOfOrigin();

        CriticalCopyPixels(sourceRect, pixels, stride, offset);
    }

    public virtual void CopyPixels(Array pixels, int stride, int offset)
    {
        var sourceRect = Int32Rect.Empty;
        EnsureShouldUseVirtuals();

        // Demand Site Of origin on the URI if it passes then this  information is ok to expose
        CheckIfSiteOfOrigin();

        CopyPixels(sourceRect, pixels, stride, offset);
    }

    public virtual void CopyPixels(Int32Rect sourceRect, IntPtr buffer, int bufferSize, int stride)
    {
        ReadPreamble();
        EnsureShouldUseVirtuals();
        _bitmapInit.EnsureInitializedComplete();
        CompleteDelayedCreation();

        // Demand Site Of origin on the URI if it passes then this  information is ok to expose
        CheckIfSiteOfOrigin();

        CriticalCopyPixels(sourceRect, buffer, (uint)bufferSize, stride);
    }


    private double GetWidthInternal()
    {
        return PixelsToDIPs(DpiX, PixelWidth);
    }

    private double GetHeightInternal()
    {
        return PixelsToDIPs(DpiY, PixelHeight);
    }

    internal void CompleteDelayedCreation()
    {
        // Protect against multithreaded contention on delayed creation.
        if (DelayCreation)
            lock (_syncObject)
            {
                if (DelayCreation)
                {
                    EnsureShouldUseVirtuals();

                    DelayCreation = false;

                    try
                    {
                        FinalizeCreation();
                    }
                    catch
                    {
                        DelayCreation = true;
                        throw;
                    }

                    CreationCompleted = true;
                }
            }
    }

    internal virtual void FinalizeCreation()
    {
        throw new NotImplementedException();
    }

    private void EnsureShouldUseVirtuals()
    {
        if (!_useVirtuals) throw new NotImplementedException();
    }

    internal virtual void UpdateCachedSettings()
    {
        EnsureShouldUseVirtuals();

        uint pw, ph;

        lock (_syncObject)
        {
            _format = PixelFormat.GetPixelFormat(_wicSource);

            HRESULT.Check(UnsafeNativeMethods.WICBitmapSource.GetSize(
                _wicSource,
                out pw,
                out ph));

            HRESULT.Check(UnsafeNativeMethods.WICBitmapSource.GetResolution(
                _wicSource,
                out _dpiX,
                out _dpiY));
        }

        _pixelWidth = (int)pw;
        _pixelHeight = (int)ph;
    }

    internal unsafe void CriticalCopyPixels(Int32Rect sourceRect, Array pixels, int stride, int offset)
    {
        ReadPreamble();
        _bitmapInit.EnsureInitializedComplete();
        CompleteDelayedCreation();

        ArgumentNullException.ThrowIfNull(pixels);

        if (pixels.Rank != 1)
            throw new ArgumentException(SR.Collection_BadRank, nameof(pixels));

        if (offset < 0) HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_VALUEOVERFLOW);

        var elementSize = -1;

        if (pixels is byte[])
            elementSize = 1;
        else if (pixels is short[] || pixels is ushort[])
            elementSize = 2;
        else if (pixels is int[] || pixels is uint[] || pixels is float[])
            elementSize = 4;
        else if (pixels is double[])
            elementSize = 8;

        if (elementSize == -1)
            throw new ArgumentException(SR.Image_InvalidArrayForPixel);

        var destBufferSize = checked((uint)elementSize * (uint)(pixels.Length - offset));

        // Check whether offset is out of bounds manually
        if (offset >= pixels.Length)
            throw new IndexOutOfRangeException();

        fixed (byte* pixelArray =
                   &Unsafe.AddByteOffset(ref MemoryMarshal.GetArrayDataReference(pixels), (nint)offset * elementSize))
        {
            CriticalCopyPixels(sourceRect, (nint)pixelArray, destBufferSize, stride);
        }
    }

    internal void CriticalCopyPixels(Int32Rect sourceRect, IntPtr buffer, uint bufferSize, int stride)
    {
        if (buffer == IntPtr.Zero)
            throw new ArgumentNullException(nameof(buffer));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stride);

        if (sourceRect.Width <= 0)
            sourceRect.Width = PixelWidth;

        if (sourceRect.Height <= 0)
            sourceRect.Height = PixelHeight;

        ArgumentOutOfRangeException.ThrowIfGreaterThan(sourceRect.Width, PixelWidth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sourceRect.Height, PixelHeight);

        var minStride = checked((sourceRect.Width * Format.BitsPerPixel + 7) / 8);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, minStride);

        var minRequiredDestSize = checked((uint)stride * (uint)(sourceRect.Height - 1) + (uint)minStride);
        ArgumentOutOfRangeException.ThrowIfLessThan(bufferSize, minRequiredDestSize);

        lock (_syncObject)
        {
            HRESULT.Check(UnsafeNativeMethods.WICBitmapSource.CopyPixels(
                WicSourceHandle,
                ref sourceRect,
                (uint)stride,
                bufferSize,
                buffer
            ));
        }
    }

    protected void CheckIfSiteOfOrigin()
    {
        string uri = null;

        // This call is inheritance demand protected. It is overridden in
        // BitmapFrameDecoder and BitmapImage
        if (CanSerializeToString())
            // This call returns the URI either as an absolute URI which the user
            // passed in, in the first place or as the string "image"
            // we only allow this code to succeed in the case of Uri and if it is site of
            // origin or pack:. In all other conditions we fail
            uri = ConvertToString(null, null);
    }

    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        base.UpdateResource(channel, skipOnChannelCheck);

        UpdateBitmapSourceResource(channel, skipOnChannelCheck);
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_BITMAPSOURCE))
            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);

        return _duceResource.GetHandle(channel);
    }

    internal override int GetChannelCountCore()
    {
        return _duceResource.GetChannelCount();
    }

    internal override DUCE.Channel GetChannelCore(int index)
    {
        return _duceResource.GetChannel(index);
    }

    internal virtual void UpdateBitmapSourceResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        if (_needsUpdate)
        {
            _convertedDUCEPtr = null;
            _needsUpdate = false;
        }

        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
            // We may end up loading in the bitmap bits so it's necessary to take the sync lock here.
            lock (_syncObject)
            {
                channel.SendCommandBitmapSource(
                    _duceResource.GetHandle(channel),
                    DUCECompatiblePtr
                );
            }
    }

    internal void RecoverFromDecodeFailure(Exception e)
    {
        // Set the source to an empty image in case the user doesn't respond to the failed event
        var pixels = new byte[4];
        WicSourceHandle = Create(1, 1, 96, 96, PixelFormats.Pbgra32, null, pixels, 4).WicSourceHandle;
        IsSourceCached = true;

        // Let the user know that we've failed to decode so they can gracefully handle the failure.
        // Typically, the user would replace this image with a "failure" image
        OnDecodeFailed(this, new ExceptionEventArgs(e));
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        _duceResource.ReleaseOnChannel(channel);
    }

    internal override DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        return _duceResource.GetHandle(channel);
    }

    internal static PixelFormat GetClosestDUCEFormat(PixelFormat format, BitmapPalette palette)
    {
        var i = Array.IndexOf(s_supportedDUCEFormats, format);

        if (i != -1) return s_supportedDUCEFormats[i];

        var bitsPerPixel = format.InternalBitsPerPixel;

        if (bitsPerPixel == 1) return PixelFormats.Indexed1;

        if (bitsPerPixel == 2) return PixelFormats.Indexed2;

        if (bitsPerPixel <= 4) return PixelFormats.Indexed4;

        if (bitsPerPixel <= 8) return PixelFormats.Indexed8;

        if (bitsPerPixel <= 16 &&
            format.Format != PixelFormatEnum.Gray16) // For Gray16, one of the RGB Formats is closest
            return PixelFormats.Bgr555;

        if (format.HasAlpha || BitmapPalette.DoesPaletteHaveAlpha(palette)) return PixelFormats.Pbgra32;

        return PixelFormats.Bgr32;
    }

    internal static BitmapSourceSafeMILHandle CreateCachedBitmap(
        BitmapFrame frame,
        BitmapSourceSafeMILHandle wicSource,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        BitmapPalette palette
    )
    {
        BitmapSourceSafeMILHandle wicConverter = null;
        BitmapSourceSafeMILHandle wicConvertedSource = null;

        // For NoCache, return the original
        if (cacheOption == BitmapCacheOption.None) return wicSource;

        using (FactoryMaker factoryMaker = new())
        {
            var wicFactory = factoryMaker.ImagingFactoryPtr;
            var changeFormat = false;
            var originalFmt = PixelFormats.Pbgra32;

            var wicCache = WICBitmapCreateCacheOptions.WICBitmapCacheOnLoad;
            if (cacheOption == BitmapCacheOption.OnDemand)
                wicCache = WICBitmapCreateCacheOptions.WICBitmapCacheOnDemand;

            originalFmt = PixelFormat.GetPixelFormat(wicSource);
            var destFmt = originalFmt;

            // check that we need to change the format of the bitmap
            if (0 == (createOptions & BitmapCreateOptions.PreservePixelFormat))
            {
                if (!IsCompatibleFormat(originalFmt))
                    changeFormat = true;

                destFmt = GetClosestDUCEFormat(originalFmt, palette);
            }

            if (frame != null &&
                (createOptions & BitmapCreateOptions.IgnoreColorProfile) == 0 &&
                frame.ColorContexts != null &&
                frame.ColorContexts[0] != null &&
                frame.ColorContexts[0].IsValid &&
                !frame._isColorCorrected &&
                PixelFormat.GetPixelFormat(wicSource).Format != PixelFormatEnum.Extended
               )
            {
                ColorContext destinationColorContext;

                // We need to make sure, we can actually create the ColorContext for the destination destFmt
                // If the destFmt is gray or scRGB, the following is not supported, so we cannot
                // create the ColorConvertedBitmap
                try
                {
                    destinationColorContext = new ColorContext(destFmt);
                }
                catch (NotSupportedException)
                {
                    destinationColorContext = null;
                }

                if (destinationColorContext != null)
                {
                    // NOTE: Never do this for a non-MIL pixel format, because the format converter has
                    // special knowledge to deal with the profile

                    var conversionSuccess = false;
                    var badColorContext = false;

                    // First try if the color converter can handle the source format directly
                    // Its possible that the color converter does not support certain pixelformats, so put a try/catch here.
                    try
                    {
                        ColorConvertedBitmap colorConvertedBitmap = new(
                            frame,
                            frame.ColorContexts[0],
                            destinationColorContext,
                            destFmt
                        );

                        wicSource = colorConvertedBitmap.WicSourceHandle;
                        frame._isColorCorrected = true;
                        conversionSuccess = true;
                        changeFormat = false; // Changeformat no longer necessary, because destFmt already created
                        // by ColorConvertedBitmap
                    }
                    catch (NotSupportedException)
                    {
                    }
                    catch (FileFormatException)
                    {
                        // If the file contains a bad color context, we catch the exception here
                        // and don't bother trying the color conversion below, since color transform isn't possible
                        // with the given color context.
                        badColorContext = true;
                    }

                    if (!conversionSuccess && changeFormat && !badColorContext)
                    {
                        // If the conversion failed, we first use
                        // a FormatConvertedBitmap, and then Color Convert that one...
                        changeFormat = false;

                        FormatConvertedBitmap formatConvertedBitmap = new(frame, destFmt, null, 0.0);

                        ColorConvertedBitmap colorConvertedBitmap = new(
                            formatConvertedBitmap,
                            frame.ColorContexts[0],
                            destinationColorContext,
                            destFmt
                        );

                        wicSource = colorConvertedBitmap.WicSourceHandle;
                        frame._isColorCorrected = true;
                        Debug.Assert(destFmt == colorConvertedBitmap.Format);
                        changeFormat = false; // Changeformat no longer necessary, because destFmt already created
                        // by ColorConvertedBitmap
                    }
                }
            }

            if (changeFormat)
            {
                // start up a format converter
                var fmtDestFmt = destFmt.Guid;
                HRESULT.Check(UnsafeNativeMethods.WICCodec.WICConvertBitmapSource(
                    ref fmtDestFmt,
                    wicSource,
                    out wicConverter));

                // dump the converted contents into a bitmap
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFromSource(
                    wicFactory,
                    wicConverter,
                    wicCache,
                    out wicConvertedSource));
            }
            else
            {
                // Create the unmanaged resources
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFromSource(
                    wicFactory,
                    wicSource,
                    wicCache,
                    out wicConvertedSource));
            }

            wicConvertedSource.CalculateSize();
        }

        return wicConvertedSource;
    }

    private void OnDecodeFailed(object sender, ExceptionEventArgs e)
    {
        _decodeFailedEvent.InvokeEvents(this, e);
    }


    // When the final link in a bitmap chain's download completes, its sets a new WicSourceHandle
    // This change must propagate up the entire chain through DownloadCompleted events

    private void OnSourceDownloadCompleted(object sender, EventArgs e)
    {
        // _weakBitmapSourceEventSink might be null. If the link down the chain was cloned, then
        // this link's event listeners would be cloned as well. As a result, this BitmapSource
        // will be listening to both the original and the clone's events, so it may get the event
        // twice.
        //         TransformedBitmap --> CachedBitmap
        //                     |
        //                     | (caused by cloning the event helper on CachedBitmap)
        //                     +-------> CachedBitmap (clone)
        // So this BitmapSource will get DownloadCompleted from both the link down the chain and
        // its clone at the same time. The first event should be handled normally, whilethe 
        // second event is a duplicate and should be silently ignored.
        if (_weakBitmapSourceEventSink != null)
        {
            CleanUpWeakEventSink();

            // Need to call FinalizeCreation to create the new WicSourceHandle, but only in some 
            // circumstances. If this BitmapSource isn't done initializing, then there's no need 
            // to call FinalizeCreation since it will be called in EndInit.
            // FinalizeCreation makes use of properties on the object, and can throw if they're
            // not set properly. Use IsValidForFinalizeCreation to validate, but don't throw
            // if the validation fails.
            if (_bitmapInit.IsInitAtLeastOnce &&
                IsValidForFinalizeCreation(false))
            {
                // FinalizeCreation() can throw because it usually makes pinvokes to things
                // that return HRESULTs. Since firing the download events up the chain is
                // new behavior in 4.0, these exceptions are breaking plus they aren't catchable
                // by user code. This is mostly here for ColorConvertedBitmap throwing with
                // a bad color context, but the fact that any BitmapSource could throw and
                // it wouldn't be catchable is justification enough to eat them all for now...
                //
                try
                {
                    FinalizeCreation();
                    _needsUpdate = true;
                }
                catch
                {
                }

                _downloadEvent.InvokeEvents(this, e);
            }
        }
    }

    private void OnSourceDownloadFailed(object sender, ExceptionEventArgs e)
    {
        // _weakBitmapSourceEventSink might be null. If the link down the chain was cloned, then
        // this link's event listeners would be cloned as well. As a result, this BitmapSource
        // will be listening to both the original and the clone's events, so it may get the event
        // twice.
        //         TransformedBitmap --> CachedBitmap
        //                     |
        //                     | (caused by cloning the event helper on CachedBitmap)
        //                     +-------> CachedBitmap (clone)
        // So this BitmapSource will get DownloadFailed from both the link down the chain and
        // its clone at the same time. The first event should be handled normally, whilethe 
        // second event is a duplicate and should be silently ignored.
        if (_weakBitmapSourceEventSink != null)
        {
            CleanUpWeakEventSink();

            _failedEvent.InvokeEvents(this, e);
        }
    }

    private void OnSourceDownloadProgress(object sender, DownloadProgressEventArgs e)
    {
        _progressEvent.InvokeEvents(this, e);
    }

    private void CleanUpWeakEventSink()
    {
        // Situation:
        // +------+ --a--> +-------------------+ --c--> +------------------+
        // | this |        | (weak event sink) |        | nextBitmapSource |
        // +------+ <--b-- +-------------------+ <--d-- +------------------+
        //     |                                                  ^
        //     +---------------------e----------------------------+
        // a is the _weakBitmapSourceEventSink reference
        // b is a WeakReference from _weakBitmapSourceEventSink back to this
        // c is the WeakBitmapSourceEventSink.EventSource property
        // d is the implicit reference due to _weakBitmapSourceEventSink attaching a handler
        //   to nextBitmapSource
        // e is the Source property on TransformedBitmap, etc
        // nextBitmapSource fired DownloadCompleted/Failed, so we're detaching the event 
        // handlers and cleaning up _weakBitmapSourceEventSink

        // Remove link c, link d
        // Remove the reference from the weak event sink
        // This implicitly removes link d as well (the EventSource setter detaches from the
        // old event source)
        // Note: this is NOT redundant, even if you detach explicitly somewhere else
        // If nextBitmapSource ever gets cloned, then the cloned nextBitmapSource will
        // contain the same delegates as nextBitmapSource, which includes the weak
        // event sink. So although we'll be cleaning up link a, the cloned
        // nextBitmapSource will still have a strong reference back to the weak
        // event sink
        _weakBitmapSourceEventSink.EventSource = null;

        // Remove link a
        _weakBitmapSourceEventSink = null;

        // Link b is a WeakReference and will not cause leaks

        // After:
        // +------+        +-------------------+        +------------------+
        // | this |        | (weak event sink) |        | nextBitmapSource |
        // +------+ <--b-- +-------------------+        +------------------+
        //     |                                                  ^
        //     +---------------------e----------------------------+
        // The weak event sink can be collected, unless a cloned nextBitmapSource is 
        // still referencing it.
        // this can be collected if it's not being explicitly referenced
        // nextBitmapSource can be collected if it/this isn't being explicitly referenced
    }

    // Needs to be internal, called by subclasses to attach handlers when their Source changes
    internal void RegisterDownloadEventSource(BitmapSource eventSource)
    {
        _weakBitmapSourceEventSink ??= new WeakBitmapSourceEventSink(this);
        _weakBitmapSourceEventSink.EventSource = eventSource;
    }

    // Needs to be internal, called by BitmapImage to detach handlers from the dummy downloading
    // BitmapFrameDecode's chain
    internal void UnregisterDownloadEventSource()
    {
        if (_weakBitmapSourceEventSink != null) CleanUpWeakEventSink();
    }

    // Sometimes FinalizeCreation can't be called (e.g. when a ColorConvertedBitmap has no 
    // SourceColorContext or no DestinationColorContext). EndInit needs to make these 
    // checks before it calls FinalizeCreation, but so does OnSourceDownloadCompleted. 
    // Therefore, the validation has been factored out into this method.
    // If the validation fails in EndInit, an exception should be thrown. If the validation
    // fails in OnSourceDownloadCompleted, there should be no exception. Therefore, the
    // throwIfInvalid flag is provided.
    internal virtual bool IsValidForFinalizeCreation(bool throwIfInvalid)
    {
        return true;
    }


    protected override bool FreezeCore(bool isChecking)
    {
        if (!base.FreezeCore(isChecking)) return false;

        if (IsDownloading) return false;

        return true;
    }

    private void CopyCommon(BitmapSource sourceBitmap)
    {
        _useVirtuals = sourceBitmap._useVirtuals;
        _delayCreation = sourceBitmap.DelayCreation;
        CreationCompleted = sourceBitmap.CreationCompleted;
        WicSourceHandle = sourceBitmap.WicSourceHandle; // always do this near the top
        _syncObject = sourceBitmap.SyncObject;
        IsSourceCached = sourceBitmap.IsSourceCached;

        //
        // Decide on whether to stick with the old behavior of cloning delegates attached to
        // the events or not depending on the ShouldCloneEventDelegates property. It always
        // returns true, except in BitmapFrameDecode where it's overridden to return false.
        // See the comments for ShouldCloneEventDelegates for more details.
        //
        if (ShouldCloneEventDelegates)
        {
            if (sourceBitmap._downloadEvent != null) _downloadEvent = sourceBitmap._downloadEvent.Clone();

            if (sourceBitmap._progressEvent != null) _progressEvent = sourceBitmap._progressEvent.Clone();

            if (sourceBitmap._failedEvent != null) _failedEvent = sourceBitmap._failedEvent.Clone();

            if (sourceBitmap._decodeFailedEvent != null) _decodeFailedEvent = sourceBitmap._decodeFailedEvent.Clone();
        }
        //
        // else do nothing
        // the events are already created (they're initialized in the field declarations)
        //

        _format = sourceBitmap.Format;
        _pixelWidth = sourceBitmap.PixelWidth;
        _pixelHeight = sourceBitmap.PixelHeight;
        _dpiX = sourceBitmap.DpiX;
        _dpiY = sourceBitmap.DpiY;
        _palette = sourceBitmap.Palette;

        //
        // If a BitmapSource is part of a chain, then it will have handlers attached 
        // to the BitmapSource down the chain, X. When X gets cloned, the delegates 
        // in its events get cloned as well, so now the original BitmapSource will have 
        // handlers attached both to X and the X's clone. Here, have the BitmapSource 
        // detach from X's clone.
        // Note that since DependencyProperties are cloned first and since Source is a 
        // DependencyProperty, the clone's Source would already be set at this point, 
        // and the SourcePropertyChangedHook would have created a _weakBitmapSourceEventSink
        // object.
        //
        if (_weakBitmapSourceEventSink != null &&
            sourceBitmap._weakBitmapSourceEventSink != null)
            sourceBitmap._weakBitmapSourceEventSink.DetachSourceDownloadHandlers(
                _weakBitmapSourceEventSink.EventSource);
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (BitmapSource)sourceFreezable;
        base.CloneCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (BitmapSource)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (BitmapSource)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (BitmapSource)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    // Whether or not the specified format is compatible with the render
    // thread.
    internal static bool IsCompatibleFormat(PixelFormat format)
    {
        return Array.IndexOf(s_supportedDUCEFormats, format) != -1;
    }


    // Guid: IID_IWICBitmapSource
    [ComImport]
    [Guid("00000120-a8f2-4877-ba0a-fd2b6645fb94")]
    [InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IWICBitmapSource
    {
        [PreserveSig]
        int GetSize(
            out int puiWidth,
            out int puiHeight
        );

        [PreserveSig]
        int GetPixelFormat(
            out Guid guidFormat
        );

        [PreserveSig]
        int GetResolution(
            out double pDpiX,
            out double pDpiY
        );

        [PreserveSig]
        int GetPalette(
            IntPtr /* IWICPalette */ pIPalette
        );

        // SizeParamIndex says which parameter specifies the size of the array,
        // which we are saying is cbStride.
        [PreserveSig]
        int CopyPixels(
            IntPtr prc,
            int cbStride,
            int cbPixels,
            IntPtr pvPixels
        );
    }


    [ClassInterface(ClassInterfaceType.None)]
    internal class ManagedBitmapSource : IWICBitmapSource
    {
        // When someone derives from BitmapSource, we create an instance
        // of the ManagedBitmapSource wrapping the instance to implement
        // the actual IWicBitmapSource interface for MIL to use.  We use
        // COM interop (Marshal.GetComInterfaceForObject) to cast the
        // ManagedBitmapSource to the COM interface.  This pins the
        // ManagedBitmapSource behind the reference-counted COM interface,
        // which is then stored in a BitmapSourceSafeMILHandle, which is
        // held by the original BitmapSource instance.  The pinned
        // ManagedBitmapSource also holds a reference to the orginal
        // BitmapSource, thus a cycle is created that cannot be broken by
        // the GC.
        //
        // It looks like this:
        //
        // CustomBitmapSource --> 
        //   BitmapSourceSafeMILHandle (ref counted) -->
        //     ManagedBitmapSource -->
        //       CustomBitmapSource
        //
        // To avoid this cycle, we hold a weak reference  to the original
        // BitmapSource.
        private readonly WeakReference<BitmapSource> _bitmapSource;

        public ManagedBitmapSource(BitmapSource bitmapSource)
        {
            ArgumentNullException.ThrowIfNull(bitmapSource);
            _bitmapSource = new WeakReference<BitmapSource>(bitmapSource);
        }

        int IWICBitmapSource.GetSize(out int puiWidth, out int puiHeight)
        {
            if (_bitmapSource.TryGetTarget(out var bitmapSource))
            {
                puiWidth = bitmapSource.PixelWidth;
                puiHeight = bitmapSource.PixelHeight;
                return NativeMethods.S_OK;
            }

            puiWidth = 0;
            puiHeight = 0;
            return NativeMethods.E_FAIL;
        }

        int IWICBitmapSource.GetPixelFormat(out Guid guidFormat)
        {
            if (_bitmapSource.TryGetTarget(out var bitmapSource))
            {
                guidFormat = bitmapSource.Format.Guid;
                return NativeMethods.S_OK;
            }

            guidFormat = Guid.Empty;
            return NativeMethods.E_FAIL;
        }

        int IWICBitmapSource.GetResolution(out double pDpiX, out double pDpiY)
        {
            if (_bitmapSource.TryGetTarget(out var bitmapSource))
            {
                pDpiX = bitmapSource.DpiX;
                pDpiY = bitmapSource.DpiY;
                return NativeMethods.S_OK;
            }

            pDpiX = 0.0;
            pDpiY = 0.0;
            return NativeMethods.E_FAIL;
        }

        int IWICBitmapSource.GetPalette(IntPtr /* IWICPalette */ pIPalette)
        {
            if (_bitmapSource.TryGetTarget(out var bitmapSource))
            {
                var palette = bitmapSource.Palette;
                if (palette == null || palette.InternalPalette == null || palette.InternalPalette.IsInvalid)
                    return (int)WinCodecErrors.WINCODEC_ERR_PALETTEUNAVAILABLE;

                HRESULT.Check(UnsafeNativeMethods.WICPalette.InitializeFromPalette(pIPalette, palette.InternalPalette));
                return NativeMethods.S_OK;
            }

            return NativeMethods.E_FAIL;
        }

        int IWICBitmapSource.CopyPixels(IntPtr prc, int cbStride, int cbPixels, IntPtr pvPixels)
        {
            if (cbStride < 0) return NativeMethods.E_INVALIDARG;

            if (pvPixels == IntPtr.Zero) return NativeMethods.E_INVALIDARG;

            if (_bitmapSource.TryGetTarget(out var bitmapSource))
            {
                Int32Rect rc;

                if (prc == IntPtr.Zero)
                    rc = new Int32Rect(0, 0, bitmapSource.PixelWidth, bitmapSource.PixelHeight);
                else
                    rc = Marshal.PtrToStructure<Int32Rect>(prc);

                int rectHeight, rectWidth;

                rectHeight = rc.Height;
                rectWidth = rc.Width;

                if (rc.Width < 1 || rc.Height < 1) return NativeMethods.E_INVALIDARG;

                // assuming cbStride can't be negative, but that prc.Height can
                var pfStruct = bitmapSource.Format;

                if (pfStruct.Format is PixelFormatEnum.Default or
                    PixelFormatEnum.Extended)
                    return (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDPIXELFORMAT;


                var rectRowSize = checked((rectWidth * pfStruct.InternalBitsPerPixel + 7) / 8);

                if (cbPixels < checked((rectHeight - 1) * cbStride + rectRowSize))
                    return (int)WinCodecErrors.WINCODEC_ERR_INSUFFICIENTBUFFER;

                // Need to marshal
                var arraySize = checked(rectHeight * rectRowSize);
                var managedArray = new byte[arraySize];

                // perform the copy
                bitmapSource.CopyPixels(rc, managedArray, rectRowSize, 0);

                {
                    // transfer the contents of the relevant rect from the managed array to pvPixels
                    var rowPtr = pvPixels.ToInt64();
                    for (var y = 0; y < rectHeight; y++)
                    {
                        Marshal.Copy(managedArray, y * rectRowSize, new IntPtr(rowPtr), rectRowSize);
                        rowPtr += cbStride;
                    }
                }

                return NativeMethods.S_OK;
            }

            return NativeMethods.E_FAIL;
        }
    }


    // Used to propagate DownloadCompleted events for bitmap chains

    // The simple way is to just have this BitmapSource add handlers to the chained 
    // BitmapSource's DownloadCompleted/DownloadFailed event. But that creates 
    // an implicit strong reference from the child back to this. Since multiple chains can 
    // contain the child, this BitmapSource can prevent BitmapSources in another chain 
    // from being collected.
    // (A) <-----------------> (B)
    // (C) <--> (D) <--> (E) <--^
    // A existing prevents C's entire chain from being collected

    // The weak event sink prevents a strong reference from the chained BitmapSource
    // back to this one.
    // (A) --> (weak) <--> (B)

    private class WeakBitmapSourceEventSink : WeakReference
    {
        private BitmapSource _eventSource;

        public WeakBitmapSourceEventSink(BitmapSource bitmapSource)
            : base(bitmapSource)
        {
        }

        public BitmapSource EventSource
        {
            get => _eventSource;
            set
            {
                if (_eventSource != null) DetachSourceDownloadHandlers(_eventSource);

                _eventSource = value;

                if (_eventSource != null) AttachSourceDownloadHandlers();
            }
        }

        public void OnSourceDownloadCompleted(object sender, EventArgs e)
        {
            if (Target is BitmapSource bitmapSource)
                bitmapSource.OnSourceDownloadCompleted(bitmapSource, e);
            else
                DetachSourceDownloadHandlers(EventSource);
        }

        public void OnSourceDownloadFailed(object sender, ExceptionEventArgs e)
        {
            if (Target is BitmapSource bitmapSource)
                bitmapSource.OnSourceDownloadFailed(bitmapSource, e);
            else
                DetachSourceDownloadHandlers(EventSource);
        }

        public void OnSourceDownloadProgress(object sender, DownloadProgressEventArgs e)
        {
            if (Target is BitmapSource bitmapSource)
                bitmapSource.OnSourceDownloadProgress(bitmapSource, e);
            else
                DetachSourceDownloadHandlers(EventSource);
        }

        public void DetachSourceDownloadHandlers(BitmapSource source)
        {
            if (!source.IsFrozen)
            {
                source.DownloadCompleted -= OnSourceDownloadCompleted;
                source.DownloadFailed -= OnSourceDownloadFailed;
                source.DownloadProgress -= OnSourceDownloadProgress;
            }
        }

        public void AttachSourceDownloadHandlers()
        {
            if (!_eventSource.IsFrozen)
            {
                _eventSource.DownloadCompleted += OnSourceDownloadCompleted;
                _eventSource.DownloadFailed += OnSourceDownloadFailed;
                _eventSource.DownloadProgress += OnSourceDownloadProgress;
            }
        }
    }
}