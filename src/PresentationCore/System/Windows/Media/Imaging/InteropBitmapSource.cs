// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using System.Windows.Media.Composition;
using System.Windows.Media.Imaging;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Interop;

public sealed class InteropBitmap : BitmapSource
{
    private BitmapSizeOptions _sizeOptions;

    private Int32Rect _sourceRect = Int32Rect.Empty;

    private BitmapSourceSafeMILHandle /* IWICBitmapSource */
        _unmanagedSource;

    private InteropBitmap() : base(true)
    {
    }

    internal InteropBitmap(IntPtr hbitmap, IntPtr hpalette, Int32Rect sourceRect, BitmapSizeOptions sizeOptions,
        WICBitmapAlphaChannelOption alphaOptions)
        : base(true) // Use virtuals
    {
        _bitmapInit.BeginInit();

        using (FactoryMaker myFactory = new())
        {
            HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFromHBITMAP(
                myFactory.ImagingFactoryPtr,
                hbitmap,
                hpalette,
                alphaOptions,
                out _unmanagedSource));
            Debug.Assert(_unmanagedSource != null && !_unmanagedSource.IsInvalid);
        }

        _unmanagedSource.CalculateSize();
        _sizeOptions = sizeOptions;
        _sourceRect = sourceRect;
        _syncObject = _unmanagedSource;

        _bitmapInit.EndInit();

