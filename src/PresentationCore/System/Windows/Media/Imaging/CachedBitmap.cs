// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed class CachedBitmap : BitmapSource
{
    private BitmapCacheOption _cacheOption = BitmapCacheOption.Default;
    private BitmapCreateOptions _createOptions = BitmapCreateOptions.None;

    private BitmapSource _source;

    public CachedBitmap(BitmapSource source, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
        : base(true) // Use base class virtuals
    {
        ArgumentNullException.ThrowIfNull(source);

        BeginInit();
        _source = source;
        RegisterDownloadEventSource(_source);
        _createOptions = createOptions;
        _cacheOption = cacheOption;
        _syncObject = source.SyncObject;

        EndInit();
    }

    internal CachedBitmap(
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
        : base(true) // Use base class virtuals
    {
        InitFromMemoryPtr(pixelWidth, pixelHeight, dpiX, dpiY,
            pixelFormat, palette,
            buffer, bufferSize, stride);
    }

    internal CachedBitmap(BitmapSourceSafeMILHandle bitmap) : base(true)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        // We're not calling CachedBitmap.Begin/EndInit because that would
        // invoke FinalizeCreation which calls CreateCachedBitmap that does
        // unnecessary work and only deals with BitmapFrames
        _bitmapInit.BeginInit();

        _source = null;
        _createOptions = BitmapCreateOptions.None;
        _cacheOption = BitmapCacheOption.OnLoad;

        //
        // This constructor is used by D3DImage, which does not calculate memory pressure for
        // the bitmap parameter before calling the constructor.
        //
        bitmap.CalculateSize();
        // This will QI to IWICBitmapSource for us. QI also AddRefs, of course.
        WicSourceHandle = bitmap;
        _syncObject = WicSourceHandle;

        IsSourceCached = true;
        CreationCompleted = true;

        _bitmapInit.EndInit();
    }

    private CachedBitmap()
        : base(true) // Use base class virtuals
    {
    }

    internal unsafe CachedBitmap(
        int pixelWidth,
        int pixelHeight,
        double dpiX,
        double dpiY,
        PixelFormat pixelFormat,
        BitmapPalette palette,
        Array pixels,
        int stride
    )
        : base(true) // Use base class virtuals
    {
        ArgumentNullException.ThrowIfNull(pixels);

        if (pixels.Rank != 1)
            throw new ArgumentException(SR.Collection_BadRank, nameof(pixels));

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

        var destBufferSize = elementSize * pixels.Length;

        fixed (byte* pixelArray = &MemoryMarshal.GetArrayDataReference(pixels))
        {
            InitFromMemoryPtr(pixelWidth, pixelHeight, dpiX, dpiY, pixelFormat, palette, (nint)pixelArray,
                destBufferSize, stride);
        }
    }

    private void CopyCommon(CachedBitmap sourceBitmap)
    {
        // Avoid Animatable requesting resource updates for invalidations that occur during construction
        Animatable_IsResourceInvalidationNecessary = false;

        if (sourceBitmap._source != null)
        {
            BeginInit();
            _syncObject = sourceBitmap._syncObject;
            _source = sourceBitmap._source;
            RegisterDownloadEventSource(_source);
            _createOptions = sourceBitmap._createOptions;
            _cacheOption = sourceBitmap._cacheOption;

            if (_cacheOption == BitmapCacheOption.OnDemand)
                _cacheOption = BitmapCacheOption.OnLoad;
            EndInit();
        }
        else
        {
            InitFromWICSource(sourceBitmap.WicSourceHandle);
        }

        // The next invalidation will cause Animatable to register an UpdateResource callback
        Animatable_IsResourceInvalidationNecessary = true;
    }


    // ISupportInitialize

    private void BeginInit()
    {
        _bitmapInit.BeginInit();
    }

    private void EndInit()
    {
        _bitmapInit.EndInit();

        // if we don't need to delay, let 'er rip
        if (!DelayCreation)
            FinalizeCreation();
    }

    internal override void FinalizeCreation()
    {
        lock (_syncObject)
        {
            WicSourceHandle = CreateCachedBitmap(_source as BitmapFrame, _source.WicSourceHandle, _createOptions,
                _cacheOption, _source.Palette);
        }

        IsSourceCached = _cacheOption != BitmapCacheOption.None;
        CreationCompleted = true;
        UpdateCachedSettings();
    }

    public new CachedBitmap Clone()
    {
        return (CachedBitmap)base.Clone();
    }

    public new CachedBitmap CloneCurrentValue()
    {
        return (CachedBitmap)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new CachedBitmap();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (CachedBitmap)sourceFreezable;

        base.CloneCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (CachedBitmap)sourceFreezable;

        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (CachedBitmap)sourceFreezable;

        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (CachedBitmap)sourceFreezable;

        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }


    private void InitFromWICSource(
        SafeMILHandle wicSource
    )
    {
        _bitmapInit.BeginInit();

        BitmapSourceSafeMILHandle bitmapSource = null;

        lock (_syncObject)
        {
            using (FactoryMaker factoryMaker = new())
            {
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFromSource(
                    factoryMaker.ImagingFactoryPtr,
                    wicSource,
                    WICBitmapCreateCacheOptions.WICBitmapCacheOnLoad,
                    out bitmapSource));
            }

            bitmapSource.CalculateSize();
        }

        WicSourceHandle = bitmapSource;
        _isSourceCached = true;

        _bitmapInit.EndInit();

        UpdateCachedSettings();
    }

    private void InitFromMemoryPtr(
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
        if (pixelFormat.Palettized && palette == null)
            throw new InvalidOperationException(SR.Image_IndexedPixelFormatRequiresPalette);

        if (pixelFormat.Format == PixelFormatEnum.Default &&
            pixelFormat.Guid == WICPixelFormatGUIDs.WICPixelFormatDontCare)
            throw new ArgumentException(
                SR.Format(SR.Effect_PixelFormat, pixelFormat),
                nameof(pixelFormat)
            );

        _bitmapInit.BeginInit();

        try
        {
            BitmapSourceSafeMILHandle wicBitmap;

            // Create the unmanaged resources
            var guidFmt = pixelFormat.Guid;

            using (FactoryMaker factoryMaker = new())
            {
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFromMemory(
                    factoryMaker.ImagingFactoryPtr,
                    (uint)pixelWidth, (uint)pixelHeight,
                    ref guidFmt,
                    (uint)stride,
                    (uint)bufferSize,
                    buffer,
                    out wicBitmap));

                wicBitmap.CalculateSize();
            }

            HRESULT.Check(UnsafeNativeMethods.WICBitmap.SetResolution(
                wicBitmap,
                dpiX,
                dpiY));

            if (pixelFormat.Palettized)
                HRESULT.Check(UnsafeNativeMethods.WICBitmap.SetPalette(
                    wicBitmap,
                    palette.InternalPalette));

            WicSourceHandle = wicBitmap;
            _isSourceCached = true;
        }
        catch
        {
            _bitmapInit.Reset();
            throw;
        }

        _createOptions = BitmapCreateOptions.PreservePixelFormat;
        _cacheOption = BitmapCacheOption.OnLoad;
        _syncObject = WicSourceHandle;
        _bitmapInit.EndInit();

        UpdateCachedSettings();
    }
}