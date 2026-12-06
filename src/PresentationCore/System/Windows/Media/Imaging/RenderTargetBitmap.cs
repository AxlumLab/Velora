// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.Composition;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed class RenderTargetBitmap : BitmapSource
{
    private SafeMILHandle /* IMILRenderTargetBitmap */
        _renderTargetBitmap;

    public RenderTargetBitmap(
        int pixelWidth,
        int pixelHeight,
        double dpiX,
        double dpiY,
        PixelFormat pixelFormat
    ) : base(true)
    {
        if (pixelFormat.Format == PixelFormatEnum.Default)
            pixelFormat = PixelFormats.Pbgra32;
        else if (pixelFormat.Format != PixelFormatEnum.Pbgra32)
            throw new ArgumentException(
                SR.Format(SR.Effect_PixelFormat, pixelFormat),
                nameof(pixelFormat)
            );

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);

        if (dpiX < DoubleUtil.DBL_EPSILON) dpiX = 96.0;

        if (dpiY < DoubleUtil.DBL_EPSILON) dpiY = 96.0;

        _bitmapInit.BeginInit();
        _pixelWidth = pixelWidth;
        _pixelHeight = pixelHeight;
        _dpiX = dpiX;
        _dpiY = dpiY;
        _format = pixelFormat;
        _bitmapInit.EndInit();
        FinalizeCreation();
    }

    internal RenderTargetBitmap() :
        base(true)
    {
    }

    internal SafeMILHandle MILRenderTarget => _renderTargetBitmap;

    protected override Freezable CreateInstanceCore()
    {
        return new RenderTargetBitmap();
    }

    private void CopyCommon(RenderTargetBitmap sourceBitmap)
    {
        _bitmapInit.BeginInit();
        _pixelWidth = sourceBitmap._pixelWidth;
        _pixelHeight = sourceBitmap._pixelHeight;
        _dpiX = sourceBitmap._dpiX;
        _dpiY = sourceBitmap._dpiY;
        _format = sourceBitmap._format;

        //
        // In order to make a deep clone we need to
        // create a new bitmap with the contents of the
        // existing bitmap and then create a render target
        // from the new bitmap.
        //
        using (FactoryMaker myFactory = new())
        {
            // Create an IWICBitmap
            var newBitmapHandle = CreateCachedBitmap(
                null,
                WicSourceHandle,
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad,
                null);

            lock (_syncObject)
            {
                WicSourceHandle = newBitmapHandle;
            }

            // Now create a Render target from that Bitmap
            HRESULT.Check(UnsafeNativeMethods.MILFactory2.CreateBitmapRenderTargetForBitmap(
                myFactory.FactoryPtr,
                newBitmapHandle,
                out _renderTargetBitmap
            ));
        }

        _bitmapInit.EndInit();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (RenderTargetBitmap)sourceFreezable;

        base.CloneCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (RenderTargetBitmap)sourceFreezable;

        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (RenderTargetBitmap)sourceFreezable;

        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (RenderTargetBitmap)sourceFreezable;

        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }


    public void Render(Visual visual)
    {
        BitmapVisualManager bmv = new(this);
        bmv.Render(visual); // Render indirectly calls RenderTargetContentsChanged();
    }

    public void Clear()
    {
        HRESULT.Check(MILRenderTargetBitmap.Clear(_renderTargetBitmap));
        RenderTargetContentsChanged();
    }

    internal void RenderTargetContentsChanged()
    {
        // If the render target has changed, we need to update the UCE resource.  We ensure
        // this happens by throwing away our reference to the previous DUCE bitmap source
        // and forcing the creation of a new one.
        _isSourceCached = false;
        _convertedDUCEPtr?.Close();
        _convertedDUCEPtr = null;

        // Register for update in the next render pass
        RegisterForAsyncUpdateResource();
        FireChanged();
    }

    internal override void FinalizeCreation()
    {
        try
        {
            using (FactoryMaker myFactory = new())
            {
                HRESULT.Check(UnsafeNativeMethods.MILFactory2.CreateBitmapRenderTarget(
                    myFactory.FactoryPtr,
                    (uint)_pixelWidth,
                    (uint)_pixelHeight,
                    _format.Format,
                    (float)_dpiX,
                    (float)_dpiY,
                    MILRTInitializationFlags.MIL_RT_INITIALIZE_DEFAULT,
                    out var renderTargetBitmap));

                Debug.Assert(renderTargetBitmap != null && !renderTargetBitmap.IsInvalid);

                HRESULT.Check(MILRenderTargetBitmap.GetBitmap(
                    renderTargetBitmap,
                    out var bitmapSource));
                Debug.Assert(bitmapSource != null && !bitmapSource.IsInvalid);

                lock (_syncObject)
                {
                    _renderTargetBitmap = renderTargetBitmap;
                    bitmapSource.CalculateSize();
                    WicSourceHandle = bitmapSource;

                    // For the purpose of rendering a RenderTargetBitmap, we always treat it as if it's
                    // not cached.  This is to ensure we never render and write to the same bitmap source
                    // by the UCE thread and managed thread.
                    _isSourceCached = false;
                }
            }

            CreationCompleted = true;
            UpdateCachedSettings();
        }
        catch
        {
            _bitmapInit.Reset();
            throw;
        }
    }
}