        FinalizeCreation();
    }

    internal InteropBitmap(IntPtr hicon, Int32Rect sourceRect, BitmapSizeOptions sizeOptions)
        : base(true) // Use virtuals
    {
        _bitmapInit.BeginInit();

        using (FactoryMaker myFactory = new())
        {
            HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFromHICON(
                myFactory.ImagingFactoryPtr,
                hicon,
                out _unmanagedSource));
            Debug.Assert(_unmanagedSource != null && !_unmanagedSource.IsInvalid);
        }

        _unmanagedSource.CalculateSize();
        _sourceRect = sourceRect;
        _sizeOptions = sizeOptions;
        _syncObject = _unmanagedSource;

        _bitmapInit.EndInit();

        FinalizeCreation();
    }

    internal InteropBitmap(
        IntPtr section,
        int pixelWidth,
        int pixelHeight,
        PixelFormat format,
        int stride,
        int offset)
        : base(true) // Use virtuals
    {
        _bitmapInit.BeginInit();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);

        var formatGuid = format.Guid;

        HRESULT.Check(UnsafeNativeMethods.WindowsCodecApi.CreateBitmapFromSection(
            (uint)pixelWidth,
            (uint)pixelHeight,
            ref formatGuid,
            section,
            (uint)stride,
            (uint)offset,
            out _unmanagedSource
        ));
        Debug.Assert(_unmanagedSource != null && !_unmanagedSource.IsInvalid);

        _unmanagedSource.CalculateSize();
        _sourceRect = Int32Rect.Empty;
        _sizeOptions = null;
        _syncObject = _unmanagedSource;
        _bitmapInit.EndInit();

        FinalizeCreation();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new InteropBitmap();
    }

    private void CopyCommon(InteropBitmap sourceBitmapSource)
    {
        // Avoid Animatable requesting resource updates for invalidations that occur during construction
        Animatable_IsResourceInvalidationNecessary = false;
        _unmanagedSource = sourceBitmapSource._unmanagedSource;
        _sourceRect = sourceBitmapSource._sourceRect;
        _sizeOptions = sourceBitmapSource._sizeOptions;
        InitFromWICSource(sourceBitmapSource.WicSourceHandle);

        // The next invalidation will cause Animatable to register an UpdateResource callback
        Animatable_IsResourceInvalidationNecessary = true;
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceBitmapSource = (InteropBitmap)sourceFreezable;

        base.CloneCore(sourceFreezable);

        CopyCommon(sourceBitmapSource);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceBitmapSource = (InteropBitmap)sourceFreezable;

        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceBitmapSource);
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmapSource = (InteropBitmap)sourceFreezable;

        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmapSource);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmapSource = (InteropBitmap)sourceFreezable;

        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmapSource);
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

    public void Invalidate()
    {
        Invalidate(null);
    }

    public void Invalidate(Int32Rect? dirtyRect)
    {
        // A null dirty rect indicates the entire bitmap should be
        // invalidated, while a value indicates that only a dirty rect
        // should be invalidated.
        if (dirtyRect.HasValue)
        {
            dirtyRect.Value.ValidateForDirtyRect(nameof(dirtyRect), _pixelWidth, _pixelHeight);

            if (!dirtyRect.Value.HasArea)
                // Nothing needs done.
                return;
        }

        WritePreamble();

        if (_unmanagedSource != null)
        {
            if (UsableWithoutCache)
            {
                // For bitmap sources that do not require caching on the
                // UI thread, we can just add a dirty rect to the
                // CWICWrapperBitmap.  The render thread will respond by
                // updating the affected realizations by copying from this
                // bitmap.  Since this bitmap is not cached, it will get
                // the most current bits.
                unsafe
                {
                    for (int i = 0, numChannels = _duceResource.GetChannelCount(); i < numChannels; ++i)
                    {
                        var channel = _duceResource.GetChannel(i);

                        DUCE.MILCMD_BITMAP_INVALIDATE data;
                        data.Type = MILCMD.MilCmdBitmapInvalidate;
                        data.Handle = _duceResource.GetHandle(channel);

                        var useDirtyRect = dirtyRect.HasValue;
                        if (useDirtyRect)
                        {
                            data.DirtyRect.left = dirtyRect.Value.X;
                            data.DirtyRect.top = dirtyRect.Value.Y;
                            data.DirtyRect.right = dirtyRect.Value.X + dirtyRect.Value.Width;
                            data.DirtyRect.bottom = dirtyRect.Value.Y + dirtyRect.Value.Height;
                        }

                        data.UseDirtyRect = (uint)(useDirtyRect ? 1 : 0);

                        channel.SendCommand((byte*)&data, sizeof(DUCE.MILCMD_BITMAP_INVALIDATE));
                    }
                }
            }
            else
            {
                // For bitmap sources that require caching on the
                // UI thread, we can't just add a dirty rect to the
                // CWICWrapperBitmap because it will just read the cached
                // contents again.  We really need a caching bitmap
                // implementation that understands dirty rects and will
                // update its cache.  Unfortunately, today the caching
                // bitmap is a standard WIC implementation, and does not
                // support this functionality.
                //
                // For now, we just recreate the caching bitmap.  Setting
                // _needsUpdate to true will cause BitmapSource to throw
                // away the old DUCECompatiblePtr, and create a new caching
                // bitmap to send to the render thread. Since the render
                // thread sees a brand new bitmap, it will copy the bits out.
                _needsUpdate = true;
                RegisterForAsyncUpdateResource();
            }
        }

        WritePostscript();
    }

    // ISupportInitialize

    internal override void FinalizeCreation()
    {
        BitmapSourceSafeMILHandle wicClipper = null;
        BitmapSourceSafeMILHandle wicTransformer = null;
        var transformedSource = _unmanagedSource;

        HRESULT.Check(UnsafeNativeMethods.WICBitmap.SetResolution(_unmanagedSource, 96, 96));

        using (FactoryMaker factoryMaker = new())
        {
            var wicFactory = factoryMaker.ImagingFactoryPtr;

            if (!_sourceRect.IsEmpty)
            {
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapClipper(
                    wicFactory,
                    out wicClipper));

                lock (_syncObject)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICBitmapClipper.Initialize(
                        wicClipper,
                        transformedSource,
                        ref _sourceRect));
                }

                transformedSource = wicClipper;
            }

            if (_sizeOptions != null)
            {
                if (_sizeOptions.DoesScale)
                {
                    Debug.Assert(_sizeOptions.Rotation == Rotation.Rotate0);

                    _sizeOptions.GetScaledWidthAndHeight(
                        (uint)_sizeOptions.PixelWidth,
                        (uint)_sizeOptions.PixelHeight,
                        out var width,
                        out var height);

                    HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapScaler(
                        wicFactory,
                        out wicTransformer));

                    lock (_syncObject)
                    {
                        HRESULT.Check(UnsafeNativeMethods.WICBitmapScaler.Initialize(
                            wicTransformer,
                            transformedSource,
                            width,
                            height,
                            WICInterpolationMode.Fant));
                    }
                }
                else if (_sizeOptions.Rotation != Rotation.Rotate0)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapFlipRotator(
                        wicFactory,
                        out wicTransformer));

                    lock (_syncObject)
                    {
                        HRESULT.Check(UnsafeNativeMethods.WICBitmapFlipRotator.Initialize(
                            wicTransformer,
                            transformedSource,
                            _sizeOptions.WICTransformOptions));
                    }
                }

                if (wicTransformer != null) transformedSource = wicTransformer;
            }

            WicSourceHandle = transformedSource;

            // Since the original source is an HICON, HBITMAP or section, we know it's cached.
            // FlipRotate and Clipper do not affect our cache performance.
            _isSourceCached = true;
        }

        CreationCompleted = true;
        UpdateCachedSettings();
    }
}